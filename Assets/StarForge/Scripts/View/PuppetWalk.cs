// PuppetWalk.cs -- a walk on foot, at a soldier's height (docs/campaign/campaign-design.md, section 8.7). The walker is a
// scene object, never a Unit: the rules know nothing of it, and the match stands (GameWorld.standing) while the wind, the
// flames and the figures go on. WASD walks, the mouse looks, E touches, Esc held skips and Esc tapped pauses.
// The ground is the match's own NavMesh. The camera takes the rig as FollowCamera does (external, scripted), keeps above
// the ground and gives it back by easing into the map's own view.
// What happens on a walk is a scene's to say (Campaign/Missions/FirstWalk): figures, things to touch, lines, waits.
using System;
using System.Collections;
using System.Collections.Generic;
using StarForge.Game;
using StarForge.UI;
using StarForge.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace StarForge.View
{
    /// <summary>What a walk consists of: laid out once, then played as a coroutine.</summary>
    public interface IWalkScene
    {
        /// <summary>Where the walker starts and which way (degrees, 0 north).</summary>
        (Vector2 at, float yaw) Start(GameWorld world);
        IEnumerator Play(PuppetWalk w);
        /// <summary>The walk is over, played or skipped: puts back what it changed in the match's own scene.</summary>
        void End(PuppetWalk w);
    }

    /// <summary>Somebody standing or walking in a scene.</summary>
    public sealed class WalkFigure
    {
        public GameObject go;
        public Animator anim;
        public Vector2 pos;
        public float yaw, speed, feet = 2.5f;
        internal Vector2? goal;
        internal float goalYaw;
        int state;
        public bool There => !goal.HasValue;

        public void Play(string name, float fade = 0.25f)
        {
            int h = Animator.StringToHash(name);
            if (anim == null || h == state || !anim.HasState(0, h)) return;
            state = h;
            anim.CrossFadeInFixedTime(h, fade, 0);
        }
        public void WalkTo(Vector2 p, float metresASecond, float thenYaw) { goal = p; speed = metresASecond; goalYaw = thenYaw; }
        public void Face(Vector2 p) { var d = p - pos; if (d.sqrMagnitude > 0.01f) yaw = goalYaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; }

        internal void Tick(MapInfo map, float dt, string idle)
        {
            if (goal.HasValue)
            {
                var d = goal.Value - pos;
                float step = speed * dt;
                if (d.magnitude <= step) { pos = goal.Value; goal = null; Play(idle); }
                else
                {
                    pos += d.normalized * step;
                    yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, dt * 240f);
                    Play("Walk");
                    if (anim != null) anim.speed = speed / feet;
                }
            }
            else
            {
                yaw = Mathf.MoveTowardsAngle(yaw, goalYaw, dt * 200f);
                if (anim != null) anim.speed = 1f;
            }
            go.transform.SetPositionAndRotation(map.Ground(pos), Quaternion.Euler(0f, yaw, 0f));
        }
    }

    [DefaultExecutionOrder(-100)]   // after RTSCamera's pose is asked for, as FollowCamera
    public sealed class PuppetWalk : MonoBehaviour
    {
        const float Side = 0.62f, Pivot = 1.55f, Clear = 0.4f, HoldToSkip = 1.1f, TapUnder = 0.3f, Lift = 5f, TouchFor = 4.5f;

        public GameWorld World { get; private set; }
        public HUDController Hud { get; private set; }
        public WalkFigure Walker { get; private set; }
        public bool Finished { get; private set; }
        public bool Skipped { get; private set; }
        /// <summary>Metres a second at a walk; the scene slows it (new iron).</summary>
        public float pace = 2.5f;
        /// <summary>How far the camera stands behind him.</summary>
        public float back = 3.7f;
        /// <summary>False: the scene moves the walker, keys do not.</summary>
        public bool free = true;
        /// <summary>0..1: the view drawn in to a breastplate's slit.</summary>
        public float slit;
        /// <summary>A trial's hand: the walker goes there by himself and touches what is asked for.</summary>
        [NonSerialized] public bool selfDriven;
        /// <summary>Metres walked, things touched (trials).</summary>
        public float Walked { get; private set; }
        public int Touched { get; private set; }

        sealed class Thing { public Vector2 at; public float reach; public string prompt, read; public Action done; public bool must; }

        readonly List<WalkFigure> figures = new List<WalkFigure>();
        readonly List<GameObject> props = new List<GameObject>();
        readonly List<Thing> things = new List<Thing>();
        GameObject holder;
        PlayerController pc;
        RTSCamera rig;
        IWalkScene scene;
        Action over;
        Action<string> fault;
        float savedSpeed = 1f;
        bool escSpent;
        Vector2? goal;
        float goalReach, yaw, pitch = 6f, escHeld, readUntil;
        bool savedScripted, savedPc, ended, leaving;
        string prompt;
        Vector3 camPos;
        Quaternion camRot;
        NavMeshPath path;
        TerrainCollider ground;
        FogOfWarRenderer fog;
        FXDirector fx;
        Material skyWas, skyDusk;
        CursorLockMode savedLock;
        bool savedVisible, tookCursor;

        public static PuppetWalk Begin(IWalkScene scene, PlayerController pc, HUDController hud, string keys, Action over, Action<string> fault = null)
        {
            if (pc == null || pc.rig == null || pc.world == null || hud == null) return null;
            var w = new GameObject("PuppetWalk").AddComponent<PuppetWalk>();
            w.scene = scene; w.pc = pc; w.rig = pc.rig; w.World = pc.world; w.Hud = hud; w.over = over; w.fault = fault;
            try { w.Take(keys); return w; }
            catch (Exception e)
            {
                fault?.Invoke("the walk did not begin: " + e);
                w.Abandon();
                return null;
            }
        }

        void Take(string keys)
        {
            path = new NavMeshPath();
            holder = new GameObject("WalkHolder");
            holder.transform.SetParent(transform, false);
            holder.SetActive(false);
            ground = FindAnyObjectByType<TerrainCollider>();
            savedScripted = rig.scripted;
            savedPc = pc.enabled;
            rig.scripted = true;
            rig.external = true;
            pc.enabled = false;   // his keys and clicks are the walker's now
            if (!NightRules.AgentPlay())
            {
                savedLock = Cursor.lockState; savedVisible = Cursor.visible;
                tookCursor = true;
            }
            Hud.BeginWalk(keys);
            fog = FindAnyObjectByType<FogOfWarRenderer>();
            if (fog != null) fog.strength = 0f;
            fx = FindAnyObjectByType<FXDirector>();
            if (fx != null) fx.celebrantsAway = true;
            slit = 2f;   // shut until the match has stood and the sky is ours
            var (at, face) = scene.Start(World);
            yaw = face;
            Walker = Figure("SoldierRig_T0", at, face);
            camRot = Quaternion.Euler(pitch, yaw, 0f);
            camPos = Want();
            StartCoroutine(Run());
        }

        // At a soldier's height the horizon is in the picture: the sky is dusk's (the map's own only dims, for a view that
        // never sees it), and nothing of the ground lies under the map's fog.
        void Dusk()
        {
            skyWas = RenderSettings.skybox;
            if (skyWas == null || !skyWas.HasProperty("_Tint") || !World.Night.night) return;
            skyDusk = new Material(skyWas) { name = "SF_Sky (dusk)" };
            skyDusk.SetColor("_Tint", new Color(0.52f, 0.36f, 0.40f, 0.5f));
            skyDusk.SetFloat("_Exposure", 0.42f);
            RenderSettings.skybox = skyDusk;
        }

        IEnumerator Run()
        {
            // The match's first moments run, so there is sight on the ground; then it stands.
            float from = World.time;
            while (World.time < from + 0.5f && World.running) yield return null;
            World.standing = true;
            Dusk();   // after the night has taken the map's own sky for what it dims and gives back
            // A scene waits on null, on a time or on another coroutine of its own; a skip ends any of them, and one that
            // throws ends the walk and not the match.
            var steps = new Stack<IEnumerator>();
            steps.Push(scene.Play(this));
            float open = 0f;   // the picture opens on the scene's own first moment, whatever it has put on the walker
            while (!Skipped && steps.Count > 0)
            {
                bool more;
                try { more = steps.Peek().MoveNext(); }
                catch (Exception e) { fault?.Invoke("a step of the walk threw: " + e); break; }
                if (!more) { steps.Pop(); continue; }
                if (steps.Peek().Current is IEnumerator inner) { steps.Push(inner); continue; }
                yield return null;
                if (open < 0.5f) { open += Time.deltaTime; slit = Mathf.Max(0f, 2f * (1f - open / 0.5f)); }
            }
            if (!ended) yield return Leave();
        }

        // ---------------------------------------------------------------- what a scene is written with
        /// <summary>A figure from Resources (a soldier's or a celebrant's rig), nothing of the match's about it.</summary>
        public WalkFigure Figure(string rigName, Vector2 at, float faceYaw)
        {
            var go = Spawn(Resources.Load<GameObject>(rigName), at, faceYaw);
            var f = new WalkFigure { go = go, anim = go.GetComponentInChildren<Animator>(), pos = at, yaw = faceYaw, goalYaw = faceYaw };
            if (f.anim != null) f.anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            f.Play("Idle", 0f);
            figures.Add(f);
            return f;
        }

        /// <summary>A thing standing there: a prefab stripped of all the match would act on.</summary>
        public GameObject Prop(GameObject prefab, Vector2 at, float faceYaw, float sink = 0f)
        {
            var go = Spawn(prefab, at, faceYaw);
            go.transform.position += Vector3.down * sink;
            props.Add(go);
            return go;
        }

        GameObject Spawn(GameObject prefab, Vector2 at, float faceYaw)
        {
            var go = Instantiate(prefab, World.Map.Ground(at), Quaternion.Euler(0f, faceYaw, 0f), holder.transform);
            foreach (var k in go.GetComponentsInChildren<MonoBehaviour>(true)) if (k is Unit || k is UnitView || k is SoldierRigView) DestroyImmediate(k);
            foreach (var k in go.GetComponentsInChildren<Collider>(true)) DestroyImmediate(k);
            foreach (var k in go.GetComponentsInChildren<NavMeshObstacle>(true)) DestroyImmediate(k);
            foreach (var k in go.GetComponentsInChildren<NavMeshAgent>(true)) DestroyImmediate(k);
            WingPaint.Apply(go, 0);
            go.transform.SetParent(transform, true);
            return go;
        }

        /// <summary>The walker in another body, where he stands.</summary>
        public void Wear(string rigName)
        {
            var was = Walker;
            Walker = Figure(rigName, was.pos, was.yaw);
            Gone(was);
        }

        public void Gone(WalkFigure f) { figures.Remove(f); if (f.go != null) Destroy(f.go); }

        /// <summary>Something that can be touched: E within reach. <paramref name="read"/> is shown a while.</summary>
        public void Offer(Vector2 at, float reach, string ask, string read, Action done = null, bool must = false) =>
            things.Add(new Thing { at = at, reach = reach, prompt = ask, read = read, done = done, must = must });
        /// <summary>Words to read for a while.</summary>
        public void Read(string text, float seconds, bool large = false) { prompt = text; readUntil = Time.time + seconds; Hud.WalkLarge(large); }
        public void NoThings() => things.Clear();

        /// <summary>Waits until the walker is within reach of a place; the goal's words stand meanwhile.</summary>
        public IEnumerator Reach(Vector2 at, float reach, string words)
        {
            Hud.WalkGoal(words);
            goal = at; goalReach = reach;
            while ((Walker.pos - at).magnitude > reach) yield return null;
            goal = null;
            Hud.WalkGoal("");
        }

        /// <summary>Waits until this is touched.</summary>
        public IEnumerator Touch(Vector2 at, float reach, string ask, string read, string words)
        {
            bool done = false;
            Hud.WalkGoal(words);
            goal = at; goalReach = reach * 0.8f;
            Offer(at, reach, ask, read, () => done = true, true);
            while (!done) yield return null;
            goal = null;
            Hud.WalkGoal("");
        }

        /// <summary>What was said is read, or this long has gone.</summary>
        public IEnumerator Said(float atMost)
        {
            for (float t = 0f; t < atMost && Hud.Speaking; t += Time.deltaTime) yield return null;
        }
        /// <summary>He has walked on: what was still being said is over.</summary>
        public void Hush() => Hud.ClearSpeech();

        public IEnumerator For(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        /// <summary>The scene turns the walker's own head: the view eases that way.</summary>
        public IEnumerator Look(float toYaw, float toPitch, float seconds)
        {
            float a = yaw, b = pitch;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                yaw = Mathf.LerpAngle(a, toYaw, k); pitch = Mathf.Lerp(b, toPitch, k);
                yield return null;
            }
        }

        /// <summary>The view is there at once (behind a shut slit).</summary>
        public void Turn(float toYaw, float toPitch) { yaw = toYaw; pitch = toPitch; camPos = Want(); camRot = Quaternion.Euler(pitch, yaw, 0f); }

        /// <summary>The view draws back and up over a while.</summary>
        public IEnumerator Draw(float toBack, float toYaw, float toPitch, float seconds)
        {
            float a = yaw, b = pitch, c = back;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                yaw = Mathf.LerpAngle(a, toYaw, k); pitch = Mathf.Lerp(b, toPitch, k); back = Mathf.Lerp(c, toBack, k);
                yield return null;
            }
        }

        // ---------------------------------------------------------------- each frame
        void Update()
        {
            if (ended) return;
            var boot = GameBootstrap.Instance;
            if (boot == null || World == null || boot.State == MatchState.Menu || boot.State == MatchState.Ended) { Finish(); return; }
            bool paused = boot.State == MatchState.Paused;
            if (tookCursor)
            {
                bool hold = !paused && Application.isFocused && !leaving;
                Cursor.lockState = hold ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !hold;
            }
            // A scene is timed for one speed, whatever the player's own is.
            if (!leaving && boot.Speed != 1f) { savedSpeed = boot.Speed; boot.SetSpeed(1f); }
            var kb = Keyboard.current;
            if (paused)
            {
                pc.enabled = true;   // the pause menu's Esc and P are his
                escHeld = 0f;
                escSpent = true;
                return;
            }
            pc.enabled = false;
            float dt = Time.deltaTime;
            if (!leaving)
            {
                if (kb != null) Esc(kb, boot);
                Head();
                Step(kb, dt);
                Hands(kb);
            }
            for (int i = 0; i < figures.Count; i++) if (figures[i] != Walker || !free) figures[i].Tick(World.Map, dt, "Idle");
        }

        void Esc(Keyboard kb, GameBootstrap boot)
        {
            if (escSpent) { escSpent = kb.escapeKey.isPressed; return; }   // the press that closed the pause page
            if (kb.escapeKey.isPressed)
            {
                escHeld += Time.unscaledDeltaTime;
                Hud.WalkSkip(escHeld / HoldToSkip);
                if (escHeld >= HoldToSkip) { Skip(); escHeld = 0f; }
            }
            else if (escHeld > 0f)
            {
                bool tap = escHeld < TapUnder;
                escHeld = 0f;
                Hud.WalkSkip(0f);
                if (tap) boot.TogglePause();
            }
        }

        public void Skip() { if (!leaving) Skipped = true; }

        void Head()
        {
            var mouse = Mouse.current;
            if (mouse == null || !free || !tookCursor || Cursor.lockState != CursorLockMode.Locked) return;
            var d = mouse.delta.ReadValue();
            yaw += d.x * 0.11f;
            pitch = Mathf.Clamp(pitch - d.y * 0.08f, -28f, 40f);
        }

        void Step(Keyboard kb, float dt)
        {
            if (!free) return;
            Vector2 want = Vector2.zero;
            if (selfDriven) want = OwnWay();
            else if (kb != null)
            {
                float x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f), z = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                float r = yaw * Mathf.Deg2Rad;
                want = new Vector2(Mathf.Sin(r), Mathf.Cos(r)) * z + new Vector2(Mathf.Cos(r), -Mathf.Sin(r)) * x;
                if (want.sqrMagnitude > 1f) want.Normalize();
            }
            var f = Walker;
            bool moved = false;
            if (want.sqrMagnitude > 0.01f)
            {
                Vector2 next = f.pos + want * (pace * dt);
                Vector3 a = World.Map.Ground(f.pos), b = World.Map.Ground(next);
                if (NavMesh.SamplePosition(a, out var here, 1.5f, NavMesh.AllAreas))
                {
                    // Along an edge, not into it.
                    if (NavMesh.Raycast(here.position, b, out var edge, NavMesh.AllAreas))
                    {
                        var n = new Vector2(edge.normal.x, edge.normal.z).normalized;
                        var along = want - n * Mathf.Min(0f, Vector2.Dot(want, n));
                        b = World.Map.Ground(f.pos + along * (pace * dt));
                        if (NavMesh.Raycast(here.position, b, out _, NavMesh.AllAreas)) b = here.position;
                    }
                    var to = new Vector2(b.x, b.z);
                    float gone = (to - f.pos).magnitude;
                    if (gone > 0.2f * pace * dt) { moved = true; Walked += gone; f.pos = to; }
                    f.yaw = Mathf.MoveTowardsAngle(f.yaw, Mathf.Atan2(want.x, want.y) * Mathf.Rad2Deg, dt * 420f);
                }
            }
            f.goalYaw = f.yaw;
            f.Play(moved ? "Walk" : "Idle", 0.18f);
            if (f.anim != null) f.anim.speed = moved ? pace / f.feet : 1f;
            f.go.transform.SetPositionAndRotation(World.Map.Ground(f.pos), Quaternion.Euler(0f, f.yaw, 0f));
        }

        Vector2 OwnWay()
        {
            if (!goal.HasValue) return Vector2.zero;
            var d = goal.Value - Walker.pos;
            if (d.magnitude <= goalReach * 0.9f) return Vector2.zero;
            var to = goal.Value;
            if (NavMesh.SamplePosition(World.Map.Ground(Walker.pos), out var a, 2f, NavMesh.AllAreas) && NavMesh.SamplePosition(World.Map.Ground(to), out var b, 4f, NavMesh.AllAreas)
                && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) && path.corners.Length > 1)
            {
                for (int i = 1; i < path.corners.Length; i++)
                {
                    var c = new Vector2(path.corners[i].x, path.corners[i].z);
                    if ((c - Walker.pos).sqrMagnitude > 0.09f) { d = c - Walker.pos; break; }
                }
            }
            yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, Time.deltaTime * 2f);
            return d.normalized;
        }

        void Hands(Keyboard kb)
        {
            Thing near = null;
            float best = 1e9f;
            if (free)
                for (int i = 0; i < things.Count; i++)
                {
                    float d = (things[i].at - Walker.pos).magnitude;
                    if (d <= things[i].reach && d < best) { best = d; near = things[i]; }
                }
            if (near != null && ((kb != null && kb.eKey.wasPressedThisFrame) || (selfDriven && near.must)))
            {
                Touched++;
                if (!string.IsNullOrEmpty(near.read)) { prompt = near.read; readUntil = Time.time + TouchFor; }
                if (near.must) things.Remove(near);
                near.done?.Invoke();
                return;
            }
            if (Time.time < readUntil) { Hud.WalkTouch(prompt); return; }
            Hud.WalkLarge(false);
            Hud.WalkTouch(near?.prompt);
        }

        // ---------------------------------------------------------------- the camera
        Vector3 Want()
        {
            var turn = Quaternion.Euler(pitch, yaw, 0f);
            var pivot = World.Map.Ground(Walker.pos) + Vector3.up * Pivot;
            var side = pivot + Quaternion.Euler(0f, yaw, 0f) * Vector3.right * Side;
            var want = side - turn * Vector3.forward * back;
            var dir = want - side;
            float len = dir.magnitude;
            if (ground != null && ground.Raycast(new Ray(side, dir / len), out var hit, len + Clear)) want = side + dir / len * Mathf.Max(0.8f, hit.distance - Clear);
            float floor = World.Map.HeightAt(new Vector2(want.x, want.z)) + Clear;
            if (want.y < floor) want.y = floor;
            return want;
        }

        void LateUpdate()
        {
            if (ended || leaving || rig == null || World == null) return;
            float dt = Time.unscaledDeltaTime;
            camPos = Vector3.Lerp(camPos, Want(), 1f - Mathf.Exp(-dt * 14f));
            camRot = Quaternion.Slerp(camRot, Quaternion.Euler(pitch, yaw, 0f), 1f - Mathf.Exp(-dt * 18f));
            rig.transform.SetPositionAndRotation(camPos, camRot);
            rig.Glide(Walker.pos, rig.yaw, rig.distance);
            Hud.WalkSlit(slit);
        }

        /// <summary>The view goes up off the walker to where the map is seen from.</summary>
        IEnumerator Leave()
        {
            leaving = true;
            free = false;
            Hud.WalkGoal(""); Hud.WalkTouch(null);
            rig.JumpTo(Walker.pos);
            Vector3 p0 = rig.transform.position;
            var r0 = rig.transform.rotation;
            float lasts = Skipped ? 0.9f : Lift, slit0 = slit;
            for (float t = 0f; t < lasts; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / lasts);
                // Up first, then over: the wall and the yard come into view under it.
                var p = Vector3.Lerp(p0, rig.RigPosition, k);
                p.y = Mathf.Lerp(p0.y, rig.RigPosition.y, Mathf.Sqrt(k));
                rig.transform.SetPositionAndRotation(p, Quaternion.Slerp(r0, rig.RigRotation, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 1.4f - 0.2f))));
                Hud.WalkSlit(slit0 * (1f - k));
                if (fog != null) fog.strength = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 1.6f - 0.6f));
                yield return null;
            }
            Finish();
        }

        /// <summary>Everything back as it was; the match goes on.</summary>
        public void Finish()
        {
            if (ended) return;
            ended = true;
            Finished = true;
            if (World != null) World.standing = false;
            if (rig != null)
            {
                rig.external = false;
                rig.scripted = savedScripted;
                rig.transform.SetPositionAndRotation(rig.RigPosition, rig.RigRotation);
            }
            if (pc != null) pc.enabled = savedPc;
            if (savedSpeed != 1f && GameBootstrap.Instance != null) GameBootstrap.Instance.SetSpeed(savedSpeed);
            if (fog != null) fog.strength = 1f;
            if (fx != null) fx.celebrantsAway = false;
            if (skyDusk != null)
            {
                if (RenderSettings.skybox == skyDusk) RenderSettings.skybox = skyWas;
                Destroy(skyDusk);
            }
            if (tookCursor) { Cursor.lockState = savedLock; Cursor.visible = savedVisible; }
            if (Hud != null) { Hud.WalkSlit(0f); Hud.EndWalk(); }
            try { scene.End(this); }
            finally
            {
                var then = over;
                over = null;
                Destroy(gameObject);
                then?.Invoke();
            }
        }

        // The scene coming down, a return to the menu: the camera and the match are not left held.
        void OnDestroy() => Abandon();

        /// <summary>Everything back, and nothing follows.</summary>
        public void Abandon() { over = null; Finish(); }
    }
}
