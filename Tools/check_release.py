#!/usr/bin/env python3
"""check_release.py - does the packed release (Builds/release/) hold what docs/releasing.md says it does?

  python3 Tools/check_release.py              the packed folder's contents, then a silent start with every -sf flag at once
  python3 Tools/check_release.py --no-run     contents only
  python3 Tools/check_release.py --control    the test build (Builds/Quenchstone.app) still obeys: a 20 s -sfbench

The start can only notice flags that leave a trace (bench, eval, shots, mute, intro). That the others are dead too rests on the
build: DevFlags.Args is empty in it, and BuildRelease stops while a runtime script reads the command line itself.

A started app is a copy in a temp folder under its own bundle id (com.starforge.releasecheck), so the player's own
settings are never written; its volume settings are 0 beforehand, because a release cannot be muted with -sfmute. It is
opened behind other windows, in a small window. The save folder goes by company and product, not by bundle id, so it is
the real one: it is compared before and after. Exit 0 all passed, 1 a check failed, 2 nothing to check.
"""
import argparse, hashlib, pathlib, plistlib, re, shutil, subprocess, sys, tempfile, time

ROOT = pathlib.Path(__file__).resolve().parent.parent
REL = ROOT / "Builds/release"
ENT = ROOT / "Tools/entitlements.plist"
ID = "com.starforge.releasecheck"
SAVES = pathlib.Path.home() / "Library/Application Support/StarForge/Quenchstone"
bad = 0


def say(ok, what):
    global bad
    bad += not ok
    print(("ok    " if ok else "FAIL  ") + what)


def sh(*a):
    return subprocess.run([str(x) for x in a], capture_output=True, text=True)


def info(app):
    return plistlib.loads((app / "Contents/Info.plist").read_bytes())


def version():
    m = re.search(r"^## (\d+\.\d+\.\d+)\b", (ROOT / "CHANGELOG.md").read_text("utf-8"), re.M)
    return m.group(1)


def flags():
    """Every -sf flag a runtime script names."""
    found = set()
    for d in ("Scripts", "UI"):
        for f in (ROOT / "Assets/StarForge" / d).rglob("*.cs"):
            found |= set(re.findall(r'"(-sf[a-z0-9]+)"', f.read_text("utf-8")))
    return sorted(found)


def contents(folder, v):
    app = folder / "Quenchstone.app"
    i = info(app)
    say(i["CFBundleShortVersionString"] == v, f"version in the app {i['CFBundleShortVersionString']}, in CHANGELOG.md {v}")
    say(i.get("NSAppTransportSecurity", {}).get("NSAllowsArbitraryLoads") is False, "insecure network loads refused (Info.plist)")
    say(sh("codesign", "--verify", "--deep", "--strict", app).returncode == 0, "signature verifies")
    d = sh("codesign", "-dv", "--entitlements", "-", app)
    say("runtime" in d.stderr, "hardened runtime on")
    say("get-task-allow" not in d.stdout + d.stderr, "no get-task-allow")
    for name in ["Read me.txt", "CHANGELOG.md", "LICENSE", "THIRD-PARTY.md"] + ["LICENSES/" + p.name for p in (ROOT / "LICENSES").iterdir() if p.name[0] != "."]:
        p = folder / name
        src = ROOT / name
        same = p.is_file() and (not src.is_file() or p.read_bytes() == src.read_bytes())
        if not same or "/" not in name:
            say(same, f"{name} is in it" + (" and is the repository's" if src.is_file() else ""))
    say("{VERSION}" not in (folder / "Read me.txt").read_text("utf-8"), "read-me stamped with the version")
    guid = lambda a: re.search(r"build-guid=(\w+)", (a / "Contents/Resources/Data/boot.config").read_text()).group(1)
    built = REL / "build/Quenchstone.app"
    say(built.is_dir() and guid(built) == guid(app), "packed from the last build (build-guid)")
    extra = sorted(p.name for p in folder.iterdir() if p.name not in ("Quenchstone.app", "Read me.txt", "CHANGELOG.md", "LICENSE", "THIRD-PARTY.md", "LICENSES"))
    say(not extra, "nothing else in the folder" + (f": {extra}" if extra else ""))
    z = REL / (folder.name + ".zip")
    want = (REL / "SHA256SUMS.txt").read_text().split()[0]
    with z.open("rb") as f:
        say(hashlib.file_digest(f, "sha256").hexdigest() == want, f"{z.name} ({z.stat().st_size / 1e6:.0f} MB) matches SHA256SUMS.txt")
    with tempfile.TemporaryDirectory() as t:
        sh("ditto", "-x", "-k", z, t)
        un = pathlib.Path(t) / folder.name / "Quenchstone.app"
        say(sh("codesign", "--verify", "--deep", "--strict", un).returncode == 0, "unzipped, the app's signature still verifies")
    urls = diagnostics(app)
    say(len((app / "Contents/Resources/Data/globalgamemanagers").read_bytes()) > 100_000 and not urls,
        "engine diagnostics off: no Unity services address in the build" + (f": {urls}" if urls else ""))


def diagnostics(app):
    """With engine diagnostics off Unity 6.7 leaves its services block (UnityConnectSettings) out of the built
    globalgamemanagers; at Default or on, it is there with the addresses it would report to. Measured 2026-12-23 on a
    release and a test build of one tree: none against seven addresses."""
    b = (app / "Contents/Resources/Data/globalgamemanagers").read_bytes()
    urls = sorted({m.decode() for m in re.findall(rb"https://[\w./-]*unity[\w./-]*", b)})
    return urls


def saves():
    return {str(p.relative_to(SAVES)): hashlib.md5(p.read_bytes()).hexdigest() for p in SAVES.glob("*") if p.is_file()} if SAVES.is_dir() else {}


def start(src, args, seconds, until=None):
    """Runs a silent copy; (log text, seconds alive, sockets seen)."""
    tmp = pathlib.Path(tempfile.mkdtemp(prefix="sf_release_"))
    app, log = tmp / "Quenchstone.app", tmp / "player.log"
    pid, alive, sockets = None, 0.0, set()
    try:
        sh("cp", "-cR", src, app)
        sh("plutil", "-replace", "CFBundleIdentifier", "-string", ID, app / "Contents/Info.plist")
        if sh("codesign", "--force", "--deep", "--options", "runtime", "--entitlements", ENT, "--sign", "-", app).returncode:
            raise SystemExit("could not re-sign the copy")
        for k in ("master", "music", "effects", "ambience"):
            sh("defaults", "write", ID, "sf_vol_" + k, "-float", "0")
        sh("open", "-g", "-n", app, "--args", "-screen-fullscreen", "0", "-screen-width", "960", "-screen-height", "600",
           "-logFile", log, *args)
        t0 = time.time()
        while time.time() - t0 < seconds:
            r = sh("pgrep", "-f", str(app) + "/Contents/MacOS/").stdout.split()
            if r:
                pid, alive = r[0], time.time() - t0
                for line in sh("lsof", "-nP", "-a", "-i", "-p", pid).stdout.splitlines()[1:]:
                    sockets.add(" ".join(line.split()[7:9]))
            elif pid:
                break
            if until and until():
                break
            time.sleep(0.25)
        return (log.read_text("utf-8", "replace") if log.is_file() else ""), alive, sockets
    finally:
        pid = (sh("pgrep", "-f", str(app) + "/Contents/MacOS/").stdout.split() or [None])[0]   # it may have started after the last look
        if pid and sh("ps", "-p", pid).returncode == 0:
            sh("kill", pid)
            time.sleep(2)
            sh("kill", "-9", pid)
        sh("defaults", "delete", ID)
        for d in (f"Caches/{ID}", f"Saved Application State/{ID}.savedState", f"HTTPStorages/{ID}"):
            shutil.rmtree(pathlib.Path.home() / "Library" / d, ignore_errors=True)
        shutil.rmtree(tmp, ignore_errors=True)


def run_release(app, v, seconds):
    out = pathlib.Path(tempfile.mkdtemp(prefix="sf_release_out_"))
    value = {"-sfbench": "5", "-sfeval": "quick", "-sfseed": "7", "-sfnight": "on", "-sfdate": "12-24"}
    args, names = [], flags()
    for f in names:
        args.append(f)
        if f in value:
            args.append(value[f])
        elif f.endswith("out") or f in ("-sfshot", "-sfburst", "-sfgallery", "-sfcatchstall"):
            args.append(str(out / f[1:]))
    before = saves()
    try:
        log, alive, sockets = start(app, args, seconds)
        made = [p.name for p in out.iterdir()]
    finally:
        shutil.rmtree(out, ignore_errors=True)
    say(f"Quenchstone {v}, release build" in log, f"the log says release build {v}")
    say(alive > seconds - 5, f"given all {len(names)} flags it stayed up {alive:.0f} s of {seconds} (-sfbench 5 would have quit)")
    say(not made, "no report, shot or gallery written" + (f": {made}" if made else ""))
    say("Muted for a test run" not in log, "-sfmute not obeyed")
    say("[AIEval]" not in log, "no evaluation started")
    intro = re.search(r"intro: (.*)", log)
    say(bool(intro) and "not started: -sf" not in intro.group(1), f"the intro came as for a player ({intro.group(1) if intro else 'no line'})")
    say("Name: PhysX" in log, "the physics engine is PhysX")
    n = len(re.findall(r"^\w*Exception\b", log, re.M))
    say(n == 0, f"{n} exceptions")
    say(not sockets, "no network connection seen at the title (looked four times a second)" + (f": {sorted(sockets)}" if sockets else ""))
    after = saves()
    say(before == after, "save folder unchanged" + ("" if before == after else ": " + ", ".join(k for k in {**before, **after} if before.get(k) != after.get(k))))


def control(app, v):
    out = pathlib.Path(tempfile.mkdtemp(prefix="sf_release_out_"))
    report = out / "bench.txt"
    try:
        log, alive, _ = start(app, ["-sfbench", "20", "-sfmute", "-sfseed", "7", "-sfbenchout", str(report)], 150)
        text = report.read_text("utf-8") if report.is_file() else ""
    finally:
        shutil.rmtree(out, ignore_errors=True)
    got = info(app)["CFBundleShortVersionString"]
    say(bool(diagnostics(app)), "the diagnostics reader finds the addresses in the test build, which has them")
    say(got == v, f"test build's version {got}, in CHANGELOG.md {v}")
    say(f"Quenchstone {v}, test build" in log, "the log says test build")
    say("Muted for a test run" in log, "-sfmute obeyed")
    say(bool(text) and "-sfseed 7" in text, f"-sfbench ran, quit by itself after {alive:.0f} s and reported its flags")


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--no-run", action="store_true")
    p.add_argument("--control", action="store_true")
    p.add_argument("--seconds", type=int, default=45)
    a = p.parse_args()
    v = version()
    if a.control:
        app = ROOT / "Builds/Quenchstone.app"
        if not app.is_dir():
            print("no test build"); return 2
        control(app, v)
    else:
        folder = REL / f"Quenchstone-{v}-macos"
        if not (folder / "Quenchstone.app").is_dir():
            print(f"no {folder.relative_to(ROOT)}: StarForge > Build macOS Release (for download)"); return 2
        contents(folder, v)
        if not a.no_run:
            run_release(folder / "Quenchstone.app", v, a.seconds)
    # The packed copy is what a player reads: a build with an undated entry is fine to test, not to put up.
    undated = not a.control and "not yet released" in (folder / "CHANGELOG.md").read_text("utf-8")
    print(("FAILED: %d" % bad if bad else "all passed") +
          ("; not for upload: the packed CHANGELOG.md still says 'not yet released' (docs/releasing.md, 1)" if undated else ""))
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
