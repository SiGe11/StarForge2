// CampaignText.cs -- all the campaign's words, in one keyed table apart from the code (docs/campaign/campaign-design.md,
// section 8.6): Resources/Campaign/campaign_text.txt.
//   key = text            a line; "\n" in it is a line break
//   key@red = text        the same line as one wing says it (blue, red, green, yellow); without one, the plain line
//   {slot}                filled by the caller: {count}, {house}
//   # ...                 a note; blank lines are free
// Keys: who.<speaker> a speaker's name; ui.* the panels' own words; m<id>.* a mission's (m01.brief, m01.obj.hold).
// A key that is missing shows as [key] and is counted, never thrown: CampaignTrials.Text asks for 0.
using System.Collections.Generic;
using System.Text;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace StarForge.Campaign
{
    [NoAutoStaticsCleanup]
    public static class CampaignText
    {
        public const string Resource = "Campaign/campaign_text";
        static readonly string[] WingSuffix = { "@blue", "@red", "@green", "@yellow" };   // World/Wings' order

        static Dictionary<string, string> table;
        /// <summary>Keys asked for and not found, since the table was read.</summary>
        public static readonly HashSet<string> Missing = new HashSet<string>();
        public static IReadOnlyDictionary<string, string> Table => table ??= Read();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reload() { table = null; Missing.Clear(); }

        static Dictionary<string, string> Read()
        {
            var asset = Resources.Load<TextAsset>(Resource);
            if (asset == null) { Debug.LogError("[StarForge] no campaign text table at Resources/" + Resource); return new Dictionary<string, string>(); }
            return Parse(asset.text, null);
        }

        /// <summary>The table's lines; what is wrong with it goes into <paramref name="faults"/>.</summary>
        public static Dictionary<string, string> Parse(string text, List<string> faults)
        {
            var t = new Dictionary<string, string>();
            int n = 0;
            foreach (var raw in (text ?? "").Split('\n'))
            {
                n++;
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                int eq = line.IndexOf('=');
                string key = eq > 0 ? line.Substring(0, eq).Trim() : "", value = eq > 0 ? line.Substring(eq + 1).Trim() : "";
                if (key.Length == 0 || value.Length == 0 || key.IndexOf(' ') >= 0) { faults?.Add($"line {n}: not \"key = text\""); continue; }
                int at = key.IndexOf('@');
                if (at >= 0 && System.Array.IndexOf(WingSuffix, key.Substring(at)) < 0) faults?.Add($"line {n}: no such wing in {key}");
                if (t.ContainsKey(key)) { faults?.Add($"line {n}: {key} is there twice"); continue; }
                t[key] = value.Replace("\\n", "\n");
            }
            return t;
        }

        /// <summary>Trials: lines laid over the table until the next Reload.</summary>
        public static void Overlay(string text)
        {
            var t = table ??= Read();
            foreach (var kv in Parse(text, null)) t[kv.Key] = kv.Value;
        }

        public static bool Has(string key) => Table.ContainsKey(key);

        /// <summary>A line, as <paramref name="wing"/> says it if that wing has its own (-1: the plain one), its slots filled.</summary>
        public static string Get(string key, int wing = -1, params (string slot, object value)[] slots)
        {
            string s = null;
            if (wing >= 0 && wing < WingSuffix.Length) Table.TryGetValue(key + WingSuffix[wing], out s);
            if (s == null && !Table.TryGetValue(key, out s))
            {
                if (Missing.Add(key)) Debug.LogWarning("[StarForge] campaign text missing: " + key);
                return "[" + key + "]";
            }
            if (slots == null || slots.Length == 0 || s.IndexOf('{') < 0) return s;
            var sb = new StringBuilder(s);
            foreach (var (slot, value) in slots) sb.Replace("{" + slot + "}", System.Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture));
            return sb.ToString();
        }
    }
}
