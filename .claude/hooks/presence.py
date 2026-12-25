#!/usr/bin/env python3
"""PreToolUse, AskUserQuestion: no card while the author is away, unless he asked this session for its questions (his words
2026-12-25; who decides: Tools/presence.py). Anything that goes wrong here lets the card through."""
import json, os, sys

SAY = """The author is away ({why}), so no card comes to him unasked (his rule 2026-12-25).
- He has just asked you, from his phone, whether you have questions: `python3 Tools/presence.py ask`, then send the card again.
- He has just told you that he is at the Mac: `python3 Tools/presence.py here`, then send it again.
- Else, with a safe default: take it, go on, and list it under "Decided without you" in the closing message (what, why, how to undo).
- Without one (a design call that cannot be undone, a licence doubt, a push, a delete): write `held: <question>` on your line in Art/Source/staged/SESSION_TABLE.md, run `python3 Tools/presence.py wait` with run_in_background, and go on with what does not depend on it. When it ends he is back: send the held questions as one card call and clear the `held:`.
Your next reply ends with the open questions as plain text, under "Open questions": each with its options, the one you took or recommend first. He may answer from his phone or not; what he writes there is his answer."""


def main():
    d = json.load(sys.stdin)
    if d.get("tool_name") != "AskUserQuestion": return
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Tools"))
    sys.dont_write_bytecode = True
    import presence
    if presence.asked(d.get("session_id")): return
    forced = os.environ.get("SF_PRESENCE_TEST")             # presence.py --selftest
    state, why = (forced, "a test") if forced else presence.state()
    if state == "AWAY":
        print(json.dumps({"hookSpecificOutput": {"hookEventName": "PreToolUse", "permissionDecision": "deny", "permissionDecisionReason": SAY.format(why=why)}}))


if __name__ == "__main__":
    try: main()
    except Exception: pass
