// GameWorld.Brace.cs -- the places a defence takes (Unit.Brace): FindCoverSpot's search judged against a side the
// enemy is expected from rather than a man in sight. The expected enemy is three points 30 m out (ahead and 25
// degrees either way), each as a standing gun; a place scores by how much of a crouched man they would see of him,
// by whether he could fire toward them from it, and by the walk, as FindCoverSpot scores. Same places tried
// (behind rocks, trunks, wrecks, friends' tanks and structures, along low walls, in ditches, folds), same ore rule
// (only if nothing else would do, never by one that sparks), same friend spacing, same walkable-path test.
using System.Collections.Generic;
using UnityEngine;
using static StarForge.SFMath;

namespace StarForge.World
{
    public sealed partial class GameWorld
    {
        /// <summary>Defence positions taken (Unit.BraceTick); trials read it as a difference.</summary>
        public int BraceMoves;
        const float BraceFoeAt = 30f, BraceFan = 25f * Mathf.Deg2Rad, BraceSeesFoe = 70f;
        readonly List<Vector3> braceShelters = new List<Vector3>(32);
        readonly Vector2[] braceFrom = new Vector2[3];
        readonly Vector3[] braceGun = new Vector3[3];

        /// <summary>Which way a defence faces: the nearest enemy that fights back his side sees within 70 m; else the
        /// enemy's side of the map (its start: the Mech's bay faces it too), leaning toward the way he was sent if that
        /// way went toward it, or the way he faces on Hold if not away from it.</summary>
        public Vector2 BraceFace(Unit u, Vector2 legFrom, Vector2 legTo, bool hold)
        {
            Unit seen = null;
            float bestD = BraceSeesFoe * BraceSeesFoe;
            CellRange(u.pos, BraceSeesFoe, out int x0, out int x1, out int z0, out int z1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int i = gridHead[z * GRID + x]; i >= 0; i = gridNext[i])
                    {
                        var o = i < units.Count ? units[i] : null;
                        if (o == null || o.dying || o.team == u.team || o.team > 1 || o.def.flying || !FightsBack(o) || !Sees(u.team, o)) continue;
                        float d = (o.pos - u.pos).sqrMagnitude;
                        if (d < bestD) { bestD = d; seen = o; }
                    }
            if (seen != null) return Norm(seen.pos - u.pos);
            Vector2 foe = Norm(map.StartPos(1 - Mathf.Clamp(u.team, 0, 1)) - u.pos);
            Vector2 leg = legTo - legFrom;
            if (!hold && leg.sqrMagnitude > 16f)
            {
                leg.Normalize();
                if (Vector2.Dot(leg, foe) > 0f) return Norm(leg + foe);
            }
            if (hold)
            {
                Vector2 fw = new Vector2(Mathf.Sin(u.yaw), Mathf.Cos(u.yaw));
                if (Vector2.Dot(fw, foe) > -0.2f) return Norm(fw * 0.6f + foe * 0.4f);
            }
            return foe;
        }

        /// <summary>For trials: how much of a crouched man at this place three standing guns 30 m out toward
        /// <paramref name="face"/> (and 25 degrees either way) would not see, 0 open to 1 hidden.</summary>
        public float BraceShelterProbe(Vector2 p, Vector2 face, int team)
        {
            if (Sight == null) return 0f;
            shelterTeam = team;
            face = Norm(face);
            float sum = 0f;
            for (int k = 0; k < 3; k++)
            {
                float a = (k - 1) * BraceFan;
                Vector2 d = new Vector2(face.x * Mathf.Cos(a) - face.y * Mathf.Sin(a), face.x * Mathf.Sin(a) + face.y * Mathf.Cos(a));
                Vector2 f = p + d * BraceFoeAt;
                coverOreLines = 0; coverOre = null;
                sum += CoverShare(p, f, new Vector3(f.x, Sight.GroundAt(f.x, f.y) + StandingGun, f.y));
            }
            return sum / 3f;
        }

        /// <summary>The best place within reach of the anchor to hold against the side <paramref name="face"/> points to,
        /// if one beats where he stands; <paramref name="here"/> when where he stands already shelters him and nothing beats
        /// it. False if neither.</summary>
        public bool FindBraceSpot(Unit u, Vector2 face, Vector2 anchor, float reach, out Vector2 best, out bool here)
        {
            best = default;
            here = false;
            CoverSearches++;
            lineWatch.Restart();
            bool got = BraceSpot(u, face, anchor, reach, out best, out here);
            lineWatch.Stop();
            LinesMs += lineWatch.Elapsed.TotalMilliseconds;
            if (got) CoverFound++;
            return got;
        }

        bool BraceSpot(Unit u, Vector2 face, Vector2 anchor, float reach, out Vector2 best, out bool hereOk)
        {
            best = default;
            hereOk = false;
            shelterTeam = u.team;
            if (u.inGrounds || Sight == null) return false;
            face = Norm(face);
            for (int k = 0; k < 3; k++)
            {
                float a = (k - 1) * BraceFan;
                Vector2 d = new Vector2(face.x * Mathf.Cos(a) - face.y * Mathf.Sin(a), face.x * Mathf.Sin(a) + face.y * Mathf.Cos(a));
                Vector2 p = u.pos + d * BraceFoeAt;
                braceFrom[k] = p;
                braceGun[k] = new Vector3(p.x, Sight.GroundAt(p.x, p.y) + StandingGun, p.y);
            }
            Vector2 foe = braceFrom[1];
            float look = reach + Vector2.Distance(u.pos, anchor);
            braceShelters.Clear();
            foreach (var h in Hulks)
                if (braceShelters.Count < MostShelters && (h.at - u.pos).sqrMagnitude < (look + h.radius) * (look + h.radius))
                    braceShelters.Add(new Vector3(h.at.x, h.at.y, h.radius));
            if (TanksAlive(u.team) > 0)
            {
                CellRange(u.pos, look + LargestRadius, out int tx0, out int tx1, out int tz0, out int tz1);
                for (int tz = tz0; tz <= tz1; tz++)
                    for (int tx = tx0; tx <= tx1; tx++)
                        for (int i = gridHead[tz * GRID + tx]; i >= 0; i = gridNext[i])
                        {
                            var o = i < units.Count ? units[i] : null;
                            if (o == null || o.dying || o.team != u.team || !IsTankLike(o) || braceShelters.Count >= MostShelters) continue;
                            if ((o.pos - u.pos).sqrMagnitude < (look + o.BodyRadius) * (look + o.BodyRadius))
                                braceShelters.Add(new Vector3(o.pos.x, o.pos.y, o.BodyRadius));
                        }
            }
            foreach (var b in boulders)
            {
                if (b == null || b.smashed || (b.Pos - u.pos).sqrMagnitude > look * look) continue;
                braceShelters.Add(new Vector3(b.Pos.x, b.Pos.y, b.Radius));
                if (braceShelters.Count >= MostShelters) break;
            }
            for (int i = 0; i < Sight.Structures.Count && braceShelters.Count < MostShelters; i++)
            {
                var o = Sight.Structures[i];
                if (o != null && !o.dying && o.Complete && (o.pos - u.pos).sqrMagnitude < (look + o.def.radius) * (look + o.def.radius))
                    braceShelters.Add(new Vector3(o.pos.x, o.pos.y, o.def.radius));
            }
            if (Plants != null) Sight.TrunksNear(u.pos, look, Plants, braceShelters, MostShelters);
            // Ore: the nearest outcrop, a last choice (as FindCoverSpot's).
            Unit ore1 = null;
            float d1 = float.MaxValue;
            for (int i = 0; i < OreNodes.Count; i++)
            {
                var n = OreNodes[i];
                if (n == null || n.dying || n.oreLeft <= 0) continue;
                float d = (n.pos - u.pos).sqrMagnitude;
                if (d < d1 && d < (look + n.def.radius) * (look + n.def.radius)) { d1 = d; ore1 = n; }
            }
            if (ore1 != null) braceShelters.Add(new Vector3(ore1.pos.x, ore1.pos.y, ore1.def.radius));

            float Sheltered(Vector2 p)
            {
                coverOreLines = 0; coverOre = null;
                return (CoverShare(p, braceFrom[0], braceGun[0]) + CoverShare(p, braceFrom[1], braceGun[1]) + CoverShare(p, braceFrom[2], braceGun[2])) / 3f;
            }
            float bestScore = float.MinValue, bestOre = float.MinValue;
            Vector2 chosen = default, chosenOre = default;
            float hereCover = Sheltered(u.pos);
            float hereOre = OreShelterCost(u.pos, hereCover, 6);
            bool onWall = Sight.WallUnder(u.pos, 0f) != null;
            float herePlain = hereCover * 4f - hereOre + (CanFireToward(u.pos, foe) ? 2f : 0f) - (onWall ? 4f : 0f);
            void Try(Vector2 p, float apart = 1.2f)
            {
                if (!map.InBounds(p, 2f) || !Walkable(p, 0.5f)) return;
                if (Sanct != null && Sanct.Contains(p)) return;
                if ((p - anchor).sqrMagnitude > reach * reach) return;
                float walk = (p - u.pos).magnitude;
                float cover = Sheltered(p);
                if (cover < 0.6f) return;
                float oreCost = OreShelterCost(p, cover, 6);
                if (oreCost >= OreCoverSparking) return;
                float score = cover * 4f - walk / 6f - oreCost;
                if (CanFireToward(p, foe)) score += 2f;
                if (score <= herePlain + 0.3f) return;
                if (score <= (oreCost > 0f ? bestOre : bestScore)) return;
                if (TakenByFriend(u, p, apart)) return;
                if (oreCost > 0f) { bestOre = score; chosenOre = p; }
                else { bestScore = score; chosen = p; }
            }
            foreach (var s in braceShelters)
            {
                Vector2 c = new Vector2(s.x, s.y);
                float r = s.z + 0.6f;
                Vector2 toBehind = Norm(c - foe);
                Vector2 side = new Vector2(-toBehind.y, toBehind.x);
                Try(c + toBehind * r);
                float edge = Mathf.Max(0.05f, s.z - 0.15f);
                Try(c + toBehind * (r * 0.8f) + side * edge);
                Try(c + toBehind * (r * 0.8f) - side * edge);
            }
            if (Sight.Runs.Count > 0)
            {
                nearRuns.Clear();
                foreach (var w in Sight.Runs)
                {
                    if (w.smashed) continue;
                    float dw = w.Distance(u.pos);
                    if (dw <= look) nearRuns.Add((dw, w));
                }
                nearRuns.Sort(ByDistance);
                int walls = 0, lows = 0;
                for (int i = 0; i < nearRuns.Count && (walls < 8 || lows < 4); i++)
                {
                    var w = nearRuns[i].w;
                    bool tall = w.height - 0.06f >= MapGenerator.DuckedClear;
                    if (tall ? walls++ >= 8 : lows++ >= 4) continue;
                    Vector2 ab = w.b - w.a;
                    float len = ab.magnitude;
                    if (len < 0.5f) continue;
                    Vector2 n = new Vector2(-ab.y, ab.x) / len;
                    if (Vector2.Dot(foe - w.Mid, n) > 0f) n = -n;
                    float off = w.half + MapGenerator.WallPad + 0.08f;
                    int places = tall ? Mathf.Clamp(Mathf.RoundToInt(len), 1, 4) : 3;
                    for (int k = 0; k < places; k++)
                    {
                        Vector2 p = w.a + ab * (tall ? (k + 0.5f) / places : 0.2f + 0.3f * k) + n * off;
                        if (!tall) Try(p);
                        else if (w.top - Sight.GroundAt(p.x, p.y) >= MapGenerator.DuckedClear) Try(p, 0.95f);
                    }
                }
            }
            foreach (var dt in Ditches)
            {
                if (MapGenerator.SegmentDistance(anchor, dt.a, dt.b) > reach) continue;
                Vector2 ab = dt.b - dt.a;
                float t = Mathf.Clamp01(Vector2.Dot(anchor - dt.a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                Try(dt.a + ab * t);
                Try(dt.a + ab * Mathf.Clamp01(t + 0.25f));
                Try(dt.a + ab * Mathf.Clamp01(t - 0.25f));
            }
            for (int k = 0; k < 6; k++)
            {
                float a = k * Mathf.PI / 3f;
                Try(anchor + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Mathf.Min(5f, reach));
            }
            if (bestScore <= float.MinValue && bestOre > float.MinValue && (hereCover < 0.5f || hereOre >= OreCoverSparking)) { bestScore = bestOre; chosen = chosenOre; }
            if (bestScore <= float.MinValue)
            {
                // Nothing better within reach: where he stands will do if it already shelters him (not on a wall's band).
                hereOk = hereCover >= 0.6f && !onWall && hereOre < OreCoverSparking && (u.pos - anchor).sqrMagnitude <= reach * reach;
                if (hereOk) best = u.pos;
                return hereOk;
            }
            coverPath ??= new UnityEngine.AI.NavMeshPath();
            int areas = u.agent != null ? u.agent.areaMask : GroundAreas;
            if (!UnityEngine.AI.NavMesh.CalculatePath(u.Ground, map.Ground(chosen), areas, coverPath) ||
                coverPath.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) return false;
            best = chosen;
            return true;
        }

        /// <summary>Could he fire toward the expected enemy from there: a crouched gun clear for 15 m that way, or a
        /// standing one over what is in front of him, or one leaning out past its side (CanFireFrom's rule, at a point).</summary>
        bool CanFireToward(Vector2 spot, Vector2 foe)
        {
            Vector2 to = foe - spot;
            float len = to.magnitude;
            if (len < 1e-3f) return true;
            to /= len;
            Vector2 at2 = spot + to * Mathf.Min(15f, len);
            Vector3 gun = new Vector3(spot.x, Sight.GroundAt(spot.x, spot.y) + CrouchGun, spot.y) + new Vector3(to.x, 0f, to.y) * 0.7f;
            Vector3 aim = new Vector3(at2.x, Sight.GroundAt(at2.x, at2.y) + 1.0f, at2.y);
            if (Sight.FirstStop(gun, aim, Plants, boulders) >= 1f) return true;
            if (Sight.FirstStop(gun + Vector3.up * (StandingGun - CrouchGun), aim, Plants, boulders) >= 1f) return true;
            Vector3 lean = new Vector3(-to.y, 0f, to.x) * LeanOut;
            return Sight.FirstStop(gun + lean, aim, Plants, boulders) >= 1f || Sight.FirstStop(gun - lean, aim, Plants, boulders) >= 1f;
        }
    }
}
