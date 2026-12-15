"""build_roster.py -- the wider roster's models, and an exporter for them alone.

    Blender --background --factory-startup --python Tools/blender/build_roster.py -- <out_dir>

Same authoring rules as build_models.py: game space, +Y up, +Z forward, origin on
the ground at the model's centre, silhouette first, the shared primitive library
and palette, movable parts as Model.group (UnitView animates them by name).

    THUMPER        mortar infantry: a Trooper's frame, tube over the shoulder
    SCORCHER       flame infantry: fuel tanks on the back, a lance with a pilot light
    MARKSMAN       sniper: long rifle and scope, a slimmer pack, a cowl
    PROSPECTOR     armed ore truck: six wheels, a cab, a drill under the nose, a hopper
    PROSPECTOR_TURRET  its machine gun on the cab roof (Barrel kicks back)
    LANCER_HULL    low, fast tank destroyer on tracks
    LANCER_TURRET  a flat turret with one very long gun
    AEGIS_HULL     anti-aircraft tank: a boxy hull on six wheels
    AEGIS_TURRET   twin cannons angled up and a radar dish
    HAULER         heavy ore carrier: tracks, a cab and a great hopper
    KESTREL        gunship: a fuselage between two ducted rotors, rocket pods
    SWIFT          interceptor: a delta wing, twin fins, one hot engine
    ROCKETEER      anti-armour infantry: a long rocket launcher level on the shoulder
    IRONCLAD_LEGS  the mini-mech's legs and pelvis (ThighX > ShinX > FootX, walked by IK)
    IRONCLAD_TORSO its turning upper half: twin shoulder cannons, missile pods
    MECHHUNTER_HULL    light four-wheeled chassis, thin armour, a flag on a pole (Banner)
    MECHHUNTER_TURRET  an open mount with a long coil lance for killing Mechs (Barrel)
    ARMORY         upgrade works: forge hall, chimney, weapon racks
    AIRFIELD       landing pads, a tower and a hangar
    BIOLAB         glass vats round a domed hall, the creatures' cradle
    FIELD_HOSPITAL the guild surgeons' canvas ward tent: an awning over its door, four pallets
                   in the open before it (meta `beds`), a lamp post, a hand-cart, the wing's pennant

Only these are exported (with their chunks for structures), and their entries are
merged into models.json: the full export_fbx.py run rewrites every FBX
byte-for-byte differently, so it is not used for an addition.
"""

import json
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bmesh
import bpy  # noqa: F401
from mathutils import Matrix, Vector

import sf_model as S
import build_models as B
import build_models_ext as E
from sf_model import Model, box, frustum, cyl, tube, sphere, ring_flat, inset, face_plate, xform

MESH_BASE = 40
_DROPPED = []
LANCER_TURRET_Y = 1.18
AEGIS_TURRET_Y = 1.30
IRONCLAD_TORSO_Y = 2.30
PROSPECTOR_TURRET_Y = 1.50
MECHHUNTER_TURRET_Y = 0.92


def turn(bm, angle, axis, pivot=(0, 0, 0)):
    """build_models.rot, for a part turned on purpose: its built box no longer bounds it."""
    S._EXPECT.pop(id(bm), None)
    return B.rot(bm, angle, axis, pivot)


def _strip_group(m, name):
    """Drop a group's parts from a model built by another builder (the Trooper's rifle).
    The dropped parts are kept alive (and their bounds records cleared): sf_model keys its
    records by id(bmesh), and a freed part's id reused by a new one hands it a stale record."""
    for p, g in zip(m.parts, m.part_groups):
        if g == name:
            S._EXPECT.pop(id(p), None)
            _DROPPED.append(p)
    keep = [(p, g) for p, g in zip(m.parts, m.part_groups) if g != name]
    m.parts = [p for p, _ in keep]
    m.part_groups = [g for _, g in keep]
    m.groups.pop(name, None)
    return m


def _infantry(mesh_id, name):
    """A Trooper's frame without its rifle: legs, chest, pauldrons, pack, cowl."""
    m = B.build_trooper()
    _strip_group(m, 'Gun')
    m.mesh_id = mesh_id
    m.name = name
    m.group('')
    return m


# ---------------------------------------------------------------- infantry
def build_thumper():
    """Thumper: a mortar tube carried over the right shoulder, the baseplate slung on
    the back and a bandolier of shells -- the tube is the silhouette."""
    m = _infantry(MESH_BASE + 0, 'THUMPER')
    # Shell racks either side of the pack.
    for side in (1, -1):
        m.add(box((0.24 * side, 1.18, -0.44), (0.07, 0.20, 0.06), 'armor_dark', bevel_w=0.02))
        for k in range(3):
            m.add(cyl((0.24 * side, 1.02 + k * 0.13, -0.50), 0.035, 0.035, 0.10, 6, 'glow_dim', axis='z', bevel_w=0.0))
    # Baseplate on the back.
    plate = cyl((0, 1.30, -0.50), 0.36, 0.36, 0.07, 12, 'steel', axis='z', bevel_w=0.015)
    m.add(plate)
    # The tube: over the shoulder, muzzle up and forward; it kicks back when fired.
    m.group('Gun', (0.30, 1.40, 0.0))
    tube_ = cyl((0.32, 1.10, -0.55), 0.12, 0.12, 1.40, 12, 'armor_dark', axis='z', bevel_w=0.015)
    turn(tube_, math.radians(-38), 'X', (0.32, 1.40, 0.0))
    m.add(tube_)
    muzzle = cyl((0.32, 1.10, 0.82), 0.15, 0.15, 0.12, 12, 'dark', axis='z', bevel_w=0.015)
    turn(muzzle, math.radians(-38), 'X', (0.32, 1.40, 0.0))
    m.add(muzzle)
    band = cyl((0.32, 1.10, 0.10), 0.13, 0.13, 0.14, 12, 'team', axis='z', bevel_w=0.0)
    turn(band, math.radians(-38), 'X', (0.32, 1.40, 0.0))
    m.add(band)
    m.add(box((0.32, 1.12, 0.12), (0.05, 0.06, 0.10), 'steel', bevel_w=0.015))
    m.group('')
    return m


def build_scorcher():
    """Scorcher: two fat fuel tanks on the back, banded in team colour, and a short lance
    with a pilot light at the nozzle. Heavier boots and a sealed eye-slit."""
    m = _infantry(MESH_BASE + 1, 'SCORCHER')
    # Two fat tanks standing out behind the pack, so the back reads as a fuel rig, not a Trooper's.
    for side in (1, -1):
        m.add(cyl((0.17 * side, 0.86, -0.62), 0.17, 0.17, 0.92, 12, 'rust', bevel_w=0.03))
        m.add(cyl((0.17 * side, 1.78, -0.62), 0.17, 0.06, 0.14, 12, 'armor_dark', bevel_w=0.0))
        m.add(cyl((0.17 * side, 1.12, -0.62), 0.182, 0.182, 0.12, 12, 'team', bevel_w=0.0))
        m.add(cyl((0.17 * side, 1.48, -0.62), 0.182, 0.182, 0.06, 12, 'team_dark', bevel_w=0.0))
    # Hose from the tanks over the right hip to the lance.
    hose = cyl((0.30, 1.02, -0.50), 0.035, 0.035, 0.68, 6, 'dark', axis='z', bevel_w=0.0)
    m.add(hose)
    # A hot amber shield sealed over the eye-slit, instead of the Trooper's cyan.
    m.add(box((0, B.COWL_SLIT[1], B.COWL_SLIT[2] + 0.012), (0.118, 0.03, 0.014), 'glow_amber', bevel_w=0.0))
    m.group('Gun', (0.30, 1.10, 0.10))
    m.add(box((0.30, 1.08, 0.24), (0.07, 0.08, 0.20), 'armor_dark', bevel_w=0.02))
    m.add(cyl((0.30, 1.10, 0.40), 0.05, 0.065, 0.46, 8, 'gunmetal', axis='z', bevel_w=0.012))
    m.add(cyl((0.30, 1.10, 0.86), 0.075, 0.075, 0.08, 8, 'dark', axis='z', bevel_w=0.012))
    m.add(box((0.30, 1.02, 0.86), (0.025, 0.025, 0.03), 'glow_warm', bevel_w=0.0))
    m.group('')
    return m


def build_marksman():
    """Marksman: a long rifle with a scope and a bipod, a slim pack, a mantle round the
    cowl and an optic over one eye; the barrel is half again his height."""
    m = _infantry(MESH_BASE + 2, 'MARKSMAN')
    # A mantle draped round the cowl's foot and over the shoulders, and an optic over his
    # right eye, standing out of the slit's recess.
    m.add(frustum((0, 1.665, -0.07), (0.25, 0.065, 0.22), top=(0.78, 0.80), mat='armor_dark', bevel_w=0.035))
    m.add(box((0.062, B.COWL_SLIT[1], B.COWL_SLIT[2] + 0.018), (0.034, 0.03, 0.03), 'glow_cyan', bevel_w=0.0))
    m.group('Gun', (0.30, 1.22, 0.10))
    m.add(box((0.30, 1.20, 0.18), (0.055, 0.08, 0.26), 'gunmetal', bevel_w=0.02))
    m.add(cyl((0.30, 1.24, 0.42), 0.03, 0.026, 1.20, 8, 'gunmetal', axis='z', bevel_w=0.0))
    m.add(cyl((0.30, 1.24, 1.60), 0.05, 0.05, 0.14, 8, 'dark', axis='z', bevel_w=0.01))
    # Scope.
    m.add(cyl((0.30, 1.36, 0.08), 0.045, 0.045, 0.36, 8, 'armor_dark', axis='z', bevel_w=0.01))
    m.add(cyl((0.30, 1.36, 0.44), 0.05, 0.05, 0.02, 8, 'glow_cyan', axis='z', bevel_w=0.0))
    # Folded bipod under the barrel.
    m.add(box((0.30, 1.16, 0.70), (0.02, 0.02, 0.16), 'steel', bevel_w=0.0))
    m.group('')
    return m


def build_prospector():
    """Prospector: an armed ore truck -- six wheels under an armoured body, a cab at the
    front with a mining drill under its nose that spins as it cuts (group Cutter), a
    hopper behind whose glass glows with the load (group Load), and a machine-gun
    turret on the cab roof (PROSPECTOR_TURRET, mounted at PROSPECTOR_TURRET_Y)."""
    m = Model(MESH_BASE + 3, 'PROSPECTOR')
    for side in (1, -1):
        for zc in (-0.95, -0.05, 0.85):
            # cyl() grows along +x from its base: centre each wheel on x = +-0.80.
            m.add(cyl((0.80 * side - 0.13, 0.36, zc), 0.36, 0.36, 0.26, 16, 'rubber', axis='x', bevel_w=0.03))
            m.add(cyl((0.93 * side - (0.03 if side < 0 else 0.0), 0.36, zc), 0.17, 0.17, 0.03, 8, 'steel', axis='x', bevel_w=0.0))
        # Mudguards over the wheels.
        m.add(frustum((0.80 * side, 0.80, -0.05), (0.17, 0.06, 1.42), top=(1.15, 0.95), shift=(0.03 * side, 0.0),
                      mat='armor_dark', bevel_w=0.03))
    m.add(frustum((0, 0.60, -0.05), (0.66, 0.18, 1.38), top=(1.0, 1.0), mat='dark', bevel_w=0.04))
    # Cab: an armoured box with a sloped glacis and a slit of glass.
    cab = frustum((0, 1.12, 0.78), (0.70, 0.36, 0.55), top=(0.86, 0.72), shift=(0.0, -0.10), mat='armor', bevel_w=0.10, bevel_seg=3)
    roof = face_plate(cab, 'y', 1)
    if roof:
        inset(cab, roof, 0.08, -0.02, 'armor_lit')
    m.add(cab)
    m.add(frustum((0, 1.27, 1.27), (0.52, 0.07, 0.05), top=(0.9, 1.0), mat='canopy', bevel_w=0.0))
    for side in (1, -1):
        m.add(box((0.665 * side, 1.08, 0.78), (0.03, 0.17, 0.38), 'team', bevel_w=0.012))
        m.add(box((0.48 * side, 0.82, 1.36), (0.09, 0.06, 0.04), 'glow_amber', bevel_w=0.0))
    # The drill under the nose: a toothed cone on its own axis (z), spun by UnitView.
    m.add(box((0, 0.56, 1.40), (0.30, 0.17, 0.12), 'armor_dark', bevel_w=0.03))
    m.group('Cutter', (0.0, 0.56, 1.60))
    m.add(cyl((0, 0.56, 1.52), 0.22, 0.03, 0.55, 10, 'bare', axis='z', bevel_w=0.0))
    for k in range(4):
        a = 2.0 * math.pi * k / 4
        m.add(box((math.cos(a) * 0.15, 0.56 + math.sin(a) * 0.15, 1.66), (0.03, 0.03, 0.14), 'bare', bevel_w=0.0))
    m.group('')
    # The hopper: flared and armoured, ore glass down each side, the heap on top.
    m.add(frustum((0, 1.18, -0.62), (0.74, 0.40, 0.78), top=(1.10, 1.06), mat='armor_dark', bevel_w=0.08, bevel_seg=3))
    for side in (1, -1):
        m.add(box((0.79 * side, 1.18, -0.62), (0.035, 0.14, 0.52), 'ore_glow', bevel_w=0.0))
        m.add(box((0.80 * side, 0.95, -0.62), (0.035, 0.05, 0.70), 'team', bevel_w=0.01))
    m.group('Load', (0.0, 1.58, -0.62))
    m.add(frustum((0, 1.63, -0.62), (0.64, 0.08, 0.68), top=(0.55, 0.6), mat='crystal', bevel_w=0.02))
    m.group('')
    m.add(tube((-0.52, 1.10, 0.20), 0.07, 0.05, 0.62, 8, 'dark', axis='y'))
    m.add(box((0.40, 0.74, -1.47), (0.22, 0.12, 0.05), 'rust', bevel_w=0.02))
    m.add(cyl((0, 1.48, 0.70), 0.30, 0.30, 0.05, 10, 'dark', bevel_w=0.01))
    return m


def build_prospector_turret():
    """The Prospector's roof gun: a small shielded ring mount with a machine gun that
    kicks back (group Barrel) when it fires."""
    m = Model(MESH_BASE + 17, 'PROSPECTOR_TURRET')
    m.add(cyl((0, 0.0, 0), 0.28, 0.24, 0.16, 10, 'armor', bevel_w=0.02))
    m.add(frustum((0, 0.30, 0.20), (0.24, 0.16, 0.04), top=(0.8, 1.0), mat='armor_dark', bevel_w=0.015))
    m.group('Barrel', (0.0, 0.26, 0.10))
    m.add(box((0, 0.26, 0.02), (0.07, 0.07, 0.16), 'gunmetal', bevel_w=0.01))
    m.add(cyl((0, 0.26, 0.16), 0.035, 0.03, 0.70, 8, 'gunmetal', axis='z', bevel_w=0.0))
    m.add(cyl((0, 0.26, 0.82), 0.05, 0.05, 0.08, 8, 'dark', axis='z', bevel_w=0.0))
    m.group('')
    m.add(box((0.16, 0.20, -0.12), (0.06, 0.08, 0.08), 'team', bevel_w=0.01))
    return m


# ---------------------------------------------------------------- tanks
def build_lancer_hull():
    """Lancer hull: long, low and narrow -- a tank destroyer, not a brawler -- with a
    sharp glacis and side skirts in team colour."""
    m = Model(MESH_BASE + 4, 'LANCER_HULL')
    B.track_unit(m, 1.12, 0.34, 6, 1.95, 0.44, 0.56)
    for side in (1, -1):
        m.add(frustum((1.12 * side, 0.96, -0.05), (0.32, 0.14, 1.80), top=(1.2, 0.95), shift=(0.06 * side, 0.0),
                      mat='armor_dark', bevel_w=0.04))
        for zc in (-0.9, 0.0, 0.9):
            m.add(frustum((1.40 * side, 0.92, zc), (0.04, 0.17, 0.40), top=(1.0, 0.9), shift=(0.05 * side, 0.0),
                          mat='team', bevel_w=0.02))
    low = frustum((0, 0.58, 0), (0.86, 0.22, 1.85), top=(1.08, 1.0), mat='dark', bevel_w=0.05)
    m.add(low)
    up = frustum((0, 0.98, -0.15), (0.92, 0.18, 1.55), top=(0.92, 0.88), shift=(0.0, -0.05), mat='armor', bevel_w=0.085, bevel_seg=3)   # rounded like castings (2026-12-09), as the Mauler
    deck = face_plate(up, 'y', 1)
    if deck:
        inset(up, deck, 0.14, -0.03, 'armor_lit')
    m.add(up)
    # The glacis: one long sloped plate, the shape that says "fast".
    gl = frustum((0, 0.86, 1.62), (0.86, 0.22, 0.42), top=(0.75, 0.35), shift=(0.0, -0.18), mat='armor_lit', bevel_w=0.07, bevel_seg=3)
    turn(gl, math.radians(24), 'X', (0, 0.86, 1.62))
    m.add(gl)
    # Engine louvres at the back.
    m.add(frustum((0, 1.20, -1.40), (0.70, 0.08, 0.36), top=(0.95, 0.9), mat='armor_dark', bevel_w=0.03))
    for i in range(4):
        m.add(box((0, 1.29, -1.62 + i * 0.14), (0.56, 0.02, 0.04), 'shadowed', bevel_w=0.0))
    for side in (1, -1):
        m.add(cyl((0.62 * side, 1.00, 1.86), 0.08, 0.08, 0.05, 10, 'glow_dim', axis='z', bevel_w=0.0))
    # After the concept sheet (Art/Source/llm/ConceptArt/lancer_sheet.jpg, 2026-12-15): the driver's
    # hatch and periscope before the turret, a latched stowage bin and a tow cable on the fenders,
    # and one mismatched replacement plate.
    m.add(cyl((-0.36, 1.125, 0.84), 0.15, 0.14, 0.04, 10, 'armor_dark', bevel_w=0.012))
    # All three end under 1.175: the turret's underside sweeps over them at 1.18.
    m.add(box((-0.36, 1.162, 0.72), (0.05, 0.012, 0.012), 'bare', bevel_w=0.0))
    m.add(box((-0.36, 1.145, 1.03), (0.075, 0.03, 0.032), 'dark', bevel_w=0.008))
    m.add(box((-0.36, 1.150, 1.064), (0.055, 0.016, 0.006), 'glass', bevel_w=0.0))
    m.add(box((1.20, 1.155, -1.05), (0.16, 0.055, 0.36), 'armor_dark', bevel_w=0.02))
    for zc in (-1.25, -0.85):
        m.add(box((1.20, 1.16, zc), (0.165, 0.058, 0.018), 'dark', bevel_w=0.0))
    m.add(cyl((-1.20, 1.118, -1.05), 0.022, 0.022, 1.50, 6, 'steel', axis='z', bevel_w=0.0))
    for zc in (-1.09, 0.45):
        m.add(cyl((-1.20, 1.10, zc), 0.055, 0.055, 0.03, 8, 'dark', bevel_w=0.006))
    m.add(box((1.20, 1.105, 0.92), (0.17, 0.012, 0.24), 'steel', bevel_w=0.005))
    for dx in (-0.12, 0.12):
        for dz in (-0.19, 0.19):
            m.add(cyl((1.20 + dx, 1.113, 0.92 + dz), 0.02, 0.02, 0.011, 6, 'dark', bevel_w=0.0))
    return m


def build_lancer_turret():
    """Lancer turret: a flat, sloped disc with a very long gun -- the gun is the unit."""
    m = Model(MESH_BASE + 5, 'LANCER_TURRET')
    shell = frustum((0, 0.20, -0.15), (0.70, 0.20, 0.80), top=(0.62, 0.70), shift=(0.0, -0.08), mat='armor', bevel_w=0.08, bevel_seg=3)
    roof = face_plate(shell, 'y', 1)
    if roof:
        inset(shell, roof, 0.12, -0.025, 'armor_lit')
    m.add(shell)
    m.add(box((0, 0.26, -0.88), (0.48, 0.14, 0.18), 'armor_dark', bevel_w=0.035))
    m.add(box((0, 0.42, -0.86), (0.36, 0.025, 0.12), 'team', bevel_w=0.01))
    m.group('Barrel', (0.0, 0.22, 0.60))
    m.add(box((0, 0.22, 0.70), (0.24, 0.17, 0.14), 'armor_dark', bevel_w=0.04))
    m.add(cyl((0, 0.22, 0.80), 0.10, 0.085, 2.30, 12, 'gunmetal', axis='z', bevel_w=0.015))
    m.add(cyl((0, 0.22, 1.60), 0.13, 0.13, 0.20, 12, 'armor_dark', axis='z', bevel_w=0.02))
    m.add(cyl((0, 0.22, 3.05), 0.13, 0.13, 0.22, 12, 'dark', axis='z', bevel_w=0.02))
    m.group('')
    m.add(cyl((-0.30, 0.37, -0.30), 0.16, 0.14, 0.17, 10, 'armor_dark', bevel_w=0.02))   # seated in the roof (it stood 2 cm over it)
    m.add(box((-0.30, 0.52, -0.18), (0.08, 0.025, 0.02), 'glow_cyan', bevel_w=0.0))
    # After the concept sheet: the gunner's sight box with its lens and spare track links hung on
    # both flanks (sheared with the wall, so they lie on it). No loader's hatch: the roof gun's
    # ring stands where it would be (View/RoofGun.Seat) and hides it.
    m.add(box((0.19, 0.425, 0.04), (0.07, 0.055, 0.08), 'armor_dark', bevel_w=0.015))
    m.add(box((0.19, 0.432, 0.123), (0.048, 0.032, 0.006), 'glow_cyan', bevel_w=0.0))
    for side in (1, -1):
        for zc in (-0.44, -0.26, -0.08):
            m.add(frustum((0.645 * side, 0.20, zc), (0.022, 0.09, 0.075), top=(1.0, 1.0),
                          shift=(-0.12 * side, 0.0), mat='dark', bevel_w=0.012))
    return m


def build_aegis_hull():
    """Aegis hull: tall and boxy on six big wheels -- the opposite of the Lancer's line --
    so the anti-aircraft tank reads at a glance."""
    m = Model(MESH_BASE + 6, 'AEGIS_HULL')
    for side in (1, -1):
        for zc in (-1.15, 0.0, 1.15):
            # cyl() grows along +x from its base: centre each wheel on x = +-1.05.
            m.add(cyl((1.05 * side - 0.17, 0.46, zc), 0.46, 0.46, 0.34, 16, 'rubber', axis='x', bevel_w=0.03))
            m.add(cyl((1.22 * side - (0.04 if side < 0 else 0.0), 0.46, zc), 0.27, 0.27, 0.04, 12, 'steel', axis='x', bevel_w=0.0))
            m.add(cyl((1.25 * side - (0.03 if side < 0 else 0.0), 0.46, zc), 0.10, 0.08, 0.03, 8, 'bare', axis='x', bevel_w=0.0))
        m.add(frustum((1.02 * side, 0.98, 0.0), (0.18, 0.12, 1.70), top=(1.2, 0.95), shift=(0.04 * side, 0.0),
                      mat='armor_dark', bevel_w=0.035))
    body = frustum((0, 0.92, 0.0), (0.82, 0.42, 1.78), top=(0.92, 0.88), mat='armor', bevel_w=0.12, bevel_seg=3)
    deck = face_plate(body, 'y', 1)
    if deck:
        inset(body, deck, 0.14, -0.03, 'armor_lit')
    m.add(body)
    m.add(frustum((0, 1.00, 1.85), (0.70, 0.30, 0.16), top=(0.85, 0.6), shift=(0.0, -0.08), mat='armor_lit', bevel_w=0.045, bevel_seg=3))
    for side in (1, -1):
        m.add(box((0.86 * side, 1.20, -0.4), (0.04, 0.20, 0.80), 'team', bevel_w=0.015))
        m.add(cyl((0.50 * side, 1.00, 1.98), 0.08, 0.08, 0.05, 10, 'glow_dim', axis='z', bevel_w=0.0))
    m.add(box((0.45, 1.40, -1.40), (0.25, 0.08, 0.30), 'rust', bevel_w=0.03))
    # After the concept sheet (Art/Source/llm/ConceptArt/aegis_sheet.jpg, 2026-12-15). Nothing on the
    # deck within the turret's sweep (0.78 m) stands over its foot at 1.30.
    m.add(box((0, 0.61, 1.945), (0.65, 0.055, 0.055), 'steel', bevel_w=0.015))
    for side in (1, -1):
        m.add(box((0.48 * side, 0.61, 1.82), (0.05, 0.045, 0.09), 'steel', bevel_w=0.0))
        # The lamps sit in cups on the nose (they hung 4 cm before it).
        m.add(tube((0.50 * side, 1.00, 1.89), 0.108, 0.082, 0.125, 10, 'steel', axis='z'))
        # The drivers' vision blocks on the deck's front edge.
        m.add(frustum((0.34 * side, 1.375, 1.24), (0.21, 0.065, 0.12), top=(0.9, 0.75), mat='armor_dark', bevel_w=0.015))
        m.add(frustum((0.34 * side, 1.378, 1.358), (0.155, 0.034, 0.008), top=(0.95, 1.0), shift=(0.0, -0.016), mat='canopy', bevel_w=0.0))
        # A crew window in the wall over the fender's front, laid on the wall's batter.
        m.add(frustum((0.784 * side, 1.215, 0.84), (0.022, 0.080, 0.21), top=(1.0, 0.95), shift=(-0.0126 * side, 0.0), mat='armor_dark', bevel_w=0.008))
        m.add(frustum((0.804 * side, 1.220, 0.84), (0.008, 0.046, 0.145), top=(1.0, 0.95), shift=(-0.0072 * side, 0.0), mat='canopy', bevel_w=0.0))
        m.add(box((0.60 * side, 0.80, -1.712), (0.06, 0.032, 0.026), 'glow_dim', bevel_w=0.0))
    # Right fender: a lidded bin and a shovel. Left: jerrycans under a strap.
    m.add(box((1.06, 1.185, -1.12), (0.145, 0.095, 0.32), 'armor_dark', bevel_w=0.015))
    m.add(box((1.06, 1.292, -1.12), (0.157, 0.016, 0.332), 'armor', bevel_w=0.0))
    for zc in (-1.30, -0.94):
        m.add(box((1.212, 1.245, zc), (0.012, 0.032, 0.022), 'bare', bevel_w=0.0))
    m.add(cyl((1.07, 1.122, 0.10), 0.016, 0.016, 0.86, 6, 'rust', axis='z', bevel_w=0.0))
    m.add(box((1.07, 1.116, 1.05), (0.085, 0.012, 0.115), 'bare', bevel_w=0.0))
    for k, mat in enumerate(('rust', 'team_dark', 'rust')):
        zc = 0.66 + 0.175 * k
        m.add(box((-1.06, 1.225, zc), (0.125, 0.135, 0.070), mat, bevel_w=0.018))
        m.add(box((-1.06, 1.372, zc), (0.050, 0.014, 0.016), 'dark', bevel_w=0.0))
    m.add(box((-1.06, 1.245, 0.835), (0.137, 0.016, 0.242), 'dark', bevel_w=0.0))
    # The stern: the spare wheel on its bracket, the engine's louvres in the deck.
    m.add(cyl((-0.18, 0.97, -1.90), 0.37, 0.37, 0.25, 16, 'rubber', axis='z', bevel_w=0.03))
    m.add(cyl((-0.18, 0.97, -1.925), 0.21, 0.21, 0.04, 12, 'steel', axis='z', bevel_w=0.0))
    m.add(cyl((-0.18, 0.97, -1.950), 0.07, 0.07, 0.04, 8, 'bare', axis='z', bevel_w=0.0))
    for k in range(5):
        m.add(box((-0.26, 1.330, -0.94 - 0.105 * k), (0.25, 0.014, 0.030), 'shadowed', bevel_w=0.0))
    return m


def build_aegis_turret():
    """Aegis turret: a squat drum with twin cannons angled up at the sky and a spinning
    radar dish behind (group Head)."""
    m = Model(MESH_BASE + 7, 'AEGIS_TURRET')
    m.add(cyl((0, 0.0, 0), 0.78, 0.66, 0.42, 16, 'armor', bevel_w=0.06))
    m.add(ring_flat((0, 0.42, 0), 0.40, 0.64, 16, 'team', thickness=0.04))
    m.group('Barrels', (0.0, 0.62, 0.30))
    m.add(box((0, 0.62, 0.36), (0.42, 0.20, 0.22), 'armor_dark', bevel_w=0.045, bevel_seg=3))
    for side in (1, -1):
        b = cyl((0.26 * side, 0.62, 0.50), 0.065, 0.055, 1.50, 10, 'gunmetal', axis='z', bevel_w=0.01)
        turn(b, math.radians(-18), 'X', (0.26 * side, 0.62, 0.36))
        m.add(b)
        mz = cyl((0.26 * side, 0.62, 1.90), 0.09, 0.09, 0.14, 10, 'dark', axis='z', bevel_w=0.01)
        turn(mz, math.radians(-18), 'X', (0.26 * side, 0.62, 0.36))
        m.add(mz)
        # After the concept sheet (Art/Source/llm/ConceptArt/aegis_sheet.jpg, 2026-12-15): the bore, the
        # barrel's sleeve and recoil ram. The cradle and the ammunition drums (group Feed, below) do not
        # recoil, and stay out of the turret's own mesh: the roof gun's ring is seated by its box (View/RoofGun.Seat).
        gun = [cyl((0.26 * side, 0.62, 2.036), 0.052, 0.052, 0.010, 10, 'shadowed', axis='z', bevel_w=0.0),
               cyl((0.26 * side, 0.62, 0.55), 0.092, 0.084, 0.42, 10, 'armor_dark', axis='z', bevel_w=0.010),
               cyl((0.26 * side, 0.515, 0.50), 0.030, 0.030, 0.62, 8, 'bare', axis='z', bevel_w=0.0),
               box((0.26 * side, 0.550, 1.08), (0.026, 0.062, 0.030), 'steel', bevel_w=0.0)]
        for part in gun:
            turn(part, math.radians(-18), 'X', (0.26 * side, 0.62, 0.36))
            m.add(part)
    m.group('')
    # The cradle's cheeks and pins, an ammunition drum a side.
    m.group('Feed', (0.0, 0.62, 0.30))
    for side in (1, -1):
        m.add(frustum((0.452 * side, 0.620, 0.32), (0.026, 0.212, 0.17), top=(1.0, 0.6), mat='armor', bevel_w=0.010))
        m.add(cyl((0.470 if side > 0 else -0.505, 0.66, 0.32), 0.055, 0.055, 0.035, 10, 'bare', axis='x', bevel_w=0.0))
        m.add(box((0.50 * side, 0.64, 0.17), (0.050, 0.040, 0.060), 'steel', bevel_w=0.0))
        m.add(cyl((0.625 * side, 0.64, -0.02), 0.145, 0.145, 0.38, 12, 'armor_dark', axis='z', bevel_w=0.020))
        for zc in (0.04, 0.28):
            m.add(tube((0.625 * side, 0.64, zc), 0.155, 0.135, 0.035, 12, 'steel', axis='z'))
    m.group('')
    m.group('Head', (0.0, 0.70, -0.45))
    m.add(cyl((0, 0.40, -0.45), 0.10, 0.07, 0.10, 10, 'armor_dark', bevel_w=0.0))
    m.add(cyl((0, 0.46, -0.45), 0.045, 0.045, 0.22, 8, 'steel', bevel_w=0.0))
    m.add(box((0, 0.70, -0.49), (0.11, 0.030, 0.045), 'steel', bevel_w=0.0))
    for side in (1, -1):
        m.add(box((0.095 * side, 0.775, -0.50), (0.016, 0.085, 0.035), 'steel', bevel_w=0.0))
    # A bowl open to the sky, its feed on a strut (a cone turned its back on what it watched).
    dish = cyl((0, 0.82, -0.49), 0.12, 0.40, 0.13, 16, 'armor_lit', axis='z', bevel_w=0.0)
    bowl = face_plate(dish, 'z', 1)
    if bowl:
        inset(dish, bowl, 0.025, 0.0, 'steel')
        inset(dish, bowl, 0.185, -0.075, 'armor')
    feed = [cyl((0, 0.82, -0.44), 0.016, 0.012, 0.25, 6, 'steel', axis='z', bevel_w=0.0),
            box((0, 0.82, -0.18), (0.034, 0.034, 0.030), 'glow_cyan', bevel_w=0.0)]
    for part in [dish] + feed:
        turn(part, math.radians(-25), 'X', (0, 0.82, -0.45))
        m.add(part)
    m.group('')
    return m


# ---------------------------------------------------------------- workers
def build_hauler():
    """Hauler: a slow, armoured ore carrier -- a long tracked chassis, a small cab at
    the front and a great hopper behind whose glass glows with the load."""
    m = Model(MESH_BASE + 8, 'HAULER')
    B.track_unit(m, 1.08, 0.38, 5, 1.80, 0.48, 0.60)
    m.add(frustum((0, 0.70, 0), (0.92, 0.24, 1.82), top=(1.02, 1.0), mat='dark', bevel_w=0.05))
    # Cab.
    cab = frustum((0, 1.30, 1.25), (0.78, 0.40, 0.50), top=(0.85, 0.70), shift=(0.0, -0.08), mat='armor', bevel_w=0.10, bevel_seg=3)
    m.add(cab)
    m.add(frustum((0, 1.42, 1.62), (0.62, 0.16, 0.06), top=(0.9, 1.0), mat='canopy', bevel_w=0.0))
    m.add(box((0, 1.74, 1.20), (0.60, 0.04, 0.30), 'team', bevel_w=0.015))
    # The hopper: wide, flared, armoured, with ore glass down each side.
    hop = frustum((0, 1.42, -0.55), (0.98, 0.50, 1.15), top=(1.12, 1.06), mat='armor_dark', bevel_w=0.09, bevel_seg=3)
    m.add(hop)
    for side in (1, -1):
        m.add(box((1.02 * side, 1.40, -0.55), (0.03, 0.18, 0.80), 'ore_glow', bevel_w=0.0))
        for zc in (-1.3, -0.55, 0.2):
            m.add(box((1.10 * side, 1.20, zc), (0.05, 0.30, 0.06), 'armor', bevel_w=0.015))
    m.group('Load', (0.0, 1.92, -0.55))
    m.add(frustum((0, 1.96, -0.55), (0.88, 0.10, 1.02), top=(0.55, 0.6), mat='crystal', bevel_w=0.02))
    m.group('')
    m.add(tube((-0.50, 1.70, 0.85), 0.10, 0.07, 0.50, 8, 'dark', axis='y'))
    m.add(box((0.60, 1.10, 1.78), (0.10, 0.10, 0.06), 'glow_amber', bevel_w=0.0))
    m.add(box((-0.60, 1.10, 1.78), (0.10, 0.10, 0.06), 'glow_amber', bevel_w=0.0))
    return m


# ---------------------------------------------------------------- aircraft
def build_kestrel():
    """Kestrel: a gunship -- a blunt fuselage between two ducted rotors on stub wings,
    rocket pods under them, a sensor ball on the chin. Built with its belly at y=0:
    the game flies it."""
    m = Model(MESH_BASE + 9, 'KESTREL')
    body = frustum((0, 0.55, 0.0), (0.46, 0.38, 1.35), top=(0.80, 0.85), shift=(0.0, -0.05), mat='armor', bevel_w=0.12, bevel_seg=3)
    roof = face_plate(body, 'y', 1)
    if roof:
        inset(body, roof, 0.08, -0.02, 'armor_lit')
    m.add(body)
    m.add(frustum((0, 0.72, 1.36), (0.34, 0.24, 0.32), top=(0.70, 0.55), shift=(0.0, -0.08), mat='armor_lit', bevel_w=0.07, bevel_seg=3))
    m.add(frustum((0, 0.95, 0.85), (0.24, 0.12, 0.40), top=(0.7, 0.6), mat='canopy', bevel_w=0.02))
    # After the concept sheet (Art/Source/llm/ConceptArt/kestrel_sheet.jpg, 2026-12-15): the
    # canopy's frame (two bows with its own cross-section, 1 cm proud, and a spine), the two
    # armoured engine housings, tailplanes and a ventral fin, skids, pylons and tubes on the pods.
    for zc in (0.68, 0.99):
        m.add(frustum((0, 0.9605, zc), (0.249, 0.1205, 0.016), top=(0.715, 1.0), mat='armor_dark', bevel_w=0.0))
    m.add(box((0, 1.072, 0.85), (0.014, 0.012, 0.235), 'armor_dark', bevel_w=0.0))
    m.add(box((0, 0.915, -0.30), (0.045, 0.035, 0.42), 'armor_dark', bevel_w=0.012))
    for side in (1, -1):
        nac = frustum((0.19 * side, 0.985, -0.28), (0.13, 0.135, 0.46), top=(0.72, 0.86), shift=(0.0, -0.03),
                      mat='armor', bevel_w=0.035, bevel_seg=2)
        intake = face_plate(nac, 'z', 1)
        if intake:
            inset(nac, intake, 0.016, -0.05, 'shadowed')
        m.add(nac)
        for yc, hw in ((0.94, 0.098), (1.01, 0.088)):
            zf = 0.18 - 0.0944 * (yc - 0.85) / 0.27     # the housing's front wall at this height
            m.add(box((0.19 * side, yc, zf - 0.018), (hw, 0.011, 0.012), 'steel', bevel_w=0.0))
        m.add(tube((0.19 * side, 0.995, -0.87), 0.066, 0.050, 0.18, 10, 'gunmetal', axis='z'))
        m.add(cyl((0.19 * side, 0.995, -0.82), 0.052, 0.052, 0.02, 10, 'shadowed', axis='z', bevel_w=0.0))
        m.add(frustum((0.28 * side, 0.64, -2.26), (0.24, 0.022, 0.15), top=(0.96, 0.85), mat='armor', bevel_w=0.008))
        m.add(box((0.49 * side, 0.64, -2.27), (0.05, 0.030, 0.12), 'team', bevel_w=0.008))
        m.add(cyl((0.50 * side, 0.046, -0.78), 0.028, 0.028, 1.50, 8, 'dark', axis='z', bevel_w=0.0))
        for zc in (-0.48, 0.42):
            m.add(frustum((0.50 * side, 0.135, zc), (0.020, 0.095, 0.034), top=(1.0, 1.3),
                          shift=(-0.10 * side, 0.0), mat='steel', bevel_w=0.0))
        # A mismatched plate on the flank, sheared to lie on the wall, with its bolts.
        m.add(frustum((0.4555 * side, 0.42, -0.86), (0.014, 0.17, 0.22), top=(1.0, 0.95),
                      shift=(-0.041 * side, 0.0), mat='armor_dark', bevel_w=0.008))
        for yc in (0.30, 0.54):
            for zc in (-1.03, -0.69):
                m.add(box(((0.46 - 0.092 * (yc - 0.17) / 0.76 + 0.018) * side, yc, zc), (0.012, 0.014, 0.014), 'bare', bevel_w=0.0))
    m.add(frustum((0, 0.40, -2.32), (0.028, 0.12, 0.15), top=(1.2, 1.15), mat='team', bevel_w=0.008))
    # The chin gun it strafes with, under the sensor.
    m.add(cyl((0, 0.10, 1.28), 0.026, 0.022, 0.46, 8, 'gunmetal', axis='z', bevel_w=0.0))
    # Tail boom and fin.
    m.add(frustum((0, 0.62, -1.80), (0.16, 0.14, 0.70), top=(0.7, 1.0), mat='armor_dark', bevel_w=0.045, bevel_seg=3))
    m.add(frustum((0, 1.00, -2.30), (0.04, 0.34, 0.24), top=(1.0, 0.6), shift=(0.0, -0.12), mat='team', bevel_w=0.01))
    m.add(sphere((0, 0.22, 1.30), 0.16, 10, 6, 'glass'))
    m.add(box((0, 0.22, 1.44), (0.06, 0.04, 0.03), 'glow_amber', bevel_w=0.0))
    for side in (1, -1):
        m.add(box((0.85 * side, 0.62, 0.0), (0.45, 0.07, 0.30), 'armor_dark', bevel_w=0.025))
        m.add(box((0.66 * side, 0.694, 0.0), (0.17, 0.014, 0.22), 'armor', bevel_w=0.008))
        # The rotor's bearing strut, from the wing across the duct under the blades.
        m.add(box((1.45 * side, 0.541, 0.0), (0.555, 0.022, 0.034), 'armor_dark', bevel_w=0.0))
        # Duct ring and the rotor spinning inside it.
        m.add(tube((1.45 * side, 0.45, 0.0), 0.62, 0.54, 0.34, 16, 'armor', axis='y'))
        m.add(ring_flat((1.45 * side, 0.79, 0.0), 0.54, 0.64, 16, 'team', thickness=0.02))
        m.group('RotorR' if side > 0 else 'RotorL', (1.45 * side, 0.62, 0.0))
        m.add(cyl((1.45 * side, 0.56, 0.0), 0.10, 0.10, 0.12, 8, 'dark', bevel_w=0.0))
        for k in range(3):
            blade = box((1.45 * side, 0.62, 0.0), (0.50, 0.012, 0.06), 'steel', bevel_w=0.0)
            turn(blade, 2.0 * math.pi * k / 3, 'Y', (1.45 * side, 0.62, 0.0))
            m.add(blade)
        m.group('')
        # Rocket pod under the wing root.
        m.add(cyl((0.82 * side, 0.30, -0.35), 0.15, 0.15, 0.80, 12, 'armor_dark', axis='z', bevel_w=0.02))
        m.add(cyl((0.82 * side, 0.30, 0.45), 0.13, 0.13, 0.02, 12, 'gunmetal', axis='z', bevel_w=0.0))
        m.add(box((0.82 * side, 0.50, 0.02), (0.030, 0.075, 0.26), 'armor_dark', bevel_w=0.010))   # it hung 10 cm under the wing on nothing
        for zc in (-0.22, 0.24):
            m.add(cyl((0.82 * side, 0.30, zc), 0.160, 0.160, 0.04, 12, 'armor', axis='z', bevel_w=0.0))
        for k in range(7):
            a = 2.0 * math.pi * k / 6
            rr = 0.0 if k == 6 else 0.080
            m.add(cyl((0.82 * side + math.cos(a) * rr, 0.30 + math.sin(a) * rr, 0.462), 0.029, 0.029, 0.016, 6,
                      'shadowed', axis='z', bevel_w=0.0))
    return m


def build_swift():
    """Swift: an interceptor -- a needle nose, a broad delta wing, twin canted fins and
    one hot engine. Belly at y=0: the game flies it."""
    m = Model(MESH_BASE + 10, 'SWIFT')
    m.add(frustum((0, 0.42, 0.10), (0.32, 0.26, 1.40), top=(0.65, 0.95), mat='armor', bevel_w=0.08, bevel_seg=3))
    m.add(cyl((0, 0.45, 1.45), 0.26, 0.02, 0.95, 16, 'armor_lit', axis='z', bevel_w=0.0))
    m.add(frustum((0, 0.70, 0.55), (0.18, 0.10, 0.45), top=(0.6, 0.7), mat='canopy', bevel_w=0.02))
    # The delta: a thin slab tapered to the tips.
    for side in (1, -1):
        w = frustum((0.95 * side, 0.36, -0.45), (0.80, 0.04, 0.85), top=(1.0, 1.0), mat='armor_dark', bevel_w=0.015)
        for v in w.verts:
            t = abs(v.co.x) / 1.75
            v.co.z = v.co.z * (1.0 - 0.75 * t) - 0.55 * t + 0.2 * (1 - t)
        S._EXPECT.pop(id(w), None)   # reshaped on purpose: no longer the box it was built as
        m.add(w)
        # After the concept sheet (Art/Source/llm/ConceptArt/swift_sheet.jpg, 2026-12-15): the tip in the
        # wing's colour is a sleeve over the delta's end, warped with it, 6 mm proud all round.
        tip = frustum((1.56 * side, 0.36, -0.45), (0.197, 0.046, 0.872), mat='team', bevel_w=0.012)
        for v in tip.verts:
            t = abs(v.co.x) / 1.75
            v.co.z = v.co.z * (1.0 - 0.75 * t) - 0.55 * t + 0.2 * (1 - t)
        S._EXPECT.pop(id(tip), None)
        m.add(tip)
        # Flap and aileron along the trailing edge, let into the wing's thickness.
        for xc, hw, zc in ((0.69, 0.33, -1.050), (1.19, 0.14, -0.985)):
            flap = box((xc * side, 0.358, zc), (hw, 0.024, 0.085), 'armor', bevel_w=0.006)
            turn(flap, math.radians(-7.3 * side), 'Y', (xc * side, 0.358, zc))
            m.add(flap)
        # The tailplane, swept.
        stab = frustum((0.50 * side, 0.45, -1.36), (0.30, 0.020, 0.17), mat='armor_dark', bevel_w=0.006)
        for v in stab.verts:
            t = (abs(v.co.x) - 0.20) / 0.60
            v.co.z = -1.36 + (v.co.z + 1.36) * (1.0 - 0.45 * t) - 0.14 * t
        S._EXPECT.pop(id(stab), None)
        m.add(stab)
        # The flank's intake, square and dark inside, running back into the wing's root.
        duct = frustum((0.345 * side, 0.42, 0.56), (0.115, 0.140, 0.44), top=(0.86, 0.94), shift=(-0.03 * side, -0.02),
                       mat='armor', bevel_w=0.022, bevel_seg=2)
        mouth = face_plate(duct, 'z', 1)
        if mouth:
            inset(duct, mouth, 0.018, -0.10, 'shadowed')
        m.add(duct)
        # The cannon in the wing's root, faired into the leading edge (it hung under the wing).
        m.add(cyl((0.60 * side, 0.36, -0.12), 0.062, 0.052, 0.44, 10, 'armor_dark', axis='z', bevel_w=0.012))
        m.add(cyl((0.60 * side, 0.36, 0.30), 0.030, 0.026, 0.40, 8, 'gunmetal', axis='z', bevel_w=0.0))
        # A missile on its rail.
        m.add(box((1.05 * side, 0.290, -0.42), (0.016, 0.045, 0.22), 'steel', bevel_w=0.0))
        m.add(cyl((1.05 * side, 0.222, -0.80), 0.036, 0.036, 0.70, 8, 'armor_lit', axis='z', bevel_w=0.0))
        m.add(cyl((1.05 * side, 0.222, -0.10), 0.036, 0.006, 0.12, 8, 'dark', axis='z', bevel_w=0.0))
        m.add(box((1.05 * side, 0.222, -0.73), (0.095, 0.006, 0.055), 'steel', bevel_w=0.0))
        m.add(box((1.05 * side, 0.222, -0.73), (0.006, 0.080, 0.050), 'steel', bevel_w=0.0))
        fin = frustum((0.30 * side, 0.82, -1.10), (0.04, 0.34, 0.32), top=(1.0, 0.55), shift=(0.0, -0.14), mat='team_dark', bevel_w=0.01)
        turn(fin, math.radians(-18 * side), 'Z', (0.30 * side, 0.50, -1.10))
        m.add(fin)
        rudder = box((0.30 * side, 0.80, -1.395), (0.047, 0.23, 0.045), 'armor_dark', bevel_w=0.008)
        turn(rudder, math.radians(-18 * side), 'Z', (0.30 * side, 0.50, -1.10))
        m.add(rudder)
    # The canopy's frame: two bows on its own cross-section, a centimetre proud, and a spine.
    for zc in (0.46, 0.72):
        m.add(frustum((0, 0.700, zc), (0.188, 0.110, 0.013), top=(0.62, 1.0), mat='armor_dark', bevel_w=0.0))
    m.add(box((0, 0.803, 0.55), (0.012, 0.010, 0.28), 'armor_dark', bevel_w=0.0))
    m.add(frustum((0, 0.705, -0.42), (0.085, 0.050, 0.62), top=(0.6, 0.94), mat='armor_dark', bevel_w=0.015))
    m.add(frustum((0, 0.130, -0.45), (0.045, 0.060, 0.50), top=(1.2, 1.1), mat='armor_dark', bevel_w=0.010))
    m.add(cyl((0, 0.45, 2.12), 0.0965, 0.014, 0.27, 12, 'gunmetal', axis='z', bevel_w=0.0))
    m.add(box((-0.78, 0.404, -0.46), (0.17, 0.007, 0.13), 'armor', bevel_w=0.0))
    # The nozzle: ten petals round the dark throat, closing a little toward the tail.
    for k in range(10):
        petal = frustum((0, 0.635, -1.50), (0.063, 0.014, 0.17), mat='gunmetal', bevel_w=0.0)
        turn(petal, math.radians(-7), 'X', (0, 0.635, -1.33))
        turn(petal, 2.0 * math.pi * k / 10, 'Z', (0, 0.42, -1.50))
        m.add(petal)
    m.add(cyl((0, 0.42, -1.55), 0.20, 0.20, 0.30, 10, 'dark', axis='z', bevel_w=0.0))
    m.add(cyl((0, 0.42, -1.58), 0.17, 0.17, 0.04, 10, 'glow_amber', axis='z', bevel_w=0.0))
    return m


# ---------------------------------------------------------------- the Mech-Hunter
def build_mechhunter_hull():
    """Mech-Hunter hull: a light, quick chassis on four big wheels with thin plating -- it
    is not meant to take a hit -- and the order's flag on a pole at the back (group Banner,
    pivot at the crossbar, as the Mech's standard: UnitView hangs cloth there)."""
    m = Model(MESH_BASE + 18, 'MECHHUNTER_HULL')
    for side in (1, -1):
        for zc in (-0.92, 0.92):
            m.add(cyl((0.86 * side - 0.15, 0.42, zc), 0.42, 0.42, 0.30, 16, 'rubber', axis='x', bevel_w=0.03))
            m.add(cyl((1.01 * side - (0.03 if side < 0 else 0.0), 0.42, zc), 0.25, 0.25, 0.03, 12, 'steel', axis='x', bevel_w=0.0))
            m.add(cyl((1.03 * side - (0.03 if side < 0 else 0.0), 0.42, zc), 0.09, 0.07, 0.03, 8, 'bare', axis='x', bevel_w=0.0))
            # After the concept sheet (Art/Source/llm/ConceptArt/mechhunter_sheet.jpg, 2026-12-15): the
            # wheel's arm off the chassis and the coil spring between it and the rail.
            m.add(frustum((0.62 * side, 0.475, zc), (0.14, 0.030, 0.055), mat='steel', bevel_w=0.0))
            m.add(cyl((0.640 * side, 0.49, zc), 0.030, 0.030, 0.20, 8, 'bare', bevel_w=0.0))
            for k in range(4):
                m.add(cyl((0.640 * side, 0.510 + 0.038 * k, zc), 0.058, 0.058, 0.020, 8, 'gunmetal', bevel_w=0.0))
        # Open frame rails between the wheels: you can see through it.
        m.add(box((0.62 * side, 0.70, 0.0), (0.05, 0.05, 1.20), 'steel', bevel_w=0.0))
        m.add(box((0.66 * side, 0.88, 0.05), (0.03, 0.10, 0.70), 'team', bevel_w=0.01))
    m.add(frustum((0, 0.62, 0.0), (0.56, 0.14, 1.25), top=(0.95, 0.92), mat='armor_dark', bevel_w=0.03))
    m.add(frustum((0, 0.80, 1.05), (0.50, 0.08, 0.32), top=(0.85, 0.6), shift=(0.0, -0.12), mat='armor_lit', bevel_w=0.02))
    m.add(box((0, 0.84, -0.80), (0.40, 0.10, 0.36), 'dark', bevel_w=0.02))
    for side in (1, -1):
        m.add(cyl((0.36 * side, 0.75, 1.25), 0.085, 0.085, 0.11, 10, 'steel', axis='z', bevel_w=0.010))
        m.add(cyl((0.36 * side, 0.75, 1.355), 0.064, 0.064, 0.012, 10, 'glow_amber', axis='z', bevel_w=0.0))
        # The open frame: a hoop before the crew, a stay down each side, all under the lance's
        # sweep (the shield's foot passes at 1.08).
        m.add(cyl((0.47 * side, 0.74, 0.70), 0.022, 0.022, 0.29, 8, 'steel', bevel_w=0.0))
        # Two seats with low backs before the mount.
        m.add(box((0.21 * side, 0.800, 0.60), (0.145, 0.045, 0.085), 'rust', bevel_w=0.015))
        m.add(box((0.21 * side, 0.900, 0.495), (0.145, 0.100, 0.026), 'rust', bevel_w=0.015))
        m.add(cyl((0.30 * side, 0.56, 1.20), 0.022, 0.022, 0.22, 8, 'steel', axis='z', bevel_w=0.0))
    m.add(cyl((-0.50, 1.020, 0.70), 0.024, 0.024, 1.00, 8, 'steel', axis='x', bevel_w=0.0))
    m.add(cyl((-0.56, 0.560, 1.42), 0.030, 0.030, 1.12, 8, 'steel', axis='x', bevel_w=0.0))
    wheel = tube((-0.21, 0.880, 0.78), 0.085, 0.066, 0.018, 10, 'dark')
    turn(wheel, math.radians(-50), 'X', (-0.21, 0.880, 0.78))
    m.add(wheel)
    # The lance's power cells strapped on the stern deck, their cables run to the mount.
    for k in range(3):
        xc = -0.20 + 0.22 * k
        m.add(box((xc, 0.975, -0.80), (0.092, 0.055, 0.24), 'gunmetal', bevel_w=0.014))
        m.add(box((xc, 0.980, -1.046), (0.046, 0.016, 0.008), 'glow_cyan', bevel_w=0.0))
        for part in B._lead([(xc, 0.985, -0.565), (xc * 0.9, 0.975, -0.485), (xc * 0.8, 0.865, -0.400)], 0.017, 'dark'):
            m.add(part)
    for zc in (-0.68, -0.92):
        m.add(box((0.02, 0.985, zc), (0.325, 0.055, 0.022), 'rust', bevel_w=0.0))
    m.add(cyl((0, 0.76, 0.0), 0.44, 0.44, 0.12, 16, 'dark', bevel_w=0.01))
    # The flag: a pole off the back corner, the standard hanging from its crossbar.
    bx, bz = -0.46, -1.10
    m.add(cyl((bx, 0.84, bz), 0.035, 0.03, 2.30, 8, 'steel', bevel_w=0.0))
    m.add(box((bx, 3.17, bz), (0.05, 0.05, 0.05), 'glow_amber', bevel_w=0.0))
    m.group('Banner', (bx, 3.00, bz))
    m.add(box((bx, 3.00, bz), (0.34, 0.025, 0.025), 'dark', bevel_w=0.0))
    m.add(box((bx, 2.42, bz - 0.01), (0.30, 0.56, 0.018), 'team', bevel_w=0.008))
    m.add(box((bx, 1.84, bz - 0.01), (0.30, 0.04, 0.02), 'dark', bevel_w=0.0))
    em = box((bx, 2.50, bz - 0.035), (0.11, 0.11, 0.012), 'glow_warm', bevel_w=0.0)
    B.rot(em, math.radians(45), 'Z', (bx, 2.50, bz - 0.035))
    m.add(em)
    m.group('')
    return m


def build_mechhunter_turret():
    """Mech-Hunter turret: an open mount behind a shield plate, carrying a lance far longer
    than the vehicle needs -- a coil gun for punching through a Mech's armour -- its coils
    lit (group Barrel kicks back)."""
    m = Model(MESH_BASE + 19, 'MECHHUNTER_TURRET')
    m.add(cyl((0, 0.0, 0), 0.40, 0.34, 0.18, 16, 'armor', bevel_w=0.035))
    m.add(frustum((0, 0.42, 0.34), (0.42, 0.26, 0.04), top=(0.85, 1.0), mat='armor_dark', bevel_w=0.015))
    m.add(box((0.30, 0.34, -0.24), (0.12, 0.14, 0.18), 'team', bevel_w=0.028, bevel_seg=3))
    # After the concept sheet (Art/Source/llm/ConceptArt/mechhunter_sheet.jpg, 2026-12-15): the shield's
    # raked wings and rivets, its sighting notch, the cradle's cheeks; on the lance a sleeve of copper
    # windings about each lit coil, a truss under the barrel, the breech's counterweight.
    for side in (1, -1):
        wing = frustum((0.500 * side, 0.415, 0.315), (0.130, 0.235, 0.026), top=(0.80, 1.0), mat='armor_dark', bevel_w=0.010)
        turn(wing, math.radians(32 * side), 'Y', (0.39 * side, 0.415, 0.335))
        m.add(wing)
        for yc, xc in ((0.21, 0.375), (0.36, 0.360), (0.51, 0.345), (0.63, 0.330), (0.21, 0.190), (0.63, 0.190)):
            m.add(cyl((xc * side, yc, 0.378), 0.017, 0.017, 0.014, 6, 'bare', axis='z', bevel_w=0.0))
        m.add(frustum((0.195 * side, 0.300, -0.02), (0.024, 0.150, 0.14), top=(1.0, 0.55), mat='steel', bevel_w=0.008))
        m.add(cyl((0.214 if side > 0 else -0.244, 0.39, -0.02), 0.045, 0.045, 0.030, 10, 'bare', axis='x', bevel_w=0.0))
    m.add(box((0, 0.640, 0.340), (0.055, 0.036, 0.046), 'shadowed', bevel_w=0.0))
    m.group('Barrel', (0.0, 0.40, 0.10))
    m.add(box((0, 0.40, -0.10), (0.16, 0.14, 0.34), 'dark', bevel_w=0.03, bevel_seg=3))
    m.add(box((0, 0.545, -0.14), (0.055, 0.018, 0.20), 'glow_cyan', bevel_w=0.0))   # it lay inside the breech, unseen
    m.add(box((0, 0.40, -0.52), (0.130, 0.110, 0.095), 'gunmetal', bevel_w=0.020))
    m.add(cyl((0, 0.40, 0.24), 0.08, 0.07, 2.70, 12, 'gunmetal', axis='z', bevel_w=0.0))
    for zc in (0.70, 1.30, 1.90):
        m.add(tube((0, 0.40, zc + 0.030), 0.138, 0.070, 0.040, 12, 'glow_cyan', axis='z'))
        for dz in (-0.050, 0.095, 0.150, 0.205):
            m.add(tube((0, 0.40, zc - 0.018 + dz), 0.122, 0.070, 0.042, 12, 'gilt', axis='z'))
    m.add(cyl((0, 0.40, 2.90), 0.12, 0.12, 0.18, 12, 'dark', axis='z', bevel_w=0.01))
    m.add(cyl((0, 0.40, 3.076), 0.060, 0.060, 0.008, 12, 'shadowed', axis='z', bevel_w=0.0))
    m.add(cyl((0, 0.245, 0.42), 0.014, 0.014, 1.72, 6, 'steel', axis='z', bevel_w=0.0))
    for k in range(8):
        strut = box((0, 0.290, 0.53 + 0.205 * k), (0.009, 0.118, 0.009), 'steel', bevel_w=0.0)
        turn(strut, math.radians(60 if k % 2 else -60), 'X', (0, 0.290, 0.53 + 0.205 * k))
        m.add(strut)
    m.group('')
    return m


# ---------------------------------------------------------------- structures
def build_armory():
    """Armory: a forge hall with a pitched roof, a tall chimney with a glowing throat,
    and racks of barrels and plates outside -- where weapons and armour are made."""
    m = Model(MESH_BASE + 11, 'ARMORY')
    m.add(box((0, 0.15, 0), (3.40, 0.15, 3.10), 'dark', bevel_w=0.05))
    hall = frustum((0, 1.30, 0.2), (2.40, 1.05, 2.10), top=(0.96, 0.96), mat='armor', bevel_w=0.20, bevel_seg=3)
    for ax in ('x',):
        B.panel(hall, ax, 1, 0.18, -0.04, 'armor_dark')
        B.panel(hall, ax, -1, 0.18, -0.04, 'armor_dark')
    m.add(hall)
    roof = frustum((0, 2.62, 0.2), (2.55, 0.30, 2.25), top=(0.15, 1.0), mat='armor_dark', bevel_w=0.09, bevel_seg=3)
    m.add(roof)
    # The ridge stripe stops short of the gables (run to them, its ends lay in their planes).
    m.add(box((0, 2.92, 0.2), (0.12, 0.05, 2.18), 'team', bevel_w=0.015))
    # Great door, lit from inside.
    m.add(box((0, 1.05, 2.33), (1.10, 0.95, 0.06), 'shadowed', bevel_w=0.02))
    # The light under it stands proud of the door (flush with it, the two faces z-fought).
    m.add(box((0, 0.35, 2.41), (1.00, 0.15, 0.03), 'glow_warm', bevel_w=0.0))
    # After the concept sheet (Art/Source/llm/ConceptArt/armory_sheet.jpg, 2026-12-15): two strapped
    # leaves in a heavy frame, a lamp behind the wing's glass on each post and on the jib over the door.
    m.add(box((0, 2.11, 2.33), (1.42, 0.115, 0.13), 'steel', bevel_w=0.03))
    for side in (1, -1):
        m.add(box((1.22 * side, 1.14, 2.35), (0.12, 0.88, 0.11), 'armor_dark', bevel_w=0.03))
        m.add(box((0.515 * side, 1.23, 2.400), (0.485, 0.68, 0.022), 'armor_dark', bevel_w=0.015))
        for yc in (0.78, 1.64):
            m.add(box((0.60 * side, yc, 2.428), (0.37, 0.045, 0.012), 'steel', bevel_w=0.0))
            m.add(cyl((0.98 * side, yc - 0.07, 2.432), 0.030, 0.030, 0.14, 8, 'bare', bevel_w=0.0))
        m.add(box((0.11 * side, 1.20, 2.434), (0.016, 0.130, 0.016), 'bare', bevel_w=0.0))
        m.add(box((1.22 * side, 1.66, 2.505), (0.055, 0.085, 0.050), 'lamp_glass', bevel_w=0.0))
        m.add(frustum((1.22 * side, 1.770, 2.505), (0.080, 0.030, 0.075), top=(0.4, 0.4), mat='dark', bevel_w=0.0))
        m.add(box((1.22 * side, 1.565, 2.505), (0.065, 0.014, 0.060), 'dark', bevel_w=0.0))
    m.add(box((0, 2.56, 2.72), (0.055, 0.060, 0.34), 'steel', bevel_w=0.012))
    m.add(cyl((0, 2.17, 2.98), 0.014, 0.014, 0.34, 6, 'dark', bevel_w=0.0))
    m.add(frustum((0, 2.160, 2.98), (0.095, 0.035, 0.095), top=(0.4, 0.4), mat='dark', bevel_w=0.0))
    m.add(box((0, 2.030, 2.98), (0.066, 0.100, 0.066), 'lamp_glass', bevel_w=0.0))
    m.add(box((0, 1.920, 2.98), (0.078, 0.014, 0.078), 'dark', bevel_w=0.0))
    # Battered buttresses on three corners (the chimney stands on the fourth).
    for sx, sz in ((1, 1), (-1, 1), (1, -1)):
        m.add(frustum((2.34 * sx, 1.12, 0.2 + 2.02 * sz), (0.24, 0.87, 0.24), top=(0.55, 0.62), shift=(-0.09 * sx, -0.09 * sz),
                      mat='armor', bevel_w=0.04))
    # The roof's plates: three courses a side, laid on the slope in four widths, a few replaced.
    slope = math.atan2(0.60, 2.55 - 2.55 * 0.15)
    odd = {(1, 0, 2): 'steel', (1, 2, 0): 'rust', (-1, 1, 1): 'steel', (-1, 0, 3): 'rust', (1, 1, 3): 'armor'}
    for side in (1, -1):
        for c in range(3):
            s0 = 0.47 + 0.655 * c
            for w in range(4):
                at = (side * (2.55 - s0 * math.cos(slope)), 2.32 + s0 * math.sin(slope), 0.2 - 1.575 + 1.05 * w)
                plate = box((at[0] + side * 0.010 * math.sin(slope), at[1] + 0.010 * math.cos(slope), at[2]), (0.318, 0.018, 0.510),
                            odd.get((side, c, w), 'armor_dark'), bevel_w=0.0)
                turn(plate, -side * slope, 'Z', at)
                m.add(plate)
    # The ridge's ventilator under a lid in the wing's colour.
    m.add(box((0, 2.985, 0.2), (0.20, 0.095, 1.05), 'shadowed', bevel_w=0.0))
    for k in range(5):
        m.add(box((0, 2.985, 0.2 - 0.92 + 0.46 * k), (0.215, 0.090, 0.035), 'steel', bevel_w=0.0))
    m.add(frustum((0, 3.125, 0.2), (0.36, 0.055, 1.18), top=(0.30, 0.97), mat='team', bevel_w=0.015))
    # Chimney.
    m.add(cyl((-1.70, 0.30, -1.70), 0.62, 0.48, 4.20, 16, 'armor_dark', bevel_w=0.08, bevel_seg=3))
    m.add(cyl((-1.70, 4.50, -1.70), 0.52, 0.52, 0.20, 10, 'dark', bevel_w=0.03))
    m.add(cyl((-1.70, 4.62, -1.70), 0.36, 0.36, 0.06, 10, 'glow_amber', caps=True, bevel_w=0.0))
    m.add(ring_flat((-1.70, 2.80, -1.70), 0.56, 0.68, 16, 'team', thickness=0.10))
    # Two iron bands and the wing's colour between them.
    m.add(tube((-1.70, 3.46, -1.70), 0.535, 0.490, 0.52, 16, 'team'))
    for yc, r in ((3.34, 0.565), (3.98, 0.545)):
        m.add(tube((-1.70, yc, -1.70), r, 0.480, 0.12, 16, 'steel'))
    # Weapon racks: barrels under an awning outside the east wall, armour plates on the west.
    for k in range(4):
        zc = -1.2 + k * 0.55
        m.add(cyl((2.75, 0.29, zc), 0.085, 0.070, 1.31, 10, 'gunmetal', bevel_w=0.0))
        m.add(cyl((2.75, 1.50, zc), 0.110, 0.110, 0.17, 10, 'dark', bevel_w=0.012))
        m.add(cyl((2.75, 0.27, zc), 0.125, 0.125, 0.26, 10, 'steel', bevel_w=0.012))
    for yc in (0.72, 1.36):
        m.add(box((2.635, yc, -0.38), (0.040, 0.045, 1.14), 'armor_dark', bevel_w=0.010))
    for zc in (-1.50, 0.74):
        m.add(box((2.635, 0.80, zc), (0.045, 0.52, 0.045), 'armor_dark', bevel_w=0.0))
        m.add(box((3.08, 1.055, zc), (0.035, 0.775, 0.035), 'steel', bevel_w=0.0))
    awning = box((2.76, 1.935, -0.38), (0.44, 0.022, 1.28), 'rust', bevel_w=0.0)
    turn(awning, math.radians(-17), 'Z', (2.76, 1.935, -0.38))
    m.add(awning)
    for zc in (-1.50, -0.38, 0.74):
        rib = box((2.76, 1.972, zc), (0.44, 0.020, 0.032), 'armor_dark', bevel_w=0.0)
        turn(rib, math.radians(-17), 'Z', (2.76, 1.935, zc))
        m.add(rib)
    for yc in (0.62, 1.12):
        m.add(box((-2.690, yc, -0.05), (0.040, 0.040, 1.33), 'steel', bevel_w=0.0))
    for zc in (-1.34, 1.24):
        m.add(box((-2.690, 0.78, zc), (0.045, 0.50, 0.045), 'armor_dark', bevel_w=0.0))
    for k in range(3):
        zc = -0.9 + k * 0.85
        m.add(box((-2.78, 0.75, zc), (0.06, 0.55, 0.35), 'armor_lit' if k != 1 else 'armor', bevel_w=0.03))
        m.add(box((-2.845, 0.80, zc), (0.022, 0.34, 0.22), 'armor_dark' if k == 1 else 'armor', bevel_w=0.015))
        for yc in (0.34, 1.20):
            for dz in (-0.26, 0.26):
                m.add(cyl((-2.856, yc, zc + dz), 0.024, 0.024, 0.030, 6, 'bare', axis='x', bevel_w=0.0))
    # Before the door: crates, the quench tank, the anvil on its block.
    m.add(box((1.60, 0.55, 2.74), (0.45, 0.40, 0.31), 'rust', bevel_w=0.03))
    m.add(box((1.52, 1.075, 2.72), (0.27, 0.135, 0.21), 'armor_dark', bevel_w=0.02))
    tank = box((-1.78, 0.53, 2.76), (0.42, 0.25, 0.26), 'steel', bevel_w=0.02)
    lip = face_plate(tank, 'y', 1)
    if lip:
        inset(tank, lip, 0.050, -0.060, 'glass')
    m.add(tank)
    m.add(cyl((2.62, 0.28, 2.74), 0.185, 0.175, 0.32, 8, 'rust', bevel_w=0.012))
    m.add(frustum((2.62, 0.670, 2.74), (0.095, 0.080, 0.080), top=(1.15, 0.9), mat='gunmetal', bevel_w=0.0))
    m.add(box((2.62, 0.785, 2.74), (0.185, 0.045, 0.085), 'gunmetal', bevel_w=0.010))
    m.add(cyl((2.79, 0.790, 2.74), 0.042, 0.008, 0.17, 8, 'gunmetal', axis='x', bevel_w=0.0))
    return m


def _arc_rib(x0, x1, y, z, r_out, r_in, a0, a1, seg, mat):
    """A rib bent over a vault whose axis runs along x through (y, z): a curved bar between two
    radii, from a0 to a1 degrees (0 faces +z, 90 is the ridge)."""
    bm = S.new_bm()
    rings = []
    for k in range(seg + 1):
        a = math.radians(a0 + (a1 - a0) * k / seg)
        c, s = math.cos(a), math.sin(a)
        rings.append([bm.verts.new((x, y + s * r, z + c * r)) for x, r in ((x0, r_in), (x1, r_in), (x1, r_out), (x0, r_out))])
    for p, q in zip(rings, rings[1:]):
        for i in range(4):
            j = (i + 1) % 4
            bm.faces.new((p[i], p[j], q[j], q[i]))
    bm.faces.new(rings[0])
    bm.faces.new(rings[-1][::-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.normal_update()
    S.set_mat(bm, bm.faces[:], mat)
    return bm


def build_airfield():
    """Airfield: two landing pads ringed in team colour, a control tower with a glass cab
    and a beacon, and a curved hangar -- where aircraft are made and take off."""
    m = Model(MESH_BASE + 12, 'AIRFIELD')
    m.add(box((0, 0.12, 0), (4.60, 0.12, 4.20), 'dark', bevel_w=0.05))
    for x in (-2.20, 2.20):
        m.add(cyl((x, 0.24, 1.70), 1.70, 1.70, 0.10, 24, 'armor_dark', bevel_w=0.02))
        m.add(cyl((x, 0.22, 1.70), 1.86, 1.74, 0.085, 24, 'armor', bevel_w=0.0))
        m.add(ring_flat((x, 0.34, 1.70), 1.30, 1.55, 24, 'team', thickness=0.02))
        for k in range(4):
            a = 2.0 * math.pi * k / 4 + math.pi / 4
            m.add(box((x + math.cos(a) * 1.62, 0.36, 1.70 + math.sin(a) * 1.62), (0.06, 0.03, 0.06), 'glow_cyan', bevel_w=0.0))
        m.add(box((x, 0.35, 1.70), (0.60, 0.012, 0.08), 'armor_lit', bevel_w=0.0))
        m.add(box((x, 0.35, 1.70), (0.08, 0.012, 0.60), 'armor_lit', bevel_w=0.0))
    # Hangar: a long half-barrel at the back.
    hang = cyl((0, 1.10, -2.30), 1.55, 1.55, 6.60, 20, 'armor', axis='x', bevel_w=0.04)
    xform(hang, Matrix.Translation(Vector((-3.30, -0.25, 0.0))))
    for v in hang.verts:
        if v.co.y < 0.24:
            v.co.y = 0.24
    m.add(hang)
    m.add(box((0, 1.00, -0.80), (2.70, 0.80, 0.05), 'shadowed', bevel_w=0.02))
    # After the concept sheet (Art/Source/llm/ConceptArt/airfield_sheet.jpg, 2026-12-15): ribs that lie
    # on the vault (three straight bars hung up to 0.9 m off it), folded doors under their track with
    # the hall's light between them, ventilators on the ridge.
    for x in (-3.0, -1.5, 0.0, 1.5, 3.0):
        m.add(_arc_rib(x - 0.09, x + 0.09, 0.85, -2.30, 1.625, 1.50, 46.0, 201.0, 14, 'team'))
    m.add(box((0, 1.93, -0.96), (2.86, 0.085, 0.16), 'armor_dark', bevel_w=0.02))
    m.add(box((0, 1.79, -0.66), (2.86, 0.050, 0.26), 'steel', bevel_w=0.015))
    m.add(box((0, 1.665, -0.725), (1.10, 0.030, 0.022), 'glow_warm', bevel_w=0.0))
    for side in (1, -1):
        m.add(box((2.82 * side, 1.00, -0.84), (0.10, 0.80, 0.17), 'steel', bevel_w=0.02))
        for k in range(3):
            xc = (2.50 - 0.432 * k) * side
            leaf = box((xc, 0.995, -0.575), (0.255, 0.745, 0.020), 'armor' if k == 1 else 'armor_dark', bevel_w=0.008)
            turn(leaf, math.radians(33 if k % 2 else -33), 'Y', (xc, 0.995, -0.575))
            m.add(leaf)
        m.add(cyl((0.78 * side, 2.34, -2.30), 0.13, 0.13, 0.20, 10, 'steel', bevel_w=0.0))
        m.add(cyl((0.78 * side, 2.52, -2.30), 0.21, 0.08, 0.09, 10, 'dark', bevel_w=0.0))
    # Control tower.
    m.add(cyl((3.70, 0.24, -2.60), 0.55, 0.42, 3.80, 16, 'armor_dark', bevel_w=0.06, bevel_seg=2))
    # An eight-sided cab of glass, lit at night (it was one white glowing drum), on a railed gallery.
    tx, tz = 3.70, -2.60
    m.add(cyl((tx, 3.58, tz), 0.45, 0.92, 0.25, 8, 'armor_dark', bevel_w=0.0))
    m.add(cyl((tx, 3.82, tz), 1.02, 1.02, 0.07, 8, 'steel', bevel_w=0.015))
    m.add(cyl((tx, 3.88, tz), 0.78, 0.78, 0.22, 8, 'armor', bevel_w=0.0))
    m.add(cyl((tx, 4.08, tz), 0.74, 0.88, 0.72, 8, 'canopy', bevel_w=0.0))
    for k in range(8):
        post = frustum((0, 4.44, 0.755), (0.030, 0.365, 0.026), shift=(0.0, 0.143), mat='armor_dark', bevel_w=0.0)
        rail = box((0, 4.06, 0.975), (0.015, 0.200, 0.015), 'steel', bevel_w=0.0)
        for part in (post, rail):
            S._EXPECT.pop(id(part), None)
            B.orient_radial(part, 2.0 * math.pi * k / 8)
            xform(part, Matrix.Translation(Vector((tx, 0.0, tz))))
            m.add(part)
    for yc in (4.06, 4.245):
        m.add(tube((tx, yc, tz), 0.992, 0.960, 0.028, 8, 'steel'))
    m.add(cyl((tx, 4.78, tz), 1.02, 0.60, 0.25, 8, 'armor', bevel_w=0.03))
    # The ladder up its front, with the shaft's batter.
    for side in (1, -1):
        m.add(frustum((tx + 0.14 * side, 2.04, tz + 0.600), (0.016, 1.80, 0.016), shift=(0.0, -0.118), mat='steel', bevel_w=0.0))
    for k in range(11):
        yc = 0.46 + 0.31 * k
        m.add(box((tx, yc, tz + 0.600 - 0.118 * (yc - 0.24) / 3.60), (0.14, 0.011, 0.011), 'steel', bevel_w=0.0))
    # The wind vane on the mast.
    m.add(box((tx, 5.46, tz), (0.26, 0.012, 0.012), 'steel', bevel_w=0.0))
    m.add(box((tx - 0.22, 5.46, tz), (0.08, 0.075, 0.007), 'team', bevel_w=0.0))
    # Round the pads: fuel drums and their pump, rocket crates, a tow tractor, the windsock.
    for xc, yc, zc, mat in ((-3.72, 0.23, -0.98, 'steel'), (-4.10, 0.23, -1.02, 'rust'), (-3.92, 0.23, -1.36, 'steel'), (-4.28, 0.23, -1.40, 'team_dark')):
        m.add(cyl((xc, yc, zc), 0.175, 0.175, 0.50, 12, mat, bevel_w=0.015))
        m.add(tube((xc, yc + 0.23, zc), 0.186, 0.165, 0.030, 12, 'dark'))
        m.add(cyl((xc, yc + 0.49, zc), 0.145, 0.145, 0.014, 12, 'dark', bevel_w=0.0))
    m.add(box((-4.02, 0.28, -0.38), (0.22, 0.050, 0.18), 'armor_dark', bevel_w=0.0))
    m.add(box((-4.02, 0.70, -0.38), (0.155, 0.38, 0.120), 'armor', bevel_w=0.025))
    m.add(box((-4.02, 0.90, -0.256), (0.105, 0.090, 0.010), 'glow_dim', bevel_w=0.0))
    for part in B._lead([(-3.865, 0.86, -0.38), (-3.74, 0.62, -0.36), (-3.70, 0.36, -0.30), (-3.60, 0.265, -0.16), (-3.40, 0.265, -0.10)], 0.026, 'dark'):
        m.add(part)
    m.add(box((4.10, 0.41, -0.98), (0.24, 0.180, 0.44), 'rust', bevel_w=0.015))
    m.add(box((4.06, 0.725, -1.02), (0.20, 0.140, 0.38), 'rust', bevel_w=0.015))
    for xc, yc, zc in ((4.10, 0.41, -0.98), (4.06, 0.725, -1.02)):
        for dz in (-0.26, 0.26):
            m.add(box((xc, yc, zc + dz * (1.0 if yc < 0.6 else 0.85)), (0.252 if yc < 0.6 else 0.212, 0.190 if yc < 0.6 else 0.149, 0.026), 'dark', bevel_w=0.0))
    m.add(frustum((0.0, 0.475, 0.02), (0.185, 0.095, 0.36), top=(0.92, 0.92), mat='armor', bevel_w=0.025))
    m.add(box((0.0, 0.600, 0.16), (0.150, 0.045, 0.17), 'armor_dark', bevel_w=0.020))
    m.add(box((0.0, 0.640, -0.26), (0.130, 0.100, 0.024), 'rust', bevel_w=0.010))
    for side in (1, -1):
        for zc in (-0.22, 0.25):
            m.add(cyl((0.20 * side - 0.040, 0.355, zc), 0.120, 0.120, 0.08, 10, 'rubber', axis='x', bevel_w=0.015))
        m.add(cyl((0.11 * side, 0.490, 0.364), 0.032, 0.032, 0.014, 8, 'glow_dim', axis='z', bevel_w=0.0))
    m.add(cyl((4.28, 0.23, 3.86), 0.030, 0.022, 1.76, 8, 'steel', bevel_w=0.0))
    m.add(cyl((3.66, 1.83, 3.86), 0.070, 0.135, 0.60, 10, 'linen', axis='x', bevel_w=0.0))
    m.add(tube((3.97, 1.83, 3.86), 0.129, 0.085, 0.12, 10, 'team', axis='x'))
    m.add(cyl((3.70, 5.03, -2.60), 0.04, 0.04, 0.80, 6, 'steel', bevel_w=0.0))
    m.add(box((3.70, 5.88, -2.60), (0.08, 0.08, 0.08), 'glow_amber', bevel_w=0.0))
    return m


def build_biolab():
    """Biolab: a low domed hall ringed by tall glass vats, each lit a sickly green with
    something curled inside -- the only structure that looks grown, not built."""
    m = Model(MESH_BASE + 13, 'BIOLAB')
    m.add(cyl((0, 0, 0), 4.10, 4.00, 0.30, 24, 'dark', bevel_w=0.07, bevel_seg=3))
    m.add(cyl((0, 0.30, 0), 2.70, 2.55, 1.40, 24, 'armor', bevel_w=0.12, bevel_seg=3))
    dome = sphere((0, 1.70, 0), 2.45, 24, 12, 'armor_dark')
    for v in dome.verts:
        if v.co.y < 1.70:
            v.co.y = 1.70
        else:
            v.co.y = 1.70 + (v.co.y - 1.70) * 0.62
    m.add(dome)
    m.add(ring_flat((0, 1.70, 0), 2.40, 2.75, 24, 'team', thickness=0.10))
    m.add(cyl((0, 3.18, 0), 0.55, 0.40, 0.40, 10, 'steel', bevel_w=0.03))
    m.add(cyl((0, 3.58, 0), 0.30, 0.30, 0.10, 10, 'glow_bio', bevel_w=0.0))
    for k in range(6):
        a = B.face_angle(k * 2, 12)
        x, z = math.cos(a) * 3.35, math.sin(a) * 3.35
        m.add(cyl((x, 0.30, z), 0.62, 0.62, 0.22, 16, 'armor_dark', bevel_w=0.03))
        m.add(cyl((x, 0.52, z), 0.52, 0.52, 2.10, 16, 'glow_bio', caps=False, bevel_w=0.0))
        m.add(sphere((x, 1.45, z), 0.30, 8, 6, 'dark'))
        m.add(cyl((x, 2.62, z), 0.62, 0.50, 0.24, 16, 'armor', bevel_w=0.03))
        pipe = cyl((x * 0.82, 2.70, z * 0.82), 0.07, 0.07, 1.0, 6, 'steel', axis='x', bevel_w=0.0)
        turn(pipe, -a, 'Y', (x * 0.82, 2.70, z * 0.82))
        m.add(pipe)
    m.add(box((0, 0.95, 2.62), (0.95, 0.65, 0.12), 'shadowed', bevel_w=0.03))
    return m


# ---------------------------------------------------------------- the field hospital
# Where the mended lie, model space: (x, z, feet dx, feet dz, the pallet's top y). A row of four
# pallets in the open before the tent, heads to the walkway and feet away from it: under canvas a
# lying man is hidden from the camera on three sides of four. The game reads them from
# models.json (`beds`); move a pallet and these move with it.
HOSPITAL_BED_X = (-2.15, -1.28, -0.41, 0.46)
HOSPITAL_BED_Z = 1.55
HOSPITAL_BED_TOP = 0.09
HOSPITAL_BEDS = [(x, HOSPITAL_BED_Z, 0.0, 1.0, HOSPITAL_BED_TOP) for x in HOSPITAL_BED_X]


def _face(bm, verts, out):
    """A face whose normal is made to agree with `out` (an open shell gives recalc nothing to go by)."""
    f = bm.faces.new(verts)
    f.normal_update()
    if f.normal.dot(Vector(out)) < 0.0:
        f.normal_flip()
    return f


def _cloth(rows, mat='canvas', off=(0.0, -0.035, 0.0), rims=(True, True, True, True), shade=None):
    """A thin slab of cloth: `rows` is a grid of game-space points (its seen face), the other face
    stands `off` from it. `rims` closes the edge along the first row, the last row, the first
    column, the last column: an edge that meets a neighbour's is left open, since two closed rims
    there lie face on face and the occlusion bake reads each from inside the other. `shade(i, j)`
    gives the seen face its own occlusion (export_fbx keeps `sf_ao`): the bake blackens cloth
    wherever a pole lies on it, and a broad facet has only its corners to carry that."""
    bm = S.new_bm()
    S._EXPECT.pop(id(bm), None)   # no bounds of its own: a freed part's record under the same id is not its
    own = bm.verts.layers.float.new('sf_ao') if shade else None   # before any vertex: a new layer moves them
    o = Vector(off)
    a = [[bm.verts.new(Vector(p)) for p in row] for row in rows]
    b = [[bm.verts.new(Vector(p) + o) for p in row] for row in rows]
    nr, nc = len(rows), len(rows[0])
    if shade:
        for i in range(nr):
            for j in range(nc):
                a[i][j][own] = shade(i, j)
                b[i][j][own] = 0.45
    mid = Vector()
    for row in rows:
        for p in row:
            mid += Vector(p)
    mid = mid / (nr * nc) + o * 0.5
    for i in range(nr - 1):
        for j in range(nc - 1):
            _face(bm, (a[i][j], a[i][j + 1], a[i + 1][j + 1], a[i + 1][j]), -o)
            _face(bm, (b[i][j], b[i][j + 1], b[i + 1][j + 1], b[i + 1][j]), o)

    def rim(p, q, r, s):
        c = (p.co + q.co + r.co + s.co) * 0.25
        _face(bm, (p, q, r, s), c - mid)

    for j in range(nc - 1):
        if rims[0]:
            rim(a[0][j], a[0][j + 1], b[0][j + 1], b[0][j])
        if rims[1]:
            rim(a[-1][j], a[-1][j + 1], b[-1][j + 1], b[-1][j])
    for i in range(nr - 1):
        if rims[2]:
            rim(a[i][0], a[i + 1][0], b[i + 1][0], b[i][0])
        if rims[3]:
            rim(a[i][-1], a[i + 1][-1], b[i + 1][-1], b[i][-1])
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.normal_update()
    S.set_mat(bm, bm.faces[:], mat)
    return bm


def _shell(profile, x0, x1, mat='canvas', cap0=False, cap1=False):
    """An open strip of walls: the (z, y) polyline `profile` drawn from x0 to x1, an end closed
    where asked (a gable). The profile must be convex and run round a point above the ground."""
    bm = S.new_bm()
    S._EXPECT.pop(id(bm), None)
    a = [bm.verts.new((x0, y, z)) for z, y in profile]
    b = [bm.verts.new((x1, y, z)) for z, y in profile]
    inside = Vector(((x0 + x1) * 0.5, sum(y for _, y in profile) / len(profile) * 0.5,
                     sum(z for z, _ in profile) / len(profile)))
    for i in range(len(profile) - 1):
        c = (a[i].co + a[i + 1].co + b[i + 1].co + b[i].co) * 0.25
        _face(bm, (a[i], a[i + 1], b[i + 1], b[i]), c - inside)
    if cap0:
        _face(bm, a, (-1.0, 0.0, 0.0))
    if cap1:
        _face(bm, b, (1.0, 0.0, 0.0))
    bm.normal_update()
    S.set_mat(bm, bm.faces[:], mat)
    return bm


def _put(bm, yaw, at):
    """Turn a part built at the origin about +Y and set it down at `at` (a prop standing askew)."""
    turn(bm, yaw, 'Y')
    xform(bm, Matrix.Translation(Vector(at)))
    return bm


def build_field_hospital():
    """Field Hospital: the guild surgeons' ward tent -- undyed canvas on wooden poles, plainly not
    one of the Host's iron buildings. A ridge tent with sagging bays, an awning over its door with
    a blank board above it (the guild has no mark in the lore: none is drawn), a lamp on the
    awning's post, a stretcher on trestles by the wall, a row of four pallets on the ground before
    it where the mended lie (HOSPITAL_BEDS), the guild's hand-cart, a water butt, and the wing
    that paid for it on one small pennant. Canvas is buff, not white: white is the celebrants'."""
    from build_mechs import strut
    m = Model(MESH_BASE + 21, 'FIELD_HOSPITAL')
    m.meta['beds'] = [[round(c, 3) for c in bed] for bed in HOSPITAL_BEDS]

    LX = 2.60                      # half the tent's length (the ridge runs along x)
    ZF, ZB = -0.60, -3.20          # front and back walls
    ZC, HALF = (ZF + ZB) * 0.5, (ZF - ZB) * 0.5
    HW, HR = 1.55, 2.75            # eave and ridge
    RISE = (HR - HW) / HALF
    LIP = 0.14                     # the roof past the walls
    GLIP = 0.16                    # and past the gables: it hides the gap the sag needs over them
    xs = (-LX, -LX / 3.0, LX / 3.0, LX)

    # ---- walls and gables, a hand under the roof cloth so its sag never meets them.
    DROP = 0.17
    outline = [(ZF, 0.0), (ZF, HW - DROP), (ZC, HR - DROP), (ZB, HW - DROP), (ZB, 0.0)]
    for k in range(3):
        m.add(_shell(outline, xs[k], xs[k + 1], 'canvas', cap0=(k == 0), cap1=(k == 2)))

    # ---- the roof: two slopes of three bays, each bay sagging between its poles.
    def roof_rows(side, x0, x1, lift=0.0, sag=True):
        """Ridge, mid-slope and eave rows of one bay; side +1 is the front slope."""
        xm = (x0 + x1) * 0.5
        rows = []
        for t, dip, mid_dip in ((0.0, 0.0, 0.0), (0.5, 0.03, 0.08), (1.0 + LIP / HALF, 0.0, 0.09)):
            z = ZC + side * HALF * t
            y = HR - (HR - HW) * t - dip + lift
            rows.append([(x0, y, z), (xm, y - (mid_dip if sag else 0.0), z), (x1, y, z)])
        return rows

    def roof_shade(i, j):
        """A little dark under the ridge pole and down each bay's hollow."""
        return (0.84, 1.0, 1.0)[i] * (0.90 if j == 1 and i > 0 else 1.0)

    for side in (1, -1):
        for k in range(3):
            x0 = xs[k] - (GLIP if k == 0 else 0.0)
            x1 = xs[k + 1] + (GLIP if k == 2 else 0.0)
            m.add(_cloth(roof_rows(side, x0, x1), 'canvas', rims=(False, True, k == 0, k == 2), shade=roof_shade))
        # Straps over the pole lines, a finger off the cloth.
        for x in xs[1:3]:
            rows = roof_rows(side, x - 0.045, x + 0.045, lift=0.035, sag=False)
            m.add(_cloth([[r[0], r[2]] for r in rows], 'rust', off=(0.0, -0.025, 0.0)))
    # The ridge pole, out past both gables. Square-edged: a chamfer here lies in the straps' faces.
    m.add(box((0, HR + 0.03, ZC), (LX + 0.24, 0.045, 0.05), 'rust', bevel_w=0.0))

    # ---- poles: the gable uprights (the west one carries the pennant), the wall poles.
    # Slimmer than the ridge pole they pass through, or their faces lie in its faces.
    m.add(box((LX + 0.05, (HR + 0.30) * 0.5, ZC), (0.04, (HR + 0.30) * 0.5, 0.035), 'rust', bevel_w=0.0))
    MAST = 3.86
    m.add(box((-LX - 0.05, MAST * 0.5, ZC), (0.04, MAST * 0.5, 0.035), 'rust', bevel_w=0.0))
    m.add(box((-LX - 0.05, MAST + 0.03, ZC), (0.055, 0.03, 0.065), 'steel', bevel_w=0.0))
    # The pennant flies out cornerwise from the mast, so no side of the four sees it edge on.
    px, fly = -LX - 0.10, math.radians(40)
    tx, tz = px - 0.88 * math.cos(fly), ZC + 0.88 * math.sin(fly)
    m.add(_cloth([[(px, 3.80, ZC), (tx, 3.53, tz)], [(px, 3.36, ZC), (tx, 3.47, tz)]],
                 'team', off=(0.03 * math.sin(fly), 0.0, 0.03 * math.cos(fly))))
    for z, out in ((ZF, 1), (ZB, -1)):
        for x in (-LX + 0.07, xs[1], xs[2], LX - 0.07):
            m.add(box((x, (HW - 0.17) * 0.5, z + 0.03 * out), (0.035, (HW - 0.17) * 0.5, 0.035), 'rust', bevel_w=0.0))

    # ---- guy lines: thick as a wrist, or they flicker at the camera's distance. None in front.
    for x in xs[1:3]:
        m.add(strut((x, HW - 0.16, ZB - LIP), (x, 0.03, ZB - 0.62), 0.025, 0.025, 'rust', bevel_w=0.0))
        m.add(box((x, 0.07, ZB - 0.64), (0.035, 0.07, 0.035), 'dark', bevel_w=0.0))
    for s in (1, -1):
        m.add(strut((s * (LX + 0.10), 2.25, ZC), (s * 3.62, 0.03, ZC), 0.025, 0.025, 'rust', bevel_w=0.0))
        m.add(box((s * 3.64, 0.07, ZC), (0.035, 0.07, 0.035), 'dark', bevel_w=0.0))

    # ---- the door in the front wall: dark inside, its flaps rolled and tied back.
    XD = 1.775
    m.add(box((XD, 0.68, ZF + 0.012), (0.42, 0.68, 0.02), 'dark', bevel_w=0.0))
    for s in (1, -1):
        m.add(cyl((XD + 0.50 * s, 0.0, ZF + 0.075), 0.085, 0.085, 1.36, 6, 'canvas', bevel_w=0.0))
        m.add(box((XD + 0.50 * s, 0.78, ZF + 0.075), (0.10, 0.03, 0.10), 'rust', bevel_w=0.0))

    # ---- the awning over it: cloth from the roof to a beam on two posts.
    AX0, AX1, AZ = XD - 0.725, XD + 0.725, 0.95
    za = ZF - 0.45
    ya = HR - (HR - HW) * ((za - ZC) / HALF) + 0.07
    YE = 1.80
    rows = []
    for t in (0.0, 0.5, 1.0):
        z = za + (AZ - za) * t
        y = ya + (YE - ya) * t - (0.035 if t == 0.5 else 0.0)
        dip = 0.04 * t
        rows.append([(AX0, y, z), (XD, y - dip, z), (AX1, y, z)])
    m.add(_cloth(rows, 'canvas'))
    PZ = AZ - 0.02
    m.add(box((XD, YE - 0.115, PZ), (0.66, 0.03, 0.02), 'rust', bevel_w=0.0))
    # The east post carries the board, the west one is the lamp post. Both stand inside the cloth's edge.
    m.add(box((AX1 - 0.065, 1.17, PZ), (0.035, 1.17, 0.035), 'rust', bevel_w=0.0))
    LAMP = 2.72
    m.add(box((AX0 + 0.075, LAMP * 0.5, PZ), (0.045, LAMP * 0.5, 0.045), 'rust', bevel_w=0.0))
    # The blank board over the door: a panel between two rails. Whatever mark the guild has goes here.
    for y in (1.90, 2.30):
        m.add(box((XD, y, PZ), (0.63, 0.025, 0.02), 'rust', bevel_w=0.0))
    m.add(box((XD, 2.10, PZ), (0.50, 0.175, 0.012), 'canvas', bevel_w=0.0))
    # The lamp: hung from an arm over the end of the pallet row. Small: the game lights the night itself.
    lx = AX0 - 0.36
    m.add(box((lx + 0.22, LAMP - 0.10, PZ), (0.29, 0.025, 0.025), 'rust', bevel_w=0.0))
    m.add(box((lx, LAMP - 0.19, PZ), (0.012, 0.07, 0.012), 'steel', bevel_w=0.0))
    m.add(box((lx, LAMP - 0.28, PZ), (0.095, 0.022, 0.095), 'dark', bevel_w=0.0))
    m.add(box((lx, LAMP - 0.385, PZ), (0.06, 0.095, 0.06), 'glow_dim', bevel_w=0.0))
    m.add(box((lx, LAMP - 0.49, PZ), (0.08, 0.018, 0.08), 'dark', bevel_w=0.0))

    # ---- duckboards: a walk along the front wall, a floor under the awning.
    for k in range(3):
        m.add(box((-0.82, 0.025, ZF + 0.22 + k * 0.31), (1.80, 0.025, 0.145), 'rust', bevel_w=0.0))
    for k in range(4):
        m.add(box((AX0 + 0.19 + k * 0.357, 0.025, 0.17), (0.17, 0.025, 0.72), 'rust', bevel_w=0.0))

    # ---- a stretcher on trestles by the wall.
    SX, SZ = -1.20, ZF + 0.36
    for s in (1, -1):
        m.add(box((SX, 0.53, SZ + 0.23 * s), (1.12, 0.022, 0.022), 'rust', bevel_w=0.0))
        tx = SX + 0.72 * s
        m.add(box((tx, 0.48, SZ), (0.03, 0.025, 0.29), 'rust', bevel_w=0.0))
        for q in (1, -1):
            m.add(box((tx, 0.228, SZ + 0.22 * q), (0.025, 0.228, 0.025), 'rust', bevel_w=0.0))
    # The cloth lies over the rails, a centimetre clear of them (between them the bake read it black).
    m.add(box((SX, 0.575, SZ), (0.86, 0.012, 0.27), 'linen', bevel_w=0.0))
    m.add(box((SX - 0.60, 0.617, SZ), (0.17, 0.03, 0.17), 'armor_dark', bevel_w=0.012))

    # ---- the pallets: straw ticks on the ground with a sheet on each.
    for (x, z, _, _, top) in HOSPITAL_BEDS:
        m.add(box((x, 0.035, z), (0.36, 0.035, 1.03), 'canvas', bevel_w=0.02))
        m.add(box((x, top - 0.012, z - 0.34), (0.31, 0.012, 0.64), 'linen', bevel_w=0.0))
        # A grey Host blanket folded at the foot.
        m.add(box((x, 0.07 + 0.02, z + 0.68), (0.30, 0.02, 0.27), 'armor_dark', bevel_w=0.0))

    # ---- a line of washed linen from the tent's corner to a post, west of the pallets.
    L0, L1 = Vector((-LX - 0.12, HW - 0.13, ZF + 0.10)), Vector((-LX - 0.20, 1.58, 2.30))
    m.add(box((L1.x, 0.81, L1.z + 0.03), (0.035, 0.81, 0.035), 'rust', bevel_w=0.0))
    m.add(strut(L0, L1, 0.02, 0.02, 'rust', bevel_w=0.0))
    for t, wide, drop in ((0.22, 0.34, 0.56), (0.42, 0.24, 0.36), (0.62, 0.40, 0.64), (0.82, 0.28, 0.44)):
        c = L0.lerp(L1, t)
        z0, z1 = c.z - wide * 0.5, c.z + wide * 0.5
        y0, y1 = L0.lerp(L1, t - wide * 0.2).y + 0.03, L0.lerp(L1, t + wide * 0.2).y + 0.03
        # Folded over the line: the cloth is thicker than the rope and holds it inside.
        m.add(_cloth([[(c.x - 0.03, y0, z0), (c.x - 0.03, y1, z1)],
                      [(c.x - 0.03, y0 - drop, z0), (c.x - 0.03, y1 - drop + 0.04, z1)]], 'linen', off=(0.06, 0.0, 0.0)))

    # ---- the guild's hand-cart, set down askew before the awning.
    cart = []
    cart.append(box((0, 0.62, 0), (0.42, 0.04, 0.72), 'rust', bevel_w=0.015))
    for s in (1, -1):
        cart.append(box((0.43 * s, 0.74, 0), (0.025, 0.09, 0.70), 'rust', bevel_w=0.0))
        cart.append(box((0.36 * s, 0.555, 0.69), (0.025, 0.025, 0.88), 'rust', bevel_w=0.0))   # the shafts, under the bed
        wx = 0.53 * s - 0.035
        cart.append(tube((wx, 0.45, -0.05), 0.45, 0.37, 0.07, 10, 'armor_dark', axis='x'))
        cart.append(cyl((wx - 0.02, 0.45, -0.05), 0.08, 0.08, 0.11, 6, 'steel', axis='x', bevel_w=0.0))
        for q in range(2):
            spoke = box((wx + 0.035, 0.45, -0.05), (0.018 - 0.011 * q, 0.375, 0.028), 'rust', bevel_w=0.0)
            turn(spoke, math.radians(45 + 90 * q), 'X', (wx + 0.035, 0.45, -0.05))
            cart.append(spoke)
    cart.append(box((0, 0.74, -0.70), (0.40, 0.09, 0.025), 'rust', bevel_w=0.0))
    cart.append(cyl((-0.50, 0.45, -0.05), 0.03, 0.03, 1.00, 6, 'steel', axis='x', bevel_w=0.0))
    cart.append(box((0, 0.555, 1.58), (0.42, 0.04, 0.03), 'rust', bevel_w=0.0))
    cart.append(box((0, 0.29, 0.60), (0.025, 0.29, 0.025), 'rust', bevel_w=0.0))
    cart.append(box((-0.05, 0.76, -0.22), (0.30, 0.10, 0.34), 'linen', bevel_w=0.02))
    cart.append(box((0.12, 0.76, 0.38), (0.20, 0.10, 0.17), 'armor_dark', bevel_w=0.02))
    for part in cart:
        m.add(_put(part, math.radians(-24), (2.02, 0.0, 2.02)))

    # ---- a water butt at the east gable, crates at the west, a bucket under the awning.
    bx, bz = 3.08, -0.95
    m.add(cyl((bx, 0.0, bz), 0.30, 0.27, 0.76, 8, 'rust', bevel_w=0.02))
    for y in (0.18, 0.54):
        m.add(cyl((bx, y, bz), 0.305, 0.30, 0.05, 8, 'steel', caps=False, bevel_w=0.0))
    m.add(cyl((bx, 0.75, bz), 0.22, 0.22, 0.02, 8, 'dark', bevel_w=0.0))
    m.add(_put(box((0, 0.24, 0), (0.30, 0.24, 0.26), 'rust', bevel_w=0.02), math.radians(12), (-3.10, 0.0, -0.95)))
    m.add(_put(box((0, 0.61, 0), (0.20, 0.13, 0.19), 'armor_dark', bevel_w=0.02), math.radians(-20), (-3.12, 0.0, -0.98)))
    m.add(cyl((AX0 + 0.34, 0.05, 0.52), 0.13, 0.15, 0.27, 8, 'rust', bevel_w=0.0))
    m.add(cyl((AX0 + 0.34, 0.312, 0.52), 0.12, 0.12, 0.02, 8, 'dark', bevel_w=0.0))
    return m


def build_rocketeer():
    """Rocketeer: a rocket launcher on the right shoulder, level and long, a flared
    exhaust cone behind the head and rockets racked on the back -- the tube runs the
    other way from the Thumper's, flat along the line of fire."""
    m = _infantry(MESH_BASE + 14, 'ROCKETEER')
    for side in (1, -1):
        m.add(cyl((0.13 * side, 1.08, -0.52), 0.07, 0.07, 0.52, 8, 'armor_dark', bevel_w=0.01))
        m.add(cyl((0.13 * side, 1.60, -0.52), 0.07, 0.0, 0.16, 8, 'glow_amber', bevel_w=0.0))
    m.group('Gun', (0.36, 1.62, 0.0))
    m.add(cyl((0.38, 1.66, -0.95), 0.13, 0.13, 1.85, 12, 'armor_dark', axis='z', bevel_w=0.015))
    m.add(cyl((0.38, 1.66, -1.15), 0.20, 0.13, 0.24, 12, 'dark', axis='z', bevel_w=0.01))
    m.add(cyl((0.38, 1.66, 0.85), 0.16, 0.16, 0.12, 12, 'gunmetal', axis='z', bevel_w=0.01))
    m.add(cyl((0.38, 1.66, -0.10), 0.145, 0.145, 0.18, 12, 'team', axis='z', bevel_w=0.0))
    m.add(box((0.38, 1.86, 0.20), (0.04, 0.06, 0.12), 'armor_lit', bevel_w=0.01))
    m.add(box((0.38, 1.90, 0.24), (0.03, 0.03, 0.02), 'glow_cyan', bevel_w=0.0))
    m.add(box((0.38, 1.46, 0.10), (0.05, 0.12, 0.06), 'dark', bevel_w=0.01))
    m.group('')
    return m


def build_gunner():
    """Gunner: a belt-fed gun with a heavy jacketed barrel and a bipod, an ammunition box on the back
    and another under the receiver -- the thick barrel and the box are the silhouette."""
    m = _infantry(MESH_BASE + 20, 'GUNNER')
    m.add(box((0, 1.26, -0.50), (0.24, 0.20, 0.12), 'armor_dark', bevel_w=0.02))
    m.add(box((0, 1.26, -0.63), (0.17, 0.12, 0.012), 'team', bevel_w=0.0))
    m.add(box((0.26, 1.20, -0.30), (0.03, 0.03, 0.16), 'dark', bevel_w=0.01))
    m.group('Gun', (0.30, 1.16, 0.10))
    m.add(box((0.30, 1.17, 0.20), (0.075, 0.09, 0.26), 'gunmetal', bevel_w=0.02))
    m.add(box((0.30, 1.03, 0.22), (0.07, 0.07, 0.10), 'armor_dark', bevel_w=0.015))
    m.add(box((0.30, 1.03, 0.22), (0.072, 0.02, 0.06), 'team', bevel_w=0.0))
    m.add(cyl((0.30, 1.19, 0.436), 0.045, 0.045, 0.824, 10, 'gunmetal', axis='z', bevel_w=0.0))   # its foot 4 mm behind the jacket's, inside the receiver: not in one plane
    m.add(cyl((0.30, 1.19, 0.44), 0.07, 0.07, 0.36, 10, 'armor_dark', axis='z', bevel_w=0.01))
    m.add(cyl((0.30, 1.19, 1.24), 0.06, 0.08, 0.12, 10, 'dark', axis='z', bevel_w=0.01))
    # The bipod, folded under the barrel.
    m.add(box((0.26, 1.11, 0.98), (0.012, 0.012, 0.14), 'steel', bevel_w=0.0))
    m.add(box((0.34, 1.11, 0.98), (0.012, 0.012, 0.14), 'steel', bevel_w=0.0))
    m.group('')
    return m


# The Ironclad's leg joints at rest, game space, right leg (the left mirrors x). The knee
# stands forward so the planted foot can reach about a metre fore and aft of the hip:
# hip-to-ankle is 0.84 of thigh + shin. UnitView reads the joints from the groups' pivots.
IRONCLAD_HIP = (0.82, 2.05, 0.0)
IRONCLAD_KNEE = (0.82, 1.20, 0.56)
IRONCLAD_ANKLE = (0.82, 0.34, 0.0)


def _pin(m, c, r, half_w, mat='steel'):
    """A joint drum along x centred on `c`, end caps standing 2 cm proud (never flush)."""
    m.add(cyl((c.x - half_w, c.y, c.z), r, r, half_w * 2.0, 12, mat, axis='x', bevel_w=0.02))
    for s in (-1, 1):
        base = c.x + s * half_w - (0.01 if s > 0 else 0.02)
        m.add(cyl((base, c.y, c.z), r * 0.5, r * 0.5, 0.03, 10, 'bare', axis='x', bevel_w=0.0))


def build_ironclad_legs():
    """Ironclad's lower half: two thick legs on broad feet under a squat pelvis -- a
    walker the size of a small building's door, heavier than any tank. Each leg is
    thigh, shin and foot (groups ThighX, ShinX, FootX, pivots at hip, knee and ankle),
    exported side by side under the root and chained by UnitView, which plants the
    feet and bends the knees by two-bone IK. Rigid plates: nothing bends but the pins,
    and each pin's drum is wider and rounder than the beams meeting on it, so no
    wedge opens at a joint however far it turns."""
    from build_mechs import strut
    m = Model(MESH_BASE + 15, 'IRONCLAD_LEGS')
    m.add(frustum((0, 2.05, 0), (0.85, 0.32, 0.70), top=(1.05, 1.0), mat='armor_dark', bevel_w=0.06))
    for side, tag in ((1, 'R'), (-1, 'L')):
        H = Vector((IRONCLAD_HIP[0] * side, IRONCLAD_HIP[1], IRONCLAD_HIP[2]))
        K = Vector((IRONCLAD_KNEE[0] * side, IRONCLAD_KNEE[1], IRONCLAD_KNEE[2]))
        A = Vector((IRONCLAD_ANKLE[0] * side, IRONCLAD_ANKLE[1], IRONCLAD_ANKLE[2]))
        out = Vector((side, 0.0, 0.0))

        # ---- thigh: hip drum, a heavy beam to the knee, the team stripe outboard.
        m.group('Thigh' + tag, tuple(H))
        _pin(m, H, 0.34, 0.30)
        m.add(strut(H, K, 0.26, 0.30, 'armor', taper=(1.0, 0.8), bevel_w=0.05))
        # Clear of the hip cap (its face is at 0.32 out, the stripe's at 0.33) and starting beyond it.
        m.add(strut(H.lerp(K, 0.25) + out * 0.285, H.lerp(K, 0.66) + out * 0.285, 0.045, 0.13, 'team', bevel_w=0.015))

        # ---- shin: knee drum, a slimmer beam back to the ankle, a plate down its front.
        m.group('Shin' + tag, tuple(K))
        _pin(m, K, 0.25, 0.31)
        m.add(strut(K, A, 0.21, 0.24, 'armor_dark', taper=(1.0, 0.75), bevel_w=0.04))
        b = (A - K).normalized()
        front = Vector((0.0, b.z, -b.y))   # across the shin in its own plane, facing forward
        if front.z < 0:
            front = -front
        m.add(strut(K.lerp(A, 0.18) + front * 0.24, K.lerp(A, 0.66) + front * 0.21, 0.16, 0.05, 'armor', taper=(0.85, 1.0), bevel_w=0.02))

        # ---- foot: ankle drum on a broad sole, three toes.
        m.group('Foot' + tag, tuple(A))
        _pin(m, A, 0.21, 0.25)
        m.add(frustum((A.x, 0.16, 0.10), (0.38, 0.16, 0.62), top=(0.75, 0.70), shift=(0.0, 0.08), mat='armor_dark', bevel_w=0.04))
        # Toes 1.5 cm off the sole's plane (flush bottoms showed on a lifted foot).
        for t in (-1, 0, 1):
            m.add(box((A.x + 0.24 * t, 0.115, 0.70), (0.08, 0.10, 0.14), 'dark', bevel_w=0.02))
        m.group('')
    return m


def build_ironclad_torso():
    """Ironclad's upper half (it turns on the pelvis): an armoured cab with a slit
    visor, a heavy cannon on each shoulder for the ground and a missile pod on each
    side for the air."""
    m = Model(MESH_BASE + 16, 'IRONCLAD_TORSO')
    cab = frustum((0, 0.55, -0.05), (0.95, 0.55, 0.80), top=(0.85, 0.80), shift=(0.0, -0.06), mat='armor', bevel_w=0.14, bevel_seg=3)
    roof = face_plate(cab, 'y', 1)
    if roof:
        inset(cab, roof, 0.12, -0.03, 'armor_lit')
    m.add(cab)
    m.add(box((0, 1.13, -0.10), (0.60, 0.04, 0.45), 'team', bevel_w=0.015))
    m.add(frustum((0, 0.50, -0.95), (0.70, 0.40, 0.25), top=(0.9, 1.0), mat='armor_dark', bevel_w=0.09, bevel_seg=3))
    # After the concept sheet (Art/Source/llm/ConceptArt/ironclad_sheet.jpg, 2026-12-15). All that
    # lies on the cab's front is sheared with it: `front(y)` is the wall (the old visor, a plain
    # box, stood 12 cm before it). The riveted bow plate in the wing's colour, the vision slit in
    # its armoured frame, two headlamps.
    def front(y):
        return 0.75 - 0.22 * y / 1.10
    m.add(frustum((0, 0.60, front(0.22) + 0.012), (0.58, 0.38, 0.022), top=(0.92, 1.0), shift=(0.0, -0.152),
                  mat='team', bevel_w=0.012))
    m.add(frustum((0, 0.78, front(0.695) + 0.040), (0.50, 0.085, 0.030), top=(0.97, 1.0), shift=(0.0, -0.034),
                  mat='dark', bevel_w=0.012))
    m.add(frustum((0, 0.785, front(0.75) + 0.074), (0.43, 0.035, 0.008), shift=(0.0, -0.014), mat='glow_cyan', bevel_w=0.0))
    for side in (1, -1):
        for yc in (0.30, 0.45, 0.60, 0.91):
            hw = 0.58 * (1.0 - 0.08 * (yc - 0.22) / 0.76)
            m.add(cyl(((hw - 0.055) * side, yc, front(yc) + 0.026), 0.022, 0.022, 0.020, 6, 'armor_dark', axis='z', bevel_w=0.0))
        m.add(cyl((0.18 * side, 0.30, front(0.30) + 0.026), 0.022, 0.022, 0.020, 6, 'armor_dark', axis='z', bevel_w=0.0))
        m.add(cyl((0.705 * side, 0.26, front(0.26) - 0.030), 0.088, 0.088, 0.085, 10, 'steel', axis='z', bevel_w=0.012))
        m.add(cyl((0.705 * side, 0.26, front(0.26) + 0.050), 0.066, 0.066, 0.012, 10, 'glow_dim', axis='z', bevel_w=0.0))
        # What carries the guns and the pods: a trunnion through the cab's side and a bracket off
        # the roof (both stood 4-10 cm clear of everything).
        m.add(cyl((0.76 if side > 0 else -0.98, 0.85, 0.10), 0.19, 0.19, 0.22, 12, 'steel', axis='x', bevel_w=0.0))
        m.add(box((0.80 * side, 1.15, -0.32), (0.20, 0.10, 0.17), 'steel', bevel_w=0.03))
    # The roof gun's cupola (View/RoofGun.Seat stands the ring on it), the rider's hatch, the stack.
    m.add(cyl((0.34, 1.06, -0.28), 0.43, 0.42, 0.20, 16, 'armor_dark', bevel_w=0.025))
    m.add(box((-0.33, 1.180, -0.12), (0.21, 0.026, 0.25), 'armor_dark', bevel_w=0.012))
    m.add(cyl((-0.50, 1.195, -0.385), 0.024, 0.024, 0.34, 8, 'bare', axis='x', bevel_w=0.0))
    m.add(box((-0.33, 1.222, 0.04), (0.08, 0.018, 0.014), 'bare', bevel_w=0.0))
    m.add(tube((-0.46, 0.84, -1.00), 0.070, 0.050, 0.66, 10, 'gunmetal'))
    m.add(cyl((-0.46, 1.40, -1.00), 0.052, 0.052, 0.02, 10, 'shadowed', bevel_w=0.0))
    m.add(tube((-0.46, 0.96, -1.00), 0.094, 0.066, 0.30, 10, 'dark'))
    for k in range(4):
        m.add(box((0, 0.30 + 0.125 * k, -1.203), (0.40, 0.032, 0.016), 'shadowed', bevel_w=0.0))
    m.group('Barrels', (0.0, 0.85, 0.40))
    for side in (1, -1):
        m.add(box((1.20 * side, 0.85, 0.15), (0.26, 0.26, 0.55), 'armor_dark', bevel_w=0.08, bevel_seg=3))
        m.add(cyl((1.20 * side, 0.85, 0.65), 0.10, 0.09, 1.30, 10, 'gunmetal', axis='z', bevel_w=0.01))
        m.add(cyl((1.20 * side, 0.85, 1.90), 0.15, 0.15, 0.18, 10, 'dark', axis='z', bevel_w=0.02))
        m.add(cyl((1.20 * side, 0.85, 0.66), 0.150, 0.135, 0.44, 10, 'armor_dark', axis='z', bevel_w=0.015))
    m.group('')
    for side in (1, -1):
        pod = box((1.25 * side, 1.45, -0.35), (0.34, 0.30, 0.42), 'armor', bevel_w=0.09, bevel_seg=3)
        m.add(pod)
        for r in range(2):
            for c in range(3):
                at = (1.25 * side + (c - 1) * 0.165, 1.35 + r * 0.20)
                m.add(cyl((at[0], at[1], 0.070), 0.074, 0.074, 0.030, 8, 'gunmetal', axis='z', bevel_w=0.0))
                m.add(cyl((at[0], at[1], 0.085), 0.052, 0.030, 0.034, 8, 'glow_amber', axis='z', bevel_w=0.0))
        m.add(box((1.25 * side, 1.45, 0.070), (0.25, 0.205, 0.012), 'shadowed', bevel_w=0.0))
        m.add(box((1.25 * side, 1.45, -0.772), (0.22, 0.18, 0.012), 'armor_dark', bevel_w=0.0))
    return m


ROSTER_BUILDERS = [
    build_thumper, build_scorcher, build_marksman, build_prospector,
    build_lancer_hull, build_lancer_turret, build_aegis_hull, build_aegis_turret,
    build_hauler, build_kestrel, build_swift,
    build_armory, build_airfield, build_biolab,
    build_rocketeer, build_ironclad_legs, build_ironclad_torso, build_gunner,
    build_prospector_turret, build_mechhunter_hull, build_mechhunter_turret,
    build_field_hospital,
]
ROSTER_CHUNKED = {'ARMORY': 8, 'AIRFIELD': 10, 'BIOLAB': 9, 'FIELD_HOSPITAL': 9}


ORIGINALS_BY_NAME = [B.build_worker, B.build_ore, B.build_trooper, B.build_mauler_hull, B.build_mauler_turret,
                     E.build_skimmer, E.build_sentinel_head,
                     B.build_foundry, B.build_garrison, B.build_workshop, B.build_bunkhouse, E.build_sentinel_base]


def main():
    import export_fbx as X
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    out_dir = argv[0] if argv else os.path.join(os.getcwd(), 'Assets', 'StarForge', 'Art', 'Models')
    only = set(argv[1:])
    os.makedirs(out_dir, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)

    # Asked for by name, the original models this file can rewrite on their own.
    models = [fn() for fn in ROSTER_BUILDERS + (ORIGINALS_BY_NAME if only else [])]
    if only:
        unknown = sorted(only - {m.name for m in models})
        if unknown:      # a mistyped name exported nothing, exited 0 and rewrote models.json
            sys.exit('build_roster: no such model: %s' % ', '.join(unknown))
        models = [m for m in models if m.name in only]
    # An original structure asked for by name keeps its debris chunks (export_fbx's table): without
    # them its entry read "chunks": 0 and the old _CHUNKS.fbx stayed beside the new building.
    chunked = dict(X.CHUNKED)
    chunked.update(ROSTER_CHUNKED)
    meta_path = os.path.join(out_dir, 'models.json')
    meta = json.load(open(meta_path)) if os.path.exists(meta_path) else {}
    for i, model in enumerate(models):
        slots, rad, top = X.prepare(model)
        X.bake_ao(model, rad)
        objs, tris = X.export_groups(model, slots, out_dir)
        chunks = X.export_chunks(model, slots, chunked[model.name], out_dir) if model.name in chunked else []
        for o in objs[1:]:
            o.name = '%s_%s' % (model.name, o.name)
        for o in chunks:
            o.name = '%s_%s' % (model.name, o.name)
        objs[0].location.x = i * 7.0
        meta[model.name] = {'radius': round(rad, 3), 'height': round(top, 3), 'triangles': tris,
                            'materials': X.fbx_slots(slots),
                            'groups': {g: [round(c, 3) for c in p] for g, p in model.groups.items()},
                            'chunks': len(chunks), 'lod1_triangles': 0}
        meta[model.name].update(model.meta)
        print('%-16s tris=%6d radius=%5.2f height=%5.2f groups=%s chunks=%d  %s' % (
            model.name, tris, rad, top, ','.join(sorted(model.groups)) or '-', len(chunks), ','.join(slots)))
    mounts = meta.setdefault('_mounts', {})
    mounts['LANCER_TURRET_Y'] = LANCER_TURRET_Y
    mounts['AEGIS_TURRET_Y'] = AEGIS_TURRET_Y
    mounts['IRONCLAD_TORSO_Y'] = IRONCLAD_TORSO_Y
    mounts['PROSPECTOR_TURRET_Y'] = PROSPECTOR_TURRET_Y
    mounts['MECHHUNTER_TURRET_Y'] = MECHHUNTER_TURRET_Y
    with open(meta_path, 'w') as fh:
        json.dump(meta, fh, indent=2)
    print('exported %d roster models to %s' % (len(models), out_dir))


if __name__ == '__main__':
    main()
