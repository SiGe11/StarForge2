#!/usr/bin/env python3
"""Pre-flight before a heavy run (backlog 68): refuse or fix what voids or stalls an evaluation, before it starts.

  python3 Tools/preflight.py editor [--throttle TEXT] [--hold PID] [--fix]
  python3 Tools/preflight.py player [--hold PID] [--fix]

Called by `Tools/editor.sh eval` (editor), `Tools/player_eval.py run` and `Tools/queue.py player-eval` (player);
by hand it only reads. Prints one `preflight: OK|FIXED|REFUSED ...` line, then a `preflight refused:` line per
refusal with what to do. Exit 0 to go ahead, 68 refused (a code free in editor.sh, player_eval.py and the queue).

Checks:
  screen     CGSSessionScreenIsLocked in IOConsoleUsers (absent when unlocked): a warning, printed, never a refusal.
             A lock caps a windowed player at 20 fps, but an Editor Full finished on a locked screen (2026-12-02,
             docs/measurements.md), the step pin makes a slower frame cost only wall time, and a refusal would void
             every away-window run he locks the Mac for. A slow `clock:` line with "screen locked" here is the reason.
  display    AppleCLCD2 CurrentPowerState (0 read as off: unverified). --fix: `caffeinate -u -t 2` (declares the user
             active, which turns a display on). Never refuses.
  throttle   editor only: EditorThrottle.State's answer, passed in by editor.sh (--throttle). Not NoThrottling:
             refused (behind another app the run is ~25% slower: Scripts/Game/CLAUDE.md); never set here, so the
             user's Editor preference changes only by the documented call.
  keep-awake a caffeinate holding idle-system sleep off on behalf of PID or one of its ancestors (the queue
             runner's own counts); for the editor the display's too, which stalls it. A -batchmode player shows
             nothing, so its display may go dark. --fix starts `caffeinate -dims -w PID` (player: `-i`); refused if
             still not held.
  front      editor: refused while a windowed (not -batchmode) Quenchstone/StarForge player runs and the Editor is
             not the front app (behind a player the Editor crawled: 18 s of play in ten minutes); never brings an
             app forward itself (the user may be at the Mac). Otherwise not required: the Editor keeps its speed
             behind other apps at No Throttling, and a -batchmode player has no window.
  power      `pmset -g batt` source and charge, printed for the record.
Test fakes (environment): SF_PREFLIGHT_LOCKED=0|1, SF_PREFLIGHT_WINDOWED=<pid list>, SF_PREFLIGHT_FRONT=<app name>,
SF_PREFLIGHT_DISPLAY=on|off, SF_PREFLIGHT_NO_CAFFEINATE=1 (keep-awake reads as held, nothing started),
SF_PREFLIGHT_REFUSE=<text> (one refusal with that text)."""
import argparse, json, os, re, subprocess, sys, time

REFUSED = 68
PLAYERS = re.compile(r"(Quenchstone|StarForge)\.app/Contents/MacOS/(Quenchstone|StarForge)")


def run(argv, timeout=10):
    try:
        return subprocess.run(argv, capture_output=True, text=True, timeout=timeout, errors="replace").stdout or ""
    except (OSError, subprocess.SubprocessError):
        return ""


def screen_locked():
    """True, False, or None when unread."""
    if os.environ.get("SF_PREFLIGHT_LOCKED") is not None:
        return os.environ["SF_PREFLIGHT_LOCKED"] == "1"
    out = run(["/bin/sh", "-c", "ioreg -n Root -d1 -a | plutil -extract IOConsoleUsers json -o - -"])
    try:
        users = json.loads(out)
    except ValueError:
        return None
    on = [u for u in users if u.get("kCGSSessionOnConsoleKey")] or users
    return any(u.get("CGSSessionScreenIsLocked") for u in on)


def display_on():
    """True if any built-in/attached panel reads powered, False if all read off, None unread."""
    if os.environ.get("SF_PREFLIGHT_DISPLAY"):
        return os.environ["SF_PREFLIGHT_DISPLAY"] == "on"
    states = re.findall(r'"CurrentPowerState"=(\d+)', run(["ioreg", "-r", "-c", "AppleCLCD2", "-d1", "-l"]))
    return None if not states else any(int(s) > 0 for s in states)


def ancestors(pid):
    out, seen = [], set()
    while pid and pid > 1 and pid not in seen:
        seen.add(pid)
        out.append(pid)
        try:
            pid = int(run(["ps", "-o", "ppid=", "-p", str(pid)]).strip() or 0)
        except ValueError:
            break
    return out


def keep_awake(hold, display=True):
    """The caffeinate pid holding idle-system sleep (and the display's) off on behalf of hold or an ancestor, or None."""
    if os.environ.get("SF_PREFLIGHT_NO_CAFFEINATE"):
        return "faked"
    chain = set(ancestors(hold))
    held = {}       # caffeinate pid -> (on-behalf pid, kinds)
    cur = None
    for line in run(["pmset", "-g", "assertions"]).splitlines():
        m = re.match(r"\s*pid (\d+)\(caffeinate\): \[\S+\] \S+ (\w+) ", line)
        if m:
            cur = int(m.group(1))
            held.setdefault(cur, [None, set()])[1].add(m.group(2))
            continue
        # `caffeinate -w PID`: "on behalf of Process ID PID"; `caffeinate <cmd>`: "on behalf of 'cmd' (pid PID)"
        m = re.search(r"on behalf of (?:Process ID |'[^']*' \(pid )(\d+)", line)
        if m and cur is not None:
            held[cur][0] = int(m.group(1))
        elif not line.startswith("\t"):
            cur = None
    for cpid, (who, kinds) in held.items():
        if who in chain and {"PreventUserIdleSystemSleep"} | ({"PreventUserIdleDisplaySleep"} if display else set()) <= kinds:
            return cpid
    return None


def windowed_players():
    if os.environ.get("SF_PREFLIGHT_WINDOWED") is not None:
        return [p for p in os.environ["SF_PREFLIGHT_WINDOWED"].split(",") if p]
    found = []
    for line in run(["ps", "-axo", "pid=,args="]).splitlines():
        pid, _, args = line.strip().partition(" ")
        if PLAYERS.search(args) and "-batchmode" not in args:
            found.append(pid)
    return found


def front_app():
    if os.environ.get("SF_PREFLIGHT_FRONT"):
        return os.environ["SF_PREFLIGHT_FRONT"]
    asn = run(["lsappinfo", "front"]).strip()
    m = re.match(r'"([^"]*)"', run(["lsappinfo", "info", asn]).strip()) if asn else None
    return m.group(1) if m else "?"


def power():
    lines = run(["pmset", "-g", "batt"]).splitlines()
    src = re.search(r"'([^']+)'", lines[0]) if lines else None
    pct = re.search(r"(\d+%;\s*[^;]+)", lines[1]) if len(lines) > 1 else None
    return f"{src.group(1) if src else '?'}{', ' + pct.group(1).replace(';', '') if pct else ''}"


def check(kind, throttle=None, hold=None, fix=False):
    """(exit code, report lines). Each check reads, fixes what it may, and reads again."""
    notes, refusals, fixed = [], [], []
    if os.environ.get("SF_PREFLIGHT_REFUSE"):
        refusals.append(os.environ["SF_PREFLIGHT_REFUSE"])
    locked = screen_locked()
    if locked:
        notes.append("screen locked (warning: may slow the run, never its results; only the user can unlock)")
    else:
        notes.append("screen unlocked" if locked is False else "screen unread")
    on = display_on()
    if on is False and fix and kind == "editor":
        run(["caffeinate", "-u", "-t", "2"], timeout=5)
        time.sleep(0.5)
        on = display_on()
        if on:
            fixed.append("display woken")
    notes.append({True: "display on", False: "display reads off", None: "display unread"}[on])
    if kind == "editor":
        m = re.search(r"InteractionMode=(\S+)", throttle or "")
        t = m.group(1) if m else (throttle or "").strip()[:80]
        if t == "NoThrottling":
            notes.append("throttle NoThrottling")
        else:
            notes.append(f"throttle {t if m else 'unread'}")
            if m:
                refusals.append(f"Editor Interaction Mode is {t}, not NoThrottling (behind another app a run goes ~25% "
                                "slower): queue a job `call StarForge.EditorTools.EditorThrottle.NoThrottling`, then the run")
            else:
                refusals.append(f"EditorThrottle.State could not be read ({t or 'no answer'}): the Editor may not be answering")
    if hold:
        lit = kind == "editor"
        c = keep_awake(hold, lit)
        for _ in range(10):         # a caffeinate the caller has just started takes a moment to assert
            if c:
                break
            time.sleep(0.1)
            c = keep_awake(hold, lit)
        if c is None and fix and not os.environ.get("SF_PREFLIGHT_NO_CAFFEINATE"):
            try:
                subprocess.Popen(["caffeinate", "-dims" if lit else "-i", "-w", str(hold)], stdout=subprocess.DEVNULL,
                                 stderr=subprocess.DEVNULL, start_new_session=True)
            except OSError:
                pass
            for _ in range(20):
                time.sleep(0.1)
                c = keep_awake(hold, lit)
                if c:
                    fixed.append("keep-awake started")
                    break
        if c:
            notes.append(f"keep-awake caffeinate {c} (for pid {hold} or its parents)")
        else:
            notes.append("keep-awake NOT held")
            refusals.append(f"no caffeinate holds {'display and ' if lit else ''}idle sleep off for pid {hold}: the Mac may sleep under the run")
    wp = windowed_players()
    if kind == "editor" and wp:
        fa = front_app()
        if fa == "Unity":
            notes.append(f"front Unity (windowed player {','.join(wp)} runs)")
        else:
            notes.append(f"front {fa}, windowed player {','.join(wp)} runs")
            refusals.append(f"a windowed player runs (pid {','.join(wp)}) and {fa} is in front: the Editor behind a player "
                            "crawls; wait for the player to end (an app is never brought forward here: the user may be at the Mac)")
    else:
        notes.append("front not required" + (" (-batchmode)" if kind == "player" else " (no windowed player)"))
    notes.append("power " + power())
    verdict = "REFUSED" if refusals else ("FIXED" if fixed else "OK")
    lines = [f"preflight: {verdict} ({kind}{'; ' + ', '.join(fixed) if fixed else ''}): " + "; ".join(notes)]
    lines += [f"preflight refused: {r}" for r in refusals]
    return (REFUSED if refusals else 0), lines


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("kind", choices=["editor", "player"])
    ap.add_argument("--throttle", help="EditorThrottle.State's answer (editor.sh passes it)")
    ap.add_argument("--hold", type=int, help="the run's process: keep-awake must be held for it or a parent")
    ap.add_argument("--fix", action="store_true", help="wake the display, start the keep-awake")
    a = ap.parse_args()
    code, lines = check(a.kind, a.throttle, a.hold, a.fix)
    print("\n".join(lines), flush=True)
    return code


if __name__ == "__main__":
    sys.exit(main())
