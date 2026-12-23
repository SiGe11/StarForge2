// FXDirector.Celebrants.cs -- draws the field celebrants (World/GameWorld.Celebrants) and the vigil-sisters
// of the kept twin house. Presentation only: it reads each Celebrant and writes nothing back.
// The rigged figures (Resources/CelebrantRig, CelebrantRig_B..D, SisterRig; Editor/CelebrantRigBuilder from
// Tools/blender/build_celebrant_rig.py) walk, kneel and comfort, drag, flinch and fall. Faces and builds vary
// by figure, and each stands 0.94-1.05 of the model's height (the user's note, 2026-11-25: "multiple faces and
// statures"), picked from her id. Without the rigs the still night figure (Resources/Celebrant) stands in.
// Shown only where the player's side sees the ground. Her hand-lamp's flame is a bone (LampLight) scaled to
// nothing when she falls or the camp's lamps go out at the Quenching; at night the lamp's glow goes into the
// night's lamp particles (FXDirector.Night.Lamps reads celebrantLamps).
// The Night of the Quenching (lore section 4: "black for the Night of the Quenching"): the celebrants wear a
// black stole for the whole match (the FBX's QuenchStole mesh; lauds takes it off no one: lore section 5, the
// Kindling on Vesper), and those at the camp keep vigil on their knees from the darkening until lauds. Their
// hand-lamps go out 50 s into the darkening and are not lit again.
// The kept twin house (World/Sanctuary): three vigil-sisters (the house's choir, dressed as cantors: veil to the
// shoulder, red-brown cord) keep the hours in the sisters' half of the grounds: they walk its courtyard, stand
// with their lamps up from vespers, and kneel in vigil through a Quenching. No sim state: nothing reaches them.
using System.Collections.Generic;
using UnityEngine;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.View
{
    [NoAutoStaticsCleanup]
    public sealed partial class FXDirector
    {
        sealed class CelebrantView
        {
            public int id;
            public GameObject go;
            public Animator anim;
            public Transform lampLight;
            public Renderer stole;
            public int state;
            public float busyUntil, fellShown = -1f, hitShown = -99f;
            public bool kneeling, stoleOn;
            public bool hasVigil;
            // A sister's own walk in the grounds (view time).
            public Vector2 pos, goal;
            public float yaw, restUntil;
            public int legs;
        }

        static readonly int CIdle = Animator.StringToHash("Idle"), CIdleLampUp = Animator.StringToHash("IdleLampUp"),
            CWalk = Animator.StringToHash("Walk"), CKneel = Animator.StringToHash("Kneel"), CComfort = Animator.StringToHash("Comfort"),
            CRise = Animator.StringToHash("Rise"), CDrag = Animator.StringToHash("Drag"), CHit = Animator.StringToHash("Hit"),
            CFall = Animator.StringToHash("Fall"), CVigil = Animator.StringToHash("Vigil");
        // Metres a second her clips' feet move at speed 1 (build_celebrant_rig.py check): the Animator follows the ground.
        const float CelebrantWalkFeet = 1.42f, CelebrantDragFeet = 0.84f, KneelLasts = 1.21f, RiseLasts = 1.21f, HitLasts = 0.67f;
        const float SisterWalk = 0.9f;
        static readonly string[] CelebrantRigNames = { "CelebrantRig", "CelebrantRig_B", "CelebrantRig_C", "CelebrantRig_D" };

        readonly List<CelebrantView> celebrantViews = new List<CelebrantView>(8);
        readonly List<CelebrantView> sisterViews = new List<CelebrantView>(3);
        GameObject[] celebrantRigs;
        GameObject sisterRig, celebrantViewHold;
        Sanctuary sistersOf;
        bool celebrantRigLooked;
        /// <summary>Where the standing, seen celebrants' and sisters' lamps are this frame (the night's lamp particles read it).</summary>
        readonly List<Vector3> celebrantLamps = new List<Vector3>(12);
        /// <summary>For checks: celebrants and sisters drawn this frame.</summary>
        public int CelebrantsDrawn { get; private set; }
        public int SistersDrawn { get; private set; }
        int CelebrantsShownNow;

        void LoadCelebrantRigs()
        {
            celebrantRigLooked = true;
            var found = new List<GameObject>(4);
            foreach (var n in CelebrantRigNames) { var g = Resources.Load<GameObject>(n); if (g != null) found.Add(g); }
            if (found.Count == 0) { var still = Resources.Load<GameObject>("Celebrant"); if (still != null) found.Add(still); }
            celebrantRigs = found.ToArray();
            sisterRig = Resources.Load<GameObject>("SisterRig");
        }

        static uint FigureHash(int id, uint salt)
        {
            uint h = unchecked((uint)id * 2654435761u ^ salt);
            h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12;
            return h;
        }

        /// <summary>Set by a walk on foot (PuppetWalk) while it runs: the field's own celebrants are not drawn.</summary>
        [System.NonSerialized] public bool celebrantsAway;

        void CelebrantViews(float dt)
        {
            celebrantLamps.Clear();
            CelebrantsDrawn = SistersDrawn = CelebrantsShownNow = 0;
            var list = world.celebrants;
            if (!celebrantRigLooked) LoadCelebrantRigs();
            var plan = world.Night;
            float t = world.time, now = Time.time;
            // The hand-lamps go out before the Foundries' (52-59 s into the darkening: the camp's lamp is put out
            // last). Lauds lights nothing again and takes off no black: a camp has no flame until the Kindling's
            // is carried back from the house in the hills (lore sections 5 and 9).
            bool lampsOut = plan.night && plan.quenching && t >= plan.darkeningAt + 50f;
            bool vigilNow = plan.night && plan.quenching && t >= plan.darkeningAt && t < plan.LaudsAt;
            bool black = plan.night && plan.quenching;
            bool vespers = plan.night && t >= plan.FirstStar - 2f;
            if (celebrantsAway)   // a walk on foot has figures of its own
            {
                foreach (var v in celebrantViews) if (v.go != null && v.go.activeSelf) v.go.SetActive(false);
                foreach (var v in sisterViews) if (v.go != null && v.go.activeSelf) v.go.SetActive(false);
                return;
            }
            SisterViews(dt, plan, now, vespers, vigilNow, lampsOut);
            if (list.Count == 0 && celebrantViews.Count == 0) return;
            if (celebrantRigs.Length == 0) return;
            // Views whose celebrant is gone (lain her time and been taken away, or a new match).
            for (int i = celebrantViews.Count - 1; i >= 0; i--)
            {
                bool there = false;
                foreach (var c in list) if (c.id == celebrantViews[i].id) { there = true; break; }
                if (there) continue;
                if (celebrantViews[i].go != null) Destroy(celebrantViews[i].go);
                celebrantViews.RemoveAt(i);
            }
            var shape = world.GroundShape;
            foreach (var c in list)
            {
                var v = ViewOf(c);
                if (v == null) continue;
                Vector3 p = world.Map.Ground(c.pos);
                if (shape != null) p.y -= shape.Drop(c.pos);
                bool seen = Seen(p);
                if (v.go.activeSelf != seen) v.go.SetActive(seen);
                if (!seen) continue;
                CelebrantsDrawn++;
                if (c.doing == CelebrantDoing.Home) CelebrantsShownNow++;
                v.go.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, c.yaw * Mathf.Rad2Deg, 0f));
                if (v.stole != null && v.stoleOn != black) { v.stoleOn = black; v.stole.enabled = black; }
                bool vigil = vigilNow && c.doing == CelebrantDoing.Home && !c.atCamp && c.speed < 0.2f;
                if (v.anim != null) Animate(v, c, now, vespers, vigil);
                LampOf(v, p, c.Down || lampsOut, plan.night);
            }
        }

        void LampOf(CelebrantView v, Vector3 p, bool dark, bool night)
        {
            if (v.lampLight != null)
            {
                var s = dark ? Vector3.zero : Vector3.one;
                if (v.lampLight.localScale != s) v.lampLight.localScale = s;
            }
            if (night && !dark)
                celebrantLamps.Add(v.lampLight != null ? v.lampLight.position : p + v.go.transform.forward * 0.31f + Vector3.up * 1.39f);
        }

        CelebrantView NewFigure(GameObject prefab, Vector3 at, float yaw, string name, uint hash)
        {
            // Made under an inactive holder, so nothing on her wakes before it is stripped: she is no unit,
            // nothing of the sim's (no collider, obstacle or agent).
            if (celebrantViewHold == null)
            {
                celebrantViewHold = new GameObject("CelebrantViewHold");
                celebrantViewHold.transform.SetParent(transform, false);
                celebrantViewHold.SetActive(false);
            }
            var go = Instantiate(prefab, at, Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f), celebrantViewHold.transform);
            go.name = name;
            foreach (var k in go.GetComponentsInChildren<Collider>(true)) DestroyImmediate(k);
            foreach (var k in go.GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>(true)) DestroyImmediate(k);
            foreach (var k in go.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true)) DestroyImmediate(k);
            go.transform.SetParent(transform, true);
            go.transform.localScale = Vector3.one * (0.94f + 0.11f * ((hash >> 8) & 0xFFFF) / 65535f);
            var view = new CelebrantView { go = go, anim = go.GetComponentInChildren<Animator>(), state = CIdle, yaw = yaw };
            foreach (var tr in go.GetComponentsInChildren<Transform>(true))
                if (tr.name == "LampLight") view.lampLight = tr;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                if (r.name.Contains("QuenchStole")) { view.stole = r; r.enabled = false; }
            view.hasVigil = view.anim != null && view.anim.runtimeAnimatorController != null && view.anim.HasState(0, CVigil);
            return view;
        }

        CelebrantView ViewOf(Celebrant c)
        {
            foreach (var v in celebrantViews) if (v.id == c.id) return v;
            uint h = FigureHash(c.id, 0xCE1Eu);
            var view = NewFigure(celebrantRigs[h % (uint)celebrantRigs.Length], world.Map.Ground(c.pos), c.yaw, "FieldCelebrant" + c.id, h);
            view.id = c.id;
            celebrantViews.Add(view);
            return view;
        }

        void Animate(CelebrantView v, Celebrant c, float now, bool vespers, bool vigil)
        {
            var a = v.anim;
            if (a.runtimeAnimatorController == null) return;
            bool kneel = c.doing == CelebrantDoing.Kneeling || (c.doing == CelebrantDoing.Home && c.atCamp) || vigil;
            // A fall is played once and held (the clip does not loop).
            if (c.Down)
            {
                if (v.fellShown != c.fellAt) { v.fellShown = c.fellAt; a.speed = 1f; a.CrossFadeInFixedTime(CFall, 0.08f, 0); v.state = CFall; }
                return;
            }
            if (Kneels(v, kneel, now)) return;
            if (c.hitAt != v.hitShown)
            {
                v.hitShown = c.hitAt;
                if (!kneel && c.doing != CelebrantDoing.Dragging)
                {
                    a.speed = 1f;
                    a.Play(CHit, 0, 0f);
                    v.state = CHit;
                    v.busyUntil = now + HitLasts;
                }
            }
            if (now < v.busyUntil) return;
            int want;
            float feet = 0f;
            if (kneel) want = vigil && c.patient == null && v.hasVigil ? CVigil : CComfort;
            else if (c.doing == CelebrantDoing.Dragging && c.holding) { want = CDrag; feet = CelebrantDragFeet; }
            else if (c.speed > 0.2f) { want = CWalk; feet = CelebrantWalkFeet; }
            else want = vespers ? CIdleLampUp : CIdle;
            Play(v, want, feet > 0f ? Mathf.Clamp(c.speed / feet, 0.4f, 1.8f) : 1f);
        }

        /// <summary>Down onto her knees or up from them, played through before anything else (true while it plays).</summary>
        static bool Kneels(CelebrantView v, bool kneel, float now)
        {
            if (kneel == v.kneeling) return now < v.busyUntil && (v.state == CKneel || v.state == CRise);
            v.kneeling = kneel;
            v.anim.speed = 1f;
            v.anim.CrossFadeInFixedTime(kneel ? CKneel : CRise, 0.15f, 0);
            v.state = kneel ? CKneel : CRise;
            v.busyUntil = now + (kneel ? KneelLasts : RiseLasts);
            return true;
        }

        static void Play(CelebrantView v, int want, float speed)
        {
            v.anim.speed = speed;
            if (want == v.state) return;
            v.anim.CrossFadeInFixedTime(want, 0.2f, 0);
            v.state = want;
        }

        // ------------------------------------------------------------ the vigil-sisters of the kept twin house
        // The sisters' half of the grounds, in the house's own frame (Sanctuary.ToWorld: x across, z from the gates
        // (-) to the hall (+)): the courtyard before the hall, kept off the walls and the house.
        const float SisterX0 = -10f, SisterX1 = -2f, SisterZ0 = -6.5f, SisterZ1 = -1.5f, SisterHallRow = -1.2f;

        void SisterViews(float dt, NightPlan plan, float now, bool vespers, bool vigilNow, bool lampsOut)
        {
            var s = world.Sanct;
            if (s != sistersOf)
            {
                foreach (var v in sisterViews) if (v.go != null) Destroy(v.go);
                sisterViews.Clear();
                sistersOf = s;
                if (s != null && sisterRig != null)
                    for (int i = 0; i < 3; i++)
                    {
                        uint h = FigureHash(1000 + i, (uint)(s.centre.x * 31f + s.centre.y * 17f));
                        var p = SisterSpot(s, h, i);
                        var v = NewFigure(sisterRig, world.Map.Ground(p), 0f, "VigilSister" + i, h);
                        v.id = i;
                        v.pos = v.goal = p;
                        v.restUntil = now + 2f + i * 3f;
                        sisterViews.Add(v);
                    }
            }
            if (s == null || sisterViews.Count == 0) return;
            // Facing out of the hall, toward the gates.
            float outYaw = Mathf.Atan2(-s.az.x, -s.az.y);
            for (int i = 0; i < sisterViews.Count; i++)
            {
                var v = sisterViews[i];
                // From vespers they stand in a row before the hall with their lamps up; through a Quenching they kneel.
                bool atHours = vespers;
                Vector2 hall = s.ToWorld(-7f + i * 2.2f, SisterHallRow);
                float speed = 0f;
                if (atHours) speed = StepSister(v, hall, dt, outYaw);
                else
                {
                    if (now >= v.restUntil && (v.pos - v.goal).sqrMagnitude < 0.04f)
                    {
                        v.legs++;
                        uint h = FigureHash(v.id * 97 + v.legs, 0x515Eu);
                        v.goal = SisterSpot(s, h, i);
                        v.restUntil = now + 4f + 8f * ((h >> 4) & 0xFF) / 255f;
                    }
                    speed = StepSister(v, v.goal, dt, float.NaN);
                }
                Vector3 p = world.Map.Ground(v.pos);
                bool seen = Seen(p);
                if (v.go.activeSelf != seen) v.go.SetActive(seen);
                if (!seen) continue;
                SistersDrawn++;
                v.go.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, v.yaw * Mathf.Rad2Deg, 0f));
                if (v.anim != null && v.anim.runtimeAnimatorController != null)
                {
                    bool kneel = vigilNow && speed < 0.05f;
                    if (!Kneels(v, kneel, now))
                    {
                        if (kneel) Play(v, v.hasVigil ? CVigil : CComfort, 1f);
                        else if (speed > 0.05f) Play(v, CWalk, Mathf.Clamp(speed / CelebrantWalkFeet, 0.4f, 1.8f));
                        else Play(v, atHours ? CIdleLampUp : CIdle, 1f);
                    }
                }
                LampOf(v, p, lampsOut, plan.night);
            }
        }

        static Vector2 SisterSpot(Sanctuary s, uint h, int i) =>
            s.ToWorld(Mathf.Lerp(SisterX0, SisterX1, (h & 0xFF) / 255f), Mathf.Lerp(SisterZ0, SisterZ1, ((h >> 8) & 0xFF) / 255f));

        /// <summary>A sister's walk toward a point at a calm pace; standing, she turns to <paramref name="face"/> if given.</summary>
        static float StepSister(CelebrantView v, Vector2 goal, float dt, float face)
        {
            Vector2 to = goal - v.pos;
            float len = to.magnitude;
            if (len > 0.05f)
            {
                float step = Mathf.Min(len, SisterWalk * dt);
                v.pos += to / len * step;
                v.yaw = Mathf.LerpAngle(v.yaw * Mathf.Rad2Deg, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg, Mathf.Min(1f, 5f * dt)) * Mathf.Deg2Rad;
                return dt > 0f ? step / dt : 0f;
            }
            if (!float.IsNaN(face)) v.yaw = Mathf.LerpAngle(v.yaw * Mathf.Rad2Deg, face * Mathf.Rad2Deg, Mathf.Min(1f, 3f * dt)) * Mathf.Deg2Rad;
            return 0f;
        }

        void ClearCelebrantViews()
        {
            foreach (var v in celebrantViews) if (v.go != null) Destroy(v.go);
            foreach (var v in sisterViews) if (v.go != null) Destroy(v.go);
            celebrantViews.Clear();
            sisterViews.Clear();
            sistersOf = null;
            celebrantLamps.Clear();
            CelebrantsDrawn = SistersDrawn = CelebrantsShownNow = 0;
        }
    }
}
