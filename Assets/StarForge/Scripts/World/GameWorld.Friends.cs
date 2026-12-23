// GameWorld.Friends.cs -- friendly fire and the Mech's guns (2026-11-25): which of its side's men a Mech gun would
// catch, for its knight's judgement (MechCore.FriendsOk, MechBrain.FriendSpend) and for the guns that strike along a
// line or a cone (FireMechGun). The soldiers' and vehicles' rules are in GameWorld.Tactical (FriendInLane,
// RoundStrikes) and Unit.SideArms (FriendsAllow); numbers in TacticalRules.
using System.Collections.Generic;
using UnityEngine;
using StarForge.Sim;
using static StarForge.SFMath;

namespace StarForge.World
{
    public partial class GameWorld
    {
        /// <summary>The Mech's counters for the trials: shots fired with friends at risk, friends its guns struck and killed.</summary>
        public int MechShotsOverFriends, MechFriendHits, MechFriendKills;
        /// <summary>Each side's men within `MechFriendReach` of its Mech, gathered once a tick: its guns' validity tests ask
        /// for them per target and per gun, several times a second.</summary>
        readonly List<Unit>[] mechFriends = new List<Unit>[MaxSides];
        readonly float[] mechFriendsAt = new float[MaxSides];
        const float MechFriendReach = 60f;
        /// <summary>What MechFriendsRisked says for a beam with a friend on it: more than any knight risks.</summary>
        public const int BeamBlocked = 99;

        /// <summary>A new match forgets the last one's lists (a restart in one scene may meet an equal clock).</summary>
        void ResetMechFriends()
        {
            for (int t = 0; t < MaxSides; t++) { mechFriendsAt[t] = -1f; (mechFriends[t] ??= new List<Unit>(32)).Clear(); }
        }

        /// <summary>Its side's and its allies' men on the ground within `MechFriendReach` of <paramref name="m"/> (not itself, not aircraft or
        /// buildings, not the grounds' guests, not deserters while it is out to punish them: those are its targets).
        /// Kept for the tick: read it, never change it.</summary>
        List<Unit> MechFriendsNear(Unit m)
        {
            int side = m.team;
            var into = mechFriends[side];
            if (mechFriendsAt[side] == time) return into;
            mechFriendsAt[side] = time;
            into.Clear();
            CellRange(m.pos, MechFriendReach + LargestRadius, out int x0, out int x1, out int z0, out int z1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int i = gridHead[z * GRID + x]; i >= 0; i = gridNext[i])
                    {
                        var o = i < units.Count ? units[i] : null;
                        if (o == null || o == m || o.dying || !Allied(o.team, m.team) || o.def.flying || o.def.building || o.Untargetable) continue;
                        if (o.deserted && o.team == m.team && Purging(m.team)) continue;
                        if ((o.pos - m.pos).sqrMagnitude <= MechFriendReach * MechFriendReach) into.Add(o);
                    }
            return into;
        }

        /// <summary>Is <paramref name="o"/> on the beam from <paramref name="muzzle"/> to <paramref name="aim"/>, short of
        /// <paramref name="t"/>, at a height his body takes it? Its distance along the flat line, or -1.</summary>
        static float OnBeam(Unit o, Vector3 muzzle, Vector3 aim, Unit t, float width)
        {
            Vector2 a = new Vector2(muzzle.x, muzzle.z), ab = new Vector2(aim.x, aim.z) - a;
            float len = ab.magnitude;
            if (len < 1e-3f) return -1f;
            Vector2 dir = ab / len, ao = o.pos - a;
            float along = Vector2.Dot(ao, dir);
            if (along < 0.5f || along > len - t.def.radius) return -1f;
            if (Mathf.Abs(ao.x * dir.y - ao.y * dir.x) > o.BodyRadius + width) return -1f;
            float y = Mathf.Lerp(muzzle.y, aim.y, along / len);
            return y <= o.Ground.y + o.BodyHeight + 0.2f ? along : -1f;
        }

        /// <summary>How many of its side's men a shot of this Mech gun at <paramref name="t"/> would catch: by the burst at
        /// the target, along the railgun's line or the cannon's and laser's beam, or in the flame's cone. The knight
        /// weighs it (MechCore.FriendsOk); his order and temper and what he is about decide how many he will risk.</summary>
        public int MechFriendsRisked(Unit m, MechCore core, MechGun g, Unit t)
        {
            var part = g.part;
            float reach = core.Range(g);
            if (part.id == MechWeapon.Flamer || part.id == MechWeapon.FlameTower)
            {
                Vector2 f2 = (t.pos - m.pos).normalized;
                float cosHalf = Mathf.Cos(part.coneDeg * Mathf.Deg2Rad);
                int n = 0;
                foreach (var o in MechFriendsNear(m))
                {
                    if (o.dying) continue;
                    Vector2 d = o.pos - m.pos;
                    float dist = d.magnitude - o.def.radius;
                    if (dist > reach) continue;
                    if (dist > 2.5f && Vector2.Dot(d.normalized, f2) < cosHalf - 0.05f) continue;
                    n++;
                }
                return n;
            }
            if (part.id == MechWeapon.Railgun || part.id == MechWeapon.Gatling || part.id == MechWeapon.Laser)
            {
                if (t.def.flying) return 0;
                Vector3 muzzle = core.Muzzle(g), aim = AimPoint(t);
                if (part.id == MechWeapon.Railgun) aim = muzzle + (aim - muzzle).normalized * (reach + 6f);
                int n = 0;
                foreach (var o in MechFriendsNear(m))
                    if (!o.dying && part.id == MechWeapon.Railgun
                        ? DistToSegment(o.pos, new Vector2(muzzle.x, muzzle.z), new Vector2(aim.x, aim.z)) <= o.def.radius + 0.8f
                        : !o.dying && OnBeam(o, muzzle, aim, t, 0.3f) >= 0f)
                        n++;
                // The cannon's and the laser's beam stop at the first body: a friend on it takes every round and the target
                // none, a loss with no gain, so no knight fires it (the railgun's slug goes on through him).
                if (n > 0 && part.id != MechWeapon.Railgun) return BeamBlocked;
                return n;
            }
            if (part.splash > 0f && !t.def.flying)
            {
                float r = part.splash + 1.5f;
                int n = 0;
                foreach (var o in MechFriendsNear(m))
                {
                    if (o.dying) continue;
                    float need = r + o.BodyRadius;
                    Vector3 v = o.Velocity;
                    if ((o.pos - t.pos).sqrMagnitude < need * need || (o.pos + new Vector2(v.x, v.z) - t.pos).sqrMagnitude < need * need) n++;
                }
                return n;
            }
            return 0;
        }

        /// <summary>The nearest of its side's men on a Mech's beam to <paramref name="t"/> (the rotary cannon's or the
        /// laser's), who takes the shot instead; null if none.</summary>
        Unit MechBeamFriend(Unit m, Vector3 muzzle, Vector3 aim, Unit t, float reach)
        {
            if (TacticalRules.LegacyFriendlyFire || t.def.flying) return null;
            Unit best = null;
            float bestAlong = float.MaxValue;
            foreach (var o in MechFriendsNear(m))
            {
                if (o.dying) continue;
                float along = OnBeam(o, muzzle, aim, t, 0.3f);
                if (along >= 0f && along < bestAlong) { best = o; bestAlong = along; }
            }
            return best;
        }

        /// <summary>A Mech's gun struck one of its own side's men: his source is himself (no alarm, no kill for the enemy, a
        /// loss to morale), as from a friend's burst; only the punishment's shots are the Mech's own.</summary>
        void MechStrikesFriend(Unit o, float dmg, Vector2 from)
        {
            MechFriendHits++;
            Damage(o, dmg, from, o, false);
            if (o.dying) MechFriendKills++;
        }
    }
}
