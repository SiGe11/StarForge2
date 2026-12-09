# Multiplayer: first audit (backlog 33)

**Status: first audit, written 2026-12-09, before backlog 32 (2 v 2, four sides, allied Mechs) is
built.** It is to be redone after 32, starting from this note (section 13). No code was written and
nothing was run for it. It rests on the code as read, on the records in `docs/measurements.md`, on
the benchmark reports stored on the development Mac, and on the vendors' pages as read on
2026-12-09 (section 15).

How to check it later:

- Code references are `file:line` in the tree at commit `4f9a476`, with other sessions' uncommitted
  work present that day. Lines drift, so each reference names its symbol. Paths are under
  `Assets/StarForge/Scripts/` unless they start elsewhere.
- Counts come from `grep -rn --include='*.cs' -E '<pattern>'` over the folders named; the pattern
  is given with each count.
- Everything said about backlog 32 is an assumption. Each is marked A1 to A16 and listed in
  section 12 with what changes in the verdict if 32 turns out differently.
- "Estimate" means not measured. Every byte size in section 5 is an estimate.

## 1. Verdict in short

1. **Multiplayer is feasible as a host-authoritative game.** One player's machine runs the match
   exactly as today (the rules, the NavMeshAgents, Unity's crowd, the AI). The others send orders
   and are sent only what their side can see. A first version is estimated at 18 to 27 sessions
   (section 10). The first two or three of them, a design and a spike, are a cheap go or no-go.
2. **Lockstep is not feasible on this simulation.** The backlog's finding is confirmed, and it is
   stronger than "doubtful": the game's own traces show two runs of one build on one Mac, with the
   step pinned, parting after 34 to 120 s of game time at a NavMeshAgent's output (section 3.1).
   A deterministic simulation means replacing navigation, steering, the time step and the float
   arithmetic: 30 to 50 sessions or more, with every balance number and evaluation taken again.
3. **No rule has to be rewritten for the recommended model.** The work lies around the rules: a
   local side in the view (today the human is the literal side 0), orders that cross a wire and
   are checked by the host, a replica mode for the client's world, the serialisation, the lobby,
   and a multiplayer rule set (the cheat off, no free pause or speed).
4. **Networking code:** the project's licence rules allow Unity Transport (Unity Companion
   License, referenced by the manifest as URP is) and the MIT libraries (LiteNetLib, Mirror).
   Recommended: an own small protocol on a transport behind an interface. Netcode for GameObjects
   does not fit a game whose state lives in one `GameWorld`. On paper all of it works with Mono on
   macOS and Windows; none of it has been run here.
5. **Lobbies:** a direct connection (address and port) costs nothing and needs no service. Join
   codes through Unity's services need a payment method on the Unity project in practice: the
   relay's free traffic scales with the number of connected players and comes to about 1.2 kB/s a
   player, between a seventh and a half of what this game is estimated to send (sections 5.3, 8).
6. **Four sides do not change the model.** They roughly double the traffic and the host's load.
   What 32 changes is the cost: if it leaves the sides as a pair in the code, multiplayer pays
   three to five more sessions first (A1); if it leaves the human at the literal side 0, one to
   three (A3).
7. **Recommendation:** keep 33 parked until 32 is built, and give 32's author the list in
   section 13.3 now. It costs 32 little and saves multiplayer whole sessions.

## 2. Scope

The game audited is today's 1 v 1 plus 32 as its backlog item describes it: four sides on a bigger
map, alliances as a per-side setting (the card of 2026-12-09: three-sided and four-way fields as
well as 2 v 2), one Mech a side, allied Mechs that talk and may be mended at an ally's bay.

The modes item 33 names: 1 v 1, 2 v 2, co-op against the AI, and a Mech mode (backlog 9's mode,
played online). Not looked at: ranked play, matchmaking by skill, spectators, replays, chat,
consoles, a browser build.

## 3. Lockstep: the finding tested

### 3.1 What the game's own measurements say

`docs/measurements.md`, "Game: The eval step pin and the headless player", the part "Why two runs
part" (2026-12-04):

- The evaluation pins every frame to one 0.1 s step (`Time.captureDeltaTime`,
  `Game/AIEvalRunner.cs:880`; `Step` and `Speed` at `:43`). With `GameWorld.Repeatable`
  (`World/GameWorld.cs:201-202`) the AI's influence field is computed on the CPU, the NavMesh is
  rebuilt inside the step and the island clock runs on match time. Every run writes one FNV-1a
  sum a step over each unit's id, type, side, position and hp bits, order and ore
  (`AIEvalRunner.cs:543`, `TraceStep`).
- Step 0 used to differ: `FindObjectsByType` returns objects in no fixed order. Fixed by sorting
  in `BeginMatch`.
- After that, 16 games over four pairs of runs part at 34.1 to 119.5 s, most at 83.7 to 83.9 s.
  Up to the parting step the NavMesh and the influence field are equal to the bit. The first thing
  to differ is one NavMeshAgent's output: one unit's `desiredVelocity`, or one unit's path corners
  and steering target while its position and velocity are still equal.
- With Unity's job workers off (`-job-worker-count 0`) one opponent's games stayed identical over
  4,131 steps in two of three pairs; the other games parted from 4.0 s.

So the same Mac, the same build, the same inputs and a fixed step still give different results
from run to run, and the cause is inside Unity's crowd. Lockstep needs the same result on two
machines, here an ARM64 Mac and an x64 Windows PC. The crowd does not give that and has no
setting for it.

### 3.2 Everything that is not deterministic

| # | Source | Where | Measured? | Lockstep would need | Matters when the host decides? |
|---|---|---|---|---|---|
| 1 | Unity's crowd: steering, avoidance, path results | Every mobile ground unit gets a NavMeshAgent (`World/Unit.cs:171-200`). Rules read its output back on about 36 lines in World and AI (`.velocity` 14, `.pathPending` 7, `.hasPath` 6, `.remainingDistance` 4, `.pathStatus` 3, `.steeringTarget` 2) and write into it (`GameWorld.Mech.cs:58`, the Mech's shove). `NavMesh.pathfindingIterationsPerFrame = 1000` (`GameWorld.cs:310`). | Yes: the first thing to part | Own movement, steering and path search in deterministic arithmetic | No |
| 2 | The step is the frame | `GameWorld.Update` (`GameWorld.cs:697-703`): `dt = Min(Time.deltaTime, 0.1)`, every timer runs on it; the AI and both Mech brains tick in the same step (`Game/GameBootstrap.cs:185-193`). | Removed in evaluations by the pin | A fixed step with interpolated views; new baselines | No |
| 3 | NavMesh changes in a match | Async rebuild (`GameWorld.cs:920`), carving obstacles applied by Unity over later frames (`Unit.cs:211-217`, `GameWorld.Hulks.cs:67-72`), islands settled by frame count and `Time.time` (`World/NavIslands.cs:101, 198, 203, 216-217`). | In-step rebuild builds the same mesh; carving timing untested | Own obstacle handling | No |
| 4 | The AI's influence field on the GPU | Async readback, landing one or two frames later (`AI/InfluenceComputeBackend.cs:100-121`); created for side 1 (`GameBootstrap.cs:163`). | An input, not what parts the games; a CPU path exists | CPU only | No |
| 5 | Seeds from the clock | Match seed (`GameBootstrap.cs:37-42`), map seed (`World/MapGen/MapRuntime.cs:42-58`, the only `UnityEngine.Random` in World, AI, Sim and Core), the officer draw (`AI/AIMemory.cs:75`). | - | Sent by the host | **Yes: any model sends them** |
| 6 | The AI memory file | Read from the machine's save folder (`AIMemory.cs:50-67`); it steers the Commander. | Evaluations run with memory off | Off, or sent | The host's file: a rule to decide |
| 7 | Float arithmetic | About 500 calls to trig, sqrt, pow, exp and vector length in World (without MapGen) and AI (`Mathf\.(Sin\|Cos\|Tan\|Atan2\|Atan\|Asin\|Acos)\(` 124, `Mathf\.(Pow\|Exp\|Log\|Log10)\(` 28, `Mathf\.Sqrt\(` 20, `\.normalized\|\.magnitude\|Vector[23]\.(Distance\|Angle)\(\|\.Normalize\(` 330), plus every plain float operation, compiled by Mono for ARM64 and for x64. Unity promises the same float results across platforms only for Burst-compiled code. | No: there is no Windows build | Fixed point across about 31,000 lines | No |
| 8 | Terrain height | `Terrain.SampleHeight` (`World/MapInfo.cs:31`), native code. | No | An own height sampler | No |
| 9 | Collections keyed by objects | `foreach` over a dictionary of units that issues orders (`AI/Commander.cs:1184`): the order follows hash codes. | No | Ordered collections | No |
| 10 | Unstable sorts with ties | Seven sites listed by the scout (for example `GameWorld.Mech.cs:384`, `Commander.cs:493`). The same runtime sorts the same input the same way. | No | Low risk | No |
| 11 | Rules that live in the view | Animals are simulated in `View/Fauna.cs` and join the match through `GameWorld.Enlist` (`Fauna.cs:686-694`, `World/GameWorld.Cheat.cs:127`). | No | Moved into World | Host only; the animals are replicated |
| 12 | Orders land in mid-frame | `View/PlayerController.Update` (`:116`) calls `world.Cmd*` at 22 places. | - | Orders scheduled for a named step | No: the host applies them on arrival |
| 13 | The map built from a seed on each machine | Own noise and row-parallel loops (`MapGen/MapGenerator.cs:143, 217, 285, 425, 462, 562, 616`), then Unity's NavMesh bake, then placement that asks the NavMesh and `SampleHeight` (`MapGenerator.cs:950, 1088, 1163`). | Repeats on one machine (seed 1000 is the benchmark map); never compared between macOS and Windows | A digest check | **Yes: any model, see 5.2** |

Already deterministic: the generator `Rng` (xorshift64*, `Core/SFMath.cs:53`; 51 seeded streams
in World and AI by `new Rng\(`); the wind as the rules read it (`World/Vegetation.cs` asks
`Wind.At(world.time)`; only effects ask with `Time.time`); night, drawn from the map seed's own
stream (`World/GameWorld.Night.cs`); and there is no physics call in World, AI or Sim (the
scout's sweep).

### 3.3 What lockstep would cost and give

It would give tiny traffic (orders only, under 1 kB/s), replays for nothing and no advantage for a
host. It would cost:

- rows 1, 2, 3, 7 and 8 of the table: own navigation and steering, a fixed step, fixed-point
  arithmetic through World and AI. This goes against the project's rule that navigation uses
  Unity's tools.
- the secrecy of the fog. Every lockstep client holds the whole match. In a public repository a
  client that draws it all is an afternoon's work, and `Sees` would protect the AI's fairness
  only.
- one slow machine slows everyone, and one differing bit ends the match.
- a proof that can only come last: a long match in step between a Mac and a Windows PC.

Estimate: 30 to 50 sessions or more, then new balance, new evaluations and new fps baselines,
with the outcome open until the end. Not recommended.

## 4. The models

| Model | What it is | With today's simulation | Fog secret from players | Verdict |
|---|---|---|---|---|
| M1 Lockstep | All machines simulate; only orders travel | No (section 3) | No | Rejected |
| **M2 The host decides** | One player's game is the match; the others are views fed by it ("listen server") | **Yes, unchanged** | Yes, from the clients; the host's machine holds everything | **Recommended** |
| M2b The same with a headless host | The host is a process without a window, run by a player or rented | Yes, once the player runs without graphics (today `-nographics` throws about 54,000 times a Quick evaluation; `-batchmode` works) | Yes, from every player | Later option: three to five sessions on top of M2, and someone pays for a machine. Unity's own hosting ended on 2026-03-31. |
| M3 Lockstep with corrections | M1 plus state sent to repair drift | The crowd parts within seconds, so the corrections never stop: it becomes M2 with M1's cost | No | Rejected |
| M4 Each player simulates their own units | "Distributed authority" | The rules resolve fights, morale and fire in one `GameWorld` over all units at once; ownership would cut through every system, and each client would decide its own units' fate | No | Rejected |
| M5 Streaming the picture | The host renders every player's view | An RTS needs a camera a player; three more views do not fit an 8 GB Mac | - | Rejected |

A neighbour that needs no network: the same map seed and the same enemy officer handed to two
players, their records compared. It is not multiplayer and is only named here.

## 5. The recommended model in detail

The host runs today's game. A client runs the same build in a replica mode: it builds the map
from the seed, shows `Unit` objects that are filled from the host's messages, and runs no rules,
no NavMeshAgents and no AI. Fog, sight and every fight are decided on the host.

### 5.1 Client to host

Orders: the 23 public `Cmd*` methods, which the mouse and the AI already share
(`GameWorld.cs:1628-1884`, `GameWorld.Mech.cs:496-567`, `GameWorld.Roster.cs:184, 202`,
`GameWorld.Wounds.cs:170`, `GameWorld.Guild.cs:167`). An order is an opcode, unit ids, a target
(a position or an id) and flags: 10 to 60 bytes, a few a second, under 0.3 kB/s a player
(estimate). Sent reliably and in order. Besides them: surrender, a pause request, ready.

**No `Cmd*` checks who gives the order today.** `CmdMove` filters on `Unit.Live`, `IsMobile` and
`Obeys`; `CmdTrain` charges `building.team`. The filter for "mine" is the caller's
(`View/PlayerController.cs:445`, `Mine`). The host must check every order from the wire: the
side owns each unit, the unit lives, every enum and position is in range, and the rate is sane.
`BugTrials.Fuzz` (`Assets/StarForge/Editor/BugTrials.cs:289`) throws random orders at the rules
for robustness; by the scout's reading it covers 16 of the 23 and asserts nothing about
ownership.

### 5.2 Host to client

Each client gets its own stream, cut down to what its side may know. The predicate exists:
`GameWorld.Sees(team, unit)` (`World/GameWorld.Tactical.cs:65-70`) and `Visible(team, pos)`
(`GameWorld.cs:1290`). It is the AI's no-cheating rule and becomes the network filter.

| What | Content | When | Size (estimate) | With four sides |
|---|---|---|---|---|
| Setup | Build version and a digest of the rules data, map seed, match seed, the sides (team, human or AI, wing), rule switches | Once, reliable | Under 1 kB | Four rows of sides (A1, A8) |
| Map | Built locally from the seed, then a digest of heights, plants and ore is compared with the host's. If it differs (row 13 of 3.2), the host sends its map data. | Once | Nothing, or 0.5 to 1 MB (a 513 x 513 height grid, `MapGen/MapGenerator.cs:32`, plus plants and ore) | A bigger map sends more (A5) |
| Units | At first sight: id, type, side. Then position (two 16-bit numbers: 4 mm steps on today's 256 m map), yaw, turret yaw, hp, order and posture flags, load, rank, build progress; queues and research to the owner | 10 Hz, changed fields only, unreliable with acknowledgement | 9 to 12 B a moving unit a snapshot; idle units and structures cost nothing between changes | Own and allied units in full, enemies while `Sees` holds (A2) |
| Out of sight | A structure stays as last seen (the view keeps `everSeenByPlayer` today), a mobile unit goes | On change | A few bytes | Per side |
| Mech | Design, each gun's part, mount, yaw and firing state, shield, drop timer, repairs | 10 Hz, changed | 20 to 40 B in a fight | One a side: up to four |
| Events | The 33 `GameEventKind`s (`GameWorld.cs:65-111`), ids in place of object references; fields in `GameEvent` (`:116`) | As raised; only what the side may see or is addressed to | 8 to 20 B each; `Fire` and `Impact` are the bulk | Notices and speech addressed by side (A7) |
| Projectiles | A launch record (kind, from, to, speed, the missile's curve), flown locally, ended by `Impact` | At launch | About 14 B | Same |
| Side | Ore, supply, upgrades, build plans (`BuildPlan` carries an id, `GameWorld.Guild.cs:19`), squads, alerts | 2 to 5 Hz, changed | Small | An ally's, where 32 shares it |
| Fog | The `vis` and `explored` grids: 64 x 64 cells of 4 m (`GameWorld.cs:187`), 512 B each when bit-packed; the host recomputes every 0.12 s (`GameWorld.cs:763`) | On change, run-length deltas | Under 0.5 kB/s | One a side or one a team (A2); a bigger map grows it (A5) |
| World | Match time, ore left, plants felled, burning or crushed (events exist), grass fire cells (3 m cells, `Vegetation.cs:161`), craters, hulks, smoke, cover walls, rubble, night and truce | On change | Small, in bursts during fires | Same |
| End | The winning team, results a side | Once | - | By alliance (A9) |

A client cannot compute its own fog cheaply: it would need the enemy's structures, the plants'
state and the smoke. So the grid is sent.

Rounds are decided when fired, so a `Fire` event can carry the end point. A missile's path cannot
be rebuilt from `Fire` alone (the scout's reading), hence the launch record.

The client shows the world about 100 to 150 ms behind the host (two snapshots, interpolated). An
order shows its effect after one round trip plus a step, some 80 to 250 ms on a home connection.
That is ordinary for an RTS. Selection, order markers and acknowledgements play at once.

### 5.3 Sizes and money

| | 1 v 1 today | 2 v 2, typical (A5) | Four sides, worst case |
|---|---|---|---|
| Units alive at the peak | 60 to 165, median 143 | about 300 | 800 mobile, plus structures |
| Moving and in a client's sight | about 50 | about 100 | 800 |
| Unit traffic to one client, 10 Hz, 11 B a unit | 5.5 kB/s | 11 kB/s | 88 kB/s |
| Host's upload to all clients | 5.5 kB/s | 33 kB/s (0.26 Mbit/s) | 264 kB/s (2.1 Mbit/s) |
| A 30-minute match through a relay | about 13 MB | about 69 MB | about 485 MB |
| The relay's free traffic for that match | 4.5 MB | 8.9 MB | 8.9 MB |
| Paid at $0.09 a GiB (US and EU) | under $0.001 | about $0.005 | about $0.04 |

Where the numbers come from:

- Today's peaks: 59 benchmark reports stored on the development Mac (`Builds/bench_ab/*.txt`, not
  in the repository; seed 1000, AI against AI). "Peak entities" is `world.units.Count`
  (`Game/BenchmarkRunner.cs:329`), so structures and the neutral ore outcrops are in it. At most
  21 projectiles were alive at once. The simulation step took 0.8 to 7.3 ms at p99.
- The worst case is four sides at `MaxSupply` 200 (`GameWorld.cs:188`) with units of one supply
  (five unit types cost 1, nine cost 2: `supplyCost` in `Assets/StarForge/Data/Units/*.asset`).
- "Moving and in sight" is a guess at a third of the units. The 11 B is the middle of the 9 to
  12 B above. Match totals add 1.5 kB/s a client for events, fog and side state and 0.3 kB/s of
  orders. **The first spike replaces all of these with measurements.**
- The relay: 3 GiB of traffic are free for each average monthly CCU, and one CCU is 43,200
  connectivity minutes (Unity's support article on relay pricing, updated 2026-09-24). That is
  74.6 kB a player-minute, or 1.24 kB/s a connected player. The article says the allowance
  shrinks with the CCU: a small game gets a small allowance, not the 150 GiB of the price list.
  Counted is what the relay sends on to players.
- Over a free limit without a payment method, all access to Unity's services is blocked, and
  after 30 days they are disabled for the project (Unity's pricing and billing page). That page
  names no spending cap.

Read together: a relayed match costs well under a cent, but only with a payment method on the
Unity project, and the bill has no stated ceiling. The project id is in every build and in this
public repository (`cloudProjectId` in `ProjectSettings/ProjectSettings.asset`; the services
are off today, `cloudEnabled: 0`), so with the relay in use anyone could build a client that
spends the project's traffic. A direct connection has no such cost.

### 5.4 What stays secret

A client's memory holds what its side sees and no more, so a changed client cannot lift the fog.
The map itself is no secret: terrain, ore and the start positions follow from the seed.
The host's machine holds everything: a host with a changed build can see all and decide all, and
the host plays with no delay. Among friends, and in co-op against the AI, that is acceptable. For
strangers it is not, and M2b is the answer there.

That makes **co-op against the AI the natural first mode**: both humans are on one team, nothing
has to be hidden between them, and a host's advantage hurts nobody.

### 5.5 Points for the design session

- A player drops out: the side goes to an AI Commander (one runs for side 0 in spectate and
  league runs today, `GameBootstrap.cs:169-172`), to the ally, or stands still.
- The host leaves: the match ends in the first version. Carrying a match to another host needs
  the whole state serialised, which is the work of a save game.
- Pause and speed (section 9).
- Whether allies see each other's ore and queues, and whether a fallen side watches on.
- The Mech's lines as line ids, not text, where a table exists.
- A stored message stream replays the match exactly as that side saw it: a replay as a
  by-product.
- A host behind another window. The Game notes record a player behind another app at about 30
  frames a second with one frame of 46 s, and say a long frame after time in the background is
  likely the clock catching up. For a host that stalls everyone. To measure;
  `runInBackground` is already on.

## 6. What would have to be rebuilt

Nothing in the rules. Around them:

| # | Piece | Today | Change |
|---|---|---|---|
| 1 | A local side | The human is side 0 by literal. `PlayerController.team` (`View/PlayerController.cs:45`) is never assigned; `player\.team` is read 18 times in View and 26 in `Assets/StarForge/UI/`, 32 of them as `player != null ? player.team : 0`. `visibleToPlayer` and `everSeenByPlayer` are computed for side 0 (`GameWorld.Tactical.cs:773, 1387-1388`). "Say why" (`GameWorld.SayWhy.cs:26`), the Mech's journal (`AI/MechSpeech.cs:983, 1455`) and the Mech's doctrine (`AI/MechBrain.cs:120`, `PlayersSide = t == 0`) test for 0. `Surrender` sets `winner = 1` (`GameBootstrap.cs:208-211`). | One accessor for the local side, used everywhere. 32 may do it (A3). |
| 2 | N sides | `factions` has two entries (`GameWorld.cs:220`), fog two grids, `spotted0`/`spotted1` (`World/Unit.Tactical.cs:13-14, 50`), `MechBrains[2]` (`GameBootstrap.cs:68`), `EvalOverrides.Sides[2]`; `1 - [A-Za-z_.\[\]]*[tT]eam\b` matches 14 lines in World, 18 in AI, 1 in UI; `team (==\|!=) 0\b` 15 in World, 3 in AI, 6 in View; the neutral side is "team above 1" (`Sees`). | 32's work (A1, A2). |
| 3 | An order sink | 22 direct `world.Cmd*` calls in `PlayerController`; pause, speed, surrender and restart called from the HUD and menu | One interface: straight to the world for a host or a single player, onto the wire for a client. Checks on the host (5.1). |
| 4 | A replica world | `Unit` is a `MonoBehaviour` (`Unit.cs:13`) with about 175 field lines over 11 files; `UnitView`, `SoldierRigView`, `MechView`, the HUD and the minimap read some 60 members directly, among them `agent.velocity` | Clients create the same `Unit` without an agent and without ticking, filled from messages, so the view stays as it is. The risk: view code that calls into rules. |
| 5 | Serialisation | None. Saves are JSON of other things; there is no order log. | A hand-written bit packer with a version for units, events, side state, fog and world records. No reflection, to stay IL2CPP-safe. |
| 6 | The client's picture | Transforms follow the agent each frame | Interpolation between snapshots; animation from replicated flags |
| 7 | Setup as data | `MatchSettings` statics (`GameBootstrap.cs:18-35`); `StartMatch()` takes no arguments (`:117`) | One object the host fills and sends (A8) |
| 8 | Lobby and connection | The menu is one UI Toolkit overlay in the one scene | Host, join, sides and wings, ready, start, errors (section 8) |
| 9 | Multiplayer rules | Section 9 | One rule object |
| 10 | The end of a match | `EndMatch` (`GameBootstrap.cs:198-202`) hands the result to the AI's memory unless the match was watched or cheated; the record and the Season follow | Behind setup flags; results by team |
| 11 | A test rig | Evaluations and the trace, for one process | Two players on this Mac over loopback (`forceSingleInstance: 0`): an AI-against-AI host and a replica, the replica's sums compared with the host's filtered state, bytes counted, delay and loss added |
| 12 | Documents | `SECURITY.md` says the game has "no network code of its own" | `SECURITY.md`, the privacy check (backlog 44), `THIRD-PARTY.md`, the README |

Sizes for scale: World 21,683 lines in 55 files, AI 9,374 in 20, View 16,505 in 40, Game 4,123
in 12.

## 7. Networking options, licences, Mono on macOS and Windows

The project has none of these packages today. `Packages/manifest.json` holds AI Navigation, the
Input System, the pipeline package, URP, the test framework and engine modules: no Burst, no
Collections, no transport, no services.

Unity's own:

| Option | Read | Licence | Fits | Mono, macOS and Windows |
|---|---|---|---|---|
| Unity Transport (`com.unity.transport`) | 2.6 manual; registry latest 2.7.5, for Unity 2022.3 and later | Unity Companion License | Yes, as the wire under an own protocol: UDP, reliable and unreliable pipelines, fragmentation. Unity's relay is used through it (the page saying so could not be loaded: unconfirmed). | Brings Burst 1.8, Collections and Mathematics. Burst compiles for Mono players, and its manual says it cross-compiles between the desktop platforms by default. Not tried here. |
| Netcode for GameObjects 2.x | 2.14.0, for Unity 6000.0 and later | Unity Companion License (1.x was MIT) | Poor. It replicates GameObjects that carry network components. This game's state is one `GameWorld` and plain fields, and what a side may see is decided by `Sees`. Used for its custom messages alone, it adds little to the transport. | As the transport, plus Mono.Cecil at build time |
| Netcode for GameObjects 3.x | 3.2.1 (2026-11-05) | Unity Companion License | No: it needs Unity 6000.7 (the project is on 6000.6.12f1) and depends on Netcode for Entities | - |
| Netcode for Entities | - | Unity Companion License | No: the game is not in ECS | - |
| Multiplayer Services SDK (`com.unity.services.multiplayer`) | 2.5.1, for Unity 6000.0 and later | **Not verified**: the registry entry read showed no licence. Check before adding. | Sessions with a join code, a list or quick join, relayed or direct; anonymous sign-in is enough; a custom network handler can take the place of Netcode (what it is handed was not stated). Needs a Unity cloud project. | Managed code; brings Authentication, Core, QoS, Wire, Deployment and Newtonsoft JSON |
| Unity's server hosting (Multiplay) | - | - | Gone from Unity since 2026-03-31; another company runs its successor | - |

The Unity Companion License (version 1.4) allows use, change and distribution of a package for
making and distributing applications under a valid Unity licence, and not for a competing
product. The packages would be referenced by version in the manifest and not committed, on the
footing `THIRD-PARTY.md` already gives URP and the rest under "Unity". Each new package gets a
line there; `Tools/check_licences.py` looks at files under `Assets/`, not at packages.

Others:

| Option | Licence, read from | Verdict |
|---|---|---|
| LiteNetLib | MIT (its licence file) | Usable. One managed library: reliable UDP, a NAT punch helper that needs an own meeting server, no relay. The wire to take if Unity's packages are not wanted. |
| Mirror | MIT (its licence file) | Usable by licence. The same object model as Netcode for GameObjects, the same poor fit. |
| PurrNet | MIT (its licence file) | As Mirror |
| FishNet | Its own licence: no express right to pass the source on, and a paid tier | Doubtful under rule 4 of "Licences are not optional": left out |
| Netick | No licence file found | Unusable |
| Photon Fusion, Quantum | Proprietary; a free plan of 100 concurrent players for one app | No. A closed SDK in a public repository, and Quantum, the deterministic one, means rewriting the simulation in its engine. |
| Steamworks.NET with Steam's relay and lobbies | Wrapper MIT; Steamworks SDK terms not verified | Only for a Steam release: players must own the game on Steam. The backlog plans an itch.io page (45). Its relay and lobbies carry no traffic bill, so for a Steam release it would be the first choice. |
| Epic Online Services | The Unity plugin's repository shows MIT; SDK terms not verified | A free relay not tied to a store. The one to read next if Unity's relay is turned down. |

## 8. Lobbies

| Step | What the players do | Needs | Cost |
|---|---|---|---|
| L0 Direct | The host shows an address and a port; the guest types them | A forwarded port, IPv6, one network, or a VPN the players set up themselves. Players see each other's addresses. | None. No service, no account. |
| L1 Join code | The host reads out a short code | Unity's sessions with a relayed connection and an anonymous sign-in; the cloud project; a payment method (5.3) | Well under a cent a match, with no stated ceiling |
| L2 List and quick join | Pick a match from a list | L1 | As L1. No free text: a lobby is named by wing, map seed and mode, a player by a call sign from the game's own list, so nothing needs moderating. |
| L3 Matching by skill | - | Ratings, many players | Out of scope |

A lobby carries: the sides and who sits on each (human, AI, closed), teams (A1), wings (A12), the
map seed and size, the AI's difficulty, the Mech's fitting once backlog 9 exists, the rule
switches, each player's build version and rules digest, ready marks and the host's start.

No chat. `SECURITY.md` promises none, and pings and fixed lines in the lore's voice do the work.

Privacy: an anonymous sign-in stores an id on the machine; the relay sees addresses (L1), or the
other players do (L0). Backlog 44 has to cover that before a release.

## 9. The cheat off, and the other single-player switches

The author's rule (2026-12-08): the cheat does nothing in a Season, a campaign or multiplayer.

| Thing | Today | In multiplayer |
|---|---|---|
| The cheat key | `View/PlayerController.cs:235`: `Ctrl`/`Cmd`+`Shift`+`M` calls `world.Cheat(team)` unless spectating or in a Season; a win with it is taken away (`World/GameWorld.Cheat.cs:61`, `Cheat`, which sets `cheated`) | **It never crosses the wire**: the wire carries the 23 orders and nothing else, so a changed client has nothing to send. On the host the key is dead by the same gate as the Season's. The gate belongs inside `GameWorld.Cheat` and `CheatOre` too, not only at the key. |
| One gate | `!MatchSettings.spectate && !Season.InMatch`, in the key handler | One rule object (the `MatchRules` that backlog 11 and campaign phase 1 plan) with `CheatAllowed`, false in a Season, a campaign and multiplayer |
| Lifting the fog | The whole match is in the process | Clients are sent only their side's sight (5.4) |
| The AI inspector | `-sfdebug`, `MatchSettings.debugAI` | Off when hosting or joining: in co-op it shows the enemy's mind |
| Speed and pause | `SetSpeed` sets `Time.timeScale` from 0.5 to 3 (`GameBootstrap.cs:78-82`); pause is free | No speed change. Pause by request, limited, or none. |
| Restart and rematch | A scene reload from the menu | The host's, with everyone's ready |
| Flags that change rules | `-sfseed`, `-sfnight`, `-sfnofauna`, `-sfoldrubble`, `-sffeedbackoff` | The host's values travel in the setup. The test flags (`-sfbench`, `-sfeval`, `-sfleague`, `-sfside0/1`, `-sfdoctrine0/1`) refuse to host or join. |
| A/B statics | About 50 static switches (`Legacy*`, `Hold*`, `*Off`) | At their defaults on a host; in the digest |
| Different data | `Data/Units/*.asset` values are in the build | Only the host's count. A client with other values would draw wrong bars, so the digest refuses it. |
| The AI's memory, the service record, the Season | Written at the end of a match | A multiplayer match never writes the Season. Memory and record: the author's decision; the default is no. |
| Night and the sanctuary | Only in a "real match" (`NightRules.RealMatch`, `GameWorld.Night.cs:120`) | Decide whether a multiplayer match is one; it travels in the setup |
| Sealed saves | HMAC, with the key in the public source | No part of multiplayer's trust |

What no switch closes: a host with a changed build (5.4).

## 10. Cost in sessions

A session is one working session of this project's usual kind: one stage designed or built, tested
by its named check, reviewed and committed.

| Stage | Sessions | Depends on |
|---|---|---|
| Design: protocol, replica mode, rules; ends in a card | 1 | The second audit |
| Spike: two players on this Mac over loopback, ten unit fields and `Fire`, bytes and host cost measured; go or no-go | 1 to 2 | - |
| A local side and per-side view state | 1 to 3, or 0 if 32 did it | A3 |
| Order sink, wire format for the 23 orders, host checks, a fuzz trial | 2 | - |
| Units: replication, interpolation, replica mode | 3 to 4 | The spike |
| Events, projectiles, side and HUD state, fog, plans, squads, Mech speech | 2 to 3 | A7 |
| World: plants, fire, craters, hulks, smoke, ore, rubble, night | 2 to 3 | - |
| Setup as data, map digest, handshake, the end of a match, drop-outs | 1 to 2 | A8, A9 |
| Lobby and direct connection; then join codes | 2 to 3 | The author's word on the relay |
| Multiplayer rules, `SECURITY.md`, privacy, the register | 1 | Backlog 44 |
| Test rig, long runs, delay and loss, trimming traffic, a Mac against a Windows PC | 2 to 3 | Backlog 40 |
| **Total** | **18 to 27** (17 to 24 with A3) | |

On top: the author's own play on two machines, which no agent can do for him. A headless host
(M2b): three to five more. A Mech mode online: little, once backlog 9 exists (a fitting a side in
the setup). If 32 leaves the sides as a pair: three to five more before any of it (A1).

Lockstep, for comparison: 30 to 50 or more, then the balance, evaluations and baselines again.

## 11. Recommendation

1. **Keep 33 parked until 32 is built; do the second audit then.** That is the author's standing
   decision, and nothing found here argues against it. Several rows of the cost table depend on
   what 32 does.
2. **Hand section 13.3 to 32's author now.** Each point is cheap while that code is open and
   dear afterwards.
3. **When it is planned: M2.** The host decides, clients are replicas, the protocol is our own
   and small, the transport sits behind an interface. Unity Transport if join codes through
   Unity's relay are wanted, LiteNetLib if not.
4. **Friends first.** Co-op against the AI, then 2 v 2 and 1 v 1, by direct connection. Join
   codes are a separate, later decision that needs the author's word on a payment method. No
   ranked play, no chat, no free text.
5. **Start with the spike.** One or two sessions settle the three numbers this note could only
   estimate: bytes a second, the host's cost on the MacBook Neo, and whether the view runs on
   replica units unchanged.
6. **Not lockstep.**

What would change it: a four-side match the Neo cannot host at 35 fps (then a stronger host or
M2b); relay terms the author will not accept (then direct only, or Steam's relay with a Steam
release); a 32 without a local side and with sides as a pair (then more sessions, the same
model).

## 12. Assumptions about 32

| # | Assumed | Today | If 32 turns out differently |
|---|---|---|---|
| A1 | Sides are data: two to four of them, each with a team as a setting; "hostile" and "allied" are predicates, never `1 - team`; the neutral side has its own marker | Two factions, `1 - team` on 33 lines, neutral is "team above 1" (section 6, row 2) | Fixed pairs only: the model holds; three-way and free-for-all modes fall away and the lobby gets simpler. Sides still a pair in the code: three to five sessions before multiplayer starts. |
| A2 | Fog and sight are kept a side, and allies share sight through one predicate | Two grids, `spotted0`/`spotted1`, `Sees(team, unit)` | No shared sight: each client gets its own side's only, less to send. One grid a team: the filter is by team, fewer bytes. The verdict holds either way. |
| A3 | The view asks one accessor for the local side | The literal 0 (section 6, row 1) | 32 can ship with the human at side 0 and AI allies. Then multiplayer does it first: one to three sessions. |
| A4 | Several AI Commanders run in one process, each with its own perception, budget, memory slot and field | One Commander for side 1 with the GPU field; one for side 0 on the CPU in spectate and league runs (`GameBootstrap.cs:163-172`) | One Commander for both allied sides: nothing changes but the host's load. Still two at most: no co-op against two AIs. |
| A5 | A four-side match has about twice today's units at the peak, capped by `MaxSupply` 200 a side, on a bigger map with 4 m fog cells | 60 to 165 units, a 256 m map, a 64 x 64 grid | More units: traffic and host load grow in step (far units at 5 Hz, or a higher bill). A 512 m map: 16-bit positions still resolve 8 mm; the fog grid quadruples. |
| A6 | The MacBook Neo holds the author's 35 fps in a four-side match played alone | Step p99 0.8 to 7.3 ms; the AIs and Mech brains under 6 ms at p99 (`docs/performance.md`) | If not, it cannot host: a stronger host or M2b, and 32's own performance work comes first. |
| A7 | One Mech Bay and one Mech a side; speech, advice, "say why" and refusals are addressed to a side | Side 0 only (section 6, row 1) | Speech still for side 0: other clients hear nothing until it is routed. One session, and lines for each wing. |
| A8 | The setup is one data object that `StartMatch` reads | Statics, no arguments | Statics stay: the lobby writes them on every machine. It works, is brittle, and costs a session. |
| A9 | Victory is by team; a fallen side with a living ally stays connected | `winner` is -1, 0, 1 or 2 for a draw; the check compares two sides (`GameWorld.cs:784-806`) | The match ends at the first fall: simpler, no "fallen but connected" state. |
| A10 | Unit ids stay unique for a match (`nextId++`, `GameWorld.cs:251`), and whatever the view follows over time has an id | Units and plans have ids; hulks, squads and plants go by index | Ids reused or reordered: the stream needs a generation number. |
| A11 | 32 puts no new rule in the view, and no rule reads the camera, the quality level or the frame rate | One known leak: Fauna (3.2, row 11) | Each leak becomes a special case that runs on the host only and is replicated. |
| A12 | Each side's wing and colours are data; models exist for more than two sides | `UnitDef.Prefab(team)` clamps to the prefab list (`Sim/UnitDef.cs:103`); 42 prefabs each for `_P0` and `_P1` | Two palettes only: allies look alike. A matter of reading the screen, not of feasibility. |
| A13 | Fps and evaluation baselines are taken again after 32 | Every number here is a 1 v 1 number | The second audit has nothing to compare with until they are. |
| A14 | 32 keeps NavMeshAgent and Unity's crowd | Section 3 | An own deterministic movement in 32 (unlikely, and against the project's rule): lockstep's biggest blocker falls, and section 3 is judged again on rows 2, 7 and 8. |
| A15 | The headless evaluation, the trace and the sums work with N sides | `Tools/player_eval.py`, two sides | Without them the second audit's numbers need a hand-played match, and M2b gets dearer. |
| A16 | Every new player action in 32 (ore to an ally, a ping, a petition to an ally's Mech, mending at an ally's bay) is a public `Cmd*` that names the acting side | 23 orders, none checking ownership (5.1) | Actions outside `Cmd*`: each is one more message to find later. |

## 13. For the second audit (after 32)

### 13.1 Re-check

- Every `file:line` here, and the counts in sections 3.2 and 6 with their patterns.
- A1 to A16 against the code: mark each held or not, and redo section 10.
- Package versions, the Unity version (Netcode for GameObjects 3 needs 6000.7), prices, the
  relay's free traffic rule and whether a spending cap exists.
- The licences left unverified: the Multiplayer Services SDK, Epic's SDK, the Steamworks SDK.
- What a custom network handler is given by Unity's sessions, and whether the relay can be used
  without Unity Transport.
- The author's plans for stores (Steam or itch.io): they decide the relay.

### 13.2 What only a built 32 can answer

- Peak units, projectiles and events a second in a four-side match (the benchmark report has the
  first two; events are not counted today).
- The host's cost on the Neo with four sides and two or three Commanders.
- Whether a four-side trace still parts at the crowd (expected), and how soon.
- How many literal side-0 reads are left in the view and the UI.
- Whether sight is shared, and whether fog is kept a side or a team.
- The map's size and the fog grid's.
- Which player actions 32 added.
- With backlog 40: whether a Mac and a Windows build make the same map from one seed, and
  whether Burst cross-compiles for the Windows player from this Mac.

### 13.3 Advice for 32

What 32's author should keep in mind so that multiplayer stays possible:

1. **Keep all match state in `GameWorld`** and the objects it owns. The view holds nothing the
   rules read. Effects leave the world only as `GameEvent`s that carry ids and positions.
2. **One accessor for the local side.** No literal 0 in new view or UI code.
3. **Sides as data.** `Hostile(a, b)` and `Allied(a, b)`, never `1 - team`. Arrays sized by the
   number of sides (factions, fog, spotted times, Mech brains, evaluation overrides). A marker of
   its own for the neutral side.
4. **Every player action is a public `Cmd*`** that takes the acting side and checks inside that
   the side owns what it orders. That includes whatever allies can do to each other.
5. **One sight predicate a side**, allied sight included. It is the AI's fairness rule and the
   network's filter at once.
6. **Random draws only from a seeded `Rng` stream named for its purpose.** No
   `UnityEngine.Random`, wall clock, `Time.time` or frame count in a rule. This is for repeatable
   evaluations too, not for lockstep.
7. **The match setup as one object** that `StartMatch` reads: sides, teams, human or AI, wings,
   difficulty, seeds, map size, rule switches.
8. **Speech, notices, "say why" and refusals are addressed to a side**, not to "the player".
9. **A stable id for anything the view follows over time.**
10. **No rules in the view.** Do not add to the Fauna leak; if 32 touches it, move the enlisting
    into World.
11. **The end of a match by team**, with its side effects (AI memory, service record, Season)
    behind setup flags.
12. **One gate for the cheat**, shared with the Season and the campaign (the `MatchRules` of
    backlog 11), and checked inside `GameWorld.Cheat` as well as at the key.
13. **Rules run on `dt` alone.** Pause and speed stay outside them.
14. **Keep the headless evaluation, the trace and the sums working with four sides**, and add the
    events a second to the benchmark report.

## 14. What this audit did not do

- It ran nothing: no Editor, no player, no network code, no second machine, no Windows.
- It measured nothing new. The byte sizes are estimates. The peaks are from stored 1 v 1 reports.
- The scout's lists were spot-checked, not re-read in full. Taken on its word: the seven unstable
  sorts, the members the views read, which records carry ids, the caps on hulks, smoke and cover
  walls, the coverage of `BugTrials.Fuzz`.
- Not verified: the licences named so in section 7, the relay's use through Unity Transport,
  what a custom network handler receives, whether Unity's services have a spending cap.
- It designed no protocol. Section 5 says what must travel, not how it is packed.

## 15. Sources (read 2026-12-09)

- This repository: `docs/measurements.md` ("Game: The eval step pin and the headless player");
  `docs/performance.md`; `Assets/StarForge/Scripts/Game/CLAUDE.md`; `docs/backlog.md` items 9,
  11, 32, 33, 40, 44, 45; `SECURITY.md`; `THIRD-PARTY.md`.
- Unity prices and billing: <https://unity.com/products/gaming-services/pricing>;
  <https://support.unity.com/hc/en-us/articles/4410136449812-How-is-the-Relay-Service-Priced>
  (updated 2026-09-24); <https://docs.unity.com/en-us/services/pricing-and-billing>;
  <https://docs.unity.com/ugs/en-us/manual/relay/manual/limitations>.
- The end of Unity's hosting: <https://status.unity.com/info_notices>;
  <https://discussions.unity.com/t/end-of-services/1698428>.
- Packages: <https://packages.unity.com/com.unity.netcode.gameobjects>;
  <https://packages.unity.com/com.unity.transport>;
  <https://packages.unity.com/com.unity.services.multiplayer>;
  <https://docs.unity3d.com/Packages/com.unity.transport@2.6/manual/index.html>; the Multiplayer
  Services SDK manual under <https://docs.unity.com/en-us/mps-sdk/> (`init-ugs`, `create-session`,
  `manage-session-network-connection`, `install-and-upgrade`).
- Licences: <https://unity.com/legal/licenses/unity-companion-license> (version 1.4);
  <https://raw.githubusercontent.com/Unity-Technologies/com.unity.netcode.gameobjects/develop-2.0.0/LICENSE.md>
  and the same file on `develop-3.x.x`;
  <https://raw.githubusercontent.com/RevenantX/LiteNetLib/master/LICENSE.txt>;
  <https://raw.githubusercontent.com/MirrorNetworking/Mirror/master/LICENSE>;
  <https://raw.githubusercontent.com/PurrNet/PurrNet/main/LICENSE>;
  <https://raw.githubusercontent.com/FirstGearGames/FishNet/main/LICENSE.md>;
  <https://github.com/NetickNetworking/NetickForUnity>;
  <https://raw.githubusercontent.com/rlabrecque/Steamworks.NET/master/LICENSE.txt>;
  <https://github.com/EOS-Contrib/eos_plugin_for_unity>.
- Burst and float results:
  <https://docs.unity3d.com/Packages/com.unity.burst@1.8/manual/building-projects.html>;
  <https://docs.unity.com/en-us/engine/6000.6/manual/programming-environment/script-compilation/burst/compilation/float-precision-determinism>.
- Steam's relay: <https://partner.steamgames.com/doc/features/multiplayer/steamdatagramrelay>.
  Photon's plans: <https://blog.photonengine.com/multiplayer-pricing-made-simple/>.
