// The wings' own companies' rules (backlog 51c, docs/wing-doctrines.md section 3). Inert in a match with no wing
// choice: no company can be trained there (GameWorld.TrainBarred), so none of these is ever asked of one.
using System.Collections.Generic;
using UnityEngine;
using StarForge.Sim;

namespace StarForge.World
{
    public sealed partial class GameWorld
    {
        /// <summary>For the trials: Douser shells fired, refused for the cloud reserve, fires a Douser's cloud put out.</summary>
        public int DouseShells, DouseRefused, DousedFires;

        // ------------------------------------------------------------ the Keepers' Douser
        /// <summary>Clouds standing and Douser shells in the air: a Douser never takes the last two of MostSmoke, so a
        /// squad's own grenade still finds a place (StartSmoke drops the oldest cloud at the cap).</summary>
        int SmokeAndShells()
        {
            int n = SmokeClouds.Count;
            for (int i = 0; i < projectiles.Count; i++)
                if (projectiles[i].alive && projectiles[i].douse) n++;
            return n;
        }

        public bool SmokeFull => SmokeAndShells() >= MostSmoke - 2;

        /// <summary>A Douser's shell at this point: refused out of his reach, in the truce, over the kept house (Throw's own
        /// tests) or while ten clouds stand or fly. Lobbed as a grenade is (its error, capped at ThrowErrorMax), it lands as
        /// a cloud DouseRadius wide that puts out the ground burning under it.</summary>
        public bool DouseShell(Unit s, Vector2 at)
        {
            if (!Unit.Live(s) || s.def.type != UnitType.Douser) return false;
            if ((at - s.pos).sqrMagnitude > TacticalRules.DouseReach * TacticalRules.DouseReach) return false;
            if (SmokeFull) { DouseRefused++; return false; }
            return Throw(s, Thrown.Smoke, at, true) != null;
        }

        /// <summary>"Fire at ground" (F) on a Douser or a Pathfinder: a salvo at the point as his gun allows (DouseSalvo
        /// shells, FlareSalvo flares). Past his reach the order is refused with a word; he is not walked there. True for
        /// either: CmdFireAt leaves him out of the rifles'.</summary>
        bool Shells(Unit u, Vector2 at)
        {
            var t = u.def.type;
            if (t != UnitType.Douser && t != UnitType.Pathfinder) return false;
            float reach = t == UnitType.Douser ? TacticalRules.DouseReach : TacticalRules.FlareReach;
            if ((at - u.pos).sqrMagnitude > reach * reach)
            {
                Refuse(u.team, $"Out of the {u.def.displayName}'s reach ({reach:0} m)");
                return true;
            }
            u.OrderShells(at);
            return true;
        }

        /// <summary>A Douser of his side within reach who can shell now: the man keeps his smoke grenade (TryThrow), the
        /// Douser screens him at his next look. Asked only as a man is about to throw smoke.</summary>
        public bool DouserScreens(Unit man)
        {
            float reach2 = TacticalRules.DouseReach * TacticalRules.DouseReach;
            for (int i = 0; i < units.Count; i++)
            {
                var d = units[i];
                if (d == null || d.team != man.team || d.def.type != UnitType.Douser || d == man || !d.ShellReady) continue;
                if ((d.pos - man.pos).sqrMagnitude <= reach2) return !SmokeFull;
            }
            return false;
        }

        /// <summary>The Douser's own trigger, the smoke grenade's: a man of his side within reach pinned or caught in the
        /// open under fire, the nearest threat his side sees (Sees, through NearestThreat), no cloud over him yet. The shell
        /// goes between them, as near him as his own grenade would; the most suppressed man first.</summary>
        public bool ScreenAim(Unit d, out Vector2 at)
        {
            at = default;
            float best = 0f, reach2 = TacticalRules.DouseReach * TacticalRules.DouseReach;
            for (int i = 0; i < units.Count; i++)
            {
                var f = units[i];
                if (!Unit.Live(f) || f.team != d.team || f == d || f.def.bodyRadius <= 0f || f.deserted || f.wounded) continue;
                if ((f.pos - d.pos).sqrMagnitude > reach2 || f.suppression <= best || !f.WantsScreen) continue;
                if (SmokeOver(f.pos, 1.5f)) continue;
                var threat = NearestThreat(f, f.def.sight);
                if (threat == null || threat.def.flying || SanctBlocks(f, threat)) continue;
                float dist = (threat.pos - f.pos).magnitude;
                if (dist <= 8f) continue;
                Vector2 aim = f.pos + (threat.pos - f.pos) / dist * Mathf.Min(dist * 0.4f, f.mode == SoldierMode.Pinned ? 3.5f : 8f);
                if ((aim - d.pos).sqrMagnitude > reach2) continue;
                best = f.suppression;
                at = aim;
            }
            return best > 0f;
        }

        /// <summary>Under a standing Douser's cloud, or reaching into it by <paramref name="reach"/> (a crown): nothing
        /// catches there (Vegetation.Ignite, LightGrass).</summary>
        public bool DouseCovers(Vector2 p, float reach = 0f)
        {
            for (int i = 0; i < SmokeClouds.Count; i++)
            {
                var c = SmokeClouds[i];
                if (c.douse && time < c.until && (c.at - p).sqrMagnitude < (c.radius + reach) * (c.radius + reach)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------ the Kindlers' Pathfinder
        /// <summary>A flare: lit from litAt (its flight) to until, hanging FlareHeight over at; the ground it lights is
        /// both sides' (cells, made at lighting).</summary>
        public sealed class Flare
        {
            public Vector2 at, from;
            public float sent, litAt, until;
            public int team;
            public bool auto;
            public ushort[] cells;
            public int cellCount = -1;
            public Vector3 Eye(GameWorld w) => new Vector3(at.x, w.Map.HeightAt(at) + TacticalRules.FlareHeight, at.y);
            public bool Alight(float now) => now >= litAt && now < until;
        }

        public readonly System.Collections.Generic.List<Flare> Flares = new System.Collections.Generic.List<Flare>(8);
        /// <summary>For the trials: flares sent (by F or on his own), refused at FlaresMax.</summary>
        public int FlaresSent, FlaresAuto, FlaresRefused;

        int FlaresOf(int team)
        {
            int n = 0;
            for (int i = 0; i < Flares.Count; i++) if (Flares[i].team == team && time < Flares[i].until) n++;
            return n;
        }

        public bool FlaresFull(int team) => FlaresOf(team) >= TacticalRules.FlaresMax;

        /// <summary>A Pathfinder's flare at this point: refused out of his reach, in the truce, from or over the kept house,
        /// or while his side has FlaresMax up or rising.</summary>
        public bool SendFlare(Unit s, Vector2 at, bool auto)
        {
            if (!Unit.Live(s) || s.def.type != UnitType.Pathfinder) return false;
            if ((at - s.pos).sqrMagnitude > TacticalRules.FlareReach * TacticalRules.FlareReach) return false;
            if (Truce || s.inGrounds || SanctBlocks(s.pos, at)) return false;
            if (FlaresFull(s.team)) { FlaresRefused++; return false; }
            at = ClampToMap(at);
            float flight = Mathf.Clamp((at - s.pos).magnitude / 30f, 0.4f, 1.3f);
            Flares.Add(new Flare { at = at, from = s.pos, sent = time, litAt = time + flight, until = time + flight + TacticalRules.FlareLasts, team = s.team, auto = auto });
            FlaresSent++;
            if (auto) FlaresAuto++;
            return true;
        }

        /// <summary>Lit by a flare: within FlareLight of one alight, a bare line from it (ground and what stands; leaves do
        /// not hide), no smoke cloud between or over him. Both sides see what it lights.</summary>
        public bool Lit(Unit e)
        {
            if (e.def.flying) return false;
            float r = TacticalRules.FlareLight + e.def.radius;
            for (int i = 0; i < Flares.Count; i++)
            {
                var f = Flares[i];
                if (!f.Alight(time) || (e.pos - f.at).sqrMagnitude > r * r) continue;
                if (SmokeBetween(f.at, e.pos)) continue;
                if (Sight.Clear(f.Eye(this), e.Ground + Vector3.up * (e.BodyHeight * 0.9f), 0f, false)) return true;
            }
            return false;
        }

        bool SmokeBetween(Vector2 a, Vector2 b)
        {
            for (int i = 0; i < SmokeClouds.Count; i++)
            {
                var c = SmokeClouds[i];
                if (time >= c.until) continue;
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(c.at - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                if ((a + ab * t - c.at).sqrMagnitude < c.radius * c.radius) return true;
            }
            return false;
        }

        /// <summary>From UpdateSight: the ground round each flare alight is seen by both sides; spent flares go.</summary>
        void StampFlares()
        {
            for (int i = Flares.Count - 1; i >= 0; i--)
            {
                var f = Flares[i];
                if (time >= f.until) { Flares.RemoveAt(i); continue; }
                if (!f.Alight(time)) continue;
                if (f.cellCount < 0) f.cellCount = Sight.SweepOpen(f.at, TacticalRules.FlareLight, ref f.cells);
                foreach (int t in pacts)
                {
                    var visT = vis[t]; var exploredT = explored[t]; var seenT = lastSeen[t];
                    for (int k = 0; k < f.cellCount; k++) { int c = f.cells[k]; visT[c] = 1; exploredT[c] = 1; seenT[c] = time; }
                }
            }
        }

        /// <summary>The Pathfinder's own trigger, fire into the fog's: a man of his squad (or he) has just lost an armed
        /// man he was fighting (a fog-fire episode begun in the last 1.5 s) where no flare lights yet.</summary>
        public bool FlareAim(Unit p, out Vector2 at)
        {
            at = default;
            float reach2 = TacticalRules.FlareReach * TacticalRules.FlareReach;
            var men = p.squad != null ? p.squad.men : null;
            int n = men != null ? men.Count : 0;
            for (int i = -1; i < n; i++)
            {
                var f = i < 0 ? p : men[i];
                if (i >= 0 && f == p) continue;
                if (!Unit.Live(f) || !f.JustLostInFog(out var spot)) continue;
                if ((spot - p.pos).sqrMagnitude > reach2 || FlareNear(spot)) continue;
                at = spot;
                return true;
            }
            return false;
        }

        bool FlareNear(Vector2 p)
        {
            float r = TacticalRules.FlareLight * 0.75f;
            for (int i = 0; i < Flares.Count; i++) if (time < Flares[i].until && (Flares[i].at - p).sqrMagnitude < r * r) return true;
            return false;
        }

        // ------------------------------------------------------------ the Bearers' Wain
        /// <summary>A Wain is a field hospital on wheels for every wounds rule (HospitalFor, crawl, drag, AidHaulMax,
        /// celebrants): WainLitters litters, WainMendTime, up at WainMendHp. Shot at like any wagon; the men on its litters
        /// are never hurt (Unit.OnLitter) and are set down where it stood when it is destroyed (TickWounds).</summary>
        static bool IsWain(Unit h) => h != null && h.def.type == UnitType.Wain;
        int BedsOf(Unit h) => IsWain(h) ? TacticalRules.WainLitters : Beds;
        public float MendTimeOf(Unit h) => IsWain(h) ? TacticalRules.WainMendTime : MendTime;
        float MendHpOf(Unit h) => IsWain(h) ? TacticalRules.WainMendHp : MendHp;
        float BedLift(Unit h) => IsWain(h) ? WainLitterTop : BedTop;

        /// <summary>The two litters on the wagon's bed, in its own frame (+z forward), and their height.</summary>
        static readonly Vector2[] WainLitter = { new Vector2(-0.42f, -0.55f), new Vector2(0.42f, -0.55f) };
        const float WainLitterTop = 1.05f;
        readonly System.Collections.Generic.Dictionary<Unit, (Vector2 from, Vector2 door)> wainDoors = new System.Collections.Generic.Dictionary<Unit, (Vector2, Vector2)>();

        /// <summary>Behind it, on ground a man can reach; worked out again once it has moved a metre.</summary>
        Vector2 WainDoor(Unit h)
        {
            if (wainDoors.TryGetValue(h, out var d) && (d.from - h.pos).sqrMagnitude < 1f) return d.door;
            if (wainDoors.Count > 16) wainDoors.Clear();
            var f = h.transform.forward;
            Vector2 back = h.pos - new Vector2(f.x, f.z) * (h.def.radius + 1.2f);
            Vector2 door = NearestReachable(h.pos, back);
            wainDoors[h] = (h.pos, door);
            return door;
        }

        void WainPlace(Unit h, int i, out Vector2 at)
        {
            // Waiting for a litter: on the ground beside it, one side then the other.
            at = i >= 0 ? OnHospital(h, WainLitter[i % WainLitter.Length])
                        : OnHospital(h, new Vector2(((-i) % 2 == 0 ? 1f : -1f) * (h.def.radius + 0.8f), -0.6f - ((-i - 1) / 2) * 0.9f));
        }

        /// <summary>Each tick for a man in a Wain's care: on a litter he rides with it; waiting beside it, he is set down
        /// once it has gone off (6 m), bleeding again (his comrades or he may bring him to it anew). False: no longer its.</summary>
        bool RideWain(Unit w)
        {
            var h = w.hospital;
            if (w.bed >= 0)
            {
                BedPlace(h, w.bed, out var at, out float facing);
                w.PlaceDragged(at, facing);
                w.transform.position += Vector3.up * WainLitterTop;
                return true;
            }
            if ((w.pos - h.pos).sqrMagnitude > 6f * 6f) { w.SetDownAt(w.pos); return false; }
            return true;
        }
    
        // ------------------------------------------------------------ the Returners' Yeomen
        // His from the knight's landing to his fall (Unit.KnightsMan): no order of the commander's reaches them (the field
        // net says why, once), only the knight's, through these two (MechBrain.Escort), the mouse's own paths.
        static bool knightSpeaks;

        public void KnightMove(IReadOnlyList<Unit> sel, Vector2 at, bool hurry = false)
        {
            knightSpeaks = true;
            try { CmdMove(sel, at, false, hurry); } finally { knightSpeaks = false; }
        }

        /// <summary>Shoot what he shoots: a Yeoman free to fire takes the knight's mark when it is in his reach and his side
        /// sees it, never a deserter (only the knight's guns go after those), and stays where he is (no chase). True when
        /// he is on it now (MechBrain.Escort falls back to another mark for a man who is not).</summary>
        public bool KnightMark(Unit y, Unit mark)
        {
            if (!Unit.Live(y) || !y.KnightsMan || !Unit.Live(mark) || mark.deserted || !AtWar(y.team, mark.team) ||
                mark.Untargetable || !CanHit(y, mark) || !Sees(y.team, mark)) return false;
            if ((mark.pos - y.pos).magnitude - mark.def.radius > y.def.range) return false;
            if (y.target == mark) return true;
            y.target = mark;
            y.targetOrdered = false;
            return true;
        }

        void TellKnightsMen(IReadOnlyList<Unit> sel)
        {
            if (knightSpeaks) return;
            foreach (var u in sel)
                if (Unit.Live(u) && u.team == LocalSide && u.KnightsMan)
                {
                    SayWhy(LocalSide, WhyCause.KnightsMen, u.pos, "The yeomen are the knight's while he stands: they go where he goes");
                    return;
                }
        }
    }
}
