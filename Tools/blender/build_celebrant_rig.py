"""build_celebrant_rig.py -- the field celebrants and the vigil-sister, rigged and animated.

    Blender --background --factory-startup --python-expr "import sys; sys.dont_write_bytecode=True" \
        --python Tools/blender/build_celebrant_rig.py -- preview <png> [front|side|back|rts|face|turn] [Clip] [A|B|C|D|SISTER]
    ... -- check [A|B|C|D|SISTER]
    ... -- export <out_dir> [A|B|C|D|SISTER]

Lore (docs/lore/starforge-lore.md, section 4): a long white linen alb girded with a cord whose colour
shows the office (gold for a celebrant, red-brown for a cantor), a veil that lengthens with the office
(to the waist for a celebrant, to the shoulder for a cantor), a hand-lamp; over plain field dress,
with no iron and no weapon. The veil is worn back (the novella: drawn over the face only at the
offices), so her face shows. Nothing on any of them says which wing she serves. build_celebrant.py
makes the still night figure and is left as it is.

One woman a run, like the soldiers' types: four celebrants A-D (faces, ages, skins and builds differ;
the skeleton does not) and a vigil-sister of the kept twin house, dressed as a cantor. Only A's file
carries the clips; the others are mesh on the same skeleton and play A's. A-D also carry `QuenchStole`,
a second skinned mesh: the black stole of the Night of the Quenching, for the game to switch on.

Sources, both CC0 and both fetched by Tools/fetch_assets.py:
  - the faces and hands: Blender Studio's "Body Female - Realistic" (Dan Ulrich; Human Base Meshes
    bundle v1.4.1, Art/Source/blender_studio/): cut out, the face reshaped for each woman (`FACES`),
    decimated, the fingers curled, scaled;
  - the skeleton and the legs' and trunk's motion: KayKit Character Animations' Rig_Medium
    (Kay Lousberg; Art/Source/kaykit/), refitted to a 1.70 m woman as build_soldier_rig.py refits it.
Everything they wear and carry is ours, and so are the kneel, the comfort, the vigil and the drag.

The garment is modelled round the fitted skeleton in its T rest pose with weights worked out ring by
ring, at most two bones a vertex (the import rule must allow two: the soldiers' allows one). Legs are
solved to the source's ankles (her thigh:shin is 1.05:1, KayKit's 1.5:1); both arms are solved (KayKit
holds its arms out round a huge head). `Lamp` is a bone under the hips, keyed in every clip; its child
`LampLight` carries only the horn panes' glowing faces, so the game can scale it to nothing to put her
lamp out (the dark horn stands 1.3 cm behind them). The skirt hangs on four bones of its own
(`skirt_thigh.l/.r`, `skirt_shin.l/.r`, children of the legs), which the clips only scale and lift:
that lays the cloth on the ground round a leg that lies on it instead of through it (`drape`).
27 bones in all.

Space: Blender's, as KayKit stands: x to her left, forward -Y, z up. Written like the soldiers' rigs,
so the Unity side turns her 180 degrees under the prefab's root.
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy
import bmesh
from mathutils import Matrix, Quaternion, Vector
from mathutils.bvhtree import BVHTree

import build_soldier_rig as S
import export_fbx as X

BUNDLE = os.path.join(S.ROOT, 'Art', 'Source', 'blender_studio', 'human-base-meshes-bundle-v1.4.1',
                      'human_base_meshes_bundle.blend')
BODY = 'GEO-body_female_realistic'
FPS = S.FPS
H = 1.70
K = 0.90 / 0.519            # the hips' travel: her hip joint's height over KayKit's

# Bone heads (x: .l is +x).
HEADS = {'root': (0, 0, 0), 'hips': (0, 0, 0.74), 'spine': (0, 0, 1.00), 'chest': (0, 0.01, 1.17), 'head': (0, 0.0, 1.46)}
for _n, _s in (('l', 1), ('r', -1)):
    HEADS['upperleg.' + _n] = (0.09 * _s, 0, 0.90)
    HEADS['lowerleg.' + _n] = (0.09 * _s, 0, 0.48)
    HEADS['foot.' + _n] = (0.09 * _s, 0.02, 0.08)
    HEADS['toes.' + _n] = (0.09 * _s, -0.12, 0.02)
SHOULDER = Vector((0.17, 0.0, 1.38))
UPPER, FORE = 0.27, 0.24
WRIST = SHOULDER.x + UPPER + FORE
# The lamp's bone: the top of its bail, where it hangs at her right hip when both hands are busy.
HOOK = Vector((-0.305, 0.02, 0.935))
LAMP_BODY = 0.135           # from the bail's top down to the middle of the panes
SKIRT = {'skirt_thigh.l': 'upperleg.l', 'skirt_thigh.r': 'upperleg.r', 'skirt_shin.l': 'lowerleg.l', 'skirt_shin.r': 'lowerleg.r'}
# The alb's sixteen vertices round her are not evenly spaced: one each side close by the middle of her front
# and back, so the cloth between her legs is a narrow gusset and each leg has its own skirt (evenly spaced,
# a striding knee came through the wide panel that was shared).
ALB_ANGLES = (0.0, 10.0, 34.0, 60.0, 86.0, 112.0, 140.0, 170.0, 180.0, 190.0, 220.0, 248.0, 274.0, 300.0, 326.0, 350.0)
PLEATS = (0, 0, 1, -1, 1, -1, 1, 0, 0, 0, 1, -1, 1, -1, 1, 0)

# Palette slots (sf_model.MATERIALS). No team slot anywhere: both sides' celebrants look the same.
LINEN, VEIL, GILT, CANVAS = 'linen', 'veil', 'gilt', 'canvas'
LEATHER, DRESS, IRON, PANE, HORN_DARK, EYE, STOLE = 'rust', 'canvas', 'steel', 'glow_warm', 'rust', 'dark', 'dark'

# The head on her shoulders: moved back over the neck, a little larger than life so the face reads from the
# game's camera (1.0 is the scan's own proportion).
HEAD_BACK = 0.030
HEAD_SCALE = 1.05
NECK = Vector((0.0, 0.0, 1.455))
HAND_SCALE = 1.08

# The women. `face`: how the scan's face is reshaped (face_shift: metres, or a share for the scales);
# `build`: the garment's girth at yoke, chest, bust, ribs, waist, belly, hips, skirt (the skeleton and
# the height are everyone's: the game scales each figure itself); `sleeve`: the sleeves' girth.
MEDIUM = (1.0,) * 8
WOMEN = {
    # A: about thirty, the scan's own face.
    'A': dict(file='SF_CELEBRANT_RIG', skin='skin', hair='hair', build=MEDIUM, sleeve=1.0, face={}),
    # B: young and slight: a rounder, smaller face.
    'B': dict(file='SF_CELEBRANT_B_RIG', skin='skin_pale', hair='hair', build=(0.98, 0.95, 0.93, 0.92, 0.90, 0.92, 0.94, 0.96), sleeve=0.95,
              face=dict(wide=-0.035, jaw=-0.09, chin=-0.0025, cheek=0.0035, nose=-0.003, nose_w=-0.12, lips=0.002, eye=0.20, brow=-0.001)),
    # C: past fifty and broad: grey at the brow, a heavier jaw, a longer nose, thinner lips.
    'C': dict(file='SF_CELEBRANT_C_RIG', skin='skin', hair='hair_grey', build=(1.04, 1.08, 1.10, 1.14, 1.20, 1.18, 1.10, 1.06), sleeve=1.10,
              face=dict(wide=0.05, jaw=0.11, jowl=0.006, cheek=-0.002, nose=0.0035, nose_drop=0.003, nose_w=0.14, lips=-0.0025, brow=0.002,
                        brow_low=0.002, eye=-0.18, chin=0.002)),
    # D: dark, full in the face: a broad nose, full lips, high cheeks.
    'D': dict(file='SF_CELEBRANT_D_RIG', skin='skin_dark', hair='hair', build=(1.01, 1.03, 1.06, 1.05, 1.06, 1.06, 1.05, 1.03), sleeve=1.03,
              face=dict(wide=0.025, nose_w=0.26, nose=-0.002, bridge=-0.002, lips=0.004, cheek=0.003, forehead=0.002)),
    # The vigil-sister, a cantor of the kept twin house: a long, spare face.
    'SISTER': dict(file='SF_SISTER_RIG', skin='skin_pale', hair='hair', build=(0.99, 0.98, 0.97, 0.97, 0.97, 0.97, 0.98, 0.99), sleeve=0.98,
                   face=dict(long=0.07, wide=-0.04, jaw=-0.03, nose=0.004, bridge=0.002, brow=0.001, cheek=-0.003, lips=-0.001, chin=0.003),
                   cord='rust', veil_to=1.33, kit=False, stole=False),
}
W = {}                      # the woman being built (set_woman)
SKIN = HAIR = CORD = None


def smooth(t):
    return S.smooth(t)


# ------------------------------------------------------------ the skeleton
def fit(arm):
    """KayKit's bones moved to her proportions, directions and rolls untouched; the lamp's two bones added."""
    bpy.context.view_layer.objects.active = arm
    arm.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm.data.edit_bones
    dirs = {b.name: (b.tail - b.head).normalized() for b in eb}
    lens = {b.name: (b.tail - b.head).length for b in eb}
    for b in eb:
        b.use_connect = False
    for name, p in HEADS.items():
        eb[name].head = Vector(p)
        eb[name].tail = eb[name].head + dirs[name] * lens[name] * K
    for n, s in (('l', 1), ('r', -1)):
        at = Vector((SHOULDER.x * s, SHOULDER.y, SHOULDER.z))
        for bone, length in (('upperarm.', UPPER), ('lowerarm.', FORE * 0.75), ('wrist.', FORE * 0.25), ('hand.', 0.07)):
            b = eb[bone + n]
            b.head = at
            b.tail = at + dirs[bone + n] * length
            at = b.tail.copy()
    for b in [b for b in eb if b.name.startswith('handslot')]:
        eb.remove(b)
    lamp = eb.new('Lamp')
    lamp.head = HOOK
    lamp.tail = HOOK + Vector((0.0, 0.0, -0.12))
    lamp.parent = eb['hips']
    light = eb.new('LampLight')
    light.head = HOOK + Vector((0.0, 0.0, -LAMP_BODY))
    light.tail = light.head + Vector((0.0, 0.0, -0.05))
    light.parent = lamp
    # The skirt hangs from four bones of its own, each a child of a thigh or a shin and never turned or
    # moved: only scaled, to lay the cloth flat when a leg lies on the ground (`drape`).
    for name, parent in SKIRT.items():
        b = eb.new(name)
        b.head = eb[parent].head.copy()
        b.tail = b.head + Vector((0.0, 0.0, -0.2))
        b.align_roll(Vector((0.0, -1.0, 0.0)))       # the bone's Z looks to her front, its X across her
        b.parent = eb[parent]
    bpy.ops.object.mode_set(mode='OBJECT')


# ------------------------------------------------------------ the mesh
class Mesh:
    """Vertices with their bones' weights, faces with their palette slot and the part they belong to."""

    def __init__(self):
        self.v, self.w, self.f = [], [], []
        self.angle = {}           # part -> edges sharper than this many degrees stay hard (0: all flat)

    def part(self, name, angle):
        self.angle[name] = angle
        self.now = name

    def vert(self, p, w):
        self.v.append(Vector(p))
        self.w.append(dict(w))
        return len(self.v) - 1

    def face(self, idx, mat):
        self.f.append((tuple(idx), mat, self.now))

    def skin(self, rows, mat):
        """Faces between each row of vertices and the next. Rows are (indices, closed)."""
        for (a, wa), (b, wb) in zip(rows, rows[1:]):
            if wa != wb:
                a = a + [a[0]] if wa else a
                b = b + [b[0]] if wb else b
                wa = False
            n = len(a)
            for i in range(n if wa else n - 1):
                j = (i + 1) % n
                self.face((a[i], b[i], b[j], a[j]), mat)

    def fan(self, row, centre, mat):
        idx, closed = row
        n = len(idx)
        for i in range(n if closed else n - 1):
            self.face((centre, idx[i], idx[(i + 1) % n]), mat)

    def face_normal(self, k):
        idx = self.f[k][0]
        c = sum((self.v[i] for i in idx), Vector()) / len(idx)
        n = Vector()
        for i in range(len(idx)):
            a, b = self.v[idx[i]] - c, self.v[idx[(i + 1) % len(idx)]] - c
            n += a.cross(b)
        return c, n

    def orient(self, first, away_from, inward=False):
        """Wind every face from `first` on to look away from `away_from(centre)` (or toward it)."""
        for k in range(first, len(self.f)):
            c, n = self.face_normal(k)
            if (n.dot(c - away_from(c)) < 0.0) != inward:
                idx, mat, part = self.f[k]
                self.f[k] = (idx[::-1], mat, part)

    def box(self, lo, hi, mat, w, xf=None):
        (x0, y0, z0), (x1, y1, z1) = lo, hi
        pts = ((x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0), (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1))
        c = [self.vert(xf @ Vector(p) if xf else p, w) for p in pts]
        first = len(self.f)
        for q in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
            self.face(tuple(c[i] for i in q), mat)
        mid = sum((self.v[i] for i in c), Vector()) / 8.0
        self.orient(first, lambda _: mid)
        return c

    def add_bm(self, bm, mat, w, xf=Matrix()):
        idx = {v: self.vert(xf @ v.co, w) for v in bm.verts}
        for f in bm.faces:
            self.face(tuple(idx[v] for v in f.verts), mat)

    def mirror(self, v0, f0):
        """Everything from vertex `v0` and face `f0` on again on her other side, .l for .r."""
        swap = lambda b: b[:-2] + ('.r' if b.endswith('.l') else '.l') if b[-2:] in ('.l', '.r') else b
        n = len(self.v)
        for i in range(v0, n):
            p = self.v[i]
            self.vert((-p.x, p.y, p.z), {swap(b): val for b, val in self.w[i].items()})
        for k in range(f0, len(self.f)):
            idx, mat, part = self.f[k]
            self.f.append((tuple(i - v0 + n for i in idx[::-1]), mat, part))


def ring(M, z, rx, ry, cy, wf, seg=16, a0=0.0, a1=360.0, fold=None, angles=None):
    """A row of vertices round her at height `z` (a number, or a function of the angle): an arc of the
    ellipse (rx, ry) about (0, cy) from angle a0 to a1, 0 at her front, 90 at her left; or a closed ring
    at `angles`."""
    closed = (a1 - a0) >= 359.9
    row = []
    for i in range(len(angles) if angles else seg if closed else seg + 1):
        a = math.radians(angles[i] if angles else a0 + (a1 - a0) * i / seg)
        k = 1.0 + (fold(i, a) if fold else 0.0)
        x, y = rx * k * math.sin(a), cy - ry * k * math.cos(a)
        zz = z(a) if callable(z) else z
        row.append(M.vert((x, y, zz), wf(x, y, zz) if callable(wf) else wf))
    return row, closed


def axis_z(cy=0.0):
    return lambda c: Vector((0.0, cy, c.z))


def left_of(x):
    """How much a point of the skirt belongs to her left leg: all of it beyond 3 cm from the middle."""
    return smooth((x + 0.03) / 0.06)


def legs(bone):
    def w(x, y, z):
        l = left_of(x)
        d = {}
        if l > 0.02:
            d[bone + '.l'] = l
        if l < 0.98:
            d[bone + '.r'] = 1.0 - l
        return d
    return w


CHEST = {'chest': 1.0}
HIPS = {'hips': 1.0}


def lap(x, y, z):
    """The ring just under her hip joints: it goes most of the way with each thigh, or a raised thigh comes
    through her lap; between her legs it stays with the hips."""
    l = left_of(x)
    if 0.02 < l < 0.98:
        return HIPS
    return {'hips': 0.4, 'skirt_thigh.' + ('l' if l > 0.5 else 'r'): 0.6}


# The alb below its neckline on the medium build: height, half width, half depth, centre, bones, which
# girth of `build` it takes. Never more than two bones on a ring.
ALB_MEDIUM = [
    (1.400, 0.168, 0.098, 0.006, CHEST, 0),
    (1.330, 0.172, 0.116, -0.002, CHEST, 1),
    (1.255, 0.162, 0.126, -0.012, CHEST, 2),
    (1.150, 0.146, 0.112, -0.004, {'chest': 0.5, 'spine': 0.5}, 3),
    (1.045, 0.136, 0.106, 0.000, {'spine': 0.6, 'hips': 0.4}, 4),
    (0.985, 0.152, 0.118, 0.002, {'spine': 0.25, 'hips': 0.75}, 5),
    (0.900, 0.176, 0.136, 0.006, HIPS, 6),
    (0.800, 0.184, 0.143, 0.006, lap, 6),
    (0.700, 0.190, 0.149, 0.004, legs('skirt_thigh'), 7),
    (0.560, 0.198, 0.157, 0.002, legs('skirt_thigh'), 7),
    (0.440, 0.208, 0.168, 0.000, legs('skirt_shin'), 7),
    (0.270, 0.226, 0.190, 0.000, legs('skirt_shin'), 7),
]
ALB = []                    # the woman's own, by her build (set_woman)


def set_woman(name):
    """Whose turn it is: her skin, hair, cord and girth."""
    global W, SKIN, HAIR, CORD, ALB
    W = dict(dict(cord=GILT, veil_to=1.03, kit=True, stole=True), **WOMEN[name])
    W['name'] = name
    SKIN, HAIR, CORD = W['skin'], W['hair'], W['cord']
    ALB = [(z, rx * W['build'][g], ry * W['build'][g], cy, w) for z, rx, ry, cy, w, g in ALB_MEDIUM]


def pleat(z, i):
    """Soft folds round the skirt, deeper toward the hem: how much ring vertex `i` stands in or out."""
    deep = 0.0 if z > 0.92 else 0.035 * smooth((0.92 - z) / 0.65)
    return deep * PLEATS[i]


def alb_ring(r):
    """Row `r` of the alb: its sixteen vertices as (point, bones)."""
    z, rx, ry, cy, w = ALB[r]
    out = []
    for i in range(16):
        a = math.radians(ALB_ANGLES[i])
        k = 1.0 + pleat(z, i)
        x, y = rx * k * math.sin(a), cy - ry * k * math.cos(a)
        out.append((Vector((x, y, z)), w(x, y, z) if callable(w) else dict(w)))
    return out


def alb_at(a_deg, z, proud=0.0):
    """A point on the alb's surface at angle `a_deg` and height `z`, stood `proud` of it, and the way out there."""
    rows = ALB
    if z >= rows[0][0]:
        rx, ry, cy = rows[0][1:4]
    else:
        for hi, lo in zip(rows, rows[1:]):
            if lo[0] <= z:
                t = (hi[0] - z) / (hi[0] - lo[0])
                rx, ry, cy = (hi[i] + (lo[i] - hi[i]) * t for i in (1, 2, 3))
                break
        else:
            rx, ry, cy = rows[-1][1:4]
    a = math.radians(a_deg)
    out = Vector((math.sin(a) / rx, -math.cos(a) / ry, 0.0)).normalized()
    return Vector((rx * math.sin(a), cy - ry * math.cos(a), z)) + out * proud, out


def alb_angle(p):
    """The angle round the alb at which the point `p` lies."""
    _, out = alb_at(0.0, p.z)
    for hi, lo in zip(ALB, ALB[1:]):
        if lo[0] <= p.z <= hi[0]:
            t = (hi[0] - p.z) / (hi[0] - lo[0])
            rx, ry, cy = (hi[i] + (lo[i] - hi[i]) * t for i in (1, 2, 3))
            break
    else:
        rx, ry, cy = (ALB[0] if p.z > ALB[0][0] else ALB[-1])[1:4]
    return math.degrees(math.atan2(p.x / rx, (cy - p.y) / ry))


def alb_weights(a_deg, z):
    """The bones of the alb's own surface at angle `a_deg` and height `z`: what lies on the alb takes
    these and moves exactly as the cloth under it does."""
    def on_ring(r):
        ring_ = alb_ring(r)
        a = a_deg % 360.0
        i = max(k for k in range(16) if ALB_ANGLES[k] <= a)
        t = (a - ALB_ANGLES[i]) / ((ALB_ANGLES[i + 1] if i < 15 else 360.0) - ALB_ANGLES[i])
        out = {}
        for (_, w), k in ((ring_[i], 1.0 - t), (ring_[(i + 1) % 16], t)):
            for bone, val in w.items():
                out[bone] = out.get(bone, 0.0) + val * k
        return out
    if z >= ALB[0][0]:
        return on_ring(0)
    if z <= ALB[-1][0]:
        return on_ring(len(ALB) - 1)
    for r in range(len(ALB) - 1):
        hi, lo = ALB[r][0], ALB[r + 1][0]
        if lo <= z <= hi:
            t = (hi - z) / (hi - lo)
            a, b = on_ring(r), on_ring(r + 1)
            out = {}
            for w, k in ((a, 1.0 - t), (b, t)):
                for bone, val in w.items():
                    if val * k > 1e-4:
                        out[bone] = out.get(bone, 0.0) + val * k
            if len(out) > 2:                       # between rings of different bones: the two that matter
                keep = sorted(out, key=lambda bone: -out[bone])[:2]
                out = {bone: out[bone] for bone in keep}
            return {bone: val for bone, val in out.items() if val > 0.02}


def neckline(a):
    """The alb's neck opening: low on the breastbone, high at the nape."""
    return 1.458 - 0.060 * ((1.0 + math.cos(a)) * 0.5) ** 3


NECK_RX, NECK_RY, NECK_CY = 0.092, 0.066, 0.016


def yoke_at(a_deg, t, proud=0.0):
    """A point on the alb between its neck opening (t 0) and its first ring (t 1), and the way out there."""
    def at(a_, t_):
        a = math.radians(a_)
        n = Vector((NECK_RX * math.sin(a), NECK_CY - NECK_RY * math.cos(a), neckline(a)))
        z, rx, ry, cy = ALB[0][:4]
        return n.lerp(Vector((rx * math.sin(a), cy - ry * math.cos(a), z)), t_)
    p = at(a_deg, t)
    out = (at(a_deg, t + 0.02) - at(a_deg, t - 0.02)).cross(at(a_deg + 1.0, t) - at(a_deg - 1.0, t)).normalized()
    if out.z < 0:
        out = -out
    return p + out * proud, out


# ------------------------------------------------------------ the scan: face and hands
def load_body():
    """The bundle's woman, standing at the origin, 1.70 m."""
    with bpy.data.libraries.load(BUNDLE, link=False) as (src, dst):
        dst.objects = [BODY]
    body = dst.objects[0]
    bpy.context.scene.collection.objects.link(body)
    for m in list(body.modifiers):
        body.modifiers.remove(m)
    body.parent = None
    body.data.transform(body.matrix_world)
    body.matrix_world = Matrix()
    zs = [v.co.z for v in body.data.vertices]
    xs = [v.co.x for v in body.data.vertices]
    body.data.transform(Matrix.Scale(H / (max(zs) - min(zs)), 4) @ Matrix.Translation((-(min(xs) + max(xs)) / 2, 0, -min(zs))))
    return body


def bell(c, at, sx, sy, sz):
    return math.exp(-0.5 * (((abs(c.x) - at[0]) / sx) ** 2 + ((c.y - at[1]) / sy) ** 2 + ((c.z - at[2]) / sz) ** 2))


def face_shift(c, f):
    """How far a point of the scan's head moves for the face `f` (the scan's own space, 1.70 m). The
    landmarks: eyes at x 0.034, z 1.592; nose tip y -0.174, z 1.553; mouth z 1.516; chin z 1.473."""
    if not f or c.z < 1.44:
        return Vector()
    s = 1.0 if c.x >= 0 else -1.0
    ax = abs(c.x)
    d = Vector()
    front = smooth((-0.035 - c.y) / 0.04)                    # 1 on the face, 0 behind the ears
    low = smooth((c.z - 1.462) / 0.02)                       # not the neck
    d.x += s * ax * f.get('wide', 0.0) * front * low
    if c.z < 1.59:
        d.z -= (1.59 - c.z) * f.get('long', 0.0) * front * low
    d.x += s * ax * f.get('jaw', 0.0) * smooth((1.575 - c.z) / 0.05) * front * low
    k = bell(c, (0.0, -0.150, 1.478), 0.030, 0.030, 0.020)
    d.z -= f.get('chin', 0.0) * k
    k = bell(c, (0.047, -0.122, 1.545), 0.022, 0.022, 0.022)
    d += Vector((s * 0.8, -0.6, 0.0)) * (f.get('cheek', 0.0) * k)
    k = bell(c, (0.042, -0.118, 1.497), 0.020, 0.022, 0.018)
    d += Vector((s * 0.7, -0.3, -0.5)) * (f.get('jowl', 0.0) * k)
    k = bell(c, (0.0, -0.160, 1.550), 0.022, 0.028, 0.020)
    d.x += s * ax * f.get('nose_w', 0.0) * k
    k = bell(c, (0.0, -0.172, 1.553), 0.015, 0.020, 0.018)
    d.y -= f.get('nose', 0.0) * k
    d.z -= f.get('nose_drop', 0.0) * k
    d.y -= f.get('bridge', 0.0) * bell(c, (0.0, -0.150, 1.590), 0.012, 0.020, 0.020)
    k = bell(c, (0.032, -0.146, 1.613), 0.028, 0.020, 0.010)
    d.y -= f.get('brow', 0.0) * k
    d.z -= f.get('brow_low', 0.0) * k
    k = bell(c, (0.0, -0.158, 1.516), 0.026, 0.020, 0.013)
    d.y -= f.get('lips', 0.0) * k
    d.z += (c.z - 1.516) * 80.0 * f.get('lips', 0.0) * k
    d.z += (c.z - 1.592) * f.get('eye', 0.0) * bell(c, (0.034, -0.139, 1.592), 0.020, 0.020, 0.012)
    d.y -= f.get('forehead', 0.0) * bell(c, (0.0, -0.140, 1.640), 0.050, 0.040, 0.025)
    return d


def piece(body, keep, tris, symmetry=False, shape=None):
    """The part of the body where `keep(co)`, reshaped by `shape(bmesh)`, decimated to about `tris`
    triangles. Plain collapse: weighting it toward the eyes and mouth (a vertex group) kept those and
    wrecked the cheeks."""
    bm = bmesh.new()
    bm.from_mesh(body.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not keep(v.co)], context='VERTS')
    if shape:
        shape(bm)
    me = bpy.data.meshes.new('piece')
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new('piece', me)
    bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    now = sum(len(p.vertices) - 2 for p in me.polygons)
    d = o.modifiers.new('d', 'DECIMATE')
    d.ratio = min(1.0, tris / float(now))
    d.use_symmetry = symmetry
    d.symmetry_axis = 'X'
    d.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier='d')
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bpy.data.objects.remove(o, do_unlink=True)
    return bm


FACE_TRIS = 640


def head_to_place():
    return (Matrix.Translation(NECK) @ Matrix.Scale(HEAD_SCALE, 4) @ Matrix.Translation(-NECK)
            @ Matrix.Translation((0.0, HEAD_BACK, 0.0)))


def build_head(M, body):
    """Her face and neck from the scan, reshaped to this woman; brows and eyes as darker faces a little
    proud of the skin. Returns the skull's section by height, for the hair and the veil to follow."""
    place = head_to_place()
    f = W['face']
    for v in body.data.vertices:                              # the next woman starts from a fresh load
        if v.co.z > 1.44:
            v.co += face_shift(v.co, f)
    full = [place @ v.co for v in body.data.vertices if v.co.z > 1.36]

    def section(z):
        s = [c for c in full if abs(c.z - z) < 0.009 and abs(c.x) < 0.13]
        return max(abs(c.x) for c in s), min(c.y for c in s), max(c.y for c in s)

    # What shows: the face in front of the ears, the neck, the hollow of the throat. The rest is under hair and veil.
    def keep(c):
        if c.z < 1.375 or abs(c.x) > 0.135:
            return False
        if c.z < 1.474:
            return c.y < 0.075
        return c.y < -0.058 and c.z < 1.672

    bm = piece(body, keep, FACE_TRIS, symmetry=True)
    # ---- brows and eyes, laid on the decimated skin (2 mm proud: flush faces shimmer)
    tree = BVHTree.FromBMesh(bm)

    def on_skin(x, z, proud=0.002):
        p = Vector((x, -0.139, z))
        p += face_shift(p, f)
        hit = tree.ray_cast(Vector((p.x, -0.30, p.z)), Vector((0.0, 1.0, 0.0)))[0]
        return Vector((p.x, (hit.y if hit else -0.139) - proud, p.z))

    marks = []          # (points in the scan's space, slot)
    for s in (1, -1):
        ex, ez = 0.0338 * s, 1.5915
        white = [on_skin(ex + x * s, ez + z, 0.0016) for x, z in ((-0.0160, -0.0008), (-0.0070, 0.0046), (0.0050, 0.0050), (0.0150, 0.0012), (0.0055, -0.0036), (-0.0060, -0.0040))]
        marks.append((white, 'veil', 'fan'))
        iris = [on_skin(ex + 0.0058 * math.cos(i * math.pi / 3) * s, ez + 0.0006 + 0.0054 * math.sin(i * math.pi / 3), 0.0030) for i in range(6)]
        marks.append((iris, EYE, 'fan'))
        lash = []
        for x, z in ((-0.0170, -0.0006), (-0.0072, 0.0052), (0.0052, 0.0056), (0.0165, 0.0018)):
            lash.append(on_skin(ex + x * s, ez + z + 0.0020, 0.0034))
            lash.append(on_skin(ex + x * s, ez + z - 0.0004, 0.0034))
        marks.append((lash, EYE, 'strip'))
        brow = []
        for x, z, h in ((0.013, 1.6088, 0.0030), (0.029, 1.6128, 0.0034), (0.045, 1.6124, 0.0028), (0.057, 1.6082, 0.0018)):
            brow.append(on_skin(x * s, z + h, 0.0022))
            brow.append(on_skin(x * s, z - h, 0.0022))
        marks.append((brow, HAIR, 'strip'))

    bmesh.ops.transform(bm, matrix=place, verts=bm.verts[:])
    # Under the cloth the skin is ours to shape: what lies outside the neck opening goes down out of the way.
    for v in bm.verts:
        c = v.co
        if c.z < 1.47:
            e = math.hypot(c.x / (NECK_RX - 0.006), (c.y - NECK_CY) / (NECK_RY - 0.006))
            if e > 1.0:
                c.z -= min(0.035, 0.08 * (e - 1.0) + 0.012)
    M.part('skin', 180)
    first = len(M.v)
    M.add_bm(bm, SKIN, {'head': 1.0})
    for i in range(first, len(M.v)):               # the neck bends between head and chest; under the collar it is the chest's
        t = smooth((M.v[i].z - 1.445) / 0.045)
        if t < 0.98:
            M.w[i] = {'chest': 1.0} if t < 0.02 else {'head': t, 'chest': 1.0 - t}
    print('HEAD %s: %d vertices, %d triangles' % (W['name'], len(bm.verts), len(bm.faces)))
    bm.free()
    M.part('eyes', 0)
    for pts, slot, how in marks:
        idx = [M.vert(place @ p, {'head': 1.0}) for p in pts]
        first = len(M.f)
        if how == 'fan':
            mid = M.vert(place @ (sum(pts, Vector()) / len(pts) - Vector((0.0, 0.0008, 0.0))), {'head': 1.0})
            for i in range(len(idx)):
                M.face((mid, idx[i], idx[(i + 1) % len(idx)]), slot)
        else:
            for i in range(0, len(idx) - 2, 2):
                M.face((idx[i], idx[i + 1], idx[i + 3], idx[i + 2]), slot)
        M.orient(first, lambda c: Vector((c.x, c.y + 1.0, c.z)))
    return section


def curl(bm, length, knuckle, middle):
    """Close the fingers of a hand lying along +X, palm down, thumb toward -Y: `knuckle` and `middle`
    degrees at the two joints. An open hand holds nothing and hangs like a paddle."""
    far = [v for v in bm.verts if v.co.x > 0.80 * length]
    y0 = min(v.co.y for v in far) - 0.004          # the fingers' edge on the thumb's side
    for at, deg in ((0.74, middle), (0.52, knuckle)):
        x0 = at * length
        band = [v.co.z for v in bm.verts if abs(v.co.x - x0) < 0.008 and v.co.y > y0]
        z0 = sum(band) / max(1, len(band))
        for v in bm.verts:
            c = v.co
            if c.y < y0 and c.x < 0.80 * length:
                continue                            # the thumb stays
            t = smooth((c.x - x0 + 0.007) / 0.014)
            if t <= 0.0:
                continue
            a = math.radians(deg) * t
            dx, dz = c.x - x0, c.z - z0
            c.x = x0 + dx * math.cos(a) + dz * math.sin(a)
            c.z = z0 - dx * math.sin(a) + dz * math.cos(a)


HAND = {}                   # what build_hands measured: 'length', and where the fingers close ('grip': along, down)


def build_hands(M, body):
    """Her hands from the scan's left one, turned from its A-pose onto the arm's axis, the fingers curled
    (the right more: it carries the lamp)."""
    Wr = Vector((0.385, -0.060, 0.835))
    axis = Vector((0.407, -0.285, -0.868)).normalized()
    pts = [v.co - Wr for v in body.data.vertices if v.co.x > 0.30 and (v.co - Wr).dot(axis) > 0.0]
    # The palm's normal: the direction the hand is thinnest in, on the side that faces her thigh.
    best = None
    for i in range(36):
        for j in range(1, 18):
            a, b = math.pi * i / 18.0, math.pi * j / 18.0
            n = Vector((math.cos(a) * math.sin(b), math.sin(a) * math.sin(b), math.cos(b)))
            n = n - axis * n.dot(axis)
            if n.length < 0.2:
                continue
            n.normalize()
            spread = sum(p.dot(n) ** 2 for p in pts[::4])
            if best is None or spread < best[0]:
                best = (spread, n)
    palm = best[1]
    length = max(p.dot(axis) for p in pts)
    # Along the fingers goes to +X, the palm down; then the thumb must be on -Y, or the palm was the back.
    for attempt in range(2):
        across = axis.cross(palm)                                     # what becomes +Y
        mid = [p.dot(across) for p in pts if p.dot(axis) > 0.6 * length]
        mid = sum(mid) / len(mid)
        thumb = max((p for p in pts if p.dot(axis) < 0.55 * length), key=lambda p: abs(p.dot(across) - mid))
        if thumb.dot(across) - mid < 0:
            break
        palm = -palm
    frame = Matrix((axis, across, -palm)).to_4x4()                    # rows: what becomes x, y, z
    HAND['length'] = length * HAND_SCALE
    wrist = Vector((WRIST, SHOULDER.y, SHOULDER.z))
    for side, (knuckle, middle) in (('l', (36, 44)), ('r', (56, 66))):
        def shape(bm, knuckle=knuckle, middle=middle):
            bmesh.ops.transform(bm, matrix=frame @ Matrix.Translation(-Wr), verts=bm.verts[:])
            curl(bm, length, knuckle, middle)
        hand = piece(body, lambda c: c.x > 0.30 and (c - Wr).dot(axis) > -0.012, 150, shape=shape)
        to = Matrix.Translation(wrist) @ Matrix.Scale(HAND_SCALE, 4)
        M.part('skin', 180)
        if side == 'l':
            M.add_bm(hand, SKIN, {'hand.l': 1.0}, to)
        else:
            tips = [v.co for v in hand.verts if v.co.x > 0.60 * length]
            HAND['grip'] = (sum(c.x for c in tips) / len(tips) * HAND_SCALE, sum(c.z for c in tips) / len(tips) * HAND_SCALE)
            print('HAND %d vertices, %d triangles, %.3f m long; the right closes %.3f along and %.3f under the wrist' % (
                len(hand.verts), len(hand.faces), HAND['length'], HAND['grip'][0], -HAND['grip'][1]))
            bmesh.ops.reverse_faces(hand, faces=hand.faces[:])
            M.add_bm(hand, SKIN, {'hand.r': 1.0}, Matrix.Scale(-1, 4, Vector((1, 0, 0))) @ to)
        hand.free()


# ------------------------------------------------------------ what she wears
VEIL_LOWER = [  # height, half width, half depth, centre, half opening, bones, the girth it takes
    (1.455, 0.108, 0.104, 0.024, 108, {'head': 0.4, 'chest': 0.6}, None),
    (1.433, 0.134, 0.110, 0.034, 116, CHEST, 0),
    (1.360, 0.166, 0.122, 0.042, 125, CHEST, 1),
    (1.260, 0.178, 0.134, 0.044, 127, CHEST, 2),
    (1.140, 0.184, 0.146, 0.046, 129, {'chest': 0.5, 'spine': 0.5}, 3),
    (1.030, 0.186, 0.151, 0.046, 130, {'chest': 0.4, 'spine': 0.6}, 4),
]
VEIL_SEG = 10


def build_hair_and_veil(M, section):
    """Hair shows a finger wide at the brow and the temples; the veil lies over it, worn back, and falls
    behind the shoulders: to the waist on a celebrant, to the shoulder on a cantor. Both follow the
    skull's own section."""
    HEAD = {'head': 1.0}
    wide = section(1.605)

    def shell(z, pad, half_open, seg, w=HEAD, hang=False):
        rx, yf, yb = section(z)
        if hang:                                  # cloth does not follow the jaw in: it hangs from the head's widest
            rx, yf, yb = max(rx, wide[0] - 0.004), min(yf, wide[1] + 0.01), max(yb, wide[2] - 0.004)
        return ring(M, z, rx + pad, (yb - yf) * 0.5 + pad, (yf + yb) * 0.5, w, seg, half_open, 360.0 - half_open)

    crown = NECK.z + (H - NECK.z) * HEAD_SCALE
    top = section(crown - 0.012)
    cy = (top[1] + top[2]) * 0.5
    # ---- hair: drawn back under the veil, a band of it at the brow and the temples
    M.part('hair', 50)
    first = len(M.f)
    tip = M.vert((0.0, cy, crown + 0.005), HEAD)
    rows = [shell(crown - 0.012, 0.006, 0, 10), shell(1.678, 0.006, 26, 10), shell(1.640, 0.006, 50, 10),
            shell(1.600, 0.005, 64, 10), shell(1.550, 0.004, 75, 10, hang=True)]
    M.fan(rows[0], tip, HAIR)
    M.skin(rows, HAIR)
    M.orient(first, lambda c: Vector((0.0, cy, 1.60)))
    # ---- veil: outside, then its inner face a centimetre in
    lower = [r for r in VEIL_LOWER if r[0] >= W['veil_to'] - 1e-6]
    if lower[-1][0] > W['veil_to'] + 0.01:                      # a cantor's ends on the shoulder blades
        hi, lo = lower[-1], VEIL_LOWER[len(lower)]
        t = (hi[0] - W['veil_to']) / (hi[0] - lo[0])
        lower.append((W['veil_to'],) + tuple(hi[i] + (lo[i] - hi[i]) * t for i in (1, 2, 3, 4)) + (hi[5], hi[6]))
    n = VEIL_SEG
    for inside in (False, True):
        M.part('veil_in' if inside else 'veil', 42)
        first = len(M.f)
        pad = 0.016 - (0.009 if inside else 0.0)
        rows = [shell(1.595, pad, 71, n), shell(1.545, pad, 79, n, hang=True),
                shell(1.500, pad, 90, n, {'head': 0.75, 'chest': 0.25}, hang=True)]
        if not inside:                             # over the hair the veil needs no inner face
            tip = M.vert((0.0, cy, crown + pad - 0.002), HEAD)
            rows = [shell(crown - 0.018, pad, 0, n), shell(1.692, pad, 50, n), shell(1.664, pad, 59, n), shell(1.630, pad, 66, n)] + rows
            M.fan(rows[0], tip, VEIL)
        for z, rx, ry, c, half, w, g in lower:
            k = W['build'][g] if g is not None else 1.0
            d = 0.010 if inside else 0.0
            rows.append(ring(M, z, rx * (1.0 + (k - 1.0) * 0.5) - d, ry * k - d, c, w, n, half, 360.0 - half))
        M.skin(rows, VEIL)
        M.orient(first, lambda c: Vector((0.0, 0.02, c.z if c.z < 1.6 else 1.6)), inward=inside)


def build_alb(M):
    """The alb: neck opening with a lining down to the skin, bodice, skirt to mid-shin, closed under the hem."""
    M.part('alb', 40)
    first = len(M.f)
    rows = [ring(M, neckline, NECK_RX, NECK_RY, NECK_CY, CHEST, angles=ALB_ANGLES)]
    for r in range(len(ALB)):
        rows.append(([M.vert(p, w) for p, w in alb_ring(r)], True))
    M.skin(rows, LINEN)
    M.orient(first, axis_z())
    # the lining: from the neck opening in and down to the skin
    M.part('lining', 40)
    first = len(M.f)
    rim = ring(M, neckline, NECK_RX, NECK_RY, NECK_CY, CHEST, angles=ALB_ANGLES)
    low = ring(M, lambda a: neckline(a) - 0.024, NECK_RX - 0.030, NECK_RY - 0.024, NECK_CY, CHEST, angles=ALB_ANGLES)
    M.skin([rim, low], LINEN)
    M.orient(first, axis_z(NECK_CY), inward=True)
    # under the hem: shadow, so nothing is seen up the skirt when she lies fallen
    first = len(M.f)
    z, rx, ry, cy, w = ALB[-1]
    rim = ring(M, z + 0.004, rx * 0.95, ry * 0.95, cy, w, angles=ALB_ANGLES)
    mid = M.vert((0.0, cy, z + 0.03), {'skirt_shin.l': 0.5, 'skirt_shin.r': 0.5})
    M.fan(rim, mid, LINEN)
    M.orient(first, lambda c: Vector((c.x, c.y, c.z + 1.0)))


def build_arm(M):
    """Her left arm in the T (the right is its mirror): the sleeve widening to a bell cuff that ends a
    hand's width above the wrist, its lining, and the field dress's sleeve down to the wrist."""
    UP, LO = {'upperarm.l': 1.0}, {'lowerarm.l': 1.0}
    k = W['sleeve']

    def round_x(x, r, w, seg=8, dz=0.0):
        return [M.vert((x, SHOULDER.y + r * math.cos(2 * math.pi * i / seg), SHOULDER.z + dz + r * math.sin(2 * math.pi * i / seg)), w)
                for i in range(seg)], True

    along = lambda c: Vector((c.x, SHOULDER.y, SHOULDER.z))
    M.part('sleeve', 40)
    first = len(M.f)
    elbow = SHOULDER.x + UPPER
    rows = [round_x(0.120, 0.074 * k, {'chest': 0.8, 'upperarm.l': 0.2}, dz=-0.020), round_x(0.172, 0.064 * k, {'chest': 0.45, 'upperarm.l': 0.55}, dz=-0.012),
            round_x(0.235, 0.056 * k, UP), round_x(elbow, 0.057 * k, {'upperarm.l': 0.5, 'lowerarm.l': 0.5}), round_x(0.505, 0.068 * k, LO),
            round_x(0.595, 0.098, LO, dz=-0.010)]
    M.skin(rows, LINEN)
    M.orient(first, along)
    M.part('lining', 40)
    first = len(M.f)
    M.skin([round_x(0.595, 0.096, LO, dz=-0.010), round_x(0.560, 0.040, LO)], LINEN)
    M.orient(first, lambda c: Vector((c.x - 1.0, c.y, c.z)))
    M.part('dress', 50)
    first = len(M.f)
    M.skin([round_x(0.535, 0.037, LO, 6), round_x(WRIST - 0.012, 0.031, LO, 6), round_x(WRIST + 0.004, 0.033, LO, 6)], DRESS)
    M.orient(first, along)


def build_leg(M):
    """Her left shin in the field dress and her shoe (the right is the mirror)."""
    x = HEADS['upperleg.l'][0]
    LO, FOOT = {'lowerleg.l': 1.0}, {'foot.l': 1.0}
    M.part('dress', 50)
    first = len(M.f)
    rows = []
    for z, r, y in ((0.345, 0.054, 0.004), (0.20, 0.047, 0.012), (0.078, 0.040, 0.018)):
        rows.append(([M.vert((x + r * math.sin(2 * math.pi * i / 8), y - r * math.cos(2 * math.pi * i / 8), z), LO) for i in range(8)], True))
    M.skin(rows, DRESS)
    M.orient(first, lambda c: Vector((x, 0.01, c.z)))
    M.part('shoe', 35)
    first = len(M.f)
    sole = ((0.0, -0.172), (0.034, -0.150), (0.047, -0.088), (0.039, 0.052), (0.0, 0.078), (-0.037, 0.052), (-0.043, -0.088), (-0.030, -0.150))
    high = (0.046, 0.050, 0.064, 0.094, 0.100, 0.094, 0.064, 0.050)
    TOES = {'toes.l': 1.0}                          # the shoe's front rides the toes' bone, so it bends at the ball
    low = [M.vert((x + p[0], p[1], 0.0), TOES if p[1] < -0.12 else FOOT) for p in sole]
    top = [M.vert((x + p[0] * 0.88, p[1] * 0.93 + 0.002, h), TOES if p[1] < -0.12 else FOOT) for p, h in zip(sole, high)]
    M.skin([(top, True), (low, True)], LEATHER)
    cap = M.vert((x, -0.03, 0.082), FOOT)
    M.fan((top, True), cap, LEATHER)
    under = M.vert((x, -0.04, 0.0), FOOT)
    M.fan((low, True), under, LEATHER)
    M.orient(first, lambda c: Vector((x, -0.04, 0.045)))


# Where things lie round her, degrees from her front toward her left: the cord's knot and its two ends at
# her left front (clear of the stole's bands), the satchel behind her left hip, the flask behind her right.
KNOT, ENDS, SATCHEL, FLASK = 49.0, (42.0, 56.0), 128.0, -136.0
STOLE_AT, STOLE_HALF = 0.066, 0.040      # the stole's two bands: their middle off her midline, their half width


def build_cord(M):
    """The cord of her office: round the waist, knotted at her left front, two ends to mid-thigh."""
    M.part('cord', 60)
    first = len(M.f)
    w = {'spine': 0.6, 'hips': 0.4}
    rows = []
    for z, proud in ((1.058, 0.003), (1.036, 0.019), (1.014, 0.003)):
        side, front, back = alb_at(90.0, z)[0], alb_at(0.0, z)[0], alb_at(180.0, z)[0]
        rows.append(ring(M, z, side.x + proud, (back.y - front.y) * 0.5 + proud, (back.y + front.y) * 0.5, w, angles=ALB_ANGLES))
    M.skin(rows, CORD)
    M.orient(first, axis_z())
    at, out = alb_at(KNOT, 1.034, 0.026)
    side = Vector((0.0, 0.0, 1.0)).cross(out)
    frame = Matrix((side, out, Vector((0.0, 0.0, 1.0)))).transposed().to_4x4()
    M.box((-0.026, -0.016, -0.022), (0.026, 0.014, 0.022), CORD, w, Matrix.Translation(at) @ frame)
    # the two ends, ridged so they read as cord and not as tape; they ride the skirt under them
    for a_deg, low in zip(ENDS, (0.675, 0.635)):
        first = len(M.f)
        rows = []
        for z, half in ((1.020, 0.014), (0.930, 0.013), (0.800, 0.013), (0.700, 0.013), (low + 0.055, 0.013), (low + 0.045, 0.021), (low, 0.019)):
            p, out = alb_at(a_deg, z)
            side = Vector((0.0, 0.0, 1.0)).cross(out).normalized()
            wz = alb_weights(a_deg, z)
            rows.append(([M.vert(p + out * 0.003 - side * half, wz), M.vert(p + out * (0.015 if half < 0.02 else 0.022), wz),
                          M.vert(p + out * 0.003 + side * half, wz)], False))
        M.skin(rows, CORD)
        M.orient(first, axis_z())


STRAP = ((SATCHEL, 0.955), (94.0, 0.985), (60.0, 1.045), (28.0, 1.150), (-6.0, 1.255), (-34.0, 1.330), (-58.0, 1.400))


def build_kit(M):
    """What Marit hung on her: a satchel on its strap, behind her left hip; a stoppered flask of star-water
    behind her right. Undyed canvas and leather: nothing here is a wing's colour."""
    up = Vector((0.0, 0.0, 1.0))
    M.part('kit', 0)
    at, out = alb_at(SATCHEL, 0.865, 0.046)
    side = up.cross(out).normalized()
    frame = Matrix.Translation(at) @ Matrix((side, out, up)).transposed().to_4x4()
    M.box((-0.100, -0.034, -0.085), (0.100, 0.034, 0.085), CANVAS, HIPS, frame)
    M.box((-0.104, 0.020, -0.012), (0.104, 0.046, 0.090), LEATHER, HIPS, frame)        # the flap
    M.box((-0.016, 0.040, -0.040), (0.016, 0.054, 0.020), IRON, HIPS, frame)           # its buckle
    # the strap: from the satchel forward over her left hip, up across the breast to the right shoulder, where
    # it goes under the veil; and from the satchel up her back to where the veil hides it
    M.part('strap', 50)
    for path in (STRAP, ((SATCHEL, 0.955), (150.0, 1.045), (170.0, 1.150))):
        first = len(M.f)
        pts = []
        for (a0, z0), (a1, z1) in zip(path, path[1:]):
            n = max(1, int(math.ceil(abs(a1 - a0) / 9.0)))
            for i in range(n + (1 if (a1, z1) == path[-1] else 0)):
                t = i / float(n)
                a_deg, z = a0 + (a1 - a0) * t, z0 + (z1 - z0) * t
                over_cord = 0.014 * max(0.0, 1.0 - abs(z - 1.036) / 0.05)
                p, out = alb_at(a_deg, z, 0.007 + over_cord)
                pts.append((p, out, alb_weights(a_deg, z)))
        if path is STRAP:                                             # over the shoulder, under the veil
            for a_deg, t in ((-78.0, 0.50), (-98.0, 0.48), (-118.0, 0.48), (-140.0, 0.50)):
                p, out = yoke_at(a_deg, t, 0.007)
                pts.append((p, out, CHEST))
        rows = []
        for i, (p, out, w) in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)][0] - pts[max(i - 1, 0)][0]).normalized()
            side = out.cross(d).normalized()
            rows.append(([M.vert(p - side * 0.024, w), M.vert(p + side * 0.024, w)], False))
        M.skin(rows, CANVAS)
        M.orient(first, axis_z())
    M.part('flask', 50)
    first = len(M.f)
    at, out = alb_at(FLASK, 0.87, 0.050)
    rows = []
    for dz, r in ((0.112, 0.013), (0.092, 0.015), (0.072, 0.037), (-0.045, 0.040), (-0.062, 0.030)):
        rows.append(([M.vert(at + Vector((r * math.cos(2 * math.pi * i / 8), r * math.sin(2 * math.pi * i / 8), dz)), HIPS) for i in range(8)], True))
    M.skin(rows[1:], IRON)
    M.fan(rows[-1], M.vert(at + Vector((0.0, 0.0, -0.066)), HIPS), IRON)
    M.orient(first, lambda c: Vector((at.x, at.y, c.z)))
    first = len(M.f)
    M.skin(rows[:2], LEATHER)                                                           # the stopper
    M.fan(rows[0], M.vert(at + Vector((0.0, 0.0, 0.116)), HIPS), LEATHER)
    M.orient(first, lambda c: Vector((at.x, at.y, c.z - 0.05)))


def build_lamp(M):
    """The hand-lamp: a brass lantern with horn panes, hanging from its bail at the `Lamp` bone. The panes'
    glow is on `LampLight` alone; behind each pane, 1.3 cm in, stands the dark horn that shows when the
    game scales that bone to nothing."""
    L, G = {'Lamp': 1.0}, {'LampLight': 1.0}
    b = HOOK
    M.part('lamp', 0)

    def bx(lo, hi, mat, w=L):
        M.box((b.x + lo[0], b.y + lo[1], b.z + lo[2]), (b.x + hi[0], b.y + hi[1], b.z + hi[2]), mat, w)

    # bail: two arms and the bar her fingers close on
    bx((-0.040, -0.011, -0.022), (0.040, 0.011, 0.0), GILT)
    for s in (-1, 1):
        bx((s * 0.040 - 0.011, -0.011, -0.070), (s * 0.040 + 0.011, 0.011, -0.004), GILT)
    # roof
    first = len(M.f)
    low = [M.vert((b.x + sx * 0.058, b.y + sy * 0.058, b.z - 0.090), L) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    high = [M.vert((b.x + sx * 0.026, b.y + sy * 0.026, b.z - 0.054), L) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    M.skin([(high, True), (low, True)], GILT)
    M.face(high, GILT)
    M.face(low[::-1], GILT)
    M.orient(first, lambda c: Vector((b.x, b.y, b.z - 0.074)))
    # base, and an angle of brass up each corner
    bx((-0.056, -0.056, -0.200), (0.056, 0.056, -0.180), GILT)
    first = len(M.f)
    for sx in (-1, 1):
        for sy in (-1, 1):
            col = []
            for dx, dy in ((0.034, 0.052), (0.052, 0.052), (0.052, 0.034)):
                col.append((M.vert((b.x + sx * dx, b.y + sy * dy, b.z - 0.090), L), M.vert((b.x + sx * dx, b.y + sy * dy, b.z - 0.180), L)))
            for (t0, l0), (t1, l1) in zip(col, col[1:]):
                M.face((t0, l0, l1, t1), GILT)
    M.orient(first, lambda c: Vector((b.x, b.y, c.z)))
    # the horn, unlit, and the glow in front of it
    first = len(M.f)
    ring_ = [[M.vert((b.x + sx * 0.0355, b.y + sy * 0.0355, b.z + z), L) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for z in (-0.090, -0.180)]
    M.skin([(ring_[0], True), (ring_[1], True)], HORN_DARK)
    for nx, ny in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        tx, ty = -ny, nx
        q = []
        for st, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            q.append(M.vert((b.x + nx * 0.0485 + tx * st * 0.041, b.y + ny * 0.0485 + ty * st * 0.041, b.z - LAMP_BODY + sz * 0.0435), G))
        M.face(q, PANE)
    M.orient(first, lambda c: Vector((b.x, b.y, c.z)))


LAMP_FOOT = 0.200           # from the bail's top down to the lamp's base


def build_stole(M):
    """The black stole of the Night of the Quenching: two bands from the shoulders, where the veil covers
    them, down her front to above the knee. A centimetre proud of the alb everywhere, more where it crosses
    the strap and the cord; every vertex takes the bones of the alb under it."""
    M.part('stole', 40)
    for s in (1, -1):
        first = len(M.f)
        strap = 0.009                                  # the satchel's strap lies under her right band up here
        path = []                                      # (point, way out, bones)
        for a_deg, t, proud in ((168.0, 0.50, 0.008), (142.0, 0.50, 0.008), (118.0, 0.50, 0.010), (98.0, 0.50, 0.010), (78.0, 0.52, 0.010 + (strap if s < 0 else 0.0)),
                                (58.0, 0.56, 0.010 + (strap if s < 0 else 0.0)), (38.0, 0.72, 0.010 + (strap if s < 0 else 0.0))):
            p, out = yoke_at(a_deg * s, t, proud)
            path.append((p, out, CHEST))
        for z, more in ((1.400, 0.0), (1.330, 0.0), (1.255, 0.0), (1.150, 0.0), (1.045, 0.016), (1.030, 0.018), (0.985, 0.0),
                        (0.900, 0.0), (0.800, 0.0), (0.700, 0.0), (0.560, 0.0)):
            lo, hi = 0.0, 89.0                         # the angle at which the alb is STOLE_AT off her midline
            for _ in range(30):
                mid = (lo + hi) * 0.5
                if alb_at(mid, z)[0].x < STOLE_AT:
                    lo = mid
                else:
                    hi = mid
            crossed = (s > 0 and 1.07 < z < 1.30) or (s < 0 and z > 1.20)
            p, out = alb_at(lo * s, z, 0.010 + more + (strap if crossed else 0.0))
            path.append((p, out, lo * s, z))
        rows = []
        for i, node in enumerate(path):
            p, out = node[0], node[1]
            d = (path[min(i + 1, len(path) - 1)][0] - path[max(i - 1, 0)][0]).normalized()
            side = out.cross(d).normalized()
            row = []
            for dx, sink in ((-STOLE_HALF, 0.008), (-STOLE_HALF + 0.009, 0.0), (STOLE_HALF - 0.009, 0.0), (STOLE_HALF, 0.008)):
                q = p + side * dx - out * sink
                if len(node) == 4:                     # on the body: the bones of the alb at this vertex's own place
                    w = alb_weights(alb_angle(q), node[3])
                else:
                    w = node[2]
                row.append(M.vert(q, w))
            rows.append((row, False))
        M.skin(rows, STOLE)
        M.face(tuple(rows[-1][0]), STOLE)
        M.orient(first, lambda c: Vector((0.0, 0.03, c.z - 0.03)))


def finish(M, name, arm):
    """The mesh object: weights, hard edges by part, one sheet of UVs, occlusion in colour R."""
    over = sum(1 for w in M.w if len(w) > 2)
    bm = bmesh.new()
    deform = bm.verts.layers.deform.verify()
    groups = []
    verts = []
    for p, w in zip(M.v, M.w):
        v = bm.verts.new(p)
        total = sum(w.values())
        for bone, val in w.items():
            if bone not in groups:
                groups.append(bone)
            v[deform][groups.index(bone)] = val / total
        verts.append(v)
    part_of = bm.faces.layers.int.new('part')
    uv = bm.loops.layers.uv.new('UVMap')
    parts = list(M.angle)
    slots = []
    for idx, mat, part in M.f:
        try:
            f = bm.faces.new([verts[i] for i in idx])
        except ValueError:
            continue
        if mat not in slots:
            slots.append(mat)
        f.material_index = slots.index(mat)
        f[part_of] = parts.index(part)
        f.smooth = M.angle[part] > 0
    bm.normal_update()
    for e in bm.edges:
        if len(e.link_faces) != 2:
            e.smooth = False
            continue
        a, c = e.link_faces
        lim = min(M.angle[parts[a[part_of]]], M.angle[parts[c[part_of]]])
        e.smooth = lim > 0 and a.normal.dot(c.normal) >= math.cos(math.radians(lim))
    # No panel detail on cloth or skin (SFMaterialLibrary.TakesPanelDetail), so one flat sheet of UVs
    # serves and no vertex is split for them.
    for f in bm.faces:
        for loop in f.loops:
            loop[uv].uv = (loop.vert.co.x * X.UV_SCALE, loop.vert.co.z * X.UV_SCALE)

    class _Whole:
        parts = [bm]
    X.bake_ao(_Whole, 0.9)
    col = bm.verts.layers.float_color['Col']
    lit = set()
    for f in bm.faces:
        if slots[f.material_index] in (SKIN, EYE, PANE, 'veil') and parts[f[part_of]] in ('skin', 'eyes', 'lamp'):
            lit.update(f.verts)
    for v in lit:                                   # the veil must not black out her face
        c = v[col]
        v[col] = (max(c[0], 0.72), c[1], c[2], c[3])
    for f in bm.faces:                              # and what is seen up a sleeve or under the hem is cloth in shadow
        if parts[f[part_of]] == 'lining':
            for v in f.verts:
                c = v[col]
                v[col] = (min(c[0], 0.42), c[1], c[2], c[3])
        elif parts[f[part_of]] == 'veil_in':        # the veil's inner face: shaded, not a black hood
            for v in f.verts:
                c = v[col]
                v[col] = (max(c[0], 0.55), c[1], c[2], c[3])

    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for slot in slots:
        me.materials.append(X.slot_material(slot))
    me.color_attributes.active_color = me.color_attributes['Col']
    ob = bpy.data.objects.new(name, me)
    ob['parts'] = parts
    bpy.context.scene.collection.objects.link(ob)
    for g in groups:
        ob.vertex_groups.new(name=g)
    ob.parent = arm
    ob.modifiers.new('Armature', 'ARMATURE').object = arm
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    per = {}
    for p in me.polygons:
        per[slots[p.material_index]] = per.get(slots[p.material_index], 0) + len(p.vertices) - 2
    print('MESH %-11s %s: %d vertices, %d triangles; more than two bones on %d vertices; triangles by slot %s' % (
        name, W['name'], len(me.vertices), tris, over, sorted(per.items(), key=lambda kv: -kv[1])))
    return ob


def build(arm, name='A'):
    """One woman's mesh on the skeleton, and her stole if she has one. Returns (body, stole or None)."""
    set_woman(name)
    M = Mesh()
    body = load_body()
    section = build_head(M, body)
    build_hands(M, body)
    bpy.data.objects.remove(body, do_unlink=True)
    build_hair_and_veil(M, section)
    build_alb(M)
    v0, f0 = len(M.v), len(M.f)
    build_arm(M)
    build_leg(M)
    M.mirror(v0, f0)
    build_cord(M)
    if W['kit']:
        build_kit(M)
    build_lamp(M)
    ob = finish(M, 'CELEBRANT' if name != 'SISTER' else 'SISTER', arm)
    stole = None
    if W['stole']:
        M = Mesh()
        build_stole(M)
        stole = finish(M, 'QuenchStole', arm)
    return ob, stole


# ------------------------------------------------------------ posing
def blank(rest):
    return {b: (Quaternion(), Vector()) for b in rest}


# A pose is bone -> (turn, move), as build_soldier_rig.py has it. The skirt's bones are scaled as well:
# their scale rides along under the key '<bone>:scale', in the place of the move.
def set_pose(arm, pose):
    for b, (q, l) in pose.items():
        if b.endswith(':scale'):
            arm.pose.bones[b[:-6]].scale = l
            continue
        pb = arm.pose.bones[b]
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = q
        pb.location = l


def posed(rest, pose):
    """Bone -> matrix in the armature's space, the skirt's scales in."""
    P = S.fk(rest, pose)
    for b in SKIRT:
        k = pose.get(b + ':scale')
        if k is not None:
            P[b] = P[b] @ Matrix.Diagonal(Vector((k[1].x, k[1].y, k[1].z, 1.0)))
    return P


# The skirt's rings on each of its bones: how far down the bone, how far the cloth stands off it to front and
# back (the broadest build's); how far it stands off sideways; and how thick the limb inside is.
SKIRT_RINGS = {'skirt_thigh': ((0.20, 0.166), (0.34, 0.176)), 'skirt_shin': ((0.04, 0.186), (0.21, 0.216))}
SKIRT_SIDE = 0.15
LIMB = {'skirt_thigh': 0.072, 'skirt_shin': 0.068}
SKIRT_CLEAR = 0.006         # the least the cloth is kept off the ground


def drape(rest, pose, hug=None):
    """Lay the skirt on the ground instead of through it. Each of its bones is flattened front to back
    (scaled along its Z) to what the ground leaves it, and raised so the cloth still covers the limb
    inside: a leg lying on the ground has its cloth lying over it. Standing, nothing is scaled or moved.
    `hug`: bone -> a further flattening (a crouch presses the cloth to the legs)."""
    for b in SKIRT:
        pose[b] = (Quaternion(), Vector())
    P = S.fk(rest, pose)
    for bone, rings in SKIRT_RINGS.items():
        for n in ('l', 'r'):
            name = bone + '.' + n
            m = P[name]
            R = m.to_3x3()
            x_up, y_up, z_up = abs(R[2][0]), R[2][1], abs(R[2][2])     # how much each of the bone's axes points up
            flat, rise = 1.0, 0.0
            for along, reach in rings:
                h = m.to_translation().z + y_up * along - x_up * SKIRT_SIDE     # the ring's middle, at its lowest side
                if z_up * reach <= h - SKIRT_CLEAR or z_up < 0.02:
                    continue
                # the cloth from just off the ground to just over the limb, the bone raised to its middle
                half = max(0.5 * (h - SKIRT_CLEAR + LIMB[bone] * z_up + 0.018), 0.02)
                half = max(half, min(h - SKIRT_CLEAR, z_up * reach))
                flat = min(flat, half / (z_up * reach))
                rise = max(rise, half - (h - SKIRT_CLEAR))
            if hug:
                flat *= hug.get(name, hug.get(bone, 1.0))
            pose[name] = (Quaternion(), R.inverted() @ Vector((0.0, 0.0, rise)))
            pose[name + ':scale'] = (Quaternion(), Vector((1.0, 1.0, flat)))
    return pose


def carried(rest, P, point):
    """Where a point of the rest pose is, carried by the right hand."""
    return P['hand.r'] @ (rest['hand.r'][0].inverted() @ point)


def lamp_to(rest, pose, at=None, yaw=0.0, tilt=None):
    """The lamp upright with its bail's top at `at`, turned `yaw` radians about the vertical (None: on its
    hook at her right hip, hanging plumb whatever the hips do). `tilt`: a further turn about the bail's top."""
    P = S.fk(rest, pose)
    if at is None:
        at = P['hips'] @ (rest['hips'][0].inverted() @ HOOK)
    turn = Matrix.Rotation(yaw, 4, 'Z')
    if tilt is not None:
        turn = tilt.to_matrix().to_4x4() @ turn
    placed = Matrix.Translation(at) @ turn @ Matrix.Translation(-HOOK)
    local = S.base(rest, P, 'Lamp').inverted() @ (placed @ rest['Lamp'][0])
    pose['Lamp'] = (local.to_quaternion(), local.to_translation())
    pose['LampLight'] = (Quaternion(), Vector())


def grip(rest, P):
    """Where the lamp's bail lies in her right hand, and the way its bar runs (the knuckles' line)."""
    along, down = HAND.get('grip', (0.075, -0.035))
    at = carried(rest, P, Vector((-(WRIST + along), SHOULDER.y, SHOULDER.z + down)))
    bar = (P['hand.r'] @ rest['hand.r'][0].inverted()).to_3x3() @ Vector((0.0, 1.0, 0.0))
    return at, bar


def lamp_in_hand(rest, pose, sway=None):
    P = S.fk(rest, pose)
    at, bar = grip(rest, P)
    flat = Vector((bar.x, bar.y, 0.0))
    yaw = math.atan2(flat.y, flat.x) if flat.length > 0.3 else 0.0
    lamp_to(rest, pose, at + Vector((0.0, 0.0, 0.004)), yaw, sway)


def palm_toward(rest, pose, n, want):
    """Turn the hand about the forearm's line so its palm looks as nearly along `want` as it can."""
    P = S.fk(rest, pose)
    m = P['hand.' + n]
    axis = (m.to_3x3() @ Vector((0.0, 1.0, 0.0))).normalized()
    palm = (m @ rest['hand.' + n][0].inverted()).to_3x3() @ Vector((0.0, 0.0, -1.0))
    a = palm - axis * palm.dot(axis)
    b = want - axis * want.dot(axis)
    if a.length < 1e-4 or b.length < 1e-4:
        return
    ang = a.angle(b) * (1.0 if a.cross(b).dot(axis) > 0 else -1.0)
    S.turn(rest, pose, 'hand.' + n, axis, math.degrees(ang))


def stand(rest):
    """Standing, the lamp by her side: for looking at the model."""
    pose = blank(rest)
    P = S.fk(rest, pose)
    for n, s in (('l', 1), ('r', -1)):
        sh = P['upperarm.' + n].to_translation()
        S.solve_arm(rest, pose, P, n, sh + (Vector((0.075, -0.05, -0.48)) if s > 0 else LAMP_ARM), Vector((0.3 * s, 1.0, 0.1)))
    lamp_in_hand(rest, pose)
    return pose


def move_hips(rest, pose, at):
    """Put the hips' joint at `at` (armature space), their turn left as it is."""
    m = S.base(rest, S.fk(rest, pose), 'hips')
    pose['hips'] = (pose['hips'][0], m.to_3x3().inverted() @ (at - m.to_translation()))


def ramp(u, a, b):
    return smooth((u - a) / (b - a))


def swell(u):
    """0 at both ends of a loop and 1 in its middle, with no kink at the seam."""
    return 0.5 - 0.5 * math.cos(2.0 * math.pi * u)


# Where her right hand carries the lamp, from the shoulder: out from the skirt and a little forward (the
# broadest of them has 2 cm more hip than the first).
LAMP_ARM = Vector((-0.140, -0.110, -0.436))
ELBOW = {'l': Vector((0.35, 1.0, -0.15)), 'r': Vector((-0.35, 1.0, -0.15))}
X_AXIS, Y_AXIS, Z_AXIS = Vector((1.0, 0.0, 0.0)), Vector((0.0, 1.0, 0.0)), Vector((0.0, 0.0, 1.0))
# The kneel, against her root (the game stands her so): she steps forward onto her right foot and goes down
# on her left knee. The lamp is set down at her right. Her hands come together before her, over her right
# knee: where a wounded man's near side is when she kneels by him, and where they rest in the vigil.
KNEEL = dict(hips=Vector((0.0, -0.16, 0.27)), ankle_r=Vector((-0.115, -0.52, 0.08)), ankle_l=Vector((0.10, 0.04, 0.17)),
             spine=20.0, chest=14.0, lean=0.0, head=12.0,
             hand_l=Vector((0.035, -0.615, 0.675)), hand_r=Vector((-0.045, -0.600, 0.650)))
LAMP_SPOT = Vector((-0.33, -0.47, 0.0))          # where its base stands on the ground
SET_DOWN = 0.64                                  # the share of Kneel at which the lamp touches the ground
# The drag, against her root: both hands on the man's collar, where build_soldier_rig.py's DragWalk holds it
# and where its WoundedDragged has it (0.52 m before her, as high as a man lying on his pack has his collar).
COLLAR = Vector((0.0, -S.DRAG_REACH, S.DRAG_UP))
COLLAR_HALF = 0.13


class Motion:
    """Her clips. Legs, hips and trunk come from KayKit where it has the motion; the rest is written here."""

    def __init__(self, src, rest, clips):
        self.src, self.rest, self.clips = src, rest, clips
        self.memo = {}
        self.chest0 = rest['chest'][0].to_quaternion()

    # ---- pieces
    def source(self, name, u, hips=(1.0, 1.0, 1.0), trunk=1.0, forward=1.0, lift=1.0, across=1.0, ground=False, sink=0.0):
        """KayKit's `name` at `u`: hips and trunk as they are (the hips' travel scaled, then by `hips` along
        x, y, z; the trunk's turns by `trunk`), the legs solved to its ankles (the step scaled by `forward`,
        the feet's rise by `lift`, the stance's width by `across`; `ground`: both feet lowered by what the
        lower one stands off the ground; `sink`: the hips lowered, for a longer step to reach). Arms are left for the caller. Returns the pose and where each
        ankle was sent."""
        clip = self.clips[name]
        raw = {b: (clip.rot(b, u), clip.loc(b, u) if b in ('root', 'hips') else Vector()) for b in S.BONES}
        pose = blank(self.rest)
        for b in ('root', 'hips', 'spine', 'chest', 'head'):
            q = raw[b][0] if (trunk == 1.0 or b in ('root', 'hips')) else Quaternion().slerp(raw[b][0], trunk)
            pose[b] = (q, raw[b][1] * K)
        home = self.rest['hips'][0].to_translation()
        off = S.fk(self.rest, pose)['hips'].to_translation() - home
        move_hips(self.rest, pose, home + Vector((off.x * hips[0], off.y * hips[1], off.z * hips[2] - sink)))
        Ps = S.fk(self.src, raw)
        feet = {}
        for n in ('l', 'r'):
            a = Ps['foot.' + n].to_translation()
            off = a - self.src['foot.' + n][0].to_translation()
            o = self.rest['foot.' + n][0].to_translation()
            toe = (Ps['toes.' + n].to_translation().z - self.src['toes.' + n][0].to_translation().z) * K * lift
            heading = (Ps['foot.' + n].to_quaternion() @ self.src['foot.' + n][0].to_quaternion().inverted()) @ Vector((0.0, -1.0, 0.0))
            knee = Ps['lowerleg.' + n].to_translation() - (Ps['upperleg.' + n].to_translation() + a) * 0.5 + Vector((0.0, -0.05, 0.0))
            feet[n] = (Vector((o.x + off.x * K * across, o.y + off.y * K * forward, o.z + max(0.0, off.z * K * lift))), max(0.0, toe), knee,
                       math.atan2(heading.x, -heading.y))
        if ground:                                     # one sole always down: KayKit's walks leave the ground between steps
            o = self.rest['foot.l'][0].to_translation().z
            up = min(min(f[0].z - o, f[1]) for f in feet.values())
            feet = {n: (f[0] - Vector((0.0, 0.0, up)), f[1] - up, f[2], f[3]) for n, f in feet.items()}
        self.legs(pose, feet)
        return pose, {n: feet[n][0] for n in feet}

    def legs(self, pose, feet):
        """`feet`: side -> (ankle, the toes' rise off the ground, the way the knee points, the foot's turn out)."""
        for n, (ankle, toe, knee, yaw) in feet.items():
            got = S.solve_leg(self.rest, pose, n, ankle, knee)
            self.foot(pose, n, got.z - self.rest['foot.' + n][0].to_translation().z, toe, yaw)

    def foot(self, pose, n, heel, toe, yaw):
        """The foot pitched so its toes are `toe` off the ground with the ankle `heel` above where it
        stands: flat while both are down, the heel rising over toes that stay. The shoe's front (the
        toes' bone) lies flat as long as the toes are down."""
        drop, reach_ = 0.06, 0.14                      # the toes' bone under and before the ankle
        toe = min(toe, heel + 0.02)
        full = math.hypot(drop, reach_)
        pitch = math.atan2(reach_, drop) - math.acos(max(-1.0, min(1.0, (drop + heel - toe) / full)))
        turn = Quaternion(Z_AXIS, yaw)
        S.face(self.rest, pose, 'foot.' + n, turn @ Quaternion(X_AXIS, pitch))
        S.face(self.rest, pose, 'toes.' + n, turn @ Quaternion(X_AXIS, pitch * smooth(toe / 0.04)))

    def reach(self, pose, side, at, pole=None):
        S.solve_arm(self.rest, pose, S.fk(self.rest, pose), side, at, pole if pole is not None else ELBOW[side])

    def reach_grip(self, pose, at, pole=None):
        """The right arm solved so the lamp's bail, in her fingers, is at `at`."""
        d = Vector((0.0, 0.0, 0.09))
        for _ in range(3):
            self.reach(pose, 'r', at + d, pole)
            got, _bar = grip(self.rest, S.fk(self.rest, pose))
            d += at - got

    def with_chest(self, pose, point, follow=1.0):
        """A point of the rest pose carried by the chest (wholly, or `follow` of its turn)."""
        P = S.fk(self.rest, pose)
        chest = P['chest']
        rel = self.rest['chest'][0].inverted() @ point
        turn = Quaternion().slerp(chest.to_quaternion() @ self.chest0.inverted(), follow)
        return chest.to_translation() + turn @ (self.chest0 @ rel)

    def lamp_arm(self, pose, sway=0.0, swing=0.0):
        """The lamp carried by her side: the right hand hangs from the shoulder, out from the skirt."""
        P = S.fk(self.rest, pose)
        self.reach(pose, 'r', P['upperarm.r'].to_translation() + LAMP_ARM + Vector((0.0, -swing, 0.0)))
        lamp_in_hand(self.rest, pose, Quaternion(X_AXIS, math.radians(sway)) if sway else None)

    def on_breast(self, pose):
        """Her left hand at the satchel's strap on her breast."""
        at = self.with_chest(pose, BREAST)
        self.reach(pose, 'l', at, Vector((0.9, 0.5, -0.5)))

    # ---- the clips
    def idle(self, u):
        pose, _ = self.source('Idle_A', u, across=0.6)
        self.on_breast(pose)
        self.lamp_arm(pose)
        return pose

    def idle_lamp_up(self, u):
        """The lamp held up before her breast, her left hand under it: vespers, and the camp at night."""
        pose, _ = self.source('Idle_A', u, across=0.6)
        at = self.with_chest(pose, Vector((-0.085, -0.335, 1.365)), 0.5)
        self.reach_grip(pose, at, Vector((-0.8, 0.3, -0.6)))
        palm_toward(self.rest, pose, 'r', Vector((0.0, 0.0, -1.0)))
        self.reach_grip(pose, at, Vector((-0.8, 0.3, -0.6)))
        P = S.fk(self.rest, pose)
        got, _bar = grip(self.rest, P)
        lamp_in_hand(self.rest, pose)
        self.reach(pose, 'l', got + Vector((0.075, 0.035, -LAMP_FOOT - 0.045)), Vector((0.9, 0.4, -0.6)))
        palm_toward(self.rest, pose, 'l', Vector((-0.3, 0.0, 1.0)))
        return pose

    def walk(self, u):
        pose, want = self.source('Walking_A', u, hips=(0.6, 1.0, 0.45), trunk=0.7, forward=WALK_STEP, lift=0.27, across=0.6, ground=True, sink=0.014)
        # the free arm swings against the leg of its side
        ahead = -(want['r'].y - self.rest['foot.r'][0].to_translation().y) / (0.215 * K * WALK_STEP)
        a = math.radians(20.0) * max(-1.0, min(1.0, ahead))
        P = S.fk(self.rest, pose)
        self.reach(pose, 'l', P['upperarm.l'].to_translation() + Vector((0.10, -0.47 * math.sin(a) - 0.03, -0.46 * math.cos(a))))
        self.lamp_arm(pose, sway=4.0 * math.sin(4.0 * math.pi * u), swing=0.02 * math.sin(2.0 * math.pi * u))
        return pose

    def kneeling(self, k, lamp=None, breast=0.0):
        """The kneel from its numbers `k` (KNEEL's keys). `lamp`: where its bail's top is when it is out of
        her hand; None while she holds it, and then `k['grip']` is where she holds it."""
        rest = self.rest
        pose = blank(rest)
        move_hips(rest, pose, k['hips'])
        S.turn(rest, pose, 'spine', X_AXIS, k['spine'])
        S.turn(rest, pose, 'chest', X_AXIS, k['chest'])
        if k['lean']:
            S.turn(rest, pose, 'chest', Y_AXIS, k['lean'])
        S.turn(rest, pose, 'head', X_AXIS, k['head'])
        home = rest['foot.l'][0].to_translation().z
        self.legs(pose, {'r': (k['ankle_r'], max(0.0, k['ankle_r'].z - home), Vector((0.0, -1.0, 0.6)), 0.0),
                         'l': (k['ankle_l'], 0.0, Vector((0.0, -1.0, -0.2)), 0.0)})        # the left foot stays on its toes
        left = k['hand_l'] if breast <= 0.0 else k['hand_l'].lerp(self.with_chest(pose, BREAST), breast) + Vector((0.0, -0.08, 0.05)) * math.sin(math.pi * breast)
        self.reach(pose, 'l', left, Vector((0.8, 0.5, -0.3)).lerp(Vector((0.9, 0.5, -0.5)), breast))
        if lamp is None:
            self.reach_grip(pose, k['grip'], Vector((-0.8, 0.5, -0.3)))
            lamp_in_hand(rest, pose)
        else:
            self.reach(pose, 'r', k['hand_r'], Vector((-0.8, 0.5, -0.3)))
            lamp_to(rest, pose, lamp)
        return pose

    def standing_numbers(self):
        """Idle's first frame as the kneel's numbers, to start the kneel from."""
        if 'stand' not in self.memo:
            pose = self.idle(0.0)
            P = S.fk(self.rest, pose)
            self.memo['stand'] = (pose, dict(
                hips=P['hips'].to_translation(), ankle_r=P['foot.r'].to_translation(), ankle_l=P['foot.l'].to_translation(),
                spine=0.0, chest=0.0, lean=0.0, head=0.0, hand_l=P['hand.l'].to_translation(), hand_r=P['hand.r'].to_translation(),
                grip=grip(self.rest, P)[0]))
        return self.memo['stand']

    def kneel(self, u):
        """Down on her left knee; on the way she bows to set the lamp on the ground at her right."""
        idle0, a = self.standing_numbers()
        b = KNEEL
        spot = LAMP_SPOT + Vector((0.0, 0.0, LAMP_FOOT))
        k = {}
        down = ramp(u, 0.04, 0.56)
        k['hips'] = a['hips'].lerp(b['hips'], down)
        step = ramp(u, 0.04, 0.36)
        k['ankle_r'] = a['ankle_r'].lerp(b['ankle_r'], step) + Vector((0.0, 0.0, 0.07 * math.sin(math.pi * step)))
        k['ankle_l'] = a['ankle_l'].lerp(b['ankle_l'], ramp(u, 0.14, 0.58))
        bow = ramp(u, 0.30, SET_DOWN - 0.04) * (1.0 - ramp(u, SET_DOWN + 0.04, 0.98))
        k['spine'] = b['spine'] * ramp(u, 0.10, 0.55) + 15.0 * bow
        k['chest'] = b['chest'] * ramp(u, 0.10, 0.55) + 17.0 * bow
        k['lean'] = -13.0 * bow
        k['head'] = b['head'] * ramp(u, 0.45, 1.0)
        k['hand_l'] = b['hand_l']
        breast = 1.0 - ramp(u, 0.34, 0.96)                    # the left hand leaves her breast for its place before her
        if u < SET_DOWN:
            t = ramp(u, 0.08, SET_DOWN)
            # the lamp goes down with her: beside her as she stood, then out to its place on the ground
            beside = Vector((a['grip'].x, k['hips'].y + (a['grip'].y - a['hips'].y), a['grip'].z + (k['hips'].z - a['hips'].z) * 0.9))
            k['grip'] = beside.lerp(spot, ramp(u, 0.30, SET_DOWN)) + Vector((-0.035, 0.0, 0.0)) * math.sin(math.pi * t)     # out to its place only as she bows over it
            pose = self.kneeling(k, breast=breast)
        else:
            over = spot + Vector((0.0, 0.0, 0.085))          # her wrist as she lets go
            k['hand_r'] = over.lerp(b['hand_r'], ramp(u, SET_DOWN, 0.97)) + Vector((0.0, 0.0, 0.05)) * math.sin(math.pi * ramp(u, SET_DOWN, 0.97))
            pose = self.kneeling(k, lamp=spot, breast=breast)
        return S.mix(idle0, pose, ramp(u, 0.0, 0.14)) if u < 0.14 else pose

    def knelt(self, head=0.0, spine=0.0, hand_l=Vector(), hand_r=Vector()):
        k = dict(KNEEL)
        k['head'] += head
        k['spine'] += spine
        k['hand_l'] = k['hand_l'] + hand_l
        k['hand_r'] = k['hand_r'] + hand_r
        return self.kneeling(k, lamp=LAMP_SPOT + Vector((0.0, 0.0, LAMP_FOOT)))

    def comfort(self, u):
        """Kneeling by him: her hands on him, one going to his shoulder and back; she looks to his face and
        bows again. No hand to his forehead (that is the last light) and nothing a surgeon does."""
        s = swell(u)
        slow = swell(min(1.0, u * 1.25))                      # the left hand is back before the loop's end
        return self.knelt(head=-11.0 * s, spine=-2.0 * s + 0.8 * math.sin(4.0 * math.pi * u),
                          hand_l=Vector((0.10, -0.075, -0.015)) * slow + Vector((0.0, 0.0, 0.035)) * math.sin(math.pi * slow) * (1.0 - slow) * 2.0,
                          hand_r=Vector((0.0, 0.0, -0.008)) * math.sin(4.0 * math.pi * u))

    def vigil(self, u):
        """The Night of the Quenching: kneeling, her hands together before her, her head bowed."""
        return self.knelt(head=9.0 * swell(u), spine=0.9 * math.sin(4.0 * math.pi * u) + 1.5 * swell(u))

    def drag(self, u):
        """Walking backwards, bent, both hands on the man's collar: the hips and the trunk are KayKit's
        crouch played backwards, a little lower and further over him; the steps are written out
        (build_soldier_rig.steps), short and always with a foot down. The lamp hangs at her hip."""
        rest = self.rest
        clip = self.clips['Crouching']
        v = 1.0 - u
        pose = blank(rest)
        for b in ('hips', 'spine', 'chest', 'head'):
            pose[b] = (clip.rot(b, v), clip.loc(b, v) * K if b == 'hips' else Vector())
        at = S.fk(rest, pose)['hips'].to_translation()
        bob = at.z - (rest['hips'][0].to_translation().z - 0.185)          # KayKit's crouch about its own middle height
        move_hips(rest, pose, Vector((at.x * 0.5, DRAG_HIPS[0], DRAG_HIPS[1] + 0.5 * bob)))
        S.turn(rest, pose, 'hips', X_AXIS, DRAG_BEND[0])
        S.turn(rest, pose, 'spine', X_AXIS, DRAG_BEND[1])
        S.turn(rest, pose, 'head', X_AXIS, -38.0)
        feet = {}
        for n, (ankle, swing) in S.steps(rest, u, DRAG_STEP, 0.07, DRAG_DUTY, DRAG_FEET).items():
            s_ = 1.0 if n == 'l' else -1.0
            heel = ankle.z - rest['foot.' + n][0].to_translation().z
            feet[n] = (ankle + Vector((0.035 * s_, 0.0, 0.0)), heel * 0.7, Vector((0.12 * s_, -1.0, 0.35)), math.radians(10.0) * s_)
        self.legs(pose, feet)
        heave = 0.012 * math.sin(4.0 * math.pi * u)
        for n, s_ in (('l', 1), ('r', -1)):
            self.reach(pose, n, COLLAR + Vector((COLLAR_HALF * s_, 0.0, heave)), Vector((0.8 * s_, 0.5, 0.1)))
        lamp_to(rest, pose, None, 0.0, Quaternion(Y_AXIS, math.radians(4.0 * math.sin(4.0 * math.pi * u + 0.8))))
        return pose

    def hit(self, u):
        pose, _ = self.source('Hit_A', u, hips=(1.0, 0.6, 1.0), across=0.6)
        k = math.sin(math.pi * min(1.0, u * 1.6)) ** 2
        at = self.with_chest(pose, BREAST).lerp(self.with_chest(pose, Vector((0.10, -0.20, 1.28))), k)
        self.reach(pose, 'l', at, Vector((0.9, 0.5, -0.5)))
        self.lamp_arm(pose, sway=-9.0 * math.sin(math.pi * min(1.0, u * 1.3)) * (1.0 - u), swing=-0.05 * k)
        return pose

    def fall(self, u):
        """Backwards onto her back (KayKit's Death_A), her legs sliding out; the lamp leaves her hand, drops
        and tips over beside her. The end is held: the game leaves her lying in it."""
        rest = self.rest
        t = min(1.0, u / FALL_DONE)
        pose, want = self.source('Death_A', t, across=0.6, lift=0.3)
        late = ramp(t, 0.35, 0.95)
        home = rest['hips'][0].to_translation()
        hips = S.fk(rest, pose)['hips'].to_translation()
        if hips.z > home.z:                                   # KayKit's mannequin is blown off its feet
            move_hips(rest, pose, Vector((hips.x, hips.y, home.z + (hips.z - home.z) * 0.2)))
        # the trunk comes to rest flat, the head back on the ground
        P = S.fk(rest, pose)
        hips = P['hips'].to_translation()
        move_hips(rest, pose, Vector((hips.x, hips.y, hips.z + (FALL_HIPS - hips.z) * ramp(t, 0.45, 0.9))))
        S.turn(rest, pose, 'spine', X_AXIS, -FALL_FLAT[0] * late)
        S.turn(rest, pose, 'chest', X_AXIS, -FALL_FLAT[1] * late)
        S.turn(rest, pose, 'head', X_AXIS, -FALL_FLAT[2] * late)
        S.turn(rest, pose, 'head', Y_AXIS, 14.0 * late)
        # the legs slide out along the ground, the left knee a little up
        P = S.fk(rest, pose)
        hips = P['hips'].to_translation()
        for n, s, far, up, out in (('l', 1, 0.66, 0.0, 0.10), ('r', -1, 0.76, 0.0, 0.04)):
            end = Vector((HEADS['foot.' + n][0] + out * s, hips.y - far, 0.105 + up))
            S.solve_leg(rest, pose, n, want[n].lerp(end, late), Vector((0.25 * s, -0.3, 1.0)))
            pose['toes.' + n] = (Quaternion(), Vector())
            S.face(rest, pose, 'foot.' + n, Quaternion(X_AXIS, math.radians(-62.0 * late)) @ Quaternion(Z_AXIS, math.radians(24.0 * s * late)))
        # the arms: thrown out as she goes, then lying beside her
        P = S.fk(rest, pose)
        for n, s in (('l', 1), ('r', -1)):
            sh = P['upperarm.' + n].to_translation()
            thrown = sh + Vector((0.30 * s, -0.24, -0.16))
            lying = Vector((sh.x + (0.31 if s > 0 else 0.30) * s, sh.y - (0.26 if s > 0 else 0.20), 0.075))
            first = (P['upperarm.' + n].to_translation() + (Vector((0.075, -0.05, -0.48)) if s > 0 else LAMP_ARM))
            at = first.lerp(thrown, ramp(t, 0.0, 0.35)).lerp(lying, ramp(t, 0.40, 0.92))
            self.reach(pose, n, at, Vector((0.6 * s, 0.2, -0.8)))
        # the lamp
        P = S.fk(rest, pose)
        held, bar = grip(rest, P)
        yaw = math.atan2(bar.y, bar.x)
        if t <= FALL_RELEASE:
            lamp_in_hand(rest, pose)
        else:
            if 'let go' not in self.memo:
                p0 = self.fall(FALL_RELEASE * FALL_DONE)
                P0 = S.fk(rest, p0)
                g0, b0 = grip(rest, P0)
                self.memo['let go'] = (g0, math.atan2(b0.y, b0.x))
            g0, yaw0 = self.memo['let go']
            secs = (t - FALL_RELEASE) * FALL_DONE * CLIP_SECONDS['Fall']
            drop = 0.5 * 9.81 * secs * secs
            lying = 0.068                                   # the bail's top above the ground when the lamp lies on its side
            tip = ramp(g0.z - drop, 0.36, 0.20)             # it goes over as it nears the ground
            z = max(g0.z - drop, LAMP_FOOT * (1.0 - tip) + lying * tip)
            at = Vector((g0.x - 0.10 * ramp(secs, 0.0, 0.35), g0.y + 0.05 * ramp(secs, 0.0, 0.35), z))
            lamp_to(rest, pose, at, yaw0, Quaternion(Y_AXIS, math.radians(90.0 * tip)))
        return pose

    def at(self, name, u):
        pose = {'Idle': self.idle, 'IdleLampUp': self.idle_lamp_up, 'Walk': self.walk, 'Kneel': self.kneel, 'Comfort': self.comfort,
                'Vigil': self.vigil, 'Rise': lambda v: self.kneel(1.0 - v), 'Drag': self.drag, 'Hit': self.hit, 'Fall': self.fall}[name](u)
        # the cloth pressed to her legs where she is folded up
        down = {'Kneel': ramp(u, 0.2, 0.7), 'Rise': ramp(1.0 - u, 0.2, 0.7), 'Comfort': 1.0, 'Vigil': 1.0}.get(name, 0.0)
        hug = {'skirt_thigh': 1.0 - 0.25 * down, 'skirt_shin.r': 1.0 - 0.25 * down} if down else {'skirt_thigh': 0.7, 'skirt_shin': 0.6} if name == 'Drag' else None
        return drape(self.rest, pose, hug)


# Clip, seconds, loops. Kneel's last pose is Comfort's, Vigil's and Rise's first; Rise ends in Idle's first.
CLIPS = [('Idle', 2.4, True), ('IdleLampUp', 2.4, True), ('Walk', 1.0667, True), ('Kneel', 1.2, False), ('Comfort', 4.0, True),
         ('Rise', 1.2, False), ('Drag', S.DRAG_SECONDS, True), ('Hit', 0.6667, False), ('Fall', 1.2, False), ('Vigil', 4.0, True)]
CLIP_SECONDS = {name: seconds for name, seconds, _ in CLIPS}
WALK_STEP = 1.25            # her step against KayKit's, both scaled to her legs
DRAG_STEP = 0.50            # metres a step in the drag
DRAG_DUTY = 0.55            # the share of the cycle a foot stands
DRAG_FEET = 0.08            # where the middle of her steps is, against her root (she leans back from the load)
DRAG_HIPS = (0.21, 0.47)    # her hips in the drag: behind her root, and their height
DRAG_BEND = (14.0, 30.0)    # degrees her hips and her spine bend beyond the crouch
FALL_DONE = 0.80            # the share of Fall after which she lies still
FALL_RELEASE = 0.14         # the share of the fall at which the lamp leaves her hand
FALL_HIPS = 0.158           # her hips' joint above the ground, lying on her back (the broadest's alb is that deep behind)
FALL_FLAT = (0.0, 6.0, 4.0)  # degrees the spine, chest and head give back at the end, to lie flat
BREAST = Vector((0.105, -0.150, 1.145))   # her left wrist when the hand is on the strap (clear of the broadest build)


# ------------------------------------------------------------ the picture
VIEWS = {'front': (25.0, 30.0), 'side': (80.0, 30.0), 'back': (155.0, 30.0), 'rts': (25.0, 50.0), 'rtsback': (155.0, 50.0), 'eye': (25.0, 8.0),
         'eyeside': (88.0, 6.0)}


def stage(ground=(0.20, 0.17, 0.13)):
    scene = bpy.context.scene
    bpy.ops.mesh.primitive_plane_add(size=200.0, location=(0.0, 0.0, 0.0))
    mat = bpy.data.materials.new('ground')
    mat.use_nodes = True
    mat.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*ground, 1.0)
    mat.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = 0.95
    bpy.context.active_object.data.materials.append(mat)
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
    sun.data.energy = 3.0
    sun.data.angle = math.radians(3.0)
    scene.collection.objects.link(sun)
    world = bpy.data.worlds.new('w')
    world.use_nodes = True
    world.node_tree.nodes['Background'].inputs[0].default_value = (0.5, 0.55, 0.65, 1.0)
    scene.world = world
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    cam.data.type = 'ORTHO'
    scene.collection.objects.link(cam)
    scene.camera = cam
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 24
    return cam, sun


def shoot(cam, sun, path, yaw_deg, pitch_deg, mid, width, res):
    scene = bpy.context.scene
    y, p = math.radians(yaw_deg), math.radians(pitch_deg)
    view = Vector((math.sin(y) * math.cos(p), -math.cos(y) * math.cos(p), math.sin(p)))
    cam.location = Vector(mid) + view * 60.0
    cam.rotation_mode = 'QUATERNION'
    cam.rotation_quaternion = (-view).to_track_quat('-Z', 'Y')
    cam.data.ortho_scale = width * max(1.0, res[1] / float(res[0]))      # the scale is the picture's longer side
    sun.rotation_euler = (math.radians(50), 0.0, math.radians(35) + y)
    scene.render.resolution_x, scene.render.resolution_y = res
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


def place(arm, meshes, pose, at, turn_deg=0.0):
    """A copy of the skeleton in `pose` with copies of `meshes` on it, standing at `at`."""
    scene = bpy.context.scene
    a = arm.copy()
    scene.collection.objects.link(a)
    for m in meshes:
        c = m.copy()
        scene.collection.objects.link(c)
        c.parent = a
        c.modifiers['Armature'].object = a
        c.hide_render = False
    set_pose(a, pose)
    a.location = at
    a.rotation_mode = 'XYZ'
    a.rotation_euler = (0.0, 0.0, math.radians(turn_deg))
    return a


def sheet(arm, figures, path, view='front', columns=6, gap=1.5, row=None, tall=1.9):
    """`figures`: (label, meshes, pose). One figure a cell, labelled, seen from `view`."""
    scene = bpy.context.scene
    yaw_deg, pitch_deg = VIEWS.get(view, VIEWS['front'])
    yaw = math.radians(yaw_deg)
    row = row or 2.3 / math.sin(math.radians(max(pitch_deg, 20.0)))
    across = Vector((math.cos(yaw), math.sin(yaw), 0.0))
    back = Vector((-math.sin(yaw), math.cos(yaw), 0.0))
    cam, sun = stage()
    for i, (name, meshes, pose) in enumerate(figures):
        at = across * ((i % columns) * gap) + back * ((i // columns) * row)
        place(arm, meshes, pose, at)
        S.label(scene, name, at - back * 1.05 + Vector((0.0, 0.0, 0.02)), yaw)
    for o in scene.objects:
        if o.type == 'FONT':
            o.data.size = 0.12
    rows = (len(figures) + columns - 1) // columns
    pitch = math.radians(pitch_deg)
    mid = across * ((min(columns, len(figures)) - 1) * gap * 0.5) + back * ((rows - 1) * row * 0.5 + 0.1) + Vector((0.0, 0.0, 0.75))
    width = (min(columns, len(figures)) - 1) * gap + 2.6
    high = (rows - 1) * row * math.sin(pitch) + tall * math.cos(pitch) + 3.0 * math.sin(pitch) + 0.5
    shoot(cam, sun, path, yaw_deg, pitch_deg, mid, width, (1800, int(1800 * high / width)))


def portraits(arm, figures, path, yaw_deg=14.0, gap=0.62, tall=0.74, mid=1.50):
    """`figures`: (label, meshes, pose): head and shoulders of each, side by side, close."""
    cam, sun = stage()
    n = len(figures)
    for i, (name, meshes, pose) in enumerate(figures):
        place(arm, meshes, pose, Vector((i * gap, 0.0, 0.0)))
    px = min(2000, int(520 * n * gap / 0.62))
    shoot(cam, sun, path, yaw_deg, 6.0, ((n - 1) * gap * 0.5, 0.0, mid), n * gap + 0.05, (px, int(px * tall / (n * gap + 0.05))))


def hide(*obs):
    for o in obs:
        if o is not None:
            o.hide_render = True


# ------------------------------------------------------------ the numbers
class Skinned:
    """Her mesh as numbers, posed without Blender (the armature's own blend of at most two bones)."""

    def __init__(self, ob, rest):
        import numpy as np
        self.np = np
        me = ob.data
        n = len(me.vertices)
        self.co = np.array([tuple(v.co) + (1.0,) for v in me.vertices])
        self.bones = [g.name for g in ob.vertex_groups]
        self.idx = np.zeros((n, 2), dtype=int)
        self.wt = np.zeros((n, 2))
        for v in me.vertices:
            for k, g in enumerate(sorted(v.groups, key=lambda g: -g.weight)[:2]):
                self.idx[v.index, k] = g.group
                self.wt[v.index, k] = g.weight
        self.wt /= self.wt.sum(axis=1, keepdims=True)
        self.inv = [rest[b][0].inverted() for b in self.bones]
        parts = list(ob['parts'])
        part = me.attributes['part'].data
        slots = [m.name for m in me.materials]
        self.faces = [(tuple(p.vertices), parts[part[p.index].value], slots[p.material_index]) for p in me.polygons]
        self.rest = [v.co.copy() for v in me.vertices]

    def verts(self, pick):
        """Indices of the vertices of the faces `pick(part, slot)` takes."""
        out = set()
        for idx, part, slot in self.faces:
            if pick(part, slot):
                out.update(idx)
        return sorted(out)

    def pose(self, P):
        np = self.np
        M = np.array([np.array(P[b] @ inv) for b, inv in zip(self.bones, self.inv)])
        a = np.einsum('nij,nj->ni', M[self.idx[:, 0]], self.co) * self.wt[:, 0:1]
        b = np.einsum('nij,nj->ni', M[self.idx[:, 1]], self.co) * self.wt[:, 1:2]
        return (a + b)[:, :3]

    def tree(self, co, pick):
        """The faces `pick(part, slot, rest points)` takes, posed, to ask distances of."""
        polys = [idx for idx, part, slot in self.faces if pick(part, slot, [self.rest[i] for i in idx])]
        return BVHTree.FromPolygons([Vector(c) for c in co], polys)


def crossed(tree, a, b):
    """How far from `b` the cloth cuts the way from `a` to `b` (0: it does not)."""
    d = b - a
    hit = tree.ray_cast(a, d, d.length)
    return d.length - hit[3] if hit[0] is not None else 0.0


def leg_points(rest):
    """Points on the surface of her legs under the alb, each with its bone and the point of the leg's
    middle line it stands out from."""
    out = []
    for n, s in (('l', 1), ('r', -1)):
        x = HEADS['upperleg.' + n][0]
        for bone, z, r in (('upperleg.', 0.74, 0.066), ('upperleg.', 0.64, 0.062), ('upperleg.', 0.54, 0.056), ('lowerleg.', 0.47, 0.052),
                           ('lowerleg.', 0.40, 0.050), ('lowerleg.', 0.32, 0.046)):
            for i in range(6):
                a = math.pi * i / 3.0
                out.append((bone + n, Vector((x, 0.0, z)), Vector((x + r * math.sin(a), r * -math.cos(a), z))))
    return out


def near_line(p, a, b):
    t = max(0.0, min(1.0, (p - a).dot(b - a) / (b - a).length_squared))
    return (p - a.lerp(b, t)).length


def folded(P, bone, q):
    """Is the leg point `q` (on `bone`) inside her own body where it folds: the calf on the thigh, the thigh on the belly?"""
    n = bone[-1]
    hip, knee, ankle = (P[b + n].to_translation() for b in ('upperleg.', 'lowerleg.', 'foot.'))
    if bone.startswith('upperleg'):
        return near_line(q, knee, ankle) < 0.085 or near_line(q, P['hips'].to_translation(), P['chest'].to_translation()) < 0.15
    return near_line(q, hip, knee) < 0.10


def pose_gap(rest, a, b):
    """How far two poses are apart: the largest distance between a bone's two places, the largest angle
    between its two turns (degrees)."""
    Pa, Pb = S.fk(rest, a), S.fk(rest, b)
    far = max((Pa[k].to_translation() - Pb[k].to_translation()).length for k in rest)
    ang = max(math.degrees(Pa[k].to_quaternion().rotation_difference(Pb[k].to_quaternion()).angle) for k in rest)
    return far, min(ang, 360.0 - ang)


def frames_of(name):
    return max(2, int(round(CLIP_SECONDS[name] * FPS)))


def check(motion, rest, ob):
    """Every clip against its targets, frame by frame on the posed mesh:
      lowest      nothing under the ground (target 0.00 or above; cloth and body apart);
      sole        the lower of her soles: on the ground, within 1.5 cm, through Walk and Drag;
      reach       the hand from the shoulder over the arm's length, under 0.95; elbow: its largest step a frame;
      seam        a loop's last pose against its first, 0.000;
      lamp        its tilt (under 10 degrees, but in Fall), and how near the skirt it comes (2 cm or more);
      cloth in    how many leg points have the alb inside the leg, and how deep (target: none deeper than 1.5 cm);
                  hand and forearm, the lamp: how many of their points have the alb between them and their middle (0);
      arm-veil    the nearest a hand comes to the veil."""
    sk = Skinned(ob, rest)
    all_legs = leg_points(rest)
    soles = {n: [i for i in sk.verts(lambda part, slot: part == 'shoe') if sk.rest[i].z < 0.001 and (sk.rest[i].x > 0) == (n == 'l')] for n in 'lr'}
    hands = {n: [i for i in sk.verts(lambda part, slot: part == 'skin' and slot == SKIN) if abs(sk.rest[i].x) > 0.6 and (sk.rest[i].x > 0) == (n == 'l')] for n in 'lr'}
    lamp = sk.verts(lambda part, slot: part == 'lamp')
    ends = [i for i in sk.verts(lambda part, slot: part == 'cord') if sk.rest[i].z < 0.95]
    body = sk.verts(lambda part, slot: part in ('skin', 'eyes', 'shoe', 'dress', 'lamp', 'kit', 'flask', 'hair'))
    over2 = sum(1 for v in ob.data.vertices if len([g for g in v.groups if g.weight > 1e-4]) > 2)
    arm_len = sum(S.arm_lengths(rest, 'l'))
    print('CHECK %s: %d vertices carry more than two bones (target 0)' % (W['name'], over2))
    print('CHECK clip        s   loop  lowest cloth  body   lower sole      reach r    l  elbow   seam  lamp tilt  near skirt  cloth in: legs (deepest)  hands  lamp  arm-veil')
    speeds = {}
    for name, seconds, loops in CLIPS:
        n = frames_of(name)
        low = low_body = 9.0
        sole_lo, sole_hi = 9.0, -9.0
        reach = {'l': 0.0, 'r': 0.0}
        step = tilt = 0.0
        legs_in, legs_deep, hands_in, lamp_in = 0, 0.0, 0, 0
        lamp_skirt = arm_veil = 9.0
        elbows = None
        track = {'l': [], 'r': []}
        for i in range(n + 1):
            pose = motion.at(name, i / float(n))
            P = posed(rest, pose)
            co = sk.pose(P)
            low = min(low, float(co[:, 2].min()))
            low_body = min(low_body, float(co[body, 2].min()))
            down = {k: float(co[soles[k], 2].min()) for k in 'lr'}
            sole_lo, sole_hi = min(sole_lo, min(down.values())), max(sole_hi, min(down.values()))
            for k in 'lr':
                track[k].append((P['foot.' + k].to_translation().y, down[k]))
                reach[k] = max(reach[k], (P['hand.' + k].to_translation() - P['upperarm.' + k].to_translation()).length / arm_len)
            now = (P['lowerarm.l'].to_translation(), P['lowerarm.r'].to_translation())
            if elbows is not None:
                step = max(step, (now[0] - elbows[0]).length, (now[1] - elbows[1]).length)
            elbows = now
            axis = P['Lamp'].to_3x3() @ Vector((0.0, 1.0, 0.0))
            tilt = max(tilt, math.degrees(axis.angle(Vector((0.0, 0.0, -1.0)))))
            skirt = sk.tree(co, lambda part, slot, pts: part == 'alb')
            for bone, mid, p in all_legs:
                m = P[bone] @ rest[bone][0].inverted()
                q = m @ p
                if q.z < 0.03 or folded(P, bone, q):
                    continue                           # on the ground, or in the fold of her own knee or hip: no cloth to cut
                d = crossed(skirt, m @ mid, q)
                if d > 0.0:
                    legs_in += 1
                    legs_deep = max(legs_deep, d)
            for k in 'lr':
                wrist, elbow = P['hand.' + k].to_translation(), P['lowerarm.' + k].to_translation()
                hands_in += sum(1 for j in hands[k] if crossed(skirt, wrist, Vector(co[j])) > 0.0) + (crossed(skirt, elbow, wrist) > 0.0)
            mid = P['Lamp'] @ Vector((0.0, LAMP_BODY, 0.0))           # the middle of the panes (the bone points down)
            lamp_in += sum(1 for j in lamp if crossed(skirt, mid, Vector(co[j])) > 0.0)
            lamp_skirt = min(lamp_skirt, min(skirt.find_nearest(Vector(co[j]))[3] for j in lamp))
            veil = sk.tree(co, lambda part, slot, pts: part in ('veil', 'veil_in'))
            arm_veil = min(arm_veil, min(veil.find_nearest(Vector(co[j]))[3] for j in hands['l'] + hands['r']))
        seam = pose_gap(rest, motion.at(name, 0.0), motion.at(name, 1.0))[0] if loops else 0.0
        print('CHECK %-10s %4.2f %-5s      %6.3f %6.3f  %6.3f..%5.3f     %5.2f %5.2f  %5.3f  %5.3f  %9.1f  %10.3f  %14d (%5.3f)  %5d %5d  %8.3f' % (
            name, seconds, 'loop' if loops else 'once', low, low_body, sole_lo, sole_hi, reach['r'], reach['l'], step, seam, tilt, lamp_skirt,
            legs_in, legs_deep, hands_in, lamp_in, arm_veil))
        if name in ('Walk', 'Drag'):
            v = []
            for k in 'lr':
                for i in range(n):
                    (y0, z0), (y1, z1) = track[k][i], track[k][i + 1]
                    if z0 < 0.012 and z1 < 0.012:
                        v.append(abs(y1 - y0) * n / seconds)
            v.sort()
            speeds[name] = (v[len(v) // 2], sum(v) / len(v), 50.0 * len(v) / n)
    for name, (median, mean, share) in speeds.items():
        print('FEET  %-5s %.2f m/s over the ground while a sole is down (the mean: what the ground speed should be at speed 1; median %.2f), each foot down %2.0f%% of the %.2f s cycle' % (
            name, mean, median, share, CLIP_SECONDS[name]))
    # the joins between clips
    idle0 = motion.at('Idle', 0.0)
    for a, ua, b, ub in (('Kneel', 0.0, 'Idle', 0.0), ('Kneel', 1.0, 'Comfort', 0.0), ('Kneel', 1.0, 'Vigil', 0.0), ('Kneel', 1.0, 'Rise', 0.0),
                         ('Rise', 1.0, 'Idle', 0.0), ('Fall', FALL_DONE, 'Fall', 1.0), ('Idle', 0.0, 'IdleLampUp', 0.0), ('Idle', 0.0, 'Walk', 0.0),
                         ('Idle', 0.0, 'Hit', 0.0), ('Hit', 1.0, 'Idle', 0.0), ('Idle', 0.0, 'Fall', 0.0), ('Idle', 0.0, 'Drag', 0.0)):
        far, ang = pose_gap(rest, motion.at(a, ua), motion.at(b, ub))
        print('JOIN  %-6s %.2f to %-10s %.2f: bones up to %.3f m and %5.1f degrees apart' % (a, ua, b, ub, far, ang))
    # the lamp's setting down, and where things are in the kneel and the drag
    n = frames_of('Kneel')
    last = max(i for i in range(n + 1) if i / float(n) < SET_DOWN)
    P = S.fk(rest, motion.at('Kneel', last / float(n)))
    at = P['Lamp'].to_translation()
    print('LAMP  set down: one frame before she lets go its base is %.3f m above the ground and %.3f m from its place' % (
        at.z - LAMP_FOOT, (Vector((at.x, at.y, 0.0)) - LAMP_SPOT).length))
    P = posed(rest, motion.at('Kneel', 1.0))
    co = sk.pose(P)
    thigh = (P['upperleg.l'].to_translation(), P['lowerleg.l'].to_translation())
    inside = 0
    for j in ends:
        c = Vector(co[j])
        t = max(0.0, min(1.0, (c - thigh[0]).dot(thigh[1] - thigh[0]) / (thigh[1] - thigh[0]).length_squared))
        inside += (c - thigh[0].lerp(thigh[1], t)).length < 0.055
    print('KNEEL hands at %s and %s, hips %s, lamp %s (her root at 0, forward -Y); %d of the cord ends\' %d vertices inside the left thigh' % (
        tuple(round(v, 3) for v in P['hand.l'].to_translation()), tuple(round(v, 3) for v in P['hand.r'].to_translation()),
        tuple(round(v, 3) for v in P['hips'].to_translation()), tuple(round(v, 3) for v in LAMP_SPOT), inside, len(ends)))
    miss = 0.0
    n = frames_of('Drag')
    for i in range(n + 1):
        P = S.fk(rest, motion.at('Drag', i / float(n)))
        for k, s in (('l', 1), ('r', -1)):
            miss = max(miss, (Vector((P['hand.' + k].to_translation().x, P['hand.' + k].to_translation().y, 0.0)) - Vector((COLLAR_HALF * s, COLLAR.y, 0.0))).length)
    print('DRAG  hands hold %.2f m in front of her root, %.2f m up, %.2f m either side; they miss it by up to %.3f m across the ground' % (
        -COLLAR.y, COLLAR.z, COLLAR_HALF, miss))


# ------------------------------------------------------------ the file
def write_action(arm, motion, name):
    n = frames_of(name)
    keys, scales = {}, {}
    for i in range(n + 1):
        pose = motion.at(name, i / float(n))
        for b, (q, l) in pose.items():
            if b.endswith(':scale'):
                scales.setdefault(b[:-6], []).append(l.copy())
                continue
            k = keys.setdefault(b, ([], []))
            q = q.copy()
            if k[0] and k[0][-1].dot(q) < 0.0:
                q.negate()
            k[0].append(q)
            k[1].append(l)
    act = bpy.data.actions.new('new_' + name)          # a source action may hold the name yet
    act.use_fake_user = True
    slot = act.slots.new(id_type='OBJECT', name=arm.name)
    bag = act.layers.new('Layer').strips.new(type='KEYFRAME').channelbag(slot, ensure=True)

    def curve(path, index, group, values):
        fc = bag.fcurves.new(path, index=index, group_name=group)
        fc.keyframe_points.add(len(values))
        flat = []
        for f, v in enumerate(values):
            flat += [f, v]
        fc.keyframe_points.foreach_set('co', flat)
        for kp in fc.keyframe_points:
            kp.interpolation = 'LINEAR'
        fc.update()

    for b, (qs, ls) in keys.items():
        for i in range(4):
            curve('pose.bones["%s"].rotation_quaternion' % b, i, b, [q[i] for q in qs])
        if b in ('root', 'hips', 'Lamp') or b in SKIRT:
            for i in range(3):
                curve('pose.bones["%s"].location' % b, i, b, [l[i] for l in ls])
    for b, ks in scales.items():
        for i in range(3):
            curve('pose.bones["%s"].scale' % b, i, b, [k[i] for k in ks])
    return act, slot


def export(arm, ob, stole, motion, out_dir):
    """Like the soldiers': one palette material, colour G its index; only A's file carries the clips."""
    scene = bpy.context.scene
    scene.render.fps = FPS
    for o in (ob, stole):
        if o is not None:
            del o['parts']
            o.data.attributes.remove(o.data.attributes['part'])
            S.merge_materials(o, [m.name for m in o.data.materials])
    if stole is not None:                               # one material between them: SF_Unit's palette
        spare = stole.data.materials[0]
        stole.data.materials[0] = ob.data.materials[0]
        bpy.data.materials.remove(spare)
    source = list(bpy.data.actions)
    made = [write_action(arm, motion, name) for name, _, _ in CLIPS] if W['name'] == 'A' else []
    for a in source:
        bpy.data.actions.remove(a)
    for a, _ in made:
        a.name = a.name[len('new_'):]
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'
    if made:
        arm.animation_data_create()
        arm.animation_data.action = made[0][0]
        arm.animation_data.action_slot = made[0][1]
    bpy.ops.object.select_all(action='DESELECT')
    for o in (arm, ob, stole):
        if o is not None:
            o.select_set(True)
    bpy.context.view_layer.objects.active = arm
    os.makedirs(out_dir, exist_ok=True)
    path = os.path.join(out_dir, W['file'] + '.fbx')
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'ARMATURE', 'MESH'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y', bake_space_transform=False,
        mesh_smooth_type='FACE', use_mesh_modifiers=False, colors_type='LINEAR',
        add_leaf_bones=False, use_armature_deform_only=False,
        bake_anim=bool(made), bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_step=1.0, bake_anim_simplify_factor=1.0,
        path_mode='STRIP')
    print('EXPORTED %s  %.2f MB, %d clips, bones: %s' % (path, os.path.getsize(path) / 1e6, len(made), ' '.join(b.name for b in arm.data.bones)))


# The moments of each clip a sheet shows.
PHASES = {'Idle': (0.0,), 'IdleLampUp': (0.0,), 'Walk': (0.0, 0.25, 0.5, 0.75), 'Kneel': (0.3, 0.6, 0.8), 'Comfort': (0.0, 0.5),
          'Vigil': (0.5,), 'Rise': (0.5,), 'Drag': (0.0, 0.25, 0.5, 0.75), 'Hit': (0.3,), 'Fall': (0.25, 0.45, 1.0)}


def main():
    argv = sys.argv[sys.argv.index('--') + 1:]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    arm, actions = S.load_sources()
    arm.name = arm.data.name = 'Celebrant'
    rest_src = S.capture_rest(arm)
    fit(arm)
    rest = S.capture_rest(arm)
    clips = {name: S.Clip(a) for name, a in actions.items()}
    motion = Motion(rest_src, rest, clips)
    who = [a for a in argv[1:] if a in WOMEN]
    view = ([a for a in argv[1:] if a in VIEWS or a in ('face', 'turn', 'faces', 'lineup', 'body')] or ['front'])[0]
    named = [a for a in argv[1:] if a in CLIP_SECONDS]
    if argv[0] == 'preview':
        out = os.path.abspath(argv[1])
        if view in ('faces', 'lineup'):
            figs = []
            for name in (who or list(WOMEN)):
                ob, stole = build(arm, name)
                hide(ob, stole)
                figs.append((name, [ob] + ([stole] if stole and 'stole' in argv else []), motion.at(named[0], 0.0) if named else stand(rest)))
            hide(arm)
            if view == 'faces':
                portraits(arm, figs, out, gap=0.40, tall=0.44, mid=1.59)
            else:
                sheet(arm, figs, out, 'rts' if 'rts' in argv else 'front', columns=5, gap=1.0)
            return
        ob, stole = build(arm, who[0] if who else 'A')
        hide(arm, ob, stole)
        meshes = [ob] + ([stole] if stole and 'stole' in argv else [])
        if view == 'face':
            portraits(arm, [('a', meshes, stand(rest)), ('b', meshes, stand(rest))], out, 14.0, gap=0.36, tall=0.40, mid=1.60)
        elif view in ('body', 'turn'):
            cam, sun = stage()
            pose = motion.at(named[0], float(argv[-1]) if argv[-1].replace('.', '').isdigit() else 0.0) if named else stand(rest)
            for i, t in enumerate((0.0, -55.0, -125.0, 180.0, 90.0)):
                place(arm, meshes, pose, Vector((i * 1.0, 0.0, 0.0)), t)
            if view == 'body':
                shoot(cam, sun, out, 0.0, 8.0, (2.0, 0.0, 0.88), 5.2, (2000, 800))
            else:
                shoot(cam, sun, out, 0.0, 50.0, (2.0, 0.0, 0.7), 5.2, (2000, 900))
        elif named and len(named) == 1:
            n = 8
            sheet(arm, [('%s %.2f' % (named[0], i / float(n)), meshes, motion.at(named[0], i / float(n))) for i in range(n)], out, view, columns=8, gap=1.75)
        else:
            figs = []
            for name, _, _ in CLIPS:
                if named and name not in named:
                    continue
                for u in PHASES[name]:
                    figs.append(('%s %.2f' % (name, u), meshes, motion.at(name, u)))
            sheet(arm, figs, out, view, columns=6, gap=1.9)

    elif argv[0] == 'check':
        ob, stole = build(arm, who[0] if who else 'A')
        check(motion, rest, ob)
    elif argv[0] == 'export':
        ob, stole = build(arm, who[0] if who else 'A')
        export(arm, ob, stole, motion, os.path.abspath(argv[1]))


if __name__ == '__main__':
    main()
