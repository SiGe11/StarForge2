// Read-only trace beside BayEdgeCases case 0 (an enemy Mech Bay 12 m inside team 1's base at 30 s): what team 1 builds, pegs,
// trains and loses while the bay stands, sampled every 5 s of match time, so a guild run and a legacy run can be read side by
// side (2026-12-09: under the guild the AI was wiped out; under the old rule it broke the bay). Nothing here writes to the match.
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using StarForge.Sim;
using StarForge.World;

namespace StarForge.EditorTools
{
    public static class BayCase0Trace
    {
        public static string RunGuild() => Begin(BayEdgeCases.RunInBase());
        public static string RunLegacy() => Begin(BayEdgeCases.RunInBaseLegacy());

        static string Begin(string launched)
        {
            if (launched == "not playing") return launched;
            var old = Object.FindAnyObjectByType<Case0Sampler>();
            if (old != null) Object.Destroy(old.gameObject);
            new GameObject("Case0Sampler").AddComponent<Case0Sampler>();
            return "running; call StarForge.EditorTools.BayCase0Trace.Report";
        }

        /// <summary>BayEdgeCases' own report followed by the trace, once that run is done.</summary>
        public static string Report()
        {
            var s = Object.FindAnyObjectByType<Case0Sampler>();
            if (s == null) return "no trial running";
            string bay = BayEdgeCases.Report();
            if (bay == "none") return "no trial running";
            if (!(bay.StartsWith("done") || bay.StartsWith("FAILED"))) return "running: " + (bay.Length > 60 ? bay.Substring(0, 60) : bay);
            return bay + "\n--- case 0 trace (team 1)\n" + s.Text();
        }
    }

    /// <summary>Named apart from its file (an Editor-folder script asset cannot be added as a component under its own name).</summary>
    public sealed class Case0Sampler : MonoBehaviour
    {
        readonly StringBuilder lines = new StringBuilder();
        readonly Dictionary<string, int> deaths = new Dictionary<string, int>();
        readonly List<string> events = new List<string>();
        /// <summary>Each team-1 unit's order as last seen alive (BeginDeath sets Idle before the Death event).</summary>
        readonly Dictionary<int, Order> lastOrder = new Dictionary<int, Order>();
        GameWorld world;
        Unit bay;
        Vector2 bayAt;
        float t0 = -1f, next;
        int[] heldAt;
        bool hooked;

        void Awake() => DontDestroyOnLoad(gameObject);

        void OnDestroy() { if (hooked && world != null) world.Event -= OnEvent; }

        public string Text()
        {
            if (t0 < 0f) return "the case's bay was never found (team 0's bay within 55 m of team 1's start by 45 s): no trace";
            var sb = new StringBuilder(lines.ToString());
            var keys = new List<string>(deaths.Keys); keys.Sort();
            sb.Append("deaths to +240 s (type/last live order/in gun reach): ");
            foreach (var k in keys) sb.Append($"{k} {deaths[k]}; ");
            sb.AppendLine();
            sb.Append("events: ").AppendLine(string.Join(" | ", events));
            return sb.ToString();
        }

        void Update()
        {
            var w = GameWorld.Instance;
            if (w == null || !w.running) return;
            if (t0 < 0f)
            {
                // The case's bay: team 0's, 12 m from team 1's start, raised at 30 s of the reloaded match.
                var b = w.factions[0].bay;
                if (!Unit.Live(b) || w.time > 45f || (b.pos - w.Map.StartPos(1)).magnitude > 55f) return;
                world = w; bay = b; bayAt = b.pos; t0 = w.time; next = t0;
                world.Event += OnEvent; hooked = true;
                var ai = Game.GameBootstrap.Instance != null ? Game.GameBootstrap.Instance.AI : null;
                heldAt = ai != null ? (int[])ai.Dbg.prodHeld.Clone() : null;
                lines.AppendLine($"bay at {(bay.pos - w.Map.StartPos(1)).magnitude:0} m from their start, range {bay.def.range:0} m; legacy {GameWorld.LegacyGuild}");
            }
            if (!ReferenceEquals(w, world)) return;
            foreach (var u in world.units) if (u != null && !u.dying && u.team == 1 && u.Type == UnitType.Worker) lastOrder[u.id] = u.order;
            if (world.winner >= 0 || world.time > t0 + 240f) return;
            if (world.time < next) return;
            next += 5f;
            Sample();
        }

        float Reach => bay.def.range + bay.def.radius;

        bool InGun(Vector2 p) => Unit.Live(bay) && (p - bay.pos).magnitude <= Reach;

        void Sample()
        {
            var home = world.Map.StartPos(1);
            var built = new SortedDictionary<string, int>();
            float foundryHp = -1f;
            int diggers = 0, dgHarvest = 0, dgReturn = 0, dgBuild = 0, dgMove = 0, dgIdle = 0, dgOther = 0, dgInGun = 0;
            int armyN = 0, armyInGun = 0, armyAtBay = 0; float army = 0f, nearestArmy = 1e9f;
            foreach (var u in world.units)
            {
                if (u == null || u.dying || u.team != 1) continue;
                if (u.def.building)
                {
                    string k = u.Type + (u.Complete ? "" : "(site)");
                    built.TryGetValue(k, out int c); built[k] = c + 1;
                    if (u.Type == UnitType.Foundry && u.Complete) foundryHp = Mathf.Max(foundryHp, u.hp);
                    continue;
                }
                if (u.Type == UnitType.Worker)
                {
                    diggers++;
                    if (InGun(u.pos)) dgInGun++;
                    switch (u.order)
                    {
                        case Order.Harvest: dgHarvest++; break;
                        case Order.Return: dgReturn++; break;
                        case Order.Build: dgBuild++; break;
                        case Order.Move: dgMove++; break;
                        case Order.Idle: dgIdle++; break;
                        default: dgOther++; break;
                    }
                    continue;
                }
                if (u.def.harvester || !u.def.IsArmy || u.deserted) continue;
                armyN++; army += Defs.ArmyValue(u.Type);
                if (Unit.Live(bay))
                {
                    float d = (u.pos - bay.pos).magnitude;
                    nearestArmy = Mathf.Min(nearestArmy, d);
                    if (d <= Reach) armyInGun++;
                    bool going = u.order == Order.Move || u.order == Order.AttackMove || u.order == Order.Attack;
                    if (going && (u.target == bay || (u.orderPos - bay.pos).magnitude < 8f)) armyAtBay++;
                }
            }
            int plans = 0, claimed = 0, plansInGun = 0; var planTypes = new SortedDictionary<string, int>();
            foreach (var p in world.Plans)
            {
                if (p.team != 1) continue;
                plans++;
                if (p.claimers.Count > 0) claimed++;
                if (world.GuildDanger(1, p.pos, GameWorld.PlanDangerMargin)) plansInGun++;
                planTypes.TryGetValue(p.type.ToString(), out int c); planTypes[p.type.ToString()] = c + 1;
            }
            var ai = Game.GameBootstrap.Instance != null ? Game.GameBootstrap.Instance.AI : null;
            string held = "";
            if (ai != null && heldAt != null)
            {
                var sb = new StringBuilder();
                for (int row = 0; row < 2; row++)
                    for (int k = 0; k < AI.Commander.ProdKinds; k++)
                    {
                        int i = row * AI.Commander.ProdKinds + k, d = ai.Dbg.prodHeld[i] - heldAt[i];
                        if (d > 0) sb.Append($"{(row == 0 ? "G" : "W")}:{AI.Commander.ProdNames[k]} {d}, ");
                    }
                held = sb.ToString();
                heldAt = (int[])ai.Dbg.prodHeld.Clone();
            }
            // Step 2's Garrison ring (Commander: PlaceNear(Garrison, Perception.Home, 12, 28), its own plans and men allowed for
            // under the guild): points the ground allows, and of those how many a known gun covers (+ PlanDangerMargin).
            int ringOk = 0, ringGun = 0, ringAll = 0;
            var ringHome = ai != null ? ai.Perception.Home : home;
            for (float r = 12f; r <= 28f; r += 1f)
                for (int a = 0; a < 72; a++)
                {
                    var q = ringHome + new Vector2(Mathf.Cos(a * 5f * Mathf.Deg2Rad), Mathf.Sin(a * 5f * Mathf.Deg2Rad)) * r;
                    ringAll++;
                    if (!world.CanPlace(UnitType.Garrison, q, 1, !GameWorld.LegacyGuild)) continue;
                    ringOk++;
                    if (world.GuildDanger(1, q, GameWorld.PlanDangerMargin)) ringGun++;
                }
            string Join(SortedDictionary<string, int> d) { var l = new List<string>(); foreach (var kv in d) l.Add($"{kv.Key} {kv.Value}"); return string.Join(", ", l); }
            bool seen = false;
            if (ai != null) foreach (var r in ai.Perception.Enemies) if (r.type == UnitType.MechBay && (r.pos - bayAt).magnitude < 5f) seen = true;
            lines.AppendLine($"+{world.time - t0:0}s ore {world.factions[1].ore} | built {Join(built)}; Foundry hp {foundryHp:0} | plans {(GameWorld.LegacyGuild ? "n/a" : plans.ToString())} (claimed {claimed}, in gun {plansInGun}: {Join(planTypes)}) | " +
                             $"Diggers {diggers} (harvest {dgHarvest}, return {dgReturn}, build {dgBuild}, move {dgMove}, idle {dgIdle}, other {dgOther}; in gun reach {dgInGun}) | " +
                             $"army {army:0} ({armyN}; in gun reach {armyInGun}, sent at the bay {armyAtBay}, nearest {(nearestArmy < 1e8f ? nearestArmy.ToString("0") : "-")} m) | " +
                             $"bay {(Unit.Live(bay) ? bay.hp.ToString("0") : "down")} target {(Unit.Live(bay) && bay.target != null ? bay.target.Type.ToString() : "-")} | " +
                             $"ring {ringOk}/{ringAll} placeable, {ringGun} of them under the gun | AI: bay remembered {seen}, push {(ai != null ? ai.Dbg.pushThreshold : 0f):0}, wave '{(ai != null ? ai.Dbg.wave : "?")}', step 2 per pass (raised or what held it): {held}");
        }

        // Raised inside Kill/RaisePlan with no catch: a throw here would cut the match's tick short.
        void OnEvent(GameEvent e)
        {
            try { Note(e); }
            catch (System.Exception x) { events.Add("trace error: " + x.Message); }
        }

        void Note(GameEvent e)
        {
            // The samples' window: to +240 s, or the match's end.
            if (t0 < 0f || e.team != 1 || world.winner >= 0 || world.time > t0 + 240f) return;
            string at = $"+{world.time - t0:0}s";
            if (e.kind == GameEventKind.Death && e.unit != null)
            {
                bool gun = InGun(e.unit.pos);
                string ord = lastOrder.TryGetValue(e.unit.id, out var o) ? o.ToString() : "?";
                string key = e.unit.def.building ? $"{e.type}(building)" : $"{e.type}/{ord}/{(gun ? "gun" : "out")}";
                deaths.TryGetValue(key, out int c); deaths[key] = c + 1;
                if (e.unit.def.building || e.type != UnitType.Worker) events.Add($"{at} {e.type} died{(e.unit.def.building && !e.unit.Complete ? " (site)" : "")}");
            }
            else if (e.kind == GameEventKind.StructurePlaced) events.Add($"{at} {e.type} raised {(InGun(new Vector2(e.pos.x, e.pos.z)) ? "in" : "out of")} gun reach");
            else if (e.kind == GameEventKind.StructureComplete) events.Add($"{at} {e.type} done");
            else if (e.kind == GameEventKind.UnitReady && e.unit != null && !e.unit.def.harvester) events.Add($"{at} {e.type} trained");
        }
    }
}
