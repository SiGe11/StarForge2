// GameWorld.Rubble.cs -- a destroyed structure's heavy chunks come down and hurt what they land on (backlog 50,
// the author's 2026-12-09: "blowed up building parts should fall as heavy objects, making damage"). The world
// decides where and when they land (own stream from the match seed and the unit id: no match stream shifts);
// the view throws its drawn chunks to those points (View/DebrisBurst.AimAtRubble). Damage lands whether or not
// anyone sees the death.
using System.Collections.Generic;
using UnityEngine;
using StarForge.Sim;
using static StarForge.SFMath;

namespace StarForge.World
{
    public partial class GameWorld
    {
        /// <summary>The A/B: no planned chunks, no rubble damage, no dive (the rule before backlog 50). Reset at play
        /// stop by AgentInbox and per game by AIEvalRunner.</summary>
        /// <summary>The player's `-sfoldrubble` (the eval player's A/B arm: `player_eval.py run --engine -sfoldrubble`).
        /// Declared before LegacyRubble: static initialisers run in textual order (after it, LegacyRubble read false).</summary>
        public static readonly bool OldRubbleFlag = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-sfoldrubble") >= 0;
        public static bool LegacyRubble = OldRubbleFlag;

        /// <summary>One heavy chunk on its way down: where and when it lands, how hard. Plain data (no Unit held).</summary>
        public sealed class RubbleFall
        {
            public Vector3 at;
            public float due, damage, reach, weight;
            public int team, unitId;
            public bool landed, wet;
        }
        public readonly List<RubbleFall> Rubble = new List<RubbleFall>(32);
        // Own buffers, never UnitsNear's shared list: PlanRubble runs inside Kill, which runs inside other loops'
        // Damage calls (some walk UnitsNear's list). LandRubble damages no structure, so it never reaches PlanRubble.
        readonly List<Unit> rubbleBuf = new List<Unit>(16), rubbleNear = new List<Unit>(32);

        /// <summary>Trial counters (RubbleTrials), reset per match.</summary>
        public int RubblePlanned, RubbleLanded, RubbleHits, RubbleOwnHits, RubbleKills, RubbleDives, RubbleStructureHits;
        public float RubbleDamageDealt;

        /// <summary>UnitView throws the chunks this long into the death (its debris spawn at deathTimer 0.12).</summary>
        public const float RubbleLaunchAfter = 0.12f;
        /// <summary>Damage at a chunk's middle for the lightest and heaviest planned chunk; a Trooper has 55 hp.</summary>
        public const float RubbleDamageMin = 30f, RubbleDamageMax = 75f;
        /// <summary>How far past a body's edge a chunk still hurts (lightest, heaviest), falling to 0.25 there.</summary>
        public const float RubbleReachMin = 0.9f, RubbleReachMax = 1.6f;
        /// <summary>Armour and posture: x on heavy hulls, on light vehicles and workers, on a man lying flat.</summary>
        public const float RubbleVsHeavy = 0.25f, RubbleVsLight = 0.6f, RubbleVsProne = 0.6f;
        /// <summary>Chance a soldier who sees it go dives clear.</summary>
        public const float RubbleDiveChance = 0.7f;
        const int RubbleMax = 96;

        void BeginRubble()
        {
            Rubble.Clear();
            RubblePlanned = RubbleLanded = RubbleHits = RubbleOwnHits = RubbleKills = RubbleDives = RubbleStructureHits = 0;
            RubbleDamageDealt = 0f;
        }

        /// <summary>A structure blown apart (from Kill): plan its heavy chunks' landings, and the men near who see it
        /// go down dive clear. Not a dismantled tent (lowered, not blown: Unit.dismantled), not a site still going up
        /// (scaffolding), not a neutral.</summary>
        void PlanRubble(Unit u)
        {
            var d = u.def;
            // A tent is canvas: no slabs off a field hospital, struck or not.
            if (LegacyRubble || !d.building || u.dismantled || !u.Complete || !IsSide(u.team) || d.type == UnitType.FieldHospital) return;
            // Its own stream: the match's would shift every draw a seeded match makes after it.
            var rng = new Rng(((ulong)matchSeed << 20) ^ 0x2B8B1Eul ^ ((ulong)(uint)u.id * 2654435761ul));
            float r = d.radius;
            int n = Mathf.Clamp(Mathf.RoundToInt(1.5f + r * 0.6f), 2, 6);
            Vector2 c = u.pos;
            Vector2 blow = u.killDir.sqrMagnitude > 1e-4f ? u.killDir.normalized : Vector2.zero;
            float a0 = rng.Range(0f, Mathf.PI * 2f);
            float outer = 0f;
            for (int i = 0; i < n && Rubble.Count < RubbleMax; i++)
            {
                // Round the building, leaning away from the blow; the heaviest first (the view aims its heaviest
                // chunks at these in order), and the heavy fall nearer.
                float w = Mathf.Lerp(1f, 0.4f, n > 1 ? i / (float)(n - 1) : 0f) * rng.Range(0.85f, 1f);
                float ang = a0 + i * Mathf.PI * 2f / n + rng.Range(-0.45f, 0.45f);
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) + blow * 0.5f;
                dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector2.right;
                float dist = r * rng.Range(0.7f, 1.0f) + rng.Range(0.5f, 3.4f) * Mathf.Lerp(1.15f, 0.7f, w);
                Vector2 p = ClampToMap(c + dir * dist);
                float g = map.HeightAt(p);
                var f = new RubbleFall
                {
                    at = new Vector3(p.x, Mathf.Max(g, map.waterLevel), p.y),
                    due = time + RubbleLaunchAfter + rng.Range(0.75f, 1.05f),
                    damage = Mathf.Lerp(RubbleDamageMin, RubbleDamageMax, w),
                    reach = Mathf.Lerp(RubbleReachMin, RubbleReachMax, w),
                    weight = w, team = u.team, unitId = u.id,
                    wet = g < map.waterLevel - 0.3f
                };
                Rubble.Add(f);
                RubblePlanned++;
                outer = Mathf.Max(outer, dist + f.reach);
            }
            // The men near who see it go dive clear (the frag reflex, both sides; one who cannot see it is struck
            // unwarned). A roll each from the building's stream.
            rubbleNear.Clear();
            CellRange(c, outer + LargestRadius, out int x0, out int x1, out int z0, out int z1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int i = gridHead[z * GRID + x]; i >= 0; i = gridNext[i])
                    {
                        var o = i < units.Count ? units[i] : null;
                        if (o != null && (o.pos - c).magnitude <= outer) rubbleNear.Add(o);
                    }
            foreach (var o in rubbleNear)
            {
                if (o == u || o.dying || !IsSide(o.team) || o.def.bodyRadius <= 0f) continue;
                if (!Sees(o.team, u)) continue;
                if (rng.F01() >= RubbleDiveChance) continue;
                if (o.DiveFrom(c, outer + 1f)) RubbleDives++;
            }
        }

        void TickRubble()
        {
            for (int i = Rubble.Count - 1; i >= 0; i--)
            {
                var f = Rubble[i];
                if (f.landed)
                {
                    if (time - f.due > 3f) Rubble.RemoveAt(i);
                    continue;
                }
                if (time < f.due) continue;
                f.landed = true;
                RubbleLanded++;
                if (!f.wet) LandRubble(f);
            }
        }

        /// <summary>A chunk comes down: ground units under it are hurt, friend and foe. The building's own side's men
        /// take it with no one's name (whoever brought it down gets the kill, as from a downed aircraft's crash);
        /// the other side's with their own (no alarm, no kill for the building's side). Structures, aircraft, the
        /// Mech, the wounded and the sheltered (Untargetable) are spared. It is no gun: the truce does not stop it.</summary>
        void LandRubble(RubbleFall f)
        {
            var at = new Vector2(f.at.x, f.at.z);
            rubbleBuf.Clear();
            CellRange(at, f.reach + LargestRadius, out int x0, out int x1, out int z0, out int z1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int i = gridHead[z * GRID + x]; i >= 0; i = gridNext[i])
                    {
                        var o = i < units.Count ? units[i] : null;
                        if (o == null || o.dying || !IsSide(o.team) || o.def.flying || o.Untargetable) continue;
                        if (o.def.building) { if ((o.pos - at).magnitude - o.def.radius <= f.reach * 0.5f) RubbleStructureHits++; continue; }
                        if (o.mech != null) continue;
                        if ((o.pos - at).magnitude - (o.def.bodyRadius > 0f ? o.BodyRadius : o.def.radius) <= f.reach) rubbleBuf.Add(o);
                    }
            foreach (var o in rubbleBuf)
            {
                if (o.dying) continue;
                float dd = Mathf.Max(0f, (o.pos - at).magnitude - (o.def.bodyRadius > 0f ? o.BodyRadius : o.def.radius));
                float k = 1f - 0.75f * Saturate(dd / f.reach);
                float cls = o.def.Heavy ? RubbleVsHeavy
                          : o.def.bodyRadius > 0f ? (o.posture == Posture.Prone ? RubbleVsProne : 1f) : RubbleVsLight;
                bool own = Allied(o.team, f.team);
                float dmg = f.damage * k * cls;
                RubbleHits++;
                if (own) RubbleOwnHits++;
                RubbleDamageDealt += dmg;
                Damage(o, dmg, at, own ? null : o, true);
                if (o.dying) RubbleKills++;
                else Shove(o, o.pos - at, 2.5f * k);
            }
        }
    }
}
