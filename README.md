# Quenchstone

A real-time strategy game against an opponent that reads you and remembers you. You raise a
base on a frontier world, send out soldiers who think for themselves, and call one war machine down from
orbit, across the field from an officer whose staff has studied how you play. For Macs with Apple
silicon, free and never for sale.

**What sets it apart**

- **The opponent studies you.** It sees only what its units see, gives orders through
  the same commands you do at a capped rate of actions a minute, scouts, decides whether
  you are rushing, turtling, raiding or teching, and picks a plan against that. Between
  matches it keeps a file on how you play and opens the next one with it
  ([The opponent AI](docs/ai.md#the-opponent-ai)).
- **Your people act on their own judgement.** Soldiers take cover, miss, hold fire while a
  friend is in the line, and get wounded and carried to a field hospital; Diggers answer to
  their guild and raise the sites you peg out ([Tactical combat](docs/gameplay.md#tactical-combat)). Each
  side may call down one **Mech** from orbit, a war machine worth a company of tanks built
  from a random draw of parts, piloted by a knight with a temper and an order of his own.
  It fights beside you, not under you, and tells you what it sees ([Mechs](docs/mechs.md#mechs)).
- **The lore is in the rules.** Night maps with vespers and a night truce, a twin house
  nobody may fire on, iron that carries the names of those who wore it: the world's canon
  ([docs/lore](docs/lore/starforge-lore.md)) decides what the game does
  ([The world](docs/gameplay.md#the-world)).
- **The ground keeps the fight.** A new map every match; trees burn and fall in the wind,
  structures come apart into pieces, blasts leave craters and scorch, and the grass
  shows where the tanks went ([How it is built](docs/building.md#how-it-is-built)).

**State.** Single player against the AI on macOS (Apple silicon): a skirmish, a Season of
nine engagements against one officer, a tutorial and the first four fields of the campaign,
or two AIs to watch. The rest of the campaign, multiplayer and a Windows build are planned ([Scope, honestly](#scope-honestly)). What each version
brings is in the [changelog](CHANGELOG.md). **There is no download yet:** version 0.1.0 is being made ready for
itch.io, and until its page is up you build the game from source (below).

**Try it.** Open the folder in Unity **6000.7.0f1**, open
`Assets/StarForge/Scenes/Battlefield.unity`, press Play, choose **Skirmish** and
**Deploy**. For a standalone app, **StarForge ▸ Build macOS Player (Apple silicon)**
writes `Builds/Quenchstone.app` ([Quick start](#quick-start)).

**How it is made.** One developer makes it, in Unity 6; its source is public ([Licence](#licence)). Claude writes the code under the author's direction; the author owns
the design calls, the testing and the sign-off. The process, its checks and what went
wrong along the way: [docs/making-of.md](docs/making-of.md). Some pictures players see
(the key art, the opponent's portraits, the Chronicle plates, the intro clip and a few
textures) were made with an image model; the full list is in
[docs/generated-content.md](docs/generated-content.md) and [THIRD-PARTY.md](THIRD-PARTY.md).

**The development system.** The game is built by several Claude Code sessions working at
once, one feature each, in one working tree with one open Unity Editor. The usual way to
run agents in parallel, a separate copy of the code for each, does not work for a Unity
project, so the author designed a setup that does:

- **A job queue in front of the Editor** (`Tools/queue.py`). Sessions submit their steps
  (compile, play, run a trial), and the queue runs them one at a time. A script change is
  compiled offline when it is submitted, applied when its turn comes, and rolled back if
  it breaks the Editor's compile.
- **Knowledge that arrives when it is needed.** Each code area keeps its own rules and
  measured targets in a `CLAUDE.md`, and a hook injects them the first time an agent
  touches that area. Procedures such as verifying a change, benchmarking or committing
  live in skills that load on demand.
- **"Done" means proven.** Every change is checked against a target named before the
  edit: a play-mode trial, a measured benchmark on the built game, or an AI evaluation.
  Larger changes then go to a read-only reviewer agent.
- **Each session commits only its own work.** A hook records every edit, and the commit
  tool builds the commit in a private git index, even inside a file another session also
  changed.
- **Rules enforced by tools, not by prompts.** The licence check runs in CI, and the
  permission settings block or question the git commands that could undo a peer's work.

How it fits together and why: [docs/making-of.md](docs/making-of.md) and
[.claude/README.md](.claude/README.md).

**Read on:** [Playing](docs/gameplay.md) (world, menus, controls, units, combat) ·
[Mechs](docs/mechs.md) · [The opponent AI](docs/ai.md) · [How it is built](docs/building.md) ·
[MacBook Neo tuning](docs/performance.md) · [Measurement records](docs/measurements.md) ·
[Where it came from](#where-it-came-from) · [Third-party assets](#third-party-assets) ·
[Scope, honestly](#scope-honestly)

The game was called StarForge until 2026-12-04, when it took the name of the lore's ore,
quenchstone (several other games are called Starforge); the repository, the `Assets/StarForge`
folder, the code's namespaces and the editor menu keep the old name. In the world, the
Starforge is still the first hearth.

It is built in **Unity 6 (URP)** and tuned for the **MacBook Neo** (Apple A18 Pro,
5-core GPU, 8 GB unified memory, 2408×1506 display): terrain, navigation, materials,
effects and UI are done with Unity's own tools.

![The battlefield from above: scanned ground and cliffs, groves, a lake with reed beds, a burned-out grove and the ore fields](docs/overview.jpg)

The look starts from real surfaces and derives the rest. The ground, the cliffs,
the rocks, the trees, the shrubs and the ferns are photo-scanned (CC0 scans from
Poly Haven; the plants baked down to game size in Blender), the recorded sounds
come from Kenney's CC0 packs and OpenGameArt, the animals are Quaternius's
animated models and the music is CC0 tracks from OpenGameArt; the buildings are
built in Blender by script, and the flame and hull textures and the ambience are
made in Python. The ground grows its own grass and pebbles from
the terrain's splat weights and remembers where the fighting happened; the sun
casts drifting cloud shadows; mist collects in the low ground; units are worn
metal under a shader that finds their bevels by curvature rather than by a
hand-painted map; buildings print themselves into existence and come apart into
pre-cut pieces; and explosions throw lit debris that bounces off the terrain
behind a ring that bends the picture; wolves and foxes roam the meadows, flocks of
songbirds feed on the open ground and eagles soar in circles overhead, all fleeing the
fighting and the fires, and the music moves with the match. Played as a match
actually runs -- vsync on, 60 Hz -- it holds ~42 fps on the Neo's *High* preset -- the full
shadow distance and ground cover it had before the Mechs, at a render scale of about 0.76 -- and
about as much with Mechs fighting on screen (35 is the bar, and every frame it can spare above
that goes into a sharper picture).

![A base on the stony dirt, Diggers at the teal ore, birches and flowering shrubs behind](docs/base.jpg)

![A fire running along the lake shore: flame tongues through the spruces and the reed beds, charred trunks glowing in the cracks, smoke leaning with the wind](docs/wildfire.jpg)

![A flock of songbirds feeding on open ground beside an ore seam](docs/birds.jpg)

*The five pictures below come from the built game on the Ultra preset at full render scale, 2400×1500.*

![Red's tanks and infantry meet Blue's at the lake shore, shells bursting and gun smoke rolling over the reeds](docs/battle.jpg)

![A red four-legged Mech advancing on Blue's tanks across cratered ground, a tracer round climbing toward it](docs/mech_duel.jpg)

![The red Mech standing over its own Foundry and Mech Bay on a hilltop, smoke from the guns below it](docs/mech_assault.jpg)

![A grove on the lake shore burning: flames through the canopy, the reeds below](docs/grove_fire.jpg)

![The blue base on fire: flames on the Foundry and the Bunkhouse, Diggers at the ore beside them](docs/base_fire.jpg)

## Quick start

1. Open this folder with Unity **6000.7.0f1**.
2. Open `Assets/StarForge/Scenes/Battlefield.unity` and press Play.
3. Press any key at the title, choose **Skirmish**, pick an opponent in *Operation setup* and **Deploy**.

Everything generated (render pipeline, materials, prefabs, the map scene) can be
rebuilt from the **StarForge** menu; **StarForge ▸ Build All** runs every step in order.

## Documentation

| Page | What is in it |
|---|---|
| [Playing Quenchstone](docs/gameplay.md) | The world and its lore in the rules, the menus, the controls, every unit, and how a firefight is decided. |
| [Mechs](docs/mechs.md) | The Mech Bay, the Mech's parts, its pilot, how it fights and how it dies. |
| [The opponent AI](docs/ai.md) | What the opponent sees, how it reads you, how it picks a plan and what it remembers between matches. |
| [How it is built](docs/building.md) | The project's layout, the generators, the release build and what it protects. |
| [Making a release](docs/releasing.md) | How a public download is built, checked and put up. |
| [MacBook Neo tuning](docs/performance.md) | How the game holds its frame rate on the 8 GB MacBook Neo, and what each setting costs. |
| [Measurement records](docs/measurements.md) | Dated measurements, A/B histories and evaluation tallies behind the rules in the area notes. |

## Where it came from

Quenchstone grew out of an earlier game that is also our own work, made the same way (by
the same author, with Claude): a from-scratch C++ and Metal RTS for Apple silicon, no engine and no dependencies, just
`make`. It had the same skeleton (base building, ore, tanks and
infantry, a fog-of-war minimap, a terraced procedural map) and the first version of the
adaptive opponent, but hand-written rendering and procedural placeholder models. This
Unity rebuild carried its rules and AI over faithfully and replaced everything else.
The old one is the legacy project; it is not maintained and nothing here depends on it.

![The legacy C++/Metal prototype: a blue base ringed by tanks and infantry on a terraced green map, a red scout party at the bottom edge, minimap bottom left](docs/legacy_cpp_metal.jpg)

## Licence

**Quenchstone is free and always will be: it is never sold** (the author's decision, 2026-12-22).
The source is public, but the licence is not an open-source one, because it does not let anyone
use the game commercially:

- **Code:** [PolyForm Noncommercial 1.0.0](LICENSES/PolyForm-Noncommercial-1.0.0.md).
- **Our own art, sound, lore and documents:** [CC BY-NC 4.0](LICENSES/CC-BY-NC-4.0.txt). Credit
  "Quenchstone by Simon Gergely" and say what you changed.
- **Work by other people** keeps its own terms (below).

So you may play it, read it, change it and share it, free of charge. [`LICENSE`](LICENSE) says which file falls
under which. Versions published before this licence (December 2026) stay under MIT for whoever has them.

## Third-party assets

Everything committed here is free to **redistribute**, not merely free to use:
the repository is public. The third-party art and audio are CC0 (public domain
dedication — credited here anyway, because the people who made them deserve it),
but for one CC BY 4.0 source, 100STYLE's motion capture (credited below);
the pictures the author made with an image model (each listed in THIRD-PARTY.md)
are the project's own;
the three font families are OFL 1.1 and Apache 2.0, whose licence texts travel with
them in [`LICENSES/`](LICENSES). [**THIRD-PARTY.md**](THIRD-PARTY.md) is the full
register: every source, its author, its licence, and which committed file came
out of it.

- **Poly Haven** (polyhaven.com): the ground scans *Coast Sand Rocks 02*, *Forest
  Ground 04*, *Aerial Rocks 02* and *Coast Sand 01*; the rock scans *Rock Moss
  Set 01*, *Rock Moss Set 02* and *Boulder 01*; and the plant scans *Island Tree
  01*, *Fir Sapling Medium*, *Jacaranda Tree* and *Fern 02* by Rob Tuytel and Rico
  Cilliers, *Tree Small 02* by Rico Cilliers, and *Searsia Burchellii* and
  *Searsia Lucida* by James Ray Cock and Jenelle van Heerden; and the day sky,
  *Kloofendal 48d Partly Cloudy (Pure Sky)* by Greg Zaal with sky edits by
  Jarod Guest, which the steel and the lake reflect.
  `Tools/fetch_assets.py` records each one's authors and real-world size in
  `Art/Source/polyhaven/manifest.json`.
- **Kenney** (kenney.nl): *Sci-Fi Sounds*, *Impact Sounds* and *Interface Sounds* (the
  Mech's footfalls, hydraulics, launches, lasers and drop are built from the first two).
- **Quaternius** (via opengameart.org): *Animals Pack* and *Animal Pack Vol. 2* (wolf,
  fox, eagle, songbird); (via itch.io) *Easy Animated Enemy Pack* and (via opengameart.org) *Farm Animals Pack*
  (the rigs and animation cycles of its spider, frog, wasp and cow, which the Biolab's Skitter,
  Spitter, Razorwing and Gorehorn move on; their bodies are our own, built in Blender by script), and
  *Universal Animation Library* (via opengameart.org), one of the soldiers' falls.
- **KayKit** (Kay Lousberg, via itch.io): *Character Animations*, the skeleton and the motion of the
  legs and trunk under the rigged soldier.
- **100STYLE** by **Ian Mason** (<https://www.ianxmason.com/100style/>), motion capture under
  [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/): the soldiers' crouched, backward and sideways steps.
  Changed: single step cycles cut out and looped, moved onto our skeleton, the stride lengthened, only legs and hips kept.
- **Blender Studio** (blender.org): *Human Base Meshes* (its *Body Female - Stylized* by Julien Kaspar), the body
  of the field celebrant on night maps (her alb, sleeves, cord, veil and lamp made in Blender), and its
  *Body Female - Realistic* by Dan Ulrich, whose head and hands, reshaped into five different women, the
  field celebrants and the vigil-sister of the kept twin house wear (their vestments, kit and clips are ours);
  three more, reshaped, are the campaign's soldiers out of their iron (clothes and kit ours).
- **Freesound**: *Short Church Bell Ring with Rural Ambience & Birds* by TSP-Talk (the vespers bell) and
  *Humming in A Minor* by xkeril (the chant at the Quenching), both CC0.
- **JangaFX** (jangafx.com): the EmberGen simulations *Small Camp Fire* and *Ground
  Explosion* from their free VDB library, rendered in Blender into the fire and
  explosion flipbooks.
- **OpenGameArt** music: *At Home* by wolfgang, *First Light Particles* by yoiyami,
  *Contemplation* by Joth, *Peaceful Forest* by Samza, *Calm Ambient 1 (Synthwave 4k)*
  by cynicmusic and *A Place I Call Home* (JRPG Pack 4 Calm) by Juhani Junkala (the
  calm set); *Insistent*, *Pressure* and *Menace* by yd (tension); *Battle Theme A* by
  cynicmusic, *Determined Pursuit* and *QaziJamJam* by Emma_MA and *Epic Boss Battle*
  (Boss Battle Music) by Juhani Junkala (combat).
- **OpenGameArt** recorded sound the weapons (the Mech's included) and felled trees are built from: *The
  Free Firearm Sound Library* by Ben Jaszczak, Brian Nelson, Kevin Heras and
  Matthew Nanney (every gun recorded from beside the shooter and again at a
  distance), *tree chop fall thud* by kheetor, *Tree Creaking* by AntumDeluge
  (from a sample by Department64), and *100 CC0 metal and wood SFX* and *75 CC0
  breaking / falling / hit SFX* by rubberduck.
- **Fonts**: *Inter* by the Inter Project Authors (SIL Open Font License 1.1),
  *Roboto Mono* by the Roboto Mono Project Authors (Apache License 2.0) and
  *Cinzel* by the Cinzel Project Authors, Natanael Gama (SIL Open Font License 1.1;
  the HUD's headings).
- **Agent skill text** (read by Claude Code sessions, not part of the game): the Blender 5.x API table from
  *blender-skills* by EL4CTEO, and the headless-Blender pitfalls and the rules for trusting a check from
  *scripting-blender-scenes* by aaddrick, both MIT, in `.claude/skills/blender-scripting/references/`
  beside their licences.

`python3 Tools/fetch_assets.py` downloads them into `Art/Source/` (ignored by
git, checked against Poly Haven's published md5s); the packers turn them into
what is committed under `Assets/`. `python3 Tools/check_licences.py` re-checks
every source page against the register, and fails if an image, model, font or
sound under `Assets/` is not accounted for by it.

## Scope, honestly

- Today: single player against the AI (a skirmish, a Season of nine engagements, the
  campaign's tutorial and first four fields) or AI vs AI. The Season, the service record and the AI's memory of you are saved.
- Planned, not built yet: the campaign's other 22 levels (designed:
  [docs/campaign](docs/campaign/campaign-design.md)), multiplayer including 2 v 2, and a Windows build. The rest of the author's ideas are in
  [docs/backlog.md](docs/backlog.md).
- Soldiers, creatures and wildlife are skinned and play crossfaded clips, and the
  Mech and the Ironclad walk by IK, but a soldier plays one clip at a time: one
  layer, no blend trees, no upper body aiming over the legs. Machines move only by
  their rigid parts.
- The AI's learning is per machine and per player profile file; there is no
  trained neural network — the opponent model is Bayesian inference and the
  strategy layer a contextual bandit, as in the original.
