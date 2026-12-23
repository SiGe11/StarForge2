# The opponent AI

*Part of the [Quenchstone](../README.md) documentation. What the opponent sees, how it reads you, how it picks a plan and what it remembers between matches.*

## The opponent AI

*This is what a player needs to know; the **Field manual** (from the main menu or the
pause menu) shows the same text under *The opponent*.*

- **It plays by your rules.** It sees only what its own units see, gives orders
  through the same commands you do, and has a limited number of actions a minute:
  about 90 on Recruit, 180 on Veteran and 330 on Commander, with reactions from
  nearly a second down to a fifth of one.
- **It scouts.** It keeps a scout out whenever its picture of you is going stale,
  and a Skimmer is its favourite for the job; without one a Trooper goes out only to
  find your base, never to look at it again (and, with its own ore running out, a
  Skimmer or a Trooper looks at an ore field it has not seen yet). Kill the scout or
  hide your army and it has to guess.
- **It reads you.** From what it has seen it decides whether you are rushing,
  harassing, turtling, expanding, teching or building a big economy, and picks a
  plan against that: an early Trooper rush, raids on your Diggers, a timing push,
  a Sentinel wall while it techs to Maulers, a second ore line, a counter-attack
  while your army is away, or a feint. When its picture of you changes, so does
  its plan.
- **It fights after its wing's doctrine.** When you choose the wings on Operation setup, the
  staff across leans a little to its wing's way (a standing nudge on its plans, never learnt or
  saved): the Kindlers (Blue) to raids and the timing push, seldom the wall, and they raid more;
  the Keepers (Red) to the Sentinel wall and the counter-attack, seldom raids, with one Sentinel
  more; the Bearers (Green) to the second ore line and the big economy, seldom the rush, with more
  Haulers and a field hospital from six soldiers; the Returners (Yellow) to the wall until their
  knight lands and the timing push while he stands, seldom the feint, and they heed his calls
  more. It trains its wing's company up to the cap and answers yours (more armour against Yeomen, raids on a Wain as on Diggers); its Wain is kept about 25 m behind its soldiers, one order every 10 s from its budget, and its Yeomen are its knight's, led outside that budget as he is. What it reads of you still picks its plan. Each side's knight leans a little to how its
  wing asks (docs/mechs.md). Benchmarks, evaluations and trials take no choice: Blue against Red
  with no doctrine (`World/WingCreed.cs`).
- **It uses the whole roster.** Each match it leans to armour, aircraft or the
  Biolab's creatures (leaning to aircraft, it saves for its Airfield and its first
  aircraft before the next rifle; whatever it leans to, it raises an Airfield by nine
  minutes), raises an Armory and, with ten soldiers, a field hospital, and researches weapons and armour for whatever
  it fields most, and answers what it has seen of yours: Aegis tanks, Swifts,
  Spitters and Marksmen against your aircraft, Lancers and Rocketeers against your
  armour, Ironclads and Gorehorns to break your line, Scorchers against massed infantry, Thumpers and Maulers against your towers, and
  gunships or Razorwings where little of yours can shoot up (and Gunners once its Armory
  stands). It adds Haulers to its
  ore lines from four minutes, and Prospectors -- armed ore trucks -- while you raid
  them. Once it knows of your Mech, its bay or your Ironclads it buys the Armory's
  Mech-Hunter Programme and trains Mech-Hunters as it can afford them. Against Ironclads it
  saves for both, holding back its next troops for up to 40 seconds at a time, unless your
  army is at its base.
- **It fights like a player.** It focuses fire on the weakest target that can
  shoot back and lets one that runs go rather than chase it across the map, pulls its
  army home when a fight turns against it and gathers it again before going back in,
  sends raiders at your Diggers rather than your army -- the most exposed ones, resting
  a while when driven off -- and comes back to defend when you hit its base. When the
  ore by its Foundries runs low it saves for a new one at another field (a field you mined out
  behind its back still looks full to it until one of its own looks again), it raises a new
  Foundry if it loses its own, and once it has lost track of everything of yours it
  searches the ore fields and base sites it has looked at least lately, then the open
  ground. Once every Foundry of yours it has seen is down and nothing of yours it knows
  of is a match for its army, it goes after what is left with whatever army it has.
  A Mauler whose shells keep landing short -- on a ridge between it and its target,
  or where a moving target used to be -- is moved after three misses from the same
  spot, to the nearest place round the target from which the shell's actual arc
  reaches it. A Mauler's shell flies almost flat (at full range it climbs about a
  metre over the line), so a low rise is enough to stop it. Staged behind a ridge
  from a rifleman: without the move it put 21 shells into the ridge in 45 seconds,
  every one about 9.6 m short, and never touched him; with it, three missed, it
  drove round, and the next shell landed 0.3 m from him.
  It also fires into the fog: when it loses sight of an armed unit of yours (in a wood,
  over a rise, lying still), up to four of its idle soldiers nearby may fire into the spot
  where it last saw it for a few seconds, through the same "Fire at ground" order you have.
  It never fires at a wounded man, and it learns nothing of where your unit went.
- **It does not play the same match twice.** Each match it opens differently and
  leans its own way: more Troopers or more Maulers, an early push or a late one.
  Its attacks go for different things (your base, your production, an outlying
  Foundry, your Diggers), come in straight or round a flank, gather before they
  go in, and sometimes split to hit two places at once. About half the time it keeps
  a pair of Skimmers raiding your Diggers whatever else it is doing. A plan that is not
  paying off is dropped, and a way in that you beat is not tried again soon.
- **It has a Mech too**, unless the match is set to none: then it plans no bay, buys no Mech
  upgrades, and spends that ore on its army. It raises a Mech Bay early (its Mech lands seven minutes
  later), buys its Mech upgrades from spare ore once that Mech is two minutes from
  landing -- guns and hardpoints when it means to attack, armour when it means to
  hold -- and goes for your Mech Bay while your Mech has not yet landed. Its Mech is
  not under its command any more than yours is under yours (it fights as carefully as
  yours, with a temper of its own): it listens to the calls its Mech sends it,
  silently, a kind and a place, and sometimes acts on them -- meeting a raid its Mech saw coming,
  striking when its Mech says the moment has come -- and sometimes does not. It
  petitions its knight as you may yours, as often as a good player would and from what
  its side has seen: home when its base is attacked (enemy men there, or its buildings
  struck) and he is away, a strike at what its
  attack goes for, a hold by an outlying Foundry under a raid. He answers it as he answers
  you, a request and never an order; it hears only his answer, never his reasons, and
  keeps within his patience: a rest between asks, no more than two in a minute and a half,
  a refused strike or hold not asked again in the same fight. Around
  your Mech it keeps its army together and puts everything it has on it, and it does
  not feed it: it waits for an army that can break your Mech (less once it has seen
  your Mech hurt, less again with its own Mech going in), each attack your Mech throws
  back makes it wait longer -- after two it stops trickling in and masses a far bigger
  army, or as big as it can get, before its next planned push -- and it does not
  forget your Mech just because it has not seen it lately. When it sees your Mech
  badly hurt it strikes at once, before your bay can mend it. It builds against your
  Mech once it has seen its guns -- tanks
  against one made to burn infantry, a swarm of rifles against one made to kill armour
  -- strikes your base when your Mech is out in the field far from home, going for
  your Mech Bay then (it is what would mend your Mech), and gathers its attacks on its
  own Mech so that they go in together. A Mech Bay or a tower raised beside its base it
  treats as an attack: it goes for one still going up with whatever it has, clears a
  finished one once it has the army to take the gun and whatever stands guard by it.
- **Its Diggers answer to the guild, as yours do.** It pegs out its sites as you do and a
  Digger comes to build each; a site no Digger has come to in a minute it strikes and pegs
  again elsewhere.
- **It remembers you.** Between matches it keeps a record of how you tend to play
  and which of its plans worked against you, and each new match starts from that.
  It still scouts every game, so if you change how you play, it will notice.
  There is no switch for this in the game: the opponent learning you is the game.
- **It is one officer, and you can see its file grow.** The staff across the field
  belongs to one officer, named in the lore's way ("Ilse of House Varen, under the
  Wren"), drawn once and kept with the memory: one for each wing that stands across, of a
  house that serves that wing, while what the staff has learnt of you is shared by all four. Operation setup names the officer and
  says in one line what its staff expects of you; the after-action report carries an
  intercepted Annalists' note of three or four sentences: how the staff read you, the
  opening it marked, what it did about it and whether that paid, and how many
  engagements it now holds. The note is built from what the AI
  really keeps (`UI/StaffRead.cs`), in the world's words: no numbers or plan names.
  Spectated and cheated matches show neither.

**The Night of the Quenching.** On the night maps where every lamp goes out it keeps the truce like everyone else: no shot until lauds; it calls a wave home, holds its army at its post (meeting, without firing, any party big enough to matter that comes within 55 m of its base) and starts the next wave after dawn.

### How it works

The AI is the original's architecture, ported line for line and extended:

```
Perception ──► OpponentModel ──► StrategySelector ──┬──► Macro
 (fog-limited   (Bayesian filter    (contextual       ├──► Scouting
  memory)        + behaviour         bandit over       ├──► Tactics
                 profile)            8 plans)          └──► Micro (focus fire)
```

The rules above are enforced in code, not just promised:

- **Fog of war.** It reads enemy units only through `GameWorld.Sees` (whether its side has spotted
  them, as yours does) and ground through the same per-team visibility grid that drives your fog. It guesses your base from
  map symmetry and has to scout to confirm it.
- **It clicks.** Every order goes through the same `GameWorld.Cmd*` methods the
  mouse uses.
- **Hands, not hertz.** Orders are paid from an APM token bucket, and reactions
  to what it sees are delayed per difficulty.

New in this edition:

- **Memory.** The strategy bandit's learned weights, the long-run read of the
  player's style and the match record persist between matches (under
  `Application.persistentDataPath`: `~/Library/Application Support/StarForge/Quenchstone` on a
  Mac; a build from before the rename kept them in `StarForge/StarForge`, and the first
  start copies them across once) and seed the next game's priors — the
  cross-game adaptation the original listed as out of scope. It stays a prior:
  every match still scouts and updates on what it actually sees.
- **It uses the new units.** Skimmers scout and raid worker lines; turtling
  plans and any smell of early aggression put Sentinels on the approach; seeing
  your Sentinels and Skimmers is evidence in the opponent model.
- **GPU influence field.** The spatial influence map runs as a Metal compute
  kernel with asynchronous readback, with the CPU path as fallback.
- **Observe** (AI vs AI) from the main menu.

### Developer view

The AI's raw internals are hidden from players and kept for development (what the
staff has read of you reaches the player only in the world's words, above). Turn them on
with **StarForge ▸ Debug ▸ AI Internals** in the editor, or launch the built
player with `-sfdebug`:

```bash
Builds/Quenchstone.app/Contents/MacOS/Quenchstone -sfdebug
```

That brings back:

- the **AI inspector** (`I`, and always open when spectating): the current plan
  and why, the posterior over the six player styles, every plan's bandit score,
  the behaviour profile, APM and how many intended actions the cap refused, plus
  minimap marks for where the AI believes your base is and where its scout is heading;
- the **memory toggle** and **"Forget me"** in *Operation setup*, and
  the memory state in the top bar;
- the **AI's dossier** in the after-action report: how it read you and which plans it used.

**StarForge ▸ Evaluate AI** plays the adaptive AI against four scripted
archetypes (rusher, macro, turtle, harasser) in the real scene and reports win
rate, how often and how fast it identifies each one, the plans it chose and its APM.
Each frame of an evaluation is exactly one 0.1 s step of the world at 8x, however long the
frame takes, so a slow machine only takes longer. It can also run without the Editor, in a built
player (`-sfeval quick|full -sfevalout <file>`, driven by `Tools/player_eval.py`), muted and
windowless, in about two minutes a Quick; its Quicks stand in for the Editor's since the parity
check of 2026-12-04 (Measurement records, "Game: The eval step pin and the headless player").
A run stopped part-way (**Evaluate AI ▸ Resume a stopped run**, `editor.sh eval resume`, or
`player_eval.py run --resume`) goes on at its first unplayed game: each finished game is kept in a
journal beside the report, the interrupted game is played again from its start, and a resume is
refused once the code has changed, so one report never mixes two builds.
Two runs of one seed still differ after a minute or two of play: Unity's crowd steering lands an
update a frame apart now and then, so compare results per opponent over several runs.

A full run on the MacBook Neo with the Mechs (Commander, memory off, five matches per
opponent on seeds 1000, 1037, 1074, 1111 and 1148, on the default map; the cap is now 900 s,
since a Mech holding its base makes matches longer and 600 s left most of them undecided):

| Opponent | Result | Mechs | Read correctly | First correct read | Read as | APM avg / peak |
|---|---|---|---|---|---|---|
| Rusher | **4 won** (avg 795 s), 1 time cap | theirs fell in 3 | 32% | 124 s | harassing 32%, rushing 30%, turtling 20% | 39 / 216 |
| Macro | **2 won** (avg 815 s), 3 time cap | theirs fell in 1 | 10% | 30 s | expanding 53%, turtling 26%, rushing 10%, macro 10% | 37 / 228 |
| Turtle | **5 won** (avg 737 s) | theirs fell in 4 | 70% | 82 s | turtling 69%, teching 20%, macro 11% | 37 / 228 |
| Harasser | **5 won** (avg 465 s) | theirs fell in 5 | 60% | 75 s | harassing 60%, macro 15%, teching 12%, rushing 11% | 36 / 240 |

**16 of 20 won, none lost** (14 before the balance round that made an army count against a
Mech, 12 of 20 before the Mechs at a 600 s cap); the AI's own Mech survived every match, the
opponent's fell in 13 (11 before that round), and no match raised an exception. Of the four
that ran to the cap, three were against the macro player, whose Mech still held its base at
32-61% hull with 128-146 kills to its name and 9-12 structures behind it, and the fourth ended
with the rusher down to its Mech Bay alone, its Mech gone: a Mech defending its home, with the
bay's tower beside it and the gantry mending it between waves, is the hardest thing on the map
to crack, and the scripted opponents turtle behind theirs. Of its Mech's calls to attack,
defend or pull back the AI acted on 42 and ignored 18; it struck while the enemy Mech was away
from home 28 times, and gathered its waves on its own Mech 78 times. Both sides' Mechs were
fitted out at the drop against what the other fielded. No soldier deserted in that run
(under the first morale rules each side reached a crisis once). Ten Full runs since the morale
rules were retuned (see Units, Morale) came to 13-16 wins with one loss in all, in a match where
nobody deserted on either side; the last four, at the shipped rules: 13, 16, 15 and 15 wins, no
losses, a soldier deserting in 2, 2, 1 and 1 matches; and with the opponent's Mech on a temper of
its own and silent (see Mechs), 15 wins and no losses, its Mech alive in all 20 and its calls
heard by its commander in all 20. (The evaluation reuses five seeds against every opponent, so its morale
rolls are now drawn per opponent: from the seed alone, every match got one of five fixed
sequences of rolls, and at the shipped odds none could break before its third crisis.)

**Reading a rush** (2026-11-19). A rusher who sends on whatever he has just trained arrives a few units at a time, as a raid does, and the AI read
the scripted rusher as "harassing" more often than "rushing". It now also counts what has come onto its half of the map over the last
minute and a half, each unit once, and a steady stream reads as a rush. A full run on that (Commander, 900 s cap, the same five seeds):
**20 of 20 won, none lost**, no exception; the rusher read correctly 63% of the time (31% in the run the evening before on the same
code without it), the harasser 71% (71%), the turtle 84% (85%), the macro player 11% (13%: once its second Foundry is seen it reads as
"expanding", which the AI answers the same way).

An audit of the AI (2026-11-22) found that since the combat rewrite its waves were almost never booked as beaten: in 48 logged
evaluation matches 141 waves ended in 3 retreats and 91 call-offs, so the pause to regroup and the massing against a Mech that keeps
winning never came on. A wave now pulls out as beaten when it is down to under half of the most it was worth with the enemy still on
the field, or ends under its plan's threshold having lost three tenths of that; its retreat is run, not bounded from cover to cover.
The AI also remembers for a few seconds a soldier who has gone to ground in plain view (seeing the ground is no longer seeing the
man), waits out its reaction time before turning its fire or a raid on what it has just seen, and reads you at the same pace on every
difficulty. Its Mech weighs its own side's guns against what actually stands there (a Mech-Hunter beside it had counted as five tanks
against riflemen), and counts a gun's fire by its magazine and reload (a Rocketeer had counted as nineteen tanks against a Mech). A
full run on these rules, but for one later one-line fix (Commander, 900 s cap, the same five seeds): **19 of 20 won, none lost**, no
exception (rusher 5, macro 5, turtle 4, harasser 5 of 5), 14 of 79 waves booked as beaten where there had been none; a call home or a
change of plan still ends most waves (46), and the massing never began. With every fix in, on Unity 6000.6.10f1, a second full run
won 16 of 20, none lost, four ending at the time cap. One thing tried was left off: holding reinforcements back to send them as
groups. A full run with it on gave 16 of 20, none lost; on the turtle's five seeds the like-for-like pair won 4 of 5 either way, at
766 s on average with it and 675 s without, which five matches cannot tell apart, so the old way stays. So did the old plan
doctrine: a reworked one that gives every plan its turn cut Timing Push from 49% of the AI's time to 29% and brought the unused plans
in, but against the turtle it spent 84% of the late game feinting and won 1 of 5 where the old one won 2. With a feint held to
one minute and then rested three, feinting fell to 23% and the turtle was beaten 4 of 5 times, but expanding then took the macro
player's late game and two of those matches ran to the time cap. The cause was the AI's own learning, which paid whichever plan
was running for a lead that grew anyway; held to small steps within a match, the reworked doctrine won 20 of 20 like the old one,
with Timing Push down to a third of the time and every plan used, but on three openings the old runs never draw it let one of
three turtle matches run to the cap. It stays an option for testing, off, and the AI you play still learns within a match.

Runs vary: the same twenty seeds gave 13, 15, 12, 15 and 11 wins in the round that added
the Mechs, 15, 10 and 12 in the round that added the loadouts picked at the drop, the
Flame Tower and the anti-Mech tactics below, and 14 once its enemy memory
counted a clump of units as the units in it and it expanded when its ore ran low, 16 (the
table above) after the Mech balance round, and 15, 14 and 13 after it, the last two (2026-10-21)
once it stopped forgetting your Mech between looks and kept side raids going, and the third once
a Mech stopped hunting up to the other's reach and turning back (no losses in
any), because a match's frame timing is not the same twice. That last round: forgotten like a
rifleman 50 s after the last look, the opponent's Mech had dropped out of the AI's reckoning
4-27% of the time it was alive, and 36 of 78 waves into it in five matches against the macro
player started while the AI believed it gone; now 0-10% and 2 of 141 in the whole run. A pair
of Skimmers raided Diggers beside the plan in 8 of 20 matches (none before: the plan was never
Harass against these opponents), and a fix to how its orders queue for the APM cap (a loop went
on asking past an empty budget, and each pass's refusals were counted again) took the refused
share from 7-37% to 1-2%. So a single change is judged over a whole run, not a match, and a
difference of two or three wins is noise. The first cut of the "strike while their Mech is
away" window called its wave off whenever their Mech went out of sight for a while, and the
army walked to their base and back every nine seconds (54-104 such waves in a match); a wave
through the window now presses on until their Mech is seen back near its base, then pulls
out. Two things came out of those
runs. The AI fed a defending Mech one wave at a time (22 waves in one match, into a Mech
on 156 kills); it now waits for a bigger army after each wave that Mech throws back, and
does not attack a Mech-held base while its own Mech is being repaired. And its own Mech
stood beside those waves without a word -- a third of its time "their Mech has the
edge", because even with the army the odds were against it -- while its call to pull
back only fired from 30 m away. It now calls the regroup when its army is going at a
Mech they cannot beat together.

The shape matches the original's own evaluation in one way and not in another. The
passive opponents are read as passive -- the turtle as turtling, the macro player as
expanding (its second Foundry) or turtling -- and the harasser as a harasser. The rusher
is read as a turtle a fifth of the time and as a harasser a third, and later
(124 s to a first correct read): from outside, its Mech holding its base looks like a
turtle, and once beaten back early its waves look like raids. The APM cap refused 2-8%
of intended actions.
