#!/usr/bin/env python3
"""CLAP audio-text scores for the sound-judge skill (backlog 67). Runs in the tools venv:

    V=Art/Source/soundjudge/venv/bin/python        # made by: /usr/bin/python3 Tools/sound_judge.py setup
    $V -I Tools/sound_judge_clap.py labels FILE... --labels "laser shot" "acid spit" "insect wing buzz"
    $V -I Tools/sound_judge_clap.py compare REF.wav FILE...        # 1.0 = same kind of sound
    $V -I Tools/sound_judge_clap.py mood FILE...                   # calm vs tense vs battle music
    $V -I Tools/sound_judge_clap.py fetch                          # download the pinned model (setup does it)

Model: laion/larger_clap_general (LAION, Apache 2.0), pinned revision, ~0.8 GB, ~1.3 GB RAM on CPU;
runs offline once fetched. A clip longer than 10 s is scored in 10 s windows and averaged.
Scores are cosine similarities: compare them within one call, not across calls with other labels.
-I: Tools/queue.py shadows the stdlib queue (torch imports it); import this file by path, not
through sys.path, for the same reason.
"""
import argparse
import json
import os
import subprocess

import numpy as np

MODEL = "laion/larger_clap_general"
REVISION = "ada0c23a36c4e8582805bb38fec3905903f18b41"
SR = 48000
TEMPLATE = "the sound of {}"
# Fixed before the blind test (2026-12-16); change them and the measured hit rate no longer holds.
MOOD = {"calm": ["calm, peaceful, gentle music", "warm relaxing music"],
        "tense": ["tense, dark, ominous music", "suspenseful, creepy music"],
        "battle": ["loud, intense battle music", "fast, driving action music"]}


def decode(path):
    out = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(out, dtype=np.float32)


class Clap:
    def __init__(self):
        os.environ.setdefault("HF_HUB_OFFLINE", "1")
        os.environ.setdefault("HF_HUB_DISABLE_TELEMETRY", "1")
        os.environ.setdefault("HF_HUB_DISABLE_PROGRESS_BARS", "1")
        os.environ.setdefault("TRANSFORMERS_VERBOSITY", "error")   # no weight-loading bar on stderr
        import torch
        from transformers import ClapModel, ClapProcessor
        self.torch = torch
        self.model = ClapModel.from_pretrained(MODEL, revision=REVISION).eval()
        self.proc = ClapProcessor.from_pretrained(MODEL, revision=REVISION)

    def audio(self, a):
        """Unit embedding; 10 s windows (half overlap) averaged for long clips."""
        n = 10 * SR
        wins = [a] if len(a) <= n else [a[i:i + n] for i in range(0, len(a) - n // 2, n // 2)]
        wins = [w for w in wins if len(w) > SR // 10] or [a]
        out = []
        for i in range(0, len(wins), 4):      # 4 windows at a time: a whole track at once took 2.4 GB
            with self.torch.no_grad():
                x = self.proc(audio=wins[i:i + 4], sampling_rate=SR, return_tensors="pt")
                e = self.model.get_audio_features(**x)
                out.append(getattr(e, "pooler_output", e).numpy())
        e = np.concatenate(out); e /= np.linalg.norm(e, axis=1, keepdims=True)
        m = e.mean(axis=0)
        return m / np.linalg.norm(m)

    def text(self, texts):
        with self.torch.no_grad():
            x = self.proc(text=texts, return_tensors="pt", padding=True)
            e = self.model.get_text_features(**x)
            e = getattr(e, "pooler_output", e)
        e = e.numpy()
        return e / np.linalg.norm(e, axis=1, keepdims=True)


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("cmd", choices=["labels", "compare", "mood", "fetch"])
    ap.add_argument("files", nargs="*")
    ap.add_argument("--labels", nargs="+")
    ap.add_argument("--template", default=TEMPLATE, help='prompt around each label; "{}" for none')
    ap.add_argument("--start", type=float, default=0); ap.add_argument("--seconds", type=float)
    ap.add_argument("--json", action="store_true")
    o = ap.parse_args()
    if o.cmd == "fetch":   # online once (sound_judge.py setup); every other call runs offline
        from huggingface_hub import snapshot_download
        print(snapshot_download(MODEL, revision=REVISION)); return
    c = Clap(); res = {}

    def load(p):
        a = decode(p)[int(o.start * SR):]
        return a[: int(o.seconds * SR)] if o.seconds else a

    if o.cmd == "labels":
        T = c.text([o.template.format(l) for l in o.labels])
        for p in o.files:
            s = T @ c.audio(load(p))
            order = np.argsort(-s)
            res[os.path.basename(p)] = [[o.labels[i], round(float(s[i]), 3)] for i in order]
    elif o.cmd == "compare":
        ref = c.audio(load(o.files[0]))
        for p in o.files[1:]:
            res[os.path.basename(p)] = round(float(ref @ c.audio(load(p))), 3)
    else:
        names = list(MOOD); T = [c.text(MOOD[k]) for k in names]
        for p in o.files:
            e = c.audio(load(p))
            s = {k: round(float((t @ e).mean()), 3) for k, t in zip(names, T)}
            res[os.path.basename(p)] = dict(s, verdict=max(s, key=s.get), calm_margin=round(s["calm"] - max(s["tense"], s["battle"]), 3))
    if o.json:
        print(json.dumps(res, indent=1))
    else:
        for k, v in res.items():
            print(k, json.dumps(v[:5] if isinstance(v, list) else v))


if __name__ == "__main__":
    main()
