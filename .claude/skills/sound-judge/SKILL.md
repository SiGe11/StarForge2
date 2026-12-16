---
name: sound-judge
description: Judge a sound you cannot hear - is this clip the sound I meant (laser or acid spit, wing buzz, a new take like the old one), does this voice line say its text, is this loop seamless, does this music track feel calm. Local tools only (CLAP audio-text model, whisper.cpp, spectrogram pictures, numeric features), with their measured blind hit rates. Use for any audio work in Quenchstone - new or replaced sound effects and foley (backlog 64, 65), voice lines (55, 59), music loops and the calm pool (62, 36), UI cue levels (61), checking an audit's claim about a sound - and whenever a sound would otherwise be judged only by loudness, centroid or the under-120 Hz share.
---

# Judging sounds without hearing them (backlog 67, measured 2026-12-16)

Nothing here can be listened to. Loudness, centroid and the under-120 Hz share (`Tools/CLAUDE.md`)
only say how loud and how dark a sound is: in a blind test they named 1 clip in 4. The methods
below were tested blind on our own clips (`Tools/sound_judge_eval.py`; the method saw `c01.wav`,
never a name) and are kept only where they beat that. Pick by the question:

| Question | Use | Blind hit rate (ours) | Today's numbers did |
|---|---|---|---|
| Is this the sound I meant? (which of N kinds) | **CLAP top 5 + picture + features, read together by a blind subagent** | **17/21 top-1** (18/21 top-3) | 5/21 (Claude reading them), 4/21 (centroid rule) |
|  | CLAP alone | 10/21 (16/21 top-3) | |
|  | picture + features (no model) | 12/21 (17/21 top-3) | |
| Is a new take like the old one? | CLAP `compare` | 20/27 nearest (27/27 in top 3) | 13/27 |
| Does this voice line say its text? | whisper.cpp `say` (small.en) | **12/12** (9 PoC lines WER 0.00 in all three voices; 3 reversed copies refused) | nothing |
| Is this loop seamless? | `seam` numbers **and** the wrap picture (a seam if either says so) | built set 17: numbers 15, picture 15, **either 16**; held out 16: numbers 11, picture 12, **either 13** | edge silence only: 13/17, 7/16 |
| Does this track feel calm? | `measure_music.py` (as before) | 11/13 | (it is today's) |
|  | + CLAP `mood` as a second opinion | 11/13 alone; **where both agree, 9/9 right** (4 of 13 left open) | |

The 17/21 was a fresh subagent that did not know the intended sound. Read by yourself, knowing what
you hoped for, the rate is unmeasured: hand the decision to such a subagent when it matters (recipe
below). The identity set had no held-out run, and the combined reading was chosen after seeing
each method's result on those same 21 clips: expect somewhat less on new sounds.
Gemini's audio understanding is **untested** (the author's card, 2026-12-16: attaching a file
needs full-screen control). Not in this table until it is measured.

## Setup (once per machine; ~1.4 GB, all git-ignored)
```bash
/usr/bin/python3 Tools/sound_judge.py setup   # brew whisper-cpp, ggml small.en (sha256-pinned), venv + torch, CLAP (pinned revision)
```
Everything lands in `Art/Source/soundjudge/` (models, `venv/`) and `~/.cache/huggingface`; runs
offline afterwards. Licences, checked 2026-12-16 at the source (GitHub/Hugging Face API):
whisper.cpp MIT; Whisper weights MIT (OpenAI; ggml copies by ggerganov, MIT); CLAP code CC0
(LAION-AI/CLAP), `laion/larger_clap_general` weights Apache 2.0; transformers Apache 2.0;
torch BSD-3; ffmpeg (Homebrew, a tool, nothing of it ships). **Not used:** the Xenova ONNX
copies of CLAP (no licence stated), `microsoft/msclap` (MS-PL). Nothing is uploaded.

**Memory (8 GB Mac, Editor and peers up):** check `memory_pressure | tail -1` first and run one
model at a time. Measured peaks: CLAP `labels` 1.1 GB (21 clips, 15 s), CLAP `mood` 0.8 GB
(13 tracks, 80 s), whisper `say` 0.9 GB (12 lines, 30 s).

## Commands
```bash
# functions, not J="..." variables: zsh does not split a variable's words, so "$J features" fails
J() { /usr/bin/python3 Tools/sound_judge.py "$@"; }    # numpy + Pillow; not Homebrew's python3
V() { Art/Source/soundjudge/venv/bin/python -I Tools/sound_judge_clap.py "$@"; }  # -I: Tools/queue.py shadows queue
J features F...                 # numbers + attack, tail, onsets, flatness, pitch, pulse rate, bands
J picture F... --out Temp/sj    # spectrogram PNG per file; Read it
J seam F... --picture Temp/sj    # verdict + the last 2 s | first 2 s picture, wrap in red
J say F... --text "line" ["other line" ...]   # what it heard, WER, says_it (WER <= 0.25)
V labels F... --labels "acid spit" "laser shot" "insect wing buzz" ...   # ranked cosine scores
V compare REF F...               # 1.0 same; same-kind takes median 0.87, other kinds median 0.35, p95 0.70
V mood F...                      # calm / tense / battle, calm_margin
```
Pictures and scratch output go to `Temp/` or `Art/Source/soundjudge/`, never under `Assets/`.

## Recipes

**Is this the sound I meant?** Confirmation bias is the trap: you know what you hoped for.
1. Write the intended label and 4-8 plausible confusions *before* looking (for the Spitter:
   "acid spit", "laser gun shot", "pistol shot", "insect wing buzz", "hiss of steam"). Plain sound
   words, no game names.
2. `V labels` with them. Its top 3 held the right label 16 times in 21; its top 1 only 10.
3. `J picture` and `J features`; Read the picture. Overrule CLAP where the picture is plain:
   a gliding harmonic stack is a tone/laser/voice, not a hiss; broadband noise with no stack is
   hiss/wind/water/fire; vertical lines are transients; even spacing is a machine (gun, engine,
   tracks). Its numbers: flatness ~0.7+ noise, pitch_strength > 0.5 a clear pitch.
4. Say what you concluded with the evidence (CLAP rank and score, what the picture shows).
   When the answer matters (a cue the author will hear in the game), hand the neutral-named
   files and the label list to a fresh read-only subagent, as the blind test did: it does not
   know what you wanted.
Known misses: our synthesised `water` and `fire` beds were swapped by every method (both are
filtered noise); a short single burst (`hmg_0`, 0.5 s) read as a spit; the tree fall read as a
gun burst. Treat steady noise beds and sub-second clips as low confidence.

**Is a new take like the old?** `V compare old new`: >= 0.8 same kind; 0.6-0.8 near kin
(blast/grenade, gatling/autocannon were confused); < 0.5 a different sound.

**Does a voice line say its text?** `J say line.wav --text "exact text from MechSpeech.cs"`.
WER 0 means every word was recovered; the pass rule (fixed before the test) is WER <= 0.25.
Give all candidate lines with `--text a b c` to catch a line swapped for another. The treatments
A, B and C (pitch, comb, hall) all transcribed with WER 0.00. Not tested: a line under battle
noise or engine bed (item 55's crewed machines): judge those the same way and report the WER.

**Is this loop seamless?** `J seam loop.ogg --picture Temp/sj`, then Read the `_wrap.png`.
The numbers flag edge silence > 50 ms, a loudness jump past the file's own 99.5th percentile
(> 3 dB), a timbre jump past the 99.5th, a click (> 2x the 99th-percentile sample step). The
picture catches what they miss: a fade, a phrase that ends loud and restarts quiet, a rhythm
cut mid-beat. Call it a seam if either says so. **Weak spot:** a loop cut inside a steady noise bed (water,
flamer: missed by both on the held-out set; such a cut may well be inaudible) - say so rather than
claim seamless. For a pulsing bed check the beat by hand: the loop's length should be a whole
number of pulse periods (envelope autocorrelation).
Found on the way: `music_tension_1` is **not** seamless (ends dense and loud, starts sparse: a
~20 dB step at the wrap), contrary to audio audit 1; `engine_hover` is 21.93 of its 0.228 s
pulses, so its beat slips ~16 ms each time round (small; caught by the picture judge).

**Does this track feel calm?** `python3 Tools/measure_music.py` (major, minor_share < 0.5,
dissonance < 0.05, swell < 3), then `V mood`. Both "calm": calm; both not: not; they differ:
say it is unsettled and let the author listen (the pool's own labels are disputed: `calm_2`,
`calm_4` in audit 1; and most of the 9 agreements were plainly not-calm combat/tension tracks,
the easy cases).

## Re-measuring
`/usr/bin/python3 Tools/sound_judge_eval.py build` makes the blind sets in
`Art/Source/soundjudge/` (key in `key/`, apart); `score SET picks.json` scores any method.
A changed threshold, prompt list (`MOOD` in the CLAP script) or model invalidates the rates
above: re-run and update this table and backlog item 67.
