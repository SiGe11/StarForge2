#!/usr/bin/env python3
"""Pack the far-zoom class markers (FXDirector.Tactical) into Assets/StarForge/Resources/TacticalMarkers.png.

Own art: each class's glyph is the silhouette (alpha) of one of our own unit icons
(Assets/StarForge/Art/Icons, rendered from our models by Build step 2). Eight 64 px cells in a row, in
FXDirector.MarkerClass order: infantry, vehicle, aircraft, creature, worker, Mech,
structure, then a plain badge. Channels are masks: R the glyph, G the badge, B its dark
rim; SF_Billboard kind 3 paints the badge in the side's colour.

Run with Tools/py (Pillow). --out DIR (it must exist) writes there instead (staging).
"""
import argparse
import os
import sys

from PIL import Image, ImageChops, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ICONS = os.path.join(ROOT, "Assets/StarForge/Art/Icons")
OUT = os.path.join(ROOT, "Assets/StarForge/Resources/TacticalMarkers.png")

# Class -> icon. A unit whose outline says its class at 20 px (the Gorehorn: a Skitter's legs vanish).
CLASSES = ["Trooper", "Mauler", "Kestrel", "Gorehorn", "Worker", "Mech", "Foundry", None]
CELL = 64
SS = 4                      # supersampling
BADGE_R = 26.0              # badge radius in cell pixels
RIM = 3.0                   # dark rim outside it
GLYPH_BOX = 36.0            # the glyph fits this square


def badge(shape):
    """G (badge) and B (rim) masks at SS x CELL. shape: circle, square (structures), hexagon (the Mech)."""
    n = CELL * SS
    c = n / 2.0
    g = Image.new("L", (n, n), 0)
    b = Image.new("L", (n, n), 0)
    dg, db = ImageDraw.Draw(g), ImageDraw.Draw(b)
    r, rr = BADGE_R * SS, (BADGE_R + RIM) * SS
    if shape == "hexagon":
        # The Mech: a hexagon, point up, a little larger (told from a soldier at a glance).
        import math
        def hexagon(rad):
            return [(c + rad * math.sin(math.radians(60 * k)), c - rad * math.cos(math.radians(60 * k))) for k in range(6)]
        db.polygon(hexagon(rr * 1.06), fill=255)
        dg.polygon(hexagon(r * 1.06), fill=255)
    elif shape == "square":
        # Structures: a rounded square (a building is not a unit).
        k = 0.86
        db.rounded_rectangle([c - rr * k, c - rr * k, c + rr * k, c + rr * k], radius=9 * SS, fill=255)
        dg.rounded_rectangle([c - r * k, c - r * k, c + r * k, c + r * k], radius=7 * SS, fill=255)
    else:
        db.ellipse([c - rr, c - rr, c + rr, c + rr], fill=255)
        dg.ellipse([c - r, c - r, c + r, c + r], fill=255)
    b = ImageChops.subtract(b, g)
    return g, b


def glyph(name):
    """R mask: the icon's silhouette, fitted to GLYPH_BOX and centred, at SS x CELL."""
    n = CELL * SS
    out = Image.new("L", (n, n), 0)
    if name is None:
        return out
    path = os.path.join(ICONS, f"sf_ui_icon_{name}.png")
    icon = Image.open(path).convert("RGBA")
    a = icon.getchannel("A").point(lambda v: 255 if v > 96 else 0)
    box = a.getbbox()
    if box is None:
        sys.exit(f"{path}: empty alpha")
    a = a.crop(box)
    w, h = a.size
    s = GLYPH_BOX * SS / max(w, h)
    a = a.resize((max(1, round(w * s)), max(1, round(h * s))), Image.LANCZOS)
    out.paste(a, ((n - a.size[0]) // 2, (n - a.size[1]) // 2))
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", help="directory to write TacticalMarkers.png into (staging)")
    args = ap.parse_args()
    atlas = Image.new("RGBA", (CELL * len(CLASSES), CELL), (0, 0, 0, 255))
    for i, name in enumerate(CLASSES):
        g, b = badge("square" if name == "Foundry" else "hexagon" if name == "Mech" else "circle")
        r = ImageChops.multiply(glyph(name), g)
        cell = Image.merge("RGB", [r, g, b]).resize((CELL, CELL), Image.BOX)
        atlas.paste(cell, (i * CELL, 0))
    path = os.path.join(args.out, "TacticalMarkers.png") if args.out else OUT
    atlas.convert("RGB").save(path, optimize=True)
    print(f"wrote {path}: {atlas.size[0]}x{atlas.size[1]}, cells {', '.join(n or 'badge' for n in CLASSES)}")


if __name__ == "__main__":
    main()
