#!/usr/bin/python3
"""Pack the opponent's three dossier portraits for the menu.

    /usr/bin/python3 Tools/pack_portraits.py [--out DIR]

(/usr/bin/python3: numpy and Pillow.) Sources: Art/Source/llm/portraits/opponent_<grade>_v1.jpg
(git-ignored, not fetchable again: keep a copy), 1376 x 768, the officer across the field in the
iron, painted, made with Google Gemini on 2026-12-03 from prompt 18 in docs/lore/prompts.md.
Written to Assets/StarForge/UI/Art/ (or --out) as opponent_<grade>.jpg, 1408 x 768 (the size the
menu tiles were laid out for), scaled to the width and cut at the bottom only: the tiles crop from
the top (StarForgeMenu.uss `.m-portrait`), so the masts stay in.

The grade shows in the cape's trim (lore: capes from rank 2, bronze trim at 2, gold at 3). Gemini
gave the Veteran the Commander's gold, so `bronze()` recolours the trim along the cape's edges:
gold pixels within 6 px of the orange-red cloth, at their own luminance x 0.85, tinted copper-brown.
Torches and tent lights lie far from the cloth and keep their colour.
"""
import argparse
import os

import numpy as np
from PIL import Image, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Art", "Source", "llm", "portraits")
OUT_DIR = os.path.join(ROOT, "Assets", "StarForge", "UI", "Art")
W, H = 1408, 768
QUALITY = 88        # the Nov 2026 holograms' tables averaged 5.4 (luma): about this


def hsv(a):
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    mx = a.max(-1)
    d = mx - a.min(-1) + 1e-6
    h = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    return h, d / (mx + 1e-6), mx


def bronze(im):
    a = np.asarray(im.convert("RGB")).astype(np.float32) / 255
    h, s, v = hsv(a)
    cape = ((h < 22) | (h > 345)) & (s > 0.5) & (v > 0.25)
    near = np.asarray(Image.fromarray((cape * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(13))) > 0
    gold = (h > 28) & (h < 64) & (s > 0.18) & (v > 0.28) & near
    m = Image.fromarray((gold * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.GaussianBlur(0.8))
    w = np.asarray(m).astype(np.float32)[..., None] / 255
    lum = (a * np.array([0.299, 0.587, 0.114], dtype=np.float32)).sum(-1, keepdims=True)
    tint = np.array([0.74, 0.50, 0.30], dtype=np.float32) / 0.55     # copper-brown at unit luminance
    res = a * (1 - w) + np.clip(lum * 0.85 * tint, 0, 1) * w
    print(f"  bronze trim: {int(gold.sum())} px")
    return Image.fromarray((res * 255 + 0.5).astype(np.uint8))


def fit(im):
    h = round(im.height * W / im.width)
    if h < H:
        raise SystemExit(f"source {im.size} is too short for {W}x{H}")
    return im.resize((W, h), Image.LANCZOS).crop((0, 0, W, H))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=OUT_DIR)
    args = ap.parse_args()
    os.makedirs(args.out, exist_ok=True)
    for grade in ("recruit", "veteran", "commander"):
        im = Image.open(os.path.join(SRC, f"opponent_{grade}_v1.jpg")).convert("RGB")
        print(grade, im.size)
        if grade == "veteran":
            im = bronze(im)
        out = os.path.join(args.out, f"opponent_{grade}.jpg")
        fit(im).save(out, quality=QUALITY, optimize=True, dpi=(300, 300))
        print(f"  -> {out} {os.path.getsize(out)} bytes")


if __name__ == "__main__":
    main()
