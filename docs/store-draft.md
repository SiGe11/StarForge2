# Store page text (itch.io, unpublished)

The text for the game's itch.io page, true to version 0.1.0 (2026-12-23). **Nothing here is
published yet, and there is no page.** The lore's voice is used where the text speaks of the world (written
to `docs/lore/starforge-lore.md`, section 13). Where it speaks of the game, the text is plain.
Before each use, re-check it against the README. It promises nothing that is not in the game.
How to put it up, step by step: [releasing.md](releasing.md).

## The page's fields

| Field | Value |
|---|---|
| Title | Quenchstone |
| Project URL | `quenchstone` |
| Kind of project | Downloadable |
| Release status | In development |
| Pricing | **No payments** (never "$0 or donate": the game is never sold) |
| Genre | Strategy |
| Tags | real-time-strategy, base-building, singleplayer, mechs, sci-fi, artificial-intelligence, 3d, unity |
| Platform | macOS (Apple silicon) |
| Languages | English |
| Inputs | Keyboard, mouse |
| AI disclosure | Yes: graphics, sound (the intro clip's), text, code |
| Cover | cut from `Assets/StarForge/UI/Art/keyart.jpg` |
| Screenshots | `docs/battle.jpg`, `docs/mech_duel.jpg`, `docs/grove_fire.jpg`, `docs/base.jpg`, `docs/overview.jpg` (all from the game; the trees are from before 2026-12-23) |

## Short description

A real-time strategy game against an opponent that studies how you play and remembers you from one
match to the next. Your soldiers and your Mech act on their own judgement, on a frontier world that
burns, falls and remembers the fight.

## Long description

**Vesper was a farm-world, emptied a century ago. Its seams of teal ore all run back toward one
origin, and the surveyors say the Starforge, the first hearth, lies at the end of them.** Four
wings of one Host have landed to claim it, under one oath, and no living person has seen what
they are fighting over. You command a field for the Blue Wing. The officer across it is served by
a staff that studied you in peacetime and amends its file on you after every engagement.

**An opponent that reads you.** The AI sees only what its own units see, gives orders through the
same commands you do, and is held to a limited number of actions a minute: about 90 on Recruit,
180 on Veteran, 330 on Commander. It scouts and works out whether you are rushing, raiding,
turtling, expanding or teching, then picks a plan against it. It keeps what it learned for the
next match. If you change how you play, it notices.

**Soldiers who fight like soldiers.** You give the orders; your people decide how to carry them
out. Rounds miss and cover stops them. Friendly fire is on, so guns hold while a friend is in the
line. Squads move in two halves, one covering the other. The wounded are dragged to a field
hospital. Diggers answer to their guild, not to you: you peg out a site and a Digger comes to
raise it.

**A knight and a core.** Each side may raise one Mech Bay. Seven minutes after it stands, the
knightly orders in orbit send down a Mech, a war machine seven to nine metres tall, built from a
random draw of parts and worth a company of tanks. It is not yours to command. Its knight belongs
to one of eight orders, has a temper of his own, judges your deserters and tells you what he sees.
Destroy the enemy's bay before the drop, and theirs never comes.

**A world that keeps the fight.** Every match is fought on a new map. Trees burn and fall with the
wind, structures break into pieces, blasts leave craters, and the ground shows where the tanks
went. About one map in three is fought at night: at vespers a bell rings and the camps light their
lamps. On the Night of the Quenching nobody fires until lauds. On some maps the last twin house of
Vesper stands between the lines, and nobody fires on it.

**What there is to play.** Skirmish against the AI in three grades, or two AIs to watch. A Season of
nine engagements against the same officer, with your veterans going on beside you. And the start
of the campaign, *Keep the Ninth*: the prologue, which teaches the game as you play it, and the
first four fields. Over twenty units across infantry, armour, aircraft and the Biolab's bred
creatures, with an Armory and Mech Bay upgrades.

**Where it stands.** This is version 0.1, made by one developer. The rest of the campaign,
multiplayer and a Windows version are not made yet.

**Free, and never for sale.** There is nothing to buy in it and nothing to donate to. The source
is public on [GitHub](https://github.com/SiGe11/StarForge2), for any noncommercial use.

**What you need.** A Mac with Apple silicon and macOS 12 or later. The game was tuned on a MacBook
Neo with 8 GB of memory.

**Opening it the first time.** The game is not signed with a paid Apple certificate, so macOS stops
it once. Try to open it, then go to System Settings, Privacy & Security, and click *Open Anyway* (on macOS 12: System Preferences, Security & Privacy).
`Read me.txt` in the download has the steps.

**Your data.** Saves and the opponent's memory of you stay on your Mac. There is no account and
no server.

**Made with AI tools.** The game's code and in-game text were written with an AI model (Claude) under the
author's direction. Some of its pictures were made with image and video models (mostly Google Gemini): the title
art, the short intro made from it with its sound, the opponent's portraits, the Chronicle's plates, the
orders' standards, the command-card emblems and some surface textures. The 3D models and
animations, the scanned ground and plants, the music and every sound in a match were not generated: they are our own
work or free-licensed work by others, credited in the game. Nothing is generated while you play.

**Checking the download.** SHA-256 of the zip: *paste the line from `Builds/release/SHA256SUMS.txt`*.

## Five feature lines

- An AI opponent that scouts you, reads your style, changes its plan, and remembers you next match.
- Soldiers, workers and an allied Mech that act on their own judgement under your orders.
- One Mech a side, dropped from orbit seven minutes after its bay stands; kill the bay first and
  it never lands.
- A new battlefield every match, with fire, wind, felled trees, craters and night maps.
- A frontier world under one oath, whose lore sets the rules: truces, sanctuaries, oaths and the
  names inside a soldier's iron.

## The repository's description

For GitHub, when the page is up (the author sets it; the one there now still says "open source",
which the licence is not):

> Quenchstone: a real-time strategy game whose opponent learns how you play. Free for macOS, source available.

Topics: remove `open-source-game`; the others stay. Website: the itch.io page.

## Facts to keep true

- Platforms: macOS (Apple silicon) now; Windows planned, not built.
- Modes: skirmish, a Season of nine engagements, AI-vs-AI observation, the campaign's prologue
  and first four fields. No multiplayer (README, "Scope, honestly").
- The oldest macOS it starts on (12) is what the app's `Info.plist` asks for. It was only run on the
  author's Mac.
- No frame rate is promised: the records are from before the new trees (`docs/measurements.md`).
- Money: none, in any form, without the author's word (`CLAUDE.md`, "Always free, never sold").
