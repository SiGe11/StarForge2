// MenuController.Campaign.cs -- the campaign in the menus (docs/campaign/campaign-design.md, sections 6 and 7): the camp
// with its four places (the Annalist's table with the seam chart and the briefing, the mender's awning, the wall, the
// gantry), the Annalist's opening, the first start's offer of the prologue, and what the pause menu and the report say in a
// mission. It reads and writes CampaignData and deploys through Campaign.Deploy; all its words are in the text table.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using StarForge.Campaign;
using StarForge.Game;
using StarForge.Sim;
using StarForge.View;
using StarForge.World;
using CampaignRun = StarForge.Campaign.Campaign;

namespace StarForge.UI
{
    public sealed partial class MenuController
    {
        const string OfferedPref = "sf_prologue_offered";
        const string Prologue = "t", FirstField = "01", GantryField = "04";
        enum Place { Table, Awning, Wall, Gantry }

        /// <summary>A campaign the disk refused: kept while the game runs, and tried again at every visit to the camp.</summary>
        static CampaignData campHeld;
        static string campPick;      // the field chosen on the chart, over a reload

        Page camp, opening;
        CampaignData campData;
        Place campPlace;
        Label[] campTabs;
        VisualElement campTable, campAway, campMissions, campRows, campPlate, campNoteCard;
        ScrollView campList;
        Label campAct, campTitle, campState, campBrief, campExtras, campNote, campNotice, campPlateTitle, campPlateText;
        SFSeamChart campChart;
        Nav campDeploy, campNew, campBack;
        readonly List<(string id, Nav nav, Label state)> campRowsOf = new List<(string, Nav, Label)>();

        string W(string key, params (string slot, object value)[] slots) => CampaignText.Get(key, campData != null ? campData.playerWing : -1, slots);
        static string TitleKey(string id) => "m" + id + ".title";

        // ------------------------------------------------------------ the camp
        void BuildCamp()
        {
            camp = NewPage("pageCampaign", true, "↑↓", "SELECT", "←→", "CHANGE", "Q E", "PLACE", "ENTER", "CONFIRM", "ESC", "BACK");
            campTable = root.Q("campTable");
            campAway = root.Q("campAway");
            campMissions = root.Q("campMissions");
            campRows = root.Q("campRows");
            campPlate = root.Q("campPlate");
            campNoteCard = root.Q("campNoteCard");
            campList = root.Q<ScrollView>("campList");
            campAct = root.Q<Label>("campAct");
            campTitle = root.Q<Label>("campTitle");
            campState = root.Q<Label>("campState");
            campBrief = root.Q<Label>("campBrief");
            campExtras = root.Q<Label>("campExtras");
            campNote = root.Q<Label>("campNote");
            campNotice = root.Q<Label>("campNotice");
            campPlateTitle = root.Q<Label>("campPlateTitle");
            campPlateText = root.Q<Label>("campPlateText");
            campChart = root.Q<SFSeamChart>("campChart");
            root.Q<Label>("campHead").text = CampaignText.Get("ui.camp.title");
            campAct.text = CampaignText.Get("ui.camp.act1");
            root.Q<Label>("campNoteTitle").text = CampaignText.Get("ui.camp.note");
            campDeploy = ButtonNav(camp, "campDeploy", CampGo);
            campNew = ButtonNav(camp, "campNew", CampNew);
            campBack = ButtonNav(camp, "campBack", Pop);
            ((Button)campNew.el).text = CampaignText.Get("ui.camp.new");
            campTabs = Tabs(camp, "campTabs", new[]
            {
                CampaignText.Get("ui.camp.table"), CampaignText.Get("ui.camp.awning"), CampaignText.Get("ui.camp.wall"), CampaignText.Get("ui.camp.gantry")
            }, i => ShowPlace((Place)i));
            camp.tab = dir => ShowPlace((Place)(((int)campPlace + dir + campTabs.Length) % campTabs.Length));
            camp.onShow = () => { LoadCamp(); ShowPlace(campPlace); };
            campList.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            campList.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            BuildOpening();
        }

        void OpenCamp()
        {
            campPlace = Place.Table;
            Push(camp);
        }

        void LoadCamp()
        {
            string refused = null;
            if (campHeld != null)
            {
                campData = campHeld;
                if (campData.Save()) campHeld = null;
            }
            else
            {
                campData = CampaignData.Load();
                refused = CampaignStore.Refused;
                if (!campData.active)
                {
                    campData.playerWing = MatchSettings.playerWing;
                    campData.acrossWing = MatchSettings.acrossWing;
                }
            }
            campNotice.text = campHeld != null ? W("ui.camp.notsaved") : refused != null ? W("ui.camp.refused", ("why", refused)) : "";
            campNotice.style.display = campNotice.text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (campPick == null || MissionList.Make(campPick) == null || !MissionList.Open(campData, campPick)) campPick = NextField();
        }

        void KeepCamp()
        {
            campHeld = campData.Save() ? null : campData;
            campNotice.text = campHeld != null ? W("ui.camp.notsaved") : "";
            campNotice.style.display = campHeld != null ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>The first field open and not won; the last there is when all are.</summary>
        string NextField()
        {
            foreach (var id in MissionList.Ids)
                if (!campData.Won(id) && MissionList.Open(campData, id) && !(id == Prologue && campData.Has(MissionList.Skipped))) return id;
            return MissionList.Ids[MissionList.Ids.Length - 1];
        }

        void ShowPlace(Place place)
        {
            bool same = place == campPlace;
            int focus = same ? camp.focus : 0;
            campPlace = place;
            for (int i = 0; i < campTabs.Length; i++) campTabs[i].EnableInClassList("m-tab--active", i == (int)place);
            campTable.style.display = place == Place.Table ? DisplayStyle.Flex : DisplayStyle.None;
            campAway.style.display = place == Place.Table ? DisplayStyle.None : DisplayStyle.Flex;
            ResetItems(camp);
            campList.Clear();
            camp.scroll = place == Place.Table ? null : campList;
            switch (place)
            {
                case Place.Table: FillTable(); break;
                case Place.Awning: FillAwning(); break;
                case Place.Wall: FillWall(); break;
                case Place.Gantry: FillGantry(); break;
            }
            campDeploy.el.style.display = place == Place.Table ? DisplayStyle.Flex : DisplayStyle.None;
            if (place == Place.Table) camp.items.Add(campDeploy);
            campNew.el.style.display = campData.active ? DisplayStyle.Flex : DisplayStyle.None;
            if (campData.active) camp.items.Add(campNew);
            camp.items.Add(campBack);
            // On the table the highlight starts on the field that is picked, not on the first.
            if (place == Place.Table) focus = Mathf.Max(0, camp.items.FindIndex(n => n.title == campPick));
            SetFocus(camp, focus, false);
        }

        void Plate(string cls, string title, string text)
        {
            foreach (var c in new[] { "m-plate--iron", "m-plate--vespers", "m-plate--gantry" }) campPlate.EnableInClassList(c, c == cls);
            campPlateTitle.text = title;
            campPlateText.text = text;
            campPlateText.style.display = text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // ---- the Annalist's table
        void FillTable()
        {
            campMissions.Clear();
            campRows.Clear();
            campRowsOf.Clear();
            foreach (var id in MissionList.Ids)
            {
                string mine = id;
                var row = Row(W(TitleKey(id)), out var control);
                row.AddToClassList("m-camp-row");
                var state = Text("", "m-camp-state");
                control.Add(state);
                campMissions.Add(row);
                // Chosen first, fought by a second press (or DEPLOY): the pointer crossing a row chooses nothing.
                var nav = Register(camp, new Nav { el = row, title = id, activate = () => { if (campPick == mine) CampGo(); else Pick(mine); } });
                row.RegisterCallback<ClickEvent>(_ => { if (!modalOpen && Top == camp) { SetFocus(camp, camp.items.IndexOf(nav), false); if (campPick != mine) Pick(mine); } });
                campRowsOf.Add((id, nav, state));
            }
            SelectorRow(camp, campRows, W("ui.camp.difficulty"), null, new[] { W("ui.camp.story"), W("ui.camp.standard"), W("ui.camp.hard") },
                () => campData.difficulty, v => { campData.difficulty = v; ShowDifficulty(); Pick(campPick); if (campData.active) KeepCamp(); }, "campDifficulty");
            campRows.Add(campDifficultyText = Text("", "m-text m-text--muted m-camp-note"));
            if (!AnyWon())   // the wings are settled once a field is won on them
            {
                SelectorRow(camp, campRows, W("ui.camp.wing"), null, WingOptions, () => campData.playerWing, v =>
                {
                    if (v == campData.acrossWing) campData.acrossWing = campData.playerWing;
                    campData.playerWing = v;
                    WingsChosen();
                }, "campWing");
                SelectorRow(camp, campRows, W("ui.camp.across"), null, WingOptions, () => campData.acrossWing, v =>
                {
                    if (v == campData.playerWing)
                    {
                        int dir = (v - campData.acrossWing + Wings.Count) % Wings.Count == 1 ? 1 : -1;
                        v = (v + dir + Wings.Count) % Wings.Count;
                    }
                    campData.acrossWing = v;
                    WingsChosen();
                }, "campAcross");
            }
            ShowDifficulty();
            Pick(campPick);
        }

        Label campDifficultyText;
        void ShowDifficulty() => campDifficultyText.text = W(campData.difficulty == 0 ? "ui.camp.story.desc" : campData.difficulty == 2 ? "ui.camp.hard.desc" : "ui.camp.standard.desc");

        void WingsChosen()
        {
            foreach (var r in camp.refresh) r();   // the other row may have moved with it
            if (campData.active) KeepCamp();
            Pick(campPick);
        }

        bool AnyWon()
        {
            foreach (var r in campData.results) if (r.won) return true;
            return false;
        }

        static int OptionalsOf(string id)
        {
            int n = 0;
            string head = "m" + id + ".opt.";
            foreach (var k in CampaignText.Table.Keys) if (k.StartsWith(head, StringComparison.Ordinal) && k.IndexOf('@') < 0) n++;
            return n;
        }

        void Pick(string id)
        {
            campPick = id;
            foreach (var (row, nav, state) in campRowsOf)
            {
                bool open = MissionList.Open(campData, row), won = campData.Won(row);
                nav.el.EnableInClassList("m-camp-row--on", row == id);
                nav.el.EnableInClassList("m-camp-row--closed", !open);
                int before = Array.IndexOf(MissionList.Ids, row) - 1;
                state.text = won ? W("ui.camp.won", ("time", ServiceRecord.Clock(campData.ResultOf(row).bestTime)))
                    : open ? W("ui.camp.open") : W("ui.camp.closed", ("title", W(TitleKey(MissionList.Ids[before])).ToUpperInvariant()));
                state.EnableInClassList("m-camp-state--won", won);
            }
            bool can = MissionList.Open(campData, id);
            campTitle.text = W(TitleKey(id));
            campState.text = MissionStateOf(id);
            string brief = "m" + id + ".cerdic.brief";
            campBrief.text = W(campData.difficulty == 0 && CampaignText.Has(brief + ".story") ? brief + ".story" : brief);
            int all = OptionalsOf(id), done = campData.ResultOf(id)?.optionals.Length ?? 0;
            campExtras.text = all > 0 ? W("ui.camp.extras", ("done", done), ("all", all)) : "";
            string note = campData.NoteOf(id);
            campNote.text = note ?? "";
            campNoteCard.style.display = note != null ? DisplayStyle.Flex : DisplayStyle.None;
            var b = (Button)campDeploy.el;
            b.text = can ? W(campData.Won(id) ? "ui.camp.again" : !campData.active ? "ui.camp.begin" : "ui.camp.deploy")
                : id == FirstField ? W("ui.pause.skip") : W("ui.camp.deploy");
            b.SetEnabled(can || id == FirstField);
            campChart.Set(MissionList.Ids, x => campData.Won(x), x => MissionList.Open(campData, x), id);
        }

        string MissionStateOf(string id) => id == MissionList.Ids[MissionList.Ids.Length - 1] && campData.Won(id) ? W("ui.camp.end") : "";

        void CampGo()
        {
            if (deploying) return;
            if (!MissionList.Open(campData, campPick))
            {
                if (campPick == FirstField) SkipPrologue(() => ShowPlace(Place.Table));
                return;
            }
            // The Annalist opens the campaign once, before the first lift.
            if (campPick == Prologue && !campData.Won(Prologue) && campData.ResultOf(Prologue) == null) ShowOpening(() => DeployField(Prologue));
            else DeployField(campPick);
        }

        void SkipPrologue(Action then) => Choose(W("ui.pause.skip"), W("ui.pause.skip.body"), W("ui.pause.skip"), null, () =>
        {
            if (!campData.active) campData = CampaignData.New(campData.playerWing, campData.acrossWing, (CampaignDifficulty)campData.difficulty);
            campData.Set(MissionList.Skipped);
            campPick = FirstField;
            KeepCamp();
            then();
        });

        void DeployField(string id)
        {
            var mission = MissionList.Make(id);
            if (mission == null || deploying) return;
            if (!campData.active)
            {
                campData = CampaignData.New(campData.playerWing, campData.acrossWing, (CampaignDifficulty)campData.difficulty);
                KeepCamp();
            }
            var data = campData;
            Sound(AudioDirector.MenuCue.Confirm);
            speedOnLoad = true;
            MatchFromMenu = DeployedFromMenu = false;   // a mission is the campaign's, not the service record's
            Season.InMatch = false;
            Reload(() => CampaignRun.Deploy(mission, data), W(TitleKey(id)).ToUpperInvariant());
        }

        void CampNew() => Ask(W("ui.camp.new"), W("ui.camp.new.body"), () =>
        {
            campData = CampaignData.New(campData.playerWing, campData.acrossWing, (CampaignDifficulty)campData.difficulty);
            campPick = Prologue;
            KeepCamp();
            ShowPlace(Place.Table);
        });

        // ---- the mender's awning: the roll and the names in each iron
        void Line(string head, string text, string side = null)
        {
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            box.AddToClassList("m-camp-entry");
            var top = new VisualElement { pickingMode = PickingMode.Ignore };
            top.AddToClassList("m-row");
            top.Add(Text(head, "m-camp-name"));
            if (side != null) top.Add(Text(side, "m-mono m-mono--muted"));
            box.Add(top);
            if (!string.IsNullOrEmpty(text)) box.Add(Text(text, "m-text m-text--muted"));
            campList.Add(box);
        }

        string NameOf(string role, string[] names) =>
            !string.IsNullOrEmpty(role) && CampaignText.Has("who." + role) ? W("who." + role)
            : names != null && names.Length > 0 ? names[names.Length - 1] : "";

        void FillAwning()
        {
            Plate("m-plate--iron", W("ui.camp.awning"), campData.roll.Length == 0 ? W("ui.camp.roll.none") : "");
            foreach (var s in campData.roll)
            {
                string type = Defs.Get((UnitType)s.type)?.displayName ?? "";
                string name = NameOf(s.role, s.names);
                string text = W("ui.camp.roll.line", ("fields", s.fields), ("kills", s.kills), ("wounds", s.wounds));
                // Whoever wore the iron before: the last name in it is the wearer's own.
                if (s.names != null && s.names.Length > 1) text += "\n" + W("ui.camp.roll.iron", ("names", string.Join(", ", s.names, 0, s.names.Length - 1)));
                Line(name.Length > 0 ? name : type, text, name.Length > 0 ? (string.IsNullOrEmpty(s.squad) ? type : type + "  ·  " + s.squad) : s.squad);
            }
            campList.Add(Text(W("ui.camp.fallen"), "m-card-title m-camp-head"));
            if (campData.fallen.Length == 0) campList.Add(Text(W("ui.camp.fallen.none"), "m-text m-text--muted"));
            foreach (var f in campData.fallen)
            {
                string name = NameOf(f.role, f.name.Length > 0 ? new[] { f.name } : null);
                if (name.Length == 0) name = Defs.Get((UnitType)f.type)?.displayName ?? "";
                campList.Add(Text(W("ui.camp.fallen.line", ("name", name), ("squad", f.squad), ("field", W(TitleKey(f.mission)))).Replace(", .", "."), "m-text"));
            }
        }

        // ---- the wall: what was seen before
        void FillWall()
        {
            Plate("m-plate--vespers", W("ui.camp.wall"), "");
            campList.Add(Text(W("ui.camp.scenes"), "m-card-title"));
            ActionRow(camp, campList.contentContainer, W("ui.camp.scene.intro"), "›", null, () => ShowOpening(Pop));
            if (campData.Won(Prologue)) ActionRow(camp, campList.contentContainer, W("ui.camp.scene.walk1"), "›", null, () => { campPick = Prologue; DeployField(Prologue); });
        }

        // ---- the gantry: the knight, and one thing for his frame after the first field he answered
        void FillGantry()
        {
            bool met = campData.Won(GantryField);
            Plate("m-plate--gantry", W("ui.camp.gantry"), W(met ? "ui.camp.gantry.knight" : "ui.camp.gantry.none"));
            if (!met) return;
            campList.Add(Text(W("ui.gift.title"), "m-card-title"));
            if (campData.gifts.Length > 0)
            {
                foreach (var g in campData.gifts) if (CampaignText.Has("ui.gift." + g)) Line(W("ui.gift." + g), W("ui.gift." + g + ".desc"));
                return;
            }
            campList.Add(Text(W("ui.gift.cerdic.body"), "m-text m-camp-entry"));
            foreach (var g in new[] { "servos", "armour" })
            {
                string gift = g;
                ActionRow(camp, campList.contentContainer, W("ui.gift." + g), W("ui.gift." + g + ".desc"), null, () =>
                {
                    if (campData.gifts.Length > 0) return;
                    campData.gifts = new[] { gift };
                    KeepCamp();
                    ShowPlace(Place.Gantry);
                });
            }
        }

        // ------------------------------------------------------------ the Annalist's opening
        static readonly string[] OpeningPlates = { "m-plate--quenching", "m-plate--two-hands", "m-plate--iron", "m-plate--vespers", "m-plate--gantry" };
        VisualElement openingArt;
        Label openingText, openingCount;
        int openingAt;
        Action openingThen;

        void BuildOpening()
        {
            opening = NewPage("pageOpening", true, "ENTER", "NEXT", "ESC", "SKIP");
            openingArt = root.Q("openingArt");
            openingText = root.Q<Label>("openingText");
            openingCount = root.Q<Label>("openingCount");
            root.Q<Label>("openingWho").text = CampaignText.Get("who.cerdic");
            Register(opening, new Nav { el = openingText, activate = () => OpeningTo(openingAt + 1) });
            opening.el.RegisterCallback<ClickEvent>(_ => { if (Top == opening && !modalOpen) OpeningTo(openingAt + 1); });
        }

        void ShowOpening(Action then)
        {
            openingThen = then;
            Push(opening);
            OpeningTo(0);
        }

        void OpeningTo(int i)
        {
            if (i >= OpeningPlates.Length) { EndOpening(); return; }
            openingAt = i;
            for (int k = 0; k < OpeningPlates.Length; k++) openingArt.EnableInClassList(OpeningPlates[k], k == i);
            openingText.text = W("intro.cerdic." + (i + 1));
            openingCount.text = $"{i + 1} / {OpeningPlates.Length}";
        }

        /// <summary>Its end or Esc: what was to follow follows.</summary>
        bool EndOpening()
        {
            if (Top != opening || openingThen == null) return false;
            var then = openingThen;
            openingThen = null;
            then();
            return true;
        }

        // ------------------------------------------------------------ the first start
        /// <summary>Once, on the first main menu a player sees with no campaign begun: the prologue is offered, and may be waved away for good.</summary>
        void OfferPrologue(bool asked = false)
        {
            if (Top != main || modalOpen || deploying || bootstrap == null || bootstrap.State != MatchState.Menu) return;
            if (!asked)
            {
                if (PlayerPrefs.GetInt(OfferedPref, 0) == 1 || NightRules.TestRun() || NightRules.AgentPlay()) return;
                PlayerPrefs.SetInt(OfferedPref, 1);
                PlayerPrefs.Save();
                if (campHeld != null || CampaignData.Load().active) return;
            }
            Choose(CampaignText.Get("ui.first.title"), CampaignText.Get("ui.first.body"), CampaignText.Get("ui.first.play"), CampaignText.Get("ui.first.later"), () =>
            {
                campPick = Prologue;
                OpenCamp();
                Pick(Prologue);
                CampGo();
            });
            SetModalFocus(1);
        }

        /// <summary>The confirm dialog with words of its own on its buttons (Ask puts the usual ones back).</summary>
        void Choose(string title, string body, string yes, string no, Action act)
        {
            Ask(title, body, act);
            confirmOk.text = yes;
            if (no != null) confirmCancel.text = no;
            confirmOk.EnableInClassList("m-btn--danger", false);
            confirmOk.EnableInClassList("m-btn--primary", true);
        }

        void PlainAsk()
        {
            confirmOk.text = "CONFIRM";
            confirmCancel.text = "CANCEL";
            confirmOk.EnableInClassList("m-btn--danger", true);
            confirmOk.EnableInClassList("m-btn--primary", false);
        }

        // ------------------------------------------------------------ in a mission
        /// <summary>The mission on the field or just ended, played by the player; null in every other match.</summary>
        MissionDirector Fought => bootstrap != null && bootstrap.Mission != null && !MatchSettings.spectate ? bootstrap.Mission : null;

        void LeavePrologue()
        {
            var m = Fought;
            if (m == null) return;
            campData = m.Data;
            SkipPrologue(() => Reload(() => bootstrap.ReturnToMenu(), W("ui.camp.title"), "campaign"));
        }

        /// <summary>The report's own words after a mission, and where its first button leads.</summary>
        void MissionReport(int result)
        {
            var m = Fought;
            if (m == null) return;
            campData = m.Data;
            bool won = result == 1;
            string next = won ? MissionList.After(m.Mission.Id) : null;
            ((Button)rematchNav.el).text = !won ? W("ui.camp.again") : next != null ? W("ui.camp.next") : W("ui.camp.back");
            if (won) campPick = next ?? m.Mission.Id;
            if (won && !m.Recorded && !world.cheated) campHeld = m.Data;
            int all = OptionalsOf(m.Mission.Id), done = campData.ResultOf(m.Mission.Id)?.optionals.Length ?? 0;
            string line = W(TitleKey(m.Mission.Id));
            if (won && all > 0) line += "  ·  " + W("ui.camp.extras", ("done", done), ("all", all));
            if (won && campHeld != null) line += "\n" + W("ui.camp.notsaved");
            endRecord.text = line;
        }

        /// <summary>The report's first button after a mission: on to the camp when it was won, the same field again when not.</summary>
        bool AfterMission()
        {
            var m = Fought;
            if (m == null || world.winner != MissionRun.Us) return false;
            Reload(() => bootstrap.ReturnToMenu(), W("ui.camp.title"), "campaign");
            return true;
        }
    }
}
