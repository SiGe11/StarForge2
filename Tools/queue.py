#!/usr/bin/env python3
"""Editor job queue for the one shared StarForge Editor (phase Q1 of Art/Source/staged/PLAN_parallel_agents.md).

Sessions submit jobs made of whitelisted Tools/editor.sh steps and wait on ONE background `await`. One runner
(a plain loop, no LLM) runs the jobs one at a time and writes each result. While the runner's heartbeat is live,
.claude/hooks/editor_lock.py refuses direct Editor commands to every session (a live Temp/EDITOR_OWNER only while
no job runs). The runner waits out Temp/QUIET, a window not owned by `queue-runner`, a play mode it did not start,
a compile, a .cs under Assets/ written in the last 10 s, and critical memory pressure.

  queue.py submit --label TEXT [--minutes N] -- STEP [STEP ...]
        STEP = one editor.sh command line: compile | play [here] | stop | state | refresh |
               call StarForge.X.Y | wait StarForge.X.Y [regex] [s] | menu "StarForge/..." | eval quick|full [s]
        e.g. queue.py submit --label "pause speed" --minutes 3 -- play \
               "call StarForge.EditorTools.BugTrials.PauseSpeed" stop
  queue.py await ID [--timeout S]   run it with run_in_background: blocks until the job's result, prints it with
                                    the log's tail and the files that changed while it ran, exits with the
                                    job's code: a failing step's own, or 64 refused by the runner, 65 left
                                    statics dirty, 70 runner error, 75 the runner died mid-job, 130 cancelled
                                    or runner stopped, 142 over its time budget; await's own: 124 timed out
                                    (await again), 3 unknown job
  queue.py status | cancel ID | stats [--day YYYY-MM-DD]
  queue.py runner [--max-jobs N] [--idle-exit S]    the loop, normally in a Terminal tab (closing the tab or
                                    Ctrl-C ends the running step and the play mode it started)
  queue.py selftest                 a fake Editor in a temp project: touches nothing real

The session id comes from $SF_SESSION (set by .claude/hooks/session_ledger.py), never from an argument. Steps are
whitelisted, and the runner checks every job file again before running it (anything can write a file there),
because it executes other sessions' input with the user's rights: a free shell, `call` or `menu` would be
permission laundering. A job file's `session` field is NOT authenticated: nothing may trust it for more than
reports and cancel rights (Q2's ledger claims need a better proof).
Files: .git/sf_queue/ (pending/<id>.json, running.json, results/<id>.json + .log, cancel/<id>, bad/, log.tsv,
RUNNER heartbeat 'pid epoch', WAITING = why the next job has not started). In .git because Unity deletes Temp/ on
quit (the session ledger lives there for the same reason). Mac-only dev tooling."""
import argparse, fcntl, glob, hashlib, json, math, os, re, shlex, shutil, signal, subprocess, sys, tempfile, threading, time
import traceback

TOOLS = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(TOOLS)
PROJ = os.environ.get("SF_QUEUE_PROJECT") or REPO          # selftest: a temp project
TEMP = os.path.join(PROJ, "Temp")
INBOX = os.path.join(TEMP, "AgentInbox")
QDIR = os.path.join(PROJ, ".git", "sf_queue")               # the hook reads the same path
PENDING, RESULTS, CANCEL, BAD = (os.path.join(QDIR, d) for d in ("pending", "results", "cancel", "bad"))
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
MIN_MINUTES = {"full": 40.0, "quick": 10.0}   # eval runs 27-35 / 5-6 min; the budget is twice the estimate
MINUTES = (0.5, 600.0)  # an estimate outside is refused (inf crashed the runner: communicate(timeout=inf))
REFUSED, DIRTY, CRASH, DIED, STOPPED, OVER = 64, 65, 70, 75, 130, 142   # result codes the runner writes
GIT = ["git", "-c", "filter.lfs.process=", "-c", "filter.lfs.clean=cat", "-c", "filter.lfs.required=false",
       "--no-optional-locks"]


def now():
    return time.time()


def hms(t):
    return time.strftime("%H:%M:%S", time.localtime(t))


def short(sid):
    return (sid or "?")[:8]


def ensure():
    for d in (PENDING, RESULTS, CANCEL, BAD):
        os.makedirs(d, exist_ok=True)


def write_json(path, obj):
    tmp = f"{path}.{os.getpid()}.tmp"
    with open(tmp, "w") as f:
        json.dump(obj, f, indent=1)
    os.replace(tmp, path)   # readers never see half a file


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
    return os.environ.get("SF_SESSION") or "user"   # a Terminal tab has no ledger hook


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
             "menu \"StarForge/...\", eval quick|full [s]")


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
        "eval": 1 <= len(rest) <= 2 and rest[0] in ("quick", "full") and (len(rest) < 2 or bool(NUM.fullmatch(rest[1]))),
    }
    if c not in ok:
        return None, f"'{c}' is not a step the queue runs ({STEP_HELP})"
    if not ok[c]:
        return None, f"step {step!r}: wrong arguments ({STEP_HELP})"
    if (c == "menu" and rest[0].startswith("StarForge/Evaluate AI")) or (c == "call" and ".AIEvalMenu." in rest[0]):
        # the menu returns at once and the run goes on in play mode: the runner would stop it at the job's end
        return None, f"step {step!r}: an evaluation is the step `eval quick|full` (it waits for the report)"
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
    if minutes_problem(j["minutes"]):
        return minutes_problem(j["minutes"])
    if finite(j["submitted"]) is None:
        return "bad 'submitted'"
    if not j["steps"]:
        return "no steps"
    for s in j["steps"]:
        _, err = check_step(s)
        if err:
            return err
    return None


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
    ensure()
    jid = f"q{int(now() * 1000)}{os.getpid() % 100:02d}"
    job = {"id": jid, "label": a.label, "session": session(), "minutes": minutes, "steps": steps, "submitted": now()}
    write_json(os.path.join(PENDING, jid + ".json"), job)
    ahead = len(pending_jobs()) - 1 + (1 if read_json(RUNNING) else 0)
    tail = "" if runner_live() else "; no runner is up, so it waits until one starts (python3 Tools/queue.py runner)"
    print(f"{jid} queued, {ahead} ahead{tail}")
    for n in notes:
        print(n)
    print(f"wait with: python3 Tools/queue.py await {jid}   (run_in_background)")
    return 0


def cmd_await(a):
    if not JOB_ID.fullmatch(a.id):
        print(f"await: '{a.id}' is not a job id (q followed by digits)")
        return 2
    jid, t0, res = a.id, now(), os.path.join(RESULTS, a.id + ".json")
    misses, down_since = 0, None
    while True:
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
            print(f"await: {jid} not finished after {a.timeout:.0f} s ({'running' if running else 'waiting'}; await again to keep waiting)")
            return 124
        time.sleep(1)


def cmd_status(a):
    hb = heartbeat()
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
    r = read_json(RUNNING)
    eta = 0.0
    if isinstance(r, dict) and not job_problem(r):
        st = r.get("step")
        i = min(st if isinstance(st, int) and not isinstance(st, bool) and st >= 0 else 0, len(r["steps"]) - 1)
        el = now() - (finite(r.get("started")) or now())
        eta += max(0.0, r["minutes"] * 60 - el)
        print(f"running: {r['id']} '{r['label']}' ({short(r['session'])}) step {i + 1}/{len(r['steps'])} `{r['steps'][i]}`, "
              f"{el:.0f} s in, est {r['minutes']:.0f} min")
    jobs = pending_jobs()
    for j in jobs:
        print(f"waiting: {j['id']} '{j['label']}' ({short(j['session'])}) est {j['minutes']:.0f} min, queued "
              f"{now() - j['submitted']:.0f} s ago, starts in ~{eta / 60:.0f} min")
        eta += j["minutes"] * 60
    try:
        bad = len([n for n in os.listdir(PENDING) if n.endswith(".json")]) - len(jobs)
    except OSError:
        bad = 0
    if bad > 0:
        print(f"{bad} invalid job file(s) waiting: the runner refuses them")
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
    return s


class Runner:
    def __init__(self, max_jobs, idle_exit):
        self.max_jobs, self.idle_exit = max_jobs, idle_exit
        self.stopping = threading.Event()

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
        """A step a hard-killed runner left (its own session outlives the runner): end its group if the leader is
        still an Editor command (a pid reused since is someone else's). True when one was ended."""
        try:
            cmd = subprocess.run(["ps", "-o", "command=", "-p", str(pgid)], capture_output=True, text=True,
                                 timeout=5).stdout
        except (OSError, subprocess.SubprocessError):
            return False
        if not cmd.strip() or os.path.basename(EDITOR[-1]) not in cmd:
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
                    os.kill(pgid, 0)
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
        if age < 10:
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
        # a window granted between blocked() and running.json passed the hook as its owner's: give way to it
        o = lock_live("EDITOR_OWNER")
        if lock_live("QUIET") or (o and o[0] != "queue-runner"):
            remove(RUNNING)
            return None
        if not remove(os.path.join(PENDING, job["id"] + ".json")):
            remove(RUNNING)     # cancelled the same instant: `cancel` wrote its result
            return STOPPED
        caff = self.keep_awake()
        try:
            code, note = self.run_steps(job, t0)
        finally:
            if caff:
                caff.terminate()
        job.pop("pgid", None)
        job["changed"] = changed_between(files0, snapshot()[1])
        write_result(job, code, note, t0, now())
        remove(RUNNING)
        remove(os.path.join(CANCEL, job["id"]))
        return code

    def run_steps(self, job, t0):
        code, notes = 0, []
        with open(os.path.join(RESULTS, job["id"] + ".log"), "w") as log:
            log.write(f"[queue] {job['id']} '{job['label']}' from {short(job['session'])}, tree {job['tree']}, started {hms(t0)}\n")
            before, set0 = self.check_statics(log, "before")
            deadline = t0 + max(300.0, job["minutes"] * 120.0)
            for i, step in enumerate(job["steps"]):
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
                c, out = self.ed(argv, left, on_start=lambda pid: self.note_step(job, pid))
                job.pop("pgid", None)   # ended: a pid reused later is someone else's
                write_json(RUNNING, job)
                log.write(out.rstrip() + f"\n[queue] exit {c}, {now() - ts:.1f} s\n")
                log.flush()
                if c != 0:
                    code = c
                    notes.append(f"step {i + 1} `{step}` " + ("over the job's time budget" if c == OVER else f"exit {c}"))
                    break
            if os.environ.get("SF_QUEUE_SELFTEST_CRASH") == job["label"]:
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
                ended = now() - prev[1] if prev else now()     # the last beat, not this start
                write_result(stub, DIED, note, finite(r.get("started")), ended)
                print(f"{hms(now())} recovered {stub['id']} '{stub['label']}' (exit 75)")
                remove(RUNNING)
            else:
                self.quarantine_running("names no job")
        for d in (RESULTS, CANCEL, BAD):
            for n in os.listdir(d):
                p = os.path.join(d, n)
                try:
                    if now() - os.stat(p).st_mtime > KEEP:
                        os.remove(p)
                except OSError:
                    pass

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
                self.write_beat()
            except OSError:
                try:
                    ensure()
                    self.write_beat()
                except OSError:
                    pass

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
        try:
            fcntl.flock(lockf, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except OSError:
            hb = heartbeat()
            print(f"a runner is already up{f' (pid {hb[0]})' if hb else ''}")
            return 1
        prev = heartbeat()          # a dead runner's last beat, read before this one overwrites it
        self.write_beat()
        threading.Thread(target=self.beat, daemon=True).start()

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
                        print(f"{hms(now())} idle for {self.idle_exit:.0f} s: runner exits")
                        return 0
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
            self.stopping.set()
            self.set_waiting(None)
            remove(HEARTBEAT)


def cmd_runner(a):
    return Runner(a.max_jobs, a.idle_exit).run()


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
if c == "call":
    m = a[1]
    if m.endswith("BugTrials.Statics"):
        print(f"ok\nCommander.Suspended={flag('dirty')} Unit.StickyTargets=False timeScale=1 trials running 0 "
              f"playing={playing()}; match settings: nothing saved; now: spectate {flag('spectate')}, fixedSeed False, "
              f"seed {int(time.time()) % 1000}, mapSeed 0, memory True, difficulty Commander; "
              f"night force={1 if flag('night') else -1} darkening at=-1"); sys.exit(0)
    if m == "StarForge.Fake.Night": setf("night", True); print("ok\nnight forced"); sys.exit(0)
    if m == "StarForge.Fake.Spectate": setf("spectate", True); print("ok\nspectate on"); sys.exit(0)
    if m == "StarForge.Fake.Write":
        open(os.path.join(d, "Assets", "gen.txt"), "w").write(str(time.time())); print("ok\nwrote"); sys.exit(0)
    if m == "StarForge.Fake.Fail": print("error\nboom"); sys.exit(1)
    if m == "StarForge.Fake.Dirty": setf("dirty", True); print("ok\ndirty set"); sys.exit(0)
    if m == "StarForge.Fake.EnterPlay": setf("playing", True); print("ok\nplay entered by a call"); sys.exit(0)
    if m in ("StarForge.Fake.Slow", "StarForge.Fake.Long"):
        open(os.path.join(d, m.split(".")[-1].lower() + ".pid"), "w").write(str(os.getpid()))
        time.sleep(3 if m.endswith("Slow") else 60); print("ok\nslow done"); sys.exit(0)
    print("ok\n" + m + " done"); sys.exit(0)
print("ok"); sys.exit(0)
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
    env = dict(os.environ, SF_QUEUE_PROJECT=tmp, FAKE_DIR=tmp, SF_QUEUE_NO_RAM_GUARD="1", SF_QUEUE_NO_CAFFEINATE="1",
               SF_QUEUE_SELFTEST_CRASH="X",
               SF_QUEUE_EDITOR=f"{shlex.quote(sys.executable)} {shlex.quote(fake)}")
    me = [sys.executable, os.path.abspath(__file__)]
    qd = os.path.join(tmp, ".git", "sf_queue")
    procs = []

    def q(*args, sid="sessA", timeout=120):
        p = subprocess.run(me + list(args), env=dict(env, SF_SESSION=sid), capture_output=True, text=True, timeout=timeout)
        return p.returncode, p.stdout + p.stderr

    def runner(*args):
        p = subprocess.Popen(me + ["runner", *args], env=dict(env, SF_SESSION="runner"), stdout=subprocess.PIPE,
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

    def hook_says(cmd, sid):
        ev = json.dumps({"session_id": sid, "tool_name": "Bash", "tool_input": {"command": cmd}})
        return subprocess.run([sys.executable, hook], input=ev, env=dict(os.environ, CLAUDE_PROJECT_DIR=tmp),
                              capture_output=True, text=True, timeout=10).returncode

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
        check(hook_says("Tools/editor.sh play", "sessX") == 0, "hook: no runner, no queue mode")
        ra, rb = (read_json(os.path.join(qd, "results", ids[k] + ".json")) for k in ("A", "B"))
        check(ra["started"] < rb["started"], "first in, first out")
        check(rb["started"] - ra["ended"] < 5, f"gap between jobs {rb['started'] - ra['ended']:.1f} s (< 5)")
        check(calls.count("BugTrials.Statics") == 8, "statics read before and after each of the 4 jobs that ran")
        c, out = q("stats")
        check("4 jobs ran (2 ok, 2 failed), 8 not run" in out, "stats counts the day")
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
    finally:
        for p in procs:
            if p.poll() is None:
                p.kill()
        for pf in ("long.pid", "slow.pid"):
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
    s.add_argument("steps", nargs="+")
    s = sub.add_parser("await")
    s.add_argument("id")
    s.add_argument("--timeout", type=float, default=4 * 3600)
    sub.add_parser("status")
    s = sub.add_parser("cancel")
    s.add_argument("id")
    s = sub.add_parser("stats")
    s.add_argument("--day")
    s = sub.add_parser("runner")
    s.add_argument("--max-jobs", type=int, default=0)
    s.add_argument("--idle-exit", type=float, default=0)
    sub.add_parser("selftest")
    a = ap.parse_args()
    return {"submit": cmd_submit, "await": cmd_await, "status": cmd_status, "cancel": cmd_cancel, "stats": cmd_stats,
            "runner": cmd_runner, "selftest": cmd_selftest}[a.cmd](a)


if __name__ == "__main__":
    sys.exit(main())
