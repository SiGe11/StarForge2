// GameWorld.Ore.cs -- quenchstone as cover (the user's call, 2026-11-25). Rounds stop on an outcrop as on a rock
// (SightMap.FirstStop's ore list), but every round or blast that strikes one sparks, chips ore off it and may burst it;
// a burst hurts everyone near, strikes the outcrops round it through Blast and may set them off in turn (a free chain,
// the user's call), and an outcrop chipped to nothing breaks (the mined-out path, Deplete). Nothing aims at ore: only
// strays, rounds at men behind it and blasts reach it (the user's call). Soldiers weigh it last as cover and leave one
// that sparks (FindCoverSpot, Unit.Soldier). Rolls come from oreRng, seeded from the match seed: never combatRng, or
// every fight on the map would shift.
using System.Collections.Generic;
using UnityEngine;
using StarForge.Sim;
using static StarForge.SFMath;

namespace StarForge.World
{
    public partial class GameWorld
    {
        /// <summary>Live outcrops, for SightMap.FirstStop and the cover search (pruned as they break).</summary>
        public readonly List<Unit> OreNodes = new List<Unit>(64);
        Rng oreRng = new Rng(0x0E5Eu);

        /// <summary>Ore chipped off per point of a round's damage (a rifle's 16: about 10 ore), and per point of a blast's.</summary>
        public const float OreChipPerDamage = 0.6f, OreChipPerBlast = 1.0f;
        /// <summary>A round's chance to burst a full outcrop per 16 damage (a rifle round), doubled for a blast; an outcrop
        /// chipped toward nothing is up to three times as brittle (`OreBrittle`).</summary>
        public const float OreBurstChance = 0.02f, OreBrittle = 2f;
        /// <summary>A burst: ore lost, the shards' damage at the outcrop's edge and their reach, and the blast it throws
        /// round it (which strikes the outcrops beside it, fells and lights the plants, breaks rocks).</summary>
        public const int OreBurstLoss = 450;
        public const float OreBurstDamage = 60f, OreBurstReach = 5f, OreBurstBlast = 4f;
        /// <summary>A burst's chance to set off an outcrop its blast strikes: x(0.5 + 0.5 x how near) x brittleness (about
        /// 0.45 for one 3 m along a seam), so a seam now and then goes end to end (the free chain, the user's call;
        /// OreTrials.Fire). Through the blast's own odds it was 0.17, and 10 of 12 seams stopped at one burst.</summary>
        public const float OreChainChance = 0.55f;
        /// <summary>A blast's damage on ore per metre of its radius, at its middle.</summary>
        public const float OreBlastPerMetre = 30f;
        /// <summary>How long an outcrop counts as sparking after a strike (soldiers by it look for other cover).</summary>
        public const float OreSparkFor = 4f;
        /// <summary>An outcrop that has burst does not burst again for this long: a chain runs on along a seam, never back
        /// and forth (without it 5 of 12 seams of four burst five times or more).</summary>
        public const float OreBurstRest = 3f;
        /// <summary>The delay before a burst goes off, so a chain runs along a seam rather than all in one frame.</summary>
        public const float OreBurstDelayMin = 0.2f, OreBurstDelayMax = 0.7f;

        /// <summary>Counters for trials.</summary>
        public int OreStrikes, OreBursts, OreBroken, OreChipped;
        /// <summary>What bursts did, by side (the evaluation line, OreTrials.Matches): units killed (Diggers of them, and every
        /// worker), hit points dealt; bursts set off by another's burst; ore lost to strikes and bursts.</summary>
        [System.NonSerialized] public int[] OreBurstKills = new int[2], OreBurstWorkerKills = new int[2];
        [System.NonSerialized] public float[] OreBurstHarm = new float[2];
        public int OreChains;

        readonly List<Unit> burstsDue = new List<Unit>(16);
        Unit oreBursting;

        void BeginOre(uint seed)
        {
            // Not the map generator's salt (0x0E5EA): the bursts' rolls would replay the ore's placement draws.
            oreRng = new Rng(seed ^ 0xB0857u);
            OreNodes.Clear();
            OreCapacity = Unit.NodeCapacity; OreFactor = 1f;   // a season area sets them after (Season.ApplyOre)
            burstsDue.Clear();
            oreBursting = null;
            OreStrikes = OreBursts = OreBroken = OreChipped = OreChains = 0;
            for (int t = 0; t < sideCount; t++) { OreBurstKills[t] = OreBurstWorkerKills[t] = 0; OreBurstHarm[t] = 0f; }
            foreach (var u in units)
                if (u != null && u.Type == UnitType.Ore && !u.dying)
                {
                    OreNodes.Add(u);
                    // A match started again in the same world (trials) keeps its units: last match's clocks would
                    // read as sparking, or a queued burst forever.
                    u.oreStruckAt = -99f; u.oreBurstAt = -1f; u.oreBurstLast = -99f;
                }
        }

        /// <summary>How full an outcrop is, 0..1, drawn the same (UnitView shrinks its crystals by it).</summary>
        public static float OreFill(Unit node) => Mathf.Clamp01(node.oreLeft / (float)OreCapacity);

        /// <summary>What a fresh outcrop holds this match (1,500; a season area's rich or lean seams, Season.ApplyOre) and its
        /// ratio to that: fill, cover size and the AI's ore thresholds are read against it, so a lean outcrop is not "worn".</summary>
        public static int OreCapacity = Unit.NodeCapacity;
        public static float OreFactor = 1f;

        /// <summary>The crystals' size as the view draws them: 0.45 of full when nearly mined out.</summary>
        public static float OreGrow(Unit node) => Mathf.Lerp(0.45f, 1f, OreFill(node));

        /// <summary>What a round meets: the crystals' mass, not the thin spires (1.0 m round and 1.4 m high full,
        /// 0.75 and 0.82 nearly mined out: a ducked man's head shows over a worn outcrop).</summary>
        public static float OreStopRadius(Unit node) => 0.55f + 0.45f * OreGrow(node);
        public static float OreStopHeight(Unit node) => 0.35f + 1.05f * OreGrow(node);

        /// <summary>A round or a blast strikes an outcrop: sparks, chips, and maybe a burst on its way.</summary>
        public void StrikeOre(Unit node, float damage, Vector3 at, Vector3 dir, bool blast) => StrikeOre(node, damage, at, dir, blast, -1f);

        /// <param name="chainNear">From a neighbour's burst: how near (0 at its blast's edge, 1 touching); -1 otherwise.</param>
        void StrikeOre(Unit node, float damage, Vector3 at, Vector3 dir, bool blast, float chainNear)
        {
            if (node == null || node.dying || node.Type != UnitType.Ore || node.oreLeft <= 0 || damage <= 0f) return;
            OreStrikes++;
            int chip = Mathf.Max(1, Mathf.RoundToInt(damage * (blast ? OreChipPerBlast : OreChipPerDamage)));
            chip = Mathf.Min(chip, node.oreLeft);
            float brittle = 1f + OreBrittle * (1f - OreFill(node));
            node.oreLeft -= chip;
            OreChipped += chip;
            node.oreStruckAt = time;
            Raise(new GameEvent { kind = GameEventKind.OreStruck, unit = node, type = UnitType.Ore, team = Neutral, pos = at, dir = dir, scale = Mathf.Clamp(damage / 16f, 0.3f, 4f) });
            if (node.oreLeft <= 0) { BreakOre(node); return; }
            float chance = chainNear >= 0f ? OreChainChance * (0.5f + 0.5f * chainNear) * brittle
                                           : OreBurstChance * damage / 16f * (blast ? 2f : 1f) * brittle;
            if (node.oreBurstAt < 0f && time - node.oreBurstLast >= OreBurstRest && oreRng.F01() < chance)
            {
                if (chainNear >= 0f) OreChains++;
                node.oreBurstAt = time + oreRng.Range(OreBurstDelayMin, OreBurstDelayMax);
                burstsDue.Add(node);
            }
        }

        void BreakOre(Unit node)
        {
            OreBroken++;
            node.oreLeft = 0;
            Deplete(node);
        }

        /// <summary>Bursts that are due, and outcrops gone from the list.</summary>
        void TickOre()
        {
            for (int i = OreNodes.Count - 1; i >= 0; i--)
            {
                var n = OreNodes[i];
                if (n == null || n.dying || n.oreLeft <= 0) OreNodes.RemoveAt(i);
            }
            for (int i = burstsDue.Count - 1; i >= 0; i--)
            {
                var n = burstsDue[i];
                if (n == null || n.dying) { burstsDue.RemoveAt(i); continue; }
                if (time < n.oreBurstAt) continue;
                burstsDue.RemoveAt(i);
                n.oreBurstAt = -1f;
                BurstOre(n);
            }
        }

        /// <summary>The outcrop flies apart: shards hurt everyone round it (a rock or wall between shelters as from a
        /// frag, lying flat helps, armour shrugs it off), soldiers near keep their heads down, and its blast strikes
        /// the outcrops beside it.</summary>
        void BurstOre(Unit node)
        {
            if (node == null || node.dying || node.oreLeft <= 0) return;
            OreBursts++;
            node.oreBurstLast = time;
            Vector2 c = node.pos;
            Vector3 at = node.Ground + Vector3.up * (OreStopHeight(node) * 0.55f);
            float radius = OreStopRadius(node);
            int lost = Mathf.Min(node.oreLeft, OreBurstLoss);
            node.oreLeft -= lost;
            OreChipped += lost;
            node.oreStruckAt = time;
            for (int i = units.Count - 1; i >= 0; i--)
            {
                var e = units[i];
                if (e == null || e.dying || !IsSide(e.team) || e.def.flying || e.Untargetable || e.inGrounds) continue;
                float d = (e.pos - c).magnitude;
                bool soldier = e.def.bodyRadius > 0f;
                if (soldier && d < NearBurst) e.Suppress(NearBurstWeight * (1f - d / NearBurst));
                float reach = OreBurstReach + radius + e.BodyRadius;
                if (d > reach) continue;
                float k = 1f - Saturate((d - radius - e.BodyRadius) / OreBurstReach);
                if (Sight != null && !RoundGets(at, e.Ground + Vector3.up * (e.BodyHeight * 0.6f), null, e)) k *= ShelterLeaves;
                if (soldier && e.posture == Posture.Prone) k *= 0.6f;
                if (!soldier) k *= e.def.building || e.def.Heavy ? 0.1f : 0.4f;
                if (k <= 0.01f) continue;
                // No one's: no kill to credit (the animals' way).
                float hp0 = e.hp;
                Damage(e, OreBurstDamage * k, c, null, true);
                if (IsSide(e.team))
                {
                    OreBurstHarm[e.team] += Mathf.Max(0f, hp0 - Mathf.Max(0f, e.hp));
                    if (e.dying) { OreBurstKills[e.team]++; if (e.def.harvester) OreBurstWorkerKills[e.team]++; }
                }
                if (!e.dying && k > 0.2f && e.def.IsMobile) Shove(e, e.pos - c, 3f * k);
            }
            Raise(new GameEvent { kind = GameEventKind.OreBurst, unit = node, type = UnitType.Ore, team = Neutral, pos = at, dir = Vector3.up, scale = 1f });
            // Its blast strikes the outcrops beside it (not itself), throws over the plants and breaks rocks near.
            oreBursting = node;
            Blast(at, OreBurstBlast, 0f, 0f, 0.15f);
            oreBursting = null;
            if (node.oreLeft <= 0) BreakOre(node);
        }

        /// <summary>Blast's part: every outcrop it reaches is struck, harder the nearer.</summary>
        void BlastOre(Vector3 at, float radius)
        {
            if (radius <= 0f) return;
            Vector2 c = new Vector2(at.x, at.z);
            for (int i = OreNodes.Count - 1; i >= 0; i--)
            {
                var n = i < OreNodes.Count ? OreNodes[i] : null;
                if (n == null || n == oreBursting || n.dying || n.oreLeft <= 0) continue;
                float r = OreStopRadius(n);
                Vector2 to = n.pos - c;
                float d = to.magnitude;
                if (d > radius + r) continue;
                float k = 1f - Saturate((d - r) / radius);
                Vector3 dir = d > 1e-3f ? new Vector3(to.x / d, 0.3f, to.y / d) : Vector3.up;
                StrikeOre(n, OreBlastPerMetre * radius * Mathf.Max(0.1f, k), n.Ground + Vector3.up * (OreStopHeight(n) * 0.5f) - dir * r, dir, true,
                          oreBursting != null ? k : -1f);
            }
        }

        /// <summary>A direct round (a vehicle's, the Mech's) stopped short of the man it was fired at: if what stopped it
        /// was an outcrop, it strikes it.</summary>
        void StrikeOreOnLine(Vector3 muzzle, Vector3 to, float damage)
        {
            if (Sight == null || OreNodes.Count == 0 || damage <= 0f) return;
            float stop = Sight.FirstStop(muzzle, to, Plants, boulders);
            var ore = Sight.StopOre;
            if (stop >= 1f || ore == null) return;
            Vector3 hit = muzzle + (to - muzzle) * stop;
            StrikeOre(ore, damage, hit, (to - muzzle).normalized, false);
        }

        /// <summary>What a round does to ore: its gun's damage, its rank and the Armory's weapons (no armour).</summary>
        float RoundOnOre(Unit s) => s == null ? 0f : s.def.damage * (1f + 0.15f * s.rank) * WeaponMul(s);

        /// <summary>The outcrop nearest a spot within `pad` of its edge, or null; `sparking` when one struck in the last
        /// few seconds is that near (a man by it looks for other cover).</summary>
        public Unit OreBeside(Vector2 p, float pad, out bool sparking)
        {
            sparking = false;
            Unit best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < OreNodes.Count; i++)
            {
                var n = OreNodes[i];
                if (n == null || n.dying) continue;
                float r = OreStopRadius(n) + pad;
                float d2 = (n.pos - p).sqrMagnitude;
                if (d2 > r * r) continue;
                if (time - n.oreStruckAt < OreSparkFor || n.oreBurstAt >= 0f) sparking = true;
                if (d2 < bestD) { bestD = d2; best = n; }
            }
            return best;
        }
    }
}
