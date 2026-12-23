// MissionRun.cs -- what a mission is written with (docs/campaign/campaign-design.md, R1-R4 and R8): objectives, triggers,
// arrivals, lines, orders to the staff across, the win and the loss. A mission's Run lays all of it down once; the
// director (MissionDirector) then asks the triggers every tick.
// - A trigger fires once. What it does runs in the world's tick, never inside the event that set it off: an event is
//   raised in the middle of the world's own loops, and a spawn there would change the list being walked.
// - A trigger belongs to the phase it was laid down in and goes with it; one laid down before the first phase stays.
// - The mission acts only through GameWorld.Field/Spawn, the public Cmd* and Raise, and gives the staff orders, not
//   knowledge: what the staff has not seen it is never told.
using System;
using System.Collections.Generic;
using StarForge.AI;
using StarForge.Game;
using StarForge.Sim;
using StarForge.UI;
using StarForge.View;
using StarForge.World;
using UnityEngine;

namespace StarForge.Campaign
{
    /// <summary>The hours of a night field, as GameWorld.Quenching events name them.</summary>
    public enum SkyHour { FirstStar = 0, Darkening = 1, Lauds = 2, Liturgy = 3 }

    public sealed class Objective
    {
        public string key;
        public bool Optional { get; internal set; }
        public bool Done { get; internal set; }
        public bool Failed { get; internal set; }
        public bool Open => !Done && !Failed;
        /// <summary>How far along, for "3 / 5"; <see cref="need"/> 0 shows none.</summary>
        public int have, need;
        /// <summary>Match seconds it must be met by; 0 for none (shown as a clock running down).</summary>
        public float until;
    }

    public sealed class Trigger
    {
        public string Name { get; internal set; }
        public int Fired { get; internal set; }
        internal string phase;
        internal Func<bool> when;
        internal GameEventKind kind;
        internal Func<GameEvent, bool> match;
        internal Action act;
        internal Action<GameEvent> actOn;
        internal bool onEvent, due;
        internal GameEvent e;
    }

    public sealed class MissionRun
    {
        public const int Us = 0, Across = 1;

        readonly MissionDirector dir;
        internal readonly List<Trigger> triggers = new List<Trigger>();
        internal readonly List<Objective> objectives = new List<Objective>();
        internal readonly Dictionary<string, Unit> roles = new Dictionary<string, Unit>();
        internal readonly HashSet<string> kept = new HashSet<string>();
        internal readonly List<Action> each = new List<Action>();
        internal string lossKey;

        internal MissionRun(MissionDirector d) { dir = d; }

        public GameWorld World => dir.World;
        public CampaignData Data => dir.Data;
        public float Time => World.time;
        public string Phase { get; private set; } = "";
        public IReadOnlyList<Trigger> Triggers => triggers;
        public IReadOnlyList<Objective> Objectives => objectives;

        // ---------------------------------------------------------------- text
        /// <summary>This mission's own line: "obj.hold" is m01.obj.hold in the table, as the player's wing says it.</summary>
        public string Text(string key, params (string, object)[] slots) => CampaignText.Get(FullKey(key), Data.playerWing, slots);
        /// <summary>A text every mission shares ("ui.walk.touch").</summary>
        public string CommonText(string key) => CampaignText.Get(key, Data.playerWing);
        internal string FullKey(string key) => "m" + dir.Mission.Id + "." + key;

        // ---------------------------------------------------------------- objectives
        /// <summary>One primary objective is on the screen at a time: the newest still open. Optional ones stand under it.</summary>
        public Objective Goal(string key, int need = 0, float until = 0f, bool optional = false)
        {
            var o = new Objective { key = key, need = need, until = until, Optional = optional };
            objectives.Add(o);
            dir.ObjectivesChanged();
            return o;
        }
        public Objective Extra(string key, int need = 0, float until = 0f) => Goal(key, need, until, true);

        public void Met(Objective o) { if (o == null || !o.Open) return; o.Done = true; dir.ObjectivesChanged(); }
        public void Missed(Objective o) { if (o == null || !o.Open) return; o.Failed = true; dir.ObjectivesChanged(); }

        // ---------------------------------------------------------------- triggers
        Trigger Lay(string name, Trigger t)
        {
            // One name at a time: a trigger that has fired, or went with its phase, leaves its name free.
            foreach (var have in triggers)
                if (have.Name == name && have.Fired == 0 && have.phase != null) throw new ArgumentException($"mission {dir.Mission.Id}: two triggers called {name}");
            t.Name = name;
            t.phase = Phase;
            triggers.Add(t);
            return t;
        }

        /// <summary>Once <paramref name="when"/> holds (asked every tick: keep it cheap, no allocation).</summary>
        public Trigger When(string name, Func<bool> when, Action act) => Lay(name, new Trigger { when = when, act = act });
        /// <summary>Every tick to the end, whatever the phase (a counter, a clock): cheap, no allocation.</summary>
        public void Each(Action act) => each.Add(act);
        /// <summary>At a match time.</summary>
        public Trigger At(string name, float seconds, Action act) => When(name, () => World.time >= seconds, act);
        /// <summary>That long from now.</summary>
        public Trigger After(string name, float seconds, Action act) => At(name, World.time + seconds, act);
        /// <summary>On an event of the world's that <paramref name="match"/> takes (null: any of its kind).</summary>
        public Trigger On(string name, GameEventKind kind, Func<GameEvent, bool> match, Action<GameEvent> act) =>
            Lay(name, new Trigger { onEvent = true, kind = kind, match = match, actOn = act });
        /// <summary>When the one known by this role falls. A second one laid down for the same role needs a name of its own.</summary>
        public Trigger OnFall(string role, Action act, string name = null) =>
            On(name ?? "fall." + role, GameEventKind.Death, e => e.unit != null && ReferenceEquals(e.unit, Role(role)), _ => act());

        /// <summary>At an hour of the night. It fires with the bell itself, so it holds whatever time the sky was given.</summary>
        public Trigger AtSky(string name, SkyHour hour, Action act) => On(name, GameEventKind.Quenching, e => e.index == (int)hour, _ => act());

        /// <summary>The match time of an hour, for an objective's clock; 0 when this night has no such hour.</summary>
        public float SkyTime(SkyHour hour)
        {
            var n = World.Night;
            if (!n.night) return 0f;
            switch (hour)
            {
                case SkyHour.FirstStar: return n.FirstStar;
                case SkyHour.Darkening: return n.quenching ? n.darkeningAt : 0f;
                case SkyHour.Lauds: return n.quenching ? n.LaudsAt : 0f;
                default: return n.liturgy ? n.liturgyAt : 0f;
            }
        }

        /// <summary>A new part of the field: triggers of the part before that have not fired are gone.</summary>
        public void Enter(string phase, Action begin = null)
        {
            string old = Phase;
            if (old.Length > 0)
                foreach (var t in triggers) if (t.phase == old && t.Fired == 0) t.phase = null;
            Phase = phase ?? "";
            begin?.Invoke();
        }

        // ---------------------------------------------------------------- units
        /// <summary>The unit a mission knows by this name, up or fallen (null: never on this field).</summary>
        public Unit Role(string role) => role != null && roles.TryGetValue(role, out var u) ? u : null;
        public bool Stands(string role) { var u = Role(role); return u != null && Unit.Live(u) && !u.deserted; }

        /// <summary>This one goes onto the company's roll after a win, whatever the rank.</summary>
        public void Keep(string role) => kept.Add(role);

        /// <summary>Puts a force down now ("down the lift").</summary>
        public List<Unit> Arrive(int team, Force f)
        {
            var got = new List<Unit>(f.count);
            int missed = World.Field(team, f, got);
            if (missed > 0) dir.Fault($"{missed} of {f.count} {f.type} found no room");
            if (f.role != null && got.Count > 0) roles[f.role] = got[0];
            return got;
        }

        /// <summary>How many of a side stand (deserters and the wounded do not); a type, or all that fight.</summary>
        public int Standing(int team, UnitType type = UnitType.None)
        {
            int n = 0;
            var units = World.units;
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (u == null || u.dying || u.team != team || u.deserted || u.wounded) continue;
                if (type != UnitType.None ? u.Type == type : u.def.IsArmy) n++;
            }
            return n;
        }

        /// <summary>Anyone of a side within a distance of a place, up and loyal.</summary>
        public bool AnyNear(int team, Vector2 at, float radius)
        {
            var units = World.units;
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (u == null || u.dying || u.team != team || u.deserted || u.wounded || u.def.building) continue;
                if ((u.pos - at).sqrMagnitude <= radius * radius) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- the staff across
        /// <summary>The staff across, for OrderHold, OrderStrike, OrderGuard and OrderFree (AI/Commander.Orders).</summary>
        public Commander Staff => dir.Boot.AI;

        // ---------------------------------------------------------------- telling
        /// <summary>A line on the dialogue strip, queued behind the ones before it. <paramref name="hold"/>: the game waits on
        /// it (a mission's one or two turns, no more).</summary>
        public void Say(string speaker, string key, bool hold = false, params (string, object)[] slots) =>
            dir.Say(speaker, Text(key, slots), hold);

        /// <summary>A word on the field net: the usual notice, its heading and text from the table.</summary>
        public void Net(string key, Vector2? at = null, params (string, object)[] slots) => dir.Net(Text(key, slots), at);

        // ---------------------------------------------------------------- teaching
        /// <summary>A brief line at the control it is about, until the next one or <see cref="HintOff"/>.</summary>
        public void Hint(string key, HintAt at = HintAt.Screen, CardKind kind = CardKind.None, UnitType type = UnitType.None, BuildMenu menu = BuildMenu.None) =>
            dir.Hint(new ControlHint { text = Text(key), at = at, kind = kind, type = type, menu = menu });
        /// <summary>The same, round a place on the field.</summary>
        public void Hint(string key, Vector2 place, float radius) =>
            dir.Hint(new ControlHint { text = Text(key), at = HintAt.Field, place = World.Map.Ground(place), radius = radius });
        public void HintOff() => dir.Hint(default);

        /// <summary>The player's hand (what is selected, which card is open); null when a staff plays this side: a step
        /// that asks for a click has to open by what stands on the field too.</summary>
        public PlayerController Player => dir.Player;

        /// <summary>A walk on foot before the field goes on: the match stands meanwhile. <paramref name="then"/> runs in the tick
        /// after it, at once when nobody plays by hand.</summary>
        public void Walk(IWalkScene walk, Action then) => dir.Walk(walk, then);

        /// <summary>The two seams' counter: shares drawn, 0..1. Shown from the first call on.</summary>
        public void Seams(float ours, float twin) => dir.Seams(ours, twin);

        // ---------------------------------------------------------------- the end
        /// <summary>The field is won and only the last words are still to come: nothing loses it any more.</summary>
        public void WinIn(float seconds)
        {
            if (decided) return;
            decided = true;
            After("over", seconds, Win);
        }
        bool decided;

        public void Win()
        {
            if (World.winner >= 0) return;
            foreach (var o in objectives) if (!o.Optional && o.Open) o.Done = true;
            dir.ObjectivesChanged();
            World.winner = Us;
        }

        /// <summary>The field is lost, and why (a line of the mission's text).</summary>
        public void Lose(string key)
        {
            if (World.winner >= 0 || decided) return;
            lossKey = key;
            foreach (var o in objectives) if (!o.Optional && o.Open) o.Failed = true;
            dir.ObjectivesChanged();
            World.winner = Across;
        }
    }
}
