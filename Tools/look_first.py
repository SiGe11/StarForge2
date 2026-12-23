#!/usr/bin/env python3
"""What sessions spend before their first write (backlog 101: look first), from transcripts and the session ledger.

  look_first.py                 sessions before the rule, under the first soft line, and since it was made stricter
  look_first.py --list          one line a session too
  look_first.py --asks          the author's typed messages that may ask for research, to read and count by hand
  look_first.py --strong         leave out ledger records that may be a peer's write (weak)
  look_first.py --selftest

First write = the first ledger path outside the backlog, the session table and memory. Context = input + cache read +
cache write of every call; "with subagents" adds theirs (a scout's before the first write counts there). Claude Code may delete old transcripts: the baseline is kept in
docs/measurements.md. Read-only.
"""
import argparse, datetime as dt, glob, json, os, re, statistics as st, subprocess, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
LOGS = os.path.expanduser("~/.claude/projects/" + ROOT.replace("/", "-"))
SOFT = dt.datetime(2026, 12, 22, 15, 15).timestamp()  # local time the first CLAUDE.md line went in
RULE = dt.datetime(2026, 12, 23, 9, 30).timestamp()   # made stricter: every prompt and the Definition of done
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


def spent(m):
    u = m.get("usage", {})
    return sum(u.get(k) or 0 for k in ("input_tokens", "cache_read_input_tokens", "cache_creation_input_tokens"))


def read(records, ledger, subs=(), weak=True):
    """One session: start, calls, context, and calls/context/looks before the first write (None: it wrote nothing)."""
    first = min((r["ts"] for r in ledger if r.get("ts") and (weak or not r.get("weak")) and any(not SKIP.search(p) for p in r.get("paths", []))), default=None)
    s = dict(start=None, title="", calls=0, ctx=0, pre=None, looks=0, web=0, asks=[])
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
            s["calls"] += 1
            s["ctx"] += spent(m)
        if s["pre"] is None:
            uses = [b for b in m.get("content", []) if b.get("type") == "tool_use"]
            s["looks"] += sum(b["name"] in ("WebSearch", "WebFetch", "Agent") for b in uses)
            s["web"] += sum(b["name"] in ("WebSearch", "WebFetch") or (b.get("input") or {}).get("subagent_type") == "web-fetch" for b in uses)
    s["all"], s["preall"] = s["ctx"], s["pre"][1] if s["pre"] else 0
    for records in subs:  # a subagent's own transcript: all its records are sidechain ones
        seen = set()
        for o in records:
            if o.get("type") == "assistant" and o["message"].get("id") not in seen:
                seen.add(o["message"].get("id"))
                s["all"] += spent(o["message"])
                if s["pre"] and when(o) < first:
                    s["preall"] += spent(o["message"])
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
        print(f"  with subagents: {med(lambda s: s['preall']) / 1e6:.1f}M before the first write, {med(lambda s: s['all']) / 1e6:.1f}M whole")
        print(f"  whole session: {med(lambda s: s['calls']):.0f} calls, {med(lambda s: s['ctx']) / 1e6:.1f}M context; "
              f"before the first write, web or agent look: {sum(s['looks'] > 0 for s in w)}, web: {sum(s['web'] > 0 for s in w)} of {len(w)}")
    print(f"  commits: {n}, repairs by subject {f} ({f / n:.0%})" if n else "  commits: 0")


def selftest():
    def a(i, t, tool=None):
        return dict(type="assistant", timestamp=f"2026-01-01T00:00:{t:02d}Z", message=dict(
            id=i, usage=dict(input_tokens=1, cache_read_input_tokens=9), content=[dict(type="tool_use", name=tool)] if tool else []))
    base = dt.datetime(2026, 1, 1, tzinfo=dt.timezone.utc).timestamp()
    rec = [a("x", 1, "WebSearch"), a("x", 1), a("y", 5), dict(type="user", message=dict(content="did u research it")), a("z", 9, "Agent")]
    s = read(rec, [dict(ts=base + 2, paths=["docs/backlog.md"]), dict(ts=base + 7, paths=["Tools/a.py"])])
    assert (s["calls"], s["ctx"], s["pre"], s["looks"], s["web"], len(s["asks"])) == (3, 30, (2, 20), 1, 1, 1), s
    assert read(rec, [])["pre"] is None
    s = read(rec, [dict(ts=base + 7, paths=["Tools/a.py"])], [[dict(a("p", 6), isSidechain=True), dict(a("q", 8), isSidechain=True)]])
    assert (s["pre"][1], s["preall"], s["ctx"], s["all"]) == (20, 30, 30, 50), s
    led = [dict(ts=base + 2, paths=["a"], weak="x"), dict(ts=base + 7, paths=["b"])]
    assert (read(rec, led)["pre"][0], read(rec, led, weak=False)["pre"][0]) == (1, 2)
    print("selftest passed")


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    for f in ("--list", "--asks", "--strong", "--selftest"):
        p.add_argument(f, action="store_true")
    o = p.parse_args()
    if o.selftest:
        return selftest()
    ss = [read(lines(f), lines(os.path.join(ROOT, ".git/sf_ledger", os.path.basename(f))),
               [lines(x) for x in glob.glob(f[:-6] + "/subagents/*.jsonl")], not o.strong) for f in glob.glob(LOGS + "/*.jsonl")]
    ss = sorted((s for s in ss if s["start"]), key=lambda s: s["start"])
    if not ss:
        sys.exit("no transcripts under " + LOGS)
    for s in ss:
        tag = "since " if s["start"] >= RULE else "soft  " if s["start"] >= SOFT else "before"
        if o.list and s["pre"] and s["calls"] >= MIN_CALLS:
            print(f"{tag} {s['title'][:44]:44} {s['calls']:5} calls {s['ctx'] / 1e6:6.1f}M | first write after {s['pre'][0]:4} calls {s['pre'][1] / 1e6:5.1f}M, looks {s['looks']}, web {s['web']}")
        if o.asks:
            for n, t in s["asks"]:
                print(f"{tag} {s['title'][:40]} (call {n} of {s['calls']}): {t[:240]!r}")
    summary("before the rule", [s for s in ss if s["start"] < SOFT], ss[0]["start"], SOFT)
    summary("under the first line", [s for s in ss if SOFT <= s["start"] < RULE], SOFT, RULE)
    summary("since the rule", [s for s in ss if s["start"] >= RULE], RULE, dt.datetime.now().timestamp())


if __name__ == "__main__":
    main()
