#!/usr/bin/env python3
"""A play-mode trial in a player with no window: no Editor slot, no sound, nothing on his screen, any time.

  python3 Tools/lab.py run GuildTrials.Run [REPORT] [--until REGEX] [--seconds 540]     in the background; prints what `editor.sh wait` would
  python3 Tools/lab.py run X.Run --use Assets/StarForge/Editor/X.cs=<copy>              a trial still staged (--add for a new file)
  python3 Tools/lab.py run X.Run --bare                                                 the display parts off (effects, plants, cameras ...)
  python3 Tools/lab.py build | list | --selftest

The report's method is found by name (RunReport, or the type's Report); give it when it is called otherwise. The trials are
compiled as the Editor compiles them (Tools/offline_compile.py) and loaded into Builds/lab/StarForge.app
(Scripts/Game/LabRunner.cs). When anything of the game itself changed since that player was built, it is built again
through the Editor queue (about 20 s of the Editor), so a rule still staged goes into the tree first (`queue.py submit
--stage`). A run has its own home folder and preferences, both empty: nothing of his is read or written, and no static
is left behind for the next run. A trial the table calls `bare` reads only rules: with --fast its display parts are off as
in an evaluation (about 40 % less time), unless --drawn. Relative paths (Temp/...) are the repository's, as in the Editor.
Exit 0 finished (read the numbers), 1 it did not start, INCOMPLETE, an exception, or a line of its own that begins with FAIL,
NOT JUDGED or VOID, 2 nothing ran or no report was found
for it, 3 the trial needs the Editor (assets, imports, windows: run it as a queue job), 4 it cannot tell whether the report
is the last one, 124 out of time. `queue.py pause` holds it. A report is taken for the last when it no longer says that it is
at work and has read the same for 3 s; that is known to hold only for the trials in Tools/lab/trials.txt. Any other is watched
for 20 s and ends with 4 when its object is still in the scene: read the report, then --until REGEX (a pattern of its last
words), or a row in the table once its numbers were checked.
"""
import argparse, contextlib, fcntl, hashlib, os, re, shutil, signal, subprocess, sys, time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "Tools"))
import background_run, offline_compile, quiet_cost

HOME = os.path.join(ROOT, "Builds", "lab")
APP = os.path.join(HOME, "StarForge.app")
KEY = os.path.join(HOME, "key")
TABLE = os.path.join(ROOT, "Tools", "lab", "trials.txt")
STAND_IN = os.path.join(ROOT, "Tools", "lab", "EditorStandIn.cs")
KEEP_RUNS = 40
SLOTS = 2         # trials at once: 0.2-0.4 GB each beside the Editor and the sessions on 8 GB (three took it to warning level)


def known():
    """The table's rows: name -> (how: bare | fast | clock | editor, map seed or None, done-pattern or None, note)."""
    rows = {}
    with open(TABLE) as f:
        for line in f:
            if line.strip() and not line.startswith("#"):
                name, how, until, note = (x.strip() for x in line.split(" ; ", 3))
                how, _, seed = how.partition("@")
                rows[name] = (how, seed or None, until if until != "-" else None, note)
    return rows


def fingerprint(root=ROOT):
    """Everything the player is built from: all but the Editor's own scripts and the notes. The settings by content: a build
    writes them and puts them back."""
    h = hashlib.sha1()
    for top in ("Assets", "Packages", "ProjectSettings"):
        for d, dirs, files in os.walk(os.path.join(root, top)):
            rel = os.path.relpath(d, root)
            dirs[:] = sorted(x for x in dirs if not x.startswith(".") and os.path.join(rel, x) != "Assets/StarForge/Editor")
            for f in sorted(files):
                if f.startswith(".") or f.endswith(".md"): continue
                if top == "ProjectSettings":
                    with open(os.path.join(d, f), "rb") as g: h.update(f"{rel}/{f} ".encode() + g.read())
                    continue
                s = os.stat(os.path.join(d, f))
                h.update(f"{rel}/{f} {s.st_size} {s.st_mtime_ns}\n".encode())
    return h.hexdigest()


def own_app(i):
    """Each place's copy of the player, with a bundle id of its own: macOS keeps preferences by that id, whatever the home folder."""
    return os.path.join(HOME, f"place{i}.app"), f"com.starforge.lab{i}"


def current(k=None):
    try:
        with open(KEY) as f: return all(os.path.isdir(own_app(i)[0]) for i in range(SLOTS)) and f.read() == (k or fingerprint())
    except OSError:
        return False


def build():
    """The player of the tree, with the tree's key: when that moved meanwhile (another job's staged files, a peer's save) nobody
    can say which of the two it was built from, and it is built again."""
    q = quiet_cost.QUEUE
    background_run.hold()
    print("the game changed since the lab player was built: building it through the queue", flush=True)
    with contextlib.suppress(OSError): os.remove(KEY)
    for _ in range(4):
        k = fingerprint()
        r = subprocess.run(q + ["submit", "--label", "lab player", "--minutes", "5", "--", "call StarForge.EditorTools.BuildMac.BuildLab"], capture_output=True, text=True, cwd=ROOT)
        if r.returncode: raise SystemExit(f"the queue refused the build: {(r.stdout + r.stderr).strip()}")
        r = subprocess.run(q + ["await", r.stdout.split()[0]], capture_output=True, text=True, cwd=ROOT)
        if r.returncode or not re.search(r"^Succeeded: ", r.stdout, re.M):
            print(f"no lab player (queue exit {r.returncode}):\n{r.stdout[-1500:]}"); raise SystemExit(2)
        if fingerprint() == k: break
        print("the game changed while it was built: once more", flush=True)
    else:
        print("no lab player: the game's files keep changing"); raise SystemExit(2)
    for i in range(SLOTS):
        app, bundle = own_app(i)
        shutil.rmtree(app, ignore_errors=True)
        subprocess.run(["cp", "-cR", APP, app], check=True)               # an APFS clone: no space, no time
        subprocess.run(["plutil", "-replace", "CFBundleIdentifier", "-string", bundle, os.path.join(app, "Contents", "Info.plist")], check=True)
        subprocess.run(["codesign", "--force", "--deep", "--sign", "-", app], check=True, stderr=subprocess.DEVNULL)
    with open(KEY, "w") as f: f.write(k)


def compile_trials(d, use, add):
    """The Editor assembly of the tree (with staged trials swapped in) and the stand-in, into d; False when it does not build."""
    shutil.rmtree(os.path.join(d, "build"), ignore_errors=True); os.makedirs(os.path.join(d, "build"))
    cmd = [sys.executable, os.path.join(ROOT, "Tools", "offline_compile.py"), "--keep", os.path.join(d, "build"), "--no-ai-check"]
    for flag, items in (("--use", use), ("--add", add)):
        for x in items: cmd += [flag, x]
    r = subprocess.run(cmd, cwd=ROOT, capture_output=True, text=True)
    if r.returncode:
        print("the trials do not compile:\n" + (r.stdout + r.stderr)[-3000:]); return False
    os.replace(os.path.join(d, "build", "Assembly-CSharp-Editor.dll"), os.path.join(d, "Assembly-CSharp-Editor.dll"))
    shutil.rmtree(os.path.join(d, "build"))
    dll = os.path.join(HOME, "UnityEditor.CoreModule.dll")
    if not os.path.exists(dll) or os.path.getmtime(dll) < os.path.getmtime(STAND_IN):
        os.chdir(ROOT)
        with open(os.path.join(offline_compile.rsp_dir(), "Assembly-CSharp.rsp")) as f:
            refs = [l for l in f.read().split("\n") if l.startswith("-r:") and re.search(r"/(UnityEngine\.CoreModule|netstandard|mscorlib|System[\w.]*)\.dll\"$", l)]
        rsp = os.path.join(d, "stand-in.rsp")
        with open(rsp, "w") as f: f.write("\n".join(["-target:library", "-nostdlib+", f'-out:"{dll}"', *refs, f'"{STAND_IN}"']) + "\n")
        r = subprocess.run([offline_compile.DOTNET, offline_compile.csc(), "/noconfig", "@" + rsp], capture_output=True, text=True)
        os.remove(rsp)
        if r.returncode:
            print("the Editor stand-in does not compile:\n" + r.stdout[-2000:]); return False
    shutil.copy(dll, d)
    return True


def lock(name, wait=True):
    """A held lock file, or None when somebody has it and wait is off."""
    os.makedirs(HOME, exist_ok=True)
    f = open(os.path.join(HOME, name + ".lock"), "a+")
    try:
        fcntl.flock(f, fcntl.LOCK_EX | (0 if wait else fcntl.LOCK_NB))
        return f
    except OSError:
        f.close()
        return None


def pressure():
    """macOS's own word on memory: 1 normal, 2 warning, 4 critical."""
    r = subprocess.run(["sysctl", "-n", "kern.memorystatus_vm_pressure_level"], capture_output=True, text=True)
    return int(r.stdout) if r.stdout.strip().isdigit() else 1


def full_screen():
    """A full-screen fps run has the player lane (the label alone may be a past holder's)."""
    try:
        with open(quiet_cost.LANE, "a+") as f:
            f.seek(0); label = f.read()
            fcntl.flock(f, fcntl.LOCK_EX | fcntl.LOCK_NB)
            return False
    except BlockingIOError:
        return "fps" in label or "monthly" in label
    except OSError:
        return False


@contextlib.contextmanager
def place():
    """One of the trials' places, with the player built from the tree as it is. Not the player lane's: an evaluation or a
    league beside a trial takes only time from it; a full-screen fps pair is waited out, it needs the Mac to itself.
    A build waits for every trial running in the player it replaces."""
    told = False
    while True:
        if full_screen():
            if not told: print("waiting for the full-screen fps run", flush=True); told = True
            time.sleep(5); continue
        with contextlib.closing(lock("build")):
            if not current():
                held = [lock(f"slot{i}") for i in range(SLOTS)]
                try: build()
                finally:
                    for f in held: f.close()
        for i in range(SLOTS):
            if i and pressure() > 1: break                 # memory is short: one at a time
            f = lock(f"slot{i}", wait=False)
            if f is None: continue
            with contextlib.closing(f):
                if current():
                    yield i
                    return
        time.sleep(1)


def tidy():
    runs = sorted(os.listdir(os.path.join(HOME, "runs"))) if os.path.isdir(os.path.join(HOME, "runs")) else []
    for old in runs[:-KEEP_RUNS]: shutil.rmtree(os.path.join(HOME, "runs", old), ignore_errors=True)


def unmet(said):
    """The first line in which the report itself says that it failed or tested nothing, or None."""
    return next((l for l in said.split("\n") if re.match(r"(FAIL(ED)?(?! 0\b)|NOT JUDGED|VOID|INCOMPLETE)\b", l)), None)


def run(name, report, until, seconds, use, add, fast=False, seed=None, bare=None):
    if not re.fullmatch(r"[\w.]+\.\w+", name): print(f"not Type.Method: {name}"); return 2
    how, its_seed, pattern, note = known().get(name.replace("StarForge.EditorTools.", ""), ("", None, None, ""))
    until, seed = until or pattern, seed or its_seed
    if how == "editor": print(f"{name} needs the Editor ({note}): run it as a queue job"); return 3
    if how == "clock" and fast: print(f"{name} times itself by the real clock ({note}): run without --fast"); fast = False
    if bare is None: bare = fast and how == "bare"
    for x in use + add:
        if not x.startswith("Assets/StarForge/Editor/"):
            print(f"{x.split('=')[0]} is the game's own: it goes into the tree first (queue.py submit --stage), then the lab player is built with it"); return 2
    d = os.path.join(HOME, "runs", time.strftime("%Y%m%d-%H%M%S-") + name.replace("StarForge.EditorTools.", "") + f"-{os.getpid()}")
    os.makedirs(os.path.join(d, "home", "Library", "Preferences"))
    tidy()
    background_run.hold(clock=not fast)                    # a compile takes a core or two: not beside a cost check
    k = fingerprint()
    if not compile_trials(d, use, add): return 2
    out = os.path.join(d, "said.txt")
    argv = ["-batchmode", "-sflab", name, "-sflabdir", d, "-sflabout", out, "-sfmute", "-logFile", os.path.join(d, "player.log")]
    if report: argv += ["-sflabreport", report]
    if until: argv += ["-sflabuntil", until]
    if name.replace("StarForge.EditorTools.", "") in known(): argv += ["-sflabknown"]
    if seed: argv += ["-sfseed", str(seed)]
    if fast: argv += ["-sflabfast"]
    if bare: argv += ["-sflabbare"]
    with place() as i:
        if not current(k) and not compile_trials(d, use, add): return 2       # compiled against other rules than the player has
        app, bundle = own_app(i)
        argv.insert(0, os.path.join(app, "Contents", "MacOS", "Quenchstone"))
        subprocess.run(["defaults", "delete", bundle], stderr=subprocess.DEVNULL)     # the last trial's preferences
        background_run.hold(clock=not fast)
        t0 = time.time()
        p = subprocess.Popen(background_run.low(argv), cwd=ROOT, env={**os.environ, "CFFIXED_USER_HOME": os.path.join(d, "home")},
                             stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        try:
            code = background_run.wait(p, seconds)
        finally:
            if p.poll() is None: p.kill(); p.wait()
    if os.path.exists(out):
        with open(out, errors="replace") as f: first, _, said = f.read().partition("\n")
        code = int(first)                                  # the player kills itself once it is written
        print(said.rstrip())
        if code == 0 and (no := unmet(said)): code = 1; print(f"[lab] by its own words: {no[:160]}")
    elif os.path.exists(out + ".now"):
        with open(out + ".now", errors="replace") as f: print("still at " + f.read().rstrip())
    where = os.path.relpath(d, ROOT)
    if code is None: print(f"not done after {seconds:.0f} s; log {where}/player.log"); return 124
    if not os.path.exists(out): print(f"the player ended without an answer (exit {code}); log {where}/player.log"); return 2
    print(f"[lab] {name}: exit {code}, {time.time() - t0:.0f} s, {where}")
    return code


def selftest():
    import tempfile
    failed = []
    def check(ok, what):
        print(("ok   " if ok else "FAIL ") + what)
        if not ok: failed.append(what)
    with tempfile.TemporaryDirectory() as d:
        for f in ("Assets/StarForge/Scripts/A.cs", "Assets/StarForge/Editor/T.cs", "Assets/StarForge/Scripts/CLAUDE.md", "Packages/manifest.json", "ProjectSettings/P.asset"):
            os.makedirs(os.path.join(d, os.path.dirname(f)), exist_ok=True); open(os.path.join(d, f), "w").write("1")
        k = fingerprint(d)
        open(os.path.join(d, "Assets/StarForge/Editor/T.cs"), "w").write("22"); open(os.path.join(d, "Assets/StarForge/Scripts/CLAUDE.md"), "w").write("22")
        check(fingerprint(d) == k, "a changed trial or note needs no new player")
        open(os.path.join(d, "Assets/StarForge/Scripts/A.cs"), "w").write("22")
        check(fingerprint(d) != k, "a changed rule does")
    cs = open(os.path.join(ROOT, "Assets/StarForge/Scripts/Game/LabRunner.cs")).read()
    sh = open(os.path.join(ROOT, "Tools/editor.sh")).read()
    check(re.search(r"busy='([^']+)'", sh)[1] == re.search(r'Busy = new Regex\(@"([^"]+)"', cs)[1], "the player tells a running trial as editor.sh does")
    check(run("x.y", None, None, 1, ["Assets/StarForge/Scripts/A.cs=b"], []) == 2, "a staged rule is refused")
    source = "".join(open(os.path.join(d, f), errors="replace").read() for t in ("Editor", "Scripts") for d, _, fs in os.walk(os.path.join(ROOT, "Assets/StarForge", t)) for f in fs if f.endswith(".cs"))
    says = [("staging\nPASS: 0 dropped\n  FAIL one row of a table", None), ("staging\nFAIL 2: Temp/x.png", "FAIL 2: Temp/x.png"), ("ok   a\nFAIL b\n1 failed", "FAIL b"),
            ("NOT JUDGED: map 1000", "NOT JUDGED: map 1000"), ("FAIL 0: Temp/x.png", None), ("0 failed of 46, errors 0", None), ("FAILED", "FAILED")]
    check(all(unmet(t) == want for t, want in says), "a report that says itself that it failed, or tested nothing, does not end with 0")
    gone = [n for n, (how, *_) in known().items() if how not in ("bare", "fast", "clock", "editor") or not all(re.search(p, source) for p in (rf"class {n.split('.')[0]}\b", rf"static string {n.split('.')[1]}\("))]
    check(not gone, f"every trial in the table exists ({', '.join(gone) or len(known())})")
    print(f"{len(failed)} failed")
    return 1 if failed else 0


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("cmd", nargs="?", choices=["run", "build", "list"])
    ap.add_argument("name", nargs="?"); ap.add_argument("report", nargs="?")
    ap.add_argument("--until"); ap.add_argument("--seconds", type=float, default=540)
    ap.add_argument("--use", action="append", default=[]); ap.add_argument("--add", action="append", default=[])
    ap.add_argument("--fast", action="store_true"); ap.add_argument("--seed", type=int)
    ap.add_argument("--bare", action="store_true", default=None); ap.add_argument("--drawn", dest="bare", action="store_false")
    ap.add_argument("--selftest", action="store_true")
    a = ap.parse_args()
    if a.selftest: return selftest()
    for sig in (signal.SIGTERM, signal.SIGHUP): signal.signal(sig, lambda s, _: sys.exit(128 + s))
    if a.cmd == "run" and a.name: return run(a.name, a.report, a.until, a.seconds, a.use, a.add, a.fast, a.seed, a.bare)
    if a.cmd == "build":
        with place(): pass
        print("the lab player is up to date"); return 0
    if a.cmd == "list":
        with open(TABLE) as f: print(f.read().rstrip())
        return 0
    ap.print_usage(); return 2


if __name__ == "__main__":
    sys.exit(main())
