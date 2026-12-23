# 2 v 2 and general alliances: AI concept and technical draft (backlog 32)

**Status: a draft, 2026-12-15. Nothing here is built and nothing here is decided** beyond what
section 2 lists. It is the AI half of backlog 32, written ahead of the item's own sweep and design
session (32a in [backlog-prompts.md](backlog-prompts.md)), which still owes the whole-game sweep
(rules, map, HUD, palettes) and the author's cards. Section 18 holds the choices this draft
leaves to the author, each with the default it assumes.

**Since 2026-12-23 the [design](alliances-design.md) is the plan.** It keeps this draft except where its
section 6.3 says otherwise, and its section 11 has the author's answers to section 18. Three ideas below
are dropped by those answers: the weaker allied Mech (13.5), calls of the player that come first (10.3)
and less teamwork at lower difficulties (10.4).

How the facts were taken: greps and reads of the working tree at `d35e8ff` on 2026-12-15. Every
`file:line` is from that tree. No play mode, no measurement: the numbers in sections 10 to 16
are starting values to tune, not results.

Related: [the opponent AI](ai.md), [Mechs](mechs.md), [wing doctrines](wing-doctrines.md),
[multiplayer audit, "Advice for 32"](multiplayer-audit-1.md#133-advice-for-32),
[campaign design](campaign/campaign-design.md) (R10, R17, decision 7).

## 1. In short

- **One Commander a side, as today. No team brain.** Allies coordinate through a small set of
  **signals** (an attack call, a call for help, an answer) that are public orders like any other.
  A human ally sends and reads the same signals, so an AI ally and a human ally are
  interchangeable, and multiplayer (33) needs no second protocol.
- **The literal port is small, the model is not.** `Scripts/AI` is 22 files and 9,970 lines.
  About 40 lines spell out two sides (`1 - team` on 18, "team above 1" on 15). The real work is
  that the AI's picture of the match has exactly one enemy: one enemy base, one enemy army, one
  enemy Mech (`AITypes.cs:150-181`, read on about 170 lines).
- **The picture splits into one view a foe plus one "focus foe".** The Commander keeps a view of
  every hostile side and names one of them the foe its waves go for. With one foe the focus is
  that foe, which is how a 1 v 1 keeps playing as it does now.
- **Allied Mechs are a pair, not a unit.** Each keeps its own brain. They agree who goes and who
  stays, join a duel two against one, never take one alone against two, and may mend at an
  ally's bay.
- **The first gate of every stage is 1 v 1 unchanged**: the Full evaluation against the last
  record, per opponent, within the spread.
- **Cost is the open risk.** Two Commanders and two Mech brains stay under 6 ms a step at p99
  today (`docs/performance.md`). Four of each must be measured, not assumed.

## 2. Already decided (not reopened here)

| Decision | Source |
|---|---|
| General alliances: teams are a per-side setting, so three-sided and four-way fields work as well as 2 v 2 | backlog 32, card 2026-12-09 |
| Built before the campaign, which uses it from its third act | backlog 32, 2026-12-08 |
| Allied Mechs coordinate ("talk to each other"), may be mended at an ally's bay (that each is a little weaker was dropped by the author, 2026-12-23) | backlog 32, the author's notes |
| Base positions are a generator input | campaign design, R10 and decision 7 |
| One Mech Bay and one Mech a side | lore (the Gantry Right), `docs/mechs.md` |
| Every ore outcrop keeps its twin through the map centre | lore; fit the game to it |
| The Commander never cheats: enemy units through `GameWorld.Sees`, ground through `Visible`, orders through `Cmd*` paid from its action budget. The Mech's brain is exempt by design | root `CLAUDE.md`, AI invariants |
| The four wings and their usual pairs (Kindlers with Bearers, Keepers with Returners; every other pairing has happened too) | lore, section 2 |

## 3. Words

- **Side**: one base, one faction, one wing, one guild of Diggers, one Mech Bay and Mech, one
  controller. The code calls this `team` today (0 and 1).
- **Team**: the sides that are not hostile to each other. 2 v 2 is two teams of two; a
  three-sided field is three teams of one.
- **Hostile(a, b)** and **Allied(a, b)**: the two predicates everything asks. Never `1 - team`.
- **Neutral**: ore, boulders, creatures, the kept twin house. Today "team above 1" or `team == 2`.
  With four sides the ids 2 and 3 become real sides, so neutral needs a marker of its own.
- **Controller**: who gives a side its orders. A human, a `Commander`, or a `ScriptedOpponent`.
- **Focus foe**: the hostile side a Commander's waves are going for now.
- **Signal**: a message from one side to its allies (section 10).

## 4. The fields the AI must play

| Field | Sides | What it asks of the AI |
|---|---|---|
| 1 v 1 | human or AI against AI | Plays exactly as today. The gate for every stage. |
| 2 v 2, human with an AI ally against two AIs | 1 human, 3 Commanders | The main case. An ally that helps and follows; two foes that work together. |
| 2 v 2, four AIs | 4 Commanders | Spectate, the league, the evaluation. |
| 2 v 2, two humans a team | later (33) | Nothing new if signals are public orders. |
| Three-sided | 3 teams of one | Campaign 17 and 20 (R17). A choice of foe, and no stall where each waits for the others to fight. |
| Four-way | 4 teams of one | The same, with more of it. |
| Uneven (1 v 2, 2 v 1) | campaign | The lone side must not read two foes as one double-sized foe at one base. |

## 5. Concepts weighed

### 5.1 How allies coordinate

| Concept | What it is | For | Against |
|---|---|---|---|
| A. Team brain | One AI orders both allied sides | Best coordination, least code in tactics | A human ally cannot take part; it needs double the action budget or breaks it; multiplayer cannot replace half of it with a person; 1 v 1 code path forks |
| B. Independent, silent | Each Commander plays its own game beside the other | Cheapest; nothing new to break | Allies attack different foes at different times and lose piecemeal; the human gets no say and no news |
| C. Hidden blackboard | Commanders share a private data structure | Easy to write | The human ally is outside it; it invites reading an ally's bank, queue and plan, which no human ally can see; nothing to show on the HUD |
| **D. Signals (proposed)** | Independent Commanders that send and hear a few public calls | Works the same for AI and human allies; each call is visible, costs an action and can be counted in the evaluation; multiplayer-ready (audit A16) | Coarser than a team brain; a vocabulary and its HUD to build |

B is also the control: stage A3 (section 17) builds it first, so that D's worth can be measured
against it.

### 5.2 How allied Mechs work together

| Concept | For | Against |
|---|---|---|
| One brain for both Mechs | Tight play | Two wings, two orders, two knights: against the lore, and a human-steered Mech (backlog 9) cannot be half of it |
| Two brains, no contact | Nothing to build | Both mend at once, both hunt the same prey, each duels alone |
| **Two brains that agree by rule and say so (proposed)** | Fits "Mechs talk to each other"; the player can follow what the pair does | New judgement for two hostile Mechs; new lines to write to the lore's rules |

## 6. Principles

1. **One Commander a side.** Its perception, action budget, personality, creed and memory slot
   are its own.
2. **An ally is told, not read.** A Commander knows of an ally what an allied human would know:
   what shared sight shows, and what the ally signals. It does not read the ally's plan, squads,
   targets, queue or memory.
3. **The invariants hold a side.** Hostile units only through `Sees(side, unit)`; ground only
   through `Visible`; every order, signals included, through a public `Cmd*` that names the
   acting side and is paid from that side's `ActionBudget` (5.5 actions a second, cap 14).
4. **1 v 1 is unchanged.** One foe means one view, one focus, no signals sent and none heard.
5. **Repeatable.** No new draw on a match stream. A side's new judgement draws only from that
   Commander's own `Rng`; a feature that is off draws nothing.
6. **The player stays the deciding force.** The AI ally follows the player's calls before its
   own, and each Mech of a team is a notch weaker.
7. **Cost is budgeted and measured** (section 16).

## 7. What the AI needs from the world

The world's own design is 32a's. This is only the contract the AI code would be written against.

| Needed | Replaces today | Note |
|---|---|---|
| `SideCount`, a `Faction` a side | `factions` of two (`GameWorld.cs:222`) | Arrays sized by the number of sides |
| `Hostile(a, b)`, `Allied(a, b)`, `IsSide(team)` | `1 - team`, `team > 1`, `team < 2`, `team == 2` | Neutral gets its own marker |
| `HostileSides(side)`, `AlliedSides(side)` | nothing | Small fixed lists, no allocation |
| `Sees(side, unit)` with allied sight folded in | `e.SpottedUntil(team) > time` (`GameWorld.Tactical.cs:65-70`) | One predicate: the AI's fairness rule and, later, the network's filter |
| `Visible`/`Explored(side, p)` the same way | per-side fog | |
| `StartPos(side)` and the map's list of start places | `StartPos(team)` over two (`MapInfo.cs:27`) | The AI may know the places, not who holds which |
| `MechOf(side)`, `BayOf(side)` over all sides | `team < 2` guards (`GameWorld.Mech.cs:48-49`) | |
| `CmdSignal(side, kind, at, about, when)` and its `GameEvent` | nothing | Section 10 |
| A bay that mends an allied Mech | own bay only | Section 13.3 |
| A Mech strength scale a team | one scale | Section 13.5 |
| The end of a match by team; what becomes of a fallen side's units | two-side check (`GameWorld.cs:788-808`) | Section 11.5 |
| Friend-lane and friendly-fire tests that count allies | same-side units only (`GameWorld.Tactical.cs`, `FriendInLane`) | Else allies shoot through each other |
| A rally and a bay facing that do not ask for "the" other base | `StartPos(1 - team)` (`Unit.cs:1034`, `GameWorld.Mech.cs:159`, `:187`) | Nearest hostile start place |

## 8. Where the AI assumes two sides today

Counts are lines matching the pattern in `Assets/StarForge/Scripts/AI`.

### 8.1 Literals (the small part)

| Pattern | Lines | Where |
|---|---|---|
| `1 - team` | 18 | `MechBrain.cs` 12 (`:145` `Foe`, `:295`, `:798`, `:811`, `:1021`, `:1046`, `:1147`, `:1155`, `:1166`, `:1190`, `:1195`, `:1282`), `Perception.cs` 3 (`:131`, `:148`, `:152`), `MechSpeech.cs:973`, `ScriptedOpponent.cs:60`, `MechBrain.Petition.cs:240` |
| `team > 1` (neutral) | 15 | `MechBrain.cs` 9, `MechSpeech.cs` 3, `Commander.Petition.cs`, `MechBrain.Petition.cs`, `MechBrain.Escort.cs` 1 each |
| `team == 2` (the kept twin house) | 2 | `Commander.cs:2258`, `:2861` |
| `team < 2` | 2 | `MechBrain.cs:763`, `:848` |
| `team == 0` / `team == 1` | 2 | `MechSpeech.cs:983` (the journal is side 0's), `EvalOverrides.cs:28` |
| Arrays of two | | `EvalOverrides.Sides` (`EvalOverrides.cs:26`), `Wings.current` (`Wings.cs:16`), `MechBrains` filled by `t < 2` (`GameBootstrap.cs:179-183`) |
| One AI side | | `AI` is side 1, `PlayerProxy` side 0 in spectate and league runs, one GPU field, the Mech of side 1 speaks to `AI` (`GameBootstrap.cs:168-184`); memory learns from `winner == 1` (`:207`) |

Across all of `Scripts` and `Editor` the same patterns are far more common (`team > 1` 76 lines,
`team < 2` 58, loops `t < 2` 42, `team == 2` 23, `1 - team` and `1 - u.team` 27): that is the
world's port, not the AI's.

### 8.2 The single-enemy model (the large part)

| What | Where | Lines that read it |
|---|---|---|
| One enemy block in the snapshot: counts, army values, commit peak and flow, pressure, `enemyBase`, `scoutConfidence`, one Mech (`eMech*`) | `AITypes.cs:150-181` | `enemyBase` 44 (26 in `Commander.cs`), `eMech` 73 (27 in `Commander.cs`, 24 in `MechBrain.cs`), `eArmy` 41, `eCommit` 11 |
| Base guesses are the three mirrors of the own start | `Perception.cs:87-91` | `BaseGuesses[0]` as "where they are" at `Commander.cs:876`, `:931`, `:2479`, `Commander.Truce.cs:47`, `Commander.Wounds.cs:32`; all guesses at `:1968`, `:2781` |
| "Our half" is nearer us than them | `Perception.cs:315-318` | `eArmyOurHalf`, the commit peak and flow, the rusher read |
| One memory entry for "their Mech" | `Perception.cs` (`Forget`, `mechSeenFalling` `:148`) | the Mech threshold, hurt and away waves |
| One opponent filter, one player profile, one set of bandit weights | `OpponentModel.cs`, `AIMemory.cs:16-45` | `StrategySelector.cs` |
| One influence field with a friendly and an enemy channel | `InfluenceMap.cs` (64 x 64, 4 channels) | guard points, safe spots |
| A wave that loses its target takes "the nearest structure it remembers" | `Commander.cs:2609-2628` | any hostile side's, which is right only by accident |
| The Mech's `Foe` is one place and `foeMech` one Mech | `MechBrain.cs:145`, `:295` | duel, hunt, advice, the bay's worth |

## 9. Perception and the read of each foe

### 9.1 Memory entries carry their side
Each remembered sighting gets the side it belongs to. Matching a sighting to an entry stays by
type and nearness, within one side. Forgetting is unchanged.

### 9.2 The snapshot: a view a foe, and the focus
- `FoeView`: today's enemy block, once for every hostile side (counts, `armyValue`,
  `armyEstimate`, composition values, base known and where, scout confidence, the Mech fields).
- The snapshot's flat `e*` fields stay and mean **the focus foe's view**. The 170 lines that read
  them keep compiling and keep their meaning, and with one foe they hold what they hold today.
- **Threat fields are sums over all hostile sides**, because a base does not care whose rifles
  are at its gate: `eArmyNearOurBase`, `eArmyOurHalf`, the commit peak and flow,
  `sinceAggression`, `pressure`. Home defence and the rusher read use these.
- **Target fields are the focus foe's**: `enemyBase`, their structure counts,
  `eArmyAwayFromHome`, `scoutConfidence`.
- Composition for counters (`eAirValue`, `eHeavyValue`, `eAntiAirValue`) is the focus foe's plus
  half of every other hostile side's. The half is a starting value.

### 9.3 Where the bases are
The three mirror guesses fit a map with two starts. With start places as a generator input the
honest equivalent is: the Commander knows the map's start places (a player knows them too), not
who holds which. Allies' bases are known from the first second if sight is shared. So the guesses
are the start places that are neither its own nor an ally's, nearest first, and each foe's base
is "known" when one of its structures has been seen. Scouts go to the nearest place not yet
seen; allies split the places between them by a `Taking` signal (section 10) rather than both
walking to the same one.

The map's layout (allies side by side with a front between the teams, or allies opposite each
other with a foe on either hand) is 32a's choice. The AI assumes neither: it works from
distances and paths.

### 9.4 "Our half" becomes "our ground"
A unit is on our ground when it is nearer our base than its own side's base, as today, taken
foe by foe. For aid (section 10) a second test: on an ally's ground.

### 9.5 Their Mechs
One memory entry a hostile side's Mech, each with the rule the single entry has today (believed
until seen to fall, or 300 s unseen). The snapshot's `eMech*` fields hold **the Mech to fear**:
the believed-alive hostile Mech nearest our base, whatever its side. A count of hostile Mechs
believed alive is new.

### 9.6 What is known of an ally
From sight (if shared): every allied unit and structure, so the ally's army value and where it
stands, its base, its Mech and its Mech's state. From signals: its last calls. Not known: its
ore and supply (unless the HUD shows them to an allied human, section 18.2), its queue, plan,
squads, targets and memory.

### 9.7 One opponent filter a foe
`OpponentModel` (six styles, a Bayesian filter) is instantiated once a hostile side and fed that
side's view. Two team-level reads come from them: the threat of early aggression is
`1 - (1 - p1)(1 - p2)` weighted by how near each foe is, and "both expanding" opens the timing
window that one expanding foe opens today.

### 9.8 Memory
`AIMemory` today holds one player's profile and one set of bandit weights.
- **Team games get their own block** (games, wins, weights). A 2 v 2 result depends on the ally,
  so it should not move the 1 v 1 weights.
- **Only a hostile human is learned from.** A match where the human was the ally teaches nothing
  about the human as an opponent.
- **One writer a match.** With two Commanders hostile to the human, the lower side id saves.
- Evaluations keep running with memory off. The saves are sealed (the author's decision,
  2026-12-08): new fields go under the same seal.

## 10. The council: how allies coordinate

### 10.1 The channel
`GameWorld.CmdSignal(side, kind, at, about, when)`: a public order. It checks that the side is
alive, costs the sender one action, raises one `GameEvent`, and reaches allied sides only. The
HUD draws it as a ping with one line of text from that side's officer; an allied Commander gets
it as `HearAlly`. Rate limit: one signal a side every 3 s, so that neither a person nor an AI
can flood it.

| Signal | Carries | Meaning |
|---|---|---|
| `Attack` | place, seconds until arrival | "I am going in there, then." |
| `Help` | place | "My base, or this ground, is under attack." |
| `Coming` | seconds until arrival | The answer yes to either. |
| `Cannot` | (optional place) | The answer no. With a place: "I am striking there instead." |
| `FallBack` | | "I am breaking off." Ends an `Attack` or releases a `Help`. |
| `Taking` | place | "This ore field, this start place to scout, is mine." Lapses after 120 s with nothing there. |

Six kinds, no free text. Whether a sighting signal ("their Mech, here") is needed depends on
shared sight (section 18.1): with it, no.

### 10.2 What a Commander does with them
All of this sits in `RunTactics`, as plain rules, on the Commander's own clock.

**Choosing the focus foe.** A score for every living hostile side: its believed army at its base
(less is better), the path to it (nearer is better), a bonus when an ally's last `Attack` names
its ground, a bonus when its Mech is believed gone or away. The focus is kept for at least 90 s
unless that foe falls or the own base is under attack, so that two foes cannot pull a Commander
back and forth. With one foe the score has one entry.

**Calling a wave.** The side whose wave trigger fires first sends `Attack` with its target and
its arrival time (its staging wait plus the walk).

**Joining a wave.** On hearing `Attack`: if the own force is at least 0.6 of the own wave
threshold and home is quiet, take that foe as focus, stage at the own staging point, and leave
so as to arrive within 10 s of the caller. Answer `Coming`. Otherwise answer `Cannot`. The caller
extends its staging by at most 20 s for an ally that said `Coming`, never more: a wave that waits
is a wave caught.

**Asking for help.** Home defence sends `Help` when the hostile force near the base outweighs
what stands there by a margin (start: 1.3).

**Answering help.** In this order:
1. The own base is under threat too: `Cannot`.
2. The attacker's base is nearer than the ally's and the own force could start a wave:
   `Cannot` with that place, and go. The attacker's army is away from home; this is the
   existing CounterAttack plan's moment, and it lifts the siege from the other end.
3. Otherwise send an aid group: the reserve, or up to half of the main squad not in a committed
   wave, leaving at least four tenths at home. Answer `Coming`.
The aid group goes home when the ally's ground has read clear for 10 s or the ally signals
`FallBack`. One aid every 90 s at most, so a feint cannot march it up and down the map.

**Ground.** An expansion site within reach of an ally's Foundry, an ally's pegged plan or an
ally's `Taking` is passed over.

**Plans.** Two allies both on an economy plan are a gift to the other team. Proposal: the bandit
gets "my ally's visible army is small" as a context feature, so that the selector learns the
answer, instead of a rule that forbids the pair.

### 10.3 A human ally
- The player's signals are the same six, from a ping key (not W, A, S or D) or the minimap.
- The AI ally answers every `Attack` and `Help` from the player with `Coming` or `Cannot`, in one
  line of text. Text only, as the game's reports are.
- *Dropped by the author's card, 2026-12-23: a player's call weighs as any ally's.* **Follow my calls** (default on): the player's `Attack` is joined at 0.45 of the threshold
  instead of 0.6 and overrides the ally's own focus.
- The AI ally sends its own `Attack` calls at most every 45 s and never calls `Help` for a raid
  home defence is winning.
- Its lines come from its own wing's officer. New player-facing lines follow the lore's writing
  rules (section 13 of the lore) and take no side.

### 10.4 By difficulty

*Dropped by the author's card, 2026-12-23: full teamwork at every difficulty.*

| Difficulty | Hears and sends |
|---|---|
| Recruit | Answers `Help` only. No joint waves. |
| Veteran | All six. Joins waves, arrival not timed. |
| Commander | All six, timed arrival, the counter-strike answer, the Mech pair's rules in full. |

### 10.5 A switch for the measurement
`Commander.NoCouncil` (a static, off by default, reset where the other A/B statics are): no
signal sent or heard. It is stage A3's behaviour and the control for the council's worth.

## 11. Tactics with allies and several foes

1. **Wave targets.** A wave whose target is gone takes the nearest remembered structure of the
   **focus foe**, then of any hostile side, then that foe's Diggers, then the sweep
   (`Commander.cs:2609-2628`). When the focus foe has fallen, the next focus is chosen and
   announced with a new `Attack`.
2. **Home defence** reads the summed threat within its 55 m. Two hostile groups from two sides
   are one threat to the base and are fought as one.
3. **Guard point and Sentinels** face the nearest hostile start place not yet seen empty, not
   `BaseGuesses[0]`.
4. **Harass and focus fire.** The victim tests that skip the twin house (`e.team == 2`) become
   "not hostile". Harass goes for the Diggers of the foe with the weaker guard, which need not
   be the focus foe.
5. **A fallen side with a living ally** (if its units stay, section 18.4): its Commander keeps
   `RunTactics` and `RunMicro`, drops `RunMacro`, takes the ally's guard point as home and joins
   every allied `Attack`.
6. **Three-sided and four-way fields.** The risk is the stall where every side waits for the
   others to bleed. The focus score already prefers the weak and the near; add a bonus for a foe
   that is in a fight with a third side now (strike the busy one), capped so that it cannot
   outweigh distance. The evaluation counts matches that reach the time cap (section 15).
7. **Friendly fire.** Allied units count as friends in every lane test and in the Mech's own
   "friends in the blast" judgement, with the same caution as own men.
8. **The truce, wounds, recon fire** are a side's own matters and stay as they are; only their
   "which way is the enemy" lines change with item 3.

## 12. Macro with allies

- **Placement.** An ally's structures and plans block a spot like the side's own (`CanPlace`
  already asks the world).
- **The guild.** Diggers stay a side's. An allied gun is no danger to them; a seam nearer an
  ally's Foundry than the own one is left to the ally while the own field has ore.
- **Counters.** Built against the composition of section 9.2.
- **No gifts of ore in the first version** (section 18.3): the notes do not ask for them, and a
  gift is a new order with its own abuse (feeding one side).
- **Supply.** `MaxSupply` is 200 a side, so a 2 v 2 peaks at about twice a 1 v 1's units.

## 13. Allied Mechs

The Mech's brain is omniscient by design and stays so. It may read every side directly; what
follows is judgement, not perception.

### 13.1 Several hostile sides
- `Foe` becomes the hostile start place that matters now: the Commander's focus foe when its
  staff has called a wave, else the nearest.
- Every `MechOf(1 - team)` becomes a loop over hostile sides. The prey values that read
  "has their Mech dropped" (`MechBrain.cs:811`, `:1155`) ask it of the bay's own side.
- The army balance (`MechBrain.cs:1147-1166`) compares the team's strength in reach with the
  hostile strength in reach, not side against side.

### 13.2 Two hostile Mechs
- **Never one against two.** A duel is refused, or broken off, when a second hostile Mech can
  reach the fight before it is decided and the allied Mech cannot.
- **Two against one is taken.** When the allied Mech duels within reach and the own base is
  quiet, join it.

### 13.3 The pair
Rules both brains follow, so the outcome does not depend on which speaks first:

| Situation | Rule |
|---|---|
| Both would leave to mend | The one with less hull goes. The other holds the team's ground until it is back. Equal: the lower side id goes. |
| One withdraws with a hostile Mech after it | The other stands on its road home unless its own hull is under half. |
| Both pick prey | The second to choose takes the first one's mark if it is in reach (a bonus in `BestFocus`, not an order). |
| One base is attacked | The nearer Mech defends it. The other stays where it is unless it is the nearer to the attacker's base, and then it hunts there. |
| An ally's bay is nearer, or the own bay is gone | Mend there, if the rule allows and the gantry is free; the own bay is preferred when it is no more than about 15 s further. |

Because the brain can read its partner's state, the rules need no message to work. **The talk is
for the player**: each rule that fires is said, by the knight who acts, in one line, and goes out
as a signal an allied human can read. That is "Mechs talk to each other" as the player meets it.

### 13.4 Mending at an ally's bay: what it changes for the staff
- A Mech whose bay has fallen is no longer stranded. The Commander's "their Mech is hurt" and
  "their bay is the target" judgements (`WaveTarget.MechBay`, the hurt wave) must look at both
  bays of the hostile team.
- The accepted rule "a healthy bayless Mech is not chased" stays.

### 13.5 A notch weaker

*Dropped by the author's card, 2026-12-23: an allied Mech is as strong as any.*
One scale in the Mech rules (hull and guns), applied a team. The AI must not carry the Mech's
worth as a constant: `Defs.ArmyValue(UnitType.Mech) * (750f / 950f)` (`MechBrain.cs:1166`) and
the Commander's `MechNeed` (`Commander.cs:96-99`, from `TacticalRules.MechTrooperWorth` and the
Mech's army value) read one `MechWorth(side)`. The size of the
notch is the author's (section 18.6) and is measured in Maulers with the Mech duel trials, as the
2026-11-25 strength round was.

### 13.6 Petitions
Today a staff or the player petitions the own knight (`Hold`, `Strike`, `Home`). With allies two
more askers exist: the allied player and the allied staff. Proposal: an ally's petition is heard,
judged more strictly, and never `Home` (a knight's road home is his own host's to ask). This
touches the lore's "how a wing asks" and the Gantry Right, so it is the author's call
(section 18.5).

### 13.7 Speech
- The journal and the spoken lines are side 0's today (`MechSpeech.cs:983`). They become the
  local side's, and an allied knight's calls reach the player as signals.
- Lines that speak of one host across the field need a form for two.
- The pair's lines (section 13.3) are new text: written to the lore's rules, the knight's and
  the core's voices kept apart, any Old Language built from `docs/lore/old-language.md`.

## 14. Wings, creeds and companies

- A wing a side: `Wings.current` holds two today (`Wings.cs:16`), `MatchSettings` a
  `playerWing` and an `acrossWing` (`GameBootstrap.cs:35`).
- Every Commander already takes its wing's creed, and a knight's judgement leans by the wing
  that asks him (`MechBrain.Friends.cs:63-68`; backlog 51), so a four-wing field brings all four
  doctrines and all four companies at once. That mix has never been
  played: the Yeomen's escort, the dousers' smoke, the pathfinders' flares and the wains on one
  field are a check of their own.
- The quick setup's default pairs follow the lore: Kindlers with Bearers against Keepers with
  Returners. Any pairing can be set. Nothing the game says prefers a wing.

## 15. Evaluation and checks

### 15.1 Formats

| Id | Match | Answers |
|---|---|---|
| T1 | 1 v 1, today's Full | Unchanged? Per opponent against the last record, over several runs (never game for game: two runs of one seed part within 4 to 120 s as it is). |
| T2 | 2 Commanders against 2 scripted (Rusher with Macro, Turtle with Harasser, two Rushers, two Macros) over the fixed seeds | Does a pair of AIs beat pairs of archetypes? |
| T3 | T2 with `NoCouncil` on, alternating | What the council is worth. |
| T4 | 1 Commander with a scripted ally that sends calls on a timetable, against 2 Commanders | Does the AI ally follow a "human"? |
| T5 | Three-sided and four-way, all Commanders | Plays to an end, no stall, no exception. |
| T6 | 4 Commanders, sides and pairings swapped (the league) | Is any start place or pairing favoured? |

### 15.2 New numbers on the evaluation line (a `team:` part)

| Number | Proposed target |
|---|---|
| Joint waves: both allies' waves at the target within 15 s of each other, of all waves called | over half at Commander difficulty |
| Aid: groups sent, arrived before the base fell, bases saved | reported; no target until T3 has a baseline |
| Share of wave time both allies had the same focus | reported |
| Signals a side a minute | under 4 |
| Shots at allies by AI units; allied hits from a Mech's guns | 0 and near 0 |
| Duels taken one against two | 0 |
| Matches at the time cap in T5 | no more than in T2 |
| Actions a minute a side | under today's cap, each side |
| T3: wins with the council against without, 20 games each way | not fewer, and matches no longer |

### 15.3 Named trials to write (`Editor/AllyTrials.cs`)

| Trial | Passes when |
|---|---|
| `Sight` | A hostile unit seen only by side A is `Sees`-true for allied side B and false for a third team |
| `NoHostile` | Two allied armies parked in each other's reach for 300 s: 0 shots, 0 focus orders |
| `Help` | A staged raid on A's base: B's aid group leaves within 10 s of the call, arrives, and is home again within 30 s of the all-clear |
| `Counter` | The same raid with the raider's base nearer B: B answers `Cannot` with a place and its wave starts |
| `JointWave` | Arrival gap of the two waves 15 s or less |
| `MechPair` | Two against one joined; one against two refused; only one of the pair mends at a time |
| `MendAtAlly` | A bayless Mech under half hull mends at the ally's bay |
| `Fallen` | A side without a base keeps fighting, and the match ends by team |
| `BugTrials.Statics` | Lists `NoCouncil` and every new static |

### 15.4 Tools to extend
`EvalOverrides.Sides` to the number of sides; the scripted opponent's `foe`
(`ScriptedOpponent.cs:60`) to the nearest hostile start place; `Tools/league.py` configs with
teams; the trace and the checksums a side (multiplayer audit, advice 14).

## 16. Cost on the Neo

- **Measured today** (`docs/performance.md`, the benchmark's AI against AI match): the AIs and
  both Mech brains together stay under 6 ms at p99, the Mech brains under 1 ms.
- **Not measured**: four Commanders and four brains on a bigger map with about twice the units.
  If nothing is shared, expect about twice the AI time, with per-unit loops growing on top.
- Ways to hold it, in order of how little they change:
  1. **Stagger the passes.** Each Commander's macro pass comes every 0.28 s
     (`Commander.cs:663`); offset each side's clock so that no step runs two.
  2. **One influence field a team** when sight is shared (two fields, not four). Today side 1
     has the GPU backend and a second Commander computes on the CPU (`GameBootstrap.cs:168-178`).
  3. A view a foe adds loops over remembered sightings, not over all units.
- **Target**: the benchmark's step p99 and its count of frames over 40 ms on a four-side
  AI match, set against the author's 35 fps bar. Baselines are re-taken after 32 in any case
  (the seed-1000 map changes).

## 17. Build order (the AI part)

Each stage ends with T1. Sizes are rough: S a session, M one to two, L two or more.

| Stage | What | Size | Gate besides T1 |
|---|---|---|---|
| A0 | The world's contract (section 7). Not AI work; listed because everything waits on it | 32b's | the world's own checks |
| A1 | Literal port: predicates and loops for section 8.1, a Commander and a Mech brain a side, `EvalOverrides` a side | S | compiles; a 1 v 1 Quick as before |
| A2 | Several foes: the view a foe, the focus foe, bases from start places, a filter a foe | L | T5 |
| A3 | Silent allies: allied sight, lanes, placement and ore, the fallen side, the end by team | M | `Sight`, `NoHostile`, `Fallen`; T2 recorded as the control |
| A4 | The council | L | `Help`, `Counter`, `JointWave`; T3 |
| A5 | Allied Mechs: two hostile Mechs, the pair, mending at an ally's bay, the notch | L | `MechPair`, `MendAtAlly`, the bay edge cases, the duel numbers for the new scale |
| A6 | The human ally: ping keys, the HUD's pings and lines, follow my calls | M (with a UI session) | T4 |
| A7 | Memory's team block, the selector's context, tuning, T6, `docs/ai.md` and `docs/mechs.md`, the area notes, the records | M | a Full of T1 and T2 |

A1 to A3 are refactors with a 1 v 1 that must not move. A4 and A5 are where the game changes.

## 18. Open choices for the author

Answered on 2026-12-23: [design, section 11](alliances-design.md#11-the-authors-answers). The default is what this draft assumed.

| # | Choice | Default assumed | Other answers |
|---|---|---|---|
| 1 | Sight between allies | Shared | Each side its own (then a sighting signal is needed, and four fields) |
| 2 | May an ally's ore and supply be seen | Shown on the HUD to an allied player, and then the AI may read the same | Never |
| 3 | Gifts of ore | None in the first version | A `CmdGive` with a limit |
| 4 | A fallen side with a living ally | Its units fight on under its own Commander | They pass to the ally; they are removed |
| 5 | A petition to an ally's knight | Heard, judged more strictly, never `Home` | Not at all; as the own staff's |
| 6 | How much weaker a Mech is in a team game | About 0.85 on hull and guns, then measured | Another figure; only against a human-led team |
| 7 | The AI ally's difficulty | The match's | Its own setting |
| 8 | Does the AI ally follow the player's calls first | Yes, a switch, on by default | It judges for itself |
| 9 | Do AI pairs coordinate at every difficulty | By difficulty (section 10.4) | Always in full |
| 10 | Team-game learning | Its own block in the memory | Shared with 1 v 1; none |
| 11 | Hospitals, celebrants and morale across allies | A side's own in the first version | Shared |
| 12 | Friendly fire toward allies | The same caution as toward own men | Stricter; none |

## 19. Not in this draft

- The world's rules, the four-base map, the HUD, palettes and models for four sides: 32a's sweep.
- No code, no play mode, no measurement. Every proposed number is a starting value.
- `MechSpeech`'s 1,667 lines were not read line by line for one-host wording.
- The morale and desertion rules with four sides (where deserters go, whose knight judges them).
- The headless evaluation player and the league's file formats in detail.
- Any change to the lore. Nothing here needs one; section 18.5 may.
