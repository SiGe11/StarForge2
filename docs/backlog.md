# Quenchstone feature backlog

The author's ideas for the game that are **not in it yet**, made from the author's notes of
2026-12-08 (Hungarian and English, merged, duplicates folded, contradictions marked).
Notes already covered by the game are under [Not listed: already in the game](#not-listed-already-in-the-game).

## How to use this file (people and agents)

- **"Implement N"** means the item numbered N below. Read it whole (its notes and open
  questions), then the area notes it names, before planning.
- **The number is the item's permanent ID.** Never renumber or reuse one; a new idea goes at
  the end with the next free number. A dropped idea stays with status `dropped` and a reason.
- **Status lives only in the index table** (one place, so it cannot drift): `open`,
  `in progress (<session or branch>, <date>)`, `done (<commit>, <date>)`, `dropped (<reason>)`.
  Set `in progress` when work starts and `done` in the same commit as the work, or the commit
  right after it.
- **Before starting any feature, search this file** for it (by name and by the "From notes"
  lines): if it is here, update its status; if a round delivers part of an item, say which
  part in the item's text and leave it `in progress`.
- **Standing rule for every new unit, weapon or mechanic** (from the notes: "always bring the
  AI and the physics along"): it ships with the opponent AI using it (and answering it), the
  Mech's AI weighing it, and its physics and presentation (wrecks, blasts, sounds), not as a
  later item. The `scout` agent lists every touch point for a new unit.
- **Model column**: the suggested Claude model and reasoning effort for the session that does
  the work, by the project's mapping: Sonnet 5.5 for scoped single-area work with a named check,
  Opus 5.5 high for cross-file gameplay, xhigh for AI/Perception/NavMesh/balance, max only for
  novel design. **Ultracode** (`/effort ultracode`: xhigh plus automatic parallel subagents,
  very costly) only for read-only sweeps that split into independent parts, never for edits
  (one Editor, one working tree). The column's last part marks it: **yes** = the whole session;
  `yes (the sweep)` = only that read-only pass, then the stage's own effort (the session stops and
  asks the author to switch `/effort`); `no` = never. `(was Fable)` marks a row that named Fable
  before 2026-12-19: it goes back to Fable, by the author's card, once he has access. Choosing a row: the `backlog` skill, section 4.
- **Reading, adding, prompts, dependencies, gardening:** the `backlog` skill
  (`.claude/skills/backlog/`). This file and backlog-prompts.md are past a plain Read:
  `python3 Tools/backlog.py show N | find WORDS | next | deps | parallel N M | lint` prints what a
  task needs. Write relations on both items with the words it reads (needs N, comes before N,
  never beside N, may share one ... with N, merged into N).
- **Handing items to sessions** (who picks, the session cap, one per file area, the session
  prompt, DONE lines with SHAs): the `pm-session` skill (`.claude/skills/pm-session/`).
  A sample prompt for each session is in [backlog-prompts.md](backlog-prompts.md); the session handing it out
  brings it up to date, and a new item gets its prompt there in the same change.
- Every item still goes through the project's rules: licences for anything from outside, lore
  canon (a lore change needs the author's OK), the AI invariants, verification and the
  Definition of done.

## Index

| # | Feature | Area | Status | Model · effort · ultracode |
|---|---|---|---|---|
| 1 | Drones (three kinds) | Units | done (already in the game, per the author 2026-12-08) | Opus 5.5 · high · no |
| 2 | Heavy bomber | Units | open | Opus 5.5 · xhigh · no |
| 3 | Light tank | Units | open | Opus 5.5 · high · no |
| 4 | Engineer: repairs vehicles and structures | Units | open | Opus 5.5 · xhigh · no |
| 5 | Field works: bridges, ramps, cover, trenches | Units / World | open | Opus 5.5 · xhigh (after an Opus 5.5 max design, was Fable) · no |
| 6 | Hover units cross deep water | Units / World | open | Opus 5.5 · xhigh · no |
| 7 | A Scorcher's fuel can burst when hit | Units | open | Opus 5.5 · high · no |
| 8 | Mech-Hunter Programme needs a Mech Bay and an Armory (13 merged in) | Units | open | Opus 5.5 · xhigh (8 alone: Sonnet 5.5 · high) · no |
| 9 | Mech mode: fit your own Mech | Modes | open | Opus 5.5 max (design, was Fable), Opus 5.5 xhigh (build) · no |
| 10 | Many more Mech parts | Mech | open | Opus 5.5 · high · no |
| 11 | Matches without Mechs | Mech | open | Opus 5.5 · xhigh · no |
| 12 | Deserters answer the Mech | Mech | open | Opus 5.5 · high, reviewer xhigh · no |
| 13 | Mech and opponent weigh enemy Mech-Hunters | AI | merged into 8 (the author's card, 2026-12-19) | - |
| 14 | Smoke: counterplay and less of it | Combat | open | Opus 5.5 · high · no |
| 15 | Visible damage on structures, vehicles, soldiers | Look | open | Opus 5.5 · high · no |
| 16 | Missed rounds mark the ground | Look | done (258751c, 2026-12-09; fps b0d0cab: no cost) | Sonnet 5.5 · medium · no |
| 17 | Better air dogfights | Combat | open | Opus 5.5 · high, reviewer xhigh · no |
| 18 | Fire starts less often, spreads the same | World | done (already in the game, per the author 2026-12-08) | Sonnet 5.5 · medium · no |
| 19 | Burning buildings look better | Look | done (258751c, 2026-12-09; fps b0d0cab: no cost) | Opus 5.5 · high · no |
| 20 | Explosion debris falls with weight | Look | done (258751c, 2026-12-09; fps b0d0cab: no cost) | Sonnet 5.5 · high · no |
| 21 | Field hospital does not block paths | World | open | Opus 5.5 · high · no |
| 22 | Celebrants lift morale; comrades shun wounded Scorchers | World | open | Opus 5.5 · high · no |
| 23 | Walls, and an AI that builds in good places | AI / World | open | Opus 5.5 · xhigh (after an Opus 5.5 max layout design, was Fable) · no |
| 24 | More natural cover and ruins on the map | Map | open | Opus 5.5 · xhigh · no |
| 25 | Better death animations | Look | open | Opus 5.5 · high · no |
| 26 | Layered soldier animation (aim over legs) | Look | open | Opus 5.5 · high · no |
| 27 | Better-looking trees | Look | open | Opus 5.5 · high · no |
| 28 | Third-person cinematic view (beta) | Modes | done (c7d57ac, 2026-12-20, through 79) | Opus 5.5 · high · no |
| 29 | Cutscene: walk a Trooper, drive a Mauler | Modes | done (c7d57ac, 2026-12-20, through 79; the Mauler drives beside, it cannot fire blind) | Opus 5.5 · high · no |
| 30 | Tutorial as the first mission | Modes | merged into 31 (the author's card, 2026-12-19; campaign mission T, phase 2) | - |
| 31 | Campaign (27 levels) | Modes | open (design decided 2026-12-09: [docs/campaign/](campaign/campaign-design.md); not built; 79 done) | Opus 5.5 · max (design), xhigh (phase 1 foundations), high (levels) · no |
| 32 | 2 v 2 and four-player maps, allied Mechs | Modes | open (AI concept and technical draft 2026-12-15: [two-vs-two-ai.md](two-vs-two-ai.md); sweep, design and build not started) | Opus 5.5 · xhigh (scout sweep first, max design) · yes (the sweep) |
| 33 | Multiplayer (several modes) | Modes | partly done: first audit 122d0b5 (2026-12-09); second audit after 32; parked | Opus 5.5 · max (was Fable), feasibility study only · yes (the re-check) |
| 34 | Research: a research house and research points | Rules | parked (the author, 2026-12-09) | Opus 5.5 · xhigh (after a max design card) · no |
| 35 | The books readable in the game | Content | open | Sonnet 5.5 · high · no |
| 36 | More music (third-party) | Audio | open | Sonnet 5.5 · medium · no |
| 37 | Own music: LilyPond score, MuseScore 4 render | Audio | parked (experiment, until the author has time to listen) | Opus 5.5 · medium · no |
| 38 | WASD panning sometimes stops (windowed) | Bug | done (d1863bd, ad7f2e1, 2026-12-09; real Cmd+Tab unproven) | Opus 5.5 · medium · no |
| 39 | More fps without losing quality | Performance | open (ongoing) | Opus 5.5 · xhigh · no |
| 40 | Windows build | Platform | open | Sonnet 5.5 · high (cross-build), Opus 5.5 · high (fixes) · no |
| 41 | Engine and tool upgrades | Maintenance | done (1e1c012, 2026-12-15): on 6000.7.0f1; follow-ups 69-72 | Sonnet 5.5 · medium · no |
| 42 | Full project audit | Audit | open | Opus 5.5 · ultracode · **yes** (delta only) |
| 43 | Study ~50 RTS reviews, audit the game against them | Research | open | Sonnet 5.5 · medium reads, Opus 5.5 · high synthesis · **yes** |
| 44 | GDPR and EU cookie law check | Compliance | open | Sonnet 5.5 · high · no |
| 45 | A normal game, not an experiment | Release | open | Opus 5.5 · high · no |
| 46 | Guerrilla marketing plan | Release | open | Opus 5.5 · medium · no |
| 47 | Project-manager session and backlog workflow | Process | done (032a2c1, 2026-12-09) | Opus 5.5 · high · no |
| 48 | Rework tooltips and a learn-to-play system | UI | open | Opus 5.5 · high · no |
| 49 | Editor queue: a priority line for the orchestrator/PM | Process / Tools | dropped (orchestrator retired 2026-12-20, the author's card) | Opus 5.5 · high · no |
| 50 | Blown-up building chunks fall heavy and hurt | World / Look | done (258751c, 95a4f2e, 2026-12-09; fps pair not run) | Opus 5.5 · high · reviewer xhigh |
| 51 | A doctrine for each wing | Rules / AI | done (8452999 + 1f55d27, 2026-12-16): manner, companies, second wing league passes | Opus max (design card, was Fable), Opus 5.5 · xhigh (build) · no |
| 52 | The opposing staff petitions its own knight | AI / Mech | done (dd29211, 2026-12-09; the Full gate not yet run) | Opus 5.5 · xhigh · reviewer xhigh |
| 53 | The AI's other building rings and home defence's reach | AI | open | Opus 5.5 · high, reviewer xhigh · no |
| 54 | Why one Mech configuration shows up more often than others | Mech / balance | done (39e6a76, 2026-12-20: the armoury weighs each frame by 1/sqrt(gun slots/4); Heavy picks 38-44% -> 29-31%, Light 15-19% -> 24-27%) | Opus 5.5 · high · no |
| 55 | Unit and Mech voices (57 and 58 merged in) | Mech / units / audio | open (all Mech lines + all units, 3+ voice sets each; voices A/B/C chosen, PoC a24ad8a; first step: the ~60 key Mech lines) | Opus 5.5 · high · no |
| 56 | Ambient sound and effects (Stable Audio Open small) | Audio / Tools | open (2026-12-10; needs the author's Hugging Face token) | Opus 5.5 · medium · no |
| 57 | How much to voice: a proposal | Audio / design | merged into 55 | - |
| 58 | Voiced units, two or three voices each | Units / audio | merged into 55 | - |
| 59 | Campaign voices and narration | Campaign / audio | open (waits for campaign text) | Opus 5.5 · high · no |
| 60 | Audio code fixes from audit 1 | Audio / View | open (from [audio audit 1](audio-audit-1.md), re-checked by 76: [report](audio-recheck-76.md); verify what the item marks not re-checked) | Opus 5.5 · high · no |
| 61 | UI sounds levelled, HUD clicks heard | Audio / UI | open (from [audio audit 1](audio-audit-1.md), re-checked by 76: [report](audio-recheck-76.md); verify what the item marks not re-checked) | Sonnet 5.5 · high · no |
| 62 | Music loop seams, levels and the calm pool | Audio | open (from [audio audit 1](audio-audit-1.md), re-checked by 76: [report](audio-recheck-76.md); verify what the item marks not re-checked) | Sonnet 5.5 · medium · no |
| 63 | A mixer: buses, limiter, ducking, panning, zoom | Audio / View | open (from [audio audit 1](audio-audit-1.md), re-checked by 76: [report](audio-recheck-76.md); verify what the item marks not re-checked) | Opus 5.5 · high · no |
| 64 | Missing sound cues and creature foley | Audio / View | open (from [audio audit 1](audio-audit-1.md), re-checked by 76: [report](audio-recheck-76.md); verify what the item marks not re-checked) | Opus 5.5 · high · no |
| 65 | Rain and night ambience | Audio / View | open (from [audio audit 1](audio-audit-1.md), re-checked by 76: [report](audio-recheck-76.md); verify what the item marks not re-checked) | Sonnet 5.5 · high · no |
| 66 | CI: a compile check on every push | Process / Tools | open (from [project audit](project-audit-gemini-1.md), checked 2026-12-15; feasibility first) | Sonnet 5.5 · high · no |
| 67 | Let Claude "listen": a sound-judging skill | Audio / Tools / Process | done (a82df9b, 2026-12-16): the `sound-judge` skill; Gemini untested | Opus 5.5 · high · no |
| 68 | Faster evaluations, same results | Process / Tools / Game | done (f3713c2, fd39a33, 9e52396, f8699ba, 2026-12-16): player Quicks, pre-flight; Fulls stay in the Editor | Opus 5.5 · high · no |
| 69 | Unity 6.7: shader variants, the player's look, baselines | Maintenance / Performance | done (3b05780, 2026-12-16; creature glow on the player not shot: no probe stands a creature on screen) | Sonnet 5.5 · high · no |
| 70 | Unity 6.7 rendering options: MetalFX Spatial, GTAO, AgX | Look / Performance | done (852ee11 + 5ec66ff, 2026-12-18): none taken, test flags kept | Opus 5.5 · high · no |
| 71 | Real-time bounce light (Surface Cache GI) | Look / Performance | dropped (2026-12-22: 31.0 fps against 42.5 at night, worst 5 s 23.8, +0.7 GB, bounce hard to see) | Opus 5.5 · high · no |
| 72 | Unity 7 readiness: CoreCLR | Maintenance | done (f97b036, fps pair recorded after it, 2026-12-16; eval builds stay Mono by the author's card) | Opus 5.5 · high · no |
| 73 | Per-frame garbage in a Mech fight: CrushBoulders, the Mech strip | Performance / World / UI | done (32ea4ae, 2026-12-16): the Mech strip 296 -> 0 B/frame; the rest is 75 | Sonnet 5.5 · high · no |
| 74 | Interruptible evaluations that resume | Process / Tools / Game | done (ca50894, 2026-12-16): Editor and player evaluations resume at the next whole game; league already did; fps runs restart | Opus 5.5 · low · no |
| 75 | Per-frame garbage that backlog 73's capture found: NavIslands.Build, the rebuild's source list, the banner cloth | Performance / World / View | done (7427917 + 3ddcc02b8a, 2026-12-17; open: the rebuild residual, the cloth) | Sonnet 5.5 · high · no |
| 76 | Audio re-check with the sound-judge skill | Audio / Process | done (6c448b9920, 2026-12-16): 122 clips judged, [report](audio-recheck-76.md) | Sonnet 5.5 · high · no |
| 77 | Statics marked for CoreCLR (Unity 7 step 1) | Maintenance / all areas | done (3d12a7f, 2026-12-20): every type marked, 7 to [AutoStaticsCleanup]; csc.rsp gone; UAL 0 | Opus 5.5 · high · no |
| 78 | No Mech that looks like it has a human head | Mech / look | done (1f9dec3, 2026-12-19: the heavy frame's crown on an open truss, flat dark hatch; the author's cards) | Opus 5.5 · high · no |
| 79 | Reuse the defence study game's third-person parts: 28's beta view, 29's walking cutscene, shooting where it fits (Mauler) | Modes / research | done (c7d57ac, 2026-12-20) | Opus 5.5 · high · no |
| 80 | A mechanical check of the AI invariants (Sees, Visible, Cmd*) | Process / Tools / AI | done (829cfb6, 2026-12-22) | Opus 5.5 · high · no |
| 81 | The Commander reads ore only as it last saw it (80's leaks) | AI | open (2026-12-20, the author's card) | Opus 5.5 · xhigh, reviewer xhigh · no |
| 82 | Fix backlog issues: drift, stale prompts, contradictions and linter gaps (created by Gemini Helium) | Maintenance / Process / Tools | in progress (Backlog item 82 fixes, 2026-12-22) | Sonnet 5.5 · medium · no |
| 83 | Harden `Tools/fps_batch.py` (dry-run mutations, atomic writes, player teardown, probes, `--selftest`) | Process / Tools / Performance | open (**priority**, 2026-12-21, created by Gemini Helium) | Sonnet 5.5 · medium · no |
| 84 | Remove 4 unused stdlib imports in `Tools/*.py` | Maintenance / Tools | done (2026-12-21; done by Gemini, needs review) | Sonnet 5.5 · medium · no |
| 85 | Less smoke, unlocked at the Armory, and playable inside it | Combat / AI / UI | open (2026-12-22; design card first) | Opus 5.5 · xhigh, reviewer xhigh · no |
| 86 | Artillery | Units | open (2026-12-22; design card first) | Opus 5.5 · xhigh · no |
| 87 | Physics realism: audit, then the picks | World / View | open (2026-12-22; audit first) | Opus 5.5 · high · no |
| 88 | Squads sometimes do something clever | Combat / AI | open (2026-12-22) | Opus 5.5 · xhigh, reviewer xhigh · no |
| 89 | A disrespected knight may leave the field | Mech / AI | open (2026-12-22) | Opus 5.5 · high, reviewer xhigh · no |
| 90 | Flight spreads: those who run embolden others | World | open (2026-12-22) | Opus 5.5 · high, reviewer xhigh · no |
| 91 | Falling trees hurt | World | open (2026-12-22) | Opus 5.5 · high, reviewer xhigh · no |
| 92 | The lampwarden's rite for the dead | World / Look / Lore | open (2026-12-22) | Opus 5.5 · high · no |
| 93 | The Mauler's front: the old shape, enhanced | Look / Models | open (2026-12-22) | Opus 5.5 · high · no |
| 94 | A lore name for "WING ACROSS" | UI / Lore | open (2026-12-22) | Sonnet 5.5 · high · no |
| 95 | Nano Banana 3 compared, a few textures made again | Art / Tools | open (2026-12-22) | Sonnet 5.5 · high · no |
| 96 | Prologue on Matins: a walk, a drive, a lumen service | Modes / Campaign | open (2026-12-22; design first) | Opus 5.5 max (design), Opus 5.5 high (build) · no |
| 97 | A licence that lets only us sell it | Release / Legal | open (2026-12-22; card first) | Opus 5.5 · high · no |
| 98 | Signed downloads and installers, macOS and Windows | Release / Platform | open (2026-12-22; needs paid accounts) | Opus 5.5 · high · no |
| 99 | Final licence and legal review before release | Release / Legal | open (2026-12-22) | Opus 5.5 · xhigh · no |
| 100 | Backlog skill: dependencies in the prompt, list upkeep, research first | Process / Tools | open (2026-12-22; the author marked it "!") | Sonnet 5.5 · high · no |

---

## Units

### 1. Drones (three kinds)
**Done:** the author says the game already has this (2026-12-08); no unit is called a drone, so
it is probably the guild's three workers, the Prospector being the one that fights back.
From notes: "three kinds of drone (one auto-attacks)".
Three small unmanned machines, e.g. a scout drone (sight, no gun), a support drone (spots for
artillery or marks targets) and an attack drone that engages on its own without orders.
Open questions: which three; air or ground; built where; can the guild's "no orders" idea
apply to the auto-attacking one? **Lore check first**: drones must fit the world's technology
(the Bright Age cores, the orders); if they do not, a lore addition needs the author's OK.
Model: Opus 5.5 high: a new unit family touches defs, prefabs, AI picks, roster balance.

### 2. Heavy bomber
From notes: "plane, heavy bomber: cannot hover, has to keep flying".
A slow, tough plane that flies bombing runs over ground targets and never hovers (like the
Swift's firing runs: in, over, out and round). Strong against structures and massed units,
helpless against interceptors and flak. Needs an Airfield (maybe a later tech step).
Model: Opus 5.5 xhigh (audit 2026-12-09: bombs burst on the ground (friendly-fire rules), Commander must build and answer it, needs a Full eval; reviewer xhigh).

### 3. Light tank
From notes: "light tank".
A fast, lightly armoured tank between the Skimmer and the Mauler: a raider and flanker that
beats infantry in the open and loses to Lancers and Rocketeers. A third-party model
(licence-checked) before a home-made one.
Model: Opus 5.5 high.

### 4. Engineer: repairs vehicles and structures
From notes: "Engineer that repairs tanks and buildings"; "engineering team".
An infantry or light-vehicle unit that mends damaged vehicles and structures (and perhaps the
Mech in the field, slower than its bay). Decide: does it take orders (the Diggers do not; the
guild lore may say who repairs). Prerequisite for 5.
Model: Opus 5.5 xhigh, design card first (audit 2026-12-09: new repair behaviour plus the guild question of who takes orders; 5 builds on it).
From notes (2026-12-22): "Building tank repair?" The same wish again: buildings and tanks, both already in this item.

### 5. Field works: bridges, ramps, cover, trenches
From notes: "Engineering team. Build bridges, ramps, covers etc. Dig trenches".
The engineers of 4 change the ground: a bridge over deep water, a ramp up a terrace, sandbag
cover, trenches soldiers fight from. Each changes the NavMesh, sight and the cover rules.
Depends on 4. Area notes: World (navigation: never read "no path" as arrival), MapGen.
Model: Opus 5.5 max (was Fable) for the design, then Opus 5.5 xhigh per work type (audit 2026-12-09: four features in one (bridge, ramp, sandbag, trench) over NavMesh, SightMap and cover; split after the design).

### 6. Hover units cross deep water
From notes: "hover stuff can go over water".
Today the Skimmer and the Wraith-legged Mech skim only shallows; deep water stops everyone.
Let hovering machines cross deep water (a NavMesh agent type or area for them).
Model: Opus 5.5 xhigh, design card first (audit 2026-12-09: deep water is not walkable today; opens base-safety and NavIslands cases).

### 7. A Scorcher's fuel can burst when hit
From notes: "Scorchers blow up sometimes if hit".
A hit on a Scorcher has a small chance to burst his fuel tanks: a fireball that hurts those
round him, friend and foe, and lights the grass. Makes standing next to a Scorcher a risk (ties
in with 22).
Model: Opus 5.5 high (World rules, friendly fire, wounds).

### 8. Mech-Hunter Programme needs a Mech Bay and an Armory
From notes: "Mech-Hunter programme needs the Mech Bay".
Today it needs an Armory (and the programme researched there). The author's call (2026-12-08):
it needs **both** the side's own Mech Bay and an Armory (the order licenses the hunters). Decide
what happens to the programme when the bay falls (the bay is never rebuilt): the safe default is
that research already done stays. Update the field manual, the AI's tech wants,
the unit asset and the README. **Includes 13** (merged 2026-12-19): the AI's answer to enemy Mech-Hunters, after the bay + Armory requirement.
Model: Sonnet 5.5 high (audit 2026-12-09: a fallen bay changes the AI's answer to Ironclads: one evaluation).

### 86. Artillery
From notes (2026-12-22): "Tuzerseg" (artillery).
A real artillery arm. Today the Mauler is the long gun (splash at 38 m) and the Thumper and the Douser lob; nothing fires from
far behind the line at ground another unit spots. Open, for the first card: a new unit, a Mauler role, or off-map fire; who
spots for it (`Sees` only, both sides); setting up before firing; the warning a target gets; what counters it (aircraft,
raiders, fire back at the flash). A third-party model first (licence rules); names and blurb through the `lore` skill.
Check: a duel table against Maulers, Sentinels and infantry in the open and in cover, 0 shots at ground the side does not see
or remember, and a Full evaluation with the AI building and using it.
Never beside another roster or `AI/Commander.cs` item (2, 3, 4, 8, 10, 85).
Model: Opus 5.5 · xhigh.

## Mech

### 9. Mech mode: fit your own Mech
**The author's call (2026-12-08): a separate Mech mode**, not a change to skirmish, where the Mech
stays an ally whose order picks its parts at the drop.
From notes: "Mech can be put together on the start screen: weapons, body, drive, how many men
crew it"; "Mech mode: choose the order, then hide the scene so you can customise the Mech".
A fitting screen before the match: pick the knightly order, locomotion, frame, weapons and
utility within the 100-point budget, the battlefield hidden behind it.
**Conflicts to settle first**: today the Mech is an ally, not a unit, and its order picks the
parts at the drop against what the enemy fields; the lore has one knight a Mech, so "how many
men crew it" is a lore change (needs the author's OK). Still to design: what the Mech mode is
(who you play against, whether you command the Mech in it, how a match is won).
Model: Opus 5.5 max (was Fable) for the design, Opus 5.5 xhigh for the build (audit 2026-12-09: hands the Mech from MechBrain to the player mid-match; AI area).
**10 comes after 9's fitting screen** (new parts are picked there).

**The author's word (2026-12-08): built before the campaign (31); the player controls the Mech and
picks the order and the parts.** The campaign also needs the Mech steered by the player inside an
ordinary field with a staff beside him, and nothing in the saddle that makes the core's lines an
"inner voice" (campaign design, R5, R25). **Decided 2026-12-09 (cards):** the Mech can be steered also inside an ordinary field, entered and left mid-match with the staff commanding the rest; one knight to one Mech and core, as the lore has it; in the campaign the knight's order is fixed (the Iron Lantern), not chosen.

### 10. Many more Mech parts
From notes: "much more Mech parts".
More weapons, utilities, locomotion and frames for the draw (and for 9). Each part needs its
model or mount, its rules, the order weights and a duel check.
**Needs 9's fitting screen first** (the audit's order: 9 before 10; one roster session, never beside another roster item).
Model: Opus 5.5 high.
From notes (2026-12-22): "More mech part[s]". The same wish again.

### 11. Matches without Mechs
From notes: "Mech switch-off".
A setting on Operation setup (and for Observe) that plays a match with no Mech Bay and no Mech.
The AI's bay, upgrade and "their Mech" logic must stand down cleanly.
**Built in 31's phase 1** as a `MatchRules` switch (31 comes first or with it); what counters Ironclads without a bay is decided later, with 8 and the campaign setup screen (the author's card).
Model: Opus 5.5 xhigh, built as a MatchRules switch (audit 2026-12-09: no switch exists, 14 files reference MechBay; fold into campaign phase 1 (MatchRules)).

### 12. Deserters answer the Mech
From notes: "Mech destroys deserters as a low-priority task. They fight or run again."
The verdict and the hunt exist; today the deserters never fire on the Mech. Let them answer:
some fight back, some break and run again (a new spot, out of its reach).
Model: Opus 5.5 high, reviewer xhigh (audit 2026-12-09: touches GameWorld.Morale.cs and MechBrain.Night).
Related (2026-12-22): 90, flight that spreads; may share one morale round with 90.

### 13. Mech and opponent weigh enemy Mech-Hunters
**Merged into 8 (the author's card, 2026-12-19):** built in 8's session, after 8's gate; the text below stays as 8's second part.
From notes: "Mech-Hunter: AI take account".
**Check first** whether this is done: the Commander trains Mech-Hunters, but whether the
Mech's AI keeps away from enemy hunters and the Commander answers them (screens its Mech,
targets the hunters) was not found. Close the gap if there is one.
Read first (2026-12-19): `MechBrain.Escort.cs:129` already counts Mech-Hunters, Rocketeers and Lancers as what kills knights, so part of the escort's target pick exists (not the Mech keeping away); whether the Commander screens its Mech is still unchecked.
Model: Opus 5.5 xhigh (AI invariants, MechBrain).

### 52. The opposing staff petitions its own knight
From the game audit (the follow-up to its proposal 4; the AI notes name it: "Commander use of
it: a named follow-up, not built"); listed on the author's word, 2026-12-09.
The player may petition his knight (Hold, Strike, Home: `GameWorld.CmdMechPetition`,
`AI/MechBrain.Petition.cs`; `14d661c`, `708cd78`). The Commander never asks its own. New: the
Commander petitions through the same public call the mouse uses, paid from `ActionBudget`, from
what its side sees only, and its knight judges the ask exactly as he judges the player's (rest,
closed ears, refusals, "his own way"): a request, never an order. When it asks is the design:
Home when its base is attacked and he is away, Strike on the target its wave goes for, Hold on
ground it means to keep.
Traps: the Commander learns about the Mech only through its advice, so a petition must not
become a channel for MechBrain's omniscience. The petition has its own stream (`petRng`), so a
match without petitions is unchanged today; once the Commander asks, every evaluation game
shifts: an A/B switch, and the old records stop comparing. "Say why" stays the player's (team
0): he never hears the other staff refused.
**Needs the author's card before a build:** whether the opponent asks at every grade or from
Veteran up, and how often.
**Author's card, 2026-12-09:** at **every grade** (Recruit, Veteran, Commander alike), and **as
often as a good player would**: no cap of its own beyond the player's petition limits (the
knight's rest and closed ears); the three moments above are where it asks, judged by what its side
sees. Grade differences come only from the Commander's own reaction time and APM.
Check: `PetitionTrials` with the Commander's asks added (granted and refused by the same
numbers as the player's), `BayEdgeCases`, two Quicks per arm, then a Full as the gate.
Model: Opus 5.5 xhigh, reviewer xhigh (`AI/Commander.cs`, `AI/MechBrain.Petition.cs`). Never
beside another `AI/Commander.cs` or `AI/MechBrain.cs` item (8+13, 9, 11, 12, 14, 32, 51).
**Done (dd29211, 2026-12-09):** Home on men or kept-up fire at its base with him away, Strike at
its wave's seen mark, Hold by a raided outlying line; trials 0 failed; the Full gate not yet run.

### 53. The AI's other building rings and home defence's reach
From the ore-float fix (`c3871a3`, 2026-12-09) and its review. When its inner ring finds no spot,
step 2 (Garrisons, Workshops) now tries one ring further out (28-44 / 29-45 m, where a builder can
walk), as tech buildings did (2c). The other placing steps still try one ring each and can fill
the same way as the base grows:
- Bunkhouses (step 1, 10-26 m): +8 supply each, the likely next wall once the army trains faster.
- The field hospital (2a: 0-10 m round a point 14 m out, then 10-26 m).
- Sentinels (2b, 7-27 m).
Outer buildings at 28-33 m also take inner-ring points.
Home defence reads threats only within 55 m of home (`threatHome`), so a wave 70-100 m out can
shoot an outer Garrison (44 m; Troopers reach 35 m, Marksmen 55 m) with no home-defence order.
The tech buildings at 30-46 m had this exposure before.
Trace first, as for the float: extend `FloatTrace.Ring` (`Editor/FloatTrace.cs`) to the Bunkhouse,
FieldHospital and Sentinel, and read supply used/cap and each step's held reasons to 900 s against
Macro. Fix only what is held. For home defence: count losses of production buildings more than
40 m from home on the Rusher and Harasser evaluation lines, or stage Troopers attack-moving onto an
outer Garrison and count home-defence orders.
Check: the `FloatTrace` probe; Macro x5 against the same tree without the change (HEAD's
`Commander.cs` staged); a Quick; `MapChecks` connectivity at 450 s; `RosterTrials.AIvsAIAir`.
Also found by the same checks: running dry late, the AI is slow to expand on both trees, with the
float fix and without it. `BugTrials.DryExpandLate`'s target is placed within about 20 s of the cut.
On map 1000 under the old rule it placed after 79 s with the fix and never in 240 s without it;
under the guild, never on either. Every pass reads "able" (an explored site 91 m out, hands, ore,
spots) and no held reason it counts: trace step 3 first (docs/measurements.md › AI: The ore float).
Model: Opus 5.5 high, reviewer xhigh (`AI/Commander.cs`, `AI/Commander.Wounds.cs`). Never beside
another `AI/Commander.cs` item (8+13, 9, 11, 12, 14, 32, 51).

### 54. Why one Mech configuration shows up more often than others

The author (2026-12-09): "why we see typical mech config more often than others". Find out first, change
nothing until the cause is known and the author has seen it. Candidates: `MechParts.Generate(seed)`'s draw
(locomotion and frame weights, the 100-point budget leaving few legal bodies), `MechArmoury.Score`
converging on the same loadout (the survey's flame 47-67% and laser/railgun 71-85% shares), the AI's
upgrade order, and the fixed seed 1000 that benchmarks and evaluations reuse. Measure: draw a few thousand
seeds offline and count designs by frame, locomotion and gun mix; compare with what real menu matches
field. Then propose (by card) whether to widen the draw, flatten the armoury's scores, or leave it.
Model: Opus 5.5 high (`World/Mech/MechParts.cs`, `MechArmoury`; read `World/Mech/CLAUDE.md` first).

**Cause (2026-12-19, measured; nothing changed yet).** Counted offline by a port of `Generate`, `Compose` and `Score`
that gives `ArmourySurvey`'s 375 / 379 / 385 / 384 loadouts to the unit; the Editor's own `MechDesigns.Survey` and
`ArmourySurvey` on the same tree agree (frames picked Light 15-19%, Heavy 38-44%).
- **The draw is wide, so it is not the cause.** 5,000 seeds of `Generate`: all 12 bodies (frame x locomotion; effective
  number 11.4 of 12, Medium/Biped most at 11.8%, Heavy/Quad least at 4.0%), frames Light 32 / Medium 41 / Heavy 27%,
  269 gun sets (effective 96, none over 2.7%), 2,052 different loadouts, a missile rack or mortar on a top mount 84%.
- **The armoury leans on heavy, tracked bodies.** Picked for both sides of 2,000 seeds against each of the survey's four
  mixes: Heavy 38-43% (drawn 27%), Light 16-21% (32%), Tracks 30-31% (25%), Hover 17% (22%); Heavy/Tracks is the commonest
  body at 13-15% (drawn 8%), then Heavy/Biped 12-14%; an autocannon on 66-70% of Mechs (55%). Why: `Score` sums every
  gun's damage and multiplies by toughness^0.5, so the five-mount Colossus scores 1.16 of the mean and Heavy/Tracks 1.26
  against the balanced mix, the Vanguard 0.81 and Light/Hover 0.76; `Sharpness` 3.5 makes 1.26 against 0.76 about 6x the
  weight. Points a light frame leaves unspent buy 1.8% hull each, far less than the two guns it lacks. The duel agrees the
  heavy frames are stronger (the last six designs 24.5 bare Maulers against the first six's 16.8, `Mech/CLAUDE.md`): the
  armoury reads a real gap in the 100-point budget, it does not invent one.
- **No single loadout wins:** the commonest gun set picked is 2.5-4.5% (Autocannon, Beam Cannon, Missile Rack, Siege Mortar
  against armour); bodies effective 9.7-10.4 of 12. What repeats is the silhouette: a launcher on the back or shoulder on
  82-84% (the generator's 2.4x weight for launchers on top mounts, drawn and picked alike) and an autocannon or rotary
  cannon on an arm on 75-79%.
- **A seed always shows its own Mech.** The 12 candidates and the pick's roll both come from the identity seed, so the
  threat only reweighs a fixed dozen: one seed gives the same Mech against all four mixes in 46% of seeds. **Seed 1000**
  (benchmark, gallery, evaluation game 1) fields for team 0 a Colossus-class Juggernaut (Autocannon, Rotary Cannon, Missile
  Rack, Siege Mortar; Reactive Armour) in 87-90% of 2,000 random threat mixes and for team 1 a Citadel-class Arachnid
  (Autocannon, Rotary Cannon, Siege Mortar, Railgun) in 100%; the evaluation's other seeds (1037, 1074, 1111, 1148) have
  near-fixed pairs of their own. In the engine: the 2026-12-16 Full named the scripted side's Mech "Colossus-class
  Juggernaut" at seed 1000 and "Colossus-class Strider" at 1148, the port's picks. The trials' fixed designs add to the
  picture: 777 (Colossus-class Strider) and 4711 (Colossus-class Juggernaut), both Autocannon, Rotary Cannon, Missile Rack
  and two Flame Towers, stand in a dozen trials and captures. So most Mechs seen in our own runs and pictures are one
  heavy autocannon-rotary-missile type.
- **Menu matches draw a fresh seed every match** (`MatchSettings.MatchSeed`; only the benchmark, the evaluation and the
  league fix it, and an agent's play puts the user's settings back), so they field the armoury's shares above, not seed
  1000's pair.
- **The AI's upgrade order plays no part:** all 5,000 draws hold two reserve weapons, so an Extra Hardpoint bought before
  the drop (`minReserve`) never filters a candidate.
- **What-ifs** (port, balanced mix, 3,000 Mechs; heavy / light, then flame vs infantry / armour and laser or railgun vs
  infantry / armour): now 40 / 18%, 68 / 48%, 70 / 85%. Flatten, offense / sqrt(hardpoints / 4) in `Score`: 29 / 30%,
  63 / 43%, 70 / 84% (adaptation kept, 381-387 loadouts, seed 1000's pair unchanged; duels untouched, since `MechDuel`
  fights fixed designs, not picks). Flatten, `Sharpness` 2: 34 / 25%; 1: 30 / 30% (flame vs infantry down to 57%).
  Widen, frames drawn 1.3 / 1.0 / 0.7 (Light 44% drawn): 36 / 26%, and every fixed design and the duel's twelve move
  (the 7.4-Mauler target and `MechArmyValue` re-measured).

**The author's card (2026-12-19): flatten the score. Done 2026-12-20.** `MechArmoury.Score` multiplies offense by a
frame weight 1/sqrt(gun slots/4) (Vanguard x1.155, Citadel x1, Colossus x0.894; not a per-gun division: most Colossi
carry four guns, and dividing by guns carried still left Heavy ~36%). Checks: `MechDesigns.ArmourySurvey` vs infantry /
armour / balanced / enemy Mech 381/387/386/386 loadouts, frames Light 24-27% / Medium 43-46% / Heavy 29-31% (was
Light 15-19%, Heavy 38-44%), flame 61/44/49/46%, laser or railgun 71/86/81/85%, same body 3/2/1/0%: as forecast.
`MechDuel.RunBaseFreshAllMaulers` 8.1 Maulers (it fights `Generate` designs, so the change cannot move it; by frame
Light 7.0, Medium 8.3, Heavy 8.5, so the fielded bare Mech is ~2% lighter by pick shares, inside noise:
`MechArmyValue` not re-derived). Player Quick: Rusher 370 s, Turtle 314 s, Harasser 311 s won, Macro at the 720 s cap
(as in 3 of the 5 Quicks before it), 0 exceptions; the one game with Mechs (Macro, seed 1037) fielded a Colossus-class Juggernaut against a
Citadel-class Arachnid. Reviewer (xhigh): approve with notes, all answered (comment and notes say frame weight;
targets rewritten in `World/Mech/CLAUDE.md`; records in docs/measurements.md › World: Mech armoury). A fixed seed
still shows one Mech: by design.

### 55. Unit and Mech voices

United 2026-12-10 (the author): the Mech's voices, how much to voice (was 57) and the units'
voices (was 58). **Scope (the author, 2026-12-10): every Mech line and every unit
type voiced, each in at least three voice sets.** Build order: the ~60 key Mech lines first, then
all Mech lines, then the units. Units speak in the Vulgar on the field net, as the lore has it (section 4, "Two
tongues"); the knight still carries the core's words (section 7, "Two voices").

**The Mech**

The author (2026-12-10): the Mech's lines are text only (`AI/MechSpeech.cs`); give them a voice, a
different voice for different Mechs (the narrator is item 59's). Trial 2026-12-10: Kokoro-82M (weights
Apache 2.0, run offline through `kokoro-onnx`; its espeak-ng is GPL but only a build tool, the WAVs
are ours) voiced line 436 three ways, and the author took all three: A `am_onyx` 2.5 semitones down,
slight hall; B `bm_george`+`am_fenrir` blended, 3 down, a 4.5 ms comb (hollow iron), hall; C
`bm_daniel` 4 down, 38 Hz throb, 3 ms comb, long hall. Speed 0.92; ~2x real time, 0.77 GB peak.
**Selected voices (the author, 2026-12-10): all three, A, B and C, one per Mech.** Proof of concept:
`Tools/make_voice_poc.py`. To decide: which Mech gets which
voice (wing, core or design seed). **Who speaks (the author, 2026-12-10):** the lore leaves open
whether the core speaks; the knight repeats its words aloud; the three treated voices stand as
heard. No lore change. Build: a generator under `Tools/` (pinned model hashes, the three
treatments) fetched and recorded per the licence rules, audio through the existing audio build;
playback in View, presentation only, silent in agent runs.

**How much to voice (was 57)**

Estimates from the Kokoro trial (2026-12-10): ~0.40 s of speech a word at speed 0.92 with the
pitch-down treatment; generating takes ~0.45 s a second of audio on this Mac (0.77 GB peak);
Vorbis mono 22 kHz ~48 kbps is ~6 KB a second.
| Scope | Lines / words | Audio | Size | Build time |
|---|---|---|---|---|
| All Mech lines, one voice | 514 / 5,918 | ~40 min | ~14 MB | ~20 min |
| All Mech lines, three voices (A, B, C) | 1,542 | ~2 h | ~43 MB | ~1 h |
| Key Mech lines only (drop, victory, defeat, death, first sight; ~60), three voices | ~180 | ~15 min | ~5 MB | ~8 min |
| Unit acknowledgements (none in the game now; ~20 types x 12 x 2 sides) | ~480 short | ~12 min | ~4 MB | ~6 min |
| Campaign narration (none written yet; ~10 briefings x 150 words) | ~1,500 words | ~10 min | ~4 MB | ~5 min |
**Decided (the author, 2026-12-10): the ~60 key Mech lines in three voices first.** Recommendation: key Mech lines in three voices first (small, the most heard, keeps text for
the rest); all Mech lines later if the key set plays well; narration once the campaign has text;
unit acknowledgements only with a design for them (the knight is the only speaking person on
the field by the lore's rules?). Regenerating is cheap, so wording changes cost nothing but a run.
**Order:** 67 (done) judges the clips; **63's mixer comes before the voices reach the game**; the campaign narrator is 59's, after the campaign's text.

**The units (was 58)**

The author (2026-12-10): voice every unit, with at least three different voices per unit type so a squad does
not sound like one man; crewed machines (the Mauler and the other tanks, Haulers, aircraft) speak
over their own background (engine, tracks, cockpit), as from inside the hull. Today units have no
spoken lines at all: write them first (select, move, attack, under fire, lost; lore rules, section
13 of `docs/lore/starforge-lore.md`; units speak on the field net, see above).
Size from the table above: ~20 types x ~12 lines x 3+ voices is ~700+ short lines, ~20+ min of audio,
~7+ MB as Vorbis. Voices from Kokoro-82M (the generator above); the backgrounds from the registered engine and track sounds (`Tools/make_audio.py`), mixed
under the voice at build time. Playback in View only (presentation, never writes to the `Unit`),
rate-limited so a selected army does not talk over itself, silent in agent runs.
Model: Opus 5.5 high (design card first: which Mech gets which voice, the unit lines).
**Battle shouts** (from notes, 2026-12-22): "[Infantry speak] during battle like you can catch [glimpses] (using the ai [speech] generator)
its for ambient. They [shout] like: take cover, fire etc. Sound comes [from] units". Besides the answers to orders: ambient shouts
of soldiers in a fight ("Take cover!", "Fire!"), placed at the man who shouts and fading with distance, so the player catches
scraps of them. Raised by what the squad really does (going to cover, reloading, a grenade, a man down), rate-limited, enemy
shouts only from men the player's side sees; same generator, treatments and mixer (needs 63) as the rest of this item.

### 56. Ambient sound and effects (Stable Audio Open small)

Open since 2026-12-10 (the author): ambient beds first (moor wind, forge, distant battle, camp),
effects where they fit (impacts, a walker's step). Stability AI Community License (read 2026-12-10): outputs are
ours and not Derivative Works; commercial use needs the free registration at
stability.ai/community-license and revenue under $1M a year; outputs may not train other models.
Model `stabilityai/stable-audio-open-small` (1.68 GB, gated: the author accepts the terms and stores
a Hugging Face read token himself). Runs with `stable-audio-tools` in a Python 3.11 venv (`uv`),
PyTorch MPS. Trial plan: impacts, a walker's step, forge, moor wind, distant battle at seed 1000;
judge by the audio notes' centroid and under-120 Hz share (`Tools/CLAUDE.md`), register each kept
sound. **Overlaps 64 and 65:** 65 already leaves the synthesised birds, wind, water and fire beds to this item; impacts and steps overlap 64 (take 64 first or settle in the item who makes which sound). Model: Opus 5.5 medium.

### 57. How much to voice: a proposal

Merged into 55 (2026-12-10).

### 58. Voiced units, two or three voices each

Merged into 55 (2026-12-10).

### 59. Campaign voices and narration

United 2026-12-10: takes the narrator from 55. The author (2026-12-10): voice the whole campaign (briefings, narration, dispatches, the Mech's
and officers' lines in it). Waits for the campaign's text. Same generator and licence path as 55;
a narrator voice of its own (not A, B or C), chosen by the author from samples. Size from item 55's table:
~1,500 words per 10 briefings is ~10 min, ~4 MB; scale by the written text.
Model: Opus 5.5 high (after the campaign is written).

### 78. No Mech that looks like it has a human head
The author (2026-12-17): "I don't like that Mech model that has a head like a human head."
`Tools/blender/build_mechs.py` says no frame has a head ("the beak is a prow, never a face"), yet one model reads
as a head to the author. **Found (the author's card, 2026-12-17, on `Art/Source/staged/mech78/mech_types.png`): the HEAVY frame** (rows 3 and 5: its raised spine and sensor dome over the chest, the crown mount, with or without the mortar); the light and medium frames are fine. So the step below is only a closer look at the heavy frame's crown, not a search: render the Mech kit (`SF_MECH_*`, all three frames with their
crown-mounted weapons, sensor dome and upgrade modules, front, three-quarter and side) and the game's view at
play zoom, and ask the author on an AskUserQuestion card with the pictures which part he means. Then reshape it
so nothing above the shoulders reads as a head or face (lore: the iron has no helm; keep the order's look and
`FRAME_MOUNTS` unchanged), through the Blender pipeline (`Tools/blender/CLAUDE.md`: check_parts, preview,
export only what changed, Build step 2). Check: the author's card on the new pictures; `MechTrials` and the
banner check unchanged; triangle count within 5% of today's.
Model: Opus 5.5 high.

### 89. A disrespected knight may leave the field
From notes (2026-12-22): "Disrespect petition: small chance it leaves". **The author's card (2026-12-22): the Mech leaves the battle for
good.** Petition the knight disrespectfully (again and again, or after he refused) and there is a small chance he goes. Today
the worst that happens is that he closes his ears for a while (`AI/MechBrain.Petition.cs`).
Open, for a card: what counts as disrespect and the chance; whether he warns first (recommended: once, in his words, so losing
him is never a surprise); how he goes and whether the side may raise another (one Mech a side per match today). The opposing
staff petitions its knight by the same limits (52), so the same rule holds for it. Why a knight may leave his captain: the
`lore` skill; a new lore line needs the author's OK.
Read: AI and Mech notes. Check: `PetitionTrials` extended (ordinary asking never loses him, 0 of 200; the disrespectful pattern
loses him at the card's rate; the same for both sides), the match goes on and can be won after it, `BayEdgeCases`, a Quick.
Never beside another `AI/MechBrain.cs` item (9, 11, 12, 14).
Model: Opus 5.5 · high, reviewer xhigh.

## Combat and the battlefield

### 14. Smoke: counterplay and less of it
From notes: "smoke should have some counter: have them shoot the area"; "Mech sees through
smoke"; "less smoke".
Already there: firing for a few seconds at where a lost enemy was last seen. New: (a) area fire
into a smoke screen enemies are known to be behind; (b) the Mech's sensors see through smoke;
(c) less smoke overall (the View notes say cut what moving units give off, never what blasts
and fires make). Sight rules: AI invariants (`Sees`/`Visible`).
Model: Opus 5.5 high, scope cut to part (b) (audit 2026-12-09: parts (a) blind fire into smoke and (c) less smoke exist since 2026-11-23).
**85 (2026-12-22) takes up "less smoke" again** (unlock at the Armory, fewer clouds, silhouettes, line of sight shown); this item stays part (b). Never beside 85.

### 15. Visible damage on structures, vehicles, soldiers
From notes: "hits on buildings, tanks, infantry: visible wounds or elements".
Damage shows: scorch and holes on buildings, dents, torn plates and lost parts on vehicles,
wounds on soldiers, growing with lost health. Presentation only (UnitView never writes).
Model: Opus 5.5 high.

### 16. Missed rounds mark the ground
From notes: "missing hits also mark ground".
**Check first**: `FXDirector.Ground` already raises dust and clods for strikes; whether a missed
rifle or machine-gun round that lands on the ground shows a puff and a mark is unverified. Add it
where it is missing (cheap, pooled).
Model: Sonnet 5.5 medium, folded into 20 (audit 2026-12-09: impacts are drawn per kind; one burst capture to check missed rifle rounds).

### 17. Better air dogfights
From notes: "cool dogfight (air)".
Air-to-air fights that look like dogfights: turning chases, overshoots, tracers, a plane
breaking away hurt. Swift against Kestrel and Razorwing first.
Model: Opus 5.5 high, reviewer xhigh (audit 2026-12-09: turning chases are flight rules in World; homing rounds are easy to break).

### 18. Fire starts less often, spreads the same
**Done:** the author says the game already has this (2026-12-08).
From notes: "fire should start less likely, like 40%, but same spread rate and possibilities".
Cut the odds that a shot, burst or flame sets grass or a plant alight; leave the spread
(`Vegetation.Spread`, vigour, wind) as it is. There is no single ignition percentage today
(each source has its own catch chance), so read "40%" as **about 40% of today's ignition rate**
unless the author says otherwise. Check with `AgentPlay.FireTrial` and a count of fires per match.
Model: Sonnet 5.5 medium.

### 19. Burning buildings look better
From notes: "fire on house lame".
A structure on fire reads weakly. Better flames, smoke column and glow on burning buildings,
within the smoke budget (900 shared).
Model: Opus 5.5 high (FX taste, flipbooks, budgets).

### 20. Explosion debris falls with weight
From notes: "explosion: pieces should fall with weight".
Debris flies and lands as heavy pieces do (mass, less float, hard landings with dust), not as
light confetti. Presentation only.
Model: Sonnet 5.5 high.

### 21. Field hospital does not block paths
From notes: "Field hospital should not block path".
A pitched hospital cuts paths (units walk round or get stuck). Make it passable or keep it off
lanes (placement rule, a smaller carve).
Model: Opus 5.5 high (NavMesh carving).
From notes (2026-12-22): "Prevent [field] hospital to block or used in walls". Also: a hospital must not serve as a piece of a wall. Settle what that means for placement (no closing of a gap with it, by the player or the AI) with the cure for the paths.

### 22. Celebrants lift morale; comrades shun wounded Scorchers
From notes: "celebrants don't go to wounded Scorchers [done]. Others are reluctant too (but other
Scorchers are not). Celebrant morale boost."
Done already: celebrants never tend a Scorcher, and they keep out of live fights. New: (a) a
celebrant near soldiers steadies them (less pinning, freezing and desertion); (b) other soldiers
are reluctant to help a wounded Scorcher, fellow Scorchers are not. The meaning of (b) is read
from a short note: confirm with the author before building it.
Model: Opus 5.5 high (morale rules, wounds).
92 (2026-12-22), the lampwarden's rite for the dead, is on the same celebrants: never beside 92.

### 23. Walls, and an AI that builds in good places
From notes: "AI should build in good places, thought through, wall".
A wall structure (player and AI), and an AI base layout that is planned: towers covering the
approaches, production behind, walls across chokepoints. Note the open AI trace (Garrison and
Workshop "no spot" at team 1's inner ring) in the AI area notes.
Model: Opus 5.5 max (was Fable) for the layout design, then Opus 5.5 xhigh (audit 2026-12-09: walls carve the NavMesh; a planned base layout is new Commander design).
From notes (2026-12-22): a field hospital is never used as a wall piece (the rule itself is 21's; the wall layout must respect it).

### 24. More natural cover and ruins on the map
From notes: "natural cover, ruins, not random walls".
Some ruins exist (farmhouse ruins, the ruined twin cloisters). New: more natural cover the
soldiers can use (rock outcrops, fallen trunks, hedges, banks) and ruins placed where they make
sense, never walls scattered at random. Changes go in `MapGenerator`; keep base connectivity
and the grove check.
Model: Opus 5.5 xhigh (MapGen, connectivity).

### 85. Less smoke, unlocked at the Armory, and playable inside it
From notes (2026-12-22): "ezzel a fusttel kell [valamit] kezdeni, nehez [jatszani] igy. Meg line of sight valahogy jelolni (fustben
estimated [sziluett] ami targetalhato?)"; "[kevesebb] smoke es research need". **The author's card (2026-12-22): "less smoke, and
user need to research some in armory or somewhere before units can use it".** This reopens part (c) of 14, cut on 2026-12-09
because smoke had been reduced once: he still finds the game hard to play in it. 14 keeps part (b), the Mech's sensors.
Four parts: (a) **an Armory programme unlocks smoke** for a side (`ArmyUpgrade`, as the Mech-Hunter Programme is; the Armory,
not the parked item 34), and the Commander must know how to buy it; (b) **less of it** once unlocked (fewer, smaller or
shorter clouds: `TacticalRules.Smoke*`, `MostSmoke` 12); (c) **an estimated silhouette** in the smoke where your side last
knew an enemy, which can be targeted: built from last-known information only, never the live position (`Sees`/`Visible`), and
the same rule for the AI; (d) **line of sight shown** to the player.
Open, for the first card: which smoke is locked (soldiers' grenades, tank launchers, the Douser's shells, which are that
company's whole purpose), how the silhouette fades and what an order on it does (blind fire at a spot exists already), when
the line of sight shows (selected unit, a held key, the tactical view).
Read: World (sight, side arms, vehicles), AI, View (smoke) notes. Check: a trial with no smoke thrown before the programme and
some after, on both sides; clouds alive per minute of fighting before and after (target from the card); a moved enemy's
silhouette stays at the old place; the AI-invariants check clean; a Full evaluation.
Never beside 14, 15 or 17 (`FXDirector`), nor beside another `AI/Commander.cs` or roster item.
Model: Opus 5.5 · xhigh, reviewer xhigh.

### 87. Physics realism: audit, then the picks
From notes (2026-12-22): "Fizika realizmus". **The author's card (2026-12-22): all of it, a general audit first**: vehicles (weight,
suspension, recoil, sliding, tipping on slopes), bodies and blasts (soldiers thrown, falls that answer the hit), shells and
debris (trajectories, ricochets, penetration, wreck parts).
Stage a, the audit (no edits): go through everything that moves, list what looks wrong with a measured number or a captured
frame, its cost and whether it is look only or a rule; he picks from the list by card. Stage b: build the picks, look first;
what changes a rule gets its own evaluation. Already there: heavy debris (20), falling chunks that hurt (50), trees falling as
rods on their stumps, crashing aircraft. Overlaps 25 and 26 (soldier falls), 15 (visible damage) and 91 (falling trees).
`UnitView` never writes to the `Unit`. Check: the audit names every moving class once with evidence; each pick has a trial with
its number before and after, and one fps pair for the round.
Stage b never beside 15, 17, 25, 26 or 85.
Model: Opus 5.5 · high.

### 88. Squads sometimes do something clever
From notes (2026-12-22): "Infantry kreativ neha" (infantry creative at times). **The author's card (2026-12-22): unexpected tactics.**
Now and then a squad does something clever by its own judgement: a wide flank, a feint, an ambush from cover, a wreck or an ore
seam used as a wall. Rare, readable (the squad says so on the field net: `lore` skill) and never against an order: a player's
Hold or Move stands, as it does today for cover and grenades. Both sides alike, from what the squad's side sees.
Open, for a card once a first list exists: which three or four, and how often. Veterans oftener than green men fits "nobody is
perfect" (docs/gameplay.md, Tactical combat). A random stream of its own, so a seeded match does not shift with it off.
Read: World (tactical combat, squads, checks) notes. Check: `TacticalTrials` (`Squads`, `SquadWalk` 0 of 8 lose an order, `Orders`)
as before, a new trial that forces each trick and counts it, tricks per match in the evaluation line, a Full evaluation.
Never beside 85 or 90.
Model: Opus 5.5 · xhigh, reviewer xhigh.

### 90. Flight spreads: those who run embolden others
From notes (2026-12-22): "Menekules: egymast [erosithetik]" (flight: they can strengthen each other).
Men who see comrades run are likelier to run too. Today a crisis is one roll, one to four men go together, and a side breaks at
most once a match (`World/GameWorld.Morale.cs`, "rare by design"). New: a runner raises the odds of the shaken men who see
him, with a cap so it never empties an army; veterans of rank 2 still stand.
Read as spreading flight; the other reading (runners in the camp stand together and grow bolder) belongs with 12: confirm it on
the round's first card, with the cap. Keep the morale stream its own.
Check: the morale trial with and without the spread (men lost per break, target from the card; 0 breaks in the first five
minutes; the cap never passed), desertions per game in a Full evaluation.
May share one session with 7, 12 and 22 (the morale round). Never beside 88.
Model: Opus 5.5 · high, reviewer xhigh.

### 91. Falling trees hurt
From notes (2026-12-22): "Falling [trees] does [damage]?"
They do not (checked 2026-12-22): a felled tree's landing (`GameEventKind.PlantLanded`, `World/Vegetation.cs`) is read only by the
effects and the sound. New: a trunk coming down hurts whoever is under it, friend or foe, by its weight and speed
(`GameEvent.speed`). Follow falling rubble (50, `GameWorld.Rubble.cs`) for who is spared, who gets the blame and men diving
clear. Heavy hulls barely feel it, a Mauler pushing its own tree is not hurt by it, a lodged tree hurts nobody.
Read: World (Felling, Falling rubble) notes. Check: a trial felling trees over a Trooper, a Skimmer and a Mauler (hits only
inside the trunk's line, damage by size, 0 on the Mauler that pushed), `AgentPlay.FellTrial` unchanged, deaths by trees per game
in a Quick evaluation (a handful at most).
87's audit may list it too: whichever is built first, the other leaves it alone.
Model: Opus 5.5 · high, reviewer xhigh.

### 92. The lampwarden's rite for the dead
From notes (2026-12-22): "Lampwarde[n] halotti szertartas" (funeral rite).
Lampwardens tend the wounded and comfort the dying today; nobody does anything for the dead. The lore already has the rite
(`docs/lore/starforge-lore.md`: "The last light in the field", the dead laid in one row, another wing's dead left by a wall
for their own lampwarden, burial parties in shirts): the clay lamp lit from her hand-lamp, the whole name, the flame put out
between finger and thumb, *Lighttheinto gangen* on the nearest stone. Show it once a fight has gone quiet: short, rare, no
order and no advantage. Build from those lines and invent nothing; new lore needs the author's OK.
Open: only the last light, or a burial at the wall as well (a small card with a picture of each).
Read: World (celebrants) and View notes, the `lore` skill. Check: extend `WoundTrials.Field` (a rite only in quiet ground, broken
off when shooting starts, the wounded always first, 0 celebrants lost to it), captured frames for the author, 0 exceptions.
Never beside 22 (celebrants).
Model: Opus 5.5 · high.

## Look and animation

### 25. Better death animations
From notes: "death animation is poor".
Deaths look weak. Better falls for soldiers and creatures (third-party animations, licence
checked, before home-made ones), working with the ragdoll and the cape's bunching.
Model: Opus 5.5 high.

### 26. Layered soldier animation (aim over legs)
From notes: "skeletal animation?".
Soldiers are rigged but play one clip at a time: no blend trees, no upper body aiming over
walking legs. Add layers so a man walks and aims, runs and reloads.
Model: Opus 5.5 high.

### 27. Better-looking trees
From notes: "the trees are still really ugly".
Better tree models and their look (third-party scans first, licence checked), within the
leaf-card and alpha-test rules and the fps budget.
Model: Opus 5.5 high (assets, shaders, performance).

### 93. The Mauler's front: the old shape, enhanced
From notes (2026-12-22): "mauler elejen ezek a párnák nem tetszenek. a régi modell jobban tetszett, azt kéne enhancolni" (I do not like
these cushions on the Mauler's front; I liked the old model better, that one should be enhanced).
Most likely the prow plates: `c905ac2` (2026-12-09) gave them wide three-step bevels "like castings", and they may read as
pillows. That is a guess: first render the front before `90b3f9f`, after `c905ac2` and today, side by side, and have him
point at the cushions and the version he means (card with pictures). Then start from that version's front and add crisp detail
(weld lines, bolts, tow hooks, worn edges) instead of rounding. `Tools/blender/build_models.py`, `build_mauler_hull`.
Read: the blender notes, the `blender-scripting` skill. Outline, height and group names stay. If the look is right, ask whether
the Lancer's and the Hauler's same bevels follow (`37d5814`). Check: `check_parts.py` and `check_sweep.py` against the committed
builders (0 new flags), the unit icon rebuilt, before/after renders accepted by the author.
Never beside another item that exports models or runs Build step 2.
Model: Opus 5.5 · high.

### 95. Nano Banana 3 compared, a few textures made again
From notes (2026-12-22): "Banana 3 isszehas. Par textira regen." (compare Banana 3; make a few textures again).
Compare the newer image model with what the committed art was made with: the same prompts (`docs/lore/prompts.md`), old and new
side by side, on three or four pictures that matter (a hull plate, a ground or rock surface, a portrait, an emblem). The author
picks on a card; only the picked ones are made again, packed by their existing `Tools/pack_*.py` and checked in the game.
First check, through the `gemini` skill, that the model is there for his account, what it is called and what its terms say about
the pictures (`docs/generated-content.md`): the name here is from a short note. Sources stay in `Art/Source/llm/`.
Check: pairs at the same size and prompt, tile seams measured, `check_licences.py`, a before/after capture of each one replaced.
Never beside 93 or another item that runs Build steps 1-2.
Model: Sonnet 5.5 · high.

## Modes and content

### 28. Third-person cinematic view (beta)
From notes: "You can assume control (not the Mech)... TPS/FPS? (Mech mode switch TPS/RTS/FPS)";
"TPS only cinematic and beta (no graphics change, no fps cap)".
**The author's call (2026-12-08): only a third-person cinematic camera, not control.** The camera
follows a chosen unit from behind (not the Mech); the unit keeps fighting by its own judgement and
your orders as before; no first person, no taking over. It is marked beta or experimental in the
game (a label on the setting or key). No graphics change and no fps cap in that view. Exit back to
the RTS view at any time and when the unit dies.
See also [third-person-from-study-game.md](third-person-from-study-game.md) (backlog 79).
**Comes before 29** (29 runs on this camera); never beside 38.
Model: Opus 5.5 high (camera, fog and input; no AI change).
**Done (c7d57ac, 2026-12-20, through 79):** `View/FollowCamera.cs`; details under 79.

### 29. Cutscene: walk a Trooper, drive a Mauler
From notes: "one cutscene where you can walk with a Trooper and drive a Mauler (TPS), or a cutscene type".
A short playable (or scripted) scene in third person. 28 is a camera only, so walking and driving
here need their own controls (or a scripted scene on 28's camera): settle which when it starts. **Needs 28 first** (and 79's step 1 for the walking and camera parts).
See also [third-person-from-study-game.md](third-person-from-study-game.md) (backlog 79).
Model: Opus 5.5 high (audit 2026-12-09: folded into campaign phase 2 (puppet walk): no own session).

### 79. Reuse the defence study game's third-person parts
The author (2026-12-17): take from the defence study game (`/Users/sige/vedes-jatek`, the author's diploma-defence
Unity project, built in December 2026 partly from StarForge's own models and code) whatever serves a third-person
view: first for the walking cutscene (29, on 28's camera), perhaps with shooting, perhaps later a third-person game mode.
That project has a walker on foot with weapons behind a wall, a firing step with rifle, flamer and mortar, ragdoll deaths,
StarForge's wound rules, lampwardens and a field hospital, a night camp; the walk-notes check of 2026-12-17 (before its
later rounds) found it first-person only with a 99-line CharacterController walker, so read it again as it is now.
Step 1, read-only: list what is reusable (controller, camera, aiming, input, animation hookup, hit and ragdoll glue,
anything it improved over StarForge's own copies), with file paths, what each does, and what it would take here
(StarForge's rules: `GameWorld.Cmd*` for orders, `UnitView` presentation only, the AI invariants, statics cleared).
**The author's call (2026-12-17): it stays as decided.** Only 28's beta third-person view (camera, no control) and 29's walking
cutscene; shooting only where it makes sense inside the cutscene (e.g. from the Mauler); an enemy in it is not certain.
No third-person game mode. Build that in the main tree; ask by card only if the harvest changes the cost a lot.
**Later the same day (the author): if the study game's third-person/first-person shooting turns out good**, then also (a) a cutscene with an enemy in it, and (b) a beta third-person game mode that is started separately (its own menu entry or launch flag, never part of a normal match). Judge "good" in step 1 by playing it in vedes-jatek and say on a card whether it is; the hit-system note above still applies (shots through the rules' odds, not free aim). Until then the base scope stands. **Settled (the author, 2026-12-18): the study game's shooting is bad**, so no enemy cutscene and no beta TPS mode; take its walking and camera parts only, and Mauler shooting only through the rules' odds. **What we keep from the study game (it will be deleted): [docs/third-person-from-study-game.md](third-person-from-study-game.md)** (the review's ranked pieces with their code; read it first). **Pointers from the study game's session (2026-12-18)**, in `/Users/sige/vedes-jatek/Assets/Jatek/Scripts` (no Timeline, no camera paths; small files, copy the idea, not the file): `Hanna.cs` `Follow(cam, dt)`, a chase camera behind a turret (sphere-cast against walls, position and look-at eased apart, shake); `PlayerLife.cs` `Watch(c, body, dt)`, a soft follow from above and behind, and a slow rising death camera; `PlayerController.cs`, a first-person CharacterController walker (crouch, sprint, jump) with `Frame(at, look, t)` move-to-and-face; `Wounds.cs` `Go(...)`, walk a figure to a point with a gait clip, optionally dragging another. Licence: the study game's own code is the author's; it
comes in under StarForge's MIT with a source line in the file; anything third-party in it passes StarForge's licence
rules (`check_licences.py`) or stays out. 28's call stands unless he changes it on the card (camera only, no control).
**Note (the author, 2026-12-17): ordinary third-person shooting fits badly with StarForge's hit system** (hits are decided by the rules' odds, cover and range in `GameWorld`, not by where a ray lands), so free aiming would either ignore the rules or feel wrong. Any shooting option must work through the rules (e.g. pick a target and fire by the same odds as the unit's own shot), and its cost goes on the card.
Check: per pick, a named trial or AgentPlay look, the fog and AI invariants untouched, an fps pair in that view.
**Shelved (the author, 2026-12-18): open, done later as a prerequisite of 31 campaign mode.**
**Done (c7d57ac, 2026-12-20):** `View/FollowCamera.cs` (`/` on a selected own unit, camera only: chase arm with terrain pull-in, eased, shake; back to the saved RTS shot on `/`, Esc, a menu page or the unit's death after a 2.5 s hold; another camera move ends it where it put the view) and `View/WalkCutscene.cs` (`Play`: a real unit walks by `CmdMove`, a Mauler beside it; a point fired on by `CmdFireAt`, by the walker, since only infantry and mortars fire blind). Check `ThirdPersonTrials.Run`: PASS, every return within 0.03 m, hold 2.44 s. Open: fps in that view (a player pair while the author is away); trees and structures have no colliders, so the camera can pass into a crown or wall; nothing in the game calls a cutscene yet (31's).
Model: Opus 5.5 high.

### 30. Tutorial as the first mission
**Merged into 31 (the author's card, 2026-12-19):** it is campaign mission T, built in phase 2; the text below stays as its brief.
From notes: "tutorial is the first mission, and the game should tell you it would be good to do it".
A guided first mission teaching the controls and the world, with a prompt on first start
(dismissable). Hints stay brief tooltips at the control (the author's rule); the tutorial
teaches by doing. Also the campaign's first level (31). The hint system is 48.
Model: Opus 5.5 high (audit 2026-12-09: = campaign mission T, built in campaign phase 2: no own session).

### 31. Campaign (27 levels)
From notes: "campaign"; "20 campaign levels + tutorial (2 bonus levels) (3 levels mutually
exclusive), so 26 levels total". **The author's call (2026-12-08): at least 27**: the tutorial,
twenty main levels, two bonus levels and four that exclude each other (four finales: the player
plays one). Story from the lore (canon; section 11's questions stay unanswered). Needs saves of
campaign progress and a cheat gate (no cheat in it). Uses Mech mode (9) and 2 v 2 (32), which
are built first, and the walks of 28 and 29; the tutorial (30, merged in 2026-12-19) is mission T of phase 2, after phase 1.
**79 (the third-person view and the walking cutscene, 28 and 29) comes before it** (the author, 2026-12-18); it is done, so the build can start.
The row was reset from in progress to open on the author's card, 2026-12-20: no build has started.
**Design (proposal, 2026-12-08): [campaign/campaign-design.md](campaign/campaign-design.md)**
(structure, rules, technology, production, the author's decisions), with the story bible, the 27
mission sheets, sample scripts and the research record beside it. Its fourteen decisions were
answered and its lore additions approved on 2026-12-09 (cards); the lines are in the lore.
Model: Opus 5.5 max for design, xhigh for phase 1 foundations, high for levels (audit 2026-12-09: the campaign design (section 10) says so).
**96 (2026-12-22): a prologue on Matins before mission T**, designed on its own, built in phase 2; phase 1 comes before 96's build.

### 32. 2 v 2 and four-player maps, allied Mechs
From notes: "4-player map, friendly (2v2): Mechs talk to each other, can use an ally's Mech Bay;
one notch weaker, so the player still matters"; "not only blue and red, because coop 4 is coming".
Four sides on a bigger map, two allied pairs. Allied Mechs coordinate, may be mended at an
ally's bay, and each is a little weaker so the player stays the deciding force. The four wing
colours exist. Was set aside as "not to be started unasked": start only on the author's word.
Model: Scout sweep first (ultracode), Opus 5.5 max (was Fable) for the design, Opus 5.5 xhigh for the build (audit 2026-12-09: two-team assumptions sit in the rules (GameWorld.cs u.team < 2), map, eval and HUD).

**The author's word (2026-12-08): built before the campaign (31), which uses it from its third
act.** The campaign asks whether this delivers general alliances (three-sided and four-way fields)
or fixed pairs only, and needs base positions as a generator input (campaign design, R10, R17 and
decision 7). **Decided 2026-12-09 (card): general alliances**, teams as a per-side setting, so three-sided and four-way fields work as well as 2 v 2.
For multiplayer's sake (33): what 32's author should keep in mind is in [docs/multiplayer-audit-1.md, "Advice for 32"](multiplayer-audit-1.md#133-advice-for-32); what that audit assumed about 32 (A1 to A16) is in its section 12.
**AI concept and technical draft (2026-12-15): [two-vs-two-ai.md](two-vs-two-ai.md).** The AI half only, written ahead of the
sweep and design session, which checks it against its own sweep. One Commander a side, no team brain: allies coordinate
through six public signals (attack, help, coming, cannot, fall back, taking) that a human ally sends and reads too. The AI's
single-enemy picture becomes a view a foe with one focus foe, so a 1 v 1 plays as before. The allied Mechs are a pair with
rules (never one against two, one mends at a time, an ally's bay) and say what they do. With it: the contract the AI needs
from the world (its section 7), the AI's two-side assumptions by `file:line` (8), evaluation formats and named trials (15),
build stages A0 to A7 (17) and **twelve choices for the author with the defaults it assumed (18), none answered yet**.
Nothing in it is built or decided.

### 33. Multiplayer (several modes)
From notes: "Campaign. Multiplayer."; "multi of several kinds: Mech, 4 players etc."
Online play: 1 v 1, 2 v 2 (32), co-op against the AI, a Mech mode. Needs a deterministic or
server-authoritative simulation, lobbies, and the cheat off.
Model: Opus 5.5 max (was Fable; the re-check of 13.1 and A1-A16 at ultracode): a feasibility note only, no build before 32 (audit 2026-12-09: the simulation runs on NavMeshAgent and Unity's crowd, which is not deterministic, so lockstep is doubtful).
First audit: [docs/multiplayer-audit-1.md](multiplayer-audit-1.md) (2026-12-09, before 32); redo after 32.
Since 2026-12-15 the project is on 6000.7 (6.7 LTS), so the audit's "Netcode for GameObjects 3.x needs
6000.7" no longer rules NGO 3.x out (its dependency on Netcode for Entities still stands): recheck at the second audit.

### 34. Research: a research house and research points
From notes: "research house"; "researcher that makes research points, buy from those and money";
"Research?".
A research building where researchers produce research points; technology costs points plus
ore. Settle how it sits with the Armory's upgrades (replace, extend, or a separate tree) and
teach the AI to use it.
Model: Opus 5.5 max (was Fable) for a design card, then Opus 5.5 xhigh (audit 2026-12-09: must settle against the Armory upgrades and the campaign tech gate).

### 35. The books readable in the game
From notes: "the books should be readable in the game".
The Three Books of the Readings (`docs/lore/the-three-books.md`) and other canon texts readable
in the Field manual next to the Chronicle, Old Language with its Vulgar reading.
Shares UI files with 48 and 45 (never at once); 48's hints may point to it.
Model: Sonnet 5.5 high (UI page, text from canon).

### 36. More music (third-party)
From notes: "more kinds of music".
More CC0 or CC-BY tracks for more moods (night, the Quenching, victory, defeat, the Season),
each registered and credited. Measure loudness with `Tools/measure_music.py`.
Model: Sonnet 5.5 medium (asset and licence bookkeeping).

### 37. Own music: LilyPond score, MuseScore 4 render
From notes: "create some music with LilyPond and realise it with MuseScore 4?".
An experiment the author judges by ear: write a score in LilyPond, render it with MuseScore 4.
It is home-made music, which the project rejected before for synthesised tracks; it is kept
here by the author's choice (2026-12-08). Licence: our own score is MIT; **the render's sounds
must allow redistribution** (MuseScore's bundled General soundfont is the safe path; Muse Sounds
have their own terms). Check and record in `THIRD-PARTY.md` before anything is committed.
Model: Opus 5.5 medium (audit 2026-12-09: an experiment judged by ear).

### 48. Rework tooltips and a learn-to-play system
From notes (2026-12-09): "the button tooltip is not necessary to show all the time; we need to
rework our tooltip and a user-learns-how-to-play system".
Today the button tooltips show all the time. New: (a) rework them so they appear when they help
and not otherwise (what triggers, how long, what the first-time user sees versus the veteran,
no clutter during play); (b) a system that teaches a new player the game as they go (contextual
first-time hints on the first use of a control or situation, remembered per player, dismissable,
a settings switch to turn them off), not a permanent help screen. It complements the tutorial
mission (30, built in the campaign's phase 2) and the readable in-game books (35); the author's
earlier rule stands: brief hints at the control, the tutorial teaches by doing.
The author's answers (card, 2026-12-09): the first hints are for **selection and drag-select**
(camera, command cards and the tactical view follow); hints are **remembered per player
profile** (each shows once; a settings button resets them); **one settings switch, Hints on/off**
(off hides the first-time hints; button tooltips still show on a short hover).
Model: Opus 5.5 high (UI Toolkit HUD and menus; reviewer at default effort). Files:
`UI/HUDController.cs`, `UI/MenuController.cs`, the USS/UXML; do not run beside 31, 35 or 45
(shared UI files).
96 (2026-12-22) is a prologue that teaches too: settle there what the hints need not repeat. Never beside 96.

### 51. A doctrine for each wing
From the game audit (its proposal 5, "wing choice with a doctrine each"); listed on the
author's word, 2026-12-09.
The wing choice is in the game as paint only (`World/Wings.cs`, `30d3931`): Blue, Red, Green or
Yellow change the colours and nothing else. The other half: each wing fights its own way, drawn
from what it wants with the Starforge (the lore's four wings: the Kindlers would relight it, the
Keepers seal it cold, the Bearers carry it whole to Matins, the Returners give it back to the
orders). A doctrine is a trade, never plain strength: the lore keeps the wings equal, so every
gain is paid for. It rides on the wing choice, so a match that takes no choice (evaluation,
benchmark, trials: `Wings.TakesChoice`) stays Blue against Red with no doctrine and the
baselines still compare. By the standing rule the opponent plays its own wing's doctrine and
reads the player's.
**Needs the author's card before any build:** what a doctrine may change (costs and timings, a
unit or order of its own, the knight's temper, or only the staff's plan weights); how large it
is; whether Skirmish offers "no doctrine"; the lore wording (a doctrine row is a lore change and
needs his OK).
**Author's card, 2026-12-09:** already decided that **every wing has a special unit of its own**;
a doctrine may change (1) **the AI staff's plan weights**, (2) **a unit or order of its own** (the
wing's special unit), (3) **the knight's temper** (how the wing's Mech judges petitions and
fights); not costs and timings. **No "no doctrine" option: picking a wing picks its doctrine**
(Skirmish too; evaluation, benchmark and trials still take no choice, so the baselines compare).
**Design, 2026-12-09: [docs/wing-doctrines.md](wing-doctrines.md).** A doctrine is the wing's own
company, the staff's leaning and how the wing asks its knight, with each trade inside its own
rule; a match that takes no wing choice reads no doctrine at all.
**Author's cards, 2026-12-09 (the design's six cards):** the companies are the Kindlers'
**Pathfinder** (flares that show both sides), the Keepers' **Douser** (cold smoke that blinds both
sides), the Bearers' **Wain** (a wagon of litters that fires nothing) and the Returners'
**Yeomen** (four capes who are the knight's from the Mech's landing to its fall, not the
commander's); all on the Garrison's `Y`, capped. The size is **plain**: plan leans of 0.20, knight
leans well inside the orders' own range, how the Mech fights untouched. **The lore rows are
approved as drafted** (design, section 5) and go into the lore with the build, when the units
exist. Not asked, so defaults and his to change: names, costs, caps (design, section 10).
Gate (design, section 8): a Full evaluation on the default wings unchanged (no doctrine read at
all), and the league (`Tools/league.py`, taught the wing pairings: 12 ordered pairings x 30 seeds,
180 games an entrant) showing no two wings further apart than the runs' spread (two standard
errors, about 70 Elo).
Model: Opus max (was Fable) for the design card, Opus 5.5 xhigh for the build, reviewer xhigh
(balance, `AI/Commander.cs`, `AI/StrategySelector.cs`). Before 32 (four wings on one field) or
with it; never beside another `AI/Commander.cs` item, so after 52. The build's stages and files
are in the design's section 9; it may be split into 51b (the manner) and 51c (the companies, a
roster session).
**Done (70beadb, af59046, 4751c78, 970ddc0, 745d25b, 2026-12-09; 94632f2, 8452999, 1f55d27,
2026-12-16).** 51b the manner (70beadb: staff lean, habits, the knight's lean, setup line, league
wings; Full on the default wings 19/20, 0 lost). The first wing league (2026-12-09): Red (Keepers)
84-98 Elo behind Blue and Green, beyond two SE; the design's fix is its lean shrunk. 51c the four
companies raised (af59046, 4751c78, 970ddc0, 745d25b). The Yeomen's fix round (94632f2: on the
knight's flanks; docs/measurements.md › AI: The second audit). The Keepers' wall lean halved
(`KeepersWallLean` 0.10, 8452999). The second wing league (360 games on 8452999's tree, 1f55d27)
passes: no pair beyond two SE (Blue 0, Green -34, Yellow -55, Red -60 +-64 Elo; docs/measurements.md).

### 94. A lore name for "WING ACROSS"
From notes (2026-12-22): "wing accros, need to be more lore [friendly]".
The opponent's row on Operation setup reads WING ACROSS (`UI/MenuController.cs`), and "the staff across", "stands across" follow
it in the HUD, the Field Manual and docs/gameplay.md. Find a name the Host would use: three or four candidates from the canon
(`lore` skill; Old Language only from `docs/lore/old-language.md`), short enough for the row, on one card; then change every
player-facing place at once. The lore uses "the wing across" itself (section 13's table), so a new term there needs his OK.
Internal names (`acrossWing`, the saved preference) stay.
Check: a grep finds no old wording in player-facing text, the row fits at the smallest window size (a capture), `LoreTrials` pass.
Never beside 45 or 48 (menu files).
Model: Sonnet 5.5 · high.

### 96. Prologue on Matins: a walk, a drive, a lumen service
From notes (2026-12-22), in short (the note names a real town; it stays out of this public repo by the author's wish, and is in the
author's notes: ask him or the project memory `matins-prologue-places`): a tutorial on Matins that looks different from Vesper;
pleasant, not too crowded, skippable; tactics and lore both. Then a quick drive in a light vehicle through a town modelled on a
real one, from a street to the church, with the streets around it and a school that stands as an academy. There a lumen service,
and the lore told on the way. The drive is skippable too.
**The author's card (2026-12-22): a prologue before "Since the Lift"** (campaign mission T): Matins first, then the lift down to
Vesper and the first fight as designed. Part of 31's phase 2, and **needs 31's phase 1**; 79's walking view (done) carries it.
Design stage (ends in cards): the route and its length (aim at five to eight minutes in all), what is taught here and what in
T, what the lore tells, what of the town is built (few models, well made). Canon first: Matins is the seat-world with one stone
city and one square, so a town, an academy and a church there are lore additions that need his OK (`lore` skill).
**Map data: check the licence before any use.** "Open maps" is most likely OpenStreetMap, whose ODbL has share-alike terms for
data; the repo allows CC0 and CC-BY only. Building from his own photographs and memory needs no data.
Check: the design approved by card; then a play-through trial that finishes with and without each skip, 0 exceptions, and the fps
floor (33) on the drive. Never beside 48 (hints) or another menu item.
Model: Opus 5.5 max (design), Opus 5.5 high (build).

## Audio (audit 1, 2026-12-15)

Items 60-65 come from [audio-audit-1.md](audio-audit-1.md), a read-only audit by a low-tier Gemini
model (the author, 2026-12-15). **Nothing in it was checked when the items were written**: the
session that takes one up first verifies each finding it acts on (Grep the named code, re-measure
with `Tools/measure_music.py` or the audio notes' tools) and drops or corrects what does not hold,
saying so in the item. All of 60, 61, 63, 64 and 65 touch `View/AudioDirector.cs`: one at a time
(order 60, 61, 63, then 64 and 65). Any new or replacing sound goes through the licence rules.

### 60. Audio code fixes from audit 1
No new assets. Audit sections 2A, 2C-2G and music suggestion 2. (a) `PlayUI` sets `ui.pitch` on
one shared source, so a menu hover re-pitches a playing order cue or `mechRadio`: separate sources
or a small UI voice pool. (b) The six loop beds (`waterSrc`, `fireSrc`, `hoverSrc`, `humSrc`,
`coreSrc`, `flamerSrc`) are said to stay playing at volume 0 and hold real voices: pause them below
the `Tanks()` threshold. (c) `lastPlayed` is keyed on the clip array, so a far unit's shot can mute a
near one for up to `minGap` (Gatling 0.52 s): key it by unit or nearness. (d) `MechInbound` times the
6.5 s drop roar in game time (off at 2x speed); pause does not hold one-shots or the bell; an empty
selection (death pruning, clicking ground) plays `uiSelect`. (e) `GameSettings.InterfaceVolume`
does not reach the in-match UI cues. (f) Music keeps combat/tension over the debrief after the
match ends (`world.running` stays true): leave it at `winner >= 0`. (g) Minor: Mech-Hunter's Lance
plays the Mech railgun at full volume (`e.scale` ignored); `WeaponKind.MachineGun` raises the rifle
projectile kind in `FireRoster`; `SoundBank.shield` loaded but never played (use or drop); a stale
"Three 48 s stems" comment in `SFAssetPostprocessor`.
Check: a numeric audio trial per fix (voices in use with no hover/water near, pitch of a playing
cue after a hover, the drop roar's offset at 1x and 2x, no select cue on an empty selection).
Model: Opus 5.5 high (View plus one World line in `GameWorld.Roster.cs`).
Re-checked by 76 ([audio-recheck-76.md](audio-recheck-76.md), 2026-12-16): every finding a-g **confirmed** by code read (PlayUI shared source, six beds never paused, `lastPlayed` per clip array, `MechInbound` in game time, empty-selection select cue, `InterfaceVolume` unused in match, music over the debrief at `:837`, Lance ignores `e.scale`, MachineGun kind 0, `shield` unused, stale comment now at `SFAssetPostprocessor.cs:215`); not measured: the real voice count and the pause/one-shot behaviour.

### 61. UI sounds levelled, HUD clicks heard
Audit 2B and 4D (first part). The `ui_*.ogg` cues are said to spread ~32 dB in RMS (`ui_select`
0.006, `ui_notice` 0.258), so hover and select are near silent: level them in `Tools/make_audio.py`
(or the gains), and give the in-match HUD (command cards, idle-worker tab, report pings, minimap,
pause) a quiet click, through `InterfaceVolume` once 60(e) is in. Check: RMS/peak of each cue
re-measured, a spread target (say within 6 dB per cue class) written in the item.
Model: Sonnet 5.5 high.
Re-checked by 76 ([audio-recheck-76.md](audio-recheck-76.md), 2026-12-16): the 32 dB RMS spread is **wrong** for today's files (`ui_select` rms 0.19, not 0.006; file spread ~10 dB); with the in-game gains the effective spread is ~19 dB, and only the hover click (12 ms, gain 0.07) is faint (~13 dB under the music), select is not; CLAP hears `ui_click`/`ui_select` as clicks. Silent HUD clicks: not re-checked.

### 62. Music loop seams, levels and the calm pool
Audit section 3 (suggestions 1, 3, 4, 5, 6). `music_tension_0` is said to carry 1.28 s of silence
at the loop and a 7.4 dynamic swell; the `.mp3` tracks are not edge-trimmed (`make_audio.py` trims
`.wav` sources only); `calm_0` and `calm_2` sit under the loudness floor while four tracks peak at
1.0; `calm_4` (synthwave) and `calm_2`'s 40 s minor opening fit the calm pool badly. Also: a menu
distinct from base-building, and music ducked under the night chant and Vespers bell (or with 63).
Replacement tracks go through item 36 and the licence rules. Check: `measure_music.py` before and
after, edge silence 0 on every loop. Model: Sonnet 5.5 medium.
Re-checked by 76 ([audio-recheck-76.md](audio-recheck-76.md), 2026-12-16): `tension_0` silence is 1.55 s (**changed** from 1.28; swell 7.4 confirmed); `.mp3` untrimmed **confirmed** (`calm_4` 0.66/1.92 s, `combat_0` 0.19/0.39 s plus a ~0.6 s dark gap, `calm_2` 0.1 s). Loops: only tension and combat tracks loop (calm plays through). **`tension_1` (20 dB), `tension_2` (28 dB) and `combat_3` (37 dB) are NOT seamless** (decay, then restart at full level), `combat_0` has a gap, `combat_1` a soft seam, `combat_2` is seamless: the audit's "seamless" is **wrong** for three. Levels: only `calm_2` is under 0.05; the peaks are scaled down by the gain: **changed**/harmless. Calm pool: `calm_1` and `calm_5` calm by both tools; `calm_2` unsettled (0-40 s minor 0.96/0.63, CLAP tense); `calm_3` (audit's cleanest) reads tense to CLAP, numbers pass: disputed; `calm_4` passes the numbers, CLAP weak calm, issue is palette and 2.6 s silence. Menu music and ducking: not re-checked.

### 63. A mixer: buses, limiter, ducking, panning, zoom
Audit 4D (second part), 4B (spatialisation), 4C (panning, zoom). Route music, effects, ambience,
UI and the coming voices (55) through a Unity `AudioMixer` with a gentle master limiter; duck music
and ambience under `mechRadio`, the bell and the chant; optional Effects/Ambience/Interface sliders
in the settings; pan the single hover, flamer, hum, water and fire loops toward their source the
way `TankVoice` pans the Maulers; let camera height (`rig.distance`) soften far views. Read the
`unity:audio-setup-mixers` and `unity:optimize-audio` skills as reference. Check: peak at the
listener in a large Mech fight (burst capture) under the limit, pan of a loop with its source left
and right, the audio CPU cost in the profiler. **Comes before 55's voices reach the game.** Model: Opus 5.5 high.
Re-checked by 76 ([audio-recheck-76.md](audio-recheck-76.md), 2026-12-16): code facts hold (no mixer; hover/flamer/hum single unpanned sources; `waterSrc` zoom-attenuated, others not); peak, CPU and ducking need an Editor/player run: **not re-checked**.
For the far-view softening: [gun-sound-from-study-game.md](gun-sound-from-study-game.md) keeps the study game's layered gunshot with distance low-pass, delay and echo (2026-12-18; unheard in StarForge; its sub breaks our 45 Hz rule).

### 64. Missing sound cues and creature foley
Audit 4A and 4B. Cues for the unvoiced events (`UnitReady`, `Why`, `Wounded`, `Mended`,
`CelebrantFell`, `Reckoning`, `PlantIgnited`); a sound for the Pathfinder's flare (it raises no
event today, per the audit) and the Douser's shell; organic sounds for the Biolab creatures in place
of the laser takes (Spitter, Razorwing) and the shared `stomp_0` (Skitter, Gorehorn, bites); a
Marksman crack of its own; Aegis flak and Swift bursts apart from the Mech autocannon; more takes for
the single-take hits; `build_0` (a 5 s computer noise) replaced by a placement thud. Third-party
sounds first (CC0/CC-BY, licence rules); overlaps 56. Lore check for what each event should sound
like (`lore` skill). Check: each cue fires once per event in a trial, `check_licences.py`.
Model: Opus 5.5 high.
Re-checked by 76 ([audio-recheck-76.md](audio-recheck-76.md), 2026-12-16): unvoiced events **confirmed** (none handled); `build_0` **confirmed** a 5 s steady computer tone (CLAP alarm/chime/computer, pitch 800 Hz, rms 0.41, the loudest effect); single takes confirmed; Spitter/Razorwing's clips are laser shots (`bolt`/`pulse`: CLAP laser 0.26-0.35) and `stomp_0` is a thud (92% under 120 Hz: thin on laptop speakers; so are `bigboom_0`, `rumble_0`, `thud_0`, `mine_0/2`), unit-to-clip mapping and the Pathfinder flare event not re-read. New: `mech_servo` reads as a beep, `treefall`, `knife`, `hitmetal` doubtful as named.

### 65. Rain and night ambience
Audit 4C. Rain is drawn (`FXDirector.Weather`) but silent: a rain bed driven by its intensity.
Daytime birds sing on night maps: night birds or none. The synthesised birds, wind, water and fire
are 56's. Third-party first, licence rules. Check: bed level against rain intensity in a trial, no
day bird at night. Model: Sonnet 5.5 high.
Re-checked by 76 ([audio-recheck-76.md](audio-recheck-76.md), 2026-12-16): silent rain and day birds at night **confirmed** (`Birds()` has no night test); **new:** `bell_vespers.wav` carries bird chirps from ~7 s, so the night bell brings day birds itself; birds are pure FM chirps (CLAP puts radio/alarm beside bird); `fire` and `water` beds do not read as fire/water (low confidence).
From notes (2026-12-22): "No birds at night". The author asks for it too. It covers the birds seen as well as heard: `View/Fauna.cs` has no night rule, so check whether its songbirds fly on night maps and roost them.

## Bugs, performance, platform, maintenance

### 38. WASD panning sometimes stops (windowed)
From notes: "WASD sometimes stops working, not full screen".
In a window the WASD camera keys sometimes stop answering (focus or input state). Reproduce,
find the cause, fix.
Model: Opus 5.5 medium, start from a lead (audit 2026-12-09: RTSCamera.cs blocks WASD while Ctrl/Cmd/Alt reads pressed: a modifier stuck after Cmd+Tab (a guess, not reproduced)).

### 39. More fps without losing quality
From notes: "where to gain fps without losing quality".
Ongoing: find frame time that costs no picture quality (the bar is 35 fps; spare frames go into
render scale). Measure on the built player with the `measure-performance` skill.
Model: Opus 5.5 xhigh (profiling and A/B diagnosis).

### 40. Windows build
From notes: "Windows support".
Decided 2026-11-29: Windows ships too, Mono on both. Build, run and test a Windows player
(needs a Windows machine to test on), fix what is Mac-only.
Unity 6.7 (2026-12-15): Windows players link the MSVC runtime dynamically and copy
`vcruntime140.dll`, `vcruntime140_1.dll` and `msvcp140.dll` beside the exe (`PlayerSettings.Windows.copyVCRuntime`,
on by default): ship them in any zip or installer. 6.7 also fixed a Windows x64 Mono GC bug (UUM-153024).
FSR 1 stays the upscaler there (FSR 3/4 are D3D12-only and temporal: 70).
Model: Sonnet 5.5 high for the cross-build, Opus 5.5 high for fixes (audit 2026-12-09: two parts: build from this Mac, then test on a host).
98 (2026-12-22) signs this build and makes its installer: this item comes before 98.

### 41. Engine and tool upgrades
From notes: "Blender update"; "Unity 7?".
Finish the Unity 6000.6.12f1 follow-ups (version strings in docs and tools, baselines, a
recompile and trial pass); evaluate Unity 7 when it is out (what breaks, what it gains); update
Blender and re-run the headless model pipeline.
Model: Sonnet 5.5 medium (audit 2026-12-09: ProjectVersion is 6000.6.12f1 and the doc strings are fixed; left: baselines and a trial pass).
Unity 6.7 LTS (6000.7.0f1, 2026-12-15): upgrade committed (1e1c012), obsolete APIs and version
strings fixed, compile, `MapSweepCover`, `SeasonTrials.SaveFile` and a player Quick run on it; the rest
is 69 (variants, the player's look, baselines), 70 (new rendering options), 71 (bounce light) and 72
(Unity 7 / CoreCLR, the parked part).
**Done (87b17d0, 01244c9, e4090eb, 2026-12-09):** engine 6000.6.12f1; the fps and Full baselines
not re-taken (the author's card); the Unity 7 part parked.

### 49. Editor queue: the orchestrator/PM comes first
From the author (2026-12-09): "the queue always needs to respect the orchestrator/PM session;
rework that as a priority line / an extra allowed task".
Today every session's jobs wait in arrival order in `Tools/queue.py`, so a short orchestrator job
(a compile, a restore of a bad file, a state check, a cancel) waits behind long peer jobs (a
12-minute probe), as happened on 2026-12-09 when a regressed file sat in the tree. New, by the
author's card (2026-12-09): **a priority line, front of the queue, never preempting** (a
running job always finishes; an orchestrator/PM job is the next one run, ahead of every waiting
job), and it is **identified by a recorded session id**: only the orchestrator/PM session may
submit with `--prio`; a peer's `--prio` is refused (the runner re-checks, like every job file).
Also let the orchestrator cancel or hold a peer's job in an emergency (today `cancel` refuses a
job of another session). Check `python3 Tools/queue.py selftest` (240 checks, ~3 min) plus new
checks: priority order, refusal for a peer, no preemption, the lock hook still refusing direct
`editor.sh`.
Also (found 2026-12-09, 51c): a staged copy made before another session's commit reverts that commit's
hunks when applied, since the compare-and-swap checks only for changes after submit. At submit (and again
at apply) refuse a staged copy whose base is not HEAD's version of the file, or 3-way merge it against
HEAD; selftest: a copy taken before a peer commit is refused or merged, never applied as is.
Model: Opus 5.5 high (`Tools/queue.py`, `.claude/hooks/editor_lock.py`; a bug here stalls every session, so reviewer at default effort and a selftest run). Do not run beside a session that holds an Editor window or has jobs running.

### 50. Blown-up building chunks fall heavy and hurt
From the author (2026-12-09, during the fire and debris round): "blowed up building parts should
fall as heavy objects, making damage etc." (his card: in that round). A world rule, not the view's:
when a structure is destroyed `GameWorld` plans where its heaviest chunks come down (own stream
from the match seed and the unit id) and hurts ground units where they land; the view throws the
drawn chunks to those points. Soldiers whose side sees it go down dive clear on a roll (both sides,
fog-fair). No structure, aircraft, Mech or field hospital is hurt; damage is the world's alone, so it
lands the same whether the player sees the death or not. A/B switch (`LegacyRubble`, `-sfoldrubble`);
checked by a trial (hp lost per ring from the wall, a neighbouring structure untouched, how near the
drawn chunks land to the world's points) and Quicks per arm.
Model: Opus 5.5 high (World rule; reviewer xhigh).

### 66. CI: a compile check on every push
From the [project audit of 2026-12-15](project-audit-gemini-1.md) (finding 2.5, checked: true). The only
CI workflow is `.github/workflows/licences.yml`; nothing compiles the scripts on push, so a broken
commit is found only when the next session opens the Editor (today `offline_compile.py --tree HEAD`
before a push guards this by hand, and only on this Mac). **Feasibility first**, written into this item
before building: a Unity compile in GitHub Actions needs a Unity licence in the repo's secrets
(GameCI; the terms of a Personal licence for CI must be read on Unity's own pages) and minutes on a
runner; a Roslyn-only compile would need Unity's reference assemblies, which may not be committed
to a public repo. If neither is clean, say so and drop the item with the reason. Nothing secret in the
repo; the author adds any secret himself. Check: a pushed commit with a deliberate compile error fails
the job, a clean one passes (on a branch, not main, and only on the author's word to push).
Model: Sonnet 5.5 high.

### 67. Let Claude "listen": a sound-judging skill
From the author (2026-12-15): is there a way or a skill for Claude Code to hear or understand sounds
better? **A dependency of 55 (voices) and the audio audit's items 60-65**: today nothing can be
listened to from the agent's side, so sound work is judged only by loudness, centroid and the
under-120 Hz share (`Tools/CLAUDE.md`), which cannot tell a laser from an acid spit, a clear voice
line from a garbled one, or a calm track from a creepy one.
Find out what works here, try it on sounds we already have, and pack what works into a project skill
(`.claude/skills/<name>/`) that 55 and 60-65 call. Starting points to check, none tried yet:
- **Gemini's audio understanding** through the existing `gemini` skill: upload a clip, ask what it hears
  (our own files only; the audits came from its low tier, so test a stronger tier and judge it on clips
  whose content we know).
- **Speech to text** (a local Whisper model, e.g. whisper.cpp on Apple silicon) to check that a voice line
  says its text, for 55: word error rate against the script.
- **Audio-text embeddings** (CLAP and similar) to score a clip against words like "acid hiss" or
  "wing buzz", and to compare a candidate with a reference.
- **Spectrograms as pictures** (Claude reads images): onsets, tails, loop seams, clipping.
- **Richer numeric features** (onsets, loudness over time in LUFS, loop-seam check), beside
  `measure_music.py`.
Licences and terms for each tool and model (code and weights), run locally where possible, nothing
sent outside but our own sounds. Check: a blind test of each method on about 20 known clips (the
right label picked, a voice line's text recovered); write the hit rates into this item and keep only
what beats the numbers we have. Model: Opus 5.5 high.

**Done (2026-12-16): the `sound-judge` skill** (`.claude/skills/sound-judge/`), tools
`Tools/sound_judge.py` (numbers, features, spectrogram pictures, loop seams, whisper `say`, `setup`),
`Tools/sound_judge_clap.py` (CLAP labels/compare/mood), `Tools/sound_judge_eval.py` (blind sets, scoring).
Blind test on our own clips (the method saw `cNN.wav`, never a name; pictures and numbers were read by
fresh read-only subagents; key kept apart). Hit rates, top-1 (top-3):
- *Is this the sound I meant* (21 clips, 27 labels with 6 distractors): today's numbers read by Claude
  5/21 (10/21), centroid rule 4/21; richer features 12/21 (15/21); spectrogram pictures + features
  12/21 (17/21); CLAP (`laion/larger_clap_general`) alone 10/21 (16/21); **CLAP top 5 + pictures +
  features read by a blind subagent 17/21 (18/21): kept**. New take like the old (27 kinds): numbers
  13/27, **CLAP `compare` 20/27 (27/27 top-3): kept**. No held-out identity set (the combined reading
  was chosen after seeing these 21): expect less on new sounds.
- *Does a voice line say its text* (9 PoC lines + 3 reversed): **whisper.cpp small.en 12/12**, WER 0.00
  on all three treatments; reversed copies WER >= 1.0, refused. Today: no method. **Kept.**
- *Is this loop seamless*: built set (9 loops, 8 broken by silence/cut/fade) edge silence alone 13/17,
  `seam` numbers 15/17, wrap picture 15/17, **either 16/17: kept**; held out (8 other loops + 8 cut
  inside them) edge 7/16, numbers 11/16, picture 12/16, either 13/16 (missed: cuts inside the water and
  flamer noise beds, maybe inaudible). Two keys corrected on evidence, kept in the script
  (`KNOWN_SEAMS`): `music_tension_1` ends loud and starts sparse, a ~20 dB step at its wrap (audio
  audit 1 called it seamless: for item 62); `engine_hover` is 21.93 of its 0.228 s pulses, the beat
  slips ~16 ms at the wrap.
- *Does this track feel calm* (13 tracks, the pool as label, weak): `measure_music.py` 11/13, CLAP `mood`
  11/13, no gain alone; where the two agree 9/9 right (mostly the easy not-calm tracks; 4 left to the
  author's ear). Kept as a second opinion only.
- Gemini's audio understanding: not tested (the author's card, 2026-12-16: full-screen control to
  attach a file declined for now).
The skill's example: `pulse_0` (what the Spitter's acid plays, `AudioDirector.cs:351`; item 64) ranks
"laser gun shot" 0.36 against "acid spit" 0.09, with a gliding harmonic stack in its picture: audit
4B's "laser" holds; `mech_C_436` (55) says its line, WER 0.00 (1.07 and 1.0 against the other two
lines). Setup ~1.4 GB, git-ignored; peaks 0.8-1.1 GB RAM, one model at a time.

### 68. Faster evaluations, same results
From the author (2026-12-15, card "safe set"): cut the wall time of AI evaluations without changing
what they measure. Caps (720/900 s), the 8x pinned 0.1 s step, seeds and game counts stay as they
are; fps benchmarks are untouched (they run in real time by design). Three parts:
- **Player Quicks by default.** `queue.py player-eval quick` (78-120 s) in place of the Editor's Quick
  (~6 min, plus queue waits): already allowed by the author's card of 2026-12-04. Make it the default
  in the `measure-performance` and `verify-change` skills and `Tools/CLAUDE.md`; the Editor Quick stays
  for what only the Editor can run (`quick-unpinned`, trials that need Editor statics).
- **Player Fulls, after one parity check.** One build, one Editor Full against one or two player Fulls:
  wins per opponent the same and lengths inside the spread (docs/measurements.md › Game: The eval step
  pin and the headless player). Pass: Fulls go to the player (estimated ~8-12 min against 27-35);
  fail: write what parted and keep the Editor Full. A Full is a heavy run (the author's rules for those).
- **Automatic pre-flight before a heavy run** (queue or `editor.sh eval` / `player_eval.py`): Editor at
  No Throttling, screen not locked, keep-awake held, the app under test in front where it must be;
  refuse or fix before starting, and print the check in the report. Saves the voided and stalled runs.
Not in this item (the author did not pick them; untested): two player evals at once, skipping
presentation work in evaluations, a working `--nographics`.
Check: the parity numbers above; a Quick and a Full timed before and after (wall time, `clock:` line);
pre-flight refuses a run with throttling at Default. Model: Opus 5.5 high.
**Done (f3713c2, fd39a33, 9e52396, f8699ba, 2026-12-16):** player Quicks the default; the
pre-flight (a locked screen only warns: the author's card); the player lane's real holder in
`queue.py status`; parity Fulls run, the rule failed on five games' spread, so Fulls stay in the
Editor (the author's card).

### 69. Unity 6.7: shader variants, the player's look, baselines
From the 6.7 upgrade (2026-12-15, 1e1c012). What the upgrade session could not close:
- **Shader variants**: Build step 5 after a match on 6.7. URP 17.7 changed keyword sets (SSAO
  keywords prefiltered as one set, `_ReceiveFog` on every Lit material, a light-falloff prefilter),
  and `Settings/SF_ShaderVariants` was recorded on 6.6.
- **The built player draws what the Editor draws**: SSAO now comes only from the volume stack (the
  `ScreenSpaceAmbientOcclusionVolumeOverride` in `Assets/Settings/DefaultVolumeProfile.asset`; the
  renderer feature's own settings are inert), and creature glands need `_EMISSION` (6.7 sets it only for
  `RealtimeDirectEmission`; the generator does since the same day; `SF_glow_*` need nothing). Check on the player: a `-sfshot` at a creature and at the base with AO on and off in Settings
  (the AO-off shot must differ), and the glow's warm pixels.
- **Baselines on 6.7**: the fps pairs are run (2026-12-15: 43.6 and 43.0 fps against 42.3 and 42.3 on
  6.6; docs/measurements.md › Game: The texture round on Unity 6.7). Left: one Full (heavy: only while
  the author is away). **Read the adaptive-resolution miss share again** (`Scripts/Game/CLAUDE.md` asks for it
  after any engine upgrade: a mode at 25 ms sits on the test; 44-44.5% at 0.60/0.35 on 6.6).
- **The release app on 6.7** (done 2026-12-15: verify passes, hardened flags, two 420 s runs, 0 exceptions): the upgrade's player Quick ran the eval build, which is signed plainly;
  the hardened `Builds/Quenchstone.app` (`BuildMac.Harden`: `--options runtime` with
  `Tools/entitlements.plist`) has not been built on 6.7. Build it, check `codesign --verify --deep
  --strict` passes, and run a copy with `-sfbench 20 -sfmute -sfbenchout <abs>`: it must start, not hang.
Model: Sonnet 5.5 high (measurement, the `measure-performance` skill). After the graphics session's 6.7 commit.

### 70. Unity 6.7 rendering options: MetalFX Spatial, GTAO, AgX
New in 6.7, each an A/B against today's, each the author's call on the look (gallery at a held scale
plus fps pairs; `measure-performance`):
- **MetalFX Spatial upscaling on the Mac.** 6.7's upscaler priority list takes the first upscaler
  the platform supports, so `MetalFX Spatial` first and FSR 1 second keeps Windows on FSR 1 with no
  code. Needs the MetalFX built-in package; macOS 13+. **The temporal upscalers are out** (MetalFX
  Temporal, FSR 2-4, DLSS, STP): they need motion vectors, and no shader here writes them (root rule).
  Measure sharpness by the Game notes' Laplacian at scales 0.60-0.77, and fps at the same scale.
- **GTAO** (6.7's default AO, the volume override's mode) against today's SSAO. GTAO reads normals,
  so it adds a depth-normals prepass over the terrain: the project chose depth-only SSAO on purpose
  (`Editor/RenderSetup.cs`); price that pass.
- **AgX tonemapping** against ACES. The View notes say ACES turns pale hot colours to cream at high
  gain (fire and explosion flipbooks); AgX may keep them hotter. Every grade and flipbook gain was
  tuned under ACES, so this is a look round, not a switch.
Model: Opus 5.5 high. After 69 (one baseline to compare against).
**Done (2026-12-18): all three tried, none taken** (the author's cards; numbers in docs/measurements.md ›
Game: Unity 6.7 rendering options). They stay test flags (`View/RenderTune.cs`): `-sfupscaler <id>`,
`-sfmsaa 1|2|4`, `-sfao gtao[,minpx] | ssaonormals`, `-sfgrade agx`. MetalFX Spatial: 14-32% sharper at
one scale, no fps cost, but URP 17.7 draws it as a black checkerboard over 2x MSAA, so only with MSAA off;
FSR 1 kept. The priority list alone changes nothing here (`QualityController.ApplyUpscaler` sets its own
id). GTAO: a shade softer than SSAO; SSAO kept. AgX: brighter and flatter under today's grade; ACES kept
(a regrade under AgX would be its own look round). Not run: GTAO's prepass price and AgX's fps (both
declined on their looks first); the mirror's closing FSR run (voided: the Mac was used), so the MetalFX
fps pair rests on three runs plus the day before's FSR control (55.8); the Windows build with the MetalFX
module (C# is compiled out there).

### 71. Real-time bounce light (Surface Cache GI)
6.7's Surface Cache GI gives real-time diffuse bounce in URP without baking: fires, burning buildings
and base lights at night could light the ground and hulls round them. **Feasibility first**: it needs
Default Mesh Buffer Target set to Raw (every mesh's buffers readable by compute: memory on an 8 GB
Mac), no static batching, Enlighten off (already); its cost on the A18 Pro is unpublished. Try it on
a copy of the renderer with a forced night (`NightRules.Force`), measure memory and fps pairs, show the
author a night gallery against today's; drop it with the numbers if it does not pay. Windows too
(D3D11/12, Vulkan): it must not be Mac-only.
Model: Opus 5.5 high.

**What 6.7 asks of it** (2026-12-20, from the 6000.7 manual's Surface Cache GI pages (`urp/surface-cache-gi*.html`,
`surface-cache-gi-introduction.html`) and URP 17.7's source; the volume override's reference page 404s):
- *Settings, build-wide*: URP; Default Mesh Buffer Target **Raw** (Graphics > Mesh Settings; cannot change in play);
  static batching **off** (we mark the saved scene's scenery `BatchingStatic` in `MapBuilder`, though the map is
  regenerated at every start); a device with compute shaders. Hardware ray tracing where the device has it, else
  a compute-shader tracer (slower). The renderer feature has no settings; a **volume override** holds them (State,
  Intensity 0-4, a Low/Medium/High/Ultra preset over sample counts, filtering, cache resolution 16-64, cascades 4,
  size 128 m). It keeps "its own copy of mesh and surface color data" in video memory.
- *Platforms*: runs only where the engine defines `SURFACE_CACHE_SUPPORTED` for the target (the macOS target
  has it; a project without it gets a build error while the feature is listed). **Windows (D3D11/12, Vulkan)
  unverified here**: the Windows build module is not installed; check that define in the StandaloneWindows64
  `Unity.RenderPipelines.Universal.Runtime.rsp` once it is.
- *What enters the cache*: **MeshRenderers and Terrain only**: our instanced trees, the GPU-buffer grass and every
  particle (fire flipbooks, lamps, smoke) neither bounce nor block. Skinned meshes receive but do not bounce.
  Light sources are `Light` components (sun, moon, the pooled fire, house, flash and lamp lights) and emissive
  surfaces. A material's albedo and emission come from its **Meta pass**; none of the SF shaders has one, and
  **a material without one is hidden from the rays** (instance mask 0, `SurfaceCacheWorldAdapter.
  ResolveMaterialHandlesAndMasks`): it neither bounces nor blocks (corrected 2026-12-22; first read as a grey bounce).
  A changed TerrainData is removed and re-added to the cache (at once in a player): `GroundDeformer` edits the
  terrain's heights at every crater. Alpha clip is ignored; transparents get the ambient probe; no specular.
- *What reads it*: only a shader that samples `_ScreenSpaceIrradiance` (URP's `_SCREEN_SPACE_IRRADIANCE` keyword
  in `InitializeBakedGI`/`SAMPLE_GI`). **Every SF shader takes its ambient from `SampleSH` directly**, so with
  the feature on nothing of ours changes until a shader opts in. URP's own path *replaces* the ambient with the
  irradiance, and the cache's sky comes from `RenderSettings.ambientMode`: the day's Skybox mode works, but the
  night's `Custom` probe (`FXDirector.Night`) reads as a **black** sky there, so at night the irradiance is the
  bounce alone and a shader must add it to the tuned night probe, not replace it (replaced, the night would fall
  far under `NightTrials.Look`'s 0.30-0.45 of day). URP strips the keyword's variants and the feature's
  resources from any build whose renderers lack the feature.

**Measured** (2026-12-20, built player, `-sfbench 420 -sfplay -sfnight -sfmute`, seed 1000, AC charged, screen
unlocked, mirrored order A B0 B1 B1 B0 A; peak RSS / footprint from `/usr/bin/time -l`). A = today's build;
B0 = Raw buffers + no static batching, renderer copy listed but unused; B1 = B0 + `-sfscgi` (Medium, intensity 1,
the copy with the feature as camera renderer). The device reports **no hardware ray tracing**: the compute tracer ran.

| arm | fps | scale | worst 5 s / 30 s | frames >40 ms | GCs | RSS / footprint |
|---|---|---|---|---|---|---|
| A | 42.5, 41.7 | 0.87-0.89 | 36.2 / 37.8-38.6 | 39, 33 | 7, 8 | 562-595 MB / 1.56-1.85 GB |
| B0 | 41.5, 41.1 | ~0.88 | 36.2-36.8 / 38.7-38.8 | 31, 21 | 7 | 610-637 MB / 1.62-1.63 GB |
| B1 | 41.1, 40.7 | 0.74-0.745 | **34.4** / 37.4 | **349, 351** | **1154, 1187** | 758-761 MB / **2.08-2.09 GB** |

- The settings alone (B0) cost nothing measurable (+0.05 GB). The GI itself costs ~0.13 render scale (~1.38x
  the pixels; 8-24% of the run at 0.60), puts the worst 5 s under the 35 fps bar, makes ~10x the long frames
  (p99 66.7 ms, worst 551 ms) and ~2.8 garbage collections a second from Unity's own code, and ~+0.45 GB footprint.
- **Night gallery** (`-sfgalleryquick`, A against B1, the second build with `SF_Unit`/`SF_Terrain` adding the
  irradiance to the night probe, gated by a `_SF_SCGI` global): mean brightness within -6%..+3% on every shot
  with the same framing (base, ore, shore, grove fire, burning house); the differences are match state (fire
  stage, units, render scale), no visible glow on ground or hulls round fires. Reasons: fires and lamps are
  particles (not in the cache), our materials are hidden from the rays without a Meta pass, and the night sky is black to it.
- Pairs and galleries: `Builds/scgi/` (git-ignored; `gallery/pairs/*.jpg`, A left, B1 right).
- **The author's card (2026-12-20): keep working on it**: add Meta passes and fire lights; the fps bar drops to 33
  (so B1's worst 5 s 34.4 passes; its long frames and GCs still need a cause). Trial flag and build helper kept.
- **Round 2 (built, runs wait for the author to be away):** Meta passes on staged copies of `SF_Unit` (base colour, or
  the mean of a palette's painted slots: the pass draws a quad, so per-face colours are out of reach), `SF_Rock` (its
  scan) and a new `Hidden/StarForge/TerrainBase` (SF_Terrain's base-map shader, never drawn at `basemapDistance` 4000;
  one mean ground albedo, since the splat control map is bound per terrain at draw time). The player log confirms the
  terrain takes it. Applied only for `BuildArms`, then put back. `-sfscgi` gained `bounce=` (fire, house, lamp lights'
  `bounceIntensity`), `units=none|static|all`, `terrain=0|1`, `ground=`, `pair` (same frozen frame with and without the
  bounce after each gallery shot). Why the switches: **every unit draws with its own material copy, written on each hit,
  build step and ore load, and with a Meta pass the cache re-bakes that copy (a 256 x 256 texture) at every write**, so
  moving units stay out (they still receive the bounce); **a player rebuilds the terrain's whole cache instance at once
  on each TerrainData change** (`SurfaceCacheWorldAdapter.TerrainSet.RebuildConsumers`), and `GroundDeformer` changes
  it at every crater: the suspect for B1's long frames. Runner: `Art/Source/staged/scgi71/run_arms.py pairs2|gallery2`.
- **Round 2 measured** (2026-12-22, both arms rebuilt from one tree, forced night, seed 1000, AC charged, unlocked):
  - *Full pair* (420 s, one pair, no mirror; `T` = medium, bounce 3, moving units, buildings and terrain out of the cache):
    A 42.5 fps, worst 5 s 35.0, 29 frames >40 ms, 8 GCs, scale 0.85, footprint 1.53 GB; **T 31.0 fps, worst 5 s 23.8**,
    1,277 frames >40 ms, 2,239 GCs, scale 0.59 (83% of the run at the 0.55 floor), 2.26 GB. Under the 33 bar.
  - *One switch at a time* (60 s, scale held 0.75, one run each): today 57.9 fps / GPU 16.6 ms; trial build with GI off
    58.2 / 16.7; GI on 39.6-40.5 / 29-31 ms whatever is in the cache (units none or static, terrain in or out, bounce
    1 or 3) **and at the `low` preset too** (40.5 / 30.3). Render thread 2.3 -> 6.3-7.4 ms. So the terrain's re-adds are
    not the cost and no setting tried buys it back. The other three full pairs were not run for that reason.
  - *Why round 1 was cheap* (from the source, not isolated by a run): with no Meta pass on our shaders almost nothing
    was visible to the rays; with them the compute tracer has real geometry to walk (no hardware ray tracing here).
  - *Look* (same frozen frame, bounce on against off, 9 of 15 pairs valid at bounce 3 and 6 at bounce 1; the rest void,
    the camera glides on unscaled time): burning base +3-5% mean brightness, burning grove +1%, mostly a wider green
    glow round the ore; bounce 3 against 1 nearly the same. Side by side it is hard to see.
    `Builds/scgi/gallery2/for_author/*.jpg` (git-ignored). Runners: `diag.py`, `pair_stats.py` beside `run_arms.py`.
  - Windows (D3D11/12, Vulkan) still untested.
- **Dropped (the author's card, 2026-12-22)**: 31.0 fps against 42.5 and a worst 5 s of 23.8 (bar 33), +0.7 GB, for a
  bounce hard to see. Kept: `-sfscgi` (`View/SurfaceCacheTune.cs`, inert in a normal build: no renderer carries the
  feature) and `Editor/SurfaceCacheTrial.cs`; the shader copies with Meta passes and the receiver stay in
  `Art/Source/staged/scgi71/` (local). Nothing in the shipped renderer changed.

### 72. Unity 7 readiness: CoreCLR
Unity 7 (early 2027) moves to CoreCLR and a code-reload model; 6.7 ships the tools to prepare. Read
only first: run Project Auditor's "Migrate to CoreCLR" analysis and list what it flags. Known risk
areas here: statics that survive play sessions (domain reload is off: `RuntimeInitializeOnLoadMethod`
resets, `ReloadHold`), reflection (`AgentInbox`'s `call`, trials invoking private members), and the
Editor tooling's reliance on domain reload. Then an **experimental CoreCLR macOS player** of the eval
build: player Quicks and one fps pair against Mono (the root rule keeps Mono on both platforms until a
measured A/B says otherwise). Report, fix nothing that changes behaviour without the author's card.
Feeds 41's parked Unity 7 part.
Model: Opus 5.5 high (the scan part can be a `scout`).
**Result 2026-12-16** (records: docs/measurements.md › Game: CoreCLR eval player; the scan's working files in
`Art/Source/staged/clr72/`, git-ignored):
- **Project Auditor "Migrate to CoreCLR"** (6.7; its rules come only in `com.unity.project-auditor-rules` 3.2.0, bundled
  with the Editor: added for the run, removed after, by the author's card): 371 items. **UAL0010/UAL0013, 57 types with 311
  static members** that carry neither `[AutoStaticsCleanup]` nor `[NoAutoStaticsCleanup]` (AI 54, Game 89, Sim 15, View
  108, World 77, UI 25); **PAC2018, 3 package DLLs** built for .NET Framework (NUnit, two in `com.unity.pipeline`: Unity's).
  No BinaryFormatter, Assembly.Location, Thread.Abort, Remoting, GetEncoding or IntPtr.ToInt32 anywhere. The auditor
  read the runtime assemblies only; the Editor assembly comes from the scout's inventory below.
- **Statics** (scout): runtime state is already reset for domain reload off (~30 `SubsystemRegistration` resetters,
  `InitializeOnEnterPlayMode`, `AgentInbox.ResetAiSwitches`, per-match setters). Never reset: diagnostic counters
  (`GameWorld.NavRebuilds*`, `FXDirector.PocksLaid`/`DentsLaid`/`MissesCarried`, `HUDController.LostContactLines`),
  `FXDirector.ForceRain`/`ForceShower` (a trial that dies mid-run forces the next Play's weather) and
  `QualityController.*Override` (Editor). Editor: six `[InitializeOnLoad]` static constructors (`AgentInbox`,
  `ReloadHold`, `AgentAudio`, `UxmlLint`, `AuditTrials`, `FloatTrace`) add `EditorApplication` handlers and expect a
  domain reload; `AgentInbox.cs:291` uses `AppDomain.GetAssemblies` (6.7 has `UnityEngine.Assemblies.CurrentAssemblies`);
  reflection into Unity internals: `ResolutionTrials`, `ShaderWarmup`, `EditorThrottle`, and at run time `GameWorld.cs:933`
  (`NavMeshSurface`, guarded). No `string.GetHashCode`; collections iterate by insertion, not hash.
- **The experimental CoreCLR player** (Hub module `mac-coreclr` installed by the author's card; `ScriptingImplementation.CoreCLR`):
  builds in ~30 s; **needs managed stripping Disabled** (at `Low` URP's debug settings lose a constructor and every game
  throws in `HUDController.CaptureMinimapBase`); **prints numbers in the Mac's locale** (decimal commas in the eval report,
  where Mono printed dots; saves are `JsonUtility`, safe). Same tree, 3+3 alternating Quicks, stripping off: 0 exceptions,
  **~1.35x Mono's game speed** (39-40x against 29-30x), but **the games part at step 0** (floats: a unit spawned 1 mm off) and
  **the results differ**: Rusher 429-451 s against 361-388 s (no overlap), Macro 1 of 3 won (2 caps) against 3 of 3.
  **So by the author's card (switch the eval builds only if faster and the same results) the eval builds stay Mono.**
- **fps pair** (same builds, `-sfbench 420 -sfplay`, one alternating pair, 2026-12-16): CoreCLR 42.4 fps at scale 0.93,
  Mono 42.1 at 0.92, worst 5 s 36.6 / 36.0: level; the simulation's p99 4.3 against 6.3 ms.

**Plan for Unity 7** (Mono gone, the Editor on CoreCLR; Unity's notes disagree whether 6.8 or 7.0 first ships that Editor):
1. **Statics:** mark the 57 types: `[NoAutoStaticsCleanup]` on caches and on what is reset by hand today,
   `[AutoStaticsCleanup]` (type and containing types `partial`) where the hand reset can go; reset the never-reset ones
   above. The API is in 6.7, so this can land before Unity 7 and run on Mono. Check: the auditor's UAL count 0,
   `BugTrials.Statics` clean after a trial, a Quick unchanged.
2. **Editor tooling:** move the six `[InitializeOnLoad]` registrations to the lifecycle hooks (`OnCodeLoaded` /
   `OnCodeUnloading`, unsubscribing what they add), `GetAssemblies` to `CurrentAssemblies`, and recheck `ReloadHold`'s pref
   and the Unity-internal reflection on the first Unity 7 Editor.
3. **Locale:** decide one invariant culture at start (`CultureInfo.DefaultThreadCurrentCulture`), or make every report and
   bench parser take a comma (the author's card); without one, CoreCLR reports read differently on a non-English Mac.
4. **Stripping:** a `link.xml` keeping URP's debug display types, or stripping Disabled for CoreCLR; re-test at Low.
5. **Baselines:** every evaluation and fps record is Mono's; on the switch re-take Quick/Full ranges and fps pairs
   on CoreCLR and compare only within one runtime. The Rusher/Macro difference above is worth a look first (floats,
   or a tie in a sort with equal keys: `GameWorld.cs:414,424,1142`, `GameWorld.Mech.cs:384`, `ByDistance`,
   `Commander.ReconFire.cs:60`).
6. **Builds:** `BuildMac.Build` hardcodes Mono/IL2CPP: give it the CoreCLR backend and stripping when Unity 7 arrives;
   check `Harden`'s entitlements (`allow-jit`) on a CoreCLR release app. Windows the same (CoreCLR module per platform).

### 73. Per-frame garbage in a Mech fight
Seen by the AI audit (2026-12-16, Editor profiler, GC.Alloc call stacks) in a Mech fight, outside its
scope: `GameWorld.CrushBoulders` (`Scripts/World/GameWorld.cs`) about **1.5 KB/frame**, the largest
per-frame allocation now known, and `HUDController.UpdateMechStrip` (`UI/HUDController.cs`) about
**280 B/frame**. The World rule is no managed garbage in per-frame paths. Find each allocation by call
site (`measure-performance`'s profiler section), remove it without changing behaviour (scratch
collections kept, no capturing lambdas, no per-frame strings), and measure again in the same Mech fight.
Check: both at 0 B/frame (or the remainder named with its reason); `MathChecks.Run` 0 mismatches;
a player Quick unchanged. Review with `reviewer` at xhigh (World). Model: Sonnet 5.5 high.
**Done (32ea4ae, 2026-12-16):** the Mech strip 296 -> 0 B/frame; the crush loop itself was
already 0; the ~140 KB per NavMesh rebuild is Unity's package garbage, left, written up as 75.

### 74. Interruptible evaluations that resume
The author (2026-12-16): every evaluation or test we use should be interruptible and resume when we
go on, "maybe not mid game". Done at the game boundary: the AI evaluation (Editor and player) keeps a
per-game journal beside its report and `eval resume` / `player-eval KIND -- --resume RUN_DIR` /
Evaluate AI ▸ Resume goes on at the first unplayed game (refused once the code changed); `league.py`
and `doctrine_search.py` already resumed; benchmarks, galleries, bursts and trials are one match and
restart. Details: `Scripts/Game/CLAUDE.md`, Evaluation runner.

### 75. Garbage that 73's capture found (larger than 73's two)
From 73's GC.Alloc capture of an AI-vs-AI Mech fight (Editor, 1x, both Mechs landed, 2026-12-16), none of it fixed there:
`NavIslands.Build` about **2.9 KB/frame** (a rebuild every ~1-2 s: `NavMesh.CalculateTriangulation`'s arrays plus its own
lists and a `Stopwatch.StartNew`; keep scratch lists, and the triangulation arrays are Unity's);
the **NavMesh rebuild's source list** about 140 KB a rebuild (`NavMeshSurface.CollectSources`, package code: the
modifier volumes' list grows by doubling), at most one rebuild per 1.5 s while a Mech fells trees or rocks, 1.5-2 KB/frame
averaged: a fix is an own source collector into kept lists, **checked element by element against
`SurfaceSources.Invoke`** (shape, transform, size, area, component) at several moments after crushes and fells, 0 mismatches,
and the same triangulation after a rebuild (the evaluations need the same mesh); `MechBannerCloth.Tick`'s once-a-second
`Cloth.vertices` read, 320-790 B/frame (documented in `View/CLAUDE.md`; a reused buffer needs an API that takes one);
`InfluenceComputeBackend.get_Name` allocates a string on every `Commander.Think`. Method as 73's (`measure-performance`,
profiler section); World rules: no managed garbage in per-frame paths. Review with `reviewer` at xhigh (World, AI).
**Done (7427917, 2026-12-17):** `NavIslands.Build` 856 -> 373 KB a build; the rebuild's source
list kept (own collector, 0 mismatches in 49 rebuilds; the residual per rebuild unmeasured, the
reviewer's few KB to 30 KB); counters reset per match (3ddcc02b8a, 2026-12-17); the banner cloth
~397 B/frame left (no buffer API in `Cloth`); the Name cached. Open: the rebuild residual, the cloth.

### 76. Audio re-check with the sound-judge skill
The author (2026-12-16): go back over the audio with the new `sound-judge` skill (backlog 67, a82df9b),
broader than audit 1 judged it (loudness, centroid, the under-120 Hz share). Every effect, foley, loop
and music track in `Assets/StarForge/Audio`: is it the sound its name and use say (CLAP + pictures +
features), is every loop seamless, does the calm pool feel calm, is each UI cue heard. Then check each
unverified finding of [audio audit 1](audio-audit-1.md) (items 60-65) with it and mark it confirmed,
changed or wrong in those items. Already found by 67: `music_tension_1` is not seamless (~20 dB step at
the wrap; item 62), `engine_hover`'s beat slips ~16 ms at the wrap. Report only: fixes go to 60-65.
Check: a table per clip (verdict, method, confidence); the audit findings re-marked. No Editor.
Model: Sonnet 5.5 high.
**Done (6c448b9920, 2026-12-16):** 122 clips judged, [report](audio-recheck-76.md); audit 1
re-marked in 60-65 (the UI spread claim wrong; tension_1/2 and combat_3 not seamless; build_0 and a
bird-laden bell_vespers).

### 77. Statics marked for CoreCLR (Unity 7 step 1)
The author's card (2026-12-16, after 72): step 1 of [72's Unity 7 plan](#72-unity-7-readiness-coreclr) as its own item, done on 6.7.
**Done (3d12a7f, 2026-12-20):** every type with mutable statics carries `[NoAutoStaticsCleanup]` or `[AutoStaticsCleanup]`
(7 the latter); `Assets/csc.rsp`, which hid UAL0010/UAL0013, is gone; the auditor's UAL count is 0. The rule for new code is in
CLAUDE.md; 72's records are in docs/measurements.md › Game: CoreCLR eval player.
Model: Opus 5.5 high.

### 80. A mechanical check of the AI invariants
The author's card (2026-12-19, after a language-server re-check found nothing checks them): the AI invariants of `CLAUDE.md`
are kept today only by the `reviewer`. The rules (details: `Scripts/AI/CLAUDE.md`): outside `MechBrain` (exempt by design) the
AI sees enemy units only through `GameWorld.Sees` and ground only through `Visible`/`VisibleCell`, and gives every order through
the public `GameWorld.Cmd*` the mouse uses, paid from `ActionBudget`. Build a check that fails on a new break. Likely routes: a
Roslyn analyzer built with the Editor's bundled .NET SDK and passed by `Tools/offline_compile.py` (then every staged queue submit
and `--tree HEAD` runs it), or a syntax-level script if that catches the same; the session picks by what each finds on the
current tree. First list what the current tree already does that the check would flag: each is a real leak (its own fix or
item, on the author's card) or an allowed case written into the check with its reason. Controls: a planted break in a staged
copy fails; the current tree passes once its cases are listed. Game code does not change in this item.
**Done 2026-12-20:** a Roslyn analyzer (`Tools/ai_invariants/AiInvariants.cs`, rules SFAI1-4) run by `Tools/offline_compile.py` on
Assembly-CSharp, with its table `ai_invariants.txt` (each `GameWorld` member the AI reads, classed free / own team / unit source;
exemptions; allowed sites with reasons). It fails only in files the compile checks (staged ones, `--tree`); in a peer's file it
warns. Sorted on the tree (scout, then the author's card 2026-12-20): 0 unpaid orders, 0 writes but two trial counters, every
enemy loop filtered by `Sees`; 3 known leaks (fogged ore: `MapMinedOut`, `ExpansionSite`, `ExploredOre`) kept as `allow` lines, their
fix an item of its own; minor and legacy-guild ore reads allowed; `ScriptedOpponent` exempt (the evaluation's stand-in player). Not covered: data
flow beyond a loop (a unit kept in a field and read later), events, helper methods, one payment before several orders (the reviewer's
findings fixed, its probes now controls; `Tools/ai_invariants/controls.py`: 29 of 29 controls hold). Prerequisite for 81.
Model: Opus 5.5 high.

### 81. The Commander reads ore only as it last saw it
From notes (2026-12-20, the author's card on item 80's findings): `MapMinedOut` "Known leak + new item"; the explored-ore reads
"Leak, same new item"; the minor and legacy-guild reads "Allowed, minor/legacy".
The Commander reads live ore the player could not: `MapMinedOut` asks every outcrop on the map for `oreLeft`, fog or not (it feeds
`EconomyDead`, the Digger reserve and steps 4/4b, so it knows the map is mined out before any of its men saw it), and
`ExpansionSite`/`ExploredOre` read live `oreLeft` on ground explored once (`w.Explored`) but not in sight now. A player sees an
outcrop as last seen. The fix: its picture keeps each outcrop's amount as last seen (refreshed while `Visible`), and those three read
that. Out of scope (allowed by the same card): `!dying` position reads in `SendExplorer`/`RunScouts`/`Sweep`, and `SafeOreNear` and
step 6 under `LegacyGuild`. Area notes: AI (Perception, Diggers and their Mech). Checks: remove the three `LEAK (backlog 81)` lines
from `Tools/ai_invariants/ai_invariants.txt` and the staged submit passes the check; `BugTrials.DryExpand`, `MinedOutStall`,
`LongMatchThinStallMap` to the AI notes' targets; a Quick at baseline. After 80.
Model: Opus 5.5 xhigh (AI/Perception), reviewer xhigh.

### 82. Fix backlog issues: drift, stale prompts, contradictions and linter gaps
Created by: **Gemini Helium** (2026-12-21). Marked **priority** by the author's request.
From audit: [backlog-audit-gemini-helium-1.md](backlog-audit-gemini-helium-1.md) (read-only audit of `docs/backlog.md`,
`docs/backlog-prompts.md`, `Tools/backlog.py`, and repo state at `2ff0d54`).
What is wrong (summary; full file:line evidence in the report):
- **Status / text drift:** item 80 is `in progress` in the index and `RUNNING` in `SESSION_TABLE.md`, while its section text says `**Done 2026-12-20:**` (coordinate with session 80's uncommitted hunks before editing 80/81).
- **Contradictions & stale `Priorities`:** line 1390 says `46 into 45` (and prompts still bundle `45+46`) vs line 1391 keeping `11` and `46` separate (2026-12-19 card); parked items `33, 34, 37` omit `parked` in their index cells; finished/merged items linger in `Priority`, `Order of work` (`28, 29`), `Dependencies` (`28, 29, 30, 13, 41`), `Never in parallel` (`14c`, cut to `b`), `Merges` (`29`), and `Added after the audit` (`51, 52`); `31`'s index cell is 182 chars and still says `after 79` (`done`).
- **False blocker & stale `31b` prompt:** `backlog.py deps` marks all of item `31` blocked by `9` and `32` because `prompts.md:464` (`31c`) says `Act II needs 9, Act III needs 32`; `31b`'s prompt still treats `28` and `29` as unbuilt.
- **Prompt hygiene (`docs/backlog-prompts.md`):** `43b` (line 819) says `Read ... docs/backlog.md (whole)` (violates `backlog` skill); 56 prompts say `Read CLAUDE.md` and omit `touches:`; 54 prompts duplicate `First:` / `First step:` and contain literal `\'`; stale `the PM` / `START and DONE` lines remain (`24, 42, 43a, 43b, 44`, plus doc headers); finished items `54, 28, 77, 79` still have full prompts; `Session map` still lists finished/dropped `28, 49, 54, 77, 79`, and row `81` puts `80` in `Heavy run`.
- **Model drift & done-item cleanup:** item `51` still says `Fable or Opus max` without `(was Fable)`; `81` differs across index / session map / prompt header; `28` names deleted worktree `.claude/worktrees/player-unit-switching-tps-fps-322d51`; `77` still reads like an open todo naming deleted `Assets/csc.rsp`; `48`'s title differs slightly between index and section.
- **`Tools/backlog.py lint` blind spots:** add checks for finished items in `Session map`, `Fable` without `(was Fable)`, prompt hygiene (`Read CLAUDE.md`, `backlog.md (whole`, duplicate `First:`, `\'`, stale `the PM`/`START and DONE`), `**Done**` text vs non-done index status, invalid `Heavy run` values, and stage-scoped `needs` bleeding onto parent items (`31c` → `31`).
Out of scope without an author card (per `backlog` skill section 7): dropping, merging, splitting, re-scoping, re-ordering priorities, or changing existing model rows (except mechanical `(was Fable)` / formatting alignment confirmed by the author). Do **not** overwrite uncommitted changes from session 80/81.
Checks: `python3 Tools/backlog.py lint` reports **0 errors, 0 warnings**; `python3 Tools/backlog.py deps` no longer shows `31` blocked by `9`/`32`; re-run scan confirms 0 `\'`, 0 duplicate `First:`/`First step:`, 0 `backlog.md (whole`, 0 stale finished rows in `Session map`; if `Tools/backlog.py` changes, run `show`, `deps`, `parallel`, and `lint` on the tree as smoke checks.
Model: Sonnet 5.5 medium (mechanical docs/linter gardening; any policy decision goes to an author card).
100 (2026-12-22) builds on this item's linter and prompt fixes: this comes before 100, never beside 100.

### 83. Harden `Tools/fps_batch.py` (dry-run mutations, atomic writes, player teardown, probes, `--selftest`)
Created by: **Gemini Helium** (2026-12-21). Marked **priority** by the author's request.
From audit: [fps-batch-audit-gemini-helium-1.md](fps-batch-audit-gemini-helium-1.md) (baseline commit `710343a`, restored by revert `ee6295b` of premature commit `6df2859`; `Builds/fps_batch_2026-12/` is still empty, so this runs before the next away-window fps batch).
What is wrong (summary; full line numbers and proposed changes in the report):
- **`--dry-run` mutates disk (`lines 169–185`):** creates missing `--dir`, moves `journal.json` on build change, and calls `void_pair()` before checking `if a.dry_run: return 0`.
- **Non-atomic writes & unclosed handles (`lines 121, 123, 147, 172, 186, 210, 216`):** `json.dump(..., open(..., "w"))` risks corrupting `journal.json` mid-write; `--fake` double-writes `.meta.json`.
- **Player teardown & crash handling (`lines 126–148`):** `p.wait()` has no timeout; `KeyboardInterrupt`/exception orphans the player; `p.returncode` is unchecked/unrecorded; `open -a` has no timeout.
- **Archive/void collisions (`lines 151–156, 175`):** build-switch archiving can overwrite `journal.<old_bid>.json`; repeated voids within the same second can clobber files in `void/`.
- **Brittle macOS probes (`lines 58, 61–62, 116–118`):** `sh()` has no timeout or error guard; `load1()` crashes on empty/malformed output; `locked` substring-matches JSON instead of parsing console users like `Tools/preflight.py`, and `locked`/`batt` are not sampled at run end.
- **Minor polish & missing tests (`lines 100–105, 186, 190`):** missing DLL raises raw `FileNotFoundError`; missing `.git/sf_queue/` crashes lock open; `--fake` spawns `caffeinate`; no `--selftest`.
Non-changes: do **not** alter `CPU_OK`, the `1.5` `load1` threshold, or start tainting on locked screens without an author card. (Three unrelated minor findings noted in the report — `README.md` Unity version, `AIEvalRunner.Journal.cs` `File.Replace`, `MenuData.cs` sanitization — are out of scope here.)
Checks: `python3 -m py_compile Tools/fps_batch.py`; `python3 Tools/fps_batch.py --selftest` (exit 0, stubbing `quiet_reason`/`front_name` so it makes no live host calls); `python3 Tools/fps_batch.py --dry-run` (exit 0, `Builds/fps_batch_2026-12/` untouched).
Model: Sonnet 5.5 medium (single standalone Python script in `Tools/`, no Editor).

### 84. Remove 4 unused stdlib imports in `Tools/*.py`
Done by: **Gemini** (2026-12-21) — **needs review**.
**Done (2026-12-21):** Removed 4 genuinely unused standard-library imports (verified with AST scan and `grep`):
- `Tools/check_licences.py`: removed `import json`
- `Tools/make_flame_sheet.py`: removed `import math`
- `Tools/plan_compare.py`: removed `glob` from `import re, sys, os, glob, collections`
- `Tools/plan_replay.py`: removed `csv` from `import argparse, csv, glob, math, os, random, re, sys`
Checks: `python3 -m py_compile Tools/check_licences.py Tools/make_flame_sheet.py Tools/plan_compare.py Tools/plan_replay.py` passed (exit 0). Needs review.
Model: Sonnet 5.5 medium (mechanical single-line edits in `Tools/`, no Editor).

### 100. Backlog skill: dependencies in the prompt, list upkeep, research first
From notes (2026-12-22): "! Backlog skill: [prompt level] dependency, lis[t] maintenance, research first".
The skill has item-to-item relations and a gardening section already. New: (a) **dependencies at prompt level** (the author's
card, 2026-12-22): every prompt names in its own block what it needs done first, what it must not run beside and what waits for
it, by stage (a, b, c), and `Tools/backlog.py` reads them per stage and warns when a prompt and its item disagree; (b) **list
maintenance** as a habit: when a garden pass is due and what each session tidies as it closes an item; (c) **research first**: a
new item starts by looking at the game, the backlog and, where it helps, outside sources, and records what was found before a
prompt is written; prompts for unclear items open with that step.
Read as three rules for the skill; if "research first" meant an order for something else, his word wins.
Check: `backlog.py lint` 0 errors and 0 warnings on the tree, a planted disagreement between a prompt and its item is reported,
31b no longer blocked by what only 31c needs. After 82 (same files and the same stage bug). Never beside 82.
Model: Sonnet 5.5 · high.

## Audits and research

### 42. Full project audit
From notes: "full audit 5.5".
A full read-only audit with Opus 5.5: code, AI invariants, rules against the README, area
notes against the code, licences, dead code. Findings become backlog items or fixes. (An
audit ran 2026-12-08 in "Game audit and improvement proposals": start from its findings.)
Model: Opus 5.5 ultracode (read-only, its parts in parallel), only what changed since the 2026-12-08 audit (audit 2026-12-09: redo after 41).
Also read [project-audit-gemini-1.md](project-audit-gemini-1.md) (2026-12-15, checked): its verdict table lists what holds; the layer leaks it found (World using View and Game, `GameBootstrap` reading `UI.MenuController`) were left for this audit.

### 43. Study ~50 RTS reviews, audit the game against them
From notes: "look at about 50 RTS reviews and audit".
Read about fifty reviews of RTS games (players' and critics'), list what players praise and
hate, and audit Quenchstone against that list. Output: a report and new backlog items.
Model: Sonnet 5.5 medium for the reads, Opus 5.5 high for the synthesis (audit 2026-12-09: fifty web reads do not need Opus).

### 44. GDPR and EU cookie law check
From notes: "check GDPR and the e-cookie law".
Check what the game and its pages store or send (saves, AI memory of the player, any web page
or store page) against the GDPR and the ePrivacy (cookie) rules; write what applies and fix gaps.
Model: Sonnet 5.5 high (audit 2026-12-09: small if the game sends nothing over the network (unverified)).
Its result goes into the final review: comes before 99.

## Release and process

### 45. A normal game, not an experiment
From notes: "not experimental" (the author, 2026-12-08: "the project is not an experiment
anymore, but a normal game").
Put it on a product footing: version numbers and a changelog, a release build without the `-sf`
test flags, a downloadable build, a store page from `docs/store-draft.md`, and README / repo
description wording that presents a game, not a tech demo.
Unity 6.7 (2026-12-15): **engine diagnostics** (crash and error data sent to Unity for a project
linked to Unity Cloud: this one is, `cloudProjectId` in `ProjectSettings.asset`, and
`UnityConnectSettings` has it on) moved to each build profile in 6.7; decide with the author whether a
release player sends it, and check what `BuildMac` (plain `BuildPipeline.BuildPlayer`, no profile)
actually ships. 6.7 also adds a Steam build profile, if a Steam release is ever wanted.
**46 comes after this item.**
Model: Opus 5.5 high.
Added 2026-12-22: 97 (licence), 98 (signed installers) and 99 (final legal review) come before the public page goes up.

### 46. Guerrilla marketing plan
From notes: "guerrilla marketing".
A low-cost plan to make the game known: where to post (devlogs, communities, short clips),
what to show, a calendar. Nothing is posted without the author's OK.
Model: Opus 5.5 medium (audit 2026-12-09: pure writing; depends on 45).
Added 2026-12-22: 97 (licence) comes before this item, and nothing is published before 99.

### 47. Project-manager session and backlog workflow
From notes: "agile-ish / WIP 2. No orchestrator. PM session: other sessions message it twice,
at start and end. It replies first with details on other sessions, advises what to pick up next,
maintains the backlog. Fable design backlog. No need to split things too finely."
A PM session replaces the orchestrator: work in progress capped at two sessions; each session
messages the PM when it starts and when it ends; the PM answers with what the others are doing,
suggests the next item from this file and keeps it current; items stay coarse. Also a design
backlog (the note names Fable). This file is its first piece.
Delivered 2026-12-09: the `pm-session` skill (pick, hand out, status, START/DONE reports, the
prompt the author pastes). Work in progress is 3 sessions, not 2 (the author's prompt of
2026-12-09); the orchestrator, while it runs, is the PM. The design backlog is the "design first"
items in the Model column (an Opus 5.5 max session, was Fable, ending in a card), not a separate file.
Model: Opus 5.5 high.

---

### 97. A licence that lets only us sell it
From notes (2026-12-22): "a linem commercalra jó lehet. meg open source"; "cencek ninc commercial felhaszanalqs mehet". **The author's
card (2026-12-22): both**: our own licence keeps the source public but forbids others commercial use, while he may sell the game;
and third-party assets under non-commercial licences become usable.
**The two pull against each other, so the first step is a card:** an NC asset may not ship in a game that is sold, not even by
him. Ways out: NC assets only while the game is free, with a list to replace before a sale; NC only in what never ships
(references, trials); or no NC after all. **Until that card the rule stays as CLAUDE.md has it (CC0 and CC-BY only).**
Study: a non-commercial source licence (PolyForm Noncommercial and the like), or a copyleft licence plus a commercial one of his
own (which stays open source: a non-commercial licence by definition does not); separate terms for code and for art; what
people who contributed or forked hold; the third-party terms beside it. What is already published under MIT stays MIT for those
who have it. Not legal advice: what stays doubtful goes to 99.
Build after his card: `LICENSE`, README, `THIRD-PARTY.md`, CLAUDE.md's licence section and `Tools/check_licences.py` in one change.
Check: `check_licences.py` passes under the new rule and fails on a planted asset that breaks it; a grep finds no stale "MIT".
Comes before 45, 46, 98 and 99.
Model: Opus 5.5 · high.

### 98. Signed downloads and installers, macOS and Windows
From notes (2026-12-22): "Verified binary for both os"; "[Windows] mac installerek. Verified. Binarik is verified (?)".
A download that both systems open without a warning. Today the macOS app is signed ad hoc and not notarised, and Windows has no
build yet (docs/building.md, `BuildMac.Harden`; SHA-256 sums are written). macOS: a Developer ID signature, notarisation and a
stapled `.dmg`. Windows: an installer and an Authenticode signature on it and on the exe, the MSVC DLLs beside it (40).
**Both need paid accounts, so the first step is a card** with the current prices and the choices (Apple's programme, a Windows
certificate or signing service, or a store that signs), read from the vendors' pages. He makes the accounts and keeps the keys:
no session ever asks for one, and none goes into the repo. A signature lessens SmartScreen's warning, it may not end it at once.
Check: on macOS `spctl --assess` accepts the downloaded, quarantined app and `stapler validate` passes; on his Windows PC
`signtool verify /pa` passes, and install, start and uninstall work. Needs 40 and 97. Comes before 99 and before 45's public page.
Model: Opus 5.5 · high.

### 99. Final licence and legal review before release
From notes (2026-12-22): "Release vegso elott egy alapos licence es jogi check meg, reviewa" (before the final release, one more thorough
licence and legal check, reviewed).
The last gate: everything that ships, read against its source page and terms: assets, fonts, packages, Unity's terms, generated
pictures, voices and sounds (each tool's terms on output), the name Quenchstone (a trademark search), the store page's claims,
the privacy result of 44, and the licence of 97 as shipped, credits in the game included. Checked on the built player, not only
the tree. A second, independent reading by `reviewer`. It is a careful check, not a lawyer's opinion: the report lists what a
lawyer should see.
Check: `check_licences.py` online passes; every file in the build traced to a register line; each finding fixed or on a card.
Needs 44, 97 and 98. The last gate before anything is published, the public page of 45 included; 46 follows it.
Model: Opus 5.5 · xhigh.

## Not listed: already in the game

Notes from 2026-12-08 that the game already covers (where to look). Reopen as a new item if the
note meant something more.

| Note (paraphrased) | Already there |
|---|---|
| Flamethrower, bazookas, a plane that cannot hover | Scorcher, Rocketeer, Swift (docs/gameplay.md › Units) |
| Helicopter | The Kestrel gunship hovers and flies over everything (a rotor model would be a new item) |
| Heavy machine gunner | Gunner (docs/gameplay.md › Units) |
| Biolab with swarmers, spitters, big beasts | Biolab: Skitter, Spitter, Razorwing, Gorehorn |
| A Mech Foundry: cheap, upgradeable, own AI, sees the map, gives tips | Mech Bay, its upgrades, MechBrain, the comms suggestions (docs/mechs.md) |
| Mech active after 2 min / Mech in 7 minutes | 7 minutes since 2026-11-04 (the later note won) |
| Mech can recommend, the AI may not follow | Mech advice to its Commander, heeded or ignored (evaluation line) |
| Mech morale speech; morale; low morale runs; Mech punishes deserters | Morale and desertion, the Mech's verdict and hunt (docs/gameplay.md › Units, Morale) |
| Too many petitions block; partial compliance | Petition rest and closed ears; "his own way" (AI notes, the petition) |
| Nerf the Mech / Mech still a bit weak | Dropped by the author 2026-12-08 (balance stays as measured) |
| Cheat better hidden and announced; no win, no AI record with it | CHEAT MODE, the reckoning, memory not folded (docs/gameplay.md › Controls) |
| Cape on second-level infantry, 81% each level-up | Capes (docs/gameplay.md › Units, Veterancy) |
| Menu, a nice menu | Menus with key art, portraits, intro clip (docs/gameplay.md › Menus) |
| FPS-style combat: side arms, flare, smoke, grenades, crouch, crawl; knife, pistol | Tactical combat (docs/gameplay.md › Tactical combat) |
| Randomness, veterans judge better, veteran leads the squad | "Nobody is perfect" (docs/gameplay.md › Tactical combat) |
| Lying soldiers less visible | Sight rules (docs/gameplay.md › Tactical combat) |
| Diggers take no orders; building is requested | The guild (docs/gameplay.md › Units) |
| Ore scattered, usable as cover, shot apart reluctantly | Ore as cover round (2026-11-25) |
| Celebrants don't go to wounded Scorchers; lampwardens out of the biggest fights | Celebrant rules (World notes); the rest is item 22 |
| Not only blue and red | Four wings: Blue, Red, Green, Yellow |
| UX: camera hotkeys, unit hotkeys, selection | RTS UX round (docs/gameplay.md › Controls) |
| Digger shortcut F | `F1` next idle Digger (`Shift`+`F1` all) |
| Hide debug stats | AI internals gated on `debugAI`; frame-rate readout is a setting |
| Tree falls from a rocket? | Blasts fell trees by chance (World notes, Felling) |
| No flag needed at the base, the Mech's flag is enough | Foundries carry no banner; the standard is on the Mech (View notes) |
| Aircraft strange when changing height | Eased flight height (2026-11-25) |
| Language: the Vulgar and an old spoken language | The Vulgar and the Old Language (`docs/lore/old-language.md`; built on old English roots, not Latin/Icelandic/Greek/Hungarian; changing that is a lore change) |
| Women priests, male knights | Celebrants and the Mothers; the knights (lore) |
| Definition of done includes testing | `CLAUDE.md`, Definition of done |
| Flying projectiles | Dropped by the author 2026-12-08 |
| Readability of the battlefield | Hold-to-show tactical view (`) and far-zoom markers (2376657; docs/gameplay.md) |
| Saves that cannot be edited by hand | Save seal on the Season, service record and AI memory (4708f64; SECURITY.md) |
| Lampwardens with several faces (2026-12-22) | Four rigged figures, faces and builds by figure, height 0.94-1.05 (`View/FXDirector.Celebrants.cs`, since 2026-11-25); say so if more are wanted |
| Save Gemini's audio audit and its findings (2026-12-22) | `docs/audio-audit-1.md` (items 60-65); the later reports are `docs/backlog-audit-gemini-helium-1.md` (82) and `docs/fps-batch-audit-gemini-helium-1.md` (83) |
| "Lehet nem kell ennti szoveg" (2026-12-22, his exact line: maybe not so much text) | Dropped by the author the same day: he no longer knows what it meant |

## Priorities, dependencies and merges (audit 2026-12-09)

Result of a read-only audit of this file (model and effort changes are applied above; the full
report with file lists is in `Art/Source/staged/backlog_audit_2026-12-09.md`, not tracked).

The author's priorities of 2026-12-15 (68, then 69-72) are all done or dropped.

**Order of work (top 12, a guess at the author's taste for ranks 9-11):** 31 phase 1 with 11; 32 (scout sweep first); 9 (card, then build); the campaign slice; 8; 25 with 26; 27; 45. Later: 21, 40 cross-build, 2, 3, 4, then 5, 6; 7, 12, 22 as one morale round; 10 with 9; 23, 34; 15, 17, 24; 36, 39, 43, 44, 46.

**Dependencies:** 4 before 5; 31 phase 1 before the
slice; 9 before 10 and campaign Act II; 32 before 33 and Act III; 45 before 46.

**Never in parallel (same files):** two items on `AI/Commander.cs` (2, 3, 4, 8, 11, 23, 34, 32);
two roster items (2, 3, 4, 8, 10, 34: one roster session, one Build 2-4); 24 with 32; 25 with 26
unless one session; the `FXDirector` set (15, 17) one at a time.
A change to the seed-1000 map (24, 27, 32) invalidates fps and evaluation baselines: re-take
them once after all three.

**Merges and drops:** 30 is merged into 31 (campaign phase 2) and 29 is done (through 79); 11 is built in 31 phase 1's session as a `MatchRules`
switch (still shown on the setup screen); 13 into 8; 16 into 20; 10 into 9's round;
14 is cut to part (b); 42 is a delta audit after 41; **the garden card of 2026-12-19 merged 13 into 8 and 30 into 31 and kept 11 and 46 separate (do not ask again)**; 33, 34 and 37 are parked (33 as a
feasibility note until 32 is done).

**Author's answers by card, 2026-12-09** (the design cards are settled; build the item to these):

- **4 Engineer:** takes orders (right-click a unit or structure to repair it); the AI must use the same orders. Note: the guild Diggers take none, so this is a deliberate difference.
- **5 Field works:** cover first (sandbags, trenches); bridges and ramps after.
- **6 Hover units:** the hover units **and the Mech** may cross deep water (opens base-connectivity and NavIslands cases: check them).
- **9 Mech mode:** the player's Mech inside a full match, won by the normal rule (not a duel, not waves).
- **11 Matches without Mechs:** what counters Ironclads without a bay is decided later (with 8 and the campaign setup screen).
- **14b Smoke:** the Mech spots for its side through smoke (feeds `Sees`).
- **17 Dogfights:** rules too, not look only (needs a Full evaluation and AI changes).
- **23 Walls:** walls with gates; the AI builds only where lanes stay open.
- **22b Wounded Scorchers:** other infantry sometimes carry a wounded Scorcher, but far less than they carry other infantry; lampwardens (celebrants) never; fellow Scorchers do. The reason is dislike, not fear of fire (lore: the flame-troops are called lamplighters, "not kindly": `docs/lore/starforge-lore.md`, the flame-troops line). Build 22a (celebrant steadies soldiers) and 22b to this.
- **33 Multiplayer:** a feasibility note only, after 32; no build.
- **37 Own music:** parked until the author has time to listen.
- **34 Research:** parked.
- **40 Windows:** the author has a Windows PC to test on; cross-build here, give him the test steps.
- **45 A normal game:** an itch.io page, version 0.x.
- **46 Marketing plan:** after 45.

**Still needs the author's card:** none of the audited items.

**Added after the audit (2026-12-09):** 51 and 52, both done.

**Added 2026-12-15:** 60-65 from [audio audit 1](audio-audit-1.md) (unverified Gemini findings:
verify before acting). One at a time on `View/AudioDirector.cs` (60, 61, 63, 64, 65; 62 is assets
and `Tools/make_audio.py`, free beside them except 61). 62 takes its new tracks through 36; 64 and
65 overlap 56; 63 comes before 55's voices reach the game.
66 added 2026-12-15 from the checked [project audit](project-audit-gemini-1.md); its other true findings were already covered (32, 40, 45, 49) or decided.
67 added 2026-12-15 (the author): a way for Claude to judge sounds; do it before 55's voice lines and items 60-65 where they judge new or changed sounds.
68 added 2026-12-15 (the author's card): faster evaluations without changing them; touches `Tools/queue.py`, `Tools/editor.sh`, `Tools/player_eval.py` and the skills, free beside game-code items.
69-72 added 2026-12-15 from the Unity 6.7 upgrade (the author asked for its changes done and the rest here): 69 first (after the graphics session's 6.7 commit), its baselines before 70's A/Bs; 70 and 71 both change the renderer (`Editor/RenderSetup.cs`, the volume profiles), so never at once; 72 is read-only until its player A/B and free beside the others.
73 added 2026-12-16 (the author's card): two per-frame allocations the AI audit saw in a Mech fight.
74 added 2026-12-16 (the author's request): evaluations that stop and resume at a whole game.
75 added 2026-12-16 from 73's capture: the larger garbage 73 left (NavIslands.Build, the NavMesh rebuild's source list, the banner cloth, one Commander string); free beside others, World/AI files, so not beside another World/AI editor.
76 added 2026-12-16 (the author): a broader audio re-check with the sound-judge skill; feeds 60-65.
77 added 2026-12-16 (the author's card after 72): step 1 of the Unity 7 plan, the statics' cleanup marks, on 6.7.
80 added 2026-12-19 (the author's card): a mechanical check of the AI invariants; Tools only, reads `Scripts/AI`, free beside game-code items.
81 added 2026-12-20 (the author's card on 80's findings): the Commander's fogged ore reads; after 80; touches `Scripts/AI` (Commander, Perception).
82 added 2026-12-21 (Gemini Helium, **priority**): backlog audit findings in [backlog-audit-gemini-helium-1.md](backlog-audit-gemini-helium-1.md); docs/backlog* and optionally `Tools/backlog.py` only, free beside game-code items (do not overwrite 80/81's uncommitted hunks in those files).
83 added 2026-12-21 (Gemini Helium, **priority**): `Tools/fps_batch.py` audit findings in [fps-batch-audit-gemini-helium-1.md](fps-batch-audit-gemini-helium-1.md); single Tools script only, free beside game-code items and 71/80/82.
84 added 2026-12-21 (Gemini, done — needs review): removed 4 unused stdlib imports in `Tools/check_licences.py`, `Tools/make_flame_sheet.py`, `Tools/plan_compare.py`, and `Tools/plan_replay.py`; `py_compile` passed.
85-100 added 2026-12-22 (the author's notes and his cards of that day); the same notes also extend 4, 10, 21, 23, 55 and 65.
Order among them: 97 before 98 before 99, all before 45's page goes public; 82 before 100; 31 phase 1 before 96's build.
Never in parallel: 85, 86 and 88 are `AI/Commander.cs` or combat items (one at a time with 2, 3, 4, 8, 11, 23, 32); 89 with 9, 11, 12, 14 (`AI/MechBrain.cs`); 85 and 87's build with the `FXDirector` set (15, 17); 93 with 95 (Build steps 1-2).
Models, 2026-12-19 (the author's cards): he has no Fable access yet, so every design stage (5, 9, 23, 32, 33, 34) runs on Opus 5.5 · max; 32 and 34 "Opus max only".
