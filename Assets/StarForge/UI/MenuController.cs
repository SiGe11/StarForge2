// MenuController.cs — the menus. At the title, over the live battlefield (the camera
// drifting through slow shots): a splash, the main menu, Operation setup, Settings, the
// Field manual, the Service record and Credits. In a match: the pause menu and the
// after-action report. One page stack; arrows / WASD, Enter and Esc or the mouse drive it.
//
// Lives on the HUD's UIDocument (HUDController adds it), in StarForgeMenu.uxml, which the
// HUD's UXML instances. It never touches the simulation: matches start, restart and end
// only through GameBootstrap, settings go to their components (MenuData), and a scene
// reload is covered by a veil that the next scene's controller lifts.
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using StarForge.AI;
using StarForge.Game;
using StarForge.Sim;
using StarForge.View;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.UI
{
    [DefaultExecutionOrder(10)]
    [NoAutoStaticsCleanup]
    public sealed partial class MenuController : MonoBehaviour
    {
        // ---- carried across scene loads (rematch, main menu, new map); cleared at every play entry
        static bool splashSeen, veilOnLoad, speedOnLoad, difficultyRestored;
        static string veilOnLoadTitle, openOnLoad;
        static bool openSpectate, openSeason;
        static uint seasonReloadedFor;   // the area seed a season's setup last reloaded for (never twice in a row)
        static bool seasonWingsOn;       // MatchSettings hold a season's wings: Skirmish takes the saved ones back
        static string seasonNotice;      // what Season.Load settled while nobody was looking, told on season setup
        /// <summary>The match was launched from Operation setup's Deploy (or is its rematch):
        /// only such a match goes into the service record.</summary>
        public static bool MatchFromMenu;
        /// <summary>Deployed from Operation setup, played or observed (or its rematch): the match wears the chosen wings.</summary>
        public static bool DeployedFromMenu;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            splashSeen = veilOnLoad = speedOnLoad = openSpectate = openSeason = MatchFromMenu = DeployedFromMenu = false;
            seasonReloadedFor = 0u;
            seasonWingsOn = false;
            seasonNotice = null;
            difficultyRestored = false;
            wingsRestored = false;
            veilOnLoadTitle = openOnLoad = campPick = null;
            campHeld = null;
        }

        // ------------------------------------------------------------ model
        sealed class Nav
        {
            public VisualElement el;
            public Action activate;
            public Action<int> adjust;
            public string title, desc;
        }

        sealed class Page
        {
            public string name;
            public VisualElement el;
            public readonly List<Nav> items = new List<Nav>();
            public int focus;
            public bool visible, front;
            public int hideToken;
            public Action onShow;
            /// <summary>Rows' own refreshers: cleared with the rows (ResetItems), so a rebuilt page does not pile them up.</summary>
            public readonly List<Action> refresh = new List<Action>();
            public Action<Nav> onFocus;
            public Action<int> tab;
            public ScrollView scroll;
            public string[] hints;
        }

        struct Timer { public float at; public int frame; public Action act; }

        GameWorld world;
        GameBootstrap bootstrap;
        RTSCamera rig;
        PlayerController player;
        AudioDirector audioDir;

        VisualElement root, hud, backdrop, deep, dip, footer, footerHints, modal, splash, veil, veilFill;
        Label veilTitle, veilTip, splashPrompt, footerVersion, perfLabel;
        SFEmblem mainEmblem, splashEmblem, veilEmblem;
        VisualElement splashArt, veilArt;
        Page main, setup, settings, manual, record, credits, pause, debrief;
        Page[] pages;
        readonly List<Page> stack = new List<Page>();
        readonly List<Timer> timers = new List<Timer>();

        // the confirm dialog
        Label confirmTitle, confirmBody;
        Button confirmOk, confirmCancel;
        Action confirmAction;
        bool modalOpen;
        int modalFocus;

        // camera and settings baselines (the scene's own values)
        float camYaw = 45f, camDist = 72f, basePan = 1.1f, baseRotate = 90f, baseEdge = 24f;
        float hoverSoundAt, holdT, repeatT, veilT, creditsY, splashBlinkT, splashArtT;
        bool deploying, splashOut;
        int lastDir;

        // ------------------------------------------------------------ setup
        void Awake()
        {
            try { Build(); }
            catch (Exception e)
            {
                // A layout that did not import (an XML comment with '--' in it did, twice) must not take the game with it:
                // say what failed, once, and let the match start without the menus rather than leave a title nothing can leave
                // (GameBootstrap.Start reads skipMenu after every Awake) or throw on every frame.
                Debug.LogError($"[StarForge] The menu could not be built ({e.GetType().Name}: {e.Message}); the match starts without it. " +
                               $"Check that StarForgeMenu.uxml and .uss imported cleanly (an XML comment may not contain '--').\n{e.StackTrace}");
                MatchSettings.skipMenu = true;
                enabled = false;
            }
        }

        void Build()
        {
            world = FindAnyObjectByType<GameWorld>();
            bootstrap = FindAnyObjectByType<GameBootstrap>();
            rig = FindAnyObjectByType<RTSCamera>();
            player = FindAnyObjectByType<PlayerController>();
            audioDir = FindAnyObjectByType<AudioDirector>();
            if (rig != null)
            {
                camYaw = rig.yaw; camDist = rig.distance;
                basePan = rig.panSpeed; baseRotate = rig.rotateSpeed; baseEdge = rig.edgeBand;
            }

            root = GetComponent<UIDocument>().rootVisualElement;
            backdrop = root.Q("menuBackdrop");
            deep = root.Q("menuDeep");
            dip = root.Q("menuDip");
            footer = root.Q("menuFooter");
            footerHints = root.Q("footerHints");
            footerVersion = root.Q<Label>("footerVersion");
            modal = root.Q("confirmDialog");
            splash = root.Q("menuSplash");
            splashPrompt = root.Q<Label>("splashPrompt");
            veil = root.Q("menuVeil");
            veilFill = root.Q("veilFill");
            veilTitle = root.Q<Label>("veilTitle");
            veilTip = root.Q<Label>("veilTip");
            perfLabel = root.Q<Label>("perfLabel");
            hud = root.Q("hud");
            mainEmblem = root.Q<SFEmblem>("mainEmblem");
            splashEmblem = root.Q<SFEmblem>("splashEmblem");
            veilEmblem = root.Q<SFEmblem>("veilEmblem");
            splashArt = root.Q("splashArt");
            veilArt = root.Q("veilArt");
            confirmTitle = root.Q<Label>("confirmTitle");
            confirmBody = root.Q<Label>("confirmBody");
            confirmOk = root.Q<Button>("confirmOk");
            confirmCancel = root.Q<Button>("confirmCancel");

            footerVersion.text = $"QUENCHSTONE {Application.version}  ·  UNITY {Application.unityVersion}";
            veil.pickingMode = PickingMode.Ignore;
            confirmOk.focusable = confirmCancel.focusable = false;
            confirmOk.clicked += () => CloseModal(true);
            confirmCancel.clicked += () => CloseModal(false);
            confirmOk.RegisterCallback<PointerEnterEvent>(_ => SetModalFocus(1));
            confirmCancel.RegisterCallback<PointerEnterEvent>(_ => SetModalFocus(0));
            splash.RegisterCallback<PointerDownEvent>(_ => DismissSplash());

            // Picked last in a built player only: the Editor's evaluation and trials set the
            // opponent themselves, and statics outlive a play session there.
            if (!Application.isEditor && !difficultyRestored)
            {
                difficultyRestored = true;
                int d = GameSettings.SavedDifficulty;
                if (d >= 0 && d <= 2 && !MatchSettings.skipMenu) MatchSettings.difficulty = (AIDifficulty)d;
            }
            // The wings last chosen (in the Editor too: only a deployed match reads them, and AgentInbox puts them back).
            if (!wingsRestored)
            {
                wingsRestored = true;
                int pw = PlayerPrefs.GetInt(WingPrefPlayer, Wings.Blue), aw = PlayerPrefs.GetInt(WingPrefAcross, Wings.Red);
                if (Wings.Valid(pw, aw)) { MatchSettings.playerWing = pw; MatchSettings.acrossWing = aw; }
                MatchSettings.noMechs = PlayerPrefs.GetInt(NoMechsPref, 0) == 1;
            }

            BuildMain();
            BuildSetup();
            BuildSettings();
            BuildManual();
            BuildRecord();
            BuildCredits();
            BuildPause();
            BuildDebrief();
            BuildCamp();
            pages = new[] { main, setup, settings, manual, record, credits, pause, debrief, camp, opening };
            foreach (var b in root.Q("menuRoot").Query<Button>().ToList()) b.focusable = false;
            subPages = root.Query(className: "m-page--sub").ToList();
            root.RegisterCallback<GeometryChangedEvent>(e => FitSubPages(e.newRect.width));
        }

        // Expand scaling makes a 32:9 panel 3840 logical px wide, and the settings rows ran across
        // all of it (label far left, value far right). Wider than 21:9's 2580, a sub-page keeps
        // 2580's width, centred; at 21:9 and narrower the 96 px sides of the stylesheet stand.
        const float SubPageMaxWidth = 2580f, SubPageSide = 96f;
        List<VisualElement> subPages;

        void FitSubPages(float panelWidth)
        {
            if (subPages == null || float.IsNaN(panelWidth) || panelWidth <= 0f) return;
            float side = SubPageSide + Mathf.Max(0f, (panelWidth - SubPageMaxWidth) * 0.5f);
            foreach (var p in subPages)
                if (!Mathf.Approximately(p.resolvedStyle.paddingLeft, side))
                {
                    p.style.paddingLeft = side;
                    p.style.paddingRight = side;
                }
        }

        void OnEnable()
        {
            if (bootstrap != null)
            {
                bootstrap.StateChanged += OnStateChanged;
                bootstrap.MatchEnded += OnMatchEnded;
                bootstrap.MatchStarted += OnMatchStarted;
            }
            if (player != null) player.PausedEscape = OnPausedEscape;
        }

        void OnDisable()
        {
            GameSettings.Flush();
            if (intro != null)
            {
                // The menu goes with its scene, or play is stopping: the clip must not outlive it, nor its hush.
                intro.Abort();
                intro = null;
                if (audioDir != null) audioDir.masterVolume = GameSettings.MasterVolume;
            }
            if (bootstrap != null)
            {
                bootstrap.StateChanged -= OnStateChanged;
                bootstrap.MatchEnded -= OnMatchEnded;
                bootstrap.MatchStarted -= OnMatchStarted;
            }
            if (player != null && player.PausedEscape == (Func<bool>)OnPausedEscape) player.PausedEscape = null;
            if (rig != null) rig.inputLocked = false;
        }

        void Start()
        {
            ApplySettings();
            if (veilOnLoad)
            {
                veilOnLoad = false;
                ShowVeil(veilOnLoadTitle ?? "", true);
                HideVeil(0.35f);
            }
            OnStateChanged(bootstrap != null ? bootstrap.State : MatchState.Menu);
            if (openOnLoad == "setup" && bootstrap != null && bootstrap.State == MatchState.Menu)
            {
                splashSeen = true;
                HideSplash(true);
                if (openSeason) OpenSeason(); else OpenSetup(openSpectate);
            }
            else if (openOnLoad == "campaign" && bootstrap != null && bootstrap.State == MatchState.Menu)
            {
                splashSeen = true;
                HideSplash(true);
                OpenCamp();
            }
            openOnLoad = null;
            openSeason = false;
        }

        /// <summary>Puts the saved settings on the camera, the audio and the top bar.</summary>
        void ApplySettings()
        {
            if (rig != null)
            {
                rig.panSpeed = basePan * GameSettings.PanSpeed;
                rig.rotateSpeed = baseRotate * GameSettings.RotateSpeed;
                rig.edgeBand = GameSettings.EdgePan ? baseEdge : 0f;
            }
            if (audioDir != null)
            {
                audioDir.masterVolume = GameSettings.MasterVolume;
                audioDir.musicVolume = GameSettings.MusicVolume;
                audioDir.effectsVolume = GameSettings.EffectsVolume;
                audioDir.ambienceVolume = GameSettings.AmbienceVolume;
            }
            if (perfLabel != null) perfLabel.style.display = GameSettings.ShowPerformance ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // ------------------------------------------------------------ state
        void OnStateChanged(MatchState s)
        {
            CloseModal(false);
            switch (s)
            {
                case MatchState.Menu:
                    MatchFromMenu = DeployedFromMenu = false;   // only Deploy (and its rematches) sets them
                    Season.InMatch = false;
                    StarForge.Campaign.Campaign.Clear();
                    SetRoot(main);
                    if (!splashSeen) ShowSplash();
                    StartAttract();
                    break;
                case MatchState.Paused:
                    SetRoot(pause);
                    break;
                case MatchState.Ended:
                    SetRoot(debrief);
                    SetViewField(false);
                    break;
                default:
                    ClearPages();
                    HideSplash(true);
                    break;
            }
            UpdateChrome();
        }

        void OnMatchStarted()
        {
            if (attractOn && attractDrove && rig != null && !rig.scripted && rig.Moves == attractMoves && world != null && world.Map != null)
                rig.Snap(world.Map.StartPos(player != null ? player.team : 0), camYaw, camDist);
            attractOn = attractDrove = false;
            if (dip != null) dip.RemoveFromClassList("m-dip--on");
            if (speedOnLoad && bootstrap != null)
            {
                speedOnLoad = false;
                bootstrap.SetSpeed(GameSettings.Speeds[GameSettings.StartSpeed]);
            }
        }

        /// <summary>The backdrop, the footer and the camera lock follow whatever is showing.</summary>
        void UpdateChrome()
        {
            var top = Top;
            bool front = top != null && top.front;
            backdrop.EnableInClassList("m-backdrop--visible", front || (bootstrap != null && bootstrap.State == MatchState.Menu));
            deep.EnableInClassList("m-deep--on", front && top != main);
            footer.EnableInClassList("m-footer--visible", top != null && !viewingField);
            if (rig != null) rig.inputLocked = top != null && !viewingField;
            // The HUD's panels under the pause menu and the report read as empty boxes: hidden
            // there (visibility only; HUDController owns its display), back to view the field.
            if (hud != null) hud.style.visibility = top != null && !top.front && !viewingField ? Visibility.Hidden : Visibility.Visible;
            mainEmblem.Animate = top == main;
            UpdateHints();
        }

        Page Top => stack.Count > 0 ? stack[stack.Count - 1] : null;

        // ------------------------------------------------------------ the page stack
        Page NewPage(string name, bool front, params string[] hints)
        {
            var p = new Page { name = name, el = root.Q(name), front = front, hints = hints };
            return p;
        }

        void SetRoot(Page p)
        {
            for (int i = stack.Count - 1; i >= 0; i--) if (stack[i] != p) HidePage(stack[i]);
            stack.Clear();
            stack.Add(p);
            ShowPage(p);
        }

        void ClearPages()
        {
            foreach (var p in stack) HidePage(p);
            stack.Clear();
        }

        void Push(Page p)
        {
            if (Top == p) return;
            if (Top != null) HidePage(Top);
            stack.Remove(p);
            stack.Add(p);
            ShowPage(p);
            Sound(AudioDirector.MenuCue.Open);
            UpdateChrome();
        }

        void Pop()
        {
            if (stack.Count <= 1) return;
            var p = Top;
            stack.RemoveAt(stack.Count - 1);
            HidePage(p);
            ShowPage(Top);
            Sound(AudioDirector.MenuCue.Back);
            UpdateChrome();
        }

        void ShowPage(Page p)
        {
            p.visible = true;
            p.hideToken++;
            p.el.AddToClassList("m-page--shown");
            After(0f, () => { if (p.visible) p.el.AddToClassList("m-page--in"); });
            p.onShow?.Invoke();
            foreach (var r in p.refresh) r();
            SetFocus(p, Mathf.Clamp(p.focus, 0, Mathf.Max(0, p.items.Count - 1)), false);
            if (p == credits) creditsY = 0f;
        }

        void HidePage(Page p)
        {
            GameSettings.Flush();   // a page may have changed settings (they are saved when it closes, not on each step)
            p.visible = false;
            p.el.RemoveFromClassList("m-page--in");
            int token = ++p.hideToken;
            After(0.24f, () => { if (!p.visible && p.hideToken == token) p.el.RemoveFromClassList("m-page--shown"); });
            if (p == setup && mapPreview != null) mapPreview.Animate = false;
        }

        // ------------------------------------------------------------ navigation
        /// <summary>Adds a nav target and wires its hover once. Pages that rebuild their rows put
        /// their fixed buttons back with <c>page.items.Add</c>, never by registering them again.</summary>
        Nav Register(Page page, Nav nav)
        {
            page.items.Add(nav);
            nav.el.RegisterCallback<PointerEnterEvent>(_ => Hover(page, nav));
            return nav;
        }

        void Hover(Page page, Nav nav)
        {
            int idx = page.items.IndexOf(nav);
            if (modalOpen || Top != page || idx < 0 || idx == page.focus) return;
            SetFocus(page, idx, false);
            if (Time.unscaledTime - hoverSoundAt > 0.04f) { hoverSoundAt = Time.unscaledTime; Sound(AudioDirector.MenuCue.Hover); }
        }

        void SetFocus(Page page, int idx, bool scroll)
        {
            if (page.items.Count == 0) { page.focus = 0; return; }
            idx = Mathf.Clamp(idx, 0, page.items.Count - 1);
            for (int i = 0; i < page.items.Count; i++)
            {
                bool on = i == idx;
                page.items[i].el.EnableInClassList("m-focus", on);
                page.items[i].el.EnableInClassList("m-nav-item--focus", on);
            }
            page.focus = idx;
            var nav = page.items[idx];
            if (scroll && page.scroll != null && page.scroll.Contains(nav.el)) page.scroll.ScrollTo(nav.el);
            page.onFocus?.Invoke(nav);
        }

        void Move(int dir)
        {
            var p = Top;
            if (p == null) return;
            // A page of reading (the opponent, the keys): the arrows scroll it.
            if (p.scroll != null && !ItemIn(p, p.scroll)) { p.scroll.scrollOffset += new Vector2(0f, dir * 90f); return; }
            if (p.items.Count == 0) return;
            int n = p.items.Count;
            // Skip a row the page hides (Surrender while observing): focused, Enter still ran it.
            int to = p.focus;
            for (int step = 0; step < n; step++)
            {
                to = (to + dir + n) % n;
                var el = p.items[to].el;
                // The inline style is the page's own hide (RefreshPause), there at once; the resolved one
                // catches a class's, but only after the next style pass.
                if (el == null || (el.style.display.value != DisplayStyle.None && el.resolvedStyle.display != DisplayStyle.None)) break;
            }
            SetFocus(p, to, true);
            Sound(AudioDirector.MenuCue.Hover);
        }

        static bool ItemIn(Page p, VisualElement container)
        {
            foreach (var n in p.items) if (container.Contains(n.el)) return true;
            return false;
        }

        void Adjust(int dir)
        {
            var p = Top;
            if (p == null || p.items.Count == 0) return;
            var nav = p.items[p.focus];
            if (nav.adjust != null) { nav.adjust(dir); Sound(AudioDirector.MenuCue.Hover); }
        }

        void Activate(Page page, Nav nav)
        {
            if (modalOpen || deploying || Top != page) return;
            int idx = page.items.IndexOf(nav);
            if (idx >= 0 && idx != page.focus) SetFocus(page, idx, false);
            if (nav.activate != null) { Sound(AudioDirector.MenuCue.Select); nav.activate(); }
            else if (nav.adjust != null) { Sound(AudioDirector.MenuCue.Hover); nav.adjust(1); }
        }

        void Back()
        {
            if (modalOpen) { CloseModal(false); return; }
            var state = bootstrap != null ? bootstrap.State : MatchState.Menu;
            if (state == MatchState.Ended && stack.Count <= 1) { SetViewField(!viewingField); return; }
            if (EndOpening()) return;
            if (stack.Count > 1) { Pop(); return; }
            if (state == MatchState.Menu && Top == main) AskQuit();
        }

        /// <summary>PlayerController asks this when Esc is pressed while paused.</summary>
        bool OnPausedEscape()
        {
            if (deploying) return true;   // a reload is under way: nothing resumes under the veil
            if (modalOpen) { CloseModal(false); return true; }
            if (stack.Count > 1) { Pop(); return true; }
            return false;
        }

        // ------------------------------------------------------------ per frame
        void Update()
        {
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            RunTimers(now);
            if (veil.ClassListContains("m-veil--shown"))
            {
                veilT += dt;
                veilFill.style.width = Length.Percent(Mathf.Repeat(veilT * 0.9f, 1f) * 100f);
                Drift(veilArt, veilT / 20f, 0.04f);
            }
            AnimatePortraits(now, dt);
            UpdateAttract(Mathf.Min(dt, 0.1f));
            if (Top == credits) ScrollCredits(dt);
            if (intro != null)
            {
                intro.Tick(dt);
                HushFor(intro);
                if (intro.Done) intro = null;
            }
            if (splash.ClassListContains("m-splash--visible") && !splashOut)
            {
                splashBlinkT += dt;
                splashArtT += dt;
                Drift(splashArt, splashArtT / 40f, 0.08f);
                splashPrompt.style.opacity = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Cos(splashBlinkT * 3.2f));
            }
            HandleKeys(now);
        }

        void HandleKeys(float now)
        {
            var kb = Keyboard.current;
            if (kb == null || deploying) return;
            var state = bootstrap != null ? bootstrap.State : MatchState.Menu;

            if (intro != null)
            {
                if (kb.anyKey.wasPressedThisFrame) intro.Skip();   // the same key does not also leave the title
                return;
            }
            if (splash.ClassListContains("m-splash--visible") && !splashOut)
            {
                if (kb.anyKey.wasPressedThisFrame) DismissSplash();
                return;
            }
            if (Top == null && !modalOpen) return;

            bool up = kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;
            bool down = kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame;
            bool submit = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
            bool esc = kb.escapeKey.wasPressedThisFrame;
            int lr = Held(kb.leftArrowKey, kb.aKey, kb.rightArrowKey, kb.dKey, now);
            bool lrPressed = kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame;
            bool shift = kb.shiftKey.isPressed;
            int tab = kb.tabKey.wasPressedThisFrame ? (shift ? -1 : 1) : kb.qKey.wasPressedThisFrame ? -1 : kb.eKey.wasPressedThisFrame ? 1 : 0;

            if (modalOpen)
            {
                if (esc && state != MatchState.Paused) CloseModal(false);
                else if (lrPressed || up || down || tab != 0) { SetModalFocus(1 - modalFocus); Sound(AudioDirector.MenuCue.Hover); }
                else if (submit) CloseModal(modalFocus == 1);
                return;
            }
            if (esc && state != MatchState.Paused) { Back(); return; }
            if (viewingField) return;
            if (tab != 0 && Top.tab != null) { Top.tab(tab); Sound(AudioDirector.MenuCue.Hover); return; }
            if (up) Move(-1);
            else if (down) Move(1);
            else if (lr != 0) Adjust(lr);
            else if (submit && Top.items.Count > 0) Activate(Top, Top.items[Top.focus]);
        }

        /// <summary>Left/right with key repeat (a held arrow steps a slider).</summary>
        int Held(ButtonControl l1, ButtonControl l2, ButtonControl r1, ButtonControl r2, float now)
        {
            int dir = (r1.isPressed || r2.isPressed ? 1 : 0) - (l1.isPressed || l2.isPressed ? 1 : 0);
            bool pressed = l1.wasPressedThisFrame || l2.wasPressedThisFrame || r1.wasPressedThisFrame || r2.wasPressedThisFrame;
            if (dir == 0) { lastDir = 0; return 0; }
            if (pressed || dir != lastDir) { lastDir = dir; holdT = now; repeatT = now + 0.38f; return dir; }
            if (now >= repeatT) { repeatT = now + 0.07f; return dir; }
            return 0;
        }

        void After(float seconds, Action act) =>
            timers.Add(new Timer { at = Time.unscaledTime + seconds, frame = Time.frameCount, act = act });

        void RunTimers(float now)
        {
            int frame = Time.frameCount;
            for (int i = 0; i < timers.Count; i++)
            {
                var t = timers[i];
                if (t.frame >= frame || now < t.at) continue;
                timers.RemoveAt(i--);
                t.act();
            }
        }

        void Sound(AudioDirector.MenuCue cue)
        {
            if (audioDir != null) audioDir.Menu(cue, GameSettings.InterfaceVolume);
        }

        void UpdateHints()
        {
            footerHints.Clear();
            var top = modalOpen ? null : Top;
            if (modalOpen) { Hint("←→", "CHOOSE"); Hint("ENTER", "CONFIRM"); Hint("ESC", "CANCEL"); return; }
            if (top == null) return;
            if (top.hints != null)
                for (int i = 0; i + 1 < top.hints.Length; i += 2) Hint(top.hints[i], top.hints[i + 1]);
        }

        void Hint(string key, string label)
        {
            var h = new VisualElement { pickingMode = PickingMode.Ignore };
            h.AddToClassList("m-hint");
            h.Add(Key(key));
            var l = new Label(label) { pickingMode = PickingMode.Ignore };
            l.AddToClassList("m-hint-label");
            h.Add(l);
            footerHints.Add(h);
        }

        static Label Key(string text)
        {
            var k = new Label(text) { pickingMode = PickingMode.Ignore };
            k.AddToClassList("m-key");
            return k;
        }

        static Label Text(string text, string cls)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            foreach (var c in cls.Split(' ')) if (c.Length > 0) l.AddToClassList(c);
            return l;
        }

        // ------------------------------------------------------------ building blocks
        /// <summary>A large menu entry: index, title and (when focused) a line of description.</summary>
        Nav NavItem(Page page, VisualElement parent, string index, string title, string desc, Action activate, string name = null, bool danger = false)
        {
            var b = new Button { name = name, focusable = false };
            b.AddToClassList("m-nav-item");
            if (danger) b.AddToClassList("m-nav-item--danger");
            var band = new SFShade { From = new Color(0.31f, 0.82f, 1f, 0.17f), To = new Color(0.31f, 0.82f, 1f, 0f), Direction = SFShade.Mode.Horizontal, Power = 0.9f };
            band.AddToClassList("m-nav-band");
            b.Add(band);
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.AddToClassList("m-nav-bar");
            b.Add(bar);
            b.Add(Text(index, "m-nav-index"));
            var col = new VisualElement { pickingMode = PickingMode.Ignore };
            col.AddToClassList("m-nav-text");
            col.Add(Text(title, "m-nav-title"));
            if (!string.IsNullOrEmpty(desc)) col.Add(Text(desc, "m-nav-desc"));
            b.Add(col);
            parent.Add(b);
            var nav = Register(page, new Nav { el = b, activate = activate, title = title, desc = desc });
            b.clicked += () => Activate(page, nav);
            return nav;
        }

        /// <summary>A plain button already in the UXML, made a nav target.</summary>
        Nav ButtonNav(Page page, string name, Action activate)
        {
            var b = root.Q<Button>(name);
            b.focusable = false;
            var nav = Register(page, new Nav { el = b, activate = activate, title = b.text });
            b.clicked += () => Activate(page, nav);
            return nav;
        }

        VisualElement Row(string label, out VisualElement control)
        {
            var row = new VisualElement();
            row.AddToClassList("m-setrow");
            row.Add(Text(label, "m-setrow-label"));
            control = new VisualElement { pickingMode = PickingMode.Ignore };
            control.AddToClassList("m-setrow-control");
            row.Add(control);
            return row;
        }

        /// <summary>A setting chosen from a short list: ‹ VALUE › with a pip per option.</summary>
        Nav SelectorRow(Page page, VisualElement parent, string label, string desc, string[] options,
                        Func<int> get, Action<int> set, string name = null)
        {
            var row = Row(label, out var control);
            if (name != null) row.name = name;
            var sel = new VisualElement { pickingMode = PickingMode.Ignore };
            sel.AddToClassList("m-selector");
            var left = Text("‹", "m-arrow");
            var right = Text("›", "m-arrow");
            left.pickingMode = right.pickingMode = PickingMode.Position;
            var col = new VisualElement { pickingMode = PickingMode.Ignore };
            col.AddToClassList("m-value-col");
            var value = Text("", "m-value");
            var pips = new VisualElement { pickingMode = PickingMode.Ignore };
            pips.AddToClassList("m-pips");
            var pipEls = new VisualElement[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                pipEls[i] = new VisualElement { pickingMode = PickingMode.Ignore };
                pipEls[i].AddToClassList("m-pip");
                pips.Add(pipEls[i]);
            }
            col.Add(value);
            if (options.Length <= 11) col.Add(pips);   // a long list (resolutions) would outgrow the column
            sel.Add(left);
            sel.Add(col);
            sel.Add(right);
            control.Add(sel);
            parent.Add(row);

            void Show()
            {
                int v = Mathf.Clamp(get(), 0, options.Length - 1);
                value.text = options[v];
                for (int i = 0; i < pipEls.Length; i++) pipEls[i].EnableInClassList("m-pip--on", i == v);
            }
            void Step(int dir)
            {
                int n = options.Length;
                set((Mathf.Clamp(get(), 0, n - 1) + dir + n) % n);
                Show();
            }
            Show();
            var nav = Register(page, new Nav { el = row, adjust = Step, title = label, desc = desc });
            row.RegisterCallback<ClickEvent>(_ => Activate(page, nav));
            left.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); if (!modalOpen && Top == page) { SetFocus(page, page.items.IndexOf(nav), false); nav.adjust(-1); Sound(AudioDirector.MenuCue.Hover); } });
            right.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); if (!modalOpen && Top == page) { SetFocus(page, page.items.IndexOf(nav), false); nav.adjust(1); Sound(AudioDirector.MenuCue.Hover); } });
            page.refresh.Add(Show);
            return nav;
        }

        /// <summary>A 0-1 setting on a segmented slider; the arrows step it by 1/<paramref name="steps"/>
        /// (graphics sliders use a grid every preset value lies on, so arrowing away and back finds it again).</summary>
        Nav SliderRow(Page page, VisualElement parent, string label, string desc, Func<float> get, Action<float> set,
                      Func<float, string> format, int steps = 20)
        {
            var row = Row(label, out var control);
            var slider = new SFSlider { Segments = steps };   // a drag lands on the arrows' grid too
            slider.AddToClassList("m-slider");
            slider.pickingMode = PickingMode.Position;
            var val = Text("", "m-slider-value");
            control.Add(slider);
            control.Add(val);
            parent.Add(row);
            void Show() { float v = get(); slider.SetWithoutNotify(v); val.text = format(v); }
            slider.Changed += v => { set(v); val.text = format(v); };
            Show();
            var nav = Register(page, new Nav
            {
                el = row, title = label, desc = desc,
                adjust = dir => { slider.Value = Mathf.Clamp01(Mathf.Round((slider.Value + dir / (float)steps) * steps) / steps); },
            });
            page.refresh.Add(Show);
            return nav;
        }

        /// <summary>A row that does something when chosen (New map, Forget me).</summary>
        Nav ActionRow(Page page, VisualElement parent, string label, string action, string desc, Action act)
        {
            var row = Row(label, out var control);
            control.Add(Text(action, "m-rowaction"));
            parent.Add(row);
            var nav = Register(page, new Nav { el = row, activate = act, title = label, desc = desc });
            row.RegisterCallback<ClickEvent>(_ => Activate(page, nav));
            return nav;
        }

        VisualElement StatRow(VisualElement parent, string label, float share, string value, bool amber = false)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("m-statrow");
            row.Add(Text(label, "m-statrow-label"));
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.AddToClassList("m-statbar");
            var fill = new VisualElement { pickingMode = PickingMode.Ignore };
            fill.AddToClassList("m-statbar-fill");
            if (amber) fill.AddToClassList("m-statbar-fill--amber");
            fill.style.width = Length.Percent(Mathf.Clamp01(share) * 100f);
            bar.Add(fill);
            row.Add(bar);
            row.Add(Text(value, "m-statrow-value"));
            parent.Add(row);
            return row;
        }

        /// <summary>A row of tabs over a page; Q/E and Tab step them.</summary>
        Label[] Tabs(Page page, string container, string[] names, Action<int> select)
        {
            var bar = root.Q(container);
            bar.Clear();
            bar.Add(Key("Q"));
            bar[0].AddToClassList("m-tab-key");
            var tabs = new Label[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                tabs[i] = new Label(names[i]);
                tabs[i].AddToClassList("m-tab");
                tabs[i].RegisterCallback<ClickEvent>(_ => { if (!modalOpen) { select(idx); Sound(AudioDirector.MenuCue.Hover); } });
                bar.Add(tabs[i]);
            }
            var e = Key("E");
            e.AddToClassList("m-tab-key");
            bar.Add(e);
            return tabs;
        }

        void ResetItems(Page page)
        {
            page.items.Clear();
            page.refresh.Clear();
            page.focus = 0;
        }

        // ------------------------------------------------------------ main
        static string CampaignTextOf(string key) => StarForge.Campaign.CampaignText.Get(key);
        Label profileRecord, profileOpponent, lastEngagement, intelTip;

        void BuildMain()
        {
            main = NewPage("pageMain", true, "↑↓", "SELECT", "ENTER", "CONFIRM", "ESC", "QUIT");
            var nav = root.Q("mainNav");
            NavItem(main, nav, "01", CampaignTextOf("ui.menu.title"), CampaignTextOf("ui.menu.desc"), OpenCamp, "campaignButton");
            NavItem(main, nav, "02", "SKIRMISH", "Deploy against the adaptive AI. It scouts, reads how you play and remembers you.", () => OpenSetup(false), "skirmishButton");
            NavItem(main, nav, "03", "A SEASON", "Nine engagements on one posting against the same officer, the staff stronger by thirds. Three defeats end it.", OpenSeason, "seasonButton");
            NavItem(main, nav, "04", "OBSERVE", "Watch two adaptive commanders fight it out.", () => OpenSetup(true), "spectateButton");
            NavItem(main, nav, "05", "FIELD MANUAL", "Every unit and structure, the controls, the opponent, and the world itself.", () => Push(manual), "manualButton");
            NavItem(main, nav, "06", "SERVICE RECORD", "Your victories, defeats and time in command.", () => Push(record), "recordButton");
            NavItem(main, nav, "07", "SETTINGS", "Camera, display, graphics and audio.", () => Push(settings), "settingsButton");
            NavItem(main, nav, "08", "CREDITS", "The people and the free assets behind Quenchstone.", () => Push(credits), "creditsButton");
            NavItem(main, nav, "09", "QUIT", "Return to the desktop.", AskQuit, "quitButton", true);

            profileRecord = root.Q<Label>("profileRecord");
            profileOpponent = root.Q<Label>("profileOpponent");
            lastEngagement = root.Q<Label>("lastEngagement");
            intelTip = root.Q<Label>("intelTip");
            main.onShow = RefreshMain;
        }

        void RefreshMain()
        {
            var rec = ServiceRecord.Load();
            profileRecord.text = rec.matches == 0 ? "NO ENGAGEMENTS" : $"{rec.wins} W  ·  {rec.losses} L  ·  {rec.WinRate * 100f:0}%";
            profileOpponent.text = $"OPPONENT  {DifficultyName(MatchSettings.difficulty)}";
            if (rec.recent.Count == 0)
                lastEngagement.text = "No engagements on record yet. Deploy from Skirmish to start your service record.";
            else
            {
                var e = rec.recent[0];
                lastEngagement.text = $"{ResultName(e.result)} against {DifficultyName((AIDifficulty)e.difficulty)} in {ServiceRecord.Clock(e.seconds)}.\n{e.when}";
            }
            intelTip.text = Tip();
        }

        // ------------------------------------------------------------ operation setup
        Label setupTitle, setupCrumb, oppKicker, oppName, oppBlurb, memoryStatus, mapName, mapStats, oppPortraitTag, oppOfficer, oppRead;
        VisualElement oppBars, oppPortrait;
        SFMapPreview mapPreview;
        Texture2D mapTex;
        Button deployButton;
        bool setupSpectate, setupSeason;
        SeasonData season;          // the run on file while setup is in season mode
        Nav newMapRow, mechsRow, areaRow, abandonRow;
        VisualElement areaThumbs;
        readonly VisualElement[] areaThumb = new VisualElement[2];
        readonly Label[] areaCaption = new Label[2];

        void BuildSetup()
        {
            setup = NewPage("pageSetup", true, "↑↓", "SELECT", "←→", "CHANGE", "ENTER", "CONFIRM", "ESC", "BACK");
            setupTitle = root.Q<Label>("setupTitle");
            setupCrumb = root.Q<Label>("setupCrumb");
            oppKicker = root.Q<Label>("oppKicker");
            oppName = root.Q<Label>("oppName");
            oppBlurb = root.Q<Label>("oppBlurb");
            oppBars = root.Q("oppBars");
            oppPortrait = root.Q("oppPortrait");
            oppPortraitTag = root.Q<Label>("oppPortraitTag");
            AddPortrait(oppPortrait, setup);
            memoryStatus = root.Q<Label>("memoryStatus");
            oppOfficer = root.Q<Label>("oppOfficer");
            oppRead = root.Q<Label>("oppRead");
            mapName = root.Q<Label>("mapName");
            mapStats = root.Q<Label>("mapStats");
            mapPreview = root.Q<SFMapPreview>("mapPreview");
            deployButton = root.Q<Button>("deployButton");

            var rows = root.Q("setupRows");
            SelectorRow(setup, rows, "OPPONENT", null, new[] { "RECRUIT", "VETERAN", "COMMANDER" },
                () => (int)SetupGrade(),
                v => { if (setupSeason) return; MatchSettings.difficulty = (AIDifficulty)v; GameSettings.SavedDifficulty = v; RefreshOpponent(); });   // a season sets its own grade
            // The wings (World/Wings; lore section 10: the posting is the player's, the lore prefers none). Never one
            // wing twice: the player's row swaps with the other, the other skips the player's.
            youWingNav = SelectorRow(setup, rows, "YOUR WING", null, WingOptions, () => MatchSettings.playerWing, v =>
            {
                if (SeasonWingsKept) return;   // a season under way keeps the wings it began on
                if (v == MatchSettings.acrossWing) MatchSettings.acrossWing = MatchSettings.playerWing;
                MatchSettings.playerWing = v;
                SaveWings();
            });
            acrossWingNav = SelectorRow(setup, rows, "FACING WING", null, WingOptions, () => MatchSettings.acrossWing, v =>
            {
                if (SeasonWingsKept) return;
                if (v == MatchSettings.playerWing)
                {
                    int dir = (v - MatchSettings.acrossWing + Wings.Count) % Wings.Count == 1 ? 1 : -1;
                    v = (v + dir + Wings.Count) % Wings.Count;
                }
                MatchSettings.acrossWing = v;
                SaveWings();
            });
            SelectorRow(setup, rows, "GAME SPEED", null, GameSettings.SpeedNames,
                () => GameSettings.StartSpeed, v => GameSettings.StartSpeed = v);
            // Skirmish and Observe (a season's field always has its Mechs): Game/MatchRules.mechs.
            mechsRow = SelectorRow(setup, rows, "MECHS", null, new[] { "ONE A SIDE", "NONE" },
                () => MatchSettings.noMechs ? 1 : 0,
                v => { MatchSettings.noMechs = v == 1; PlayerPrefs.SetInt(NoMechsPref, v); });
            newMapRow = ActionRow(setup, rows, "BATTLEFIELD", "NEW MAP  ›", null,
                () => { MatchSettings.mapSeed = 0; Reload(() => bootstrap.ReturnToMenu(), "SURVEYING A NEW SECTOR", "setup"); });
            // A season's rows (OpenSetup hides them outside one): the two areas offered, and leaving the run.
            areaRow = SelectorRow(setup, rows, "AREA OF OPERATIONS", null, new[] { "FIRST AREA", "SECOND AREA" },
                () => season != null ? season.area : 0, v => { if (setupSeason && season != null && v != season.area) ChooseArea(v); });
            // The two areas side by side, drawn on the CPU from the generator's heightfield (Season.AreaPreview): no reload to compare them.
            areaThumbs = new VisualElement { pickingMode = PickingMode.Ignore, name = "areaThumbs" };
            areaThumbs.style.flexDirection = FlexDirection.Row;
            areaThumbs.style.justifyContent = Justify.SpaceBetween;
            areaThumbs.style.display = DisplayStyle.None;
            for (int i = 0; i < 2; i++)
            {
                var cell = new VisualElement { pickingMode = PickingMode.Ignore };
                cell.style.flexGrow = 1; cell.style.flexBasis = 0; cell.style.flexShrink = 1; cell.style.minWidth = 0;
                if (i == 0) cell.style.marginRight = 8;
                var pic = new VisualElement { pickingMode = PickingMode.Ignore };
                pic.style.height = 96;
                pic.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
                pic.style.borderTopWidth = pic.style.borderBottomWidth = pic.style.borderLeftWidth = pic.style.borderRightWidth = 2;
                areaThumb[i] = pic;
                var cap = Text("", "m-mono m-mono--muted");
                cap.style.whiteSpace = WhiteSpace.Normal;
                cap.style.fontSize = 11;
                areaCaption[i] = cap;
                cell.Add(pic);
                cell.Add(cap);
                areaThumbs.Add(cell);
            }
            rows.Insert(rows.IndexOf(areaRow.el) + 1, areaThumbs);
            abandonRow = ActionRow(setup, rows, "THE SEASON", "ABANDON  ›", null, () => Ask("ABANDON THE SEASON",
                "End this season where it stands? It goes into the record as broken.", () =>
                {
                    var d = Season.Load();
                    Season.Abandon(d);
                    Season.Save(d);
                    Pop();
                }));
            if (MatchSettings.debugAI)
            {
                SelectorRow(setup, rows, "AI MEMORY (DEBUG)", null, new[] { "OFF", "ON" },
                    () => MatchSettings.aiMemory ? 1 : 0, v => { MatchSettings.aiMemory = v == 1; RefreshOpponent(); });
                ActionRow(setup, rows, "FORGET ME (DEBUG)", "RESET  ›", null, () => { AIMemory.Reset(); RefreshOpponent(); });
            }
            ButtonNav(setup, "deployButton", Deploy);
            ButtonNav(setup, "setupBack", Pop);
            setup.onShow += () => { RefreshOpponent(); RefreshMap(); RefreshWings(); };
        }

        static readonly string[] WingOptions = { "BLUE", "RED", "GREEN", "YELLOW" };
        // A wing brings its doctrine (World/WingCreed, backlog 51): its line shows under the rows while a wing row has focus,
        // a tooltip at the control (the user's rule, 2026-12-08), the focused row's wing.
        Nav youWingNav, acrossWingNav;
        Label wingCreedLine;
        int creedRow = -1;   // 0 your wing's row focused, 1 the wing across, -1 neither

        void RefreshCreedLine()
        {
            wingCreedLine ??= root.Q<Label>("wingCreed");
            if (wingCreedLine == null) return;
            int w = creedRow == 0 ? MatchSettings.playerWing : creedRow == 1 ? MatchSettings.acrossWing : -1;
            var c = WingCreed.ForWing(w);
            wingCreedLine.text = c != null ? $"{WingOptions[w]} WING · {c.host.ToUpperInvariant()}\n{c.line}" : "";
            wingCreedLine.style.display = c != null ? DisplayStyle.Flex : DisplayStyle.None;
        }
        const string WingPrefPlayer = "sf_wing_player", WingPrefAcross = "sf_wing_across", NoMechsPref = "sf_no_mechs";
        static bool wingsRestored;

        void SaveWings()
        {
            if (setupSeason && season != null)
            {
                // Before a season's first engagement the wings are the run's (kept across ChooseArea's reload), not Skirmish's.
                season.playerWing = MatchSettings.playerWing;
                season.acrossWing = MatchSettings.acrossWing;
                Season.Save(season);
            }
            else
            {
                PlayerPrefs.SetInt(WingPrefPlayer, MatchSettings.playerWing);
                PlayerPrefs.SetInt(WingPrefAcross, MatchSettings.acrossWing);
            }
            RefreshWings();
            RefreshOpponent();   // the officer across is that wing's (AIMemory.EnsureOfficer)
        }

        /// <summary>The setup's rows (one may have changed the other) and the map legend, after the wings.</summary>
        void RefreshWings()
        {
            foreach (var r in setup.refresh) r();
            var you = root.Q("legendYouDot");
            var across = root.Q("legendAcrossDot");
            var label = root.Q<Label>("legendAcross");
            for (int w = 0; w < Wings.Count; w++)
            {
                string cls = "m-dot--" + Wings.Names[w].ToLowerInvariant();
                you?.EnableInClassList(cls, w == MatchSettings.playerWing);
                across?.EnableInClassList(cls, w == MatchSettings.acrossWing);
            }
            if (label != null) label.text = $"{WingOptions[MatchSettings.acrossWing]} WING";
            RefreshCreedLine();
            if (mapPreview != null)
            {
                mapPreview.ColorA = SFMapPreview.WingDot[MatchSettings.playerWing];
                mapPreview.ColorB = SFMapPreview.WingDot[MatchSettings.acrossWing];
                mapPreview.MarkDirtyRepaint();
            }
        }

        void OpenSetup(bool spectate)
        {
            if (setupSeason || seasonWingsOn)
            {
                // Back from a season (this scene or an earlier one): Skirmish takes the player's own saved wings again.
                int pw = PlayerPrefs.GetInt(WingPrefPlayer, Wings.Blue), aw = PlayerPrefs.GetInt(WingPrefAcross, Wings.Red);
                if (Wings.Valid(pw, aw)) { MatchSettings.playerWing = pw; MatchSettings.acrossWing = aw; }
                seasonWingsOn = false;
            }
            setupSeason = false;
            season = null;
            SeasonRows(false);
            setupSpectate = spectate;
            // A season's area still on the field (Back from season setup, or the menu after an engagement) is never
            // a Skirmish's: a new sector, or the next engagement's ground could be rehearsed.
            var sd = Season.Load(false);
            var onField = MapInfo.Instance;
            if (sd.active && onField != null && bootstrap != null
                && (onField.seed == Season.AreaSeed(sd.runSeed, sd.engagement, 0) || onField.seed == Season.AreaSeed(sd.runSeed, sd.engagement, 1)))
            {
                MatchSettings.mapSeed = 0;
                Reload(() => bootstrap.ReturnToMenu(), "SURVEYING A NEW SECTOR", "setup");
                return;
            }
            setupTitle.text = spectate ? "OBSERVER SETUP" : "OPERATION SETUP";
            setupCrumb.text = spectate ? "MAIN MENU  /  OBSERVE" : "MAIN MENU  /  SKIRMISH";
            deployButton.text = spectate ? "OBSERVE" : "DEPLOY";
            // Focus the button that starts it, the most likely next step.
            setup.focus = setup.items.FindIndex(n => n.el == deployButton);
            setup.onFocus = nav => { creedRow = nav == youWingNav ? 0 : nav == acrossWingNav ? 1 : -1; RefreshCreedLine(); };
            creedRow = -1;
            RefreshCreedLine();
            Push(setup);
        }

        // ---- A Season (Game/Season.cs): Operation setup in season mode
        AIDifficulty SetupGrade() => setupSeason && season != null ? Season.GradeOf(season.engagement) : MatchSettings.difficulty;
        bool SeasonWingsKept => setupSeason && season != null && season.engagement > 0;

        void SeasonRows(bool on)
        {
            if (newMapRow != null) newMapRow.el.style.display = on ? DisplayStyle.None : DisplayStyle.Flex;
            if (mechsRow != null) mechsRow.el.style.display = on ? DisplayStyle.None : DisplayStyle.Flex;
            if (areaRow != null) areaRow.el.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (abandonRow != null) abandonRow.el.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (areaThumbs != null) areaThumbs.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>The run on file (a new one if none), its wings put on, and its chosen area's map loaded: a map that is
        /// not the area's reloads the scene once and opens here again.</summary>
        void OpenSeason()
        {
            var d = Season.Load();
            if (Season.Settled)
            {
                Season.Settled = false;
                seasonNotice = d.active
                    ? $"The engagement left unfinished counts as lost. The season so far: {Season.Tally(d)}."
                    : d.lastSummary + " A new season begins.";
            }
            if (!d.active)
            {
                uint run;
                do run = (uint)UnityEngine.Random.Range(1, int.MaxValue) ^ (uint)DateTime.Now.Ticks; while (run == 0u);
                Season.Begin(d, MatchSettings.playerWing, MatchSettings.acrossWing, run);
                Season.Save(d);
            }
            uint want = Season.AreaSeed(d.runSeed, d.engagement, d.area);
            var map = MapInfo.Instance;
            if (map != null && map.seed != want && seasonReloadedFor != want)
            {
                seasonReloadedFor = want;
                setupSeason = true;   // Reload carries it to the next scene
                season = d;
                MatchSettings.mapSeed = want;
                Reload(() => bootstrap.ReturnToMenu(), "SURVEYING THE AREA", "setup");
                return;
            }
            if (map != null && map.seed != want) Debug.LogWarning($"[StarForge] season area {want} did not load (map {map.seed}): setup shows the map there is");
            seasonReloadedFor = 0u;
            MatchSettings.mapSeed = 0;   // the area is on the field: later loads (attract, Skirmish) draw their own
            season = d;
            setupSeason = true;
            setupSpectate = false;
            seasonWingsOn = true;
            MatchSettings.playerWing = d.playerWing;
            MatchSettings.acrossWing = d.acrossWing;
            SeasonRows(true);
            setupTitle.text = $"A SEASON  ·  ENGAGEMENT {d.engagement + 1} OF {Season.Engagements}";
            setupCrumb.text = $"MAIN MENU  /  A SEASON  ·  {d.wins} WON  ·  {d.losses} LOST" + (d.draws > 0 ? $"  ·  {d.draws} DRAWN" : "");
            deployButton.text = "DEPLOY";
            setup.focus = setup.items.FindIndex(n => n.el == deployButton);
            if (Top == setup) { setup.onShow?.Invoke(); SetFocus(setup, setup.focus, false); }
            else Push(setup);
            if (seasonNotice != null)
            {
                string note = seasonNotice;
                seasonNotice = null;
                After(0.3f, () => Ask("THE SEASON", note, () => { }));
            }
        }

        void ChooseArea(int area)
        {
            season.area = area;
            Season.Save(season);
            OpenSeason();   // loads the other area's map
        }

        void RefreshOpponent()
        {
            var d = SetupGrade();
            oppKicker.text = setupSpectate ? "BOTH COMMANDERS" : "OPPONENT PROFILE";
            oppName.text = DifficultyName(d);
            SetTier(oppName, oppPortrait, (int)d);
            // Headings use the world's names (lore section 13): the staff across the field, by its grade.
            oppPortraitTag.text = setupSpectate ? $"BOTH STAFFS  ·  GRADE {(int)d + 1}" : $"OPPOSING STAFF  ·  GRADE {(int)d + 1}";   // the name beside it says which
            oppBlurb.text = DifficultyBlurb(d) + (setupSpectate ? "\nTwo of them, one a side. Spectated matches teach the AI nothing about you." : "");
            oppBars.Clear();
            float apm = Apm(d), react = Reaction(d);
            StatRow(oppBars, "ACTIONS / MINUTE", apm / 330f, $"{apm:0}");
            StatRow(oppBars, "REACTION", Mathf.InverseLerp(1.1f, 0.15f, react), $"{react:0.00} s");
            // The officer across the field and its staff's read of you (the user's call, 2026-12-04: shown in the
            // world's words, not behind debugAI; the raw dossier and the memory controls stay debug-only).
            // Never when watching two AIs, nor with memory off (the debug toggle: the file is not this match's).
            bool rival = !setupSpectate && MatchSettings.aiMemory;
            var file = rival ? AIMemory.LoadKeepingOfficer(MatchSettings.acrossWing) : null;
            oppOfficer.text = rival ? AIMemory.OfficerName(file, MatchSettings.acrossWing) : "";
            oppOfficer.style.display = rival ? DisplayStyle.Flex : DisplayStyle.None;
            oppRead.text = rival ? StaffRead.SetupLine(file, MatchSettings.acrossWing) : "";
            oppRead.style.display = rival ? DisplayStyle.Flex : DisplayStyle.None;
            if (MatchSettings.debugAI)
            {
                var mem = AIMemory.Load();
                memoryStatus.text = !MatchSettings.aiMemory ? "Memory off: every match starts from its default doctrine."
                    : mem.games == 0 ? "It has never played you."
                    : $"It has played you {mem.games} time{(mem.games == 1 ? "" : "s")} (won {mem.aiWins}). Last read: {mem.lastRead}.";
            }
            else memoryStatus.text = setupSpectate ? "" : "It plays by your rules: it sees only what its units see, gives the orders you can, and has a limited number of actions a minute.";
        }

        /// <summary>Both candidate areas of this engagement, the chosen one outlined (CPU pictures, cached by seed).</summary>
        void RefreshAreaThumbs()
        {
            if (areaThumbs == null || !setupSeason || season == null) return;
            for (int i = 0; i < 2; i++)
            {
                uint s = Season.AreaSeed(season.runSeed, season.engagement, i);
                var pic = areaThumb[i];
                pic.style.backgroundImage = Background.FromTexture2D(Season.AreaPreview(s));
                var edge = new StyleColor(i == season.area ? new Color(0.45f, 0.75f, 1f) : new Color(0.12f, 0.14f, 0.18f));
                pic.style.borderTopColor = pic.style.borderBottomColor = pic.style.borderLeftColor = pic.style.borderRightColor = edge;
                areaCaption[i].text = $"{(i == 0 ? "FIRST" : "SECOND")}: {Season.Traits(s)}";
            }
        }

        void RefreshMap()
        {
            var map = MapInfo.Instance;
            if (map == null) return;
            RefreshAreaThumbs();
            if (mapTex == null) mapTex = RenderMap(map, 512);
            if (mapTex != null) mapPreview.style.backgroundImage = Background.FromTexture2D(mapTex);
            float size = map.mapSize;
            Vector2 a = map.StartPos(0) / size, b = map.StartPos(1) / size;
            mapPreview.BaseA = a;
            mapPreview.BaseB = b;
            mapPreview.Ore.Clear();
            int seams = 0;
            if (map.oreRoot != null)
                foreach (Transform t in map.oreRoot)
                {
                    if (!t.gameObject.activeInHierarchy) continue;
                    seams++;
                    mapPreview.Ore.Add(new Vector2(t.position.x / size, t.position.z / size));
                }
            mapPreview.MarkDirtyRepaint();
            mapPreview.Animate = true;
            uint s = map.seed;
            mapName.text = $"VESPER · SECTOR {(char)('A' + s % 26)}{(char)('A' + s / 26 % 26)}-{s / 676 % 10000:0000}";
            mapStats.text = setupSeason
                ? $"{Season.Traits(s)}  ·  BASES {Vector2.Distance(map.StartPos(0), map.StartPos(1)):0} M APART"
                : $"{size:0} × {size:0} M  ·  {seams} ORE SEAMS  ·  BASES {Vector2.Distance(map.StartPos(0), map.StartPos(1)):0} M APART";
        }

        /// <summary>The battlefield from above, once, before any unit exists (as the HUD's minimap).</summary>
        static Texture2D RenderMap(MapInfo map, int res)
        {
            float size = map.mapSize;
            var go = new GameObject("MenuMapCapture");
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
            var rt = RenderTexture.GetTemporary(res, res, 24, RenderTextureFormat.ARGB32);
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            var req = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req);
            else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
            RenderSettings.fog = fog;
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(res, res, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "MenuMap" };
            tex.ReadPixels(new Rect(0, 0, res, res), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            Destroy(go);
            return tex;
        }

        void Deploy()
        {
            if (deploying || bootstrap == null) return;
            deploying = true;
            bool spectate = setupSpectate;
            bool inSeason = setupSeason && !spectate;
            Sound(AudioDirector.MenuCue.Confirm);
            ShowVeil(spectate ? "OBSERVATION" : "DEPLOYING", false);
            After(0.45f, () =>
            {
                try
                {
                    MatchSettings.spectate = spectate;
                    MatchFromMenu = !spectate;
                    DeployedFromMenu = true;
                    var keepGrade = MatchSettings.difficulty;
                    if (inSeason)
                    {
                        // The engagement is on file as begun: left unfinished it counts as lost (Season.Load).
                        var d = Season.Load();
                        if (d.engagement == 0) { d.playerWing = MatchSettings.playerWing; d.acrossWing = MatchSettings.acrossWing; }
                        // The veterans go onto the field (taken once by StartMatch); the file keeps none until the match's
                        // end says who walked off it, so an engagement left unfinished carries no one on.
                        Season.Pending = d.veterans;
                        d.veterans = new SeasonVeteran[0];
                        d.inProgress = true;
                        Season.Save(d);
                        season = d;
                        Season.InMatch = true;
                        MatchSettings.difficulty = Season.GradeOf(d.engagement);   // read by StartMatch only
                    }
                    try { bootstrap.StartMatch(); }
                    finally { MatchSettings.difficulty = keepGrade; Season.Pending = null; }
                    bootstrap.SetSpeed(GameSettings.Speeds[GameSettings.StartSpeed]);
                }
                finally
                {
                    deploying = false;
                    HideVeil(0.3f);
                }
            });
        }

        /// <summary>Covers the screen, then reloads the scene through <paramref name="act"/>; the
        /// next scene's controller lifts the veil (and opens <paramref name="open"/>).</summary>
        void Reload(Action act, string title, string open = null)
        {
            if (deploying) return;
            deploying = true;
            CloseModal(false);
            ShowVeil(title, false);
            veilOnLoad = true;
            veilOnLoadTitle = title;
            openOnLoad = open;
            openSpectate = setupSpectate;
            openSeason = setupSeason;
            After(0.4f, () => { deploying = false; act(); });
        }

        // ------------------------------------------------------------ settings
        ScrollView settingsRows;
        Label settingsDescTitle, settingsDescText;
        VisualElement settingsDesc;
        Label[] settingsTabs;
        int settingsTab;

        void BuildSettings()
        {
            settings = NewPage("pageSettings", true, "↑↓", "SELECT", "←→", "CHANGE", "Q E", "TAB", "ESC", "BACK");
            settingsRows = root.Q<ScrollView>("settingsRows");
            settingsRows.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            settingsRows.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            settingsDesc = root.Q("settingsDesc");
            settingsDescTitle = root.Q<Label>("settingsDescTitle");
            settingsDescText = root.Q<Label>("settingsDescText");
            settings.scroll = settingsRows;
            settingsTabs = Tabs(settings, "settingsTabs", new[] { "GAMEPLAY", "DISPLAY", "GRAPHICS", "AUDIO", "CONTROLS" }, SetSettingsTab);
            settings.tab = dir => SetSettingsTab((settingsTab + dir + settingsTabs.Length) % settingsTabs.Length);
            settings.onFocus = nav =>
            {
                settingsDescTitle.text = nav.title ?? "";
                settingsDescText.text = nav.desc ?? "";
            };
            settings.onShow = () => SetSettingsTab(settingsTab);
            settingsReset = ButtonNav(settings, "settingsReset", () => Ask("RESET SETTINGS",
                "Put every setting back to how the game came: camera, readout, volumes, full screen at the display's own resolution, 60 fps, and the High preset?", () =>
                {
                    GameSettings.ResetAll();
                    DisplaySettings.ResetAll();
                    QualityController.ResetCustom();
                    QualityController.Current = SFQuality.High;
                    DisplayModes.Set(true, rememberWindow: false);
                    ApplySettings();
                    SetSettingsTab(settingsTab);
                }));
            settingsReset.title = "RESET TO DEFAULTS";
            settingsReset.desc = "Every setting back to how the game came: camera, readout, volumes, full screen at the display's own resolution, 60 fps, and the High preset.";
            settingsBack = ButtonNav(settings, "settingsBack", Pop);
            settingsBack.title = "BACK";
            settingsBack.desc = "Settings are saved as you change them.";
        }

        Nav settingsReset, settingsBack;

        void SetSettingsTab(int tab) => ShowSettingsTab(tab, 0);

        /// <summary>Builds a tab's rows with <paramref name="focus"/> on: a tab is rebuilt in place when one
        /// choice changes another's list (a window has other sizes than full screen; the dynamic
        /// resolution's floors sit under the render scale).</summary>
        void ShowSettingsTab(int tab, int focus)
        {
            settingsTab = tab;
            for (int i = 0; i < settingsTabs.Length; i++) settingsTabs[i].EnableInClassList("m-tab--active", i == tab);
            settingsRows.Clear();
            ResetItems(settings);
            var p = settings;
            var c = settingsRows.contentContainer;
            switch (tab)
            {
                case 0:
                    SelectorRow(p, c, "EDGE PANNING", "Push the pointer against an edge of the screen to move the camera. Panels stop it except in the last few points at the very edge.",
                        new[] { "OFF", "ON" }, () => GameSettings.EdgePan ? 1 : 0, v => { GameSettings.EdgePan = v == 1; ApplySettings(); });
                    SliderRow(p, c, "CAMERA PAN SPEED", "How fast WASD, the arrows and the screen edge move the camera, at any zoom.",
                        () => Mathf.InverseLerp(0.5f, 2f, GameSettings.PanSpeed), v => { GameSettings.PanSpeed = Mathf.Lerp(0.5f, 2f, v); ApplySettings(); },
                        v => $"{Mathf.Lerp(0.5f, 2f, v) * 100f:0}%");
                    SliderRow(p, c, "CAMERA TURN SPEED", "How fast Q and E turn the camera.",
                        () => Mathf.InverseLerp(0.5f, 2f, GameSettings.RotateSpeed), v => { GameSettings.RotateSpeed = Mathf.Lerp(0.5f, 2f, v); ApplySettings(); },
                        v => $"{Mathf.Lerp(0.5f, 2f, v) * 100f:0}%");
                    SelectorRow(p, c, "STARTING GAME SPEED", "The speed a match begins at. ',' and '.' change it while you play, and a pause keeps it.",
                        GameSettings.SpeedNames, () => GameSettings.StartSpeed, v => GameSettings.StartSpeed = v);
                    SelectorRow(p, c, "PERFORMANCE READOUT", "Frames a second and the render scale, in the top bar during a match.",
                        new[] { "HIDDEN", "SHOWN" }, () => GameSettings.ShowPerformance ? 1 : 0, v => { GameSettings.ShowPerformance = v == 1; ApplySettings(); });
                    break;
                case 1:
                    DisplayRows(p, c);
                    break;
                case 2:
                    GraphicsRows(p, c);
                    break;
                case 3:
                    SliderRow(p, c, "MASTER VOLUME", "Everything the game plays.",
                        () => GameSettings.MasterVolume, v => { GameSettings.MasterVolume = v; ApplySettings(); }, v => $"{v * 100f:0}%");
                    SliderRow(p, c, "MUSIC", "The score, under the master volume. Calm while you build, tense when the enemy is near, louder in a fight.",
                        () => GameSettings.MusicVolume, v => { GameSettings.MusicVolume = v; ApplySettings(); }, v => $"{v * 100f:0}%");
                    SliderRow(p, c, "EFFECTS", "Guns, explosions and machines, under the master volume.",
                        () => GameSettings.EffectsVolume, v => { GameSettings.EffectsVolume = v; ApplySettings(); }, v => $"{v * 100f:0}%");
                    SliderRow(p, c, "AMBIENCE", "Wind, water, fire and birds, under the master volume.",
                        () => GameSettings.AmbienceVolume, v => { GameSettings.AmbienceVolume = v; ApplySettings(); }, v => $"{v * 100f:0}%");
                    SliderRow(p, c, "INTERFACE", "The menus' clicks and sweeps.",
                        () => GameSettings.InterfaceVolume, v => GameSettings.InterfaceVolume = v, v => $"{v * 100f:0}%");
                    break;
                default:
                    BuildKeys(c);
                    break;
            }
            settingsDesc.style.display = tab == 4 ? DisplayStyle.None : DisplayStyle.Flex;
            settings.items.Add(settingsReset);
            settings.items.Add(settingsBack);
            if (focus <= 0) settingsRows.scrollOffset = Vector2.zero;
            SetFocus(settings, focus, true);
        }

        /// <summary>Shows every row's value again and the focused row's description (a preset changes them all).</summary>
        void RefreshSettings()
        {
            foreach (var r in settings.refresh) r();
            if (presetNav != null) presetNav.desc = QualityController.Blurb(QualityController.Current);
            if (settings.focus >= 0 && settings.focus < settings.items.Count) settings.onFocus?.Invoke(settings.items[settings.focus]);
        }

        Nav presetNav;
        static readonly float[] ScaleSteps = { 0.5f, 0.55f, 0.6f, 0.65f, 0.7f, 0.75f, 0.8f, 0.85f, 0.9f, 0.95f, 1f };
        static readonly float[] FloorSteps = { 0.95f, 0.9f, 0.85f, 0.8f, 0.75f, 0.7f, 0.65f, 0.6f, 0.55f, 0.5f };

        static int Nearest(float[] steps, float v)
        {
            int best = 0;
            for (int i = 1; i < steps.Length; i++) if (Mathf.Abs(steps[i] - v) < Mathf.Abs(steps[best] - v)) best = i;
            return best;
        }

        void DisplayRows(Page p, VisualElement c)
        {
            SelectorRow(p, c, "DISPLAY MODE", "Full screen fills the display at its own shape. A window can be dragged to any size and comes back at the size it was left at.",
                new[] { "WINDOW", "FULL SCREEN" }, () => DisplayModes.FullScreenChoice ? 1 : 0,
                v => { DisplayModes.Set(v == 1); ShowSettingsTab(1, 0); });

            bool fs = DisplayModes.FullScreenChoice;
            var sizes = fs ? DisplaySettings.FullScreenSizes() : DisplaySettings.WindowSizes();
            var cur = fs ? DisplaySettings.FullScreenTarget() : DisplaySettings.WindowTarget();
            int chosen = sizes.IndexOf(cur);
            if (chosen < 0) { sizes.Add(cur); chosen = sizes.Count - 1; }
            var native = DisplaySettings.DisplaySize();
            var names = new string[sizes.Count];
            for (int i = 0; i < sizes.Count; i++) names[i] = $"{sizes[i].x}×{sizes[i].y}" + (fs && sizes[i] == native ? " NATIVE" : "");
            SelectorRow(p, c, "RESOLUTION", fs
                    ? "The full-screen resolution, at the display's own shape. Native is the sharpest; a lower one draws fewer pixels and softens the interface too. Render scale, under Graphics, trades only the battlefield's sharpness."
                    : "The window's size. Several screen shapes are offered, so the game can be seen as other displays show it. A window dragged to a new size keeps it.",
                names, () => chosen, v => { chosen = v; DisplayModes.Choose(fs, sizes[v]); });

            var caps = new[] { DisplaySettings.FrameCap.Fps30, DisplaySettings.FrameCap.Fps60, DisplaySettings.FrameCap.Display, DisplaySettings.FrameCap.Unlimited };
            var capNames = new string[caps.Length];
            for (int i = 0; i < caps.Length; i++) capNames[i] = DisplaySettings.CapName(caps[i]);
            SelectorRow(p, c, "FRAME RATE LIMIT", "The frame rate the game aims for. 60 keeps a laptop cooler and quieter. The display's own rate is smoother on a fast screen, and dynamic resolution then gives up sharpness sooner to keep up. With vsync on, a display 60 does not divide shows more: 72 on 144 Hz, its full rate on 75, 90 or 100 Hz, with sharpness still judged by the limit. Past the display's rate only with vsync off.",
                capNames, () => (int)DisplaySettings.Cap, v => DisplaySettings.Cap = caps[v]);
            SelectorRow(p, c, "VSYNC", "Each frame waits for the display, so the picture never tears. Off, frames show as soon as they are drawn, with tearing on fast pans.",
                new[] { "OFF", "ON" }, () => DisplaySettings.VSync ? 1 : 0, v => DisplaySettings.VSync = v == 1);
            SelectorRow(p, c, "INTERFACE SIZE", "The menus and the battle interface. 100% is the largest that fits every screen shape; smaller leaves more of the field in view on a large display.",
                DisplaySettings.UiSizeNames, () => Nearest(DisplaySettings.UiSizes, DisplaySettings.UiSize), v => DisplaySettings.UiSize = DisplaySettings.UiSizes[v]);
        }

        void GraphicsRows(Page p, VisualElement c)
        {
            static GraphicsOptions O() => QualityController.Options;
            void Set(Func<GraphicsOptions, GraphicsOptions> f) { QualityController.SetOption(f); RefreshSettings(); }

            presetNav = SelectorRow(p, c, "PRESET", QualityController.Blurb(QualityController.Current), QualityController.OrderNames,
                () => Array.IndexOf(QualityController.Order, QualityController.Current),
                v => { int at = settings.focus; QualityController.Current = QualityController.Order[v]; ShowSettingsTab(2, at); });   // the floors offered follow its render scale

            var scaleNames = new string[ScaleSteps.Length];
            for (int i = 0; i < ScaleSteps.Length; i++) scaleNames[i] = $"{ScaleSteps[i] * 100f:0}%";
            SelectorRow(p, c, "RENDER SCALE", "The share of the screen's resolution the battlefield is drawn at while the load allows; the interface always draws at full resolution. Lower is faster and softer.",
                scaleNames, () => Nearest(ScaleSteps, O().renderScale),
                v =>
                {
                    int at = settings.focus;
                    Set(g =>
                    {
                        bool fixedScale = g.minScale >= g.renderScale - 0.001f;
                        g.renderScale = ScaleSteps[v];
                        g.minScale = fixedScale ? g.renderScale : Mathf.Min(g.minScale, g.renderScale);
                        return g;
                    });
                    ShowSettingsTab(2, at);   // the floors offered sit under the render scale
                });

            float rs = O().renderScale;
            var floors = new List<float>();
            foreach (var f in FloorSteps) if (f < rs - 0.001f) floors.Add(f);
            var floorNames = new string[floors.Count + 1];
            floorNames[0] = "OFF";
            for (int i = 0; i < floors.Count; i++) floorNames[i + 1] = $"TO {floors[i] * 100f:0}%";
            var floorArr = floors.ToArray();
            SelectorRow(p, c, "DYNAMIC RESOLUTION", "How far the render scale may drop when the frame rate falls behind; it climbs back as the load eases. Off holds the render scale fixed.",
                floorNames, () => { var g = O(); return g.minScale >= g.renderScale - 0.001f || floorArr.Length == 0 ? 0 : 1 + Nearest(floorArr, g.minScale); },
                v => Set(g => { g.minScale = v == 0 ? g.renderScale : floorArr[v - 1]; return g; }));
            SelectorRow(p, c, "DYNAMIC AIM", "What dynamic resolution keeps a heavy fight for. Sharper lets it settle near 40 fps for more pixels, as High does; smoother gives pixels up sooner to stay near 50 fps or more.",
                new[] { "SMOOTHER", "SHARPER" }, () => O().sharpAim ? 1 : 0, v => Set(g => { g.sharpAim = v == 1; return g; }));
            SelectorRow(p, c, "UPSCALER", "How a battlefield drawn below 100% is stretched to the screen. FSR 1 keeps edges crisp; bilinear is softer.",
                new[] { "BILINEAR", "FSR 1" }, () => O().fsr ? 1 : 0, v => Set(g => { g.fsr = v == 1; return g; }));
            SelectorRow(p, c, "ANTI-ALIASING", "Smooths the edges of units, buildings and trees. Each step costs more on a desktop graphics card than on a Mac's chip.",
                new[] { "OFF", "2X MSAA", "4X MSAA" }, () => O().msaa >= 4 ? 2 : O().msaa >= 2 ? 1 : 0, v => Set(g => { g.msaa = v == 2 ? 4 : v == 1 ? 2 : 1; return g; }));
            SliderRow(p, c, "SHADOW DISTANCE", "How far from the camera shadows are drawn. Further costs frames in a big fight.",
                () => Mathf.InverseLerp(50f, 250f, O().shadowDistance),
                v => Set(g => { g.shadowDistance = Mathf.Round(Mathf.Lerp(50f, 250f, v)); return g; }),
                v => $"{Mathf.Lerp(50f, 250f, v):0} M", 40);
            SelectorRow(p, c, "SHADOW DETAIL", "The sharpness of shadow edges: the size of the sun's shadow map.",
                new[] { "LOW", "MEDIUM", "HIGH" }, () => O().shadowResolution >= 4096 ? 2 : O().shadowResolution >= 2048 ? 1 : 0,
                v => Set(g => { g.shadowResolution = v == 2 ? 4096 : v == 1 ? 2048 : 1024; return g; }));
            SelectorRow(p, c, "AMBIENT OCCLUSION", "Soft contact shading where units meet the ground and in every crevice.",
                new[] { "OFF", "ON" }, () => O().ambientOcclusion ? 1 : 0, v => Set(g => { g.ambientOcclusion = v == 1; return g; }));
            SelectorRow(p, c, "TEXTURE QUALITY", "The resolution of ground, model and effect textures. Lower saves graphics memory on a machine short of it.",
                new[] { "QUARTER", "HALF", "FULL" }, () => 2 - O().textureLimit, v => Set(g => { g.textureLimit = 2 - v; return g; }));
            SelectorRow(p, c, "ANISOTROPIC FILTERING", "Keeps the ground sharp as it recedes toward the horizon.",
                new[] { "OFF", "ON" }, () => O().anisotropic ? 1 : 0, v => Set(g => { g.anisotropic = v == 1; return g; }));
            SliderRow(p, c, "GRASS DENSITY", "How much grass and how many wildflowers are grown.",
                () => O().grassDensity, v => Set(g => { g.grassDensity = Mathf.Max(0.1f, Mathf.Round(v * 100f) / 100f); return g; }),
                v => $"{Mathf.Max(0.1f, v) * 100f:0}%");
            SliderRow(p, c, "GRASS DISTANCE", "How far from the camera grass is drawn.",
                () => Mathf.InverseLerp(60f, 260f, O().grassDistance),
                v => Set(g => { g.grassDistance = Mathf.Round(Mathf.Lerp(60f, 260f, v)); return g; }),
                v => $"{Mathf.Lerp(60f, 260f, v):0} M", 40);
        }

        // ------------------------------------------------------------ field manual
        ScrollView unitList, opponentScroll, manualKeys, chronicleScroll, ordersScroll;
        VisualElement manualUnits, manualOpponent, manualControls, manualChronicle, manualOrders, unitStats, unitTags;
        Label unitKicker, unitTitle, unitRole, unitBlurb;
        Image unitIcon;
        Label[] manualTabs;
        int manualTab;
        UnitDef[] catalog;
        VisualElement selectedUnit;

        static readonly string[] CategoryNames = { "STRUCTURES", "WORKERS", "INFANTRY", "VEHICLES", "AIRCRAFT", "CREATURES", "THE MECH" };

        static int Category(UnitDef d)
        {
            if (d.type == UnitType.Mech) return 6;
            if (d.building) return 0;
            if (d.harvester || d.builder) return 1;
            if (d.organic) return 5;
            if (d.flying) return 4;
            if (d.upgradeClass == UnitClass.Infantry) return 2;
            return 3;
        }

        void BuildManual()
        {
            manual = NewPage("pageManual", true, "↑↓", "SELECT", "Q E", "TAB", "ESC", "BACK");
            unitList = root.Q<ScrollView>("unitList");
            opponentScroll = root.Q<ScrollView>("opponentScroll");
            manualKeys = root.Q<ScrollView>("manualKeys");
            chronicleScroll = root.Q<ScrollView>("chronicleScroll");
            ordersScroll = root.Q<ScrollView>("ordersScroll");
            for (int i = 0; i < 3; i++)
            {
                var d = (AIDifficulty)i;
                var tag = root.Q<Label>("rosterTag" + i);
                tag.text = $"{DifficultyName(d)} · {Apm(d):0} APM · {Reaction(d):0.00} S";
                AddPortrait(tag.parent, manual).tab = 1;
            }
            foreach (var sv in new[] { unitList, opponentScroll, manualKeys, chronicleScroll, ordersScroll })
            {
                sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
                sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            }
            manualUnits = root.Q("manualUnits");
            manualOpponent = root.Q("manualOpponent");
            manualControls = root.Q("manualControls");
            manualChronicle = root.Q("manualChronicle");
            manualOrders = root.Q("manualOrders");
            unitStats = root.Q("unitStatRows");   // "unitStats" is the HUD's selection label
            unitTags = root.Q("unitTags");
            unitKicker = root.Q<Label>("unitKicker");
            unitTitle = root.Q<Label>("unitTitle");
            unitRole = root.Q<Label>("unitRole");
            unitBlurb = root.Q<Label>("unitBlurb");
            unitIcon = root.Q<Image>("unitIcon");
            unitIcon.scaleMode = ScaleMode.ScaleToFit;
            manualTabs = Tabs(manual, "manualTabs", new[] { "UNITS", "THE OPPONENT", "CONTROLS", "CHRONICLE", "THE ORDERS" }, SetManualTab);
            manual.tab = dir => SetManualTab((manualTab + dir + manualTabs.Length) % manualTabs.Length);
            manual.onShow = () => SetManualTab(manualTab);
            manualBack = ButtonNav(manual, "manualBack", Pop);

            // The opponent, as the player is told it (HUDController.OpponentHelp): each
            // paragraph's first sentence is its heading.
            Prose(opponentScroll, HUDController.OpponentHelp);
            // The world, as the player is told it (LoreText; canon in docs/lore/starforge-lore.md).
            Prose(chronicleScroll, LoreText.Chronicle, LoreText.PlateFor);
            BuildOrders(ordersScroll);
            BuildKeys(manualKeys.contentContainer);
        }

        /// <summary>The Field Manual's page on the eight knightly orders (lore section 7's table):
        /// each one's standard, its motto in the Old Language with the gloss, its teaching and
        /// its repute. The standards are the Mechs' own (<c>OrderStandards</c>).</summary>
        static void BuildOrders(ScrollView into)
        {
            into.Add(Text(LoreText.OrdersHead, "m-prose-head"));
            into.Add(Text(LoreText.OrdersIntro, "m-prose-text"));
            foreach (var o in LoreText.Orders)
            {
                var row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.AddToClassList("m-prose-entry");
                int index = OrderStandards.IndexOf(o.name);
                var sprite = index >= 0 ? OrderStandards.Icon(index) : null;
                if (sprite != null)
                {
                    // The sprite is the banner's square, squeezed in the atlas: stretched back, as the HUD draws it.
                    var img = new Image { sprite = sprite, scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore };
                    img.style.width = 112; img.style.height = 112; img.style.flexShrink = 0;
                    img.style.marginLeft = 12; img.style.marginRight = 6;
                    row.Add(img);
                }
                var col = new VisualElement { pickingMode = PickingMode.Ignore };
                col.AddToClassList("m-prose-col");
                col.Add(Text(o.name.ToUpperInvariant(), "m-prose-head"));
                string motto = LoreText.Motto(o.name);
                if (motto != null) col.Add(Text(motto, "m-prose-text"));
                bool glossed = motto != null && motto.Contains(o.teaching);   // the gloss already says it
                col.Add(Text(glossed ? $"Standard: {o.standard}." : $"Standard: {o.standard}. {o.teaching}", "m-prose-text"));
                col.Add(Text($"By repute: {o.repute}", "m-prose-text"));
                row.Add(col);
                into.Add(row);
            }
            into.Add(Text(LoreText.OrdersFoot, "m-prose-text"));
        }

        /// <summary>Paragraphs split by a blank line, each one's first sentence its heading.</summary>
        /// <param name="plate">Null, or which entries have a picture: the heading to its USS class.</param>
        static void Prose(ScrollView into, string text, Func<string, string> plate = null)
        {
            foreach (var para in text.Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries))
            {
                int dot = para.IndexOf(". ", StringComparison.Ordinal);
                string head = (dot > 0 ? para.Substring(0, dot + 1) : para).TrimEnd('.').ToUpperInvariant();
                string body = dot > 0 ? para.Substring(dot + 2) : "";
                string picture = plate?.Invoke(head);
                VisualElement col = into;
                if (picture != null)
                {
                    // The picture at the left, its entry beside it.
                    var row = new VisualElement { pickingMode = PickingMode.Ignore };
                    row.AddToClassList("m-prose-entry");
                    var img = new VisualElement { pickingMode = PickingMode.Ignore };
                    img.AddToClassList("m-plate");
                    img.AddToClassList(picture);
                    row.Add(img);
                    col = new VisualElement { pickingMode = PickingMode.Ignore };
                    col.AddToClassList("m-prose-col");
                    row.Add(col);
                    into.Add(row);
                }
                col.Add(Text(head, "m-prose-head"));
                if (body.Length > 0) col.Add(Text(body, "m-prose-text"));
            }
        }

        void SetManualTab(int tab)
        {
            manualTab = tab;
            for (int i = 0; i < manualTabs.Length; i++) manualTabs[i].EnableInClassList("m-tab--active", i == tab);
            manualUnits.style.display = tab == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            manualOpponent.style.display = tab == 1 ? DisplayStyle.Flex : DisplayStyle.None;
            manualControls.style.display = tab == 2 ? DisplayStyle.Flex : DisplayStyle.None;
            manualChronicle.style.display = tab == 3 ? DisplayStyle.Flex : DisplayStyle.None;
            manualOrders.style.display = tab == 4 ? DisplayStyle.Flex : DisplayStyle.None;
            ResetItems(manual);
            manual.onFocus = null;
            manual.scroll = tab == 0 ? unitList : tab == 1 ? opponentScroll : tab == 2 ? manualKeys : tab == 3 ? chronicleScroll : ordersScroll;
            if (tab == 0) BuildUnitList();
            manual.items.Add(manualBack);
            if (tab != 0) manual.scroll.scrollOffset = Vector2.zero;
            SetFocus(manual, 0, true);
        }

        Nav manualBack;

        void BuildUnitList()
        {
            unitList.Clear();
            if (catalog == null)
            {
                var cat = UnitCatalog.Load();
                var list = new List<UnitDef>();
                if (cat != null && cat.defs != null)
                    // The numbers the game plays with: Defs hands out copies with TacticalRules.Apply's
                    // ranges, damage, speeds and hulls; the assets keep the old ones on purpose.
                    foreach (var d in cat.defs) if (d != null && !d.neutral) list.Add(Defs.Get(d.type) ?? d);
                list.Sort((a, b) =>
                {
                    int ca = Category(a), cb = Category(b);
                    return ca != cb ? ca.CompareTo(cb) : a.cost != b.cost ? a.cost.CompareTo(b.cost) : string.CompareOrdinal(a.displayName, b.displayName);
                });
                catalog = list.ToArray();
            }
            int lastCat = -1;
            foreach (var d in catalog)
            {
                int c = Category(d);
                if (c != lastCat) { lastCat = c; unitList.Add(Text(CategoryNames[c], "m-list-head")); }
                var item = new VisualElement();
                item.AddToClassList("m-unit-item");
                var icon = new Image { image = d.icon, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                icon.AddToClassList("m-unit-item-icon");
                item.Add(icon);
                item.Add(Text(d.displayName.ToUpperInvariant(), "m-unit-item-name"));
                if (d.cost > 0) item.Add(Text($"{d.cost}", "m-unit-item-cost"));
                unitList.Add(item);
                var def = d;
                var nav = Register(manual, new Nav { el = item, title = d.displayName });
                nav.activate = () => ShowUnit(def, item);
                item.RegisterCallback<ClickEvent>(_ => Activate(manual, nav));
            }
            manual.onFocus = nav =>
            {
                for (int i = 0; i < catalog.Length && i < manual.items.Count; i++)
                    if (manual.items[i] == nav) { ShowUnit(catalog[i], nav.el); return; }
            };
        }

        void ShowUnit(UnitDef d, VisualElement item)
        {
            if (selectedUnit != null) selectedUnit.RemoveFromClassList("m-unit-item--selected");
            selectedUnit = item;
            item.AddToClassList("m-unit-item--selected");
            unitIcon.image = d.icon;
            unitKicker.text = CategoryNames[Category(d)];
            unitTitle.text = d.displayName.ToUpperInvariant();
            var role = new StringBuilder();
            if (d.producer != UnitType.None) role.Append($"FROM {NameOf(d.producer)}  ·  ");
            if (d.cost > 0) role.Append($"{d.cost} ORE  ·  ");
            if (d.supplyCost > 0) role.Append($"{d.supplyCost} SUPPLY  ·  ");
            if (d.buildTime > 0f) role.Append($"{d.buildTime:0} S  ·  ");
            if (d.hotkey != '\0' && d.hotkey != ' ') role.Append($"KEY {char.ToUpperInvariant(d.hotkey)}  ·  ");
            unitRole.text = role.Length > 5 ? role.ToString(0, role.Length - 5) : "";
            unitBlurb.text = string.IsNullOrEmpty(d.blurb) ? "No field notes." : d.blurb;

            float maxHp = 1f, maxDps = 1f, maxRange = 1f, maxSpeed = 1f, maxSight = 1f;
            foreach (var o in catalog)
            {
                if (o.type == UnitType.Mech) continue;
                maxHp = Mathf.Max(maxHp, o.hp);
                maxDps = Mathf.Max(maxDps, Dps(o));
                maxRange = Mathf.Max(maxRange, o.range);
                maxSpeed = Mathf.Max(maxSpeed, o.speed);
                maxSight = Mathf.Max(maxSight, o.sight);
            }
            unitStats.Clear();
            StatRow(unitStats, "HIT POINTS", d.hp / maxHp, $"{d.hp:0}");
            float dps = Dps(d);
            StatRow(unitStats, "DAMAGE / SECOND", dps / maxDps, d.Armed ? $"{dps:0.#}" : "—");
            StatRow(unitStats, "RANGE", d.range / maxRange, d.Armed ? $"{d.range:0} M" : "—");
            if (!d.building) StatRow(unitStats, "SPEED", d.speed / maxSpeed, $"{d.speed:0.#} M/S");
            StatRow(unitStats, "SIGHT", d.sight / maxSight, $"{d.sight:0} M");

            unitTags.Clear();
            void Tag(string t, bool warn = false) { var l = Text(t, "m-tag"); if (warn) l.AddToClassList("m-tag--warn"); unitTags.Add(l); }
            if (d.Armed) Tag(d.hitsAir && d.hitsGround ? "GROUND + AIR" : d.hitsAir ? "ANTI-AIR ONLY" : "GROUND TARGETS");
            if (d.flying) Tag("FLIES");
            if (d.heavyArmour) Tag("ARMOURED");
            if (d.splash > 0f) Tag("SPLASH");
            if (d.minRange > 0f) Tag($"MIN RANGE {d.minRange:0} M");
            if (d.harvester) Tag("MINES ORE");
            if (d.builder) Tag("BUILDS");
            if (d.organic) Tag("ORGANIC");
            if (d.supplyGive > 0) Tag($"+{d.supplyGive} SUPPLY");
            if (d.ignite > 0f) Tag("SETS FIRES");
            if (d.requires != UnitType.None) Tag($"NEEDS {NameOf(d.requires)}", true);
        }

        /// <summary>Sustained damage a second: a magazine's rounds over their cooldowns and the reload
        /// (Apply's numbers), not the burst rate between two rounds.</summary>
        static float Dps(UnitDef d)
        {
            if (!d.Armed || d.cooldown <= 0f) return 0f;
            if (d.magazine > 1) return d.damage * d.magazine / (d.magazine * d.cooldown + d.reloadTime);
            if (d.magazine == 1) return d.damage / (d.cooldown + d.reloadTime);
            return d.damage / d.cooldown;
        }

        string NameOf(UnitType t)
        {
            if (catalog != null) foreach (var d in catalog) if (d.type == t) return d.displayName.ToUpperInvariant();
            return t.ToString().ToUpperInvariant();
        }

        /// <summary>The key reference (PlayerController's keys; the README's Controls table says the same).</summary>
        void BuildKeys(VisualElement into)
        {
            void Head(string t) => into.Add(Text(t, "m-keys-head"));
            void K(string text, params string[] keys)
            {
                var row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.AddToClassList("m-keyrow");
                var ks = new VisualElement { pickingMode = PickingMode.Ignore };
                ks.AddToClassList("m-keyrow-keys");
                foreach (var k in keys) ks.Add(Key(k));
                row.Add(ks);
                row.Add(Text(text, "m-keyrow-text"));
                into.Add(row);
            }
            Head("CAMERA");
            K("Pan", "W", "A", "S", "D", "ARROWS", "SCREEN EDGE");
            K("Turn", "Q", "E");
            K("Zoom", "WHEEL");
            K("Grab the ground", "MIDDLE DRAG");
            K("Centre on the selection", "SPACE");
            K("Save the view to a camera spot / go back to it", "CTRL + OPTION + 1-4", "OPTION + 1-4");
            K("Go to a camera spot as in StarCraft II (fn on a MacBook; macOS may keep Ctrl + F5-F8 for itself)", "F5-F8", "CTRL + F5-F8");
            K("To the latest alert; again for the ones before", "TAB");
            K("Select the next Foundry and look at it", "BACKSPACE");
            Head("SELECTION");
            K("Select, or drag a box", "CLICK", "DRAG");
            K("Every unit of that type on screen", "DOUBLE-CLICK", "CTRL + CLICK");
            K("Add to the selection", "SHIFT");
            K("Make a group / add the selection to it / recall it", "CTRL + 1-0", "SHIFT + 1-0", "1-0");
            K("Go to a group", "1-0 TWICE");
            K("Groups on the bar: click selects, double-click goes there, Shift-click adds", "GROUP BAR");
            K("Next idle Digger / every idle Digger (fn on a MacBook; or the IDLE button, Ctrl-click for all)", "F1", "SHIFT + F1");
            K("The whole army", "F2");
            Head("ORDERS");
            K("Move, attack or mine", "RIGHT-CLICK");
            K("Hurry: no cover, straight there", "DOUBLE RIGHT-CLICK");
            K("Attack-move", "R");
            K("Stop / hold position", "C", "H");
            Head("BUILDING AND TRAINING");
            K("Digger: basic structures (Foundry F, Bunkhouse B, Garrison G, Sentinel N, Workshop V)", "B");
            K("Digger: advanced structures (Armory U, Airfield L, Biolab O, Mech Bay Y, Field Hospital H)", "V");
            K("Back out of a build card", "X", "ESC");
            K("Foundry trains", "U", "J", "K");
            K("Garrison trains", "T", "K", "F", "M", "N", "B", "G");
            K("Workshop trains", "M", "L", "F", "T", "K");
            K("Airfield trains", "F", "G");
            K("Biolab trains", "T", "G", "V", "Z");
            K("Cancel the last in the queue", "X");
            K("Field Hospital on its own: press twice to dismantle it (half its cost back)", "X");
            Head("THE MECH");
            K("Mech Bay upgrades: servos, armour, weapons, hardpoint, targeting", "V", "B", "N", "M", "K");
            K("Find your Mech", "CLICK THE MECH STRIP");
            Head("THE GAME");
            K("Pause", "P");
            K("Slower / faster", ",", ".");
            K("Menu", "ESC");
            if (MatchSettings.debugAI) K("AI inspector (debug)", "I");
        }

        // ------------------------------------------------------------ service record
        void BuildRecord()
        {
            record = NewPage("pageRecord", true, "↑↓", "SELECT", "ENTER", "CONFIRM", "ESC", "BACK");
            ButtonNav(record, "recordBack", Pop);
            ButtonNav(record, "recordErase", () => Ask("ERASE SERVICE RECORD", "Every victory, defeat and engagement on record will be gone for good. The AI's own memory of you is not touched.", () =>
            {
                ServiceRecord.Erase();
                Season.EraseHistory();   // the seasons served; a season under way stays
                RefreshRecord();
            }));
            record.onShow = RefreshRecord;
        }

        void RefreshRecord()
        {
            var r = ServiceRecord.Load();
            var tiles = root.Q("recordTiles");
            tiles.Clear();
            VisualElement Tile(string label, string value, string sub, bool last = false)
            {
                var t = new SFFrame { Tab = false, pickingMode = PickingMode.Ignore };
                t.AddToClassList("m-tile");
                if (last) t.AddToClassList("m-tile--last");
                t.Add(Text(label, "m-tile-label"));
                t.Add(Text(value, "m-tile-value"));
                if (sub != null) t.Add(Text(sub, "m-tile-sub"));
                tiles.Add(t);
                return t;
            }
            var sd = Season.Load(false);
            string engSub = r.draws > 0 ? $"{r.draws} drawn" : null;
            if (sd.served > 0) engSub = (engSub != null ? engSub + " · " : "") + $"{sd.served} season{(sd.served == 1 ? "" : "s")}, best {sd.bestWins} won";
            Tile("ENGAGEMENTS", $"{r.matches}", engSub);
            Tile("VICTORIES", $"{r.wins}", r.fastestWin > 0f ? $"fastest {ServiceRecord.Clock(r.fastestWin)}" : null);
            Tile("DEFEATS", $"{r.losses}", null);
            var rate = new SFFrame { Tab = false, pickingMode = PickingMode.Ignore };
            rate.AddToClassList("m-tile");
            var rateRow = new VisualElement { pickingMode = PickingMode.Ignore };
            rateRow.AddToClassList("m-tile-row");
            var ring = new SFRing { Value = r.WinRate, pickingMode = PickingMode.Ignore };
            ring.AddToClassList("m-ring");
            rateRow.Add(ring);
            var rateText = new VisualElement { pickingMode = PickingMode.Ignore };
            rateText.Add(Text("WIN RATE", "m-tile-label"));
            rateText.Add(Text(r.matches > 0 ? $"{r.WinRate * 100f:0}%" : "—", "m-tile-value"));
            rateRow.Add(rateText);
            rate.Add(rateRow);
            tiles.Add(rate);
            Tile("TIME IN COMMAND", ServiceRecord.Hours(r.seconds), $"{r.ore:N0} ore mined", true);

            var by = root.Q("recordByOpponent");
            by.Clear();
            for (int d = 0; d < 3; d++)
            {
                int w = r.winsBy[d], l = r.lossesBy[d];
                StatRow(by, DifficultyName((AIDifficulty)d), w + l > 0 ? (float)w / (w + l) : 0f, $"{w} – {l}");
            }
            by.Add(Text("", "m-text"));
            StatRow(by, "UNITS FIELDED", 1f, $"{r.produced:N0}", true);
            StatRow(by, "STRUCTURES RAISED", 1f, $"{r.built:N0}", true);
            StatRow(by, "ENEMY LOSSES", r.killed + r.lost > 0 ? (float)r.killed / (r.killed + r.lost) : 0f, $"{r.killed:N0}");
            StatRow(by, "OWN LOSSES", r.killed + r.lost > 0 ? (float)r.lost / (r.killed + r.lost) : 0f, $"{r.lost:N0}");

            var recent = root.Q("recordRecent");
            recent.Clear();
            if (r.recent.Count == 0)
                recent.Add(Text("No engagements yet. Matches you deploy from Skirmish are recorded here; spectated and cheated ones are not.", "m-text m-text--muted"));
            foreach (var e in r.recent)
            {
                var row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.AddToClassList("m-recent-row");
                var badge = Text(ResultName(e.result), "m-badge");
                badge.AddToClassList(e.result == 1 ? "m-badge--win" : e.result == 0 ? "m-badge--loss" : "m-badge--draw");
                row.Add(badge);
                row.Add(Text($"{DifficultyName((AIDifficulty)e.difficulty)}  ·  {ServiceRecord.Clock(e.seconds)}", "m-recent-text"));
                row.Add(Text(e.when, "m-recent-when"));
                recent.Add(row);
            }
        }

        // ------------------------------------------------------------ credits
        VisualElement creditsRoll, creditsViewport;

        void BuildCredits()
        {
            credits = NewPage("pageCredits", true, "ESC", "BACK");
            creditsRoll = root.Q("creditsRoll");
            creditsViewport = root.Q("creditsViewport");
            ButtonNav(credits, "creditsBack", Pop);
            void Head(string t) => creditsRoll.Add(Text(t, "m-credit-head"));
            void Name(string t) => creditsRoll.Add(Text(t, "m-credit-name"));
            void Line(string t) => creditsRoll.Add(Text(t, "m-credit-text"));
            Head("A GAME BY");
            Name("Simon Gergely");
            Line("Design, code and art. Rebuilt in Unity from the original C++ and Metal StarForge.");
            Head("ILLUSTRATIONS");
            Name("Simon Gergely, with Google Gemini");
            Line("The title art, the Chronicle's plates and the opponent's portraits · made with an image model for Quenchstone");
            Line("The knightly orders' standards and the command cards' emblems · likewise");
            Line("The intro · the title art set in motion by a video model");
            Line("Hull plating and its battle damage, crater soil, ground detail, blast marks, the survey grid, the cape fabric and the HUD frame · surfaces made with an image model");
            Line("Some textures carried over from the original StarForge were made with an image generator too");
            Head("ENGINE");
            Name("Unity 6 · Universal Render Pipeline");
            Head("TYPEFACES");
            Name("Inter");
            Line("The Inter Project Authors (Rasmus Andersson) · SIL Open Font License 1.1");
            Name("Roboto Mono");
            Line("The Roboto Mono Project Authors (Christian Robertson, Google) · Apache License 2.0");
            Name("Cinzel");
            Line("The Cinzel Project Authors (Natanael Gama) · SIL Open Font License 1.1");
            Head("TERRAIN, ROCK AND PLANT SCANS");
            Name("Poly Haven");
            Name("ambientCG");
            Line("CC0");
            Head("CHARACTER ANIMATION");
            Name("Kay Lousberg");
            Line("KayKit Character Animations · CC0");
            Name("Ian Mason");
            Line("100STYLE motion capture, ianxmason.com/100style · CC BY 4.0 · step cycles cut out, looped and moved onto our soldiers");
            Name("Quaternius");
            Line("Universal Animation Library · CC0");
            Head("ANIMALS AND CREATURES");
            Name("Quaternius");
            Line("Animals Pack, Animal Pack Vol. 2, Easy Animated Enemy Pack, Farm Animals Pack · CC0");
            Head("FIRE AND EXPLOSIONS");
            Name("JangaFX");
            Line("EmberGen free VDB animations, rendered into flipbooks · CC0");
            Head("SOUND");
            Name("Kenney");
            Line("Sci-Fi Sounds, Impact Sounds, Interface Sounds · CC0");
            Name("Ben Jaszczak, Brian Nelson, Kevin Heras, Matthew Nanney");
            Line("The Free Firearm Sound Library · CC0");
            Name("kheetor · AntumDeluge · Department64 · rubberduck");
            Line("Falling trees, creaks, wood and metal · CC0, via OpenGameArt");
            Head("MUSIC");
            Name("wolfgang · yoiyami · Joth · Samza · cynicmusic");
            Name("Juhani Junkala (SubspaceAudio) · yd · Emma_MA");
            Line("At Home · First Light Particles · Contemplation · Peaceful Forest · Calm Ambient 1 · A Place I Call Home · Insistent · Pressure · Menace · Battle Theme A · Determined Pursuit · Epic Boss Battle · QaziJamJam · CC0, via OpenGameArt");
            Head("EVERY ASSET AND ITS LICENCE");
            Line("THIRD-PARTY.md, beside the game's source on GitHub (SiGe11/StarForge2). Quenchstone is free and is never sold. Its own code is under PolyForm Noncommercial 1.0.0, its own art, sound and writing under CC BY-NC 4.0.");
            Head("");
            Name("Thank you for playing.");
        }

        void ScrollCredits(float dt)
        {
            float view = creditsViewport.resolvedStyle.height, h = creditsRoll.resolvedStyle.height;
            if (float.IsNaN(view) || float.IsNaN(h) || h < 1f) return;
            creditsY += dt * 38f;
            if (creditsY > h + 40f) creditsY = -view;
            creditsRoll.style.translate = new Translate(0f, view - creditsY);
        }

        // ------------------------------------------------------------ pause
        Label pauseInfo;
        VisualElement sitrepRows;

        void BuildPause()
        {
            pause = NewPage("pagePause", false, "↑↓", "SELECT", "ENTER", "CONFIRM", "ESC", "RESUME");
            pauseInfo = root.Q<Label>("pauseInfo");
            sitrepRows = root.Q("sitrepRows");
            var nav = root.Q("pauseNav");
            NavItem(pause, nav, "", "RESUME", null, () => bootstrap.TogglePause(), "resumeButton");
            NavItem(pause, nav, "", "SETTINGS", null, () => Push(settings), "pauseSettingsButton");
            NavItem(pause, nav, "", "FIELD MANUAL", null, () => Push(manual), "pauseManualButton");
            NavItem(pause, nav, "", "RESTART", null, () => Ask("RESTART", StarForge.Campaign.Campaign.InMatch
                    ? "Fight this field again from its start?"
                    : "Start the match again from the beginning, on a new battlefield? This one will not count.",
                () => Rematch()), "restartButton");
            NavItem(pause, nav, "", CampaignTextOf("ui.pause.skip"), null, LeavePrologue, "skipPrologueButton");
            NavItem(pause, nav, "", "SURRENDER", null, () => Ask("SURRENDER", "Concede the match? It counts as a defeat.",
                () => { if (!MatchSettings.spectate) bootstrap.Surrender(); }), "surrenderButton", true);
            NavItem(pause, nav, "", "MAIN MENU", null, () => Ask("LEAVE THE MATCH", Season.InMatch
                    ? "Return to the main menu? In a season the engagement counts as lost."
                    : "Return to the main menu? The match will be abandoned and not recorded.",
                () => Reload(() => bootstrap.ReturnToMenu(), "RETURNING TO COMMAND")), "menuReturnButton");
            NavItem(pause, nav, "", "QUIT TO DESKTOP", null, AskQuit, "quitButton2", true);
            pause.onShow = RefreshPause;
        }

        void RefreshPause()
        {
            if (world == null || bootstrap == null) return;
            int t = Mathf.FloorToInt(world.time);
            string opp = bootstrap.AI != null ? DifficultyName(bootstrap.AI.Difficulty) : "";
            pauseInfo.text = $"{t / 60}:{t % 60:00}  ·  {(MatchSettings.spectate ? "OBSERVING" : "OPPONENT")} {opp}  ·  SPEED x{bootstrap.Speed:0.##}";
            var surrender = root.Q("surrenderButton");
            if (surrender != null) surrender.style.display = MatchSettings.spectate ? DisplayStyle.None : DisplayStyle.Flex;
            var skip = root.Q("skipPrologueButton");
            if (skip != null) skip.style.display = Fought != null && Fought.Mission.Id == Prologue && !Fought.Data.Won(Prologue) ? DisplayStyle.Flex : DisplayStyle.None;
            var restart = root.Q("restartButton");   // a season's field is fought once
            if (restart != null) restart.style.display = Season.InMatch ? DisplayStyle.None : DisplayStyle.Flex;

            int me = player != null ? player.team : 0;
            int army = 0, structures = 0, workers = 0;
            foreach (var u in world.units)
            {
                if (!Unit.Live(u) || u.team != me || u.deserted) continue;
                if (u.def.building) structures++;
                else if (u.def.harvester) workers++;
                else if (!u.def.neutral) army++;
            }
            var F = world.factions[me];
            sitrepRows.Clear();
            void R(string label, string value)
            {
                var row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.AddToClassList("m-sitrep-row");
                row.Add(Text(label, "m-sitrep-label"));
                row.Add(Text(value, "m-sitrep-value"));
                sitrepRows.Add(row);
            }
            R("ORE", $"{F.ore}");
            R("SUPPLY", $"{F.supplyUsed} / {world.SupplyCap(me)}");
            R("ARMY", $"{army}");
            R("WORKERS", $"{workers}");
            R("STRUCTURES", $"{structures}");
            R("ORE MINED", $"{F.oreMined}");
            R("ENEMY LOSSES", $"{F.killed}");
            R("OWN LOSSES", $"{F.lost}");
        }

        void Rematch()
        {
            if (AfterMission()) return;
            if (Season.InMatch)
            {
                // A season goes on to its next engagement (or, run over, a new season) on setup; the next area's map is
                // the one the reload builds (a new season's comes with its own reload).
                var d = Season.Load(false);
                if (d.active) MatchSettings.mapSeed = Season.AreaSeed(d.runSeed, d.engagement, d.area);
                Reload(() => bootstrap.ReturnToMenu(), "RETURNING TO COMMAND", "setup");
                return;
            }
            speedOnLoad = true;
            MatchSettings.mapSeed = 0;   // "on a new battlefield": a seed a trial left pinned in the Editor would give the same map again
            Reload(() => bootstrap.Restart(), MatchSettings.spectate ? "OBSERVATION" : "REDEPLOYING");
        }

        // ------------------------------------------------------------ after-action report
        Label endTitle, endSubtitle, endDossier, endRecord;
        VisualElement endBars, debriefPanel, debriefShade, endOppColumn, endPortrait;
        Label endOppName, endOppLine, endPortraitTag, endOppOfficer, endNoteTitle, endNote;
        Portrait endPortraitP;
        Button showReport;
        BarChartElement endStyleChart;
        Nav rematchNav;
        bool viewingField;
        static readonly string[] BeliefLabels = { "Rushing", "Macro", "Turtling", "Harassing", "Expanding", "Teching" };

        void BuildDebrief()
        {
            debrief = NewPage("pageDebrief", false, "←→", "SELECT", "ENTER", "CONFIRM", "ESC", "VIEW FIELD");
            endTitle = root.Q<Label>("endTitle");
            endSubtitle = root.Q<Label>("endSubtitle");
            endDossier = root.Q<Label>("endDossier");
            endRecord = root.Q<Label>("endRecord");
            endBars = root.Q("endBars");
            endOppColumn = root.Q("endOpponentColumn");
            endPortrait = root.Q("endPortrait");
            endPortraitTag = root.Q<Label>("endPortraitTag");
            endOppName = root.Q<Label>("endOppName");
            endOppLine = root.Q<Label>("endOppLine");
            endOppOfficer = root.Q<Label>("endOppOfficer");
            endNoteTitle = root.Q<Label>("endNoteTitle");
            endNote = root.Q<Label>("endNote");
            endPortraitP = AddPortrait(endPortrait, debrief);
            endStyleChart = root.Q<BarChartElement>("endStyleChart");
            debriefPanel = root.Q("debriefPanel");
            debriefShade = root.Q("debriefShade");
            showReport = root.Q<Button>("showReportButton");
            showReport.clicked += () => SetViewField(false);
            var nav = root.Q("debriefNav");
            Button B(string name, string text, string cls)
            {
                var b = new Button { name = name, text = text, focusable = false };
                b.AddToClassList("m-btn");
                b.AddToClassList(cls);
                nav.Add(b);
                return b;
            }
            B("rematchButton", "REMATCH", "m-btn--primary");
            B("viewFieldButton", "VIEW BATTLEFIELD", "m-btn--ghost");
            B("endMenuButton", "MAIN MENU", "m-btn--ghost");
            rematchNav = ButtonNav(debrief, "rematchButton", Rematch);
            ButtonNav(debrief, "viewFieldButton", () => SetViewField(true));
            ButtonNav(debrief, "endMenuButton", () => Reload(() => bootstrap.ReturnToMenu(), "RETURNING TO COMMAND"));
            root.Q("rematchButton").style.marginLeft = 0;
            root.Q("rematchButton").style.marginRight = 14;
            root.Q("viewFieldButton").style.marginRight = 14;
            root.Q("endDossierColumn").style.display = MatchSettings.debugAI ? DisplayStyle.Flex : DisplayStyle.None;
            // In a row the arrows are left and right.
            foreach (var n in debrief.items) { var me = n; me.adjust = dir => { SetFocus(debrief, (debrief.focus + dir + debrief.items.Count) % debrief.items.Count, false); }; }
        }

        /// <summary>The engagement into the run on file (once: it is no longer in progress after), the Rematch button
        /// turned into the season's next step, and the line for the report.</summary>
        string SeasonResult(int result)
        {
            var d = Season.Load(false);
            if (d.active && d.inProgress)
            {
                d.inProgress = false;
                // Who walks off this field goes on to the next (whatever the result: a defeat's survivors still serve).
                var ledger = FindAnyObjectByType<HUDController>()?.Iron;
                var vets = Season.Survivors(world, player != null ? player.team : 0,
                    u => ledger != null ? (ledger.Names(u, world, out int painted), painted) : (null, -1));
                Season.Record(d, result);
                if (d.active) d.veterans = vets;
                Season.Save(d);
            }
            season = d;
            ((Button)rematchNav.el).text = d.active ? "NEXT ENGAGEMENT" : "NEW SEASON";
            if (!d.active) return d.lastSummary;
            return $"Season: {d.engagement} of {Season.Engagements} engagements fought, {Season.Tally(d)}"
                   + $" ({Season.BreakingDefeats - d.losses} more defeat{(Season.BreakingDefeats - d.losses == 1 ? "" : "s")} end it)."
                   + Season.GoingOn(d);
        }

        void SetViewField(bool view)
        {
            viewingField = view;
            // Looking at the field, the page lets the pointer through (edge panning); its button does not.
            debrief.el.pickingMode = view ? PickingMode.Ignore : PickingMode.Position;
            debriefPanel.EnableInClassList("m-debrief--hidden", view);
            debriefShade.style.display = view ? DisplayStyle.None : DisplayStyle.Flex;
            showReport.EnableInClassList("m-show-report--visible", view && bootstrap != null && bootstrap.State == MatchState.Ended);
            UpdateChrome();
        }

        void OnMatchEnded(int winner)
        {
            int me = player != null ? player.team : 0;
            bool drawn = world.Drawn, won = world.Won(me);
            int result = drawn ? 2 : won ? 1 : 0;
            endTitle.RemoveFromClassList("m-end-title--defeat");
            endTitle.RemoveFromClassList("m-end-title--draw");
            if (MatchSettings.spectate)
            {
                endTitle.text = drawn ? "DRAW" : $"{Wings.NameOf(world.Won(0) ? 0 : 1).ToUpperInvariant()} WINS";
                endTitle.EnableInClassList("m-end-title--defeat", !drawn && !world.Won(0));
            }
            else
            {
                endTitle.text = drawn ? "DRAW" : won ? "VICTORY" : "DEFEAT";   // both sides gone in one tick
                endTitle.EnableInClassList("m-end-title--defeat", !won && !drawn);
            }
            endTitle.EnableInClassList("m-end-title--draw", drawn);
            int t = Mathf.FloorToInt(world.time);
            endSubtitle.text = $"{t / 60}:{t % 60:00} · opponent {bootstrap.AI.Difficulty}";
            if (world.ReckoningTeam == me) endSubtitle.text += " · cheat mode: the animals had the last word";
            else if (!MatchSettings.spectate && result == 0) endSubtitle.text += " · <i>Lighttheinto gangen</i> — gone into the light";
            ((Button)rematchNav.el).text = MatchSettings.spectate ? "WATCH AGAIN" : "REMATCH";
            if (bootstrap.Mission?.LossText != null) endSubtitle.text += " · " + bootstrap.Mission.LossText;
            string seasonLine = Season.InMatch && !world.cheated ? SeasonResult(result) : null;
            root.Q<Label>("vsLeft").text = MatchSettings.spectate ? Wings.NameOf(0).ToUpperInvariant() : "YOU";
            root.Q<Label>("vsRight").text = MatchSettings.spectate ? Wings.NameOf(1).ToUpperInvariant() : "OPPONENT";
            // The opponent's hologram beside the summary (not when watching two AIs, nor beside the debug dossier).
            // Both columns read debugAI here, at the match's end, so a mid-session toggle shows one of them, never both.
            var diff = bootstrap.AI.Difficulty;
            root.Q("endDossierColumn").style.display = MatchSettings.debugAI ? DisplayStyle.Flex : DisplayStyle.None;
            endOppColumn.style.display = !MatchSettings.debugAI && !MatchSettings.spectate ? DisplayStyle.Flex : DisplayStyle.None;
            SetTier(endOppName, endPortrait, (int)diff);
            endOppName.text = DifficultyName(diff);
            endPortraitP.dim = result == 1;
            endPortraitTag.text = result == 1 ? "SIGNAL LOST" : $"OPPOSING STAFF  ·  GRADE {(int)diff + 1}";
            endOppLine.text = (result == 1 ? "Outfought. " : result == 0 ? "It held the field. " : "Neither side stands. ")
                + $"{Apm(diff):0} actions a minute, {Reaction(diff):0.00} s reactions.";

            var F = world.factions[me];
            var E = world.factions[1 - me];
            endBars.Clear();
            // The officer's name and the intercepted note: only for a match the staff learnt from (deployed from the
            // menu, memory on, not spectated, not cheated: Commander.EndMatch has already filed it).
            bool noted = MatchFromMenu && !MatchSettings.spectate && !world.cheated && bootstrap.AI.Learns;
            var ai0 = bootstrap.AI;
            endOppOfficer.text = noted ? AIMemory.OfficerName(ai0.Memory, Wings.Of(1)) : "";
            endNote.text = noted ? StaffRead.Note(ai0.Memory, new StaffRead.Facts
            {
                style = ai0.ReadStyle(), opening = ai0.OpeningStyle(), plan = (int)ai0.LongestPlan(),
                planPaid = ai0.PlanPaid(ai0.LongestPlan()), result = result, onFile = ai0.Memory.games,
            }, Wings.Of(1)) : "";
            var show = noted ? DisplayStyle.Flex : DisplayStyle.None;
            endOppOfficer.style.display = endNoteTitle.style.display = endNote.style.display = show;

            VsRow("ORE MINED", F.oreMined, E.oreMined);
            if (F.bearingsTaken + E.bearingsTaken + F.sheetsDrawn + E.sheetsDrawn > 0)
            {
                VsRow("BEARINGS TAKEN", F.bearingsTaken, E.bearingsTaken);
                VsRow("SHEETS DRAWN", F.sheetsDrawn, E.sheetsDrawn);
            }
            VsRow("UNITS PRODUCED", F.unitsProduced, E.unitsProduced);
            VsRow("STRUCTURES BUILT", F.structuresBuilt, E.structuresBuilt);
            VsRow("UNITS DESTROYED", F.killed, E.killed);
            VsRow("UNITS LOST", F.lost, E.lost);

            // The service record takes only matches the menu launched, never spectated or cheated ones.
            if (MatchFromMenu && !MatchSettings.spectate && !world.cheated)
            {
                var rec = ServiceRecord.Load();
                rec.Add(result, bootstrap.AI.Difficulty, world.time, true, F.oreMined, F.unitsProduced, F.structuresBuilt, F.killed, F.lost);
                rec.Save();
                endRecord.text = $"Service record updated: {Count(rec.wins, "victory", "victories")}, {Count(rec.losses, "defeat", "defeats")} " +
                                 $"in {Count(rec.matches, "engagement", "engagements")} ({rec.WinRate * 100f:0}% won).";
            }
            else endRecord.text = MatchSettings.spectate ? "Spectated matches are not recorded."
                : world.cheated ? "A match played with the cheat is not recorded." : "";
            MissionReport(result);
            if (seasonLine != null) endRecord.text = seasonLine + (endRecord.text.Length > 0 ? "\n" + endRecord.text : "");

            if (!MatchSettings.debugAI) return;   // the dossier is the AI's internal read of you
            var ai = bootstrap.AI;
            var vals = new float[BeliefLabels.Length];
            var txt = new string[BeliefLabels.Length];
            for (int i = 0; i < vals.Length; i++)
            {
                vals[i] = ai.StyleShare((PlayerStrat)i);
                txt[i] = $"{vals[i] * 100f:0}%";
            }
            endStyleChart.SetData(BeliefLabels, vals, txt, (int)ai.DominantStyle());
            int favourite = 0;
            for (int i = 1; i < (int)Strategy.Count; i++)
                if (ai.Selector.timeIn[i] > ai.Selector.timeIn[favourite]) favourite = i;
            var sb = new StringBuilder();
            sb.Append($"It read you as mostly {AINames.Of(ai.DominantStyle())}, and spent most of the match on ");
            sb.Append($"{AINames.Of((Strategy)favourite)} (switched plans {ai.Dbg.switches} times).");
            if (MatchSettings.spectate) sb.Append("\nSpectated matches are not remembered.");
            else if (MatchSettings.aiMemory)
                sb.Append($"\nIt will remember this. Matches on record: {ai.Memory.games}. Next time it starts from what worked against you.");
            else sb.Append("\nMemory was off, so it will not remember this match.");
            endDossier.text = sb.ToString();
        }

        void VsRow(string label, int you, int them)
        {
            float max = Mathf.Max(1, Mathf.Max(you, them));
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("m-vsrow");
            row.Add(Text($"{you}", "m-vs-val"));
            var lb = new VisualElement { pickingMode = PickingMode.Ignore };
            lb.AddToClassList("m-vs-bar");
            lb.AddToClassList("m-vs-bar--left");
            var lf = new VisualElement { pickingMode = PickingMode.Ignore };
            lf.AddToClassList("m-vs-fill");
            lf.AddToClassList("m-vs-fill--you");
            lf.style.width = Length.Percent(you / max * 100f);
            lb.Add(lf);
            row.Add(lb);
            row.Add(Text(label, "m-vs-label"));
            var rb = new VisualElement { pickingMode = PickingMode.Ignore };
            rb.AddToClassList("m-vs-bar");
            var rf = new VisualElement { pickingMode = PickingMode.Ignore };
            rf.AddToClassList("m-vs-fill");
            rf.AddToClassList("m-vs-fill--them");
            rf.style.width = Length.Percent(them / max * 100f);
            rb.Add(rf);
            row.Add(rb);
            var r = Text($"{them}", "m-vs-val");
            r.AddToClassList("m-vs-val--right");
            row.Add(r);
            endBars.Add(row);
        }

        // ------------------------------------------------------------ dialog
        void Ask(string title, string body, Action ok)
        {
            PlainAsk();
            confirmTitle.text = title;
            confirmBody.text = body;
            confirmAction = ok;
            modalOpen = true;
            modal.AddToClassList("m-modal--visible");
            SetModalFocus(0);   // Cancel first: nothing is lost by a stray Enter
            Sound(AudioDirector.MenuCue.Open);
            UpdateHints();
        }

        void SetModalFocus(int i)
        {
            modalFocus = i;
            confirmCancel.EnableInClassList("m-focus", i == 0);
            confirmOk.EnableInClassList("m-focus", i == 1);
        }

        void CloseModal(bool ok)
        {
            if (!modalOpen) return;
            modalOpen = false;
            modal.RemoveFromClassList("m-modal--visible");
            var act = confirmAction;
            confirmAction = null;
            Sound(ok ? AudioDirector.MenuCue.Select : AudioDirector.MenuCue.Back);
            UpdateHints();
            if (ok) act?.Invoke();
        }

        void AskQuit() => Ask("QUIT", "Leave Quenchstone and return to the desktop?", Quit);

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------ splash and veil
        // The intro clip over the splash, while it plays (IntroClip: the built player's first title only).
        IntroClip intro;

        void ShowSplash()
        {
            splashOut = false;
            splashArtT = 0f;
            splash.AddToClassList("m-splash--visible");
            splash.RemoveFromClassList("m-splash--out");
            splashEmblem.Animate = true;
            // The splash is shown again on every Menu state until a key dismisses it: a later call must not
            // drop the clip the first one started (TryStart answers null from the second time on).
            if (intro == null) intro = IntroClip.TryStart(root, GameSettings.MasterVolume);
            if (intro != null) HushFor(intro);
        }

        // The clip has its own sound and a spoken line: the game's music and ambience (all of AudioDirector) stay
        // silent under it and come up as it fades. ApplySettings would undo this, but no page opens while it plays.
        void HushFor(IntroClip clip)
        {
            if (audioDir != null) audioDir.masterVolume = GameSettings.MasterVolume * (1f - clip.Level);
        }

        void DismissSplash()
        {
            if (splashOut || !splash.ClassListContains("m-splash--visible")) return;
            splashSeen = true;
            splashOut = true;
            Sound(AudioDirector.MenuCue.Select);
            splash.AddToClassList("m-splash--out");
            After(0.5f, () => HideSplash(true));
        }

        void HideSplash(bool now)
        {
            splash.RemoveFromClassList("m-splash--visible");
            splash.RemoveFromClassList("m-splash--out");
            splashEmblem.Animate = false;
            splashOut = false;
            OfferPrologue();
        }

        void ShowVeil(string title, bool instant)
        {
            veilTitle.text = title;
            veilTip.text = Tip();
            veilT = 0f;
            veil.pickingMode = PickingMode.Position;
            veil.AddToClassList("m-veil--shown");
            if (instant) veil.AddToClassList("m-veil--in");
            else After(0f, () => veil.AddToClassList("m-veil--in"));
            veilEmblem.Animate = true;
        }

        void HideVeil(float delay)
        {
            After(delay, () =>
            {
                veil.RemoveFromClassList("m-veil--in");
                veil.pickingMode = PickingMode.Ignore;
                After(0.36f, () =>
                {
                    if (veil.ClassListContains("m-veil--in")) return;
                    veil.RemoveFromClassList("m-veil--shown");
                    veilEmblem.Animate = false;
                });
            });
        }

        // ------------------------------------------------------------ the title's camera
        // Slow shots over the battlefield behind the title, cut through black. It drives
        // the camera only while nothing else does: a tool or trial that sets `scripted`, or
        // moves the camera itself, stops it for the rest of the visit to the menu.
        readonly List<Vector2> sights = new List<Vector2>();
        bool attractOn, attractDrove, dipping;
        int attractMoves, attractWait, lastSight = -1;
        float shotT, shotLen;
        Vector2 shotAt, shotDrift;
        float shotYaw, shotYawRate, shotDist0, shotDist1;
        System.Random attractRng;

        void StartAttract()
        {
            if (rig == null || world == null || world.Map == null) return;
            attractOn = true;
            attractDrove = false;
            attractWait = 3;   // let the camera's own Start place it first
            attractRng ??= new System.Random(Environment.TickCount);
        }

        void UpdateAttract(float dt)
        {
            if (!attractOn || rig == null) return;
            if (bootstrap == null || bootstrap.State != MatchState.Menu) { attractOn = false; return; }
            if (attractWait > 0)
            {
                if (--attractWait == 0)
                {
                    if (rig.scripted) { attractOn = false; return; }   // a tool already has the camera
                    attractMoves = rig.Moves;
                    NextShot();
                }
                return;
            }
            if (rig.scripted || rig.Moves != attractMoves)
            {
                attractOn = attractDrove = false;
                dip.RemoveFromClassList("m-dip--on");
                return;
            }
            shotT += dt;
            if (!dipping && shotT > shotLen - 0.6f) { dipping = true; dip.AddToClassList("m-dip--on"); }
            if (shotT >= shotLen) { NextShot(); return; }
            float k = shotT / shotLen;
            rig.Glide(shotAt + shotDrift * k, shotYaw + shotYawRate * shotT, Mathf.Lerp(shotDist0, shotDist1, k * k * (3f - 2f * k)));
        }

        float R(float a, float b) => a + (float)attractRng.NextDouble() * (b - a);

        void NextShot()
        {
            var map = world.Map;
            float size = map.mapSize;
            if (sights.Count == 0)
            {
                sights.Add(map.StartPos(0));
                sights.Add(map.StartPos(1));
                sights.Add(new Vector2(size * 0.5f, size * 0.5f));
                if (map.oreRoot != null)
                    for (int i = 0; i < map.oreRoot.childCount && sights.Count < 8; i += Mathf.Max(1, map.oreRoot.childCount / 5))
                    {
                        var p = map.oreRoot.GetChild(i).position;
                        sights.Add(new Vector2(p.x, p.z));
                    }
                for (int tries = 0; tries < 80 && sights.Count < 14; tries++)
                {
                    var p = new Vector2(R(30f, size - 30f), R(30f, size - 30f));
                    if (map.HeightAt(p) > map.waterLevel + 0.8f) sights.Add(p);
                }
            }
            int pick;
            do pick = attractRng.Next(sights.Count); while (pick == lastSight && sights.Count > 1);
            lastSight = pick;
            shotLen = R(13f, 18f);
            shotT = 0f;
            float driftAngle = R(0f, Mathf.PI * 2f);
            shotDrift = new Vector2(Mathf.Cos(driftAngle), Mathf.Sin(driftAngle)) * R(5f, 14f);
            shotAt = sights[pick];
            shotAt.x = Mathf.Clamp(shotAt.x, 20f, size - 20f - Mathf.Abs(shotDrift.x));
            shotAt.y = Mathf.Clamp(shotAt.y, 20f, size - 20f - Mathf.Abs(shotDrift.y));
            shotYaw = R(0f, 360f);
            shotYawRate = R(1.2f, 2.8f) * (attractRng.Next(2) == 0 ? -1f : 1f);
            shotDist0 = R(42f, 62f);
            shotDist1 = shotDist0 + R(-14f, -4f);
            rig.Snap(shotAt, shotYaw, shotDist0);
            attractDrove = true;
            dipping = false;
            dip.RemoveFromClassList("m-dip--on");
        }

        // ------------------------------------------------------------ illustrations
        // The key art (Art/keyart.jpg) drifts in on the splash and the veil; the opponent's dossier portraits
        // (Art/opponent_*.jpg, class m-portrait--<tier>) fade in when the tier changes, while their page is on
        // top (painted, not holograms: no flicker). Scale and tint only, so no layout work, and nothing runs
        // during a match.
        sealed class Portrait { public VisualElement el; public Page page; public int tab = -1; public float since = 9f; public bool dim; }
        readonly List<Portrait> portraits = new List<Portrait>();

        Portrait AddPortrait(VisualElement el, Page page)
        {
            var p = new Portrait { el = el, page = page };
            portraits.Add(p);
            return p;
        }

        void SetTier(Label name, VisualElement portrait, int tier)
        {
            if (name == null || portrait == null) return;
            for (int i = 0; i < 3; i++)
            {
                name.EnableInClassList("m-tier--" + i, i == tier);
                if (i == tier && !portrait.ClassListContains("m-portrait--" + i))
                {
                    // A new face starts dark and fades in (AnimatePortraits may already have run this frame).
                    foreach (var p in portraits) if (p.el == portrait) p.since = 0f;
                    portrait.style.unityBackgroundImageTintColor = new Color(1f, 1f, 1f, 0f);
                }
                portrait.EnableInClassList("m-portrait--" + i, i == tier);
            }
        }

        void AnimatePortraits(float now, float dt)
        {
            var top = Top;
            for (int i = 0; i < portraits.Count; i++)
            {
                var p = portraits[i];
                if (p.el == null || p.page != top || (p.tab >= 0 && manualTab != p.tab)) continue;
                p.since += dt;
                float a = Mathf.SmoothStep(0f, 1f, p.since / 0.45f);
                if (p.dim) a *= 0.5f;
                p.el.style.unityBackgroundImageTintColor = new Color(1f, 1f, 1f, a);
            }
        }

        static void Drift(VisualElement art, float t, float amount)
        {
            if (art == null) return;
            float s = 1f + amount * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            art.style.scale = new Scale(new Vector3(s, s, 1f));
        }

        // Commander.Init: 1.5 / 3 / 5.5 actions a second; reactions 0.9 / 0.45 / 0.22 s.
        static float Apm(AIDifficulty d) => d == AIDifficulty.Recruit ? 90f : d == AIDifficulty.Veteran ? 180f : 330f;
        static float Reaction(AIDifficulty d) => d == AIDifficulty.Recruit ? 0.9f : d == AIDifficulty.Veteran ? 0.45f : 0.22f;

        // ------------------------------------------------------------ words
        static string DifficultyName(AIDifficulty d) =>
            d == AIDifficulty.Recruit ? "RECRUIT" : d == AIDifficulty.Veteran ? "VETERAN" : "COMMANDER";

        static string DifficultyBlurb(AIDifficulty d) =>
            d == AIDifficulty.Recruit ? "90 actions per minute, slow reactions. Still scouts, still reads you."
            : d == AIDifficulty.Veteran ? "180 actions a minute with half-second reactions. A seasoned field officer."
            : "330 actions a minute with 0.22 s reactions: as fast as the best officers alive.";

        static string Count(int n, string one, string many) => $"{n} {(n == 1 ? one : many)}";

        static string ResultName(int r) => r == 1 ? "VICTORY" : r == 0 ? "DEFEAT" : "DRAW";

        static readonly string[] Tips =
        {
            "The AI sees only what its own units see. Kill its scout, or hide your army, and it has to guess.",
            "It reads how you play and picks its plan against that. Change your style and it will notice.",
            "Between matches it remembers you, and starts the next one from what worked against you.",
            "A Mech lands seven minutes after its bay is finished. Defend the bay until then.",
            "Your Mech is not under your command. Click the Mech strip to find it, and listen to what it tells you.",
            "A Digger with no Foundry to bring ore to waits with its load. Keep one standing.",
            "P pauses the match; ',' and '.' change the game speed, and a pause keeps it.",
            "Fire runs downwind through dry grass and groves. Scorchers set it on purpose.",
            "Maulers and Thumpers break towers; Lancers and Rocketeers break armour.",
            "Aircraft outlast anything that cannot shoot up. Bring Aegis tanks, Swifts, Spitters or Marksmen.",
            "Double right-click hurries an order: no cover, no turns, straight there.",
            "A soldier hit too hard, too far from friends, can break and run. Deserters camp behind their base.",
            "Rounds and blasts hurt your own side too. Your men hold fire while a friend is in the way: give them room.",
            "A downed aircraft strikes whatever it falls on. Keep your men out from under a fight in the air.",
        };

        // The play tips and the lore's (LoreText.Tips) in one rotation.
        string Tip()
        {
            int i = UnityEngine.Random.Range(0, Tips.Length + LoreText.Tips.Length);
            return i < Tips.Length ? Tips[i] : LoreText.Tips[i - Tips.Length];
        }
    }
}
