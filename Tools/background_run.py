#!/usr/bin/env python3
"""Test runs of a windowless player beside the user's own work: low priority, and one pause for all of them.

    argv = background_run.low(argv)              # the same command, at utility priority
    code = background_run.wait(proc, seconds)    # its exit code; None when it ran out of time. A paused run's clock stands.
                                                 # Keeps the Mac awake meanwhile, but not through a pause
    background_run.hold()                        # waits here while testing is paused: call it before a launch
    with background_run.alone("what"): ...       # the other test runs stand still for the body (Tools/quiet_cost.py's half minute)

  python3 Tools/background_run.py pause | resume | state | --selftest      (the first three the same as Tools/queue.py pause | resume | status)

Utility priority hands the fast cores to whatever the user does and takes them when nobody else wants them (a 360 s
league match: 8.8 s against 8.2 s). Never `taskpolicy -b`: it pins a run to the slow cores (47 s for the same match)
and its counters read otherwise. A pause stops every -batchmode player where it stands (SIGSTOP) and keeps the queue
from starting its next job (one already in the Editor runs to its end); resume lets them go on. An evaluation's step is
pinned to its frames, so neither changes a result. A windowed player (the user's own game, a full-screen measurement) is
never touched.
**A cost check has the Mac to itself for its half minute** (`alone`; the author's card, 2026-12-26: beside other runs five of
eight read "unclear"): no Editor job starts and no trial that times itself by the real clock (`hold(clock=True)`); those
under way, another session's Editor window too, are waited out, ten minutes at most: then it measures beside them and says
so. The other players are stopped where they stand and go on after it, but never a trial by the clock: it would measure the
stop. A check that dies leaves nothing standing: its mark counts only while it holds the lock on it, which goes with the
process, and every waiting run starts its player again when it finds it stopped by nobody.
"""
import contextlib, fcntl, os, re, signal, subprocess, sys, time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PLAYERS = re.compile(r"\.app/Contents/MacOS/(Quenchstone|StarForge)$")      # any copy, whatever its folder is called


def flag():
    return os.path.join(os.environ.get("SF_QUEUE_DIR") or os.path.join(ROOT, ".git", "sf_queue"), "PAUSED")


def low(argv):
    """argv at utility priority. Innermost: a priority set on /usr/bin/time does not reach the player it starts."""
    return ["/usr/sbin/taskpolicy", "-c", "utility"] + list(argv)


def paused():
    """When testing was paused (text), or None."""
    try:
        with open(flag()) as f:
            return f.read().strip() or "paused"
    except OSError:
        return None


def mark():
    return os.path.join(os.path.dirname(flag()), "MEASURING")


def measuring(soon=False):
    """What a living cost check of another process measures just now, or None; `soon`: also one that waits to begin.
    Living is who holds the lock, not who has the pid: after a restart that is somebody else's."""
    try:
        with open(mark()) as f:
            pid, stage, what = f.read().split(None, 2)
            if int(pid) == os.getpid() or not (soon or stage == "now"): return None
            try: fcntl.flock(f, fcntl.LOCK_SH | fcntl.LOCK_NB)
            except BlockingIOError: return what.strip()
            return None
    except (OSError, ValueError):
        return None


def editor_job():
    """The queue runs a job in the Editor (its runner beats every few seconds)."""
    d = os.path.dirname(flag())
    try:
        with open(os.path.join(d, "RUNNER")) as f: beat = float(f.read().split()[1])
    except (OSError, ValueError, IndexError):
        return False
    return time.time() - beat < 60 and os.path.exists(os.path.join(d, "running.json"))


def editor_window():
    """Another session drives the Editor by hand: the queue has no job then, but the Editor may play."""
    try:
        with open(os.path.join(os.environ.get("SF_PAUSE_TEMP") or os.path.join(ROOT, "Temp"), "EDITOR_OWNER")) as f: sid, until = f.read().split()[:2]
        return sid not in ("queue-runner", os.environ.get("SF_SESSION")) and float(until) > time.time()
    except (OSError, ValueError):
        return False


def clocked(args):
    """A trial that reads the real clock: stopped, it would measure the stop."""
    return " -sflab " in args and " -sflabfast" not in args


def by_the_clock():
    if os.environ.get("SF_PAUSE_PLAYERS") is not None: return False      # a selftest: the real runs are none of its business
    out = subprocess.run(["ps", "-axo", "args="], capture_output=True, text=True, errors="replace").stdout
    return any(PLAYERS.search(l.split(" -", 1)[0]) and clocked(l) and not l.startswith("/usr/sbin/taskpolicy") for l in out.splitlines())


def in_the_way():
    """What a cost check waits out, in words, or None."""
    return ("the Editor's job" if editor_job() else "another session's Editor window" if editor_window()
            else "a trial by the clock" if by_the_clock() else None)


@contextlib.contextmanager
def alone(what, longest=600.0, nap=1.0, say=print):
    """The other test runs stand still while the body measures. Yields what still ran beside it (words), or None."""
    os.makedirs(os.path.dirname(mark()), exist_ok=True)
    with os.fdopen(os.open(mark(), os.O_RDWR | os.O_CREAT, 0o644), "r+") as f:
        def put(stage):       # in place: the lock is this file's, a new one would not have it
            text = f"{os.getpid()} {stage} {what}\n"
            f.seek(0); f.write(text); f.truncate(); f.flush()
        fcntl.flock(f, fcntl.LOCK_EX)
        try:
            put("soon")
            waited, told = 0.0, None
            while (p := paused()) or ((way := in_the_way()) and waited < longest):
                if not p:
                    waited += nap
                    if way != told: say(f"waiting for {way} to end", flush=True); told = way
                time.sleep(nap)
            put("now")
            signal_players(signal.SIGSTOP, others=True)
            yield way
        finally:
            f.seek(0); f.truncate(); f.flush()
            if not paused(): signal_players(signal.SIGCONT, others=True)


def hold(say=print, nap=2.0, clock=False):
    """Returns once testing is not paused and no cost check runs (`clock`, for a trial by the real clock: nor waits to
    begin); the seconds it waited."""
    t0 = time.time()
    if m := measuring(clock):
        say(f"a cost check has the Mac to itself for a moment ({m})", flush=True)
        while measuring(clock): time.sleep(nap / 4)
    if paused():
        say(f"testing is {paused()}: waiting for `python3 Tools/queue.py resume`", flush=True)
        while paused():
            time.sleep(nap)
    return time.time() - t0


def players(others=False):
    """[(pid, stopped)] of the windowless players of this game, any copy (SF_PAUSE_PLAYERS: a selftest's own pids); `others`: but a cost check's and trials by the clock."""
    out = subprocess.run(["ps", "-axo", "pid=,state=,args="], capture_output=True, text=True, errors="replace").stdout
    found, only = [], os.environ.get("SF_PAUSE_PLAYERS")
    for line in out.splitlines():
        pid, state, args = (line.split(None, 2) + ["", "", ""])[:3]
        if only is not None:
            if pid in only.split(): found.append((int(pid), state.startswith("T")))
            continue
        if others and (" -sfquiet " in args or clocked(args)): continue
        if PLAYERS.search(args.split(" -", 1)[0]) and " -batchmode" in args and not args.startswith(("/usr/bin/time", "/usr/sbin/taskpolicy")):
            found.append((int(pid), state.startswith("T")))
    return found


def stopped(pid):
    """True when pid, or a child of it (the player under /usr/bin/time), is stopped."""
    out = subprocess.run(["ps", "-axo", "pid=,ppid=,state="], capture_output=True, text=True).stdout
    rows = [l.split() for l in out.splitlines()]
    return any(r[2].startswith("T") and str(pid) in r[:2] for r in rows if len(r) == 3)


def wait(proc, seconds, nap=1.0, look=None, every=5.0):
    """proc's exit code, or None after `seconds` of its own running time: a pause or a sleep of the Mac does not count.
    look() is called every few seconds (what else ran meanwhile)."""
    left, awake, looked, stood, eased = float(seconds), None, 0.0, False, 0.0
    try:
        while True:
            t0 = time.monotonic()      # stands still while the Mac sleeps
            if paused():
                if awake: awake.terminate(); awake.wait(); awake = None      # a pause has no end of its own: the Mac may sleep in it
                if not stopped(proc.pid):          # started while the pause was being set
                    signal_players(signal.SIGSTOP)
                    if not paused(): signal_players(signal.SIGCONT)          # resumed in between
            else:
                if awake is None:
                    awake = subprocess.Popen(["caffeinate", "-i", "-w", str(proc.pid)], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
                if measuring():
                    stood = True
                    if not stopped(proc.pid) and measuring(): signal_players(signal.SIGSTOP, others=True)      # started as the check began
                elif stood or t0 - eased >= every:             # the check is over, or died, perhaps before this saw it
                    stood, eased = False, t0
                    if stopped(proc.pid) and not measuring() and not paused(): signal_players(signal.SIGCONT, others=True)
            if look and t0 - looked >= every:
                look(); looked = t0
            try:
                return proc.wait(timeout=nap)
            except subprocess.TimeoutExpired:
                pass
            if left < nap * 5 and stopped(proc.pid):
                continue
            if not paused() and not stood:
                left -= min(time.monotonic() - t0, nap * 3)
            if left <= 0:
                return None
    finally:
        if awake: awake.terminate()


def signal_players(sig, others=False):
    """SIGSTOP to the running ones, SIGCONT to the stopped ones; how many."""
    n = 0
    for pid, is_stopped in players(others):
        if is_stopped == (sig == signal.SIGCONT):
            try:
                os.kill(pid, sig)
                n += 1
            except OSError:
                pass
    return n


def pause():
    os.makedirs(os.path.dirname(flag()), exist_ok=True)
    if not paused():
        with open(flag(), "w") as f:
            f.write("paused since " + time.strftime("%H:%M:%S") + "\n")
    return signal_players(signal.SIGSTOP)


def resume():
    try:
        os.remove(flag())
    except FileNotFoundError:
        pass
    return signal_players(signal.SIGCONT)


def selftest():
    """A sleeping program of its own stands for a player, in a queue folder of its own: nothing real is paused."""
    import tempfile, threading
    failed = []
    def check(ok, what):
        print(("ok   " if ok else "FAIL ") + what)
        if not ok: failed.append(what)
    def awake(pid): return subprocess.run(["pgrep", "-f", f"caffeinate -i -w {pid}$"], capture_output=True).returncode == 0
    def soon(what, want=True):
        for _ in range(60):
            if what() == want: return True
            time.sleep(0.05)
        return False
    with tempfile.TemporaryDirectory() as d:
        os.environ["SF_QUEUE_DIR"] = d
        for early in (False, True):
            p = subprocess.Popen(["/bin/sleep", "6" if early else "2.5"])     # sleep's own clock runs on while it is stopped
            os.environ["SF_PAUSE_PLAYERS"] = str(p.pid)
            if early:
                with open(flag(), "w") as f: f.write("paused since a moment before the launch\n")
            got, looks = [], []
            t = threading.Thread(target=lambda: got.append(wait(p, 1.0 if early else 30, nap=0.1, look=lambda: looks.append(1), every=0.2)))
            t.start()
            if early:
                check(soon(lambda: stopped(p.pid)) and not awake(p.pid), "started while a pause was being set: stopped too")
            else:
                check(soon(lambda: awake(p.pid)), "the Mac is kept awake for a run")
                check(pause() == 1 and soon(lambda: awake(p.pid), False) and stopped(p.pid), "but not through a pause")
            time.sleep(1.5)
            check(not got, "a pause does not use up the run's time")
            resume()
            check(soon(lambda: stopped(p.pid), False) and soon(lambda: awake(p.pid)), "resumed: it runs, and keeps the Mac awake")
            t.join(10)
            check(got == ([None] if early else [0]) and soon(lambda: awake(p.pid), False), "out of time after its own running time" if early else "its exit code, and nothing keeps the Mac awake after it")
            check(len(looks) >= 2, "what else runs is looked at meanwhile")
            if p.poll() is None: p.kill(); p.wait()
        # a cost check beside a run: this process waits for the run, another one measures
        code = "import sys, time; sys.path.insert(0, %r); import background_run as b\nwith b.alone('a -> b', nap=0.1):\n    print('now', flush=True); time.sleep(%s)"
        for dies in (False, True):
            p = subprocess.Popen(["/bin/sleep", "30"])
            os.environ["SF_PAUSE_PLAYERS"] = str(p.pid)
            got = []
            t = threading.Thread(target=lambda: got.append(wait(p, 2.0, nap=0.1)))
            t.start(); time.sleep(0.3)
            c = subprocess.Popen([sys.executable, "-c", code % (os.path.join(ROOT, "Tools"), 60 if dies else 2.5)], stdout=subprocess.PIPE, text=True)
            c.stdout.readline()
            check(soon(lambda: stopped(p.pid)) and measuring() == "a -> b", "a cost check stops the other run")
            t1 = time.time()
            if dies: time.sleep(0.5); c.kill(); c.wait()
            else: hold(say=lambda *_, **__: None, nap=0.4); check(time.time() - t1 > 1.5, "and holds a launch back")
            check(soon(lambda: stopped(p.pid), False) and measuring() is None and not got, "after it the run goes on, its time not used up" if not dies else "a check that dies leaves nothing standing")
            t.join(10); c.wait()
            p.kill(); p.wait()
        # a check killed before the run's own look saw it, and a mark whose pid is somebody else's now
        p = subprocess.Popen(["/bin/sleep", "30"]); os.environ["SF_PAUSE_PLAYERS"] = str(p.pid)
        t = threading.Thread(target=lambda: wait(p, 4.0, nap=1.0, every=1.0)); t.start(); time.sleep(0.2)
        c = subprocess.Popen([sys.executable, "-c", code % (os.path.join(ROOT, "Tools"), 60)], stdout=subprocess.PIPE, text=True)
        c.stdout.readline(); was = stopped(p.pid); c.kill(); c.wait()
        check(was and soon(lambda: stopped(p.pid), False), "a check killed within its first second leaves nothing standing")
        with open(mark(), "w") as f: f.write(f"{os.getppid()} now left behind\n")
        check(measuring(True) is None, "a mark left behind counts for nothing, whoever has its pid now")
        p.kill(); p.wait(); t.join(10)
        # another session's Editor window: waited out, and a trial by the clock is not begun meanwhile
        os.environ.update(SF_PAUSE_TEMP=d, SF_SESSION="me")
        with open(os.path.join(d, "EDITOR_OWNER"), "w") as f: f.write(f"peer {time.time() + 60:.0f} a window\n")
        c = subprocess.Popen([sys.executable, "-c", code % (os.path.join(ROOT, "Tools"), 0.1)], stdout=subprocess.PIPE, text=True)
        said = c.stdout.readline(); quiet = lambda *_, **__: None
        check("Editor window" in said and measuring(True) == "a -> b" and measuring() is None and hold(say=quiet) < 0.5, "another session's window is waited out, a pinned run may begin meanwhile")
        threading.Timer(0.6, lambda: os.remove(os.path.join(d, "EDITOR_OWNER"))).start()
        check(hold(say=quiet, nap=0.4, clock=True) > 0.5 and c.wait() == 0, "a trial by the clock may not")
        with open(os.path.join(d, "EDITOR_OWNER"), "w") as f: f.write(f"me {time.time() + 60:.0f} a window\n")
        check(in_the_way() is None, "one's own window is not in the way")
        os.remove(os.path.join(d, "EDITOR_OWNER"))
        check(clocked("x/Quenchstone -batchmode -sflab A.Run -sflabout y") and not clocked("x/Quenchstone -batchmode -sflab A.Run -sflabfast"), "which trials go by the clock")
        with open(os.path.join(d, "RUNNER"), "w") as f: f.write(f"1 {time.time():.1f}\n")
        with open(os.path.join(d, "running.json"), "w") as f: f.write("{}")
        seen = []
        threading.Timer(1.0, lambda: (seen.append(measuring()), os.remove(os.path.join(d, "running.json")))).start()
        t0 = time.time()
        with alone("x", nap=0.1, say=quiet) as beside: pass
        check(0.8 < time.time() - t0 < 3 and beside is None and measuring(True) is None, "an Editor job under way is waited out")
        with open(os.path.join(d, "running.json"), "w") as f: f.write("{}")
        t0 = time.time()
        with alone("x", longest=0.3, nap=0.1, say=quiet) as beside: check(time.time() - t0 < 2 and "job" in beside, "but not for ever, and then it is said")
    print(f"{len(failed)} failed")
    return 1 if failed else 0


def main(argv):
    what = argv[0] if len(argv) == 1 else ""
    if what == "pause":
        n = pause()
        print(f"testing paused: {n} running player{'s' if n != 1 else ''} stopped, nothing new starts. Go on: python3 Tools/queue.py resume")
    elif what == "resume":
        n = resume()
        print(f"testing goes on: {n} player{'s' if n != 1 else ''} running again")
    elif what == "state":
        p = players()
        print(paused() or "not paused", f"; players: {p or 'none'}")
    elif what == "--selftest":
        return selftest()
    else:
        print(__doc__)
        return 2
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
