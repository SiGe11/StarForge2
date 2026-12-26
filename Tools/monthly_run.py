#!/usr/bin/env python3
"""The monthly full-screen run: today's build against last month's, while the author is away from the Mac (about 75 min; he gives
two hours, or several shorter whiles). It is the only test that needs the Mac to itself; everything else runs beside him
(Tools/quiet_cost.py, the queue).

  python3 Tools/monthly_run.py due              what to tell him when a run is due or stands part-way, else nothing; asked at every session's
                                                start (.claude/hooks/area_notes.py), it gives the notice to one session at a time (two hours)
  python3 Tools/monthly_run.py told DAYS        he has been told: the next notice in DAYS days
  python3 Tools/monthly_run.py ready            before he goes: builds today's player (Builds/quiet/month.app; a run part-way keeps its own),
                                                checks what a run needs, says how long it takes
  python3 Tools/monthly_run.py [--budget-min 120] [--dir DIR]      the run, once he says he is leaving; in the background
  python3 Tools/monthly_run.py report [DIR]     the report again (default: the newest run)
  python3 Tools/monthly_run.py accept [DIR]     today's build becomes the anchor: next month's run and `quiet_cost.py total` compare with it
  python3 Tools/monthly_run.py --selftest

In order: 20 s of each build (does each come up full screen and in front? else it stops there), the match pairs and the Mech pairs
(Tools/fps_batch.py: mirrored, guarded, each pair rerun when something else disturbed it), a flicker burst of each, today's
gallery with the HUD. Everything lands in Builds/monthly/<date>/ (git-ignored).
It begins when keys and mouse have rested for a minute, and stops by itself within seconds when he uses them again (75). A run
stopped for any reason goes on with the same command, on another day too (up to 14 days, same builds): only what is missing is
played, at most one pair (16 min) again. Trials (Tools/lab.py) wait while a pair plays, and a pair waits for theirs. The Mac is kept awake while it runs, never after.
Passed: average 38 fps, worst 5 s 33 fps, the render scale within 0.02 and the average within 2 fps of last month's. A miss is the author's to judge: accept
only what passed or what he took.
Exit 0 passed, 1 missed a bar, 2 nothing to run with, 75 part-way (he is back, or the time was up): the same command goes on,
else what the batch said (fps_batch.py).
"""
import argparse, contextlib, fcntl, glob, json, os, re, shutil, signal, subprocess, sys, threading, time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "Tools"))
import fps_batch, quiet_cost

HOME = os.path.join(ROOT, "Builds", "monthly")
AVG, WORST, SCALE, LOST = 38.0, 33.0, 0.02, 2.0
BURST = ["-sfquality", "high", "-sfburstat", "8", "-sfburstframes", "60", "-sfburst"]
GALLERY_MAX = 25 * 60
EVERY, GOES_ON, DAY = 30, 14, 86400.0      # days: from one whole run to the next, and how long a stopped one may go on
AWAY, LEAVES = 60, 20 * 60                 # s: untouched before a run begins, and how long it waits for that
LOOK = 1.0                                 # s between two looks at keys and mouse
PARTWAY = 75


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


def steps(d):
    """[(what, minutes, done)] of a run, in its order."""
    try: pairs = json.loads(fps_batch.read_text(os.path.join(d, "journal.json")))["pairs"]
    except (OSError, ValueError, KeyError): pairs = {}
    out = [(n, fps_batch.cost_min(s, o), n in pairs) for n, s, _, o in fps_batch.plan(["monthsmoke", "month", "monthmech"])]
    out += [(f"burst_{v}", 1.5, os.path.exists(os.path.join(d, f"burst_{v}.said"))) for v in ("new", "old")]
    return out + [("gallery", 10, os.path.exists(os.path.join(d, "gallery.done")))]


def left(d):
    """Minutes still to play; 0 for a whole run."""
    return sum(m for _, m, done in steps(d) if not done)


def unfinished():
    """The newest run's folder when it stands part-way and its two builds are still the ones it measured, else None."""
    d = newest()
    if not d or not left(d): return None
    try:
        began = time.mktime(time.strptime(os.path.basename(d), "%Y-%m-%d"))
        j = json.loads(fps_batch.read_text(os.path.join(d, "journal.json")))
    except (OSError, ValueError): return None
    fps_batch.PLAYED = fps_batch.apps(["month"])
    return d if j.get("pairs") and time.time() - began < GOES_ON * DAY and j.get("build") == fps_batch.build_id(False) else None


def state(**new):
    """What was said to him and when (HOME/state.json); a None drops its entry."""
    path = os.path.join(HOME, "state.json")
    try: st = json.loads(fps_batch.read_text(path))
    except (OSError, ValueError): st = {}
    if new:
        st = {k: v for k, v in {**st, **new}.items() if v is not None}
        os.makedirs(HOME, exist_ok=True)
        fps_batch.write_json_atomic(path, st)
    return st


def runs_now(st):
    try: os.kill(int(st["running"]), 0); return True
    except (KeyError, ValueError, OSError): return False


def due():
    """The notice for one session, or None: nothing due, he was told, a run is on, or another session has just been given it."""
    now, st = time.time(), state()
    ends = [os.path.getmtime(p) for p in glob.glob(os.path.join(HOME, "*", "whole"))]
    if runs_now(st) or st.get("next", 0) > now or now - st.get("given", 0) < 2 * 3600: return None
    d = unfinished()
    if not d and ends and now - max(ends) < EVERY * DAY: return None
    state(given=now)
    what = (f"stands part-way (begun {os.path.basename(d)}, about {left(d):.0f} min left)" if d else
            f"is due ({'last whole run ' + time.strftime('%F', time.localtime(max(ends))) if ends else 'it has never run'}; about {left(''):.0f} min)")
    return (f"The monthly full-screen test {what}. The author wants to be told, and this session is the one to do it: when his own request is "
            "answered (not before), ask him by one AskUserQuestion card when he will be away from the Mac, saying how long it takes, that it may "
            "be split over several absences, stops by itself when he is back, and needs the charger and an unlocked screen. Then "
            "`python3 Tools/monthly_run.py told DAYS` (1 when he means today, else the days until he wants to hear of it again). "
            "How it runs: the measure-performance skill, \"The monthly full-screen run\".")


def report(d):
    lines, passed = compare(d)
    todo = left(d)
    text = f"Monthly run {os.path.basename(d)}: {f'PART-WAY, about {todo:.0f} min left' if todo else 'PASSED' if passed else 'MISSED A BAR'}\n" + "\n".join(lines) + "\n"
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
    if quiet_cost.around()["video"]: out.append("a video or a call is on (or another program keeps the display on): full screen would lie over it")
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


FAKE = []                     # the selftest: made-up reports, no player
BACK = threading.Event()       # he is at the keys again


def handle():
    """TERM and HUP end the run through its finally blocks. Again after every batch: it leaves them ignored."""
    for sig in (signal.SIGTERM, signal.SIGHUP): signal.signal(sig, lambda s, _: sys.exit(128 + s))
    if BACK.is_set(): sys.exit(PARTWAY)


def watch(over):
    """Ends the run when he is back: keys or mouse used in two looks within ten seconds (one is a knock on the desk)."""
    used = []
    while not over.wait(LOOK):
        idle = quiet_cost.untouched()
        if idle is None or idle > 1.5 * LOOK: continue
        now = time.time()
        used = [t for t in used if now - t < 10] + [now]
        if len(used) > 1:
            BACK.set(); os.kill(os.getpid(), signal.SIGTERM); return


def gone():
    """Waits until he has left the keys; False when he does not."""
    t0 = time.time()
    while time.time() - t0 < LEAVES:
        idle = quiet_cost.untouched()
        if (time.time() - t0 if idle is None else idle) >= AWAY: return True
        time.sleep(LOOK)
    return False


def run(d, budget):
    why = needs()
    if why:
        print("not run: " + "; ".join(why)); return 2
    awake, over = subprocess.Popen(["caffeinate", "-dims", "-w", str(os.getpid())]), threading.Event()
    BACK.clear()
    try:
        print(f"about {left(d):.0f} min to play; it begins when keys and mouse have rested for {AWAY} s", flush=True)
        if not gone(): print("not run: he is still at the Mac"); return 2
        if fps_batch.screen_locked(): print("not run: the screen is locked"); return 2
        os.makedirs(d, exist_ok=True)
        state(running=os.getpid())
        handle()
        threading.Thread(target=watch, args=(over,), daemon=True).start()
        code = play(d, budget)
    except SystemExit as e:
        if not BACK.is_set() and e.code not in (128 + signal.SIGTERM, 128 + signal.SIGHUP): raise
        code = PARTWAY
        print("stopped: " + ("he is back at the Mac" if BACK.is_set() else "told to"), flush=True)
    finally:
        over.set()
        awake.terminate()
        state(running=None)
    if not os.path.isdir(d): return code
    passed = report(d)
    if left(d):
        state(next=time.time() + 3 * DAY)
        print(f"goes on with the same command; about {left(d):.0f} min left", flush=True)
        return code or PARTWAY
    fps_batch.write_text_atomic(os.path.join(d, "whole"), time.strftime("%F %T\n"))
    state(next=None, given=None)
    return passed


def play(d, budget):
    t0 = time.time()
    def batch(sets, minutes):
        try: return fps_batch.main(["--allow-editor", "--dir", d, "--budget-min", f"{max(1, minutes):.0f}", "--only", *sets, *FAKE])     # 0 would mean no limit
        finally: handle()
    code = batch(["monthsmoke"], 15)
    if code: return code
    # Bursts and pictures of another build (a run begun again in the same folder) are not today's.
    fps_batch.PLAYED = fps_batch.apps(["month"])
    mark, build = os.path.join(d, "extras.build"), fps_batch.build_id(False)
    if not os.path.exists(mark) or fps_batch.read_text(mark) != build:
        for p in glob.glob(os.path.join(d, "burst_*.said")) + [q for n in ("gallery.done", "whole") if os.path.exists(q := os.path.join(d, n))]: os.remove(p)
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
        try:
            extra(d, f"burst_{v}", app, BURST + [raw], 22, 180)
            if os.path.exists(raw):
                r = subprocess.run([os.path.join(ROOT, "Tools", "py"), os.path.join(ROOT, "Tools", "analyse_burst.py"), raw], capture_output=True, text=True)
                if r.returncode == 0: fps_batch.write_text_atomic(said, r.stdout)
        finally:
            with contextlib.suppress(OSError): os.remove(raw)          # 220 MB; its first frame and heat map stay
    rest, shots = budget * 60 - (time.time() - t0), os.path.join(d, "gallery")
    if not os.path.exists(shots + ".done") and rest > 10 * 60:
        shutil.rmtree(shots, ignore_errors=True)          # a set stopped half-way: the pictures belong to one match
        longest = min(GALLERY_MAX, rest)
        ended = extra(d, "gallery", "@month", ["-sfgallery", shots], 0, longest)
        if glob.glob(os.path.join(shots, "*.png")) and (ended == 0 or ended is None and longest == GALLERY_MAX): fps_batch.write_text_atomic(shots + ".done", "")
    return code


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
    quiet_cost.thin()       # the weekly builds before it have done their work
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
    parts(check)
    print(f"{len(failed)} failed")
    return 1 if failed else 0


def parts(check):
    """A made-up run he comes back into, gone on with the next day; and the notices. No player, no screen, no queue."""
    import tempfile
    g, played = globals(), []
    keep = {k: g[k] for k in ("HOME", "AWAY", "LEAVES", "LOOK", "FAKE", "needs", "extra", "numbers")}
    kept = [(m, n, getattr(m, n)) for m, n in ((quiet_cost, "untouched"), (fps_batch, "nap"), (fps_batch, "build_id"), (fps_batch, "screen_locked"), (fps_batch, "run_one"),
                                                        (fps_batch, "quiet_reason"), (fps_batch, "front_name"))]
    build, hands, back_at = ["one"], [999.0], [0]
    def one(d, pair, variant, *a):
        played.append(f"{pair}_{variant}")
        if len(played) == back_at[0]: hands[0] = 0.0; time.sleep(5)          # ended by the watch, not slept out
        return keep_one(d, pair, variant, *a)
    keep_one = fps_batch.run_one
    def shots(d, name, app, flags, secs, longest):
        played.append(name)
        if len(played) == back_at[0]: hands[0] = 0.0; time.sleep(5)
        if name == "gallery": os.makedirs(flags[1], exist_ok=True); fps_batch.write_text_atomic(os.path.join(flags[1], "1.png"), "")
        else: fps_batch.write_text_atomic(os.path.join(d, name + ".said"), "x | none")
        return 0
    try:
        with tempfile.TemporaryDirectory() as top, open(os.devnull, "w") as null:
            g.update(HOME=top, AWAY=0.2, LEAVES=0.6, LOOK=0.05, FAKE=["--fake"], needs=lambda: [], extra=shots,
                     numbers=lambda p: {"fps": 42.0, "worst5": 35.0, "scale": 0.76, "p99": 33.0, "long": 0.1, "screen": ["1x1", "FullScreenWindow", "1x1"]} if os.path.exists(p) else {})
            quiet_cost.untouched, fps_batch.nap = lambda: hands[0], lambda s: None
            fps_batch.build_id, fps_batch.screen_locked, fps_batch.run_one = lambda fake: build[0], lambda: False, one
            fps_batch.quiet_reason, fps_batch.front_name = lambda: None, lambda: "?"          # the first samples the Mac for 25 s
            def go(d, at=0):
                played.clear(); hands[0], back_at[0] = 999.0, at
                t0 = time.time()
                with contextlib.redirect_stdout(null): code = run(d, 120)
                return code, time.time() - t0
            day = lambda n: os.path.join(top, time.strftime("%Y-%m-%d", time.localtime(time.time() - n * DAY)))
            says = due()
            check(says and "never run" in says and "is due" in says, "never run: a session is told to tell him")
            check(due() is None, "and only one session at a time")
            state(given=None, next=time.time() + DAY); check(due() is None, "he was told: not before the day he named")
            state(next=None)
            hands[0] = 0.0
            with contextlib.redirect_stdout(null): code = run(day(1), 120)
            check(code == 2 and not played and not os.path.isdir(day(1)), "he has not left the keys: nothing starts")
            code, took = go(day(1), at=7)          # in month2's first run
            check(code == PARTWAY and took < 12 and played[-1] == "month2_old", f"back at the keys: the run ends ({code}, {took:.1f} s)")
            check("PART-WAY" in fps_batch.read_text(os.path.join(day(1), "report.txt")) and unfinished() == day(1), "it stands part-way")
            check(not runs_now(state()) and due() is None, "no notice right after it")
            state(next=None); says = due(); state(given=None)
            check(says and "part-way" in says, "later he hears that it is not whole")
            build[0] = "two"; check(unfinished() is None, "another build does not go on with it"); build[0] = "one"
            code, _ = go(unfinished(), at=8)       # month2 and monthmech are six, the 8th is the second burst
            check(code == PARTWAY and played[0] == "month2_old" and "month1_new" not in played, "the next day: only what is missing, the broken pair whole")
            code, _ = go(unfinished())
            check(code == 0 and played == ["burst_old", "gallery"], f"and again: {played}")
            check(unfinished() is None and due() is None and left(day(1)) == 0, "whole: nothing to go on with, nothing due")
            os.utime(os.path.join(day(1), "whole"), (time.time() - 31 * DAY,) * 2)
            says = due(); check(says and "last whole run" in says, "a month later it is due")
            state(running=os.getpid(), given=None); check(due() is None, "no notice while a run is on"); state(running=None)
            os.rename(day(1), day(20)); os.remove(os.path.join(day(20), "gallery.done"))
            check(unfinished() is None, "a run stopped weeks ago is not gone on with")
    finally:
        g.update(keep)
        for m, n, f in kept: setattr(m, n, f)
        BACK.clear()


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("cmd", nargs="?", default="run", choices=["run", "ready", "report", "accept", "due", "told"])
    ap.add_argument("where", nargs="?", help="DIR, or the DAYS of `told`")
    ap.add_argument("--dir")
    ap.add_argument("--budget-min", type=float, default=120)
    ap.add_argument("--selftest", action="store_true")
    a = ap.parse_args()
    if a.selftest: return selftest()
    handle()
    if a.cmd == "due":
        if text := due(): print(text)
        return 0
    if a.cmd == "told":
        try: days = float(a.where)
        except (TypeError, ValueError): ap.error("told DAYS")
        state(next=time.time() + days * DAY, given=None)
        print(f"the next notice in {days:g} days, {time.strftime('%F', time.localtime(time.time() + days * DAY))}")
        return 0
    if a.cmd == "ready":
        if not (d := unfinished()): quiet_cost.snap("month", replace=True)
        why = needs()
        print("not ready: " + "; ".join(why) if why else f"ready: start `python3 Tools/monthly_run.py` when he leaves; about {left(d or ''):.0f} min" +
              (f" left of the run begun {os.path.basename(d)}" if d else ", two hours at most, or in parts"))
        return 2 if why else 0
    d = os.path.abspath(a.where or a.dir or (unfinished() if a.cmd == "run" else newest()) or os.path.join(HOME, time.strftime("%Y-%m-%d")))
    if a.cmd in ("report", "accept") and not os.path.isdir(d): print("no monthly run yet"); return 2
    return {"run": lambda: run(d, a.budget_min), "report": lambda: report(d), "accept": lambda: accept(d)}[a.cmd]()


if __name__ == "__main__":
    sys.exit(main())
