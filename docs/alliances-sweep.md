# General alliances: the two-side sweep (backlog 32)

Every place that assumes exactly two sides, one enemy, or a local player who is side 0. This is the first half of 32a. The [design](alliances-design.md) builds on it, and the build sessions (32b) work it off row by row.

- **State read:** commit `71fae1a`, 2026-12-23, from a frozen copy. The campaign foundations session (31 and 11) is changing `Game`, `World`, `AI` and the HUD, so line numbers will move: **go by the symbol, use the line as a hint**.
- **Method:** a pattern search over the C#, shader and UI files gave 1,747 lines (1,133 of them in Editor trials). Nine read-only scouts classified them, an area each, then looked for what a pattern cannot see. The session then checked every `team ==` and `team !=` comparison in `World` against the list, and 42 random citations against the source (none pointed at the wrong code; two bad line numbers found by other checks are corrected).
- **Not done:** nothing was run or measured. What was not read is listed at the end.

## 1. Result

**351 touch points**: 379 rows reported, 29 duplicates between areas removed, 1 added. A touch point is one symbol and one fix, and may cover several lines.

| Area | Rows | Touch points |
|---|---|---|
| World, core rules | W | 76 |
| World, units and side rules | U | 46 |
| Map generation and map readers | G | 27 |
| Staff AI | S | 37 |
| Mech brain and speech | K | 32 |
| View | V | 29 |
| HUD, menus, unit definitions | H | 41 |
| Match setup, evaluation, tools | B | 45 |
| Editor trials and generators | E | 18 |

Most of it is mechanical once two questions have one answer each: "are these two sides hostile?" and "is this a side at all?". The work that is not mechanical is in section 3.

## 2. What must be settled before any other line changes

1. **The number 2 is taken twice.** `Unit.team == 2` (and "above 1") means neutral: ore, boulders, creatures, the kept house. `GameWorld.winner == 2` means a draw. The third side would be blind, could not be targeted, and its victory would read as a draw. Neutral is also serialized into the neutral prefabs (`PrefabBuilder`) and is part of the trace hash.
2. **"Not mine" means "enemy", and "mine" means "friend".** Neither test knows an ally. Left as it is, an ally is shot at, blocks aid, raises the alarm, counts as an enemy in morale, odds and speech, and takes full splash damage.
3. **The name `Hostile` is in use.** `GameWorld.Hostile(Unit a, Unit b)` (`GameWorld.Morale.cs:142`) carries the truce and the punishment of deserters. The side-level question needs its own name or a clear overload.
4. **`factions` must stay indexed by side.** About 100 trial lines and every trace checksum read it. A fixed array of four would change every checksum of a 1 v 1, so it is sized by the match.
5. **`AI`, `PlayerProxy` and `MechBrains[0]`, `[1]` must stay as names.** 343 Editor lines use the first two.
6. **`MatchRules` is being written for two sides now** (session 31, in the working tree, not committed): `SideRules[] sides` holds exactly two, `Bars` lets a side above 1 raise anything, `wings` is a pair and `grade` is one value. Its header leaves the table of who fights whom to this item. It is the right home for sides, teams, controllers and start places.

## 3. The hard parts

1. **The staff's picture of the match has one enemy** (S2 to S20, S29 to S31): one base, one army history, one Mech, one opponent filter. About 178 lines read it. Two effects show the size of it: any Foundry more than 30 m from "the" enemy base is an outlying expansion, a second foe's main base included; and an army more than 45 m from that base is "away", which starts a counter-attack.
2. **What an ally may know of an ally.** Once `Sees` is true for allied units, code can read an ally's queue, orders and targets, and the invariants check says nothing. "An ally is told, not read" needs a rule the check can enforce (S36, S11).
3. **Sight.** Fog, explored ground and the spotted flag are held twice, a side each (W6 to W16). Holding them per team leaves about a dozen view readers unchanged and keeps 2 v 2 at one spotting test per unit, as now. A three-sided field needs two and a four-way field three, inside a shared budget (`SpotLinesPerPass` 600, `SweepsPerPass` 32).
4. **The fog drawn for the player is written as "not side 1"** (V5 to V9, H1): sides 2 and 3 would be drawn through the fog, on the field and on the minimap.
5. **Side colours.** Prefabs exist in two paints, and `WingPaint.Apply` skips the repaint when `wing == team`. Side 2 in Green or side 3 in Yellow, their natural numbers, would stay Red. The materials for all four wings exist, so this is code, not art (V1 to V4, E1).
6. **Own, ally and foe are not told apart anywhere on screen.** Everything is coloured by wing; the only cue is a tint toward red on a foe's health bar, so an ally of the Red wing would look hostile. The tactical view's 16 colour codes are all used.
7. **The Mech brain knows one foe, one foe Mech and its own bay** (K1, K6, K8 to K14), and has no reference to another brain (K34). `MechFriendsNear` keys its cache by `team & 1`, so side 2 would read side 0's list (W50).
8. **Losing the war** (U30, U36): soldiers desert when their side's army is under 0.7 of "the" enemy's. Against two or three foes added together that is nearly always true.
9. **The end of a match** (W3, W25, H33 to H36, B9, B10, B18, B25): two counters and a side number as winner, read by the menu, the report, the evaluation, the league and the AI's memory. What a fallen side leaves behind while its ally fights on is undecided.
10. **The guild remembers one enemy Mech a side** (W74). A second one overwrites the first, so Diggers would forget a danger they can see.
11. **Four staffs' cost is unknown.** Today both staffs and both Mech brains stay under 6 ms at p99, and matches peak at 60 to 165 units (median 143). Nobody has run four.

## 4. The map

- **The twin rule survives four bases.** Only the ore is mirrored, never the terrain. Two pairs of bases, each mirrored through the centre, need no change to the rule: `PlaceHomeSeams` runs once a pair, and every scattered deposit is already laid as twins.
- **Three bases fit it on a triangle** (found in the design, 4.1; the sweep first thought they did not). The mirror of a base is then not a base but free ground, which takes the twin of its ore and becomes a field to expand to.
- **Distances.** Today's bases stand 189 m apart on a 256 m map. Two more at a quarter turn put neighbours 134 m apart. Keeping 189 m between neighbours needs a map of about 360 m if they stay as near the edge; the design measured several sizes and takes 320 m (4.3).
- **Size is a constant today** (`HeightfieldGenerator.N` 128, `CELL` 2). A larger map also coarsens the grids with a fixed count: sight cells from 4 m to 6 m at 384 m, the fog picture from 2 m to 3 m a texel, and the AI's influence field with them. Fixed object counts (rocks, groves, cover, ditches) would spread thinner. No hard-coded map size was found in the shaders.
- **The layout must be known before the scene loads.** `MapRuntime` builds the map in `Awake`, before the menu has asked anything, so a change of field means a scene reload, as choosing a Season's area already does.
- **Seed 1000 can stay as it is.** Base positions draw no random numbers. With two bases and size 256 the map stays identical if new draws happen only for four bases; `SpawnOre` draws from the same stream as the layout, so a second pair's seams must not be laid between the first pair's and the scattered ore. The proof is cheap: 841 plants, 125 blocking. **This corrects the backlog, which lists 32 as a change to the seed-1000 map.**
- **Ore.** 40 outcrops serve two sides (14 at home, 26 scattered). Four sides need a number of their own.
- **Generation** takes about half a second of load now; about 1.2 s at 384 m is an estimate from the area.

## 5. The AI draft of 2026-12-15, checked

[two-vs-two-ai.md](two-vs-two-ai.md) holds up well: its counts are exact (18 lines of `1 - team`, 15 of `team > 1`, 44 of `enemyBase`, 73 of `eMech`), and most lines have only moved. These points are wrong or missing, and the design must not inherit them:

| Draft | Finding |
|---|---|
| 7: a new `Hostile(a, b)` | The name exists, for units |
| 8.2: 24 of the `eMech` lines are in `MechBrain.cs` | They are the end of the word `foeMech`. The Mech brain reads nothing of the staff's snapshot |
| 9.2 and 9.7: threat fields are sums, and each filter reads one foe | Both cannot hold: `OpponentModel` reads those same threat fields. Each foe's view needs its own copy, and the sum is a third thing |
| 9.5: one memory entry a hostile Mech | Also needed: one "seen falling" flag each. Today one flag drops every Mech entry |
| 10.2: send the reserve as aid | The reserve is always empty: `Commander.ReserveGroups` is off |
| 10.2: "my ally is small" as a feature for the plan choice | Changing the feature count throws away every player's learned weights |
| 12: an ally's plans block a site already | Structures do, plans do not (`CanPlace` skips other sides' plans) |
| 13.3: mend "if the gantry is free" | There is no notion of an occupied gantry |
| 13.3: a brain "can read its partner's state" | It may, but nothing gives it a partner |
| 16: a 35 fps bar | 33 fps since 2026-12-20 |
| 16: stagger the staffs' clocks | Only with three or more sides, or a 1 v 1 changes |
| Not mentioned | The invariants check (backlog 80) flags allied reads and the new start-place list until it is taught them; the ore each side remembers (81); statics marks (77); only side 1 may petition its knight (`AskKnight`); only side 1's staff hears its knight; `ScriptedOpponent` uses one fixed seed for every side |

## 6. Speech and text

- All 538 of the Mech's numbered lines were read. **Five are false unless exactly two hosts are on the field**: 407, 409, 437, 471 and 473. Line 412 is borderline. The other 532 hold for any field. The gate counts hosts, not teams: a 2 v 2 has four hosts.
- 407 and 409 are also sample lines in the lore (section 12). Holding them back on a larger field needs no lore change; rewording them would.
- Nine groups of tagged calls say "their Mech" or "their bay" and need to name the host once there are several (K18 to K21).
- The HUD calls every other side's Mech and soldiers "Enemy" (H9). The setup, the after-action report, the service record and the opponent's help page are all written for one officer across (H15, H16, H32 to H44).
- The lore already allows this item: "On a field of two wings against two that means four gantries and four Mechs", and names the usual pairs. It gives no rule for an ally asking another host's knight.
- **No letter key is free for a signal key.** Enter, F3, F4, F9, F10 and the punctuation keys apart from `/`, `,` and `.` seem unused, and so does Alt+click.

## 7. Checks

- **Nothing today tests more than two sides,** allied hostility, or the win rule itself.
- **"1 v 1 unchanged" cannot be proven by replay.** Two runs of one seed part after 4 to 120 s (median 84 s) because of Unity's crowd steering. The proof is a set: the seed-1000 map counts, `MathChecks.Run` (0 mismatches), the named trials in `Tools/which_checks.txt`, player Quicks in pairs, then one Editor Full (last: 18 of 20, 0 lost, 2026-12-22).
- **Trials stay valid**: 1,050 of 1,133 Editor lines stage a 1 v 1 and need nothing. 83 would leave out or misread a third side (E7 to E18).
- **Closest trials to build on:** `BugTrials.Sight` (shared sight), `FriendFireTrials.Rounds`, `.Mech`, `.Knight` (no hostility), `MechPlayerFlow` and `BayEdgeCases` (mending), `PetitionTrials` (two brains), `MapSweep`, `GroveBatch` and `MapChecks.Report` (maps), `WingTrials.Paint` (four colours).

## 8. Decisions this leaves

**All answered on 2026-12-23:** [design, section 11](alliances-design.md#11-the-authors-answers).

The design settles the technical ones. These are the author's, on top of the twelve in the draft's section 18:

1. Map size and layout: allies beside each other or opposite, how many outcrops, and what a three-sided field looks like.
2. How an ally looks on screen beside a foe, when both have wing colours.
3. What the player sees and hears of an ally: its Mech's calls, its cards, its alarms.
4. Whether the player may ever give an ally's units orders (the campaign says no: "An ally cannot be ordered").
5. Which of an ally's services are open: field hospitals, celebrants, rearming, drop-off, smoke.
6. Morale against several foes, and whether allies steady each other.
7. Whether a knight ever judges an ally's deserters by himself. The campaign's mission 16 needs it by script.
8. Whether team matches count in the service record.
9. Which officers and Annalists' notes appear when there are several.

## 9. The list

**Classes.** L: literal two. M: "the other one" (`1 - team`). N: neutral as above 1 or 2. H: "not mine" read as hostile. A: "mine" that must, or may, include allies. P: the player is side 0 or the AI side 1. E: match end. S: a one-enemy model. T: text. C: colour or prefab. D: data, format or size. G: map geometry.

`team` in the code means side. Numbers in square brackets, or after the closing bracket, are lines covered. "Draft" is the AI draft. File names are under `Assets/StarForge` unless a path says otherwise.

### W. World, core rules
In the Symbol column `W123` is line 123 of `GameWorld.cs`, `T123` of `GameWorld.Tactical.cs`, `G123` of `GameWorld.Guild.cs`; `.Name` is `GameWorld.Name.cs`.

| # | Symbol | Class | Assumes | Needs |
|---|---|---|---|---|
| W1 | `factions` (W222) | L,D | array of 2 | N from setup; side->alliance map (the new concept; `team` today = side) |
| W2 | Neutral literal `team=2` (W376,666,876,915; `.Ore`:106,183) | N | 2 = neutral | a `Neutral` constant outside the side range |
| W3 | `winner` (W230) | E,D | -1 none, 0/1 side, 2 draw | alliance winner; draw sentinel no id can take |
| W4 | `BeginMatch` Mech design (W432) | L | t<2 | loop sides |
| W5 | `Awake` lastSeen fill (W313) | L | 2 | loop |
| W6 | `vis/explored/lastSeen` (W241-243) | D | 2 grids | per alliance (shared sight) or per side |
| W7 | `Visible/Explored/Staleness` (W1430,1437,1444) | L | team>1 sees nothing | bound by count |
| W8 | `VisibleCell/ExploredCell` (W1449-1450) | D | index = side | index = alliance (callers FogOfWarRenderer) |
| W9 | `Sees` (T67-69) | N,A must | `e.team>1` neutral; `==team` own | neutral test; allied = seen; flag per alliance |
| W10 | `Unit.Spot/SpottedUntil`, `spotted0/1`, `seer0/1` (`Unit.Tactical.cs`:13-14,50,59-60) | D | two slots | array by alliance |
| W11 | `Notices` (T1267) | M | looker is `1-e.team` | pass the looking alliance in |
| W12 | `TrySpot` (T1295) | D | `side==0?seer0:seer1` | index |
| W13 | `TickSpotting` (T1329,1336,1337) | M | one side to spot for | each hostile alliance |
| W14 | `UpdateSight` (T1345,1346,1353,1360,1369-1372) | L | two grids, `vis[e.team]` | `vis[allianceOf]`; neutral test |
| W15 | `UpdateSight` player flags (T1389) | P | `team==0 \|\| Sees(0,e)` | local side/alliance |
| W16 | `RevealShooter` (T767,768,773) | M,P | `1-s.team`; side 0 draws | all hostile alliances; local side |
| W17 | `Spawn` supply cap (W483) | L | team<2 | is a side |
| W18 | `Damage` alarm/retaliate (W506,508,512-516) | A must, L | only own side is friendly; team<2 | `ownSide` = allied; ally under-attack ping is a choice |
| W19 | `Damage` CreditKill (W532) | H,N | `!=team`, <2 | hostile |
| W20 | `StructureFires` (W577) | N | team>1 | neutral test |
| W21 | `Kill` bookkeeping (W615,616,620,621-628,631,632) | M,A | killer is `1-u.team` | credit `source`'s side (null for ore burst, some crash/rubble: needs a rule); `byOwnSide` allied; `executed` stays own-side |
| W22 | `Kill` reactor splash (W641) | L | e.team<2 | not neutral |
| W23 | `CompleteConstruction` bay (W688) | L | <2 | is a side |
| W24 | Supply recount (W772,777) | L | `[0]`,`[1]` | loop |
| W25 | Win check (W796,802,805-811) | E,S | a0/a1; `winner=1-ReckoningTeam`; cheater 0/1 | per-side alive, alliance eliminated; `KeepsAlive` and reckoning are in excluded partials |
| W26 | `UpdateProjectiles` splash (W1677,1680,1681) | N,A must | `e.team==p.team` is the only friend; else full enemy hit, incl. structures and by flak/AA bursts | allies get the own-side rules |
| W27 | `NearestEnemyInReach`, `NearestEnemy`, `EnemiesNear` (W1143,1174,1195) | H,N | `!=team && !=2` | `Hostile(a,b)` |
| W28 | `NearestFreeNode` load (W1284) | A choice | counts own harvesters only | ally crowding on shared seams |
| W29 | `CanPlace` plans (W1376,1379) | A must, L | only own plans block; team<2 | allied plans block too, else one is struck at raise |
| W30 | `NearestDropoff`, `HasComplete` (W1246,1364) | A choice | own only | decide: no shared drop-off/tech (safe default) |
| W31 | `CmdAttack` (W1822-1849) | H | no hostility check at all; callers filter | refuse allied targets |
| W32 | All `Cmd*` (W1768-2029, `CmdCancelPlan` G167) | S | none takes or checks the acting side, except `CmdBuild(int)` | selection/AI must not hand over ally units; or add an acting side |
| W33 | `CmdBuild(sel)` (W1924) | L | u.team<2 | is a side |
| W34 | `CmdBuild(int)` (W1962) | L | team>1 rejected | bound |
| W35 | `CmdCancelConstruction` (W2025) | L | <2 | is a side |
| W36 | `CmdSmart` (W2043,2046,2047,2049, help loop 2052-2060) | M,H,A | `u.team!=hovered.team` = attack; help-build has no owner check | hostile = attack; ally = move; helping an ally's site is a choice |
| W37 | `TellNoAim` (W2069) | H,L |  | hostile |
| W38 | `Refuse` (W2078) | P | team 0 hears | local side |
| W39 | `SayWhy` (`.SayWhy`:26) | P | team 0 | local side |
| W40 | `StruckOnLine` (T701-703,707,714) | H,A must | `o.team!=s.team` = enemy | allied: friend rules; allied structures stop rounds but take none; allied Mech unharmed like own |
| W41 | `FriendInLane` (T669) | A must | own only | allied |
| W42 | `RoundStrikes` (T637) | A must | friend = same team | allied |
| W43 | `SuppressAlong` (T620) | H,N | allies suppressed | hostile only |
| W44 | `PickShootable`, `NearestThreat`, `FindCover` enemy mass (T327,803,1073) | H,N |  | hostile |
| W45 | `SmokeScreens` (T557), `OwnSmokeBlocks` (`.FogFire`:25) | A should | own smoke only | allied smoke counts as own |
| W46 | `NoteLoss/Company` (T833,841) | A choice | morale from own men | do allies steady/shake? |
| W47 | Shot stats `RoundsAt/StruckAt int[10]` (T33,473-476) | D,L | team x5 + mode | size by sides (out of range at side 2) |
| W48 | `shelterTeam` from threat (T897,917,926) | M | `threat.team==0?1:0` | use the looking unit's side/alliance |
| W49 | Friendly tanks as cover, `TakenByFriend` (T1026,1214; `.Brace`:119) | A should | own only | allied |
| W50 | `mechFriends[2]`, `mechFriendsAt[2]`, `side = m.team & 1` (`.Friends`:18,19,25,32-35) | D | side 2 shares side 0's cache | size by sides, no `&1` |
| W51 | `MechFriendsNear` (`.Friends`:43) | A must | knight spares own only | allied |
| W52 | `LandCrash` (`.Air`:102,112) | N,A must | team>1; own = same team | neutral test; allied |
| W53 | `PopFlares` (`.Air`:225) | A should | skips own missiles | allied |
| W54 | `NearAirfield` (`.Air`:240), `NearTankDepot` (`.Vehicles`:317), `NearOwnDepot` (`.Grenades`:328) | A choice | rearm/restock at own only | author allowed Mech mending at an ally bay; decide these |
| W55 | `ChaserBehind` (`.Air`:255) | H,N |  | hostile |
| W56 | `BraceFace` seen enemy (`.Brace`:35) | H,N |  | hostile |
| W57 | `BraceFace` fallback (`.Brace`:40) | M,G | `StartPos(1-team)`, clamped to 0/1 | nearest/chosen hostile base |
| W58 | `PickOpen`, `NearestAntiTank`, `PickGunTarget`, `TankMainTarget` (`.Vehicles`:90,155,194,257) | H,N |  | hostile |
| W59 | `Landed` dive, `FlashBurst` (`.Grenades`:182,237) | N | team>1 | neutral test |
| W60 | `FriendWithin`, `FriendsClear` (`.Grenades`:191,296) | A must | own only | allied |
| W61 | `FragBurst` (`.Grenades`:205,206) | N,A must | own = same team | allied |
| W62 | `EnemiesRound` (`.Grenades`:316) | H,N |  | hostile |
| W63 | `tanksAlive[2]`, `TanksAlive`, `TankInWay`, `HulkBusy` (`.Hulks`:35,44,46,110,122) | D,L,N | 2 sides | size by sides; neutral test |
| W64 | `BurstOre` (`.Ore`:162,176) | N | 2 neutral, <2 side | neutral test |
| W65 | `OreBurstKills/WorkerKills/Harm[2]` (`.Ore`:48,49,64,65,178,179) | D | 2 | size by sides (AIEvalRunner:823-824 prints [1]/[0]) |
| W66 | `PlanRubble` (`.Rubble`:65,111,112) | N | team>1 | neutral test |
| W67 | `LandRubble` (`.Rubble`:149,161) | N,A choice | own = same team, decides who is credited | is an ally of the owner "own"? |
| W69 | Guild memory arrays (G76-81; `BeginGuild` G95) | L,D | `[2]` | per side |
| W70 | Own-plan queries `PlanAt/PlanNear/PlansOf/SeamUnderPlan` (G113,125,136,407) | A choice | own only | `SeamUnderPlan`/`PlanNear` should include allies; the rest stay own |
| W71 | `StrikePlan` (G177,179) | L | team<2 | is a side |
| W72 | `NudgeOff` (G251) | A must | moves own idle men only | allied too, else the plan is given up repeatedly |
| W73 | `GuildDanger` (G290), `GuildJudge` (G665) | L | team>1 exits | bound |
| W74 | One enemy Mech: `guildMechAt/Seen`, `guildFled`; `MechDanger`, `MechDrives`, `MechOverSeam`, `WayInDanger`, `WayNearsMech`, `OffWorkNearMech`, `NearestDanger`, `GuildMechProbe` (G292-345, 392-420, 913-922) | S | a single hostile Mech; two sightings overwrite each other | per hostile Mech; allied Mech never a danger |
| W75 | Seam load `guildLoad0/1`, `LoadOf/AddLoad` (G425,429,493; `Unit.Guild.cs`:20) | D | two sides | array |
| W76 | `TickGuild` gun knowledge and pass (G496-518) | M,L | `other = 1-u.team` | every hostile side that Sees; loop sides |
| W77 | `NearTheirStructure` (G481) | H | `!=team` (an ally's building bars seams) | hostile |

### U. World, units and side rules
`W.Name` is `GameWorld.Name.cs`.

| # | Symbol | Class | Assumes | Needs |
|---|---|---|---|---|
| U2 | neutral guards `team>1`, `<2` (W.Mech:243,548,569; Roster:188,195,217,235,247; Wounds:213; Squads:201,320; Morale:195,196,291) [14] | N | above 1 is not a side | one `IsSide(team)` |
| U3 | side range guards (W.Mech:48,49 `MechOf`/`BayOf`, 527; Roster:133 `HunterBarred`,155 `TrainBarred`; Sanctuary:80; Morale:129 `MoraleOf` clamps 0..1,132,136; Cheat:58) [10] | L | `team<2` | side count. The clamp at 129 would silently alias sides 2/3 to 1 |
| U4 | `GameEvent team = 2` (Vegetation:771,835,911,1007,1039; Night:203) [6] | N | 2 is "no side / both camps" | Neutral constant |
| U5 | `TickMechBays` (W.Mech:106) [1] | L | loop to 2 | loop sides |
| U6 | `morale[]` and loops (W.Morale:115,169,218,226) [4] | L | 2 states | per side |
| U7 | squad counters (W.Squads:60 `reportedSide`,67,69,75,76,77,149,400) [8] | L | `[2]`, clamps 0..1 (400 clamps `StartPos`) | per side. AIEvalRunner:766 prints `[0]`,`[1]` |
| U8 | `hidingSince`/`turnedOutAt` (W.Sanctuary:58,59,77) [3] | L | 2 entries | per side |
| U9 | `BeginCelebrants` (W.Celebrants:84) [1] | L | 2 sides x 3 | loop sides (12 in a four-way) |
| U10 | `StampFlares` (W.Companies:188) [1] | L | flare reveals to 2 sides | all sides or teams |
| U12 | `TickAid` `sent0/sent1` (W.Wounds:347,352,376) [3] | L | one aid per tick per side, two flags | mask or array |
| U17 | `Hostile` (W.Morale:143) [1] | H N | different team is hostile | `!Allied(a,b)`. Purge clause: any knight of the team (the author's card, design 5.6) |
| U18 | `NearestEnemyInBand`, glaive bounce (W.Roster:70,627) [2] | H | `o.team==u.team \|\| 2` | hostile test |
| U19 | flame cone, salvo splash (W.Roster:431,584) [2] | H | `EnemiesNear` includes allies at full damage | hostile test; allies under friendly-fire rule |
| U20 | cone friend lookup (W.Roster:278) [1] | A | friend = same team, so fire is not held for an ally | allied |
| U21 | `LandingDamage` (W.Mech:232) [1] | H | harms allies | hostile |
| U22 | `CmdMechPetition` (W.Mech:531,532) [2] | H A | ally target reads as Strike; Home only at own Foundry/bay | hostile; decide Home at an ally's |
| U23 | Mech rail friendly test (W.Mech:390) [1] | A | only own side routes to `MechStrikesFriend` | allied |
| U24 | squad `Assess` threats (W.Squads:333) [1] | H | ally counted as threat | hostile |
| U25 | `ArmedEnemyNear` (W.Wounds:389,390) [2] | H | ally blocks aid | hostile |
| U26 | `StraysOnLine` (W.Wounds:414,429) [2] | H | own rounds skip only own wounded; ally's tent is a target | allied |
| U27 | `StraysInBurst` (W.Wounds:468,469) [2] | H | ally's wounded hit as enemy, shooter credited | allied |
| U28 | `KnightMark` (W.Companies:289) [1] | H | `mark.team == y.team` | hostile |
| U29 | target-team tests (Unit.cs:611,620,840; Unit.Tactical:123; Unit.Air:97,113) [6] | A | only own team dropped or refused | allied (97: missile lock on ally aircraft) |
| U30 | `Crisis` exchange and odds (W.Morale:265,303) [2] | H S | every other team is "dealt"/"theirs" | exclude allies, or add them to own |
| U31 | `BreakWeight` via `EnemiesNear` (W.Morale:408) [1] | H | allies count as threat | hostile filter |
| U32 | `MechArmoury.Read` (MechArmoury:48) [1] | H | ally's army counted as threat | hostile only |
| U33 | facing the foe: `DropSpot`, `DropMech` (W.Mech:159,187), rally (Unit.cs:1055) [3] | M G | `StartPos(1-team)` | nearest hostile start or map centre |
| U34 | `FitOutMech` / `Compose(other)` (W.Mech:202; MechArmoury:159) [2] | M S | avoids copying one other Mech | list of others; decide whether allies count |
| U35 | armoury foe bay, `Threat.enemyMech` (MechArmoury:34,65,67,69) [4] | M S | one future enemy Mech | each hostile bay; a count, not a bool |
| U36 | `SideStrength(1-t)` (W.Morale:259) [1] | M S | one opponent's army | sum of hostiles versus own (or own team) |
| U37 | `ReckoningTeam`, `BeginReckoning` (W.Cheat:50,51,75) [3] | S E | one reckoning, ended by `winner = 1 - ReckoningTeam` (W.cs:808-811) | team result; decide what a cheater's allies get |
| U38 | `EnsureCamp`, `Clearance` (W.Morale:458,459,460,523) [4] | G A | corner behind own base; keeps off own structures only | check 3/4-base and same-corner layouts; include allies' structures |
| U39 | `RaiseNight` (W.Night:193,198) [2] | P T | `StartPos(0)`, "both camps" | local side's start; "every camp" |
| U41 | `TellKnightsMen` (W.Companies:302,304) [2] | P | `u.team == 0` | local side |
| U42 | LaneHeld `SayWhy` (Unit.cs:712) [1] | P | `team == 0` | local side |
| U43 | `MechBayRepairs` (W.Mech:244) [1] | A required | only `factions[m.team].bay` | nearest allied complete bay within reach. Callers choosing where to go: AI/MechBrain.cs:209,283; MechBrain.Night.cs:79; MechBrain.Petition.cs:202,231,301; Commander.cs:1864; Commander.Petition.cs:125; FXDirector.Mech.cs:809 (arcs) |
| U44 | Mech strength (MechCore:112 `MaxHp`,130 `DamageMul`,211 `Init`) [3] | A required | one scale for all | nothing: the author dropped the weaker allied Mech (design 5.1) |
| U45 | hospitals: `AfterShock`, `NearOwnWorks`, `HospitalFor`, celebrant drag (W.Wounds:138,151,241; Celebrants:338,354) [5] | A choice | own side only | decide whether allies share tents and Wains |
| U46 | comrade aid (W.Wounds:356,368) [2] | A choice | own men only fetch; other side's celebrant relieved | decide |
| U47 | celebrants `PickPatient`, `Relieves`, count (W.Celebrants:246,253,255,283,321) [5] | A choice | `w.team != c.team` is "other side" (20 s `EnemyGrace`, `CelebrantTendsEnemy`) | allies as own, probably |
| U48 | `DouserScreens`, `ScreenAim`, `AircraftNear` (W.Companies:63,79; Squads:363) [3] | A choice | support serves own side | decide |
| U49 | own smoke (Unit.FogFire:40,68,74; Unit.Tactical:194,195) [5] | A choice | `OwnSmokeBlocks` (W.FogFire:25) matches `c.team==team` | probably allied |
| U50 | `DeserterHit` (W.Morale:208) [1] | A | an ally's hit rouses the camp | allied; decide whether allies fire on your deserters (U17 says yes unless changed) |
| U51 | ore drop-off and seam (Unit.cs:891,916,928,953,958,972) [6] | A choice | own Foundry, own crowding count (`NearestDropoff`, `NearestFreeNode`) | decide; keep own as default |
| U52 | `MechParts.Name` (MechParts:500-502) [3] | S | independent draws; 4 pilots can share a name, callsign or order | de-duplicate, at least callsigns |
| U53 | `MechCore` friend and target tests (Mech/MechCore.cs:389,456) [2] | A,H | `t.team == unit.team` is the only friend | allied |

### G. Map generation and map readers
`MG` is `MapGenerator.cs`, `HFG` `HeightfieldGenerator.cs`.

| # | Symbol | Class | Assumes | Needs |
|---|---|---|---|---|
| G1 | `MapGenerator.BaseA/BaseB` (MG:38-39), public static, plus `Generate` (MG:82) | G | two fixed places | a layout input (list of 2 or 4 places); default must equal today's two |
| G2 | `HeightfieldGenerator.Generate` (HFG:346, 394-403) | G | flatten A, B; 8 corridor attempts on A-B | flatten all places in fixed order; connect every place to A |
| G3 | `ShapeShores` (HFG:272, 287) | G | beach mask fades 36-48 m from two | min over all |
| G4 | `Reconnect` (HFG:258-262) and loop (MG:95-101) | G | one A-B pair, `r.corridors < 4` total | loop over every place; limit per pair (MapSweep reads `>= 4` as used up) |
| G5 | `BuildHeights` dBase (MG:149) | G | min over 2 | min over all |
| G6 | `SplatAt` dBase (MG:246), public static | G | trampled pads at 2 bases | reads the current layout. Also called by `View/FXDirector.Ground.cs:35` and the backdrop |
| G7 | `PlaceMapObjects` start loop (MG:952-962) | L,G | `t < 2`, `startLocations[t]`, `Take(7.5 m)` | loop over places; resize array; remove stale `Start_n` on regeneration |
| G8 | `MapInfo.startLocations` (`MapInfo.cs:12`), `StartPos(team)` (`:29`) | L,P,D | 2 entries, "0 player, 1 AI", indexed by team | places list plus a side-to-place map. The saved scene serializes the array, so changing the initializer alone is not enough (`Battlefield.unity` holds two) |
| G9 | ore reach and boulder targets (MG:968, 977, 980, 986) | G | `Flood(BaseA,BaseB)`; `targets={BaseB}` | all places as seeds and targets. Seeding the flood from all hides a cut between them, so connectivity must be checked first |
| G10 | boulder keep-off (MG:1001), scenery (MG:1054) | G | 30 m / 34 m from A, B | all places |
| G11 | `PlaceVegetation.DBase` (MG:1166), used at 1229, 1319, 1363, 1384, 1398, 1415 | G | min over 2 | all places |
| G12 | `mustReach` (MG:1222-1224), NavMesh links and `unreachable` (MG:1240-1272), grove test (MG:1302) | G | `BaseB` only; "from base A" | add all places (flooding from A is enough once they are targets) |
| G13 | `PlaceHomeSeams` (MG:1467-1501); `Result.homeOre/homeForced` (MG:58-59) | G,M | one pair; 14 outcrops; one forced flag | once per pair; OR the flags; 4-base runs need their own draws (section 4) |
| G14 | `PlaceScatteredOre` (MG:1456-1458, 1564-1598) | G,L | 26 scattered and `BigPairs` 2 for two sides; 36 m from A, B | exclude all places; counts per layout (4 sides share today's 40 outcrops, about 10 each); more big pairs |
| G15 | `PlaceSanctuary` (`MapGenerator.Sanctuary.cs:48-50, 67-68`) | G | house beside THE A-B line, 62 m from both | choose an axis (map centre, or a pair); 62 m from all. `:124, :138` (path from place 0) are safe once all connect |
| G16 | `DigDitches` (`MapGenerator.Cover.cs:106,120`) | G | 45 m from A, B | all places |
| G17 | `PlaceCover` (`Cover.cs:170, 245, 299`) | G | 42 m (48 for cloisters) from A, B | all places; `CoverLines` 11 / `CoverRuins` 6 per size |
| G18 | `CoverCut` (`Cover.cs:466-493`, hits 471-472, 482, 488) | G,L | only A-B and ore from A or B | every place to every other; one missing NavMesh sample returns "not cut" |
| G19 | `MapRuntime` / `MapKit` input (`MapRuntime.cs:29-35`) | G | no layout or size input; fixed seed 1000 | read layout from `MatchSettings`/eval override; four-side eval and bench need their own fixed layout |
| G20 | `Season.AreaPreview` (`Game/Season.cs:191-227`; 195-196, 217) | G,D | generates with A, B; 2 dots; cache keyed by seed only | take the layout; key the cache on it |
| G23 | `MapBuilder` (`Editor/MapBuilder.cs:43-44, 720`) | P,G | editor camera on `BaseA`; `Size` const | follow the layout default |
| G24 | `Fauna.BaseDistance` (`View/Fauna.cs:249`) | G | min over 2 | all places |
| G26 | `MapChecks.Report` (`Editor/MapChecks.cs:98-100, 135-138`) | G | connected = A-B | all places, ground and foot |
| G27 | `GroveGridReport` (`Editor/AgentInbox.cs:1185-1199`) | G | `BaseA/BaseB` marks and route | all places |
| G28 | `GroveBatch` (`AgentInbox.cs:1238-1267`), `IslandBatchRunner` (`:2719-2728`) | L,M,D | ore-short test against `ScatteredOre`; `t<2`, `enemy = StartPos(1-t)` | layout parameter; per-layout counts; loop sides and hostiles |
| G29 | `MapSweepTrial` (`Editor/BugTrials.cs:3956-4090`; 4027-4051) | G | A/B sampled and pathed | sweep each layout (2 and 4) |
| G30 | Map trials with A/B checks: `OreTrials.Reach` (`Editor/OreTrials.cs:47-48`), `SeasonTrials` ore halves (`Editor/SeasonTrials.cs:439-446`), `SanctuarySweep` (`Editor/SanctuaryTrials.cs:476-477`) | G,L | two bases; "side A/B" equal ore by nearer base | per-pair totals (the twin check at 444-446 is already correct) |

### S. Staff AI
`C` is `Commander.cs`, `P` `Perception.cs`.

| # | Symbol | Class | Assumes | Needs |
|---|---|---|---|---|
| S1 | `Perception.Observe` P:153,170,174,203 | M | `enemy = 1 - team`, `e.team != enemy` | Loop over hostiles; still exclude neutrals |
| S2 | `Remembered` AITypes:121; matching and `fellNow`/`ForgetFallen` P:174,217,249,371 | S | No side on an entry; matched by type and distance only | Add side to entry and `fellNow` tuple |
| S3 | Mech entry P:170,261,390,407,426 | S | One enemy Mech: `reach = float.MaxValue` merges any sighting into it; one `mechSeenFalling` bool drops **every** Mech entry | One entry and one fall flag per side |
| S4 | `eMechAntiLight/HpFrac/DesignKnown` P:17,238,324 | S | One design | Per side |
| S5 | `aggrT, aggrScore, armyEst, commitPeak, commitFlow` P:20-23,32 (updated 123-143) | S | One foe's history | Per foe (section 5) |
| S6 | "Our half" P:152,226 (`cameAtUs` flow), 337-338 | S/G | One `theirs` point | Per foe |
| S7 | Base belief P:286,292,345 | S | First remembered Foundry of anyone is THE base | Per foe |
| S8 | `BaseGuesses` P:96-99 | G | Three mirrors of own start; includes an ally's | Start places minus own and allied |
| S9 | `eArmyAwayFromHome` P:351,357; C:2404; `StrategySelector`:336,347 | S | >45 m from the one base = away. A second foe's army at home counts as away and triggers CounterAttack | Per foe base; focus foe only |
| S10 | Enemy block of `Snapshot` AITypes:157-190; `AIDebug` 272-273 | S | One enemy | A view per foe plus focus |
| S11 | Own/ally split P:161 (`w.Plans`), 177 | A design | Only own units and plans counted; allies invisible to the staff | Decide what an ally contributes |
| S12 | Local strength: `InfluenceMap.Build`:68; C:2299-2300, 2359 | A must | Friendly channel is own units only, so it retreats and raid-bleeds beside an ally as if alone | Allied units in the friendly channel |
| S13 | "Face the enemy" C:913,968,2571; `Commander.Truce`:47; `Commander.Wounds`:32 | G/M | `enemyBase` or `BaseGuesses[0]` (rotational mirror, maybe an ally) | Nearest hostile start or focus |
| S14 | `RunScouts` C:1998,2009,2050-2053,2061 | S | Scouting stops once one base is known; staleness of one base | Scout each foe; split places with ally |
| S15 | `Sweep` C:2877 | G | Sweeps the guesses | Start places |
| S16 | Mop-up C:2093,2290,2460-2461; `TheirStrength` 2901 | S | `eFoundries == 0` summed; one `sawFoundry` | Per foe |
| S17 | Mech judgement `Plan`/`MechNeed`/`MaxingOut`/windows C:56,63,69,98,118,2473,2485,2491,2498,2749 | S | One enemy Mech, "home" = the one base | The Mech to fear plus per-foe home; `MechWorth(side)` |
| S18 | `mechRepulses` C:189,2774; `lastFailedApproach` | S | One Mech and one road | Per foe |
| S19 | Wave target C:2596; `OutlyingFoundry` 2798; `TargetOf` 2830 | S | A Foundry >30 m from `enemyBase` is an "outlying expansion", including another foe's main | Filter by focus foe |
| S20 | Target gone C:2701 | S | Nearest remembered structure of any foe | Focus foe first |
| S21 | Harass victim C:2344 | N/H | `e.team == team \|\| e.team == 2`; with 4 sides, 2 is a real side | `!Hostile` |
| S22 | Focus fire C:2947,2957 | N/H | Same | `!Hostile` |
| S23 | `StrikeMark` `Commander.Petition`:174 | N/H | `team > 1` neutral; an ally would be a mark | `!Hostile` |
| S24 | `AskKnight` `Commander.Petition`:97 | P | `team != 1` returns: only side 1 ever petitions | "No human holds this side" (an AI ally must pass) |
| S25 | Home defence C:~2150-2265 (`divertAt` 2264) | A design | Own base, 55 m only | Ally aid |
| S26 | `NearOwnFoundry` C:1299, `NearTheirStructure` C:1518, `ExpansionSite` C:1352 | A | Would expand onto an ally's field | Allied structures and plans pass a site over |
| S27 | `EndMatch(bool aiWon)` C:3114 (caller `Game/GameBootstrap.cs:210`, `winner == 1`) | E | Side 1 wins | Team result |
| S28 | Seeds C:240,241,284,310; `StrategySelector`:123; only two distinct seeds passed (`GameBootstrap`:173,180) | D | Two Commanders | Per-side seed, else twins; keep 1v1 draws unchanged |
| S29 | `Advantage`, features `StrategySelector`:54-55,319,324 | S | Own army vs summed foes, ally ignored | Define per team or focus |
| S30 | `OpponentModel` :25-26,39,141-143; `styleAccum` C:719 | S | One filter | One per foe |
| S31 | `ThreatOfEarlyAggression` C:964; `MostValuableQuestion` C:2062 | S | Same | Combine or focus |
| S32 | `AIMemoryData` AIMemory:19-23,44-45; C:3114-3142 | D | One player profile, one weight set, `aiWins` | Team block (draft 9.8) |
| S33 | Officer per wing AIMemory:41,151-170 | D | One across wing | Two sides of one wing share an officer name |
| S34 | `EvalOverrides`:28-30,33,38-39 | L | `Sides[2]`, `For` accepts 0/1, `Wings(w0,w1)`, "two different wings" | N sides |
| S35 | `ScriptedOpponent`:60 | M | `foe = StartPos(1 - team)` | Nearest hostile start; it also shares `Rng(99)` across sides |
| S36 | `Tools/ai_invariants` (`AiInvariants.cs`:415-457, `ai_invariants.txt`) | A | No notion of ally | Teach it allied reads, start places and the new predicates (section 5) |
| S37 | `docs/ai.md` player text (keep in step with `HUDController.OpponentHelp`); `AI/CLAUDE.md`:7 | T | One opponent, Commander for team 1 | Rewrite |

### K. Mech brain and speech
`MB` is `MechBrain.cs`; `Pet`, `Esc`, `Fr`, `Ni` its partials `.Petition`, `.Escort`, `.Friends`, `.Night`; `MS` is `MechSpeech.cs`.

| # | Symbol | Class | Assumes | Needs |
|---|---|---|---|---|
| K1 | `Foe` MB:145; uses MB:374,759-760,881,889,1124,1145,1167,1467-1468, Esc:37 [13] | M,G | one enemy start `1 - team` | current/focus hostile start (nearest, or staff's focus) |
| K2 | `HomeSide`/`Guard`/`BaySafe` gate MB:213,856,872,879-880 [5] | G | "own half" = nearer own base than Foe | own-team ground against all hostile starts; an ally's bay counts |
| K3 | `PlayersSide` MB:120-121,158,972-975,997,1203-1204,1377; Pet:218 [9] | P | team 0 talks and is Guardian; every other knight is mute and tells a Commander | local side vs allied-of-local (calls, inbound, petition answers heard by the player) vs hostile; Doctrine of an allied AI knight |
| K5 | `Final` MB:158 (with MS:904-905,1114-1119) [4] | E | `winner` is a side, 2 = draw | winning team; draw code moves; a side out while its ally lives |
| K6 | Own bay only: MB:209,283; Pet:202,231,301; Ni:79 [6]. World: `MechBayRepairs` GameWorld.Mech.cs:244 `factions[m.team].bay` | A (must) | mends only at own bay | a "best usable bay" over allied bays (rule, `BaySafe`, `Dock`) |
| K7 | Own-bay-lost call MB:1199-1201 [2] | T,A | "I cannot be repaired now" | false while an allied bay stands |
| K8 | Single foe Mech: MB:295-296,798-801,819,1021,1166,1282-1284; Pet:242-243 [11] | M,S | `MechOf(1 - team)` | loop over hostile Mechs: duel, avoid radius, strike balance, petition "their Mech", `FreeForDeserters` |
| K9 | `shyOf/shyReach/shyUntil` MB:60-61,340-342,435-442 [9] | S | one Mech to shy from | one per threatening Mech, or nearest |
| K10 | Advise flags `sawEnemyMech/halved/halvedAt/enemyMechsBefore` MB:83,86,94,1022-1055 [8] | S | one warning, one fall | per hostile side; "halved" only for hostile knights of the order |
| K11 | `Ratio` MB:636-665 [3] | N,H,A | `team>1` neutral, `!=team` enemy, only own units are friends | allied units in friend power (must). In FFA, two mutually hostile foes near a point are summed as one force |
| K12 | Hostile filters MB:547,560,693,763,807,848,863,1121,1154,1476; Esc:125,127,139; Pet:291 [14] | H,N | `team == mine \|\| team > 1` | `Hostile(team, e.team)` |
| K13 | Other side's Mech/bay state MB:811,1046,1155,1190,1195 [5] | M | `factions[1 - team].mechDropped/mechLost`, `e.team == 1 - team` | ask it of the target's or event's own side |
| K14 | Strike balance `ArmyCentre(1 - team)` MB:724-736,1147-1173 [6] | M,S | own army + Mech vs one army + one Mech; "away" from one base | team strength vs hostile strength (per host in FFA); two foes' centroid is meaningless |
| K15 | Own-side-only support MB:304,327,688,717,751,779 [6] | A (design) | army to join, bases to defend, "at the base" are own only | decide: include the ally's army and structures |
| K16 | `BestFocus` MB:509 returns the first Mech found [1] | S | one Mech in reach | choose between two |
| K17 | `EnemiesNear` consumers MB:501,525 [2] | H | World's list excludes allies | World must make `EnemiesNear` hostile-only |
| K18 | Call texts MB:1028,1051-1054,1065,1084-1085,1109-1110,1170,1176-1177,1196-1197 [15] | T | one "they"; "Their Mech is down! The field is ours" | which-host variant (list below) |
| K19 | `Describe` MB:1488-1493 [1] | T | "their Mech" even if two counted | plural or host name |
| K20 | Halved-oath text MB:1043-1044,1052 [3] | T | "across the field", "opposing gantries" | true for one hostile knight; name the host if several |
| K21 | Truce line Ni:100 [1] | T | "the lamps are going out on both sides" | two-host gate or "on every side" |
| K22 | Petition asker: Pet:28-37,116,119,126-128,258,277; event `MechPetitioned(int team,...)`; `CmdMechPetition` GameWorld.Mech.cs:525-535 (`team>1`, `target.team<2`) [8] | A,D,L | asker = the knight's side; one rest/patience/closed-ears state; `WingCreed.Of(team)` = asker's wing | an asker argument, per-asker state or shared (decide), lean by the ASKER's wing, never `Home` for an ally (draft default) |
| K24 | `JudgeFriends` words Fr:87-98; `WingCreed.Of(team)` Fr:81 [3] | T | the men at risk are "your soldiers" | ally variant when they are the ally's |
| K25 | `MS.Sample` balance MS:1281-1282,1289-1290,1297,1304,1306,1311-1316 [8] | A (must),H,S | `mine = u.team == team`; all else is "theirs" | ally in "ours"; hostiles summed or per host (two foes read as losing) |
| K26 | `MS.Sample` cues MS:1324,1335,1352-1355 [5] | H,M,S | Retreating/Extended/Artillery over one enemy, one merged centroid | hostile only; per focus foe |
| K27 | `MS.OnEvent` losses MS:1392,1402-1404,1421 [5] | A (must),H | any non-own death is `lostThem`/`fightThem` (ally's too, and foes killing each other) | allied deaths to us (or ignored); FFA: count only fights we are in |
| K28 | `MS.Foe` MS:973,1167 (and 1421) [2] | M,G | one base for attack/home | as K1 |
| K29 | NearDefeat MS:1080-1081 (`ourStructures`, `foundry`) [2] | A (design) | own base lost = near defeat | whether the ally counts |
| K30 | Journal MS:983,990,1443,1455 [4] | P | side 0 is the player; `Check` voice uses `team = 1` to stay silent | local side id; keep the check voice out |
| K31 | Comms pacing MS:1385-1386 (`e.team != team` ignored) [2] | A | only own comms delay flavour | allied calls shown to the player should count for `QuietBefore` |
| K32 | Line texts MS:580,582,617,666,669 (#407,409,437,471,473) [5] | T | two hosts | gate by number of hosts (K33) |
| K33 | Gate mechanism `Line.For` MS:82; `Fresh` 1221; `Choose` 1235,1242,1251; `Check` 1541,1556-1580,1607-1649 [7] | D | a line is gated by order only | add a field-shape gate |
| K34 | Pair rules: MB has no reference to any other brain; `MechBrains` filled `t<2` GameBootstrap.cs:182-186 [new] | S,L | each knight alone | partner list, a deterministic tie-break, `CmdSignal` |

### V. View
`FX` is `FXDirector.cs`, `V/` is `Scripts/View/`.

| # | Symbol | Class | Assumes | Needs |
|---|---|---|---|---|
| V1 | `Wings.current/Of/IsDefault/Valid/Set` (World/Wings.cs:21,24,26,29-39) 8 lines | L D | two sides, one pair | per-side array of up to 4, distinct-wing validation, `Of` for 0..3. Fixes the fallbacks to red at MechView 185,792, UnitView 872, FXDirector.MG 163, FX 3298,3316 |
| V2 | `WingPaint.Apply` (V/WingPaint.cs:44) 1 | C L | skips when `wing == team`, taking prefab paint to equal the team index | compare with the prefab's paint, `Mathf.Clamp(team,0,1)`. Otherwise side 2 wearing Green, or side 3 Yellow, stays RED |
| V3 | `SoldierRigView.Attach` (World/SoldierRigView.cs:65,68) 2 | C L | `Clamp(team,0,1)` | correct only once V2 is fixed |
| V4 | `UnitDef.Prefab` (Sim/UnitDef.cs:101,107), `MechKit.Prefab` (World/Mech/MechKit.cs:23,54) 4 | C L | two prefabs, clamped | keep the clamp and repaint (with V2), or four prefabs |
| V5 | `UnitView.Tick` visible, `FireSurface` seen (World/UnitView.cs:420,738) 2 | P H L | `team != 1` means always drawn | `neutral or allied(viewer) or visibleToPlayer` (plus everSeen for buildings). Sides 2/3 would draw THROUGH FOG; an allied side 1 depends on sight |
| V6 | `PlayerController.PickUnit` (V/PlayerController.cs:185) 1 | P L | only `team==1` is fog-hidden | hostile test; else unseen sides 2/3 can be hovered and ordered at |
| V7 | health-bar visibility (FX 3260) 1 | P L | same | same |
| V8 | health-bar hostile tint (FX 3272) 1 | C M | `team==1` is the foe | tint foes only; ally treatment is a choice |
| V9 | `MechView.Tick` (V/MechView.cs:346) 1 | P | `team == 0 \|\|` | viewer/ally helper |
| V10 | `UnitWreck` (V/UnitWreck.cs:487) 1 | P | `Visible(0,…)` | viewer team |
| V11 | `RightClick` marker, `IssueAttackMove` (V/PlayerController.cs:497,505) 2 | H N | `target.team != team && < 2` | hostile test; 505 would `CmdAttack` an ally |
| V12 | `FXDirector.TeamColor` (FX 680) 1 | C L N | 0, 1, else neutral cyan | `Wings.Pick`; consumers 1498, 1591, 3049, 3171, 3194, 3204 and Mech 261 then work |
| V13 | `FXDirector.PlayerColor/EnemyColor` (FX 47,48) 2 | C P S | one "enemy" colour | `SideColor(team)`; own = viewer's team |
| V14 | own-colour literals: rally, Sentinel range, move marker, built marker (FX 3175,3178,3229,3232) 4 | C P | `PlayerColor` = team 0 | viewer's colour |
| V15 | StructureComplete ping (FX 769,3233) 2 | C M | kind 6/7 by `team==0` | carry the side in the marker |
| V16 | `InfantryCape.Colours` (V/InfantryCape.cs:632) 1 | C M | `team==0 ? Player : Enemy` | SideColor |
| V17 | `MechBannerCloth.ClothMesh` (V/MechBannerCloth.cs:265) 1 | C M | same | SideColor |
| V18 | drop-beacon colour (V/FXDirector.Mech.cs:921) 1 | C M | same | SideColor |
| V19 | `TacticalCode` (V/FXDirector.Tactical.cs:136) 1 | C L | `Max(0, Wings.Of)`: sides 2/3 get code BLUE, reading as own | fixed by V1; remove the silent 0 fallback |
| V20 | structure damage smoke (FX 3025) 1 | L N | `team < 2` | non-neutral |
| V21 | night lamps, liturgy halls, mast lights (V/FXDirector.Night.cs:276,282,342) 3 | L N | `team <= 1` | non-neutral. `LampGlass` (70) follows V12 |
| V22 | still celebrants (Night.cs:71,378,435,441,446,505) 6 | L G | `[2]`, `StartPos(s)` for s<2 | loop sides/bases. Used only when `world.celebrants` is empty |
| V23 | deserter camp rings (FX 3239,3241,3245) 3 | L | `t < 2`; only own shows unseen | loop sides; ally camp is a choice |
| V24 | `RTSCamera` start (V/RTSCamera.cs:56) 1 | P G | `StartPos(0)` | viewer's base |
| V26 | `enemiesInSight` for music (V/AudioDirector.cs:776,780) 2 | H | `team != me` is enemy | hostile test, else an ally's army holds tension music |
| V27 | own-only audio cues (AudioDirector 293,301,305,306,449,452,455,458,461,464,467,470) 12 | A choice | `e.team == me`: Mech advice, squad report, upgrades, under attack, desertion, etc. | decide which an ally triggers. Allied Mech talk and under-attack are the candidates; refusals, notices and build sounds stay own |
| V28 | MechInbound roar, FX, beacon (AudioDirector 280, FX 719, FXDirector.Mech 922) 3 | A choice | own always, others only if seen | allied drop probably like own |
| V29 | site-plan rings (FX 3201) 1 | A choice | own plans only | show ally plans or not (they may block placement) |
| V30 | sight consumers: V/FogOfWarRenderer 146; AudioDirector 476; FX 678,3097,3114,3132,3148; Tactical 167,189; Fauna 350,444; VegetationRenderer 217. 12 lines | A must | `Visible/Explored/Sees(me)` is the whole side's sight | no view change if World unions allied grids; else union here |

### H. HUD, menus, unit definitions
`HUD` is `HUDController.cs`, `UX` `HUDController.UX.cs`, `Menu` `MenuController.cs`.

| # | Symbol | Class | Assumes | Needs |
|---|---|---|---|---|
| H1 | `DrawMinimapOverlay` fog filter (HUD:1195) | P,H | only team 1 is hidden | hide every hostile unit; 2/3 currently always shown |
| H2 | minimap colours (HUD:1188-1189,1198) | C,N | 0 blue, 1 red, else ore | colour per side; `>=` sides = neutral |
| H3 | `UpdateSelectionPanel` owner tag (HUD:394) | P | `team == 1` is "ENEMY" | relative to player: ALLY / ENEMY (name the side) |
| H4 | `factions[s.team]` guards (HUD:412,508) | L | `team < 2` | `< sideCount` |
| H5 | `StatusText`/`StatusOf` (HUD:480,505,513,521,541,543,547) | A (design) | `u.team != player.team` hides intent, training, bleed timer, iron names, medic errand | decide what an ally's card shows |
| H6 | `ArmsText`, queue/research (HUD:322,413-415) | A (design) | own only | stays own unless the author wants ally queues |
| H7 | minimap fog and seen-it tests (HUD:1162,1170-1172,747,764) | A (must) | one team's `VisibleCell`/`ExploredCell`/`Explored`/`Visible` | shared sight, in World or ORed here |
| H8 | minimap pings (HUD:1257) | A | own side's `world.pings` | show ally under-attack pings? (design) |
| H9 | Mech fallen/landed, desertion dispatches (HUD:740-741,746-747,764-765) | H,T | `e.team != me` = "Enemy Mech/soldiers" | ally branch with its own wording; with 2+ foes name which |
| H10 | own-only events `OnWorldEvent` (HUD:699,767,770: UnderAttack, MechAdvice, SquadReport; rest of 699-771 correct) | A (design) | nothing from an ally | allied Mech talk and "ally under attack" need a routing rule; `Comms` (848-914) heads the line with callsign and pilot only, so an ally's needs a marker and its own minimap ping |
| H11 | Mech strip, `FocusMech` (HUD:997-1076) | A (design) | one strip, one Mech | ally Mech strip or none |
| H12 | `Where()` landmark (UX:352) | A | only own buildings name a place | ally buildings, or keep |
| H13 | `IntelText` (HUD:262-270) | S | one `bootstrap.AI` | several commanders (grades, memory state) |
| H14 | debug inspector and dbg marks (HUD:1267-1280,1300-1360) | S | one AI, one `dbg.enemyBase`, "their army" | side picker (debugAI only) |
| H15 | `ControlsHelp` (HUD:1363-1370) | T | no signal key | add the key and ally lines |
| H16 | `OpponentHelp` (HUD:1372-1435) | T | one staff across, one rival Mech | team wording; also shown in the Field manual (Menu:1591) |
| H17 | `IronLedger.store`, `Begin` (IronLedger:58,65,66) | L | two stores | array per side |
| H18 | `IronLedger.Wears` (IronLedger:72) | L | `team < 2` | `< sideCount`, else sides 2/3 wear no iron |
| H19 | `IronLedger.Fallen` (IronLedger:166-182) | M,H | allies count as `foes`; taker is `1 - u.team` | friends = allied (decision); taker = hostile side with most soldiers within `TakeRadius` 15 m |
| H25 | selection prune (PlayerController:142) | H | a non-own unit is dropped when unseen | allied units stay |
| H26 | wing prefs and restore (Menu:189-190,995-1010,1044-1045) | D,L | two PlayerPrefs `sf_wing_player/across` | per-side wing and team |
| H27 | setup pickers YOUR WING / WING ACROSS, creed row (Menu:911-926,982,990,1068) | M,L | two sides, "never one wing twice" swap | a row per side plus layout/team row; may allies share a wing? |
| H28 | legend and preview colours (Menu:1026-1034) | C | one across dot and label | per side |
| H29 | `RefreshMap` (Menu:1202,1219-1220) | G | `StartPos(0/1)`, "BASES x M APART" | N bases |
| H30 | `SFMapPreview.BaseA/B`, markers (UI/MenuElements:251-263,389-390; StarForgeMenu.uxml:61-62) | G,C | two bases, two legend entries | list of base and colour |
| H31 | attract `sights` (Menu:2469-2470) | G | two bases | loop over sides |
| H32 | `RefreshOpponent` (Menu:1150-1167) | S,T | "BOTH COMMANDERS", "one a side", one officer and read for `acrossWing` | officers per hostile (and allied) AI |
| H33 | `OnMatchEnded` title (Menu:2175-2192) | E,N | `winner == me`; `winner > 1` = draw; `winner == 1` = defeat style | winning team and a draw sentinel |
| H34 | end subtitle, opponent panel (Menu:2194-2212; uxml:266-276) | S | one difficulty, portrait, "It held the field" | several opponents |
| H35 | officer and Annalists' note (Menu:2220-2228) | S,L | `Wings.Of(1)`, one AI | which officer writes; team result |
| H36 | summary bars (Menu:2199-2200,2214,2230-2234, `VsRow` 2271-2300; uxml:253-257) | M,L | `E = factions[1 - me]`, YOU vs OPPONENT | sum per team, or one column per side |
| H37 | `.m-vs-side--you/them`, `.m-vs-fill--*` (StarForgeMenu.uss:665-674) | C | fixed blue/red whatever wing | wing or team classes (already wrong for Green/Yellow 1v1) |
| H38 | `ServiceRecord.Add`, entries, record page (UI/MenuData:100-175; Menu:2236-2244,1903-1914) | D | every match is a 1v1; wins by difficulty only | a format field, or exclude/separate team games; sealed JSON under `"record"` (JsonUtility takes new fields) |
| H39 | debug dossier (Menu:2249-2269) | S | one AI | per AI (debugAI only) |
| H40 | season wings (Menu:1003-1004,1102,1123-1124,1277) | M | `playerWing`/`acrossWing` | stays 1v1: must force 1v1 when opening a season after a team setup |
| H41 | menu entry and pause text (Menu:841-844,861,2032-2033) | T | "two adaptive commanders", one OPPONENT grade | wording |
| H42 | menu tips (Menu:2575,2587) | T | "The AI"; "your own side" friendly fire | allies too |
| H43 | `LoreText.Chronicle` "The officer across the field" (UI/LoreText:78-80) and tip (253) | T | one officer | optional rewording; canon text, lore OK needed |
| H44 | `StaffRead.Facts`, `SetupLine`, `Note` (UI/StaffRead:17-25,82-140) | S,T | one staff, "your army was out", result 0/1/2 | team-aware facts or keep per-officer about you only |
| H45 | Field manual controls page `BuildKeys` (Menu:1800-1850) | T | no ally keys | add rows |
| H46 | signal/ping input (new; `KeyFor` PlayerController:261-265 maps only A-Z) | S | none exists | a new non-letter binding |

### B. Match setup, evaluation, tools
`G/` is `Scripts/Game/`. Numbers after a colon belong to the file named last.

| # | Symbol | Class | Assumes | Needs |
|---|---|---|---|---|
| B1 | MatchSettings.aiMemory, spectate (G/GameBootstrap.cs:23,27) | S | one AI with memory; "no human" is one bool | controller, team, grade per side; these are NoAuto statics, so hand reset |
| B2 | playerWing/acrossWing, Wings.Set (:37,141-142) | L,C | two wings | wing per side |
| B3 | AI, PlayerProxy (:67-69,128-129,172-181,199,249) | M,P | side 1 = AI, side 0 = proxy | Commander array by side; keep `AI` accessor for HUD, menu and Editor trials; per-side seed keeping today's two values |
| B4 | aiDormant (:92,176,198) | P | only side 1 can be scripted | per side |
| B5 | MechBrains[2] (:71,182-186) | L | two brains | size by sides (foreach at :126,201,247 is fine) |
| B6 | MechBrains[1].Listener (:187) | P | one AI side hears directly, side 0 by event | every non-human Commander side, keeping the 1 v 1 asymmetry |
| B7 | start loop (:150-163) | L,G | t<2, two yaws | t<sides, start per side, yaw toward centre; keep spawn order and draws for 1 v 1 |
| B8 | gpu (:91,130,171-173,250) | S | one GPU field, for side 1 | decide: one per team or per side (two-vs-two-ai.md §16) |
| B9 | EndMatch (:203-213) | E | `AI.EndMatch(world.winner == 1)` | team result; `MatchEnded(int)` meaning redefined |
| B10 | Surrender (:216-222) | E,P | `winner = 1` | winning team; what if the ally still stands |
| B11 | OnTick order (:193-202) | D | fixed AI, proxy, brains | define order for N; keep 1 v 1's (determinism) |
| B12 | league arrays and parse (G/AIEvalRunner.League.cs:22-24,46-57) | L | `-sfside0/1` | N sides plus a team flag |
| B13 | one-Commander check (:58) | L | sides 0 and 1 | any side |
| B14 | league wings (:59-67) | L,C | `-sfwing0/1`, two different | N |
| B15 | LeagueSetup, LeagueStarted (:73-81) | L | two | loop |
| B16 | CommanderOf (:91) | M | `t == 1 ? AI : PlayerProxy` | array lookup |
| B17 | anchor tick and Sample (:97,131) | L | t<2 | t<sides |
| B18 | LeagueFinish (:203-222) | E,D | "side 0 won/side 1 won/draw"; `SideJson(0),(1)`; `"league":1` | team winner, sides list, version 2 |
| B19 | ScriptedOpponent use (G/AIEvalRunner.cs:188,417,459) | P,S | one scripted foe on side 0 | list; T2 needs two foes (and allies for the AI) |
| B20 | belief and flow stats (:460-479) | S | one AI, one `opponent.Truth` | per foe, or per AI/foe pair |
| B21 | theirIntent/mechIntent (:484-501) | M | brain 0 theirs, brain 1 ours | per side or per team |
| B22 | replay trace (:505-510) | M | `ArmyValue(1 - t)` | sum over hostiles |
| B23 | their-Mech tracking (:516-531) | S | `MechOf(0)`, `Snap.eMech`, `factions[1]` | loop hostile Mechs |
| B24 | worker-loss diagnostics (:534-546,681-711) | S,P | AI = team 1, `MechOf(0)`, `StartPos(1)/(0)` | per AI side and hostile |
| B25 | Finish record and line (:752-800) | E,D,T | `won = winner == 1`; "AI won/AI lost"; "AI ... opponent"; `morale[0]/[1]`; `SquadsMade[0]+[1]` | team result and a `team:` part; keep the 1 v 1 line byte-compatible for the parsers |
| B26 | OreLine, MoraleLine, MechLine, Left (:821-877) | M | [1]/[0], `team == 0` is the enemy | loops |
| B27 | PlansLeft(1)/(0) (:786) | M | two | loop |
| B28 | KindStats, kind/game loop, report table (:149-157,312,802-804,1052-1096) | S,D | a run is AI against one archetype, win/loss | format dimension, pairs of archetypes, team wins |
| B29 | Journal head, record, Order (G/AIEvalRunner.Journal.cs:41-69,99-103,136-143,190-204) | D | no format field; `bool won`; `Order` by kind | format in head with a check, `version` 2 |
| B30 | runner forces settings (:385-394, RestoreUserSettings :952-966; League.cs:71-76) | L | statics it knows | force 1 v 1 unless asked, restore the user's sides; same in AgentInbox at play stop |
| B31 | benchmark forced settings (G/BenchmarkRunner.cs:231-235) | L | same | force the 1 v 1 format; a flag for four sides |
| B32 | Skip() (:307-314) | L,D | `Mech(0)`, `Mech(1)`; note "Mechs a, b" | all sides; see B45 |
| B33 | gallery, burst home (:570-572,623-625,676) | P | local side 0 (test only) | can stay |
| B34 | gallery bay (:771) | L | `BayOf(0) ?? BayOf(1)` | any bay |
| B35 | report tail (:965,997-1010) | L,D | t<2; `t == 1 ? AI : PlayerProxy`; winner int | loop; print team |
| B36 | SeasonData.acrossWing, Sane, Begin (G/Season.cs:41,275,322-328) | S,D | one wing across, sealed `version 1` | no change: Season stays 1 v 1; force default rules and teams when `InMatch` |
| B37 | SpawnCarried (:376-399) | L,M,G | t<2, `StartPos(1 - t)`, yaw 0/PI, irons t==0 | guard to 1 v 1 (or loop with toward-nearest-foe) |
| B39 | probes: MechDeathProbe.cs:167-168,218,239,269,322-341; IroncladProbe.cs:104,112; SoldierRigProbe.cs:87 (also `SoldierRig_T0/T1` :161-172, C) | P,C | team 0 staged against team 1; two prefab variants | run in 1 v 1; colours as V2 to V4 |
| B42 | Tools/player_eval.py:146-182 (`game_result`, keys "vs K game N") | D | `AI won\|AI lost\|draw\|time cap` | extend the regex if the line changes |
| B43 | Tools/league.py:70-95,105,194-199,252-266,330-366,383-430,499-525 | L,E,D | pairs of entrants; `{0:1.0,1:0.0}.get(winner,0.5)`; side-0 term; two wings | team entrants, team winner, new fit |
| B44 | Tools/doctrine_search.py:162-164,225,282 | L | two-entrant league | inherits B43; keep 1 v 1 |
| B45 | Tools/fps_batch.py:267 | D | `Mechs lost, lost` | any count of Mechs |
| B46 | Tools/plan_compare.py:21-26,59-64 | D | "AI ... opponent bay" line | unchanged if 1 v 1 text is kept |
| B47 | Tools/league/*.json | L | two-sided entrant configs | team configs |
| B49 | Tools/which_checks.txt | D | no row for MatchRules.cs or new team files | add rows |

### E. Editor trials and generators
A star marks a line the pattern search missed.

| # | Symbol | Class | Assumes | Needs |
|---|---|---|---|---|
| E1 | `PrefabBuilder` prefab loop (Editor/PrefabBuilder.cs:319-321, 404-406) | C,L | `d.neutral ? 1 : 2`, `prefabs` length 2, `{type}_P0/P1` | keep 2 bases and repaint sides 2-3 (cheapest), or build 4. Neutral prefabs get `team = 2` (:362), which is N and must follow the new marker |
| E2 | `BuildDebrisPrefab`, icons (PrefabBuilder.cs:635-655, 661-770) | C | debris per P0/P1; icons rendered from the player-team (0) model only | debris follows E1 and the repaint; icons stay Blue |
| E6 | `SceneAssembler` (Editor/SceneAssembler.cs:67) `player.team = 0` | P | local player is side 0 | fine while the human is side 0 |
| E7 | Neutral by `> 1` / `< 2` (25 lines): Editor/AgentInbox.cs:2924,3120; BugTrials.cs:2802,2886,2925,2940,2946,2949,2951,2992,4105; MechTrials.cs:1910; NightTrials.cs:238,239,240,244,245,280,353,367; OreTrials.cs:410; SanctuaryTrials.cs:120,141,355; TacticalTrials.cs:472 | N | sides 2-3 are neutral | one `IsSide(team)` helper |
| E8 | Whole-match reports looping two sides: BugTrials.cs:117*,2718,2879,4102; MechTrials.cs:116,126; MoraleTrials.cs:201,262; DefenceTrials.cs:533; RosterTrials.cs:606; NightTrials.cs:369; OreTrials.cs:403,429,466; SeasonTrials.cs:686; CreedTrials.cs:445,467; WingTrials.cs:173; ReadabilityTrials.cs:68,895,896,904,905 | L | sides 3-4 silently left out | loop over the side count |
| E9 | `BayEdgeCases` drop pin (MechTrials.cs:1409) | L | pins `mechDropAt` for 2 sides | pin all, else the other Mechs land unplanned |
| E10 | AI probes (RaidProbe, PerceptionProbe): AIReview.cs:532-538,584,642,676-680,714,715,722,728,772,801,810; also 556,557* | M,L | `int[2]`, `1 - t`, only proxy and AI sampled | arrays by side; "hostile to t" in place of `1 - t` |
| E11 | `1 - team` over a live match: AgentInbox.cs:2727,2927; BugTrials.cs:2812,2820; CreedTrials.cs:470 | M | one enemy | hostile set, nearest hostile start |
| E12 | `AgentPlay.StallTrial` loop/source (AgentInbox.cs:2961,2989) | P | `t == 1 ? boot.AI : boot.PlayerProxy`, any other side gets the proxy | Commander by side |
| E13 | AgentPlay shell line `Line` (AgentInbox.cs:2265,2271*,2281*,2283*) | L | `f[0], f[1]` | loop |
| E16 | Field search away from bases (fine today): BugTrials.cs:975; `FindField` in BugTrial (~:985, the `StartPos(0)/(1) < 60f` test); CreedTrials.cs:970,1157,1368; DefenceTrials.cs:282; AgentInbox.cs:2170,2359; TacticalVehicleTrials.cs:657; IroncladTrials.cs:397; OreTrials.cs:199,300; ReadabilityTrials.cs:693,720 | G | 2 bases | on four-base maps fields land in bases 3-4. Keep the rejection order for 2 bases, or every recorded field moves and the targets no longer compare |
| E17 | `SanctuaryTrials` `winner == 0` (SanctuaryTrials.cs:338,342) | E | winner is a side | follow the winner encoding |
| E18 | `BugTrials.OreMemory`-area blind case (BugTrials.cs:3556*) reflects `GameWorld.explored` as `byte[][]` | D | one grid a side | update if shared team sight reshapes it |
| E19 | `WingTrials.Paint/Check` (WingTrials.cs:54-71, 147-180) | C | paints and scans sides 0/1, so V2 is not caught | add sides 2-3 (this is the paint check to extend) |
| E20 | Match-settings guard: `AgentInbox` save/restore/`HeldSettings` (AgentInbox.cs:125-146), `BugTrials.Statics` (BugTrials.cs:657-661), parser in `Tools/queue.py` (~:1094-1130, selftest ~:1964) | D | settings list has wings, no teams | add the per-side team setting (and MatchRules statics), or a trial's 2v2 leaks into the next match |
| E21 | Editor reaches of `boot.AI`/`PlayerProxy` (343 lines match, mostly BugTrials 50, AgentInbox 74, LoreTrials 31, MechTrials 24) and `MechBrains[0/1]` (BugTrials.cs:113,2043; LoreTrials.cs:491; MechTrials.cs:125; MoraleTrials.cs:518,786; NightTrials.cs:510; PetitionTrials.cs:109-115) | P | two named Commanders | keep the names as aliases to sides 1 and 0, otherwise a mass compile break |
| E22 | `factions[...]` (100 lines) and `morale[...]` | D | indexed by side, mostly 0/1 | keep indexed by side, not by team, so nothing changes |
| E23 | `BugTrials.Fuzz` (BugTrials.cs:2704 `rng.Next(2)`, 2718) | L | fuzzes 2 sides | draw from the side count, without shifting the 1 v 1 random stream |

## 10. Not read

- `Commander.cs`: about half was read; the rest (Diggers, research, upgrades, events) was only searched for words such as team, enemy and foe. A one-enemy assumption phrased another way could hide there.
- `GameWorld.cs` 935 to 1090 (NavMesh rebuild), most of `SightMap.cs`, and the Digger, soldier and vehicle partials of `Unit` were searched, not read.
- The View files were read around team, wing and sight code, not whole. Shaders were searched only.
- Trial bodies were searched only, and so were the league's scheduling and fitting code.
- Fairness between four bases, the play at a larger size and the frame rate are untested.
