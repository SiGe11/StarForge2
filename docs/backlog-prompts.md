# Backlog session prompts (samples)

One sample prompt per **session** of [backlog.md](backlog.md), written 2026-12-09. They are
samples: the session the author asks (the `pm-session` skill; no orchestrator since 2026-12-20) brings a prompt up to
date when it hands the item out, and the author pastes it into a new Code session in
`/Users/sige/starforge` with the model and effort named above it. The shape and what makes a good
prompt: the `backlog` skill, section 3; `python3 Tools/backlog.py show N` prints an item's entry.

- **Cut per session, not per number** (the author's card, 2026-12-09): items the audit merges
  share one prompt (8+13, 19+20+16, 7+12+22, 9+10, 31 phase 1 + 11, 31 phase 2 + 30);
  a merged item's entry points to its host. Staged items have one prompt per stage (a, b, c).
  Parked items (33, 34, 37) have a prompt marked parked. A done item keeps its heading over `Done (<sha>): no prompt.` (the index decides).
- **Every prompt uses the project skills** (the author's word, 2026-12-10): `blender-scripting` for any bpy
  code (Blender runs take `--python-exit-code 1` before `--python`), `measure-performance` for fps,
  bursts, evaluations and GC allocation (a "no new allocation" claim is measured), `verify-change`,
  `editor-queue`, `checkpoint`; whoever hands it out adds the ones an item needs to its prompt.
- **Every session reports itself** (no orchestrator since 2026-12-20): it checks the table itself,
  sets its index row and SESSION_TABLE.md line at start and end, and closes its message with DONE
  (or BLOCKED) for the author.
- **Every live prompt has a `Relations:` line** above its block (needs, never beside, before; by stage): the
  `backlog` skill, section 5.
- **Before handing one out, check:** the item's index row (status, model column), new
  card answers in the backlog's audit section, the "Never in parallel" list against what runs,
  and the tree (`git status` for a peer's uncommitted files in the item's area). Status lives
  only in the backlog's index, never here.
- **A `Goal:` line** (83, 81, 62, 61 so far) is another way to start the session: paste it from `/goal` on, as the whole first
  message, instead of the block (it tells the session to read the block). When an item gets one: the `backlog` skill, section 3.
- Placeholders the session fills: `<this session's title>`, `<date>`, `<work sha>`.
- A new backlog item gets its prompt here in the same change (next free number, same shape).

## Session map

| Session | Items | Model · effort | Editor | Heavy run |
|---|---|---|---|---|
| 2 | Heavy bomber | Opus 5.5 · xhigh | yes | Full eval |
| 3 | Light tank | Opus 5.5 · high | yes | Full eval |
| 4 | Engineer | Opus 5.5 · xhigh | yes | Full eval |
| 5a / 5b | Field works: design / build | Opus 5.5 · max (was Fable) / Opus 5.5 · xhigh | no / yes | 5b: Full eval |
| 6 | Hover units over deep water | Opus 5.5 · xhigh | yes | Full eval |
| 7 | Morale round: 7 + 12 + 22 | Opus 5.5 · high, reviewer xhigh | yes | Full eval |
| 8 | Mech-Hunters: 8 + 13 | Opus 5.5 · xhigh (8 alone: Sonnet 5.5 · high) | yes | Full eval |
| 9a / 9b / 9c | Mech mode: design / build / parts (10) | Opus 5.5 · max (was Fable) / Opus 5.5 · xhigh / Opus 5.5 · high | no / yes / yes | 9b: Full eval |
| 14 | Mech spots through smoke (part b) | Opus 5.5 · high | yes | Quick eval |
| 15 | Visible damage | Opus 5.5 · high | yes | fps pair |
| 17 | Air dogfights | Opus 5.5 · high, reviewer xhigh | yes | Full eval |
| 21 | Field hospital off the paths | Opus 5.5 · high | yes | Quick eval |
| 23a / 23b | Walls and AI base layout: design / build | Opus 5.5 · max (was Fable) / Opus 5.5 · xhigh | no / yes | 23b: Full eval |
| 24 | Natural cover and ruins | Opus 5.5 · xhigh | yes | baselines after |
| 25 | Animation round: 25 + 26 | Opus 5.5 · high | yes | fps pair |
| 27 | Trees | Opus 5.5 · high | yes | fps pair, baselines after |
| 31a / 31b / 31c | Campaign: foundations + 11 / slice + 30 / levels | Opus 5.5 · xhigh / high / high | yes | 31a: Full eval |
| 32a / 32b | General alliances, 2 v 2: sweep and design / build | Opus 5.5 · ultracode sweep, then max (was Fable) / Opus 5.5 · xhigh | no / yes | 32b: Full eval, baselines after |
| 33 | Multiplayer feasibility note (parked) | Opus 5.5 · ultracode re-check, then max (was Fable) | no | none |
| 34 | Research design card (parked) | Opus 5.5 · max (was Fable) | no | none |
| 35 | Books readable in the game | Sonnet 5.5 · high | yes | none |
| 36 | More music | Sonnet 5.5 · medium | short | none |
| 37 | Own music experiment (parked) | Opus 5.5 · medium | no | none |
| 39 | More fps | Opus 5.5 · xhigh | yes | benchmarks |
| 40a / 40b | Windows: cross-build / fixes | Sonnet 5.5 · high / Opus 5.5 · high | yes | player build |
| 42 | Delta audit | Opus 5.5 · ultracode | no | none |
| 43a / 43b | RTS reviews: reads / synthesis | Sonnet 5.5 · medium, ultracode / Opus 5.5 · high | no | none |
| 44 | GDPR and cookie law check | Sonnet 5.5 · high | no | none |
| 45 | Product footing | Opus 5.5 · high | yes | release build |
| 46 | Guerrilla marketing plan | Opus 5.5 · medium | no | none |
| 48 | Tooltips and learn-to-play hints | Opus 5.5 · high | yes | none |
| 53 | AI building rings, home defence reach | Opus 5.5 · high, reviewer xhigh | yes | Macro x5, Quick |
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
| 81 | Commander ore as last seen | Opus 5.5 · xhigh, reviewer xhigh | yes (queue) | Quick eval |
| 83 | Harden `Tools/fps_batch.py` (created by Gemini Helium) | Sonnet 5.5 · medium | no | none |
| 85 | Less smoke, unlocked at the Armory, and playable inside it | Opus 5.5 · xhigh, reviewer xhigh | yes | Full eval |
| 86 | Artillery | Opus 5.5 · xhigh | yes | Full eval |
| 87a / 87b | Physics realism: audit, then the picks | Opus 5.5 · high | yes | 87b: fps pair |
| 88 | Squads sometimes do something clever | Opus 5.5 · xhigh, reviewer xhigh | yes | Full eval |
| 89 | A disrespected knight may leave the field | Opus 5.5 · high, reviewer xhigh | yes | Quick eval |
| 90 | Flight spreads: those who run embolden others | Opus 5.5 · high, reviewer xhigh | yes | Full eval |
| 91 | Falling trees hurt | Opus 5.5 · high, reviewer xhigh | yes | Quick eval |
| 92 | The lampwarden's rite for the dead | Opus 5.5 · high | yes | none |
| 93 | The Mauler's front: the old shape, enhanced | Opus 5.5 · high | yes | none |
| 94 | A lore name for "WING ACROSS" | Sonnet 5.5 · high | yes | none |
| 95 | Nano Banana 3 compared, a few textures made again | Sonnet 5.5 · high | yes | none |
| 96a / 96b | Prologue on Matins: a walk, a drive, a lumen service | Opus 5.5 · max (design) / Opus 5.5 · high (build) | no / yes | 96b: fps pair |
| 97 | A licence that lets only us sell it | Opus 5.5 · high | no | none |
| 98 | Signed downloads and installers, macOS and Windows | Opus 5.5 · high | yes | release build |
| 99 | Final licence and legal review before release | Opus 5.5 · xhigh | yes | release build |
| 102 | Does "look before you make" pay? Re-check | Sonnet 5.5 · medium | no | none |

---

## Units

### 1. Drones
Done: no prompt.

### 2. Heavy bomber
Opus 5.5 · xhigh, reviewer xhigh. May share one roster round with 3 and 4 (one Build 2-4, one Full eval).

Relations: needs none; never beside 3, 4, 5b, 8, 10, 11, 17, 23b, 31a, 32b, 34, 53, 81, 85, 86, 88 (roster and `AI/Commander.cs` items); before none.
```text
Backlog item 2 in /Users/sige/starforge: Heavy bomber. Read item 2 with python3 Tools/backlog.py show 2 and the area notes for World, World/Mech (balance), AI, View and Editor.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 2, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 2's index status to in progress (<this session's title>, <date>).
Scope: a slow, tough plane that flies bombing runs like the Swift's firing runs and never hovers; strong against structures and massed units, helpless against interceptors and flak; built at the Airfield. Have the scout agent list every touch point of a new unit first. A third-party model (licence checked and recorded) before a home-made one; a lore-fit check, and a card only if the lore would change. Bombs burst on the ground, so the friendly-fire rules apply to them. The standing rule holds: the Commander builds and answers it, the Mech's AI weighs it, wreck, blast and sound ship with it.
Checks: Editor/RosterTrials.cs and FriendFireTrials.cs, TacticalAirTrials.cs for the run, BugTrials.Cards for the build card, Build steps 2-4, a Quick evaluation, then a Full as the gate (a heavy run: only while the author says he is away, or when he starts it); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 2 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 2: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 2: <why>").
```

### 3. Light tank
Opus 5.5 · high, reviewer xhigh.

Relations: needs none; never beside 2, 4, 5b, 8, 10, 11, 23b, 31a, 32b, 34, 53, 81, 85, 86, 88 (roster and `AI/Commander.cs` items); before none.
```text
Backlog item 3 in /Users/sige/starforge: Light tank. Read item 3 with python3 Tools/backlog.py show 3 and the area notes for World, World/Mech (balance), AI, View, Editor and Tools/blender.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 3, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 3's index status to in progress (<this session's title>, <date>).
Scope: a fast, lightly armoured tank between the Skimmer and the Mauler: a raider and flanker that beats infantry in the open and loses to Lancers and Rocketeers. Have the scout agent list every touch point of a new unit first. A third-party model (licence checked, recorded in fetch_assets.py, THIRD-PARTY.md and the README) before a home-made one; a lore-fit check for the name. The Commander picks and answers it, the Mech's AI weighs it; wreck, tracks and sounds ship with it.
Checks: Editor/RosterTrials.cs and TacticalVehicleTrials.cs, BugTrials.Cards, Build steps 2-4, python3 Tools/check_licences.py, a Quick evaluation, then a Full as the gate (heavy run: only while the author says he is away, or when he starts it); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 3 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 3: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 3: <why>").
```

### 4. Engineer: repairs vehicles and structures
Opus 5.5 · xhigh, reviewer xhigh.

Relations: needs none; never beside 2, 3, 5b, 8, 10, 11, 23b, 31a, 32b, 34, 53, 81, 85, 86, 88 (roster and `AI/Commander.cs` items); before 5a.
```text
Backlog item 4 in /Users/sige/starforge: Engineer, a unit that repairs vehicles and structures. Read item 4 with python3 Tools/backlog.py show 4 and the area notes for World, AI, View and Editor.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 4, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 4's index status to in progress (<this session's title>, <date>).
Decided by the author (2026-12-09): the Engineer takes orders (right-click a unit or structure to repair it) and the AI uses the same public GameWorld.Cmd* order, paid from its ActionBudget; the guild Diggers take none, which is a deliberate difference. Still to decide, by card if not obvious: infantry or light vehicle, repair rate and cost, whether it mends the Mech in the field (slower than the bay). Have the scout agent list the touch points first. Item 5 builds on this unit: keep the repair order general enough to carry "build a field work".
Checks: a new trial for the repair order (player and AI path, interrupted repair, target dies), Editor/RosterTrials.cs, BugTrials.Cards, Build steps 2-4, a Quick evaluation, then a Full as the gate (heavy run: only while the author says he is away, or when he starts it); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 4 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 4: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 4: <why>").
```

### 5a. Field works: design
Opus 5.5 · max (was Fable). No Editor, no code.

Relations: needs 4; never beside none; before none.
```text
Backlog item 5 in /Users/sige/starforge, design stage only: Field works (sandbag cover, trenches, bridges, ramps) built by the Engineer of item 4. Read item 5 with python3 Tools/backlog.py show 5 and the area notes for World (navigation, sight, cover), World/MapGen and AI.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 5, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 5's index status to in progress (<this session's title>, <date>).
Decided by the author (2026-12-09): cover first (sandbags, trenches), bridges and ramps after. Write no code. Use the scout agent to read how the NavMesh, the SightMap and the cover rules would take each work type, then write a short design under docs/ (rules, costs, build time, what the AI does with each, what each changes in navigation and sight, the checks each needs, the split into build sessions) and put the open choices to the author on AskUserQuestion cards. Write his answers into item 5's text.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); the status stays in progress; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 5 design: <shas>; check: design read against the area notes; open: <cards unanswered or none>" (or "BLOCKED 5: <why>").
```

### 5b. Field works: build (one work type a session)
Opus 5.5 · xhigh, reviewer xhigh.

Relations: needs 5a; never beside 2, 3, 4, 6, 8, 10, 24, 32b, 34, 86 (MapGen, NavMesh and roster items); before none.
```text
Backlog item 5 in /Users/sige/starforge, build stage: Field works, work type <sandbags | trenches | bridges | ramps> (cover types first). Read item 5 with python3 Tools/backlog.py show 5, the design the 5a session wrote, and the area notes for World, World/MapGen, AI and View.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 5, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: confirm 5's index status reads in progress and add this session's title and the work type.
Build this one work type to the design: the Engineer's order, the structure or ground change, its NavMesh, sight and cover effects, the AI using it through the public orders, its model and sounds. Never read "no path" as arrival after a NavMesh rebuild.
Checks: MapChecks.Report, AgentPlay.OrderTrial and StallTrial across the work, TacticalCoverTrials.cs for cover, AgentPlay.IslandBatch for bridges and ramps, a Quick evaluation, then a Full as the gate (heavy run: only while the author says he is away, or when he starts it); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); say in item 5's text which work type is delivered; set 5 to done (<work sha>, <date>) only with the last type; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 5 <type>: <shas>; check: <named check + number>; open: <types left>" (or "BLOCKED 5: <why>").
```

### 6. Hover units cross deep water
Opus 5.5 · xhigh, reviewer xhigh.

Relations: needs none; never beside 5b, 24, 32b (MapGen and NavMesh); before none.
```text
Backlog item 6 in /Users/sige/starforge: Hover units cross deep water. Read item 6 with python3 Tools/backlog.py show 6 and the area notes for World (nav areas), World/MapGen (base connectivity, islands), World/Mech and AI.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 6, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 6's index status to in progress (<this session's title>, <date>).
Decided by the author (2026-12-09): the hover units and the Mech may cross deep water. That opens base-safety and island cases: a base that deep water protected is now reachable, so check base connectivity, what the Commander assumes about approaches, and the Mech's routes. Use a NavMesh agent type or area for the crossers; everyone else is still stopped.
Checks: MapChecks.Report, AgentPlay.IslandBatch and GroveBatch, AgentPlay.OrderTrial for a crosser and a non-crosser over the same water, MechTrials.Watch for the Mech's crossing, a Quick evaluation, then a Full as the gate (heavy run: only while the author says he is away, or when he starts it); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 6 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 6: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 6: <why>").
```

### 7. Morale round: Scorcher fuel bursts (7), deserters answer the Mech (12), celebrants and wounded Scorchers (22)
Opus 5.5 · high, reviewer xhigh. One session for the three (same morale, wounds and celebrant code).

Relations: needs none; never beside 8, 9b, 11, 14, 32b, 53, 81, 89, 92 (`AI/MechBrain.cs` and celebrant items); before none.
```text
Backlog items 7, 12 and 22 in /Users/sige/starforge, one morale and wounds round: a Scorcher's fuel can burst when hit (7), deserters answer the Mech (12), celebrants steady soldiers and comrades are reluctant to carry a wounded Scorcher (22). Read items 7, 12, 22 with python3 Tools/backlog.py show N (one call each) and the area notes for World (morale, fire, wounds), AI (MechBrain) and View.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 7 12 22, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set the three index statuses to in progress (<this session's title>, <date>).
7: a small chance that a hit bursts the tanks, a fireball that hurts friend and foe round him and lights the grass. 12: some deserters fire back at the hunting Mech, some break and run again to a new spot out of its reach. 22a: a celebrant near soldiers steadies them (less pinning, freezing, desertion). 22b, decided by the author: other infantry sometimes carry a wounded Scorcher, far less often than other infantry; lampwardens (celebrants) never; fellow Scorchers do; the reason is dislike, not fear of fire (lore: the flame-troops line). Effects leave the world only as GameWorld.Events.
Checks: MoraleTrials.CampSeeds, Desert and Punish, Editor/WoundTrials.cs, AgentPlay.FireTrial for the burst, a new trial where one is missing, then a Full evaluation read at its morale line (heavy run: only while the author says he is away, or when he starts it); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting each delivered item to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 7+12+22: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED <n>: <why>").
```

### 8. Mech-Hunters: programme needs a Mech Bay and an Armory (8), Mech and opponent weigh enemy hunters (13)
Opus 5.5 · xhigh, reviewer xhigh (13's row: the session edits MechBrain and the Commander; 8 alone is Sonnet 5.5 · high).

Relations: needs none; never beside 2, 3, 4, 5b, 7, 9b, 10, 11, 12, 14, 22, 23b, 31a, 32b, 34, 53, 81, 85, 86, 88, 89 (`AI/Commander.cs` and `AI/MechBrain.cs` items); before none.
```text
Backlog items 8 and 13 in /Users/sige/starforge, one session: the Mech-Hunter Programme needs the side's own Mech Bay and an Armory (8); the Mech and the opponent weigh enemy Mech-Hunters (13). Read items 8, 13 with python3 Tools/backlog.py show N (one call each) and the area notes for AI, World and World/Mech.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 8 13, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 8's index status to in progress (13 stays "merged into 8") (<this session's title>, <date>).
8: the programme needs both buildings (the author's call); when the bay falls, research already done stays (the safe default; say so in the report). Update the rule, the AI's tech wants, the unit asset, the field manual and the README. 13: check first what exists (the audit found the Mech's target pick already prefers a Mech-killer); the gap it named is that MechBrain does not keep away from enemy hunters and the Commander neither screens its Mech nor targets the hunters. Close what is really missing, by the AI invariants (the Commander only through Sees and the public orders; MechBrain is exempt). What counters Ironclads for a side without a bay is decided later with item 11: do not settle it here.
Checks: Editor/AuditTrials.cs (hunter odds), RosterTrials.cs, IroncladTrials.cs, BayEdgeCases.Run, a Quick evaluation, then a Full as the gate (heavy run: only while the author says he is away, or when he starts it); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 8 to done (13 stays merged) (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 8+13: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED <n>: <why>").
```

## Mech

### 9a. Mech mode: design
Opus 5.5 · max (was Fable). No Editor, no code.

Relations: needs none; never beside none; before none.
```text
Backlog item 9 in /Users/sige/starforge, design stage only: Mech mode, the player fits and steers his own Mech. Read items 9, 10 with python3 Tools/backlog.py show N (one call each), docs/mechs.md, docs/campaign/campaign-design.md (R5, R25) and the area notes for AI (MechBrain), World/Mech and View.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 9, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 9's index status to in progress (<this session's title>, <date>).
Already decided by the author: a separate Mech mode, skirmish unchanged; the player's Mech inside a full match won by the normal rule; the Mech can also be steered inside an ordinary field, entered and left mid-match with the staff commanding the rest; one knight to one Mech and core, as the lore has it; in the campaign the order is fixed (the Iron Lantern); nothing in the saddle may make the core's lines an "inner voice". Write no code. Use the scout agent for the hand-over from MechBrain to the player and back, then write a short design under docs/ (the fitting screen within the 100-point budget, controls with WASD kept for the camera rule, what MechBrain does while the player steers, what the AI memory learns or does not, the checks, the split into build sessions, which new parts of item 10 it needs) and put the open choices to the author on AskUserQuestion cards. Write his answers into item 9's text.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); the status stays in progress; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 9 design: <shas>; check: design read against docs/mechs.md and the lore; open: <cards unanswered or none>" (or "BLOCKED 9: <why>").
```

### 9b. Mech mode: build
Opus 5.5 · xhigh, reviewer xhigh.

Relations: needs 9a; never beside 7, 8, 11, 12, 14, 22, 31a, 31b, 32b, 35, 45, 48, 53, 81, 89, 96b (`AI/MechBrain.cs`, camera and menu files); before 10, 31c.
```text
Backlog item 9 in /Users/sige/starforge, build stage: Mech mode. Read item 9 with python3 Tools/backlog.py show 9, the design the 9a session wrote, docs/mechs.md and the area notes for AI, World/Mech, View and Editor.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 9, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: confirm 9's index status reads in progress and add this session's title.
Build to the design: the fitting screen (order, locomotion, frame, weapons, utility within the budget), the player steering the Mech in a full match, entering and leaving mid-match with MechBrain taking over cleanly, the staff commanding the rest. Command hotkeys never use W, A, S or D. The cheat must not work in this mode if the design makes it a session mode.
Checks: MechDuel.Run*Fresh*, MechDesigns.ArmourySurvey, BayEdgeCases.Run, MechTrials.Watch, a new trial for the hand-over (take, leave, Mech dies while steered), Editor/MenuTrials.cs for the screen, a Quick evaluation, then a Full as the gate (heavy run: only while the author says he is away, or when he starts it); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 9 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 9: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 9: <why>").
```

### 9c / 10. Many more Mech parts
Opus 5.5 · high, reviewer xhigh.

Relations: needs 9b (its fitting screen); never beside 2, 3, 4, 5b, 8, 34, 85, 86 (roster items); before none.
```text
Backlog item 10 in /Users/sige/starforge: Many more Mech parts (weapons, utilities, locomotion, frames) for the draw and for Mech mode. Read items 10, 9 with python3 Tools/backlog.py show N (one call each), docs/mechs.md, the Mech mode design, and the area notes for World/Mech, AI, View and Tools/blender.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 9 10, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 10's index status to in progress (<this session's title>, <date>).
Propose the list of new parts to the author on a card before building (names follow the lore; a lore change needs his OK). Each part gets its model or mount (third-party, licence checked, before home-made), its rules, its weight in each order's picks and its place on the fitting screen. Balance stays as measured: no part may move the Mech's strength target in the World/Mech notes.
Checks: MechDuel.Run*Fresh* over the seeds the notes name, MechDesigns.ArmourySurvey, MechTrackRide.Run for locomotion, python3 Tools/check_licences.py, a Quick evaluation; a Full if a part changes what the AI's Mech fields (heavy run: only while the author says he is away, or when he starts it); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 10 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 10: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 10: <why>").
```

### 11. Matches without Mechs
No own session: built in [31a](#31a-campaign-phase-1-foundations-with-matches-without-mechs-11) as a `MatchRules` switch.

### 12. Deserters answer the Mech
No own session: in the [morale round (7)](#7-morale-round-scorcher-fuel-bursts-7-deserters-answer-the-mech-12-celebrants-and-wounded-scorchers-22).

### 13. Mech and opponent weigh enemy Mech-Hunters
No own session: with [8](#8-mech-hunters-programme-needs-a-mech-bay-and-an-armory-8-mech-and-opponent-weigh-enemy-hunters-13).

### 52. The opposing staff petitions its own knight
Done (dd29211): no prompt.

### 53. The AI's other building rings and home defence's reach
Opus 5.5 · high, reviewer xhigh.

Relations: needs none; never beside 2, 3, 4, 7, 8, 9b, 11, 12, 14, 22, 23b, 31a, 32b, 34, 81, 85, 86, 88 (`AI/Commander.cs` items; `Commander.Wounds.cs` too); before none.
```text
Backlog item 53 in /Users/sige/starforge: the AI's placing steps that still try one ring each, and home defence's reach. Read item 53 with python3 Tools/backlog.py show 53, the ore-float lines in the AI notes and the area notes for AI (Commander, the ore float) and World/MapGen.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 53, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 53's index status to in progress (<this session's title>, <date>).
Trace first: extend FloatTrace.Ring to the Bunkhouse, the field hospital and the Sentinel and read supply used/cap and each step's held reasons to 900 s against Macro; fix only what is held. Then home defence's reach (threatHome 55 m): count production buildings lost beyond 40 m on the Rusher and Harasser lines, or stage Troopers onto an outer Garrison and count the home-defence orders. Last, BugTrials.DryExpandLate (needs the old rule: FloatTrace.DryExpandLateLegacy; step 3, docs/measurements.md > AI: The ore float).
Checks: the FloatTrace probe; Macro x5 against HEAD's Commander.cs staged as the control; a Quick; MapChecks connectivity at 450 s; RosterTrials.AIvsAIAir; reviewer at effort xhigh.
Work by the project's rules (AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 53 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 53: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 53: <why>").
```

### 54. Why one Mech configuration shows up more often than others
Done (39e6a76): no prompt.

### 55. Unit and Mech voices
Opus 5.5 · high. First step is the ~60 key Mech lines in three voices.

Relations: needs none; needs later 63 (its mixer, before the voices reach the game); never beside none; before 59.
```text
Backlog item 55 in /Users/sige/starforge: the Mech's voices, key lines first. Read items 55, 59, 63, 67 with python3 Tools/backlog.py show N (one call each) and the area notes for View (audio playback), Tools and the lore skill (the Mech speaks the core's words).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 55, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 55's index status to in progress (<this session's title>, <date>).
Design card first (which Mech gets which voice A/B/C, the unit lines), then build: a generator under Tools/ (pinned model hashes, the three Kokoro treatments from Tools/make_voice_poc.py) fetched and recorded per the licence rules, the ~60 key Mech lines first, playback in View only, silent in agent runs. Judge every clip with the sound-judge skill (voice line says its text). Later steps (all Mech lines, then the units) are separate rounds.
Checks: each clip's whisper transcript matches its text; python3 Tools/check_licences.py; audio memory and size against the item's table; the three voices told apart.
Work by the project's rules (licences, lore, verify-change, Definition of done; nothing can be listened to from the agent's side: measure); confirm 63's mixer is committed before any playback goes in (else report BLOCKED for that part); reviewer for View changes; Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 55 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 55: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 55: <why>").
```

## Combat and the battlefield

### 14. Smoke: the Mech spots through it (part b only)
Opus 5.5 · high, reviewer xhigh.

Relations: needs none; never beside 7, 8, 9b, 11, 12, 15, 17, 22, 32b, 53, 81, 85, 87b, 89 (`AI/MechBrain.cs` and `FXDirector` items); before none.
```text
Backlog item 14 in /Users/sige/starforge, part (b) only: the Mech's sensors see through smoke. Read item 14 with python3 Tools/backlog.py show 14 and the area notes for World (sight rules), AI and View (smoke).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 14, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 14's index status to in progress (<this session's title>, <date>).
Parts (a) blind fire into smoke and (c) less smoke exist since 2026-11-23: do not redo them. Decided by the author (2026-12-09): the Mech spots for its side through smoke, so what it sees there feeds GameWorld.Sees for its team (the Commander and the player's units then act on it by the normal rules; no other AI code reads through smoke). Show the player why a unit behind smoke is visible (a brief tooltip or mark at the place, no AI internals).
Checks: a new trial (an enemy behind a smoke screen: unseen without the Mech, seen with it in range, unseen again after it leaves), MathChecks.Run if kept sight state changes (0 mismatches), a Quick evaluation; reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 14 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 14: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 14: <why>").
```

### 15. Visible damage on structures, vehicles, soldiers
Opus 5.5 · high.

Relations: needs none; never beside 14, 17, 85, 87b (the `FXDirector` set); before none.
```text
Backlog item 15 in /Users/sige/starforge: Visible damage on structures, vehicles and soldiers. Read item 15 with python3 Tools/backlog.py show 15 and the area notes for View, Shaders and Editor.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 15, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 15's index status to in progress (<this session's title>, <date>).
Damage shows and grows with lost health: scorch and holes on buildings, dents, torn plates and lost parts on vehicles, wounds on soldiers. Presentation only: UnitView never writes to the Unit. Third-party decals or textures (licence checked and recorded) before home-made. New shader keywords need a played match and Build step 5; alpha test stays on tree foliage only. Say on a card which of the three (structures, vehicles, soldiers) comes first if the round cannot hold all.
Checks: the AgentPlay *Look captures read as PNGs at three health levels, AgentPlay.FXCounts, then the measure-performance skill for a player fps pair before and after (heavy run: only while the author says he is away, or when he starts it; the bar is 33 fps); reviewer at default effort.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 15 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 15: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 15: <why>").
```

### 16. Missed rounds mark the ground
No own session: in the [fire and debris round (19)](#19-fire-and-debris-round-burning-buildings-19-debris-with-weight-20-missed-rounds-16).

### 17. Better air dogfights
Opus 5.5 · high, reviewer xhigh.

Relations: needs none; never beside 2, 14, 15, 85, 87b (the `FXDirector` set); before none.
```text
Backlog item 17 in /Users/sige/starforge: Better air dogfights. Read item 17 with python3 Tools/backlog.py show 17 and the area notes for World (flight rules), AI and View.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 17, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 17's index status to in progress (<this session's title>, <date>).
Decided by the author (2026-12-09): rules too, not look only. Turning chases, overshoots, tracers, a hurt plane breaking away; Swift against Kestrel and Razorwing first. The AI's aircraft use it through the public orders. The audit's warning: the homing rounds are easy to break, so check them before and after.
Checks: Editor/TacticalAirTrials.cs before and after, a new trial counting chase turns, overshoots and break-aways over fixed seeds, the AgentPlay *Look captures for tracers, a Quick evaluation, then a Full as the gate (heavy run: only while the author says he is away, or when he starts it); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 17 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 17: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 17: <why>").
```

### 18. Fire starts less often
Done: no prompt.

### 19. Fire and debris round: burning buildings (19), debris with weight (20), missed rounds (16)
Done (258751c): no prompt.

### 20. Explosion debris falls with weight
No own session: in the [fire and debris round (19)](#19-fire-and-debris-round-burning-buildings-19-debris-with-weight-20-missed-rounds-16).

### 21. Field hospital does not block paths
Opus 5.5 · high, reviewer xhigh.

Relations: needs none; never beside 23b (carving and placement); before none.
```text
Backlog item 21 in /Users/sige/starforge: the Field Hospital does not block paths. Read item 21 with python3 Tools/backlog.py show 21 and the area notes for World (navigation, wounds) and AI (placement).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 21, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 21's index status to in progress (<this session's title>, <date>).
Bug-fix shape: reproduce first (a pitched hospital that cuts a lane or strands units, with numbers), then choose the smaller cure: a smaller carve or a passable tent, or a placement rule that keeps it off lanes for the player and the AI alike. Never read "no path" as arrival.
Checks: AgentPlay.OrderTrial and StallTrial through a pitched hospital before and after, MapChecks.Report in play (structures), Editor/WoundTrials.cs still passing, a Quick evaluation; report REPRODUCED / FIXED AND VERIFIED; reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 21 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 21: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 21: <why>").
```

### 22. Celebrants lift morale; comrades shun wounded Scorchers
No own session: in the [morale round (7)](#7-morale-round-scorcher-fuel-bursts-7-deserters-answer-the-mech-12-celebrants-and-wounded-scorchers-22).

### 23a. Walls and a planned AI base: layout design
Opus 5.5 · max (was Fable). No Editor, no code.

Relations: needs none; never beside none; before none.
```text
Backlog item 23 in /Users/sige/starforge, design stage only: walls, and an AI that builds its base in thought-through places. Read item 23 with python3 Tools/backlog.py show 23, docs/ai.md and the area notes for AI (placement, the open "no spot" trace at team 1's inner ring), World (navigation) and World/MapGen.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 23, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 23's index status to in progress (<this session's title>, <date>).
Decided by the author (2026-12-09): walls with gates; the AI builds only where lanes stay open. Write no code. Use the scout agent to read how the Commander places structures today, then write a short design under docs/ (the wall and gate rules and costs, how a wall carves the NavMesh without walling a side in, a planned base layout: towers on the approaches, production behind, walls across chokepoints, how the Commander finds chokepoints by the AI invariants, the checks, the split into build sessions) and put the open choices to the author on AskUserQuestion cards. Write his answers into item 23's text.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); the status stays in progress; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 23 design: <shas>; check: design read against docs/ai.md and the AI notes; open: <cards unanswered or none>" (or "BLOCKED 23: <why>").
```

### 23b. Walls and a planned AI base: build
Opus 5.5 · xhigh, reviewer xhigh.

Relations: needs 23a; never beside 2, 3, 4, 8, 11, 21, 31a, 32b, 34, 53, 81, 85, 86, 88 (`AI/Commander.cs` items, and 21's carving and placement); before none.
```text
Backlog item 23 in /Users/sige/starforge, build stage: walls with gates and the AI's planned base layout. Read item 23 with python3 Tools/backlog.py show 23, the design the 23a session wrote, docs/ai.md and the area notes for AI, World, View and Editor.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 23, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: confirm 23's index status reads in progress and add this session's title.
Build to the design: the wall and gate structure for player and AI (model third-party and licence checked before home-made), its carve, and the Commander's planned layout placed through the public orders. A wall may never close a side's last lane; fix the open "no spot" placement trace while in that code.
Checks: MapChecks.Report in play, AgentPlay.OrderTrial and StallTrial through a walled base and its gates, Editor/DefenceTrials.cs, a new trial that the AI's base keeps every lane open over fixed seeds, a Quick evaluation, then a Full as the gate (heavy run: only while the author says he is away, or when he starts it); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 23 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 23: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 23: <why>").
```

### 24. More natural cover and ruins on the map
Opus 5.5 · xhigh, reviewer xhigh. Changes the seed-1000 map: the baselines are re-taken once after 24, 27 and 32.

Relations: needs none; never beside 5b, 6, 32b (MapGen and NavMesh); before none.
```text
Backlog item 24 in /Users/sige/starforge: More natural cover and ruins on the map. Read item 24 with python3 Tools/backlog.py show 24 and the area notes for World/MapGen, World (cover, vegetation, ore mirrored) and View.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 24, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 24's index status to in progress (<this session's title>, <date>).
Cover the soldiers can use (rock outcrops, fallen trunks, hedges, banks) and ruins placed where they make sense, never walls scattered at random. Changes go in MapGenerator, never MapBuilder. Keep base connectivity, the grove check and the mirrored ore. Third-party models (licence checked and recorded) before home-made. The seed-1000 map changes, which invalidates every fps and evaluation baseline: say so in your DONE line, and do not re-take them yourself unless 27 and 32 are also done.
Checks: MapChecks.Report (edit mode and play), AgentPlay.GroveBatch and IslandBatch, Editor/TacticalCoverTrials.cs with soldiers taking the new cover, python3 Tools/check_licences.py, a Quick evaluation; reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 24 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 24: <shas>; check: <named check + number>; open: baselines to re-take, <other items or none>" (or "BLOCKED 24: <why>").
```

## Look and animation

### 25. Animation round: better deaths (25), layered soldier animation (26)
Opus 5.5 · high. One session for both (one rig change).

Relations: needs none; never beside 87b; before none.
```text
Backlog items 25 and 26 in /Users/sige/starforge, one animation round: better death animations (25) and layered soldier animation, the upper body aiming over walking legs (26). Read items 25, 26 with python3 Tools/backlog.py show N (one call each) and the area notes for View, Tools/blender, Tools and Editor.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 25 26, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set both index statuses to in progress (<this session's title>, <date>).
25: better falls for soldiers and creatures, working with the ragdoll and the cape's bunching. 26: layers so a man walks and aims, runs and reloads. Third-party clips first, CC0 or CC-BY only, checked before use and recorded in fetch_assets.py, THIRD-PARTY.md and the README; Mixamo is barred. Models go through the headless Blender pipeline, never hand-edited output. Presentation only. The campaign's walks need figures that hold at 2 m: keep that in view.
Checks: Editor/ModelSheet.cs sheets read as PNGs before and after, the AgentPlay *Look captures of deaths and of walk-and-aim, python3 Tools/check_licences.py, then the measure-performance skill for a player fps pair (heavy run: only while the author says he is away, or when he starts it; the bar is 33 fps); reviewer at default effort.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 25 and 26 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 25+26: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED <n>: <why>").
```

### 26. Layered soldier animation
No own session: in the [animation round (25)](#25-animation-round-better-deaths-25-layered-soldier-animation-26).

### 27. Better-looking trees
Opus 5.5 · high. Changes the seed-1000 look: baselines re-taken once after 24, 27 and 32.

Relations: needs none; never beside none; before none.
```text
Backlog item 27 in /Users/sige/starforge: Better-looking trees. Read item 27 with python3 Tools/backlog.py show 27 and the area notes for View, Shaders, World (vegetation, felling, fire), Tools and Tools/blender (scanned plants).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 27, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 27's index status to in progress (<this session's title>, <date>).
Better tree models and look: third-party scans first (licence checked and recorded), within the leaf-card and alpha-test rules (alpha test only on tree foliage; no shader writes motion vectors) and the fps budget. Felling, fire and wind must keep working on the new trees. Show the author before-and-after captures on a card before the full swap; his eye decides.
Checks: Editor/TreeTrials.cs, AgentPlay.FellTrial and FireTrial, captures read as PNGs, python3 Tools/check_licences.py, Build step 5 after a played match if keywords change, then the measure-performance skill: a player fps pair and the shimmer burst before and after (heavy run: only while the author says he is away, or when he starts it; the bar is 33 fps); reviewer at default effort.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 27 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 27: <shas>; check: <named check + number>; open: baselines to re-take, <other items or none>" (or "BLOCKED 27: <why>").
```

## Modes and content

### 28. Third-person cinematic view (beta)
Done (c7d57ac): no prompt.

### 29. Cutscene: walk a Trooper, drive a Mauler
No own session: built in [31b](#31b-campaign-phase-2-the-slice-with-the-tutorial-30).

### 30. Tutorial as the first mission
No own session: it is campaign mission T, built in [31b](#31b-campaign-phase-2-the-slice-with-the-tutorial-30).

### 31a. Campaign phase 1: foundations, with matches without Mechs (11)
Opus 5.5 · xhigh, reviewer xhigh. Handed out only on the author's word (the design stopped on his card).

Relations: needs none; never beside 2, 3, 4, 7, 8, 9b, 12, 14, 22, 23b, 32b, 34, 35, 45, 48, 53, 81, 85, 86, 88, 89, 96b (`AI/Commander.cs`, `AI/MechBrain.cs` and menu items); before 96b.
```text
Backlog item 31 in /Users/sige/starforge, phase 1 (foundations), with item 11 (matches without Mechs) built in it. Read items 31, 11 with python3 Tools/backlog.py show N (one call each), docs/campaign/where-it-stands.md and campaign-design.md (sections 8, 10 and 12; R1-R4, R6-R8), and the area notes for Game, World, AI and Editor.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 31 11, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 31 and 11 to in progress (<this session's title>, <date>).
Build the design's phase 1 and nothing of phase 2: MatchRules, the mission director, the objectives HUD, the dialogue strip, the text table, CampaignData with a sealed save of campaign progress, the cheat gate (no cheat in the campaign) and Editor/CampaignTrials.cs. Item 11 is one MatchRules switch, also shown on Operation setup and for Observe: no Mech Bay and no Mech, with the AI's bay, upgrade and "their Mech" logic standing down cleanly (the audit counted 14 files that reference the bay). What counters Ironclads without a bay is still the author's to decide: ask him by card when you reach it. The design is settled; a change to it or to the lore needs his OK.
Checks: the new CampaignTrials, Editor/CheatTrials.cs and MenuTrials.cs, BayEdgeCases.Run with the switch off (unchanged) and a no-Mech match played to its end by the AI, BugTrials.Statics before and after, a Quick evaluation, then a Full with default rules as the gate that skirmish did not move (heavy run: only while the author says he is away, or when he starts it); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); 31 stays in progress with "phase 1 done (<work sha>)" in its text; a follow-up commit sets 11 to done (<work sha>, <date>); update docs/campaign/where-it-stands.md; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 31 phase 1 + 11: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 31: <why>").
```

### 31b. Campaign phase 2: the slice, with the tutorial (30)
Opus 5.5 · high. Ends with the author playing the slice.

Relations: needs 31a; never beside 9b, 35, 45, 48, 96b (menu and UI files); before none.
```text
Backlog item 31 in /Users/sige/starforge, phase 2 (the slice), with item 30 (the tutorial) built in it; the walk and the camera are built (28 and 29, done through 79). Read items 31, 29, 30, 48 with python3 Tools/backlog.py show N (one call each), docs/campaign/where-it-stands.md, campaign-design.md, the mission sheets for T and 1-4 in campaign-missions.md, the matching scenes in campaign-scripts.md, the lore's writing rules (section 13), and the area notes for Game, View, AI and Editor.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 31, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: add this session's title to 31's status (30 stays "merged into 31").
Build the tutorial (mission T, with the dismissable first-start prompt that says it is worth doing) and missions 1-4 with walk 1 on the camera 79 built (a puppet walk: settle scripted or steered as the design says). Hints stay brief tooltips at the control; the tutorial teaches by doing. All text follows the lore; the script file's small inventions are samples, each decided by the author when its scene's real text is written: collect them on cards. No cheat in the campaign.
Checks: Editor/CampaignTrials.cs extended per mission (each objective reachable, each ending fires, progress saved and reloaded), Editor/LoreTrials.cs for the text, a muted agent play-through of each mission where a script can drive it; reviewer at default effort (xhigh for any AI or World change).
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); 31 stays in progress with "phase 2 done (<work sha>)" in its text (30 stays merged); update docs/campaign/where-it-stands.md; no push. The gate is the author playing the slice: end with a card asking him to play it and say whether to go on.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 31 phase 2 + 30: <shas>; check: <named check + number>; open: the author plays the slice" (or "BLOCKED 31: <why>").
```

### 31c. Campaign: further levels (one act a session)
Opus 5.5 · high. Only after the author has played the slice and said go on.

Relations: needs 31b, 9 (Act II), 32 (Act III); never beside none; before none.
```text
Backlog item 31 in /Users/sige/starforge, levels of <act or mission numbers>. Read item 31 with python3 Tools/backlog.py show 31, docs/campaign/where-it-stands.md, campaign-design.md, the mission sheets and scenes for these missions, the lore's writing rules (section 13), and the area notes for Game, View, AI and Editor.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 31, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: add this session's title and the mission numbers to 31's status.
Build these missions on the phase 1 foundations, to their sheets; text follows the lore, the lore's section 11 questions are never answered, and each invented line goes to the author on a card. The four finales exclude each other: the progress save must hold that.
Checks: Editor/CampaignTrials.cs extended per mission (objectives reachable, endings fire, save and reload), Editor/LoreTrials.cs; reviewer at default effort (xhigh for any AI or World change, and then a Full evaluation with default rules only while the author says he is away, or when he starts it).
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); 31 stays in progress until the last mission, then a follow-up commit sets it to done (<work sha>, <date>); update docs/campaign/where-it-stands.md; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 31 missions <numbers>: <shas>; check: <named check + number>; open: <missions left>" (or "BLOCKED 31: <why>").
```

### 32a. General alliances and 2 v 2: scout sweep and design
Opus 5.5: the sweep at `/effort ultracode`, then the design at `/effort max` (was Fable). No Editor, no code. The author's word to start was given 2026-12-08 (built before the campaign).

Relations: needs none; never beside none; before none.
```text
Backlog item 32 in /Users/sige/starforge, sweep and design stage only: general alliances (2 v 2, three-sided and four-way fields), four-player maps, allied Mechs. Read item 32 with python3 Tools/backlog.py show 32, docs/campaign/campaign-design.md (R10, R17, decision 7), docs/ai.md, docs/mechs.md, docs/two-vs-two-ai.md (the AI concept and technical draft of 2026-12-15: check it against your sweep, and put its section 18 choices on your cards), the lore on the four wings, and the area notes for World, World/MapGen, AI, Game and View.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 32, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 32's index status to in progress (<this session's title>, <date>).
Decided by the author: general alliances, teams as a per-side setting; allied Mechs coordinate, may be mended at an ally's bay, and each is a little weaker so the player stays the deciding force; base positions are a generator input. Write no code. First a sweep (the author starts this session at `/effort ultracode`: fan its parts out to parallel read-only subagents) listing every two-team assumption (rules such as u.team < 2, sight and Sees per team, the mirrored map and ore twins, the evaluation and benchmark, the HUD, AI memory, Mech speech line variants, palettes); write it under docs/, then stop and ask the author to switch to `/effort max`. Then a short design under docs/ (teams and shared sight, the four-base map with the ore still mirrored through the centre, allied Mech rules and talk, what the Commander knows of an ally by the AI invariants, the evaluation for four sides, the checks, the split into build sessions) and the open choices to the author on AskUserQuestion cards. Write his answers into item 32's text.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); the status stays in progress; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 32 design: <shas>; check: sweep covers <n> touch points; open: <cards unanswered or none>" (or "BLOCKED 32: <why>").
```

### 32b. General alliances and 2 v 2: build
Opus 5.5 · xhigh, reviewer xhigh. Changes the seed-1000 map: baselines re-taken once after 24, 27 and 32.

Relations: needs 32a; never beside 2, 3, 4, 5b, 6, 7, 8, 9b, 11, 12, 14, 22, 23b, 24, 31a, 34, 53, 81, 85, 86, 88, 89 (alone on AI, World and MapGen); before 31c, 33.
```text
Backlog item 32 in /Users/sige/starforge, build stage <whole | the part the design names>: general alliances, four-player maps, allied Mechs. Read item 32 with python3 Tools/backlog.py show 32, the sweep and design the 32a session wrote, docs/two-vs-two-ai.md (the AI draft, as the design amended it), docs/ai.md, docs/mechs.md and the area notes for World, World/MapGen, World/Mech, AI, Game, View and Editor.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 32, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: confirm 32's index status reads in progress and add this session's title.
Build to the design, touch point by touch point from the sweep. A 1 v 1 match on the old settings must play exactly as before: that is the first gate. The Commander learns of an ally only by the AI invariants; allied Mechs' new lines follow the lore's writing rules; the ore stays mirrored through the map centre.
Checks: a Full evaluation of 1 v 1 against the last record before any four-side work is called done (heavy run: only while the author says he is away, or when he starts it), MapChecks.Report, AgentPlay.GroveBatch and IslandBatch on four-base maps, Editor/WingTrials.cs, BayEdgeCases.Run, MathChecks.Run (0 mismatches), a new four-side AI trial played to its end over fixed seeds; reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 32 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 32: <shas>; check: <named check + number>; open: baselines to re-take, <other items or none>" (or "BLOCKED 32: <why>").
```

### 33. Multiplayer: second audit (after 32)
Opus 5.5: the re-check at `/effort ultracode`, the verdict at `/effort max` (was Fable). The first audit is done: `docs/multiplayer-audit-1.md` (2026-12-09, before 32). This session redoes it against the built 32; a note only, no build.

Relations: needs 32 (built); never beside none; before none.
```text
Backlog item 33 in /Users/sige/starforge, SECOND AUDIT (after 32 is built): Multiplayer. Read items 33, 32 with python3 Tools/backlog.py show N (one call each), docs/multiplayer-audit-1.md whole (the first audit: this session starts from it), the design note the 32a session wrote, and the area notes for World, AI and Game.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 33, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: confirm 32's index status reads done (if it does not, stop and report BLOCKED 33); set 33's index status to in progress (second audit, <this session's title>, <date>).
Write no code. Work through the first audit's section 13. Re-check every file:line and count (13.1) and mark each assumption A1 to A16 held or not against the built 32 (the author starts this session at `/effort ultracode`: fan these out to parallel read-only subagents), then stop and ask the author to switch to `/effort max`, and say what the re-check changes in the verdict and in the cost table. Answer what only a built 32 can answer (13.2): use the scout agent, a four-side benchmark report and the headless evaluation's trace; a run that needs the Editor or a player goes through queue.py, a heavy one waits until the author says he is away. Read the package versions, the prices, the relay's free-traffic rule and the licences left unverified again.
Write docs/multiplayer-audit-2.md: what changed since the first audit, the verdict, the cost in sessions redone, the recommendation, what is still unmeasured. Link it from item 33.
Then ask the author on a card: plan it now (a design session and the spike next), keep it parked, or drop it.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); set the status to what his card says; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 33 second audit: <shas>; check: A1 to A16 marked against the code; open: <the author's card or none>" (or "BLOCKED 33: <why>").
```

### 34. Research: design card (parked)
Opus 5.5 · max (was Fable). **Parked** by the author; hand out only on his word. The build prompt is written after the design.

Relations: needs none; never beside 2, 3, 4, 5b, 8, 10, 11, 23b, 31a, 32b, 53, 81, 85, 86, 88 (roster and `AI/Commander.cs` items); before none.
```text
Backlog item 34 in /Users/sige/starforge, design stage only: Research, a research house and research points. Read item 34 with python3 Tools/backlog.py show 34, docs/gameplay.md (the Armory's upgrades), docs/campaign/campaign-design.md (the tech gate, R6), docs/ai.md and the area notes for World and AI.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 34, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 34's index status to in progress (<this session's title>, <date>).
Write no code. Settle on paper how research sits with the Armory's upgrades (replace, extend, or a separate tree) and with the campaign's tech gate, what a researcher is in the lore (a lore addition needs the author's OK), what the points buy with ore, and how the Commander uses it. Write a short design under docs/ with the build split and its checks, and put the choices to the author on AskUserQuestion cards. Write his answers into item 34's text.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); the status stays in progress or goes back to parked by his card; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 34 design: <shas>; check: design read against docs/gameplay.md and the lore; open: <cards unanswered or none>" (or "BLOCKED 34: <why>").
```

### 35. The books readable in the game
Sonnet 5.5 · high.

Relations: needs none; never beside 9b, 31a, 31b, 45, 48, 96b (shared UI files); before none.
```text
Backlog item 35 in /Users/sige/starforge: The books readable in the game. Read item 35 with python3 Tools/backlog.py show 35, docs/lore/the-three-books.md, docs/lore/old-language.md and the lore's writing rules (section 13).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 35, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 35's index status to in progress (<this session's title>, <date>).
Put the Three Books of the Readings and the other canon texts into the Field manual next to the Chronicle, the Old Language with its Vulgar reading. The text is taken from the canon files unchanged (a generator or a build step that copies it, so the two cannot drift); nothing is rewritten, nothing from the lore's section 11 is answered. Ask the author on a card which other texts go in. Find the page code with Grep (UI/MenuController.cs is large: read ranges). Use the star-blue palette and the fonts already in the menus.
Checks: Editor/MenuTrials.cs and LoreTrials.cs (or a new trial: every book opens, pages turn, the text equals the canon file), a capture of the page read as a PNG at the smallest supported resolution; reviewer at default effort.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 35 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 35: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 35: <why>").
```

### 36. More music (third-party)
Sonnet 5.5 · medium. Short Editor use (import, one audio check).

Relations: needs none; never beside none; before none.
```text
Backlog item 36 in /Users/sige/starforge: More music, third-party. Read item 36 with python3 Tools/backlog.py show 36 and the area notes for Tools (asset fetching, audio build, music measuring) and View (audio playback).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 36, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 36's index status to in progress (<this session's title>, <date>).
Find CC0 or CC-BY tracks for the missing moods (night, the Quenching, victory, defeat, the Season). Check each licence on its source page before downloading; nothing -SA, -NC, -ND, "personal use" or with terms you cannot find; a doubtful one is left out and named. Give the author the shortlist with links on a card, since he judges by ear, and take only what he picks. Each track is fetched in Tools/fetch_assets.py, registered in THIRD-PARTY.md and credited in the README in the same change, and wired to its mood.
Checks: python3 Tools/check_licences.py (say what it said), python3 Tools/measure_music.py for loudness against the level the Tools notes name, AgentPlay.AudioReport in a muted agent play.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files with their .meta and LFS files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 36 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 36: <shas>; check: check_licences <result>, loudness <numbers>; open: <items or none>" (or "BLOCKED 36: <why>").
```

### 37. Own music: LilyPond score, MuseScore 4 render (parked)
Opus 5.5 · medium. **Parked** until the author has time to listen.

Relations: needs none; never beside none; before none.
```text
Backlog item 37 in /Users/sige/starforge, an experiment the author judges by ear: one piece of our own music, scored in LilyPond and rendered with MuseScore 4. Read item 37 with python3 Tools/backlog.py show 37 and the area notes for Tools (audio build, music measuring).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 37, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 37's index status to in progress (<this session's title>, <date>).
Check first that LilyPond and MuseScore 4 are installed; if not, ask the author by card before installing anything. Our score is under the project's own licence (MIT today, see 97); the render's sounds must allow redistribution: check the terms of the soundfont MuseScore 4 actually uses (MS Basic; see the item) and write what you found before rendering; if it is not CC0 or CC-BY, ask him by card first. Muse Sounds have their own terms. Write one short piece for one mood, render it, and keep it outside Assets/ until the author has listened: ask him by card with the file's path. Only on his yes does it go into the game, registered in THIRD-PARTY.md.
Checks: python3 Tools/measure_music.py on the render; python3 Tools/check_licences.py if anything enters Assets/.
Work by the project's rules (licences, lore, verify-change, Definition of done); ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); set the status by his card (done, or dropped with the reason); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 37: <shas>; check: soundfont licence <finding>, loudness <number>; open: <the author's ear or none>" (or "BLOCKED 37: <why>").
```

### 48. Rework the tooltips and add a learn-to-play system
Opus 5.5 · high.

Relations: needs none; never beside 9b, 31a, 31b, 35, 45, 94, 96b (shared UI files); before none.
```text
Backlog item 48 in /Users/sige/starforge: Rework the tooltips and add first-time hints. Read item 48 with python3 Tools/backlog.py show 48 and docs/gameplay.md (Controls).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 48, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 48's index status to in progress (<this session's title>, <date>).
(a) Button tooltips no longer show all the time: they appear on a short hover and stay out of the way during play. (b) Contextual first-time hints, brief and at the control: the first are for selection and drag-select, then camera, command cards and the tactical view; each shows once, remembered per player profile, with a settings button that resets them; one settings switch, Hints on/off (off hides the first-time hints; tooltips still show on hover). No permanent help screen; no AI internals in any hint; keys named as on a US keyboard. The HUD files are large: Grep, then read ranges. Keep the HUD free of per-frame allocations.
Checks: Editor/UXTrials.cs and MenuTrials.cs still passing, a new trial (a hint shows once, not again after a restart, again after the reset, never with Hints off; a tooltip shows only after the hover delay), captures read as PNGs; reviewer at default effort.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 48 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 48: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 48: <why>").
```

### 51a. A doctrine for each wing: design card
Done (e821c10, 7ce9696): no prompt.

### 51b. A doctrine for each wing: build
Done (70beadb, then 8452999 + 1f55d27): no prompt.

### 59. Campaign voices and narration (waits for the campaign's final text)
Opus 5.5 · high. Waits for the campaign's written text.

Relations: needs 55 (its generator); never beside none; before none.
```text
Backlog item 59 in /Users/sige/starforge: voice the whole campaign. Read items 59, 55 with python3 Tools/backlog.py show N (one call each), docs/campaign/ and the area notes for View and Tools.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 59, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 59's index status to in progress (<this session's title>, <date>).
First check that the final written text of the missions to voice exists (docs/campaign/campaign-scripts.md is samples, not final) and 55's generator is built; if not, report BLOCKED. Then a narrator voice of its own (not A, B or C) chosen by the author from samples on an AskUserQuestion card, and the briefings, narration, dispatches and the Mech's and officers' lines voiced by 55's path.
Checks: each clip's transcript matches its text (sound-judge), total size against item 55's table, python3 Tools/check_licences.py.
Work by the project's rules (licences, lore, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 59 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 59: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 59: <why>").
```

## Audio (audit 1)

### 60. Audio code fixes from audit 1
Opus 5.5 · high.

Relations: needs none; never beside 61, 63, 64, 65 (the `View/AudioDirector.cs` items); before none.
```text
Backlog item 60 in /Users/sige/starforge: Audio code fixes from audit 1. Read item 60 with python3 Tools/backlog.py show 60, the "Audio (audit 1)" section head of docs/backlog.md, docs/audio-audit-1.md (the sections the item names) and the area notes for View (audio playback) and Tools (audio build, music measuring).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 60, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 60's index status to in progress (<this session's title>, <date>).
The audit is an UNVERIFIED read by a low-tier Gemini model: before acting on a finding, confirm it in the code (Grep, then read a range) or by a fresh measurement, and write into item 60 which findings held, which did not and why. Fix what holds of (a)-(g) in the item, without new assets. Keep AudioDirector free of new per-frame allocations (measure-performance skill for a GC check).
Checks: a numeric audio trial per fix (real voices in use with no hover, water or fire near; a playing cue's pitch after a hover; the drop roar's offset at 1x and 2x; no select cue on an empty selection; music state after the match ends); reviewer at default effort.
Work by the project's rules (licences, lore, verify-change, Definition of done; nothing can be listened to from the agent's side: measure); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 60 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 60: <shas>; check: <named check + number>; findings held <k of m>; open: <items or none>" (or "BLOCKED 60: <why>").
```

### 61. UI sounds levelled, HUD clicks heard
Sonnet 5.5 · high.

Relations: needs none; never beside 60, 62, 63, 64, 65 (the `View/AudioDirector.cs` items, and 62's assets); before none.

Goal: `/goal Backlog item 61 is finished by its prompt (python3 Tools/backlog.py show 61). Proof shown in this conversation as command output on the final files: the cue classes and a spread target of 6 dB or less for each were written into item 61 before any sound changed; a before and after table of every ui_* cue (rms, peak, in-game gain, effective level) has each class within that target; a trial counts a click for each HUD control the item names; MenuTrials and UXTrials pass; git log shows the work commit and the one setting 61 to done. Stop as well when BLOCKED 61 is printed with its reason, or after 20 turns.`
```text
Backlog item 61 in /Users/sige/starforge: UI sounds levelled, HUD clicks heard. Read item 61 with python3 Tools/backlog.py show 61, the "Audio (audit 1)" section head of docs/backlog.md, docs/audio-audit-1.md (the sections the item names) and the area notes for View (audio playback) and Tools (audio build, music measuring).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 61, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 61's index status to in progress (<this session's title>, <date>).
The audit is an UNVERIFIED read by a low-tier Gemini model: before acting on a finding, confirm it in the code (Grep, then read a range) or by a fresh measurement, and write into item 61 which findings held, which did not and why. Level the ui_* cues and add quiet HUD clicks; write the spread target into the item before changing anything. After 60 if 60's InterfaceVolume fix is not in yet.
Checks: RMS and peak of every ui_* cue before and after, within the target; MenuTrials/UXTrials still passing; python3 Tools/check_licences.py if a sound changed source.
Work by the project's rules (licences, lore, verify-change, Definition of done; nothing can be listened to from the agent's side: measure); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 61 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 61: <shas>; check: <named check + number>; findings held <k of m>; open: <items or none>" (or "BLOCKED 61: <why>").
```

### 62. Music loop seams, levels and the calm pool
Sonnet 5.5 · medium.

Relations: needs none; never beside 61 (free beside the other audio items); before none.

Goal: `/goal Backlog item 62 is finished by its prompt (python3 Tools/backlog.py show 62). Proof shown in this conversation as command output on the final files: a before and after table of every tension and combat track, each with edge silence of 50 ms or less and no seam by the sound-judge skill's seam numbers and its wrap picture, or named on a card to me as one that cannot be mended; every music rms in the Battlefield scene equals music.json; the calm tracks that do not fit were put to me on one card and my answer carried out; check_licences.py is clean; git log shows the work commit and the one setting 62 to done. Stop as well when BLOCKED 62 is printed with its reason, or after 20 turns.`
```text
Backlog item 62 in /Users/sige/starforge: Music loop seams, levels and the calm pool. Read item 62 with python3 Tools/backlog.py show 62, the "Audio (audit 1)" section head of docs/backlog.md, docs/audio-audit-1.md (the sections the item names) and the area notes for View (audio playback) and Tools (audio build, music measuring).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 62, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 62's index status to in progress (<this session's title>, <date>).
The audit is an UNVERIFIED read by a low-tier Gemini model: before acting on a finding, confirm it in the code (Grep, then read a range) or by a fresh measurement, and write into item 62 which findings held, which did not and why. Re-measure every track first. Trim or re-encode the loop edges, level the quiet tracks, and propose replacements for the calm tracks that do not fit (new tracks through item 36, licence rules; ask the author by card before dropping a track). Menu music and night ducking only if 63 is not running.
Checks: /usr/bin/python3 Tools/measure_music.py on every changed track (edge silence, rms, peak) before and after; the Battlefield's music guids and rms values equal music.json; python3 Tools/check_licences.py.
Work by the project's rules (licences, lore, verify-change, Definition of done; nothing can be listened to from the agent's side: measure); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 62 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 62: <shas>; check: <named check + number>; findings held <k of m>; open: <items or none>" (or "BLOCKED 62: <why>").
```

### 63. A mixer: buses, limiter, ducking, panning, zoom
Opus 5.5 · high.

Relations: needs none; never beside 60, 61, 64, 65 (the `View/AudioDirector.cs` items); before 55.
```text
Backlog item 63 in /Users/sige/starforge: A mixer: buses, limiter, ducking, panning, zoom. Read item 63 with python3 Tools/backlog.py show 63, the "Audio (audit 1)" section head of docs/backlog.md, docs/audio-audit-1.md (the sections the item names) and the area notes for View (audio playback) and Tools (audio build, music measuring).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 63, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 63's index status to in progress (<this session's title>, <date>).
The audit is an UNVERIFIED read by a low-tier Gemini model: before acting on a finding, confirm it in the code (Grep, then read a range) or by a fresh measurement, and write into item 63 which findings held, which did not and why. Read the unity:audio-setup-mixers and unity:optimize-audio skills as reference (the queue rules win). The mixer asset must come from a generator or be committed with its .meta; the settings sliders go through MenuData/GameSettings.
Checks: peak at the listener in a large Mech fight under the limit (burst capture), a loop's pan with its source left and right, ducking depth under mechRadio and the bell, the audio CPU cost in the profiler before and after; reviewer at default effort.
Work by the project's rules (licences, lore, verify-change, Definition of done; nothing can be listened to from the agent's side: measure); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 63 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 63: <shas>; check: <named check + number>; findings held <k of m>; open: <items or none>" (or "BLOCKED 63: <why>").
```

### 64. Missing sound cues and creature foley
Opus 5.5 · high.

Relations: needs none; never beside 60, 61, 63, 65 (the `View/AudioDirector.cs` items); before none.
```text
Backlog item 64 in /Users/sige/starforge: Missing sound cues and creature foley. Read item 64 with python3 Tools/backlog.py show 64, the "Audio (audit 1)" section head of docs/backlog.md, docs/audio-audit-1.md (the sections the item names) and the area notes for View (audio playback) and Tools (audio build, music measuring).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 64, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 64's index status to in progress (<this session's title>, <date>).
The audit is an UNVERIFIED read by a low-tier Gemini model: before acting on a finding, confirm it in the code (Grep, then read a range) or by a fresh measurement, and write into item 64 which findings held, which did not and why. Third-party sounds first (CC0/CC-BY, registered in fetch_assets.py, THIRD-PARTY.md and the README in the same change); the lore skill before deciding what an event should sound like. The Pathfinder flare needs a GameWorld.Event (UnitView never writes the Unit).
Checks: a trial that raises each event once and counts one cue per event; centroid and under-120 Hz share of every new sound (Tools area notes); python3 Tools/check_licences.py; reviewer at default effort.
Work by the project's rules (licences, lore, verify-change, Definition of done; nothing can be listened to from the agent's side: measure); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 64 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 64: <shas>; check: <named check + number>; findings held <k of m>; open: <items or none>" (or "BLOCKED 64: <why>").
```

### 65. Rain and night ambience
Sonnet 5.5 · high.

Relations: needs none; never beside 60, 61, 63, 64 (the `View/AudioDirector.cs` items); before none.
```text
Backlog item 65 in /Users/sige/starforge: Rain and night ambience. Read item 65 with python3 Tools/backlog.py show 65, the "Audio (audit 1)" section head of docs/backlog.md, docs/audio-audit-1.md (the sections the item names) and the area notes for View (audio playback) and Tools (audio build, music measuring).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 65, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 65's index status to in progress (<this session's title>, <date>).
The audit is an UNVERIFIED read by a low-tier Gemini model: before acting on a finding, confirm it in the code (Grep, then read a range) or by a fresh measurement, and write into item 65 which findings held, which did not and why. Third-party sounds first (licence rules). The synthesised birds, wind, water and fire are item 56's, not this one's.
Checks: rain bed level against rain intensity in a trial, no day bird on a night map; python3 Tools/check_licences.py.
Work by the project's rules (licences, lore, verify-change, Definition of done; nothing can be listened to from the agent's side: measure); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 65 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 65: <shas>; check: <named check + number>; findings held <k of m>; open: <items or none>" (or "BLOCKED 65: <why>").
```

### 56. Ambient sound and effects (Stable Audio Open small)
Opus 5.5 · medium. Needs the author's Hugging Face token (he stores it himself). 65 already leaves the synthesised birds, wind, water and fire beds to this item; impacts and steps overlap 64: take 64 first or settle who makes which sound.

Relations: needs none; never beside none; before none.
```text
Backlog item 56 in /Users/sige/starforge: ambient beds and effects from Stable Audio Open small. Read items 56, 64, 65, 67 with python3 Tools/backlog.py show N (one call each) and the area notes for Tools (audio build, music measuring).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 56, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 56's index status to in progress (<this session's title>, <date>).
Ask the author by card first whether his token and the licence registration are in place; if not, report BLOCKED. Then the trial plan in the item: impacts, a walker's step, forge, moor wind, distant battle at seed 1000; judge by the audio notes' centroid and under-120 Hz share and the sound-judge skill; register each kept sound.
Checks: the kept sounds' numbers and the sound-judge verdicts, python3 Tools/check_licences.py (the licence recorded in THIRD-PARTY.md, the sounds listed as our own in check_licences.py's OWN), no output used to train another model.
Work by the project's rules (licences (the Stability AI Community License is outside the CC0/CC-BY rule: the author's explicit word first), verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 56 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 56: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 56: <why>").
```

## Bugs, performance, platform, maintenance

### 38. WASD panning sometimes stops (windowed)
Done (d1863bd, ad7f2e1): no prompt.

### 39. More fps without losing quality
Opus 5.5 · xhigh. Ongoing: one round a session. The one long-run holder while it runs.

Relations: needs none; never beside none; before none.
```text
Backlog item 39 in /Users/sige/starforge, one round: More fps without losing picture quality. Read item 39 with python3 Tools/backlog.py show 39, docs/performance.md, docs/measurements.md, the area notes for Game (baselines, adaptive resolution), Shaders and View, and invoke the measure-performance skill before any number.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 39, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: add this session's title and the date to 39's status (it stays open (ongoing) between rounds).
Read the newest baseline in docs/measurements.md; if Unity or the content changed since, take fresh ones first, on the built player with -sfplay and -sfmute, seed 1000, pmset -g batt recorded, caffeinate running. Then profile, pick the largest frame-time cost that costs no picture quality, change one thing, and compare in alternating pairs (averages and the render scale). The bar is 33 fps; spare frames go into render scale. A change that lowers quality is not taken. Foreground fps runs wait until the author says he is away; if unsure whether he is at the Mac, ask by card.
Checks: the benchmark pairs with their numbers, the shimmer burst if anything on screen changed, the gallery set diffed for unchanged quality; records go to docs/measurements.md, new targets to the Game area notes; reviewer at default effort (xhigh if World or AI code changed).
Work by the project's rules (verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md and docs/measurements.md with only your hunks); say in item 39's text what this round gained; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 39 round: <shas>; check: <fps before -> after, scale, preset>; open: <next candidates>" (or "BLOCKED 39: <why>").
```

### 40a. Windows build: cross-build from this Mac
Sonnet 5.5 · high.

Relations: needs none; never beside none; before none.
```text
Backlog item 40 in /Users/sige/starforge, first part: cross-build a Windows player from this Mac. Read item 40 with python3 Tools/backlog.py show 40, docs/building.md and the area notes for Editor and Shaders.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 40, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 40's index status to in progress (<this session's title>, <date>).
Decided: Windows ships too, Mono on both platforms; the author has a Windows PC to test on. Check that the Editor has Windows Build Support (Mono); if it is missing, ask the author by card (installing it is his step in Unity Hub). Add a build menu entry beside the macOS one, build the Windows player (git-ignored under Builds/), and list what is Mac-only in the runtime (grep for /usr/bin, UNITY_STANDALONE_OSX, Metal-only pragmas; shaders must compile for D3D11/12 and Vulkan). Write the author short test steps (what to copy, how to start it, the -sf flags to try, what to send back: the player log, the benchmark file, screenshots) into docs/building.md.
Checks: the build finishes with 0 errors, the shader compile log has no failed variants for D3D, and the macOS build still builds; say plainly that nothing was run on Windows.
Work by the project's rules (licences, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); 40 stays in progress with "cross-build done (<work sha>)" in its text; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 40 cross-build: <shas>; check: build 0 errors, <size>; open: the author tests on his PC" (or "BLOCKED 40: <why>").
```

### 40b. Windows build: fixes from the author's test
Opus 5.5 · high. After the author has run 40a's build on his PC.

Relations: needs 40a; never beside none; before 98.
```text
Backlog item 40 in /Users/sige/starforge, second part: fix what the author's Windows test found. Read item 40 with python3 Tools/backlog.py show 40, docs/building.md, the author's test results (he gives the paths or pastes them) and the area notes for the areas the faults fall in.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 40, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: confirm 40's index status reads in progress and add this session's title.
Fix each reported fault platform-neutrally (Mac-only calls behind a test flag or #if UNITY_STANDALONE_OSX; no Metal-only shader pragmas; no runtime code generation; paths and save folders through Unity's APIs). What cannot be checked from this Mac goes back to the author as a short re-test list on a card with a fresh build.
Checks: the macOS behaviour unchanged by the named check of each touched area, both players build with 0 errors, a Quick evaluation if World or AI code changed; reviewer at default effort (xhigh for AI or World).
Work by the project's rules (licences, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then, once the author's re-test passes, a follow-up commit setting 40 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 40 fixes: <shas>; check: <named check + number>; open: <re-test items or none>" (or "BLOCKED 40: <why>").
```

### 41. Engine and tool upgrades
Done: no prompt (the Unity 7 part is parked; the baselines are taken in 39's first round).

### 49. Editor queue: the orchestrator/PM comes first

Dropped (2026-12-20, the orchestrator is retired): no prompt.

### 66. CI: a compile check on every push
Sonnet 5.5 · high. No Editor.

Relations: needs none; never beside none; before none.
```text
Backlog item 66 in /Users/sige/starforge: a compile check in CI on every push. Read item 66 with python3 Tools/backlog.py show 66, docs/project-audit-gemini-1.md (finding 2.5), .github/workflows/licences.yml, Tools/offline_compile.py and the Tools area notes.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 66, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 66's index status to in progress (<this session's title>, <date>).
Feasibility first: read Unity's own pages on licences for CI (a Personal licence's terms) and GameCI's docs, and whether Unity's reference assemblies may be committed to a public repo; write what you found, with sources, into item 66. Put the choice to the author on an AskUserQuestion card (GameCI with his licence secret, another way, or drop). Build only on his answer; he adds any secret himself, and nothing secret goes into the repo.
Checks: on a branch the author agrees to push, a deliberate compile error fails the job and the clean tree passes; never push main unasked.
Work by the project's rules (Definition of done); ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then set 66 to done (<work sha>, <date>) or dropped (<reason>); no push without his word.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 66: <shas>; check: <result>; open: <items or none>" (or "BLOCKED 66: <why>").
```

### 67. Let Claude "listen": a sound-judging skill
Done (a82df9b): no prompt.

### 69. Unity 6.7: shader variants, the player's look, baselines
Done (3b05780): no prompt.

### 70. Unity 6.7 rendering options: MetalFX Spatial, GTAO, AgX
Done (852ee11 + 5ec66ff): no prompt.

### 71. Real-time bounce light (Surface Cache GI)
Dropped: no prompt.

### 72. Unity 7 readiness: CoreCLR
Done (f97b036): no prompt.

### 77. Statics marked for CoreCLR (Unity 7 step 1)
Done (3d12a7f): no prompt.

## Audits and research

### 42. Full project audit (delta)
Opus 5.5 · ultracode (`/effort ultracode`: its parts in parallel read-only subagents). Read-only; no Editor.

Relations: needs none; never beside none; before none.
```text
Backlog item 42 in /Users/sige/starforge: a read-only audit of what changed since the 2026-12-08 audit. Read item 42 with python3 Tools/backlog.py show 42 and the findings of the 2026-12-08 audit (session "Game audit and improvement proposals": ask the author where its report is).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 42, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 42's index status to in progress (<this session's title>, <date>).
Edit no code. Take the commits since 2026-12-08 (git log) and audit that delta: the AI invariants, UnitView never writing to the Unit, rules against docs/gameplay.md and the README, area notes against the code they describe, licences (python3 Tools/check_licences.py --offline, then the full run), dead code, statics a trial could leave, platform-neutral runtime code. Fan the parts out to parallel read-only subagents (ultracode); the scout agent for areas with 1k+ line files. Each finding gets file:line, a severity and a proposed owner; say which earlier findings are still open.
Output: a short report under docs/ or as the closing message (ask the author by card which), and each finding that is real work added at the end of docs/backlog.md with the next free number, an index row, a model column and a prompt in docs/backlog-prompts.md.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 42 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 42: <shas>; check: <n> commits audited, <n> findings, check_licences <result>; open: <new item numbers>" (or "BLOCKED 42: <why>").
```

### 43a. RTS reviews: the reads
Sonnet 5.5 · medium, ultracode (a read-only sweep that splits into independent parts). No Editor.

Relations: needs none; never beside none; before none.
```text
Backlog item 43 in /Users/sige/starforge, first part: read about fifty reviews of RTS games. Read item 43 with python3 Tools/backlog.py show 43 and README.md for what Quenchstone is.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 43, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 43's index status to in progress (<this session's title>, <date>).
Read about fifty reviews, players' and critics', across old and new RTS games, well-loved and disliked, with single-player and AI-opponent games weighted up (Quenchstone has no multiplayer). For each: the game, the source URL, what is praised, what is hated, in your own words; no long quotes (at most a short phrase, attributed). Small search errands may go to the gemini skill. Send nothing about this project or its author to any outside service. Write the notes to one file outside Assets/ (name its path in DONE); they are working material for 43b, not a deliverable.
Commit only your files if the notes are to be kept (ask the author; default: not committed, left under Art/Source/staged/); the status stays in progress; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 43 reads: <n> reviews, notes at <path>; open: synthesis (43b)" (or "BLOCKED 43: <why>").
```

### 43b. RTS reviews: synthesis and audit of the game
Opus 5.5 · high. No Editor.

Relations: needs 43a; never beside none; before none.
```text
Backlog item 43 in /Users/sige/starforge, second part: turn the review notes into an audit of Quenchstone. Read item 43 with python3 Tools/backlog.py show 43, the notes file the 43a session left (its path is in 43a's DONE line), README.md and docs/gameplay.md, docs/ai.md, docs/mechs.md. Before adding items use backlog.py find and next.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 43, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: confirm 43's index status reads in progress and add this session's title.
Distil what players praise and hate into one list, then audit the game against it from the docs (use the scout agent where the docs do not answer): what Quenchstone already does well, what it does badly, what it lacks. Check each proposal against the backlog first (many are there) and against the author's settled calls (do not re-propose what the memory or the backlog marks decided). Output: a report under docs/ and new backlog items at the end of docs/backlog.md, each with the next free number, an index row, a model column and a prompt in docs/backlog-prompts.md. The report feeds 45 and 46.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 43 to done (<work sha>, <date>); clean up the notes file if nothing reads it again; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 43: <shas>; check: <n> findings, <n> new items; open: <new item numbers>" (or "BLOCKED 43: <why>").
```

### 44. GDPR and EU cookie law check
Sonnet 5.5 · high. No Editor.

Relations: needs none; never beside none; before 99.
```text
Backlog item 44 in /Users/sige/starforge: a GDPR and ePrivacy (cookie law) check. Read item 44 with python3 Tools/backlog.py show 44, SECURITY.md and docs/store-draft.md.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 44, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 44's index status to in progress (<this session's title>, <date>).
Establish facts first: what the game stores (saves, the service record, the AI's memory of the player, the Season, settings, logs, and where), and whether anything is sent over the network (grep the runtime code and Packages/manifest.json for web requests, analytics, crash reporting, Unity services; say what Unity itself may send from a player build). Then the pages: the GitHub repo and the planned itch.io page (item 45). Read the current official texts and guidance rather than answer from memory, and cite them. Write a short note under docs/ (what is stored, what is sent, what applies, the gaps, a proposed privacy line for the store page and the README) and fix small gaps; a gap that is real work becomes a backlog item. Say plainly that this is a technical check, not legal advice.
Checks: the grep results listed in the note with file:line; a player run's network use only while the author is away or when he starts it.
Work by the project's rules (verify-change, Definition of done); ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 44 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 44: <shas>; check: network calls found <n>, stored data <list>; open: <items or none>" (or "BLOCKED 44: <why>").
```

## Release and process

### 45. A normal game, not an experiment
Opus 5.5 · high.

Relations: needs 97; needs later 98, 99 (before the page goes public); never beside 9b, 31a, 31b, 35, 48, 94, 96b (menu files, if the menus change); before 46.
```text
Backlog item 45 in /Users/sige/starforge: put the game on a product footing. Read item 45 with python3 Tools/backlog.py show 45, README.md, docs/store-draft.md, docs/building.md, SECURITY.md, and the reports of items 43 and 44 if they exist.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 45, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 45's index status to in progress (<this session's title>, <date>).
Decided by the author: an itch.io page, version 0.x. Scope: a version number shown in the game and a changelog; a release build configuration without the -sf test flags (the test builds keep them) and with the cheat as the author's scope note says; a downloadable build; the store page text from docs/store-draft.md; README and repo description wording that presents a game. Every third-party credit stays (check_licences.py). Creating the itch.io account or page, uploading and anything public is the author's own step: prepare the files and the text, and give him the steps. Outward-facing wording follows the lore's writing rules.
Checks: the release build starts and ignores each -sf flag (a muted, unraised player run), the test build still honours them, python3 Tools/check_licences.py, the version string read back from the build; reviewer at default effort.
Work by the project's rules (licences, lore, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 45 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 45: <shas>; check: <named check + number>; open: the author's steps on itch.io, <other items or none>" (or "BLOCKED <n>: <why>").
```

### 46. Guerrilla marketing plan
Opus 5.5 · medium. No Editor.

Relations: needs 45, 97; needs later 99 (nothing is published before it); never beside none; before none.
```text
Backlog item 46 in /Users/sige/starforge: write the low-cost marketing plan. Read item 46 with python3 Tools/backlog.py show 46, then README.md and docs/store-draft.md.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 46, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 46's index status to in progress (<this session's title>, <date>).
Scope: a plan only (where to post, what to show, a calendar); nothing is posted without the author's OK. Outward-facing wording follows the lore's writing rules.
Checks: every channel in the plan has its rules read and linked, and each claim about the game matches README.md and docs/gameplay.md.
Commit: checkpoint skill, only your files and hunks, then set 46 to done (<work sha>, <date>); no push.
End with "DONE 46: <shas>; check: <channels checked>; open: <items or none>" (or "BLOCKED 46: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 47. Project-manager session and backlog workflow
Done: no prompt.

### 68. Faster evaluations, same results
Done (f3713c2, fd39a33, 9e52396, f8699ba): no prompt.

### 73. Per-frame garbage in a Mech fight
Done (32ea4ae): no prompt.

### 76. Audio re-check with the sound-judge skill
Done (6c448b9920): no prompt.

### 78. No Mech that looks like it has a human head
Done (1f9dec3): no prompt.

### 79. Reuse the defence study game's third-person parts
Done (c7d57ac): no prompt.

### 80. A mechanical check of the AI invariants
Done (829cfb6): no prompt.

### 81. The Commander reads ore only as it last saw it
Opus 5.5 · xhigh, reviewer xhigh.

Relations: needs none; never beside 2, 3, 4, 7, 8, 9b, 11, 12, 14, 22, 23b, 31a, 32b, 34, 53, 85, 86, 88, 89 (every `Scripts/AI` writer); before none.

Goal: `/goal Backlog item 81 is finished by its prompt (python3 Tools/backlog.py show 81). Proof shown in this conversation as command output on the final code: grep -c "LEAK (backlog 81)" Tools/ai_invariants/ai_invariants.txt prints 0, no other allow line was added, and python3 Tools/ai_invariants/controls.py passes; BugTrials.DryExpand, MinedOutStall and LongMatchThinStallMap each print a result that meets the target quoted from the AI notes; one Quick, run once, is reported against its baseline; the reviewer's verdict is not CHANGES REQUIRED; git log shows the work commit and the one setting 81 to done. A trial that misses its target is fixed or reported, never rerun unchanged and never loosened. Stop as well when BLOCKED 81 is printed with its reason, or after 25 turns.`
```text
Backlog item 81 in /Users/sige/starforge: the Commander reads ore only as it last saw it (80's check lists three fogged-ore leaks). Read item 81 with python3 Tools/backlog.py show 81 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and the backlog's "Never in parallel" list (python3 Tools/backlog.py parallel <running> 81), add your line with `touches: Scripts/AI (Commander, Perception)`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 81's index status to in progress (<this session's title>, <date>).
Scope: MapMinedOut, ExpansionSite and ExploredOre read ore as last seen (the author's card 2026-12-20); the minor and legacy-guild reads stay as they are. AI invariants apply; Editor only through queue.py.
Checks: the three LEAK (backlog 81) lines removed from Tools/ai_invariants/ai_invariants.txt and the staged submit passes; BugTrials.DryExpand, MinedOutStall, LongMatchThinStallMap to the AI notes' targets; a Quick at baseline; reviewer xhigh.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 81 to done (<work sha>, <date>); no push.
End with "DONE 81: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 81: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 82. Fix backlog issues: drift, stale prompts, contradictions and linter gaps
Done (512a75b): no prompt.

### 83. Harden `Tools/fps_batch.py` (dry-run mutations, atomic writes, player teardown, probes, `--selftest`)
Sonnet 5.5 · medium. Created by Gemini Helium (2026-12-21). High priority. No Editor. Free beside game-code items.

Relations: needs none; never beside none; before none.

Goal: `/goal Backlog item 83 is finished by its prompt (python3 Tools/backlog.py show 83). Proof shown in this conversation as command output on the final script: each of the audit's findings 1-7 is listed as fixed or as already gone from today's Tools/fps_batch.py; py_compile exits 0; --selftest exits 0 and has a case for each finding fixed; --dry-run exits 0 and a listing of Builds/fps_batch_2026-12 with sizes and times is the same before and after; git diff shows CPU_OK and the load limits unchanged; backlog.py lint has 0 errors; git log shows the work commit and the one setting 83 to done. Stop as well when BLOCKED 83 is printed with its reason, or after 15 turns.`
```text
Backlog item 83 in /Users/sige/starforge (created by Gemini Helium, priority): apply the proposed fixes and --selftest to Tools/fps_batch.py from docs/fps-batch-audit-gemini-helium-1.md. Read item 83 with python3 Tools/backlog.py show 83 and read docs/fps-batch-audit-gemini-helium-1.md.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 83, add your line with `touches: Tools/fps_batch.py`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 83's index status to in progress (<this session's title>, <date>).
Scope: implement items 1–7 from docs/fps-batch-audit-gemini-helium-1.md in Tools/fps_batch.py (make --dry-run read-only; atomic JSON/text writes and single .meta.json write in --fake; bounded stop_player() and exception teardown, rc/locked_end/batt_end metadata, taint on non-zero exit, timeout on open -a; collision-safe archive_path() and void_pair(); timeout/error guards in sh(), None-safe load1(), JSON-parsed parse_screen_locked() matching Tools/preflight.py; clean exit 2 on missing DLL, mkdir/close lane lock, skip caffeinate in --fake; add --selftest in a temp dir with quiet_reason/front_name stubbed). Do NOT change CPU_OK, the 1.5 load1 threshold, or taint on locked screens. Do NOT touch the three unrelated findings in the report's bottom section.
Checks: python3 -m py_compile Tools/fps_batch.py; python3 Tools/fps_batch.py --selftest (exit 0); python3 Tools/fps_batch.py --dry-run (exit 0, Builds/fps_batch_2026-12/ untouched).
Commit: checkpoint skill, Tools/fps_batch.py and your backlog hunks only, then set 83 to done (<work sha>, <date>); no push.
End with "DONE 83: <shas>; check: <py_compile, selftest count, dry-run>; open: <items or none>" (or "BLOCKED 83: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 84. Remove 4 unused stdlib imports in `Tools/*.py`
Done (2026-12-21; done by Gemini, needs review): no prompt.

### 85. Less smoke, unlocked at the Armory, and playable inside it
Opus 5.5 · xhigh, reviewer xhigh.

Relations: needs none; never beside 2, 3, 4, 8, 10, 11, 14, 15, 17, 23b, 31a, 32b, 34, 53, 81, 86, 87b, 88 (`AI/Commander.cs`, roster and `FXDirector` items); before none.
```text
Backlog item 85 in /Users/sige/starforge: smoke is rarer, unlocked at the Armory, and a fight inside it can be read and played. Read item 85 with python3 Tools/backlog.py show 85 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 85, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 85's index status to in progress (<this session's title>, <date>).
Scope: open with one card on the item's three open points. Decided (2026-12-22): less smoke, and a side researches it (Armory) before its units use it. The silhouette comes from last-known information only, for the player and the AI alike. Out of scope: 14 part (b), the research house (34).
Checks: the item's smoke trial, both sides; the AI-invariants check; a Full evaluation (only while the author is away); reviewer at effort xhigh.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 85 to done (<work sha>, <date>); no push.
End with "DONE 85: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 85: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 86. Artillery
Opus 5.5 · xhigh.

Relations: needs none; never beside 2, 3, 4, 5b, 8, 10, 11, 23b, 31a, 32b, 34, 53, 81, 85, 88 (roster and `AI/Commander.cs` items); before none.
```text
Backlog item 86 in /Users/sige/starforge: the game has artillery that fires from behind the line at what others spot. Read item 86 with python3 Tools/backlog.py show 86 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 86, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 86's index status to in progress (<this session's title>, <date>).
Scope: open with a design card (new unit, Mauler role or off-map fire; spotting; set-up; warning; counters), then build what he picks. Rules in World, look in View, the Commander builds and uses it by the same orders.
Checks: the duel table, the spotting check and a Full evaluation named in the item; reviewer at effort xhigh.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 86 to done (<work sha>, <date>); no push.
End with "DONE 86: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 86: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 87. Physics realism: audit, then the picks
Opus 5.5 · high. Stage a is read-only on the code.

Relations (a): needs none; never beside none; before none.

Relations (b): needs 87a; never beside 14, 15, 17, 25, 26, 85 (the `FXDirector` set and the rig); before none.
```text
Backlog item 87 in /Users/sige/starforge: what moves in the game behaves as if it had weight. Read item 87 with python3 Tools/backlog.py show 87 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 87, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 87's index status to in progress (<this session's title>, <date>).
Scope: stage a first: the audit list (vehicles, bodies and blasts, shells and debris), then stop at a card where the author picks; stage b builds only the picks. Do not redo 20, 50 or the tree felling.
Checks: every moving class listed with a number or a frame; a before/after trial for each pick; one fps pair at the end (only while the author is away).
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 87 to done (<work sha>, <date>), or name the finished stage; no push.
End with "DONE 87: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 87: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 88. Squads sometimes do something clever
Opus 5.5 · xhigh, reviewer xhigh.

Relations: needs none; never beside 2, 3, 4, 8, 11, 23b, 31a, 32b, 34, 53, 81, 85, 86, 90 (World combat and morale, `AI/Commander.cs`); before none.
```text
Backlog item 88 in /Users/sige/starforge: a squad now and then pulls off something clever on its own. Read item 88 with python3 Tools/backlog.py show 88 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 88, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 88's index status to in progress (<this session's title>, <date>).
Scope: propose the tricks and their rate on one card, then build. Decided (2026-12-22): unexpected tactics, not idle life. Rare, both sides alike, only from what the side sees, never against an order, its own random stream.
Checks: `TacticalTrials` as before, a trial forcing each trick, tricks per match counted, a Full evaluation (only while the author is away); reviewer at effort xhigh.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 88 to done (<work sha>, <date>); no push.
End with "DONE 88: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 88: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 89. A disrespected knight may leave the field
Opus 5.5 · high, reviewer xhigh.

Relations: needs none; never beside 7, 8, 9b, 11, 12, 14, 22, 32b, 81 (`AI/MechBrain.cs` items); before none.
```text
Backlog item 89 in /Users/sige/starforge: a knight petitioned with disrespect may, rarely, leave the battle for good. Read item 89 with python3 Tools/backlog.py show 89 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 89, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 89's index status to in progress (<this session's title>, <date>).
Scope: one card first: what counts as disrespect, the chance, a warning, how he goes, whether another may be raised. Decided (2026-12-22): he leaves for good. The same rule for both sides. His words through the `lore` skill.
Checks: `PetitionTrials` extended as the item says, `BayEdgeCases`, a Quick evaluation; reviewer at effort xhigh.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 89 to done (<work sha>, <date>); no push.
End with "DONE 89: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 89: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 90. Flight spreads: those who run embolden others
Opus 5.5 · high, reviewer xhigh. May run inside the morale round (7 + 12 + 22).

Relations: needs none; never beside 88 (combat and morale files); before none.
```text
Backlog item 90 in /Users/sige/starforge: a soldier who runs can carry shaken comrades with him, within a cap. Read item 90 with python3 Tools/backlog.py show 90 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 90, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 90's index status to in progress (<this session's title>, <date>).
Scope: one card first: confirm the reading (flight spreads) and the cap. Veterans of rank 2 still stand; nothing breaks in the first five minutes; the morale random stream stays its own.
Checks: the morale trial with and without the spread against the card's numbers, a Full evaluation (only while the author is away); reviewer at effort xhigh.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 90 to done (<work sha>, <date>); no push.
End with "DONE 90: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 90: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 91. Falling trees hurt
Opus 5.5 · high, reviewer xhigh. Free beside UI, audio and docs items.

Relations: needs none; never beside none; before none.
```text
Backlog item 91 in /Users/sige/starforge: a falling trunk hurts whoever is under it. Read item 91 with python3 Tools/backlog.py show 91 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 91, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 91's index status to in progress (<this session's title>, <date>).
Scope: follow the falling-rubble rules (`World/GameWorld.Rubble.cs`) for who is spared, blame and diving clear; damage by the trunk's size and speed; a Mauler's own pushed tree and a lodged tree hurt nobody. The look of felling stays.
Checks: the felling-over-units trial in the item, `AgentPlay.FellTrial` unchanged, a Quick evaluation with deaths by trees counted; reviewer at effort xhigh.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 91 to done (<work sha>, <date>); no push.
End with "DONE 91: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 91: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 92. The lampwarden's rite for the dead
Opus 5.5 · high.

Relations: needs none; never beside 22 (celebrants); before none.
```text
Backlog item 92 in /Users/sige/starforge: when a fight has gone quiet, a lampwarden gives the dead their last light as the lore has it. Read item 92 with python3 Tools/backlog.py show 92 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 92, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 92's index status to in progress (<this session's title>, <date>).
Scope: one card: the last light only, or a burial at the wall too. Take the rite from the lore's lines the item names and invent nothing. The wounded come first; no gameplay advantage.
Checks: `WoundTrials.Field` extended as the item says, frames for the author, 0 exceptions; reviewer.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 92 to done (<work sha>, <date>); no push.
End with "DONE 92: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 92: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 93. The Mauler's front: the old shape, enhanced
Opus 5.5 · high.

Relations: needs none; never beside 95 (and whatever else exports models or runs Build step 2); before none.
```text
Backlog item 93 in /Users/sige/starforge: the Mauler's front loses its cushions: the older shape, with better detail. Read item 93 with python3 Tools/backlog.py show 93 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 93, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 93's index status to in progress (<this session's title>, <date>).
Scope: first a card with three front renders (before `90b3f9f`, after `c905ac2`, today): which parts are the cushions, which version he means. Then rebuild that front with crisp detail; outline, height and group names stay.
Checks: `check_parts.py` and `check_sweep.py` with 0 new flags, renders accepted by the author; `blender-scripting` skill.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 93 to done (<work sha>, <date>); no push.
End with "DONE 93: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 93: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 94. A lore name for "WING ACROSS"
Sonnet 5.5 · high.

Relations: needs none; never beside 45, 48 (menu files); before none.
```text
Backlog item 94 in /Users/sige/starforge: the opponent's wing has a name that belongs to the world. Read item 94 with python3 Tools/backlog.py show 94 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 94, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 94's index status to in progress (<this session's title>, <date>).
Scope: three or four candidates from the canon on one card (`lore` skill), then change every player-facing place together. Internal names and the saved preference stay.
Checks: a grep with 0 old wordings in player-facing text, a capture of the setup row at the smallest window, `LoreTrials`.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 94 to done (<work sha>, <date>); no push.
End with "DONE 94: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 94: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 95. Nano Banana 3 compared, a few textures made again
Sonnet 5.5 · high.

Relations: needs none; never beside 93 (and whatever else runs Build steps 1-2); before none.
```text
Backlog item 95 in /Users/sige/starforge: know whether Nano Banana 3 makes better art than what is committed, and replace the few pictures where it does. Read item 95 with python3 Tools/backlog.py show 95 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 95, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 95's index status to in progress (<this session's title>, <date>).
Scope: check the model's name, access and terms first (`gemini` skill), then three or four same-prompt pairs on one card; make again only what the author picks, through the existing packers. No sweep of all the art.
Checks: pairs at equal size and prompt, tile seams measured, `check_licences.py`, a capture before and after for each replaced picture.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 95 to done (<work sha>, <date>); no push.
End with "DONE 95: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 95: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 96. Prologue on Matins: a walk, a drive, a lumen service
Opus 5.5 · max (design) / Opus 5.5 · high (build). Design any time.

Relations (a): needs none; never beside none; before none.

Relations (b): needs 96a, 31a (phase 1); never beside 9b, 31a, 31b, 35, 45, 48 (menu files); before none.
```text
Backlog item 96 in /Users/sige/starforge: a skippable prologue on Matins that comes before "Since the Lift". Read item 96 with python3 Tools/backlog.py show 96 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 96, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 96's index status to in progress (<this session's title>, <date>).
Scope: design stage only: route, length, what is taught, what the lore tells, what is built, ending in cards; no code. Lore additions for Matins need his OK. The real places are not named in any committed file (project memory `matins-prologue-places`, or ask him). Map data only after its licence is checked.
Checks: every open point of the item answered by card and the design written under `docs/campaign/`, without the real town's name.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 96 to done (<work sha>, <date>), or name the finished stage; no push.
End with "DONE 96: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 96: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 97. A licence that lets only us sell it
Opus 5.5 · high. Docs and one Tools script only.

Relations: needs none; never beside none; before 45, 46, 98, 99.
```text
Backlog item 97 in /Users/sige/starforge: the licence the author wants: source public, only he may sell. Read item 97 with python3 Tools/backlog.py show 97 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 97, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 97's index status to in progress (<this session's title>, <date>).
Scope: first the read-only recheck the item requires (where would more permissive usage give a better asset or result than what we have; CC-BY first), then a short comparison and one card: which licence, how non-commercial assets fit a game he may sell (they cannot ship in it), and the shortlist. Change and swap nothing before the card. MIT copies already out stay MIT.
Checks: `check_licences.py` passes and fails on a planted breach; a grep with 0 stale licence claims for our own work (third-party entries stay).
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 97 to done (<work sha>, <date>); no push.
End with "DONE 97: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 97: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 98. Signed downloads and installers, macOS and Windows
Opus 5.5 · high.

Relations: needs 97; needs later 40 (the Windows half; the macOS half can go first); never beside none; before 45, 99.
```text
Backlog item 98 in /Users/sige/starforge: players download a signed game that macOS and Windows open without a warning. Read item 98 with python3 Tools/backlog.py show 98 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 98, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 98's index status to in progress (<this session's title>, <date>).
Scope: first a card with prices and choices from the vendors' own pages. The author makes the accounts and holds the keys; never ask for a key, never commit one. Then the build steps and docs/building.md.
Checks: `spctl --assess` and `stapler validate` on the downloaded app; `signtool verify /pa`, install and uninstall on the author's Windows PC.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 98 to done (<work sha>, <date>); no push.
End with "DONE 98: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 98: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 99. Final licence and legal review before release
Opus 5.5 · xhigh. The last step before anything is published.

Relations: needs 44, 97, 98; never beside none; before 45, 46.
```text
Backlog item 99 in /Users/sige/starforge: nothing ships whose rights are not checked and written down. Read item 99 with python3 Tools/backlog.py show 99 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 99, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 99's index status to in progress (<this session's title>, <date>).
Scope: read what is in the built player, not only the tree, against each source's terms; the name, the store page, generated content, privacy (44) and our licence (97). Then `reviewer` reads it again on its own. State what a lawyer should see.
Checks: `check_licences.py` online, every shipped file traced to a register line, every finding fixed or on a card.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 99 to done (<work sha>, <date>); no push.
End with "DONE 99: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 99: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 100. Backlog skill: dependencies in the prompt, list upkeep, research first
Done (ec35eab): no prompt.

### 101. Every task starts with research
Done (d10b3b6): no prompt.

### 102. Does "look before you make" pay? The re-check after 10 sessions
Sonnet 5.5 · medium. Docs only; not before `python3 Tools/look_first.py` counts 10 sessions since the rule.

Relations: needs none; never beside none; before none.
```text
Backlog item 102 in /Users/sige/starforge: decide from numbers whether the "look before you make" rule stays. Read item 102 with python3 Tools/backlog.py show 102.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 102, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: run python3 Tools/look_first.py; under 10 sessions since the rule, stop and say BLOCKED. Else set 102's index status to in progress (<this session's title>, <date>).
Scope: its two halves against the baseline (docs/measurements.md, Process), with and without --strong, --list for outliers, --asks and the `Looked` lines since (git log -p: messages and docs/backlog.md's history) read by hand. Then one card: keep, reword or drop the CLAUDE.md line, with the numbers. Do only what he picks.
Checks: the numbers recorded beside the baseline; python3 Tools/backlog.py lint.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 102 to done (<work sha>, <date>); no push.
End by updating your SESSION_TABLE.md line and closing your message with "DONE 102: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 102: <why>").
```
