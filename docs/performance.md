# MacBook Neo tuning

*Part of the [Quenchstone](../README.md) documentation. How the game holds its frame rate on an 8 GB fanless laptop, and what each setting costs.*

## MacBook Neo tuning

- A new map every match costs under half a second at load in the player: heights,
  splat weights, relief occlusion and the land beyond the rim are computed on
  worker threads, and the NavMesh bake of a 256 m map takes about 0.1 s.
- Forward+ rendering, 2× MSAA (tile memory on Apple GPUs), B10G11R11 HDR,
  two 2048 shadow cascades over 150 m, depth texture on, opaque texture on (the
  water refracts the lake bed through it), SRP Batcher.
- **Adaptive resolution** lowers render scale under sustained load with FSR
  upscaling, and backs off exponentially after failed climbs so it cannot
  oscillate (the lesson from the original's controller). With vsync on -- as a match
  always is -- a frame is shown for one refresh or two, so it judges the load by how
  often a frame misses its refresh (past the preset's limit -- 60% on *High*, 15% on the
  others -- it steps down; after a clean spell under a lower share, 35% on *High*, it tries a
  step up), not by frame length: a vsynced frame never measures under
  16.7 ms however light the load, so the old rule could never see room to climb, and one
  heavy fight left the picture at its floor for the rest of the match. The share settles
  well under the limit: on *High*, near 44%, about 42 fps.
- **Four graphics presets** in Settings ▸ Graphics, remembered between runs; *Ultra*
  (200 m of shadow from a 4096 map, 4x MSAA, grass out to 240 m, a floor of 0.75) is for
  stronger Macs and PCs and is unmeasured on the Neo. Changing any option under a preset
  makes it *Custom*, saved as such; setting the options back to a preset's makes it that
  preset again. The first three each trade the three things that actually cost on a fanless laptop: how far
  shadows are drawn, how much ground cover is grown, and how far the adaptive
  controller may drop before it gives frames back. *High* is the measurement
  below: the 150 m of shadow and full grass it had before the Mechs, with the render
  scale free to go down to 0.55 in the heaviest fights and let miss up to 60% of refreshes
  before it steps down: 35 fps is enough here, and the rest goes into a sharper picture;
  *Balanced* shortens shadows to 95 m and thins the grass to 0.6; *Battery* also drops
  MSAA and caps the render scale. Every preset aims at one 60 Hz refresh. (For a while,
  *High* aimed at 21.5 ms -- "about 46 fps", with 160 m of shadow, full grass and a floor
  of 0.80 -- which measured 47.6 fps uncapped; in a real match, with vsync, a 21.5 ms frame
  waits for the second refresh, and it ran at 39.) Bloom is clamped, so a single
  overbright pixel cannot bloom into a light of its own.
- **Preloaded shader variants** (`StarForge ▸ Build ▸ 5`): the recorded set of
  variants a real match renders is warmed at load, instead of Metal compiling the
  first explosion's pipeline state while it is on screen.
- Two upscalers were considered and one kept. **STP** (temporal) would be
  sharper at a given render scale, but it reprojects with motion vectors, and
  the terrain, unit and grass shaders here are hand-written without a motion
  vector pass — moving units would smear. **Adaptive Probe Volumes** were left
  out for the same kind of reason: the three custom shaders would each need
  their GI path reworked and the map rebaked, for bounce light that this open,
  sunlit map barely shows. Both are written down rather than half-done.
- Instanced overlays and pooled particles keep draw calls flat as battles grow;
  a spatial hash keeps target acquisition from going quadratic.
- **Any screen shape.** The interface is laid out on a panel of at least 1820×1080 logical
  pixels, widened or heightened to the screen's shape (UI Toolkit's *Expand* match): 1820×1139
  on the Neo (as before, within 0.2%), 2580×1080 at 21:9, 3840×1080 at 32:9, 1820×1365 at
  4:3. The old match, blending width and height from 1920×1080, squeezed the panel to 922
  px tall at 21:9 and 720 at 32:9, so the settings page showed five rows. Menu pages keep
  21:9's width, centred, on anything wider. `ResolutionTrials.Sweep`/`SweepHud` lay the menu
  and a match's HUD out at 21 sizes from 1024×768 to 5120×2880 (4:3, 5:4, 16:10, 16:9, 3:2,
  21:9, 32:9) and count elements past the screen, clipped labels and HUD blocks that overlap:
  none at any of them.
- **Frame pacing on any panel.** With vsync on, the frame-rate limit (60 by default) is kept
  by showing a frame every n-th refresh, so the picture never tears: 60 on a 120 Hz panel is
  every second refresh, and a panel 60 does not divide runs at the nearest whole share of its
  rate above the limit (72 on 144 Hz, every refresh at 75 or 90 Hz). With vsync off Unity's
  frame limiter keeps it. Adaptive resolution judges a miss against the frame budget, the
  shown interval or the limiter's, whichever is longer, and counts missed frames under a
  limiter as under vsync: so a 120 Hz panel steps down at the Neo's load and not at nearly
  every frame, and after a fight the scale climbs back under every plan
  (`ResolutionTrials.AdaptiveClimb` feeds the controller a made-up fight under seven plans,
  two of them on a stand-in 144 Hz and 75 Hz panel).
  Moved to a display with another refresh rate, the game plans the frame rate again. Only
  the Neo's 60 Hz panel has been measured.
- **Windows** builds are planned: the display and graphics code is platform-neutral (no
  Metal-only calls; the macOS-only stall sampler sits behind its test flag).
- Switching between full screen and a window (Settings ▸ Display, or the
  window's own controls) always sets a resolution of the display's shape.
  Switching the mode alone had left a window the size of the display, which
  macOS shrank to fit under the menu bar (2816×1526); going back to full screen
  stretched that over the panel and the stretched size was saved for the next
  launch. A stretched size saved by an older build is corrected at launch, and
  the window can now be resized. `-sfscreentest` switches four times, logs what
  the player reports and quits.

**StarForge ▸ Build macOS Player (Apple silicon)** writes `Builds/Quenchstone.app`.
To benchmark the player:

```bash
Builds/Quenchstone.app/Contents/MacOS/Quenchstone -sfbench 420 -sfplay -sfbenchout /tmp/starforge_bench.txt
```

It plays AI vs AI and writes average and percentile frame times, what the simulation
cost, and the render scale. Add `-sfplay` to run with vsync and the 60 cap, as a match does:
that is the frame rate a player sees, and the one to compare builds on. Without it, it runs
uncapped with vsync off.
`-sfquality high|balanced|battery|ultra|custom` runs a preset (or the saved Custom set)
without saving it; the report's `preset:` line names it with the screen mode and refresh rate,
and its `options:` line every graphics option in force. For visual
stability, `-sfburst /tmp/high.raw -sfburstat 8 -sfburstframes 60` (optionally
`-sfburstzoom 150`) holds the camera still and records consecutive final frames,
and `Tools/py Tools/analyse_burst.py /tmp/high.raw` reports and maps the pixels
that flicker: *vibrating* ones (up and down on consecutive frames) and *flashes*
(a pixel that turns bright for a frame or two), counting those on otherwise still
ground separately from water and moving units. On the same scene at *High*, the
grass fix took flashes on still ground from 137 to 7 in 120 frames (*Battery*,
without MSAA, had 38).

The app icon is `Assets/StarForge/Art/AppIcon.png`, made from `Assets/icon.png` by
`Tools/py Tools/make_app_icon.py` in the shape macOS 26 expects (a different shape
is shown shrunk onto a grey plate). The build re-registers the app with Launch
Services, since macOS otherwise keeps the icon it cached from the first build.

Measured on the MacBook Neo (Mono build, full screen at 2816×1762, *High*
preset, 200 s of a Commander-vs-Commander match, the same build and map the
screenshots come from):

| | |
|---|---|
| Average | 17.6 ms (56.7 fps) |
| p50 / p95 / p99 | 16.7 / 27.5 / 33.3 ms |
| Worst frame | 149 ms |
| Peak load | 126 entities, 4 projectiles in flight |
| Render scale | settled at 0.70 (adaptive, FSR-upscaled) |

After the beaches, wading, crushable boulders, the new water, glowing ore and
tread marks, a 120 s run of the same benchmark averaged 17.7 ms (56.6 fps), with
p50 / p95 / p99 of 17.3 / 21.1 / 24.1 ms and a worst frame of 66 ms. With the new
weapon effects, the surround beyond the rim and the real splat map as well, it
averaged 17.7 ms (56.6 fps) again, worst frame 67 ms. With the trees and
bushes, craters, the refracting water (which turns on the opaque colour copy),
wakes and the new ore, it averaged 18.0 ms (55.6 fps), p50 / p95 / p99 of
16.7 / 33.1 / 33.4 ms and a worst frame of 67 ms: the median still holds 60 Hz,
but about one frame in twenty now misses it. With the grown trees and their
decimated far copies, the lit smoke, the gentler craters and the map built at
load (on the benchmark's fixed seed), it averaged 17.6 ms (56.8 fps), p50 / p95 /
p99 of 17.1 / 22.3 / 25.0 ms and a worst frame of 33 ms — back to where it was
before the vegetation. Building the map took 0.45 s of the load (terrain 89 ms,
textures 133 ms, objects 114 ms, NavMesh 112 ms).

On Unity 6000.6.1f1 the benchmark changed shape: frames capped at 60 come out
quantised to whole refreshes (16.7 or 33.3 ms), and uncapped ones alternate
between about 9 and 60 ms, so percentiles no longer compare across versions and
the average is the number to watch. (The benchmark also turned out to have run
capped all along: `GameBootstrap` sets the play cap after the benchmark had lifted
it; it now lifts it again once everything has started, and `-sfcap60` keeps the
cap for comparisons with older builds.) With the scanned ground and rocks, the
new flora (880 plants, up from 507), the animals, the new fire, ore and water,
and the recorded audio and music, paired 90 s runs alternating with the build
from just before them, both capped at 60 on the same warm machine, averaged
18.99 / 18.79 ms against 19.17 / 18.31 ms: the same, within the noise. Getting
there took two savings: the terrain samples only the layers present at a pixel,
at the one scale in use (sampling all four layers at both scales had cost about
a millisecond), and ferns and reeds cast no shadows and are not drawn beyond
about 100 m. Uncapped on a cooled-down machine the final build averaged 17.3 ms (57.7 fps),
worst frame 99 ms; in the gallery run that reached a battle, the music's combat
layer was up for 21 s of it. Building the map now takes about 0.55 s of the load
(terrain 99 ms, textures 161 ms, objects 163 ms, NavMesh 130 ms). The Neo has no
fan, so back-to-back runs drift by a millisecond as it warms: compare builds in
alternating pairs. The round after that — fire in every kind of plant, the real
gun recordings, the felled-tree sounds and the ground-feeding songbird flocks —
cost nothing measurable: two uncapped 60 s runs averaged 17.4 and 18.6 ms, which
is the machine's own cool-to-warm drift.

**With the Mechs**, measured the way a match plays. The benchmark used to run uncapped with
vsync off, which is not how anyone plays: `-sfplay` keeps vsync and the 60 cap. Over 420 s --
long enough, with the two-minute drop it had then, for both Mechs to land at about four minutes and fight, the camera following the
heaviest action -- on the MacBook Neo, plugged in. (Since 2026-11-04 the drop takes seven
minutes and the Mechs land at about nine, so a 420 s run no longer has one: `-sfbench 240 -sfskipto mech` plays
the match up to the landing fast and unmeasured, about 40 s, and measures from there. No number in this section was
measured that way.)

**The frame-rate aim today.** Once 35 fps was enough (2026-11-04), *High* stopped holding about
50 and gave the difference to resolution: it now steps down past 60% missed refreshes and tries
a step up under 35%, where it was 28% and 10%. Seed 1000, Unity 6000.6.8f1, battery full, one
build, each aim twice in mirror order:

| Steps down past / climbs under | Average | Frames with a Mech in view | Render scale (with a Mech in view) | Worst 5 s | Frames over 40 ms |
|---|---|---|---|---|---|
| **60% / 35%, *High* today** | **41.5, 41.8 fps** | **41.3, 42.2 fps** | **0.76, 0.77 (0.72, 0.73)** | **36.4, 36.8 fps** | **39, 39** |
| 28% / 10%, before | 51.4, 51.2 fps | 51.7, 50.6 fps | 0.63, 0.64 (0.59, 0.61) | 46.2, 45.2 fps | 40, 28 |
| 70% / 45%, measured and not taken: its worst 5 s fell under 35 | 38.8, 39.4 fps | 40.2, 38.9 fps | 0.83, 0.80 (0.77, 0.77) | 34.6, 34.2 fps | 36, 48 |

That is 1.45x the pixels for about 10 fps, in a Mech fight as in the match's average. The preset
itself, with no aim flags: 42.0 fps, 41.8 with a Mech in view, scale 0.78 (0.74), worst 5 s 36.6;
a 20-minute match on another seed, 41.9, 41.6, 0.78 (0.73), 37.0; in the rain, 41.7, 41.9, 0.77
(0.72), 36.6. At 42 fps on a 60 Hz panel frames cannot all stay on screen equally long, so expect
motion less even as well as slower. With 200
extra rigged soldiers following the fight, one run each: 41.4 fps (41.9 with a Mech in view),
scale 0.67 (0.62), worst 5 s 37.0, against 49.0 (46.5), 0.56 (0.55), 41.6 at the old aim, which
had run out of resolution: there the soldiers came off the frame rate, at the new aim off the
picture, with 0.05 of its scale to spare.

**Before that**, all at or around the old aim:

| | Average | Frames with a Mech in view | Render scale (average) |
|---|---|---|---|
| **High** (150 m shadows, full grass, steps down past ~28% missed refreshes, floor 0.55), two runs | **20.3 ms (49.3 fps)** | **21.2 ms (47.3 fps)** | 0.62 (0.56 with a Mech in view) |
| the same with a 0.60 floor, before the Mechs were fitted out at the drop | 20.1 ms (49.8 fps) | 20.0 ms (50.1 fps) | 0.69 |
| the same with 160 m shadows | 21.2 ms (47.1 fps) | 22.1 ms (45.3 fps) | 0.68 |
| the same with 160 m and a 0.70 floor | 22.1 ms (45.3 fps) | 23.5 ms (42.6 fps) | 0.74 |
| 120 m, grass 0.85, steps down past 15% | 19.0 ms (52.6 fps) | 19.9 ms (50.1 fps) | 0.64 |
| *Balanced* (95 m, grass 0.6), battery charging | 19.6 ms (51.1 fps) | 20.7 ms (48.4 fps) | 0.63 |

The first row was that round's final build. Once the Mechs were fitted out for the fight at the drop,
the benchmark's got rotary cannons and missile racks against the armies they faced -- the
busiest weapons there are -- and frames with a Mech in view fell to 43.4-46.0 fps at the 0.60
floor. A missile now lays a smoke puff every 1.5 m for about a second (every 0.9 m for two,
several hundred soft puffs a salvo), a rotary cannon throws up a hit every sixth round rather
than every fourth, and the floor went down to 0.55, where only the heaviest fights take it.
(Before the second row, the same values given on the command line measured 50.0 / 49.6 fps. Two runs in between came out at exactly 20 fps: the Mac had locked
its screen, and behind a lock screen the game only gets about 20 frames a second shown.)
Runs made while the battery was charging came out about 3 fps lower than with it full, so
note the power state with every number.
The simulated fire and explosion flipbooks (with the explosion's 384-pixel frames), the blast
shoves, the falling casings and the cloth banners (then on the Foundries) cost nothing measurable: run in turn against
the build from before them (30 September), on *High*, plugged in with the battery full, the
old build averaged 49.0 and 49.7 fps and the new one 49.4 and 50.2 (with a Mech in view
46.3 / 49.3 against 47.2 / 45.5, within the old build's own spread). Once more with the final build (banner
check once a second, a cap on how long blasts keep a wreck lying, a quieter forest fire):
50.0 against 50.4 fps, with a Mech in view 47.6 / 47.0.
**The wider roster** (the new infantry, tanks, aircraft, workers, creatures and their
buildings, with both AIs fielding them) costs nothing measurable either. On Unity 6000.6.7,
High, plugged in with the battery full, the roster build averaged 50.0 fps (49.6 with a Mech
in view, render scale 0.67) against 49.5 (48.7, 0.63) for the build from 21 October before it.
On a second map (seed 1074, where one side goes the creature path; 540 s, run old, new, new,
old) it averaged 46.5 and 47.9 against 45.0 and 45.1 (with a Mech in view 43.9 / 47.5 against
41.3 / 42.7); a lone first run of it at 43.2 had come straight after two other benchmarks,
on a warm Mac. **The capes** (`-sfnocapes` turns them off) cost nothing measurable in a match: on seed
1000 with them, without, with them again, 51.1, 51.2 and 50.3 fps -- a match there promotes
few soldiers (3-5 capes at most, 2-3 of them cloth at once). The full budget, 24 capes as
cloth at once, has not been measured on the player; in the Editor, 24 against none in a crowd
of 200 made no difference beyond its frame-to-frame spread of a few milliseconds, and the
trimmed cape (210 cloth particles, was 182) the same: 12.8 / 13.3, 13.4 / 13.6 ms with cloth /
at rest, with 40 soldiers standing 0 frames over 0.1 s either way. 0
exceptions in all eleven runs.

**The birds, the trees' leaf cards and unit surfaces** (2026-11-19, Unity 6000.6.9). Eagles now soar on held wings and lean into their
turn, songbirds stand with their wings shut, a leaf card seen edge-on fades out instead of smearing into streaks round the crown, and a
unit's hit flash, damage, construction line and ore glow go on materials of its own instead of per-renderer overrides (which took every
working Digger, hurt unit and building site off the fast batched path: frozen 243 s into a match, 164 of 384 unit renderers, and
set-pass calls a frame fell from about 340 to about 120). On this benchmark none of it costs or gains anything that can be measured:
with the render scale held at 0.75, 44.1 and 44.5 fps without the changes against 44.2 and 43.7 with them (alternating runs, battery
charging), the render thread at 3.0-3.1 ms either way.

**The meadow, the leaves and fire on buildings** (2026-11-20). A turf under the grass, narrower blades that widen with distance, drifts
of colour and wildflowers, grass drawn from one GPU buffer, leaves with their own lighting, and a building fire that stands on the real
roof. Against the build of the day before, with the render scale held at 0.75 and the old combat rules on both (7-minute runs,
alternating, plugged in at 100%): 45.4, 45.4 and 44.9 fps before, 44.6 and 45.0 after. The first version read 44.7 and 44.3: its turf
worked out a noise for every terrain pixel, and taking the drifts from the variation texture the terrain already reads gave that back. So the
new look costs nothing that can be measured, and nothing was gained either: with the camera held on the densest wood, halving the
grass, a cheaper leaf shadow and skipping the opaque-colour copy each moved the frame rate by less than the runs differ among
themselves. Still-camera bursts at that wood: 1.7% of pixels vibrating with the grass's sun shadow taken per vertex or per pixel alike.

**The turf's own surface** (2026-11-20, a later build with the day's other changes in it). Under the grass and on burnt ground the
terrain now takes its detail from three top-down ground pictures made for this project with an image model. On one build, with the
textures on, off, off and on again (7-minute runs, render scale held at 0.75, plugged in at 100%): 39.9 and 40.9 fps with them, 40.9
and 39.9 without. Two runs of the same setting differ by more than the two settings do, so they cost nothing that can be measured.
Still-camera bursts at the wood: 1.6-2.0% of pixels vibrating with them over two runs, 1.7% without. A rule added with them draws any
face steeper than a unit can climb as rock whatever the ground painted there says; it changes almost nothing on the test map. One
cliff face that looks streaked from close up was traced to the rock picture being drawn 1.8 times taller than wide on walls. That
stretch stays: from the distances a match is played at it is what makes a terrace read as a cliff, and unstretched the same walls
came out darker and flatter.

**Battle marks, the lakes and damaged hulls** (2026-11-20, the same day's last round). Tread marks that lie once along a lane and at
most three deep on any pixel, blast marks and a damage mask for the hulls from pictures made for this project, a calmer lake surface
whose caustics are read only in the shallows, and a survey grid over ground nobody has seen. Against the build just before them
(7-minute runs, old, new, new and old again, render scale held at 0.75, plugged in at 100%): 42.8 and 41.5 fps before, 41.6 and 41.7
after, the render thread at 2.6-2.8 ms either way, and 43 and 26 frames longer than 41.7 ms before against 19 and 17 after. Half a
frame a second apart, less than the two old runs differ between themselves: nothing that can be measured, in either direction. The
survey grid is not in that figure, since a benchmark is watched without fog of war; what it costs in a played match has not been
measured. Still-camera bursts at a base, four a build: 12.7-14.7% of pixels vibrating before, 14.0-14.9% after (a base is full of moving
vehicles and waving grass, so far more than at the wood, and the same on both). Single-frame flashes on still ground came out anywhere
from 258 to 491 before and from 272 to 678 after; placed on their frames (722 of the 755 in the new build's last two bursts looked at),
they are the lit edges of vehicles driving past, not sparkle on the ground or on the tread marks.

The median frame is a full 60 Hz refresh (16.7 ms), and the average is how often one is
missed. Getting there took three findings, each measured on this benchmark:

- *High* had been re-aimed at 21.5 ms ("about 46 fps") and measured uncapped at 47.6 fps.
  With vsync, a frame that misses 16.7 ms is shown for 33.3: it ran at **39 fps** (35.6 with
  a Mech in view), the render scale pinned at its floor. Aimed at one refresh
  again, 45.2.
- The adaptive controller could not climb back under vsync (see above), so every match
  after its first big fight stayed at the lowest resolution.
- A Mech in the picture costs about 5 ms of GPU -- mostly the fight it is in: mortar and
  railgun blasts, felled trees, fire -- and at 0.60 of the resolution the frame still missed
  its refresh, so the cost that does not shrink with resolution had to come down. With a
  Mech in view: 43.3 fps at 160 m of shadow and full grass, 46.1 at 110 m, 49.2 at 110 m
  with grass at 0.7.

The report also says what each long frame spent where: of 1,879 frames over 40 ms in a
420 s uncapped run, 14 had a slow simulation step (the AIs and both Mech brains together stay
under 6 ms at p99, the Mech brains under 1 ms), 10 a garbage collection and 7 a NavMesh island
build. Uncapped runs on this Unity version come out bimodal -- frames of 8 ms and of 60-80 ms
-- so compare builds on `-sfplay`. Unity's per-frame GPU timings on Metal are not usable for
this: they overlap from one frame to the next (a GPU time longer than the frame).

After replacing the crowns with leaf cards, the deer with the animated
animals and the music with recorded tracks, alternating 90 s capped runs came to
19.35 / 19.59 ms against 18.89 / 18.30 ms for the build from before all of this
round's art: about a millisecond, of which the animals are about 0.3 ms
(`-sfnofauna` leaves them out for measuring) and most of the rest the leaf
cards, the one alpha-tested surface in the game.

Mauler shells did no damage at 60 fps before this edition: a shell's flight time
lands it on an aim point above the target's base, and it was retired there
without ever touching the ground, so it vanished without exploding. Only the long
frames of the AI evaluation's accelerated clock carried shells into the ground.
Shells now burst when their flight time is up.

The panel refreshes at 60 Hz, so the median is a full 60 Hz frame and the
average is really a measure of how often that is missed. For scale: the build
*before* this edition's lighting, ground cover, unit shader, destruction and
atmosphere work, benchmarked the same way on the same machine an hour earlier
(100 s rather than 200 s, so the match content differs), averaged 17.7 ms
(56.6 fps) — all of it together costs about a frame in a hundred, because the
expensive parts were
chosen to reuse passes that already existed (the fog-of-war pass carries the
atmosphere and the blast refraction; SSAO reads the depth texture that pass
already needs; clutter is instanced per chunk; cloud shadows are a light cookie).

One hitch remains: the worst frame in a match is around 150 ms. Preloading the
recorded shader variants and warming the debris prefabs at match start removed
the other two (a 1.4 s first-explosion stall and a 200 ms one when the first
structure came apart); this last one is not yet identified.

![A blast: fireball, thrown debris, scorched ground and a damaged Sentinel glowing through its seams](explosion.png)
