# Backlog session prompts (samples)

One sample prompt per **session** of [backlog.md](backlog.md), written 2026-12-09. They are
samples: the PM (the `pm-session` skill; the orchestrator while one runs) brings a prompt up to
date when it hands the item out, and the author pastes it into a new Code session in
`/Users/sige/starforge` with the model and effort named above it. The shape and what makes a good
prompt: the `backlog` skill, section 3; `python3 Tools/backlog.py show N` prints an item's entry.

- **Cut per session, not per number** (the author's card, 2026-12-09): items the audit merges
  share one prompt (8+13, 19+20+16, 7+12+22, 9+10, 31 phase 1 + 11, 31 phase 2 + 29 + 30, 45+46);
  a merged item's entry points to its host. Staged items have one prompt per stage (a, b, c).
  Parked items (33, 34, 37) have a prompt marked parked. Done items have no prompt, or an old one left in place (the index decides).
- **Every prompt uses the project skills** (the author's word, 2026-12-10): `blender-scripting` for any bpy
  code (Blender runs take `--python-exit-code 1` before `--python`), `measure-performance` for fps,
  bursts, evaluations and GC allocation (a "no new allocation" claim is measured), `verify-change`,
  `editor-queue`, `checkpoint`; the PM adds the ones an item needs to its prompt.
- **Every prompt reports itself**: START to the orchestrator/PM session if one is listed, DONE
  (or BLOCKED) at the end; with none running, the session checks the table itself and reports to
  the author.
- **Before handing one out, the PM checks:** the item's index row (status, model column), new
  card answers in the backlog's audit section, the "Never in parallel" list against what runs,
  and the tree (`git status` for a peer's uncommitted files in the item's area). Status lives
  only in the backlog's index, never here.
- Placeholders the session fills: `<this session's title>`, `<date>`, `<work sha>`.
- A new backlog item gets its prompt here in the same change (next free number, same shape).

## Session map

| Session | Items | Model · effort | Editor | Heavy run |
|---|---|---|---|---|
| 2 | Heavy bomber | Opus 5.5 · xhigh | yes | Full eval |
| 3 | Light tank | Opus 5.5 · high | yes | Full eval |
| 4 | Engineer | Opus 5.5 · xhigh | yes | Full eval |
| 5a / 5b | Field works: design / build | Fable max / Opus 5.5 · xhigh | no / yes | 5b: Full eval |
| 6 | Hover units over deep water | Opus 5.5 · xhigh | yes | Full eval |
| 7 | Morale round: 7 + 12 + 22 | Opus 5.5 · high, reviewer xhigh | yes | Full eval |
| 8 | Mech-Hunters: 8 + 13 | Opus 5.5 · xhigh (8 alone: Sonnet 5.5 · high) | yes | Full eval |
| 9a / 9b / 9c | Mech mode: design / build / parts (10) | Fable max / Opus 5.5 · xhigh / Opus 5.5 · high | no / yes / yes | 9b: Full eval |
| 14 | Mech spots through smoke (part b) | Opus 5.5 · high | yes | Quick eval |
| 15 | Visible damage | Opus 5.5 · high | yes | fps pair |
| 17 | Air dogfights | Opus 5.5 · high, reviewer xhigh | yes | Full eval |
| 19 | Fire and debris round: 19 + 20 + 16 | Opus 5.5 · high | yes | fps pair |
| 21 | Field hospital off the paths | Opus 5.5 · high | yes | Quick eval |
| 23a / 23b | Walls and AI base layout: design / build | Fable or Opus max / Opus 5.5 · xhigh | no / yes | 23b: Full eval |
| 24 | Natural cover and ruins | Opus 5.5 · xhigh | yes | baselines after |
| 25 | Animation round: 25 + 26 | Opus 5.5 · high | yes | fps pair |
| 27 | Trees | Opus 5.5 · high | yes | fps pair, baselines after |
| 28 | Third-person cinematic camera | Opus 5.5 · high | yes | none |
| 31a / 31b / 31c | Campaign: foundations + 11 / slice + 29 + 30 / levels | Opus 5.5 · xhigh / high / high | yes | 31a: Full eval |
| 32a / 32b | General alliances, 2 v 2: sweep and design / build | Fable or Opus max / Opus 5.5 · xhigh | no / yes | 32b: Full eval, baselines after |
| 33 | Multiplayer feasibility note (parked) | Fable max | no | none |
| 34 | Research design card (parked) | Fable or Opus max | no | none |
| 35 | Books readable in the game | Sonnet 5.5 · high | yes | none |
| 36 | More music | Sonnet 5.5 · medium | short | none |
| 37 | Own music experiment (parked) | Opus 5.5 · medium | no | none |
| 38 | WASD panning stops | Opus 5.5 · medium | yes | one windowed player check |
| 39 | More fps | Opus 5.5 · xhigh | yes | benchmarks |
| 40a / 40b | Windows: cross-build / fixes | Sonnet 5.5 · high / Opus 5.5 · high | yes | player build |
| 42 | Delta audit | Opus 5.5 · high | no | none |
| 43a / 43b | RTS reviews: reads / synthesis | Sonnet 5.5 · medium, ultracode / Opus 5.5 · high | no | none |
| 44 | GDPR and cookie law check | Sonnet 5.5 · high | no | none |
| 45 | Product footing + marketing plan (46) | Opus 5.5 · high | yes | release build |
| 48 | Tooltips and learn-to-play hints | Opus 5.5 · high | yes | none |
| 49 | Editor queue priority line | Opus 5.5 · high | no (selftest) | none |
| 51a / 51b | Wing doctrines: design card / build | Fable or Opus max / Opus 5.5 · xhigh | no / yes | 51b: Full eval, league |
| 52 | The opposing staff petitions its knight | Opus 5.5 · xhigh, reviewer xhigh | yes | Full eval |
| 53 | AI building rings, home defence reach | Opus 5.5 · high, reviewer xhigh | yes | Macro x5, Quick |
| 54 | Why one Mech configuration repeats | Opus 5.5 · high | yes | none |
| 55 | Mech voices (units later) | Opus 5.5 · high | yes | none |
| 56 | Ambient sound (Stable Audio Open small) | Opus 5.5 · medium | no | none |
| 59 | Campaign voices (waits for text) | Opus 5.5 · high | yes | none |
| 60 | Audio code fixes (audit 1) | Opus 5.5 · high | yes | none |
| 61 | UI sounds levelled, HUD clicks | Sonnet 5.5 · high | yes | none |
| 62 | Music loops, levels, calm pool | Sonnet 5.5 · medium | short | none |
| 63 | Audio mixer, ducking, panning, zoom | Opus 5.5 · high | yes | burst capture |
| 64 | Missing cues and creature foley | Opus 5.5 · high | yes | none |
| 65 | Rain and night ambience | Sonnet 5.5 · high | yes | none |
| 66 | CI compile check | Sonnet 5.5 · high | no | none |
| 67 | A sound-judging skill | Opus 5.5 · high | no | none |
| 77 | Statics marked for CoreCLR | Opus 5.5 · high | yes | player Quicks |

---

## Units

### 1. Drones
Done: no prompt.

### 2. Heavy bomber
Opus 5.5 · xhigh, reviewer xhigh. Never beside another roster or `AI/Commander.cs` item (3, 4, 8, 10, 11, 13, 23, 32, 34). May share one roster round with 3 and 4 (one Build 2-4, one Full eval).
```text
Backlog item 2 in /Users/sige/starforge: Heavy bomber. Read CLAUDE.md, docs/backlog.md (item 2 whole, its index row, "How to use", 2's lines in "Priorities, dependencies and merges") and the area notes for World, World/Mech (balance), AI, View and Editor.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 2 Heavy bomber: Opus xhigh, roster + AI/Commander + World air rules, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 2's index status to in progress (<this session's title>, <date>).
Scope: a slow, tough plane that flies bombing runs like the Swift's firing runs and never hovers; strong against structures and massed units, helpless against interceptors and flak; built at the Airfield. Have the scout agent list every touch point of a new unit first. A third-party model (licence checked and recorded) before a home-made one; a lore-fit check, and a card only if the lore would change. Bombs burst on the ground, so the friendly-fire rules apply to them. The standing rule holds: the Commander builds and answers it, the Mech's AI weighs it, wreck, blast and sound ship with it.
Checks: Editor/RosterTrials.cs and FriendFireTrials.cs, TacticalAirTrials.cs for the run, BugTrials.Cards for the build card, Build steps 2-4, a Quick evaluation, then a Full as the gate (a heavy run: on the orchestrator's GO, or while the author is away); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 2 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 2: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 2: <why>"); if none is running, give the author that line in your closing message.
```

### 3. Light tank
Opus 5.5 · high, reviewer xhigh. Same "never beside" set as 2.
```text
Backlog item 3 in /Users/sige/starforge: Light tank. Read CLAUDE.md, docs/backlog.md (item 3 whole, its index row, "How to use", 3's lines in "Priorities, dependencies and merges") and the area notes for World, World/Mech (balance), AI, View, Editor and Tools/blender.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 3 Light tank: Opus high, roster + AI/Commander picks, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 3's index status to in progress (<this session's title>, <date>).
Scope: a fast, lightly armoured tank between the Skimmer and the Mauler: a raider and flanker that beats infantry in the open and loses to Lancers and Rocketeers. Have the scout agent list every touch point of a new unit first. A third-party model (licence checked, recorded in fetch_assets.py, THIRD-PARTY.md and the README) before a home-made one; a lore-fit check for the name. The Commander picks and answers it, the Mech's AI weighs it; wreck, tracks and sounds ship with it.
Checks: Editor/RosterTrials.cs and TacticalVehicleTrials.cs, BugTrials.Cards, Build steps 2-4, python3 Tools/check_licences.py, a Quick evaluation, then a Full as the gate (heavy run: on the orchestrator's GO, or while the author is away); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 3 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 3: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 3: <why>"); if none is running, give the author that line in your closing message.
```

### 4. Engineer: repairs vehicles and structures
Opus 5.5 · xhigh, reviewer xhigh. Same "never beside" set as 2. Before 5.
```text
Backlog item 4 in /Users/sige/starforge: Engineer, a unit that repairs vehicles and structures. Read CLAUDE.md, docs/backlog.md (item 4 whole, its index row, "How to use", 4's lines in "Priorities, dependencies and merges" including the author's card answer) and the area notes for World, AI, View and Editor.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 4 Engineer: Opus xhigh, roster + World repair rules + AI/Commander, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 4's index status to in progress (<this session's title>, <date>).
Decided by the author (2026-12-09): the Engineer takes orders (right-click a unit or structure to repair it) and the AI uses the same public GameWorld.Cmd* order, paid from its ActionBudget; the guild Diggers take none, which is a deliberate difference. Still to decide, by card if not obvious: infantry or light vehicle, repair rate and cost, whether it mends the Mech in the field (slower than the bay). Have the scout agent list the touch points first. Item 5 builds on this unit: keep the repair order general enough to carry "build a field work".
Checks: a new trial for the repair order (player and AI path, interrupted repair, target dies), Editor/RosterTrials.cs, BugTrials.Cards, Build steps 2-4, a Quick evaluation, then a Full as the gate (heavy run: on the orchestrator's GO, or while the author is away); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 4 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 4: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 4: <why>"); if none is running, give the author that line in your closing message.
```

### 5a. Field works: design
Fable max. No Editor, no code. After 4.
```text
Backlog item 5 in /Users/sige/starforge, design stage only: Field works (sandbag cover, trenches, bridges, ramps) built by the Engineer of item 4. Read CLAUDE.md, docs/backlog.md (item 5 whole, its index row, "How to use", 5's lines in "Priorities, dependencies and merges") and the area notes for World (navigation, sight, cover), World/MapGen and AI.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 5 Field works design: Fable max, docs only, Editor no" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md yourself, then go on.
First step: set 5's index status to in progress (<this session's title>, <date>).
Decided by the author (2026-12-09): cover first (sandbags, trenches), bridges and ramps after. Write no code. Use the scout agent to read how the NavMesh, the SightMap and the cover rules would take each work type, then write a short design under docs/ (rules, costs, build time, what the AI does with each, what each changes in navigation and sight, the checks each needs, the split into build sessions) and put the open choices to the author on AskUserQuestion cards. Write his answers into item 5's text.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); the status stays in progress; no push.
End by sending the orchestrator/PM "DONE 5 design: <shas>; check: design read against the area notes; open: <cards unanswered or none>" (or "BLOCKED 5: <why>"); if none is running, give the author that line in your closing message.
```

### 5b. Field works: build (one work type a session)
Opus 5.5 · xhigh, reviewer xhigh. Never beside another MapGen/NavMesh item (6, 24, 32) or a roster item.
```text
Backlog item 5 in /Users/sige/starforge, build stage: Field works, work type <sandbags | trenches | bridges | ramps> (cover types first). Read CLAUDE.md, docs/backlog.md (item 5 whole with the author's answers, its index row, "How to use"), the design the 5a session wrote, and the area notes for World, World/MapGen, AI and View.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 5 Field works <type>: Opus xhigh, World nav/sight/cover + AI, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: confirm 5's index status reads in progress and add this session's title and the work type.
Build this one work type to the design: the Engineer's order, the structure or ground change, its NavMesh, sight and cover effects, the AI using it through the public orders, its model and sounds. Never read "no path" as arrival after a NavMesh rebuild.
Checks: MapChecks.Report, AgentPlay.OrderTrial and StallTrial across the work, TacticalCoverTrials.cs for cover, AgentPlay.IslandBatch for bridges and ramps, a Quick evaluation, then a Full as the gate (heavy run: on the orchestrator's GO, or while the author is away); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); say in item 5's text which work type is delivered; set 5 to done (<work sha>, <date>) only with the last type; no push.
End by sending the orchestrator/PM "DONE 5 <type>: <shas>; check: <named check + number>; open: <types left>" (or "BLOCKED 5: <why>"); if none is running, give the author that line in your closing message.
```

### 6. Hover units cross deep water
Opus 5.5 · xhigh, reviewer xhigh. Never beside 5b, 24, 32.
```text
Backlog item 6 in /Users/sige/starforge: Hover units cross deep water. Read CLAUDE.md, docs/backlog.md (item 6 whole, its index row, "How to use", 6's lines in "Priorities, dependencies and merges" including the author's card answer) and the area notes for World (nav areas), World/MapGen (base connectivity, islands), World/Mech and AI.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 6 Hover over deep water: Opus xhigh, World nav areas + MapGen checks + AI, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 6's index status to in progress (<this session's title>, <date>).
Decided by the author (2026-12-09): the hover units and the Mech may cross deep water. That opens base-safety and island cases: a base that deep water protected is now reachable, so check base connectivity, what the Commander assumes about approaches, and the Mech's routes. Use a NavMesh agent type or area for the crossers; everyone else is still stopped.
Checks: MapChecks.Report, AgentPlay.IslandBatch and GroveBatch, AgentPlay.OrderTrial for a crosser and a non-crosser over the same water, MechTrials.Watch for the Mech's crossing, a Quick evaluation, then a Full as the gate (heavy run: on the orchestrator's GO, or while the author is away); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 6 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 6: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 6: <why>"); if none is running, give the author that line in your closing message.
```

### 7. Morale round: Scorcher fuel bursts (7), deserters answer the Mech (12), celebrants and wounded Scorchers (22)
Opus 5.5 · high, reviewer xhigh. One session for the three (same morale, wounds and celebrant code). Never beside 9, 11, 13, 14 (`AI/MechBrain.cs`).
```text
Backlog items 7, 12 and 22 in /Users/sige/starforge, one morale and wounds round: a Scorcher's fuel can burst when hit (7), deserters answer the Mech (12), celebrants steady soldiers and comrades are reluctant to carry a wounded Scorcher (22). Read CLAUDE.md, docs/backlog.md (the three items whole, their index rows, "How to use", their lines in "Priorities, dependencies and merges" including the 22b answer) and the area notes for World (morale, fire, wounds), AI (MechBrain) and View.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 7+12+22 Morale round: Opus high, GameWorld.Morale + wounds + MechBrain.Night, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set the three index statuses to in progress (<this session's title>, <date>).
7: a small chance that a hit bursts the tanks, a fireball that hurts friend and foe round him and lights the grass. 12: some deserters fire back at the hunting Mech, some break and run again to a new spot out of its reach. 22a: a celebrant near soldiers steadies them (less pinning, freezing, desertion). 22b, decided by the author: other infantry sometimes carry a wounded Scorcher, far less often than other infantry; lampwardens (celebrants) never; fellow Scorchers do; the reason is dislike, not fear of fire (lore: the flame-troops line). Effects leave the world only as GameWorld.Events.
Checks: MoraleTrials.CampSeeds, Desert and Punish, Editor/WoundTrials.cs, AgentPlay.FireTrial for the burst, a new trial where one is missing, then a Full evaluation read at its morale line (heavy run: on the orchestrator's GO, or while the author is away); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting each delivered item to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 7+12+22: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED <n>: <why>"); if none is running, give the author that line in your closing message.
```

### 8. Mech-Hunters: programme needs a Mech Bay and an Armory (8), Mech and opponent weigh enemy hunters (13)
Opus 5.5 · xhigh, reviewer xhigh (13's row: the session edits MechBrain and the Commander; 8 alone is Sonnet 5.5 · high). Never beside another `AI/Commander.cs` or `AI/MechBrain.cs` item.
```text
Backlog items 8 and 13 in /Users/sige/starforge, one session: the Mech-Hunter Programme needs the side's own Mech Bay and an Armory (8); the Mech and the opponent weigh enemy Mech-Hunters (13). Read CLAUDE.md, docs/backlog.md (both items whole, their index rows, "How to use", their lines in "Priorities, dependencies and merges") and the area notes for AI, World and World/Mech.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 8+13 Mech-Hunters: Opus xhigh, GameWorld.Roster + AI/Commander + AI/MechBrain, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 8's index status to in progress (13 stays "merged into 8") (<this session's title>, <date>).
8: the programme needs both buildings (the author's call); when the bay falls, research already done stays (the safe default; say so in the report). Update the rule, the AI's tech wants, the unit asset, the field manual and the README. 13: check first what exists (the audit found the Mech's target pick already prefers a Mech-killer); the gap it named is that MechBrain does not keep away from enemy hunters and the Commander neither screens its Mech nor targets the hunters. Close what is really missing, by the AI invariants (the Commander only through Sees and the public orders; MechBrain is exempt). What counters Ironclads for a side without a bay is decided later with item 11: do not settle it here.
Checks: Editor/AuditTrials.cs (hunter odds), RosterTrials.cs, IroncladTrials.cs, BayEdgeCases.Run, a Quick evaluation, then a Full as the gate (heavy run: on the orchestrator's GO, or while the author is away); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 8 to done (13 stays merged) (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 8+13: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED <n>: <why>"); if none is running, give the author that line in your closing message.
```

## Mech

### 9a. Mech mode: design
Fable max. No Editor, no code.
```text
Backlog item 9 in /Users/sige/starforge, design stage only: Mech mode, the player fits and steers his own Mech. Read CLAUDE.md, docs/backlog.md (items 9 and 10 whole, 9's index row, "How to use", 9's lines in "Priorities, dependencies and merges"), docs/mechs.md, docs/campaign/campaign-design.md (R5, R25) and the area notes for AI (MechBrain), World/Mech and View.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 9 Mech mode design: Fable max, docs only, Editor no" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md yourself, then go on.
First step: set 9's index status to in progress (<this session's title>, <date>).
Already decided by the author: a separate Mech mode, skirmish unchanged; the player's Mech inside a full match won by the normal rule; the Mech can also be steered inside an ordinary field, entered and left mid-match with the staff commanding the rest; one knight to one Mech and core, as the lore has it; in the campaign the order is fixed (the Iron Lantern); nothing in the saddle may make the core's lines an "inner voice". Write no code. Use the scout agent for the hand-over from MechBrain to the player and back, then write a short design under docs/ (the fitting screen within the 100-point budget, controls with WASD kept for the camera rule, what MechBrain does while the player steers, what the AI memory learns or does not, the checks, the split into build sessions, which new parts of item 10 it needs) and put the open choices to the author on AskUserQuestion cards. Write his answers into item 9's text.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); the status stays in progress; no push.
End by sending the orchestrator/PM "DONE 9 design: <shas>; check: design read against docs/mechs.md and the lore; open: <cards unanswered or none>" (or "BLOCKED 9: <why>"); if none is running, give the author that line in your closing message.
```

### 9b. Mech mode: build
Opus 5.5 · xhigh, reviewer xhigh. Never beside another `AI/MechBrain.cs` item (7's round, 11, 13, 14, 32), 28, 38 (camera and input) or menu work (31, 35, 45, 48).
```text
Backlog item 9 in /Users/sige/starforge, build stage: Mech mode. Read CLAUDE.md, docs/backlog.md (item 9 whole with the author's answers, its index row, "How to use"), the design the 9a session wrote, docs/mechs.md and the area notes for AI, World/Mech, View and Editor.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 9 Mech mode build: Opus xhigh, MechBrain hand-over + fitting screen + camera/input, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: confirm 9's index status reads in progress and add this session's title.
Build to the design: the fitting screen (order, locomotion, frame, weapons, utility within the budget), the player steering the Mech in a full match, entering and leaving mid-match with MechBrain taking over cleanly, the staff commanding the rest. Command hotkeys never use W, A, S or D. The cheat must not work in this mode if the design makes it a session mode.
Checks: MechDuel.Run*Fresh*, MechDesigns.ArmourySurvey, BayEdgeCases.Run, MechTrials.Watch, a new trial for the hand-over (take, leave, Mech dies while steered), Editor/MenuTrials.cs for the screen, a Quick evaluation, then a Full as the gate (heavy run: on the orchestrator's GO, or while the author is away); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 9 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 9: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 9: <why>"); if none is running, give the author that line in your closing message.
```

### 9c / 10. Many more Mech parts
Opus 5.5 · high, reviewer xhigh. After 9b's fitting screen. Never beside another roster item.
```text
Backlog item 10 in /Users/sige/starforge: Many more Mech parts (weapons, utilities, locomotion, frames) for the draw and for Mech mode. Read CLAUDE.md, docs/backlog.md (item 10 whole, its index row, "How to use", 10's lines in "Priorities, dependencies and merges"), docs/mechs.md, the Mech mode design, and the area notes for World/Mech, AI, View and Tools/blender.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 10 Mech parts: Opus high, World/Mech parts + order weights + models, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 10's index status to in progress (<this session's title>, <date>).
Propose the list of new parts to the author on a card before building (names follow the lore; a lore change needs his OK). Each part gets its model or mount (third-party, licence checked, before home-made), its rules, its weight in each order's picks and its place on the fitting screen. Balance stays as measured: no part may move the Mech's strength target in the World/Mech notes.
Checks: MechDuel.Run*Fresh* over the seeds the notes name, MechDesigns.ArmourySurvey, MechTrackRide.Run for locomotion, python3 Tools/check_licences.py, a Quick evaluation; a Full if a part changes what the AI's Mech fields (heavy run: on the orchestrator's GO, or while the author is away); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 10 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 10: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 10: <why>"); if none is running, give the author that line in your closing message.
```

### 11. Matches without Mechs
No own session: built in [31a](#31a-campaign-phase-1-foundations-with-matches-without-mechs-11) as a `MatchRules` switch.

### 12. Deserters answer the Mech
No own session: in the [morale round (7)](#7-morale-round-scorcher-fuel-bursts-7-deserters-answer-the-mech-12-celebrants-and-wounded-scorchers-22).

### 13. Mech and opponent weigh enemy Mech-Hunters
No own session: with [8](#8-mech-hunters-programme-needs-a-mech-bay-and-an-armory-8-mech-and-opponent-weigh-enemy-hunters-13).

### 52. The opposing staff petitions its own knight
Opus 5.5 · xhigh, reviewer xhigh. Never beside another `AI/Commander.cs` or `AI/MechBrain.cs` item (8, 9b, 7's round, 14, 31a, 32b, 51b).
```text
Backlog item 52 in /Users/sige/starforge: the opponent's Commander petitions its own knight (Hold, Strike, Home), as the player can. Read CLAUDE.md, docs/backlog.md (item 52 whole, its index row, "How to use", the "Added after the audit" lines), docs/mechs.md (the petition) and the area notes for AI (the petition and "say why" paragraphs, the Commander's invariants) and World/Mech.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 52 Commander petitions: Opus xhigh, AI/Commander.cs + MechBrain.Petition.cs + PetitionTrials, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: put the item's open question to the author on an AskUserQuestion card (at which grades the opponent asks, and how often), write his answer into the item, then set 52's index status to in progress (<this session's title>, <date>).
Build: the Commander asks through GameWorld.CmdMechPetition, the call the mouse uses, paid from ActionBudget and from what its side sees only; its knight judges the ask exactly as he judges the player's (a request, never an order). The Commander learns about the Mech only through its advice: no petition may read MechBrain's state. An A/B switch (cleared at play stop and per evaluation game); "say why" stays team 0's.
Checks: PetitionTrials.Run/Report with the Commander's asks added (granted and refused by the player's numbers, 0 failed), BayEdgeCases.Run, two Quick evaluations per arm of the switch, then a Full as the gate (heavy run: on the orchestrator's GO, or while the author is away); reviewer at effort xhigh. Old evaluation records stop comparing once it asks: say so in docs/measurements.md.
Work by the project's rules (lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 52 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 52: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 52: <why>"); if none is running, give the author that line in your closing message.
```

### 53. The AI's other building rings and home defence's reach
Opus 5.5 · high, reviewer xhigh. Never beside another `AI/Commander.cs` item (8, 7's round, 9b, 14, 23b, 31a, 32b); `Commander.Wounds.cs` too.
```text
Backlog item 53 in /Users/sige/starforge: the AI's placing steps that still try one ring each, and home defence's reach. Read CLAUDE.md, docs/backlog.md (item 53 whole, its index row, "How to use", the ore-float lines in the AI notes) and the area notes for AI (Commander, the ore float) and World/MapGen.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 53 AI building rings: Opus high, AI/Commander.cs + Editor/FloatTrace.cs, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 53's index status to in progress (<this session's title>, <date>).
Trace first: extend FloatTrace.Ring to the Bunkhouse, the field hospital and the Sentinel and read supply used/cap and each step's held reasons to 900 s against Macro; fix only what is held. Then home defence's reach (threatHome 55 m): count production buildings lost beyond 40 m on the Rusher and Harasser lines, or stage Troopers onto an outer Garrison and count the home-defence orders. Last, BugTrials.DryExpandLate (needs the old rule: FloatTrace.DryExpandLateLegacy; step 3, docs/measurements.md > AI: The ore float).
Checks: the FloatTrace probe; Macro x5 against HEAD's Commander.cs staged as the control; a Quick; MapChecks connectivity at 450 s; RosterTrials.AIvsAIAir; reviewer at effort xhigh.
Work by the project's rules (AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 53 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 53: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 53: <why>"); if none is running, give the author that line in your closing message.
```

### 54. Why one Mech configuration shows up more often than others
Opus 5.5 · high. Read-only until the author has seen the cause. Never beside another roster item (10, 9c).
```text
Backlog item 54 in /Users/sige/starforge: why one Mech configuration appears more often than others. Read CLAUDE.md, docs/backlog.md (item 54 whole, its index row, "How to use") and the area notes for World/Mech (read it first) and AI.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 54 Mech configuration spread: Opus high, World/Mech/MechParts + MechArmoury, Editor yes (offline draws)" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 54's index status to in progress (<this session's title>, <date>).
Find out first and change nothing: draw a few thousand seeds of MechParts.Generate offline and count designs by frame, locomotion and gun mix; compare with MechArmoury.Score's picks (MechDesigns.ArmourySurvey), the AI's upgrade order and the fixed seed 1000; compare with what real menu matches field. Write the cause into item 54 with numbers, then put widen the draw, flatten the scores or leave it to the author on an AskUserQuestion card.
Checks: the seed-draw counts and the survey shares in the item; nothing changed before the author's answer; if he picks a change, MechDuel.Run*Fresh* and a Quick.
Work by the project's rules (lore, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 54 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 54: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 54: <why>"); if none is running, give the author that line in your closing message.
```

### 55. Unit and Mech voices
Opus 5.5 · high. After 67 (done); 63's mixer comes before the voices reach the game. First step is the ~60 key Mech lines in three voices.
```text
Backlog item 55 in /Users/sige/starforge: the Mech's voices, key lines first. Read CLAUDE.md, docs/backlog.md (item 55 whole, its index row, "How to use", items 59, 63 and 67) and the area notes for View (audio playback), Tools and the lore skill (the Mech speaks the core's words).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 55 Mech voices: Opus high, Tools/ generator + audio build + View playback, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 55's index status to in progress (<this session's title>, <date>).
Design card first (which Mech gets which voice A/B/C, the unit lines), then build: a generator under Tools/ (pinned model hashes, the three Kokoro treatments from Tools/make_voice_poc.py) fetched and recorded per the licence rules, the ~60 key Mech lines first, playback in View only, silent in agent runs. Judge every clip with the sound-judge skill (voice line says its text). Later steps (all Mech lines, then the units) are separate rounds.
Checks: each clip's whisper transcript matches its text; python3 Tools/check_licences.py; audio memory and size against the item's table; the three voices told apart.
Work by the project's rules (licences, lore, verify-change, Definition of done; nothing can be listened to from the agent's side: measure); confirm 63's mixer is committed before any playback goes in (else report BLOCKED for that part); reviewer for View changes; Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 55 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 55: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 55: <why>"); if none is running, give the author that line in your closing message.
```

## Combat and the battlefield

### 14. Smoke: the Mech spots through it (part b only)
Opus 5.5 · high, reviewer xhigh. Never beside another `AI/MechBrain.cs` item.
```text
Backlog item 14 in /Users/sige/starforge, part (b) only: the Mech's sensors see through smoke. Read CLAUDE.md, docs/backlog.md (item 14 whole, its index row, "How to use", 14's lines in "Priorities, dependencies and merges" including the 14b answer) and the area notes for World (sight rules), AI and View (smoke).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 14 Mech sees through smoke: Opus high, World sight rules + MechBrain, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 14's index status to in progress (<this session's title>, <date>).
Parts (a) blind fire into smoke and (c) less smoke exist since 2026-11-23: do not redo them. Decided by the author (2026-12-09): the Mech spots for its side through smoke, so what it sees there feeds GameWorld.Sees for its team (the Commander and the player's units then act on it by the normal rules; no other AI code reads through smoke). Show the player why a unit behind smoke is visible (a brief tooltip or mark at the place, no AI internals).
Checks: a new trial (an enemy behind a smoke screen: unseen without the Mech, seen with it in range, unseen again after it leaves), MathChecks.Run if kept sight state changes (0 mismatches), a Quick evaluation; reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 14 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 14: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 14: <why>"); if none is running, give the author that line in your closing message.
```

### 15. Visible damage on structures, vehicles, soldiers
Opus 5.5 · high. `FXDirector` set: never beside 17, 19's round.
```text
Backlog item 15 in /Users/sige/starforge: Visible damage on structures, vehicles and soldiers. Read CLAUDE.md, docs/backlog.md (item 15 whole, its index row, "How to use", 15's lines in "Priorities, dependencies and merges") and the area notes for View, Shaders and Editor.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 15 Visible damage: Opus high, View (UnitView, FXDirector) + shaders, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 15's index status to in progress (<this session's title>, <date>).
Damage shows and grows with lost health: scorch and holes on buildings, dents, torn plates and lost parts on vehicles, wounds on soldiers. Presentation only: UnitView never writes to the Unit. Third-party decals or textures (licence checked and recorded) before home-made. New shader keywords need a played match and Build step 5; alpha test stays on tree foliage only. Say on a card which of the three (structures, vehicles, soldiers) comes first if the round cannot hold all.
Checks: the AgentPlay *Look captures read as PNGs at three health levels, AgentPlay.FXCounts, then the measure-performance skill for a player fps pair before and after (heavy run: on the orchestrator's GO, or while the author is away; the bar is 35 fps); reviewer at default effort.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 15 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 15: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 15: <why>"); if none is running, give the author that line in your closing message.
```

### 16. Missed rounds mark the ground
No own session: in the [fire and debris round (19)](#19-fire-and-debris-round-burning-buildings-19-debris-with-weight-20-missed-rounds-16).

### 17. Better air dogfights
Opus 5.5 · high, reviewer xhigh. `FXDirector` set: never beside 15, 19's round; never beside 2.
```text
Backlog item 17 in /Users/sige/starforge: Better air dogfights. Read CLAUDE.md, docs/backlog.md (item 17 whole, its index row, "How to use", 17's lines in "Priorities, dependencies and merges" including the author's card answer) and the area notes for World (flight rules), AI and View.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 17 Air dogfights: Opus high, World flight rules + AI aircraft + View tracers, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 17's index status to in progress (<this session's title>, <date>).
Decided by the author (2026-12-09): rules too, not look only. Turning chases, overshoots, tracers, a hurt plane breaking away; Swift against Kestrel and Razorwing first. The AI's aircraft use it through the public orders. The audit's warning: the homing rounds are easy to break, so check them before and after.
Checks: Editor/TacticalAirTrials.cs before and after, a new trial counting chase turns, overshoots and break-aways over fixed seeds, the AgentPlay *Look captures for tracers, a Quick evaluation, then a Full as the gate (heavy run: on the orchestrator's GO, or while the author is away); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 17 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 17: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 17: <why>"); if none is running, give the author that line in your closing message.
```

### 18. Fire starts less often
Done: no prompt.

### 19. Fire and debris round: burning buildings (19), debris with weight (20), missed rounds (16)
Opus 5.5 · high (19's row). One `FXDirector` round against the 900 smoke budget: never beside 15, 17.
```text
Backlog items 19, 20 and 16 in /Users/sige/starforge, one View round: burning buildings look better (19), explosion debris falls with weight (20), missed rounds mark the ground (16). Read CLAUDE.md, docs/backlog.md (the three items whole, their index rows, "How to use", their lines in "Priorities, dependencies and merges") and the area notes for View, Shaders and Tools.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 19+20+16 Fire and debris round: Opus high, View/FXDirector + flipbooks, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set the three index statuses to in progress (<this session's title>, <date>).
19: better flames, smoke column and glow on a burning structure, within the shared smoke budget (900). 20: debris flies and lands as heavy pieces do (mass, less float, hard landings with dust). 16: check first with one burst capture whether a missed rifle or machine-gun round already shows a puff and a mark; add it only where it is missing, cheap and pooled. Presentation only. Third-party flipbooks or sounds (licence checked and recorded) before home-made.
Checks: AgentPlay.BuildingFireTrial, FxLook.Run and the AgentPlay *Look captures read as PNGs, AgentPlay.FXCounts against the budget, AgentPlay.RifleCheck for 16, then the measure-performance skill for a player fps pair before and after (heavy run: on the orchestrator's GO, or while the author is away; the bar is 35 fps); reviewer at default effort.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting each delivered item to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 19+20+16: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED <n>: <why>"); if none is running, give the author that line in your closing message.
```

### 20. Explosion debris falls with weight
No own session: in the [fire and debris round (19)](#19-fire-and-debris-round-burning-buildings-19-debris-with-weight-20-missed-rounds-16).

### 21. Field hospital does not block paths
Opus 5.5 · high, reviewer xhigh. Never beside 23b (carving and placement).
```text
Backlog item 21 in /Users/sige/starforge: the Field Hospital does not block paths. Read CLAUDE.md, docs/backlog.md (item 21 whole, its index row, "How to use", 21's lines in "Priorities, dependencies and merges") and the area notes for World (navigation, wounds) and AI (placement).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 21 Field hospital paths: Opus high, World NavMesh carve + placement, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 21's index status to in progress (<this session's title>, <date>).
Bug-fix shape: reproduce first (a pitched hospital that cuts a lane or strands units, with numbers), then choose the smaller cure: a smaller carve or a passable tent, or a placement rule that keeps it off lanes for the player and the AI alike. Never read "no path" as arrival.
Checks: AgentPlay.OrderTrial and StallTrial through a pitched hospital before and after, MapChecks.Report in play (structures), Editor/WoundTrials.cs still passing, a Quick evaluation; report REPRODUCED / FIXED AND VERIFIED; reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 21 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 21: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 21: <why>"); if none is running, give the author that line in your closing message.
```

### 22. Celebrants lift morale; comrades shun wounded Scorchers
No own session: in the [morale round (7)](#7-morale-round-scorcher-fuel-bursts-7-deserters-answer-the-mech-12-celebrants-and-wounded-scorchers-22).

### 23a. Walls and a planned AI base: layout design
Fable or Opus 5.5 · max. No Editor, no code.
```text
Backlog item 23 in /Users/sige/starforge, design stage only: walls, and an AI that builds its base in thought-through places. Read CLAUDE.md, docs/backlog.md (item 23 whole, its index row, "How to use", 23's lines in "Priorities, dependencies and merges" including the author's card answer), docs/ai.md and the area notes for AI (placement, the open "no spot" trace at team 1's inner ring), World (navigation) and World/MapGen.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 23 Walls and base layout design: max, docs only, Editor no" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md yourself, then go on.
First step: set 23's index status to in progress (<this session's title>, <date>).
Decided by the author (2026-12-09): walls with gates; the AI builds only where lanes stay open. Write no code. Use the scout agent to read how the Commander places structures today, then write a short design under docs/ (the wall and gate rules and costs, how a wall carves the NavMesh without walling a side in, a planned base layout: towers on the approaches, production behind, walls across chokepoints, how the Commander finds chokepoints by the AI invariants, the checks, the split into build sessions) and put the open choices to the author on AskUserQuestion cards. Write his answers into item 23's text.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); the status stays in progress; no push.
End by sending the orchestrator/PM "DONE 23 design: <shas>; check: design read against docs/ai.md and the AI notes; open: <cards unanswered or none>" (or "BLOCKED 23: <why>"); if none is running, give the author that line in your closing message.
```

### 23b. Walls and a planned AI base: build
Opus 5.5 · xhigh, reviewer xhigh. Never beside another `AI/Commander.cs` item or 21.
```text
Backlog item 23 in /Users/sige/starforge, build stage: walls with gates and the AI's planned base layout. Read CLAUDE.md, docs/backlog.md (item 23 whole with the author's answers, its index row, "How to use"), the design the 23a session wrote, docs/ai.md and the area notes for AI, World, View and Editor.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 23 Walls build: Opus xhigh, AI/Commander placement + World structures and carve, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: confirm 23's index status reads in progress and add this session's title.
Build to the design: the wall and gate structure for player and AI (model third-party and licence checked before home-made), its carve, and the Commander's planned layout placed through the public orders. A wall may never close a side's last lane; fix the open "no spot" placement trace while in that code.
Checks: MapChecks.Report in play, AgentPlay.OrderTrial and StallTrial through a walled base and its gates, Editor/DefenceTrials.cs, a new trial that the AI's base keeps every lane open over fixed seeds, a Quick evaluation, then a Full as the gate (heavy run: on the orchestrator's GO, or while the author is away); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 23 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 23: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 23: <why>"); if none is running, give the author that line in your closing message.
```

### 24. More natural cover and ruins on the map
Opus 5.5 · xhigh, reviewer xhigh. Never beside 32, 5b, 6. Changes the seed-1000 map: the baselines are re-taken once after 24, 27 and 32.
```text
Backlog item 24 in /Users/sige/starforge: More natural cover and ruins on the map. Read CLAUDE.md, docs/backlog.md (item 24 whole, its index row, "How to use", 24's lines in "Priorities, dependencies and merges") and the area notes for World/MapGen, World (cover, vegetation, ore mirrored) and View.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 24 Natural cover and ruins: Opus xhigh, World/MapGen + models, Editor yes, changes the seed-1000 map" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 24's index status to in progress (<this session's title>, <date>).
Cover the soldiers can use (rock outcrops, fallen trunks, hedges, banks) and ruins placed where they make sense, never walls scattered at random. Changes go in MapGenerator, never MapBuilder. Keep base connectivity, the grove check and the mirrored ore. Third-party models (licence checked and recorded) before home-made. The seed-1000 map changes, which invalidates every fps and evaluation baseline: say so in START and DONE, and do not re-take them yourself unless the PM says 27 and 32 are also in.
Checks: MapChecks.Report (edit mode and play), AgentPlay.GroveBatch and IslandBatch, Editor/TacticalCoverTrials.cs with soldiers taking the new cover, python3 Tools/check_licences.py, a Quick evaluation; reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 24 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 24: <shas>; check: <named check + number>; open: baselines to re-take, <other items or none>" (or "BLOCKED 24: <why>"); if none is running, give the author that line in your closing message.
```

## Look and animation

### 25. Animation round: better deaths (25), layered soldier animation (26)
Opus 5.5 · high. One session for both (one rig change).
```text
Backlog items 25 and 26 in /Users/sige/starforge, one animation round: better death animations (25) and layered soldier animation, the upper body aiming over walking legs (26). Read CLAUDE.md, docs/backlog.md (both items whole, their index rows, "How to use", their lines in "Priorities, dependencies and merges") and the area notes for View, Tools/blender, Tools and Editor.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 25+26 Animation round: Opus high, soldier rig views and builders + Tools/blender, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set both index statuses to in progress (<this session's title>, <date>).
25: better falls for soldiers and creatures, working with the ragdoll and the cape's bunching. 26: layers so a man walks and aims, runs and reloads. Third-party clips first, CC0 or CC-BY only, checked before use and recorded in fetch_assets.py, THIRD-PARTY.md and the README; Mixamo is barred. Models go through the headless Blender pipeline, never hand-edited output. Presentation only. The campaign's walks need figures that hold at 2 m: keep that in view.
Checks: Editor/ModelSheet.cs sheets read as PNGs before and after, the AgentPlay *Look captures of deaths and of walk-and-aim, python3 Tools/check_licences.py, then the measure-performance skill for a player fps pair (heavy run: on the orchestrator's GO, or while the author is away; the bar is 35 fps); reviewer at default effort.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 25 and 26 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 25+26: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED <n>: <why>"); if none is running, give the author that line in your closing message.
```

### 26. Layered soldier animation
No own session: in the [animation round (25)](#25-animation-round-better-deaths-25-layered-soldier-animation-26).

### 27. Better-looking trees
Opus 5.5 · high. Changes the seed-1000 look: baselines re-taken once after 24, 27 and 32.
```text
Backlog item 27 in /Users/sige/starforge: Better-looking trees. Read CLAUDE.md, docs/backlog.md (item 27 whole, its index row, "How to use", 27's lines in "Priorities, dependencies and merges") and the area notes for View, Shaders, World (vegetation, felling, fire), Tools and Tools/blender (scanned plants).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 27 Trees: Opus high, tree models + foliage shader + vegetation, Editor yes, changes fps baselines" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 27's index status to in progress (<this session's title>, <date>).
Better tree models and look: third-party scans first (licence checked and recorded), within the leaf-card and alpha-test rules (alpha test only on tree foliage; no shader writes motion vectors) and the fps budget. Felling, fire and wind must keep working on the new trees. Show the author before-and-after captures on a card before the full swap; his eye decides.
Checks: Editor/TreeTrials.cs, AgentPlay.FellTrial and FireTrial, captures read as PNGs, python3 Tools/check_licences.py, Build step 5 after a played match if keywords change, then the measure-performance skill: a player fps pair and the shimmer burst before and after (heavy run: on the orchestrator's GO, or while the author is away; the bar is 35 fps); reviewer at default effort.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 27 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 27: <shas>; check: <named check + number>; open: baselines to re-take, <other items or none>" (or "BLOCKED 27: <why>"); if none is running, give the author that line in your closing message.
```

## Modes and content

### 28. Third-person cinematic view (beta)
Opus 5.5 · high. Never beside 38 or 9b (`RTSCamera.cs`, `PlayerController.cs`). Before 31b.
```text
Backlog item 28 in /Users/sige/starforge: Third-person cinematic view, marked beta. Read CLAUDE.md, docs/backlog.md (item 28 whole, its index row, "How to use", 28's lines in "Priorities, dependencies and merges") and the area notes for View (camera, fog) and Game.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 28 Third-person cinematic camera: Opus high, View/RTSCamera + PlayerController, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 28's index status to in progress (<this session's title>, <date>).
The author's call: a camera only, not control. It follows a chosen unit from behind (not the Mech); the unit keeps fighting by its own judgement and the player's orders; no first person, no taking over; marked beta in the game; no graphics change and no fps cap in that view; back to the RTS view at any time and when the unit dies. The fog still hides what the player's side does not see. The key must not be W, A, S or D; name it as on a US keyboard. Work in the main tree: the stale worktree named in the item is not used (deleting it is the author's word). Item 29 and the campaign's walks will sit on this camera: leave a clean entry point.
Checks: a new trial (enter on a unit, the camera follows, exit by key, exit on death, the RTS camera state restored), Editor/CameraKeyTrials.cs or UXTrials.cs still passing, a capture read as a PNG; reviewer at default effort.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 28 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 28: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 28: <why>"); if none is running, give the author that line in your closing message.
```

### 29. Cutscene: walk a Trooper, drive a Mauler
No own session: built in [31b](#31b-campaign-phase-2-the-slice-with-the-walk-29-and-the-tutorial-30).

### 30. Tutorial as the first mission
No own session: it is campaign mission T, built in [31b](#31b-campaign-phase-2-the-slice-with-the-walk-29-and-the-tutorial-30).

### 31a. Campaign phase 1: foundations, with matches without Mechs (11)
Opus 5.5 · xhigh, reviewer xhigh. Handed out only on the author's word (the design stopped on his card). Never beside another `AI/Commander.cs` or menu item (8, 9b, 32b, 35, 45, 48).
```text
Backlog item 31 in /Users/sige/starforge, phase 1 (foundations), with item 11 (matches without Mechs) built in it. Read CLAUDE.md, docs/backlog.md (items 31 and 11 whole, their index rows, "How to use", their lines in "Priorities, dependencies and merges"), docs/campaign/where-it-stands.md and campaign-design.md (sections 8, 10 and 12; R1-R4, R6-R8), and the area notes for Game, World, AI and Editor.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 31 phase 1 + 11 Campaign foundations: Opus xhigh, MatchRules + mission director + HUD strip + menu, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: add this session's title and the date to 31's in-progress status, and set 11 to in progress.
Build the design's phase 1 and nothing of phase 2: MatchRules, the mission director, the objectives HUD, the dialogue strip, the text table, CampaignData with a sealed save of campaign progress, the cheat gate (no cheat in the campaign) and Editor/CampaignTrials.cs. Item 11 is one MatchRules switch, also shown on Operation setup and for Observe: no Mech Bay and no Mech, with the AI's bay, upgrade and "their Mech" logic standing down cleanly (the audit counted 14 files that reference the bay). What counters Ironclads without a bay is still the author's to decide: ask him by card when you reach it. The design is settled; a change to it or to the lore needs his OK.
Checks: the new CampaignTrials, Editor/CheatTrials.cs and MenuTrials.cs, BayEdgeCases.Run with the switch off (unchanged) and a no-Mech match played to its end by the AI, BugTrials.Statics before and after, a Quick evaluation, then a Full with default rules as the gate that skirmish did not move (heavy run: on the orchestrator's GO, or while the author is away); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); 31 stays in progress with "phase 1 done (<work sha>)" in its text; a follow-up commit sets 11 to done (<work sha>, <date>); update docs/campaign/where-it-stands.md; no push.
End by sending the orchestrator/PM "DONE 31 phase 1 + 11: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 31: <why>"); if none is running, give the author that line in your closing message.
```

### 31b. Campaign phase 2: the slice, with the walk (29) and the tutorial (30)
Opus 5.5 · high. After 31a and 28. Ends with the author playing the slice.
```text
Backlog item 31 in /Users/sige/starforge, phase 2 (the slice), with items 29 (the walk) and 30 (the tutorial) built in it. Read CLAUDE.md, docs/backlog.md (items 31, 29, 30 and 48 whole, their index rows, "How to use"), docs/campaign/where-it-stands.md, campaign-design.md, the mission sheets for T and 1-4 in campaign-missions.md, the matching scenes in campaign-scripts.md, the lore's writing rules (section 13), and the area notes for Game, View, AI and Editor.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 31 phase 2 + 29 + 30 Campaign slice: Opus high, missions T and 1-4 + walk 1, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: add this session's title to 31's status and set 29 to in progress (30 stays "merged into 31").
Build the tutorial (mission T, with the dismissable first-start prompt that says it is worth doing) and missions 1-4 with walk 1 on the camera of item 28 (a puppet walk: settle scripted or steered as the design says). Hints stay brief tooltips at the control; the tutorial teaches by doing. All text follows the lore; the script file's small inventions are samples, each decided by the author when its scene's real text is written: collect them on cards. No cheat in the campaign.
Checks: Editor/CampaignTrials.cs extended per mission (each objective reachable, each ending fires, progress saved and reloaded), Editor/LoreTrials.cs for the text, a muted agent play-through of each mission where a script can drive it; reviewer at default effort (xhigh for any AI or World change).
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); 31 stays in progress; a follow-up commit sets 29 to done (30 stays merged) (<work sha>, <date>); update docs/campaign/where-it-stands.md; no push. The gate is the author playing the slice: end with a card asking him to play it and say whether to go on.
End by sending the orchestrator/PM "DONE 31 phase 2 + 29 + 30: <shas>; check: <named check + number>; open: the author plays the slice" (or "BLOCKED 31: <why>"); if none is running, give the author that line in your closing message.
```

### 31c. Campaign: further levels (one act a session)
Opus 5.5 · high. Only after the author has played the slice and said go on; Act II needs 9, Act III needs 32.
```text
Backlog item 31 in /Users/sige/starforge, levels of <act or mission numbers>. Read CLAUDE.md, docs/backlog.md (item 31 whole, its index row, "How to use"), docs/campaign/where-it-stands.md, campaign-design.md, the mission sheets and scenes for these missions, the lore's writing rules (section 13), and the area notes for Game, View, AI and Editor.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 31 Campaign missions <numbers>: Opus high, mission data + scripts, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: add this session's title and the mission numbers to 31's status.
Build these missions on the phase 1 foundations, to their sheets; text follows the lore, the lore's section 11 questions are never answered, and each invented line goes to the author on a card. The four finales exclude each other: the progress save must hold that.
Checks: Editor/CampaignTrials.cs extended per mission (objectives reachable, endings fire, save and reload), Editor/LoreTrials.cs; reviewer at default effort (xhigh for any AI or World change, and then a Full evaluation with default rules on the orchestrator's GO or while the author is away).
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); 31 stays in progress until the last mission, then a follow-up commit sets it to done (<work sha>, <date>); update docs/campaign/where-it-stands.md; no push.
End by sending the orchestrator/PM "DONE 31 missions <numbers>: <shas>; check: <named check + number>; open: <missions left>" (or "BLOCKED 31: <why>"); if none is running, give the author that line in your closing message.
```

### 32a. General alliances and 2 v 2: scout sweep and design
Fable or Opus 5.5 · max. No Editor, no code. The author's word to start was given 2026-12-08 (built before the campaign).
```text
Backlog item 32 in /Users/sige/starforge, sweep and design stage only: general alliances (2 v 2, three-sided and four-way fields), four-player maps, allied Mechs. Read CLAUDE.md, docs/backlog.md (item 32 whole, its index row, "How to use", 32's lines in "Priorities, dependencies and merges"), docs/campaign/campaign-design.md (R10, R17, decision 7), docs/ai.md, docs/mechs.md, docs/two-vs-two-ai.md (the AI concept and technical draft of 2026-12-15: check it against your sweep, and put its section 18 choices on your cards), the lore on the four wings, and the area notes for World, World/MapGen, AI, Game and View.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 32 Alliances sweep and design: max, docs only, Editor no" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md yourself, then go on.
First step: set 32's index status to in progress (<this session's title>, <date>).
Decided by the author: general alliances, teams as a per-side setting; allied Mechs coordinate, may be mended at an ally's bay, and each is a little weaker so the player stays the deciding force; base positions are a generator input. Write no code. First a scout sweep listing every two-team assumption (rules such as u.team < 2, sight and Sees per team, the mirrored map and ore twins, the evaluation and benchmark, the HUD, AI memory, Mech speech line variants, palettes). Then a short design under docs/ (teams and shared sight, the four-base map with the ore still mirrored through the centre, allied Mech rules and talk, what the Commander knows of an ally by the AI invariants, the evaluation for four sides, the checks, the split into build sessions) and the open choices to the author on AskUserQuestion cards. Write his answers into item 32's text.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); the status stays in progress; no push.
End by sending the orchestrator/PM "DONE 32 design: <shas>; check: sweep covers <n> touch points; open: <cards unanswered or none>" (or "BLOCKED 32: <why>"); if none is running, give the author that line in your closing message.
```

### 32b. General alliances and 2 v 2: build
Opus 5.5 · xhigh, reviewer xhigh. Alone on AI, World and MapGen: never beside any `AI/Commander.cs`, `AI/MechBrain.cs` or MapGen item (2, 3, 4, 5b, 6, 8, 9b, 11, 23b, 24, 34). Changes the seed-1000 map: baselines re-taken once after 24, 27 and 32.
```text
Backlog item 32 in /Users/sige/starforge, build stage <whole | the part the design names>: general alliances, four-player maps, allied Mechs. Read CLAUDE.md, docs/backlog.md (item 32 whole with the author's answers, its index row, "How to use"), the sweep and design the 32a session wrote, docs/two-vs-two-ai.md (the AI draft, as the design amended it), docs/ai.md, docs/mechs.md and the area notes for World, World/MapGen, World/Mech, AI, Game, View and Editor.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 32 Alliances build: Opus xhigh, World rules + MapGen + AI + evaluation + HUD, Editor yes, alone on AI/World/MapGen" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: confirm 32's index status reads in progress and add this session's title.
Build to the design, touch point by touch point from the sweep. A 1 v 1 match on the old settings must play exactly as before: that is the first gate. The Commander learns of an ally only by the AI invariants; allied Mechs' new lines follow the lore's writing rules; the ore stays mirrored through the map centre.
Checks: a Full evaluation of 1 v 1 against the last record before any four-side work is called done (heavy run: on the orchestrator's GO, or while the author is away), MapChecks.Report, AgentPlay.GroveBatch and IslandBatch on four-base maps, Editor/WingTrials.cs, BayEdgeCases.Run, MathChecks.Run (0 mismatches), a new four-side AI trial played to its end over fixed seeds; reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 32 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 32: <shas>; check: <named check + number>; open: baselines to re-take, <other items or none>" (or "BLOCKED 32: <why>"); if none is running, give the author that line in your closing message.
```

### 33. Multiplayer: second audit (after 32)
Fable or Opus 5.5 · max. **Waits until 32 is built.** The first audit is done: `docs/multiplayer-audit-1.md` (2026-12-09, before 32). This session redoes it against the built 32; a note only, no build.
```text
Backlog item 33 in /Users/sige/starforge, SECOND AUDIT (after 32 is built): Multiplayer. Read CLAUDE.md, docs/backlog.md (items 33 and 32 whole, their index rows, "How to use", their lines in "Priorities, dependencies and merges"), docs/multiplayer-audit-1.md whole (the first audit: this session starts from it), the design note the 32a session wrote, and the area notes for World, AI and Game.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 33 Multiplayer second audit: max, docs only, Editor no" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md yourself, then go on.
First step: confirm 32's index status reads done (if it does not, stop and report BLOCKED 33); set 33's index status to in progress (second audit, <this session's title>, <date>).
Write no code. Work through the first audit's section 13. Re-check every file:line and count (13.1). Mark each assumption A1 to A16 held or not against the built 32 and say what that changes in the verdict and in the cost table. Answer what only a built 32 can answer (13.2): use the scout agent, a four-side benchmark report and the headless evaluation's trace; a run that needs the Editor or a player goes through queue.py, a heavy one waits for the orchestrator's GO. Read the package versions, the prices, the relay's free-traffic rule and the licences left unverified again.
Write docs/multiplayer-audit-2.md: what changed since the first audit, the verdict, the cost in sessions redone, the recommendation, what is still unmeasured. Link it from item 33.
Then ask the author on a card: plan it now (a design session and the spike next), keep it parked, or drop it.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); set the status to what his card says; no push.
End by sending the orchestrator/PM "DONE 33 second audit: <shas>; check: A1 to A16 marked against the code; open: <the author's card or none>" (or "BLOCKED 33: <why>"); if none is running, give the author that line in your closing message.
```

### 34. Research: design card (parked)
Fable or Opus 5.5 · max. **Parked** by the author; hand out only on his word. The build prompt is written after the design.
```text
Backlog item 34 in /Users/sige/starforge, design stage only: Research, a research house and research points. Read CLAUDE.md, docs/backlog.md (item 34 whole, its index row, "How to use", 34's lines in "Priorities, dependencies and merges"), docs/gameplay.md (the Armory's upgrades), docs/campaign/campaign-design.md (the tech gate, R6), docs/ai.md and the area notes for World and AI.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 34 Research design: max, docs only, Editor no" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md yourself, then go on.
First step: set 34's index status to in progress (<this session's title>, <date>).
Write no code. Settle on paper how research sits with the Armory's upgrades (replace, extend, or a separate tree) and with the campaign's tech gate, what a researcher is in the lore (a lore addition needs the author's OK), what the points buy with ore, and how the Commander uses it. Write a short design under docs/ with the build split and its checks, and put the choices to the author on AskUserQuestion cards. Write his answers into item 34's text.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); the status stays in progress or goes back to parked by his card; no push.
End by sending the orchestrator/PM "DONE 34 design: <shas>; check: design read against docs/gameplay.md and the lore; open: <cards unanswered or none>" (or "BLOCKED 34: <why>"); if none is running, give the author that line in your closing message.
```

### 35. The books readable in the game
Sonnet 5.5 · high. Never beside 31a/31b menu work, 45 or 48 (shared UI files).
```text
Backlog item 35 in /Users/sige/starforge: The books readable in the game. Read CLAUDE.md, docs/backlog.md (item 35 whole, its index row, "How to use", 35's lines in "Priorities, dependencies and merges"), docs/lore/the-three-books.md, docs/lore/old-language.md and the lore's writing rules (section 13).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 35 Books in the Field manual: Sonnet high, UI/MenuController + UXML/USS + text, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 35's index status to in progress (<this session's title>, <date>).
Put the Three Books of the Readings and the other canon texts into the Field manual next to the Chronicle, the Old Language with its Vulgar reading. The text is taken from the canon files unchanged (a generator or a build step that copies it, so the two cannot drift); nothing is rewritten, nothing from the lore's section 11 is answered. Ask the author on a card which other texts go in. Find the page code with Grep (UI/MenuController.cs is large: read ranges). Use the star-blue palette and the fonts already in the menus.
Checks: Editor/MenuTrials.cs and LoreTrials.cs (or a new trial: every book opens, pages turn, the text equals the canon file), a capture of the page read as a PNG at the smallest supported resolution; reviewer at default effort.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 35 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 35: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 35: <why>"); if none is running, give the author that line in your closing message.
```

### 36. More music (third-party)
Sonnet 5.5 · medium. Short Editor use (import, one audio check).
```text
Backlog item 36 in /Users/sige/starforge: More music, third-party. Read CLAUDE.md (the licence section whole), docs/backlog.md (item 36 whole, its index row, "How to use", 36's lines in "Priorities, dependencies and merges") and the area notes for Tools (asset fetching, audio build, music measuring) and View (audio playback).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 36 More music: Sonnet medium, Tools/fetch_assets.py + audio assets + register, Editor short" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 36's index status to in progress (<this session's title>, <date>).
Find CC0 or CC-BY tracks for the missing moods (night, the Quenching, victory, defeat, the Season). Check each licence on its source page before downloading; nothing -SA, -NC, -ND, "personal use" or with terms you cannot find; a doubtful one is left out and named. Give the author the shortlist with links on a card, since he judges by ear, and take only what he picks. Each track is fetched in Tools/fetch_assets.py, registered in THIRD-PARTY.md and credited in the README in the same change, and wired to its mood.
Checks: python3 Tools/check_licences.py (say what it said), python3 Tools/measure_music.py for loudness against the level the Tools notes name, AgentPlay.AudioReport in a muted agent play.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files with their .meta and LFS files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 36 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 36: <shas>; check: check_licences <result>, loudness <numbers>; open: <items or none>" (or "BLOCKED 36: <why>"); if none is running, give the author that line in your closing message.
```

### 37. Own music: LilyPond score, MuseScore 4 render (parked)
Opus 5.5 · medium. **Parked** until the author has time to listen.
```text
Backlog item 37 in /Users/sige/starforge, an experiment the author judges by ear: one piece of our own music, scored in LilyPond and rendered with MuseScore 4. Read CLAUDE.md (the licence section whole), docs/backlog.md (item 37 whole, its index row, "How to use", 37's lines in "Priorities, dependencies and merges") and the area notes for Tools (audio build, music measuring).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 37 Own music experiment: Opus medium, a score outside Assets, Editor no" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md yourself, then go on.
First step: set 37's index status to in progress (<this session's title>, <date>).
Check first that LilyPond and MuseScore 4 are installed; if not, ask the author by card before installing anything. Our score is MIT; the render's sounds must allow redistribution: check the soundfont's terms on its own page (MuseScore's bundled General soundfont is the likely safe path; Muse Sounds have their own terms) and write what you found before rendering. Write one short piece for one mood, render it, and keep it outside Assets/ until the author has listened: ask him by card with the file's path. Only on his yes does it go into the game, registered in THIRD-PARTY.md.
Checks: python3 Tools/measure_music.py on the render; python3 Tools/check_licences.py if anything enters Assets/.
Work by the project's rules (licences, lore, verify-change, Definition of done); ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); set the status by his card (done, or dropped with the reason); no push.
End by sending the orchestrator/PM "DONE 37: <shas>; check: soundfont licence <finding>, loudness <number>; open: <the author's ear or none>" (or "BLOCKED 37: <why>"); if none is running, give the author that line in your closing message.
```

### 48. Rework the tooltips and add a learn-to-play system
Opus 5.5 · high. Never beside 31a/31b menu work, 35 or 45 (shared UI files).
```text
Backlog item 48 in /Users/sige/starforge: Rework the tooltips and add first-time hints. Read CLAUDE.md, docs/backlog.md (item 48 whole with the author's answers, its index row, "How to use") and docs/gameplay.md (Controls).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 48 Tooltips and hints: Opus high, UI/HUDController + UI/MenuController + USS/UXML, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 48's index status to in progress (<this session's title>, <date>).
(a) Button tooltips no longer show all the time: they appear on a short hover and stay out of the way during play. (b) Contextual first-time hints, brief and at the control: the first are for selection and drag-select, then camera, command cards and the tactical view; each shows once, remembered per player profile, with a settings button that resets them; one settings switch, Hints on/off (off hides the first-time hints; tooltips still show on hover). No permanent help screen; no AI internals in any hint; keys named as on a US keyboard. The HUD files are large: Grep, then read ranges. Keep the HUD free of per-frame allocations.
Checks: Editor/UXTrials.cs and MenuTrials.cs still passing, a new trial (a hint shows once, not again after a restart, again after the reset, never with Hints off; a tooltip shows only after the hover delay), captures read as PNGs; reviewer at default effort.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 48 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 48: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 48: <why>"); if none is running, give the author that line in your closing message.
```

### 51a. A doctrine for each wing: design card
Fable or Opus max. No Editor, no code.
```text
Backlog item 51 in /Users/sige/starforge, design stage only: a doctrine for each of the four wings (today the wing choice is paint only). Read CLAUDE.md, docs/backlog.md (item 51 whole, its index row, "How to use", the "Added after the audit" lines, item 32), docs/lore/starforge-lore.md (the four wings and section 13), docs/gameplay.md, docs/ai.md and the area notes for AI and World.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 51 Wing doctrines design: max, docs only, Editor no" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md yourself, then go on.
First step: set 51's index status to in progress (<this session's title>, <date>).
Write no code. Use the scout agent for what a doctrine would touch (World/Wings.cs, TacticalRules, the unit defs, StrategySelector's plan weights, the knight's temper, the Season's wing across). Draft two or three doctrine sets, each a trade and never plain strength (the lore keeps the wings equal), each drawn from what the wing wants with the Starforge, and put the item's open choices to the author on AskUserQuestion cards: what a doctrine may change, how large it is, whether Skirmish offers "no doctrine", and the lore wording (a lore change needs his OK; propose the rows, do not write them into the lore unasked). Write his answers into the item and a short design under docs/ (the rules, what the opponent does with its own doctrine and against the player's, the checks, the balance gate).
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); the status stays in progress; no push.
End by sending the orchestrator/PM "DONE 51 design: <shas>; check: design read against the lore and docs/ai.md; open: <cards unanswered or none>" (or "BLOCKED 51: <why>"); if none is running, give the author that line in your closing message.
```

### 51b. A doctrine for each wing: build
Opus 5.5 · xhigh, reviewer xhigh. After 51a's cards. Never beside another `AI/Commander.cs` item (2, 3, 4, 8, 23b, 31a, 32b, 52) or a roster item.
```text
Backlog item 51 in /Users/sige/starforge, build stage: a doctrine for each wing. Read CLAUDE.md, docs/backlog.md (item 51 whole with the author's answers, its index row, "How to use"), the design the 51a session wrote, docs/lore/starforge-lore.md (the four wings) and the area notes for AI, World and Editor.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 51 Wing doctrines build: Opus xhigh, World rules + AI/Commander.cs + StrategySelector + menu, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: confirm 51's index status reads in progress and add this session's title.
Build to the design. A doctrine rides on the wing choice: a match that takes no choice (evaluation, benchmark, trials: Wings.TakesChoice) stays Blue against Red with no doctrine, so the baselines still compare. The opponent plays its own wing's doctrine and reads the player's, by the AI invariants (only what its side sees). The setup screen names each doctrine in the lore's words; the lore rows only as the author approved them.
Checks: a new trial for each doctrine's rule (the numbers the design names), Editor/MenuTrials.cs for the setup screen, python3 Tools/league.py taught the wing pairings, the four wings against each other (no wing ahead beyond the runs' spread), a Quick evaluation with the default wings (unchanged from before), then a Full as the gate (heavy run: on the orchestrator's GO, or while the author is away); reviewer at effort xhigh.
Work by the project's rules (lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 51 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 51: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 51: <why>"); if none is running, give the author that line in your closing message.
```

### 59. Campaign voices and narration (waits for the campaign's final text)
Opus 5.5 · high. Waits for the campaign's written text and for 55's generator.
```text
Backlog item 59 in /Users/sige/starforge: voice the whole campaign. Read CLAUDE.md, docs/backlog.md (item 59 whole, its index row, "How to use", item 55 and docs/campaign/) and the area notes for View and Tools.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 59 Campaign voices: Opus high, Tools/ generator + View playback, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 59's index status to in progress (<this session's title>, <date>).
First check that the final written text of the missions to voice exists (docs/campaign/campaign-scripts.md is samples, not final) and 55's generator is built; if not, report BLOCKED. Then a narrator voice of its own (not A, B or C) chosen by the author from samples on an AskUserQuestion card, and the briefings, narration, dispatches and the Mech's and officers' lines voiced by 55's path.
Checks: each clip's transcript matches its text (sound-judge), total size against item 55's table, python3 Tools/check_licences.py.
Work by the project's rules (licences, lore, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 59 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 59: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 59: <why>"); if none is running, give the author that line in your closing message.
```

## Audio (audit 1)

### 60. Audio code fixes from audit 1
Opus 5.5 · high. One at a time with the other `View/AudioDirector.cs` items (60, 61, 63, 64, 65).
```text
Backlog item 60 in /Users/sige/starforge: Audio code fixes from audit 1. Read CLAUDE.md (the licence section whole), docs/backlog.md (item 60 whole, its index row, "How to use", the "Audio (audit 1)" section head and the "Added 2026-12-15" lines), docs/audio-audit-1.md (the sections the item names) and the area notes for View (audio playback) and Tools (audio build, music measuring).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 60 Audio code fixes from audit 1: Opus high, View/AudioDirector + one line of World/GameWorld.Roster, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 60's index status to in progress (<this session's title>, <date>).
The audit is an UNVERIFIED read by a low-tier Gemini model: before acting on a finding, confirm it in the code (Grep, then read a range) or by a fresh measurement, and write into item 60 which findings held, which did not and why. Fix what holds of (a)-(g) in the item, without new assets. Keep AudioDirector free of new per-frame allocations (measure-performance skill for a GC check).
Checks: a numeric audio trial per fix (real voices in use with no hover, water or fire near; a playing cue's pitch after a hover; the drop roar's offset at 1x and 2x; no select cue on an empty selection; music state after the match ends); reviewer at default effort.
Work by the project's rules (licences, lore, verify-change, Definition of done; nothing can be listened to from the agent's side: measure); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 60 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 60: <shas>; check: <named check + number>; findings held <k of m>; open: <items or none>" (or "BLOCKED 60: <why>"); if none is running, give the author that line in your closing message.
```

### 61. UI sounds levelled, HUD clicks heard
Sonnet 5.5 · high. One at a time with the other `View/AudioDirector.cs` items (60, 61, 63, 64, 65).
```text
Backlog item 61 in /Users/sige/starforge: UI sounds levelled, HUD clicks heard. Read CLAUDE.md (the licence section whole), docs/backlog.md (item 61 whole, its index row, "How to use", the "Audio (audit 1)" section head and the "Added 2026-12-15" lines), docs/audio-audit-1.md (the sections the item names) and the area notes for View (audio playback) and Tools (audio build, music measuring).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 61 UI sounds levelled, HUD clicks heard: Sonnet high, Tools/make_audio.py + ui_* sounds + HUDController clicks, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 61's index status to in progress (<this session's title>, <date>).
The audit is an UNVERIFIED read by a low-tier Gemini model: before acting on a finding, confirm it in the code (Grep, then read a range) or by a fresh measurement, and write into item 61 which findings held, which did not and why. Level the ui_* cues and add quiet HUD clicks; write the spread target into the item before changing anything. After 60 if 60's InterfaceVolume fix is not in yet.
Checks: RMS and peak of every ui_* cue before and after, within the target; MenuTrials/UXTrials still passing; python3 Tools/check_licences.py if a sound changed source.
Work by the project's rules (licences, lore, verify-change, Definition of done; nothing can be listened to from the agent's side: measure); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 61 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 61: <shas>; check: <named check + number>; findings held <k of m>; open: <items or none>" (or "BLOCKED 61: <why>"); if none is running, give the author that line in your closing message.
```

### 62. Music loop seams, levels and the calm pool
Sonnet 5.5 · medium. One at a time with the other `View/AudioDirector.cs` items (60, 61, 63, 64, 65).
```text
Backlog item 62 in /Users/sige/starforge: Music loop seams, levels and the calm pool. Read CLAUDE.md (the licence section whole), docs/backlog.md (item 62 whole, its index row, "How to use", the "Audio (audit 1)" section head and the "Added 2026-12-15" lines), docs/audio-audit-1.md (the sections the item names) and the area notes for View (audio playback) and Tools (audio build, music measuring).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 62 Music loop seams, levels and the calm pool: Sonnet medium, Tools/make_audio.py + music assets, Editor short (Build step 4)" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 62's index status to in progress (<this session's title>, <date>).
The audit is an UNVERIFIED read by a low-tier Gemini model: before acting on a finding, confirm it in the code (Grep, then read a range) or by a fresh measurement, and write into item 62 which findings held, which did not and why. Re-measure every track first. Trim or re-encode the loop edges, level the quiet tracks, and propose replacements for the calm tracks that do not fit (new tracks through item 36, licence rules; ask the author by card before dropping a track). Menu music and night ducking only if 63 is not running.
Checks: /usr/bin/python3 Tools/measure_music.py on every changed track (edge silence, rms, peak) before and after; the Battlefield's music guids and rms values equal music.json; python3 Tools/check_licences.py.
Work by the project's rules (licences, lore, verify-change, Definition of done; nothing can be listened to from the agent's side: measure); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 62 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 62: <shas>; check: <named check + number>; findings held <k of m>; open: <items or none>" (or "BLOCKED 62: <why>"); if none is running, give the author that line in your closing message.
```

### 63. A mixer: buses, limiter, ducking, panning, zoom
Opus 5.5 · high. One at a time with the other `View/AudioDirector.cs` items (60, 61, 63, 64, 65).
```text
Backlog item 63 in /Users/sige/starforge: A mixer: buses, limiter, ducking, panning, zoom. Read CLAUDE.md (the licence section whole), docs/backlog.md (item 63 whole, its index row, "How to use", the "Audio (audit 1)" section head and the "Added 2026-12-15" lines), docs/audio-audit-1.md (the sections the item names) and the area notes for View (audio playback) and Tools (audio build, music measuring).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 63 A mixer: buses, limiter, ducking, panning, zoom: Opus high, View/AudioDirector + an AudioMixer asset + settings menu, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 63's index status to in progress (<this session's title>, <date>).
The audit is an UNVERIFIED read by a low-tier Gemini model: before acting on a finding, confirm it in the code (Grep, then read a range) or by a fresh measurement, and write into item 63 which findings held, which did not and why. Read the unity:audio-setup-mixers and unity:optimize-audio skills as reference (the queue rules win). The mixer asset must come from a generator or be committed with its .meta; the settings sliders go through MenuData/GameSettings.
Checks: peak at the listener in a large Mech fight under the limit (burst capture), a loop's pan with its source left and right, ducking depth under mechRadio and the bell, the audio CPU cost in the profiler before and after; reviewer at default effort.
Work by the project's rules (licences, lore, verify-change, Definition of done; nothing can be listened to from the agent's side: measure); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 63 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 63: <shas>; check: <named check + number>; findings held <k of m>; open: <items or none>" (or "BLOCKED 63: <why>"); if none is running, give the author that line in your closing message.
```

### 64. Missing sound cues and creature foley
Opus 5.5 · high. One at a time with the other `View/AudioDirector.cs` items (60, 61, 63, 64, 65).
```text
Backlog item 64 in /Users/sige/starforge: Missing sound cues and creature foley. Read CLAUDE.md (the licence section whole), docs/backlog.md (item 64 whole, its index row, "How to use", the "Audio (audit 1)" section head and the "Added 2026-12-15" lines), docs/audio-audit-1.md (the sections the item names) and the area notes for View (audio playback) and Tools (audio build, music measuring).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 64 Missing sound cues and creature foley: Opus high, View/AudioDirector + SceneAssembler SoundBank + new sounds + register, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 64's index status to in progress (<this session's title>, <date>).
The audit is an UNVERIFIED read by a low-tier Gemini model: before acting on a finding, confirm it in the code (Grep, then read a range) or by a fresh measurement, and write into item 64 which findings held, which did not and why. Third-party sounds first (CC0/CC-BY, registered in fetch_assets.py, THIRD-PARTY.md and the README in the same change); the lore skill before deciding what an event should sound like. The Pathfinder flare needs a GameWorld.Event (UnitView never writes the Unit).
Checks: a trial that raises each event once and counts one cue per event; centroid and under-120 Hz share of every new sound (Tools area notes); python3 Tools/check_licences.py; reviewer at default effort.
Work by the project's rules (licences, lore, verify-change, Definition of done; nothing can be listened to from the agent's side: measure); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 64 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 64: <shas>; check: <named check + number>; findings held <k of m>; open: <items or none>" (or "BLOCKED 64: <why>"); if none is running, give the author that line in your closing message.
```

### 65. Rain and night ambience
Sonnet 5.5 · high. One at a time with the other `View/AudioDirector.cs` items (60, 61, 63, 64, 65).
```text
Backlog item 65 in /Users/sige/starforge: Rain and night ambience. Read CLAUDE.md (the licence section whole), docs/backlog.md (item 65 whole, its index row, "How to use", the "Audio (audit 1)" section head and the "Added 2026-12-15" lines), docs/audio-audit-1.md (the sections the item names) and the area notes for View (audio playback) and Tools (audio build, music measuring).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 65 Rain and night ambience: Sonnet high, View/AudioDirector + a rain bed + night birds, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 65's index status to in progress (<this session's title>, <date>).
The audit is an UNVERIFIED read by a low-tier Gemini model: before acting on a finding, confirm it in the code (Grep, then read a range) or by a fresh measurement, and write into item 65 which findings held, which did not and why. Third-party sounds first (licence rules). The synthesised birds, wind, water and fire are item 56's, not this one's.
Checks: rain bed level against rain intensity in a trial, no day bird on a night map; python3 Tools/check_licences.py.
Work by the project's rules (licences, lore, verify-change, Definition of done; nothing can be listened to from the agent's side: measure); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 65 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 65: <shas>; check: <named check + number>; findings held <k of m>; open: <items or none>" (or "BLOCKED 65: <why>"); if none is running, give the author that line in your closing message.
```

### 56. Ambient sound and effects (Stable Audio Open small)
Opus 5.5 · medium. Needs the author's Hugging Face token (he stores it himself). 65 already leaves the synthesised birds, wind, water and fire beds to this item; impacts and steps overlap 64: take 64 first or settle who makes which sound.
```text
Backlog item 56 in /Users/sige/starforge: ambient beds and effects from Stable Audio Open small. Read CLAUDE.md, docs/backlog.md (item 56 whole, its index row, "How to use", items 64, 65 and 67) and the area notes for Tools (audio build, music measuring).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 56 Ambient beds: Opus medium, Tools/ audio generator, Editor no" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 56's index status to in progress (<this session's title>, <date>).
Ask the author by card first whether his token and the licence registration are in place; if not, report BLOCKED. Then the trial plan in the item: impacts, a walker's step, forge, moor wind, distant battle at seed 1000; judge by the audio notes' centroid and under-120 Hz share and the sound-judge skill; register each kept sound.
Checks: the kept sounds' numbers and the sound-judge verdicts, python3 Tools/check_licences.py (the licence recorded in THIRD-PARTY.md, the sounds listed as our own in check_licences.py's OWN), no output used to train another model.
Work by the project's rules (licences (the Stability AI Community License is outside the CC0/CC-BY rule: the author's explicit word first), verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 56 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 56: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 56: <why>"); if none is running, give the author that line in your closing message.
```

## Bugs, performance, platform, maintenance

### 38. WASD panning sometimes stops (windowed)
Opus 5.5 · medium. Never beside 28 or 9b. **A session was already on this on 2026-12-09** (uncommitted `View/RTSCamera.cs`, untracked `Editor/CameraKeyTrials.cs`): the PM checks its state before handing this out.
```text
Backlog item 38 in /Users/sige/starforge: WASD camera panning sometimes stops in a window. Read CLAUDE.md, docs/backlog.md (item 38 whole, its index row, "How to use", 38's lines in "Priorities, dependencies and merges") and the area notes for View (camera, input).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 38 WASD panning bug: Opus medium, View/RTSCamera.cs, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 38's index status to in progress (<this session's title>, <date>). If git status shows a peer's uncommitted RTSCamera.cs or Editor/CameraKeyTrials.cs, those are theirs: ask the PM who holds them before touching either.
Bug-fix shape: reproduce first, then fix, then the same check shows it gone. The lead, a guess not yet reproduced: RTSCamera.cs blocks WASD while Ctrl, Cmd or Alt reads as pressed, and a modifier may stay stuck after Cmd+Tab out of a windowed player. Check the focus-loss path (key state reset when the application loses and regains focus) on macOS and keep the fix platform-neutral for Windows.
Checks: a trial that feeds the stuck-modifier sequence and asserts panning answers again after focus returns (Editor/CameraKeyTrials.cs if it is in the tree by then), then one windowed, unraised, muted player check; report REPRODUCED / NOT REPRODUCED and FIXED AND VERIFIED / NOT VERIFIED; reviewer at default effort.
Work by the project's rules (verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 38 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 38: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 38: <why>"); if none is running, give the author that line in your closing message.
```

### 39. More fps without losing quality
Opus 5.5 · xhigh. Ongoing: one round a session. The one long-run holder while it runs.
```text
Backlog item 39 in /Users/sige/starforge, one round: More fps without losing picture quality. Read CLAUDE.md, docs/backlog.md (item 39 whole, its index row, "How to use", 39's lines in "Priorities, dependencies and merges"), docs/performance.md, docs/measurements.md, the area notes for Game (baselines, adaptive resolution), Shaders and View, and invoke the measure-performance skill before any number.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 39 fps round: Opus xhigh, profiling + player benchmarks, Editor yes, long foreground runs" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: add this session's title and the date to 39's status (it stays open (ongoing) between rounds).
The baselines were not re-taken on Unity 6000.6.12f1 (item 41, by the author's card): take them first, on the built player with -sfplay and -sfmute, seed 1000, pmset -g batt recorded, caffeinate running. Then profile, pick the largest frame-time cost that costs no picture quality, change one thing, and compare in alternating pairs (averages and the render scale). The bar is 35 fps; spare frames go into render scale. A change that lowers quality is not taken. Foreground fps runs wait until the author is away or the orchestrator gives GO; if unsure whether he is at the Mac, ask by card.
Checks: the benchmark pairs with their numbers, the shimmer burst if anything on screen changed, the gallery set diffed for unchanged quality; records go to docs/measurements.md, new targets to the Game area notes; reviewer at default effort (xhigh if World or AI code changed).
Work by the project's rules (verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md and docs/measurements.md with only your hunks); say in item 39's text what this round gained; no push.
End by sending the orchestrator/PM "DONE 39 round: <shas>; check: <fps before -> after, scale, preset>; open: <next candidates>" (or "BLOCKED 39: <why>"); if none is running, give the author that line in your closing message.
```

### 40a. Windows build: cross-build from this Mac
Sonnet 5.5 · high.
```text
Backlog item 40 in /Users/sige/starforge, first part: cross-build a Windows player from this Mac. Read CLAUDE.md, docs/backlog.md (item 40 whole, its index row, "How to use", 40's lines in "Priorities, dependencies and merges" including the author's card answer), docs/building.md and the area notes for Editor and Shaders.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 40 Windows cross-build: Sonnet high, Editor build menu + docs, Editor yes (player build)" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 40's index status to in progress (<this session's title>, <date>).
Decided: Windows ships too, Mono on both platforms; the author has a Windows PC to test on. Check that the Editor has Windows Build Support (Mono); if it is missing, ask the author by card (installing it is his step in Unity Hub). Add a build menu entry beside the macOS one, build the Windows player (git-ignored under Builds/), and list what is Mac-only in the runtime (grep for /usr/bin, UNITY_STANDALONE_OSX, Metal-only pragmas; shaders must compile for D3D11/12 and Vulkan). Write the author short test steps (what to copy, how to start it, the -sf flags to try, what to send back: the player log, the benchmark file, screenshots) into docs/building.md.
Checks: the build finishes with 0 errors, the shader compile log has no failed variants for D3D, and the macOS build still builds; say plainly that nothing was run on Windows.
Work by the project's rules (licences, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); 40 stays in progress with "cross-build done (<work sha>)" in its text; no push.
End by sending the orchestrator/PM "DONE 40 cross-build: <shas>; check: build 0 errors, <size>; open: the author tests on his PC" (or "BLOCKED 40: <why>"); if none is running, give the author that line in your closing message.
```

### 40b. Windows build: fixes from the author's test
Opus 5.5 · high. After the author has run 40a's build on his PC.
```text
Backlog item 40 in /Users/sige/starforge, second part: fix what the author's Windows test found. Read CLAUDE.md, docs/backlog.md (item 40 whole, its index row, "How to use"), docs/building.md, the author's test results (he gives the paths or pastes them) and the area notes for the areas the faults fall in.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 40 Windows fixes: Opus high, <areas from the test results>, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: confirm 40's index status reads in progress and add this session's title.
Fix each reported fault platform-neutrally (Mac-only calls behind a test flag or #if UNITY_STANDALONE_OSX; no Metal-only shader pragmas; no runtime code generation; paths and save folders through Unity's APIs). What cannot be checked from this Mac goes back to the author as a short re-test list on a card with a fresh build.
Checks: the macOS behaviour unchanged by the named check of each touched area, both players build with 0 errors, a Quick evaluation if World or AI code changed; reviewer at default effort (xhigh for AI or World).
Work by the project's rules (licences, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then, once the author's re-test passes, a follow-up commit setting 40 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 40 fixes: <shas>; check: <named check + number>; open: <re-test items or none>" (or "BLOCKED 40: <why>"); if none is running, give the author that line in your closing message.
```

### 41. Engine and tool upgrades
Done: no prompt (the Unity 7 part is parked; the baselines are taken in 39's first round).

### 49. Editor queue: the orchestrator/PM comes first
Opus 5.5 · high. Not while any session holds an Editor window or has jobs running.
```text
Backlog item 49 in /Users/sige/starforge: a priority line in the Editor queue for the orchestrator/PM session. Read CLAUDE.md, docs/backlog.md (item 49 whole, its index row, "How to use"), the editor-queue skill and the area notes for Tools (the queue and lock sections).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 49 Queue priority line: Opus high, Tools/queue.py + .claude/hooks/editor_lock.py, no Editor jobs but the queue must be empty" (pm-session skill) and start only after it says go and says the queue is idle. If none is listed, check python3 Tools/queue.py status and Art/Source/staged/SESSION_TABLE.md yourself, then go on.
First step: set 49's index status to in progress (<this session's title>, <date>).
By the author's card: a priority line at the front of the queue, never preempting (a running job always finishes; an orchestrator/PM job is the next one run); it is identified by a recorded session id, so only that session may submit with --prio and a peer's --prio is refused (the runner re-checks it, as it does every job file); the orchestrator can also cancel or hold a peer's job in an emergency. A bug here stalls every session: small steps, and the old behaviour for jobs without --prio stays byte for byte. If this session is refused an edit under .claude/ (side sessions have been), stop and tell the author; do not route it through another session.
Checks: python3 Tools/queue.py selftest (240 checks before; all pass after, about 3 min) plus new checks for priority order, refusal for a peer, no preemption, the emergency cancel and hold, and the lock hook still refusing direct editor.sh; reviewer at default effort. Update the editor-queue skill and the Tools notes in the same change.
Work by the project's rules (verify-change, Definition of done); ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 49 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 49: <shas>; check: selftest <n>/<n>; open: <items or none>" (or "BLOCKED 49: <why>"); if none is running, give the author that line in your closing message.
```

### 66. CI: a compile check on every push
Sonnet 5.5 · high. No Editor.
```text
Backlog item 66 in /Users/sige/starforge: a compile check in CI on every push. Read CLAUDE.md (the licence section and "Agents, skills and git"), docs/backlog.md (item 66 whole, its index row, "How to use"), docs/project-audit-gemini-1.md (finding 2.5), .github/workflows/licences.yml, Tools/offline_compile.py and the Tools area notes.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 66 CI compile check: Sonnet high, .github/workflows only, Editor no" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md yourself, then go on.
First step: set 66's index status to in progress (<this session's title>, <date>).
Feasibility first: read Unity's own pages on licences for CI (a Personal licence's terms) and GameCI's docs, and whether Unity's reference assemblies may be committed to a public repo; write what you found, with sources, into item 66. Put the choice to the author on an AskUserQuestion card (GameCI with his licence secret, another way, or drop). Build only on his answer; he adds any secret himself, and nothing secret goes into the repo.
Checks: on a branch the author agrees to push, a deliberate compile error fails the job and the clean tree passes; never push main unasked.
Work by the project's rules (Definition of done); ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then set 66 to done (<work sha>, <date>) or dropped (<reason>); no push without his word.
End by sending the orchestrator/PM "DONE 66: <shas>; check: <result>; open: <items or none>" (or "BLOCKED 66: <why>"); if none is running, give the author that line in your closing message.
```

### 67. Let Claude "listen": a sound-judging skill
Opus 5.5 · high. No Editor. Before 55 and 60-65.
```text
Backlog item 67 in /Users/sige/starforge: find a way for Claude to judge sounds beyond loudness and centroid, and pack it into a project skill. Read CLAUDE.md (the licence section whole), docs/backlog.md (item 67 whole, its index row, "How to use", items 55 and 60-65), docs/audio-audit-1.md, the gemini skill, the skill-creator skill and the Tools area notes (audio build, music measuring).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 67 Sound-judging skill: Opus high, Tools + .claude/skills, Editor no" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md yourself, then go on.
First step: set 67's index status to in progress (<this session's title>, <date>).
Try each starting point in item 67 on about 20 of our own clips whose content is known (blind: the method does not see the file name), and score it. Check the licence and terms of every tool and model before installing it (ask the author by card before a large download or anything needing his account); run locally where possible; send nothing outside but our own sounds. Keep only what beats the current numbers, write a skill that says which method answers which question (is this the sound I meant, does this voice line say its text, is this loop seamless, does this track feel calm), and put its hit rates into item 67. Scripts go under Tools/, outputs outside Assets/.
Checks: the blind hit rates per method; the skill's own example run on one sound from item 64 and one voice line from 55's PoC.
Work by the project's rules (licences, Definition of done); ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then set 67 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 67: <shas>; check: hit rates <per method>; open: <items or none>" (or "BLOCKED 67: <why>"); if none is running, give the author that line in your closing message.
```

### 69. Unity 6.7: shader variants, the player's look, baselines
Sonnet 5.5 · high. Editor yes (Build step 5), player runs; the Full and fps pair only while the author is away.
```text
Backlog item 69 in /Users/sige/starforge: settle the project on Unity 6.7. Read CLAUDE.md, docs/backlog.md (item 69 whole, its index row, "How to use"), the measure-performance and verify-change skills, and the area notes of Scripts/Game, Shaders and Editor.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 69 Unity 6.7 settle-in: Sonnet high, Build step 5 + player runs, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md yourself, then go on.
First step: confirm the graphics session's 6.7 fix is committed (RenderSetup writes the SSAO volume override, the emissive materials use RealtimeDirectEmission, Build step 2 re-run); if not, report BLOCKED. Then set 69's index status to in progress (<this session's title>, <date>).
Play a match in the Editor, then Build step 5; build the release player (StarForge/Build macOS Player: hardened runtime) and check codesign --verify --deep --strict and a -sfbench 20 -sfmute start on a copy; -sfshot pairs on the player (creature close up, base with AO on and off from Settings): the AO-off shot must differ and the glands must glow. Then, only while the author is away: one -sfbench 420 -sfplay pair (seed 1000, pmset -g batt, caffeinate) and one Full; read the adaptive-resolution miss share against the Game notes' 44-44.5%.
Checks: the shot differences in numbers, fps and render scale per run, the Full's per-opponent line; write the records into docs/measurements.md and the "engine is" line of Scripts/Game/CLAUDE.md.
Work by the project's rules (verify-change, Definition of done); ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then set 69 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 69: <shas>; check: <shots, fps, Full>; open: <items or none>" (or "BLOCKED 69: <why>"); if none is running, give the author that line in your closing message.
```

### 70. Unity 6.7 rendering options: MetalFX Spatial, GTAO, AgX
Opus 5.5 · high. Editor yes, player runs (fps pairs while the author is away). After 69; never beside 71.
```text
Backlog item 70 in /Users/sige/starforge: A/B three Unity 6.7 rendering options against today's. Read CLAUDE.md (the shader and Windows rules), docs/backlog.md (item 70 whole, its index row, "How to use"), the measure-performance skill, and the area notes of Editor, Shaders, View and Scripts/Game (Adaptive resolution, sharpness).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 70 Unity 6.7 rendering options: Opus high, RenderSetup + QualityController + volume profiles, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md yourself, then go on.
First step: set 70's index status to in progress (<this session's title>, <date>).
Each option behind a test flag first (no default changes): MetalFX Spatial first in the upscaler priority list with FSR 1 second (the MetalFX built-in package; Windows must still get FSR 1); GTAO as the AO volume override's mode (price its depth-normals prepass); AgX in place of ACES. No temporal upscaler (no motion vectors here). Per option: a gallery at a held scale against today's, the sharpness metric where it applies, an fps pair at the same scale.
Checks: those numbers per option; put each look to the author on an AskUserQuestion card with the gallery paths; change a default only on his answer.
Work by the project's rules (verify-change, Definition of done); ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then set 70 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 70: <shas>; check: <per option>; open: <items or none>" (or "BLOCKED 70: <why>"); if none is running, give the author that line in your closing message.
```

### 71. Real-time bounce light (Surface Cache GI)
Opus 5.5 · high. Editor yes, player runs. Never beside 70.
```text
Backlog item 71 in /Users/sige/starforge: find out whether Unity 6.7's Surface Cache GI is worth it here. Read CLAUDE.md, docs/backlog.md (item 71 whole, its index row, "How to use"), the measure-performance skill, and the area notes of Editor, Shaders and View (night lights, fire).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 71 Surface Cache GI feasibility: Opus high, renderer copy + Graphics settings, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md yourself, then go on.
First step: set 71's index status to in progress (<this session's title>, <date>).
Read Unity's 6.7 pages on Surface Cache GI and write its requirements into item 71. Try it behind a test flag on a copy of the renderer (Default Mesh Buffer Target Raw, the renderer feature, the volume override, no static batching): a forced night with fires and base lights, memory (peak RSS) and an fps pair against today's, a night gallery for the author.
Checks: memory and fps numbers, the galleries; the author's AskUserQuestion card decides keep or drop. Dropped: write why into item 71 with the numbers.
Work by the project's rules (verify-change, Definition of done); ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then set 71 to done (<work sha>, <date>) or dropped (<reason>); no push.
End by sending the orchestrator/PM "DONE 71: <shas>; check: <memory, fps>; open: <items or none>" (or "BLOCKED 71: <why>"); if none is running, give the author that line in your closing message.
```

### 72. Unity 7 readiness: CoreCLR
Opus 5.5 · high. Read-only scan first (no Editor beyond Project Auditor); then one experimental player build.
```text
Backlog item 72 in /Users/sige/starforge: how ready is the project for Unity 7's CoreCLR. Read CLAUDE.md (the Windows/IL2CPP rule, statics), docs/backlog.md (items 72 and 41, their index rows, "How to use"), and the area notes of Editor (ReloadHold, AgentInbox) and Scripts/Game (the headless eval player).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 72 Unity 7 readiness: Opus high, read-only scan then an eval-player build, Editor for Project Auditor only" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md yourself, then go on.
First step: set 72's index status to in progress (<this session's title>, <date>).
Run Project Auditor's "Migrate to CoreCLR" analysis (6.7) and group what it flags by area; check the known risks (statics surviving play, reflection in AgentInbox and trials). Then build an experimental CoreCLR copy of the eval player (never the user's build, never the project's default backend) and run player Quicks and one fps pair against Mono.
Checks: the auditor's counts by area, Quick results per opponent against Mono's, fps at the same scale. Fix nothing that changes behaviour without the author's card; write the plan for Unity 7 into item 72.
Work by the project's rules (Definition of done); ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then set 72 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 72: <shas>; check: <auditor counts, Quick, fps>; open: <items or none>" (or "BLOCKED 72: <why>"); if none is running, give the author that line in your closing message.
```

### 77. Statics marked for CoreCLR (Unity 7 step 1)
Opus 5.5 · high. About 50 files in every area: one session, no peer writing code in the same files.
```text
Backlog item 77 in /Users/sige/starforge: mark the 311 static members Project Auditor flags (UAL0010/UAL0013). Read CLAUDE.md, docs/backlog.md (item 77 whole, its index row, "How to use", item 72 and docs/measurements.md > Game: CoreCLR eval player) and the area notes of every area you touch, and Editor.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 77 Statics marks: Opus high, [AutoStaticsCleanup] marks in all areas, Editor yes" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set 77's index status to in progress (<this session's title>, <date>).
Take the nowarn line out of Assets/csc.rsp (staged .cs and the file as the queue allows), then per type mark [NoAutoStaticsCleanup] on caches and on what a SubsystemRegistration resetter already clears, and [AutoStaticsCleanup] only where the hand reset can then go (type and containers partial); removing the csc.rsp line makes the compile list ~121 types / 519 members, Editor scripts included. A change in AI or World files gets the reviewer at effort xhigh; reset the never-reset ones 72 names (FXDirector.ForceRain/ForceShower first). Behaviour must not change; the MatchSettings statics that survive by design stay. Delete csc.rsp when nothing is left in it.
Checks: the auditor's UAL count 0 (rerun as 72 did, manifest restored); BugTrials.Statics clean after a trial; player Quicks within the spread of Mono's.
Work by the project's rules (Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 77 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 77: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 77: <why>"); if none is running, give the author that line in your closing message.
```

## Audits and research

### 42. Full project audit (delta)
Opus 5.5 · high. Read-only; no Editor.
```text
Backlog item 42 in /Users/sige/starforge: a read-only audit of what changed since the 2026-12-08 audit. Read CLAUDE.md, docs/backlog.md (item 42 whole, its index row, "How to use", 42's lines in "Priorities, dependencies and merges") and the findings of the 2026-12-08 audit (session "Game audit and improvement proposals": ask the PM or the author where its report is).
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 42 Delta audit: Opus high, read-only, Editor no" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md yourself, then go on.
First step: set 42's index status to in progress (<this session's title>, <date>).
Edit no code. Take the commits since 2026-12-08 (git log) and audit that delta: the AI invariants, UnitView never writing to the Unit, rules against docs/gameplay.md and the README, area notes against the code they describe, licences (python3 Tools/check_licences.py --offline, then the full run), dead code, statics a trial could leave, platform-neutral runtime code. Use the scout agent for areas with 1k+ line files. Each finding gets file:line, a severity and a proposed owner; say which earlier findings are still open.
Output: a short report under docs/ or as the closing message (ask the author by card which), and each finding that is real work added at the end of docs/backlog.md with the next free number, an index row, a model column and a prompt in docs/backlog-prompts.md.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 42 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 42: <shas>; check: <n> commits audited, <n> findings, check_licences <result>; open: <new item numbers>" (or "BLOCKED 42: <why>"); if none is running, give the author that line in your closing message.
```

### 43a. RTS reviews: the reads
Sonnet 5.5 · medium, ultracode (a read-only sweep that splits into independent parts). No Editor.
```text
Backlog item 43 in /Users/sige/starforge, first part: read about fifty reviews of RTS games. Read CLAUDE.md, docs/backlog.md (item 43 whole, its index row, "How to use", 43's lines in "Priorities, dependencies and merges") and README.md for what Quenchstone is.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 43 RTS review reads: Sonnet medium ultracode, web reads + one notes file, Editor no" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md yourself, then go on.
First step: set 43's index status to in progress (<this session's title>, <date>).
Read about fifty reviews, players' and critics', across old and new RTS games, well-loved and disliked, with single-player and AI-opponent games weighted up (Quenchstone has no multiplayer). For each: the game, the source URL, what is praised, what is hated, in your own words; no long quotes (at most a short phrase, attributed). Small search errands may go to the gemini skill. Send nothing about this project or its author to any outside service. Write the notes to one file outside Assets/ (name its path in DONE); they are working material for 43b, not a deliverable.
Commit only your files if the notes are to be kept (ask the PM; default: not committed, left under Art/Source/staged/); the status stays in progress; no push.
End by sending the orchestrator/PM "DONE 43 reads: <n> reviews, notes at <path>; open: synthesis (43b)" (or "BLOCKED 43: <why>"); if none is running, give the author that line in your closing message.
```

### 43b. RTS reviews: synthesis and audit of the game
Opus 5.5 · high. No Editor.
```text
Backlog item 43 in /Users/sige/starforge, second part: turn the review notes into an audit of Quenchstone. Read CLAUDE.md, docs/backlog.md (whole: this part adds items), the notes file the 43a session left (the PM gives its path), README.md and docs/gameplay.md, docs/ai.md, docs/mechs.md.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 43 RTS review synthesis: Opus high, docs only, Editor no" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md yourself, then go on.
First step: confirm 43's index status reads in progress and add this session's title.
Distil what players praise and hate into one list, then audit the game against it from the docs (use the scout agent where the docs do not answer): what Quenchstone already does well, what it does badly, what it lacks. Check each proposal against the backlog first (many are there) and against the author's settled calls (do not re-propose what the memory or the backlog marks decided). Output: a report under docs/ and new backlog items at the end of docs/backlog.md, each with the next free number, an index row, a model column and a prompt in docs/backlog-prompts.md. The report feeds 45 and 46.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 43 to done (<work sha>, <date>); clean up the notes file if nothing reads it again; no push.
End by sending the orchestrator/PM "DONE 43: <shas>; check: <n> findings, <n> new items; open: <new item numbers>" (or "BLOCKED 43: <why>"); if none is running, give the author that line in your closing message.
```

### 44. GDPR and EU cookie law check
Sonnet 5.5 · high. No Editor.
```text
Backlog item 44 in /Users/sige/starforge: a GDPR and ePrivacy (cookie law) check. Read CLAUDE.md, docs/backlog.md (item 44 whole, its index row, "How to use", 44's lines in "Priorities, dependencies and merges"), SECURITY.md and docs/store-draft.md.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 44 GDPR check: Sonnet high, read-only + one note, Editor no" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md yourself, then go on.
First step: set 44's index status to in progress (<this session's title>, <date>).
Establish facts first: what the game stores (saves, the service record, the AI's memory of the player, the Season, settings, logs, and where), and whether anything is sent over the network (grep the runtime code and Packages/manifest.json for web requests, analytics, crash reporting, Unity services; say what Unity itself may send from a player build). Then the pages: the GitHub repo and the planned itch.io page (item 45). Read the current official texts and guidance rather than answer from memory, and cite them. Write a short note under docs/ (what is stored, what is sent, what applies, the gaps, a proposed privacy line for the store page and the README) and fix small gaps; a gap that is real work becomes a backlog item. Say plainly that this is a technical check, not legal advice.
Checks: the grep results listed in the note with file:line; a player run's network use only if the PM gives a slot for it.
Work by the project's rules (verify-change, Definition of done); ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 44 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 44: <shas>; check: network calls found <n>, stored data <list>; open: <items or none>" (or "BLOCKED 44: <why>"); if none is running, give the author that line in your closing message.
```

## Release and process

### 45. A normal game, not an experiment, with the marketing plan (46)
Opus 5.5 · high (the plan part is medium work). Never beside 31a/31b menu work, 35 or 48 if the menus change.
```text
Backlog items 45 and 46 in /Users/sige/starforge, one session: put the game on a product footing (45), then write the low-cost marketing plan (46). Read CLAUDE.md, docs/backlog.md (both items whole, their index rows, "How to use", their lines in "Priorities, dependencies and merges" including the author's card answers), README.md, docs/store-draft.md, docs/building.md, SECURITY.md, and the reports of items 43 and 44 if they exist.
Report yourself first: ListAgents; if an orchestrator/PM session is listed, send it "START 45+46 Product footing and marketing plan: Opus high, build settings + docs + README, Editor yes (player build)" (pm-session skill) and start only after it says go. If none is listed, check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list yourself, then go on.
First step: set both index statuses to in progress (<this session's title>, <date>).
Decided by the author: an itch.io page, version 0.x. 45: a version number shown in the game and a changelog; a release build configuration without the -sf test flags (the test builds keep them) and with the cheat as the author's scope note says; a downloadable build; the store page text from docs/store-draft.md; README and repo description wording that presents a game. Every third-party credit stays (check_licences.py). Creating the itch.io account or page, uploading and anything public is the author's own step: prepare the files and the text, and give him the steps. 46: a plan only (where to post, what to show, a calendar); nothing is posted without his OK. Outward-facing wording follows the lore's writing rules.
Checks: the release build starts and ignores each -sf flag (a muted, unraised player run), the test build still honours them, python3 Tools/check_licences.py, the version string read back from the build; reviewer at default effort.
Work by the project's rules (licences, lore, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 45 and 46 to done (<work sha>, <date>); no push.
End by sending the orchestrator/PM "DONE 45+46: <shas>; check: <named check + number>; open: the author's steps on itch.io, <other items or none>" (or "BLOCKED <n>: <why>"); if none is running, give the author that line in your closing message.
```

### 46. Guerrilla marketing plan
No own session: the last part of [45](#45-a-normal-game-not-an-experiment-with-the-marketing-plan-46).

### 47. Project-manager session and backlog workflow
Done: no prompt.

### 68. Faster evaluations, same results
Opus 5.5 · high. Editor: yes (parity Full). Heavy run: one Editor Full + one or two player Fulls, only while the author is away.
```
Implement backlog item 68 (docs/backlog.md › "68. Faster evaluations, same results"): read it whole first,
then CLAUDE.md, Tools/CLAUDE.md, and the editor-queue, measure-performance, verify-change and checkpoint
skills. Set 68's index row to "in progress" when you start. Report START, then DONE or BLOCKED with SHAs,
to the orchestrator session ("StarForge session orchestrator"), never to peers.
Scope is the item's safe set only: (1) player Quicks become the default in the skills and Tools/CLAUDE.md;
(2) a parity check of player Fulls against one Editor Full (wins per opponent, lengths in the spread),
and Fulls move to the player only if it passes; (3) an automatic pre-flight before heavy runs (No Throttling,
screen unlocked, keep-awake held, app in front) that refuses or fixes and prints itself.
Caps, the pinned step, seeds and game counts stay; fps benchmarks are untouched.
Other sessions share the Editor and Tools/queue.py: change queue.py so running and queued jobs keep
working (selftest it), and drive the Editor only through the queue. The parity Fulls are heavy runs: hold
them until the author is away (SESSION_TABLE.md's USER line) or he says yes by card; until then build and
test everything else. Questions only by AskUserQuestion card. Commit with /checkpoint; no push.
Close with the Definition of done (tested with numbers: Quick and Full wall time before/after, pre-flight
refusing a throttled Editor; reviewed by `reviewer`; committed; questions answered; temp files cleaned).
```

### 73. Per-frame garbage in a Mech fight
Sonnet 5.5 · high. Editor: yes (profiler in play). Heavy run: no.
```
Implement backlog item 73 (docs/backlog.md › "73. Per-frame garbage in a Mech fight"): read it, then CLAUDE.md,
Scripts/World/CLAUDE.md, and the measure-performance, verify-change, editor-queue and checkpoint skills.
Set 73's index row to "in progress" when you start. If an orchestrator/PM session is running (ListAgents:
"StarForge session orchestrator"), report START, then DONE or BLOCKED with SHAs, to it, never to peers;
if none runs, report to the author in your closing message.
Measure first (GC.Alloc call stacks in a Mech fight), fix GameWorld.CrushBoulders and HUDController.UpdateMechStrip
without changing behaviour, measure again. .cs changes go staged through the queue. Questions only by
AskUserQuestion card. Commit with /checkpoint; no push. Close with the Definition of done (numbers before/after,
MathChecks, a player Quick, reviewer at xhigh, committed, temp files cleaned).
```

### 76. Audio re-check with the sound-judge skill
Sonnet 5.5 · high. No Editor.
```text
Backlog item 76 in /Users/sige/starforge: re-check all our audio with the sound-judge skill. Read CLAUDE.md, docs/backlog.md (item 76 whole, items 60-65 and 67), docs/audio-audit-1.md, the sound-judge skill and the Tools area notes (audio build, music measuring).
Report START to the orchestrator if one runs (ListAgents: "StarForge session orchestrator"), then DONE or BLOCKED with SHAs; if none runs, report to the author in your closing message.
First step: set 76's index status to in progress (<this session's title>, <date>).
Judge every clip in Assets/StarForge/Audio by the skill's methods (is it the sound its name and use say, loop seams, calm pool, UI cues heard); then re-mark each finding of items 60-65 confirmed, changed or wrong, in those items. Report only: change no sound and no code.
Mind RAM (8 GB, other sessions): one model at a time. Questions: by card if this session has Remote Control on, else through the orchestrator.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then set 76 to done (<work sha>, <date>); no push.
End by sending the orchestrator "DONE 76: <shas>; check: <clips judged, findings re-marked>; open: <items or none>".
```

### 78. No Mech that looks like it has a human head
Opus 5.5 · high. Editor yes (Build step 2, a look check), Blender headless.
```text
Backlog item 78 in /Users/sige/starforge: no Mech model may read as having a human head. Read CLAUDE.md, docs/backlog.md (item 78 whole, its index row, "How to use"), the blender-scripting and lore skills, and the area notes of Tools/blender, World/Mech and View.
Report START to the orchestrator if one runs (ListAgents: "Starforge orchestrator session"), then DONE or BLOCKED with SHAs; if none runs, report to the author.
First step: set 78's index status to in progress (<this session's title>, <date>).
Render the Mech kit (all frames with their crown mounts and modules) from several sides and at play zoom, and ask the author by AskUserQuestion card, with the picture paths, which part reads as a head. Reshape only that, keep mounts and the order's look; check_parts against HEAD's builders, export only what changed, Build step 2, then the new pictures on a card for his yes.
Work by the project's rules (verify-change, Definition of done). Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then set 78 to done (<work sha>, <date>); no push.
End by sending the orchestrator "DONE 78: <shas>; check: <author's card, trials, triangles>; open: <items or none>".
```

### 79. Reuse the defence study game's third-person parts
Opus 5.5 · high. Step 1 read-only (no Editor); build after the author's card.
```text
Backlog item 79 in /Users/sige/starforge: harvest the defence study game (/Users/sige/vedes-jatek) for a third-person view. Read CLAUDE.md, docs/backlog.md (items 79, 28, 29, 31 phase 2, their index rows, "How to use"), the lore skill, and the area notes of View, World and AI.
Report START to the orchestrator if one runs (ListAgents: "Starforge orchestrator session"), then DONE or BLOCKED with SHAs; if none runs, report to the author.
First step: set 79's index status to in progress (<this session's title>, <date>).
Step 1: read docs/third-person-from-study-game.md first (the study game itself will be gone); then, read-only: list every reusable part (controller, camera, aiming, input, animation hookup, hits/ragdoll glue) with paths, what it does and what it needs here under StarForge's rules. Then build the author's call (item 79): 28's beta third-person view and 29's walking cutscene, shooting only where it fits in the cutscene (e.g. the Mauler), maybe no enemy, no TPS game mode; the study game's shooting was judged bad by the author (2026-12-18): take only its walking and camera parts; the study game's own code under MIT with a source line, third-party only if check_licences passes.
Work by the project's rules (verify-change, Definition of done). Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then set 79's status; no push.
End by sending the orchestrator "DONE 79: <shas>; check: <...>; open: <items or none>".
```

### 80. A mechanical check of the AI invariants
Opus 5.5 · high. Editor no (offline compile only).
```text
Backlog item 80 in /Users/sige/starforge: a check that fails when code breaks the AI invariants (enemy units only through GameWorld.Sees, ground only through Visible/VisibleCell, every order through the public GameWorld.Cmd* paid from ActionBudget; MechBrain exempt). Read CLAUDE.md, docs/backlog.md (item 80 whole, its index row, "How to use"), and the area notes of AI, World and Tools.
Report START to the orchestrator if one runs (ListAgents: "Starforge orchestrator session"), then DONE or BLOCKED with SHAs; if none runs, report to the author.
First step: set 80's index status to in progress (<this session's title>, <date>).
List what the current tree does that the check would flag (scout for the reading), sort each into a real leak or an allowed case with its reason, and put any you cannot sort, and every real leak, to the author by AskUserQuestion card. Build the check the way item 80 weighs (an analyzer passed by Tools/offline_compile.py, or a script); its control is a planted break in a staged copy, which must fail. Game code unchanged. If Tools/offline_compile.py or queue.py changes, run python3 Tools/queue.py selftest.
Work by the project's rules (verify-change, Definition of done). Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then set 80 to done (<work sha>, <date>); no push.
End by sending the orchestrator "DONE 80: <shas>; check: <flagged on the tree, control result, selftest>; open: <items or none>".
```

