#!/usr/bin/env python3
"""Code that still takes a match for two sides (docs/alliances-design.md 8.1, backlog 32).
  python3 Tools/two_sides.py [--list] [PATH ...]      counts, a file a line (--list: every line); exit 1 above LIMIT
  python3 Tools/two_sides.py --tree REF               the scripts of a commit
  python3 Tools/two_sides.py --use Assets/X.cs=COPY   with staged copies in place (repeatable; a new file too)
  python3 Tools/two_sides.py --selftest
A match has two to four sides, some of them allied (World/GameWorld.Sides.cs): ask AtWar, Allied, Foes, IsSide, SideCount,
Won and Drawn. Counted: `1 - team`, `team < 2`, `team > 1`, `team == 2`, `team & 1`, loops to 2 over sides, and `winner`
beside a number. The count only goes down: after a build that lowers it, set LIMIT to the new one. A line that is right as
it is stands in ALLOWED with its reason."""
import os, re, subprocess, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
WHERE = ("Assets/StarForge/Scripts", "Assets/StarForge/UI")
LIMIT = 63   # lines, not counting ALLOWED

SIDE = r"\b\w*(?:[tT]eam|[sS]ide)"
PATTERNS = [
    r"\b1 - (?:[\w.!?]+\.)?(?:team|side|t)\b",
    SIDE + r" *(?:<|>=) *2\b",
    SIDE + r" *(?:>|<=) *1\b",
    SIDE + r" *[=!]= *2\b",
    r"(?<![\w.])(?<!>> )(?:\w+\.)*\w*[tT]eam *& *1\b",
    r"\bint (?:t|team|side|s) = 0; *(?:t|team|side|s) < 2;",
    r"\bwinner *(?:==|!=|>|<=) *[012]\b",
]
LINE = re.compile("|".join(f"(?:{p})" for p in PATTERNS))
STRING = re.compile(r'"(?:\\.|[^"\\])*"')

# (path ends with, text in the line, why it may stay)
ALLOWED = [
    ("View/FXDirector.cs", "for (int side = -1; side <= 1; side += 2)", "left and right of a thing"),
    ("UI/SFSeamChart.cs", "for (int side = -1; side <= 1; side += 2)", "left and right of the chart"),
    ("View/MechBannerCloth.cs", "for (int side = 0; side < 2; side++)", "the cloth's two faces"),
]


def code(line):
    """The line without its comment; what an interpolated string holds stays."""
    bare = STRING.sub(lambda m: " " * len(m.group()), line)
    at = bare.find("//")
    return line if at < 0 else line[:at]


def hits(text):
    return [(n, l.strip()) for n, l in enumerate(text.splitlines(), 1) if LINE.search(code(l))]


def allowed(path, line):
    return any(path.endswith(p) and t in line for p, t, _ in ALLOWED)


def sources(tree, use):
    out = {}
    if tree:
        names = subprocess.run(["git", "-C", ROOT, "ls-tree", "-r", "--name-only", tree, "--", *WHERE], capture_output=True, text=True, check=True).stdout.split("\n")
        for p in names:
            if p.endswith(".cs"):
                out[p] = subprocess.run(["git", "-C", ROOT, "show", f"{tree}:{p}"], capture_output=True, text=True, check=True).stdout
    else:
        for w in WHERE:
            for d, _, files in os.walk(os.path.join(ROOT, w)):
                for f in files:
                    if f.endswith(".cs"):
                        p = os.path.join(d, f)
                        out[os.path.relpath(p, ROOT)] = open(p, encoding="utf-8").read()
    for u in use:
        p, _, copy = u.partition("=")
        if p.startswith(WHERE): out[p] = open(copy, encoding="utf-8").read()
    return out


def selftest():
    yes = ["int e = 1 - team;", "x = F(1 - u.team);", "if (u.team > 1) continue;", "if (e.team == 2) return;", "for (int t = 0; t < 2; t++)",
           "if (w.winner == 1) f();", "int k = team & 1;", "if (side < 2) f();", 's = $"{(w.winner == 0 ? 1 : 2)}";']
    no = ["// 1 - team was here", "if (w.AtWar(team, u.team)) f();", "float a = 1 - time;", "for (int i = 0; i < 2; i++)", "if (rank > 1) f();",
          "f(); // team > 1", "if ((sent >> w.team & 1) != 0) f();", "if (w.winner >= 0) return;"]
    bad = [l for l in yes if not hits(l)] + [l for l in no if hits(l)]
    for l in bad: print("selftest FAILED on:", l)
    print("selftest:", "FAILED" if bad else f"ok ({len(yes) + len(no)} lines)")
    return 1 if bad else 0


def main(a):
    if "--selftest" in a: return selftest()
    tree, use, only, show = None, [], [], "--list" in a
    a = [x for x in a if x != "--list"]
    while a:
        x = a.pop(0)
        if x == "--tree": tree = a.pop(0)
        elif x == "--use": use.append(a.pop(0))
        elif x.startswith("--"): sys.exit(__doc__)
        else: only.append(x)
    total = files = let = 0
    stale = [r for r in ALLOWED]
    for p, text in sorted(sources(tree, use).items()):
        if only and not any(p.startswith(o) for o in only): continue
        found = hits(text)
        keep = [h for h in found if not allowed(p, h[1])]
        let += len(found) - len(keep)
        stale = [r for r in stale if not (p.endswith(r[0]) and any(r[1] in h[1] for h in found))]
        if not keep: continue
        total += len(keep); files += 1
        if not show: print(f"  {len(keep):3} {p}")
        else:
            for n, l in keep: print(f"{p}:{n}: {l[:170]}")
    print(f"two_sides: {total} lines in {files} files" + (f", {let} more allowed" if let else ""))
    if only or tree: return 0
    for r in stale: print(f"two_sides: STALE, nothing matches the allowed line: {r[0]}: {r[1]}")
    if total > LIMIT:
        print(f"two_sides: FAILED, {total} is above the limit of {LIMIT} (see --list; GameWorld.Sides.cs has the questions to ask)")
        return 1
    return 1 if stale else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
