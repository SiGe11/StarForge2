// HUDController.Hints.cs -- what a mission teaches with, and the two seams' counter (docs/campaign/campaign-design.md,
// section 8.6). A hint is one brief line beside the control it is about, with a ring round that control: a card on the
// command card, a panel, or a place on the field. It goes when the thing is done, never by a click. Fed by
// Campaign/MissionDirector; nothing here knows the campaign. Built at the first one asked for; placed every frame,
// written only when what it shows changed.
using StarForge.Sim;
using StarForge.View;
using UnityEngine;
using UnityEngine.UIElements;

namespace StarForge.UI
{
    public enum HintAt
    {
        /// <summary>The command card's slot that does this (<see cref="ControlHint.kind"/>, <see cref="ControlHint.type"/>);
        /// while it is not on the card, the card's panel.</summary>
        Card,
        /// <summary>A place on the field (<see cref="ControlHint.place"/>), held at the screen's edge while out of view.</summary>
        Field,
        Minimap, Selection, Resources,
        /// <summary>Over the bottom bar, pointing at nothing.</summary>
        Screen
    }

    public struct ControlHint
    {
        public string text;
        public HintAt at;
        public CardKind kind;
        public UnitType type;
        public BuildMenu menu;
        public Vector3 place;
        /// <summary>Metres round the place the ring takes in.</summary>
        public float radius;
    }

    public sealed partial class HUDController
    {
        const float HintGap = 12f, HintWidth = 280f;

        VisualElement hintBox, hintRing;
        Label hintText;
        ControlHint hint;
        bool hinting;
        Rect hintShown;

        /// <summary>The hint on the screen now; "" for none (trials).</summary>
        public string HintText => hinting ? hint.text : "";
        /// <summary>Where the ring stands, in the HUD's own points (trials).</summary>
        public Rect HintRing => hinting ? hintShown : default;

        public void ShowHint(ControlHint h)
        {
            if (string.IsNullOrEmpty(h.text)) { ClearHint(); return; }
            if (hintBox == null)
            {
                hintRing = new VisualElement { name = "missionHintRing", pickingMode = PickingMode.Ignore };
                hintRing.AddToClassList("hint-ring");
                hintBox = new SFFrame { Cut = 7f, Tab = true, Fill = DispatchFill, Edge = DispatchEdge, Accent = StarLight, name = "missionHint", pickingMode = PickingMode.Ignore };
                hintBox.AddToClassList("hint");
                hintText = new Label { pickingMode = PickingMode.Ignore, enableRichText = false };
                hintText.AddToClassList("hint-text");
                hintBox.Add(hintText);
                hud.Add(hintRing);
                hud.Add(hintBox);
            }
            hint = h;
            hinting = true;
            hintText.text = h.text;
            hintShown = default;
            SetDisplay(hintBox, true);
            UpdateHint();
        }

        public void ClearHint()
        {
            hinting = false;
            SetDisplay(hintBox, false);
            SetDisplay(hintRing, false);
        }

        void UpdateHint()
        {
            if (!hinting || hud.panel == null) return;
            var full = hud.contentRect;
            if (full.width < 1f) return;
            Rect r = default;
            bool ring = true, above = true;
            switch (hint.at)
            {
                case HintAt.Card:
                    int slot = CardSlot();
                    r = In(slot >= 0 ? cardButtons[slot] : commandCard);
                    break;
                case HintAt.Minimap: r = In(root.Q("minimapFrame")); break;
                case HintAt.Selection: r = In(selectionPanel); break;
                case HintAt.Resources: r = In(root.Q("topBar")); r.width = Mathf.Min(r.width, 260f); above = false; break;
                case HintAt.Field:
                    var cam = player != null && player.rig != null ? player.rig.cam : null;
                    if (cam == null) return;
                    var local = cam.transform.InverseTransformPoint(hint.place);
                    Vector2 c = hud.WorldToLocal(RuntimePanelUtils.CameraTransformWorldToPanel(hud.panel, hint.place, cam));
                    if (local.z < 1f) c = new Vector2(full.width - c.x, full.height);   // behind the view it comes out mirrored
                    // Its size on the screen, from a point beside it.
                    Vector2 side = hud.WorldToLocal(RuntimePanelUtils.CameraTransformWorldToPanel(hud.panel, hint.place + cam.transform.right * Mathf.Max(1f, hint.radius), cam));
                    float half = Mathf.Clamp(Mathf.Abs(side.x - c.x), 26f, 170f);
                    c.x = Mathf.Clamp(c.x, half + 8f, full.width - half - 8f);
                    c.y = Mathf.Clamp(c.y, half + 60f, full.height - 270f - half * 0.6f);
                    r = new Rect(c.x - half, c.y - half * 0.6f, half * 2f, half * 1.2f);
                    break;
                default:
                    // Over the dialogue strip while somebody speaks.
                    r = new Rect(full.width * 0.5f - 1f, full.height - 268f, 2f, 2f);
                    if (Speaking && speech != null) { var s = In(speech); if (s.height > 1f) r.y = Mathf.Min(r.y, s.y - 6f); }
                    ring = false;
                    break;
            }
            // A slot whose place is not laid out yet (NaN) waits for the next frame.
            if (float.IsNaN(r.x) || float.IsNaN(r.width) || r.width <= 0f) return;
            if (Mathf.Abs(r.x - hintShown.x) + Mathf.Abs(r.y - hintShown.y) + Mathf.Abs(r.width - hintShown.width) + Mathf.Abs(r.height - hintShown.height) < 0.6f) return;
            hintShown = r;
            SetDisplay(hintRing, ring);
            hintRing.EnableInClassList("hint-ring--field", hint.at == HintAt.Field);
            hintRing.style.left = r.x - 4f;
            hintRing.style.top = r.y - 4f;
            hintRing.style.width = r.width + 8f;
            hintRing.style.height = r.height + 8f;
            float w = HintWidth, x = Mathf.Clamp(r.center.x - w * 0.5f, 10f, full.width - w - 10f);
            hintBox.style.left = x;
            hintBox.style.width = w;
            if (above) { hintBox.style.top = StyleKeyword.Auto; hintBox.style.bottom = full.height - r.y + HintGap; }
            else { hintBox.style.bottom = StyleKeyword.Auto; hintBox.style.top = r.yMax + HintGap; }
        }

        int CardSlot()
        {
            for (int i = 0; i < cards.Count && i < CardSlots; i++)
            {
                var c = cards[i];
                if (c.kind != hint.kind) continue;
                if (c.kind == CardKind.BuildMenu ? c.menu == hint.menu : hint.type == UnitType.None || c.type == hint.type) return i;
            }
            return -1;
        }

        Rect In(VisualElement e) => e == null ? default : hud.WorldToLocal(e.worldBound);

        // ---------------------------------------------------------------- the seam and its twin
        VisualElement seamPanel, seamOurs, seamTwin;
        Label seamOursSide, seamTwinSide;
        string seamDrawn;
        int shownOurs = -1, shownTwin = -1;

        /// <summary>One pour, two columns: how much of each seam is drawn, each filling from its own end
        /// (<paramref name="drawn"/> is the "{n}% DRAWN" text with its slot).</summary>
        public void ShowSeams(string ours, string twin, string drawn, Color ourInk, Color twinInk)
        {
            if (seamPanel != null) return;
            seamDrawn = drawn;
            seamPanel = new SFFrame { Cut = 7f, Tab = false, Fill = DispatchFill, Edge = DispatchEdge, Accent = StarLight, name = "missionSeams", pickingMode = PickingMode.Ignore };
            seamPanel.AddToClassList("seams");
            VisualElement Side(string head, Color ink, bool right, out VisualElement fill, out Label side)
            {
                var col = new VisualElement { pickingMode = PickingMode.Ignore };
                col.AddToClassList("seam-side");
                var top = new VisualElement { pickingMode = PickingMode.Ignore };
                top.AddToClassList("seam-head");
                var h = new Label(head) { pickingMode = PickingMode.Ignore };
                h.AddToClassList("seam-name");
                side = new Label { pickingMode = PickingMode.Ignore };
                side.AddToClassList("seam-drawn");
                if (right) { top.Add(side); top.Add(h); } else { top.Add(h); top.Add(side); }
                var bar = new VisualElement { pickingMode = PickingMode.Ignore };
                bar.AddToClassList("seam-bar");
                if (right) bar.AddToClassList("seam-bar--right");
                fill = new VisualElement { pickingMode = PickingMode.Ignore };
                fill.AddToClassList("seam-fill");
                fill.style.backgroundColor = ink;
                bar.Add(fill);
                col.Add(top);
                col.Add(bar);
                return col;
            }
            seamPanel.Add(Side(ours, ourInk, false, out seamOurs, out seamOursSide));
            var join = new VisualElement { pickingMode = PickingMode.Ignore };
            join.AddToClassList("seam-join");
            seamPanel.Add(join);
            seamPanel.Add(Side(twin, twinInk, true, out seamTwin, out seamTwinSide));
            hud.Add(seamPanel);
            shownOurs = shownTwin = -1;
            UpdateSeams(0f, 0f);
        }

        /// <summary>Shares drawn, 0..1; written only when a whole percent changed.</summary>
        public void UpdateSeams(float ours, float twin)
        {
            if (seamPanel == null) return;
            int a = Mathf.RoundToInt(Mathf.Clamp01(ours) * 100f), b = Mathf.RoundToInt(Mathf.Clamp01(twin) * 100f);
            if (a != shownOurs) { shownOurs = a; seamOurs.style.width = Length.Percent(a); seamOursSide.text = seamDrawn.Replace("{n}", a.ToString()); }
            if (b != shownTwin) { shownTwin = b; seamTwin.style.width = Length.Percent(b); seamTwinSide.text = seamDrawn.Replace("{n}", b.ToString()); }
        }

        void ClearHints()
        {
            ClearHint();
            seamPanel?.RemoveFromHierarchy();
            seamPanel = null;
        }

        // ---------------------------------------------------------------- a walk on foot
        VisualElement walkPanel, walkSkip;
        Label walkKeys, walkTouch, walkGoal;

        /// <summary>A walk (View/PuppetWalk): the HUD's own panels away, the keys and the way out along the bottom.</summary>
        public void BeginWalk(string keys)
        {
            if (walkPanel == null)
            {
                walkPanel = new VisualElement { name = "missionWalk", pickingMode = PickingMode.Ignore };
                walkPanel.AddToClassList("walk");
                walkGoal = new Label { pickingMode = PickingMode.Ignore };
                walkGoal.AddToClassList("walk-goal");
                walkTouch = new Label { pickingMode = PickingMode.Ignore, enableRichText = false };
                walkTouch.AddToClassList("walk-touch");
                walkKeys = new Label { pickingMode = PickingMode.Ignore };
                walkKeys.AddToClassList("walk-keys");
                var bar = new VisualElement { pickingMode = PickingMode.Ignore };
                bar.AddToClassList("walk-skip");
                walkSkip = new VisualElement { pickingMode = PickingMode.Ignore };
                walkSkip.AddToClassList("walk-skip-fill");
                bar.Add(walkSkip);
                walkPanel.Add(walkTouch);
                walkPanel.Add(walkGoal);
                walkPanel.Add(walkKeys);
                walkPanel.Add(bar);
                hud.Add(walkPanel);
            }
            walkKeys.text = keys;
            walkGoal.text = walkTouch.text = "";
            SetDisplay(walkPanel, true);
            SetDisplay(walkTouch, false);
            WalkSkip(0f);
            hud.AddToClassList("hud--walk");
        }

        /// <summary>Where to go next, in a few words.</summary>
        /// <summary>Words read as from close by: the names in the iron.</summary>
        public void WalkLarge(bool on) => walkTouch?.EnableInClassList("walk-touch--large", on);
        public void WalkGoal(string text) { if (walkGoal != null && walkGoal.text != text) walkGoal.text = text ?? ""; }
        /// <summary>What can be touched here, or what was read; null for nothing.</summary>
        public void WalkTouch(string text)
        {
            if (walkTouch == null || walkTouch.text == (text ?? "")) return;
            walkTouch.text = text ?? "";
            SetDisplay(walkTouch, !string.IsNullOrEmpty(text));
        }
        /// <summary>How long Esc has been held, 0..1.</summary>
        public void WalkSkip(float k) { if (walkSkip != null) walkSkip.style.width = Length.Percent(Mathf.Clamp01(k) * 100f); }

        VisualElement slitTop, slitLow;
        float slitShown;
        /// <summary>The view through a breastplate's slit: 0 open, 1 drawn in, 2 shut.</summary>
        public void WalkSlit(float k)
        {
            k = Mathf.Clamp(k, 0f, 2f);
            if (walkPanel == null || Mathf.Abs(k - slitShown) < 0.004f) return;
            slitShown = k;
            if (slitTop == null)
            {
                VisualElement Bar(string name)
                {
                    var b = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
                    b.AddToClassList("walk-slit");
                    hud.Insert(0, b);
                    return b;
                }
                slitTop = Bar("missionSlitTop");
                slitLow = Bar("missionSlitLow");
                slitTop.style.top = 0f;
                slitLow.style.bottom = 0f;
            }
            slitTop.style.height = slitLow.style.height = Length.Percent(k <= 1f ? k * 27f : Mathf.Lerp(27f, 50.5f, k - 1f));
        }

        public void EndWalk()
        {
            hud.RemoveFromClassList("hud--walk");
            SetDisplay(walkPanel, false);
            WalkSlit(0f);
        }
    }
}
