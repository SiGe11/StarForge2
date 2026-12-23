"""build_shirt_rig.py -- a soldier out of the iron: shirt, field trousers, boots, a kitbag. Rigged.

    Blender --background --factory-startup --python-expr "import sys; sys.dont_write_bytecode=True" \
        --python Tools/blender/build_shirt_rig.py -- preview <png> [front|side|back|body|face] [Clip] [SHIRT_A|SHIRT_B|SHIRT_C]
    ... -- export <out_dir> SHIRT_A|SHIRT_B|SHIRT_C

Who (docs/campaign/campaign-scripts.md): the replacements who step off the lift in walk 1; later the men and women who go
down out of their iron between the lines, and the burial parties (docs/lore/starforge-lore.md, section 4). Nothing on them
says which wing they serve.

Everything but the clothes is build_celebrant_rig.py's: the skeleton (KayKit's Rig_Medium refitted to 1.70 m, CC0), the
face and hands (Blender Studio's "Body Female - Realistic", Dan Ulrich, CC0; reshaped for each, as the celebrants' are) and
the clips, which are not written here: these files are mesh and the same skeleton and play SF_CELEBRANT_RIG's Idle and Walk.
Those clips carry a lamp in the right hand, on the `Lamp` bone: here the kitbag hangs there by its handles.
At most two bones a vertex, as hers.
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy
from mathutils import Vector

import build_celebrant_rig as C

SHIRT, TROUSERS, BOOT, BELT, BAG = 'linen', 'canvas', 'rust', 'rust', 'canvas'
MEDIUM = (1.0,) * 8
PEOPLE = {
    # Cade: young, cropped, a jaw to him.
    'SHIRT_A': dict(file='SF_SHIRT_RIG', skin='skin', hair='hair', build=(1.08, 1.07, 0.98, 1.00, 1.05, 1.0, 1.0, 1.0), sleeve=1.05, crop=0.007,
                    face=dict(wide=0.02, jaw=0.13, chin=0.004, brow=0.003, brow_low=0.003, nose=0.002, lips=-0.0025, eye=-0.12, cheek=-0.002)),
    # Broad and past forty, going grey.
    'SHIRT_B': dict(file='SF_SHIRT_B_RIG', skin='skin_pale', hair='hair_grey', build=(1.14, 1.16, 1.10, 1.16, 1.24, 1.16, 1.06, 1.04), sleeve=1.16, crop=0.004,
                    face=dict(wide=0.06, jaw=0.17, jowl=0.005, chin=0.004, brow=0.004, brow_low=0.003, nose=0.004, nose_w=0.18, lips=-0.003, eye=-0.18)),
    # A dark, slight woman, her hair tied back.
    'SHIRT_C': dict(file='SF_SHIRT_C_RIG', skin='skin_dark', hair='hair', build=(0.99, 0.97, 0.98, 0.95, 0.95, 0.97, 0.99, 0.98), sleeve=0.96, crop=0.010, tied=True,
                    face=dict(wide=0.01, nose_w=0.20, bridge=-0.002, lips=0.003, cheek=0.003)),
}
for _p in PEOPLE.values():
    _p.update(kit=False, stole=False)
C.WOMEN.update(PEOPLE)

HEAD, CHEST, HIPS = {'head': 1.0}, C.CHEST, C.HIPS


def tube(M, path, seg, mat, axis_out):
    """Rings along `path`: (centre, half across, half along y or z, weights); `axis_out` winds the faces outward."""
    first = len(M.f)
    rows = []
    for c, rx, ry, w in path:
        rows.append(([M.vert((c[0] + rx * math.sin(2 * math.pi * i / seg), c[1] - ry * math.cos(2 * math.pi * i / seg), c[2]), w) for i in range(seg)], True))
    M.skin(rows, mat)
    M.orient(first, axis_out)
    return rows


def build_hair(M, section):
    """Cropped to the skull (tied: a tail at the nape). The scan's head is cut off behind the ears, so this closes it."""
    crown = C.NECK.z + (C.H - C.NECK.z) * C.HEAD_SCALE
    top = section(crown - 0.012)
    cy = (top[1] + top[2]) * 0.5
    pad = C.W['crop']
    wide = section(1.605)

    def shell(z, half_open, p=pad, w=HEAD, seg=12, hang=False):
        rx, yf, yb = section(z)
        if hang:
            rx, yb = min(rx, wide[0]) - 0.004, min(yb, wide[2]) - 0.006
        row = C.ring(M, z, rx + p, (yb - yf) * 0.5 + p, (yf + yb) * 0.5, w, seg, half_open, 360.0 - half_open)
        if not row[1]:                                  # the hairline goes down into the skin
            for i in (row[0][0], row[0][-1]):
                v, mid = M.v[i], (yf + yb) * 0.5
                k = 1.0 - (p + 0.007) / math.hypot(v.x, v.y - mid)
                M.v[i] = Vector((v.x * k, mid + (v.y - mid) * k, v.z))
        return row

    M.part('hair', 60)
    first = len(M.f)
    tip = M.vert((0.0, cy, crown + pad - 0.001), HEAD)
    rows = [shell(crown - 0.012, 0), shell(1.700, 0), shell(1.676, 14), shell(1.655, 44), shell(1.615, 62), shell(1.575, 86), shell(1.535, 104, hang=True)]
    M.fan(rows[0], tip, C.HAIR)
    M.skin(rows, C.HAIR)
    M.face((rows[1][0][0], rows[2][0][0], rows[2][0][-1]), C.HAIR)   # where the closed rows open at the brow
    M.orient(first, lambda c: Vector((0.0, cy, 1.60)))
    # Behind the face's cut edge, just under its skin: the jaw's corner and the side of the head, down into the collar.
    M.part('skin', 180)
    first = len(M.f)
    def behind(z, y0=-0.052, p=-0.002):
        """The head's own section from `y0` (a little before the cut edge) back."""
        rx, yf, yb = section(z)
        rx, yb = min(rx, wide[0]), min(yb, wide[2])
        cy_, ry_ = (yf + yb) * 0.5, (yb - yf) * 0.5 + p
        at = math.degrees(math.acos(max(-1.0, min(1.0, (cy_ - y0) / ry_))))
        return C.ring(M, z, rx + p, ry_, cy_, HEAD if z > 1.49 else {'head': 0.8, 'chest': 0.2}, 12, at, 360.0 - at)

    nape = [behind(1.640), behind(1.600), behind(1.560), behind(1.525), behind(1.495), C.ring(M, 1.468, 0.055, 0.058, 0.022, {'head': 0.5, 'chest': 0.5}, 14, 35, 325),
            C.ring(M, 1.440, 0.056, 0.056, 0.022, CHEST, 14, 35, 325)]
    M.skin(nape, C.SKIN)
    M.orient(first, C.axis_z(0.02))
    # Ears: a flat oval each side, its rim a little out from the head.
    for s in (1, -1):
        side, front, _ = section(1.565)
        at = Vector((s * (side - 0.015), front + 0.098, 1.568))
        first = len(M.f)
        rim = [M.vert(at + Vector((s * (0.010 + 0.004 * math.sin(a)), 0.016 * math.cos(a) + 0.004 * math.sin(a), 0.029 * math.sin(a))), HEAD) for a in [2 * math.pi * i / 8 for i in range(8)]]
        root = [M.vert(at + Vector((-s * 0.006, 0.011 * math.cos(a) - 0.003, 0.022 * math.sin(a))), HEAD) for a in [2 * math.pi * i / 8 for i in range(8)]]
        M.skin([(rim, True), (root, True)], C.SKIN)
        M.fan((rim, True), M.vert(at + Vector((s * 0.006, 0.0, 0.0)), HEAD), C.SKIN)
        M.orient(first, lambda c: at + Vector((-s * 0.02, 0.0, 0.0)))
    if C.W.get('tied'):
        M.part('hair', 60)
        first = len(M.f)
        yb = section(1.600)[2] + pad
        tail = [((0.0, yb - 0.006, 1.612), 0.018, 0.016, HEAD), ((0.0, yb + 0.030, 1.596), 0.027, 0.020, HEAD),
                ((0.0, yb + 0.030, 1.540), 0.024, 0.016, HEAD), ((0.0, yb + 0.012, 1.480), 0.008, 0.007, HEAD)]
        tube(M, tail, 6, C.HAIR, lambda c: Vector((0.0, yb + 0.018, c.z)))


def build_shirt(M):
    """An open collar, the body bloused over the belt, both from the alb's own rings above her waist."""
    M.part('alb', 45)
    first = len(M.f)
    rows = [C.ring(M, C.neckline, C.NECK_RX, C.NECK_RY, C.NECK_CY, CHEST, angles=C.ALB_ANGLES)]
    for r in range(5):
        rows.append(([M.vert(p, w) for p, w in C.alb_ring(r)], True))
    z, rx, ry, cy, _ = C.ALB[4]
    waist = {'spine': 0.3, 'hips': 0.7}
    rows.append(C.ring(M, 1.010, rx + 0.012, ry + 0.012, cy, waist, angles=C.ALB_ANGLES))
    rows.append(C.ring(M, 0.992, rx - 0.002, ry - 0.002, cy, waist, angles=C.ALB_ANGLES))
    M.skin(rows, SHIRT)
    M.orient(first, C.axis_z())
    # The collar: stands at the nape, falls open at the breastbone.
    M.part('collar', 40)
    first = len(M.f)
    def up(a):
        return C.neckline(a) + 0.028 * smooth_back(a) + 0.006
    low = C.ring(M, lambda a: C.neckline(a) - 0.004, C.NECK_RX + 0.004, C.NECK_RY + 0.004, C.NECK_CY, CHEST, angles=C.ALB_ANGLES)
    top = C.ring(M, up, C.NECK_RX - 0.004, C.NECK_RY - 0.002, C.NECK_CY, CHEST, angles=C.ALB_ANGLES)
    out = C.ring(M, lambda a: C.neckline(a) - 0.012, C.NECK_RX + 0.020, C.NECK_RY + 0.020, C.NECK_CY, CHEST, angles=C.ALB_ANGLES)
    M.skin([top, out], SHIRT)
    M.orient(first, C.axis_z(C.NECK_CY))
    first = len(M.f)
    M.skin([top, low], SHIRT)
    M.orient(first, C.axis_z(C.NECK_CY), inward=True)
    # The lining, down to the skin.
    M.part('lining', 40)
    first = len(M.f)
    rim = C.ring(M, C.neckline, C.NECK_RX, C.NECK_RY, C.NECK_CY, CHEST, angles=C.ALB_ANGLES)
    deep = C.ring(M, lambda a: C.neckline(a) - 0.024, C.NECK_RX - 0.030, C.NECK_RY - 0.024, C.NECK_CY, CHEST, angles=C.ALB_ANGLES)
    M.skin([rim, deep], SHIRT)
    M.orient(first, C.axis_z(C.NECK_CY), inward=True)


def smooth_back(a):
    """1 at the nape, 0 at the breastbone."""
    return C.smooth((1.0 - math.cos(a)) * 0.5)


def build_trousers(M):
    """Belt, seat and (left side; the right is its mirror) nothing: the legs are build_leg's."""
    z, rx, ry, cy, _ = C.ALB[4]
    M.part('belt', 50)
    first = len(M.f)
    w = {'spine': 0.25, 'hips': 0.75}
    rows = [C.ring(M, h, rx + p, ry + p, cy, w, angles=C.ALB_ANGLES) for h, p in ((1.002, -0.004), (1.000, 0.006), (0.964, 0.009), (0.962, 0.0))]
    M.skin(rows, BELT)
    M.orient(first, C.axis_z())
    M.part('dress', 50)
    first = len(M.f)
    seat = [C.ring(M, h, x, y, c, HIPS, angles=C.ALB_ANGLES) for h, x, y, c in (
        (0.975, rx + 0.001, ry + 0.001, cy), (0.925, 0.160 * C.W['build'][6], 0.120, 0.008), (0.870, 0.156 * C.W['build'][6], 0.112, 0.012), (0.815, 0.118, 0.080, 0.012))]
    M.skin(seat, TROUSERS)
    M.fan(seat[-1], M.vert((0.0, 0.012, 0.795), HIPS), TROUSERS)
    M.orient(first, lambda c: Vector((0.0, 0.01, max(c.z, 0.86))))


def build_leg(M):
    x = C.HEADS['upperleg.l'][0]
    UP, LO, FOOT, TOES = {'upperleg.l': 1.0}, {'lowerleg.l': 1.0}, {'foot.l': 1.0}, {'toes.l': 1.0}
    axis = lambda c: Vector((x, 0.006, c.z))
    k = C.W['build'][7]
    M.part('dress', 70)
    tube(M, [((x - 0.012, 0.008, 0.945), 0.066 * k, 0.098 * k, {'hips': 0.8, 'upperleg.l': 0.2}), ((x - 0.004, 0.008, 0.880), 0.083 * k, 0.108 * k, {'hips': 0.45, 'upperleg.l': 0.55}), ((x, 0.006, 0.790), 0.083 * k, 0.100 * k, UP), ((x, 0.004, 0.660), 0.072 * k, 0.082 * k, UP),
             ((x, 0.002, 0.540), 0.063 * k, 0.070 * k, UP), ((x, 0.000, 0.480), 0.060 * k, 0.066 * k, {'upperleg.l': 0.5, 'lowerleg.l': 0.5}),
             ((x, 0.006, 0.420), 0.060 * k, 0.066 * k, LO), ((x, 0.014, 0.330), 0.064 * k, 0.070 * k, LO), ((x, 0.014, 0.290), 0.054 * k, 0.060 * k, LO)], 10, TROUSERS, axis)
    # The boot: a shaft to mid-shin, its cuff, then the celebrant's shoe a size up.
    M.part('shoe', 40)
    tube(M, [((x, 0.014, 0.318), 0.054, 0.060, LO), ((x, 0.014, 0.316), 0.063, 0.069, LO), ((x, 0.014, 0.290), 0.061, 0.067, LO), ((x, 0.016, 0.190), 0.053, 0.060, LO),
             ((x, 0.018, 0.110), 0.045, 0.054, {'lowerleg.l': 0.5, 'foot.l': 0.5}), ((x, 0.010, 0.060), 0.046, 0.066, FOOT)], 10, BOOT, axis)
    first = len(M.f)
    sole = ((0.0, -0.186), (0.036, -0.162), (0.052, -0.092), (0.044, 0.056), (0.0, 0.086), (-0.042, 0.056), (-0.048, -0.092), (-0.033, -0.162))
    high = (0.052, 0.056, 0.072, 0.104, 0.112, 0.104, 0.072, 0.056)
    low = [M.vert((x + p[0], p[1], 0.0), TOES if p[1] < -0.12 else FOOT) for p in sole]
    welt = [M.vert((x + p[0], p[1], 0.022), TOES if p[1] < -0.12 else FOOT) for p in sole]
    top = [M.vert((x + p[0] * 0.86, p[1] * 0.92 + 0.002, h), TOES if p[1] < -0.12 else FOOT) for p, h in zip(sole, high)]
    M.skin([(top, True), (welt, True), (low, True)], BOOT)
    M.fan((top, True), M.vert((x, -0.03, 0.094), FOOT), BOOT)
    M.fan((low, True), M.vert((x, -0.04, 0.0), FOOT), BOOT)
    M.orient(first, lambda c: Vector((x, -0.04, 0.045)))


def build_arm(M):
    """The left sleeve, rolled above the elbow, and the bare forearm down to the scan's hand."""
    UP, LO = {'upperarm.l': 1.0}, {'lowerarm.l': 1.0}
    k = C.W['sleeve']
    S = C.SHOULDER

    def round_x(x, r, w, seg=8, dz=0.0):
        return [M.vert((x, S.y + r * math.cos(2 * math.pi * i / seg), S.z + dz + r * math.sin(2 * math.pi * i / seg)), w) for i in range(seg)], True

    along = lambda c: Vector((c.x, S.y, S.z))
    elbow = S.x + C.UPPER
    M.part('sleeve', 40)
    first = len(M.f)
    M.skin([round_x(0.112, 0.050 * k, {'chest': 0.85, 'upperarm.l': 0.15}, dz=-0.022), round_x(0.150, 0.060 * k, {'chest': 0.6, 'upperarm.l': 0.4}, dz=-0.017), round_x(0.185, 0.060 * k, {'chest': 0.35, 'upperarm.l': 0.65}, dz=-0.009),
            round_x(0.235, 0.054 * k, UP), round_x(elbow - 0.075, 0.052 * k, UP), round_x(elbow - 0.070, 0.060 * k, UP), round_x(elbow - 0.030, 0.061 * k, UP),
            round_x(elbow - 0.026, 0.044 * k, UP)], SHIRT)
    M.orient(first, along)
    M.part('skin', 180)
    first = len(M.f)
    M.skin([round_x(elbow - 0.040, 0.040 * k, UP), round_x(elbow, 0.040 * k, {'upperarm.l': 0.5, 'lowerarm.l': 0.5}), round_x(elbow + 0.060, 0.041 * k, LO),
            round_x(elbow + 0.140, 0.034 * k, LO), round_x(C.WRIST - 0.014, 0.027, LO), round_x(C.WRIST + 0.010, 0.026, {'lowerarm.l': 0.5, 'hand.l': 0.5})], C.SKIN)
    M.orient(first, along)


def build_bag(M):
    """All that came down with them: a canvas kitbag, lying along the fist's bar (the lamp's x: fore and aft once the hand
    hangs) under two handles, a strap round each end."""
    L = {'Lamp': 1.0}
    b = C.HOOK
    seg, ry, rz, down = 10, 0.080, 0.096, 0.190
    mid = b.z - down

    def hoop(x, k):
        return [M.vert((b.x + x, b.y + ry * k * math.sin(2 * math.pi * i / seg), mid + rz * k * math.cos(2 * math.pi * i / seg)), L) for i in range(seg)], True

    M.part('kit', 45)
    first = len(M.f)
    rows = [hoop(x, k) for x, k in ((-0.200, 0.80), (-0.178, 0.98), (-0.09, 1.04), (0.09, 1.02), (0.178, 0.98), (0.200, 0.80))]
    M.skin(rows, BAG)
    for row, x in ((rows[0], -0.206), (rows[-1], 0.206)):
        M.fan(row, M.vert((b.x + x, b.y, mid), L), BAG)
    M.orient(first, lambda c: Vector((max(b.x - 0.12, min(b.x + 0.12, c.x)), b.y, mid)))
    M.part('strap', 0)
    for x in (-0.100, 0.100):
        first = len(M.f)
        M.skin([hoop(x + d, 1.11) for d in (-0.014, 0.014)], BELT)
        M.orient(first, lambda c: Vector((c.x, b.y, mid)))
    M.box((b.x - 0.052, b.y - 0.012, b.z - 0.016), (b.x + 0.052, b.y + 0.012, b.z + 0.004), BELT, L)
    for s in (-1, 1):
        first = len(M.f)
        a, z = Vector((b.x + s * 0.050, b.y, b.z - 0.006)), Vector((b.x + s * 0.100, b.y, mid + rz * 1.02))
        M.skin([([M.vert(p + Vector((dx, dy, 0.0)), L) for dx, dy in ((-0.004, -0.011), (0.004, -0.011), (0.004, 0.011), (-0.004, 0.011))], True) for p in (a, z)], BELT)
        M.orient(first, lambda c: (a + z) * 0.5)


def build(arm, name='SHIRT_A'):
    C.set_woman(name)
    M = C.Mesh()
    body = C.load_body()
    section = C.build_head(M, body)
    for i, v in enumerate(M.v):                      # the scan's shoulders lay under a veil there: here, well inside the shirt
        if v.z < 1.425:
            k = 1.0 - 0.45 * C.smooth((1.425 - v.z) / 0.03)
            M.v[i] = Vector((v.x * k, 0.012 + (v.y - 0.012) * k, v.z))
    C.build_hands(M, body)
    bpy.data.objects.remove(body, do_unlink=True)
    build_hair(M, section)
    build_shirt(M)
    build_trousers(M)
    v0, f0 = len(M.v), len(M.f)
    build_arm(M)
    build_leg(M)
    M.mirror(v0, f0)
    build_bag(M)
    return C.finish(M, 'SHIRT', arm), None


C.build = build
_stage = C.stage


def stage(*a, **k):
    out = _stage(*a, **k)
    bpy.context.scene.cycles.samples = 6             # looks only: a quarter of the time
    return out


C.stage = stage
_main_woman = 'SHIRT_A'

if __name__ == '__main__':
    if not any(a in PEOPLE for a in sys.argv):
        sys.argv.append(_main_woman)
    C.main()
