#!/usr/bin/env python3
"""Resumable fps pairs for the player benchmark (mirrored A/B, back to back).

  python3 Tools/fps_batch.py [--budget-min N] [--dir DIR] [--only NAME ...] [--dry-run] [--fake]

Unit = one pair (A then B, same build, same minutes). The 4-run mirror a/b/b/a is two pairs
(`x1` = A,B and `x2` = B,A). Results live in Builds/fps_batch_2026-12/ (git-ignored): one report
`<pair>_<variant>.txt` and `.meta.json` per run, `journal.json` for finished pairs.
- A pair starts only if elapsed + its cost fits --budget-min (none: run until done).
- Restart skips finished pairs; a half-finished pair is voided (moved to void/) and rerun whole.
- A different player build (sha1 of Assembly-CSharp.dll) archives the old journal: pairs never mix builds.
- Guards: no Unity Editor, Playwright/Firefox/Chromium/headless; load1 <= 1.5 before a run (waits up to
  --quiet-wait-min, then stops). Every 15 s during a run: foreign process, foreign CPU, player not in
  front; a tainted run voids its pair, which is rerun (up to --retries times).
- Holds the player lane (.git/sf_queue/player.lock), `caffeinate -dims -w <own pid>`, -sfmute, pmset
  and the build id per run. --dry-run: plan and guard check only, no launch. --fake: sleeps 2 s a run
  and writes a made-up report, to test the journal (use with --dir /tmp/x).
"""
import argparse, fcntl, hashlib, json, os, re, shutil, subprocess, sys, time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
APP = os.path.join(ROOT, "Builds/Quenchstone.app")
EXE = os.path.join(APP, "Contents/MacOS/Quenchstone")
DLL = os.path.join(APP, "Contents/Resources/Data/Managed/Assembly-CSharp.dll")
LANE = os.path.join(ROOT, ".git/sf_queue/player.lock")
FOREIGN = re.compile(r"playwright|firefox|chromium|headless", re.I)
CPU_OK = ("Quenchstone", "WindowServer", "coreaudiod", "kernel_task", "caffeinate", "claude", "python", "Python",
          "Claude", "coreduetd", "AppleSunriseWLAN", "airportd", "Wi-Fi", "Finder", "ControlCenter", "corespotlightd", "suggestd",
          "ps", "lsappinfo", "sysctl", "pmset", "zsh", "bash", "Terminal", "launchd", "mds", "mds_stores", "mdworker")

FAR = ["-sflook", "0,0,150"]
# name: (secs, [(variant, extra flags)]) ; the pair is (first, second), x2 is the mirror
SETS = {
    "far":  (420, [("on", FAR), ("off", FAR + ["-sfnomarkers"])]),
    "rub":  (420, [("new", []), ("old", ["-sfoldrubble"])]),
    "mech": (740, [("on", []), ("off", ["-sfnomarkers"])]),
}
ORDER = ["far", "rub", "mech"]
OVERHEAD = 12 + 20 + 25          # warm-up before open -a, gap after, start/quit margin (s)


def pair_cost_min(secs):
    return 2 * (secs + OVERHEAD) / 60.0


def plan(only):
    out = []
    for s in ORDER:
        if only and s not in only:
            continue
        secs, vs = SETS[s]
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
    with open(DLL, "rb") as f:
        for ch in iter(lambda: f.read(1 << 20), b""): h.update(ch)
    return h.hexdigest()[:12]


def log(m):
    print(time.strftime("%H:%M:%S"), m, flush=True)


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
    meta["end"] = time.strftime("%F %T")
    if not os.path.exists(out) and not meta["taint"]: meta["taint"].append("no report written")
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
    ap.add_argument("--only", nargs="*", choices=ORDER)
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
    if j["build"] != bid:
        log(f"build changed ({j['build']} -> {bid}): old journal archived")
        shutil.move(jp, os.path.join(d, f"journal.{j['build']}.json"))
        j = {"build": bid, "pairs": {}}
    todo = [p for p in plan(a.only) if p[0] not in j["pairs"]]
    # a pair with files but no journal entry is half-finished: void it
    for name, *_ in todo:
        if any(f.startswith(name + "_") for f in os.listdir(d)):
            log(f"{name}: half-finished, voided"); void_pair(d, name)
    log(f"build {bid}; done: {sorted(j['pairs'])}; todo: " +
        ", ".join(f"{n} ({pair_cost_min(s):.0f} min)" for n, _, s, _ in todo))
    log(f"budget: {a.budget_min or 'none'} min; quiet now: {quiet_reason() or 'yes'}; front: {front_name()}")
    if a.dry_run: return 0
    lane = open(LANE, "a+")
    try: fcntl.flock(lane, fcntl.LOCK_EX | fcntl.LOCK_NB)
    except OSError: log("player lane busy"); return 9
    lane.seek(0); lane.truncate(); lane.write(f"pid {os.getpid()} session fps-batch what fps pairs\n"); lane.flush()
    subprocess.Popen(["caffeinate", "-dims", "-w", str(os.getpid())])
    t_start = time.time()
    for name, s, secs, order in todo:
        cost = pair_cost_min(secs)
        if a.budget_min and (time.time() - t_start) / 60 + cost > a.budget_min:
            log(f"{name} ({cost:.0f} min) does not fit the budget: stop"); break
        ok = False
        for attempt in range(a.retries + 1):
            w0 = time.time()
            while (r := quiet_reason()) and not a.fake:
                if time.time() - w0 > a.quiet_wait_min * 60:
                    log(f"quiet wait over {a.quiet_wait_min:.0f} min ({r}): stop"); return 4
                time.sleep(20)
            if a.budget_min and (time.time() - t_start) / 60 + cost > a.budget_min:
                log(f"{name}: no time left after waiting: stop"); return 0
            log(f"{name} attempt {attempt + 1}: {order[0]} then {order[1]}")
            metas = []
            for v in order:
                flags = dict(SETS[s][1])[v]
                m = run_one(d, name, v, secs, flags, a); m["build"] = bid; metas.append(m)
                json.dump(m, open(os.path.join(d, f"{name}_{v}.meta.json"), "w"), indent=1)
                if m["taint"]: break
                if not a.fake: time.sleep(20)
            if all(not m["taint"] for m in metas) and len(metas) == 2:
                j["pairs"][name] = {"order": order, "secs": secs, "done": time.strftime("%F %T"),
                                    "files": [f"{name}_{v}.txt" for v in order]}
                json.dump(j, open(jp, "w"), indent=1); ok = True
                log(f"{name} done"); break
            log(f"{name} tainted: {[t for m in metas for t in m['taint']][:3]}; voided, rerun whole")
            void_pair(d, name)
        if not ok: log(f"{name} failed {a.retries + 1} times: stop"); return 5
    log("finished" if not [p for p in plan(a.only) if p[0] not in j["pairs"]] else "stopped with pairs left")
    return 0


if __name__ == "__main__":
    sys.exit(main())
