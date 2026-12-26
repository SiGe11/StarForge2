#!/usr/bin/env python3
"""Check that every third-party asset in the repository is one we may ship.

    python3 Tools/check_licences.py             # re-checks the live sources
    python3 Tools/check_licences.py --offline   # structure only, no network

The repository is public, so an asset is only usable here if its licence allows
**redistribution**: CC0, CC-BY (attribution, allowed by the user 2026-11-24) or CC-BY-NC
(2026-12-22: the game is always free and never sold) for the art and the audio, SIL OFL 1.1 and
Apache 2.0 for the fonts. THIRD-PARTY.md is the register; this script keeps it honest, and answers:

0. Is each source under a licence we take at all? (offline too, so CI refuses -SA, -ND, store terms)
1. Does each source still state the licence the register claims? (network)
2. Does every file the register points at exist?
3. Is everything Tools/fetch_assets.py downloads registered?
4. **Is every image, model, font, sound and video under Assets/ accounted for** -- by
   the register, or by the list of what we make ourselves? This is the check
   that catches an asset dropped in without anyone recording where it came from.

Exit status is 1 if anything failed.
"""
import argparse
import glob
import html
import os
import re
import struct
import sys
import urllib.request

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
UA = {"User-Agent": "StarForge-licence-check/1.0"}
CC0 = "CC0 1.0"
# Attribution only (allowed for art and audio since 2026-11-24): a source under it is checked for the
# licence's own link on its page, and never -SA or -ND. Each is credited in
# THIRD-PARTY.md, the README and on the game's Credits page (MenuController.BuildCredits).
CC_BY = "CC BY 4.0"
# Noncommercial (2026-12-22), good only while the game earns nothing: a price, donations or ads end it.
CC_BY_NC = "CC BY-NC 4.0"
# What we take, and the text each needs in LICENSES/. Anything else fails, registered or not.
ART_LICENCES = {CC0: ["CC0-1.0.txt"], CC_BY: ["CC-BY-4.0.txt"], CC_BY_NC: ["CC-BY-NC-4.0.txt"]}
FONT_LICENCES = {"SIL OFL 1.1": ["OFL-1.1-Inter.txt", "OFL-1.1-Cinzel.txt"], "Apache 2.0": ["Apache-2.0.txt"]}
# Our own work's licences (LICENSE): the texts, and the files that must name both.
OWN_TEXTS = ["PolyForm-Noncommercial-1.0.0.md", "CC-BY-NC-4.0.txt"]
OWN_NAMED_IN = ["LICENSE", "README.md", "THIRD-PARTY.md", "CLAUDE.md", "Assets/StarForge/UI/MenuController.cs"]
R = "Assets/StarForge/Resources/"


def S(name, authors, licence, url, check, files, ids=(), note=""):
    """One source. `ids` are the names Tools/fetch_assets.py downloads it under,
    so the two lists can be checked against each other."""
    return dict(name=name, authors=authors, licence=licence, url=url, check=check,
                files=files, ids=list(ids), note=note)


T = "Assets/StarForge/Art/Textures/"
M = "Assets/StarForge/Art/Models/"
A = "Assets/StarForge/Audio/"

# ---------------------------------------------------------------- the register
SOURCES = [
    # Freesound -- recorded sound for night maps, built by Tools/make_audio.py --bells (CC0: each page's licence link)
    S("Short Church Bell Ring with Rural Ambience & Birds", "TSP-Talk", CC0, "https://freesound.org/s/847110/",
      ("freesound", "847110"), [A + "Sfx/bell_vespers.wav", A + "Sfx/bell_hand.wav"], ["847110_14079354-hq.mp3"]),
    S("Humming in A Minor", "xkeril", CC0, "https://freesound.org/s/685679/",
      ("freesound", "685679"), [A + "Ambience/chant.wav"], ["685679_13504080-hq.mp3"]),
    # Blender Studio -- the field celebrant's body (Tools/blender/build_celebrant.py; the alb, sleeves,
    # cord, veil and lamp in the same file are ours)
    S("Human Base Meshes", "Blender Studio (Body Female - Stylized: Julien Kaspar)", CC0,
      "https://www.blender.org/download/demo/asset-bundles/human-base-meshes/",
      ("blender", ("human-base-meshes-bundle-v1.4.1", "Body Female - Stylized")), [R + "Celebrant.fbx"],
      ["human-base-meshes-bundle-v1.4.1"]),
    # ... and its realistic woman: the head and hands of the field celebrants and the vigil-sister
    # (Tools/blender/build_celebrant_rig.py; vestments, kit and clips ours), and of the soldiers out of the iron (build_shirt_rig.py)
    S("Human Base Meshes", "Blender Studio (Body Female - Realistic: Dan Ulrich)", CC0,
      "https://www.blender.org/download/demo/asset-bundles/human-base-meshes/",
      ("blender", ("human-base-meshes-bundle-v1.4.1", "Body Female - Realistic")),
      [M + "SF_CELEBRANT_RIG.fbx", M + "SF_CELEBRANT_B_RIG.fbx", M + "SF_CELEBRANT_C_RIG.fbx", M + "SF_CELEBRANT_D_RIG.fbx", M + "SF_SISTER_RIG.fbx", M + "SF_SHIRT_RIG.fbx", M + "SF_SHIRT_B_RIG.fbx", M + "SF_SHIRT_C_RIG.fbx"],
      ["human-base-meshes-bundle-v1.4.1"]),

    # Poly Haven -- scanned ground and rock (CC0, https://polyhaven.com/license)
    S("Coast Sand Rocks 02", "Rob Tuytel", CC0, "https://polyhaven.com/a/coast_sand_rocks_02",
      ("polyhaven", "coast_sand_rocks_02"), [T + "Terrain/meadow_*"], ["coast_sand_rocks_02"]),
    S("Forest Ground 04", "Rico Cilliers, Rob Tuytel", CC0, "https://polyhaven.com/a/forest_ground_04",
      ("polyhaven", "forest_ground_04"), [T + "Terrain/dirt_*"], ["forest_ground_04"]),
    S("Aerial Rocks 02", "Rob Tuytel", CC0, "https://polyhaven.com/a/aerial_rocks_02",
      ("polyhaven", "aerial_rocks_02"), [T + "Terrain/cliff_*"], ["aerial_rocks_02"]),
    S("Coast Sand 01", "Rob Tuytel", CC0, "https://polyhaven.com/a/coast_sand_01",
      ("polyhaven", "coast_sand_01"), [T + "Terrain/sand_*"], ["coast_sand_01"]),
    S("Rock Moss Set 01", "Kless Gyzen", CC0, "https://polyhaven.com/a/rock_moss_set_01",
      ("polyhaven", "rock_moss_set_01"),
      [T + "Rocks/rock_moss_set_01_*", M + "SF_SCAN_BOULDER_E.fbx", M + "SF_SCAN_BOULDER_F.fbx",
       M + "SF_SCAN_CRAG_A.fbx", M + "SF_SCAN_SHELF_A.fbx"], ["rock_moss_set_01"]),
    S("Rock Moss Set 02", "Kless Gyzen", CC0, "https://polyhaven.com/a/rock_moss_set_02",
      ("polyhaven", "rock_moss_set_02"),
      [T + "Rocks/rock_moss_set_02_*", M + "SF_SCAN_BOULDER_A.fbx", M + "SF_SCAN_BOULDER_B.fbx",
       M + "SF_SCAN_BOULDER_C.fbx", M + "SF_SCAN_BOULDER_D.fbx"], ["rock_moss_set_02"]),
    S("Boulder 01", "Rico Cilliers", CC0, "https://polyhaven.com/a/boulder_01",
      ("polyhaven", "boulder_01"), [T + "Rocks/boulder_01_*", M + "SF_SCAN_CRAG_B.fbx"], ["boulder_01"]),
    S("Rocky Trail", "Amal Kumar", CC0, "https://polyhaven.com/a/rocky_trail",
      ("polyhaven", "rocky_trail"), [], ["rocky_trail"], "fetched as a spare; nothing committed"),
    S("Cliff Side", "Dario Barresi, James Ray Cock, Jenelle van Heerden", CC0,
      "https://polyhaven.com/a/cliff_side", ("polyhaven", "cliff_side"), [], ["cliff_side"],
      "fetched as a spare; nothing committed"),

    # Poly Haven -- the day sky, packed by Tools/blender/pack_sky.py; Unity bakes the scene's
    # reflection picture from it and nothing else (CC0, https://polyhaven.com/license)
    S("Kloofendal 48d Partly Cloudy (Pure Sky)", "Greg Zaal, Jarod Guest", CC0,
      "https://polyhaven.com/a/kloofendal_48d_partly_cloudy_puresky",
      ("polyhaven", "kloofendal_48d_partly_cloudy_puresky"),
      [T + "sky_day.exr", "Assets/StarForge/Scenes/Battlefield/ReflectionProbe-0.exr"],
      ["kloofendal_48d_partly_cloudy_puresky"]),

    # Poly Haven -- scanned plants, baked into the game's trees by
    # Tools/blender/bake_tree_sprays.py, the fern by bake_scanned_flora.py
    # (CC0, https://polyhaven.com/license)
    S("Island Tree 01", "Rob Tuytel, Rico Cilliers", CC0, "https://polyhaven.com/a/island_tree_01",
      ("polyhaven", "island_tree_01"),
      [T + "Leaves/scan_TREE_BROAD_*", M + "SF_TREE_BROAD.fbx", M + "SF_TREE_BROAD_LOD1.fbx",
       T + "Leaves/scan_BUSH_col*", T + "Leaves/scan_BUSH_nrm*"], ["island_tree_01"]),
    S("Fir Sapling Medium", "Rob Tuytel, Rico Cilliers", CC0, "https://polyhaven.com/a/fir_sapling_medium",
      ("polyhaven", "fir_sapling_medium"),
      [T + "Leaves/scan_TREE_PINE_*", M + "SF_TREE_PINE.fbx", M + "SF_TREE_PINE_LOD1.fbx"], ["fir_sapling_medium"]),
    S("Tree Small 02", "Rico Cilliers", CC0, "https://polyhaven.com/a/tree_small_02",
      ("polyhaven", "tree_small_02"),
      [T + "Leaves/scan_TREE_TALL_*", M + "SF_TREE_TALL.fbx", M + "SF_TREE_TALL_LOD1.fbx"], ["tree_small_02"]),
    S("Jacaranda Tree", "Rob Tuytel, Rico Cilliers", CC0, "https://polyhaven.com/a/jacaranda_tree",
      ("polyhaven", "jacaranda_tree"),
      [T + "Leaves/scan_TREE_BIRCH_*", M + "SF_TREE_BIRCH.fbx", M + "SF_TREE_BIRCH_LOD1.fbx"], ["jacaranda_tree"]),
    S("Searsia Burchellii", "James Ray Cock, Jenelle van Heerden", CC0, "https://polyhaven.com/a/searsia_burchellii",
      ("polyhaven", "searsia_burchellii"),
      [T + "Leaves/scan_BUSH_col*", T + "Leaves/scan_BUSH_nrm*", M + "SF_BUSH.fbx", M + "SF_BUSH_LOD1.fbx"],
      ["searsia_burchellii"]),
    S("Searsia Lucida", "James Ray Cock, Jenelle van Heerden", CC0, "https://polyhaven.com/a/searsia_lucida",
      ("polyhaven", "searsia_lucida"),
      [T + "Leaves/scan_BUSH_FLOWER_*", M + "SF_BUSH_FLOWER.fbx", M + "SF_BUSH_FLOWER_LOD1.fbx"], ["searsia_lucida"]),
    S("Fern 02", "Rob Tuytel, Rico Cilliers", CC0, "https://polyhaven.com/a/fern_02",
      ("polyhaven", "fern_02"),
      [T + "Leaves/scan_FERN_*", M + "SF_FERN.fbx", M + "SF_FERN_LOD1.fbx"], ["fern_02"]),
    # Kenney -- sound packs (CC0)
    S("Sci-Fi Sounds", "Kenney", CC0, "https://kenney.nl/assets/sci-fi-sounds", ("kenney", None),
      [A + "Sfx/boom_*.ogg", A + "Sfx/engine_hover.ogg", A + "Sfx/mine_*.ogg", A + "Sfx/shield_0.ogg",
       A + "Sfx/bigboom_0.ogg", A + "Sfx/rumble_0.ogg", A + "Sfx/crystal_*.ogg",
       # make_audio.py builds these from the same pack: the explosion crunches with a
       # thump and a rolling report under them, and the engine bed dropped an octave.
       A + "Sfx/blast_*.wav", A + "Sfx/blastbig_*.wav", A + "Sfx/grenade_*.wav", A + "Sfx/engine_heavy.wav",
       # The Mech's (make_audio.py --mech): the leg hydraulics are the pack's doors
       # slowed down, the missiles its thrusters, the laser and the railgun its
       # lasers, the drop its large engine and thrusters, the landing its crunch,
       # the standing hum its low engine.
       A + "Sfx/mech_servo_*.wav", A + "Sfx/mech_missile_*.wav", A + "Sfx/mech_laser_*.wav",
       A + "Sfx/mech_railgun_*.wav", A + "Sfx/mech_drop.wav", A + "Sfx/mech_land.wav", A + "Sfx/mech_hum.wav"],
      ["sci-fi-sounds"]),
    S("Impact Sounds", "Kenney", CC0, "https://kenney.nl/assets/impact-sounds", ("kenney", None),
      [A + "Sfx/hitmetal_*.ogg", A + "Sfx/rock_*.ogg", A + "Sfx/thud_0.ogg", A + "Sfx/stomp_0.ogg",
       A + "Sfx/build_0.ogg",
       # The Mech's footfalls (heavy plates, punches and mining crunches), the
       # mortar's tube (a heavy bell hit) and the landing.
       A + "Sfx/mech_step_*.wav", A + "Sfx/mech_mortar_*.wav", A + "Sfx/mech_land.wav", A + "Sfx/knife_*.wav", A + "Sfx/smokepop_*.wav"], ["impact-sounds"]),
    S("Interface Sounds", "Kenney", CC0, "https://kenney.nl/assets/interface-sounds", ("kenney", None),
      [A + "Sfx/ui_*.ogg"], ["interface-sounds"]),

    # Quaternius -- animated animals (CC0), via OpenGameArt (and one pack via itch.io)
    S("Animals Pack", "Quaternius", CC0, "https://opengameart.org/content/5-low-poly-animals",
      ("oga", "5-low-poly-animals"),
      ["Assets/StarForge/Art/Fauna/Fox.fbx", "Assets/StarForge/Art/Fauna/Songbird.fbx",
       "Assets/StarForge/Art/Fauna/Songbird_palette.png"], ["Animals_Pack_by_Quaternius"]),
    S("Animal Pack Vol. 2", "Quaternius", CC0,
      "https://opengameart.org/content/animated-animales-low-poly", ("oga", "animated-animales-low-poly"),
      ["Assets/StarForge/Art/Fauna/Wolf.fbx", "Assets/StarForge/Art/Fauna/Eagle.fbx"],
      ["Animal_Pack_Vol.2_by_Quaternius"]),
    S("Easy Animated Enemy Pack", "Quaternius", CC0, "https://quaternius.itch.io/animated-easy-enemies",
      ("itch", None), ["Assets/StarForge/Art/Fauna/Creature_Skitter.fbx", "Assets/StarForge/Art/Fauna/Creature_Spitter.fbx",
              "Assets/StarForge/Art/Fauna/Creature_Razorwing.fbx"], ["Easy_Enemy_Pack"]),
    S("Farm Animals Pack", "Quaternius", CC0, "https://opengameart.org/content/lowpoly-animated-farm-animal-pack",
      ("oga", "lowpoly-animated-farm-animal-pack"), ["Assets/StarForge/Art/Fauna/Creature_Gorehorn.fbx"],
      ["Farm_Animals_by_Quaternius"]),

    # Two sources of the soldier's own steps and falls, retargeted by Tools/blender/build_soldier_rig.py
    S("Universal Animation Library", "Quaternius", CC0, "https://opengameart.org/content/universal-animation-library",
      ("oga", "universal-animation-library"), [M + "SF_TROOPER_RIG.fbx"], ["Universal_Animation_Library"]),
    S("100STYLE", "Ian Mason", CC_BY, "https://www.ianxmason.com/100style/",
      ("page", None), [M + "SF_TROOPER_RIG.fbx"], ["100STYLE_Crouched"]),

    # KayKit -- the rigged soldier's skeleton and the motion of its legs and trunk (CC0), via itch.io
    S("KayKit Character Animations", "Kay Lousberg", CC0, "https://kaylousberg.itch.io/kaykit-character-animations",
      ("itch", None), [M + "SF_TROOPER_RIG.fbx", M + "SF_MARKSMAN_RIG.fbx", M + "SF_THUMPER_RIG.fbx", M + "SF_SCORCHER_RIG.fbx", M + "SF_ROCKETEER_RIG.fbx", M + "SF_GUNNER_RIG.fbx", M + "SF_CELEBRANT_RIG.fbx", M + "SF_CELEBRANT_B_RIG.fbx", M + "SF_CELEBRANT_C_RIG.fbx", M + "SF_CELEBRANT_D_RIG.fbx", M + "SF_SISTER_RIG.fbx", M + "SF_SHIRT_RIG.fbx", M + "SF_SHIRT_B_RIG.fbx", M + "SF_SHIRT_C_RIG.fbx"], ["KayKit_Character_Animations"]),

    # OpenGameArt -- music (CC0)
    S("At Home (orchestral)", "wolfgang", CC0, "https://opengameart.org/content/at-home-orchestral",
      ("oga", "at-home-orchestral"), [A + "Music/music_calm_0.ogg"]),
    S("First Light Particles", "yoiyami", CC0,
      "https://opengameart.org/content/first-light-particles-%E2%80%93-cc0-atmospheric-pianoambient-track",
      ("oga", "first-light-particles-%E2%80%93-cc0-atmospheric-pianoambient-track"),
      [A + "Music/music_calm_1.ogg"]),
    S("Contemplation", "Joth", CC0, "https://opengameart.org/content/contemplation-0",
      ("oga", "contemplation-0"), [A + "Music/music_calm_2.mp3"]),
    S("Insistent: background loop", "yd", CC0,
      "https://opengameart.org/content/insistent-background-loop", ("oga", "insistent-background-loop"),
      [A + "Music/music_tension_0.ogg"]),
    S("Battle Theme A", "cynicmusic", CC0, "https://opengameart.org/content/battle-theme-a",
      ("oga", "battle-theme-a"), [A + "Music/music_combat_0.mp3"]),
    S("Peaceful Forest", "Samza", CC0, "https://opengameart.org/content/peaceful-forest",
      ("oga", "peaceful-forest"), [A + "Music/music_calm_3.ogg"]),
    S("Calm Ambient 1 (Synthwave 4k)", "cynicmusic", CC0,
      "https://opengameart.org/content/calm-ambient-1-synthwave-4k", ("oga", "calm-ambient-1-synthwave-4k"),
      [A + "Music/music_calm_4.mp3"]),
    S("JRPG Pack 4 Calm: A Place I Call Home", "Juhani Junkala (SubspaceAudio)", CC0,
      "https://opengameart.org/content/jrpg-pack-4-calm", ("oga", "jrpg-pack-4-calm"),
      [A + "Music/music_calm_5.ogg"]),
    S("Pressure", "yd", CC0, "https://opengameart.org/content/pressure",
      ("oga", "pressure"), [A + "Music/music_tension_1.ogg"]),
    S("Menace", "yd", CC0, "https://opengameart.org/content/menace",
      ("oga", "menace"), [A + "Music/music_tension_2.ogg"]),
    S("Determined Pursuit (epic orchestra loop)", "Emma_MA", CC0,
      "https://opengameart.org/content/determined-pursuit-epic-orchestra-loop",
      ("oga", "determined-pursuit-epic-orchestra-loop"), [A + "Music/music_combat_1.ogg"]),
    S("Boss Battle Music", "Juhani Junkala (SubspaceAudio)", CC0,
      "https://opengameart.org/content/boss-battle-music", ("oga", "boss-battle-music"),
      [A + "Music/music_combat_2.ogg"]),
    S("QaziJamJam (orchestral battle theme)", "Emma_MA", CC0,
      "https://opengameart.org/content/qazijamjam-orchestral-battle-theme",
      ("oga", "qazijamjam-orchestral-battle-theme"), [A + "Music/music_combat_3.ogg"]),

    # OpenGameArt -- recorded sound the weapons and felled trees are built from (CC0)
    S("The Free Firearm Sound Library", "Ben Jaszczak, Brian Nelson, Kevin Heras, Matthew Nanney", CC0,
      "https://opengameart.org/content/the-free-firearm-sound-library",
      ("oga", "the-free-firearm-sound-library"),
      [A + "Sfx/rifle_*.wav", A + "Sfx/hmg_*.wav", A + "Sfx/pistol_*.wav", A + "Sfx/flashbang_*.wav", A + "Sfx/cannon_*.wav", A + "Sfx/bolt_*.wav", A + "Sfx/pulse_*.wav",
       # The Mech's guns: an AK and a .30-06 pitched down for the autocannon, a PPSh's
       # rounds run together for the rotary cannon, pistol cracks under the missiles
       # and the laser, shotguns for the mortar, rifles for the railgun's crack.
       A + "Sfx/mech_autocannon_*.wav", A + "Sfx/mech_gatling_*.wav", A + "Sfx/mech_missile_*.wav",
       A + "Sfx/mech_mortar_*.wav", A + "Sfx/mech_laser_*.wav", A + "Sfx/mech_railgun_*.wav"],
      ["firearms.7z"]),
    S("tree chop fall thud", "kheetor", CC0, "https://opengameart.org/content/tree-chop-fall-thud",
      ("oga", "tree-chop-fall-thud"), [A + "Sfx/treefall_*.wav", A + "Sfx/treecrash_*.wav"],
      ["chop-tree-fall.ogg"]),
    S("Tree Creaking", "AntumDeluge, from a sample by Department64", CC0,
      "https://opengameart.org/content/tree-creaking", ("oga", "tree-creaking"), [], ["tree_creak.ogg"]),
    S("100 CC0 metal and wood SFX", "rubberduck", CC0,
      "https://opengameart.org/content/100-cc0-metal-and-wood-sfx", ("oga", "100-cc0-metal-and-wood-sfx"),
      # engine_tracks.wav is built from this pack's metal hits: the cleats and the
      # road wheels of a tracked hull.
      [A + "Sfx/crush_*.wav", A + "Sfx/engine_tracks.wav",
       # The ring of the Mech's leg as a foot comes down, and the metal in its landing.
       A + "Sfx/mech_step_*.wav", A + "Sfx/mech_land.wav"], ["100-CC0-wood-metal-SFX.zip"]),
    S("75 CC0 breaking / falling / hit sfx", "rubberduck", CC0,
      "https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx",
      ("oga", "75-cc0-breaking-falling-hit-sfx"), [], ["sfx_breaking_and_falling.zip"]),

    # JangaFX -- EmberGen fluid simulations (OpenVDB), rendered into the fire and
    # explosion flipbooks by Tools/blender/render_flipbooks.py (CC0, stated on the
    # download page and in the LICENSE.txt inside each archive)
    S("Small Camp Fire (free VDB)", "JangaFX", CC0,
      "https://jangafx.com/software/embergen/download/free-vdb-animations", ("jangafx", None),
      [T + "fx_flame.png"], ["SmallCampfire"]),
    S("Ground Explosion (free VDB)", "JangaFX", CC0,
      "https://jangafx.com/software/embergen/download/free-vdb-animations", ("jangafx", None),
      [T + "fx_explosion.png"], ["GroundExplosion"]),

    # Fonts -- the only assets here with conditions; checked in the file itself
    S("Inter", "The Inter Project Authors", "SIL OFL 1.1", "https://rsms.me/inter/",
      ("font", "OFL"), ["Assets/StarForge/UI/Fonts/Inter-Regular.ttf",
                        "Assets/StarForge/UI/Fonts/Inter-SemiBold.ttf"]),
    S("Roboto Mono", "The Roboto Mono Project Authors", "Apache 2.0",
      "https://fonts.google.com/specimen/Roboto+Mono", ("font", "Apache License, Version 2.0"),
      ["Assets/StarForge/UI/Fonts/RobotoMono-Bold.ttf"]),
    S("Cinzel", "The Cinzel Project Authors", "SIL OFL 1.1", "https://github.com/NDISCOVER/Cinzel",
      ("font", "SIL Open Font License, Version 1.1"), ["Assets/StarForge/UI/Fonts/Cinzel-Regular.ttf",
                                                       "Assets/StarForge/UI/Fonts/Cinzel-Bold.ttf"]),
]

# Made for this project, by name (no wildcard: a file dropped into one of these folders must be
# named here or registered above, the user's call of 2026-11-23). Each group's origin is in
# THIRD-PARTY.md, "Everything else is made for this project". A name here with no file is a failure.
def _own(prefix, *names):
    return [prefix + n for n in names]


OWN = [
    # Models built by Tools/blender/build_*.py and build_mechs.py (THIRD-PARTY.md: Models)
    *_own(M, 'SF_AEGIS_HULL.fbx', 'SF_AEGIS_TURRET.fbx', 'SF_AIRFIELD.fbx', 'SF_AIRFIELD_CHUNKS.fbx',
          'SF_ARMORY.fbx', 'SF_ARMORY_CHUNKS.fbx', 'SF_BIOLAB.fbx', 'SF_BIOLAB_CHUNKS.fbx', 'SF_BOULDER.fbx',
          'SF_BUNKHOUSE.fbx', 'SF_BUNKHOUSE_CHUNKS.fbx', 'SF_FOUNDRY.fbx', 'SF_FOUNDRY_CHUNKS.fbx',
          'SF_GARRISON.fbx', 'SF_GARRISON_CHUNKS.fbx', 'SF_FIELD_HOSPITAL.fbx', 'SF_FIELD_HOSPITAL_CHUNKS.fbx', 'SF_GUNNER.fbx', 'SF_HAULER.fbx', 'SF_IRONCLAD_LEGS.fbx',
          'SF_IRONCLAD_TORSO.fbx', 'SF_KESTREL.fbx', 'SF_LANCER_HULL.fbx', 'SF_LANCER_TURRET.fbx', 'SF_MARKSMAN.fbx',
          'SF_MAULER_HULL.fbx', 'SF_MAULER_TURRET.fbx', 'SF_MECHHUNTER_HULL.fbx', 'SF_MECHHUNTER_TURRET.fbx',
          'SF_MECH_BAY.fbx', 'SF_MECH_BAY_CHUNKS.fbx', 'SF_MECH_BAY_GUN.fbx', 'SF_MECH_FRAME_HEAVY.fbx',
          'SF_MECH_FRAME_LIGHT.fbx', 'SF_MECH_FRAME_MEDIUM.fbx', 'SF_MECH_HOVER.fbx', 'SF_MECH_LEGS_BIPED.fbx',
          'SF_MECH_LEGS_QUAD.fbx', 'SF_MECH_TRACKS.fbx', 'SF_MECH_W_AUTOCANNON.fbx', 'SF_MECH_W_FLAMER.fbx',
          'SF_MECH_W_FLAMETOWER.fbx', 'SF_MECH_W_GATLING.fbx', 'SF_MECH_W_LASER.fbx', 'SF_MECH_W_MISSILES.fbx',
          'SF_MECH_W_MORTAR.fbx', 'SF_MECH_W_RAILGUN.fbx', 'SF_ORE.fbx', 'SF_PROSPECTOR.fbx',
          'SF_PROSPECTOR_TURRET.fbx', 'SF_REEDS.fbx', 'SF_REEDS_LOD1.fbx', 'SF_ROCKETEER.fbx', 'SF_ROCK_SHELF.fbx',
          'SF_ROCK_SPIRE.fbx', 'SF_RUIN_CORNER.fbx', 'SF_RUIN_PYLON.fbx', 'SF_RUIN_WALL.fbx', 'SF_SCORCHER.fbx',
          'SF_SENTINEL_BASE.fbx', 'SF_SENTINEL_BASE_CHUNKS.fbx', 'SF_SENTINEL_HEAD.fbx', 'SF_SKIMMER.fbx',
          'SF_SWIFT.fbx', 'SF_THUMPER.fbx', 'SF_TREE_DEAD.fbx', 'SF_TREE_DEAD_LOD1.fbx', 'SF_TROOPER.fbx',
          'SF_VESPER_HOUSE.fbx', 'SF_WALL_LOW.fbx', 'SF_WALL_SHORT.fbx', 'SF_WORKER.fbx', 'SF_WORKSHOP.fbx', 'SF_WORKSHOP_CHUNKS.fbx',
          'SF_WRECK.fbx'),
    # The tanks' roof machine gun (Tools/blender/build_roofgun.py), loaded at run time by View/RoofGun.cs
    'Assets/StarForge/Resources/SF_ROOFGUN.fbx',
    # Generated textures (THIRD-PARTY.md: Generated textures; armor.png's alpha: Battle marks)
    *_own(T, 'flames.png', 'foliage_broad.png', 'foliage_needle.png', 'smoke_puffs.png'),
    # Made by the author with an image model (THIRD-PARTY.md: Images made with an image model, Battle marks,
    # Hull plating, crater soil and the HUD frame)
    *_own(T, 'cape_fabric.png', 'fog_unknown.png', 'ground_burnt.jpg', 'scorch.jpg', 'turf_dry.jpg', 'turf_lush.jpg'),
    *_own(T, 'armor.png', 'armor_n.png', 'ground_crater.jpg'),
    # (THIRD-PARTY.md: The infantry's plate, chipped paint, creature hide and lake foam)
    *_own(T, 'iron.png', 'iron_n.png', 'water_foam.jpg'),
    'Assets/StarForge/UI/Hud/hud_frame.png',
    # The command cards' emblems (THIRD-PARTY.md: The command cards' emblems; Tools/pack_emblems.py)
    *_own("Assets/StarForge/Resources/Emblems/", 'emblem_attack_move.png', 'emblem_back.png', 'emblem_cancel.png', 'emblem_creature_carapace.png', 'emblem_creature_venom.png', 'emblem_dismantle.png', 'emblem_fire_at.png', 'emblem_guild.png', 'emblem_hold.png', 'emblem_inf_armour.png', 'emblem_inf_weapons.png', 'emblem_mech_armour.png', 'emblem_mech_hardpoint.png', 'emblem_mech_hunter.png', 'emblem_mech_servos.png', 'emblem_mech_targeting.png', 'emblem_mech_weapons.png', 'emblem_stop.png', 'emblem_veh_plating.png', 'emblem_veh_weapons.png'),
    # Carried over from the original C++ StarForge (THIRD-PARTY.md: Textures carried over)
    *_own(T, 'clouds.jpg', 'crystal.jpg', 'explosion.jpg', 'particles.jpg', 'terrain-macro.jpg', 'water_n.jpg'),
    # Unit and building icons rendered by Build step 2 (PrefabBuilder; THIRD-PARTY.md: the icons)
    *_own("Assets/StarForge/Art/Icons/", 'sf_ui_icon_Aegis.png', 'sf_ui_icon_Airfield.png', 'sf_ui_icon_Armory.png',
          'sf_ui_icon_Douser.png', 'sf_ui_icon_Pathfinder.png', 'sf_ui_icon_Wain.png', 'sf_ui_icon_Yeoman.png',
          'sf_ui_icon_Surveyor.png', 'sf_ui_icon_SurveyPost.png',
          'sf_ui_icon_Biolab.png', 'sf_ui_icon_Bunkhouse.png', 'sf_ui_icon_FieldHospital.png', 'sf_ui_icon_Foundry.png', 'sf_ui_icon_Garrison.png',
          'sf_ui_icon_Gorehorn.png', 'sf_ui_icon_Gunner.png', 'sf_ui_icon_Hauler.png', 'sf_ui_icon_Ironclad.png',
          'sf_ui_icon_Kestrel.png', 'sf_ui_icon_Lancer.png', 'sf_ui_icon_Marksman.png', 'sf_ui_icon_Mauler.png',
          'sf_ui_icon_Mech.png', 'sf_ui_icon_MechBay.png', 'sf_ui_icon_MechHunter.png', 'sf_ui_icon_Ore.png',
          'sf_ui_icon_Prospector.png', 'sf_ui_icon_Razorwing.png', 'sf_ui_icon_Rocketeer.png',
          'sf_ui_icon_Scorcher.png', 'sf_ui_icon_Sentinel.png', 'sf_ui_icon_Skimmer.png', 'sf_ui_icon_Skitter.png',
          'sf_ui_icon_Spitter.png', 'sf_ui_icon_Swift.png', 'sf_ui_icon_Thumper.png', 'sf_ui_icon_Trooper.png',
          'sf_ui_icon_Worker.png', 'sf_ui_icon_Workshop.png'),
    # The cloud cookie and the lens dirt (THIRD-PARTY.md: Generated textures)
    *_own("Assets/StarForge/Map/", 'SF_CloudCookie.png', 'SF_LensDirt.png'),
    # The Biolab creatures' detail sheet, baked from our own meshes (Tools/blender/build_creatures.py)
    *_own("Assets/StarForge/Art/Fauna/", 'Creature_detail.png'),
    # The app icon, made from Assets/icon.png by Tools/make_app_icon.py (THIRD-PARTY.md: Generated textures)
    *_own("Assets/StarForge/Art/", 'AppIcon.png'),
    # Menu art, the Chronicle's plates, the intro and the orders' standards: the author with Google Gemini (THIRD-PARTY.md: Menu illustrations)
    *_own("Assets/StarForge/UI/Art/", 'keyart.jpg', 'opponent_commander.jpg', 'opponent_recruit.jpg',
          'opponent_veteran.jpg', 'plate_gantry.jpg', 'plate_iron.jpg', 'plate_quenching.jpg',
          'plate_taking.jpg', 'plate_two_hands.jpg', 'plate_vespers.jpg'),
    # (continued)
    *_own("Assets/StarForge/Resources/", 'MechStandards.png', 'Intro/intro.mp4', 'TacticalMarkers.png'),
    # Carried over from the original C++ StarForge (THIRD-PARTY.md: Textures carried over)
    *_own("Assets/", 'cursor.png', 'icon.png'),
    # Synthesised by Tools/make_audio.py (THIRD-PARTY.md: Synthesised audio)
    *_own(A, 'Ambience/bird_0.wav', 'Ambience/bird_1.wav', 'Ambience/bird_2.wav', 'Ambience/bird_3.wav',
          'Ambience/bird_4.wav', 'Ambience/bird_5.wav', 'Ambience/fire.wav', 'Ambience/water.wav',
          'Ambience/wind.wav', 'Sfx/mech_flamer.wav', 'Sfx/mech_radio_0.wav', 'Sfx/mech_radio_1.wav'),
]
# Unity's own project-template leftovers: redistributable (Unity Companion
# License) but not ours and unused, so they were deleted. Listed so a project
# upgrade that drops them back in is noticed rather than silently shipped.
TEMPLATE = ["Assets/TutorialInfo/**", "Assets/Readme.asset"]

MEDIA = (".png", ".jpg", ".jpeg", ".tga", ".exr", ".hdr", ".psd", ".psb", ".tif", ".tiff", ".bmp",
         ".gif", ".webp", ".svg", ".dds", ".ktx", ".ktx2", ".astc", ".iff", ".pict",
         ".fbx", ".obj", ".blend", ".dae", ".3ds", ".dxf", ".max", ".ma", ".mb", ".glb", ".gltf",
         ".ply", ".stl", ".usd", ".usda", ".usdc", ".usdz", ".abc", ".vdb",
         ".ttf", ".otf", ".ttc", ".woff", ".woff2", ".fnt",
         ".wav", ".ogg", ".mp3", ".aif", ".aiff", ".flac", ".m4a", ".aac", ".wma", ".mod", ".it", ".s3m", ".xm",
         ".mp4", ".mov", ".m4v", ".webm", ".avi", ".mkv", ".ogv", ".mpg", ".mpeg", ".wmv")

# ---------------------------------------------------------------- live checks
_cache = {}


def fetch(url):
    if url not in _cache:
        with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=60) as r:
            _cache[url] = r.read().decode("utf-8", "replace")
    return _cache[url]


def font_licence(path):
    """The licence the font itself declares (name table records 13 and 14)."""
    d = open(path, "rb").read()
    count = struct.unpack(">H", d[4:6])[0]
    tables = {}
    for i in range(count):
        tag, _, off, ln = struct.unpack(">4sIII", d[12 + 16 * i:28 + 16 * i])
        tables[tag.decode("latin1")] = (off, ln)
    off, _ = tables["name"]
    n, store = struct.unpack(">HH", d[off + 2:off + 6])
    out = []
    for i in range(n):
        pid, _, _, nid, ln, o = struct.unpack(">HHHHHH", d[off + 6 + 12 * i:off + 18 + 12 * i])
        if nid not in (0, 13, 14):
            continue
        raw = d[off + store + o:off + store + o + ln]
        try:
            out.append(raw.decode("utf-16-be") if pid == 3 else raw.decode("latin1"))
        except UnicodeDecodeError:
            pass
    return " | ".join(out)


def verify_blender(src, bundle, asset):
    """A Blender Studio bundle: its page states CC0, but answers scripts with a bot check (HTTP 403), which
    is not to be got round; failing it, the asset's own licence field in the fetched bundle is read with
    Blender (headless). Both are Blender Studio's own statements."""
    try:
        page = re.sub(r"\s+", " ", html.unescape(re.sub(r"<[^>]+>", " ", fetch(src["url"]))))
        if "CC0" in page:
            return (True, "the bundle page states CC0")
        blocked = "no CC0 on the page"
    except Exception as e:
        blocked = str(e)
    blend = os.path.join(ROOT, "Art", "Source", "blender_studio", bundle, "human_base_meshes_bundle.blend")
    app = "/Applications/Blender.app/Contents/MacOS/Blender"
    if not (os.path.exists(blend) and os.path.exists(app)):
        return (False, f"the page refused ({blocked}) and there is no fetched bundle or Blender to read it")
    import subprocess
    expr = ("import bpy; c = bpy.data.collections.get(%r); a = c.asset_data if c else None; "
            "print('LICENCE=' + (a.license if a else '?') + '|' + (a.author if a else '?'))" % asset)
    res = subprocess.run([app, "--background", "--factory-startup", "--python-exit-code", "1", blend, "--python-expr", expr],
                         capture_output=True, text=True, timeout=300)
    m = re.search(r"LICENCE=([^|\n]*)\|([^\n]*)", res.stdout)
    lic = m.group(1).strip() if m else "?"
    return (lic.upper() == "CC0", f"page refused scripts ({blocked[:32]}); the bundle's asset data: {lic} ({m.group(2) if m else '?'})")


def cc_page(page, licence):
    """A page that links the CC licence claimed for it (BY 4.0 or 3.0; BY-NC 4.0) and no other CC BY form."""
    links = set(re.findall(r"creativecommons\.org/licenses/(by[a-z\-]*)/(\d\.\d)", page))
    want = {("by", "4.0"), ("by", "3.0")} if licence == CC_BY else {("by-nc", "4.0")}
    return bool(links) and links <= want


def allowed(src):
    """Whether we take this source's licence at all: fonts have their own list."""
    return src["licence"] in (FONT_LICENCES if src["check"][0] == "font" else ART_LICENCES)


def verify(src):
    """Ask the source itself what licence it is under. Returns (ok, what it said)."""
    kind, key = src["check"]
    if src["licence"] in (CC_BY, CC_BY_NC):
        if kind not in ("oga", "itch", "freesound", "page"):   # "page": the author's own page, src["url"]
            return (False, f"no {src['licence']} check for {kind}: extend verify()")
        url = {"oga": "https://opengameart.org/content/" + str(key), "freesound": f"https://freesound.org/s/{key}/"}.get(kind, src["url"])
        page = fetch(url)
        return (cc_page(page, src["licence"]), f"the page links {src['licence']} and no other CC BY form")
    if kind == "freesound":
        page = fetch(f"https://freesound.org/s/{key}/")
        return ("creativecommons.org/publicdomain/zero/1.0" in page, "the sound's page links CC0 1.0")
    if kind == "blender":
        return verify_blender(src, *key)
    if kind == "polyhaven":
        fetch(f"https://api.polyhaven.com/info/{key}")           # the asset is still there
        page = fetch("https://polyhaven.com/license")
        return ("CC0" in page, "polyhaven.com/license: CC0")
    if kind == "kenney":
        page = fetch(src["url"])
        # The page header reads "<title> CC0 License" (older: "Creative Commons CC0"); the visible text only.
        text = re.sub(r"\s+", " ", html.unescape(re.sub(r"<[^>]+>", " ", page)))
        return ("Creative Commons CC0" in text or "CC0 License" in text, "the asset page states CC0")
    if kind == "oga":
        page = fetch("https://opengameart.org/content/" + key)
        text = re.sub(r"\s+", " ", html.unescape(re.sub(r"<[^>]+>", " ", page)).replace("\xa0", " "))
        m = re.search(r"License\(s\):(.*?)(?:Collections:|Favorites:|Preview:|Description:)", text)
        said = (m.group(1).strip() if m else "?")
        badge = "publicdomain/zero" in page
        return (badge and said.upper().replace(" ", "") == "CC0", f"the page states {said!r}")
    if kind == "itch":
        # The itch.io page states it in its description ("... formats and CC0 license") or
        # its details table ("Creative Commons Zero v1.0 Universal").
        page = fetch(src["url"])
        text = re.sub(r"\s+", " ", html.unescape(re.sub(r"<[^>]+>", " ", page)))
        return ("CC0 license" in text or "CC0 License" in text or "Creative Commons Zero v1.0 Universal" in text,
                "the itch.io page states CC0")
    if kind == "jangafx":
        page = fetch(src["url"])
        text = re.sub(r"\s+", " ", html.unescape(re.sub(r"<[^>]+>", " ", page)))
        return ("CC0" in text and "Public Domain" in text, "the download page states CC0 (Public Domain)")
    if kind == "font":
        said = font_licence(os.path.join(ROOT, src["files"][0]))
        return (key in said, said[:120])
    return (False, f"no check for {kind}")


# ---------------------------------------------------------------- structure
_rx = {}


def pattern_rx(p):
    """A path pattern whose * and ? stay inside one folder and whose **/ spans any number
    of them (fnmatch's * crosses '/', so T+"*.png" passed any png in any subfolder)."""
    if p not in _rx:
        out, i = "", 0
        while i < len(p):
            if p.startswith("**/", i):
                out, i = out + "(?:[^/]+/)*", i + 3
            elif p.startswith("**", i):
                out, i = out + ".*", i + 2
            elif p[i] == "*":
                out, i = out + "[^/]*", i + 1
            elif p[i] == "?":
                out, i = out + "[^/]", i + 1
            else:
                out, i = out + re.escape(p[i]), i + 1
        _rx[p] = re.compile(out + r"\Z")
    return _rx[p]


def matched(path, patterns):
    return any(pattern_rx(p).match(path) for p in patterns)


_media = None


def media_files():
    global _media
    if _media is not None:
        return _media
    out = []
    for base, dirs, names in os.walk(os.path.join(ROOT, "Assets")):
        dirs[:] = [d for d in dirs if d not in (".git",)]
        for n in names:
            if n.lower().endswith(MEDIA):
                out.append(os.path.relpath(os.path.join(base, n), ROOT))
    _media = sorted(out)
    return _media


MISSING_BLOCKS = []


def fetched_ids():
    """Everything Tools/fetch_assets.py downloads, as the names it uses for them. A list
    this cannot find (renamed, its closing bracket indented) goes to MISSING_BLOCKS: read
    as empty it would weaken the check without a word."""
    src = open(os.path.join(ROOT, "Tools", "fetch_assets.py")).read()
    MISSING_BLOCKS.clear()

    def block(name, pattern):
        m = re.search(name + r"\s*=\s*[\[{](.*?)\n[\]}]", src, re.S)
        if not m:
            MISSING_BLOCKS.append(name)
            return set()
        return set(re.findall(pattern, m.group(1)))

    ids = block("TEXTURES", r'"([a-z0-9_]+)":') | block("MODELS", r'"([a-z0-9_]+)":')
    ids |= block("FLORA", r'"([a-z0-9_]+)":') | block("HDRIS", r'"([a-z0-9_]+)":')
    ids |= block("KENNEY", r'"([a-z\-]+)":')
    ids |= block("QUATERNIUS", r'"([A-Za-z0-9_\.]+)":') | block("SFX", r':\s*"([^"]+)"')
    ids |= block("JANGAFX", r'"([A-Za-z0-9_]+)":') | block("ITCH_PACKS", r'"([A-Za-z0-9_]+)":')
    ids |= block("STYLE100", r'"([A-Za-z0-9_]+)":')
    ids |= block("FREESOUND", r'"([0-9_]+-hq\.mp3)":') | block("BLENDER_BUNDLES", r'"([a-z0-9\-\.]+)":')
    m = re.search(r"MUSIC\s*=\s*\{(.*?)\n\}", src, re.S)
    if m:
        ids |= {t for _, _, t in re.findall(r'\("([^"]+)",\s*"([^"]+)",\s*"([^"]+)"\)', m.group(1))}
    else:
        MISSING_BLOCKS.append("MUSIC")
    return ids


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--offline", action="store_true", help="skip the source checks")
    args = ap.parse_args()
    bad = warn = 0

    print("Third-party sources")
    for s in SOURCES:
        if args.offline and s["check"][0] != "font":   # a font's own name table is local
            said, ok = "(offline)", True
        else:
            try:
                ok, said = verify(s)
            except Exception as e:
                ok, said = False, f"could not reach the source: {e}"
        mark = "ok  " if ok else "FAIL"
        bad += not ok
        print(f"  {mark} {s['name']:38s} {s['licence']:14s} {said}")
        if not allowed(s):
            print(f"       FAIL {s['licence']} is not a licence we take (CLAUDE.md, Licences are not optional)")
            bad += 1
        missing = [p for p in s["files"] if not glob.glob(os.path.join(ROOT, p))]
        for p in missing:
            print(f"       FAIL nothing at {p}")
        bad += len(missing)

    print("\nThe register covers what we ship")
    claimed = [p for s in SOURCES for p in s["files"]]
    unknown = []
    for f in media_files():
        if matched(f, claimed) or matched(f, TEMPLATE):
            continue
        if f.startswith(M + "SF_SCAN_"):          # a scan the register must claim
            unknown.append(f)
        elif not matched(f, OWN):
            unknown.append(f)
    for f in unknown:
        print(f"  FAIL {f} is in no register entry and on no list of our own work")
    bad += len(unknown)
    gone = [p for p in OWN if not os.path.exists(os.path.join(ROOT, p))]
    for p in gone:
        print(f"  FAIL the own-work list names {p}, which is not there (deleted or renamed: update the list and THIRD-PARTY.md)")
    bad += len(gone)
    if not unknown and not gone:
        print(f"  ok   all {len(media_files())} images, models, fonts, sounds and videos under Assets/ are accounted for ({len(OWN)} of them our own, by name)")

    print("\nEverything fetch_assets.py downloads is registered")
    known = {i for s in SOURCES for i in s["ids"]} | {s["name"] for s in SOURCES}
    ids = fetched_ids()
    loose = sorted(ids - known)
    for i in loose:
        print(f"  FAIL {i} is downloaded but is in no register entry")
    for b in MISSING_BLOCKS:
        print(f"  FAIL fetch_assets.py has no {b} list this check can read (renamed? bracket indented?)")
    bad += len(loose) + len(MISSING_BLOCKS)
    if not loose and not MISSING_BLOCKS:
        print(f"  ok   all {len(ids)} downloads belong to a registered source")

    print("\nThe register is written down")
    reg = open(os.path.join(ROOT, "THIRD-PARTY.md")).read()
    for s in SOURCES:
        if s["name"] not in reg:
            print(f"  FAIL THIRD-PARTY.md does not mention {s['name']}")
            bad += 1
    readme = open(os.path.join(ROOT, "README.md")).read()
    for who in ("Poly Haven", "Kenney", "Quaternius", "KayKit", "100STYLE", "Ian Mason", "JangaFX", "OpenGameArt", "Freesound", "Blender Studio", "Inter", "Roboto Mono", "Cinzel"):
        if who not in readme:
            print(f"  FAIL the README credits no {who}")
            bad += 1
    credits = open(os.path.join(ROOT, "Assets", "StarForge", "UI", "MenuController.cs")).read()
    for s in SOURCES:                 # attribution is a term of these, not a courtesy
        if s["licence"] in (CC_BY, CC_BY_NC):
            for where, text in (("the README", readme), ("the Credits page", credits)):
                if s["name"] not in text or s["authors"] not in text or s["licence"] not in text:
                    print(f"  FAIL {where} does not credit {s['name']} by {s['authors']} under {s['licence']}")
                    bad += 1
    texts = {t for s in SOURCES for t in {**ART_LICENCES, **FONT_LICENCES}.get(s["licence"], [])}
    for lic in sorted(texts | set(OWN_TEXTS)):
        if not os.path.exists(os.path.join(ROOT, "LICENSES", lic)):
            print(f"  FAIL LICENSES/{lic} is missing")
            bad += 1
    for p in OWN_NAMED_IN:
        said = re.sub(r"\s+", " ", open(os.path.join(ROOT, p)).read()) if os.path.exists(os.path.join(ROOT, p)) else ""
        for lic in ("PolyForm Noncommercial", "CC BY-NC 4.0"):
            if lic not in said:
                print(f"  FAIL {p} does not name our own licence, {lic}")
                bad += 1
    back = [p for p in ("Assets/TutorialInfo", "Assets/Readme.asset")
            if os.path.exists(os.path.join(ROOT, p))]
    for p in back:
        print(f"  warn {p} is Unity template content, not ours and unused (delete it)")
    warn += len(back)
    if not any(os.path.exists(os.path.join(ROOT, n)) for n in ("LICENSE", "LICENSE.txt", "LICENSE.md")):
        print("  warn the project itself declares no licence (no LICENSE file)")
        warn += 1
    if bad == 0:
        print("  ok   register, README credits and licence texts are all present")

    print(f"\n{'FAILED' if bad else 'clean'}: {bad} problem(s), {warn} warning(s)")
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
