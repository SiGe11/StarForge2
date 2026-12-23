// SayWhyTrials.cs -- "say why" (GameWorld.SayWhy), staged in play, Commanders held:
//   an attack ordered on a man struck down and on a field hospital (each twice), a plan pegged under a seen enemy
//   Sentinel (held for several claim passes), a rifleman sent after a wall with a friend in his lane (held 8 s).
//   Target: each cause told exactly once, 0 exceptions. Then: wait StarForge.EditorTools.SayWhyTrials.Report "done|failed".
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using StarForge.AI;
using StarForge.Game;
using StarForge.Sim;
using StarForge.World;

namespace StarForge.EditorTools
{
    public static class SayWhyTrials
    {
        public static string Run()
        {
            if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
            foreach (var old in Object.FindObjectsByType<SayWhyStage>()) Object.Destroy(old.gameObject);
            new GameObject("SayWhyStage").AddComponent<SayWhyStage>();
            return "staging; wait StarForge.EditorTools.SayWhyTrials.Report \"done|failed\"";
        }

        public static string Report()
        {
            var s = Object.FindAnyObjectByType<SayWhyStage>();
            return s == null ? "no trial running" : s.report;
        }
    }

    public sealed class SayWhyStage : MonoBehaviour
    {
        public string report = "staging";
        bool suspendedWas, memoryWas, saved;
        readonly List<string> lines = new List<string>();
        GameWorld world;

        void OnDestroy()
        {
            if (world != null) world.Event -= Heard;
            if (!saved) return;
            Commander.Suspended = suspendedWas;
            MatchSettings.aiMemory = memoryWas;
        }

        void Heard(GameEvent e) { if (e.kind == GameEventKind.Why) lines.Add($"{e.text} @({e.pos.x:0},{e.pos.z:0})"); }

        IEnumerator Start()
        {
            var boot = GameBootstrap.Instance;
            if (boot == null) { report = "failed: no GameBootstrap"; yield break; }
            suspendedWas = Commander.Suspended; memoryWas = MatchSettings.aiMemory; saved = true;
            if (GameWorld.Instance == null || !GameWorld.Instance.running)
            {
                MatchSettings.aiMemory = false;
                boot.StartMatch();
                yield return new WaitForSecondsRealtime(1.5f);
            }
            var w = world = GameWorld.Instance;
            if (w == null || !w.running) { report = "failed: no match running"; yield break; }
            Commander.Suspended = true;
            w.Event += Heard;
            int before = 0; foreach (var c in w.WhysSaid) before += c;
            var start = (int[])w.WhysSaid.Clone();
            Vector2 home = w.Map.StartPos(0), foe = w.Map.StartPos(1), dir = (foe - home).normalized, side = new Vector2(dir.y, -dir.x);
            Vector2 field = home + dir * 70f;
            var a = w.Spawn(UnitType.Trooper, 0, w.NearestWalkable(field));
            var sel = new List<Unit> { a };

            // 1. A man struck down, asked twice (attack and right-click).
            var down = w.Spawn(UnitType.Trooper, 1, w.NearestWalkable(field + dir * 15f));
            yield return null; yield return null;
            typeof(GameWorld).GetMethod("StrikeDown", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(w, new object[] { down, 150f, 3f, null });
            yield return null;
            w.CmdAttack(sel, down);
            yield return new WaitForSeconds(7f);
            w.CmdSmart(sel, down.pos, down);
            // 2. A field hospital of theirs, twice, after the gap.
            var tent = w.Spawn(UnitType.FieldHospital, 1, w.NearestWalkable(field + side * 40f));
            yield return new WaitForSeconds(7f);
            w.CmdAttack(sel, tent);
            yield return new WaitForSeconds(7f);
            w.CmdAttack(sel, tent);
            // 3. A plan under their seen Sentinel (a Trooper of ours beside it to see it).
            Vector2 gunAt = w.NearestWalkable(field - side * 45f);
            w.Spawn(UnitType.Sentinel, 1, gunAt);
            var eye = w.Spawn(UnitType.Trooper, 0, w.NearestWalkable(gunAt - dir * 12f));
            yield return new WaitForSeconds(3f);
            w.CheatOre(0, 1000);
            // Any free ground in its reach: one fixed spot was refused on map 1000 (2026-12-23).
            bool pegged = false;
            for (int i = 0; i < 24 && !pegged; i++)
            {
                float turn = i * Mathf.PI / 12f;
                pegged = w.CmdBuild(0, UnitType.Bunkhouse, gunAt + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * 18f);
            }
            string pegWhy = pegged ? "" : $", refused: {typeof(GameWorld).GetField("lastRefusal", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)?.GetValue(w)}";
            yield return new WaitForSeconds(12f);
            // 4. A wall of theirs, a friend in the lane: the rifleman sent after it holds. On open ground: by a wood or a
            // rock the friend stands off the line and the shooter loses the wall (seen on map 1000, 2026-12-23).
            if (!OpenLane(w, gunAt, out Vector2 wallAt, out Vector2 to)) { report = "failed: no open ground for the lane"; yield break; }
            var wall = w.Spawn(UnitType.Bunkhouse, 1, wallAt);
            var shooter = w.Spawn(UnitType.Trooper, 0, wallAt - to * 24f);
            var friend = w.Spawn(UnitType.Trooper, 0, wallAt - to * 12f);
            yield return null; yield return null;
            w.CmdHold(new List<Unit> { friend });
            w.CmdAttack(new List<Unit> { shooter }, wall);
            int heldWas = w.RoundsHeldForFriends;
            string lane = "";
            for (int i = 0; i < 9; i++)
            {
                yield return new WaitForSeconds(1f);
                lane += $" {i + 1}s {LaneAt(shooter, friend, wall)}";
            }
            lane += $"; rounds held {w.RoundsHeldForFriends - heldWas}";

            int[] n = w.WhysSaid;
            int failed = 0;
            string Count(WhyCause c, int want) { int got = n[(int)c] - start[(int)c]; if (got != want) failed++; return $"{c} {got} (want {want})"; }
            report = $"done: {failed} failed; {Count(WhyCause.NoAimWounded, 1)}, {Count(WhyCause.NoAimHospital, 1)}, " +
                     $"{Count(WhyCause.PlanUnderGun, pegged ? 1 : 0)} (pegged {pegged}{pegWhy}), {Count(WhyCause.LaneHeld, 1)}; before {before}\nlines: {string.Join(" | ", lines)}";
            if (failed > 0) report = "failed" + report.Substring(4) + "\nthe lane (shooter to wall m, friend along/off the line m, order):" + lane;
        }

        /// <summary>Open, level ground for a wall and 24 m of lane before it, away from the bases and the Sentinel.</summary>
        static bool OpenLane(GameWorld w, Vector2 gun, out Vector2 wall, out Vector2 to)
        {
            var rng = new System.Random(7);
            var near = new List<int>();
            for (int tries = 0; tries < 4000; tries++)
            {
                wall = new Vector2((float)rng.NextDouble(), (float)rng.NextDouble()) * w.MapSize;
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                to = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                if (!w.Map.InBounds(wall, 40f) || (wall - gun).magnitude < 60f || (wall - w.Map.StartPos(0)).magnitude < 55f || (wall - w.Map.StartPos(1)).magnitude < 55f) continue;
                if (!w.CanPlace(UnitType.Bunkhouse, wall)) continue;
                float h0 = w.Map.Ground(wall - to * 24f).y, h1 = w.Map.Ground(wall).y;
                bool open = true;
                for (float r = 5f; open && r <= 24f; r += 1.5f)
                {
                    Vector2 p = wall - to * r;
                    open = w.Walkable(p, 1f) && w.Map.WaterDepth(p) < -0.3f && Mathf.Abs(w.Map.Ground(p).y - Mathf.Lerp(h1, h0, r / 24f)) < 0.5f &&
                           (w.Plants == null || w.Plants.PlantsNear(p, 3f, near).Count == 0);
                }
                if (open) return true;
            }
            wall = to = default;
            return false;
        }

        static string LaneAt(Unit s, Unit f, Unit wall)
        {
            if (!Unit.Live(s) || !Unit.Live(f) || !Unit.Live(wall)) return $"gone (shooter {Unit.Live(s)}, friend {Unit.Live(f)}, wall {Unit.Live(wall)})";
            Vector2 ab = wall.pos - s.pos, ao = f.pos - s.pos, d = ab.normalized;
            return $"{ab.magnitude:0.0} {Vector2.Dot(ao, d):0.0}/{Mathf.Abs(ao.x * d.y - ao.y * d.x):0.0} {s.order}{(s.target == wall ? "" : " not at the wall")};";
        }
    }
}
