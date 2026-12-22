#!/usr/bin/env python3
"""What sessions spend before their first write (backlog 101: look first), from transcripts and the session ledger.

  look_first.py                 sessions started before the rule against those since
  look_first.py --list          one line a session too
  look_first.py --asks          the author's typed messages that may ask for research, to read and count by hand
  look_first.py --selftest

First write = the first ledger path outside the backlog, the session table and memory. Context = input + cache read +
cache write of the main session's calls (subagents apart). Claude Code may delete old transcripts: the baseline is kept in
docs/measurements.md. Read-only.
"""
import argparse, datetime as dt, glob, json, os, re, statistics as st, subprocess, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
LOGS = os.path.expanduser("~/.claude/projects/" + ROOT.replace("/", "-"))
RULE = dt.datetime(2026, 12, 22, 15, 15).timestamp()  # local time the CLAUDE.md line went in
SKIP = re.compile(r"SESSION_|/memory/|docs/backlog")
ASKS = re.compile(r"research|internet|look (it )?up|best practi[cs]e|already (done|have|exist)|kutas|keress|n[eé]zz", re.I)
MIN_CALLS = 15


def lines(path):
    if os.path.exists(path):
        with open(path, errors="ignore") as f:
            for l in f:
                try:
                    yield json.loads(l)
                except ValueError:
                    pass


def when(o):
    return dt.datetime.fromisoformat(o["timestamp"].replace("Z", "+00:00")).timestamp()


def typed(o):
    """The author's own words in a user record, or ''."""
    if o.get("type") != "user" or o.get("isMeta") or o.get("isSidechain"):
        return ""
    c = (o.get("message") or {}).get("content") or ""
    if not isinstance(c, str):
        c = " ".join(b.get("text", "") for b in c if isinstance(b, dict) and b.get("type") == "text")
    c = re.sub(r"<system-reminder>.*?</system-reminder>", "", c, flags=re.S).strip()
    return "" if c.startswith("<") or len(c) > 1500 else c


def read(records, ledger):
    """One session: start, calls, context, and calls/context/looks before the first write (None: it wrote nothing)."""
    first = min((r["ts"] for r in ledger if r.get("ts") and any(not SKIP.search(p) for p in r.get("paths", []))), default=None)
    s = dict(start=None, title="", calls=0, ctx=0, pre=None, looks=0, asks=[])
    seen = set()
    for o in records:
        s["title"] = o.get("customTitle") or o.get("aiTitle") or s["title"]
        t = typed(o)
        if t and ASKS.search(t):
            s["asks"].append((s["calls"], t))
        if o.get("type") != "assistant" or o.get("isSidechain"):
            continue
        s["start"] = s["start"] or when(o)
        if s["pre"] is None and first and when(o) >= first:
            s["pre"] = (s["calls"], s["ctx"])
        m = o["message"]
        if m.get("id") not in seen:
            seen.add(m.get("id"))
            u = m.get("usage", {})
            s["calls"] += 1
            s["ctx"] += sum(u.get(k) or 0 for k in ("input_tokens", "cache_read_input_tokens", "cache_creation_input_tokens"))
        if s["pre"] is None:
            s["looks"] += sum(b.get("type") == "tool_use" and b["name"] in ("WebSearch", "WebFetch", "Agent") for b in m.get("content", []))
    return s


def fixes(a, b):
    """Commits between two times, and how many repair earlier work by their subject."""
    out = subprocess.run(["git", "log", "--format=%ct %s"], cwd=ROOT, capture_output=True, text=True).stdout.splitlines()
    subj = [l.split(" ", 1)[1] for l in out if a <= int(l.split(" ", 1)[0]) < b]
    return len(subj), sum(bool(re.search(r"\b(fix(es|ed)?|revert|correct(s|ed)?|repair(s|ed)?)\b", x, re.I)) for x in subj)


def summary(name, ss, a, b):
    w = [s for s in ss if s["pre"] and s["calls"] >= MIN_CALLS]
    n, f = fixes(a, b)
    print(f"{name}: {len(w)} sessions that wrote" + ("" if w else " (nothing to compare yet)"))
    if w:
        med = lambda g: st.median(g(s) for s in w)
        print(f"  before the first write: {med(lambda s: s['pre'][0]):.0f} calls, {med(lambda s: s['pre'][1]) / 1e6:.1f}M context, "
              f"{med(lambda s: s['pre'][1] / s['ctx']):.0%} of the session (medians)")
        print(f"  whole session: {med(lambda s: s['calls']):.0f} calls, {med(lambda s: s['ctx']) / 1e6:.1f}M context; "
              f"web or agent look before the first write: {sum(s['looks'] > 0 for s in w)} of {len(w)}")
    print(f"  commits: {n}, repairs by subject {f} ({f / n:.0%})" if n else "  commits: 0")


def selftest():
    def a(i, t, tool=None):
        return dict(type="assistant", timestamp=f"2026-01-01T00:00:{t:02d}Z", message=dict(
            id=i, usage=dict(input_tokens=1, cache_read_input_tokens=9), content=[dict(type="tool_use", name=tool)] if tool else []))
    base = dt.datetime(2026, 1, 1, tzinfo=dt.timezone.utc).timestamp()
    rec = [a("x", 1, "WebSearch"), a("x", 1), a("y", 5), dict(type="user", message=dict(content="did u research it")), a("z", 9, "Agent")]
    s = read(rec, [dict(ts=base + 2, paths=["docs/backlog.md"]), dict(ts=base + 7, paths=["Tools/a.py"])])
    assert (s["calls"], s["ctx"], s["pre"], s["looks"], len(s["asks"])) == (3, 30, (2, 20), 1, 1), s
    assert read(rec, [])["pre"] is None
    print("selftest passed")


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    for f in ("--list", "--asks", "--selftest"):
        p.add_argument(f, action="store_true")
    o = p.parse_args()
    if o.selftest:
        return selftest()
    ss = [read(lines(f), lines(os.path.join(ROOT, ".git/sf_ledger", os.path.basename(f)))) for f in glob.glob(LOGS + "/*.jsonl")]
    ss = sorted((s for s in ss if s["start"]), key=lambda s: s["start"])
    if not ss:
        sys.exit("no transcripts under " + LOGS)
    for s in ss:
        tag = "since " if s["start"] >= RULE else "before"
        if o.list and s["pre"] and s["calls"] >= MIN_CALLS:
            print(f"{tag} {s['title'][:44]:44} {s['calls']:5} calls {s['ctx'] / 1e6:6.1f}M | first write after {s['pre'][0]:4} calls {s['pre'][1] / 1e6:5.1f}M, looks {s['looks']}")
        if o.asks:
            for n, t in s["asks"]:
                print(f"{tag} {s['title'][:40]} (call {n} of {s['calls']}): {t[:240]!r}")
    summary("before the rule", [s for s in ss if s["start"] < RULE], ss[0]["start"], RULE)
    summary("since the rule", [s for s in ss if s["start"] >= RULE], RULE, dt.datetime.now().timestamp())


if __name__ == "__main__":
    main()
