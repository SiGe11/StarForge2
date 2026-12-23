# KEEP THE NINTH: single-player campaign design

> **Status: design, decided by the author 2026-12-09 (written 2026-12-08). Design only; nothing here is built.** Backlog item 31 (with 28, 29, 30; depends on 9 and 32). The story is in [campaign-story.md](campaign-story.md), the 27 mission sheets in [campaign-missions.md](campaign-missions.md), sample text in [campaign-scripts.md](campaign-scripts.md), the research record in [campaign-research.md](campaign-research.md). The lore ([starforge-lore.md](../lore/starforge-lore.md)) is canon. What the story adds to it is listed in the story file, section 9: the author approved it on 2026-12-09 and its lines were written into the lore the same day.
>
> Facts about the code are from a read-only survey on 2026-12-08. Line numbers drift: check them before building on them.

## 1. Decisions

**The author's (cards, 2026-12-08):**

| Question | Decision |
|---|---|
| Size | At least 27 levels: a tutorial, 20 main, 2 bonus, 4 that exclude each other. |
| Whose campaign | The player picks the wing. One story; the other three wings take roles relative to it. |
| What the story turns on | A knightless core in the company's keeping. The race along the seam is the map-level drive. |
| The four exclusive levels | Four finales. The player decides; each echoes one wing's answer. |
| How the endings sit | Four costs, no right answer. The war goes on. |
| Third-person scenes | Walk only, no combat, short, few (four). |
| More than two wings on a field | Build 2 v 2 / four sides (backlog 32) first and use it. |
| Mech mode | Built before the campaign (backlog 9: the player controls the Mech, picks the order and the parts). The campaign uses it. |
| Bonus levels | A Tale of the House Wars; The Reckoning. |
| Telling | Text and portraits; voice optional later. |

**Defaults taken without asking** (say so if any is wrong; each is also in section 12):

- Persistence is modest and capped (section 6). No currency, no armoury tree.
- Missions run 12 to 22 minutes; three set pieces run 25 to 30.
- Nobody from the novella appears except the Mother in the hills. Some of its shapes recur, as the Host's customs seen in a second company (decision 11).
- The knight's order is fixed by the story (the Iron Lantern), though Mech mode lets a player choose one.
- No mid-match save is assumed. Long missions restart from a phase.
- The campaign keeps its own save and its own Annalists' file, apart from skirmish and from a Season.

## 2. What the research said, and what was done with it

The full record with sources and its limits is in [campaign-research.md](campaign-research.md). The twelve rules it ended on, and where each one landed:

| Rule | In this design |
|---|---|
| 1. Every mission has a twist a skirmish cannot give | Each sheet has a "Not a skirmish because" line. No line, no mission. |
| 2. Hand-picked maps; reuse a small library of structures | A chosen seed per mission, searched for the wanted ground, plus a mission overlay (section 8.4). Seven mission kinds reused with different twists. |
| 3. Introduce each unit through a task that fits it | The roster arrives over missions T-9 and 15, one building's worth at a time, each with the field that needs it, held to that by a tech gate (R6). |
| 4. The campaign is not multiplayer training | Rosters are cut, rules are bent, three fields are played from a saddle. Nothing is balanced for a ladder. |
| 5. Alternate large and small | After each set piece a small field: 4 then 5 (one machine), 10-13 then 14 (two squads), 19-20 then the choice. |
| 6. Prototype early, cut hard | A vertical slice (T, 1-4) is built and played before anything else is written to quality (section 10). |
| 7. Branch cheaply | The research preferred branches in the middle with one ending. The author chose four endings; the cost is held down by making each finale reuse a field already built (21A mirrors 4, 21B the camp of 19, 21C the rules of 14, 21D the saddle of 5), and nothing is lost to the player: the other three open after the first finish. |
| 8. Persistence modest and capped; no soft-locks | Section 6: a capped roll, a floor, every mission proven winnable with an empty roll. |
| 9. Teach by doing; reveal slowly | The tutorial is optional and short; missions 1-9 each teach by their task; hints are tooltips at the control. |
| 10. Characters change; no stock hero's journey | The Commander is blank by canon, so the change is carried by Averil, Kell, Cerdic and the rival (story, section 4), and by the file on the player. |
| 11. Forgiving by default | Section 7: an easy default, soft deadlines, optional objectives as the harder valve. |
| 12. Direct control only where the usual view cannot do the job | Four walks and three saddles, each for something the Commander's view cannot show (story, section 7). |

## 3. Structure

```
T ── 1 ─ 2 ─ 3 ─ 4 ── 5 ─ 6 ─ 7 ─ 8 ─ 9 ── 10 ─ 11 ─ 12 ─ 13 ── 14 ─ 15 ─ 16 ─ 17 ── 18 ─ 19 ─ 20 ──┬─ 21A
     Act I Lauds      Act II Sext            Act III Vespers       Act IV Compline      Act V Vigils  ├─ 21B
                                                                    │      │                          ├─ 21C
                                             column unseen, Sefa alive    elder's walker stands       └─ 21D
                                                  B2 The Reckoning        B1 House Wars
```

- **Count:** 1 + 20 + 4 + 2 = 27. One playthrough plays 22 to 24 of them, about seven and a half hours on Standard.
- **The main line is linear.** The player's freedom is inside missions (optional objectives, conduct that later lines remember) and at the end. This is deliberate: every mission can assume what the player has seen, and the test matrix stays small.
- **Conduct that is remembered without branching content:** whether *Long Vespers* came through (3), what was left of the pair's camp (10), who was asked for (16), whether the truce was kept (17), what the campaign left of the seam chart (9, 20), who on the company roll fell and where. Each changes lines, forces or the epilogue, never the mission list.
- **Unlocks:** the two tales (see the diagram), the three unchosen finales after the first finish, every walk and camera scene in a scenes list at the camp.
- **A season inside the campaign:** missions 1 to 9 are nine engagements, the length of the lore's posting (not a Season's calendar: the feasts fall in Act III). Missions 14 to 20 run across the nine nights (the ninth is quiet, and the choice comes at its ninth watch). Mission 4 and ending 21A both run on the game's own seven minutes.

## 4. Three views

| View | What it is | Budget | Rule |
|---|---|---|---|
| **The Commander's** | The game as it is | All the rest | The campaign's home. |
| **The walk** | Third person, one figure, walking, no weapon | 4 scenes, 2-4 minutes each | Never fails; skippable; replayable from the camp. |
| **The saddle** | Mech mode: the player is the knight | Missions 5 and 21D whole, the last phase of 13 | The player is still asked, never told; quoted lines shown exactly as to a Commander. |

A view is left only for something it cannot show. A scene that could be a briefing is a briefing.

## 5. Rules every mission passes

1. One sentence says what it does that a skirmish cannot.
2. One new thing in the player's hands (a building's worth of units, or one rule), or one familiar thing taken away. Where a field has a new building and a new rule together (8), the units are simple. Missions 2, 6 and 13 carry the most and are the first to be thinned if the slice shows overload.
3. One primary objective on screen at a time; optional objectives never stack a second timer on a first.
4. Deadlines are soft or generous. Where the lore fixes a number (the seven minutes) the number stays and the pressure is tuned instead.
5. No slow escort. Where something must travel (12, 21A, 21C) the player prepares the way and the thing moves when the way is clear.
6. The opposing staff obeys the AI invariants: it sees only what its units see and orders through the public commands. Scripted events (reinforcements down the lift, a wind change) are the mission's, declared in the briefing where the player would know of them.
7. Winnable on Standard with an empty company roll, shown by a trial (section 8.8).
8. Text passes the lore's writing rules (section 13 of the lore) and the check table in the story file, section 10.
9. It fits the frame budget of an ordinary match on the 8 GB Mac. A mission that needs more units than the benchmark's peak is redesigned, not optimised for.

## 6. Between missions

**The camp.** One painted plate, the company's wall at the hour of the act, with four places to go. It is a menu with a picture, not a walkable hub.

| Place | What is there |
|---|---|
| The Annalist's table | The briefing over the seam chart; the file on the facing officer; the file on the Commander (the rival staff's real read of the player, as intercepted). |
| The mender's awning | The company roll; each soldier's iron and the names inside it. From mission 14, the wrapped core, which cannot be selected. |
| The wall | The Lamp: letters from home, letters of a death, the scenes list. |
| The gantry | The knight; the gifts. From mission 14, a fallen cradle. |

**The seam chart** is the campaign map: the valley, its facing seams, a node for each field. Outcrops the campaign has stripped are shown stripped. By mission 20 the player can see how much of the map the war has eaten and how much of that was theirs.

**What is carried:**

| Carried | Cap | Guard |
|---|---|---|
| Caped veterans on the company roll (rank 2 and above, with their iron's names), as a Season carries them; and Cade, the tutorial's recruit, whatever his rank | 6 | Not mirrored by the opponent, unlike a Season; missions are tuned for 3. Floor: none are needed. A Season's record of a veteran (kind, rank, kills, names) is too thin for the letters of a death: the campaign's record adds fields fought, wounds, squad and where the cape was taken. No cape is given from mission 14: a cape is taken before a knight. |
| Named things: Lark squad, *Long Vespers*, the elder's Ironclad | 3 | Each is replaceable in the story if lost. |
| Gifts to the knight (the Mech Bay's upgrades): one of two after missions 4, 9 and 12 | 3 | They are on his frame when it falls in 13 and are still on it when it is stood up in 21D. |
| A requisition from the wing: one of two after missions 15 and 18 (for example a second hospital pitch, a fourth Ironclad) | 2 | Small, mission-scoped, never stacking. |
| The file: the rival's Annalists' memory of the player | one file | Campaign-only; reset with the campaign. |
| Counters: quenchstone fed to the Foundry, soldiers lost, fields decided | | Shown, never spent. |

No currency and no upgrade tree: five choices of one-from-two across the whole campaign.

## 7. Difficulty, failure and replay

- **Three settings**, changeable between missions: *Story* (the opposing staff at Recruit grade throughout, deadlines wait, scripted waves thinner), *Standard* (the default; the staff's grade rises as a Season's does: Recruit in Act I, Veteran in Acts II-IV, Commander in Act V, with waves tuned forgiving; the step to Commander is kept away from mission 14, where the Mech and the lance are lost), *Hard* (Veteran from the start, Commander from Act III, full waves). Names in the game's plain voice.
- **Failure** restarts the mission, or its current phase in the four long ones (11, 13, 19, 20). A phase restart re-stages a canonical state for that phase, scaled by a banded result of the phase before (for example how many walls were held), not the player's exact position. This avoids a mid-match save, which the game does not have. **The phase reached, with its band, is kept in the campaign's save** (the author's card, 2026-12-23), so quitting a long mission goes on from the start of that phase; built with the first of the four.
- **The knight's fall fails missions 5 to 12** (a fallen Mech is a dead knight, and the story needs him until 13). It is rare, it is announced, and the four long missions restart from a phase.
- **Restart is allowed** in the campaign (a Season forbids it) and is not punished. The cheat and the developer switches are off, as in a Season.
- **Each mission keeps** its best time and its optional objectives done. No score, no stars: the lore's tone does not want a medal screen. The roll and the epilogue are the reward.
- **Replay:** any finished mission from the chart, at any setting, with the roll as it then stood.

## 8. Technology

### 8.1 What exists and what does not

| Exists today | Where | Use |
|---|---|---|
| A sealed, atomic save that chains matches, carries caped veterans and gates the cheat | `Game/Season.cs`, `Game/SaveSeal.cs` | The pattern for `CampaignData`; the veterans' carry reused as is. |
| A second Commander that plays the player's side | `GameBootstrap.StartMatch` (`spectate`, `PlayerProxy`) | The company's staff in saddle missions. |
| Four scripted archetypes | `AI/ScriptedOpponent.cs` | **Not used.** They are evaluation tools: no action budget, no grade, they read the enemy's start position and raise a gantry at 75 seconds, and while one plays the adaptive staff is not ticked, so nothing reads the player. Act I's opponent is the adaptive staff at Recruit grade under mission orders (R8). |
| The adaptive opponent's memory and its read of the player | `AI/AIMemory.cs`, `UI/StaffRead.cs` | The rival's file and the intercepted notes. |
| Events and a per-tick hook | `GameWorld.Event`, `GameWorld.Ticked`, `GameEventKind` | What triggers are built on. |
| Spawning anything anywhere; the public order commands | `GameWorld.Spawn`, `GameWorld.Cmd*` | What a mission's actions call. |
| Night, the Quenching truce, the liturgy; a test override | `World/GameWorld.Night.cs` (`NightRules.Force`) | Missions 2, 11, 12, 19. |
| The kept twin house and the ruined cloisters | `World/MapGen/MapGenerator.Sanctuary.cs` | Missions 12, 18, 21C. |
| Morale, wounds, celebrants, field hospitals, the guild, fire and wind, the Reckoning | `World/GameWorld.*.cs` | The rules missions 2, 7, 8, 12, 16, B2 are made of. |
| HUD dispatches with a heading (private today); camera glides | `UI/HUDController.UX.cs` (`Dispatch`), `View/RTSCamera.cs` (`Glide`) | Lines in the field; camera scenes. |
| The kept house stops every round and no gun is laid across it | `World/GameWorld.Sanctuary.cs` | Mission 18's two lanes, with no new rule. |
| Rigged soldiers with idle, walk and run; lampwarden figures that are not units | `SoldierRig*`, `CelebrantRig*` | The walks. |

| Missing | Consequence |
|---|---|
| Any mission layer: triggers, objectives, a win rule other than "no structures and no builders" | R1 |
| A start other than one Foundry and five Diggers a side; more than two teams | R3, R10 |
| A way to bar a building or unit, or switch a rule off for a field | R6 |
| A map with anything chosen but its seed (bases, size and ore layout are constants) | R7 |
| A dialogue strip, a briefing screen, a campaign map | 8.5 |
| A third-person camera or any direct control of a figure | R11 |
| A mid-match save | section 7 works without it |
| Animals in the simulation (they are scenery; nothing targets one) | No objective can depend on harming or sparing an animal. The Reckoning's beasts are the one exception and belong to its own rules. |
| A Mech that sees only what it sees (its brain is all-seeing by design) | R15 is a new patrol mode |
| A real match on a chosen seed (`fixedSeed` turns off night, the kept house, the core's counsel and the wing choice) | 8.2: missions deploy as a Season's engagements do, never through `fixedSeed` |
| One place for player-facing text; any localisation | 8.6 |
| Timeline or Cinemachine in the project | Camera scenes use the existing camera (8.5); no new package is assumed. |

### 8.2 Shape

A new folder and namespace, `Scripts/Campaign` (`StarForge.Campaign`), with its own area notes, above `Game` and beside it: it may call `World`, `AI`, `Game` and `UI`; nothing below calls it except through two small hooks.

- **`MatchRules`** (new, in `Game`): what a match is allowed to differ in. Start forces per side, sides and who fights whom, the wings, the tech allowed per side, switches for morale, capes, wounds, celebrants, the Mech Bay and the lance, the sky (day, night, a Quenching, a liturgy), the kept house and where it stands, a win rule. A plain object handed to `GameBootstrap.StartMatch`. Skirmish passes the default and behaves exactly as today.
  - A mission is a **real match on a chosen map seed**, deployed the way a Season deploys an engagement. It never sets `MatchSettings.fixedSeed`: that switch is the benchmark's and turns off night, the kept house, the core's counsel lines and the wing choice. `NightRules.Force` and the sanctuary's force switch are trial statics, cleared at every play entry, and nothing shipped may lean on them.
  - **Reset points, named:** the pending mission, `Campaign.InMatch` and the match's `MatchRules` are cleared at `EndMatch`, at the return to the menu, and at play-mode entry in the Editor, as the trial statics are. Statics survive play sessions here; a leftover rule would skew the next evaluation.
- **`Mission`** (code-first): one C# class per mission with `Setup(MatchRules)` and `Run(MissionRun)`. Code and not data because one author and agents write them, each is small, and a class can be driven by a trial. Text is not in the class (8.6).
- **`MissionDirector`**: created by `GameBootstrap` when a mission is pending. It listens to `GameWorld.Event` and `Ticked`, evaluates the mission's triggers each tick, and acts only through `GameWorld.Spawn`, the public `Cmd*` and `Raise`. It owns objectives, phases, the win and the loss.
- **`CampaignData`**: beside `SeasonData`, same seal and atomic write, file `starforge_campaign.json`. A format version, wing, difficulty, results per mission, the roll (a record wider than `SeasonVeteran`, section 6), named things, gifts, flags, counters, the fallen for the letters. The version is there because the game will be updated under a half-played campaign: a save from an older build must load or be refused cleanly, never half-read. `Campaign.InMatch` joins `Season.InMatch` at the cheat gate (`View/PlayerController.cs`) and at the developer-switch check in `GameBootstrap`.

### 8.3 Requirements

The numbers are the ones on the mission sheets.

| # | Requirement | Hooks into | Missions |
|---|---|---|---|
| R1 | Mission core: director, triggers, objectives HUD, win and loss rule, briefing | `GameBootstrap`, `GameWorld` win check, HUD | all |
| R2 | Deadlines tied to the sky (first star, the darkening, lauds) | `GameWorld.Night` | 2, 11, 12, 19 |
| R3 | Start forces and scripted arrivals ("down the lift") | `StartMatch`, `Spawn` | T, 2, most |
| R4 | Named units and the company roll | `Season` carry, `UI/IronLedger` | 1, 3, 15, all |
| R5 | The saddle in a mission: the Mech steered by the player inside an ordinary field (more than backlog 9's separate mode), a staff proxy on the player's side, scripted petitions (the Mech's sight feeds its side's, so a "wrong" petition is written, not emergent); nothing the proxy does is learnt by the rival's file | backlog 9, `PlayerProxy`, `MechBrain`, `AIMemory` | 5, 13, 21D |
| R6 | Tech gate: per-side allow-list for building and training, respected by the cards and by the opposing staff. It carries the whole roster ration, because the tech tree alone would not | `CmdBuild`, `CmdTrain`, `Commander` wants | T-15, B1 |
| R7 | Map overlay and seed search: forced features, ore scale, pre-placed structures; a tool that scans seeds for wanted ground by running the generator itself | `MapGenerator`, `MapRuntime` | all |
| R8 | Mission orders for the adaptive staff: postures and windows (hold until, strike at, guard this), inside its action budget and its own sight | `Commander` | 1, most |
| R9 | Scripted wind change and ignition | fire and wind rules | 7, 13 |
| R10 | Four sides, allied staffs and Mechs, larger maps | **backlog 32** | 10, 11, 13, 16, 18, 20, finales |
| R11 | The walks: third-person camera and a steered figure | **backlog 28, 29** (8.7) | T, 11, 12, 13 |
| R12 | The truce on a mission's clock, with no order accepted from either side until lauds (overriding the staff's march home) | `GameWorld.Night` (`Truce`), `Commander.Truce` | 11 |
| R13 | Celebrants withheld and returned, with the company's nerve tied to them; a quiet-road window (no shot within a distance of a path for a time); the named Lamp struck down, not killed, outside her own missions | `GameWorld.Celebrants`, `GameWorld.Morale` | 12, 21C |
| R14 | Phases with restart points; an objective that changes; banded results carried between phases | director | 11, 13, 19, 20 |
| R15 | No-base rules (lose when the party is lost); a patrol mode for a Mech with a limited, shown field of sight (new perception: `MechBrain` is all-seeing by design) | `MatchRules`, `MechBrain` | 14, 21C |
| R16 | Deserters who can be fetched to the wall by a squad and held there, unarmed and unloosed; a petition to an allied knight to leave it lying; an allied Mech whose verdict reaches the player's deserters; capes withheld while a side has no knight | `GameWorld.Morale`, `MechBrain.Night`; with backlog 12 | 16, Acts IV-V |
| R17 | Three sides and a table of who fights whom; a held point; an AI stance set by the player's conduct | backlog 32 (general alliances, not only fixed pairs) | 17, 20 |
| R18 | The kept house placed by the mission at a chosen spot (its no-fire rule exists) | `MapGenerator.Sanctuary`, `MatchRules` | 12, 18, 21C |
| R19 | A wave director ordering through the public commands | director | 19 |
| R20 | Ore accounting by outcrop; a Host survey party (the wing's own unit, which takes orders and must stand a time on an outcrop): backlog 34's Surveyor, put down by the mission; no mission hands out research itself (the author, 2026-12-23; [research-design.md](../research-design.md), section 8) | ore rules | 1, 9, 20 |
| R21 | Finale set-up from the wing and the choice: ally, opponents, the lift on or off | `MatchRules` | 21A-D |
| R22 | A carried thing that moves in stages when the next stage is clear | director | 21A |
| R23 | Pickets that turn toward noise | staff orders | 21C |
| R24 | Tale extras: two tints that are no wing's; a colour grade; the Reckoning's rules as a mission's own, with the cheat key still dead | `GameWorld.Cheat`, URP volume | B1, B2 |
| R25 | Entering the saddle mid-field: the Mech handed from its own brain to the player, the staff proxy started warm and scripted through its task | `MechBrain` (`CmdMech*`), `PlayerProxy` | 13, 21D |
| R26 | A knight who matters: the player's knight's fall as a mission's failure; a Mech that leaves the field at a set hurt instead of dying | `MatchRules`, `MechBrain` | 5-12, 6, 15, 19 |

Other backlog items the campaign touches: 8 (the lance needs the bay; Act IV leans on it), 11 (matches without Mechs: the same stand-down the opposing staff needs when a bay is barred), 12 (deserters answer the Mech), 24 (ruins and cover), 35 (books readable in game: the camp's wall), 36 and 37 (music).

### 8.4 Maps

The map is rebuilt from a seed at every scene start, mirrored, with two fixed bases, and nothing in the project is authored by hand. The campaign keeps that:

- **A mission's map is a chosen seed and an overlay.** A seed-search tool (Editor only, like the map sweep) runs the generator over many seeds and scores each for the ground a mission wants (a long field of fire, a wood between the camps, one ford); a person picks from its shortlist. The cheap preview a Season uses has no ore and no plants in it, so it cannot do this job. The result is hand-picked and reproducible, and goes through every existing map check.
- **One mission is played on the development seed, 1000** (the author's word, 2026-12-15): the map every benchmark, evaluation and trial has been played on. Which mission is open; pick one whose wanted ground seed 1000 already has. It is chosen like any other seed and deployed as a Season engagement, never through `fixedSeed`. Seed 1000's map is whatever the generator makes of it then (the ore cover round of 2026-11-25 changed it), so look at it again when the mission is chosen.
- **The overlay** forces a feature (the kept house at a chosen spot, a ruined cloister, a line of field walls), scales the ore and places structures and units when the match begins. It does not move a base: the generator shapes the ground around its bases, so other base positions are a generator input, which backlog 32 needs in any case.
- **Ore stays mirrored through the centre.** It is a lore clue and a code invariant.
- **Four-sided and larger maps** are backlog 32's to deliver.

### 8.5 Telling

- **Dialogue strip**: a portrait, a name, a line; queued, never modal except at a mission's one or two turns, where the game holds for the line. Sized to be read at the Mac's panel at the default scale.
- **Field net and dispatches**: the existing dispatch toasts, with the speaker in the heading.
- **Briefing screen**: the seam chart, the Annalist's text, objectives, the two files, the difficulty.
- **Camera scenes**: a list of shots (place, yaw, distance, time, line) played on the existing camera with a letterbox. About a dozen in the campaign, none over 45 seconds, all skippable.
- **Intro**: five painted plates with the Annalist's text, in the manner of the existing plates.
- **Portraits**: seven. Cerdic, Averil (veiled), Gisa, Kell and Factor Pim as they are; Maud and Agnes at the wall with the breastplate let down, the one time a soldier's face is seen. The knights are shown by their orders' standards. Captain Hild has no portrait: she is a seal on a note and a shape in the dark. Made from prompts written to the lore's art rules and recorded like the existing plates.

### 8.6 Text

All campaign text lives in one keyed table, apart from code, with the four doctrine variants as one key with a wing suffix and `{slots}` for numbers and names. This is the campaign's own need (about 20,000 words to edit, check and perhaps voice) and also the first step toward localisation, which the game does not have. The existing lore checks (`Editor/LoreTrials.cs`) grow a pass over the table: banned words from the lore's section 13, no colour named in the Annalist's lines, no pronoun for the Commander.

### 8.7 The walks

- **The figure is a puppet, not a unit.** A walk is outside the match's rules: no enemy, no orders, no `Unit`. It uses the soldier rig, the lampwarden rig or the Mauler's model as a scene object kept on walkable ground by sampling the NavMesh. It carries no `NavMeshAgent`, because the units' own avoidance would react to one, and the match is held while a walk runs. `UnitView` and the world's rules are untouched.
- **Controls:** W, A, S, D walk (in the Commander's view they pan; in both, they move what the player is looking from), the mouse looks, E touches, holding Escape skips.
- **Camera:** over the shoulder, three and a half to four metres back, kept above the terrain.
- **Looking good at two metres** is the real cost: the models were made to be seen from an RTS camera. The scenes are chosen to help: dusk, dark, smoke and firelight; iron that hides faces; a veil; a vehicle. Before a walk is built, a capture of its figure at walk distance in its light is looked at and the scene is rewritten if the model does not hold.
- **Same scene, same map.** A walk runs in the battlefield scene on the mission's own map, so there is no second scene to load in 8 GB.
- Backlog 28 (a follow camera with no control) is the first half of this and stays useful on its own; 29 is the steering.

### 8.8 Proving it

No test suite exists; the project verifies by named trials in the Editor and by the player build. The campaign adds `Editor/CampaignTrials.cs`:

| Trial | Per mission | Target |
|---|---|---|
| `Loads` | Set-up is valid; bases joined; the map checks clean | 0 faults |
| `Winnable` | A proxy staff plays the player's side on Standard with an empty roll | wins inside the mission's time band |
| `IdleDoesNotWin` | Nothing is ordered | no win |
| `Triggers` | A scripted run that visits every trigger | each fired once |
| `Text` | The table for that mission | passes the lore pass |
| Frame cost | Peak units and a player-build run of the heaviest phase | within the benchmark's envelope |

The headless evaluation player can run `Winnable` for the whole campaign in a batch. A proxy staff plays a base battle; it cannot play a twist. Missions 12, 14, 16, 17, 21A, 21C and B2, the saddle fields and the walks each get a scripted solution instead (the intended answer played by a trial script through the public commands) and a hand play. No trial run and no proxy-played field may reach the rival's file: the campaign's memory learns only from fields the player commanded. The name-clash check that guards the lore's names is widened to the campaign's text table.

## 9. Assets and licences

Everything from outside goes through the repository's licence rules (checked, fetched by the tool, registered, credited) in the same change that adds it.

| Need | Source | Note |
|---|---|---|
| Nine portraits, five intro plates, five act plates, the camp plate, the seam chart | Generated from prompts written to the lore's art rules | Recorded as the existing plates are. |
| "The Ninth Watch", the slow march, for mission 19 and the epilogue | A CC0 or CC-BY instrumental piece that fits | The lore gives its refrain; it stays instrumental, the refrain shown as text (decision 8). |
| Act music | Backlog 36, 37 | |
| A figure in shirt-sleeves: the replacements of walk 1, everyone in walk 2, burial parties | One low figure with tints, from the Blender pipeline or a CC0/CC-BY base | Walk 2 is dark by rule and walk 1 is at dusk, which keeps it cheap; it is still a new model. |
| Animations the rig lacks: stepping back into the iron, kneeling at the wall, digging, four carrying, a lamp given | Made, or CC0/CC-BY clips retargeted | Each outside clip goes through the licence rules. The flint is struck with the Mother's back to the camera. |
| The gold mantle and the black stole for the lampwarden figure | Material variants | |
| The lift, the mender's awning, the wrapped core | Small new props from the headless Blender pipeline | The core is a wrapped, sealed shape; it is never modelled. |
| Voice | None in the first version | Text is written to be speakable. |

## 10. Production

**Order.** The campaign waits on two items the author has put first, and can start its foundations beside them.

| Phase | What | Depends on | Model · effort |
|---|---|---|---|
| 0 | The author's word on the lore additions and the decisions of section 12 (given 2026-12-09) | | |
| 1 | Foundations: `MatchRules`, the director, objectives HUD, dialogue strip, the text table, `CampaignData`, the cheat gate, the trial harness (R1-R4, R6-R8) | none | Opus 5.6 · high (touches World, Game, AI, UI) |
| 2 | **The slice:** T and missions 1-4, walk 1, the camp and the chart in first form | 1; backlog 28, 29, 30 | Opus 5.6 · high per level (every level since 2026-12-23, was medium) |
| | *Gate: the author plays the slice. Go on, change course, or stop.* | | |
| 3 | Act II (5-9) | 2; **backlog 9** for mission 5 | high per level |
| 4 | Act III (10-13), walks 2-4 | 3; **backlog 32** | high per level |
| 5 | Acts IV and V (14-20) | 4 | high per level |
| 6 | The four finales, the epilogue, the two tales | 5 | high per level |
| 7 | Portraits and plates, music, balance on three settings, the full text pass | 6 | |

- **Per mission:** the research's one hard number is Blizzard's, two weeks to playable and three to four months to quality, with a team. The budget here is one working session to playable with its `Loads` and `Triggers` trials, and two or three more to quality with `Winnable` on all three settings. A mission that is not fun at "playable" is rewritten on its sheet before it is polished.
- **Writing:** about 20,000 words. As with the novella, the main session owns structure, meaning and canon and writes the briefs; the wording is drafted by an Opus session at high effort and accepted or sent back, not reworded.
- **If scope must shrink,** the author's floor is 27. The order of retreat inside that floor: spares stay unbuilt; requisitions (two choices) go; phase restarts fall back to whole-mission restarts with the long missions shortened; mission 17 falls back to 1 v 2; mission 20 falls back to 2 v 2.

## 11. Risks

| Risk | Why it matters | Answer |
|---|---|---|
| Two large prerequisites (Mech mode, four sides) stand in front of Acts II-V | The campaign cannot be finished before them | Phases 1 and 2 need neither. The slice proves the mission layer while they are built. |
| The models at walking distance | Four scenes could look cheap | Scenes chosen for dark, smoke, iron and veil; a capture check before each is built (8.7). |
| The Mech taken away for seven missions | The player loses the game's best toy | It is the story's point and Act IV is built on the absence (the Ironclads arrive, the rival's Mech becomes the hazard); the saddle returns it in one ending. The slice cannot test this; Act IV's first mission must be played early. |
| An adaptive opponent in scripted missions | A staff that learns can break a set piece | Set pieces put the staff under mission orders; the adaptive staff runs free only in the base battles, and its memory feeds the notes everywhere. |
| The guild takes no orders | Mission 20 depends on it; others may be frustrated by it | The tutorial teaches it first, and mission 20 is the payoff. |
| Scripted death of the knight | Players resent losing a hero to a cutscene | The player plays the ford and decides how well it is held. |
| The knight's fall fails eight missions | The research warns that a hero on the field turns a death into a loss | A Mech rarely falls; the failure is announced as the frame weakens; long missions restart from a phase. If the slice shows it grates, the fall-back is that a hurt frame withdraws to the cradle instead. |
| Four Mechs and a wildfire on one field (13) | The heaviest thing the game has drawn, on 8 GB, against a 35 fps bar | Measured on the player build before the mission is written to quality; the fire's extent is the first thing to shrink. |
| The same missions for every wing | The research's list of failures includes identical content for every faction | The wings are one Host by canon. What differs: the doctrine letters, which ending is the obedient one, who stands where on the last field. |
| Game updates under a half-played campaign | A save from an older build | A format version in the save (8.2). |
| No mid-match save | A thirty-minute mission lost at minute 28 | Phase restarts (R14). A real save is a separate, larger feature. |
| Four finales, sixteen set-ups | Test cost | One rule (story, section 6) generates the sixteen; `Winnable` runs each. |
| The lore additions | The largest are a narrowing of the Gantry Right and a swearing outside the hold | Approved by the author and written into the lore, 2026-12-09 (section 12, decision 1). |
| Text volume with no localisation | Hard to edit, impossible to translate | One keyed table from the first line (8.6). |

## 12. Decisions the author made (cards, 2026-12-09)

All fourteen were put to the author as cards; none is open.

1. **The lore additions** (story, section 9): **all approved**, and written into the lore on 2026-12-09.
   - *Nine nights before a core changes hands:* approved.
   - *No gantry answered and no lance granted while a host holds a core that is not its knight's:* approved (the Gantry Right carries the exception).
   - *The same knight for a season:* approved.
   - *An irregular swearing in the field* (21D): approved; the orders neither confirm nor deny that it holds.
   - *Bringing in the gone-quiet* (16): approved, so mission 16 keeps both the petition and the squads that fetch their own.
   - *The smaller ones* (a core held in trust by a host, a core put in the ground, a crew naming its Mauler, an Annalist with a field officer's staff, the head of a seam): approved as a batch.
2. **The title** is *Keep the Ninth*.
3. **The knight's order is fixed:** the Order of the Iron Lantern. The player does not choose it at mission 4.
4. **The names** of section 4 of the story file stand.
5. **No mid-match save.** The four long missions keep their phase restarts; no backlog item for saving a running match.
6. **Difficulty:** three settings named Story, Standard and Hard, Standard the default.
7. **What the two prerequisites deliver.** Backlog 32 delivers **general alliances** (teams as a per-side setting: three-sided and four-way fields as well as 2 v 2), so missions 17 and 20 play as written. Backlog 9 delivers the saddle for a whole field, with a staff commanding beside the player: enough for mission 5 with its petitions scripted. It is never mixed with skirmish (the author, 2026-12-23), so entering the saddle partway through a field (R25, missions 13 and 21D) is built with those missions; the switch is one way ([mech-mode-design.md](../mech-mode-design.md), section 6).
8. **"The Ninth Watch"** stays instrumental: a licence-checked piece, the lore's refrain shown as text, no sung recording.
9. **Mech mode's crew:** one knight to one Mech and core, as the lore has it.
10. **The spares** (The other side of the file; Twins) stay in the mission file as spares: replacements if one of the 27 fails its playtest, not scheduled.
11. **The novella's echoes are kept**, as the Host's customs seen in a second company.
12. **Backlog numbering:** item 31 says 27 levels with four exclusive (the author's first message).
13. **The Reckoning as a tale** may borrow the cheat's rules as its own mission rules; the key itself stays dead everywhere in the campaign.
14. **No capes without a knight:** nobody gives one from mission 14, as the lore has it.

## 13. Standing rules this design keeps

- The opposing staff sees enemy units only through `GameWorld.Sees` and ground only through `Visible`; every order goes through the public `GameWorld.Cmd*` and is paid from the `ActionBudget`. A mission script is not the opposing staff: its acts are the world's (arrivals, weather), and it is forbidden from feeding the staff what the staff has not seen.
- `UnitView` stays presentation only; a walk's figure is not a unit.
- Nothing set for a mission outlives it: `MatchRules` is per match, the reset points are named (8.2), and the director clears what it touched.
- The map is still rebuilt at every scene start and is read only after it.
- Runtime code stays platform-neutral and Mono-safe; Windows ships too.
- Player-facing text follows the lore and its writing rules; no AI internals are shown outside the debug gate. The intercepted notes show the staff's read of the player in the world's words, as the after-action report already does.
- The cheat does not work in the campaign.
