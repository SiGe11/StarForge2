// WoundTrials.cs -- checks for the wounds, the field hospital and the field celebrants (World/GameWorld.Wounds,
// GameWorld.Celebrants, AI/Commander.Wounds; design: Art/Source/staged/wounds/DESIGN.md). Editor, play mode:
//   Tools/editor.sh call StarForge.EditorTools.WoundTrials.Field
//   Tools/editor.sh wait StarForge.EditorTools.WoundTrials.FieldReport
// WoundTrials.Now answers at once with the running match's counters (any match, an evaluation's too).
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using StarForge.AI;
using StarForge.Sim;
using StarForge.World;

namespace StarForge.EditorTools
{
    public static class WoundTrials
    {
        /// <summary>Eight Troopers a side attack-move at each other on an open field, each side with a field
        /// hospital 30-40 m behind it, Commanders held. Targets: of lethal hits on soldiers about 35-45% wound
        /// (rounds 45%, bursts 25%); comrades and celebrants drag men in, men are mended back at half health;
        /// no unit ever holds a wounded man or a field hospital as its target (0 frames); an attack order on a
        /// hospital is refused; 0 exceptions (read the log).</summary>
        public static string Field() => Stage<WoundFieldTrial>("WoundField");
        public static string FieldReport() => Report<WoundFieldTrial>();

        /// <summary>The field hospital's cap and Dismantle (the user's, 2026-12-02), by base 0 with the Commanders held.
        /// Targets: a third hospital refused while two stand; Dismantle on a finished one gives back half its cost; the
        /// man on its pallet is set down by the door still wounded (not mending, no hospital); one being pitched is not
        /// dismantled; a new one may be pitched once one is struck; through the player's card (the user's, 2026-12-03):
        /// a greyed hospital or Mech Bay card starts no placement, Dismantle takes X twice (armed for that selection,
        /// for `DismantleConfirmFor` real seconds); 0 exceptions (read the log).</summary>
        public static string Dismantle() => Stage<WoundDismantleTrial>("WoundDismantle");
        public static string DismantleReport() => Report<WoundDismantleTrial>();

        /// <summary>The running match's counters, at once.</summary>
        public static string Now()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var w = GameWorld.Instance;
            return w == null || !w.running ? "no match running" : WoundFieldTrial.Counters(w, null);
        }

        static string Stage<T>(string name) where T : BugTrial
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<T>();
            if (old != null) Object.Destroy(old.gameObject);
            new GameObject(name + "Trial").AddComponent<T>();
            return $"staging; call {name}Report in about two minutes";
        }

        static string Report<T>() where T : BugTrial
        {
            var r = Object.FindAnyObjectByType<T>();
            return r == null ? "no trial running" : r.report;
        }
    }

    public sealed class WoundDismantleTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            if (GameWorld.LegacyWounds) { report = "LegacyWounds is on: nothing to measure"; yield break; }
            HoldStatics();
            report = "running: placing";
            const int T = 0;
            if (world.HospitalsOf(T) != 0) { report = "a hospital already stands for side 0: run on a fresh match"; yield break; }
            Vector2 home = map.StartPos(T);
            // A Garrison (the hospital's requirement) and three hospital sites, 11 m apart, all near base 0.
            Vector2 garrison = default;
            bool haveGarrison = false;
            var spots = new List<Vector2>();
            for (int k = 0; k < 600 && (!haveGarrison || spots.Count < 3); k++)
            {
                float a = k * 0.61f, r = 12f + (k / 12) * 1.0f;
                if (r > 45f) break;
                Vector2 p = home + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (!haveGarrison) { if (world.CanPlace(UnitType.Garrison, p)) { garrison = p; haveGarrison = true; } continue; }
                if (!world.CanPlace(UnitType.FieldHospital, p) || !world.NearOwnWorks(T, p) || (p - garrison).magnitude < 12f) continue;
                bool apart = true;
                foreach (var q in spots) if ((q - p).magnitude < 11f) apart = false;
                if (apart) spots.Add(p);
            }
            if (!haveGarrison || spots.Count < 3) { report = $"room near base 0: garrison {haveGarrison}, hospital sites {spots.Count} of 3"; yield break; }
            Put(UnitType.Garrison, T, garrison, true);
            var a0 = Put(UnitType.FieldHospital, T, spots[0], true);
            var b0 = Put(UnitType.FieldHospital, T, spots[1], true);
            Unit dig = null;
            foreach (var u in world.units) if (Unit.Live(u) && u.team == T && u.def.builder && !u.deserted) { dig = u; break; }
            if (dig == null) { report = "no Digger of side 0"; yield break; }
            world.factions[T].ore += 1000;
            var sel = new List<Unit> { dig };
            yield return null;
            yield return null;
            var sb = new StringBuilder();
            int fails = 0;
            void Check(bool ok, string what) { if (!ok) fails++; sb.Append(ok ? "ok   " : "FAIL ").Append(what).Append('\n'); }

            // 1. The cap: a third refused while two stand.
            int ore = world.factions[T].ore;
            bool third = world.CmdBuild(sel, UnitType.FieldHospital, spots[2]);
            Check(!third && world.HospitalsOf(T) == 2 && world.factions[T].ore == ore,
                $"third hospital while two stand: {(third ? "built" : "refused")} ('{world.lastRefusal}'), standing {world.HospitalsOf(T)}, ore {world.factions[T].ore - ore:+0;-0;0}");

            // 2. A man on a pallet of the first, then Dismantle.
            Vector2 door = world.HospitalDoor(a0);
            var man = Put(UnitType.Trooper, T, door, true);
            yield return null;
            yield return null;
            bool struck = world.WoundForTrial(man);
            typeof(GameWorld).GetMethod("HandOver", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(world, new object[] { man, a0 });
            yield return null;
            Check(struck && man.woundStage == WoundStage.Mending && man.bed >= 0 && man.hospital == a0,
                $"man on a pallet before: struck {struck}, stage {man.woundStage}, bed {man.bed}");
            ore = world.factions[T].ore;
            int debrisBefore = StarForge.View.DebrisBurst.Active.Count;
            bool dis = world.CmdDismantle(a0);
            int back = world.factions[T].ore - ore;
            int want = Mathf.RoundToInt(Defs.Get(UnitType.FieldHospital).cost * GameWorld.DismantleRefund);
            Check(dis && back == want, $"dismantle: {(dis ? "done" : "refused")}, ore back {back} (want {want})");
            yield return null;
            float fromDoor = (man.pos - door).magnitude;
            Check(Unit.Live(man) && man.wounded && man.woundStage != WoundStage.Mending && man.hospital != a0 && fromDoor < 2.5f,
                $"man after: live {Unit.Live(man)}, wounded {man.wounded}, stage {man.woundStage}, hospital {(man.hospital == null ? "none" : man.hospital == a0 ? "the struck one" : "another")}, {fromDoor:0.0} m from the door");
            Check(!Unit.Live(a0) && world.HospitalsOf(T) == 1, $"struck one gone: live {Unit.Live(a0)}, standing {world.HospitalsOf(T)}");
            Check(!world.CmdDismantle(dig) && !world.CmdDismantle(null) && !world.CmdDismantle(a0) && !world.CmdDismantle(man),
                "dismantle on a Digger, nothing, the struck one again or a wounded man refused");
            yield return Wait(0.6f);
            Check(StarForge.View.DebrisBurst.Active.Count == debrisBefore, $"struck tent lowered, not blown apart: debris bursts {StarForge.View.DebrisBurst.Active.Count - debrisBefore} (want 0)");

            // 3. With one struck, another may be pitched; one being pitched is not dismantled.
            yield return Wait(2f);
            ore = world.factions[T].ore;
            bool again = world.CmdBuild(sel, UnitType.FieldHospital, spots[2]);
            Unit pitching = null;
            foreach (var u in world.units) if (Unit.Live(u) && u.team == T && u.Spared && !u.Complete) pitching = u;
            Check(again && pitching != null && world.HospitalsOf(T) == 2, $"after one struck a new one: {(again ? "pitched" : "refused '" + world.lastRefusal + "'")}, standing {world.HospitalsOf(T)}");
            Check(pitching != null && !world.CmdDismantle(pitching), "one being pitched not dismantled");
            if (pitching != null) world.CmdCancelConstruction(pitching);
            Check(Unit.Live(b0) && b0.Complete, "the other hospital untouched");

            // 4. The player's card: greyed build cards start nothing; Dismantle takes X twice.
            var pc = Object.FindAnyObjectByType<StarForge.View.PlayerController>();
            if (pc == null || pc.team != T || !pc.CanCommand)
            {
                Check(false, $"card part: no player controller for side 0 that may command (found {pc != null}, spectate {StarForge.Game.MatchSettings.spectate})");
                report = (fails == 0 ? "PASS" : $"FAIL {fails}") + " WoundDismantle:\n" + sb;
                yield break;
            }
            var c0 = Put(UnitType.FieldHospital, T, spots[0], true);
            yield return null;
            yield return null;
            var said = new List<string>();
            void Heard(GameEvent e) { if (e.team == T && (e.kind == GameEventKind.Refused || e.kind == GameEventKind.Notice)) said.Add(e.text); }
            world.Event += Heard;
            var cards = new List<StarForge.View.CardAction>();
            StarForge.View.CardAction? CardOf(StarForge.View.CardKind kind, UnitType type)
            {
                pc.BuildCard(cards);
                foreach (var c in cards) if (c.kind == kind && (type == UnitType.None || c.type == type)) return c;
                return null;
            }
            try
            {
                pc.SelectOnly(dig);
                pc.Execute(new StarForge.View.CardAction { kind = StarForge.View.CardKind.BuildMenu, menu = StarForge.View.BuildMenu.Advanced });
                var hc = CardOf(StarForge.View.CardKind.Build, UnitType.FieldHospital);
                said.Clear();
                if (hc != null) pc.Execute(hc.Value);
                Check(hc != null && !hc.Value.enabled && pc.PlacingType == UnitType.None && said.Count == 1,
                    $"greyed hospital card ({world.HospitalsOf(T)} standing): enabled {hc?.enabled}, placing {pc.PlacingType}, said '{string.Join("|", said)}'");
                bool bayWas = world.factions[T].bayPlaced;
                world.factions[T].bayPlaced = true;
                var bc = CardOf(StarForge.View.CardKind.Build, UnitType.MechBay);
                said.Clear();
                if (bc != null) pc.Execute(bc.Value);
                world.factions[T].bayPlaced = bayWas;
                Check(bc != null && !bc.Value.enabled && pc.PlacingType == UnitType.None && said.Count == 1,
                    $"greyed Mech Bay card (one raised): enabled {bc?.enabled}, placing {pc.PlacingType}, said '{string.Join("|", said)}'");
                var ac = CardOf(StarForge.View.CardKind.Build, UnitType.Armory);
                if (ac != null) pc.Execute(ac.Value);
                Check(ac != null && ac.Value.enabled && pc.PlacingType == UnitType.Armory, $"an open card still places: Armory enabled {ac?.enabled}, placing {pc.PlacingType}");
                pc.Execute(new StarForge.View.CardAction { kind = StarForge.View.CardKind.CancelPlacement });
                pc.Execute(new StarForge.View.CardAction { kind = StarForge.View.CardKind.MenuBack });

                // X once arms, X again strikes.
                pc.SelectOnly(b0);
                var d1 = CardOf(StarForge.View.CardKind.Dismantle, UnitType.None);
                said.Clear();
                if (d1 != null) pc.Execute(d1.Value);
                yield return null;
                var d2 = CardOf(StarForge.View.CardKind.Dismantle, UnitType.None);
                Check(d1 != null && d2 != null && Unit.Live(b0) && said.Count == 1 && d2.Value.title != d1.Value.title,
                    $"first X arms: b0 live {Unit.Live(b0)}, said '{string.Join("|", said)}', card '{d1?.title}' -> '{d2?.title}'");
                if (d2 != null) pc.Execute(d2.Value);
                yield return null;
                Check(!Unit.Live(b0), $"second X strikes: b0 live {Unit.Live(b0)}");

                // Armed on one, another selected: arms afresh, strikes nothing.
                var e0 = Put(UnitType.FieldHospital, T, spots[1], true);
                yield return null;
                yield return null;
                pc.SelectOnly(c0);
                var x = CardOf(StarForge.View.CardKind.Dismantle, UnitType.None);
                if (x != null) pc.Execute(x.Value);
                pc.SelectOnly(e0);
                x = CardOf(StarForge.View.CardKind.Dismantle, UnitType.None);
                if (x != null) pc.Execute(x.Value);
                yield return null;
                Check(x != null && Unit.Live(c0) && Unit.Live(e0), $"armed on one, X on another: both stand ({Unit.Live(c0)}, {Unit.Live(e0)})");

                // The window ends: X after it arms again.
                yield return new WaitForSecondsRealtime(StarForge.View.PlayerController.DismantleConfirmFor + 0.4f);
                x = CardOf(StarForge.View.CardKind.Dismantle, UnitType.None);
                if (x != null) pc.Execute(x.Value);
                yield return null;
                Check(Unit.Live(e0), $"X after {StarForge.View.PlayerController.DismantleConfirmFor:0} s: arms again, e0 live {Unit.Live(e0)}");
                x = CardOf(StarForge.View.CardKind.Dismantle, UnitType.None);
                if (x != null) pc.Execute(x.Value);
                yield return null;
                Check(!Unit.Live(e0) && Unit.Live(c0), $"and X again strikes it: e0 live {Unit.Live(e0)}, c0 live {Unit.Live(c0)}");
            }
            finally { world.Event -= Heard; }
            report = (fails == 0 ? "PASS" : $"FAIL {fails}") + " WoundDismantle:\n" + sb;
        }
    }

    public sealed class WoundFieldTrial : BugTrial
    {
        int[] before;
        int badTargets, mendedSeen, deaths;
        float mendedHp;

        static int[] Snap(GameWorld w) => new[] { w.Wounded, w.KilledOutright, w.BledOut, w.FinishedWounded, w.Crawled, w.AidsBegun,
            w.DragsTaken, w.DragsDone, w.MendedBack, w.CelebrantTends, w.CelebrantTendsEnemy, w.CelebrantDragsDone, w.CelebrantHits, w.CelebrantsFell };

        internal static string Counters(GameWorld w, int[] from)
        {
            var n = Snap(w);
            if (from != null) for (int i = 0; i < n.Length; i++) n[i] -= from[i];
            int lethal = n[0] + n[1];
            return $"lethal hits on soldiers {lethal}: wounded {n[0]} ({(lethal > 0 ? 100f * n[0] / lethal : 0f):0}%, target 35-45), outright {n[1]}; " +
                   $"bled out {n[2]}, finished {n[3]}, crawled {n[4]}; comrades: aids {n[5]}, took hold {n[6]}, brought in {n[7]}; mended back {n[8]}; " +
                   $"celebrants: tends {n[9]} (enemy {n[10]}), brought in {n[11]}, hits {n[12]}, fell {n[13]}; out now {CelebrantsOut(w)}, wounded lying now {w.WoundedNow.Count}, hospitals {w.Hospitals.Count}; " +
                   $"fetches ended (match so far): gone {w.AidEnds[0]}, new order {w.AidEnds[1]}, fire {w.AidEnds[2]}, no hospital {w.AidEnds[3]}, stuck {w.AidEnds[4]}, handed over {w.AidEnds[5]}, struck {w.AidEnds[6]}, deserted {w.AidEnds[7]}";
        }

        static int CelebrantsOut(GameWorld w)
        {
            int k = 0;
            foreach (var c in w.celebrants) if (c.Out && !c.atCamp) k++;
            return k;
        }

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            if (GameWorld.LegacyWounds) { report = "LegacyWounds is on: nothing to measure"; yield break; }
            HoldStatics();
            var rng = new System.Random(2511);
            report = "running: placing";
            // Far from both bases: with the Commanders held, a squad on attack-move razed the undefended base nearest
            // its field and ended the match at 62 s (2026-11-25).
            Vector2 at = default, dir = default;
            bool fieldA = false;
            for (int k = 0; k < 40 && !fieldA; k++)
                if (FindField(rng, out at, out dir) && (at - map.StartPos(0)).magnitude > 95f && (at - map.StartPos(1)).magnitude > 95f) fieldA = true;
            if (!fieldA) { report = "no open field found 95 m from both bases"; yield break; }
            Vector2 side = new Vector2(-dir.y, dir.x);
            // A hospital behind each line (forward hospitals: the drags are short enough to watch).
            var hosp = new Unit[2];
            for (int t = 0; t < 2; t++)
            {
                Vector2 back = t == 0 ? -dir : dir;
                for (int k = 0; k < 120 && hosp[t] == null; k++)
                {
                    float a = k * 0.5236f, r = 4f + (k / 12) * 3f;   // a spiral round the point 32 m behind the line
                    Vector2 p = at + back * 32f + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (world.CanPlace(UnitType.FieldHospital, p)) hosp[t] = Put(UnitType.FieldHospital, t, p, true);
                }
            }
            if (hosp[0] == null || hosp[1] == null) { report = "no room for the two hospitals"; yield break; }
            var men = new List<Unit>[] { new List<Unit>(), new List<Unit>() };
            for (int t = 0; t < 2; t++)
                for (int i = 0; i < 8; i++)
                {
                    Vector2 p = at + (t == 0 ? -dir : dir) * (14f + (i / 4) * 2f) + side * ((i % 4) - 1.5f) * 2f;
                    men[t].Add(Put(UnitType.Trooper, t, p, true));
                }
            yield return null;
            yield return null;
            before = Snap(world);
            ListenWhileHeld(e =>
            {
                if (e.kind == GameEventKind.Mended && e.unit != null) { mendedSeen++; mendedHp += e.unit.hp / Mathf.Max(1f, e.unit.MaxHp); }
                if (e.kind == GameEventKind.Death && e.unit != null && e.unit.def.bodyRadius > 0f) deaths++;
            });
            world.CmdMove(men[0], at + dir * 20f, true);
            world.CmdMove(men[1], at - dir * 20f, true);
            float until = world.time + 210f;
            bool askedAttack = false;
            Unit tester = null;
            string attackLine = "attack order on a hospital: not tried (no man of side 0 standing at 150 s)";
            while (world.time < until)
            {
                if (!ReferenceEquals(GameWorld.Instance, world)) { incomplete = "the world was replaced"; break; }
                foreach (var u in world.units)
                    if (Unit.Live(u) && Unit.Live(u.target) && (u.target.wounded || u.target.Spared)) badTargets++;
                if (!askedAttack && world.time > until - 60f)
                {
                    askedAttack = true;
                    foreach (var u in men[0]) if (Unit.Live(u) && !u.wounded && u.aiding == null) { tester = u; break; }
                    if (tester != null && Unit.Live(hosp[1])) world.CmdAttack(new List<Unit> { tester }, hosp[1]);
                }
                if (askedAttack && tester != null && attackLine.StartsWith("attack order on a hospital: not"))
                    attackLine = $"attack order on a hospital: {(Unit.Live(tester) && tester.target == hosp[1] ? "TAKEN (fault)" : "refused")}";
                report = $"running: {until - world.time:0} s left; {Counters(world, before)}";
                yield return null;
            }
            var sb = new StringBuilder();
            sb.AppendLine($"WoundField: 8 v 8 Troopers, hospitals {(hosp[0].pos - at).magnitude:0} m behind each line, 210 s at 3x");
            sb.AppendLine(Counters(world, before));
            sb.AppendLine($"mended stood at {(mendedSeen > 0 ? mendedHp / mendedSeen : 0f):0.00} of their health (target 0.50); soldiers' deaths {deaths}");
            sb.AppendLine($"frames a unit held a wounded man or a hospital as its target: {badTargets} (target 0)");
            sb.AppendLine(attackLine);
            int left0 = 0, left1 = 0, w0 = 0, w1 = 0;
            foreach (var u in men[0]) if (Unit.Live(u)) { if (u.wounded) w0++; else left0++; }
            foreach (var u in men[1]) if (Unit.Live(u)) { if (u.wounded) w1++; else left1++; }
            sb.AppendLine($"standing at the end {left0} / {left1}, wounded still {w0} / {w1}, hospitals standing {(Unit.Live(hosp[0]) ? 1 : 0)} / {(Unit.Live(hosp[1]) ? 1 : 0)}");
            ClearSpawned();
            yield return null;

            // Part B, staged: three of six idle Troopers struck down 18 m from their hospital, no enemy near, and a
            // lone man 35 m off to the side, out of his comrades' reach (the celebrants' to fetch).
            report = "running: part B";
            Vector2 at2 = default, dir2 = default;
            bool found = false;
            for (int k = 0; k < 30 && !found; k++)
                if (FindField(rng, out at2, out dir2) && (at2 - at).magnitude > 80f &&
                    (at2 - map.StartPos(0)).magnitude > 95f && (at2 - map.StartPos(1)).magnitude > 95f) found = true;
            if (!found) { sb.Append("part B: no second field"); report = sb.ToString(); yield break; }
            Vector2 side2 = new Vector2(-dir2.y, dir2.x);
            Unit hb = null;
            for (int k = 0; k < 120 && hb == null; k++)
            {
                float a = k * 0.5236f, r = 6f + (k / 12) * 3.5f;   // a spiral out to ~40 m, twelve bearings a turn
                Vector2 p = at2 + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (world.CanPlace(UnitType.FieldHospital, p)) hb = Put(UnitType.FieldHospital, 0, p, true);
            }
            if (hb == null) { sb.Append("part B: no room for the hospital"); report = sb.ToString(); yield break; }
            var crew = new List<Unit>();
            Vector2 off = (at2 - hb.pos).sqrMagnitude > 1f ? (at2 - hb.pos).normalized : dir2;
            Vector2 crewAt = world.NearestReachable(hb.pos, hb.pos + off * 16f);
            for (int i = 0; i < 6; i++) crew.Add(Put(UnitType.Trooper, 0, crewAt + new Vector2(-off.y, off.x) * (i - 2.5f) * 2f, true));
            var lone = Put(UnitType.Trooper, 0, world.NearestReachable(hb.pos, crewAt + new Vector2(-off.y, off.x) * 35f), true);
            yield return null;
            yield return null;
            var b0 = Snap(world);
            mendedSeen = 0; mendedHp = 0f;
            var struck = new List<Unit> { crew[0], crew[2], crew[4], lone };
            int forced = 0;
            for (int i = 0; i < struck.Count; i++) if (world.WoundForTrial(struck[i], i == 3 ? 400f : 150f)) forced++;
            float until2 = world.time + 200f;
            while (world.time < until2)
            {
                if (!ReferenceEquals(GameWorld.Instance, world)) { incomplete = "the world was replaced in part B"; break; }
                foreach (var u in world.units)
                    if (Unit.Live(u) && Unit.Live(u.target) && (u.target.wounded || u.target.Spared)) badTargets++;
                int open = 0;
                foreach (var u in struck) if (Unit.Live(u) && u.wounded) open++;
                report = $"running: part B, {until2 - world.time:0} s left, {open} still down; {Counters(world, b0)}";
                if (open == 0) break;
                yield return null;
            }
            sb.AppendLine($"part B (struck down by trial: {forced} of 4; 3 among 6 idle comrades 12 m before their hospital, 1 alone 35 m aside): {Counters(world, b0)}");
            var fates = new StringBuilder();
            foreach (var u in struck)
                fates.Append(!Unit.Live(u) ? "dead " : u.wounded ? $"{u.woundStage.ToString().ToLowerInvariant()} " : $"mended({u.hp / Mathf.Max(1f, u.MaxHp):0.00}) ");
            sb.AppendLine($"  their fates: {fates}(target: the three mended at 0.50; the lone man brought in by a celebrant or crawled)");
            sb.Append($"  frames a unit held a wounded man or a hospital as its target, both parts: {badTargets} (target 0)");
            report = sb.ToString();
        }
    }
}
