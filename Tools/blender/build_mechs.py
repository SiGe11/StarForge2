"""build_mechs.py -- the Mech kit: the modular parts every Mech is assembled from.

    Blender --background --factory-startup --python Tools/blender/build_mechs.py -- <out_dir> [<blend_path>]

Same authoring rules as build_models.py (game space, +Y up, +Z forward, the
house palette, bevels on every silhouette edge) and the same exporter
(export_fbx.py), but its own entry point: it writes only the SF_MECH_*.fbx files
and Assets/StarForge/Art/Models/mechs.json, so the rest of the models are not re-exported (the FBX
writer changes every file byte for byte).

A Mech is a locomotion module, a frame on its waist and weapons on the frame's
mounts; the game assembles them at runtime (View/MechView) and the Mech Bay's
upgrades switch on extra parts in the frame (armour plates, the uplink dish).

    MECH_LEGS_BIPED    reverse-jointed walker; groups ThighX, ShinX, FootX
    MECH_LEGS_QUAD     four-legged strider;   groups LegXY, ShinXY

The leg segments are exported side by side under the root, not nested: the FBX
writer (with bake_space_transform) mangles the transform of a grandchild -- a
shin under a thigh came into Unity turned 270 degrees and metres out of place.
MechView chains them (thigh > shin > foot) as it rigs the legs.
    MECH_TRACKS        twin track units under a skirt
    MECH_HOVER         grav skirt with four ducted fans; groups FanXY
    MECH_FRAME_LIGHT / _MEDIUM / _HEAVY
                       torsos, origin at the waist (the torso turns about it); groups
                       Plates1-3, Uplink, Mast, Emitters, Nanites, Reactive (shown when
                       the Mech has them)
    MECH_W_*           weapons, origin at the mount; arm guns point along +Z
    MECH_BAY, MECH_BAY_GUN   the Mech Bay and its tower's gun head

Points the game needs (the waist, every mount, each weapon's muzzle, the leg
joints at rest) are written to mechs.json beside the models; the prefab builder
bakes them into the MechKit asset, and MechCore/MechView read them from there.
"""

import json
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bmesh
import bpy
from mathutils import Matrix, Vector

import sf_model as S
from sf_model import Model, box, frustum, cyl, tube, sphere, ring_flat, inset, face_plate, xform, track_loop
import build_models as B
import export_fbx as E

POINTS = {}   # model name -> {point name: (x, y, z)}


def point(model, name, p):
    POINTS.setdefault(model.name, {})[name] = tuple(round(c, 4) for c in p)


def align(bm, d, at):
    """Turn a part built along +Y to run along `d`, then move its origin to `at`."""
    d = Vector(d)
    if d.length < 1e-6:
        return bm
    q = Vector((0.0, 1.0, 0.0)).rotation_difference(d.normalized())
    xform(bm, q.to_matrix().to_4x4())
    xform(bm, Matrix.Translation(Vector(at)))
    return bm


def strut(p0, p1, hw, hd, mat='armor', taper=(1.0, 1.0), bevel_w=0.04, twist=0.0):
    """A box-section member from p0 to p1: half width hw (across), half depth hd."""
    p0, p1 = Vector(p0), Vector(p1)
    L = (p1 - p0).length
    bm = frustum((0.0, 0.0, 0.0), (hw, L * 0.5, hd), top=taper, mat=mat, bevel_w=bevel_w)
    if twist:
        xform(bm, Matrix.Rotation(twist, 4, 'Y'))
    return align(bm, p1 - p0, (p0 + p1) * 0.5)


def rod(p0, p1, r0, r1=None, seg=10, mat='steel', bevel_w=0.015):
    p0, p1 = Vector(p0), Vector(p1)
    L = (p1 - p0).length
    bm = cyl((0.0, 0.0, 0.0), r0, r1 if r1 is not None else r0, L, seg, mat, axis='y', bevel_w=bevel_w)
    return align(bm, p1 - p0, p0)


def piston(m, p0, p1, r=0.09):
    """A hydraulic ram: a sleeve from p0 most of the way, a polished rod the rest."""
    p0, p1 = Vector(p0), Vector(p1)
    mid = p0.lerp(p1, 0.62)
    m.add(rod(p0, mid, r, r, 10, 'armor_dark'))
    m.add(rod(p0.lerp(p1, 0.55), p1, r * 0.55, r * 0.55, 8, 'bare', bevel_w=0.0))
    m.add(rod(p0 - (p1 - p0).normalized() * 0.05, p0 + (p1 - p0).normalized() * 0.12, r * 1.25, r * 1.25, 10, 'dark'))


def joint(m, c, r, w, mat='armor_dark', axis=(1.0, 0.0, 0.0), bolts=0):
    """A pin joint: a drum across the joint along `axis`, a plated rim and a bright pin at each end.
    Rim and pin stand 1.5 and 3 cm proud of what is under them: flush caps z-fought."""
    c, ax = Vector(c), Vector(axis).normalized()
    m.add(align(cyl((0, 0, 0), r, r, w, 16, mat, bevel_w=0.03), ax, c - ax * (w * 0.5)))
    for s in (-1, 1):
        e = c + ax * (s * w * 0.5)
        m.add(align(cyl((0, -0.03, 0), r * 0.78, r * 0.72, 0.045, 14, 'armor', bevel_w=0.0), ax * s, e))
        m.add(align(cyl((0, -0.02, 0), r * 0.42, r * 0.38, 0.05, 10, 'bare', bevel_w=0.0), ax * s, e))
        if bolts:
            u = ax.cross(Vector((0, 1, 0)) if abs(ax.y) < 0.9 else Vector((0, 0, 1))).normalized()
            v = ax.cross(u)
            for k in range(bolts):
                a = 2 * math.pi * k / bolts
                stud(m, e + ax * (s * 0.015) + (u * math.cos(a) + v * math.sin(a)) * r * 0.58, ax * s, 0.028)


# ---------------------------------------------------------------- plate armour
# The knights' plate (2026-12-15, the concept sheets 39-42): faceted castings, lames that lap, keeled
# plates. Every one is a closed solid shaded flat: at 38 degrees the exporter would smooth the facets.
def solid(verts, faces, mat, bevel_w=0.0, bevel_seg=1, angle=18.0, flat=True):
    bm = S.new_bm()
    vs = [bm.verts.new(Vector(v)) for v in verts]
    for f in faces:
        bm.faces.new([vs[i] for i in f])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.normal_update()
    S.set_mat(bm, bm.faces[:], mat)
    if bevel_w > 0:
        S.bevel(bm, bevel_w, bevel_seg, angle_limit=math.radians(angle))
        bm.normal_update()
    return S.mark_flat(bm) if flat else bm


def mirrored(bm):
    """Mirror a part across x in place (a left side's copy of a part built for the right)."""
    xform(bm, Matrix.Diagonal(Vector((-1.0, 1.0, 1.0, 1.0))))
    bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    bm.normal_update()
    return bm


def sided(bm, side):
    return bm if side > 0 else mirrored(bm)


def both(m, bm):
    """add_mirrored, keeping a flat part's copy flat (the mark is by bmesh)."""
    flat = id(bm) in S._FLAT
    c = m.add_mirrored(bm)
    if flat:
        S.mark_flat(c)
    return bm


def loft(rings, mat='armor', bevel_w=0.0, bevel_seg=1, flat=True):
    """A closed solid through rings of as many points each."""
    n = len(rings[0])
    verts = [p for r in rings for p in r]
    faces = [tuple(range(n)), tuple((len(rings) - 1) * n + i for i in range(n))]
    for k in range(len(rings) - 1):
        for i in range(n):
            j = (i + 1) % n
            faces.append((k * n + i, k * n + j, (k + 1) * n + j, (k + 1) * n + i))
    return solid(verts, faces, mat, bevel_w, bevel_seg, flat=flat)


def hull_half(y, zf, fx, fz, sx, sz, rz, bx, bz, w=1.0):
    """One level of a keeled hull, its right half: keel, front corner, side front, side rear, back corner."""
    return [Vector(p) for p in ((0, y, zf), (fx * w, y, fz), (sx * w, y, sz), (sx * w, y, rz), (bx * w, y, bz))]


def whole_ring(half):
    return half + [Vector((-p.x, p.y, p.z)) for p in reversed(half) if p.x > 1e-6]


def facet(R, i, j):
    """The quad between levels i and i+1, half-plan points j and j+1."""
    return [R[i][j], R[i][j + 1], R[i + 1][j + 1], R[i + 1][j]]


def skin(quad, margin, proud, mat, ref, sink=0.03):
    """An armour plate laid on a facet: drawn in by `margin`, `proud` of it, its edge chamfered, its foot
    `sink` inside, so nothing lies flush. `ref` is a point inside the hull (which way is out)."""
    q = [Vector(p) for p in quad]
    c = sum(q, Vector()) / len(q)
    n = Vector()
    for a, b in zip(q, q[1:] + q[:1]):
        n += (a - c).cross(b - c)
    n.normalize()
    if n.dot(c - Vector(ref)) < 0:
        n = -n
    k = len(q)

    def drawn(d):
        out = []
        for i in range(k):
            e0, e1 = (q[i - 1] - q[i]).normalized(), (q[(i + 1) % k] - q[i]).normalized()
            s = max(0.25, e0.cross(e1).length)
            out.append(q[i] + (e0 + e1) * (d / s))
        return out
    lo, hi = [p - n * sink for p in drawn(margin)], [p + n * proud for p in drawn(margin + proud * 0.6)]
    return solid(lo + hi, [tuple(range(k)), tuple(range(k, 2 * k))] + [(i, (i + 1) % k, k + (i + 1) % k, k + i) for i in range(k)], mat)


def tiles(quad, nu, nv, gap, proud, mat, ref):
    a, b, c, d = [Vector(p) for p in quad]
    out = []
    for i in range(nu):
        for j in range(nv):
            def at(u, v):
                return (a.lerp(b, u)).lerp(d.lerp(c, u), v)
            u0, u1, v0, v1 = i / nu, (i + 1) / nu, j / nv, (j + 1) / nv
            out.append(skin([at(u0, v0), at(u1, v0), at(u1, v1), at(u0, v1)], gap, proud, mat, ref))
    return out


def keel_plate(half, h, t, mat, at, normal, up=(0, 1, 0), bevel_w=0.012):
    """A plate with a ridge down its middle, as a tasset, a knee-cop or a visor: `half` is its right edge
    from top to bottom, (u, v) with u >= 0; the ridge stands `h` over its edges, `t` thick. `at` is (0, 0)'s place."""
    n = Vector(normal).normalized()
    r = Vector(up).cross(n).normalized()
    up = n.cross(r)
    U = max(u for u, _ in half)
    edge = [(u, v) for u, v in half if u > 1e-6]
    loop = [(0.0, half[0][1])] + edge + [(0.0, half[-1][1])] + [(-u, v) for u, v in reversed(edge)]
    k = len(loop)

    def w(u):
        return h * (1.0 - abs(u) / U)
    o = Vector(at)
    front = [o + r * u + up * v + n * w(u) for u, v in loop]
    back = [o + r * u + up * v + n * (w(u) - t) for u, v in loop]
    b = len(edge) + 1                # the ridge's foot
    right, left = tuple(range(0, b + 1)), tuple(range(b, k)) + (0,)
    faces = [right, left, tuple(i + k for i in right), tuple(i + k for i in left)]
    faces += [(i, (i + 1) % k, k + (i + 1) % k, k + i) for i in range(k)]
    return solid(front + back, faces, mat, bevel_w)


def shell(c, r, a0, a1, b0, b1, t, mat, nu=2, nv=6, flare=0.0):
    """A lame: a thick patch of an ellipsoid about `c`, from `a0` to `a1` degrees (0 is up, 90 out along
    +x) and `b0` to `b1` along z. `flare` stands its lower edge out."""
    c = Vector(c)

    def at(a, b, d):
        k = 1.0 + flare * (a - a0) / max(1e-6, a1 - a0)
        a, b = math.radians(a), math.radians(b)
        return c + Vector((math.sin(a) * math.cos(b) * (r[0] * k - d), math.cos(a) * math.cos(b) * (r[1] * k - d), math.sin(b) * (r[2] - d)))
    A = [a0 + (a1 - a0) * i / nu for i in range(nu + 1)]
    Bs = [b0 + (b1 - b0) * j / nv for j in range(nv + 1)]
    verts = [at(a, b, d) for d in (0.0, t) for a in A for b in Bs]
    n, half = nv + 1, (nu + 1) * (nv + 1)

    def ix(i, j, s):
        return s * half + i * n + j
    faces = []
    for s in (0, 1):
        for i in range(nu):
            for j in range(nv):
                faces.append((ix(i, j, s), ix(i + 1, j, s), ix(i + 1, j + 1, s), ix(i, j + 1, s)))
    for j in range(nv):
        faces += [(ix(0, j, 0), ix(0, j + 1, 0), ix(0, j + 1, 1), ix(0, j, 1)), (ix(nu, j, 0), ix(nu, j + 1, 0), ix(nu, j + 1, 1), ix(nu, j, 1))]
    for i in range(nu):
        faces += [(ix(i, 0, 0), ix(i + 1, 0, 0), ix(i + 1, 0, 1), ix(i, 0, 1)), (ix(i, nv, 0), ix(i + 1, nv, 0), ix(i + 1, nv, 1), ix(i, nv, 1))]
    return solid(verts, faces, mat)


def limb(p0, p1, fwd, secs, mat='armor'):
    """A cast limb from p0 to p1: an eight-sided section at each (t, half width, depth forward, depth back)."""
    p0, p1 = Vector(p0), Vector(p1)
    ax = (p1 - p0).normalized()
    q = Vector(fwd)
    q = (q - ax * q.dot(ax)).normalized()
    s = ax.cross(q)
    rings = []
    for t, hw, f, b in secs:
        o = p0.lerp(p1, t)
        c = 0.34 * min(hw, f, b)
        rings.append([o + s * x + q * y for x, y in ((hw - c, f), (hw, f - c), (hw, -b + c), (hw - c, -b), (-hw + c, -b), (-hw, -b + c), (-hw, f - c), (-hw + c, f))])
    return loft(rings, mat)


def sweep(points, r, mat='rubber', seg=6):
    """A pipe or hose: one smooth tube through `points`."""
    pts = [Vector(p) for p in points]
    rings = []
    u = None
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        if u is None:
            u = t.cross(Vector((0.31, 0.87, 0.39))).normalized()
        u = (u - t * u.dot(t)).normalized()
        v = t.cross(u)
        rings.append([p + (u * math.cos(2 * math.pi * k / seg) + v * math.sin(2 * math.pi * k / seg)) * r for k in range(seg)])
    return loft(rings, mat, flat=False)


def hose(p0, d0, p1, d1, r=0.035, mat='rubber', n=7, seg=6):
    """A slack hose that leaves p0 along d0 and comes into p1 from d1 (both scaled: how far it bows)."""
    p0, p1 = Vector(p0), Vector(p1)
    a, b = p0 + Vector(d0), p1 + Vector(d1)
    out = []
    for i in range(n + 1):
        t = i / n
        out.append(p0 * (1 - t) ** 3 + a * (3 * t * (1 - t) ** 2) + b * (3 * t * t * (1 - t)) + p1 * t ** 3)
    return sweep(out, r, mat, seg)


def stud(m, p, n, r=0.035, mat='steel'):
    """A domed rivet, its foot a centimetre inside the plate."""
    m.add(align(cyl((0, -0.01, 0), r, r * 0.6, 0.01 + r * 0.6, 6, mat, bevel_w=0.0), n, p))


def lamp(m, p, n, r=0.09, mat='glow_amber'):
    """A round lamp in a hooded housing."""
    m.add(align(tube((0, -0.10, 0), r * 1.35, r, 0.16, 10, 'dark'), n, p))
    m.add(align(cyl((0, -0.09, 0), r * 1.1, r * 1.1, 0.11, 10, mat, bevel_w=0.0), n, p))


def mount_plate(m, p, r, h):
    """The plate a top weapon stands on: a straight-walled drum whose top is at p.y, a lock ring round a bolted lid.
    (Straight: a wall that leans in meets its chamfer within the 38 degrees the exporter smooths, and the lid shades like a dome.)"""
    x, y, z = p
    m.add(cyl((x, y - h, z), r, r, h - 0.03, 18, 'steel', bevel_w=0.0))
    m.add(tube((x, y - 0.05, z), r + 0.015, r * 0.68, 0.05, 18, 'armor_dark'))
    m.add(cyl((x, y - 0.06, z), r * 0.70, r * 0.70, 0.045, 18, 'armor', bevel_w=0.0))
    for k in range(6):
        a = math.radians(60 * k + 30)
        stud(m, (x + math.cos(a) * r * 0.5, y - 0.016, z + math.sin(a) * r * 0.5), (0, 1, 0), 0.022, 'dark')


def louvres(m, c, hw, hh, n, normal=(0, 0, -1), mat='armor', frame='armor_dark'):
    """Slanted slats in a frame on an upright wall: `c` the middle of the wall's face, half width and height."""
    nz = 1.0 if normal[2] > 0 else -1.0
    c = Vector(c)
    m.add(box(c + Vector((0, 0, nz * 0.005)), (hw, hh, 0.02), 'shadowed', bevel_w=0.0))
    for s in (1, -1):
        m.add(box(c + Vector((s * (hw + 0.03), 0, nz * 0.02)), (0.035, hh + 0.06, 0.06), frame, bevel_w=0.012))
        m.add(box(c + Vector((0, s * (hh + 0.03), nz * 0.02)), (hw + 0.02, 0.035, 0.055), frame, bevel_w=0.0))
    for k in range(n):
        y = -hh + (k + 0.5) * 2 * hh / n
        sl = box((c.x, c.y + y, c.z + nz * 0.035), (hw + 0.01, hh / n * 0.80, 0.014), mat, bevel_w=0.0)
        B.rot(sl, math.radians(38) * nz, 'X', (c.x, c.y + y, c.z + nz * 0.035))
        m.add(sl)


def turntable(m, y, r, h=0.10):
    """The wing's colour round the turntable: a collar seated on its drum (a thin hoop stood off it until 2026-12-15)."""
    m.add(tube((0, y, 0), r, r - 0.16, h, 24, 'team'))


# ================================================================ locomotion
def build_legs_biped():
    """Strider: a reverse-jointed walker, a knight's harness over a machine's legs.

    The thigh runs forward and down from the hip to a knee well in front of the body, the shin back down
    to an ankle under the hip, and a three-toed foot with a heel spur spreads the weight. Lames over the
    hips, a keeled cop on each knee, rams behind each joint."""
    m = Model(40, 'MECH_LEGS_BIPED')
    waist = 5.05
    point(m, 'Waist', (0.0, waist, 0.0))

    R = [hull_half(*v) for v in ((4.04, 0.40, 0.26, 0.34, 0.40, 0.14, -0.32, 0.26, -0.46), (4.34, 0.78, 0.36, 0.64, 0.64, 0.34, -0.50, 0.42, -0.74),
                                 (4.70, 0.80, 0.46, 0.68, 0.80, 0.40, -0.56, 0.50, -0.80), (4.86, 0.66, 0.44, 0.58, 0.74, 0.34, -0.52, 0.48, -0.70))]
    core = (0, 4.5, -0.05)
    m.add(loft([whole_ring(r) for r in R], 'armor_dark', 0.03))
    both(m, skin(facet(R, 1, 1), 0.05, 0.04, 'armor', core))
    both(m, skin(facet(R, 1, 3), 0.05, 0.04, 'armor', core))
    louvres(m, (0, 4.52, -0.79), 0.34, 0.13, 4)
    m.add(cyl((0, 4.84, 0), 0.98, 0.92, 0.14, 24, 'steel', bevel_w=0.03))
    m.add(cyl((0, 4.98, 0), 0.82, 0.82, 0.07, 24, 'dark', bevel_w=0.015))
    turntable(m, 4.87, 1.05)
    # The groin plates lap downwards; between the thighs (their inner faces at 0.78), clear of both.
    for y, z, u, v, mat in ((4.02, 0.60, 0.19, 0.30, 'armor_dark'), (4.28, 0.76, 0.25, 0.26, 'armor'), (4.58, 0.78, 0.32, 0.24, 'armor_lit')):
        m.add(keel_plate([(u, v), (u, -v * 0.25), (0, -v * 1.15)], 0.09, 0.06, mat, (0, y, z), (0, 0.14, 1)))
    for y, z, u, v in ((4.08, -0.62, 0.22, 0.28), (4.30, -0.80, 0.30, 0.16)):
        m.add(keel_plate([(u, v), (u, -v * 0.3), (0, -v * 1.2)], 0.07, 0.06, 'armor', (0, y, z), (0, 0.1, -1)))
    for side in (1, -1):
        lamp(m, (0.52 * side, 4.66, 0.66), (0.45 * side, 0, 1), 0.06)

    for side, tag in ((1, 'R'), (-1, 'L')):
        H = Vector((1.12 * side, 4.50, 0.0))
        K = Vector((1.24 * side, 2.82, 0.95))
        A = Vector((1.24 * side, 0.74, -0.24))
        point(m, 'Hip' + tag, H)
        point(m, 'Knee' + tag, K)
        point(m, 'Ankle' + tag, A)

        # Hip housing on the pelvis (body): a stepped drum the thigh swings on.
        m.add(sided(cyl((0.56, 4.50, 0), 0.48, 0.48, 0.14, 16, 'armor', axis='x', bevel_w=0.03), side))
        m.add(sided(cyl((0.68, 4.50, 0), 0.40, 0.40, 0.22, 16, 'dark', axis='x', bevel_w=0.02), side))

        # ---- thigh
        m.group('Thigh' + tag, tuple(H))
        joint(m, H, 0.42, 0.54, bolts=6)
        fwd = (0, 0.5, 1)
        m.add(limb(H + Vector((0, 0.04, 0.02)), K, fwd, ((0.0, 0.24, 0.30, 0.26), (0.22, 0.31, 0.42, 0.30), (0.66, 0.29, 0.36, 0.27), (0.97, 0.22, 0.24, 0.22)), 'armor_dark'))
        ax = (K - H).normalized()
        up = -ax
        n = Vector((0, -ax.z, ax.y)) * -1.0        # square to the bone, forward and up
        # Cuisses: two keeled plates down the front, the upper lapping the lower.
        m.add(keel_plate([(0.20, 0.34), (0.27, 0.10), (0.22, -0.36), (0.0, -0.46)], 0.10, 0.07, 'armor', H.lerp(K, 0.66) + n * 0.37, n, up))
        m.add(keel_plate([(0.22, 0.34), (0.31, 0.16), (0.27, -0.26), (0.0, -0.38)], 0.11, 0.07, 'armor_lit', H.lerp(K, 0.36) + n * 0.45, n, up))
        # The side plate in the wing's colour.
        o = H.lerp(K, 0.52) + Vector((0.31 * side, 0, 0))
        m.add(keel_plate([(0.15, 0.52), (0.25, 0.34), (0.23, -0.38), (0.10, -0.54)], 0.035, 0.07, 'team', o, (side, 0, 0), up))
        for v in (0.36, -0.36):
            stud(m, o + Vector((0.03 * side, up.y * v, up.z * v)), (side, 0, 0), 0.04)
        # Hip lames, swinging with the thigh.
        for k, (a0, a1, r, mat) in enumerate(((62, 100, 0.0, 'armor_dark'), (26, 70, 0.05, 'armor'))):
            m.add(sided(shell((1.12, 4.50, 0.0), (0.40 + r, 0.50 + r, 0.48 + r), a0, a1, -58, 58, 0.05, mat, nu=2, nv=6, flare=0.05), side))
        piston(m, H + Vector((-0.20 * side, 0.22, -0.38)), K + Vector((-0.20 * side, 0.18, -0.32)), 0.09)
        piston(m, H + Vector((0.16 * side, 0.18, -0.38)), K + Vector((0.16 * side, 0.18, -0.32)), 0.07)
        m.add(hose(H + Vector((0, -0.2, -0.30)), (0, -0.25, -0.25), K + Vector((0, 0.10, -0.30)), (0, 0.3, -0.22), 0.04))

        # ---- shin
        m.group('Shin' + tag, tuple(K))
        joint(m, K, 0.33, 0.62, bolts=6)
        ax = (A - K).normalized()
        up = -ax
        n = Vector((0, -ax.z, ax.y)) * -1.0
        m.add(limb(K, A, (0, 0, 1), ((0.0, 0.20, 0.22, 0.20), (0.16, 0.24, 0.30, 0.24), (0.52, 0.21, 0.25, 0.20), (0.60, 0.16, 0.18, 0.15), (0.99, 0.14, 0.15, 0.14)), 'armor_dark'))
        # The knee-cop: a pointed shield before the joint, a fan plate outside it.
        m.add(keel_plate([(0.0, 0.46), (0.24, 0.28), (0.33, 0.0), (0.22, -0.30), (0.0, -0.44)], 0.17, 0.08, 'armor_lit', K + Vector((0, 0.06, 0.33)), (0, 0.10, 1)))
        # The greave, and the wing's colour down its outer side.
        m.add(keel_plate([(0.20, 0.50), (0.24, 0.30), (0.17, -0.52), (0.0, -0.62)], 0.09, 0.06, 'armor', K.lerp(A, 0.42) + n * 0.30, n, up))
        m.add(keel_plate([(0.12, 0.36), (0.15, 0.20), (0.11, -0.36)], 0.02, 0.06, 'team', K.lerp(A, 0.36) + Vector((0.245 * side, 0, 0)), (side, 0, 0), up))
        for dx in (-0.14, 0.14):
            piston(m, K + Vector((dx, -0.06, -0.34)), A + Vector((dx, 0.30, -0.26)), 0.07)
        m.add(limb(K + Vector((0, 0.02, -0.10)), K + Vector((0, -0.10, -0.40)), (0, 1, 0), ((0, 0.22, 0.12, 0.12), (1, 0.22, 0.10, 0.10)), 'armor_dark'))

        m.add(box(A + Vector((0, 0.32, -0.17)), (0.21, 0.055, 0.14), 'armor_dark', bevel_w=0.02))     # the rams' lower lug

        # ---- foot
        m.group('Foot' + tag, tuple(A))
        joint(m, A, 0.25, 0.46)
        m.add(limb(A + Vector((0, 0.06, 0.02)), Vector((A.x, 0.10, A.z + 0.06)), (0, 0, 1), ((0.0, 0.17, 0.16, 0.16), (0.45, 0.27, 0.28, 0.26), (1.0, 0.36, 0.38, 0.34)), 'armor_dark'))
        hub = Vector((A.x, 0.0, A.z + 0.10))
        for ang, reach in ((-27.0, 0.95), (0.0, 1.15), (27.0, 0.95), (180.0, 0.72)):
            a = math.radians(ang)
            d = Vector((math.sin(a), 0.0, math.cos(a)))
            base, tip = hub + d * 0.22, hub + d * reach
            heel = ang == 180.0
            joint(m, base + d * 0.06 + Vector((0, 0.21, 0)), 0.11, 0.30 if ang else 0.27, 'dark', axis=d.cross(Vector((0, 1, 0))))
            m.add(limb(base + Vector((0, 0.20, 0)), tip + Vector((0, 0.10, 0)), (0, 1, 0),
                       ((0.10, 0.12, 0.09, 0.10), (0.34, 0.17, 0.16, 0.12), (0.70, 0.15, 0.12, 0.10), (1.0, 0.09, 0.02, 0.08)), 'armor' if not heel else 'armor_dark'))
            m.add(limb(tip - d * 0.14 + Vector((0, 0.07, 0)), tip + d * 0.09 + Vector((0, 0.035, 0)), (0, 1, 0), ((0, 0.11, 0.07, 0.055), (1, 0.07, 0.02, 0.03)), 'steel'))
        m.group('')
    return m


def build_legs_quad():
    """Arachnid: four legs from a squat carapace, knees high, feet planted wide.

    The steadiest platform in the kit; the long spread of the legs is the silhouette, so each leg is a
    tall arch: femur up and out, tibia a long armoured spike down to a round footpad, a shield in the
    wing's colour rising over each knee."""
    m = Model(41, 'MECH_LEGS_QUAD')
    waist = 3.9
    point(m, 'Waist', (0.0, waist, 0.0))

    R = [hull_half(*v) for v in ((2.90, 0.94, 0.46, 0.90, 0.80, 0.50, -0.50, 0.46, -0.92), (3.16, 1.30, 0.58, 1.22, 1.10, 0.66, -0.66, 0.58, -1.26),
                                 (3.46, 1.26, 0.58, 1.18, 1.10, 0.64, -0.64, 0.58, -1.22), (3.72, 1.00, 0.48, 0.94, 0.90, 0.50, -0.50, 0.48, -0.98))]
    core = (0, 3.3, 0)
    m.add(loft([whole_ring(r) for r in R], 'armor_dark', 0.035))
    both(m, skin(facet(R, 2, 0), 0.04, 0.03, 'armor_lit', core))
    both(m, skin(facet(R, 2, 2), 0.04, 0.04, 'armor', core))
    both(m, skin(facet(R, 1, 2), 0.04, 0.05, 'team', core))
    both(m, skin(facet(R, 0, 2), 0.05, 0.03, 'armor', core))
    both(m, skin(facet(R, 1, 0), 0.04, 0.04, 'armor', core))
    louvres(m, (0, 3.31, -1.24), 0.42, 0.09, 3)
    for side in (1, -1):
        lamp(m, (0.36 * side, 3.06, 1.14), (0.1 * side, -0.25, 1), 0.07)
        for z in (-0.42, 0.42):
            stud(m, (1.145 * side, 3.31, z), (side, 0, 0), 0.035)
    # Belly: a sensor with its lamp.
    m.add(frustum((0, 2.80, 0), (0.62, 0.14, 0.74), top=(1.25, 1.22), mat='dark', bevel_w=0.04))
    m.add(cyl((0, 2.54, 0.4), 0.22, 0.30, 0.14, 12, 'armor', bevel_w=0.02))
    m.add(cyl((0, 2.50, 0.4), 0.14, 0.14, 0.06, 12, 'glow_amber', bevel_w=0.0))
    m.add(cyl((0, 3.70, 0), 0.94, 0.90, 0.14, 24, 'steel', bevel_w=0.03))
    m.add(cyl((0, 3.84, 0), 0.80, 0.80, 0.06, 24, 'dark', bevel_w=0.015))
    turntable(m, 3.71, 1.02)

    for fz, zt in ((1, 'F'), (-1, 'B')):
        for side, xt in ((1, 'R'), (-1, 'L')):
            tag = zt + xt
            P = Vector((1.00 * side, 3.12, 1.00 * fz))
            d = Vector((side, 0.0, fz)).normalized()
            across = d.cross(Vector((0, 1, 0)))
            K = P + d * 1.45 + Vector((0, 0.95, 0))
            F = P + d * 2.80
            F.y = 0.0
            point(m, 'Hip' + tag, P)
            point(m, 'Knee' + tag, K)
            point(m, 'Foot' + tag, F)
            # Hip socket on the carapace: a cup the leg turns in.
            m.add(cyl((P.x, P.y - 0.36, P.z), 0.46, 0.42, 0.24, 16, 'armor', bevel_w=0.04))
            m.add(cyl((P.x, P.y + 0.20, P.z), 0.42, 0.38, 0.12, 16, 'armor', bevel_w=0.03))
            m.group('Leg' + tag, tuple(P))
            m.add(cyl((P.x, P.y - 0.26, P.z), 0.36, 0.36, 0.56, 16, 'dark', bevel_w=0.02))
            joint(m, P + d * 0.14 + Vector((0, 0.04, 0)), 0.29, 0.62, axis=across)
            ax = (K - P).normalized()
            n = across.cross(ax)
            n = n if n.y > 0 else -n
            m.add(limb(P + d * 0.08, K, (0, 1, 0), ((0.0, 0.20, 0.22, 0.20), (0.22, 0.27, 0.31, 0.25), (0.68, 0.23, 0.26, 0.21), (0.98, 0.19, 0.21, 0.19)), 'armor_dark'))
            m.add(keel_plate([(0.18, 0.34), (0.25, 0.10), (0.20, -0.34), (0.0, -0.44)], 0.07, 0.06, 'armor', P.lerp(K, 0.64) + n * 0.29, n, -ax))
            m.add(keel_plate([(0.18, 0.28), (0.28, 0.06), (0.24, -0.28), (0.0, -0.38)], 0.08, 0.06, 'armor_lit', P.lerp(K, 0.36) + n * 0.34, n, -ax))
            for s in (1, -1):
                m.add(keel_plate([(0.10, 0.34), (0.14, 0.12), (0.11, -0.36)], 0.02, 0.05, 'armor', P.lerp(K, 0.48) + across * (s * 0.265), across * s, -ax))
            piston(m, P + Vector((0, -0.30, 0)) + d * 0.2, K + Vector((0, -0.27, 0)) - d * 0.15, 0.09)
            m.add(hose(P + d * 0.25 + across * 0.2 + Vector((0, -0.15, 0)), d * 0.2 + Vector((0, -0.3, 0)), K - d * 0.1 + across * 0.16 + Vector((0, -0.2, 0)), -d * 0.3 + Vector((0, -0.3, 0)), 0.035))
            m.group('Shin' + tag, tuple(K))
            joint(m, K, 0.30, 0.56, axis=across, bolts=6)
            ax = (F - K).normalized()
            n = across.cross(ax)
            n = n if n.dot(d) > 0 else -n
            # The tibia: broad at the knee, a steel spike at the foot.
            m.add(limb(K, F, d, ((0.0, 0.19, 0.21, 0.20), (0.12, 0.23, 0.26, 0.25), (0.56, 0.17, 0.19, 0.18), (0.60, 0.12, 0.13, 0.13), (0.93, 0.085, 0.09, 0.09)), 'armor_dark'))
            m.add(keel_plate([(0.0, 0.33), (0.13, 0.29), (0.23, 0.0), (0.22, -0.80), (0.14, -1.36), (0.0, -1.50)], 0.10, 0.07, 'team', K + n * 0.30, n, -ax))
            m.add(keel_plate([(0.14, 0.42), (0.18, 0.2), (0.12, -0.42), (0.0, -0.50)], 0.06, 0.05, 'armor', K.lerp(F, 0.56) + n * 0.22, n, -ax))
            for v in (-0.10, -0.74):
                for s in (1, -1):
                    stud(m, K + n * 0.33 - ax * v + across * (s * 0.14), n, 0.032)
            piston(m, K.lerp(F, 0.10) - n * 0.30, K.lerp(F, 0.58) - n * 0.16, 0.06)
            # Footpad: a sprung ankle on a stepped disc.
            m.add(cyl((F.x, 0.0, F.z), 0.36, 0.34, 0.08, 16, 'dark', bevel_w=0.02))
            m.add(cyl((F.x, 0.08, F.z), 0.30, 0.22, 0.10, 16, 'armor', bevel_w=0.015))
            m.add(cyl((F.x, 0.17, F.z), 0.15, 0.13, 0.12, 12, 'steel', bevel_w=0.015))
            m.group('')
    return m


def build_tracks():
    """Juggernaut: two broad track units under skirts of hung plates, a dozer ram at the bow and a turret
    ring the frame turns on. Built like the Mauler, twice its size."""
    m = Model(42, 'MECH_TRACKS')
    waist = 2.75
    point(m, 'Waist', (0.0, waist, 0.0))
    B.track_unit(m, 1.55, 0.46, 6, 2.30, 0.58, 0.92)
    # Fenders: a bent plate over each track, its rim turned down; skirts hang from it in four plates.
    both(m, frustum((1.56, 1.40, -0.05), (0.60, 0.07, 2.12), top=(0.96, 0.97), mat='armor_dark', bevel_w=0.03))
    both(m, frustum((1.52, 1.50, -0.05), (0.50, 0.05, 1.98), top=(0.96, 0.97), mat='armor', bevel_w=0.02))
    for k, zc in enumerate((-1.56, -0.54, 0.48, 1.50)):
        end = k in (0, 3)
        half = [(0.46, 0.34), (0.46, -0.30 if not end else -0.06), (0.30, -0.36 if not end else -0.30)]
        both(m, keel_plate(half, 0.03, 0.06, 'armor' if end else 'team', (2.17, 1.10, zc), (1, 0.06, 0)))
        for s in (1, -1):
            for side in (1, -1):
                stud(m, (2.168 * side, 1.35, zc + s * 0.34), (side, 0, 0), 0.04)
    both(m, box((1.50, 1.63, -1.30), (0.30, 0.12, 0.46), 'armor_dark', bevel_w=0.03))        # stowage
    both(m, box((1.50, 1.765, -1.30), (0.32, 0.025, 0.48), 'armor', bevel_w=0.01))
    both(m, skin([(1.12, 1.55, 0.0), (1.94, 1.55, 0.0), (1.94, 1.55, 1.75), (1.12, 1.55, 1.75)], 0.04, 0.04, 'team', (1.5, 1, 0.5)))

    m.add(frustum((0, 1.06, 0), (1.06, 0.42, 2.06), top=(1.05, 0.95), mat='dark', bevel_w=0.07))
    R = [hull_half(*v) for v in ((1.40, 1.92, 0.66, 1.86, 1.10, 1.40, -1.72, 0.80, -1.98), (1.74, 1.50, 0.66, 1.44, 1.10, 1.06, -1.64, 0.80, -1.90),
                                 (2.12, 1.00, 0.56, 0.96, 0.90, 0.74, -1.30, 0.66, -1.52))]
    core = (0, 1.6, 0)
    m.add(loft([whole_ring(r) for r in R], 'armor', 0.04))
    both(m, skin(facet(R, 0, 0), 0.05, 0.045, 'armor_lit', core))
    both(m, skin(facet(R, 1, 0), 0.05, 0.03, 'armor_lit', core))
    both(m, skin(facet(R, 1, 2), 0.06, 0.03, 'armor_dark', core))
    both(m, skin(facet(R, 0, 3), 0.05, 0.03, 'armor_dark', core))
    # Headlamps in armoured hoods on the glacis.
    for side in (1, -1):
        m.add(frustum((0.74 * side, 1.66, 1.48), (0.17, 0.13, 0.22), top=(0.8, 0.9), shift=(0, 0.04), mat='armor_dark', bevel_w=0.025))
        m.add(box((0.74 * side, 1.64, 1.705), (0.12, 0.07, 0.02), 'glow_dim', bevel_w=0.0))
    # Engine deck: slats behind the ring.
    for k in range(4):
        sl = box((0, 2.00 - k * 0.075, -1.42 - k * 0.10), (0.46, 0.02, 0.06), 'dark', bevel_w=0.0)
        m.add(sl)
    louvres(m, (0, 1.60, -1.96), 0.46, 0.10, 3)
    # The ram: a hollow blade with its wings bent forward, a steel edge, carried on two arms.
    prof = ((0.30, 0.18), (0.13, 0.42), (0.07, 0.72), (0.13, 1.02), (0.25, 1.24), (0.16, 1.26), (0.02, 1.04), (-0.05, 0.72), (0.01, 0.40), (0.18, 0.15))
    rings = [[Vector((x, y, 2.22 + dz + z)) for z, y in prof] for x, dz in ((-1.40, 0.16), (-0.94, 0.0), (0.0, -0.02), (0.94, 0.0), (1.40, 0.16))]
    m.add(loft(rings, 'armor_lit', 0.0))
    edge = ((0.27, 0.31), (0.315, 0.30), (0.345, 0.12), (0.27, 0.11))
    m.add(loft([[Vector((x, y, 2.22 + dz + z)) for z, y in edge] for x, dz in ((-1.39, 0.157), (-0.94, 0.0), (0.0, -0.02), (0.94, 0.0), (1.39, 0.157))], 'steel'))
    for x in (-1.16, -0.7, -0.24, 0.24, 0.7, 1.16):
        stud(m, (x, 0.21, 2.22 + 0.325 + (0.077 if abs(x) > 1 else -0.02 * (1 - abs(x) / 0.94))), (0, 0.15, 1), 0.04)
    for side in (1, -1):
        m.add(limb((0.66 * side, 1.02, 1.80), (0.66 * side, 0.74, 2.17), (0, 1, 0), ((0, 0.11, 0.13, 0.13), (1, 0.09, 0.16, 0.16)), 'armor_dark'))
        piston(m, (0.98 * side, 1.20, 1.84), (0.98 * side, 0.92, 2.22), 0.06)
        m.add(box((0.34 * side, 1.02, 1.97), (0.05, 0.08, 0.07), 'steel', bevel_w=0.015))      # tow hooks
    # Turret ring.
    m.add(cyl((0, 2.08, 0), 1.10, 1.02, 0.40, 24, 'armor_dark', bevel_w=0.05))
    m.add(cyl((0, 2.48, 0), 0.96, 0.92, 0.18, 24, 'steel', bevel_w=0.03))
    m.add(cyl((0, 2.66, 0), 0.82, 0.82, 0.09, 24, 'dark', bevel_w=0.015))
    turntable(m, 2.46, 1.07)
    for k in range(12):
        a = 2 * math.pi * (k + 0.5) / 12
        stud(m, (math.cos(a) * 1.075, 2.26, math.sin(a) * 1.075), (math.cos(a), 0.15, math.sin(a)), 0.04)
    # Exhausts.
    for side in (1, -1):
        piv = (0.70 * side, 2.0, -1.72)
        for bm in (tube((0.70 * side, 1.74, -1.72), 0.12, 0.085, 0.71, 12, 'dark'), tube((0.70 * side, 1.86, -1.72), 0.165, 0.12, 0.34, 12, 'steel'),
                   cyl((0.70 * side, 1.82, -1.72), 0.19, 0.17, 0.06, 12, 'armor_dark', bevel_w=0.0)):
            B.rot(bm, math.radians(-14), 'X', piv)
            m.add(bm)
        m.add(sweep([(0.70 * side, 1.82, -1.68), (0.70 * side, 1.66, -1.66), (0.62 * side, 1.56, -1.74), (0.48 * side, 1.54, -1.86)], 0.10, 'dark', 8))
        point(m, 'Stack' + ('R' if side > 0 else 'L'), (0.70 * side, 2.50, -1.86))
    return m


def build_hover():
    """Wraith: a grav skirt -- a broad disc of lapped plates on four ducted fans, its underside lit,
    floating a metre off the ground. Fans turn in open ducts."""
    m = Model(43, 'MECH_HOVER')
    waist = 2.7
    point(m, 'Waist', (0.0, waist, 0.0))
    N = 16

    def ring(y, rx, rz):
        out = []
        for k in range(N):
            p = Vector((math.cos(2 * math.pi * (k + 0.5) / N) * rx, y, math.sin(2 * math.pi * (k + 0.5) / N) * rz))
            duct = Vector((math.copysign(1.72, p.x), y, math.copysign(1.55, p.z)))
            while (p - duct).length < 0.70:             # scalloped round the ducts: the disc stood 28 cm into their mouths
                p.x, p.z = p.x * 0.99, p.z * 0.99
            out.append(p)
        return out
    L = [ring(0.82, 1.42, 1.56), ring(1.02, 1.86, 2.06), ring(1.22, 1.90, 2.10), ring(1.46, 1.58, 1.74), ring(1.78, 1.02, 1.06)]
    m.add(loft(L, 'armor_dark', 0.02))
    core = (0, 1.2, 0)
    diag = math.atan2(1.55, 1.72)
    for k in range(N):
        j = (k + 1) % N
        a = 2 * math.pi * (k + 1) / N
        off = min(abs(math.remainder(a - s, 2 * math.pi)) for s in (diag, math.pi - diag, math.pi + diag, -diag))
        mid = k % 2 == 1
        if off > 0.30:                                  # clear of the pylons: long plates, every other one over its neighbours
            m.add(skin([L[2][k], L[2][j], L[3][j], L[3][k]], 0.02, 0.06 if mid else 0.03, 'team' if mid else 'armor', core))
            m.add(skin([L[1][k], L[1][j], L[2][j], L[2][k]], 0.02, 0.04, 'armor_lit' if mid else 'armor', core))
        m.add(skin([L[3][k], L[3][j], L[4][j], L[4][k]], 0.02, 0.05 if mid else 0.025, 'armor_lit' if mid else 'armor', core))
    # The glowing underside: the lift field.
    m.add(cyl((0, 0.77, 0), 1.26, 1.26, 0.07, 24, 'glow_cyan', bevel_w=0.0))
    m.add(tube((0, 0.74, 0), 1.40, 1.26, 0.12, 24, 'dark'))
    # Bow visor.
    m.add(keel_plate([(0.40, 0.14), (0.48, 0.0), (0.32, -0.14), (0.0, -0.22)], 0.12, 0.12, 'armor_lit', (0, 1.13, 2.06), (0, 0.25, 1)))
    for side in (1, -1):
        lamp(m, (0.30 * side, 1.33, 2.02), (0.1 * side, 0.2, 1), 0.06)
    for fz, zt in ((1, 'F'), (-1, 'B')):
        for side, xt in ((1, 'R'), (-1, 'L')):
            tag = zt + xt
            c = Vector((1.72 * side, 1.00, 1.55 * fz))
            d = Vector((c.x, 0, c.z)).normalized()
            # An open duct (a solid drum hid the fan inside it until 2026-12-15), lipped at the mouth.
            m.add(tube((c.x, 0.64, c.z), 0.60, 0.51, 0.62, 20, 'armor_dark'))
            m.add(tube((c.x, 1.22, c.z), 0.645, 0.505, 0.09, 20, 'steel'))
            m.add(tube((c.x, 0.84, c.z), 0.63, 0.56, 0.22, 20, 'team'))
            m.add(tube((c.x, 0.58, c.z), 0.57, 0.48, 0.10, 20, 'dark'))
            m.add(cyl((c.x, 0.60, c.z), 0.50, 0.50, 0.04, 20, 'glow_cyan', bevel_w=0.0))
            for k in range(3):                          # stator vanes under the fan
                a = math.pi * k / 3
                v = box((c.x, 0.76, c.z), (0.53, 0.09 - 0.006 * k, 0.015), 'dark', bevel_w=0.0)
                m.add(B.rot(v, a, 'Y', (c.x, 0.76, c.z)))
            m.add(cyl((c.x, 0.64, c.z), 0.13, 0.13, 0.30, 12, 'dark', bevel_w=0.0))
            m.add(limb((c.x * 0.50, 1.30, c.z * 0.50), (c.x - d.x * 0.54, 1.02, c.z - d.z * 0.54), (0, 1, 0), ((0, 0.34, 0.18, 0.18), (0.6, 0.30, 0.16, 0.16), (1, 0.24, 0.14, 0.14)), 'armor'))
            m.add(box((c.x, 0.98, c.z + 0.625 * fz), (0.16, 0.045, 0.04), 'glow_amber', bevel_w=0.0))
            point(m, 'Jet' + tag, (c.x, 0.50, c.z))
            m.group('Fan' + tag, (c.x, 1.00, c.z))
            for k in range(7):
                # Built on +X of the hub and carried round it, pitched on its own length.
                bl = box((c.x + 0.29, 1.06, c.z), (0.19, 0.012, 0.085), 'steel', bevel_w=0.0)
                B.rot(bl, math.radians(28), 'X', (c.x + 0.29, 1.06, c.z))
                B.rot(bl, -2 * math.pi * k / 7, 'Y', (c.x, 1.00, c.z))
                m.add(bl)
            m.add(cyl((c.x, 0.96, c.z), 0.13, 0.13, 0.14, 12, 'armor', bevel_w=0.0))
            m.add(cyl((c.x, 1.09, c.z), 0.125, 0.03, 0.11, 12, 'bare', bevel_w=0.0))
            m.group('')
    m.add(cyl((0, 1.70, 0), 1.04, 0.96, 0.44, 24, 'armor_dark', bevel_w=0.05))
    m.add(cyl((0, 2.14, 0), 0.92, 0.88, 0.40, 24, 'steel', bevel_w=0.03))
    m.add(cyl((0, 2.54, 0), 0.82, 0.82, 0.16, 24, 'dark', bevel_w=0.015))
    for y in (2.26, 2.38):
        m.add(tube((0, y, 0), 0.93, 0.84, 0.05, 24, 'dark'))
    turntable(m, 2.11, 1.01)
    return m


# ================================================================ frames
FRAME_MOUNTS = {
    # name: [(mount, kind, (x, y, z)) ...] at scale 1; the frame's scale multiplies them.
    'LIGHT': [('ArmR', 'arm', (1.95, 0.95, 0.30)), ('ArmL', 'arm', (-1.95, 0.95, 0.30)), ('Back', 'top', (0.0, 2.15, -1.05)),
              ('ShoulderR', 'top', (1.30, 2.30, -0.25)), ('ShoulderL', 'top', (-1.30, 2.30, -0.25))],
    'MEDIUM': [('ArmR', 'arm', (1.95, 0.95, 0.30)), ('ArmL', 'arm', (-1.95, 0.95, 0.30)), ('ShoulderR', 'top', (1.30, 2.30, -0.25)),
               ('ShoulderL', 'top', (-1.30, 2.30, -0.25)), ('Back', 'top', (0.0, 2.15, -1.05)), ('Chest', 'arm', (0.0, 0.85, 1.25))],
    'HEAVY': [('ArmR', 'arm', (1.95, 0.95, 0.30)), ('ArmL', 'arm', (-1.95, 0.95, 0.30)), ('ShoulderR', 'top', (1.30, 2.30, -0.25)),
              ('ShoulderL', 'top', (-1.30, 2.30, -0.25)), ('Back', 'top', (0.0, 2.15, -1.05)), ('Chest', 'arm', (0.0, 0.85, 1.25)),
              ('Crown', 'top', (0.0, 3.05, -0.15))],
}
FRAME_SCALE = {'LIGHT': 0.86, 'MEDIUM': 1.0, 'HEAVY': 1.14}


def shell_point(c, r, a, b):
    """Where a lame's outer face is, and which way it looks there."""
    a, b = math.radians(a), math.radians(b)
    u = Vector((math.sin(a) * math.cos(b), math.cos(a) * math.cos(b), math.sin(b)))
    return Vector(c) + Vector((u.x * r[0], u.y * r[1], u.z * r[2])), Vector((u.x / r[0], u.y / r[1], u.z / r[2])).normalized()


def build_frame(kind):
    """A Mech's torso, built round the waist it turns on.

    All three share a plan -- a keeled chest whose beak juts over the waist with the cockpit's panes set
    into its top, lamed pauldrons over the shoulders, arms hanging from drums to the gun mounts, a louvred
    reactor on the back -- and differ in bulk and in what they wear: the light frame a ribbed bubble and
    swept fins, the heavy deeper chest plates, a flat sensor hatch, an open braced truss for a crown mount and tall
    shrouded stacks. No head on any of them: the beak is a prow, never a face, nothing lit looks forward from the
    centreline above the shoulders, and the crown mount stands on an open truss, not a solid neck (backlog 78:
    the heavy frame's dome with its forward slit, on a spine under the mount, read as a head). The groups at the
    end are the upgrades and utility modules, hidden until the Mech has them.

    Built at scale 1 and scaled whole at the end (bevels with it); the mounts are FRAME_MOUNTS'."""
    s = FRAME_SCALE[kind]
    m = Model(50 + ['LIGHT', 'MEDIUM', 'HEAVY'].index(kind), 'MECH_FRAME_' + kind)
    light, heavy = kind == 'LIGHT', kind == 'HEAVY'

    def P(x, y, z):
        return (x * s, y * s, z * s)
    w = 0.86 if light else (1.12 if heavy else 1.0)     # extra girth across

    for name, _, (x, y, z) in FRAME_MOUNTS[kind]:
        point(m, name, P(x, y, z))

    # ---- waist: a collar, a ribbed bellows, rams and hoses, a belt of short lames (all over y 0: the legs' hips are under it)
    m.add(cyl((0, 0, 0), 0.86, 0.82, 0.14, 24, 'dark', bevel_w=0.02))
    m.add(cyl((0, 0.10, 0), 0.64, 0.64, 0.72, 20, 'shadowed', bevel_w=0.0))
    for k in range(5):
        m.add(cyl((0, 0.15 + k * 0.125, 0), 0.74, 0.74, 0.085, 20, 'rubber', bevel_w=0.03))
    for side in (1, -1):
        piston(m, (0.70 * side, 0.12, 0.34), (0.66 * side * w, 0.86, 0.40), 0.06)
        piston(m, (0.66 * side, 0.12, -0.42), (0.58 * side * w, 0.86, -0.52), 0.06)
        m.add(hose((0.34 * side, 0.12, -0.74), (0.10 * side, 0.15, -0.22), (0.30 * side, 0.92, -0.80), (0.12 * side, -0.25, -0.20), 0.045))
        m.add(hose((0.80 * side, 0.12, 0.05), (0.16 * side, 0.2, 0.0), (0.78 * side * w, 0.90, 0.0), (0.16 * side, -0.2, 0.0), 0.045))
    m.add(tube((0, 0.20, 0), 0.84, 0.70, 0.13, 24, 'armor_dark'))
    for k in range(8):
        a = math.radians(22.5 + 45 * k)
        n = Vector((math.sin(a), 0.12, math.cos(a)))
        m.add(keel_plate([(0.24, 0.12), (0.30, -0.08), (0.0, -0.17)], 0.05, 0.05, 'armor' if k % 2 else 'armor_dark', (math.sin(a) * 0.86, 0.27, math.cos(a) * 0.86), n))

    # ---- the chest: a keeled casting. The chest mount's gun (0, 0.85, 1.25) hangs under its beak, its housing 5 cm inside.
    beak = 1.30 if light else 1.46
    R = [hull_half(*v, w=w) for v in ((0.74, 0.80, 0.34, 0.70, 0.80, 0.36, -0.46, 0.48, -0.72), (1.18, 1.00, 0.44, 0.88, 1.06, 0.46, -0.62, 0.62, -0.90),
                                      (1.30, beak, 0.40, 1.10, 1.12, 0.54, -0.66, 0.66, -0.96), (1.52, beak - 0.05, 0.46, 1.06, 1.16, 0.56, -0.68, 0.68, -0.98),
                                      (1.86, 0.92, 0.44, 0.80, 1.06, 0.50, -0.66, 0.62, -0.94), (2.04, 0.58, 0.40, 0.52, 0.88, 0.36, -0.58, 0.54, -0.84))]
    core = (0, 1.4, -0.1)
    m.add(loft([whole_ring(r) for r in R], 'armor_dark', 0.03))
    both(m, skin(facet(R, 0, 0), 0.05, 0.05, 'armor', core))                    # the belly plates under the beak
    both(m, skin(facet(R, 0, 1), 0.04, 0.05, 'armor', core))
    both(m, skin(facet(R, 0, 2), 0.05, 0.03, 'armor', core))
    both(m, skin(facet(R, 2, 0), 0.02, 0.035, 'armor_lit', core))               # the beak's cheeks
    both(m, skin(facet(R, 2, 1), 0.03, 0.05, 'armor', core))
    deep = 0.15 if heavy else 0.09                                              # the breastplates beside the cockpit
    both(m, skin(facet(R, 3, 1), 0.03, deep, 'armor_lit', core))
    both(m, skin(facet(R, 4, 1), 0.04, 0.05, 'armor', core))
    both(m, skin([R[2][2], R[2][3], R[4][3], R[4][2]], 0.04, 0.05, 'team', core))
    both(m, skin(facet(R, 2, 3), 0.04, 0.04, 'armor', core))
    both(m, skin(facet(R, 4, 2), 0.04, 0.03, 'armor', core))
    for side in (1, -1):
        lamp(m, (0.60 * side * w, 1.00, 0.87), (0.45 * side, -0.05, 1), 0.085)
        for t in (0.2, 0.8):
            a, b = R[3][1].lerp(R[3][2], t), R[4][1].lerp(R[4][2], t)
            p = a.lerp(b, 0.24)
            n = (R[3][2] - R[3][1]).cross(R[4][1] - R[3][1]).normalized()
            n = n if n.y > 0 else -n
            stud(m, Vector((p.x * side, p.y, p.z)) + Vector((n.x * side, n.y, n.z)) * deep, (n.x * side, n.y, n.z), 0.035)

    # ---- the cockpit: panes in the beak's top between dark ribs
    if light:
        c, r = Vector((0, 1.62, 0.90)), 0.46
        m.add(S.sphere(c, r, 18, 10, 'canopy'))
        m.add(align(tube((0, 0.07, 0), r + 0.07, r - 0.05, 0.13, 20, 'armor_lit'), (0, 0.78, 0.62), c))
        for yaw in (0.0, 62.0, -62.0):
            q = Matrix.Rotation(math.radians(yaw), 3, 'Y')
            m.add(sweep([c + q @ Vector((0, math.sin(t) * (r + 0.01), math.cos(t) * (r + 0.01))) for t in [math.radians(v) for v in range(-5, 186, 19)]], 0.028, 'dark', 6))
    else:
        q = facet(R, 3, 0)
        ink = 0.07 if heavy else 0.045
        n = (q[1] - q[0]).cross(q[3] - q[0]).normalized()
        n = n if n.y > 0 else -n
        both(m, skin(q, ink - 0.02, 0.015, 'dark', core))
        for pane in tiles([q[0].lerp(q[3], 0.06), q[1].lerp(q[2], 0.06), q[2].lerp(q[1], 0.04), q[3].lerp(q[0], 0.04)], 1, 2, ink, 0.035, 'canopy', core):
            both(m, pane)
        m.add(strut(q[0] + Vector((0, 0.03, 0.02)), q[3] + Vector((0, 0.04, 0.0)), 0.035, 0.035, 'armor_dark', bevel_w=0.01))
        both(m, strut(q[1] + n * 0.02, q[2] + n * 0.02, 0.045, 0.045, 'armor', bevel_w=0.012))
        m.add(keel_plate([(0.30 * w, 0.06), (0.36 * w, -0.04), (0.0, -0.14)], 0.10, 0.07, 'armor_lit', (0, 1.90, 0.86), (0, 1.0, 0.75)))    # the brow
        for side in (1, -1):
            m.add(box((0.23 * side * w, 1.245, 1.10), (0.10, 0.03, 0.05), 'glow_amber', bevel_w=0.0))

    # ---- the deck behind it
    if heavy:
        # No head: the sensor is a flat dark hatch in the deck, lit nowhere, and the crown mount stands on an open braced truss.
        m.add(cyl((0, 2.00, 0.30), 0.40, 0.36, 0.14, 16, 'armor_dark', bevel_w=0.03))
        m.add(cyl((0, 2.12, 0.30), 0.26, 0.24, 0.05, 16, 'dark', bevel_w=0.0))
        for k in range(6):
            a = math.radians(60 * k)
            stud(m, (math.cos(a) * 0.31, 2.14, 0.30 + math.sin(a) * 0.31), (0, 1, 0), 0.025, 'steel')
        m.add(box((0, 2.85, -0.15), (0.30, 0.05, 0.27), 'armor_dark', bevel_w=0.015))     # the truss's cross-head under the drum
        for side in (1, -1):                                                    # four legs, braced on the flanks only (a back gun's barrel runs between)
            feet, tops = ((0.33, 0.12), (0.33, -0.42)), ((0.22, 0.04), (0.22, -0.34))
            for (fx, fz), (tx, tz) in zip(feet, tops):
                m.add(strut((fx * side, 1.98, fz), (tx * side, 2.84, tz), 0.055, 0.055, 'armor', bevel_w=0.015))
                m.add(box((fx * side, 2.06, fz), (0.075, 0.04, 0.08), 'armor_dark', bevel_w=0.012))
            m.add(rod((0.32 * side, 2.12, 0.11), (0.23 * side, 2.78, -0.33), 0.025, 0.025, 6, 'steel', bevel_w=0.0))
            m.add(rod((0.32 * side, 2.12, -0.41), (0.23 * side, 2.78, 0.03), 0.025, 0.025, 6, 'steel', bevel_w=0.0))
        mount_plate(m, (0, 3.05, -0.15), 0.31, 0.17)
        for side in (1, -1):                                                    # intakes on the shoulders' inner deck
            m.add(frustum((0.66 * side * w, 2.12, -0.34), (0.17, 0.15, 0.26), top=(0.9, 0.8), shift=(0, -0.03), mat='armor_dark', bevel_w=0.025))
            louvres(m, (0.66 * side * w, 2.11, -0.09), 0.11, 0.07, 3, (0, 0, 1))
    else:
        m.add(box((0, 2.045, -0.12), (0.46 * w, 0.02, 0.38), 'shadowed', bevel_w=0.0))
        for k in range(6):
            sl = box((0, 2.07, -0.42 + k * 0.12), (0.44 * w, 0.012, 0.055), 'armor_dark', bevel_w=0.0)
            m.add(B.rot(sl, math.radians(30), 'X', (0, 2.07, -0.42 + k * 0.12)))
        for side in (1, -1):
            m.add(box((0.49 * side * w, 2.06, -0.12), (0.045, 0.05, 0.44), 'armor', bevel_w=0.015))
        for z in (-0.54, 0.30):
            m.add(box((0, 2.06, z), (0.46 * w, 0.05, 0.045), 'armor', bevel_w=0.015))

    # ---- pauldrons: lames that lap from the crown down, riveted along their edges
    lames = 2 if light else (4 if heavy else 3)
    for side in (1, -1):
        c = (1.34 * w, 1.64, -0.12)
        m.add(frustum((1.20 * side * w, 1.62, -0.12), (0.32, 0.34, 0.42), top=(0.9, 0.9), mat='armor_dark', bevel_w=0.04))
        a0, a1 = 22.0, 104.0
        step = (a1 - a0) / lames
        base = (0.46, 0.50, 0.62)
        for k in range(lames):                    # 0 the lowest, innermost
            hi = a1 - step * k
            grow = 0.035 * k
            r = tuple(v + grow for v in base)
            mat = 'team' if k == lames - 1 or (heavy and k == 1) else ('armor' if k % 2 else 'armor_lit')
            m.add(sided(shell(c, r, hi - step - 10, hi, -62, 62, 0.05, mat, nu=2, nv=7, flare=0.06), side))
            for b in (-48, -16, 16, 48):
                p, n = shell_point(c, tuple(v * (1 + 0.06 * 0.6) for v in r), hi - 5, b)
                stud(m, (p.x * side, p.y, p.z), (n.x * side, n.y, n.z), 0.032)
        grow = 0.035 * lames
        r = tuple(v + grow for v in base)
        m.add(sided(shell(c, r, -58, a0 + 6, -64, 64, 0.06, 'armor_lit', nu=3, nv=7, flare=0.02), side))      # the crown
        rim = [shell_point(c, tuple(v + 0.01 for v in r), -52, b)[0] for b in range(-60, 61, 15)]            # the raised collar on its inner edge
        m.add(sweep([(p.x * side, p.y, p.z) for p in rim], 0.05, 'armor', 6))
        mount_plate(m, (1.30 * side, 2.30, -0.25), 0.32, 0.20)
        lamp(m, (1.12 * side * w, 1.56, 0.40), (0.1 * side, 0, 1), 0.07)

    # ---- arms: a shoulder drum, a plated upper arm, an elbow drum, the square block the gun bolts to
    for side in (1, -1):
        sh = Vector((1.64 * side * w, 1.50, 0.02))
        mount = Vector((1.95 * side, 0.95, 0.30))
        el = mount + Vector((0, 0.20, -0.26))
        joint(m, sh, 0.27, 0.46, 'dark', bolts=6)
        m.add(limb(sh, el, (0, 0.4, 1), ((0.0, 0.17, 0.19, 0.19), (0.3, 0.21, 0.25, 0.23), (0.75, 0.19, 0.22, 0.20), (1.0, 0.16, 0.17, 0.17)), 'armor_dark'))
        ax = (el - sh).normalized()
        out = Vector((side, 0, 0))
        out = (out - ax * out.dot(ax)).normalized()
        m.add(keel_plate([(0.14, 0.20), (0.18, 0.06), (0.14, -0.20)], 0.03, 0.06, 'armor', sh.lerp(el, 0.56) + out * 0.225, out, -ax))
        piston(m, sh + Vector((0.05 * side, 0.02, 0.28)), mount + Vector((0.05 * side, 0.24, 0.10)), 0.055)
        joint(m, el, 0.20, 0.50)
        m.add(keel_plate([(0.0, 0.24), (0.15, 0.14), (0.19, -0.04), (0.0, -0.24)], 0.09, 0.06, 'armor_lit', el + Vector((0, 0.0, -0.22)), (0, 0.15, -1)))      # elbow cop, behind
        m.add(frustum(mount + Vector((0, 0.09, -0.08)), (0.21, 0.23, 0.29), top=(0.95, 0.95), mat='armor_dark', bevel_w=0.035))
        m.add(hose(sh + Vector((-0.12 * side, -0.16, -0.16)), (0, -0.22, -0.16), mount + Vector((-0.12 * side, -0.04, -0.34)), (0, -0.04, -0.24), 0.035))

    # ---- the reactor: a louvred housing between two lesser ones (no core shows: it is sealed inside). Its point,
    # z -1.45, stays clear of the slats: the smoke of a hurt Mech is born there.
    m.add(frustum((0, 1.55, -0.97), (0.50 * w, 0.55, 0.40), top=(0.92, 0.85), mat='armor_dark', bevel_w=0.04))
    both(m, frustum((0.60 * w, 1.46, -0.98), (0.20, 0.40, 0.26), top=(0.85, 0.80), mat='armor', bevel_w=0.035))
    both(m, box((0.60 * w, 1.40, -1.235), (0.12, 0.20, 0.02), 'armor_dark', bevel_w=0.0))
    for k in range(3):
        both(m, box((0.60 * w, 1.28 + k * 0.12, -1.25), (0.10, 0.025, 0.02), 'shadowed', bevel_w=0.0))
    louvres(m, (0, 1.62, -1.345), 0.36 * w, 0.27, 6)
    m.add(box((0, 1.16, -1.365), (0.36 * w, 0.035, 0.02), 'glow_warm', bevel_w=0.0))
    mount_plate(m, (0, 2.15, -1.05), 0.32, 0.11)
    stack_h = 1.3 if heavy else 0.8
    for side in (1, -1):
        x = 0.48 * side * w
        piv = (x, 1.5, -1.30)
        for bm in (tube((x, 1.60, -1.30), 0.115, 0.085, stack_h - 0.10, 12, 'dark'),
                   tube((x, 1.72, -1.30), 0.155, 0.10, stack_h - 0.42, 12, 'steel'),
                   cyl((x, 1.585, -1.30), 0.17, 0.17, 0.105, 12, 'armor_dark', bevel_w=0.0)):
            m.add(B.rot(bm, math.radians(-12), 'X', piv))
        if heavy:                                   # the shroud's slots
            for i in range(3):
                for k in range(4):
                    a = math.radians(45 + 90 * k + 45 * (i % 2))
                    sl = box((x + math.cos(a) * 0.152, 1.90 + i * 0.22, -1.30 + math.sin(a) * 0.152), (0.02, 0.07, 0.02), 'shadowed', bevel_w=0.0)
                    m.add(B.rot(sl, math.radians(-12), 'X', piv))
        m.add(sweep([(x, 1.66, -1.33), (x, 1.46, -1.30), (x * 1.06, 1.28, -1.24), (x * 1.16, 1.16, -1.10)], 0.10, 'dark', 8))
        point(m, 'Stack' + ('R' if side > 0 else 'L'), P(x, 1.5 + stack_h * 0.98, -1.30 - stack_h * 0.2))
        m.add(hose((x * 0.8, 1.98, -0.94), (0, 0.22, 0.0), (0.96 * side * w, 1.92, -0.50), (-0.06 * side, 0.22, -0.16), 0.045))
    if light:
        for side in (1, -1):                        # swept fins
            x0, x1 = 0.60 * side, 0.74 * side
            f = [(1.96, -0.34), (2.42, -0.92), (2.40, -1.14), (1.96, -0.96)]
            m.add(loft([[Vector((x - 0.03, y, z)) for (y, z), x in zip(f, (x0, x1, x1, x0))], [Vector((x + 0.03, y, z)) for (y, z), x in zip(f, (x0, x1, x1, x0))]], 'team', 0.008))
            m.add(box((x0, 2.01, -0.64), (0.06, 0.05, 0.36), 'armor_dark', bevel_w=0.015))
    # An antenna and a lit tip.
    ax_ = -0.72 * w
    m.add(cyl((ax_, 1.92, -0.50), 0.05, 0.04, 0.16, 8, 'dark', bevel_w=0.0))
    m.add(rod((ax_, 2.02, -0.50), (ax_, 2.78, -0.58), 0.025, 0.018, 6, 'steel', bevel_w=0.0))
    m.add(box((ax_, 2.80, -0.58), (0.035, 0.035, 0.035), 'glow_amber', bevel_w=0.0))
    point(m, 'Cockpit', P(0, 1.60, 1.25))
    point(m, 'Reactor', P(0, 1.55, -1.45))

    # The order's banner: a pole in a socket on the back with the standard hanging from a crossbar -- the side's
    # colour, a lit sigil, dark trim. It hangs from the top of the pole (its group's pivot), so MechView can let
    # it swing as the Mech walks.
    bx = -0.62 * w
    m.add(cyl((bx, 1.46, -1.28), 0.085, 0.07, 0.34, 10, 'armor_dark', bevel_w=0.015))
    m.add(box((bx, 1.56, -1.23), (0.11, 0.05, 0.08), 'steel', bevel_w=0.012))
    m.add(rod((bx, 1.60, -1.28), (bx, 3.55, -1.34), 0.035, 0.03, 8, 'steel', bevel_w=0.0))
    m.add(box((bx, 3.58, -1.34), (0.05, 0.05, 0.05), 'glow_amber', bevel_w=0.0))
    m.group('Banner', P(bx, 3.40, -1.34))
    m.add(box((bx, 3.40, -1.34), (0.34, 0.025, 0.025), 'dark', bevel_w=0.0))
    m.add(box((bx, 2.82, -1.35), (0.30, 0.56, 0.018), 'team', bevel_w=0.008))
    m.add(box((bx, 2.24, -1.35), (0.30, 0.04, 0.02), 'dark', bevel_w=0.0))
    for side in (1, -1):
        m.add(box((bx + 0.31 * side, 2.82, -1.35), (0.02, 0.58, 0.02), 'dark', bevel_w=0.0))
    em = box((bx, 2.90, -1.37), (0.11, 0.11, 0.012), 'glow_warm', bevel_w=0.0)
    B.rot(em, math.radians(45), 'Z', (bx, 2.90, -1.37))
    m.add(em)
    m.add(box((bx, 2.90, -1.33), (0.14, 0.14, 0.01), 'armor_lit', bevel_w=0.0))
    m.group('')
    point(m, 'Banner', P(bx, 3.40, -1.34))

    # ---- upgrades and modules, hidden until the Mech has them
    m.group('Plates1')     # Ablative Armour I: slabs over the breastplates and the beak's cheeks
    q = [R[2][1], R[2][2], R[4][2].lerp(R[3][2], 0.15), R[4][1].lerp(R[3][1], 0.15)]
    both(m, skin(q, 0.07, deep + 0.09, 'armor_lit', core, sink=0.0))
    for side in (1, -1):
        for t in (0.25, 0.75):
            p = q[0].lerp(q[1], t).lerp(q[3].lerp(q[2], t), 0.22)
            n = (q[1] - q[0]).cross(q[3] - q[0]).normalized()
            n = n if n.z > 0 else -n
            stud(m, Vector((p.x * side, p.y, p.z)) + Vector((n.x * side, n.y, n.z)) * (deep + (0.035 if heavy else 0.055)), (n.x * side, n.y, n.z), 0.045)
    m.group('Plates2')     # II: over-plates on the pauldrons
    for side in (1, -1):
        c = (1.34 * w, 1.64, -0.12)
        r = tuple(v + 0.035 * lames + 0.07 for v in (0.46, 0.50, 0.62))
        m.add(sided(shell(c, r, 58, 106, -50, 50, 0.07, 'armor_lit', nu=2, nv=5, flare=0.05), side))
        for b in (-36, 0, 36):
            p, n = shell_point(c, tuple(v * 0.99 for v in r), 72, b)
            stud(m, (p.x * side, p.y, p.z), (n.x * side, n.y, n.z), 0.045)
    m.group('Plates3')     # III: a skirt round the abdomen
    for k in range(-2, 3):
        a = math.radians(k * 30)
        m.add(keel_plate([(0.24, 0.26), (0.28, -0.08), (0.0, -0.26)], 0.06, 0.07, 'armor', (math.sin(a) * 1.00 * max(1.0, w), 0.48, math.cos(a) * 0.91), (math.sin(a), 0.08, math.cos(a))))
    # What stands on the deck keeps out of the weapons' room: a launcher fills 0.56 each way round the back and the
    # shoulder mounts up to y 3.05, a turret's barrels sweep 0.98 round them. Check: check_mounts.py.
    m.group('Uplink')      # Targeting Uplink: a dish on a pole off the reactor's flank, over the launchers
    foot, top = Vector((0.64, 1.84, -1.05)), Vector((0.74, 3.23, -1.18))
    m.add(cyl((foot.x, foot.y + 0.04, foot.z), 0.09, 0.08, 0.14, 10, 'armor_dark', bevel_w=0.015))
    m.add(rod(foot, top, 0.05, 0.04, 8, 'steel'))
    m.add(align(cyl((0, 0, 0), 0.065, 0.065, 0.10, 8, 'armor_dark', bevel_w=0.012), top - foot, foot.lerp(top, 0.78)))
    for bm in (cyl((top.x, 0.0, top.z), 0.05, 0.35, 0.16, 18, 'armor_lit', bevel_w=0.0), tube((top.x, 0.145, top.z), 0.365, 0.315, 0.035, 18, 'armor_dark'),
               rod((top.x, 0.05, top.z), (top.x, 0.28, top.z), 0.018, 0.018, 6, 'steel', bevel_w=0.0), box((top.x, 0.29, top.z), (0.035, 0.035, 0.035), 'glow_cyan', bevel_w=0.0)):
        xform(bm, Matrix.Translation((0, top.y + 0.03, 0)))
        m.add(B.rot(bm, math.radians(35), 'X', top))
    m.group('Mast')        # Sensor Mast: in the gap between the back mount and the right shoulder's, its yards fore and aft
    m.add(cyl((0.65, 1.98, -0.44), 0.085, 0.07, 0.14, 10, 'armor_dark', bevel_w=0.0))
    tip = 3.10 if heavy else 3.30                                              # under the crown turret's barrels
    m.add(rod((0.65, 2.00, -0.44), (0.65, tip, -0.46), 0.045, 0.03, 8, 'steel', bevel_w=0.0))
    for k in range(3):
        m.add(box((0.65, tip - 0.22 + k * 0.08, -0.455), (0.02, 0.018, 0.20 - k * 0.05), 'armor_dark', bevel_w=0.0))
    m.add(box((0.65, tip + 0.03, -0.46), (0.05, 0.05, 0.05), 'glow_cyan', bevel_w=0.0))
    m.group('Emitters')    # Shield Projector: two emitter horns
    for side in (1, -1):
        a, b = Vector((0.70 * side * w, 1.82, -0.86)), Vector((max(0.98 * w, 0.95) * side, 2.62, -1.12))
        m.add(rod(a, b, 0.08, 0.05, 10, 'armor_dark'))
        for t in (0.45, 0.62, 0.79):
            m.add(align(cyl((0, 0, 0), 0.11, 0.11, 0.035, 12, 'steel', bevel_w=0.0), b - a, a.lerp(b, t)))
        m.add(S.sphere(b + (b - a).normalized() * 0.07, 0.12, 12, 8, 'glow_cyan'))
    m.group('Nanites')     # Repair Nanites: canisters on the reactor
    for k in range(3):
        x = -0.40 + k * 0.40
        m.add(cyl((x, 1.10, -1.49), 0.12, 0.12, 0.50, 12, 'steel', bevel_w=0.02))
        m.add(cyl((x, 1.28, -1.49), 0.128, 0.128, 0.10, 12, 'glow_cyan', bevel_w=0.0))
        m.add(box((x, 1.48, -1.447), (0.14, 0.025, 0.12), 'armor_dark', bevel_w=0.01))
    m.group('Reactive')    # Reactive Armour: tiles over the deck
    tx, th = (0.50, 0.085) if heavy else (0.56 * w, 0.14)                       # beside a gun on the back mount (0.33 each way), off its ammunition box
    for k in range(4):
        both(m, box((tx, 2.08 if heavy else 2.11, -0.20 + k * 0.185), (th, 0.05, 0.08), 'armor_dark', bevel_w=0.015))
    m.group('')
    for bm in m.parts:
        xform(bm, Matrix.Scale(s, 4))
    return m


# One builder a frame, so the checks can be asked for each by its name.
def build_frame_light():
    return build_frame('LIGHT')


def build_frame_medium():
    return build_frame('MEDIUM')


def build_frame_heavy():
    return build_frame('HEAVY')


# ================================================================ weapons
def mount_block(m):
    """What bolts an arm gun to the forearm's block: a housing 2 cm proud of the widest frame's, a bolted plate, trunnions."""
    m.add(box((0, 0.10, 0.02), (0.265, 0.285, 0.31), 'armor_dark', bevel_w=0.035))
    m.add(box((0, 0.08, 0.29), (0.33, 0.33, 0.045), 'armor', bevel_w=0.015))
    for x in (-0.27, 0.27):
        for y in (-0.19, 0.35):
            stud(m, (x, y, 0.335), (0, 0, 1), 0.035)
    joint(m, (0, 0.10, 0.02), 0.15, 0.60, 'dark')


def along(z0, z1, secs, mat, y=0.0, x=0.0):
    """A cast housing along +Z: (t, half width, up, down) sections, its corners cut."""
    return limb((x, y, z0), (x, y, z1), (0, 1, 0), secs, mat)


def brake(m, z, r, h, y=0.0, x=0.0, slots=2):
    """A muzzle brake with an open bore and slotted cheeks."""
    m.add(tube((x, y, z), r, r * 0.55, h, 12, 'dark', axis='z'))
    m.add(cyl((x, y, z + 0.01), r * 0.6, r * 0.6, 0.03, 12, 'shadowed', axis='z', bevel_w=0.0))
    for side in (1, -1):
        for k in range(slots):
            m.add(box((x + r * 0.93 * side, y, z + h * (k + 0.75) / (slots + 0.5)), (r * 0.12, r * 0.45, h * 0.11), 'shadowed', bevel_w=0.0))


def build_w_autocannon():
    m = Model(60, 'MECH_W_AUTOCANNON')
    mount_block(m)
    m.add(along(0.28, 1.04, ((0, 0.28, 0.25, 0.25), (0.12, 0.30, 0.28, 0.27), (0.80, 0.28, 0.27, 0.25), (1, 0.23, 0.21, 0.20)), 'armor'))
    m.add(skin([(-0.17, 0.275, 0.42), (0.17, 0.275, 0.42), (0.17, 0.275, 0.86), (-0.17, 0.275, 0.86)], 0.0, 0.03, 'armor_lit', (0, 0, 0.6)))
    m.add(box((0.295, 0.08, 0.80), (0.02, 0.11, 0.17), 'team', bevel_w=0.01))
    # The drum magazine on the outer side, its feed over the receiver.
    m.add(cyl((0.26, -0.06, 0.47), 0.25, 0.25, 0.28, 16, 'armor_dark', axis='x', bevel_w=0.03))
    m.add(cyl((0.53, -0.06, 0.47), 0.17, 0.15, 0.03, 14, 'armor', axis='x', bevel_w=0.0))
    m.add(cyl((0.54, -0.06, 0.47), 0.06, 0.05, 0.05, 8, 'bare', axis='x', bevel_w=0.0))
    m.add(sweep([(0.40, 0.14, 0.50), (0.38, 0.26, 0.54), (0.28, 0.31, 0.58), (0.14, 0.28, 0.62)], 0.07, 'dark', 6))
    m.add(cyl((0, -0.21, 0.70), 0.075, 0.075, 0.46, 10, 'armor_dark', axis='z', bevel_w=0.0))        # the recoil sleeve
    m.group('Barrel', (0, 0, 1.0))
    m.add(cyl((0, 0, 0.96), 0.19, 0.17, 0.30, 14, 'armor_dark', axis='z', bevel_w=0.03))
    m.add(tube((0, 0, 1.22), 0.145, 0.10, 0.42, 12, 'steel', axis='z'))                              # the vented jacket
    for i in range(3):
        for k in range(6):
            a = math.radians(60 * k + 30 * (i % 2))
            m.add(align(cyl((0, -0.01, 0), 0.026, 0.026, 0.014, 6, 'shadowed', bevel_w=0.0), (math.cos(a), math.sin(a), 0), (math.cos(a) * 0.14, math.sin(a) * 0.14, 1.31 + i * 0.12)))
    m.add(cyl((0, 0, 1.24), 0.105, 0.09, 0.86, 12, 'gunmetal', axis='z', bevel_w=0.0))
    m.add(cyl((0, -0.21, 0.90), 0.04, 0.04, 0.52, 8, 'bare', axis='z', bevel_w=0.0))                 # the recoil rod
    m.add(box((0, -0.15, 1.40), (0.05, 0.10, 0.04), 'armor_dark', bevel_w=0.01))
    brake(m, 2.04, 0.165, 0.28, slots=2)
    m.group('')
    point(m, 'Muzzle', (0, 0, 2.34))
    return m


def build_w_gatling():
    m = Model(61, 'MECH_W_GATLING')
    mount_block(m)
    m.add(cyl((0, 0, 0.26), 0.31, 0.31, 0.40, 16, 'armor', axis='z', bevel_w=0.04))
    m.add(cyl((0, 0, 0.64), 0.33, 0.27, 0.24, 16, 'armor_lit', axis='z', bevel_w=0.03))
    for k in range(8):
        a = math.radians(45 * k + 22.5)
        stud(m, (math.cos(a) * 0.27, math.sin(a) * 0.27, 0.865), (0, 0, 1), 0.03)
    m.add(cyl((0, 0, 0.86), 0.21, 0.21, 0.08, 14, 'dark', axis='z', bevel_w=0.015))
    # The drive motor on top, the ammunition box outside with its belt over.
    m.add(cyl((0, 0.36, 0.30), 0.13, 0.13, 0.40, 12, 'armor_dark', axis='z', bevel_w=0.02))
    m.add(cyl((0, 0.36, 0.69), 0.08, 0.07, 0.04, 10, 'steel', axis='z', bevel_w=0.0))
    m.add(box((0.40, -0.10, 0.50), (0.12, 0.24, 0.26), 'armor_dark', bevel_w=0.03))
    m.add(box((0.525, -0.10, 0.50), (0.015, 0.17, 0.19), 'team', bevel_w=0.0))
    belt = [Vector(p) for p in ((0.40, 0.12, 0.54), (0.41, 0.24, 0.54), (0.35, 0.33, 0.54), (0.24, 0.32, 0.54), (0.16, 0.22, 0.54))]
    for a, b in zip(belt, belt[1:]):
        m.add(strut(a, b + (b - a).normalized() * 0.01, 0.028, 0.10, 'bare', bevel_w=0.0))
    m.group('Spin', (0, 0, 0))
    for k in range(6):
        a = 2 * math.pi * k / 6
        m.add(tube((math.cos(a) * 0.13, math.sin(a) * 0.13, 0.92), 0.05, 0.028, 1.13, 8, 'gunmetal', axis='z'))
        m.add(cyl((math.cos(a) * 0.13, math.sin(a) * 0.13, 1.99), 0.03, 0.03, 0.02, 6, 'shadowed', axis='z', bevel_w=0.0))
    for z, r in ((1.08, 0.205), (1.46, 0.205), (1.88, 0.215)):
        m.add(cyl((0, 0, z), r, r, 0.07, 14, 'dark', axis='z', bevel_w=0.012))
    m.add(cyl((0, 0, 0.92), 0.075, 0.075, 1.06, 8, 'armor_dark', axis='z', bevel_w=0.0))
    m.group('')
    point(m, 'Muzzle', (0, 0, 2.06))
    return m


def build_w_missiles():
    m = Model(62, 'MECH_W_MISSILES')
    m.add(cyl((0, 0, 0), 0.34, 0.30, 0.14, 16, 'dark', bevel_w=0.02))
    m.add(frustum((0, 0.41, 0), (0.50, 0.29, 0.58), top=(0.97, 0.95), mat='armor_dark', bevel_w=0.05))
    m.add(box((0, 0.70, 0), (0.445, 0.02, 0.51), 'shadowed', bevel_w=0.0))
    for x in (-0.46, 0.46):                          # the rim round the cells
        m.add(box((x, 0.71, 0), (0.035, 0.045, 0.55), 'armor', bevel_w=0.012))
    for z in (-0.52, 0.52):
        m.add(box((0, 0.71, z), (0.43, 0.04, 0.035), 'armor', bevel_w=0.0))
    for i in range(4):
        for j in range(2):
            x, z = -0.33 + i * 0.22, -0.24 + j * 0.48
            m.add(tube((x, 0.686, z), 0.098, 0.078, 0.07, 12, 'steel'))
            m.add(cyl((x, 0.69, z), 0.070, 0.010, 0.072, 10, 'glow_amber', bevel_w=0.0))            # a warhead's nose in each
    # The lid in two halves, folded down the flanks on its hinges, in the wing's colour.
    for side in (1, -1):
        lid = box((0.535 * side, 0.46, 0), (0.022, 0.22, 0.50), 'team', bevel_w=0.012)
        m.add(lid)
        for z in (-0.30, 0.30):
            m.add(cyl((0.525 * side, 0.70, z - 0.07), 0.035, 0.035, 0.14, 8, 'bare', axis='z', bevel_w=0.0))
            m.add(box((0.56 * side, 0.44, z), (0.012, 0.15, 0.035), 'armor_dark', bevel_w=0.0))
    m.add(box((0, 0.44, 0.575), (0.34, 0.15, 0.02), 'armor', bevel_w=0.012))
    m.add(box((0, 0.50, 0.595), (0.24, 0.03, 0.015), 'glow_amber', bevel_w=0.0))
    louvres(m, (0, 0.42, -0.565), 0.30, 0.11, 3)
    point(m, 'Muzzle', (0, 0.78, 0))
    return m


def build_w_mortar():
    m = Model(63, 'MECH_W_MORTAR')
    m.add(cyl((0, 0, 0), 0.42, 0.38, 0.14, 18, 'armor_dark', bevel_w=0.03))
    m.add(tube((0, 0.12, 0), 0.40, 0.30, 0.05, 18, 'steel'))
    for k in range(8):
        a = math.radians(45 * k + 22.5)
        stud(m, (math.cos(a) * 0.35, 0.165, math.sin(a) * 0.35), (0, 1, 0), 0.028)
    d = Vector((0, math.sin(math.radians(55)), math.cos(math.radians(55))))
    base = Vector((0, 0.38, -0.10))
    for side in (1, -1):
        m.add(loft([[Vector((x, y, z)) for y, z in ((0.10, 0.28), (0.34, 0.22), (0.56, 0.02), (0.56, -0.20), (0.34, -0.32), (0.10, -0.32))] for x in (0.325 * side, 0.395 * side)], 'armor', 0.015))
        m.add(cyl((0.385 * side if side > 0 else -0.425, base.y, base.z), 0.12, 0.12, 0.04, 12, 'bare', axis='x', bevel_w=0.0))
    m.group('Tube', tuple(base))
    m.add(rod(base - d * 0.25, base + d * 0.30, 0.30, 0.30, 16, 'armor_dark', bevel_w=0.04))
    m.add(rod(base + d * 0.25, base + d * 1.45, 0.24, 0.22, 16, 'armor', bevel_w=0.0))
    m.add(align(tube((0, 0, 0), 0.285, 0.185, 0.22, 16, 'dark'), d, base + d * 1.40))
    m.add(rod(base + d * 1.43, base + d * 1.47, 0.19, 0.19, 16, 'shadowed', bevel_w=0.0))
    m.add(rod(base + d * 0.66, base + d * 0.84, 0.275, 0.275, 16, 'team', bevel_w=0.015))
    up = Vector((0, d.z, -d.y))
    for side in (1, -1):                             # two recoil cylinders over the tube
        o = up * 0.27 + Vector((0.12 * side, 0, 0))
        m.add(rod(base + d * 0.15 + o, base + d * 0.72 + o, 0.065, 0.065, 10, 'armor_dark', bevel_w=0.0))
        m.add(rod(base + d * 0.70 + o, base + d * 1.18 + o, 0.035, 0.035, 8, 'bare', bevel_w=0.0))
    m.add(align(box((0, 0, 0), (0.20, 0.05, 0.06), 'armor_dark', bevel_w=0.015), d, base + d * 1.18 + up * 0.26))
    m.group('')
    point(m, 'Muzzle', tuple(base + d * 1.66))
    return m


def build_w_laser():
    m = Model(64, 'MECH_W_LASER')
    mount_block(m)
    m.add(along(0.28, 1.02, ((0, 0.25, 0.24, 0.24), (0.15, 0.28, 0.27, 0.26), (0.75, 0.26, 0.25, 0.24), (1, 0.18, 0.17, 0.17)), 'armor'))
    m.add(box((0.28, 0.04, 0.58), (0.02, 0.12, 0.20), 'team', bevel_w=0.01))
    for k in range(5):                               # cooling fins
        m.add(box((0, 0.27, 0.44 + k * 0.085), (0.17, 0.055, 0.018), 'steel', bevel_w=0.0))
    for side in (1, -1):                             # the leads, socket to socket
        m.add(align(cyl((0, 0, 0), 0.06, 0.06, 0.06, 8, 'dark', bevel_w=0.0), (side, 0.2, 0), (0.25 * side, -0.10, 0.42)))
        m.add(hose((0.29 * side, -0.09, 0.42), (0.12 * side, -0.10, 0.10), (0.13 * side, -0.13, 1.26), (0.16 * side, -0.14, -0.22), 0.04))
    m.add(cyl((0, 0, 0.95), 0.12, 0.10, 1.62, 14, 'gunmetal', axis='z', bevel_w=0.015))
    for k, z in enumerate((1.12, 1.38, 1.64, 1.90)):
        r = 0.20 - k * 0.012
        m.add(tube((0, 0, z - 0.035), r, 0.10, 0.04, 14, 'dark', axis='z'))
        m.add(cyl((0, 0, z), r - 0.02, r - 0.02, 0.08, 14, 'glow_cyan', axis='z', bevel_w=0.0))
        m.add(tube((0, 0, z + 0.075), r, 0.10, 0.04, 14, 'dark', axis='z'))
        m.add(box((0, -0.20 + k * 0.008, z + 0.04), (0.035, 0.05, 0.068), 'armor_dark', bevel_w=0.0))
    m.add(box((0, -0.235, 1.50), (0.045, 0.03, 0.58), 'armor_dark', bevel_w=0.012))                   # the lower rail
    m.add(tube((0, 0, 2.46), 0.165, 0.095, 0.26, 14, 'dark', axis='z'))
    m.add(cyl((0, 0, 2.60), 0.10, 0.10, 0.10, 14, 'glow_cyan', axis='z', bevel_w=0.0))
    for k in range(3):                               # the lens's claws
        a = math.radians(90 + 120 * k)
        m.add(strut((math.cos(a) * 0.17, math.sin(a) * 0.17, 2.36), (math.cos(a) * 0.15, math.sin(a) * 0.15, 2.72), 0.03, 0.03, 'armor', bevel_w=0.0))
    point(m, 'Muzzle', (0, 0, 2.74))
    return m


def build_w_flamer():
    m = Model(65, 'MECH_W_FLAMER')
    mount_block(m)
    for side in (1, -1):                             # two strapped bottles on the gun, clear of the arm and of the beak over a chest mount
        x = 0.145 * side
        m.add(cyl((x, 0.25, 0.70), 0.125, 0.125, 0.66, 14, 'rust', axis='z', bevel_w=0.035))
        m.add(cyl((x, 0.25, 1.05), 0.06, 0.045, 0.07, 10, 'steel', axis='z', bevel_w=0.0))
        m.add(hose((x, 0.25, 1.06), (0, 0.0, 0.16), (0.06 * side, 0.03, 1.28), (0, 0.16, 0.0), 0.028))
        for z in (0.52, 0.88):
            m.add(tube((x, 0.25, z), 0.137, 0.115, 0.05, 14, 'armor_dark', axis='z'))
    m.add(along(0.28, 1.14, ((0, 0.22, 0.20, 0.20), (0.15, 0.24, 0.22, 0.22), (0.80, 0.22, 0.20, 0.20), (1, 0.16, 0.15, 0.15)), 'armor_dark', y=-0.06))
    both(m, keel_plate([(0.22, 0.16), (0.26, 0.04), (0.18, -0.17)], 0.03, 0.04, 'team', (0.245, -0.05, 0.72), (1, 0, 0)))
    m.add(cyl((0, -0.06, 1.10), 0.13, 0.085, 0.64, 12, 'gunmetal', axis='z', bevel_w=0.0))
    m.add(tube((0, -0.06, 1.50), 0.135, 0.105, 0.38, 14, 'dark', axis='z'))                           # the pierced shroud
    for i in range(2):
        for k in range(6):
            a = math.radians(60 * k + 30 * i)
            m.add(align(cyl((0, -0.01, 0), 0.028, 0.028, 0.014, 6, 'shadowed', bevel_w=0.0), (math.cos(a), math.sin(a), 0), (math.cos(a) * 0.131, -0.06 + math.sin(a) * 0.131, 1.60 + i * 0.13)))
    m.add(cyl((0, -0.06, 1.70), 0.10, 0.10, 0.06, 12, 'shadowed', axis='z', bevel_w=0.0))
    m.add(sweep([(0, -0.22, 1.02), (0, -0.25, 1.14), (0, -0.25, 1.66), (0, -0.215, 1.80)], 0.024, 'bare', 6))      # the pilot's pipe
    m.add(box((0, -0.205, 1.82), (0.03, 0.03, 0.05), 'glow_warm', bevel_w=0.0))
    point(m, 'Muzzle', (0, -0.06, 1.92))
    return m


def build_w_railgun():
    m = Model(66, 'MECH_W_RAILGUN')
    mount_block(m)
    m.add(along(0.28, 1.00, ((0, 0.26, 0.27, 0.25), (0.14, 0.30, 0.31, 0.28), (0.82, 0.29, 0.30, 0.27), (1, 0.24, 0.24, 0.20)), 'armor_dark', y=0.02))
    for side in (1, -1):                             # the capacitor rows, lit at their ends
        for k in range(3):
            z = 0.46 + k * 0.17
            m.add(cyl((0.27 * side if side > 0 else -0.36, 0.02, z), 0.075, 0.075, 0.09, 10, 'glow_cyan', axis='x', bevel_w=0.0))
            m.add(tube((0.27 * side if side > 0 else -0.345, 0.02, z), 0.092, 0.07, 0.075, 10, 'steel', axis='x'))
    m.add(box((0, 0.335, 0.62), (0.15, 0.03, 0.26), 'team', bevel_w=0.01))
    both(m, keel_plate([(0.20, 0.17), (0.28, 0.05), (0.16, -0.20)], 0.03, 0.04, 'armor', (0.33, 0.06, 1.04), (1, 0, 0)))
    both(m, box((0.27, 0.05, 0.96), (0.05, 0.06, 0.06), 'armor_dark', bevel_w=0.0))
    m.group('Barrel', (0, 0.05, 0.95))
    for side in (1, -1):
        m.add(box((0.12 * side, 0.05, 2.25), (0.045, 0.11, 1.40), 'gunmetal', bevel_w=0.015))
        m.add(frustum((0.12 * side, 0.05, 3.60), (0.06, 0.125, 0.06), mat='dark', bevel_w=0.012))
    for k in range(5):                               # clamps in two halves, bolted through
        z = 1.05 + k * 0.58
        m.add(box((0, 0.05, z), (0.20, 0.155, 0.055), 'armor', bevel_w=0.015))
        m.add(box((0, 0.21, z), (0.07, 0.025, 0.04), 'armor_dark', bevel_w=0.0))
        for side in (1, -1):
            stud(m, (0.205 * side, 0.05, z), (side, 0, 0), 0.032)
    m.add(box((0, 0.05, 2.25), (0.025, 0.025, 1.34), 'glow_cyan', bevel_w=0.0))
    m.add(box((0, -0.10, 2.10), (0.03, 0.025, 1.06), 'armor_dark', bevel_w=0.0))
    m.group('')
    point(m, 'Muzzle', (0, 0.05, 3.72))
    return m


def build_w_flametower():
    """The Flame Tower: a flame turret on its own ring, on a shoulder or the back. The
    Turret group turns on its own (MechView swings it onto its target), so it can
    burn what comes up behind the Mech while its arms fight ahead."""
    m = Model(67, 'MECH_W_FLAMETOWER')
    m.add(cyl((0, 0, 0), 0.44, 0.40, 0.12, 20, 'armor_dark', bevel_w=0.03))
    m.add(cyl((0, 0.11, 0), 0.37, 0.37, 0.05, 20, 'team', bevel_w=0.0))
    for k in range(8):
        a = math.radians(45 * k)
        stud(m, (math.cos(a) * 0.415, 0.06, math.sin(a) * 0.415), (math.cos(a), 0.1, math.sin(a)), 0.026)
    m.group('Turret', (0, 0.17, 0))
    m.add(cyl((0, 0.165, 0), 0.34, 0.32, 0.06, 18, 'dark', bevel_w=0.0))
    m.add(limb((0, 0.42, -0.42), (0, 0.42, 0.38), (0, 1, 0), ((0, 0.24, 0.17, 0.20), (0.25, 0.30, 0.25, 0.23), (0.65, 0.29, 0.24, 0.23), (1, 0.22, 0.13, 0.17)), 'armor'))
    for side in (1, -1):
        # Cheek shields, the pierced nozzles with their pilot lights, the gel bottles behind.
        m.add(keel_plate([(0.24, 0.23), (0.31, 0.06), (0.22, -0.20)], 0.03, 0.05, 'armor_lit', (0.355 * side, 0.42, 0.10), (side, 0, 0)))
        m.add(cyl((0.28 * side if side > 0 else -0.345, 0.42, 0.10), 0.07, 0.07, 0.065, 10, 'steel', axis='x', bevel_w=0.0))
        x = 0.14 * side
        m.add(cyl((x, 0.46, 0.28), 0.065, 0.055, 0.62, 10, 'gunmetal', axis='z', bevel_w=0.0))
        m.add(tube((x, 0.46, 0.64), 0.095, 0.07, 0.40, 12, 'dark', axis='z'))
        for k in range(4):
            a = math.radians(45 + 90 * k)
            m.add(align(cyl((0, -0.01, 0), 0.024, 0.024, 0.013, 6, 'shadowed', bevel_w=0.0), (math.cos(a), math.sin(a), 0), (x + math.cos(a) * 0.091, 0.46 + math.sin(a) * 0.091, 0.80)))
        m.add(box((x, 0.355, 0.99), (0.025, 0.02, 0.03), 'glow_warm', bevel_w=0.0))
        m.add(rod((x, 0.355, 0.36), (x, 0.355, 0.98), 0.015, 0.015, 6, 'bare', bevel_w=0.0))
        m.add(cyl((0.19 * side, 0.40, -0.88), 0.13, 0.13, 0.52, 14, 'rust', axis='z', bevel_w=0.03))
        m.add(tube((0.19 * side, 0.40, -0.72), 0.142, 0.12, 0.05, 14, 'armor_dark', axis='z'))
        m.add(cyl((0.19 * side, 0.40, -0.38), 0.07, 0.07, 0.05, 10, 'steel', axis='z', bevel_w=0.0))
        m.add(hose((0.21 * side, 0.50, -0.44), (0.02 * side, 0.18, 0.06), (0.15 * side, 0.52, 0.34), (0, 0.14, -0.16), 0.028))
    m.add(skin([(-0.17, 0.665, -0.18), (0.17, 0.665, -0.18), (0.17, 0.655, 0.08), (-0.17, 0.655, 0.08)], 0.0, 0.03, 'team', (0, 0.4, 0)))
    m.add(box((0, 0.64, 0.22), (0.05, 0.03, 0.05), 'glow_warm', bevel_w=0.0))
    m.group('')
    point(m, 'Muzzle', (0, 0.46, 1.08))
    return m


# ================================================================ the Mech Bay
def build_mech_bay():
    """The Mech Bay: a servicing gantry and drop beacon on an octagonal pad.

    Two tall towers carry a bridge with a crane trolley (UnitView's Trolley) and
    the repair arms; a radar dish turns on the right tower (Head); the gun tower
    stands at the rear left, its head a separate model (MECH_BAY_GUN). Banners in
    the team's colour hang from the towers: the order's standard."""
    m = Model(70, 'MECH_BAY')
    m.add(cyl((0, 0, 0), 4.20, 4.00, 0.34, 8, 'dark', bevel_w=0.08, bevel_seg=3))
    deck = cyl((0, 0.34, 0), 3.80, 3.72, 0.14, 8, 'armor_dark', bevel_w=0.03)
    m.add(deck)
    m.add(ring_flat((0, 0.48, 0), 3.30, 3.62, 8, 'team', thickness=0.03))
    for k in range(8):
        a = B.face_angle(k, 8)
        m.add(box((math.cos(a) * 3.95, 0.20, math.sin(a) * 3.95), (0.10, 0.06, 0.10), 'glow_amber', bevel_w=0.0))
    # The cradle in the middle: a lift platform with a lit ring.
    m.add(cyl((0, 0.48, 0.3), 1.70, 1.62, 0.18, 16, 'steel', bevel_w=0.03))
    m.add(ring_flat((0, 0.66, 0.3), 1.30, 1.46, 20, 'glow_cyan', thickness=0.02))
    for side in (1, -1):
        x = 2.85 * side
        # Tower: a tapering lattice-ish column of stacked blocks.
        m.add(frustum((x, 2.20, -0.70), (0.62, 2.20, 0.70), top=(0.62, 0.66), mat='armor', bevel_w=0.14, bevel_seg=3))
        B_panel = frustum((x, 4.70, -0.70), (0.48, 0.30, 0.52), top=(0.8, 0.8), mat='armor_dark', bevel_w=0.05)
        m.add(B_panel)
        for k in range(4):
            m.add(box((x - 0.63 * side, 0.9 + k * 0.95, -0.70), (0.02, 0.30, 0.40), 'shadowed', bevel_w=0.0))
        # The banner: the order's standard in the team's colour, with a lit sigil.
        m.add(box((x + 0.66 * side, 2.60, -0.70), (0.03, 1.30, 0.38), 'team', bevel_w=0.01))
        m.add(box((x + 0.70 * side, 3.05, -0.70), (0.02, 0.18, 0.18), 'glow_warm', bevel_w=0.0))
        m.add(box((x + 0.70 * side, 1.40, -0.70), (0.02, 0.05, 0.30), 'dark', bevel_w=0.0))
        # Buttresses and pipes.
        m.add(strut((x, 0.4, 0.8), (x, 2.8, -0.05), 0.10, 0.18, 'armor_dark', bevel_w=0.03))
        m.add(rod((x - 0.40 * side, 0.45, -1.5), (x - 0.40 * side, 4.3, -1.5), 0.08, 0.08, 8, 'steel', bevel_w=0.0))
    # The bridge across the towers, with the crane trolley and the repair arms.
    m.add(box((0, 5.20, -0.70), (3.30, 0.26, 0.34), 'armor_dark', bevel_w=0.10, bevel_seg=3))
    m.add(box((0, 5.48, -0.70), (3.10, 0.04, 0.10), 'team', bevel_w=0.01))
    for k in range(7):
        m.add(box((-2.4 + k * 0.8, 4.92, -0.70), (0.04, 0.04, 0.30), 'glow_amber' if k % 2 == 0 else 'dark', bevel_w=0.0))
    m.group('Trolley', (-1.7, 4.85, -0.70))
    m.add(box((-1.7, 4.80, -0.70), (0.42, 0.18, 0.42), 'steel', bevel_w=0.03))
    m.add(rod((-1.7, 4.62, -0.70), (-1.7, 3.30, -0.70), 0.05, 0.05, 8, 'dark', bevel_w=0.0))
    m.add(box((-1.7, 3.20, -0.70), (0.24, 0.12, 0.24), 'armor_dark', bevel_w=0.02))
    m.add(box((-1.7, 3.06, -0.70), (0.10, 0.05, 0.10), 'glow_cyan', bevel_w=0.0))
    m.group('')
    # Repair arms reaching out over the front.
    for side in (1, -1):
        base = Vector((1.9 * side, 5.0, -0.4))
        elbow = Vector((2.3 * side, 5.6, 1.6))
        hand = Vector((2.0 * side, 4.2, 3.0))
        m.add(strut(base, elbow, 0.12, 0.14, 'armor', bevel_w=0.03))
        m.add(strut(elbow, hand, 0.09, 0.10, 'armor_dark', bevel_w=0.02))
        m.add(cyl(tuple(hand - Vector((0, 0.25, 0))), 0.12, 0.05, 0.25, 8, 'bare', bevel_w=0.0))
        m.add(box(tuple(hand - Vector((0, 0.30, 0))), (0.05, 0.05, 0.05), 'glow_cyan', bevel_w=0.0))
        point(m, 'Arm' + ('R' if side > 0 else 'L'), tuple(hand - Vector((0, 0.32, 0))))
    # The radar on the right tower.
    m.add(cyl((2.85, 5.00, -0.70), 0.18, 0.18, 0.60, 10, 'steel', bevel_w=0.0))
    m.group('Head', (2.85, 5.60, -0.70))
    dish = cyl((2.85, 5.60, -0.70), 0.08, 0.62, 0.22, 16, 'armor_lit', bevel_w=0.0)
    B.rot(dish, math.radians(-60), 'X', (2.85, 5.60, -0.70))
    m.add(dish)
    m.add(box((2.85, 5.70, -0.40), (0.05, 0.05, 0.05), 'glow_amber', bevel_w=0.0))
    m.group('')
    # The gun tower, rear left.
    gx, gz = -2.55, -2.35
    m.add(cyl((gx, 0.34, gz), 1.05, 0.86, 1.8, 16, 'armor_dark', bevel_w=0.08, bevel_seg=3))
    m.add(cyl((gx, 2.14, gz), 0.78, 0.66, 2.5, 16, 'armor', bevel_w=0.07, bevel_seg=3))
    m.add(ring_flat((gx, 3.2, gz), 0.72, 0.84, 16, 'team', thickness=0.06))
    m.add(cyl((gx, 4.64, gz), 0.70, 0.70, 0.14, 12, 'steel', bevel_w=0.02))
    point(m, 'GunMount', (gx, 4.78, gz))
    # Containers and a fuel stack for bulk.
    m.add(box((2.3, 0.85, -2.6), (0.70, 0.40, 0.45), 'rust', bevel_w=0.04))
    m.add(box((2.3, 1.40, -2.6), (0.60, 0.16, 0.40), 'armor_dark', bevel_w=0.03))
    m.add(cyl((0.4, 0.48, -2.9), 0.42, 0.42, 1.6, 12, 'steel', bevel_w=0.03))
    m.add(cyl((1.2, 0.48, -2.9), 0.36, 0.36, 1.3, 12, 'steel', bevel_w=0.03))
    point(m, 'Beacon', (0, 0.70, 0.3))
    return m


def build_mech_bay_gun():
    m = Model(71, 'MECH_BAY_GUN')
    body = frustum((0, 0.40, -0.10), (0.62, 0.36, 0.70), top=(0.74, 0.72), shift=(0, -0.08), mat='armor', bevel_w=0.05)
    B.panel(body, 'y', 1, 0.10, -0.02, 'armor_lit')
    m.add(body)
    m.add(box((0, 0.80, -0.55), (0.40, 0.03, 0.18), 'team', bevel_w=0.01))
    m.add(box((0, 0.46, 0.62), (0.30, 0.06, 0.02), 'glow_amber', bevel_w=0.0))
    m.group('Barrels', (0, 0.42, 0.55))
    for side in (1, -1):
        m.add(cyl((0.24 * side, 0.42, 0.50), 0.10, 0.085, 1.30, 12, 'gunmetal', axis='z', bevel_w=0.015))
        m.add(cyl((0.24 * side, 0.42, 1.74), 0.13, 0.13, 0.22, 12, 'dark', axis='z', bevel_w=0.02))
    m.group('')
    return m


BUILDERS = [build_legs_biped, build_legs_quad, build_tracks, build_hover,
            build_frame_light, build_frame_medium, build_frame_heavy,
            build_w_autocannon, build_w_gatling, build_w_missiles, build_w_mortar, build_w_laser, build_w_flamer, build_w_railgun,
            build_w_flametower,
            build_mech_bay, build_mech_bay_gun]

CHUNKS = {'MECH_BAY': 10}


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    out_dir = argv[0] if argv else os.path.join(os.getcwd(), 'Assets', 'StarForge', 'Art', 'Models')
    blend_path = argv[1] if len(argv) > 1 else None
    os.makedirs(out_dir, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)

    models = [fn() for fn in BUILDERS]   # all built before any is exported (see export_fbx)
    meta = {}
    for i, model in enumerate(models):
        slots, rad, top = E.prepare(model)
        E.bake_ao(model, rad)
        objs, tris = E.export_groups(model, slots, out_dir)
        chunks = E.export_chunks(model, slots, CHUNKS[model.name], out_dir) if model.name in CHUNKS else []
        for o in objs[1:]:
            o.name = '%s_%s' % (model.name, o.name)
        for o in chunks:
            o.name = '%s_%s' % (model.name, o.name)
            o.location += Vector((i * 8.0, 14.0, 0.0))
        objs[0].location.x = i * 8.0
        meta[model.name] = {'radius': round(rad, 3), 'height': round(top, 3), 'triangles': tris,
                            'materials': E.fbx_slots(slots),
                            'groups': {g: [round(c, 3) for c in p] for g, p in model.groups.items()},
                            'points': {k: list(v) for k, v in POINTS.get(model.name, {}).items()},
                            'chunks': len(chunks)}
        print('%-20s tris=%6d radius=%5.2f height=%5.2f groups=%s points=%s' % (
            model.name, tris, rad, top, ','.join(sorted(model.groups)) or '-', ','.join(sorted(POINTS.get(model.name, {}))) or '-'))
    frames = {k: {'scale': FRAME_SCALE[k], 'mounts': [[n, kd, [c * FRAME_SCALE[k] for c in xyz]] for n, kd, xyz in v]}
              for k, v in FRAME_MOUNTS.items()}
    meta['_frames'] = frames
    with open(os.path.join(out_dir, 'mechs.json'), 'w') as fh:
        json.dump(meta, fh, indent=2)
    if blend_path:
        bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    print('exported %d mech models to %s' % (len(models), out_dir))


if __name__ == '__main__':
    main()
