#!/usr/bin/env python3
"""The AI evaluation in a built player, outside the shared Editor (headless-eval plan, part B).

  python3 Tools/player_eval.py run quick|full [--app Builds/eval/StarForge.app] [--runs DIR]
                                [--timeout S] [--nographics] [--keep]
  python3 Tools/player_eval.py diff REPORT_A REPORT_B
  python3 Tools/player_eval.py summary REPORT

`run` needs a player built by `editor.sh call StarForge.EditorTools.BuildMac.BuildEval` (Mono, its own folder,
never the user's Builds/StarForge.app). It APFS-clones that app into a run folder (a later build cannot replace a
running eval's binary), gives the copy its own bundle id (com.starforge.eval, re-signed ad hoc) so the engine's
PlayerPrefs writes (session counters, Screenmanager keys) land in that id's plist and never in the user's
com.starforge.game.plist, and runs it with -batchmode -sfeval -sfevalout -logFile under caffeinate,
/usr/bin/time -l and a watchdog. It prints the report's summary, exit code, wall time, peak RSS, exceptions in
the log, and whether the user's prefs, the AI memory file and the Editor's default report stayed unchanged.
Run it in the background. Exit: the player's code, or 124 for the watchdog, 3 for a
check that failed (exceptions, isolation unproven, the user's prefs, AI memory or the Editor's report
changed by no other writer, report missing or unparsed), 128+N when the player died of signal N.
--nographics is not usable yet: View code that needs instancing or compute throws ~54,000 times a Quick.

`diff` compares two reports game by game: the per-game lines (the one wall-clock field stripped), the first
checksum mark at which the worlds differ, and wins and lengths per opponent.
"""
import argparse, hashlib, os, plistlib, re, shutil, signal, subprocess, sys, time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
EVAL_ID = "com.starforge.eval"
USER_ID = "com.starforge.game"
DATA = os.path.expanduser("~/Library/Application Support/StarForge/StarForge")
MEMORY, DEFAULT_REPORT = os.path.join(DATA, "starforge_ai_memory.json"), os.path.join(DATA, "starforge_ai_eval.txt")
WATCHED = [MEMORY, DEFAULT_REPORT]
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


def other_games(run_dir):
    """StarForge players running now that are not this run's clone (the user's game, another run)."""
    r = subprocess.run(["pgrep", "-fl", "StarForge.app/Contents/MacOS/StarForge"], capture_output=True, text=True)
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
    return os.path.join(dest, "Contents", "MacOS", "StarForge")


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
    return 0


def cmd_run(args):
    kind = args.kind
    app = os.path.abspath(args.app)
    if not os.path.isdir(app):
        print(f"no player at {app}: editor.sh call StarForge.EditorTools.BuildMac.BuildEval"); return 2
    stamp = time.strftime("%Y%m%d-%H%M%S")
    run_dir = os.path.abspath(os.path.join(args.runs, f"{stamp}-{kind}"))
    os.makedirs(run_dir)
    exe = prepare(app, os.path.join(run_dir, "StarForge.app"))
    report, log = os.path.join(run_dir, "report.txt"), os.path.join(run_dir, "player.log")
    before_prefs, before_files, before_sessions = user_prefs(), {p: digest(p) for p in WATCHED}, eval_sessions()
    others = other_games(run_dir)
    cmd = [exe, "-batchmode"] + (["-nographics"] if args.nographics else []) + \
          ["-sfeval", kind, "-sfevalout", report, "-logFile", log]
    # The scripts' assembly dates the build: a cached rebuild leaves Info.plist as it was.
    built = os.path.join(app, "Contents", "Resources", "Data", "Managed", "Assembly-CSharp.dll")
    if not os.path.exists(built):
        built = os.path.join(app, "Contents", "MacOS", "StarForge")
    info = [f"run: {kind}, {' '.join(cmd[1:])}", f"tree: {tree_stamp()}", f"app: {app} built {time.ctime(os.path.getmtime(built))}"]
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
    p = subprocess.Popen(["/usr/bin/time", "-l"] + cmd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, start_new_session=True)
    awake = subprocess.Popen(["caffeinate", "-dims", "-w", str(p.pid)])
    try:
        out, _ = p.communicate(timeout=args.timeout)
        code = p.returncode
    except subprocess.TimeoutExpired:
        os.killpg(p.pid, signal.SIGKILL)
        out, _ = p.communicate()
        code = 124
    except BaseException:
        try:
            os.killpg(p.pid, signal.SIGKILL)
        except ProcessLookupError:
            pass
        if not args.keep:
            shutil.rmtree(os.path.join(run_dir, "StarForge.app"), ignore_errors=True)
        raise
    finally:
        awake.terminate()
    crashed = code < 0   # /usr/bin/time dies of the signal that killed the player
    if crashed:
        code = 128 - code
    wall = time.time() - t0
    rss = re.search(r"(\d+)\s+maximum resident set size", out or "")
    peak = re.search(r"(\d+)\s+peak memory footprint", out or "")
    exc = 0
    if os.path.exists(log):
        with open(log, errors="replace") as f:
            exc = sum(1 for l in f if EXC.match(l))
    info.append(f"exit {code}, wall {wall:.0f} s, peak RSS {int(rss.group(1)) / 2**20:.0f} MB" if rss else f"exit {code}, wall {wall:.0f} s, no RSS read")
    if peak: info[-1] += f", peak footprint {int(peak.group(1)) / 2**20:.0f} MB"
    info.append(f"exceptions in the log: {exc}")
    if crashed:
        info.append(f"the player was killed by signal {code - 128}")
    failed = ["exceptions"] if exc else []   # an evaluation is clean or it is no gate (-nographics: View code throws)
    sessions = eval_sessions()
    info.append(f"isolation: {EVAL_ID} launches {before_sessions} -> {sessions}" + ("" if sessions > before_sessions else " UNPROVEN (the engine's launch keys went elsewhere?)"))
    if sessions <= before_sessions: failed.append("isolation")
    others += [o for o in other_games(run_dir) if o not in others]
    after_prefs, after_files = user_prefs(), {p: digest(p) for p in WATCHED}
    changed = sorted(k for k in set(before_prefs) | set(after_prefs) if before_prefs.get(k) != after_prefs.get(k))
    if not changed:
        info.append(f"user prefs ({USER_ID}, every key): unchanged")
    elif others:
        info.append(f"user prefs ({USER_ID}): changed ({', '.join(changed)}) while another StarForge ran: {'; '.join(others)}")
    else:
        info.append(f"user prefs ({USER_ID}): CHANGED {', '.join(changed)}"); failed.append("prefs")
    if before_files[MEMORY] == after_files[MEMORY]:
        info.append("AI memory: unchanged")
    else:
        info.append("AI memory: CHANGED (this player, or the Editor or the user's game saving a match meanwhile)"); failed.append("memory")
    if before_files[DEFAULT_REPORT] == after_files[DEFAULT_REPORT]:
        info.append("Editor's default report: unchanged")
    else:
        who = writer_of(DEFAULT_REPORT)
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
    if not args.keep:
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
    d = sub.add_parser("diff")
    d.add_argument("a"); d.add_argument("b")
    s = sub.add_parser("summary")
    s.add_argument("report")
    args = ap.parse_args()
    if args.cmd == "run":
        if args.timeout is None:
            args.timeout = 2400 if args.kind == "quick" else 9000
        return cmd_run(args)
    if args.cmd == "diff":
        return cmd_diff(args.a, args.b)
    print("\n".join(report_summary(args.report)))
    return 0


if __name__ == "__main__":
    sys.exit(main())
