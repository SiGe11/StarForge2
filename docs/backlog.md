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
  the work (re-set for 5.6 on 2026-12-22, the author's card): Sonnet 5.6 medium for mechanical work
  that changes no game code; Opus 5.6 medium for look, UI, audio code, tools and docs;
  Opus 5.6 high for World rules, AI, Perception, NavMesh, balance, audits and campaign levels; xhigh for
  design stages and 32's builds 1, 3 and 4; max only for 32's and 34's design. The column's last part is **ultracode**
  (`/effort ultracode`: xhigh plus automatic parallel subagents, very costly): `no` on every live row,
  since a read-only sweep runs at its row's effort with `scout` subagents. Choosing or raising a row:
  the `backlog` skill, section 4.
- **Reading, adding, prompts, dependencies, gardening:** the `backlog` skill
  (`.claude/skills/backlog/`). This file and backlog-prompts.md are past a plain Read:
  `python3 Tools/backlog.py show N | find WORDS | next | deps | parallel N M | lint` prints what a
  task needs. Write relations on both items with the words it reads (needs N, comes before N,
  never beside N, may share one ... with N, merged into N). Each live prompt states its item's dependencies on a
  `Relations:` line, by stage; `lint` warns where a prompt and its item disagree (the skill, section 5).
- **Handing items to sessions** (who picks, the session cap, one per file area, the session
  prompt, DONE lines with SHAs): the `pm-session` skill (`.claude/skills/pm-session/`).
  A sample prompt for each session is in [backlog-prompts.md](backlog-prompts.md); the session handing it out
  brings it up to date, and a new item gets its prompt there in the same change.
- A CC-BY or CC-BY-NC asset is credited by author, title, source URL, licence and any change we made, in `THIRD-PARTY.md`, the README
  and the in-game credits; the first one also needs `LICENSES/CC-BY-4.0.txt` and a row in `THIRD-PARTY.md`'s licence table.
  `Tools/check_licences.py` checks their pages only for OpenGameArt, itch and Freesound sources: extend it for others.
- Every item still goes through the project's rules: licences for anything from outside, lore
  canon (a lore change needs the author's OK), the AI invariants, verification and the
  Definition of done.

## Index

| # | Feature | Area | Status | Model · effort · ultracode |
|---|---|---|---|---|
| 1 | Drones (three kinds) | Units | done (already in the game, per the author 2026-12-08) | Opus 5.5 · high · no |
| 2 | Heavy bomber | Units | open | Opus 5.6 · high · no |
| 3 | Light tank | Units | open | Opus 5.6 · high · no |
| 4 | Engineer: repairs vehicles and structures | Units | open | Opus 5.6 · high · no |
| 5 | Field works: bridges, ramps, cover, trenches | Units / World | open | Opus 5.6 · high (after an Opus 5.6 xhigh design) · no |
| 6 | Hover units cross deep water | Units / World | open | Opus 5.6 · high · no |
| 7 | A Scorcher's fuel can burst when hit | Units | open | Opus 5.6 · high · no |
| 8 | Mech-Hunter Programme needs a Mech Bay and an Armory (13 merged in) | Units | done (7611236, 2026-12-22): not taken, an Armory is enough (the author); 13 tried, no clear gain | Opus 5.6 · high · no |
| 9 | Mech mode: fit your own Mech | Modes | in progress (9a design done 2026-12-23); next: 9b, three builds | Opus 5.6 xhigh (design), Opus 5.6 high (build) · no |
| 10 | Many more Mech parts | Mech | open | Opus 5.6 · high · no |
| 11 | Matches without Mechs | Mech | done (1d266b9, 2026-12-23) | Opus 5.6 · high · no |
| 12 | Deserters answer the Mech | Mech | open | Opus 5.6 · high, reviewer xhigh · no |
| 13 | Mech and opponent weigh enemy Mech-Hunters | AI | merged into 8 (the author's card, 2026-12-19) | - |
| 14 | Smoke: counterplay and less of it | Combat | open | Opus 5.6 · high · no |
| 15 | Visible damage on structures, vehicles, soldiers | Look | done (8021e54, 2026-12-25) | Opus 5.6 · medium · no |
| 16 | Missed rounds mark the ground | Look | done (258751c, 2026-12-09; fps b0d0cab: no cost) | Sonnet 5.5 · medium · no |
| 17 | Better air dogfights | Combat | open | Opus 5.6 · high, reviewer xhigh · no |
| 18 | Fire starts less often, spreads the same | World | done (already in the game, per the author 2026-12-08) | Sonnet 5.5 · medium · no |
| 19 | Burning buildings look better | Look | done (258751c, 2026-12-09; fps b0d0cab: no cost) | Opus 5.5 · high · no |
| 20 | Explosion debris falls with weight | Look | done (258751c, 2026-12-09; fps b0d0cab: no cost) | Sonnet 5.5 · high · no |
| 21 | Field hospital does not block paths | World | done (46e4df4, 2026-12-22): closes no gap, no wall piece | Opus 5.6 · high · no |
| 22 | Celebrants lift morale; comrades shun wounded Scorchers | World | open | Opus 5.6 · high · no |
| 23 | Walls, and an AI that builds in good places | AI / World | open | Opus 5.6 · high (after an Opus 5.6 xhigh layout design) · no |
| 24 | More natural cover and ruins on the map | Map | open | Opus 5.6 · high · no |
| 25 | Better death animations | Look | done (2026f61, 2026-12-23) | Opus 5.6 · medium · no |
| 26 | Layered soldier animation (aim over legs) | Look | done (2026f61, 2026-12-23) | Opus 5.6 · medium · no |
| 27 | Better-looking trees | Look | done (91910c1, 2026-12-23) | Opus 5.6 · medium · no |
| 28 | Third-person cinematic view (beta) | Modes | done (c7d57ac, 2026-12-20, through 79) | Opus 5.5 · high · no |
| 29 | Cutscene: walk a Trooper, drive a Mauler | Modes | done (c7d57ac, 2026-12-20, through 79; the Mauler drives beside, it cannot fire blind) | Opus 5.5 · high · no |
| 30 | Tutorial as the first mission | Modes | merged into 31 (the author's card, 2026-12-19; campaign mission T, phase 2) | - |
| 31 | Campaign (27 levels) | Modes | in progress (4da2c14, 2026-12-23; the author plays the slice; design: [docs/campaign/](campaign/campaign-design.md)) | Opus 5.6 · xhigh (design), high (phase 1 foundations, levels) · no |
| 32 | 2 v 2 and four-player maps, allied Mechs | Modes | in progress (32a done 2026-12-23: [sweep](alliances-sweep.md), [design](alliances-design.md); 32b: builds 1 and 2 of 8 done; left: builds 3-8) | Opus 5.6 · high (sweep, with scouts), max (design), xhigh (builds 1, 3, 4), high (builds 2, 5-8) · no |
| 33 | Multiplayer (several modes) | Modes | partly done: first audit 122d0b5 (2026-12-09); second audit after 32; parked | Opus 5.6 · high (re-check, with scouts), xhigh (verdict), feasibility study only · no |
| 34 | Research: a research house and research points | Rules | in progress (34a done 2026-12-23: [design](research-design.md)); 34b: build 1 of 3 done; left: builds 2 and 3 | Opus 5.6 · max (design), high (builds 1, 2), medium (build 3) · no |
| 35 | The books readable in the game | Content | open | Opus 5.6 · medium · no |
| 36 | More music (third-party) | Audio | open | Sonnet 5.6 · medium · no |
| 37 | Own music: LilyPond score, MuseScore 4 render | Audio | parked (experiment, until the author has time to listen) | Opus 5.6 · medium · no |
| 38 | WASD panning sometimes stops (windowed) | Bug | done (d1863bd, ad7f2e1, 2026-12-09; real Cmd+Tab unproven) | Opus 5.5 · medium · no |
| 39 | More fps without losing quality | Performance | open (ongoing) | Opus 5.6 · high · no |
| 40 | Windows build | Platform | parked (the author, 2026-12-23: among the last things; nothing built yet) | Opus 5.6 · medium · no |
| 41 | Engine and tool upgrades | Maintenance | done (1e1c012, 2026-12-15): on 6000.7.0f1; follow-ups 69-72 | Sonnet 5.5 · medium · no |
| 42 | Full project audit | Audit | open | Opus 5.6 · high, with scouts · no (delta only) |
| 43 | Study ~50 RTS reviews, audit the game against them | Research | open | Sonnet 5.6 · medium reads, Opus 5.6 · high synthesis · no |
| 44 | GDPR and EU cookie law check | Compliance | done (e3f65d1, 2026-12-28; made with Gemini, reviewed in 132) | Opus 5.6 · medium · no |
| 45 | A normal game, not an experiment | Release | done (d62372c, 2026-12-23) | Opus 5.6 · medium · no |
| 46 | Guerrilla marketing plan | Release | open | Opus 5.6 · medium · no |
| 47 | Project-manager session and backlog workflow | Process | done (032a2c1, 2026-12-09) | Opus 5.5 · high · no |
| 48 | Rework tooltips and a learn-to-play system | UI | open | Opus 5.6 · medium · no |
| 49 | Editor queue: a priority line for the orchestrator/PM | Process / Tools | dropped (orchestrator retired 2026-12-20, the author's card) | Opus 5.5 · high · no |
| 50 | Blown-up building chunks fall heavy and hurt | World / Look | done (258751c, 95a4f2e, 2026-12-09; fps pair not run) | Opus 5.5 · high · reviewer xhigh |
| 51 | A doctrine for each wing | Rules / AI | done (8452999 + 1f55d27, 2026-12-16): manner, companies, second wing league passes | Opus max (design card, was Fable), Opus 5.5 · xhigh (build) · no |
| 52 | The opposing staff petitions its own knight | AI / Mech | done (dd29211, 2026-12-09; the Full gate not yet run) | Opus 5.5 · xhigh · reviewer xhigh |
| 53 | The AI's other building rings and home defence's reach | AI | open | Opus 5.6 · high, reviewer xhigh · no |
| 54 | Why one Mech configuration shows up more often than others | Mech / balance | done (39e6a76, 2026-12-20: the armoury weighs each frame by 1/sqrt(gun slots/4); Heavy picks 38-44% -> 29-31%, Light 15-19% -> 24-27%) | Opus 5.5 · high · no |
| 55 | Unit and Mech voices (57 and 58 merged in) | Mech / units / audio | open (all Mech lines + all units, 3+ voice sets each; voices A/B/C chosen, PoC a24ad8a; first step: the ~60 key Mech lines) | Opus 5.6 · medium · no |
| 56 | Ambient sound and effects (Stable Audio Open small) | Audio / Tools | open (2026-12-10; needs the author's Hugging Face token) | Sonnet 5.6 · medium · no |
| 57 | How much to voice: a proposal | Audio / design | merged into 55 | - |
| 58 | Voiced units, two or three voices each | Units / audio | merged into 55 | - |
| 59 | Campaign voices and narration | Campaign / audio | open (waits for campaign text; waits for the game changes) | Opus 5.6 · medium · no |
| 60 | Audio code fixes from audit 1 | Audio / View | open (from [audio audit 1](audio-audit-1.md), re-checked by 76: [report](audio-recheck-76.md); verify what the item marks not re-checked) | Opus 5.6 · medium · no |
| 61 | UI sounds levelled, HUD clicks heard | Audio / UI | open (from [audio audit 1](audio-audit-1.md), re-checked by 76: [report](audio-recheck-76.md); verify what the item marks not re-checked) | Opus 5.6 · medium · no |
| 62 | Music loop seams, levels and the calm pool | Audio | open (from [audio audit 1](audio-audit-1.md), re-checked by 76: [report](audio-recheck-76.md); verify what the item marks not re-checked) | Opus 5.6 · medium · no |
| 63 | A mixer: buses, limiter, ducking, panning, zoom | Audio / View | done (b95fd6f, 2026-12-23) | Opus 5.6 · medium · no |
| 64 | Missing sound cues and creature foley | Audio / View | open (from [audio audit 1](audio-audit-1.md), re-checked by 76: [report](audio-recheck-76.md); verify what the item marks not re-checked) | Opus 5.6 · medium · no |
| 65 | Rain and night ambience | Audio / View | open (from [audio audit 1](audio-audit-1.md), re-checked by 76: [report](audio-recheck-76.md); verify what the item marks not re-checked) | Opus 5.6 · medium · no |
| 66 | CI: a compile check on every push | Process / Tools | open (from [project audit](project-audit-gemini-1.md), checked 2026-12-15; feasibility first) | Opus 5.6 · medium · no |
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
| 81 | The Commander reads ore only as it last saw it (80's leaks) | AI | done (974c41d, 2026-12-22) | Opus 5.6 · high, reviewer xhigh · no |
| 82 | Fix backlog issues: drift, stale prompts, contradictions and linter gaps (created by Gemini Helium) | Maintenance / Process / Tools | done (512a75b, 2026-12-22) | Sonnet 5.5 · medium · no |
| 83 | Harden `Tools/fps_batch.py` (dry-run mutations, atomic writes, player teardown, probes, `--selftest`) | Process / Tools / Performance | done (9db5dad, 2026-12-22) | Sonnet 5.5 · medium · no |
| 84 | Remove 4 unused stdlib imports in `Tools/*.py` | Maintenance / Tools | done (2026-12-21; done by Gemini, needs review) | Sonnet 5.5 · medium · no |
| 85 | Less smoke, unlocked at the Armory, and playable inside it | Combat / AI / UI | open (2026-12-22; design card first) | Opus 5.6 · high, reviewer xhigh · no |
| 86 | Artillery | Units | open (2026-12-22; design card first) | Opus 5.6 · high · no |
| 87 | Physics realism: audit, then the picks | World / View | open (2026-12-22; audit first) | Opus 5.6 · high (audit, a pick that changes a rule), medium (look picks) · no |
| 88 | Squads sometimes do something clever | Combat / AI | open (2026-12-22) | Opus 5.6 · high, reviewer xhigh · no |
| 89 | A disrespected knight may leave the field | Mech / AI | open (2026-12-22) | Opus 5.6 · high, reviewer xhigh · no |
| 90 | Flight spreads: those who run embolden others | World | open (2026-12-22) | Opus 5.6 · high, reviewer xhigh · no |
| 91 | Falling trees hurt | World | open (2026-12-22) | Opus 5.6 · high, reviewer xhigh · no |
| 92 | The lampwarden's rite for the dead | World / Look / Lore | open (2026-12-22) | Opus 5.6 · medium · no |
| 93 | The Mauler's front: the old shape, enhanced | Look / Models | open (2026-12-22) | Opus 5.6 · medium · no |
| 94 | A lore name for "WING ACROSS" | UI / Lore | done (87f39d9, 2026-12-23) | Opus 5.6 · medium · no |
| 95 | Nano Banana 3 compared, a few textures made again | Art / Tools | open (2026-12-22) | Opus 5.6 · medium · no |
| 96 | Prologue on Matins: a walk, a drive, a lumen service | Modes / Campaign | open (2026-12-22; design first; waits for the game changes) | Opus 5.6 xhigh (design), Opus 5.6 medium (build) · no |
| 97 | A licence that lets only us sell it | Release / Legal | done (91ce483, 2026-12-22): always free, never sold; PolyForm NC + CC BY-NC | Opus 5.5 · high · no |
| 98 | Signed downloads and installers, macOS and Windows | Release / Platform | open (2026-12-22; needs paid accounts) | Opus 5.6 · medium · no |
| 99 | Final licence and legal review before release | Release / Legal | open (2026-12-22) | Opus 5.6 · high · no |
| 100 | Backlog skill: dependencies in the prompt, list upkeep, research first | Process / Tools | done (ec35eab, 304b467, 2026-12-22) | Sonnet 5.5 · high · no |
| 101 | Every task starts with research (a skill?) | Process / Tools | done (d10b3b6, 2026-12-22): one CLAUDE.md line, measured by 102 | Opus 5.5 · high · no |
| 102 | Does "look before you make" pay? Re-check after 10 sessions | Process / Tools | open (due: 22 sessions on 2026-12-31) | Sonnet 5.6 · medium · no |
| 103 | Doe, elk and bear in the wildlife | Look | open (2026-12-22, the author's pick; he downloads the models) | Opus 5.6 · medium · no |
| 104 | Own models for the wing units: Pathfinder, Yeoman, Douser, Wain | Units / Look | open (2026-12-22; design first: a card) | Opus 5.6 xhigh (design), Opus 5.6 · medium (build) · no |
| 105 | Guns on a wall: what is left, and two trials that test nothing | World / Tools | done (0bcf63f, 2026-12-23) | Opus 5.6 · high · no |
| 106 | The commit's compile check reads another session's AI rules table | Tools | done (b112940, 2026-12-23) | Opus 5.6 · medium · no |
| 107 | Wildlife and flowers keep the hours of day and night | Look | open (2026-12-23) | Opus 5.6 · medium · no |
| 108 | Santa hats at Christmas | Look | done (a7f4784, 2026-12-23) | Opus 5.6 · medium · no |
| 109 | Fire that burns for real: trees, burnt buildings, men keep out | Look / World | open (2026-12-23) | Opus 5.6 · medium (a, the look), high (b, the rule) · no |
| 110 | Graphics improvement run: audit, then the picks | Look | open (2026-12-23; audit first) | Opus 5.6 · high (audit), medium (picks) · no |
| 111 | UX run: audit, then the picks | UI | open (2026-12-23; audit first) | Opus 5.6 · high (audit), medium (picks) · no |
| 112 | Linux build (Ubuntu at least) | Platform | parked (the author, 2026-12-23: among the last things) | Opus 5.6 · medium · no |
| 113 | Third-person-only effects (ringing ears after a blast) | Audio / View | open (2026-12-23; a card first) | Opus 5.6 · medium · no |
| 114 | Weekly maintenance: tools, backlog, backups, disk, licences | Process / Tools | open (weekly; last run 2026-12-31) | Opus 5.6 · medium · no |
| 115 | An order dropped when the NavMesh is rebuilt | World | done (e11e503, 2026-12-25) | Opus 5.6 · medium · no |
| 116 | Hills stop tower shells | World | open (2026-12-23, the author's card) | Opus 5.6 · high · no |
| 117 | The Mech-Hunter strong enough for today's Mech | Units | open (2026-12-26, the author's card) | Opus 5.6 · high · no |
| 118 | Scorcher and Thumper: weak in battle too? Do Skimmer raids pay? | Units | open (2026-12-26, the author's card) | Opus 5.6 · high · no |
| 119 | A lone deserter falls before he fires back | World | open (2026-12-26, the author's word) | Opus 5.6 · medium · no |
| 120 | The red Skitter hard to tell by night from far out | View | open (2026-12-26, the author's word) | Opus 5.6 · medium · no |
| 121 | A squad's own smoke silences its call for aircraft | World / AI | open (2026-12-26, the author's word) | Opus 5.6 · high · no |
| 122 | A light vehicle shut in by its own parked army | World | open (2026-12-26, the author's word) | Opus 5.6 · high · no |
| 123 | A move order that ends a few metres short in a fight | World | open (2026-12-26, the author's card) | Opus 5.6 · high · no |
| 124 | A thrown soldier's joints stretch for a moment | View | open (2026-12-26, the author's card) | Opus 5.6 · medium · no |
| 125 | No night reading for the Sentinel and the Mech Bay in the recognition test | View / tests | open (2026-12-26, the author's card) | Opus 5.6 · medium · no |
| 126 | Only the lampwarden wears white: soldiers' shirts dyed | View / Campaign | open (2026-12-27, the author's card) | Opus 5.6 · medium · no |
| 127 | The download says why the system blocks it | Release | open (2026-12-27, the author's card) | Opus 5.6 · medium · no |
| 128 | Code review bugs: AI sight, spatial queries, morale, leaks | World / AI / View | open (2026-12-28) | Opus 5.6 · high · no |
| 129 | Code review improvements: allocations, caching, O(N²) scan | World / AI / View | open (2026-12-28) | Opus 5.6 · high · no |
| 130 | Why the due weekly maintenance was not handed out (priority) | Process / Tools | open (**priority**, 2026-12-31) | Opus 5.6 · medium · no |
| 132 | Review the privacy check, close its network gap | Compliance | open (2026-12-31, the author's card) | Opus 5.6 · medium · no |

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
Model: Opus 5.6 high (audit 2026-12-09: bombs burst on the ground (friendly-fire rules), Commander must build and answer it, needs a Full eval; reviewer xhigh).

### 3. Light tank
From notes: "light tank".
A fast, lightly armoured tank between the Skimmer and the Mauler: a raider and flanker that
beats infantry in the open and loses to Lancers and Rocketeers. A third-party model
(licence-checked) before a home-made one.
Model: Opus 5.6 high.

### 4. Engineer: repairs vehicles and structures
From notes: "Engineer that repairs tanks and buildings"; "engineering team".
An infantry or light-vehicle unit that mends damaged vehicles and structures (and perhaps the
Mech in the field, slower than its bay). Decide: does it take orders (the Diggers do not; the
guild lore may say who repairs). Prerequisite for 5.
Model: Opus 5.6 high, design card first (audit 2026-12-09: new repair behaviour plus the guild question of who takes orders; 5 builds on it).
From notes (2026-12-22): "Building tank repair?" The same wish again: buildings and tanks, both already in this item.

### 5. Field works: bridges, ramps, cover, trenches
From notes: "Engineering team. Build bridges, ramps, covers etc. Dig trenches".
The engineers of 4 change the ground: a bridge over deep water, a ramp up a terrace, sandbag
cover, trenches soldiers fight from. Each changes the NavMesh, sight and the cover rules.
Depends on 4. Area notes: World (navigation: never read "no path" as arrival), MapGen.
Model: Opus 5.6 xhigh for the design, then Opus 5.6 high per work type (audit 2026-12-09: four features in one (bridge, ramp, sandbag, trench) over NavMesh, SightMap and cover; split after the design).

### 6. Hover units cross deep water
From notes: "hover stuff can go over water".
Today the Skimmer and the Wraith-legged Mech skim only shallows; deep water stops everyone.
Let hovering machines cross deep water (a NavMesh agent type or area for them).
Model: Opus 5.6 high, design card first (audit 2026-12-09: deep water is not walkable today; opens base-safety and NavIslands cases).

### 7. A Scorcher's fuel can burst when hit
From notes: "Scorchers blow up sometimes if hit".
A hit on a Scorcher has a small chance to burst his fuel tanks: a fireball that hurts those
round him, friend and foe, and lights the grass. Makes standing next to a Scorcher a risk (ties
in with 22).
Model: Opus 5.6 high (World rules, friendly fire, wounds).

### 8. Mech-Hunter Programme needs a Mech Bay and an Armory
From notes: "Mech-Hunter programme needs the Mech Bay".
**Not taken (the author, 2026-12-22):** "We dont need this requirement. Armory is enough." The rule had been built and was taken out again; the programme needs an Armory, as before.
**13, merged in:** the Mech keeping out of the lance's reach and the Commander sending soldiers at a Mech-Hunter near its Mech were built, measured and taken out: no clear gain (docs/measurements.md › AI: Keeping away from and screening against Mech-Hunters).

### 86. Artillery
From notes (2026-12-22): "Tuzerseg" (artillery).
A real artillery arm. Today the Mauler is the long gun (splash at 38 m) and the Thumper and the Douser lob; nothing fires from
far behind the line at ground another unit spots. Open, for the first card: a new unit, a Mauler role, or off-map fire; who
spots for it (`Sees` only, both sides); setting up before firing; the warning a target gets; what counters it (aircraft,
raiders, fire back at the flash). A third-party model first (licence rules); names and blurb through the `lore` skill.
Check: a duel table against Maulers, Sentinels and infantry in the open and in cover, 0 shots at ground the side does not see
or remember, and a Full evaluation with the AI building and using it.
Never beside another roster or `AI/Commander.cs` item (2, 3, 4, 10, 85).
Model: Opus 5.6 · high.

## Mech

### 9. Mech mode: fit your own Mech
**The author's call (2026-12-08): a separate Mech mode**, not a change to skirmish, where the Mech
stays an ally whose order picks its parts at the drop.
From notes: "Mech can be put together on the start screen: weapons, body, drive, how many men
crew it"; "Mech mode: choose the order, then hide the scene so you can customise the Mech".
A fitting screen before the match: pick the knightly order, locomotion, frame, weapons and
utility within the 100-point budget, the battlefield hidden behind it.
**Design: [mech-mode-design.md](mech-mode-design.md)** (2026-12-23), three builds; it settles what was open here. Crew: one knight, as the lore has it.
Model: Opus 5.6 xhigh for the design, Opus 5.6 high for the build (audit 2026-12-09: hands the Mech from MechBrain to the player mid-match; AI area).
**10 comes after 9's fitting screen** (new parts are picked there).

**The author's word (2026-12-08): built before the campaign (31); the player controls the Mech and
picks the order and the parts.** The campaign also needs the Mech steered by the player inside an
ordinary field with a staff beside him, and nothing in the saddle that makes the core's lines an
"inner voice" (campaign design, R5, R25). **Decided 2026-12-09 (cards):** the Mech can be steered also inside an ordinary field, entered and left mid-match with the staff commanding the rest; one knight to one Mech and core, as the lore has it; in the campaign the knight's order is fixed (the Iron Lantern), not chosen.
**The author's picture of it (2026-12-23, in his words, tidied):** you choose Mech mode and deploy into a battle that has already been
going for seven minutes; you can assess the situation and pick the parts on points; then you control only the Mech; you can
also ping and suggest, as a Mech does.
**His answers (cards, 2026-12-23; the design's section 10, not to be asked again):** steer with the mouse, from above or from behind the
Mech; at the fitting you see the whole field, both sides; when the Mech falls, the battle decides. **Never mixed with skirmish** ("We don't
mix Mech mode with normal mode"), which replaces the 2026-12-09 word that it can be entered and left in an ordinary field; the campaign may
(missions 13, 21D). Sayings reach you with no speaker named and you decide whether to say them to the field in English; at most one a match
carries an Old Language phrase, as the rule stands; saying one may steady the men near you, depending on mood and losses. Two lore lines
approved as worded there, entered by the builds.
Looked (2026-12-23): steering a unit yourself seldom beats the AI ([Executive Assault](https://imperium.news/?p=5660)): used, the first check asks whether the seat matters.
Looked (2026-12-23): a machine left by its pilot guards or follows ([Titanfall](https://news.xbox.com/en-us/2014/02/18/games-titanfall-ai/)): used for the campaign's hand-over only.
Looked (2026-12-23): a human commander made no difference to the player below ([Silica](https://www.gamepressure.com/editorials/silica-early-access-preview/zc62d)): used, staff and knight answer each other.
Looked (2026-12-23): look point and gun drawn apart ([World of Tanks](https://worldoftanks.com/en/content/guide/newcomers-guide/game_controls/)): used, the HUD shows which guns bear on the mark.
Looked (2026-12-23): a simple fitting view helps new players ([MechWarrior 5](https://www.sarna.net/news/mechwarrior-5-mercenaries-has-arrived-heres-what-you-can-expect/amp/)): used, the screen opens on a complete fit.

### 10. Many more Mech parts
From notes: "much more Mech parts".
More weapons, utilities, locomotion and frames for the draw (and for 9). Each part needs its
model or mount, its rules, the order weights and a duel check.
**Needs 9's fitting screen first** (the audit's order: 9 before 10; one roster session, never beside another roster item).
Model: Opus 5.6 high.
From notes (2026-12-22): "More mech part[s]". The same wish again.

### 11. Matches without Mechs
From notes: "Mech switch-off".
From notes (2026-12-23): "on casual play (and maybe skirmush) mech could be turned off": the MECHS row covers it (his card), no new item.
A setting on Operation setup (and for Observe) that plays a match with no Mech Bay and no Mech.
The AI's bay, upgrade and "their Mech" logic must stand down cleanly.
**Built in 31's phase 1** as a `MatchRules` switch: the MECHS row on Operation setup (One a side / None; Skirmish and Observe, not a season).
**What counters Ironclads without a bay (the author's card, 2026-12-23): the Mech-Hunter stays**, as in any match. His word with it: not every unit need be available in every mission, and some missions have units only, no buildings (31: `SideRules.Allow`, `UnitsOnly`; the lance has its own switch).
Model: Opus 5.6 high, built as a MatchRules switch (audit 2026-12-09: no switch exists, 14 files reference MechBay; fold into campaign phase 1 (MatchRules)).

### 12. Deserters answer the Mech
From notes: "Mech destroys deserters as a low-priority task. They fight or run again."
The verdict and the hunt exist; today the deserters never fire on the Mech. Let them answer:
some fight back, some break and run again (a new spot, out of its reach).
Model: Opus 5.6 high, reviewer xhigh (audit 2026-12-09: touches GameWorld.Morale.cs and MechBrain.Night).
Related (2026-12-22): 90, flight that spreads; may share one morale round with 90.

### 13. Mech and opponent weigh enemy Mech-Hunters
**Merged into 8 (the author's card, 2026-12-19).** From notes: "Mech-Hunter: AI take account". Tried on 2026-12-22, no clear gain, nothing kept: see 8.

### 52. The opposing staff petitions its own knight
From the game audit (the follow-up to its proposal 4), listed on the author's word, 2026-12-09: the Commander petitions its own
knight through the call the mouse uses. The author's card (2026-12-09): at every grade, as often as a good player would.
**Done (dd29211, 2026-12-09):** Home on men or kept-up fire at its base with him away, Strike at its wave's seen mark, Hold by a
raided outlying line; fog-fair, paid from `ActionBudget`; trials 0 failed (docs/measurements.md). Its own Full gate was not run;
later Fulls include it (20/20, 2026-12-16).
Model: Opus 5.5 xhigh, reviewer xhigh.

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
**81 found and fixed two causes (2026-12-22):** a Foundry pegged where no Digger can walk, and the saving ending at the price, so
other steps took the ore before a spot was found. Run `DryExpandLate` again before tracing. Left from 81's review: step 0 (a lost
Foundry's 14-32 m ring) still pegs without asking whether it can be walked to; step 3's walk test also runs under `LegacyGuild`, so
that A/B is not exactly the old rule; their Mech alone at the base does not end the saving for a Foundry (`sinceAggression` leaves
it out; steps 4 and 4b have the test); no trial makes a field with no spot at all be barred.
Model: Opus 5.6 high, reviewer xhigh (`AI/Commander.cs`, `AI/Commander.Wounds.cs`). Never beside
another `AI/Commander.cs` item (8+13, 9, 11, 12, 14, 32, 51).

### 54. Why one Mech configuration shows up more often than others
The author (2026-12-09): "why we see typical mech config more often than others".
**Done (39e6a76, 2026-12-20):** the draw is wide, so not the cause; `MechArmoury.Score` summed every gun's damage, so the
armoury leaned on heavy, tracked bodies (and a fixed seed always shows its own Mech, by design). The author's card
(2026-12-19): flatten the score; offense is now weighted by 1/sqrt(gun slots / 4), and frames are picked Light 24-27 / Medium
43-46 / Heavy 29-31% (was Light 15-19, Heavy 38-44%). The AI's upgrade order plays no part, and menu matches draw a fresh
seed each time. Numbers and what-ifs: docs/measurements.md › World: Mech armoury.
Model: Opus 5.5 high.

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
Model: Opus 5.6 medium (design card first: which Mech gets which voice, the unit lines).
**Battle shouts** (from notes, 2026-12-22): "[Infantry speak] during battle like you can catch [glimpses] (using the ai [speech] generator)
its for ambient. They [shout] like: take cover, fire etc. Sound comes [from] units". Besides the answers to orders: ambient shouts
of soldiers in a fight ("Take cover!", "Fire!"), placed at the man who shouts and fading with distance, so the player catches
scraps of them. Raised by what the squad really does (going to cover, reloading, a grenade, a man down), rate-limited, enemy
shouts only from men the player's side sees; same generator, treatments and mixer (needs 63) as the rest of this item.

### 56. Ambient sound and effects (Stable Audio Open small)

Open since 2026-12-10 (the author): ambient beds first (moor wind, forge, distant battle, camp),
effects where they fit (impacts, a walker's step). Stability AI Community License (read 2026-12-10): outputs are
ours and not Derivative Works; commercial use needs registration at
stability.ai/community-license (Community tier, free) and revenue under $1M a year; outputs must follow Stability's
acceptable use policy and may not train foundational generative models (re-read 2026-12-22). **Not CC0/CC-BY: the author's
explicit word first**, on whether sounds under these terms may sit in a repo offered under the project's own licence.
Model `stabilityai/stable-audio-open-small` (1.68 GB, gated: the author accepts the terms and stores
a Hugging Face read token himself). Runs with `stable-audio-tools` in a Python 3.11 venv (`uv`),
PyTorch MPS. Trial plan: impacts, a walker's step, forge, moor wind, distant battle at seed 1000;
judge by the audio notes' centroid and under-120 Hz share (`Tools/CLAUDE.md`), register each kept
sound. **Overlaps 64 and 65:** 65 already leaves the synthesised birds, wind, water and fire beds to this item; impacts and steps overlap 64 (take 64 first or settle in the item who makes which sound). Model: Sonnet 5.6 medium.

### 57. How much to voice: a proposal

Merged into 55 (2026-12-10).

### 58. Voiced units, two or three voices each

Merged into 55 (2026-12-10).

### 59. Campaign voices and narration

United 2026-12-10: takes the narrator from 55. The author (2026-12-10): voice the whole campaign (briefings, narration, dispatches, the Mech's
and officers' lines in it). Waits for the campaign's text, and needs 55 (its voice generator). Same generator and licence path as 55;
a narrator voice of its own (not A, B or C), chosen by the author from samples. Size from item 55's table:
~1,500 words per 10 briefings is ~10 min, ~4 MB; scale by the written text.
Model: Opus 5.6 medium (after the campaign is written).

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
Model: Opus 5.6 · high, reviewer xhigh.

## Combat and the battlefield

### 14. Smoke: counterplay and less of it
From notes: "smoke should have some counter: have them shoot the area"; "Mech sees through
smoke"; "less smoke".
Already there: firing for a few seconds at where a lost enemy was last seen. New: (a) area fire
into a smoke screen enemies are known to be behind; (b) the Mech's sensors see through smoke;
(c) less smoke overall (the View notes say cut what moving units give off, never what blasts
and fires make). Sight rules: AI invariants (`Sees`/`Visible`).
Model: Opus 5.6 high, scope cut to part (b) (audit 2026-12-09: parts (a) blind fire into smoke and (c) less smoke exist since 2026-11-23).
**85 (2026-12-22) takes up "less smoke" again** (unlock at the Armory, fewer clouds, silhouettes, line of sight shown); this item stays part (b). Never beside 85.

### 15. Visible damage on structures, vehicles, soldiers
From notes: "hits on buildings, tanks, infantry: visible wounds or elements".
Damage shows: scorch and holes on buildings, dents, torn plates and lost parts on vehicles,
wounds on soldiers, growing with lost health. Presentation only (UnitView never writes).
Looked (2026-12-24): Company of Heroes 3 shows damage by region instead of one worn look a model ([NME](https://www.nme.com/news/company-of-heroes-3-tanks-will-show-accurate-dirt-and-damage-3210943)): used in part, each unit's marks sit in their own places.
Looked (2026-12-24): Steel Hunters bends vehicles in the vertex shader from one damage value ([80.lv](https://80.lv/articles/setting-up-destructuible-cars-for-steel-hunters-pvpve-shooter)): the idea of one value driving it all used (`_Torn`); bending the mesh not used, our vehicles have too few vertices: dents are lit normals, and the vertex shader only takes lost parts away.
Looked (2026-12-24): Left 4 Dead 2 cuts wounds by pixel discard and had to mend its shadow passes ([slides](https://es.slideshare.net/alexvlachos/gdc-2010-left4dead2-wounds)): discard not used (tile GPU); lost parts collapse in the vertex shader, in every pass.
Looked (2026-12-24): fire or smoke on a building only damaged reads as burning ([0 A.D. ticket](https://trac.wildfiregames.com/ticket/131?version=14)): used, damage alone adds no flames.
Looked (2026-12-24): ambientCG and Poly Haven (CC0) hold cracked concrete and rust, no bullet, torn-plate or wound decals: not used; the author's own damage mask is.
**The author's picks (cards, 2026-12-24):** vehicles first if a round cannot hold all, then structures, then soldiers; wounds are dark, restrained blood, no gore; the fps pair waited until the author said they were away (2026-12-25; by then `quiet_cost.py` had taken the pair's place, the full screen is the monthly run's).
**Done (8021e54, 2026-12-25):** vehicles, structures and soldiers; what shipped and its checks are in the commit, the numbers in `docs/measurements.md`. Left: a full-screen fps number, by the monthly run.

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
Model: Opus 5.6 high, reviewer xhigh (audit 2026-12-09: turning chases are flight rules in World; homing rounds are easy to break).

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
Also (2026-12-22): "Prevent [field] hospital to block or used in walls".
**Done (46e4df4, 2026-12-22):** its hole in the NavMesh, and what stops sight and rounds, ends 2.9 m from its middle (the hole was 3.86);
`CanPlace` refuses it, for the player and the AI alike, where the walkable ground round it is in more than one piece. Checks
`WoundTrials.Lanes` and `Edge`; numbers in docs/measurements.md. Accepted: a wreck's hulk beside a tent can close the way till it goes.

### 22. Celebrants lift morale; comrades shun wounded Scorchers
From notes: "celebrants don't go to wounded Scorchers [done]. Others are reluctant too (but other
Scorchers are not). Celebrant morale boost."
Done already: celebrants never tend a Scorcher, and they keep out of live fights. New: (a) a
celebrant near soldiers steadies them (less pinning, freezing and desertion); (b) other soldiers
are reluctant to help a wounded Scorcher, fellow Scorchers are not. The meaning of (b) is read
from a short note: confirm with the author before building it.
Model: Opus 5.6 high (morale rules, wounds).
92 (2026-12-22), the lampwarden's rite for the dead, is on the same celebrants: never beside 92.

### 23. Walls, and an AI that builds in good places
From notes: "AI should build in good places, thought through, wall".
A wall structure (player and AI), and an AI base layout that is planned: towers covering the
approaches, production behind, walls across chokepoints. Note the open AI trace (Garrison and
Workshop "no spot" at team 1's inner ring) in the AI area notes.
Model: Opus 5.6 xhigh for the layout design, then Opus 5.6 high (audit 2026-12-09: walls carve the NavMesh; a planned base layout is new Commander design).
From notes (2026-12-22): a field hospital is never used as a wall piece (the rule itself is 21's; the wall layout must respect it).

### 24. More natural cover and ruins on the map
From notes: "natural cover, ruins, not random walls".
Some ruins exist (farmhouse ruins, the ruined twin cloisters). New: more natural cover the
soldiers can use (rock outcrops, fallen trunks, hedges, banks) and ruins placed where they make
sense, never walls scattered at random. Changes go in `MapGenerator`; keep base connectivity
and the grove check.
From notes (2026-12-23): "ruins should be more like ruins on the map, not just random walls
always". Each ruin reads as what was once a building: a footprint, broken corners and gaps where
walls fell, rubble beside them; no lone wall segment. Ruins are lore friendly: what stood there,
and how it is built, follows the canon in `docs/lore/` (`lore` skill).
Model: Opus 5.6 high (MapGen, connectivity).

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
Model: Opus 5.6 · high, reviewer xhigh.
**From notes (2026-12-27): "fust tovabbra is szar, csak néha legyen és ai tegyen valamit ellen, a saját ai is, meg lehessen kattintani és akkor lodozzunk belfele"** (smoke is still bad: only now and then; the AI should do something against it, his own side's too; let him click it, and then we shoot into it).
**The author's card (2026-12-27): Armory and rare.** No smoke until it is bought, and after that still only now and then: a squad in real trouble, not every pinned one. That answers how much is left in part (b).
Two parts more: (e) **both sides act against smoke by themselves**: the opposing staff, and the player's own soldiers without an order. There already: rifles and machine guns fire a few seconds at where a man was lost in smoke, mortars lob, and the staff has recon by fire (`Commander.ReconFire`), so first measure how often either happens and why he does not see it, then add what is missing (go round, fall back out of it, fire into it longer). (f) **a click on a cloud fires into it**: with armed units selected, the cloud itself is the target, through the order that exists (`CmdFireAt`, today only F and then a point).
For the first card, with the open points above: what counts as real trouble, and what a right-click on smoke means when he wants to walk through it.
Check, besides those above: a click on a cloud gives the order and rounds go in (0 out of own smoke); in a trial with an enemy lost behind smoke, each side acts within a few seconds, only on what it has seen.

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
Model: Opus 5.6 · high for the audit and for a pick that changes a rule, medium for a look pick.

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
Model: Opus 5.6 · high, reviewer xhigh.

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
Model: Opus 5.6 · high, reviewer xhigh.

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
Model: Opus 5.6 · high, reviewer xhigh.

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
Model: Opus 5.6 · medium.

### 105. Guns on a wall: what is left, and two trials that test nothing
From the author (2026-12-23): "if you found issues add them to the backlog". Found while closing 21 and fixing `BugTrials.Targeting`.
**Done (0bcf63f, 2026-12-23):** (a) a soldier on Hold with small arms leaves a wall for an armed enemy he can hit, as towers do (3 of 3 fields at 14 and 25 m, 0 of 3 before), unless his wall is blocked or a friend stands before the man;
(b) closed, not a fault: a tower's shell that strikes a hill still hurts the tank behind it (27 of 27 rounds), so nothing is lost by leaving the wall; whether hills should stop shells is 116 (the author's card);
(c) the Mech Bay's gun is staged and passes; (d) `FightWalls` and `GiveWay`'s last scene say NOT JUDGED when they measured nothing. Numbers: `docs/measurements.md` (World: Targets). Left open, in the World notes (Targets):
attack-movers sometimes switch onto a wall while the tower stands, under the old rule and the new, not traced.

## Look and animation

### 25. Better death animations
From notes: "death animation is poor".
Deaths look weak. Better falls for soldiers and creatures (third-party animations, licence
checked, before home-made ones), working with the ragdoll and the cape's bunching.
**The author's pick (card of 97, 2026-12-22), to be judged in the game:** Quaternius's Universal Animation Library from his own CC0 upload on OpenGameArt
(<https://opengameart.org/content/universal-animation-library>; not from his site, whose newer licence forbids passing the files on).
Looked (2026-12-23): a fall reads best begun as a clip and gone limp within ~0.15 s, and carrying each limb's speed over matters most ([ragdoll hand-off](https://docs.vulkan.org/tutorial/latest/Advanced_glTF/Physics_Integration/04_ragdoll_handoff.html)): used, the limp body starts with the speeds measured in the clip.
Looked (2026-12-23): `AnimatorUtility.DeoptimizeTransformHierarchy` gives a hidden skeleton back at run time but starts the Animator over ([Unity](https://docs.unity3d.com/ScriptReference/AnimatorUtility.DeoptimizeTransformHierarchy.html)): used, only for a man seen to die, his pose put back.
Looked (2026-12-23): the CC0 set holds one death, `Death01` ([Universal Animation Library](https://opengameart.org/content/universal-animation-library)): used, with KayKit's `Death_A`/`Death_B` for the other falls.
Model: Opus 5.6 medium.

### 26. Layered soldier animation (aim over legs)
From notes: "skeletal animation?".
Soldiers are rigged but play one clip at a time: no blend trees, no upper body aiming over
walking legs. Add layers so a man walks and aims, runs and reloads.
**The author's pick (card of 97, 2026-12-22), to be judged in the game:** 100STYLE motion capture, its `Crouched_*` walks and runs (CC BY 4.0, Ian Mason,
<https://www.ianxmason.com/100style/>); its licence check needs a page rule in `check_licences.py`.
Looked (2026-12-23): a mask does not stop the hips turning the trunk; it has to be put right in the clips ([Unity forum](https://discussions.unity.com/t/animation-mask-for-upper-body-and-hip-rotation/916068)): used, the aim is baked against each walk's own hips.
Looked (2026-12-23): a synced layer shares the base layer's states and timing ([Unity manual](https://docs.unity3d.com/Manual/AnimationLayers.html)): used for the aim; the reload and the pistol run on a free layer.
Looked (2026-12-23): 100STYLE has crouched walks and runs every way ([100STYLE](https://www.ianxmason.com/100style/)): used for the steps back and sideways.
Model: Opus 5.6 medium.

### 27. Better-looking trees
From notes: "the trees are still really ugly".
Better tree models and their look (third-party scans first, licence checked), within the
leaf-card and alpha-test rules and the fps budget.
Looked (2026-12-23): SpeedTree builds a crown from a few reused sprays, and an overfull one goes solid ([clusters](https://docs.unity3d.com/speedtree-modeler/manual/clusters.html)): used, nine sprays a kind in place of a tile per card, each a filled disc that read as one giant leaf.
Looked (2026-12-23): coverage-keeping mips still close the gaps between small leaves ([lisyarus](https://lisyarus.github.io/blog/posts/exploring-ways-to-mipmap-alpha-tested-textures.html)): used, fewer and larger leaves a spray, cards sampled softer, not sharper (sharper flickered in the player).
Looked (2026-12-23): Crysis bakes occlusion into the vertices ([GPU Gems 3, ch. 16](https://developer.nvidia.com/gpugems/GPUGems3/gpugems3_ch16.html)): used, each card corner by how much of the scan's foliage lies above it.
Looked (2026-12-23): Airborn puts a solid shape inside the crown and takes its normals ([Schreibt](https://simonschreibt.de/gat/airborn-trees/)): normals kept as they were, the solid core not used (kept in reserve against overdraw).
Looked (2026-12-23): Poly Haven's `fir_sapling_medium` (CC0) has real boughs where the old fir was a bare pole ([source](https://polyhaven.com/a/fir_sapling_medium)): used in the candidates.
Model: Opus 5.6 medium (assets, shaders, performance).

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
Model: Opus 5.6 · medium.

### 95. Nano Banana 3 compared, a few textures made again
From notes (2026-12-22): "Banana 3 isszehas. Par textira regen." (compare Banana 3; make a few textures again).
Compare the newer image model with what the committed art was made with: the same prompts (`docs/lore/prompts.md`), old and new
side by side, on three or four pictures that matter (a hull plate, a ground or rock surface, a portrait, an emblem). The author
picks on a card; only the picked ones are made again, packed by their existing `Tools/pack_*.py` and checked in the game.
First check, through the `gemini` skill, that the model is there for his account, what it is called and what its terms say about
the pictures (`docs/generated-content.md`): the name here is from a short note. Sources stay in `Art/Source/llm/`.
Check: pairs at the same size and prompt, tile seams measured, `check_licences.py`, a before/after capture of each one replaced.
Never beside 93 or another item that runs Build steps 1-2.
Model: Opus 5.6 · medium.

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
The author (2026-12-17): take from the defence study game whatever serves a third-person view, for the walking cutscene (29, on
28's camera).
**Decided (the author, 2026-12-17/18):** the study game's shooting is bad, so no enemy cutscene and no third-person game mode;
only its walking and camera parts, and any Mauler shooting goes through the rules' odds (hits are decided in `GameWorld`, so
free aiming does not fit). What is kept from it: [docs/third-person-from-study-game.md](third-person-from-study-game.md) (read
it before building on this; the study game will be deleted).
**Done (c7d57ac, 2026-12-20):** `View/FollowCamera.cs` (`/` on a selected own unit, camera only) and `View/WalkCutscene.cs` (a
real unit walks by `CmdMove`, a Mauler beside it); check `ThirdPersonTrials.Run` PASS. Open: fps in that view; trees and
structures have no colliders, so the camera can pass into a crown or wall; nothing in the game calls a cutscene yet (31's).
Model: Opus 5.5 high.

### 113. Third-person-only effects (ringing ears after a blast)
From notes (2026-12-23): "Tps only efrects: for example ringi g ear when there is explosion" (effects only in the third-person view, e.g. ringing ears at an explosion).
Effects that make the third-person view (28, `View/FollowCamera.cs`) feel close to the followed unit, played there and never from the RTS camera: the
named one is a ringing and muffled hearing after a blast near that unit, fading back. View and audio only: no rule, order or AI change (`GameWorld` is only
read), and the RTS view sounds and looks exactly as now, including after leaving the view mid-ring.
**Open (the session's first card):** which other effects, if any (candidates: stronger shake, a brief dimming of the edges, dirt on the lens,
near misses); whether they also run in 29's walking cutscene and in Mech mode's view from behind (9b); whether the setting is on or off by default.
Already there: the camera shake (`RTSCamera.Shake`, quieter in this view), the mixer with an effects low-pass (`EffectsCutoff`, 63), the far view's softening.
Looked (2026-12-23, search summaries only): games with a ringing effect give it its own switch or slider ([Modern Warfare 2](https://primagames.com/tips/how-does-the-tinnitus-setting-work-in-cod-modern-warfare-2-answered), [Battlefield 6](https://www.ea.com/games/battlefield/battlefield-6/accessibility)): used, a setting that takes the tone away.
Looked (2026-12-23, search summaries only): players complained that such a switch changed nothing they could hear ([Battlefield 6 beta](https://forums.ea.com/discussions/battlefield-6-beta-technical-issues-en/sound-design-and-tinnitus/12438337)): used, the check measures the switch off against on.
Looked (2026-12-23, search summaries only): shake reads best short, decaying and scaled to the event, with an option to lower it ([bugnet](https://bugnet.io/blog/how-to-implement-camera-shake-that-feels-good)): used if shake is picked.
Read the View area notes (Audio; Third-person view). Check: a trial with a blast near and far of the followed unit: near, the mix is muffled and the tone
sounds, then both are back to their values within a few seconds; far, and in the RTS view, nothing changes; leaving the view or the followed unit's death
clears it; peak under the limiter; the setting off gives no tone. The tone is judged with `sound-judge` (nothing can be heard from the agent's side).
Model: Opus 5.6 medium (look, View and audio code with a named check).

### 30. Tutorial as the first mission
**Merged into 31 (the author's card, 2026-12-19):** it is campaign mission T, built in phase 2; the text below stays as its brief.
From notes: "tutorial is the first mission, and the game should tell you it would be good to do it".
A guided first mission teaching the controls and the world, with a prompt on first start
(dismissable). Hints stay brief tooltips at the control (the author's rule); the tutorial
teaches by doing. Also the campaign's first level (31). The hint system is 48.
Model: Opus 5.6 high (audit 2026-12-09: = campaign mission T, built in campaign phase 2: no own session).

### 31. Campaign (27 levels)
From notes: "campaign"; "20 campaign levels + tutorial (2 bonus levels) (3 levels mutually
exclusive), so 26 levels total". **The author's call (2026-12-08): at least 27**: the tutorial,
twenty main levels, two bonus levels and four that exclude each other (four finales: the player
plays one). Story from the lore (canon; section 11's questions stay unanswered). Needs saves of
campaign progress and a cheat gate (no cheat in it). Uses Mech mode (9) and 2 v 2 (32), which
are built first, and the walks of 28 and 29; the tutorial (30, merged in 2026-12-19) is mission T of phase 2, after phase 1.
**79 (the third-person view and the walking cutscene, 28 and 29) comes before it** (the author, 2026-12-18); it is done, so the build can start.
The later acts need other items: Act II needs 9, Act III needs 32, mission 20 needs 34 (its survey party is the Surveyor).
The row was reset from in progress to open on the author's card, 2026-12-20: no build has started.
**Design (proposal, 2026-12-08): [campaign/campaign-design.md](campaign/campaign-design.md)**
(structure, rules, technology, production, the author's decisions), with the story bible, the 27
mission sheets, sample scripts and the research record beside it. Its fourteen decisions were
answered and its lore additions approved on 2026-12-09 (cards); the lines are in the lore.
Model: Opus 5.6 xhigh for design, high for phase 1 foundations and for levels (levels were medium until 2026-12-23: the slice's review found two high-severity defects in mission state and endings).
**The author's cards, 2026-12-23:** the slice (31b) finishes; 31c, 59 and 96 wait for the game changes ("Game changes first").
**96 (2026-12-22): a prologue on Matins before mission T**, designed on its own, built in phase 2; phase 1 comes before 96's build.
**Phase 1 done (1d266b9, 2026-12-23)**, with 11 in it: rules a match can set, the mission director, objectives and dialogue panels, the text table, the sealed save, the staff's orders, the cheat gate, the seed search and the trials ([campaign/where-it-stands.md](campaign/where-it-stands.md)). **The author's word (card, 2026-12-23): not every unit need be available in every mission, and some have units only, no buildings.** Next: phase 2, the slice.
Looked: `Season` (carry, seal), `NightRules`, `EvalOverrides`, `HUDController.UX` (alerts), `LoreText`; no mission, objective or text-table code existed, and no package was taken.
Looked (2026-12-23, on top of [campaign-research.md](campaign/campaign-research.md)): players object to long missions that cannot be saved, above all when quitting loses the progress ([Broken Arrow](https://www.gamepressure.com/newsroom/can-you-save-during-a-mission-in-broken-arrow-campaign-players-ar/z180e4), search summaries only).
Looked (2026-12-23, phase 2; [PC Gamer](https://www.pcgamer.com/how-developers-build-the-tutorials-you-skip) read in part, the others but Wayline as search summaries):
control at once, not every key taught up front ([Sakurai](https://gonintendo.com/contents/9918-masahiro-sakurai-s-latest-video-details-the-importance-of-getting-players-into-a-game)): used, walk 1 is steered from its first second and skippable;
most players do not read tutorial text (PC Gamer): used, a step of T ends by doing it;
a goal a step and a highlight at the control instead of general tooltips ([Wayline](https://www.wayline.io/blog/tutorial-skip-rate-ux-solved-it), one developer's own figure): used;
fields without a base annoy when early losses force a restart ([GOG forum](https://gog.com/forum/general/do_you_like_baseless_levels/page2)): used, mission 2 is reinforced every two minutes;
waves tied partly to the player's progress ([Opening Gambit](https://strategywiki.org/wiki/StarCraft_II:_Wings_of_Liberty/Opening_Gambit)): used in part, mission 4's clock is the lore's and only the attacks' size changes.
**Phase 2 done (4da2c14, 2026-12-23)**, with 30 in it: mission T, missions 1-4, walk 1 (67-68 s walked straight), the camp, the first start's offer. Left: the author plays the slice; fps, a built player and Windows are not measured for it.
**The author's cards on phase 2's text (2026-12-23), all kept as written:** walk 1's four inventions (Maud's slate, "Long Vespers, in white, by hand", the mender's breastplate let down for the name, "New hand. Once."); missions 1-4's lines and names (Pim's credit, "I ask for ten so that the figure is on file.", the second *Long Vespers*, THIRD LANTERN); the sentences the rival's note ends with; the first start's offer and the Annalist's five plates; two lines in the lore's section 13 lists.
**A gap:** the four long missions restart from a phase, but `CampaignData` keeps no phase, so quitting loses it. Used: his card, 2026-12-23: the phase reached is saved (`CampaignData.Version` and `Upgrade`), built in 31c with the first of them.
**The author's playtest, 2026-12-24 (the prologue and mission T only): fix these first when campaign work restarts, before any new level.** Noted only, on his word; no cause looked up yet. His words, then what they ask for:
- Prologue (walk 1), music: "tutu tene idegesito" (read as "tutu zene idegesítő"): the tooting music is annoying. Ask him which sound he means if it is not plain.
- Prologue, the boy's look: "Srac ronda": the boy is ugly; a better model.
- Prologue, movement: "Legyen tps mozgas jobb. Kovesse a kamera a hatat ne kelljenegerrel forgatni": better third-person movement; the camera follows his back by itself, with no need to turn it by mouse.
- Prologue, collision: "A srac atmegy objectene pl tank": the boy walks through objects, a tank for one.
- Infantry model: "Infatry smodell vallai furak atclippelnek": the shoulders look odd and clip through. Perhaps not only in the campaign: check the soldiers in a skirmish too.
- "Take your plqce, left of maud: mi? Hova alljak? Nem egyertelmu.": the objective does not say where to stand; show the spot.
- Mission T teaches nothing: "nem magyaráz el semmit. pl h sz egységeink h mozognak, dupla clicc szaladás etc. el kell mindent szépen magyarázni": explain everything properly, how units are moved and double-click to run among it. This outweighs the 2026-12-23 finding above, "not every key taught up front", as far as T goes.
- Mission T is too hard: "meg nehéz megcsinálni, legyilkoltak egyből": he was killed at once.

### 32. 2 v 2 and four-player maps, allied Mechs
From notes: "4-player map, friendly (2v2): Mechs talk to each other, can use an ally's Mech Bay;
one notch weaker, so the player still matters"; "not only blue and red, because coop 4 is coming".
Four sides on a bigger map, two allied pairs. Allied Mechs coordinate and may be mended at an
ally's bay (the "one notch weaker" is dropped: his card, 2026-12-23). The four wing
colours exist. Was set aside as "not to be started unasked": start only on the author's word.
Model: Opus 5.6 high for the sweep (read-only scouts), Opus 5.6 max for the design, Opus 5.6 xhigh for builds 1, 3 and 4 (they rework the two-side assumption), Opus 5.6 high for builds 2 and 5 to 8, reviewer xhigh on all (audit 2026-12-09: two-team assumptions sit in the rules (GameWorld.cs u.team < 2), map, eval and HUD).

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
build stages A0 to A7 (17) and twelve choices for the author with the defaults it assumed (18), all answered below.
Nothing in it is built or decided.
**Sweep (2026-12-23): [alliances-sweep.md](alliances-sweep.md).** 351 touch points at `71fae1a`, what must be settled first (its section 2),
the hard parts (3), the four-base map (4) and what in the AI draft is wrong or missing (5). Seed 1000's two-base map can stay as it is.
**Design (2026-12-23): [alliances-design.md](alliances-design.md).** A side keeps its number, and sides that fight together form a pact; sight is held per pact;
a staff gets a view of each foe and reads its allies through one checked file. Ore is laid in rings round the map's centre, so every outcrop keeps its
twin and three or four bases get like shares (measured on 1,040 maps, terrain and ore only). Its section 9 splits the work into **eight build
sessions** and gives each of the sweep's 351 rows to one. Free-for-all can be played after the fourth, 2 v 2 after the fifth.
**The author's answers (17 cards, 2026-12-23; do not ask again).**
- *Field:* four bases on a 320 m map; three sides on an even triangle with free ore fields between them.
- *Allies:* sight is always shared, and so is every help on the field (hospitals, celebrants, rearming, smoke, morale). Ore, supply, orders and
  research stay a side's own; no gifts of ore in the first version. Fire hurts an ally and is held back for him as for own men. A fallen side's
  men fight on under their own command while an ally stands.
- *Allied Mechs:* **full strength** ("no, dont need to be weaker, why they should"). A petition to an ally's knight is heard, more strictly, never
  "come home". **Any knight of the team may judge the team's deserters.** The player hears an ally's landing, fall, mending and joint actions, and an
  attack on its base.
- *AI allies:* the match's difficulty. **Full teamwork at every difficulty. They judge for themselves:** a player's call weighs as any ally's. Ore and supply are
  shown to allies, and so known to them.
- *Look:* wing colours plus a mark for allies, and a setting for friend-and-foe colours.
- *Record and AI memory:* counted, kept apart from 1 v 1.

**Looked (2026-12-23, after the design; player posts and design blogs, no developer source on allied AI found):**
- An ally that stands idle while the player is attacked is the main complaint ([AoE](https://forums.ageofempires.com/t/please-make-the-ai-respond-to-allies-getting-attacked/288652), [AoE III](https://forums.ageofempires.com/t/ally-ai-is-so-bad/217479)): not used, the calls and their answers (6.4) cover it. `Help` is the trial.
- An ally that keeps attacking when told to stop ([AoE II](https://forums.ageofempires.com/t/ai-teammate-wouldnt-retreat-with-ai-command-to-do-so/280128)): **a gap**, the staffs had `FallBack` but the player's calls did not. Used: his card, 2026-12-23: yes, as a request the ally judges for itself (build 6).
- In a fight of three, two gang up on one ([Skeleton Code Machine](https://www.skeletoncodemachine.com/p/three-player-problem), on board games): used as a check. The focus score prefers the weak and the busy, so every staff may pick the same victim: T5 (build 4) also counts the time a side is attacked by two at once, and who falls first.
- Age of Empires IV ends its free-for-all by a Monarch whose death puts a side out (a search summary of [its notes](https://www.ageofempires.com/news/age-of-empires-iv-season-seven-update-10-0-576/), page not read): not used, a fallback if T5 shows stalls.

**Build 1 done (badd4f0, 2026-12-23): the contract.** Up to four sides in pacts, friend and foe in every World rule, one sight a pact, the end by pact; the menu still offers two sides and a 1 v 1 plays as before (Editor Full 19/20).
What the next builds stand on: World notes, "Sides and pacts"; `GameBootstrap.trialRules` and `AllyTrials` stage three and four sides; `Tools/two_sides.py` counts what is left (63 lines). Numbers: docs/measurements.md, "Sides and pacts".

**Looked (2026-12-23, build 1; pages read unless it says summary):**
- Beyond All Reason's engine keeps a side apart from its allyteam and one sight map an allyteam ([LosHandler](https://sources.debian.org/src/spring/106.0%2Bdfsg-4/rts/Sim/Misc/LosHandler.cpp), summary): used, sight is held per pact.
- 0 A.D. ends a match when all sides still active are mutual allies, and has no draw there ([EndGameManager](https://raw.githubusercontent.com/0ad/0ad/master/binaries/data/mods/public/simulation/components/EndGameManager.js)); a ticket has the check firing at the start ([3970](https://trac.wildfiregames.com/ticket/3970), summary): used, `Fallen` covers the first tick and two pacts falling in one.
- An AoE player beat every enemy beside an allied AI and the match never ended ([forum](https://forums.ageofempires.com/t/allied-victory-not-working-for-me/202993), summary): used, a pact is one number a side carries and cannot be one-sided.
- Return to the Roots shared the fog between allies but not what stood in it ([643064](https://bugs.launchpad.net/bugs/643064)): used, the grids and the spotted flags moved to pacts together, `Sight` tests both.
- AoE II stops a fallen player's units (summary): not used, his answer has them fight on.

**Build 2 done (fe31037, 2026-12-25): the field.** Map layouts for three and four bases on 320 m, ore in rings, the fair draw, grids and previews by the map's size; the menu still offers only the 1 v 1 field, whose maps are the same to the bit.
What build 3 stands on: MapGen notes, "Layouts". **For build 3:** whatever sets `mapSeed` must set `mapLayout` too (`Campaign.cs`, the Season's start and the setup in `MenuController`); a ground order over ~440 m of winding way can end short (`Unit.KeepGoing`): fix it in build 3 (the author's card, 2026-12-25), a 1 v 1 compared before and after. The kept house on 82% of `Three` maps is enough, and a pass under three cells wide joins nothing on the bigger fields (his cards, the same day). Numbers: docs/measurements.md, "The field".

**Looked (2026-12-23, build 2):**
- 0 A.D. [player.js](https://raw.githubusercontent.com/0ad/0ad/master/binaries/data/mods/public/maps/random/rmgen-common/player.js) has an arrangement with allies closest: used, allies are neighbours.
- The same file only logs a start resource it could not place; an [AoE II mapper](https://forums.ageofempires.com/t/random-map-scripts-how-can-i-prevent-bad-resource-spawns/137679) had seeds where some got no gold: used, sweeps count forced home ore and the poorest share.
- 0 A.D. [library.js](https://raw.githubusercontent.com/0ad/0ad/master/binaries/data/mods/public/maps/random/rmgen/library.js) scales counts with area: used, factor 1 at 256 m.
- Three bases on a square stretch unevenly ([TL](https://tl.net/forum/sc2-maps/207097-symmetry-in-3-player-maps), summary only): used as a check on ore and walking distance.
- Unity's NavMesh bake blocks the main thread and grows with terrain ([Unity](https://discussions.unity.com/t/navmeshsurface-build-time-too-slow-on-large-terrain/935594)): used, MapSweep prints its ms.

### 33. Multiplayer (several modes)
From notes: "Campaign. Multiplayer."; "multi of several kinds: Mech, 4 players etc."
Online play: 1 v 1, 2 v 2 (32), co-op against the AI, a Mech mode. Needs a deterministic or
server-authoritative simulation, lobbies, and the cheat off.
Model: Opus 5.6 xhigh (the re-check of 13.1 and A1-A16 at high, with read-only scouts): a feasibility note only, no build before 32 (audit 2026-12-09: the simulation runs on NavMeshAgent and Unity's crowd, which is not deterministic, so lockstep is doubtful).
First audit: [docs/multiplayer-audit-1.md](multiplayer-audit-1.md) (2026-12-09, before 32); redo after 32.
Since 2026-12-15 the project is on 6000.7 (6.7 LTS), so the audit's "Netcode for GameObjects 3.x needs
6000.7" no longer rules NGO 3.x out (its dependency on Netcode for Entities still stands): recheck at the second audit.

### 34. Research: a research house and research points
From notes: "research house"; "researcher that makes research points, buy from those and money";
"Research?".
A research building where researchers produce research points; technology costs points plus
ore. Settle how it sits with the Armory's upgrades (replace, extend, or a separate tree) and
teach the AI to use it.
**Unparked (the author's card, 2026-12-23):** it changes the campaign's tech gate, so it is designed early.
**Design: [research-design.md](research-design.md)** (3dfb1ef, 2026-12-23), three builds; it settles what was open here. Research belongs to every
Skirmish and Season match, both sides alike; the campaign hands out none.
**His answers (cards, 2026-12-23; the design's section 15, not to be asked again):** a small tree of its own, and the Armory stays as it is. Points
come only from reading ore: a Surveyor stands 15 s at an outcrop and writes one bearing, one an outcrop a side, none once it is mined out. Two steps,
one of two each, the other gone for that match: **Watch** (outcrops read see 16 m) or **Depth** (they hold a fifth more ore) for 5 bearings and 100 ore;
then **Gun** (enemy Marksmen, Thumpers, Gunners and Maulers show for 5 s when they fire) or **Stake** (men 15 s in one place shoot a fifth truer) for 8 and
175. They are the Host's surveyors, at a Survey Post; a Surveyor works by himself on his own half, or goes where you send him. In the campaign only
mission 20's survey party. One lore text approved as worded, entered by build 3. Builds 1 and 2 at high, build 3 at medium.
Looked (2026-12-23): upgrades that change what a unit does and rule each other out beat hidden percentages ([Wayward Strategy](https://waywardstrategy.com/2020/06/08/the-tapestry-of-rts-design-upgrades-and-research/)): used, one of two a step, and both sides can see it.
Looked (2026-12-23): research houses that make points by time let players rush one force far ahead ([Supreme Commander 2](https://www.macworld.com/article/1154173/supreme_commander2.html)): used, points come only from the map's outcrops.
Looked (2026-12-23): scholars stand on special places, and each unlock costs more than the last ([Northgard](https://www.gamepressure.com/northgard-game-guide/lore/z5ab0b)): used, the work is out at the ore and the second step is dearer.
Looked (2026-12-23): scholars speed up research by sitting in a building ([Age of Empires IV](https://www.pcgamesn.com/age-of-empires-4/delhi-sultanate-guide)): not used, upkeep the enemy can do nothing about.
Looked (2026-12-23): posts of 1914-18 crossed bearings on a gun's flash to place it ([flash spotting](https://warfarehistorynetwork.com/article/locating-enemies-on-the-western-front/)): used, the points' name and the Gun Sheet.
Looked (2026-12-26): several automatic scouts sent out from one base clump and search the same ground ([Galactic Civilizations](https://forums.stardock.com/408946/scout-ship-ai)): used, each Surveyor claims his outcrop and the second takes another.
Looked (2026-12-26): most players asked were against automatic scouting ([Age of Empires forum](https://forums.ageofempires.com/t/please-do-not-implement-auto-scouting/72029), read as a search excerpt): used, he works by himself on his own half only and an order always comes first.
Looked (2026-12-26): a counter-battery tower marks the gun that fired and artillery answers it first ([Warzone 2100 guide](https://betaguide.wz2100.net/sensorguide.html), search excerpt): used in part, the Gun Sheet only shows the gun and forces no target.
Looked (2026-12-26): a bonus for standing still lost its need for cover ([Company of Heroes 2 patch](https://coh2.org/news/109167/summer-2021-balance-patch-beta), search excerpt): used, the stakes ask for stillness and not for cover.
**Build 1 done (583fb6c, 2026-12-26)**: the rules, stand-in models, the HUD and `SurveyTrials` (readings: docs/measurements.md › World: Research). Its cards, 2026-12-26: a Surveyor sent to an outcrop reads its whole seam; after running he shuns that seam for 30 s; "plays as before" is judged by old and new parting no sooner than old and old.
**From notes (2026-12-27): "survey post meg bunkhouse nezzen mar ki mashogy, surveyor maga is mashogy"** (the Survey Post and the Bunkhouse should look different, the Surveyor too). Today the Post draws the Bunkhouse's model and the Surveyor the Trooper's (`PrefabBuilder`, the stand-ins of build 1). **The author's card, 2026-12-27: the Post and the Surveyor get models of their own, the Bunkhouse stays as it is.** That is build 3's "Models"; its done means both are told from the Bunkhouse and the Trooper at match zoom (`ReadabilityTrials`), with pictures on a card before they go in.
Looked (2026-12-27): flash-spotting posts of 1914-18 had an instrument like a theodolite and a telephone line to a switchboard ([Tactical Notebook](https://tacticalnotebook.substack.com/p/sound-and-flash), search excerpt): an idea for the shapes, an instrument on a tripod for the Post's roof and the Surveyor's back.
Model: Opus 5.6 max for the design, Opus 5.6 high for builds 1 and 2, Opus 5.6 medium for build 3, reviewer xhigh on 1 and 2 (his card, 2026-12-23).

### 35. The books readable in the game
From notes: "the books should be readable in the game".
The Three Books of the Readings (`docs/lore/the-three-books.md`) and other canon texts readable
in the Field manual next to the Chronicle, Old Language with its Vulgar reading.
Shares UI files with 48 (never at once); 48's hints may point to it.
Model: Opus 5.6 medium (UI page, text from canon).

### 36. More music (third-party)
From notes: "more kinds of music".
More CC0 or CC-BY tracks for more moods (night, the Quenching, victory, defeat, the Season),
each registered and credited. Measure loudness with `Tools/measure_music.py`.
Model: Sonnet 5.6 medium (asset and licence bookkeeping).

### 37. Own music: LilyPond score, MuseScore 4 render
From notes: "create some music with LilyPond and realise it with MuseScore 4?".
An experiment the author judges by ear: write a score in LilyPond, render it with MuseScore 4.
It is home-made music, which the project rejected before for synthesised tracks; it is kept
here by the author's choice (2026-12-08). Licence: our own score is under the project's own licence (CC BY-NC 4.0 for music, 97); **the render's sounds
must allow redistribution** (MuseScore 4 bundles "MS Basic"; the licence file beside it in MuseScore's repository is headed
MuseScore_General and is MIT, notice to be kept, read 2026-12-22: confirm it covers MS Basic; MIT is not CC0/CC-BY, so the
author's word first; Muse Sounds have their own terms). Check and record in `THIRD-PARTY.md` before anything is committed.
Model: Opus 5.6 medium (audit 2026-12-09: an experiment judged by ear).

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
Model: Opus 5.6 medium (UI Toolkit HUD and menus; reviewer at default effort). Files:
`UI/HUDController.cs`, `UI/MenuController.cs`, the USS/UXML; do not run beside 31 or 35
(shared UI files).
96 (2026-12-22) is a prologue that teaches too: settle there what the hints need not repeat. Never beside 96.

### 51. A doctrine for each wing
From the game audit (its proposal 5), listed on the author's word, 2026-12-09: each wing fights its own way, a trade and never
plain strength. **Done (8452999 + 1f55d27; built 2026-12-09 to 2026-12-16):** the manner (staff and knight leans) and the four
companies (Pathfinder, Douser, Wain, Yeomen) on the Garrison's `Y`; the second wing league passes (no pair beyond two standard
errors, after the Keepers' wall lean was halved). Design and the author's cards: [docs/wing-doctrines.md](wing-doctrines.md);
records: docs/measurements.md.
Model: Opus max (was Fable) for the design card, Opus 5.5 xhigh for the build, reviewer xhigh.

### 94. A lore name for "WING ACROSS"
From notes (2026-12-22): "wing accros, need to be more lore [friendly]".
Done (87f39d9, 2026-12-23): the row reads **FACING WING** (the author's card; from the seams' "facing pairs" and the wings that "first faced each other"), and "the facing wing",
"the facing staff", "the facing officer" follow it in the help, the staff's read, the campaign's words, the docs and the lore file's rows. Not taken: TWIN SEAM, DISPUTING WING, OPPOSING WING.
"Cousins across" and "the officer across the field" stay. `ResolutionTrials.Sweep` opens Operation setup too: 0 faults at 21 sizes.
Looked (2026-12-23): a skirmish lobby names its rows by team, faction and AI level, with no word for the enemy ([Dawn of War 4](https://allthings.how/dawn-of-war-4-skirmish-settings/)): used, the colour beside the row carries the meaning.
Looked (2026-12-23): armies give the other side in an exercise a neutral name ([Opposing force](https://en.wikipedia.org/wiki/Opposing_force)): used, no enemy, foe or rival.
Looked (2026-12-23): sources gloss the tournament's *tenans* and *venans* in opposite ways ([Saint-Inglevert](https://eprints.whiterose.ac.uk/216373/1/taylor_craig_2024_saint-inglevert.pdf), [courses](https://nightbringer.se/nightbringer/knight_courses.html)): not used, no borrowed term.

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
data; the repo takes no share-alike. Building from his own photographs and memory needs no data.
Check: the design approved by card; then a play-through trial that finishes with and without each skip, 0 exceptions, and the fps
floor (33) on the drive. Never beside 48 (hints) or another menu item.
Model: Opus 5.6 xhigh (design), Opus 5.6 medium (build).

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
Model: Opus 5.6 medium (View plus one World line in `GameWorld.Roster.cs`).
Re-checked by 76 ([audio-recheck-76.md](audio-recheck-76.md), 2026-12-16): every finding a-g **confirmed** by code read (PlayUI shared source, six beds never paused, `lastPlayed` per clip array, `MechInbound` in game time, empty-selection select cue, `InterfaceVolume` unused in match, music over the debrief at `:837`, Lance ignores `e.scale`, MachineGun kind 0, `shield` unused, stale comment now at `SFAssetPostprocessor.cs:215`); not measured: the real voice count and the pause/one-shot behaviour.

### 61. UI sounds levelled, HUD clicks heard
Audit 2B and 4D (first part). The `ui_*.ogg` cues are said to spread ~32 dB in RMS (`ui_select`
0.006, `ui_notice` 0.258), so hover and select are near silent: level them in `Tools/make_audio.py`
(or the gains), and give the in-match HUD (command cards, idle-worker tab, report pings, minimap,
pause) a quiet click, through `InterfaceVolume` once 60(e) is in. Check: RMS/peak of each cue
re-measured, a spread target (say within 6 dB per cue class) written in the item.
Model: Opus 5.6 medium.
Re-checked by 76 ([audio-recheck-76.md](audio-recheck-76.md), 2026-12-16): the 32 dB RMS spread is **wrong** for today's files (`ui_select` rms 0.19, not 0.006; file spread ~10 dB); with the in-game gains the effective spread is ~19 dB, and only the hover click (12 ms, gain 0.07) is faint (~13 dB under the music), select is not; CLAP hears `ui_click`/`ui_select` as clicks. Silent HUD clicks: not re-checked.

### 62. Music loop seams, levels and the calm pool
Audit section 3 (suggestions 1, 3, 4, 5, 6). `music_tension_0` is said to carry 1.28 s of silence
at the loop and a 7.4 dynamic swell; the `.mp3` tracks are not edge-trimmed (`make_audio.py` trims
`.wav` sources only); `calm_0` and `calm_2` sit under the loudness floor while four tracks peak at
1.0; `calm_4` (synthwave) and `calm_2`'s 40 s minor opening fit the calm pool badly. Also: a menu
distinct from base-building, and music ducked under the night chant and Vespers bell (or with 63).
Replacement tracks go through item 36 and the licence rules. Check: `measure_music.py` before and
after, edge silence 0 on every loop. Model: Opus 5.6 medium (disputed judgements, and `make_audio.py` changes).
Re-checked by 76 ([audio-recheck-76.md](audio-recheck-76.md), 2026-12-16): `tension_0` silence is 1.55 s (**changed** from 1.28; swell 7.4 confirmed); `.mp3` untrimmed **confirmed** (`calm_4` 0.66/1.92 s, `combat_0` 0.19/0.39 s plus a ~0.6 s dark gap, `calm_2` 0.1 s). Loops: only tension and combat tracks loop (calm plays through). **`tension_1` (20 dB), `tension_2` (28 dB) and `combat_3` (37 dB) are NOT seamless** (decay, then restart at full level), `combat_0` has a gap, `combat_1` a soft seam, `combat_2` is seamless: the audit's "seamless" is **wrong** for three. Levels: only `calm_2` is under 0.05; the peaks are scaled down by the gain: **changed**/harmless. Calm pool: `calm_1` and `calm_5` calm by both tools; `calm_2` unsettled (0-40 s minor 0.96/0.63, CLAP tense); `calm_3` (audit's cleanest) reads tense to CLAP, numbers pass: disputed; `calm_4` passes the numbers, CLAP weak calm, issue is palette and 2.6 s silence. Menu music and ducking: not re-checked.

### 63. A mixer: buses, limiter, ducking, panning, zoom
From audio audit 1 (4B, 4C, 4D): route every family of sounds through one mixer, limit the sum, duck the music under voices and bells, pan the single loops, soften far views.
**Findings (2026-12-23): 4 of 6 held, 2 in part.** Held: no mixer, bus limiter, ducking or effects/ambience sliders (code); the music at full level under the chant and the Vespers bell (code); the hover, flamer and hum loops unpanned (code); the water and fire beds unpanned (code). In part: "loudness ignores the zoom" (`Attenuation` does, but the water fades and the wind rises with it already); "clips when 15-20 sounds play" (measured with up to 33 playing: 5-30 samples over full scale in 16 s at the default 0.7 volume, 1,355-2,320 at 100%). Found besides: a point behind the camera was panned to the wrong side.
Done (b95fd6f, 2026-12-23): six buses under a limiter, scripted ducks, panned loops, a softer far view, EFFECTS and AMBIENCE sliders. The radio plays on the `Voices` bus, ready for the voiced lines. How and checks: View area notes, Audio; numbers: docs/measurements.md, View: Audio mixer.
Looked (2026-12-23): [Civilization VII](https://www.asoundeffect.com/civilization-vii-game-audio/) (one zoom curve for all sounded wrong: combat loses little, small sounds much; long combat sinks 10 dB over 24 s), [Prototype 2](https://gamedeveloper.com/audio/notes-from-the-mix-i-prototype-2-i-) (stacked mix snapshots gave level bumps: hence scripted ducks, deepest wins), [Unity `SetFloat`](https://docs.unity.com/en-us/engine/6000.7/script-reference/unityengine/audio/audiomixer/setfloat) (not in Awake; leaves snapshots); search excerpts only: [Halo Wars 2](https://thesoundarchitect.co.uk/?p=17154) (battle size limits minor sounds), [Wwise mastering](https://audiokinetic.com/en/mastering-a-game-with-wwise-part1) (a limiter is for rare peaks). Accepted: the limiter levels a Mech's death with the fight around it (1.2 dB louder without). Ruled out: Unity's Compressor as limiter (10 ms attack), snapshots. Ideas not built: long fights sinking slowly, a voice limit by battle size.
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
**The author's pick for the creatures (card of 97, 2026-12-22), to be judged in the game:** Freesound growls and screeches djlprojects 398254, nornalbion 195733,
EvanBoyerman 753852 (CC BY 4.0) and Khrinx 565024 (CC0): `https://freesound.org/s/<number>/`.
Model: Opus 5.6 medium.
Re-checked by 76 ([audio-recheck-76.md](audio-recheck-76.md), 2026-12-16): unvoiced events **confirmed** (none handled); `build_0` **confirmed** a 5 s steady computer tone (CLAP alarm/chime/computer, pitch 800 Hz, rms 0.41, the loudest effect); single takes confirmed; Spitter/Razorwing's clips are laser shots (`bolt`/`pulse`: CLAP laser 0.26-0.35) and `stomp_0` is a thud (92% under 120 Hz: thin on laptop speakers; so are `bigboom_0`, `rumble_0`, `thud_0`, `mine_0/2`), unit-to-clip mapping and the Pathfinder flare event not re-read. New: `mech_servo` reads as a beep, `treefall`, `knife`, `hitmetal` doubtful as named.

### 65. Rain and night ambience
Audit 4C. Rain is drawn (`FXDirector.Weather`) but silent: a rain bed driven by its intensity.
Daytime birds sing on night maps: night birds or none. The synthesised birds, wind, water and fire
are 56's. Third-party first, licence rules. Check: bed level against rain intensity in a trial, no
day bird at night. Model: Opus 5.6 medium.
Re-checked by 76 ([audio-recheck-76.md](audio-recheck-76.md), 2026-12-16): silent rain and day birds at night **confirmed** (`Birds()` has no night test); **new:** `bell_vespers.wav` carries bird chirps from ~7 s, so the night bell brings day birds itself; birds are pure FM chirps (CLAP puts radio/alarm beside bird); `fire` and `water` beds do not read as fire/water (low confidence).
From notes (2026-12-22): "No birds at night". The author asks for it too. It covers the birds seen as well as heard: `View/Fauna.cs` has no night rule, so check whether its songbirds fly on night maps and roost them.
**2026-12-23: the birds seen are 107's now** (never beside it); 65 keeps the birds heard.

## Bugs, performance, platform, maintenance

### 38. WASD panning sometimes stops (windowed)
From notes: "WASD sometimes stops working, not full screen".
In a window the WASD camera keys sometimes stop answering (focus or input state). Reproduce,
find the cause, fix.
Model: Opus 5.5 medium, start from a lead (audit 2026-12-09: RTSCamera.cs blocks WASD while Ctrl/Cmd/Alt reads pressed: a modifier stuck after Cmd+Tab (a guess, not reproduced)).

### 39. More fps without losing quality
From notes: "where to gain fps without losing quality".
Ongoing: find frame time that costs no picture quality (the bar is 33 fps since 2026-12-20, the author's card; spare frames go into
render scale). Measure on the built player with the `measure-performance` skill.
Model: Opus 5.6 high (profiling and A/B diagnosis).

### 40. Windows build
From notes: "Windows support".
Decided 2026-11-29: Windows ships too, Mono on both. Build, run and test a Windows player
(needs a Windows machine to test on), fix what is Mac-only.
Unity 6.7 (2026-12-15): Windows players link the MSVC runtime dynamically and copy
`vcruntime140.dll`, `vcruntime140_1.dll` and `msvcp140.dll` beside the exe (`PlayerSettings.Windows.copyVCRuntime`,
on by default): ship them in any zip or installer. 6.7 also fixed a Windows x64 Mono GC bug (UUM-153024).
FSR 1 stays the upscaler there (FSR 3/4 are D3D12-only and temporal: 70).
Model: Opus 5.6 medium for both parts (audit 2026-12-09: two parts: build from this Mac, then test on a host).
98 (2026-12-22) signs this build and makes its installer: this item comes before 98.
112 (a planned Linux build, 2026-12-23) needs this item's first part.
Looked (2026-12-23): Unity cross-builds a Windows player from a Mac with Mono only, IL2CPP needs a Windows host
(https://discussions.unity.com/t/why-is-there-no-windows-il2cpp-build-module-for-macos-installations-of-unity/919172): used, Mono it is.
On a Mac, DXC could not target D3D ("can only use DXC to target D3D from the Windows Editor", an empty URP project; fixed 6000.0.23f1,
https://issuetracker.unity3d.com/issues/shader-errors-in-dxc-when-building-for-windows-platform-on-a-macos-machine): used, the build log is
searched for DXC and shader errors. DirectX ignores an indirect draw's StartInstance, by design
(https://issuetracker.unity3d.com/issues/indirect-argument-startinstance-is-ignored-on-directx-when-using-rendermeshindirect): used, checked in
the grass. An unsigned game from a browser-downloaded zip gets SmartScreen; Unblock on the zip before unpacking avoids it
(https://bugnet.io/blog/how-to-fix-windows-protected-your-pc-smartscreen-warning-for-your-game): used, in the test steps. D3D12 can hitch at first
use of a pipeline and Unity's warm-up for it needs a development-build trace (https://docs.unity3d.com/Manual/shader-pso-trace-warming.html):
not used yet, the test compares both APIs first.
Parked 2026-12-23 (the author's word: among the last things), before any build or code. Known so far: the Editor has no Windows Build
Support (Mono): `unity install-modules --editor-version 6000.7.1f1 -m windows-mono` (421 MB, 1.06 GB installed) or Unity Hub, **on his
word only**, and the open Editor probably needs a restart. Read in the code, not tried: `StallCatcher` starts `/usr/bin/sample` with no
platform guard (a test tool; it catches the failure and stops); `SantaHat` asks each system's calendar in its own `#if`; no Metal-only
shader pragma; SF_Grass passes its buffer offset itself (`_SF_GrassBase`), so the ignored StartInstance does not touch it;
`ProjectSettings` lists D3D11 then D3D12 for Windows, no Vulkan.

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
Model: Opus 5.6 medium.

### 67. Let Claude "listen": a sound-judging skill
From the author (2026-12-15): is there a way or a skill for Claude Code to hear or understand sounds better? A dependency of 55
and the audio audit's items 60-65.
**Done (a82df9b, 2026-12-16):** the `sound-judge` skill (`.claude/skills/sound-judge/`, `Tools/sound_judge*.py`); its blind hit
rates are in `SKILL.md`, its findings on our sounds in [audio-recheck-76.md](audio-recheck-76.md). Not tested: Gemini's audio
understanding (the author's card, 2026-12-16: no full-screen control to attach a file, for now).
Model: Opus 5.5 high.

### 68. Faster evaluations, same results
From the author (2026-12-15, card "safe set"): cut the wall time of AI evaluations without changing what they measure.
**Done (f3713c2, fd39a33, 9e52396, f8699ba, 2026-12-16):** player Quicks the default; a pre-flight before every evaluation (a
locked screen only warns: the author's card); parity Fulls run, the rule failed on five games' spread, so Fulls stay in the
Editor (the author's card). Not picked by the author, untested: two player evals at once, skipping presentation work in
evaluations, a working `--nographics`.
Model: Opus 5.5 high.

### 69. Unity 6.7: shader variants, the player's look, baselines
From the 6.7 upgrade (2026-12-15, 1e1c012): what the upgrade session could not close.
**Done (3b05780, 2026-12-16):** shader variants recorded on 6.7, AO on/off player shots, the adaptive miss share re-read, a Full
20/20, the hardened release app verified. Records: docs/measurements.md › Game: Unity 6.7 settled in. Open: the creature glow
on the player was not shot (no probe stands a creature on screen).
Model: Sonnet 5.5 high.

### 70. Unity 6.7 rendering options: MetalFX Spatial, GTAO, AgX
New in 6.7: MetalFX Spatial upscaling, GTAO and AgX, each an A/B and the author's call on the look.
**Done (2026-12-18): all three tried, none taken** (the author's cards). They stay test flags (`View/RenderTune.cs`); FSR 1,
SSAO and ACES kept. Numbers and what was not priced or run:
docs/measurements.md › Game: Unity 6.7 rendering options; the Windows build with the MetalFX module is also untested.
Model: Opus 5.5 high.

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
Unity 7 (early 2027) moves to CoreCLR and a code-reload model; 6.7 ships the tools to prepare. Read only first; the root rule
keeps Mono on both platforms until a measured A/B says otherwise. Feeds 41's parked Unity 7 part.
**Done (f97b036, 2026-12-16):** Project Auditor's CoreCLR analysis and an experimental CoreCLR player against Mono: ~1.35x the
game speed and level fps, but other AI results, so by the author's card (switch only if faster and the same results) the eval
builds stay Mono. The player needed managed stripping Disabled and printed decimal commas. Records: docs/measurements.md ›
Game: CoreCLR eval player; the scan's working files in `Art/Source/staged/clr72/` (git-ignored).

**Plan for Unity 7** (Mono gone, the Editor on CoreCLR; Unity's notes disagree whether 6.8 or 7.0 first ships that Editor). This
is the only record of the steps; steps 2-6 have no item of their own yet:
1. **Statics:** done as item 77.
2. **Editor tooling:** move the six `[InitializeOnLoad]` registrations (`AgentInbox`, `ReloadHold`, `AgentAudio`, `UxmlLint`,
   `AuditTrials`, `FloatTrace`) to the lifecycle hooks (`OnCodeLoaded` / `OnCodeUnloading`, unsubscribing what they add),
   `AppDomain.GetAssemblies` in `AgentInbox` to `CurrentAssemblies`, and recheck `ReloadHold`'s pref and the reflection into
   Unity internals (`ResolutionTrials`, `ShaderWarmup`, `EditorThrottle`, `GameWorld`'s `NavMeshSurface`) on the first Unity 7
   Editor.
3. **Locale:** set one invariant culture at start (`CultureInfo.DefaultThreadCurrentCulture`), or make every report and bench
   parser take a comma (the author's card); without one, CoreCLR reports read differently on a non-English Mac.
4. **Stripping:** a `link.xml` keeping URP's debug display types, or stripping Disabled for CoreCLR; re-test at Low.
5. **Baselines:** every evaluation and fps record is Mono's; on the switch re-take Quick/Full ranges and fps pairs on CoreCLR
   and compare only within one runtime. Look first at the Rusher/Macro difference (floats, or a tie in a sort with equal keys:
   `GameWorld`, `GameWorld.Mech`, `ByDistance`, `Commander.ReconFire`).
6. **Builds:** `BuildMac.Build` hardcodes Mono/IL2CPP: give it the CoreCLR backend and stripping when Unity 7 arrives; check
   `Harden`'s entitlements (`allow-jit`) on a CoreCLR release app. Windows the same (a CoreCLR module per platform).
Model: Opus 5.5 high.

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
From 73's GC.Alloc capture (2026-12-16): `NavIslands.Build`, the NavMesh rebuild's source list, the banner cloth and one
Commander string allocated more than 73's two.
**Done (7427917 + 3ddcc02b8a, 2026-12-17):** `NavIslands.Build` 856 -> 373 KB a build; an own source collector into kept lists
(0 mismatches in 49 rebuilds); the compute backend's name cached. Open: the rebuild's residual (unmeasured, a few KB to 30 KB),
the banner cloth's ~397 B/frame (`Cloth` has no buffer API).
Model: Sonnet 5.5 high.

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
The author's card (2026-12-19): the AI invariants were kept only by the `reviewer`; build a check that fails on a new break.
**Done (829cfb6, 2026-12-22):** a Roslyn analyzer (`Tools/ai_invariants/`, rules SFAI1-4) run by `Tools/offline_compile.py`; it
fails only in the files a compile checks. 3 known fogged-ore leaks kept as `allow` lines (fixed by 81). Not covered: data
flow beyond a loop, events, helper methods, one payment before several orders. Rules: `Scripts/AI/CLAUDE.md`.
Model: Opus 5.5 high.

### 81. The Commander reads ore only as it last saw it
From notes (2026-12-20, the author's card on item 80's findings: "Leak, same new item"; the minor and legacy-guild reads "Allowed").
**Done (974c41d, 2026-12-22):** `MapMinedOut`, `ExpansionSite`, `ExploredOre` and `OreByFoundries` read `Perception.Ore`, each outcrop
as last seen; the three leak lines are gone from `Tools/ai_invariants/ai_invariants.txt`. With it: a side whose own income has stopped
sends what it has, a Foundry goes only where a Digger can walk, and the saving for it holds until it is pegged. Rules:
`Scripts/AI/CLAUDE.md`; every run: docs/measurements.md › AI: Diggers and their Mech. Left open: in 53. Editor Full 19/20,
1 lost to Macro, as on 2026-12-16. **The long match run dry (`LongMatchDryStallMap`, 64e0d6e) won 236 s after the last ore: accepted
as soon enough (the author's card, 2026-12-22)**, both sides fighting throughout.
Model: Opus 5.6 high, reviewer xhigh.

### 82. Fix backlog issues: drift, stale prompts, contradictions and linter gaps
Created by: **Gemini Helium** (2026-12-21). Marked **priority** by the author's request.
**Done (512a75b, 2026-12-22):** the findings of [the audit](backlog-audit-gemini-helium-1.md) fixed; `Tools/backlog.py lint`
now checks prompt hygiene, finished session-map rows, Heavy run values, Fable wording, "Done" text against the status and
parked rows, and a later stage's needs (31c) no longer block the item. 100 builds on it.
Model: Sonnet 5.5 medium.

### 83. Harden `Tools/fps_batch.py` (dry-run mutations, atomic writes, player teardown, probes, `--selftest`)
Created by: **Gemini Helium** (2026-12-21). Marked **priority** by the author's request.
**Done (9db5dad, 2026-12-22):** the audit's findings 1-6 fixed in `Tools/fps_batch.py` and 7 added as `--selftest` (41/41,
stubbed host; audit: [fps-batch-audit-gemini-helium-1.md](fps-batch-audit-gemini-helium-1.md)). `CPU_OK` and the load limits are
unchanged (the live `load1` limit is 2.0, not the 1.5 the audit names). Left open: no real player run under the new script yet, so
its new non-zero-exit taint has not met a real benchmark's exit code.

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
**Done (ec35eab, 304b467, 2026-12-22):** every live prompt has a `Relations:` line (needs, needs later, never beside,
before), by stage; `Tools/backlog.py` reads them and `lint` warns where a prompt and its item disagree (0 errors, 0 warnings
on the tree; 8 planted disagreements on copies each reported). The three rules (the line, when a garden pass is due and what
a session tidies at close, research before a prompt) are in the `backlog` skill, sections 2, 3, 5 and 7. "Research first"
was read as a rule for new and unclear items.
Model: Sonnet 5.5 · high.

### 106. The commit's compile check reads another session's AI rules table
From the author (2026-12-23): "if you found issues add them to the backlog". Found at 21's commit (46e4df4): `Tools/session_commit.py` compiles the commit with `offline_compile.py --tree`, which
judges the committed scripts by the **working tree's** `Tools/ai_invariants/ai_invariants.txt`. A peer's unfinished edit of that table failed a commit that was sound; against the committed table
it passed, and the commit had to be made with `--no-compile`, so its own check was off.
Done (b112940, 2026-12-23): `--tree REF` takes the table and the analyzer from REF, both because the analyzer parses the table (a new entry class in one alone misreads); the driver `check.py`
stays the working tree's, as `offline_compile.py` does. Without `--tree` nothing changed. A planted bad table failed `--tree HEAD` with 5 false findings before and passes now, and a staged compile
still tells of it; `controls.py` 29 of 29, `queue.py selftest` passed. Open: none.

### 112. Linux build (Ubuntu at least)
From notes (2026-12-23): "planned linux build (ubuntu az least)" (at least Ubuntu).
A Linux player of Quenchstone beside macOS and Windows: build it from this Mac, fix what is platform-bound, and the author
runs it on Ubuntu. Planned: it does not change the rule that macOS and Windows are the shipping targets until he says so.
**Decided:** Ubuntu at least (other distributions untested, not promised); he tests on a separate Linux machine (card,
2026-12-23); Mono like the other two (CLAUDE.md). Installers and signing are 98, which covers macOS and Windows only.
Looked (2026-12-23): Unity 6.7 supports the Player on Ubuntu 22.04 and 24.04, x64, OpenGL 3.2+ or Vulkan, Nvidia
proprietary or AMD Mesa driver ([system requirements](https://docs.unity.com/en-us/engine/6000.7/manual/get-started/install-and-upgrade/getting-started-installing-unity/system-requirements)):
used, the test floor. "Unity provides Linux support only for Ubuntu" ([Linux](https://docs.unity.com/en-us/engine/6000.7/manual/platform-specific/linux.md)):
used, the scope. Native Wayland needs `-force-wayland` (same requirements page): used, test the default X11 path first.
The cross-build from macOS is documented for IL2CPP
([cross-compiler](https://docs.unity.com/en-us/engine/6000.7/manual/programming-environment/scripting-backends/il2cpp/linux-il2cpp-crosscompiler.md)):
unclear whether the Mono module is offered to this macOS Editor; check in Unity Hub first. Reports of URP faults on
OpenGL that Vulkan cures ([forum](https://discussions.unity.com/t/corruption-in-scene-view-when-using-urp-in-opengl-on-linux-2022-2-3f1-2022-2-5f1-2022-2-6f1/909019), older versions):
used, put Vulkan first in the Linux graphics APIs.
The Editor has only Mac build support installed (checked 2026-12-23).
Needs 40's first part (the build menu entry and the Mac-only list).
Model: Opus 5.6 medium (like 40: a scoped build with a named check, then fixes from his test).

### 128. Code review bugs: AI sight, spatial queries, morale, leaks
From notes (2026-12-28): "search the project for possbile bugs and possible improvements. create a new backlog entry for the bugs and a new one for the improvements if found any".
Read-only code review across `Scripts/World/`, `Scripts/AI/`, `Scripts/Game/`, `Scripts/Campaign/` and `Scripts/View/` (non-UI). Each finding below was verified against the cited lines; none overlapped an existing open backlog item (`backlog.py find`).

**High**
- **Fog-of-war invariant violation (`AI/Commander.cs:1685-1699, 1323-1331, 1299`):** `SafeOreNear` iterates `w.units` up to 110 m from `home` and filters `n.dying || n.Type != UnitType.Ore || n.oreLeft <= 0` without checking `w.Visible(team, n.pos)` or using `Perception.Ore` (unlike `ExpansionSite` at line 1398). `RunMacro` step 6 (1325) does the same within 50 m of home / 25 m of an own Foundry, and step 5c (1299) reads `n.oreLeft <= 0` directly on the remembered `Unit n`.

**Medium**
- **Wrong allegiance check in Mech focus-fire (`AI/Commander.cs:3025-3033`):** checks `e.team == team` instead of `!w.AtWar(team, e.team)` when prioritizing enemy Mechs within 30 m (the adjacent non-Mech loop at 3037 and harass loop at 2422 use `!w.AtWar`). Any allied or neutral Mech would be prioritized and focus-fired.
- **Unchecked `foe.mech.design` dereference (`AI/MechBrain.cs:1025-1030`):** line 1026 null-checks `fd != null`, but lines 1028-1029 unconditionally dereference `fd.className`, `WeaponsOf(fd)` (`d.weapons.Count`), and `MechParts.Covers(fd, true)`.
- **Incomplete `Perception.Init` reset (`AI/Perception.cs:17-18, 76-100, 324-325, 426`):** `eMechAntiLight`, `eMechHpFrac`, `eMechDesignKnown` and `mechSeenFalling` are never reset on `Init()`, so a reused `Perception` instance leaks enemy Mech state into `Snap`/`Forgotten`.
- **`EnemiesNear` spatial-hash radius mismatch (`World/GameWorld.cs:1206-1219`):** `CellRange(u.pos, radius, ...)` omits the `+ 3f` used in the distance test `r2 = (radius + 3f) * (radius + 3f)`, silently missing enemies in the outer 3 m ring whose center sits in an adjacent cell.
- **`UnitsNear` omits `LargestRadius` (`World/GameWorld.cs:1225-1238`):** `CellRange(p, radius, ...)` can skip large structures (`radius` up to 5 m) overlapping `radius` when their center is outside the cell box.
- **Morale crisis counts third-party fights as dealt damage (`World/GameWorld.Morale.cs:264-268`):** in `Crisis(int t, ...)`, `else if (!Allied(l.team, t)) dealt += l.value;` inflates `dealt` on 3- or 4-way matches with losses between two other warring sides, suppressing desertion.
- **Uncollected `Texture2D` leak (`View/FogOfWarRenderer.cs:77-82, 220`):** `Awake()` creates `tex = new Texture2D(...)` and has no `OnDestroy()` to destroy it (unlike `GroundMask.cs:108-111`).
- **Uncollected synthesized `AudioClip` leaks (`View/AudioDirector.cs:162, 921-945`):** `Synthesize()` creates 12 runtime `AudioClip`s with no `OnDestroy()` to destroy them.

**Low**
- **Uncollected shell-casing `Material` and `Mesh` (`View/FXDirector.Mech.cs:128-132`):** `BuildCasingMesh()` and `new Material(debrisMaterial)` are never stored or destroyed on teardown.
- **`CmdCancelTrain` leaves `supplyUsed` stale (`World/GameWorld.cs:2038-2047`):** refunds ore immediately without decrementing `factions[team].supplyUsed` (compare `CmdTrain` at 2029-2032), so cancelling and re-queueing in the same tick can falsely fail with `"Not enough supply"`.
- **`BeginHulks` leaks `NavMeshObstacle` blockers (`World/GameWorld.Hulks.cs:27-32`):** calls `Hulks.Clear()` without calling `Destroy(h.blocker)` as `RetireHulk` (80-87) does.
- **`SightMap.FirstStop` skips trunks in the starting leaf cell (`World/SightMap.cs:389-414`):** `WallsStop` runs for the starting cell before the loop, but the trunk check only runs from `s = 1`, missing trunks in `a`'s starting cell when step 1 crosses a cell edge.
- **Action budget charged before confirming `Cmd*` success (`AI/Commander.cs:1891-1894, 1925-1928, 1959-1962`; `AI/Commander.Petition.cs:231-236`):** `Pay(2, ...)` and `Budget.Note(w.time)` run before checking whether `CmdArmoryResearch` / `CmdMechUpgrade` / `CmdMechPetition` returned `true` (and `AskRaw` pushes `askNotBefore` forward even on failure).
- **Incomplete `Commander.Init` reset (`AI/Commander.cs:236-278`):** ~30 match-state fields are not cleared on `Init()` (safe only while every match constructs a fresh `Commander`).
- **Missing `rig != null` guard (`View/PlayerController.cs:232`):** Spacebar camera-center calls `rig.CenterOn(...)` without guarding `rig != null`.
- **Unfreed static `Season.previews` `Texture2D` cache (`Game/Season.cs:94-101, 187-199`):** `ResetStatics()` does not clear or destroy cached previews under domain reload off.
- **Unsubscribed anonymous `SceneManager.sceneLoaded` listener (`View/SurfaceCacheTune.cs:157`):** dev-flag `-sfscgi` stacks a listener per play session with domain reload off.
- **Unchecked `Screen.height` division (`View/RTSCamera.cs:177`):** `distance * 1.1f / Screen.height` lacks `Mathf.Max(1, Screen.height)`.

Looked (2026-12-28): repo read-only review across `World/`, `AI/`, `Game/`, `Campaign/`, `View/`; no web lookup needed (known bug fixes).
Area notes: `Scripts/AI/CLAUDE.md`, `Scripts/World/CLAUDE.md`, `Scripts/View/CLAUDE.md`, `Scripts/Game/CLAUDE.md`.
Check: verify each fix against a targeted check (`ai_invariants/check.py` and `controls.py` for `Commander`/`SightMap`, play-mode trial for `CmdCancelTrain`/`BeginHulks`/`EnemiesNear`/`UnitsNear`/morale crisis, leak check across two scene reloads, and an Editor Quick/Full evaluation for the AI and World rule changes).
Note: touches shared files (`AI/Commander.cs`, `AI/MechBrain.cs`, `View/AudioDirector.cs`, `View/FXDirector.cs`); check `SESSION_TABLE.md` and `backlog.py parallel` before starting.
Never beside 129 (same files across `World/`, `AI/`, `View/`).
Model: Opus 5.6 · high (AI invariants, World spatial queries and morale rules, plus Editor Full gate).

### 129. Code review improvements: allocations, caching, O(N²) scan
From notes (2026-12-28): "search the project for possbile bugs and possible improvements. create a new backlog entry for the bugs and a new one for the improvements if found any".
Read-only code review across `Scripts/World/`, `Scripts/AI/`, `Scripts/Game/`, `Scripts/Campaign/` and `Scripts/View/` (non-UI). Each item below was verified against the cited lines; none overlapped an existing open backlog item (`backlog.py find`).

**High**
- **O(N²) `IncomingForce` scan (`AI/MechBrain.cs:1115-1139, 711-722`):** iterates all `w.units` and calls `DistToBase(e.pos, out _)`, which iterates all `w.units` again every `0.25f` s (`0.12f` s in combat) whenever `now - lastDefendAdvice > 45f`. Caching own buildings into a scratch list once per call reduces it from O(N²) to O(N × B).

**Medium**
- **Cache `GroundAreas` / `FootAreas` bitmasks (`World/GameWorld.cs:276-300`):** performs 3–4 `NavMesh.GetAreaFromName` string lookups per access across 36 call sites (including `Walkable` called 21 times per `CanPlace` and `Unit.Init`). Cache once instead.
- **`NearestFreeNode` scans `units` up to `2 * N + 64 * N` times (`World/GameWorld.cs:1282-1310`):** `GameWorld.OreNodes` (`World/GameWorld.Ore.cs:18`) already exists; iterate `OreNodes` and count harvester assignments in a single pass (O(OreNodes + N)).
- **Per-pass `List<Unit>` allocations in `Commander.RunMacro` (`AI/Commander.cs:358, 377-387, 813-814, 1314-1315, 1466`):** `OwnOf(UnitType.Foundry)`, `OwnHarvesters()`, `idle`, and `IncomeGone()` allocate new lists every `0.28f` s macro pass / 1 s check; reuse scratch lists like `OwnOfInto`.
- **Per-call `params` array and temp collections in `Weighted` / `BuyResearch` (`AI/Commander.cs:1783-1796, 1910-1921`):** `Weighted(params (UnitType t, float w)[])` allocates on every pick; `BuyResearch` allocates a `List` and `new[]` inside its `foreach` loop every macro pass when an Armory is idle.
- **Wasteful `Describe()` allocations inside `FindPrey` (`AI/MechBrain.cs:833-839, 1471-1496`):** calls `Describe(e.pos, 20f)` (`UnitsNear`, `new List<string>()`, string join) for every intermediate winning candidate instead of once after the loop (and even on the silent opponent Mech).

**Low**
- **Avoid `.ToArray()` on `UnitsNear` in Mech death/landing (`World/GameWorld.cs:681`, `World/GameWorld.Mech.cs:246`):** use a dedicated scratch list like `crashBuf` / `rubbleBuf`.
- **Hoist `(b2 - a2).normalized` and deduplicate `Valid(g, g.target)` (`World/GameWorld.Mech.cs:386-402`, `World/Mech/MechCore.cs:322-326`):** `Railgun` recomputes the normalized direction per unit; `TickGuns` evaluates `Valid(g, g.target)` twice on consecutive lines.
- **Unguarded `guesses[0]` in `Perception.Observe` (`AI/Perception.cs:337, 345`):** compare lines 152 and 286, which guard `guesses.Count > 0 ? guesses[0] : Home`.
- **`ScriptedOpponent.Update` allocations (`AI/ScriptedOpponent.cs:46-52, 62-63, 121, 129, 163`):** copies `w.units.ToArray()` and allocates 5–6 lists every `0.5f` s (eval/test opponent only).
- **`CampaignData.Save()` omits `SaveSeal.MarkSealed("campaign")` (`Campaign/CampaignData.cs:146, 178-182`):** inconsistent with `Season.Save()` and `AIMemory`, leaving `SaveSeal.SealedBefore("campaign")` permanently `false`.
- **`CampaignData.Sane()` doesn't write back `Clean(r.id, 16)` (`Campaign/CampaignData.cs:205`):** validates without trimming/assigning, unlike lines 219–220, 229–230, 245–247.
- **Per-key-press `List<CardAction>` allocation (`View/PlayerController.cs:256-257`):** reuse a `readonly List<CardAction>` field and `Clear()`.
- **Dev-flag resource cleanup (`View/VegetationRenderer.cs:104-108`, `Game/QuietCost.cs:244`):** destroy `-sfnograze` `foliageMaterial` in `OnDestroy()` and old `QuietCost.frame` before replacing on resize.
- **Document/allowlist `Environment.GetCommandLineArgs()` (`View/DisplaySettings.cs:58-66`):** reads Unity's `-screen-*` flags directly; worth documenting beside `DevFlags.cs:5-6` so `BuildRelease` checks remain clear.

Looked (2026-12-28): repo read-only review across `World/`, `AI/`, `Game/`, `Campaign/`, `View/`; no web lookup needed (known allocation/caching cleanups).
Area notes: `Scripts/AI/CLAUDE.md`, `Scripts/World/CLAUDE.md`, `Scripts/View/CLAUDE.md`, `Scripts/Campaign/CLAUDE.md`.
Check: measure GC allocation and frame cost with `python3 Tools/quiet_cost.py` (no regression; expect lower allocations in AI/World ticks), plus a play-mode trial for `NearestFreeNode`, `GroundAreas`, `IncomingForce`, and `CampaignData.Save`/`Sane`.
Note: touches shared files (`AI/Commander.cs`, `AI/MechBrain.cs`, `World/GameWorld.cs`); check `SESSION_TABLE.md` and `backlog.py parallel` before starting.
Never beside 128 (same files across `World/`, `AI/`, `View/`).
Model: Opus 5.6 · high (cross-file `World/` and `AI/` performance changes).

## Audits and research

### 42. Full project audit
From notes: "full audit 5.5".
A full read-only audit with Opus 5.6: code, AI invariants, rules against the README, area
notes against the code, licences, dead code. Findings become backlog items or fixes. (An
audit ran 2026-12-08 in "Game audit and improvement proposals": start from its findings.)
Model: Opus 5.6 high (read-only, its parts to parallel scouts), only what changed since the 2026-12-08 audit (audit 2026-12-09: redo after 41).
Also read [project-audit-gemini-1.md](project-audit-gemini-1.md) (2026-12-15, checked): its verdict table lists what holds; the layer leaks it found (World using View and Game, `GameBootstrap` reading `UI.MenuController`) were left for this audit.

### 43. Study ~50 RTS reviews, audit the game against them
From notes: "look at about 50 RTS reviews and audit".
Read about fifty reviews of RTS games (players' and critics'), list what players praise and
hate, and audit Quenchstone against that list. Output: a report and new backlog items.
Model: Sonnet 5.6 medium for the reads, Opus 5.6 high for the synthesis (audit 2026-12-09: fifty web reads do not need Opus).

### 44. GDPR and EU cookie law check
From notes: "check GDPR and the e-cookie law".
Check what the game and its pages store or send (saves, AI memory of the player, any web page
or store page) against the GDPR and the ePrivacy (cookie) rules; write what applies and fix gaps.
Model: Opus 5.6 medium (audit 2026-12-09: small if the game sends nothing over the network (unverified)).
Its result goes into the final review (99).
Done (e3f65d1, 2026-12-28, made with Gemini, not reviewed: 132): [gdpr-and-privacy-check.md](gdpr-and-privacy-check.md). The game's own code makes no network call and all saves stay local; the test build contacts two Unity servers at start. The release build does not (found 2026-12-31).

### 132. Review the privacy check, close its network gap
The author's card, 2026-12-31 (weekly maintenance): commit 44's check and "add a fix item". The check was made with Gemini and nobody has reviewed it.
**Smaller than the card said:** Gap 1 (Unity's own reporting at start, `config.uca.cloud.unity3d.com`, `cdp.cloud.unity3d.com`) was measured on `Builds/Quenchstone.app`, the test build. The release build is made with engine diagnostics off: on 2026-12-31 `Tools/check_release.py` found no Unity service address in it and saw no connection at the title.
To do: read the document against the code and the official texts it cites; rewrite Gap 1 and the summary for the build players get; look for connections during a match too, not only at the title; finish the privacy line for `docs/store-draft.md` and the README (Gap 3); decide by card whether the test build and a build made from the public source also stop reporting (`submitAnalytics` in `ProjectSettings.asset`, `UnityConnectSettings.asset`).
Comes before 99. Never beside 98, 127 (`Editor/BuildMac.cs`, the release texts), if the build changes.
Looked (2026-12-31): the repo only: `BuildMac.BuildRelease` and `check_release.py`'s `diagnostics` already cover the release build: used. No web search yet: the review reads the official texts.
Check: `check_release.py` on a fresh release build: 0 Unity addresses, 0 connections at the title and in a match; the same count for the test build if he wants it silent; every claim of the document traced to a file or a source.
Model: Opus 5.6 · medium (documents needing judgement, a named check).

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
Model: Opus 5.6 medium.
Added 2026-12-22: 97 (licence), 98 (signed installers) and 99 (final legal review) come before the public page goes up.
**Always free, never sold** (the author, 2026-12-22, 97): no price on the page; donations or ads would need his card first (they end the ground CC BY-NC
assets stand on). It says "source available", not "open source".
**Done (d62372c, 2026-12-23):** version 0.1.0 from `CHANGELOG.md`, the release build and its check (`Tools/check_release.py`), the store text and the steps
(`docs/releasing.md`). Left to the author: the itch.io page and the upload, after 99 and a decision on 98; the GitHub description.
Looked (2026-12-23): itch.io's "No payments" mode asks for nothing, "$0 or Donate" asks for a donation ([pricing](https://itch.io/docs/creators/pricing)): used, the steps name "No payments".
Looked (2026-12-23): a Mac archive sent without butler can lose the executable bit, and butler takes `--userversion` and tags a channel named `mac` ([itch, macOS](https://itch.io/docs/itch/integrating/platforms/macos.html), [butler](https://itch.io/docs/butler/pushing.html)): used, a `ditto` zip whose signature is checked after unzipping, and the butler line in `docs/releasing.md`.
Looked (2026-12-23): itch.io's AI-disclosure rule covers any project's generated material and wants it in the description ([guidelines](https://itch.io/docs/creators/quality-guidelines)): used in the store text.
Looked (2026-12-23): Unity 6.7 turns engine diagnostics on by default for a cloud-linked project, per build profile ([Unity](https://docs.unity.com/en-us/cloud/developer-data/configure-diagnostics-editor)): used, the release switches it off; its public switch flattens the third state, so the old one is put back by reflection.
Looked (2026-12-23): an app without a paid signature opens through Privacy & Security, Open Anyway ([Apple](https://support.apple.com/en-us/102445)): used in the read-me and on the page.

### 46. Guerrilla marketing plan
From notes: "guerrilla marketing".
A low-cost plan to make the game known: where to post (devlogs, communities, short clips),
what to show, a calendar. Nothing is posted without the author's OK.
Model: Opus 5.6 medium (audit 2026-12-09: pure writing; depends on 45, done).
Added 2026-12-22: 97 (licence) comes before this item, and nothing is published before 99.
To settle here: whether players may put videos of the game on channels that earn money (CC BY-NC on our art does not clearly allow it): a card, then a line in `LICENSE`.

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
From notes (2026-12-22): "a linem commercalra jó lehet. meg open source"; "cencek ninc commercial felhaszanalqs mehet".
**The author's card (2026-12-22), after the recheck: "Its will be always published free. No sales."** So: the game is always free and never sold; our code
under PolyForm Noncommercial 1.0.0, our art, sound, lore and docs under CC BY-NC 4.0 (`LICENSE`); CC BY-NC art and audio from outside may be used beside CC0
and CC BY, which holds only while the game earns nothing (a price, donations or ads: a card first). The project is not called open source. What was published
under MIT stays MIT for those who have it.
**Recheck (2026-12-22, read-only; nobody has heard or seen any of these in the game, so "fills a gap", not "better"):**
- What we ship: no looser licence offers a clear gain for Poly Haven's scans, JangaFX's fire, the Free Firearm library, Blender Studio's bodies or the fonts.
  Gaps: falls (25), crouched walks (26), music moods (36), creature voices (64). No CC BY wolf, fox, eagle or songbird beats Quaternius's (survey 2026-11-24).
- Made by hand: units, Mechs and buildings stay (no modular mech kit under CC BY on Sketchfab; its soldier hits look like game rips); recorded wind takes exist
  on Freesound beside our synthesised bed (56).
- Picked by the author, each noted in its item: soldier motion (25, 26), creature growls (64), doe, elk and bear (103). Not picked: Scott Buckley's music
  (CC BY 4.0, <https://www.scottbuckley.com.au/library/>; a player's YouTube video without his credit may draw a copyright claim).
- Under NC: Bandai Namco's motion set (CC BY-NC 4.0) is usable now; Ubisoft's LAFAN1 (BY-NC-ND) is not. Share-alike (0 A.D.'s art, CC BY-SA 3.0) stays out: it would bind
  our changes. Mixamo, Sonniss's GDC sounds and Quaternius's new site licence forbid passing the files on: out whatever our licence says.
**Done (91ce483, 2026-12-22):** `LICENSE`, README, register, CLAUDE.md and the Credits say so; `check_licences.py` refuses any other licence, offline too (seven planted breaches fail).
Left: the GitHub page's "open source" and its `open-source-game` topic, changed with the push that carries the new `LICENSE` (his card: yes); 46, 99, 103.

### 98. Signed downloads and installers, macOS and Windows
From notes (2026-12-22): "Verified binary for both os"; "[Windows] mac installerek. Verified. Binarik is verified (?)".
A download that both systems open without a warning. Today the macOS app is signed ad hoc and not notarised, and Windows has no
build yet (docs/building.md, `BuildMac.Harden`; SHA-256 sums are written). macOS: a Developer ID signature, notarisation and a
stapled `.dmg`. Windows: an installer and an Authenticode signature on it and on the exe, the MSVC DLLs beside it (40).
**Both need paid accounts, so the first step is a card** with the current prices and the choices (Apple's programme, a Windows
certificate or signing service, or a store that signs), read from the vendors' pages. He makes the accounts and keeps the keys:
no session ever asks for one, and none goes into the repo. A signature lessens SmartScreen's warning, it may not end it at once.
Check: on macOS `spctl --assess` accepts the downloaded, quarantined app and `stapler validate` passes; on his Windows PC
`signtool verify /pa` passes, and install, start and uninstall work. Needs 40 and 97 (done). Comes before 99 and before 45's public page. Never beside 127 (the unsigned disk image and its text).
Model: Opus 5.6 · medium.

### 99. Final licence and legal review before release
From notes (2026-12-22): "Release vegso elott egy alapos licence es jogi check meg, reviewa" (before the final release, one more thorough
licence and legal check, reviewed).
The last gate: everything that ships, read against its source page and terms: assets, fonts, packages, Unity's terms, generated
pictures, voices and sounds (each tool's terms on output), the name Quenchstone (a trademark search), the store page's claims,
the privacy result of 44 (as reviewed by 132), and the licence of 97 as shipped, credits in the game included. Checked on the built player, not only
the tree. A second, independent reading by `reviewer`. It is a careful check, not a lawyer's opinion: the report lists what a
lawyer should see.
Check: `check_licences.py` online passes; every file in the build traced to a register line; each finding fixed or on a card.
Left by 97 (2026-12-22): how far copyright, and so our licence, covers pictures made with an image model and code written by Claude; whether an outside contribution needs
a written grant to the author (none has been merged so far); store copy protection beside CC BY and CC BY-NC assets (their terms forbid it).
Needs 44 (done), 97 (done), 98 and 132. The last gate before anything is published, the public page of 45 included; 46 follows it.
Model: Opus 5.6 · high.

### 101. Every task starts with research
From notes (2026-12-22): "Minden taskot researchel kezdjunk (skill? Token erficency speed and wuality)" (let every task start
with research: perhaps a skill; judged on token efficiency, speed and quality). **Priority** (the author's word).
**Decided (the author's card, 2026-12-22):** one line in `CLAUDE.md` (Reading and context discipline), not a skill, a hook or the
prompts; depth by newness, not size; measured over the next 10 sessions (102).
**Done (d10b3b6, 2026-12-22):** the line, `Tools/look_first.py` and the baseline (docs/measurements.md, Process). Why (58 transcripts,
a thin sample): sessions already look inside the repo first (a fifth to a third of their context before the first write); what they missed was
the look outside on a new kind of work, which the author had to ask for on the Gemini skill and the graphics round. `scout` costs
~2.7M context tokens (median of 15), a `web-fetch` ~0.07M, so the line keeps `scout` for wide questions. Open: whether it pays (102).
**Made stricter (the author's card, 2026-12-23):** the line alone did not work: 31 phase 1, 32's design and 63 went without a web search. Now a line in every live
prompt and point 0 of the Definition of done; known fixes are exempt. No hook.

### 102. Does "look before you make" pay? The re-check after 10 sessions
Left by 101 (the author's card, 2026-12-22). **Not before `python3 Tools/look_first.py` counts 10 sessions since the rule** (counted anew from 2026-12-23, when 101 was made stricter; web searches now apart from scouts). Whether the research was any good:
the share of `Looked` findings marked `used`, and what they changed. Compare
its two halves (docs/measurements.md, Process, holds the baseline) and read by hand `--asks` and the `Looked` lines since (`git log -p`: commit messages and
`docs/backlog.md`'s history, since closing an item shortens them away): context before the first write, whole-session context, repair commits, how often the author had to ask for research. The rule goes if the
first, with subagents, rises over 25% in both readings (above 13.0M; `--strong` above 18.3M) and nothing else improves; 10 sessions are a hint, not proof. Ends in a card: keep, reword or drop.
**Also, from the same sessions (the author's word, 2026-12-23): do the model and effort rows hold?** One line per finished backlog session: item, model, effort, calls, cost at list prices, and the reviewer's worst finding
and effort. All of it is in the transcripts (`~/.claude/projects/-Users-sige-starforge/*.jsonl` and each one's `subagents/`): the `effort`, `message.model` and `message.usage` fields, each `message.id` counted once. The first look (the
`backlog` skill, section 4) had 8 reviewed builds, too few to rank the levels. A row that the lines speak against goes on the same card.
Check: the numbers beside the baseline in docs/measurements.md. Docs only.
Model: Sonnet 5.6 · medium (a read-only harvest and one card).

### 103. Doe, elk and bear in the wildlife
From 97's card (2026-12-22): the author picked "Doe, elk and bear" from the licence recheck. New wild animals beside the wolf, fox, eagle and songbirds, not a replacement.
Looked (2026-12-22): WildMesh_3D on Sketchfab, CC BY 4.0 by its API record: doe `b6172618aa304473a4cf7b9246c0a218` (5,216 faces, 55 clips), elk `787834f9caa2474d9f1814b807c072d7`
(7,886, 53), bear `bffc3c87d2d148ff8533e1cc8a11c9f1` (7,508, 81). Known faults (2026-11-24): face spikes in the elk's walk, a jaw that never opens on the bear, "known rigging problems"
by the author's own word. Sketchfab downloads need a signed-in account: the author's step. The procedural deer was rejected as home-made.
First a rig test in Blender (doe first) and a picture for his card, then the build: `Tools/pack_fauna.py`, `Editor/SceneAssembler.BuildFauna`, `View/Fauna.cs`, a Sketchfab rule in
`check_licences.py`, and the first CC BY entry in the register, the README, `LICENSES/` and the Credits. View only; whether they join a cheater's reckoning is his call.
Check: `FaunaTrials` with the new kinds, `check_licences.py` online, `Tools/quiet_cost.py`. Never beside 65 (`View/Fauna.cs`).
Model: Opus 5.6 · medium.

### 104. Own models for the wing units: Pathfinder, Yeoman, Douser, Wain
From the review of unfinished work (2026-12-22, the author's word "add the item"): `Editor/PrefabBuilder.cs:288-290` gives the Pathfinder and the Yeoman the Trooper's model, the Douser the Thumper's and the Wain the Hauler's, with the comment "own models: a follow-up". The wings' companies (item 51) are done; their look is not.
Looked (2026-12-22): the four are defined in `PrefabBuilder` (the `Def` rows, lines 121-127) and have no builder in `Tools/blender/build_roster.py`; the Kestrel and the Swift each have one, built from a concept sheet (2026-12-15). No concept sheet for these four exists in `Art/Source/llm/ConceptArt/`, and `docs/lore/prompts.md` has no prompt for them. Item 51 covers their doctrines and companies, not their models.
Open, for the design card: which of the four get a model of their own (the Pathfinder and the Yeoman are infantry: their own parts on the Trooper frame, or a type of their own); the wing colour and the lore of each (lore section 13 first); whether a Build 2-4 round is worth it for four models that differ from the Trooper, Thumper and Hauler by a few parts.
Design first: the lore read, a prompt for each in `docs/lore/prompts.md`, a sheet per unit (the `gemini` skill, into `Art/Source/llm/`), then a card on which get a model. Build: `build_roster.py` builders after the concept-sheet detail, Build step 2, the frames and the unit icons re-rendered. The shared parts and the infantry's second armour layer stay as they are.
Check: `check_parts.py -- <names> --against <a committed copy>` with no new flag or flush face; `ModelSheet` A against C, every model not re-materialled reads exactly 0; a picture of each unit on the author's card; `preview_model.py` for each. Triangle counts recorded in `docs/measurements.md`; `Tools/quiet_cost.py` only if a unit's count rises by more than a fifth.
Area notes: `Tools/blender/CLAUDE.md`, `Assets/StarForge/Editor/CLAUDE.md`, `Assets/StarForge/Scripts/World/CLAUDE.md`. Never beside 2, 3, 4, 10, 34, 86 (the roster round: `build_roster.py`, one Build 2-4).
Model: Opus 5.6 xhigh (the design card), Opus 5.6 · medium (the build, after the card).

### 107. Wildlife and flowers keep the hours of day and night
From notes (2026-12-23): "Eszaka ninxsnek madarak my dude. So flora and fauna should repsect day cicle" (there are no birds at night).
**The author's cards (2026-12-23):** songbirds and eagles are gone from sky and ground at night (songbirds roost, back at dawn); wolves and foxes
are the ones out at night, by day rarer and mostly resting; **new night animals too** (owls, bats, fireflies or the like, third-party); meadow flowers
and blossoms close at dusk and open at dawn, **and a few night plants open or glow faintly** (a lore check first). Trees and grass stay as they are.
Looked (2026-12-23): `View/Fauna.cs` (wolf, fox, eagle, songbirds) has no night rule. The hour is `NightPlan.Level(t)` (0 day .. 1 night; a night map
starts at 0.55 and is full night at 90 s; dawn comes only on the Night of the Quenching), read by the view as `FXDirector.NightLevel`. Wildflowers are
`SF_Grass` (petals by uv.y 2 and 3), blossom is `SF_Tree` `_Bloom`; neither reads the hour. Lore: Vesper has "the old stock: birch, spruce, wolf, fox,
eagle" and says nothing of owls, bats or glowing plants. Models, from a search only (**no licence page opened yet**): "Vampire Bat (Animated)" on
OpenGameArt, listed as CC0; "bat flying" on Sketchfab, listed as CC BY; no free owl found, only CGTrader ones (unusable).
Open, for a card before the build: which night animals (with pictures and checked licences), and which plants glow, with any line it adds to the lore.
Traps: a cheater's reckoning enlists every animal, so roosting birds must still answer it at night; the fog fairness rule in `Fauna.cs` holds for new
animals and lights too; no new alpha test, and a glow of a few pixels flickers. Birds **heard** at night stay with 65.
Area notes: View, Shaders, Editor, `Tools/blender`. Check: a trial on forced day, night and Quenching maps (`NightRules.Force`): 0 birds out at full night,
birds back after lauds, more wolves and foxes moving by night than by day, a night reckoning still enlists all; day captures of flowers unchanged against
before; a burst with no new flicker; `check_licences.py`; `Tools/quiet_cost.py`. Never beside 65, 103 (`View/Fauna.cs`).
Model: Opus 5.6 · medium (look and View code with a named check).

### 108. Santa hats at Christmas
From notes (2026-12-23): "If user is gregorian calendar: between dec 24 18:00 and end of octave of christmas: 12% of infatty wears a santa claus hat. Kust estathic change".
**The author's cards (2026-12-23):** Skirmish only, both sides, never in a Season or the campaign; no setting to turn it off.
Done (a7f4784, 2026-12-23): `View/SantaHat.cs`, on the cape's chest anchor; Observe counts as Skirmish, Diggers and creatures wear none; `-sfdate 2026-12-25T12:00` on the player previews it.
Looked (2026-12-23): [ULTRAKILL](https://ultrakill.fandom.com/wiki/Seasonal_Events) (enemies in Santa hats by the system clock, look only): used;
[MiSide](https://steamcommunity.com/app/2527500/discussions/0/604143843941646003) (a date change broke its menu): used, the date is read once a match;
[MiSide's players want a switch](https://steamcommunity.com/app/2527500/discussions/0/604144025816085245): not used, his card;
[Unity's Mono reads en-US on macOS](https://issuetracker.unity3d.com/issues/en-us-is-always-returned-when-calling-globalization-dot-cultureinfo-dot-currentculture-even-though-the-system-language-is-different): used, the system is asked for its calendar;
[a CC-BY hat](https://dustythefuzzydragon.itch.io/santa-hat): not used, an 80 MB zip; the hat is our own mesh.
Left open: the Windows calendar call is untested (no Windows PC).
Model: Opus 5.6 · medium (look and View code with a named check).

### 109. Fire that burns for real: trees, burnt buildings, men keep out
From notes (2026-12-23): "Szebb eges fizika: pl a fa ne osszemenjen egeskor. Valadi eges. Az epuleteken is egesnyom. Etc. Eges sebzi az infantryt. Az mem
gyalogool bele. Kiveve scorcher. A tankok mehetnek. Allatok is elfutnak a tuz elol" (nicer burning: a tree must not shrink as it burns; real burning; burn
marks on buildings too; fire hurts infantry, who do not walk into it, except the Scorcher; tanks may; animals run from fire too).
**The author's cards (2026-12-23):** men go round a fire; with no way round they stop at its edge until it has burnt out; one caught in it takes damage and
runs out; Scorchers and vehicles go through unhurt. Buildings: much stronger marks (soot up from where the flames stood, blackened roof and edges, scorched
ground round the walls) **and lost parts**: burnt-out roof pieces or panels missing after a long fire.
Looked (2026-12-23), the game: the shrinking has two causes: `SF_Tree.shader` pulls the burning crown toward `_CanopyCenter` (`keep`), and
`VegetationRenderer.seenCut` cuts slender trees (pine, tall broadleaf) to 35-60% as they char, put in because they stood as bare black poles 10-15 m tall.
Wildfire hurts structures only (`GameWorld.StructureFires`, `Vegetation.FireNear`); no unit takes heat. Buildings already char (`UnitView.FireSurface`,
`scorched` 0.44), too weakly for him. Animals already bolt from burning plants (`Fauna.Scan`), not from burning grass alone.
Looked, outside (search results only, no page opened): [VFire](https://www.cse.unr.edu/~fredh/papers/conf/064-vvfire/paper.pdf) gives each vertex its own ignition
time, so a plant burns part by part: used as the direction for the crown; [a tree-burn shader](https://jorisar.github.io/portfolio/posts/forestfires) scrolls
noise as a mask and dithers the leaves out: used as an option (foliage is alpha-tested already);
[NavMesh volumes](https://docs.unity3d.com/Packages/com.unity.ai.navigation@2.0/manual/NavMeshModifierVolume.html) take effect only after a rebuild: used as a trap.
**Stage a, the look (View, shaders, models):** leaves burn away where they are, no shrinking and no cut stem; the fire works through the tree; a burnt tree keeps
its trunk and limbs, and must not read as a bare pole; the building marks and lost parts; animals run from grass fires too.
**Stage b, the rule (World):** damage to men in fire, going round, waiting at the edge, running out; both sides and the AI's men by the same rule.
Open, for a card at the start of b: how much it hurts (shown as seconds to kill a Trooper), and whether creatures, Diggers, the wounded and field celebrants
count as men (proposed: yes for all).
Traps: a grass cell burns about 7 s, so no NavMesh rebuild per cell (a rebuild also takes the path from every agent crossing the tile); men going round a fire
their side cannot see would give it away; waiting must end (no unit stuck for good, "no path" is never arrival); the simulation's fire must not depend on the
preset; fire randomness stays on its own stream; a changed structure model wants its `RoofOf` row measured again; `UnitView` never writes to the `Unit`.
Beside 15 (battle damage on buildings: holes, torn plates; burn marks are here) and 7 (a Scorcher's fuel bursting: that fire hurts men too).
Area notes: World (Fire, Navigation areas), View (Fire on buildings and plants, Kept results, Fauna), Shaders, `Tools/blender`.
Check a: before/after captures of a burning pine, broadleaf and bush at five moments, with the drawn height of the burnt stem at 100% of the tree's; a building
before, during and after a long fire (gallery `5b_fire`, `5c_burnt`, `5g`-`5j`); `FireDebrisTrials.Run` within its caps; `FaunaTrials`; a burst; `Tools/quiet_cost.py`.
Check b: a new trial with burning ground across an ordered way: 0 Troopers walk in, all arrive once it is out or by the way round, none stuck; men set in a fire
lose health and are out within a few seconds; a Scorcher and a Mauler cross unhurt; then one Editor Full (heavy).
a never beside 14, 15, 17, 65, 85, 87, 103, 107; b never beside 32, 88.
Model: Opus 5.6 · medium for a (look with a named check), high for b (a World rule and NavMesh; reviewer xhigh).

### 110. Graphics improvement run: audit, then the picks
From notes (2026-12-23): "Altalon grafica es fizika inprovement run" (a general graphics and physics improvement run).
**The author's card (2026-12-23):** a graphics audit of its own, worked like 87's; physics stays in 87, and the two may share one fps pair.
Stage a, the audit (no edits): captures of every kind of view (day, night, rain; close, normal and far zoom; base, forest, water, a fight, a Mech, the menus' 3D),
each weakness named with its picture, what would mend it, its likely cost and which files; ranked by what the author would see. He picks by card. Stage b
builds the picks. Items that already own a weakness are named, not repeated (15, 17, 24, 103, 104, 107, 109).
Looked (2026-12-23), the backlog only: already tried and not taken, do not propose again: MetalFX, GTAO, AgX (70), Surface Cache GI (71). The bar is 33 fps on the
MacBook Neo, with no quality given up for fps. The outside look (how current RTS games are judged on looks) is stage a's first step.
No blocker, but the audit gains from seeing the new trees (27, done) in the game. Check: every view covered by a capture; each pick with a before/after pair; `Tools/quiet_cost.py` for the round.
b never beside 14, 15, 17, 85, 87, 107, 109.
Model: Opus 5.6 · high for the audit, medium for the picks.

### 111. UX run: audit, then the picks
From notes (2026-12-23): "UX run".
**The author's card (2026-12-23):** audit everything, he picks: menus, HUD, controls, alerts and readability, walked through as a new player and as a veteran.
Stage a, the audit (no edits): each step of both walks (first start to first win; a veteran's match by hotkeys) with what costs time, misleads or is missed, a
capture or a count (clicks, seconds, text size) as evidence, and a ranked list. He picks by card. Stage b builds the picks.
Out of scope: tooltips and first-time hints (48), the books (35), the tutorial and campaign screens being built (31). Already there: the RTS UX round
(groups, camera spots, alerts, idle Diggers) and the readability round (tactical view, far-zoom markers).
His earlier rulings hold: brief hints, no help screens; star blue, no gold accents; WASD pans, keys named as on a US keyboard; AI internals never shown.
Looked (2026-12-23), the backlog only; the outside look (RTS interface practice, accessibility guides) is stage a's first step.
No blocker, but the audit gains from seeing the campaign page (31's slice, in progress) in the game. Check: both walks covered step by step; each pick measured before and after (clicks, seconds or a
capture); `UXTrials` and `MenuTrials` still pass. b never beside 9, 31, 35, 48, 96.
Model: Opus 5.6 · high for the audit, medium for the picks.

### 114. Weekly maintenance: tools, backlog, backups, disk, licences
From notes (2026-12-23): "maintenence: Checking updatws of deependencies or our development ambient. Grooming the backlog: check for elements that stake, broken dependencies etc." (once a week; stale items).
**A repeating item: it never becomes `done`.** The author pastes the prompt once a week (his card, 2026-12-23: not a scheduled task). Each run ends in a commit whose subject starts `Weekly maintenance:`; `backlog.py deps` and `lint` say
`maintenance due` when the last one is 7 or more days old. It finds and reports; only mechanical fixes are made in the run.
1. **Updates:** `upgrade_check.py versions` (what moved here unasked), then what is newly out for each row of `Tools/versions.txt`, from the vendors' own pages: Unity patch and packages, Unity CLI, Blender, the Homebrew tools, macOS, the
   action pinned in `.github/workflows/`. A verdict each: stay, or upgrade and why. A release under 7 days old waits, unless it fixes a security hole that reaches us. Nothing is installed here: an upgrade he picks is its own session (`upgrade-dependency`).
2. **Backlog:** the garden pass (`backlog` skill, section 7): `lint` and `deps`, stale `in progress` rows, broken or finished dependencies, long-idle items, "parked until" conditions that have come true, SESSION_TABLE lines still RUNNING for a session that ended.
3. **Backup and push:** commits not on origin and their age, uncommitted files no running session owns, whether a Time Machine destination exists, what lives only on this Mac (`Art/Source`, `docs/lore/auxiliary`, the project memory). A push is his word.
4. **Disk:** free space, then the largest of `Builds/`, `Art/Source/staged/`, `Temp/`, `Logs/` and session scratch, each with size and owner. Deleting is his card, by name. Never `Library/` as routine: Unity calls that a last resort and the reimport is long.
5. **Security and licences:** Unity's advisory page, each new entry judged against our Editor version and what the game uses; `check_licences.py` with its network half (the push check runs `--offline` only).
6. **Claude's notes, when the last audit is 4 or more weeks old:** CLAUDE.md, area notes, skills and memory for rules that are stale, contradict each other or name files that are gone (`/doctor prompt-audit` if the session can run it, else by hand). Proposals only.
**Out:** game code, upgrades, fps runs and evaluations. A finding that is real work becomes a backlog item.
**Last run:** 2026-12-31 (the second; the first, 2026-12-23: commit 7981fee and this item's history). **Last notes audit:** 2026-12-23 (by hand: names of files and symbols, old rules), so the next is due from 2027-01-20.
1. *Updates:* 0 tools moved. macOS 27.3.1 still not installed (270 CVEs, first run; on 27.2.1; put off by his card). Stay: `com.unity.pipeline` 1.2.0 (object ids become text, two breaking changes, nothing we need), `com.unity.ide.visualstudio` 2.0.31 (editor project files only: with the
   next Unity upgrade), `actions/checkout` v4.4.0 (no advisory). Wait: numpy 2.6.0 (28 Dec, under 7 days). Current: Unity 6000.7.1f1, Unity CLI, Blender 5.3.1, Python, git, gh, uv, git-lfs, ffmpeg, whisper.cpp, Pillow 13.0.0 (GHSA-rr9w-vmjp-9cg9 still has no fix and does not reach us).
2. *Backlog:* lint 0 errors, 18 warnings before, 0 after; 77 live items (66), no long-idle item, none blocked by a finished one; 102 is due (`look_first.py`: 22 sessions since the rule, 10 wanted). 15, 44 and 115 closed off. Items 128, 129 and 44's check had lain uncommitted since 2026-12-28, from sessions that have ended: committed. 132 added.
3. *Backup:* 4 commits not on origin (oldest 2026-12-27), pushed; no Time Machine destination; only on this Mac: `Art/Source` 7.4 GB (6.9 after the deletion), `docs/lore/auxiliary` 3 MB, the project memory 0.5 MB. The other uncommitted files belong to the running 32b and 91.
4. *Disk:* 17 GB free (92%), `Builds/` 4.2 GB (32b's `lab-b3` 1.0 GB, in use), `Art/Source/staged/` 0.8 GB. Deleted by his card, 0.95 GB: AI traces and night benchmark of 24 Nov, menu pictures, evaluation runs of 3-9 Dec, picture copies git holds, the clones of the unused history clean-up (its script stays), `Builds/Quenchstone.zip`.
5. *Security and licences:* no new Unity advisory (Java4Shell still the newest). `check_licences.py` online: 0 problems, 0 warnings, 387 files. `check_release.py` on the release build of 2026-12-23: 0 Unity addresses, no connection at the title; its one FAIL is a `THIRD-PARTY.md` older than the tree's (build it anew before any upload).
6. *Notes audit:* not due.
**His cards (2026-12-31):** macOS and the backup: not now (ask again next run); delete, commit and push: yes; the privacy check committed, its follow-up is 132. His cadence, every two weeks, is built by 130.
**What the builds are for (he asked, 2026-12-31: are old zips kept on purpose?), so that the next run need not look again:** no. Until d62372c (2026-12-23) every Mac build wrote `Builds/Quenchstone.zip`; now only the release build makes a zip, in `Builds/release/`. Tests use `Builds/Quenchstone.app` (`-sf` runs, the monthly run),
`Builds/eval/StarForge.app` (evaluations, leagues), `Builds/lab/` (`lab.py`: its app and the `place*.app` copies), `Builds/quiet/` (`quiet_cost.py`: `anchor.app` and up to five weekly builds, kept on purpose). Keep those and the newest release; `Builds/eval/runs` older than two weeks may be offered, except runs a doc names (`20261223-211654-full`).
Looked (2026-12-23): a week is the usual wait before taking a new release ([Datadog](https://securitylabs.datadoghq.com/articles/dependency-cooldowns/)): used, the 7 days; the page gives no exception for security fixes, that part is ours.
Looked (2026-12-23): Unity's Brotli and eMudhra advisories of October name 6000.7.0b7 as fixed ([Brotli](https://unity.com/en/security/unity-brotli-decoder-vulnerability), [eMudhra](https://unity.com/en/security/unity-emudhra-compromise)), so 6000.7.1f1
should have both; neither page names it. No feed was found: used, a look every week.
Looked (2026-12-23): Claude Code's docs advise reviewing CLAUDE.md periodically and have `/doctor prompt-audit` ([memory](https://code.claude.com/docs/en/memory.md)); Addy Osmani runs his every few weeks to monthly ([post](https://addyosmani.com/blog/audit-your-agent-files/)): used, every 4 weeks.
Looked (2026-12-23): scheduled reviews get forgotten ([Unabyss](https://unabyss.com/blog/keep-claude-md-fresh), which sells a memory product): used, the due note. Closing tickets with no activity for 90 days ([checklist](https://app.manifest.ly/public/checklists/7028c04d857f83b725259738917b91be?modal=true)): not used, dropping is his card.
Looked (2026-12-23): a local scheduled task runs only with the app open and the Mac awake, and stalls on a permission prompt ([docs](https://code.claude.com/docs/en/desktop-scheduled-tasks)): not used, he starts it.
State on 2026-12-31 after the cards, to compare with (2026-12-23 in brackets): 0 tools moved (0), lint 0/0 (0 errors), 0 commits not pushed at the push (0), no Time Machine destination (none), 17 GB free, 92% full (16 GB, 93%), `Builds/` 3.8 GB (1.8), `Art/Source/staged/` 0.3 GB (0.8), licences 0 problems, 0 warnings, 387 files (0/0), 0 new advisories (1, not ours).
Check: the report has a line with a number for each part, beside the last run's; `lint` 0 errors and 0 warnings; `check_licences.py` exits 0; nothing installed, pushed or deleted without his card.
Model: Opus 5.6 medium (tools and docs needing judgement, no game code).

### 115. An order dropped when the NavMesh is rebuilt
Found by 32's build 1 (2026-12-23), not by the author: now and then a man sent somewhere stops far from it and stands until ordered again. Older than that build: `OrderTrial` on map 1000 dropped 0-3
of about 57 orders in five runs of the old code and 6, 1 and 3 in three of the new, 29-137 m short of the goal. Most fall on the tick of a NavMesh rebuild ("rebuilt 0.0s ago" in the trial's DROPPED lines).
Looked (2026-12-23): the way out is to judge by the goal `MoveTo` last asked for, not by the agent: used, to try first. `KeepGoing`'s own note says "no path" is never arrival, so the rule stays and its test changes.
Looked (2026-12-23): Recast's crowd keeps the target and replans when a path goes invalid ([DetourCrowd](https://raw.githubusercontent.com/recastnavigation/recastnavigation/main/DetourCrowd/Source/DetourCrowd.cpp)): used. 0 A.D. judges by distance to the goal and caps failures ([CCmpUnitMotion](https://docs.wildfiregames.com/pyrogenesis/CCmpUnitMotion_8h_source.html)): used. Units retrying for ever slowed 0 A.D. ([1200](https://trac.wildfiregames.com/ticket/1200)): the cap stays.
**Cause shown (2026-12-23, `NavTrials.Rebuild`, map 1000):** a rebuild landing on a path request still being worked out throws the request away (a man already on his way Unity re-paths itself: 0 taken in 20 rebuilds). Old code: 13 taken, 13 orders dropped, `agent.destination` at the man himself in all 13; every one had a goal cut off from him.
**Done (e11e503, 2026-12-25).** A Move ends at its goal; where the ground stops short of it, once two answers 2 s apart gave no other end; or when no way comes at all. Answers are counted, never requests: one thrown away by a rebuild is none, and one Unity refuses (up to ~1.3 s after a rebuild) is asked again. A man jostled at such an end ends his order too: he stayed in Move and held his fire. The author's card (2026-12-25): with no rally point set a new unit goes to ground it can reach.
Checks on the final code, map 1000: `NavTrials.Rebuild` 31 paths taken in 2 runs, 0 dropped (old code: every one); `OrderTrial` 0 dropped in 3 runs (219 orders); `StallTrial` 0 of 2,448 goals cut off, 0 dropped; Editor Full 19 of 20, 0 exceptions. Many of the old "drops" were men struck down, now counted apart.
The 1.2 s wait after a target is let go stays: the stands did not ask for it. Not seen in any trial: a new order refused while the man still walks his old way (handled in `NoteWay`).

### 116. Hills stop tower shells
From 105 (2026-12-23), the author's card: "Add a backlog item", to "Should hills protect vehicles from towers?".
Today a Sentinel's or a Mech Bay's shell that strikes the ground on its way still does its full damage to what it was fired at (`GameWorld.UpdateProjectiles`: the ground sets `hit`, and a hit without a burst damages the target
wherever it is; the same in the C++ game, `Game.cpp:888`). Soldiers are already safe behind a hill (`TowerOpen` asks for their line); vehicles are not.
**Measured by 105 (`BugTrials.TowerLines`, one AI match on map 1000, 577 s):** of 90 s with a target in reach, towers and bays spent 23.5 s, and 26 of 138 rounds, on vehicles behind ground. On maps 1000 and 1001 the ground hides about 18-19% of the
places a tank can stand in a Sentinel's reach from its gun, 8-9% from a bay's (it stands higher).
Two halves that go together: the shell ends in the hill and hurts nothing behind it; and a tower or bay gun does not aim at a vehicle its shell cannot reach, at its first pick as well as when it leaves a wall (else it fires into the hill and
stands silent for everyone else). Towers get weaker, for both sides alike: whether that needs making up (their reach, damage or price) is a card, after the numbers.
Open: whether other guns whose rounds fly at a target without asking for a line (the Spitter, the Mech's) are the same case: look first, and leave them out unless the author says so. Whether the Commander should ask for a clear view when it places a Sentinel.
Looked (2026-12-23): Warzone 2100 ended rounds that flew through the ground ([ticket 2155](https://developer.wz2100.net/ticket/2155)): used, the same fault. Beyond All Reason: low ground can block direct fire, arcing guns shoot over
([guide](https://beyondallreason.info/guide/important-knowledge-on-advanced-mechanics)): used, mortars stay as they are. Company of Heroes 2 players petitioned to have shells and ground collision removed ([thread](https://coh2.org/topic/21457/title/post/192409), only its title read): the trap to read first.
Area notes: `Assets/StarForge/Scripts/World/CLAUDE.md` (Targets; Tanks).
Check: `BugTrials.GiveWayTower`'s rise scene, whose target turns round (now each round must do its damage; then the tank behind the rise takes none and the tower stays on the wall it can hit); `BugTrials.TowerLines` on the same map, rounds at hidden vehicles near 0;
`BugTrials.Targeting` 4 of 4; one Editor Full.
Model: Opus 5.6 · high (a World rule and balance).

### 117. The Mech-Hunter strong enough for today's Mech
The author's card, 2026-12-26: "Make it stronger" (asked because a bare Mech now takes 9 of its shots, target about 6, and it loses the fight with four Troopers beside it, which it used to win). The Mech gets a bit more vulnerable: he accepted that.
Why it fell behind: the Mech's hull grew x1.45 on 2026-11-25 (his "a bit more stronger") and the lance did not follow. `RosterTrials.Hunter` now: a bare Mech in 9 shots, the fair fight (Mech-Hunter and 4 Troopers) lost with the Mech at 27-34 %; recorded before it: 6 shots at `vsMech` 8, 7 at 7, the Mech down in 11-14 s with 4-5 of 5 left.
Decided: its damage, not its price, reach or number (one a side, 75 s wait stay). Open: `vsMech` (7 in `PrefabBuilder`) also applies to the Ironclad (`UnitDef.MechLike`), which is down in 2 shots and should stay there: a factor for the Mech alone, or a number that leaves the Ironclad at 2.
What leans on it: `MechBrain` keeps out of the lance's reach and weighs `vsMech` (`EnemyDps`, `MechCore`'s target score at `vsMech > 2`); the Commander sends soldiers at a Mech-Hunter near its Mech.
Looked (2026-12-26): Company of Heroes 2 has no single unit beat its heaviest tanks, several together do ([Prima guide](https://primagames.com/eguides/company-of-heroes-2-eguide/advanced-tactics/unit-tactics/vehicles)): used, the target is the fight with four Troopers, not a duel.
Area notes: `Assets/StarForge/Scripts/World/CLAUDE.md` (The Mech-Hunter), `Assets/StarForge/Scripts/World/Mech/CLAUDE.md`.
Check: `RosterTrials.Hunter` (a bare Mech in about 6 shots, down with 4 Troopers beside it, an Ironclad still in 2, 0 errors); `AuditTrials.HunterOdds`; one Editor Full, which 118 may share.
Model: Opus 5.6 · high (balance, and the Mech's brain reads the number).

### 118. Scorcher and Thumper: weak in battle too? Do Skimmer raids pay?
The author's card, 2026-12-26: "Put it on the list": first whether they are also weak in real battles, then tune if needed.
`RosterTrials.Duels` (all 136 equal-ore pairs, one run, 2026-12-25): Scorcher 2-14, Thumper 1-13-2; in the round before the tactical combat 9-7 and 6-9. The target (every type wins some, none all) still holds.
Looked (2026-12-26): equal-cost duels are a poor measure of a unit's worth in a real fight ([Spring forum](https://springrts.com/phpbb/viewtopic.php?p=465346)): used, hence battles first. Hard counters trade best by design ([Game Developer](https://www.gamedeveloper.com/design/in-defense-of-hard-counters-in-real-time-strategy-games)): used, each is judged against what it is for.
First step, no tuning: mixed armies of equal ore, with and without the unit, against infantry in cover (the Thumper's and the Scorcher's prey), several maps; whether the AI's armies that hold them win less. Then a card with the numbers: leave, or what to raise.
Trap: the Thumper throws over cover and the Scorcher must get close; since the tactical combat a duel in the open suits neither.
**The Skimmer (the author's card, 2026-12-26: "Test its real job").** 2-13-1 in the same duels, 2-14 before the tactical combat, so weak in a fight all along and kept as a raider (75 ore, double damage to Diggers). Question here: do its raids pay? `AIReview.RaidTrial` read about one Skimmer lost for each Digger killed; measure anew, over several maps, the ore a raid costs both sides (units lost, Diggers killed, minutes of digging lost) and whether an AI that raids wins more. Nothing changes before he has seen the numbers.
Looked (2026-12-26): a raid's worth is also what it forces the other side to build and do, not only the workers killed ([Stormgate thread](https://lr.in.psf.lt/r/Stormgate/comments/1du1xzr/risk_vs_reward), search excerpt): used, digging time lost and guns built at home count too.
Area notes: `Assets/StarForge/Scripts/World/CLAUDE.md` (The other four types; Balance is measured, not guessed), `docs/measurements.md` (Wider roster).
Check: the mixed fights, before and after; `AIReview.RaidTrial` over several maps for the Skimmer; `RosterTrials.Duels` once at the end; one Editor Full, which 117 may share, only when a number changed.
Model: Opus 5.6 · high (balance).

### 119. A lone deserter falls before he fires back
The author's word, 2026-12-26: "add the lone deserter to the backlog" (found while the trials' counts of wounded men were mended, be1a063).
A deserter cut off from the camp is meant to defend his spot. In `MoraleTrials.Stranded` two enemy Troopers go at one from 18 m: over four runs (map 1000, 2026-12-25) he fired 1, 0, 0 and 1 shots (target more than 0) and was down after 3-6 s. The recorded 4-5 shots are from before 2026-10-21, so from before the tactical combat.
Likely cause, read in the code and not measured: `Unit.TickDeserter` gives him a target only once an enemy hit has raised the alarm (`GameWorld.DeserterHit`, `CampAlarm` 8 s, `AlarmReach` 30 m), so he starts to turn and aim when he is already under two rifles.
First step, no rule change: many fights instead of one, with a loyal Trooper on Hold on the same spot as the control. If the loyal man falls about as fast, the trial is out of date and only the trial changes. If the deserter alone is helpless, a card: leave it, or let him answer sooner (a near miss, or an armed enemy close by whom he sees).
Stays as it is: running, he does not stop to fight; he never fires on his own Mech (12 is about that); a hit far off does not wake him.
Looked (2026-12-26): in Medieval: Total War an army with no way out gains morale and fights harder ([fan wiki](https://forums.totalwar.org/wiki/index.php/MTW_Morale), read as a search summary only): used, a man cut off who answers fits the genre. No source found on routed men who turn and fight.
Area notes: `Assets/StarForge/Scripts/World/CLAUDE.md` (Deserters; the Morale checks), `Assets/StarForge/Editor/CLAUDE.md` (Trials).
Check: `MoraleTrials.Stranded` over at least 20 fights with the control, share of fights in which he fires (proposed target 3 of 4, confirmed on the card if a rule changes); if a rule changes also `Desert`, `PunishInterrupted`, `BugTrials.CampDrift`.
Model: Opus 5.6 · medium (one trial, one short rule).

### 120. The red Skitter hard to tell by night from far out
The author's word, 2026-12-26: "Create backlog items from your non testing related findings" (found by `ReadabilityTrials.RunTactical`).
With the tactical view held (the key that paints every unit in its side's colour), zoomed out to 150 m by night, a red Skitter reads as red in 0.57 of its pixels on stony ground and 0.59 on burnt (target 0.6 or more; 111-112 pixels in all). The other 1,006 of 1,008 cases hold. It was the weakest case before too: 0.64 on 2026-12-08.
Not known: why it fell. Changed in between: the Skitter's own body (9048cc2, 2026-12-09) and its drawn hide (f774b10, 2026-12-15). Fully held, the colour covers the unit (`SF_Tactical`, alpha 1), so its own body does not show through. A guess, not measured: the misses are its rim, which blends with the ground beside it (0.76 render scale, upscaled), and thin legs are nearly all rim; the night's blue grade then turns that mix away from red.
First step: a map of the pixels that miss (rim or middle), by night and by day, beside a red Trooper. Then the smallest cure, for every red unit alike, not for the Skitter alone.
Not this item: how it looks with the view not held (by night a Skitter hardly stands out from the ground at all, dE about 2: the art's, known since 2026-12-08), unless he wants that changed: a card once the cause is known.
Looked (2026-12-26): players know small units from far out by outline and light against dark before colour ([Team Fortress 2 and Overwatch compared](https://medium.com/@xavierck/character-readability-in-team-fortress-2-and-overwatch-68c41d454465), search excerpt): used, lightness is measured beside the colour. Supreme Commander shows symbols instead of units from far out ([Sins of a Solar Empire II forum](https://forums.sinsofasolarempire2.com/472689), search excerpt): already here (the far-zoom markers), and they show without the key.
Area notes: `Assets/StarForge/Scripts/View/CLAUDE.md` (Readability), `Assets/StarForge/Shaders/CLAUDE.md` (The tactical view).
Check: `ReadabilityTrials.RunTactical` (Editor, 152 s): 0 of 1,008 cases under 0.6, dE 30 or more; its pictures looked at; `RunMarkers` unchanged if the shared colours move.
Model: Opus 5.6 · medium (one shader or one colour table, a named check).

### 121. A squad's own smoke silences its call for aircraft
The author's word, 2026-12-26: "Dont forget to add backlog item for all new findings" (found by `TacticalTrials.Squads`, then a probe of its own).
Soldiers held down by a tank are meant to report "we need air support" (docs/gameplay.md). The call needs 8 s in contact with a heavy enemy **in sight** within 45 m (`GameWorld.Squads.Report`, `NeedAirAfter`). Pinned men throw their smoke after 4-6 s, the smoke hides the tank from them, and the call never comes.
Measured (map 1000, four Troopers 26 m before a Mauler on Hold, 25 s, men who cannot die): with their smoke grenades the tank is out of sight after 4.1-5.3 s and 0 of 3 squads called (0 of 3 again in a first run); without them it stays in sight and 3 of 3 called, after 8.3-9.0 s. The smoke was their own every time, none of the tank's. With real health two of the four fall within 3-4 s and "fall back" comes at once, as meant.
It is not dead in a real match: in two AI matches (maps 1000 and 1001, about 11 min) both sides together called for aircraft 12 and 11 times. But of all half-second looks at a squad 8 s in contact with a tank or Mech within 45 m, 18% and 23% had none of them in sight.
A cure to try: a heavy enemy the side saw in the last seconds, and whose last seen spot is within 45 m, still counts. That stays fog-fair: only what the side saw, where it saw it.
Trap: the AI hears its own side's calls and sends up to three aircraft (`Commander.HearSquad`), so this changes how it plays; the "outvalued" report waits while the air call can still come, so the two must stay in order. 85 (less smoke) changes how often it happens: whoever comes second measures again.
Looked (2026-12-26): Company of Heroes 2 made all smoke block sight, on both sides alike ([PCGamesN](https://www.pcgamesn.com/company-heroes-2-hands-smoke-gets-your-eyes), search excerpt): used, the smoke stays as it is and only the report remembers. Its players complain of squads lost with no word ([forum](https://www.coh2.org/topic/103358/title/post/798266), search excerpt): used, a report that fails when it is needed most is worth mending. No source found on calls that remember an enemy last seen.
Area notes: `Assets/StarForge/Scripts/World/CLAUDE.md` (Squads, Reports, Smoke), `Assets/StarForge/Scripts/AI/CLAUDE.md` (hearing its own reports).
Check: a part added to `TacticalTrials.Squads`: men who cannot die held by a Mauler with their smoke, at least 6 fields, target: each calls once within 12 s; a tank gone out of reach or dead: 0 calls; four against ten still "fall back" first; `Tools/ai_invariants`; the number of air calls and of aircraft sent in an AI match before and after; one Quick.
Model: Opus 5.6 · high (a World rule the AI acts on).

### 122. A light vehicle shut in by its own parked army
The author's word, 2026-12-26: "Dont forget to add backlog item for all new findings" (found by `AgentPlay.OrderTrial`, then a probe of its own).
A Skimmer standing in the middle of its own parked army and sent out alone often cannot get out. Measured (5 Maulers, 8 Troopers and 4 Skimmers sent together to open ground and stopped there; then one Skimmer at a time sent 40 m through the group, about 4 s of driving): after 20 s, 8 of 20 were not at the goal on map 1000 and 9 of 20 on map 1002, those nine with over 25 m still to go. They creep at 0.3-2 m/s, drive 10-29 m going round in the group, and two stood quite still for the whole time. In `OrderTrial` Skimmers stood 4-12 s beside a Mauler of their own on all of maps 1000-1002.
One vehicle parked in front is no trouble: past a single idle Mauler, Skimmer or a Mauler on Hold it was in 0.9-1.6 s, 12 of 12. It takes a ring of them.
Likely cause, read and not measured: units avoid each other by NavMeshAgent avoidance alone (`Unit.cs`, priorities 10 Mech, 30 Mauler, 50 men, 60 Skimmer and Skitter: the light vehicle always gives way), and nothing tells a parked friend to step aside.
First step: which of them stop it (tanks, men, other Skimmers), whether Troopers and Maulers get shut in as well, and how much room the group's places leave (`CmdMove`'s slots against the units' radii). Then a card with two or three cures and what they look like.
Out: units in a fight, on Hold or bracing (they stay where they are), Diggers (they ignore each other on purpose), enemies.
Traps: a step aside must not end or change an order, wake a defence position, break a squad or start a chain through the whole army; both sides by the same rule.
Looked (2026-12-26): StarCraft II lets a moving unit push idle friends aside, never units on hold ([pathing review](https://howtorts.github.io/2014/01/06/pathing-literature-review.html), [a rebuild of it](https://github.com/davudk/pathfinding-demo), search excerpts): used as the first cure to show. The Fertile Crescent goes round standing units and asks them to give way only when there is no other path ([devlog](https://lincread.itch.io/the-fertile-crescent/devlog/53276/improving-pathfinding), search excerpt): used as the second.
Area notes: `Assets/StarForge/Scripts/World/CLAUDE.md` (Navigation areas, Defence positions, Squads).
Check: a new trial with the case above over at least three maps: 0 of 60 over 25 m from the goal after 20 s, none standing over 1.5 s, the parked units back within 1 m of their places or no more than 3 m moved; `AgentPlay.OrderTrial` with 0 dropped; one Editor Full; the cost check (`Tools/quiet_cost.py`) if it looks for neighbours every frame.
Model: Opus 5.6 · high (a World rule for every unit, avoidance).

### 123. A move order that ends a few metres short in a fight
The author's card, 2026-12-26: "All three" (small findings of the tests, asked whether they go on the list). Found by `AgentPlay.OrderTrial`.
Now and then a Trooper's Move ends 4 to 6 m before its goal and he stands there without an order: none to two of about 80 orders a run, maps 1000-1003 (4.0, 5.1, 5.1 and 5.7 m short; two were still walking at about 1.5 m/s). 4 m is the game's own measure of having arrived. A player hardly sees it; what matters is whether the same rule can end a longer way.
Likely cause, read and not measured: `Unit.NoteWay` and `KeepGoing` end the order at the end of his way (within 1.5 m, or 4 m when others press him still) once two answers, 2 s apart, give no other end. So his way itself ended short: because the goal's ground was taken after the order (a crater, a wreck, a stone), then the end is right and the trial wrong to call it dropped; or because a short way was read as the last word while Unity planned anew.
First step: `OrderTrial` writes for each such end which branch ended it, where his way ended and what lies on the goal. Then the smaller cure: the trial counts "as near as the ground allows" apart, or the rule asks once more.
Out: how men spread at a goal, men stopping under fire (as designed), a vehicle shut in (122).
Looked (2026-12-26): when many are sent to one point only one can stand on it and the rest bunch up ([The Maestros](https://www.moddb.com/news/the-maestros-rts-group-pathfinding-movement), search excerpt): not used, `CmdMove` gives each his own place already. Nothing found on what distance other games count as arrived.
Area notes: `Assets/StarForge/Scripts/World/CLAUDE.md` (Navigation areas: a rebuild takes the path; OrderTrial and StallTrial).
Check: `AgentPlay.OrderTrial` on maps 1000-1003 (lab, about 30 s each): 0 dropped, each end short of the goal explained; `NavTrials.Rebuild` 0 dropped; `StallTrial` 0 cut off; one Editor Full only if the rule changes.
Model: Opus 5.6 · high (a World rule every order runs through; the first step may show there is nothing to change).

### 124. A thrown soldier's joints stretch for a moment
The author's card, 2026-12-26: "All three" (small findings of the tests, asked whether they go on the list). Found by `SoldierAnimTrials.Falls`.
A soldier thrown by a tank's shell can look pulled apart at a joint for a moment as he strikes the ground: 8.6, 9.1 and 10.1 cm for "Mauler, front" at 0.8-1.2 s on three runs, and once 12.1 cm for one killed crouching (limit 8 cm; 1 or 2 of 63 falls a map).
Not known: which joint (the trial gives the widest gap, not its place), and whether it shows from the match camera.
First step: the trial names the joint, and a close picture of the worst moment beside one from the match camera. Not to be seen from there: put it to the author with the pictures before anything is changed.
Here already, each found by the same trial (View notes, Ragdolls): projection at 2 cm, 24 solver steps, preprocessing off, slow push-out (1.5 m/s), arms no lighter than a third of the trunk.
Looked (2026-12-26): Unity's own list for limbs that stretch under a great force is projection, preprocessing off, more solver steps, slower push-out and no body ten times another's mass ([Ragdoll stability](https://docs.unity3d.com/Manual/RagdollStability.html), search excerpt): used already, all of it but the masses, which are to be measured (kit against forearm). So a new cure is more likely the blow itself: how fast he may strike the ground, or a smaller physics step for his first second.
Area notes: `Assets/StarForge/Scripts/View/CLAUDE.md` (Ragdolls, ground strikes, weather).
Check: `SoldierAnimTrials.Falls` on maps 1000-1002: no gap over 8 cm in 189 falls and no other miss more than before; `Rough` and `GroundLook` as before; its pictures looked at.
Model: Opus 5.6 · medium (one file, a named check).

### 125. No night reading for the Sentinel and the Mech Bay in the recognition test
The author's card, 2026-12-26: "All three" (small findings of the tests, asked whether they go on the list). Found by `ReadabilityTrials.RunTactical`.
The test that measures how well a unit stands out from the ground gives no line for the Sentinel and the Mech Bay by night ("night side none"); by day both are fine (0.97 and 0.99). So nobody knows how they read by night, and the test says nothing about it.
Known: it happened before and was laid to their renderers being swapped; since then they are gathered again at dusk, and the lines are still missing. So that was not it.
A guess, not measured: the two are the only structures with a gun, and the dusk is played at 3x to 95 s of match time with both sides' standing there. They may have destroyed each other: the test skips a dead unit without a word.
First step: count the skipped cases with why (dead, not drawn, off the picture). Then hold their fire or stand them apart, and read the two by night.
A test that leaves out a unit says NOT JUDGED for it (as the other trials since 2026-12-26), so the next gap shows by itself.
If one of the two misses its target by night, that is a finding of its own: a card, not a change here.
Looked (2026-12-26): a known fix in a trial of ours, no web search.
Area notes: `Assets/StarForge/Scripts/View/CLAUDE.md` (Readability), `Assets/StarForge/Editor/CLAUDE.md` (Trials).
Check: `ReadabilityTrials.RunTactical` (Editor, 152 s; may be the run 120 ends with): 0 cases skipped, night rows for every unit type, both buildings' colour share 0.6 or more, or the miss named; the plain mode's rows too.
Model: Opus 5.6 · medium (trial code, one cause to find).

### 126. Only the lampwarden wears white: soldiers' shirts dyed
From notes (2026-12-27): "Prologue: only lampwarden wears white, no?" Yes: the lore has the field celebrants as "the only white figures on a battlefield" (section 4, In the field).
Today the first walk breaks it: Cade, the replacements off the lift and the mender wear shirts of the same palette slot, `linen`, as the celebrants' alb (`Tools/blender/build_shirt_rig.py`, `SHIRT`; `build_celebrant_rig.py`, `LINEN`), so in the picture they are as pale as Averil.
**The author's card (2026-12-27): dye the shirts.** Soldiers out of their iron wear undyed brown-grey shirts wherever they appear (the three `ShirtRig` prefabs; later mission 11's walk uses the same ones). Not the wing's colour. The item opens with a picture for him.
In: the shirt's colour, three rigs. Out: the alb, veil and the hospital's sheets (they stay `linen`), the cut of the shirt, new figures.
Seen on the way: Averil walks in the vigil-sister's figure (`FirstWalk.cs`, `Nun`), with a cantor's red-brown cord; a lampwarden's is gold and her veil falls to the waist (lore, section 4, Vestments). Settle it in the same round, on the picture card.
Traps: the trousers and the kitbag are `canvas`, already brown-grey, so the shirt must still stand apart from them; a new palette slot goes into `sf_model.MATERIALS` and `SFMaterialLibrary` alike, and no other model may change.
Looked (2026-12-27): the game's own files only (above); a known fix, no web search.
Area notes: `Tools/blender/CLAUDE.md` (Soldiers out of their iron), `Assets/StarForge/Scripts/Campaign/CLAUDE.md` (walks on foot).
Check: `CampaignTrials.SliceWalk`, its `Temp/walk_*.png` measured: in the same light the shirts at most 60% as bright as Averil's alb, and told apart from the trousers; every other figure in white in the walk named, target none; `ModelSheet` A against C, untouched models exactly 0. The pictures go on a card.
Model: Opus 5.6 · medium (one colour, a named check).

### 127. The download says why the system blocks it
From notes (2026-12-27): "Installers: explain why its blocked by OS."
The release read-me (`docs/release-readme.txt`) gives the steps on macOS (Privacy & Security, Open Anyway) and one line of why; nobody has yet tried them on a quarantined copy (docs/building.md). The release is a zip; there is no disk image and no Windows build.
**The author's card (2026-12-27): "in the installer window too".** Four places, one short text: the read-me, the GitHub page (README), the itch.io page (`docs/store-draft.md`), and the window of a macOS disk image, whose background shows the steps. That disk image is made here, unsigned; 98 signs it later.
What the text says, in plain words: the system stops every app whose maker has not paid for a certificate and had it checked; that is the case here because the game is free; the message is not a virus found; how to open it; how to check the file (SHA-256) and where the source is. True to the letter: never "it is safe because we say so", never a hint to switch the protection off, no Terminal commands.
Windows: a later part, needs 40 (the Windows build): the text goes into the same places then.
98 (signing) takes most of the macOS warning away: if 98 is done first, this shrinks to the Windows half.
Looked (2026-12-27): macOS opens such an app through Privacy & Security, Open Anyway ([Apple](https://support.apple.com/en-us/102445), looked up for 45): used, the steps stay.
Looked (2026-12-27): players of unsigned itch.io games on macOS 15 also report "is damaged and can't be opened", with no Open Anyway (posts on itch.io, search summary only, no single post read): used, the first step tries a really downloaded copy and notes the message word for word.
Looked (2026-12-27): on Windows the warning is about reputation, not a virus found; an unsigned file starts from zero with every version, and a paid certificate no longer ends it at once ([Microsoft](https://learn.microsoft.com/windows/apps/package-and-deploy/smartscreen-reputation), search excerpt): used for the Windows text; it also bears on 98.
Area notes: `Assets/StarForge/Editor/CLAUDE.md` (Two macOS players), `docs/releasing.md`.
Check: `Tools/check_release.py` passes with the disk image in it; an app from a quarantined copy of the image shows the message the text quotes, and the steps open it (the clicks in System Settings are his, one card); the same facts in all four places; a picture of the window on the card.
Model: Opus 5.6 · medium.

### 130. Why the due weekly maintenance was not handed out
From notes (2026-12-31): "add a prio backlog item: investiage why session didnt gave me the maintanence prompt, but it was due, when i asked for backlog item."
**Priority:** first in the order of work (the author, 2026-12-31). Small.
A session asked for a backlog item did not give item 114's prompt although the weekly run was due (last run 2026-12-23). Find which session, what it was asked, what it ran and what it saw; then fix the cause so that any such question, while the run is due, gets it named first with its model, effort and prompt.
Looked (2026-12-31, repo only, a first look, the cause not yet proven): the `pm-session` skill, which answers "what next", does not mention maintenance or item 114; `backlog.py deps` and `lint` print `maintenance due` as one line apart from the ready list, and 114 is not in the order of work;
the session-start notices (`.claude/hooks/area_notes.py` `due_notices`) ask `monthly_run.py`, `quiet_cost.py` and `presence.py`, not the weekly run. Related: the same day another session, asked to "get" the run, started it instead of handing over the prompt.
**Cadence (the author, 2026-12-31):** "we should run it once in two weeks". The maintenance run goes from weekly to every two weeks: due 14 days after the last `Weekly maintenance:` commit (`MAINTENANCE_DAYS` in `Tools/backlog.py`, item 114's text and prompt, the `backlog` skill, section 7). The commit subject stays as it is, since the tool searches for it.
Check: the cause is named from that session's transcript; with the last `Weekly maintenance:` commit 14 or more days old, what a "what next" session reads puts the run first, and says nothing when it is not due (both shown by output).
Model: Opus 5.6 medium (tools and docs needing judgement, no game code).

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

**Game changes first** (the author's cards, 2026-12-23): every item that changes rules, units, Mech parts, maps,
combat, morale, fire or AI behaviour is done, then the campaign goes on. Held till then: 31c, 59, 96. The running slice
(31b) finishes and commits. Counted: 2-7, 9, 10, 12, 14, 17, 22-24, 32, 34, 53, 85, 86, 88-91, 109b, 116 and 87's rule
picks. A new item of that kind joins this list; a look, sound, UI or platform item does not.

**Order of work (a guess at the author's taste below rank 5):** 130 first (priority, the author, 2026-12-31); then 32 (its eight builds); 9 (card, then build); 34 (its three
builds). Then: 2, 3, 4, then 5, 6; 7, 12, 22 as one
morale round; 10 with 9; 23; 17, 24; 14, 53, 85, 86, 88, 89, 90, 91, 109, 116, 87. Then the rest of the campaign: 31c,
59, 96. Not game changes, so not bound by this: 36, 39, 43, 46 and the others.
Among the last things (the author, 2026-12-23): 40, and with it what needs a Windows build (98's Windows half, 112).

130 added 2026-12-31 (the author): priority, why the due weekly run was not handed out; needs nothing, blocks nothing.

**Dependencies:** 4 before 5; 31 phase 1 before the
slice; 9 before 10 and campaign Act II; 32 before 33 and Act III.

**Never in parallel (same files; one list, the prompts' `Relations:` lines repeat it):**
`AI/Commander.cs`: 2, 3, 4, 23, 32, 34, 53, 85, 86, 88;
`AI/MechBrain.cs`: 7, 9, 12, 14, 22, 32, 89;
roster (one roster session, one Build 2-4): 2, 3, 4, 10, 34, 86, 104;
MapGen and NavMesh: 5, 6, 24, 32;
`View/FXDirector.cs`: 14, 17, 34, 85, 87, 109, 110;
`View/AudioDirector.cs`: 60, 61, 64, 65, 113;
menu and UI files: 9, 35, 48, 96, 111;
61 with 62; 92 with 22 (celebrants); 93 with 95 (Build steps 1-2);
88 with 90 (combat and morale files);
113 never beside 9b (the view from behind the Mech);
34 never beside 9, 48, 111 (`UI/HUDController.cs`);
117 never beside 118 (`Editor/PrefabBuilder.cs`); 120 never beside 110b (shaders);
53 never beside 7, 9, 12, 14, 22; 85 never beside 10; 2 never beside 17; 5 never beside 2, 3, 4, 10, 34, 86;
103 never beside 65 (`View/Fauna.cs`);
107 never beside 65, 103 (`View/Fauna.cs`);
109a never beside 107 (`SF_Tree`), 65, 103 (`View/Fauna.cs`); 109b never beside 32, 88 (World rules);
110b never beside 107 (shaders);
119 never beside 12 (`World/Unit.cs`, the deserters);
121 never beside 34, 85, 88 (`World/GameWorld.Squads.cs`, smoke); 122 never beside 12, 119, 123 (`World/Unit.cs`), 32 (World rules); 123 never beside 12, 119, 122 (`World/Unit.cs`), 32 (World rules);
124 never beside 110b (`View/UnitWreck.cs`, `View/SoldierFall.cs`); 125 never beside 120 (`Editor/ReadabilityTrials.cs`);
127 never beside 98 (`Editor/BuildMac.cs`, the release texts); 132 never beside 98, 127 (the same);
128 never beside 129 (`World/`, `AI/`, `View/` code-review fixes).
A change to the seed-1000 map (24; the new trees are in, 91910c1) invalidates fps and evaluation baselines: re-take
them once after 24. The design of the alliances keeps that map as it is.

**Merges and drops:** 30 is merged into 31 (campaign phase 2); 11 is built in 31 phase 1's session as a `MatchRules`
switch (still shown on the setup screen); 13 into 8; 10 into 9's round;
14 is cut to part (b); 42 is a delta audit (41 done); **the garden card of 2026-12-19 merged 13 into 8 and 30 into 31 and kept 11 and 46 separate (do not ask again)**; 33 and 37 are parked (33 as a
feasibility note until 32 is done).

**Author's answers by card, 2026-12-09** (the design cards are settled; build the item to these):

- **4 Engineer:** takes orders (right-click a unit or structure to repair it); the AI must use the same orders. Note: the guild Diggers take none, so this is a deliberate difference.
- **5 Field works:** cover first (sandbags, trenches); bridges and ramps after.
- **6 Hover units:** the hover units **and the Mech** may cross deep water (opens base-connectivity and NavIslands cases: check them).
- **9 Mech mode:** the player's Mech inside a full match, won by the normal rule (not a duel, not waves).
- **11 Matches without Mechs:** what counters Ironclads without a bay is decided later (with the campaign setup screen).
- **14b Smoke:** the Mech spots for its side through smoke (feeds `Sees`).
- **17 Dogfights:** rules too, not look only (needs a Full evaluation and AI changes).
- **23 Walls:** walls with gates; the AI builds only where lanes stay open.
- **22b Wounded Scorchers:** other infantry sometimes carry a wounded Scorcher, but far less than they carry other infantry; lampwardens (celebrants) never; fellow Scorchers do. The reason is dislike, not fear of fire (lore: the flame-troops are called lamplighters, "not kindly": `docs/lore/starforge-lore.md`, the flame-troops line). Build 22a (celebrant steadies soldiers) and 22b to this.
- **33 Multiplayer:** a feasibility note only, after 32; no build.
- **37 Own music:** parked until the author has time to listen.
- **34 Research:** back in the order by his card, 2026-12-23; designed the same day ([design](research-design.md)), three builds left.
- **40 Windows:** the author has a Windows PC to test on; cross-build here, give him the test steps.
- **45 A normal game:** an itch.io page, version 0.x.
- **46 Marketing plan:** after 45 (done).

**Still needs the author's card:** none of the audited items.

**Added 2026-12-15:** 60-65 from [audio audit 1](audio-audit-1.md) (unverified Gemini findings:
verify before acting). One at a time on `View/AudioDirector.cs` (60, 61, 63, 64, 65; 62 is assets
and `Tools/make_audio.py`, free beside them except 61). 62 takes its new tracks through 36; 64 and
65 overlap 56; 63 comes before 55's voices reach the game.
66 added 2026-12-15 from the checked [project audit](project-audit-gemini-1.md); its other true findings were already covered (32, 40, 45, 49) or decided.
81 added 2026-12-20 (the author's card on 80's findings): the Commander's fogged ore reads (done).
83 added 2026-12-21 (Gemini Helium, **priority**): `Tools/fps_batch.py` audit findings in [fps-batch-audit-gemini-helium-1.md](fps-batch-audit-gemini-helium-1.md); single Tools script only, free beside game-code items.
85-100 added 2026-12-22 (the author's notes and his cards of that day); the same notes also extend 4, 10, 21, 23, 55 and 65.
Order among them: 97 (done) before 98 before 99, all before 45's page goes public; 31 phase 1 before 96's build.
101 added 2026-12-22 (the author): every task starts with research; docs and skills only, free beside game-code items. 97 and 101 (both done) were his priorities of that day.
102 added 2026-12-22 (101's session, from the author's card): the re-check of 101's rule after 10 sessions; docs only, free beside game-code items.
103 added 2026-12-22 (the author's pick on 97's card): new wild animals under CC BY 4.0; opens on his download of the models.
104 added 2026-12-22 (the author's word, from the review of unfinished work): own models for the wing units (Pathfinder, Yeoman, Douser, Wain) instead of the Trooper, Thumper and Hauler kits; design first (a card), then the build. Never beside the roster round (2, 3, 4, 8, 10, 34, 86).
105 and 106 added 2026-12-23 (the author's word, what 21 and its Targeting follow-up left open): both done.
107 and 108 added 2026-12-23 (the author's notes and his cards of that day): neither needs another item; 107 takes the birds seen at night from 65, which keeps the birds heard.
109, 110 and 111 added 2026-12-23 (the author's notes and his cards of that day): none needs another item. 110 may share one fps pair with 87. 110's audit gains from the new trees (27), 111's from the campaign page (31's slice); neither waits.
112 added 2026-12-23 (the author): a planned Linux build, Ubuntu at least; needs 40's cross-build; among the last things (the author, the same day).
113 added 2026-12-23 (the author): effects only in the third-person view (ringing ears after a blast); needs 28 (done); a card first. A look and sound item, not a game change.
114 added 2026-12-23 (the author): weekly maintenance, a repeating item that is never `done`; needs nothing, blocks nothing; docs and checks only, free beside game-code items.
115 added 2026-12-23 (found by 32 build 1): an order dropped at a NavMesh rebuild; needs nothing, blocks nothing; wants one Editor Full.
116 added 2026-12-23 (the author's card, from 105): hills stop tower shells; needs nothing, blocks nothing; wants one Editor Full, which 115 may share.
117 added 2026-12-26 (the author's card): the Mech-Hunter's lance raised to match the stronger Mech; needs nothing, blocks nothing; may share one Editor Full with 118.
118 added 2026-12-26 (the author's card): whether the Scorcher and the Thumper are weak in battle, then tuning; needs nothing, blocks nothing; may share one Editor Full with 117.
119 added 2026-12-26 (the author's word): a lone deserter falls before he fires back; needs nothing, blocks nothing.
120 added 2026-12-26 (the author's word, from the picture tests): the red Skitter hard to tell by night from far out; needs nothing, blocks nothing. A look item, not a game change.
121 added 2026-12-26 (the author's word, from the tests): a squad's own smoke silences its call for aircraft; needs nothing, blocks nothing.
122 added 2026-12-26 (the author's word, from the tests): a light vehicle shut in among its own standing units; needs nothing, blocks nothing; may share one Editor Full with 117 or 118.
123 added 2026-12-26 (the author's card, from the tests): a Move that ends 4-6 m short; needs nothing, blocks nothing; small, may end with the first step.
124 added 2026-12-26 (the author's card, from the tests): a thrown soldier's joints stretch for a moment; needs nothing, blocks nothing; small, may end with the first step.
125 added 2026-12-26 (the author's card, from the tests): the recognition test reads nothing by night for two buildings; needs nothing, blocks nothing; may share one run with 120.
126 added 2026-12-27 (the author's note and card): soldiers' shirts dyed, so that only the lampwarden wears white; needs nothing, blocks nothing. A look item, not a game change.
127 added 2026-12-27 (the author's note and card): the download says why the system blocks it; needs nothing, its Windows text waits for 40; never beside 98. His notes of that day also extend 34 (models, build 3) and 85 (smoke).
128 added 2026-12-28 (code review): possible bugs found across `World/`, `AI/`, `Game/` and `View/`; needs nothing, blocks nothing; never beside 129.
129 added 2026-12-28 (code review): possible improvements (allocations, caching, O(N²) scan, hygiene) across `World/`, `AI/`, `Game/`, `Campaign/` and `View/`; needs nothing, blocks nothing; never beside 128.
132 added 2026-12-31 (the author's card, from 114): the privacy check reviewed; needs nothing, comes before 99; never beside 98, 127.
Models and efforts, 2026-12-22 (the author's cards, for 5.6): builds one level down, design stages xhigh (32 and 34 stay max), ultracode sweeps replaced by Opus high with `scout` subagents, 56 to Sonnet 5.6 medium; reviewer rules unchanged. Recalculated the same day on his word (quality where it is worth the tokens): every row that was Sonnet high, and 60, 63 and 64, run on Opus 5.6 medium. Basis and when to raise a row: the `backlog` skill, section 4. Fable is not used (his word, the same day). Checked again 2026-12-23 against Anthropic's guides and the 5.6 sessions so far (his word): 31's levels and 87's audit to high, 62 from Sonnet to Opus medium, 32b's builds 2 and 5 to 8 from xhigh to high; the rest stays.
