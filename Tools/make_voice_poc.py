#!/usr/bin/env python3
"""Voiced Mech lines, proof of concept (backlog 55/57): a few MechSpeech lines in the three voices
the author chose on 2026-12-10, written to Art/VoicePOC/ (not imported by the game yet).

Kokoro-82M (hexgrad, Apache 2.0) through kokoro-onnx (MIT). The model is a build tool, fetched into
Art/Source/voice/ (git-ignored) and pinned by sha256; the WAVs it makes are ours.
Run in a venv:  uv venv -p 3.11 /tmp/kv && VIRTUAL_ENV=/tmp/kv uv pip install kokoro-onnx soundfile scipy
                /tmp/kv/bin/python -I Tools/make_voice_poc.py   (-I: Tools/queue.py shadows the stdlib queue)
"""
import hashlib, os, sys, urllib.request
import numpy as np, soundfile as sf
from scipy import signal

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Art/Source/voice")
OUT = os.path.join(ROOT, "Art/VoicePOC")
REL = "https://github.com/thewh1teagle/kokoro-onnx/releases/download/model-files-v1.0/"
FILES = {"kokoro-v1.0.onnx": "7d5df8ecf7d4b1878015a32686053fd0eebe2bc377234608764cc0ef3636a6c5",
         "voices-v1.0.bin": "bca610b8308e8d99f32e6fe4197e7ec01679264efed0cac9140fe9c29f1fbf7d"}
# Canon lines (AI/MechSpeech.cs ids); text must match the game's.
LINES = {436: "I remember the night the fire failed. I am not going to tell you about it.",
         437: "It went our way. Both hosts will sing vespers tonight. One will have fewer voices.",
         452: "A thing may keep its purpose and lose a battle. I have done both, more than once."}
# The three voices: (Kokoro voice or a 50/50 blend, language, treatment)
VOICES = {"A": ("am_onyx", "en-us", dict(semis=-2.5, comb_ms=0, ring=0, hall=0.18)),
          "B": ("bm_george+am_fenrir", "en-gb", dict(semis=-3.0, comb_ms=4.5, ring=0, hall=0.25)),
          "C": ("bm_daniel", "en-gb", dict(semis=-4.0, comb_ms=3.0, ring=0.15, hall=0.4))}


def fetch():
    os.makedirs(SRC, exist_ok=True)
    for name, sha in FILES.items():
        p = os.path.join(SRC, name)
        if not os.path.exists(p):
            print("fetching", name); urllib.request.urlretrieve(REL + name, p)
        h = hashlib.sha256(open(p, "rb").read()).hexdigest()
        if h != sha:
            sys.exit(f"{name}: sha256 {h} is not the pinned one")


def machine(a, sr, semis, comb_ms, ring, hall):
    a = signal.resample(a, int(len(a) * 2 ** (-semis / 12)))  # slower and deeper together
    if ring:  # 38 Hz throb
        a = a * (1 - ring + ring * np.sin(2 * np.pi * 38 * np.arange(len(a)) / sr))
    if comb_ms:  # short comb: a hollow iron chest
        n = int(sr * comb_ms / 1000); b = np.zeros_like(a); b[n:] = a[:-n]; a = a + 0.55 * b
    a = np.tanh(2.2 * a) / np.tanh(2.2)
    if hall:  # decaying-noise hall, 2.2 s, fixed seed so a rerun is identical
        t = np.arange(int(sr * 2.2)) / sr
        ir = np.random.default_rng(1).standard_normal(len(t)) * np.exp(-t * 3.2); ir[0] = 0
        w = signal.fftconvolve(a, ir); a = np.pad(a, (0, len(w) - len(a)))
        a = a + hall * w / np.abs(w).max() * np.abs(a).max()
    b, c = signal.butter(2, [90, 6500], btype="band", fs=sr)
    a = signal.lfilter(b, c, a)
    return (0.8 * a / np.abs(a).max()).astype(np.float32)


def main():
    from kokoro_onnx import Kokoro
    fetch()
    k = Kokoro(os.path.join(SRC, "kokoro-v1.0.onnx"), os.path.join(SRC, "voices-v1.0.bin"))
    os.makedirs(OUT, exist_ok=True)
    for tag, (v, lang, fx) in VOICES.items():
        style = (0.5 * k.get_voice_style(v.split("+")[0]) + 0.5 * k.get_voice_style(v.split("+")[1])
                 if "+" in v else v)
        for n, text in LINES.items():
            a, sr = k.create(text, voice=style, speed=0.92, lang=lang)
            p = os.path.join(OUT, f"mech_{tag}_{n}.wav")
            sf.write(p, machine(a, sr, **fx), sr, subtype="PCM_16")
            print(p)


if __name__ == "__main__":
    main()
