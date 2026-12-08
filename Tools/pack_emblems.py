#!/usr/bin/python3
"""Cut the command cards' emblems out of the sheets made with an image model.

    /usr/bin/python3 Tools/pack_emblems.py [--out DIR]

(/usr/bin/python3: numpy and Pillow.) Sources: Art/Source/llm/emblems/sheet_<n>.png
(git-ignored, not fetchable again: keep a copy), seven pictures of four emblems each in a
2 x 2 grid on black (square gunmetal medallions with a star-blue enamel symbol), made with
Google Gemini on 2026-12-03 from prompt 19 in docs/lore/prompts.md. Written to
Assets/StarForge/Resources/Emblems/ (or --out), one emblem_<name>.png each:

  OUT x OUT px RGBA, the medallion square in the middle. Alpha is the medallion's
  silhouette: the black ground is what a flood from the quarter's edges reaches through
  dark texels, so the dark iron inside the rim stays opaque however dark it is; the edge
  is softened by taking the mask down with the picture. Read by `View/Emblems.cs`
  (Resources.Load), drawn on the command cards in place of a glyph.
"""
import argparse
import os
from collections import deque

import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Art", "Source", "llm", "emblems")
OUT_DIR = os.path.join(ROOT, "Assets", "StarForge", "Resources", "Emblems")
OUT = 128           # texture size; the card draws it at 56 logical px (112 on a Retina panel)
DARK = 0.05         # luminance under which a texel may be the black ground (JPEG noise sits under it)
MARGIN = 0.03       # clear border round the medallion, a share of the texture
# Reading order of each sheet: top left, top right, bottom left, bottom right.
# None: an emblem left out. Sheet 2's claws and sheet 3's wheeled field cannon were redone on
# sheet 6 as a venom fang and a rotary cannon, whose barrels crossed the rim (the crop cut them):
# sheet 7 has it inside. The rest of sheets 6 and 7 were spares.
SHEETS = [
    ["inf_weapons", "inf_armour", "veh_weapons", "veh_plating"],
    [None, "creature_carapace", "mech_hunter", "mech_servos"],
    ["mech_armour", None, "mech_hardpoint", "mech_targeting"],
    ["attack_move", "stop", "hold", "fire_at"],
    ["cancel", "back", "dismantle", "guild"],
    [None, "creature_venom", None, None],
    ["mech_weapons", None, None, None],
]


def ground(lum):
    """True where the flood from the edges reaches through dark texels."""
    h, w = lum.shape
    dark = lum < DARK
    seen = np.zeros_like(dark)
    q = deque()
    for y in range(h):
        for x in (0, w - 1):
            if dark[y, x] and not seen[y, x]:
                seen[y, x] = True; q.append((y, x))
    for x in range(w):
        for y in (0, h - 1):
            if dark[y, x] and not seen[y, x]:
                seen[y, x] = True; q.append((y, x))
    while q:
        y, x = q.popleft()
        for ny, nx in ((y - 1, x), (y + 1, x), (y, x - 1), (y, x + 1)):
            if 0 <= ny < h and 0 <= nx < w and dark[ny, nx] and not seen[ny, nx]:
                seen[ny, nx] = True; q.append((ny, nx))
    return seen


def cut(rgb, name):
    lum = rgb[..., 0] * 0.299 + rgb[..., 1] * 0.587 + rgb[..., 2] * 0.114
    solid = ~ground(lum)
    # The medallion's box from the rows and columns it fills over half their run: a speck in
    # the ground cannot move it, nor a symbol that strays over the rim.
    rs, cs = solid.sum(axis=1), solid.sum(axis=0)
    rows = np.nonzero(rs > 0.5 * rs.max())[0]
    cols = np.nonzero(cs > 0.5 * cs.max())[0]
    if len(rows) < 2 or len(cols) < 2:
        raise SystemExit(f"{name}: no medallion found")
    y0, y1, x0, x1 = rows.min(), rows.max() + 1, cols.min(), cols.max() + 1
    side = max(y1 - y0, x1 - x0)
    pad = int(round(side * MARGIN / (1 - 2 * MARGIN)))
    cy, cx = (y0 + y1) // 2, (x0 + x1) // 2
    half = side // 2 + pad
    h, w = solid.shape
    a0, a1, b0, b1 = cy - half, cy + half, cx - half, cx + half
    if a0 < 0 or b0 < 0 or a1 > h or b1 > w:
        raise SystemExit(f"{name}: the medallion touches its quarter's edge")
    rgba = np.dstack([rgb[a0:a1, b0:b1], solid[a0:a1, b0:b1].astype(np.float64)])
    # Black under the clear ground: the import's Alpha Is Transparency pulls the rim's colour out.
    im = Image.fromarray((rgba * 255 + 0.5).astype(np.uint8))
    im = im.resize((OUT, OUT), Image.LANCZOS)
    a = np.asarray(im).astype(np.float64) / 255.0
    return a, (x1 - x0, y1 - y0)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=OUT_DIR)
    args = ap.parse_args()
    os.makedirs(args.out, exist_ok=True)
    for i, names in enumerate(SHEETS):
        path = None
        for ext in ("png", "jpg", "jpeg"):
            p = os.path.join(SRC, f"sheet_{i + 1}.{ext}")
            if os.path.exists(p):
                path = p
                break
        if path is None:
            raise SystemExit(f"missing {SRC}/sheet_{i + 1}.png")
        rgb = np.asarray(Image.open(path).convert("RGB")).astype(np.float64) / 255.0
        h, w = rgb.shape[:2]
        quarters = [rgb[:h // 2, :w // 2], rgb[:h // 2, w // 2:], rgb[h // 2:, :w // 2], rgb[h // 2:, w // 2:]]
        for name, q in zip(names, quarters):
            if name is None:
                continue
            a, size = cut(q, name)
            out = os.path.join(args.out, f"emblem_{name}.png")
            Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(out, optimize=True)
            print(f"{os.path.relpath(out, ROOT)}  medallion {size[0]}x{size[1]} px in {os.path.basename(path)} ({w}x{h})")


if __name__ == "__main__":
    main()
