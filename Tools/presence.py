#!/usr/bin/env python3
"""Is the author at the Mac? Every session asks this instead of him (his word 2026-12-25: "Detect if away ir returned").

  presence.py            HERE or AWAY and why (exit 0 HERE, 1 AWAY)
  presence.py away|here  he told a session that he leaves / is back or at the Mac: his word goes before the clock
  presence.py wait       ends when he is back, with this session's kept questions; run in the background, it wakes the session to ask
  presence.py kept       the kept questions of every session
  presence.py settled [SESSION]   they need no card any more (he answered in text, or none matters to him)
  presence.py ask        he asked this session, from his phone, whether it has questions: its cards go through for 15 min
  presence.py --selftest

AWAY: he said he leaves and has touched nothing since; or the screen is locked; or no key, mouse or trackpad for 10 min with
no video or call on, or for two hours with one. What he writes from his phone touches no key here, so it does not make him HERE.
.claude/hooks/presence.py refuses AskUserQuestion while this says AWAY and he has not asked for the questions, and keeps the
questions, so that the session asks them when he is back, also those it has decided by a safe default ("make sure they ask", his
word 2026-12-25)."""
import json, os, re, subprocess, sys, time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "Tools"))
import quiet_cost

WORD = os.path.join(ROOT, ".git", "sf_presence.json")      # shared by the sessions, never committed
IDLE = 10 * 60          # s without a touch; Slack's own limit
GRACE = 3 * 60          # s he may still use the Mac after "I'm leaving"
SAID = 60 * 60          # s "I'm here" holds without a touch (he sits at the Mac with his phone)
FILM = 2 * 60 * 60      # s a video, a call or any program that keeps the display on speaks for him (his card, 2026-12-26)
LOOK = 20               # s between two looks of `wait`
ASKED = 15 * 60         # s a session's cards go through after he asked it for its questions
KEPT = os.path.join(ROOT, ".git", "sf_presence.kept")      # one file a session: what it could not ask him
ORPHAN = 12 * 3600      # s after which another session asks what the closed one could not
LIKE = 0.34             # share of the shorter text's words at which an answered question is a kept one, asked again
PLAIN = set("the and for not now may shall should would which what how that this with was are has have you his him its yes keep kept back leave recommended choose chose instead".split())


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
    if video and idle < FILM: return "HERE", f"a video or call is on (nothing touched for {span(idle)})"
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


def kept_file(session): return os.path.join(KEPT, re.sub(r"[^\w-]", "", str(session)) + ".json")


def kept(session):
    """{"items": [{"at", "text", "list", "told"}], "waiter": pid, "answered": time}"""
    try:
        with open(kept_file(session)) as f: d = json.load(f)
        return d if isinstance(d.get("items"), list) else {"items": []}
    except (OSError, ValueError, AttributeError): return {"items": []}


def write(session, d):
    os.makedirs(KEPT, exist_ok=True)
    tmp = f"{kept_file(session)}.{os.getpid()}"
    with open(tmp, "w") as f: json.dump(d, f)
    os.replace(tmp, kept_file(session))


def keep(session, text, listed=False):
    """A question he could not be asked, or (LISTED) the closing message's "Decided without you"; the newest list replaces the last."""
    d = kept(session)
    d["items"] = [i for i in d["items"] if i["text"] != text and not (listed and i.get("list"))] + [{"at": time.time(), "text": text, "list": listed}]
    write(session, d)


def settle(session, told_only=False):
    d = kept(session)
    d["items"] = [i for i in d["items"] if told_only and not i.get("told")]
    if d["items"]: write(session, d)
    elif os.path.exists(kept_file(session)): os.remove(kept_file(session))


def words(text): return set(re.findall(r"[^\W_]{3,}", text.lower())) - PLAIN


def answered(session, questions):
    """He has answered a card: each question on it settles the one kept question it is likest to (they are asked again in other words),
    and a list it speaks of. What no question fits stays kept: a card holds four, and it may have been about something else."""
    d = kept(session)
    for q in questions:
        said = words(f"{q.get('question')} {q.get('header')} " + " ".join(str(o.get("label")) for o in q.get("options") or []))
        like = lambda i: len(said & words(i["text"])) / max(1, min(len(said), len(words(i["text"]))))
        told = [i for i in d["items"] if i.get("told") and like(i) >= LIKE]
        best = max((i for i in told if not i.get("list")), key=like, default=None)
        gone = [i for i in told if i.get("list") or i is best]
        d["items"] = [i for i in d["items"] if not any(i is g for g in gone)]
    d["answered"] = time.time()
    write(session, d)


def more(session):
    """After the reminder he answered a card, and a question that was kept is still open: remind once or twice more, then it is the session's word."""
    d = kept(session)
    return d.get("answered", 0) > d.get("reminded", 0) and any(1 <= int(i.get("told") or 0) < 3 and not i.get("list") for i in d["items"])


def alive(pid):
    try: os.kill(int(pid), 0); return True
    except (OSError, TypeError, ValueError): return False


def reminder(session, who="you"):
    """What a session is handed when he is back, or None."""
    d = kept(session)
    if not d["items"]: return None
    for i in d["items"]: i["told"] = int(i.get("told") or 0) + 1
    d["reminded"] = time.time()
    write(session, d)
    return ("The author is at the Mac again. While he was away " + who + " could not ask him this:\n" + "\n".join("- " + i["text"] for i in d["items"]) +
            "\nAsk him now by AskUserQuestion, before other work (not if he is just leaving), also what was decided by a safe default since (\"I chose X: keep it, or Y?\"). "
            "What matters to him: what a player sees or feels, a rule or number of the game, a target taken or missed, a cost, a licence, anything hard to undo. "
            "Not file names, tools or the order of work. Leave out what he has answered in text. A list in the closing message does not replace the card. "
            f"A question that is still here though he has answered it, or nothing left that matters: `python3 Tools/presence.py settled{'' if who == 'you' else ' ' + session}`.")


def orphans(now=None):
    """Sessions that keep questions, run no waiter and have not moved for half a day: a new session asks for them."""
    if not os.path.isdir(KEPT): return []
    out = []
    for f in sorted(os.listdir(KEPT)):
        if not f.endswith(".json"): continue
        d, path = kept(f[:-5]), os.path.join(KEPT, f)
        if not d["items"] and time.time() - os.path.getmtime(path) > ORPHAN: os.remove(path); continue
        if d["items"] and not alive(d.get("waiter")) and (now or time.time()) - os.path.getmtime(path) > ORPHAN: out.append(f[:-5])
    return out


def state():
    a = quiet_cost.around()
    return decide(time.time(), quiet_cost.untouched(), a["locked"], a["video"], word())


def wait(look=state, nap=time.sleep, clock=time.time):
    t0 = clock()
    while True:
        s, why = look()
        if s == "HERE": return f"HERE after {span(clock() - t0)}: {why}"
        nap(LOOK)


def wait_for(session):
    """`wait`, known to the hook as this session's waiter."""
    if session: write(session, {**kept(session), "waiter": os.getpid()})
    said = wait()
    if session:
        d = kept(session); d.pop("waiter", None); write(session, d)
        said += "\n" + (reminder(session) or "Nothing was kept for him.")
        if not kept(session)["items"]: settle(session)
    return said


def selftest():
    now, bad = 1_000_000.0, 0
    m = 60
    rows = [  # what, idle, locked, video, word (said, s ago), expected
        ("typing", 2, False, False, None, "HERE"),
        ("reading, 9 min", 9 * m, False, False, None, "HERE"),
        ("left without a word, 11 min", 11 * m, False, False, None, "AWAY"),
        ("watching a video, 50 min", 50 * m, False, True, None, "HERE"),
        ("a video left running, 2.1 h", 126 * m, False, True, None, "AWAY"),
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

    # a question from the refused card to his answer, and a list that ends a message instead of a card
    me = "selftest"
    def check(ok, what):
        nonlocal bad
        bad += not ok; print("ok  " if ok else "FAIL", what)
    def call(s, event, **more):
        r = subprocess.run([sys.executable, hook], input=json.dumps({"hook_event_name": event, "session_id": me, **more}), capture_output=True, text=True, env={**os.environ, "SF_PRESENCE_TEST": s})
        return (json.loads(r.stdout) if r.stdout.strip() else {}) if not r.stderr else {"error": r.stderr}
    q = {"tool_name": "AskUserQuestion", "tool_input": {"questions": [{"question": "Wide or narrow?", "options": [{"label": "Wide"}, {"label": "Narrow"}]}]}}
    try:
        settle(me)
        call("AWAY", "PreToolUse", **q)
        check([i["text"] for i in kept(me)["items"]] == ["Wide or narrow? (Wide | Narrow)"], "a refused card is kept")
        check("presence.py wait" in call("AWAY", "Stop").get("reason", ""), "the session may not end its turn while he is away without a waiter")
        check(call("AWAY", "UserPromptSubmit", prompt="x") == {}, "what he writes from his phone brings no card")
        write(me, {**kept(me), "waiter": os.getpid()})
        check(call("AWAY", "Stop") == {} and not call("AWAY", "Stop", stop_hook_active=True), "with a waiter it may")
        check("Wide or narrow?" in call("HERE", "UserPromptSubmit", prompt="continue")["hookSpecificOutput"]["additionalContext"], "his first word at the Mac hands the question back")
        check("Wide or narrow?" in call("HERE", "Stop").get("reason", ""), "and the turn does not end without the card")
        call("HERE", "PostToolUse", **q)
        check(kept(me)["items"] == [], "his answer settles it")
        # more than one card holds, asked again in other words
        Q = lambda t, *o: {"question": t, "options": [{"label": x} for x in o]}
        six = [Q("Should the Lancer cost 180 ore?", "Yes", "No"), Q("Which roof for the Foundry, flat or gabled?", "Flat", "Gabled"), Q("Delete the old wind sounds?", "Delete", "Keep"),
               Q("May rain put out burning grass?", "Rain stops it", "No"), Q("How many Diggers at the start?", "Four", "Six"), Q("Shall the menu music be quieter?", "Quieter", "As now")]
        for i in range(0, 6, 3): call("AWAY", "PreToolUse", tool_name="AskUserQuestion", tool_input={"questions": six[i:i + 3]})
        call("HERE", "Stop")
        call("HERE", "PostToolUse", tool_name="AskUserQuestion", tool_input={"questions": [Q("Something else: which map next?", "Moor", "Coast")]})
        check(len(kept(me)["items"]) == 6, "a card about something else settles none of six")
        again = [Q("I set the Lancer to 180 ore: keep it?", "Keep 180", "Back to 200"), Q("The Foundry has a flat roof now. Keep it, or gabled?", "Flat", "Gabled"),
                 Q("The old wind sounds are still there. Delete them?", "Delete", "Keep"), Q("Burning grass goes out in rain now: keep it?", "Keep", "No")]
        call("HERE", "PostToolUse", tool_name="AskUserQuestion", tool_input={"questions": again})
        left = [i["text"][:12] for i in kept(me)["items"]]
        check(left == ["How many Dig", "Shall the me"], f"a card with four of six leaves two kept: {left}")
        check("How many Diggers" in call("HERE", "Stop", stop_hook_active=True).get("reason", ""), "and the turn does not end without them")
        check(call("HERE", "Stop", stop_hook_active=True) == {} and kept(me)["items"] == [], "unless the session finds, reminded again, that they do not matter")
        settle(me)
        call("HERE", "PostToolUse", **q)
        listed = "Done.\n\n**Decided without you** (tell me)\n- **Passes:** narrow ones no longer count."
        check(call("HERE", "Stop", last_assistant_message=listed) == {}, "a list after his answer is only a report")
        write(me, {"items": [], "answered": time.time() - 40 * 60})
        check(call("AWAY", "Stop", last_assistant_message=listed) != {} and "Passes" in str(kept(me)["items"]), "a list made while he is away is kept, though he answered a card 40 min before")
        check("Passes" in call("HERE", "UserPromptSubmit", prompt="x")["hookSpecificOutput"]["additionalContext"], "and handed back when he returns")
        write(me, {"items": [], "answered": time.time() - 40 * 60})
        check("Passes" in call("HERE", "Stop", last_assistant_message=listed).get("reason", ""), "nor does that old card excuse it while he is here")
        for text in ("Decided while you were away:\n- **Passes:** narrow", "Decided without you - Passes are narrow", "**Decisions without you:** Passes", "| Decided without you | Why |\n|---|---|\n| Passes | narrow |",
                     "## Decided without you\n\n| Choice | Why |\n|---|---|\n| Passes | narrow |"):
            settle(me)
            check("Passes" in call("HERE", "Stop", last_assistant_message=text).get("reason", ""), f"a list too: {text.splitlines()[0]}")
        settle(me)
        check("Passes" in call("HERE", "Stop", last_assistant_message=listed).get("reason", ""), "a list without a card is sent back")
        check(call("HERE", "Stop", stop_hook_active=True, last_assistant_message=listed) == {} and kept(me)["items"] == [], "once: nothing in it mattered")
        for text in ("**Decided without you:** none", 'It goes under "Decided without you": each choice.', "Nothing was decided without you today."):
            check(call("HERE", "Stop", last_assistant_message=text) == {}, f"no list: {text}")
        keep(me, "old"); old = time.time() - ORPHAN - 60; os.utime(kept_file(me), (old, old))
        check(me in orphans(), "a closed session's question is found by the next one after half a day")
    finally:
        if os.path.exists(kept_file(me)): os.remove(kept_file(me))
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
    elif a == ["wait"]: print(wait_for(os.environ.get("SF_SESSION")), flush=True); sys.exit(0)
    elif a == ["kept"]:
        for f in sorted(os.listdir(KEPT)) if os.path.isdir(KEPT) else []:
            for i in kept(f[:-5])["items"]: print(f"{f[:8]}  {time.strftime('%F %H:%M', time.localtime(i['at']))}  {i['text']}")
        sys.exit(0)
    elif a[:1] == ["settled"] and len(a) < 3:
        settle(a[1] if len(a) == 2 else os.environ.get("SF_SESSION")); sys.exit(0)
    elif a == ["due"]:
        if state()[0] == "HERE":
            for s in orphans()[:2]: print(reminder(s, f"session {s[:8]}, no longer running,"))
        sys.exit(0)
    elif a: sys.exit(__doc__)
    s, why = state()
    print(f"{s}: {why}")
    sys.exit(s == "AWAY")
