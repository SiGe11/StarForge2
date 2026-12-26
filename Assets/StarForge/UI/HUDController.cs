// HUDController.cs — binds the UI Toolkit HUD to the match: resources, minimap,
// selection, command card, alerts and the AI inspector. The menus (title, pause, the
// after-action report) are MenuController's, which this adds to the same document.
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using StarForge.AI;
using StarForge.Game;
using StarForge.Sim;
using StarForge.View;
using StarForge.World;

namespace StarForge.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed partial class HUDController : MonoBehaviour
    {
        public GameWorld world;
        public PlayerController player;
        public RTSCamera rig;
        public GameBootstrap bootstrap;

        const int CardSlots = 12;
        const int MinimapRes = 256;

        VisualElement root, hud, inspector, tooltip, alerts, commandCard;
        VisualElement singleInfo, multiGrid, queue, selectionPanel;
        Label oreLabel, supplyLabel, bearingLabel, clockLabel, perfLabel, intelLabel, oreRateLabel;
        Label unitName, unitStats, unitStatus, selectionHint;
        Label tooltipTitle, tooltipCost, tooltipBody;
        Label inspStrategy, inspReason, inspStats;
        Button inspectorButton;
        Image portrait;
        BarElement hpBar;
        // The queue row as last built: rebuilt only when what it shows changes, its bars moved
        // in place between (rebuilt every frame, a Foundry with five queued made ~5.8 KB of
        // garbage a frame and new elements to lay out).
        Unit queueFor;
        int queueResearch = -2;
        readonly List<UnitType> queueShown = new List<UnitType>(5);
        BarElement queueBar, researchBar;
        BarChartElement beliefChart, strategyChart, profileChart;
        MinimapElement minimap;
        OverlayElement screenOverlay;
        bool overlayHadBox;
        VisualElement mechStrip, mechStripDevice, commsFeed;
        int shownOrder = int.MinValue;   // the order whose device the strip shows (-1 none)
        Label mechStripTitle, mechStripState, mechStripText;
        BarElement mechHull, mechShield;
        /// <summary>The last places the Mech pointed at, drawn on the minimap for a while.</summary>
        readonly List<(Vector2 pos, float t, MechAdviceKind kind)> advicePings = new List<(Vector2, float, MechAdviceKind)>();
        // Where soldiers of the player's broke (the fight) and where they ran (the camp).
        readonly List<(Vector2 pos, float t)> desertPings = new List<(Vector2, float)>();
        /// <summary>Deserters on the minimap: the colour of an old flag of truce (white is the selection).</summary>
        static readonly Color DeserterColor = new Color(0.93f, 0.86f, 0.58f);

        void LateUpdate()
        {
            bool box = player != null && player.Dragging;
            if (box || overlayHadBox) screenOverlay.MarkDirtyRepaint();
            overlayHadBox = box;
        }

        void DrawScreenOverlay(Painter2D p, float w, float h)
        {
            if (player == null || !player.Dragging || root.panel == null) return;
            Vector2 a = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(player.DragStart.x, Screen.height - player.DragStart.y));
            Vector2 b = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(player.DragEnd.x, Screen.height - player.DragEnd.y));
            Vector2 min = Vector2.Min(a, b), max = Vector2.Max(a, b);
            Paint.Rect(p, min.x, min.y, max.x - min.x, max.y - min.y, new Color(0.31f, 0.82f, 1f, 0.08f));
            p.strokeColor = new Color(0.31f, 0.82f, 1f, 0.9f);
            p.lineWidth = 1.5f;
            p.BeginPath();
            p.MoveTo(min);
            p.LineTo(new Vector2(max.x, min.y));
            p.LineTo(max);
            p.LineTo(new Vector2(min.x, max.y));
            p.ClosePath();
            p.Stroke();
        }

        readonly Button[] cardButtons = new Button[CardSlots];
        readonly Image[] cardIcons = new Image[CardSlots];
        readonly Label[] cardHotkeys = new Label[CardSlots];
        readonly Label[] cardCosts = new Label[CardSlots];
        readonly Label[] cardGlyphs = new Label[CardSlots];
        Label cheatLabel;
        bool cheatShown, cheatDoom, cheatLit = true;
        readonly List<CardAction> cards = new List<CardAction>(CardSlots);
        int hoveredCard = -1;

        Texture2D minimapTex;
        Color32[] minimapBase, minimapPixels;
        float minimapT, cardT, inspT, perfT, underAttackT = -99f;
        float fpsSmooth = 60f;
        bool inspectorOpen, selectionDirty = true;
        readonly Vector3[] corners = new Vector3[4];

        static readonly string[] BeliefLabels = { "Rushing", "Macro", "Turtling", "Harassing", "Expanding", "Teching" };
        static readonly string[] ProfileLabels = { "Aggression", "Expansion", "Defensive", "Harassment", "Teching" };

        // ------------------------------------------------------------ setup
        void Awake()
        {
            if (world == null) world = FindAnyObjectByType<GameWorld>();
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (rig == null) rig = FindAnyObjectByType<RTSCamera>();
            if (bootstrap == null) bootstrap = FindAnyObjectByType<GameBootstrap>();

            root = GetComponent<UIDocument>().rootVisualElement;
            hud = root.Q("hud");
            inspector = root.Q("inspector");
            tooltip = root.Q("tooltip");
            alerts = root.Q("alerts");
            commandCard = root.Q("commandCard");
            singleInfo = root.Q("singleInfo");
            multiGrid = root.Q("multiGrid");
            queue = root.Q("queue");
            oreLabel = root.Q<Label>("oreLabel");
            supplyLabel = root.Q<Label>("supplyLabel");
            oreRateLabel = root.Q<Label>("oreRateLabel");
            selectionPanel = root.Q("selectionPanel");
            HoverTip(root.Q("oreResource"), 0);
            HoverTip(root.Q("supplyResource"), 1);
            bearingResource = root.Q("bearingResource");
            bearingLabel = root.Q<Label>("bearingLabel");
            HoverTip(bearingResource, 2);
            clockLabel = root.Q<Label>("clockLabel");
            perfLabel = root.Q<Label>("perfLabel");
            intelLabel = root.Q<Label>("intelLabel");
            unitName = root.Q<Label>("unitName");
            unitStats = root.Q<Label>("unitStats");
            unitStatus = root.Q<Label>("unitStatus");
            selectionHint = root.Q<Label>("selectionHint");
            tooltipTitle = root.Q<Label>("tooltipTitle");
            tooltipCost = root.Q<Label>("tooltipCost");
            tooltipBody = root.Q<Label>("tooltipBody");
            inspStrategy = root.Q<Label>("inspStrategy");
            inspReason = root.Q<Label>("inspReason");
            inspStats = root.Q<Label>("inspStats");
            portrait = root.Q<Image>("portrait");
            hpBar = root.Q<BarElement>("hpBar");
            beliefChart = root.Q<BarChartElement>("beliefChart");
            strategyChart = root.Q<BarChartElement>("strategyChart");
            profileChart = root.Q<BarChartElement>("profileChart");
            minimap = root.Q<MinimapElement>("minimap");
            screenOverlay = root.Q<OverlayElement>("screenOverlay");
            screenOverlay.DrawOverlay = DrawScreenOverlay;
            inspectorButton = root.Q<Button>("inspectorButton");
            mechStrip = root.Q("mechStrip");
            commsFeed = root.Q("commsFeed");
            mechStripTitle = root.Q<Label>("mechStripTitle");
            mechStripState = root.Q<Label>("mechStripState");
            mechStripText = root.Q<Label>("mechStripText");
            mechStripDevice = root.Q("mechStripDevice");
            mechHull = root.Q<BarElement>("mechHull");
            mechShield = root.Q<BarElement>("mechShield");
            cheatLabel = root.Q<Label>("cheatLabel");
            SetDisplay(cheatLabel, false);
            // The strip is a button of sorts: a click finds the Mech (or its bay).
            mechStrip.RegisterCallback<ClickEvent>(_ => FocusMech());

            BuildCommandCard();
            WireMinimap();
            root.Q<Button>("menuButton").clicked += () => bootstrap.TogglePause();
            inspectorButton.clicked += ToggleInspector;

            // The AI's internals are a developer tool, not part of the game: a player
            // learns the opponent by playing it (and from the Field manual's "The opponent").
            SetDisplay(inspectorButton, MatchSettings.debugAI);

            // The menus live in this document (StarForgeMenu.uxml, instanced by the HUD's).
            if (GetComponent<MenuController>() == null) gameObject.AddComponent<MenuController>();
            InitUX();
        }

        void OnEnable()
        {
            if (bootstrap != null)
            {
                bootstrap.StateChanged += OnStateChanged;
            }
            if (world != null) world.Event += OnWorldEvent;
            if (player != null)
            {
                player.SelectionChanged += MarkSelectionDirty;
                player.CardChanged += MarkSelectionDirty;
                player.MenuRequested += OnMenuRequested;
                player.InspectorToggled += ToggleInspector;
                player.PointerOverUI = PointerOverUI;
            }
            if (rig != null) rig.BlocksEdgeScroll = PointerOverUI;
        }

        void OnDisable()
        {
            if (bootstrap != null)
            {
                bootstrap.StateChanged -= OnStateChanged;
            }
            if (world != null) world.Event -= OnWorldEvent;
            if (player != null)
            {
                player.SelectionChanged -= MarkSelectionDirty;
                player.CardChanged -= MarkSelectionDirty;
                player.MenuRequested -= OnMenuRequested;
                player.InspectorToggled -= ToggleInspector;
            }
        }

        void Start()
        {
            CaptureMinimapBase();
            OnStateChanged(bootstrap != null ? bootstrap.State : MatchState.Menu);
        }

        void MarkSelectionDirty() => selectionDirty = true;

        /// <summary>True when the pointer is over an interactive HUD element.</summary>
        public bool PointerOverUI(Vector2 screen)
        {
            var panel = root?.panel;
            if (panel == null) return false;
            var p = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
            var picked = panel.Pick(p);
            return picked != null && picked != root && picked != hud;
        }

        // ------------------------------------------------------------ screens
        void OnStateChanged(MatchState s)
        {
            hud.style.display = s == MatchState.Playing || s == MatchState.Paused || s == MatchState.Ended
                ? DisplayStyle.Flex : DisplayStyle.None;
            if (s == MatchState.Playing)
            {
                intelLabel.text = IntelText();
                SetInspector(MatchSettings.debugAI && (MatchSettings.spectate || inspectorOpen));
            }
        }

        static void SetDisplay(VisualElement e, bool visible)
        {
            if (e != null) e.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void OnMenuRequested() => bootstrap.TogglePause();

        void ToggleInspector()
        {
            if (!MatchSettings.debugAI) return;
            inspectorOpen = !inspectorOpen;
            SetInspector(inspectorOpen || MatchSettings.spectate);
        }

        void SetInspector(bool open)
        {
            inspector.EnableInClassList("inspector--visible", open);
            inspectorButton.EnableInClassList("top-button--active", open);
        }

        string IntelText()
        {
            if (bootstrap?.AI == null) return "";
            string mode = MatchSettings.spectate ? "Spectating · " : "";
            if (!MatchSettings.debugAI) return $"{mode}Opponent: {bootstrap.AI.Difficulty}";
            int games = bootstrap.AI.Memory.games;
            string mem = !MatchSettings.aiMemory ? "memory off" : games == 0 ? "first meeting" : $"remembers {games} match{(games == 1 ? "" : "es")}";
            return $"{mode}Opponent: {bootstrap.AI.Difficulty} · {mem}";
        }

        // ------------------------------------------------------------ per frame
        void Update()
        {
            if (bootstrap == null || world == null) return;
            var state = bootstrap.State;
            if (state != MatchState.Menu) UpdateCheatLabel();
            if (state != MatchState.Playing && state != MatchState.Paused) return;
            float dt = Time.unscaledDeltaTime;

            var F = world.factions[player != null ? player.team : 0];
            // Written only when they change: rebuilt every frame these strings were garbage each frame.
            if (F.ore != shownOre) { shownOre = F.ore; oreLabel.text = F.ore.ToString(); }
            int cap = world.SupplyCap(player != null ? player.team : 0);
            if (F.supplyUsed != shownSupply || cap != shownCap)
            {
                shownSupply = F.supplyUsed; shownCap = cap;
                supplyLabel.text = $"{F.supplyUsed} / {cap}";
                supplyLabel.EnableInClassList("resource-value--warn", F.supplyUsed >= cap);
            }
            UpdateBearings(F);
            SampleOreRate(F.oreMined);
            int t = Mathf.FloorToInt(world.time);
            // Paused the time scale is 0: the clock keeps the speed the match resumes at.
            float speed = Time.timeScale > 0f ? Time.timeScale : bootstrap.Speed;
            if (t != shownClock || speed != shownSpeed)
            {
                shownClock = t; shownSpeed = speed;
                clockLabel.text = $"{t / 60}:{t % 60:00}" + (speed > 1.01f ? $"  x{speed:0.#}" : "");
            }

            fpsSmooth = Mathf.Lerp(fpsSmooth, 1f / Mathf.Max(1e-4f, dt), 0.05f);
            if ((perfT -= dt) <= 0f)
            {
                perfT = 0.5f;
                var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                perfLabel.text = $"{fpsSmooth:0} FPS · {(urp != null ? urp.renderScale : 1f) * 100f:0}%";
            }

            bool selectionChanged = selectionDirty;   // UpdateSelectionPanel clears it: the card would follow up to 0.2 s late
            UpdateSelectionPanel();
            UpdateMechStrip();
            UpdateUX(dt);
            UpdateMission(dt);
            if ((cardT -= dt) <= 0f || selectionChanged || selectionDirty) { cardT = 0.2f; RefreshCommandCard(); }
            if ((minimapT -= dt) <= 0f) { minimapT = 0.1f; UpdateMinimap(); }
            if (inspector.ClassListContains("inspector--visible") && (inspT -= dt) <= 0f) { inspT = 0.25f; UpdateInspector(); }
        }

        // ------------------------------------------------------------ selection
        /// <summary>What a soldier of ours has left to throw.</summary>
        string ArmsText(Unit s)
        {
            if (s.def.bodyRadius <= 0f || s.team != player.team) return "";
            string ammo = s.def.magazine > 1 ? (s.Reloading ? "  ·  RELOADING" : $"  ·  AMMO {s.rounds}/{s.def.magazine}") : "";
            return ammo + (s.flashes > 0 ? $"  ·  FRAG {s.frags}  ·  SMOKE {s.smokes}  ·  FLASH {s.flashes}" : $"  ·  FRAG {s.frags}  ·  SMOKE {s.smokes}");
        }

        void UpdateSelectionPanel()
        {
            var sel = player.Selection;
            bool single = sel.Count == 1;
            singleInfo.EnableInClassList("single-info--visible", single);
            multiGrid.EnableInClassList("multi-grid--visible", sel.Count > 1);
            selectionHint.style.display = sel.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if ((sel.Count == 0) != selectionEmpty)
            {
                selectionEmpty = sel.Count == 0;
                selectionPanel.EnableInClassList("selection-panel--empty", selectionEmpty);
            }

            if (selectionDirty)
            {
                selectionDirty = false;
                multiGrid.Clear();
                if (sel.Count > 1)
                {
                    int shown = Mathf.Min(sel.Count, 30);
                    for (int i = 0; i < shown; i++)
                    {
                        var u = sel[i];
                        var tile = new VisualElement();
                        tile.AddToClassList("unit-tile");
                        var icon = new Image { image = u.def.icon, pickingMode = PickingMode.Ignore };
                        icon.AddToClassList("unit-tile-icon");
                        var bar = new BarElement { pickingMode = PickingMode.Ignore };
                        bar.AddToClassList("unit-tile-bar");
                        tile.Add(icon);
                        tile.Add(bar);
                        tile.userData = u;
                        tile.RegisterCallback<ClickEvent>(_ => player.SelectOnly(u));
                        multiGrid.Add(tile);
                    }
                }
                if (single)
                {
                    var u = sel[0];
                    portrait.image = u.def.icon;
                }
            }

            if (sel.Count > 1)
            {
                foreach (var child in multiGrid.Children())
                {
                    if (!(child.userData is Unit u) || !Unit.Live(u)) continue;
                    var bar = child.Q<BarElement>();
                    float f = u.hp / u.MaxHp;
                    bar.Value = f;
                    bar.FillColor = HealthColor(f);
                }
            }
            if (!single) return;

            var s = sel[0];
            if (!Unit.Live(s)) return;
            var d = s.def;
            float hpFrac = d.neutral ? 1f : s.hp / s.MaxHp;
            hpBar.Value = hpFrac;
            hpBar.FillColor = HealthColor(hpFrac);
            // Text: the strings are built only when it is time (a handful a frame of garbage while anything stood selected).
            if (s != textFor || Time.unscaledTime >= textAt)
            {
                textFor = s;
                textAt = Time.unscaledTime + 0.2f;
                string owner = (s.team == 1 ? "  · ENEMY" : "") + (s.deserted ? "  · DESERTER" : "") + (s.wounded ? "  · WOUNDED" : "");
                string rank = s.rank > 0 ? "  " + new string('★', s.rank) : "";
                unitName.text = d.displayName + rank + owner;
                if (d.type == UnitType.Ore) unitStats.text = $"{s.oreLeft} ore remaining" + BearingText(s);
                else if (s.mech != null && s.mech.design != null)
                {
                    var core = s.mech;
                    string shieldText = core.HasShield ? $"  ·  SHIELD {Mathf.CeilToInt(core.shield)}" : "";
                    unitName.text = $"{core.design.callsign} · {core.design.className}" + owner;
                    unitStats.text = $"HULL {Mathf.CeilToInt(s.hp)}/{Mathf.CeilToInt(s.MaxHp)}{shieldText}  ·  ARMOUR {core.Armour * 100f:0}%  ·  KILLS {s.kills}";
                }
                else if (d.Armed)
                    unitStats.text = $"HP {Mathf.CeilToInt(s.hp)}/{Mathf.CeilToInt(s.MaxHp)}  ·  DMG {d.damage * (1f + 0.15f * s.rank):0}  ·  RANGE {d.range:0}  ·  KILLS {s.kills}" + ArmsText(s);
                else
                    unitStats.text = $"HP {Mathf.CeilToInt(s.hp)}/{Mathf.CeilToInt(s.MaxHp)}" + (d.supplyGive > 0 ? $"  ·  +{d.supplyGive} supply" : "");
                unitStatus.text = StatusText(s);
            }

            var F = s.team < 2 ? world.factions[s.team] : null;
            bool armory = s.Type == UnitType.Armory && s.researchLine >= 0 && s.team == player.team;
            bool sheet = s.sheetDrawing >= 0 && s.team == player.team;
            bool research = armory || sheet || s.Type == UnitType.MechBay && F != null && F.researching >= 0 && s.team == player.team;
            bool producing = s.team == player.team && s.queue.Count > 0;
            // An Armory's line is told from the bay's upgrade of the same number.
            int researchNow = !research ? -1 : sheet ? 200 + s.sheetDrawing : armory ? 100 + s.researchLine : F.researching;
            bool same = s == queueFor && researchNow == queueResearch && queueShown.Count == (producing ? s.queue.Count : 0);
            for (int i = 0; same && i < queueShown.Count; i++) same = queueShown[i] == s.queue[i];
            if (!same)
            {
                queueFor = s;
                queueResearch = researchNow;
                queueShown.Clear();
                if (producing) queueShown.AddRange(s.queue);
                queueBar = researchBar = null;
                queue.Clear();
                if (research)
                {
                    // One row beside the queue slots: the bar and what it is building.
                    var row = new VisualElement { pickingMode = PickingMode.Ignore };
                    row.style.flexDirection = FlexDirection.Row;
                    row.style.alignItems = Align.Center;
                    researchBar = new BarElement { Segmented = false, pickingMode = PickingMode.Ignore };
                    researchBar.style.width = 160;
                    researchBar.style.height = 8;
                    researchBar.style.marginRight = 8;
                    researchBar.FillColor = new Color(1f, 0.71f, 0.28f);
                    string what = sheet ? GameWorld.SheetOf((SurveySheet)s.sheetDrawing).name : armory ? GameWorld.ArmyUpgradeOf((ArmyUpgrade)s.researchLine).name : MechParts.Upgrade((MechUpgrade)F.researching).name;
                    var slot = new Label(what.ToUpperInvariant()) { pickingMode = PickingMode.Ignore };
                    slot.AddToClassList("comms-hint");
                    row.Add(researchBar);
                    row.Add(slot);
                    queue.Add(row);
                }
                if (producing)
                    for (int i = 0; i < s.queue.Count; i++)
                    {
                        var slot = new Image { image = Defs.Get(s.queue[i]).icon };
                        slot.AddToClassList("queue-slot");
                        if (i == 0)
                        {
                            slot.AddToClassList("queue-slot--active");
                            queueBar = new BarElement();
                            queueBar.AddToClassList("queue-progress");
                            queueBar.FillColor = new Color(0.31f, 0.82f, 1f);
                            slot.Add(queueBar);
                        }
                        queue.Add(slot);
                    }
            }
            if (researchBar != null)
                researchBar.Value = sheet ? 1f - Mathf.Clamp01(s.sheetLeft / Mathf.Max(0.01f, s.sheetTotal))
                                  : armory ? 1f - Mathf.Clamp01(s.researchLeft / Mathf.Max(0.01f, s.researchTotal))
                                           : 1f - Mathf.Clamp01(F.researchLeft / Mathf.Max(0.01f, F.researchTotal));
            if (queueBar != null) queueBar.Value = 1f - Mathf.Clamp01(s.queueTimer / Mathf.Max(0.01f, Defs.Get(s.queue[0]).buildTime));
        }

        static Color HealthColor(float f) =>
            f > 0.6f ? new Color(0.35f, 0.9f, 0.55f) : f > 0.3f ? new Color(1f, 0.75f, 0.28f) : new Color(1f, 0.35f, 0.3f);

        // The names scratched inside each soldier's iron (lore section 6; presentation only).
        readonly IronLedger iron = new IronLedger();
        public IronLedger Iron => iron;
        string ironStatus, ironLine, ironBoth;

        string StatusText(Unit u)
        {
            string status = StatusOf(u);
            // One soldier of ours selected: the card also reads the names in the iron.
            if (!IronLedger.Wears(u) || u.deserted || (player != null && u.team != player.team && !MatchSettings.spectate)) return status;
            string line = iron.Line(u, world);
            if (line == null) return status;
            // Joined once per change, not once a frame (the status texts are literals).
            if (!ReferenceEquals(status, ironStatus) || !ReferenceEquals(line, ironLine))
            {
                ironStatus = status;
                ironLine = line;
                ironBoth = status + "\n" + line;
            }
            return ironBoth;
        }

        string StatusOf(Unit u)
        {
            if (u.mech != null)
            {
                var core = u.mech;
                string loadout = core.design != null ? core.design.Loadout(core.Level(MechUpgrade.Hardpoint)) : "";
                // What an army has done to it shows (its hull bar is in sight anyway): a
                // battered Mech fires slower, theirs as well as yours.
                if (core.Battered > 0.01f) loadout = $"Battle-damaged: firing {100f * (1f - core.FireRate):0}% slower\n" + loadout;
                // The order's motto in the Old Language with its gloss (docs/lore/old-language.md section 9).
                string motto = core.design != null ? LoreText.Motto(core.design.order) : null;
                if (motto != null) loadout += "\n" + motto;
                if (u.team != player.team && !MatchSettings.spectate) return loadout;
                return (string.IsNullOrEmpty(core.intentText) ? "" : core.intentText + "\n") + loadout;
            }
            if (u.Type == UnitType.MechBay && u.Complete && u.team < 2)
            {
                var F = world.factions[u.team];
                string mechState = F.mechLost ? "Mech lost" : F.mechDropped ? "Mech in the field" : F.mechInbound ? "Mech inbound"
                                 : F.mechDropAt >= 0f ? $"Mech drop in {Clock(F.mechDropAt - world.time)}" : "";
                if (u.team != player.team && !MatchSettings.spectate) return mechState;
                if (F.researching >= 0)
                    mechState += $" · upgrading {MechParts.Upgrade((MechUpgrade)F.researching).name} · {F.researchLeft:0}s";
                return mechState;
            }
            if (u.def.building)
            {
                if (!u.Complete) return $"Under construction · {u.buildProgress * 100f:0}%";
                if (u.team != player.team && !MatchSettings.spectate) return "";   // what it makes is not ours to see
                if (u.queue.Count > 0) return $"Training {Defs.Get(u.queue[0]).displayName} · {u.queueTimer / world.TrainRate(u.team):0}s";
                if (u.sheetDrawing >= 0) return $"Drawing the {GameWorld.SheetOf((SurveySheet)u.sheetDrawing).name} · {u.sheetLeft:0}s";
                if (u.researchLine >= 0) return $"Researching {GameWorld.ArmyUpgradeOf((ArmyUpgrade)u.researchLine).name} · {u.researchLeft:0}s";
                if (u.Spared)
                {
                    int cots = 0, waiting = 0;
                    var lying = world.WoundedNow;
                    for (int i = 0; i < lying.Count; i++) { var w = lying[i]; if (w.hospital == u && w.woundStage == WoundStage.Mending) { if (w.bed >= 0) cots++; else waiting++; } }
                    return cots + waiting == 0 ? "No wounded" : $"Mending {cots}" + (waiting > 0 ? $" · {waiting} waiting" : "");
                }
                if (u.def.Armed) return u.target != null ? "Engaging" : "Watching";
                return "Idle";
            }
            if (u.def.neutral) return "";
            if (u.deserted) return u.fleeing ? "Deserting · running for the corner" : "Deserted · takes no orders";
            // Struck down (GameWorld.Wounds): plain to see on either side; how long he has, only his own side's.
            if (u.wounded)
                return u.woundStage == WoundStage.Mending ? (u.bed >= 0 ? "Wounded · in the surgeons' hands" : "Wounded · waiting for a cot")
                     : u.woundStage == WoundStage.Dragged ? "Wounded · being brought in"
                     : u.tendedBy >= 0 ? "Wounded · a lampwarden is with him"
                     : player != null && u.team != player.team && !MatchSettings.spectate ? "Wounded"
                     : u.woundStage == WoundStage.Crawling ? "Wounded · crawling for the hospital" : $"Wounded · bleeding · {Clock(u.bleedLeft)}";
            if (u.aiding != null && (player == null || u.team == player.team || MatchSettings.spectate))
                return u.dragging ? "Bringing a wounded man in" : "Going to a wounded man";
            // An enemy unit's order and load are the opponent's plan, not the player's to read
            // (as for their buildings and Mech above), unless spectating.
            if (player != null && u.team != player.team && !MatchSettings.spectate) return "";
            switch (u.order)
            {
                case Order.Harvest: return u.working ? "Mining" : "Heading to ore";
                case Order.Return: return world.NearestDropoff(u) == null ? $"Holding {u.carrying} ore · no Foundry" : $"Returning {u.carrying} ore";
                case Order.Survey: return u.working ? $"Reading the outcrop · {Mathf.CeilToInt(world.ReadTime - u.readFor)}s" : "Heading to an outcrop";
                case Order.Build: return u.working ? "Constructing" : "Moving to build site";
                case Order.Attack: return "Attacking";
                case Order.AttackMove: return u.target != null ? "Engaging" : "Attack-moving";
                case Order.Move: return "Moving";
                case Order.Hold: return "Holding position";
                default: return u.target != null ? "Engaging" : "Idle";
            }
        }

        // ------------------------------------------------------------ command card
        void BuildCommandCard()
        {
            for (int i = 0; i < CardSlots; i++)
            {
                int idx = i;
                var b = new Button();
                b.AddToClassList("card-button");
                var icon = new Image { pickingMode = PickingMode.Ignore };
                icon.AddToClassList("card-icon");
                var glyph = new Label { pickingMode = PickingMode.Ignore };
                glyph.AddToClassList("card-glyph");
                var hk = new Label { pickingMode = PickingMode.Ignore };
                hk.AddToClassList("card-hotkey");
                var cost = new Label { pickingMode = PickingMode.Ignore };
                cost.AddToClassList("card-cost");
                b.Add(icon); b.Add(glyph); b.Add(hk); b.Add(cost);
                b.clicked += () => { if (idx < cards.Count) player.Execute(cards[idx]); };
                b.RegisterCallback<PointerEnterEvent>(_ => { hoveredCard = idx; UpdateTooltip(); });
                b.RegisterCallback<PointerLeaveEvent>(_ => { if (hoveredCard == idx) hoveredCard = -1; UpdateTooltip(); });
                commandCard.Add(b);
                cardButtons[i] = b; cardIcons[i] = icon; cardHotkeys[i] = hk; cardCosts[i] = cost; cardGlyphs[i] = glyph;
            }
        }

        void RefreshCommandCard()
        {
            player.BuildCard(cards);
            if ((cards.Count == 0) != cardEmpty)
            {
                cardEmpty = cards.Count == 0;
                commandCard.EnableInClassList("command-card--empty", cardEmpty);
            }
            for (int i = 0; i < CardSlots; i++)
            {
                bool has = i < cards.Count;
                var b = cardButtons[i];
                b.EnableInClassList("card-button--empty", !has);
                b.SetEnabled(has);
                if (!has) continue;
                var c = cards[i];
                b.EnableInClassList("card-button--disabled", !c.enabled);
                cardIcons[i].image = c.icon;
                cardGlyphs[i].text = c.icon == null ? (c.glyph ?? "") : "";
                cardHotkeys[i].text = c.hotkey == '\0' ? "" : c.hotkey.ToString();
                cardCosts[i].text = c.caption ?? (c.cost > 0 ? c.cost.ToString() : "");
            }
            UpdateTooltip();
        }

        void UpdateTooltip()
        {
            bool card = hoveredCard >= 0 && hoveredCard < cards.Count;
            bool resource = !card && hoveredResource >= 0 && world != null;
            tooltip.EnableInClassList("tooltip--visible", card || resource);
            tooltip.EnableInClassList("tooltip--top", resource);
            if (resource) { ResourceTooltip(); return; }
            tipResource = -1;   // a card writes the labels: the next resource hover rewrites them
            if (!card) return;
            var c = cards[hoveredCard];
            tooltipTitle.text = c.hotkey != '\0' ? $"{c.title}  [{c.hotkey}]" : c.title;
            var sb = new StringBuilder();
            if (c.cost > 0) sb.Append($"{c.cost} ore");
            if (c.supply > 0) sb.Append($"   {c.supply} supply");
            if (c.time > 0f) sb.Append($"   {c.time:0}s");
            if (c.kind == CardKind.Build && !string.IsNullOrEmpty(c.glyph)) sb.Append(c.glyph);
            tooltipCost.text = sb.ToString();
            tooltipBody.text = c.body ?? "";
        }

        // ------------------------------------------------------------ resources
        // Ore a minute: Faction.oreMined (what reached a Foundry) read once a second of match
        // time into a ring and set against its oldest reading, a minute back once it is full.
        const int RateSamples = 61;
        readonly int[] oreSampled = new int[RateSamples];
        readonly float[] oreSampledAt = new float[RateSamples];
        int oreSampleHead = -1, oreSampleCount;
        float nextOreSample;
        int shownRate = int.MinValue;   // as shown; -1 until 10 s are sampled
        int hoveredResource = -1;       // 0 ore, 1 supply, 2 bearings
        int tipResource = -1, tipA, tipB;
        bool selectionEmpty, cardEmpty;

        void HoverTip(VisualElement e, int which)
        {
            e.RegisterCallback<PointerEnterEvent>(_ => { hoveredResource = which; UpdateTooltip(); });
            e.RegisterCallback<PointerLeaveEvent>(_ => { if (hoveredResource == which) hoveredResource = -1; UpdateTooltip(); });
        }

        void SampleOreRate(int mined)
        {
            float t = world.time;
            if (oreSampleCount > 0 && t < oreSampledAt[oreSampleHead]) { oreSampleCount = 0; nextOreSample = 0f; }   // time went back: a new match
            if (t < nextOreSample) return;
            nextOreSample = t + 1f;
            oreSampleHead = (oreSampleHead + 1) % RateSamples;
            oreSampled[oreSampleHead] = mined;
            oreSampledAt[oreSampleHead] = t;
            if (oreSampleCount < RateSamples) oreSampleCount++;
            int oldest = (oreSampleHead - oreSampleCount + 1 + RateSamples) % RateSamples;
            float span = t - oreSampledAt[oldest];
            int rate = span < 10f ? -1 : Mathf.RoundToInt((mined - oreSampled[oldest]) * 60f / span);
            if (rate == shownRate) return;
            shownRate = rate;
            oreRateLabel.text = rate < 0 ? "" : $"+{rate}/min";   // a string only when it changes
        }

        /// <summary>The hovered resource explains itself; rewritten only when what it says changes.</summary>
        void ResourceTooltip()
        {
            int team = player != null ? player.team : 0;
            var F = world.factions[team];
            if (hoveredResource == 2) { BearingTooltip(F); return; }
            int a = hoveredResource == 0 ? shownRate : F.supplyUsed;
            int b = hoveredResource == 0 ? 0 : world.SupplyCap(team);
            if (hoveredResource == tipResource && a == tipA && b == tipB) return;
            tipResource = hoveredResource; tipA = a; tipB = b;
            if (hoveredResource == 0)
            {
                tooltipTitle.text = "Ore";
                tooltipCost.text = a < 0 ? "" : $"+{a} a minute";
                tooltipBody.text = "Diggers, Haulers and Prospectors mine it and carry it to a Foundry. Everything you build or train is paid in ore.";
                return;
            }
            var foundry = Defs.Get(UnitType.Foundry);
            var bunk = Defs.Get(UnitType.Bunkhouse);
            tooltipTitle.text = "Supply";
            tooltipCost.text = $"{a} used of {b}";
            tooltipBody.text = $"Units you train take supply. Each {foundry.displayName} gives {foundry.supplyGive} and each " +
                               $"{bunk.displayName} {bunk.supplyGive}, up to {GameWorld.MaxSupply}.";
        }

        // ------------------------------------------------------------ alerts
        void OnWorldEvent(GameEvent e)
        {
            iron.Note(e, world);   // deaths and new soldiers, either side: whose iron goes where
            int me = player != null ? player.team : 0;
            switch (e.kind)
            {
                case GameEventKind.UnderAttack when e.team == me:
                    UnderAttack(e);
                    break;
                // Headings in the world's names (the guild raises structures, the High Watch brings the
                // Mech, squads report on the field net); the text stays the game's plain voice.
                case GameEventKind.StructureComplete when e.team == me:
                    Dispatch("THE GUILD", $"{Defs.Get(e.type).displayName} complete", "alert--good", 2.6f, PlaceOf(e));
                    if (e.type == UnitType.MechBay) Dispatch("HIGH WATCH", $"Mech drop in {Clock(GameWorld.MechDropDelay)}", "alert--good", 2.6f);
                    break;
                case GameEventKind.Promoted when e.team == me:
                    Dispatch("FIELD NET", $"{Defs.Get(e.type).displayName} promoted to rank {e.scale:0}", "alert--good", 2.6f, PlaceOf(e));
                    break;
                case GameEventKind.Refused when e.team == me:
                    Dispatch(null, e.text, "alert--refused", 2.6f);
                    break;
                case GameEventKind.Reckoning when e.team == me:
                    Dispatch("THE FALLOW OATH", "You cheated. The animals have come for you.", "alert--warn", 10f);
                    break;
                case GameEventKind.Why when e.team == me:
                    // The guild is not on the iron's net: its refusal comes under its own heading.
                    Dispatch(e.scale == (float)WhyCause.PlanUnderGun ? "THE GUILD" : Net(PlaceOf(e)), e.text, "alert--refused", 3f, PlaceOf(e));
                    break;
                case GameEventKind.Notice when e.team == me:
                    Dispatch(null, e.text, "alert--good", 2.6f);
                    break;
                case GameEventKind.Mended when e.team == me:
                    Dispatch("THE GUILD", $"{Defs.Get(e.type).displayName} mended, back on his feet", "alert--good", 2.6f, PlaceOf(e));
                    break;
                case GameEventKind.CelebrantFell when e.team == me:
                    Dispatch(Net(PlaceOf(e)), "A Lamp has fallen", "alert--warn", 3f, PlaceOf(e));
                    break;
                case GameEventKind.StructureIgnited when e.team == me:
                    Dispatch(Net(PlaceOf(e)), $"{Defs.Get(e.type).displayName} is on fire", "alert--warn", 2.6f, PlaceOf(e));
                    break;
                case GameEventKind.Death when e.team == me && e.unit != null && e.unit.def.building:
                    Dispatch(Net(PlaceOf(e)), $"{Defs.Get(e.type).displayName} destroyed", "alert--warn", 2.6f, PlaceOf(e));
                    if (e.type == UnitType.MechBay && !world.factions[me].mechDropped)
                        Dispatch("HIGH WATCH", world.factions[me].bayPlaced || world.factions[me].bayLost ? "The Mech will not come now"
                              : "Its Digger never started on it -- the Mech Bay may be placed again", "alert--warn", 2.6f);
                    break;
                case GameEventKind.Death when e.type == UnitType.Mech:
                    if (e.team == me) Dispatch(OrderHead(me), "Your Mech has fallen", "alert--warn", 2.6f, PlaceOf(e));
                    else if (e.unit != null && (e.unit.visibleToPlayer || MatchSettings.spectate)) Dispatch("FIELD NET", "Enemy Mech has fallen", "alert--good", 2.6f, PlaceOf(e));
                    break;
                case GameEventKind.MechInbound when e.team == me:
                    Dispatch("HIGH WATCH", "Mech inbound -- landing beside the Mech Bay", "alert--good", 2.6f, PlaceOf(e));
                    break;
                case GameEventKind.MechLanded when e.team != me && e.unit != null && (e.unit.visibleToPlayer || world.Explored(me, new Vector2(e.pos.x, e.pos.z))):
                    Dispatch(Net(PlaceOf(e)), "Enemy Mech has landed", "alert--warn", 2.6f, PlaceOf(e));
                    break;
                case GameEventKind.UpgradeComplete when e.team == me:
                    Dispatch("THE GANTRY", e.text, "alert--good", 2.6f);
                    break;
                case GameEventKind.ArmyUpgradeComplete when e.team == me:
                    Dispatch("ARMORY", e.text, "alert--good", 2.6f);
                    break;
                case GameEventKind.SheetDrawn when e.team == me:
                    Dispatch("THE SURVEY POST", e.text, "alert--good", 2.6f);
                    break;
                case GameEventKind.Desertion:
                    if (e.team == me)
                    {
                        // Long on screen: it does not happen often, and it costs the player units.
                        Dispatch("FIELD NET · GONE QUIET", $"{e.text} deserting -- running for the {Corner(e.end)} corner", "alert--warn", 8f, new Vector2(e.pos.x, e.pos.z));
                        LostContactLines++;   // the UX round's field-net line is the "gone quiet" report (lore section 6)
                        desertPings.Add((new Vector2(e.pos.x, e.pos.z), Time.unscaledTime));
                        desertPings.Add((new Vector2(e.end.x, e.end.z), Time.unscaledTime));
                    }
                    else if (MatchSettings.spectate || world.Visible(me, new Vector2(e.pos.x, e.pos.z)))
                        Dispatch("FIELD NET", "Enemy soldiers are deserting", "alert--good", 5f, new Vector2(e.pos.x, e.pos.z));
                    break;
                case GameEventKind.MechAdvice when e.team == me:
                    Comms(e);
                    break;
                case GameEventKind.SquadReport when e.team == me:
                    SquadLine(e);
                    break;
                case GameEventKind.Quenching:
                    NightLine(e);
                    break;
            }
        }

        void Reading(LoreText.Reading r) => Dispatch("THE READINGS · " + r.book, r.text, "alert--good", 10f);

        /// <summary>A night map's news (World/GameWorld.Night): vespers as an alert; in a Quenching the rule
        /// in the game's own voice and a picket's report in the comms (who, where, what), and lauds the same.</summary>
        void NightLine(GameEvent e)
        {
            if (e.index == 0) { Alert("Vespers: night falls over the field", "alert--good", 5f); return; }
            if (e.index == 1) Alert($"The Night of the Quenching: nobody fires until lauds ({Clock(e.scale)})", "alert--good", 9f);
            if (e.index == 3) Alert("The Great Liturgy: the Taking of the Light", "alert--good", 7f);
            // The Readings (docs/lore/the-three-books.md), in the game's own voice under the book's name:
            // the hearth saying belongs to the Quenching alone; a Liturgy quotes one line chosen by the map.
            if (e.index == 1) Reading(LoreText.QuenchingReading);
            if (e.index == 3 && world != null && world.Map != null)
                Reading(LoreText.LiturgyReadings[(int)(StarForge.World.NightRules.Hash(world.Map.seed ^ 0x3B00C5u)
                                                       % (uint)LoreText.LiturgyReadings.Length)]);
            if (string.IsNullOrEmpty(e.text)) return;
            var line = new VisualElement();
            line.AddToClassList("comms-line");
            line.AddToClassList("comms-line--status");
            line.AddToClassList("comms-line--new");
            var head = new VisualElement { pickingMode = PickingMode.Ignore };
            head.AddToClassList("comms-head");
            var who = new Label((e.who ?? "Picket").ToUpperInvariant()) { pickingMode = PickingMode.Ignore };
            who.AddToClassList("comms-who");
            head.Add(who);
            var tag = new Label("REPORT") { pickingMode = PickingMode.Ignore };
            tag.AddToClassList("comms-tag");
            tag.AddToClassList("comms-tag--status");
            head.Add(tag);
            var text = new Label(e.text) { pickingMode = PickingMode.Ignore };
            text.AddToClassList("comms-text");
            line.Add(head);
            line.Add(text);
            Vector2 at = new Vector2(e.pos.x, e.pos.z);
            line.RegisterCallback<ClickEvent>(_ => rig.CenterOn(at));
            while (commsFeed.childCount >= 3)
            {
                VisualElement drop = null;
                foreach (var c in commsFeed.Children())
                    if (c.ClassListContains("comms-line--flair")) { drop = c; break; }
                (drop ?? commsFeed[0]).RemoveFromHierarchy();
            }
            commsFeed.Add(line);
            line.schedule.Execute(() => line.RemoveFromClassList("comms-line--new")).StartingIn(30);
            line.schedule.Execute(() => line.AddToClassList("comms-line--fading")).StartingIn(14000);
            line.schedule.Execute(() => line.RemoveFromHierarchy()).StartingIn(14450);
        }

        /// <summary>For trials: field-net "gone quiet" lines about deserters of ours (the UX round's Dispatch).</summary>
        public static int LostContactLines;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetLostContactLines() => LostContactLines = 0;   // read as a difference (NightTrials)

        static string Clock(float seconds)
        {
            int t = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return $"{t / 60}:{t % 60:00}";
        }

        // ------------------------------------------------------------ the Mech
        /// <summary>A line from the Mech: who, what, and (a click) where.</summary>
        void Comms(GameEvent e)
        {
            // Suggestions (attack, defend, pull back) carry a tag and the hint, warnings and
            // reports a tag; flavour (Morale) comes quieter -- quoted, muted, untagged, sooner
            // gone -- and never pushes a call off the feed. A repeat only refreshes its ping.
            bool flair = e.advice == MechAdviceKind.Morale;
            if (e.repeat)
            {
                AdvicePing(new Vector2(e.pos.x, e.pos.z), e.advice, refresh: true);
                return;
            }
            var F = world.factions[e.team];
            string who = F.design != null ? $"{F.design.callsign} · {F.design.pilot}".ToUpperInvariant() : "MECH";
            string kind = e.advice switch
            {
                MechAdviceKind.Attack => "attack", MechAdviceKind.Defend => "defend", MechAdviceKind.Regroup => "regroup",
                MechAdviceKind.Warning => "warning", MechAdviceKind.Morale => "morale", _ => "status"
            };
            string tag = e.advice switch
            {
                MechAdviceKind.Attack => "SUGGESTION · ATTACK", MechAdviceKind.Defend => "SUGGESTION · DEFEND",
                MechAdviceKind.Regroup => "SUGGESTION · PULL BACK", MechAdviceKind.Warning => "WARNING",
                MechAdviceKind.Status => "REPORT", _ => null
            };
            var line = new VisualElement();
            line.AddToClassList("comms-line");
            line.AddToClassList("comms-line--" + kind);
            if (flair) line.AddToClassList("comms-line--flair");
            line.AddToClassList("comms-line--new");
            var head = new VisualElement { pickingMode = PickingMode.Ignore };
            head.AddToClassList("comms-head");
            var l1 = new Label(who) { pickingMode = PickingMode.Ignore };
            l1.AddToClassList("comms-who");
            head.Add(l1);
            if (tag != null)
            {
                var t = new Label(tag) { pickingMode = PickingMode.Ignore };
                t.AddToClassList("comms-tag");
                t.AddToClassList("comms-tag--" + kind);
                head.Add(t);
            }
            var l2 = new Label(e.text) { pickingMode = PickingMode.Ignore };
            l2.AddToClassList("comms-text");
            line.Add(head);
            line.Add(l2);
            bool placed = e.advice == MechAdviceKind.Attack || e.advice == MechAdviceKind.Defend ||
                          e.advice == MechAdviceKind.Regroup || e.advice == MechAdviceKind.Warning;
            Vector2 at = new Vector2(e.pos.x, e.pos.z);
            if (placed)
            {
                var hint = new Label("Click to look · you decide whether to act") { pickingMode = PickingMode.Ignore };
                hint.AddToClassList("comms-hint");
                line.Add(hint);
                AdvicePing(at, e.advice);
            }
            line.RegisterCallback<ClickEvent>(_ => rig.CenterOn(at));
            // Make room: flavour goes first, and flavour never pushes a call off.
            while (commsFeed.childCount >= 3)
            {
                VisualElement drop = null;
                foreach (var c in commsFeed.Children())
                    if (c.ClassListContains("comms-line--flair")) { drop = c; break; }
                if (drop == null && flair) return;
                (drop ?? commsFeed[0]).RemoveFromHierarchy();
            }
            commsFeed.Add(line);
            line.schedule.Execute(() => line.RemoveFromClassList("comms-line--new")).StartingIn(30);
            float life = flair ? 9000 : e.advice == MechAdviceKind.Status ? 11000 : 16000;
            line.schedule.Execute(() => line.AddToClassList("comms-line--fading")).StartingIn((long)life);
            line.schedule.Execute(() => line.RemoveFromHierarchy()).StartingIn((long)life + 450);
        }

        /// <summary>A squad's report: text only. A click looks at them and selects them; what to do is the player's.</summary>
        void SquadLine(GameEvent e)
        {
            bool air = e.index == (int)SquadReportKind.NeedAir;
            var line = new VisualElement();
            line.AddToClassList("comms-line");
            line.AddToClassList("comms-line--" + (air ? "warning" : "regroup"));
            line.AddToClassList("comms-line--new");
            var head = new VisualElement { pickingMode = PickingMode.Ignore };
            head.AddToClassList("comms-head");
            var who = new Label((e.who ?? "Squad").ToUpperInvariant()) { pickingMode = PickingMode.Ignore };
            who.AddToClassList("comms-who");
            head.Add(who);
            var tag = new Label(air ? "NEED AIR SUPPORT" : "FALL BACK?") { pickingMode = PickingMode.Ignore };
            tag.AddToClassList("comms-tag");
            tag.AddToClassList("comms-tag--" + (air ? "warning" : "regroup"));
            head.Add(tag);
            var text = new Label(e.text) { pickingMode = PickingMode.Ignore };
            text.AddToClassList("comms-text");
            line.Add(head);
            line.Add(text);
            var hint = new Label("Point here to find them · click to look and select") { pickingMode = PickingMode.Ignore };
            hint.AddToClassList("comms-hint");
            line.Add(hint);
            Vector2 at = new Vector2(e.pos.x, e.pos.z);
            AdvicePing(at, air ? MechAdviceKind.Warning : MechAdviceKind.Regroup);
            var men = e.men;
            line.RegisterCallback<ClickEvent>(_ =>
            {
                rig.CenterOn(at);
                if (player != null && men != null) player.SelectUnits(men);
            });
            // Pointed at, they are ringed where they stand, and the map shows where that is.
            line.RegisterCallback<PointerEnterEvent>(_ =>
            {
                ringingLine = line;
                if (player != null) player.HighlightUnits(men);
                AdvicePing(at, air ? MechAdviceKind.Warning : MechAdviceKind.Regroup, true);
            });
            // Only the line that rang them clears them: an older line dropped while another is pointed at must not.
            line.RegisterCallback<PointerLeaveEvent>(_ => StopRinging(line));
            line.RegisterCallback<DetachFromPanelEvent>(_ => StopRinging(line));
            while (commsFeed.childCount >= 3)
            {
                VisualElement drop = null;
                foreach (var c in commsFeed.Children())
                    if (c.ClassListContains("comms-line--flair")) { drop = c; break; }
                (drop ?? commsFeed[0]).RemoveFromHierarchy();
            }
            commsFeed.Add(line);
            line.schedule.Execute(() => line.RemoveFromClassList("comms-line--new")).StartingIn(30);
            line.schedule.Execute(() => line.AddToClassList("comms-line--fading")).StartingIn(16000);
            line.schedule.Execute(() => line.RemoveFromHierarchy()).StartingIn(16450);
        }

        VisualElement ringingLine;

        void StopRinging(VisualElement line)
        {
            if (ringingLine != line) return;
            ringingLine = null;
            if (player != null) player.Highlighted.Clear();
        }

        void AdvicePing(Vector2 at, MechAdviceKind kind, bool refresh = false)
        {
            if (kind != MechAdviceKind.Attack && kind != MechAdviceKind.Defend &&
                kind != MechAdviceKind.Regroup && kind != MechAdviceKind.Warning) return;
            if (refresh)
                for (int i = advicePings.Count - 1; i >= 0; i--)
                    if (advicePings[i].kind == kind && (advicePings[i].pos - at).sqrMagnitude < 50f * 50f)
                    {
                        advicePings[i] = (at, Time.unscaledTime, kind);
                        return;
                    }
            if (!refresh) RememberPlace(at);
            advicePings.Add((at, Time.unscaledTime, kind));
            if (advicePings.Count > 4) advicePings.RemoveAt(0);
        }

        // UpdateMechStrip's strings, rebuilt only when what they show changes (building them each frame was garbage).
        MechDesign stripDesign;
        bool stripChosen;
        string stripCallsign, stripClass, stripName, stripHullText = "", stripBayText = "", stripCountText = "", stripDropText = "", stripPilot;
        int stripHullPct = -1, stripBayPct = -1, stripCountKey = -1;

        void UpdateMechStrip()
        {
            int me = player != null ? player.team : 0;
            var F = world.factions[me];
            bool show = F.bayPlaced || F.mechDropped;
            mechStrip.EnableInClassList("mech-strip--visible", show);
            if (!show) return;
            var d = F.design;
            // The knight's order beside the name: the device of its standard, touched only when it changes.
            int order = d != null ? OrderStandards.IndexOf(d.order) : -1;
            if (order != shownOrder && mechStripDevice != null)
            {
                shownOrder = order;
                var device = OrderStandards.Icon(order);
                mechStripDevice.style.backgroundImage = device != null ? new StyleBackground(device) : new StyleBackground(StyleKeyword.None);
                mechStripDevice.EnableInClassList("mech-strip-device--shown", device != null);
            }
            var m = world.MechOf(me);
            // The title is rebuilt only when its inputs change (Replace/ToUpperInvariant/interpolation are per-frame garbage).
            if (stripName == null || !ReferenceEquals(d, stripDesign) || F.designChosen != stripChosen || !string.Equals(d?.callsign, stripCallsign) || !string.Equals(d?.className, stripClass))
            {
                stripName = d == null ? "MECH" : F.designChosen ? $"{d.callsign} · {d.className.Replace("-class", "")}".ToUpperInvariant() : $"{d.callsign} · loadout picked at the drop".ToUpperInvariant();
                stripDesign = d; stripChosen = F.designChosen; stripCallsign = d?.callsign; stripClass = d?.className;   // after the build: a throw is retried, as before
            }
            mechStripTitle.text = stripName;
            if (m != null && m.mech.Landed)
            {
                var core = m.mech;
                float f = m.hp / Mathf.Max(1f, m.MaxHp);
                mechHull.style.display = DisplayStyle.Flex;
                mechHull.Value = f;
                mechHull.FillColor = HealthColor(f);
                mechShield.style.display = core.HasShield ? DisplayStyle.Flex : DisplayStyle.None;
                mechShield.Value = core.ShieldMax > 0f ? core.shield / core.ShieldMax : 0f;
                mechShield.FillColor = new Color(0.45f, 0.8f, 1f);
                int pct = Mathf.FloorToInt(f * 100f + 0.5f);   // the shown percent (half up); a mending or nanite-repaired hull moves every frame
                if (pct != stripHullPct) { stripHullPct = pct; stripHullText = pct + "% hull"; }
                mechStripState.text = stripHullText;
                mechStripText.text = core.intentText;
                return;
            }
            mechHull.style.display = DisplayStyle.None;
            mechShield.style.display = DisplayStyle.None;
            var bay = world.BayOf(me);
            if (F.mechLost)
            {
                mechStripState.text = "lost";
                mechStripText.text = F.mechDropped ? "Your Mech has fallen. It cannot be replaced. <i>Lighttheinto gangen</i> — gone into the light." : "The Mech Bay fell before the Mech could land.";
            }
            else if (m != null) { mechStripState.text = "inbound"; mechStripText.text = "Coming down beside the Mech Bay"; }
            else if (bay != null && !bay.Complete)
            {
                int bp = Mathf.RoundToInt(bay.buildProgress * 100f);
                if (bp != stripBayPct) { stripBayPct = bp; stripBayText = "bay " + bp + "%"; }
                mechStripState.text = stripBayText; mechStripText.text = "Raising the Mech Bay";
            }
            else if (F.mechDropAt >= 0f)
            {
                int ct = Mathf.Max(0, Mathf.CeilToInt(F.mechDropAt - world.time));
                if (ct != stripCountKey) { stripCountKey = ct; stripCountText = Clock(F.mechDropAt - world.time); }
                string pilot = d != null ? d.pilot : "The Mech";
                if (!string.Equals(pilot, stripPilot)) { stripPilot = pilot; stripDropText = $"{pilot} drops when the count reaches zero"; }
                mechStripState.text = stripCountText; mechStripText.text = stripDropText;
            }
            else { mechStripState.text = ""; mechStripText.text = ""; }
        }

        void FocusMech()
        {
            int me = player != null ? player.team : 0;
            var m = world.MechOf(me);
            var target = m != null ? m : world.BayOf(me);
            if (target == null) return;
            rig.CenterOn(target.pos);
            player.SelectOnly(target);
        }

        /// <summary>Which corner of the map a point is in, as the minimap shows it (north up).</summary>
        string Corner(Vector3 p)
        {
            float h = world.MapSize * 0.5f;
            return (p.z >= h ? "north" : "south") + "-" + (p.x >= h ? "east" : "west");
        }

        int shownOre = int.MinValue, shownSupply = int.MinValue, shownCap = int.MinValue, shownClock = int.MinValue;
        // The selected unit's text lines: rewritten for another unit at once, else five times a second.
        Unit textFor;
        float textAt;
        float shownSpeed = float.NaN;

        /// <summary>A dispatch with no heading or place (HUDController.UX's Dispatch). The same message
        /// repeating (a supply block, say) refreshes the one already up instead of stacking copies.</summary>
        void Alert(string text, string cls, float seconds = 2.6f) => Dispatch(null, text, cls, seconds);

        // ------------------------------------------------------------ minimap
        void WireMinimap()
        {
            minimap.DrawOverlay = DrawMinimapOverlay;
            minimap.RegisterCallback<PointerDownEvent>(OnMinimapPointer);
            minimap.RegisterCallback<PointerMoveEvent>(e => { if ((e.pressedButtons & 1) != 0) MinimapJump(e.localPosition); });
        }

        void OnMinimapPointer(PointerDownEvent e)
        {
            if (e.button == 0) MinimapJump(e.localPosition);
            else if (e.button == 1) player.MinimapCommand(MinimapToWorld(e.localPosition));
        }

        Vector2 MinimapToWorld(Vector2 local)
        {
            var r = minimap.contentRect;
            float s = world.MapSize;
            return new Vector2(Mathf.Clamp01(local.x / r.width) * s, (1f - Mathf.Clamp01(local.y / r.height)) * s);
        }

        void MinimapJump(Vector2 local) => rig.CenterOn(MinimapToWorld(local));

        /// <summary>Renders the map once, top-down, before any unit exists.</summary>
        void CaptureMinimapBase()
        {
            float size = world.MapSize;
            var go = new GameObject("MinimapCapture");
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = size * 0.5f;
            cam.transform.SetPositionAndRotation(new Vector3(size * 0.5f, 300f, size * 0.5f), Quaternion.Euler(90f, 0f, 0f));
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 600f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.03f, 0.05f);
            cam.enabled = false;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            var rt = RenderTexture.GetTemporary(MinimapRes, MinimapRes, 24, RenderTextureFormat.ARGB32);
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            var req = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req);
            else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
            RenderSettings.fog = fog;

            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            minimapTex = new Texture2D(MinimapRes, MinimapRes, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            minimapTex.ReadPixels(new Rect(0, 0, MinimapRes, MinimapRes), 0, 0);
            minimapTex.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            Destroy(go);

            minimapBase = minimapTex.GetPixels32();
            minimapPixels = new Color32[minimapBase.Length];
            minimap.Texture = minimapTex;
        }

        float fogCompositeT;

        void UpdateMinimap()
        {
            if (minimapTex == null) return;
            // Fog composite at a lower rate than the unit overlay.
            if ((fogCompositeT -= 0.1f) <= 0f)
            {
                fogCompositeT = 0.3f;
                int team = player != null ? player.team : 0;
                float cellPerPx = (float)world.VIS / MinimapRes;
                for (int y = 0; y < MinimapRes; y++)
                {
                    int cz = Mathf.Min(world.VIS - 1, (int)(y * cellPerPx));
                    for (int x = 0; x < MinimapRes; x++)
                    {
                        int cx = Mathf.Min(world.VIS - 1, (int)(x * cellPerPx));
                        float k = MatchSettings.spectate ? 1f
                                : world.VisibleCell(team, cx, cz) != 0 ? 1f
                                : world.ExploredCell(team, cx, cz) != 0 ? 0.45f : 0.1f;
                        var c = minimapBase[y * MinimapRes + x];
                        minimapPixels[y * MinimapRes + x] = new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), 255);
                    }
                }
                minimapTex.SetPixels32(minimapPixels);
                minimapTex.Apply(false);
            }
            minimap.RepaintOverlay();
        }

        void DrawMinimapOverlay(Painter2D p, float w, float h)
        {
            if (world == null || !world.running) return;
            float s = world.MapSize;
            Vector2 ToUI(Vector2 wp) => new Vector2(wp.x / s * w, (1f - wp.y / s) * h);
            var blue = Wings.Pick(Wings.Map, 0, Wings.Map[Wings.Blue]);   // the player's wing, then the one across
            var red = Wings.Pick(Wings.Map, 1, Wings.Map[Wings.Red]);
            var ore = new Color(0.6f, 0.95f, 1f, 0.8f);

            foreach (var u in world.units)
            {
                if (u == null || u.dying || u.def.type == UnitType.Boulder) continue;
                if (u.team == 1 && !MatchSettings.spectate && !u.visibleToPlayer && !(u.def.building && u.everSeenByPlayer)) continue;
                var c = ToUI(u.pos);
                float r = u.def.building ? 3.6f : (u.def.neutral ? 1.3f : 1.8f);
                var col = u.team == 0 ? blue : u.team == 1 ? red : ore;
                if (u.deserted) col = DeserterColor;
                if (player.Selection.Contains(u)) col = Color.white;
                if (u.mech != null)
                {
                    // A Mech is a diamond with a bright edge: the one thing on the map to find at a glance.
                    float k = 5.5f;
                    p.fillColor = col;
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(0f, -k)); p.LineTo(c + new Vector2(k, 0f)); p.LineTo(c + new Vector2(0f, k)); p.LineTo(c + new Vector2(-k, 0f));
                    p.ClosePath();
                    p.Fill();
                    p.strokeColor = new Color(1f, 0.85f, 0.45f);
                    p.lineWidth = 1.5f;
                    p.Stroke();
                    continue;
                }
                Paint.Rect(p, c.x - r, c.y - r, r * 2f, r * 2f, col);
            }
            // The animals coming for a cheater, fog or no fog: there is nothing left to hide.
            foreach (var a in world.avengers)
            {
                var c = ToUI(a.pos);
                Paint.Rect(p, c.x - 1.6f, c.y - 1.6f, 3.2f, 3.2f, new Color(1f, 0.1f, 0.1f));
            }

            // Where the Mech last pointed: a slow amber pulse for half a minute.
            for (int i = advicePings.Count - 1; i >= 0; i--)
            {
                var (at, born, kind) = advicePings[i];
                float age = Time.unscaledTime - born;
                if (age > 30f) { advicePings.RemoveAt(i); continue; }
                var c = ToUI(at);
                float k = (age % 1.6f) / 1.6f;
                Color pc = kind == MechAdviceKind.Attack || kind == MechAdviceKind.Warning ? new Color(1f, 0.4f, 0.3f) : new Color(1f, 0.72f, 0.28f);
                p.strokeColor = new Color(pc.r, pc.g, pc.b, (1f - k) * (1f - age / 30f));
                p.lineWidth = 2f;
                p.BeginPath();
                p.Arc(c, 4f + k * 12f, Angle.Degrees(0f), Angle.Degrees(360f));
                p.Stroke();
            }

            // Where the player's soldiers broke and where they ran: a pale pulse for half a minute.
            for (int i = desertPings.Count - 1; i >= 0; i--)
            {
                var (at, born) = desertPings[i];
                float age = Time.unscaledTime - born;
                if (age > 30f) { desertPings.RemoveAt(i); continue; }
                var c = ToUI(at);
                float k = (age % 1.6f) / 1.6f;
                p.strokeColor = new Color(DeserterColor.r, DeserterColor.g, DeserterColor.b, (1f - k) * (1f - age / 30f));
                p.lineWidth = 2f;
                p.BeginPath();
                p.Arc(c, 4f + k * 12f, Angle.Degrees(0f), Angle.Degrees(360f));
                p.Stroke();
            }

            foreach (var ping in world.pings)
            {
                if (ping.team != (player != null ? player.team : 0)) continue;
                var c = ToUI(ping.pos);
                float k = ping.t / 4f;
                p.strokeColor = new Color(1f, 0.3f, 0.2f, 1f - k);
                p.lineWidth = 2f;
                p.BeginPath();
                p.Arc(c, 4f + k * 18f, Angle.Degrees(0f), Angle.Degrees(360f));
                p.Stroke();
            }

            if (rig != null && rig.GroundCorners(corners))
            {
                // The far edge of the view reaches well past the map at shallow
                // zoom; clamp to the map so the footprint stays a readable box.
                Vector2 Corner(int i) => ToUI(new Vector2(Mathf.Clamp(corners[i].x, 0f, s), Mathf.Clamp(corners[i].z, 0f, s)));
                p.strokeColor = new Color(1f, 1f, 1f, 0.85f);
                p.lineWidth = 1.5f;
                p.BeginPath();
                p.MoveTo(Corner(0));
                for (int i = 1; i < 4; i++) p.LineTo(Corner(i));
                p.ClosePath();
                p.Stroke();
            }

            // With the inspector open, show where the AI thinks you live and where it is looking.
            if (inspector.ClassListContains("inspector--visible") && bootstrap?.AI != null)
            {
                var dbg = bootstrap.AI.Dbg;
                var sc = ToUI(dbg.scoutTarget);
                p.strokeColor = new Color(1f, 0.72f, 0.28f, 0.9f);
                p.lineWidth = 1.5f;
                p.BeginPath();
                p.Arc(sc, 5f, Angle.Degrees(0f), Angle.Degrees(360f));
                p.Stroke();
                var eb = ToUI(dbg.enemyBase);
                p.BeginPath();
                p.MoveTo(eb + new Vector2(-6f, -6f)); p.LineTo(eb + new Vector2(6f, 6f));
                p.MoveTo(eb + new Vector2(6f, -6f)); p.LineTo(eb + new Vector2(-6f, 6f));
                p.Stroke();
            }
        }

        // ------------------------------------------------------------ inspector
        void UpdateInspector()
        {
            var ai = bootstrap.AI;
            if (ai == null) return;
            var d = ai.Dbg;
            inspStrategy.text = AINames.Of(d.strategy).ToUpperInvariant();
            inspReason.text = d.reason;

            var bv = new float[BeliefLabels.Length];
            var bt = new string[BeliefLabels.Length];
            for (int i = 0; i < bv.Length; i++) { bv[i] = d.beliefs[i]; bt[i] = $"{d.beliefs[i] * 100f:0}%"; }
            beliefChart.SetData(BeliefLabels, bv, bt, (int)d.believed);

            int ns = (int)Strategy.Count;
            var labels = new string[ns];
            var sv = new float[ns];
            var st = new string[ns];
            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < ns; i++)
                if (d.stratScores[i] > -1e29f) { lo = Mathf.Min(lo, d.stratScores[i]); hi = Mathf.Max(hi, d.stratScores[i]); }
            for (int i = 0; i < ns; i++)
            {
                labels[i] = AINames.Of((Strategy)i);
                bool legal = d.stratScores[i] > -1e29f;
                sv[i] = legal ? 0.08f + 0.92f * Mathf.InverseLerp(lo - 0.05f, hi + 1e-3f, d.stratScores[i]) : -1f;
                st[i] = legal ? d.stratScores[i].ToString("+0.00;-0.00") : "locked";
            }
            strategyChart.SetData(labels, sv, st, (int)d.strategy);

            var pv = new[] { d.aggression, d.expansion, d.defensive, d.harass, d.teching };
            var pt = new string[pv.Length];
            for (int i = 0; i < pv.Length; i++) pt[i] = $"{pv[i]:0.00}";
            profileChart.SetData(ProfileLabels, pv, pt, -1);

            string[] questions = { "their army", "their tech", "their expansions" };
            inspStats.text =
                $"uncertainty {d.entropy:0.00} bits · scouting confidence {d.scoutConfidence * 100f:0}%\n" +
                $"wants to learn about {questions[Mathf.Clamp(d.question, 0, 2)]}\n" +
                $"APM {d.apm:0} (peak {d.apmPeak:0}) · {d.actions} actions, {d.denied} refused by the cap\n" +
                $"plan switches {d.switches} · squad {d.squads} · volatility {d.volatility:0.00}\n" +
                (d.backend == "cpu"
                    ? $"influence field: CPU {d.influenceMs:0.00} ms"
                    : $"influence field: {d.backend}, {d.influenceMs:0} ms dispatch→readback");
        }

        // ------------------------------------------------------------ the cheat's mark
        /// <summary>Small and red from the first use to the end of the match; large and blinking
        /// once the win has been taken away (GameWorld.Cheat). Touches the style only when it changes.</summary>
        void UpdateCheatLabel()
        {
            if (cheatLabel == null) return;
            bool on = world.factions[player != null ? player.team : 0].cheater;
            if (on != cheatShown) { cheatShown = on; SetDisplay(cheatLabel, on); }
            if (!on) return;
            bool doom = world.Reckoning;
            if (doom != cheatDoom) { cheatDoom = doom; cheatLabel.EnableInClassList("cheat-label--reckoning", doom); }
            bool lit = !doom || Mathf.Repeat(Time.unscaledTime, 0.7f) < 0.42f;
            if (lit != cheatLit) { cheatLit = lit; cheatLabel.style.opacity = lit ? 1f : 0.1f; }
        }

        // ------------------------------------------------------------ player-facing text
        // Read by the menus (Field manual, Settings > Controls); keep OpponentHelp consistent
        // with Commander and the README's "The opponent AI".
        public const string ControlsHelp =
            "Camera   WASD / arrows / screen edge pan · Q E rotate · wheel zoom · middle-drag · Space centre · Option+1-4 / F5-F8 camera spot (Ctrl+Option+1-4 saves) · Tab latest alert · Backspace Foundry\n" +
            "Select   click · drag box · double-click or Ctrl+click type · Shift add · Ctrl+1-0 group · Shift+1-0 add to group · 1-0 recall · F1 idle Digger · F2 army\n" +
            "Orders   right-click move/attack · double right-click hurry · R attack-move · C stop · H hold · F fire at ground\n" +
            "Build    B basic (F foundry · B bunkhouse · G garrison · N sentinel · V workshop) · V advanced (U armory · L airfield · O biolab · Y mech bay · H field hospital) · X/Esc back · a Digger comes to build what you peg · click a peg, X strikes it\n" +
            "Train    Foundry U J K · Garrison T K F M N B G · Workshop M L F T K · Airfield F G · Biolab T G V Z · X cancel · Field hospital: X twice dismantles\n" +
            "Mech     Mech Bay: V servos · B armour · N weapons · M hardpoint · K targeting · click the Mech strip to find it\n" +
            "Other    P pause · , . game speed · Esc menu";

        public const string OpponentHelp =
            "It plays by your rules. It sees only what its own units see, gives orders through the same commands you do, " +
            "and has a limited number of actions a minute: about 90 on Recruit, 180 on Veteran and 330 on Commander, " +
            "with reactions from nearly a second down to a fifth of one.\n\n" +
            "It keeps the Night of the Quenching. On the rare night map where every lamp goes out, nobody fires until lauds, " +
            "and it calls its army home and starts nothing until dawn; it still meets any party big enough to matter that comes up to its base, without a shot.\n\n" +
            "It scouts. It keeps a scout out whenever its picture of you is going stale, and a Skimmer is its favourite for " +
            "the job; without one a Trooper goes out only to find your base, never to look at it again (and, with its own ore running out, " +
            "a Skimmer or a Trooper looks at an ore field it has not seen yet). Kill the scout or hide your army and it has to guess.\n\n" +
            "It reads you. From what it has seen it decides whether you are rushing, harassing, turtling, expanding, teching " +
            "or building a big economy, and picks a plan against that: an early Trooper rush, raids on your Diggers, a timing " +
            "push, a Sentinel wall while it techs to Maulers, a second ore line, a counter-attack while your army is away, " +
            "or a feint. When its picture of you changes, so does its plan.\n\n" +
            "It fights like a player. It focuses fire on the weakest target that can shoot back and lets one that runs go rather " +
            "than chase it across the map, pulls its army home when a fight turns against it and gathers it again before going back in, " +
            "sends raiders at your Diggers rather than your army -- the most exposed ones, resting a while when driven off -- and " +
            "comes back to defend when you hit its base. When the ore by its Foundries runs low it saves for a new one at another " +
            "field, it raises a new Foundry if it loses its own, and once it has lost track of everything of yours it searches the " +
            "ore fields and base sites it has looked at least lately, then the open ground. Once every Foundry of yours it has seen " +
            "is down and nothing of yours it knows of is a match for its army, it goes after what is left with whatever army it has. " +
            "A Mauler whose shells keep landing on a ridge in front of you, or where you were a moment ago, is moved to where it can hit. " +
            "Lose its sight of an armed unit in a wood or over a rise and its idle soldiers nearby may fire into the spot where it last saw it (never at a wounded man).\n\n" +
            "It does not play the same match twice. Each match it opens differently and leans its own way -- more Troopers or more " +
            "Maulers, an early push or a late one. Its attacks go for different things (your base, your production, an outlying " +
            "Foundry, your Diggers), come in straight or round a flank, gather before they go in, and sometimes split to hit two " +
            "places at once. About half the time it keeps a pair of Skimmers raiding your Diggers whatever else it is doing. " +
            "A plan that is not paying off is dropped, and a way in that you beat is not tried again soon.\n\n" +
            "It fights after its wing's doctrine. When you choose the wings on Operation setup, the facing staff leans a little to its " +
            "wing's way: the Kindlers (Blue) to raids and the timing push, seldom the wall, and they raid more; the Keepers (Red) to the " +
            "Sentinel wall and the counter-attack, seldom raids, with one Sentinel more; the Bearers (Green) to the second ore line and " +
            "the big economy, seldom the rush, with more Haulers and a field hospital sooner; the Returners (Yellow) to the wall until " +
            "their knight lands and the timing push while he stands, seldom the feint, and they heed his calls more. It is a lean, not " +
            "a rule: what it reads of you still picks its plan, and it learns nothing by wing.\n\n" +
            "It uses the whole roster. Each match it leans to armour, aircraft or the Biolab's creatures, raises an Armory and, with ten soldiers, a field hospital, " +
            "researches weapons and armour for whatever it fields most, and answers what it has seen of yours: Aegis tanks, Swifts, " +
            "Spitters and Marksmen against your aircraft, Lancers and Rocketeers against your armour, Ironclads and Gorehorns to break " +
            "your line, Scorchers against massed infantry, " +
            "Thumpers and Maulers against your towers, and gunships or Razorwings where little of yours can shoot up. It adds " +
            "Haulers to its ore lines from four minutes, and Prospectors -- armed ore trucks -- while you raid them. Once it knows of " +
            "your Mech, its bay or your Ironclads it buys the Armory's Mech-Hunter Programme and trains Mech-Hunters as it can afford them. " +
            "Against Ironclads it saves for both, holding back its next troops for up to 40 seconds at a time, unless your army is at its base. " +
            "It also trains Gunners once its Armory stands.\n\n" +
            "It has a Mech too, unless the match is set to none: then it plans no bay, buys no Mech upgrades and spends that ore on its army. It raises a Mech Bay early (its Mech lands seven minutes later), buys its Mech upgrades from spare " +
            "ore once that Mech is two minutes from landing -- guns and hardpoints when it means to attack, armour when it means to hold -- " +
            "and goes for your Mech Bay while your Mech has not yet landed. " +
            "Its Mech is not under its command any more than yours is under yours: it listens to what its Mech tells it and " +
            "sometimes acts on it -- meeting a raid its Mech saw coming, striking when its Mech says the moment has come -- and " +
            "sometimes does not. It petitions its knight as you may yours, from what its side has seen: home when its base is " +
            "attacked (enemy men there, or its buildings struck) and he is away, a strike at what its attack goes for, a hold by an outlying Foundry under a raid; he answers " +
            "it as he answers you, a request and never an order. Around your Mech it keeps its army together and puts everything it has on it, and it does not " +
            "feed it: it waits for an army that can break your Mech (less once it has seen your Mech hurt, less again with its own " +
            "Mech going in), each attack your Mech throws back makes it wait longer -- after two it stops trickling in and masses a far " +
            "bigger army, or as big as it can get, before its next planned push -- and it does not forget your Mech just because it " +
            "has not seen it lately. When it sees your Mech badly hurt it strikes at once, before your bay can mend it. It builds against your " +
            "Mech once it has seen its guns -- tanks against one made to burn infantry, a swarm of rifles against one made to kill " +
            "armour -- strikes your base when your Mech is out in the field far from home, going for your Mech Bay then, and " +
            "gathers its attacks on its own Mech so they go in together. A Mech Bay or a tower raised beside its base it treats as " +
            "an attack: it goes for one still going up with whatever it has, clears a finished one once it has the army to take the gun " +
            "and whatever stands guard by it.\n\n" +
            "Its Diggers answer to the guild, as yours do: it pegs out its sites as you do and a Digger comes to build each, " +
            "and a site no Digger has come to in a minute it strikes and pegs again elsewhere.\n\n" +
            "It remembers you. Between matches it keeps a record of how you tend to play and which of its plans worked against " +
            "you, and each new match starts from that. It still scouts every game, so if you change how you play, it will notice. " +
            "Each facing wing sends its own officer, named on Operation setup, and their staffs keep one file on you: before each match setup says what the staff " +
            "expects of you, and after it the report carries the staff's note on how it read you, what it did about it and whether that paid.";
    }
}
