// Season.cs -- "A Season" (the user's design and card, 2026-12-08): nine engagements on one posting, on the player's
// wing against one wing across (so one officer, AI/AIMemory), the opposing staff's grade rising Recruit -> Veteran ->
// Commander by thirds, two areas of operations offered before each, night on the 3rd and 6th, the Night of the Quenching
// on the 7th, the run broken on the third defeat. Saved between engagements (persistentDataPath, one run at a time);
// a missing, truncated or garbage file starts fresh. An engagement deployed and never ended (quit, crash, the main
// menu) counts as lost the next time the file is read: a season's field is fought once.
// Menu side: UI/MenuController (Operation setup in season mode). The grade reaches the AI through MatchSettings.difficulty for the
// length of StartMatch only, the area through MatchSettings.mapSeed; in an engagement the area's ore (ApplyOre) and the
// carried veterans (SpawnCarried) are set after the bases. Outside one, a match reads nothing here but TestOreScale (0).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using StarForge.AI;
using StarForge.Sim;
using StarForge.View;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.Game
{
    /// <summary>A caped veteran carried from one engagement to the next (the user's card, 2026-12-08: the opposing staff
    /// fields as many, at the same ranks).</summary>
    [Serializable]
    public class SeasonVeteran   // the campaign's roll keeps more of each (Campaign/CampaignData)
    {
        public int type;              // UnitType
        public int rank;              // 2 or 3
        public int kills;
        public string[] names = new string[0];   // the iron's names, oldest first, his own last
        public int paintedAt = -1;    // where the iron was painted over, -1 if never
    }

    [Serializable]
    public sealed class SeasonData
    {
        public int version = 1;
        public bool active;           // a run under way
        public uint runSeed;          // every area of the run comes from it
        public int playerWing = Wings.Blue, acrossWing = Wings.Red;
        public int engagement;        // engagements fought (the next one's index)
        public int wins, losses, draws;
        public string results = "";   // one letter an engagement fought: W, L, D
        public bool inProgress;       // deployed, not yet ended
        public int area;              // the area chosen for the next engagement (0 or 1)
        public SeasonVeteran[] veterans = new SeasonVeteran[0];   // carried into the next engagement
        // kept across runs (the service record's tile)
        public int served;            // runs finished, whole or broken
        public int bestWins;
        public string lastSummary = "";
    }

    [NoAutoStaticsCleanup]
    public static class Season
    {
        public const int Engagements = 9, BreakingDefeats = 3, Areas = 2, MaxVeterans = 4;
        public enum Sky { Day, Night, Quenching }

        public const long MaxFileBytes = 1L << 20;

        /// <summary>A name or line from a file, as AIMemory.NamePart reads one: at most <paramref name="max"/> characters, none of
        /// &lt; &gt; { } or a line break (rich-text and format tags in the HUD); otherwise empty.</summary>
        public static string CleanText(string s, int max = 24) =>
            string.IsNullOrEmpty(s) || s.Length > max || s.IndexOfAny(new[] { '<', '>', '\n', '\r', '{', '}' }) >= 0 ? "" : s.Trim();

        /// <summary>The developer switches a season must not play under (the user's rule: no cheating in a Season): -sfdebug (the AI
        /// inspector), -sfseed (a fixed map) and -sffeedbackoff (the old rules). GameBootstrap marks such a match cheated, as the
        /// cheat key does: it is not recorded, and a win is not taken.</summary>
        public static bool DevSwitchesOn()
        {
            if (MatchSettings.debugAI) return true;
            var args = DevFlags.Args;
            return Array.IndexOf(args, "-sfseed") >= 0 || Array.IndexOf(args, "-sffeedbackoff") >= 0;
        }

        public static string FilePath => Path.Combine(Application.persistentDataPath, "starforge_season.json");

        /// <summary>The match running is a season engagement (the cheat is off, Restart is hidden, Rematch goes on to the
        /// next engagement). Set by the menu's Deploy, cleared when the menu comes back.</summary>
        public static bool InMatch;

        /// <summary>Set by Load when it counted an unfinished engagement lost (the menu tells the player once).</summary>
        public static bool Settled;

        /// <summary>The veterans the next StartMatch places (set by the menu's Deploy, taken once by SpawnCarried, cleared
        /// after StartMatch either way): null in every other match, so Skirmish, evaluation, benchmark and trials are untouched.</summary>
        public static SeasonVeteran[] Pending;

        // The carried irons of the match running, by unit id, for UI/IronLedger (presentation only).
        static readonly Dictionary<int, SeasonVeteran> carriedIrons = new Dictionary<int, SeasonVeteran>();
        static uint carriedSeed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            InMatch = Settled = false;
            Pending = null;
            carriedIrons.Clear();
            carriedSeed = 0u;
        }

        // ---------------------------------------------------------------- rules
        /// <summary>Recruit for engagements 1-3, Veteran 4-6, Commander 7-9 (index 0-based).</summary>
        public static AIDifficulty GradeOf(int engagement) =>
            engagement < 3 ? AIDifficulty.Recruit : engagement < 6 ? AIDifficulty.Veteran : AIDifficulty.Commander;

        /// <summary>The calendar: night on the 3rd and 6th, the Night of the Quenching on the 7th, the rest by day.</summary>
        public static Sky SkyOf(int engagement) => engagement == 2 || engagement == 5 ? Sky.Night : engagement == 6 ? Sky.Quenching : Sky.Day;

        /// <summary>Wears a cape, so may be carried: infantry at rank 2 or 3.</summary>
        public static bool Carriable(UnitType type, int rank)
        {
            if (rank < 2 || rank > 3 || (int)type < 0 || type >= UnitType.Count) return false;   // None and Count are declared values too
            // Yeomen are raised at the second stripe, so only a third makes one a veteran worth carrying (backlog 51c).
            if (type == UnitType.Yeoman && rank < 3) return false;
            if (type == UnitType.Surveyor) return false;   // nothing of the research goes on with a season (backlog 34)
            var def = Defs.Get(type);
            return def != null && InfantryCape.Eligible(def);
        }

        public static bool Over(SeasonData d) => d != null && (d.losses >= BreakingDefeats || d.engagement >= Engagements);
        public static bool Broken(SeasonData d) => d != null && d.losses >= BreakingDefeats;

        /// <summary>The map seed of area <paramref name="area"/> before engagement <paramref name="engagement"/>: drawn from the
        /// run's seed until its own night plan (NightRules.ForMatch, as a real match reads it) fits the calendar; the two
        /// areas are never the same seed. Pure: the same run always offers the same areas.</summary>
        public static uint AreaSeed(uint runSeed, int engagement, int area)
        {
            var want = SkyOf(engagement);
            uint other = area == 1 ? AreaSeed(runSeed, engagement, 0) : 0u;
            uint fallback = 0u;
            for (uint k = 0; k < 6000u; k++)
            {
                uint s = NightRules.Hash(runSeed ^ ((uint)engagement * 0x9E3779B9u) ^ ((uint)area * 0x85EBCA6Bu) ^ (k * 0xC2B2AE35u));
                if (s == 0u || s == other) continue;
                if (fallback == 0u) fallback = s;
                if (SkyFits(NightRules.ForMatch(s, true), want)) return s;
            }
            return fallback;   // not reached: a Quenching is 4% of maps
        }

        static bool SkyFits(NightPlan p, Sky want) =>
            want == Sky.Quenching ? p.quenching : want == Sky.Night ? p.night && !p.quenching : !p.night;

        /// <summary>"BY NIGHT · RAIN DAY" and the like: what an area is, read from its seed as the match will.</summary>
        public static string Traits(uint seed)
        {
            var p = NightRules.ForMatch(seed, true);
            string sky = p.quenching ? "NIGHT OF THE QUENCHING" : p.night ? "BY NIGHT" : "BY DAY";
            if (FXDirector.IsRainDay(seed)) sky += "  ·  SHOWERS";
            float ore = OreScaleOf(seed);
            return ore > 1f ? sky + "  ·  RICH SEAMS" : ore < 1f ? sky + "  ·  LEAN SEAMS" : sky;
        }

        // ---------------------------------------------------------------- the ore of an area
        public const float RichScale = 1.35f, LeanScale = 0.65f;

        /// <summary>A trial's override of every outcrop's size (0 = none). Deliberately not reset at SubsystemRegistration:
        /// an evaluation's own play entry would clear it. The trial that sets it clears it.</summary>
        public static float TestOreScale;

        /// <summary>What an area's seams hold against the usual 1,500 an outcrop: a quarter of areas rich, a quarter lean,
        /// from the map seed with its own salt (no stream of the match is drawn). One factor for the whole map, so every
        /// outcrop keeps its twin through the centre equal and both sides mine the same total.</summary>
        public static float OreScaleOf(uint seed)
        {
            uint k = NightRules.Hash(seed ^ 0x0E5E5EEDu) % 4u;
            return k == 0u ? RichScale : k == 1u ? LeanScale : 1f;
        }

        /// <summary>Sets every outcrop to the area's size, after BeginMatch placed them (GameBootstrap.StartMatch). Only in a
        /// season engagement, a mission that asks (MatchRules.oreScale) (or under TestOreScale, cleared at play stop by AgentInbox), so every other match keeps its 1,500. Returns the factor applied.</summary>
        public static float ApplyOre(GameWorld world)
        {
            float f = TestOreScale > 0f ? TestOreScale : InMatch && world.Map != null ? OreScaleOf(world.Map.seed) : world.Rules.oreScale;
            if (f == 1f) return 1f;
            int cap = Mathf.Max(1, Mathf.RoundToInt(Unit.NodeCapacity * f));
            GameWorld.OreCapacity = cap;
            GameWorld.OreFactor = f;
            foreach (var n in world.OreNodes)
                if (n != null && n.oreLeft > 0) n.oreLeft = cap;
            return f;
        }

        // ---------------------------------------------------------------- the area's picture (setup)
        static readonly Dictionary<(uint, string), Texture2D> previews = new Dictionary<(uint, string), Texture2D>();

        /// <summary>The terrain of the area <paramref name="seed"/> from above, on the CPU, without loading it: the heightfield
        /// pass of the generator (water, hillshade, a dot a base). Ore and plants are not in it. Cached by seed and
        /// layout (the setup asks for the same two each time it opens).</summary>
        public static Texture2D AreaPreview(uint seed, MapLayout layout = null, int res = 112)
        {
            var on = layout ?? MapLayout.Pair;
            if (previews.TryGetValue((seed, on.name), out var have) && have != null) return have;
            var gen = new HeightfieldGenerator(on);
            gen.Generate(seed);
            float size = on.size, step = size / res;
            var tex = new Texture2D(res, res, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[res * res];
            for (int j = 0; j < res; j++)
                for (int i = 0; i < res; i++)
                {
                    float x = (i + 0.5f) * step, z = (j + 0.5f) * step;
                    float h = gen.HeightAt(x, z);
                    if (h < HeightfieldGenerator.WATER)
                    {
                        float d = Mathf.Clamp01((HeightfieldGenerator.WATER - h) / 6f);
                        px[j * res + i] = Color.Lerp(new Color(0.16f, 0.30f, 0.38f), new Color(0.05f, 0.12f, 0.20f), d);
                        continue;
                    }
                    float dx = gen.HeightAt(x + step, z) - gen.HeightAt(x - step, z);
                    float dz = gen.HeightAt(x, z + step) - gen.HeightAt(x, z - step);
                    float shade = Mathf.Clamp(0.62f + (-dx + dz) * 0.035f, 0.25f, 1.1f);   // lit from the north-west
                    float tall = Mathf.Clamp01((h - HeightfieldGenerator.WATER) / 14f);
                    var land = Color.Lerp(new Color(0.34f, 0.40f, 0.26f), new Color(0.62f, 0.58f, 0.46f), tall);
                    px[j * res + i] = new Color(land.r * shade, land.g * shade, land.b * shade, 1f);
                }
            for (int k = 0; k < on.starts; k++)
            {
                var b = on.places[k];
                int bx = Mathf.RoundToInt(b.x / step), by = Mathf.RoundToInt(b.y / step);
                for (int j = -2; j <= 2; j++)
                    for (int i = -2; i <= 2; i++)
                    {
                        int x = bx + i, y = by + j;
                        if (x < 0 || y < 0 || x >= res || y >= res) continue;
                        px[y * res + x] = (i * i + j * j) <= 2 ? new Color32(240, 232, 200, 255) : new Color32(20, 22, 26, 255);
                    }
            }
            tex.SetPixels32(px);
            tex.Apply(false);
            if (previews.Count >= 16)   // never the two on show: they are the newest
            {
                foreach (var t in previews.Values) if (t != null) { if (Application.isPlaying) UnityEngine.Object.Destroy(t); else UnityEngine.Object.DestroyImmediate(t); }
                previews.Clear();
            }
            previews[(seed, on.name)] = tex;
            return tex;
        }

        // ---------------------------------------------------------------- the file
        /// <summary>The run on file; a missing, unreadable or nonsensical file gives a fresh one (no run). An engagement
        /// deployed and not ended is counted lost here, once, and the file saved (unless <paramref name="settleUnfinished"/> is false:
        /// the match's own end reads it so).</summary>
        public static SeasonData Load(bool settleUnfinished = true)
        {
            SeasonData d = null;
            try
            {
                // A save over MaxFileBytes is not ours (a season is a few KB): refused before it is read, not parsed.
                if (File.Exists(FilePath) && new FileInfo(FilePath).Length <= MaxFileBytes
                    && SaveSeal.Open("season", File.ReadAllText(FilePath), out string json) != SaveSeal.Verdict.Untrusted)
                    d = JsonUtility.FromJson<SeasonData>(json);
            }
            catch (Exception e) { Debug.LogWarning($"[StarForge] season file unreadable ({e.GetType().Name}): a fresh one"); d = null; }
            if (d == null || !Sane(d)) return new SeasonData();
            if (settleUnfinished && d.active && d.inProgress)
            {
                d.inProgress = false;
                Record(d, 0);   // left unfinished: lost
                Save(d);
                Settled = true;
            }
            return d;
        }

        static bool Sane(SeasonData d)
        {
            d.results ??= "";
            d.lastSummary = CleanText(d.lastSummary, 240);
            d.veterans = SaneVeterans(d.veterans);
            if (d.version != 1) return false;
            if (!d.active) return d.served >= 0 && d.bestWins >= 0 && d.bestWins <= Engagements;
            if (Over(d)) return false;   // Record closes a finished run: an open one past its end is not ours
            return d.engagement >= 0 && d.engagement <= Engagements && d.wins >= 0 && d.losses >= 0 && d.draws >= 0
                && d.wins + d.losses + d.draws == d.engagement && d.results.Length == d.engagement
                && Wings.Valid(d.playerWing, d.acrossWing) && (d.area == 0 || d.area == 1) && d.runSeed != 0u
                && d.served >= 0 && d.bestWins >= 0 && d.bestWins <= Engagements;
        }

        // A hand-edited or old file's veterans are filtered, never trusted: carriable types and ranks, four at most, names kept.
        static SeasonVeteran[] SaneVeterans(SeasonVeteran[] vets)
        {
            var keep = new List<SeasonVeteran>(MaxVeterans);
            if (vets != null)
                foreach (var v in vets)
                {
                    if (v == null || !Carriable((UnitType)v.type, v.rank) || keep.Count >= MaxVeterans) continue;
                    v.kills = Mathf.Max(0, v.kills);
                    // Names kept oldest first, the newest 32 at most; the painted-over mark counts from the oldest kept.
                    var src = (v.names ?? new string[0]).Select(n => CleanText(n)).ToArray();
                    if (v.paintedAt < -1 || v.paintedAt > src.Length) v.paintedAt = -1;
                    var kept = new List<string>(src.Length);
                    int painted = v.paintedAt;
                    for (int k = 0; k < src.Length; k++)
                    {
                        if (!string.IsNullOrEmpty(src[k])) kept.Add(src[k]);
                        else if (v.paintedAt >= 0 && k < v.paintedAt) painted--;
                    }
                    int drop = Mathf.Max(0, kept.Count - 32);
                    if (drop > 0) kept.RemoveRange(0, drop);
                    v.names = kept.ToArray();
                    v.paintedAt = v.paintedAt < 0 ? -1 : Mathf.Max(0, painted - drop);
                    keep.Add(v);
                }
            return keep.ToArray();
        }

        public static void Save(SeasonData d)
        {
            // Written aside and moved over, so a crash mid-write leaves the old file, not half a new one.
            string tmp = FilePath + ".tmp";
            try
            {
                File.WriteAllText(tmp, SaveSeal.Seal("season", JsonUtility.ToJson(d, true)));
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
                else File.Move(tmp, FilePath);
                SaveSeal.MarkSealed("season");
            }
            catch (Exception e) { Debug.LogWarning($"[StarForge] season file not saved: {e.Message}"); }
        }

        /// <summary>A new run on the given wings (history kept).</summary>
        public static void Begin(SeasonData d, int playerWing, int acrossWing, uint runSeed)
        {
            if (!Wings.Valid(playerWing, acrossWing)) { playerWing = Wings.Blue; acrossWing = Wings.Red; }
            d.active = true;
            d.runSeed = runSeed != 0u ? runSeed : 1u;
            d.playerWing = playerWing;
            d.acrossWing = acrossWing;
            d.engagement = d.wins = d.losses = d.draws = d.area = 0;
            d.results = "";
            d.veterans = new SeasonVeteran[0];
            d.inProgress = false;
        }

        /// <summary>Ends the run where it stands (the player's Abandon): served, broken, once anything was fought.</summary>
        public static void Abandon(SeasonData d)
        {
            if (!d.active) return;
            if (d.engagement == 0 && !d.inProgress) { d.active = false; return; }   // nothing fought: dropped, not served
            Close(d, true);
        }

        /// <summary>An engagement's result (0 lost, 1 won, 2 drawn) into the run; closes the run when it is over.</summary>
        public static void Record(SeasonData d, int result)
        {
            if (!d.active || d.engagement >= Engagements) return;
            if (result == 1) d.wins++; else if (result == 0) d.losses++; else d.draws++;
            d.results += result == 1 ? "W" : result == 0 ? "L" : "D";
            d.engagement++;
            d.area = 0;
            if (Over(d)) Close(d, Broken(d));
        }

        static void Close(SeasonData d, bool broken)
        {
            d.served++;
            d.bestWins = Mathf.Max(d.bestWins, d.wins);
            d.lastSummary = Summary(d, broken);
            d.active = d.inProgress = false;
            d.veterans = new SeasonVeteran[0];
        }

        // ---------------------------------------------------------------- carried veterans
        /// <summary>Places the veterans Deploy handed over (Pending, taken once), the same for both sides: the player's with
        /// their irons, the opposing staff's as many of the same types at the same ranks; each side's supply cap rises by their cost. Called by GameBootstrap.StartMatch
        /// after the bases and before the Commanders, so they read the army from the start. Every spawn passes its yaw, so the
        /// match's stream is drawn as without them up to here.</summary>
        public static void SpawnCarried(GameWorld world)
        {
            var vets = Pending;
            Pending = null;
            carriedIrons.Clear();
            carriedSeed = world.Map != null ? world.Map.seed : 0u;
            if (vets == null || vets.Length == 0 || !InMatch) return;
            int n = Mathf.Min(vets.Length, MaxVeterans);
            for (int t = 0; t < 2; t++)
            {
                Vector2 home = world.Map.StartPos(t), toward = world.Map.StartPos(1 - t) - home;
                float face = Mathf.Atan2(toward.y, toward.x);
                for (int i = 0; i < n; i++)
                {
                    var v = vets[i];
                    if (v == null || !Carriable((UnitType)v.type, v.rank)) continue;
                    // A fan 14 m out towards the enemy, clear of the Diggers' 8 m ring.
                    float a = face + (i - (n - 1) * 0.5f) * 0.45f;
                    Vector2 p = world.NearestReachable(home, home + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 14f);   // never a pocket
                    // A side is never dealt a company its wing does not raise: a Trooper of that rank instead (backlog 51c).
                    var type = (UnitType)v.type;
                    int wing = WingCreed.WingOf(type);
                    if (wing >= 0 && (!WingCreed.Active || Wings.Of(t) != wing)) type = UnitType.Trooper;
                    var u = world.Spawn(type, t, p, true, t == 0 ? 0f : Mathf.PI);
                    u.kills = v.kills;
                    u.rank = v.rank;
                    u.hp = u.MaxHp;
                    u.carriedCape = true;
                    // They come with their own quarters: the cap rises by what they cost, or 5 Diggers and four veterans
                    // overran the Foundry's 10 and nothing could be trained until a Bunkhouse stood. Both sides alike.
                    world.factions[t].supplyCap += u.def.supplyCost;
                    if (t == 0 && v.names != null && v.names.Length > 0) carriedIrons[u.id] = v;
                }
            }
        }

        /// <summary>The names in the iron of a soldier a mission puts on the field (Campaign/MissionDirector); after SpawnCarried,
        /// which clears the last match's.</summary>
        public static void GiveIron(int unitId, SeasonVeteran v)
        {
            if (v?.names != null && v.names.Length > 0) carriedIrons[unitId] = v;
        }

        /// <summary>" Going on with you: Ilse, Wend." for the after-action line: the carried veterans by their own names.</summary>
        public static string GoingOn(SeasonData d)
        {
            if (d?.veterans == null || d.veterans.Length == 0) return "";
            var names = new List<string>(d.veterans.Length);
            foreach (var v in d.veterans) names.Add(v.names != null && v.names.Length > 0 ? v.names[^1] : Defs.Get((UnitType)v.type).displayName);
            return " Going on with you: " + string.Join(", ", names) + ".";
        }

        /// <summary>The iron a carried veteran brought (UI/IronLedger): his names and where it was painted over.</summary>
        public static bool CarriedIron(uint mapSeed, int unitId, out string[] names, out int paintedAt)
        {
            names = null;
            paintedAt = -1;
            if (mapSeed != carriedSeed || !carriedIrons.TryGetValue(unitId, out var v)) return false;
            names = v.names;
            paintedAt = v.paintedAt;
            return names != null && names.Length > 0;
        }

        /// <summary>Who of <paramref name="team"/> walks off the field to the next engagement: caped infantry at rank 2+, up
        /// and loyal (not wounded, not deserted), the four best by rank, then kills. <paramref name="ironOf"/> gives a
        /// soldier's names (the HUD's IronLedger), or null for none.</summary>
        public static SeasonVeteran[] Survivors(GameWorld world, int team, Func<Unit, (string[] names, int paintedAt)> ironOf)
        {
            var found = new List<Unit>();
            foreach (var u in world.units)
            {
                if (u == null || u.team != team || u.dying || u.hp <= 0f || u.deserted || u.wounded) continue;
                if (!Carriable(u.Type, u.rank) || !WearsCape(u)) continue;
                found.Add(u);
            }
            found.Sort((a, b) => a.rank != b.rank ? b.rank.CompareTo(a.rank) : a.kills != b.kills ? b.kills.CompareTo(a.kills) : a.id.CompareTo(b.id));
            int n = Mathf.Min(found.Count, MaxVeterans);
            var vets = new SeasonVeteran[n];
            for (int i = 0; i < n; i++)
            {
                var u = found[i];
                (string[] names, int paintedAt) iron = ironOf != null ? ironOf(u) : (new string[0], -1);
                vets[i] = new SeasonVeteran { type = (int)u.Type, rank = u.rank, kills = u.kills, names = iron.names ?? new string[0], paintedAt = iron.paintedAt };
            }
            return vets;
        }

        // The cape the view gave him: carried in with one, or earned at a promotion (UnitView's rule, a hash of id and rank).
        public static bool WearsCape(Unit u)
        {
            if (u.carriedCape || InfantryCape.All) return true;
            if (u.World != null && !u.World.Rules.capes) return false;
            for (int r = 2; r <= u.rank; r++) if (InfantryCape.Earned(u.id, r)) return true;
            return false;
        }

        /// <summary>The run told in a line (the after-action report, the record).</summary>
        public static string Tally(SeasonData d) => $"{d.wins} won, {d.losses} lost" + (d.draws > 0 ? $", {d.draws} drawn" : "");

        public static string Summary(SeasonData d, bool broken)
        {
            string tally = Tally(d);
            if (broken) return $"Season broken after {d.engagement} engagement{(d.engagement == 1 ? "" : "s")}: {tally}.";
            return $"Season served, all {Engagements} engagements: {tally}.";
        }

        /// <summary>The service record's erase: the history goes, a run under way stays.</summary>
        public static void EraseHistory()
        {
            var d = Load(false);
            d.served = d.bestWins = 0;
            d.lastSummary = "";
            Save(d);
        }
    }
}
