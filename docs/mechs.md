# Mechs

*Part of the [Quenchstone](../README.md) documentation. The Mech Bay, the Mech's parts, its pilot, how it fights and how it dies.*

## Mechs

A match can be played without any of this: *Mechs: none* on Operation setup (Skirmish and Observe).
Otherwise each side may raise one **Mech Bay** (Digger, `Y`; 100 ore, no prerequisites). Seven
minutes after it stands (it was two until 2026-11-04), a **Mech** comes down from orbit beside it on its retro-rockets:
a seven-to-nine-metre war machine worth a company of tanks -- enough to turn a fight, not to
win the war alone. Each side gets **one Mech and one
Mech Bay a match**: a bay that falls is never rebuilt, and a Mech that falls is never
replaced. Destroy the enemy's bay before its Mech lands and it never comes -- and with seven
minutes to do it in, that is a real plan: until the drop the bay, with its own gun tower, is the
one thing of theirs that matters, and the count over it ("Mech drop in 7:00") shows how long
you have. AI against AI on the default map (seed 1000) the bays stood at 2:04 and 2:11 and the Mechs
landed at 9:07 and 9:15. A bay
called off before it stands does not count, and nor does a site shot down before any
Digger started work on it: the bay may be placed again (the ore of a site shot down is
gone). A structure's site appears as soon as it is ordered, so a bay ordered into the
enemy's base from afar is usually shot down before its Digger gets there.

![A blue tracked Mech opens fire up a ravine at a red four-legged Mech standing over a destroyed Sentinel, the wood between them burning](mech_fight.jpg)

**The Mech is an ally, not a unit.** Its pilot is a knight of one of the eight orders, which
swear to neither wing but owe one knight and one ancient core to any side that raises a bay
(its gantry). Its banner is your side's cloth with its order's standard sewn on, and the same
device stands beside its name in the HUD (a Mech-Hunter flies the standard of whichever order
licensed it); it fights on your side by its own judgement and takes no
orders -- you can select it and read its status, but not command it. **You may petition the
knight**: with only your Mech selected, right-click ground (hold there for a while), an enemy
(strike it) or your Foundry or bay (come home). He answers at once in his own voice, yes or no
with the reason, and judges it by his temper and pride, his order's custom, his hull and the
odds: a sensible request is granted most of the time, a reckless one almost never, and he may
do it his own way (a better target near the one you named, a hold nearer your lines). Granted,
it is a goal for a while, which he leaves, saying so once, when his own judgement calls him
away. He wants a rest between petitions, and a commander who keeps asking finds his ears closed
for a minute or two (rarely, he relents). **Each wing asks after its own custom** (chosen on
Operation setup; benchmarks and evaluations have none), and a knight leans a little to it, less
than to his order's repute and nothing where that repute is strong: a Kindler (Blue) strike is
granted a little more readily and a hold a little less, and he spends the men more freely; a
Keeper (Red) hold the other way round, and he judges deserters more readily; for the Bearers
(Green) he spends the men more sparingly and spares deserters more often; a Returner (Yellow)
knight bears one more ask before his ears close and does a granted ask his own way more often.
The opposing staff petitions its own knight the same way
and is answered by the same judgement: home when its base is attacked (enemy men there, or
its buildings struck) and he is away, a strike at
what its attack goes for, a hold by an outlying Foundry under a raid. When something your people judge for themselves
declines what you asked -- the guild waiting out a plan under an enemy gun, a man who will not
fire on the struck-down or a field hospital, a rifleman holding fire with friends in his line --
the field net says why, once for each cause and place. Its own AI sees the
whole battlefield and acts as fast as it likes (about 1,200 actions a minute, where the
opponent AI is held to a human's hands). Yours is a guardian, cautious and meaning to live:
it defends the base when it is attacked, walks with your army when your army attacks, hunts
what it can beat cleanly, meets the enemy Mech when the odds favour it (and draws it onto
your guns when they do not), keeps out of reach of anything it outranges, and walks back to
its bay to be repaired when it is hurt -- more defending than attacking, and attacking when
the moment calls for it. **The opponent's Mech is a mind of its own with the same
judgement**: just as careful, but each match with a temper of its own -- steadier, warier or
a little bolder in when it goes in and when it turns for repairs -- so the two never play
as each other's copy. It says nothing you can hear: what it sees, it passes to its own
side's commander, a call and a place.

Yours **talks to you**. A comms panel (top left) carries its **suggestions**, tagged as
such -- attack ("their army is out in the field -- strike their Foundry now"), defend ("3
Maulers and 5 Troopers moving on your Workshop from the east") and pull back -- its
**warnings** and **reports** (the enemy Mech on the field, going for repairs), each with its
tag, and a call it has made lately about the same place is not repeated. In between, and
kept rare -- one every few minutes at most, never on top of a call -- it keeps your spirits
up, set apart in a quieter, quoted style: the voice of an old machine that has seen more
wars than you have (in the world's own telling, the ancient core the knight is sworn to),
about five hundred lines, a hundred of them about the world it remembers and two that only
a Mech of its own order says, chosen for the
moment -- a fight won or lost, at home or on their side and at what cost, the battle
turning, being surrounded or seeing the base taken, a quiet spell, the end of the match --
by whether you are winning or losing, attacking or defending, and how it is going. A line
that names something (their retreat, their shells, being surrounded, the dead) comes far
more often when it is true, no line repeats until its situation has run out of new ones,
and each pilot has its own temper: some warm, some cold, some prouder than others. Click
a suggestion to look at the place it names; whether you act on it is up to you. The strip above the
comms shows its hull, shield and what it is doing; click it to find the Mech.

**Every Mech is different, and fitted out for the fight it drops into.** It is built from a
fixed list of parts, spending a fixed budget of 100 points (whatever a design cannot spend on
parts becomes extra armour, so no draw is simply weaker). Only the pilot is known when the bay
goes up. The parts are picked when the drop is called, nine seconds before it lands: the
pilot's order draws a dozen designs and weighs each against what the enemy fields at that
moment -- a crowd of rifles calls for fire and splash, a column of tanks for lasers and the
railgun, an enemy Mech for armour-piercing guns -- then picks by weighted chance rather than
always the top score, and avoids repeating the other side's Mech. The order sees the whole
field, as the Mech's own AI does; the opponent AI never reads it.

| Part | Options |
|---|---|
| **Locomotion** | *Strider* (reverse-jointed legs; balanced) · *Arachnid* (four legs; slow, steadiest platform, +8% range) · *Juggernaut* (twin tracks; toughest, slow to turn) · *Wraith* (grav skirt; fast, skims over shallows, lightly armoured) |
| **Frame** | *Vanguard* (light, 3 hardpoints) · *Citadel* (line, 4) · *Colossus* (siege, 5) |
| **Weapons** | Autocannon (all-round bursts) · Rotary Cannon (hoses infantry) · Missile Rack (homing salvos onto a crowd) · Siege Mortar (longest reach, useless up close) · Beam Cannon (burns through armour) · Inferno Projector (an arm flamer: sets infantry and the field alight) · Railgun (a slug through everything in its line) · Flame Tower (a flame turret on its own ring, on a shoulder or the back: it turns on its own and burns what comes close, all the way round) |
| **Utility** | Shield Projector · Repair Nanites · Reactive Armour · Sensor Mast (or none) |

Arm guns aim with the torso; launchers on the shoulders and back fire upward and shoot
whichever way it faces, and the Flame Tower swings round on its ring onto whatever comes
near, behind the Mech as readily as in front. Its guns are for killing what fights back: against structures they
do under half their damage, except the Siege Mortar's, so a Mech in your base gives you
time to answer it rather than flattening the Foundry in the seconds it takes to kill a tank. Every weapon picks its own target several times a second -- the
rotary cannon and the flamer go for infantry, the laser and the railgun for armour, the
launchers for a crowd.

**The Mech Bay** guards itself with a gun tower, mends itself (quickly once left
alone), repairs the Mech standing in its gantry -- whole again from a bad beating in
about a minute, and only a trickle while it is being shot at -- and sells the Mech's
upgrades, bought by you (or the opponent AI), never by the Mech. An upgrade still in the
works when the Mech or the bay falls is refunded:

| Upgrade | Levels (ore) | Effect |
|---|---|---|
| Servo Actuators `V` | 2 (50, 90) | +15% speed and turning a level |
| Ablative Armour `B` | 3 (60, 95, 130) | +5% hull and 2% less damage taken a level (plates appear on the Mech) |
| Weapon Overcharge `N` | 3 (60, 95, 130) | +5% damage a level |
| Extra Hardpoint `M` | 1 (120) | Mounts one more weapon on an empty or auxiliary mount (the tooltip says which) |
| Targeting Uplink `K` | 1 (70) | +6% range, +10 m sight (a dish appears on its back) |

**Where you raise it** is up to you -- anywhere a Digger can build, the enemy's base included --
and both AIs treat a bay in a strange place as the gamble it is. The opponent goes for a bay (or
a Sentinel) going up beside its base with whatever army it has, and for a finished one once its
army can take on the gun and whatever stands guard beside it, rather than feeding it a few rifles
at a time; meanwhile the guild keeps its
Diggers on ore the gun cannot reach, and it avoids expanding under it. Your Mech gets the same
respect: Diggers it is seen among go to ore out of its reach, or home when there is
none (straight away from it when it, or a tower or bay of yours, stands in the way); none is
trained at a Foundry it stands by;
no Digger is sent to mine, finish a half-built structure, expand or look for ore where it was seen
in the last half minute, and they go back to work once it has been gone that long. Your Mech is
mended only at a
bay on your half of the map, or at one where nothing out-guns it; if it keeps losing hull in a
forward bay's gantry it says so and stays away for a while, and hurt with no safe bay to go to,
it falls back to your lines. With its bay destroyed it fights on -- no repair is coming, so
waiting gains nothing -- taking only long odds as its hull falls. It guards your base, not a bay
far forward.

`BayEdgeCases` (Editor/MechTrials.cs) checks ten cases on the default map, AI against AI (every
number in this passage was measured with the old two-minute drop; the trial keeps it for both sides'
bays in every case, since its 420 s runs are shorter than the game's seven minutes). A
Digger walked into the enemy base at a minute and a half was shot as it began work, and its site
fell within four seconds; 45 m outside, the Digger lasted 15-18 s and the bay was never finished
(without the opponent's answer to a site it took 19-39 s, and one bay in three was finished and
cost them 4 Diggers and 13 soldiers). A bay put down whole 12 m inside their base at 30 s --
sooner than a Digger could raise one -- fell 109-124 s later in six of the eight runs made while
this was worked on, all but the last before its Mech came down (that one landed four seconds
before the bay fell); in the other two, on earlier versions, the gun shot their economy away
first and the Mech that came down there finished them. On a lake shore 66 m from their base the Mech lived through all five runs (it had died in
three of five while it sat in the gantry being shot from 45 m). In a corner, a wood and far out
on a flank the bay stood and the Mech lived. A bay dropped into their base at four minutes with
its Mech landing beside it at once fell 20-176 s later; a tower of ours put up inside their ring
of buildings as well lasted 7-62 s. Since the Mech was cut down (Balance, below), a finished bay
dropped 44-66 m outside their base at 30 s usually holds: their Mech used to break it at 196-311 s.
At first the opponent sent its whole army at anything near that bay and fed it away a handful at
a time; it now leaves what stands guard beside a bay or tower at the edge of its base alone until
its army can take all of it (anything that comes into the base itself it meets at once), and no
longer loses those matches outright. A bay a Digger
tries to raise there is still shot down before it stands. The opponent won 10 of 16 such runs within the seven minutes
and was behind at the end of two. How it answers a Mech among its own buildings (straight away
with what it has, or only with an army big enough to beat the Mech) hardly ever comes up: its
towers have shot the intruder down before the choice arises. No run raised an exception.

**Your army counts against a Mech.** Three rules make sure what an army does to one sticks:
- **Battle damage tells.** Below 60% of its hull a Mech's guns reload slower, up to 45%
  longer at 15% (it fires about a third slower). Select it and its card says so -- yours or
  theirs ("Battle-damaged: firing 22% slower"). A Mech at a fifth of its hull used to fight as
  hard as a fresh one, so nothing an army did counted until the last shot.
- **The bay mends slowly.** A Mech back at 38% needs about a minute in the gantry to be whole
  (12 hull a second, under 2 while it is being shot at; on the hull before the cut below that
  was 22 and 6, and before that 50 and 15, when what an army had cost it was gone in twenty
  seconds).
- **Upgrades are steps, not leaps.** Ablative Armour and Weapon Overcharge give 5% a level, the
  Extra Hardpoint mounts one more gun, not two, and the Targeting Uplink adds 6% range, not 12
  (out-ranging a crowd of rifles by that much was worth more than any other upgrade against
  them). With every upgrade bought -- which the opponent does by mid-match -- a Mech used to
  take 2.4 times the tanks and well over twice the rifles a bare one did.

Measured with the duel below on six designs, before the cut described under Balance, each fight on a freshly loaded map (fought one
after another on one site, the burnt grass, craters and felled trees of the earlier fights
skewed the later ones), against the old rules in the same session: a fully upgraded Mech now
takes **26 Maulers or 61 Troopers** on average to break (19-35 / 39-98 by design), where it took
**41 Maulers and more than 100 Troopers** (25-50; five designs of six beat the 108 the trial
goes up to); a bare one takes the same tanks as before (17) and fewer rifles (37, was 45:
battle damage slows it now, and a crowd of rifles wears it down long enough for that to tell;
it is also the noisiest measure there is, a design's number moving by a fifth from one run to
the next). So upgrades now take a Mech to about 1.6 times its bare strength, not 2.4 or more. A
first measurement had looked better against rifles than this: a gun's reload threw away the
time past its end, so a battered Mech's flamer and rotary cannon -- reloading every tenth of a
second -- lost half their fire at the evaluation's speed; the reload now carries that time
over, and the numbers above are with it. They hold at the duel's and the evaluation's tenth of
a second a step; at a played frame rate the rotary cannon gets its full 11 rounds a second, a
tenth more than the duel saw (a gun fires at most once a step), and the flamer its full ten,
about a sixth more than it managed in play before the fix (the duels already saw ten).

**Balance.** A bare Mech is meant to fall to about seven Maulers that come at it from out of
its reach, or to about thirteen Troopers (six or seven and about ten until 2026-11-25, when it
was made a bit stronger by its armour alone: see the records). A Mech Bay costs 100 ore, and a Mech that took twenty-one
Maulers -- 3,150 ore of tanks -- decided matches on its own while the armies round it looked
on. So the whole Mech was cut to an army's measure (`MechParts.HullScale` 0.55 and `GunScale`
0.28): every frame's hull, and with it the shield, the nanites and the gantry's quiet repair, to 55%,
and every gun's damage to 28%. Damage was cut harder than hull: it still takes a beating like
a war machine but no longer erases a squad in seconds, and a fight between the two Mechs lasts
long enough for the armies round them to tip it. That is measured, not guessed: `MechTrials`'
duel (Editor/MechTrials.cs) stands a Mech with no upgrades on a flat, open corridor of the
default map and sends N Maulers or N Troopers at it from 55 m, beyond the reach of most of its
guns, fought to the end, bisecting for the smallest N that kills it, each fight on a freshly
loaded map. Over twelve drawn designs that is **6.3 Maulers** on average (4-8 by design: a
light frame on legs or a grav skirt falls to four or five, a heavy frame on tracks to eight; a
second pass gave 6.4) and **10.2 Troopers** (7-13; bisected to two, so up to one high). It took two passes: hull 45% and damage 24%
was a little too weak (5.0 Maulers), 55% and 32% a little too strong (7.2). Every upgrade at
its top takes six designs from 5.2 to 8.2 Maulers (1.59x) and from 9.2 to 16.3 Troopers
(1.78x): three tanks or seven rifles more. At the old prices (2,600 ore) that was a sixth of
what the ore buys of either, so the upgrades were repriced with the Mech: all of them now cost
900, about twice what they add, as before the cut. In matches the armies now decide: in two AI evaluations on the cut (20 matches each
against the four scripted players) the AI won 19 of 20 both times and lost none (the
twentieth both times the macro player's hardest seed, which ran to the time cap with the
scripted side's army gone), the Mechs made 0-34 kills a match where they had made 40-159,
the scripted side's Mech fell in 15 and 18 of the 20, and most of the macro player's games
ended at 9-11 minutes instead of running to the cap with its Mech holding its bay.

Before that cut a bare Mech was tuned to be worth 20-25 Maulers or 30-40 Troopers: over twelve
designs **21 Maulers** (20.7: 16.8 for the first six, lighter designs, 24.5 for the other six,
mostly heavy frames) and **40 Troopers** (36.8 and 43), each fight on a freshly loaded map, on
the rules above that make an army count (before them, fought one after another on one site:
21 and 36). In that earlier run the Flame
Tower's designs took 29-45 Troopers. Adding it reshuffled what the generator draws, and the first survey after it found
the arm flamer overtuned against a crowd: every design above 45 Troopers carried it, one at
86 (a heavy frame on a grav skirt with the flamer, a rotary cannon and two launchers), so it
does less to infantry now and plays a narrower cone. The spread is what the parts are for: a
light frame on a grav skirt is a raider that a tank company can bring down; a heavy frame
on tracks with a mortar and a flamer holds off a battalion of rifles. It took six rounds
to land, each a full re-run: the first cut was far too strong against infantry (70-110
Troopers), because splash and anti-infantry bonuses compound against a crowd -- so every
weapon now does much less to light targets than to heavy ones, a railgun slug loses a
third of its punch through each body it passes and stops after four, and the Arachnid's
range bonus came down from 12% to 8%. A duel site with 9 m of relief measured the
terrain rather than the Mech (a Mauler's shell flies almost flat, and a rise eats it), so
the trial now looks for flat ground the whole way. And fixing two things that made the
Mech *worse* than it should have been -- its flamer reached 12 m, less than a rifle, and
never fired; its arm guns held targets outside the torso's arc -- made it stronger again,
and the numbers came down a final notch after. Upgraded, it grows: every upgrade at its top (2,600 ore)
takes it from 17 to 26 Maulers and from 37 to 61 Troopers on six designs -- nine tanks or 24
rifles more, about half what that ore buys of either (41 Maulers and over 100 Troopers before
the round above made an army count; the first cut of the upgrades, +15% a level and a
cheaper second hardpoint, was worth more still). The duel is the
open field; in play a Mech is worth more, most of all at home. With its own AI kiting what
it outranges, the bay's tower beside it and the gantry mending it between waves, a Mech
holding its base in the AI evaluation took 65-168 kills before the match ran out, and in seven of
the nine matches that ran to the cap the defending Mech still stood. The gantry was
slowed for that (a Mech back at 38% is now whole in about a minute, not under twenty
seconds), and the opponent AI learned not to feed one: bring enough, and bring your own. In the
latest run three of the four matches that reached the cap still ended with the defender's
Mech standing (128-146 kills), but the opponent's Mech fell in 13 of the 20.

**Physics.** A tracked Mech rides on its tracks: the hull settles onto the ground under both
runs, bridging the small bumps, and it steers for its path like a heavy vehicle, easing into a
turn and out of it. (It used to snap to four ground samples and rock and bob as it drove like a
tumbler toy, and on a side slope it leaned the wrong way, so its uphill track sank into the
hill -- measured over the same routes, a track was more than 5 cm into the ground in 92% of
frames and up to 1.6 m deep; now never more than 5 cm. Its roll rate is about half what it was
and its heading no longer swings back and forth about once a second.) A Mech wades through a wood knocking the trees over ahead of it (and one that
comes down in a wood throws the trees under it outward as it lands, so none stands through
it), crushes
boulders, and presses fallen trunks into the ground. Every footfall kicks up dust (or
water), leaves a footprint and sends a ripple through the grass; heavy blasts throw the
infantry round them off their feet. It lands in a burst of dust that flattens the grass for
fifty metres and hurts whatever it lands beside; it dies on its feet: the killing blow
breaches its reactor, and for about two seconds it shudders and sags under crawling blue arcs,
venting burning fuel, its hull glowing from within and lurching as its ammunition cooks off while
the reactor's hum climbs to a scream; then the core goes -- the brightest flash of a match, a
column of fire rising into a cap of smoke, a wall of dust, the grass laid flat for a hundred
metres -- the torso heaved off the waist, the guns torn away burning, the legs buckling. It burns
for forty seconds while what is left of its ammunition goes off.

![A four-legged Mech on a ridge above a lake, over the burning, charred wreck of a Mauler it has just destroyed, with fallen infantry behind it](mech_ridge.jpg)

**Sound.** Every footfall is a heavy steel plate meeting the ground -- a low punch, a crunch
of stones and the leg ringing -- with a servo whine as the leg swings. The guns are built the
way the Mauler's is, from real recordings in the CC0 Free Firearm Sound Library: the
autocannon from a 1917 rifle, the rotary cannon from a PPSh, the mortar from a 12-gauge an
octave and a half down with a steel tube ringing in it, each with a falling thump under the
crack and the report rolling away; the laser, the missiles and the railgun lay Kenney's CC0
sci-fi sounds over a real muzzle crack. The drop is heard coming -- a spacecraft engine
and retro-rocket thrusters swelling for several seconds before touchdown -- and it lands with a
crash of plate and rock under a long thump. A tracked Mech gets the tanks' engine and track
voices, and every message on the comms comes with a radio chirp. Measured, like the rest of
the game's sound, so it carries on a laptop speaker: footfalls centre at 220-320 Hz, the
autocannon at 300-430, the rotary cannon at 800-1,100, the railgun at 700-930, the laser at
2.5 kHz, and the mortar at 155 Hz with 55-59% of its energy under 120 Hz -- the same family
as the Mauler's cannon (158-192 Hz, 41-58%), the deepest sounds in the game.
