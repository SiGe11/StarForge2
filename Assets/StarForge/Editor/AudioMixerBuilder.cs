// AudioMixerBuilder.cs — makes Resources/Audio/SF_Mixer.mixer, the buses AudioDirector.Mix.cs plays into.
//
// Unity has no public way to make a mixer: the Audio Mixer window's own classes (UnityEditor.Audio) are
// reached by reflection, every name checked, so an engine upgrade that moves them stops here with the name it
// could not find. The game itself reads the asset through the public AudioMixer alone.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

namespace StarForge.EditorTools
{
    public static class AudioMixerBuilder
    {
        public const string Path = "Assets/StarForge/Resources/Audio/SF_Mixer.mixer";
        public static readonly string[] Groups = { "Music", "Ambience", "Effects", "Interface", "Voices", "Liturgy" };

        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        static readonly Assembly Ed = typeof(UnityEditor.Editor).Assembly;
        static Type T(string name) => Ed.GetType("UnityEditor.Audio." + name) ?? throw new InvalidOperationException($"UnityEditor.Audio.{name} is gone: the mixer cannot be built on this engine");

        static object Call(object on, string method, params object[] args) => Find(on.GetType(), method, args.Length).Invoke(on, args);
        static object CallStatic(Type t, string method, params object[] args) => Find(t, method, args.Length).Invoke(null, args);
        static MethodInfo Find(Type t, string method, int args) =>
            t.GetMethods(All).FirstOrDefault(m => m.Name == method && m.GetParameters().Length == args) ?? throw new MissingMethodException(t.Name, method);
        static object Get(object on, string prop) => (on.GetType().GetProperty(prop, All) ?? throw new MissingMemberException(on.GetType().Name, prop)).GetValue(on);
        static void Set(object on, string prop, object value) => (on.GetType().GetProperty(prop, All) ?? throw new MissingMemberException(on.GetType().Name, prop)).SetValue(on, value);

        /// <summary>An effect and its settings, by the names the Audio Mixer window shows.</summary>
        public sealed class Fx
        {
            public string name;
            public (string param, float value)[] set;
            public Fx(string name, params (string, float)[] set) { this.name = name; this.set = set; }
        }

        /// <summary>The Master's limiter: the highest threshold that let nothing over full scale (four structures going
        /// up at once peak at 0.94; at -4 dB 1.04). Lower, it flattens a Mech's death into the fight around it.</summary>
        public static Fx[] Limiter => new[]
        {
            new Fx("Duck Volume", ("Threshold", -5f), ("Ratio", 10f), ("Attack Time", 0f), ("Release Time", 0.15f), ("Make-up Gain", 0f), ("Knee", 0f), ("Sidechain Mix", 0f)),
        };

        [MenuItem("StarForge/Build/Audio Mixer")]
        public static void BuildMenu() => Debug.Log(Build());
        public static string Build() => Make(Path, Limiter);

        /// <summary>Builds beside the asset and takes over its file, so the .meta (its GUID) stays.</summary>
        public static string Make(string path, Fx[] master)
        {
            // A build that breaks off leaves nothing half-made in Resources, where the player would take it along.
            string made = File.Exists(path) ? path.Replace(".mixer", "_new.mixer") : path;
            try { return MakeAt(path, master); }
            catch { AssetDatabase.DeleteAsset(made); throw; }
        }
        static string MakeAt(string path, Fx[] master)
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            bool had = File.Exists(path);
            string work = had ? path.Replace(".mixer", "_new.mixer") : path;
            if (had) AssetDatabase.DeleteAsset(work);
            else AssetDatabase.Refresh();
            var mixer = (AudioMixer)CallStatic(T("AudioMixerController"), "CreateMixerControllerAtPath", work);
            object root = Get(mixer, "masterGroup"), snapshot = Get(mixer, "TargetSnapshot") ?? ((Array)Get(mixer, "snapshots")).GetValue(0);
            var exposed = new System.Collections.Generic.List<(object guid, string name)>();
            foreach (var g in Groups)
            {
                var group = Call(mixer, "CreateNewGroup", g, false);
                Call(mixer, "AddChildToParent", group, root);
                exposed.Add((Call(group, "GetGUIDForVolume"), g + "Volume"));
                if (g == "Effects")
                {
                    var low = AddEffect(mixer, snapshot, group, new Fx("Lowpass Simple", ("Cutoff freq", 22000f)));
                    exposed.Add((Call(low, "GetGUIDForParameter", "Cutoff freq"), "EffectsCutoff"));
                }
            }
            foreach (var f in master) AddEffect(mixer, snapshot, root, f);

            var et = T("ExposedAudioParameter");
            var arr = Array.CreateInstance(et, exposed.Count);
            for (int i = 0; i < exposed.Count; i++)
            {
                object p = Activator.CreateInstance(et);
                (et.GetField("guid", All) ?? throw new MissingFieldException(et.Name, "guid")).SetValue(p, exposed[i].guid);
                (et.GetField("name", All) ?? throw new MissingFieldException(et.Name, "name")).SetValue(p, exposed[i].name);
                arr.SetValue(p, i);
            }
            Set(mixer, "exposedParameters", arr);
            Call(mixer, "SanitizeGroupViews");   // the window's own list of what it shows: a new mixer has none
            Call(mixer, "OnSubAssetChanged");
            EditorUtility.SetDirty(mixer);
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(work)) EditorUtility.SetDirty(o);
            AssetDatabase.SaveAssetIfDirty(mixer);
            if (had)
            {
                string text = File.ReadAllText(work).Replace("m_Name: " + System.IO.Path.GetFileNameWithoutExtension(work), "m_Name: " + System.IO.Path.GetFileNameWithoutExtension(path));
                AssetDatabase.DeleteAsset(work);
                File.WriteAllText(path, text);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            return "mixer built: " + State(path);
        }

        static object AddEffect(AudioMixer mixer, object snapshot, object group, Fx fx)
        {
            var names = ((IEnumerable)CallStatic(T("MixerEffectDefinitions"), "GetEffectList")).Cast<string>().ToArray();
            if (!names.Contains(fx.name)) throw new InvalidOperationException($"no mixer effect \"{fx.name}\": {string.Join(", ", names)}");
            var e = Activator.CreateInstance(T("AudioMixerEffectController"), fx.name);
            AssetDatabase.AddObjectToAsset((Object)e, mixer);
            ((Object)e).hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
            Call(e, "PreallocateGUIDs");
            int at = ((Array)Get(group, "effects")).Length;   // after the group's own Attenuation
            Call(group, "InsertEffect", e, at);
            var defs = (Array)CallStatic(T("MixerEffectDefinitions"), "GetEffectParameters", fx.name);
            foreach (var (param, value) in fx.set)
            {
                object def = defs.Cast<object>().FirstOrDefault(d => (string)Field(d, "name") == param) ??
                             throw new InvalidOperationException($"{fx.name} has no \"{param}\": {string.Join(", ", defs.Cast<object>().Select(d => Field(d, "name")))}");
                float lo = Convert.ToSingle(Field(def, "minRange")), hi = Convert.ToSingle(Field(def, "maxRange"));
                if (value < lo || value > hi) throw new InvalidOperationException($"{fx.name} {param} {value} outside {lo}..{hi}");
                Call(e, "SetValueForParameter", mixer, snapshot, param, value);
            }
            return e;
        }

        static object Field(object on, string name) => (on.GetType().GetField(name, All) ?? throw new MissingFieldException(on.GetType().Name, name)).GetValue(on);

        /// <summary>Every built-in effect this engine offers with its settings and their ranges.</summary>
        public static string Effects()
        {
            var sb = new StringBuilder();
            foreach (string n in (IEnumerable)CallStatic(T("MixerEffectDefinitions"), "GetEffectList"))
            {
                sb.Append($"  {n}:");
                foreach (var d in (Array)CallStatic(T("MixerEffectDefinitions"), "GetEffectParameters", n))
                    sb.Append($" [{Field(d, "name")} {Field(d, "minRange")}..{Field(d, "maxRange")} = {Field(d, "defaultValue")} {Field(d, "units")}]");
                sb.AppendLine();
            }
            return sb.ToString();
        }

        /// <summary>The saved mixer as it stands: groups, each one's effects, and what the game can set.</summary>
        public static string State() => State(Path);
        static string State(string path)
        {
            var m = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
            if (m == null) return $"no mixer at {path}";
            var sb = new StringBuilder(path + "\n");
            object snap = Get(m, "TargetSnapshot") ?? ((Array)Get(m, "snapshots")).GetValue(0);
            foreach (var g in m.FindMatchingGroups(string.Empty))
            {
                sb.Append($"  {g.name} {Call(g, "GetValueForVolume", m, snap):0.0} dB:");
                foreach (var e in (Array)Get(g, "effects"))
                {
                    string n = (string)Get(e, "effectName");
                    sb.Append($" {n}");
                    foreach (var d in (Array)CallStatic(T("MixerEffectDefinitions"), "GetEffectParameters", n))
                        sb.Append($" {Field(d, "name")}={Call(e, "GetValueForParameter", m, snap, Field(d, "name")):0.##}");
                }
                sb.AppendLine();
            }
            sb.Append("  exposed:");
            foreach (var p in (Array)Get(m, "exposedParameters")) sb.Append(" " + Field(p, "name"));
            return sb.ToString();
        }
    }
}
