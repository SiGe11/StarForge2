#!/usr/bin/env python3
"""The AI evaluation in a built player, outside the shared Editor (headless-eval plan, part B).

  python3 Tools/player_eval.py run quick|full [--app Builds/eval/StarForge.app] [--runs DIR]
                                [--timeout S] [--nographics] [--keep] [--loose field,nav,islands] [--detail STEP] [--drawn]
                                [--resume RUN_DIR]
  python3 Tools/player_eval.py diff REPORT_A REPORT_B
  python3 Tools/player_eval.py trace REPORT_A REPORT_B
  python3 Tools/player_eval.py summary REPORT

`run` needs a player built by `editor.sh call StarForge.EditorTools.BuildMac.BuildEval` (Mono, its own folder,
never the user's Builds/Quenchstone.app). It APFS-clones that app into a run folder (a later build cannot replace a
running eval's binary), gives the copy its own bundle id (com.starforge.eval, re-signed ad hoc) so the engine's
PlayerPrefs writes (session counters, Screenmanager keys) land in that id's plist and never in the user's
com.starforge.game.plist, and runs it with -batchmode -sfeval -sfevalout -logFile at low priority (Tools/background_run.py:
beside the user's work; `queue.py pause` stops it where it stands, `queue.py resume` goes on), /usr/bin/time -l, a watchdog
that counts only its running time, and `caffeinate -i` (no idle sleep; the display may go dark). It prints the report's summary, exit code, wall time, peak RSS, exceptions in
the log, and whether the user's prefs, the AI memory file and the Editor's default report stayed unchanged.
A run stopped part-way (SIGTERM, the watchdog, a crash) keeps its clone and the player's per-game journal
(report.journal/) and prints how to go on: `run KIND --resume RUN_DIR` launches the same clone with the same flags
and -sfevalresume, the journal's games count as played, the interrupted game is played again from its start, and the
player refuses (exit 5) a journal of other code or settings. Run it in the background. A pre-flight (Tools/preflight.py player) runs first; refused: exit 68, nothing launched.
Exit: the player's code, or 124 for the watchdog, 3 for a
check that failed (exceptions, isolation unproven, the user's prefs, AI memory or the Editor's report
changed by no other writer, report missing or unparsed), 128+N when the player died of signal N.
--nographics is not usable yet: View code that needs instancing or compute throws ~54,000 times a Quick.

`diff` compares two reports game by game: the per-game lines (the one wall-clock field stripped), the first
checksum mark at which the worlds differ, and wins and lengths per opponent; with both reports' traces
(report.trace.txt beside each, written by every run since 2026-12-04) it adds the first step they part at.
`trace` compares the traces alone, step by step: the first step whose exact world sum differs, what landed on the
wall clock round it, and which units differ there when it lies in both traces' per-unit window (--detail STEP on
`run` moves that window to the step, in every game). --loose leaves those inputs on the wall clock (the eval pins
them to the step: GameWorld.Repeatable), to show which of them breaks repeatability.
"""
import argparse, glob, hashlib, json, os, plistlib, re, shlex, shutil, signal, subprocess, sys, tempfile, time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "Tools"))
import background_run
EVAL_ID = "com.starforge.eval"
USER_ID = "com.starforge.game"
# productName names the save folder: Quenchstone since 2026-12-04 (the game's title), StarForge before. Both are
# watched: a build from before the rename (an eval build too, until rebuilt) still writes under StarForge/StarForge.
DATAS = [os.path.expanduser("~/Library/Application Support/StarForge/" + p) for p in ("Quenchstone", "StarForge")]
MEMORIES = [os.path.join(d, "starforge_ai_memory.json") for d in DATAS]
DEFAULT_REPORTS = [os.path.join(d, "starforge_ai_eval.txt") for d in DATAS]
WATCHED = MEMORIES + DEFAULT_REPORTS
# The user's game (Quenchstone.app since 2026-12-04) and the eval builds (StarForge.app), any copy of either.
PLAYERS = r"(Quenchstone|StarForge)\.app/Contents/MacOS/(Quenchstone|StarForge)"
EXC = re.compile(r"^([A-Za-z.+]*Exception|Unhandled Exception)(:| )")
# Per-game fields that read the wall clock, not the game: two identical games differ there.
WALLCLOCK = re.compile(r" \(longest [0-9.]+ ms\)")


def digest(path):
    try:
        with open(path, "rb") as f:
            return hashlib.sha1(f.read()).hexdigest()
    except FileNotFoundError:
        return "absent"


def user_prefs():
    """Every key of the user's game prefs, the engine's unity.* ones too, read through cfprefsd (`defaults export`:
    the plist file may lag behind it). The clone writes only its own domain, so any change here is someone else's."""
    r = subprocess.run(["defaults", "export", USER_ID, "-"], capture_output=True)
    if r.returncode != 0 or not r.stdout:
        return {}
    try:
        return plistlib.loads(r.stdout)
    except Exception:
        return {"<unreadable>": r.stdout}


def eval_sessions():
    """The clone domain's launch counter: it must rise, or the isolation is unproven (the engine wrote elsewhere)."""
    r = subprocess.run(["defaults", "read", EVAL_ID, "unity.player_session_count"], capture_output=True, text=True)
    try:
        return int(r.stdout.strip())
    except ValueError:
        return 0


def his_game(others):
    """One of them with a window: his own game, which may save a match or a setting of his at any time."""
    return [o for o in others if "-batchmode" not in o]


def other_games(run_dir):
    """Players of the game running now that are not this run's clone (the user's game, another run)."""
    r = subprocess.run(["pgrep", "-fl", PLAYERS], capture_output=True, text=True)
    return [l for l in r.stdout.splitlines() if run_dir not in l and "/usr/bin/time" not in l]


def writer_of(report):
    """Who last wrote the shared default report, by its clock line (Editor or player)."""
    try:
        for line in open(report, errors="replace"):
            if line.startswith("clock:"):
                return "an Editor evaluation" if ", Editor," in line else "a player"
    except FileNotFoundError:
        return "nobody (deleted)"
    return "an unknown writer"


def tree_stamp():
    head = subprocess.run(["git", "-C", ROOT, "rev-parse", "--short", "HEAD"], capture_output=True, text=True).stdout.strip()
    dirty = subprocess.run(["git", "-C", ROOT, "status", "--porcelain", "--", "Assets"], capture_output=True, text=True).stdout
    return f"{head} + dirty Assets {hashlib.sha1(dirty.encode()).hexdigest()[:10]} ({len(dirty.splitlines())} paths)"


def prepare(app, dest):
    """APFS clone of the built app with its own bundle id, re-signed ad hoc (the id is sealed in the signature)."""
    if os.path.exists(dest):
        shutil.rmtree(dest)
    os.makedirs(os.path.dirname(dest), exist_ok=True)
    subprocess.run(["cp", "-cR", app, dest], check=True)
    subprocess.run(["plutil", "-replace", "CFBundleIdentifier", "-string", EVAL_ID, os.path.join(dest, "Contents", "Info.plist")], check=True)
    subprocess.run(["codesign", "--force", "--deep", "--sign", "-", dest], check=True, capture_output=True)
    return executable(dest)


def executable(app):
    """The bundle's executable, named after productName (StarForge, Quenchstone since 2026-12-04), not the folder."""
    with open(os.path.join(app, "Contents", "Info.plist"), "rb") as f:
        return os.path.join(app, "Contents", "MacOS", plistlib.load(f)["CFBundleExecutable"])


def report_summary(path):
    """The report's lines before 'per game:'."""
    out = []
    for line in open(path, errors="replace"):
        if line.startswith("per game:"):
            break
        out.append(line.rstrip("\n"))
    return out


def parse_report(path):
    """(game lines {key: line}, checksums {key: [(t, sum)]}, header lines)."""
    games, sums, section = {}, {}, None
    for line in open(path, errors="replace"):
        line = line.rstrip("\n")
        if line.startswith("per game:"):
            section = "games"; continue
        if line.startswith("checksums"):
            section = "sums"; continue
        if section == "games":
            m = re.match(r"\[AIEval\] vs (\w+) game (\d+):", line)
            if m:
                games[f"{m.group(1)} {m.group(2)}"] = line
        elif section == "sums":
            m = re.match(r"vs (\w+) game (\d+):(.*)", line)
            if m:
                sums[f"{m.group(1)} {m.group(2)}"] = [tuple(x.split(":")) for x in m.group(3).split()]
    return games, sums, report_summary(path)


def game_result(line):
    m = re.search(r": (AI won|AI lost|draw|time cap) at (\d+)s", line)
    return (m.group(1), int(m.group(2))) if m else ("?", 0)


def cmd_diff(a, b):
    ga, sa, ha = parse_report(a)
    gb, sb, hb = parse_report(b)
    print(f"A: {a}\n   {next((l for l in ha if l.startswith('clock:')), '')}\nB: {b}\n   {next((l for l in hb if l.startswith('clock:')), '')}")
    same = 0
    for key in sorted(set(ga) | set(gb), key=lambda k: (k.split()[0], int(k.split()[1]))):
        la, lb = ga.get(key), gb.get(key)
        if la is None or lb is None:
            print(f"{key:12} only in {'A' if lb is None else 'B'}"); continue
        ra, rb = game_result(la), game_result(lb)
        identical = WALLCLOCK.sub("", la) == WALLCLOCK.sub("", lb)
        same += identical
        part = "-"
        xa, xb = sa.get(key, []), sb.get(key, [])
        for i, (pa, pb) in enumerate(zip(xa, xb)):
            if pa != pb:
                part = f"{pa[0]}s" + (f" (last equal {xa[i - 1][0]}s)" if i else " (first mark)"); break
        else:
            if len(xa) != len(xb): part = f"after {min(len(xa), len(xb)) * 10}s (one game ran on)"
            elif not xa: part = "no checksums"
        print(f"{key:12} A {ra[0]:8} {ra[1]:4}s | B {rb[0]:8} {rb[1]:4}s | line {'IDENTICAL' if identical else 'differs  '} | worlds part at {part}")
    print(f"identical games: {same} of {len(set(ga) & set(gb))}")
    if os.path.exists(trace_path(a)) and os.path.exists(trace_path(b)):
        print("--- traces (exact, every step)")
        cmd_trace(a, b)
    return 0


def trace_path(report):
    return os.path.splitext(report)[0] + ".trace.txt"


def load_trace(report):
    """[(game header, {step: (sum, marks, {unit id: 'sum:x,z:order'} or None)})] from a report's trace."""
    games, cur = [], None
    with open(trace_path(report), errors="replace") as f:
        for line in f:
            if line.startswith("game "):
                cur = {}; games.append((line.strip(), cur)); continue
            if not line.startswith("s") or cur is None:
                continue
            parts = line.split()
            step, h = int(parts[0][1:]), parts[1]
            units = {p.split(":", 1)[0]: p.split(":", 1)[1] for p in parts[2:] if ":" in p}
            marks = [p for p in parts[2:] if ":" not in p]
            cur[step] = (h, marks, units or None)
    return games


def probe(sa, sb, first):
    """Which of the probe's prints parts first, up to the step the world sums part at: the influence fields built
    (fh=, every step), and inside the per-unit window the NavMesh (nm=), an agent's path state, a unit itself."""
    def mark(m, key):
        return next((x for x in m if x.startswith(key)), None)

    def agents(u):
        return {k: v.rsplit(":", 1)[1] for k, v in u.items() if v.count(":") >= 3}

    def own(u):
        return {k: (v.rsplit(":", 1)[0] if v.count(":") >= 3 else v) for k, v in u.items()}

    found, last = {}, {}   # last: the last step a part was compared on (printed on both sides)
    for s in range(first + 1):
        ma, mb = sa[s][1], sb[s][1]
        fa, fb = mark(ma, "fh="), mark(mb, "fh=")
        if fa or fb:
            last["field"] = s
            if "field" not in found and fa != fb:
                found["field"] = (s, "")
        ua, ub = sa[s][2], sb[s][2]
        if ua is None or ub is None:
            continue
        na, nb = mark(ma, "nm="), mark(mb, "nm=")
        if na or nb:
            last["navmesh"] = s
            if "navmesh" not in found and na != nb:
                found["navmesh"] = (s, "")
        for key, part in (("agent", agents), ("unit", own)):
            pa, pb = part(ua), part(ub)
            if not pa and not pb:
                continue
            last[key] = s
            if key in found:
                continue
            diff = [u for u in sorted(set(pa) | set(pb), key=int) if pa.get(u) != pb.get(u)]
            if diff:
                found[key] = (s, " units " + " ".join(diff[:8]) + (" ..." if len(diff) > 8 else ""))
    for key in sorted(("field", "navmesh", "agent", "unit"), key=lambda k: found.get(k, (first + 1,))[0]):
        if key in found:
            s, more = found[key]
            print(f"   probe {key:8} first differs at s{s}{more}")
        elif key in last:
            print(f"   probe {key:8} equal where printed, last s{last[key]}")
        else:
            print(f"   probe {key:8} not printed up to s{first}" + ("" if key == "field" else " (printed only with --detail)"))


def cmd_trace(a, b):
    """The first step each game's exact world sums part at, what landed on the wall clock round it, and who."""
    ta, tb = load_trace(a), load_trace(b)
    parted = 0
    for (ha, sa), (hb, sb) in zip(ta, tb):
        name = ha[5:] if ha == hb else f"{ha[5:]} / {hb[5:]}"
        n = min(len(sa), len(sb))
        first = next((s for s in range(n) if sa[s][0] != sb[s][0]), None)
        if first is None:
            more = "" if len(sa) == len(sb) else f", then only {'A' if len(sa) > len(sb) else 'B'} ran on ({len(sa)} vs {len(sb)} steps)"
            print(f"{name}: identical for all {n} steps{more}")
            continue
        parted += 1
        print(f"{name}: part at step {first} (match time {first * 0.1:.1f} s)")
        for s in range(max(0, first - 3), min(n, first + 2)):
            print(f"   s{s:<6} A {sa[s][0]} {' '.join(sa[s][1]):14} B {sb[s][0]} {' '.join(sb[s][1])}")
        probe(sa, sb, first)
        ua, ub = sa[first][2], sb[first][2]
        if ua is None or ub is None:
            print(f"   (step {first} is outside the per-unit window: run again with --detail {max(0, first - 20)})")
            continue
        diff = [u for u in sorted(set(ua) | set(ub), key=int) if ua.get(u) != ub.get(u)]
        print(f"   units differing at step {first}: {len(diff)}")
        for u in diff[:12]:
            print(f"     {u:>5} A {ua.get(u, '-')}  B {ub.get(u, '-')}")
    if len(ta) != len(tb):
        print(f"games traced: A {len(ta)}, B {len(tb)}")
    print(f"games parted: {parted} of {min(len(ta), len(tb))}")
    return 0


def journal_games(run_dir):
    """Games in a run's journal (report.journal/, AIEvalRunner.Journal.cs), or None with no journal."""
    j = os.path.join(run_dir, "report.journal")
    if not os.path.exists(os.path.join(j, "head.json")):
        return None
    return sum(1 for f in os.listdir(j) if f.startswith("game_") and f.endswith(".json"))


def resumable(run_dir, kind):
    """A stopped run keeps its clone (the same build is what a resume needs) and says how to go on."""
    n = journal_games(run_dir)
    if not n or not os.path.isdir(os.path.join(run_dir, "StarForge.app")):    # no game finished: nothing worth a ~260 MB clone
        return False
    print(f"resumable: {n} of {4 if kind == 'quick' else 20} games in {run_dir}/report.journal; go on with "
          f"`python3 Tools/queue.py player-eval {kind} -- --resume {run_dir}` (the interrupted game is played again from "
          f"its start; delete the folder to drop it)", flush=True)
    return True


def cmd_run(args):
    kind = args.kind
    resume = os.path.abspath(args.resume) if args.resume else None
    if resume and (args.loose or args.detail is not None or args.engine or args.nographics or args.drawn):
        print("--resume launches the run's own flags (launch.json): --loose, --detail, --drawn, --engine and --nographics are not taken"); return 2
    if resume:
        # The run's own clone and command line: a resume never mixes two builds (the player checks the journal too).
        try:
            with open(os.path.join(resume, "launch.json")) as f:
                launch = json.load(f)
        except (OSError, ValueError):
            print(f"nothing to resume in {resume}: no launch.json (a run from before resume support?)"); return 2
        if launch.get("kind") != kind:
            print(f"{resume} is a {launch.get('kind')} run, not {kind}"); return 2
        if journal_games(resume) is None or not os.path.isdir(os.path.join(resume, "StarForge.app")):
            print(f"nothing to resume in {resume}: its journal or its app clone is gone"); return 2
        app = os.path.join(resume, "StarForge.app")
    else:
        app = os.path.abspath(args.app)
    if not os.path.isdir(app):
        print(f"no player at {app}: editor.sh call StarForge.EditorTools.BuildMac.BuildEval"); return 2
    # Pre-flight (backlog 68): a keep-awake for this script's whole life (the player's own follows below), then the
    # checks; refused (68) before any clone is made. Its line goes into run.txt with the rest.
    hold = subprocess.Popen(["caffeinate", "-i", "-w", str(os.getpid())], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    try:
        import preflight
        pf_code, pf_lines = preflight.check("player", hold=os.getpid(), fix=True)
    except Exception as e:      # a broken check must not read as a refusal or a failed run: go on, and say so
        pf_code, pf_lines = 0, [f"preflight: not run ({type(e).__name__}: {e})"]
    if pf_code:                 # otherwise its lines print with the run's info below
        print("\n".join(pf_lines), flush=True)
        hold.terminate()
        return pf_code
    # Clones a stopped run kept for its resume, past three days: the run folder (report, logs, journal) stays.
    for old in glob.glob(os.path.join(os.path.abspath(args.runs), "*", "StarForge.app")):
        try:
            if os.path.dirname(old) != resume and time.time() - os.path.getmtime(os.path.dirname(old)) > 3 * 86400:
                shutil.rmtree(old, ignore_errors=True)
        except OSError:
            pass
    if resume:
        run_dir = resume
        exe = executable(app)
        report, log = os.path.join(run_dir, "report.txt"), os.path.join(run_dir, "player.log")
        if os.path.exists(log):     # each segment's log kept: exceptions are counted over all of them
            seg = 1
            while os.path.exists(os.path.join(run_dir, f"player.seg{seg}.log")):
                seg += 1
            os.replace(log, os.path.join(run_dir, f"player.seg{seg}.log"))
        # The saved flags, with the exe, report and log of this folder (it may have been moved since).
        cmd = list(launch["cmd"])
        cmd[0] = exe
        for flag, path in (("-sfevalout", report), ("-logFile", log)):
            if flag in cmd and cmd.index(flag) + 1 < len(cmd):
                cmd[cmd.index(flag) + 1] = path
        cmd.append("-sfevalresume")
    else:
        stamp = time.strftime("%Y%m%d-%H%M%S")
        run_dir = os.path.abspath(os.path.join(args.runs, f"{stamp}-{kind}"))
        os.makedirs(run_dir)
        exe = prepare(app, os.path.join(run_dir, "StarForge.app"))
        report, log = os.path.join(run_dir, "report.txt"), os.path.join(run_dir, "player.log")
        cmd = [exe, "-batchmode"] + (["-nographics"] if args.nographics else []) + \
              ["-sfeval", kind, "-sfevalout", report, "-logFile", log] + \
              (["-sfevalloose", args.loose] if args.loose else []) + (["-sfevaldetail", str(args.detail)] if args.detail is not None else []) + (["-sfevaldrawn"] if args.drawn else []) + shlex.split(args.engine)
        with open(os.path.join(run_dir, "launch.json"), "w") as f:     # what --resume launches again
            json.dump({"kind": kind, "cmd": cmd}, f)
    # The scripts' assembly dates the build: a cached rebuild leaves Info.plist as it was.
    built = os.path.join(app, "Contents", "Resources", "Data", "Managed", "Assembly-CSharp.dll")
    if not os.path.exists(built):
        built = executable(app)
    info = [f"run: {kind}, {' '.join(cmd[1:])}", f"tree: {tree_stamp()}", f"app: {app} built {time.ctime(os.path.getmtime(built))}"] + pf_lines
    if resume:
        info.append(f"resume: {journal_games(run_dir)} games in the journal; the player goes on at the first one missing")
    batt = subprocess.run(["pmset", "-g", "batt"], capture_output=True, text=True).stdout.strip().splitlines()
    info.append("battery: " + " | ".join(l.strip() for l in batt[1:]))
    print("\n".join(info), flush=True)
    t0 = time.time()
    # SIGTERM/SIGHUP (a stopped background task, a closed terminal) end the script by an exception, so the
    # player -- in its own session, which no signal to this process reaches -- is killed below either way.
    def stop(sig, _frame):
        raise SystemExit(128 + sig)
    for sig in (signal.SIGTERM, signal.SIGHUP):
        signal.signal(sig, stop)
    hold.terminate()          # background_run.wait keeps the Mac awake from here on, but not through a pause
    background_run.hold()
    # What the run must leave alone, as it is after a pause: he may have played in it.
    before_prefs, before_files, before_sessions = user_prefs(), {p: digest(p) for p in WATCHED}, eval_sessions()
    others = other_games(run_dir)
    look = lambda: others.extend(o for o in other_games(run_dir) if o not in others)
    said = tempfile.TemporaryFile("w+", errors="replace")     # a file, not a pipe: background_run.wait reads nothing
    p = subprocess.Popen(["/usr/bin/time", "-l"] + background_run.low(cmd), stdout=said, stderr=subprocess.STDOUT, text=True, start_new_session=True)
    try:
        code = background_run.wait(p, args.timeout, look=look)
        if code is None:
            os.killpg(p.pid, signal.SIGKILL)
            p.wait()
            code = 124
        said.seek(0)
        out = said.read()
    except BaseException:
        try:
            os.killpg(p.pid, signal.SIGKILL)
        except ProcessLookupError:
            pass
        if not resumable(run_dir, kind) and not args.keep:
            shutil.rmtree(os.path.join(run_dir, "StarForge.app"), ignore_errors=True)
        raise
    crashed = code < 0   # /usr/bin/time dies of the signal that killed the player
    if crashed:
        code = 128 - code
    wall = time.time() - t0
    rss = re.search(r"(\d+)\s+maximum resident set size", out or "")
    peak = re.search(r"(\d+)\s+peak memory footprint", out or "")
    exc = 0
    for lg in [log] + sorted(glob.glob(os.path.join(run_dir, "player.seg*.log"))):    # a resumed run's earlier segments too
        if os.path.exists(lg):
            with open(lg, errors="replace") as f:
                exc += sum(1 for l in f if EXC.match(l))
    info.append(f"exit {code}, wall {wall:.0f} s, peak RSS {int(rss.group(1)) / 2**20:.0f} MB" if rss else f"exit {code}, wall {wall:.0f} s, no RSS read")
    if peak: info[-1] += f", peak footprint {int(peak.group(1)) / 2**20:.0f} MB"
    info.append(f"exceptions in the log: {exc}")
    if crashed:
        info.append(f"the player was killed by signal {code - 128}")
    failed = ["exceptions"] if exc else []   # an evaluation is clean or it is no gate (-nographics: View code throws)
    sessions = eval_sessions()
    info.append(f"isolation: {EVAL_ID} launches {before_sessions} -> {sessions}" + ("" if sessions > before_sessions else " UNPROVEN (the engine's launch keys went elsewhere?)"))
    if sessions <= before_sessions: failed.append("isolation")
    look()
    after_prefs, after_files = user_prefs(), {p: digest(p) for p in WATCHED}
    changed = sorted(k for k in set(before_prefs) | set(after_prefs) if before_prefs.get(k) != after_prefs.get(k))
    if not changed:
        info.append(f"user prefs ({USER_ID}, every key): unchanged")
    elif others:
        info.append(f"user prefs ({USER_ID}): changed ({', '.join(changed)}) while another StarForge ran: {'; '.join(others)}")
    else:
        info.append(f"user prefs ({USER_ID}): CHANGED {', '.join(changed)}"); failed.append("prefs")
    if all(before_files[m] == after_files[m] for m in MEMORIES):
        info.append("AI memory: unchanged")
    elif his_game(others):
        info.append("AI memory: changed while his own game ran (this player has it off)")
    else:
        info.append("AI memory: CHANGED (this player, or the Editor or the user's game saving a match meanwhile)"); failed.append("memory")
    moved = [r for r in DEFAULT_REPORTS if before_files[r] != after_files[r]]
    if not moved:
        info.append("Editor's default report: unchanged")
    else:
        who = writer_of(moved[0])
        info.append(f"Editor's default report: changed by {who}" + ("" if who == "an Editor evaluation" else " (this player?)"))
        if who != "an Editor evaluation": failed.append("default report")
    if os.path.exists(report):
        sys.path.insert(0, os.path.join(ROOT, "Tools"))
        try:
            import plan_compare
            n = len(plan_compare.games(report))
        except Exception as e:  # the parse is the check
            n = -1; info.append(f"plan_compare could not parse: {e}")
        want = 4 if kind == "quick" else 20
        info.append(f"plan_compare.games: {n} of {want} games parsed")
        if n != want: failed.append("parse")
        info.append("--- report")
        info += report_summary(report)
    else:
        info.append("NO REPORT"); failed.append("report")
    text = "\n".join(info)
    with open(os.path.join(run_dir, "run.txt"), "w") as f:
        f.write(text + "\n--- time -l\n" + (out or ""))
    print(text)
    print(f"run folder: {run_dir}")
    if code == 5:
        print("the player refused the resume (other code or settings than the journal's: its log says which)")
    kept = not os.path.exists(report) and resumable(run_dir, kind)
    if not args.keep and not kept:
        shutil.rmtree(os.path.join(run_dir, "StarForge.app"), ignore_errors=True)   # the clone; report and log stay
    if code != 0:
        return code
    return 3 if failed else 0


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="cmd", required=True)
    r = sub.add_parser("run")
    r.add_argument("kind", choices=["quick", "full"])
    r.add_argument("--app", default=os.path.join(ROOT, "Builds", "eval", "StarForge.app"))
    r.add_argument("--runs", default=os.path.join(ROOT, "Builds", "eval", "runs"))
    r.add_argument("--timeout", type=float, default=None, help="seconds (default 2400 quick, 9000 full)")
    r.add_argument("--nographics", action="store_true", help="mode 2 of the plan (E4)")
    r.add_argument("--keep", action="store_true", help="keep the run's app clone")
    r.add_argument("--loose", help="inputs left on the wall clock: field, nav, islands (comma list)")
    r.add_argument("--detail", type=int, default=None, help="the trace's per-unit window starts at this step, with each agent's path state and a NavMesh print (costly); without it the window is steps 0-149, unit sums only")
    r.add_argument("--drawn", action="store_true", help="leave the display work on (the A/B of Undrawn.cs)")
    r.add_argument("--resume", metavar="RUN_DIR", help="go on with a run stopped part-way (its own clone, flags and journal; the interrupted game is played again from its start)")
    r.add_argument("--engine", default="", help="engine arguments passed through, e.g. \"-job-worker-count 0\"")
    d = sub.add_parser("diff")
    d.add_argument("a"); d.add_argument("b")
    t = sub.add_parser("trace")
    t.add_argument("a"); t.add_argument("b")
    s = sub.add_parser("summary")
    s.add_argument("report")
    args = ap.parse_args()
    if args.cmd == "run":
        if args.timeout is None:
            args.timeout = 2400 if args.kind == "quick" else 9000
        return cmd_run(args)
    if args.cmd == "diff":
        return cmd_diff(args.a, args.b)
    if args.cmd == "trace":
        return cmd_trace(args.a, args.b)
    print("\n".join(report_summary(args.report)))
    return 0


if __name__ == "__main__":
    sys.exit(main())
