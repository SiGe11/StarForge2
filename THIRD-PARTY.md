# Third-party assets

This repository is public (`github.com/SiGe11/StarForge2`), so everything
committed to it has to be free to **redistribute**, not merely free to use. Art and
audio must be **CC0, CC BY** (attribution only, allowed since 2026-11-24) **or CC BY-NC**
(noncommercial, allowed since 2026-12-22, because the game is free and never sold); that rules out
every CC licence with -SA or -ND, the Unity Asset Store and Fab EULAs, CGTrader's royalty-free
licence, Mixamo and "free for personal use", however generous they sound. CC BY and CC BY-NC are for art and
audio only, never code. Such an asset is credited by author, title, source, licence and what we
changed, here, in the README and on the game's Credits page. Today the art and audio here are
CC0 but for one CC BY source (100STYLE, the soldiers' steps); it, the three font families (Inter, Roboto Mono, Cinzel) and the MIT text in the Blender skill carry the only attribution obligations we have.

The project's own code is under PolyForm Noncommercial 1.0.0, and its own art, sound and writing under
CC BY-NC 4.0 ([LICENSE](LICENSE), © Simon Gergely; versions published before that change were MIT).
That covers what we made; everything below keeps the terms of whoever made it,
which is what this register is for. Every entry was checked against its source
page — `python3 Tools/check_licences.py` re-checks them against the live sources,
and fails if a committed asset is not on this list.

| Licence | What it obliges us to do | Text |
|---|---|---|
| CC0 1.0 | Nothing. Credit is given here anyway, because the people who made these deserve it. | [LICENSES/CC0-1.0.txt](LICENSES/CC0-1.0.txt) |
| CC BY 4.0 | Credit the author, name the licence, link the source and say what was changed. | [LICENSES/CC-BY-4.0.txt](LICENSES/CC-BY-4.0.txt) |
| SIL OFL 1.1 | Ship the licence text with the font; don't sell the font on its own; don't release a modified copy under the original name. We do none of those. | [LICENSES/OFL-1.1-Inter.txt](LICENSES/OFL-1.1-Inter.txt), [LICENSES/OFL-1.1-Cinzel.txt](LICENSES/OFL-1.1-Cinzel.txt) |
| Apache 2.0 | Ship the licence text and keep the copyright notice. | [LICENSES/Apache-2.0.txt](LICENSES/Apache-2.0.txt) |
| MIT | Keep the copyright and permission notice with every copy. | [.claude/skills/blender-scripting/references/LICENSE-EL4CTEO.txt](.claude/skills/blender-scripting/references/LICENSE-EL4CTEO.txt), [.claude/skills/blender-scripting/references/LICENSE-aaddrick.txt](.claude/skills/blender-scripting/references/LICENSE-aaddrick.txt) |

`python3 Tools/fetch_assets.py` downloads the sources into `Art/Source/`, which
git ignores; the packers listed in each table turn them into the files committed
under `Assets/`. The fonts are the exception — they are committed as they were
downloaded.

## Poly Haven — CC0 1.0 (<https://polyhaven.com/license>)

Scanned ground and rock, packed by `Tools/blender/pack_textures.py` and
`Tools/blender/build_rocks.py`, and one photographed sky, packed by
`Tools/blender/pack_sky.py`. `Art/Source/polyhaven/manifest.json` records each
asset's authors, licence and real-world size; `Art/Models/rocks.json` records
which scan each rock came from.

| Asset | Author(s) | Becomes |
|---|---|---|
| [Coast Sand Rocks 02](https://polyhaven.com/a/coast_sand_rocks_02) | Rob Tuytel | `Art/Textures/Terrain/meadow_ch.png`, `meadow_nrm.jpg` (the layer grass grows on) |
| [Forest Ground 04](https://polyhaven.com/a/forest_ground_04) | Rico Cilliers, Rob Tuytel | `Art/Textures/Terrain/dirt_ch.png`, `dirt_nrm.jpg` |
| [Aerial Rocks 02](https://polyhaven.com/a/aerial_rocks_02) | Rob Tuytel | `Art/Textures/Terrain/cliff_ch.png`, `cliff_nrm.jpg` |
| [Coast Sand 01](https://polyhaven.com/a/coast_sand_01) | Rob Tuytel | `Art/Textures/Terrain/sand_ch.png`, `sand_nrm.jpg` |
| [Rock Moss Set 01](https://polyhaven.com/a/rock_moss_set_01) | Kless Gyzen | `Art/Models/SF_SCAN_BOULDER_E/F.fbx`, `SF_SCAN_CRAG_A.fbx`, `SF_SCAN_SHELF_A.fbx` + `Art/Textures/Rocks/rock_moss_set_01_*.jpg` |
| [Rock Moss Set 02](https://polyhaven.com/a/rock_moss_set_02) | Kless Gyzen | `Art/Models/SF_SCAN_BOULDER_A–D.fbx` + `Art/Textures/Rocks/rock_moss_set_02_*.jpg` |
| [Boulder 01](https://polyhaven.com/a/boulder_01) | Rico Cilliers | `Art/Models/SF_SCAN_CRAG_B.fbx` + `Art/Textures/Rocks/boulder_01_*.jpg` |
| [Rocky Trail](https://polyhaven.com/a/rocky_trail), [Cliff Side](https://polyhaven.com/a/cliff_side) | Amal Kumar; Dario Barresi, James Ray Cock, Jenelle van Heerden | fetched as spares, nothing committed |
| [Kloofendal 48d Partly Cloudy (Pure Sky)](https://polyhaven.com/a/kloofendal_48d_partly_cloudy_puresky) | Greg Zaal; sky edits by Jarod Guest | `Art/Textures/sky_day.exr`, the day sky that steel and water reflect and that lights the shade. Changed by `Tools/blender/pack_sky.py`: the 2k picture turned so its sun stands where the game's does, the sun itself clamped out (the game's own sun is the light), its colours kept, scaled, the half below the horizon painted the ground's colour, reduced to 1024 x 512. `Scenes/Battlefield/ReflectionProbe-0.exr` is Unity's bake of it |

## Poly Haven plants — CC0 1.0 (<https://polyhaven.com/license>)

Scanned trees, shrubs and a fern, baked into the game's plants by
`Tools/blender/bake_tree_sprays.py` (the fern by `bake_scanned_flora.py`): each
scan's trunk decimated with its own UVs and bark photograph (the fir's stem made
thicker), and its twigs composed into nine leaf sprays rendered onto a sheet (the
fern's fronds one to a tile) (`Art/Textures/Leaves/scan_<KIND>_col.png`, `_nrm.png`,
`_bark.jpg`) plus a card layout (`Tools/blender/scanned/<KIND>.json`, also
derived from the scan), which `Tools/blender/scanned_flora.py` turns into the
models. The procedural plants in `build_flora.py` remain as the fallback.

| Asset | Author(s) | Becomes |
|---|---|---|
| [Island Tree 01](https://polyhaven.com/a/island_tree_01) | Rob Tuytel, Rico Cilliers | `TREE_BROAD`: `Art/Models/SF_TREE_BROAD.fbx`, `SF_TREE_BROAD_LOD1.fbx`, `Art/Textures/Leaves/scan_TREE_BROAD_*` |
| [Fir Sapling Medium](https://polyhaven.com/a/fir_sapling_medium) | Rob Tuytel, Rico Cilliers | `TREE_PINE` (fir "a", made slimmer): `SF_TREE_PINE*.fbx`, `scan_TREE_PINE_*` |
| [Tree Small 02](https://polyhaven.com/a/tree_small_02) | Rico Cilliers | `TREE_TALL`: `SF_TREE_TALL*.fbx`, `scan_TREE_TALL_*` |
| [Jacaranda Tree](https://polyhaven.com/a/jacaranda_tree) | Rob Tuytel, Rico Cilliers | `TREE_BIRCH` (the kind keeps its old name): `SF_TREE_BIRCH*.fbx`, `scan_TREE_BIRCH_*` |
| [Searsia Burchellii](https://polyhaven.com/a/searsia_burchellii) | James Ray Cock, Jenelle van Heerden | `BUSH` (the large shrub's shape; the twigs on it are Island Tree 01's): `SF_BUSH.fbx`, `SF_BUSH_LOD1.fbx`, `scan_BUSH_col.png`, `scan_BUSH_nrm.png` |
| [Searsia Lucida](https://polyhaven.com/a/searsia_lucida) | James Ray Cock, Jenelle van Heerden | `BUSH_FLOWER` (shrub "b"): `SF_BUSH_FLOWER*.fbx`, `scan_BUSH_FLOWER_*` |
| [Fern 02](https://polyhaven.com/a/fern_02) | Rob Tuytel, Rico Cilliers | `FERN` (fern "b"): `SF_FERN*.fbx`, `scan_FERN_*` |

## Kenney — CC0 1.0 (<https://kenney.nl>)

Sound packs; `Tools/make_audio.py` copies the effects it uses under game names
and mixes two of them into the energy weapons.

| Pack | Becomes |
|---|---|
| [Sci-Fi Sounds](https://kenney.nl/assets/sci-fi-sounds) | explosions, mining, shields, the laser layer under `bolt_*.wav` / `pulse_*.wav`, and the sources `make_audio.py` builds `blast_*.wav`, `blastbig_*.wav`, `grenade_*.wav` and `engine_heavy.wav` from; for the Mech (`make_audio.py --mech`), the doors slowed into its leg hydraulics (`mech_servo_*.wav`), the thrusters in `mech_missile_*.wav` and `mech_drop.wav`, the lasers in `mech_laser_*.wav` and `mech_railgun_*.wav`, the crunch in `mech_land.wav` and the low engine in `mech_hum.wav` |
| [Impact Sounds](https://kenney.nl/assets/impact-sounds) | metal hits, rock, thuds, the wood thump in `treefall_*.wav`; `knife_*.wav`, `smokepop_0.wav`; the Mech's footfalls (`mech_step_*.wav`), the mortar's tube in `mech_mortar_*.wav` and the stones in `mech_land.wav` |
| [Interface Sounds](https://kenney.nl/assets/interface-sounds) | `Audio/Sfx/ui_*.ogg` |

## KayKit — CC0 1.0 (<https://www.kaylousberg.com>)

Kay Lousberg's [KayKit Character Animations](https://kaylousberg.itch.io/kaykit-character-animations)
(itch.io, free tier 1.1; its details table and its `License.txt`: CC0 1.0). `Tools/blender/build_soldier_rig.py`
takes the Rig_Medium skeleton, moved to the Trooper's proportions, and the motion of its legs, hips, trunk and
head; the Trooper's own model and the rifle holds are ours. The page also asks people not to resell unmodified
copies or claim them as their own (a request beside the CC0, not a term of it; its `License.txt` is plain CC0).
Nothing here does either: this repository holds no copy of the pack, only the clips baked onto our rig, credited here.

| Pack | Becomes |
|---|---|
| KayKit Character Animations | `Art/Models/SF_TROOPER_RIG.fbx` (the skeleton and most of the clips); the same skeleton in `SF_MARKSMAN_RIG.fbx`, `SF_THUMPER_RIG.fbx`, `SF_SCORCHER_RIG.fbx`, `SF_ROCKETEER_RIG.fbx`, `SF_GUNNER_RIG.fbx`; the field celebrants' and the vigil-sister's skeleton (refitted to 1.70 m) and the motion of their legs, hips and trunk from Idle_A, Walking_A, Hit_A, Death_A and Crouching in `SF_CELEBRANT_RIG.fbx` (with the clips), `SF_CELEBRANT_B_RIG.fbx`, `SF_CELEBRANT_C_RIG.fbx`, `SF_CELEBRANT_D_RIG.fbx`, `SF_SISTER_RIG.fbx` (`Tools/blender/build_celebrant_rig.py`), and the same skeleton in `SF_SHIRT_RIG.fbx`, `SF_SHIRT_B_RIG.fbx`, `SF_SHIRT_C_RIG.fbx` (`Tools/blender/build_shirt_rig.py`) |

## 100STYLE — CC BY 4.0 (<https://www.ianxmason.com/100style/>)

*100STYLE*, a motion-capture dataset of styled walking by **Ian Mason** (with Sebastian Starke and Taku
Komura, *Real-Time Style Modelling of Human Locomotion via Feature-Wise Transformations and Local Motion
Phases*, 2022), licensed [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) on the author's page and on
its Zenodo record (<https://zenodo.org/records/8127870>). `Tools/fetch_assets.py --mocap` takes only the
`Crouched` takes out of the archive; the repository holds no copy of them.

**Changed:** one step cycle cut from each of four takes (forward, backward and sideways), its ends blended into a
loop, moved to our soldier's skeleton and leg length, its stride lengthened to his pace, and only the legs and hips
kept; the arms, trunk and rifle are ours (`Tools/blender/soldier_sources.py`, `build_soldier_rig.py`).

| Takes | Becomes |
|---|---|
| `Crouched_FR`, `Crouched_BR`, `Crouched_SR` (and their frame cuts) | the legs and hips of the clips CrouchWalk, CrouchBack, CrouchLeft, CrouchRight, WalkBack, WalkLeft, WalkRight, CrouchWalkAim(L/R), LowPistol, LowPistolFire and LowReload in `Art/Models/SF_TROOPER_RIG.fbx` |

## Quaternius — CC0 1.0 (<https://quaternius.com>)

Animated low-poly animals, via OpenGameArt and itch.io. `Tools/pack_fauna.py` copies the
FBXs; `Tools/blender/build_songbird.py` re-poses and re-animates the perched
bird into a flying one and paints it with a palette texture.

| Pack | Becomes |
|---|---|
| [Animals Pack](https://opengameart.org/content/5-low-poly-animals) | `Art/Fauna/Fox.fbx`, `Songbird.fbx`, `Songbird_palette.png` |
| [Universal Animation Library](https://opengameart.org/content/universal-animation-library) (his own upload; its `License.txt`: CC0 1.0) | the motion of one fall, `Death01`, moved onto the soldier's skeleton: the clip FallBuckle in `Art/Models/SF_TROOPER_RIG.fbx` |
| [Animal Pack Vol. 2](https://opengameart.org/content/animated-animales-low-poly) | `Art/Fauna/Wolf.fbx`, `Eagle.fbx` |
| [Easy Animated Enemy Pack](https://quaternius.itch.io/animated-easy-enemies) (itch.io, "CC0 license"; fetched by `Tools/fetch_assets.py` through itch's free-download flow) | the rigs and animation cycles of its spider, frog and wasp, kept under the bodies `Tools/blender/build_creatures.py` builds on them: `Art/Fauna/Creature_Skitter.fbx`, `Creature_Spitter.fbx`, `Creature_Razorwing.fbx`, the Biolab's creatures (since 2026-12-09 the meshes are ours, the animals' own are not in the files; `Editor/PrefabBuilder.cs` colours them per wing) |
| [Farm Animals Pack](https://opengameart.org/content/lowpoly-animated-farm-animal-pack) (its `License.txt`: CC0 1.0) | the cow's rig and animation cycles, kept under the armoured, tusked body `build_creatures.py` builds on them: `Art/Fauna/Creature_Gorehorn.fbx` (the mesh is ours) |

## JangaFX — CC0 1.0 (<https://jangafx.com/software/embergen/download/free-vdb-animations>)

Fluid simulations made with EmberGen and published as OpenVDB sequences, "licensed
as CC0 (Public Domain)" on the download page and in the `LICENSE.txt` inside each
archive. `Tools/fetch_assets.py --jangafx` downloads them (from the MediaFire links
the page gives); `Tools/blender/render_flipbooks.py` renders them with Cycles into
the game's fire and explosion flipbooks, three passes a frame packed into one
texture (the smoke lit by the sun and by the sky, the fire's own light, and its
coverage), which `SF_Flipbook` relights and composites.
`Tools/blender/flipbooks/<kind>.json` records which simulation frames each sheet holds.

| Simulation | Becomes |
|---|---|
| [Small Camp Fire (free VDB)](https://jangafx.com/software/embergen/download/free-vdb-animations) | `Art/Textures/fx_flame.png` (burning trees, grass, buildings and wrecks; the Mech's flamers) |
| [Ground Explosion (free VDB)](https://jangafx.com/software/embergen/download/free-vdb-animations) | `Art/Textures/fx_explosion.png` (every explosion; its fireball stretch for flare-ups and jets) |

## OpenGameArt — CC0 1.0: music

Copied under the mood they play in by `Tools/make_audio.py`, which also measures
each one's loudness into `Audio/Music/music.json`. WAV sources are Vorbis-encoded
(`Tools/blender/encode_audio.py`) rather than committed raw.

| Track | Author | Becomes |
|---|---|---|
| [At Home (orchestral)](https://opengameart.org/content/at-home-orchestral) | wolfgang | `music_calm_0.ogg` |
| [First Light Particles](https://opengameart.org/content/first-light-particles-–-cc0-atmospheric-pianoambient-track) | yoiyami | `music_calm_1.ogg` |
| [Contemplation](https://opengameart.org/content/contemplation-0) | Joth | `music_calm_2.mp3` |
| [Insistent: background loop](https://opengameart.org/content/insistent-background-loop) | yd | `music_tension_0.ogg` |
| [Battle Theme A](https://opengameart.org/content/battle-theme-a) | cynicmusic | `music_combat_0.mp3` |
| [Peaceful Forest](https://opengameart.org/content/peaceful-forest) | Samza | `music_calm_3.ogg` (lifted x2.2 to the music level) |
| [Calm Ambient 1 (Synthwave 4k)](https://opengameart.org/content/calm-ambient-1-synthwave-4k) | cynicmusic | `music_calm_4.mp3` |
| [JRPG Pack 4 Calm: A Place I Call Home](https://opengameart.org/content/jrpg-pack-4-calm) | Juhani Junkala (SubspaceAudio) | `music_calm_5.ogg` |
| [Pressure](https://opengameart.org/content/pressure) | yd | `music_tension_1.ogg` |
| [Menace](https://opengameart.org/content/menace) | yd | `music_tension_2.ogg` |
| [Determined Pursuit (epic orchestra loop)](https://opengameart.org/content/determined-pursuit-epic-orchestra-loop) | Emma_MA | `music_combat_1.ogg` |
| [Boss Battle Music](https://opengameart.org/content/boss-battle-music) ("Epic Boss Battle") | Juhani Junkala (SubspaceAudio) | `music_combat_2.ogg` |
| [QaziJamJam (orchestral battle theme)](https://opengameart.org/content/qazijamjam-orchestral-battle-theme) | Emma_MA | `music_combat_3.ogg` |

## Blender Studio — CC0 1.0 (<https://studio.blender.org>)

| Source | Author | Becomes |
|---|---|---|
| [Human Base Meshes](https://www.blender.org/download/demo/asset-bundles/human-base-meshes/) bundle v1.4.1 (each asset's licence field: CC0; fetched from `download.blender.org` by `Tools/fetch_assets.py`) | Blender Studio; its *Body Female - Stylized* by Julien Kaspar | the woman's body under `Resources/Celebrant.fbx`, the field celebrant of night maps: centred, scaled to 1.76 m, arms and eyes taken off, the head drawn in under the veil, decimated to a tenth and given a plain colour by `Tools/blender/build_celebrant.py`; the alb, its bell sleeves, the gold cord, the veil and the lamp held in both hands are ours (the same script) |
| [Human Base Meshes](https://www.blender.org/download/demo/asset-bundles/human-base-meshes/) bundle v1.4.1 (each asset's licence field: CC0; fetched from `download.blender.org` by `Tools/fetch_assets.py`) | Blender Studio; its *Body Female - Realistic* by Dan Ulrich | the head (face and neck) and hands of the field celebrants and the vigil-sister, `Art/Models/SF_CELEBRANT_RIG.fbx`, `SF_CELEBRANT_B_RIG.fbx`, `SF_CELEBRANT_C_RIG.fbx`, `SF_CELEBRANT_D_RIG.fbx`, `SF_SISTER_RIG.fbx`, and of three soldiers out of the iron, `SF_SHIRT_RIG.fbx`, `SF_SHIRT_B_RIG.fbx`, `SF_SHIRT_C_RIG.fbx` (their faces reshaped the same way and their clothes, hair and kitbag ours: `Tools/blender/build_shirt_rig.py`): cut out, each face reshaped (jaw, chin, cheek, nose, brow, lips, width) into five different women, decimated, fingers curled and scaled by `Tools/blender/build_celebrant_rig.py`; the vestments (alb, field dress, cord, veil, black stole), the satchel, flask, shoes and lamp, and the kneel, comfort, vigil, drag and the wounded soldiers' clips are ours (the same script and `build_soldier_rig.py`) |

## Freesound — CC0 1.0: recorded sound

Night maps' sounds, built by `Tools/make_audio.py --bells` from the sounds' hq previews (fetched by
`Tools/fetch_assets.py`; each page links CC0 1.0).

| Source | Author | Becomes |
|---|---|---|
| [Short Church Bell Ring with Rural Ambience & Birds](https://freesound.org/s/847110/) | TSP-Talk | `Audio/Sfx/bell_vespers.wav` (the strike and its ring, low-passed against the birds, high-passed under the field's rumble, a dark echo for distance) and `bell_hand.wav` (the same strike nearly an octave up, short) |
| [Humming in A Minor](https://freesound.org/s/685679/) | xkeril | `Audio/Ambience/chant.wav`: overlapping takes, every other a fourth below, darkened and given a stone hall's echoes, with its own 8 s fade in and 20 s fade out |

## OpenGameArt — CC0 1.0: recorded sound

What the guns and the felled trees are built from, in `Tools/make_audio.py`.

| Source | Author(s) | Becomes |
|---|---|---|
| [The Free Firearm Sound Library](https://opengameart.org/content/the-free-firearm-sound-library) | Ben Jaszczak, Brian Nelson, Kevin Heras, Matthew Nanney (uploaded by bart) | `rifle_0–3.wav`, `cannon_0–2.wav`, `pistol_0–2.wav` (a Walther PPQ and a 1911), `hmg_0–2.wav` (a 1917 and an AK-47 pitched down), `flashbang_0.wav` (an AK-47's crack), and the muzzle crack under `bolt_*` / `pulse_*` — every gun recorded from beside the shooter and again at a distance, and a shot mixes both; and the Mech's guns: `mech_autocannon_*.wav` (an AK-47 and a 1917 pitched down), `mech_gatling_*.wav` (a PPSh's rounds run together), `mech_mortar_*.wav` (shotguns an octave and a half down), `mech_railgun_*.wav`, and the cracks under `mech_missile_*.wav` and `mech_laser_*.wav` |
| [tree chop fall thud](https://opengameart.org/content/tree-chop-fall-thud) | kheetor | the fall and the crash in `treefall_*.wav` / `treecrash_*.wav` |
| [Tree Creaking](https://opengameart.org/content/tree-creaking) | AntumDeluge, from a sample by Department64 | the creak in `treefall_*.wav` |
| [100 CC0 metal and wood SFX](https://opengameart.org/content/100-cc0-metal-and-wood-sfx) | rubberduck | wood breaks in `treecrash_*.wav`, `crush_*.wav`; the metal hits `engine_tracks.wav` is built from; the ring of the Mech's leg in `mech_step_*.wav` and the metal in `mech_land.wav` |
| [75 CC0 breaking / falling / hit sfx](https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx) | rubberduck | the same |

## Fonts

The only assets here that are not CC0, and the only ones with conditions. Both
licences allow redistribution in a public repository; both require the licence
text to travel with the font, which is what `LICENSES/` is for. No font is
modified, renamed or sold.

| Font | Author | Licence | Files |
|---|---|---|---|
| [Inter](https://rsms.me/inter/) 3.009/3.010 | The Inter Project Authors (Rasmus Andersson) | SIL Open Font License 1.1 | `UI/Fonts/Inter-Regular.ttf`, `Inter-SemiBold.ttf` |
| [Roboto Mono](https://fonts.google.com/specimen/Roboto+Mono) 3.000 | The Roboto Mono Project Authors (Christian Robertson, Google) | Apache License 2.0, as stated in the file we ship — upstream has since moved to OFL 1.1 | `UI/Fonts/RobotoMono-Bold.ttf` |
| [Cinzel](https://github.com/NDISCOVER/Cinzel) 2.000 | The Cinzel Project Authors (Natanael Gama) | SIL Open Font License 1.1, as stated in the files' name tables and the repository's `OFL.txt` (Reserved Font Name "Cinzel Decorative", which we do not ship) | `UI/Fonts/Cinzel-Regular.ttf`, `Cinzel-Bold.ttf` (the HUD's headings, 2026-11-24; fetched by `Tools/fetch_assets.py`) |

## Unity

Unity, the Universal Render Pipeline and the other packages in
`Packages/manifest.json` are referenced by version and fetched by the package
manager; none of their files are committed here. They are covered by the Unity
Companion License and the Unity terms the editor is used under.

Unity's URP project template also left a "URP Empty Template" readme behind —
`Assets/TutorialInfo/` (a Readme script and editor, a layout, stylesheets and
`URP.png`) and the `Assets/Readme.asset` that used them. Redistributable under the
Unity Companion License, but not ours and referenced by nothing, so they were
deleted. `Tools/check_licences.py` warns if a template upgrade puts them back.

## Agent skill text — MIT

The `blender-scripting` skill (`.claude/skills/blender-scripting/`, read by Claude Code sessions, not part of the game) carries three reference files written by others. They are text, committed as changed copies: each opens with its source, the commit it was taken from and what we changed, and its licence lies beside it. So `Tools/fetch_assets.py` does not fetch them, and `Tools/check_licences.py`, which covers media under `Assets/`, does not check them. Both repositories state MIT in their LICENSE file (checked on GitHub, 2026-12-10).

| Source | Author | Licence | Committed files |
|---|---|---|---|
| [blender-skills](https://github.com/EL4CTEO/blender-skills), commit `6a3a46f`: `skills/blender-core/references/api-changes-5x.md` | EL4CTEO | MIT ([LICENSE-EL4CTEO.txt](.claude/skills/blender-scripting/references/LICENSE-EL4CTEO.txt)) | `.claude/skills/blender-scripting/references/api-changes-5x.md`: a note on its source and a section of rows measured on Blender 5.3.0 here added; the table as written |
| [scripting-blender-scenes](https://github.com/aaddrick/scripting-blender-scenes), commit `9c057dc`: `skills/scripting-blender-scenes/bpy-pitfalls.md`, `trusting-checks.md` | aaddrick | MIT ([LICENSE-aaddrick.txt](.claude/skills/blender-scripting/references/LICENSE-aaddrick.txt)) | `.claude/skills/blender-scripting/references/bpy-pitfalls.md`, `.claude/skills/blender-scripting/references/trusting-checks.md`: a note on the source and on what was checked here added at the top; the text as written |

## Agent tools fetched, never committed

The `sound-judge` skill (`.claude/skills/sound-judge/`, backlog 67) runs local models that
`Tools/sound_judge.py setup` fetches into the git-ignored `Art/Source/soundjudge/` and the user's
Hugging Face cache; nothing of them is in the repository or the game, and only our own sounds go
through them. Licences checked at the source on 2026-12-16:

| Tool or model | Licence | Pinned as |
|---|---|---|
| [whisper.cpp](https://github.com/ggml-org/whisper.cpp) (Homebrew `whisper-cpp`) | MIT | — |
| Whisper small.en, OpenAI ([weights](https://github.com/openai/whisper)), ggml copy [ggerganov/whisper.cpp](https://huggingface.co/ggerganov/whisper.cpp) | MIT | `ggml-small.en.bin` sha256 `c6138d6d…41e5d` |
| [laion/larger_clap_general](https://huggingface.co/laion/larger_clap_general) (LAION; code [LAION-AI/CLAP](https://github.com/LAION-AI/CLAP), CC0) | Apache 2.0 | revision `ada0c23a` |
| [transformers](https://github.com/huggingface/transformers), huggingface_hub, [torch](https://github.com/pytorch/pytorch), numpy (venv) | Apache 2.0, Apache 2.0, 3-clause BSD text, 3-clause BSD | — |

`Tools/py setup` fetches two Python packages from PyPI into the git-ignored `Art/Source/toolsvenv/`,
for the scripts that pack our pictures and sounds; nothing of them is in the repository or the game.
Licences as the installed packages state them, checked on 2026-12-23:

| Package | Licence | Pinned as |
|---|---|---|
| [numpy](https://github.com/numpy/numpy) | 3-clause BSD (parts: 0BSD, MIT, Zlib, CC0) | 2.5.5, hashes in `Tools/requirements.txt` |
| [Pillow](https://github.com/python-pillow/Pillow) | MIT-CMU | 13.0.0, hashes in `Tools/requirements.txt` |

## Everything else is made for this project

Not third party, and not on the list above:

- **Voiced Mech lines, proof of concept** (`Art/VoicePOC/mech_*.wav`, not used by the
  game yet): made on 2026-12-10 by `Tools/make_voice_poc.py` with Kokoro-82M
  (hexgrad, Apache 2.0, <https://huggingface.co/hexgrad/Kokoro-82M>) run through
  kokoro-onnx (MIT); the model is a build tool fetched into the git-ignored
  `Art/Source/voice/` and pinned by sha256, never committed. The lines are ours
  (`AI/MechSpeech.cs`), and so is the treatment (pitch, comb, hall).
- **Models** — every `SF_*.fbx` except the `SF_SCAN_*` rocks: built by
  `Tools/blender/build_models.py`, `build_models_ext.py`, `build_env.py` and
  `build_flora.py`, the tanks' roof machine gun (`Resources/SF_ROOFGUN.fbx`) by
  `build_roofgun.py`, and the Mech kit (`SF_MECH_*.fbx`, `mechs.json`: the legs,
  frames, weapons and the Mech Bay) by `Tools/blender/build_mechs.py`. No
  third-party model went into the Mechs: no CC0 kit had modular parts in the
  game's style. The Biolab creatures' bodies (the meshes in
  `Art/Fauna/Creature_*.fbx`) and their detail sheet `Art/Fauna/Creature_detail.png`
  (occlusion and mottling baked from those meshes) are built by
  `Tools/blender/build_creatures.py`; their rigs and cycles are Quaternius's (above).
- **Shaders, scripts, UI** — written for this project.
- **Generated textures** — `flames.png`,
  `smoke_puffs.png`, `foliage_*.png`, the icons, the cloud cookie and the lens
  dirt: made by the `Tools/make_*.py` generators; the app icon `Art/AppIcon.png`, made by
  `Tools/make_app_icon.py` from `Assets/icon.png` (below, carried over).
- **The far-zoom class markers** — `Resources/TacticalMarkers.png`: badges
  whose glyphs are the silhouettes of our own unit icons (`Art/Icons`, rendered
  from our models), packed by `Tools/pack_markers.py`.
- **The cape's fabric** — `Art/Textures/cape_fabric.png` (a grey weave above,
  the embroidered band at the bottom): made for this project by the author with
  an image model on 2026-10-28. AI-generated, not a photograph.
- **Baked lighting** — `Scenes/Battlefield/ReflectionProbe-0.exr`: Unity's bake
  of the Battlefield scene's reflection picture, from the scene's sky alone,
  which is Poly Haven's *Kloofendal 48d Partly Cloudy (Pure Sky)* as packed
  (see the Poly Haven table above; CC0).
- **Images made with an image model** — `Art/Textures/turf_lush.jpg`,
  `turf_dry.jpg` and `ground_burnt.jpg` (the meadow turf's and the burnt
  ground's detail): three top-down ground pictures the author made with Google
  Gemini on 2026-11-20, turned into tiling detail textures by
  `Tools/blender/pack_turf.py` (the 2048 px originals are kept outside the
  repository). They are AI-generated, not photographs. Google's Terms of Service
  (<https://policies.google.com/terms>, effective 30 July 2026, read 2026-11-20)
  say of content its services generate: "Google won't claim ownership over that
  content", and put no condition on publishing it; its generative-AI use policy
  only forbids passing such content off as made by a human.
- **Hull plating, crater soil and the HUD frame, made with an image model** —
  `Art/Textures/armor.png` (its grey, the plating every unit and structure is
  surfaced with; its alpha is the damage mask below) and `armor_n.png` (its
  height, turned into a normal map on import), `Art/Textures/ground_crater.jpg`
  (the broken soil inside a blast crater) and `UI/Hud/hud_frame.png` (the iron
  frame round the HUD's minimap, selection and command card): three square
  pictures made with Google Gemini (Nano Banana 2 Lite, in the Gemini app on the
  author's account, Google AI Plus) on 2026-12-03, generated by Claude at the
  author's request from prompts 15 to 17 in `docs/lore/prompts.md`, and packed
  by `Tools/pack_plating.py`, `Tools/blender/pack_turf.py` and
  `Tools/pack_hud_frame.py` (the 1024 px originals are kept outside the
  repository). AI-generated, not photographs. Google's Terms of Service
  (<https://policies.google.com/terms>, effective 30 July 2026, read 2026-12-03)
  say of content its services generate:
  "Google won't claim ownership over that content", and put no condition on
  publishing it; its generative-AI use policy only forbids passing such content
  off as made by a human. The plating replaces the one `Tools/make_panel_texture.py`
  generated (still there as a fallback).
- **The infantry's plate, chipped paint, creature hide and lake foam, made with an
  image model** — `Art/Textures/iron.png` and `iron_n.png` (the plating every
  soldier is surfaced with, and its height), the blue channel of `armor.png` and
  `iron.png` (where a wing's paint has flaked off), the scales multiplied into
  `Art/Fauna/Creature_detail.png` (its baked shading is ours) and
  `Art/Textures/water_foam.jpg` (the lake's foam): four square pictures made with
  Google Gemini (in the Gemini app on the author's account) on 2026-12-15,
  generated by Claude at the author's request from prompts 20 to 23 in
  `docs/lore/prompts.md`, and packed by `Tools/pack_surfaces.py` and
  `Tools/blender/build_creatures.py` (the 2048 px originals are kept outside the
  repository). AI-generated, not photographs. The terms are those quoted above for
  the hull plating.
- **The command cards' emblems, made with an image model** — the twenty
  `Resources/Emblems/emblem_*.png` (iron medallions with a star-blue symbol for
  the Armory's and the Mech Bay's upgrades and the orders): seven pictures made
  with Google Gemini in the Gemini app on the author's account on 2026-12-03,
  generated by Claude at the author's request from prompt 19 in
  `docs/lore/prompts.md`, and cut out by `Tools/pack_emblems.py` (the 1408 x 768
  originals are kept outside the repository). AI-generated. Google's terms as
  for the hull plating above.
- **Battle marks, made with an image model** — `Art/Textures/scorch.jpg` (the
  four marks an explosion leaves on the ground), the alpha channel of
  `Art/Textures/armor.png` (where a struck hull shows its damage: scorches,
  bullet strikes, gouges, cracks) and `Art/Textures/fog_unknown.png` (the survey
  grid drawn over ground the player has never seen): six pictures the author
  made with Google Gemini on 2026-11-20 from prompts written for these three
  uses (four soot marks on white, a white-on-black damage mask, a grid with
  contour lines), cut, inverted and packed by `Tools/pack_marks.py` (the
  2048 px originals are kept outside the repository, so the packer cannot be
  re-run from a clone). AI-generated, not photographs. Google's Terms of Service
  (<https://policies.google.com/terms>, effective 30 July 2026, read 2026-11-20)
  say of content its services generate: "Google won't claim ownership over that
  content", and put no condition on publishing it; its generative-AI use policy
  only forbids passing such content off as made by a human. `scorch.jpg`
  replaces the sheet of that name carried over from the original StarForge.
- **Menu illustrations, made with an image model** — `UI/Art/keyart.jpg` (the
  splash and loading-screen key art, 2752×1536) and `UI/Art/opponent_recruit.jpg`,
  `opponent_veteran.jpg` and `opponent_commander.jpg` (the opponent's three
  grades, 1408×768): made by the author with Google Gemini (Google AI Pro) from
  prompts written for the menus (the originals are kept outside the repository).
  The three opponent pictures were first holograms (2026-11-20, scaled down from
  2816×1536); on 2026-12-03 they were replaced by three painted dossier portraits
  of the officer in the iron, made with Google Gemini in the Gemini app on the
  author's account by Claude, at the author's request, from prompt 18 in
  `docs/lore/prompts.md` (1376×768, scaled to 1408×768 by `Tools/pack_portraits.py`,
  which also recolours the Veteran's cape trim from gold to bronze). The key art was replaced on
  2026-11-22 by the author's own edit of it, made with Google Gemini the same
  way from prompt 1 in `docs/lore/prompts.md`: the same picture with the
  Brightest Star and its reflections, a ruined farmhouse and field wall, and a
  standard on the war machine, still 2752×1536. Added on 2026-11-23, made the
  same way on 2026-11-22 and 23 from the prompts there: the Chronicle page's
  four plates, `UI/Art/plate_quenching.jpg`, `plate_two_hands.jpg`,
  `plate_vespers.jpg` and `plate_gantry.jpg` (prompts 2 to 5 and the touch-ups
  7 to 9; scaled down from 2752×1536 to 1024×572; on 2026-11-23 the vespers plate
  was replaced from prompt 4 v2, the gantry plate from touch-up 12, and two plates
  were added, `plate_taking.jpg` and `plate_iron.jpg`, from prompts 13 and 14, all
  made and scaled the same way); the ten-second intro clip
  `Resources/Intro/intro.mp4` (1280×712, with sound: the key art set in motion
  by prompt 6A, eight pale rows cropped off its bottom edge with ffmpeg); and
  the eight knightly orders' standards on a Mech's banner,
  `Resources/MechStandards.png` (1024×512), cut by `Tools/pack_standards.py`
  out of a sheet of eight banners (prompt 10) and its corrected copy (touch-up
  11; one banner kept from the first sheet). AI-generated;
  the game's Credits page says so. Google's Terms of Service
  (<https://policies.google.com/terms>, effective 30 July 2026, read 2026-11-20)
  say Google won't claim ownership of content its services generate, and put no
  condition on publishing it; its generative-AI use policy only forbids passing
  such content off as made by a human.
- **Synthesised audio** — `Audio/Ambience/*.wav` (wind, water, fire, birds),
  and the Mech's comms chirp and flamer roar (`Audio/Sfx/mech_radio_*.wav`,
  `mech_flamer.wav`), written by `Tools/make_audio.py` out of filtered noise and tones.
- **Textures carried over from the original StarForge** — `clouds.jpg`,
  `crystal.jpg`, `explosion.jpg`, `particles.jpg`, `terrain-macro.jpg`,
  `water_n.jpg`, `Assets/icon.png`, `Assets/cursor.png` (the others carried
  over once, `smoke.jpg`, `water-height.jpg`, `trak.png`, `windows.png` and the
  old `ground*`/`cliff*` sheets, are gone from the project). These come from the author's own C++ StarForge
  (`~/repositories/StarForge`, © Simon Gergely, that repository under MIT), where they were authored
  for the project with an image generator rather than taken from a stock library.

## Checking

```bash
python3 Tools/check_licences.py          # re-checks every source page
python3 Tools/check_licences.py --offline # structure only, no network
```

It verifies that each source is under a licence we take and still states it, that every
file this register points at exists, that everything `Tools/fetch_assets.py`
downloads is registered, and — the check that matters most — that no image,
model, font or sound under `Assets/` is missing from this document. What is
made for this project is listed in the script **by name**, file by file (since
2026-11-23; a wildcard let any picture dropped into one of these folders pass):
a new model, icon or texture of ours needs its name added there, and a new kind
of it a line here.
