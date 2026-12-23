"""bake_tree_sprays.py -- game trees from Poly Haven's scans, their crowns made of branch sprays.

    Blender --background --factory-startup --python-exit-code 1 \
        --python Tools/blender/bake_tree_sprays.py -- <out_dir> [KIND ...]

The crown's cards share one sheet of nine sprays (TILES x TILES), each a twig with the scan's
own sprigs on it, drawn large enough (about 340 px) that single leaves and the gaps between
them survive at the game's range. The first bake (bake_scanned_flora.py, still used for the
fern) gave every card a tile of its own, 78 px of everything inside a sphere: a filled disc,
which the game drew as one giant leaf.

Where the cards stand comes from the scan: its foliage is split into clusters; a card lies in
each, its stem end toward the limb it grows from, its face up and outward with some play, sized
by the cluster. How dark a card's corners are is measured too: how much of the scan's foliage
lies between that corner and the sky.

Writes scan_<KIND>_col.png, _nrm.png, _bark.<ext> and <KIND>.json into <out_dir>;
scanned_flora.py builds the model from the json (committed in scanned/).
"""

import json
import math
import os
import random
import shutil
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy
import bmesh
import numpy as np
from mathutils import Matrix, Vector

import bake_scanned_flora as O

SHEET = 1024
TILES = 3
GROW = 0.3      # coverage given a leaf's edge neighbours: more closes the gaps between leaves

# src: the scan; tree: the object whose foliage places the cards; bark/foliage: its materials;
# height: the kind's height in the game (placement, felling and blocking lean on it);
# cards, size: how many, and how large against the cluster they stand for;
# sprays: per tile, the sprigs on it, as (object, along the stem 0..1, turn in degrees, scale),
# or a string: a whole small plant of the scan, seen from the side; stem: metres (0: none);
# droop: how far a card's far end hangs; lay: 0 cards face outward .. 1 they lie flat.
def twig(names, n, seed, stem, spread=(35, 65), scale=(0.85, 1.1)):
    """Sprigs in turn left and right along a stem, one at its tip."""
    r = random.Random(seed)
    out = [(names[seed % len(names)], 1.0, r.uniform(-10, 10), scale[1])]
    for i in range(n):
        t = 0.12 + 0.8 * i / max(1, n - 1) if n > 1 else 0.5
        side = 1 if i % 2 else -1
        out.append((names[(seed + i + 1) % len(names)], t, side * r.uniform(*spread) * (1.15 - 0.4 * t), r.uniform(*scale)))
    return dict(stem=stem, sprigs=out)


_SMALL = ["tree_small_02_leaves_a_LOD0", "tree_small_02_leaves_b_LOD0", "tree_small_02_leaves_c_LOD0"]
_ISLE = ["island_tree_01_leaves_c_LOD0", "island_tree_01_leaves_b_LOD0", "island_tree_01_leaves_a_LOD0"]
_JAC = ["jacaranda_tree_leaves_a_LOD0", "jacaranda_tree_leaves_b_LOD0", "jacaranda_tree_leaves_d_LOD0", "jacaranda_tree_leaves_e_LOD0"]
_TIP = "fir_sapling_medium_twigs_tips_c_LOD0"


def bough(seed, n=14, stem=2.7):
    """A fir's whole bough: side twigs in pairs, long at the foot and short at the tip, gaps between."""
    r = random.Random(seed)
    out = [(_TIP, t, r.uniform(-5, 5), 1.0) for t in (0.3, 0.55, 0.8, 1.0)]      # the bough's own needles
    for i in range(n):
        t = 0.16 + 0.76 * i / (n - 1)
        out.append((_TIP, t, (1 if i % 2 else -1) * r.uniform(48, 62), (1.9 - 1.1 * t) * r.uniform(0.85, 1.15)))
    return dict(stem=stem, sprigs=out)


# The three smallest plants of the lucida set are single leafy branches: a spray each, from three sides.
_LUCIDA = [dict(stem=0.0, side=True, sprigs=[("searsia_lucida_%s_LOD0" % "efg"[i % 3], 0.0, 40 + 120 * (i // 3), 1.0)]) for i in range(9)]

KINDS = {
    "TREE_BROAD": dict(src="island_tree_01", tree="island_tree_01_LOD0", bark=["island_tree_01"],
                       foliage=["island_tree_01_leaves", "island_tree_01_branches"], height=8.0, trunk_tris=1600,
                       cards=440, size=2.2, droop=0.15, lay=0.5,
                       sprays=[twig(_ISLE, 5 + i % 2, i, 0.2, spread=(30, 75), scale=(1.1, 1.45)) for i in range(9)]),
    "TREE_PINE": dict(src="fir_sapling_medium", tree="fir_sapling_medium_a_LOD0", bark=["fir_sapling_medium_branches"],
                      foliage=["fir_sapling_medium_twigs"], height=10.5, trunk_tris=420, limbs=0.02, squeeze=0.78, girth=(0.10, 0.13), needles=True,
                      cards=0, grow=0.7, droop=0.0, lay=0.0, needle_objs=["fir_sapling_medium_needles_" + c for c in "abcd"],
                      sprays=[bough(i) for i in range(9)]),
    "TREE_TALL": dict(src="tree_small_02", tree="tree_small_02_LOD0", bark=["tree_small_02_trunk"],
                      foliage=["tree_small_02_leaves", "tree_small_02_branches"], height=10.6, trunk_tris=1400,
                      cards=440, size=2.2, droop=0.1, lay=0.5,
                      sprays=[twig(_SMALL, 3 + i % 2, i, 0.2, spread=(35, 75), scale=(0.95, 1.2)) for i in range(9)]),
    "TREE_BIRCH": dict(src="jacaranda_tree", tree="jacaranda_tree_LOD0", bark=["jacaranda_tree_trunk"],
                       foliage=["jacaranda_tree_leaves", "jacaranda_tree_branches"], height=9.0, trunk_tris=1800,
                       cards=340, size=2.0, droop=0.2, lay=0.55,
                       sprays=[dict(stem=0.0, sprigs=[(_JAC[2 + (i + k) % 2], 0.0, a, 1.0 - 0.12 * k) for k, a in enumerate(((0, 48, -44), (8, -46), (-6, 40, -62))[i % 3])]) for i in range(9)]),
    # Shrubs: no trunk to keep, all their wood is in the sprays.
    "BUSH": dict(src="searsia_burchellii", tree="searsia_burchellii_large_LOD0", bark=[], sprig_src="island_tree_01",
                 foliage=["searsia_burchellii_leaves", "searsia_burchellii", "searsia_burchellii_twigs"], height=1.75, trunk_tris=0,
                 cards=110, size=2.3, droop=-0.35, lay=0.4, small=0.2,
                 sprays=[twig(_ISLE, 2 + i % 2, i, 0.12, spread=(35, 70), scale=(1.0, 1.3)) for i in range(9)]),
    "BUSH_FLOWER": dict(src="searsia_lucida", tree="searsia_lucida_b_LOD0", bark=[],
                        foliage=["searsia_lucida", "searsia_lucida_leaves", "searsia_lucida_twigs"], height=1.95, trunk_tris=0,
                        cards=34, size=2.0, droop=-0.45, lay=0.35, small=0.22, sprays=_LUCIDA),
}


# ---------------------------------------------------------------- sprays
def stem_mesh(length, mat):
    """A thin tapering stem along +Y, in the sprigs' own twig colour."""
    me = bpy.data.meshes.new("stem")
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    rings = []
    for k in range(6):
        t = k / 5.0
        r = 0.008 * (1.0 - 0.75 * t)
        rings.append([bm.verts.new((math.cos(a) * r + math.sin(t * 5.0) * 0.012, t * length, math.sin(a) * r)) for a in (0.0, 2.1, 4.2)])
    for a, b in zip(rings, rings[1:]):
        for i in range(3):
            f = bm.faces.new((a[i], a[(i + 1) % 3], b[(i + 1) % 3], b[i]))
            for lp in f.loops:
                lp[uv].uv = (0.5, 0.5)
    bm.to_mesh(me)
    bm.free()
    m = bpy.data.materials.new("stem")
    N, L = m.node_tree.nodes, m.node_tree.links
    for n in list(N):
        N.remove(n)
    out = N.new("ShaderNodeOutputMaterial")
    em = N.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = (0.16, 0.12, 0.08, 1.0)
    # In the normal pass a stem is as good as flat.
    at = N.new("ShaderNodeAttribute"); at.attribute_type = "VIEW_LAYER"; at.attribute_name = "sf_mode"
    mx = N.new("ShaderNodeMix"); mx.data_type = "RGBA"
    L.new(at.outputs["Fac"], mx.inputs[0])
    mx.inputs[6].default_value = (0.10, 0.075, 0.05, 1.0)
    mx.inputs[7].default_value = (0.5, 0.5, 1.0, 1.0)
    L.new(mx.outputs[2], em.inputs["Color"])
    L.new(em.outputs["Emission"], out.inputs["Surface"])
    me.materials.append(m)
    return me


def leaf_contrast(mat):
    """Leaf against leaf: deeper shade under a neighbour, and each leaf its own tone. The game sees a
    spray at a third of its size, where leaves of one colour run together into a single flat shape."""
    N, L = mat.node_tree.nodes, mat.node_tree.links
    shade = next(n for n in N if n.type == "MAP_RANGE" and any(l.to_node.type == "VECT_MATH" for l in n.outputs["Result"].links))
    shade.inputs["To Min"].default_value = 0.25
    lit = shade.outputs["Result"].links[0].to_node
    geo = N.new("ShaderNodeNewGeometry")
    tone = N.new("ShaderNodeMapRange")
    tone.inputs["To Min"].default_value, tone.inputs["To Max"].default_value = 0.6, 1.4
    L.new(geo.outputs["Random Per Island"], tone.inputs["Value"])
    mul = N.new("ShaderNodeMath"); mul.operation = "MULTIPLY"
    L.new(shade.outputs["Result"], mul.inputs[0]); L.new(tone.outputs["Result"], mul.inputs[1])
    L.new(mul.outputs["Value"], lit.inputs["Scale"])


def needled(name, needles, rng, step=0.03):
    """A bare fir twig with the scan's needle tufts set along it (the scan instances them, so the
    twig object itself has none). Each tube face's long edge is the way the twig runs there."""
    me = bpy.data.objects[name].data
    n = len(me.vertices)
    co = np.empty(n * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    spots = []
    for e in me.edges:
        a, b = co[e.vertices[0]], co[e.vertices[1]]
        L = np.linalg.norm(b - a)
        if L < 0.02:
            continue
        if (b - a) @ ((a + b) / 2) < 0:     # grows away from the bough's foot, the origin
            a, b = b, a
        for k in range(int(L / step) + 1):
            q = a + (b - a) * min(1.0, (k + rng.random()) * step / L)
            spots.append((q, (b - a) / L))
    # A tube has several long edges side by side: one tuft per place.
    spots = [spots[i] for i in rng.permutation(len(spots))]
    kept, cells = [], set()
    for q, d in spots:
        key = tuple((q / (step * 0.8)).astype(int))
        if key not in cells and np.linalg.norm(q) > 0.12:
            cells.add(key); kept.append((q, d))
    out = []
    for q, d in kept:
        y = Vector(d)
        x = Vector((0, 0, 1)).cross(y)
        if x.length < 1e-3:
            x = Vector((1, 0, 0))
        x.normalize()
        flat = Matrix((x, y, x.cross(y))).transposed()     # tuft lies with its fan level
        for side in (90, -90):              # both sides of the twig
            m = (Matrix.Translation(Vector(q)) @ flat.to_4x4() @ Matrix.Rotation(rng.normal(0, 0.4), 4, "Y") @
                 Matrix.Rotation(math.radians(side), 4, "Y") @ Matrix.Scale(1.6, 4))
            out.append((needles[int(rng.integers(len(needles)))], m))
    return out


def calm(rgb, alpha, keep=0.4, reach=20):
    """Pull each leaf's tone toward the mean of the leaves round it (`keep` of the difference stays).
    Drawn, a leaf is 1-3 pixels: at full contrast every one is a speck that flickers in the wind."""
    def box(q):
        for ax in (0, 1):
            pad = [(0, 0)] * q.ndim
            pad[ax] = (reach + 1, reach)
            c = np.cumsum(np.pad(q, pad, mode="edge"), axis=ax, dtype=np.float64)
            n = q.shape[ax]
            q = (np.take(c, np.arange(2 * reach + 1, n + 2 * reach + 1), ax) - np.take(c, np.arange(0, n), ax)) / (2 * reach + 1)
        return q
    w = (alpha > 0.45).astype(np.float64)[..., None]
    mean = box(rgb * w) / np.maximum(box(w), 1e-4)
    return np.clip(np.where(alpha[..., None] > 0.02, mean + (rgb - mean) * keep, rgb), 0, 1)


def render_sheet(cfg, out_col, out_nrm):
    """The nine sprays, each framed on its own square with the stem's foot at the bottom middle."""
    scn = bpy.data.scenes.new("sprays")
    bpy.context.window.scene = scn
    vl = scn.view_layers[0]
    scn.render.engine = "CYCLES"
    scn.cycles.device = "CPU"
    scn.cycles.samples = 48
    scn.cycles.use_denoising = False
    scn.cycles.max_bounces = 0
    scn.cycles.transparent_max_bounces = 64
    scn.render.film_transparent = True
    scn.render.image_settings.file_format = "PNG"
    scn.render.image_settings.color_mode = "RGBA"
    scn.render.image_settings.color_depth = "8"
    scn.world = bpy.data.worlds.new("w")
    tile = SHEET // TILES
    scn.render.resolution_x = scn.render.resolution_y = tile
    scn.render.resolution_percentage = 100
    cam_data = bpy.data.cameras.new("c"); cam_data.type = "ORTHO"
    cam = bpy.data.objects.new("c", cam_data)
    scn.collection.objects.link(cam)
    scn.camera = cam
    vl["sf_centre"] = [0.0, 0.0, 0.0]
    vl["sf_radius"] = 1e4     # foliage_material's sphere: everything

    # Every material the sprigs use, once.
    done = set()
    for spray in cfg["sprays"]:
        for name, _, _, _ in spray["sprigs"]:
            for m in bpy.data.objects[name].data.materials:
                if m is not None and m.name not in done:
                    done.add(m.name)
                    O.foliage_material(m, "UVMap")
                    leaf_contrast(m)
    rng = np.random.default_rng(5)
    dressed = {}

    col = np.zeros((SHEET, SHEET, 4), dtype=np.float32)
    nrm = np.zeros((SHEET, SHEET, 3), dtype=np.float32); nrm[...] = (0.5, 0.5, 1.0)
    tmp = os.path.join(bpy.app.tempdir or "/tmp", "sf_spray.png")
    # A plant used as a spray stands along +Z, seen from its side: its own way up is the card's.
    upright = Matrix.Rotation(math.radians(-90), 4, "X")
    tiles = []
    for i, spray in enumerate(cfg["sprays"]):
        objs = []
        if spray["stem"] > 0.0:
            o = bpy.data.objects.new("stem", stem_mesh(spray["stem"], None))
            scn.collection.objects.link(o)
            objs.append(o)
        for j, (name, t, turn, scale) in enumerate(spray["sprigs"]):
            o = bpy.data.objects.new("sprig", bpy.data.objects[name].data)
            # Two sprigs in one place lie over each other, not through.
            o.matrix_world = (Matrix.Translation((0.0, t * spray["stem"], 0.012 * j)) @
                              (upright if spray.get("side") else Matrix()) @
                              Matrix.Rotation(math.radians(turn), 4, "Z") @ Matrix.Scale(scale, 4))
            scn.collection.objects.link(o)
            objs.append(o)
            if cfg.get("needle_objs"):
                if name not in dressed:
                    dressed[name] = needled(name, cfg["needle_objs"], rng)
                base = o.matrix_world.copy()
                for nn, m in dressed[name]:
                    k = bpy.data.objects.new("needle", bpy.data.objects[nn].data)
                    k.matrix_world = base @ m
                    scn.collection.objects.link(k)
                    objs.append(k)
        vl.update()
        pts = []
        for o in objs:
            me = o.data
            co = np.empty(len(me.vertices) * 3); me.vertices.foreach_get("co", co)
            mw = np.array(o.matrix_world)
            pts.append(co.reshape(-1, 3) @ mw[:3, :3].T + mw[:3, 3])
        pts = np.concatenate(pts)
        lo, hi = pts.min(0), pts.max(0)
        # Square, stem's foot at the bottom, a texel or two of air round it.
        side = max(hi[1] - lo[1], hi[0] - lo[0]) * 1.03
        cx, cy = (lo[0] + hi[0]) / 2, lo[1] + side * 0.485
        cam.location = (cx, cy, 10.0)
        cam_data.ortho_scale = side
        x0, y0 = (i % TILES) * tile, (i // TILES) * tile
        for mode in (0, 1):
            vl["sf_mode"] = float(mode)
            scn.view_settings.view_transform = "Standard" if mode == 0 else "Raw"
            scn.render.filepath = tmp
            bpy.ops.render.render(write_still=True, scene=scn.name)
            img = O.read_render(tmp)
            if mode == 0:
                col[y0:y0 + tile, x0:x0 + tile] = img
            else:
                nrm[y0:y0 + tile, x0:x0 + tile] = img[..., :3]
        a = col[y0:y0 + tile, x0:x0 + tile, 3]
        # The card is cut to its spray: an empty margin is still fill the GPU pays for.
        ys, xs = np.nonzero(a > 0.2)
        bx0, bx1, by0, by1 = max(xs.min() - 2, 1), min(xs.max() + 3, tile - 1), max(ys.min() - 2, 1), min(ys.max() + 3, tile - 1)
        tiles.append(dict(uv=[(x0 + bx0) / SHEET, (y0 + by0) / SHEET, (x0 + bx1) / SHEET, (y0 + by1) / SHEET],
                          size=((bx1 - bx0) / tile, (by1 - by0) / tile), cover=float((a[by0:by1, bx0:bx1] > 0.45).mean())))
        for o in objs:
            bpy.data.objects.remove(o)
    alpha = col[..., 3]
    rgb = O.dilate(calm(col[..., :3], alpha), alpha, passes=12)
    n = O.dilate(nrm, alpha, passes=12)
    n[n.sum(-1) < 0.05] = (0.5, 0.5, 1.0)
    grown = alpha.copy()
    for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        grown = np.maximum(grown, np.roll(np.roll(alpha, dy, 0), dx, 1) * cfg.get("grow", GROW))
    O.write_png(out_col, (np.clip(np.concatenate([rgb, grown[..., None]], 2), 0, 1) * 255 + 0.5).astype(np.uint8)[::-1])
    O.write_png(out_nrm, (np.clip(n, 0, 1) * 255 + 0.5).astype(np.uint8)[::-1])
    return tiles


# ---------------------------------------------------------------- the crown
def sky_open(points, foliage, cell=0.3, reach=4.0, density=1.0):
    """For each point, how open the sky is above it through the foliage: 1 none in the way .. 0."""
    lo = foliage.min(0) - cell
    dims = np.ceil((foliage.max(0) + cell - lo) / cell).astype(int) + 1
    idx = ((foliage - lo) / cell).astype(int)
    grid = np.zeros(dims, dtype=np.float32)
    np.add.at(grid, (idx[:, 0], idx[:, 1], idx[:, 2]), 1.0)
    grid /= np.percentile(grid[grid > 0], 80)      # a full cell of this tree's own foliage
    grid = np.minimum(grid, 1.0)
    dirs = [(0, 0, 1)]
    for el, n in ((55, 6), (25, 8), (-15, 6)):
        for k in range(n):
            a = 2 * math.pi * (k + 0.5 * (el == 25)) / n
            e = math.radians(el)
            dirs.append((math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), math.sin(e)))
    total, weight = np.zeros(len(points)), 0.0
    steps = np.arange(cell * 1.2, reach, cell)
    for d in dirs:
        w = 0.35 + 0.65 * max(d[2], 0.0) if d[2] > 0 else 0.2
        depth = np.zeros(len(points))
        for s in steps:
            q = ((points + np.array(d) * s - lo) / cell).astype(int)
            ok = np.all((q >= 0) & (q < dims), axis=1)
            depth[ok] += grid[q[ok, 0], q[ok, 1], q[ok, 2]] * cell
        total += w * np.exp(-depth * density)
        weight += w
    return total / weight


def bough_cards(pts, limbs, tiles, seed):
    """A fir's cards: three boughs on each limb of the scan, foot at the stem, rolled about the limb;
    a few short ones stand round the leader."""
    rng = np.random.default_rng(seed)
    up = np.array([0.0, 0.0, 1.0])
    cards = []

    def add(foot, d, length, roll):
        d = d / np.linalg.norm(d)
        u = np.cross(d, up); u /= np.linalg.norm(u)
        n = np.cross(u, d)
        u, n = u * math.cos(roll) + n * math.sin(roll), n * math.cos(roll) - u * math.sin(roll)
        tl = tiles[int(rng.integers(len(tiles)))]
        t = tl["uv"]
        hv = length / 2
        uv = list(t) if rng.random() < 0.5 else [t[2], t[1], t[0], t[3]]
        cards.append(dict(c=foot + d * hv, u=u, v=d, n=n, half=[hv * tl["size"][0] / tl["size"][1], hv], uv=uv, cover=tl["cover"]))

    top = pts[:, 2].max()
    for line, _, _ in limbs:
        a, b = np.array(line[0]), np.array(line[-1])
        d = b - a
        length = max(np.linalg.norm(d) * 1.3, 0.7)
        for roll, turn, k in ((0.0, 0.0, 1.0), (0.6, 0.22, 0.85), (-0.6, -0.22, 0.85)):
            c, s = math.cos(turn), math.sin(turn)
            e = np.array([d[0] * c - d[1] * s, d[0] * s + d[1] * c, d[2]]) / np.linalg.norm(d) + rng.normal(0, 0.05, 3)
            add(a, e, length * k, roll + rng.normal(0, 0.12))
    tip = pts[pts[:, 2] > top - 0.4].mean(0)
    for k in range(14):
        a = 2.4 * k
        z = 0.12 * k
        add(np.array([tip[0], tip[1], top - 0.9 - z]), np.array([math.cos(a), math.sin(a), 1.5 - 0.09 * k]), 0.75 + 0.03 * k, 0.0)
    return shaded(cards, pts)


def place_cards(cfg, pts, bark, tiles, seed):
    rng = np.random.default_rng(seed)
    lab, C = O.kmeans(pts, cfg["cards"], iters=10, seed=seed)
    axis = pts[:, :2].mean(0)
    sample = bark[rng.choice(len(bark), min(len(bark), 4000), replace=False)] if len(bark) else None
    crown_c = (pts.min(0) + pts.max(0)) / 2
    up = np.array([0.0, 0.0, 1.0])
    cards = []
    counts = np.bincount(lab, minlength=len(C))
    for j in range(len(C)):
        if counts[j] < max(6, 0.12 * counts.mean()):
            continue                    # a stray leaf or two is not worth a card
        p = pts[lab == j]
        c = p.mean(0)
        # Which way the twig grows: away from the limb nearest it, and from the stem.
        out = np.array([c[0] - axis[0], c[1] - axis[1], 0.0])
        out /= max(np.linalg.norm(out), 1e-3)
        away = out.copy()
        if sample is not None:
            near = sample[np.argmin(((sample - c) ** 2).sum(1))]
            v = c - near
            if np.linalg.norm(v) > 0.05:
                away = v / np.linalg.norm(v)
        d = 0.6 * out + 0.7 * away + rng.normal(0, 0.25, 3)
        d[2] = np.clip(d[2], -0.6, 0.45) - cfg["droop"]       # (a shrub's twigs rise: its droop is negative)
        d /= np.linalg.norm(d)
        # Its face: up, outward, and some play so no two catch the light alike.
        n = up * (0.35 + cfg["lay"]) + out * (1.0 - cfg["lay"]) + rng.normal(0, 0.28, 3)
        n -= d * (n @ d)
        n /= np.linalg.norm(n)
        u = np.cross(d, n)
        rel = p - c
        a, b = rel @ u, rel @ d
        half = float(np.clip(cfg["size"] * 1.75 * math.sqrt((a.var() + b.var()) / 2), cfg.get("small", 0.35), 1.3))
        tl = tiles[int(rng.integers(len(tiles)))]
        t = tl["uv"]
        hu, hv = half * tl["size"][0], half * tl["size"][1]
        uv = [t[0], t[1], t[2], t[3]] if rng.random() < 0.5 else [t[2], t[1], t[0], t[3]]
        cards.append(dict(c=c, u=u, v=d, n=n, half=[hu, hv], uv=uv, cover=tl["cover"]))
    return shaded(cards, pts)


def shaded(cards, pts):
    """Occlusion, corner by corner, stretched over what this crown holds."""
    corners = np.array([c["c"] + c["u"] * c["half"][0] * s + c["v"] * c["half"][1] * t
                        for c in cards for s, t in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
    o = sky_open(corners, pts)
    lo, hi = np.percentile(o, 4), np.percentile(o, 90)
    o = np.clip((o - lo) / max(hi - lo, 1e-3), 0, 1).reshape(-1, 4)
    for c, ao in zip(cards, o):
        c["ao"] = [round(0.25 + 0.75 * float(x), 3) for x in ao]
    return cards


def bake(kind, cfg, out_dir):
    t0 = time.time()
    path = os.path.join(O.SRC, cfg["src"], cfg["src"] + "_1k.blend")
    if not os.path.exists(path):
        raise SystemExit(f"{path} missing: run python3 Tools/fetch_assets.py {cfg['src']}")
    bpy.ops.wm.open_mainfile(filepath=path)
    obj = bpy.data.objects[cfg["tree"]]
    # A row of trees in one file: this one's own place is taken off by the origin below.
    co, ls, lt, mi, lv, luv = O.mesh_arrays(obj)
    names = [m.name if m else "" for m in obj.data.materials]
    is_bark = np.isin(mi, [i for i, n in enumerate(names) if n in cfg["bark"]])
    is_fol = np.isin(mi, [i for i, n in enumerate(names) if n in cfg["foliage"]])
    cen = O.face_centroids(co, ls, lt, lv)
    face_of_loop = np.repeat(np.arange(len(ls)), lt)
    z = co[lv[(is_bark | is_fol)[face_of_loop]], 2]
    zmin, zmax = z.min(), z.max()
    if is_bark.any():
        zmin = max(zmin, cen[is_bark][:, 2].min())
    scale = cfg["height"] / (zmax - zmin)
    b = cen[is_bark]
    b = b if len(b) else cen[is_fol]          # a shrub: its lowest twigs
    foot = b[b[:, 2] < zmin + 0.03 * (zmax - zmin) + 0.05]
    origin = np.array([foot[:, 0].mean(), foot[:, 1].mean(), zmin])
    if cfg.get("squeeze"):                    # a slimmer tree than the scan
        co[:, :2] = origin[:2] + (co[:, :2] - origin[:2]) * cfg["squeeze"]
        cen = O.face_centroids(co, ls, lt, lv)
    rng = np.random.default_rng(3)
    fol = cen[is_fol]
    pts = (fol[rng.choice(len(fol), min(len(fol), 150000), replace=False)] - origin) * scale
    bark_pts = (cen[is_bark] - origin) * scale
    print(f"{kind}: {is_bark.sum()} bark, {is_fol.sum()} foliage faces, scan {zmax - zmin:.2f} m, x{scale:.2f} ({time.time() - t0:.0f} s)")

    limbs = []
    trunk = trunk_mesh(cfg, co, ls, lt, lv, luv, np.nonzero(is_bark)[0], origin, scale, limbs) if is_bark.any() else None
    bark_tex = None
    for m in obj.data.materials:
        if m and m.name in cfg["bark"]:
            for n in m.node_tree.nodes:
                if n.type == "TEX_IMAGE" and n.image and "diff" in n.image.name and cfg.get("bark_tex", "") in n.image.name and bark_tex is None:
                    bark_tex = bpy.path.abspath(n.image.filepath, library=n.image.library)
    if bark_tex:
        shutil.copyfile(bark_tex, os.path.join(out_dir, f"scan_{kind}_bark{os.path.splitext(bark_tex)[1]}"))

    if cfg.get("sprig_src"):
        want = {n for s in cfg["sprays"] for n, _, _, _ in s["sprigs"]}
        with bpy.data.libraries.load(os.path.join(O.SRC, cfg["sprig_src"], cfg["sprig_src"] + "_1k.blend")) as (_, to):
            to.objects = sorted(want)
    tiles = render_sheet(cfg, os.path.join(out_dir, f"scan_{kind}_col.png"), os.path.join(out_dir, f"scan_{kind}_nrm.png"))
    cards = (bough_cards(pts, [([(q - origin) * scale for q in line], r, uv) for line, r, uv in limbs], tiles, 11) if limbs else
             place_cards(cfg, pts, bark_pts, tiles, 11))
    g = lambda q: [round(float(q[0]), 4), round(float(q[2]), 4), round(float(q[1]), 4)]
    out = [dict(c=g(c["c"]), u=g(c["u"]), v=g(c["v"]), n=g(c["n"]), half=[round(h, 4) for h in c["half"]],
                uv=[round(x, 5) for x in c["uv"]], ao=c["ao"]) for c in cards]
    with open(os.path.join(out_dir, f"{kind}.json"), "w") as fh:
        json.dump(dict(kind=kind, source=cfg["src"], height=cfg["height"], needles=cfg.get("needles", False),
                       cards=out, trunk=trunk), fh)
    area = sum(4 * c["half"][0] * c["half"][1] for c in cards)
    cover = sum(4 * c["half"][0] * c["half"][1] * c["cover"] for c in cards) / area
    print(f"{kind}: {len(cards)} cards, mean half {np.mean([c['half'] for c in cards]):.2f} m, area {area:.0f} m2, "
          f"covered {cover:.0%} = {area * cover:.0f} m2, trunk {len(trunk['tris']) if trunk else 0} tris, {time.time() - t0:.0f} s")


def take_limbs(bm, uvl, least):
    """Takes every part but the largest (the stem) out of bm. Those with more than `least` m2 of bark
    come back as (points along the limb, radius, a uv): decimated with the stem they fold into wedges."""
    parts, seen = [], set()
    for f in bm.faces:
        if f in seen:
            continue
        part, todo = [], [f]
        seen.add(f)
        while todo:
            g = todo.pop()
            part.append(g)
            for e in g.edges:
                for h in e.link_faces:
                    if h not in seen:
                        seen.add(h); todo.append(h)
        parts.append(part)
    parts.sort(key=lambda p: -sum(f.calc_area() for f in p))
    stem = np.array([v.co for f in parts[0] for v in f.verts])
    limbs = []
    for part in parts[1:]:
        area = sum(f.calc_area() for f in part)
        if area < least:
            continue
        pts = np.array([v.co for f in part for v in f.verts])
        axis = stem[np.abs(stem[:, 2] - pts[:, 2].min()) < 0.4][:, :2].mean(0)
        d = np.linalg.norm(pts[:, :2] - axis, axis=1)
        edges = np.linspace(d.min(), d.max() + 1e-4, 5)
        line = [pts[(d >= a) & (d < b)].mean(0) for a, b in zip(edges, edges[1:]) if ((d >= a) & (d < b)).any()]
        length = sum(np.linalg.norm(b - a) for a, b in zip(line, line[1:]))
        if len(line) > 1 and length > 0.2:
            limbs.append((line, area / (length * 2 * math.pi) * 1.3, tuple(part[0].loops[0][uvl].uv)))
    bmesh.ops.delete(bm, geom=[f for p in parts[1:] for f in p], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    return limbs


def add_limb(bm, uvl, line, radius, uv):
    """A three-sided tapering tube along the points."""
    rings = []
    for k, p in enumerate(line):
        d = Vector(line[min(k + 1, len(line) - 1)] - line[max(k - 1, 0)]).normalized()
        x = d.cross(Vector((0, 0, 1)))
        x = x.normalized() if x.length > 1e-3 else Vector((1, 0, 0))
        y = d.cross(x)
        r = radius * (1.6 - 1.3 * k / (len(line) - 1))
        rings.append([bm.verts.new(Vector(p) + (x * math.cos(a) + y * math.sin(a)) * r) for a in (0.0, 2.094, 4.189)])
    for k, (a, b) in enumerate(zip(rings, rings[1:])):
        for i in range(3):
            f = bm.faces.new((a[i], a[(i + 1) % 3], b[(i + 1) % 3], b[i]))
            for lp, (du, dv) in zip(f.loops, ((0, 0), (0.05, 0), (0.05, 0.1), (0, 0.1))):
                lp[uvl].uv = (uv[0] + du, uv[1] + dv + 0.1 * k)


def thicken(me, foot, height, girth):
    """Gives a sapling's stem the girth of the tree it stands for: `girth[0]` more radius at the foot, gone
    within the lowest boughs (thick all the way up it showed as a black pole through the crown), and a flare
    of `girth[1]` at the ground. The bends and the bark's relief stay."""
    co = np.array([v.co for v in me.vertices])
    h = (co[:, 2] - foot[2]) * height
    levels = np.arange(0.0, h.max(), 0.25)
    ring = [co[np.abs(h - a) < 0.3] for a in levels]
    keep = [i for i, r in enumerate(ring) if len(r) > 5]
    axis = np.array([(ring[i][:, :2].min(0) + ring[i][:, :2].max(0)) / 2 for i in keep])
    have = np.array([np.median(np.linalg.norm(ring[i][:, :2] - a, axis=1)) for i, a in zip(keep, axis)])
    at = levels[keep]
    up = np.clip(h, 0.0, None)
    want = (0.05 * (1 - up / h.max()) + 0.015 + girth[0] * np.exp(-up / 1.4) + girth[1] * np.exp(-up / 0.3)) / height
    c = np.stack([np.interp(h, at, axis[:, k]) for k in (0, 1)], 1)
    grow = np.maximum(want / np.interp(h, at, have), 1.0)
    for v, a, g in zip(me.vertices, c, grow):
        v.co.x, v.co.y = a[0] + (v.co.x - a[0]) * g, a[1] + (v.co.y - a[1]) * g


def trunk_mesh(cfg, co, ls, lt, lv, luv, faces, origin, scale, limbs):
    """The scan's trunk and limbs, decimated, in game space, with the scan's UVs."""
    bm = bmesh.new()
    uvl = bm.loops.layers.uv.new("UVMap")
    vmap = {}
    for f in faces:
        vs = []
        for i in lv[ls[f]:ls[f] + lt[f]]:
            if i not in vmap:
                vmap[i] = bm.verts.new(Vector(co[i]))
            vs.append(vmap[i])
        try:
            face = bm.faces.new(vs)
        except ValueError:
            continue
        for lp, li in zip(face.loops, range(ls[f], ls[f] + lt[f])):
            lp[uvl].uv = luv[li]
    limbs += take_limbs(bm, uvl, cfg["limbs"]) if cfg.get("limbs") else []
    me = bpy.data.meshes.new("trunk")
    bm.to_mesh(me)
    bm.free()
    if cfg.get("girth"):
        thicken(me, origin, scale, cfg["girth"])
    ob = bpy.data.objects.new("trunk", me)
    bpy.context.scene.collection.objects.link(ob)
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    if tris > cfg["trunk_tris"]:
        dec = ob.modifiers.new("dec", "DECIMATE")
        dec.ratio = cfg["trunk_tris"] / tris
        dec.use_collapse_triangulate = True
        me = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    extra = {}
    if limbs:       # after the stem, ring by ring, so the far copy can thin the two apart (scanned_flora.py)
        me.calc_loop_triangles()
        extra = dict(stem=[len(me.vertices), len(me.loop_triangles)], rings=[len(line) for line, _, _ in limbs])
        bm = bmesh.new()
        bm.from_mesh(me)
        uvl = bm.loops.layers.uv.active
        for line, radius, uv in limbs:
            add_limb(bm, uvl, line, radius, uv)
        me = bpy.data.meshes.new("trunk")
        bm.to_mesh(me)
        bm.free()
    me.calc_loop_triangles()
    uvd = me.uv_layers.active.data
    v = [(np.array(x.co) - origin) * scale for x in me.vertices]
    return dict(extra, verts=[[round(float(q[0]), 4), round(float(q[2]), 4), round(float(q[1]), 4)] for q in v],
                tris=[[int(i) for i in t.vertices] for t in me.loop_triangles],
                uvs=[[[round(float(uvd[l].uv[0]), 5), round(float(uvd[l].uv[1]), 5)] for l in t.loops] for t in me.loop_triangles])


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    os.makedirs(argv[0], exist_ok=True)
    for kind in argv[1:] or list(KINDS):
        bake(kind, KINDS[kind], argv[0])


if __name__ == "__main__":
    main()
