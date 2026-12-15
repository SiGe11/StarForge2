# Audio audit 1 (Gemini, 2026-12-15): UNVERIFIED

> **Read this first.** This is a read-only audit of the game's audio, made by a low-tier Gemini
> model and pasted in by the author on 2026-12-15. **Nothing in it has been checked.** Line numbers,
> measured values, file names and claims about the code may be wrong or stale. A session that takes
> up one of the backlog items built from it (60-65 in [backlog.md](backlog.md)) **first verifies
> each finding it acts on** against the code and a fresh measurement (`Tools/measure_music.py`, the
> audio notes in `Tools/CLAUDE.md` and `Assets/StarForge/Scripts/View/CLAUDE.md`), and drops what
> does not hold. Kept as received apart from: the tool log at the top removed, absolute
> `file:///` links made relative to this folder.
>
> Backlog split: 60 code fixes, 61 UI sound levels and HUD clicks, 62 music loops, levels and pool,
> 63 mix architecture (mixer, ducking, panning, zoom), 64 missing cues and foley, 65 weather and
> night ambience. Overlaps: 36 (more music), 55 (voices), 56 (ambient beds and effects).

No files were modified. Below is a full read-only audit of the game's audio system—playback architecture ([AudioDirector.cs](../Assets/StarForge/Scripts/View/AudioDirector.cs)), asset pipeline ([make_audio.py](../Tools/make_audio.py), [measure_music.py](../Tools/measure_music.py), [SceneAssembler.cs](../Assets/StarForge/Editor/SceneAssembler.cs), [SFAssetPostprocessor.cs](../Assets/StarForge/Editor/SFAssetPostprocessor.cs)), UI integration ([MenuController.cs](../Assets/StarForge/UI/MenuController.cs), [HUDController.cs](../Assets/StarForge/UI/HUDController.cs)), and measured asset metrics across `Assets/StarForge/Audio/`.

---

## 1. What's Already Strong
- **Weapon & Blast Design (`Tools/make_audio.py`)**: Layering near + delayed far firearm takes with ground slapback, rolling tails, soft-clipping (`tanh`), and 45 Hz high-pass filtering (`hipass_lin`) avoids sub-bass headroom loss on laptop speakers and gives guns/blasts solid presence.
- **Voice Stealing & Tank Voices (`AudioDirector`)**: `FreeVoice()` steals the voice nearest completion rather than round-robining over long explosion tails; `Tanks()` tracks up to 3 loudest Maulers/tracked Mechs with independent engine load vs. track-clatter speed and pauses idle loops.
- **Music Loudness Matching & Night Liturgy**: `music.json` RMS scaling keeps tracks near `musicLoudness = 0.05` instead of raw full-scale, and `NightBell` + `chant.wav` give night maps distinct atmosphere.
- **Licence Hygiene**: `Tools/check_licences.py --offline` passes cleanly (`0 problem(s), 0 warning(s)` across all 378 media assets).

---

## 2. Bugs & Playback Defects (Observed in Code & Measurements)

### A. `PlayUI()` clobbers pitch of already-playing UI/radio sounds
- In [AudioDirector.cs:620-625](../Assets/StarForge/Scripts/View/AudioDirector.cs#L620-L625), a single `AudioSource` (`ui`) is shared for menu hovers/clicks, order cues, alerts, and `mechRadio` / `SquadReport` chirps.
- Setting `ui.pitch = pitch;` before `ui.PlayOneShot(...)` **re-pitches any clip already playing on `ui`**—e.g. a `MenuCue.Hover` (`pitch = 1.45f`) or `MenuCue.Back` (`0.85f`) warps an active `uiDone` (0.54 s), `uiAttack` (0.61 s), or `mechRadio` (0.42 s) mid-playback.

### B. Severe UI Clip Loudness Mismatch (~32 dB spread)
Measured from `Assets/StarForge/Audio/Sfx/ui_*.ogg`:
- `ui_select.ogg`: `0.04 s`, `rms=0.0061`, `peak=0.042` (-27.5 dBFS)
- `ui_click.ogg`: `0.01 s`, `rms=0.0244`, `peak=0.035` (-29.1 dBFS)
- `ui_place.ogg`: `0.19 s`, `rms=0.0443`, `peak=0.289`
- `ui_done.ogg`: `0.54 s`, `rms=0.1743`, `peak=0.861`
- `ui_promote.ogg`: `0.38 s`, `rms=0.1945`, `peak=0.899`
- `ui_notice.ogg`: `0.49 s`, `rms=0.2580`, `peak=0.901`

`ui_select` has ~42× lower RMS than `ui_notice`. Meanwhile `MenuCue.Hover` plays `ui_click` (`peak=0.035`) at `0.07f * gain` (~0.0017 peak after `0.7` master), making hover/select nearly inaudible compared to `ui_notice`/`ui_done`/`ui_promote`.

### C. 6 Silent Loop Beds Still Burn Voices Out of Unity's 32-Voice Limit
- [AudioManager.asset:14](../ProjectSettings/AudioManager.asset#L14) sets `m_RealVoiceCount: 32`.
- `Tanks()` pauses unused `engine`/`tracks` sources with the explicit comment at [AudioDirector.cs:723-724](../Assets/StarForge/Scripts/View/AudioDirector.cs#L723-L724): *"Unity mixes 32 voices, and six silent loops held six of them."*
- However, `waterSrc`, `fireSrc`, `hoverSrc`, `humSrc`, `coreSrc`, and `flamerSrc` are all started with `Loop()` in `Awake()` and **never paused** when faded to `0f` ([AudioDirector.cs:638-643](../Assets/StarForge/Scripts/View/AudioDirector.cs#L638-L643)). That permanently holds 6 voices at zero volume (7 with `windSrc`, 8–9 with `music`, up to 15 when 3 Maulers are active).

### D. Global `lastPlayed` `minGap` Throttles Neighbouring Units
- [AudioDirector.cs:493-497, 541-555](../Assets/StarForge/Scripts/View/AudioDirector.cs#L493-L497) keys `lastPlayed` on the shared `AudioClip[]` array (`(object)takes`).
- For large `minGap`s—`mechGatling` (`0.52s`), `build` (`0.50s`), `mechRailgun` (`0.30s`), `mechMortar` (`0.20s`), `mechServo` (`0.20s`), `treeCrash` (`0.15s`)—a distant unit at the edge of vision (`att >= 0.02f`) firing first will mute a unit right under the camera for up to half a second (e.g. two Mechs dueling with Gatlings or Railguns).

### E. Game Speed (`Time.timeScale`) & Pause Desyncs
- `MechInbound` schedules the 6.5 s `mech_drop.wav` at `Time.time + GameWorld.MechInboundLead - 5.3f` ([AudioDirector.cs:283](../Assets/StarForge/Scripts/View/AudioDirector.cs#L283)). At `2x` speed (`Time.timeScale = 2f`), 5.3 s of game time is only 2.65 s of real time, so the Mech lands halfway through its descent roar.
- Pausing (`Time.timeScale == 0`) pauses `tanks`, `hoverSrc`, `humSrc`, `flamerSrc`, `coreSrc`, and `chantSrc`, and gates `Birds()`/`Mining()`, **but does not pause** active one-shots in `voices` (e.g., `mech_drop`, 5 s `blastbig`) or `bellSrc`, nor does it prevent `SelectionChanged` if triggered.
- Also in `PlayerController.cs:142` (`Selection.RemoveAll(...)` pruning dead/deserted/unseen units) and `PlayerController.cs:213` (clicking empty ground to deselect), `SelectionChanged` fires and plays `uiSelect`—so unit deaths or clicking empty ground trigger a selection click!

### F. `GameSettings.InterfaceVolume` Doesn't Cover In-Game UI/Alerts
- `MenuData.cs` defines `InterfaceVolume` (`sf_vol_ui`), which scales `MenuController.Sound()` ([MenuController.cs:613](../Assets/StarForge/UI/MenuController.cs#L613)), **but** in-game `AudioDirector` UI cues (`OnSelect`, `OnOrder`, `UnderAttack`, `StructureComplete`, `Refused`, `Promoted`, `Notice`) ignore `InterfaceVolume` and scale only by `masterVolume`.

### G. Minor Code / Asset Wiring Issues
- **Unused asset**: `SoundBank.shield` (`Assets/StarForge/Audio/Sfx/shield_0.ogg`) is loaded by [SceneAssembler.cs:348](../Assets/StarForge/Editor/SceneAssembler.cs#L348) and serialized in `Battlefield.unity`, but never played anywhere in `AudioDirector.cs`.
- **Legacy MachineGun event fallback**: In [GameWorld.Roster.cs:392-398](../Assets/StarForge/Scripts/World/GameWorld.Roster.cs#L392-L398), `WeaponKind.MachineGun` raises `projectileKind = 0` (rifle) instead of `ProjMG` when hitting `FireRoster` (e.g. under `TacticalRules.LegacyRounds`).
- **`MechHunter` Railgun scale ignored**: `WeaponKind.Lance` raises `Beam` with `projectileKind = (int)MechWeapon.Railgun` and `scale = 0.7f` ([GameWorld.Roster.cs:468-469](../Assets/StarForge/Scripts/World/GameWorld.Roster.cs#L468-L469)), but [AudioDirector.cs:271](../Assets/StarForge/Scripts/View/AudioDirector.cs#L271) ignores `e.scale`, so an infantry Mech-Hunter fires at full Mech Railgun volume (`1.0f`).
- **Stale comment**: [SFAssetPostprocessor.cs:203](../Assets/StarForge/Editor/SFAssetPostprocessor.cs#L203) says `// Three 48 s stems` (there are now 13 tracks).

---

## 3. Music Audit & Suggestions

Running `Tools/measure_music.py` and checking edge silence / peaks across all 13 tracks in `Assets/StarForge/Audio/Music/`:

| Track | Key | `minor_share` | `dissonance` | `dynamic_swell` | `lead_sil` / `trail_sil` | Peak / RMS | Notes |
|---|---|---|---|---|---|---|---|
| `music_calm_0.ogg` | A major | 0.44 | 0.033 | 1.6 | 0.00s / 0.00s | 0.354 / 0.046 | 0–20s segment is `0.57` minor |
| `music_calm_1.ogg` | D major | 0.47 | 0.021 | 2.0 | 0.00s / 0.00s | 0.485 / 0.069 | 0–20s (`0.65`) & 100–120s (`0.63`) minor |
| `music_calm_2.mp3` | C major | 0.29 | 0.039 | 2.5 | 0.11s / 0.00s | 0.260 / 0.036 | 0–40s is `0.96` & `0.63` minor; untrimmed `.mp3` |
| `music_calm_3.ogg` | B major | 0.16 | 0.035 | 1.6 | 0.00s / 0.00s | 0.283 / 0.060 | Cleanest calm fit |
| `music_calm_4.mp3` | C major | 0.28 | 0.028 | 2.8 | **0.64s / 1.91s** | 0.913 / 0.086 | 2.55s edge silence; Synthwave clashes stylistically with orchestral set |
| `music_calm_5.ogg` | D major | 0.40 | 0.049 | 1.9 | 0.00s / 0.00s | 0.795 / 0.120 | Short (46.5s); 0–20s is `0.53` minor |
| `music_tension_0.ogg` | A minor | 0.38 | 0.163 | **7.4** | **0.76s / 0.52s** | 0.523 / 0.068 | **1.28s dead gap every loop**; huge dynamic lurch (`7.4`) |
| `music_tension_1.ogg` | C minor | 0.45 | 0.105 | 1.7 | 0.00s / 0.00s | **1.000** / 0.212 | Seamless, consistent tension |
| `music_tension_2.ogg` | E minor | 0.43 | 0.085 | 2.6 | 0.00s / 0.00s | **1.000** / 0.331 | Seamless |
| `music_combat_0.mp3` | C major | 0.33 | 0.054 | 1.4 | 0.17s / 0.00s | 0.896 / 0.221 | Slight MP3 lead gap on loop wrap |
| `music_combat_1.ogg` | C major | 0.52 | 0.073 | 1.4 | 0.00s / 0.00s | 0.812 / 0.174 | Seamless |
| `music_combat_2.ogg` | F major | 0.38 | 0.069 | 1.4 | 0.00s / 0.00s | **1.000** / 0.372 | Seamless |
| `music_combat_3.ogg` | G major | 0.71 | 0.037 | 1.4 | 0.05s / 0.05s | **1.000** / 0.160 | Seamless |

### Music Suggestions
1. **Fix `music_tension_0.ogg` and `.mp3` loop seams**: `make_audio.py` only trims silence on `.wav` sources encoded to `.ogg`, leaving `.mp3` and `.ogg` sources untrimmed. `music_tension_0.ogg` has a 1.28 s silence gap on every loop and `dynamic_swell=7.4` (so its quiet sections drop far below `musicLoudness` while its loud peaks spike). Trimming/crossfading loop edges across *all* formats (or re-encoding `.mp3`s to Vorbis) eliminates the `0.17s–1.28s` loop hiccups.
2. **Match end / victory / defeat handling**: `GameWorld.running` remains `true` after `EndMatch()` ([GameBootstrap.cs:203-211](../Assets/StarForge/Scripts/Game/GameBootstrap.cs#L203-L211)), so [AudioDirector.cs:837](../Assets/StarForge/Scripts/View/AudioDirector.cs#L837) (`bool inMatch = world != null && world.running`) keeps combat/tension music playing over the Victory/Defeat debrief until `combatHeat` decays and the 12–15 s hold expires. Dropping `asked = 0` immediately when `world.winner >= 0` (plus a Victory/Defeat sting) would make match endings feel intentional.
3. **Calm pool cohesion**: `music_calm_4.mp3` (`001_Synthwave_4k.mp3`) has 2.55 s of edge silence and an electronic synthwave palette next to orchestral/piano pieces; `music_calm_2.mp3` opens with 40 s of heavy minor harmony (`0.96` minor share) before resolving. Replacing `calm_4` (and optionally `calm_2`) with warm orchestral/acoustic tracks matching `calm_3` (`minor_share=0.16`, `roughness=0.031`) would keep the calm mood consistent.
4. **Normalize music peaks & lift quiet tracks**: `music_calm_2` (`rms=0.0356`) and `music_calm_0` (`0.0460`) are quieter than `MUSIC_FLOOR_RMS = 0.06` (`AudioDirector` clamps gain at `1.0`, so `music_calm_2` plays quieter than `musicLoudness` if `musicLoudness > 0.0375`). Meanwhile, four tension/combat tracks hit `peak=1.000`.
5. **Menu vs. In-Match music**: Right now the main menu plays the same `musicCalm` rotation as peaceful base-building. Even a subtle filter/volume distinction or dedicated title/menu theme (or lower `musicLoudness` in menu) helps the start of a match feel distinct.
6. **Night music awareness**: On night maps (`world.Night`), `chant` plays during the darkening/liturgy, while `music` continues unchanged at full level alongside it. Ducking music during `chant` / `bellVespers` prevents harmonic clashes between the A-minor hum (`chant.wav`) and major-key calm tracks (e.g., B major `calm_3` or D major `calm_5`).

---

## 4. Sound Effects, Ambience & Coverage Gaps

### A. Unhandled `GameEventKind` Events
`GameWorld` raises several player-facing events that `HUDController.OnWorldEvent` displays as banners, but `AudioDirector.OnEvent` ignores:
- **`UnitReady`**: No chime/cue when trained units finish at Garrison, Workshop, Airfield, Biolab, or Foundry.
- **`Why`**: Field net refusals (`GameWorld.SayWhy`) have no error/refusal sound (unlike `Refused`).
- **`Wounded` & `Mended`**: No sound when a soldier is downed wounded or mended back up at a Field Hospital / Wain.
- **`CelebrantFell`**: No somber chime/cue when `"A Lamp has fallen"` appears on night maps.
- **`Reckoning`**: No ominous sting when `"You cheated. The animals have come for you."` triggers.
- **`PlantIgnited`**: No initial flare-up sound when a tree/bush catches fire.

### B. Unit, Weapon & Ability Sound Gaps
- **Pathfinder (`UnitType.Pathfinder`)**: `SendFlare` ([GameWorld.Companies.cs:136](../Assets/StarForge/Scripts/World/GameWorld.Companies.cs#L136)) raises no event at all—flares launch and ignite in total silence.
- **Douser (`UnitType.Douser`) & Grenades**: `Fire` skips `ProjFrag`/`ProjSmoke`/`ProjFlash` completely (no launcher thump or throw whoosh). Giving Douser's douse shell a soft mortar/launcher pop would differentiate it from hand-thrown smoke.
- **Biolab Creatures (`Skitter`, `Spitter`, `Razorwing`, `Gorehorn`)**:
  - `Spitter` (`ProjAcid`) plays `bank.pulse` (Kenney retro laser + pistol crack!) and `Razorwing` (`ProjGlaive`) plays `bank.bolt` (Kenney sci-fi laserLarge + revolver crack!). Organic beasts sounding like laser pistols is jarring.
  - `Skitter`, `Gorehorn`, and `AnimalBite` all share a single `stomp_0.ogg` punch clip—no insectoid chitter, acid hiss, wing buzz, or gore/tusk impact.
- **Marksman (`WeaponKind.Sniper`)**: Shares the Trooper's AK-47/SKS `rifle` takes (`0.62f` + quiet `thud`). A higher-velocity supersonic crack + longer tail would make snipers audibly distinct on the battlefield.
- **Aegis (`WeaponKind.Flak`) & Swift (`WeaponKind.Needle`)**: Both share `mechAutocannon`. Aegis flak could use an airburst pop on `Impact`; Swift could use a higher-cadence lighter burst + fixed-wing flyby whoosh.
- **Vehicle & Aircraft Spatialization**: `hoverSrc` (`Skimmer`, `Kestrel`, `Swift`, hover `Mech`) and `flamerSrc` (`Scorcher`, `Mech` flamer) and `humSrc` (`Mech` idle) are single unpanned center-channel loops (even when the unit is on the far left/right of the screen), unlike Maulers which have per-unit `panStereo` via `TankVoice`.
- **Single-take SFX fatigue**: `bigboom_0`, `rumble_0`, `thud_0`, `stomp_0`, `build_0`, `flashbang_0`, `smokepop_0` only have 1 take each (only ±8% pitch variation). Notably `build_0.ogg` is a 5.0 s sci-fi `computerNoise_000` loop played on structure placement—shortening to a crisp mechanical/ground-stake placement thud would fit the world better.

### C. Ambience & Environment Gaps
- **Silent Rain**: `FXDirector.Weather` renders rainstorms, ground wetness, and water ripple rings, but `AudioDirector` never reads weather state—heavy rain is completely silent.
- **Daytime Birds at Night**: `Birds()` plays the 6 daytime `bird_*.wav` clips even during night maps (`world.Night`), unless silenced by explosions.
- **Unpanned Water & Fire Beds**: `waterSrc` and `fireSrc` are summed scalars (`waterNear`, `fireNear`) with zero stereo panning toward where the lake or forest fire sits in the viewport.
- **Synthesised Birds/Wind/Water/Fire**: `make_bird()` uses pure FM/AM sine chirps, which are noticeably synthetic next to the real-world firearm, tree-fall, and bell recordings (`docs/backlog.md` #56 already flags replacing/upgrading these).
- **Zoom-invariant Attenuation**: `Attenuation()` uses 2D distance from `rig.Focus` without accounting for camera height (`rig.distance` `26–150 m`), so zoomed-out overview battles sound just as close/bright as close-up skirmishes.

### D. UI & HUD Audio Gaps
- **Silent In-Match HUD**: Clicking command cards, idle-worker tabs, squad report pings, minimap jumps, or the pause button in [HUDController.cs](../Assets/StarForge/UI/HUDController.cs) produces zero audio feedback.
- **No AudioMixer / Mix Control / Bus Limiting**: Everything routes directly to `AudioListener` without a Unity `AudioMixer`. There is no separate SFX / Ambience / Voice volume control, no bus compressor/limiter to prevent clipping when 15–20 voices fire simultaneously in large Mech battles, and no gentle music/ambience ducking during `mechRadio` or `NightBell`/`chant`.

---

## 5. Prioritized Suggestions (If/When You Decide to Act)

1. **Quick Code Fixes (High impact, zero new assets)**
   - Give `Menu`, `HUD`/alerts, and `mechRadio` separate `AudioSource`s (or a small UI voice pool) so `PlayUI` never re-pitches an active clip mid-playback.
   - Pause `waterSrc`, `fireSrc`, `hoverSrc`, `humSrc`, `coreSrc`, and `flamerSrc` when their faded volume is `< 0.002f` (matching `Tanks()`) to free 6 real voices.
   - Normalize `ui_*.ogg` loudness in `make_audio.py` (or adjust gains in `AudioDirector.Menu`/`OnSelect`) so `ui_click`/`ui_select` aren't ~30 dB quieter than `ui_notice`/`ui_done`.
   - Stop firing `uiSelect` when `SelectionChanged` results in an empty selection (deselect/death pruning).
   - Transition `AudioDirector.Music()` out of combat/tension when `world.winner >= 0`, and duck music during `chant` / `bellVespers`.
   - Scale `MechHunter`'s railgun `Beam` volume by `e.scale` (`0.7f`), and fix `GameWorld.Roster.cs:397` (`ProjMG`).

2. **Mix & Architecture Upgrades (Medium effort)**
   - Route `Music`, `SFX`, `Ambience`, `UI`, and (future #55) `Voices` through a Unity `AudioMixer` with a gentle master limiter/compressor, optional in-game SFX/Ambience/UI sliders, and subtle ducking when radio/bells/voices speak.
   - Key `lastPlayed` throttling more granularly (or use per-unit/spatial proximity cooldowns instead of one global timer for `mechGatling`, `mechRailgun`, `mechMortar`, `treeCrash`) so nearby battles don't get muted by distant ones.
   - Adjust `MechInbound` `pending` timing for `Time.timeScale` (or pitch/sync `mech_drop`), and consider pausing/unpausing active `voices` when the match is paused.
   - Factor `rig.distance` gently into `Attenuation()` (or low-pass/gain) so zoomed-out views feel slightly more distant and less fatiguing.

3. **Content & Foley Additions (High polish)**
   - **Trim/fix music loops**: Run `music_tension_0.ogg` and the `.mp3` tracks through edge-silence trimming + Vorbis encoding, and audit/swap `music_calm_4.mp3` (Synthwave) and `music_calm_2.mp3` (minor intro) for stronger stylistic consistency.
   - **Weather & Night ambience**: Add a rain loop bed driven by `FXDirector` rain intensity, and suppress/swap daytime `bird_*` on night maps.
   - **Missing gameplay cues**: Add sounds for `UnitReady`, `Why`, `Wounded`/`Mended`, `CelebrantFell`, `Reckoning`, `Pathfinder` flare launch/pop, and `Douser` shell launch; replace `Spitter`/`Razorwing` sci-fi laser sounds with organic acid/wing/chitter foley; add distinct sniper crack and air-unit flyby/rotor variation; replace `build_0.ogg` (5 s computer noise) and add multi-take variations for single-take hits (`stomp_0`, `thud_0`, `rumble_0`).
   - **Backlog alignment**: Proceed with `docs/backlog.md` #55 (voiced Mech/units via `Tools/make_voice_poc.py`) and #56 (replacing synthesised ambience loops with recorded/generated beds).
