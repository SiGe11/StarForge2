#!/usr/bin/env python3
"""PreToolUse, AskUserQuestion: no card while the author is away (his word 2026-12-25; who decides: Tools/presence.py).
Anything that goes wrong here lets the card through."""
import json, os, sys

SAY = """The author is away ({why}); while he is, no session sends a card (his rule 2026-12-25). Do not ask some other way either.
- A safe default exists: take it, go on, and list it under "Decided without you" in the closing message (what, why, how to undo).
- None does (a design call that cannot be undone, a licence doubt, a push, a delete): write `held: <question>` on your line in Art/Source/staged/SESSION_TABLE.md, run `python3 Tools/presence.py wait` with run_in_background, and go on with what does not depend on it. It ends when he is back: then send the held questions as one card call and clear the `held:`.
If he has just told you that he is at the Mac: `python3 Tools/presence.py here`, then ask again."""


def main():
    if json.load(sys.stdin).get("tool_name") != "AskUserQuestion": return
    forced = os.environ.get("SF_PRESENCE_TEST")             # presence.py --selftest
    if forced: state, why = forced, "a test"
    else:
        sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Tools"))
        sys.dont_write_bytecode = True
        import presence
        state, why = presence.state()
    if state == "AWAY":
        print(json.dumps({"hookSpecificOutput": {"hookEventName": "PreToolUse", "permissionDecision": "deny", "permissionDecisionReason": SAY.format(why=why)}}))


if __name__ == "__main__":
    try: main()
    except Exception: pass
