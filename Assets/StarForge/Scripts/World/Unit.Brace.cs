// Unit.Brace.cs -- defence positions (2026-11-25, the user's "units take proper defense positions"). A soldier on
// Hold, or standing idle where he was sent, with nothing in sight, takes cover near where he stands, against the
// side the enemy will come from (GameWorld.BraceFace: an enemy his side sees within 70 m, else the enemy's side of
// the map, leaning toward the way he was sent), crouches there and stays: as in any cover, when the enemy shows he
// fights from it (Unit.Soldier's in-cover rules). Before, a man looked for cover only once fired on, and a group
// sent somewhere stood in the open in a ring. Reach: Hold 4 m from where he stands, Idle 7 m from where he was sent
// (the AI's guard post re-orders an idle man past 14 m from it). One rationed look on arrival (TakeCoverLook), again
// only every 12 s after finding nothing. Any new order ends it (ReadOrder takes him out of cover).
using UnityEngine;
using StarForge.Sim;

namespace StarForge.World
{
    public sealed partial class Unit
    {
        /// <summary>The A/B: no defence positions (the old rule). Cleared on play stop.</summary>
        public static bool LegacyBrace;
        public const float BraceReachIdle = 7f, BraceReachHold = 4f;

        [System.NonSerialized] bool braced;
        [System.NonSerialized] Vector2 braceFrom, braceOrderPos;
        [System.NonSerialized] float braceLookAt;
        [System.NonSerialized] int braceFails;
        /// <summary>Where the side it braced against lies (trials).</summary>
        [System.NonSerialized] public Vector2 braceFace;

        /// <summary>In a defence position he took (or on his way to it).</summary>
        public bool Braced => braced && (mode == SoldierMode.InCover || mode == SoldierMode.ToCover);

        /// <summary>Top of Think: where the order he is on was given from (its way says which way he faces at its end).</summary>
        void BraceNote()
        {
            if ((orderPos - braceOrderPos).sqrMagnitude > 36f)
            {
                braceOrderPos = orderPos;
                braceFrom = pos;
                braceFails = 0;
                braceLookAt = 0f;
            }
        }

        /// <summary>Think's branch with nothing to shoot at: keeps a braced man in his place (true), or, idle or holding
        /// and settled, looks once for a place to brace in and goes there.</summary>
        bool BraceTick()
        {
            if (LegacyBrace) { braced = false; return false; }
            bool standing = (order == Order.Idle || order == Order.Hold) && !hurry && !deserted;
            if (braced)
            {
                // Never got to his place (a path lost, a long way round): no brace in the open; look again.
                if (mode == SoldierMode.InCover && Dist(coverAt) > 1.5f) { braced = false; mode = SoldierMode.Free; braceLookAt = 0f; return false; }
                if (standing && (mode == SoldierMode.InCover || mode == SoldierMode.ToCover))
                {
                    if (mode == SoldierMode.InCover)
                    {
                        float t = world.time;
                        // Firing into the fog over a low wall he must be up (BlindFire refuses a ducked man there).
                        if (t < blindFireUntil && leanSide == GameWorld.RiseOver) posture = Posture.Stand;
                        else if (Live(target) && leanSide == GameWorld.RiseOver && !hiding) RiseAndDuck();   // a target that does not fire back: up over the wall for it
                        else if (posture != Posture.Prone) posture = Posture.Crouch;
                        // Still shot at from where he cannot see: he keeps his head down.
                        if (t - lastFiredAtT >= 3f) hiding = false;
                    }
                    return true;
                }
                braced = false;
            }
            // A man with a target (one that does not fire back, a lane held for a friend) is at his work, not idle.
            if (!standing || mode != SoldierMode.Free || Moving || noMind || inGrounds || world.Truce || (Live(target) && Dist(target) - target.def.radius <= def.range)) return false;
            float now = world.time;
            // Not while shot at, firing, or firing at a point he lost a man at (blind fire holds him where he is).
            if (now < braceLookAt || now - lastFiredAtT < 3f || now - firedAt < 3f || now < blindFireUntil) return false;
            if (!world.TakeCoverLook()) { braceLookAt = now + 0.5f; return false; }
            braceLookAt = now + 12f;
            bool hold = order == Order.Hold;
            Vector2 anchor = hold ? pos : orderPos;
            braceFace = world.BraceFace(this, braceFrom, braceOrderPos, hold);
            if (!world.FindBraceSpot(this, braceFace, anchor, hold ? BraceReachHold : BraceReachIdle, out var spot, out bool here))
            {
                braceFails++;
                return false;
            }
            braced = true;
            hiding = false;
            StopLeaning();
            rushing = false;
            if (here)
            {
                // Sheltered where he stands already: he takes it there.
                coverAt = pos;
                mode = SoldierMode.InCover;
                posture = Posture.Crouch;
                coverStayUntil = now + 2.5f;
            }
            else
            {
                coverAt = spot;
                coverBy = now + Dist(spot) / Mathf.Max(0.5f, def.speed) + 2f;
                mode = SoldierMode.ToCover;
                posture = Posture.Stand;
                MoveTo(spot);
            }
            world.BraceMoves++;
            return true;
        }
    }
}
