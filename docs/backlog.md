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
  (one Editor, one working tree).
- Every item still goes through the project's rules: licences for anything from outside, lore
  canon (a lore change needs the author's OK), the AI invariants, verification and the
  Definition of done.

## Index

| # | Feature | Area | Status | Model · effort · ultracode |
|---|---|---|---|---|
| 1 | Drones (three kinds) | Units | done (already in the game, per the author 2026-12-08) | Opus 5.5 · high · no |
| 2 | Heavy bomber | Units | open | Opus 5.5 · high · no |
| 3 | Light tank | Units | open | Opus 5.5 · high · no |
| 4 | Engineer: repairs vehicles and structures | Units | open | Opus 5.5 · high · no |
| 5 | Field works: bridges, ramps, cover, trenches | Units / World | open | Opus 5.5 · xhigh · no |
| 6 | Hover units cross deep water | Units / World | open | Opus 5.5 · xhigh · no |
| 7 | A Scorcher's fuel can burst when hit | Units | open | Opus 5.5 · high · no |
| 8 | Mech-Hunter Programme needs a Mech Bay and an Armory | Units | open | Sonnet 5.5 · medium · no |
| 9 | Mech mode: fit your own Mech | Modes | open | Opus 5.5 · max (design), high (build) · no |
| 10 | Many more Mech parts | Mech | open | Opus 5.5 · high · no |
| 11 | Matches without Mechs | Mech | open | Opus 5.5 · high · no |
| 12 | Deserters answer the Mech | Mech | open | Opus 5.5 · high · no |
| 13 | Mech and opponent weigh enemy Mech-Hunters | AI | open (check first) | Opus 5.5 · xhigh · no |
| 14 | Smoke: counterplay and less of it | Combat | open | Opus 5.5 · xhigh · no |
| 15 | Visible damage on structures, vehicles, soldiers | Look | open | Opus 5.5 · high · no |
| 16 | Missed rounds mark the ground | Look | open (check first) | Sonnet 5.5 · high · no |
| 17 | Better air dogfights | Combat | open | Opus 5.5 · high · no |
| 18 | Fire starts less often, spreads the same | World | done (already in the game, per the author 2026-12-08) | Sonnet 5.5 · medium · no |
| 19 | Burning buildings look better | Look | open | Opus 5.5 · high · no |
| 20 | Explosion debris falls with weight | Look | open | Sonnet 5.5 · high · no |
| 21 | Field hospital does not block paths | World | open | Opus 5.5 · high · no |
| 22 | Celebrants lift morale; comrades shun wounded Scorchers | World | open | Opus 5.5 · high · no |
| 23 | Walls, and an AI that builds in good places | AI / World | open | Opus 5.5 · xhigh · no |
| 24 | More natural cover and ruins on the map | Map | open | Opus 5.5 · xhigh · no |
| 25 | Better death animations | Look | open | Opus 5.5 · high · no |
| 26 | Layered soldier animation (aim over legs) | Look | open | Opus 5.5 · high · no |
| 27 | Better-looking trees | Look | open | Opus 5.5 · high · no |
| 28 | Third-person cinematic view (beta) | Modes | open | Opus 5.5 · high · no |
| 29 | Cutscene: walk a Trooper, drive a Mauler | Modes | open | Opus 5.5 · high · no |
| 30 | Tutorial as the first mission | Modes | open | Opus 5.5 · high · no |
| 31 | Campaign (27 levels) | Modes | in progress (design written 2026-12-08, decided 2026-12-09: [docs/campaign/](campaign/campaign-design.md); build not started) | Opus 5.5 · max (design), high (levels) · no |
| 32 | 2 v 2 and four-player maps, allied Mechs | Modes | open | Opus 5.5 · xhigh · no |
| 33 | Multiplayer (several modes) | Modes | open | Opus 5.5 · max (design), xhigh (build) · no |
| 34 | Research: a research house and research points | Rules | open | Opus 5.5 · xhigh · no |
| 35 | The books readable in the game | Content | open | Sonnet 5.5 · high · no |
| 36 | More music (third-party) | Audio | open | Sonnet 5.5 · medium · no |
| 37 | Own music: LilyPond score, MuseScore 4 render | Audio | open (experiment) | Opus 5.5 · high · no |
| 38 | WASD panning sometimes stops (windowed) | Bug | open | Opus 5.5 · high · no |
| 39 | More fps without losing quality | Performance | open (ongoing) | Opus 5.5 · xhigh · no |
| 40 | Windows build | Platform | open | Opus 5.5 · high · no |
| 41 | Engine and tool upgrades | Maintenance | open | Sonnet 5.5 · high · no |
| 42 | Full project audit | Audit | open | Opus 5.5 · xhigh · **yes** |
| 43 | Study ~50 RTS reviews, audit the game against them | Research | open | Opus 5.5 · high · **yes** |
| 44 | GDPR and EU cookie law check | Compliance | open | Opus 5.5 · high · no |
| 45 | A normal game, not an experiment | Release | open | Opus 5.5 · high · no |
| 46 | Guerrilla marketing plan | Release | open | Opus 5.5 · high · no |
| 47 | Project-manager session and backlog workflow | Process | open | Opus 5.5 · high · no |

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
Model: Opus 5.5 high (flight rules exist for the Swift; AI must build and answer it).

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
Model: Opus 5.5 high.

### 5. Field works: bridges, ramps, cover, trenches
From notes: "Engineering team. Build bridges, ramps, covers etc. Dig trenches".
The engineers of 4 change the ground: a bridge over deep water, a ramp up a terrace, sandbag
cover, trenches soldiers fight from. Each changes the NavMesh, sight and the cover rules.
Depends on 4. Area notes: World (navigation: never read "no path" as arrival), MapGen.
Model: Opus 5.5 xhigh: NavMesh rebuilds and cover rules break silently.

### 6. Hover units cross deep water
From notes: "hover stuff can go over water".
Today the Skimmer and the Wraith-legged Mech skim only shallows; deep water stops everyone.
Let hovering machines cross deep water (a NavMesh agent type or area for them).
Model: Opus 5.5 xhigh (NavMesh areas, every hover pathing case).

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
the unit asset and the README.
Model: Sonnet 5.5 medium (a data rule and its mentions).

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
Model: Opus 5.5 max for the mode's design, high for the build (UI plus MechDesign; balance check
with the Mech duels).

**The author's word (2026-12-08): built before the campaign (31); the player controls the Mech and
picks the order and the parts.** The campaign also needs the Mech steered by the player inside an
ordinary field with a staff beside him, and nothing in the saddle that makes the core's lines an
"inner voice" (campaign design, R5, R25). **Decided 2026-12-09 (cards):** the Mech can be steered also inside an ordinary field, entered and left mid-match with the staff commanding the rest; one knight to one Mech and core, as the lore has it; in the campaign the knight's order is fixed (the Iron Lantern), not chosen.

### 10. Many more Mech parts
From notes: "much more Mech parts".
More weapons, utilities, locomotion and frames for the draw (and for 9). Each part needs its
model or mount, its rules, the order weights and a duel check.
Model: Opus 5.5 high.

### 11. Matches without Mechs
From notes: "Mech switch-off".
A setting on Operation setup (and for Observe) that plays a match with no Mech Bay and no Mech.
The AI's bay, upgrade and "their Mech" logic must stand down cleanly.
Model: Opus 5.5 high (AI paths that assume a bay).

### 12. Deserters answer the Mech
From notes: "Mech destroys deserters as a low-priority task. They fight or run again."
The verdict and the hunt exist; today the deserters never fire on the Mech. Let them answer:
some fight back, some break and run again (a new spot, out of its reach).
Model: Opus 5.5 high.

### 13. Mech and opponent weigh enemy Mech-Hunters
From notes: "Mech-Hunter: AI take account".
**Check first** whether this is done: the Commander trains Mech-Hunters, but whether the
Mech's AI keeps away from enemy hunters and the Commander answers them (screens its Mech,
targets the hunters) was not found. Close the gap if there is one.
Model: Opus 5.5 xhigh (AI invariants, MechBrain).

## Combat and the battlefield

### 14. Smoke: counterplay and less of it
From notes: "smoke should have some counter: have them shoot the area"; "Mech sees through
smoke"; "less smoke".
Already there: firing for a few seconds at where a lost enemy was last seen. New: (a) area fire
into a smoke screen enemies are known to be behind; (b) the Mech's sensors see through smoke;
(c) less smoke overall (the View notes say cut what moving units give off, never what blasts
and fires make). Sight rules: AI invariants (`Sees`/`Visible`).
Model: Opus 5.5 xhigh (Perception and sight).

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
Model: Sonnet 5.5 high.

### 17. Better air dogfights
From notes: "cool dogfight (air)".
Air-to-air fights that look like dogfights: turning chases, overshoots, tracers, a plane
breaking away hurt. Swift against Kestrel and Razorwing first.
Model: Opus 5.5 high.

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

### 22. Celebrants lift morale; comrades shun wounded Scorchers
From notes: "celebrants don't go to wounded Scorchers [done]. Others are reluctant too (but other
Scorchers are not). Celebrant morale boost."
Done already: celebrants never tend a Scorcher, and they keep out of live fights. New: (a) a
celebrant near soldiers steadies them (less pinning, freezing and desertion); (b) other soldiers
are reluctant to help a wounded Scorcher, fellow Scorchers are not. The meaning of (b) is read
from a short note: confirm with the author before building it.
Model: Opus 5.5 high (morale rules, wounds).

### 23. Walls, and an AI that builds in good places
From notes: "AI should build in good places, thought through, wall".
A wall structure (player and AI), and an AI base layout that is planned: towers covering the
approaches, production behind, walls across chokepoints. Note the open AI trace (Garrison and
Workshop "no spot" at team 1's inner ring) in the AI area notes.
Model: Opus 5.5 xhigh (Commander placement, NavMesh).

### 24. More natural cover and ruins on the map
From notes: "natural cover, ruins, not random walls".
Some ruins exist (farmhouse ruins, the ruined twin cloisters). New: more natural cover the
soldiers can use (rock outcrops, fallen trunks, hedges, banks) and ruins placed where they make
sense, never walls scattered at random. Changes go in `MapGenerator`; keep base connectivity
and the grove check.
Model: Opus 5.5 xhigh (MapGen, connectivity).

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

## Modes and content

### 28. Third-person cinematic view (beta)
From notes: "You can assume control (not the Mech)... TPS/FPS? (Mech mode switch TPS/RTS/FPS)";
"TPS only cinematic and beta (no graphics change, no fps cap)".
**The author's call (2026-12-08): only a third-person cinematic camera, not control.** The camera
follows a chosen unit from behind (not the Mech); the unit keeps fighting by its own judgement and
your orders as before; no first person, no taking over. It is marked beta or experimental in the
game (a label on the setting or key). No graphics change and no fps cap in that view. Exit back to
the RTS view at any time and when the unit dies. Note: an empty, stale worktree
`.claude/worktrees/player-unit-switching-tps-fps-322d51` (at 855e7c2, no changes, no session found)
was made for the older control idea; the project's rule is no worktrees, so start in the main tree.
Model: Opus 5.5 high (camera, fog and input; no AI change).

### 29. Cutscene: walk a Trooper, drive a Mauler
From notes: "one cutscene where you can walk with a Trooper and drive a Mauler (TPS), or a cutscene type".
A short playable (or scripted) scene in third person. 28 is a camera only, so walking and driving
here need their own controls (or a scripted scene on 28's camera): settle which when it starts.
Model: Opus 5.5 high.

### 30. Tutorial as the first mission
From notes: "tutorial is the first mission, and the game should tell you it would be good to do it".
A guided first mission teaching the controls and the world, with a prompt on first start
(dismissable). Hints stay brief tooltips at the control (the author's rule); the tutorial
teaches by doing. Also the campaign's first level (31).
Model: Opus 5.5 high.

### 31. Campaign (27 levels)
From notes: "campaign"; "20 campaign levels + tutorial (2 bonus levels) (3 levels mutually
exclusive), so 26 levels total". **The author's call (2026-12-08): at least 27**: the tutorial,
twenty main levels, two bonus levels and four that exclude each other (four finales: the player
plays one). Story from the lore (canon; section 11's questions stay unanswered). Needs saves of
campaign progress and a cheat gate (no cheat in it). Uses Mech mode (9) and 2 v 2 (32), which
are built first, and the walks of 28 and 29; the tutorial is 30.
**Design (proposal, 2026-12-08): [campaign/campaign-design.md](campaign/campaign-design.md)**
(structure, rules, technology, production, the author's decisions), with the story bible, the 27
mission sheets, sample scripts and the research record beside it. Its fourteen decisions were
answered and its lore additions approved on 2026-12-09 (cards); the lines are in the lore.
Model: Opus 5.5 max for the campaign design, high per level.

### 32. 2 v 2 and four-player maps, allied Mechs
From notes: "4-player map, friendly (2v2): Mechs talk to each other, can use an ally's Mech Bay;
one notch weaker, so the player still matters"; "not only blue and red, because coop 4 is coming".
Four sides on a bigger map, two allied pairs. Allied Mechs coordinate, may be mended at an
ally's bay, and each is a little weaker so the player stays the deciding force. The four wing
colours exist. Was set aside as "not to be started unasked": start only on the author's word.
Model: Opus 5.5 xhigh (AI teams, map generation for four).

**The author's word (2026-12-08): built before the campaign (31), which uses it from its third
act.** The campaign asks whether this delivers general alliances (three-sided and four-way fields)
or fixed pairs only, and needs base positions as a generator input (campaign design, R10, R17 and
decision 7). **Decided 2026-12-09 (card): general alliances**, teams as a per-side setting, so three-sided and four-way fields work as well as 2 v 2.

### 33. Multiplayer (several modes)
From notes: "Campaign. Multiplayer."; "multi of several kinds: Mech, 4 players etc."
Online play: 1 v 1, 2 v 2 (32), co-op against the AI, a Mech mode. Needs a deterministic or
server-authoritative simulation, lobbies, and the cheat off.
Model: Opus 5.5 max for the design (netcode choice), xhigh for the build.

### 34. Research: a research house and research points
From notes: "research house"; "researcher that makes research points, buy from those and money";
"Research?".
A research building where researchers produce research points; technology costs points plus
ore. Settle how it sits with the Armory's upgrades (replace, extend, or a separate tree) and
teach the AI to use it.
Model: Opus 5.5 xhigh (economy, AI, balance).

### 35. The books readable in the game
From notes: "the books should be readable in the game".
The Three Books of the Readings (`docs/lore/the-three-books.md`) and other canon texts readable
in the Field manual next to the Chronicle, Old Language with its Vulgar reading.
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
Model: Opus 5.5 high.

## Bugs, performance, platform, maintenance

### 38. WASD panning sometimes stops (windowed)
From notes: "WASD sometimes stops working, not full screen".
In a window the WASD camera keys sometimes stop answering (focus or input state). Reproduce,
find the cause, fix.
Model: Opus 5.5 high (input focus bugs are elusive).

### 39. More fps without losing quality
From notes: "where to gain fps without losing quality".
Ongoing: find frame time that costs no picture quality (the bar is 35 fps; spare frames go into
render scale). Measure on the built player with the `measure-performance` skill.
Model: Opus 5.5 xhigh (profiling and A/B diagnosis).

### 40. Windows build
From notes: "Windows support".
Decided 2026-11-29: Windows ships too, Mono on both. Build, run and test a Windows player
(needs a Windows machine to test on), fix what is Mac-only.
Model: Opus 5.5 high.

### 41. Engine and tool upgrades
From notes: "Blender update"; "Unity 7?".
Finish the Unity 6000.6.12f1 follow-ups (version strings in docs and tools, baselines, a
recompile and trial pass); evaluate Unity 7 when it is out (what breaks, what it gains); update
Blender and re-run the headless model pipeline.
Model: Sonnet 5.5 high (follow-ups); Opus 5.5 high for the Unity 7 evaluation.

## Audits and research

### 42. Full project audit
From notes: "full audit 5.5".
A full read-only audit with Opus 5.5: code, AI invariants, rules against the README, area
notes against the code, licences, dead code. Findings become backlog items or fixes. (An
audit ran 2026-12-08 in "Game audit and improvement proposals": start from its findings.)
Model: Opus 5.5 xhigh, **ultracode yes** (read-only sweep, splits by area).

### 43. Study ~50 RTS reviews, audit the game against them
From notes: "look at about 50 RTS reviews and audit".
Read about fifty reviews of RTS games (players' and critics'), list what players praise and
hate, and audit Quenchstone against that list. Output: a report and new backlog items.
Model: Opus 5.5 high, **ultracode yes** (independent web reads).

### 44. GDPR and EU cookie law check
From notes: "check GDPR and the e-cookie law".
Check what the game and its pages store or send (saves, AI memory of the player, any web page
or store page) against the GDPR and the ePrivacy (cookie) rules; write what applies and fix gaps.
Model: Opus 5.5 high.

## Release and process

### 45. A normal game, not an experiment
From notes: "not experimental" (the author, 2026-12-08: "the project is not an experiment
anymore, but a normal game").
Put it on a product footing: version numbers and a changelog, a release build without the `-sf`
test flags, a downloadable build, a store page from `docs/store-draft.md`, and README / repo
description wording that presents a game, not a tech demo.
Model: Opus 5.5 high.

### 46. Guerrilla marketing plan
From notes: "guerrilla marketing".
A low-cost plan to make the game known: where to post (devlogs, communities, short clips),
what to show, a calendar. Nothing is posted without the author's OK.
Model: Opus 5.5 high (writing, research).

### 47. Project-manager session and backlog workflow
From notes: "agile-ish / WIP 2. No orchestrator. PM session: other sessions message it twice,
at start and end. It replies first with details on other sessions, advises what to pick up next,
maintains the backlog. Fable design backlog. No need to split things too finely."
A PM session replaces the orchestrator: work in progress capped at two sessions; each session
messages the PM when it starts and when it ends; the PM answers with what the others are doing,
suggests the next item from this file and keeps it current; items stay coarse. Also a design
backlog (the note names Fable). This file is its first piece.
Model: Opus 5.5 high.

---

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
