# Wing doctrines: the design (backlog 51)

*Part of the [Quenchstone](../README.md) documentation. The design stage of backlog item 51,
written 2026-12-09. Nothing here is built. What the author has decided is marked **decided**;
everything else is a **proposal** waiting for his cards (section 10). He was away when this was
written, so no card was asked and the lore was not touched.*

**In brief.** A doctrine is three things: the wing's own company, the staff's leaning, and how
the wing asks its knight. Each trade sits inside its own rule, and none of it exists in a match
that takes no wing choice.

| Wing | Its company (proposed) | Its staff | Its knight |
|---|---|---|---|
| Kindlers | **Pathfinder**: flares that show both sides | raids and pushes, seldom walls up | strikes readily, stands slowly |
| Keepers | **Douser**: cold smoke that blinds both sides | walls up and counter-attacks, seldom raids | stands readily, strikes slowly, judges deserters more |
| Bearers | **Wain**: a wagon of litters that fires nothing | builds its economy, never rushes | spares the men, leaves deserters lying |
| Returners | **Yeomen**: four capes who are the knight's, not the commander's | waits for its knight, marches with him | bears more asking, goes his own way more |

Four cards wait for the author (section 10): which units, whose the Yeomen are, how large, and
the lore rows. Sections 1-4 are what he decides on; 5 is the lore wording; 6-9 are for the build.

## 1. What a doctrine is

Today the wing a player picks is paint (`World/Wings.cs`). With this item each wing also fights
its own way, drawn from what it wants with the Starforge (lore, section 5).

**Decided** (the author's card, 2026-12-09):

- Every wing has a special unit of its own.
- A doctrine may change three things: the AI staff's plan weights, a unit or order of its own,
  and the knight's temper. It never changes costs or timings.
- There is no "no doctrine": picking a wing picks its doctrine, in Skirmish, Observe and a
  Season. Evaluation, benchmark and trials take no choice (`Wings.TakesChoice`), stay Blue
  against Red and have no doctrine, so the baselines still compare.
- A doctrine is a trade, never plain strength: the lore keeps the wings equal.
- The opponent plays its own wing's doctrine and reads the player's.

**Proposed rules, the same for every set of units below:**

1. **Three parts.** The wing's **own company** (one unit type only that wing trains), the
   **staff's leaning** (only where the AI commands that wing) and **how the wing asks its
   knight** (a lean on his judgement).
2. **Equal by construction.** Every wing gets one company of about the same worth (270-320 ore,
   capped), two plans leaned to and one leaned from, and a knight's lean that takes on one side
   what it gives on the other.
3. **The trade sits in the rule, not in tuning.** A flare shows both sides, smoke blinds both
   sides, a wagon of litters fires nothing, the knight's company is not the commander's. A gain
   with no price inside its own rule is not in a doctrine.
4. **No new order, one new key.** Each company acts on its own, as grenades and smoke are
   thrown today. `Y` on the Garrison trains the wing's company (free on every train card, and
   not W, A, S or D). The existing Fire at ground (`F`) aims a flare or a smoke shell by hand.
5. **Three voices on the knight.** His own temper and pride decide (lore, section 7); his
   order's repute leans him; the wing that asks leans him less. The wing's lean is kept well
   inside the orders' own range on every judgement, and it adds nothing where the order's own
   lean is 0.25 or more (the Sable Oath and the Emberguard on deserters, the Emberguard on
   sparing the men): a wing never overturns an order's repute.
6. **Off means off.** One flag (`WingCreed.Active`, set where `GameBootstrap.StartMatch` takes
   the wing choice, whose result it throws away today) gates every doctrine read. With it off
   no doctrine code runs and no random number is drawn, so a seeded match stays the same match.
   `Wings.IsDefault` cannot be the gate: a chosen Blue against Red must get both doctrines.
7. **No side taken** (lore, section 13). The game's text says what each wing does and never
   which is right; the knight and the core get no line about a wing.
8. **A doctrine belongs to a side's wing**, read through one accessor, so 2 v 2 (backlog 32)
   changes one place.

In code the thing is `WingCreed`, never `Doctrine`: that word is taken twice (the plan
selector's `DoctrineVersion` and `DoctrineVariant`, and `AI/MechDoctrine.cs`). Players read
"doctrine", the lore's word for a wing's answer.

## 2. The four doctrines: the staff and the knight

These come from what the wing wants, not from its unit, so they hold for every set in section 3.
Numbers are the "plain" size of section 4.

| Wing | Wants (lore) | The staff leans to | and from | Its habit | Its knight, as the wing asks him |
|---|---|---|---|---|---|
| **Blue, Kindlers** | find it and relight it; fears it found and wasted | raids (`Harass`), the timing push | the Sentinel wall (`TurtleTech`) | side raids beside any plan (raid taste +0.25) | readier to strike, slower to stand (a strike asked needs about 5% less of the odds, a hold 5% more); a little freer with the men (+0.06) |
| **Red, Keepers** | find it and seal it cold; fears it found and used | the Sentinel wall, the counter-attack | raids | one Sentinel more than the plan asks | the mirror: readier to stand, slower to strike; judges the oathbroken more often (+0.08) |
| **Green, Bearers** | carry it whole to Matins: custody, not judgement; fears one wing deciding | the second ore line (`Expand`), the economy (`Eco`) | the Trooper rush | a Field Hospital at six soldiers (ten today), more Haulers | spares the men (-0.08: a gun held more often); leaves the oathbroken lying more often (-0.08) |
| **Yellow, Returners** | give it back to the orders; fears any other holder | the Sentinel wall until its knight lands and after he falls, the timing push while he stands | the feint | heeds its knight's calls (advice trust +0.2, at most 0.95) | bears one more ask before his ears close; does a granted ask his own way more often (+0.06) |

- **The staff's lean** is one standing term a plan on the selector's score (0.20 at plain size),
  beside the match's taste (`bias`) but not faded with it, never saved, and drawing nothing. It
  bends the choice and bars no plan: the staff still reads the player and picks against him. It
  is not learned either. The remembered weights stay one set for all four wings (what the staff
  knows of the player is shared: the author's card of 2026-12-08), and no `DoctrineVersion` bump
  is needed, because no default number changes.
- **A habit** is an offset on a number the staff already has, put on after its personality is
  drawn (as the league's override is), so no draw moves.
- **The Returners' staff is the one that changes with the match:** it waits behind its wall for
  its knight, marches with him, and goes back behind the wall if he falls. That is its trade in
  the open: strike before he lands, or kill him.
- **The knight's lean** reaches both knights, the player's and the opponent's, through the same
  pure functions that carry the order's lean today (`OrderHeed`, `FriendSpend`, `PunishWill`).
  "Come home" is always granted, as now. His lines do not change and never name a wing.
- **Not leaned at plain size:** how he fights (`MechDoctrine`: repair, caution, duel, hunt).
  Both Mechs keep one judgement, and the opponent's Mech is never bolder than its band.

## 3. The companies: three sets

Every set gives each wing one unit type. Common to all three: trained like any unit (ore,
supply, the Garrison's `Y`), only by its wing (the card is hidden for the other three, greyed at
the cap); the wing's own, so it takes orders (one exception, marked); infantry among them are
infantry in every rule (squads, cover, wounds, morale, capes). Costs and caps are starting
numbers for 51b's trials, not tuned values.

### Set A, "Both ways" (proposed)

Each company does the wing's errand in small, and each rule cuts both ways.

| Wing | Unit | Ore / supply / HP | Cap | What it is |
|---|---|---|---|---|
| Kindlers | **Pathfinder** | 90 / 2 / 55 | 3 | a soldier with a flare gun and a pistol, who sees 55 m (a Trooper 45) |
| Keepers | **Douser** | 90 / 2 / 70 | 3 | a soldier with a smoke mortar (the Thumper's reach, 26 m) and a pistol |
| Bearers | **Wain** | 135 / 2 / 280 | 2 | an unarmed armoured wagon with two litters (the Hauler's hull) |
| Returners | **Yeoman** | 80 / 1 / a Trooper's at the second stripe | 4 | a caped rifleman who walks with the knight; needs the Mech Bay |

- **Pathfinder: light that shows both ways.** A flare (40 m, 10 s, one every 20 s, four alight a
  side at most) is an eye for both sides: whatever has a clear line to it within 12 m is seen by both, and posture,
  stillness and woods hide nobody in its light (`Conceal` is 1 there). Smoke still hides. On his
  own he sends one where his squad has just lost a man it was fighting (the trigger of the
  fire-into-the-fog rule); `F` sends three where the player clicks. By night it also lights the
  ground for the eye (night changes no sight rule today). None goes up during the truce of the
  Night of the Quenching, or over the kept house. *Answers:* a smoke grenade under it, a
  rifleman on the bearer.
- **Douser: a screen that blinds both ways.** A shell (one every 20 s) puts down a cloud half
  again as wide as a grenade's, through the smoke rule that exists (`SightMap.AddSmoke`, never
  the last two of its twelve clouds, so a squad's own grenade still finds a place). On his own
  he screens men of his side within reach who are pinned or caught in the open (the trigger the
  smoke grenade has), and a squad beside him keeps its grenade. Burning ground under the cloud
  goes out. `F` puts three where the player clicks. *Answers:* fire into and through it, mortar
  bombs on it (the counters smoke has today), flame, the Mech's sensors, and the walk round it.
  Smoke was cut once after the author's first play; the cap, the reload and check 4 keep it cut.
- **Wain: brings the men home and fires nothing.** It is a Field Hospital's pallet on wheels
  for every wounds rule (crawl, drag, `AidHaulMax`), slower and poorer: two litters, 35 s, up at
  a third of his health (the tent: four, 25 s, half). It is shot at like any wagon; the men on
  its litters are never the mark, and when it is destroyed they are set down where it stood,
  still wounded (the hospital's dismantle rule). *Answers:* anything that breaks armour, a raid
  on it, and the weapons that leave no wounded (flame and a Mech; a burst leaves few).
- **Yeomen: the best foot in the Host, and not the commander's.** Capes detailed to the knight:
  raised at the second stripe (two ranks of veterancy, about +30% damage and +20% health; such
  soldiers never run), four at most, a half. Until the knight lands they take orders like any soldier. From his landing to
  his fall they are his: no order of the commander's reaches them (the field net says why,
  once), they keep within about 14 m of him behind his lanes of fire, shoot what he shoots and
  first whatever kills knights, and stand by the gantry while he is mended. They never fire on
  their own side's deserters (only his guns do). If he falls they come back under orders. A
  petition moves him, and so them. *Answers:* splash and flame on a bunched escort, and the
  knight himself: where he will not go, they do not go.

**What each wing gains and pays** (set A, plain size):

| Wing | Gains | Pays |
|---|---|---|
| Kindlers | finds what hides; a knight who strikes on a thinner margin | its own men lit too; a knight slow to stand and freer with the men; a staff that seldom walls up |
| Keepers | a screen on call, fires put out; a knight who stands readily | its own guns blinded too; a knight slow to strike and more often away judging; a staff that seldom raids |
| Bearers | struck-down men back in the line; a knight who spares the men | a wagon that never fires; a knight whose gun is held more often; a staff that never rushes |
| Returners | four capes at the knight's side; a knight who bears more asking | they are not the commander's; he goes his own way more; a staff that waits for him and is lost without him |

### Set B, "One engine each"

The same four errands, each put into one vehicle: one in the field a side at a time and a 75 s
wait after it falls (the Mech-Hunter's rule, `HunterBarred`), from the Workshop, about 250 ore
and 4 supply.

| Wing | Unit | What it does |
|---|---|---|
| Kindlers | **Lightmast** | a lamp on a mast: whatever has a clear line to it within 40 m is seen by both sides, day and night |
| Keepers | **Shroud** | a smoke engine: standing still it keeps a bank of smoke 30 m across round itself |
| Bearers | **Ark** | a great wain: four litters, mends as the tent does |
| Returners | **Cradle** | a mending cradle that follows the knight and takes no orders: out of a fight it mends him in the field (4 hull a second, up to 70%; the gantry gives 12) |

### Set C, "The line"

Plain fighting companies on weapons and rigs the game has: no new rule, the trade in their
numbers, balanced as the roster is (`RosterTrials.Duels`).

| Wing | Unit | What it is |
|---|---|---|
| Kindlers | **Pathfinder** | light foot: sees 55 m, walks 4.2 m/s, a carbine to 28 m, 45 HP; finds and raids, loses a stand-up fight |
| Keepers | **Holdfast** | heavy foot: 120 HP, a rifle, 2.8 m/s, cannot be hurried |
| Bearers | **Outrider** | an escort car: the Prospector's hull and cab gun without the drill |
| Returners | **Yeoman** | as in set A but under orders always, and 25% harder within 30 m of the knight |

### The sets compared

| | A, Both ways | B, One engine each | C, The line |
|---|---|---|---|
| New rules | the flare's eye, the smoke shell, litters on wheels, the knight's escort | the same four, always on; field mending of a Mech | none (one bonus near the knight) |
| New models | three soldier kits on rigs we have, one wagon on the Hauler's hull | four large vehicles | three soldier kits, one car |
| AI work | instincts inside the units; the knight's AI leads the escort | keep one engine with the army; the knight's AI leads the Cradle | pick weights only |
| Balance risk | low: every effect reaches both sides | medium: the Cradle touches the Mech's balance | lowest: duels decide |
| What a player feels | a different tool for each wing | one emblem for each wing, and one thing to lose | a fifth rifleman: still mostly paint |

A mix by wing is possible (the units do not depend on each other).

## 4. How large each trade is

| | Light | **Plain (proposed)** | Heavy |
|---|---|---|---|
| The company | cap 2 (Wain 1, Yeomen 2) | cap 3 (Wain 2, Yeomen 4) | no cap |
| The staff's lean | 0.10, fading with the match's taste | 0.20, standing all match | 0.35, and the plan leaned from is barred |
| The knight | petitions 0.03 either way, nothing else | section 2's table: petitions 0.05 by kind, own way 0.06, one more ask, the men 0.06-0.08, deserters 0.08 | twice the plain numbers, and his guard and hunting reach moved inside the opponent's band (reach 135-165 m, guard 20-24 m) |
| It shows | over a season | within a match | every few minutes |
| What it risks | reading as paint | the league must show the wings level (section 8) | it changes how a Mech fights, against the standing "one judgement" rule: it needs the author's word of its own |

For scale: the staff's taste for a plan is drawn within 0.12 a match, and the selector's own
nudges (variety, exploration, a stale plan) run from 0.05 to 0.35; the orders' own leans on
petitions run from -0.12 to +0.10, on the men from -0.25 to +0.18 and on deserters from -0.32 to
+0.70. Plain keeps every wing lean well inside the orders' range.

## 5. Lore rows (proposed; not in the lore)

A company of its own for each wing changes the canon line "Same establishment, same equipment,
same oath" (section 3) and the table row "identical rosters" (section 10), so it needs the
author's OK. The rows below are drafts in the lore's voice for him to take, change or replace.
The knight's lean needs a row too: the orders "swear to neither Khan nor Mother nor wing", so
the lean is put on the wing's custom of asking, never on the order.

- **Section 3, the Imperial Host** (the sentence becomes): "Same establishment, same equipment,
  same oath, sworn under the Brightest Star: 'by the hand that holds and the hand that blesses'.
  Since the Division each wing has raised one company of its own (section 5); nothing else
  differs."
- **Section 5, a new line after "Natural pairs":** "**The wings' own companies.** Until the
  Division no wing raised anything the others did not. Since it each has raised one company to
  its own errand. The Kindlers send **pathfinders** ahead with flares, to find by light. The
  Keepers' **dousers** carry cold smoke, to close a field and put out what burns on it. The
  Bearers took the old insult and built the cart: their **wains** bring the struck-down in whole.
  The Returners detail a half of their capes to the knight, and these **yeomen** are his from
  the hour he lands. Each wing says the other three have broken the establishment."
- **Section 7, a new line after "The verdict":** "**How a wing asks.** A knight owes a host
  service, not obedience, and the orders make nothing of which wing is asking. But each wing has
  its own custom of asking, and a knight learns it. A Kindler captain asks for a strike and means
  it. A Keeper captain asks him to stand, and to judge the oathbroken. The Bearers ask him to
  spare their soldiers and to leave the oathbroken lying for a joint bench that does not sit. The
  Returners ask least and bear his own way best. His own temper and pride decide, as ever; his
  order's repute leans him a little, and the asking wing less than that."
- **Section 9, soldiers' words:** "*snuffer*: a douser. *the cart*: a wain; the Bearers say it
  first."
- **Section 10, the table:** "BLUE, RED, GREEN and YELLOW: one roster, and one company of its own
  each | Four wings of one Imperial Host; the wings' own companies"; "A wing's knight leans a
  little to how that wing asks | How a wing asks"; "The opposing staff fights after its wing's
  doctrine | The Division".
- **Section 13, game rules the lore leans on:** "Each wing has raised one company since the
  Division | One special unit a wing, trained only by it, capped | `World/WingCreed.cs`,
  `World/GameWorld.Roster.cs`"; "The yeomen are the knight's from the hour he lands | Yeomen take
  no orders while their side's Mech stands | `AI/MechBrain.Escort.cs`"; "The asking wing leans a
  knight less than his order's repute | The wing's lean lies well inside the orders' range and
  adds nothing where an order's lean is 0.25 or more | `AI/MechBrain.Petition.cs`, `.Friends.cs`,
  `.Night.cs`".

Two points in them are lore-sensitive and are named on the card: a Wain is fought like any wagon
although nobody aims at the wounded (the men on it are never the mark), and Yeomen wear the cape
of the second oath from the day they are raised.

## 6. The opponent

**With its own doctrine.** The staff trains its company up to the cap (it uses the whole
roster: docs/ai.md). The companies act on their own, so they cost the
staff no actions, with two exceptions: one move order every 10 s keeps a Wain about 25 m behind
the middle of its soldiers on the home side (paid from its action budget), and the Yeomen are
led by its knight's AI, which is outside that budget as the knight has always been. Its plans
lean and its habits hold as in section 2. Its knight takes its wing's lean in the same functions
as the player's, and backlog 52's petitions from the staff are judged with it; how often the
staff asks does not lean (52's card stands). In Observe both staffs do all of this.

**Against the player's.** The wing across is on the posting, as the opponent's wing is on the
player's setup page, so the staff may know which company can appear and how the other knight is
asked. What the player does with it the staff learns only by sight (`Snapshot.seen[]`, the fog
as ever):

| It has seen | It answers with |
|---|---|
| Pathfinders | more Marksmen once an Armory stands (the bearer is a 55 HP man with a pistol) |
| Dousers | more Thumpers and Scorchers (bombs and flame need no sight) |
| a Wain | a raid target (weighed as workers are), a few more Rocketeers |
| Yeomen | their worth counted into the army it wants before it faces that Mech (`MechNeed`); more Maulers and Thumpers |

Its knight weighs every company by its numbers, as it weighs the rest (`EnemyDps`,
`ArmyValue`): Yeomen count on the other knight's side of the odds, a Wain is prey worth its
ore. It reads nothing about the player's style from his wing: a person plays any wing any way,
and the file on the player stays one file for all four staffs.

## 7. Checks

51b writes these as named trials (a new `Editor/CreedTrials.cs`, and the existing trials
extended); each has its number.

| # | Rule | Check | Target |
|---|---|---|---|
| 1 | Off means off | a Quick on the default wings; `WingCreed.Reads` (a counter of doctrine reads); `BugTrials.Statics` | `Active` false, 0 reads, every special type refused to both sides, 4 games and 0 exceptions; a chosen Blue against Red has `Active` true; false again after the play stops |
| 2 | Only its wing trains it | 4 wings x 4 types through `CmdTrain`, the card and the staff's picks | 4 allowed, 12 refused with the reason, 12 cards hidden; the unit past the cap refused |
| 3 | The flare's eye | a man lying in a wood 30 m off, with and without a flare; one's own men in the light; a cloud between | unseen without; seen by both sides within 1.2 s with; own men seen too; still hidden behind the cloud; at most 4 alight a side |
| 4 | The smoke shell | shells against a pinned squad; a staged 8 v 8 over open ground with and without Dousers | 80% of shells within 6 m of the line between the men and the guns; never more than 12 clouds; fire under a cloud out within 3 s; the 8 v 8 ends within 25% of its time without them |
| 5 | Litters | a rifle fight 150 m from both bases, with and without a Wain | of the men struck down within its reach at least half stand again within 2 minutes (under a tenth without); the Wain destroyed: its men set down wounded, none dies with it; no order reaches a man on a litter |
| 6 | The knight's company | a 3-minute walk and fight; orders at them; the knight's fall | within 16 m of him 90% of the time; 0 hits on them from his guns; every order refused, one say-why line; under orders again within 1 s of his fall; 0 shots at deserters |
| 7 | The staff's lean | 20 games a wing on fixed seeds, with the lean and without | the two plans leaned to gain 10-30 points of plan time; the plan leaned from still chosen in 1 game in 10; Returners: the wall's share at least 15 points higher before the landing than after |
| 8 | The knight's lean | `PetitionTrials` over 4 wings x 8 orders x 3 tempers; `NightTrials.PunishOrders` and `FriendFire.SpendTable` under each wing | sensible asks granted 75% and reckless at most 10% in every cell (if a lean breaks one, the lean shrinks, not the target); the kind leaned to granted 4-15 points more than the other on borderline asks; Sable Oath 85% and Emberguard 18% as today, the six other orders within 20-66%; the eight orders keep their order on the men |
| 9 | The Season | `SeasonTrials`: carried veterans across two wings | the other side is never dealt a type its wing cannot train (a Trooper of that rank instead); Yeomen are carried only from the third stripe |
| 10 | The setup page | `MenuTrials`: the wing rows | each wing shows its doctrine line; changing the wing changes it; a season keeps it |

`RosterTrials.Smoke` trains every new type, and `RosterTrials.Duels` takes the Yeoman (in set C,
all four).

## 8. The balance gate

- **A Full evaluation shows that nothing changed, and nothing more.** It plays Blue against Red
  with no doctrine, so it cannot rank wings. Its part of the gate: 20 games, 0 exceptions,
  `WingCreed.Reads` 0, and wins within 3 of a Full taken on the same tree before the build
  (the recorded Fulls run from 17 to 20 of 20: docs/measurements.md). Take that baseline
  after backlog 52 is in: its petitions move the petition stream in every evaluation game.
- **The league ranks the wings,** once a side can carry one (`-sfwing0`/`-sfwing1`). Four
  entrants, the same AI under each wing, every ordered pairing (12) on 30 seeds: 360 games, 180
  an entrant. By the league's own measure (338 Elo a game) that parts two ratings about 70 Elo
  apart at two standard errors: a 60:40 edge. At 20-90 s a game it is 2 to 9 hours of the
  headless player, a heavy run for a time the author is away.
- **Pass:** no two wings further apart than two standard errors of their difference. With six
  pairs one false alarm in four runs is to be expected, so a pair that fails narrowly is played
  again on 30 fresh seeds before anything is changed. A wing that fails has its company's own
  numbers changed (cap, reload, its cost) or its lean shrunk, never a number of the common
  roster.
- **Not asked of 51b:** a 55:45 edge (35 Elo) would need about 750 games an entrant. The fit is
  kept, so later rounds add games to it.
- **What no league shows** is a wing in a person's hands. Each company has its own number in
  section 7, and the author's play decides the rest.

## 9. What 51b builds, and where

In this order; each stage ends compiled with its check. After backlog 52 commits, and never
beside another `AI/Commander.cs` or roster item.

1. **The creed.** `World/WingCreed.cs` (new): `Active`, `Of(team)`, the four tables, the `Reads`
   counter. Set in `Game/GameBootstrap.cs` beside `Wings.Set`; cleared wherever `Wings` is reset
   (`OnDestroy`, `SubsystemRegistration`), in `AIEvalRunner`'s reset block and in
   `Editor/AgentInbox.cs`'s stop list (statics survive play sessions).
2. **The gate.** `GameWorld.TrainBarred(team, type)` beside `HunterBarred` in
   `World/GameWorld.Roster.cs` (wing lock and cap; shaped so the campaign's allow-list, R6, can
   use it): `CmdTrain`, the train card in `View/PlayerController.cs`, the staff's picks;
   `Game/Season.cs` `SpawnCarried` and `Carriable`.
3. **The units.** `Sim/UnitDef.cs` (`UnitType`, appended, never renumbered: unit assets and
   Season veterans store the number); `Editor/PrefabBuilder.cs` (`Def`, `Roles`, `Tune`,
   `ModelFor`); `Editor/SoldierRigBuilder.cs` (`Kinds`); `Sim/TacticalRules.cs`; models through
   `Tools/blender/build_roster.py` (a third-party model first, under the licence rules; else kit
   on what we have: the Thumper's rig for the Douser, the Hauler's hull for the Wain); icons in
   `Tools/check_licences.py`'s own-art list; Build steps 2-4.
4. **Their rules.** The flare (`World/SightMap.cs`, `TrySpot`, `Unit.OrderFireAt`); the smoke
   shell (`SightMap.AddSmoke`, the fire rules); litters (`World/GameWorld.Wounds.cs`: a Wain
   holds pallets, `SetDownAt` when it dies); the escort (`AI/MechBrain.Escort.cs`, new; one
   world call only the knight makes, on the pattern of `CmdMove`'s `guildToo`; the refusal and
   its line in `World/GameWorld.SayWhy.cs`).
5. **The staff.** The wing term in `AI/StrategySelector.cs` (in the score, beside `bias`); the
   habits in `AI/Commander.cs` after `DrawPersonality`'s last draw; the company in the picks
   (`PickInfantry` and its like draw one number whatever the weights, so no stream moves); the
   Wain's order; the answers of section 6; `MechNeed`.
6. **The knight.** The wing's term in `OrderHeed` (by kind of ask), `FriendSpend`, `PunishWill`
   (`AI/MechBrain.Petition.cs`, `.Friends.cs`, `.Night.cs`): pure, gated on `WingCreed.Active`
   itself (the order's lean on the men and on deserters is gated on `CounselAllowed`, a different
   test, and its lean on petitions is not gated at all).
7. **Menus and words.** The wing rows' doctrine lines as a tooltip at the control
   (`UI/MenuController.cs`, `UI/StarForgeMenu.uxml`), a wings page in the Field Manual
   (`UI/LoreText.cs`), unit blurbs; `docs/gameplay.md` ("only the paint differs", the unit table,
   the Train keys), `docs/ai.md` (the roster, "leans its own way", its Mech, the one officer),
   `docs/mechs.md` (the petition), `Wings.cs`'s header comment, the area notes; the lore rows the
   author approved.
8. **The league and the gate.** `AI/EvalOverrides.cs` (`Side.wing`), `-sfwing0`/`-sfwing1` in
   `Game/AIEvalRunner.League.cs`, `"wing"` on `Tools/league.py`'s entrants; then section 8.

If that is too much for one session: **51b the manner** (stages 1, 2, 5-8 without the units; the
league can already rank the leans) and **51c the companies** (3, 4 and their picks: a roster
session, then the gate again).

**Other modes.** A Season keeps its wings from the first engagement, so one doctrine a side for
all nine. 2 v 2 (backlog 32): allies of different wings each bring their own company. The
campaign: its rule R20 asks for "a Host survey party (the wing's own unit, which takes orders and
must stand a time on an outcrop)"; the wing's company can play it with no fifth unit type. That
is the campaign's call when it is built.

**Considered and left out:** a wing order or stance (new keys and AI use for what the companies'
instincts already do); anything on ore or on sealing an outcrop (too near "not costs and
timings", and the guild takes no orders); the staff raising its gantry earlier or pushing on a
smaller army (timings); keying the AI's memory by wing (the lean is not learned, so one file
stays); a guess at the player's style from his wing; `DoctrineVariant` or `VariedDoctrine` as
the carrier (evaluation-only, and blended into the saved weights).

## 10. Cards waiting for the author

To be asked as cards on his return (the first option is the proposal):

1. **Which special units?** A, Both ways (Pathfinder, Douser, Wain, Yeomen) · B, One engine each
   (Lightmast, Shroud, Ark, Cradle) · C, The line (plain fighting companies) · or a mix by wing,
   or other units and names.
2. **Whose are the Yeomen while the knight stands?** The knight's (they take no orders from his
   landing to his fall) · the commander's (set C's form: under orders, 25% harder near him) · no
   Yeomen (the Returners' unit from set B instead).
3. **How large is each trade?** Plain · Light · Heavy (section 4).
4. **The lore rows of section 5?** As written · the substance, in his own words · not yet.

Taken as defaults until he says otherwise: the names; `Y` on the Garrison for all four; the caps
and starting costs; a Wain is shot at like any wagon; Yeomen raised at the second stripe, in the
cape, and carried in a Season only from the third; a carried veteran the other wing cannot train
becomes a Trooper of that rank; 51b as one session unless the PM splits it.
