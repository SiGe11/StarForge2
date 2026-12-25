// LabRunner.cs — an Editor trial in a player with no window, so that it needs neither the Editor nor the screen:
//
//     Quenchstone -batchmode -sflab <Type.Method> -sflabdir <folder> -sflabout <abs file> [-sflabreport <Type.Method>]
//                 [-sflabuntil <regex>] [-sflabfast] [-sflabbare]
//
// The file gets the exit code, then what was said; <file>.now how far it is. Without -sflabreport the report is the method
// the first answer names, else <Method>Report or the type's Report. -sflabfast: every frame counts as 1/60 s however soon
// it is done, so a trial is over in a fraction of its time (one that times something by the real clock must not use it).
// -sflabbare: the display parts and the cameras are off, as in an evaluation (Undrawn.cs), for a trial that reads only rules.
// The folder holds the trials as the Editor compiles them (Assembly-CSharp-Editor.dll) and a stand-in for the few Editor
// calls they make (Tools/lab/EditorStandIn.cs); a trial that needs more of the Editor ends with exit 3 and says of what.
// The method is called once the match scene is up, as `editor.sh play` + `call`; then its report every half second until it
// no longer reads as running, as `editor.sh wait`. A player of its own (BuildMac.BuildLab: nothing stripped out of the
// engine, since the trials call what the game does not), started by Tools/lab.py with its own home folder.
#if !QUENCHSTONE_RELEASE && ENABLE_MONO
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using StarForge.World;

namespace StarForge.Game
{
    [DefaultExecutionOrder(32000)]   // draws last, as the engine would
    sealed class LabRunner : MonoBehaviour
    {
        // editor.sh's own (its `wait`): keep the two alike.
        static readonly Regex Busy = new Regex(@"^(staging|running|looking|starting|shooting|watching|waiting)|^fight [0-9]+:|^[0-9]+ chars so far$|^map [0-9]+(: loading)?$", RegexOptions.Multiline);
        static readonly Regex None = new Regex(@"^(not playing|not running|none|no trial running|no .*running|no .*run yet)$");
        // Progress in words of a trial's own, and a first answer that is no start.
        static readonly Regex Going = new Regex(@"\bso far\b|\b\d+ ?s left\b|^measuring", RegexOptions.Multiline);
        static readonly Regex Refused = new Regex(@"^(error|refused|needs|not|no|none)\b|needs a fresh play|from the menu|already running", RegexOptions.IgnoreCase);
        const int Width = 1280, Height = 800, Fps = 60;
        // Looks at the report, two a second, that must read the same before it is taken for the last (without -sflabuntil): looks,
        // not seconds, since a pause or a hitch lets the clock run on. A trial its table does not know (-sflabknown) may stand still in
        // a progress text of its own ("felling", "5/24 buildings"): it is watched for longer, and with its object still alive never passes.
        const int Still = 6, StillUnknown = 40;
        static readonly Regex Editors = new Regex(@"^(TypeLoad|Missing\w+|FileNotFound)Exception.*UnityEditor");

        string run, report, until, folder, outPath, last;
        readonly StringBuilder said = new StringBuilder();
        Assembly trials;
        Action pump;
        RenderTexture target;
        int errors, pictures, same;
        float next;
        bool started, fast, bare, known, editors;
        GameWorld shown;      // the world whose scene was last seen: a restarted match brings its display parts anew
        int bareAt = -1, bareParts;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Wanted()
        {
            if (Application.isEditor || Array.IndexOf(DevFlags.Args, "-sflab") < 0) return;
            var go = new GameObject("Lab");
            DontDestroyOnLoad(go);
            go.AddComponent<LabRunner>();
        }

        void Awake()
        {
            var args = DevFlags.Args;
            string Value(string flag) { int i = Array.IndexOf(args, flag); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
            run = Value("-sflab"); report = Value("-sflabreport"); until = Value("-sflabuntil"); folder = Value("-sflabdir"); outPath = Value("-sflabout"); bare = Array.IndexOf(args, "-sflabbare") >= 0; fast = Array.IndexOf(args, "-sflabfast") >= 0; known = Array.IndexOf(args, "-sflabknown") >= 0;
            Application.logMessageReceived += Heard;
            QualitySettings.vSyncCount = 0;
            // Its batches are brought up to date after the engine's own drawing, which no window means none of: a trial that
            // restarted the match crashed the player in them (BatchRendererGroup, 2026-12-25).
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) urp.gpuResidentDrawerMode = GPUResidentDrawerMode.Disabled;
            target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { name = "Lab" };
            try
            {
                // The trials name the Editor's assembly; whatever else they name lies beside them or is the game's.
                AppDomain.CurrentDomain.AssemblyResolve += (_, a) =>
                {
                    string p = Path.Combine(folder, new AssemblyName(a.Name).Name + ".dll");
                    return File.Exists(p) ? Assembly.LoadFrom(p) : null;
                };
                var standIn = Assembly.LoadFrom(Path.Combine(folder, "UnityEditor.CoreModule.dll"));
                pump = (Action)Delegate.CreateDelegate(typeof(Action), standIn.GetType("UnityEditor.EditorApplication").GetMethod("Pump"));
                trials = Assembly.LoadFrom(Path.Combine(folder, "Assembly-CSharp-Editor.dll"));
            }
            catch (Exception e) { End(2, "the trials did not load: " + e); }
        }

        void Update()
        {
            int cap = Time.captureDeltaTime > 0f ? -1 : Fps;   // no cap on a pinned step (its trial's or -sflabfast); the game sets its own at a scene's start
            if (Application.targetFrameRate != cap) Application.targetFrameRate = cap;
            pump?.Invoke();
            if (bare) Strip();
            if (!started)
            {
                if (Time.frameCount < 5 || GameBootstrap.Instance == null || GameWorld.Instance == null || MapInfo.Instance == null) return;
                started = true;
                if (fast) Time.captureDeltaTime = 1f / Fps;
                string r = Call(run);
                if (r == null) return;
                said.AppendLine(r);
                string answer = r.Split('\n')[0].Trim();
                if (None.IsMatch(answer) || Refused.IsMatch(answer) || answer.StartsWith("INCOMPLETE", StringComparison.Ordinal)) { End(1, "it did not start"); return; }
                // Something of the trials' own at work in the scene, whatever the answer says.
                var works = Works();
                bool runs = works.Length > 0 || Busy.IsMatch(r) || r.StartsWith("started", StringComparison.Ordinal) || r.Contains(" running;");
                report ??= Reporter(r, runs);
                if (report == null && runs) { End(2, $"it runs on ({string.Join(", ", works)}) and no report was found for it: name its report method"); return; }
                if (report == null) { End(errors > 0 ? 1 : 0, errors > 0 ? $"{errors} exception(s) in the log" : null); return; }
                next = Time.realtimeSinceStartup + 1f;
                return;
            }
            if (report == null || Time.realtimeSinceStartup < next) return;
            next = Time.realtimeSinceStartup + 0.5f;
            int before = errors;
            string now = Call(report);
            if (now == null) return;
            File.WriteAllText(outPath + ".now", $"{Time.realtimeSinceStartup:0} s, frame {Time.frameCount}, game time {Time.time:0} at {Time.timeScale:0.#}x: {now}\n");
            string head = now.Split('\n')[0].Trim();
            // A trial whose coroutine threw reads "staging" for ever.
            if (errors > 0 && before > 0) End(editors ? 3 : 1, now + $"\n{errors} exception(s) in the log while it ran" + (editors ? ": it needs the Editor" : ""));
            else if (None.IsMatch(head) || head.StartsWith("INCOMPLETE", StringComparison.Ordinal)) End(1, now);
            else if (until != null) { if (Regex.IsMatch(now, until, RegexOptions.Multiline)) End(0, now); }
            else if (Busy.IsMatch(now) || Going.IsMatch(now) || now != last) { last = now; same = 0; }
            else if (++same >= (known ? Still : StillUnknown))
            {
                var works = known ? Array.Empty<string>() : Works();
                if (works.Length == 0) End(0, now);
                else End(4, now + $"\nIt has read so for {StillUnknown / 2} s with {string.Join(", ", works)} still there: its last word, or a step it stands at? Read it; then --until REGEX, or a row in Tools/lab/trials.txt.");
            }
        }

        /// <summary>The display parts off, some frames into every scene (one switched off before its Start never runs it).</summary>
        void Strip()
        {
            var w = GameWorld.Instance;
            if (w == null) return;
            if (w != shown) { shown = w; bareAt = Time.frameCount + 5; }
            if (bareAt < 0 || Time.frameCount < bareAt) return;
            bareAt = -1;
            bareParts = Undrawn.Apply();
        }

        /// <summary>The trials' own components in the scene.</summary>
        string[] Works() => FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => m.GetType().Assembly == trials).Select(m => m.GetType().Name).Distinct().ToArray();

        /// <summary>The scene is drawn, every second frame (a pinned step: every sixth), as the Editor's Game view would: what is culled, posed or read back
        /// by being seen stands still otherwise.</summary>
        void LateUpdate()
        {
            var cam = Camera.main;
            if (started && enabled && cam != null && Time.frameCount % (Time.captureDeltaTime > 0f ? 6 : 2) == 0) RenderPipeline.SubmitRenderRequest(cam, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
        }

        /// <summary>Who tells how the trial goes: the method its first answer names, else RunReport; else, when something
        /// runs, the report whose name begins as the trial's does (Duels, DuelReport), the type's Report; or null.</summary>
        string Reporter(string first, bool runs)
        {
            string type = run.Substring(0, run.LastIndexOf('.'));
            string by = Regex.Match(first, @"\b(?:call|wait) ((?:\w+\.)*\w*Report)\b").Groups[1].Value;
            if (by != "" && !by.Contains(".")) by = type + "." + by;
            if (by != "" && Find(by) != null) return by;
            if (Find(run + "Report") != null) return run + "Report";
            if (!runs) return null;
            string method = run.Substring(type.Length + 1);
            by = TypeOf(type)?.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static).Select(m => m.Name)
                .Where(n => n.Length > 6 && n.EndsWith("Report", StringComparison.Ordinal) && method.StartsWith(n.Substring(0, n.Length - 6), StringComparison.Ordinal) && Find(type + "." + n) != null)
                .OrderByDescending(n => n.Length).FirstOrDefault() ?? "Report";
            return Find(type + "." + by) != null ? type + "." + by : null;
        }

        /// <summary>All the trials' types but those built on the Editor's own (null there).</summary>
        Type[] Types
        {
            get { try { return trials.GetTypes(); } catch (ReflectionTypeLoadException e) { return e.Types; } }
        }

        static readonly Assembly game = typeof(LabRunner).Assembly;

        Type TypeOf(string name) => trials.GetType(name) ?? game.GetType(name) ?? Types.FirstOrDefault(x => x != null && x.Name == name) ?? game.GetTypes().FirstOrDefault(x => x.Name == name);

        MethodInfo Find(string name)
        {
            int dot = name.LastIndexOf('.');
            var m = TypeOf(dot > 0 ? name.Substring(0, dot) : "")?.GetMethod(name.Substring(dot + 1), BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, Type.EmptyTypes, null);
            return m == null || m.ContainsGenericParameters ? null : m;
        }

        /// <summary>A static method without arguments, by its full name or its type's own; null when the run has ended on it.</summary>
        string Call(string name)
        {
            try
            {
                var m = Find(name);
                if (m == null) { End(2, "no static method " + name + "()"); return null; }
                return m.Invoke(null, null)?.ToString() ?? "called " + name;
            }
            catch (Exception e)
            {
                var why = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
                while (why is TypeInitializationException && why.InnerException != null) why = why.InnerException;
                End(NeedsEditor(why) ? 3 : 1, (NeedsEditor(why) ? name + " needs the Editor: " : name + ": ") + why);
                return null;
            }
        }

        /// <summary>Something of the Editor's is missing here; anything else missing is a trial built against other rules than this player's.</summary>
        static bool NeedsEditor(Exception e) => e is TypeLoadException t && (t.TypeName + t.Message).Contains("UnityEditor") || e is MissingMemberException && e.Message.Contains("UnityEditor")
            || e is FileNotFoundException f && f.FileName != null && f.FileName.StartsWith("UnityEditor", StringComparison.Ordinal);

        void Heard(string text, string stack, LogType kind)
        {
            if (kind == LogType.Exception) { errors++; editors |= Editors.IsMatch(text); if (errors <= 3) said.AppendLine("[Exception] " + text + "\n" + stack.Split('\n')[0]); }
            else if (text.StartsWith("Failed to capture screen shot", StringComparison.Ordinal)) pictures++;
            else if (kind == LogType.Error && said.Length < 100000) said.AppendLine("[Error] " + text);
        }

        void End(int code, string last)
        {
            if (last != null) said.AppendLine(last);
            if (bare) said.AppendLine($"display parts off: {bareParts}");
            if (pictures > 0) said.AppendLine($"{pictures} picture(s) of the screen not taken, there is none here: for them run it in the Editor");
            File.WriteAllText(outPath + ".tmp", code + "\n" + said);
            File.Move(outPath + ".tmp", outPath);
            // Not Application.Quit: one player in some crashes while it is taken down, and macOS then shows him a window
            // about it. Nothing is to be saved: the run's home folder is its own.
            System.Diagnostics.Process.GetCurrentProcess().Kill();
        }
    }
}
#endif
