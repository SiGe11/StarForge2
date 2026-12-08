#!/usr/bin/env python3
"""Offline doctrine search for the opponent AI (audit proposal 6): proposes doctrine variants, scores each in the
self-play league (Tools/league.py) against the shipped doctrine and the scripted anchors, keeps a leaderboard and
writes a proposal for the user. It never edits the shipped numbers or DoctrineVersion: a variant is a JSON file the
eval player loads only under -sfleague (EvalOverrides, off in every other run).

  python3 Tools/doctrine_search.py init DIR [--sides ai:drawn:drawn ...] [--anchors Rusher Macro Turtle Harasser]
                                            [--seeds 1000 1037] [--cap 720]
  python3 Tools/doctrine_search.py run DIR [--generations 2] [--population 4] [--parents 2] [--build | --app APP]
  python3 Tools/doctrine_search.py board DIR          # the leaderboard and the proposal from what has been played
  python3 Tools/doctrine_search.py baseline           # print the shipped doctrine as parsed (plan x feature)

A generation: the proposers write `population` candidates (DIR/doctrines/<name>.json), league.py plays every candidate
against "shipped" and each anchor on every seed with sides swapped (a candidate and "shipped" take the same side spec, so the same opening and tech path; not true mirrors, see league.py), the whole league is refitted and the leaderboard (DIR/leaderboard.txt,
.json) and proposal (DIR/proposal.md) rewritten. The next generation's parents are the best `parents` by rating.
Everything is in DIR, so a stopped search resumes (games already played are not played again).

Proposers (the seam): a proposer is `f(ctx, n) -> [variant dicts]`; `PROPOSERS` lists them in the order they fill a
generation. "inbox" takes the JSON files dropped in DIR/inbox/ (each a DoctrineVariant: {"name", "baseDoctrine",
"set": [{"plan", "feature", "value"}], "timingScale"}), checks them, and moves them to DIR/inbox/taken/: the place for
candidates written offline by hand or by a language model reading DIR/leaderboard.json and the baseline (no model is
called from here, and none ever runs inside a match). "mutate" perturbs the parents (generation 0: the shipped doctrine):
2-4 weights each, gaussian sd 0.4, clamped to the selector's -4..4, and sometimes the push-timing scale.
"""
import argparse, json, math, os, random, re, shutil, signal, sys, time

TOOLS = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(TOOLS)
sys.path.insert(0, TOOLS)
import league

SELECTOR = os.path.join(ROOT, "Assets", "StarForge", "Scripts", "AI", "StrategySelector.cs")
AITYPES = os.path.join(ROOT, "Assets", "StarForge", "Scripts", "AI", "AITypes.cs")
ANCHORS = ["Rusher", "Macro", "Turtle", "Harasser"]
CLAMP = 4.0


# ---------------------------------------------------------------- the shipped doctrine, parsed from the source
def enum_members(text, name):
    m = re.search(r"enum\s+" + name + r"\s*\{([^}]*)\}", text)
    body = re.sub(r"//[^\n]*", "", m.group(1))
    return [x.split("=")[0].strip() for x in body.split(",") if x.split("=")[0].strip() and x.strip() != "Count"]


def baseline(kind="legacy"):
    """{(plan, feature): value} of DoctrineLegacy (or DoctrineVaried: a full copy with its own numbers), the plans and
    the features (in the selector's order)."""
    src = open(SELECTOR).read()
    feats = enum_members(src, "F")
    plans = [p for p in enum_members(open(AITYPES).read(), "Strategy") if p != "Count"]
    m = re.search(r"void Doctrine" + ("Varied" if kind == "varied" else "Legacy") + r"\(\)\s*\{(.*?)\n        \}", src, re.S)
    w = {}
    for p, f, v in re.findall(r"W\(Strategy\.(\w+),\s*F\.(\w+),\s*(-?[0-9.]+)f?\)", m.group(1)):
        w[(p, f)] = float(v)
    if len(w) < 20:
        raise SystemExit(f"doctrine_search: only {len(w)} weights parsed from the {kind} doctrine: has its form changed?")
    return w, plans, feats


def check(v, plans, feats):
    if not isinstance(v, dict) or not isinstance(v.get("set", []), list) or not all(isinstance(x, dict) for x in v.get("set", [])):
        return "a JSON object with a list of {plan, feature, value} in set"
    if not re.fullmatch(r"[A-Za-z0-9_.+-]+", v.get("name", "")):
        return "a name of letters, digits and _.+- only"
    if v.get("baseDoctrine", "legacy") not in ("legacy", "varied"):
        return "baseDoctrine legacy or varied"
    ts = v.get("timingScale", 1.0)
    if not (isinstance(ts, (int, float)) and 0.5 <= ts <= 2.0):
        return "timingScale 0.5-2"
    if v.get("apmScale", 1.0) != 1.0:
        return "apmScale is a handicap for validating the league, not doctrine"
    for s in v.get("set", []):
        if s.get("plan") not in plans or s.get("feature") not in feats:
            return f"no plan/feature {s.get('plan')}.{s.get('feature')}"
        x = s.get("value")
        if not isinstance(x, (int, float)) or not math.isfinite(x) or abs(x) > CLAMP:
            return f"{s['plan']}.{s['feature']} = {x} (-4..4)"
    return None


def as_map(v):
    return {(s["plan"], s["feature"]): s["value"] for s in v.get("set", [])}


# ---------------------------------------------------------------- proposers (the seam)
def propose_inbox(ctx, n):
    inbox = os.path.join(ctx["dir"], "inbox")
    taken = os.path.join(inbox, "taken")
    os.makedirs(taken, exist_ok=True)
    out = []
    for fn in sorted(os.listdir(inbox)):
        if len(out) >= n or not fn.endswith(".json"):
            continue
        p = os.path.join(inbox, fn)
        try:
            v = json.load(open(p))
            err = check(v, ctx["plans"], ctx["feats"])
            if not err:
                v.setdefault("baseDoctrine", "legacy"); v.setdefault("set", []); v.setdefault("timingScale", 1.0)
                err = f"name {v['name']} taken or reserved" if v["name"] in ctx["known"] | ctx["reserved"] else None
        except Exception as e:   # anything a hand-written file can do wrong refuses it, never the search
            err = f"{type(e).__name__}: {e}"
        if err:
            print(f"doctrine_search: inbox {fn} refused: {err}")
            shutil.move(p, os.path.join(taken, fn + ".refused"))
            continue
        v["origin"] = "inbox " + fn
        shutil.move(p, os.path.join(taken, fn))
        out.append(v)
    return out


def propose_mutate(ctx, n):
    rng = ctx["rng"]
    parents = ctx["parents"] or [{"name": "shipped", "baseDoctrine": "legacy", "set": [], "timingScale": 1.0}]
    keys = [(p, f) for p in ctx["plans"] for f in ctx["feats"]]
    out = []
    for k in range(n):
        par = parents[k % len(parents)]
        kind = par.get("baseDoctrine", "legacy")   # a child keeps its parent's base doctrine
        base = ctx["bases"][kind]
        cur = dict(as_map(par))
        changed = []
        for _ in range(rng.randint(2, 4)):
            # Mostly a weight the doctrine already uses (its shape), now and then a new one (a feature it ignores).
            key = rng.choice(list(base)) if rng.random() < 0.8 else rng.choice(keys)
            old = cur.get(key, base.get(key, 0.0))
            new = round(max(-CLAMP, min(CLAMP, old + rng.gauss(0, 0.4))), 2)
            cur[key] = new
            changed.append(f"{key[0]}.{key[1]} {old:+.2f}->{new:+.2f}")
        ts = par.get("timingScale", 1.0)
        if rng.random() < 0.3:
            ts = round(max(0.5, min(2.0, ts * math.exp(rng.gauss(0, 0.12)))), 2)
            changed.append(f"timingScale {ts}")
        cur = {kk: vv for kk, vv in cur.items() if abs(vv - base.get(kk, 0.0)) > 1e-6}
        out.append({"name": f"g{ctx['gen']}m{k}", "baseDoctrine": kind,
                    "set": [{"plan": p, "feature": f, "value": v} for (p, f), v in sorted(cur.items())],
                    "timingScale": ts, "origin": f"mutate {par['name']}: " + ", ".join(changed)})
    return out


PROPOSERS = [propose_inbox, propose_mutate]


# ---------------------------------------------------------------- the search
def state_path(d):
    return os.path.join(d, "search.json")


def load_state(d):
    with open(state_path(d)) as f:
        return json.load(f)


def save_state(d, st):
    with open(state_path(d) + ".tmp", "w") as f:
        json.dump(st, f, indent=1)
    os.replace(state_path(d) + ".tmp", state_path(d))


def league_config(st):
    ents = [{"name": "shipped", "side": st["sides"]}]
    ents += [{"name": a, "side": f"scripted:{a}"} for a in st["anchors"]]
    ents += [{"name": c["name"], "side": st["sides"], "doctrine": c["file"]} for c in st["candidates"]]
    return {"name": "doctrine-search", "cap": st["cap"], "seeds": st["seeds"], "reference": "shipped",
            "entrants": ents, "opponents": ["shipped"] + st["anchors"]}


def write_config(d, st):
    cfg = league_config(st)
    with open(os.path.join(d, "config.json"), "w") as f:
        json.dump(cfg, f, indent=1)
    return league.load_config(os.path.join(d, "config.json"))


def board(d, st, write=True):
    cfg = write_config(d, st)
    text, rt = league.rate(cfg, d)
    bases = {k: baseline(k)[0] for k in ("legacy", "varied")}
    cands = []
    for c in st["candidates"]:
        if c["name"] in rt and rt[c["name"]][2] > 0:
            elo, ci, n = rt[c["name"]]
            cands.append(dict(c, elo=elo, ci=ci, games=n))
    cands.sort(key=lambda c: -c["elo"])
    lines = [f"Doctrine search: {len(st['candidates'])} candidates in {st['gen']} generation(s); against shipped (0) and "
             f"the anchors {', '.join(st['anchors'])}; seeds {st['seeds']}, cap {st['cap']} s, sides {st['sides']}", "",
             f"{'#':>2} {'candidate':<10} {'Elo':>6} {'95% +-':>7} {'games':>5}  changes from the shipped doctrine"]
    for i, c in enumerate(cands, 1):
        lines.append(f"{i:2d} {c['name']:<10} {c['elo']:6.0f} {c['ci']:7.0f} {c['games']:5d}  {c['origin']}")
    lines += ["", text]
    out = "\n".join(lines) + "\n"
    best = [c for c in cands if c["elo"] - c["ci"] > 0]
    if best:
        c = best[0]
        v = json.load(open(c["file"]))
        kind = v.get("baseDoctrine", "legacy")
        base = bases[kind]
        method = "DoctrineVaried" if kind == "varied" else "DoctrineLegacy"
        rows = [f"| {s['plan']} | {s['feature']} | {base.get((s['plan'], s['feature']), 0.0):+.2f} | {s['value']:+.2f} |" for s in v["set"]]
        prop = (f"# Doctrine proposal (offline search, {time.strftime('%Y-%m-%d')})\n\n"
                f"Candidate **{c['name']}** rated {c['elo']:+.0f} Elo (95% interval +-{c['ci']:.0f}, {c['games']} games) against the "
                f"shipped doctrine (same side specs, sides swapped) and against the scripted anchors. Nothing has been changed: taking it means "
                f"editing `StrategySelector.{method}` (its base doctrine; the varied one is opt-in) and bumping `DoctrineVersion` if it "
                f"is the default one, the user's decision, after a Full "
                f"evaluation on the edited tree.\n\nOrigin: {c['origin']}\n\n| plan | feature | shipped | proposed |\n|---|---|---|---|\n"
                + "\n".join(rows) + f"\n\ntimingScale (push threshold multiplier): {v.get('timingScale', 1.0)}\n\nVariant file: `{c['file']}`\n")
    else:
        prop = ("# Doctrine proposal\n\nNo candidate is better than the shipped doctrine beyond its 95% interval "
                f"({len(cands)} rated). Keep the shipped doctrine; the leaderboard is in leaderboard.txt.\n")
    if write:
        open(os.path.join(d, "leaderboard.txt"), "w").write(out)
        json.dump({"candidates": cands, "baselines": {k: {f"{p}.{f}": x for (p, f), x in b.items()} for k, b in bases.items()}},
                  open(os.path.join(d, "leaderboard.json"), "w"), indent=1)
        open(os.path.join(d, "proposal.md"), "w").write(prop)
    return out, cands


def cmd_init(a):
    d = os.path.abspath(a.dir)
    if os.path.exists(state_path(d)):
        raise SystemExit(f"{d} holds a search already")
    os.makedirs(os.path.join(d, "doctrines"), exist_ok=True)
    os.makedirs(os.path.join(d, "inbox"), exist_ok=True)
    save_state(d, {"sides": a.sides, "anchors": a.anchors, "seeds": a.seeds, "cap": a.cap, "gen": 0,
                   "candidates": [], "rng": a.rng})
    print(f"search in {d}; drop candidate JSONs in {d}/inbox to have them tried first")
    return 0


def cmd_run(a):
    d = os.path.abspath(a.dir)
    st = load_state(d)
    w, plans, feats = baseline()
    bases = {"legacy": w, "varied": baseline("varied")[0]}
    app = league.ensure_app(d, a.app, a.build)
    if st["candidates"]:
        # A stopped search first plays what its last generation left, before ranking parents on it.
        cfg = write_config(d, st)
        left = [g for g in league.schedule(cfg) if not league.clean(os.path.join(d, "games", g[0] + ".json"))]
        if left:
            print(f"doctrine_search: {len(left)} games of generation {st['gen'] - 1} left to play first")
            code = league.run_games(cfg, d, app, a.timeout, a.max_pressure)
            if code not in (0, 3):
                return code
    for _ in range(a.generations):
        _, cands = board(d, st, write=False) if st["candidates"] else ("", [])
        ctx = {"dir": d, "gen": st["gen"], "rng": random.Random(st["rng"] * 1009 + st["gen"]), "bases": bases,
               "reserved": {"shipped", *st["anchors"], *league.ANCHOR_NAMES},
               "plans": plans, "feats": feats, "known": {c["name"] for c in st["candidates"]},
               "parents": [json.load(open(c["file"])) | {"name": c["name"]} for c in cands[:a.parents]]}
        new = []
        for prop in PROPOSERS:
            if len(new) < a.population:
                new += prop(ctx, a.population - len(new))
        for v in new:
            v["name"] = v["name"] if v["name"] not in ctx["known"] else f"{v['name']}x{st['gen']}"
            err = check(v, plans, feats)
            if err:
                print(f"doctrine_search: candidate {v['name']} dropped: {err}"); continue
            f = os.path.join(d, "doctrines", v["name"] + ".json")
            json.dump({k: v[k] for k in ("name", "baseDoctrine", "set", "timingScale")}, open(f, "w"), indent=1)
            # (apmScale is never written: a handicap, not doctrine)
            st["candidates"].append({"name": v["name"], "file": f, "gen": st["gen"], "origin": v["origin"]})
            ctx["known"].add(v["name"])
        st["gen"] += 1
        save_state(d, st)
        cfg = write_config(d, st)
        code = league.run_games(cfg, d, app, a.timeout, a.max_pressure)
        out, _ = board(d, st)
        print(out)
        if code not in (0, 3):
            return code
    print(open(os.path.join(d, "proposal.md")).read())
    return 0


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="cmd", required=True)
    i = sub.add_parser("init"); i.add_argument("dir")
    i.add_argument("--sides", nargs="+", default=["ai:drawn:drawn"], help="side specs both shipped and candidates take (game k: entry k mod len)")
    i.add_argument("--anchors", nargs="*", default=ANCHORS, choices=ANCHORS)
    i.add_argument("--seeds", nargs="+", type=int, default=[1000, 1037])
    i.add_argument("--cap", type=int, default=720)
    i.add_argument("--rng", type=int, default=1)
    r = sub.add_parser("run"); r.add_argument("dir")
    r.add_argument("--generations", type=int, default=1)
    r.add_argument("--population", type=int, default=4)
    r.add_argument("--parents", type=int, default=2)
    r.add_argument("--app"); r.add_argument("--build", action="store_true")
    r.add_argument("--timeout", type=float, default=900)
    r.add_argument("--max-pressure", type=int, default=2)
    b = sub.add_parser("board"); b.add_argument("dir")
    sub.add_parser("baseline")
    a = ap.parse_args()

    def stop(sig, _frame):
        raise SystemExit(128 + sig)   # so league.play's cleanup kills the player it started
    for sig in (signal.SIGTERM, signal.SIGHUP):
        signal.signal(sig, stop)
    if a.cmd == "init":
        return cmd_init(a)
    if a.cmd == "run":
        return cmd_run(a)
    if a.cmd == "board":
        d = os.path.abspath(a.dir)
        print(board(d, load_state(d))[0]); return 0
    w, plans, feats = baseline()
    print(f"{len(w)} weights, {len(plans)} plans, {len(feats)} features")
    for (p, f), v in sorted(w.items()):
        print(f"{p:<14} {f:<12} {v:+.2f}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
