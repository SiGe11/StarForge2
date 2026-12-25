# Playing Quenchstone

*Part of the [Quenchstone](../README.md) documentation. The world and its lore in the rules, the menus, the controls, every unit, and how a firefight is decided.*

## The world

The Empire of the Brightest Star has kept its own peace for seven centuries, ruled in the
star's name by two hands that may never become one: the Khan, who holds, and the Holy
Mother, who blesses. Long before it, the Makers worked **starfire**, a craft that gave made
things a purpose of their own; that fire went out in a single night a thousand years ago.
Now surveyors on the emptied farm-world of Vesper have found that its seams of teal ore all
run back toward one origin, and concluded that the **Starforge**, the first hearth, is
there. The Empire's army is kept in equal wings so that no captain commands all of it:
two at the founding, four since a cautious Khan split them. Blue would find the Starforge
and relight it; Red would seal it cold; Green would carry it to the seat-world for both hands
to decide; Yellow would give it back to the knightly orders. Blue and Red landed first and
the other two a season later, neither ruler has said a word, and four quarters of one army,
under one oath, are fighting over a thing no living person has seen.

You command a field for the wing you choose, against another (Blue against Red unless you pick
otherwise). The officer across it is served by a staff that
studied you in peacetime and amends its file on you after every engagement. And the knightly
orders in orbit, older than the Empire, owe each side that raises a gantry one knight and
one ancient core: the Mech.

The whole of it, with the rules for anything the game says or shows, is in
[docs/lore/starforge-lore.md](lore/starforge-lore.md); its Old Language, the tongue of its
liturgy, oaths and mottos, in [docs/lore/old-language.md](lore/old-language.md); the prompts
for its pictures and its intro clip are in [docs/lore/prompts.md](lore/prompts.md).

### Night maps and the Night of the Quenching

About one map in three is fought at night (the map's own draw, and only in matches deployed from the menu: benchmarks, evaluations and trials stay by day). The match opens at dusk; at vespers, the first star, a bell rings, the camps light their lamps one by one, behind glass in their wing's colour (the Foundries' lamps and the celebrants' hand-lamps stay bare flame), and a field celebrant in a white alb stands at each base. On about one night map in eight comes **the Night of the Quenching**: that night the lamps stand lit from the start; the lamps of both camps go out one by one, the Foundries' last, and **nobody fires until lauds**, four minutes later, when dawn comes up and the fighting resumes. After it the celebrants' hand-lamps stay out and they stay in black: by the lore a camp has no flame until the Kindling's is carried back (the works' own lights come back on with the daylight, as before). Soldiers keep moving and taking cover, and building and training go on; the opposing staff brings its army home for the night. Rules: `Scripts/World/GameWorld.Night.cs`; look: `Scripts/View/FXDirector.Night.cs`.

On about one night map in nine without a Quenching the Great Liturgy reaches its height mid-match: every lamp but the Foundries' goes out one by one and the light is passed out again from them, nearest first (the Taking of the Light; nothing else changes). By night each soldier's two field-net masts show a faint light. Deserters cut their leads first, so theirs are dark, and the field net reports contact lost.

By night the fighting lights the field: blasts and gunfire flash brighter and further and leave a glow, burning trees, buildings and wrecks light the ground round them (day is unchanged; `View/CLAUDE.md`, Lights by night).

The Mech's knight judges deserters with his order's repute leaning him (the Sable Oath almost always punishes, the Emberguard seldom does), and now and then the core's quiet line disagrees with the knight's call.

He also judges how freely his guns spend your soldiers, for friendly fire is on: rounds, bursts, flame and a falling aircraft hurt whoever they reach. A careful knight holds a gun while your men are in its line or by its target, and takes another target; a hard one fires anyway. His order's repute leans him (the Emberguard and the Iron Lantern spare your men most, the Sable Oath least), his own temper, pride and mood decide the rest, and so does what he is about: duelling the enemy Mech or holding his base he risks more, going in beside your army less. His cannon and laser never fire through one of yours. Once a match he tells you which kind of knight he is.

### The orders, the iron and a halved oath

The Field Manual has a page for the eight knightly orders, and the Chronicle tells the soldiers' lore (birth-stars, the Ninth Watch, Twins, the soldiers' words). **One soldier selected shows the names scratched inside their iron**: the wearer first, then those who wore it before. A fallen soldier's iron goes to the stores of whichever side had more soldiers within 15 m of the body, and that side's next recruit wears it; taken by the other wing it reads *painted-over*, and nobody reads out the names inside. It is told, not played: nothing in a match depends on it (`UI/IronLedger.cs`). **When both Mechs come from one order** the player's knight says so once and speaks soberly of the other's fall ("He was of my order: I carry his standard home"); the match itself is the same match (`AI/MechBrain.cs`). Checks: `LoreTrials.Iron`, `Orders`, `IronField`, `Halved` (`Editor/LoreTrials.cs`).

### The kept twin house and the ruined cloisters

About half the maps have the last twin house of Vesper standing between the lines, the one place on the field nobody fires on (matches deployed from the menu only: benchmarks, evaluations and trials never meet it). Its walled grounds have two courts, a gate to each, and the shared hall across the back. **Soldiers and Diggers may go in; tanks, Mechs, trucks and beasts cannot.** A unit inside can neither be fired on nor fire, and nothing crosses the grounds: no round, shell, grenade, flame or splash over or into them, and no gun holds a target across them. The sky above stays open: fire to and from aircraft passes over the walls, though it never reaches anyone inside. Nothing can be built on it or before its gates. **A side with nothing left outside, its last Digger hiding in a court, is turned out after 30 seconds**: its units are walked out of the gates, may not go back in that match, and once outside are fought like any (one still inside 30 seconds later no longer keeps its side alive). The house is placed when the match begins, on near-level ground clear of ore and scenery, with the trees and rocks under it cleared. A house that would cut a way between the bases or leave a court unreachable is taken away again, and what was cleared stands again.
Some maps also have one or two **ruined twin cloisters** among the farmhouse ruins: two roofless courts with a wall between them and the stub of the hall, built of the same broken walls and standing in place of a plain ruin.

## Menus

The title sits over the live battlefield, the camera drifting through slow shots of the
new map. The splash and the loading screen carry key art, and the opponent appears as a painted
dossier portrait of the officer in the iron for each of its three grades (on Operation setup, in
the field manual and in the after-action report: no cape for a Recruit, bronze trim for a Veteran,
gold for a Commander): pictures the author made for Quenchstone with an image model (Google Gemini;
see THIRD-PARTY.md). The built game opens on a ten-second clip of the key art set in motion (made
the same way; any key or click skips it). Arrows or WASD, Enter and Esc drive every page (Q and E or Tab switch tabs), and so
does the mouse.

- **Skirmish** opens *Operation setup*: the battlefield from above with both bases and the
  ore, the opponent (Recruit, Veteran, Commander, with its actions a minute and reaction
  time), **your wing** and **the facing wing** (Blue, Red, Green or Yellow, never the same twice;
  the same roster and iron for all four but one **company** of its own each, trained only by that wing (the four last rows of the unit table; none in a match with no wing choice), and each brings its **doctrine**: how its staff fights and
  how its captains ask the knight, named on the page while a wing row is chosen; the choice is kept), the
  starting game speed, whether each side may call down a **Mech** (one a side, or none: then nobody
  raises a Mech Bay, and an Ironclad is answered with a Mech-Hunter, massed fire or one's own), and
  **New map** for another battlefield.
  **Observe** is the same page for two AIs.
- **A Season**: nine engagements on one posting against the same officer, the same page in season
  mode. The opposing staff is a Recruit for the first three, a Veteran for the next three and a
  Commander for the last three, whatever the Skirmish setting; your wing and the facing wing are
  chosen before the first and kept. Before each engagement two **areas of operations** are offered
  (choose one and its map is surveyed onto the page, with whether it is fought by day, by night or on
  the Night of the Quenching, and whether showers are due): the third and sixth are night fields, the
  seventh the Night of the Quenching. The third defeat breaks the season; nine engagements fought end
  it, with a line in the after-action report and the seasons served on the Service record. A season
  is saved between engagements (one at a time, **Abandon** on its setup page), an engagement left
  unfinished (the main menu, quitting) counts as lost, Restart is not offered, and the cheat does not
  work in it. **Veterans go on with you**: up to four of your caped soldiers (rank 2 and above) who
  walk off a field, wounded and deserters aside, stand at your base at the next engagement at their
  rank, with their cape and the names in their iron, and the opposing staff fields as many of the same
  kind at the same ranks. Each engagement also counts on the Service record and in the opponent's
  memory like any other deployed match.
- **Campaign**, *Keep the Ninth*: one company on one seam. Ready so far: the prologue and the first
  four fields. The prologue, *Since the Lift*, is a short walk on foot (`W A S D`, the mouse, `E`;
  hold `Esc` to skip) and then the tutorial, which teaches by doing: a brief hint stands at the
  control each step needs and goes when the thing is done. At the first start the game offers it
  once. The **camp** has four places: the Annalist's table (the briefing, the seam chart, the
  wings, the difficulty, and what was intercepted from the facing staff), the mender's awning (the
  company roll, with the names in each iron, and the fallen), the wall (scenes seen before) and
  the gantry (the knight, and one gift to him). Each field has its own ground, its own aim, extras
  to do *if you can*, and its own list of what may be raised: some give you soldiers and no base.
  A won field can be fought again at any difficulty; the prologue can be left out. The cheat does
  nothing here, and the facing officer keeps a memory of you that belongs to this campaign alone.
- **Field manual**: every unit and structure from the game's own data (cost, what trains it,
  what it needs, hit points, damage a second, range, speed, sight), how the opponent thinks,
  the keys, the **Chronicle**: the world in twenty-three short entries, six of them with a
  painted plate (made like the key art), and **The Orders**: the eight knightly orders, each with
  its standard, its motto in the Old Language, its teaching and its repute.
- **Service record**: victories, defeats, win rate, time in command, the seasons served and the last eight
  engagements. Only matches started from Operation setup (and their rematches) count:
  never spectated ones, ones played with the cheat, or anything the benchmark, the
  evaluation or a trial runs.
- **Settings**, saved as they change, on five tabs. *Gameplay*: edge panning, camera pan
  and turn speed, starting game speed, the frame-rate readout. *Display*: full screen or
  window, the resolution (full screen: the display's own modes of its shape; window: common
  sizes that fit the screen), the frame-rate limit (30, 60, the display's rate, unlimited;
  60 by default), vsync and the interface size (80-100%). *Graphics*: a preset (*Battery*,
  *Balanced*, *High*, *Ultra*) or any mix of the options under it, which then reads
  *Custom*: render scale, dynamic resolution's floor and aim, the upscaler (FSR 1 or
  bilinear), anti-aliasing (off, 2x, 4x MSAA), shadow distance and detail, ambient
  occlusion, texture quality, anisotropic filtering, grass density and distance. *Audio*:
  master, music, effects, ambience and interface volume. *Controls*: the keys. *Reset to defaults* puts back
  how the game came.
- **Credits**: the people and the free assets behind the game.
- **Esc** in a match opens the pause menu (resume, settings, field manual, restart,
  surrender, main menu, quit), with a situation report; anything that loses the match asks
  first. The match ends in an **after-action report** (both sides' ore, units, structures,
  kills and losses), with *View battlefield* to look round the field before a rematch.

## Controls

| | |
|---|---|
| **Camera** | `W` `A` `S` `D`, arrow keys or push the pointer to a screen edge · `Q`/`E` rotate · wheel zoom · middle-drag · `Space` centre on selection · `Ctrl`+`Option`+`1`–`4` save a camera spot, `Option`+`1`–`4` go back to it (StarCraft II's `F5`–`F8` too, with `fn` on a MacBook; `Ctrl`+`F5`–`F8` saves where macOS does not keep it for keyboard navigation) · `Tab` the latest alert (again: the ones before) · `Backspace` the next Foundry · `/` third-person view (beta) on the selected unit |
| **Select** | Click · drag a box · double-click or `Ctrl`+click selects that type on screen · `Shift` adds · `F1` next idle Digger (`Shift`+`F1` all of them; `fn` on a MacBook; or the IDLE button, `Ctrl`-click for all) · `F2` whole army |
| **Groups** | `Ctrl`/`Cmd`+`1`–`0` assign · `Shift`+`1`–`0` add the selection · `1`–`0` recall (double-tap to centre) · the bar over the selection: click selects, double-click goes there, `Shift`-click adds to the selection |
| **Orders** | Right-click: move / attack / rally (Diggers, Haulers and Prospectors take no orders: see below) · double right-click: hurry · `R` attack-move · `C` stop · `H` hold |
| **Build** | Nothing, a Digger or a Foundry selected: `B` basic structures (`F` Foundry · `B` Bunkhouse · `G` Garrison · `N` Sentinel · `V` Workshop) · `V` advanced structures (`U` Armory · `L` Airfield · `O` Biolab · `Y` Mech Bay · `H` Field Hospital) · `X` or `Esc` back · a placement pegs out a site and a Digger comes to raise it; click a pegged site with nothing selected and `X` strikes it (all its ore back) · a Field Hospital selected on its own: `X` twice dismantles it (half its cost back; the first press arms it for 3 s) |
| **Train** | Foundry `U` Digger, `J` Hauler, `K` Prospector · Garrison `T` Trooper, `K` Skimmer, `F` Scorcher, `M` Thumper, `N` Marksman, `B` Rocketeer, `G` Gunner · Workshop `M` Mauler, `L` Lancer, `F` Aegis, `T` Ironclad, `K` Mech-Hunter · Airfield `G` Kestrel, `F` Swift · Biolab `Z` Skitter, `T` Spitter, `V` Razorwing, `G` Gorehorn · `X` cancel. With Diggers in the selection the card shows only their builds |
| **Armory** | The Armory selected on its own: `T` Infantry Weapons · `G` Infantry Armour · `V` Vehicle Weapons · `B` Vehicle Plating · `N` Creature Venom · `M` Creature Carapace · `K` Mech-Hunter Programme · `X` cancel |
| **Mech Bay** | The bay selected on its own: `V` Servo Actuators · `B` Ablative Armour · `N` Weapon Overcharge · `M` Extra Hardpoint · `K` Targeting Uplink · `X` cancel · click the Mech strip (top left) to find the Mech |
| **Other** | `P` pause (no orders go in until you resume) · `,` `.` game speed, kept through a pause · `Esc` unwinds the third-person view → placement → build card → selection → menu · hold `` ` `` for the tactical view (keys as on an international (US) keyboard: the key left of `1`) |

**Third-person view (beta).** `/` (the key right of `.` on a US keyboard) puts the camera behind the first unit
of the selection, not the Mech or a structure, and follows it. It is a camera only: the unit fights by its own
judgement and takes your orders as before, and nothing else about the picture changes. `/` again, `Esc`, or
anything that moves the camera (`Space`, `Tab`, a camera spot, the minimap) takes you back to the map; if the unit
falls, the camera stays on the place a moment, then glides back.

**Tactical view and far-zoom markers.** While `` ` `` (see Other above) is held, the world is muted (greyed and
a little darker) and every unit and structure you can see right now is drawn in its wing's flat, bright
colour (blue, red, green or yellow); the wounded pale, deserters
sand, celebrants lilac, the kept twin house grey. What the fog hides stays hidden, and an enemy
building you saw once and lost shows only as the fog remembers it, a dull version of its side's
colour. Zoomed far out (past about 100 m) every unit you can see also wears a small badge in its
side's colour with its class on it (soldier, vehicle, aircraft, creature, worker, Mech, building;
the glyphs are our own unit icons). The badges can be turned off (`sf_markers` 0 in the player
preferences; a Settings row is to come). Measured: docs/measurements.md › View: Readability.

The command card shows every command for the current selection with its hotkey
and ore cost; hover for supply, build time and a description. It holds twelve
cards in four columns of three. A Digger's structures are on two cards of their own,
as in StarCraft (basic: the economy and the core army; advanced: the tech); with all
nine and the orders on one card the last row ran off the panel. With nothing of yours
selected the card is not drawn and the selection panel shrinks to a strip with the hint,
so the battlefield shows, and takes clicks, where they stood. In the top bar the ore you
hold is followed by the rate it is coming in, a minute; hover ore or supply for what it is
and, for supply, what raises the ceiling.

**Testing cheat** (not shown anywhere in the game until you use it): `Ctrl`/`Cmd` +
`Shift` + `M` during a match adds 5000 ore and 100 supply (past the 200 ceiling) with every
press, and turns 5x training on, then off, then on. A small red CHEAT MODE stays on screen
from the first press to the end of the match, and the match is not folded into the AI's
memory of how you play. It does nothing in a Season (nor, when they come, in any campaign or multiplayer mode).

And you cannot win that way. Where the enemy's last structure and Digger would have given you
the match, CHEAT MODE grows and blinks, 60% of your units desert for the camp (aircraft cannot,
so what walks makes up their share), and every animal on the map, red and a third bigger,
comes for what stays loyal: nothing can target or hurt them, a bite is 600 damage, they leave
the deserters alone, and they do not stop until you have lost.

## Units

| Unit | Cost | Supply | HP | Role |
|---|---|---|---|---|
| Digger | 50 | 1 | 60 | Guild labour, takes no orders: mines on its own, raises the sites you peg out |
| Trooper | 50 | 1 | 55 | Cheap ranged infantry |
| Mauler | 150 | 3 | 180 | Tank; long-range splash artillery (38 m), outranges Sentinels and riflemen; drives through boulders and trees, crushing them |
| **Skimmer** *(new)* | 75 | 2 | 75 | Fast hover raider, wide sensors, double damage vs Diggers |
| **Scorcher** | 75 | 1 | 95 | Flamethrower infantry: 6 m jet that burns every enemy on the ground in it; strong against infantry, Diggers and creatures, weak against armour; sets grass alight |
| **Thumper** | 100 | 2 | 70 | Mortar infantry: lobs shells 26 m over cover with splash; cannot fire inside 7 m or at aircraft (needs an Armory) |
| **Marksman** | 125 | 2 | 55 | Sniper: 30 m, one shot fells a rifleman; slow to fire, fragile, poor against armour; shoots at aircraft (needs an Armory) |
| **Rocketeer** | 90 | 2 | 90 | Anti-armour infantry: a shoulder rocket (19 m, 1.6x against armour) that wrecks tanks, Mechs and buildings; poor against infantry, cannot fire at aircraft |
| **Gunner** | 110 | 2 | 80 | Machine gunner (Garrison, needs an Armory): a belt-fed gun that pins whole squads from 40 m and also fires at aircraft, but must stop to fire and is slow to reload; little use against armour or walls |
| **Lancer** | 175 | 3 | 280 | Tank destroyer: armour-piercing cannon, 1.5x against armour, wasteful against infantry |
| **Aegis** | 150 | 3 | 200 | Anti-aircraft tank: flak that bursts round aircraft (2.2x against them), light work against ground targets |
| **Ironclad** | 300 | 6 | 480 | House-wars walker (Workshop, needs an Armory): twin shoulder cannons against the ground, missile pods against aircraft; slow, very hard to stop |
| **Kestrel** | 175 | 3 | 150 | Gunship (Airfield): flies over cliffs, water and woods, rockets ground targets; cannot fire at aircraft |
| **Swift** | 125 | 2 | 110 | Interceptor (Airfield): the fastest thing in the sky, made to hunt aircraft. A plane: it never hovers, but makes firing runs -- in along its nose, over the target, out and round for the next -- and circles where it is sent (on Hold or idle it makes runs only at what comes near that spot); strafes the ground for little |
| **Hauler** | 125 | 1 | 280 | Armoured ore carrier (Foundry, nothing else needed): slow and costly but light on supply (about 1.6 Diggers' ore for one supply), 20 ore a trip, shrugs off raids; cannot build |
| **Prospector** | 100 | 2 | 150 | Armed ore truck (Foundry, nothing else needed): six wheels and armour, a drill under the nose and a machine gun on the cab that fights back at its work; 5 ore a trip, a poor miner; cannot build |
| **Mech-Hunter** | 250 | 3 | 160 | Mech killer (Workshop, needs an Armory and its Mech-Hunter Programme): a light four-wheeled vehicle under the order's flag, with a coil lance (60 a shot, 0.35x against light targets, 0.6x against armour) that does 4.2x its damage to Mechs and Ironclads (an Ironclad in two shots, a bare Mech in about seven) and little to anything else; thinly armoured and easily destroyed, and an enemy Mech shoots it first. One in the field a side at a time, and a 75 s wait after it falls |
| **Skitter** | 35 | 1 | 45 | Bred swarmer (Biolab): cheap and very fast, bites what it reaches; cannot reach aircraft |
| **Spitter** | 90 | 2 | 100 | Bred acid-spitter (Biolab): hops into range, hits ground and air |
| **Razorwing** | 150 | 2 | 130 | Bred flyer (Biolab): fast raider with a scything sting; hits ground and air |
| **Gorehorn** | 275 | 5 | 520 | Bred armoured beast (Biolab, needs an Armory): charges in and sweeps its tusks through everything round what it strikes; cannot reach aircraft |
| **Pathfinder** | 90 | 2 | 55 | The Kindlers' (Blue) company, Garrison `Y`, three at most: a rifleman with a flare gun (40 m, one in 20 s). A flare lights 12 m round it for **both** sides; he sends one where his squad has just lost a man it was fighting, `F` sends three at a point |
| **Douser** | 90 | 2 | 70 | The Keepers' (Red) company, Garrison `Y`, three at most: a light mortar of cold smoke (26 m, one in 20 s). Its cloud blinds both sides and puts out burning plants and grass under it; it screens your pinned men as their own smoke would, `F` lays three at a point |
| **Wain** | 135 | 2 | 280 | The Bearers' (Green) company, Garrison `Y`, two at most: an unarmed wagon that is a field hospital on wheels (two litters, 35 s, up at a third of health). It is shot at like any wagon; a man on its litter is never hurt and rides with it, and if it is destroyed its men are set down where it stood, still wounded |
| **Yeoman** | 80 | 1 | 55 (66 at his stripes) | The Returners' (Yellow) company, Garrison `Y` with a Mech Bay, four at most: a rifleman raised at the second stripe in the cape. **From your knight's landing to his fall the Yeomen are his, not yours**: no order reaches them; they keep within about 14 m of him, on his flanks, and shoot what he shoots, first whatever kills knights |

| Structure | Cost | HP | Provides |
|---|---|---|---|
| Foundry | 400 | 1500 | Trains Diggers, ore drop-off, +10 supply |
| Bunkhouse | 100 | 400 | +8 supply |
| Garrison | 150 | 1000 | Trains Troopers and Skimmers |
| Workshop | 200 | 1250 | Trains Maulers (needs a Garrison) |
| **Sentinel** *(new)* | 125 | 500 | Defensive turret (needs a Garrison) |
| **Mech Bay** *(new)* | 100 | 1800 | Calls down the side's Mech; gun tower, self-repair, repairs the Mech, fits its upgrades. One a match, never rebuilt ([Mechs](mechs.md#mechs)) |
| **Armory** | 150 | 900 | Research: weapons (+10% damage) and armour (-10% damage taken) for infantry, vehicles and creatures, two levels each; and the one-off Mech-Hunter Programme (200 ore, 50 s); unlocks the Thumper, the Marksman, the Ironclad and the Gorehorn (needs a Garrison) |
| **Airfield** | 200 | 1100 | Builds the Kestrel and the Swift (needs a Workshop) |
| **Biolab** | 175 | 1000 | Breeds Skitters, Spitters, Razorwings and Gorehorns (needs a Garrison) |
| **Field Hospital** | 125 | 600 | The guild surgeons' tent: soldiers struck down and dragged here are mended back to half health, four at a time; nobody aims at it, and it keeps no side alive; two at most a side; it cannot be pitched where it would close a gap; its card's Dismantle (`X` twice) strikes it for half its cost (needs a Garrison) |

**Aircraft and creatures**: Kestrels, Swifts and Razorwings fly over cliffs, water, woods
and rocks. Only guns that can shoot upward reach them -- Troopers, Marksmen, Prospectors,
the Aegis, the Swift, the Spitter, the Razorwing, Sentinels, the Mech Bay's gun and every
Mech weapon but the mortar and the flamers, and the Ironclad's missile pods; shells
bursting on the ground do not. Aircraft hold their height over the ground under them
and ahead, easing over a rise rather than copying every bump. A downed aircraft falls on
along its way and strikes where it lands, friend and foe alike: a man right under a Swift
dies, those a couple of metres off are hurt, armour barely notices. The Biolab's
creatures are Quaternius's animated spider, frog, wasp and cow made monstrous in Blender
(`Tools/blender/build_creatures.py`: fangs, tusks and horns, spined backs, armoured
carapaces, glowing glands, all moving with their own cycles), coloured for their side, and
throw themselves into a blow: the Skitter darts in to bite and springs back, the Spitter
throws its head into the spit, the Gorehorn drives its head down and tosses its tusks
through a sweep (a crescent drawn through its reach), the Razorwing swoops on its prey;
a bite rakes three quick streaks across what it struck;
they bleed rather than burn, and neither they nor aircrews ever desert. **Upgrades** from the Armory are a side's for good once
researched; two Armories can research two lines at once, never the same one.

**Balance of the wider roster** is measured, not guessed (`Editor/RosterTrials.cs`). In
equal-ore duels (600 ore a side, every pair of the 17 fighting types) each unit wins some
and loses some, mostly 7-10 of 16: Rocketeers and Lancers break armour, Scorchers and
Thumpers break crowds of infantry, the Aegis and the Swift break aircraft, Skitter swarms
overrun tanks and the Ironclad, and the Ironclad -- the strongest single unit -- was cut
twice until Rocketeers, Spitters and Skitters beat it. Per 100 ore spent a Digger mines
260 ore a minute, a Hauler 171 (but 213 per supply, and it shrugs off raids), a
Prospector 77 (an armed truck, a fighter first). In the AI evaluation (20 matches against the four
scripted players, which keep to the original units) the opponent AI using the whole
roster won all 20, lost none (17 of 20 before), trained every new type but the Aegis (the
scripted players field no aircraft) and researched 4-5 Armory levels a match. Raided from the
air instead (AI against AI on seed 1000, the other side given extra Kestrels from 200 s, topped
up to six and sent at its base), it trained 6 and 4 Aegis tanks and 4 and 1 Marksmen in two
runs; the same match without the Kestrels, none of either. Quick evaluations on
the final code (after the review fixes) won 3 of 4 (the Macro game running to the 720 s cap
with both Mechs standing) and, with the capes in, 4 of 4; none lost, 0 exceptions. The
evaluation's five seeds draw only two of the AI's four openings; three more seeds that draw the
other two (Standard twice, EarlyGarrison once) won all 12 matches against the four scripted
players, 0 exceptions.

**Terrain** *(new)*: units wade into shallow water (up to 1 m deep) at about half
speed, Skimmers skim over it at full speed, and deeper water stops everyone.
Boulders block everything except Maulers, which crush them and open the ground
for all.

**Damage shows** *(new)*: what is hurt looks it, more with every loss. Structures are holed and
sooted, vehicles are dented, holed and lose skirts, bins and aerials, and soldiers bleed. Repairs
close the holes and bring the lost parts back. A structure you last saw through the fog keeps the
damage you saw.

**Veterancy** *(new)*: units rank up at 2, 5 and 10 kills (+15% damage and +10%
health per rank) and slowly repair once out of combat. **A soldier may earn a cape**: at
each promotion from the second stripe on, a Trooper, Thumper, Scorcher, Marksman, Rocketeer or
Gunner without one has an 81% chance of one (so about 81% wear one by their second stripe,
96% by the third; the
Prospector, an armoured ore truck, does not). It hangs like the mantle in the
opponent's portraits: wide from under the shoulder guards, so it shows beside the arms from
the front, with the pack worn over it, falling to mid-calf in a few broad folds, placed
differently on every soldier. It rides the soldier's chest, so it turns and stoops with him: woven cloth in a deep shade of the
side's colour, edged down both sides and along the hem with an embroidered trim whose colour
marks the rank (dark, bronze, gold), a palmette in each lower corner. The fabric texture (`Art/Textures/cape_fabric.png`)
was made for this project by the author with an image model. Near the camera it is real cloth (Unity's `Cloth`), swinging as the soldier
walks and stops and blown by the match's wind; further off, past 24 at once, for a second
after a stutter, or in the AI evaluation's 8x it hangs as a rigid cape that sways back as he
moves, and when he falls it bunches up on his back. It is only for show and is hidden with
the soldier by the fog of war.

**Targets**: a unit sent after something (right-click, or attack-move onto it) stays on
it. One that picked its own target -- idle, holding, on attack-move, or a Sentinel or a
Mech Bay's gun -- switches to an enemy within reach when the one it picked is out of
reach, and lets it go once it leaves its sight; once the target it was sent after falls,
what it picks next is its own. Reach is measured to the edge of what it shoots at, so a
big structure is fired on as soon as its walls are in range. Something that fights back comes
first, and closing on one, a unit trades it only for another that does: a squad going for
a Sentinel does not stop to shoot the Foundry beside it, and a tower shoots the rifleman
firing at it before the wall behind him. (They used to keep a target until
it died: a tower that caught a scout at the edge of its sight held on to it and stood
silent, whatever came up to its walls, and a squad whose target fell chased the next
thing it saw across the map.)

**Diggers answer to the guild, not to you** (as the lore has it: sworn to the Foundry and not to the
war). Diggers, Haulers and Prospectors are your units -- they count, the enemy shoots them, and a
Prospector's gun fires back at its work -- but they take no orders. They mine where they judge
best: on the lines of your Foundries first, spreading over the seams, and on to new ore when a
line is crowded or worked out. They keep off ore that a tower or Mech Bay you have seen covers,
or that the enemy's Mech was seen by in the last half minute (out past your main base they give
it a wider berth; near it they go to ore nearer home rather than the next seam along, and turn
their loads away from a Foundry it stands by; any of them not at work keeps about 60 m from
where it was last seen, and none walks a way that passes nearer it) -- except under a tower over your main Foundry,
where they mine on at a loss rather than let the base starve. To build, peg out a
site (the build cards open with a Digger, a Foundry or nothing selected): it is paid at once,
drawn as a dashed ring, blocks nothing and cannot be shot, and the nearest free Digger comes and
raises it -- two on a Foundry, Airfield, Armory or Mech Bay when hands are spare. None goes to a
site a known gun reaches; it waits until the gun is gone. Click a pegged site and press `X` to
strike it and have all its ore back. The opponent works under the same rule.

**Diggers without a Foundry** keep their load and wait until one stands again, then bring
it in. One sent to ore with a full load goes there and waits; one on its way in when the
last Foundry falls stops where it is rather than turning back into whatever took it, unless it
stands in reach of an enemy gun its side knows of: then it walks clear first. (They
used to mine on and drop each load for the next, stripping the ore fields for nothing.)

**Morale** *(new)*: a side that is losing badly may see a few of its soldiers break and
run. It is rare: nothing breaks in the first five minutes, a side breaks at most once a
match, and it takes all of these at once -- the side's army worth under 70% of the
enemy's (the Mechs are left out of that sum), a minute in which it lost at least one and a half times what it dealt, and a fight
going badly right now: two or more of its soldiers under fire together, outgunned more than
1.4 to one round them, two or more of them dead there in the last 30 seconds. Each such
crisis gets a single roll of the dice (15-35%, worse the more lopsided the war). In the AI
evaluations (20 matches each, AI against scripted opponents) a side reached a crisis 5-17
times a run; with higher rolls soldiers deserted in 15 of 80 matches, almost always on the
side being beaten, and at the shipped rules in 6 of 80 -- about one match in thirteen. Most of
those were a lone soldier shot in the fight he broke from before he got clear, which is why
the rear of a fight now breaks before its front: staged, 19 of 20 deserters got clear, against
14 of 20 before. Those who
run are about one in seven of the soldiers in that fight (one to four): Troopers before
Skimmers before Mauler crews, the wounded first (but not the dying), the rear of the fight
before its front and not the soldier being shot at that moment, rank-1 veterans seldom,
rank-2 and rank-3 veterans and Diggers never. They make for the corner of the walkable ground behind their own
base -- usually 40-70 m from its middle and at least 25 m clear of its buildings (up to 85 m
where that corner is built over or cut off), near it but not in it -- and stay there: they
take no orders and no longer count against supply. They fire only when an enemy attacks one
of them near where they sit, and never go more than 14 m from their spot to do it; while
still running they do not stop to fight. You are told: a warning ("2 Troopers are deserting
-- running for the south-west corner") with the alert sound, pale pulses on the minimap
where they broke and where they ran, a dashed pale ring round the camp, and a pale health
bar over each deserter (its status reads *Deserted · takes no orders*). They drop out of
group selections and control groups; click one to look at it. An enemy desertion is
announced only if you can see the fight, and its camp ringed only while you can see it.

**The Mech and deserters**: a few seconds after soldiers of its side desert, the Mech gives
its verdict, whatever it is doing at the time -- even standing in its bay's gantry being
mended -- and says so on the comms (a Mech still coming down when they ran does not judge
them). The verdict comes from its pilot's temper (a cold pilot
punishes more often), pride, and mood (how the war and its own hull are going: the worse,
the harsher). If it means to punish them it goes when it can spare the time -- 60% hull or
better, out of a fight, the base not under attack, the enemy Mech not close -- and turns
back if it is called away (saying so the first time); it goes again when it is free. Too
hurt to go but otherwise free, it tops up at its bay first; if no moment comes for five
minutes it lets them be, and says that. At the camp it
speaks to them, and its guns -- only its guns, never anyone loyal -- treat them as enemies
until they are dead; then it tells its side it is done (or, if the enemy got to them first,
says that). After two and a half minutes of chasing them it gives up. The deserters do not
fire on it. If it lets them be, it may say that too. Only your own Mech's words reach you:
the enemy's Mech decides the same way, silently. In an AI evaluation every desertion
whose side still had its Mech got a verdict (four: two "go", two "let them be"), and one of
the punishments put its deserter down; a side with no Mech left lost its deserters to the
enemy, usually within a minute.

**The match** is lost by the side with no structure and no Digger left; if both go in
the same moment it is a draw.

All numbers live in `Assets/StarForge/Data/Units/*.asset` and can be tuned in the
Inspector; rebuilding prefabs keeps your values.

## Tactical combat

Combat was rebuilt so that soldiers fight like soldiers: the player gives the same orders, and units
decide how to carry them out. This is the game's only combat since phase 8 (the old rules were deleted
then); where an older part of this file says otherwise about fighting, this section is the one that holds.
So far, for infantry (rules and numbers: `Assets/StarForge/Scripts/World/CLAUDE.md`):

- **Firing into the fog, defence positions, machine guns you can see** (2026-11-25/12-02): a unit that loses an enemy it was fighting (into woods, behind a rise, lying unseen) fires a few seconds at where its side last saw him (never at a man struck down, never out of its own smoke); a tank's roof gun does the same. Soldiers on Hold, or idle where they were sent, take cover facing the enemy's side. Machine guns (tanks, the Gunner, the Kestrel, the Prospector) show a flickering flash, brass casings, bright tracers and dust where the rounds land, and the tanks carry a modelled roof gun that turns to its target.

- **Shots can miss.** A round goes where it goes: an aim error, then the first thing on its line. A far
  or low target is a small one, and cover works by stopping the round.
- **Friendly fire is on, and everyone is careful with it.** A round strikes the first body on its line,
  friend or foe; bursts, flame, a falling aircraft and the heavy chunks of a structure blown apart
  catch friends as well (men who see a structure go dive clear). So no gun fires while a
  friend stands in the lane its round may take (as wide as its aim error at his range), shells,
  rockets and grenades wait for friends to clear the target, and a soldier held more than 2 s takes
  another target or, on an attack, walks up for a clear line. The AI's units follow the same rules as
  yours, and the Mech's knight judges for himself how freely he spends them ("The world", above).
- **Sight is real.** Hills, rocks, buildings and trees hide what is behind them, for both sides and the
  AI alike. Soldiers lying down, standing still or in the woods are noticed from less far off, and a
  gun firing gives its owner away.
- **The pace is slower and the guns reach further:** a rifleman walks 3.5 m/s, shoots to 35 m, sees to
  45 m and dies in three or four hits.
- **Soldiers think for themselves.** Fire near a man makes him crouch, then pins him flat, sooner the less
  brave he is; the timid may freeze or bolt for a few seconds. In contact he runs for cover, leans out to
  shoot and ducks back, lies down in the open, and on an attack bounds from cover to cover. Orders come
  first: a new one takes him out of cover at once.
- **Soldiers near each other are a squad.** There is nothing to train, select or manage: men sent together
  or standing within about 15 m act together, in eights, and leave by drifting past about 30 m. In contact
  they take turns, half moving while the other half stops and shoots, and one half works round the flank.
  On the way up a man goes ahead with the rest a little behind; a man alone goes crouched.
- **A plain right-click lets them choose the approach; a double right-click means hurry.** Sent somewhere
  plainly, a soldier in contact keeps low, bounds from cover to cover towards the place and shoots while
  stopped. Hurried, he runs at 6 m/s and looks at nothing, and only being pinned stops him.
- **They tell you how it is going.** "We should fall back" and "we need air support" arrive as text in the
  comms feed, with no button to accept. Clicking one looks at them and selects them; what to do is yours.
- **They carry more than a gun.** All five infantry types are on the new rules. A Trooper has a pistol, a knife, two frags, a smoke grenade and a flashbang; the others their own gun, pistol, knife, a frag and a smoke grenade, all restocked near base. Nobody orders any of it: a frag goes at men behind cover or bunched up, flash at men about to be rushed, smoke when pinned or caught in the open, and it blocks sight for both sides. Grenades and shells can hurt friends, so a man looks where they will be first, and his squad waits for it to go off. Guns have magazines, never an empty pouch: a Trooper reloads every twenty rounds, a Marksman every five, and a man reloading near an enemy draws his pistol. The pistol is for when the main gun cannot be used, reloading, on the run or too close for it; the knife is for arm's length. Pistol, knife and grenade are in his hand when he uses them.
- **The Gunner** carries a belt-fed gun: slow, stops to fire, slow to reload, and pins a man at 26 m in two or three seconds where a rifle takes far longer.
- **Wrecks and tanks are cover.** A tank's wreck stands where it died, stopping rounds and sight, for at least a minute and for as long as someone is behind it or a fight goes on round it; a friend's tank shelters the men behind it.
- **Nobody is perfect.** Now and then a man picks poor cover, stays put, pushes on under fire or throws a grenade at a lone target, and a squad's turn goes wrong; a green squad does it about one judgement in four, veterans one in twenty-five, and a green man with a veteran in his squad judges as the veteran.
- **A report says who and where** ("Juliet: 4 men 150 m north-east of our base"), and pointing at it rings those men on the map.
- **They have real bodies:** a rigged soldier crouching, crawling, aiming, firing, reloading and drawing a pistol, its 51 clips moving
  the legs and trunk from KayKit's animations and motion capture. He aims while he walks, whichever way his feet go,
  and reloads on the run. The clips have the rifle in hand-defined poses, one material, so
  200 of them cost a fight about 3 fps. A real match with all of this ran 41.3 fps on High, at the sharper resolution High now aims for, and stayed above 36 at its worst.
  Every other unit and building now draws the same way, one material a part with its surfaces in a small
  palette texture, which took 896 draws a pass down to 233 across the models and, with no visible change,
  a benchmark match from 49.9 to 51.0 fps (48.8 to 51.4 with a Mech in view; these and the rigged
  numbers above were measured before *High* gave its spare frames to resolution, see Performance).
- **The ground is something to fight over.** Every map gets low field walls, the broken
  outlines of ruined houses and a few ditches, laid out when the match begins. The low walls stand 1.2 m: a man ducked behind one is out of a round's way (in a trial not one of
  9,000 rounds from 10-30 m struck him, against a quarter to nine tenths of them in front of the same wall),
  and he comes up over it to fire, when he can be hit, then goes down again; soldiers vault low walls
  (vehicles go round, a Mauler drives through and breaks them), a ruin's tall corners stop everyone, and a
  man lying in a ditch or a shell crater, or behind a fallen tree, has something between him and the
  rounds. Over 200 random maps the walls never cut a base off from the other or from its ore, and no ditch
  made a vehicle go round.
- **Ore is cover of the last resort.** An outcrop of teal stops rounds like a rock, but every round or
  blast that strikes it throws sparks and chips ore off it, a hard blow can burst it (the shards hurt
  everyone round it, and its blast can set off the outcrops beside it in turn, now and then all the way
  along a seam), and one chipped to nothing breaks. Nothing aims at ore: only rounds at the men behind it,
  misses and blasts reach it, so a fight in a seam costs both sides ore. Soldiers take an outcrop only
  when nothing else will do -- beside a rock as near they took the rock every time in a trial -- never one
  that is sparking, and leave theirs within about a second once it starts.
- **The wounded, the field hospital and the field celebrants** (2026-11-25; rules:
  `Assets/StarForge/Scripts/World/CLAUDE.md` › Wounds). A soldier dealt a killing blow is sometimes struck
  down instead: 45% of the time from a rifle round, 25% from a burst, never from fire, a Mech or a blow far
  past what he had left. He lies a few seconds in shock, then crawls for his side's **Field Hospital** (a new
  structure the Diggers raise: the guild's surgeons' tent, `H` on the advanced card, 125 ore, needs a
  Garrison, pitched within 30 m of your own structures, two at most a side; its card's **Dismantle** (`X` twice) strikes it
  for half its cost back and sets the men on its pallets down by the door, still wounded) or lies where he fell, and bleeds out after two to three minutes unless someone has him. Nobody
  aims at a wounded man, the hospital or a celebrant, and an attack order on one is refused; a round flying
  past its mark or a burst near them still hurts them. A comrade out of the fight for six seconds, with no
  enemy his side sees within 25 m, goes for a wounded man within 15 m and drags him in by the collar,
  walking backwards, then goes back to his order; a new order from you ends the drag. At the hospital the
  surgeons (never shown) mend four at a time, 25 s each, and he stands again at half his health. Three
  **field celebrants** a side (lampwardens: women in a white alb, a gold cord, a veil and a hand-lamp, no
  weapon, the same on both sides) wait at the camp; up to two a side walk out to the wounded, three times in
  four to their own side's. Each kneels with a man (he does not bleed while she stays), then drags her own
  side's man in; an enemy's she only stays with, and his own side fetches him. One killed by a stray round is
  replaced from the camp two minutes later; she waits short of a man while rounds are flying round him. The
  AI raises a hospital once it has an Armory and fields ten soldiers. A man struck down costs no supply until
  he is mended. A wound
  counts no kill or loss; both come if he dies. Not done: the scripted opponents of the evaluation build no
  hospital.
- **Not there yet:** cover does not win fights by itself. Six behind a wall win about half their fights
  against eight coming over open ground (3 of 5 on the final code; the aim was 4 of 5, and about half is
  now the accepted result). Traced: attackers
  lying prone in the open at 30 m are about as hard to hit as a man firing over a wall, so the extra two
  rifles decide it. Four changes to how men fire from and at a wall were tried and taken out again, since
  none moved the result.
- **Tanks fight like tanks.** The Mauler, Lancer, Aegis and Ironclad carry a roof machine gun of their own
  that takes the infantry while the main gun turns on armour or a building, and two smoke launchers popped
  the moment an anti-tank round is fired at them (refilled at a depot or a Workshop). A tank holds its
  shell while its own men are by the target, since a shell can hurt friends now, and a wall or rock between
  a burst and a soldier shelters him as it would from a grenade. Idle or badly hurt, a tank backs away from
  rocket men out of their reach (unhurt, it holds instead while its machine gun is already on one), and,
  unless sent after a target, reverses out of its own
  smoke, front and turret toward the threat.
  Rounds fired straight at a soldier by a vehicle or the Mech are decided when fired, so cover stops them as
  it stops a rifleman's: in a trial a man behind a wall lost nothing to a Lancer and a Skimmer that cost the
  same man in front of it 1,307 hit points (on another map one wall let 793 through against 1,391; not yet
  traced).
- **Everything else has instincts.** Unarmed workers run from enemies they see within 20 m and go back to
  work, except within 25 m of their own Foundry, where they work on; creatures that are badly hurt break off and come back; the Mech's guns fire only at what its side
  can see, its shells can hurt friends, and its hitscan guns stop at cover.
- **Dogfights.** The Swift flies with speed and height as energy, chases from behind, is built to break hard
  when an enemy plane is on its tail (seen in a staged tail chase: it breaks within about a second), fires a cannon whose hits depend on how well its nose is on the target,
  carries two missiles and two flares, and rearms by its Airfield; the Kestrel stays a hovering gunship with
  rockets, a machine gun and flares. Two Swifts duel for about 35-50 s over eight to ten passes, alike at 1x
  and 8x.
- **The switch-over.** The new combat is what every match plays, and the old rules are gone. The AI
  commander hears its squads' reports: a squad that must fall back, away from home and outside a wave or a feint, is pulled back (rare: once in 20 evaluation games), and a squad held by
  armour gets the idle aircraft that can help.
- **After the first play (2026-11-23).** Smoke has an answer: a rifleman or machine gunner who loses his
  man behind a cloud keeps firing, slower and wider, at where his side last saw him, and a mortar drops a
  few bombs there (what the field manuals teach: fire into and through it, put indirect fire on it). A
  round strikes only what is really there, so this tells nobody where the man went. **Fire at ground**
  (F, or the card) holds the selection and puts 12 s of rifle and machine-gun fire, or five mortar bombs,
  on the spot you click, smoke or not. Smoke is thrown less: a squad waits 30 s between smoke grenades and
  throws one in the open only when nearly pinned, and a tank's two charges come back one per 30 s. The
  Swift fires four rockets in pairs at ground targets. Rounds no longer circle their target at low frame
  rates or when the game is sped up (a homing round looped at 3x in 17 of 150 shots), and rifle fire at
  aircraft is judged when fired rather than all but always hitting: six riflemen hit a circling Swift
  with 48% of their rounds (99% before). **The Mech's sensors see through the fog of war**: within its
  sight (48 m, more with Targeting or a Sensor Mast) nothing hides from it, lying down, in the woods, in
  smoke or behind a rise, and what it senses its whole side sees. Its guns reach 1.3 times as far (never
  past its sight; the flamers as before), since rifles and the Mauler had come to out-reach most of them,
  and a gun that cover stops picks a target it can actually hit; it also hits armour a little harder and
  its hull is a little thicker. A bare Mech now takes about 6 Maulers or 10-11 riflemen to bring down (it
  had fallen to under 4 and about 6).

`Editor/TacticalTrials.cs` holds the checks; `Assets/StarForge/Scripts/World/CLAUDE.md` the rules and
their numbers.
