// WalkCutscene.cs — backlog 29/79: a scripted walk filmed with the beta third-person view (FollowCamera).
// A real unit walks a route by GameWorld.CmdMove, the order the mouse gives; an escort (a Mauler) drives
// beside it. At one leg a point is fired on by CmdFireAt (the player's "Fire at ground"), so every shot is the
// simulation's own, by the rules' odds: the escort if the rules let it (only infantry and mortars fire blind,
// Unit.CanFireAtGround, so a Mauler does not), else the walker. A Mauler's own shots need a target: an enemy
// or anything CmdAttack takes, which a later cutscene can add.
// No puppet, no control, no enemy needed. The player can leave at any time (FollowCamera's key or Esc):
// the cutscene then ends and the units keep their last order. Check: ThirdPersonTrials.Run (its walk part).
using System.Collections;
using System.Collections.Generic;
using StarForge.World;
using UnityEngine;

namespace StarForge.View
{
    public sealed class WalkCutscene : MonoBehaviour
    {
        const float Reached = 2.5f, StuckAfter = 6f, LegCap = 90f, FireFor = 5f;

        /// <summary>Progress words while it runs ("walking ..."), then "done: ..." or "ended: ...".</summary>
        public string report = "starting";
        public bool Finished { get; private set; }
        public bool Completed { get; private set; }
        /// <summary>Fire events from the unit that fired at the point.</summary>
        public int Shots { get; private set; }
        /// <summary>Who fired at the point (null if none could).</summary>
        public Unit Shooter { get; private set; }
        public int Reissued { get; private set; }

        PlayerController pc;
        GameWorld world;
        Unit walker, escort;
        Vector2[] route;
        int fireLeg;
        Vector2 fireAt;
        readonly List<Unit> one = new List<Unit>(1);

        /// <summary>Walks <paramref name="walker"/> through <paramref name="route"/> with the camera behind it. With an escort,
        /// it drives 5 m to the walker's right; on reaching leg <paramref name="fireAtLeg"/> (-1: never) <paramref name="target"/>
        /// is fired on (see the file's head). Null if the view cannot follow the walker.</summary>
        public static WalkCutscene Play(PlayerController pc, Unit walker, Unit escort, Vector2[] route, int fireAtLeg = -1, Vector2 target = default)
        {
            if (pc == null || pc.Follow == null || route == null || route.Length == 0 || !pc.Follow.Begin(walker, true)) return null;
            var c = new GameObject("WalkCutscene").AddComponent<WalkCutscene>();
            c.pc = pc; c.world = pc.world; c.walker = walker; c.escort = escort;
            c.route = route; c.fireLeg = fireAtLeg; c.fireAt = target;
            return c;
        }

        void OnEnable() { if (world != null) world.Event += OnWorldEvent; }
        void OnDisable() { if (world != null) world.Event -= OnWorldEvent; }

        void OnWorldEvent(GameEvent e)
        {
            if (e.kind == GameEventKind.Fire && Shooter != null && ReferenceEquals(e.unit, Shooter)) Shots++;
        }

        IEnumerator Start()
        {
            world.Event -= OnWorldEvent;
            world.Event += OnWorldEvent;
            var follow = pc.Follow;
            for (int leg = 0; leg < route.Length; leg++)
            {
                var p = route[leg];
                var from = walker.pos;
                var side = Side(from, p);
                Order(walker, p);
                if (Unit.Live(escort)) Order(escort, p + side * 5f);
                float start = world.time, lastGain = world.time;
                var mark = walker.pos;
                while (true)
                {
                    if (!Unit.Live(walker)) { End($"ended: the walker fell on leg {leg + 1}"); yield break; }
                    if (follow.State != FollowCamera.Phase.Follow || !ReferenceEquals(follow.Target, walker))
                    { End($"ended: the view was left on leg {leg + 1} ({follow.LastEnd})"); yield break; }
                    float d = (walker.pos - p).magnitude;
                    if (d < Reached) break;
                    // Progress is ground walked, not distance to the point: a path round water or a ravine leads away first.
                    if ((walker.pos - mark).sqrMagnitude > 0.25f) { mark = walker.pos; lastGain = world.time; }
                    // Standing still: give the order again (a rebuilt NavMesh can take a path away; never read that as arrival).
                    if (world.time - lastGain > StuckAfter)
                    {
                        if (++Reissued > 6) { End($"ended: standing {d:0.0} m short on leg {leg + 1}"); yield break; }
                        Order(walker, p);
                        lastGain = world.time;
                    }
                    if (world.time - start > LegCap) { End($"ended: leg {leg + 1} over {LegCap:0} s"); yield break; }
                    report = $"walking leg {leg + 1}/{route.Length}, {d:0.0} m to go";
                    yield return null;
                }
                if (leg == fireLeg)
                {
                    Shooter = Unit.Live(escort) && escort.CanFireAtGround ? escort : walker.CanFireAtGround ? walker : null;
                    if (Shooter == null) continue;
                    one.Clear(); one.Add(Shooter);
                    world.CmdFireAt(one, fireAt);
                    float until = world.time + FireFor;
                    while (world.time < until && Unit.Live(walker) && follow.State == FollowCamera.Phase.Follow)
                    {
                        report = $"walking: {Shooter.def.type} firing ({Shots} shots)";
                        yield return null;
                    }
                    // Fired at the last point: the order would go on after the scene (any next leg's move ends it).
                    if (leg == route.Length - 1 && Unit.Live(Shooter)) world.CmdStop(one);
                    if (!Unit.Live(walker)) { End($"ended: the walker fell on leg {leg + 1}"); yield break; }
                    if (follow.State != FollowCamera.Phase.Follow || !ReferenceEquals(follow.Target, walker))
                    { End($"ended: the view was left on leg {leg + 1} ({follow.LastEnd})"); yield break; }
                }
            }
            Completed = true;
            End($"done: {route.Length} legs, {Shots} shots by {(Shooter != null ? Shooter.def.type.ToString() : "nobody")}, {Reissued} orders given again");
        }

        void Order(Unit u, Vector2 p)
        {
            one.Clear(); one.Add(u);
            world.CmdMove(one, p, false);
        }

        static Vector2 Side(Vector2 from, Vector2 to)
        {
            var d = to - from;
            return d.sqrMagnitude < 1e-4f ? Vector2.right : new Vector2(d.y, -d.x).normalized;
        }

        /// <summary>Ends the cutscene; the view goes back to the map only while it still follows the walker (a fallen
        /// walker's hold runs on; a view the player left stays left).</summary>
        void End(string text)
        {
            report = text;
            var follow = pc != null ? pc.Follow : null;
            if (follow != null && follow.State == FollowCamera.Phase.Follow && ReferenceEquals(follow.Target, walker)) follow.End("cutscene");
            Finished = true;
            Destroy(gameObject, 0.1f);
        }
    }
}
