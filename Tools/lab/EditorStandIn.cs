// EditorStandIn.cs — what a trial calls of the Editor, for a trial that plays in a player (Tools/lab.py, LabRunner.cs).
// Compiled as UnityEditor.CoreModule.dll beside the trials, never into the game. Signatures are the Editor's own: the
// trials are the assembly the Editor compiled. Anything not here ends a trial with "needs the Editor" (exit 3), which is
// right for assets, imports and windows: add only what means the same in a player.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor
{
    public enum PlayModeStateChange { EnteredEditMode, ExitingEditMode, EnteredPlayMode, ExitingPlayMode }

    public static class EditorApplication
    {
        public delegate void CallbackFunction();
        public static CallbackFunction update, delayCall;
#pragma warning disable 67
        public static event Action<PlayModeStateChange> playModeStateChanged;
#pragma warning restore 67
        public static bool isPlaying { get => true; set { if (!value) Application.Quit(); } }
        public static bool isPlayingOrWillChangePlaymode => true;
        public static bool isPaused { get; set; }
        public static bool isCompiling => false;
        public static bool isUpdating => false;
        public static double timeSinceStartup => Time.realtimeSinceStartupAsDouble;
        public static void QueuePlayerLoopUpdate() { }
        public static void ExitPlaymode() => Application.Quit();

        /// <summary>LabRunner's, once a frame.</summary>
        public static void Pump()
        {
            var once = delayCall;
            delayCall = null;
            once?.Invoke();
            update?.Invoke();
        }
    }

    /// <summary>The run's own, gone with it.</summary>
    public static class SessionState
    {
        static readonly Dictionary<string, object> kept = new Dictionary<string, object>();
        static T Get<T>(string k, T d) => kept.TryGetValue(k, out var v) && v is T t ? t : d;
        public static bool GetBool(string key, bool defaultValue) => Get(key, defaultValue);
        public static int GetInt(string key, int defaultValue) => Get(key, defaultValue);
        public static float GetFloat(string key, float defaultValue) => Get(key, defaultValue);
        public static string GetString(string key, string defaultValue) => Get(key, defaultValue);
        public static void SetBool(string key, bool value) => kept[key] = value;
        public static void SetInt(string key, int value) => kept[key] = value;
        public static void SetFloat(string key, float value) => kept[key] = value;
        public static void SetString(string key, string value) => kept[key] = value;
        public static void EraseBool(string key) => kept.Remove(key);
        public static void EraseInt(string key) => kept.Remove(key);
        public static void EraseFloat(string key) => kept.Remove(key);
        public static void EraseString(string key) => kept.Remove(key);
    }

    /// <summary>The run's own too: no trial in a player reads or changes the Editor's preferences.</summary>
    public static class EditorPrefs
    {
        public static bool GetBool(string key, bool defaultValue) => SessionState.GetBool("prefs." + key, defaultValue);
        public static int GetInt(string key, int defaultValue) => SessionState.GetInt("prefs." + key, defaultValue);
        public static float GetFloat(string key, float defaultValue) => SessionState.GetFloat("prefs." + key, defaultValue);
        public static string GetString(string key, string defaultValue) => SessionState.GetString("prefs." + key, defaultValue);
        public static bool GetBool(string key) => GetBool(key, false);
        public static int GetInt(string key) => GetInt(key, 0);
        public static string GetString(string key) => GetString(key, "");
        public static void SetBool(string key, bool value) => SessionState.SetBool("prefs." + key, value);
        public static void SetInt(string key, int value) => SessionState.SetInt("prefs." + key, value);
        public static void SetFloat(string key, float value) => SessionState.SetFloat("prefs." + key, value);
        public static void SetString(string key, string value) => SessionState.SetString("prefs." + key, value);
        public static void DeleteKey(string key) => SessionState.EraseString("prefs." + key);
        public static bool HasKey(string key) => SessionState.GetString("prefs." + key, null) != null;
    }

    public static class EditorUtility
    {
        public static bool audioMasterMute { get; set; } = true;
        public static void SetDirty(UnityEngine.Object target) { }
    }

    public static class Selection
    {
        public static UnityEngine.Object activeObject { get; set; }
        public static GameObject activeGameObject { get; set; }
        public static UnityEngine.Object[] objects { get; set; } = Array.Empty<UnityEngine.Object>();
    }
}
