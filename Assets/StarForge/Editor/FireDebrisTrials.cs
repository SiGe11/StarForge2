// FireDebrisTrials.cs — backlog 19, 20, 16 (play mode, ~75 s, spectated, opponent suspended):
//
//   call StarForge.EditorTools.FireDebrisTrials.Run, then wait ...FireDebrisTrials.Report
//
// 1. Fire: a Garrison and a Bunkhouse set alight in the open; Temp/firedebris_{runTag}_fire_<t>.png at 2-14 s
//    (close) and one wide; per shot the particle counts and the warm share of the picture; the smoke
//    system's peak and its share per burning building (budget: 900 shared).
// 2. Misses: three Troopers and a Gunner firing at two held-alive Troopers 36 m off; Impact events by
//    gun and how many came down in the ground; ground marks laid (FXDirector.PocksLaid if it exists);
//    Temp/firedebris_{runTag}_miss_<n>.png (a burst of six, then one 2 s after the guns stop).
// 3. Debris: a Bunkhouse destroyed, slowed to 0.4: each chunk's peak, bounces, time to rest and
//    landing speed; then a shell's burst with the debris particles tracked (time to first touch,
//    bounces, still turning while lying). Temp/firedebris_{runTag}_debris_<t>.png.
// 4. Rubble (backlog 50, new look only): Troopers of its own side (nobody shoots) in rings round a Bunkhouse and a Garrison
//    beside it; the Bunkhouse destroyed under LegacyRubble (control), then a second under the rule: hp lost
//    per ring, deaths, dives, the Garrison's hp, and how near the drawn chunks land to the world's points; then
//    each man hurt: where he was placed, stood at the blast and was hit, and the chunk that reached him.
//    Alone, twelve houses on ground CanPlace allows, the levellest and the roughest in pairs, every second one
//    with the men's cover rule off (Unit.LegacyBrace): FireDebrisTrials.Rubble (~90 s).
// 5. Stress: twelve structures alight, each particle system's peak against its cap.
// RunLegacy does the same under FXDirector.LegacyFireDebris (the old look). Raises effects or kills only
// what it spawned. Never restarts a running match.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using StarForge.Game;
using StarForge.Sim;
using StarForge.View;
using StarForge.World;

namespace StarForge.EditorTools
{
    public static class FireDebrisTrials
    {
        /// <summary>The new look (backlog 19/20/16).</summary>
        public static string Run() => Start(false);
        /// <summary>The same run under FXDirector.LegacyFireDebris (the old look), for the A/B.</summary>
        public static string RunLegacy() => Start(true);

        /// <summary>The rubble part alone, twelve houses: who is hurt, by which chunk, and where he stood; every
        /// second one with the men's cover rule off (on Hold they walk up to 4 m to cover before the blast).</summary>
        public static string Rubble() => Start(false, true);

        static string Start(bool legacy, bool rubbleOnly = false)
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<FireDebrisLooker>();
            if (old != null) Object.Destroy(old.gameObject);
            var l = new GameObject("FireDebrisTrials").AddComponent<FireDebrisLooker>();
            l.legacy = legacy;
            l.rubbleOnly = rubbleOnly;
            return "running; call StarForge.EditorTools.FireDebrisTrials.Report in about 2 minutes";
        }

        /// <summary>A Quick evaluation with falling chunks hurting no one (LegacyRubble), for backlog 50's A/B.</summary>
        public static string EvalOldRubble()
        {
            AIEvalRunner.HoldRubbleLegacy = true;
            string refused = AIEvalMenu.Run(1, 720f);
            if (refused != null) AIEvalRunner.HoldRubbleLegacy = false;
            return refused ?? "started: Quick with falling chunks harmless (LegacyRubble)";
        }

        public static string Report()
        {
            var l = Object.FindAnyObjectByType<FireDebrisLooker>();
            return l == null ? "no trial running" : l.report;
        }
    }

    public sealed class FireDebrisLooker : MonoBehaviour
    {
        public string report = "running";
        public bool legacy, rubbleOnly;
        string runTag => legacy ? "old" : "new";
        bool wasSpectate, wasMemory, wasFixed, wasLegacy, wasSuspended, wasBrace, restored = true;
        float wasScale = 1f;
        RTSCamera rig;
        GameWorld world;
        readonly List<Unit> spawned = new List<Unit>();

        void Restore()
        {
            if (restored) return;
            restored = true;
            StarForge.AI.Commander.Suspended = wasSuspended;
            StarForge.Game.MatchSettings.spectate = wasSpectate;
            StarForge.Game.MatchSettings.aiMemory = wasMemory;
            StarForge.Game.MatchSettings.fixedSeed = wasFixed;
            FXDirector.LegacyFireDebris = wasLegacy;
            GameWorld.LegacyRubble = false;
            Unit.LegacyBrace = wasBrace;
            Time.timeScale = wasScale;
            if (rig != null) rig.scripted = false;
        }

        /// <summary>The flattest dry ground near the base (12 m across), clear of what stands there and of
        /// <paramref name="avoid"/>: the first version's debris spot was a cliff edge over the lake.</summary>
        Vector2 FlatSpot(MapInfo map, Vector2 basePos, List<Vector2> avoid)
        {
            Vector2 best = basePos;
            float bestScore = 1e9f;
            for (int ring = 0; ring < 5; ring++)
                for (int k = 0; k < 24; k++)
                {
                    float a = k / 24f * Mathf.PI * 2f, r = 28f + ring * 9f;
                    var c = basePos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (c.x < 20f || c.y < 20f || c.x > world.MapSize - 20f || c.y > world.MapSize - 20f) continue;
                    bool near = false;
                    foreach (var v in avoid) if ((v - c).sqrMagnitude < 26f * 26f) { near = true; break; }
                    foreach (var u in world.units) if (u != null && !u.dying && (u.pos - c).sqrMagnitude < 14f * 14f) { near = true; break; }
                    if (near) continue;
                    float lo = 1e9f, hi = -1e9f;
                    bool wet = false;
                    for (int i = -2; i <= 2; i++)
                        for (int j = -2; j <= 2; j++)
                        {
                            var q = c + new Vector2(i, j) * 4f;
                            float h = map.HeightAt(q);
                            lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h);
                            if (map.WaterDepth(q) > -1f) wet = true;
                        }
                    if (wet) continue;
                    float score = hi - lo + ring * 0.15f;
                    if (score < bestScore) { bestScore = score; best = c; }
                }
            avoid.Add(best);
            return world.NearestWalkable(best, 6f);
        }

        /// <summary>Ground the game would let a Bunkhouse stand on, off <paramref name="used"/>: the levellest, or the
        /// roughest it allows (its limit is 1.3 m under the footprint).</summary>
        Vector2 LegalSpot(MapInfo map, Vector2 basePos, List<Vector2> used, bool rough)
        {
            float r = Defs.Get(UnitType.Bunkhouse).radius, bestScore = 1e9f;
            Vector2 best = basePos;
            for (int ring = 0; ring < 9; ring++)
                for (int k = 0; k < 30; k++)
                {
                    float a = (k + 0.5f * (ring % 2)) / 30f * Mathf.PI * 2f;
                    var c = basePos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (26f + ring * 8f);
                    bool near = false;
                    foreach (var v in used) if ((v - c).sqrMagnitude < 24f * 24f) { near = true; break; }
                    if (near || !world.CanPlace(UnitType.Bunkhouse, c)) continue;
                    float score = Rise(map, c, r) * (rough ? -1f : 1f);
                    if (score < bestScore) { bestScore = score; best = c; }
                }
            used.Add(best);
            return best;
        }

        static float Rise(MapInfo map, Vector2 c, float r)
        {
            float lo = 1e9f, hi = -1e9f;
            for (int i = 0; i < 17; i++)
            {
                float a = i / 8f * Mathf.PI * 2f, d = i == 16 ? 0f : i < 8 ? r : r * 0.5f;
                float h = map.HeightAt(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d);
                lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h);
            }
            return hi - lo;
        }

        void OnDestroy() => Restore();

        Dictionary<string, ParticleSystem> Systems()
        {
            var d = new Dictionary<string, ParticleSystem>();
            var fx = FXDirector.Current;
            if (fx == null) return d;
            foreach (Transform t in fx.transform)
            {
                var ps = t.GetComponent<ParticleSystem>();
                if (ps != null) d[t.name] = ps;
            }
            return d;
        }

        static string Counts(Dictionary<string, ParticleSystem> s, params string[] names)
        {
            var sb = new StringBuilder();
            foreach (var n in names) if (s.TryGetValue(n, out var ps)) sb.Append($"{n} {ps.particleCount} ");
            return sb.ToString();
        }

        /// <summary>Warm (fire) and bright-warm shares of a capture, read back from disk.</summary>
        static string Warm(string path)
        {
            if (!File.Exists(path)) return "no file";
            var tex = new Texture2D(2, 2);
            tex.LoadImage(File.ReadAllBytes(path));
            var px = tex.GetPixels32();
            int warm = 0, hot = 0, grey = 0;
            foreach (var c in px)
            {
                if (c.r > 140 && c.r > c.g * 1.25f && c.g > c.b) { warm++; if (c.r > 220 && c.g > 120) hot++; }
                int mx = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), mn = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                if (mx - mn < 14 && mx > 40 && mx < 150) grey++;
            }
            Object.Destroy(tex);
            float n = Mathf.Max(1, px.Length);
            return $"warm {100f * warm / n:0.00}% hot {100f * hot / n:0.000}% grey {100f * grey / n:0.0}%";
        }

        IEnumerator Shot(string name, StringBuilder sb, Dictionary<string, ParticleSystem> sys, int superSize = 1)
        {
            string path = $"Temp/firedebris_{runTag}_{name}.png";
            ScreenCapture.CaptureScreenshot(path, superSize);
            string counts = Counts(sys, "Flames", "Fire", "Smoke", "Glow", "Embers", "Sparks", "Trail", "Debris");
            yield return null;
            yield return null;
            yield return new WaitForSecondsRealtime(0.1f);
            sb.Append($"\n  {name}: {counts}| {Warm(path)}");
        }

        int rubbleSeen, rubbleOdd, houses;
        float outerCover, outerStill;

        /// <summary>One Bunkhouse brought down among its own side's men on Hold, in rings from its edge.</summary>
        IEnumerator RubblePass(bool rule, MapInfo map, Vector2 basePos, Vector2 toward, List<Vector2> used, StringBuilder sb)
        {
            GameWorld.LegacyRubble = !rule;
            Vector2 rat = rubbleOnly ? LegalSpot(map, basePos, used, houses++ / 2 % 2 == 1) : FlatSpot(map, basePos, used);
            var house = world.Spawn(UnitType.Bunkhouse, 0, rat, true, 0f);
            spawned.Add(house);
            float rr = house.def.radius;
            var gnext = world.Spawn(UnitType.Garrison, 0, world.NearestWalkable(rat - toward * (rr + 6.5f), 3f), true, 0f);
            spawned.Add(gnext);
            float[] rings = { 0.8f, 2f, 3.5f, 5f, 7f };
            var men = new List<(Unit u, int ring)>();
            var placed = new List<Vector2>();
            for (int k = 0; k < rings.Length; k++)
                for (int j = 0; j < 6; j++)
                {
                    float a = (j + 0.5f * (k % 2)) / 6f * Mathf.PI * 2f;
                    var spot = rat + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (rr + rings[k]);
                    var m = world.Spawn(UnitType.Trooper, 0, world.NearestWalkable(spot, 1.5f), true);
                    m.order = Order.Hold;
                    men.Add((m, k)); spawned.Add(m); placed.Add(m.pos);
                }
            rig.JumpTo(rat);
            rig.ZoomTo(34f);
            yield return new WaitForSecondsRealtime(2.5f);
            foreach (var (m, _) in men) if (Unit.Live(m)) m.hp = m.MaxHp;
            float gHp = gnext.hp;
            // Where each man stands at the blast: on Hold he may have walked to cover since he was placed.
            var stood = new Vector2[men.Count]; var hpWas = new float[men.Count]; var how = new string[men.Count];
            int walked = 0, nearer = 0;
            for (int i = 0; i < men.Count; i++)
            {
                var m = men[i].u;
                stood[i] = m.pos; hpWas[i] = m.hp; how[i] = m.mode + (m.Braced ? " braced" : "");
                if ((m.pos - placed[i]).magnitude > 0.5f) walked++;
                if ((placed[i] - rat).magnitude - (m.pos - rat).magnitude > 0.5f) nearer++;
            }
            var hurt = new StringBuilder();
            var chunks = new List<ChunkLog>();
            int hits0 = world.RubbleHits, kills0 = world.RubbleKills, dives0 = world.RubbleDives, sHit0 = world.RubbleStructureHits;
            int beforeB = DebrisBurst.Active.Count;
            world.Damage(house, 1e6f, rat + toward * 3f, null, true);
            var plan = new List<GameWorld.RubbleFall>();
            foreach (var f in world.Rubble) if (f.unitId == house.id) plan.Add(f);
            float k0 = world.time;
            DebrisBurst rb0 = null;
            while (world.time - k0 < 3f)
            {
                if (rb0 == null && DebrisBurst.Active.Count > beforeB) rb0 = DebrisBurst.Active[DebrisBurst.Active.Count - 1];
                if (rb0 != null && chunks.Count == 0 && rb0.Bodies != null)
                {
                    var heavy = new List<Rigidbody>(rb0.Bodies);
                    heavy.Sort((x, y) => y.mass.CompareTo(x.mass));
                    for (int i = 0; i < Mathf.Min(rb0.Aimed, heavy.Count); i++)
                    {
                        var h = heavy[i].gameObject.AddComponent<ChunkLog>();
                        h.world = world; h.t0 = k0; h.rat = rat; h.at = plan[i].at;
                        chunks.Add(h);
                    }
                }
                for (int i = 0; i < men.Count; i++)
                {
                    var (m, k) = men[i];
                    if (m == null || m.hp >= hpWas[i] - 0.01f) continue;
                    // The chunk down whose reach he is deepest in.
                    GameWorld.RubbleFall by = null; float gap = 1e9f;
                    foreach (var f in plan)
                    {
                        float g = (m.pos - new Vector2(f.at.x, f.at.z)).magnitude - m.BodyRadius;
                        if (f.landed && world.time - f.due < 0.2f && g - f.reach < gap - (by != null ? by.reach : 0f)) { by = f; gap = g; }
                    }
                    bool explained = by != null && gap <= by.reach + 0.3f;   // he is shoved off as it lands
                    if (explained) rubbleSeen++; else rubbleOdd++;
                    if (k >= 2) { if (Unit.LegacyBrace) outerStill += hpWas[i] - m.hp; else outerCover += hpWas[i] - m.hp; }
                    hurt.Append($"\n    ring +{rings[k]:0.0}: placed {(placed[i] - rat).magnitude:0.0} m from the middle, at the blast {(stood[i] - rat).magnitude:0.0} ({how[i]}), hit at {(m.pos - rat).magnitude:0.0} after {world.time - k0:0.00} s: -{hpWas[i] - m.hp:0} hp, "
                        + (by == null ? "NO CHUNK just down" : $"{Mathf.Max(0f, gap):0.0} m from the {by.damage:0} hp chunk (reach {by.reach:0.0}){(explained ? "" : " OUT OF REACH")}"));
                    hpWas[i] = m.hp;
                }
                yield return null;
            }
            var lost = new float[rings.Length]; var dead = new int[rings.Length]; var downed = new int[rings.Length];
            foreach (var (m, k) in men)
            {
                if (!Unit.Live(m)) { lost[k] += m.MaxHp; dead[k]++; continue; }
                if (m.wounded) { downed[k]++; lost[k] += m.MaxHp; continue; }
                lost[k] += m.MaxHp - m.hp;
            }
            sb.Append($"\n  {(rule ? "rule" : "control (LegacyRubble)")}: {plan.Count} chunks planned (house radius {rr:0.0}); ");
            for (int k = 0; k < rings.Length; k++) sb.Append($"edge+{rings[k]:0.0} m: hp {lost[k]:0} of {6 * 55} ({dead[k]} dead, {downed[k]} down); ");
            sb.Append($"hits {world.RubbleHits - hits0}, kills {world.RubbleKills - kills0}, dives {world.RubbleDives - dives0}; Garrison hp {gHp:0} -> {gnext.hp:0} (chunks on it {world.RubbleStructureHits - sHit0})");
            if (rule && plan.Count > 0)
            {
                string pts = "";
                foreach (var f in plan) pts += $"{(new Vector2(f.at.x, f.at.z) - rat).magnitude:0.0}m/{f.damage:0}/{f.due - k0:0.00}s ";
                sb.Append($"\n  plan (distance, damage, due after the kill): {pts}");
            }
            if (rule) sb.Append($"\n  before the blast {walked} of {men.Count} men had walked, {nearer} of them nearer the house{(Unit.LegacyBrace ? " (cover rule off)" : "")}; hurt:{(hurt.Length > 0 ? hurt.ToString() : " none")}");
            if (rule && rb0 != null && rb0.Bodies != null) sb.Append($"\n  drawn chunks aimed {rb0.Aimed}, landed by the plan: {rb0.AimReport()}");
            foreach (var h in chunks) if (h != null) sb.Append($"\n    chunk {h.log}");
            sb.Append($"\n  ground under it rises {Rise(map, rat, rr):0.0} m");
            foreach (var (m, _) in men) if (Unit.Live(m)) world.Damage(m, 1e6f, m.pos, null, false);
            if (Unit.Live(gnext)) world.Damage(gnext, 1e6f, gnext.pos, null, false);
            yield return new WaitForSecondsRealtime(1f);
        }

        IEnumerator Start()
        {
            var boot = StarForge.Game.GameBootstrap.Instance;
            world = GameWorld.Instance;
            if (boot == null || world == null) { report = "no world"; yield break; }
            wasSpectate = StarForge.Game.MatchSettings.spectate;
            wasMemory = StarForge.Game.MatchSettings.aiMemory;
            wasFixed = StarForge.Game.MatchSettings.fixedSeed;
            wasLegacy = FXDirector.LegacyFireDebris;
            wasSuspended = StarForge.AI.Commander.Suspended;
            wasScale = Time.timeScale;
            wasBrace = Unit.LegacyBrace;
            restored = false;
            FXDirector.LegacyFireDebris = legacy;
            if (!world.running)
            {
                StarForge.Game.MatchSettings.spectate = true;
                StarForge.Game.MatchSettings.aiMemory = false;
                StarForge.Game.MatchSettings.fixedSeed = true;
                boot.StartMatch();
                yield return new WaitForSecondsRealtime(1.5f);
            }
            StarForge.AI.Commander.Suspended = true;
            rig = Object.FindAnyObjectByType<RTSCamera>();
            var map = MapInfo.Instance;
            if (rig == null || map == null || FXDirector.Current == null) { report = "no camera/map/fx"; Restore(); yield break; }
            var sys = Systems();
            var sb = new StringBuilder();
            var basePos = map.StartPos(0);
            var toward = (map.StartPos(1) - basePos).normalized;
            var across = new Vector2(toward.y, -toward.x);
            rig.scripted = true;
            Time.timeScale = 1f;

            var used = new List<Vector2>();
            if (rubbleOnly)
            {
                for (int i = 0; i < 12; i++)
                {
                    Unit.LegacyBrace = i % 2 == 1;
                    yield return RubblePass(true, map, basePos, toward, used, sb);
                    report = $"running: house {i + 1} of 12";
                }
                GameWorld.LegacyRubble = true;
                foreach (var u in spawned) if (Unit.Live(u)) world.Damage(u, 1e6f, u.pos, null, false);
                Restore();
                report = $"done (rubble alone, map seed {StarForge.World.MapRuntime.LastSeed}): {rubbleSeen} hits by a chunk in reach, {rubbleOdd} unexplained; hp lost by the men placed 3.5 m out and more: {outerCover:0} with the cover rule, {outerStill:0} without (six houses each)" + sb;
                yield break;
            }

            // ---------------------------------------------------------------- 1. fire
            Vector2 fat = FlatSpot(map, basePos, used);
            var gar = world.Spawn(UnitType.Garrison, 0, fat, true, 0f);
            var hut = world.Spawn(UnitType.Bunkhouse, 0, world.NearestWalkable(fat + across * 12f, 6f), true, 0f);
            spawned.Add(gar); spawned.Add(hut);
            rig.JumpTo(fat + across * 6f);
            rig.ZoomTo(36f);
            yield return new WaitForSecondsRealtime(3f);
            int smoke0 = sys.TryGetValue("Smoke", out var smk) ? smk.particleCount : 0;
            world.Ignite(gar);
            world.Ignite(hut);
            float t0 = Time.time;
            int smokePeak = 0;
            sb.Append($"FIRE (Garrison + Bunkhouse alight, smoke before {smoke0}):");
            foreach (var (t, name, wide) in new[] { (2f, "fire_02", false), (6f, "fire_06", false), (9f, "fire_09_wide", true), (11f, "fire_11", false), (14f, "fire_14", false) })
            {
                while (Time.time - t0 < t)
                {
                    if (smk != null) smokePeak = Mathf.Max(smokePeak, smk.particleCount);
                    yield return null;
                }
                if (wide) rig.ZoomTo(70f);
                if (wide) yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot(name, sb, sys, 2);
                if (wide) { rig.ZoomTo(36f); yield return new WaitForSecondsRealtime(0.6f); }
            }
            while (Time.time - t0 < 16f) { if (smk != null) smokePeak = Mathf.Max(smokePeak, smk.particleCount); yield return null; }
            sb.Append($"\n  smoke peak {smokePeak} of 900 ({(smokePeak - smoke0) / 2f:0} a building); heat now G {gar.FireHeat:0.00} B {hut.FireHeat:0.00}");

            // ---------------------------------------------------------------- 2. misses
            Vector2 mat = FlatSpot(map, basePos, used);
            var shooters = new List<Unit>();
            var targets = new List<Unit>();
            for (int i = 0; i < 4; i++)
            {
                var u = world.Spawn(i < 3 ? UnitType.Trooper : UnitType.Gunner, 0, world.NearestWalkable(mat - toward * 6f + across * ((i - 1.5f) * 2.5f), 4f), true);
                shooters.Add(u); spawned.Add(u);
            }
            for (int i = 0; i < 2; i++)
            {
                var u = world.Spawn(UnitType.Trooper, 1, world.NearestWalkable(mat + toward * 6f + across * ((i - 0.5f) * 3f), 4f), true);
                u.order = Order.Hold;
                targets.Add(u); spawned.Add(u);
            }
            int fires = 0, firesRifle = 0, impRifle = 0, impMG = 0, groundRifle = 0, groundMG = 0;
            System.Action<GameEvent> onEvent = e =>
            {
                if (e.kind == GameEventKind.Fire && e.unit != null && shooters.Contains(e.unit)) { fires++; if (e.unit.Type == UnitType.Trooper) firesRifle++; }
                if (e.kind != GameEventKind.Impact || e.team != 0) return;
                bool ground = e.pos.y - map.HeightAt(new Vector2(e.pos.x, e.pos.z)) < 0.45f;
                if (e.projectileKind == 0) { impRifle++; if (ground) groundRifle++; }
                else if (e.projectileKind == GameWorld.ProjMG) { impMG++; if (ground) groundMG++; }
            };
            int pocks0 = FXDirector.PocksLaid, carried0 = FXDirector.MissesCarried;
            world.Event += onEvent;
            rig.JumpTo(mat + toward * 7f);
            rig.ZoomTo(22f);
            float m0 = Time.time;
            int burst = 0;
            sb.Append("\nMISSES:");
            while (Time.time - m0 < 9f)
            {
                foreach (var u in targets) if (Unit.Live(u)) u.hp = u.MaxHp;
                if (Time.time - m0 > 4f && burst < 6)
                {
                    ScreenCapture.CaptureScreenshot($"Temp/firedebris_{runTag}_miss_{burst}.png");
                    burst++;
                    yield return new WaitForSecondsRealtime(0.12f);
                    continue;
                }
                yield return null;
            }
            world.Event -= onEvent;
            foreach (var u in shooters) if (Unit.Live(u)) { u.order = Order.Hold; world.Damage(u, 1e6f, u.pos - toward, null, false); }
            foreach (var u in targets) if (Unit.Live(u)) u.hp = u.MaxHp;
            yield return new WaitForSecondsRealtime(2f);
            yield return Shot("miss_after", sb, sys);
            sb.Append($"\n  {fires} shots fired ({firesRifle} by rifles{(firesRifle == 0 ? ": RIFLE MISSES UNMEASURED" : "")}); rifle impacts {impRifle} ({groundRifle} in the ground), MG impacts {impMG} ({groundMG} in the ground); " +
                      $"misses carried on to the ground {FXDirector.MissesCarried - carried0}; marks laid {FXDirector.PocksLaid - pocks0}; targets alive {targets.FindAll(Unit.Live).Count}/2");
            // The control: one rifle round and one machine-gun round raised straight into open ground in view.
            {
                var g = map.Ground(mat + toward * 8f + across * 3f);
                int c0 = FXDirector.PocksLaid;
                int trail0 = sys.TryGetValue("Trail", out var trl) ? trl.particleCount : 0;
                world.Raise(new GameEvent { kind = GameEventKind.Impact, team = 0, pos = g + Vector3.up * 0.1f, dir = new Vector3(toward.x, -0.1f, toward.y).normalized, scale = 0.4f, projectileKind = 0 });
                world.Raise(new GameEvent { kind = GameEventKind.Impact, team = 0, pos = g + new Vector3(across.x * 2f, 0.1f, across.y * 2f), dir = new Vector3(toward.x, -0.1f, toward.y).normalized, scale = 0.25f, projectileKind = GameWorld.ProjMG });
                yield return null;
                int trail1 = trl != null ? trl.particleCount : 0;
                yield return new WaitForSecondsRealtime(0.15f);
                yield return Shot("miss_control", sb, sys);
                sb.Append($"\n  control (a rifle and an MG round into open ground): marks {FXDirector.PocksLaid - c0}, dust particles {trail1 - trail0}");
            }

            // ---------------------------------------------------------------- 3. debris
            int landings0 = FXDirector.landings, dents0 = FXDirector.DentsLaid;
            Vector2 dat = FlatSpot(map, basePos, used);
            var bunk = world.Spawn(UnitType.Bunkhouse, 0, dat, true, 0f);
            spawned.Add(bunk);
            rig.JumpTo(dat);
            rig.ZoomTo(30f);
            yield return new WaitForSecondsRealtime(1.5f);
            int before = DebrisBurst.Active.Count;
            Time.timeScale = 0.4f;
            world.Damage(bunk, 1e6f, dat + toward * 3f, null, true);
            DebrisBurst db = null;
            float d0 = Time.time;
            while (db == null && Time.time - d0 < 2f)
            {
                if (DebrisBurst.Active.Count > before) db = DebrisBurst.Active[DebrisBurst.Active.Count - 1];
                yield return null;
            }
            sb.Append("\nDEBRIS (Bunkhouse chunks):");
            var shotsAt = new[] { 0.3f, 0.7f, 1.2f, 2.0f, 3.2f };
            int si = 0;
            if (db != null && db.Bodies != null)
            {
                var bodies = db.Bodies;
                int n = bodies.Length;
                var startY = new float[n]; var peak = new float[n]; var restAt = new float[n]; var bounces = new int[n];
                var prevVy = new float[n]; var firstLand = new float[n]; var landV = new float[n];
                for (int i = 0; i < n; i++) { startY[i] = bodies[i].worldCenterOfMass.y; peak[i] = startY[i]; restAt[i] = -1f; firstLand[i] = -1f; }
                float b0 = Time.time;
                while (Time.time - b0 < 6f && !db.Frozen)
                {
                    float tt = Time.time - b0;
                    for (int i = 0; i < n; i++)
                    {
                        var rb = bodies[i];
                        if (rb == null || rb.isKinematic) continue;
                        var v = rb.linearVelocity;
                        peak[i] = Mathf.Max(peak[i], rb.worldCenterOfMass.y);
                        if (prevVy[i] < -1f && v.y > -0.2f)
                        {
                            if (firstLand[i] < 0f) { firstLand[i] = tt; landV[i] = -prevVy[i]; }
                            else if (v.y > 0.5f) bounces[i]++;
                        }
                        if (restAt[i] < 0f && tt > 0.4f && v.magnitude < 0.3f) restAt[i] = tt;
                        else if (restAt[i] >= 0f && v.magnitude > 0.8f) restAt[i] = -1f;
                        prevVy[i] = v.y;
                    }
                    if (si < shotsAt.Length && tt >= shotsAt[si])
                    {
                        ScreenCapture.CaptureScreenshot($"Temp/firedebris_{runTag}_debris_{shotsAt[si]:0.0}.png");
                        si++;
                    }
                    yield return new WaitForFixedUpdate();
                }
                float sPeak = 0f, sRest = 0f, sLand = 0f, sLandV = 0f; int nRest = 0, nLand = 0, nB = 0, maxB = 0;
                float massMin = 1e9f, massMax = 0f;
                for (int i = 0; i < n; i++)
                {
                    sPeak += peak[i] - startY[i];
                    if (restAt[i] >= 0f) { sRest += restAt[i]; nRest++; }
                    if (firstLand[i] >= 0f) { sLand += firstLand[i]; sLandV += landV[i]; nLand++; }
                    nB += bounces[i]; maxB = Mathf.Max(maxB, bounces[i]);
                    if (bodies[i] != null) { massMin = Mathf.Min(massMin, bodies[i].mass); massMax = Mathf.Max(massMax, bodies[i].mass); }
                }
                sb.Append($"\n  {n} chunks, mass {massMin:0}-{massMax:0} kg; mean peak {sPeak / Mathf.Max(1, n):0.00} m; first landing {sLand / Mathf.Max(1, nLand):0.00} s (game) at {sLandV / Mathf.Max(1, nLand):0.0} m/s ({nLand} landed); " +
                          $"bounces {nB} (most {maxB} on one); at rest {nRest}/{n} after {sRest / Mathf.Max(1, nRest):0.00} s; hard landings reported {FXDirector.landings - landings0}, dents {FXDirector.DentsLaid - dents0}");
            }
            else sb.Append(" no burst found");
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(2.5f);

            // Debris particles: a shell's burst on open ground, slowed to 0.4, particles tracked.
            if (sys.TryGetValue(legacy ? "Debris" : "HeavyDebris", out var deb))
            {
                Vector2 pat = FlatSpot(map, basePos, used);
                rig.JumpTo(pat);
                yield return new WaitForSecondsRealtime(1f);
                var ground = map.Ground(pat);
                Time.timeScale = 0.4f;
                world.Raise(new GameEvent { kind = GameEventKind.Impact, team = 0, pos = ground + Vector3.up * 0.4f, dir = Vector3.forward, scale = 1.35f, projectileKind = 1 });
                yield return null;
                var parts = new ParticleSystem.Particle[deb.main.maxParticles];
                var track = new Dictionary<uint, (Vector3 pos, Vector3 rot, float born, float touch, int bounces, float vyPrev, int restFrames, int turnFrames)>();
                float p0 = Time.time;
                int pshot = 0;
                while (Time.time - p0 < 3.2f)
                {
                    int cnt = deb.GetParticles(parts);
                    float tt = Time.time - p0;
                    for (int i = 0; i < cnt; i++)
                    {
                        var p = parts[i];
                        if (!track.TryGetValue(p.randomSeed, out var s))
                        {
                            if (tt > 0.3f) continue;   // only this burst's
                            s = (p.position, p.rotation3D, tt, -1f, 0, p.velocity.y, 0, 0);
                        }
                        else
                        {
                            var v = p.velocity;
                            if (s.vyPrev < -1f && v.y > -0.2f) { if (s.touch < 0f) s.touch = tt; else if (v.y > 0.3f) s.bounces++; }
                            float speed = (p.position - s.pos).magnitude / Mathf.Max(1e-4f, Time.deltaTime);
                            if (speed < 0.15f)
                            {
                                s.restFrames++;
                                if (Quaternion.Angle(Quaternion.Euler(p.rotation3D), Quaternion.Euler(s.rot)) > 1.5f) s.turnFrames++;
                            }
                            s.pos = p.position; s.rot = p.rotation3D; s.vyPrev = v.y;
                        }
                        track[p.randomSeed] = s;
                    }
                    if (pshot < 4 && tt >= new[] { 0.25f, 0.8f, 1.6f, 2.8f }[pshot])
                    {
                        ScreenCapture.CaptureScreenshot($"Temp/firedebris_{runTag}_shell_{pshot}.png");
                        pshot++;
                    }
                    yield return null;
                }
                int nt = 0, nTouch = 0, nb = 0, rest = 0, turn = 0; float sTouch = 0f;
                foreach (var kv in track)
                {
                    nt++;
                    if (kv.Value.touch >= 0f) { nTouch++; sTouch += kv.Value.touch - kv.Value.born; }
                    nb += kv.Value.bounces; rest += kv.Value.restFrames; turn += kv.Value.turnFrames;
                }
                sb.Append($"\nDEBRIS PARTICLES (shell 1.35): {nt} tracked; first touch {sTouch / Mathf.Max(1, nTouch):0.00} s after birth ({nTouch} touched); " +
                          $"bounces {nb} ({(float)nb / Mathf.Max(1, nt):0.00} each); lying frames {rest}, of them still turning {turn} ({100f * turn / Mathf.Max(1, rest):0}%); " +
                          $"gravity x{deb.main.gravityModifier.constant:0.0}, bounce {deb.collision.bounce.constant:0.00}, dampen {deb.collision.dampen.constant:0.00}");
                Time.timeScale = 1f;
            }

            // ---------------------------------------------------------------- 4. rubble (backlog 50)
            if (!legacy)
            {
                sb.Append("\nRUBBLE (Bunkhouse destroyed, its own side's Troopers on Hold in rings from its edge: nobody shoots):");
                foreach (bool rule in new[] { false, true }) yield return RubblePass(rule, map, basePos, toward, used, sb);
                GameWorld.LegacyRubble = false;
            }

            // Stress: twelve structures alight at once round one spot, each system's peak against its cap.
            {
                Vector2 sat = FlatSpot(map, basePos, used);
                var burning = new List<Unit>();
                var types = new[] { UnitType.Bunkhouse, UnitType.Garrison, UnitType.Sentinel, UnitType.Workshop };
                for (int i = 0; i < 12; i++)
                {
                    float a = i / 12f * Mathf.PI * 2f;
                    var u = world.Spawn(types[i % 4], 0, world.NearestWalkable(sat + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (10f + 9f * (i % 2)), 5f), true, 0f);
                    burning.Add(u); spawned.Add(u);
                }
                rig.JumpTo(sat);
                rig.ZoomTo(60f);
                yield return new WaitForSecondsRealtime(1f);
                foreach (var u in burning) world.Ignite(u);
                var peak = new Dictionary<string, int>();
                float s0 = Time.time;
                while (Time.time - s0 < 12f)
                {
                    foreach (var kv in sys) peak[kv.Key] = Mathf.Max(peak.TryGetValue(kv.Key, out var v) ? v : 0, kv.Value.particleCount);
                    yield return null;
                }
                yield return Shot("stress12", sb, sys);
                sb.Append("\nSTRESS (12 alight): peaks");
                foreach (var n in new[] { "Flames", "Fire", "Smoke", "Glow", "Embers", "Sparks", "Trail" })
                    if (peak.TryGetValue(n, out var v) && sys.TryGetValue(n, out var ps)) sb.Append($" {n} {v}/{ps.main.maxParticles}");
            }

            // Its own structures go without rubble: their chunks would reach units it did not spawn.
            GameWorld.LegacyRubble = true;
            foreach (var u in spawned) if (Unit.Live(u)) world.Damage(u, 1e6f, u.pos, null, false);
            GameWorld.LegacyRubble = false;
            Restore();
            report = $"done ({(legacy ? "LEGACY look" : "new look")}, map seed {StarForge.World.MapRuntime.LastSeed})\n" + sb;
        }
    }

    /// <summary>What an aimed chunk meets on its way, and where (the rubble trial).</summary>
    public sealed class ChunkLog : MonoBehaviour
    {
        public GameWorld world;
        public float t0;
        public Vector2 rat;
        public Vector3 at;
        int hits;
        readonly StringBuilder sb = new StringBuilder();
        public string log => sb.Length > 0 ? sb.ToString() : $"{name}: met nothing";

        void Start()
        {
            var rb = GetComponent<Rigidbody>();
            var c = GetComponent<Collider>();
            var b = c != null ? c.bounds : new Bounds(transform.position, Vector3.zero);
            float g = MapInfo.Instance.HeightAt(new Vector2(b.center.x, b.center.z));
            sb.Append($"{name} {rb.mass:0} kg, box {b.size.x:0.0}x{b.size.y:0.0}x{b.size.z:0.0}, bottom {b.min.y - g:0.0} m over the ground, v {rb.linearVelocity.x:0},{rb.linearVelocity.y:0},{rb.linearVelocity.z:0}:");
        }

        void OnCollisionEnter(Collision c)
        {
            if (hits++ >= 4) return;
            var p = GetComponent<Rigidbody>().worldCenterOfMass;
            sb.Append($" [{world.time - t0:0.00}s {c.collider.name} {(c.transform.root != c.transform ? "of " + c.transform.root.name : "")} at {c.relativeVelocity.magnitude:0} m/s, {new Vector2(p.x - at.x, p.z - at.z).magnitude:0.0} m off its point]");
        }
    }
}
