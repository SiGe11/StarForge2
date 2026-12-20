// FollowCamera.cs — backlog 28/79: the beta third-person view. A camera only: it follows one unit
// from behind while the unit keeps its own judgement and the player's orders. Chase arm and death
// hold after the author's study game (vedes-jatek Hanna.Follow, PlayerLife.Watch; his own code, MIT
// here): docs/third-person-from-study-game.md. View only: reads the Unit and its view, writes neither.
// Owned by PlayerController (no statics). Check: ThirdPersonTrials.Run.
using StarForge.Game;
using StarForge.Sim;
using StarForge.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace StarForge.View
{
    // Before VegetationRenderer/GroundScatter cull in their LateUpdate (order 0), so they cull with this frame's pose;
    // the unit's place may be a frame old (the arm eases anyway). RTSCamera.Update has already worked out its pose.
    [DefaultExecutionOrder(-100)]
    public sealed class FollowCamera : MonoBehaviour
    {
        /// <summary>"/" on a US keyboard (named by the layout's own label on screen).</summary>
        public const Key ToggleKey = Key.Slash;
        const float HoldSeconds = 2.5f, LeaveSeconds = 0.8f, MinArm = 1.5f, Clear = 0.6f;
        /// <summary>The unit at 35% of the screen's height, above the HUD's bottom bar.</summary>
        const float Frame = 0.3f;

        public enum Phase { Off, Follow, Hold, Leave }

        public RTSCamera rig;
        public GameWorld world;
        public int team;

        public Phase State { get; private set; }
        public Unit Target { get; private set; }
        /// <summary>Why the view last ended (trials read it): key, death, moved, locked, match.</summary>
        public string LastEnd { get; private set; } = "";
        /// <summary>Set by a cutscene: the label says so.</summary>
        public bool Cinematic { get; private set; }
        public bool Active => State != Phase.Off;
        /// <summary>How the last hold began: "event" (the Death event) or "gone" (the unit or its view vanished first).</summary>
        public string HeldBy { get; private set; } = "";

        RTSCamera.Shot saved;
        bool savedScripted, leftBack;
        string followText;
        const string CutsceneText = "CUTSCENE (BETA)";
        int moves;
        Vector3 camPos, lookAt, deathAt, lastRoot, leavePos;
        Quaternion leaveRot;
        float yawDeg, holdLeft, leaveT;
        TerrainCollider ground;
        Label label;
        string labelText;

        public void Init(RTSCamera r, GameWorld w, int side)
        {
            rig = r; team = side;
            if (world != null) world.Event -= OnWorldEvent;
            world = w;
            if (isActiveAndEnabled && world != null) { world.Event -= OnWorldEvent; world.Event += OnWorldEvent; }
        }

        void OnEnable() { if (world != null) { world.Event -= OnWorldEvent; world.Event += OnWorldEvent; } }

        void OnDisable()
        {
            if (world != null) world.Event -= OnWorldEvent;
            if (State != Phase.Off && rig != null)
            {
                if (State != Phase.Leave) rig.scripted = savedScripted;
                rig.external = false;
            }
            State = Phase.Off;
            Target = null;
            ShowLabel(null);
        }

        /// <summary>Own mobile units, not the Mech (its own camera language) nor a structure; an enemy only when spectating.</summary>
        public bool CanFollow(Unit u) =>
            Unit.Live(u) && u.def.IsMobile && u.def.type != UnitType.Mech && u.view != null && !u.view.Equals(null)
            && (u.team == team || MatchSettings.spectate);

        /// <summary>Starts following (or switches to) u. False if it cannot be followed.</summary>
        public bool Begin(Unit u, bool cinematic = false)
        {
            if (rig == null || world == null || !CanFollow(u)) return false;
            if (State == Phase.Off || State == Phase.Leave)
            {
                // Back in during a glide away from a move of another's: that move's view is the one to come back to.
                if (State == Phase.Off || !leftBack)
                {
                    saved = rig.Capture();
                    savedScripted = rig.scripted;
                }
                camPos = rig.transform.position;
                lookAt = camPos + rig.transform.forward * 30f;
                yawDeg = rig.transform.eulerAngles.y;
            }
            Target = u;
            Cinematic = cinematic;
            followText ??= $"THIRD-PERSON VIEW (BETA)  ·  {KeyName()} or Esc: back to the map";
            lastRoot = u.view.transform.position;
            rig.scripted = true;
            rig.external = true;
            moves = rig.Moves;
            State = Phase.Follow;
            if (ground == null && world.Map != null && world.Map.terrain != null) ground = world.Map.terrain.GetComponent<TerrainCollider>();
            return true;
        }

        /// <summary>Back to the RTS view, gliding to the view saved at the start. False if not following.</summary>
        public bool End(string why = "key")
        {
            if (State == Phase.Off || State == Phase.Leave) return false;
            StartLeave(why, true);
            return true;
        }

        /// <summary>The selection's first followable unit; again (or nothing followable) ends the view.</summary>
        public void Toggle(System.Collections.Generic.IReadOnlyList<Unit> selection)
        {
            if (State == Phase.Follow || State == Phase.Hold) { End("key"); return; }
            foreach (var u in selection) if (Begin(u)) return;
        }

        void OnWorldEvent(GameEvent e)
        {
            if (e.kind != GameEventKind.Death || State != Phase.Follow || e.unit == null || !ReferenceEquals(e.unit, Target)) return;
            BeginHold("event");
        }

        void BeginHold(string by)
        {
            HeldBy = by;
            // The Unit's object goes 1.3 s after its death: hold on where it fell, never on it.
            deathAt = lastRoot;
            holdLeft = HoldSeconds;
            Target = null;
            State = Phase.Hold;
        }

        void StartLeave(string why, bool back)
        {
            LastEnd = why;
            leftBack = back;
            Target = null;
            rig.scripted = savedScripted;
            // Space, Tab, a camera spot or the minimap moved the camera: theirs stands, at the old zoom if they set none.
            if (back) rig.GoTo(saved);
            else if (Mathf.Approximately(rig.Capture().distance, rig.minDistance)) rig.ZoomTo(saved.distance);
            leavePos = rig.transform.position;
            leaveRot = rig.transform.rotation;
            leaveT = 0f;
            State = Phase.Leave;
        }

        void LateUpdate()
        {
            if (State == Phase.Off || rig == null) { ShowLabel(null); return; }
            float dt = Time.unscaledDeltaTime;
            var bs = GameBootstrap.Instance;
            bool live = world != null && world.running && bs != null && (bs.State == MatchState.Playing || bs.State == MatchState.Paused);

            if (State == Phase.Leave)
            {
                // RTSCamera.Update has just worked out its own pose: ease from the last third-person pose into it.
                leaveT += dt / LeaveSeconds;
                if (leaveT >= 1f || !live)
                {
                    State = Phase.Off;
                    rig.external = false;
                    rig.transform.SetPositionAndRotation(rig.RigPosition, rig.RigRotation);
                    ShowLabel(null);
                    return;
                }
                float k = Mathf.SmoothStep(0f, 1f, leaveT);
                rig.transform.SetPositionAndRotation(Vector3.Lerp(leavePos, rig.RigPosition, k),
                                                     Quaternion.Slerp(leaveRot, rig.RigRotation, k));
                ShowLabel(null);
                return;
            }
            // The match ended or the world went: no glide (the debrief covers the screen), Leave snaps next frame.
            if (!live) { StartLeave("match", true); return; }
            if (rig.Moves != moves) { StartLeave("moved", false); return; }
            if (rig.inputLocked) { StartLeave("locked", true); return; }

            Vector3 root;
            if (State == Phase.Follow)
            {
                var u = Target;
                // Gone without a Death event seen (removed, or its view already handed to a wreck): hold where it was.
                if (!Unit.Live(u) || u.view == null || u.view.Equals(null)) { BeginHold("gone"); }
                else
                {
                    root = u.view.transform.position;
                    lastRoot = root;
                    // Infantry turn sharply to aim: the arm follows the heading slowly.
                    yawDeg = Mathf.LerpAngle(yawDeg, u.yaw * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 2.5f));
                    Chase(u, root, dt);
                }
            }
            if (State == Phase.Hold)
            {
                Watch(dt);
                holdLeft -= dt;
                if (holdLeft <= 0f) { StartLeave("death", true); return; }
            }
            ShowLabel(Cinematic ? CutsceneText : followText);
        }

        /// <summary>Behind and above the unit, pulled in where the ground would block the view.</summary>
        void Chase(Unit u, Vector3 root, float dt)
        {
            var def = u.def;
            float pivotY = def.MechLike ? 3.6f : def.heavyArmour ? 2.5f : def.flying ? 1.0f : def.upgradeClass == UnitClass.Vehicle ? 2.2f : 1.6f;
            float scale = def.MechLike ? 1.3f : def.heavyArmour || def.flying ? 1f : def.upgradeClass == UnitClass.Vehicle ? 0.9f : 0.72f;
            var yaw = Quaternion.Euler(0f, yawDeg, 0f);
            var pivot = root + Vector3.up * pivotY;
            var want = Arm(pivot, pivot + yaw * new Vector3(0f, 3.4f, -10.5f) * scale);
            // Looks at the unit's chest, framed low (Frame) so the horizon shows and the HUD bar does not cover it.
            Pose(want, root + Vector3.up * (pivotY * 0.6f), dt, 10f, 6f, Frame);
            rig.Glide(new Vector2(root.x, root.z), rig.yaw, rig.minDistance);
        }

        /// <summary>The death: a calm over-the-shoulder hold on where the unit fell (PlayerLife.Watch's offset and rates).</summary>
        void Watch(float dt)
        {
            var yaw = Quaternion.Euler(0f, yawDeg, 0f);
            var want = deathAt + Vector3.up * 3.4f + yaw * new Vector3(1.2f, 0f, -3.2f);
            want = Arm(deathAt + Vector3.up * 1.2f, want);
            Pose(want, deathAt + Vector3.up * 0.3f, dt, 3f, 5f, Frame * 0.5f);
            rig.Glide(new Vector2(deathAt.x, deathAt.z), rig.yaw, rig.minDistance);
        }

        /// <summary>The arm from pivot to want, shortened where the ground stands in the way. The terrain is the only
        /// static collider in a match: structures and trees have none, so the camera can end up in a wall or a crown
        /// (beta; a tree or footprint query would be the next step).</summary>
        Vector3 Arm(Vector3 pivot, Vector3 want)
        {
            var d = want - pivot;
            float len = d.magnitude;
            if (len < 1e-3f) return want;
            var dir = d / len;
            if (ground != null && ground.Raycast(new Ray(pivot, dir), out var hit, len + Clear))
                want = pivot + dir * Mathf.Max(MinArm, hit.distance - Clear);
            var map = world.Map;
            if (map != null)
            {
                float floor = map.HeightAt(new Vector2(want.x, want.z)) + Clear;
                if (want.y < floor) want.y = floor;
            }
            return want;
        }

        /// <summary>frame: where the look point sits below the screen's centre, as a share of half the screen's height.</summary>
        void Pose(Vector3 want, Vector3 look, float dt, float kPos, float kLook, float frame)
        {
            camPos = Vector3.Lerp(camPos, want, 1f - Mathf.Exp(-dt * kPos));
            lookAt = Vector3.Lerp(lookAt, look, 1f - Mathf.Exp(-dt * kLook));
            // RTSCamera's shake, quieter this close.
            float s = rig.ShakeNow, t = Time.unscaledTime * 40f;
            var shake = s > 0.001f
                ? new Vector3(Mathf.PerlinNoise(t, 1.3f) - 0.5f, Mathf.PerlinNoise(2.7f, t) - 0.5f, Mathf.PerlinNoise(t, t * 0.7f) - 0.5f) * (s * s * 0.6f)
                : Vector3.zero;
            var at = camPos + shake;
            var fwd = lookAt - at;
            var rot = fwd.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(fwd) : rig.transform.rotation;
            float fov = rig.cam != null ? rig.cam.fieldOfView : 40f;
            rot *= Quaternion.Euler(-Mathf.Atan(frame * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad)) * Mathf.Rad2Deg, 0f, 0f);
            rig.transform.SetPositionAndRotation(at, rot);
        }

        static string KeyName()
        {
            var kb = Keyboard.current;
            string n = kb != null ? kb[ToggleKey].displayName : null;
            return string.IsNullOrEmpty(n) ? "/" : n;
        }

        /// <summary>The beta mark: one label added to the HUD's document, its text and display touched only on a change.</summary>
        void ShowLabel(string text)
        {
            if (text == labelText) return;
            labelText = text;
            if (label == null)
            {
                if (text == null) return;
                var doc = FindAnyObjectByType<UIDocument>();
                if (doc == null || doc.rootVisualElement == null) return;
                label = new Label { name = "followBetaLabel", pickingMode = PickingMode.Ignore };
                var st = label.style;
                st.position = Position.Absolute;
                st.top = 46; st.left = 0; st.right = 0;
                st.unityTextAlign = TextAnchor.MiddleCenter;
                st.fontSize = 14;
                st.unityFontStyleAndWeight = FontStyle.Bold;
                st.color = new Color(0.66f, 0.83f, 1f);   // --star
                st.textShadow = new TextShadow { offset = new Vector2(0f, 1f), blurRadius = 2f, color = new Color(0f, 0f, 0f, 0.9f) };
                doc.rootVisualElement.Add(label);
            }
            label.style.display = text != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (text != null) label.text = text;
        }

        void OnDestroy()
        {
            if (label != null) label.RemoveFromHierarchy();
        }
    }
}
