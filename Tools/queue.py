#!/usr/bin/env python3
"""Editor job queue for the one shared StarForge Editor (phases Q1-Q2 of Art/Source/staged/PLAN_parallel_agents.md).

Sessions submit jobs made of whitelisted Tools/editor.sh steps, optionally with staged .cs files, and wait on ONE
background `await`. One runner (a plain loop, no LLM) runs the jobs one at a time and writes each result. `submit`
starts a runner when none is up (detached, it exits after 5 idle minutes), so nothing else has to: no orchestrator,
no Terminal tab. .claude/hooks/editor_lock.py refuses direct Editor commands to every session that holds no window
(Temp/EDITOR_OWNER), and to that one too while a job runs. The runner waits out Temp/QUIET, a window not owned by
`queue-runner`, a play mode it did not start, a compile, a .cs under Assets/ written in the last 10 s, and critical
memory pressure.

  queue.py submit --label TEXT [--minutes N] [--stage Assets/X.cs=SRC ...] [--delete Assets/Y.cs ...] -- STEP ...
        STEP = one editor.sh command line: compile | play [here] | stop | state | refresh |
               call StarForge.X.Y | wait StarForge.X.Y [regex] [s] | menu "StarForge/..." | eval quick|full|quick-unpinned|resume [s]
        e.g. queue.py submit --label "pause speed" --minutes 3 -- play \
               "call StarForge.EditorTools.BugTrials.PauseSpeed" stop
        --stage copies SRC (a .cs written outside Assets/) into the job at once and remembers the sha of the
        Assets/ file it replaces (none for a new one); --delete names a .cs to remove. Both are compiled offline
        at submit (Tools/offline_compile.py: a job that does not build is refused without Editor time). When the
        job's turn comes the runner checks each target is still what it was (else exit 66, "rebase"), compiles
        offline again against the tree as it is then (67), writes the files, compiles in the Editor (a failure
        puts the old files back and compiles again: nothing broken stays in Assets/) and records them in the
        session's ledger (.git/sf_ledger), so `session_commit.py` commits them as that session's. Then the steps.
  queue.py window --minutes N [--label TEXT]   a turn at the Editor for what steps cannot say (a non-StarForge
                                    call, a script eval that plays): await returns 0 once Temp/EDITOR_OWNER names
                                    this session; drive editor.sh directly, then `queue.py release`
  queue.py await ID [--timeout S]   run it with run_in_background: blocks until the job's result, prints it with
                                    the log's tail and the files that changed while it ran, exits with the
                                    job's code: a failing step's own, or 64 refused by the runner, 65 left
                                    statics dirty, 66 a staged file's target changed since (rebase), 67 the
                                    staged files no longer compile, 70 runner error, 75 the runner died mid-job,
                                    130 cancelled or runner stopped, 142 over its time budget; await's own: 124
                                    timed out (await again), 3 unknown job
  queue.py status | cancel ID | stats [--day YYYY-MM-DD] | release
  queue.py pause | resume           for the user, any time: every windowless test player stops where it stands and no
                                    job, eval or league game starts until `resume` (Tools/background_run.py). The
                                    Editor's running job goes on to its end: a play mode cannot be frozen safely
  queue.py own SID MINUTES [LABEL]  Tools/lock.sh own: sets Temp/EDITOR_OWNER unless another session's is live
  queue.py runner [--max-jobs N] [--idle-exit S]    the loop by hand, e.g. in a Terminal tab (closing the tab or
                                    Ctrl-C ends the running step and the play mode it started)
  queue.py player-eval quick|full [--max-pressure 2] [--pressure-wait MIN] [-- player_eval.py run args]
                                    run it with run_in_background: one short Editor job builds the eval player and
                                    clones it (BuildMac.BuildEvalSnapshot), then this process runs player_eval.py on
                                    the clone (one at a time, .git/sf_queue/player.lock) once memory pressure is at
                                    most --max-pressure, and removes the clone; the Editor lane runs other jobs
                                    meanwhile. A pre-flight (Tools/preflight.py player) runs before the build.
                                    `-- --resume RUN_DIR` goes on with a run stopped part-way in its own clone (no
                                    build; player_eval.py printed the line when it stopped).
                                    Exits with the run's code, the build job's, 69 (pressure stayed high) or 68
                                    (the pre-flight refused)
  queue.py selftest                 a fake Editor in a temp project: touches nothing real

The session id is taken as Tools/session_commit.py takes it ($SF_SESSION from .claude/hooks/session_ledger.py,
else the ledger's map of the Claude process above), never from an argument, so the runner's ledger claims land
where that session's commit looks. It is not a proof: every session runs as the same user and can write any
file, a ledger or a job file included, so the queue guards against mistakes, not against a hostile session.
Steps are whitelisted and staged targets are Assets/**/*.cs only, and the runner checks every job file again
before running it (anything can write a file there), because it executes other sessions' input with the user's
rights: a free shell, `call` or `menu` would be permission laundering.
Files: .git/sf_queue/ (pending/<id>.json, staged/<id>/, running.json, results/<id>.json + .log, cancel/<id>, bad/,
log.tsv, runner.log, RUNNER heartbeat 'pid epoch', WAITING = why the next job has not started). In .git because
Unity deletes Temp/ on quit (the session ledger lives there for the same reason). Mac-only dev tooling."""
import argparse, fcntl, glob, hashlib, json, math, os, re, shlex, shutil, signal, subprocess, sys, tempfile, threading, time
import traceback

TOOLS = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(TOOLS)
PROJ = os.environ.get("SF_QUEUE_PROJECT") or REPO          # selftest: a temp project
TEMP = os.path.join(PROJ, "Temp")
INBOX = os.path.join(TEMP, "AgentInbox")
QDIR = os.path.join(PROJ, ".git", "sf_queue")               # the hook reads the same path
PENDING, RESULTS, CANCEL, BAD, STAGED = (os.path.join(QDIR, d) for d in ("pending", "results", "cancel", "bad", "staged"))
LEDGER = os.path.join(PROJ, ".git", "sf_ledger")              # .claude/hooks/session_ledger.py's
RUNNER_LOG = os.path.join(QDIR, "runner.log")
OWNER_LOCK = os.path.join(QDIR, "owner.lock")                 # flock: Temp/EDITOR_OWNER is set compare-and-swap
OFFLINE = (shlex.split(os.environ["SF_QUEUE_OFFLINE"]) if os.environ.get("SF_QUEUE_OFFLINE")
           else [sys.executable, os.path.join(TOOLS, "offline_compile.py")])
IDLE_EXIT = float(os.environ.get("SF_QUEUE_IDLE_EXIT") or 300)   # a runner `submit` starts exits after this idle
STAGE_MAX = 1 << 20     # bytes per staged file
WINDOW = (1.0, 240.0)   # minutes a window job may ask for
RUNNING = os.path.join(QDIR, "running.json")
HEARTBEAT = os.path.join(QDIR, "RUNNER")
WAITING = os.path.join(QDIR, "WAITING")
LOG = os.path.join(QDIR, "log.tsv")
EDITOR = shlex.split(os.environ.get("SF_QUEUE_EDITOR") or shlex.quote(os.path.join(REPO, "Tools", "editor.sh")))
STATICS = ["call", "StarForge.EditorTools.BugTrials.Statics"]
JOB_ID = re.compile(r"q\d{6,24}")
HB_FRESH = 10.0     # the hook's threshold too
RECENT = 120.0      # a dead runner's job this fresh still owns the play mode it left on
TAIL = 60           # log lines `await` prints
KEEP = 86400        # results older than this are cleaned at runner start
MIN_MINUTES = {"full": 40.0, "quick": 10.0, "quick-unpinned": 10.0, "resume": 40.0}   # eval runs 27-35 / 5-6 min (resume: up to a whole Full left); the budget is twice the estimate
MINUTES = (0.5, 600.0)  # an estimate outside is refused (inf crashed the runner: communicate(timeout=inf))
REFUSED, DIRTY, STALE, BROKEN, CRASH, DIED, STOPPED, OVER = 64, 65, 66, 67, 70, 75, 130, 142   # result codes the runner writes
GIT = ["git", "-c", "filter.lfs.process=", "-c", "filter.lfs.clean=cat", "-c", "filter.lfs.required=false",
       "--no-optional-locks"]


def now():
    return time.time()


def hms(t):
    return time.strftime("%H:%M:%S", time.localtime(t))


def short(sid):
    return (sid or "?")[:8]


def ensure():
    for d in (PENDING, RESULTS, CANCEL, BAD, STAGED):
        os.makedirs(d, exist_ok=True)


def write_json(path, obj):
    tmp = f"{path}.{os.getpid()}.tmp"
    with open(tmp, "w") as f:
        json.dump(obj, f, indent=1)
    os.replace(tmp, path)   # readers never see half a file


def applied(files, dels):
    return ", ".join(([f"applied {len(files)} staged file(s)"] if files else []) + ([f"deleted {len(dels)}"] if dels else []))


def put(path, data):
    """Write bytes atomically under a name Unity skips (hidden, ending in ~): the Editor never imports half a file."""
    d, n = os.path.split(path)
    tmp = os.path.join(d, f".{n}.{os.getpid()}.sfq~")
    with open(tmp, "wb") as f:
        f.write(data)
    os.replace(tmp, path)


def read_json(path):
    try:
        with open(path) as f:
            return json.load(f)
    except (OSError, ValueError):
        return None


def remove(path):
    try:
        os.remove(path)
        return True
    except FileNotFoundError:
        return False


def session():
    """As Tools/session_commit.py's session_id(): $SF_SESSION, else the ledger's map of the Claude process above
    this one (a session whose SessionStart hook did not run), else 'user' (a Terminal tab)."""
    if os.environ.get("SF_SESSION"):
        return os.environ["SF_SESSION"]
    try:
        out = subprocess.run(["ps", "-A", "-o", "pid=,ppid=,lstart=,comm="], capture_output=True, text=True,
                             timeout=5).stdout
    except (OSError, subprocess.SubprocessError):
        return "user"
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
        if "claude" in comm.lower():
            try:
                sid, _, recorded = open(os.path.join(LEDGER, "pid", str(pid))).read().partition("\n")
                if recorded.strip() in ("", start) and sid.strip():
                    return sid.strip()
            except OSError:
                pass
            break
        pid = ppid
    return "user"


def sha_of(path):
    """sha256 of a file's bytes, or None when there is no such file."""
    try:
        with open(path, "rb") as f:
            return hashlib.sha256(f.read()).hexdigest()
    except (FileNotFoundError, NotADirectoryError):
        return None
    except IsADirectoryError:
        return "(a folder)"


def heartbeat():
    """(pid, age in s) of the runner's heartbeat, or None."""
    try:
        pid, t = open(HEARTBEAT).read().split()[:2]
        return int(pid), now() - float(t)
    except (OSError, ValueError):
        return None


def runner_live():
    hb = heartbeat()
    if not hb or hb[1] > HB_FRESH:
        return False
    try:
        os.kill(hb[0], 0)
        return True
    except OSError:
        return False


# ---------------------------------------------------------------- steps and job files
METHOD = re.compile(r"StarForge(\.[A-Za-z_]\w*)+")
NUM = re.compile(r"\d+(\.\d+)?")
STEP_HELP = ("compile, play [here], stop, state, refresh, call/wait StarForge.*, "
             "menu \"StarForge/...\", eval quick|full|quick-unpinned|resume [s]")


def check_step(step):
    """(argv, None) for a step the queue runs, else (None, why)."""
    if not isinstance(step, str):
        return None, "a step is not text"
    try:
        a = shlex.split(step)
    except ValueError as e:
        return None, f"bad quoting in {step!r}: {e}"
    if not a:
        return None, "empty step"
    c, rest = a[0], a[1:]
    ok = {
        "compile": not rest, "stop": not rest, "state": not rest, "refresh": not rest,
        "play": rest in ([], ["here"]),
        "call": len(rest) == 1 and bool(METHOD.fullmatch(rest[0])),
        "wait": 1 <= len(rest) <= 3 and bool(METHOD.fullmatch(rest[0])) and (len(rest) < 3 or bool(NUM.fullmatch(rest[2]))),
        "menu": len(rest) == 1 and rest[0].startswith("StarForge/") and ".." not in rest[0],
        "eval": 1 <= len(rest) <= 2 and rest[0] in MIN_MINUTES and (len(rest) < 2 or bool(NUM.fullmatch(rest[1]))),
    }
    if c not in ok:
        return None, f"'{c}' is not a step the queue runs ({STEP_HELP})"
    if not ok[c]:
        return None, f"step {step!r}: wrong arguments ({STEP_HELP})"
    if (c == "menu" and rest[0].startswith("StarForge/Evaluate AI")) or (c == "call" and ".AIEvalMenu." in rest[0]):
        # the menu returns at once and the run goes on in play mode: the runner would stop it at the job's end
        return None, f"step {step!r}: an evaluation is the step `eval quick|full|quick-unpinned|resume` (it waits for the report)"
    return a, None


def finite(x):
    """x as a finite float, or None (a JSON integer of 400 digits overflows float(): it crashed the runner)."""
    if not isinstance(x, (int, float)) or isinstance(x, bool):
        return None
    try:
        f = float(x)
    except (OverflowError, ValueError):
        return None
    return f if math.isfinite(f) else None


def minutes_problem(m):
    f = finite(m)
    if f is None or not MINUTES[0] <= f <= MINUTES[1]:
        return f"the estimate must be {MINUTES[0]:g}-{MINUTES[1]:g} minutes"
    return None


def job_problem(j, name=None):
    """Why a job file must not run, or None. The runner asks again: a file may not come from `submit`. Never raises:
    a forged file must take the refusal path, not end the runner."""
    try:
        return _job_problem(j, name)
    except Exception as e:
        return f"unreadable job: {e!r}"


def _job_problem(j, name):
    if not isinstance(j, dict):
        return "not a JSON object"
    for k, t in (("id", str), ("label", str), ("session", str), ("minutes", (int, float)), ("steps", list),
                 ("submitted", (int, float))):
        if not isinstance(j.get(k), t) or isinstance(j.get(k), bool):
            return f"missing or bad '{k}'"
    if not JOB_ID.fullmatch(j["id"]) or (name and j["id"] != name):
        return "bad job id"
    if not SESSION_ID.fullmatch(j["session"]):
        return "bad session id"     # it names a ledger file: no '/', no '..'
    if minutes_problem(j["minutes"]):
        return minutes_problem(j["minutes"])
    if finite(j["submitted"]) is None:
        return "bad 'submitted'"
    files, dels = j.get("files", []), j.get("delete", [])
    if not isinstance(files, list) or not isinstance(dels, list):
        return "bad 'files' or 'delete'"
    seen = set()
    for f, gone in [(f, False) for f in files] + [(d, True) for d in dels]:
        if not isinstance(f, dict) or not isinstance(f.get("dest"), str):
            return "bad staged file entry"
        if not gone and not (isinstance(f.get("sha"), str) and (f.get("base") is None or isinstance(f.get("base"), str))):
            return f"bad staged file entry for {f['dest']!r}"
        if gone and not isinstance(f.get("base"), str):
            return f"bad delete entry for {f['dest']!r}"
        p = target_problem(f["dest"])     # a target gone or come since submit is the apply's "rebase" (66)
        if p:
            return p
        if f["dest"] in seen:
            return f"{f['dest']!r} is named twice"
        seen.add(f["dest"])
    if "window" in j:
        w = finite(j["window"])
        if w is None or not WINDOW[0] <= w <= WINDOW[1]:
            return f"a window is {WINDOW[0]:g}-{WINDOW[1]:g} minutes"
        if j["steps"] or files or dels:
            return "a window job has no steps and no staged files"
        return None
    if not j["steps"] and not files and not dels:
        return "no steps"
    for s in j["steps"]:
        _, err = check_step(s)
        if err:
            return err
    return None


SESSION_ID = re.compile(r"[A-Za-z0-9][\w.-]{0,63}")


def target_problem(dest, must_exist=False):
    """Why DEST may not be a staged target, or None: a .cs under Assets/, inside the project for real (no `..`, no
    symlink on the way, spelled as on disk: the file system ignores case, git and the ledger do not)."""
    if not isinstance(dest, str) or not dest:
        return "empty target"
    parts = dest.split("/")
    if parts[0] != "Assets" or len(parts) < 2 or any(p in ("", ".", "..") or "\0" in p or "\\" in p for p in parts):
        return f"{dest!r}: a staged target is a path under Assets/ relative to the project"
    if not dest.endswith(".cs") or any(p.startswith(".") or p.endswith("~") for p in parts):
        return f"{dest!r}: only scripts Unity compiles (.cs, no hidden or ~ folder) are staged"
    root = os.path.realpath(PROJ)
    here = root
    for i, p in enumerate(parts):
        try:
            names = os.listdir(here)
        except OSError:
            return f"{dest!r}: folder {'/'.join(parts[:i])} does not exist (make it, and let Unity give it a .meta, first)"
        if p not in names:
            if p.lower() in {n.lower() for n in names}:
                return f"{dest!r}: spelled differently on disk ({'/'.join(parts[:i + 1])})"
            if i < len(parts) - 1:
                return f"{dest!r}: folder {'/'.join(parts[:i + 1])} does not exist (make it first)"
            if must_exist:
                return f"{dest!r}: no such file"
        here = os.path.join(here, p)
        if os.path.islink(here):
            return f"{dest!r}: a symlink on the way ({'/'.join(parts[:i + 1])})"
    if os.path.isdir(here):
        return f"{dest!r} is a folder"
    return None


def cs_state():
    """A hash of every .cs under Assets/ (path, size, mtime): did any script change between two looks?"""
    h = hashlib.sha1()
    for d, dirs, files in os.walk(os.path.join(PROJ, "Assets")):
        dirs.sort()
        for n in sorted(files):
            if n.endswith(".cs"):
                try:
                    st = os.stat(os.path.join(d, n))
                    h.update(f"{os.path.join(d, n)} {st.st_size} {st.st_mtime_ns}\n".encode("utf-8", "surrogateescape"))
                except OSError:
                    pass
    return h.hexdigest()


def offline_check(files, dels, sdir):
    """(ok, output) of Tools/offline_compile.py with the staged copies swapped in and the deletions made."""
    args = []
    for i, f in enumerate(files):
        there = os.path.exists(os.path.join(PROJ, f["dest"]))
        args += ["--use" if there else "--add", f"{f['dest']}={os.path.join(sdir, f'{i}.cs')}"]
    if dels:
        patch = os.path.join(sdir, "delete.py")
        with open(patch, "w") as fh:
            fh.write(f"import os\nfor p in {[d['dest'] for d in dels]!r}:\n    os.remove(p)\n")
        args += ["--patch", patch]
    try:
        p = subprocess.run(OFFLINE + args, cwd=PROJ, capture_output=True, text=True, timeout=600, errors="replace")
    except (OSError, subprocess.SubprocessError) as e:
        return False, f"offline compile did not run: {e!r}"
    return p.returncode == 0, (p.stdout + p.stderr).strip()


def pending_jobs(quarantine=False):
    """Valid waiting jobs, oldest first. The runner moves invalid files aside with a result (exit 2)."""
    try:
        names = sorted(n for n in os.listdir(PENDING) if n.endswith(".json"))
    except OSError:
        return []
    jobs = []
    for n in names:
        p, stem = os.path.join(PENDING, n), n[:-5]
        j = read_json(p)
        why = "unreadable JSON" if j is None else job_problem(j, stem)
        if not why:
            jobs.append(j)
            continue
        if not quarantine:
            continue
        if JOB_ID.fullmatch(stem):
            stub = {"id": stem, "label": str(j.get("label", "?"))[:80] if isinstance(j, dict) else "?",
                    "session": str(j.get("session", "?"))[:64] if isinstance(j, dict) else "?",
                    "minutes": 0, "steps": [], "submitted": now()}
            if remove(p):
                write_result(stub, REFUSED, f"refused by the runner: {why}", None, now())
                shutil.rmtree(os.path.join(STAGED, stem), ignore_errors=True)
                print(f"{hms(now())} refused job file {n}: {why}")
        else:
            try:
                os.replace(p, os.path.join(BAD, n))
                print(f"{hms(now())} moved {n} to bad/: {why}")
            except OSError:
                pass
    return jobs


# ---------------------------------------------------------------- results
def snapshot():
    """(HEAD, {path: 'XY size mtime'}) of what git lists as changed (untracked files one by one), or (None, None).
    Taken before and after each job: the paths that differ are what changed while it ran (~0.02 s)."""
    try:
        head = subprocess.run(GIT + ["-C", PROJ, "rev-parse", "--short", "HEAD"], capture_output=True, text=True,
                              timeout=10).stdout.strip()
        out = subprocess.run(GIT + ["-C", PROJ, "status", "--porcelain=v1", "-z", "-uall"], capture_output=True,
                             timeout=30).stdout.decode("utf-8", "surrogateescape")
    except (OSError, subprocess.SubprocessError):
        return None, None
    files, fields, i = {}, out.split("\0"), 0
    while i < len(fields):
        e = fields[i]
        i += 1
        if len(e) < 4:
            continue
        if e[0] in "RC" or e[1] in "RC":
            i += 1      # -z puts a rename's or copy's source path in the next field (either column)
        path = e[3:]
        try:
            st = os.stat(os.path.join(PROJ, path))
            files[path] = f"{e[:2]} {st.st_size} {st.st_mtime_ns}"
        except OSError:
            files[path] = f"{e[:2]} gone"
    return head or None, files


def tree_id(head, files):
    """HEAD plus a hash of what is changed under Assets/ (paths, sizes, mtimes): which tree a job ran on."""
    if head is None:
        return "?"
    a = sorted((p, v) for p, v in files.items() if p.startswith("Assets/"))
    if not a:
        return head
    h = hashlib.sha1("".join(f"{p} {v}\n" for p, v in a).encode("utf-8", "surrogateescape"))
    return f"{head}+{h.hexdigest()[:8]}"


def changed_between(before, after):
    if before is None or after is None:
        return None
    return sorted(p for p in set(before) | set(after) if before.get(p) != after.get(p))


def stub_from(r):
    """A result-safe copy of a running.json that may be forged or half-written, or None if it names no job: the
    runner builds results from it at start and on Ctrl-C, where an exception would end every runner for good."""
    if not isinstance(r, dict) or not isinstance(r.get("id"), str) or not JOB_ID.fullmatch(r["id"]):
        return None
    steps = r.get("steps") if isinstance(r.get("steps"), list) else []
    return {"id": r["id"], "label": str(r.get("label", "?"))[:200], "session": str(r.get("session", "?"))[:64],
            "minutes": 0, "steps": [x for x in steps if isinstance(x, str)][:50],
            "submitted": finite(r.get("submitted")) or now(), "tree": str(r.get("tree", ""))[:64]}


def write_result(job, code, note, started, ended):
    r = dict(job)
    r.update(exit=code, note=note, started=started, ended=ended)
    r.pop("step", None)
    write_json(os.path.join(RESULTS, job["id"] + ".json"), r)
    with open(LOG, "a") as f:
        f.write("\t".join([job["id"], job["session"], job["label"].replace("\t", " ").replace("\n", " "), str(code),
                           f"{job['submitted']:.1f}", f"{started or 0:.1f}", f"{ended:.1f}", job.get("tree", "")]) + "\n")


def show_result(r):
    waited = (r["started"] - r["submitted"]) if r.get("started") else 0
    ran = (r["ended"] - r["started"]) if r.get("started") else 0
    note = f" ({r['note']})" if r.get("note") else ""
    print(f"job {r['id']} '{r['label']}': exit {r['exit']}{note}; waited {waited:.0f} s, ran {ran:.0f} s; tree {r.get('tree', '?')}")
    ch = r.get("changed")
    if isinstance(ch, list) and ch:
        print(f"{len(ch)} path(s) changed while it ran (a peer's writes show too; commit yours with "
              f"`python3 Tools/session_commit.py commit --take P`, after `git diff -- P`):")
        print("\n".join(f"  {p}" for p in ch[:40]) + (f"\n  ... {len(ch) - 40} more in {r['id']}.json" if len(ch) > 40 else ""))
    log = os.path.join(RESULTS, r["id"] + ".log")
    try:
        lines = open(log, errors="replace").read().splitlines()
    except OSError:
        lines = []
    if len(lines) > TAIL:
        print(f"... {len(lines) - TAIL} earlier lines in {log}")
    if lines:
        print("\n".join(lines[-TAIL:]))
    return int(r["exit"])


# ---------------------------------------------------------------- session commands
def lab_hint(steps):
    """How the job's trial runs without the Editor (Tools/lab.py's table), or None. A job that calls anything else than the
    held map before its trial gets none: what such a call sets does not reach the lab's player."""
    try:
        with open(os.path.join(REPO, "Tools", "lab", "trials.txt")) as f:
            rows = [l.split(" ; ") for l in f if " ; " in l and not l.startswith("#")]
    except OSError:
        return None
    known, seed = {r[0] for r in rows if r[1].split("@")[0] in ("fast", "bare") and "of the screen: Editor" not in r[-1]}, ""
    if "play" not in steps:
        return None
    for s in steps:
        if not s.startswith("call "):
            continue
        name = s.split()[1].replace("StarForge.EditorTools.", "")
        if name == "TacticalTrials.UseSeed1000":
            seed = " --seed 1000"
        elif name in known:
            return f"{name} needs no Editor: python3 Tools/lab.py run {name} --fast{seed} (here only for its pictures or the Editor's own numbers)"
        else:
            return None


def cmd_submit(a):
    steps, minutes, notes = [], a.minutes, []
    for s in a.steps:
        argv, err = check_step(s)
        if err:
            print(f"refused: {err}", file=sys.stderr)
            return 2
        if argv[0] == "eval" and minutes < MIN_MINUTES[argv[1]]:
            minutes = MIN_MINUTES[argv[1]]
            notes.append(f"estimate raised to {minutes:.0f} min for eval {argv[1]} (the budget is twice the estimate)")
        steps.append(s)
    if minutes_problem(minutes):
        print(f"refused: {minutes_problem(minutes)}", file=sys.stderr)
        return 2
    hint = lab_hint(a.steps)
    if hint:
        notes.append(hint)
    stage, dels = [], []
    for it in a.stage or []:
        dest, eq, src = it.partition("=")
        if not eq or not src:
            print(f"refused: --stage wants Assets/X.cs=SRC, got {it!r}", file=sys.stderr)
            return 2
        stage.append((os.path.normpath(dest), src))
    dels = [os.path.normpath(d) for d in a.delete or []]
    if not steps and not stage and not dels:
        print("refused: nothing to do (no steps, no staged files)", file=sys.stderr)
        return 2
    sid = session()
    if not SESSION_ID.fullmatch(sid):
        print(f"refused: session id {sid!r} cannot name a ledger", file=sys.stderr)
        return 2
    ensure()
    jid = f"q{int(now() * 1000)}{os.getpid():06d}"   # a live pid is unique: no two submits share an id
    job = {"id": jid, "label": a.label, "session": sid, "minutes": minutes, "steps": steps, "submitted": now()}
    if stage or dels:
        t, cs0 = now(), cs_state()     # before the offline compile: a script changed during it counts as changed
        files, gone = stage_files(jid, stage, dels)
        if files is None:
            print(f"refused: {gone}", file=sys.stderr)
            return 2
        job.update(files=files, delete=gone, cs_state=cs0)
        notes.append(f"compiled offline with the staged files: ok ({now() - t:.0f} s)")
    return queue_job(job, notes)     # the job id stays the first word printed


def stage_files(jid, stage, dels):
    """Copy the staged sources into the job and compile them offline: (files, deletes) or (None, why)."""
    sdir = os.path.join(STAGED, jid)
    os.makedirs(sdir)
    files, gone, seen = [], [], set()
    try:
        for i, (dest, src) in enumerate(stage):
            why = target_problem(dest) or (f"{dest!r} is named twice" if dest in seen else None)
            if why:
                raise ValueError(why)
            seen.add(dest)
            try:
                with open(src, "rb") as f:
                    data = f.read(STAGE_MAX + 1)
                data.decode("utf-8")
            except OSError as e:
                raise ValueError(f"cannot read {src}: {e.strerror or e}")
            except UnicodeDecodeError:
                raise ValueError(f"{src} is not UTF-8 text")
            if len(data) > STAGE_MAX:
                raise ValueError(f"{src} is over {STAGE_MAX >> 10} KB")
            with open(os.path.join(sdir, f"{i}.cs"), "wb") as f:
                f.write(data)       # the job's own copy: what was compiled is what gets applied
            files.append({"dest": dest, "base": sha_of(os.path.join(PROJ, dest)), "sha": hashlib.sha256(data).hexdigest()})
        for dest in dels:
            why = target_problem(dest, must_exist=True) or (f"{dest!r} is named twice" if dest in seen else None)
            if why:
                raise ValueError(why)
            seen.add(dest)
            gone.append({"dest": dest, "base": sha_of(os.path.join(PROJ, dest))})
        ok, out = offline_check(files, gone, sdir)
        if not ok:
            mine = offline_check([], [], sdir)[0]   # does the tree build without them? then the fault is theirs
            raise ValueError("the staged files do not compile (Tools/offline_compile.py, nothing reached the Editor)"
                             + ("" if mine else "; NOTE: the tree does not build without them either (a peer's "
                                "file, or one written straight into Assets/): every compile fails until it is fixed")
                             + ":\n" + out)
    except ValueError as e:
        shutil.rmtree(sdir, ignore_errors=True)
        return None, str(e)
    return files, gone


def spawn_runner():
    """A runner of its own session (the Bash call that submitted may end at once), exiting when idle: the queue needs
    no orchestrator or Terminal tab. Two at once are harmless: one takes runner.lock, the other exits. pid or None."""
    if os.environ.get("SF_QUEUE_NO_SPAWN"):
        return None
    env = {k: v for k, v in os.environ.items() if k != "SF_SESSION"}
    env["PYTHONUNBUFFERED"] = "1"     # runner.log is read while it runs: a file is block-buffered otherwise
    try:
        try:
            if os.path.getsize(RUNNER_LOG) > 1 << 20:
                os.replace(RUNNER_LOG, RUNNER_LOG + ".1")
        except OSError:
            pass
        with open(RUNNER_LOG, "a") as log:
            p = subprocess.Popen([sys.executable, os.path.abspath(__file__), "runner", "--idle-exit", f"{IDLE_EXIT:g}",
                                  "--wait-lock", "15"], stdin=subprocess.DEVNULL, stdout=log, stderr=subprocess.STDOUT,
                                 cwd=REPO, env=env, start_new_session=True, close_fds=True)
        return p.pid
    except OSError:
        return None


def queue_job(job, notes=()):
    jid = job["id"]
    write_json(os.path.join(PENDING, jid + ".json"), job)
    ahead = len(pending_jobs()) - 1 + (1 if read_json(RUNNING) else 0)
    # the job is written before the runner is looked at: a runner leaving idle looks at pending/ after it stops
    # beating, so either it sees this job or this sees no beat and starts one
    tail = ""
    if not runner_live():
        pid = spawn_runner()
        tail = (f"; started a runner (pid {pid}, log .git/sf_queue/runner.log)" if pid else
                "; no runner is up and none was started: python3 Tools/queue.py runner")
    print(f"{jid} queued, {ahead} ahead{tail}")
    for n in notes:
        print(n)
    print(f"wait with: python3 Tools/queue.py await {jid}   (run_in_background)")
    return 0


def cmd_window(a):
    w = finite(a.minutes)
    if w is None or not WINDOW[0] <= w <= WINDOW[1]:
        print(f"refused: a window is {WINDOW[0]:g}-{WINDOW[1]:g} minutes", file=sys.stderr)
        return 2
    sid = session()
    if not SESSION_ID.fullmatch(sid) or sid == "user":
        print("refused: a window is for a Claude session (no session id here: the user needs none)", file=sys.stderr)
        return 2
    ensure()
    jid = f"q{int(now() * 1000)}{os.getpid():06d}"   # a live pid is unique: no two submits share an id
    job = {"id": jid, "label": a.label or f"window {w:g} min", "session": sid, "minutes": w, "steps": [],
           "window": w, "submitted": now()}
    return queue_job(job, [f"when await returns 0 the Editor is this session's for {w:g} min: drive Tools/editor.sh "
                           f"directly, renew with `Tools/lock.sh own $SF_SESSION <min>`, end it with `queue.py release`"])


def own(sid, minutes, label=""):
    """Temp/EDITOR_OWNER := sid, unless another session's window is live (compare-and-swap under a flock, so two
    sessions or a session and the runner cannot both take it): (True, expiry) or (False, the holder's fields)."""
    ensure()
    os.makedirs(TEMP, exist_ok=True)
    with open(OWNER_LOCK, "a") as lk:
        fcntl.flock(lk, fcntl.LOCK_EX)
        cur = lock_live("EDITOR_OWNER")
        if cur and cur[0] != sid:
            return False, cur
        exp = int(now() + minutes * 60)
        tmp = os.path.join(TEMP, f".EDITOR_OWNER.{os.getpid()}")
        with open(tmp, "w") as f:
            f.write(f"{sid} {exp} {label}".rstrip() + "\n")
        os.replace(tmp, os.path.join(TEMP, "EDITOR_OWNER"))
        return True, exp


def cmd_own(a):
    m = finite(a.minutes)
    if not SESSION_ID.fullmatch(a.sid) or m is None or not 0 < m <= 240:
        print("usage: queue.py own <session_id> <minutes 0-240> [label]", file=sys.stderr)
        return 2
    ok, info = own(a.sid, m, " ".join(a.label))
    if not ok:
        exp = int(info[1]) if len(info) > 1 and info[1].isdigit() else None
        print(f"refused: session {info[0]} holds the Editor window" + (f" until {hms(exp)}" if exp else "")
              + f" ({' '.join(info[2:]) or 'no label'}); wait, or ask it to `queue.py release`", file=sys.stderr)
        return 1
    print(f"EDITOR_OWNER: {a.sid} until {hms(info)}")
    return 0


def cmd_release(a):
    sid = session()
    with open(OWNER_LOCK if os.path.isdir(QDIR) else os.devnull, "a") as lk:
        if os.path.isdir(QDIR):
            fcntl.flock(lk, fcntl.LOCK_EX)
        cur = lock_live("EDITOR_OWNER")
        if not cur:
            print("no live window")
            return 0
        if cur[0] != sid:
            print(f"refused: the window is session {short(cur[0])}'s, not this one's ({short(sid)})", file=sys.stderr)
            return 1
        remove(os.path.join(TEMP, "EDITOR_OWNER"))
    print("window released")
    return 0


def cmd_await(a):
    if not JOB_ID.fullmatch(a.id):
        print(f"await: '{a.id}' is not a job id (q followed by digits)")
        return 2
    jid, t0, res = a.id, now(), os.path.join(RESULTS, a.id + ".json")
    misses, down_since, idle_since, spawned = 0, None, None, 0.0
    while True:
        # a job waiting with no runner (stopped by hand, crashed, left by --max-jobs) starts one: nothing strands
        if os.path.exists(os.path.join(PENDING, jid + ".json")) and not runner_live():
            idle_since = idle_since or now()
            if now() - idle_since > 10 and now() - spawned > 60:
                spawned = now()
                pid = spawn_runner()
                if pid:
                    print(f"await: {jid} was waiting with no runner up: started one (pid {pid})")
        else:
            idle_since = None
        r = read_json(res)
        if r:
            try:
                return show_result(r)
            except Exception as e:      # a result file anything could have written
                print(f"await: unreadable result {res}: {e!r}")
                return CRASH
        rj = read_json(RUNNING)
        running = isinstance(rj, dict) and rj.get("id") == jid
        if running and not runner_live():
            # its runner died mid-job (killed, crashed, rebooted): nothing will finish it; the next runner
            # records it as 75 too. The last beat's age counts, so a long-dead runner is told at once.
            if down_since is None:
                hb = heartbeat()
                dead = True
                if hb:
                    try:
                        os.kill(hb[0], 0)
                        dead = False    # alive but late (the Mac slept, Ctrl-Z): count from this sighting
                    except OSError:
                        pass
                down_since = now() - hb[1] if (hb and dead) else now()
            if now() - down_since > 2 * HB_FRESH:
                print(f"await: {jid} was running when its runner stopped beating {now() - down_since:.0f} s ago; "
                      f"the next runner records it (exit 75). Submit it again if it is still wanted.")
                return DIED
        else:
            down_since = None
        if not running and not os.path.exists(os.path.join(PENDING, jid + ".json")):
            misses += 1     # the runner writes running.json before it removes the pending file; three looks to be sure
            if misses >= 3:
                print(f"await: no job {jid} (waiting, running or finished in the last day)")
                return 3
        else:
            misses = 0
        if a.timeout and now() - t0 > a.timeout:
            why = ""
            if not running:
                try:
                    why = (": runner waiting on " + open(WAITING).read().strip()) if runner_live() else ": no runner is up"
                except OSError:
                    pass
            print(f"await: {jid} not finished after {a.timeout:.0f} s ({'running' if running else 'waiting'}{why}; "
                  f"await again to keep waiting)")
            return 124
        time.sleep(1)


# ---------------------------------------------------------------- pause (the user's, Tools/background_run.py)
def pausing():
    """The pause module, its flag in this queue's folder (a selftest's is its own)."""
    if TOOLS not in sys.path:
        sys.path.insert(0, TOOLS)
    import background_run
    background_run.flag = lambda: os.path.join(QDIR, "PAUSED")
    return background_run


def cmd_pause(a):
    os.makedirs(QDIR, exist_ok=True)
    n = pausing().pause()
    print(f"testing paused: {n} windowless player{'' if n == 1 else 's'} stopped where it stood, nothing new starts.")
    r = read_json(RUNNING)
    if isinstance(r, dict) and not job_problem(r):
        print(f"The Editor finishes the job it is on ('{r['label']}', {short(r['session'])}, est {r['minutes']:.0f} min).")
    print("Go on with: python3 Tools/queue.py resume")
    return 0


def cmd_resume(a):
    n = pausing().resume()
    print(f"testing goes on: {n} player{'' if n == 1 else 's'} running again, {len(pending_jobs())} job(s) waiting")
    return 0


# ---------------------------------------------------------------- player lane (plan B5, E5)
SNAPSHOT_CALL = "StarForge.EditorTools.BuildMac.BuildEvalSnapshot"
PLAYER_LOCK = os.path.join(QDIR, "player.lock")     # flock: one player eval at a time
NO_ROOM = 69        # player-eval: memory pressure stayed over its limit
PREFLIGHT = 68      # player-eval: Tools/preflight.py refused (editor.sh eval and player_eval.py run give the same)


def pressure_level():
    """kern.memorystatus_vm_pressure_level: 1 normal, 2 warn, 4 critical; None unread. SF_QUEUE_FAKE_PRESSURE: selftest."""
    try:
        if os.environ.get("SF_QUEUE_FAKE_PRESSURE"):
            return int(os.environ["SF_QUEUE_FAKE_PRESSURE"])
        return int(subprocess.run(["sysctl", "-n", "kern.memorystatus_vm_pressure_level"], capture_output=True,
                                  text=True, timeout=5).stdout.strip())
    except (OSError, ValueError, subprocess.SubprocessError):
        return None


def wait_pressure(a, t0):
    """True once memory pressure is at most --max-pressure; False after --pressure-wait minutes from t0."""
    if os.environ.get("SF_QUEUE_NO_RAM_GUARD") and not os.environ.get("SF_QUEUE_FAKE_PRESSURE"):
        return True
    told = False
    while True:
        lvl = pressure_level()
        if lvl is None or lvl <= a.max_pressure:
            return True
        if now() - t0 >= a.pressure_wait * 60:
            print(f"player-eval: memory pressure level {lvl} over {a.max_pressure} for {a.pressure_wait:g} min: no run")
            return False
        if not told:
            print(f"player-eval: memory pressure level {lvl} over {a.max_pressure}: waiting up to {a.pressure_wait:g} min",
                  flush=True)
            told = True
        time.sleep(max(0.1, min(30.0, t0 + a.pressure_wait * 60 - now())))


def preflight_player():
    """(code, lines): Tools/preflight.py's player checks before the build, so a refusal costs no Editor time. The
    keep-awake is checked where it is held: player_eval.py run does it again with its own."""
    try:
        sys.path.insert(0, TOOLS)
        import preflight
        return preflight.check("player")
    except Exception as e:      # a broken pre-flight must not stop the lane: player_eval.py runs it again
        return 0, [f"preflight: not run ({type(e).__name__}: {e})"]


def cmd_player_eval(a):
    """Editor lane: one short job builds the eval player and clones it (BuildMac.BuildEvalSnapshot), so a later build
    cannot replace it. Player lane (this process; player.lock keeps it to one): waits for memory pressure, runs
    player_eval.py on the clone (low priority, its own caffeinate), removes the clone. The Editor lane runs other jobs meanwhile."""
    if any(x.startswith("--a") for x in a.extra):     # argparse takes any prefix of --app
        print("refused: player-eval runs the snapshot its build job takes; --app is not passed through", file=sys.stderr)
        return 2
    step = f"call {SNAPSHOT_CALL}"
    if minutes_problem(a.minutes) or check_step(step)[1]:
        print(f"refused: {minutes_problem(a.minutes) or check_step(step)[1]}", file=sys.stderr)
        return 2
    sid = session()
    if not SESSION_ID.fullmatch(sid):
        print(f"refused: session id {sid!r} cannot name a ledger", file=sys.stderr)
        return 2

    def stop(sig, _frame):      # a stopped background task: the finally below still kills the run and removes the clone
        raise SystemExit(128 + sig)
    for sig in (signal.SIGTERM, signal.SIGHUP):
        signal.signal(sig, stop)
    t0 = now()
    if not wait_pressure(a, t0):    # before the build: no Editor time spent on a run that cannot start
        return NO_ROOM
    pf, lines = preflight_player()
    print("\n".join(lines), flush=True)
    if pf:
        print("player-eval: the pre-flight refused: no build, no run")
        return PREFLIGHT
    ensure()
    root = os.path.realpath(os.path.join(PROJ, "Builds", "eval", "snap"))
    # `-- --resume RUN_DIR`: a run stopped part-way goes on in its own clone (player_eval.py): no build, no snapshot.
    if any(x == "--resume" or x.startswith("--resume=") for x in a.extra):
        return run_player_lane(a, sid, None, root)
    jid = f"q{int(now() * 1000)}{os.getpid():06d}"
    queue_job({"id": jid, "label": a.label or f"player-eval {a.kind}: build + snapshot", "session": sid,
               "minutes": a.minutes, "steps": [step], "submitted": now()})
    code = None
    try:
        code = cmd_await(argparse.Namespace(id=jid, timeout=a.build_timeout))
    finally:
        if code is None or code == 124:     # left early: the build is not wanted any more
            cmd_cancel(argparse.Namespace(id=jid))
    if code:
        print(f"player-eval: build job {jid} ended {code}: no run")
        return code
    try:
        text = open(os.path.join(RESULTS, jid + ".log"), errors="replace").read()
    except OSError:
        text = ""
    # only the call's own answer: after its `$ editor.sh call` line, before the inbox's console part
    part = text.split(f"$ editor.sh {step}", 1)
    part = part[1].split("\n--- console", 1)[0] if len(part) == 2 else ""
    found = re.findall(r"^snapshot: (/.*/StarForge\.app)[ \t]*$", part, re.M)
    snap = os.path.realpath(found[0]) if len(found) == 1 else ""
    if not snap or os.path.dirname(os.path.dirname(snap)) != root or not os.path.isdir(snap):
        print(f"player-eval: build job {jid} gave no snapshot under {root} (log: {os.path.join(RESULTS, jid + '.log')})")
        return 2
    return run_player_lane(a, sid, snap, root)


def run_player_lane(a, sid, snap, root):
    """The player lane: one run at a time under player.lock; snap None for a resume (its run folder has the clone)."""
    child, lockf = None, open(PLAYER_LOCK, "a+")
    try:
        try:
            fcntl.flock(lockf, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError:
            lockf.seek(0)
            print(f"player-eval: waiting for the player lane ({lockf.read().strip() or 'held'})", flush=True)
            fcntl.flock(lockf, fcntl.LOCK_EX)
        lockf.seek(0)
        lockf.truncate()
        lockf.write(f"pid {os.getpid()} session {short(sid)} {a.kind} since {hms(now())}\n")
        lockf.flush()
        for d in glob.glob(os.path.join(root, "*")):    # snapshots of runs stopped before their turn
            try:
                if (not snap or d != os.path.dirname(snap)) and now() - os.path.getmtime(d) > KEEP:
                    shutil.rmtree(d, ignore_errors=True)
            except OSError:
                pass
        if not wait_pressure(a, now()):     # again, with its own budget: the build and the lane took time
            return NO_ROOM
        # the snapshot last: player_eval.py's parser takes the last --app
        cmd = (shlex.split(os.environ["SF_QUEUE_PLAYER_EVAL"]) if os.environ.get("SF_QUEUE_PLAYER_EVAL")
               else [sys.executable, os.path.join(TOOLS, "player_eval.py")]) + ["run", a.kind] + a.extra + (["--app", snap] if snap else [])
        print(f"player-eval: {' '.join(shlex.quote(c) for c in cmd)}", flush=True)
        child = subprocess.Popen(cmd, cwd=REPO)
        code = child.wait()
        return 128 - code if code < 0 else code     # killed by signal N: 128+N, as a shell says
    finally:
        for sig in (signal.SIGTERM, signal.SIGHUP):     # a second stop must not cut the cleanup short
            signal.signal(sig, signal.SIG_IGN)
        if child and child.poll() is None:
            child.terminate()       # player_eval.py kills its player on SIGTERM
            try:
                child.wait(30)
            except subprocess.TimeoutExpired:
                child.kill()
        if snap:
            shutil.rmtree(os.path.dirname(snap), ignore_errors=True)
        lockf.close()


def lane_holder(label):
    """The player lane's label, unless its pid is gone: then the flock is held by a process that wrote none (a
    script taking the lock by hand) and the label is a past holder's; lsof names the real one. A dead holder never
    blocks the lane: the kernel drops its flock."""
    m = re.match(r"pid (\d+)", label)
    if not m:
        return label or "busy"
    try:
        os.kill(int(m.group(1)), 0)
        return label
    except ProcessLookupError:
        pass
    except OSError:
        return label
    if os.environ.get("SF_QUEUE_FAKE_LANE_HOLDERS") is not None:
        held = os.environ["SF_QUEUE_FAKE_LANE_HOLDERS"].split()
    else:
        try:
            held = [p for p in subprocess.run(["lsof", "-t", PLAYER_LOCK], capture_output=True, text=True,
                                              timeout=10).stdout.split() if p != str(os.getpid())]   # status opened it too
        except (OSError, subprocess.SubprocessError):
            held = []
    return (f"held by pid {', '.join(held) or '?'}, which wrote no label (the label is a past holder's, "
            f"pid {m.group(1)}, gone: {label})")


def cmd_status(a):
    hb = heartbeat()
    if pausing().paused():
        print(f"testing is {pausing().paused()} (the user's: `queue.py resume` ends it)")
    if runner_live():
        print(f"runner: up (pid {hb[0]})")
    else:
        print("runner: down" + (f" (last heartbeat {hb[1]:.0f} s ago)" if hb else ""))
    try:
        why = open(WAITING).read().strip()
        if why and runner_live():
            print(f"runner waiting: {why}")
    except OSError:
        pass
    o = lock_live("EDITOR_OWNER")
    if o:
        exp = int(o[1]) if len(o) > 1 and o[1].isdigit() else None
        print(f"window: session {short(o[0])}" + (f" until {hms(exp)}" if exp else "") + (f" ({' '.join(o[2:])})" if len(o) > 2 else ""))
    r = read_json(RUNNING)
    eta = 0.0
    if isinstance(r, dict) and not job_problem(r):
        st = r.get("step")
        st = st if isinstance(st, int) and not isinstance(st, bool) else 0
        el = now() - (finite(r.get("started")) or now())
        eta += max(0.0, r["minutes"] * 60 - el)
        what = ("applying its staged files" if st < 0 or not r["steps"] else
                f"step {min(st, len(r['steps']) - 1) + 1}/{len(r['steps'])} `{r['steps'][min(st, len(r['steps']) - 1)]}`")
        print(f"running: {r['id']} '{r['label']}' ({short(r['session'])}) {what}, {el:.0f} s in, est {r['minutes']:.0f} min")
    jobs = pending_jobs()
    for j in jobs:
        kind = (f"window {j['window']:g} min" if "window" in j else f"est {j['minutes']:.0f} min"
                + (f", {len(j.get('files', [])) + len(j.get('delete', []))} staged" if j.get("files") or j.get("delete") else ""))
        print(f"waiting: {j['id']} '{j['label']}' ({short(j['session'])}) {kind}, queued "
              f"{now() - j['submitted']:.0f} s ago, starts in ~{eta / 60:.0f} min")
        eta += j["minutes"] * 60
    try:
        bad = len([n for n in os.listdir(PENDING) if n.endswith(".json")]) - len(jobs)
    except OSError:
        bad = 0
    if bad > 0:
        print(f"{bad} invalid job file(s) waiting: the runner refuses them")
    try:
        with open(PLAYER_LOCK) as f:
            try:
                fcntl.flock(f, fcntl.LOCK_SH | fcntl.LOCK_NB)
            except BlockingIOError:
                print(f"player lane: {lane_holder(f.read().strip())}")
    except OSError:
        pass
    if not r and not jobs:
        print("queue empty")
    return 0


def cmd_cancel(a):
    if not JOB_ID.fullmatch(a.id):
        print(f"cancel: '{a.id}' is not a job id", file=sys.stderr)
        return 2
    sid = session()
    p = os.path.join(PENDING, a.id + ".json")
    j = read_json(p)
    if isinstance(j, dict) and not job_problem(j, a.id):
        if j["session"] != sid:
            print(f"refused: job {a.id} belongs to session {short(j['session'])}", file=sys.stderr)
            return 2
        if remove(p):
            ensure()
            write_result(j, STOPPED, "cancelled before it ran", None, now())
            shutil.rmtree(os.path.join(STAGED, a.id), ignore_errors=True)
            print(f"{a.id} cancelled")
            return 0
        # the runner took it this instant: cancel it as a running job below
    r = read_json(RUNNING)
    if isinstance(r, dict) and r.get("id") == a.id:
        if r.get("session") != sid:
            print(f"refused: job {a.id} belongs to session {short(r.get('session'))}", file=sys.stderr)
            return 2
        ensure()
        open(os.path.join(CANCEL, a.id), "w").close()
        print(f"{a.id}: cancel requested; the runner ends it after its current step and stops its play mode")
        return 0
    print(f"no waiting or running job {a.id}")
    return 3


def cmd_stats(a):
    day = a.day or time.strftime("%Y-%m-%d")
    rows = []
    try:
        for line in open(LOG):
            f = line.rstrip("\n").split("\t")
            try:
                if len(f) >= 7 and time.strftime("%Y-%m-%d", time.localtime(float(f[6]))) == day:
                    rows.append((f[0], f[1], f[2], int(f[3]), float(f[4]), float(f[5]), float(f[6])))
            except ValueError:
                continue
    except OSError:
        pass
    ran = sorted((r for r in rows if r[5] > 0), key=lambda r: r[5])
    if not ran:
        print(f"{day}: no job ran ({len(rows)} not run: cancelled or refused)")
        return 0
    busy = sum(r[6] - r[5] for r in ran)
    span = ran[-1][6] - ran[0][5]
    waits = [r[5] - r[4] for r in ran]
    gaps, prev = [], None
    for r in ran:   # Editor idle while this job was already waiting
        gaps.append(max(0.0, r[5] - max(r[4], prev if prev else r[4])))
        prev = r[6]
    ok = sum(1 for r in ran if r[3] == 0)
    print(f"{day}: {len(ran)} jobs ran ({ok} ok, {len(ran) - ok} failed), {len(rows) - len(ran)} not run (cancelled or refused)")
    print(f"Editor busy with jobs {busy / 60:.1f} min of a {span / 60:.1f} min span ({100 * busy / max(span, 1):.0f}%)")
    print(f"wait from submit to start: avg {sum(waits) / len(waits):.0f} s, max {max(waits):.0f} s")
    print(f"Editor idle while a job waited: {sum(gaps):.0f} s in all, largest gap {max(gaps):.0f} s")
    return 0


# ---------------------------------------------------------------- runner
def lock_live(name):
    """Fields of a live Temp lock file (same rules as .claude/hooks/editor_lock.py), else None."""
    try:
        f = open(os.path.join(TEMP, name)).read().split()
    except OSError:
        return None
    exp = None
    if name == "EDITOR_OWNER" and len(f) >= 2 and f[1].isdigit():
        exp = int(f[1])
    elif name == "QUIET" and "until" in f:
        i = f.index("until")
        if i + 1 < len(f) and f[i + 1].isdigit():
            exp = int(f[i + 1])
    return f if (exp is None or exp > now()) else None


def newest_script():
    newest = 0.0
    for d, dirs, files in os.walk(os.path.join(PROJ, "Assets")):
        for n in files:
            if n.endswith(".cs"):
                try:
                    newest = max(newest, os.stat(os.path.join(d, n)).st_mtime)
                except OSError:
                    pass
    return newest


def statics_dirty(text):
    """What a BugTrials.Statics answer shows left on, '' when clean, None when unreadable."""
    m = {k: re.search(p, text) for k, p in (("suspended", r"Commander\.Suspended=(\w+)"), ("sticky", r"Unit\.StickyTargets=(\w+)"),
                                             ("scale", r"timeScale=([\d.]+)"), ("trials", r"trials running (\d+)"),
                                             ("playing", r"playing=(\w+)"))}
    if not all(m.values()):
        return None
    bad = []
    if m["suspended"].group(1) == "True":
        bad.append("Commander.Suspended")
    if m["sticky"].group(1) == "True":
        bad.append("Unit.StickyTargets")
    if float(m["scale"].group(1)) != 1.0:
        bad.append(f"timeScale {m['scale'].group(1)}")
    if int(m["trials"].group(1)) > 0:
        bad.append(f"{m['trials'].group(1)} trials running")
    if m["playing"].group(1) == "True":
        bad.append("still playing")
    night = re.search(r"night force=(-?\d+)", text)
    if night and night.group(1) != "-1":
        bad.append(f"NightRules.Force {night.group(1)}")
    # The eval step pin (optional fields: an older BugTrials prints none). Unset captureDeltaTime prints exactly "0".
    cap = re.search(r"captureDeltaTime=(\S+)", text)
    if cap and cap.group(1) != "0":
        bad.append(f"captureDeltaTime {cap.group(1)}")
    if re.search(r"AIEvalRunner\.HoldUnpinned=True", text):
        bad.append("AIEvalRunner.HoldUnpinned")
    rep = re.search(r"GameWorld\.Repeatable=(\d+)", text)
    if rep and rep.group(1) != "0":
        bad.append(f"GameWorld.Repeatable {rep.group(1)}")
    return ", ".join(bad)


def match_settings(text):
    """The match settings a Statics answer says are in force now (its `match settings: ... now: ...` part), as a
    dict of what the user's next match would get, or None. The seed counts only while it is fixed."""
    m = re.search(r"now: spectate (\w+), fixedSeed (\w+), seed (-?\d+), mapSeed (-?\d+)", text)
    if not m:
        return None
    s = {"spectate": m.group(1), "fixedSeed": m.group(2), "mapSeed": m.group(4)}
    if m.group(2) == "True":
        s["seed"] = m.group(3)
    layout = re.search(r"now: spectate[^;]*?, layout (\w+)", text)   # an older AgentInbox names none
    if layout:
        s["mapLayout"] = layout.group(1)
    return s


class Runner:
    def __init__(self, max_jobs, idle_exit, wait_lock=0.0):
        self.max_jobs, self.idle_exit, self.wait_lock = max_jobs, idle_exit, wait_lock
        self.stopping = threading.Event()
        self.beater = None
        self.left = False           # idle exit done: HEARTBEAT and WAITING may be a successor's now
        self.marking, self.mark_t0, self.mark_beat = None, 0.0, 0.0
        self.mark_lock = threading.Lock()

    def ed(self, argv, timeout, on_start=None):
        """One editor.sh command: (exit code, output); OVER when it ran out of time. Any way out but its own end
        kills its process group."""
        try:
            p = subprocess.Popen(EDITOR + argv, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, cwd=REPO,
                                 start_new_session=True, errors="replace")
        except OSError as e:
            return 127, f"[queue] cannot start the Editor command: {e}"
        try:
            if on_start:
                on_start(p.pid)
            out, _ = p.communicate(timeout=max(1.0, timeout))
            return p.returncode, out or ""
        except subprocess.TimeoutExpired:
            self.kill_group(p)
            try:
                out, _ = p.communicate(timeout=5)
            except (subprocess.TimeoutExpired, ValueError, OSError):
                out = ""
            return OVER, (out or "") + f"\n[queue] step stopped after {timeout:.0f} s (the job's time budget)"
        except BaseException:
            self.kill_group(p)   # Ctrl-C, SIGTERM, SIGHUP: the step must not outlive the runner
            raise

    @staticmethod
    def kill_group(p):
        for sig, wait in ((signal.SIGTERM, 3), (signal.SIGKILL, 3)):
            try:
                os.killpg(p.pid, sig)   # the group outlives its leader while members (caffeinate -w) remain
            except OSError:
                break
            try:
                p.wait(timeout=wait)
            except subprocess.TimeoutExpired:
                continue
            try:
                os.killpg(p.pid, sig)
            except OSError:
                pass
            break
        # editor.sh names its inbox command <ns>_<its pid>.cmd: one cut off mid-send must not run later
        for f in glob.glob(os.path.join(INBOX, f"*_{p.pid}.cmd")):
            remove(f)

    @staticmethod
    def kill_orphan(pgid):
        """A step a hard-killed runner left (its own session outlives the runner): end its process group if a member
        is still an Editor command, the leader or not (a leader gone before its children leaves them in the group;
        a group id is not reused while any member lives, and an Editor command in it says it is still ours).
        True when one was ended."""
        try:
            out = subprocess.run(["ps", "-A", "-o", "pid=,pgid=,command="], capture_output=True, text=True,
                                 timeout=5).stdout
        except (OSError, subprocess.SubprocessError):
            return False
        name = os.path.basename(EDITOR[-1])
        members = [f[2] if len(f) > 2 else "" for f in (l.split(None, 2) for l in out.splitlines())
                   if len(f) >= 2 and f[1] == str(pgid)]
        if not any(name in c for c in members):
            return False
        ended = False
        for sig in (signal.SIGTERM, signal.SIGKILL):
            try:
                os.killpg(pgid, sig)
                ended = True
            except OSError:
                break
            t = now()
            while now() - t < 3:
                try:
                    os.killpg(pgid, 0)      # any member left, not just the leader
                except OSError:
                    break
                time.sleep(0.1)
            else:
                continue
            break
        for f in glob.glob(os.path.join(INBOX, f"*_{pgid}.cmd")):
            remove(f)
        return ended

    @staticmethod
    def keep_awake():
        """caffeinate for the job's length (the Mac must not sleep under a run); it also ends with the runner."""
        if os.environ.get("SF_QUEUE_NO_CAFFEINATE") or not shutil.which("caffeinate"):
            return None
        try:
            return subprocess.Popen(["caffeinate", "-dims", "-w", str(os.getpid())], stdout=subprocess.DEVNULL,
                                    stderr=subprocess.DEVNULL)
        except OSError:
            return None

    def state(self):
        """{'playing': bool, 'compiling': bool}, or the reason the Editor does not answer."""
        c, out = self.ed(["state"], 90)
        m1, m2 = re.search(r"playing=(\w+)", out), re.search(r"compiling=(\w+)", out)
        if c != 0 or not m1:
            return (out.strip().splitlines() or ["no answer"])[0]
        return {"playing": m1.group(1) == "True", "compiling": bool(m2) and m2.group(1) == "True"}

    def until_stopped(self, secs):
        t = now()
        while True:
            st = self.state()
            if isinstance(st, dict) and not st["playing"]:
                return True
            if now() - t > secs:
                return False
            time.sleep(0.5)

    def playing_now(self):
        """In play mode, looked at twice 1 s apart: a `call` or `menu` enters it a frame or more after it answers,
        and `state` reads isPlaying, not a play about to start."""
        for i in range(2):
            st = self.state()
            if isinstance(st, dict) and st["playing"]:
                return True
            if i == 0:
                time.sleep(1.0)
        return False

    def end_play(self, log):
        """A play mode on at a job's end is the job's (blocked() saw it off at the start; `call`/`menu` can enter
        one too): wait out an exit already under way (the inbox's stop answers at once), else stop it. True when
        the runner had to stop it (the job's result says so: a run it started without a `wait` was cut short)."""
        if not self.playing_now():
            return False
        if self.until_stopped(5):
            return False
        c, out = self.ed(["stop"], 120)
        log.write(f"$ editor.sh stop   (runner: the job left play mode on)\n{out.rstrip()}\n")
        if not self.until_stopped(60):
            log.write("[queue] warning: still in play mode 60 s after the stop\n")
        return True

    def blocked(self):
        """Why the next job must not start now, or None. Cheap checks first: `state` asks the Editor."""
        if pausing().paused():
            return f"testing is {pausing().paused()} (`queue.py resume`)"
        if pausing().measuring(soon=True):
            return f"a cost check has the Mac to itself for about a minute ({pausing().measuring(soon=True)})"
        if lock_live("QUIET"):
            return "quiet window (Temp/QUIET)"
        o = lock_live("EDITOR_OWNER")
        if o and o[0] != "queue-runner":
            return f"Editor window of session {short(o[0])} (Temp/EDITOR_OWNER{': ' + ' '.join(o[2:]) if len(o) > 2 else ''})"
        if not os.environ.get("SF_QUEUE_NO_RAM_GUARD"):
            try:
                lvl = int(subprocess.run(["sysctl", "-n", "kern.memorystatus_vm_pressure_level"], capture_output=True,
                                         text=True, timeout=5).stdout.strip() or 1)
                if lvl >= 4:
                    return "memory pressure critical"
            except (OSError, ValueError, subprocess.SubprocessError):
                pass
        age = now() - newest_script()
        if age < float(os.environ.get("SF_QUEUE_SCRIPT_QUIET") or 10):
            return f"a script under Assets/ changed {age:.0f} s ago (a write may still be under way)"
        st = self.state()
        if isinstance(st, str):
            return f"Editor: {st}"
        if st["playing"]:
            return ("the Editor is in play mode the runner did not start: never stop the user's own play or a "
                    "window holder's; only one you left on yourself (`Tools/editor.sh stop` passes the hook while no "
                    "job runs)")
        if st["compiling"]:
            return "the Editor is compiling"
        return None

    def check_statics(self, log, when):
        """(what is left on or None, the match settings in force or None)."""
        c, out = self.ed(STATICS, 60)
        dirty = statics_dirty(out) if c == 0 else None
        line = next((l for l in out.splitlines() if "Commander.Suspended" in l), out.strip()[:300])
        log.write(f"[queue] statics {when}: {line}\n")
        return dirty, (match_settings(out) if c == 0 else None)

    def note_step(self, job, pid):
        job["pgid"] = pid       # a runner killed outright leaves this step running: the next one ends it
        write_json(RUNNING, job)

    def run_job(self, job):
        """The job's exit code, or None when a window opened as it was taken (it stays queued)."""
        t0 = now()
        head, files0 = snapshot()
        job.update(started=t0, step=0, tree=tree_id(head, files0))
        write_json(RUNNING, job)
        gap = os.environ.get("SF_QUEUE_SELFTEST_GAP")
        if gap == job["label"] and not os.path.exists(os.path.join(QDIR, "gap.done")):
            open(os.path.join(QDIR, "gap.done"), "w").close()       # selftest: a window opens in the gap, once
            own("sessGap", 0.2, "selftest gap")
        # a window granted between blocked() and running.json passed the hook as its owner's: give way to it
        # (or a cost check that saw no job, because it looked before running.json was there)
        o = lock_live("EDITOR_OWNER")
        if lock_live("QUIET") or (o and o[0] != "queue-runner") or pausing().measuring(soon=True):
            remove(RUNNING)
            return None
        if not remove(os.path.join(PENDING, job["id"] + ".json")):
            remove(RUNNING)     # cancelled the same instant: `cancel` wrote its result
            return STOPPED
        if "window" in job:
            return self.grant_window(job, t0)
        caff = self.keep_awake()
        try:
            code, note = self.run_steps(job, t0)
        finally:
            if caff:
                caff.terminate()
        job.pop("pgid", None)
        mine = {d for f in job.get("files", []) + job.get("delete", []) for d in (f["dest"], f["dest"] + ".meta")}
        ch = changed_between(files0, snapshot()[1])
        job["changed"] = None if ch is None else [p for p in ch if p not in mine or not job.get("applied")]  # claimed
        write_result(job, code, note, t0, now())
        remove(RUNNING)
        remove(os.path.join(CANCEL, job["id"]))
        shutil.rmtree(os.path.join(STAGED, job["id"]), ignore_errors=True)
        return code

    def grant_window(self, job, t0):
        """A window job's turn: Temp/EDITOR_OWNER names its session; blocked() then holds the queue until it is
        released or runs out. None (back in the queue) when someone took the Editor this instant."""
        ok, info = own(job["session"], job["window"], f"queue-window {job['id']}")
        if not ok:
            write_json(os.path.join(PENDING, job["id"] + ".json"), job)
            remove(RUNNING)
            return None
        note = (f"window open until {hms(info)} ({job['window']:g} min): drive Tools/editor.sh directly, then "
                f"`python3 Tools/queue.py release`")
        with open(os.path.join(RESULTS, job["id"] + ".log"), "w") as log:
            log.write(f"[queue] {job['id']} '{job['label']}' from {short(job['session'])}: {note}\n")
        write_result(job, 0, note, t0, now())
        remove(RUNNING)
        return 0

    # ------------------------------------------------ the ledger: whose files the runner writes
    def mark(self, what):
        """While the runner may write tracked files (staged files, compile, call, menu, refresh), it shows in the
        ledger as a call in progress: a peer's Bash call meanwhile then claims what changed only weakly
        (session_ledger.overlapped), instead of strongly taking the runner's writes as its own."""
        with self.mark_lock:    # the beat thread refreshes the mark: never a write after unmark() removed it
            try:
                os.makedirs(os.path.join(LEDGER, "pre"), exist_ok=True)
                self.marking = os.path.join(LEDGER, "pre", f"queue-runner-{os.getpid()}.json")
                self.mark_t0 = self.mark_beat = now()
                write_json(self.marking, {"t": now(), "cmd": f"queue runner: {what}", "m": {}})
            except OSError:
                self.marking = None

    def unmark(self):
        with self.mark_lock:
            p, self.marking = self.marking, None
            if not p:
                return
            try:
                with open(os.path.join(LEDGER, "calls.jsonl"), "a") as f:
                    f.write(json.dumps({"sid": "queue-runner", "start": self.mark_t0, "end": now()}) + "\n")
            except OSError:
                pass
            remove(p)

    def refresh_mark(self):
        """overlapped() counts an open call only for 600 s after its start: a long step is shown as started anew."""
        with self.mark_lock:
            p = self.marking
            if p and now() - self.mark_beat > 60:
                self.mark_beat = now()
                try:
                    write_json(p, {"t": now(), "cmd": "queue runner: a long step", "m": {}})
                except OSError:
                    pass

    def claim(self, job, log):
        """The applied files go into the submitting session's ledger as its own writes (session_commit.py commits
        them whole while untouched; a peer's strong claim on the same file makes it refuse, as for any Write). Also
        the .meta Unity gave a new script, and deletions as Writes marked deleted: both beat a peer's weak claim
        (a Bash call that overlapped the apply), which a plain Bash record would not."""
        recs = []
        for x in job.get("files", []):
            recs.append({"tool": "Write", "path": x["dest"], "sha": x["sha"]})
            meta = os.path.join(PROJ, x["dest"] + ".meta")
            if x["base"] is None and os.path.isfile(meta):
                recs.append({"tool": "Write", "path": x["dest"] + ".meta", "sha": sha_of(meta)})
        for x in job.get("delete", []):
            for d in (x["dest"], x["dest"] + ".meta"):
                recs.append({"tool": "Write", "path": d, "sha": None, "deleted": True})
        try:
            os.makedirs(LEDGER, exist_ok=True)
            with open(os.path.join(LEDGER, f"{job['session']}.jsonl"), "a", encoding="utf-8") as f:
                for r in recs:
                    f.write(json.dumps(dict(r, via=f"queue {job['id']}", ts=now())) + "\n")
        except OSError as e:
            log.write(f"[queue] warning: the ledger claim failed ({e!r}): commit them with --take\n")

    class Raced(Exception):
        """A target changed between its compare-and-swap and its write."""

    # ------------------------------------------------ staged files
    def apply(self, job, log, deadline):
        """Compare-and-swap the staged files in, compile, claim: (code, note). Nothing broken stays in Assets/: a
        failed Editor compile, a runner error or a stop puts the old files back."""
        files, dels = job.get("files", []), job.get("delete", [])
        sdir = os.path.join(STAGED, job["id"])
        job["step"] = -1
        write_json(RUNNING, job)

        def stale(x):
            return (f"rebase: {x['dest']} changed since it was staged (stage it again on top of the file as it is "
                    f"now); nothing was applied")
        for x in files + dels:          # cheap first look: no offline compile for a job that cannot apply
            if sha_of(os.path.join(PROJ, x["dest"])) != x["base"]:
                return STALE, stale(x)
        datas = []
        for i, x in enumerate(files):
            try:
                with open(os.path.join(sdir, f"{i}.cs"), "rb") as f:
                    data = f.read()
            except OSError as e:
                return REFUSED, f"the staged copy of {x['dest']} is gone ({e.strerror or e})"
            if hashlib.sha256(data).hexdigest() != x["sha"]:
                return REFUSED, f"the staged copy of {x['dest']} is not what was submitted"
            datas.append(data)
        if cs_state() != job.get("cs_state"):
            t = now()
            ok, out = offline_check(files, dels, sdir)
            log.write(f"[queue] scripts changed since submit: compiled offline again ({now() - t:.0f} s): "
                      f"{'ok' if ok else 'FAILED'}\n" + ("" if ok else out + "\n"))
            if not ok:
                return BROKEN, "the staged files do not compile against the tree as it is now; nothing was applied"
        # the compare-and-swap proper, after the offline compile (seconds a peer may write in): what is replaced is
        # read once, checked against the sha it was staged on and kept on disk first, so a runner killed outright from
        # here on leaves recover() the means to put it back (backup.json + old_<n>/meta_<n> in the job's folder)
        backup = []
        for n, x in enumerate(files + dels):
            p, gone = os.path.join(PROJ, x["dest"]), n >= len(files)
            try:
                old = open(p, "rb").read() if os.path.lexists(p) else None
                meta = open(p + ".meta", "rb").read() if (gone and os.path.exists(p + ".meta")) else None
            except OSError:
                return STALE, stale(x)
            if (None if old is None else hashlib.sha256(old).hexdigest()) != x["base"]:
                return STALE, stale(x)
            if old is not None:
                put(os.path.join(sdir, f"old_{n}"), old)
            if meta is not None:
                put(os.path.join(sdir, f"meta_{n}"), meta)
            backup.append({"dest": x["dest"], "sha": None if gone else x["sha"], "old": old, "meta": meta,
                           "had_meta": os.path.exists(p + ".meta"), "done": False})

        def save_backup():
            write_json(os.path.join(sdir, "backup.json"), [dict(b, old=f"old_{n}" if b["old"] is not None else None,
                                                                 meta=f"meta_{n}" if b["meta"] is not None else None)
                                                           for n, b in enumerate(backup)])
        save_backup()

        def start_write(n):
            # marked before the write, saved where recover() reads it: restore() then touches only entries this job
            # may have written (a target a peer deleted or wrote meanwhile is never "put back" over the peer)
            backup[n]["done"] = True
            save_backup()
        self.mark(f"apply {job['id']}")
        restored = False
        try:
            race = os.environ.get("SF_QUEUE_SELFTEST_RACE", "").split("=", 1)
            if race[0] == job["label"] and len(race) == 2:     # selftest: a peer writes between the CAS and the put
                open(os.path.join(PROJ, files[-1]["dest"]), "w").write(race[1])
            for n, (x, data) in enumerate(zip(files, datas)):
                p = os.path.join(PROJ, x["dest"])
                if sha_of(p) != x["base"]:          # the last look, microseconds before the write
                    raise self.Raced(x)
                start_write(n)
                put(p, data)
            for n, x in enumerate(dels, len(files)):
                p = os.path.join(PROJ, x["dest"])
                if sha_of(p) != x["base"]:
                    raise self.Raced(x)
                start_write(n)
                os.remove(p)
                remove(p + ".meta")
            log.write(f"[queue] {applied(files, dels)}: " + ", ".join(x["dest"] for x in files + dels)
                      + "\n$ editor.sh compile   (runner: the staged files)\n")
            log.flush()
            ts = now()
            c, out = self.ed(["compile"], min(600.0, max(60.0, deadline - now())),
                             on_start=lambda pid: self.note_step(job, pid))
            job.pop("pgid", None)
            log.write(out.rstrip() + f"\n[queue] exit {c}, {now() - ts:.1f} s\n")
            if c != 0:
                kept, restored = self.restore(backup, log), True
                c2, out2 = self.ed(["compile"], 600)
                log.write(f"$ editor.sh compile   (runner: the old files back)\n{out2.rstrip()}\n[queue] exit {c2}\n")
                return c, (f"the staged files did not compile in the Editor (exit {c}); the old files are back"
                           + (f" except {', '.join(kept)} (changed meanwhile)" if kept else "")
                           + f", compile after that: {'ok' if c2 == 0 else f'exit {c2}'}")
        except self.Raced as e:
            self.restore(backup, log)       # only what this job wrote: a raced target is left as the peer made it
            restored = True
            return STALE, stale(e.args[0])
        except BaseException:
            if not restored:
                self.restore(backup, log)
            raise
        finally:
            self.unmark()
        remove(os.path.join(sdir, "backup.json"))   # done: nothing for recover() to put back (killed between this
        self.claim(job, log)                        # and the claim: applied but unclaimed, shown by session_commit)
        job["applied"] = True
        return 0, applied(files, dels)

    @staticmethod
    def restore(backup, log):
        """Put back what apply() replaced, only where it started a write and that write is still there (entries: dest,
        sha of the staged copy or None for a deletion, old bytes or None for a new file, had_meta, meta bytes, done).
        The paths it could not restore."""
        kept = []
        for b in backup:
            if not b.get("done", True):
                continue                            # never written: whatever is there now is not this job's
            p = os.path.join(PROJ, b["dest"])
            try:
                if b["sha"] is not None:
                    if sha_of(p) != b["sha"]:
                        kept.append(b["dest"])
                        continue
                    if b["old"] is None:
                        os.remove(p)
                        if not b["had_meta"]:
                            remove(p + ".meta")     # Unity gave the new script one meanwhile
                    else:
                        put(p, b["old"])
                elif not os.path.exists(p):         # a deleted one
                    put(p, b["old"])
                    if b["meta"] is not None and not os.path.exists(p + ".meta"):
                        put(p + ".meta", b["meta"])
                else:
                    kept.append(b["dest"])
            except OSError as e:
                kept.append(f"{b['dest']} ({e.strerror or e})")
        log.write("[queue] restored the files the job replaced" + (f"; not restored: {', '.join(kept)}" if kept else "") + "\n")
        return kept

    def restore_left(self, jid):
        """recover(): a runner killed outright mid-apply left staged files in Assets/, claimed by no one. Put back
        what its backup.json lists, then compile so the Editor runs the tree as it is. A note, or ''."""
        sdir = os.path.join(STAGED, jid)
        entries = read_json(os.path.join(sdir, "backup.json"))
        if not isinstance(entries, list):
            return ""
        backup = []
        for e in entries:
            if not (isinstance(e, dict) and not target_problem(e.get("dest")) and isinstance(e.get("had_meta"), bool)
                    and isinstance(e.get("done"), bool) and (e.get("sha") is None or isinstance(e.get("sha"), str))):
                return "; its backup.json is malformed: check its staged files by hand"
            try:
                old = open(os.path.join(sdir, e["old"]), "rb").read() if isinstance(e.get("old"), str) and "/" not in e["old"] else None
                meta = open(os.path.join(sdir, e["meta"]), "rb").read() if isinstance(e.get("meta"), str) and "/" not in e["meta"] else None
            except OSError:
                return "; its backup files are gone: check its staged files by hand"
            if e["sha"] is None and old is None:
                return "; its backup.json is malformed: check its staged files by hand"
            backup.append(dict(e, old=old, meta=meta))

        class Sink:
            def write(self, _):
                pass
        kept = self.restore(backup, Sink())
        remove(os.path.join(sdir, "backup.json"))
        note = f"; its staged files were put back" + (f" except {', '.join(kept)}" if kept else "")
        o, st = lock_live("EDITOR_OWNER"), self.state()
        if lock_live("QUIET") or (o and o[0] != "queue-runner") or not isinstance(st, dict) or st["playing"]:
            # not now: the inbox refreshes on the change itself once the Editor is free (a play holds the reload)
            return note + " (compile left to the Editor: it is busy or someone else's now)"
        c, _ = self.ed(["compile"], 600)
        return note + f" (compile after: {'ok' if c == 0 else f'exit {c}'})"

    def run_steps(self, job, t0):
        code, notes = 0, []
        with open(os.path.join(RESULTS, job["id"] + ".log"), "w") as log:
            log.write(f"[queue] {job['id']} '{job['label']}' from {short(job['session'])}, tree {job['tree']}, started {hms(t0)}\n")
            before, set0 = self.check_statics(log, "before")
            deadline = t0 + max(300.0, job["minutes"] * 120.0)
            if job.get("files") or job.get("delete"):
                code, note = self.apply(job, log, deadline)
                notes.append(note)
            for i, step in enumerate(job["steps"] if code == 0 else []):
                if os.path.exists(os.path.join(CANCEL, job["id"])):
                    code = STOPPED
                    notes.append(f"cancelled before step {i + 1}")
                    break
                argv, err = check_step(step)    # job_problem passed; this is the last look before it runs
                if err:
                    code = REFUSED
                    notes.append(f"refused: {err}")
                    break
                job["step"] = i
                write_json(RUNNING, job)
                left = deadline - now()
                if left <= 0:
                    code = OVER
                    notes.append(f"over its time budget before step {i + 1}")
                    break
                log.write(f"$ editor.sh {step}\n")
                log.flush()
                ts = now()
                if argv[0] in ("call", "wait", "menu", "compile", "refresh"):   # may write tracked files (`wait` calls
                    self.mark(step)                                             # the trial's report; an eval writes none)
                try:
                    c, out = self.ed(argv, left, on_start=lambda pid: self.note_step(job, pid))
                finally:
                    self.unmark()
                job.pop("pgid", None)   # ended: a pid reused later is someone else's
                write_json(RUNNING, job)
                log.write(out.rstrip() + f"\n[queue] exit {c}, {now() - ts:.1f} s\n")
                log.flush()
                if c != 0:
                    code = c
                    notes.append(f"step {i + 1} `{step}` " + ("over the job's time budget" if c == OVER else f"exit {c}"))
                    break
            if job["label"] in os.environ.get("SF_QUEUE_SELFTEST_CRASH", "").split(","):
                raise RuntimeError("selftest: a runner error mid-job")
            if self.end_play(log):
                notes.append("the runner stopped the play mode the job left on")
            after, set1 = self.check_statics(log, "after")
            dirt = []
            was = set(before.split(", ")) if before else set()
            new = [x for x in (after or "").split(", ") if x and x not in was]
            if new:
                dirt.append(", ".join(new))
            if was and after:
                log.write(f"[queue] warning: statics already dirty before the job: {before}\n")
            if set0 and set1 and set0 != set1:
                dirt.append("match settings " + ", ".join(f"{k} {set0.get(k, '-')} -> {set1.get(k, '-')}"
                                                          for k in sorted(set(set0) | set(set1)) if set0.get(k) != set1.get(k)))
            if dirt and code == 0:
                code = DIRTY
                notes.insert(0, f"left statics dirty: {'; '.join(dirt)} (clear what you set)")
            elif dirt:
                log.write(f"[queue] warning: statics dirty after the job: {'; '.join(dirt)}\n")
        return code, "; ".join(notes)

    def after_crash(self, job, e):
        """A runner error mid-job: the job's play is stopped and its result recorded (70); the runner goes on."""
        tb = traceback.format_exc()
        note = f"runner error: {e!r}"

        def attempt(fn):    # each part on its own: a failing disk or tty must not end the runner here
            try:
                return fn()
            except Exception:
                return None
        attempt(lambda: os.remove(os.path.join(PENDING, job["id"] + ".json")))   # first: an error before it was taken must not loop
        attempt(lambda: print(f"{hms(now())} runner error in {job['id']}: {e!r}\n{tb}", end=""))

        class Sink:     # end_play's log when the job's log cannot be opened
            def write(self, _):
                pass
        log = attempt(lambda: open(os.path.join(RESULTS, job["id"] + ".log"), "a"))
        try:
            attempt(lambda: (log or Sink()).write(f"[queue] {note}\n{tb}"))
            if attempt(lambda: self.end_play(log or Sink())):
                note += "; the runner stopped the play mode the job left on"
        finally:
            if log:
                attempt(log.close)
        stub = {k: job[k] for k in ("id", "label", "session", "minutes", "steps", "submitted") if k in job}
        stub["tree"] = str(job.get("tree", ""))
        attempt(lambda: write_result(stub, CRASH, note, job.get("started"), now()))
        attempt(lambda: os.remove(RUNNING))
        attempt(lambda: os.remove(os.path.join(CANCEL, job["id"])))
        return CRASH

    def recover(self, prev):
        """A job a dead runner left: stop the play mode it left on only if the runner died just now (hours later
        the play may be the user's own), and record the job as 75."""
        r = read_json(RUNNING)
        if r is not None:
            note = "the runner died mid-job (found at the next runner's start)"
            pg = r.get("pgid") if isinstance(r, dict) else None
            if isinstance(pg, int) and not isinstance(pg, bool) and 1 < pg < 10 ** 7 and self.kill_orphan(pg):
                note += "; its step was still running and was ended"
            recent = prev is not None and prev[1] < RECENT
            if recent:
                st = self.state()
                if isinstance(st, dict) and st["playing"]:
                    self.ed(["stop"], 120)
                    self.until_stopped(60)
                    note += "; the play mode it left on was stopped"
            else:
                note += "; a play mode it may have left on was not touched (stop it by hand if it is the job's)"
            stub = stub_from(r)
            if stub:
                note += self.restore_left(stub["id"])
                ended = now() - prev[1] if prev else now()     # the last beat, not this start
                write_result(stub, DIED, note, finite(r.get("started")), ended)
                print(f"{hms(now())} recovered {stub['id']} '{stub['label']}' (exit 75)")
                remove(RUNNING)
            else:
                self.quarantine_running("names no job")
        for d in (RESULTS, CANCEL, BAD, STAGED):
            for n in os.listdir(d):
                p = os.path.join(d, n)
                try:
                    if now() - os.stat(p).st_mtime > KEEP and not (d == STAGED and os.path.exists(os.path.join(PENDING, n + ".json"))):
                        shutil.rmtree(p) if os.path.isdir(p) and not os.path.islink(p) else os.remove(p)
                except OSError:
                    pass
        for p in glob.glob(os.path.join(LEDGER, "pre", "queue-runner-*.json")):    # a dead runner's open mark
            try:
                os.kill(int(os.path.basename(p)[13:-5]), 0)
            except (OSError, ValueError):
                remove(p)

    @staticmethod
    def quarantine_running(why):
        try:
            os.replace(RUNNING, os.path.join(BAD, f"running.{int(now())}.json"))
            print(f"{hms(now())} moved running.json to bad/: {why}")
        except OSError:
            remove(RUNNING)

    def beat(self):
        while not self.stopping.wait(2.0):
            try:
                try:
                    self.write_beat()
                except OSError:
                    ensure()
                    self.write_beat()
            except Exception:       # a dead beat thread makes await report every running job as 75
                pass
            try:
                self.refresh_mark()
            except Exception:
                pass

    def start_beat(self):
        self.stopping = threading.Event()
        self.write_beat()
        self.beater = threading.Thread(target=self.beat, daemon=True)
        self.beater.start()

    def stop_beat(self):
        self.stopping.set()
        if self.beater:
            self.beater.join(10)    # a write under way must land before the file is removed

    @staticmethod
    def take_lock(lockf, wait):
        t = now()
        while True:
            try:
                fcntl.flock(lockf, fcntl.LOCK_EX | fcntl.LOCK_NB)
                return True
            except OSError:
                if now() - t >= wait:
                    return False
                time.sleep(0.2)

    def leave(self, lockf):
        """Idle exit without stranding a job: stop beating and let go of the lock FIRST, then look at pending/ once
        more. A `submit` writes its job before it looks for a beat, so either it saw this runner's beat (and this
        look finds its job) or it saw none and started a runner (which takes the lock). True = really leaving."""
        self.stop_beat()
        remove(HEARTBEAT)
        self.set_waiting(None)
        mark = os.environ.get("SF_QUEUE_SELFTEST_LEAVING")
        if mark and not os.path.exists(mark):
            open(mark, "w").close()     # selftest: a submit lands in this gap
            time.sleep(3)
        fcntl.flock(lockf, fcntl.LOCK_UN)
        if not pending_jobs():
            self.left = True
            return True
        if not self.take_lock(lockf, 0):
            self.left = True        # a new runner has it
            return True
        self.start_beat()
        return False

    def write_beat(self):
        tmp = HEARTBEAT + ".tmp"
        with open(tmp, "w") as f:
            f.write(f"{os.getpid()} {now():.1f}\n")
        os.replace(tmp, HEARTBEAT)

    def set_waiting(self, why):
        if why:
            with open(WAITING, "w") as f:
                f.write(why + "\n")
        else:
            remove(WAITING)

    def run(self):
        ensure()
        lockf = open(os.path.join(QDIR, "runner.lock"), "w")
        if not self.take_lock(lockf, self.wait_lock):     # a started runner waits out one that is just leaving
            hb = heartbeat()
            print(f"{hms(now())} a runner is already up{f' (pid {hb[0]})' if hb else ''}")
            return 1
        prev = heartbeat()          # a dead runner's last beat, read before this one overwrites it
        self.start_beat()

        def stop_signal(sig, frame):
            raise KeyboardInterrupt
        for sig in (signal.SIGTERM, signal.SIGHUP):     # closing the Terminal tab sends SIGHUP
            signal.signal(sig, stop_signal)
        print(f"{hms(now())} queue runner up (pid {os.getpid()}); Ctrl-C or closing the tab ends a running job first")
        done, idle_since, last = 0, now(), None
        try:
            try:
                self.recover(prev)
            except Exception as e:    # a running.json no stub could be made of must not stop every runner
                print(f"{hms(now())} recovery failed: {e!r}")
                self.quarantine_running(repr(e))
            while True:
                jobs = pending_jobs(quarantine=True)
                if not jobs:
                    self.set_waiting(None)
                    last = None
                    if self.idle_exit and now() - idle_since > self.idle_exit:
                        if self.leave(lockf):
                            print(f"{hms(now())} idle for {self.idle_exit:.0f} s: runner exits")
                            return 0
                        print(f"{hms(now())} a job came in as the runner was leaving: it stays")
                        idle_since = now()
                        continue
                    time.sleep(1)
                    continue
                why = self.blocked()
                if why:
                    if why != last:
                        print(f"{hms(now())} waiting: {why}")
                        self.set_waiting(why)
                        last = why
                    time.sleep(2)
                    continue
                last = None
                self.set_waiting(None)
                job = jobs[0]
                print(f"{hms(now())} start {job['id']} '{job['label']}' ({short(job['session'])}, {len(job['steps'])} steps)")
                try:
                    code = self.run_job(job)
                except Exception as e:
                    code = self.after_crash(job, e)
                if code is None:
                    print(f"{hms(now())} gave way: a window opened as {job['id']} was taken (it stays queued)")
                    continue
                print(f"{hms(now())} done  {job['id']} exit {code}")
                done += 1
                idle_since = now()
                if self.max_jobs and done >= self.max_jobs:
                    return 0
        except KeyboardInterrupt:
            for sig in (signal.SIGTERM, signal.SIGHUP, signal.SIGINT):
                signal.signal(sig, signal.SIG_IGN)      # finish the clean-up below uninterrupted
            r = read_json(RUNNING)
            stub = stub_from(r)
            if stub:
                if self.playing_now():
                    self.ed(["stop"], 120)               # the running job's play: blocked() saw none at its start
                    self.until_stopped(60)
                try:
                    write_result(stub, STOPPED, "the runner was stopped mid-job", finite(r.get("started")), now())
                except OSError as e:
                    print(f"{hms(now())} could not record {stub['id']}: {e!r}")
                remove(RUNNING)
            print(f"{hms(now())} runner stopped")
            return STOPPED
        finally:
            self.unmark()
            if not self.left:       # after leave() these may be a successor's
                self.stop_beat()
                self.set_waiting(None)
                remove(HEARTBEAT)


def cmd_runner(a):
    return Runner(a.max_jobs, a.idle_exit, a.wait_lock).run()


# ---------------------------------------------------------------- selftest
FAKE_EDITOR = r'''
import os, sys, time
d = os.environ["FAKE_DIR"]
a = sys.argv[1:]
with open(os.path.join(d, "calls.log"), "a") as f:
    f.write(" ".join(a) + "\n")
def flag(n): return os.path.exists(os.path.join(d, n))
def setf(n, on):
    p = os.path.join(d, n)
    if on: open(p, "w").close()
    elif os.path.exists(p): os.remove(p)
def playing():
    if flag("playing"): return True
    try: return time.time() < float(open(os.path.join(d, "playing_until")).read())
    except (OSError, ValueError): return False
c = a[0]
if c == "state": print(f"ok\nplaying={playing()} compiling=False version=fake"); sys.exit(0)
if c == "play": setf("playing", True); print("ready: fake match"); sys.exit(0)
if c == "stop":     # as the real inbox: answers at once, the play ends a moment later
    if flag("playing"):
        setf("playing", False)
        open(os.path.join(d, "playing_until"), "w").write(str(time.time() + 1.0))
    print("ok\nleaving play mode"); sys.exit(0)
if c == "child":    # an Editor command's child that outlives it (Fake.Orphan)
    open(os.path.join(d, "orphan.pid"), "w").write(str(os.getpid())); time.sleep(60); sys.exit(0)
if c == "compile":  # as Unity: imports (a .meta for a new script) even when the compile fails
    bad = []
    for root, dirs, files in os.walk(os.path.join(d, "Assets")):
        for n in files:
            p = os.path.join(root, n)
            if n.endswith(".cs"):
                if "SLOWCOMPILE" in open(p).read():
                    open(os.path.join(d, "compile.pid"), "w").write(str(os.getpid())); time.sleep(60)
                if "EDFAIL" in open(p).read(): bad.append(n)
                if not os.path.exists(p + ".meta"): open(p + ".meta", "w").write("guid: fake\n")
    if bad: print("error\nerror CS1234: EDFAIL in " + ", ".join(sorted(bad))); sys.exit(1)
    print("ok\ncompiled"); sys.exit(0)
if c == "call":
    m = a[1]
    if m.endswith("BugTrials.Statics"):
        ev = "" if not any(flag(f) for f in ("evalfields", "capture", "hold", "repeat")) else (
            f"captureDeltaTime={'0.0125' if flag('capture') else '0'} AIEvalRunner.HoldUnpinned={flag('hold')} "
            f"GameWorld.Repeatable={7 if flag('repeat') else 0} ")
        print(f"ok\nCommander.Suspended={flag('dirty')} Unit.StickyTargets=False timeScale=1 {ev}trials running 0 "
              f"playing={playing()}; match settings: nothing saved; now: spectate {flag('spectate')}, fixedSeed False, "
              f"seed {int(time.time()) % 1000}, mapSeed 0, memory True, difficulty Commander; "
              f"night force={1 if flag('night') else -1} darkening at=-1"); sys.exit(0)
    if m == "StarForge.Fake.Night": setf("night", True); print("ok\nnight forced"); sys.exit(0)
    if m == "StarForge.Fake.Spectate": setf("spectate", True); print("ok\nspectate on"); sys.exit(0)
    for f in ("evalfields", "capture", "hold", "repeat"):
        if m == "StarForge.Fake.Eval_" + f: setf(f, True); print("ok\n" + f + " set"); sys.exit(0)
    if m.endswith("BuildMac.BuildEvalSnapshot"):
        if flag("builderror"): print("error\nbuild threw"); sys.exit(1)
        if flag("buildfail"): print("ok\nFailed: Builds/eval/StarForge.app, 3s, 2 errors"); sys.exit(0)
        s = os.path.join(d, "Builds", "eval", "snap", str(time.time_ns()), "StarForge.app")
        os.makedirs(s); print("ok\nSucceeded: Builds/eval/StarForge.app, 3s, 0 errors\nsnapshot: " + s); sys.exit(0)
    if m == "StarForge.Fake.Write":
        open(os.path.join(d, "Assets", "gen.txt"), "w").write(str(time.time())); print("ok\nwrote"); sys.exit(0)
    if m == "StarForge.Fake.Fail": print("error\nboom"); sys.exit(1)
    if m == "StarForge.Fake.Dirty": setf("dirty", True); print("ok\ndirty set"); sys.exit(0)
    if m == "StarForge.Fake.EnterPlay": setf("playing", True); print("ok\nplay entered by a call"); sys.exit(0)
    if m == "StarForge.Fake.Orphan":
        import subprocess
        subprocess.Popen([sys.executable, os.path.abspath(__file__), "child"])
        open(os.path.join(d, "leader.pid"), "w").write(str(os.getpid()))
        time.sleep(2.5); print("ok\nleader done"); sys.exit(0)
    if m in ("StarForge.Fake.Slow", "StarForge.Fake.Long"):
        open(os.path.join(d, m.split(".")[-1].lower() + ".pid"), "w").write(str(os.getpid()))
        time.sleep(3 if m.endswith("Slow") else 60); print("ok\nslow done"); sys.exit(0)
    print("ok\n" + m + " done"); sys.exit(0)
print("ok"); sys.exit(0)
'''

FAKE_OFFLINE = r'''
import os, re, sys
a, d = sys.argv[1:], os.getcwd()
repl, dels, i = {}, [], 0
while i < len(a):
    if a[i] in ("--use", "--add"):
        dst, src = a[i + 1].split("=", 1); repl[dst] = open(src).read(); i += 2
    elif a[i] == "--patch":
        dels += re.findall(r"'([^']+)'", open(a[i + 1]).read()); i += 2
    else:
        i += 1
bad = sorted(k for k, v in repl.items() if "BROKEN" in v)
for root, dirs, files in os.walk(os.path.join(d, "Assets")):
    for n in files:
        p = os.path.relpath(os.path.join(root, n), d)
        if n.endswith(".cs") and p not in repl and p not in dels and "BROKEN" in open(os.path.join(root, n)).read():
            bad.append(p)
with open(os.path.join(d, "offline.log"), "a") as f:
    f.write(" ".join(a) + "\n")
trig = os.path.join(d, "offline.edit")
if os.path.exists(trig):    # a peer writes while this compile runs (once)
    rel, body = open(trig).read().split("\n", 1)
    os.remove(trig)
    open(os.path.join(d, rel), "w").write(body)
if bad:
    print("Assembly-CSharp: FAILED, 1 error(s)\n  " + bad[0] + "(1,1): error CS0001: BROKEN"); sys.exit(1)
print("Assembly-CSharp: ok, 0 error(s)"); sys.exit(0)
'''


def cmd_selftest(a):
    tmp = tempfile.mkdtemp(prefix="sfqueue_")
    fails = []

    def check(cond, what):
        print(("ok   " if cond else "FAIL ") + what)
        if not cond:
            fails.append(what)

    for d in ("Assets", "Temp"):
        os.makedirs(os.path.join(tmp, d))
    open(os.path.join(tmp, ".gitignore"), "w").write("/*\n!/Assets/\n!/.gitignore\n")   # the fake's flags are not the tree
    open(os.path.join(tmp, "Assets", "keep.txt"), "w").write("keep\n")
    g = ["git", "-C", tmp, "-c", "user.name=selftest", "-c", "user.email=selftest@invalid", "-c", "commit.gpgsign=false"]
    subprocess.run(["git", "init", "-q", tmp], check=True)
    subprocess.run(g + ["add", "-A"], check=True)
    subprocess.run(g + ["commit", "-qm", "base"], check=True)
    fake = os.path.join(tmp, "fake_editor.py")
    open(fake, "w").write(FAKE_EDITOR)
    fake_off = os.path.join(tmp, "fake_offline.py")
    open(fake_off, "w").write(FAKE_OFFLINE)
    env = {k: v for k, v in os.environ.items() if not k.startswith("SF_")}
    env.update(SF_QUEUE_PROJECT=tmp, FAKE_DIR=tmp, SF_QUEUE_NO_RAM_GUARD="1", SF_QUEUE_NO_CAFFEINATE="1",
               SF_PAUSE_PLAYERS="", SF_QUEUE_SELFTEST_CRASH="X", SF_QUEUE_NO_SPAWN="1", SF_QUEUE_IDLE_EXIT="3", SF_QUEUE_SCRIPT_QUIET="1",
               SF_QUEUE_EDITOR=f"{shlex.quote(sys.executable)} {shlex.quote(fake)}",
               SF_QUEUE_OFFLINE=f"{shlex.quote(sys.executable)} {shlex.quote(fake_off)}")
    me = [sys.executable, os.path.abspath(__file__)]
    qd = os.path.join(tmp, ".git", "sf_queue")
    ledger = os.path.join(tmp, ".git", "sf_ledger")
    procs = []

    def q(*args, sid="sessA", timeout=120, **extra):
        e = dict(env, SF_SESSION=sid, **extra)
        for k in [k for k, v in extra.items() if v is None]:
            e.pop(k)
        p = subprocess.run(me + list(args), env=e, capture_output=True, text=True, timeout=timeout)
        return p.returncode, p.stdout + p.stderr

    def runner(*args, **extra):
        p = subprocess.Popen(me + ["runner", *args], env=dict(env, SF_SESSION="runner", **extra), stdout=subprocess.PIPE,
                             stderr=subprocess.STDOUT, text=True)
        procs.append(p)
        return p

    def until(cond, secs=10):
        t = now()
        while now() - t < secs:
            if cond():
                return True
            time.sleep(0.1)
        return False

    def alive(pidfile):
        try:
            os.kill(int(open(os.path.join(tmp, pidfile)).read()), 0)
            return True
        except (OSError, ValueError):
            return False

    hook = os.path.join(REPO, ".claude", "hooks", "editor_lock.py")

    def hook_says(cmd, sid, tool="Bash", ti=None):
        ev = json.dumps({"session_id": sid, "tool_name": tool, "tool_input": ti if ti is not None else {"command": cmd}})
        return subprocess.run([sys.executable, hook], input=ev, env=dict(os.environ, CLAUDE_PROJECT_DIR=tmp),
                              capture_output=True, text=True, timeout=10).returncode

    ledger_hook = os.path.join(REPO, ".claude", "hooks", "session_ledger.py")

    def peer_bash(sid, uid, fn):
        """A peer session's Bash call as the ledger hook sees it: Pre, the call's effect, Post."""
        for name in ("PreToolUse", "PostToolUse"):
            if name == "PostToolUse":
                fn()
            ev = json.dumps({"session_id": sid, "hook_event_name": name, "tool_name": "Bash", "tool_use_id": uid,
                             "tool_input": {"command": "peer call"}})
            subprocess.run([sys.executable, ledger_hook], input=ev, env=dict(os.environ, CLAUDE_PROJECT_DIR=tmp),
                           capture_output=True, text=True, timeout=30)

    def ledger_recs(sid):
        try:
            return [json.loads(l) for l in open(os.path.join(ledger, sid + ".jsonl"))]
        except OSError:
            return []

    def write(rel, text):
        p = os.path.join(tmp, rel)
        os.makedirs(os.path.dirname(p), exist_ok=True)
        with open(p, "w") as f:
            f.write(text)
        return p

    def read(rel):
        try:
            return open(os.path.join(tmp, rel)).read()
        except OSError:
            return None

    def res(jid):
        return read_json(os.path.join(qd, "results", jid + ".json")) or {}

    def spawned_pids():
        hb = None
        try:
            hb = int(open(os.path.join(qd, "RUNNER")).read().split()[0])
        except (OSError, ValueError, IndexError):
            pass
        return [hb] if hb else []

    def owner(sid):
        os.makedirs(os.path.join(tmp, "Temp"), exist_ok=True)
        p = os.path.join(tmp, "Temp", "EDITOR_OWNER")
        if sid:
            open(p, "w").write(f"{sid} {int(now()) + 600} test window\n")
        else:
            remove(p)

    def submit(name, sid, *steps):
        c, out = q("submit", "--label", name, "--minutes", "1", "--", *steps, sid=sid)
        check(c == 0 and out.startswith("q"), f"submit {name}")
        return out.split()[0]

    def playing():
        try:
            until_t = float(open(os.path.join(tmp, "playing_until")).read())
        except (OSError, ValueError):
            until_t = 0
        return os.path.exists(os.path.join(tmp, "playing")) or now() < until_t

    try:
        # 1. the whitelist, at submit and for files written by hand
        for bad in (["call System.IO.File.Delete"], ["menu 'File/Quit'"], ["bash -c ls"], ["play now"],
                    ["call StarForge.X.Y extra"], ["eval full 5m"], ["wait StarForge.X.R x notanumber"],
                    ["menu 'StarForge/Evaluate AI/Full'"], ["call StarForge.EditorTools.AIEvalMenu.Quick"]):
            c, out = q("submit", "--label", "bad", "--", *bad)
            check(c == 2 and "refused" in out, f"submit refuses {bad[0]!r}")
        for m in ("inf", "nan", "0", "1e10"):
            c, out = q("submit", "--label", "bad", "--minutes", m, "--", "state")
            check(c == 2 and "estimate" in out, f"submit refuses --minutes {m}")
        check(not os.path.isdir(os.path.join(qd, "pending")) or not os.listdir(os.path.join(qd, "pending")),
              "a refused job queues nothing")
        check(q("await", "../x")[0] == 2 and q("cancel", "../x")[0] == 2, "await/cancel refuse a path as a job id")
        c, out = q("submit", "--label", "ev", "--", "eval full")
        check("raised to 40 min" in out, "eval full gets a 40 min estimate")
        q("cancel", out.split()[0])
        c, out = q("submit", "--label", "ev", "--minutes", "1", "--", "eval quick-unpinned")
        check(c == 0 and "raised to 10 min" in out, "eval quick-unpinned is a step (the step pin's A/B), 10 min at least")
        q("cancel", out.split()[0])
        order, held = "call StarForge.EditorTools.AgentPlay.OrderTrial", "call StarForge.EditorTools.TacticalTrials.UseSeed1000"
        check("OrderTrial --fast --seed 1000 (" in (lab_hint([held, "play", order, "stop"]) or ""), "a job the lab could run gets the hint, its held map with it")
        check(lab_hint(["play", "call StarForge.X.Switch", order]) is None and lab_hint([order]) is None and lab_hint(["play", "call StarForge.X.Y"]) is None
              and lab_hint(["play", "call StarForge.EditorTools.FxLook.Run"]) is None,
              "no hint after another call, without a play, for an unknown trial, or for one whose pictures only the Editor takes")
        # the user's pause: a player stops where it stands, no job starts, and both go on after `resume`
        napper = subprocess.Popen(["sleep", "60"])
        procs.append(napper)
        state_of = lambda: subprocess.run(["ps", "-o", "state=", "-p", str(napper.pid)], capture_output=True, text=True).stdout.strip()[:1]
        c, out = q("pause", SF_PAUSE_PLAYERS=str(napper.pid))
        check(c == 0 and "1 windowless player stopped" in out and state_of() == "T", "pause stops a running player")
        jid = submit("held", "sessA", "state")
        held = runner("--max-jobs", "1")
        check(until(lambda: "testing is paused" in (read(".git/sf_queue/WAITING") or "")) and not res(jid), "paused: a waiting job does not start")
        check("testing is paused" in q("status")[1], "status says testing is paused")
        c, out = q("resume", SF_PAUSE_PLAYERS=str(napper.pid))
        check(c == 0 and state_of() != "T" and until(lambda: res(jid).get("exit") == 0, 20), "resume: the player and the job go on")
        held.wait(20)
        napper.kill()
        ids = {"A": submit("A", "sessA", "play", "call StarForge.Fake.Slow", "wait StarForge.Fake.Report", "stop"),
               "B": submit("B", "sessB", "call StarForge.Fake.Fail"),
               "C": submit("C", "sessB", "state"),
               "D": submit("D", "sessA", "play", "call StarForge.Fake.Dirty", "stop"),
               "F": submit("F", "sessB", "call StarForge.Fake.EnterPlay")}
        forged = {"id": "q100000", "label": "forged", "session": "sessA", "minutes": 1, "submitted": now(),
                  "steps": ["call System.Environment.Exit", "menu File/Quit"]}
        write_json(os.path.join(qd, "pending", "q100000.json"), forged)
        write_json(os.path.join(qd, "pending", "q100001.json"), {"id": "q100001", "steps": ["state"]})
        for jid, m in (("q100002", 1e10), ("q100003", float("inf"))):   # inf crashed the runner once
            write_json(os.path.join(qd, "pending", jid + ".json"), dict(forged, id=jid, minutes=m, steps=["state"]))
        for jid, k in (("q100004", "minutes"), ("q100005", "submitted")):  # a 400-digit int overflows float()
            write_json(os.path.join(qd, "pending", jid + ".json"), dict(forged, id=jid, steps=["state"], **{k: 10 ** 400}))
        check(q("status")[0] == 0, "status reads forged huge numbers without a traceback")
        open(os.path.join(qd, "pending", "zz.json"), "w").write("{not json")
        check(q("cancel", ids["C"], sid="sessA")[0] == 2, "a session cannot cancel a peer's job")
        check(q("cancel", ids["C"], sid="sessB")[0] == 0, "a session cancels its own waiting job")
        c, out = q("status")
        check("runner: down" in out and ids["A"] in out and ids["C"] not in out and "invalid job file" in out,
              "status: runner down, A waiting, C gone, invalid files counted")
        # 2. a peer's window holds the runner
        owner("sessOther")
        r1 = runner("--max-jobs", "5", "--idle-exit", "30")
        check(until(lambda: os.path.exists(os.path.join(qd, "RUNNER"))), "the runner beats")
        c, out = q("runner", "--max-jobs", "1")
        check(c == 1 and "already" in out, "a second runner is refused")
        check(until(lambda: os.path.exists(os.path.join(qd, "WAITING")) and "EDITOR_OWNER" in open(os.path.join(qd, "WAITING")).read()),
              "the runner waits out another session's Editor window")
        check(not os.path.exists(os.path.join(qd, "results", ids["A"] + ".json")), "...and runs nothing meanwhile")
        check(hook_says("Tools/editor.sh play", "sessOther") == 0, "hook: the window holder drives the Editor while no job runs")
        check(hook_says("Tools/editor.sh play", "sessX") == 2, "hook: others are refused during the window")
        # 3. a job runs: hook rules, a wiped Temp/
        owner(None)
        check(until(lambda: os.path.exists(os.path.join(qd, "running.json"))), "the window ends, a job starts")
        check(hook_says("Tools/editor.sh stop", "sessX") == 2, "hook: a direct stop is refused while a job runs")
        owner("sessY")
        check(hook_says("Tools/editor.sh play", "sessY") == 2, "hook: a window granted mid-job does not cut into the job")
        owner(None)
        check(hook_says("Tools/editor.sh play", "sessX") == 2, "hook: queue mode refuses a direct play")
        check(hook_says("zsh Tools/editor.sh compile", "sessX") == 2, "hook: ...and `zsh Tools/editor.sh compile`")
        check(hook_says("Tools/editor.sh wait StarForge.X.Report", "sessX") == 2, "hook: ...and a direct wait (it calls)")
        check(hook_says("Tools/editor.sh state", "sessX") == 0, "hook: state stays free")
        check(hook_says("python3 Tools/queue.py submit --label x -- play", "sessX") == 0, "hook: submit stays free")
        check(hook_says('git commit -m "subject\n\nTools/editor.sh play is how a job starts"', "sessX") == 0,
              "hook: a multi-line commit message is not a command")
        check(hook_says("cat > notes.md <<'EOF'\nTools/editor.sh play\nEOF", "sessX") == 0, "hook: nor a heredoc body")
        for cmd in ("# don't touch it\nTools/editor.sh play\necho 'done'", "caffeinate -dims Tools/editor.sh eval full",
                    "out=$(Tools/editor.sh play)", "timeout 600 Tools/editor.sh call StarForge.X.Y",
                    "if true; then Tools/editor.sh play; fi", "sleep 1 & Tools/editor.sh play", "nohup Tools/editor.sh compile",
                    "echo ${#x} && Tools/editor.sh compile", "n=${#a[@]}; Tools/editor.sh play", 'out="$(Tools/editor.sh play)"',
                    "if Tools/editor.sh compile; then echo; fi", "! Tools/editor.sh compile", "printf $'it\\'s'; Tools/editor.sh play",
                    "cat <<\\EOF\nit's\nEOF\nTools/editor.sh play", "Tools/editor.sh \\\nplay"):
            check(hook_says(cmd, "sessX") == 2, f"hook: refuses {cmd!r}")
        for cmd in ('git commit -m "fix; Tools/editor.sh play"', "echo docs # Tools/editor.sh play",
                    "time python3 x.py editor.sh compile", "for f in a; do echo Tools/editor.sh stop; done",
                    "echo '$(Tools/editor.sh play)'", 'git commit -m "$(cat <<\'EOF\'\nS\n\nTools/editor.sh play\nEOF\n)"'):
            check(hook_says(cmd, "sessX") == 0, f"hook: lets {cmd!r} through (quoted, a comment)")
        shutil.rmtree(os.path.join(tmp, "Temp"))     # Unity deletes Temp/ when it quits
        time.sleep(2.5)
        check(hook_says("Tools/editor.sh play", "sessX") == 2, "hook: queue mode survives a wiped Temp/")
        # 4. results
        c, out = q("await", "q100000", "--timeout", "60")
        check(c == 64 and "refused by the runner" in out, "a job file written by hand with forbidden steps: exit 64")
        check(q("await", "q100001", "--timeout", "60")[0] == 64, "a malformed job file: exit 64")
        for jid in ("q100002", "q100003", "q100004", "q100005"):
            c, out = q("await", jid, "--timeout", "60")
            check(c == 64 and ("estimate" in out or "submitted" in out), f"{jid}: a forged number out of range is refused, the runner stays up")
        check(os.path.exists(os.path.join(qd, "bad", "zz.json")), "an unreadable file named like no job goes to bad/")
        c, out = q("await", ids["A"], "--timeout", "60")
        check(c == 0 and "slow done" in out, "await A: exit 0 with its log, statics clean after an async stop")
        c, out = q("await", ids["B"], "--timeout", "60")
        check(c == 1 and "boom" in out, "await B: the failing step's exit 1 and its output")
        check(q("await", ids["C"], "--timeout", "10")[0] == 130, "await C: cancelled, exit 130")
        c, out = q("await", ids["D"], "--timeout", "60")
        check(c == 65 and "statics" in out, "await D: statics left dirty, exit 65")
        remove(os.path.join(tmp, "dirty"))
        c, out = q("await", ids["F"], "--timeout", "60")
        check(c == 0 and "left play mode on" in out, "await F: a play entered by `call` is stopped by the runner, exit 0")
        check(q("await", "q1000009", "--timeout", "10")[0] == 3, "await of an unknown job: exit 3")
        r1.wait(timeout=60)
        calls = open(os.path.join(tmp, "calls.log")).read()
        check(r1.returncode == 0, "the runner exits after --max-jobs")
        check("System.Environment" not in calls and "File/Quit" not in calls, "forbidden steps never reached the Editor")
        check(not playing(), "the Editor is left out of play mode")
        check(not os.path.exists(os.path.join(qd, "RUNNER")), "the heartbeat is gone when the runner exits")
        check(hook_says("Tools/editor.sh play", "sessX") == 2, "hook: no runner up, still no direct play (submit starts one)")
        check(hook_says("Tools/editor.sh stop", "sessX") == 0, "hook: ...but a direct stop")
        ra, rb = (read_json(os.path.join(qd, "results", ids[k] + ".json")) for k in ("A", "B"))
        check(ra["started"] < rb["started"], "first in, first out")
        check(rb["started"] - ra["ended"] < 5, f"gap between jobs {rb['started'] - ra['ended']:.1f} s (< 5)")
        check(calls.count("BugTrials.Statics") == 10, "statics read before and after each of the 5 jobs that ran")
        c, out = q("stats")
        check("5 jobs ran (3 ok, 2 failed), 9 not run" in out, "stats counts the day")
        # 5. an idle runner lets a hand-left play be stopped directly
        r2 = runner("--idle-exit", "4")
        until(lambda: os.path.exists(os.path.join(qd, "RUNNER")))
        check(hook_says("Tools/editor.sh stop", "sessX") == 0, "hook: a direct stop passes while the runner idles")
        check(hook_says("unity command editor.playmode stop", "sessX") == 0, "hook: ...the Unity CLI's stop too")
        check(hook_says("Tools/editor.sh play", "sessX") == 2, "hook: ...but not a direct play")
        r2.wait(timeout=30)
        # 5b. a runner error mid-job, statics the first round missed, the files a job changed
        jx = submit("X", "sessA", "play", "state")         # SF_QUEUE_SELFTEST_CRASH=X raises after its steps
        jn = submit("N", "sessA", "call StarForge.Fake.Night")
        js = submit("S", "sessA", "call StarForge.Fake.Spectate")
        jw = submit("W", "sessB", "call StarForge.Fake.Write")
        r3 = runner("--max-jobs", "4")
        c, out = q("await", jx, "--timeout", "60")
        check(c == 70 and "runner error" in out and "stopped the play mode" in out, "X: a runner error: 70, its play stopped")
        c, out = q("await", jn, "--timeout", "60")
        check(c == 65 and "NightRules.Force 1" in out, "N: the runner survived X; forced night left on: 65")
        c, out = q("await", js, "--timeout", "60")
        check(c == 65 and "spectate False -> True" in out, "S: match settings left changed: 65 (a non-fixed seed is not)")
        c, out = q("await", jw, "--timeout", "60")
        rw = read_json(os.path.join(qd, "results", jw + ".json")) or {}
        check(c == 0 and "Assets/gen.txt" in (rw.get("changed") or []) and "--take" in out,
              "W: the file a job wrote is listed in its result and shown by await")
        check(r3.wait(timeout=30) == 0 and not playing(), "the runner ran all four and left no play mode")
        for f in ("night", "spectate"):
            remove(os.path.join(tmp, f))
        # 5c. the eval step pin's statics (optional: every line above printed none and read clean)
        jobs = [submit("E" + f[0].upper(), "sessA", "call StarForge.Fake.Eval_" + f)
                for f in ("evalfields", "capture", "hold", "repeat")]
        r4 = runner("--max-jobs", "4")
        for j, (want, what) in zip(jobs, ((None, "EE: the eval fields at their clean values read clean: 0"),
                                          ("captureDeltaTime 0.0125", "EC: the step pin left on: 65"),
                                          ("AIEvalRunner.HoldUnpinned", "EH: HoldUnpinned left on: 65"),
                                          ("GameWorld.Repeatable 7", "ER: the repeatable inputs left on: 65"))):
            c, out = q("await", j, "--timeout", "60")
            check(c == 0 if want is None else c == 65 and want in out, what)
        check(r4.wait(timeout=30) == 0, "the runner ran the four eval-field jobs")
        for f in ("evalfields", "capture", "hold", "repeat"):
            remove(os.path.join(tmp, f))
        # 6. SIGTERM and SIGHUP mid-step end the step and its play
        for sig, name in ((signal.SIGTERM, "G"), (signal.SIGHUP, "H")):
            remove(os.path.join(tmp, "long.pid"))
            jid = submit(name, "sessA", "play", "call StarForge.Fake.Long", "stop")
            rr = runner("--max-jobs", "1")
            check(until(lambda: os.path.exists(os.path.join(tmp, "long.pid")), 15), f"{name}: the long step runs")
            rr.send_signal(sig)
            rr.wait(timeout=60)
            check(until(lambda: not alive("long.pid"), 5),
                  f"{name}: {sig.name} ends the running step (no orphan)")
            r = read_json(os.path.join(qd, "results", jid + ".json")) or {}
            check(r.get("exit") == 130 and not playing(), f"{name}: result 130, its play mode stopped")
        # 7. a runner killed outright: await tells, its job is recovered, its orphaned step ended
        remove(os.path.join(tmp, "long.pid"))
        jid = submit("I", "sessA", "play", "call StarForge.Fake.Long", "stop")
        rk = runner("--max-jobs", "1")
        until(lambda: os.path.exists(os.path.join(tmp, "long.pid")), 15)
        rk.kill()
        rk.wait()
        t = now()
        c, out = q("await", jid, "--timeout", "60")
        check(c == 75 and "stopped beating" in out and now() - t < 40, f"await on a dead runner's job: 75 after {now() - t:.0f} s")
        check(alive("long.pid"), "...its step outlived the runner (its own session)")
        runner("--idle-exit", "1")
        until(lambda: os.path.exists(os.path.join(qd, "results", jid + ".json")), 30)
        r = read_json(os.path.join(qd, "results", jid + ".json")) or {}
        check(r.get("exit") == 75 and "was ended" in r.get("note", "") and "stopped" in r.get("note", "")
              and until(lambda: not playing(), 5) and until(lambda: not alive("long.pid"), 5),
              "the next runner records 75, ends the orphaned step and stops its play")
        procs[-1].wait(timeout=30)
        # 8. an old dead runner's job: its play may be the user's by now, so it is left alone
        stale = {"id": "q200000", "label": "stale", "session": "sessA", "minutes": 1, "steps": ["play"],
                 "submitted": now() - 900, "started": now() - 890}
        write_json(os.path.join(qd, "running.json"), stale)
        open(os.path.join(qd, "RUNNER"), "w").write(f"999999 {now() - 600:.1f}\n")
        open(os.path.join(tmp, "playing"), "w").close()
        jk = submit("K", "sessA", "state")
        rs = runner("--max-jobs", "1")
        c, out = q("await", "q200000", "--timeout", "30")    # 75 at once: its runner stopped beating 600 s ago
        until(lambda: os.path.exists(os.path.join(qd, "results", "q200000.json")), 30)
        r = read_json(os.path.join(qd, "results", "q200000.json")) or {}
        check(c == 75 and r.get("exit") == 75 and "not touched" in r.get("note", "") and playing(),
              "an old dead runner's job: 75, play left alone")
        check(until(lambda: "play mode" in (open(os.path.join(qd, "WAITING")).read() if os.path.exists(os.path.join(qd, "WAITING")) else "")),
              "the runner then waits on that play mode")
        remove(os.path.join(tmp, "playing"))   # someone stops it by hand
        check(q("await", jk, "--timeout", "30")[0] == 0, "...and goes on once it is stopped")
        rs.wait(timeout=30)
        # 9. a live runner whose beat is late (the Mac slept, Ctrl-Z) is not reported dead
        write_json(os.path.join(qd, "running.json"), dict(stale, id="q300000", started=now() - 60))
        open(os.path.join(qd, "RUNNER"), "w").write(f"{os.getpid()} {now() - 40:.1f}\n")   # this process: alive
        c, out = q("await", "q300000", "--timeout", "5")
        check(c == 124, f"await on a live runner with a 40 s old beat: no 75 within 5 s (got {c})")
        remove(os.path.join(qd, "running.json"))
        remove(os.path.join(qd, "RUNNER"))
        # 10. a forged or half-written running.json cannot keep runners from starting
        write_json(os.path.join(qd, "running.json"), {"id": "q400000", "label": "forged", "session": "x", "steps": 5,
                                                      "submitted": 10 ** 400, "started": "x", "pgid": 10 ** 30, "step": "y"})
        open(os.path.join(qd, "RUNNER"), "w").write(f"999999 {now() - 600:.1f}\n")
        check(q("status")[0] == 0, "status reads a forged running.json")
        rr = runner("--idle-exit", "1")
        r = read_json(os.path.join(qd, "results", "q400000.json")) if rr.wait(timeout=30) == 0 else None
        check(isinstance(r, dict) and r.get("exit") == 75, "a forged running.json: the runner comes up and records it (75)")
        write_json(os.path.join(qd, "running.json"), [1, 2])
        check(q("status")[0] == 0 and q("await", "q400001", "--timeout", "5")[0] == 3,
              "status and await read a running.json that is a list")
        rr = runner("--idle-exit", "1")
        check(rr.wait(timeout=30) == 0 and not os.path.exists(os.path.join(qd, "running.json"))
              and any(n.startswith("running.") for n in os.listdir(os.path.join(qd, "bad"))),
              "...and the runner moves it to bad/ and comes up")
        remove(os.path.join(qd, "RUNNER"))
        # 11. no orchestrator, no Terminal tab: submit starts a runner, which leaves when idle
        c, out = q("submit", "--label", "auto", "--minutes", "1", "--", "state", SF_QUEUE_NO_SPAWN=None)
        jid = out.split()[0]
        check(c == 0 and "started a runner" in out, "submit with no runner up starts one")
        c, out = q("await", jid, "--timeout", "60")
        check(c == 0, "...which runs the job (exit 0)")
        check(until(lambda: not os.path.exists(os.path.join(qd, "RUNNER")), 20)
              and "idle for 3 s: runner exits" in (read(".git/sf_queue/runner.log") or ""),
              "...and exits once idle (runner.log says so)")
        # the hand-over: a job written as the runner leaves (after its last beat) is run, never stranded
        mark = os.path.join(tmp, "leaving")
        rl = runner("--idle-exit", "1", SF_QUEUE_SELFTEST_LEAVING=mark)
        check(until(lambda: os.path.exists(mark), 15), "the runner starts to leave (beat removed, lock still held)")
        c, out = q("submit", "--label", "late", "--minutes", "1", "--", "state")   # NO_SPAWN: as one that saw the beat
        jl = out.split()[0]
        check(q("await", jl, "--timeout", "40")[0] == 0 and "came in as the runner was leaving" in rl.communicate(timeout=30)[0],
              "a job written while the runner leaves: the leaving runner stays and runs it")
        remove(mark)
        rl = runner("--idle-exit", "1", SF_QUEUE_SELFTEST_LEAVING=mark)
        check(until(lambda: os.path.exists(mark), 15), "...again, and this time")
        c, out = q("submit", "--label", "late2", "--minutes", "1", "--", "state", SF_QUEUE_NO_SPAWN=None)
        jl = out.split()[0]
        check("started a runner" in out and q("await", jl, "--timeout", "60")[0] == 0,
              "a submit that sees no beat starts a runner: it waits for the lock and the job runs once")
        rl.wait(timeout=30)
        m = re.search(r"started a runner \(pid (\d+)", out)

        def gone(pid):
            try:
                os.kill(pid, 0)
                return False
            except OSError:
                return True
        check(m and until(lambda: gone(int(m.group(1))), 40) and not os.path.exists(os.path.join(qd, "RUNNER")),
              "both runners are gone after (the started one waited for the lock, then left idle)")
        check(open(os.path.join(qd, "log.tsv")).read().count(jl) == 1, "...the job ran once")
        remove(mark)
        # a waiting job with no runner (stopped by hand, crashed) is not stranded: await starts one
        c, out = q("submit", "--label", "stranded", "--minutes", "1", "--", "state")
        js = out.split()[0]
        c, out = q("await", js, "--timeout", "60", SF_QUEUE_NO_SPAWN=None)
        check(c == 0 and "started one" in out, "await of a job no runner will take starts a runner")
        until(lambda: not os.path.exists(os.path.join(qd, "RUNNER")), 20)
        # 12. staged files: compare-and-swap, offline compile, Editor compile, ledger claims
        write("Assets/Scripts/A.cs", "class A {}\n")
        subprocess.run(g + ["add", "-A", "Assets/Scripts"], check=True)
        subprocess.run(g + ["commit", "-qm", "A"], check=True)
        sa = write("staging/A.cs", "class A { int x; }\n")
        sb = write("staging/B.cs", "class B {}\n")
        for args, why in ((["--stage", "Assets/../x.cs=" + sa], "outside Assets/"), (["--stage", "Other/A.cs=" + sa], "not under Assets/"),
                          (["--stage", "Assets/Scripts/A.txt=" + sa], "not a .cs"), (["--stage", "Assets/scripts/A.cs=" + sa], "spelled differently"),
                          (["--stage", "Assets/New/A.cs=" + sa], "a folder that does not exist"),
                          (["--stage", "Assets/Scripts/A.cs=" + sa, "--stage", "Assets/Scripts/A.cs=" + sb], "named twice"),
                          (["--delete", "Assets/Scripts/None.cs"], "deleting no such file"), (["--stage", "Assets/Scripts/A.cs"], "no source"),
                          (["--stage", "Assets/Scripts/A.cs=" + os.path.join(tmp, "nothere.cs")], "an unreadable source")):
            c, out = q("submit", "--label", "bad stage", *args, "--", "state")
            check(c == 2 and "refused" in out, f"staging refuses {why}")
        os.symlink(os.path.join(tmp, "staging"), os.path.join(tmp, "Assets", "Link"))
        c, out = q("submit", "--label", "bad stage", "--stage", "Assets/Link/A.cs=" + sa, "--", "state")
        check(c == 2 and "symlink" in out, "staging refuses a symlink on the way")
        os.remove(os.path.join(tmp, "Assets", "Link"))
        write("staging/A_broken.cs", "class A { BROKEN }\n")
        c, out = q("submit", "--label", "broken", "--stage", "Assets/Scripts/A.cs=" + os.path.join(tmp, "staging/A_broken.cs"), "--", "state")
        check(c == 2 and "do not compile" in out and "BROKEN" in out and "NOTE" not in out,
              "a staged file that does not compile is refused at submit, with the errors")
        check(not os.listdir(os.path.join(qd, "pending")) and not os.listdir(os.path.join(qd, "staged")),
              "...and nothing is queued or kept")
        c, out = q("submit", "--label", "S1", "--minutes", "1", "--stage", "Assets/Scripts/A.cs=" + sa,
                   "--stage", "Assets/Scripts/B.cs=" + sb, "--", "call StarForge.Fake.Probe1")
        j1 = out.split()[0]
        check(c == 0 and "compiled offline" in out, "submit with a changed and a new staged file: compiled offline, queued")
        write("staging/A.cs", "class A { changed after submit }\n")    # the job keeps its own copy
        r12 = runner("--max-jobs", "1")
        c, out = q("await", j1, "--timeout", "60")
        r12.wait(timeout=30)
        check(c == 0 and read("Assets/Scripts/A.cs") == "class A { int x; }\n" and read("Assets/Scripts/B.cs") == "class B {}\n",
              "S1: applied as submitted (exit 0), not as the staging file is now")
        check("applied 2 staged file(s)" in out and "Fake.Probe1" in out, "S1: the result says so, then the steps ran")
        check(not any(p.startswith("Assets/Scripts/") for p in res(j1).get("changed") or []),
              "S1: applied files are not listed as unclaimed changes")
        recs = [r for r in ledger_recs("sessA") if r.get("via") == f"queue {j1}"]
        check(sorted(r["path"] for r in recs) == ["Assets/Scripts/A.cs", "Assets/Scripts/B.cs", "Assets/Scripts/B.cs.meta"]
              and all(r["tool"] == "Write" and r["sha"] for r in recs),
              "S1: both files and the .meta Unity gave the new one are claimed in the submitting session's ledger")
        sc = subprocess.run([sys.executable, os.path.join(REPO, "Tools", "session_commit.py"), "status"], cwd=tmp,
                            env=dict(env, SF_SESSION="sessA"), capture_output=True, text=True, timeout=60).stdout
        check(re.search(r"whole\s+Assets/Scripts/A\.cs", sc) and re.search(r"whole\s+Assets/Scripts/B\.cs\n", sc)
              and re.search(r"whole\s+Assets/Scripts/B\.cs\.meta", sc),
              "S1: session_commit.py status counts them as the session's own (whole)")
        sc = subprocess.run([sys.executable, os.path.join(REPO, "Tools", "session_commit.py"), "status"], cwd=tmp,
                            env=dict(env, SF_SESSION="sessB"), capture_output=True, text=True, timeout=60).stdout
        check(not re.search(r"Assets/Scripts/A\.cs$", sc, re.M), "S1: ...and not as another session's")
        # rebase: the target changed after staging
        write("staging/A2.cs", "class A { int y; }\n")
        c, out = q("submit", "--label", "S2", "--minutes", "1", "--stage", "Assets/Scripts/A.cs=" + os.path.join(tmp, "staging/A2.cs"), "--", "state")
        j2 = out.split()[0]
        write("Assets/Scripts/A.cs", "class A { int x; /* a peer */ }\n")
        r12 = runner("--max-jobs", "1")
        c, out = q("await", j2, "--timeout", "60")
        r12.wait(timeout=30)
        check(c == 66 and "rebase" in out and read("Assets/Scripts/A.cs") == "class A { int x; /* a peer */ }\n",
              "S2: the target changed since staging: exit 66, the peer's edit kept")
        # the Editor compile fails: everything put back, compiled again, nothing claimed
        write("Assets/Scripts/A.cs", "class A { int x; }\n")
        write("staging/A3.cs", "class A { EDFAIL }\n")
        write("staging/C.cs", "class C {}\n")
        c, out = q("submit", "--label", "S3", "--minutes", "1", "--stage", "Assets/Scripts/A.cs=" + os.path.join(tmp, "staging/A3.cs"),
                   "--stage", "Assets/Scripts/C.cs=" + os.path.join(tmp, "staging/C.cs"), "--", "call StarForge.Fake.Probe3")
        j3 = out.split()[0]
        r12 = runner("--max-jobs", "1")
        c, out = q("await", j3, "--timeout", "60")
        r12.wait(timeout=30)
        check(c == 1 and "did not compile in the Editor" in out and "old files are back" in out and "after that: ok" in out,
              "S3: an Editor compile error: the job fails with the compile's exit, the old files back, compiled again")
        check(read("Assets/Scripts/A.cs") == "class A { int x; }\n" and read("Assets/Scripts/C.cs") is None
              and read("Assets/Scripts/C.cs.meta") is None, "S3: A.cs restored, the new C.cs and the .meta Unity gave it gone")
        check("Probe3" not in open(os.path.join(tmp, "calls.log")).read(), "S3: its steps never ran")
        check(not [r for r in ledger_recs("sessA") if r.get("via") == f"queue {j3}"], "S3: nothing claimed")
        # the tree changed since submit and no longer builds with them: 67, nothing applied
        c, out = q("submit", "--label", "S4", "--minutes", "1", "--stage", "Assets/Scripts/A.cs=" + os.path.join(tmp, "staging/A2.cs"), "--", "state")
        j4 = out.split()[0]
        time.sleep(0.05)
        write("Assets/Scripts/Peer.cs", "class Peer { BROKEN }\n")
        r12 = runner("--max-jobs", "1")
        c, out = q("await", j4, "--timeout", "60")
        r12.wait(timeout=30)
        check(c == 67 and read("Assets/Scripts/A.cs") == "class A { int x; }\n",
              "S4: a peer's script broke the build after submit: offline compile again at apply, 67, nothing applied")
        os.remove(os.path.join(tmp, "Assets/Scripts/Peer.cs"))
        c, out = q("submit", "--label", "S4b", "--stage", "Assets/Scripts/A.cs=" + os.path.join(tmp, "staging/A2.cs"), "--", "state")
        write("Assets/Scripts/Peer.cs", "class Peer { BROKEN }\n")
        c, out = q("submit", "--label", "S4c", "--stage", "Assets/Scripts/A.cs=" + os.path.join(tmp, "staging/A2.cs"), "--", "state")
        check(c == 2 and "NOTE" in out and "Peer.cs" in out, "submit says when the tree does not build without the staged files either")
        os.remove(os.path.join(tmp, "Assets/Scripts/Peer.cs"))
        q("cancel", out.split()[0]) if out.startswith("q") else None
        for n in os.listdir(os.path.join(qd, "pending")):
            q("cancel", n[:-5])
        # delete, and a peer's short Bash call during a runner write is claimed only weakly
        c, out = q("submit", "--label", "S5", "--minutes", "1", "--delete", "Assets/Scripts/B.cs", "--", "call StarForge.Fake.Slow")
        j5 = out.split()[0]
        check(c == 0, "S5: submit a deletion")
        remove(os.path.join(tmp, "slow.pid"))
        r12 = runner("--max-jobs", "1")
        until(lambda: os.path.exists(os.path.join(tmp, "slow.pid")), 20)
        peer_bash("sessP", "p1", lambda: write("Assets/peer_during.txt", "x"))
        c, out = q("await", j5, "--timeout", "60")
        r12.wait(timeout=30)
        check(c == 0 and read("Assets/Scripts/B.cs") is None and read("Assets/Scripts/B.cs.meta") is None,
              "S5: the script and its .meta are deleted")
        check(sorted(r["path"] for r in ledger_recs("sessA") if r.get("via") == f"queue {j5}" and r.get("tool") == "Write"
                     and r.get("deleted")) == ["Assets/Scripts/B.cs", "Assets/Scripts/B.cs.meta"],
              "S5: the deletion (script and .meta) is claimed for the submitting session")
        pr = [r for r in ledger_recs("sessP") if "Assets/peer_during.txt" in r.get("paths", [])]
        check(pr and pr[-1].get("weak"), "a peer's Bash call during a runner write claims what changed only weakly")
        peer_bash("sessP", "p2", lambda: write("Assets/peer_after.txt", "x"))
        pr = [r for r in ledger_recs("sessP") if "Assets/peer_after.txt" in r.get("paths", [])]
        check(pr and not pr[-1].get("weak"), "...and strongly once the runner is done")
        # S6: a peer's Bash call and the submitter's own both span the whole apply (a new script, the .meta Unity
        # gives it, a deletion): their claims are weak, the runner's Write records keep all four the submitter's
        write("Assets/Scripts/E.cs", "class E {}\n")
        write("Assets/Scripts/E.cs.meta", "guid: e\n")
        subprocess.run(g + ["add", "Assets/Scripts/E.cs", "Assets/Scripts/E.cs.meta"], check=True)
        subprocess.run(g + ["commit", "-qm", "E"], check=True)
        write("staging/F.cs", "class F {}\n")
        c, out = q("submit", "--label", "S6", "--minutes", "1", "--stage", "Assets/Scripts/F.cs=" + os.path.join(tmp, "staging/F.cs"),
                   "--delete", "Assets/Scripts/E.cs", "--", "state")
        j6 = out.split()[0]

        def run6():
            runner("--max-jobs", "1").wait(timeout=60)
        peer_bash("sessP", "p6", lambda: peer_bash("sessA", "a6", run6))
        check(res(j6).get("exit") == 0 and read("Assets/Scripts/F.cs.meta") and read("Assets/Scripts/E.cs") is None,
              "S6: applied with two Bash calls open over it")
        check(any("Assets/Scripts/F.cs.meta" in r.get("paths", []) and r.get("weak") for r in ledger_recs("sessP")),
              "S6: the peer's call claimed what changed, weakly")
        sc = subprocess.run([sys.executable, os.path.join(REPO, "Tools", "session_commit.py"), "status"], cwd=tmp,
                            env=dict(env, SF_SESSION="sessA"), capture_output=True, text=True, timeout=60).stdout
        ok6 = all(re.search(rf"{act}\s+Assets/Scripts/{f}\n", sc) for act, f in
                  (("whole", r"F\.cs"), ("whole", r"F\.cs\.meta"), ("delete", r"E\.cs"), ("delete", r"E\.cs\.meta")))
        check(ok6, "S6: session_commit.py status: the new script, its .meta and the deletion are the submitter's")
        if not ok6:
            print(sc)
        # S7: a peer writes the target while the runner compiles offline again: 66, the peer's text kept
        write("staging/A7.cs", "class A { int z; }\n")
        c, out = q("submit", "--label", "S7", "--minutes", "1", "--stage", "Assets/Scripts/A.cs=" + os.path.join(tmp, "staging/A7.cs"), "--", "state")
        j7 = out.split()[0]
        time.sleep(0.05)
        write("Assets/Scripts/Other.cs", "class Other {}\n")      # a script changed since submit: the runner compiles again
        before7 = read("Assets/Scripts/A.cs")
        write("offline.edit", "Assets/Scripts/A.cs\nclass A { int x; /* a peer, mid-check */ }\n")
        r7 = runner("--max-jobs", "1")
        c, out = q("await", j7, "--timeout", "60")
        r7.wait(timeout=30)
        check(c == 66 and read("Assets/Scripts/A.cs") == "class A { int x; /* a peer, mid-check */ }\n" and not os.path.exists(os.path.join(tmp, "offline.edit")),
              f"S7: a peer's write during the runner's offline re-check: 66, the peer's text kept (was {before7!r})")
        os.remove(os.path.join(tmp, "Assets/Scripts/Other.cs"))
        remove(os.path.join(tmp, "Assets/Scripts/Other.cs.meta"))
        write("Assets/Scripts/A.cs", before7)
        # S8: a peer writes the second target between the compare-and-swap and its write: 66, the first file put
        # back, the peer's file left as the peer made it, nothing claimed
        write("staging/A8.cs", "class A { int w; }\n")
        write("staging/G.cs", "class G {}\n")
        c, out = q("submit", "--label", "S8", "--minutes", "1", "--stage", "Assets/Scripts/A.cs=" + os.path.join(tmp, "staging/A8.cs"),
                   "--stage", "Assets/Scripts/G.cs=" + os.path.join(tmp, "staging/G.cs"), "--", "state")
        j8 = out.split()[0]
        r8 = runner("--max-jobs", "1", SF_QUEUE_SELFTEST_RACE="S8=class G { a peer }\n")
        c, out = q("await", j8, "--timeout", "60")
        r8.wait(timeout=30)
        check(c == 66 and read("Assets/Scripts/A.cs") == before7 and read("Assets/Scripts/G.cs") == "class G { a peer }\n"
              and not [r for r in ledger_recs("sessA") if r.get("via") == f"queue {j8}"],
              "S8: a peer's write between the CAS and the put: 66, A.cs put back, the peer's G.cs kept, nothing claimed")
        os.remove(os.path.join(tmp, "Assets/Scripts/G.cs"))
        # 13. a window: queued like a job, CAS against others, released by its holder
        c, out = q("window", "--minutes", "5", sid="sessW")
        jw = out.split()[0]
        c, out = q("submit", "--label", "after window", "--minutes", "1", "--", "state", sid="sessX")
        jx = out.split()[0]
        r13 = runner("--max-jobs", "2")
        c, out = q("await", jw, "--timeout", "60")
        check(c == 0 and "window open until" in out and (read("Temp/EDITOR_OWNER") or "").startswith("sessW "),
              "a window job: await returns 0 when Temp/EDITOR_OWNER names the session")
        check(hook_says("Tools/editor.sh play", "sessW") == 0 and hook_says("Tools/editor.sh play", "sessX") == 2,
              "hook: the holder drives the Editor, others do not")
        check(until(lambda: "sessW" in (read(".git/sf_queue/WAITING") or "")), "the runner waits out the window")
        check(q("own", "sessX", "5")[0] == 1 and (read("Temp/EDITOR_OWNER") or "").startswith("sessW "),
              "own (lock.sh own) refuses while another session's window is live")
        check(q("own", "sessW", "6")[0] == 0, "...and lets the holder renew it")
        check(q("release", sid="sessX")[0] == 1, "release refuses another session's window")
        check(q("release", sid="sessW")[0] == 0 and read("Temp/EDITOR_OWNER") is None, "the holder releases it")
        check(q("await", jx, "--timeout", "60")[0] == 0, "...and the queue goes on")
        r13.wait(timeout=30)
        check(q("window", "--minutes", "500", sid="sessW")[0] == 2 and q("window", "--minutes", "5", sid="user")[0] == 2,
              "window refuses 500 min and a caller with no session id")
        # 14. a window opened in the gap between the check and the start: the job gives way, then runs once
        c, out = q("submit", "--label", "GAP", "--minutes", "1", "--", "call StarForge.Fake.GapProbe")
        jg = out.split()[0]
        r14 = runner("--max-jobs", "1", SF_QUEUE_SELFTEST_GAP="GAP")
        check(until(lambda: "sessGap" in (read(".git/sf_queue/WAITING") or ""), 20) and not res(jg),
              "a window opened as the job was taken: it gives way and stays queued")
        owner(None)
        check(q("await", jg, "--timeout", "60")[0] == 0 and open(os.path.join(tmp, "calls.log")).read().count("GapProbe") == 1,
              "...and runs once when the window ends")
        r14.wait(timeout=30)
        # 15. a runner error before the job's log could be opened: 70, the runner goes on
        c, out = q("submit", "--label", "Y", "--minutes", "1", "--", "state")
        jy = out.split()[0]
        c, out = q("submit", "--label", "Z", "--minutes", "1", "--", "state")
        jz = out.split()[0]
        os.makedirs(os.path.join(qd, "results", jy + ".log"))
        r15 = runner("--max-jobs", "2")
        c, out = q("await", jy, "--timeout", "60")
        check(c == 70 and "runner error" in out, "a log that cannot be opened: the job is recorded as 70")
        check(q("await", jz, "--timeout", "60")[0] == 0 and r15.wait(timeout=30) == 0, "...and the runner goes on")
        os.rmdir(os.path.join(qd, "results", jy + ".log"))
        # 16. an orphan whose group leader is gone: the next runner still ends it
        for f in ("orphan.pid", "leader.pid"):
            remove(os.path.join(tmp, f))
        c, out = q("submit", "--label", "O", "--minutes", "1", "--", "call StarForge.Fake.Orphan")
        jo = out.split()[0]
        r16 = runner("--max-jobs", "1")
        until(lambda: os.path.exists(os.path.join(tmp, "orphan.pid")), 15)
        r16.kill()
        r16.wait()
        check(until(lambda: not alive("leader.pid"), 10) and alive("orphan.pid"), "the step's leader exits, its child lives on")
        runner("--idle-exit", "1")
        until(lambda: bool(res(jo)), 30)
        check(res(jo).get("exit") == 75 and "was ended" in res(jo).get("note", "") and until(lambda: not alive("orphan.pid"), 5),
              "the next runner ends the leaderless group (75)")
        procs[-1].wait(timeout=30)
        # 17. while a job runs: script evals, Unity MCP tools and .cs writes wait; the parser reads sh -c and eval
        remove(os.path.join(tmp, "long.pid"))
        c, out = q("submit", "--label", "L", "--minutes", "1", "--", "call StarForge.Fake.Long")
        r17 = runner("--max-jobs", "1")
        until(lambda: os.path.exists(os.path.join(tmp, "long.pid")), 15)
        check(hook_says("unity command script eval 'Debug.Log(1)'", "sessX") == 2, "hook: a script eval waits while a job runs")
        check(hook_says("", "sessX", "mcp__unity-editor-mcp__script_eval", {"code": "1"}) == 2, "hook: ...and the Unity MCP script tool")
        check(hook_says("", "sessX", "mcp__unity-editor-mcp__console", {}) == 0, "hook: ...but not its console")
        check(hook_says("", "sessX", "Edit", {"file_path": os.path.join(tmp, "Assets/Scripts/A.cs")}) == 2,
              "hook: writing a script under Assets/ waits while a job runs")
        check(hook_says("", "sessX", "Write", {"file_path": os.path.join(tmp, "staging/A.cs")}) == 0, "hook: ...a staged copy does not")
        r17.send_signal(signal.SIGTERM)
        r17.wait(timeout=60)
        check(hook_says("unity command script eval 'Debug.Log(1)'", "sessX") == 0, "hook: a script eval passes with no job")
        check(hook_says("unity command script eval 'EditorApplication.EnterPlaymode()'", "sessX") == 2,
              "hook: ...unless it enters play mode (that needs the window)")
        check(hook_says("", "sessX", "mcp__unity-editor-mcp__editor_playmode", {"action": "start"}) == 2
              and hook_says("", "sessX", "Edit", {"file_path": os.path.join(tmp, "Assets/Scripts/A.cs")}) == 0,
              "hook: with no job, the MCP play tool needs the window; a script edit passes")
        for cmd in ("bash -c 'Tools/editor.sh play'", "sh -c \"cd x && Tools/editor.sh compile\"", "zsh -lc 'Tools/editor.sh play'",
                    "eval 'Tools/editor.sh play'", "eval \"Tools/editor.sh\" play", "'Tools/editor.sh' play",
                    "Tools/editor.sh 'play'", "/bin/bash -e -c 'echo; Tools/editor.sh play'",
                    "find . -exec sh -c 'Tools/editor.sh play' \\;", '"$CLAUDE_PROJECT_DIR/Tools/editor.sh" compile',
                    '"$HOME/starforge/Tools/editor.sh" play', "/bin/bash Tools/editor.sh play", "Tools/editor.sh $x",
                    'for c in compile play; do Tools/editor.sh "$c"; done', "/usr/bin/env bash Tools/editor.sh compile"):
            check(hook_says(cmd, "sessX") == 2, f"hook: refuses {cmd!r}")
        for cmd in ("bash -c 'echo Tools/editor.sh play'", "git commit -m 'Tools/editor.sh play'", "eval 'echo hi'",
                    "grep -n 'editor.sh play' Tools/CLAUDE.md", 'git commit -m "fix" -- Tools/editor.sh',
                    '"$CLAUDE_PROJECT_DIR/Tools/editor.sh" state'):
            check(hook_says(cmd, "sessX") == 0, f"hook: lets {cmd!r} through")
        # 18. a runner killed outright mid-apply: the next one puts the staged files back and compiles
        before_a = read("Assets/Scripts/A.cs")
        write("staging/A_slow.cs", "class A { SLOWCOMPILE }\n")
        write("staging/D.cs", "class D {}\n")
        c, out = q("submit", "--label", "K", "--minutes", "1", "--stage", "Assets/Scripts/A.cs=" + os.path.join(tmp, "staging/A_slow.cs"),
                   "--stage", "Assets/Scripts/D.cs=" + os.path.join(tmp, "staging/D.cs"), "--", "state")
        jk = out.split()[0]
        remove(os.path.join(tmp, "compile.pid"))
        r18 = runner("--max-jobs", "1")
        check(until(lambda: os.path.exists(os.path.join(tmp, "compile.pid")), 20) and "SLOWCOMPILE" in (read("Assets/Scripts/A.cs") or ""),
              "K: the staged files are in and the Editor compile runs")
        r18.kill()
        r18.wait()
        runner("--idle-exit", "1")
        until(lambda: bool(res(jk)), 40)
        check(res(jk).get("exit") == 75 and "were put back" in res(jk).get("note", "") and "compile after: ok" in res(jk).get("note", ""),
              "K: the next runner records 75, puts the staged files back and compiles")
        check(read("Assets/Scripts/A.cs") == before_a and read("Assets/Scripts/D.cs") is None and read("Assets/Scripts/D.cs.meta") is None
              and not alive("compile.pid"), "K: A.cs as before, the new D.cs and its .meta gone, the stuck compile ended")
        check(not [r for r in ledger_recs("sessA") if r.get("via") == f"queue {jk}"], "K: nothing claimed")
        procs[-1].wait(timeout=30)
        # 19. player-eval: a build job in the Editor lane, then the run on its snapshot outside it (plan E5)
        fp = write("fake_player.py", "import os, sys\nd = os.environ['FAKE_DIR']\na = sys.argv[1:]\napp = a[a.index('--app') + 1] if '--app' in a else ''\n"
                   "open(os.path.join(d, 'player_args.txt'), 'w').write(' '.join(a) + ' exists=' + str(os.path.isdir(app)))\n"
                   "if os.path.exists(os.path.join(d, 'player_kill')): os.kill(os.getpid(), 9)\n"
                   "if os.path.exists(os.path.join(d, 'player_sleep')):\n"
                   "    import time; open(os.path.join(d, 'player.pid'), 'w').write(str(os.getpid())); time.sleep(60)\n"
                   "sys.exit(int(open(os.path.join(d, 'player_exit')).read()))\n")
        write("player_exit", "7")
        snaps = os.path.join(tmp, "Builds", "eval", "snap")
        penv = dict(env, SF_SESSION="sessA", SF_QUEUE_PLAYER_EVAL=f"{shlex.quote(sys.executable)} {shlex.quote(fp)}")

        def player_eval(*args, hold=None, term=False, job=True, **extra):
            remove(os.path.join(tmp, "player_args.txt"))
            p = subprocess.Popen(me + ["player-eval", *args], env=dict(penv, **extra), stdout=subprocess.PIPE,
                                 stderr=subprocess.STDOUT, text=True)
            procs.append(p)
            rp = runner("--max-jobs", "1") if job else None
            lines, waiting = [], threading.Event()

            def reader():
                for line in p.stdout:
                    lines.append(line)
                    if "waiting for the player lane" in line:
                        waiting.set()
            t = threading.Thread(target=reader, daemon=True)
            t.start()
            if hold:    # the lane is busy until player-eval says it waits for it
                check(waiting.wait(60), "PE: says it waits for the held player lane")
                hold.close()
            if term:    # stopped mid-run, as a background task is
                until(lambda: alive("player.pid"), 30)
                p.terminate()
            p.wait(timeout=90)
            t.join(10)
            if rp:
                rp.wait(timeout=30)
            return p.returncode, "".join(lines)

        os.makedirs(os.path.join(snaps, "old"))
        os.utime(os.path.join(snaps, "old"), (now() - 2 * KEEP, now() - 2 * KEEP))
        lk = open(os.path.join(qd, "player.lock"), "a+")
        fcntl.flock(lk, fcntl.LOCK_EX)
        lk.write("test holder\n")
        lk.flush()
        check("player lane: test holder" in q("status")[1], "PE: status names the player lane's holder")
        lk.seek(0)
        lk.truncate()
        lk.write("pid 999999 session sessX quick since 00:00:00\n")     # a past holder's label, its pid gone
        lk.flush()
        st = q("status", SF_QUEUE_FAKE_LANE_HOLDERS="4242")[1]
        check("held by pid 4242, which wrote no label" in st and "pid 999999" in st,
              "PE: a label whose pid is gone: status names the real holder")
        lk.seek(0)
        lk.truncate()
        lk.write("test holder\n")
        lk.flush()
        c, out = player_eval("quick", "--", "--keep", hold=lk)
        args = read("player_args.txt") or ""
        check(c == 7, f"PE: the run's exit code comes back (got {c})")
        check(args.startswith("run quick --keep --app " + os.path.realpath(snaps)) and args.endswith("exists=True"),
              f"PE: player_eval runs the snapshot with the args after -- ({args!r})")
        check("waiting for the player lane (test holder)" in out, "PE: waits while the player lane is held")
        check(os.listdir(snaps) == [], "PE: the snapshot and a day-old one removed after the run")
        c, out = player_eval("quick", "--", "--resume", "/nowhere/run", job=False)
        args = read("player_args.txt") or ""
        check(c == 7 and args.startswith("run quick --resume /nowhere/run") and "--app" not in args and os.listdir(snaps) == [],
              f"PE: --resume runs at once in its own folder: no build job, no snapshot, no --app ({args!r})")
        write("buildfail", "")
        c, out = player_eval("quick")
        check(c == 2 and "gave no snapshot" in out and read("player_args.txt") is None, "PE: a failed build (no snapshot line): 2, no run")
        remove(os.path.join(tmp, "buildfail"))
        write("builderror", "")
        c, out = player_eval("full")
        check(c == 1 and "no run" in out and read("player_args.txt") is None, "PE: the build job's error code comes back, no run")
        remove(os.path.join(tmp, "builderror"))
        n0 = len(os.listdir(os.path.join(qd, "pending")))
        c, out = player_eval("quick", "--pressure-wait", "0.02", job=False, SF_QUEUE_FAKE_PRESSURE="4")
        check(c == 69 and "memory pressure level 4" in out and read("player_args.txt") is None
              and len(os.listdir(os.path.join(qd, "pending"))) == n0, "PE: memory pressure over the limit: 69 before any build, no run")
        c, out = player_eval("quick", SF_QUEUE_FAKE_PRESSURE="2")
        check(c == 7 and read("player_args.txt") is not None, "PE: the default starts at level 2 (warn)")
        check(re.search(r"^preflight: (OK|FIXED) \(player", out, re.M) is not None, "PE: the pre-flight's line is printed")
        n0 = len(os.listdir(os.path.join(qd, "pending")))
        c, out = player_eval("quick", job=False, SF_PREFLIGHT_REFUSE="selftest")
        check(c == 68 and "preflight refused: selftest" in out and read("player_args.txt") is None
              and len(os.listdir(os.path.join(qd, "pending"))) == n0, f"PE: a pre-flight refusal: 68 before any build, no run (got {c})")
        c, out = player_eval("quick", "--max-pressure", "1", "--pressure-wait", "0.02", job=False, SF_QUEUE_FAKE_PRESSURE="2")
        check(c == 69, "PE: --max-pressure 1 refuses level 2")
        n0 = len(os.listdir(os.path.join(qd, "pending")))
        for bad in (["--app", "/x"], ["--ap", "/x"], ["--ap=/x"]):
            c, out = q("player-eval", "quick", "--", *bad)
            check(c == 2 and "refused" in out and len(os.listdir(os.path.join(qd, "pending"))) == n0,
                  f"PE: {' '.join(bad)} after -- refused, nothing queued")
        write("player_kill", "")
        c, out = player_eval("quick")
        check(c == 137 and os.listdir(snaps) == [], f"PE: a run killed by signal 9 exits 137, snapshot removed (got {c})")
        remove(os.path.join(tmp, "player_kill"))
        write("player_sleep", "")
        c, out = player_eval("quick", term=True)
        lk2 = open(os.path.join(qd, "player.lock"), "a+")
        try:
            fcntl.flock(lk2, fcntl.LOCK_EX | fcntl.LOCK_NB)
            free = True
        except BlockingIOError:
            free = False
        lk2.close()
        check(c == 143 and until(lambda: not alive("player.pid"), 10),
              f"PE: SIGTERM mid-run: 143, the run ended (got {c})")
        check(os.listdir(snaps) == [] and free, "PE: SIGTERM mid-run: snapshot removed, player lane free")
        remove(os.path.join(tmp, "player_sleep"))
    finally:
        for pid in spawned_pids():
            try:
                os.kill(pid, signal.SIGKILL)
            except OSError:
                pass
        for p in procs:
            if p.poll() is None:
                p.kill()
        for pf in ("long.pid", "slow.pid", "compile.pid"):
            if alive(pf):
                os.kill(int(open(os.path.join(tmp, pf)).read()), signal.SIGKILL)
        if fails:
            print(f"{len(fails)} failed; temp project kept: {tmp}")
        else:
            shutil.rmtree(tmp, ignore_errors=True)
    print("selftest: " + ("all passed" if not fails else f"{len(fails)} FAILED"))
    return 1 if fails else 0


def main():
    ap = argparse.ArgumentParser(description="Editor job queue (see the module docstring).")
    sub = ap.add_subparsers(dest="cmd", required=True)
    s = sub.add_parser("submit")
    s.add_argument("--label", required=True)
    s.add_argument("--minutes", type=float, default=10.0, help="estimate; the job's budget is twice this (5 min at least)")
    s.add_argument("--stage", action="append", metavar="Assets/X.cs=SRC", help="a .cs to write in before the steps")
    s.add_argument("--delete", action="append", metavar="Assets/X.cs", help="a .cs to remove before the steps")
    s.add_argument("steps", nargs="*")
    s = sub.add_parser("window")
    s.add_argument("--minutes", type=float, required=True)
    s.add_argument("--label")
    s = sub.add_parser("await")
    s.add_argument("id")
    s.add_argument("--timeout", type=float, default=4 * 3600)
    sub.add_parser("status")
    sub.add_parser("release")
    s = sub.add_parser("own")
    s.add_argument("sid")
    s.add_argument("minutes", type=float)
    s.add_argument("label", nargs="*")
    s = sub.add_parser("cancel")
    s.add_argument("id")
    s = sub.add_parser("stats")
    s.add_argument("--day")
    s = sub.add_parser("runner")
    s.add_argument("--max-jobs", type=int, default=0)
    s.add_argument("--idle-exit", type=float, default=0)
    s.add_argument("--wait-lock", type=float, default=0, help="seconds to wait for a runner that is leaving")
    sub.add_parser("pause")
    sub.add_parser("resume")
    sub.add_parser("selftest")
    s = sub.add_parser("player-eval")
    s.add_argument("kind", choices=["quick", "full"])
    s.add_argument("--label")
    s.add_argument("--minutes", type=float, default=5.0, help="the build job's estimate (budget twice this)")
    s.add_argument("--build-timeout", type=float, default=4 * 3600, help="seconds to wait for the build job")
    s.add_argument("--max-pressure", type=int, default=2,
                   help="start only at this memory pressure level or lower (2 warn: this Mac with the Editor up; 4 critical)")
    s.add_argument("--pressure-wait", type=float, default=30.0, help="minutes to wait for it, then exit 69")
    s.add_argument("extra", nargs="*", help="after --: passed to player_eval.py run")
    a = ap.parse_args()
    return {"submit": cmd_submit, "window": cmd_window, "await": cmd_await, "status": cmd_status, "cancel": cmd_cancel,
            "stats": cmd_stats, "runner": cmd_runner, "own": cmd_own, "release": cmd_release,
            "pause": cmd_pause, "resume": cmd_resume, "selftest": cmd_selftest, "player-eval": cmd_player_eval}[a.cmd](a)


if __name__ == "__main__":
    sys.exit(main())
