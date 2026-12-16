# Audio re-check with the sound-judge skill (backlog 76, 2026-12-16)

Report only: nothing was changed in sound or code. Methods are the skill's (`.claude/skills/sound-judge`):
features (all 122 clips), CLAP labels (108 effects/beds against 43 plain-word labels, plus two targeted
label sets), CLAP mood + `measure_music.py` (the 13 tracks), `seam` + wrap pictures (13 tracks and the 10
loop beds), spectrogram pictures for the doubtful ones. Code claims were checked by Grep against
`AudioDirector.cs` and neighbours. **Confidence** follows the skill's blind rates: **H** = two methods
agree and the picture is plain; **M** = CLAP top-3 plus plausible numbers; **L** = steady noise beds,
sub-second clips, or methods disagree (the skill's known weak spots: ~17/21 top-1 blind; noise beds and
bursts under 1 s are low confidence). The pooled CLAP label sets were written before looking, not tuned
per clip. Scratch output: `Temp/sj76/` (git-ignored).

## 1. Effects, one row per family (verdict: is it the sound its name and use say)

| Clip(s) | Verdict | Method | Conf. |
|---|---|---|---|
| `pistol_0-2` | pistol shot (CLAP top-1 0.44-0.52) | CLAP + centroid ~1 kHz | M-H |
| `rifle_0-3` | rifle/pistol (near-kin; CLAP splits rifle/pistol 0.41-0.46) | CLAP | M |
| `hmg_0-2` | a short gun burst; CLAP says pistol/railgun/rock-crush (`hmg_0` is the skill's known miss) | CLAP, features | L |
| `mech_gatling_0-1` | machine-gun burst (0.56 / 0.37), 9 onsets | CLAP + onsets | H |
| `mech_autocannon_0-2` | autocannon/grenade/MG family | CLAP | M |
| `cannon_0-2`, `blast_0-2`, `blastbig_0-1`, `mech_mortar_0-1`, `grenade_0-1`, `boom_0-3`, `bigboom_0` | heavy bang family (cannon/mine/big explosion/grenade, all within 0.05 of each other): right kind, kinds not separable by CLAP | CLAP | M (kind) / L (which) |
| `mech_missile_0-2` | blast/hiss launch, reads explosion/smoke hiss | CLAP | M |
| `bolt_0-1`, `pulse_0-1`, `mech_laser_0-1` | laser shot (0.26-0.38 top-1) | CLAP + pitched sweep | H |
| `mech_railgun_0-1` | laser/flash-bang-like bang with a pitched ring (0.24-0.29, no clear top) | CLAP, pitch 888 Hz | M-L |
| `mech_step_0-3` | heavy metal footstep (0.33-0.38 top-1) | CLAP | H |
| `mech_land`, `crush_0-1` | footstep/thud; plausible impact, nothing sharper | CLAP | L |
| `mech_servo_0-2` | **doubtful**: reads as an electronic beep/chirp (alarm 0.27-0.29, radio 0.37), 640-740 Hz tone, centroid 3.4-4 kHz, no motor texture | CLAP + features | M |
| `mech_radio_0-1` | radio chirp (0.32-0.36 top-1) | CLAP | H |
| `mech_drop` | a roar (fire/jet roar 0.31-0.33); fits a landing descent | CLAP | M |
| `mech_hum`, `engine_heavy` | machine hum / aircraft-like engine bed (jet/helicopter/spaceship roar, not a diesel; `engine_heavy` is the Mauler's engine bed: reads more jet than tank) | CLAP | M-L |
| `engine_tracks` | tracked clatter (footstep of heavy machine 0.21) | CLAP | M |
| `engine_hover` | pulsing machine bed; CLAP says energy hum/buzz, picture shows an even 0.228 s pulse: right for a hover craft | CLAP + picture | M |
| `mech_flamer` | broadband hiss (flatness 0.75, centroid 2.5 kHz): fits a flame, CLAP says static/MG | features, CLAP | L |
| `knife_0-1` | **doubtful**: metal clang/click, 0.35 s | CLAP | L |
| `hitmetal_0-2` | **doubtful** as "metal": CLAP rock/click; `hitmetal_1` is centroid 82 Hz, 81% under 120 Hz (a dull thud) | CLAP + features | M |
| `rock_0-1`, `mine_0-2` | clang/thud (mining/rock strikes); `mine_0/2` 95% under 120 Hz | CLAP + features | M |
| `crystal_0-2` | chime (0.19-0.23, 3rd/1st) | CLAP, pitched | M-L |
| `stomp_0` | thud/stomp (0.25), centroid 103 Hz, 92% under 120 Hz | CLAP | M |
| `thud_0`, `rumble_0` | deep thud/rumble; `rumble_0` top-1 "deep rumble" 0.36 | CLAP | M |
| `treecrash_0-2` | `_0`, `_1`: tree trunk falling and crashing (0.26 top-1, targeted set); `_2`: gunshot/ricochet-like | CLAP targeted | M / L |
| `treefall_0-2` | **doubtful**: CLAP reads laser/ricochet/knife (no label above 0.2); picture = ~14 evenly spaced 1.5-2.5 kHz transients, 1.9 s (a ratchet-like pattern; the skill's blind test also read the tree fall as a gun burst) | CLAP + picture | L |
| `shield_0` | force-field energy hum (0.25-0.36); unused in code (section 3, finding G) | CLAP, pitch 181 Hz | M |
| `smokepop_0`, `flashbang_0` | hiss (centroid 8.9 kHz) / short bang; neither confirmed by CLAP (click, MG) | features | L |
| `build_0` | **wrong sound for a placement**: a 5.0 s steady computer tone/chime (alarm 0.25, chime 0.25, computer 0.23; flatness 0.07, pitch 800 Hz, rms 0.41, the loudest SFX) | CLAP + picture-less numbers | H |
| `bell_hand` | bell (0.41 top-1) | CLAP | H |
| `bell_vespers` | a real bell with a partial stack, **but birds chirp over it from ~7 s** (CLAP top-1 "bird chirp" 0.30; picture shows bright vertical chirps at 7.5-8.8 s): a night-bell clip carrying day-bird sounds | CLAP + picture | M-H |

Ambience: `bird_0-5` bird chirp is top-1 or top-3 (0.27-0.40) but beside "radio chirp/alarm beep" (they are synthesised FM
chirps, as the audit says; flatness 0.00, pure tones) **M**; `chant` monks/low voices (0.41) **H**; `wind` wind blowing
(0.29, 24 s) **M-L**; `fire` reads water/static/flame (0.28-0.38, 10 s broadband noise, 7 onsets, no crackle in the
picture) and `water` reads flame/wind/static (0.16-0.23): **neither reads as its name** (the skill's known swap on
the synthesised beds) **L**, consistent with item 56.

Single-take and sub-bass notes (new, from `features`): `bigboom_0` (centroid 47 Hz, 95% under 120 Hz), `rumble_0` (73 Hz,
90%), `thud_0` (90 Hz, 84%), `stomp_0` (92%), `mine_0`/`mine_2` (95%/96%), `treecrash_0` (94%) carry nearly all their
energy where a laptop speaker does not reproduce it (`Tools/CLAUDE.md`: under-120 Hz share): expect them thin on the
MacBook. `ui_*` clips are 10-40 ms except `ui_attack/done/notice/promote` (0.4-0.6 s).

## 2. Loops and the music

How the game plays them (`AudioDirector.cs:882-883`): **calm tracks play through in turn (no loop)**; tension and
combat tracks **loop**, one random pick per mood start; beds loop (`Loop()`).

| Track / bed | Seam verdict | Evidence | Conf. |
|---|---|---|---|
| `music_tension_0` | **seam**: fades to ~1.5 s of near silence, restarts quiet; swell 7.4 | edge silence 1.55 s, wrap picture | H |
| `music_tension_1` | **seam**: 20 dB step, ends mid-level, starts on a loud drum hit (item 62) | numbers + picture | H |
| `music_tension_2` | **seam**: 2 s fade down to quiet, restarts at full level, 28 dB | numbers + picture | H |
| `music_combat_0.mp3` | **seam**: fades out, ~0.6 s near-silent gap, re-enters loud | edge silence 0.575 s + picture | H |
| `music_combat_1` | soft seam: loud bass-heavy end, start 6 dB lighter and bass much quieter (not a gap) | picture; numbers "seamless" | M |
| `music_combat_2` | seamless | numbers + picture | H |
| `music_combat_3` | **seam**: 2 s decay to quiet, restart at full level | numbers (37 dB) + picture | H |
| `engine_heavy`, `engine_tracks`, `mech_hum`, `mech_flamer` | seamless by numbers (heavy/hum picture plain; flamer is a noise bed) | numbers | M (flamer L) |
| `engine_hover` | numbers say "loudness jumps" (12 dB): **false alarm**, picture seamless; the 0.228 s beat slips ~16 ms per wrap (skill) | picture | M |
| `fire`, `water`, `wind` | seamless (synthesised with a 0.5 s crossfade; steady noise: the seam is not detectable either way) | numbers | L |
| `chant` (72 s) | 0.62 s of silence at the start, 84 dB step if looped; **not a loop** in code as far as read (`chantSrc` has its own fades) | numbers | L |
| calm_0/1/3/5, calm_2/4 (not looped) | numbers flag steps (4-17 dB; `calm_2`/`calm_4` 77-102 dB from edge silence) but a play-through track only has to end and start cleanly: `calm_4` 0.66 s lead + 1.92 s tail silence, `calm_2` 0.1 s lead | edge silence | H |

Calm pool (measure_music thresholds: major, minor < 0.5, dissonance < 0.05, swell < 3; CLAP `mood`):

| Track | measure_music | CLAP mood (calm margin) | Verdict |
|---|---|---|---|
| calm_0 | pass (A maj, 0.44, 0.033; 0-20 s 0.57 minor) | calm (+0.016) | calm, weak second opinion |
| calm_1 | pass (D maj, 0.47, 0.021; 0-20 s 0.65, 100-120 s 0.63 minor) | calm (+0.139) | **calm** (both agree) |
| calm_2.mp3 | pass (C maj, 0.29, swell 2.5; 0-20 s 0.96 minor, 20-40 s 0.63 and dissonance 0.092) | tense (-0.015) | unsettled opening; author to listen |
| calm_3 | pass, cleanest (B maj, 0.16) | **tense (-0.113)** | numbers say calm, CLAP says tense: unsettled |
| calm_4.mp3 | pass (C maj, 0.28) | calm (+0.017) | weak; synthwave palette; 2.6 s edge silence |
| calm_5 | pass but dissonance 0.049 (D maj, 0.40; 0-20 s 0.53 minor) | calm (+0.071) | **calm** (both agree) |

Level: `music.json` rms and `musicLoudness` 0.05: gain = min(1, 0.05/rms); calm_2 (0.0375) and calm_0 (0.052 in json)
play at full gain and at or just under the target; nothing is turned up. Peaks: tension_1 1.99, tension_2 2.53,
combat_2 1.60, combat_3 1.23, combat_0 1.19, calm_5 1.08 (float decode over full scale) but the per-track gain brings
every one far under 1.0 in the game (rms 0.2-0.46 -> gain 0.11-0.25), so the audit's "four peak 1.0" is harmless.

## 3. Audio audit 1 findings (items 60-65)

Marks: **confirmed** (re-measured or code-checked and holds), **changed** (holds, numbers differ), **wrong** (does not hold),
**not re-checked** (needs a run in the Editor or the player, outside this report).

| Item | Finding | Mark | How |
|---|---|---|---|
| 60 | (a) `PlayUI` re-pitches one shared source | confirmed | `AudioDirector.cs:620-625` |
| 60 | (b) six loop beds never paused at volume 0 | confirmed | only `Tanks()` and the chant pause (`:726`, `:591`); beds `Fade()`d only. Voice count not measured |
| 60 | (c) `lastPlayed` keyed on the clip array | confirmed | `:107, 544-548` |
| 60 | (d) `MechInbound` in game time | confirmed | `:283` (`Time.time`); one-shots and bell not held on pause: not re-checked |
| 60 | (d) select cue on empty selection / death pruning | confirmed | `OnSelect` ignores the `pruning` flag; `PlayerController.cs:142, 213, 319` invoke `SelectionChanged` |
| 60 | (e) `InterfaceVolume` does not reach in-match cues | confirmed | only `MenuController.cs:613` uses it |
| 60 | (f) combat/tension music over the debrief | confirmed | `AudioDirector.cs:837` `inMatch = world.running`; no `winner` test (the chant's `:590` has one) |
| 60 | (g) Lance plays the Mech railgun at full volume | confirmed | `:271` ignores `e.scale` |
| 60 | (g) `MachineGun` raises the rifle kind in `FireRoster` | confirmed | `GameWorld.Roster.cs:392-398` (`RaiseFire(..., 0)`) |
| 60 | (g) `shield` loaded, never played | confirmed | no use in `AudioDirector.cs`; clip itself is a force-field hum |
| 60 | (g) stale "Three 48 s stems" comment | confirmed | `SFAssetPostprocessor.cs:215` (line 203 in the audit) |
| 61 | `ui_*` spread ~32 dB in RMS (`ui_select` 0.006, `ui_notice` 0.258) | **wrong as measured** | today's files: `ui_select` rms 0.192 (peak 1.2 decoded), `ui_click` 0.155, `ui_notice` 0.258, `ui_promote` 0.195, `ui_attack` 0.079: spread ~10 dB in file rms. With the game's gains (hover 0.07, select 0.3, notice 0.18, done 0.4, alert 0.6, promote 0.5) effective rms runs 0.011 (hover) to 0.098 (promote), **~19 dB**; hover alone is the quiet one (a 12 ms click at 0.07, pitched 1.45x) |
| 61 | hover/select near silent | **changed**: select is not (0.058, comparable to place 0.058); the hover click (12 ms, effective rms 0.011, ~13 dB under the music's 0.05) is faint; CLAP hears `ui_click` and `ui_select` as clicks (0.39/0.44) | features + CLAP | M |
| 61 | silent in-match HUD clicks | not re-checked (code only; no HUD audio calls assumed) |
| 62 | `tension_0`: 1.28 s silence, swell 7.4 | **changed**: silence 1.55 s (lead 1.02, tail 0.53); swell 7.4 confirmed | edge silence, `measure_music` |
| 62 | `.mp3` not edge-trimmed | confirmed | `calm_4` 0.66/1.92 s, `combat_0` 0.19/0.39 s (a fade plus ~0.6 s dark in the picture), `calm_2` 0.1 s |
| 62 | `tension_1`, `tension_2`, `combat_1/2/3` "seamless" | **wrong** for `tension_1` (20 dB step), `tension_2` (28 dB), `combat_3` (decays then restarts full, 37 dB); `combat_1` soft seam; `combat_2` seamless | seam + pictures |
| 62 | `calm_0`, `calm_2` under the loudness floor; four tracks peak 1.0 | **changed**: calm_2 (0.0375) is the only one under target 0.05 (calm_0 0.052); peaks are scaled down by the gain, harmless | `music.json`, `AudioDirector.cs:885` |
| 62 | `calm_4` synthwave and `calm_2`'s 40 s minor opening fit the calm pool badly | `calm_2` confirmed (0-40 s minor 0.96/0.63, dissonance 0.092, CLAP tense); `calm_4` **changed**: measure_music passes, CLAP weak calm (+0.017), only the palette and the 2.6 s silence are the issue; `calm_3` (audit's "cleanest") reads **tense** to CLAP: disputed | measure_music + CLAP |
| 62 | menu = same calm rotation; music not ducked under chant/bell | not re-checked (code behaviour; chant and bell play in `AudioDirector`) |
| 63 | no `AudioMixer`, limiter, ducking, panning of beds, zoom | not re-checked beyond the code reads (hover/flamer/hum/water/fire are single sources, `waterSrc` is attenuated by zoom `:638` while others are not); peak/CPU need a run |
| 64 | unvoiced events (`UnitReady`, `Why`, `Wounded`, `Mended`, `CelebrantFell`, `Reckoning`, `PlantIgnited`) | confirmed | none handled in `AudioDirector.cs` |
| 64 | Pathfinder's flare raises no event | not re-checked (the flare code is at `GameWorld.Companies.cs:106`+) |
| 64 | Spitter/Razorwing play laser takes (`pulse`, `bolt`) | confirmed that those clips are laser shots (CLAP `bolt`/`pulse`/`mech_laser` = laser, 0.26-0.35); the mapping to the units not re-read |
| 64 | Skitter/Gorehorn/bites share `stomp_0` | clip confirmed a thud (centroid 103 Hz, 92% under 120 Hz: **thin on a laptop**); mapping not re-read |
| 64 | single-take hits (`bigboom_0`, `rumble_0`, `thud_0`, `stomp_0`, `build_0`, `flashbang_0`, `smokepop_0`) | confirmed (one file each in `Audio/Sfx`) |
| 64 | `build_0` is a 5 s computer noise | **confirmed** | CLAP alarm/chime/computer, pitch 800 Hz, flatness 0.07, rms 0.41 (loudest effect) |
| 64 | Marksman/Aegis/Swift share other weapons' takes | not re-checked (code mapping) |
| 65 | rain silent | confirmed | no rain/weather read in `AudioDirector.cs` |
| 65 | day birds at night | confirmed | `Birds()` (`:798-810`) has no night test; **new**: `bell_vespers.wav` itself contains bird chirps from ~7 s |
| 65 | synthesised birds/wind/water/fire | confirmed for the birds (pure FM chirps; CLAP puts "radio chirp/alarm" beside "bird"); `fire` and `water` do not read as fire and water (L) |

## 4. Open and not covered

- No listening: every verdict is a measurement; the "doubtful" rows (`mech_servo`, `knife`, `hitmetal`, `treefall`, `engine_heavy` as a
  Mauler) want the author's ear. Methods and their limits are the skill's (17/21 blind top-1; noise beds and bursts under 1 s L).
- Voice count, mixer peak and CPU (60b, 63) need a profiler run in the Editor.
- Gemini's audio understanding stays untested (the skill).
