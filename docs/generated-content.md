# Generated content: what a player sees or hears that a generative model made

Compiled on 2026-12-04 from [`THIRD-PARTY.md`](../THIRD-PARTY.md) ("Everything else is made for
this project") and the README. Paths are under `Assets/StarForge/`. It covers only content shipped
in the game. Code written with Claude is development tooling and is described in
[making-of.md](making-of.md).

## Made with an image or video model

All of it was made with Google Gemini, except the cape fabric, whose register entry names no tool,
and the textures carried over from the C++ StarForge, made "with an image generator" not named
further. The prompts for the menu pictures and the 2026-12-03 textures are in
[`docs/lore/prompts.md`](lore/prompts.md); the full-size originals are kept outside the repository.

| What | Where the player meets it | File(s) | Made |
|---|---|---|---|
| Key art | Splash and loading screen | `UI/Art/keyart.jpg` | Gemini, prompt 1; the author's edit 2026-11-22 |
| Intro clip (10 s, with sound) | Opens the built game; any key skips it, `-sfnointro` leaves it out | `Resources/Intro/intro.mp4` | The key art set in motion, prompt 6A |
| Opponent portraits (three grades) | Operation setup, the field manual, the after-action report | `UI/Art/opponent_recruit.jpg`, `opponent_veteran.jpg`, `opponent_commander.jpg` | Gemini, prompt 18, 2026-12-03 (`Tools/pack_portraits.py` recolours the Veteran's trim) |
| Chronicle plates (six) | Field manual, the Chronicle | `UI/Art/plate_quenching.jpg`, `plate_two_hands.jpg`, `plate_vespers.jpg`, `plate_gantry.jpg`, `plate_taking.jpg`, `plate_iron.jpg` | Gemini, prompts 2-5, 13, 14 and touch-ups, 2026-11-22/23 |
| The eight orders' standards | The banner on a Mech; The Orders page | `Resources/MechStandards.png` | Gemini, prompt 10 and touch-up 11, cut by `Tools/pack_standards.py` |
| Hull plating and its damage mask | The surface of every unit and structure; scorches and gouges on a struck hull | `Art/Textures/armor.png` (grey: prompt 15, 2026-12-03; alpha: 2026-11-20), `armor_n.png` | Gemini, `Tools/pack_plating.py`, `Tools/pack_marks.py` |
| Field plate, chipped paint | The surface of every soldier's iron; the flakes out of the wing-colour paint on units and structures | `Art/Textures/iron.png`, `iron_n.png`; `armor.png`'s blue channel | Gemini, prompts 20 and 21, 2026-12-15, `Tools/pack_surfaces.py` |
| Creature hide | The skin of the four Biolab creatures | `Art/Fauna/Creature_detail.png` (multiplied into its baked shading) | Gemini, prompt 22, 2026-12-15, `Tools/blender/build_creatures.py` |
| Lake foam | The net of foam along the lake's shore | `Art/Textures/water_foam.jpg` | Gemini, prompt 23, 2026-12-15, `Tools/pack_surfaces.py` |
| Crater soil | Inside a blast crater | `Art/Textures/ground_crater.jpg` | Gemini, prompt 16, 2026-12-03 |
| HUD frame | The iron frame round the minimap, selection and command card | `UI/Hud/hud_frame.png` | Gemini, prompt 17, 2026-12-03, `Tools/pack_hud_frame.py` |
| Ground detail | The meadow turf and burnt ground, close up | `Art/Textures/turf_lush.jpg`, `turf_dry.jpg`, `ground_burnt.jpg` | Gemini, 2026-11-20, `Tools/blender/pack_turf.py` |
| Blast marks | The marks an explosion leaves on the ground | `Art/Textures/scorch.jpg` | Gemini, 2026-11-20, `Tools/pack_marks.py` |
| Survey grid | Drawn over ground the player has never seen | `Art/Textures/fog_unknown.png` | Gemini, 2026-11-20, `Tools/pack_marks.py` |
| Cape fabric | The capes soldiers wear | `Art/Textures/cape_fabric.png` | "an image model", 2026-10-28 |
| Command-card emblems | Armory and Mech Bay upgrades, the orders | `Resources/Emblems/emblem_*.png` (20) | Gemini, prompt 19, 2026-12-03; **in the working tree, not yet committed** (another round) |
| Textures carried over from the C++ StarForge | Clouds, ore crystal, explosion sheet, particles, terrain macro, water normals, the app icon and the cursor | `clouds.jpg`, `crystal.jpg`, `explosion.jpg`, `particles.jpg`, `terrain-macro.jpg`, `water_n.jpg`, `Assets/icon.png`, `Assets/cursor.png` | "an image generator", tool not recorded |

What the game itself says: the Credits page names "Simon Gergely, with Google Gemini" and says
the title art and the Chronicle's plates were made with an image model for Quenchstone
(`UI/MenuController.cs`). It does not mention the portraits, the intro clip, the standards or the
textures.

Apart from the intro clip, whose sound came from the video model with its picture, no text a player reads, no voice and no music in the game is listed as generated. The Mech's
lines, the field manual and the Chronicle are written in the repository under the lore's rules
(`docs/lore/starforge-lore.md`, section 13), with Claude writing at the author's direction, which
is a judgement call for the disclosure below. Nothing is generated while the game runs.

## Not generated

- **Scans:** ground, rocks, trees, shrubs and the fern from Poly Haven (CC0).
- **Models:** the units, structures, Mechs and scenery are built in Blender by our own scripts
  (`Tools/blender/`); animals and the Biolab's creatures from Quaternius (CC0); the soldiers'
  skeleton and motion from KayKit (CC0); the field celebrants' bodies from Blender Studio's
  *Human Base Meshes* (CC0).
- **Effects:** the fire and explosion flipbooks are rendered from JangaFX's EmberGen
  simulations (CC0); flame, smoke and leaf sheets come from our own `Tools/make_*.py`.
- **Sound:** firearms from *The Free Firearm Sound Library*, impacts and wood from rubberduck,
  kheetor and AntumDeluge (all CC0, OpenGameArt); Kenney's sound packs (CC0); the vespers bell and
  the chant from Freesound (CC0); the ambience and the Mech's radio chirp synthesised by
  `Tools/make_audio.py`.
- **Music:** CC0 tracks from OpenGameArt (wolfgang, yoiyami, Joth, Samza, cynicmusic, Juhani
  Junkala, yd, Emma_MA).
- **Fonts:** Inter and Cinzel (OFL 1.1), Roboto Mono (Apache 2.0).

Full sources and licences: [`THIRD-PARTY.md`](../THIRD-PARTY.md).

## What Steam asks

Valve's Content Survey page (<https://partner.steamgames.com/doc/gettingstarted/contentsurvey>,
read 2026-12-04) says efficiency gains from AI-powered development tools are "not the focus" of
its generative-AI section. The section is about AI used to create content "that ships with your
game, and is consumed by players", such as artwork, sound, narrative and localisation. It
separates *Pre-Generated* content, made with AI tools during development, from *Live-Generated*
content, made while the game runs, which must also describe its guardrails. Pre-generated content
is reviewed like any other content against the Steam Distribution Agreement's promises: nothing
illegal or infringing, and a game consistent with its marketing. Quenchstone has pre-generated
content only. By that wording, the code Claude wrote is tooling and outside the question.

### Draft disclosure (for the Content Survey and the store page)

> Some artwork in Quenchstone was created with the help of generative image tools (mostly Google Gemini) during
> development: the
> title key art and the ten-second intro animation made from it (with its sound), the opponent's three portraits,
> six illustration plates in the in-game Chronicle, the knightly orders' banners, the command-card
> emblems, and several surface textures (hull plating, ground detail, crater soil, blast marks,
> the HUD frame and the fog-of-war survey grid). The prompts for the illustrations are published
> with the game's source.
> The 3D models, animations, scanned terrain and plants, the sound effects and music of the game itself were not made
> with AI; they are our own work or CC0 and CC BY work by others, credited in the game. No content is generated
> while the game is running.

(If the lines the Mech speaks and the Chronicle's text are counted as AI-assisted narrative, add:
"The in-game text was written with the assistance of an AI model under the author's direction.")

## The decision this is for: keep, disclose or replace

**Decided 2026-12-04 (the author's card): keep everything and disclose (option 1).** Still to do:
the Credits page (`UI/MenuController.cs`) should name every item in the table above, and the
draft disclosure should go into the Content Survey when a store page is made. What follows is the
comparison he decided on.

1. **Keep everything and disclose** (the draft above, and the Credits page widened to name every
   item). Cost: about an hour of text. Risk: Steam shows an "AI-generated content" notice on the
   store page. Some players filter or avoid such games, and the most visible pictures (key art,
   portraits, the intro) are exactly the generated ones.
2. **Replace the showcase art, keep and disclose the textures.** Commission or source a human-made
   key art, three portraits and the six plates. The intro clip would go or be rebuilt from the new
   key art. Cost: money or the author's time, and an artist's licence that allows redistribution
   in a public repository (CC0, CC BY or CC BY-NC, per `CLAUDE.md`). The disclosure remains but shrinks to
   textures, banners and emblems that no player looks at as art.
3. **Replace everything generated.** Cost: as above, plus new plating, ground, crater, mark and
   HUD textures. The CC0 scan libraries the project already uses could cover the ground and soil;
   the plating, emblems and banners would need to be made. The textures carried over from the C++
   game would need replacing too. Only this option removes the notice.

**Recommendation: option 2, done before any store page exists.** The key art, the portraits and
the intro are what a buyer sees first and what draws the objection. The textures are hard to tell
apart from authored ones, and disclosing them is honest and cheap. Until there is a store page,
nothing needs to change: the repository already records every item.
