#!/usr/bin/python3
"""Turn the hull-plating picture made with an image model into the plating texture
every unit and structure is surfaced with (SF_Unit's triplanar panel detail).

    /usr/bin/python3 Tools/pack_plating.py [--out DIR] [--contrast STD]

(/usr/bin/python3: it has numpy and Pillow.) Source: Art/Source/llm/hull_plating.jpg
(git-ignored, not fetchable again: keep a copy), 1024 px, a tileable square of painted
steel plates with seams, rivets, chips and rain streaks, made with Google Gemini on
2026-12-03 from prompt 15 in docs/lore/prompts.md. Written to
Assets/StarForge/Art/Textures/ (or --out, to stage them while a peer holds the Editor):

  armor.png    the plating's brightness, grey (SF_Unit takes colour from the palette
               and divides the detail by its own mean, so only light and dark count),
               mean 0.50, its spread set to --contrast (default 0.075). The home-made
               plating this replaces (Tools/make_panel_texture.py, still there as the
               fallback) read 0.119 with every small plate its own shade, which is what
               made hulls read as brickwork from the RTS camera.
  armor_n.png  the plating's height (seams and the hatch's groove low, rivets and
               chipped lips high), from a high-pass of the picture's brightness; the
               importer turns it into a normal map, as it did the generated one.

armor.png's alpha is the hulls' damage mask (without it every hurt hull chars all
over): this script puts it back with Tools/pack_marks.py's own `armour_damage`, run
on the file it has just written, so the mask stays that script's. Its blue is the chipped
paint, put in last by Tools/pack_surfaces.py's `chips_into_armour`. A later run of
make_panel_texture.py still needs pack_marks.py after it.

Tiling: the source came back nearly seamless (its wrap step 2.9 levels against 1.3
between neighbouring columns), so the edges are matched by spreading each row's
and column's wrap difference over the outer RAMP pixels on both sides. A cross-fade
with the picture shifted half way would draw a second set of seams in the band.
"""
import argparse
import os

import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Art", "Source", "llm", "hull_plating.jpg")
TEX = os.path.join(ROOT, "Assets", "StarForge", "Art", "Textures")
S = 1024
RAMP = 48           # pixels each side of the wrap that take up its difference
MEAN = 0.50


def blur1(a, r, axis):
    k = np.ones(2 * r + 1) / (2 * r + 1)
    return sum(np.roll(a, i, axis=axis) * k[i + r] for i in range(-r, r + 1))


def blur(a, r):
    return blur1(blur1(a, r, 0), r, 1)


def match_wrap(a, axis):
    """Make a[...,0] continue a[...,-1] along `axis` without ghosting: half the wrap
    step is added to the last RAMP lines and taken from the first, fading inward."""
    a = np.moveaxis(a, axis, 0).copy()
    d = a[-1] - a[0]                                   # per line across the seam
    d = blur1(d, 6, 0)                                 # a seam fix, not a copy of the noise
    w = (1.0 - np.arange(RAMP) / RAMP) ** 2            # 1 at the edge, 0 at RAMP
    a[:RAMP] += 0.5 * d[None, :] * w[:, None]
    a[-RAMP:] -= 0.5 * d[None, :] * w[::-1][:, None]
    return np.moveaxis(a, 0, axis)


def seam_on_wrap(a, axis, near):
    """Lay a copy of the picture's own full-length seam (the darkest line within 30 px
    of `near`) across the wrap along `axis`. Without one, a seam that ends at the
    picture's edge ends in the middle of the next tile's plate once it repeats (the
    source's top row has a seam its bottom row lacks). Feathered over its outer 3 px."""
    a = np.moveaxis(a, axis, 0).copy()
    rows = a.mean(axis=1)
    r = near - 30 + int(np.argmin(rows[near - 30:near + 31]))
    half = 9
    band = a[r - half:r + half].copy()
    w = np.ones(2 * half)
    w[:3] = np.array([0.25, 0.5, 0.75]); w[-3:] = np.array([0.75, 0.5, 0.25])
    idx = np.arange(-half, half) % a.shape[0]          # centred on the wrap
    a[idx] = a[idx] * (1.0 - w[:, None]) + band * w[:, None]
    return np.moveaxis(a, 0, axis), r


def write_grey_png(path, grey):
    data = (np.clip(grey, 0, 1) * 255 + 0.5).astype(np.uint8)
    Image.fromarray(np.repeat(data[..., None], 3, axis=2)).save(path, optimize=True)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=TEX)
    ap.add_argument("--contrast", type=float, default=0.075)
    args = ap.parse_args()

    img = Image.open(SRC).convert("RGB")
    if img.size != (S, S):
        img = img.resize((S, S), Image.LANCZOS)
    rgb = np.asarray(img).astype(np.float64) / 255.0
    lum = rgb[..., 0] * 0.299 + rgb[..., 1] * 0.587 + rgb[..., 2] * 0.114   # (a matmul here warns spuriously on macOS numpy)
    wrap_before = (np.abs(lum[:, 0] - lum[:, -1]).mean(), np.abs(lum[0] - lum[-1]).mean())
    lum = match_wrap(match_wrap(lum, 1), 0)
    # The source's full-width seams lie near rows 255 and 765, its full-height one near
    # column 768; only the top/bottom wrap needs one of its own (no seam ends at the
    # left/right wrap: the full-width seams cross it).
    lum, seam_row = seam_on_wrap(lum, 0, 255)
    wrap_after = (np.abs(lum[:, 0] - lum[:, -1]).mean(), np.abs(lum[0] - lum[-1]).mean())

    # Large-scale light and dark out (a pale plate in one tile is a pattern across a
    # hull once it repeats every 2 m), then the spread set and the mean put on MEAN.
    flat = lum - blur(lum, 48) + lum.mean()
    flat = (flat - flat.mean()) / max(flat.std(), 1e-6) * args.contrast + MEAN
    albedo = np.clip(flat, 0.05, 0.95)
    albedo += MEAN - albedo.mean()

    # Height: the picture's detail above its own 6 px surroundings. Seams and grooves
    # are its darkest lines and rivets its brightest dots, so brightness is height here.
    hp = lum - blur(lum, 6)
    hp = blur(np.clip(hp / (3.0 * hp.std()), -1.0, 1.0), 1)
    height = 0.5 + 0.3 * hp                            # 0.2 .. 0.8, as the generated one

    os.makedirs(args.out, exist_ok=True)
    write_grey_png(os.path.join(args.out, "armor.png"), albedo)
    write_grey_png(os.path.join(args.out, "armor_n.png"), height)
    print("armor.png: mean %.3f, spread %.3f; wrap step across %.4f -> %.4f; down %.4f, now the seam of row %d"
          % (albedo.mean(), albedo.std(), wrap_before[0], wrap_after[0], wrap_before[1], seam_row))
    print("armor_n.png: mean %.3f, spread %.3f -> %s" % (height.mean(), height.std(), args.out))

    # The damage mask into armor.png's alpha, by pack_marks.py's own step, reading the
    # plate just written (its TEX is where it reads armor.png from).
    import sys
    sys.dont_write_bytecode = True        # no __pycache__ in Tools/
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    import pack_marks
    pack_marks.TEX = os.path.abspath(args.out)
    pack_marks.armour_damage(os.path.abspath(args.out))
    # And the chipped paint into its blue (SF_Unit reads the plating from red).
    import pack_surfaces
    pack_surfaces.chips_into_armour(os.path.abspath(args.out))


if __name__ == "__main__":
    main()
