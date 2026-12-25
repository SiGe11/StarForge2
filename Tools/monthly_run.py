#!/usr/bin/env python3
"""The monthly full-screen run: today's build against last month's, while the author is away from the Mac (about 75 min; he gives
two hours). It is the only test that needs the Mac to itself; everything else runs beside him (Tools/quiet_cost.py, the queue).

  python3 Tools/monthly_run.py ready            before he goes: builds today's player (Builds/quiet/month.app), checks what a run needs
  python3 Tools/monthly_run.py [--budget-min 120] [--dir DIR]      the run, once he says he is leaving; in the background
  python3 Tools/monthly_run.py report [DIR]     the report again (default: the newest run)
  python3 Tools/monthly_run.py accept [DIR]     today's build becomes the anchor: next month's run and `quiet_cost.py total` compare with it
  python3 Tools/monthly_run.py --selftest

In order: 20 s of each build (does each come up full screen and in front? else it stops there), the match pairs and the Mech pairs
(Tools/fps_batch.py: mirrored, guarded, each pair rerun when something else disturbed it), a flicker burst of each, today's
gallery with the HUD. Everything lands in Builds/monthly/<date>/ (git-ignored). A stopped run goes on: the same command with
its --dir plays only what is missing. Trials (Tools/lab.py) wait while a pair plays, and a pair waits for theirs. The Mac is kept awake while it runs, never after.
Passed: average 38 fps, worst 5 s 33 fps, the render scale within 0.02 and the average within 2 fps of last month's. A miss is the author's to judge: accept
only what passed or what he took.
Exit 0 passed, 1 missed a bar, 2 nothing to run with, else what the batch said (fps_batch.py).
"""
import argparse, fcntl, glob, json, os, re, shutil, signal, subprocess, sys, time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "Tools"))
import fps_batch, quiet_cost

HOME = os.path.join(ROOT, "Builds", "monthly")
AVG, WORST, SCALE, LOST = 38.0, 33.0, 0.02, 2.0
BURST = ["-sfquality", "high", "-sfburstat", "8", "-sfburstframes", "60", "-sfburst"]
GALLERY_MAX = 25 * 60


def newest():
    d = sorted(x for x in glob.glob(os.path.join(HOME, "*")) if os.path.isdir(x))
    return d[-1] if d else None


def numbers(path):
    """What the bars read, from a benchmark report; {} without one."""
    if not os.path.exists(path): return {}
    t = fps_batch.read_text(path)
    out = {}
    for key, pat in (("fps", r"^avg [\d.]+ ms \(([\d.]+) fps\)"), ("p99", r"^avg .*p99 ([\d.]+)"), ("worst5", r"worst 5 s ([\d.]+) fps"),
                     ("scale", r"lowest render scale [\d.]+, average ([\d.]+)"), ("long", r"longer ([\d.]+)%")):
        m = re.search(pat, t, re.M)
        if m: out[key] = float(m[1])
    m = re.search(r"resolution (\d+x\d+).*?, (\w+) at .*?display (\d+x\d+)", t)
    if m: out["screen"] = [m[1], m[2], m[3]]
    return out


def compare(d):
    """(report lines, passed). The bars are read on today's build; last month's stands beside it."""
    lines, passed, any_pair = [], True, False
    for name, title in (("month", "a match from its start, 420 s"), ("monthmech", "both Mechs down, 240 s")):
        got = {v: [n for n in (numbers(os.path.join(d, f"{name}{i}_{v}.txt")) for i in (1, 2)) if "fps" in n] for v in ("new", "old")}
        if not got["new"] or not got["old"]:
            lines.append(f"{title}: NOT RUN ({len(got['new'])} of today's, {len(got['old'])} of last month's)"); passed = False; continue
        any_pair = True
        mean = {v: {k: sum(n.get(k, 0) for n in ns) / len(ns) for k in ("fps", "p99", "worst5", "scale", "long")} for v, ns in got.items()}
        n, o = mean["new"], mean["old"]
        worst = min(x.get("worst5", 0) for x in got["new"])
        few = [f"only {len(x)} of 2 runs of {w}" for x, w in ((got["new"], "today's"), (got["old"], "last month's")) if len(x) < 2]
        bad = few + [w for w, miss in (("no render scale in a report", not n["scale"] or not o["scale"]), (f"average under {AVG:.0f}", n["fps"] < AVG), (f"worst 5 s under {WORST:.0f}", worst < WORST),
                                 (f"render scale down {o['scale'] - n['scale']:.2f}", n["scale"] < o["scale"] - SCALE),
                                 (f"{o['fps'] - n['fps']:.1f} fps slower", n["fps"] < o["fps"] - LOST)) if miss]
        passed &= not bad
        lines.append(f"{title}: {'MISSED: ' + ', '.join(bad) if bad else 'passed'}")
        for v, label in (("new", "today"), ("old", "last month")):
            m = mean[v]
            lines.append(f"  {label:10} {m['fps']:.1f} fps, worst 5 s {min(x.get('worst5', 0) for x in got[v]):.1f}, p99 {m['p99']:.1f} ms, render scale {m['scale']:.2f}, "
                         f"frames over 41.7 ms {m['long']:.2f}%  (runs: {', '.join('%.1f' % x['fps'] for x in got[v])})")
    for v, label in (("new", "today"), ("old", "last month")):
        p = os.path.join(d, f"burst_{v}.said")
        lines.append(f"flicker, {label}: " + (fps_batch.read_text(p).strip().split(" | ", 1)[-1] if os.path.exists(p) else "NOT RUN"))
    shots = glob.glob(os.path.join(d, "gallery", "*.png"))
    lines.append(f"gallery with the HUD: {len(shots)} pictures in {os.path.join(os.path.relpath(d, ROOT), 'gallery')}" + (": read them by eye" if shots else " (NOT RUN)"))
    return lines, passed and any_pair


def report(d):
    lines, passed = compare(d)
    text = f"Monthly run {os.path.basename(d)}: {'PASSED' if passed else 'MISSED A BAR OR NOT WHOLE'}\n" + "\n".join(lines) + "\n"
    fps_batch.write_text_atomic(os.path.join(d, "report.txt"), text)
    print(text, flush=True)
    return 0 if passed else 1


def lane_taken():
    """The player lane's holder, or None."""
    try:
        with open(quiet_cost.LANE, "a+") as f:
            f.seek(0); label = f.read().strip()
            fcntl.flock(f, fcntl.LOCK_EX | fcntl.LOCK_NB)
    except BlockingIOError: return label or "no label"
    except OSError: pass
    return None


def needs():
    """What stops a run now, told before he has left."""
    out = [f"no {n}.app in Builds/quiet: {how}" for n, how in (("month", "monthly_run.py ready"), (quiet_cost.ANCHOR, "quiet_cost.py snap anchor (the first month), then changes are measured from there"))
           if not os.path.isdir(os.path.join(quiet_cost.KEEP, n + ".app"))]
    if "AC Power" not in fps_batch.batt_line(): out.append("not on the charger")
    if fps_batch.screen_locked(): out.append("the screen is locked (a locked screen caps the player at 20 fps)")
    if quiet_cost.background_run.paused(): out.append("testing is paused (queue.py resume)")
    if who := lane_taken(): out.append(f"the player lane is taken ({who}): an evaluation, a league or a cost check goes on")
    if shutil.disk_usage(ROOT).free < 3 << 30: out.append("under 3 GB free")
    return out


def extra(d, name, app, flags, secs, longest):
    """One more full-screen run outside the pairs (a burst, the gallery), brought in front like theirs."""
    path, exe, _ = fps_batch.app_of([app])
    with quiet_cost.Lane("monthly " + name), open(os.path.join(d, name + ".log"), "w") as log:
        p = subprocess.Popen([exe, *(["-sfbench", str(secs)] if secs else []), "-sfplay", "-sfmute", *flags], stdout=log, stderr=log)
        try:
            time.sleep(12)
            subprocess.run(["open", "-a", path], timeout=20)
            return p.wait(longest)
        except subprocess.TimeoutExpired:
            return None
        finally:
            fps_batch.stop_player(p)


def run(d, budget):
    why = needs()
    if why:
        print("not run: " + "; ".join(why)); return 2
    os.makedirs(d, exist_ok=True)
    awake = subprocess.Popen(["caffeinate", "-dims", "-w", str(os.getpid())])
    t0 = time.time()
    batch = lambda sets, left: fps_batch.main(["--allow-editor", "--dir", d, "--budget-min", f"{left:.0f}", "--only", *sets])
    try:
        code = batch(["monthsmoke"], 15)
        if code: return code
        # Bursts and pictures of another build (a run begun again in the same folder) are not today's.
        fps_batch.PLAYED = fps_batch.apps(["month"])
        mark, build = os.path.join(d, "extras.build"), fps_batch.build_id(False)
        if not os.path.exists(mark) or fps_batch.read_text(mark) != build:
            for p in glob.glob(os.path.join(d, "burst_*.said")): os.remove(p)
            if os.path.isdir(os.path.join(d, "gallery")): shutil.move(os.path.join(d, "gallery"), os.path.join(d, time.strftime("gallery-before-%H%M%S")))
            fps_batch.write_text_atomic(mark, build)
        for v in ("new", "old"):
            n = numbers(os.path.join(d, f"monthsmoke1_{v}.txt"))
            if not n:
                print(f"stopped: the first short run of the {v} build left no report (its 15 min went on waiting for the queue or a quiet Mac?)"); return 3
            s = n.get("screen")
            if not s or s[0] != s[2] or "FullScreen" not in s[1]:
                print(f"stopped: the {v} build did not fill the screen ({s})"); return 3
        code = batch(["month", "monthmech"], budget - (time.time() - t0) / 60)
        for v, app in (("new", "@month"), ("old", "@" + quiet_cost.ANCHOR)):
            raw, said = os.path.join(d, f"burst_{v}.raw"), os.path.join(d, f"burst_{v}.said")
            if os.path.exists(said) or (time.time() - t0) / 60 > budget - 3: continue
            extra(d, f"burst_{v}", app, BURST + [raw], 22, 180)
            if os.path.exists(raw):
                r = subprocess.run([os.path.join(ROOT, "Tools", "py"), os.path.join(ROOT, "Tools", "analyse_burst.py"), raw], capture_output=True, text=True)
                if r.returncode == 0: fps_batch.write_text_atomic(said, r.stdout)
                os.remove(raw)          # 220 MB; its first frame and heat map stay
        left = budget * 60 - (time.time() - t0)
        if not glob.glob(os.path.join(d, "gallery", "*.png")) and left > 5 * 60:
            extra(d, "gallery", "@month", ["-sfgallery", os.path.join(d, "gallery")], 0, min(GALLERY_MAX, left))
        passed = report(d)
        return code or passed
    finally:
        awake.terminate()


def accept(d):
    """month.app, as measured in d, becomes the anchor."""
    now, anchor = (os.path.join(quiet_cost.KEEP, n + ".app") for n in ("month", quiet_cost.ANCHOR))
    try: measured = json.loads(fps_batch.read_text(os.path.join(d, "journal.json")))["build"]
    except (OSError, ValueError, KeyError): print(f"no finished pair in {d}"); return 2
    fps_batch.PLAYED = sorted([now, anchor])
    if fps_batch.build_id(False) != measured:
        print("month.app or the anchor is not the build this run measured: nothing changed"); return 2
    if busy := [x for x in (now, anchor) if quiet_cost.in_use(x)]:
        print(f"{', '.join(map(os.path.basename, busy))} is playing (a `total` run?): again when it is done, nothing changed"); return 2
    shutil.rmtree(anchor)
    os.rename(now, anchor)
    if os.path.exists(now[:-4] + ".json"): os.replace(now[:-4] + ".json", anchor[:-4] + ".json")
    quiet_cost.record("anchor", os.path.basename(d), {"n": 0}, "accepted")
    print("today's build is the anchor now")
    return 0


def selftest():
    import tempfile
    failed = []
    def check(ok, what):
        print(("ok   " if ok else "FAIL ") + what)
        if not ok: failed.append(what)
    def bench(d, name, fps, worst, scale):
        with open(os.path.join(d, name + ".txt"), "w") as f:
            f.write(f"preset High, resolution 2408x1506, 9 frames over 420s after 8s warm-up; vsync 1, cap 60, FullScreenWindow at 59.98 Hz, display 2408x1506, work area 1x1\n"
                    f"avg {1000 / fps:.2f} ms ({fps} fps) · p50 17.75 · p95 33.40 · p99 33.58 · worst 50.36 ms\npeak entities 1 · lowest render scale 0.55, average {scale} · shadows 150 m\n"
                    f"frames by length: 25 ms or less 67.9%, to 41.7 ms 32.0%, longer 0.13% (24 frames)\nframe-rate floor: worst 5 s {worst} fps, worst 30 s 41.6 fps\n")
    def month(new, old, mech=None):
        d = tempfile.mkdtemp(dir=top)
        for name, a in (("month", new), ("monthmech", mech or new)):
            for i in (1, 2): bench(d, f"{name}{i}_new", *a); bench(d, f"{name}{i}_old", *old)
        return d
    with tempfile.TemporaryDirectory() as top:
        ok = (42.0, 35.0, 0.76)
        check(compare(month(ok, ok))[1], "as fast as last month: passed")
        for bad, why in (((37.0, 34.0, 0.76), "average under 38"), ((42.0, 32.0, 0.76), "worst 5 s under 33"), ((42.0, 35.0, 0.72), "render scale down"), ((39.5, 35.0, 0.76), "2.5 fps slower")):
            l, p = compare(month(bad, ok)); check(not p and why in "\n".join(l), "missed: " + why)
        l, p = compare(month(ok, ok, (36.0, 30.0, 0.76))); check(not p and l[0].endswith("passed"), "a miss with the Mechs alone still misses")
        d = month(ok, ok); os.remove(os.path.join(d, "month2_new.txt"))
        l, p = compare(d); check(not p and "only 1 of 2 runs" in l[0], "one run of a pair is not a pass")
        l, p = compare(month((42.0, 35.0, "none"), ok)); check(not p and "no render scale" in l[0], "nor is a report without its render scale")
        d = month(ok, ok); os.remove(os.path.join(d, "monthmech1_old.txt")); os.remove(os.path.join(d, "monthmech2_old.txt"))
        l, p = compare(d); check(not p and "NOT RUN" in "\n".join(l), "a pair that did not run is not a pass")
        check(numbers(os.path.join(d, "month1_new.txt"))["screen"] == ["2408x1506", "FullScreenWindow", "2408x1506"], "the screen a run had is read")
    check({"month", "monthmech", "monthsmoke"} <= set(fps_batch.SETS), "fps_batch has the month's sets")
    total = sum(fps_batch.cost_min(s, o) for _, s, _, o in fps_batch.plan(["monthsmoke", "month", "monthmech"]))
    check(total < 75, f"the pairs take {total:.0f} min")
    print(f"{len(failed)} failed")
    return 1 if failed else 0


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("cmd", nargs="?", default="run", choices=["run", "ready", "report", "accept"])
    ap.add_argument("where", nargs="?")
    ap.add_argument("--dir")
    ap.add_argument("--budget-min", type=float, default=120)
    ap.add_argument("--selftest", action="store_true")
    a = ap.parse_args()
    if a.selftest: return selftest()
    for sig in (signal.SIGTERM, signal.SIGHUP): signal.signal(sig, lambda s, _: sys.exit(128 + s))
    if a.cmd == "ready":
        quiet_cost.snap("month", replace=True)
        why = needs()
        print("not ready: " + "; ".join(why) if why else "ready: start `python3 Tools/monthly_run.py` when he leaves; about 75 min, two hours at most")
        return 2 if why else 0
    d = os.path.abspath(a.where or a.dir or (newest() if a.cmd != "run" else None) or os.path.join(HOME, time.strftime("%Y-%m-%d")))
    return {"run": lambda: run(d, a.budget_min), "report": lambda: report(d), "accept": lambda: accept(d)}[a.cmd]()


if __name__ == "__main__":
    sys.exit(main())
