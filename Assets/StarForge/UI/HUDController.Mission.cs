// HUDController.Mission.cs -- a campaign mission's two panels: the objectives under the top bar's right end and the
// dialogue strip over the bottom bar (docs/campaign/campaign-design.md, section 8.6). Fed by Campaign/MissionDirector;
// nothing here knows the campaign. Both are built at a mission's first word, so every other match lays out what it always did.
using System.Collections.Generic;
using StarForge.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace StarForge.UI
{
    /// <summary>One objective as the panel shows it.</summary>
    public struct ObjectiveLine
    {
        public object source;          // the director's own objective, for its use only
        public string text;
        public bool optional, done, failed;
        public int have, need;         // "3 / 5"; need 0 shows none
        public float until;            // match seconds; 0 shows no clock
    }

    /// <summary>One line on the dialogue strip.</summary>
    public struct SpokenLine
    {
        public string who, text, go;   // go: the word on the key's tag
        public Texture2D portrait;     // null: the star
        public bool hold;              // the game waits until it is read
    }

    public sealed partial class HUDController
    {
        VisualElement objectivesPanel, speech, speechPortrait;
        StarMark speechStar;
        Label speechWho, speechText, speechGo;
        readonly List<(VisualElement row, StarMark mark, Label text, Label side)> objectiveRows = new List<(VisualElement, StarMark, Label, Label)>();
        readonly List<ObjectiveLine> shownObjectives = new List<ObjectiveLine>();
        readonly List<int> shownClocks = new List<int>();
        readonly Queue<SpokenLine> toSay = new Queue<SpokenLine>();
        bool speaking, speechHolds;
        float speechLeft;

        static readonly Color ObjectiveOpen = new Color(0.66f, 0.83f, 1f), ObjectiveDone = new Color(0.35f, 0.89f, 0.55f), ObjectiveLost = new Color(0.92f, 0.37f, 0.26f);

        /// <summary>A line is on the strip, or waits for it.</summary>
        public bool Speaking => speaking || toSay.Count > 0;
        public string SpeechText => speaking ? speechText.text : "";

        // ---------------------------------------------------------------- objectives
        /// <summary>The whole list anew: the primary first, then the optional ones under their own heading.</summary>
        public void ShowObjectives(string heading, string optionalHeading, List<ObjectiveLine> lines)
        {
            if (objectivesPanel == null)
            {
                objectivesPanel = new SFFrame { Cut = 9f, Tab = true, Fill = DispatchFill, Edge = DispatchEdge, Accent = ObjectiveOpen,
                                                name = "missionObjectives", pickingMode = PickingMode.Ignore };
                objectivesPanel.AddToClassList("objectives");
                hud.Add(objectivesPanel);
            }
            objectivesPanel.Clear();
            objectiveRows.Clear();
            shownObjectives.Clear();
            shownClocks.Clear();
            SetDisplay(objectivesPanel, lines.Count > 0);
            bool headed = false, optionalHeaded = false;
            foreach (var l in lines)
            {
                if (l.optional ? !optionalHeaded : !headed)
                {
                    var h = new Label(l.optional ? optionalHeading : heading) { pickingMode = PickingMode.Ignore };
                    h.AddToClassList("objectives-head");
                    if (l.optional) h.AddToClassList("objectives-head--optional");
                    objectivesPanel.Add(h);
                    if (l.optional) optionalHeaded = true; else headed = true;
                }
                var row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.AddToClassList("objective");
                row.EnableInClassList("objective--optional", l.optional);
                row.EnableInClassList("objective--done", l.done);
                row.EnableInClassList("objective--lost", l.failed);
                var mark = new StarMark { Ink = l.done ? ObjectiveDone : l.failed ? ObjectiveLost : ObjectiveOpen };
                mark.AddToClassList("objective-mark");
                var text = new Label(l.text) { pickingMode = PickingMode.Ignore };
                text.AddToClassList("objective-text");
                var side = new Label { pickingMode = PickingMode.Ignore };
                side.AddToClassList("objective-side");
                row.Add(mark);
                row.Add(text);
                row.Add(side);
                objectivesPanel.Add(row);
                objectiveRows.Add((row, mark, text, side));
                shownObjectives.Add(l);
                shownClocks.Add(int.MinValue);
            }
            for (int i = 0; i < shownObjectives.Count; i++) WriteSide(i);
        }

        /// <summary>Its count or its time changed.</summary>
        public void UpdateObjective(int i, ObjectiveLine l)
        {
            if (i < 0 || i >= shownObjectives.Count) return;
            shownObjectives[i] = l;
            shownClocks[i] = int.MinValue;
            WriteSide(i);
        }

        // The count and the clock; the label is written only when the second it shows changed.
        void WriteSide(int i)
        {
            var l = shownObjectives[i];
            bool open = !l.done && !l.failed;
            int left = open && l.until > 0f ? Mathf.Max(0, Mathf.CeilToInt(l.until - world.time)) : -1;
            if (left == shownClocks[i]) return;
            shownClocks[i] = left;
            string count = l.need > 0 ? $"{Mathf.Min(l.have, l.need)} / {l.need}" : "";
            string clock = left >= 0 ? $"{left / 60}:{left % 60:00}" : "";
            var side = objectiveRows[i].side;
            side.text = count.Length > 0 && clock.Length > 0 ? count + "   " + clock : count + clock;
            side.EnableInClassList("objective-side--late", left >= 0 && left <= 30);
        }

        // ---------------------------------------------------------------- the dialogue strip
        /// <summary>Queues a line. Each stays for the time it takes to read; Enter or a click goes on at once.</summary>
        public void Speak(SpokenLine line)
        {
            if (string.IsNullOrEmpty(line.text)) return;
            toSay.Enqueue(line);
            if (!speaking) NextLine();
        }

        void BuildSpeech()
        {
            speech = new SFFrame { Cut = 12f, Tab = true, Fill = DispatchFill, Edge = DispatchEdge, Accent = StarLight, name = "missionSpeech" };
            speech.AddToClassList("speech");
            speechPortrait = new VisualElement { pickingMode = PickingMode.Ignore };
            speechPortrait.AddToClassList("speech-portrait");
            speechStar = new StarMark { Ink = StarLight };
            speechStar.AddToClassList("speech-star");
            speechPortrait.Add(speechStar);
            var body = new VisualElement { pickingMode = PickingMode.Ignore };
            body.AddToClassList("speech-body");
            speechWho = new Label { pickingMode = PickingMode.Ignore };
            speechWho.AddToClassList("speech-who");
            speechText = new Label { pickingMode = PickingMode.Ignore, enableRichText = false };
            speechText.AddToClassList("speech-text");
            speechGo = new Label { pickingMode = PickingMode.Ignore };
            speechGo.AddToClassList("speech-go");
            body.Add(speechWho);
            body.Add(speechText);
            speech.Add(speechPortrait);
            speech.Add(body);
            speech.Add(speechGo);
            speech.RegisterCallback<ClickEvent>(_ => NextLine());
            hud.Add(speech);
        }

        /// <summary>The next line, or none: Enter, a click, or its time is up.</summary>
        public void NextLine()
        {
            if (toSay.Count == 0)
            {
                speaking = false;
                Release();
                SetDisplay(speech, false);
                return;
            }
            if (speech == null) BuildSpeech();
            var l = toSay.Dequeue();
            speaking = true;
            speechWho.text = l.who ?? "";
            speechText.text = l.text;
            speechGo.text = l.go ?? "";
            speechPortrait.style.backgroundImage = l.portrait != null ? new StyleBackground(l.portrait) : new StyleBackground(StyleKeyword.None);
            SetDisplay(speechStar, l.portrait == null);
            speech.EnableInClassList("speech--hold", l.hold);
            SetDisplay(speech, true);
            // About 14 letters a second, and never under 3.5 s.
            speechLeft = Mathf.Max(3.5f, 1.5f + l.text.Length / 14f);
            if (l.hold) { speechHolds = true; bootstrap.Hold(true); }
            else Release();
        }

        void Release()
        {
            if (!speechHolds) return;
            speechHolds = false;
            if (bootstrap != null) bootstrap.Hold(false);
        }

        /// <summary>No more words (the field is over).</summary>
        public void ClearSpeech()
        {
            toSay.Clear();
            speaking = false;
            Release();
            SetDisplay(speech, false);
        }

        /// <summary>The mission is gone.</summary>
        public void ClearMission()
        {
            ClearSpeech();
            objectiveRows.Clear();
            shownObjectives.Clear();
            shownClocks.Clear();
            objectivesPanel?.RemoveFromHierarchy();
            objectivesPanel = null;
            ClearHints();
            EndWalk();
        }

        // From Update: one test in a match with no mission.
        void UpdateMission(float dt)
        {
            if (hinting) UpdateHint();
            if (objectivesPanel == null && !speaking) return;
            for (int i = 0; i < shownObjectives.Count; i++) if (shownObjectives[i].until > 0f) WriteSide(i);
            if (!speaking || bootstrap.State != MatchState.Playing) return;   // under the pause page it waits
            var kb = Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) { NextLine(); return; }
            if (speechHolds) return;   // it waits for the player
            if ((speechLeft -= Mathf.Min(dt, 0.25f)) <= 0f) NextLine();
        }
    }
}
