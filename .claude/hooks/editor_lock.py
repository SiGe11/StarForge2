#!/usr/bin/env python3
"""Editor lock: the one shared StarForge Editor is driven through Tools/queue.py's jobs, or by the one session that
holds the Editor window. Files (project Temp/, never committed): QUIET (any text; optional 'until <epoch>') = quiet
window, nothing compiles/plays/builds/commits but the owner; EDITOR_OWNER = '<session_id> <expiry epoch> [label]'
(set by `queue.py window` when its turn comes, or `Tools/lock.sh own`). Expired files are ignored.
A Bash command drives the Editor when it runs editor.sh compile|play|menu|eval|call|wait|refresh|stop, `unity command
editor.playmode`, or a `unity command script ...` whose code enters play mode. Such a command is refused:
- under QUIET to all but the owner (offline_compile and session_commit commit too);
- during another session's live window;
- while a job runs (.git/sf_queue/RUNNER 'pid epoch' fresh with the pid alive, and running.json there; in .git because
  Unity deletes Temp/ on quit) to everyone, the window's holder too, and so is any `unity command script ...` (it
  holds the Editor's main thread and can change what the job measures);
- otherwise unless this session holds the window, except a plain `stop` (a play left on by hand must not hold the
  queue for ever). `submit` starts the runner, so this holds with no orchestrator and no runner up.
Unity MCP tools (mcp__unity*) and Edit/Write/MultiEdit of Assets/**/*.cs follow the same rules (.claude/settings.json sends
them here since 2026-12-04): refused while a job runs (but console/capture/diagnostics), the MCP play/test/build tools also without
the window.
What is read as a command: heredoc bodies, `#` comments and everything quoted are blanked first (a commit message
line starting `editor.sh play` was refused; an apostrophe in a comment paired with a later quote and hid the lines
between), except command substitutions inside double quotes, which the shell runs and are read too, the body of
`sh|bash|zsh -c '...'` and of `eval ...`, read as commands, and a quoted single word, read as that word
(`'Tools/editor.sh' play`, `"$CLAUDE_PROJECT_DIR/Tools/editor.sh" compile`); `editor.sh $c` counts as an Editor
command, and `/bin/bash -x Tools/editor.sh play` as one; backslash-newline joins lines; the rest is split at ; & | newline ( ) { } and backticks,
and a segment may start with VAR=value and wrappers (caffeinate, nohup, time, timeout, env, nice, exec, command,
sudo, xargs, if, elif, while, until, then, do, else, !) followed only by flags, numbers or VAR=value. Not looked
into: what a script or `python -c` runs. This guards against mistakes, not against a session set on getting round it.
Git: settings.json's deny/ask rules match a command from its first word, so `git -C . reset --hard` or `git push
origin main --force` got past them (audit 2026-12-23). Refused here, on this repository only: a guarded subcommand
behind a global option or a path to git (run plain, the settings rule answers), a forced push in any spelling.
Fails open: any error = allow (exit 0). Block = exit 2 + message on stderr."""
import json, os, re, shlex, sys, time

ROOT = os.environ.get("CLAUDE_PROJECT_DIR") or os.getcwd()
TEMP = os.path.join(ROOT, "Temp")
WRAP = (r"(?:(?:(?:\S+/)?(?:caffeinate|nohup|time|timeout|env|nice|exec|command|sudo|xargs|if|elif|while|until|then|do|else)\b|!)"
        r"(?:\s+(?:-\S*|\d\S*|\w+=\S*))*\s+)*")   # only flags, numbers, VAR=value between: `time python3 x.py editor.sh` is no Editor call
EDITOR = re.compile(r"^" + WRAP + r"(?:(?:\S+/)?(?:ba|z)?sh\s+(?:-\S+\s+)*)?(?:\S+/)?(?:Tools/)?editor\.sh\s+"
                    r"(?:(compile|play|menu|eval|call|wait|refresh|stop)\b|\$)"     # `editor.sh $c` may be any of them
                    r"|^" + WRAP + r"unity\s+command\s+editor\.playmode\b")
SCRIPT = re.compile(r"^" + WRAP + r"unity\s+command\s+script\b")
PLAYS = re.compile(r"EnterPlaymode|isPlaying\s*=\s*true|ExecuteMenuItem\s*\(\s*\\?[\"']Edit/Play|playmode\s+start")
STOP = re.compile(r"editor\.sh\s+stop\b|editor\.playmode\s+stop\b")
QUEUE = os.path.join(ROOT, ".git", "sf_queue")
HEREDOC = re.compile(r"<<-?[ \t]*\\?(['\"]?)(\w+)\1[^\n]*\n.*?\n[ \t]*\2[ \t]*(?=\n|$)", re.S)
QUIET_ONLY = re.compile(r"^python3?\s+(?:\S+/)?Tools/(offline_compile|session_commit)\.py\b(?!.*\bstatus\b)")
SHELL_C = re.compile(r"(?:^|[\s/])(?:ba|z|da|k)?sh\s+(?:-\S+\s+)*?-[A-Za-z]*c[A-Za-z]*\s+(\S+)")
EVAL = re.compile(r"^" + WRAP + r"eval\s+(.+)$", re.S)
TOKEN = re.compile(r"'Q(\d+)'")
SIMPLE = re.compile(r"[^\s;&|()<>{}`'\"\\]+")   # a quoted word with nothing the shell splits at: "$DIR/Tools/editor.sh"
MCP_IDLE = {"console", "capture", "diagnostics", "job_status"}     # harmless while a job runs
MCP_PLAY = {"editor_playmode", "test", "build"}                    # drive the Editor like editor.sh play


GIT = re.compile(r"^" + WRAP + r"((?:\S+/)?git\s.*)$", re.S)
GIT_GUARDED = {"reset", "clean", "checkout", "switch", "restore", "stash", "rebase", "merge", "push"}
GIT_VALUE = {"-C", "-c", "--git-dir", "--work-tree", "--namespace", "--exec-path", "--config-env"}


def git_refused(seg):
    """Why this git command may not run, or None."""
    m = GIT.match(seg)
    if not m:
        return None
    w = shlex.split(m.group(1))
    i, where = 1, None
    while i < len(w) and w[i].startswith("-"):
        if w[i] == "-C" and i + 1 < len(w):
            where = os.path.join(where or os.getcwd(), os.path.expanduser(w[i + 1]))
        i += 2 if w[i] in GIT_VALUE else 1
    if i >= len(w):
        return None
    root = os.path.realpath(ROOT)
    if where and "$" not in where and os.path.commonpath([os.path.realpath(where), root]) != root:
        return None     # another repository (a temp one): not ours to guard
    sub, args = w[i], w[i + 1:]
    if sub == "push" and any(a == "--force" or re.match(r"-[a-zA-Z]*f", a) or (a.startswith("+") and len(a) > 1) for a in args):
        return "a forced push rewrites the public branch; it is the user's to run"
    sweeping = (sub == "commit" and any(a in ("--all", "--amend") or re.match(r"-[b-zA-Z]*a", a) for a in args)) or \
               (sub == "add" and any(a in ("-A", "--all", "-u", "--update", ".") for a in args))
    if (sub in GIT_GUARDED or sweeping) and (i > 1 or w[0] != "git"):
        return f"write it as plain `git {sub} ...`, so the project's deny/ask rules for it apply"
    return None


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


def queue_busy():
    """The runner beats and is mid-job."""
    try:
        pid, t = open(os.path.join(QUEUE, "RUNNER")).read().split()[:2]
        if time.time() - float(t) > 10:
            return False
        os.kill(int(pid), 0)
    except (OSError, ValueError):
        return False
    return os.path.exists(os.path.join(QUEUE, "running.json"))


def blank(cmd):
    """(text, substitutions, quoted): comments dropped and each quoted string replaced by a 'Q<n>' token (a quoted
    string is an argument, never a command; a comment's apostrophe must not open a quote) or, when it is a single
    plain word, by that word; the $(...) and `...` inside double quotes, which the shell does run, handed back to be
    read as commands too; `quoted` holds each token's text, for `sh -c` and `eval`."""
    out, subs, quoted, i, n = [], [], [], 0, len(cmd)

    def token(s):
        if SIMPLE.fullmatch(s):
            out.append(s)
        else:
            out.append(f"'Q{len(quoted)}'")
            quoted.append(s)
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
            token(re.sub(r"\\(.)", lambda m: {"n": "\n", "t": "\t"}.get(m.group(1), m.group(1)), cmd[i + 2:j]))
            i = j + 1
        elif c == "'":
            j = cmd.find("'", i + 1)
            j = n if j < 0 else j
            token(cmd[i + 1:j])
            i = j + 1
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
            token(re.sub(r'\\([\\"$`])', r"\1", cmd[i + 1:min(j, n)]))
            i = j + 1
        else:
            out.append(c)
            i += 1
    return "".join(out), subs, quoted


def segments(cmd, depth=0):
    """(segment, segment with its quoted text put back) for every simple command the line runs."""
    text, subs, quoted = blank(HEREDOC.sub(" ", cmd).replace("\\\n", " "))

    def expand(s):
        return TOKEN.sub(lambda m: quoted[int(m.group(1))] if int(m.group(1)) < len(quoted) else "", s)
    for seg in re.split(r"[;&|\n(){}`]", text):
        seg = seg.strip()
        seg = re.sub(r"^(?:\w+=\S*\s+)+", "", seg)  # leading VAR=value
        if not seg:
            continue
        yield seg, expand(seg)
        if depth < 4:
            for rx in (SHELL_C, EVAL):      # `bash -c 'editor.sh play'`, `eval "editor.sh play"`
                m = rx.search(seg) if rx is SHELL_C else rx.match(seg)
                if m:
                    yield from segments(expand(m.group(1)), depth + 1)
    if depth < 4:
        for sub in subs:
            yield from segments(sub, depth + 1)


HOW = ("Submit a job: python3 Tools/queue.py submit --label <what> --minutes <est> [--stage Assets/X.cs=<your copy>] "
       "-- <editor.sh steps>, then queue.py await <id> with run_in_background (submit starts the runner; queue.py "
       "status shows the queue). For what steps cannot say: queue.py window --minutes N, await it, drive editor.sh "
       "directly, then queue.py release.")


def main():
    ev = json.load(sys.stdin)
    tool = ev.get("tool_name") or "Bash"
    ti = ev.get("tool_input") or {}
    sid = ev.get("session_id") or ""
    quiet, quiet_live = read_lock("QUIET")
    owner, owner_live = read_lock("EDITOR_OWNER")
    quiet_on = quiet is not None and quiet_live
    owner_id = owner[0] if owner and owner_live else None
    mine = owner_id is not None and owner_id == sid
    busy = queue_busy()

    if tool.startswith("mcp__unity"):
        name = tool.rsplit("__", 1)[-1]
        if busy and name not in MCP_IDLE:
            print(f"StarForge Editor queue is running a job (`python3 Tools/queue.py status`): {tool} refused until "
                  f"it ends. {HOW}", file=sys.stderr)
            return 2
        if name in MCP_PLAY and not mine:
            print(f"StarForge: {tool} drives the Editor, refused without the Editor window. {HOW}", file=sys.stderr)
            return 2
        return 0
    if tool in ("Edit", "Write", "MultiEdit", "NotebookEdit"):
        p = ti.get("file_path") or ti.get("notebook_path") or ""
        rel = os.path.relpath(os.path.realpath(p if os.path.isabs(p) else os.path.join(ROOT, p)), os.path.realpath(ROOT))
        if busy and rel.startswith("Assets" + os.sep) and rel.endswith(".cs"):
            print(f"StarForge Editor queue is running a job: writing {rel} now would recompile under it. Stage it "
                  f"instead (write your copy outside Assets/, then queue.py submit --stage {rel}=<copy> -- <steps>), or "
                  f"write it once `python3 Tools/queue.py status` shows no job running.", file=sys.stderr)
            return 2
        return 0
    if tool != "Bash":
        return 0
    for seg, full in segments(ti.get("command") or ""):
        try:
            why = git_refused(seg)
        except ValueError:      # an unbalanced quote: nothing to read
            why = None
        if why:
            print(f"StarForge git guard: '{seg[:60]}' refused: {why}.", file=sys.stderr)
            return 2
        script = SCRIPT.search(seg)
        ed = EDITOR.search(seg) or (script and PLAYS.search(full))
        qo = QUIET_ONLY.search(seg)
        if not (ed or qo or script):
            continue
        if quiet_on and not mine and (ed or qo):
            print(f"StarForge QUIET window (Temp/QUIET): '{seg[:60]}' refused; only the owner "
                  f"({owner_id or 'none set'}) may compile/play/build/commit. Ask that session or the user.",
                  file=sys.stderr)
            return 2
        if ed and owner_id and not mine:
            print(f"StarForge Editor window is session {owner_id}'s (Temp/EDITOR_OWNER): '{seg[:60]}' refused. "
                  f"{HOW}", file=sys.stderr)
            return 2
        if (ed or script) and busy:
            print(f"StarForge Editor queue is running a job (`python3 Tools/queue.py status`): '{seg[:60]}' refused "
                  f"until it ends{' (a script eval holds the Editor under it)' if script and not ed else ''}. {HOW}",
                  file=sys.stderr)
            return 2
        if ed and not mine and not STOP.search(seg):
            print(f"StarForge: the Editor is driven through the job queue: '{seg[:60]}' refused. {HOW}", file=sys.stderr)
            return 2
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except Exception:
        sys.exit(0)
