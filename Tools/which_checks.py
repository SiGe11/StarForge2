#!/usr/bin/env python3
"""Which checks a change needs, and how long they take (the author's card, 2026-12-22).
  python3 Tools/which_checks.py [PATH ...]     no path: this session's files (session_commit.py status)
  python3 Tools/which_checks.py --selftest     every check named exists, every script has a row
The table is which_checks.txt. It names the usual checks; the area notes hold their targets, and a change it does not
foresee still needs its own. A path whose diff is comments only, and docs, need the diff read and nothing run."""
import glob, os, re, subprocess, sys
from statistics import median

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TABLE = os.path.join(ROOT, "Tools/which_checks.txt")
LOG = os.path.join(ROOT, ".git/sf_queue/log.tsv")
LAB = os.path.join(ROOT, "Tools/lab/trials.txt")
DISPLAY = r"Shaders/[^/]+$|View/(FXDirector|GroundMask|FogOfWarRenderer|VegetationRenderer|GroundScatter|Fauna)\."   # off in a bare trial and an evaluation
PICTURES = r"\w+\.\w*(Look|SheetC|WingTags|RunFog|RunTactical|Birds)\w*$|(FxLook|GroundLook)\.Run$"
LONG = 3.0          # min: longer than this runs once, at the end (the author's card, 2026-12-26)
TYPICAL = 1.0       # min: a trial the log does not name (the log's median trial is half a minute, plus the compile)
CODE = (".cs", ".shader", ".hlsl", ".compute", ".py", ".sh")
WHEN = {"each": "WHILE WORKING, and on the final code", "end": "ONCE, on the final code after the review", "if": "ONLY IF"}


def table():
    rows = []
    for n, l in enumerate(open(TABLE), 1):
        if not l.strip() or l.startswith("#"): continue
        c = [x.strip() for x in l.split(" ; ")] if l.rstrip().endswith(";") is False else [x.strip() for x in l.rstrip().rstrip(";").split(" ; ")] + [""]
        if len(c) != 6 or c[2] not in WHEN: sys.exit(f"{TABLE}:{n}: not path ; level ; when ; check ; minutes ; note")
        rows.append((re.compile(c[0]), int(c[1]), c[2], c[3], c[4], c[5]))
    return rows


def labels():
    out = []
    if os.path.exists(LOG):
        for l in open(LOG, errors="ignore"):
            c = l.rstrip("\n").split("\t")
            try: a, b = float(c[5]), float(c[6])
            except (IndexError, ValueError): continue
            if 0 < a <= b: out.append((c[2].lower(), (b - a) / 60))
    return out


def lab(check, notes={}):
    """Minutes the check takes without the Editor (Tools/lab.py --fast), by its row's reading; None when it has none, or
    when what counts are its pictures, which only the Editor takes."""
    if not notes:
        for l in open(LAB):
            c = l.split(" ; ", 3)
            if len(c) == 4 and c[1].split("@")[0] in ("fast", "bare") and "of the screen: Editor" not in c[3]: notes[c[0]] = c[3]
    m = re.match(r"(?:\d+-)?(\d+) s\b", notes.get(check, ""))
    return max(0.5, int(m[1]) / 60) if m else None


def minutes(check, given, log):
    if lab(check): return lab(check)
    if given != "log": return float(given)
    t, _, m = check.lower().partition(".")
    hits = [x for l, x in log if m and re.search(rf"\b{re.escape(t)}\W+{re.escape(m)}\b", l)]
    return max(0.5, median(hits)) if hits else TYPICAL


def git(*a):
    return subprocess.run(["git", "-C", ROOT, *a], capture_output=True, text=True).stdout


def mine():
    """This session's files (any action word: whole, replay, refuse, ...) and the changed ones no ledger claims."""
    out = subprocess.run([sys.executable, os.path.join(ROOT, "Tools/session_commit.py"), "status"], capture_output=True, text=True).stdout
    return parse_status(out)


def parse_status(out):
    own, _, free = out.partition("no ledger claims")
    return re.findall(r"^  [a-z]+ +(\S.*)$", own, re.M), re.findall(r"^  (\S.*)$", free, re.M)


def comments_only(path):
    if not path.endswith(CODE): return False
    ch = [l[1:].strip() for l in git("diff", "HEAD", "-U0", "--", path).splitlines() if re.match(r"[+-](?![+-]{2} )", l)]
    return only_comments(ch, "#" if path.endswith((".py", ".sh")) else "//")


def only_comments(lines, mark):
    """Line comments only: a line of a block comment looks like code that goes on with a multiplication."""
    return bool(lines) and all(not l or l.startswith(mark) for l in lines)


def once(when, check, t):
    """A trial that takes long waits for the final code; a Build step is work, not a check to put off."""
    return "end" if when == "each" and t > LONG and re.fullmatch(r"\w+\.\w+", check) else when


def pick(paths):
    rows, log = table(), labels()
    level, read, none, need = 1, [], [], {}
    for p in paths:
        if p.endswith(".meta"): continue
        if (p.endswith((".md", ".txt")) and not p.endswith("ProjectVersion.txt")) or comments_only(p): read.append(p); continue
        hit = [r for r in rows if r[0].search(p)]
        if not hit: none.append(p); continue
        for _, lv, when, check, mins, note in hit:
            level = max(level, lv)
            t = minutes(check, mins, log)
            need.setdefault((once(when, check, t), check), (t, note, []))[2].append(os.path.basename(p))
    if none: level = max(level, 2)
    print(f"{len(paths)} file(s), level {level}{' or more' if none else ''} (verify-change): " + ("read the diff" if level == 1 else "compile" + (" + reviewer" if level >= 3 else "")))
    for when, head in WHEN.items():
        got = [(c, *v) for (w, c), v in need.items() if w == when and not (w == "if" and any((o, c) in need for o in ("each", "end")))]
        if not got: continue
        print(f"\n{head}: " + (f"~{sum(g[1] for g in got):.0f} min" if when != "if" else "the condition holds"))
        for c, m, note, files in got: print(f"  ~{m:.0f} min  {c}" + ("  [lab.py --fast]" if lab(c) else "") + (f"  ({note})" if note else "") + f"  <- {', '.join(sorted(set(files))[:3])}")
    if read: print(f"\nREAD THE DIFF ONLY (docs or comments): {', '.join(read)}")
    if none: print(f"\nNO ROW, choose by the area notes: {', '.join(none)}")
    if level > 1 and not none and not any(w == "end" for w, _ in need): print("\nNo Full" + (" unless a condition above holds" if any(w == "if" for w, _ in need) else "") + ".")


def selftest():
    have, bad = set(), []
    for f in glob.glob(os.path.join(ROOT, "Assets/StarForge/Editor/*.cs")) + [os.path.join(ROOT, "Assets/StarForge/Scripts/AI/MechSpeech.cs")]:
        cur = None
        for l in open(f, errors="ignore"):
            if m := re.match(r"\s*(?:(?:public|internal|static|sealed|partial|abstract) )*class (\w+)", l): cur = m[1]
            if m := re.search(r"public static string (\w+)\s*\(", l): have.add(f"{cur}.{m[1]}")
    rows = table()
    for _, _, _, check, mins, _ in rows:
        if re.fullmatch(r"\w+\.\w+", check) and check not in have: bad.append(f"no such check: {check}")
        if mins != "log": float(mins)
    files = [os.path.relpath(f, ROOT) for d in ("Scripts", "UI", "Editor", "Shaders") for f in glob.glob(os.path.join(ROOT, f"Assets/StarForge/{d}/**/*"), recursive=True) if f.endswith(CODE)]
    probe = "Assets/StarForge/Scripts/World/NoSuchScript.cs"      # a row that takes any script at all says nothing about one: it does not count
    own_rows = [r for r in rows if not r[0].search(probe)]
    bad += [f"no row: {f}" for f in files if not any(r[0].search(f) for r in own_rows)]
    # the author, 2026-12-26: whoever touches smoke, fire, fog, plants or the ground looks at them
    unseen = lambda f, rs: re.search(DISPLAY, f) and not any(r[2] != "if" and re.match(PICTURES, r[3]) and r[0].search(f) for r in rs)
    bad += [f"no check that shows it, only trials with the display off: {f}" for f in files if unseen(f, rows)]
    if not unseen("Assets/StarForge/Shaders/SF_Smoke.shader", [r for r in rows if "SmokeLook" not in r[3]]): bad.append("a display file without its picture check goes unseen")
    parts = re.findall(r"^\s*Off<(\w+)>\(\);", open(os.path.join(ROOT, "Assets/StarForge/Scripts/Game/Undrawn.cs")).read(), re.M)
    bad += [f"Undrawn.cs switches off {p}, DISPLAY does not know it" for p in parts or ["nothing it can read"] if p != "Camera" and not re.search(DISPLAY, f"View/{p}.cs")]
    tracked = git("ls-files").splitlines()
    bad += [f"row matches no file: {r[0].pattern}" for r in rows if not any(r[0].search(f) for f in tracked)]
    # every check verify-change's own table names is somewhere in this one
    skill = open(os.path.join(ROOT, ".claude/skills/verify-change/SKILL.md")).read().split("## 2. Pick the check")[1].split("\n## 3")[0]
    known = " ".join(r[3] + " " + r[5] for r in rows)
    bad += [f"in verify-change's table, not here: {c}" for c in set(re.findall(r"`(\w+\.\w+)`?", skill)) & have if c not in known]
    own, free = parse_status("session x\n  whole   A/a.cs\n          note one\n  replay  B/b c.cs\n          note\n  refuse  C.md\n\n1 changed path(s) no ledger claims (x):\n  D/d.py\n")
    if (own, free) != (["A/a.cs", "B/b c.cs", "C.md"], ["D/d.py"]): bad.append(f"session_commit's status misread: {own} {free}")
    if [once("each", "A.B", 4), once("each", "A.B", 2), once("each", "its Build step", 5), once("if", "A.B", 9)] != ["end", "each", "each", "if"]: bad.append("a long trial is not put off to the end")
    if not lab("AgentPlay.OrderTrial") or lab("BugTrials.Statics") or lab("FxLook.Run"): bad.append("the lab's times are misread")
    if only_comments(["* (1f + HullPerLevel * n)"], "//") or not only_comments(["/// why", ""], "//"): bad.append("only_comments misreads a line")
    print("\n".join(sorted(set(bad))) or f"ok: {len(rows)} rows, {len(files)} scripts, every named check exists")
    return 1 if bad else 0


if __name__ == "__main__":
    if sys.argv[1:] == ["--selftest"]: sys.exit(selftest())
    if any(a.startswith("-") for a in sys.argv[1:]): sys.exit(__doc__)
    ps, free = [os.path.relpath(os.path.abspath(p), ROOT) for p in sys.argv[1:]], []
    if not ps:
        ps, free = mine()
        if ps: print("this session's files: " + ", ".join(ps))
    if free: print("NOT COUNTED, changed but in no session's ledger (name them if they are yours): " + ", ".join(free))
    if not ps: sys.exit("no changed file in this session's ledger; name the paths")
    pick(ps)
