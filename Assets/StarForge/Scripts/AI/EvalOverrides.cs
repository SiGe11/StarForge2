// EvalOverrides.cs — evaluation-only per-side settings for the self-play league (AIEvalRunner, -sfleague):
// who plays each side (the Commander or a scripted archetype), the Commander's opening and tech path set instead of
// drawn, and a doctrine variant loaded from JSON. Off by default (both sides null), read only by GameBootstrap.StartMatch
// and Commander.Init; never saved, never shown. Cleared by AIEvalRunner (every run's start and report), BenchmarkRunner
// and AgentInbox at play stop, like the other A/B statics. The shipped doctrine and DoctrineVersion are never touched.
using System;
using System.IO;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.AI
{
    [NoAutoStaticsCleanup]
    public static class EvalOverrides
    {
        public sealed class Side
        {
            /// <summary>A scripted archetype plays this side (an anchor), not the Commander.</summary>
            public bool scripted;
            public ScriptedOpponent.Kind kind;
            /// <summary>-1: drawn from the seed as in any match.</summary>
            public int opening = -1, techPath = -1;
            public DoctrineVariant doctrine;
            /// <summary>The wing this side wears, with its doctrine (World/WingCreed, backlog 51; -sfwing0/1); -1 none.</summary>
            public int wing = -1;
        }

        public static readonly Side[] Sides = new Side[2];
        public static bool Active => Sides[0] != null || Sides[1] != null;
        public static Side For(int team) => team == 0 || team == 1 ? Sides[team] : null;
        /// <summary>Whether the Commander plays this side: as without a league (dflt) unless a league side says.</summary>
        public static bool Commands(int team, bool dflt) => For(team) == null ? dflt : !For(team).scripted;
        public static void Clear() { Sides[0] = null; Sides[1] = null; }
        /// <summary>A league game's wings: both sides given one, two different wings (GameBootstrap.StartMatch sets them and
        /// their creeds); false otherwise.</summary>
        public static bool Wings(out int w0, out int w1)
        {
            w0 = Sides[0] != null ? Sides[0].wing : -1;
            w1 = Sides[1] != null ? Sides[1].wing : -1;
            return StarForge.World.Wings.Valid(w0, w1);
        }

        public static string Describe(int team)
        {
            var s = For(team);
            if (s == null) return "-";
            if (s.scripted) return "scripted " + s.kind;
            return $"Commander, opening {(s.opening < 0 ? "drawn" : ((Opening)s.opening).ToString())}, tech {TechName(s.techPath)}" +
                   (s.doctrine != null ? $", doctrine {s.doctrine.name}" : ", shipped doctrine") +
                   (s.wing >= 0 ? $", wing {StarForge.World.Wings.Names[s.wing]}" : "");
        }

        public static string TechName(int path) => path == 0 ? "armour" : path == 1 ? "air" : path == 2 ? "bio" : "drawn";

        /// <summary>"scripted:Turtle" or "ai:Standard:armour" ("drawn" for either part); null and an error if not.</summary>
        public static Side Parse(string spec, out string error)
        {
            error = null;
            var p = (spec ?? "").Split(':');
            var s = new Side();
            if (p.Length == 2 && p[0] == "scripted")
            {
                if (Enum.TryParse(p[1], false, out ScriptedOpponent.Kind k) && k != ScriptedOpponent.Kind.Count && k.ToString() == p[1]) { s.scripted = true; s.kind = k; return s; }
                error = $"no scripted player '{p[1]}' (Rusher, Macro, Turtle, Harasser)";
                return null;
            }
            if (p.Length == 3 && p[0] == "ai")
            {
                if (p[1] != "drawn")
                {
                    if (!Enum.TryParse(p[1], false, out Opening o) || o == Opening.Count || o.ToString() != p[1]) { error = $"no opening '{p[1]}' (Standard, FastExpand, EarlyGarrison, SkimmerFirst, drawn)"; return null; }
                    s.opening = (int)o;
                }
                s.techPath = p[2] == "armour" ? 0 : p[2] == "air" ? 1 : p[2] == "bio" ? 2 : p[2] == "drawn" ? -1 : -2;
                if (s.techPath == -2) { error = $"no tech path '{p[2]}' (armour, air, bio, drawn)"; return null; }
                return s;
            }
            error = $"a side is 'scripted:<Kind>' or 'ai:<opening>:<tech>', not '{spec}'";
            return null;
        }
    }

    /// <summary>A doctrine variant (the league and the offline doctrine search, Tools/doctrine_search.py): the base doctrine
    /// with some weights set, and a push-timing scale. JSON: {"name":..., "baseDoctrine":"legacy"|"varied",
    /// "set":[{"plan":"TimingPush","feature":"ArmyRatio","value":1.9}], "timingScale":1.0, "apmScale":1.0}
    /// (apmScale is a handicap for validating the league, never part of a proposal). "varied" also takes the varied
    /// doctrine's Feint cap and LearnReach, as bit 1024 does.</summary>
    [Serializable]
    public sealed class DoctrineVariant
    {
        [Serializable]
        public sealed class Weight
        {
            public string plan, feature;
            public float value;
        }

        public string name = "variant";
        public string baseDoctrine = "legacy";
        public Weight[] set = new Weight[0];
        /// <summary>Scales the personality's push-threshold multiplier (Personality.timing): over 1 waits for a bigger army.</summary>
        public float timingScale = 1f;
        /// <summary>A handicap, not doctrine (the league's validation entrant): scales the Commander's APM refill, 0.05-1.</summary>
        public float apmScale = 1f;

        public bool Varied => baseDoctrine == "varied";

        /// <summary>Loads and checks a variant; null with the reason when it is not one.</summary>
        public static DoctrineVariant Load(string path, out string error)
        {
            error = null;
            DoctrineVariant v;
            try { v = JsonUtility.FromJson<DoctrineVariant>(File.ReadAllText(path)); }
            catch (Exception e) { error = $"doctrine {path}: {e.Message}"; return null; }
            if (v == null) { error = $"doctrine {path}: empty"; return null; }
            v.set ??= new Weight[0];
            error = v.Check();
            if (error != null) error = $"doctrine {path}: {error}";
            return error == null ? v : null;
        }

        /// <summary>Every plan and feature named, every value finite and inside the selector's clamp, the scale sane.</summary>
        public string Check()
        {
            if (baseDoctrine != "legacy" && baseDoctrine != "varied") return $"baseDoctrine '{baseDoctrine}' (legacy or varied)";
            if (float.IsNaN(timingScale) || timingScale < 0.5f || timingScale > 2f) return $"timingScale {timingScale} (0.5-2)";
            if (float.IsNaN(apmScale) || apmScale < 0.05f || apmScale > 1f) return $"apmScale {apmScale} (0.05-1)";
            foreach (var w in set)
            {
                if (w == null) return "an empty weight";
                if (!Enum.TryParse(w.plan, false, out Strategy st) || st == Strategy.Count || st.ToString() != w.plan) return $"no plan '{w.plan}'";
                if (StrategySelector.FeatureIndex(w.feature) < 0) return $"no feature '{w.feature}'";
                if (float.IsNaN(w.value) || float.IsInfinity(w.value) || w.value < -4f || w.value > 4f) return $"{w.plan}.{w.feature} = {w.value} (-4..4)";
            }
            return null;
        }
    }
}
