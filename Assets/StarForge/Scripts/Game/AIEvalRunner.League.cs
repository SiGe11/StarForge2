// AIEvalRunner.League.cs — one self-play league game in a built player (Tools/league.py schedules them):
//   -sfleague <cap s> -sfleagueseed <seed> -sfside0 <spec> -sfside1 <spec> [-sfdoctrine0|1 <abs json>] [-sfwing0 <w> -sfwing1 <w>] -sfevalout <abs json>
// -sfwing0/1 (Blue, Red, Green, Yellow; both or neither, two different wings) give each side a wing with its doctrine
// (World/WingCreed, backlog 51): the league that ranks the wings.
// A spec is "ai:<opening>:<tech>" (the adaptive Commander, memory off, at the evaluation's difficulty, with that opening
// and tech path; "drawn" leaves either to the seed) or "scripted:<Kind>" (an archetype, the old evaluation's anchors).
// The run is pinned and muted as an -sfeval run is; it writes one JSON result and quits (0, 1 unwritten, 2 bad flags).
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using StarForge.AI;
using StarForge.World;

namespace StarForge.Game
{
    public sealed partial class AIEvalRunner
    {
        static bool league;
        static uint leagueSeed;
        static readonly EvalOverrides.Side[] leagueSides = new EvalOverrides.Side[2];
        static readonly string[] leagueSpecs = new string[2];
        readonly ScriptedOpponent[] anchors = new ScriptedOpponent[2];
        readonly List<string> leagueSamples = new List<string>();
        float nextSample = SampleEvery;
        const float SampleEvery = 30f;

        static void ParseLeague(string[] args)
        {
            league = true;
            argGames = 1;
            string Arg(string flag)
            {
                int k = System.Array.IndexOf(args, flag);
                return k >= 0 && k + 1 < args.Length ? args[k + 1] : null;
            }
            if (System.Array.IndexOf(args, "-sfeval") >= 0) { argError = "-sfleague and -sfeval are two runs"; return; }
            if (!float.TryParse(Arg("-sfleague") ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out argSeconds) || argSeconds < 60f || argSeconds > 3600f)
            { argError = "-sfleague wants a cap of 60-3600 s"; return; }
            if (!uint.TryParse(Arg("-sfleagueseed") ?? "", NumberStyles.None, CultureInfo.InvariantCulture, out leagueSeed) || leagueSeed == 0)
            { argError = "-sfleagueseed wants a match seed (1 or more)"; return; }
            argOut = Arg("-sfevalout");
            if (string.IsNullOrEmpty(argOut) || !Path.IsPathFullyQualified(argOut))
            { argError = "-sfevalout wants an absolute path (the default report is the Editor's)"; return; }
            for (int t = 0; t < 2; t++)
            {
                leagueSpecs[t] = Arg("-sfside" + t);
                leagueSides[t] = EvalOverrides.Parse(leagueSpecs[t], out string err);
                if (leagueSides[t] == null) { argError = $"-sfside{t}: {err}"; return; }
                string doc = Arg("-sfdoctrine" + t);
                if (doc == null) continue;
                if (leagueSides[t].scripted) { argError = $"-sfdoctrine{t}: a scripted side has no doctrine"; return; }
                if (!Path.IsPathFullyQualified(doc)) { argError = $"-sfdoctrine{t} wants an absolute path"; return; }
                leagueSides[t].doctrine = DoctrineVariant.Load(doc, out err);
                if (leagueSides[t].doctrine == null) { argError = err; return; }
            }
            if (leagueSides[0].scripted && leagueSides[1].scripted) { argError = "a league game needs a Commander on one side at least"; return; }
            string wa = Arg("-sfwing0"), wb = Arg("-sfwing1");
            if (wa != null || wb != null)
            {
                int ia = System.Array.IndexOf(Wings.Names, wa), ib = System.Array.IndexOf(Wings.Names, wb);
                if (ia < 0 || ib < 0 || ia == ib) { argError = "-sfwing0 and -sfwing1 want two different wings (Blue, Red, Green, Yellow)"; return; }
                if (leagueSides[0].scripted || leagueSides[1].scripted) { argError = "a wing's doctrine is the Commander's: no wing for a scripted side"; return; }
                leagueSides[0].wing = ia;
                leagueSides[1].wing = ib;
            }
        }

        /// <summary>Awake's part: the sides (read by GameBootstrap.StartMatch and Commander.Init) and the seed.</summary>
        static void LeagueSetup()
        {
            EvalOverrides.Sides[0] = leagueSides[0];
            EvalOverrides.Sides[1] = leagueSides[1];
            MatchSettings.seed = leagueSeed;
        }

        void LeagueStarted()
        {
            for (int t = 0; t < 2; t++)
                anchors[t] = leagueSides[t].scripted ? new ScriptedOpponent(world, t, leagueSides[t].kind) : null;
            // Its own morale, combat, wound and verdict rolls from the seed, as an evaluation game's (kind 0's formula).
            world.ReseedCombat(MatchSettings.seed ^ 0x9E3779B1u);
            world.ReseedMorale(MatchSettings.seed ^ 0x9E3779B1u);
            world.ReseedWounds(MatchSettings.seed ^ 0x2C1B3C6Du);
            foreach (var b in boot.MechBrains) b?.ReseedPunish(MatchSettings.seed ^ 0x85EBCA6Bu);
            Debug.Log($"[League] seed {MatchSettings.seed}, cap {maxSeconds:0}s; side 0: {EvalOverrides.Describe(0)}; side 1: {EvalOverrides.Describe(1)}");
        }

        /// <summary>The side's Commander, or null for a scripted side (team 1's is made but dormant then).</summary>
        Commander CommanderOf(int t) => leagueSides[t].scripted ? null : t == 1 ? boot.AI : boot.PlayerProxy;

        void OnLeagueTick(float dt)
        {
            SwitchDisplayOff();
            if (finished) return;
            for (int t = 0; t < 2; t++) anchors[t]?.Update(dt);
            if (world.time >= nextSample) { nextSample += SampleEvery; leagueSamples.Add(Sample()); }
            if (world.winner >= 0 || world.time >= maxSeconds) LeagueFinish();
        }

        int Count(int team, StarForge.Sim.UnitType type)
        {
            int n = 0;
            foreach (var u in world.units)
                if (u != null && !u.dying && u.team == team && u.Type == type && u.Complete) n++;
            return n;
        }

        int Workers(int team)
        {
            int n = 0;
            foreach (var u in world.units)
                if (u != null && !u.dying && u.team == team && u.def.harvester) n++;
            return n;
        }

        int Structures(int team)
        {
            int n = 0;
            foreach (var u in world.units)
                if (u != null && !u.dying && u.team == team && u.def.building) n++;
            return n;
        }

        /// <summary>Every 30 s per side: ore, army worth, production, workers, plan and step 2's gates so far (a Commander's).</summary>
        string Sample()
        {
            var sb = new StringBuilder();
            sb.Append("{\"t\":").Append(Mathf.RoundToInt(world.time)).Append(",\"sides\":[");
            for (int t = 0; t < 2; t++)
            {
                var c = CommanderOf(t);
                if (t > 0) sb.Append(',');
                sb.Append("{\"ore\":").Append(world.factions[t].ore)
                  .Append(",\"army\":").Append(Mathf.RoundToInt(ArmyValue(t)))
                  .Append(",\"garrisons\":").Append(Count(t, StarForge.Sim.UnitType.Garrison))
                  .Append(",\"workshops\":").Append(Count(t, StarForge.Sim.UnitType.Workshop))
                  .Append(",\"foundries\":").Append(Count(t, StarForge.Sim.UnitType.Foundry))
                  .Append(",\"workers\":").Append(Workers(t));
                if (c != null)
                {
                    sb.Append(",\"plan\":\"").Append(Esc(AINames.Of(c.Dbg.strategy))).Append("\",\"waves\":").Append(c.Dbg.waves).Append(",\"prodHeld\":[");
                    for (int i = 0; i < c.Dbg.prodHeld.Length; i++) sb.Append(i > 0 ? "," : "").Append(c.Dbg.prodHeld[i]);
                    sb.Append(']');
                }
                sb.Append('}');
            }
            return sb.Append("]}").ToString();
        }

        static string Esc(string s)
        {
            var sb = new StringBuilder();
            foreach (char ch in s ?? "")
            {
                if (ch == '\\' || ch == '"') sb.Append('\\').Append(ch);
                else if (ch < ' ') sb.Append("\\u").Append(((int)ch).ToString("x4"));
                else sb.Append(ch);
            }
            return sb.ToString();
        }

        string SideJson(int t)
        {
            var c = CommanderOf(t);
            var F = world.factions[t];
            var m = world.MechOf(t);
            var sb = new StringBuilder();
            sb.Append("{\"spec\":\"").Append(Esc(leagueSpecs[t])).Append('"')
              .Append(",\"doctrine\":\"").Append(Esc(leagueSides[t].doctrine != null ? leagueSides[t].doctrine.name : leagueSides[t].scripted ? "-" : "shipped")).Append('"')
              .Append(",\"army\":").Append(Mathf.RoundToInt(ArmyValue(t)))
              .Append(",\"structures\":").Append(Structures(t))
              .Append(",\"workers\":").Append(Workers(t))
              .Append(",\"ore\":").Append(F.ore)
              .Append(",\"oreMined\":").Append(F.oreMined)
              .Append(",\"bayStanding\":").Append(F.bay != null ? "true" : "false")
              .Append(",\"mechStanding\":").Append(m != null ? "true" : "false")
              .Append(",\"mech\":\"").Append(Esc(MechLine(t))).Append('"')
              .Append(",\"wing\":\"").Append(leagueSides[t].wing >= 0 ? Wings.Names[Wings.Of(t)] : "-").Append('"');
            if (c != null)
            {
                sb.Append(",\"personality\":\"").Append(Esc(c.Dbg.personality)).Append('"')
                  .Append(",\"waves\":").Append(c.Dbg.waves)
                  .Append(",\"longestPlan\":\"").Append(Esc(AINames.Of(c.LongestPlan()))).Append('"')
                  .Append(",\"switches\":").Append(c.Dbg.switches)
                  .Append(",\"actions\":").Append(c.Dbg.actions)
                  .Append(",\"denied\":").Append(c.Dbg.denied)
                  .Append(",\"planTime\":{");
                // Seconds in each plan (the wing doctrines' plan check, backlog 51).
                for (int i = 0; i < (int)Strategy.Count; i++)
                    sb.Append(i > 0 ? "," : "").Append('"').Append(((Strategy)i).ToString()).Append("\":")
                      .Append(c.Selector.timeIn[i].ToString("0", CultureInfo.InvariantCulture));
                sb.Append('}');
            }
            return sb.Append('}').ToString();
        }

        void LeagueFinish()
        {
            finished = true;
            world.Ticked -= OnLeagueTick;
            int w = world.Drawn ? 2 : world.winner;   // the record's draw stays 2 (Tools read it)
            string result = w == 0 ? "side 0 won" : w == 1 ? "side 1 won" : w == 2 ? "draw" : "time cap";
            float wall = Time.realtimeSinceStartup - wallStart;
            var sb = new StringBuilder();
            sb.Append("{\"league\":1,\"seed\":").Append(MatchSettings.seed)
              .Append(",\"cap\":").Append(Mathf.RoundToInt(maxSeconds))
              .Append(",\"winner\":").Append(w)
              .Append(",\"result\":\"").Append(result).Append('"')
              .Append(",\"length\":").Append(world.time.ToString("0.0", CultureInfo.InvariantCulture))
              .Append(",\"wall\":").Append(wall.ToString("0.0", CultureInfo.InvariantCulture))
              .Append(",\"build\":\"").Append(Esc(Application.buildGUID)).Append('"')
              .Append(",\"difficulty\":\"").Append(MatchSettings.difficulty).Append('"')
              .Append(",\"creed\":").Append(WingCreed.Active ? "true" : "false")
              .Append(",\"creedReads\":").Append(WingCreed.Reads)
              .Append(",\"displayOff\":").Append(displayGames == 0 ? 0 : displayOff)
              .Append(",\"prodNames\":[");
            for (int i = 0; i < Commander.ProdNames.Length; i++) sb.Append(i > 0 ? "," : "").Append('"').Append(Commander.ProdNames[i]).Append('"');
            sb.Append("],\"sides\":[").Append(SideJson(0)).Append(',').Append(SideJson(1)).Append(']')
              .Append(",\"trace\":[").Append(string.Join(",", leagueSamples)).Append("]}\n");
            Debug.Log($"[League] {result} at {world.time:0}s; side 0 army {ArmyValue(0):0}, side 1 army {ArmyValue(1):0}");
            bool written = false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(argOut));
                File.WriteAllText(argOut, sb.ToString());
                written = true;
            }
            catch (System.Exception e) { Debug.LogError($"[League] the result could not be written to {argOut}: {e.Message}"); }
            active = false;
            RestoreUserSettings();   // the pin, the overrides
            Time.timeScale = 1f;
#if UNITY_EDITOR
            _ = written;
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit(written ? 0 : 1);
#endif
        }
    }
}
