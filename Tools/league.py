#!/usr/bin/env python3
"""Self-play league for the opponent AI, in the headless eval player (audit proposal 6).

  python3 Tools/league.py run CONFIG.json [--dir DIR] [--build | --app APP] [--timeout S] [--max-pressure 2]
  python3 Tools/league.py rate DIR            # fit and write DIR/table.txt from the games played so far
  python3 Tools/league.py show GAME.json      # one game's 30 s trace (ore, army, production, step 2's gates)

CONFIG (JSON):
  {"name": "validation", "cap": 720, "seeds": [1000, 1037], "reference": "shipped",
   "entrants": [
     {"name": "shipped",  "side": "ai:Standard:armour"},
     {"name": "handicapped", "side": "ai:Standard:armour", "doctrine": "Tools/league/handicapped.json"},
     {"name": "Turtle",   "side": "scripted:Turtle"}],
   "opponents": null}
An entrant may carry "wing" (Blue, Red, Green or Yellow: backlog 51, World/WingCreed): the player gets -sfwing0/1 and
that side plays its wing's doctrine. Every entrant takes a different wing or none does, all with the same "side"
list (the wings differ by their doctrine alone), and a scripted entrant takes none. A wing game whose result says
the doctrine was off (or a plain game whose result says it was on) fails its check. Tools/league/wings.json ranks
the four; Tools/league/wings_plain.json is the same AI with no doctrine, the plan-time baseline (design check 7).
A side is "ai:<opening>:<tech>" (Standard, FastExpand, EarlyGarrison, SkimmerFirst or drawn; armour, air, bio or drawn)
or "scripted:<Rusher|Macro|Turtle|Harasser>" (the old evaluation's archetypes, kept as fixed anchors). "side" may be a
list: game k of a pairing (its k-th seed) takes entry k mod len, so two doctrine entrants with the same list meet with
the same opening and tech path. Not true mirrors: team 0 is the proxy Commander (personality seed ^ 0xABCD, the CPU
influence backend, the player's Mech doctrine, Mech calls by event) and team 1 the AI's (GPU backend, a tempered Mech
doctrine, calls direct); the fit has no side term, so the side swaps even that out only on average. "opponents" (optional) limits the schedule to pairings with one of those
names (the doctrine search plays candidates against the shipped doctrine and the anchors, not each other). Scripted
entrants never meet each other. Every pairing is played on every seed with sides swapped.

Each game is one launch of the eval player (`-batchmode -sfmute -sfleague <cap> -sfleagueseed <seed> -sfside0/1 <spec>
[-sfdoctrine0/1 <json>] -sfevalout <game.json>`), muted (-sfmute: never sound unless a test needs it), one at a time, under the player lane's lock (.git/sf_queue/player.lock),
at low priority (Tools/background_run.py; `queue.py pause` stops it, `resume` goes on), `caffeinate -i` and a watchdog, with player_eval.py's isolation checks (the clone's launch counter rises; the user's prefs,
the AI memory file and the Editor's default report unchanged; exceptions in the log). Results go to DIR/games/<id>.json;
a stopped league resumes where it stopped (a game with a result and no failed check is not played again; a
failed one is, and is never rated). The app is cloned once into
DIR/app (a later build cannot change a league half-way); --build asks the Editor queue for a fresh snapshot first
(`call StarForge.EditorTools.BuildMac.BuildEvalSnapshot`). A league dir keeps its app: delete DIR/app to rebuild.

Rating: Bradley-Terry with a side term (side 0's edge, fitted with the ratings), a time cap or draw counted as half a win each way, a weak normal prior (sd 400 Elo) so an
entrant that wins or loses everything still has a finite rating; reported in Elo points against the reference with a
95% interval from the fit's curvature, plus the pairing matrix and how many games an entrant needs before two ratings
100 or 200 Elo apart can be told apart, from the per-game spread this league measured.
Exit: 0 all games played clean; 3 a game failed a check (exception, isolation, a missing result); 130 stopped.
"""
import argparse, fcntl, json, math, os, re, shutil, signal, subprocess, sys, time

TOOLS = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(TOOLS)
sys.path.insert(0, TOOLS)
import player_eval as pe   # isolation helpers (read only: prepare, user_prefs, eval_sessions, digests, EXC)

QDIR = os.path.join(ROOT, ".git", "sf_queue")
PLAYER_LOCK = os.path.join(QDIR, "player.lock")
SNAPSHOT_CALL = "StarForge.EditorTools.BuildMac.BuildEvalSnapshot"
ELO = 400.0 / math.log(10.0)
PRIOR_SD = 400.0 / ELO      # in logit units
ANCHOR_NAMES = ("Rusher", "Macro", "Turtle", "Harasser")
WINGS = ("Blue", "Red", "Green", "Yellow")


# ---------------------------------------------------------------- config and schedule
def load_config(path):
    with open(path) as f:
        cfg = json.load(f)
    base = os.path.dirname(os.path.abspath(path))
    names = set()
    for e in cfg["entrants"]:
        if e["name"] in names or not re.fullmatch(r"[A-Za-z0-9_.+-]+", e["name"]):
            raise SystemExit(f"entrant name {e['name']!r}: unique, letters, digits and _.+- only")
        names.add(e["name"])
        sides = e["side"] if isinstance(e["side"], list) else [e["side"]]
        for s in sides:
            if not re.fullmatch(r"(scripted:(Rusher|Macro|Turtle|Harasser))|(ai:(Standard|FastExpand|EarlyGarrison|SkimmerFirst|drawn):(armour|air|bio|drawn))", s):
                raise SystemExit(f"entrant {e['name']}: bad side {s!r}")
        e["sides"] = sides
        e["scripted"] = sides[0].startswith("scripted:")
        if e.get("doctrine"):
            if e["scripted"]:
                raise SystemExit(f"entrant {e['name']}: a scripted side has no doctrine")
            d = e["doctrine"]
            e["doctrine"] = d if os.path.isabs(d) else os.path.normpath(os.path.join(ROOT if os.path.exists(os.path.join(ROOT, d)) else base, d))
            if not os.path.isfile(e["doctrine"]):
                raise SystemExit(f"entrant {e['name']}: no doctrine file {e['doctrine']}")
        if e.get("wing") is not None:
            if e["wing"] not in WINGS:
                raise SystemExit(f"entrant {e['name']}: wing {e['wing']!r} is none of {', '.join(WINGS)}")
            if e["scripted"]:
                raise SystemExit(f"entrant {e['name']}: a scripted side has no wing (a wing's doctrine is the Commander's)")
    winged = [e for e in cfg["entrants"] if e.get("wing")]
    if winged:
        if len(winged) != len(cfg["entrants"]):
            raise SystemExit("wings: every entrant takes one or none does (the player takes both -sfwing0 and -sfwing1 or neither)")
        if len({e["wing"] for e in winged}) != len(winged):
            raise SystemExit("wings: two entrants on one wing would never meet (the player refuses one wing twice)")
        if len({tuple(e["sides"]) for e in winged}) != 1:
            raise SystemExit("wings: every wing entrant takes the same side list (the wings differ by their doctrine alone)")
    cfg.setdefault("cap", 720)
    cfg.setdefault("seeds", [1000, 1037])
    cfg.setdefault("reference", cfg["entrants"][0]["name"])
    if cfg["reference"] not in names:
        raise SystemExit(f"reference {cfg['reference']!r} is no entrant")
    return cfg


def schedule(cfg):
    """[(id, a, b, seed, k)]: a on side 0, b on side 1; every pairing on every seed both ways."""
    ents, opp = cfg["entrants"], cfg.get("opponents")
    out = []
    for i, a in enumerate(ents):
        for b in ents[i + 1:]:
            if a["scripted"] and b["scripted"]:
                continue
            if opp and a["name"] not in opp and b["name"] not in opp:
                continue
            for k, seed in enumerate(cfg["seeds"]):
                for x, y in ((a, b), (b, a)):
                    out.append((f"{x['name']}__{y['name']}__s{seed}", x, y, seed, k))
    return out


# ---------------------------------------------------------------- the app
def build_snapshot():
    """Asks the Editor queue for a fresh eval build and its APFS snapshot; returns the snapshot's StarForge.app."""
    q = [sys.executable, os.path.join(TOOLS, "queue.py")]
    r = subprocess.run(q + ["submit", "--label", "league: eval build + snapshot", "--minutes", "5", "--",
                            f"call {SNAPSHOT_CALL}"], capture_output=True, text=True)
    if r.returncode != 0 or not r.stdout.split():
        raise SystemExit(f"league: the build job was refused: {r.stdout}{r.stderr}")
    jid = r.stdout.split()[0]
    print(f"league: build job {jid}, awaiting it", flush=True)
    try:
        a = subprocess.run(q + ["await", jid], capture_output=True, text=True)
    except BaseException:
        subprocess.run(q + ["cancel", jid], capture_output=True)
        raise
    if a.returncode != 0:
        subprocess.run(q + ["cancel", jid], capture_output=True)
        raise SystemExit(f"league: build job {jid} ended {a.returncode}:\n{a.stdout[-2000:]}")
    text = open(os.path.join(QDIR, "results", jid + ".log"), errors="replace").read()
    part = text.split(f"$ editor.sh call {SNAPSHOT_CALL}", 1)
    part = part[1].split("\n--- console", 1)[0] if len(part) == 2 else ""
    found = re.findall(r"^snapshot: (/.*/StarForge\.app)[ \t]*$", part, re.M)
    if len(found) != 1 or not os.path.isdir(found[0]):
        raise SystemExit(f"league: build job {jid} gave no snapshot")
    return found[0]


def ensure_app(dirpath, app, build):
    """DIR/app/StarForge.app: the league's own clone (own bundle id, re-signed), made once."""
    mine = os.path.join(dirpath, "app", "StarForge.app")
    if os.path.isdir(mine):
        if build or app:
            print(f"league: keeping the app this league started with ({mine}); delete DIR/app to change it", flush=True)
        return mine
    snap = None
    if build:
        snap = app = build_snapshot()
    app = os.path.abspath(app or os.path.join(ROOT, "Builds", "eval", "StarForge.app"))
    if not os.path.isdir(app):
        raise SystemExit(f"league: no player at {app} (--build, or queue.py submit -- \"call {SNAPSHOT_CALL}\")")
    pe.prepare(app, mine)
    built = os.path.join(app, "Contents", "Resources", "Data", "Managed", "Assembly-CSharp.dll")
    with open(os.path.join(dirpath, "app", "source.txt"), "w") as f:
        f.write(f"{app}\nbuilt {time.ctime(os.path.getmtime(built if os.path.exists(built) else app))}\ntree {pe.tree_stamp()}\n")
    if snap:
        shutil.rmtree(os.path.dirname(snap), ignore_errors=True)
    return mine


# ---------------------------------------------------------------- one game
def wait_pressure(limit, minutes):
    t0 = time.time()
    told = False
    while True:
        try:
            lvl = int(subprocess.run(["sysctl", "-n", "kern.memorystatus_vm_pressure_level"], capture_output=True, text=True, timeout=5).stdout.strip())
        except (ValueError, OSError, subprocess.SubprocessError):
            return True
        if lvl <= limit:
            return True
        if time.time() - t0 > minutes * 60:
            return False
        if not told:
            print(f"league: memory pressure {lvl} over {limit}: waiting", flush=True)
            told = True
        time.sleep(30)


def play(app, dirpath, gid, a, b, seed, k, cfg, timeout):
    games = os.path.join(dirpath, "games")
    out, log = os.path.join(games, gid + ".json"), os.path.join(games, gid + ".log")
    tmp = out + ".part"
    spec = lambda e: e["sides"][k % len(e["sides"])]
    cmd = [pe.executable(app), "-batchmode", "-sfmute", "-sfleague", str(cfg["cap"]), "-sfleagueseed", str(seed),
           "-sfside0", spec(a), "-sfside1", spec(b), "-sfevalout", tmp, "-logFile", log]
    for t, e in ((0, a), (1, b)):
        if e.get("doctrine"):
            cmd += [f"-sfdoctrine{t}", e["doctrine"]]
    if a.get("wing"):
        cmd += ["-sfwing0", a["wing"], "-sfwing1", b["wing"]]
    pe.background_run.hold()
    # What the game must leave alone, as it is after a pause: he may have played in it.
    before_prefs, before_files, before_sessions = pe.user_prefs(), {p: pe.digest(p) for p in pe.WATCHED}, pe.eval_sessions()
    others = pe.other_games(os.path.join(dirpath, "app"))
    look = lambda: others.extend(o for o in pe.other_games(os.path.join(dirpath, "app")) if o not in others)
    t0 = time.time()
    p = subprocess.Popen(pe.background_run.low(cmd), stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True)
    try:
        code = pe.background_run.wait(p, timeout, look=look)
        if code is None:
            os.killpg(p.pid, signal.SIGKILL); p.wait(); code = 124
    except BaseException:
        try:
            os.killpg(p.pid, signal.SIGKILL)
        except ProcessLookupError:
            pass
        p.wait()
        raise
    if code < 0:
        code = 128 - code
    checks = []
    exc = 0
    if os.path.exists(log):
        with open(log, errors="replace") as f:
            exc = sum(1 for l in f if pe.EXC.match(l))
    if exc:
        checks.append(f"{exc} exceptions")
    if pe.eval_sessions() <= before_sessions:
        checks.append("isolation unproven")
    look()
    after_prefs = pe.user_prefs()
    changed = sorted(x for x in set(before_prefs) | set(after_prefs) if before_prefs.get(x) != after_prefs.get(x))
    if changed and not others:
        checks.append("user prefs changed: " + ", ".join(changed))
    after_files = {q: pe.digest(q) for q in pe.WATCHED}
    if any(before_files[m] != after_files[m] for m in pe.MEMORIES) and not pe.his_game(others):
        checks.append("AI memory changed")
    moved = [r for r in pe.DEFAULT_REPORTS if before_files[r] != after_files[r]]
    if moved and pe.writer_of(moved[0]) != "an Editor evaluation":
        checks.append("Editor's default report changed")
    res = None
    if code == 0 and os.path.exists(tmp):
        try:
            with open(tmp) as f:
                res = json.load(f)
        except ValueError as e:
            checks.append(f"result unparsed: {e}")
    elif code != 0:
        checks.append(f"player exit {code}")
    else:
        checks.append("no result")
    if res is not None:
        # A wing game that ran with the doctrine off (an old app, a dropped flag) would rate nothing: never rate it.
        want = bool(a.get("wing"))
        if bool(res.get("creed")) != want:
            checks.append(f"wing doctrine {'off' if want else 'on'} in the player (creed {res.get('creed')})")
        elif want:
            got = [sd.get("wing") for sd in res.get("sides", [])]
            if got != [a["wing"], b["wing"]]:
                checks.append(f"wings {got}, not {[a['wing'], b['wing']]}")
            elif not res.get("creedReads"):
                checks.append("wing doctrine on but never read")
        elif res.get("creedReads"):
            checks.append(f"doctrine read {res['creedReads']} times in a game with no wing")
        for t, e in ((0, a), (1, b)):
            if not e["scripted"] and "planTime" not in (res.get("sides") or [{}, {}])[t]:
                checks.append(f"side {t}: no planTime (an old app?)")
    rec = {"id": gid, "a": a["name"], "b": b["name"], "seed": seed, "specs": [spec(a), spec(b)], "wings": [a.get("wing"), b.get("wing")],
           "doctrines": [a.get("doctrine"), b.get("doctrine")], "exit": code, "wall": round(time.time() - t0, 1),
           "exceptions": exc, "checks": checks, "game": res}
    with open(out + ".tmp", "w") as f:
        json.dump(rec, f, indent=1)
    os.replace(out + ".tmp", out)
    if os.path.exists(tmp):
        os.remove(tmp)
    return rec


def clean(path):
    """A game with a result and no failed check (anything else is played again on resume)."""
    try:
        with open(path) as f:
            r = json.load(f)
    except (OSError, ValueError):
        return False
    return bool(r.get("game")) and not r.get("checks")


def run_games(cfg, dirpath, app, timeout, max_pressure, pressure_wait=30):
    os.makedirs(os.path.join(dirpath, "games"), exist_ok=True)
    todo = [g for g in schedule(cfg) if not clean(os.path.join(dirpath, "games", g[0] + ".json"))]
    total = len(schedule(cfg))
    print(f"league {cfg.get('name', '')}: {total} games, {total - len(todo)} played, {len(todo)} to play", flush=True)
    failed = 0
    os.makedirs(QDIR, exist_ok=True)
    for n, (gid, a, b, seed, k) in enumerate(todo, 1):
        if not wait_pressure(max_pressure, pressure_wait):
            print("league: memory pressure stayed high: stopping (resume later)")
            return 69
        lockf = open(PLAYER_LOCK, "a+")
        try:
            try:
                fcntl.flock(lockf, fcntl.LOCK_EX | fcntl.LOCK_NB)
            except BlockingIOError:
                print("league: waiting for the player lane", flush=True)
                fcntl.flock(lockf, fcntl.LOCK_EX)
            lockf.seek(0); lockf.truncate()
            lockf.write(f"pid {os.getpid()} league {cfg.get('name', '')} game {gid} since {time.strftime('%H:%M:%S')}\n"); lockf.flush()
            rec = play(app, dirpath, gid, a, b, seed, k, cfg, timeout)
        finally:
            fcntl.flock(lockf, fcntl.LOCK_UN); lockf.close()
        g = rec["game"]
        line = f"[{n}/{len(todo)}] {gid}: " + (f"{g['result']} at {g['length']:.0f}s, armies {g['sides'][0]['army']}/{g['sides'][1]['army']}" if g else "no result")
        line += f", wall {rec['wall']:.0f}s" + (f", CHECKS: {'; '.join(rec['checks'])}" if rec["checks"] else "")
        print(line, flush=True)
    ids = {g[0] for g in schedule(cfg)}
    failed = sum(1 for r in load_games(dirpath) if r["id"] in ids and (r.get("checks") or not r.get("game")))
    return 3 if failed else 0


# ---------------------------------------------------------------- rating
def load_games(dirpath):
    out = []
    for fn in sorted(os.listdir(os.path.join(dirpath, "games"))):
        if fn.endswith(".json"):
            with open(os.path.join(dirpath, "games", fn)) as f:
                out.append(json.load(f))
    return out


def score_of(rec):
    """Side 0's score: 1 won, 0 lost, 0.5 draw or time cap; None without a result."""
    g = rec.get("game")
    if not g:
        return None
    return {0: 1.0, 1: 0.0}.get(g["winner"], 0.5)


def invert(m):
    n = len(m)
    a = [row[:] + [1.0 if i == j else 0.0 for j in range(n)] for i, row in enumerate(m)]
    for c in range(n):
        p = max(range(c, n), key=lambda r: abs(a[r][c]))
        a[c], a[p] = a[p], a[c]
        piv = a[c][c]
        a[c] = [x / piv for x in a[c]]
        for r in range(n):
            if r != c and a[r][c]:
                f = a[r][c]
                a[r] = [x - f * y for x, y in zip(a[r], a[c])]
    return [row[n:] for row in a]


def fit(names, games):
    """MAP Bradley-Terry by Newton with a side term: games [(i, j, s)], i on side 0, s = i's score;
    P(i beats j) = logistic(theta_i - theta_j + side). Returns (theta, covariance of theta, side, side's SE)."""
    n = len(names)
    m = n + 1                      # the last parameter is side 0's edge (negative: side 1 is stronger)
    th = [0.0] * m
    for _ in range(100):
        g = [-t / PRIOR_SD ** 2 for t in th]
        h = [[(1.0 / PRIOR_SD ** 2 if a == b else 0.0) for b in range(m)] for a in range(m)]
        for i, j, s in games:
            p = 1.0 / (1.0 + math.exp(th[j] - th[i] - th[n]))
            x = {i: 1.0, j: -1.0, n: 1.0}
            w = p * (1 - p)
            for a, xa in x.items():
                g[a] += xa * (s - p)
                for b, xb in x.items():
                    h[a][b] += w * xa * xb
        cov = invert(h)
        step = [sum(cov[a][k] * g[k] for k in range(m)) for a in range(m)]
        th = [t + d for t, d in zip(th, step)]
        if max(abs(d) for d in step) < 1e-9:
            break
    return th[:n], [row[:n] for row in cov[:n]], th[n], math.sqrt(cov[n][n])


def rate(cfg, dirpath, write=True):
    names = [e["name"] for e in cfg["entrants"]]
    idx = {x: i for i, x in enumerate(names)}
    recs = [r for r in load_games(dirpath) if r["a"] in idx and r["b"] in idx]
    games, played, wdl = [], [0] * len(names), {}
    exc = sum(r.get("exceptions", 0) for r in recs)
    bad = [r["id"] for r in recs if r.get("checks")]
    recs = [r for r in recs if not r.get("checks")]   # a game failing a check (an exception, isolation) is not rated
    caps = sum(1 for r in recs if r.get("game") and r["game"]["winner"] < 0)
    draws = sum(1 for r in recs if r.get("game") and r["game"]["winner"] == 2)
    for r in recs:
        s = score_of(r)
        if s is None:
            continue
        i, j = idx[r["a"]], idx[r["b"]]
        games.append((i, j, s))
        played[i] += 1; played[j] += 1
        for x, y, v in ((i, j, s), (j, i, 1 - s)):
            c = wdl.setdefault((x, y), [0, 0, 0])
            c[0 if v == 1 else 2 if v == 0 else 1] += 1
    th, cov, side, side_se = fit(names, games)
    ref = idx[cfg["reference"]]
    rows = []
    for i, x in enumerate(names):
        var = cov[i][i] + cov[ref][ref] - 2 * cov[i][ref] if i != ref else 0.0
        se = math.sqrt(max(var, 0.0))
        # Centred: the rating against the field's mean (the common shift only the prior pins down is left out).
        n_ = len(names)
        cvar = cov[i][i] - 2.0 / n_ * sum(cov[i]) + sum(map(sum, cov)) / n_ ** 2
        rows.append((x, (th[i] - th[ref]) * ELO, 1.96 * se * ELO, played[i], math.sqrt(max(cvar, 0.0))))
    # The per-game spread (model-based, from the fit's curvature at the ratings this league found): an entrant's
    # centred SE times the root of its games, averaged over entrants that played; games needed for a 95% interval on
    # a difference of d Elo, both entrants with n games.
    spreads = [r[4] * math.sqrt(r[3]) for r in rows if r[3] > 0]
    c = sum(spreads) / len(spreads) if spreads else 2.0
    need = {d: math.ceil(2 * (1.96 * c * ELO / d) ** 2) for d in (100, 200, 300)}
    # Side-swapped pairs (same pairing, same seed): did the outcome hold when the sides changed?
    pairs, split = {}, 0
    for r in recs:
        s = score_of(r)
        if s is None:
            continue
        key = (frozenset((r["a"], r["b"])), r["seed"])
        pairs.setdefault(key, []).append(s if r["a"] < r["b"] else 1 - s)
    both = [v for v in pairs.values() if len(v) == 2]
    split = sum(1 for v in both if v[0] != v[1])
    kind = {e["name"]: ("anchor" if e["scripted"] else "doctrine " + os.path.basename(e["doctrine"]) if e.get("doctrine") else "shipped doctrine")
                + (f", wing {e['wing']}" if e.get("wing") else "") for e in cfg["entrants"]}
    # Pairs further apart than two standard errors of their difference (the wing league's pass mark: design section 8).
    apart = []
    for i in range(len(names)):
        for j in range(i + 1, len(names)):
            if not played[i] or not played[j]:
                continue
            se = math.sqrt(max(cov[i][i] + cov[j][j] - 2 * cov[i][j], 0.0))
            d = th[i] - th[j]
            if abs(d) > 2 * se:
                hi, lo = (names[i], names[j]) if d > 0 else (names[j], names[i])
                apart.append(f"{hi} over {lo} by {abs(d) * ELO:.0f} Elo (two SE {2 * se * ELO:.0f})")
    # Plan time per entrant (the Commander's seconds in each plan, from results that carry it): share of its plan time,
    # and the share of its games that ran the plan at all.
    plan, ran, pgames = {}, {}, {}
    for r in recs:
        g = r.get("game")
        if not g:
            continue
        for t, x in ((0, r["a"]), (1, r["b"])):
            pt = (g.get("sides") or [{}, {}])[t].get("planTime")
            if not pt:
                continue
            pgames[x] = pgames.get(x, 0) + 1
            for k, v in pt.items():
                plan.setdefault(x, {}).setdefault(k, 0.0)
                plan[x][k] += v
                if v > 0:
                    ran.setdefault(x, {}).setdefault(k, 0)
                    ran[x][k] += 1
    lines = [f"League {cfg.get('name', '')}: {len(games)} games with a result of {len(schedule(cfg))} scheduled, "
             f"cap {cfg['cap']} s, seeds {cfg['seeds']}, sides swapped; time caps {caps}, draws {draws} (half a win each way); "
             f"exceptions {exc}; games failing a check {len(bad)}" + (f" ({', '.join(bad[:6])}{' ...' if len(bad) > 6 else ''})" if bad else ""),
             f"Bradley-Terry with a side term, Elo points against {cfg['reference']} (0), 95% interval from the fit (prior sd 400 Elo); "
             f"side 0's edge {side * ELO:+.0f} +-{1.96 * side_se * ELO:.0f} Elo (negative: side 1, the AI's usual seat, is stronger)", "",
             f"{'entrant':<16} {'rating':>7} {'95% +-':>7} {'games':>5}  score   kind"]
    for x, rt, ci, n, _ in sorted(rows, key=lambda r: -r[1]):
        i = idx[x]
        sc = sum((v[0] + 0.5 * v[1]) for (p, q), v in wdl.items() if p == i)
        lines.append(f"{x:<16} {rt:7.0f} {ci:7.0f} {n:5d}  {sc:4.1f}/{n:<3d} {kind[x]}")
    lines += ["", "Pairing matrix (row's wins-draws/caps-losses against the column):",
              " " * 16 + "".join(f"{x[:10]:>11}" for x in names)]
    for i, x in enumerate(names):
        cells = []
        for j in range(len(names)):
            v = wdl.get((i, j))
            cells.append(f"{'-' if i == j else (f'{v[0]}-{v[1]}-{v[2]}' if v else '.'):>11}")
        lines.append(f"{x:<16}" + "".join(cells))
    lines += ["", f"Per-game spread (model-based: an entrant's centred standard error x root of its games, mean over entrants): {c:.2f} logit "
                  f"= {c * ELO:.0f} Elo. Games each entrant needs for a 95% interval on the difference to exclude 0: "
                  + ", ".join(f"{d} Elo apart {n}" for d, n in need.items()) + ".",
              f"Side swaps: {len(both)} pairing-seed pairs played both ways, {split} came out differently with the sides swapped.",
              "Pairs further apart than two standard errors: " + ("; ".join(apart) if apart else "none") + "."]
    if plan:
        keys = sorted({k for x in plan for k in plan[x]})
        lines += ["", "Plan time (share of the entrant's plan seconds, % / games that ran the plan at all, %):",
                  " " * 16 + "".join(f"{k[:13]:>14}" for k in keys)]
        for x in names:
            if x not in plan:
                continue
            tot = sum(plan[x].values()) or 1.0
            lines.append(f"{x:<16}" + "".join(f"{100 * plan[x].get(k, 0) / tot:6.1f} /{100 * ran.get(x, {}).get(k, 0) / pgames[x]:5.0f}  " for k in keys))
    text = "\n".join(lines) + "\n"
    if write:
        with open(os.path.join(dirpath, "table.txt"), "w") as f:
            f.write(text)
        with open(os.path.join(dirpath, "ratings.json"), "w") as f:
            json.dump({"reference": cfg["reference"], "entrants": {x: {"elo": rt, "ci95": ci, "games": n} for x, rt, ci, n, _ in rows},
                       "spread_logit": c, "side0_elo": side * ELO, "side0_ci95": 1.96 * side_se * ELO, "games_needed": need, "results": len(games), "exceptions": exc, "failed": bad, "apart": apart,
                       "planShare": {x: {k: v / (sum(plan[x].values()) or 1.0) for k, v in plan[x].items()} for x in plan}}, f, indent=1)
    return text, {x: (rt, ci, n) for x, rt, ci, n, _ in rows}


# ---------------------------------------------------------------- commands
def cmd_show(path):
    with open(path) as f:
        rec = json.load(f)
    g = rec["game"]
    if not g:
        print(f"{rec['id']}: no result ({'; '.join(rec['checks'])})"); return 1
    print(f"{rec['id']}: {g['result']} at {g['length']} s (seed {g['seed']}, cap {g['cap']}); checks: {rec['checks'] or 'clean'}")
    for t, s in enumerate(g["sides"]):
        print(f"  side {t} {rec[('a', 'b')[t]]} [{s['spec']}, {s['doctrine']}]: army {s['army']}, structures {s['structures']}, "
              f"workers {s['workers']}, ore {s['ore']} (mined {s['oreMined']}), {s['mech']}" +
              (f"; {s['waves']} waves, longest plan {s['longestPlan']}; {s.get('personality', '')}" if "waves" in s else ""))
    names = g["prodNames"]
    prev = [None, None]
    print("  t     | side 0: ore army G W F work plan | side 1: ore army G W F work plan   (step 2 per 30 s: Garrison wanted -> outcome counts)")
    for smp in g["trace"]:
        cols, held = [], []
        for t, s in enumerate(smp["sides"]):
            cols.append(f"{s['ore']:5d} {s['army']:5d} {s['garrisons']} {s['workshops']} {s['foundries']} {s['workers']:3d} {s.get('plan', '-')[:14]:<14}")
            if "prodHeld" in s:
                d = [x - (prev[t][i] if prev[t] else 0) for i, x in enumerate(s["prodHeld"])]
                prev[t] = s["prodHeld"]
                g_ = ", ".join(f"{names[i]} {v}" for i, v in enumerate(d[:len(names)]) if v)
                w_ = ", ".join(f"{names[i]} {v}" for i, v in enumerate(d[len(names):]) if v)
                if g_ or w_:
                    held.append(f"side {t}: G[{g_ or '-'}] W[{w_ or '-'}]")
        print(f"  {smp['t']:5d} | " + " | ".join(cols) + ("   " + "; ".join(held) if held else ""))
    return 0


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="cmd", required=True)
    r = sub.add_parser("run")
    r.add_argument("config")
    r.add_argument("--dir", help="league folder (default Builds/eval/league/<config name>)")
    r.add_argument("--app", help="a built eval player (default Builds/eval/StarForge.app); ignored once DIR/app exists")
    r.add_argument("--build", action="store_true", help="ask the Editor queue for a fresh eval build first")
    r.add_argument("--timeout", type=float, default=900, help="seconds a game may take (default 900)")
    r.add_argument("--max-pressure", type=int, default=2, help="memory pressure level to wait under (1 normal, 2 warn)")
    t = sub.add_parser("rate"); t.add_argument("dir")
    s = sub.add_parser("show"); s.add_argument("game")
    a = ap.parse_args()
    if a.cmd == "show":
        return cmd_show(a.game)
    if a.cmd == "rate":
        cfg = load_config(os.path.join(a.dir, "config.json"))
        print(rate(cfg, a.dir)[0]); return 0
    cfg = load_config(a.config)
    dirpath = os.path.abspath(a.dir or os.path.join(ROOT, "Builds", "eval", "league", cfg.get("name", "league")))
    os.makedirs(dirpath, exist_ok=True)
    saved = os.path.join(dirpath, "config.json")
    if os.path.abspath(a.config) != saved:
        with open(saved, "w") as f:
            json.dump({k: v for k, v in cfg.items()}, f, indent=1)

    def stop(sig, _frame):
        raise SystemExit(128 + sig)
    for sig in (signal.SIGTERM, signal.SIGHUP):
        signal.signal(sig, stop)
    app = ensure_app(dirpath, a.app, a.build)
    try:
        code = run_games(cfg, dirpath, app, a.timeout, a.max_pressure)
    except KeyboardInterrupt:
        code = 130
    print(rate(cfg, dirpath)[0])
    print(f"league folder: {dirpath}")
    return code


if __name__ == "__main__":
    sys.exit(main())
