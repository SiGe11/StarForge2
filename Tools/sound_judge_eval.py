#!/usr/bin/env python3
"""Blind test of the sound-judging methods (backlog 67): builds anonymised test sets from our own
clips, keeps the key apart, scores any method's picks against it.

    /usr/bin/python3 Tools/sound_judge_eval.py build [--dir Art/Source/soundjudge]
    /usr/bin/python3 Tools/sound_judge_eval.py score SET PICKS.json   # {"c01": "label" | ["top1","top2",..] | true/false}
    /usr/bin/python3 Tools/sound_judge_eval.py baseline [--dir ...]   # today's numbers as a rule, scored

Sets (each DIR/<set>/cNN.wav, labels in DIR/<set>/labels.json, key in DIR/key/<set>.json):
  identity  21 effects and beds, one label each out of a shared list with distractors
  mood      the 13 music tracks: calm or not (the game's pool; weak: calm_0/2/4 are disputed)
  seam      loops as built (seamless) and copies given a seam (silence, cut, fade)
  speech    the voice PoC lines (key: their text) and time-reversed copies (key: none)
A method sees only the cNN files and labels.json, never the key or a source name.
"""
import os
import sys

sys.path = [p for p in sys.path if os.path.abspath(p or ".") != os.path.dirname(os.path.abspath(__file__))]
import argparse
import json
import random
import subprocess

import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
import importlib.util
_spec = importlib.util.spec_from_file_location("sj", os.path.join(ROOT, "Tools", "sound_judge.py"))
sj = importlib.util.module_from_spec(_spec); _spec.loader.exec_module(sj)

A = os.path.join(ROOT, "Assets/StarForge/Audio")
SR = 48000  # CLAP's rate; the numeric tools resample themselves

# What each clip is meant to be (from its source in THIRD-PARTY.md / make_audio.py), excerpt start.
IDENTITY = [
    ("Sfx/rifle_0.wav", "rifle gunshot", 0), ("Sfx/pistol_0.wav", "pistol shot", 0),
    ("Sfx/cannon_0.wav", "tank cannon firing", 0), ("Sfx/blastbig_0.wav", "big explosion", 0),
    ("Sfx/hmg_0.wav", "machine gun burst", 0), ("Sfx/engine_heavy.wav", "heavy diesel engine running", 0),
    ("Sfx/engine_tracks.wav", "tank tracks clanking", 0), ("Sfx/treefall_0.wav", "tree falling and crashing down", 0),
    ("Ambience/bird_0.wav", "bird chirping", 0), ("Ambience/wind.wav", "wind blowing", 0),
    ("Ambience/water.wav", "flowing water", 0), ("Ambience/fire.wav", "crackling fire", 0),
    ("Sfx/bell_vespers.wav", "church bell ringing", 0), ("Ambience/chant.wav", "choir humming a chant", 20),
    ("Sfx/ui_click.ogg", "short interface click", 0), ("Sfx/pulse_0.wav", "laser gun shot", 0),
    ("Sfx/mech_step_0.wav", "heavy metal footstep", 0), ("Sfx/mech_radio_0.wav", "radio static chirp", 0),
    ("Sfx/mech_flamer.wav", "flamethrower roaring", 0), ("Sfx/mech_missile_0.wav", "missile launch whoosh", 0),
    ("Sfx/knife_0.wav", "knife stab", 0),
]
DISTRACTORS = ["acid spit", "insect wing buzz", "dog barking", "rain falling", "thunder", "human speech"]

LOOPS = ["Ambience/wind.wav", "Ambience/water.wav", "Ambience/fire.wav", "Sfx/engine_heavy.wav",
         "Sfx/engine_tracks.wav", "Sfx/mech_hum.wav", "Sfx/mech_flamer.wav", "Music/music_combat_2.ogg",
         "Music/music_tension_1.ogg"]

# Loops the blind test found not seamless, confirmed by hand (2026-12-16): keyed "seam" from then on.
KNOWN_SEAMS = {
    "Music/music_tension_1.ogg": "ends dense and loud, starts sparse: a ~20 dB step at the wrap (seen in its picture)",
    "Sfx/engine_hover.ogg": "5.0 s is 21.93 of its 0.228 s pulses: the beat slips ~16 ms at the wrap "
                            "(envelope correlation across the wrap 0.75, mid-file 0.93)",
}

SPEECH = {"436": "I remember the night the fire failed. I am not going to tell you about it.",
          "437": "It went our way. Both hosts will sing vespers tonight. One will have fewer voices.",
          "452": "A thing may keep its purpose and lose a battle. I have done both, more than once."}


def write(path, a, sr=SR):
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(sr), "-ac", "1", "-i", "-",
                    "-c:a", "pcm_s16le", path], input=np.asarray(a, np.float32).tobytes(), check=True)


def dec(rel, start=0.0, seconds=None):
    a = sj.decode(os.path.join(A, rel) if not os.path.isabs(rel) else rel, SR)[int(start * SR):]
    return a[: int(seconds * SR)] if seconds else a


def build(d):
    # One random stream for all sets, in this order: a set added anywhere but the end renames every
    # later set's cNN files (it happened to "speech" when "seam2" went in), so old picks stop matching.
    rng = random.Random(67)
    os.makedirs(os.path.join(d, "key"), exist_ok=True)

    def put(name, items, labels=None):
        sd = os.path.join(d, name); os.makedirs(sd, exist_ok=True)
        for f in os.listdir(sd):
            if f.endswith(".wav"): os.remove(os.path.join(sd, f))
        rng.shuffle(items); key = {}
        for i, (audio, truth, src) in enumerate(items, 1):
            c = f"c{i:02d}"; write(os.path.join(sd, c + ".wav"), audio); key[c] = {"truth": truth, "source": src}
        json.dump(key, open(os.path.join(d, "key", name + ".json"), "w"), indent=1)
        if labels is not None:
            json.dump(labels, open(os.path.join(sd, "labels.json"), "w"), indent=1)
        print(name, len(items), "clips")

    labels = sorted([t for _, t, _ in IDENTITY] + DISTRACTORS)
    put("identity", [(dec(r, s, 10), t, r) for r, t, s in IDENTITY], labels)

    mus = sorted(f for f in os.listdir(os.path.join(A, "Music")) if f.startswith("music_") and not f.endswith(".meta"))
    put("mood", [(dec("Music/" + f), "calm" if "_calm_" in f else "not calm", f) for f in mus], ["calm", "not calm"])

    items = []
    for r in LOOPS:
        a = dec(r)
        items.append((a, "seam" if r in KNOWN_SEAMS else "seamless", r))
    fixes = [("silence", 0), ("cut", 1), ("fade", 2), ("silence", 3), ("cut", 4), ("fade", 5),
             ("cut", 7), ("silence", 8)]
    for kind, i in fixes:
        a = dec(LOOPS[i]).copy()
        if kind == "silence":
            a = np.concatenate([a, np.zeros(int(0.25 * SR), np.float32)])
        elif kind == "cut":       # the loop ends part-way: the wrap joins two unrelated moments
            a = a[: int(len(a) * rng.uniform(0.55, 0.8))]
        else:                     # a finished piece's fade-out
            n = int(1.5 * SR); a[-n:] *= np.linspace(1, 0, n) ** 2
        items.append((a, "seam", f"{LOOPS[i]} +{kind}"))
    put("seam", items, ["seamless", "seam"])

    # held out: other loops, other cut points (the seam rule and picture judge were fixed on "seam")
    rng2 = random.Random(68); items = []
    held = ["Sfx/engine_hover.ogg", "Ambience/wind.wav", "Ambience/fire.wav", "Sfx/engine_heavy.wav",
            "Sfx/mech_hum.wav", "Sfx/engine_tracks.wav", "Ambience/water.wav", "Sfx/mech_flamer.wav"]
    for r in held:
        a = dec(r); items.append((a, "seam" if r in KNOWN_SEAMS else "seamless", r))
        cut = a[int(len(a) * rng2.uniform(0.2, 0.4)): int(len(a) * rng2.uniform(0.6, 0.9))].copy()
        items.append((cut, "seam", r + " +cut both ends"))
    put("seam2", items, ["seamless", "seam"])

    items = []
    for f in sorted(os.listdir(os.path.join(ROOT, "Art/VoicePOC"))):
        if f.endswith(".wav"):
            line = f.split("_")[2].split(".")[0]
            a = dec(os.path.join(ROOT, "Art/VoicePOC", f))
            items.append((a, SPEECH[line], f))
    for f in ("mech_A_437.wav", "mech_B_452.wav", "mech_C_436.wav"):
        items.append((dec(os.path.join(ROOT, "Art/VoicePOC", f))[::-1].copy(), None, f + " reversed"))
    put("speech", items, sorted(SPEECH.values()))


def score(d, name, picks):
    key = json.load(open(os.path.join(d, "key", name + ".json")))
    hit = top3 = 0; rows = []
    for c, k in sorted(key.items()):
        p = picks.get(c)
        p1 = p[0] if isinstance(p, list) else p
        ok = p1 == k["truth"]; hit += ok
        top3 += (k["truth"] in p[:3]) if isinstance(p, list) else ok
        rows.append(f"  {c} {'ok ' if ok else 'MISS'} picked {p1!r:40} truth {k['truth']!r:40} ({k['source']})")
    n = len(key)
    return hit, top3, n, rows


def baseline(d):
    """Today's method as a rule: the numbers in Tools/CLAUDE.md and measure_music.py's calm aim."""
    # identity: nearest documented centroid among the labels that have a documented number
    targets = {"rifle gunshot": 800, "tank cannon firing": 180, "heavy diesel engine running": 220,
               "pistol shot": 1100, "knife stab": 375, "big explosion": 280}
    picks = {}
    sd = os.path.join(d, "identity")
    for f in sorted(os.listdir(sd)):
        if f.endswith(".wav"):
            c = sj.numbers(sj.decode(os.path.join(sd, f)))["centroid_hz"]
            picks[f[:-4]] = min(targets, key=lambda k: abs(np.log(targets[k] / max(c, 1))))
    h, t3, n, rows = score(d, "identity", picks)
    print(f"identity baseline (nearest documented centroid): {h}/{n}"); print("\n".join(rows))
    # mood: measure_music's calm aim
    sd = os.path.join(d, "mood"); picks = {}
    out = subprocess.run([sys.executable, os.path.join(ROOT, "Tools/measure_music.py")] +
                         [os.path.join(sd, f) for f in sorted(os.listdir(sd)) if f.endswith(".wav")],
                         capture_output=True, text=True).stdout
    print(out)
    return out


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("cmd", choices=["build", "score", "baseline"])
    ap.add_argument("set", nargs="?"); ap.add_argument("picks", nargs="?")
    ap.add_argument("--dir", default=os.path.join(ROOT, "Art/Source/soundjudge"))
    o = ap.parse_args()
    if o.cmd == "build":
        build(o.dir)
    elif o.cmd == "baseline":
        baseline(o.dir)
    else:
        h, t3, n, rows = score(o.dir, o.set, json.load(open(o.picks)))
        print(f"{o.set}: top-1 {h}/{n} = {100 * h / n:.0f}%, top-3 {t3}/{n}"); print("\n".join(rows))


if __name__ == "__main__":
    main()
