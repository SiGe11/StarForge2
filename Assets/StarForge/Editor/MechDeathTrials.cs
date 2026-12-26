// MechDeathTrials.cs — the Mech's death as it plays (MechWreck, FXDirector.Mech, AudioDirector):
// a Mech with riflemen round it is killed on open ground and photographed through the throes, the
// core and the burning wreck (Temp/mechdeath_<day|night>_*.png), with the numbers the look rests
// on: particles against each system's cap at the peak, flash slots, the worst Editor frame, the
// wreck's throes and pieces, hard landings, queued sounds played, the reactor's scream, errors.
// Call through Tools/editor.sh: `call StarForge.EditorTools.MechDeathTrials.Look` (any play; the
// day), `LookNight` (a fresh play: it starts a night map and waits for the dusk), then
// `wait StarForge.EditorTools.MechDeathTrials.Report`.
using System.Collections;
using System.Text;
using UnityEditor;
using UnityEngine;
using StarForge.Sim;
using StarForge.View;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.EditorTools
{
    public static class MechDeathTrials
    {
        public static string Look() => Start(false);
        /// <summary>The day staging with no captures (their read-back costs frames): the worst frame, where it fell and
        /// the GC collections by then, so a hitch can be told from the trial's own.</summary>
        public static string LookNoShots() { MechDeathLook.NoShots = true; return Start(false); }

        public static string LookNight()
        {
            if (GameWorld.Instance != null && GameWorld.Instance.running) return "night needs a fresh play (no match running): stop, play, call again";
            return Start(true);
        }

        static string Start(bool night)
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<MechDeathLook>();
            if (old != null) Object.Destroy(old.gameObject);
            MechDeathLook.Night = night;
            new GameObject("MechDeathLook").AddComponent<MechDeathLook>();
            return "mech death look running; call its report";
        }

        public static string Report()
        {
            var p = Object.FindAnyObjectByType<MechDeathLook>();
            return p == null ? "no trial running" : p.report;
        }
    }

    [NoAutoStaticsCleanup]
    public sealed class MechDeathLook : BugTrial
    {
        public static bool Night, NoShots;
        bool night, noShots;

        void Awake() { night = Night; noShots = NoShots; NoShots = false; }

        IEnumerator Start()
        {
            string tag = night ? "night" : "day";
            if (night) NightRules.Force = 1;
            yield return EnsureMatch();
            if (!Ready) { report = "NOT JUDGED: no match running"; yield break; }
            HoldStatics();
            if (night)
            {
                // A night map is at its dusk level by 90 s.
                report = "running: waiting for the dusk";
                Time.timeScale = 4f;
                while (Ready && world.time < 95f) yield return null;
                if (!Ready) { report = "NOT JUDGED: no match running"; ReleaseStatics(); yield break; }
            }
            var fx = Object.FindAnyObjectByType<FXDirector>();
            var rig = Object.FindAnyObjectByType<RTSCamera>();
            bool wasScripted = rig.scripted;
            var sb = new StringBuilder();
            using (var errors = new RosterTrials.ErrorCount())
            {
                if (!FindField(new System.Random(night ? 17 : 5), out var b, out var d)) { report = "NOT JUDGED: no field"; ReleaseStatics(); yield break; }
                var design = new MechDesign { locomotion = night ? MechLocomotion.Tracks : MechLocomotion.Biped, frame = MechFrame.Heavy, utility = MechUtility.Sensors,
                                              className = "Death", pilot = "Trial", callsign = "TRIAL", order = "trials" };
                design.weapons.AddRange(new[] { MechWeapon.Gatling, MechWeapon.Laser, MechWeapon.Missiles, MechWeapon.Mortar });
                var m = world.TrialMech(0, design, b, Mathf.Atan2(d.x, d.y), false);
                spawned.Add(m);
                rig.scripted = true;
                rig.JumpTo(b - d * 6f);
                rig.ZoomTo(48f);
                Time.timeScale = 1f;
                report = "running: staging";
                yield return new WaitForSecondsRealtime(2f);
                var mv = m.GetComponent<MechView>();
                if (mv == null || !mv.Shown) { report = $"NOT JUDGED: the Mech is not shown (view {(mv != null)})"; rig.scripted = wasScripted; ReleaseStatics(); yield break; }

                // Riflemen round it (the breach's blast should take the near ones) and the Mauler that kills it.
                Vector2 side = new Vector2(-d.y, d.x);
                for (int i = 0; i < 6; i++)
                {
                    var t = Put(UnitType.Trooper, 1, world.NearestWalkable(b + d * (5f + (i % 2) * 2f) + side * ((i - 2.5f) * 2.4f), 4f));
                    t.cooldown = 99f;
                }
                for (int i = 0; i < 3; i++)
                {
                    var t = Put(UnitType.Trooper, 1, world.NearestWalkable(b + d * 13f + side * ((i - 1f) * 3f), 4f));
                    t.cooldown = 99f;
                }
                var killer = Put(UnitType.Mauler, 1, world.NearestWalkable(b + d * 30f, 6f));
                killer.cooldown = 99f;
                foreach (var g in m.mech.guns) g.cooldown = 99f;

                int landings0 = FXDirector.landings, cores0 = FXDirector.CoreBlasts, played0 = AudioDirector.LaterPlayed;
                float coreAt = MechWreck.CoreAt(m.id);
                Time.timeScale = 0.5f;
                world.Damage(m, 1e7f, killer.pos, killer);
                float t0 = Time.time;
                yield return null;
                MechWreck w = null;
                foreach (var a in MechWreck.Active) if (a != null && a.unitId == m.id) w = a;
                sb.AppendLine($"[{tag}] {design.locomotion} {design.frame}: dying {m.dying}, wreck {(w != null)}, core at {coreAt:0.00} s; {spawned.Count - 2} riflemen 5-13 m off");

                string[] names = { "breach", "throes_a", "throes_b", "inhale", "core", "fireball", "column", "cap", "settled", "burning", "smoke" };
                float[] at = { 0.05f, 0.6f, 1.2f, coreAt - 0.12f, coreAt + 0.06f, coreAt + 0.4f, coreAt + 1.0f, coreAt + 2.2f, coreAt + 4.5f, coreAt + 12f, coreAt + 26f };
                int peak = 0; string peakLine = "";
                float worst = 0f, worstAt = 0f, sagMax = 0f, whineMax = 0f, floatMax = -9f, floatMin = 9f;
                int gc0 = System.GC.CollectionCount(0), gcAtWorst = 0;
                bool detonatedOnTime = false;
                var warmLine = new StringBuilder();
                int skipFrames = 0;
                float blackMin = 9f, charFirst = -1f, charNow = 0f; int bare = 0;      // the hull since the core: _Wreck at its least, _Damage first and last
                var block = new MaterialPropertyBlock();
                Vector3 standAt = w != null ? w.transform.GetChild(0).position : Vector3.zero;
                for (int k = 0; k < names.Length; k++)
                {
                    while (Time.time - t0 < at[k])
                    {
                        float since = Time.time - t0;
                        if (since > coreAt + 5f) Time.timeScale = 2f;
                        int load = fx != null ? fx.GunParticleCount : 0;
                        if (load > peak && fx != null) { peak = load; peakLine = fx.ParticleLoad(); }
                        // The frames after a capture carry its read-back and encode: not the death's cost.
                        if (skipFrames > 0) skipFrames--;
                        else if (since < coreAt + 3f && Time.unscaledDeltaTime * 1000f > worst) { worst = Time.unscaledDeltaTime * 1000f; worstAt = since; gcAtWorst = System.GC.CollectionCount(0) - gc0; }
                        if (w != null && !w.Detonated) sagMax = Mathf.Max(sagMax, standAt.y - w.transform.GetChild(0).position.y);
                        if (w != null && !w.Detonated && since > 0.6f) { float lo = w.LowestAboveGround(); floatMax = Mathf.Max(floatMax, lo); floatMin = Mathf.Min(floatMin, lo); }
                        if (w != null && w.Detonated && !detonatedOnTime) detonatedOnTime = Mathf.Abs(since - coreAt) < 0.25f;
                        whineMax = Mathf.Max(whineMax, AudioDirector.CoreWhinePitch);
                        if (w != null && w.Detonated && since > coreAt + 0.2f)
                            foreach (var r in w.GetComponentsInChildren<MeshRenderer>())
                            {
                                r.GetPropertyBlock(block);
                                if (!block.HasFloat("_Damage")) { bare++; blackMin = 0f; continue; }      // a piece the wreck's block never reached
                                blackMin = Mathf.Min(blackMin, block.HasFloat("_Wreck") ? block.GetFloat("_Wreck") : 0f);
                                charNow = block.GetFloat("_Damage");
                                if (charFirst < 0f) charFirst = charNow;
                            }
                        yield return null;
                    }
                    if (noShots) { warmLine.Append($"{names[k]} -; "); continue; }
                    // Read back at twice the Game view: the warm, bright pixels say whether fire shows (the fog's
                    // cooled memory greys it), and the frame is saved as it was read.
                    yield return new WaitForEndOfFrame();
                    var shot = ScreenCapture.CaptureScreenshotAsTexture(2);
                    var px = shot.GetPixels32();
                    int warm = 0;
                    foreach (var c in px) if (c.r > 140 && c.r > c.b * 1.5f && c.r > c.g) warm++;
                    warmLine.Append($"{names[k]} {warm}{(fx != null ? $" (flames {fx.FlameCount}, smoke {fx.SmokeCount})" : "")}; ");
                    skipFrames = 3;
                    System.IO.File.WriteAllBytes($"Temp/mechdeath_{tag}_{k:00}_{names[k]}.png", shot.EncodeToPNG());
                    Object.Destroy(shot);
                    yield return null;
                }
                Time.timeScale = 1f;
                sb.AppendLine($"particles at the peak ({peak} in the guns' five): {peakLine}");
                sb.AppendLine($"warm bright pixels per frame (fire showing): {warmLine}");
                if (w != null)
                {
                    var rp = w.ReactorPos;
                    sb.AppendLine($"the wreck's ground now: seen by the side {world.Visible(0, new Vector2(rp.x, rp.z))} (the fog lifts by Glare only on screen)");
                }
                sb.AppendLine($"worst Editor frame in the first {coreAt + 3f:0.0} s: {worst:0} ms at {worstAt:0.00} s (kill 0, core {coreAt:0.00}); gen-0 GCs by then {gcAtWorst}, in all {System.GC.CollectionCount(0) - gc0}{(noShots ? "; no captures" : "")}");
                if (w == null) sb.AppendLine("NOT JUDGED: the Mech left no wreck");
                if (w != null)
                {
                    float throw_ = 0f;
                    foreach (Transform c in w.transform) throw_ = Mathf.Max(throw_, new Vector2(c.position.x - standAt.x, c.position.z - standAt.z).magnitude);
                    sb.AppendLine($"{(blackMin >= 0.85f && blackMin <= 1f ? "PASS" : "FAIL")}: the hull stays as black as the core burnt it: _Wreck at its least {blackMin:0.00} (target 0.85), {(bare > 0 ? $"{bare} readings with nothing written, " : "")}while _Damage cooled {charFirst:0.00} -> {charNow:0.00}");
                    sb.AppendLine($"lowest part over the ground in the throes after 0.6 s: {floatMin:0.00} to {floatMax:0.00} m (0 resting, + floating over the crater)");
                    sb.AppendLine($"wreck: sagged {sagMax:0.00} m in the throes, core on time {detonatedOnTime}, {w.transform.childCount} pieces, farthest {throw_:0.0} m, " +
                                  $"{w.fires.Count} fires, heat now {w.Heat:0.00}");
                }
                sb.AppendLine($"core blasts shown {FXDirector.CoreBlasts - cores0}, hard landings {FXDirector.landings - landings0}, queued sounds played {AudioDirector.LaterPlayed - played0}, " +
                              $"reactor scream up to pitch {whineMax:0.00}");
                int dead = 0;
                foreach (var u in spawned) if (u != m && u != killer && Out(u)) dead++;
                sb.Append($"riflemen killed or struck down by the breach {dead} of {spawned.Count - 2}; errors {errors.count}" + (errors.first != null ? " first: " + errors.first.Split('\n')[0] : ""));
            }
            rig.scripted = wasScripted;
            ClearSpawned();
            ReleaseStatics();
            if (night) NightRules.Force = -1;
            report = "done\n" + sb;
        }

        protected override void OnDestroy()
        {
            if (night) NightRules.Force = -1;
            base.OnDestroy();
        }
    }
}
