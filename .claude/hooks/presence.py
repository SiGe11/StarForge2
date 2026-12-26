#!/usr/bin/env python3
"""No card while the author is away, and none forgotten when he is back (his words 2026-12-25; who decides: Tools/presence.py).
AskUserQuestion, before: refused while he is away, unless he asked this session for its questions; the questions are kept.
AskUserQuestion, after: the kept questions that card asked are settled; the others stay kept (a card holds four).
UserPromptSubmit, Stop: he is back and something is kept, or a "Decided without you" list ends the message instead of a card: ask now.
Stop while he is away: something is kept and no `presence.py wait` runs: start it, or nothing wakes the session when he is back.
Anything that goes wrong here lets the session go on."""
import json, os, re, sys, time

SAY = """The author is away ({why}): the card was not shown, and its questions are kept for his return (his rule 2026-12-25).
- He has just asked you, from his phone, whether you have questions: `python3 Tools/presence.py ask`, then send the card again.
- He has just told you that he is at the Mac: `python3 Tools/presence.py here`, then send it again.
- Else, with a safe default: take it and go on. Without one (a design call that cannot be undone, a licence doubt, a push, a delete): leave it, and go on with what does not depend on it.
- `python3 Tools/presence.py wait` with run_in_background, if yours is not running: it ends when he is back and hands you the kept questions. Ask them then by card, also those you have decided meanwhile.
Your next reply ends with the open questions as plain text, under "Open questions": each with its options, the one you took or recommend first. He may answer from his phone; what he writes there is his answer (then `presence.py settled`)."""
# A heading or lead-in of its own, not the words quoted in a sentence; "none" is no list.
LIST = re.compile(r"^[^\n\"'“`]{0,40}\b(?:decided|decisions|choices)(?: made| taken)? (?:without you|while you were (?:away|out|gone)|in your absence)[*_]*(?: ?\([^)\n]*\))?[*_]*"
                  r"(?::|[ \t]*$|[ \t]+[-–—|])[*_:\s]*(?!\W*(?:none|nothing)\b)(\S.*)", re.I | re.S | re.M)


def out(event, **more): print(json.dumps({"hookSpecificOutput": {"hookEventName": event, **more}}))


def listed(d):
    """The closing message's list of what was decided without him, or None."""
    text = d.get("last_assistant_message")
    if not isinstance(text, str): return None
    m = LIST.search(text)
    return "decided and only listed: " + " ".join(m[1].split())[:1500] if m else None


def main():
    d = json.load(sys.stdin)
    if d.get("agent_id"): return
    event, me = d.get("hook_event_name"), d.get("session_id")
    card = d.get("tool_name") == "AskUserQuestion"
    if event in ("PreToolUse", "PostToolUse") and not card: return
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Tools"))
    sys.dont_write_bytecode = True
    import presence
    if event == "PostToolUse": return presence.answered(me, (d.get("tool_input") or {}).get("questions") or [])
    if event == "PreToolUse" and presence.asked(me): return
    kept = presence.kept(me)
    said = listed(d) if event == "Stop" else None
    if event != "PreToolUse" and not kept["items"] and not said: return
    forced = os.environ.get("SF_PRESENCE_TEST")             # presence.py --selftest
    state, why = (forced, "a test") if forced else presence.state()
    # Asked a moment ago and answered: the list only says so. Never while he is away, nor over an older card: what was decided since is news.
    if said and state == "HERE" and time.time() - kept.get("answered", 0) < 600: said = None
    if event != "PreToolUse" and not kept["items"] and not said: return
    if event == "PreToolUse":
        if state != "AWAY": return
        for q in (d.get("tool_input") or {}).get("questions") or []:
            presence.keep(me, f"{q.get('question')} (" + " | ".join(str(o.get("label")) for o in q.get("options") or []) + ")")
        return out(event, permissionDecision="deny", permissionDecisionReason=SAY.format(why=why))
    if d.get("stop_hook_active"):                           # reminded a moment ago: it has asked, or found that nothing matters
        if state != "HERE": return
        if not presence.more(me): return presence.settle(me, told_only=True)
        said = None                                         # a card was answered and some of what was kept was not on it
    if said: presence.keep(me, said, True)
    if state == "HERE":
        text = presence.reminder(me)
        if event == "Stop": print(json.dumps({"decision": "block", "reason": text}))
        else: out(event, additionalContext=text)
    elif event == "Stop" and not presence.alive(kept.get("waiter")):
        print(json.dumps({"decision": "block", "reason": "The author is away and what you could not ask him is kept, but nothing will wake this session when he is back: "
                          "run `python3 Tools/presence.py wait` with run_in_background, then end your turn (no need to repeat your message)."}))


if __name__ == "__main__":
    try: main()
    except Exception: pass
