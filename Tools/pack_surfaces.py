#!/usr/bin/python3
"""Pack the realism pass's surface pictures (made with an image model) for SF_Unit and SF_Water.

    /usr/bin/python3 Tools/pack_surfaces.py [--out DIR] [iron|chips|foam ...]     (default: all three)

(/usr/bin/python3: it has numpy and Pillow.) Sources, 2048 px, git-ignored, not fetchable again,
made with Google Gemini on 2026-12-15 from prompts 20, 21 and 23 in docs/lore/prompts.md:
Art/Source/llm/iron_plate.jpg, paint_chips.jpg, water_foam.jpg. Prompt 22's creature_hide.jpg is
read by blender/build_creatures.py itself. Written to Assets/StarForge/Art/Textures/ (or --out):

  armor.png's blue   the chipped paint, twice over the tile (once on iron.png's): not black and white but a
                     field, 0.5 at a flake's outline and rising into it, so SF_Unit grows or shrinks
                     the flakes by moving its threshold (edges and wear), and far mips blur to the
                     mean, under the threshold: no flakes rather than shimmer. Red and green stay the
                     plating (the shader reads red), alpha the damage mask.
  iron.png, iron_n.png   the infantry's plate, laid out as armor.png and armor_n.png are: plating in
                     red and green (mean and spread as pack_plating.py's, which wear and the detail
                     multiply are tuned to), the same chips in blue, armor.png's damage in alpha.
  water_foam.jpg     the foam net, its black ground at 0 and its lines near 1 (linear, stored sRGB).

armor.png must exist: pack_plating.py writes it and calls chips_into_armour itself at its end.
"""
import argparse
import os
import sys

import numpy as np
from PIL import Image

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
LLM = os.path.join(ROOT, "Art", "Source", "llm")
TEX = os.path.join(ROOT, "Assets", "StarForge", "Art", "Textures")
S = 1024
HULL_CHIPS, IRON_CHIPS = 2, 1    # repeats: the tile is 2 m on a hull, 1 m on a man: the largest flake (a fifth of the picture) 20 cm on both
IRON_CONTRAST = 0.075    # pack_plating.py's


def to_srgb(v):
    v = np.clip(v, 0.0, 1.0)
    return np.where(v <= 0.0031308, v * 12.92, 1.055 * np.power(np.maximum(v, 1e-6), 1 / 2.4) - 0.055)


def to_linear(v):
    return np.where(v <= 0.04045, v / 12.92, np.power((v + 0.055) / 1.055, 2.4))


def u8(v):
    return np.clip(v * 255.0 + 0.5, 0, 255).astype(np.uint8)


def luma(name, size):
    """Grey 0..1 at size px. Shrunk with the picture wrapped round, or the filter's edge leaves a seam."""
    im = Image.open(os.path.join(LLM, name)).convert("L")
    n = im.size[0]
    if n == size:
        return np.asarray(im).astype(np.float64) / 255.0
    pad = n // 8
    a = np.pad(np.asarray(im), pad, mode="wrap")
    k = size / n
    big = Image.fromarray(a).resize((int(round(a.shape[1] * k)),) * 2, Image.LANCZOS)
    p = int(round(pad * k))
    return np.asarray(big).astype(np.float64)[p:p + size, p:p + size] / 255.0


def wrap_step(a):
    inner = 0.5 * (np.abs(np.diff(a, axis=1)).mean() + np.abs(np.diff(a, axis=0)).mean())
    return "wrap step %.4f across, %.4f down, between neighbours %.4f" % (
        np.abs(a[:, 0] - a[:, -1]).mean(), np.abs(a[0] - a[-1]).mean(), inner)


def chip_field(repeat):
    from pack_plating import blur
    cell = S // repeat
    m = np.clip((luma("paint_chips.jpg", cell * 2) - 0.1) / 0.8, 0.0, 1.0)
    # Depth into a flake from blurs of three widths: the outline stays the picture's own (the sharp
    # share), a pinprick never climbs far over it and a large flake's heart reaches 1.
    f = 0.40 * blur(m, 1) + 0.25 * blur(m, 4) + 0.35 * blur(m, 12)
    f = f.reshape(cell, 2, cell, 2).mean(axis=(1, 3))
    return np.tile(f, (repeat, repeat))


def merge(path, plate8, chips, alpha):
    Image.merge("RGBA", [Image.fromarray(plate8), Image.fromarray(plate8),
                         Image.fromarray(u8(to_srgb(chips))), alpha]).save(path, optimize=True)


def chips_into_armour(out, src=None):
    path = os.path.join(src or out, "armor.png")
    im = Image.open(path)
    if im.mode != "RGBA":
        sys.exit("%s has no damage mask in its alpha: run Tools/pack_plating.py first" % path)
    r, _, _, a = im.split()
    f = chip_field(HULL_CHIPS)
    merge(os.path.join(out, "armor.png"), np.asarray(r), f, a)
    print("armor.png blue: chips mean %.3f, over 0.5 %.1f%%, over 0.3 %.1f%%; %s"
          % (f.mean(), 100 * (f > 0.5).mean(), 100 * (f > 0.3).mean(), wrap_step(f)))


def iron(out):
    from pack_plating import blur, match_wrap, MEAN, write_grey_png
    lum = luma("iron_plate.jpg", S)
    # The picture has its rivet row at the top and again at the bottom, so it doubles where the
    # tile repeats: the lower one is covered with the plain plate above it, feathered.
    y0, y1, x0, x1, up, f = 974, S, 20, 470, 90, 14
    patch = lum[y0 - up:y1 - up, x0:x1]
    w = np.ones(patch.shape)
    ramp = (np.arange(f) + 1) / (f + 1.0)
    w[:f] *= ramp[:, None]
    w[:, :f] *= ramp[None, :]; w[:, -f:] *= ramp[::-1][None, :]
    lum[y0:y1, x0:x1] = lum[y0:y1, x0:x1] * (1 - w) + patch * w
    lum = match_wrap(match_wrap(lum, 1), 0)
    flat = lum - blur(lum, 40) + lum.mean()
    flat = (flat - flat.mean()) / max(flat.std(), 1e-6) * IRON_CONTRAST + MEAN
    plate = np.clip(flat, 0.05, 0.95)
    plate += MEAN - plate.mean()
    hp = lum - blur(lum, 6)
    hp = blur(np.clip(hp / (3.0 * hp.std()), -1.0, 1.0), 1)
    alpha = Image.open(os.path.join(TEX, "armor.png")).split()[3]
    merge(os.path.join(out, "iron.png"), u8(plate), chip_field(IRON_CHIPS), alpha)
    write_grey_png(os.path.join(out, "iron_n.png"), 0.5 + 0.3 * hp)
    print("iron.png: mean %.3f, spread %.3f; %s" % (plate.mean(), plate.std(), wrap_step(plate)))


def foam(out):
    a = to_linear(luma("water_foam.jpg", S))
    top = float(np.percentile(a, 99.0))
    a = np.clip((a - 0.004) / (top * 0.7), 0.0, 1.0) ** 0.6     # the thin lines lifted to the patches
    Image.fromarray(u8(to_srgb(a))).save(os.path.join(out, "water_foam.jpg"), quality=90)
    print("water_foam.jpg: mean %.3f, foam (over 0.5) %.1f%%; %s" % (a.mean(), 100 * (a > 0.5).mean(), wrap_step(a)))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=TEX)
    ap.add_argument("what", nargs="*", choices=["iron", "chips", "foam", []], default=[])
    args = ap.parse_args()
    what = args.what or ["chips", "iron", "foam"]
    os.makedirs(args.out, exist_ok=True)
    if "chips" in what:
        chips_into_armour(args.out, TEX)
    if "iron" in what:
        iron(args.out)
    if "foam" in what:
        foam(args.out)


if __name__ == "__main__":
    main()
