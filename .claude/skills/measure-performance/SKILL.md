---
name: measure-performance
description: Benchmark the StarForge player, compare fps between builds, measure flicker/shimmer, take the gallery screenshot set, or run the AI evaluation. Use for any fps number, benchmark, gallery, burst or evaluation request.
---

# Measuring StarForge (player benchmark, flicker, gallery, evaluation)

Reasons, baselines and the adaptive-resolution rules: `Assets/StarForge/Scripts/Game/CLAUDE.md` — read it before interpreting a number or touching a quality preset.

## Before any run
1. `pmset -g batt` — record it with the number (a charging battery costs ~3 fps; Low Power Mode on battery).
2. Screen not locked: `ioreg -n Root -d1 -a | plutil -extract IOConsoleUsers json -o - -` and look for `CGSSessionScreenIsLocked` (a locked screen caps the player at 20 fps; only the user can unlock).
3. Editor idle and **not in play mode**; no other session using it (`ListAgents`, `Tools/editor.sh state`; the full slot protocol is step 3 of the `verify-change` skill).
4. Long runs: `caffeinate -dims -t 7200` in the background (display sleep stalls the Editor; the player needs the display too). `editor.sh eval` holds it itself.
5. Rebuild first if code changed: `Tools/editor.sh menu "StarForge/Build macOS Player (Apple silicon)"` (cached ~20 s).
6. Runs are silent by default: the test flags below start the player muted (listener volume 0; voices and mixer still run, so numbers should compare; no muted/unmuted fps pair yet) and Editor play started through `editor.sh` is muted (root `CLAUDE.md`, "Agent runs are silent"). Add `-sfsound` / call `AgentAudio.Hear` only when the user is meant to listen.

## Player benchmark (AI vs AI, seed 1000; baselines are 420 s runs, from when Mechs landed at ~4 min)
The Mech drop has taken seven minutes since 2026-11-04 (seed 1000: Mechs land at ~9:07 and ~9:15), so **`-sfbench 420` has no Mech in it** and its baselines' "with a Mech in view" numbers cannot be reproduced; use `-sfbench 740` (about 3 minutes of Mech, like the old runs; compare against another 740 s run) when Mechs are the point.
```bash
Builds/Quenchstone.app/Contents/MacOS/Quenchstone -sfbench 420 -sfplay -sfbenchout /tmp/starforge_bench.txt
```
- Always `-sfplay` (vsync + 60 cap = what a player sees). Without it the run is uncapped and bimodal (~9/60 ms).
- Compare averages and the render scale (*High* pays for load in resolution first, so a cost or a saving shows mostly in the scale) against a build measured the same way, in **alternating pairs** (the Neo is fanless and drifts ~1 ms as it heats). `-sfcap60` matches builds from before the uncapping fix.
- Read the report's `simulation ...`, `frames over 40 ms ...` and `frame timing:` lines before blaming rendering; the `frame timing:` GPU time is not usable on Metal.
- Presets and probes: `-sfquality high|balanced|battery` (runs a preset without saving it), `-sfshadows N`, `-sfdensity X`, `-sfseed N`, `-sfdebug`, `-sfshot <png> -sfshotat <s>` (seconds after the 8 s warm-up; an absolute path), `-sflook x,z[,zoom]` (holds the camera on a map position for the run: with `-sfshot` or `-sfburst` it photographs any spot on a seed; a gallery's log line gives each shot's focus); A/B switches `-sfnocloth` (the Mech banner rigid), `-sfnocapes` (no soldiers' capes), `-sfallcapes` (every soldier caped from training: the cape budget full), `-sfnofauna`, `-sfblocks` (units' flash, damage, build line and glow through property blocks again, off the SRP Batcher: the old way), `-sfnograze` (SF_Tree's edge-on leaf-card fade off), `-sfgrassold` (grass through Unity's instancing, no thinning or flowers), `-sfnoflowers`, `-sftune Global=a[,b,c,d]` (sets a shader global for the run: `_SF_GrassPixelShadow=1`, `_SF_TuneA=-1` for no meadow turf). `-sfvegprobe [zoom]` holds the camera on the densest wood (120 s, with `-sfholdscale 0.75`) to cost vegetation. Adaptive resolution and stalls: `-sfholdscale S`, `-sfminscale S`, `-sfmisshigh`/`-sfmisslow` (try an aim), `-sfcatchstall <path>` (samples the player during a stall over 1 s; the report's `stall catcher:` line counts stalls and samples), `-sflogshaders`, `-sfnoresident` (reasons in `Scripts/Game/CLAUDE.md`).
- **The report says what ran:** its `run:` line lists every `-sf` flag with the match and map seeds and the build GUID, and a run with `-sfshot`, `-sfburst` or a gallery is marked `NOT COMPARABLE` (the captures are timed with the frames): take fps from a run without them. A gallery's report goes to `<gallery dir>/starforge_bench.txt`.

## Flicker / shimmer (built player, camera still; never trust editor captures)
```bash
Builds/Quenchstone.app/Contents/MacOS/Quenchstone -sfbench 22 -sfquality high -sfburst /tmp/high.raw -sfburstat 8 -sfburstframes 60
python3 Tools/analyse_burst.py /tmp/high.raw
```
`-sfburstzoom 150` zooms out. Prints the share of vibrating pixels (up/down on consecutive frames) and flashes (single-frame bright pops; still ground counted apart from water and moving units) and writes a heatmap BMP.

## Gallery (before/after looks; use this, not editor captures — the Game view is ~810x375)
`-sfgallery <dir>` (`-sfgalleryquick` to stop early). Same shots every run: base close/mid, ore, shore, grove before/during/after fire, animal, songbird flock, overview, first fire-fight, the home base catching fire (`5g_house_catching`, `5h_house_fire`, `5i_house_fire_mid`, `5j_house_after`), Mechs (`9_mech_close`, `9b_mech_mid`, `9c_mech_other`, `9d_mech_fight_*`, `9e_mech_bay`). The terminal cannot record the screen; `-sfscreentest` (with `-logFile`) logs the sizes after four fullscreen/window switches.

## AI evaluation (Editor, play mode)
**Submit it as a job** (`queue.py submit --label <what> -- "eval quick"`, or `eval quick-unpinned` for the step pin's A/B (`Scripts/Game/CLAUDE.md`), estimate raised to 10/40 min for you, then `queue.py await <id>` in the background; `submit` starts the runner if none is up, and the hook refuses a direct `eval` outside your own window). The job runs `Tools/editor.sh eval quick` (720 s cap, ~6 min) or `eval full` (900 s, 5 games per opponent, ~27-35 min): it starts the run, keeps the display awake, and when the run ends prints the report (`persistentDataPath/starforge_ai_eval.txt`; per match: both sides' Mech Bay/Mech, the AI Mech's time by intent), one line per game and the exception count; exit 1 if the run stops without a report. Do not poll it. The runner clears the trial statics (`Commander.Suspended`/`IgnoreSites`, ...) itself. The time scale (8x), caps, game counts and seeds are what every recorded result was measured at: do not change them to save time (the step is pinned: every frame is one 0.1 s world step at 8x, so a fast Editor already runs a Quick at 10-14x and a slow one only takes longer; another scale changes the step, and the baselines would no longer compare). Behind other apps it keeps its frame rate, and so its speed, only at Interaction Mode No Throttling (`call StarForge.EditorTools.EditorThrottle.State` as a step of the job; `.NoThrottling` sets it). If it still crawls, bring it frontmost: `open -a /Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app`, unless the user is using the Mac (memory: no focus stealing). `AIEvalMenu.Replay` replays a game for behaviour only, not the result.

## Report
State the number, the preset/flags, the build, `pmset -g batt`, lock check, and which earlier build it was paired with.

## The eval step pin and the headless player (2026-12-03)
**Every evaluation frame is one 0.1 s world step at 8x** (`AIEvalRunner`'s pin, the user's card): a fast Editor now runs Quicks at 10-14x, a slow one only takes longer, and results from before 2026-12-03 compare with pinned runs only within the spread (`Assets/StarForge/Scripts/Game/CLAUDE.md`, Evaluation runner). The report's `clock:` and `influence:` lines say how it ran; `checksums` and `python3 Tools/player_eval.py diff A B` show where two runs part (any two do, 4-120 s in: Unity's crowd; compare per opponent over several runs; `player_eval.py trace A B` names the step and unit). **A built player runs it without the Editor:** `python3 Tools/queue.py player-eval quick|full` in the background (a short Editor job builds and snapshots the player, then it runs outside the Editor, one at a time, with the memory guard; 90-120 s a Quick; prefs, AI memory and the Editor's report untouched, checked by the script; details: the `editor-queue` skill). **Player Quicks stand in for Editor Quicks** (the user's card after the 2026-12-04 parity check, README › Game: The eval step pin and the headless player); a Full in the player has not been set against the Editor's.
