#!/usr/bin/env python3
"""Test runs of a windowless player beside the user's own work: low priority, and one pause for all of them.

    argv = background_run.low(argv)              # the same command, at utility priority
    code = background_run.wait(proc, seconds)    # its exit code; None when it ran out of time. A paused run's clock stands.
                                                 # Keeps the Mac awake meanwhile, but not through a pause
    background_run.hold()                        # waits here while testing is paused: call it before a launch

  python3 Tools/background_run.py pause | resume | state | --selftest      (the first three the same as Tools/queue.py pause | resume | status)

Utility priority hands the fast cores to whatever the user does and takes them when nobody else wants them (a 360 s
league match: 8.8 s against 8.2 s). Never `taskpolicy -b`: it pins a run to the slow cores (47 s for the same match)
and its counters read otherwise. A pause stops every -batchmode player where it stands (SIGSTOP) and keeps the queue
from starting its next job (one already in the Editor runs to its end); resume lets them go on. An evaluation's step is
pinned to its frames, so neither changes a result. A windowed player (the user's own game, a full-screen measurement) is
never touched.
"""
import os, re, signal, subprocess, sys, time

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


def hold(say=print, nap=2.0):
    """Returns once testing is not paused; the seconds it waited."""
    t0 = time.time()
    if paused():
        say(f"testing is {paused()}: waiting for `python3 Tools/queue.py resume`", flush=True)
        while paused():
            time.sleep(nap)
    return time.time() - t0


def players():
    """[(pid, stopped)] of the windowless players of this game, any copy (SF_PAUSE_PLAYERS: a selftest's own pids)."""
    out = subprocess.run(["ps", "-axo", "pid=,state=,args="], capture_output=True, text=True, errors="replace").stdout
    found, only = [], os.environ.get("SF_PAUSE_PLAYERS")
    for line in out.splitlines():
        pid, state, args = (line.split(None, 2) + ["", "", ""])[:3]
        if only is not None:
            if pid in only.split(): found.append((int(pid), state.startswith("T")))
            continue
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
    left, awake, looked = float(seconds), None, 0.0
    try:
        while True:
            t0 = time.monotonic()      # stands still while the Mac sleeps
            if paused():
                if awake: awake.terminate(); awake.wait(); awake = None      # a pause has no end of its own: the Mac may sleep in it
                if not stopped(proc.pid):          # started while the pause was being set
                    signal_players(signal.SIGSTOP)
                    if not paused(): signal_players(signal.SIGCONT)          # resumed in between
            elif awake is None:
                awake = subprocess.Popen(["caffeinate", "-i", "-w", str(proc.pid)], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
            if look and t0 - looked >= every:
                look(); looked = t0
            try:
                return proc.wait(timeout=nap)
            except subprocess.TimeoutExpired:
                pass
            if left < nap * 5 and stopped(proc.pid):
                continue
            if not paused():
                left -= min(time.monotonic() - t0, nap * 3)
            if left <= 0:
                return None
    finally:
        if awake: awake.terminate()


def signal_players(sig):
    """SIGSTOP to the running ones, SIGCONT to the stopped ones; how many."""
    n = 0
    for pid, is_stopped in players():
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
