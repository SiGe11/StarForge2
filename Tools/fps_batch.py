#!/usr/bin/env python3
"""Resumable fps pairs for the player benchmark (mirrored A/B, back to back).

  python3 Tools/fps_batch.py [--budget-min N] [--dir DIR] [--only NAME ...] [--dry-run] [--fake]

Unit = one pair (A then B, same build, same minutes). The 4-run mirror a/b/b/a is two pairs
(`x1` = A,B and `x2` = B,A). Results live in Builds/fps_batch_2026-12/ (git-ignored): one report
`<pair>_<variant>.txt` and `.meta.json` per run, `journal.json` for finished pairs.
- A pair starts only if elapsed + its cost fits --budget-min (none: run until done).
- Restart skips finished pairs; a half-finished pair is voided (moved to void/) and rerun whole.
- A different player build (sha1 of the app's CodeResources: scripts, shaders, assets, settings) archives the old journal, and a
  player rebuilt between or during pairs stops the batch (exit 6): pairs never mix builds.
- Guards: no Unity Editor, Playwright/Firefox/Chromium/headless; load1 <= 2.0 before a run (waits up to
  --quiet-wait-min, then stops). Every 15 s during a run: foreign process, foreign CPU, player not in
  front; a tainted run voids its pair, which is rerun (up to --retries times).
- One pair, then a gap (the author's card, 2026-12-22): with the Editor open every attempt takes its own Editor
  window through the job queue (`queue.py window`, behind the jobs already waiting) and gives it back after the
  pair, with the player lane (.git/sf_queue/player.lock), so others wait for one pair at most. Mac not quiet or
  lane not free within QUIET_IN_TURN min: the turn goes back and is asked for again. Take no window of your own
  round a batch: the first give-back would end it.
- `caffeinate -dims -w <own pid>`, -sfmute, pmset and the build id per run. A stopped batch (TERM, HUP, Ctrl-C)
  ends its player and gives its turn back. --dry-run: plan and guard check only: no launch, nothing written or moved. --fake: sleeps 2 s a run
  and writes a made-up report, to test the journal (use with --dir /tmp/x).
"""
import argparse, fcntl, hashlib, json, os, re, shlex, shutil, signal, subprocess, sys, time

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
    "smoke": (20, [("plain", [])]),      # does a benchmark still run and report: no fps number
    # its controls: nothing switched must read 0, the scale (0.64 of the pixels) must read a clear cost
    "abscale": (200, [("ab", FAR + ["-sfholdscale", "1.0", "-sfab", "scale"])]),
    "abnull": (420, [("ab", FAR + ["-sfholdscale", "1.0", "-sfab", "none"])]),
}
ORDER = ["far", "rub", "mech"]
QUEUE = shlex.split(os.environ.get("SF_FPS_QUEUE") or "") or [sys.executable, os.path.join(ROOT, "Tools/queue.py")]
QUIET_IN_TURN = 10               # min a turn waits for a quiet Mac before the Editor goes back to the queue
OVERHEAD = 12 + 20 + 25          # warm-up before open -a, gap after, start/quit margin (s)
SKIP_COST = 75                   # what -sfskipto mech takes to play the match's start, and its longer warm-up (s)


def cost_min(name, order):
    secs, vs = SETS[name]
    return sum(secs + OVERHEAD + (SKIP_COST if SKIP[0] in dict(vs)[v] else 0) for v in order) / 60.0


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


def sh(*a):
    return subprocess.run(a, capture_output=True, text=True).stdout


def load1():
    return float(sh("sysctl", "-n", "vm.loadavg").split()[1])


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
    return sorted({os.path.basename(c) for _, c in procs() if FOREIGN.search(c)})


def foreign_cpu(unity=True):
    return sum(p for p, c in procs() if not any(k in os.path.basename(c) for k in CPU_OK)
               and (unity or "Unity" not in os.path.basename(c)))


def settled():
    """Mean over 6 samples 5 s apart: non-Unity foreign CPU <= 20 %, Unity (idle Editor) <= 40 %."""
    o = u = 0.0
    for i in range(6):
        t = foreign_cpu(); n = foreign_cpu(False); o += n; u += t - n
        if i < 5: time.sleep(5)
    return o / 6 <= 20 and u / 6 <= 40, o / 6, u / 6


def front_name():
    m = re.search(r'"([^"]+)"', sh("lsappinfo", "info", "-only", "name", sh("lsappinfo", "front").strip()))
    return m.group(1) if m else "?"


ALLOW_EDITOR = False   # --allow-editor: an idle Editor may stay open (its CPU still counts as foreign load)


def quiet_reason():
    if editor_open() and not ALLOW_EDITOR: return "Unity Editor open"
    if ALLOW_EDITOR:
        ok, o, u = settled()
        if not ok: return f"foreign cpu {o:.0f}% + Editor {u:.0f}% (6-sample mean)"
    f = foreign_names()
    if f: return "foreign process " + ",".join(f)
    l = load1()
    if l > 2.0: return f"load1 {l:.2f} > 2.0"
    return None


def build_id(fake):
    if fake: return "fake"
    h = hashlib.sha1()
    files = [SEAL] if os.path.exists(SEAL) else sorted(os.path.join(r, f) for r, _, fs in os.walk(DATA) for f in fs)
    for p in files:
        with open(p, "rb") as f:
            for ch in iter(lambda: f.read(1 << 20), b""): h.update(ch)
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
    need = (lambda: bool(os.environ.get("SF_FPS_QUEUE"))) if a.fake else (lambda: editor_open() and ALLOW_EDITOR)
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
    txt = open(path, errors="ignore").read()
    if m := re.search(r"^skipped to .*(THE MATCH WAS OVER|not down|Mechs lost, lost).*$", txt, re.M): return m[0]
    if m := re.search(r"^A/B.*(NOT RUN|NOT READ).*$", txt, re.M): return m[0]
    return None


def headline(path):
    return [l for l in open(path, errors="ignore").read().splitlines()
            if re.match(r"avg |A/B (?!frames)|skipped to|lowest render scale", l) or "worst 5 s" in l]


def run_one(d, pair, variant, secs, flags, a):
    base = f"{pair}_{variant}"
    out = os.path.join(d, base + ".txt")
    meta = {"pair": pair, "variant": variant, "secs": secs, "flags": flags, "start": time.strftime("%F %T"),
            "batt": " ".join(sh("pmset", "-g", "batt").split("\n")[:2]).replace("\t", " "),
            "locked": '"CGSSessionScreenIsLocked":true' in sh("sh", "-c", "ioreg -n Root -d1 -a | plutil -extract IOConsoleUsers json -o - -"),
            "samples": [], "taint": []}
    if a.fake:
        time.sleep(2)
        open(out, "w").write(f"run: -sfbench {secs} fake\navg 24.00 ms (41.7 fps)\nlowest render scale 0.80, average 0.90\n")
        meta["end"] = time.strftime("%F %T")
        json.dump(meta, open(os.path.join(d, base + ".meta.json"), "w"), indent=1)
        return meta
    cmd = [EXE, "-sfbench", str(secs), "-sfplay", "-sfmute", *flags, "-sfbenchout", out]
    p = subprocess.Popen(cmd, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    t0 = time.time(); opened = False; notfront = 0; hot = 0
    try:
        while p.poll() is None:
            time.sleep(15)
            t = time.time() - t0
            if not opened and t >= 12:
                subprocess.run(["open", "-a", APP]); opened = True
            if t < 25: continue
            fn, fc, ed = foreign_names(), foreign_cpu(), editor_open()
            fr = front_name()
            meta["samples"].append({"t": int(t), "load1": load1(), "foreign_cpu": fc, "front": fr})
            if fn: meta["taint"].append(f"foreign process {fn} at {int(t)} s")
            if ed and not ALLOW_EDITOR: meta["taint"].append(f"Unity Editor open at {int(t)} s")
            hot = hot + 1 if fc > 80 else 0
            if hot >= 2: meta["taint"].append(f"foreign cpu {fc:.0f}% at {int(t)} s")
            notfront = notfront + 1 if "Quenchstone" not in fr else 0
            if notfront >= 2: meta["taint"].append(f"player not in front ({fr}) at {int(t)} s")
            if meta["taint"] and ((ed and not ALLOW_EDITOR) or fn):  # a clear intruder: stop at once, the pair is void anyway
                p.terminate(); p.wait(); break
    finally:
        if p.poll() is None: p.terminate(); p.wait()
    meta["end"] = time.strftime("%F %T")
    if not os.path.exists(out) and not meta["taint"]: meta["taint"].append("no report written")
    if not meta["taint"] and (why := dead_run(out)): meta["dead"] = why
    json.dump(meta, open(os.path.join(d, base + ".meta.json"), "w"), indent=1)
    return meta


def void_pair(d, pair):
    v = os.path.join(d, "void"); os.makedirs(v, exist_ok=True)
    stamp = time.strftime("%m%d_%H%M%S")
    for f in os.listdir(d):
        if f.startswith(pair + "_") and os.path.isfile(os.path.join(d, f)):
            shutil.move(os.path.join(d, f), os.path.join(v, f"{stamp}_{f}"))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--budget-min", type=float, default=0)
    ap.add_argument("--dir", default=os.path.join(ROOT, "Builds/fps_batch_2026-12"))
    ap.add_argument("--only", nargs="*", choices=list(SETS))
    ap.add_argument("--retries", type=int, default=2)
    ap.add_argument("--quiet-wait-min", type=float, default=40)
    ap.add_argument("--allow-editor", action="store_true", help="an idle Editor may stay open")
    ap.add_argument("--dry-run", action="store_true")
    ap.add_argument("--fake", action="store_true")
    a = ap.parse_args()
    global ALLOW_EDITOR
    ALLOW_EDITOR = a.allow_editor
    d = a.dir; os.makedirs(d, exist_ok=True)
    jp = os.path.join(d, "journal.json")
    bid = build_id(a.fake)
    j = json.load(open(jp)) if os.path.exists(jp) else {"build": bid, "pairs": {}}
    old = j["build"] if j["build"] != bid else None
    if old: j = {"build": bid, "pairs": {}}
    todo = [p for p in plan(a.only) if p[0] not in j["pairs"]]
    for name, *_ in plan(a.only):
        if name in j["pairs"]: log(f"{name}: already measured on this build, {j['pairs'][name]['done']}; not run again (another --dir measures afresh)")
    log(f"build {bid}; done: {sorted(j['pairs'])}; todo: " +
        ", ".join(f"{n} ({cost_min(s, o):.0f} min)" for n, s, _, o in todo))
    log(f"budget: {a.budget_min or 'none'} min; quiet now: {quiet_reason() or 'yes'}; front: {front_name()}")
    if a.dry_run: return 0
    if editor_open() and not ALLOW_EDITOR and not a.fake:
        log("Unity Editor open: --allow-editor lets it stay open idle; nothing run"); return 4
    if not todo: return 0
    if old:
        log(f"build changed ({old} -> {bid}): old journal archived")
        shutil.move(jp, os.path.join(d, f"journal.{old}.json"))
    # a pair with files but no journal entry is half-finished, or another build's: void it
    for name, *_ in todo:
        if any(f.startswith(name + "_") for f in os.listdir(d)):
            log(f"{name}: half-finished or an older build's, voided"); void_pair(d, name)
    lane = open(os.path.join(d, "player.lock") if a.fake else LANE, "a+")     # a fake run leaves the real lane alone
    for sig in (signal.SIGTERM, signal.SIGHUP, signal.SIGINT): signal.signal(sig, on_signal)
    try: return run_pairs(a, d, jp, j, bid, todo, lane)
    finally:
        for sig in (signal.SIGTERM, signal.SIGHUP, signal.SIGINT): signal.signal(sig, signal.SIG_IGN)
        give_back()


def not_ready(lane, a):
    """Why the pair cannot start yet: the player lane is taken, or the Mac is not quiet."""
    try: fcntl.flock(lane, fcntl.LOCK_EX | fcntl.LOCK_NB)
    except OSError: return "player lane busy"
    return None if a.fake else quiet_reason()


def run_pairs(a, d, jp, j, bid, todo, lane):
    subprocess.Popen(["caffeinate", "-dims", "-w", str(os.getpid())])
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
                while (r := not_ready(lane, a)) and time.time() - w0 < (6 if a.fake else QUIET_IN_TURN * 60):
                    time.sleep(1 if a.fake else 20)
                if r:
                    waited += (time.time() - w0) / 60
                    if waited >= a.quiet_wait_min:
                        log(f"quiet wait over {a.quiet_wait_min:.0f} min ({r}): stop"); return 4
                    log(f"{name}: not ready ({r}): the turn goes back"); continue
                lane.seek(0); lane.truncate(); lane.write(f"pid {os.getpid()} session fps-batch what fps {name}\n"); lane.flush()
                if late(cost):
                    log(f"{name}: no time left after waiting: stop"); return 0
                if (now := build_id(a.fake)) != bid:
                    log(f"{name}: the player was rebuilt while waiting ({bid} -> {now}): stop, start the batch again"); return 6
                tries += 1
                log(f"{name} attempt {tries}: {" then ".join(order)}")
                metas = []
                for v in order:
                    flags = dict(SETS[s][1])[v]
                    m = run_one(d, name, v, secs, flags, a); m["build"] = bid; metas.append(m)
                    json.dump(m, open(os.path.join(d, f"{name}_{v}.meta.json"), "w"), indent=1)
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
                json.dump(j, open(jp, "w"), indent=1); ok = True
                log(f"{name} done")
                for v in order:
                    for l in headline(os.path.join(d, f"{name}_{v}.txt")): print(f"    {v}: {l}", flush=True)
                break
            log(f"{name} tainted: {[t for m in metas for t in m['taint']][:3]}; voided, rerun whole")
            void_pair(d, name)
        if not ok: log(f"{name} failed {a.retries + 1} times: stop"); return 5
    log("finished" if not [p for p in plan(a.only) if p[0] not in j["pairs"]] else "stopped with pairs left")
    return 0


if __name__ == "__main__":
    sys.exit(main())
