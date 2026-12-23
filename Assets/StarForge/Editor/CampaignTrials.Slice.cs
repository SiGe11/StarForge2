// CampaignTrials.Slice.cs -- the campaign's own missions, T and 1 to 4 (Scripts/Campaign/Missions; backlog 31 phase 2).
//   SliceFields (play, ~1 min) every mission through the real scene reload: what it puts down stands where it was asked to,
//               can be walked to from our camp, its walls stand, its first objective is up, no fault in 20 s. Pictures from
//               above: Temp/slice_<id>.png. Good: "0 failed".
//   SliceWalls  (play, ~30 s) where mission 2's wall would stand whole (a search, for a new seed or place).
//   SliceWalk   (play, ~80 s) walk 1 by itself: the walker goes where the words send him and touches what he must; all given
//               back after it. Pictures every 3 s: Temp/walk_<n>.png. Good: "0 failed".
//   SliceSkip   (play, ~30 s) the same walk by its keys (a virtual keyboard): Esc pauses, Esc goes on and stays on, held it
//               skips; its own speed under a 2x setting; the map's own sky after it; the first lesson up. Then a walk that
//               throws: one fault, and the match goes on. Good: "0 failed".
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using StarForge.Campaign;
using StarForge.Game;
using StarForge.Sim;
using StarForge.View;
using StarForge.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace StarForge.EditorTools
{
    public static partial class CampaignTrials
    {
        public static string SliceFields() => Stage<SliceFieldsTrial>("SliceFields");
        public static string SliceFieldsReport() => Report<SliceFieldsTrial>();
        public static string SliceWalls() => Stage<SliceWallsTrial>("SliceWalls");
        public static string SliceWallsReport() => Report<SliceWallsTrial>();
        /// <summary>Lengths of a mission's wall standing round a place.</summary>
        internal static int Lengths(GameWorld world, Vector2 at) => world.Walls.Where(w => !w.smashed && (w.Mid - at).magnitude < 16f).Select(w => w.piece).Distinct().Count();
        public static string SliceWalk() => Stage<SliceWalkTrial>("SliceWalk");
        public static string SliceWalkReport() => Report<SliceWalkTrial>();
        public static string SliceSkip() => Stage<SliceSkipTrial>("SliceSkip");
        public static string SliceSkipReport() => Report<SliceSkipTrial>();
    }

    public sealed class SliceFieldsTrial : CampaignTrial
    {
        IEnumerator Start()
        {
            Prepare();
            foreach (var id in MissionList.Ids)
            {
                report = "running: " + id;
                var mission = MissionList.Make(id);
                yield return Field(mission, Sheet());
                if (incomplete != null) { Finish(); yield break; }
                if (Dir.OnFoot != null) { Dir.OnFoot.Skip(); yield return new WaitForSecondsRealtime(2f); }
                Vector2 home = world.units.Where(u => Unit.Live(u) && u.team == 0 && u.def.IsArmy && !u.def.building).Select(u => u.pos).FirstOrDefault();
                var path = new NavMeshPath();
                NavMesh.SamplePosition(world.Map.Ground(home), out var a, 4f, NavMesh.AllAreas);
                var off = new List<string>();
                for (int t = 0; t < 2; t++)
                    foreach (var f in world.Rules.Side(t).forces)
                    {
                        if (!f.at.HasValue) continue;
                        var near = world.units.Where(u => Unit.Live(u) && u.team == t && u.Type == f.type).OrderBy(u => (u.pos - f.at.Value).magnitude).Take(f.count).ToList();
                        if (near.Count < f.count) { off.Add($"{f.type} x{f.count}: only {near.Count}"); continue; }
                        float far = near.Count > 0 ? near.Max(u => (u.pos - f.at.Value).magnitude) : 0f;
                        if (far > 9f) off.Add($"{f.type} {far:0} m from {f.at.Value}");
                        bool way = NavMesh.SamplePosition(world.Map.Ground(near[0].pos), out var b, 8f, NavMesh.AllAreas) && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path)
                                   && path.status == NavMeshPathStatus.PathComplete;
                        if (!way) off.Add($"{f.type} at {near[0].pos}: no way there");
                    }
                C(off.Count == 0, $"{id}: every force where it was put, with a way to it" + (off.Count > 0 ? ": " + string.Join("; ", off) : ""));
                foreach (var w in world.Rules.fieldWalls)
                {
                    int lengths = CampaignTrials.Lengths(world, new Vector2(w.x, w.y));
                    bool main = w == world.Rules.fieldWalls[0];   // the others are to go by
                    C(lengths >= (main ? 3 : 1), $"{id}: {lengths} of 4 lengths of the wall at {w.x:0},{w.y:0} stand");
                }
                Time.timeScale = 4f;
                yield return Wait(20f);
                Time.timeScale = 1f;
                C(Dir != null && Dir.Faults.Count == 0 && world.winner < 0, $"{id}: 20 s on, {Dir?.Faults.Count} faults" + (Dir != null && Dir.Faults.Count > 0 ? ": " + Dir.Faults[0] : ""));
                C(Dir != null && Dir.Run.Objectives.Count > 0, $"{id}: an objective is up, phase \"{Dir?.Run.Phase}\"");
                var rig = Object.FindAnyObjectByType<RTSCamera>();
                rig.JumpTo((world.Map.StartPos(0) + world.Map.StartPos(1)) * 0.5f);
                rig.ZoomTo(rig.maxDistance);
                yield return new WaitForSecondsRealtime(0.8f);
                ScreenCapture.CaptureScreenshot($"Temp/slice_{id}.png");
                yield return null; yield return null;
            }
            Finish();
        }
    }

    // Where a line of field wall would stand whole: round the places mission 2 asks for, by the generator's own hand.
    public sealed class SliceWallsTrial : CampaignTrial
    {
        IEnumerator Start()
        {
            Prepare();
            yield return Field(new TheWall(), Sheet());
            if (incomplete != null) { Finish(); yield break; }
            var kit = world.Map.GetComponent<MapRuntime>().kit;
            var low = kit.cover.First(p => p != null && p.name == "WALL_LOW");
            float len = 0f;
            foreach (var g in low.segments) len = Mathf.Max(len, new Vector2(g.z - g.x, g.w - g.y).magnitude);
            bool On(Vector2 p) => world.Map.InBounds(p, 6f) && world.Map.WaterDepth(p) < -0.35f && NavMesh.SamplePosition(world.Map.Ground(p), out var h, 0.8f, GameWorld.GroundAreas)
                                  && new Vector2(h.position.x - p.x, h.position.z - p.y).sqrMagnitude < 0.12f;
            foreach (var (name, middle, reach) in new[] { ("the wall", TheWall.Wall, 26f), ("half way", Vector2.Lerp(TheWall.Lift, TheWall.Wall, 0.6f), 16f) })
            {
                report = "running: " + name;
                var found = new List<(float off, Vector3 at, float level)>();
                for (float x = -reach; x <= reach; x += 1.5f)
                    for (float z = -reach; z <= reach; z += 1.5f)
                        for (float yaw = 15f; yaw <= 75f; yaw += 10f)
                        {
                            var p = middle + new Vector2(x, z);
                            var along = new Vector2(Mathf.Cos(yaw * Mathf.Deg2Rad), -Mathf.Sin(yaw * Mathf.Deg2Rad));
                            var across = new Vector2(-along.y, along.x);
                            bool ok = true;
                            float worst = 0f;
                            for (int i = 0; i < 4 && ok; i++)
                            {
                                float lo = float.MaxValue, hi = float.MinValue;
                                for (float t = -len * 0.5f; t <= len * 0.5f + 0.01f && ok; t += 0.8f)
                                {
                                    var c = p + along * ((i - 1.5f) * (len + 3.8f) + t);
                                    float y = world.Map.HeightAt(c);
                                    lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y);
                                    ok = On(c + across * 1.5f) && On(c - across * 1.5f) && hi - lo < 0.5f;
                                }
                                worst = Mathf.Max(worst, hi - lo);
                            }
                            if (ok) found.Add((new Vector2(x, z).magnitude + Mathf.Abs(yaw - 45f) * 0.1f, new Vector3(p.x, p.y, yaw), worst));
                        }
                sb.AppendLine($"     {name}: {found.Count} places by the ground alone; now {CampaignTrials.Lengths(world, middle)} of 4 stand");
                int shown = 0, best = 0, three = 0;
                float until = Time.realtimeSinceStartup + 60f;
                foreach (var f in found.OrderBy(q => q.off))
                {
                    var into = new List<CoverWall>();
                    MapGenerator.PlaceCover(world.Map, kit, MapRuntime.LastSeed, into, null, 0, null, new List<Vector3> { f.at });
                    int n = into.Count(w => w.cluster == 0);
                    if (n == 4 && shown++ < 8) sb.AppendLine($"     {name}: whole at {f.at.x:0.0}, {f.at.y:0.0} yaw {f.at.z:0}, {f.off:0.0} m off, level within {f.level:0.00}");
                    best = Mathf.Max(best, n);
                    if (n == 3 && three++ < 4) sb.AppendLine($"     {name}: three at {f.at.x:0.0}, {f.at.y:0.0} yaw {f.at.z:0}, {f.off:0.0} m off");
                    if (shown >= 6 || Time.realtimeSinceStartup > until) break;
                    yield return null;
                }
                C(shown > 0, $"{name}: a place for all four (most {best})");
            }
            Finish();
        }
    }

    public sealed class SliceWalkTrial : CampaignTrial
    {
        IEnumerator Start()
        {
            Prepare();
            report = "running: the walk";
            yield return Field(new SinceTheLift(), Sheet());
            if (incomplete != null) { Finish(); yield break; }
            var w = Dir.OnFoot;
            C(w != null, "the walk begins with the field");
            if (w == null) { Finish(); yield break; }
            w.selfDriven = true;
            var pc = Object.FindAnyObjectByType<PlayerController>();
            float from = Time.realtimeSinceStartup, shot = 1f, stood = world.time;
            int n = 0;
            while (w != null && !w.Finished && Time.realtimeSinceStartup - from < 110f)
            {
                float t = Time.realtimeSinceStartup - from;
                if (t > 2f && stood < world.time - 1f && !world.standing) { C(false, "the match runs under the walk"); break; }
                if (t >= shot) { ScreenCapture.CaptureScreenshot($"Temp/walk_{n++:00}.png", 2); shot += 3f; report = $"running: the walk, {t:0} s, {w.Walked:0} m"; }
                yield return null;
            }
            float took = Time.realtimeSinceStartup - from;
            C(took < 109f, $"the walk ended by itself in {took:0} s");
            yield return new WaitForSecondsRealtime(0.5f);
            C(pc.enabled && !pc.rig.external && !world.standing, "the player, the camera and the match have theirs back");
            var maud = Dir.Run.Role("maud");
            C(maud != null && maud.view.GetComponentsInChildren<Renderer>(true).All(r => !r.forceRenderingOff), "the real squad is seen again");
            C(Dir.Faults.Count == 0, $"{Dir.Faults.Count} faults" + (Dir.Faults.Count > 0 ? ": " + Dir.Faults[0] : ""));
            C(Dir.Run.Phase == "look", $"the first lesson begins (phase \"{Dir.Run.Phase}\")");
            ScreenCapture.CaptureScreenshot("Temp/walk_after.png", 2);
            yield return null; yield return null;
            Finish();
        }
    }

    public sealed class SliceSkipTrial : CampaignTrial
    {
        sealed class Broken : IWalkScene
        {
            public (Vector2 at, float yaw) Start(GameWorld world) => (world.Map.StartPos(0) + new Vector2(0f, 12f), 0f);
            public IEnumerator Play(PuppetWalk w) { yield return Inner(); }
            IEnumerator Inner() { yield return null; throw new System.InvalidOperationException("the trial's own"); }
            public void End(PuppetWalk w) { }
        }

        Keyboard vk;

        // Down for a while of real time; a real key pressed meanwhile takes the keyboard back, so it is made current each frame.
        IEnumerator Hold(Key k, float s)
        {
            float until = Time.realtimeSinceStartup + s;
            vk.MakeCurrent();
            InputSystem.QueueStateEvent(vk, new KeyboardState(k));
            do { yield return null; vk.MakeCurrent(); } while (Time.realtimeSinceStartup < until);
            InputSystem.QueueStateEvent(vk, new KeyboardState());
            for (int i = 0; i < 3; i++) { yield return null; vk.MakeCurrent(); }
        }
        IEnumerator Real(float s) { float until = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < until) { vk.MakeCurrent(); yield return null; } }
        InputSettings.EditorInputBehaviorInPlayMode savedKeys;
        bool keysSaved;
        void OnDisable()
        {
            if (vk != null) InputSystem.RemoveDevice(vk);
            vk = null;
            if (keysSaved) InputSystem.settings.editorInputBehaviorInPlayMode = savedKeys;
            keysSaved = false;
        }

        IEnumerator Start()
        {
            Prepare();
            report = "running: skipped";
            yield return Field(new SinceTheLift(), Sheet());
            if (incomplete != null) { Finish(); yield break; }
            // Keys reach the player only with the Game view in front unless told otherwise.
            savedKeys = InputSystem.settings.editorInputBehaviorInPlayMode; keysSaved = true;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            vk = InputSystem.AddDevice<Keyboard>("SFWalkKeyboard");
            boot.SetSpeed(2f);
            yield return Real(2.5f);
            C(boot.Speed == 1f && world.standing, $"on foot at 1x under a 2x setting (now {boot.Speed}x)");
            yield return Hold(Key.Escape, 0.06f);
            yield return Real(0.5f);
            C(boot.State == MatchState.Paused, "Esc pauses the walk");
            yield return Hold(Key.Escape, 0.06f);
            yield return Real(0.7f);
            C(boot.State == MatchState.Playing && Dir.OnFoot != null, $"Esc goes on, and it stays on ({boot.State})");
            yield return Hold(Key.Escape, 1.5f);
            C(Dir.OnFoot == null || Dir.OnFoot.Skipped, "Esc held skips");
            float s0 = Time.realtimeSinceStartup;
            while (Dir.OnFoot != null && Time.realtimeSinceStartup - s0 < 10f) yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            C(Dir.OnFoot == null && Dir.Run.Phase == "look" && !world.standing, $"skipped: the field after {Time.realtimeSinceStartup - s0 - 0.5f:0.0} s, phase \"{Dir.Run.Phase}\"");
            C(boot.Speed == 2f, $"the player's speed is back ({boot.Speed}x)");
            var sky = RenderSettings.skybox;
            C(sky != null && sky.name.EndsWith("(night)") && !sky.name.Contains("dusk"), "the map's own night sky is back: " + (sky != null ? sky.name : "none"));
            C(Dir.Faults.Count == 0, $"{Dir.Faults.Count} faults");

            report = "running: a walk that throws";
            bool went = false;
            Dir.Run.Walk(new Broken(), () => went = true);
            s0 = Time.realtimeSinceStartup;
            while (!went && Time.realtimeSinceStartup - s0 < 12f) yield return null;
            C(went && Dir.OnFoot == null && !world.standing, "a walk that throws is over and the match goes on");
            C(Dir.Faults.Count == 1 && Dir.Faults[0].Contains("the trial's own"), $"and it is told: {(Dir.Faults.Count > 0 ? Dir.Faults[0].Split('\n')[0] : "nothing")}");
            C(errors.count == 1, "told once on the console");
            if (errors.count == 1) { errors.count = 0; errors.first = null; }   // the trial's own
            Finish();
        }
    }
}
