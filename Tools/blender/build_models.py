#!/usr/bin/env python3
"""build_models.py -- authors StarForge's unit and building meshes in Blender.

    pip install bpy            # CPython 3.11 only; no Blender install needed
    python3 tools/blender/build_models.py

Writes assets/models.bin. The game treats that file as optional: delete it and
MeshGen.cpp's primitives render instead, exactly as assets/ textures already
work. Validate the result with

    clang++ -std=c++20 -O2 -I src tools/mesh_check.cpp src/gfx/MeshGen.cpp -o /tmp/mc
    /tmp/mc assets/models.bin

Authoring notes
---------------
Everything is in game space: +Y up, +Z forward (the direction a unit faces),
origin on the ground at the model's centre. Dimensions are carried over from
the primitives in MeshGen.cpp, because MeshRange.radius drives the selection
ring and MeshRange.height positions the health bar and the build-in dissolve
cutoff -- a model that grows by a metre moves HUD elements with it.

What the extra triangles are spent on, in order of how much they change the
read at RTS camera distance:

1. Bevels on every silhouette edge. A sharp edge catches no specular
   highlight, so the low-poly originals read as flat blocks. This is most of
   the gain and most of the cost.
2. Recessed panels, hatches and vents via inset, which give large armour
   surfaces something to catch light on instead of reading as one tone.
3. Mechanical parts the primitives merely implied: wheels that differ from
   sprockets, tread blocks, barrel steps, jointed limbs.
"""

import os
import sys
import math

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: F401  -- importing bpy is what makes bmesh importable
import bmesh
from mathutils import Matrix, Vector

import sf_model as S
from sf_model import (Model, box, wedge, frustum, cyl, tube, sphere, ring_flat,
                      blob, inset, set_mat, xform, bevel, face_facing,
                      cone_radius_at, track_loop, face_plate,
                      mark_flat)

# MeshId values, mirroring the enum in src/gfx/RenderTypes.h.
MESH_WORKER, MESH_TROOPER, MESH_MAULER_HULL, MESH_MAULER_TURRET = 0, 1, 2, 3
MESH_FOUNDRY, MESH_GARRISON, MESH_WORKSHOP, MESH_BUNKHOUSE = 4, 5, 6, 7
MESH_ORE, MESH_BOULDER = 8, 9


def rot(bm, angle, axis, pivot=(0, 0, 0)):
    p = Vector(pivot)
    xform(bm, Matrix.Translation(-p))
    xform(bm, Matrix.Rotation(angle, 4, axis))
    xform(bm, Matrix.Translation(p))
    return bm


def face_angle(i, seg):
    """Angle of the centre of face `i` on a seg-sided cyl().

    bmesh's create_cone puts its first vertex at angle 0, so the flat faces of
    the octagonal drums here are centred half a segment round from there.
    Placing a rib at i*2pi/seg straddles a corner instead of sitting on a
    face. The Foundry's buttresses and ribs stand on its corners on purpose
    (i*2pi/seg, at the vertex radius); what goes on a face takes this.
    """
    return 2.0 * math.pi * i / seg + math.pi / seg


def orient_radial(bm, angle, pivot=(0, 0, 0)):
    """Turn a part built axis-aligned so its +Z faces radially outward.

    A rotation of theta about Y sends +Z to (sin theta, 0, cos theta), so
    pointing it at (cos a, 0, sin a) needs theta = pi/2 - a, not -a. Getting
    this wrong leaves ribs and louvres lying across their host wall rather
    than standing out of it, which is subtle enough to survive a glance.

    Build the part on +Z, at (0, y, r), and let this carry it round the axis
    (the Foundry's corners and faces). A part built at its place,
    (cos a * r, y, sin a * r), is carried on to 2a - pi/2 by the same turn:
    pass its own place as `pivot` then, or n parts land on n/2 places.
    """
    return rot(bm, math.pi * 0.5 - angle, 'Y', pivot)


def panel(bm, axis, sign, thickness, depth, mat=None, max_deg=42.0):
    """Recess the plate facing a given way. The workhorse for breaking a
    large surface into something that reads as panelled armour.

    Uses face_plate rather than face_facing: these parts are bevelled before
    anything is selected on them, and on a sloped plate an angle test cannot
    tell the plate from its own trim."""
    f = face_plate(bm, axis, sign, max_deg)
    if f:
        inset(bm, f, thickness, depth, mat)
    return bm


# ---------------------------------------------------------------- track unit
def track_unit(m, x, wheel_r, wheel_n, half_len, y_axle, width, tread=True, seat_inside=False):
    """One side's running gear: a bevelled track shoe, road wheels, a toothed
    drive sprocket at the back and a smooth idler at the front.

    The originals drew tracks as a single dark box. Distinguishing sprocket
    from idler from road wheel is what makes a tracked vehicle read as tracked
    rather than as a box on a plinth.

    seat_inside keeps sprocket and idler clear inside the band's end arcs. On a
    small crawler the seating below laid their facets within millimetres of the
    band's, in steel against dark, at the very front of the vehicle."""
    # The running gear defines where the vehicle meets the ground, so the
    # bottom of the track loop is pinned to y=0. Geometry below the origin
    # sinks into the terrain, and on a slope it clips through it.
    outer_r = wheel_r + 0.10
    y_axle = max(y_axle, outer_r)
    # Inner radius set to the road-wheel radius, so the wheels meet the track
    # exactly instead of floating inside it or cutting through.
    m.add_mirrored(track_loop(x, y_axle, half_len, outer_r, width,
                              outer_r - wheel_r, seg_arc=max(5, int(wheel_r * 18))))

    if tread:
        # Tread shoes on both straight runs. The repetition is what the eye
        # reads as "track" in motion, so the count matters more than the shape:
        # these are 1-segment chamfers, not rounded blocks. The top run matters
        # as much as the bottom because the game's camera looks down at the
        # vehicle -- the bottom run is the one the player never sees.
        #
        # The top run's shoes stand proud of the band: sunk flush, their tops
        # were coplanar with the band's and z-fought on every tracked vehicle.
        n = max(4, int(half_len * 2.6))
        run = half_len - wheel_r
        for i in range(n):
            t = (i + 0.5) / n * 2.0 - 1.0
            for y_run in (0.04, y_axle + outer_r + 0.01):
                blk = box((x, y_run, t * run * 0.98),
                          (width * 0.53, 0.04, run / n * 0.40),
                          'dark', bevel_w=0.012, bevel_seg=1)
                m.add_mirrored(blk)

    for i in range(wheel_n):
        t = (i / max(1, wheel_n - 1)) * 2.0 - 1.0
        # Road wheels sit largely behind the track band, so they are the
        # cheapest thing on the vehicle to coarsen: 8 sides, no rim bevel.
        # 2026-12-09 (realism pass): a rubber-tyred wheel with a steel dish and a hub on its outer
        # face, 12 sides so it shades round (8-sided steel drums before, which read as hex blocks
        # from the side). Dish and hub stand proud of the tyre's face, never flush with it.
        wz = t * half_len * 0.72
        w = cyl((x, y_axle, wz), wheel_r, wheel_r,
                width * 0.78, 12, 'rubber', axis='x', bevel_w=0.0)
        xform(w, Matrix.Translation(Vector((-width * 0.39, 0, 0))))
        m.add_mirrored(w)
        face = x + width * 0.39
        # Dish and hub stay inside the band's side plane (0.11 of the width out from the tyre's
        # face): on a narrow track (the Digger's 0.32) the hub stood 1.5 cm past it.
        room = width * 0.11
        dish_h = min(0.035, room * 0.6 + 0.01)
        hub_at = min(0.02, room * 0.45)
        hub_h = min(0.03, room - hub_at - 0.004)
        m.add_mirrored(cyl((face - 0.01, y_axle, wz), wheel_r * 0.74, wheel_r * 0.66, dish_h, 12,
                           'steel', axis='x', bevel_w=0.0))
        m.add_mirrored(cyl((face + hub_at, y_axle, wz), wheel_r * 0.26, wheel_r * 0.20, hub_h, 6,
                           'dark', axis='x', bevel_w=0.0))

    # Drive sprocket (back, toothed) and idler (front, plain), both larger
    # than the road wheels so the running gear has a front and a back.
    # Both are seated so their outer edge lands exactly on +/- half_len.
    # MeshRange.radius is the max XZ distance over all vertices and drives the
    # selection ring, so a sprocket hanging off the back of the track silently
    # inflates the ring under every one of these units.
    spr_r = wheel_r * 1.25
    spr_z = half_len - spr_r * 1.04
    spr_y = y_axle + wheel_r * 0.30
    if seat_inside:
        spr_r = outer_r - 0.07
        spr_z = half_len - outer_r
        spr_y = y_axle
    spr = cyl((x, spr_y, -spr_z), spr_r, spr_r, width * 0.7, 10,
              'steel', axis='x', bevel_w=0.025)
    xform(spr, Matrix.Translation(Vector((-width * 0.35, 0, 0))))
    m.add_mirrored(spr)
    for k in range(6):
        a = 2.0 * math.pi * k / 6
        tooth = box((x, spr_y + math.sin(a) * spr_r * 1.02,
                     -spr_z + math.cos(a) * spr_r * 1.02),
                    (width * 0.32, 0.04, 0.04), 'dark', bevel_w=0.0)
        m.add_mirrored(tooth)

    idl_r = wheel_r * 1.1
    idl_z = half_len - idl_r * 1.04
    idl_y = y_axle + wheel_r * 0.26
    if seat_inside:
        idl_z = half_len - outer_r
        idl_y = y_axle + (outer_r - idl_r - 0.03)
    idl = cyl((x, idl_y, idl_z),
              idl_r, idl_r, width * 0.7, 10, 'steel', axis='x', bevel_w=0.025)
    xform(idl, Matrix.Translation(Vector((-width * 0.35, 0, 0))))
    m.add_mirrored(idl)


# ---------------------------------------------------------------- worker

def build_worker():
    """Digger: a heavy mining crawler.

    Silhouette first. The shape reads as a low forward-raked wedge with one
    heavy cutter arm reaching out in front and a big ore drum slung across the
    back -- asymmetric front to back, and unmistakable from a top-down camera
    at a hundred metres. The version this replaces was a box on tracks with
    detail added to it, which is a box.
    """
    m = Model(MESH_WORKER, 'WORKER')
    track_unit(m, 0.60, 0.22, 4, 0.80, 0.26, 0.32, seat_inside=True)

    # Track shrouds, flared outward at the top so the stance widens upward and
    # the vehicle stops reading as a rectangular prism.
    shroud = frustum((0.60, 0.62, -0.05), (0.19, 0.16, 0.74),
                     top=(1.55, 0.92), shift=(0.07, 0.0), mat='armor_dark',
                     bevel_w=0.035)
    m.add_mirrored(shroud)

    # Hull: narrow at the base, wider and raked at the deck.
    hull = frustum((0, 0.68, -0.02), (0.40, 0.26, 0.70), top=(1.18, 0.92),
                   shift=(0.0, -0.05), mat='armor', bevel_w=0.05)
    panel(hull, 'y', 1, 0.09, -0.035, 'shadowed')
    m.add(hull)

    # Raked prow, a single sloped plate rather than a flat nose.
    prow = frustum((0, 0.50, 0.72), (0.38, 0.22, 0.16), top=(0.78, 1.0),
                   shift=(0.0, -0.13), mat='armor_lit', bevel_w=0.04)
    rot(prow, math.radians(-34), 'X', (0, 0.50, 0.72))
    m.add(prow)
    m.add(box((0, 0.36, 0.80), (0.30, 0.05, 0.10), 'steel', bevel_w=0.02))

    # Ore drum across the back. This is the mass that carries the silhouette,
    # so it is deliberately oversized and sits high.
    m.group('Drum', (0.0, 1.28, -0.46))    # turns while hauling ore
    drum = cyl((-0.50, 1.28, -0.46), 0.42, 0.42, 1.00, 12, 'armor_dark',
               axis='x', bevel_w=0.05)
    m.add(drum)
    # Rims straddle the drum's ends. Starting at the end instead buried the left
    # rim inside the drum with its face flush against the drum's cap.
    for k in (-1, 1):
        m.add(cyl((k * 0.50 - 0.035, 1.28, -0.46), 0.45, 0.45, 0.07, 12, 'steel',
                  axis='x', bevel_w=0.025))
    # Glass bands round the drum: dark when empty, lit by the ore inside when
    # hauling (UnitView drives the glow with the load).
    for x0 in (-0.30, 0.18):
        m.add(cyl((x0, 1.28, -0.46), 0.435, 0.435, 0.11, 12, 'ore_glow',
                  axis='x', caps=False, bevel_w=0.0))
    m.group('')
    # Hopper mouth on top of the drum. Its floor is the same glass, so from the
    # RTS camera a loaded Digger shows a glowing hopper with ore heaped in it.
    # The floor sits just above the drum's crown: lower, the drum turning inside
    # the hopper hid it.
    mouth = box((0, 1.78, -0.46), (0.36, 0.10, 0.30), 'armor_dark', bevel_w=0.03)
    mf = face_plate(mouth, 'y', 1)
    if mf:
        inset(mouth, mf, 0.055, -0.16, 'ore_glow')
    m.add(mouth)
    # The load: a heap of ore crystals on the hopper floor, scaled from nothing
    # to heaped as the Digger fills (UnitView).
    m.group('Load', (0.0, 1.72, -0.46))
    for (sx, sz, h, r, lz, lx) in ((0.00, -0.46, 0.30, 0.080, 0.10, -0.06),
                                   (-0.16, -0.36, 0.22, 0.065, 0.30, 0.20),
                                   (0.15, -0.56, 0.24, 0.070, -0.28, -0.22),
                                   (-0.12, -0.58, 0.17, 0.055, 0.34, -0.30),
                                   (0.17, -0.34, 0.16, 0.050, -0.36, 0.26),
                                   (0.02, -0.30, 0.13, 0.045, 0.05, 0.40),
                                   (-0.22, -0.50, 0.12, 0.045, 0.45, 0.0)):
        body = cyl((sx, 1.72, sz), r, r * 0.7, h * 0.7, 6, 'crystal', bevel_w=0.0)
        tip = cyl((sx, 1.72 + h * 0.7, sz), r * 0.7, r * 0.1, h * 0.3, 6, 'crystal',
                  bevel_w=0.0)
        shard = (sx * 7.1 + sz * 3.3) % 1.0
        for part in (body, tip):
            S.set_vdata(part, g=shard, b=lambda co, h=h: max(0.0, min(1.0, (co.y - 1.72) / h)))
            mark_flat(part)
            rot(part, lz, 'Z', (sx, 1.72, sz))
            rot(part, lx, 'X', (sx, 1.72, sz))
            m.add(part)
    m.group('')
    # Discharge chute angled off the back.
    chute = frustum((0, 1.06, -0.86), (0.22, 0.24, 0.12), top=(0.6, 1.0),
                    shift=(0.0, -0.10), mat='steel', bevel_w=0.03)
    rot(chute, math.radians(24), 'X', (0, 1.06, -0.86))
    m.add(chute)

    # Cab: small, canted, and pushed off-centre. A centred cab reads as
    # symmetrical machinery; an offset one reads as a vehicle with a driver.
    cab = frustum((-0.30, 1.16, 0.26), (0.28, 0.24, 0.28), top=(0.80, 0.82),
                  shift=(0.03, -0.02), mat='team', bevel_w=0.04)
    m.add(cab)
    rot(cab, math.radians(-7), 'Z', (-0.30, 1.16, 0.26))
    m.add(box((-0.30, 1.22, 0.54), (0.21, 0.13, 0.03), 'canopy_warm',
              bevel_w=0.018, bevel_seg=1))
    # After the concept sheet (Art/Source/llm/ConceptArt/digger_sheet.jpg, 2026-12-15): the cab's
    # side windows, sheared with its walls and canted with it; the guild's tool rack on the right
    # deck; a stowage box on the left.
    for (x0, dx) in ((-0.542, 0.030), (-0.029, -0.009)):
        w = frustum((x0, 1.24, 0.26), (0.012, 0.085, 0.15), shift=(dx, 0.0), mat='canopy_warm', bevel_w=0.0)
        rot(w, math.radians(-7), 'Z', (-0.30, 1.16, 0.26))
        m.add(w)
    for zc in (-0.31, 0.31):
        m.add(box((0.74, 0.90, zc), (0.020, 0.14, 0.022), 'steel', bevel_w=0.0))
    for yc in (0.85, 1.01):
        m.add(box((0.74, yc, 0.0), (0.014, 0.016, 0.31), 'steel', bevel_w=0.0))
    for k, zc in enumerate((-0.19, 0.0, 0.19)):
        m.add(box((0.772, 0.97, zc), (0.018, 0.20, 0.018), 'rust', bevel_w=0.0))
        half = ((0.012, 0.085, 0.060), (0.020, 0.020, 0.105), (0.030, 0.038, 0.065))[k]     # shovel, pick, sledge
        m.add(box((0.772, 1.17 + half[1], zc), half, 'bare', bevel_w=0.0))
    m.add(box((-0.74, 0.885, -0.28), (0.12, 0.12, 0.27), 'armor_dark', bevel_w=0.02))
    for zc in (-0.44, -0.12):
        m.add(box((-0.74, 0.885, zc), (0.127, 0.127, 0.020), 'steel', bevel_w=0.0))
    m.add(box((-0.30, 1.44, 0.22), (0.17, 0.035, 0.09), 'dark', bevel_w=0.015))
    m.add(box((-0.30, 1.48, 0.22), (0.13, 0.025, 0.07), 'glow_dim',
              bevel_w=0.01, bevel_seg=1))

    # Cutter arm: one heavy limb, forward and down, ending in a toothed disc.
    # A single big arm beats two small ones -- it breaks the symmetry and
    # gives the front of the model something to be.
    m.add(box((0.34, 0.86, 0.34), (0.13, 0.15, 0.13), 'steel', bevel_w=0.03))
    m.group('Arm', (0.34, 0.86, 0.34))      # dips the cutter while mining
    upper = box((0.34, 0.80, 0.60), (0.10, 0.10, 0.26), 'armor_dark', bevel_w=0.028)
    rot(upper, math.radians(14), 'X', (0.34, 0.86, 0.34))
    m.add(upper)
    m.add(cyl((0.34, 0.66, 0.84), 0.12, 0.12, 0.20, 8, 'dark', axis='x',
              bevel_w=0.022))
    # Down from the elbow to the back of the cutter's disc, and no further: it used
    # to rise past the disc's rim, where the spinning teeth ran through its tip.
    fore = box((0.34, 0.66, 0.84 + 0.178), (0.085, 0.085, 0.178), 'steel', bevel_w=0.025)
    rot(fore, math.radians(38), 'X', (0.34, 0.66, 0.84))
    m.add(fore)
    # Hydraulic ram alongside the arm, a cheap read of "this thing moves".
    m.add(cyl((0.50, 0.92, 0.48), 0.045, 0.045, 0.34, 6, 'bare', axis='z',
              bevel_w=0.0))

    # Rotary cutter head.
    head_z = 1.14
    m.group('Arm/Cutter', (0.34, 0.44, head_z))
    m.add(cyl((0.34, 0.44, head_z), 0.24, 0.24, 0.11, 14, 'armor_dark',
              axis='z', bevel_w=0.03))
    m.add(cyl((0.34, 0.44, head_z + 0.06), 0.11, 0.09, 0.07, 10, 'steel',
              axis='z', bevel_w=0.015))
    for k in range(8):
        a = 2.0 * math.pi * k / 8
        t = box((0.34 + math.cos(a) * 0.255, 0.44 + math.sin(a) * 0.255, head_z),
                (0.045, 0.045, 0.07), 'bare', bevel_w=0.0)
        m.add(t)

    m.group('')
    # Exhaust stack and antenna, both behind the cab so the roofline is broken.
    m.add(tube((0.30, 1.30, -0.02), 0.085, 0.055, 0.42, 8, 'dark', axis='y'))
    m.add(cyl((0.44, 1.10, 0.06), 0.05, 0.04, 0.06, 8, 'dark', bevel_w=0.012))
    m.add(cyl((0.44, 1.14, 0.06), 0.02, 0.012, 0.84, 6, 'steel', bevel_w=0.0))
    return m


# ---------------------------------------------------------------- trooper

def _limb(base, rx, rz, h, top, mat, bevel_w):
    """A rounded limb plate: an upright 12-sided shell of half-widths rx, rz at its base, `top`
    times that at the other end. A negative h hangs it down from `base`."""
    down = h < 0
    r0, r1 = (top, 1.0) if down else (1.0, top)
    y0 = base[1] + h if down else base[1]
    # Bevelled while still round: squashed first, the seams at the narrow ends pass cyl's 35 degree
    # limit and are bevelled into zigzags. Built 1/s its size in every direction, its height too, so
    # the bevel reaches bevel_w up the wall: with only the radius at unit size it reached bevel_w / s
    # (16-21 cm on a 32-40 cm plate), the two rims' steps met and the plate was a spindle.
    s = max(rx, rz)
    bm = cyl((0, 0, 0), r0, r1, abs(h) / s, 12, mat, axis='y', bevel_w=bevel_w / s)
    xform(bm, Matrix.Diagonal(Vector((rx, s, rz, 1.0))))
    wall = limb_wall(bm)
    assert wall >= 0.5 * abs(h), '_limb: %.3f m of straight wall on a %.3f m plate (bevel %.3f too wide)' % (wall, abs(h), bevel_w)
    xform(bm, Matrix.Translation(Vector((base[0], y0, base[2]))))
    return bm


def limb_wall(bm):
    """The straight wall of an upright shell as _limb builds it: the distance between its two inner
    rings (four ring heights: cap, wall foot, wall head, cap). 0 when the rims' bevels have met."""
    ys = sorted({round(v.co.y, 4) for v in bm.verts})
    return ys[2] - ys[1] if len(ys) == 4 else 0.0


COWL_SLIT = (0.0, 1.765, 0.132)       # the eye-slit's centre: the types' own optics and shields sit by it


def _lead(points, r, mat='dark', seg=6):
    """A cable through `points`: one straight run a pair of points, each let half its radius
    into its neighbours so no kink opens. A run is a part of its own: the rig binds each to
    a bone by its centre."""
    runs = []
    for a, b in zip(points, points[1:]):
        a, b = Vector(a), Vector(b)
        u = (b - a).normalized()
        run = cyl((0, 0, 0), r, r, (b - a).length + r, seg, mat, axis='y', bevel_w=0.0)
        xform(run, Matrix.Translation(a - u * (0.5 * r))
              @ Vector((0.0, 1.0, 0.0)).rotation_difference(u).to_matrix().to_4x4())
        runs.append(run)
    return runs


def build_trooper():
    """Trooper: powered infantry.

    Read at distance comes from proportion, not detail. The shoulders are
    deliberately enormous and team-coloured, the waist is pinched, the boots
    are heavy -- a caricature, because a realistically proportioned figure
    twenty metres from the camera is a grey smudge.

    The iron has no helm (the lore, section 6; the user's card 2026-12-15, after
    the concept sheet Art/Source/llm/ConceptArt/iron_sheet.jpg; a small visored
    head until then): the breastplate rises into a cowl round the wearer's head,
    the eyes behind a slit in its front. Two leads run from the cowl's back to
    the masts, and the breastplate hangs on a hinge at its foot under two latches.

    The second layer (2026-12-09: tassets, poleyns, a fauld and belt, lames
    under the pauldrons, vambraces and fists) is for the close camera: lighter
    plate laid over darker, each part standing 1.5 cm or more proud of what it
    lies on. build_soldier_rig.py binds every part to a bone by where its centre
    is (`part_bone`): a new part's centre decides what it moves with.
    """
    m = Model(MESH_TROOPER, 'TROOPER')

    # Legs: splayed, heavy thighs, armoured shins, wide boots.
    for side in (1, -1):
        x = 0.27 * side
        # Each leg swings from the hip.
        m.group('LegR' if side > 0 else 'LegL', (x, 0.80, 0.0))
        m.add(box((x, 0.78, -0.02), (0.14, 0.13, 0.17), 'dark', bevel_w=0.03))
        # Limb plates are rounded shells (2026-12-09, after the lore's plate of the iron; blocks
        # before): 12 sides, so the wall shades smooth and cyl's rim bevel leaves its seams alone.
        thigh = _limb((x, 0.38, 0.0), 0.155, 0.19, 0.40, 1.10, 'armor', 0.03)
        rot(thigh, math.radians(-5 * side), 'Z', (x, 0.78, 0))
        m.add(thigh)
        # Tasset: a darker plate hung down the outside of the thigh.
        tas = frustum((x + 0.185 * side, 0.64, 0.01), (0.032, 0.155, 0.165),
                      top=(1.0, 0.86), mat='armor_dark', bevel_w=0.02)
        rot(tas, math.radians(-5 * side), 'Z', (x, 0.78, 0))
        m.add(tas)
        m.add(cyl((x, 0.36, 0.0), 0.135, 0.135, 0.24, 8, 'dark', axis='x',
                  bevel_w=0.025))
        xform(m.parts[-1], Matrix.Translation(Vector((-0.12, 0, 0))))
        shin = _limb((x, 0.04, 0.02), 0.145, 0.16, 0.34, 0.92, 'armor_dark', 0.028)
        m.add(shin)
        # Shin plate, on the silhouette edge where it will be seen.
        m.add(box((x, 0.24, 0.17), (0.115, 0.15, 0.04), 'armor_lit', bevel_w=0.02))
        # Poleyn over the knee, in the wing's colour (it rides the shin; the shin plate
        # had the colour and the poleyn the light plate until 2026-12-15).
        m.add(frustum((x, 0.385, 0.19), (0.105, 0.07, 0.04), top=(0.72, 0.8),
                      mat='team', bevel_w=0.02))
        boot = frustum((x, 0.07, 0.07), (0.175, 0.07, 0.25), top=(0.85, 0.88),
                       mat='dark', bevel_w=0.03)
        m.add(boot)
        m.add(box((x, 0.03, 0.22), (0.15, 0.03, 0.08), 'steel', bevel_w=0.015))

    m.group('')

    # Waist, pinched, then a chest that flares out and up.
    m.add(frustum((0, 0.98, 0.0), (0.20, 0.13, 0.16), top=(1.25, 1.2),
                  mat='dark', bevel_w=0.03))
    # Belt, buckle, a fauld over the belly and a plate before the hips.
    m.add(box((0, 0.885, 0.0), (0.235, 0.04, 0.19), 'armor_dark', bevel_w=0.018))
    m.add(box((0, 0.885, 0.195), (0.06, 0.05, 0.02), 'steel', bevel_w=0.0))
    m.add(frustum((0, 1.00, 0.175), (0.12, 0.075, 0.03), top=(1.25, 1.0),
                  mat='armor', bevel_w=0.02))
    m.add(frustum((0, 0.79, 0.11), (0.085, 0.085, 0.08), top=(1.2, 1.0),
                  mat='armor', bevel_w=0.025))
    chest = frustum((0, 1.32, -0.01), (0.27, 0.23, 0.20), top=(1.42, 1.18),
                    shift=(0.0, 0.02), mat='armor', bevel_w=0.05)
    cf = face_plate(chest, 'z', 1)
    if cf:
        inner = inset(chest, cf, 0.06, -0.03, 'armor_lit')
        if inner:
            inset(chest, inner, 0.05, -0.022, 'shadowed')
    m.add(chest)
    # The wing's badge on the right breast (the knife hangs on the left).
    m.add(box((0.15, 1.44, 0.20), (0.055, 0.05, 0.022), 'team', bevel_w=0.0))
    # The breastplate is let down on a hinge at its foot (at vespers, when faces are seen),
    # and held shut by a latch at each upper corner.
    m.add(cyl((-0.13, 1.103, 0.182), 0.024, 0.024, 0.26, 8, 'bare', axis='x', bevel_w=0.006))
    for side in (1, -1):
        m.add(box((0.245 * side, 1.47, 0.2385), (0.03, 0.022, 0.012), 'steel', bevel_w=0.006))
    # Collar the cowl stands in.
    m.add(frustum((0, 1.60, -0.02), (0.30, 0.08, 0.22), top=(0.80, 0.80),
                  mat='armor_dark', bevel_w=0.035))

    # Pauldrons. These are the silhouette: oversized, canted outward, and the
    # one place the faction colour is guaranteed to be visible from any angle.
    for side in (1, -1):
        # A domed shell, as the lore's plate of the iron shows it (2026-12-09; a canted block
        # before): the upper part of a squashed sphere, cut flat below, a rolled rim round the cut.
        piv = (0.30 * side, 1.52, 0)
        pl = sphere((0, 0, 0), 1.0, 12, 8, 'team')
        xform(pl, Matrix.Diagonal(Vector((0.225, 0.215, 0.265, 1.0))))
        xform(pl, Matrix.Translation(Vector((0.475 * side, 1.50, -0.01))))
        cut = bmesh.ops.bisect_plane(pl, geom=pl.verts[:] + pl.edges[:] + pl.faces[:],
                                     plane_co=(0, 1.43, 0), plane_no=(0, -1, 0), clear_outer=True)
        rim_edges = [e for e in cut['geom_cut'] if isinstance(e, bmesh.types.BMEdge)]
        cap = bmesh.ops.contextual_create(pl, geom=rim_edges)['faces']
        set_mat(pl, cap, 'armor_dark')
        rot(pl, math.radians(-16 * side), 'Z', piv)
        m.add(pl)
        rim = cyl((0.475 * side, 1.418, -0.01), 1.0, 1.0, 0.035, 12, 'team_dark', axis='y',
                  bevel_w=0.0)
        xform(rim, Matrix.Translation(Vector((-0.475 * side, 0, 0.01))))
        xform(rim, Matrix.Diagonal(Vector((0.228, 1.0, 0.268, 1.0))))
        xform(rim, Matrix.Translation(Vector((0.475 * side, 0, -0.01))))
        rot(rim, math.radians(-16 * side), 'Z', piv)
        m.add(rim)
        # A raised keel along its top, fore to aft: the crown of an upright disc about the dome's
        # own centre, 2.5 cm proud on top and sunk into the dome at both ends (2026-12-10; a
        # straight bar before, whose ends stood 3-5 cm clear of the dome).
        keel = cyl((0.50 * side - 0.026, 0, 0), 1.0, 1.0, 0.052, 20, 'team_dark', axis='x',
                   bevel_w=0.0)
        xform(keel, Matrix.Diagonal(Vector((1.0, 0.239, 0.227, 1.0))))
        xform(keel, Matrix.Translation(Vector((0, 1.50, -0.01))))
        kcut = bmesh.ops.bisect_plane(keel, geom=keel.verts[:] + keel.edges[:] + keel.faces[:],
                                      plane_co=(0, 1.60, 0), plane_no=(0, -1, 0), clear_outer=True)
        bmesh.ops.contextual_create(keel, geom=[e for e in kcut['geom_cut']
                                                if isinstance(e, bmesh.types.BMEdge)])
        rot(keel, math.radians(-16 * side), 'Z', piv)
        m.add(keel)
        m.add(box((0.52 * side, 1.40, -0.01), (0.14, 0.05, 0.21),
                  'armor_dark', bevel_w=0.022))
        # A lame under it, over the top of the arm.
        lame = frustum((0.545 * side, 1.315, -0.005), (0.115, 0.05, 0.185),
                       top=(1.12, 1.06), mat='team_dark', bevel_w=0.02)
        m.add(lame)
        # Arms hang inboard and slightly forward.
        m.add(_limb((0.47 * side, 1.36, 0.05), 0.10, 0.115, -0.32, 1.0 / 0.9, 'armor_dark', 0.024))
        # Elbow cop, standing out behind the joint.
        cop = cyl((0.47 * side, 1.10, -0.03), 0.082, 0.082, 0.235, 8, 'dark',
                  axis='x', bevel_w=0.018)
        xform(cop, Matrix.Translation(Vector((-0.1175, 0, 0))))
        m.add(cop)
        m.add(box((0.45 * side, 0.99, 0.16), (0.095, 0.115, 0.105),
                  'armor', bevel_w=0.025))
        # Vambrace on the outside of the forearm, and a fist. The rig stretches
        # the forearm's parts 1.8 x down their length (build_soldier_rig.py).
        m.add(box((0.555 * side, 1.00, 0.16), (0.022, 0.085, 0.08), 'armor_lit',
                  bevel_w=0.012))
        m.add(box((0.45 * side, 0.845, 0.165), (0.075, 0.034, 0.085), 'dark',
                  bevel_w=0.016))

    # Backpack with two stacks rising above the shoulder line, which gives the
    # top of the silhouette something other than a dome.
    pack = frustum((0, 1.36, -0.32), (0.24, 0.26, 0.12), top=(0.86, 1.0),
                   mat='armor_dark', bevel_w=0.04)
    bf = face_plate(pack, 'z', -1)
    if bf:
        inset(pack, bf, 0.05, -0.03, 'shadowed')
    m.add(pack)
    for side in (1, -1):
        st = tube((0.15 * side, 1.58, -0.34), 0.062, 0.040, 0.42, 8, 'dark',
                  axis='y')
        rot(st, math.radians(-13), 'X', (0.15 * side, 1.58, -0.34))
        m.add(st)
        # A canister strapped down each side of the pack.
        m.add(cyl((0.262 * side, 1.12, -0.32), 0.052, 0.052, 0.30, 8, 'steel',
                  axis='y', bevel_w=0.012))
    m.add(box((0, 1.20, -0.45), (0.15, 0.04, 0.03), 'glow_warm',
              bevel_w=0.012, bevel_seg=1))

    # No helm: the breastplate's cowl, closed by a lid plate on top, the eye-slit glowing in a
    # recess of its front. Part of the breastplate, so it rides the chest (part_bone has no
    # head rule since 2026-12-15); the rig's head bone stays and carries nothing.
    cowl = frustum((0, 1.76, -0.005), (0.205, 0.10, 0.16), top=(0.84, 0.86),
                   shift=(0.0, -0.008), mat='armor', bevel_w=0.035)
    # Closed on top by a low lid plate (the user, 2026-12-15: no hole where a head would be;
    # the first version had a dark well there, as the concept sheet drew it).
    tf = face_plate(cowl, 'y', 1)
    if tf:
        inset(cowl, tf, 0.03, 0.014, 'armor_dark')
    ff = face_plate(cowl, 'z', 1)
    if ff:
        inset(cowl, ff, 0.025, -0.012, 'dark')
    m.add(cowl)
    m.add(box((0, COWL_SLIT[1], COWL_SLIT[2]), (0.098, 0.017, 0.009), 'glow_cyan',
              bevel_w=0.005, bevel_seg=1))
    # The field net's leads, each as thick as a finger: from a socket in the cowl's back over
    # to the foot of each mast. A deserter cuts them first.
    for side in (1, -1):
        m.add(cyl((0.09 * side, 1.72, -0.182), 0.024, 0.024, 0.03, 8, 'steel', axis='z',
                  bevel_w=0.005))
        for run in _lead(((0.09 * side, 1.72, -0.15), (0.09 * side, 1.775, -0.215),
                          (0.135 * side, 1.775, -0.27), (0.15 * side, 1.69, -0.312)), 0.014):
            m.add(run)

    # Gauss rifle: chunky, with a drum magazine and a heavy muzzle. It kicks
    # back from the grip when firing.
    m.group('Gun', (0.30, 1.14, 0.10))
    m.add(box((0.30, 1.14, 0.30), (0.075, 0.095, 0.30), 'gunmetal', bevel_w=0.025))
    m.add(cyl((0.30, 1.06, 0.26), 0.115, 0.115, 0.12, 10, 'armor_dark',
              axis='x', bevel_w=0.022))
    m.add(box((0.30, 1.28, 0.24), (0.05, 0.05, 0.18), 'gunmetal', bevel_w=0.018))
    m.add(cyl((0.30, 1.17, 0.60), 0.046, 0.040, 0.30, 8, 'gunmetal', axis='z',
              bevel_w=0.014))
    m.add(cyl((0.30, 1.17, 0.90), 0.070, 0.070, 0.10, 8, 'dark', axis='z',
              bevel_w=0.016))
    return m


# ---------------------------------------------------------------- mauler

def build_mauler_hull():
    """Mauler hull: an arrow, not a brick.

    The prow comes to a vertical centre edge and the hull widens toward the
    deck, so the shape has a front and a direction even in plan view. The
    engine deck steps up at the rear, which stops the roofline being one flat
    rectangle -- the single biggest tell that a model is a box.
    """
    m = Model(MESH_MAULER_HULL, 'MAULER_HULL')
    track_unit(m, 1.30, 0.40, 5, 1.90, 0.50, 0.66)

    # Flared track shrouds: narrow at the bottom, overhanging at the top.
    for side in (1, -1):
        sh = frustum((1.30 * side, 1.12, -0.10), (0.36, 0.20, 1.72),
                     top=(1.30, 0.94), shift=(0.10 * side, 0.0),
                     mat='armor_dark', bevel_w=0.05)
        m.add(sh)

    # Lower hull, tucked in between the tracks.
    low = frustum((0, 0.66, 0), (1.02, 0.30, 1.76), top=(1.12, 1.0),
                  mat='dark', bevel_w=0.06)
    m.add(low)

    # Upper hull, widening toward the deck.
    up = frustum((0, 1.14, -0.18), (1.04, 0.24, 1.48), top=(1.06, 0.90),
                 shift=(0.0, -0.06), mat='armor', bevel_w=0.10, bevel_seg=3)
    deck = face_plate(up, 'y', 1)
    if deck:
        inner = inset(up, deck, 0.16, -0.035, 'armor_lit')
        if inner:
            inset(up, inner, 0.30, -0.045, 'shadowed')
    m.add(up)

    # The prow: two plates meeting at a centre edge, so the nose is a wedge in
    # plan as well as in profile.
    for side in (1, -1):
        gl = frustum((0.50 * side, 1.00, 1.46), (0.56, 0.30, 0.34),
                     top=(0.80, 0.55), shift=(-0.10 * side, -0.14),
                     mat='armor_lit', bevel_w=0.09, bevel_seg=3)
        rot(gl, math.radians(30), 'X', (0.50 * side, 1.00, 1.46))
        rot(gl, math.radians(-17 * side), 'Y', (0, 0, 1.70))
        m.add(gl)
    m.add(box((0, 0.74, 1.62), (0.26, 0.16, 0.22), 'dark', bevel_w=0.04))
    # Dozer lugs on the nose.
    for side in (1, -1):
        m.add(box((0.72 * side, 0.70, 1.52), (0.09, 0.10, 0.14), 'steel',
                  bevel_w=0.022))

    # Engine deck, stepped up at the rear and under the bustle's foot (1.56): until 2026-12-15 it
    # stood 9 cm inside the bustle, and the stacks stood inside the turret's shell. The exhausts
    # are on the stern wall now, their mouths under the barrel's sweep (FXDirector's Mauler
    # exhaust starts over them).
    eng = frustum((0, 1.445, -1.16), (0.86, 0.095, 0.60), top=(0.92, 0.88),
                  mat='armor_dark', bevel_w=0.035)
    m.add(eng)
    for i in range(5):
        m.add(box((0, 1.535, -1.52 + i * 0.18), (0.66, 0.018, 0.05),
                  'shadowed', bevel_w=0.0))
    for side in (1, -1):
        m.add(box((0.62 * side, 1.18, -1.74), (0.17, 0.045, 0.10), 'armor_dark', bevel_w=0.0))
        m.add(cyl((0.62 * side, 0.98, -1.86), 0.145, 0.145, 0.36, 10, 'steel', bevel_w=0.025))
        m.add(tube((0.62 * side, 1.32, -1.86), 0.090, 0.064, 0.24, 10, 'gunmetal'))
        m.add(cyl((0.62 * side, 1.50, -1.86), 0.066, 0.066, 0.02, 10, 'shadowed', bevel_w=0.0))

    # Team skirts, angled with the shroud so the colour sits on the
    # silhouette edge rather than flat on a side panel.
    for side in (1, -1):
        for zc in (-1.02, -0.12, 0.78):
            sk = frustum((1.56 * side, 1.06, zc), (0.05, 0.22, 0.40),
                         top=(1.0, 0.88), shift=(0.07 * side, 0.0),
                         mat='team', bevel_w=0.028)
            m.add(sk)

    # Stowage and lights, asymmetric on purpose.
    m.add(box((1.34, 1.42, -1.30), (0.30, 0.13, 0.40), 'rust', bevel_w=0.035))
    m.add(box((-1.34, 1.40, 0.90), (0.26, 0.11, 0.32), 'armor_dark', bevel_w=0.03))
    # After the concept sheet (Art/Source/llm/ConceptArt/mauler_sheet.jpg, 2026-12-15): a strapped
    # crate and a rolled tarpaulin on the fenders, and a mismatched repair plate bolted to one.
    # The crate keeps to the fender's outer half, past the turret shell's 1.36 m reach, and the
    # roll lies low under the barrel's sleeve (the turret turns over both).
    m.add(box((1.53, 1.415, 0.48), (0.11, 0.10, 0.27), 'rust', bevel_w=0.03))
    for zc in (0.34, 0.62):
        m.add(box((1.53, 1.43, zc), (0.118, 0.092, 0.022), 'dark', bevel_w=0.0))
    m.add(cyl((-1.38, 1.405, -1.56), 0.095, 0.095, 0.84, 10, 'canvas', axis='z',
              bevel_w=0.03))
    for zc in (-1.34, -0.94):
        m.add(box((-1.38, 1.405, zc), (0.102, 0.102, 0.022), 'dark', bevel_w=0.0))
    m.add(box((1.42, 1.325, -0.42), (0.20, 0.014, 0.26), 'steel', bevel_w=0.006))
    for dx in (-0.15, 0.15):
        for dz in (-0.21, 0.21):
            m.add(cyl((1.42 + dx, 1.335, -0.42 + dz), 0.022, 0.022, 0.012, 6, 'dark',
                      bevel_w=0.0))
    for side in (1, -1):
        m.add(cyl((0.78 * side, 1.26, 1.30), 0.10, 0.10, 0.06, 10, 'dark',
                  axis='z', bevel_w=0.018))
        m.add(cyl((0.78 * side, 1.26, 1.35), 0.078, 0.078, 0.03, 10,
                  'glow_dim', axis='z', bevel_w=0.0))
    return m



def build_mauler_turret():
    """Mauler turret: a faceted wedge with an overhanging bustle.

    Narrow and sloped at the front, wide and square at the back, with the
    ammunition bustle cantilevered off the rear. That asymmetry is what makes
    a turret readable as pointing somewhere, which matters because this mesh
    is drawn rotating independently of the hull.
    """
    m = Model(MESH_MAULER_TURRET, 'MAULER_TURRET')

    # Shell: wide at the base, narrowing and sloping up, and tapered toward
    # the muzzle end so the whole turret is a wedge in plan.
    # Rounded like a casting (2026-12-09, realism pass): wide three-step bevels that shade smooth,
    # where 6 cm chamfers left a faceted block.
    shell = frustum((0, 0.30, -0.20), (0.86, 0.30, 0.92), top=(0.66, 0.74),
                    shift=(0.0, -0.10), mat='armor', bevel_w=0.14, bevel_seg=3)
    roof = face_plate(shell, 'y', 1)
    if roof:
        inset(shell, roof, 0.13, -0.03, 'armor_lit')
    m.add(shell)

    # Cheeks: angled plates each side of the mantlet, the classic faceted read.
    for side in (1, -1):
        ck = frustum((0.50 * side, 0.30, 0.52), (0.30, 0.27, 0.40),
                     top=(0.70, 0.80), shift=(-0.06 * side, -0.04),
                     mat='armor_lit', bevel_w=0.10, bevel_seg=3)
        rot(ck, math.radians(-26 * side), 'Y', (0, 0.30, 0.20))
        m.add(ck)

    # Overhanging rear bustle.
    bus = frustum((0, 0.40, -1.02), (0.74, 0.24, 0.34), top=(0.92, 1.12),
                  shift=(0.0, -0.08), mat='armor_dark', bevel_w=0.10, bevel_seg=3)
    m.add(bus)
    for i in range(4):
        m.add(box((-0.48 + i * 0.32, 0.40, -1.34), (0.11, 0.16, 0.04),
                  'shadowed', bevel_w=0.0))
    # The bustle's stowage lid in the wing's colour, strapped down, its hinge along the rear edge
    # (the concept sheet's callout 5).
    # Lid and straps end under 0.705: the roof gun's ring stands over the lid's front at 0.715
    # (View/RoofGun.Seat: the turret's top less 0.06).
    m.add(box((0, 0.650, -1.02), (0.62, 0.045, 0.27), 'team', bevel_w=0.03, bevel_seg=2))
    for side in (1, -1):
        m.add(box((0.30 * side, 0.693, -1.02), (0.035, 0.012, 0.285), 'dark', bevel_w=0.0))
    m.add(cyl((-0.50, 0.68, -1.30), 0.022, 0.022, 1.00, 6, 'bare', axis='x', bevel_w=0.0))

    # Mantlet and barrel. The barrel is stepped and ends in a big slotted
    # brake, because a plain tapered tube reads as a stick.
    m.group('Barrel', (0.0, 0.30, 0.66))    # recoils into the mantlet
    m.add(cyl((0, 0.30, 0.66), 0.31, 0.31, 0.24, 12, 'armor_dark', axis='z',
              bevel_w=0.05))
    m.add(box((0, 0.30, 0.76), (0.36, 0.25, 0.16), 'armor_dark', bevel_w=0.05))
    m.add(cyl((0, 0.30, 0.86), 0.150, 0.128, 0.56, 12, 'gunmetal', axis='z',
              bevel_w=0.02))
    m.add(cyl((0, 0.30, 1.42), 0.172, 0.172, 0.30, 12, 'armor_dark', axis='z',
              bevel_w=0.035))
    m.add(cyl((0, 0.30, 1.72), 0.116, 0.099, 0.90, 12, 'gunmetal', axis='z',
              bevel_w=0.02))
    m.add(cyl((0, 0.30, 2.62), 0.196, 0.196, 0.28, 12, 'dark', axis='z',
              bevel_w=0.03))
    for side in (1, -1):
        for k in range(2):
            m.add(box((0.18 * side, 0.30, 2.66 + k * 0.13),
                      (0.055, 0.080, 0.042), 'shadowed', bevel_w=0.0))

    m.group('')
    # Offset cupola with periscope blocks, and a coaxial mount.
    m.add(cyl((0.34, 0.60, -0.30), 0.24, 0.215, 0.14, 10, 'armor_dark',
              bevel_w=0.03))
    m.add(cyl((0.34, 0.74, -0.30), 0.19, 0.19, 0.035, 10, 'dark', bevel_w=0.014))
    for k in range(3):
        a = math.radians(-46 + k * 46)
        m.add(box((0.34 + math.sin(a) * 0.20, 0.70, -0.30 + math.cos(a) * 0.20),
                  (0.04, 0.032, 0.025), 'glow_cyan', bevel_w=0.0))
    m.add(box((-0.40, 0.40, 0.74), (0.065, 0.065, 0.24), 'dark', bevel_w=0.02))
    # Loader's hatch with its hinge and grab bar and a ventilator dome (the sheet's top view). No
    # aerial: the model's height places the health bar (PrefabBuilder: visualHeight), and a whip
    # raised it 0.66 m.
    # The hatch keeps clear of the roof gun's ring (0.405 m round (0.244, -0.55), RoofGun.Seat).
    m.add(cyl((-0.33, 0.565, -0.36), 0.19, 0.18, 0.04, 10, 'armor_dark', bevel_w=0.012))
    m.add(box((-0.33, 0.59, -0.57), (0.07, 0.022, 0.03), 'dark', bevel_w=0.008))
    m.add(box((-0.33, 0.615, -0.27), (0.06, 0.012, 0.012), 'bare', bevel_w=0.0))
    m.add(cyl((0.0, 0.565, 0.10), 0.10, 0.065, 0.055, 10, 'armor_dark', bevel_w=0.018))
    # Smoke launcher banks on the cheeks.
    for side in (1, -1):
        m.add(box((0.62 * side, 0.54, 0.10), (0.075, 0.105, 0.24), 'dark',
                  bevel_w=0.02))
        for k in range(3):
            m.add(box((0.62 * side, 0.66, -0.06 + k * 0.16),
                      (0.052, 0.022, 0.052), 'shadowed', bevel_w=0.0))
    return m


# ---------------------------------------------------------------- buildings

def build_foundry():
    """Foundry: a stepped tower, not a dome.

    The version this replaces was a drum with a cone on top, which from the
    game's camera reads as a dome -- a silhouette with no direction, no scale
    cue and nothing to distinguish it from the supply depot. This steps in
    three stages from a buttressed base to a narrow control head, hangs a
    cantilevered landing ring off the middle, and runs ducting up one side so
    the outline is not rotationally symmetric.
    """
    m = Model(MESH_FOUNDRY, 'FOUNDRY')
    # Buttresses, ribs and brackets stand on the octagon's eight corners, built out along +Z and
    # turned about the building's axis (2026-12-15). Built at their place and turned about the
    # axis, as they were until then, the eight landed in pairs on four corners, one of each pair
    # facing inward and none radial: orient_radial's rotation moves a part that is not on +Z.
    corner = lambda k: 2.0 * math.pi * k / 8
    apothem = math.cos(math.pi / 8)          # a face's centre against the corner radius
    wall = lambda y: cone_radius_at(3.40, 2.75, 1.80, y - 1.14) * apothem   # the drum's face at height y

    # Stage one: a low battered plinth with heavy angled buttresses.
    m.add(cyl((0, 0, 0), 4.30, 4.05, 0.80, 8, 'armor_dark', bevel_w=0.16, bevel_seg=3))
    for i in range(8):
        bt = frustum((0.0, 0.62, 3.95),
                     (0.34, 0.62, 0.52), top=(0.55, 0.62), shift=(0.0, -0.20),
                     mat='armor_dark', bevel_w=0.055)
        orient_radial(bt, corner(i))
        m.add(bt)
    m.add(cyl((0, 0.80, 0), 3.95, 3.80, 0.34, 8, 'dark', bevel_w=0.05))

    # Stage two: the main drum, tapering hard so the eye reads height.
    m.add(cyl((0, 1.14, 0), 3.40, 2.75, 1.80, 8, 'armor', bevel_w=0.20, bevel_seg=3))
    for i in range(8):
        rr = cone_radius_at(3.40, 2.75, 1.80, 0.90) + 0.14
        rb = frustum((0.0, 2.04, rr),
                     (0.19, 0.90, 0.30), top=(0.70, 0.72),
                     mat='armor_dark', bevel_w=0.04)
        orient_radial(rb, corner(i))
        m.add(rb)
    band_r = cone_radius_at(3.40, 2.75, 1.80, 0.34) + 0.05
    m.add(cyl((0, 1.48, 0), band_r, band_r, 0.40, 8, 'glow_warm', caps=False,
              bevel_w=0.0))

    # Cantilevered landing ring: the one horizontal in an otherwise vertical
    # shape, which is what gives the tower its scale.
    m.add(ring_flat((0, 2.94, 0), 2.08, 3.02, 24, 'team', thickness=0.22))
    for i in range(8):
        br = frustum((0.0, 2.70, 2.66),
                     (0.16, 0.22, 0.52), top=(1.0, 0.45), shift=(0.0, 0.22),
                     mat='steel', bevel_w=0.03)
        orient_radial(br, corner(i))
        m.add(br)
    for i in range(4):
        a = face_angle(i * 2, 8)
        m.add(box((math.cos(a) * 2.80, 3.22, math.sin(a) * 2.80),
                  (0.12, 0.10, 0.12), 'glow_dim', bevel_w=0.02))

    # After the concept sheet (Art/Source/llm/ConceptArt/foundry_sheet.jpg, 2026-12-15), each on a
    # face between two ribs, built along +Z and turned to its face: the double door in its porch
    # with a warm lamp each side (a hall's lamps are flame, lore section 10, never cyan glass),
    # the ore hopper on its trestle feeding a chute through the wall, two chimneys on the landing
    # ring over it, and a hanging panel in the wing's colour on the battered wall (painted plate:
    # the Foundries carry no cloth banner).
    def on_face(k, part):
        orient_radial(part, face_angle(k, 8))
        m.add(part)
    r0 = wall(1.14)
    front = r0 + 0.25
    on_face(1, box((0.0, 1.76, r0 - 0.05), (0.72, 0.62, 0.30), 'armor_dark', bevel_w=0.05))
    on_face(1, box((0.0, 1.66, front + 0.012), (0.56, 0.52, 0.02), 'dark', bevel_w=0.0))
    for side in (1, -1):
        on_face(1, box((0.265 * side, 1.64, front + 0.036), (0.235, 0.46, 0.02), 'steel', bevel_w=0.012))
        on_face(1, box((0.04 * side, 1.66, front + 0.062), (0.012, 0.07, 0.012), 'bare', bevel_w=0.0))
        on_face(1, box((0.64 * side, 2.05, front + 0.02), (0.045, 0.085, 0.03), 'glow_warm', bevel_w=0.0))
    hop = frustum((0.0, 2.20, 3.30), (0.46, 0.26, 0.30), top=(1.30, 1.30), mat='armor_dark', bevel_w=0.03)
    hop_top = face_plate(hop, 'y', 1)
    if hop_top:
        inset(hop, hop_top, 0.06, -0.20, 'shadowed')
    on_face(3, hop)
    on_face(3, box((0.0, 1.84, 3.06), (0.20, 0.11, 0.22), 'armor_dark', bevel_w=0.03))
    for side in (1, -1):
        on_face(3, box((0.38 * side, 1.555, 3.44), (0.05, 0.415, 0.05), 'steel', bevel_w=0.012))
    on_face(3, box((0.0, 1.50, 3.44), (0.38, 0.035, 0.03), 'steel', bevel_w=0.0))
    for side in (1, -1):
        on_face(3, cyl((0.27 * side, 3.14, 2.62), 0.17, 0.15, 0.86, 10, 'armor_dark', bevel_w=0.03))
        on_face(3, cyl((0.27 * side, 4.00, 2.62), 0.20, 0.20, 0.08, 10, 'dark', bevel_w=0.02))
    lean = wall(1.86) - wall(2.78)
    on_face(0, frustum((0.0, 2.32, wall(1.86) + 0.03), (0.27, 0.46, 0.012), top=(1.0, 1.0),
                       shift=(0.0, -lean), mat='team', bevel_w=0.0))
    on_face(0, cyl((-0.33, 2.80, wall(2.78) + 0.055), 0.026, 0.026, 0.66, 6, 'steel', axis='x', bevel_w=0.0))
    # Stage three: the control head, narrow and glazed. It turns slowly, with
    # the mast, like a traffic-control tower sweeping the pad.
    m.group('Head', (0.0, 3.16, 0.0))
    # Rounded at its top only: the foot stands on the drum as it did, and
    # FXDirector.RoofOf's row is measured on it (rounded too, the roof at
    # r/R 3/8 read 0.28 m lower).
    tower = cyl((0, 3.16, 0), 1.86, 1.30, 1.34, 8, 'armor', bevel_w=0.0)
    # The top rim rounded first, then the foot's rim and the eight seams up the wall chamfered as
    # they always were (without the seams this was the one hard-edged mass among rounded ones).
    # Seams first, the top ring had eight 11 cm edges and sf_model.bevel clamped its 14 cm to 5.
    bevel(tower, 0.14, 3, geom=[e for e in tower.edges
                                if all(abs(v.co.y - 4.50) < 1e-4 for v in e.verts)])
    bevel(tower, 0.06, 1, geom=[e for e in tower.edges
                                if all(abs(v.co.y - 3.16) < 1e-4 for v in e.verts)
                                or (min(v.co.y for v in e.verts) < 3.16 + 1e-4
                                    and max(v.co.y for v in e.verts) > 3.66)])
    m.add(tower)
    gl_r = cone_radius_at(1.86, 1.30, 1.34, 0.96) + 0.05
    m.add(cyl((0, 4.12, 0), gl_r, gl_r, 0.30, 8, 'glow_cyan', caps=False,
              bevel_w=0.0))
    m.add(cyl((0, 4.50, 0), 1.42, 0.98, 0.30, 8, 'armor_dark', bevel_w=0.07, bevel_seg=3))
    m.add(cyl((0, 4.80, 0), 0.86, 0.70, 0.14, 8, 'dark', bevel_w=0.03))

    m.group('')
    # Ducting up one flank, and a mast: both break the rotational symmetry.
    duct_a = face_angle(2, 8)
    dx, dz = math.cos(duct_a), math.sin(duct_a)
    for (yb, hh, rr2) in ((1.10, 2.00, 0.26), (3.10, 1.05, 0.20)):
        pr = cone_radius_at(3.40, 2.75, 1.80, min(yb - 1.14, 1.80)) + 0.26
        m.add(cyl((dx * pr, yb, dz * pr), rr2, rr2, hh, 12, 'steel', bevel_w=0.03))
    m.add(cyl((dx * 3.40, 3.16, dz * 3.40), 0.34, 0.24, 0.30, 12, 'dark',
              bevel_w=0.04))
    m.group('Head', (0.0, 3.16, 0.0))
    m.add(cyl((-dx * 1.30, 4.70, -dz * 1.30), 0.075, 0.045, 0.34, 6, 'steel',
              bevel_w=0.0))
    m.add(box((-dx * 1.30, 5.00, -dz * 1.30), (0.075, 0.05, 0.075),
              'glow_warm', bevel_w=0.0))
    return m



def build_garrison():
    """Garrison: a fortress with an asymmetric watchtower.

    Battered walls -- wider at the base than the top -- read as fortification
    rather than as a shed, and the tower on one corner gives the building an
    orientation. A symmetrical box with a stripe on the roof does not.
    """
    m = Model(MESH_GARRISON, 'GARRISON')

    m.add(box((0, 0.26, 0), (3.20, 0.26, 3.70), 'dark', bevel_w=0.07))
    m.add(frustum((0, 0.62, 0), (3.02, 0.36, 3.52), top=(0.95, 0.96),
                  mat='armor_dark', bevel_w=0.14, bevel_seg=3))

    # Main block, battered.
    main = frustum((0, 1.72, -0.16), (2.78, 1.10, 3.24), top=(0.80, 0.88),
                   shift=(0.0, 0.06), mat='armor', bevel_w=0.24, bevel_seg=3)
    panel(main, 'x', 1, 0.34, -0.08, 'shadowed')
    panel(main, 'x', -1, 0.34, -0.08, 'shadowed')
    m.add(main)

    # Buttress ribs, leaning with the wall.
    for side in (1, -1):
        for zc in (-2.30, -0.90, 0.50, 1.86):
            rb = frustum((2.72 * side, 1.66, zc), (0.26, 1.16, 0.30),
                         top=(0.62, 0.86), shift=(-0.16 * side, 0.0),
                         mat='armor_dark', bevel_w=0.04)
            m.add(rb)

    # Angled roof plates meeting at a ridge, rather than a flat lid.
    for side in (1, -1):
        rp = frustum((1.05 * side, 2.94, -0.10), (1.18, 0.14, 3.00),
                     top=(0.92, 0.94), mat='armor_lit', bevel_w=0.065, bevel_seg=3)
        rot(rp, math.radians(-9 * side), 'Z', (0, 2.88, 0))
        m.add(rp)
    m.add(box((0, 3.10, -0.10), (0.34, 0.11, 3.02), 'team', bevel_w=0.04))
    # After the concept sheet (Art/Source/llm/ConceptArt/garrison_sheet.jpg, 2026-12-15): the
    # ridge's plates lie under straps; framed firing slits between the ribs (`canopy_warm`: dark
    # glass by day, lamplight at night), sheared with the battered wall; a vent in the back wall;
    # below, the tower's battlements, the muster door and its steps, the sandbags.
    for zc in (-2.5, -1.3, -0.1, 1.1, 2.3):
        m.add(box((0, 3.10, zc), (0.365, 0.128, 0.055), 'armor_dark', bevel_w=0.02))
    for side in (1, -1):
        for zc in (-1.60, -0.20, 1.18):
            m.add(frustum((2.43 * side, 1.75, zc), (0.06, 0.17, 0.34), shift=(-0.086 * side, 0.0),
                          mat='armor_dark', bevel_w=0.02))
            m.add(frustum((2.456 * side, 1.75, zc), (0.016, 0.055, 0.24), shift=(-0.028 * side, 0.0),
                          mat='canopy_warm', bevel_w=0.0))
    m.add(frustum((0.90, 1.70, -3.26), (0.60, 0.30, 0.05), shift=(0.0, 0.123), mat='armor_dark', bevel_w=0.02))
    for yc in (1.54, 1.70, 1.86):
        m.add(box((0.90, yc, -3.24 + 0.2045 * (yc - 1.4) - 0.072), (0.50, 0.042, 0.014), 'shadowed', bevel_w=0.0))

    # Watchtower on one corner. This is the silhouette.
    tx, tz = -1.90, -2.42
    m.add(frustum((tx, 2.30, tz), (0.98, 2.30, 0.98), top=(0.82, 0.82),
                  mat='armor', bevel_w=0.18, bevel_seg=3))
    m.add(frustum((tx, 4.72, tz), (0.92, 0.22, 0.92), top=(1.18, 1.18),
                  mat='armor_dark', bevel_w=0.09, bevel_seg=3))
    m.add(box((tx, 4.44, tz + 0.84), (0.60, 0.22, 0.05), 'glow_amber',
              bevel_w=0.02))
    m.add(box((tx + 0.84, 4.44, tz), (0.05, 0.22, 0.60), 'glow_amber',
              bevel_w=0.02))
    m.add(frustum((tx, 5.04, tz), (0.72, 0.13, 0.72), top=(0.55, 0.55),
                  mat='team', bevel_w=0.04))
    for sx, sz in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
        m.add(box((tx + 0.92 * sx, 5.045, tz + 0.92 * sz), (0.15, 0.115, 0.15), 'armor', bevel_w=0.025))
    for sx, sz in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        m.add(box((tx + 0.97 * sx, 5.045, tz + 0.97 * sz), (0.10 if sx else 0.20, 0.115, 0.20 if sx else 0.10),
                  'armor', bevel_w=0.025))
    # Vertical team banner down the tower face, on the silhouette edge.
    m.add(box((tx + 0.96, 2.60, tz), (0.05, 1.30, 0.42), 'team', bevel_w=0.025))

    # Armoured bay door in a heavy angled frame.
    frame = frustum((0, 1.32, 3.06), (1.66, 1.20, 0.24), top=(0.86, 1.0),
                    mat='armor_dark', bevel_w=0.09, bevel_seg=3)
    df = face_plate(frame, 'z', 1)
    if df:
        inset(frame, df, 0.16, -0.12, 'dark')
    m.add(frame)
    # The muster door: two ribbed leaves under a lit transom (one amber panel until 2026-12-15).
    for side in (1, -1):
        m.add(box((0.62 * side, 1.16, 3.22), (0.595, 0.82, 0.05), 'steel', bevel_w=0.02))
        for yc in (1.16, 1.48, 1.80):
            m.add(box((0.62 * side, yc, 3.272), (0.54, 0.035, 0.018), 'armor_dark', bevel_w=0.0))
        m.add(box((0.10 * side, 1.32, 3.285), (0.022, 0.13, 0.022), 'bare', bevel_w=0.0))
        # A lamp on each post, behind glass in the wing's colour as a camp's are (lore section 13).
        m.add(box((1.56 * side, 2.04, 3.365), (0.070, 0.12, 0.070), 'lamp_glass', bevel_w=0.012))
        for yc in (1.90, 2.18):
            m.add(box((1.56 * side, yc, 3.355), (0.092, 0.024, 0.092), 'dark', bevel_w=0.0))
    m.add(box((0, 2.02, 3.23), (1.24, 0.035, 0.055), 'armor_dark', bevel_w=0.0))
    m.add(box((0, 2.17, 3.22), (1.16, 0.10, 0.04), 'glow_amber', bevel_w=0.0))
    # Steps from the plinth's top down to the ground: the door stood a metre up with none.
    for k, (top, zf) in enumerate(((0.78, 3.74), (0.50, 3.94), (0.24, 4.14))):     # each wider than the one over it: no shared side plane
        z0, y0 = 3.26 - 0.02 * k, -0.02 - 0.02 * k
        m.add(box((0, (top + y0) * 0.5, (z0 + zf) * 0.5), (1.14 + 0.04 * k, (top - y0) * 0.5, (zf - z0) * 0.5),
                  'armor_dark', bevel_w=0.025))
    for side in (1, -1):
        for (bx, by, bz) in ((1.42, 0.095, 3.86), (1.42, 0.095, 4.28), (1.42, 0.265, 3.98), (1.43, 0.435, 3.88)):
            m.add(box((bx * side, by, bz), (0.15, 0.10, 0.22), 'canvas', bevel_w=0.06, bevel_seg=1))
    for side in (1, -1):
        m.add(frustum((1.58 * side, 1.34, 3.20), (0.13, 1.20, 0.13),
                      top=(0.7, 0.7), mat='steel', bevel_w=0.025))
    # Blast deflectors flanking the door.
    for side in (1, -1):
        bd = frustum((2.26 * side, 0.72, 3.30), (0.30, 0.72, 0.60),
                     top=(0.45, 0.70), mat='armor_dark', bevel_w=0.045)
        rot(bd, math.radians(11 * side), 'Z', (2.26 * side, 0.0, 3.30))
        m.add(bd)

    m.add(cyl((2.40, 2.96, -2.60), 0.09, 0.05, 1.70, 8, 'steel', bevel_w=0.0))
    m.add(box((2.40, 4.70, -2.60), (0.07, 0.05, 0.07), 'glow_warm', bevel_w=0.0))
    return m



def build_workshop():
    """Workshop: a hangar under a gantry crane.

    The arch alone was the most readable of the old buildings, so it stays.
    What it lacked was anything above the roofline: a straddle crane on rails
    gives the building a tall open structure that is unmistakable from above
    and still reads in silhouette from the side, which no amount of surface
    panelling on a shed will do.
    """
    m = Model(MESH_WORKSHOP, 'WORKSHOP')

    m.add(box((0, 0.26, 0), (3.70, 0.26, 4.20), 'dark', bevel_w=0.07))
    m.add(frustum((0, 0.60, 0), (3.52, 0.34, 4.02), top=(0.96, 0.97),
                  mat='armor_dark', bevel_w=0.055))

    # Arched hangar. Its rim is left unbevelled so the arch keeps its curve.
    m.add(cyl((0, 0.94, -3.42), 2.46, 2.46, 6.90, 24, 'armor', axis='z',
              bevel_w=0.0))
    for zc in (-2.45, -0.85, 0.75, 2.35):
        m.add(tube((0, 0.94, zc), 2.58, 2.42, 0.24, 24, 'armor_dark', axis='z'))
    m.add(frustum((0, 1.10, -3.58), (2.52, 1.50, 0.20), top=(0.86, 1.0),
                  mat='armor_dark', bevel_w=0.055))
    m.add(box((0, 0.90, -3.76), (1.05, 1.00, 0.06), 'dark', bevel_w=0.02))

    # Hangar mouth: heavy angled frame with the lit opening set into it.
    mouth = frustum((0, 1.16, 3.56), (2.34, 1.56, 0.22), top=(0.88, 1.0),
                    mat='armor_dark', bevel_w=0.06)
    mf = face_plate(mouth, 'z', 1)
    if mf:
        inset(mouth, mf, 0.22, -0.12, 'dark')
    m.add(mouth)
    # After the concept sheet (Art/Source/llm/ConceptArt/workshop_sheet.jpg, 2026-12-15): the roller
    # door half up over the lit floor (the whole mouth was one glowing plate).
    m.add(box((0, 1.00, 3.69), (1.84, 1.20, 0.02), 'shadowed', bevel_w=0.0))
    m.add(box((0, 1.16, 3.715), (1.70, 0.24, 0.02), 'glow_amber', bevel_w=0.0))
    for k in range(6):
        m.add(box((0, 1.515 + 0.135 * k, 3.725), (1.84, 0.060, 0.025), 'steel', bevel_w=0.015))
    m.add(box((0, 1.435, 3.735), (1.86, 0.022, 0.040), 'dark', bevel_w=0.0))
    m.add(box((0, 2.33, 3.745), (1.80, 0.090, 0.070), 'armor_dark', bevel_w=0.02))
    for side in (1, -1):
        # A floodlight on each post of the portal: electric, a works' light (lore section 3), not a camp's lamp.
        m.add(box((2.20 * side, 2.52, 3.880), (0.105, 0.070, 0.085), 'dark', bevel_w=0.012))
        m.add(box((2.20 * side, 2.515, 3.970), (0.080, 0.046, 0.012), 'glow_warm', bevel_w=0.0))
    for yc in (1.18, 1.46, 1.74):
        m.add(box((0, yc, -3.826), (0.98, 0.028, 0.018), 'steel', bevel_w=0.0))
    for side in (1, -1):
        m.add(frustum((2.20 * side, 1.20, 3.68), (0.20, 1.50, 0.20),
                      top=(0.6, 0.6), mat='steel', bevel_w=0.03))

    # Gantry crane straddling the hangar, offset down the pad so the shape is
    # not mirror-symmetric front to back.
    gz = -0.60
    for side in (1, -1):
        leg = frustum((3.16 * side, 1.92, gz), (0.34, 1.92, 0.30),
                      top=(0.52, 0.70), shift=(-0.22 * side, 0.0),
                      mat='steel', bevel_w=0.04)
        m.add(leg)
        m.add(box((3.16 * side, 0.98, gz), (0.44, 0.13, 0.46), 'dark',
                  bevel_w=0.03))
        # Diagonal brace.
        br = box((2.30 * side, 2.30, gz), (0.78, 0.07, 0.10), 'steel',
                 bevel_w=0.02)
        rot(br, math.radians(26 * side), 'Z', (2.94 * side, 2.30, gz))
        m.add(br)
    m.add(box((0, 3.90, gz), (3.10, 0.17, 0.26), 'armor_dark', bevel_w=0.04))
    m.add(box((0, 4.06, gz), (3.16, 0.09, 0.34), 'team', bevel_w=0.03))
    # Trolley and hook hanging off the beam, deliberately off-centre.
    m.group('Trolley', (-1.15, 3.62, gz))   # travels along the beam
    # It runs 3.4 m along the beam, over the ridge (3.52 at the rib under it): the carriage and the
    # drawn-up hook stay above that. The hook hung to 2.65, 75 cm inside the roof.
    m.add(box((-1.15, 3.650, gz), (0.34, 0.070, 0.30), 'armor_dark', bevel_w=0.015))
    for side in (1, -1):
        m.add(box((-1.15, 3.765, gz + 0.320 * side), (0.28, 0.175, 0.026), 'steel', bevel_w=0.010))
        for xc in (-1.33, -0.97):
            m.add(cyl((xc, 3.86, gz + (0.344 if side > 0 else -0.366)), 0.055, 0.055, 0.022, 8, 'bare', axis='z', bevel_w=0.0))
    m.add(cyl((-1.39, 3.740, gz + 0.465), 0.100, 0.100, 0.46, 12, 'gunmetal', axis='x', bevel_w=0.0))
    for xc in (-1.41, -0.95):
        m.add(cyl((xc, 3.740, gz + 0.465), 0.125, 0.125, 0.04, 12, 'steel', axis='x', bevel_w=0.0))
    m.add(box((-1.15, 3.608, gz + 0.465), (0.055, 0.045, 0.040), 'bare', bevel_w=0.010))
    m.group('')
    for side in (1, -1):
        m.add(box((3.16 * side, 4.02, gz), (0.11, 0.09, 0.11), 'glow_dim',
                  bevel_w=0.0))

    # Exhaust stacks, canted outward.
    for side in (1, -1):
        st = frustum((2.92 * side, 1.70, -2.80), (0.34, 1.10, 0.34),
                     top=(0.74, 0.74), shift=(0.16 * side, 0.0),
                     mat='steel', bevel_w=0.04)
        m.add(st)
        m.add(tube((3.08 * side, 2.80, -2.80), 0.30, 0.21, 0.22, 10, 'dark',
                   axis='y'))
        m.add(cyl((3.08 * side, 2.92, -2.80), 0.215, 0.215, 0.02, 10, 'shadowed', bevel_w=0.0))
        for yc, xc, hw in ((1.50, 2.985, 0.320), (2.30, 3.043, 0.300)):
            m.add(box((xc * side, yc, -2.80), (hw, 0.050, hw), 'armor_dark', bevel_w=0.015))
        m.add(box((2.50 * side, 1.90, -2.80), (0.27, 0.050, 0.060), 'steel', bevel_w=0.0))
    # Apron markings.
    for side in (1, -1):
        m.add(box((1.50 * side, 0.54, 3.30), (0.16, 0.03, 0.70), 'glow_dim',
                  bevel_w=0.0))
    # Roof ventilators between the ribs, under the beam's height.
    for zc in (-1.53, 1.67, 2.97):
        m.add(frustum((0, 3.46, zc), (0.22, 0.12, 0.25), top=(0.9, 0.9), mat='shadowed', bevel_w=0.0))
        m.add(frustum((0, 3.605, zc), (0.30, 0.040, 0.33), top=(0.55, 0.75), mat='armor_dark', bevel_w=0.012))
    # The crane's rails and the wheels it rolls on.
    for side in (1, -1):
        m.add(box((3.16 * side, 0.962, gz), (0.07, 0.030, 1.20), 'steel', bevel_w=0.0))
        for dz in (0.53, -0.53):
            m.add(cyl((3.16 * side - 0.05, 1.080, gz + dz), 0.092, 0.092, 0.10, 10, 'gunmetal', axis='x', bevel_w=0.0))
    # East side: a lean-to off the vault over a work bench, gas bottles in a rack.
    lean = box((2.75, 2.20, 1.60), (0.70, 0.025, 1.00), 'rust', bevel_w=0.0)
    rot(lean, math.radians(-18.7), 'Z', (2.75, 2.20, 1.60))
    m.add(lean)
    for zc in (0.72, 1.60, 2.48):
        rib = box((2.75, 2.240, zc), (0.70, 0.022, 0.035), 'armor_dark', bevel_w=0.0)
        rot(rib, math.radians(-18.7), 'Z', (2.75, 2.20, zc))
        m.add(rib)
    for zc in (0.72, 2.48):
        m.add(box((3.28, 1.462, zc), (0.040, 0.545, 0.040), 'steel', bevel_w=0.0))
    m.add(box((2.93, 1.320, 1.60), (0.25, 0.030, 0.64), 'rust', bevel_w=0.010))
    for zc in (1.08, 2.12):
        m.add(box((2.93, 1.110, zc), (0.20, 0.190, 0.030), 'armor_dark', bevel_w=0.0))
    m.add(box((2.92, 1.415, 1.32), (0.09, 0.075, 0.12), 'gunmetal', bevel_w=0.015))
    m.add(box((2.96, 1.445, 1.86), (0.13, 0.105, 0.15), 'armor_dark', bevel_w=0.015))
    for xc in (2.72, 2.93):
        for zc in (-1.58, -1.80):
            m.add(cyl((xc, 0.92, zc), 0.090, 0.090, 0.74, 10, 'steel' if xc < 2.8 else 'team_dark', bevel_w=0.020))
            m.add(cyl((xc, 1.64, zc), 0.034, 0.034, 0.09, 6, 'bare', bevel_w=0.0))
    for zc in (-1.500, -1.880):
        m.add(box((2.825, 1.420, zc), (0.23, 0.025, 0.014), 'dark', bevel_w=0.0))
    # West side: road wheels stacked flat and a run of spare track.
    for zc, n in ((1.02, 3), (1.78, 2)):
        for k in range(n):
            m.add(cyl((-2.98, 0.93 + 0.198 * k, zc), 0.34, 0.34, 0.200, 14, 'rubber', bevel_w=0.030))
        m.add(cyl((-2.98, 0.93 + 0.198 * n - 0.028, zc), 0.200, 0.180, 0.036, 10, 'steel', bevel_w=0.0))
        m.add(cyl((-2.98, 0.93 + 0.198 * n, zc), 0.070, 0.070, 0.030, 8, 'bare', bevel_w=0.0))
    for k in range(6):
        m.add(box((-2.98, 0.975, 2.36 + 0.135 * k), (0.27, 0.045, 0.055), 'gunmetal', bevel_w=0.012))
        m.add(box((-2.98, 1.040, 2.36 + 0.135 * k), (0.045, 0.034, 0.028), 'steel', bevel_w=0.0))
    return m



def build_bunkhouse():
    """Bunkhouse: a supply silo with radiator fins.

    Squat and round is the hardest silhouette to make distinct, so the fins do
    the work: six plates standing well proud of the drum give the outline
    teeth in plan view, which is the view that matters for a building this
    low, and separate it at a glance from the foundry's round base.
    """
    m = Model(MESH_BUNKHOUSE, 'BUNKHOUSE')

    m.add(cyl((0, 0, 0), 2.00, 1.90, 0.34, 6, 'dark', bevel_w=0.08, bevel_seg=3))
    body = cyl((0, 0.34, 0), 1.76, 1.44, 0.92, 6, 'armor', bevel_w=0.16, bevel_seg=3)
    m.add(body)

    # Radiator fins, canted and reaching past the drum.
    for i in range(6):
        a = face_angle(i, 6)
        fr = cone_radius_at(1.76, 1.44, 0.92, 0.42)
        # Built on +Z and carried round (orient_radial's rule: built at their places and
        # turned about the axis, the six fins stood in three pairs, two of them crossed).
        fin = frustum((0.0, 0.78, fr + 0.42),
                      (0.10, 0.60, 0.58), top=(0.72, 0.72), shift=(0.0, -0.10),
                      mat='armor_dark', bevel_w=0.035)
        orient_radial(fin, a)
        m.add(fin)
        # Fin ribs, cheap and they catch the light along the outer edge.
        for k in (-1, 0, 1):
            rb = box((0.0, 0.78 + k * 0.30, fr + 0.58), (0.055, 0.045, 0.42),
                     'shadowed', bevel_w=0.0)
            orient_radial(rb, a)
            m.add(rb)
        m.add(cyl((math.cos(a) * (fr + 0.05), 0.40, math.sin(a) * (fr + 0.05)),
                  0.11, 0.09, 0.80, 6, 'steel', bevel_w=0.0))

    # Lit collar and a stepped cap, so the top is not a flat lid. The collar lies on the straight
    # wall under the rounded shoulder (the top 16 cm): up at the rim the wall had drawn back under
    # it and it stood 7-12 cm clear.
    slit_r = cone_radius_at(1.76, 1.44, 0.92, 0.67) + 0.03
    m.add(cyl((0, 0.97, 0), slit_r, slit_r, 0.12, 6, 'glow_cyan', caps=False,
              bevel_w=0.0))
    m.add(ring_flat((0, 1.26, 0), 0.96, 1.54, 18, 'team', thickness=0.10))
    m.add(cyl((0, 1.26, 0), 0.94, 0.78, 0.26, 6, 'armor_dark', bevel_w=0.06, bevel_seg=3))
    m.add(cyl((0, 1.52, 0), 0.62, 0.44, 0.12, 6, 'steel', bevel_w=0.025))
    # Beacon.
    m.add(cyl((0, 1.62, 0), 0.13, 0.13, 0.08, 8, 'dark', bevel_w=0.018))
    m.add(box((0, 1.70, 0), (0.09, 0.05, 0.09), 'glow_warm', bevel_w=0.0))
    return m


def build_ore():
    """Ore seam: quenchstone breaking the ground along a crack (2026-11-25 rework).

    These sit on the map for the whole match and are what a player scans the
    ground for, so they have to read at a glance. The old druse (a radial
    bouquet on a round rock) read as a toy repeated forty times; this one reads
    as a seam: a slab of dark bedrock split along a crack, the two halves
    tipped apart, and a comb of crystals erupting from the crack, leaning out
    to either side. One tall shard stands off-centre so no two outcrops (each
    turned and sized by the map) look alike from the camera, a few prisms are
    broken off flat (struck seams in the field), and loose shards lie in the
    rubble. The crystals stay one group ('Crystals') so the game can shrink
    them as the seam is mined or chipped; the glow is shaded in SF_Unit (the
    crystal material), not modelled.
    """
    m = Model(MESH_ORE, 'ORE')

    # Bedrock: broken blocks either side of a crack along X, tipped apart (the
    # crystals forced them open), and a few small stones round them. Blocks, not
    # two long halves: stretched along the crack and mossed, those read as logs.
    for x, z, sx, tilt, seed in ((-0.48, 0.36, 0.78, 0.22, 11), (0.42, 0.32, 0.86, 0.16, 13),
                                 (-0.40, -0.38, 0.88, -0.24, 17), (0.52, -0.34, 0.74, -0.20, 19)):
        block = blob((0.0, 0.0, 0.0), 0.5, 7, 5, seed, 0.85, 'rock')
        xform(block, Matrix.Diagonal((sx * 1.15, 0.62, 0.82, 1.0)))
        rot(block, tilt, 'X')
        rot(block, 0.35 * ((seed % 5) - 2) / 2.0, 'Y')
        xform(block, Matrix.Translation((x, 0.02, z)))
        m.add(block)
    for (x, z, r, seed) in ((0.98, 0.42, 0.22, 29), (-1.02, -0.30, 0.19, 31), (0.35, -0.86, 0.15, 37), (-0.48, 0.80, 0.14, 41)):
        m.add(blob((x, -0.02, z), r, 6, 4, seed, 0.8, 'rock'))

    m.group('Crystals', (0.0, 0.0, 0.0))
    # (x along the crack, z off it, height, radius, lean out of the crack, broken off)
    # Leaning out to the side the shard grows on, a little along the crack too,
    # so the comb fans like a split geode, not a hedge.
    shards = [(0.30, 0.04, 2.35, 0.36, 0.10, False),    # the tall one, off-centre
              (-0.10, -0.08, 1.55, 0.30, -0.26, False),
              (0.70, -0.06, 1.20, 0.26, -0.30, False),
              (-0.52, 0.08, 1.30, 0.27, 0.30, False),
              (0.02, 0.14, 0.95, 0.24, 0.42, True),
              (-0.86, -0.04, 0.80, 0.21, -0.40, False),
              (1.00, 0.06, 0.72, 0.19, 0.44, False),
              (-0.30, -0.16, 0.70, 0.20, -0.52, True),
              (0.50, 0.16, 0.86, 0.18, 0.50, False),
              (-0.70, 0.18, 0.58, 0.15, 0.62, False),
              (0.86, -0.18, 0.55, 0.14, -0.62, True),
              (-1.10, 0.10, 0.44, 0.12, 0.70, False),
              (0.16, -0.20, 0.62, 0.15, -0.58, False),
              # Slender needles among the prisms: the silhouette bristles instead
              # of reading as a few blunt blocks.
              (0.42, -0.02, 1.70, 0.09, -0.14, False),
              (-0.22, 0.04, 1.40, 0.09, 0.18, False),
              (0.12, -0.04, 1.15, 0.08, -0.22, False),
              (-0.62, -0.02, 1.05, 0.07, -0.20, False),
              (0.62, 0.04, 0.98, 0.07, 0.24, False)]
    for k, (sx, sz, h, r, lean, broken) in enumerate(shards):
        spin = (k * 0.37) % (math.pi / 3)
        shard = (k * 0.618034 + 0.13) % 1.0
        body_h = h * (0.88 if broken else 0.62)
        parts = [cyl((sx, -0.05, sz), r, r * 0.82, body_h, 6, 'crystal', bevel_w=0.0)]
        if not broken:
            parts.append(cyl((sx, -0.05 + body_h, sz), r * 0.82, r * 0.04, h * 0.38, 6, 'crystal', bevel_w=0.0))
        along = 0.12 * math.sin(k * 2.1)
        for part in parts:
            S.set_vdata(part, g=shard, b=lambda co, h=h: max(0.0, min(1.0, (co.y + 0.05) / h)))
            mark_flat(part)
            rot(part, spin, 'Y', (sx, -0.05, sz))
            rot(part, lean, 'X', (sx, -0.05, sz))
            rot(part, -along, 'Z', (sx, -0.05, sz))
            m.add(part)
    # Loose shards in the rubble, lying almost flat.
    for k, (sx, sz, h, r, a) in enumerate(((1.12, 0.50, 0.34, 0.08, 0.6), (-1.08, -0.56, 0.30, 0.07, 2.4),
                                           (-0.20, -0.98, 0.26, 0.07, 4.1), (0.62, -0.84, 0.22, 0.06, 5.3),
                                           (-0.95, 0.62, 0.24, 0.06, 1.2), (0.30, 1.00, 0.20, 0.05, 3.3),
                                           (1.25, -0.30, 0.18, 0.05, 5.9), (-0.40, 0.95, 0.16, 0.05, 0.9))):
        s = cyl((sx, 0.02, sz), r, r * 0.12, h, 6, 'crystal', bevel_w=0.0)
        S.set_vdata(s, g=(k * 0.414 + 0.71) % 1.0, b=lambda co, h=h: max(0.0, min(1.0, (co.y - 0.02) / h)))
        mark_flat(s)
        rot(s, 1.15, 'X', (sx, 0.02, sz))
        rot(s, a, 'Y', (sx, 0.02, sz))
        m.add(s)
    m.group('')
    return m


def build_boulder():
    """Boulder: angular rock.

    The procedural version is a noise-displaced sphere, which reads as a
    potato. Large flat facets with hard edges read as stone, and they also
    catch the cliff texture the renderer assigns this mesh far better than a
    smoothly undulating surface does.
    """
    m = Model(MESH_BOULDER, 'BOULDER')
    m.add(blob((0, 0.18, 0), 0.80, 8, 5, 7, 0.72, 'rock'))
    m.add(blob((0.44, 0.10, -0.30), 0.38, 6, 4, 21, 0.85, 'rock'))
    m.add(blob((-0.36, 0.08, 0.34), 0.31, 6, 4, 33, 0.85, 'rock'))
    return m


# ---------------------------------------------------------------- main
BUILDERS = [
    build_worker, build_trooper, build_mauler_hull, build_mauler_turret,
    build_foundry, build_garrison, build_workshop, build_bunkhouse,
    build_ore, build_boulder,
]


def main():
    root = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
    out = os.path.join(root, 'assets', 'models.bin')

    models = []
    for fn in BUILDERS:
        models.append(fn())

    report, nbytes = S.write_pack(out, models)

    print('%-16s %8s %8s %8s %8s %8s' % ('mesh', 'verts', 'tris', 'radius', 'height', 'minY'))
    print('-' * 62)
    tot_v = tot_t = 0
    for name, nv, nt, rad, hi, lo in report:
        print('%-16s %8d %8d %8.2f %8.2f %8.2f' % (name, nv, nt, rad, hi, lo))
        tot_v += nv
        tot_t += nt
    print('-' * 62)
    print('%-16s %8d %8d   %.1f KB' % ('TOTAL', tot_v, tot_t, nbytes / 1024.0))
    print('\nwrote %s' % out)


if __name__ == '__main__':
    main()
