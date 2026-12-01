#!/usr/bin/env python3
"""Session ledger: records which files (and, for Edit/Write, which exact edits) each Claude session
makes in the shared working tree, so Tools/session_commit.py can commit one session's work and
nothing of its peers'.

Ledger: .git/sf_ledger/<session_id>.jsonl (inside .git: never committed, survives Unity's Temp/ wipe).
- Edit/MultiEdit: path + old/new strings (replayable onto HEAD's text for a file peers also changed).
- Write/NotebookEdit: path + sha256 of what was written (checked at commit time).
- Bash: paths still changed after the call whose git status, size or mtime changed during it
  (generators, cp, perl, Unity calls). Such a claim is **weak** when the call ran over 20 s or
  overlapped another session's Bash call (a peer's change in those seconds would be caught too), or
  only the call's own Post or PostToolUseFailure records it: a snapshot whose call never reported
  (denied, interrupted) is dropped after 15 min, claiming nothing. A background call reports at
  launch, so what the job writes later is unclaimed (`session_commit.py status` lists it).
  Subagents' Bash calls record nothing (they only read).
- SessionStart: SF_SESSION=<id> into $CLAUDE_ENV_FILE; every Bash call maps the Claude process (pid +
  start time) to the session id (.git/sf_ledger/pid/), the fallback for Bash commands.

Never blocks, never prints: any error = no output, exit 0. Cost per Bash call ~0.1 s: two
`git status` runs with the LFS filter off (stat only; 30 ms here against ~200 with it), one `ps`."""
import hashlib, json, os, subprocess, sys, time

ROOT = os.environ.get("CLAUDE_PROJECT_DIR") or os.getcwd()
LEDGER = os.path.join(ROOT, ".git", "sf_ledger")
SLOW = 20.0
CALLS = os.path.join(LEDGER, "calls.jsonl")


def processes():
    out = subprocess.run(["ps", "-A", "-o", "pid=,ppid=,lstart=,comm="], capture_output=True, text=True, timeout=3).stdout
    procs = {}
    for line in out.splitlines():
        f = line.split(None, 7)  # pid ppid Wed Nov 26 01:27:03 2026 comm
        if len(f) == 8 and f[0].isdigit() and f[1].isdigit():
            procs[int(f[0])] = (int(f[1]), " ".join(f[2:7]), f[7])
    return procs


def claude_process():
    """(pid, start) of the nearest ancestor that is the Claude process, or None."""
    procs, pid = processes(), os.getppid()
    for _ in range(8):
        if pid not in procs:
            return None
        ppid, start, comm = procs[pid]
        if "claude" in comm.lower():
            return pid, start
        pid = ppid
    return None


def rel(path):
    if not path:
        return None
    p = os.path.realpath(path if os.path.isabs(path) else os.path.join(ROOT, path))
    r = os.path.realpath(ROOT)
    return os.path.relpath(p, r) if p.startswith(r + os.sep) else None


def ignored(relpath):
    try:
        return subprocess.run(["git", "-C", ROOT, "check-ignore", "-q", "--", relpath], timeout=3).returncode == 0
    except Exception:
        return False


def status_map():
    """{path: [xy, size, mtime_ns]} for every changed or untracked path, the LFS filter off: only stat
    matters here, and an LFS file that merely reads as changed stays so before and after."""
    cmd = ["git", "-C", ROOT, "-c", "filter.lfs.process=", "-c", "filter.lfs.clean=cat", "-c", "filter.lfs.required=false",
           "--no-optional-locks", "status", "--porcelain=v1", "-z", "-uall"]
    out = subprocess.run(cmd, capture_output=True, timeout=20).stdout.decode("utf-8", "surrogateescape")
    m, parts, i = {}, out.split("\0"), 0
    while i < len(parts):
        e = parts[i]
        i += 1
        if len(e) < 4:
            continue
        xy, paths = e[:2], [e[3:]]
        if xy[0] in "RC" and i < len(parts):
            paths.append(parts[i])  # the rename's source
            i += 1
        for path in paths:
            try:
                st = os.stat(os.path.join(ROOT, path))
                m[path] = [xy, st.st_size, st.st_mtime_ns]
            except FileNotFoundError:
                m[path] = [xy, -1, 0]
    return m


def append(sid, rec):
    os.makedirs(LEDGER, exist_ok=True)
    rec.setdefault("ts", time.time())
    with open(os.path.join(LEDGER, f"{sid}.jsonl"), "a", encoding="utf-8") as f:
        f.write(json.dumps(rec, ensure_ascii=False) + "\n")


def overlapped(sid, start, end):
    """Did another session have a Bash call running in [start, end]?"""
    pre = os.path.join(LEDGER, "pre")
    for f in os.listdir(pre) if os.path.isdir(pre) else []:
        if not f.startswith(sid + "-"):
            try:
                t0 = json.load(open(os.path.join(pre, f)))["t"]
                if end - 600 < t0 < end:  # a Bash call ends within 600 s: an older open snapshot is an orphan
                    return True
            except Exception:
                pass
    if os.path.exists(CALLS):
        for line in open(CALLS):
            try:
                c = json.loads(line)
            except json.JSONDecodeError:
                continue
            if c["sid"] != sid and c["start"] < end and c["end"] > start:
                return True
    return False


def note_call(sid, start, end):
    with open(CALLS, "a") as f:
        f.write(json.dumps({"sid": sid, "start": start, "end": end}) + "\n")
    if os.path.getsize(CALLS) > 200_000:  # keep the last two hours
        keep = []
        for l in open(CALLS):
            try:
                if json.loads(l)["end"] > time.time() - 7200:
                    keep.append(l)
            except (json.JSONDecodeError, KeyError):
                pass
        with open(CALLS, "w") as f:
            f.writelines(keep)


def finish(sid, snap_path, after, weak_reason=None):
    with open(snap_path) as f:
        before = json.load(f)
    os.remove(snap_path)
    now = time.time()
    # Worktree state only (size, mtime): staging or a commit changes git's status letters, not the
    # authorship; a path that went clean was committed or undone.
    changed = sorted(p for p in after if (before["m"].get(p) or [None, None, None])[1:] != after[p][1:])
    secs = now - before["t"]
    reason = weak_reason or ("long call" if secs > SLOW else ("overlapped another session's call" if overlapped(sid, before["t"], now) else None))
    if changed:
        rec = {"tool": "Bash", "paths": changed, "secs": round(secs, 1), "cmd": before.get("cmd", "")[:160]}
        if reason:
            rec["weak"] = reason
        append(sid, rec)
    note_call(sid, before["t"], now)


def main():
    ev = json.load(sys.stdin)
    sid = ev.get("session_id")
    if not sid or not os.path.isdir(os.path.join(ROOT, ".git")):
        return
    name, tool = ev.get("hook_event_name", ""), ev.get("tool_name", "")
    ti = ev.get("tool_input") or {}
    os.makedirs(os.path.join(LEDGER, "pre"), exist_ok=True)

    if name == "SessionStart" or (name == "PreToolUse" and tool == "Bash"):
        cp = claude_process()
        if cp:
            os.makedirs(os.path.join(LEDGER, "pid"), exist_ok=True)
            pf, body = os.path.join(LEDGER, "pid", str(cp[0])), f"{sid}\n{cp[1]}\n"
            if not os.path.exists(pf) or open(pf).read() != body:
                with open(pf, "w") as f:
                    f.write(body)
    if name == "SessionStart":
        env_file = os.environ.get("CLAUDE_ENV_FILE")
        if env_file:
            with open(env_file, "a") as f:
                f.write(f"export SF_SESSION={sid}\n")
        return

    if tool == "Bash":
        if ev.get("agent_id"):
            return  # subagents only read; their Bash calls would claim the peers' changes of those seconds
        pre = os.path.join(LEDGER, "pre")
        snap = os.path.join(pre, f"{sid}-{ev.get('tool_use_id', 'x')}.json")
        if name == "PreToolUse":
            for f in os.listdir(pre):
                p = os.path.join(pre, f)
                try:
                    # A call that never reported (denied, interrupted) claims nothing: dropped after 15 min
                    # (a foreground call ends within 10; a parallel sibling of this session is legitimately open).
                    if (f.startswith(sid + "-") and p != snap and time.time() - os.path.getmtime(p) > 900) \
                            or time.time() - os.path.getmtime(p) > 6 * 3600:
                        os.remove(p)
                except OSError:
                    pass
            with open(snap, "w") as f:
                json.dump({"t": time.time(), "cmd": ti.get("command") or "", "m": status_map()}, f)
        elif name in ("PostToolUse", "PostToolUseFailure") and os.path.exists(snap):
            finish(sid, snap, status_map())
        return

    if name != "PostToolUse":
        return
    r = rel(ti.get("file_path") or ti.get("notebook_path"))
    if not r or ignored(r):
        return
    if tool == "Edit":
        append(sid, {"tool": "Edit", "path": r, "edits": [[ti.get("old_string", ""), ti.get("new_string", ""), bool(ti.get("replace_all"))]]})
    elif tool == "MultiEdit":
        append(sid, {"tool": "Edit", "path": r, "edits": [[e.get("old_string", ""), e.get("new_string", ""), bool(e.get("replace_all"))] for e in ti.get("edits", [])]})
    elif tool == "Write":
        append(sid, {"tool": "Write", "path": r, "sha": hashlib.sha256((ti.get("content") or "").encode("utf-8", "surrogateescape")).hexdigest()})
    elif tool == "NotebookEdit":
        append(sid, {"tool": "Write", "path": r, "sha": None})


if __name__ == "__main__":
    try:
        main()
    except Exception:
        pass
    sys.exit(0)
