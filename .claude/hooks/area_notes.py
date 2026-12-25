#!/usr/bin/env python3
"""Inject StarForge area notes (folder CLAUDE.md files) when a tool touches that area.

Claude Code's own on-demand loading of nested CLAUDE.md files did not reach the desktop
session, so this makes it deterministic: on Read/Edit/Write/Grep calls on a file in an
area, Bash commands that read, run or edit something there (`unity command` included), and Unity MCP calls, the
area's notes are added to the context, once per session and once per subagent (again
after a compaction or /clear; not after a resume, whose transcript still holds them).
Running or naming a workflow script (INFRA: queue.py, backlog.py, ...) brings no Tools notes.
Each additionalContext is capped at 10,000 chars, and Pre and Post both run, so a tool call
carries two. A short area file (WHOLE_MAIN, WHOLE_SUB) goes out whole; a long one as an index:
every section and paragraph with its line number and lead, and the paragraphs that name the
touched file; the session Reads those before it edits. (Until 2026-12-23 main sessions got long
files whole, in 14-16 chunks: World arrived complete in 2 of 10 sessions, View in 2 of 12.)
A later edit of another file there, a staged copy included, gets a one-line pointer to its
paragraphs. Never blocks: any error = no output.

What does not trigger (each cost ~50k tokens of notes a review needed none of,
2026-11-23): a path only listed, counted, moved or committed (ls, wc, stat, find, git
status/add/commit/log, ...), a directory named by such a command, a Grep pattern's
words, and reading AgentInbox.cs/BugTrials.cs (editing them still brings the World and
View notes their trials test). An area counts as read only after a full Read of its
CLAUDE.md, not a mention, a grep or a partial read.
"""
import fcntl, json, os, re, shlex, sys

CAP = 9000
FILE_TOOLS = ("Read", "Edit", "Write", "MultiEdit", "NotebookEdit", "Grep", "Glob")
EDIT_TOOLS = ("Edit", "Write", "MultiEdit", "NotebookEdit")

# extra (regex on repo-relative path) -> area dirs, beyond the folder ancestors;
# the third field limits a rule to editing tools
PATH_EXTRA = [
    (r"Scripts/View/(MechView|MechWreck|FXDirector\.Mech)", ["Assets/StarForge/Scripts/World/Mech"], False),
    (r"Scripts/AI/Mech", ["Assets/StarForge/Scripts/World/Mech"], False),
    (r"Scripts/View/(AdaptiveResolution|QualityController)", ["Assets/StarForge/Scripts/Game"], False),
    (r"Shaders/SF_(Wind|Tree|Grass)", ["Assets/StarForge/Scripts/View", "Assets/StarForge/Scripts/World"], False),
    (r"Editor/(MechTrials|MechKitBuilder)", ["Assets/StarForge/Scripts/World/Mech", "Assets/StarForge/Scripts/AI"], False),
    (r"Editor/(MapChecks|MapBuilder)", ["Assets/StarForge/Scripts/World/MapGen"], False),
    (r"Editor/(AgentInbox|BugTrials)", ["Assets/StarForge/Scripts/World", "Assets/StarForge/Scripts/View"], True),
    (r"Tools/make_audio", ["Assets/StarForge/Scripts/View"], False),
]
# words in a command that runs something (editor.sh, `unity command`, the player, a Tools script) or a
# Unity MCP call -> area dirs; a grep or a heredoc that only mentions them is no trial run
KEYWORDS = [
    (r"AgentPlay", ["Assets/StarForge/Scripts/World", "Assets/StarForge/Scripts/View"]),
    (r"MechTrials|MechDuel|BayEdgeCases|MechShowcase|MechCombatLook|MechTrackRide|MechDesigns|MechSpeech",
     ["Assets/StarForge/Scripts/World/Mech", "Assets/StarForge/Scripts/AI"]),
    (r"MapChecks|GroveBatch|GroveGrid|MapGenerator", ["Assets/StarForge/Scripts/World/MapGen", "Assets/StarForge/Scripts/World"]),
    (r"AIEval|Evaluate AI|sfbench|sfplay|sfgallery|sfburst", ["Assets/StarForge/Scripts/Game"]),
    (r"make_audio|fetch_assets|check_licences|measure_music", ["Tools"]),
]
PATH_IN_TEXT = re.compile(r"(?:Assets/StarForge|Tools)/[\w./\-]+")
# Workflow scripts a skill documents: running or naming one in Bash is no reason for the Tools notes
# (~6.5k tokens; the queue alone brought them into every session, audit 2026-12-20). Edit/Read of
# the file itself still does.
INFRA = re.compile(r"Tools/(queue|backlog|session_commit|preflight|offline_compile|player_eval|fps_batch|league|"
                   r"diff_shots|plan_\w+|sound_judge\w*|doctrine_search|analyse_burst)\.py$|Tools/(editor|lock)\.sh$")
RUNS = re.compile(r"editor\.sh|\bunity\s+command\b|StarForge\.app|Quenchstone\.app|Tools/[\w/]+\.py")
# Longest area file sent whole. Over it the index goes out: whole files cost a reviewer ~55k tokens
# median, re-read on every call (audit 2026-12-20), and reached main sessions in pieces.
WHOLE_MAIN, WHOLE_SUB = 2 * CAP, 6000
STAGED = re.compile(r"(?:^|/)Art/Source/staged/.*/([\w.]+\.(?:cs|shader|hlsl))$")
CODE_DIRS = ("Scripts", "Editor", "Shaders", "UI")
# Commands that only list, count or record files: the paths they name were not read or written.
# (cp, mv, rm and a redirect write into an area, so they still bring its notes: copying a staged
# file into Assets/ is how a change lands.)
META = {"ls", "wc", "stat", "du", "find", "mkdir", "touch", "shasum", "md5", "file", "test", "[",
        "basename", "dirname", "realpath", "readlink", "which", "cd", "pushd", "popd", "true", "xattr"}
GIT_META = {"status", "log", "add", "commit", "check-ignore", "mv", "rm", "ls-files", "rev-parse", "branch",
            "fetch", "push", "pull", "lfs", "update-index", "write-tree", "read-tree", "commit-tree", "update-ref",
            "hash-object", "cat-file", "check-attr"}


def bash_text(cmd):
    """The parts of a Bash command that read, run or edit something (meta-only segments dropped)."""
    keep = []
    for seg in re.split(r"&&|\|\||[;|\n]", cmd):
        try:
            words = shlex.split(seg, comments=True)
        except ValueError:
            words = seg.split()
        while words and re.match(r"^\w+=", words[0]):     # VAR=value prefixes
            words = words[1:]
        if words and words[0] in ("env", "time", "nice", "command"):
            words = words[1:]
        if not words:
            continue
        prog = os.path.basename(words[0])
        if prog in META and not (prog == "find" and any(w in ("-exec", "-execdir", "-delete") for w in words)) \
                and not re.search(r"[^<>]>|>>", seg):
            continue
        if prog == "git":
            sub = next((w for w in words[1:] if not w.startswith("-")), "")
            if sub in GIT_META or (sub == "diff" and any(w in ("--stat", "--name-only", "--name-status", "--shortstat")
                                                         for w in words)):
                continue
        keep.append(seg)
    return "\n".join(keep)


def lead(line):
    """What a paragraph is about: its first bold words, else its first words."""
    m = re.match(r"\s*(?:[-*]\s+)?\*\*(.+?)\*\*", line)
    t = m.group(1) if m else line.strip().lstrip("-* ")
    return t if len(t) <= 90 else t[:90].rsplit(" ", 1)[0] + " ..."


def naming(text, rel):
    """Numbers of the lines that name this file, the ones that name it most first, ten at most."""
    stem = os.path.splitext(os.path.basename(rel))[0]
    if len(stem) < 4 or stem == "CLAUDE":
        return []
    rx = re.compile(rf"(?<![\w.]){re.escape(stem)}(?!\w)")
    hits = [(len(rx.findall(l)), i + 1) for i, l in enumerate(text.split("\n"))]
    return sorted(i for n, i in sorted((h for h in hits if h[0]), key=lambda h: (-h[0], h[1]))[:10])


def pointer(a, text, rel):
    lines = naming(text, rel)
    return f"{a}/CLAUDE.md names {os.path.basename(rel)} most at lines {', '.join(map(str, lines))}." if lines else ""


def index(text):
    """A long area file as a list: line number, size and lead of every section and paragraph."""
    rows = []
    for i, l in enumerate(text.split("\n")):
        if l.startswith("#"):
            rows.append(f"{i + 1}: {l}")
        elif len(l) >= 200:
            rows.append(f"{i + 1} ({len(l) / 1000:.1f}k): {lead(l)}")
    return "\n".join(rows)


def chunks(text):
    """The text in pieces of at most CAP chars, cut at sections, else blank lines, else line ends."""
    parts, cur = [], ""
    for sec in re.split(r"\n(?=## )", text):
        if len(sec) > CAP and cur:  # send what came before first, or a huge section's slices jump it
            parts.append(cur); cur = ""
        while len(sec) > CAP:
            cut = sec.rfind("\n\n", 0, CAP)
            if cut <= 0:  # paragraphs here are one per line: a cut at CAP fell mid-sentence
                cut = sec.rfind("\n", 0, CAP)
            cut = cut if cut > 0 else CAP
            parts.append(sec[:cut]); sec = sec[cut:].lstrip("\n")
        if len(cur) + len(sec) + 2 > CAP and cur:
            parts.append(cur); cur = sec
        else:
            cur = (cur + "\n\n" + sec) if cur else sec
    if cur:
        parts.append(cur)
    return parts


def staged_target(root, rel):
    """The Assets/ file a staged copy stands for, by its name (the area's notes are due while the copy is
    written, not at the submit)."""
    m = STAGED.search(rel)
    if m:
        for d in CODE_DIRS:
            for at, _, files in os.walk(os.path.join(root, "Assets/StarForge", d)):
                if m.group(1) in files:
                    return os.path.relpath(os.path.join(at, m.group(1)), root)
    return rel


def full_read(ti, path):
    """A Read that took the whole file (no window, or a window covering it)."""
    off, lim = ti.get("offset"), ti.get("limit")
    if not off and not lim:
        return True
    try:
        n = sum(1 for _ in open(path, encoding="utf-8", errors="replace"))
    except OSError:
        return False
    return (off or 1) <= 1 and (lim is None or lim >= n)


def due_notices(root):
    """What is due and falls to a session as it starts (the author's words, 2026-12-25): to tell him of the monthly full-screen test,
    to keep this week's build, to ask what a closed session could not. Silent when nothing is, and when a tool fails."""
    import subprocess
    said, asked = [], []
    for tool in ("monthly_run.py", "quiet_cost.py", "presence.py"):
        try: asked.append(subprocess.Popen([sys.executable, os.path.join(root, "Tools", tool), "due"], stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, text=True))
        except OSError: pass
    for p in asked:
        try: out = p.communicate(timeout=4)[0].strip()
        except subprocess.SubprocessError:
            p.kill(); continue
        if p.returncode == 0 and out: said.append("[StarForge] " + out)
    if said: print(json.dumps({"hookSpecificOutput": {"hookEventName": "SessionStart", "additionalContext": "\n".join(said)}}))


def main():
    d = json.load(sys.stdin)
    root = os.environ.get("CLAUDE_PROJECT_DIR") or d.get("cwd") or os.getcwd()
    sid = re.sub(r"\W", "", str(d.get("session_id", "x")))
    # a subagent's calls carry the parent's session_id plus its own agent_id, and it starts
    # with a fresh context: track it apart, or it never gets notes the parent already had
    aid = re.sub(r"\W", "", str(d.get("agent_id") or ""))
    state_path = os.path.join(root, "Temp", f"sf_area_notes_{sid}{'_' + aid if aid else ''}.json")
    ev = d.get("hook_event_name", "")
    if ev in ("SessionStart", "PostCompact"):
        if ev == "SessionStart" and d.get("source") != "compact":
            due_notices(root)
        # A resumed session's transcript still holds the notes it was given; only a new
        # context (startup, /clear, compaction) needs them again.
        if ev == "SessionStart" and d.get("source") == "resume":
            return
        try:
            os.remove(state_path)
        except OSError:
            pass
        return
    tool = d.get("tool_name", "")
    ti = d.get("tool_input") or {}
    rels, texts, keyword_text = [], [], ""
    editing = tool in EDIT_TOOLS
    if tool in FILE_TOOLS:
        for k in ("file_path", "notebook_path", "path"):
            if isinstance(ti.get(k), str):
                rels.append(ti[k])
    elif tool == "Bash":
        cmd = bash_text(str(ti.get("command", "")))
        texts.append(cmd)
        if RUNS.search(cmd):  # a run's keywords (trial names) still pick their areas; INFRA only drops the path
            keyword_text = cmd
    elif tool.startswith("mcp__unity"):
        texts.append(json.dumps(ti))
        keyword_text = texts[-1]
    else:
        return
    for t in texts:
        rels += [m for m in PATH_IN_TEXT.findall(t)
                 if not m.endswith("CLAUDE.md") and not INFRA.search(m)]

    if tool == "Bash" and "--stage" in str(ti.get("command", "")):
        editing = True
    areas, touched = [], []

    def add(a):
        if a not in areas and os.path.isfile(os.path.join(root, a, "CLAUDE.md")):
            areas.append(a)

    for p in rels:
        p = os.path.normpath(os.path.join(root, p) if not os.path.isabs(p) else p)
        rel = os.path.relpath(p, root)
        if rel.startswith(".."):
            continue
        rel = staged_target(root, rel)
        p = os.path.join(root, rel)
        touched.append(rel)
        cur = rel if os.path.isdir(p) else os.path.dirname(rel)
        while cur and cur != ".":
            add(cur)
            cur = os.path.dirname(cur)
        for rx, extra, edit_only in PATH_EXTRA:
            if re.search(rx, rel) and (editing or not edit_only):
                for a in extra:
                    add(a)
    for rx, extra in KEYWORDS:
        if keyword_text and re.search(rx, keyword_text):
            for a in extra:
                add(a)
    # reading an area file in full counts as having it
    read_area = None
    if tool == "Read" and rels and os.path.basename(rels[0]) == "CLAUDE.md":
        p = rels[0] if os.path.isabs(rels[0]) else os.path.join(root, rels[0])
        if full_read(ti, p):
            read_area = os.path.relpath(os.path.dirname(os.path.abspath(p)), root)
    if not areas and not read_area:
        return

    os.makedirs(os.path.dirname(state_path), exist_ok=True)
    # Pre and Post hooks and parallel tool calls run at once: hold a lock over the
    # read-modify-write, or two calls hand out the same chunk.
    with open(state_path + ".lock", "w") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX)
        try:
            state = json.load(open(state_path))
        except Exception:
            state = {}

        def save():  # write-then-rename: a reader never sees a half-written file
            try:
                tmp = f"{state_path}.{os.getpid()}"
                with open(tmp, "w") as f:
                    json.dump(state, f)
                os.replace(tmp, state_path)
            except OSError:
                pass

        marked = False
        if read_area is not None:
            marked = state.get(read_area) != 10**6
            state[read_area] = 10**6

        out = []

        def fits(piece):  # several short pieces share one call's 10,000 chars
            if out and sum(map(len, out)) + len(piece) > CAP:
                return False
            out.append(piece)
            return True

        for a in areas:
            if state.get(a) == 10**6:  # Read whole
                continue
            path = os.path.join(root, a, "CLAUDE.md")
            text = open(path, encoding="utf-8").read().rstrip()
            whole = len(text) <= (WHOLE_SUB if aid else WHOLE_MAIN)
            parts = chunks(text if whole else index(text))
            key = f"{'whole' if whole else 'index'}:{a}"  # its own key: a chunk count of the old scheme is no index
            i = state.get(key, 0)
            names = [] if whole else [x for x in (pointer(a, text, r) for r in touched
                                                  if f"{a}|{r}" not in state and (editing or i == 0)) if x]
            if i < len(parts):
                part = f"part {i + 1}/{len(parts)}; injected by .claude/hooks/area_notes.py because this call touches that area."
                if whole:
                    head = f"[StarForge area notes: {a}/CLAUDE.md, {part} Follow them.]\n"
                elif i == 0:
                    head = (f"[StarForge area notes: {a}/CLAUDE.md, INDEX, {part} This is not the notes: before your first "
                            f"edit, trial or verdict here, Read (offset = line, limit = 1; neighbours in one Read) every "
                            f"paragraph whose files or subject your task touches. They hold rules and measured targets the "
                            f"change must keep.{' ' + ' '.join(names) if names else ''}]\n")
                else:
                    head = f"[StarForge area notes: {a}/CLAUDE.md, INDEX, {part}]\n"
                if not fits(head + parts[i]):
                    break
                state[key] = i + 1
            elif names and not fits(f"[StarForge area notes: {' '.join(names)} Read those you have not yet read before editing it.]"):
                break
            if names or (i == 0 and not whole):
                for r in touched:
                    state[f"{a}|{r}"] = 1
        if out:
            save()
            print(json.dumps({"hookSpecificOutput": {"hookEventName": ev, "additionalContext": "\n\n".join(out)}}))
            return
        if marked:
            save()


try:
    main()
except Exception:
    pass
sys.exit(0)
