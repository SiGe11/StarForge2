// PlayerController.cs — mouse and keyboard to game commands: selection, orders,
// structure placement, control groups and the command card. Everything it does
// goes through GameWorld's Cmd* API, the same entry points the AI uses. The keys
// that only move the eye (camera spots, alerts, Foundry, idle Diggers): PlayerController.Hotkeys.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using StarForge.Game;
using StarForge.Sim;
using StarForge.World;

namespace StarForge.View
{
    public enum CardKind { None, Build, Train, AttackMove, Stop, Hold, CancelQueue, CancelConstruction, CancelPlacement, MechUpgrade, CancelUpgrade, Info,
                           ArmyUpgrade, CancelResearch, BuildMenu, MenuBack, FireAt, Dismantle, StrikePlan,
                           DrawSheet, CancelSheet }

    /// <summary>Which of the Digger's build cards is open (StarCraft's basic/advanced structures).</summary>
    public enum BuildMenu { None, Basic, Advanced }

    public struct CardAction
    {
        public CardKind kind;
        public UnitType type;
        public char hotkey;
        public string title;
        public string body;
        public int cost;
        public int supply;
        public float time;
        public Texture2D icon;
        public string glyph;
        public bool enabled;
        public MechUpgrade upgrade;
        public ArmyUpgrade armyUpgrade;
        public SurveySheet sheet;
        public BuildMenu menu;
        /// <summary>Shown where the cost goes, for a card that costs nothing.</summary>
        public string caption;
    }

    public sealed partial class PlayerController : MonoBehaviour
    {
        public GameWorld world;
        public RTSCamera rig;
        public int team;

        public readonly List<Unit> Selection = new List<Unit>();
        /// <summary>The beta third-person view (backlog 28): FollowCamera.ToggleKey on a selected unit, Esc or the key again leaves.</summary>
        public FollowCamera Follow { get; private set; }
        readonly List<Unit>[] groups = new List<Unit>[10];
        readonly List<Unit> scratch = new List<Unit>(64);

        public UnitType PlacingType { get; private set; } = UnitType.None;
        /// <summary>A site plan of ours clicked on (GameWorld.Guild): not a unit, so not in the selection; its card strikes it.</summary>
        public BuildPlan SelectedPlan { get; private set; }
        public Vector2 PlacementPos { get; private set; }
        public bool PlacementValid { get; private set; }
        public bool AttackMoveArmed { get; private set; }
        /// <summary>"Fire at ground" chosen: the next left click on the ground is where they fire.</summary>
        public bool FireAtArmed { get; private set; }
        public Unit Hovered { get; private set; }
        public bool Dragging { get; private set; }
        public Vector2 DragStart { get; private set; }
        public Vector2 DragEnd { get; private set; }
        public bool CanCommand => !MatchSettings.spectate;
        /// <summary>The testing key works in Skirmish only: never watching, never in a season or the campaign.</summary>
        public static bool CheatAllowed => !MatchSettings.spectate && !Season.InMatch && !StarForge.Campaign.Campaign.InMatch;
        /// <summary>Orders go in only while the match is played: the command card's buttons
        /// and the minimap still take clicks while it is paused and behind the end screen,
        /// and orders went in through them.</summary>
        static bool InPlay => GameBootstrap.Instance != null && GameBootstrap.Instance.State == MatchState.Playing;

        /// <summary>Supplied by the HUD: is this screen point over an interactive panel?</summary>
        public Func<Vector2, bool> PointerOverUI;

        public event Action SelectionChanged;
        /// <summary>The card changed without the selection changing (a build card opened or closed).</summary>
        public event Action CardChanged;
        /// <summary>The Digger's build card that is open; a new selection closes it.</summary>
        public BuildMenu Menu { get; private set; }
        bool pruning;

        void SetMenu(BuildMenu m)
        {
            if (Menu == m) return;
            Menu = m;
            CardChanged?.Invoke();
        }
        public event Action<Vector3, int> OrderMarker;   // 0 move, 1 attack, 2 rally, 3 build
        public event Action MenuRequested;
        /// <summary>Asked when Esc is pressed while paused: true if the menu used it (closed a page
        /// or a dialog), false to resume.</summary>
        public Func<bool> PausedEscape;
        public event Action InspectorToggled;

        Camera cam;
        TerrainCollider ground;
        bool pressedOnWorld;
        float lastClickTime;
        UnitType lastClickType = UnitType.None;
        int lastGroupTap = -1;
        float lastGroupTapTime;

        void Awake()
        {
            if (world == null) world = FindAnyObjectByType<GameWorld>();
            if (rig == null) rig = FindAnyObjectByType<RTSCamera>();
            for (int i = 0; i < groups.Length; i++) groups[i] = new List<Unit>();
            // A new selection closes an open build card; a dead unit pruned from it does not.
            SelectionChanged += () => { if (!pruning) Menu = BuildMenu.None; };
        }

        void Start()
        {
            cam = rig != null ? rig.cam : Camera.main;
            ground = world.Map.terrain.GetComponent<TerrainCollider>();
            if (rig != null) { Follow = gameObject.AddComponent<FollowCamera>(); Follow.Init(rig, world, team); }
        }

        // Held once: pruneGone's lambda reads `team` (captures this), so passed inline it built a delegate every frame (128 B). pruneDeserted captures nothing (already static-cached); kept alike for symmetry.
        System.Predicate<Unit> pruneGone, pruneDeserted;

        // ------------------------------------------------------------ per frame
        void Update()
        {
            var bs = GameBootstrap.Instance;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (bs == null || kb == null || mouse == null) return;
            // The tactical view while its key is held, paused too (a look, no order); never under a menu page.
            FXDirector.TacticalHeld = (bs.State == MatchState.Playing || bs.State == MatchState.Paused)
                                      && !(rig != null && rig.inputLocked) && kb[TacticalKey].isPressed;

            if (bs.State == MatchState.Paused)
            {
                // Esc first closes whatever the pause menu has open (PausedEscape); P always resumes.
                if (kb.escapeKey.wasPressedThisFrame) { if (PausedEscape == null || !PausedEscape()) bs.TogglePause(); }
                else if (kb.pKey.wasPressedThisFrame) bs.TogglePause();
                return;
            }
            if (bs.State != MatchState.Playing) return;

            int before = Selection.Count;
            Selection.RemoveAll(pruneGone ??= u => !Unit.Live(u) || (u.team != team && !u.visibleToPlayer && !u.def.building));
            // A soldier who deserts leaves a group selection (one alone stays, to be looked at).
            if (Selection.Count > 1) Selection.RemoveAll(pruneDeserted ??= u => u.deserted);
            if (Selection.Count != before) { pruning = true; SelectionChanged?.Invoke(); pruning = false; }

            Vector2 mp = mouse.position.ReadValue();
            bool overUI = PointerOverUI != null && PointerOverUI(mp);
            bool hasGround = ScreenToGround(mp, out Vector2 gp);
            Hovered = overUI ? null : PickUnit(mp);

            // A plan raised, struck or left behind by a new selection is no longer picked.
            if (SelectedPlan != null && (Selection.Count > 0 || !world.Plans.Contains(SelectedPlan))) SelectedPlan = null;

            if (PlacingType != UnitType.None)
            {
                PlacementPos = hasGround ? gp : PlacementPos;
                // Our own plans block; under the guild's rule men standing there do not (they step off for the Digger).
                PlacementValid = hasGround && world.CanPlace(PlacingType, gp, team, !GameWorld.LegacyGuild) &&
                                 world.factions[team].ore >= Defs.Get(PlacingType).cost;
            }

            HandleKeys(kb, bs);
            HandleMouse(mouse, mp, overUI, hasGround, gp);
        }

        public bool ScreenToGround(Vector2 screen, out Vector2 p)
        {
            p = default;
            if (cam == null || ground == null) return false;
            var ray = cam.ScreenPointToRay(screen);
            if (!ground.Raycast(ray, out var hit, 2000f)) return false;
            p = new Vector2(hit.point.x, hit.point.z);
            return true;
        }

        Unit PickUnit(Vector2 screen)
        {
            Unit best = null;
            float bestScore = float.MaxValue;
            float minPx = 14f * Mathf.Max(1f, Screen.dpi / 110f);
            foreach (var u in world.units)
            {
                if (u == null || u.dying || u.def.type == UnitType.Boulder) continue;
                if (u.team == 1 && !u.visibleToPlayer && !(u.def.building && u.everSeenByPlayer)) continue;
                // An aircraft is where it flies, not over the ground under it.
                Vector3 c = u.def.flying ? GameWorld.AirPoint(u) : u.Ground + Vector3.up * (u.def.visualHeight * 0.45f);
                Vector3 sp = cam.WorldToScreenPoint(c);
                if (sp.z <= 0f) continue;
                Vector3 edge = cam.WorldToScreenPoint(c + cam.transform.right * u.def.visualRadius);
                float r = Mathf.Max(minPx, Mathf.Abs(edge.x - sp.x) * 1.1f);
                float d = Vector2.Distance(screen, sp);
                if (d > r) continue;
                // Units beat the structures they stand on; nearest centre wins.
                float score = d / r + (u.def.building ? 0.6f : 0f) + (u.def.neutral ? 0.3f : 0f);
                if (score < bestScore) { bestScore = score; best = u; }
            }
            return best;
        }

        // ------------------------------------------------------------ keyboard
        void HandleKeys(Keyboard kb, GameBootstrap bs)
        {
            bool ctrl = kb.ctrlKey.isPressed || kb.leftCommandKey.isPressed || kb.rightCommandKey.isPressed;
            bool shift = kb.shiftKey.isPressed;
            bool alt = kb.altKey.isPressed;

            // The third-person view takes Esc first (it would otherwise clear the selection or open the menu).
            if (Follow != null)
            {
                if (kb.escapeKey.wasPressedThisFrame && Follow.End("key")) return;
                if (kb[FollowCamera.ToggleKey].wasPressedThisFrame && !ctrl && !alt) Follow.Toggle(Selection);
            }
            if (kb.escapeKey.wasPressedThisFrame)
            {
                // Esc unwinds one step at a time; only with nothing left does it open the menu.
                if (PlacingType != UnitType.None) PlacingType = UnitType.None;
                else if (AttackMoveArmed) AttackMoveArmed = false;
                else if (FireAtArmed) FireAtArmed = false;
                else if (Menu != BuildMenu.None) SetMenu(BuildMenu.None);
                else if (SelectedPlan != null) SelectedPlan = null;
                else if (Selection.Count > 0) { Selection.Clear(); SelectionChanged?.Invoke(); }
                else MenuRequested?.Invoke();
                return;
            }
            if (kb.pKey.wasPressedThisFrame) { bs.TogglePause(); return; }
            if (kb.iKey.wasPressedThisFrame) InspectorToggled?.Invoke();
            if (kb.spaceKey.wasPressedThisFrame && Selection.Count > 0) rig.CenterOn(Centroid(Selection));
            if (kb.f2Key.wasPressedThisFrame) SelectAllArmy();
            if (kb.periodKey.wasPressedThisFrame) bs.SetSpeed(bs.Speed + 0.5f);
            if (kb.commaKey.wasPressedThisFrame) bs.SetSpeed(bs.Speed - 0.5f);
            HandleEyeKeys(kb, ctrl, alt);

            // Control groups as StarCraft II has them: Ctrl (or Cmd) + # makes one, Shift + # adds the
            // selection to it, # selects it, twice quickly goes to it. Option + # is the camera spots'.
            for (int i = 0; i < 10; i++)
            {
                var key = kb[(Key)((int)Key.Digit1 + (i == 0 ? 9 : i - 1))];
                if (!key.wasPressedThisFrame || alt) continue;
                if (ctrl) SetGroup(i);
                else if (shift) AddToGroup(i);
                else RecallGroup(i);
            }

            // Testing cheat, documented only in the README: Ctrl (or Cmd) + Shift + M (GameWorld.Cheat).
            // Not while watching AI against AI: it would mark a side nobody is playing.
            if (ctrl && shift && kb.mKey.wasPressedThisFrame && CheatAllowed) world.Cheat(team);   // never in a season (the user's rule, 2026-12-08: no cheat in sessions, campaigns or multiplayer)

            // The card's hotkeys act only on a key pressed this frame: built every frame to look,
            // the card cost 200-500 B of garbage a frame (BugTrials.CardAlloc).
            if (!CanCommand || ctrl || !kb.anyKey.wasPressedThisFrame) return;
            var cards = new List<CardAction>(12);
            BuildCard(cards);
            foreach (var c in cards)
            {
                if (c.hotkey == '\0') continue;
                var key = KeyFor(c.hotkey);
                if (key != Key.None && kb[key].wasPressedThisFrame) { Execute(c); break; }
            }
        }

        static Key KeyFor(char c)
        {
            if (c >= 'A' && c <= 'Z') return (Key)((int)Key.A + (c - 'A'));
            return Key.None;
        }

        // ------------------------------------------------------------ mouse
        void HandleMouse(Mouse mouse, Vector2 mp, bool overUI, bool hasGround, Vector2 gp)
        {
            if (mouse.leftButton.wasPressedThisFrame)
            {
                pressedOnWorld = !overUI;
                if (!pressedOnWorld) return;
                if (PlacingType != UnitType.None)
                {
                    if (hasGround) TryPlace(gp, Keyboard.current.shiftKey.isPressed);
                    pressedOnWorld = false;
                    return;
                }
                if (AttackMoveArmed)
                {
                    if (hasGround) IssueAttackMove(gp);
                    if (!Keyboard.current.shiftKey.isPressed) AttackMoveArmed = false;
                    pressedOnWorld = false;
                    return;
                }
                if (FireAtArmed)
                {
                    if (hasGround) IssueFireAt(gp);
                    if (!Keyboard.current.shiftKey.isPressed) FireAtArmed = false;
                    pressedOnWorld = false;
                    return;
                }
                DragStart = DragEnd = mp;
                Dragging = false;
            }

            if (pressedOnWorld && mouse.leftButton.isPressed)
            {
                DragEnd = mp;
                if (!Dragging && (DragEnd - DragStart).magnitude > 6f) Dragging = true;
            }

            if (pressedOnWorld && mouse.leftButton.wasReleasedThisFrame)
            {
                bool shift = Keyboard.current.shiftKey.isPressed;
                if (Dragging) BoxSelect(DragStart, DragEnd, shift);
                else ClickSelect(shift);
                Dragging = false;
                pressedOnWorld = false;
            }

            if (mouse.rightButton.wasPressedThisFrame && !overUI)
            {
                if (PlacingType != UnitType.None) { PlacingType = UnitType.None; return; }
                if (AttackMoveArmed) { AttackMoveArmed = false; return; }
                if (FireAtArmed) { FireAtArmed = false; return; }
                if (hasGround && CanCommand) RightClick(gp);
            }
        }

        void ClickSelect(bool shift)
        {
            var u = Hovered;
            if (u == null)
            {
                if (!shift && Selection.Count > 0) { Selection.Clear(); SelectionChanged?.Invoke(); }
                // A plan of ours under the cursor is picked (its card strikes it).
                SelectedPlan = !shift && ScreenToGround(Mouse.current.position.ReadValue(), out var at) ? world.PlanAt(team, at) : null;
                return;
            }
            SelectedPlan = null;
            bool doubleClick = Time.unscaledTime - lastClickTime < 0.3f && lastClickType == u.Type && u.team == team;
            lastClickTime = Time.unscaledTime;
            lastClickType = u.Type;
            // Ctrl (or Cmd) + click is StarCraft II's way to the same: every one of that type on screen.
            var kb = Keyboard.current;
            bool ctrl = kb != null && (kb.ctrlKey.isPressed || kb.leftCommandKey.isPressed || kb.rightCommandKey.isPressed);

            if (doubleClick || (ctrl && u.team == team))
            {
                // Everything of that type on screen.
                if (!shift) Selection.Clear();
                foreach (var o in world.units)
                    if (Unit.Live(o) && Mine(o) && o.Type == u.Type && OnScreen(o) && !Selection.Contains(o)) Selection.Add(o);
            }
            else if (shift && u.team == team)
            {
                if (Selection.Contains(u)) Selection.Remove(u);
                else { Selection.RemoveAll(s => s.team != team); Selection.Add(u); }
            }
            else
            {
                Selection.Clear();
                Selection.Add(u);
            }
            SelectionChanged?.Invoke();
        }

        void BoxSelect(Vector2 a, Vector2 b, bool shift)
        {
            var r = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            scratch.Clear();
            bool anyMobile = false;
            foreach (var u in world.units)
            {
                if (!Unit.Live(u) || !Mine(u)) continue;
                Vector3 sp = cam.WorldToScreenPoint(u.def.flying ? GameWorld.AirPoint(u) : u.Ground + Vector3.up * (u.def.visualHeight * 0.4f));
                if (sp.z <= 0f || !r.Contains(new Vector2(sp.x, sp.y))) continue;
                scratch.Add(u);
                if (u.def.IsMobile) anyMobile = true;
            }
            // A box over an army and its base selects the army; the Mech, which takes no
            // orders, only if it is all the box holds.
            if (anyMobile) scratch.RemoveAll(u => !u.def.IsMobile);
            if (scratch.Exists(u => !u.def.Autonomous)) scratch.RemoveAll(u => u.def.Autonomous);
            if (!shift) Selection.Clear();
            else Selection.RemoveAll(s => s.team != team);
            foreach (var u in scratch) if (!Selection.Contains(u)) Selection.Add(u);
            SelectionChanged?.Invoke();
        }

        bool OnScreen(Unit u)
        {
            Vector3 sp = cam.WorldToScreenPoint(u.Ground);
            return sp.z > 0f && sp.x >= 0 && sp.y >= 0 && sp.x <= Screen.width && sp.y <= Screen.height;
        }

        void SelectAllArmy()
        {
            Selection.Clear();
            foreach (var u in world.units)
                if (Unit.Live(u) && Mine(u) && u.def.IsArmy) Selection.Add(u);
            SelectionChanged?.Invoke();
        }

        // ------------------------------------------------------------ control groups
        /// <summary>Counts every change to a group's members, so the HUD's group bar redraws only then
        /// (deaths it notices on its own timer).</summary>
        public int GroupsVersion { get; private set; }

        /// <summary>Group i (0-9, as the key reads): may hold the dead until it is next recalled.</summary>
        public IReadOnlyList<Unit> Group(int i) => groups[i];

        /// <summary>Ctrl (or Cmd) + #: the group becomes the player's own units in the selection.</summary>
        public void SetGroup(int i)
        {
            if (!CanCommand) return;
            groups[i].Clear();
            foreach (var u in Selection) if (Mine(u)) groups[i].Add(u);
            GroupsVersion++;
        }

        /// <summary>Shift + # (StarCraft II): the selection joins the group and stays selected.</summary>
        public void AddToGroup(int i)
        {
            if (!CanCommand) return;
            foreach (var u in Selection) if (Mine(u) && !groups[i].Contains(u)) groups[i].Add(u);
            GroupsVersion++;
        }

        /// <summary>#: select group i (add: to the selection, the group bar's Shift-click); the same group
        /// twice within 0.35 s takes the camera to it.</summary>
        public void RecallGroup(int i, bool add = false)
        {
            int before = groups[i].Count;
            groups[i].RemoveAll(u => !Unit.Live(u) || !Mine(u));
            if (groups[i].Count != before) GroupsVersion++;
            if (groups[i].Count == 0) return;
            if (!add) Selection.Clear();
            foreach (var u in groups[i]) if (!Selection.Contains(u)) Selection.Add(u);
            SelectionChanged?.Invoke();
            if (lastGroupTap == i && Time.unscaledTime - lastGroupTapTime < 0.35f) rig.CenterOn(Centroid(groups[i]));
            lastGroupTap = i;
            lastGroupTapTime = Time.unscaledTime;
        }

        /// <summary>The camera to group i, selection untouched (the group bar's double-click). Pruned as a
        /// recall prunes, so a deserter running for a corner does not pull the camera off the group.</summary>
        public void CenterOnGroup(int i)
        {
            int before = groups[i].Count;
            groups[i].RemoveAll(u => !Unit.Live(u) || !Mine(u));
            if (groups[i].Count != before) GroupsVersion++;
            if (groups[i].Count > 0) rig.CenterOn(Centroid(groups[i]));
        }

        List<Unit> OwnSelection()
        {
            scratch.Clear();
            foreach (var u in Selection) if (Unit.Live(u) && Mine(u)) scratch.Add(u);
            return scratch;
        }

        /// <summary>The player's to command: their side's, and not a deserter (GameWorld.Morale).</summary>
        bool Mine(Unit u) => u.team == team && !u.deserted && !u.wounded;   // a wounded man takes no orders (GameWorld.Wounds)

        float lastPetitionAt = -9f;
        Vector2 lastPetitionPos;

        void RightClick(Vector2 gp)
        {
            var own = new List<Unit>(OwnSelection());
            if (own.Count == 0) return;
            if (own.TrueForAll(u => u.def.Autonomous))
            {
                // A petition, never an order: the knight answers on the comms (MechBrain.Petition). A double right-click
                // (the hurry gesture elsewhere) is one petition, not an answer and then a "too soon".
                if (Time.unscaledTime - lastPetitionAt < 0.35f && (gp - lastPetitionPos).sqrMagnitude < 9f) return;
                lastPetitionAt = Time.unscaledTime;
                lastPetitionPos = gp;
                if (!world.CmdMechPetition(team, gp, Hovered))
                    world.Raise(new GameEvent { kind = GameEventKind.Refused, team = team, text = "The Mech follows its own judgement -- buy it upgrades at the Mech Bay" });
                else OrderMarker?.Invoke(world.Map.Ground(gp), 2);
                return;
            }
            // Guild workers (and the Mech) take no orders: said once, rather than a click that does nothing.
            if (own.TrueForAll(u => u.Guild || u.def.Autonomous))
            {
                world.Raise(new GameEvent { kind = GameEventKind.Refused, team = team, text = "Diggers answer to the guild, not to orders: peg out a site (B or V) and one will come to build it" });
                return;
            }
            bool onlyStructures = own.TrueForAll(u => u.def.building);
            if (onlyStructures)
            {
                world.CmdRally(own, gp);
                OrderMarker?.Invoke(world.Map.Ground(gp), 2);
                return;
            }
            var target = Hovered;
            // Twice on the same place: hurry.
            bool hurry = Time.unscaledTime - lastRightClickTime < 0.35f && (gp - lastRightClickAt).sqrMagnitude < 9f;
            lastRightClickTime = Time.unscaledTime;
            lastRightClickAt = gp;
            world.CmdSmart(own, gp, target, hurry);
            bool attack = target != null && target.team < 2 && target.team != team;
            OrderMarker?.Invoke(target != null ? target.Ground : world.Map.Ground(gp), attack ? 1 : 0);
        }

        void IssueAttackMove(Vector2 gp)
        {
            var own = new List<Unit>(OwnSelection());
            if (own.Count == 0) return;
            if (Hovered != null && Hovered.team != team && Hovered.team < 2) world.CmdAttack(own, Hovered);
            else world.CmdMove(own, gp, true);
            OrderMarker?.Invoke(world.Map.Ground(gp), 1);
        }

        void IssueFireAt(Vector2 gp)
        {
            var own = new List<Unit>(OwnSelection());
            if (!own.Exists(u => u.CanFireAtGround)) { FireAtArmed = false; return; }
            world.CmdFireAt(own, gp);
            OrderMarker?.Invoke(world.Map.Ground(gp), 1);
        }

        void TryPlace(Vector2 gp, bool keepPlacing)
        {
            // Under the guild's rule a site plan for our side: no Digger is chosen (GameWorld.Guild).
            if (!GameWorld.LegacyGuild)
            {
                if (world.CmdBuild(team, PlacingType, gp))
                {
                    OrderMarker?.Invoke(world.Map.Ground(gp), 3);
                    if (!keepPlacing) { PlacingType = UnitType.None; SetMenu(BuildMenu.None); }
                }
                return;
            }
            Unit builder = null;
            float best = float.MaxValue;
            foreach (var u in OwnSelection())
            {
                if (!u.def.builder) continue;
                float d = (u.pos - gp).sqrMagnitude + (u.order == Order.Build ? 4000f : 0f);
                if (d < best) { best = d; builder = u; }
            }
            if (builder == null) { PlacingType = UnitType.None; return; }
            if (world.CmdBuild(new List<Unit> { builder }, PlacingType, gp))
            {
                OrderMarker?.Invoke(world.Map.Ground(gp), 3);
                if (!keepPlacing) { PlacingType = UnitType.None; SetMenu(BuildMenu.None); }
            }
        }

        static Vector2 Centroid(List<Unit> l)
        {
            Vector2 c = Vector2.zero;
            int n = 0;
            foreach (var u in l) if (Unit.Live(u)) { c += u.pos; n++; }
            return n > 0 ? c / n : Vector2.zero;
        }

        // ------------------------------------------------------------ command card
        /// <summary>The commands available for the current selection, in card order.
        /// The HUD draws these and the keyboard fires them, so the two cannot disagree.</summary>
        public void BuildCard(List<CardAction> into)
        {
            into.Clear();
            if (!CanCommand) return;
            var own = OwnSelection();
            var F = world.factions[team];
            bool guild = !GameWorld.LegacyGuild;
            if (PlacingType != UnitType.None && (own.Count > 0 || guild))
            {
                into.Add(new CardAction { kind = CardKind.CancelPlacement, title = "Cancel placement", body = "Right-click or Esc also cancels.", glyph = "✕", icon = Emblems.Get("cancel"), enabled = true });
                return;
            }
            // Nothing selected: a plan of ours picked, else (under the guild's rule) the build menus, so a site can be
            // asked for without a Digger or Foundry in hand (the user's card, 2026-12-03).
            if (own.Count == 0)
            {
                if (SelectedPlan != null) { PlanCard(into, SelectedPlan); return; }
                if (!guild) return;
                if (Menu != BuildMenu.None) { MenuCards(into, F); return; }
                BuildMenuCards(into);
                return;
            }

            bool anyWorker = false, anyGuild = false, onlyGuild = true, anyFoundry = false, anyMobile = false, anyFireAt = false, anyStructure = false;
            UnitType structureType = UnitType.None;
            bool mixedStructures = false, anyIncomplete = false, anyQueue = false;
            foreach (var u in own)
            {
                if (u.def.builder) anyWorker = true;
                if (u.Guild) anyGuild = true; else onlyGuild = false;
                if (u.Type == UnitType.Foundry && u.Complete) anyFoundry = true;
                // The Mech and guild workers take no orders: they add no orders to the card.
                if (u.def.IsMobile && u.TakesOrders) anyMobile = true;
                if (u.CanFireAtGround) anyFireAt = true;
                if (u.def.building) anyStructure = true;
                if (u.def.building)
                {
                    if (!u.Complete) anyIncomplete = true;
                    if (u.queue.Count > 0) anyQueue = true;
                    if (structureType == UnitType.None) structureType = u.Type;
                    else if (structureType != u.Type) mixedStructures = true;
                }
            }

            // Who can ask for a structure: a Digger in hand, or under the guild's rule a guild worker or a Foundry
            // (the guild's own house) too.
            bool canBuild = anyWorker || (guild && (anyGuild || anyFoundry));
            // An open build card is the whole card: the group's structures and the way back. The nine
            // structures and three orders together ran past the slots the card can show.
            if (canBuild && Menu != BuildMenu.None) { MenuCards(into, F); return; }
            if (!canBuild && Menu != BuildMenu.None) Menu = BuildMenu.None;

            if (anyMobile)
            {
                into.Add(new CardAction { kind = CardKind.AttackMove, hotkey = 'R', title = "Attack-move", body = "Move, engaging every enemy met on the way.", glyph = "⚔", icon = Emblems.Get("attack_move"), enabled = true });
                into.Add(new CardAction { kind = CardKind.Stop, hotkey = 'C', title = "Stop", body = "Cancel current orders.", glyph = "■", icon = Emblems.Get("stop"), enabled = true });
                into.Add(new CardAction { kind = CardKind.Hold, hotkey = 'H', title = "Hold position", body = "Fire at anything in range, never chase.", glyph = "⛨", icon = Emblems.Get("hold"), enabled = true });
                // F, unless a structure's training card is on the same card (the Aegis, Scorcher and Swift train on F).
                if (anyFireAt)
                    into.Add(new CardAction { kind = CardKind.FireAt, hotkey = anyStructure ? '\0' : 'F', title = "Fire at ground",
                        body = $"Hold and fire at the spot you click: rifles and machine guns for {TacticalRules.FireAtLasts:0} s, mortars up to {TacticalRules.FireAtLobs} bombs. Use it on smoke and on cover.",
                        glyph = "◎", icon = Emblems.Get("fire_at"), enabled = true });
            }
            if (canBuild) BuildMenuCards(into);
            // Guild workers alone: what they are, in place of orders they would not take.
            if (guild && anyGuild && onlyGuild)
                into.Add(new CardAction
                {
                    kind = CardKind.Info, title = "Guild labour", glyph = "◆", icon = Emblems.Get("guild"), enabled = false,
                    body = "Diggers, Haulers and Prospectors are sworn to the Foundry, not to the war: they take no orders. They mine " +
                           "where it is safe and worth it, keep off guns your side has seen, and Prospectors shoot back at what comes " +
                           "near. To raise a structure, peg out its site (B or V): the nearest free Digger walks there and builds it."
                });
            // The bay's card only for the bay (with its Mech): with Diggers as well, their
            // six builds and the bay's five upgrades and cancel ran past the card's twelve
            // slots, and the last ones were hidden but still answered their hotkeys.
            if (structureType == UnitType.MechBay && !mixedStructures && !anyIncomplete && !anyMobile)
            {
                BayCard(into, F);
                return;
            }
            // The Armory's research, likewise only for Armories on their own.
            if (structureType == UnitType.Armory && !mixedStructures && !anyIncomplete && !anyMobile)
            {
                ArmoryCard(into, F, own);
                return;
            }
            if (structureType == UnitType.SurveyPost && !mixedStructures && !anyIncomplete && !anyMobile)
            {
                SurveyCard(into, F, own);
                return;
            }
            // The field hospital's one order (the user's, 2026-12-02): struck for half its cost.
            if (structureType == UnitType.FieldHospital && !mixedStructures && !anyIncomplete && !anyMobile)
            {
                int back = Mathf.RoundToInt(Defs.Get(UnitType.FieldHospital).cost * GameWorld.DismantleRefund);
                bool armed = DismantleArmedFor(own);
                into.Add(new CardAction
                {
                    kind = CardKind.Dismantle, hotkey = 'X', title = armed ? "Dismantle: X again" : "Dismantle", glyph = "✕", icon = Emblems.Get("dismantle"), enabled = true,
                    body = armed ? $"Press X again to strike the tent: {back} ore back."
                                 : $"Strikes the tent: {back} ore back. Men on its pallets are set down by the door, still wounded. " +
                                   "Press X twice: the first press only arms it."
                });
                return;
            }
            if (!anyMobile && structureType == UnitType.None && own.TrueForAll(u => u.def.Autonomous))
            {
                into.Add(new CardAction
                {
                    kind = CardKind.Info, title = "Autonomous", glyph = "◆", enabled = false,
                    body = "The Mech takes no orders. It fights for you by its own judgement: it defends the base, joins your " +
                           "attacks, hunts what it can beat and falls back to the Mech Bay to be repaired. Buy it upgrades " +
                           "at the bay, and watch its messages -- it sees the whole field. Right-click to petition the knight: ground, " +
                           "hold there; an enemy, strike it; your Foundry or bay, come home. He answers at once and may refuse."
                });
                return;
            }
            // Not with Diggers selected: their nine builds and the three orders fill the card's
            // twelve slots, and a production card past them would be hidden but still answer
            // its hotkey (as the Mech Bay's once did).
            if (structureType != UnitType.None && !mixedStructures && !anyIncomplete && !anyWorker)
            {
                for (int i = 0; i < (int)UnitType.Count; i++)
                {
                    var d = Defs.Get((UnitType)i);
                    if (d == null || d.producer != structureType) continue;
                    // A wing's own company: absent for the other wings (an absent card answers no key; all four share Y).
                    if (world.CompanyHidden(team, d.type)) continue;
                    bool supplyOk = F.supplyUsed + d.supplyCost <= world.SupplyCap(team);
                    bool reqOk = d.requires == UnitType.None || world.HasComplete(team, d.requires);
                    // The Mech-Hunter: the Armory's programme, one at a time, a wait after it falls; a company: its cap.
                    string barred = !reqOk ? null : d.type == UnitType.MechHunter ? world.HunterBarred(team) : world.TrainBarred(team, d.type);
                    into.Add(new CardAction
                    {
                        kind = CardKind.Train, type = d.type, hotkey = d.hotkey, title = "Train " + d.displayName,
                        body = d.blurb + (reqOk ? "" : $"\nRequires a {Defs.Get(d.requires).displayName}.") +
                               (barred == null ? "" : $"\n{barred}.") +
                               (supplyOk ? "" : "\nNot enough supply — build a Bunkhouse."),
                        cost = d.cost, supply = d.supplyCost, time = d.buildTime, icon = d.icon,
                        enabled = F.ore >= d.cost && supplyOk && reqOk && barred == null
                    });
                }
                if (anyQueue)
                    into.Add(new CardAction { kind = CardKind.CancelQueue, hotkey = 'X', title = "Cancel last", body = "Refunds the most recently queued unit.", glyph = "✕", icon = Emblems.Get("cancel"), enabled = true });
            }
            // Not beside the Diggers' twelve: a hidden thirteenth would still answer X.
            if (anyIncomplete && !anyWorker)
                into.Add(new CardAction { kind = CardKind.CancelConstruction, hotkey = 'X', title = "Cancel construction", body = "Refunds 75% of the cost.", glyph = "✕", icon = Emblems.Get("cancel"), enabled = true });
        }

        /// <summary>The two build-menu cards (B basic, V advanced).</summary>
        void BuildMenuCards(List<CardAction> into)
        {
            // A structure's own icon fills the slot like every other card (a glyph came out a few pixels across).
            // A menu this match bars whole is left out (Game/MatchRules).
            if (Open(Defs.BasicBuildings) > 0) into.Add(new CardAction { kind = CardKind.BuildMenu, menu = BuildMenu.Basic, hotkey = 'B', title = "Basic structures", icon = Defs.Get(UnitType.Garrison).icon, caption = "BASIC", enabled = true,
                body = Open(Defs.BasicBuildings) == Defs.BasicBuildings.Length ? "Foundry, Bunkhouse, Garrison, Sentinel and Workshop: the economy and the core army." : "What may be raised here." });
            if (Open(Defs.AdvancedBuildings) > 0) into.Add(new CardAction { kind = CardKind.BuildMenu, menu = BuildMenu.Advanced, hotkey = 'V', title = "Advanced structures", icon = Defs.Get(UnitType.Armory).icon, caption = "ADV", enabled = true,
                body = Open(Defs.AdvancedBuildings) < Defs.AdvancedBuildings.Length - (world.TechBarred(team, UnitType.MechBay) ? 1 : 0) ? "What may be raised here."
                    : world.TechBarred(team, UnitType.MechBay)
                    ? "Armory, Airfield, Biolab, Survey Post and Field Hospital: research, aircraft, creatures, bearings and the wounded."
                    : "Armory, Airfield, Biolab, Survey Post, Mech Bay and Field Hospital: research, aircraft, creatures, bearings, your Mech and the wounded." });
        }

        int Open(UnitType[] types)
        {
            int n = 0;
            foreach (var t in types) if (!world.TechBarred(team, t)) n++;
            return n;
        }

        /// <summary>An open build menu: its structures and the way back.</summary>
        void MenuCards(List<CardAction> into, Faction F)
        {
            foreach (var t in Menu == BuildMenu.Basic ? Defs.BasicBuildings : Defs.AdvancedBuildings)
                if (!world.TechBarred(team, t)) into.Add(BuildAction(t, F));
            into.Add(new CardAction { kind = CardKind.MenuBack, hotkey = 'X', title = "Back", body = "Back (Esc also goes back).",
                                      glyph = "↩", icon = Emblems.Get("back"), enabled = true });
        }

        /// <summary>A plan of ours picked: what it waits for, and striking it (all its ore back).</summary>
        void PlanCard(List<CardAction> into, BuildPlan p)
        {
            var d = p.Def;
            int coming = 0;
            foreach (var c in p.claimers) if (Unit.Live(c) && c.plan == p) coming++;
            string state = coming > 0 ? (coming == 1 ? "A Digger is on its way to raise it." : $"{coming} Diggers are on their way to raise it.")
                         : world.GuildDanger(team, p.pos, GameWorld.PlanDangerMargin) ? "No Digger will go: a gun your side has seen covers it."
                         : "Waiting for a free Digger.";
            into.Add(new CardAction { kind = CardKind.Info, title = d.displayName + " site", icon = d.icon, enabled = false,
                                      body = $"A site pegged out for a {d.displayName}. {state}" });
            into.Add(new CardAction { kind = CardKind.StrikePlan, hotkey = 'X', title = "Strike the site", glyph = "✕", icon = Emblems.Get("cancel"), enabled = true,
                                      body = $"Nothing is built yet: all {p.paid} ore comes back." });
        }

        /// <summary>A structure on a build card: its requirement, and the Mech Bay's one-a-match rule.</summary>
        CardAction BuildAction(UnitType t, Faction F)
        {
            var d = Defs.Get(t);
            bool reqOk = d.requires == UnitType.None || world.HasComplete(team, d.requires);
            string req = reqOk ? "" : $"\nRequires a {Defs.Get(d.requires).displayName}.";
            string supply = d.supplyGive > 0 ? $" · +{d.supplyGive} supply" : "";
            bool once = t == UnitType.MechBay && F.bayPlaced;
            if (once) req += F.bayLost ? "\nYour Mech Bay was destroyed; it can never be raised again." : "\nYou have raised your Mech Bay: there is only ever one.";
            bool full = t == UnitType.FieldHospital && world.HospitalsOf(team) >= GameWorld.HospitalsMax;
            if (full) req += "\nTwo field hospitals stand already: dismantle one first.";
            if (t == UnitType.SurveyPost && world.PostsOf(team) > 0) { full = true; req += $"\n{GameWorld.OnePost}."; }
            return new CardAction
            {
                kind = CardKind.Build, type = t, hotkey = d.hotkey, title = "Build " + d.displayName,
                body = d.blurb + req, cost = d.cost, time = d.buildTime, icon = d.icon, enabled = reqOk && F.ore >= d.cost && !once && !full,
                glyph = supply
            };
        }

        /// <summary>The Mech Bay's card: the Mech's upgrades, one level at a time.</summary>
        void BayCard(List<CardAction> into, Faction F)
        {
            var design = F.design;
            for (int i = 0; i < (int)MechUpgrade.Count; i++)
            {
                var up = (MechUpgrade)i;
                var info = MechParts.Upgrade(up);
                int lvl = F.upgrades[i];
                int cost = world.UpgradeCost(team, up);
                string body = info.blurb;
                if (up == MechUpgrade.Hardpoint && design != null && !F.designChosen && lvl < info.levels)
                    body += "\nNext: a weapon the pilot's order picks with the rest of the Mech's parts, at the drop.";
                else if (up == MechUpgrade.Hardpoint && design != null && lvl < info.levels && lvl < design.reserve.Count)
                    body += $"\nNext: a {MechParts.Weapon(design.reserve[lvl]).name} -- {MechParts.Weapon(design.reserve[lvl]).blurb}";
                string state = F.mechLost ? "\nThe Mech is lost." : cost < 0 ? "\nComplete." : F.researching >= 0 ? "\nThe bay is busy with another upgrade." : "";
                into.Add(new CardAction
                {
                    kind = CardKind.MechUpgrade, upgrade = up, hotkey = info.hotkey,
                    title = cost < 0 ? $"{info.name} (complete)" : $"{info.name} {MechParts.Roman(lvl + 1)}",
                    body = body + state + $"\nLevel {lvl} of {info.levels}.",
                    cost = Mathf.Max(0, cost), time = cost < 0 ? 0f : info.time[lvl],
                    glyph = UpgradeGlyph(up) + (lvl > 0 ? new string('·', lvl) : ""), icon = Emblems.Of(up),
                    enabled = cost >= 0 && !F.mechLost && F.researching < 0 && F.ore >= cost
                });
            }
            if (F.researching >= 0)
                into.Add(new CardAction { kind = CardKind.CancelUpgrade, hotkey = 'X', title = "Cancel upgrade", body = "Refunds the upgrade in progress.", glyph = "✕", icon = Emblems.Get("cancel"), enabled = true });
        }

        /// <summary>The Armory's card: weapons and armour for each class, one level at a time; a
        /// line one Armory works on is not offered by another.</summary>
        void ArmoryCard(List<CardAction> into, Faction F, List<Unit> own)
        {
            Unit free = null;
            bool busy = false;
            foreach (var u in own)
                if (u.Type == UnitType.Armory && u.Complete)
                {
                    if (u.researchLine < 0) { if (free == null) free = u; }
                    else busy = true;
                }
            for (int i = 0; i < (int)ArmyUpgrade.Count; i++)
            {
                var up = (ArmyUpgrade)i;
                if (up == ArmyUpgrade.MechHunterProgramme && world.TechBarred(team, UnitType.MechHunter)) continue;
                var info = GameWorld.ArmyUpgradeOf(up);
                int lvl = F.armyUpgrades[i];
                int cost = world.ArmyUpgradeCost(team, up);
                var at = world.ResearchingAt(team, up);
                string state = cost < 0 ? "\nComplete." : at != null ? $"\nResearching: {at.researchLeft:0}s left." : free == null ? "\nThe Armory is busy." : "";
                // A one-off (the Mech-Hunter Programme) has no levels to number.
                bool once = info.Levels == 1;
                into.Add(new CardAction
                {
                    kind = CardKind.ArmyUpgrade, armyUpgrade = up, hotkey = info.hotkey,
                    title = cost < 0 ? $"{info.name} (complete)" : once ? info.name : $"{info.name} {MechParts.Roman(lvl + 1)}",
                    body = info.blurb + state + (once ? "" : $"\nLevel {lvl} of {info.Levels}."),
                    cost = Mathf.Max(0, cost), time = cost < 0 ? 0f : info.time[lvl],
                    glyph = once ? "◎" : (info.armour ? "⛨" : "✹") + (lvl > 0 ? new string('·', lvl) : ""), icon = Emblems.Of(up),
                    enabled = cost >= 0 && at == null && free != null && F.ore >= cost
                });
            }
            if (busy)
                into.Add(new CardAction { kind = CardKind.CancelResearch, hotkey = 'X', title = "Cancel research", body = "Refunds the research in progress.", glyph = "✕", icon = Emblems.Get("cancel"), enabled = true });
        }

        static string UpgradeGlyph(MechUpgrade up) => up switch
        {
            MechUpgrade.Servos => "»",
            MechUpgrade.Armour => "⛨",
            MechUpgrade.Weapons => "✹",
            MechUpgrade.Hardpoint => "+",
            _ => "◎"
        };

        /// <summary>Dismantle takes X twice (the user's, 2026-12-03: X is a safe cancel on every other card and a
        /// struck tent cannot be had back). Armed for the hospitals selected then, for this long of real time.</summary>
        public const float DismantleConfirmFor = 3f;
        readonly List<Unit> dismantleArmed = new List<Unit>();
        float dismantleArmedAt = -99f;

        /// <summary>Armed for exactly the finished hospitals in this selection, within the window (another
        /// selection, or a tent gone or added since, arms afresh).</summary>
        bool DismantleArmedFor(List<Unit> own)
        {
            if (dismantleArmed.Count == 0 || Time.unscaledTime - dismantleArmedAt > DismantleConfirmFor) return false;
            int n = 0;
            foreach (var u in own)
                if (u.Spared && u.Complete) { if (!dismantleArmed.Contains(u)) return false; n++; }
            return n == dismantleArmed.Count;
        }

        void ArmDismantle(List<Unit> own)
        {
            dismantleArmed.Clear();
            foreach (var u in own) if (u.Spared && u.Complete) dismantleArmed.Add(u);
            if (dismantleArmed.Count == 0) return;
            dismantleArmedAt = Time.unscaledTime;
            world.Raise(new GameEvent { kind = GameEventKind.Notice, team = team, text = "Press X again to dismantle the field hospital" });
            CardChanged?.Invoke();
        }

        public void Execute(CardAction c)
        {
            // Opening and closing a build card gives no order: allowed while paused.
            if (c.kind == CardKind.BuildMenu || c.kind == CardKind.MenuBack)
            {
                if (CanCommand) SetMenu(c.kind == CardKind.BuildMenu ? c.menu : BuildMenu.None);
                return;
            }
            if (!CanCommand || !InPlay) return;
            var own = new List<Unit>(OwnSelection());
            switch (c.kind)
            {
                case CardKind.Build:
                {
                    // Every reason BuildAction greys a card for refuses here too (a greyed card's key or click
                    // used to start placement, refused only at the final click); texts as CmdBuild's.
                    var d = Defs.Get(c.type);
                    var F = world.factions[team];
                    string why = world.TechBarred(team, c.type) ? GameWorld.BarredHere
                        : d.requires != UnitType.None && !world.HasComplete(team, d.requires) ? $"Requires a {Defs.Get(d.requires).displayName}"
                        : c.type == UnitType.MechBay && F.bayPlaced ? (F.bayLost ? "The Mech Bay is lost and cannot be raised again" : "Only one Mech Bay can be raised")
                        : c.type == UnitType.FieldHospital && world.HospitalsOf(team) >= GameWorld.HospitalsMax ? "Two field hospitals stand already: dismantle one first"
                        : c.type == UnitType.SurveyPost && world.PostsOf(team) > 0 ? GameWorld.OnePost
                        : F.ore < d.cost ? "Not enough ore" : null;
                    if (why != null) world.Raise(new GameEvent { kind = GameEventKind.Refused, team = team, text = why });
                    else { PlacingType = c.type; AttackMoveArmed = false; }
                    break;
                }
                case CardKind.Train:
                {
                    Unit best = null;
                    foreach (var u in own)
                        if (u.def.building && u.Complete && Defs.Get(c.type).producer == u.Type &&
                            (best == null || u.queue.Count < best.queue.Count)) best = u;
                    if (best != null) world.CmdTrain(best, c.type);
                    break;
                }
                case CardKind.AttackMove: AttackMoveArmed = true; FireAtArmed = false; PlacingType = UnitType.None; break;
                case CardKind.FireAt: FireAtArmed = true; AttackMoveArmed = false; PlacingType = UnitType.None; break;
                case CardKind.Stop: world.CmdStop(own); break;
                case CardKind.Hold: world.CmdHold(own); break;
                case CardKind.CancelQueue:
                    foreach (var u in own) if (u.queue.Count > 0) { world.CmdCancelTrain(u); break; }
                    break;
                case CardKind.CancelConstruction:
                    foreach (var u in own) if (!u.Complete) world.CmdCancelConstruction(u);
                    break;
                case CardKind.Dismantle:
                    if (!DismantleArmedFor(own)) { ArmDismantle(own); break; }
                    dismantleArmed.Clear();
                    foreach (var u in own) if (u.Spared && u.Complete) world.CmdDismantle(u);
                    break;
                case CardKind.CancelPlacement: PlacingType = UnitType.None; break;
                case CardKind.StrikePlan:
                    if (SelectedPlan != null && SelectedPlan.team == team) world.CmdCancelPlan(SelectedPlan);
                    SelectedPlan = null;
                    break;
                case CardKind.MechUpgrade:
                    foreach (var u in own) if (u.Type == UnitType.MechBay && u.Complete) { world.CmdMechUpgrade(u, c.upgrade); break; }
                    break;
                case CardKind.CancelUpgrade:
                    foreach (var u in own) if (u.Type == UnitType.MechBay) { world.CmdCancelMechUpgrade(u); break; }
                    break;
                case CardKind.ArmyUpgrade:
                    foreach (var u in own) if (u.Type == UnitType.Armory && u.Complete && u.researchLine < 0) { world.CmdArmoryResearch(u, c.armyUpgrade); break; }
                    break;
                case CardKind.CancelResearch:
                    foreach (var u in own) if (u.Type == UnitType.Armory && u.researchLine >= 0) { world.CmdCancelArmoryResearch(u); break; }
                    break;
                case CardKind.DrawSheet: case CardKind.CancelSheet: ExecuteSheet(c, own); break;
            }
        }

        public void SelectOnly(Unit u)
        {
            if (!Unit.Live(u)) return;
            Selection.Clear();
            Selection.Add(u);
            SelectionChanged?.Invoke();
        }

        float lastRightClickTime = -9f;
        Vector2 lastRightClickAt;

        /// <summary>Those a report's line is about, while the pointer is on it: ringed brightly (FXDirector).</summary>
        public readonly List<Unit> Highlighted = new List<Unit>(8);

        public void HighlightUnits(Unit[] men)
        {
            Highlighted.Clear();
            if (men == null) return;
            foreach (var u in men) if (Unit.Live(u) && Mine(u)) Highlighted.Add(u);
        }

        /// <summary>A report clicked: those who sent it, as many as are still with us.</summary>
        public void SelectUnits(IEnumerable<Unit> men)
        {
            bool any = false;
            foreach (var u in men) if (Unit.Live(u) && Mine(u)) { any = true; break; }
            if (!any) return;   // all gone: what the player has selected stays
            Selection.Clear();
            foreach (var u in men) if (Unit.Live(u) && Mine(u)) Selection.Add(u);
            SelectionChanged?.Invoke();
        }

        public void MinimapCommand(Vector2 world2D)
        {
            if (!CanCommand || !InPlay) return;
            var own = new List<Unit>(OwnSelection());
            if (own.Count == 0) return;
            if (own.TrueForAll(u => u.def.building)) world.CmdRally(own, world2D);
            else if (FireAtArmed) world.CmdFireAt(own, world2D);
            else world.CmdMove(own, world2D, AttackMoveArmed);
            AttackMoveArmed = false;
            FireAtArmed = false;
            OrderMarker?.Invoke(world.Map.Ground(world2D), 0);
        }
    }
}
