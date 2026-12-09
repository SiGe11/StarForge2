// The wings' own companies' rules (backlog 51c, docs/wing-doctrines.md section 3). Inert in a match with no wing
// choice: no company can be trained there (GameWorld.TrainBarred), so none of these is ever asked of one.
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

        /// <summary>A Douser's "Fire at ground" (F): DouseSalvo shells at the point as the mortar allows. Past his reach the
        /// order is refused with a word; he is not walked there. True for a Douser: CmdFireAt leaves him out of the rifles'.</summary>
        bool Shells(Unit u, Vector2 at)
        {
            if (u.def.type != UnitType.Douser) return false;
            if ((at - u.pos).sqrMagnitude > TacticalRules.DouseReach * TacticalRules.DouseReach)
            {
                Refuse(u.team, $"Out of the Douser's reach ({TacticalRules.DouseReach:0} m)");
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
    }
}
