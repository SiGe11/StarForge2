# Backlog session prompts (samples)

One sample prompt per **session** of [backlog.md](backlog.md), written 2026-12-09. They are
samples: the session the author asks (the `pm-session` skill; no orchestrator since 2026-12-20) brings a prompt up to
date when it hands the item out, and the author pastes it into a new Code session in
`/Users/sige/starforge` with the model and effort named above it. The shape and what makes a good
prompt: the `backlog` skill, section 3; `python3 Tools/backlog.py show N` prints an item's entry.

- **Cut per session, not per number** (the author's card, 2026-12-09): items the audit merges
  share one prompt (19+20+16, 7+12+22, 9+10, 31 phase 1 + 11, 31 phase 2 + 30);
  a merged item's entry points to its host. Staged items have one prompt per stage (a, b, c).
  Parked items (33, 37) have a prompt marked parked. A done item keeps its heading over `Done (<sha>): no prompt.` (the index decides).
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
- **Every live prompt has a `Research first` line** (the author's card, 2026-12-23), except known fixes and items that are research themselves
  (40b, 42, 43, 44, 46, 60, 61, 62, 99, 102).
- **A `Goal:` line** (62, 61 so far) is another way to start the session: paste it from `/goal` on, as the whole first
  message, instead of the block (it tells the session to read the block). When an item gets one: the `backlog` skill, section 3.
- Placeholders the session fills: `<this session's title>`, `<date>`, `<work sha>`.
- A new backlog item gets its prompt here in the same change (next free number, same shape).

## Session map

| Session | Items | Model · effort | Editor | Heavy run |
|---|---|---|---|---|
| 2 | Heavy bomber | Opus 5.6 · high | yes | Full eval |
| 3 | Light tank | Opus 5.6 · high | yes | Full eval |
| 4 | Engineer | Opus 5.6 · high | yes | Full eval |
| 5a / 5b | Field works: design / build | Opus 5.6 · xhigh / Opus 5.6 · high | no / yes | 5b: Full eval |
| 6 | Hover units over deep water | Opus 5.6 · high | yes | Full eval |
| 7 | Morale round: 7 + 12 + 22 | Opus 5.6 · high, reviewer xhigh | yes | Full eval |
| 9a / 9b / 9c | Mech mode: design (done) / build, three sessions / parts (10) | Opus 5.6 · xhigh / Opus 5.6 · high / Opus 5.6 · high | no / yes / yes | 9b: Full eval after build 3, fps after build 1 |
| 14 | Mech spots through smoke (part b) | Opus 5.6 · high | yes | Quick eval |
| 17 | Air dogfights | Opus 5.6 · high, reviewer xhigh | yes | Full eval |
| 23a / 23b | Walls and AI base layout: design / build | Opus 5.6 · xhigh / Opus 5.6 · high | no / yes | 23b: Full eval |
| 24 | Natural cover and ruins | Opus 5.6 · high | yes | baselines after |
| 31c | Campaign: levels (31a, 31b done) | Opus 5.6 · high | yes | none |
| 32b | General alliances, 2 v 2: build, eight sessions (32a done) | Opus 5.6 · xhigh (builds 1, 3, 4), high (2, 5-8) | yes | Full eval at builds 1, 4, 8; benchmark at 3, 4 |
| 33 | Multiplayer feasibility note (parked) | Opus 5.6 · high re-check (scouts), then xhigh | no | none |
| 34b | Research: build, three sessions (34a done) | Opus 5.6 · high (builds 1, 2), medium (3) | yes | Full eval and league after build 2, fps pair after build 3 |
| 35 | Books readable in the game | Opus 5.6 · medium | yes | none |
| 36 | More music | Sonnet 5.6 · medium | short | none |
| 37 | Own music experiment (parked) | Opus 5.6 · medium | no | none |
| 39 | More fps | Opus 5.6 · high | yes | benchmarks |
| 40a / 40b | Windows: cross-build / fixes | Opus 5.6 · medium | yes | player build |
| 42 | Delta audit | Opus 5.6 · high, with scouts | no | none |
| 43a / 43b | RTS reviews: reads / synthesis | Sonnet 5.6 · medium / Opus 5.6 · high | no | none |
| 46 | Guerrilla marketing plan | Opus 5.6 · medium | no | none |
| 48 | Tooltips and learn-to-play hints | Opus 5.6 · medium | yes | none |
| 53 | AI building rings, home defence reach | Opus 5.6 · high, reviewer xhigh | yes | Macro x5, Quick |
| 55 | Mech voices (units later) | Opus 5.6 · medium | yes | none |
| 56 | Ambient sound (Stable Audio Open small) | Sonnet 5.6 · medium | no | none |
| 59 | Campaign voices (waits for text) | Opus 5.6 · medium | yes | none |
| 60 | Audio code fixes (audit 1) | Opus 5.6 · medium | yes | none |
| 61 | UI sounds levelled, HUD clicks | Opus 5.6 · medium | yes | none |
| 62 | Music loops, levels, calm pool | Opus 5.6 · medium | short | none |
| 64 | Missing cues and creature foley | Opus 5.6 · medium | yes | none |
| 65 | Rain and night ambience | Opus 5.6 · medium | yes | none |
| 66 | CI compile check | Opus 5.6 · medium | no | none |
| 85 | Less smoke, unlocked at the Armory, and playable inside it | Opus 5.6 · high, reviewer xhigh | yes | Full eval |
| 86 | Artillery | Opus 5.6 · high | yes | Full eval |
| 87a / 87b | Physics realism: audit, then the picks | Opus 5.6 · high (audit, a pick that changes a rule), medium (look picks) | yes | 87b: fps pair |
| 88 | Squads sometimes do something clever | Opus 5.6 · high, reviewer xhigh | yes | Full eval |
| 89 | A disrespected knight may leave the field | Opus 5.6 · high, reviewer xhigh | yes | Quick eval |
| 90 | Flight spreads: those who run embolden others | Opus 5.6 · high, reviewer xhigh | yes | Full eval |
| 91 | Falling trees hurt | Opus 5.6 · high, reviewer xhigh | yes | Quick eval |
| 92 | The lampwarden's rite for the dead | Opus 5.6 · medium | yes | none |
| 93 | The Mauler's front: the old shape, enhanced | Opus 5.6 · medium | yes | none |
| 95 | Nano Banana 3 compared, a few textures made again | Opus 5.6 · medium | yes | none |
| 96a / 96b | Prologue on Matins: a walk, a drive, a lumen service | Opus 5.6 · xhigh (design) / Opus 5.6 · medium (build) | no / yes | 96b: fps pair |
| 98 | Signed downloads and installers, macOS and Windows | Opus 5.6 · medium | yes | release build |
| 99 | Final licence and legal review before release | Opus 5.6 · high | yes | release build |
| 102 | Does "look before you make" pay? Re-check | Sonnet 5.6 · medium | no | none |
| 103 | Doe, elk and bear in the wildlife | Opus 5.6 · medium | yes | fps pair |
| 104 | Own models for the wing units | Opus 5.6 xhigh (design), then medium | no | none |
| 107 | Wildlife and flowers keep day and night | Opus 5.6 · medium | yes | fps pair |
| 109a / 109b | Fire: the look, then men and fire | Opus 5.6 · medium (a, the look), high (b, the rule) | yes | 109a: fps pair; 109b: Editor Full |
| 110a / 110b | Graphics run: audit, then the picks | Opus 5.6 · high (audit), medium (picks) | yes | 110b: fps pair |
| 111a / 111b | UX run: audit, then the picks | Opus 5.6 · high (audit), medium (picks) | yes | none |
| 112 | Linux build (Ubuntu at least) | Opus 5.6 · medium | yes | player build |
| 113 | Third-person-only effects | Opus 5.6 · medium | yes | none |
| 114 | Weekly maintenance | Opus 5.6 · medium | no | none |
| 116 | Hills stop tower shells | Opus 5.6 · high | yes | Editor Full |
| 117 | The Mech-Hunter strong enough for today's Mech | Opus 5.6 · high | yes | Editor Full |
| 118 | Scorcher and Thumper: weak in battle too? Do Skimmer raids pay? | Opus 5.6 · high | yes | Editor Full, if tuned |
| 119 | A lone deserter falls before he fires back | Opus 5.6 · medium | yes | none |
| 120 | The red Skitter hard to tell by night from far out | Opus 5.6 · medium | yes | none |
| 121 | A squad's own smoke silences its call for aircraft | Opus 5.6 · high | yes | none |
| 122 | A light vehicle shut in by its own parked army | Opus 5.6 · high | yes | Editor Full |
| 123 | A move order that ends a few metres short in a fight | Opus 5.6 · high | yes | Editor Full if the rule changes |
| 124 | A thrown soldier's joints stretch for a moment | Opus 5.6 · medium | yes | none |
| 125 | No night reading for the Sentinel and the Mech Bay in the recognition test | Opus 5.6 · medium | yes | with 120 |
| 126 | Only the lampwarden wears white: soldiers' shirts dyed | Opus 5.6 · medium | yes | none |
| 127 | The download says why the system blocks it | Opus 5.6 · medium | yes | release build |
| 128 | Code review bugs: AI sight, spatial queries, morale, leaks | Opus 5.6 · high | yes | Editor Quick/Full |
| 129 | Code review improvements: allocations, caching, O(N²) scan | Opus 5.6 · high | yes | quiet_cost.py |
| 130 | Why the due weekly maintenance was not handed out | Opus 5.6 · medium | no | none |
| 132 | Review the privacy check, close its network gap | Opus 5.6 · medium | yes | release build |

---

## Units

### 1. Drones
Done: no prompt.

### 2. Heavy bomber
Opus 5.6 · high, reviewer xhigh. May share one roster round with 3 and 4 (one Build 2-4, one Full eval).

Relations: needs none; never beside 3, 4, 5b, 10, 17, 23b, 32b, 34, 53, 85, 86, 88, 104 (roster and `AI/Commander.cs` items); before none.
```text
Backlog item 2 in /Users/sige/starforge: Heavy bomber. Read item 2 with python3 Tools/backlog.py show 2 and the area notes for World, World/Mech (balance), AI, View and Editor.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 2, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 2's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: a slow, tough plane that flies bombing runs like the Swift's firing runs and never hovers; strong against structures and massed units, helpless against interceptors and flak; built at the Airfield. Have the scout agent list every touch point of a new unit first. A third-party model (licence checked and recorded) before a home-made one; a lore-fit check, and a card only if the lore would change. Bombs burst on the ground, so the friendly-fire rules apply to them. The standing rule holds: the Commander builds and answers it, the Mech's AI weighs it, wreck, blast and sound ship with it.
Checks: Editor/RosterTrials.cs and FriendFireTrials.cs, TacticalAirTrials.cs for the run, BugTrials.Cards for the build card, Build steps 2-4, a Quick evaluation, then a Full as the gate (any time); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 2 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 2: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 2: <why>").
```

### 3. Light tank
Opus 5.6 · high, reviewer xhigh.

Relations: needs none; never beside 2, 4, 5b, 10, 23b, 32b, 34, 53, 85, 86, 88, 104 (roster and `AI/Commander.cs` items); before none.
```text
Backlog item 3 in /Users/sige/starforge: Light tank. Read item 3 with python3 Tools/backlog.py show 3 and the area notes for World, World/Mech (balance), AI, View, Editor and Tools/blender.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 3, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 3's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: a fast, lightly armoured tank between the Skimmer and the Mauler: a raider and flanker that beats infantry in the open and loses to Lancers and Rocketeers. Have the scout agent list every touch point of a new unit first. A third-party model (licence checked, recorded in fetch_assets.py, THIRD-PARTY.md and the README) before a home-made one; a lore-fit check for the name. The Commander picks and answers it, the Mech's AI weighs it; wreck, tracks and sounds ship with it.
Checks: Editor/RosterTrials.cs and TacticalVehicleTrials.cs, BugTrials.Cards, Build steps 2-4, python3 Tools/check_licences.py, a Quick evaluation, then a Full as the gate (any time); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 3 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 3: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 3: <why>").
```

### 4. Engineer: repairs vehicles and structures
Opus 5.6 · high, reviewer xhigh.

Relations: needs none; never beside 2, 3, 5b, 10, 23b, 32b, 34, 53, 85, 86, 88, 104 (roster and `AI/Commander.cs` items); before 5a.
```text
Backlog item 4 in /Users/sige/starforge: Engineer, a unit that repairs vehicles and structures. Read item 4 with python3 Tools/backlog.py show 4 and the area notes for World, AI, View and Editor.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 4, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 4's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Decided by the author (2026-12-09): the Engineer takes orders (right-click a unit or structure to repair it) and the AI uses the same public GameWorld.Cmd* order, paid from its ActionBudget; the guild Diggers take none, which is a deliberate difference. Still to decide, by card if not obvious: infantry or light vehicle, repair rate and cost, whether it mends the Mech in the field (slower than the bay). Have the scout agent list the touch points first. Item 5 builds on this unit: keep the repair order general enough to carry "build a field work".
Checks: a new trial for the repair order (player and AI path, interrupted repair, target dies), Editor/RosterTrials.cs, BugTrials.Cards, Build steps 2-4, a Quick evaluation, then a Full as the gate (any time); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 4 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 4: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 4: <why>").
```

### 5a. Field works: design
Opus 5.6 · xhigh. No Editor, no code.

Relations: needs 4; never beside none; before none.
```text
Backlog item 5 in /Users/sige/starforge, design stage only: Field works (sandbag cover, trenches, bridges, ramps) built by the Engineer of item 4. Read item 5 with python3 Tools/backlog.py show 5 and the area notes for World (navigation, sight, cover), World/MapGen and AI.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 5, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 5's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Decided by the author (2026-12-09): cover first (sandbags, trenches), bridges and ramps after. Write no code. Use the scout agent to read how the NavMesh, the SightMap and the cover rules would take each work type, then write a short design under docs/ (rules, costs, build time, what the AI does with each, what each changes in navigation and sight, the checks each needs, the split into build sessions) and put the open choices to the author on AskUserQuestion cards. Write his answers into item 5's text.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); the status stays in progress; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 5 design: <shas>; check: design read against the area notes; open: <cards unanswered or none>" (or "BLOCKED 5: <why>").
```

### 5b. Field works: build (one work type a session)
Opus 5.6 · high, reviewer xhigh.

Relations: needs 5a; never beside 2, 3, 4, 6, 10, 24, 32b, 34, 86 (MapGen, NavMesh and roster items); before none.
```text
Backlog item 5 in /Users/sige/starforge, build stage: Field works, work type <sandbags | trenches | bridges | ramps> (cover types first). Read item 5 with python3 Tools/backlog.py show 5, the design the 5a session wrote, and the area notes for World, World/MapGen, AI and View.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 5, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: confirm 5's index status reads in progress and add this session's title and the work type.
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Build this one work type to the design: the Engineer's order, the structure or ground change, its NavMesh, sight and cover effects, the AI using it through the public orders, its model and sounds. Never read "no path" as arrival after a NavMesh rebuild.
Checks: MapChecks.Report, AgentPlay.OrderTrial and StallTrial across the work, TacticalCoverTrials.cs for cover, AgentPlay.IslandBatch for bridges and ramps, a Quick evaluation, then a Full as the gate (any time); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); say in item 5's text which work type is delivered; set 5 to done (<work sha>, <date>) only with the last type; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 5 <type>: <shas>; check: <named check + number>; open: <types left>" (or "BLOCKED 5: <why>").
```

### 6. Hover units cross deep water
Opus 5.6 · high, reviewer xhigh.

Relations: needs none; never beside 5b, 24, 32b (MapGen and NavMesh); before none.
```text
Backlog item 6 in /Users/sige/starforge: Hover units cross deep water. Read item 6 with python3 Tools/backlog.py show 6 and the area notes for World (nav areas), World/MapGen (base connectivity, islands), World/Mech and AI.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 6, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 6's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Decided by the author (2026-12-09): the hover units and the Mech may cross deep water. That opens base-safety and island cases: a base that deep water protected is now reachable, so check base connectivity, what the Commander assumes about approaches, and the Mech's routes. Use a NavMesh agent type or area for the crossers; everyone else is still stopped.
Checks: MapChecks.Report, AgentPlay.IslandBatch and GroveBatch, AgentPlay.OrderTrial for a crosser and a non-crosser over the same water, MechTrials.Watch for the Mech's crossing, a Quick evaluation, then a Full as the gate (any time); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 6 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 6: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 6: <why>").
```

### 7. Morale round: Scorcher fuel bursts (7), deserters answer the Mech (12), celebrants and wounded Scorchers (22)
Opus 5.6 · high, reviewer xhigh. One session for the three (same morale, wounds and celebrant code).

Relations: needs none; never beside 9b, 14, 32b, 53, 89, 92 (`AI/MechBrain.cs` and celebrant items), 119, 122, 123 (`World/Unit.cs`, the deserters); before none.
```text
Backlog items 7, 12 and 22 in /Users/sige/starforge, one morale and wounds round: a Scorcher's fuel can burst when hit (7), deserters answer the Mech (12), celebrants steady soldiers and comrades are reluctant to carry a wounded Scorcher (22). Read items 7, 12, 22 with python3 Tools/backlog.py show N (one call each) and the area notes for World (morale, fire, wounds), AI (MechBrain) and View.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 7 12 22, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set the three index statuses to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
7: a small chance that a hit bursts the tanks, a fireball that hurts friend and foe round him and lights the grass. 12: some deserters fire back at the hunting Mech, some break and run again to a new spot out of its reach. 22a: a celebrant near soldiers steadies them (less pinning, freezing, desertion). 22b, decided by the author: other infantry sometimes carry a wounded Scorcher, far less often than other infantry; lampwardens (celebrants) never; fellow Scorchers do; the reason is dislike, not fear of fire (lore: the flame-troops line). Effects leave the world only as GameWorld.Events.
Checks: MoraleTrials.CampSeeds, Desert and Punish, Editor/WoundTrials.cs, AgentPlay.FireTrial for the burst, a new trial where one is missing, then a Full evaluation read at its morale line (any time); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting each delivered item to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 7+12+22: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED <n>: <why>").
```

### 8. Mech-Hunters: programme needs a Mech Bay and an Armory (8), Mech and opponent weigh enemy hunters (13)

Dropped (2026-12-22, the author: an Armory is enough): no prompt.

## Mech

### 9a. Mech mode: design
Opus 5.6 · xhigh. No Editor, no code.

Relations: needs none; never beside none; before none.
```text
Backlog item 9 in /Users/sige/starforge, design stage only: Mech mode, the player fits and steers his own Mech. Read items 9, 10 with python3 Tools/backlog.py show N (one call each), docs/mechs.md, docs/campaign/campaign-design.md (R5, R25) and the area notes for AI (MechBrain), World/Mech and View.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 9, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 9's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Already decided by the author: a separate Mech mode, skirmish unchanged; the player's Mech inside a full match won by the normal rule; the Mech can also be steered inside an ordinary field, entered and left mid-match with the staff commanding the rest; one knight to one Mech and core, as the lore has it; in the campaign the order is fixed (the Iron Lantern); nothing in the saddle may make the core's lines an "inner voice". Write no code. Use the scout agent for the hand-over from MechBrain to the player and back, then write a short design under docs/ (the fitting screen within the 100-point budget, controls with WASD kept for the camera rule, what MechBrain does while the player steers, what the AI memory learns or does not, the checks, the split into build sessions, which new parts of item 10 it needs) and put the open choices to the author on AskUserQuestion cards. Write his answers into item 9's text.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); the status stays in progress; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 9 design: <shas>; check: design read against docs/mechs.md and the lore; open: <cards unanswered or none>" (or "BLOCKED 9: <why>").
```

### 9b. Mech mode: build, three sessions
Opus 5.6 · high, reviewer xhigh. One prompt for three sessions, one after the other: put the build's number for `<n>`, in the order of the design's section 9.

Relations: needs 9a (done); never beside 7, 12, 14, 22, 32b, 34b, 35, 48, 53, 89, 96b (`AI/MechBrain.cs`, camera and menu files), 111b (menu and UI files), 113 (third-person effects); before 10, 31c.
```text
Backlog item 9 in /Users/sige/starforge, build <n> of 3: Mech mode, as section 9 of docs/mech-mode-design.md describes that build. Read item 9 with python3 Tools/backlog.py show 9, the whole design, docs/mechs.md and the area notes for AI, World/Mech, View and Editor.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 9, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 9's index status to in progress (build <n> of 3, <this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Do build <n> only. The author's answers (the design's section 10) are decisions: never ask them again. Build 1 starts with check 1, whether the seat matters: if the knight's own brain does not clearly beat a Mech left standing, stop and ask the author. Command hotkeys never use W, A, S or D. The cheat does not work in this mode. A skirmish plays as before: that is the gate of every build. Builds 2 and 3 read the lore skill first and enter the lore line approved for them.
Checks: the rows of the design's section 8 that belong to build <n>, always row 4 (skirmish unchanged) and a Quick evaluation; after build 3 a Full as the gate, and the cost of the view from behind the Mech after build 1 (`Tools/quiet_cost.py`; its frame rate waits for the monthly run); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), with a line "Build <n> done (<work sha>, <date>)" in item 9's text; the status is done only after build 3; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 9 build <n>: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 9: <why>").
```

### 9c / 10. Many more Mech parts
Opus 5.6 · high, reviewer xhigh.

Relations: needs 9b (its fitting screen); never beside 2, 3, 4, 5b, 34, 85, 86, 104 (roster items); before none.
```text
Backlog item 10 in /Users/sige/starforge: Many more Mech parts (weapons, utilities, locomotion, frames) for the draw and for Mech mode. Read items 10, 9 with python3 Tools/backlog.py show N (one call each), docs/mechs.md, docs/mech-mode-design.md (3.2 names the three parts to build first), and the area notes for World/Mech, AI, View and Tools/blender.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 9 10, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 10's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Propose the list of new parts to the author on a card before building (names follow the lore; a lore change needs his OK). Each part gets its model or mount (third-party, licence checked, before home-made), its rules, its weight in each order's picks and its place on the fitting screen. Balance stays as measured: no part may move the Mech's strength target in the World/Mech notes.
Checks: MechDuel.Run*Fresh* over the seeds the notes name, MechDesigns.ArmourySurvey, MechTrackRide.Run for locomotion, python3 Tools/check_licences.py, a Quick evaluation; a Full if a part changes what the AI's Mech fields (any time); reviewer at effort xhigh.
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
Opus 5.6 · high, reviewer xhigh.

Relations: needs none; never beside 2, 3, 4, 7, 9b, 12, 14, 22, 23b, 32b, 34, 85, 86, 88 (`AI/Commander.cs` items; `Commander.Wounds.cs` too); before none.
```text
Backlog item 53 in /Users/sige/starforge: the AI's placing steps that still try one ring each, and home defence's reach. Read item 53 with python3 Tools/backlog.py show 53, the ore-float lines in the AI notes and the area notes for AI (Commander, the ore float) and World/MapGen.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 53, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 53's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Trace first: extend FloatTrace.Ring to the Bunkhouse, the field hospital and the Sentinel and read supply used/cap and each step's held reasons to 900 s against Macro; fix only what is held. Then home defence's reach (threatHome 55 m): count production buildings lost beyond 40 m on the Rusher and Harasser lines, or stage Troopers onto an outer Garrison and count the home-defence orders. Last, BugTrials.DryExpandLate (needs the old rule: FloatTrace.DryExpandLateLegacy; step 3, docs/measurements.md > AI: The ore float).
Checks: the FloatTrace probe; Macro x5 against HEAD's Commander.cs staged as the control; a Quick; MapChecks connectivity at 450 s; RosterTrials.AIvsAIAir; reviewer at effort xhigh.
Work by the project's rules (AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 53 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 53: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 53: <why>").
```

### 54. Why one Mech configuration shows up more often than others
Done (39e6a76): no prompt.

### 55. Unit and Mech voices
Opus 5.6 · medium. First step is the ~60 key Mech lines in three voices.

Relations: needs none; needs later none; never beside none; before 59.
```text
Backlog item 55 in /Users/sige/starforge: the Mech's voices, key lines first. Read items 55, 59, 63, 67 with python3 Tools/backlog.py show N (one call each) and the area notes for View (audio playback), Tools and the lore skill (the Mech speaks the core's words).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 55, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 55's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Design card first (which Mech gets which voice A/B/C, the unit lines), then build: a generator under Tools/ (pinned model hashes, the three Kokoro treatments from Tools/make_voice_poc.py) fetched and recorded per the licence rules, the ~60 key Mech lines first, playback in View only, silent in agent runs. Judge every clip with the sound-judge skill (voice line says its text). Later steps (all Mech lines, then the units) are separate rounds.
Checks: each clip's whisper transcript matches its text; python3 Tools/check_licences.py; audio memory and size against the item's table; the three voices told apart.
Work by the project's rules (licences, lore, verify-change, Definition of done; nothing can be listened to from the agent's side: measure); confirm 63's mixer is committed before any playback goes in (else report BLOCKED for that part); reviewer for View changes; Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 55 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 55: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 55: <why>").
```

## Combat and the battlefield

### 14. Smoke: the Mech spots through it (part b only)
Opus 5.6 · high, reviewer xhigh.

Relations: needs none; never beside 7, 9b, 12, 17, 22, 32b, 34b, 53, 85, 87b, 89 (`AI/MechBrain.cs` and `FXDirector` items), 109a, 110b (`FXDirector`); before none.
```text
Backlog item 14 in /Users/sige/starforge, part (b) only: the Mech's sensors see through smoke. Read item 14 with python3 Tools/backlog.py show 14 and the area notes for World (sight rules), AI and View (smoke).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 14, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 14's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Parts (a) blind fire into smoke and (c) less smoke exist since 2026-11-23: do not redo them. Decided by the author (2026-12-09): the Mech spots for its side through smoke, so what it sees there feeds GameWorld.Sees for its team (the Commander and the player's units then act on it by the normal rules; no other AI code reads through smoke). Show the player why a unit behind smoke is visible (a brief tooltip or mark at the place, no AI internals).
Checks: a new trial (an enemy behind a smoke screen: unseen without the Mech, seen with it in range, unseen again after it leaves), MathChecks.Run if kept sight state changes (0 mismatches), a Quick evaluation; reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 14 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 14: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 14: <why>").
```

### 15. Visible damage on structures, vehicles, soldiers
Done (8021e54): no prompt.

### 16. Missed rounds mark the ground
No own session: in the [fire and debris round (19)](#19-fire-and-debris-round-burning-buildings-19-debris-with-weight-20-missed-rounds-16).

### 17. Better air dogfights
Opus 5.6 · high, reviewer xhigh.

Relations: needs none; never beside 2, 14, 34b, 85, 87b (the `FXDirector` set), 109a, 110b (`FXDirector`); before none.
```text
Backlog item 17 in /Users/sige/starforge: Better air dogfights. Read item 17 with python3 Tools/backlog.py show 17 and the area notes for World (flight rules), AI and View.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 17, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 17's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Decided by the author (2026-12-09): rules too, not look only. Turning chases, overshoots, tracers, a hurt plane breaking away; Swift against Kestrel and Razorwing first. The AI's aircraft use it through the public orders. The audit's warning: the homing rounds are easy to break, so check them before and after.
Checks: Editor/TacticalAirTrials.cs before and after, a new trial counting chase turns, overshoots and break-aways over fixed seeds, the AgentPlay *Look captures for tracers, a Quick evaluation, then a Full as the gate (any time); reviewer at effort xhigh.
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
Done (46e4df4): no prompt.

### 22. Celebrants lift morale; comrades shun wounded Scorchers
No own session: in the [morale round (7)](#7-morale-round-scorcher-fuel-bursts-7-deserters-answer-the-mech-12-celebrants-and-wounded-scorchers-22).

### 23a. Walls and a planned AI base: layout design
Opus 5.6 · xhigh. No Editor, no code.

Relations: needs none; never beside none; before none.
```text
Backlog item 23 in /Users/sige/starforge, design stage only: walls, and an AI that builds its base in thought-through places. Read item 23 with python3 Tools/backlog.py show 23, docs/ai.md and the area notes for AI (placement, the open "no spot" trace at team 1's inner ring), World (navigation) and World/MapGen.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 23, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 23's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Decided by the author (2026-12-09): walls with gates; the AI builds only where lanes stay open. Write no code. Use the scout agent to read how the Commander places structures today, then write a short design under docs/ (the wall and gate rules and costs, how a wall carves the NavMesh without walling a side in, a planned base layout: towers on the approaches, production behind, walls across chokepoints, how the Commander finds chokepoints by the AI invariants, the checks, the split into build sessions) and put the open choices to the author on AskUserQuestion cards. Write his answers into item 23's text.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); the status stays in progress; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 23 design: <shas>; check: design read against docs/ai.md and the AI notes; open: <cards unanswered or none>" (or "BLOCKED 23: <why>").
```

### 23b. Walls and a planned AI base: build
Opus 5.6 · high, reviewer xhigh.

Relations: needs 23a; never beside 2, 3, 4, 32b, 34, 53, 85, 86, 88 (`AI/Commander.cs` items); before none.
```text
Backlog item 23 in /Users/sige/starforge, build stage: walls with gates and the AI's planned base layout. Read item 23 with python3 Tools/backlog.py show 23, the design the 23a session wrote, docs/ai.md and the area notes for AI, World, View and Editor.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 23, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: confirm 23's index status reads in progress and add this session's title.
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Build to the design: the wall and gate structure for player and AI (model third-party and licence checked before home-made), its carve, and the Commander's planned layout placed through the public orders. A wall may never close a side's last lane; fix the open "no spot" placement trace while in that code.
Checks: MapChecks.Report in play, AgentPlay.OrderTrial and StallTrial through a walled base and its gates, Editor/DefenceTrials.cs, a new trial that the AI's base keeps every lane open over fixed seeds, a Quick evaluation, then a Full as the gate (any time); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 23 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 23: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 23: <why>").
```

### 24. More natural cover and ruins on the map
Opus 5.6 · high, reviewer xhigh. Changes the seed-1000 map: the baselines are re-taken once after 24, 27 and 32.

Relations: needs none; never beside 5b, 6, 32b (MapGen and NavMesh); before none.
```text
Backlog item 24 in /Users/sige/starforge: More natural cover and ruins on the map. Read item 24 with python3 Tools/backlog.py show 24 and the area notes for World/MapGen, World (cover, vegetation, ore mirrored) and View.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 24, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 24's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Cover the soldiers can use (rock outcrops, fallen trunks, hedges, banks) and ruins placed where they make sense, never walls scattered at random: each ruin reads as a former building (footprint, broken corners, fallen gaps, rubble), no lone wall segment. Ruins follow the canon (`lore` skill). Changes go in MapGenerator, never MapBuilder. Keep base connectivity, the grove check and the mirrored ore. Third-party models (licence checked and recorded) before home-made. The seed-1000 map changes, which invalidates every fps and evaluation baseline: say so in your DONE line, and do not re-take them yourself unless 27 and 32 are also done.
Checks: MapChecks.Report (edit mode and play), AgentPlay.GroveBatch and IslandBatch, Editor/TacticalCoverTrials.cs with soldiers taking the new cover, python3 Tools/check_licences.py, a Quick evaluation; reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 24 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 24: <shas>; check: <named check + number>; open: baselines to re-take, <other items or none>" (or "BLOCKED 24: <why>").
```

## Look and animation

### 25. Animation round: better deaths (25), layered soldier animation (26)
Done (2026f61): no prompt.

### 26. Layered soldier animation
Done (2026f61): no prompt.

### 27. Better-looking trees
Done (91910c1): no prompt.

## Modes and content

### 28. Third-person cinematic view (beta)
Done (c7d57ac): no prompt.

### 29. Cutscene: walk a Trooper, drive a Mauler
No own session: built in [31b](#31b-campaign-phase-2-the-slice-with-the-tutorial-30).

### 30. Tutorial as the first mission
No own session: it is campaign mission T, built in [31b](#31b-campaign-phase-2-the-slice-with-the-tutorial-30).

### 31a. Campaign phase 1: foundations, with matches without Mechs (11)
Done (1d266b9): no prompt.

### 31b. Campaign phase 2: the slice, with the tutorial (30)
Done (4da2c14): no prompt.

### 31c. Campaign: further levels (one act a session)
Opus 5.6 · high. Only after the author has played the slice and said go on, and after the game changes (backlog, "Game changes first").

Relations: needs 31b (done), 9 (Act II), 32 (Act III); needs later 34b (mission 20's survey party); never beside 111b (menu and UI files); before none.
```text
Backlog item 31 in /Users/sige/starforge, levels of <act or mission numbers>. Read item 31 with python3 Tools/backlog.py show 31, docs/campaign/where-it-stands.md, campaign-design.md, the mission sheets and scenes for these missions, the lore's writing rules (section 13), and the area notes for Game, View, AI and Editor.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 31, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: add this session's title and the mission numbers to 31's status.
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Build these missions on the phase 1 foundations, to their sheets; text follows the lore, the lore's section 11 questions are never answered, and each invented line goes to the author on a card. The four finales exclude each other: the progress save must hold that.
Checks: Editor/CampaignTrials.cs extended per mission (objectives reachable, endings fire, save and reload), Editor/LoreTrials.cs; reviewer at default effort (xhigh for any AI or World change, and then a Full evaluation with default rules).
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); 31 stays in progress until the last mission, then a follow-up commit sets it to done (<work sha>, <date>); update docs/campaign/where-it-stands.md; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 31 missions <numbers>: <shas>; check: <named check + number>; open: <missions left>" (or "BLOCKED 31: <why>").
```

### 32a. General alliances and 2 v 2: scout sweep and design
Done (6835c42 sweep, 60d0c20 design): no prompt.

### 32b. General alliances and 2 v 2: build, eight sessions
Opus 5.6 · xhigh for builds 1, 3 and 4, high for 2 and 5 to 8; reviewer xhigh on all. One prompt for eight sessions: put the build's number for `<n>`, in the order of the design's section 9 (build 2 may run beside build 1).

Relations: needs 32a (done); never beside 2, 3, 4, 5b, 6, 7, 9b, 12, 14, 22, 23b, 24, 34, 53, 85, 86, 88, 89 (alone on AI, World and MapGen), 109b, 122, 123 (World rules); before 31c, 33.
```text
Backlog item 32 in /Users/sige/starforge, build <n> of 8: general alliances, as section 9 of docs/alliances-design.md describes that build. Read item 32 with python3 Tools/backlog.py show 32, the whole design, the rows of docs/alliances-sweep.md the design gives build <n>, and for builds 4 to 7 docs/two-vs-two-ai.md as the design amends it.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 32, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 32's index status to in progress (build <n> of 8, <this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Do build <n> only, row by row, by symbol and not by line. The author's 17 answers (the design's section 11) are decisions: never ask them again. A 1 v 1 match plays as before: that is the gate of every build.
Checks: the design's 8.1, the trials its 8.2 names for build <n>, and what section 9 says the build ends with (a Full at any time; an fps run in the monthly run); reviewer at effort xhigh.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), with a line "Build <n> done (<work sha>, <date>)" in item 32's text; the status is done only after build 8; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 32 build <n>: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 32: <why>").
```

### 33. Multiplayer: second audit (after 32)
Opus 5.6: the re-check at `/effort high` with `scout` subagents, the verdict at `/effort xhigh`. The first audit is done: `docs/multiplayer-audit-1.md` (2026-12-09, before 32). This session redoes it against the built 32; a note only, no build.

Relations: needs 32 (built); never beside none; before none.
```text
Backlog item 33 in /Users/sige/starforge, SECOND AUDIT (after 32 is built): Multiplayer. Read items 33, 32 with python3 Tools/backlog.py show N (one call each), docs/multiplayer-audit-1.md whole (the first audit: this session starts from it), the design note the 32a session wrote, and the area notes for World, AI and Game.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 33, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: confirm 32's index status reads done (if it does not, stop and report BLOCKED 33); set 33's index status to in progress (second audit, <this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Write no code. Work through the first audit's section 13. Re-check every file:line and count (13.1) and mark each assumption A1 to A16 held or not against the built 32 (the author starts this session at `/effort high`: fan these out to parallel `scout` subagents), then stop and ask the author to switch to `/effort xhigh`, and say what the re-check changes in the verdict and in the cost table. Answer what only a built 32 can answer (13.2): use the scout agent, a four-side benchmark report and the headless evaluation's trace; a run that needs the Editor or a player goes through queue.py. Read the package versions, the prices, the relay's free-traffic rule and the licences left unverified again.
Write docs/multiplayer-audit-2.md: what changed since the first audit, the verdict, the cost in sessions redone, the recommendation, what is still unmeasured. Link it from item 33.
Then ask the author on a card: plan it now (a design session and the spike next), keep it parked, or drop it.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); set the status to what his card says; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 33 second audit: <shas>; check: A1 to A16 marked against the code; open: <the author's card or none>" (or "BLOCKED 33: <why>").
```

### 34a. Research: design
Done (3dfb1ef): no prompt.

### 34b. Research: build, three sessions
Opus 5.6 · high for builds 1 and 2, medium for 3; reviewer xhigh on 1 and 2. One prompt for three sessions, one after the other: put the build's number for `<n>`, in the order of the design's section 12.

Relations: needs 34a (done); never beside 2, 3, 4, 5b, 9b, 10, 14, 17, 23b, 32b, 48, 53, 85, 86, 87b, 88, 104, 109a, 110b, 111b, 121 (roster, `AI/Commander.cs`, `UI/HUDController.cs` and `FXDirector` items); before 31c.
```text
Backlog item 34 in /Users/sige/starforge, build <n> of 3: Research, as section 12 of docs/research-design.md describes that build. Read item 34 with python3 Tools/backlog.py show 34 and the whole design; for build 1 also docs/gameplay.md (the Armory's upgrades), for build 2 docs/ai.md.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 34, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 34's index status to in progress (build <n> of 3, <this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Do build <n> only. The author's answers (the design's section 15) are decisions: never ask them again. A match in which nobody raises a Survey Post plays as before: that is the gate of every build. The design's prices, times and strengths are starting values; build 2 settles them with the league and tells the author what moved. Build 3 reads the lore skill first and enters the approved lore text with its two table rows.
Checks: the rows of the design's section 11 that belong to build <n>, always row 2; a Quick evaluation after builds 1 and 2, the league and one Full after build 2, the frame rate after build 3 (league and Full at any time; the frame rate in the monthly run, its cost before that by `Tools/quiet_cost.py`); reviewer at effort xhigh for builds 1 and 2.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), with a line "Build <n> done (<work sha>, <date>)" in item 34's text; the status is done only after build 3; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 34 build <n>: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 34: <why>").
```

### 35. The books readable in the game
Opus 5.6 · medium.

Relations: needs none; never beside 9b, 48, 96b (shared UI files), 111b (menu and UI files); before none.
```text
Backlog item 35 in /Users/sige/starforge: The books readable in the game. Read item 35 with python3 Tools/backlog.py show 35, docs/lore/the-three-books.md, docs/lore/old-language.md and the lore's writing rules (section 13).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 35, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 35's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Put the Three Books of the Readings and the other canon texts into the Field manual next to the Chronicle, the Old Language with its Vulgar reading. The text is taken from the canon files unchanged (a generator or a build step that copies it, so the two cannot drift); nothing is rewritten, nothing from the lore's section 11 is answered. Ask the author on a card which other texts go in. Find the page code with Grep (UI/MenuController.cs is large: read ranges). Use the star-blue palette and the fonts already in the menus.
Checks: Editor/MenuTrials.cs and LoreTrials.cs (or a new trial: every book opens, pages turn, the text equals the canon file), a capture of the page read as a PNG at the smallest supported resolution; reviewer at default effort.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 35 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 35: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 35: <why>").
```

### 36. More music (third-party)
Sonnet 5.6 · medium. Short Editor use (import, one audio check).

Relations: needs none; never beside none; before none.
```text
Backlog item 36 in /Users/sige/starforge: More music, third-party. Read item 36 with python3 Tools/backlog.py show 36 and the area notes for Tools (asset fetching, audio build, music measuring) and View (audio playback).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 36, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 36's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Find CC0, CC-BY or CC-BY-NC tracks for the missing moods (night, the Quenching, victory, defeat, the Season). Check each licence on its source page before downloading; nothing -SA, -ND, "personal use" or with terms you cannot find; a doubtful one is left out and named. Give the author the shortlist with links on a card, since he judges by ear, and take only what he picks. Each track is fetched in Tools/fetch_assets.py, registered in THIRD-PARTY.md and credited in the README in the same change, and wired to its mood.
Checks: python3 Tools/check_licences.py (say what it said), Tools/py Tools/measure_music.py for loudness against the level the Tools notes name, AgentPlay.AudioReport in a muted agent play.
Work by the project's rules (licences, lore, AI invariants, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files with their .meta and LFS files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 36 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 36: <shas>; check: check_licences <result>, loudness <numbers>; open: <items or none>" (or "BLOCKED 36: <why>").
```

### 37. Own music: LilyPond score, MuseScore 4 render (parked)
Opus 5.6 · medium. **Parked** until the author has time to listen.

Relations: needs none; never beside none; before none.
```text
Backlog item 37 in /Users/sige/starforge, an experiment the author judges by ear: one piece of our own music, scored in LilyPond and rendered with MuseScore 4. Read item 37 with python3 Tools/backlog.py show 37 and the area notes for Tools (audio build, music measuring).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 37, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 37's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Check first that LilyPond and MuseScore 4 are installed; if not, ask the author by card before installing anything. Our score is under the project's own licence (CC BY-NC 4.0 for music, 97); the render's sounds must allow redistribution: check the terms of the soundfont MuseScore 4 actually uses (MS Basic; see the item) and write what you found before rendering; if it is not CC0, CC-BY or CC-BY-NC, ask him by card first. Muse Sounds have their own terms. Write one short piece for one mood, render it, and keep it outside Assets/ until the author has listened: ask him by card with the file's path. Only on his yes does it go into the game, registered in THIRD-PARTY.md.
Checks: Tools/py Tools/measure_music.py on the render; python3 Tools/check_licences.py if anything enters Assets/.
Work by the project's rules (licences, lore, verify-change, Definition of done); ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); set the status by his card (done, or dropped with the reason); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 37: <shas>; check: soundfont licence <finding>, loudness <number>; open: <the author's ear or none>" (or "BLOCKED 37: <why>").
```

### 48. Rework the tooltips and add a learn-to-play system
Opus 5.6 · medium.

Relations: needs none; never beside 9b, 34b, 35, 96b (shared UI files), 111b (menu and UI files); before none.
```text
Backlog item 48 in /Users/sige/starforge: Rework the tooltips and add first-time hints. Read item 48 with python3 Tools/backlog.py show 48 and docs/gameplay.md (Controls).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 48, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 48's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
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
Opus 5.6 · medium. Waits for the campaign's written text.

Relations: needs 55 (its generator); never beside none; before none.
```text
Backlog item 59 in /Users/sige/starforge: voice the whole campaign. Read items 59, 55 with python3 Tools/backlog.py show N (one call each), docs/campaign/ and the area notes for View and Tools.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 59, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 59's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
First check that the final written text of the missions to voice exists (docs/campaign/campaign-scripts.md is samples, not final) and 55's generator is built; if not, report BLOCKED. Then a narrator voice of its own (not A, B or C) chosen by the author from samples on an AskUserQuestion card, and the briefings, narration, dispatches and the Mech's and officers' lines voiced by 55's path.
Checks: each clip's transcript matches its text (sound-judge), total size against item 55's table, python3 Tools/check_licences.py.
Work by the project's rules (licences, lore, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 59 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 59: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 59: <why>").
```

## Audio (audit 1)

### 60. Audio code fixes from audit 1
Opus 5.6 · medium.

Relations: needs none; never beside 61, 64, 65 (the `View/AudioDirector.cs` items), 113 (third-person effects); before none.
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
Opus 5.6 · medium.

Relations: needs none; never beside 60, 62, 64, 65 (the `View/AudioDirector.cs` items, and 62's assets), 113 (third-person effects); before none.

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
Opus 5.6 · medium.

Relations: needs none; never beside 61 (free beside the other audio items); before none.

Goal: `/goal Backlog item 62 is finished by its prompt (python3 Tools/backlog.py show 62). Proof shown in this conversation as command output on the final files: a before and after table of every tension and combat track, each with edge silence of 50 ms or less and no seam by the sound-judge skill's seam numbers and its wrap picture, or named on a card to me as one that cannot be mended; every music rms in the Battlefield scene equals music.json; the calm tracks that do not fit were put to me on one card and my answer carried out; check_licences.py is clean; git log shows the work commit and the one setting 62 to done. Stop as well when BLOCKED 62 is printed with its reason, or after 20 turns.`
```text
Backlog item 62 in /Users/sige/starforge: Music loop seams, levels and the calm pool. Read item 62 with python3 Tools/backlog.py show 62, the "Audio (audit 1)" section head of docs/backlog.md, docs/audio-audit-1.md (the sections the item names) and the area notes for View (audio playback) and Tools (audio build, music measuring).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 62, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 62's index status to in progress (<this session's title>, <date>).
The audit is an UNVERIFIED read by a low-tier Gemini model: before acting on a finding, confirm it in the code (Grep, then read a range) or by a fresh measurement, and write into item 62 which findings held, which did not and why. Re-measure every track first. Trim or re-encode the loop edges, level the quiet tracks, and propose replacements for the calm tracks that do not fit (new tracks through item 36, licence rules; ask the author by card before dropping a track). Menu music and night ducking only if 63 is not running.
Checks: Tools/py Tools/measure_music.py on every changed track (edge silence, rms, peak) before and after; the Battlefield's music guids and rms values equal music.json; python3 Tools/check_licences.py.
Work by the project's rules (licences, lore, verify-change, Definition of done; nothing can be listened to from the agent's side: measure); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 62 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 62: <shas>; check: <named check + number>; findings held <k of m>; open: <items or none>" (or "BLOCKED 62: <why>").
```

### 63. A mixer: buses, limiter, ducking, panning, zoom
Done (b95fd6f): no prompt.

### 64. Missing sound cues and creature foley
Opus 5.6 · medium.

Relations: needs none; never beside 60, 61, 65 (the `View/AudioDirector.cs` items), 113 (third-person effects); before none.
```text
Backlog item 64 in /Users/sige/starforge: Missing sound cues and creature foley. Read item 64 with python3 Tools/backlog.py show 64, the "Audio (audit 1)" section head of docs/backlog.md, docs/audio-audit-1.md (the sections the item names) and the area notes for View (audio playback) and Tools (audio build, music measuring).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 64, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 64's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
The audit is an UNVERIFIED read by a low-tier Gemini model: before acting on a finding, confirm it in the code (Grep, then read a range) or by a fresh measurement, and write into item 64 which findings held, which did not and why. Third-party sounds first (the author's picks stand in the item; registered in fetch_assets.py, THIRD-PARTY.md and the README in the same change); the lore skill before deciding what an event should sound like. The Pathfinder flare needs a GameWorld.Event (UnitView never writes the Unit).
Checks: a trial that raises each event once and counts one cue per event; centroid and under-120 Hz share of every new sound (Tools area notes); python3 Tools/check_licences.py; reviewer at default effort.
Work by the project's rules (licences, lore, verify-change, Definition of done; nothing can be listened to from the agent's side: measure); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 64 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 64: <shas>; check: <named check + number>; findings held <k of m>; open: <items or none>" (or "BLOCKED 64: <why>").
```

### 65. Rain and night ambience
Opus 5.6 · medium.

Relations: needs none; never beside 60, 61, 64 (the `View/AudioDirector.cs` items), 103 (`View/Fauna.cs`), 107 (`View/Fauna.cs`), 109a (`View/Fauna.cs`), 113 (third-person effects); before none.
```text
Backlog item 65 in /Users/sige/starforge: Rain and night ambience. Read item 65 with python3 Tools/backlog.py show 65, the "Audio (audit 1)" section head of docs/backlog.md, docs/audio-audit-1.md (the sections the item names) and the area notes for View (audio playback) and Tools (audio build, music measuring).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 65, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 65's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
The audit is an UNVERIFIED read by a low-tier Gemini model: before acting on a finding, confirm it in the code (Grep, then read a range) or by a fresh measurement, and write into item 65 which findings held, which did not and why. Third-party sounds first (licence rules). The synthesised birds, wind, water and fire are item 56's, not this one's.
Checks: rain bed level against rain intensity in a trial, no day bird on a night map; python3 Tools/check_licences.py.
Work by the project's rules (licences, lore, verify-change, Definition of done; nothing can be listened to from the agent's side: measure); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 65 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 65: <shas>; check: <named check + number>; findings held <k of m>; open: <items or none>" (or "BLOCKED 65: <why>").
```

### 56. Ambient sound and effects (Stable Audio Open small)
Sonnet 5.6 · medium. Needs the author's Hugging Face token (he stores it himself). 65 already leaves the synthesised birds, wind, water and fire beds to this item; impacts and steps overlap 64: take 64 first or settle who makes which sound.

Relations: needs none; never beside none; before none.
```text
Backlog item 56 in /Users/sige/starforge: ambient beds and effects from Stable Audio Open small. Read items 56, 64, 65, 67 with python3 Tools/backlog.py show N (one call each) and the area notes for Tools (audio build, music measuring).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 56, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 56's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Ask the author by card first whether his token and the licence registration are in place; if not, report BLOCKED. Then the trial plan in the item: impacts, a walker's step, forge, moor wind, distant battle at seed 1000; judge by the audio notes' centroid and under-120 Hz share and the sound-judge skill; register each kept sound.
Checks: the kept sounds' numbers and the sound-judge verdicts, python3 Tools/check_licences.py (the licence recorded in THIRD-PARTY.md, the sounds listed as our own in check_licences.py's OWN), no output used to train another model.
Work by the project's rules (licences (the Stability AI Community License is outside the licence rule: the author's explicit word first), verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 56 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 56: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 56: <why>").
```

## Bugs, performance, platform, maintenance

### 38. WASD panning sometimes stops (windowed)
Done (d1863bd, ad7f2e1): no prompt.

### 39. More fps without losing quality
Opus 5.6 · high. Ongoing: one round a session. The one long-run holder while it runs.

Relations: needs none; never beside none; before none.
```text
Backlog item 39 in /Users/sige/starforge, one round: More fps without losing picture quality. Read item 39 with python3 Tools/backlog.py show 39, docs/performance.md, docs/measurements.md, the area notes for Game (baselines, adaptive resolution), Shaders and View, and invoke the measure-performance skill before any number.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 39, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: add this session's title and the date to 39's status (it stays open (ongoing) between rounds).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Read the newest baseline in docs/measurements.md; if Unity or the content changed since, take fresh ones first, on the built player with -sfplay and -sfmute, seed 1000, pmset -g batt recorded, caffeinate running. Then profile, pick the largest frame-time cost that costs no picture quality, change one thing, and compare in alternating pairs (averages and the render scale). The bar is 33 fps; spare frames go into render scale. A change that lowers quality is not taken. What a change costs: `Tools/quiet_cost.py`, at any time; full-screen fps runs only in the monthly run or on his word.
Checks: the benchmark pairs with their numbers, the shimmer burst if anything on screen changed, the gallery set diffed for unchanged quality; records go to docs/measurements.md, new targets to the Game area notes; reviewer at default effort (xhigh if World or AI code changed).
Work by the project's rules (verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md and docs/measurements.md with only your hunks); say in item 39's text what this round gained; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 39 round: <shas>; check: <fps before -> after, scale, preset>; open: <next candidates>" (or "BLOCKED 39: <why>").
```

### 40a. Windows build: cross-build from this Mac
Opus 5.6 · medium.

Relations: needs none; never beside none; before 112.
```text
Backlog item 40 in /Users/sige/starforge, first part: cross-build a Windows player from this Mac. Read item 40 with python3 Tools/backlog.py show 40, docs/building.md and the area notes for Editor and Shaders.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 40, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 40's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Decided: Windows ships too, Mono on both platforms; the author has a Windows PC to test on. Check that the Editor has Windows Build Support (Mono); if it is missing, ask the author by card (installing it is his step in Unity Hub). Add a build menu entry beside the macOS one, build the Windows player (git-ignored under Builds/), and list what is Mac-only in the runtime (grep for /usr/bin, UNITY_STANDALONE_OSX, Metal-only pragmas; shaders must compile for D3D11/12 and Vulkan). Write the author short test steps (what to copy, how to start it, the -sf flags to try, what to send back: the player log, the benchmark file, screenshots) into docs/building.md.
Checks: the build finishes with 0 errors, the shader compile log has no failed variants for D3D, and the macOS build still builds; say plainly that nothing was run on Windows.
Work by the project's rules (licences, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks); 40 stays in progress with "cross-build done (<work sha>)" in its text; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 40 cross-build: <shas>; check: build 0 errors, <size>; open: the author tests on his PC" (or "BLOCKED 40: <why>").
```

### 40b. Windows build: fixes from the author's test
Opus 5.6 · medium. After the author has run 40a's build on his PC.

Relations: needs 40a; never beside none; before 98, 127.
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
Opus 5.6 · medium. No Editor.

Relations: needs none; never beside none; before none.
```text
Backlog item 66 in /Users/sige/starforge: a compile check in CI on every push. Read item 66 with python3 Tools/backlog.py show 66, docs/project-audit-gemini-1.md (finding 2.5), .github/workflows/licences.yml, Tools/offline_compile.py and the Tools area notes.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 66, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 66's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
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

### 112. Linux build (Ubuntu at least)
Opus 5.6 · medium.

Relations: needs 40a; never beside none; before none.
```text
Backlog item 112 in /Users/sige/starforge: a Linux player of Quenchstone, built from this Mac, that the author can run on Ubuntu. Read item 112 with python3 Tools/backlog.py show 112.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 112, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 112's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Decided: Ubuntu at least (22.04/24.04, x64), Mono, he tests on a separate Linux machine. Check that the Editor has Linux Build Support (Mono); if it is missing or not offered on macOS, ask him by card (installing is his step in Unity Hub). Add a build menu entry beside the others (Vulkan first), build under Builds/ (git-ignored), fix what is platform-bound (case of file names, paths, Mac or Windows branches), and write short test steps into docs/building.md. Out: installers and signing (98), other distributions.
Checks: the build finishes with 0 errors and no failed Vulkan shader variants, the macOS build still builds; say plainly what was not run on Linux.
Work by the project's rules (licences, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit: checkpoint skill, docs/backlog.md with only its hunks; 112 stays in progress until his test passes, then done (<work sha>, <date>); no push.
End with "DONE 112: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 112: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

## Audits and research

### 42. Full project audit (delta)
Opus 5.6 · high (its parts to parallel `scout` subagents). Read-only; no Editor.

Relations: needs none; never beside none; before none.
```text
Backlog item 42 in /Users/sige/starforge: a read-only audit of what changed since the 2026-12-08 audit. Read item 42 with python3 Tools/backlog.py show 42 and the findings of the 2026-12-08 audit (session "Game audit and improvement proposals": ask the author where its report is).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 42, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 42's index status to in progress (<this session's title>, <date>).
Edit no code. Take the commits since 2026-12-08 (git log) and audit that delta: the AI invariants, UnitView never writing to the Unit, rules against docs/gameplay.md and the README, area notes against the code they describe, licences (python3 Tools/check_licences.py --offline, then the full run), dead code, statics a trial could leave, platform-neutral runtime code. Fan the parts out to parallel `scout` subagents. Each finding gets file:line, a severity and a proposed owner; say which earlier findings are still open.
Output: a short report under docs/ or as the closing message (ask the author by card which), and each finding that is real work added at the end of docs/backlog.md with the next free number, an index row, a model column and a prompt in docs/backlog-prompts.md.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 42 to done (<work sha>, <date>); no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 42: <shas>; check: <n> commits audited, <n> findings, check_licences <result>; open: <new item numbers>" (or "BLOCKED 42: <why>").
```

### 43a. RTS reviews: the reads
Sonnet 5.6 · medium (the reads fanned out to `web-fetch` subagents). No Editor.

Relations: needs none; never beside none; before none.
```text
Backlog item 43 in /Users/sige/starforge, first part: read about fifty reviews of RTS games. Read item 43 with python3 Tools/backlog.py show 43 and README.md for what Quenchstone is.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 43, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 43's index status to in progress (<this session's title>, <date>).
Read about fifty reviews, players' and critics', across old and new RTS games, well-loved and disliked, with single-player and AI-opponent games weighted up (Quenchstone has no multiplayer). For each: the game, the source URL, what is praised, what is hated, in your own words; no long quotes (at most a short phrase, attributed). Small search errands may go to the gemini skill. Fan the pages out to `web-fetch` subagents, a few games each, so whole pages stay out of your context. Send nothing about this project or its author to any outside service. Write the notes to one file outside Assets/ (name its path in DONE); they are working material for 43b, not a deliverable.
Commit only your files if the notes are to be kept (ask the author; default: not committed, left under Art/Source/staged/); the status stays in progress; no push.
End by setting the item's index row (done, or what is left), updating your SESSION_TABLE.md line, and closing your message with "DONE 43 reads: <n> reviews, notes at <path>; open: synthesis (43b)" (or "BLOCKED 43: <why>").
```

### 43b. RTS reviews: synthesis and audit of the game
Opus 5.6 · high. No Editor.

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
Done (e3f65d1): no prompt. Its review is 132.

## Release and process

### 45. A normal game, not an experiment
Done (d62372c): no prompt.

### 46. Guerrilla marketing plan
Opus 5.6 · medium. No Editor.

Relations: needs 45 (done), 97 (done); needs later 99 (nothing is published before it); never beside none; before none.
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
Done (974c41d): no prompt.

### 82. Fix backlog issues: drift, stale prompts, contradictions and linter gaps
Done (512a75b): no prompt.

### 83. Harden `Tools/fps_batch.py` (dry-run mutations, atomic writes, player teardown, probes, `--selftest`)
Done (9db5dad): no prompt.

### 84. Remove 4 unused stdlib imports in `Tools/*.py`
Done (2026-12-21; done by Gemini, needs review): no prompt.

### 85. Less smoke, unlocked at the Armory, and playable inside it
Opus 5.6 · high, reviewer xhigh.

Relations: needs none; never beside 2, 3, 4, 10, 14, 17, 23b, 32b, 34, 53, 86, 87b, 88 (`AI/Commander.cs`, roster and `FXDirector` items), 109a, 110b (`FXDirector`), 121 (smoke, the squads' reports); before none.
```text
Backlog item 85 in /Users/sige/starforge: smoke is rarer, unlocked at the Armory, and a fight inside it can be read and played. Read item 85 with python3 Tools/backlog.py show 85 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 85, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 85's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: open with one card on the item's open points. Decided (2026-12-22 and 27): a side buys smoke at the Armory before its units use it, and after that it is still rare (a squad in real trouble); both the staff and the player's own soldiers act against smoke by themselves; a click on a cloud fires into it. The silhouette comes from last-known information only, for the player and the AI alike. Out of scope: 14 part (b), the research house (34).
Checks: the item's smoke trial, both sides; the AI-invariants check; a Full evaluation (any time); reviewer at effort xhigh.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 85 to done (<work sha>, <date>); no push.
End with "DONE 85: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 85: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 86. Artillery
Opus 5.6 · high.

Relations: needs none; never beside 2, 3, 4, 5b, 10, 23b, 32b, 34, 53, 85, 88, 104 (roster and `AI/Commander.cs` items); before none.
```text
Backlog item 86 in /Users/sige/starforge: the game has artillery that fires from behind the line at what others spot. Read item 86 with python3 Tools/backlog.py show 86 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 86, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 86's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: open with a design card (new unit, Mauler role or off-map fire; spotting; set-up; warning; counters), then build what he picks. Rules in World, look in View, the Commander builds and uses it by the same orders.
Checks: the duel table, the spotting check and a Full evaluation named in the item; reviewer at effort xhigh.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 86 to done (<work sha>, <date>); no push.
End with "DONE 86: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 86: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 87. Physics realism: audit, then the picks
Opus 5.6 · high for stage a (an audit, read-only on the code). Stage b: medium for a look pick; high, reviewer xhigh, for one that changes a rule.

Relations (a): needs none; never beside none; before none.

Relations (b): needs 87a; never beside 14, 17, 34b, 85 (the `FXDirector` set and the rig), 109a, 110b (`FXDirector`); before none.
```text
Backlog item 87 in /Users/sige/starforge: what moves in the game behaves as if it had weight. Read item 87 with python3 Tools/backlog.py show 87 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 87, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 87's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: stage a first: the audit list (vehicles, bodies and blasts, shells and debris), then stop at a card where the author picks; stage b builds only the picks. Do not redo 20, 50 or the tree felling.
Checks: every moving class listed with a number or a frame; a before/after trial for each pick; `Tools/quiet_cost.py` at the end.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 87 to done (<work sha>, <date>), or name the finished stage; no push.
End with "DONE 87: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 87: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 88. Squads sometimes do something clever
Opus 5.6 · high, reviewer xhigh.

Relations: needs none; never beside 2, 3, 4, 23b, 32b, 34, 53, 85, 86, 90 (World combat and morale, `AI/Commander.cs`), 109b (World rules), 121 (`World/GameWorld.Squads.cs`); before none.
```text
Backlog item 88 in /Users/sige/starforge: a squad now and then pulls off something clever on its own. Read item 88 with python3 Tools/backlog.py show 88 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 88, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 88's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: propose the tricks and their rate on one card, then build. Decided (2026-12-22): unexpected tactics, not idle life. Rare, both sides alike, only from what the side sees, never against an order, its own random stream.
Checks: `TacticalTrials` as before, a trial forcing each trick, tricks per match counted, a Full evaluation (any time); reviewer at effort xhigh.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 88 to done (<work sha>, <date>); no push.
End with "DONE 88: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 88: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 89. A disrespected knight may leave the field
Opus 5.6 · high, reviewer xhigh.

Relations: needs none; never beside 7, 9b, 12, 14, 22, 32b (`AI/MechBrain.cs` items); before none.
```text
Backlog item 89 in /Users/sige/starforge: a knight petitioned with disrespect may, rarely, leave the battle for good. Read item 89 with python3 Tools/backlog.py show 89 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 89, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 89's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: one card first: what counts as disrespect, the chance, a warning, how he goes, whether another may be raised. Decided (2026-12-22): he leaves for good. The same rule for both sides. His words through the `lore` skill.
Checks: `PetitionTrials` extended as the item says, `BayEdgeCases`, a Quick evaluation; reviewer at effort xhigh.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 89 to done (<work sha>, <date>); no push.
End with "DONE 89: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 89: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 90. Flight spreads: those who run embolden others
Opus 5.6 · high, reviewer xhigh. May run inside the morale round (7 + 12 + 22).

Relations: needs none; never beside 88 (combat and morale files); before none.
```text
Backlog item 90 in /Users/sige/starforge: a soldier who runs can carry shaken comrades with him, within a cap. Read item 90 with python3 Tools/backlog.py show 90 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 90, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 90's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: one card first: confirm the reading (flight spreads) and the cap. Veterans of rank 2 still stand; nothing breaks in the first five minutes; the morale random stream stays its own.
Checks: the morale trial with and without the spread against the card's numbers, a Full evaluation (any time); reviewer at effort xhigh.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 90 to done (<work sha>, <date>); no push.
End with "DONE 90: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 90: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 91. Falling trees hurt
Opus 5.6 · high, reviewer xhigh. Free beside UI, audio and docs items.

Relations: needs none; never beside none; before none.
```text
Backlog item 91 in /Users/sige/starforge: a falling trunk hurts whoever is under it. Read item 91 with python3 Tools/backlog.py show 91 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 91, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 91's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: follow the falling-rubble rules (`World/GameWorld.Rubble.cs`) for who is spared, blame and diving clear; damage by the trunk's size and speed; a Mauler's own pushed tree and a lodged tree hurt nobody. The look of felling stays.
Checks: the felling-over-units trial in the item, `AgentPlay.FellTrial` unchanged, a Quick evaluation with deaths by trees counted; reviewer at effort xhigh.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 91 to done (<work sha>, <date>); no push.
End with "DONE 91: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 91: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 92. The lampwarden's rite for the dead
Opus 5.6 · medium.

Relations: needs none; never beside 22 (celebrants); before none.
```text
Backlog item 92 in /Users/sige/starforge: when a fight has gone quiet, a lampwarden gives the dead their last light as the lore has it. Read item 92 with python3 Tools/backlog.py show 92 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 92, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 92's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: one card: the last light only, or a burial at the wall too. Take the rite from the lore's lines the item names and invent nothing. The wounded come first; no gameplay advantage.
Checks: `WoundTrials.Field` extended as the item says, frames for the author, 0 exceptions; reviewer.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 92 to done (<work sha>, <date>); no push.
End with "DONE 92: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 92: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 93. The Mauler's front: the old shape, enhanced
Opus 5.6 · medium.

Relations: needs none; never beside 95 (and whatever else exports models or runs Build step 2); before none.
```text
Backlog item 93 in /Users/sige/starforge: the Mauler's front loses its cushions: the older shape, with better detail. Read item 93 with python3 Tools/backlog.py show 93 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 93, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 93's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: first a card with three front renders (before `90b3f9f`, after `c905ac2`, today): which parts are the cushions, which version he means. Then rebuild that front with crisp detail; outline, height and group names stay.
Checks: `check_parts.py` and `check_sweep.py` with 0 new flags, renders accepted by the author; `blender-scripting` skill.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 93 to done (<work sha>, <date>); no push.
End with "DONE 93: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 93: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 94. A lore name for "WING ACROSS"
Done (87f39d9): no prompt.

### 95. Nano Banana 3 compared, a few textures made again
Opus 5.6 · medium.

Relations: needs none; never beside 93 (and whatever else runs Build steps 1-2); before none.
```text
Backlog item 95 in /Users/sige/starforge: know whether Nano Banana 3 makes better art than what is committed, and replace the few pictures where it does. Read item 95 with python3 Tools/backlog.py show 95 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 95, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 95's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: check the model's name, access and terms first (`gemini` skill), then three or four same-prompt pairs on one card; make again only what the author picks, through the existing packers. No sweep of all the art.
Checks: pairs at equal size and prompt, tile seams measured, `check_licences.py`, a capture before and after for each replaced picture.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 95 to done (<work sha>, <date>); no push.
End with "DONE 95: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 95: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 96. Prologue on Matins: a walk, a drive, a lumen service
Opus 5.6 · xhigh (design) / Opus 5.6 · medium (build). Design any time.

Relations (a): needs none; never beside none; before none.

Relations (b): needs 96a, 31a (phase 1, done); never beside 9b, 35, 48 (menu files), 111b (menu and UI files); before none.
```text
Backlog item 96 in /Users/sige/starforge: a skippable prologue on Matins that comes before "Since the Lift". Read item 96 with python3 Tools/backlog.py show 96 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 96, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 96's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: design stage only: route, length, what is taught, what the lore tells, what is built, ending in cards; no code. Lore additions for Matins need his OK. The real places are not named in any committed file (project memory `matins-prologue-places`, or ask him). Map data only after its licence is checked.
Checks: every open point of the item answered by card and the design written under `docs/campaign/`, without the real town's name.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 96 to done (<work sha>, <date>), or name the finished stage; no push.
End with "DONE 96: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 96: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 97. A licence that lets only us sell it
Done (91ce483): no prompt.

### 98. Signed downloads and installers, macOS and Windows
Opus 5.6 · medium.

Relations: needs 97 (done); needs later 40 (the Windows half; the macOS half can go first); never beside 127 (`Editor/BuildMac.cs`, the release texts), 132 (`Editor/BuildMac.cs`); before 99 (and before the page of 45 goes public).
```text
Backlog item 98 in /Users/sige/starforge: players download a signed game that macOS and Windows open without a warning. Read item 98 with python3 Tools/backlog.py show 98 (index row, card answers, dependencies).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 98, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 98's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: first a card with prices and choices from the vendors' own pages. The author makes the accounts and holds the keys; never ask for a key, never commit one. Then the build steps and docs/building.md.
Checks: `spctl --assess` and `stapler validate` on the downloaded app; `signtool verify /pa`, install and uninstall on the author's Windows PC.
Rules: licences, lore, AI invariants, verify-change where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 98 to done (<work sha>, <date>); no push.
End with "DONE 98: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 98: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 99. Final licence and legal review before release
Opus 5.6 · high. The last step before anything is published.

Relations: needs 44 (done), 97 (done), 98, 132; never beside none; before 46 (and before the page of 45 goes public).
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
Sonnet 5.6 · medium. Docs only; not before `python3 Tools/look_first.py` counts 10 sessions since the rule.

Relations: needs none; never beside none; before none.
```text
Backlog item 102 in /Users/sige/starforge: decide from numbers whether the "look before you make" rule stays. Read item 102 with python3 Tools/backlog.py show 102.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 102, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: run python3 Tools/look_first.py; under 10 sessions since the rule, stop and say BLOCKED. Else set 102's index status to in progress (<this session's title>, <date>).
Scope: its two halves against the baseline (docs/measurements.md, Process), with and without --strong, --list for outliers, --asks and the `Looked` lines since (git log -p: messages and docs/backlog.md's history) read by hand: how many findings were used, and what they changed. From the same sessions' transcripts, the item's one line per session on model, effort, cost and the reviewer's worst finding. Then one card: keep, reword or drop the CLAUDE.md line, with the numbers, and any model or effort row the lines speak against. Do only what he picks.
Checks: the numbers recorded beside the baseline; python3 Tools/backlog.py lint.
Commit only your files (checkpoint skill; docs/backlog.md with only your hunks), then a follow-up commit setting 102 to done (<work sha>, <date>); no push.
End by updating your SESSION_TABLE.md line and closing your message with "DONE 102: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 102: <why>").
```

### 103. Doe, elk and bear in the wildlife
Opus 5.6 · medium. The first asset under CC BY 4.0.

Relations: needs none; never beside 65 (`View/Fauna.cs`), 107 (`View/Fauna.cs`), 109a (`View/Fauna.cs`); before none.
```text
Backlog item 103 in /Users/sige/starforge: a doe, an elk and a bear live on the map beside the wolf, fox, eagle and songbirds. Read item 103 with python3 Tools/backlog.py show 103.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 103, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 103's index status to in progress (<this session's title>, <date>), re-check the three licence records, then ask the author by card to download the models signed in to his Sketchfab account and say where they lie.
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: a rig test in Blender first (doe, then the known faults of the elk and bear); a picture on a card before the build; an animal whose rig cannot be mended is left out and named. View only and fog-fair, like the rest of the wildlife.
Checks: FaunaTrials with the new kinds; check_licences.py online with the new CC BY entries; `Tools/quiet_cost.py`.
Rules: licences (register, README, Credits, LICENSES/CC-BY-4.0.txt in the same change), blender-scripting, verify-change, measure-performance; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 103 to done (<work sha>, <date>); no push.
End with "DONE 103: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 103: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 104. Own models for the wing units: Pathfinder, Yeoman, Douser, Wain
Design first: the author picks which get a model and approves the look by card; the build follows it.

Relations: needs none; never beside 2, 3, 4, 10, 34, 86 (one roster round, `build_roster.py`); before none.
```text
Backlog item 104 in /Users/sige/starforge: the wing units Pathfinder, Yeoman, Douser and Wain get their own models (or the author decides they keep the nearest kit). Read item 104 with python3 Tools/backlog.py show 104.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 104, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 104's index status to in progress (<this session's title>, <date>), then do the look: the lore section for the wings, the four units in PrefabBuilder and build_roster, and record it in the item as Looked.
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: the design stage ends in an AskUserQuestion card (which units get a model, the wing colour and the look of each, with sheets and prompts from docs/lore/prompts.md) and writes no model code. The build comes in a second session after the card. Shared parts and the infantry armour layer stay as they are.
Checks: check_parts.py against a committed copy with no new flag; ModelSheet A against C (untouched models read 0); preview_model.py for each unit; triangle counts in docs/measurements.md.
Rules: lore (section 13 first), licences (any generated art is ours through the gemini skill, no outside asset), blender-scripting, lore, Editor only through queue.py; cards for the author's word.
Commit: checkpoint skill, docs/backlog.md and docs/backlog-prompts.md with only their hunks; no push.
End with "DONE 104: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 104: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 105. Guns on a wall: what is left, and two trials that test nothing
Done (0bcf63f): no prompt.

### 106. The commit's compile check reads another session's AI rules table
Done (b112940): no prompt.

### 107. Wildlife and flowers keep the hours of day and night
Opus 5.6 · medium.

Relations: needs none; never beside 65, 103 (`View/Fauna.cs`), 109a, 110b (`SF_Tree`, shaders); before none.
```text
Backlog item 107 in /Users/sige/starforge: animals and flowers follow the hour: no birds at night, night animals out, flowers closed. Read item 107 with python3 Tools/backlog.py show 107.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 107, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 107's index status to in progress (<this session's title>, <date>); then find night animals with a usable licence and read the lore for glowing plants, and ask one AskUserQuestion card with pictures: which animals, which plants glow, and any lore line.
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: as the author's cards in the item say (2026-12-23, do not ask again). View only. Birds heard are 65's. Mind the item's traps: the reckoning at night, fog fairness, flicker.
Checks: the item's trial on forced day, night and Quenching maps with its targets; day flowers unchanged in captures; a burst; check_licences.py; `Tools/quiet_cost.py`; reviewer.
Rules: licences, lore, blender-scripting, verify-change, measure-performance; Editor only through queue.py; cards for the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 107 to done (<work sha>, <date>); no push.
End with "DONE 107: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 107: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 108. Santa hats at Christmas
Done (a7f4784): no prompt.

### 109. Fire that burns for real: trees, burnt buildings, men keep out
Opus 5.6 · medium for stage a (the look); high, reviewer xhigh, for stage b (a World rule). One stage a session.

Relations (a): needs none; never beside 14, 17, 34b, 85, 87b, 110b (the `FXDirector` set), 65, 103 (`View/Fauna.cs`), 107 (both); before none.

Relations (b): needs none; never beside 32b, 88 (World rules); before none.
```text
Backlog item 109 in /Users/sige/starforge: a fire burns trees and buildings believably, and men keep out of it. Build one stage: a (the look) unless the author names b (the rule). Read item 109 with python3 Tools/backlog.py show 109.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 109, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 109's index status to in progress (<this session's title>, <date>); for b, first a card with the item's open questions (how much it hurts, who counts as men).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: as the item's stage and the author's cards say (2026-12-23, do not ask again). a is presentation only. b holds for both sides and leaves how fire starts and spreads as it is. Mind the item's traps. Battle damage is 15's.
Checks: the item's check for the stage, with its targets; `Tools/quiet_cost.py` for (a), the Full (b) at any time; reviewer.
Rules: licences, AI invariants, blender-scripting, verify-change, measure-performance; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 109 to done (<work sha>, <date>), or name the finished stage; no push.
End with "DONE 109: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 109: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 110. Graphics improvement run: audit, then the picks
Opus 5.6 · high for stage a (an audit, no edits), medium for stage b. The audit gains from 27's new trees but does not wait; b may share one fps pair with 87b.

Relations (a): needs none; never beside none; before none.

Relations (b): needs 110a; never beside 14, 17, 34b, 85, 87b, 109a (the `FXDirector` set), 107, 120, 124 (shaders, wrecks); before none.
```text
Backlog item 110 in /Users/sige/starforge: find what looks weakest in the game, then mend what the author picks. Read item 110 with python3 Tools/backlog.py show 110.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 110, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 110's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: stage a first: the ranked list with captures, then stop at a card where the author picks; stage b builds only the picks. Physics is 87's; name the items that already own a weakness. Do not propose again what 70 and 71 tried.
Checks: every view the item lists has a capture; a before/after pair for each pick; `Tools/quiet_cost.py` at the end (the HUD and Mech pictures wait for the monthly run); reviewer for b.
Rules: licences, lore, verify-change, measure-performance where they apply; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 110 to done (<work sha>, <date>), or name the finished stage; no push.
End with "DONE 110: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 110: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 111. UX run: audit, then the picks
Opus 5.6 · high for stage a (an audit, no edits), medium for stage b. The audit gains from the campaign page (31's slice) but does not wait.

Relations (a): needs none; never beside none; before none.

Relations (b): needs 111a; never beside 9b, 31c, 34b, 35, 48, 96b (menu and UI files); before none.
```text
Backlog item 111 in /Users/sige/starforge: find what slows, misleads or escapes a player, then mend what the author picks. Read item 111 with python3 Tools/backlog.py show 111.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 111, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 111's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: stage a first: the two walks (a new player, a veteran) and the ranked list, then stop at a card where the author picks; stage b builds only the picks. Out: tooltips and hints (48), books (35), campaign screens (31). The author's earlier rulings are in the item.
Checks: both walks covered step by step with a capture or a count; each pick measured before and after; UXTrials and MenuTrials pass; reviewer for b.
Rules: lore for any player-facing text, AI internals never shown, verify-change; Editor only through queue.py; an AskUserQuestion card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 111 to done (<work sha>, <date>), or name the finished stage; no push.
End with "DONE 111: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 111: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 113. Third-person-only effects (ringing ears after a blast)
Opus 5.6 · medium.

Relations: needs 28 (done); never beside 9b, 60, 61, 64, 65 (`View/AudioDirector.cs`, the third-person camera); before none.
```text
Backlog item 113 in /Users/sige/starforge: effects heard and seen only in the third-person view, first a ringing and muffled hearing after a nearby blast. Read item 113 with python3 Tools/backlog.py show 113.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 113, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 113's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Then one card for the item's open questions (which effects besides the ringing, cutscene and Mech view, default on or off), before building.
Scope: view and audio only; no rule, order or AI change; the RTS view stays exactly as now. The ringing has its own setting. Anything from outside is licence checked and registered.
Checks: the trial item 113 describes, with its numbers; ThirdPersonTrials.Run and AudioTrials.Fight still pass; sound-judge for the tone; reviewer by CLAUDE.md's rule.
Work by the project's rules (licences, verify-change, Definition of done); Editor only through queue.py; ask the author by AskUserQuestion card for anything that needs his word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then a follow-up commit setting 113 to done (<work sha>, <date>); no push.
End with "DONE 113: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 113: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 114. Weekly maintenance: tools, backlog, backups, disk, licences
Opus 5.6 · medium. Repeats every week: the prompt stays, the item is never `done`.

Relations: needs none; never beside none; before none.
```text
Backlog item 114 in /Users/sige/starforge: this week's maintenance run, a report on the six parts and the mechanical fixes. Read item 114 with python3 Tools/backlog.py show 114 (the parts, what is out, the last run's numbers).
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 114, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 114's index status to in progress (<this session's title>, <date>).
Scope: parts 1-5 every run, part 6 when its last audit is 4 or more weeks old. Versions and advisories come from the vendors' pages, not from memory. Fix only what the backlog skill calls safe without asking. Install, push and delete nothing without his word.
Then one round of cards: upgrades worth a session, stale items (keep, park, drop), what to delete (names and sizes), whether to push. Do what he picks; an upgrade gets its own session.
Checks: item 114's Check line, each number beside the last run's.
Commit: checkpoint skill, only your hunks; subject "Weekly maintenance: <date>, <main result>", and a body line "Backlog garden: <what>" if you did a garden pass. In the same commit set 114 back to open (weekly; last run <date>) and rewrite its Last run, Last notes audit and State lines; no push unless he said so.
End with "DONE 114: <sha>; check: <the numbers>; open: <items or none>" (or "BLOCKED 114: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 115. An order dropped when the NavMesh is rebuilt
Done (e11e503): no prompt.

### 116. Hills stop tower shells
Opus 5.6 · high, reviewer by CLAUDE.md's rule. May share its Editor Full with 115.

Relations: needs none; never beside none; before none.
```text
Backlog item 116 in /Users/sige/starforge: a vehicle behind a hill is safe from towers and bay guns, and they do not aim at what their shells cannot reach. Read item 116 with python3 Tools/backlog.py show 116.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 116, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 116's index status to in progress (<this session's title>, <date>); then turn the rise scene's target round and show it failing on the old rule.
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: the Sentinel and the Mech Bay's gun, the shell and the aim together, first picks too. Out: soldiers' rules, mortars and other arcing rounds, other guns unless the author says so. A card, with the numbers, on whether towers get something back.
Checks: BugTrials.GiveWayTower with the turned scene; BugTrials.TowerLines on map 1000, before and after; BugTrials.Targeting 4 of 4; one Editor Full at the end; reviewer.
Rules: verify-change, editor-queue; AI invariants; a card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 116 to done (<work sha>, <date>); no push.
End with "DONE 116: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 116: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 117. The Mech-Hunter strong enough for today's Mech
Opus 5.6 · high, reviewer by CLAUDE.md's rule. May share its Editor Full with 118.

Relations: needs none; never beside 118 (`Editor/PrefabBuilder.cs`); before none.
```text
Backlog item 117 in /Users/sige/starforge: a Mech-Hunter with four Troopers beats a bare Mech again. Read item 117 with python3 Tools/backlog.py show 117.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 117, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 117's index status to in progress (<this session's title>, <date>); then run RosterTrials.Hunter on the unchanged rules.
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: the lance's damage against the Mech (the author, 2026-12-26: stronger, the Mech a bit more vulnerable). The Ironclad stays down in 2 shots. Out: its price, reach, the one-a-side rule, the Mech's hull.
Checks: RosterTrials.Hunter (about 6 shots, the fair fight won, 0 errors) and AuditTrials.HunterOdds, before and after, with Tools/lab.py; one Editor Full at the end; reviewer.
Rules: verify-change, editor-queue; AI invariants; docs/gameplay.md and docs/mechs.md where they give the number; lore section 13's rules table.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 117 to done (<work sha>, <date>); no push.
End with "DONE 117: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 117: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 118. Scorcher and Thumper: weak in battle too? Do Skimmer raids pay?
Opus 5.6 · high, reviewer by CLAUDE.md's rule. May share its Editor Full with 117.

Relations: needs none; never beside 117 (`Editor/PrefabBuilder.cs`); before none.
```text
Backlog item 118 in /Users/sige/starforge: say with numbers whether the Scorcher and the Thumper are weak in real battles and whether Skimmer raids pay, then raise them if the author wants it. Read item 118 with python3 Tools/backlog.py show 118.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 118, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 118's index status to in progress (<this session's title>, <date>); then measure, no tuning.
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: mixed armies of equal ore with and without the Scorcher and the Thumper, against infantry in cover, on several maps; for the Skimmer its raids on Diggers instead (AIReview.RaidTrial, the ore both sides lose); then a card with the numbers (leave, or what to raise). Out: other units' numbers, new abilities.
Checks: those fights with Tools/lab.py, before and after a change; RosterTrials.Duels once at the end; one Editor Full only when a number changed; reviewer.
Rules: verify-change, editor-queue; AI invariants; a card for anything that needs the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 118 to done (<work sha>, <date>); no push.
End with "DONE 118: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 118: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 119. A lone deserter falls before he fires back
Opus 5.6 · medium, reviewer only if a rule changes.

Relations: needs none; never beside 12, 122, 123 (`World/Unit.cs`, the deserters); before none.
```text
Backlog item 119 in /Users/sige/starforge: say with numbers whether a lone deserter can answer an attack at all, then mend the trial or, on the author's card, the rule. Read item 119 with python3 Tools/backlog.py show 119.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 119, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 119's index status to in progress (<this session's title>, <date>); then measure, no rule change.
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: MoraleTrials.Stranded over at least 20 fights, a loyal Trooper on Hold on the same spot as the control. Both fall alike: only the trial changes. The deserter alone is helpless: a card with the numbers first. Out: deserters and their own Mech (12), men still running.
Checks: the share of fights in which he fires, before and after, with Tools/lab.py --fast; if a rule changes also MoraleTrials.Desert, PunishInterrupted and BugTrials.CampDrift, and the reviewer.
Rules: verify-change, editor-queue; BugTrial.Out, not Unit.Live, for who still fights; docs/gameplay.md if what the player sees changes.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 119 to done (<work sha>, <date>); no push.
End with "DONE 119: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 119: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 120. The red Skitter hard to tell by night from far out
Opus 5.6 · medium, reviewer only if a shader every unit uses changes.

Relations: needs none; never beside 110b (shaders), 125 (`Editor/ReadabilityTrials.cs`); before none.
```text
Backlog item 120 in /Users/sige/starforge: in the held tactical view every unit reads as its side's, the red Skitter by night at the farthest zoom too. Read item 120 with python3 Tools/backlog.py show 120.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 120, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 120's index status to in progress (<this session's title>, <date>); then find out which of its pixels miss and why, no change yet.
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: the tactical view's colour on the unit, for every red unit alike. Out: the Skitter's own look without the key (a card if the cause lies there), the markers, new keys or settings.
Checks: ReadabilityTrials.RunTactical once at the end in the Editor (0 of 1,008 cases under 0.6, dE 30 or more) and its pictures looked at; RunMarkers if the shared colours move; Tools/quiet_cost.py if the shader costs more a pixel.
Rules: verify-change, editor-queue; no shader keyword without Build step 5; side colours go by wing, not by team.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 120 to done (<work sha>, <date>); no push.
End with "DONE 120: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 120: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 121. A squad's own smoke silences its call for aircraft
Opus 5.6 · high, reviewer by CLAUDE.md's rule.

Relations: needs none; never beside 34b, 85, 88 (`World/GameWorld.Squads.cs`, smoke); before none.
```text
Backlog item 121 in /Users/sige/starforge: a squad held down by a tank calls for aircraft also when its own smoke hides the tank. Read item 121 with python3 Tools/backlog.py show 121.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 121, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 121's index status to in progress (<this session's title>, <date>); then add the measured case to TacticalTrials.Squads and see it fail.
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: the report's rule in GameWorld.Squads, for both sides alike and only from what the side has seen. Out: the smoke itself (85), what the AI does with a call, new reports.
Checks: TacticalTrials.Squads with the new part (each of at least 6 squads calls once within 12 s; 0 calls when the tank is gone; four against ten still fall back first), Tools/ai_invariants, air calls and aircraft sent in an AI match before and after, one Quick; reviewer.
Rules: AI invariants (sight only through Sees and Visible); verify-change, editor-queue; docs/gameplay.md and docs/ai.md if what they say changes.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 121 to done (<work sha>, <date>); no push.
End with "DONE 121: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 121: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 122. A light vehicle shut in by its own parked army
Opus 5.6 · high, reviewer by CLAUDE.md's rule. May share its Editor Full with 117 or 118.

Relations: needs none; never beside 12, 119, 123 (`World/Unit.cs`), 32b (World rules); before none.
```text
Backlog item 122 in /Users/sige/starforge: a unit sent out of its own parked army gets out. Read item 122 with python3 Tools/backlog.py show 122.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 122, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 122's index status to in progress (<this session's title>, <date>); then build the trial from the item's case and find out who stops whom, no rule change yet.
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: parked friends making way for a moving one, for every ground unit and both sides. A card with two or three cures and what each looks like before one is built. Out: units in a fight, on Hold or bracing, Diggers, enemies, new keys.
Checks: the new trial over three maps (0 of 60 shut in after 20 s, none standing over 1.5 s, nobody displaced over 3 m), AgentPlay.OrderTrial (0 dropped), DefenceTrials for men in position, one Editor Full, Tools/quiet_cost.py; reviewer.
Rules: verify-change, editor-queue; never read "no path" as arrival; docs/gameplay.md if what the player sees changes.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 122 to done (<work sha>, <date>); no push.
End with "DONE 122: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 122: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 123. A move order that ends a few metres short in a fight
Opus 5.6 · high, reviewer by CLAUDE.md's rule if the rule changes. Good beside no other World session.

Relations: needs none; never beside 12, 119, 122 (`World/Unit.cs`), 32b (World rules); before none.
```text
Backlog item 123 in /Users/sige/starforge: a man sent somewhere ends his order at the goal, or the test can say why not. Read item 123 with python3 Tools/backlog.py show 123.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 123, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 123's index status to in progress (<this session's title>, <date>); then let OrderTrial say how each short end came about, no rule change yet.
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: the end of a Move short of its goal. The trial's count if the ground allows no nearer; else the smallest change to NoteWay/KeepGoing. Out: spacing at a goal, stops under fire, item 122.
Checks: AgentPlay.OrderTrial on maps 1000-1003 (0 dropped, each short end explained), NavTrials.Rebuild (0 dropped), StallTrial (0 cut off); one Editor Full only if the rule changes; reviewer then.
Rules: verify-change, editor-queue; never read "no path" as arrival.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 123 to done (<work sha>, <date>); no push.
End with "DONE 123: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 123: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 124. A thrown soldier's joints stretch for a moment
Opus 5.6 · medium, reviewer (a View change).

Relations: needs none; never beside 110b (the `UnitWreck` set); before none.
```text
Backlog item 124 in /Users/sige/starforge: no soldier's joint comes apart as he is thrown, or the author says it does not matter. Read item 124 with python3 Tools/backlog.py show 124.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 124, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 124's index status to in progress (<this session's title>, <date>); then name the joint and photograph the worst moment, close up and from the match camera. Not to be seen from the match camera: a card with both pictures, before any change.
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: the stretch as a limp soldier strikes the ground, all six kinds. Out: the falls themselves, wounds, the old look.
Checks: SoldierAnimTrials.Falls on maps 1000-1002 (no gap over 8 cm in 189 falls, no other miss more), Rough, GroundLook, pictures looked at; Tools/quiet_cost.py if the physics step changes.
Rules: verify-change; test all six kinds; a trial that draws needs its display parts on.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 124 to done (<work sha>, <date>); no push.
End with "DONE 124: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 124: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 125. No night reading for the Sentinel and the Mech Bay in the recognition test
Opus 5.6 · medium, no reviewer (trial code). Its last run may serve 120, if both are done one after the other.

Relations: needs none; never beside 120 (`Editor/ReadabilityTrials.cs`); before none.
```text
Backlog item 125 in /Users/sige/starforge: the recognition test reads the Sentinel and the Mech Bay by night too. Read item 125 with python3 Tools/backlog.py show 125.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 125, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 125's index status to in progress (<this session's title>, <date>); then count which cases the trial skips and why.
Scope: ReadabilityTrials alone: both buildings read by night, a skipped unit reads NOT JUDGED. Out: any change to how they look (a miss is a card), item 120.
Checks: ReadabilityTrials.RunTactical once at the end in the Editor (0 cases skipped, night rows for every type, the two shares written down in docs/measurements.md), its pictures looked at.
Rules: verify-change, editor-queue; trial code alone gets no before and after runs.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 125 to done (<work sha>, <date>); no push.
End with "DONE 125: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 125: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 126. Only the lampwarden wears white: soldiers' shirts dyed
Opus 5.6 · medium, no reviewer (one colour).

Relations: needs none; never beside none; before none.
```text
Backlog item 126 in /Users/sige/starforge: in the prologue's walk only the lampwarden is in white. Read item 126 with python3 Tools/backlog.py show 126.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 126, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 126's index status to in progress (<this session's title>, <date>); then photograph the walk as it is and name every figure in white.
Scope: the shirts of soldiers out of their iron, undyed brown-grey (his card, 2026-12-27), in all three rigs. A card with before and after pictures before it goes in. Out: the alb, the veil, the hospital's sheets, the shirt's cut.
Checks: CampaignTrials.SliceWalk pictures measured (shirts at most 60% of the alb's brightness in the same light, apart from the trousers, no other figure in white), ModelSheet A against C (untouched models exactly 0).
Rules: lore, blender-scripting, verify-change; Editor only through queue.py.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 126 to done (<work sha>, <date>); no push.
End with "DONE 126: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 126: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 127. The download says why the system blocks it
Opus 5.6 · medium, no reviewer. If 98 is done first, only the Windows half is left.

Relations: needs none; needs later 40 (the Windows text); never beside 98 (`Editor/BuildMac.cs`, the release texts), 132 (`Editor/BuildMac.cs`); before none.
```text
Backlog item 127 in /Users/sige/starforge: a player whose Mac stops the game learns why, and how to open it, before giving up. Read item 127 with python3 Tools/backlog.py show 127.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 127, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 127's index status to in progress (<this session's title>, <date>); then open a really quarantined copy of the release and write down the system's messages word for word.
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: one short plain text in four places (his card, 2026-12-27): the read-me, the README, docs/store-draft.md and the window of a macOS disk image made here, unsigned. A card with the text and a picture of the window before it goes in. Out: signing and accounts (98), Windows until 40, Terminal commands, switching a protection off.
Checks: Tools/check_release.py with the disk image in it; the quoted message is the real one and the steps open the app (his clicks in System Settings, one card); the four places agree.
Rules: licences for anything drawn, lore for names, editor-queue; docs/releasing.md and docs/building.md kept current; nothing is uploaded.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 127 to done (<work sha>, <date>); no push.
End with "DONE 127: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 127: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 128. Code review bugs: AI sight, spatial queries, morale, leaks
Opus 5.6 · high, reviewer xhigh for `AI/` and `World/` rule fixes. Check `SESSION_TABLE.md` for peers touching `AI/Commander.cs`, `AI/MechBrain.cs`, `World/GameWorld.cs`, `View/AudioDirector.cs`, or `View/FXDirector.cs`.

Relations: needs none; never beside 129 (same files across `World/`, `AI/`, `View/`); before none.
```text
Backlog item 128 in /Users/sige/starforge: fix the verified bugs from the 2026-12-28 code review. Read item 128 with python3 Tools/backlog.py show 128.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 128, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 128's index status to in progress (<this session's title>, <date>); re-verify each listed line still exists before editing.
Scope: fix the High, Medium and Low bugs listed in item 128 (starting with fog-of-war ore reads, Mech focus-fire allegiance, `foe.mech.design` null deref, `EnemiesNear`/`UnitsNear` spatial-hash padding, morale crisis third-party damage, and `Texture2D`/`AudioClip`/casing leaks). Out: item 129's allocation/caching improvements, unrelated refactors.
Checks: `Tools/ai_invariants/check.py` and `controls.py`; targeted play-mode trials for `CmdCancelTrain`, `BeginHulks`, `EnemiesNear`/`UnitsNear`, morale crisis, and resource destruction across two scene reloads; one Editor Quick/Full eval for the AI and World rule changes; `reviewer` (`effort: "xhigh"` for AI/World rule changes).
Rules: AI invariants, verify-change, editor-queue; Editor only through queue.py; cards for any behaviour change that is not a clear bug fix.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 128 to done (<work sha>, <date>); no push.
End with "DONE 128: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 128: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 129. Code review improvements: allocations, caching, O(N²) scan
Opus 5.6 · high. Check `SESSION_TABLE.md` for peers touching `AI/Commander.cs`, `AI/MechBrain.cs`, `World/GameWorld.cs`, `View/PlayerController.cs`, or `Campaign/CampaignData.cs`.

Relations: needs none; never beside 128 (same files across `World/`, `AI/`, `View/`); before none.
```text
Backlog item 129 in /Users/sige/starforge: land the verified performance and hygiene improvements from the 2026-12-28 code review. Read item 129 with python3 Tools/backlog.py show 129.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 129, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 129's index status to in progress (<this session's title>, <date>); re-verify each listed line still exists before editing.
Scope: fix the items listed in item 129 (`IncomingForce` O(N²) scan, `GroundAreas`/`FootAreas` caching, `NearestFreeNode` via `OreNodes`, `Commander`/`MechBrain`/`ScriptedOpponent`/`PlayerController` scratch-list reuse, `Railgun`/`TickGuns` hoisting, `Perception.Observe` guard, `CampaignData` seal/trim consistency, dev-flag cleanup, `DisplaySettings` note). Out: behaviour changes, item 128's bug fixes.
Checks: `python3 Tools/quiet_cost.py` (no frame-cost regression; record allocation numbers), play-mode trial confirming `NearestFreeNode`, `GroundAreas`, `IncomingForce`, and `CampaignData.Save`/`Sane` match prior behaviour; `reviewer` (`effort: "high"`).
Rules: AI invariants, verify-change, measure-performance, editor-queue; Editor only through queue.py.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 129 to done (<work sha>, <date>); no push.
End with "DONE 129: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 129: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 130. Why the due weekly maintenance was not handed out
Opus 5.6 · medium. Priority (the author, 2026-12-31).

Relations: needs none; never beside none; before none.
```text
Backlog item 130 in /Users/sige/starforge: find why a session asked for a backlog item did not hand out the due weekly maintenance, and fix the cause. Read item 130 with python3 Tools/backlog.py show 130.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 130, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 130's index status to in progress (<this session's title>, <date>).
Scope: find the session in the transcripts and say what it was asked, ran and saw; test the item's first-look findings, do not assume them. Fix the cause in the skill, tool or hook that failed, as small as will hold. Make the run due every two weeks instead of weekly (the author, 2026-12-31; the places are in the item). Out: running the maintenance itself, game code.
Checks: item 130's Check line; `backlog.py lint` 0 errors.
Commit: checkpoint skill, only your hunks, then set 130 to done (<work sha>, <date>); no push.
End with "DONE 130: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 130: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```

### 132. Review the privacy check, close its network gap
Opus 5.6 · medium.

Relations: needs none; never beside 98, 127 (`Editor/BuildMac.cs`, the release texts); before 99.
```text
Backlog item 132 in /Users/sige/starforge: docs/gdpr-and-privacy-check.md is reviewed and true of the build players get. Read item 132 with python3 Tools/backlog.py show 132.
Before starting: check Art/Source/staged/SESSION_TABLE.md and python3 Tools/backlog.py parallel <running> 132, add your line with `touches: <files/areas>`; if it overlaps a RUNNING session's, message that session once (≤3 lines) to settle order, else no message; then go on.
First step: set 132's index status to in progress (<this session's title>, <date>).
Research first (CLAUDE.md): before the first draft or edit, web research on how other games or tools do this (inspiration, known traps), on top of any Looked line in the item; show the author 3-5 findings with links and what each changes here; record them as Looked.
Scope: the document checked against the code and the official texts; Gap 1 and the summary rewritten for the release build; the privacy line for the store draft and the README. One card: should the test build and builds from the public source stop reporting too? Out: a lawyer's opinion.
Checks: check_release.py on a fresh release build (0 Unity addresses, 0 connections at the title and in a match); each claim traced to a file or source.
Rules: licences, verify-change, editor-queue; Editor only through queue.py; a card for the author's word.
Commit: checkpoint skill, docs/backlog.md with only its hunks, then set 132 to done (<work sha>, <date>); no push.
End with "DONE 132: <shas>; check: <named check + number>; open: <items or none>" (or "BLOCKED 132: <why>") as the last line of your closing message, and update your line in SESSION_TABLE.md.
```
