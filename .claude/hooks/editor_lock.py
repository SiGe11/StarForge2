#!/usr/bin/env python3
"""Editor lock: refuses Editor-driving Bash commands for everyone but the lock's owner.
Files (project Temp/, never committed): QUIET (any text; optional 'until <epoch>') = quiet window, nothing
compiles/plays/builds/commits but the owner; EDITOR_OWNER = '<session_id> <expiry epoch> [label]'.
Without QUIET only a live EDITOR_OWNER of another session blocks compile/play/menu/eval/call. Expired files are
ignored. Set/clear: Tools/lock.sh. Fails open: any error = allow (exit 0). Block = exit 2 + message on stderr.
Queue mode: while Tools/queue.py's runner beats (.git/sf_queue/RUNNER 'pid epoch', fresh and the pid alive; in .git
because Unity deletes Temp/ on quit), the Editor commands are refused to every session but a live EDITOR_OWNER's, and
to that one too while a job runs (.git/sf_queue/running.json): jobs go through `queue.py submit`. A direct `stop`
stays allowed while no job runs (a play left on by hand would otherwise hold the runner for ever).
What is read as a command: heredoc bodies, `#` comments and everything quoted are blanked first (a commit message
line starting `editor.sh play` was refused; an apostrophe in a comment paired with a later quote and hid the lines
between), except command substitutions inside double quotes, which the shell runs and are read too; backslash-newline
joins lines; the rest is split at ; & | newline ( ) { } and backticks, and a segment may start with VAR=value and
wrappers (caffeinate, nohup, time, timeout, env, nice, exec, command, sudo, xargs, if, elif, while, until, then, do,
else, !) followed only by flags, numbers or VAR=value. Not looked into: `bash -c '...'`, `eval`."""
import json, os, re, sys, time

ROOT = os.environ.get("CLAUDE_PROJECT_DIR") or os.getcwd()
TEMP = os.path.join(ROOT, "Temp")
WRAP = (r"(?:(?:(?:caffeinate|nohup|time|timeout|env|nice|exec|command|sudo|xargs|if|elif|while|until|then|do|else)\b|!)"
        r"(?:\s+(?:-\S*|\d\S*|\w+=\S*))*\s+)*")   # only flags, numbers, VAR=value between: `time python3 x.py editor.sh` is no Editor call
EDITOR = re.compile(r"^" + WRAP + r"(?:(?:ba|z)?sh\s+)?(?:\S+/)?(?:Tools/)?editor\.sh\s+(compile|play|menu|eval|call|wait|refresh|stop)\b"
                    r"|^" + WRAP + r"unity\s+command\s+editor\.playmode\b")
STOP = re.compile(r"editor\.sh\s+stop\b|editor\.playmode\s+stop\b")
QUEUE = os.path.join(ROOT, ".git", "sf_queue")
HEREDOC = re.compile(r"<<-?[ \t]*\\?(['\"]?)(\w+)\1[^\n]*\n.*?\n[ \t]*\2[ \t]*(?=\n|$)", re.S)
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


def queue_live():
    """(runner beating, runner mid-job)."""
    try:
        pid, t = open(os.path.join(QUEUE, "RUNNER")).read().split()[:2]
        if time.time() - float(t) > 10:
            return False, False
        os.kill(int(pid), 0)
    except (OSError, ValueError):
        return False, False
    return True, os.path.exists(os.path.join(QUEUE, "running.json"))


def blank(cmd):
    """(text, substitutions): comments dropped and quoted text emptied, as the shell reads them (a quoted string is an
    argument, never a command; a comment's apostrophe must not open a quote), and the $(...) and `...` inside double
    quotes, which the shell does run, handed back to be read as commands too."""
    out, subs, i, n = [], [], 0, len(cmd)
    while i < n:
        c = cmd[i]
        if c == "\\":
            out.append(cmd[i:i + 2])
            i += 2
        elif c == "#" and (i == 0 or cmd[i - 1] in " \t\n;&|()"):    # `${#x}` is a length, not a comment
            j = cmd.find("\n", i)
            i = n if j < 0 else j
        elif cmd.startswith("$'", i):     # ANSI-C quoting: a backslash escapes the quote
            j = i + 2
            while j < n and cmd[j] != "'":
                j += 2 if cmd[j] == "\\" else 1
            out.append("''")
            i = j + 1
        elif c == "'":
            j = cmd.find("'", i + 1)
            out.append("''")
            i = n if j < 0 else j + 1
        elif c == '"':
            j = i + 1
            while j < n and cmd[j] != '"':
                if cmd[j] == "\\":
                    j += 2
                elif cmd.startswith("$(", j) and not cmd.startswith("$((", j):
                    k, depth = j + 2, 1
                    while k < n and depth:
                        depth += {"(": 1, ")": -1}.get(cmd[k], 0)
                        k += 1
                    subs.append(cmd[j + 2:k - 1])
                    j = k
                elif cmd[j] == "`":
                    k = cmd.find("`", j + 1)
                    k = n if k < 0 else k
                    subs.append(cmd[j + 1:k])
                    j = k + 1
                else:
                    j += 1
            out.append("''")
            i = j + 1
        else:
            out.append(c)
            i += 1
    return "".join(out), subs


def segments(cmd, depth=0):
    text, subs = blank(HEREDOC.sub(" ", cmd).replace("\\\n", " "))
    for seg in re.split(r"[;&|\n(){}`]", text):
        seg = seg.strip()
        seg = re.sub(r"^(?:\w+=\S*\s+)+", "", seg)  # leading VAR=value
        if seg:
            yield seg
    if depth < 4:
        for sub in subs:
            yield from segments(sub, depth + 1)


def main():
    ev = json.load(sys.stdin)
    cmd = (ev.get("tool_input") or {}).get("command") or ""
    sid = ev.get("session_id") or ""
    quiet, quiet_live = read_lock("QUIET")
    owner, owner_live = read_lock("EDITOR_OWNER")
    quiet_on = quiet is not None and quiet_live
    owner_id = owner[0] if owner and owner_live else None
    mine = owner_id is not None and owner_id == sid
    queue_on, queue_busy = queue_live()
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
        if ed and queue_on and (queue_busy or not (mine or STOP.search(seg))):
            print(f"StarForge Editor queue is running{' a job' if queue_busy else ''} (.git/sf_queue): '{seg[:60]}' refused. Submit a job: "
                  f"python3 Tools/queue.py submit --label <what> --minutes <est> -- <editor.sh steps>, then "
                  f"queue.py await <id> with run_in_background (queue.py status shows the queue).", file=sys.stderr)
            return 2
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except Exception:
        sys.exit(0)
