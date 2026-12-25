# General alliances: the design (backlog 32)

Teams as a per-side setting: 2 v 2, three-sided and four-way fields, maps with four places, allied knights. This is the second half of 32a. The build sessions (32b) work from it and from the [sweep](alliances-sweep.md), whose row ids (W3, K14) are used here.

- **State read:** `71fae1a` for line numbers (go by the symbol), plus session 31's `MatchRules.cs` and `GameWorld.Rules.cs` as they stood in the working tree on 2026-12-23, not yet committed.
- **Nothing here is built.** The map numbers in section 4 are measured (4.5 says how). Anything about frame rate, AI strength or fun is not.
- **The author's 18 answers (cards, 2026-12-23)** are in section 11, and the text follows them. They are not to be asked again.

## 1. In short

1. A side keeps its number, Foundry, staff and knight. Sides that fight together form a **pact**. Every rule asks one of three questions: same side, allied, or at war.
2. Allies share sight and every help on the field. Ore, supply, orders and research stay a side's own.
3. Four bases stand on a square and three on a triangle, on a 320 m map. Ore is laid in rings round the centre, so every outcrop keeps its twin and each base gets a like share. 1 v 1 maps do not change.
4. Allied knights are as strong as any. They mend at either gantry, fight as a pair, may judge each other's deserters, and say what they do.
5. There is one staff a side. It knows of an ally what a human ally would see on the screen, and what the ally calls out.
6. Eight build sessions. Free-for-all can be played after the fourth, 2 v 2 after the fifth.

## 2. Sides and pacts

### 2.1 Words and numbers

In the code `team` already means a side, on some 1,900 lines, so that stays. The new thing is called `pact` in code and "team" or "ally" to the player.

| | Today | New |
|---|---|---|
| Side | 0 player, 1 staff | 0 to 3. Side 0 is the local player, side 1 is always at war with side 0. In a 2 v 2 the pacts are {0, 2} and {1, 3} |
| Pact | none | The lowest side number in it, so in a 1 v 1 a pact and its side have the same number |
| Neutral | `team == 2` | `GameWorld.Neutral = 9`, set from `UnitDef.neutral` when a unit enters the world, so no prefab is rebuilt |
| `winner` | -1, 0, 1, and 2 for a draw | -1, a pact's number, or `Draw = 8` |

Both new numbers stay above 1, so every `> 1` and `< 2` in the Editor trials still reads right in a 1 v 1 (no Editor line tests for exactly 2). `AIEvalRunner.WorldSum` (`:646`) writes neutral as 2, so its sums can be compared with a build from before (section 8.1).

### 2.2 The questions

On `GameWorld`, without allocation:

```csharp
int  SideCount;                 // 2 to 4, from MatchRules
bool IsSide(int t);             // false for neutral
int  PactOf(int side);
bool Allied(int a, int b);      // the same side, or one pact
bool AtWar(int a, int b);       // two sides of different pacts, and no truce between them
IReadOnlyList<int> Foes(int side), Allies(int side);
void SetTruce(int a, int b, bool on);   // a mission's (17); guns quiet, targets dropped, sight not shared
bool Won(int side), Drawn;
```

- The name is `AtWar`, because `Hostile(Unit, Unit)` exists (`GameWorld.Morale.cs:142`) and also carries the truce and the deserters. It keeps its meaning and asks `AtWar` inside.
- Pacts are fixed when a match begins. Only a truce can come and go, so nothing sized by pact ever changes shape.
- Any grouping works, 2 v 1 and 3 v 1 too. Only the even ones are balanced by the map.
- `EnemiesNear` (`GameWorld.cs:1185`) becomes foes only, which settles its callers with it (W27, U19, U31, K17).

### 2.3 What `MatchRules` gains

Session 31's object is the right home: new for every match, never static, and at its defaults it changes nothing.

- `sides` becomes a list of 2 to 4 (`AddSide()`), and `Bars` asks `IsSide` (today a side above 1 may raise anything).
- `SideRules` gains `pact` (-1: alone), `place` (-1: the layout's order), `wing`, `controller` (player, staff, script) and `grade`, which only a mission sets: the setup screen has one difficulty for every staff. The match-wide `grade` and the `wings` pair stay as shorthands for the 1 v 1 case.
- `GameBootstrap.StartMatch` (`:120`) loops over the sides. `AI` stays the name of side 1's staff, `PlayerProxy` of side 0's, `MechBrains[t]` of side t's: 343 Editor lines use the first two.
- **The field is not in `MatchRules`.** `MapRuntime.Awake` (`:29`) builds the map before any match exists, so `MatchSettings.mapLayout` sits beside `mapSeed`, and a change of field reloads the scene through `LoadForMatch`, as a Season's area does.
- `factions`, sight and every other array by side are sized by the match, not fixed at four.

### 2.4 Who counts as what

| Rule | An ally | A foe |
|---|---|---|
| Guns, `CmdAttack`, blasts aimed at someone | never a target | a target |
| Friendly fire (lanes, blasts, flames, the Mech's guns) | hurt, and spared with the same care as own men; no kill credited | |
| Building sites | its structures and its plans both block | its structures block |
| Landing of a Mech | spared | crushed |
| Field hospital, Wain, celebrants, a comrade's aid (U45 to U47) | for allied wounded too, own men first | as now: nobody aims at the tent, the Wain is shot at like any wagon |
| Rearming (depots, Workshop, Airfield), smoke, the companies' support (W45, W54, U48, U49) | serves allies as its own | |
| Ore drop-off, the guild, supply, orders, research, capes | a side's own, and no gifts of ore | |
| Deserters | any knight of the pact may judge them (5.6) | |
| Alarms, odds and threat | counts for us | counts against us |

**Orders.** No `Cmd*` checks who gives it (W32). A check `Owns(side, units)` goes where orders come in: the staffs now (`Commander.Issue`; the mouse's `OwnSelection` already holds only its own side's men), the network with 33. New commands (`CmdSignal`, the petition) name the acting side. The [multiplayer audit](multiplayer-audit-1.md#133-advice-for-32) wanted the check inside every `Cmd*`; some 330 Editor calls would change for nothing before 33. Its other advice is followed.

### 2.5 Sight

- `vis`, `explored`, `lastSeen` (`GameWorld.cs:241`) and the spotted flags (`Unit.Tactical.cs:50`) are held per pact, not per side. `Sees(side, unit)` and `Visible(side, p)` keep their signatures and look up the pact inside, so about a dozen readers in the view need no change.
- A unit is tested once for each pact it does not belong to: once in a 1 v 1 and a 2 v 2, twice with three pacts, three times with four.
- `TrySpot` (`GameWorld.Tactical.cs:1284`), `RevealShooter` (`:764`), `Notices` (`:1264`) and the flares take "every other pact" in place of `1 - team`.
- The budgets (`SpotLinesPerPass` 600, `SweepsPerPass` 32) start as they are. They go up only if the four-side benchmark shows sight falling behind.

### 2.6 Falling, and the end of a match

- A side **falls** as today: no structure and no Digger (`KeepsAlive`; a mission may set another rule through 31's `SideStands`).
- The match ends when only one pact has a side standing. None left is a draw.
- A fallen side with a living ally keeps its soldiers under its own staff or player, and their sight. It cannot rebuild. A fallen player is told so and plays on, watches or surrenders; the result counts when the match ends.
- When a pact with a cheater in it wins, the reckoning comes as today and the win goes to the last foe pact that fell.

### 2.7 Morale

`Crisis` (`GameWorld.Morale.cs:250`) compares a side with "the" enemy. New: **own pact against the strongest single foe pact**, not against all foes added up, or a side on a four-way field would nearly always be losing. In the fight round a man, allies count as his own and steady him (W46). Losses are a side's own, and an ally's losses are neither "lost" nor "dealt". With two sides every number is as today.

## 3. The campaign's needs

| Mission | Needs | From |
|---|---|---|
| 10, 13, 18 | 2 v 2, an allied staff that reports on the net and can be helped, four knights | builds 5 to 7 |
| 11 | the night's truce at the mission's own time (31's `skyAt`) with four staffs held (31's `OrderHold`) | build 5 |
| 16 | an allied knight who goes after the player's deserters (now the rule, 5.6; the mission makes sure of it); a petition to him | build 7 |
| 17 | three sides, `SetTruce` between two of them | build 4 |
| 20 | four ways, or 2 v 2 | build 4 or 5 |

`Commander.Orders.cs` (hold, strike, guard) already lets a mission tell an allied staff what to do without giving it any knowledge.

## 4. The field

### 4.1 Layouts

`MapLayout { size, places[], starts, ring, scattered, bigRings }`: `places` lists the ones that hold a side first, then the free ones. It is an input of `MapGenerator.Generate`, so a mission can bring its own.

| Layout | Size | Places | Used for |
|---|---|---|---|
| Pair | 256 m | today's `BaseA`, `BaseB` | 1 v 1, unchanged |
| Four | 320 m | a square of 200 m: south-west, north-east, south-east, north-west for sides 0 to 3 | 2 v 2, four ways |
| Three | 320 m | a triangle, 107 m from the centre; the three opposite points are free ore fields | three ways |

**Allies stand side by side, not across.** The ore's twin rule decides this: a base's twin is the base across the centre. With allies as neighbours each side's twin is a foe, so the two teams have the same ore. With allies across, a pair of twins would lie within one team, and only whole rings would balance the two.

**Three bases fit after all.** The sweep thought they needed a square with one corner empty, which leaves one side flanked by both others. On a triangle the point across from each base is free ground, so it gets the twin of that base's home ore and is a natural place to expand.

### 4.2 The ore: rings

An outcrop drawn at one point is laid at every turn of 360/k degrees round the map's centre: k is 2 for two bases, 4 for four, 6 for three. k is always even, so the half turn, **the twin through the centre, is always there** and the lore's facing seams hold. With k = 2 this is today's `Twin` (`MapGenerator.cs:1503`) to the bit.

- `PlaceHomeSeams` (`:1467`) lays its two seams once and turns them to every place. `PlaceScatteredOre` (`:1556`) does the same with each deposit.
- Where 4,000 tries do not find enough whole rings, plain twins fill up the rest. In 1,040 maps none was then short.
- Ore a side stays at 20 outcrops for four (28 at the bases, 52 scattered) and is 24 for three (42 and 30).

### 4.3 What was measured

Medians over 200 maps each (120 at 352 m).

| | 1 v 1 today | Four, 304 m | **Four, 320 m** | Four, 352 m | Three, 320 m |
|---|---|---|---|---|---|
| Neighbours, straight | 189 m | 184 m | 200 m | 232 m | 185 m |
| Walk to a neighbour | 206 m | 206, 211 m | 222, 231 m | 254, 265 m | 206, 211 m |
| Walk to the base across | | 287 m | 310 m | 359 m | |
| Open ground a side | 15,600 m² | 12,900 | 14,600 | 18,200 | 19,900 |
| Poorest base's ore against the richest's, within 110 m on foot | 0.91 | 0.72 | 0.76 | 0.77 | 0.71 |
| The same with plain twins | | | 0.43 | | 0.39 |

- **320 m** keeps both numbers near today's: the walk to a neighbour is 8 to 12% longer, the ground a side 6% smaller.
- Every base could be reached from every other, once the corridor step was repeated until all are joined (in one pass, 2 of 840 four-base maps left one out).

### 4.4 In the generator

- `HeightfieldGenerator.N` (`:25`) becomes a field; cells stay 2 m. The rim and the beach mask are measured in metres, not in shares of the map, or the mountains would grow into the bases.
- **Grids keep their cell in metres,** so a man sees the same on every field: sight 1 m (`SightMap.N` 256), fog 4 m (`VIS` 64), units 8 m (`GRID` 32), influence 4 m (`InfluenceMap.N` 64). These counts are constants and become size over cell. Nearly every other reader takes `map.mapSize` already. The heightmap stays at 513 points, 0.63 m apart at 320 m (Unity's next step is 1,025).
- Every "from A or B" distance is the least over all places. Every place is joined to the first, in passes, until all hold (`Reconnect` `:258`).
- Fixed counts (55 rocks, 17 groves, 11 walls, 6 ruins, 5 ditches) grow with the map's area. At 256 m the factor is exactly 1.
- The kept house stands near the centre on a map with more than two places.
- **A fair draw.** On a random seed with three or four bases, a map whose poorest base has under 0.6 of the richest's ore is drawn again, five times at most. That is judged right after the ore, before rocks, plants and the NavMesh. That was 33 of 150 maps for four bases and 40 of 150 for three (15 of 200 for today's two, where nothing changes). A fixed seed is never drawn again: `CampaignSeeds` and the evaluation pick fair ones once.
- **Seed 1000 stays as it is**, so 32 needs no new baselines for 1 v 1.

### 4.5 How it was measured

The generator's own terrain and ore code was compiled outside Unity from the frozen source, with the list of places in the place of A and B. Control: with two bases it puts all 40 outcrops of the saved seed-1000 scene where they are, within 0.1 mm. It does not cover rocks, groves, cover, the kept house or the NavMesh: `MapSweep` and `GroveBatch` check those in build 2.

The harness is kept in `Art/Source/staged/alliances32/` (not tracked; how to run it stands in `build.py`). Its `RingSpots`, `Home` and `Scatter` are a first version of the ring rule for build 2.

## 5. Allied knights

### 5.1 Strength: the same as any Mech

The notes said "one notch weaker, so the player still matters". **The author dropped it (card, 2026-12-23):** "no, dont need to be weaker". Both teams field the same number of knights, so it is fair without a factor, and U44 falls away.

What it leaves open is weight: two knights together against one army. T2 and T6 count the bases that fall to a pair alone. If the armies stop mattering, that goes back to him with the numbers; nothing is weakened unasked.

### 5.2 An ally's bay

- `MechBayRepairs` (`GameWorld.Mech.cs:241`) looks at every bay of the pact in reach. Own upgrades still come from the own bay only.
- **One gantry mends one Mech at a time,** its own first. Today there is no notion of an occupied gantry, so the bay has to remember whom it serves.
- A knight prefers his own bay unless an ally's is over about 15 s nearer, or his own is gone or unsafe (`BaySafe` `:854`). A Mech whose bay has fallen is no longer stranded.

### 5.3 The pair

The brain may read everything by design, so `GameBootstrap` hands it its allies' brains (`Partners`; today it has no way to them). Both follow the same rules, so nothing depends on who thinks first.

| Situation | Rule |
|---|---|
| Both want to mend | The one with less hull goes, the other holds the ground until he is back. Equal: the lower side number |
| One falls back with a hostile Mech after him | The other stands on his road home, unless his own hull is under half |
| Both choose prey | The second leans toward the first one's mark if it is in reach |
| One base is attacked | The nearer knight defends it |
| Two hostile Mechs can reach the fight | He does not take, or breaks off, a duel of one against two. Two against one is taken when his own base is quiet |

"The enemy" (`Foe` `:145`) becomes the base his staff has called a wave on, else the nearest foe's. Every `MechOf(1 - team)` becomes a loop over the foes.

### 5.4 Talk

- When one of these rules fires, the knight who acts says so in one line, and an allied player hears it. No lines go back and forth between knights. New lines follow the lore's section 13.
- An ally's knight also reports his landing, his fall, and going to mend. His other calls go to his own side.
- Five of the 538 numbered lines (407, 409, 437, 471, 473) are true only with two hosts on the field. A `Line` flag holds them back on any larger one, and `Check` runs both field shapes. No lore text changes.

### 5.5 Petitions to an ally's knight

`CmdMechPetition` (`:525`) names the asker as well as the knight. An ally's petition is heard, judged more strictly than his own staff's, and never `Home`: his road home is his own host's to ask. An allied staff may ask as well. `AskKnight` (`Commander.Petition.cs:95`) loses its limit to side 1.

### 5.6 An ally's deserters

Any knight of a pact may judge any of its deserters. The lore allows it: knights keep the oaths of all, and the verdict is each knight's own conscience.

- Their own knight gives his verdict first. If he spares them, or is not on the field, an ally's knight may give his, once for each camp, leaning by his own order as today (`Verdict`).
- One knight goes at a time, and only when he is free (`FreeForDeserters`).
- `Purging` belongs to the knight's side: `Hostile`, the Mech's guns and the shells ask whether knight and deserter are of one pact. A camp does not turn to fight an ally's knight (`DeserterHit`), and the dead count as put down, not as a kill or friendly fire.
- An allied player hears whose knight goes after whose men. The plea to leave a man lying (the campaign's R16) goes to whichever knight has the camp.

## 6. The staff

The [draft of 2026-12-15](two-vs-two-ai.md) stands as the plan for the AI, with the changes in 6.3.

### 6.1 What a staff knows of an ally

| | |
|---|---|
| **Sees** (shared sight) | Where the ally's units and structures are, their kind and hull, whether a structure is finished, whether a man is wounded or has deserted. What the ally's eyes see of a foe |
| **Is shown** | The ally's ore and supply, because a human ally's screen shows them |
| **Is told** | The six calls |
| **Never** | The ally's plan, squads, orders, targets, rally points, queues, research, opponent model, memory or personality |

**How the check enforces it.** Once `Sees` is true for allied units, nothing today stops code from reading an ally's queue. So:

- One file, `AI/AllyView.cs`, reads allied units and fills a small view a pass: army value and middle, bases, whether one is under attack, Mech and bay, ore and supply. Everything else under `AI/` reads the view.
- `ai_invariants.txt` gains a class `shown`, the members a screen shows of a unit. A new rule, SFAI5, reports an allied unit read outside that file, or any other member read in it. `controls.py` gets a planted case for each.
- `AtWar`, `Allied`, `PactOf`, `Foes`, `Allies`, `SideCount` and the map's list of places are free to read. Who holds which place is not: a staff learns it by looking.

### 6.2 Several foes

- **A view a foe.** Every `e…` field of `Snapshot` (`AITypes.cs:140`) moves into a `FoeView`, one a hostile side, and `Snapshot` passes the old names through to the **focus foe's** view. The 178 readers stay as they are, and with one foe nothing changes.
- **Threat is a third thing**: what stands near home, summed over all foes, for home defence only. Each `OpponentModel` reads its own foe's view, never the sum.
- **The focus foe** is scored by weakness at home, a short way there, an ally's call, a Mech away or gone, and being in a fight with someone else. It is kept 90 s at least, unless it falls or the own base is attacked.
- "Away from home" and "an outlying Foundry" are measured from that foe's own base. "Our half" becomes ground nearer an own or allied place than any foe's.
- **Base guesses:** on the 1 v 1 map today's three mirrors stay (`Perception.cs:96`), or the staff would know the foe's base from the start. On the others they are the map's places without its own and its allies': on the square, those same three mirrors.

### 6.3 Changes to the draft

| Draft | Built instead |
|---|---|
| 7: a new `Hostile(a, b)` | `AtWar(a, b)` |
| 9.2, 9.7: threat as a sum that each filter reads | A view a foe, with the sum apart (6.2) |
| 9.5: a memory entry a hostile Mech | Also a "seen falling" flag each |
| 10.2: the reserve goes as aid | Up to half of the main squad, at least four tenths stay. `ReserveGroups` is off, so the reserve is always empty |
| 10.2: "my ally is small" as a feature | A lean on the plan scores (`SetBias` `:106`). A new feature would throw away every player's learned weights |
| 12: an ally's plans block a site already | They will (2.4); today they do not |
| 13.3: "if the gantry is free" | The one-at-a-time rule (5.2) |
| 10.3 the player's calls first, 10.4 less teamwork at lower grades, 13.5 the notch | Dropped by the author's cards |
| 16: the 35 fps bar, all clocks staggered | 33 fps. Only sides 2 and 3 start their clocks half a period late, so a 1 v 1 keeps its rhythm |
| 16: the seed-1000 map changes | It does not |

### 6.4 The calls

`CmdSignal(side, kind, at, about, when)`: Attack, Help, Coming, Cannot, FallBack, Taking. Each costs one action, one every 3 s a side at most, and only allies hear it.

- **Every grade uses all of it:** timed arrival, the answer by striking the attacker's base, the pair's rules. A grade still sets how fast a staff acts (about 90, 180 or 330 actions a minute), so a Recruit does the same things later.
- **A human ally's call weighs as any ally's.** The staff answers every Attack and Help with Coming or Cannot, and joins from 0.6 of its own wave threshold. There is no switch. The player never commands an ally's men. The player's FallBack is a request too: the ally answers Coming (it breaks off) or Cannot.
- Every call shows as a ping and one line from that side's officer: who, then where.

## 7. On screen

| Part | Design |
|---|---|
| Side colours | By wing, for all four. `WingPaint.Apply` (`:44`) compares with the paint the prefab carries, not the side number, or side 2 in Green would stay red |
| Friend or foe | Wing colours stay. An ally's health bar and minimap dot carry a mark of their own, and only a foe's bar is tinted red. A switch in the settings shows own, ally and foe colours on bars, minimap and far markers |
| Fog | "Not side 1" becomes "not at war with me, or seen" (V5 to V9, H1) |
| Ally strip | Officer and wing, ore, supply, the Mech's state, the last call |
| Player's calls | Alt-click (Option on a Mac; with the mouse it is free, with a number it is a camera spot) on the field or the minimap: a foe's ground is Attack, own or allied ground is Help, ore is Taking. A second click on the same call takes it back. The same click on an ally's ping answers Coming. **Fall back** is a call of the player's too (answer 18); its gesture is settled in build 6 |
| Alarms | "Ally under attack" as one line and a ping, at most every 30 s |
| Setup | A row for the field (1 v 1, 2 v 2, three, four ways), which fills in the teams, and a row a side for team and wing. One difficulty for all. No wing twice. Default pairs by the lore: Kindlers with Bearers, Keepers with Returners |
| After the match | One officer line a hostile side. The Annalists' note comes from the staff that watched the player longest |

One accessor, `GameWorld.LocalSide`, answers "who is looking". It replaces the zeros in the view, and multiplayer (33) will need it.

**Records.** Team and free-for-all matches have their own lines in the service record. The staffs learn from them into their own block of the memory file, written by the one that faced the player longest. The 1 v 1 read of the player is not touched.

## 8. Checks

### 8.1 A 1 v 1 plays as before: the gate of every build

It cannot be proven by replay: Unity's crowd parts two runs of one build after 4 to 120 s (median 84 s). So:

1. **The same start.** `player_eval.py diff` between the build before and after, five seeds, two runs each. Old against new must part no sooner than old against old.
2. `MathChecks.Run`: 0 mismatches. The seed-1000 map: 841 plants, 125 blocking.
3. The trials `Tools/which_checks.py` names for the changed files.
4. Player Quicks in pairs. Then one Editor Full for builds 1, 4 and 8 (last: 18 of 20, 0 lost, b27b5b0, 2026-12-22).
5. **A two-side lint** (`Tools/two_sides.py`, build 1): counts `1 - team`, `team < 2`, `> 1`, `== 2`, `& 1`, `t < 2` loops and `winner` beside a number in `Scripts` and `UI`: 198 lines in 44 files at `71fae1a`, 63 in 19 after build 1. Its `LIMIT` only goes down, to a short list of allowed lines; each build lowers it.

### 8.2 New trials (`Editor/AllyTrials.cs`)

Each loads its own scene, hands its rules to `GameBootstrap.trialRules` and puts the bases of sides 2 and 3 down itself until build 3 does.

| Trial | Passes when | Build |
|---|---|---|
| `Sides` | Sides 2 and 3 see, are seen, can be targeted, win and lose; neutral stays neutral | 1 |
| `Sight` | What A sees, ally B sees and a third pact does not | 1 |
| `NoHostile` | Two allied armies in each other's reach for 300 s: 0 shots | 1 |
| `Fallen` | A side without a base fights on, and the match ends by pact | 1 |
| `Rings` | Every outcrop has its twin, every place is joined, on 200 maps a layout | 2 |
| `Help`, `Counter`, `JointWave` | As in the draft (15.3), aid drawn from the main squad | 6 |
| `MechPair`, `MendAtAlly` | As in the draft, and one gantry never mends two at once | 7 |
| `AllyVerdict` | An ally's knight puts a deserter down; the camp does not turn on him; never two knights at one camp | 7 |

### 8.3 Four staffs in the evaluation

The draft's six formats stand (15.1), all in the headless player (`player_eval.py`), which leaves the Editor free: T1 is today's 1 v 1; T2 two staffs against two scripted sides; T3 the same with and without the calls (`Commander.NoCouncil`, 20 games each); T4 a scripted "human" ally who calls on a timetable; T5 three and four ways, all staffs; T6 four staffs with places and wings swapped. Its numbers and targets stand as well (15.2).

- The line of a 1 v 1 game keeps its wording, because `player_eval.py` reads it. A bigger game adds the `team:` part.
- `ScriptedOpponent` draws from one fixed seed (`:23`). Sides 2 and 3 get their own, or two scripted allies would play as one.

### 8.4 Cost

Four staffs and four brains have never run together. Today two of each together stay under 6 ms a step at p99. After build 3 and again after 4: `-sfbench 240 -sfskipto mech` on the built player with four sides, against the **33 fps** bar, in the monthly run or on his word (full screen). The report gains events a second, which 33 needs. If it misses, in this order: one influence field a pact, sight budgets, slower clocks for sides 2 and 3. A lower supply cap would come last, and only on the author's card.

## 9. Build sessions

Each leaves `main` playable, ends with 8.1, and is reviewed at xhigh. One at a time on `World` and `AI`.

| # | Build | Size | Ends with |
|---|---|---|---|
| 1 | **The contract.** Numbers, questions, pacts, sight and the end by pact, friend and foe in every rule. The menu still offers two sides | L | `Sides`, `Sight`, `NoHostile`, `Fallen`; a Full |
| 2 | **The field.** Layouts, sizes, rings, the fair draw, previews | M | `Rings`, `MapSweep` and `GroveBatch` a layout; seed 1000 the same |
| 3 | **Three and four sides stand up.** A staff and a knight a side, each against its nearest foe only; colours, fog, a plain setup row; the league tool for four sides. No record or memory is written yet for such a match | L | T5 runs to the end; the first cost run |
| 4 | **Several foes.** A view a foe, the focus, threat, several hostile Mechs. *Free-for-all can be played* | L | T5; the cost run; a Full |
| 5 | **Allies, silent.** Ally marks and strip, setup by side, what is open to allies, the invariants' new rule. *2 v 2 can be played* | M | T2; the author plays one |
| 6 | **The calls.** `CmdSignal`, the council, the player's pings | M | `Help`, `Counter`, `JointWave`; T3, T4 |
| 7 | **Allied knights.** The pair, an ally's bay and deserters, petitions, talk | M | `MechPair`, `MendAtAlly`, `AllyVerdict`, `BayEdgeCases`; T2 |
| 8 | **Close.** Memory, records, tuning, docs, the lore's rules table | M | T6; a Full |

- Build 2 touches almost nothing build 1 does and could run beside it.
- The campaign's Act III needs builds 1 to 7. Backlog 33 needs build 1.
- Sizes are relative to each other, not a time.

**The sweep's 351 rows, each in one build** (checked by script):

| # | Rows |
|---|---|
| 1 | W and U but those below; B9, B10, B49; K5; S27; V30; H7, H33; E7, E8, E17, E18, E21, E22 |
| 2 | G all; E16 |
| 3 | V1 to V24, V26; H1 to H4, H13, H14, H17, H18, H28 to H31, H34, H36, H37, H40; B1 to B8, B11 to B18, B31 to B45, B47; S28, S34; K30; E1, E2, E6, E9 to E13, E19, E20, E23 |
| 4 | S1 to S10, S13 to S24, S29 to S31, S35; K1, K2, K8 to K14, K16 to K21, K25 to K28, K32, K33 |
| 5 | W46, W54; U45 to U48; S11, S12, S26, S36; V27 to V29; H5, H6, H8 to H12, H16, H19, H25 to H27, H32, H41 to H43; B19 to B30, B46 |
| 6 | S25; H15, H45, H46 |
| 7 | U22, U43, U44 (falls away); K3, K6, K7, K15, K22, K24, K29, K31, K34 |
| 8 | S32, S33, S37; H35, H38, H39, H44 |

## 10. Decided here, without a card

- One staff a side, no brain for a team, and no hidden shared state between staffs (the draft's 5.1).
- Allies are neighbours (4.1), and side 1 is always a foe of side 0 (2.1).
- One gantry, one Mech at a time (5.2).
- The player never commands an ally's men: the campaign says so already.
- The Season stays 1 v 1.

## 11. The author's answers

Cards of 2026-12-23. In bold where he chose something else than was recommended.

| # | Question | Answer | In |
|---|---|---|---|
| 1 | Map with four bases | 320 m | 4.1 |
| 2 | Field with three sides | An even triangle with free ore fields | 4.1 |
| 3 | Sight between allies | Shared, always | 2.5 |
| 4 | A fallen side whose ally stands | Its men fight on under their own command | 2.6 |
| 5 | How much weaker an allied Mech is | **Not at all** ("no, dont need to be weaker, why they should") | 5.1 |
| 6 | A petition to an ally's knight | Heard, judged more strictly, never "come home" | 5.5 |
| 7 | An ally's deserters | **Any knight of the team may judge them** | 5.6 |
| 8 | What is heard of an ally | The important things: landing, fall, mending, acting together; an attack on its base | 5.4, 7 |
| 9 | The AI ally's difficulty | The match's | 2.3 |
| 10 | The player's calls | **The AI ally judges for itself** | 6.4 |
| 11 | Teamwork between AIs | **Full at every difficulty** | 6.4 |
| 12 | The ally's ore and supply | Shown, and known to an AI ally | 6.1, 7 |
| 13 | Gifts of ore | Not in the first version | 2.4 |
| 14 | Friendly fire toward allies | The same care and the same harm as with own men | 2.4 |
| 15 | What allies share on the field | **Everything**: hospitals, celebrants, rearming, smoke, morale | 2.4, 2.7 |
| 16 | How an ally looks | Wing colours plus a mark, a setting for friend-and-foe colours | 7 |
| 17 | Service record and AI memory | Counted, kept apart from 1 v 1 | 7 |
| 18 | May the player call Fall back (asked after the web research, backlog 32's Looked) | Yes, as a request: the ally answers and judges for itself | 6.4, 7 |

## 12. Not known yet

- What two full-strength knights together do to the balance (5.1).
- The frame rate with four sides, and what a 320 m NavMesh costs to build and rebuild.
- Whether a three-way field stalls while everyone waits for the others to bleed. T5 counts matches that reach the time cap.
- Whether rings are visible to a player as a pattern. If they are, the wander along each seam can differ from copy to copy; the twin must not.
- About half of `Commander.cs` was only searched by keyword in the sweep, so build 4 may find more one-enemy lines there.
