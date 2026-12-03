#!/usr/bin/python3
"""Cut the HUD's panel frame out of the picture made with an image model into a
small, exactly symmetric 9-slice texture.

    /usr/bin/python3 Tools/pack_hud_frame.py [--out DIR]

(/usr/bin/python3: numpy and Pillow.) Source: Art/Source/llm/hud_frame.jpg (git-ignored,
not fetchable again: keep a copy), 1024 px, one empty square frame of dark blued iron
with a star-blue enamel line and riveted corner plates on black, made with Google
Gemini on 2026-12-03 from prompt 17 in docs/lore/prompts.md. Written to
Assets/StarForge/UI/Hud/ (or --out):

  hud_frame.png  OUT x OUT px RGBA, drawn at half size (`-unity-slice-scale: 0.5`, so it
                 stays sharp on a Retina panel), sliced SLICE px on every side
                 (StarForgeHUD.uss `.panel--framed`). Only the top-left quarter of the
                 picture is used and mirrored into the other three, since a picture
                 from an image model is never quite symmetric and a 9-slice shows it.
                 Alpha comes from brightness over the black ground: the inside is
                 clear, so the panel's own translucent fill shows through.
"""
import argparse
import os

import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Art", "Source", "llm", "hud_frame.jpg")
OUT_DIR = os.path.join(ROOT, "Assets", "StarForge", "UI", "Hud")
OUT = 64            # texture size; drawn at 32 logical px at slice scale 0.5
SLICE = 24          # corner size in texture px (12 logical)
BLACK = 0.035       # brightness of the picture's ground (JPEG noise sits under it)
SPAN = 64           # bright texels a row or column needs to count as the frame's


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=OUT_DIR)
    args = ap.parse_args()

    rgb = np.asarray(Image.open(SRC).convert("RGB")).astype(np.float64) / 255.0
    lum = rgb[..., 0] * 0.299 + rgb[..., 1] * 0.587 + rgb[..., 2] * 0.114
    on = lum > 0.08
    # The frame's box from the rows and columns the frame crosses (more than SPAN bright
    # texels each), so a stray bright speck in the black ground cannot move it. Up to 64
    # this is the box of every bright texel of hud_frame.jpg; at 256 it loses the corners'
    # rounded rims.
    rows = np.nonzero(on.sum(axis=1) > SPAN)[0]
    cols = np.nonzero(on.sum(axis=0) > SPAN)[0]
    if len(rows) < 2 or len(cols) < 2:
        raise SystemExit("no frame found: no row or column has %d bright texels" % SPAN)
    y0, y1, x0, x1 = rows.min(), rows.max(), cols.min(), cols.max()
    # The border's width, read across the left side's middle; the corner plates are
    # about twice it. The crop takes the corner plate with a little of the side.
    mid = (y0 + y1) // 2
    row = on[mid, x0:x0 + 200]
    if not row.any() or row[int(np.argmax(row)):].all():
        raise SystemExit("the left side's middle row has no side, or no clear inside after it")
    first = int(np.argmax(row))                          # where the side starts on this row
    border = first + int(np.argmin(row[first:]))         # and where the clear inside begins
    corner = int(round(max(border, 8) * 2.2))

    # Top-left quarter of the 9-slice: the corner, a run of the top side, a run of the
    # left side, and clear inside, each scaled so the corner fills SLICE px.
    scale = SLICE / corner
    half = OUT // 2
    side = half - SLICE                                  # stretchable run, texture px
    src_side = int(round(side / scale))
    xm = (x0 + x1) // 2
    quarter = np.zeros((half, half, 4))

    def put(dst_y, dst_x, crop, h, w):
        img = Image.fromarray((np.clip(crop, 0, 1) * 255).astype(np.uint8)).resize((w, h), Image.LANCZOS)
        quarter[dst_y:dst_y + h, dst_x:dst_x + w, :3] = np.asarray(img).astype(np.float64) / 255.0

    put(0, 0, rgb[y0:y0 + corner, x0:x0 + corner], SLICE, SLICE)
    put(0, SLICE, rgb[y0:y0 + corner, xm - src_side:xm], SLICE, side)          # top side, uniform
    put(SLICE, 0, rgb[mid - src_side:mid, x0:x0 + corner], side, SLICE)        # left side, uniform
    q = quarter[..., :3]
    ql = q[..., 0] * 0.299 + q[..., 1] * 0.587 + q[..., 2] * 0.114
    quarter[..., 3] = np.clip((ql - BLACK) / 0.06, 0.0, 1.0)
    quarter[SLICE:, SLICE:] = 0.0                                               # the inside, clear

    top = np.concatenate([quarter, quarter[:, ::-1]], axis=1)
    full = np.concatenate([top, top[::-1]], axis=0)
    os.makedirs(args.out, exist_ok=True)
    path = os.path.join(args.out, "hud_frame.png")
    Image.fromarray((full * 255 + 0.5).astype(np.uint8)).save(path, optimize=True)
    print("hud_frame.png %dx%d, slice %d: frame %d..%d x %d..%d in the source, border %d px, corner crop %d px, "
          "opaque %.1f%%" % (OUT, OUT, SLICE, x0, x1, y0, y1, border, corner,
                             100.0 * (full[..., 3] > 0.5).mean()))


if __name__ == "__main__":
    main()
