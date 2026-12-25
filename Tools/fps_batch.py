#!/usr/bin/env python3
"""Resumable fps pairs for the player benchmark (mirrored A/B, back to back).

  python3 Tools/fps_batch.py [--budget-min N] [--dir DIR] [--only NAME ...] [--dry-run] [--fake] [--selftest]

Unit = one pair (A then B, same build, same minutes). The 4-run mirror a/b/b/a is two pairs
(`x1` = A,B and `x2` = B,A). Results live in Builds/fps_batch_2026-12/ (git-ignored): one report
`<pair>_<variant>.txt` and `.meta.json` per run, `journal.json` for finished pairs.
- A pair starts only if elapsed + its cost fits --budget-min (none: run until done).
- Restart skips finished pairs; a half-finished pair is voided (moved to void/) and rerun whole.
- A different player build (sha1 of the app's CodeResources: scripts, shaders, assets, settings) archives the old journal, and a
  player rebuilt between or during pairs stops the batch (exit 6): pairs never mix builds.
- Guards: no Unity Editor, Playwright/Firefox/Chromium/headless; other programs' CPU low over 30 s before a run (waits up to
  --quiet-wait-min, then stops). Every 15 s during a run: foreign process, foreign CPU, player not in
  front; a tainted run voids its pair, which is rerun (up to --retries times).
- One pair, then a gap (the author's card, 2026-12-22): with the Editor open every attempt takes its own Editor
  window through the job queue (`queue.py window`, behind the jobs already waiting) and gives it back after the
  pair, with the player lane (.git/sf_queue/player.lock), so others wait for one pair at most. Mac not quiet or
  lane not free within QUIET_IN_TURN min: the turn goes back and is asked for again. Take no window of your own
  round a batch: the first give-back would end it.
- `caffeinate -dims -w <own pid>`, -sfmute, pmset and the build id per run. A stopped batch (TERM, HUP, Ctrl-C)
  ends its player and gives its turn back. --dry-run: plan and guard check only: no launch, nothing written or moved. --fake: sleeps 2 s a run
  and writes a made-up report, to test the journal (use with --dir /tmp/x). No player built: exit 2.
  --selftest: checks in a temp dir with the host stubbed; no player, no queue, no probe of this Mac.
"""
import argparse, contextlib, fcntl, hashlib, io, json, os, plistlib, re, shlex, shutil, signal, subprocess, sys, tempfile, time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
APP = os.path.join(ROOT, "Builds/Quenchstone.app")
EXE = os.path.join(APP, "Contents/MacOS/Quenchstone")
SEAL = os.path.join(APP, "Contents/_CodeSignature/CodeResources")      # the hash of every file in the app
DATA = os.path.join(APP, "Contents/Resources/Data")
LANE = os.path.join(ROOT, ".git/sf_queue/player.lock")
FOREIGN = re.compile(r"playwright|firefox|chromium|headless", re.I)
CPU_OK = ("Quenchstone", "WindowServer", "coreaudiod", "kernel_task", "caffeinate", "claude", "python", "Python",
          "Claude", "coreduetd", "AppleSunriseWLAN", "airportd", "Wi-Fi", "Finder", "ControlCenter", "corespotlightd", "suggestd",
          "ps", "lsappinfo", "sysctl", "pmset", "zsh", "bash", "Terminal", "launchd", "mds", "mds_stores", "mdworker")

KEPT = os.path.join(ROOT, "Builds/quiet")      # builds kept by Tools/quiet_cost.py: a variant whose first flag is "@name" plays Builds/quiet/name.app
FAR = ["-sflook", "0,0,150"]
# name: (secs, [(variant, extra flags)]) ; the pair is (first, second), x2 is the mirror
SKIP = ["-sfskipto", "mech"]
SETS = {
    "far":  (420, [("on", FAR), ("off", FAR + ["-sfnomarkers"])]),
    "rub":  (420, [("new", []), ("old", ["-sfoldrubble"])]),
    # the first nine minutes fast-forwarded until both Mechs are down (was 740 s from the start; not comparable with those)
    "mech": (240, [("on", SKIP), ("off", SKIP + ["-sfnomarkers"])]),
    # one run, no mirror (measure-performance, "How many runs"): the first look at the 33 fps bar, and both arms in one run
    "one":  (420, [("plain", [])]),
    # the scale held where the far pairs of 2026-12-22 ran: under the controller a cost goes to the scale, not to the ms read
    "abfar": (420, [("ab", FAR + ["-sfholdscale", "1.0", "-sfab", "markers"])]),
    "onemech": (240, [("plain", SKIP)]),
    # the monthly run (Tools/monthly_run.py): today's build against last month's, a full-screen match and a Mech fight
    "month": (420, [("new", ["@month"]), ("old", ["@anchor"])]),
    "monthmech": (240, [("new", ["@month"] + SKIP), ("old", ["@anchor"] + SKIP)]),
    "monthsmoke": (20, [("new", ["@month"]), ("old", ["@anchor"])]),
    "smoke": (20, [("plain", [])]),      # does a benchmark still run and report: no fps number
    # its controls: nothing switched must read 0, the scale (0.64 of the pixels) must read a clear cost
    "abscale": (200, [("ab", FAR + ["-sfholdscale", "1.0", "-sfab", "scale"])]),
    # the soldiers' layered walk and rigged falls against the look before them (backlog 25, 26)
    "absoldiers": (420, [("ab", ["-sfholdscale", "0.75", "-sfab", "soldiers"])]),
    "abnull": (420, [("ab", FAR + ["-sfholdscale", "1.0", "-sfab", "none"])]),
}
ORDER = ["far", "rub", "mech"]
QUEUE = shlex.split(os.environ.get("SF_FPS_QUEUE") or "") or [sys.executable, os.path.join(ROOT, "Tools/queue.py")]
QUIET_IN_TURN = 10               # min a turn waits for a quiet Mac before the Editor goes back to the queue
QUIET_IF_WANTED = 3              # the same while another job waits for the Editor: it must not stand idle over them
SETTLE_GAP = 5                   # s between the 6 CPU samples taken before a run (0 in the selftest)
OVERHEAD = 12 + 20 + 25          # warm-up before open -a, gap after, start/quit margin (s)
SKIP_COST = 75                   # what -sfskipto mech takes to play the match's start, and its longer warm-up (s)


def cost_min(name, order):
    secs, vs = SETS[name]
    return sum(secs + OVERHEAD + (SKIP_COST if SKIP[0] in dict(vs)[v] else 0) for v in order) / 60.0


def app_of(flags):
    """(the app a variant plays, its executable, its flags without the "@name")."""
    if not flags or not flags[0].startswith("@"): return APP, EXE, list(flags)
    app = os.path.join(KEPT, flags[0][1:] + ".app")
    try:
        with open(os.path.join(app, "Contents/Info.plist"), "rb") as f: name = plistlib.load(f)["CFBundleExecutable"]
    except (OSError, KeyError, ValueError): name = "Quenchstone"        # not there: build_id says so before a run
    return app, os.path.join(app, "Contents/MacOS", name), list(flags[1:])


def apps(only):
    """Every app the sets asked for play."""
    return sorted({app_of(f)[0] for s in (only or ORDER) for _, f in SETS[s][1]})


def play_builds(new, old):
    """The month's sets with two other kept builds in place of today's and the anchor."""
    for s in ("month", "monthmech", "monthsmoke"):
        secs, vs = SETS[s]
        SETS[s] = (secs, [(n, [{"@month": "@" + new, "@anchor": "@" + old}.get(f[0], f[0])] + f[1:]) for n, f in vs])


def plan(only):
    out = []
    for s in (list(dict.fromkeys(only)) if only else ORDER):
        secs, vs = SETS[s]
        if len(vs) == 1:
            out.append((s, s, secs, [vs[0][0]])); continue
        a, b = vs[0][0], vs[1][0]
        out.append((f"{s}1", s, secs, [a, b]))
        out.append((f"{s}2", s, secs, [b, a]))
    return out


nap, clock = time.sleep, time.time     # the player loop's, so --selftest can run it without waiting


def sh(*a, timeout=15):
    """A probe's output; "" when it hangs or cannot run. Callers must not read "" as "nothing there"."""
    try:
        return subprocess.run(a, capture_output=True, text=True, timeout=timeout, errors="replace").stdout or ""
    except (OSError, subprocess.SubprocessError):
        return ""


def write_text_atomic(path, text):
    tmp = f"{path}.{os.getpid()}.tmp"
    try:
        with open(tmp, "w", encoding="utf-8") as f:
            f.write(text); f.flush(); os.fsync(f.fileno())
        os.replace(tmp, path)
    finally:
        if os.path.exists(tmp): os.unlink(tmp)


def write_json_atomic(path, obj):
    write_text_atomic(path, json.dumps(obj, indent=1))


def read_text(path):
    with open(path, encoding="utf-8", errors="ignore") as f:
        return f.read()


def parse_screen_locked(console_json):
    """True, False, or None when unread; as Tools/preflight.py: the console user's entry, else any."""
    try: users = [u for u in json.loads(console_json) if isinstance(u, dict)]
    except (TypeError, ValueError): return None
    if not users: return None
    on = [u for u in users if u.get("kCGSSessionOnConsoleKey")] or users
    return any(u.get("CGSSessionScreenIsLocked") for u in on)


def screen_locked():
    return parse_screen_locked(sh("sh", "-c", "ioreg -n Root -d1 -a | plutil -extract IOConsoleUsers json -o - -"))


def batt_line():
    return " ".join(sh("pmset", "-g", "batt").split("\n")[:2]).replace("\t", " ")


def load1():
    try: return float(sh("sysctl", "-n", "vm.loadavg").split()[1])
    except (IndexError, ValueError): return None


def procs():
    rows = []
    for l in sh("ps", "-axo", "pcpu=,comm=").splitlines():
        p, _, c = l.strip().partition(" ")
        try: rows.append((float(p), c.strip()))
        except ValueError: pass
    return rows


def editor_open():
    return any(c.endswith("Unity.app/Contents/MacOS/Unity") for _, c in procs())


def foreign_names():
    """Programs a run must not share the Mac with: browsers under test, and our own windowless players (a trial of
    Tools/lab.py takes no lane), which CPU_OK passes by their name."""
    names = {os.path.basename(c) for _, c in procs() if FOREIGN.search(c)}
    if any(re.search(r"\.app/Contents/MacOS/(Quenchstone|StarForge) .*-batchmode", l) for l in sh("ps", "-axo", "args=").splitlines()):
        names.add("a windowless player")
    return sorted(names)


def foreign_cpu(unity=True):
    return sum(p for p, c in procs() if not any(k in os.path.basename(c) for k in CPU_OK)
               and (unity or "Unity" not in os.path.basename(c)))


def settled():
    """Mean over 6 samples SETTLE_GAP s apart: non-Unity foreign CPU <= 20 %, Unity (idle Editor) <= 40 %."""
    o = u = 0.0
    for i in range(6):
        t = foreign_cpu(); n = foreign_cpu(False); o += n; u += t - n
        if i < 5: time.sleep(SETTLE_GAP)
    return o / 6 <= 20 and u / 6 <= 40, o / 6, u / 6


def front_name():
    m = re.search(r'"([^"]+)"', sh("lsappinfo", "info", "-only", "name", sh("lsappinfo", "front").strip()))
    return m.group(1) if m else "?"


PLAYED = []            # the apps of the sets asked for (main); empty: APP
ALLOW_EDITOR = False   # --allow-editor: an idle Editor may stay open (its CPU still counts as foreign load)


def editor_wanted():
    code, out = queue("status")
    return code == 0 and any(l.startswith("waiting: ") for l in out.split("\n"))


def quiet_reason():
    if not procs(): return "ps unreadable"       # no list is not an empty Mac: every guard below would pass
    if editor_open() and not ALLOW_EDITOR: return "Unity Editor open"
    f = foreign_names()
    if f: return "foreign process " + ",".join(f)
    # no load1 limit (the author's word, 2026-12-22): it lags a minute and sat over 2.0 in 76% of accepted samples; recorded only
    ok, o, u = settled()
    return None if ok else f"foreign cpu {o:.0f}% + Editor {u:.0f}% (6-sample mean)"


def build_id(fake):
    if fake: return "fake"
    h = hashlib.sha1()
    files = []
    for app in PLAYED or [APP]:
        seal, data = (SEAL, DATA) if app == APP else (os.path.join(app, "Contents/_CodeSignature/CodeResources"), os.path.join(app, "Contents/Resources/Data"))
        more = [seal] if os.path.exists(seal) else sorted(os.path.join(r, f) for r, _, fs in os.walk(data) for f in fs)
        if not more: return None          # no player: the hash of nothing would read as another build
        files += more
    try:
        for p in files:
            with open(p, "rb") as f:
                for ch in iter(lambda: f.read(1 << 20), b""): h.update(ch)
    except OSError: return None        # being rebuilt
    return h.hexdigest()[:12]


def log(m):
    print(time.strftime("%H:%M:%S"), m, flush=True)


TURN = {"id": None, "ours": False}     # the queue window asked for, and whether it was granted
SIG = {"hold": False, "got": 0}        # a signal while the window is being asked for waits until its id is known


def on_signal(sig, _frame):
    if SIG["hold"]: SIG["got"] = sig
    else: raise SystemExit(128 + sig)


def queue(*args):
    r = subprocess.run(QUEUE + list(args), capture_output=True, text=True, cwd=ROOT)
    return r.returncode, (r.stdout + r.stderr).strip()


def take_turn(name, minutes, a, late):
    """The Editor for one attempt, in the queue's order. None: it is ours, or no Editor is open (then no job can run
    beside the pair). Else why not; the pair never starts beside an open Editor without a window, except from a shell
    with no Claude session (the author's own), which gets none."""
    need = (lambda: bool(os.environ.get("SF_FPS_QUEUE"))) if a.fake else (lambda: ALLOW_EDITOR and (editor_open() or not procs()))   # unread ps: take the window
    lost = 0
    while need():
        SIG["hold"] = True
        code, out = queue("window", "--minutes", f"{minutes:.0f}", "--label", f"fps {name}")
        m = re.match(r"(q\d+) queued, (\d+) ahead", out)
        if m: TURN.update(id=m[1], ours=False)
        SIG["hold"] = False
        if SIG["got"]: raise SystemExit(128 + SIG["got"])
        if not m:
            if "is for a Claude session" in out:
                log(f"{name}: no Claude session here, so no Editor window: start no Editor job during the pair"); return None
            return f"the queue gave no window ({out.splitlines()[-1] if out else code})"
        log(f"{name}: asked for the Editor, {m[2]} ahead")
        while True:
            code, out = queue("await", TURN["id"], "--timeout", "60")
            if code == 0:
                TURN["ours"] = True; return None
            if code != 124: break
            if late(): give_back(); return "no time left after waiting for the Editor"
            if not need(): give_back(); return None
        TURN["id"] = None       # cancelled, or its runner died: ask again
        lost += 1
        log(f"{name}: the window job ended {code}")
        if lost == 3: return f"three window jobs ended unasked (last {code})"
    return None


def give_back():
    if not TURN["id"]: return
    ours, out = TURN["ours"], ""
    if not ours:
        queue("cancel", TURN["id"])
        ours = queue("await", TURN["id"], "--timeout", "15")[0] == 0      # granted before the cancel reached it
    if ours:
        code, out = queue("release")
        if code: log(f"turn {TURN['id']} not given back: {out}")
    TURN.update(id=None, ours=False)


def dead_run(path):
    """Why a finished run measured nothing it was for; the same flags would do it again, so no retry."""
    txt = read_text(path)
    if m := re.search(r"^skipped to .*(THE MATCH WAS OVER|not down|Mechs lost, lost).*$", txt, re.M): return m[0]
    if m := re.search(r"^A/B.*(NOT RUN|NOT READ).*$", txt, re.M): return m[0]
    return None


def headline(path):
    return [l for l in read_text(path).splitlines()
            if re.match(r"avg |A/B (?!frames)|skipped to|lowest render scale", l) or "worst 5 s" in l]


def stop_player(p, timeout=10):
    """TERM, then KILL: a wedged player must not hang the batch, nor a second signal in the wait spare it."""
    if p.poll() is not None: return
    try:
        p.terminate()
        p.wait(timeout=timeout)
    except subprocess.TimeoutExpired: pass
    finally:
        if p.poll() is None:
            p.kill()
            try: p.wait(timeout=5)
            except subprocess.TimeoutExpired: log(f"player pid {p.pid} survived SIGKILL")


def run_one(d, pair, variant, secs, flags, a, bid):
    base = f"{pair}_{variant}"
    out = os.path.join(d, base + ".txt")
    meta = {"pair": pair, "variant": variant, "secs": secs, "flags": flags, "build": bid, "start": time.strftime("%F %T"),
            "batt": batt_line(), "locked": screen_locked(), "samples": [], "taint": []}
    if meta["locked"]: log(f"{base}: warning: screen locked (caps the player at 20 fps)")
    def finish(rc):
        meta.update(rc=rc, locked_end=screen_locked(), batt_end=batt_line(), end=time.strftime("%F %T"))
        if meta["locked_end"] and not meta["locked"]:
            log(f"{base}: warning: screen locked during the run (caps the player at 20 fps)")
        write_json_atomic(os.path.join(d, base + ".meta.json"), meta)
        return meta
    if a.fake:
        nap(2)
        write_text_atomic(out, f"run: -sfbench {secs} fake\navg 24.00 ms (41.7 fps)\nlowest render scale 0.80, average 0.90\n")
        return finish(0)
    app, exe, flags = app_of(flags)
    cmd = [exe, "-sfbench", str(secs), "-sfplay", "-sfmute", *flags, "-sfbenchout", out]
    p = subprocess.Popen(cmd, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    try:
        t0 = clock(); opened = False; notfront = 0; hot = 0; blind = 0
        while p.poll() is None:
            nap(15)
            t = clock() - t0
            if not opened and t >= 12:
                try: subprocess.run(["open", "-a", app], timeout=10)
                except (OSError, subprocess.SubprocessError) as e: log(f"{base}: open -a failed: {e}")   # not in front: tainted below
                opened = True
            if t < 25: continue
            fn, fc, ed = foreign_names(), foreign_cpu(), editor_open()
            fr = front_name()
            meta["samples"].append({"t": int(t), "load1": load1(), "foreign_cpu": fc, "front": fr})
            blind = blind + 1 if not procs() else 0
            if blind >= 2: meta["taint"].append(f"ps unreadable at {int(t)} s")
            if fn: meta["taint"].append(f"foreign process {fn} at {int(t)} s")
            if ed and not ALLOW_EDITOR: meta["taint"].append(f"Unity Editor open at {int(t)} s")
            hot = hot + 1 if fc > 80 else 0
            if hot >= 2: meta["taint"].append(f"foreign cpu {fc:.0f}% at {int(t)} s")
            notfront = notfront + 1 if "Quenchstone" not in fr else 0
            if notfront >= 2: meta["taint"].append(f"player not in front ({fr}) at {int(t)} s")
            if meta["taint"] and ((ed and not ALLOW_EDITOR) or fn): break  # a clear intruder: stop at once, the pair is void anyway
    finally:
        stop_player(p)
    if not meta["taint"]:
        report = os.path.exists(out)
        # dead first: the same flags would die again, so it must not turn into retries
        if report and (why := dead_run(out)): meta["dead"] = why
        elif p.returncode != 0: meta["taint"].append(f"player exited {p.returncode}")
        elif not report: meta["taint"].append("no report written")
    return finish(p.returncode)


def archive_path(d, old_bid):
    """A name no earlier archive holds: builds switched back and forth give the same id again."""
    stem = os.path.join(d, f"journal.{old_bid}")
    path, n = stem + ".json", 1
    while os.path.exists(path):
        n += 1
        path = f"{stem}.{time.strftime('%m%d_%H%M%S')}_{n}.json"
    return path


def void_pair(d, pair):
    v = os.path.join(d, "void"); os.makedirs(v, exist_ok=True)
    stamp = time.strftime("%m%d_%H%M%S")
    for f in sorted(os.listdir(d)):
        if f.startswith(pair + "_") and os.path.isfile(os.path.join(d, f)):
            dst, n = os.path.join(v, f"{stamp}_{f}"), 1
            while os.path.exists(dst):
                n += 1
                dst = os.path.join(v, f"{stamp}_{n}_{f}")
            shutil.move(os.path.join(d, f), dst)


def main(argv=None):
    ap = argparse.ArgumentParser()
    ap.add_argument("--budget-min", type=float, default=0)
    ap.add_argument("--dir", default=os.path.join(ROOT, "Builds/fps_batch_2026-12"))
    ap.add_argument("--only", nargs="*", choices=list(SETS))
    ap.add_argument("--builds", nargs=2, metavar=("NEW", "OLD"), help="the month's sets play Builds/quiet/NEW.app against OLD.app")
    ap.add_argument("--retries", type=int, default=2)
    ap.add_argument("--quiet-wait-min", type=float, default=40)
    ap.add_argument("--allow-editor", action="store_true", help="an idle Editor may stay open")
    ap.add_argument("--dry-run", action="store_true")
    ap.add_argument("--fake", action="store_true")
    ap.add_argument("--selftest", action="store_true")
    a = ap.parse_args(argv)
    if a.selftest: return selftest()
    if a.builds: play_builds(*a.builds)
    global ALLOW_EDITOR, PLAYED
    ALLOW_EDITOR, PLAYED = a.allow_editor, apps(a.only)
    d = os.path.abspath(a.dir)     # the player writes no report to a relative -sfbenchout (two runs lost, 2026-12-22)
    jp = os.path.join(d, "journal.json")
    bid = build_id(a.fake)
    if bid is None:
        log(f"no player build at {', '.join(p for p in PLAYED if not os.path.isdir(p)) or APP}: nothing run"); return 2
    j = json.loads(read_text(jp)) if os.path.exists(jp) else {"build": bid, "pairs": {}}
    old = j["build"] if j["build"] != bid else None
    if old: j = {"build": bid, "pairs": {}}
    todo = [p for p in plan(a.only) if p[0] not in j["pairs"]]
    for name, *_ in plan(a.only):
        if name in j["pairs"]: log(f"{name}: already measured on this build, {j['pairs'][name]['done']}; not run again (another --dir measures afresh)")
    log(f"build {bid}; done: {sorted(j['pairs'])}; todo: " +
        ", ".join(f"{n} ({cost_min(s, o):.0f} min)" for n, s, _, o in todo))
    log(f"budget: {a.budget_min or 'none'} min; quiet now: {quiet_reason() or 'yes'}; front: {front_name()}")
    if a.dry_run:          # read only: say what a run would move
        if todo and old: log(f"dry-run: build changed ({old} -> {bid}): would archive the old journal")
        for name, *_ in todo:
            if os.path.isdir(d) and any(f.startswith(name + "_") for f in os.listdir(d)):
                log(f"dry-run: {name}: would void its files")
        return 0
    if editor_open() and not ALLOW_EDITOR and not a.fake:
        log("Unity Editor open: --allow-editor lets it stay open idle; nothing run"); return 4
    if not todo: return 0
    os.makedirs(d, exist_ok=True)
    if old:
        dst = archive_path(d, old)
        log(f"build changed ({old} -> {bid}): old journal archived as {os.path.basename(dst)}")
        shutil.move(jp, dst)
    # a pair with files but no journal entry is half-finished, or another build's: void it
    for name, *_ in todo:
        if any(f.startswith(name + "_") for f in os.listdir(d)):
            log(f"{name}: half-finished or an older build's, voided"); void_pair(d, name)
    lane_path = os.path.join(d, "player.lock") if a.fake else LANE     # a fake run leaves the real lane alone
    os.makedirs(os.path.dirname(os.path.abspath(lane_path)), exist_ok=True)
    lane = open(lane_path, "a+")
    for sig in (signal.SIGTERM, signal.SIGHUP, signal.SIGINT): signal.signal(sig, on_signal)
    try: return run_pairs(a, d, jp, j, bid, todo, lane)
    finally:
        for sig in (signal.SIGTERM, signal.SIGHUP, signal.SIGINT): signal.signal(sig, signal.SIG_IGN)
        try: give_back()
        finally: lane.close()


def not_ready(lane, a, name):
    """Why the pair cannot start yet: the player lane is taken, or the Mac is not quiet."""
    try: fcntl.flock(lane, fcntl.LOCK_EX | fcntl.LOCK_NB)
    except OSError: return "player lane busy"
    # Said before the wait for quiet: a trial of Tools/lab.py reads it and starts no player, which would hold this pair up.
    lane.seek(0); lane.truncate(); lane.write(f"pid {os.getpid()} session fps-batch what fps {name}\n"); lane.flush()
    return None if a.fake else quiet_reason()


def run_pairs(a, d, jp, j, bid, todo, lane):
    if not a.fake: subprocess.Popen(["caffeinate", "-dims", "-w", str(os.getpid())])
    t_start = time.time()
    def late(cost): return a.budget_min and (time.time() - t_start) / 60 + cost > a.budget_min
    for name, s, secs, order in todo:
        cost = cost_min(s, order)
        if late(cost):
            log(f"{name} ({cost:.0f} min) does not fit the budget: stop"); break
        ok, tries, waited = False, 0, 0.0
        while tries <= a.retries:
            # the Editor first, then the lane, as a gallery in its own window takes them (the other way round deadlocks)
            try:
                if why := take_turn(name, cost + QUIET_IN_TURN + 5, a, lambda: late(cost)):
                    log(f"{name}: {why}: stop"); return 0 if why.startswith("no time") else 4
                w0 = time.time()
                while (r := not_ready(lane, a, name)) and time.time() - w0 < (6 if a.fake else (QUIET_IF_WANTED if editor_wanted() else QUIET_IN_TURN) * 60):
                    time.sleep(1 if a.fake else 20)
                if r:
                    waited += (time.time() - w0) / 60
                    if waited >= a.quiet_wait_min:
                        log(f"quiet wait over {a.quiet_wait_min:.0f} min ({r}): stop"); return 4
                    log(f"{name}: not ready ({r}): the turn goes back"); continue
                if late(cost):
                    log(f"{name}: no time left after waiting: stop"); return 0
                if (now := build_id(a.fake)) != bid:
                    log(f"{name}: the player was rebuilt while waiting ({bid} -> {now}): stop, start the batch again"); return 6
                tries += 1
                log(f"{name} attempt {tries}: {" then ".join(order)}")
                metas = []
                for v in order:
                    flags = dict(SETS[s][1])[v]
                    m = run_one(d, name, v, secs, flags, a, bid); metas.append(m)
                    if m["taint"] or m.get("dead"): break
                    if not a.fake and v != order[-1]: time.sleep(20)
            finally:
                give_back(); fcntl.flock(lane, fcntl.LOCK_UN)
                time.sleep(1 if a.fake else 5)      # a player-eval waiting on the lane takes it here
            if build_id(a.fake) != bid:
                log(f"{name}: the player was rebuilt during the pair: voided, stop"); void_pair(d, name); return 6
            if metas[-1].get("dead"):
                log(f"{name}: {metas[-1]['dead']}: voided, stop"); void_pair(d, name); return 7
            if all(not m["taint"] for m in metas) and len(metas) == len(order):
                j["pairs"][name] = {"order": order, "secs": secs, "done": time.strftime("%F %T"),
                                    "files": [f"{name}_{v}.txt" for v in order]}
                write_json_atomic(jp, j); ok = True
                log(f"{name} done")
                for v in order:
                    for l in headline(os.path.join(d, f"{name}_{v}.txt")): print(f"    {v}: {l}", flush=True)
                break
            log(f"{name} tainted: {[t for m in metas for t in m['taint']][:3]}; voided, rerun whole")
            void_pair(d, name)
        if not ok: log(f"{name} failed {a.retries + 1} times: stop"); return 5
    log("finished" if not [p for p in plan(a.only) if p[0] not in j["pairs"]] else "stopped with pairs left")
    return 0


def selftest():
    """One labelled check or more per audit finding F1-F6 (F7 is this). Temp dir only; every host probe is stubbed.
    The only processes started are its own: two small fake players and a child that ignores TERM."""
    g = globals()
    keep = {k: g[k] for k in ("SETTLE_GAP", "ROOT", "APP", "EXE", "SEAL", "DATA", "LANE", "ALLOW_EDITOR", "sh", "quiet_reason",
                              "front_name", "nap", "clock", "queue", "run_one", "run_pairs", "write_json_atomic")}
    real = (subprocess.run, subprocess.Popen, time.strftime, os.replace)
    sigs = (signal.SIGTERM, signal.SIGHUP, signal.SIGINT)
    handlers = {x: signal.getsignal(x) for x in sigs}
    env = os.environ.pop("SF_FPS_QUEUE", None)
    failed, count = [], 0
    probe = {"ps": " 1.0 /sbin/launchd\n", "sysctl": "{ 1.25 1.00 1.00 }\n", "pmset": "AC\n 100%\n",
             "sh": '[{"kCGSSessionOnConsoleKey": true}]'}

    def check(cond, msg):
        nonlocal count
        count += 1
        print(("ok   " if cond else "FAIL ") + msg, flush=True)
        if not cond: failed.append(msg)

    def run(*argv):
        """main() with its log captured; its signal handlers do not outlive the call."""
        buf = io.StringIO()
        try:
            with contextlib.redirect_stdout(buf): rc = main(list(argv))
        finally:
            for x, h in handlers.items(): signal.signal(x, h)
        return rc, buf.getvalue()

    def quiet(f, *args, **kw):
        buf = io.StringIO()
        with contextlib.redirect_stdout(buf): r = f(*args, **kw)
        return r, buf.getvalue()

    def put(path, text="x"):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "w") as f: f.write(text)

    def tree(d):
        return sorted((os.path.relpath(os.path.join(r, n), d), os.stat(os.path.join(r, n)).st_size,
                       os.stat(os.path.join(r, n)).st_mtime_ns) for r, ds, fs in os.walk(d) for n in ds + fs)

    try:
        with tempfile.TemporaryDirectory(prefix="sf_fps_selftest_") as td:
            g.update(ROOT=td, APP=f"{td}/app", EXE=f"{td}/player", SEAL=f"{td}/app/seal", DATA=f"{td}/app/Data",
                     LANE=f"{td}/nolane/sf_queue/player.lock", sh=lambda *a, **k: probe.get(a[0], ""),
                     quiet_reason=lambda: None, front_name=lambda: "Quenchstone", nap=lambda s: None)
            put(g["SEAL"], "build one")

            # F1: --dry-run writes and moves nothing
            missing = f"{td}/missing"
            rc, _ = run("--dry-run", "--only", "far", "--dir", missing)
            check(rc == 0 and not os.path.exists(missing), "F1 dry-run does not create a missing --dir")
            dirty = f"{td}/dirty"
            put(f"{dirty}/journal.json", json.dumps({"build": "oldbuild", "pairs": {}}))
            put(f"{dirty}/far1_on.txt", "partial")
            before = tree(dirty)
            rc, out = run("--dry-run", "--only", "far", "--dir", dirty)
            check(rc == 0 and tree(dirty) == before, "F1 dry-run leaves an old journal and a partial pair as they were")
            check("would archive" in out and "would void" in out, "F1 dry-run says what a run would move")

            # F2: atomic writes, one meta write a run
            jp = f"{td}/atomic/a.json"; put(jp, '{"old": 1}')
            def broken(*a): raise OSError("disk")
            os.replace = broken
            try: write_json_atomic(jp, {"new": 2}); raised = False
            except OSError: raised = True
            finally: os.replace = real[3]
            check(raised and read_text(jp) == '{"old": 1}' and os.listdir(f"{td}/atomic") == ["a.json"],
                  "F2 a failed write keeps the old file and leaves no .tmp")
            write_json_atomic(jp, {"new": 2})
            check(json.loads(read_text(jp)) == {"new": 2} and os.listdir(f"{td}/atomic") == ["a.json"], "F2 round trip")
            wrote = []
            def counting(path, obj):
                wrote.append(os.path.basename(path)); keep["write_json_atomic"](path, obj)
            g["write_json_atomic"] = counting
            fd = f"{td}/fake"
            lanes, popened = [], []
            def spy_pairs(*args):
                lanes.append(args[-1]); return keep["run_pairs"](*args)
            def spy_popen(cmd, *a, **k):
                popened.append(cmd[0])
                if cmd[0] == "caffeinate": return None
                return real[1](cmd, *a, **k)
            g["run_pairs"] = spy_pairs; subprocess.Popen = spy_popen
            rc, _ = run("--fake", "--only", "far", "--dir", fd)
            metas = [n for n in wrote if n.endswith(".meta.json")]
            check(rc == 0 and len(metas) == 4 and len(set(metas)) == 4, f"F2 --fake writes each .meta.json once ({len(metas)} writes, 4 runs)")
            m = json.loads(read_text(f"{fd}/far1_on.meta.json"))
            check(m["build"] == "fake" and wrote.count("journal.json") == 2, "F2 meta carries the build; journal written atomically")
            g["write_json_atomic"] = keep["write_json_atomic"]
            done = read_text(f"{fd}/journal.json")
            rc, _ = run("--fake", "--only", "far", "--dir", fd)
            check(rc == 0 and read_text(f"{fd}/journal.json") == done, "F2 a second start resumes: finished pairs not run again")
            check("caffeinate" not in popened, "F6 --fake starts no caffeinate")

            # F3: teardown
            child = real[1]([sys.executable, "-c", "import signal,time; signal.signal(signal.SIGTERM, signal.SIG_IGN); "
                             "print('up', flush=True); time.sleep(60)"], stdout=subprocess.PIPE)
            child.stdout.readline()
            t0 = time.time(); stop_player(child, timeout=0.3); child.stdout.close()
            check(child.returncode == -signal.SIGKILL and time.time() - t0 < 5, "F3 a player that ignores TERM is killed")

            class Player:
                """A stand-in process: alive for `polls` polls, then rc; wait can raise once, as a second signal would."""
                def __init__(self, polls=10 ** 6, rc=0, wait_raises=None):
                    self.polls, self.rc, self.wait_raises, self.calls, self.returncode, self.pid = polls, rc, wait_raises, [], None, 0
                def poll(self):
                    if self.returncode is None:
                        self.polls -= 1
                        if self.polls < 0: self.returncode = self.rc
                    return self.returncode
                def terminate(self): self.calls.append("term")
                def kill(self): self.calls.append("kill"); self.returncode = -9
                def wait(self, timeout=None):
                    assert timeout is not None, "unbounded wait"
                    if self.returncode is None:
                        e, self.wait_raises = self.wait_raises, None
                        raise e or subprocess.TimeoutExpired("player", timeout)
                    return self.returncode

            pl = Player(wait_raises=SystemExit(143))
            try: stop_player(pl); raised = False
            except SystemExit: raised = True
            check(raised and pl.calls == ["term", "kill"], "F3 a second signal during the wait still kills the player")

            args = argparse.Namespace(fake=False)
            rd = f"{td}/run"; os.makedirs(rd)
            pl = Player()
            subprocess.Popen = lambda *a, **k: pl
            def interrupt(s): raise KeyboardInterrupt
            g["nap"] = interrupt
            try: quiet(keep["run_one"], rd, "p", "v", 20, [], args, "b"); raised = False
            except KeyboardInterrupt: raised = True
            check(raised and pl.calls == ["term", "kill"], "F3 Ctrl-C in the poll loop stops the player")

            now = [1000.0]
            def tick(s): now[0] += s
            opens = []
            def hung_open(cmd, *a, **k):
                opens.append((cmd[0], k.get("timeout"))); raise subprocess.TimeoutExpired(cmd, k.get("timeout"))
            g.update(nap=tick, clock=lambda: now[0]); subprocess.run = hung_open
            pl = Player(polls=4); subprocess.Popen = lambda *a, **k: pl
            put(f"{rd}/q_v.txt", "avg 1\n")
            m, out = quiet(keep["run_one"], rd, "q", "v", 20, [], args, "b")
            check(opens == [("open", 10)] and m["rc"] == 0 and not m["taint"] and "open -a failed" in out,
                  "F3 open -a has a timeout, and a hung one does not end the run")
            subprocess.run = real[0]

            locks = iter(['[{}]', '[{"CGSSessionScreenIsLocked": true}]'])
            g["sh"] = lambda *a, **k: next(locks) if a[0] == "sh" else probe.get(a[0], "")
            pl = Player(polls=0); subprocess.Popen = lambda *a, **k: pl
            put(f"{rd}/l_v.txt", "avg 1\n")
            m, out = quiet(keep["run_one"], rd, "l", "v", 20, [], args, "b")
            check(m["locked"] is False and m["locked_end"] is True and "batt_end" in m and not m["taint"] and "during the run" in out,
                  "F5 a screen locked mid-run is recorded and warned, not tainted")
            g["sh"] = lambda *a, **k: "" if a[0] == "ps" else probe.get(a[0], "")
            pl = Player(polls=5); subprocess.Popen = lambda *a, **k: pl
            subprocess.run = lambda *a, **k: None
            put(f"{rd}/b_v.txt", "avg 1\n")
            m, _ = quiet(keep["run_one"], rd, "b", "v", 20, [], args, "b")
            check(any(t.startswith("ps unreadable") for t in m["taint"]), "F5 ps unreadable during a run taints it")
            subprocess.run = real[0]; subprocess.Popen = spy_popen
            g.update(sh=lambda *a, **k: probe.get(a[0], ""), nap=lambda s: None, clock=time.time)

            # F3, F6: the real run path with a fake player, through main()
            def player(report, rc, then=""):
                put(g["EXE"], "#!/bin/sh\nwhile [ \"$1\" != -sfbenchout ]; do shift; done\n"
                    f"printf '%s\\n' '{report}' > \"$2\"\n{then}\nexit {rc}\n")
                os.chmod(g["EXE"], 0o755)
            player("avg 1", 0)
            popened.clear(); lanes.clear()
            rc, out = run("--only", "smoke", "--dir", f"{td}/good")
            check(rc == 0 and os.path.exists(g["LANE"]), "F6 a missing lane directory is made")
            check(len(lanes) == 1 and lanes[0].closed, "F6 the lane file is closed")
            check("caffeinate" in popened, "F6 a real run still starts caffeinate")
            player("avg 1", 3)
            rc, out = run("--only", "smoke", "--retries", "1", "--dir", f"{td}/crash")
            voided = sorted(os.listdir(f"{td}/crash/void"))
            check(rc == 5 and "player exited 3" in out, "F3 a non-zero exit with a report taints the run (exit 5 after retries)")
            check(len(voided) == 4, f"F4 both attempts' files kept in void/ ({len(voided)} of 4)")
            m = json.loads(read_text(os.path.join(td, "crash/void", [n for n in voided if n.endswith(".json")][0])))
            check(m["rc"] == 3 and "locked_end" in m and "batt_end" in m, "F3 rc, locked_end and batt_end are in the meta")
            player("skipped to 9:00, THE MATCH WAS OVER", 1)
            rc, out = run("--only", "smoke", "--dir", f"{td}/dead")
            check(rc == 7 and "attempt 2" not in out, "F3 a dead run that exits non-zero stops with exit 7, no retries")
            player("avg 1", 0, f"rm '{g['SEAL']}'")
            rc, out = run("--only", "smoke", "--dir", f"{td}/gone")
            check(rc == 6, "F6 a build that vanishes during a pair still stops with exit 6")

            # F4: names
            time.strftime = lambda fmt, *a: "0101_000000"
            ad = f"{td}/arch"
            names = []
            for i in range(3):
                names.append(archive_path(ad, "abc")); put(names[-1], str(i))
            check(len(set(names)) == 3 and [read_text(n) for n in names] == ["0", "1", "2"], "F4 archive_path never reuses a name")
            vd = f"{td}/void"
            for text in ("first", "second", "third"):
                put(f"{vd}/far1_on.txt", text); void_pair(vd, "far1")
            kept = sorted(read_text(f"{vd}/void/{n}") for n in os.listdir(f"{vd}/void"))
            check(kept == ["first", "second", "third"], "F4 voids within one second keep every copy")
            time.strftime = real[2]

            # F5: probes
            check(keep["sh"]("/nonexistent/probe") == "" and keep["sh"]("sleep", "5", timeout=0.2) == "",
                  "F5 sh: a missing or hung probe reads empty")
            for raw, want in (("{ 1.25 2 3 }", 1.25), ("", None), ("{ bad }", None)):
                probe["sysctl"] = raw
                check(load1() == want, f"F5 load1({raw!r}) = {want}")
            real_quiet = keep["quiet_reason"]; g["SETTLE_GAP"] = 0
            probe["sysctl"], probe["ps"] = "{ 9.0 1 1 }", " 1.0 /sbin/launchd\n"
            check(real_quiet() is None, "F5 a high load alone does not hold a run")
            probe["ps"] = " 90.0 /usr/local/bin/busy\n"
            check((real_quiet() or "").startswith("foreign cpu 90%"), "F5 a busy foreign program holds a run, Editor or not")
            probe["ps"] = "/x/Builds/lab/place0.app/Contents/MacOS/Quenchstone -batchmode -sflab A.Run\n 1.0 /sbin/launchd\n"
            check("a windowless player" in (real_quiet() or ""), "F5 a trial in a windowless player holds a run")
            probe["ps"] = ""
            check(real_quiet() == "ps unreadable", "F5 quiet_reason: an empty ps is not a quiet Mac")
            asked = []
            g.update(ALLOW_EDITOR=True, queue=lambda *a: (asked.append(a[0]), (1, "stub"))[1])
            quiet(take_turn, "p", 1, argparse.Namespace(fake=False), lambda: False)
            check(asked == ["window"], "F5 an empty ps still asks for the Editor window")
            g.update(ALLOW_EDITOR=False, queue=keep["queue"])
            on = '"kCGSSessionOnConsoleKey"'
            for raw, want, what in ((f'[{{{on}: true, "CGSSessionScreenIsLocked" : true}}]', True, "locked, spaced"),
                                    (f'[{{{on}:true}}]', False, "unlocked"),
                                    (f'[{{{on}:false,"CGSSessionScreenIsLocked":true}},{{{on}:true}}]', False, "another user locked"),
                                    ("", None, "empty"), ("not json", None, "not json"), ("[]", None, "no users")):
                check(parse_screen_locked(raw) is want, f"F5 lock parse: {what} -> {want}")

            # F6: no build
            if os.path.exists(g["SEAL"]): os.unlink(g["SEAL"])
            before = tree(dirty)
            check(build_id(False) is None, "F6 no build has no id")
            rc, out = run("--only", "far", "--dir", dirty)
            check(rc == 2 and tree(dirty) == before and "no player build" in out, "F6 no build: exit 2, the journal left alone")
    finally:
        subprocess.run, subprocess.Popen, time.strftime, os.replace = real
        g.update(keep)
        for x, h in handlers.items(): signal.signal(x, h)
        if env is not None: os.environ["SF_FPS_QUEUE"] = env
    print(f"fps_batch selftest: {count - len(failed)}/{count} ok")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
