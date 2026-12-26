// Unit.Survey.cs -- the Surveyor at his work, an outcrop's marks, the post's drawing, a man's aiming stakes (GameWorld.Survey).
// Left idle he goes to the next outcrop on his own half by himself; Hold keeps him where he is; any order comes first. An
// outcrop is read standing still beside it; shot at he stops, and begins again when it has been quiet a while.
using UnityEngine;
using StarForge.Sim;

namespace StarForge.World
{
    public sealed partial class Unit
    {
        // ---- an outcrop's: a bit for each side that has its bearing; a Depth Sheet's fifth given (once, whoever's)
        [System.NonSerialized] public int readBy;
        [System.NonSerialized] public bool deepened;

        // ---- the Survey Post's: the sheet it draws (-1 none)
        [System.NonSerialized] public int sheetDrawing = -1;
        [System.NonSerialized] public float sheetLeft, sheetTotal;

        // ---- a gun the Gun Sheet shows, by pact: its last showing is not cut short by an ordinary look (Spot)
        [System.NonSerialized] PerSide<float> gunShownUntil;
        public float GunShownTo(int pact) => gunShownUntil[pact];

        public void ShowGun(int pact, float until)
        {
            gunShownUntil[pact] = until;
            if (spotted[pact] < until) spotted[pact] = until;
        }

        // ---- the Surveyor's
        /// <summary>The outcrop he reads or walks to while his order is Survey.</summary>
        [System.NonSerialized] public Unit surveyNode;
        /// <summary>Seconds of the reading done.</summary>
        [System.NonSerialized] public float readFor;
        [System.NonSerialized] bool surveySent;
        [System.NonSerialized] float surveyIdleFor, surveyLookAt, surveyWalkAt, shunUntil;
        [System.NonSerialized] int surveyTries, surveyRebuild;
        [System.NonSerialized] float surveyNear;
        [System.NonSerialized] Vector2 shunAt;

        /// <summary>He reads within this of the outcrop's edge.</summary>
        public const float ReadWithin = 3f;
        /// <summary>Idle this long he goes back to work; quiet this long he begins a broken reading again.</summary>
        const float SurveyRest = 3f, ReadQuiet = 5f;
        const float ShunFor = 30f;

        /// <summary>The whole seam he ran from: its next outcrop is as near the enemy.</summary>
        public bool Shuns(Unit n) => world.time < shunUntil && (n.pos - shunAt).sqrMagnitude <= GameWorld.SeamReach * GameWorld.SeamReach;

        internal void ClearSurvey()
        {
            readBy = 0;
            deepened = false;
            sheetDrawing = -1;
            sheetLeft = sheetTotal = 0f;
            gunShownUntil = default;
            surveyNode = null;
            readFor = surveyIdleFor = surveyLookAt = surveyWalkAt = shunUntil = 0f;
            surveySent = false;
            surveyTries = 0;
            stakeClock = -1f;
            staked = false;
            if (def != null && def.type == UnitType.Ore) viewCount = -1;
        }

        public void OrderSurvey(Unit node, bool sent)
        {
            if (order == Order.Survey && surveyNode == node) { surveySent |= sent; return; }   // asked again: the reading goes on
            CancelAid();
            EndFireAt();
            order = Order.Survey;
            orderPos = node.pos;
            target = null;
            targetOrdered = false;
            buildTarget = null;
            hurry = false;
            surveyNode = node;
            surveySent = sent;
            surveyIdleFor = readFor = 0f;
            surveyTries = 0;
            surveyWalkAt = 0f;
            if (sent) workerFleeUntil = 0f;   // an order is obeyed at once, running or not
        }

        /// <summary>He runs from someone: by himself he does not come straight back to that seam, and idle his place is where
        /// he runs to (Unit.Brace looks for shelter about it).</summary>
        void SurveyorRan(Vector2 to)
        {
            readFor = 0f;
            surveyTries = 0;
            if (order == Order.Survey && !surveySent) DropOutcrop();
            if (order == Order.Idle) orderPos = to;
        }

        void DropOutcrop()
        {
            shunAt = surveyNode.pos;
            shunUntil = world.time + ShunFor;
            orderPos = pos;
            surveyNode = null;
            order = Order.Idle;
            surveyLookAt = 0f;
        }

        void TickSurveyor(float dt)
        {
            float now = world.time;
            if (order == Order.Idle)
            {
                bool quiet = target == null && (!Moving || Braced) && now - lastFiredAtT > ReadQuiet && now - lastDamagedT > ReadQuiet;
                surveyIdleFor = quiet ? surveyIdleFor + dt : 0f;
                if (surveyIdleFor < SurveyRest || now < surveyLookAt || !MayGoReading) return;
                surveyLookAt = now + 2f;
                var next = world.NextToRead(this);
                if (next != null) OrderSurvey(next, false);
                return;
            }
            surveyIdleFor = 0f;
            if (order != Order.Survey) { readFor = 0f; return; }

            var n = surveyNode;
            if (!world.Unread(team, n))
            {
                // Read, dug out or broken: the rest of a seam he was sent to, else the next by himself.
                var next = surveySent ? world.NextOfSeam(this, orderPos) : null;
                if (next != null) { Vector2 seam = orderPos; OrderSurvey(next, true); orderPos = seam; }
                else if ((next = world.NextToRead(this)) != null) OrderSurvey(next, false);
                else { surveyNode = null; order = Order.Idle; Halt(); }
                return;
            }
            if (Dist(n) - n.def.radius > ReadWithin)
            {
                readFor = 0f;
                if (SoldierBusy) { surveyTries = 0; return; }
                if (now < surveyWalkAt) return;
                surveyWalkAt = now + 1.8f;
                // Ways lost to a rebuild, or on a walk that gets on, are no sign that there is none.
                float left = Dist(n);
                if (surveyTries == 0 || surveyRebuild != GameWorld.NavRebuildsStarted || left < surveyNear - 3f)
                {
                    surveyTries = Mathf.Min(surveyTries, 1);
                    surveyRebuild = GameWorld.NavRebuildsStarted;
                    surveyNear = left;
                }
                if (surveyTries > 0 && Moving) return;
                // No way ends by it (walled in since): given up, and said to whoever sent him.
                if (++surveyTries > 4)
                {
                    if (surveySent) world.SayWhy(team, WhyCause.NoWayToOutcrop, n.pos, "There is no way to that outcrop");
                    DropOutcrop();
                    return;
                }
                MoveToOre(n);
                return;
            }
            surveyTries = 1;
            if (Moving) { Halt(); return; }
            if (now - lastFiredAtT < ReadQuiet || now - lastDamagedT < ReadQuiet || SoldierBusy) { readFor = 0f; return; }
            working = true;
            readFor += dt;
            if (readFor < world.ReadTime) return;
            readFor = 0f;
            if (world.TakeBearing(team, n, this)) surveyIdleFor = 0f;
        }

        /// <summary>A defence position (Unit.Brace) he took while idle does not keep him from his work.</summary>
        bool MayGoReading => (mode == SoldierMode.Free || Braced) && !world.Truce && !inGrounds;

        // ---- a soldier's aiming stakes (the Stake Sheet)
        [System.NonSerialized] Vector2 stakeAt;
        [System.NonSerialized] float stakeClock = -1f;
        [System.NonSerialized] bool staked;
        /// <summary>His stakes are out and he stands by them.</summary>
        public bool Staked => staked && (pos - stakeAt).sqrMagnitude <= GameWorld.StakeLeash * GameWorld.StakeLeash;

        /// <summary>His place and how long he has had it: leaving it, or being shot at before the stakes stand, begins it again.</summary>
        internal void TickStake(float now)
        {
            bool moved = stakeClock < 0f || (pos - stakeAt).sqrMagnitude > GameWorld.StakeLeash * GameWorld.StakeLeash;
            if (moved) staked = false;
            if (staked) return;
            if (moved || wounded || deserted || lastFiredAtT > stakeClock || lastDamagedT > stakeClock) { stakeAt = pos; stakeClock = now; return; }
            if (now - stakeClock >= GameWorld.StakeAfter) staked = true;
        }
    }
}
