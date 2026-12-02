#!/usr/bin/env python3
"""Editor lock: refuses Editor-driving Bash commands for everyone but the lock's owner.
Files (project Temp/, never committed): QUIET (any text; optional 'until <epoch>') = quiet window, nothing
compiles/plays/builds/commits but the owner; EDITOR_OWNER = '<session_id> <expiry epoch> [label]'.
Without QUIET only a live EDITOR_OWNER of another session blocks compile/play/menu/eval/call. Expired files are
ignored. Set/clear: Tools/lock.sh. Fails open: any error = allow (exit 0). Block = exit 2 + message on stderr."""
import json, os, re, sys, time

ROOT = os.environ.get("CLAUDE_PROJECT_DIR") or os.getcwd()
TEMP = os.path.join(ROOT, "Temp")
EDITOR = re.compile(r"^(?:\S+/)?(?:Tools/)?editor\.sh\s+(compile|play|menu|eval|call|refresh|stop)\b"
                    r"|^unity\s+command\s+editor\.playmode\b")
QUIET_ONLY = re.compile(r"^python3?\s+(?:\S+/)?Tools/(offline_compile|session_commit)\.py\b(?!.*\bstatus\b)")


def read_lock(name):
    """(fields, live) or (None, False)."""
    try:
        text = open(os.path.join(TEMP, name)).read().split()
    except OSError:
        return None, False
    exp = None
    if name == "EDITOR_OWNER" and len(text) >= 2 and text[1].isdigit():
        exp = int(text[1])
    elif name == "QUIET" and "until" in text:
        i = text.index("until")
        if i + 1 < len(text) and text[i + 1].isdigit():
            exp = int(text[i + 1])
    return text, exp is None or exp > time.time()


def segments(cmd):
    for seg in re.split(r"&&|\|\||[;|\n]", cmd):
        seg = seg.strip()
        seg = re.sub(r"^(?:\w+=\S*\s+)+", "", seg)  # leading VAR=value
        if seg:
            yield seg


def main():
    ev = json.load(sys.stdin)
    cmd = (ev.get("tool_input") or {}).get("command") or ""
    sid = ev.get("session_id") or ""
    quiet, quiet_live = read_lock("QUIET")
    owner, owner_live = read_lock("EDITOR_OWNER")
    quiet_on = quiet is not None and quiet_live
    owner_id = owner[0] if owner and owner_live else None
    mine = owner_id is not None and owner_id == sid
    for seg in segments(cmd):
        ed, qo = EDITOR.search(seg), QUIET_ONLY.search(seg)
        if not (ed or qo):
            continue
        if quiet_on and not mine:
            print(f"StarForge QUIET window (Temp/QUIET): '{seg[:60]}' refused; only the owner "
                  f"({owner_id or 'none set'}) may compile/play/build/commit. Ask the orchestrator.", file=sys.stderr)
            return 2
        if ed and owner_id and not mine:
            print(f"StarForge Editor is owned by session {owner_id} (Temp/EDITOR_OWNER): '{seg[:60]}' "
                  f"refused. Ask the orchestrator for a GO.", file=sys.stderr)
            return 2
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except Exception:
        sys.exit(0)
