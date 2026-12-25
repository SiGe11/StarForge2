#!/usr/bin/env python3
"""Is the author at the Mac? Every session asks this instead of him (his word 2026-12-25: "Detect if away ir returned").

  presence.py            HERE or AWAY and why (exit 0 HERE, 1 AWAY)
  presence.py away|here  he told a session that he leaves / is back or at the Mac: his word goes before the clock
  presence.py wait       ends when he is back; a session with held questions runs it in the background and asks when it ends
  presence.py ask        he asked this session, from his phone, whether it has questions: its cards go through for 15 min
  presence.py --selftest

AWAY: he said he leaves and has touched nothing since; or the screen is locked; or no key, mouse or trackpad for 10 min with
no video or call on. What he writes from his phone touches no key here, so it does not make him HERE.
.claude/hooks/presence.py refuses AskUserQuestion while this says AWAY and he has not asked for the questions."""
import json, os, subprocess, sys, time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "Tools"))
import quiet_cost

WORD = os.path.join(ROOT, ".git", "sf_presence.json")      # shared by the sessions, never committed
IDLE = 10 * 60          # s without a touch; Slack's own limit
GRACE = 3 * 60          # s he may still use the Mac after "I'm leaving"
SAID = 60 * 60          # s "I'm here" holds without a touch (he sits at the Mac with his phone)
LOOK = 20               # s between two looks of `wait`
ASKED = 15 * 60         # s a session's cards go through after he asked it for its questions


def span(s):
    return f"{s:.0f} s" if s < 90 else f"{s / 60:.0f} min" if s < 5400 else f"{s / 3600:.1f} h"


def decide(now, idle, locked, video, word):
    said, at = word or (None, 0)
    if idle is None:
        return said or "HERE", "macOS does not say when the keys were used; " + ("his last word" if said else "he has not said he left")
    if said == "AWAY" and now - idle <= at + GRACE: return "AWAY", f"he said he leaves, {span(now - at)} ago, and has touched nothing since"
    if locked: return "AWAY", "the screen is locked"
    if idle < IDLE: return "HERE", f"keys, mouse or trackpad used {span(idle)} ago"
    if said == "HERE" and now - at < SAID: return "HERE", f"he said so {span(now - at)} ago"
    if video: return "HERE", f"a video or call is on (nothing touched for {span(idle)})"
    return "AWAY", f"nothing touched for {span(idle)}"


def word():
    try:
        with open(WORD) as f: d = json.load(f)
        return d["said"], float(d["at"])
    except (OSError, ValueError, KeyError, TypeError):
        return None


def say(said):
    tmp = f"{WORD}.{os.getpid()}"
    with open(tmp, "w") as f: json.dump({"said": said, "at": time.time()}, f)
    os.replace(tmp, WORD)


def asked(session, now=None):
    """He asked this session for its questions a moment ago."""
    try: return 0 <= (now or time.time()) - os.path.getmtime(f"{WORD}.ask-{session}") < ASKED
    except OSError: return False


def ask(session):
    folder, name = os.path.split(WORD)
    for f in os.listdir(folder):      # those of sessions long done
        if f.startswith(name + ".ask-") and time.time() - os.path.getmtime(os.path.join(folder, f)) > ASKED: os.remove(os.path.join(folder, f))
    open(f"{WORD}.ask-{session}", "w").close()


def state():
    a = quiet_cost.around()
    return decide(time.time(), quiet_cost.untouched(), a["locked"], a["video"], word())


def wait(look=state, nap=time.sleep, clock=time.time):
    t0 = clock()
    while True:
        s, why = look()
        if s == "HERE": return f"HERE after {span(clock() - t0)}: {why}"
        nap(LOOK)


def selftest():
    now, bad = 1_000_000.0, 0
    m = 60
    rows = [  # what, idle, locked, video, word (said, s ago), expected
        ("typing", 2, False, False, None, "HERE"),
        ("reading, 9 min", 9 * m, False, False, None, "HERE"),
        ("left without a word, 11 min", 11 * m, False, False, None, "AWAY"),
        ("watching a video, 50 min", 50 * m, False, True, None, "HERE"),
        ("locked the screen and left", 5, True, False, None, "AWAY"),
        ("said he leaves, last key as he sent it", 60, False, False, ("AWAY", 60), "AWAY"),
        ("said he leaves, packs up for 2 min", 1, False, False, ("AWAY", 2 * m), "AWAY"),
        ("said he leaves from his phone, a video left on", 40 * m, False, True, ("AWAY", 5 * m), "AWAY"),
        ("said he leaves, still working 10 min later", 1, False, False, ("AWAY", 10 * m), "HERE"),
        ("back after 2 h, says nothing", 3, False, False, ("AWAY", 120 * m), "HERE"),
        ("back, then gone again without a word", 30 * m, False, False, ("AWAY", 120 * m), "AWAY"),
        ("says he is at the Mac, on his phone", 40 * m, False, False, ("HERE", 30 * m), "HERE"),
        ("said so yesterday", 40 * m, False, False, ("HERE", 1440 * m), "AWAY"),
        ("said he is here, then locked", 40 * m, True, False, ("HERE", 30 * m), "AWAY"),
        ("macOS silent, no word", None, False, False, None, "HERE"),
        ("macOS silent, he said he leaves", None, False, False, ("AWAY", 30 * m), "AWAY"),
    ]
    for what, idle, locked, video, w, want in rows:
        got, why = decide(now, idle, locked, video, w and (w[0], now - w[1]))
        bad += got != want
        print(f"{'ok  ' if got == want else 'FAIL'} {what}: {got}, {why}")

    looks, naps = iter([("AWAY", "x")] * 3 + [("HERE", "keys used 1 s ago")]), []
    out = wait(lambda: next(looks), naps.append, lambda: now + sum(naps))
    ok = out == "HERE after 60 s: keys used 1 s ago" and naps == [LOOK] * 3
    bad += not ok; print("ok  " if ok else "FAIL", "the waiter ends at the first look that finds him:", out)

    # the hook, as Claude Code calls it, with each answer
    hook = os.path.join(ROOT, ".claude", "hooks", "presence.py")
    ask("selftest")
    for s, tool, session, denied in (("AWAY", "AskUserQuestion", "x", True), ("HERE", "AskUserQuestion", "x", False), ("AWAY", "Bash", "x", False),
                                     ("AWAY", "AskUserQuestion", "selftest", False)):
        r = subprocess.run([sys.executable, hook], input=json.dumps({"hook_event_name": "PreToolUse", "session_id": session, "tool_name": tool, "tool_input": {}}), capture_output=True, text=True, env={**os.environ, "SF_PRESENCE_TEST": s})
        said = json.loads(r.stdout)["hookSpecificOutput"]["permissionDecision"] if r.stdout.strip() else None
        ok = r.returncode == 0 and not r.stderr and said == ("deny" if denied else None)
        bad += not ok; print("ok  " if ok else "FAIL", f"hook, {s}, {tool}{', he asked for the questions' if session == 'selftest' else ''}: {said or 'let through'}", r.stderr.strip()[-200:])
    ok = asked("selftest") and not asked("x") and not asked("selftest", time.time() + ASKED + 5)
    os.remove(f"{WORD}.ask-selftest")
    bad += not ok; print("ok  " if ok else "FAIL", "his asking opens that session alone, for a quarter of an hour")
    print(f"{bad} failed")
    return bad > 0


if __name__ == "__main__":
    a = sys.argv[1:]
    if a == ["--selftest"]: sys.exit(selftest())
    if a in (["away"], ["here"]): say(a[0].upper())
    elif a == ["ask"]:
        me = os.environ.get("SF_SESSION")
        if not me: sys.exit("no SF_SESSION: run it from the session he asked")
        ask(me); print("his cards from this session go through for 15 min"); sys.exit(0)
    elif a == ["wait"]: print(wait(), flush=True); sys.exit(0)
    elif a: sys.exit(__doc__)
    s, why = state()
    print(f"{s}: {why}")
    sys.exit(s == "AWAY")
