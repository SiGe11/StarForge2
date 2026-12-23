// FirstWalk.cs -- walk 1, "Since the Lift" (docs/campaign/campaign-scripts.md, section 3): one of eight replacements comes
// down, takes the iron and keeps his first vespers. Seven beats; every one ends by walking somewhere or by a touch.
// It is set in the tutorial's own yard (SinceTheLift's map), so what the camera lifts off is the field that is then played.
// Not shown, for want of models: the breastplates let down at the kneeling. The lines are the script's own.
using System.Collections;
using System.Collections.Generic;
using StarForge.Sim;
using StarForge.View;
using StarForge.World;
using UnityEngine;

namespace StarForge.Campaign
{
    public sealed class FirstWalk : IWalkScene
    {
        // Resources/ShirtRig, _B, _C: a soldier out of the iron (Tools/blender/build_shirt_rig.py), on the celebrants' clips.
        const string Shirt = "ShirtRig", Iron = "SoldierRig_T0", Nun = "SisterRig";
        static readonly Vector2 LiftAt = new Vector2(88f, 55f), Ramp = new Vector2(80.5f, 63f), Hull = new Vector2(67f, 57.5f), Awning = new Vector2(80f, 76f),
                                Racks = new Vector2(79f, 72.4f), Bell = new Vector2(73.6f, 77.4f), Place = new Vector2(59.2f, 79.4f);
        const float North = 0f, West = 270f;

        readonly MissionRun m;
        readonly List<Renderer> hidden = new List<Renderer>();
        readonly List<WalkFigure> company = new List<WalkFigure>();
        WalkFigure rack;
        WallLamps lamps;

        public FirstWalk(MissionRun run) { m = run; }

        public (Vector2 at, float yaw) Start(GameWorld world) => (Ramp, West);

        static string Shirts(int i) => new[] { Shirt, Shirt + "_B", Shirt + "_C" }[i % 3];

        static GameObject Model(UnitType t) => Defs.Get(t).prefabs[0];

        public IEnumerator Play(PuppetWalk w)
        {
            Hide(w.World);
            w.Wear(Shirt);
            w.Walker.feet = 1.42f;
            w.pace = 2f;
            // ---- the lift
            w.Prop(Model(UnitType.Kestrel), LiftAt, West);
            var others = new List<WalkFigure>();
            // A ragged row either side of him; three of them by turns.
            for (int i = 0; i < 7; i++)
            {
                float side = i < 3 ? 1.5f + i * 1.45f : -1.5f - (i - 3) * 1.4f;
                others.Add(w.Figure(Shirts(i + 1), Ramp + new Vector2(-0.5f - (i * 5 % 3) * 0.45f, side), West + (i * 37 % 26) - 13f));
            }
            var maud = w.Figure(Iron, Ramp + new Vector2(-4.6f, 0.4f), 90f);
            Stand(w);
            w.free = false;
            yield return w.For(1.2f);
            m.Say("maud", "maud.eight");
            yield return w.For(2.6f);
            m.Say("maud", "maud.lark");
            w.free = true;
            for (int i = 0; i < others.Count; i++) others[i].WalkTo(Ramp + new Vector2(-8f - (i % 4) * 1.5f, -8f - (i / 4) * 1.6f), 1.42f, 250f);
            maud.WalkTo(Place + new Vector2(1.7f, 0f), 2.2f, North);

            // ---- the yard, the awning
            w.Offer(Hull, 4.6f, m.CommonText("ui.walk.touch"), m.Text("touch.hull"));
            w.Offer(Racks + new Vector2(2.6f, 0f), 1.7f, m.CommonText("ui.walk.touch"), m.Text("touch.shoulder"));
            w.Offer(Racks + new Vector2(4.6f, 0.4f), 1.4f, m.CommonText("ui.walk.touch"), m.Text("touch.nails"));
            var mender = w.Figure(Shirts(1), Racks + new Vector2(-1.9f, -0.6f), 90f);
            foreach (var bone in mender.go.GetComponentsInChildren<Transform>()) if (bone.name == "Lamp") bone.localScale = Vector3.one * 0.001f;   // his kitbag
            yield return w.Reach(Racks, 5.5f, m.Text("walk.awning"));
            mender.Face(w.Walker.pos);
            w.Hush();
            m.Say("mender", "mender.backwards");
            yield return w.Touch(Racks, 1.9f, m.CommonText("ui.walk.touch"), null, m.Text("walk.iron"));

            // ---- taking the iron: he turns his back to it and steps in, heels first; it shuts, and the slit opens.
            w.free = false;
            w.Walker.WalkTo(Racks + new Vector2(0f, -0.5f), 1.1f, 180f);
            yield return w.Look(8f, 4f, 1.6f);
            yield return w.For(0.6f);
            yield return Slit(w, 0f, 2f, 0.7f);
            w.Gone(rack);
            w.Wear(Iron);
            w.Walker.WalkTo(Racks + new Vector2(0f, -1.6f), 9f, 180f);
            w.Turn(180f, 6f);
            w.Hush();
            m.Say("mender", "mender.breathe");
            yield return w.For(1.8f);
            w.Hud.WalkGoal(m.Text("walk.names"));
            yield return Slit(w, 2f, 1f, 1.2f);
            w.Hush();
            w.Read(Names(w), 9f, true);
            yield return w.For(2.4f);
            m.Say("mender", "mender.room");
            yield return w.Said(7f);
            w.Hud.WalkGoal(m.Text("walk.scratch"));
            yield return w.For(2.6f);
            w.Hud.WalkGoal("");
            w.Hud.WalkTouch(null);
            yield return Slit(w, 1f, 0.5f, 0.8f);
            w.pace = 1.55f;
            w.free = true;

            // ---- through the camp, up to the wall
            mender.WalkTo(Racks + new Vector2(-3.6f, 1.6f), 1.2f, 120f);
            w.Offer(Bell + new Vector2(-1.4f, -0.8f), 1.8f, m.CommonText("ui.walk.touch"), m.Text("touch.lamp"));
            m.Say("maud", "maud.wall");
            yield return w.Reach(Place + new Vector2(0f, -6f), 4f, m.Text("walk.wall"));
            var averil = w.Figure(Nun, new Vector2(50f, 85.4f), 90f);
            averil.feet = 1.42f;
            averil.WalkTo(new Vector2(70f, 85.4f), 1.1f, 180f);
            yield return w.Reach(Place, 1.1f, m.Text("walk.place"));
            w.NoThings();

            // ---- the first star
            w.free = false;
            w.Walker.WalkTo(Place, 1.2f, North);
            yield return Slit(w, 0.5f, 0.3f, 0.3f);
            yield return w.Look(14f, 3f, 1.4f);
            m.World.Raise(new GameEvent { kind = GameEventKind.Quenching, index = 0, team = GameWorld.Neutral, pos = w.World.Map.Ground(Bell) });
            yield return w.For(2.2f);
            yield return Slit(w, 0.3f, 0f, 1.2f);
            foreach (var c in company) c.Play("CrouchIdle", 0.7f);
            maud.Play("CrouchIdle", 0.7f);
            w.Walker.Play("CrouchIdle", 0.8f);
            // Over their heads, back a little: the lamps along the wall.
            yield return w.Draw(6.4f, 14f, 17f, 2.6f);
            while (lamps.Lit < lamps.Count) { lamps.Next(); yield return w.For(0.7f); }
            w.Hush();
            m.Say("maud", "maud.once");
            yield return w.Said(4f);
            m.Say("cade", "cade.name", false, ("house", StarForge.AI.AIMemory.HousesOf(m.Data.playerWing)[1]));
            yield return w.Said(5f);
            m.Say("maud", "maud.hart");
            yield return w.Said(4f);
            m.Say("cerdic", "cerdic.numbers");
        }

        static IEnumerator Slit(PuppetWalk w, float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) { w.slit = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)); yield return null; }
            w.slit = to;
        }

        // The company at the wall by squads, a lamp for each on the coping, and Gisa by the bell.
        void Stand(PuppetWalk w)
        {
            var by = new List<Vector2>();
            for (int s = 0; s < 3; s++)
            {
                float x = Place.x + (s - 1) * 9.5f;
                for (int i = 0; i < 5; i++)
                {
                    var at = new Vector2(x + (i - 2) * 1.7f, Place.y - (i % 2) * 1.6f);
                    // Cade's place is his, and Maud's the one right of it.
                    if (s == 1 && (at - Place).magnitude < 2.4f) continue;
                    company.Add(w.Figure(Iron, at, North + (i * 53 % 14) - 7f));
                }
                by.Add(new Vector2(x + 0.85f, SinceTheLift.CampWall.y));
            }
            lamps = WallLamps.Make(w.World, MissionRun.Us, by, w.transform);
            w.Figure(Iron, Bell, North);
            w.Prop(Model(UnitType.Mauler), Hull + new Vector2(-3.2f, 0f), 200f);
            w.Prop(Model(UnitType.FieldHospital), Awning + new Vector2(0f, 3.5f), 180f);
            // Empty iron on its racks, in a row under the awning's edge.
            for (int i = 0; i < 4; i++) w.Figure(Iron, Racks + new Vector2(2.1f + i * 1.6f, 1.1f), 180f);
            rack = w.Figure(Iron, Racks + new Vector2(0f, 1.1f), 180f);
        }

        // Who wore this iron before: the ledger's names for the soldier this one becomes.
        string Names(PuppetWalk w)
        {
            var cade = m.Role("cade");
            if (cade == null) return "";
            var all = w.Hud.Iron.Names(cade, w.World, out _);
            return m.Text("touch.names", ("names", string.Join("\n", all, 0, Mathf.Max(0, all.Length - 1))));
        }

        // The field's own soldiers wait out of sight: the figures stand for them.
        void Hide(GameWorld world)
        {
            foreach (var u in world.units)
                if (u != null && u.team == MissionRun.Us && u.def.IsArmy && u.view != null && !u.view.Equals(null))
                    foreach (var r in u.view.GetComponentsInChildren<Renderer>(true)) if (!r.forceRenderingOff) { r.forceRenderingOff = true; hidden.Add(r); }
        }

        public void End(PuppetWalk w)
        {
            foreach (var r in hidden) if (r != null) r.forceRenderingOff = false;
            hidden.Clear();
        }
    }
}
