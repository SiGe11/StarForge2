// MissionDirector.cs -- runs one mission on the field (docs/campaign/campaign-design.md, section 8.2). Made by
// GameBootstrap.StartMatch when a mission waits, ticked by it after the night and before the staff, gone with the match.
// It puts the company's roll down, asks the triggers, tells the HUD, and at a win writes the result into the campaign.
// What is written: only a field the player commanded. A spectated or proxy-played one, one under the cheat's mark and a
// loss leave the roll, the counters and the fallen as they were (a lost mission is fought again); a loss counts a play.
// A mission already won is a replay: it brings the roll as that then stood and adds its time and its optionals, no more.
using System;
using System.Collections.Generic;
using StarForge.Game;
using StarForge.Sim;
using StarForge.UI;
using StarForge.View;
using StarForge.World;
using UnityEngine;

namespace StarForge.Campaign
{
    public sealed class MissionDirector : IDisposable
    {
        public readonly GameBootstrap Boot;
        public readonly GameWorld World;
        public readonly Mission Mission;
        public readonly CampaignData Data;
        public readonly MissionRun Run;

        /// <summary>What went wrong in the mission's own set-up or triggers (CampaignTrials: 0).</summary>
        public readonly List<string> Faults = new List<string>();
        /// <summary>The result was written into the campaign.</summary>
        public bool Recorded { get; private set; }
        public string LossText => Run.lossKey != null ? Run.Text(Run.lossKey) : null;

        // The roll's soldiers and the mission's named ones on this field, by unit.
        readonly Dictionary<Unit, CampaignSoldier> company = new Dictionary<Unit, CampaignSoldier>();
        readonly Dictionary<Unit, int> struckDown = new Dictionary<Unit, int>();
        readonly CampaignSoldier[] brought;
        readonly List<CampaignFallen> fell = new List<CampaignFallen>();
        int soldiersLost;
        bool begun, ended, objectivesDirty;
        HUDController hud;
        readonly List<ObjectiveLine> lines = new List<ObjectiveLine>();

        public MissionDirector(GameBootstrap boot, Mission mission, CampaignData data)
        {
            Boot = boot;
            World = boot.world;
            Mission = mission;
            Data = data;
            Run = new MissionRun(this);
            brought = data.Won(mission.Id) ? data.ResultOf(mission.Id).roll : data.roll;
        }

        internal void Fault(string what)
        {
            Faults.Add(what);
            Debug.LogError($"[StarForge] mission {Mission.Id}: {what}");
        }

        /// <summary>The start forces, then the company's roll: after the bases, before the staffs are made, so they count
        /// their armies from the start.</summary>
        public void PlaceForces()
        {
            for (int t = 0; t < 2; t++)
            {
                foreach (var f in World.Rules.Side(t).forces) Run.Arrive(t, f);
                if (World.Rules.Side(t).knight is (string pilot, string callsign, string order) && World.factions[t].design != null)
                {
                    var d = World.factions[t].design;   // only who he is: his Mech is still fitted for the field at the drop
                    d.pilot = pilot; d.callsign = callsign; d.order = order;
                }
            }
            if (!Mission.BringsRoll) return;
            foreach (var s in brought)
            {
                var type = (UnitType)s.type;
                int wing = WingCreed.WingOf(type);
                if (wing >= 0 && Wings.Of(MissionRun.Us) != wing) type = UnitType.Trooper;   // no company its wing does not raise
                // A role the mission has put down itself is not brought a second time: that one is this soldier.
                Unit u = s.role != "" ? Run.Role(s.role) : null;
                if (u == null)
                {
                    var got = Run.Arrive(MissionRun.Us, new Force(type, 1, RollSpot(company.Count), s.rank, s.role != "" ? s.role : null));
                    if (got.Count == 0) continue;
                    u = got[0];
                }
                else if (s.rank > u.rank) { u.rank = s.rank; u.hp = u.MaxHp; }
                u.kills = s.kills;
                if (s.capeAt != "" || (s.role == "" && s.rank >= 2)) u.carriedCape = true;
                company[u] = s;
                Season.GiveIron(u.id, s);
                if (s.role != "") Run.Keep(s.role);
            }
        }

        // A fan 14 m before the base, as a season's veterans stand.
        Vector2 RollSpot(int i)
        {
            Vector2 home = World.Map.StartPos(0), toward = World.Map.StartPos(1) - home;
            float a = Mathf.Atan2(toward.y, toward.x) + (i - (brought.Length - 1) * 0.5f) * 0.35f;
            return home + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 18f;
        }

        public void Begin()
        {
            World.Event += OnEvent;
            begun = true;
            hud = UnityEngine.Object.FindAnyObjectByType<HUDController>();
            Player = MatchSettings.spectate ? null : UnityEngine.Object.FindAnyObjectByType<PlayerController>();
            try { Mission.Run(Run); }
            catch (Exception e) { Fault("Run threw " + e); }
            Show();
        }

        public void Dispose()
        {
            if (begun) World.Event -= OnEvent;
            begun = false;
            if (OnFoot != null) walk.Abandon();
            walk = null;
            if (hud != null) hud.ClearMission();
            hud = null;
        }

        // ---------------------------------------------------------------- every tick
        void OnEvent(GameEvent e)
        {
            if (ended) return;
            Tally(e);
            for (int i = 0; i < Run.triggers.Count; i++)
            {
                var t = Run.triggers[i];
                if (!t.onEvent || t.due || t.Fired > 0 || t.phase == null || t.kind != e.kind) continue;
                try { if (t.match != null && !t.match(e)) continue; }
                catch (Exception x) { t.phase = null; Fault($"trigger {t.Name} threw while asking: {x}"); continue; }
                t.due = true;
                t.e = e;
            }
        }

        void Tally(GameEvent e)
        {
            if (e.unit == null || e.unit.team != MissionRun.Us) return;
            if (e.kind == GameEventKind.Wounded) struckDown[e.unit] = (struckDown.TryGetValue(e.unit, out int n) ? n : 0) + 1;
            if (e.kind != GameEventKind.Death || e.unit.def == null) return;
            if (e.unit.def.bodyRadius > 0f) soldiersLost++;
            if (fell.Count >= CampaignData.FallenMax || !(company.ContainsKey(e.unit) || RoleOf(e.unit) != null || (e.unit.rank >= 2 && Season.WearsCape(e.unit)))) return;
            var s = Record(e.unit);
            fell.Add(new CampaignFallen
            {
                name = s.names.Length > 0 ? s.names[^1] : "", role = s.role, squad = s.squad, mission = Mission.Id, capeAt = s.capeAt,
                type = s.type, rank = s.rank, kills = s.kills, fields = s.fields, wounds = s.wounds
            });
        }

        string RoleOf(Unit u)
        {
            foreach (var kv in Run.roles) if (ReferenceEquals(kv.Value, u)) return kv.Key;
            return null;
        }

        public void Tick()
        {
            if (!begun || ended) return;
            // By index: a trigger may lay down others, which are asked from the next tick on.
            int n = Run.triggers.Count;
            for (int i = 0; i < n && World.winner < 0; i++) Ask(Run.triggers[i], false);
            for (int i = 0; i < Run.each.Count && World.winner < 0; i++)
                try { Run.each[i](); }
                catch (Exception e) { Run.each.RemoveAt(i--); Fault("a step of every tick threw: " + e); }
            for (int i = 0; i < Run.objectives.Count && World.winner < 0; i++)
            {
                var o = Run.objectives[i];
                if (o.Open && o.until > 0f && World.time >= o.until && o.Optional) Run.Missed(o);   // a primary's time is the mission's to judge
            }
            if (objectivesDirty) Show();
            else if (hud != null) ShowCounts();
        }

        void Ask(Trigger t, bool eventsOnly)
        {
            if (t.Fired > 0 || t.phase == null || (eventsOnly && !t.due)) return;
            try
            {
                if (t.onEvent ? !t.due : !t.when()) return;
                t.Fired++;
                if (t.onEvent) t.actOn(t.e); else t.act();
            }
            catch (Exception e) { t.phase = null; Fault($"trigger {t.Name} threw: {e}"); }
        }

        // ---------------------------------------------------------------- the HUD
        internal void ObjectivesChanged() => objectivesDirty = true;

        void Show()
        {
            objectivesDirty = false;
            if (hud == null) return;
            lines.Clear();
            Objective primary = null;
            foreach (var o in Run.objectives) if (!o.Optional && (primary == null || o.Open || !primary.Open)) primary = o;
            if (primary != null) lines.Add(Line(primary));
            foreach (var o in Run.objectives) if (o.Optional) lines.Add(Line(o));
            hud.ShowObjectives(CampaignText.Get("ui.objective"), CampaignText.Get("ui.optional"), lines);
        }

        ObjectiveLine Line(Objective o) => new ObjectiveLine
        { source = o, text = Run.Text(o.key), optional = o.Optional, done = o.Done, failed = o.Failed, have = o.have, need = o.need, until = o.until };

        // Counts and clocks only: no text is looked up and nothing allocated while they stand still.
        void ShowCounts()
        {
            for (int i = 0; i < lines.Count; i++)
            {
                var l = lines[i];
                var o = (Objective)l.source;
                if (l.have == o.have && l.need == o.need && l.until == o.until) continue;
                l.have = o.have; l.need = o.need; l.until = o.until;
                lines[i] = l;
                hud.UpdateObjective(i, l);
            }
        }

        internal void Say(string speaker, string text, bool hold)
        {
            if (hud == null) return;
            hud.Speak(new SpokenLine
            {
                who = CampaignText.Get("who." + speaker, Data.playerWing), text = text, hold = hold && !MatchSettings.spectate, go = CampaignText.Get("ui.continue"),
                portrait = Resources.Load<Texture2D>("Campaign/Portraits/" + speaker)
            });
        }

        internal void Hint(ControlHint h)
        {
            if (hud == null) return;
            if (string.IsNullOrEmpty(h.text)) hud.ClearHint(); else hud.ShowHint(h);
        }

        internal void Seams(float ours, float twin)
        {
            if (hud == null) return;
            hud.ShowSeams(CampaignText.Get("ui.seam.ours"), CampaignText.Get("ui.seam.twin"), CampaignText.Get("ui.seam.drawn"),
                          FXDirector.TacticalSideOf(MissionRun.Us), FXDirector.TacticalSideOf(MissionRun.Across));
            hud.UpdateSeams(ours, twin);
        }

        /// <summary>The player's own hand, for a mission that teaches by what was done; null in a proxy-played one.</summary>
        internal PlayerController Player { get; private set; }

        PuppetWalk walk;
        /// <summary>The walk going on now; null for none (trials drive it).</summary>
        public PuppetWalk OnFoot => walk != null && !walk.Finished ? walk : null;

        internal void Walk(IWalkScene scene, Action then)
        {
            walk = Player != null && hud != null ? PuppetWalk.Begin(scene, Player, hud, CampaignText.Get("ui.walk.keys"), () => Run.After("walk over", 0f, then), Fault) : null;
            if (walk == null) Run.After("walk over", 0f, then);
        }

        internal void Net(string text, Vector2? at)
        {
            var p = at.HasValue ? World.Map.Ground(at.Value) : World.Map.Ground(World.Map.StartPos(0));
            World.Raise(new GameEvent { kind = GameEventKind.Notice, team = MissionRun.Us, text = text, pos = p });
        }

        // ---------------------------------------------------------------- the end
        /// <summary>From GameBootstrap.EndMatch, before the menu's report reads anything.</summary>
        public void End(int winner)
        {
            if (ended) return;
            ended = true;
            // What happened in the deciding tick still counts (the last tower that was an optional's too). The winner stands:
            // Win and Lose do nothing now.
            for (int i = 0, n = Run.triggers.Count; i < n; i++) Ask(Run.triggers[i], true);
            // The other side may simply have fallen, with the mission's own word still to come.
            foreach (var o in Run.objectives) if (!o.Optional && o.Open) { if (winner == MissionRun.Us) o.Done = true; else o.Failed = true; }
            Show();
            if (hud != null) { hud.ClearSpeech(); hud.ClearHint(); }
            if (MatchSettings.spectate || World.cheated) return;
            var r = Data.Entry(Mission.Id);
            r.plays++;
            if (Boot.AI != null && Boot.AI.Learns) Boot.AI.EndMatch(winner == MissionRun.Across);   // the rival's file; before the note that quotes it
            if (winner == MissionRun.Us)
            {
                bool replay = r.won;
                r.bestTime = replay ? Mathf.Min(r.bestTime, World.time) : World.time;
                r.won = true;
                foreach (var o in Run.objectives)
                    if (o.Optional && o.Done && Array.IndexOf(r.optionals, o.key) < 0) r.optionals = CampaignData.With(r.optionals, o.key);
                if (!replay)
                {
                    r.roll = Data.roll;
                    try { Data.AddNote(Mission.Id, Mission.Note(Run, Boot.AI)); }
                    catch (Exception e) { Fault("no note: " + e); }
                    Data.fieldsDecided++;
                    Data.quenchstoneFed += World.factions[0].oreMined;
                    Data.soldiersLost += soldiersLost;
                    try { CarryRoll(); }
                    catch (Exception e) { Fault("the roll stays as it was: " + e); }   // the win is kept whatever becomes of the roll
                    int room = Mathf.Min(fell.Count, CampaignData.FallenMax - Data.fallen.Length);
                    if (room > 0)
                    {
                        var all = new CampaignFallen[Data.fallen.Length + room];
                        Data.fallen.CopyTo(all, 0);
                        fell.CopyTo(0, all, Data.fallen.Length, room);
                        Data.fallen = all;
                    }
                }
            }
            Recorded = Data.Save() || Data.transient;
        }

        /// <summary>Who goes on: those the mission keeps by name, then the caped by rank and kills, six in all. Loyal, and up as
        /// a season's; one kept by name goes on wounded too (the field is won, they are carried off it). Where the roll stayed behind, it is left as it is.</summary>
        void CarryRoll()
        {
            if (!Mission.BringsRoll) return;
            var found = new List<(Unit u, bool named)>();
            foreach (var u in World.units)
            {
                if (u == null || u.team != MissionRun.Us || u.dying || u.hp <= 0f || u.deserted) continue;
                string role = RoleOf(u);
                bool named = role != null && Run.kept.Contains(role);
                if ((u.wounded && !named) || !CampaignData.MayStand(u.Type, u.rank, named ? role : "") || (!named && !Season.WearsCape(u))) continue;
                found.Add((u, named));
            }
            found.Sort((a, b) => a.named != b.named ? (a.named ? -1 : 1) : a.u.rank != b.u.rank ? b.u.rank.CompareTo(a.u.rank)
                               : a.u.kills != b.u.kills ? b.u.kills.CompareTo(a.u.kills) : a.u.id.CompareTo(b.u.id));
            var roll = new CampaignSoldier[Mathf.Min(found.Count, CampaignData.RollMax)];
            for (int i = 0; i < roll.Length; i++) roll[i] = Record(found[i].u);
            Data.roll = roll;
        }

        CampaignSoldier Record(Unit u)
        {
            company.TryGetValue(u, out var was);
            string role = RoleOf(u);
            var s = new CampaignSoldier
            {
                type = (int)u.Type, rank = u.rank, kills = u.kills,
                role = role != null && Run.kept.Contains(role) ? role : "",
                fields = (was?.fields ?? 0) + 1,
                wounds = (was?.wounds ?? 0) + (struckDown.TryGetValue(u, out int n) ? n : 0),
                squad = u.squad != null && !string.IsNullOrEmpty(u.squad.callsign) ? u.squad.callsign : was?.squad ?? "",
                capeAt = !string.IsNullOrEmpty(was?.capeAt) ? was.capeAt : u.rank >= 2 && IronLedger.Wears(u) && Season.WearsCape(u) ? Mission.Id : ""
            };
            if (hud != null && IronLedger.Wears(u))
            {
                s.names = hud.Iron.Names(u, World, out int painted);
                s.paintedAt = painted;
            }
            else if (was != null) { s.names = was.names; s.paintedAt = was.paintedAt; }
            return s;
        }
    }
}
