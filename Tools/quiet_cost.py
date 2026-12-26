#!/usr/bin/env python3
"""What a change costs a frame, measured with no window, beside whoever works at the Mac, other test runs standing still: about 40 s a run, three at most.

  python3 Tools/quiet_cost.py snap NAME [--replace]        build the tree through the Editor queue, keep it as Builds/quiet/NAME.app
  python3 Tools/quiet_cost.py builds BEFORE AFTER          two builds (a kept name or a path), running at once and drawing in turns
  python3 Tools/quiet_cost.py switch NAME [--app APP]      one build, a live switch on against off (BenchmarkRunner.AbSwitches): the sharpest
  python3 Tools/quiet_cost.py total [--app APP]            the newest build against the anchor, the build of the last full-screen run
  python3 Tools/quiet_cost.py look NAME [--look x,z,zoom]  pictures of one build, no HUD: the four views at 40 s, or a spot
  python3 Tools/quiet_cost.py flicker NAME [--look ...]    sixty frames of a still view, vibrating pixels counted (analyse_burst.py)
  python3 Tools/quiet_cost.py read RUN_DIR                 a finished measurement again
  python3 Tools/quiet_cost.py week                         keep one build of this week, if none is kept yet (the hook at a session's start asks for it)
  python3 Tools/quiet_cost.py weeks                        the builds kept since the anchor, oldest first, with the game's commits between them
  python3 Tools/quiet_cost.py log | --selftest

Use it for every change that may cost frame time, in the background (`run_in_background`), at any time. `switch` when the
change has a live switch; else `snap ITEM-before` first, make the change, `snap ITEM-after`, then `builds ITEM-before
ITEM-after`. Everybody's builds lie in one folder: another session's name is refused, and so is a build in use. Both are of
the shared tree: `builds` lists the files the two differ in, so a peer's edit in between is seen, not booked to yours.

What it reads (Scripts/Game/QuietCost.cs, -batchmode -sfquiet): the match drawn into a texture at four frozen moments in
four views, and played frames with nothing drawn. Time on the clock is not compared, because the user's programs take it:
the GPU time macOS booked to the player, and the instructions its CPU threads ran (no worker threads: idle ones count too). The arms alternate in blocks of a fifth
of a second, two builds as well, because the GPU's clock moves by a third with what else goes on. Map 1000, both sides the AI's.
Verdict on the GPU ms (the mean of the views, and each view alone) and on the CPU work (instructions of a played and a
drawn frame, one value a moment), each with its 95% interval:
  ok       the whole interval lies under the limit (GPU +0.5 ms, a single view +1.0, CPU +2%)
  OVER     the cost is at or over the limit and clear of zero: make it cheaper, or put it to the author
  parted   the change alters the match itself, so later moments show other things: only those before are read. A switch
           says what it costs; without one put the numbers beside the change, never call them ok. Unity's crowd
           parts two matches of one build as well, now and then (2 of 17, both on a busy Mac; nothing flushes it: the
           Evaluation runner's notes, "one seed and one build"), a changed rule at every run: so it runs again, and one
           run played alike to the end says the change is no rule
  unclear  the interval reaches over the limit: run again by itself (--tries), then said so
Exit 0 ok, 1 over, 3 parted or unclear, 2 nothing measured (macOS's GPU counter silent too). `total` is over at +2 ms: the
way from 42 fps to the 33 fps bar is 6.5.
One build a week stays between two anchors (Builds/quiet/week-YYYYMMDD.app, the author's word 2026-12-25), so a slowdown the
monthly run finds is halved down to a week: the measure-performance skill, "A miss, and nobody knows why". `total` leaves a copy
of its own build when one is due.
Not seen here: the HUD, frame pacing, stutters, heat, what a change does at load, and a fight's crowd (--fights adds moments
of 300-480 s, only for a switch: two builds' matches have parted by then). The monthly full-screen run (Tools/monthly_run.py) has those.
Results: Builds/quiet/log.jsonl (git-ignored), each with who was at the Mac: a number taken beside nobody proves nothing
about one taken beside him. The player runs at low priority under the player lane's lock; `queue.py pause` stops it.
"""
import argparse, contextlib, csv, fcntl, hashlib, io, json, math, os, re, shutil, signal, statistics as st, subprocess, sys, time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "Tools"))
import background_run

KEEP = os.path.join(ROOT, "Builds", "quiet")
LOG = os.path.join(KEEP, "log.jsonl")
LANE = os.path.join(ROOT, ".git", "sf_queue", "player.lock")
QUEUE = [sys.executable, os.path.join(ROOT, "Tools", "queue.py")]
GPU_LIMIT, CPU_LIMIT, TOTAL_LIMIT = 0.5, 2.0, 2.0       # ms, %, ms; a single view may cost twice the mean's limit
GPU_SILENT = 0.5        # ms: no view of the map draws in less, so the counter was not read
MOMENTS = 4             # the still moments of a run (QuietCost.cs: 40-160 s)
ANCHOR = "anchor"
WEEK, WEEKS, ROOM = 7 * 86400, 5, 5 << 30      # s between two weekly builds, how many stay, bytes that must be free for one (264 MB)
T95 = [0, 12.71, 4.30, 3.18, 2.78, 2.57, 2.45, 2.36, 2.31, 2.26, 2.23, 2.20, 2.18, 2.16, 2.14, 2.13, 2.12, 2.11, 2.10, 2.09, 2.09,
       2.08, 2.07, 2.07, 2.06, 2.06, 2.06, 2.05, 2.05, 2.05, 2.04]
EXC = re.compile(r"^([A-Za-z.+]*Exception|Unhandled Exception)(:| )")


# ---------------------------------------------------------------- reading
class Samples(dict):
    """{(t, view): {"on"|"off": [(gpu ms, M instructions) a frame, a block each]}}; two builds' files make one."""
    moments = same = 0      # how many moments were measured, and at how many of them two builds showed the same match
    early = None            # why it ended before the last
    twins = False           # two builds' files: the nth block of each played the same frames of the same match
    beside = ""             # who and what else was at the Mac


def load(*paths):
    out, marks = Samples(), []
    for path in paths:
        with open(path) as f: lines = f.read().split("\n")
        marks.append([(float(m[1]), m[2]) for l in lines if (m := re.match(r"# at ([\d.]+): (.*)", l))])
        end = (lines[0].split("; ") + ["", ""])[2] if lines[0].startswith("# ") else ""
        if end not in ("", "complete"): out.early = end
        for r in csv.DictReader(l for l in lines if l and not l.startswith("#")):
            n = float(r["n"])
            out.setdefault((float(r["t"]), r["view"]), {}).setdefault(r["what"], []).append((float(r["gpu_ns"]) / n / 1e6, float(r["instructions"]) / n / 1e6))
    out.moments, out.twins = max(map(len, marks)), len(paths) > 1
    # Two builds play the same match until a rule differs or Unity's crowd parts them; then the views show other things.
    while out.same < min(map(len, marks)) and len({m[out.same] for m in marks}) == 1: out.same += 1
    if len(paths) > 1:
        kept = {t for t, _ in marks[0][:out.same]}
        for k in [k for k in out if k[0] not in kept]: del out[k]
    return out


def mid(blocks, i):
    """A block that shared the GPU with somebody's window reads high, never low: the middle, not the mean."""
    return st.median(b[i] for b in blocks)


def of_view(d):
    """CPU work of a still view: what another program adds (pages fetched back) only adds, so the lower of the two middle blocks."""
    return st.median_low(b[1] for b in d["on"]) - st.median_low(b[1] for b in d["off"])


def of_match(match, twins):
    """CPU work of the played frames. A match does not stand still (15 to 23 M instructions from its first block to its last at
    160 s), so two builds are compared block by block. By the blocks' middles two of seven checks of a build
    against itself stayed unclear after three runs, with this and `of_view` none, and 3% more work was found as before (26 runs
    read again, 2026-12-26)."""
    if not match: return 0.0
    if twins and len(match["on"]) == len(match["off"]): return st.median(a[1] - b[1] for a, b in zip(match["on"], match["off"]))
    return mid(match["on"], 1) - mid(match["off"], 1)


def interval(xs):
    """(mean, half the 95% interval) of paired differences."""
    if len(xs) < 2:
        return (xs[0] if xs else 0.0), float("inf")
    return st.mean(xs), T95[min(len(xs) - 1, 30)] * st.stdev(xs) / math.sqrt(len(xs))


def read(runs):
    """on minus off (after minus before): the GPU a pair for every view of every moment of every run, the CPU one for a moment."""
    draw, play, base, views, silent = [], [], [], {}, []
    for r in runs:
        for t in sorted({t for t, _ in r}):
            at = {v: d for (when, v), d in r.items() if when == t and "on" in d and "off" in d}
            match = at.pop("match", None)
            if not at: continue
            for v, d in at.items():
                views.setdefault(v, []).append(mid(d["on"], 0) - mid(d["off"], 0))
                silent.append(min(mid(d["on"], 0), mid(d["off"], 0)))       # two builds are two players: one counter can fail alone
            draw.append(st.mean(map(of_view, at.values()))); play.append(of_match(match, r.twins))
            base.append(st.mean(mid(d["off"], 1) for d in at.values()) + (mid(match["off"], 1) if match else 0.0))
    parted = [r for r in runs if r.same < r.moments]
    apart = {"same": min(r.same for r in parted), "of": parted[0].moments, "partings": len(parted)} if parted else {}
    if parted and any(r.same == r.moments and not r.early for r in runs): apart = {"crowd": len(parted)}     # played alike to the end once: Unity's crowd parted the others
    if not views:
        return {"n": 0, **(apart or {"why": "no view with both sides measured"}), "beside": [r.beside for r in runs]}
    if st.median(silent) < GPU_SILENT:
        return {"n": 0, "why": f"macOS books {st.median(silent):.2f} ms of GPU to a drawn frame: its counter is not read any more (QuietCost.Gpu)"}
    gpu = [x for v in views.values() for x in v]
    g, ge = interval(gpu)
    c, ce = interval([a + b for a, b in zip(draw, play)])
    b = st.mean(base)
    # One view's interval: its own few readings, the scatter of all views' together.
    free, few = len(gpu) - len(views), min(map(len, views.values()))
    ve = T95[min(free, 30)] * math.sqrt(sum((x - st.mean(v)) ** 2 for v in views.values() for x in v) / free / few) if free else float("inf")
    return {"n": len(gpu), "moments": len(draw), "gpu": round(g, 3), "gpu_ci": round(ge, 3), "cpu": round(100 * c / b, 2), "cpu_ci": round(100 * ce / b, 2),
            "draw": round(st.mean(draw), 2), "play": round(st.mean(play), 2), "view_ci": round(ve, 2),
            "views": {v: round(st.mean(x), 2) for v, x in sorted(views.items())},
            **({"beside": [r.beside for r in runs]} if any(r.beside for r in runs) else {}),
            **apart, **({"early": e, "seen": max(r.same for r in runs)} if (e := next((r.early for r in runs if r.early), None)) else {})}


def judge(value, ci, limit):
    if value + ci < limit: return "ok"
    return "OVER" if value >= limit and value - ci > 0 else "unclear"


def verdict(r, gpu_limit=GPU_LIMIT):
    if not r.get("n"): return "parted" if "same" in r else "nothing"
    said = {judge(r["gpu"], r["gpu_ci"], gpu_limit), judge(r["cpu"], r["cpu_ci"], CPU_LIMIT if gpu_limit == GPU_LIMIT else CPU_LIMIT * 4)}
    said |= {judge(x, r["view_ci"], gpu_limit * 2) for x in r["views"].values()} if "view_ci" in r else set()     # an older line of the log
    if "same" in r: said.add("parted")
    if r.get("early") and r.get("seen", r.get("moments", MOMENTS)) < MOMENTS: said.add("unclear")       # no run reached the last moment
    return next(v for v in ("OVER", "parted", "unclear", "ok") if v in said)


def sure(r, gpu_limit=GPU_LIMIT):
    """An OVER whose interval clears the limit too, in at least one of its readings. The others are run again: with six readings
    a check, one harmless change in seven read over at its first run (the build against itself did, 2026-12-26)."""
    over = lambda x, ci, limit: x - ci >= limit
    return (over(r["gpu"], r["gpu_ci"], gpu_limit) or over(r["cpu"], r["cpu_ci"], CPU_LIMIT if gpu_limit == GPU_LIMIT else CPU_LIMIT * 4)
            or any(over(x, r["view_ci"], gpu_limit * 2) for x in r["views"].values()))


APART = {True: "the change alters the match", False: "a changed rule or only Unity's crowd, a second run tells"}


def say(what, r, v):
    if not r.get("n"):
        print(f"{what}: " + (f"parted  before the first moment ({APART[r['partings'] > 1]}): nothing to compare; a switch says what it costs" if "same" in r
                             else "nothing measured" + (f": {r['why']}" if r.get("why") else "")), flush=True); return
    print(f"{what}: {v}  GPU {r['gpu']:+.2f} ms +-{r['gpu_ci']:.2f}, CPU work {r['cpu']:+.1f}% +-{r['cpu_ci']:.1f} (M instructions a frame: drawing {r.get('draw', 0):+.2f}, playing {r.get('play', 0):+.2f})  ({r['n']} pictures; GPU by view: "
          + ", ".join(f"{k} {x:+.2f}" for k, x in r["views"].items()) + (f", each +-{r['view_ci']:.2f}" if "view_ci" in r else "") + ")"
          + (f"\n  the same match at {r['same']} of {r['of']} moments, and only those are read: {APART[r.get('partings', 0) > 1]}" if "same" in r else "")
          + (f"\n  {r['crowd']} run(s) parted, one played alike to the end: Unity's crowd, not the change" if "crowd" in r else "")
          + (f"\n  ended early: {r['early']}" if r.get("early") else ""), flush=True)


# ---------------------------------------------------------------- running
def app_of(name):
    p = name if name.endswith(".app") else os.path.join(KEEP, name + ".app")
    if not os.path.isdir(p):
        raise SystemExit(f"no player {p}" + ("" if name.endswith(".app") else f" (kept: {', '.join(kept()) or 'none'}; `snap {name}` makes one)"))
    return os.path.abspath(p)


def called(app):
    """A build's name for the log: a kept one's own, else its folder too (every build of a job is called StarForge.app)."""
    name = os.path.basename(app)[:-4]
    return name if os.path.dirname(app) == KEEP else f"{os.path.basename(os.path.dirname(app))}/{name}"


def kept():
    return sorted(f[:-4] for f in os.listdir(KEEP) if f.endswith(".app")) if os.path.isdir(KEEP) else []


def executable(app):
    import plistlib
    with open(os.path.join(app, "Contents", "Info.plist"), "rb") as f:
        return os.path.join(app, "Contents", "MacOS", plistlib.load(f)["CFBundleExecutable"])


def untouched():
    """Seconds since somebody last used the keys, the mouse or the trackpad; None when macOS does not say. Not HIDIdleTime: a
    player's own keep-awake resets that (Scripts/Game/CLAUDE.md)."""
    try:
        import ctypes, ctypes.util
        since = ctypes.CDLL(ctypes.util.find_library("ApplicationServices")).CGEventSourceSecondsSinceLastEventType
        since.restype, since.argtypes = ctypes.c_double, [ctypes.c_int, ctypes.c_uint32]
        return min(since(1, kind) for kind in (1, 2, 3, 5, 6, 10, 11, 12, 22))      # the hardware's: clicks, moves, drags, keys, scrolling
    except (OSError, AttributeError, TypeError):
        return None


def around():
    """Whether somebody works at the Mac: s since the last key or mouse, the screen locked, a video, % of a core other programs take."""
    sh = lambda *a: subprocess.run(a, capture_output=True, text=True, errors="replace").stdout
    idle = untouched()
    others = 0.0
    for l in sh("ps", "-axo", "pcpu=,args=").split("\n"):
        cpu, _, args = l.strip().partition(" ")
        if cpu and "-batchmode" not in args: others += float(cpu.replace(",", "."))
    shows = [l for l in sh("pmset", "-g", "assertions").split("\n") if "PreventUserIdleDisplaySleep named" in l and not re.search(r"\((caffeinate|Quenchstone|StarForge|Unity|Claude)\)", l)]
    return {"video": bool(shows), "idle": None if idle is None else round(idle), "locked": bool(re.search(r'"CGSSessionScreenIsLocked"\s*=\s*Yes', sh("ioreg", "-n", "Root", "-d1", "-w0"))), "others": round(others)}


def beside(seen):
    """What `around` read before and after a run, in words."""
    if any(s["locked"] for s in seen): who = "the screen locked, nobody at the Mac"
    elif all(s["idle"] is not None and s["idle"] < 60 for s in seen): who = "keys or mouse in use"
    else: who = "nobody at the keys for %s s" % max(s["idle"] or 0 for s in seen)
    if sum(s.get("video", False) for s in seen) * 2 > len(seen): who += ", a video or call playing"
    return f"{who}, other programs {round(st.mean(s['others'] for s in seen))}% of a core"


def play(what, sides, secs=600):
    """One measurement: a player for each (app, csv, flags), at once; its samples, or None. The other test runs stand still for it."""
    background_run.hold()
    with background_run.alone(what) as way: return played(what, sides, secs, way)


def played(what, sides, secs, way=None):
    t0, players, seen = time.time(), [], []
    look = lambda: seen.append(around())
    try:
        for app, out, flags in sides:
            cmd = [executable(app), "-batchmode", "-job-worker-count", "0", "-sfquiet", what, "-sfquietout", out, "-sfmute", "-logFile", out[:-4] + ".log", *flags]
            players.append(subprocess.Popen(background_run.low(cmd), stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL))
        codes = [background_run.wait(p, secs, look=look) for p in players]
    finally:
        for p in players:
            if p.poll() is None:
                p.kill(); p.wait()
    ok = True
    for (_, out, _), code in zip(sides, codes):
        bad = 0
        if os.path.exists(out[:-4] + ".log"):
            with open(out[:-4] + ".log", errors="replace") as f: bad = sum(1 for l in f if EXC.match(l))
        if code != 0 or bad or not os.path.exists(out):
            print(f"  {os.path.basename(out)}: FAILED, exit {code}, {bad} exceptions, log {out[:-4]}.log", flush=True)
            ok = False
    if not ok: return None
    got = load(*(out for _, out, _ in sides))
    got.beside = beside(seen) + (f", {way} beside it" if way else "")      # the ten minutes of waiting were not enough
    print(f"  {time.time() - t0:.0f} s, {got.beside}" + (f", the same match at {got.same} of {got.moments} moments" if len(sides) > 1 else ""), flush=True)
    return got


class Lane:
    """One player run at a time, with the evaluations and leagues (their lock)."""
    def __init__(self, what): self.what = what
    def __enter__(self):
        os.makedirs(os.path.dirname(LANE), exist_ok=True)
        self.f = open(LANE, "a+")
        try: fcntl.flock(self.f, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError:
            print("waiting for the player lane", flush=True)
            fcntl.flock(self.f, fcntl.LOCK_EX)
        self.f.seek(0); self.f.truncate(); self.f.write(f"pid {os.getpid()} session quiet-cost what {self.what}\n"); self.f.flush()
    def __exit__(self, *_): self.f.close()


def tree():
    """What a build is made of: the commit, and every file that differs from it by its content."""
    git = lambda *a: subprocess.run(["git", "-C", ROOT, *a], capture_output=True, text=True).stdout
    files = {}
    for l in git("status", "--porcelain", "-z", "--no-renames", "-uall", "--", "Assets", "Packages", "ProjectSettings").split("\0"):
        p = l[3:]
        if not p or p.endswith(".md") or p.startswith("Assets/StarForge/Editor/"): continue
        try:
            with open(os.path.join(ROOT, p), "rb") as f: files[p] = hashlib.sha1(f.read()).hexdigest()
        except OSError: files[p] = "gone"
    return {"head": git("rev-parse", "HEAD").strip(), "files": files}


def differ(a, b):
    """The files two trees differ in."""
    out = {p for p in {*a["files"], *b["files"]} if a["files"].get(p) != b["files"].get(p)}
    if a["head"] != b["head"]:
        out |= {p for p in subprocess.run(["git", "-C", ROOT, "diff", "--name-only", a["head"], b["head"], "--", "Assets", "Packages", "ProjectSettings"],
                                          capture_output=True, text=True).stdout.split("\n") if p and not p.endswith(".md") and not p.startswith("Assets/StarForge/Editor/")}
    return sorted(out)


def note_of(name):
    """What was written down when a build was kept, or None."""
    try:
        with open(os.path.join(KEEP, name + ".json")) as f: return json.load(f)
    except (OSError, ValueError): return None


def in_use(app):
    return any(l.startswith(app + "/") for l in subprocess.run(["ps", "-axo", "args="], capture_output=True, text=True, errors="replace").stdout.split("\n"))


def refuse(name, replace=False):
    """Why the build called NAME may not be made (again) by this session, or None."""
    dest, me, was = os.path.join(KEEP, name + ".app"), os.environ.get("SF_SESSION", ""), note_of(name)
    if not re.fullmatch(r"[A-Za-z0-9_-]+", name): return f"a name of letters, digits, _ and -: {name!r}"
    if not os.path.isdir(dest): return None
    if in_use(dest): return f"{name}.app is playing: wait for that run, or take another name"
    if replace: return None
    if name == ANCHOR: return "there is an anchor, what the monthly run compares with: `monthly_run.py accept` moves it on (--replace starts it afresh)"
    if was and was.get("session") != me and time.time() - was.get("time", 0) < 86400:
        return f"{name}.app is another session's, made {was['at']}: take another name (its item's number, say), or --replace"
    return None


def snap(name, replace=False):
    """The working tree built through the Editor queue, kept as Builds/quiet/NAME.app with what it was made of."""
    why = refuse(name, replace)
    if why: raise SystemExit(why)
    for turn in range(3):
        made_of = tree()
        r = subprocess.run(QUEUE + ["submit", "--label", f"quiet_cost snap {name}", "--minutes", "5", "--", "call StarForge.EditorTools.BuildMac.BuildEvalSnapshot"],
                           capture_output=True, text=True, cwd=ROOT)
        if r.returncode: raise SystemExit(f"the queue refused the build: {(r.stdout + r.stderr).strip()}")
        r = subprocess.run(QUEUE + ["await", r.stdout.split()[0]], capture_output=True, text=True, cwd=ROOT)
        m = re.search(r"^snapshot: (/.*/StarForge\.app)[ \t]*$", r.stdout, re.M)
        if r.returncode or not m: raise SystemExit(f"no build (exit {r.returncode}):\n{r.stdout[-1500:]}")
        moved = differ(made_of, tree())
        if not moved: break
        print(f"the tree changed while it was built ({', '.join(moved[:4])}): " + ("built again" if turn < 2 else "kept as it is, of an uncertain tree"), flush=True)
        if turn < 2: shutil.rmtree(os.path.dirname(m[1]), ignore_errors=True)
    os.makedirs(KEEP, exist_ok=True)
    dest = os.path.join(KEEP, name + ".app")
    why = refuse(name, replace)      # the queue took its time: a run may have begun with it
    if why: shutil.rmtree(os.path.dirname(m[1]), ignore_errors=True); raise SystemExit(why)
    if os.path.isdir(dest): shutil.rmtree(dest)
    os.rename(m[1], dest)
    shutil.rmtree(os.path.dirname(m[1]), ignore_errors=True)
    with open(os.path.join(KEEP, name + ".json"), "w") as f:
        json.dump({"session": os.environ.get("SF_SESSION", ""), "at": time.strftime("%F %H:%M"), "time": time.time(), **made_of}, f)
    print(f"kept {os.path.relpath(dest, ROOT)}", flush=True)
    return dest


def drop(name):
    shutil.rmtree(os.path.join(KEEP, name + ".app"), ignore_errors=True)
    with contextlib.suppress(OSError): os.remove(os.path.join(KEEP, name + ".json"))


def weekly(name): return re.fullmatch(r"week-\d{8}", name) is not None


def weeks():
    """[(when it was built, name)] of the anchor and the weekly builds, oldest first."""
    return sorted(((note_of(n) or {}).get("time") or os.path.getmtime(os.path.join(KEEP, n + ".app")), n) for n in kept() if n == ANCHOR or weekly(n))


def week_due():
    """The newest of them is a week old and the game has changed since."""
    if not (have := weeks()): return False
    when, name = have[-1]
    if time.time() - when < WEEK: return False
    was = note_of(name)
    return not was or bool(differ(was, tree()))


def thin():
    """The builds left over: a weekly one older than the anchor, then above WEEKS the one whose neighbours lie closest together, never
    the newest, so that those left still span the time since the anchor."""
    have = weeks()
    if ANCHOR in (names := [n for _, n in have]):
        for n in names[:names.index(ANCHOR)]:
            if not in_use(os.path.join(KEEP, n + ".app")): drop(n)
    while True:
        have = weeks()
        if sum(weekly(n) for _, n in have) <= WEEKS: break
        gaps = [(have[i + 1][0] - have[max(i - 1, 0)][0], n) for i, (_, n) in enumerate(have[:-1]) if weekly(n) and not in_use(os.path.join(KEEP, n + ".app"))]
        if not gaps: break
        drop(min(gaps)[1])


def keep_week(made=None):
    """This week's build, when it is due: a copy of MADE (a build of the tree as it is), else a fresh one."""
    os.makedirs(KEEP, exist_ok=True)
    with open(os.path.join(KEEP, "week.lock"), "w") as lock:
        try: fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError: return "another session is keeping this week's build"
        if not week_due(): return "no weekly build is due"
        if shutil.disk_usage(KEEP).free < ROOM: return f"no weekly build kept: under {ROOM >> 30} GB free"
        name = time.strftime("week-%Y%m%d")
        dest = os.path.join(KEEP, name + ".app")
        if made:
            part = dest + ".part"       # a copy cut short must not count as this week's
            shutil.rmtree(part, ignore_errors=True)
            r = subprocess.run(["cp", "-Rc", made, part], capture_output=True, text=True)      # an APFS clone: no time, no room until MADE goes
            if r.returncode: shutil.rmtree(part, ignore_errors=True); return f"no weekly build kept: {r.stderr.strip()[-200:]}"
            shutil.copyfile(made[:-4] + ".json", dest[:-4] + ".json")
            os.rename(part, dest)
        else: snap(name, True)
        thin()
        return f"this week's build is {name}"


NOTICE = ("This week's build of the game is not kept yet (one a week, so that a slowdown can be traced to its week). Once, beside your work: "
          "`python3 Tools/quiet_cost.py week` with run_in_background. Nothing to tell the author unless it fails.")


def cmd_weeks():
    have = [(time.strftime("%F", time.localtime(t)), n, (note_of(n) or {}).get("head")) for t, n in weeks()] + [(time.strftime("%F"), "the tree now", tree()["head"])]
    for i, (day, name, head) in enumerate(have):
        was = have[i - 1][2] if i else None
        r = subprocess.run(["git", "-C", ROOT, "rev-list", "--count", f"{was}..{head}", "--", "Assets", "Packages", "ProjectSettings"], capture_output=True, text=True) if was and head else None
        print(f"{day}  {name:14} {(head or '?')[:7]}" + (f"  {r.stdout.strip()} commits to the game since {was[:7]}" if r and not r.returncode else ""))
    return 0


class Fresh:
    """A build of the tree for one measurement, gone after it; or the one asked for."""
    def __init__(self, app): self.app, self.name = app, f"tree-{os.getpid()}"
    def __enter__(self): return app_of(self.app) if self.app else snap(self.name)
    def __exit__(self, *_):
        if not self.app: drop(self.name)


def record(kind, what, r, v):
    os.makedirs(KEEP, exist_ok=True)
    head = subprocess.run(["git", "-C", ROOT, "rev-parse", "--short", "HEAD"], capture_output=True, text=True).stdout.strip()
    with open(LOG, "a") as f:
        f.write(json.dumps({"at": time.strftime("%F %T"), "kind": kind, "what": what, "head": head, "verdict": v, **r}) + "\n")


EXITS = {"ok": 0, "OVER": 1, "unclear": 3, "parted": 3}


def measure(kind, what, once, limit, tries):
    """Runs `once` (it adds its runs and returns the result over all of them) until the verdict is clear."""
    r, v = {"n": 0, "why": "the player failed"}, "nothing"
    for i in range(tries):
        got = once(i)
        if got is None: break
        r = got
        v = verdict(r, limit)
        say(what, r, v)
        if v == "ok" or v == "OVER" and sure(r, limit) or r.get("partings", 0) > 1: break
        if v == "OVER": print("  only just over: " + ("run again" if i + 1 < tries else f"still so after {tries} runs"), flush=True)
    record(kind, what, r, v)
    return EXITS.get(v, 2)


def run_dir(kind):
    d = os.path.join(KEEP, "runs", time.strftime("%Y%m%d-%H%M%S-") + kind)
    os.makedirs(d)
    return d


def cmd_switch(name, app, tries, extra):
    d, runs = run_dir(name), []
    def once(i):
        got = play(name, [(app, os.path.join(d, f"{i + 1}.csv"), extra)])
        if got is None: return None
        runs.append(got)
        return read(runs)
    with Lane(f"switch {name}"):
        return measure("switch", name, once, GPU_LIMIT, tries)


def cmd_builds(before, after, tries, kind="builds", limit=GPU_LIMIT, extra=()):
    a, b = app_of(before), app_of(after)
    what = f"{called(a)} -> {called(b)}"
    notes = [note_of(os.path.basename(x)[:-4]) for x in (a, b)]
    if all(notes):
        d = differ(*notes)
        print(f"the two differ in {len(d)} files" + (": " + ", ".join(p.replace("Assets/StarForge/", "") for p in d[:15]) + (" ..." if len(d) > 15 else "") if d else ""), flush=True)
    d, runs = run_dir(kind), []
    def once(i):
        turn = os.path.join(d, f"{i + 1}.turn")
        with open(turn, "wb") as f: f.write(bytes(4))
        got = play("build", [(app, os.path.join(d, f"{i + 1}{side}.csv"), ["-sfquietside", str(n), "-sfquietturn", turn, *extra])
                             for n, (app, side) in enumerate(((a, "before"), (b, "after")))])
        if got is None: return None
        runs.append(got)
        return read(runs)
    with Lane(what):
        return measure(kind, what, once, limit, tries)


def one(app, name, flags):
    """A player that measures nothing worth reading, for its pictures: the run folder, or None."""
    d = run_dir(name)
    with Lane(name):
        got = play("look", [(app, os.path.join(d, "1.csv"), [f.replace("DIR", d) for f in flags])])
    return d if got is not None else None


def cmd_look(name, extra):
    d = one(app_of(name), "look", ["-sfquietshots", "DIR", *extra])
    if d is None: return 2
    print("\n".join(sorted(os.path.join(os.path.relpath(d, ROOT), f) for f in os.listdir(d) if f.endswith(".png"))))
    return 0


def cmd_flicker(name, extra):
    d = one(app_of(name), "flicker", ["-sfquietburst", os.path.join("DIR", "burst.raw"), *extra])
    if d is None: return 2
    raw = os.path.join(d, "burst.raw")
    r = subprocess.run([os.path.join(ROOT, "Tools", "py"), os.path.join(ROOT, "Tools", "analyse_burst.py"), raw], capture_output=True, text=True)
    print((r.stdout or r.stderr).strip())
    os.remove(raw)      # 220 MB; its first frame and heat map stay
    return 0 if r.returncode == 0 else 2


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("cmd", nargs="?", choices=["snap", "builds", "switch", "total", "look", "flicker", "read", "log", "week", "weeks", "due"])
    ap.add_argument("what", nargs="*")
    ap.add_argument("--app", help="the build to use (default: a fresh one of the tree)")
    ap.add_argument("--tries", type=int, default=3, help="runs at most while the answer is unclear (default 3, half a minute each)")
    ap.add_argument("--replace", action="store_true", help="snap: over another session's build of that name, or over the anchor")
    ap.add_argument("--fights", action="store_true", help="switch: the armies' fights at 300-480 s too")
    ap.add_argument("--look", help="x,z,zoom: one view of the map instead of the four")
    ap.add_argument("--flags", default="", help='more flags for the player, e.g. --flags="-sfquality balanced"')
    ap.add_argument("--selftest", action="store_true")
    a = ap.parse_args(argv)
    if a.selftest: return selftest()
    for sig in (signal.SIGTERM, signal.SIGHUP): signal.signal(sig, lambda s, _: sys.exit(128 + s))
    extra = (["-sfquietfights"] if a.fights else []) + (["-sflook", a.look] if a.look else []) + a.flags.split()
    if a.cmd is None or len(a.what) != {"snap": 1, "builds": 2, "switch": 1, "look": 1, "flicker": 1, "read": 1}.get(a.cmd, 0) or (a.fights and a.cmd != "switch"):
        ap.print_usage(); return 2
    if a.cmd == "snap":
        if weekly(a.what[0]): raise SystemExit("week-YYYYMMDD are the weekly builds: `week` keeps one, take another name")
        snap(a.what[0], a.replace); return 0
    if a.cmd == "week": print(keep_week()); return 0
    if a.cmd == "weeks": return cmd_weeks()
    if a.cmd == "due":
        if week_due(): print(NOTICE)
        return 0
    if a.cmd == "switch":
        with Fresh(a.app) as app: return cmd_switch(a.what[0], app, a.tries, extra)
    if a.cmd == "builds": return cmd_builds(*a.what, a.tries, extra=extra)
    if a.cmd == "look": return cmd_look(a.what[0], extra)
    if a.cmd == "flicker": return cmd_flicker(a.what[0], extra)
    if a.cmd == "total":
        app_of(ANCHOR)
        with Fresh(a.app) as app:
            code = cmd_builds(ANCHOR, app, a.tries, "total", TOTAL_LIMIT, extra)
            if not a.app: print(keep_week(app))
            return code
    if a.cmd == "log":
        if os.path.exists(LOG):
            with open(LOG) as f:
                for l in f:
                    r = json.loads(l)
                    print(r["at"], r["head"], r["kind"], end=" "); say(r["what"], r, r["verdict"])
        return 0
    runs = {}
    for p in sorted(os.listdir(a.what[0])):
        if m := re.fullmatch(r"(\d+)(before|after)?\.csv", p): runs.setdefault(m[1], []).append(os.path.join(a.what[0], p))
    r = read([load(*ps) for ps in runs.values()])
    v = verdict(r, TOTAL_LIMIT if a.what[0].rstrip("/").endswith("-total") else GPU_LIMIT); say(os.path.basename(a.what[0].rstrip("/")), r, v)
    return EXITS.get(v, 2)


def selftest():
    """Made-up samples with a known cost and the noise of the real ones: what the reading and the verdict say of them."""
    import random, tempfile
    rng, failed = random.Random(7), []
    def check(ok, what):
        print(("ok   " if ok else "FAIL ") + what)
        if not ok: failed.append(what)
    def sample(d, name, on, off, wander=0.0, spikes=False, only=None, marks="same same same same", end="complete"):
        """on, off: (gpu ms, M instructions); wander: how far the GPU's clock moves from one view to the next; only: the one
        view the change shows in; marks: what the match reads at its moments."""
        p, whole = os.path.join(d, name), on
        with open(p, "w") as f:
            f.write(f"# made up; 16 samples; {end}; build 0\nt,view,block,what,n,instructions,cycles,gpu_ns,wall_ns\n")
            for t, mark in zip((40, 80, 120, 160), marks.split()):
                f.write(f"# at {t}: {mark}\n")
                for view in ("match", "wood", "home", "field", "far"):
                    c = 1 + rng.uniform(-wander, wander)
                    on = whole if only in (None, view) else off
                    for b in range(8):
                        what = "on" if b in (0, 3, 5, 6) else "off"
                        g, i = (on if what == "on" else off) if view != "match" else (0, 13)
                        g = g * c * rng.gauss(1, 0.04) + (6 if spikes and rng.random() < 0.1 else 0)
                        f.write(f"{t},{view},{b},{what},6,{int(rng.gauss(i, 0.3) * 6e6)},0,{int(g * 6e6)},0\n")
        return load(p)
    with tempfile.TemporaryDirectory() as d:
        r = read([sample(d, "n.csv", (14, 32), (14, 32), 0.15)])
        check(verdict(r) != "OVER" and abs(r["gpu"]) < 0.5, f"nothing changed, the clock wandering 15%: {r['gpu']:+.2f} ms")
        r = read([sample(d, "c.csv", (15.2, 32), (14, 32), 0.15, True)])
        check(verdict(r) == "OVER" and 0.7 < r["gpu"] < 1.7, f"1.2 ms of GPU reads OVER with somebody's window in the way ({r['gpu']:+.2f} ms)")
        r = read([sample(d, "i.csv", (14, 34), (14, 32))])
        check(verdict(r) == "OVER" and 3 < r["cpu"] < 6, f"2 M instructions a frame read OVER ({r['cpu']:+.1f}%)")
        climb = lambda *more: {"on": [(0, 15.1 + (more[0] if more else 0)), (0, 16.0), (0, 17.8), (0, 22.8)], "off": [(0, 15.1), (0, 15.9), (0, 17.7), (0, 22.7)]}
        check(abs(of_match(climb(8.0), True)) < 0.2 and of_match(climb(8.0), False) > 0.5, "two builds' played blocks are compared one by one, a spike in one of them is no cost")
        check(of_match({"on": [(0, x[1] + 1) for x in climb()["on"]], "off": climb()["off"]}, True) > 1 and of_view({"on": [(0, 33), (0, 34), (0, 33), (0, 41)], "off": [(0, 32)] * 4}) == 1, "and a cost in every block is one")
        r = read([sample(d, "g.csv", (12.5, 32), (14, 32), 0.15)])
        check(verdict(r) == "ok" and r["gpu"] < -1, f"a change that saves is ok: {r['gpu']:+.2f} ms")
        a, b = sample(d, "a.csv", (14, 32), (14, 32)), sample(d, "b.csv", (15.2, 32), (15.2, 32))
        r = read([Samples({k: {"off": a[k]["off"], "on": b[k]["on"]} for k in a})])
        check(verdict(r) == "OVER", f"two builds' files read as one ({r['gpu']:+.2f} ms)")
        r = read([sample(d, f"v{i}.csv", (15.6, 32), (14, 32), only="wood") for i in range(2)])
        check(verdict(r) == "OVER" and r["gpu"] < 0.6, f"1.6 ms in the wood alone is OVER though the mean reads {r['gpu']:+.2f}")
        r = read([sample(d, "z.csv", (0, 32), (0, 32))])
        check(verdict(r) == "nothing" and "counter" in r["why"], "a GPU counter that reads nothing is no ok")
        # Only the moments of one and the same match are read: after the parting the after build is made dear here.
        sample(d, "p0.csv", (14, 32), (14, 32), marks="a b c d"); sample(d, "p1.csv", (14, 32), (14, 32), marks="a b x y")
        r = read([load(os.path.join(d, "p0.csv"), os.path.join(d, "p1.csv"))])
        check(verdict(r) == "parted" and r["same"] == 2 and r["moments"] == 2 and EXITS["parted"] == 3, "matches that part are not called ok")
        pair = lambda: load(os.path.join(d, "p0.csv"), os.path.join(d, "p1.csv"))
        sample(d, "w0.csv", (14, 32), (14, 32), marks="a b c d"); sample(d, "w1.csv", (14, 32), (14, 32), marks="a b c d")
        whole = lambda: load(os.path.join(d, "w0.csv"), os.path.join(d, "w1.csv"))
        r = read([pair(), whole()])
        check(verdict(r) != "parted" and r["crowd"] == 1 and r["moments"] == 6, "a run played alike to the end says the crowd parted the other")
        for w in ("w0.csv", "w1.csv"): sample(d, "o" + w, (14, 32), (14, 32), marks="a b", end="the match was over")
        r = read([pair(), load(os.path.join(d, "ow0.csv"), os.path.join(d, "ow1.csv"))])
        check(verdict(r) == "parted" and "crowd" not in r, "a run alike but over early clears no parting")
        r = read([pair(), pair()])
        check(verdict(r) == "parted" and r["partings"] == 2, "parted twice is a changed match")
        global LOG
        log, LOG, said = LOG, os.path.join(d, "log.jsonl"), []
        near, far = {"n": 16, "gpu": 0.28, "gpu_ci": 0.47, "cpu": -0.8, "cpu_ci": 1.9, "view_ci": 0.91, "views": {"wood": 1.03, "far": 0.15}}, {"n": 16, "gpu": 0.83, "gpu_ci": 0.30, "cpu": 0.1, "cpu_ci": 0.3, "view_ci": 0.6, "views": {"wood": 0.9}}
        calm = {**near, "n": 32, "gpu": 0.05, "gpu_ci": 0.3, "cpu": 0.1, "cpu_ci": 1.0, "view_ci": 0.5, "views": {"wood": 0.3}}
        for runs, want in (([near, calm], (2, 0)), ([far], (1, 1)), ([near, near, near], (3, 1))):
            had = []
            with contextlib.redirect_stdout(io.StringIO()): code = measure("builds", "x -> y", lambda i: (had.append(1), runs[i])[1], GPU_LIMIT, 3)
            check((len(had), code) == want, f"an OVER that only just is one is run again, a clear one is not {(len(had), code)}")
        for runs in ([pair, pair, pair], [pair, whole, whole]):
            had = []
            with contextlib.redirect_stdout(io.StringIO()): code = measure("builds", "x -> y", lambda i: (had.append(runs[i]()), read(had))[1], GPU_LIMIT, 3)
            said.append((len(had), code))
        LOG = log
        check(said[0] == (2, 3) and said[1][0] >= 2 and said[1][1] == 0, f"it runs again after a parting, twice at most for a changed match {said}")
        with contextlib.redirect_stdout(io.StringIO()) as out:      # a line of the log's first hour, and one of 25 December
            say("A -> A", {"n": 16, "gpu": 0.1, "gpu_ci": 0.5, "cpu": 3.0, "cpu_ci": 1.6, "views": {"base": 0.1}}, "OVER")
            say("anchor -> tree", {"n": 16, "gpu": 0.2, "gpu_ci": 0.5, "cpu": 0.3, "cpu_ci": 1.3, "same": 3, "of": 4, "views": {"base": 0.1}}, "parted")
        check("OVER" in out.getvalue() and "3 of 4 moments" in out.getvalue(), "the log's oldest lines can be read")
        check((called("/x/job-1/StarForge.app"), called(os.path.join(os.path.dirname(LOG), "anchor.app"))) == ("job-1/StarForge", "anchor"), "the log says which build it was")
        r = read([sample(d, "e.csv", (14, 32), (14, 32), marks="a b", end="the match was over")])
        check(verdict(r) == "unclear" and r["early"] == "the match was over", "nor is a match that ended early")
        r = read([sample(d, "e.csv", (14, 32), (14, 32), marks="a b", end="the match was over") for _ in range(2)])
        check(verdict(r) == "unclear" and r["moments"] == 4, "nor are two of them, four moments together")
        sample(d, "s0.csv", (14, 32), (14, 32), marks="a b c d"); sample(d, "s1.csv", (14, 32), (14, 32), marks="w x y z")
        r = read([load(os.path.join(d, "s0.csv"), os.path.join(d, "s1.csv"))])
        check(verdict(r) == "parted" and r["n"] == 0, "matches apart from the first moment are parted, not unmeasured")
        with contextlib.redirect_stdout(io.StringIO()) as out: say("x -> y", r, "parted")
        check("before the first moment" in out.getvalue(), "and it is said")
        r = read([sample(d, "h.csv", (0, 32), (14, 32))])
        check(verdict(r) == "nothing", "one build's GPU counter silent is no ok either")
        global KEEP
        keep, KEEP = KEEP, d
        os.makedirs(os.path.join(d, "x.app")); os.makedirs(os.path.join(d, ANCHOR + ".app"))
        with open(os.path.join(d, "x.json"), "w") as f: json.dump({"session": "somebody", "at": "now", "time": time.time()}, f)
        check("another session's" in (refuse("x") or "") and refuse("x", True) is None and refuse("y") is None and "anchor" in (refuse(ANCHOR) or ""), "another session's build and the anchor are not overwritten")
        for n in ("x", ANCHOR): drop(n)
        def build(name, days):
            os.makedirs(os.path.join(KEEP, name + ".app"))
            with open(os.path.join(KEEP, name + ".json"), "w") as f: json.dump({"at": "", "time": time.time() - days * 86400, "head": "h", "files": {"A": name}}, f)
        global tree
        real, tree = tree, lambda: {"head": "h", "files": {"A": "now"}}
        names = lambda: [n for _, n in weeks()]
        check(not week_due(), "without an anchor no weekly build is due")
        build(ANCHOR, 6); check(not week_due(), "nor six days after it")
        drop(ANCHOR); build(ANCHOR, 8); check(week_due(), "after eight days one is")
        tree = lambda: {"head": "h", "files": {"A": ANCHOR}}
        check(not week_due(), "but not of an unchanged game")
        tree = lambda: {"head": "h", "files": {"A": "now"}}
        build("tree-1", 0)
        with open(os.path.join(KEEP, "tree-1.app", "f"), "w") as f: f.write("game")
        said, today = keep_week(os.path.join(KEEP, "tree-1.app")), time.strftime("week-%Y%m%d")
        drop("tree-1")
        check(names() == [ANCHOR, today] and os.path.exists(os.path.join(KEEP, today + ".app", "f")) and note_of(today)["files"] == {"A": "tree-1"}, f"it is a copy of a build made anyway, and outlives it: {said}")
        check(keep_week() == "no weekly build is due", "one a week")
        for n in (ANCHOR, today): drop(n)
        build(ANCHOR, 50)
        for d_ in (43, 36, 29, 22, 15, 8): build(f"week-000000{d_:02}", d_)
        thin(); left = names()
        check(len(left) == WEEKS + 1 and left[0] == ANCHOR and left[-1] == "week-00000008", f"six weeks without a monthly run: {WEEKS} stay, the newest among them")
        thin(); check(names() == left, "and no more go")
        drop(ANCHOR); build(ANCHOR, 20); thin()          # which one went above is a tie, decided by microseconds: it may be 15
        check(names() == [ANCHOR] + [n for n in left if n in ("week-00000015", "week-00000008")], "a new anchor clears those before it")
        tree, KEEP = real, keep
    a, b = {"head": "h", "files": {"A": "1", "B": "1"}}, {"head": "h", "files": {"A": "1", "B": "2", "C": "gone"}}
    check(differ(a, b) == ["B", "C"] and differ(a, a) == [], "what two builds differ in")
    check(judge(0.3, 0.4, 0.5) == "unclear" and judge(0.6, 0.7, 0.5) == "unclear" and judge(0.2, 0.2, 0.5) == "ok" and judge(0.6, 0.3, 0.5) == "OVER", "the verdict's edges")
    check(verdict({"n": 0}) == "nothing", "no samples is no verdict")
    print(f"{len(failed)} failed")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
