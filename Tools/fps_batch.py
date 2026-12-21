#!/usr/bin/env python3
"""Resumable fps pairs for the player benchmark (mirrored A/B, back to back).

  python3 Tools/fps_batch.py [--budget-min N] [--dir DIR] [--only NAME ...] [--dry-run] [--fake] [--selftest]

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
  and the build id per run. --dry-run: plan and guard check only, no launch or disk changes. --fake:
  sleeps 2 s a run and writes a made-up report, to test the journal (use with --dir /tmp/x). --selftest:
  fast isolated checks in a temp directory.
"""
import argparse, fcntl, hashlib, json, os, re, shutil, subprocess, sys, tempfile, time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
APP = os.path.join(ROOT, "Builds/Quenchstone.app")
EXE = os.path.join(APP, "Contents/MacOS/Quenchstone")
DLL = os.path.join(APP, "Contents/Resources/Data/Managed/Assembly-CSharp.dll")
LANE = os.path.join(ROOT, ".git/sf_queue/player.lock")
FOREIGN = re.compile(r"playwright|firefox|chromium|headless", re.I)
CPU_OK = ("Quenchstone", "WindowServer", "coreaudiod", "kernel_task", "caffeinate", "claude", "python", "Python",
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


def sh(*a, timeout=15):
    try:
        return subprocess.run(a, capture_output=True, text=True, timeout=timeout, errors="replace").stdout or ""
    except (OSError, subprocess.SubprocessError):
        return ""


def write_text_atomic(path, text):
    tmp = f"{path}.{os.getpid()}.tmp"
    try:
        with open(tmp, "w", encoding="utf-8") as f:
            f.write(text)
            f.flush()
            os.fsync(f.fileno())
        os.replace(tmp, path)
    finally:
        if os.path.exists(tmp):
            try:
                os.unlink(tmp)
            except OSError:
                pass


def write_json_atomic(path, obj):
    write_text_atomic(path, json.dumps(obj, indent=1) + "\n")


def read_json(path):
    with open(path, encoding="utf-8") as f:
        return json.load(f)


def parse_screen_locked(console_json):
    """True, False, or None when unread from `plutil -extract IOConsoleUsers json`."""
    try:
        users = json.loads(console_json)
    except (TypeError, ValueError):
        return None
    if not isinstance(users, list):
        return None
    on = [u for u in users if isinstance(u, dict) and u.get("kCGSSessionOnConsoleKey")] or [
        u for u in users if isinstance(u, dict)
    ]
    if not on:
        return None
    return any(bool(u.get("CGSSessionScreenIsLocked")) for u in on)


def screen_locked():
    return parse_screen_locked(sh("sh", "-c", "ioreg -n Root -d1 -a | plutil -extract IOConsoleUsers json -o - -"))


def load1():
    parts = sh("sysctl", "-n", "vm.loadavg").split()
    if len(parts) < 2:
        return None
    try:
        return float(parts[1])
    except ValueError:
        return None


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


def foreign_cpu():
    return sum(p for p, c in procs() if not any(k in os.path.basename(c) for k in CPU_OK))


def front_name():
    m = re.search(r'"([^"]+)"', sh("lsappinfo", "info", "-only", "name", sh("lsappinfo", "front").strip()))
    return m.group(1) if m else "?"


def quiet_reason():
    if editor_open(): return "Unity Editor open"
    f = foreign_names()
    if f: return "foreign process " + ",".join(f)
    l = load1()
    if l is None: return "load1 unreadable"
    if l > 1.5: return f"load1 {l:.2f} > 1.5"
    return None


def build_id(fake):
    if fake: return "fake"
    if not os.path.isfile(DLL):
        return None
    h = hashlib.sha1()
    with open(DLL, "rb") as f:
        for ch in iter(lambda: f.read(1 << 20), b""): h.update(ch)
    return h.hexdigest()[:12]


def log(m):
    print(time.strftime("%H:%M:%S"), m, flush=True)


def stop_player(p, timeout=10):
    if p.poll() is not None:
        return
    try:
        p.terminate()
        p.wait(timeout=timeout)
    except subprocess.TimeoutExpired:
        p.kill()
        try:
            p.wait(timeout=5)
        except subprocess.TimeoutExpired:
            pass
    except OSError:
        pass


def archive_path(d, old_bid):
    base = os.path.join(d, f"journal.{old_bid}.json")
    if not os.path.exists(base):
        return base
    stamp = time.strftime("%Y%m%d_%H%M%S")
    cand = os.path.join(d, f"journal.{old_bid}.{stamp}.json")
    n = 1
    while os.path.exists(cand):
        n += 1
        cand = os.path.join(d, f"journal.{old_bid}.{stamp}_{n}.json")
    return cand


def batt_line():
    return " ".join(sh("pmset", "-g", "batt").split("\n")[:2]).replace("\t", " ")


def run_one(d, pair, variant, secs, flags, a, bid):
    base = f"{pair}_{variant}"
    out = os.path.join(d, base + ".txt")
    locked_start = screen_locked()
    meta = {"pair": pair, "variant": variant, "secs": secs, "flags": flags, "build": bid,
            "start": time.strftime("%F %T"), "batt": batt_line(), "locked": locked_start,
            "samples": [], "taint": []}
    if locked_start:
        log(f"{base}: warning: screen is locked (caps player at 20 fps)")
    if a.fake:
        sleep_s = getattr(a, "fake_sleep", 2.0)
        if sleep_s > 0:
            time.sleep(sleep_s)
        write_text_atomic(out, f"run: -sfbench {secs} fake\navg 24.00 ms (41.7 fps)\nlowest render scale 0.80, average 0.90\n")
        meta["rc"] = 0
        meta["end"] = time.strftime("%F %T")
        write_json_atomic(os.path.join(d, base + ".meta.json"), meta)
        return meta
    cmd = [EXE, "-sfbench", str(secs), "-sfplay", "-sfmute", *flags, "-sfbenchout", out]
    p = subprocess.Popen(cmd, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    t0 = time.time(); opened = False; notfront = 0; hot = 0
    try:
        while p.poll() is None:
            time.sleep(15)
            t = time.time() - t0
            if not opened and t >= 12:
                try:
                    subprocess.run(["open", "-a", APP], timeout=10, capture_output=True)
                except (OSError, subprocess.SubprocessError):
                    pass
                opened = True
            if t < 25: continue
            fn, fc, ed = foreign_names(), foreign_cpu(), editor_open()
            fr = front_name()
            meta["samples"].append({"t": int(t), "load1": load1(), "foreign_cpu": fc, "front": fr})
            if fn: meta["taint"].append(f"foreign process {fn} at {int(t)} s")
            if ed: meta["taint"].append(f"Unity Editor open at {int(t)} s")
            hot = hot + 1 if fc > 80 else 0
            if hot >= 2: meta["taint"].append(f"foreign cpu {fc:.0f}% at {int(t)} s")
            notfront = notfront + 1 if "Quenchstone" not in fr else 0
            if notfront >= 2: meta["taint"].append(f"player not in front ({fr}) at {int(t)} s")
            if meta["taint"] and (ed or fn):  # a clear intruder: stop at once, the pair is void anyway
                stop_player(p); break
    except BaseException:
        stop_player(p)
        raise
    meta["rc"] = p.returncode
    meta["locked_end"] = screen_locked()
    meta["batt_end"] = batt_line()
    meta["end"] = time.strftime("%F %T")
    if meta["locked_end"] and not locked_start:
        log(f"{base}: warning: screen locked during run (caps player at 20 fps)")
    if p.returncode not in (0, None) and not meta["taint"]:
        meta["taint"].append(f"player exited {p.returncode}")
    if not os.path.exists(out) and not meta["taint"]:
        meta["taint"].append("no report written")
    write_json_atomic(os.path.join(d, base + ".meta.json"), meta)
    return meta


def void_pair(d, pair):
    v = os.path.join(d, "void"); os.makedirs(v, exist_ok=True)
    stamp = time.strftime("%m%d_%H%M%S")
    for f in sorted(os.listdir(d)):
        src = os.path.join(d, f)
        if f.startswith(pair + "_") and os.path.isfile(src):
            dst = os.path.join(v, f"{stamp}_{f}")
            n = 1
            while os.path.exists(dst):
                n += 1
                dst = os.path.join(v, f"{stamp}_{n}_{f}")
            shutil.move(src, dst)


def run_batch(a):
    d = a.dir
    jp = os.path.join(d, "journal.json")
    bid = build_id(a.fake)
    if bid is None:
        log(f"missing player binary: {DLL}")
        return 2
    if not a.dry_run:
        os.makedirs(d, exist_ok=True)
    j = read_json(jp) if os.path.exists(jp) else {"build": bid, "pairs": {}}
    build_changed = j["build"] != bid
    if build_changed:
        if a.dry_run:
            log(f"dry-run: build changed ({j['build']} -> {bid}): would archive old journal")
        else:
            dst = archive_path(d, j["build"])
            log(f"build changed ({j['build']} -> {bid}): old journal archived to {os.path.basename(dst)}")
            shutil.move(jp, dst)
        j = {"build": bid, "pairs": {}}
    todo = [p for p in plan(a.only) if p[0] not in j["pairs"]]
    entries = os.listdir(d) if os.path.isdir(d) else []
    # a pair with files but no journal entry is half-finished: void it
    for name, *_ in todo:
        if any(f.startswith(name + "_") for f in entries):
            if a.dry_run:
                log(f"dry-run: {name}: half-finished, would void")
            else:
                log(f"{name}: half-finished, voided"); void_pair(d, name)
    log(f"build {bid}; done: {sorted(j['pairs'])}; todo: " +
        ", ".join(f"{n} ({pair_cost_min(s):.0f} min)" for n, _, s, _ in todo))
    log(f"budget: {a.budget_min or 'none'} min; quiet now: {quiet_reason() or 'yes'}; front: {front_name()}")
    if a.dry_run: return 0
    lane_dir = os.path.dirname(LANE)
    if lane_dir:
        os.makedirs(lane_dir, exist_ok=True)
    lane = open(LANE, "a+")
    try:
        try: fcntl.flock(lane, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except OSError: log("player lane busy"); return 9
        lane.seek(0); lane.truncate(); lane.write(f"pid {os.getpid()} session fps-batch what fps pairs\n"); lane.flush()
        if not a.fake:
            subprocess.Popen(["caffeinate", "-dims", "-w", str(os.getpid())])
        t_start = time.time()
        for name, s, secs, order in todo:
            cost = pair_cost_min(secs)
            if a.budget_min and (time.time() - t_start) / 60 + cost > a.budget_min:
                log(f"{name} ({cost:.0f} min) does not fit the budget: stop"); break
            ok = False
            for attempt in range(a.retries + 1):
                w0 = time.time()
                while not a.fake and (r := quiet_reason()):
                    if time.time() - w0 > a.quiet_wait_min * 60:
                        log(f"quiet wait over {a.quiet_wait_min:.0f} min ({r}): stop"); return 4
                    time.sleep(20)
                if a.budget_min and (time.time() - t_start) / 60 + cost > a.budget_min:
                    log(f"{name}: no time left after waiting: stop"); return 0
                log(f"{name} attempt {attempt + 1}: {order[0]} then {order[1]}")
                metas = []
                for v in order:
                    flags = dict(SETS[s][1])[v]
                    m = run_one(d, name, v, secs, flags, a, bid); metas.append(m)
                    if m["taint"]: break
                    if not a.fake: time.sleep(20)
                if all(not m["taint"] for m in metas) and len(metas) == 2:
                    j["pairs"][name] = {"order": order, "secs": secs, "done": time.strftime("%F %T"),
                                        "files": [f"{name}_{v}.txt" for v in order]}
                    write_json_atomic(jp, j); ok = True
                    log(f"{name} done"); break
                log(f"{name} tainted: {[t for m in metas for t in m['taint']][:3]}; voided, rerun whole")
                void_pair(d, name)
            if not ok: log(f"{name} failed {a.retries + 1} times: stop"); return 5
        log("finished" if not [p for p in plan(a.only) if p[0] not in j["pairs"]] else "stopped with pairs left")
        return 0
    finally:
        lane.close()


def selftest():
    """Fast isolated checks in a temp directory; touches neither Builds/ nor .git/sf_queue/."""
    global LANE, DLL, run_one, sh
    checks = 0

    def ok(cond, msg):
        nonlocal checks
        if not cond:
            raise AssertionError(msg)
        checks += 1

    # 1. plan() order, mirroring, --only
    full = plan(None)
    ok([p[0] for p in full] == ["far1", "far2", "rub1", "rub2", "mech1", "mech2"], "full plan order")
    ok(full[0][3] == ["on", "off"] and full[1][3] == ["off", "on"], "mirrored pair order")
    ok([p[0] for p in plan(["rub"])] == ["rub1", "rub2"], "--only filter")

    # 2. parse_screen_locked() whitespace, console user selection, invalid inputs
    ok(parse_screen_locked('[{"kCGSSessionOnConsoleKey":true,"CGSSessionScreenIsLocked":true}]') is True, "locked compact")
    ok(parse_screen_locked('[{"kCGSSessionOnConsoleKey": true, "CGSSessionScreenIsLocked" : true}]') is True, "locked spaced")
    ok(parse_screen_locked('[{"kCGSSessionOnConsoleKey":true}]') is False, "unlocked absent key")
    ok(parse_screen_locked(
        '[{"kCGSSessionOnConsoleKey":false,"CGSSessionScreenIsLocked":true},{"kCGSSessionOnConsoleKey":true}]'
    ) is False, "ignores non-console locked session")
    ok(parse_screen_locked("") is None and parse_screen_locked("not json") is None and parse_screen_locked("[]") is None, "invalid console json")

    orig_lane, orig_dll, orig_run_one, orig_sh = LANE, DLL, run_one, sh
    try:
        with tempfile.TemporaryDirectory(prefix="sf_fps_batch_test_") as td:
            LANE = os.path.join(td, "sf_queue", "player.lock")

            # 3. load1() malformed output handling
            sh = lambda *a, timeout=15: "{ 1.25 2.00 3.00 }\n"
            ok(load1() == 1.25, "load1 valid")
            sh = lambda *a, timeout=15: ""
            ok(load1() is None, "load1 empty")
            sh = lambda *a, timeout=15: "{ bad }\n"
            ok(load1() is None, "load1 invalid")
            sh = orig_sh

            # 4. atomic JSON write leaves no .tmp
            jp = os.path.join(td, "sample.json")
            write_json_atomic(jp, {"ok": True})
            ok(read_json(jp) == {"ok": True}, "atomic json round-trip")
            ok(not any(f.endswith(".tmp") for f in os.listdir(td)), "no stray .tmp")

            # 5. archive_path() never overwrites existing archive
            a1 = archive_path(td, "abc")
            write_text_atomic(a1, "old1")
            a2 = archive_path(td, "abc")
            ok(a1 != a2 and not os.path.exists(a2), "archive_path avoids collision")

            # 6. void_pair() never overwrites earlier voided copy
            vd = os.path.join(td, "vdir"); os.makedirs(vd)
            write_text_atomic(os.path.join(vd, "far1_on.txt"), "first")
            void_pair(vd, "far1")
            write_text_atomic(os.path.join(vd, "far1_on.txt"), "second")
            void_pair(vd, "far1")
            voided = sorted(os.listdir(os.path.join(vd, "void")))
            ok(len(voided) == 2, f"void_pair kept both files: {voided}")

            # 7. --dry-run does not create missing dir or mutate existing files
            missing = os.path.join(td, "missing")
            args = argparse.Namespace(dir=missing, only=["far"], budget_min=0, retries=1,
                                      quiet_wait_min=0, dry_run=True, fake=True, fake_sleep=0.0)
            ok(run_batch(args) == 0 and not os.path.exists(missing), "dry-run leaves missing dir absent")

            dirty = os.path.join(td, "dirty"); os.makedirs(dirty)
            write_json_atomic(os.path.join(dirty, "journal.json"), {"build": "oldbuild", "pairs": {}})
            write_text_atomic(os.path.join(dirty, "far1_on.txt"), "partial")
            args.dir = dirty
            ok(run_batch(args) == 0, "dry-run exit 0")
            ok(os.path.exists(os.path.join(dirty, "journal.json")), "dry-run keeps journal.json")
            ok(os.path.exists(os.path.join(dirty, "far1_on.txt")), "dry-run keeps partial file")
            ok(not os.path.exists(os.path.join(dirty, "void")), "dry-run creates no void dir")

            # 8. missing player DLL exits cleanly with 2
            DLL = os.path.join(td, "no_such.dll")
            args_real = argparse.Namespace(dir=os.path.join(td, "real"), only=["far"], budget_min=0, retries=0,
                                           quiet_wait_min=0, dry_run=True, fake=False, fake_sleep=0.0)
            ok(run_batch(args_real) == 2, "missing DLL exits 2")
            DLL = orig_dll

            # 9. fake run, archive old build, void half-finished pair, resume skips finished
            args_run = argparse.Namespace(dir=dirty, only=["far"], budget_min=0, retries=1,
                                          quiet_wait_min=0, dry_run=False, fake=True, fake_sleep=0.0)
            ok(run_batch(args_run) == 0, "fake run succeeds")
            j = read_json(os.path.join(dirty, "journal.json"))
            ok(j["build"] == "fake" and sorted(j["pairs"]) == ["far1", "far2"], "journal records far1/far2")
            ok(os.path.exists(os.path.join(dirty, "journal.oldbuild.json")), "old journal archived")
            ok(os.path.isdir(os.path.join(dirty, "void")), "partial file voided on real run")
            m = read_json(os.path.join(dirty, "far1_on.meta.json"))
            ok(m["build"] == "fake" and m["rc"] == 0, "meta carries build and rc")
            # Re-run skips finished pairs
            before_done = j["pairs"]["far1"]["done"]
            ok(run_batch(args_run) == 0, "resume run succeeds")
            ok(read_json(os.path.join(dirty, "journal.json"))["pairs"]["far1"]["done"] == before_done, "resume skips done")

            # 10. taint triggers void + retry exhaustion exit 5
            tainted_dir = os.path.join(td, "tainted")
            calls = []
            def fake_taint_run(d, pair, variant, secs, flags, a, bid):
                calls.append((pair, variant))
                p = os.path.join(d, f"{pair}_{variant}.txt")
                write_text_atomic(p, "bad")
                return {"pair": pair, "variant": variant, "build": bid, "taint": ["injected taint"]}
            run_one = fake_taint_run
            args_t = argparse.Namespace(dir=tainted_dir, only=["far"], budget_min=0, retries=1,
                                        quiet_wait_min=0, dry_run=False, fake=True, fake_sleep=0.0)
            ok(run_batch(args_t) == 5, "tainted pair exhausts retries with exit 5")
            ok(len(calls) == 2, f"taint stops pair after first variant on each attempt: {calls}")
            ok(len(os.listdir(os.path.join(tainted_dir, "void"))) == 2, "tainted outputs moved to void/")
    finally:
        LANE, DLL, run_one, sh = orig_lane, orig_dll, orig_run_one, orig_sh

    print(f"fps_batch selftest: OK ({checks} checks)")
    return 0


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--budget-min", type=float, default=0)
    ap.add_argument("--dir", default=os.path.join(ROOT, "Builds/fps_batch_2026-12"))
    ap.add_argument("--only", nargs="*", choices=ORDER)
    ap.add_argument("--retries", type=int, default=2)
    ap.add_argument("--quiet-wait-min", type=float, default=40)
    ap.add_argument("--dry-run", action="store_true")
    ap.add_argument("--fake", action="store_true")
    ap.add_argument("--selftest", action="store_true")
    a = ap.parse_args()
    if a.selftest:
        return selftest()
    return run_batch(a)


if __name__ == "__main__":
    sys.exit(main())
