#!/usr/bin/env python3
"""Commit one Claude session's work, and nothing of its peers', from the shared working tree.

Reads the ledger `.claude/hooks/session_ledger.py` writes (.git/sf_ledger/<session>.jsonl) and
builds the commit in a private index (GIT_INDEX_FILE), so the shared index and the peers' files
are never touched. Plain git underneath: LFS, GitHub and every other tool see an ordinary commit.

  python3 Tools/session_commit.py whoami
  python3 Tools/session_commit.py status                 # what is mine, what it refuses, what no ledger claims
  python3 Tools/session_commit.py commit -m "Subject" -m "Body..." [--dry-run] [--only P ...]
        [--exclude P ...] [--take P ...] [--allow-refused] [--no-compile]
  python3 Tools/session_commit.py forget P ...           # drop paths from my ledger (not mine, or stale)
  python3 Tools/session_commit.py prepush                # fetch, ahead/behind, compile HEAD, print the push
  python3 Tools/session_commit.py selftest               # temp repos: the cases below

Rules, per path that differs from the parent commit (HEAD, read once before anything else):
- `--take P` (any path, in my ledger or not): committed whole as it is now. Read `git diff -- P` first.
- Edits only (Edit/MultiEdit), file present: my edits are replayed onto the parent's text, and the
  replay is kept only if every hunk it makes is also a hunk of the working file (stale, doubled or
  overlapping edits refuse). Replay == working file: whole. Else only the replay goes in; the rest
  (a peer's hunks, or changes no ledger explains) stays in the working tree.
- Edits only, file gone: refused (someone else deleted it).
- Written (Write) or changed by Bash: whole, unless any other session claims the path (strong or
  weak), my only Bash claims are weak (a long call, one that overlapped a peer's call, or one whose
  PostToolUse never came), or the file differs from what I last wrote (Write sha). A `.meta` only my
  Bash calls saw goes with its asset: refused while a peer claims the asset. A file that is exactly my
  last Write (my own weak Bash claims after it do not count) is mine whole over any weak claim; a Write
  marked `deleted` (the Editor queue's runner records a deletion so) is my deletion over any weak claim,
  and refused if the file is back.
- A new or deleted file under Assets/ brings its .meta, and a new or removed folder its folder .meta,
  unless excluded or claimed by another session.
Commit: private index -> tree -> commit object on the parent; `.cs`/`.asmdef` compiled offline
(Tools/offline_compile.py --tree); the branch moves only from the parent (guarded update-ref, so a
peer's commit in between makes it stop); the ledger marker is written at once; the shared index is
brought in line for the committed paths whose shared entry still equals the parent's (non-fatal).
Push is never done here: `prepush` prints the command, the user says when.
"""
import argparse, difflib, hashlib, json, os, subprocess, sys, tempfile, time

ROOT = None
LEDGER = None
ENV = dict(os.environ, GIT_LITERAL_PATHSPECS="1")
NOLFS = ["-c", "filter.lfs.process=", "-c", "filter.lfs.clean=cat", "-c", "filter.lfs.required=false"]


def run(args, env=None, input=None, check=True, text=True):
    r = subprocess.run(["git", "-C", ROOT, *args], capture_output=True, env=env or ENV, input=input, text=text)
    if check and r.returncode != 0:
        err = r.stderr if text else r.stderr.decode("utf-8", "replace")
        raise SystemExit(f"git {' '.join(args)} failed: {err.strip()}")
    return r


def git(*args, **kw):
    return run(list(args), **kw).stdout


def setup(repo):
    global ROOT, LEDGER
    ROOT = repo or subprocess.run(["git", "rev-parse", "--show-toplevel"], capture_output=True, text=True).stdout.strip()
    if not ROOT:
        raise SystemExit("not in a git repository")
    LEDGER = os.path.join(ROOT, ".git", "sf_ledger")


# ---------- who am I

def session_id(explicit=None):
    if explicit:
        return explicit
    if os.environ.get("SF_SESSION"):
        return os.environ["SF_SESSION"]
    out = subprocess.run(["ps", "-A", "-o", "pid=,ppid=,lstart=,comm="], capture_output=True, text=True).stdout
    procs = {}
    for line in out.splitlines():
        f = line.split(None, 7)
        if len(f) == 8 and f[0].isdigit() and f[1].isdigit():
            procs[int(f[0])] = (int(f[1]), " ".join(f[2:7]), f[7])
    pid = os.getpid()
    for _ in range(12):
        if pid not in procs:
            break
        ppid, start, comm = procs[pid]
        if "claude" in comm.lower():  # only the Claude process itself, never a recycled shell's pid
            pf = os.path.join(LEDGER, "pid", str(pid))
            if os.path.exists(pf):
                sid, _, recorded = open(pf).read().partition("\n")
                if recorded.strip() in ("", start):
                    return sid.strip()
            break
        pid = ppid
    raise SystemExit("cannot tell this session's id: no SF_SESSION and no ledger entry for the Claude process above "
                     "this one (the session_ledger hook maps it at the first Bash call); pass --session ID")


# ---------- ledger

def load(sid):
    f = os.path.join(LEDGER, f"{sid}.jsonl")
    out = []
    if os.path.exists(f):
        for line in open(f, encoding="utf-8"):
            try:
                out.append(json.loads(line))
            except json.JSONDecodeError:
                pass
    return out


def live(records):
    """{path: [records after the last commit/forget marker that covered it]}, in order."""
    by = {}
    for r in records:
        if r.get("tool") in ("commit", "forget"):
            for p in r.get("paths", []):
                by.pop(p, None)
            continue
        for p in ([r["path"]] if "path" in r else r.get("paths", [])):
            by.setdefault(p, []).append(r)
    return by


def sessions():
    return [f[:-6] for f in os.listdir(LEDGER) if f.endswith(".jsonl") and f != "calls.jsonl"] if os.path.isdir(LEDGER) else []


# ---------- the parent commit and the working tree

class Tree:
    def __init__(self, rev):
        self.rev = rev
        self._blob, self._diff = {}, {}

    def blob(self, path):
        """(mode, sha) of path in the parent, or (None, None)."""
        if path not in self._blob:
            out = git("ls-tree", self.rev, "--", path).strip()
            if out and "\t" in out:
                meta, _ = out.split("\t", 1)
                mode, kind, sha = meta.split()
                self._blob[path] = (mode, sha) if kind == "blob" else (None, None)
            else:
                self._blob[path] = (None, None)
        return self._blob[path]

    def has_dir(self, path):
        return bool(git("ls-tree", "-d", self.rev, "--", path).strip())

    def text(self, path):
        r = subprocess.run(["git", "-C", ROOT, "show", f"{self.rev}:{path}"], capture_output=True)
        return r.stdout.decode("utf-8", "surrogateescape") if r.returncode == 0 else None

    def differs(self, path):
        if path not in self._diff:
            here = os.path.lexists(os.path.join(ROOT, path))
            there = self.blob(path)[1] is not None
            if here != there:
                self._diff[path] = True
            elif not here:
                self._diff[path] = False
            else:
                r = run(["--no-optional-locks", "diff", "--quiet", self.rev, "--", path], check=False)
                self._diff[path] = r.returncode != 0
        return self._diff[path]


def work_bytes(path):
    p = os.path.join(ROOT, path)
    return open(p, "rb").read() if os.path.isfile(p) else None


def replay(text, edits):
    """Apply [old, new, all] edits in order; None if an old string is not there exactly once."""
    for old, new, every in edits:
        if every:
            if old not in text:
                return None
            text = text.replace(old, new)
        elif text.count(old) != 1:
            return None
        else:
            text = text.replace(old, new, 1)
    return text


def hunks(a, b):
    sm = difflib.SequenceMatcher(None, a, b, autojunk=False)
    return {(i1, i2, tuple(b[j1:j2])) for tag, i1, i2, j1, j2 in sm.get_opcodes() if tag != "equal"}


def hunks_within(base, mine, work):
    """Every hunk base->mine is also a hunk base->work (so committing mine takes nothing that is not
    in the working file, and nothing twice)."""
    b, m, w = base.splitlines(True), mine.splitlines(True), work.splitlines(True)
    return hunks(b, m) <= hunks(b, w)


# ---------- the plan

def claims(sid, tree):
    """{path: [(session, strong)]} for every other session's live entries on paths that still differ."""
    out = {}
    for s in sessions():
        if s == sid:
            continue
        for p, recs in live(load(s)).items():
            if tree.differs(p):
                out.setdefault(p, []).append((s, any(not r.get("weak") for r in recs)))
    return out


def under(p, prefixes):
    return any(p == o or p.startswith(o.rstrip("/") + "/") for o in prefixes)


def decide(p, recs, peers, tree, take):
    """(action, note, content) for one of my paths."""
    wb = work_bytes(p)
    if p in take:
        if os.path.isdir(os.path.join(ROOT, p)):
            return "refuse", "--take names a folder: name its files", None
        return ("whole" if wb is not None else "delete"), "taken whole (--take)", None
    kinds = {r["tool"] for r in recs}
    who = ", ".join(f"{s[:8]}{'' if strong else ' (weak)'}" for s, strong in peers)
    if kinds == {"Edit"}:
        if wb is None:
            return "refuse", "I only edited it and it is gone now: someone else deleted it", None
        base = tree.text(p)
        if base is None:
            return "refuse", "I only edited it, but the parent has no such file: commit by hand or --take", None
        mine = replay(base, [e for r in recs for e in r["edits"]])
        work = wb.decode("utf-8", "surrogateescape")
        if mine is None:
            return "refuse", "my edits do not replay onto the parent (the text they edited changed): forget P and commit by hand, or --take", None
        if mine == work:
            return "whole", "mine: my edits explain the whole change", None
        if not hunks_within(base, mine, work):
            return "refuse", "replaying my edits makes hunks the working file does not have (stale, doubled or overlapping edits): forget P, then commit by hand or --take", None
        return "replay", f"only my edits replayed onto the parent; the rest stays in the working tree ({who or 'no other ledger: unledgered changes'})", mine.encode("utf-8", "surrogateescape")
    how = "+".join(sorted(kinds))
    last = recs[-1]
    # my own weak Bash claims after a Write (a call of mine that overlapped the queue runner's write of it) do not hide
    # the Write: the sha below still proves the file is what I wrote
    lw = next((r for r in reversed(recs) if not (r["tool"] == "Bash" and r.get("weak"))), last)
    wrote_this = lw["tool"] == "Write" and lw.get("sha") and wb is not None and hashlib.sha256(wb).hexdigest() == lw["sha"]
    if wrote_this and not any(strong for _, strong in peers):
        return "whole", "mine: the file is exactly what I last wrote" + (f" (weak claims by {who} ignored)" if peers else ""), None
    if lw["tool"] == "Write" and lw.get("deleted"):         # a deletion recorded as such (the Editor queue's runner)
        if wb is not None:
            return "refuse", "I deleted it and it is back: check `git diff -- P`, then --take", None
        if not any(strong for _, strong in peers):
            return "delete", "mine: I deleted it" + (f" (weak claims by {who} ignored)" if peers else ""), None
    if peers:
        return "refuse", f"{how}, and {who} claim it too: not separable, commit by hand or --take", None
    if not any(r["tool"] != "Bash" or not r.get("weak") for r in recs):
        return "refuse", f"seen changing only during weak Bash calls ({recs[-1].get('weak')}): maybe a peer's; --take if it is yours", None
    if last["tool"] == "Write" and last.get("sha") and wb is not None and hashlib.sha256(wb).hexdigest() != last["sha"]:
        return "refuse", "it changed after my last Write and no ledger says by whom: check `git diff -- P`, then --take", None
    return ("whole" if wb is not None else "delete"), f"mine ({how}: whole file)", None


def plan(sid, tree, only=(), exclude=(), take=()):
    mine, others = live(load(sid)), claims(sid, tree)
    take = set(take)
    rows, seen = [], set()
    for p in sorted(set(mine) | take):
        if (only and not under(p, only)) or under(p, exclude) or not tree.differs(p):
            continue
        peers = others.get(p, [])
        recs = mine.get(p, [])
        if p.endswith(".meta") and recs and {r["tool"] for r in recs} == {"Bash"} and p not in take:
            asset = p[:-5]
            if others.get(asset):
                rows.append((p, "refuse", f".meta of {asset}, which another session claims", None))
                seen.add(p)
                continue
        act, note, content = decide(p, recs, peers, tree, take)
        rows.append((p, act, note, content))
        seen.add(p)
    # .meta pairing: new or deleted files, new or removed folders, under Assets/
    for p, act, _, _ in list(rows):
        if act == "refuse" or not p.startswith("Assets/") or p.endswith(".meta"):
            continue
        new = tree.blob(p)[1] is None
        gone = act == "delete"
        need = [p + ".meta"] if (new or gone) else []
        d = os.path.dirname(p)
        while d and d != "Assets":
            if (new and not tree.has_dir(d)) or (gone and not os.path.isdir(os.path.join(ROOT, d))):
                need.append(d + ".meta")
            d = os.path.dirname(d)
        for m in need:
            if m in seen or under(m, exclude) or not tree.differs(m):
                continue
            seen.add(m)
            if others.get(m):
                rows.append((m, "refuse", f".meta of {p}, but another session claims it", None))
            else:
                rows.append((m, "whole" if os.path.lexists(os.path.join(ROOT, m)) else "delete", f".meta of {p}", None))
    # An asset and its .meta go together or not at all (a meta-less asset gets a new GUID on checkout).
    act = {r[0]: r[1] for r in rows}
    for i, (p, a2, note, content) in enumerate(rows):
        twin = p[:-5] if p.endswith(".meta") else p + ".meta"
        if a2 != "refuse" and act.get(twin) == "refuse":
            rows[i] = (p, "refuse", f"its {'asset' if p.endswith('.meta') else '.meta'} {twin} is refused: they go together", None)
    return rows


def unclaimed(tree):
    """Changed paths no ledger claims (work from before the hook, or a ledger gap)."""
    claimed = set()
    for s in sessions():
        claimed |= set(live(load(s)))
    parts, out, i = git(*NOLFS, "--no-optional-locks", "status", "--porcelain=v1", "-z", "-uall").split("\0"), [], 0
    while i < len(parts):
        e = parts[i]
        i += 1
        if len(e) > 3:
            if e[0] in "RC":
                i += 1
            if e[3:] not in claimed:
                out.append(e[3:])
    return out


def show(rows):
    for p, act, note, _ in rows:
        print(f"  {act:7} {p}\n          {note}")


# ---------- commands

def cmd_status(a):
    sid = session_id(a.session)
    tree = Tree(git("rev-parse", "HEAD").strip())
    print(f"session {sid}")
    rows = plan(sid, tree)
    show(rows) if rows else print("  nothing of mine differs from HEAD")
    free = unclaimed(tree)
    if free:
        print(f"\n{len(free)} changed path(s) no ledger claims (before the hook, or a ledger gap; `--take` only what is yours):")
        for p in free[:25]:
            print("  " + p)
        if len(free) > 25:
            print(f"  ... and {len(free) - 25} more")


def offline_compile(commit):
    r = subprocess.run([sys.executable, os.path.join(ROOT, "Tools", "offline_compile.py"), "--tree", commit],
                       capture_output=True, text=True, cwd=ROOT)
    lines = (r.stdout + r.stderr).strip().splitlines()
    results = [l for l in lines if "error(s)" in l]
    ok = r.returncode == 0 and results and all(" 0 error(s)" in l for l in results)
    return ok, "\n".join(lines[-4:])


def cmd_commit(a):
    sid = session_id(a.session)
    git_dir = os.path.join(ROOT, ".git")
    if os.path.exists(os.path.join(git_dir, "MERGE_HEAD")) or os.path.isdir(os.path.join(git_dir, "rebase-merge")) \
            or os.path.isdir(os.path.join(git_dir, "rebase-apply")):
        raise SystemExit("a merge or rebase is in progress: not committing")
    branch = git("symbolic-ref", "-q", "HEAD", check=False).strip()
    if not branch:
        raise SystemExit("HEAD is detached: not committing")
    parent = git("rev-parse", "HEAD").strip()   # read once, before the plan: everything is built on it
    tree = Tree(parent)
    rows = plan(sid, tree, a.only or (), a.exclude or (), a.take or ())
    show(rows)
    todo = [r for r in rows if r[1] != "refuse"]
    if any(r[1] == "refuse" for r in rows) and not a.allow_refused:
        print("\nrefused paths above: --take (after reading `git diff -- P`), --exclude, forget, or --allow-refused to commit the rest")
        if not a.dry_run:
            raise SystemExit(1)
    if not todo:
        raise SystemExit("nothing to commit")
    idx = os.path.join(LEDGER, f"index-{sid}")
    os.makedirs(LEDGER, exist_ok=True)
    env = dict(ENV, GIT_INDEX_FILE=idx)
    try:
        if os.path.exists(idx):
            os.remove(idx)
        git("read-tree", parent, env=env)
        for p, act, _, content in todo:
            if act == "whole":
                git("add", "--", p, env=env)
            elif act == "delete":
                git("rm", "--cached", "-q", "--ignore-unmatch", "--", p, env=env)
            else:
                sha = subprocess.run(["git", "-C", ROOT, "hash-object", "-w", f"--path={p}", "--stdin"], input=content,
                                     capture_output=True, env=ENV).stdout.decode().strip()
                git("update-index", "--add", "--cacheinfo", f"{tree.blob(p)[0] or '100644'},{sha},{p}", env=env)
        new_tree = git("write-tree", env=env).strip()
    finally:
        if os.path.exists(idx):
            os.remove(idx)
    print("\n" + (git("diff", "--stat", parent, new_tree).rstrip() or "  (no change against the parent)"))
    if new_tree == git("rev-parse", f"{parent}^{{tree}}").strip():
        raise SystemExit("the commit would change nothing: not committing")
    if a.dry_run:
        print("\ndry run: nothing committed")
        return
    msg = "\n\n".join(a.message)
    commit = git("commit-tree", new_tree, "-p", parent, "-F", "-", input=msg).strip()
    paths = [r[0] for r in todo]
    if not a.no_compile and any(p.endswith((".cs", ".asmdef", ".rsp")) for p in paths):
        ok, tail = offline_compile(commit)
        print("\noffline compile of the commit:\n" + tail)
        if not ok:
            raise SystemExit("offline compile failed: branch not moved (the commit object is left unreferenced)")
    r = run(["update-ref", "-m", f"session_commit {sid[:8]}: {a.message[0][:60]}", branch, commit, parent], check=False)
    if r.returncode != 0:
        raise SystemExit(f"{branch} moved since {parent[:8]} (a peer committed): nothing changed, run again\n{r.stderr}")
    with open(os.path.join(LEDGER, f"{sid}.jsonl"), "a", encoding="utf-8") as f:
        f.write(json.dumps({"tool": "commit", "sha": commit, "paths": paths, "ts": time.time()}) + "\n")
    print(f"\ncommitted {commit[:10]} on {branch.split('/')[-1]}: {len(paths)} path(s)")
    # The shared index, for the committed paths only, where nobody had staged something. Non-fatal.
    left, synced = [], []
    for p in paths:
        try:
            cur = git("ls-files", "-s", "--", p).strip()
            cur_sha = cur.split()[1] if cur else None
            if cur_sha != Tree(parent).blob(p)[1]:
                left.append(p)
                continue
            mode, sha = Tree(commit).blob(p)
            if sha:
                git("update-index", "--add", "--cacheinfo", f"{mode},{sha},{p}")
            else:
                git("update-index", "--force-remove", "--", p)
            synced.append(p)
        except SystemExit as e:
            left.append(f"{p} ({str(e)[:80]})")
    if synced:
        # Stat data back, or every status rehashes them. Never with paths: `update-index --refresh -- P`
        # also re-adds P from the working file, staging whatever a peer has in it.
        run(["update-index", "-q", "--refresh"], check=False)
    if left:
        print("shared index left alone for: " + "; ".join(left) + "\n  (`git status` may show them staged in reverse until "
              "someone runs `git update-index --cacheinfo` from HEAD for them; never commit that)")


def cmd_forget(a):
    sid = session_id(a.session)
    os.makedirs(LEDGER, exist_ok=True)
    with open(os.path.join(LEDGER, f"{sid}.jsonl"), "a", encoding="utf-8") as f:
        f.write(json.dumps({"tool": "forget", "paths": a.paths, "ts": time.time()}) + "\n")
    print(f"forgot {len(a.paths)} path(s) for {sid[:8]}")


def cmd_whoami(a):
    print(session_id(a.session))


def cmd_prepush(a):
    git("fetch", "-q", "origin")
    behind = int(git("rev-list", "--count", "HEAD..origin/main").strip())
    ahead = int(git("rev-list", "--count", "origin/main..HEAD").strip())
    head = git("rev-parse", "HEAD").strip()
    print(f"HEAD {head[:10]}: {ahead} ahead of origin/main, {behind} behind")
    if behind:
        raise SystemExit("origin/main has commits HEAD lacks: no merge or rebase in a shared tree, ask the user")
    if not ahead:
        print("nothing to push")
        return
    print(git("log", "--oneline", "origin/main..HEAD").rstrip())
    changed = git("diff", "--name-only", "origin/main", "HEAD").split()
    if any(p.endswith((".cs", ".asmdef", ".rsp")) for p in changed):
        ok, tail = offline_compile(head)
        print("offline compile of HEAD:\n" + tail)
        if not ok:
            raise SystemExit("HEAD does not compile: do not push")
    print(f"\nready; on the user's word:  git push origin {head}:main")


# ---------- self-test

def cmd_selftest(a):
    hook = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".claude", "hooks", "session_ledger.py")
    lfs = subprocess.run(["git", "lfs", "version"], capture_output=True).returncode == 0
    with tempfile.TemporaryDirectory() as t:
        def g(*args, **kw):
            return subprocess.run(["git", "-C", t, *args], capture_output=True, text=True, check=True, **kw).stdout

        def ev(sid, e, env=None):
            subprocess.run([sys.executable, hook], input=json.dumps(dict(e, session_id=sid)), text=True,
                           env=dict(os.environ, CLAUDE_PROJECT_DIR=t, **(env or {})), check=True)

        def edit(sid, rel, old, new):
            p = os.path.join(t, rel)
            text = open(p).read()
            open(p, "w").write(text.replace(old, new, 1))
            ev(sid, {"hook_event_name": "PostToolUse", "tool_name": "Edit", "tool_input": {"file_path": p, "old_string": old, "new_string": new}})

        def bash(sid, uid, fn, age=0, agent=None):
            pre = {"hook_event_name": "PreToolUse", "tool_name": "Bash", "tool_use_id": uid, "tool_input": {"command": uid}}
            if agent:
                pre["agent_id"] = agent
            ev(sid, pre)
            if age:
                snap = os.path.join(t, ".git", "sf_ledger", "pre", f"{sid}-{uid}.json")
                d = json.load(open(snap)); d["t"] -= age; json.dump(d, open(snap, "w"))
            fn()
            ev(sid, dict(pre, hook_event_name="PostToolUse"))

        def write(rel, s):
            os.makedirs(os.path.dirname(os.path.join(t, rel)) or t, exist_ok=True)
            open(os.path.join(t, rel), "w").write(s)

        def commit(sid, **kw):
            ns = dict(session=sid, only=None, exclude=None, take=None, allow_refused=True, dry_run=False, no_compile=True, message=["test"])
            ns.update(kw)
            cmd_commit(argparse.Namespace(**ns))

        def acts(sid, **kw):
            return {p: act for p, act, _, _ in plan(sid, Tree(g("rev-parse", "HEAD").strip()), **kw)}

        def notes(sid):
            return {p: note for p, _, note, _ in plan(sid, Tree(g("rev-parse", "HEAD").strip()))}

        g("init", "-q", "-b", "main"); g("config", "user.email", "t@t"); g("config", "user.name", "t")
        write("shared.md", "".join(f"line {i}\n" for i in range(1, 11)))
        write("peer.md", "peer\n"); write("old.md", "old\na\nb\nc\nd\n"); write("gone.md", "gone\n"); write("Assets/Keep.cs", "class K {}\n")
        write("Assets/Keep.cs.meta", "guid: 0\n")
        g("add", "."); g("commit", "-q", "-m", "base")
        setup(t)
        S1, S2 = "s1-session", "s2-session"
        edit(S1, "shared.md", "line 2\n", "line 2 by s1\n")
        edit(S2, "shared.md", "line 8\n", "line 8 by s2\n")
        edit(S2, "peer.md", "peer\n", "peer changed\n")
        bash(S1, "gen", lambda: (write("Assets/New/New.cs", "class New {}\n"), write("Assets/New/New.cs.meta", "guid: 1\n"),
                                  write("Assets/New.meta", "guid: 9\n")))
        edit(S1, "old.md", "old\n", "old by s1\n")
        open(os.path.join(t, "old.md"), "a").write("stray\n")        # an unledgered change in a file I edited
        edit(S1, "gone.md", "gone\n", "gone by s1\n")
        os.remove(os.path.join(t, "gone.md"))                         # someone else deletes a file I only edited
        r = acts(S1)
        assert r == {"shared.md": "replay", "old.md": "replay", "gone.md": "refuse", "Assets/New/New.cs": "whole",
                     "Assets/New/New.cs.meta": "whole", "Assets/New.meta": "whole"}, notes(S1)
        commit(S1)
        assert sorted(g("show", "--name-only", "--format=", "HEAD").split()) == ["Assets/New.meta", "Assets/New/New.cs",
                                                                                 "Assets/New/New.cs.meta", "old.md", "shared.md"]
        assert "line 2 by s1" in g("show", "HEAD:shared.md") and "by s2" not in g("show", "HEAD:shared.md")
        assert g("show", "HEAD:old.md") == "old by s1\na\nb\nc\nd\n" and "stray" in g("diff", "--", "old.md")   # the stray stays out
        assert "line 8 by s2" in g("diff", "-U0", "--", "shared.md") and g("diff", "--cached", "--name-only").strip() == ""
        assert set(acts(S1)) == {"gone.md"}
        assert acts(S2) == {"shared.md": "whole", "peer.md": "whole"}

        # 1. overlapping Bash windows: a peer's long call writes while my short call runs -> nobody takes it silently
        snapS2 = {"hook_event_name": "PreToolUse", "tool_name": "Bash", "tool_use_id": "build", "tool_input": {"command": "build"}}
        ev(S2, snapS2)
        bash(S1, "status", lambda: (write("Assets/Gen.asset", "gen\n"), write("Assets/Gen.asset.meta", "guid: 2\n")))
        ev(S2, dict(snapS2, hook_event_name="PostToolUse"))
        assert acts(S1).get("Assets/Gen.asset") == "refuse" and acts(S2).get("Assets/Gen.asset") == "refuse", (acts(S1), acts(S2))
        try:
            commit(S1)                                               # with --allow-refused: Gen.* must stay out
        except SystemExit as e:
            assert "nothing to commit" in str(e), e
        assert "Assets/Gen.asset" not in g("show", "--name-only", "--format=", "HEAD").split()

        # 2. a stale insertion (committed by hand, no marker) must not be replayed twice
        edit(S1, "peer.md", "peer changed\n", "peer changed\nUse the ledger.\n")
        g("add", "peer.md"); g("commit", "-q", "-m", "by hand")
        edit(S2, "peer.md", "peer changed\n", "peer changed again\n")
        edit(S1, "peer.md", "Use the ledger.\n", "Use the ledger, always.\n")
        assert acts(S1).get("peer.md") == "refuse", acts(S1)

        # 3. --exclude of a .meta is respected; --take adds a path no ledger has
        write("hand.md", "by hand\n")
        assert "hand.md" in acts(S1, take=["hand.md"]) and "hand.md" not in acts(S1)
        bash(S1, "gen2", lambda: (write("Assets/Two.cs", "class T {}\n"), write("Assets/Two.cs.meta", "guid: 3\n")))
        assert "Assets/Two.cs.meta" not in acts(S1, only=["Assets/Two.cs"], exclude=["Assets/Two.cs.meta"])

        # 4. a locked shared index after the branch moved: marker written, commit kept, warning only
        lock = os.path.join(t, ".git", "index.lock")
        open(lock, "w").close()
        commit(S1, only=["Assets/Two.cs"])
        os.remove(lock)
        assert "Assets/Two.cs" in g("show", "--name-only", "--format=", "HEAD").split()
        assert "Assets/Two.cs" not in acts(S1)                         # consumed by the marker

        # 5. a weak claim: a long call alone; a subagent's call records nothing; SessionStart hands the id on
        bash(S2, "wait", lambda: write("late.md", "late\n"), age=60)
        assert acts(S2).get("late.md") == "refuse"
        bash(S1, "grep", lambda: write("sub.md", "sub\n"), agent="x")
        assert "sub.md" not in live(load(S1))
        envf = os.path.join(t, "env.sh")
        ev("s3", {"hook_event_name": "SessionStart"}, {"CLAUDE_ENV_FILE": envf})
        assert open(envf).read().strip() == "export SF_SESSION=s3"

        # 6. LFS: a binary a session made goes in as a pointer
        if lfs:
            g("lfs", "install", "--local")
            write(".gitattributes", "*.png filter=lfs diff=lfs merge=lfs -text\n")
            g("add", ".gitattributes"); g("commit", "-q", "-m", "lfs rule")
            bash(S1, "png", lambda: (open(os.path.join(t, "Assets", "pic.png"), "wb").write(bytes(range(256)) * 40),
                                     write("Assets/pic.png.meta", "guid: 4\n")))
            commit(S1, only=["Assets/pic.png"])
            assert g("cat-file", "-p", "HEAD:Assets/pic.png").startswith("version https://git-lfs.github.com/spec/v1")
            assert "Assets/pic.png.meta" in g("show", "--name-only", "--format=", "HEAD").split()

        # 8. a commit made inside a Bash call with the index locked: the stray line is not re-claimed after
        write("r.md", "r\na\nb\nc\n"); g("add", "r.md"); g("commit", "-q", "-m", "r")
        edit(S1, "r.md", "r\n", "r by s1\n")
        open(os.path.join(t, "r.md"), "a").write("stray\n")
        def locked_commit():
            open(lock, "w").close()
            commit(S1, only=["r.md"])
            os.remove(lock)
        bash(S1, "commit", locked_commit)
        assert "r.md" not in acts(S1), acts(S1)
        # 9. an asset refused drags its .meta along; a folder --take is refused
        bash(S2, "pic2", lambda: (write("Assets/P2.cs", "class P2 {}\n"), write("Assets/P2.cs.meta", "guid: 5\n")))
        bash(S1, "meta", lambda: write("Assets/P2.cs.meta", "guid: 6\n"))
        r9 = acts(S2)
        assert r9.get("Assets/P2.cs") == "refuse" and r9.get("Assets/P2.cs.meta") == "refuse", r9
        os.makedirs(os.path.join(t, "Dir"), exist_ok=True); write("Dir/x.md", "x\n")
        assert acts(S1, take=["Dir"]).get("Dir") == "refuse"
        # 10. a deletion recorded as a Write with deleted (the queue runner's claim) beats a peer's weak claim;
        # a file deleted and back again is refused
        write("Assets/Del.cs", "class Del {}\n"); write("Assets/Del.cs.meta", "guid: 7\n")
        g("add", "Assets/Del.cs", "Assets/Del.cs.meta"); g("commit", "-q", "-m", "del base")
        bash(S2, "long", lambda: (os.remove(os.path.join(t, "Assets/Del.cs")), os.remove(os.path.join(t, "Assets/Del.cs.meta"))), age=60)
        with open(os.path.join(t, ".git", "sf_ledger", S1 + ".jsonl"), "a") as f:
            for rel in ("Assets/Del.cs", "Assets/Del.cs.meta"):
                f.write(json.dumps({"tool": "Write", "path": rel, "sha": None, "deleted": True, "via": "queue q1"}) + "\n")
        r10 = acts(S1)
        assert r10.get("Assets/Del.cs") == "delete" and r10.get("Assets/Del.cs.meta") == "delete", notes(S1)
        write("Assets/Del.cs", "class Del { back }\n")
        assert acts(S1).get("Assets/Del.cs") == "refuse", notes(S1)
        # 11. my Write, then my own weak Bash call that saw the same file change (it overlapped the runner writing it),
        # and a peer's weak claim: still mine while the file is what I wrote
        write("Assets/W.cs", "class W {}\n")
        with open(os.path.join(t, ".git", "sf_ledger", S1 + ".jsonl"), "a") as f:
            f.write(json.dumps({"tool": "Write", "path": "Assets/W.cs", "sha": hashlib.sha256(b"class W {}\n").hexdigest()}) + "\n")
            f.write(json.dumps({"tool": "Bash", "paths": ["Assets/W.cs"], "weak": "overlapped"}) + "\n")
        with open(os.path.join(t, ".git", "sf_ledger", S2 + ".jsonl"), "a") as f:
            f.write(json.dumps({"tool": "Bash", "paths": ["Assets/W.cs"], "weak": "overlapped"}) + "\n")
        assert acts(S1, only=["Assets/W.cs"]).get("Assets/W.cs") == "whole", notes(S1)
        write("Assets/W.cs", "class W { changed }\n")
        assert acts(S1, only=["Assets/W.cs"]).get("Assets/W.cs") == "refuse", notes(S1)

        # 7. a peer's commit between plan and branch move: the guard stops mine and keeps theirs
        head = g("rev-parse", "HEAD").strip()
        tree = Tree(head)
        rows = plan(S2, tree)
        assert rows
        g("commit", "-q", "--allow-empty", "-m", "peer meanwhile")
        r = run(["update-ref", "refs/heads/main", head, head], check=False)
        assert r.returncode != 0                                       # the same guard cmd_commit relies on
    print("selftest ok: shared-file replay with the peer's hunk and an unledgered stray left out, a deleted file refused, "
          "generator files with file and folder .meta; overlapping Bash windows refused for both; a stale insertion refused; "
          "--exclude .meta kept out and --take of an unledgered path; a locked shared index survived with the marker written; "
          "weak long call, subagent ignored, session id handed on" + ("; LFS pointer committed" if lfs else "; LFS skipped")
          + "; a recorded deletion beats a weak peer claim, and a deleted file back again is refused"
          + "; my weak Bash claim after my Write does not hide it"
          + "; a peer commit before the branch move stops it")


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    ap.add_argument("--repo")
    ap.add_argument("--session")
    sub = ap.add_subparsers(dest="cmd", required=True)
    sub.add_parser("whoami")
    sub.add_parser("status")
    c = sub.add_parser("commit")
    c.add_argument("-m", "--message", action="append", required=True)
    c.add_argument("--only", nargs="+")
    c.add_argument("--exclude", nargs="+")
    c.add_argument("--take", nargs="+")
    c.add_argument("--allow-refused", action="store_true")
    c.add_argument("--dry-run", action="store_true")
    c.add_argument("--no-compile", action="store_true")
    f = sub.add_parser("forget")
    f.add_argument("paths", nargs="+")
    sub.add_parser("prepush")
    sub.add_parser("selftest")
    a = ap.parse_args()
    if a.cmd == "selftest":
        return cmd_selftest(a)
    setup(a.repo)
    {"whoami": cmd_whoami, "status": cmd_status, "commit": cmd_commit, "forget": cmd_forget, "prepush": cmd_prepush}[a.cmd](a)


if __name__ == "__main__":
    main()
