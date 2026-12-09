// CameraKeyTrials.cs — backlog 38: WASD panning stopped in the windowed player after a
// Cmd+Tab (a modifier left "pressed", which blocks WASD in RTSCamera). Drives a virtual
// keyboard of its own (Keyboard.current is made it every frame, so the real one typing
// does not override it) and calls the camera's focus handler directly. A wiring check: it
// proves the handler clears a stuck modifier in the Input System's state, not the player's
// focus path (the Input System's focus event, re-enable sync, the macOS backend).
//   Tools/editor.sh call StarForge.EditorTools.CameraKeyTrials.Run
//   Tools/editor.sh wait StarForge.EditorTools.CameraKeyTrials.RunReport
using System.Collections;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using StarForge.View;

namespace StarForge.EditorTools
{
    public static class CameraKeyTrials
    {
        /// <summary>Targets: control W alone pans > 10 m; Cmd held + W pans 0 (the gate); stuck Cmd, focus
        /// out and in, then a Cmd+W event still carrying the stale Cmd: pans > 10 m (0 before the fix);
        /// the trial keyboard's Cmd reads released right after the focus change; a fresh Cmd press after it
        /// blocks W again (0 m). Also prints the real keyboard's canRunInBackground as the Editor
        /// backend reports it.</summary>
        public static string Run()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<CameraKeyTrial>();
            if (old != null) Object.Destroy(old.gameObject);
            new GameObject("CameraKeyTrial").AddComponent<CameraKeyTrial>();
            return "staging; call CameraKeyTrials.RunReport in about 15 s";
        }

        public static string RunReport()
        {
            var r = Object.FindAnyObjectByType<CameraKeyTrial>();
            return r == null ? "no trial running" : r.report;
        }
    }

    /// <summary>CameraKeyTrials.Run (not named after its file: Editor/CLAUDE.md).</summary>
    public sealed class CameraKeyTrial : BugTrial
    {
        Keyboard vk, prevKb;
        Mouse vm, prevMouse;
        RTSCamera rig;
        bool savedScripted, savedLocked, savedSettings;
        InputSettings.EditorInputBehaviorInPlayMode savedBehaviour;
        int frames, notCurrent;

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            // The title's battle runs a world too: the menu's camera tools must be off, so play a real match.
            var boot = StarForge.Game.GameBootstrap.Instance;
            string stateAtStart = boot != null ? boot.State.ToString() : "no bootstrap";
            if (boot != null && boot.State == StarForge.Game.MatchState.Menu)
            {
                boot.StartMatch();
                float until = Time.realtimeSinceStartup + 10f;
                while (boot.State != StarForge.Game.MatchState.Playing && Time.realtimeSinceStartup < until) yield return null;
                yield return new WaitForSecondsRealtime(1f);
            }
            rig = FindAnyObjectByType<RTSCamera>();
            if (rig == null) { report = "no RTSCamera"; yield break; }
            var sb = new StringBuilder();
            var real = Keyboard.current;

            savedScripted = rig.scripted; savedLocked = rig.inputLocked;
            rig.scripted = false; rig.inputLocked = false;
            // Keyboard events reach the player update only with the Game view focused unless told otherwise.
            savedBehaviour = InputSystem.settings.editorInputBehaviorInPlayMode; savedSettings = true;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            // Read after the switch: under the default Game-view-focus behaviour the Editor reports false for any keyboard.
            sb.AppendLine($"real keyboard: {(real == null ? "none" : real.layout)} canRunInBackground {real?.canRunInBackground} (the Editor backend's; the player's is unchecked); runInBackground {Application.runInBackground}; backgroundBehavior {InputSystem.settings.backgroundBehavior}");
            prevKb = real;
            vk = InputSystem.AddDevice<Keyboard>("SFTrialKeyboard");
            // The real pointer edge-scrolls while the Editor has focus: a still mouse at the centre instead.
            prevMouse = Mouse.current;
            vm = InputSystem.AddDevice<Mouse>("SFTrialMouse");
            InputSystem.QueueStateEvent(vm, new MouseState { position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) });
            var focus = typeof(RTSCamera).GetMethod("OnApplicationFocus", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            var held = typeof(RTSCamera).GetProperty("ModifierHeld");
            sb.AppendLine($"focus handler: {(focus != null ? "present" : "none (pre-fix)")}");

            sb.AppendLine($"state: {stateAtStart} -> {boot?.State}, inputLocked was {savedLocked}, scripted was {savedScripted}");
            report = "running: control";
            float idle = 0f;
            yield return Hold(new KeyboardState(), v => idle = v);
            sb.AppendLine($"idle (no key): {idle:0.0} m (want 0)");
            float a = 0f;
            yield return Hold(new KeyboardState(Key.W), v => a = v);
            sb.AppendLine($"control W alone: {a:0.0} m (want > 10)");

            yield return Hold(new KeyboardState(), null);
            float b = 0f;
            yield return Hold(new KeyboardState(Key.LeftCommand, Key.W), v => b = v);
            sb.AppendLine($"Cmd held + W: {b:0.0} m (want 0)");

            // Stuck: Cmd goes down, focus leaves and comes back with no key-up in between.
            report = "running: stuck Cmd";
            yield return Hold(new KeyboardState(), null);
            InputSystem.QueueStateEvent(vk, new KeyboardState(Key.LeftCommand));
            yield return Frames(3);
            bool cmdBefore = vk.leftCommandKey.isPressed;
            focus?.Invoke(rig, new object[] { false });
            yield return Frames(3);
            focus?.Invoke(rig, new object[] { true });
            bool cmdAfterFocus = vk.leftCommandKey.isPressed;
            yield return Frames(2);
            object heldNow = held?.GetValue(rig);
            // W goes down with the device's current keys, leaving the Cmd bit as it is (a full-state event would clear
            // the stuck Cmd fix or no fix).
            float c = 0f;
            yield return HoldDelta(v => c = v);
            sb.AppendLine($"stuck Cmd: down before focus {cmdBefore}, after focus out/in {cmdAfterFocus} (want False), ModifierHeld {heldNow?.ToString() ?? "n/a"}");
            sb.AppendLine($"stuck Cmd + focus out/in, then W (device keys + W; keys read {deltaKeys}): {c:0.0} m (want > 10; 0 = the bug)");

            // A real Cmd press after the focus change blocks W again.
            yield return Hold(new KeyboardState(), null);
            float d = 0f;
            yield return Hold(new KeyboardState(Key.LeftCommand, Key.W), v => d = v);
            sb.AppendLine($"fresh Cmd + W after it: {d:0.0} m (want 0)");
            yield return Hold(new KeyboardState(), null);

            sb.AppendLine($"frames the trial keyboard or mouse was not current: {notCurrent} of {frames}");
            bool pass = idle < 0.5f && a > 10f && b < 0.5f && c > 10f && !cmdAfterFocus && d < 0.5f && focus != null;
            report = (pass ? "PASS" : "FAIL") + "\n" + sb;
            Cleanup();
        }

        IEnumerator Frames(int n)
        {
            for (int i = 0; i < n; i++) { Current(); yield return null; Tick(); }
        }

        void Current() { vk.MakeCurrent(); vm.MakeCurrent(); }

        void Tick() { frames++; if (Keyboard.current != vk || Mouse.current != vm) notCurrent++; }

        /// <summary>Puts the camera at the map centre, sets the keyboard to the state, waits 0.5 s of real
        /// time and reports how far the camera's goal moved.</summary>
        IEnumerator Hold(KeyboardState state, System.Action<float> moved)
        {
            Vector2 centre = new Vector2(map.mapSize, map.mapSize) * 0.5f;
            rig.JumpTo(centre);
            Current();
            InputSystem.QueueStateEvent(vk, state);
            yield return Frames(2);
            Vector2 start = rig.Capture().focus;
            float until = Time.realtimeSinceStartup + 0.5f;
            while (Time.realtimeSinceStartup < until) { Current(); yield return null; Tick(); }
            moved?.Invoke(Vector2.Distance(start, rig.Capture().focus));
        }

        /// <summary>As Hold, but W goes down with every key the device holds now (Cmd's state untouched), no reset of
        /// the camera's keyboard state first.</summary>
        IEnumerator HoldDelta(System.Action<float> moved)
        {
            Vector2 centre = new Vector2(map.mapSize, map.mapSize) * 0.5f;
            rig.JumpTo(centre);
            Current();
            // Every key as the device holds it now (a stuck Cmd stays), plus W: a delta event cannot write a
            // bitfield key.
            var st = new KeyboardState();
            foreach (var kc in vk.allKeys) if (kc.isPressed) st.Set(kc.keyCode, true);
            st.Set(Key.W, true);
            InputSystem.QueueStateEvent(vk, st);
            yield return Frames(2);
            string keys = $"W {vk.wKey.isPressed}, Cmd {vk.leftCommandKey.isPressed}";
            Vector2 start = rig.Capture().focus;
            float until = Time.realtimeSinceStartup + 0.5f;
            while (Time.realtimeSinceStartup < until) { Current(); yield return null; Tick(); }
            deltaKeys = keys;
            moved?.Invoke(Vector2.Distance(start, rig.Capture().focus));
        }

        string deltaKeys = "";

        void Cleanup()
        {
            if (vk != null && vk.added) InputSystem.RemoveDevice(vk);
            vk = null;
            if (vm != null && vm.added) InputSystem.RemoveDevice(vm);
            vm = null;
            if (prevKb != null && prevKb.added) prevKb.MakeCurrent();
            if (prevMouse != null && prevMouse.added) prevMouse.MakeCurrent();
            if (savedSettings) { InputSystem.settings.editorInputBehaviorInPlayMode = savedBehaviour; savedSettings = false; }
            if (rig != null) { rig.scripted = savedScripted; rig.inputLocked = savedLocked; rig = null; }
        }

        protected override void OnDestroy() { base.OnDestroy(); Cleanup(); }
    }
}
