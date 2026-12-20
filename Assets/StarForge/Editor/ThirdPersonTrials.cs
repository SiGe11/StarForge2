// ThirdPersonTrials.cs — backlog 28/29/79: the beta third-person view (View/FollowCamera) and the walking
// cutscene (View/WalkCutscene). Drives the real keys through a virtual keyboard (CameraKeyTrials' way) and
// checks the camera comes back to the RTS view it left: on the key, on Esc, on the unit's death (after the
// hold), after a camera move of its own (Space/Tab/spot: theirs stands), and at the cutscene's end.
// Pictures (fog at a third-person pitch): Temp/tps_*.png.
//   Tools/editor.sh call StarForge.EditorTools.ThirdPersonTrials.Run
//   Tools/editor.sh wait StarForge.EditorTools.ThirdPersonTrials.RunReport "" 400
using System.Collections;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using StarForge.Game;
using StarForge.Sim;
using StarForge.View;
using StarForge.World;

namespace StarForge.EditorTools
{
    public static class ThirdPersonTrials
    {
        /// <summary>Targets: each way out (key, Esc, death) back to the saved view within 0.5 m focus, 1 degree yaw,
        /// 0.5 zoom, the transform within 0.5 m / 1 degree of the pose before, scripted as before, RTSCamera writing
        /// again; Esc neither clears the selection nor opens the menu; a death holds 2.5 s (+-0.3), begun by the Death
        /// event, then glides back; a camera move ends the view where the move put it, at the old zoom; the arm 1.5-10.5 m
        /// (Trooper) / 14 m (Mauler) from the unit's foot, the camera over the ground and the unit framed at 35% of the
        /// screen's height (0.25-0.5: a walker at 3x trails the eased arm); the beta label shown while following and
        /// hidden after; the cutscene walks its three legs with shots > 0 (by the Trooper: a Mauler cannot fire at
        /// ground) and ends back at the RTS view. Fog at the third-person pitch: pictures only (Temp/tps_fog_*.png).</summary>
        public static string Run()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<TpsTrial>();
            if (old != null) Object.Destroy(old.gameObject);
            new GameObject("TpsTrial").AddComponent<TpsTrial>();
            return "staging; wait ThirdPersonTrials.RunReport (about 90 s)";
        }

        public static string RunReport()
        {
            var r = Object.FindAnyObjectByType<TpsTrial>();
            return r == null ? "no trial running" : r.report;
        }
    }

    /// <summary>ThirdPersonTrials.Run (not named after its file: Editor/CLAUDE.md).</summary>
    public sealed class TpsTrial : BugTrial
    {
        Keyboard vk;
        Mouse vm;
        bool savedSettings;
        InputSettings.EditorInputBehaviorInPlayMode savedBehaviour;
        PlayerController pc;
        RTSCamera rig;
        FollowCamera follow;
        readonly StringBuilder sb = new StringBuilder();
        bool pass = true;

        IEnumerator Start()
        {
            yield return EnsureMatch();
            var boot = GameBootstrap.Instance;
            if (boot != null && boot.State == MatchState.Menu)
            {
                boot.StartMatch();
                float until = Time.realtimeSinceStartup + 10f;
                while (boot.State != MatchState.Playing && Time.realtimeSinceStartup < until) yield return null;
                yield return new WaitForSecondsRealtime(1f);
                world = GameWorld.Instance; map = MapInfo.Instance;
            }
            if (!Ready) { report = "no match running"; yield break; }
            pc = FindAnyObjectByType<PlayerController>();
            rig = FindAnyObjectByType<RTSCamera>();
            follow = pc != null ? pc.Follow : null;
            if (rig == null || follow == null) { report = $"FAIL: rig {rig != null}, follow {follow != null}"; yield break; }
            HoldStatics();
            report = "running: setting up";

            savedBehaviour = InputSystem.settings.editorInputBehaviorInPlayMode; savedSettings = true;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            vk = InputSystem.AddDevice<Keyboard>("SFTpsKeyboard");
            vm = InputSystem.AddDevice<Mouse>("SFTpsMouse");
            InputSystem.QueueStateEvent(vm, new MouseState { position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) });

            if (!FindField(new System.Random(79), out var at, out var dir)) { report = "FAIL: no open field"; Cleanup(); yield break; }
            var right = new Vector2(dir.y, -dir.x);
            int team = pc.team;
            var trooper = Put(UnitType.Trooper, team, at);
            var mauler = Put(UnitType.Mauler, team, at + right * 6f);
            yield return Wait(1f);
            sb.AppendLine($"field {at.x:0},{at.y:0} heading {dir.x:0.00},{dir.y:0.00}; team {team}; time scale {Time.timeScale:0.#}");

            // A: the key in, a walk, the key out.
            yield return Settle(at - dir * 25f);
            var s0 = rig.Capture(); var p0 = rig.transform.position; var r0 = rig.transform.rotation; bool sc0 = rig.scripted;
            Select(trooper);
            Move(trooper, at + dir * 30f);
            report = "running: key in";
            yield return Press(FollowCamera.ToggleKey);
            bool inA = follow.State == FollowCamera.Phase.Follow && ReferenceEquals(follow.Target, trooper) && rig.scripted && rig.external;
            yield return Real(1.8f);
            Arm(trooper, "A walking Trooper", 1.5f, 10.5f);
            bool labelOn = LabelShown();
            yield return Shot("tps_follow_trooper");
            yield return Press(FollowCamera.ToggleKey);
            yield return Real(2f);
            Check($"A key: in {inA}, label shown {labelOn}", inA && labelOn, s0, p0, r0, sc0, "key");
            Check1("A label hidden after", !LabelShown());

            // B: Esc leaves, and only leaves.
            report = "running: Esc";
            yield return Press(FollowCamera.ToggleKey);
            bool inB = follow.Active;
            yield return Real(1f);
            yield return Press(Key.Escape);
            yield return Real(2f);
            bool keptSel = pc.Selection.Contains(trooper), stillPlaying = boot.State == MatchState.Playing;
            Check($"B Esc: in {inB}, selection kept {keptSel}, still playing {stillPlaying}", inB && keptSel && stillPlaying, s0, p0, r0, sc0, "key");

            // C: a camera move of its own (as Space, Tab or a spot) ends the view where it put the camera, at the old zoom.
            report = "running: moved";
            yield return Press(FollowCamera.ToggleKey);
            yield return Real(1f);
            var to = at + dir * 12f;
            rig.CenterOn(to);
            yield return Real(2f);
            var c = rig.Capture();
            bool okC = follow.State == FollowCamera.Phase.Off && follow.LastEnd == "moved" && (c.focus - to).magnitude < 0.5f
                       && Mathf.Abs(c.distance - s0.distance) < 0.5f && rig.scripted == sc0 && !rig.external;
            sb.AppendLine($"C moved: state {follow.State}, end '{follow.LastEnd}', focus off {(c.focus - to).magnitude:0.00} m, zoom {c.distance:0.0} (want {s0.distance:0.0}), scripted {rig.scripted}: {(okC ? "ok" : "FAIL")}");
            pass &= okC;

            // C2: back in during the glide away from a move, then the key: the camera returns to where the move put it.
            report = "running: re-entry";
            Select(trooper);
            yield return Press(FollowCamera.ToggleKey);
            yield return Real(1f);
            var to2 = at + dir * 6f;
            rig.CenterOn(to2);
            yield return null; yield return null;
            var sMoved = rig.Capture();
            yield return Press(FollowCamera.ToggleKey);
            bool reIn = follow.State == FollowCamera.Phase.Follow;
            yield return Real(1f);
            yield return Press(FollowCamera.ToggleKey);
            yield return Real(2f);
            var c2 = rig.Capture();
            bool okC2 = reIn && follow.State == FollowCamera.Phase.Off && (c2.focus - sMoved.focus).magnitude < 0.5f && Mathf.Abs(c2.distance - sMoved.distance) < 0.5f;
            sb.AppendLine($"C2 re-entry during the glide: in {reIn}, back at the moved view: focus off {(c2.focus - sMoved.focus).magnitude:0.00} m, zoom {c2.distance:0.0} (want {sMoved.distance:0.0}): {(okC2 ? "ok" : "FAIL")}");
            pass &= okC2;

            // D: the followed unit dies: a hold on where it fell, then back.
            report = "running: death";
            yield return Settle(at - dir * 25f);
            var s1 = rig.Capture(); var p1 = rig.transform.position; var r1 = rig.transform.rotation;
            Select(trooper);
            yield return Press(FollowCamera.ToggleKey);
            yield return Real(1.5f);
            for (int i = 0; i < 8 && Unit.Live(trooper); i++) { world.Damage(trooper, 2000f, trooper.pos + dir * 15f, null); yield return null; }
            yield return null;
            bool held = follow.State == FollowCamera.Phase.Hold;
            float t0 = Time.realtimeSinceStartup, holdFor = -1f;
            while (follow.State == FollowCamera.Phase.Hold && Time.realtimeSinceStartup - t0 < 6f)
            {
                if (Time.realtimeSinceStartup - t0 > 1f && Time.realtimeSinceStartup - t0 < 1.05f) yield return Shot("tps_death_hold");
                yield return null;
            }
            holdFor = Time.realtimeSinceStartup - t0;
            yield return Real(2f);
            bool holdOk = held && Mathf.Abs(holdFor - 2.5f) < 0.3f && follow.LastEnd == "death" && follow.HeldBy == "event";
            Check($"D death: dying {!Unit.Live(trooper)}, held {held} for {holdFor:0.00} s (want 2.5), begun by '{follow.HeldBy}' (want event)", holdOk, s1, p1, r1, sc0, "death");

            // E: the fog at a third-person pitch, in the field (beyond the side's sight) and toward the map's edge.
            report = "running: fog shots";
            yield return Settle(at - dir * 25f);
            var s2 = rig.Capture(); var p2 = rig.transform.position; var r2 = rig.transform.rotation;
            Select(mauler);
            Move(mauler, at + dir * 40f);
            yield return Press(FollowCamera.ToggleKey);
            yield return Real(2.5f);
            Arm(mauler, "E Mauler", 1.5f, 14f);
            yield return Shot("tps_fog_field");
            var centre = new Vector2(world.MapSize, world.MapSize) * 0.5f;
            var edge = (at - centre).sqrMagnitude < 1f ? at + dir * 60f : at + (at - centre).normalized * 60f;
            Move(mauler, edge);
            yield return Real(5f);
            yield return Shot("tps_fog_edge");
            yield return Press(FollowCamera.ToggleKey);
            yield return Real(2f);
            Check("E fog shots, key out", true, s2, p2, r2, sc0, "key");

            // F: the walking cutscene: a fresh Trooper walks three legs, the Mauler beside him fires once at a point ahead.
            report = "running: cutscene";
            var walker = Put(UnitType.Trooper, team, at);
            yield return Wait(1f);
            yield return Settle(at - dir * 25f);
            var s3 = rig.Capture(); var p3 = rig.transform.position; var r3 = rig.transform.rotation;
            var route = new[] { at + dir * 8f, at + dir * 16f, at + dir * 24f };  // inside FindField's walkable span (-34..25)
            var wc = WalkCutscene.Play(pc, walker, Unit.Live(mauler) ? mauler : null, route, 1, at + dir * 34f + right * 4f);  // ~18 m from leg 2's point: rifle reach
            if (wc == null) { sb.AppendLine("F cutscene: Play refused: FAIL"); pass = false; }
            else
            {
                float w0 = Time.realtimeSinceStartup;
                bool shot = false;
                while (!wc.Finished && Time.realtimeSinceStartup - w0 < 150f)
                {
                    if (!shot && wc.report.Contains("firing")) { shot = true; yield return Real(0.6f); Arm(walker, "F walker firing", 1.5f, 10.5f); yield return Shot("tps_walk_fire"); }
                    yield return null;
                }
                string wr = wc.report;
                yield return Real(2f);
                bool okF = wc.Completed && wc.Shots > 0;
                Check($"F cutscene: '{wr}' in {Time.realtimeSinceStartup - w0:0} s real, completed {wc.Completed}, shots {wc.Shots}", okF, s3, p3, r3, sc0, "cutscene");
            }

            // G: a cutscene that cannot finish (its point lies in deep water: the walker stops at the shore) gives up and
            // hands the view back.
            report = "running: cutscene that gives up";
            Vector2 wet = default; bool found = false;
            for (int i = 0; i < 4000 && !found; i++)
            {
                var b = at + new Vector2(Mathf.Cos(i * 0.61f), Mathf.Sin(i * 0.61f)) * (20f + i * 0.05f);
                if (map.InBounds(b, 10f) && map.WaterDepth(b) > 1.5f) { wet = b; found = true; }
            }
            if (!found) sb.AppendLine("G give-up: no deep water within 220 m: skipped");
            else
            {
                var walker2 = Put(UnitType.Trooper, team, at);
                yield return Wait(1f);
                yield return Settle(at - dir * 25f);
                var s4 = rig.Capture(); var p4 = rig.transform.position; var r4 = rig.transform.rotation;
                var wc2 = WalkCutscene.Play(pc, walker2, null, new[] { wet });
                if (wc2 == null) { sb.AppendLine("G give-up: Play refused: FAIL"); pass = false; }
                else
                {
                    float w0 = Time.realtimeSinceStartup;
                    while (!wc2.Finished && Time.realtimeSinceStartup - w0 < 150f) yield return null;
                    string wr = wc2.report;
                    yield return Real(2f);
                    bool okG = wc2.Finished && !wc2.Completed && wr.StartsWith("ended");
                    Check($"G give-up: '{wr}' in {Time.realtimeSinceStartup - w0:0} s real ({(wet - at).magnitude:0} m off)", okG, s4, p4, r4, sc0, "cutscene");
                }
            }

            sb.AppendLine($"key presses lost to the real keyboard and pressed again: {lostPresses}");
            report = (pass ? "PASS" : "FAIL") + "\n" + sb;
            Cleanup();
        }

        void Check(string what, bool extra, RTSCamera.Shot s, Vector3 p, Quaternion r, bool scripted, string end)
        {
            var c = rig.Capture();
            float df = (c.focus - s.focus).magnitude, dy = Mathf.Abs(Mathf.DeltaAngle(c.yaw, s.yaw)), dd = Mathf.Abs(c.distance - s.distance);
            float dp = (rig.transform.position - p).magnitude, dr = Quaternion.Angle(rig.transform.rotation, r);
            bool ok = extra && df < 0.5f && dy < 1f && dd < 0.5f && dp < 0.5f && dr < 1f && rig.scripted == scripted && !rig.external
                      && follow.State == FollowCamera.Phase.Off && follow.LastEnd == end;
            sb.AppendLine($"{what}; back: focus {df:0.00} m, yaw {dy:0.00} deg, zoom {dd:0.00}, pose {dp:0.00} m / {dr:0.00} deg, scripted {rig.scripted}, writing {!rig.external}, state {follow.State}, end '{follow.LastEnd}': {(ok ? "ok" : "FAIL")}");
            pass &= ok;
        }

        void Check1(string what, bool ok) { sb.AppendLine($"{what}: {(ok ? "ok" : "FAIL")}"); pass &= ok; }

        void Arm(Unit u, string what, float min, float max)
        {
            if (!Unit.Live(u) || u.view == null) { sb.AppendLine($"{what}: arm not measured (unit gone): FAIL"); pass = false; return; }
            var cam = rig.transform.position;
            float arm = (cam - u.view.transform.position).magnitude;
            float over = cam.y - map.HeightAt(new Vector2(cam.x, cam.z));
            float pitch = rig.transform.eulerAngles.x; if (pitch > 180f) pitch -= 360f;
            var cam3 = rig.cam != null ? rig.cam : Camera.main;
            float sy = cam3 != null ? cam3.WorldToViewportPoint(u.view.transform.position + Vector3.up).y : -1f;
            bool ok = arm >= min && arm <= max && over > 0.3f && sy > 0.25f && sy < 0.5f;
            sb.AppendLine($"{what}: arm {arm:0.0} m (want {min}-{max}), {over:0.0} m over the ground, pitch {pitch:0.0} deg, unit at {sy:0.00} of the screen's height (want 0.25-0.5): {(ok ? "ok" : "FAIL")}");
            pass &= ok;
        }

        bool LabelShown()
        {
            var doc = FindAnyObjectByType<UIDocument>();
            var l = doc != null ? UQueryExtensions.Q<Label>(doc.rootVisualElement, "followBetaLabel") : null;
            return l != null && l.resolvedStyle.display == DisplayStyle.Flex && !string.IsNullOrEmpty(l.text);
        }

        void Select(Unit u) { pc.Selection.Clear(); pc.Selection.Add(u); }

        void Move(Unit u, Vector2 p) => world.CmdMove(new[] { u }, p, false);

        /// <summary>A known RTS view, eased in, so the pose before is a resting one.</summary>
        IEnumerator Settle(Vector2 focus)
        {
            rig.Snap(focus, 30f, 80f);
            yield return Real(2f);
        }

        /// <summary>Presses k on the virtual keyboard. Every press here changes the view's state; one that did not was
        /// lost to the real keyboard (someone typing makes it current again) and is pressed again, at most 5 times.</summary>
        IEnumerator Press(Key k)
        {
            var before = follow.State;
            for (int tries = 0; tries < 6; tries++)
            {
                if (tries > 0) lostPresses++;
                Current(); InputSystem.QueueStateEvent(vk, new KeyboardState(k));
                yield return null; Current();
                yield return null; Current();
                InputSystem.QueueStateEvent(vk, new KeyboardState());
                yield return null; Current();
                yield return null;
                if (follow.State != before) yield break;
            }
        }
        int lostPresses;

        IEnumerator Real(float s)
        {
            float until = Time.realtimeSinceStartup + s;
            while (Time.realtimeSinceStartup < until) { Current(); yield return null; }
        }

        IEnumerator Shot(string name)
        {
            System.IO.Directory.CreateDirectory("Temp");
            ScreenCapture.CaptureScreenshot($"Temp/{name}.png");
            yield return null;
            yield return null;
            sb.AppendLine($"shot Temp/{name}.png");
        }

        void Current() { if (vk != null) vk.MakeCurrent(); if (vm != null) vm.MakeCurrent(); }

        void Cleanup()
        {
            if (follow != null && follow.Active) follow.End("trial");
            if (vk != null) { InputSystem.RemoveDevice(vk); vk = null; }
            if (vm != null) { InputSystem.RemoveDevice(vm); vm = null; }
            if (savedSettings) { InputSystem.settings.editorInputBehaviorInPlayMode = savedBehaviour; savedSettings = false; }
            ClearSpawned();
            ReleaseStatics();
        }

        protected override void OnDestroy()
        {
            Cleanup();
            base.OnDestroy();
        }
    }
}
