// GameWorld.Wounds.cs -- wounds, the field hospital and the comrades who drag the wounded in (design:
// Art/Source/staged/wounds/DESIGN.md, the user's calls of 2026-11-25).
// A soldier dealt lethal damage may be struck down instead of killed (TryWound, its own random stream).
// The wound raises no Death event and counts no kill or loss: those come if and when he dies (bled out,
// or finished by a stray round or burst). The guild's field hospital (UnitType.FieldHospital, built by a
// wing's Diggers) mends him back to half strength. A comrade out of the fight drags him there, chosen here
// for both sides alike: the soldier's own judgement, never a Commander's order.
// Lore kept (starforge-lore.md: "The wounded go to field hospitals kept by guild surgeons, neutral like
// the Diggers"): the surgeons are never shown; by custom nobody aims at the hospital, the wounded or the
// field celebrants, folded into Unit.Untargetable, while Damage asks only Unit.Immune.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using StarForge.Sim;
using static StarForge.SFMath;

namespace StarForge.World
{
    public sealed partial class GameWorld
    {
        /// <summary>A/B: soldiers die outright as before; no field celebrants. Cleared at every play entry.</summary>
        public static bool LegacyWounds;
        /// <summary>Set in edit mode before an evaluation (`unity command script eval`): the next play keeps LegacyWounds on
        /// (the A/B against the same tree; play entry clears every other switch). Consumed by that play entry.</summary>
        public static bool LegacyWoundsNextPlay;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetWoundSwitch() { LegacyWounds = LegacyWoundsNextPlay; LegacyWoundsNextPlay = false; }

        // Who is struck down rather than killed: a rifle round 45%, a burst 25%, never by fire, a Mech or
        // a blow over 2.5x what he had left (a cannon shell, a sniper's round into a hurt man).
        public const float WoundRound = 0.45f, WoundBurst = 0.25f, Overkill = 2.5f;
        public const float ShockMin = 3f, ShockMax = 8f, CrawlChance = 0.55f, BleedMin = 120f, BleedMax = 180f;
        // The clips' own paces (build_soldier_rig.py check): the drag 0.91 m/s, the crawl 0.39 at speed 1; a little over
        // so a drag is not a stroll, well under the 1.5-1.8x at which the short steps scurry.
        public const float WoundCrawlSpeed = 0.5f, DragSpeed = 1.1f, MendTime = 25f, MendHp = 0.5f;
        /// <summary>From the dragger's root to the dragged man's: the collar point 0.52 m before the dragger's root
        /// plus the man's root-to-collar lying, 1.64 m (build_soldier_rig.py check, constant over the cycle).</summary>
        public const float DragReach = 2.16f;
        public const int Beds = 4;
        // A comrade goes for a wounded man within AidReach when no armed enemy his side sees is within
        // AidEnemyClear of either, he has not fired, been fired at or hit for AidQuietFor seconds, and his
        // squad keeps two others.
        public const float AidReach = 15f, AidEnemyClear = 25f, AidQuietFor = 6f, AidSuppressionMax = 0.25f, AidLookEvery = 1f;
        /// <summary>No comrade drags a man to a hospital further than this (a long haul strips the line).</summary>
        public const float AidHaulMax = 120f;
        /// <summary>A wounded man's sight: what lies right by him (he gives his side no eyes far into theirs).</summary>
        public const float WoundedSight = 6f;

        [System.NonSerialized] Rng woundRng;
        [System.NonSerialized] float aidNext;
        [System.NonSerialized] bool probing;
        /// <summary>The wounded and the field hospitals, gathered once a tick (the line test reads the wounded per round).</summary>
        [System.NonSerialized] readonly List<Unit> woundedNow = new List<Unit>(32);
        [System.NonSerialized] readonly List<Unit> hospitals = new List<Unit>(4);
        [System.NonSerialized] readonly Dictionary<Unit, Vector2> hospitalDoors = new Dictionary<Unit, Vector2>(4);

        // For the trials (WoundTrials) and the evaluation's report.
        [System.NonSerialized] public int Wounded, KilledOutright, BledOut, FinishedWounded, Crawled, AidsBegun, DragsTaken, DragsDone, MendedBack;
        /// <summary>How fetches ended, by Unit.AidEnd.</summary>
        [System.NonSerialized] public readonly int[] AidEnds = new int[8];
        [System.NonSerialized] readonly List<Squad> squadsAiding = new List<Squad>(8);
        internal void AidEnded(Unit.AidEnd why) => AidEnds[(int)why]++;
        public IReadOnlyList<Unit> WoundedNow => woundedNow;
        public IReadOnlyList<Unit> Hospitals => hospitals;

        void BeginWounds(uint seed)
        {
            ReseedWounds(seed);
            aidNext = 0f;
            probing = false;
            woundedNow.Clear();
            hospitals.Clear();
            hospitalDoors.Clear();
            Wounded = KilledOutright = BledOut = FinishedWounded = Crawled = AidsBegun = DragsTaken = DragsDone = MendedBack = 0;
            System.Array.Clear(AidEnds, 0, AidEnds.Length);
            BeginCelebrants(seed);
        }

        /// <summary>Its own stream per evaluation opponent (AIEvalRunner), as the morale's.</summary>
        public void ReseedWounds(uint seed)
        {
            woundRng = new Rng(seed ^ 0x57A1Du);
            celebrantRng = new Rng(seed ^ 0xCE1EB7u);
        }

        /// <summary>Lethal damage on a soldier: struck down instead? (Damage, before the kill.)</summary>
        bool TryWound(Unit u, float dmg, Unit source, bool splash)
        {
            if (LegacyWounds || !rules.wounds || woundRng == null || u.wounded) return false;
            if (u.def.bodyRadius <= 0f || u.def.upgradeClass != UnitClass.Infantry || u.deserted || u.mech != null) { CountOutright(u); return false; }
            float chance = splash ? WoundBurst : WoundRound;
            if (source != null && (source.mech != null || source.def.weapon == WeaponKind.Flamer)) chance = 0f;
            if (dmg > Overkill * Mathf.Max(1f, u.hp + dmg)) chance = 0f;
            if (chance <= 0f || woundRng.F01() >= chance) { CountOutright(u); return false; }
            StrikeDown(u, woundRng.Range(BleedMin, BleedMax), woundRng.Range(ShockMin, ShockMax), source);
            return true;
        }

        void StrikeDown(Unit u, float bleed, float shock, Unit source)
        {
            u.Wound(bleed, shock);
            // Nobody keeps him as a target, not even for the frames until their next look (a gun on him the
            // moment he fell fired on into him: 4 of 5 finished in the first trial).
            foreach (var o in units)
                if (o != null && o.target == u) { o.target = null; o.targetOrdered = false; }
            // A friend struck down shakes those near him (Courage) and is a loss to his squad.
            NoteLoss(u);
            Wounded++;
            Vector2 away = source != null && (u.pos - source.pos).sqrMagnitude > 0.01f ? (u.pos - source.pos).normalized : Vector2.zero;
            Raise(new GameEvent { kind = GameEventKind.Wounded, unit = u, type = u.Type, team = u.team, pos = u.Ground, dir = new Vector3(away.x, 0f, away.y) });
        }

        /// <summary>Trials only (WoundTrials): strike this soldier down now, without the roll.</summary>
        public bool WoundForTrial(Unit u, float bleed = 150f)
        {
            if (!Unit.Live(u) || u.wounded || u.def.bodyRadius <= 0f || u.deserted) return false;
            u.hp = 1f;
            StrikeDown(u, bleed, 3f, null);
            return true;
        }

        void CountOutright(Unit u) { if (u.def.bodyRadius > 0f && u.def.upgradeClass == UnitClass.Infantry) KilledOutright++; }

        /// <summary>Left too long: dead of his wound, the enemy's kill (a null source counts it to them) with no
        /// one's credit and no alarm.</summary>
        internal void BleedOut(Unit u)
        {
            if (u.dying) return;
            BledOut++;
            u.hp = 0f;
            Kill(u, u.pos, null, false);
        }

        /// <summary>Out of the first shock: crawls for his side's hospital if he can, else lies.</summary>
        internal void AfterShock(Unit u)
        {
            if (u.fetchedBy != null || u.tendedBy >= 0) { u.LayDown(); return; }
            var h = HospitalFor(u.team, u.pos);
            if (h != null && (h.pos - u.pos).magnitude < 140f && woundRng.F01() < CrawlChance) { Crawled++; u.StartCrawl(h); }
            else u.LayDown();
        }

        internal void DropFromSquad(Unit u) => LeaveSquad(u);

        /// <summary>A field hospital is pitched only within this of the side's own finished structures (CmdBuild).</summary>
        public const float HospitalNearOwn = 30f;

        public bool NearOwnWorks(int team, Vector2 p)
        {
            foreach (var u in units)
                if (Unit.Live(u) && u.team == team && u.def.building && u.Complete && !u.Spared && (u.pos - p).magnitude < HospitalNearOwn + u.def.radius) return true;
            return false;
        }

        /// <summary>The loop a hospital is judged on: outside its hole (`Unit.HospitalCarve` + the agent's 0.6, 3.75 at the
        /// hole's corners), inside where a neighbour's hole can reach (CanPlace keeps a building 5.2 + its radius off).</summary>
        const float HospitalLoop = 4.05f;

        /// <summary>Whether a hospital pitched here closes no gap: the walkable stretches of the loop round it are one piece,
        /// so whoever came through the tent's ground goes round it instead. Against one rock it may stand, between two not:
        /// nobody may shoot it away, so it is never a piece of a wall (backlog 21; both sides alike, through CanPlace).
        /// Asked for each kind of walker (Unit.Init's masks): a gap only a Mauler takes, through the boulder in it, or only a
        /// soldier, over a low wall, is a gap too.</summary>
        public bool WayRoundHospital(Vector2 where)
        {
            return OnePiece(where, GroundAreas) && OnePiece(where, FootAreas) &&
                   OnePiece(where, NavMesh.AllAreas & ~(1 << MapGenerator.SanctuaryArea));
        }

        bool OnePiece(Vector2 where, int areas)
        {
            const int N = 72;   // 0.35 m apart: at 24 a strip of 0.4-0.75 m between two trunks lay between the points
            int open = 0, joined = 0;
            bool firstOn = false, lastOn = false;
            Vector3 first = default, last = default;
            for (int i = 0; i <= N; i++)
            {
                Vector3 at = first;
                bool on = firstOn;
                if (i < N)
                {
                    float a = TAU * i / N;
                    var p = where + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * HospitalLoop;
                    on = NavMesh.SamplePosition(map.Ground(p), out var hit, 1.5f, areas) &&
                         new Vector2(hit.position.x - p.x, hit.position.z - p.y).sqrMagnitude < 0.1f * 0.1f;
                    at = hit.position;
                    if (on) open++;
                }
                if (i == 0) { first = at; firstOn = on; }
                else if (on && lastOn && !NavMesh.Raycast(last, at, out _, areas)) joined++;
                last = at; lastOn = on;
            }
            return open > 0 && open - joined <= 1;   // on a ring: pieces = points - joints (0 when it is whole)
        }

        /// <summary>At most this many field hospitals a side, standing or being pitched (the user's rule, 2026-12-02).</summary>
        public const int HospitalsMax = 2;
        /// <summary>Dismantling a field hospital gives back this share of its cost (the user's card, 2026-12-02: half).</summary>
        public const float DismantleRefund = 0.5f;

        public int HospitalsOf(int team)
        {
            int n = 0;
            foreach (var u in units) if (Unit.Live(u) && u.team == team && u.Spared) n++;
            return n + PlansOf(team, UnitType.FieldHospital);   // pegged and not yet pitched count too (GameWorld.Guild)
        }

        /// <summary>Strikes a finished field hospital (its card's Dismantle; the AI never does): half its cost back, the men
        /// on its pallets set down by the door still wounded, their bleeding running on; a man crawling or dragged to it
        /// is let down by TickWounded/TickAid as for a lost hospital. One being pitched is Cancel construction's.</summary>
        public bool CmdDismantle(Unit h)
        {
            if (!Unit.Live(h) || !h.Spared || !h.Complete || !IsSide(h.team)) return false;
            factions[h.team].ore += Mathf.RoundToInt(h.def.cost * DismantleRefund);
            Vector2 door = HospitalDoor(h);
            var right = h.transform.right;
            Vector2 along = new Vector2(right.x, right.z);
            Vector2 outward = (door - h.pos).sqrMagnitude > 0.01f ? (door - h.pos).normalized : new Vector2(-along.y, along.x);
            int k = 0;
            // Four abreast, a row further out for each four (four pallets and men waiting by the door: 5+ would share a spot).
            foreach (var w in units)
                if (Unit.Live(w) && w.wounded && w.hospital == h && w.woundStage == WoundStage.Mending)
                {
                    w.SetDownAt(door + along * (((k % 4) - 1.5f) * 0.9f) + outward * ((k / 4) * 0.9f));
                    k++;
                }
            hospitalDoors.Remove(h);
            h.dismantled = true;
            h.BeginDeath();
            return true;
        }

        // ------------------------------------------------------------ the field hospital
        /// <summary>The side's nearest finished field hospital, or null.</summary>
        public Unit HospitalFor(int team, Vector2 from, bool tentOnly = false)
        {
            Unit best = null;
            float bestD = float.MaxValue;
            foreach (var h in hospitals)
            {
                if (!Unit.Live(h) || h.team != team || !h.Complete || (tentOnly && IsWain(h))) continue;   // the celebrants camp at a tent
                float d = (h.pos - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = h; }
            }
            return best;
        }

        /// <summary>Where the wounded are brought: on the ground units walk, outside its carve (`Unit.HospitalCarve`), on the
        /// side toward its wing's start.</summary>
        public Vector2 HospitalDoor(Unit h)
        {
            if (IsWain(h)) return WainDoor(h);   // it moves (GameWorld.Companies)
            if (hospitalDoors.TryGetValue(h, out var door)) return door;
            Vector2 p = OnHospital(h, DoorAt);
            door = NavMesh.SamplePosition(map.Ground(p), out var hit, 3f, FootAreas) ? new Vector2(hit.position.x, hit.position.z) : NearestReachable(h.pos, p);
            hospitalDoors[h] = door;
            return door;
        }

        internal bool AtHospital(Unit h, Vector2 p, Vector2 door) =>
            (p - door).sqrMagnitude < 1.6f * 1.6f || (p - h.pos).sqrMagnitude < (h.def.radius + 2.2f) * (h.def.radius + 2.2f);

        /// <summary>The four pallets in the yard before the tent (Tools/blender/build_roster.py HOSPITAL_BEDS, models.json
        /// "beds": the unit's own frame, feet toward +z, away from the tent), their top 0.09 m up, and where the wounded
        /// are brought: the yard's front, outside the carve (`Unit.HospitalCarve`). Checked in play 2026-11-26: markers at these
        /// points stand on the pallets' middles (with x negated they stood on the walkway beside them).</summary>
        static readonly Vector2[] BedAt = { new Vector2(-2.15f, 1.55f), new Vector2(-1.28f, 1.55f), new Vector2(-0.41f, 1.55f), new Vector2(0.46f, 1.55f) };
        const float BedTop = 0.09f;
        static readonly Vector2 DoorAt = new Vector2(-0.85f, 4.7f);

        Vector2 OnHospital(Unit h, Vector2 local)
        {
            var w = h.transform.TransformPoint(new Vector3(local.x, 0f, local.y));
            return new Vector2(w.x, w.z);
        }

        void BedPlace(Unit h, int i, out Vector2 at, out float facing)
        {
            var f = h.transform.forward;
            facing = Mathf.Atan2(f.x, f.z);
            if (IsWain(h)) { WainPlace(h, i, out at); return; }
            // Waiting for a pallet: side by side on the ground before them.
            at = i >= 0 ? OnHospital(h, BedAt[i % BedAt.Length]) : OnHospital(h, new Vector2(-0.85f + (((-i) % 4) - 1.5f) * 0.9f, 3.1f));
        }

        /// <summary>Brought in (crawled, dragged by a comrade or a celebrant): onto a free cot, or by the door
        /// till one is free. In the surgeons' hands he bleeds no more.</summary>
        internal void HandOver(Unit man, Unit h)
        {
            if (!Unit.Live(man) || !man.wounded || !Unit.Live(h)) return;
            int bed = FreeBed(h);
            int waiting = 0;
            if (bed < 0) foreach (var w in woundedNow) if (w != man && w.hospital == h && w.woundStage == WoundStage.Mending && w.bed < 0) waiting++;
            BedPlace(h, bed >= 0 ? bed : -(waiting + 1), out var at, out float facing);
            man.LieAt(h, bed, at, facing, bed >= 0 ? BedLift(h) : 0f);
            man.fetchedBy = null;
        }

        int FreeBed(Unit h)
        {
            for (int b = 0; b < BedsOf(h); b++)
            {
                bool taken = false;
                foreach (var w in woundedNow) if (w.hospital == h && w.bed == b && w.woundStage == WoundStage.Mending && Unit.Live(w)) { taken = true; break; }
                if (!taken) return b;
            }
            return -1;
        }

        void TickWounds(float dt)
        {
            woundedNow.Clear();
            hospitals.Clear();
            foreach (var u in units)
            {
                if (u == null || u.dying) continue;
                if (u.wounded) woundedNow.Add(u);
                else if (u.Spared || IsWain(u)) hospitals.Add(u);   // a Wain is a hospital on wheels (GameWorld.Companies)
            }
            if (hospitalDoors.Count > 0 && hospitalDoors.Count > hospitals.Count + 2) hospitalDoors.Clear();
            // The surgeons' work: a man on a cot for MendTime stands again; a free cot takes the next waiting.
            foreach (var w in woundedNow)
            {
                if (w.woundStage != WoundStage.Mending) continue;
                if (!Unit.Live(w.hospital)) { if (IsWain(w.hospital)) w.SetDownAt(w.pos); continue; }   // a Wain destroyed: set down where it stood
                if (IsWain(w.hospital) && !RideWain(w)) continue;
                if (w.bed < 0)
                {
                    int b = FreeBed(w.hospital);
                    if (b >= 0) { BedPlace(w.hospital, b, out var at, out float f); w.LieAt(w.hospital, b, at, f, BedLift(w.hospital)); }
                    continue;
                }
                if (time < w.woundStageUntil) continue;
                w.Rise(MendHpOf(w.hospital));
                MendedBack++;
                Raise(new GameEvent { kind = GameEventKind.Mended, unit = w, type = w.Type, team = w.team, pos = w.Ground });
            }
            if (time >= aidNext) { aidNext = time + AidLookEvery; LookForHelpers(); }
            TickCelebrants(dt);
        }

        /// <summary>For each wounded man nobody has, the nearest comrade free to fetch him, when it is quiet
        /// round both: at most one sent a side a look.</summary>
        void LookForHelpers()
        {
            if (LegacyWounds) return;
            int sent = 0;   // a bit a side
            squadsAiding.Clear();
            foreach (var w in woundedNow) if (w.fetchedBy != null && w.fetchedBy.aidSquad != null) squadsAiding.Add(w.fetchedBy.aidSquad);
            foreach (var w in woundedNow)
            {
                if (!IsSide(w.team) || (sent >> w.team & 1) != 0) continue;
                if (w.woundStage != WoundStage.Lying && w.woundStage != WoundStage.Crawling) continue;
                if (w.fetchedBy != null || time < w.noFetchUntil) continue;
                // His own side's celebrant drags him herself; a comrade may relieve the other side's.
                if (w.tendedBy >= 0 && CelebrantTeam(w.tendedBy) == w.team) continue;
                var hosp = HospitalFor(w.team, w.pos);
                if (hosp == null || (hosp.pos - w.pos).sqrMagnitude > AidHaulMax * AidHaulMax) continue;
                if (ArmedEnemyNear(w.team, w.pos, AidEnemyClear)) continue;
                Unit best = null;
                float bestD = AidReach * AidReach;
                CellRange(w.pos, AidReach, out int x0, out int x1, out int z0, out int z1);
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                        for (int i = gridHead[z * GRID + x]; i >= 0; i = gridNext[i])
                        {
                            var o = i < units.Count ? units[i] : null;
                            if (o == null || o.dying || o.team != w.team || o.def.bodyRadius <= 0f || !o.MayAid) continue;
                            if (o.squad != null && (o.squad.men.Count < 3 || squadsAiding.Contains(o.squad))) continue;
                            float d = (o.pos - w.pos).sqrMagnitude;
                            if (d < bestD) { bestD = d; best = o; }
                        }
                if (best == null || ArmedEnemyNear(best.team, best.pos, AidEnemyClear)) continue;
                best.BeginAid(w);
                AidsBegun++;
                sent |= 1 << w.team;
            }
        }

        /// <summary>An armed enemy the side sees within r of p (a wounded one is none).</summary>
        bool ArmedEnemyNear(int team, Vector2 p, float r)
        {
            CellRange(p, r, out int x0, out int x1, out int z0, out int z1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int i = gridHead[z * GRID + x]; i >= 0; i = gridNext[i])
                    {
                        var o = i < units.Count ? units[i] : null;
                        if (o == null || o.dying || !AtWar(team, o.team) || o.wounded || o.deserted || !o.def.Armed) continue;
                        if ((o.pos - p).sqrMagnitude > r * r || !Sees(team, o)) continue;
                        return true;
                    }
            return false;
        }

        // ------------------------------------------------------------ what strays
        const float WoundedBodyR = 0.55f, WoundedBodyH = 0.35f, HospitalBodyH = 2.6f;

        /// <summary>A round's line (DecideShot, after StruckOnLine): a wounded man lying on it, or a field celebrant
        /// standing in it, before what it would stop at. Nobody aims at them; a round flying past its mark may
        /// still find them. A celebrant struck is hurt here (never by a probe) and the round ends in her.</summary>
        Unit StraysOnLine(Unit s, Vector3 a, Vector3 b, ref float stop, Unit struck)
        {
            if (woundedNow.Count == 0 && celebrants.Count == 0 && hospitals.Count == 0) return struck;
            Vector2 a2 = new Vector2(a.x, a.z), d2 = new Vector2(b.x - a.x, b.z - a.z);
            float len2 = d2.sqrMagnitude;
            if (len2 < 1e-4f) return struck;
            float len = Mathf.Sqrt(len2), dy = b.y - a.y;
            Unit man = null;
            Celebrant cel = null;
            foreach (var w in woundedNow)
            {
                // His own side's and its allies' rounds go over a friend lying hurt (they hold fire for friends by their own rule).
                if (w == s || w.dying || !w.wounded || Allied(w.team, s.team)) continue;
                if (OnLine(a, a2, d2, len2, len, dy, w.pos, WoundedBodyR, WoundedBodyH, ref stop)) { man = w; cel = null; }
            }
            foreach (var c in celebrants)
            {
                if (c.Down) continue;
                if (OnLine(a, a2, d2, len2, len, dy, c.pos, CelebrantBodyR, c.BodyHeight, ref stop)) { cel = c; man = null; }
            }
            // A field hospital stops a round as any structure: the enemy's takes it, one's own or an ally's just stops it.
            Unit tent = null;
            foreach (var h in hospitals)
            {
                if (h == s || h.dying || !h.Complete) continue;
                if (OnLine(a, a2, d2, len2, len, dy, h.pos, h.def.radius * 0.6f, HospitalBodyH, ref stop)) { tent = h; cel = null; man = null; }
            }
            if (tent != null) return !Allied(tent.team, s.team) ? tent : null;
            if (cel != null)
            {
                if (!probing) HurtCelebrant(cel, RoundOnBody(s), s);
                return null;
            }
            return man ?? struck;
        }

        bool OnLine(Vector3 a, Vector2 a2, Vector2 d2, float len2, float len, float dy, Vector2 p, float r, float h, ref float stop)
        {
            float t = Vector2.Dot(p - a2, d2) / len2;
            if (t <= 0f || t >= stop || t * len < 0.6f) return false;
            Vector2 c = a2 + d2 * t;
            float off2 = (p - c).sqrMagnitude;
            if (off2 > r * r) return false;
            float te = t - Mathf.Sqrt(r * r - off2) / len;
            if (te >= stop) return false;
            float y = a.y + dy * t, g = map.Ground(p).y;
            if (y < g - 0.1f || y > g + h) return false;
            stop = Mathf.Max(0f, te);
            return true;
        }

        /// <summary>What a stray round does to a celebrant: as on a soldier (vsLight x vsSoldier: TacticalRules.Apply sets
        /// vsSoldier to undo vsLight's scaling, so one without the other read 2.3x: the second review's find), and never
        /// over a rifle round's 16 x 1.45 (a tank's or a pistol's stray goes through DecideShot with the main gun's def).</summary>
        float RoundOnBody(Unit s) => Mathf.Min(s.def.damage * (1f + 0.15f * s.rank) * WeaponMul(s) * s.def.vsLight * s.def.vsSoldier, StrayMax);
        const float StrayMax = 23f;

        /// <summary>A burst on the ground, for what its own loop leaves out (Untargetable): the wounded lying near it,
        /// a field hospital, the field celebrants. Friends only where the burst's own rule takes them; a side's own
        /// hospital never (as its other structures). Shelter and falloff as the loop's.</summary>
        void StraysInBurst(Vector2 c, Vector3 from, float reach, float dmg, int team, Unit shooter, bool friends, Projectile p, bool frag)
        {
            int nw = woundedNow.Count;
            for (int i = nw + hospitals.Count - 1; i >= 0; i--)
            {
                var e = i < nw ? woundedNow[i] : hospitals[i - nw];
                if (e == null || e.dying || !IsSide(e.team) || !(e.wounded || e.Spared) || e.Immune) continue;
                bool own = Allied(e.team, team);
                if (own && (!friends || e.def.building)) continue;
                float r = e.wounded ? WoundedBodyR : e.def.radius;
                float d = (e.pos - c).magnitude;
                if (d > reach + r) continue;
                float k = frag ? 1f - Saturate((d - r) / reach) : 1f - Saturate((d - r) / reach) * 0.6f;
                if (e.wounded)
                {
                    if (!RoundGets(from, e.Ground + Vector3.up * 0.3f, null, e)) k *= ShelterLeaves;
                    if (frag) k *= 0.6f;   // flat on the ground the fragments go over
                }
                if (k <= 0.01f) continue;
                float mul = p != null ? p.ClassMul(e) : e.wounded ? 1f : 0.05f;   // a frag on a structure: x0.05, as on walls
                Damage(e, dmg * k * mul, c, own ? e : shooter, true);
            }
            foreach (var ce in celebrants)
            {
                if (ce.Down) continue;
                float d = (ce.pos - c).magnitude;
                if (d > reach + CelebrantBodyR) continue;
                float k = frag ? 1f - Saturate((d - CelebrantBodyR) / reach) : 1f - Saturate((d - CelebrantBodyR) / reach) * 0.6f;
                if (!RoundGets(from, map.Ground(ce.pos) + Vector3.up * (ce.BodyHeight * 0.55f), null, null)) k *= ShelterLeaves;
                if (k <= 0.01f) continue;
                HurtCelebrant(ce, dmg * k * (p != null && !frag ? p.vsLight * p.vsSoldier : 1f), shooter);
            }
        }
    }
}
