# Layered gunshots with distance filtering: what we keep from the study game

The author's diploma-defence study game (`vedes-jatek`, December 2026) is to be deleted. This page keeps
the core of its `GunSound.cs` for [backlog 63](backlog.md#63-a-mixer-buses-limiter-ducking-panning-zoom)
(spatialisation, softening far sounds). The code is the author's own and comes in under this project's own licence;
copy the idea, not the file. It needs no asset beyond the gun reports StarForge already has. Saved
2026-12-18. Nobody has listened to it in StarForge or judged it with the `sound-judge` skill.

## The idea
Every shot is three layers:
1. **The recorded report**: our existing gun clip.
2. **A generated low layer**: a short sub thump whose pitch falls just after the hit, plus an open-air tail of filtered noise that swells in about 20 ms after the report and dies slowly. Two variants per gun stop repeats from sounding the same.
3. **The player's own gun only**: a mechanical click (slide, bolt or breech) a moment after the shot.

**Distance changes only the mix of the layers.** A near gun is full. A far gun is low-passed, quieter, mostly tail, slightly lower in pitch, and late by the speed of sound, with the delay capped so it still matches its flash.

## How distance is applied (`At(gun, from)`)
- `d` = camera-to-gun distance; `t = InverseLerp(25, 250, d)`.
- **Delay:** `min(d * 0.003, 0.6)` s (about 340 m/s, capped at 0.6 s).
- **Pitch:** `random(0.96, 1.04) * (1 - 0.06 t)`.
- **Report:**
  - cutoff `22000 * (500/22000)^sqrt(t)` Hz;
  - volume `reportVol * lerp(1, 0.5, t)`.
- **Low layer:**
  - cutoff `lerp(22000, 700, t)` Hz;
  - volume `lowVol * lerp(0.6, 1, t)`. The low layer gets relatively louder with distance.
- **Echo past t 0.3:** a second copy of the report, volume `0.5 t` of the report's, pitch x0.92, cutoff x0.6, delayed `+0.2 + 0.15 t` s.
- **Voices:** a pool of 24 `AudioSource`s, each with an `AudioLowPassFilter`; linear rolloff, min 25 m, max 400 m, no doppler. The voice that frees up first is reused, so a long burst cuts its oldest sound, not its newest.

## Per-gun values

| Gun | sub Hz | sub s | tail s | tail mix | report vol | low vol | click | click delay s |
|---|---|---|---|---|---|---|---|---|
| Rifle | 62 | 0.22 | 1.2 | 0.5 | 1.0 | 0.8 | bolt | 0.12 |
| Pistol | 70 | 0.15 | 0.8 | 0.35 | 0.9 | 0.6 | slide | 0.05 |
| Machine gun | 66 | 0.18 | 0.9 | 0.4 | 0.8 | 0.55 | bolt | 0.04 |
| Cannon | 42 | 0.45 | 1.5 | 0.6 | 1.0 | 1.0 | breech | 0.35 |
| Rocket | 55 | 0.35 | 1.4 | 0.55 | 0.9 | 0.9 | breech | 0.2 |
| Mortar | 38 | 0.5 | 1.5 | 0.6 | 0.9 | 1.0 | breech | 0.3 |

## The low layer's synthesis (22,050 Hz mono, normalised to peak 0.9)
```csharp
phase += 2f * Mathf.PI * f * (1f + 0.4f * Mathf.Exp(-t * 25f)) / Rate;      // pitch falls after the hit
float sub = Mathf.Sin(phase) * Mathf.Min(1f, t * 400f) * Mathf.Exp(-t * 4f / subLen);
n1 += (Noise() - n1) * 0.12f;  n2 += (n1 - n2) * 0.08f;                    // two one-pole low-passes on noise
float tail = n2 * 8f * Mathf.SmoothStep(0f, 1f, (t - 0.02f) / 0.08f) * Mathf.Exp(-t * 4.5f / tailLen);
return sub + tail * tailMix;
```
Clip length is tail + 0.1 s. A generated clip needs `hideFlags = DontUnloadUnusedAsset`, or a scene load frees it.

**Click:** noise low-passed by a one-pole (a = 0.6, or 0.2 for the breech), plus a sine at 3,000 Hz for a slide, 2,200 Hz for a bolt or 150 Hz for a breech, under a fast decay (exp -90 u, or -25 below 500 Hz). The bolt and breech get a second strike at x0.8 pitch, 0.07 s or 0.12 s after the first. The click plays at volume 0.3.

## Fitting it to StarForge (for whoever takes it up)
- **Low layer clashes with our build rule.** StarForge builds its guns offline in `Tools/make_audio.py`, with a falling sub `thump()` and a `rolling()` report. It then high-passes every gun at 45 Hz, because a laptop speaker cannot move lower notes and `match()` would turn the audible part down (`Tools/CLAUDE.md`, Audio build). This low layer's 38-70 Hz sub breaks that rule. If taken, keep its tail and its pitch fall, and move the sub up or high-pass it the same way.
- **What is genuinely new for us** is the run-time distance treatment: the low-pass by distance, the low and tail share rising with distance, the speed-of-sound delay and the far echo. That is what 63's "let camera height soften far views" asks for. Do it per voice in `AudioDirector.PlayAt` (or on mixer sends once 63's mixer exists), measured from the camera.
- **Effects stay view-only.** Shots arrive as `GameWorld.Event`s.
- **Garbage:** one `AudioLowPassFilter` per pooled voice, set per play, allocates nothing.
- **Mech radio:** the delay must not apply to the Mech's radio or UI sounds.
- **Checks:**
  - the `sound-judge` skill on a near and a far capture of each gun;
  - the share of energy under 120 Hz and the spectral centroid against the targets in `Tools/CLAUDE.md`;
  - audio CPU in the profiler during a large fight.
