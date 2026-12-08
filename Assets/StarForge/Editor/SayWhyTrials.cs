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
            foreach (var old in Object.FindObjectsByType<SayWhyStage>(FindObjectsSortMode.None)) Object.Destroy(old.gameObject);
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
            bool pegged = w.CmdBuild(0, UnitType.Bunkhouse, w.NearestWalkable(gunAt - dir * 18f + side * 6f));
            yield return new WaitForSeconds(12f);
            // 4. A wall of theirs, a friend in the lane: the rifleman sent after it holds.
            var wall = w.Spawn(UnitType.Bunkhouse, 1, w.NearestWalkable(field + side * 20f + dir * 25f));
            var shooter = w.Spawn(UnitType.Trooper, 0, w.NearestWalkable(wall.pos - dir * 24f));
            var friend = w.Spawn(UnitType.Trooper, 0, w.NearestWalkable(wall.pos - dir * 12f));
            yield return null; yield return null;
            w.CmdHold(new List<Unit> { friend });
            w.CmdAttack(new List<Unit> { shooter }, wall);
            yield return new WaitForSeconds(9f);

            int[] n = w.WhysSaid;
            int failed = 0;
            string Count(WhyCause c, int want) { int got = n[(int)c] - start[(int)c]; if (got != want) failed++; return $"{c} {got} (want {want})"; }
            report = $"done: {failed} failed; {Count(WhyCause.NoAimWounded, 1)}, {Count(WhyCause.NoAimHospital, 1)}, " +
                     $"{Count(WhyCause.PlanUnderGun, pegged ? 1 : 0)} (pegged {pegged}), {Count(WhyCause.LaneHeld, 1)}; before {before}\nlines: {string.Join(" | ", lines)}";
            if (failed > 0) report = "failed" + report.Substring(4);
        }
    }
}
