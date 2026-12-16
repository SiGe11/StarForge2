#!/usr/bin/env python3
"""Judge a sound without hearing it (backlog 67; the how-to is the `sound-judge` skill).

    /usr/bin/python3 Tools/sound_judge.py numbers  FILE...          # today's numbers (rms, centroid, <120 Hz)
    /usr/bin/python3 Tools/sound_judge.py features FILE...          # + envelope, onsets, noisiness, pitch, bands
    /usr/bin/python3 Tools/sound_judge.py picture  FILE... --out DIR [--seconds 10]   # spectrogram PNGs to Read
    /usr/bin/python3 Tools/sound_judge.py seam     FILE... [--picture DIR]            # is this loop seamless?
    /usr/bin/python3 Tools/sound_judge.py say      FILE... [--text "the line" ...]    # whisper.cpp: words + WER
    /usr/bin/python3 Tools/sound_judge.py setup                                       # fetch the local models
    Art/Source/soundjudge/venv/bin/python -I Tools/sound_judge_clap.py ...            # CLAP: sound vs words

numpy and Pillow only (both in /usr/bin/python3; Homebrew's python3 has no numpy); ffmpeg decodes
anything. Read a file's numbers against the tables in the skill, not against your memory.
"""
import os
import sys

# Tools/queue.py shadows the stdlib queue (which numpy and PIL may pull in): drop our own folder.
# (Not -I: that also drops the user site where /usr/bin/python3 keeps numpy.)
sys.path = [p for p in sys.path if os.path.abspath(p or ".") != os.path.dirname(os.path.abspath(__file__))]
import argparse
import json
import subprocess

import numpy as np

SR = 32000
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
WORK = os.path.join(ROOT, "Art/Source/soundjudge")          # git-ignored: models, venv
# whisper.cpp (ggml-org, MIT; brew whisper-cpp) with OpenAI's small.en weights (MIT) in ggml form
WHISPER = ("ggml-small.en.bin", "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-small.en.bin",
           "c6138d6d58ecc8322097e0f987c32f1be8bb0a18532a3f88f734d1bbf9c41e5d")
VENV_PINS = ["torch==2.15.0", "transformers==5.27.1", "huggingface_hub==2.7.0", "numpy==2.4.6"]  # the tested set
SAYS_WER = 0.25   # a line "says its text" at or under this word error rate (fixed before the blind test)


def decode(path, sr=SR, mono=True):
    """Any format ffmpeg reads -> float32 at sr (mono, or (n, ch) when mono=False)."""
    ch = 1 if mono else 2
    out = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-ac", str(ch), "-ar", str(sr),
                          "-f", "f32le", "-"], capture_output=True, check=True).stdout
    a = np.frombuffer(out, dtype=np.float32)
    return a if mono else a.reshape(-1, ch)


def db(x, floor=1e-9):
    return 20 * np.log10(np.maximum(np.asarray(x, dtype=np.float64), floor))


def frames(a, n, hop):
    if len(a) < n:
        a = np.pad(a, (0, n - len(a)))
    m = 1 + (len(a) - n) // hop
    idx = np.arange(n)[None, :] + hop * np.arange(m)[:, None]
    return a[idx]


def stft(a, n=1024, hop=256):
    f = frames(a, n, hop) * np.hanning(n)
    return np.abs(np.fft.rfft(f, axis=1)), np.fft.rfftfreq(n, 1 / SR)


# ---------------------------------------------------------------- today's numbers (Tools/CLAUDE.md)
def numbers(a):
    spec = np.abs(np.fft.rfft(a * np.hanning(len(a)))) ** 2 if len(a) > 1 else np.zeros(2)
    fr = np.fft.rfftfreq(len(a), 1 / SR)
    tot = spec.sum() + 1e-20
    return dict(seconds=round(len(a) / SR, 3), rms=round(float(np.sqrt(np.mean(a ** 2))), 4),
                peak=round(float(np.abs(a).max()), 3), centroid_hz=int((fr * spec).sum() / tot),
                under120=round(float(spec[fr < 120].sum() / tot), 3))


# ---------------------------------------------------------------- richer features
def envelope_db(a, win=0.01):
    n = max(1, int(SR * win))
    f = frames(a, n, n)
    return db(np.sqrt(np.mean(f ** 2, axis=1)))


def edge_silence(a, rel_db=-50):
    """Seconds of lead and trail below rel_db of the peak (make_audio's trim rule)."""
    e = envelope_db(a, 0.005)
    loud = np.nonzero(e > e.max() + rel_db)[0]
    if len(loud) == 0:
        return len(a) / SR, len(a) / SR
    return loud[0] * 0.005, (len(e) - 1 - loud[-1]) * 0.005


def features(a):
    out = numbers(a)
    e = envelope_db(a)                       # 10 ms frames
    pk = int(np.argmax(e)); top = e[pk]
    lin = 10 ** (e / 20); lp = lin[pk]
    rise = np.nonzero(lin[:pk + 1] >= 0.1 * lp)[0]
    out["attack_ms"] = int((pk - rise[0]) * 10) if len(rise) else 0
    below = np.nonzero(e[pk:] < top - 30)[0]
    out["tail_s_to_-30dB"] = round(below[0] * 0.01, 2) if len(below) else round((len(e) - pk) * 0.01, 2)
    out["peak_at_s"] = round(pk * 0.01, 2)
    act = e[e > top - 40]
    out["loudness_range_db"] = round(float(np.percentile(act, 95) - np.percentile(act, 10)), 1) if len(act) > 4 else 0.0
    out["crest_db"] = round(float(db(np.abs(a).max()) - db(np.sqrt(np.mean(a ** 2)) + 1e-12)), 1)
    lead, trail = edge_silence(a)
    out["edge_silence_s"] = [round(float(lead), 2), round(float(trail), 2)]

    S, fr = stft(a)
    P = S ** 2
    loud = P.sum(axis=1) > (P.sum(axis=1).max() * 1e-4)  # ignore near-silent frames
    Pl = P[loud] if loud.any() else P
    tot = Pl.sum() + 1e-20
    bands = [(0, 120), (120, 500), (500, 2000), (2000, 6000), (6000, SR / 2 + 1)]
    out["band_share"] = {f"{lo}-{int(hi)}": round(float(Pl[:, (fr >= lo) & (fr < hi)].sum() / tot), 3)
                         for lo, hi in bands}
    cum = np.cumsum(Pl.sum(axis=0)); out["rolloff85_hz"] = int(fr[np.searchsorted(cum, 0.85 * cum[-1])])
    # noisiness: spectral flatness 0 (pure tones) .. 1 (white noise), median over loud frames
    hi95 = fr[np.searchsorted(cum, 0.95 * cum[-1])]; bandsel = (fr >= 50) & (fr <= max(hi95, 200))
    Pb = np.sqrt(Pl[:, bandsel])               # magnitudes over the band the sound occupies
    g = np.exp(np.mean(np.log(Pb + 1e-12), axis=1)); m = np.mean(Pb, axis=1) + 1e-12
    out["flatness"] = round(float(np.median(g / m)), 3)
    # onsets: the 10 ms loudness jumps 9 dB over its minimum of the 50 ms before, 60 ms apart
    keep = []
    for i in range(5, len(e)):
        if e[i] > top - 40 and e[i] - e[i - 5:i].min() > 9 and (not keep or i - keep[-1] >= 6):
            keep.append(i)
    out["onsets"] = len(keep) + (1 if e[:5].max() > top - 20 else 0)   # a sound that starts at once
    out["onsets_per_s"] = round(out["onsets"] / max(len(a) / SR, 0.05), 2)
    # pitch: autocorrelation per 40 ms frame, 60-1200 Hz; strength = normalised peak
    f0s, strs = [], []
    n = int(0.04 * SR)
    for fr_ in frames(a, n, n // 2)[::2]:
        fr_ = fr_ - fr_.mean()
        if np.sqrt(np.mean(fr_ ** 2)) < 10 ** ((top - 35) / 20):
            continue
        ac = np.fft.irfft(np.abs(np.fft.rfft(fr_, 2 * n)) ** 2)[:n]
        if ac[0] <= 0:
            continue
        lo, hi = int(SR / 1200), int(SR / 60)
        neg = np.nonzero(ac[:hi] < 0)[0]        # past the first zero: a smooth noise's lag-1 likeness is no pitch
        if len(neg) == 0:
            continue
        lo = max(lo, neg[0])
        if lo >= hi - 1:
            continue
        j = lo + int(np.argmax(ac[lo:hi])); strs.append(ac[j] / ac[0]); f0s.append(SR / j)
    out["pitch_strength"] = round(float(np.median(strs)), 2) if strs else 0.0
    out["pitch_hz"] = int(np.median(f0s)) if strs and np.median(strs) > 0.5 else None
    # envelope modulation: the strongest repetition rate of the 10 ms envelope, 2-40 Hz
    if len(e) > 64:
        x = lin - lin.mean(); spec = np.abs(np.fft.rfft(x * np.hanning(len(x))))
        mf = np.fft.rfftfreq(len(x), 0.01); sel = (mf >= 2) & (mf <= 40)
        if sel.any() and spec[sel].max() > 0:
            j = np.argmax(spec[sel]); out["pulse_rate_hz"] = round(float(mf[sel][j]), 1)
            out["pulse_strength"] = round(float(spec[sel][j] / (np.sqrt(np.sum(spec[1:] ** 2)) + 1e-12)), 2)
    return out


# ---------------------------------------------------------------- pictures
def picture(a, path, title="", seconds=None, mark=None):
    """Log-frequency spectrogram (50 Hz-16 kHz) over a loudness strip; Claude Reads the PNG."""
    from PIL import Image, ImageDraw
    if seconds and len(a) > seconds * SR:
        a = a[: int(seconds * SR)]
    n, hop = 2048, max(16, len(a) // 900)
    S, fr = stft(a, n, hop)
    W, H, EH, L, T = S.shape[0], 300, 70, 46, 18
    edges = np.geomspace(50, 16000, H + 1)
    img = np.zeros((H, W))
    for i in range(H):
        sel = (fr >= edges[i]) & (fr < edges[i + 1])
        if not sel.any():
            sel = np.abs(fr - edges[i]).argmin()
        img[H - 1 - i] = S[:, sel].max(axis=1) if np.ndim(sel) else S[:, sel]
    d = db(img); d = np.clip((d - (d.max() - 80)) / 80, 0, 1)
    # colour: black -> blue -> yellow -> white
    r = np.clip(3 * d - 1.2, 0, 1); g = np.clip(2.2 * d - 0.8, 0, 1); b = np.clip(np.where(d < 0.5, 2 * d, 2 - 2 * d) + 0.2 * d, 0, 1)
    rgb = (np.stack([r, g, b], -1) * 255).astype(np.uint8)
    canvas = Image.new("RGB", (W + L + 8, H + EH + T + 26), (16, 16, 16))
    canvas.paste(Image.fromarray(rgb), (L, T))
    dr = ImageDraw.Draw(canvas)
    dr.text((L, 2), title[:110], fill=(230, 230, 230))
    for hz in (100, 300, 1000, 3000, 10000):
        y = T + H - 1 - int(np.searchsorted(edges, hz) * 1.0)
        dr.line([(L - 4, y), (L + W, y)], fill=(70, 70, 70)); dr.text((2, y - 6), f"{hz if hz < 1000 else str(hz // 1000) + 'k'}", fill=(200, 200, 200))
    # loudness strip, 0 to -60 dB of full scale
    e = envelope_db(a, hop / SR)[:W]
    y0 = T + H + 6
    for x, v in enumerate(e):
        h = int(np.clip((v + 60) / 60, 0, 1) * (EH - 4))
        dr.line([(L + x, y0 + EH - 2), (L + x, y0 + EH - 2 - h)], fill=(120, 200, 120))
    dr.text((2, y0), "0dB", fill=(200, 200, 200)); dr.text((2, y0 + EH - 12), "-60", fill=(200, 200, 200))
    dur = len(a) / SR
    step = next(s for s in (0.05, 0.1, 0.25, 0.5, 1, 2, 5, 10, 20, 30, 60) if dur / s <= 10)
    t = 0.0
    while t <= dur + 1e-9:
        x = L + int(t / dur * (W - 1))
        dr.line([(x, y0 + EH), (x, y0 + EH + 4)], fill=(200, 200, 200)); dr.text((x - 8, y0 + EH + 6), f"{t:g}s", fill=(200, 200, 200))
        t += step
    if mark is not None:
        x = L + int(mark / dur * (W - 1)); dr.line([(x, T), (x, y0 + EH)], fill=(255, 60, 60))
    canvas.save(path)
    return path


# ---------------------------------------------------------------- loop seams
def seam(a):
    """Is the jump from the last sample back to the first like any other moment in the file?
    The wrap is scored against every other boundary of the same 20 ms frames: as a percentile
    for loudness and spectrum change, as a multiple of the median step for the sample jump."""
    out = {}
    lead, trail = edge_silence(a)
    out["edge_silence_s"] = round(float(lead + trail), 3)
    w = int(0.02 * SR)
    f = frames(a, w, w)
    if len(f) < 8:
        out["verdict"] = "too short"; return out
    lv = db(np.sqrt(np.mean(f ** 2, axis=1)) + 1e-9)
    sp = np.log1p(np.abs(np.fft.rfft(f * np.hanning(w), axis=1)) * 100)
    sp = sp / (np.linalg.norm(sp, axis=1, keepdims=True) + 1e-12)
    dl = np.abs(np.diff(lv)); ds = 1 - np.sum(sp[1:] * sp[:-1], axis=1)
    wl = abs(lv[0] - lv[-1]); ws = 1 - float(np.dot(sp[0], sp[-1]))
    out["level_step_db"] = round(float(wl), 2)
    out["level_pct"] = round(float((dl < wl).mean() * 100), 1)
    out["spectrum_pct"] = round(float((ds < ws).mean() * 100), 1)
    steps = np.abs(np.diff(a)); jump = abs(float(a[0] - a[-1]))
    out["sample_jump_x"] = round(jump / (np.percentile(steps, 99) + 1e-9), 2)
    bad = []
    if out["edge_silence_s"] > 0.05: bad.append("silence at the edges")
    if out["level_pct"] >= 99.5 and wl > 3: bad.append("loudness jumps")
    if out["spectrum_pct"] >= 99.5: bad.append("timbre jumps")
    if out["sample_jump_x"] > 2: bad.append("click")
    out["verdict"] = "seam: " + ", ".join(bad) if bad else "seamless"
    return out


# ---------------------------------------------------------------- speech
def words(t):
    import re
    return re.sub(r"[^a-z0-9' ]+", " ", t.lower().replace("-", " ")).split()


def wer(ref, hyp):
    r, h = words(ref), words(hyp)
    d = list(range(len(h) + 1))
    for i in range(1, len(r) + 1):
        prev, d[0] = d[0], i
        for j in range(1, len(h) + 1):
            cur = min(d[j] + 1, d[j - 1] + 1, prev + (r[i - 1] != h[j - 1]))
            prev, d[j] = d[j], cur
    return d[len(h)] / max(len(r), 1)


def transcribe(path):
    import tempfile
    model = os.path.join(WORK, "models", WHISPER[0])
    if not os.path.exists(model):
        sys.exit(f"no {model}: run  /usr/bin/python3 Tools/sound_judge.py setup")
    with tempfile.TemporaryDirectory() as t:
        w = os.path.join(t, "a.wav")
        subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-ac", "1", "-ar", "16000", "-c:a", "pcm_s16le", w], check=True)
        r = subprocess.run(["whisper-cli", "-m", model, "-f", w, "-l", "en", "-nt", "-np", "-t", "4"],
                           capture_output=True, text=True, check=True)
    return " ".join(r.stdout.split())


def setup():
    """Fetch what `say` and the CLAP script need (licences: the skill's Tools and models table)."""
    import hashlib
    import shutil
    import urllib.request
    if not shutil.which("whisper-cli"):
        subprocess.run(["brew", "install", "whisper-cpp"], check=True)
    os.makedirs(os.path.join(WORK, "models"), exist_ok=True)
    m = os.path.join(WORK, "models", WHISPER[0])
    if not os.path.exists(m):
        print("fetching", WHISPER[0]); urllib.request.urlretrieve(WHISPER[1], m)
    h = hashlib.sha256(open(m, "rb").read()).hexdigest()
    if h != WHISPER[2]:
        sys.exit(f"{m}: sha256 {h} is not the pinned one")
    v = os.path.join(WORK, "venv")
    if not os.path.exists(os.path.join(v, "bin/python")):
        subprocess.run(["uv", "venv", "-q", "-p", "3.11", v], check=True)
        subprocess.run(["uv", "pip", "install", "-q", *VENV_PINS], check=True,
                       env=dict(os.environ, VIRTUAL_ENV=v))
    subprocess.run([os.path.join(v, "bin/python"), "-I", os.path.join(ROOT, "Tools/sound_judge_clap.py"), "fetch"],
                   check=True, env=dict(os.environ, HF_HUB_DISABLE_TELEMETRY="1", HF_HUB_OFFLINE="0"))
    print("setup ok")


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("cmd", choices=["numbers", "features", "picture", "seam", "say", "setup"])
    ap.add_argument("files", nargs="*")
    ap.add_argument("--text", nargs="+", help="say: the line(s) it should say; with several, the best match is named")
    ap.add_argument("--out", help="picture: folder for the PNGs")
    ap.add_argument("--picture", help="seam: also draw last 2 s + first 2 s with the wrap marked, into this folder")
    ap.add_argument("--seconds", type=float, help="picture: only the first N seconds")
    ap.add_argument("--start", type=float, default=0, help="start N seconds in (all commands)")
    ap.add_argument("--json", action="store_true")
    o = ap.parse_args()
    if o.cmd == "setup":
        return setup()
    res = {}
    for p in o.files:
        name = os.path.basename(p)
        if o.cmd == "say":
            heard = transcribe(p); r = {"heard": heard}
            if o.text:
                ws = [round(wer(t, heard), 3) for t in o.text]; i = int(np.argmin(ws))
                r.update(wer=ws[i], best_text=o.text[i] if len(o.text) > 1 else None,
                         says_it=ws[i] <= SAYS_WER)
                if len(o.text) > 1: r["wer_all"] = ws
            res[name] = r; continue
        a = decode(p)[int(o.start * SR):]
        if o.cmd == "numbers":
            res[name] = numbers(a)
        elif o.cmd == "features":
            res[name] = features(a)
        elif o.cmd == "picture":
            os.makedirs(o.out, exist_ok=True)
            res[name] = picture(a, os.path.join(o.out, os.path.splitext(name)[0] + ".png"), name, o.seconds)
        else:
            res[name] = seam(a)
            if o.picture:
                os.makedirs(o.picture, exist_ok=True)
                k = min(len(a) // 2, 2 * SR)
                res[name]["picture"] = picture(np.concatenate([a[-k:], a[:k]]),
                                               os.path.join(o.picture, os.path.splitext(name)[0] + "_wrap.png"),
                                               name + ": end | start (red = the wrap)", mark=k / SR)
    if o.json:
        print(json.dumps(res, indent=1, default=float))
    else:
        for k, v in res.items():
            print(k, json.dumps(v, default=float))


if __name__ == "__main__":
    main()
