"""preview_mech.py -- look at whole Mechs, put together from the kit as View/MechView does, without the Editor.

    Blender -b --factory-startup --python-exit-code 1 --python Tools/blender/preview_mech.py -- \
        <out.png> SPEC [SPEC ...] [--res 640] [--src DIR] [--zoom Z]

SPEC is LEGS+FRAME+WEAPON:Mount+...[+extra,...]: e.g. BIPED+MEDIUM+AUTOCANNON:ArmR+GATLING:ArmL+MISSILES:ShoulderR+x=Plates1,Mast.
LEGS is BIPED, QUAD, TRACKS or HOVER; FRAME is LIGHT, MEDIUM or HEAVY. One word alone (QUAD, HEAVY, RAILGUN, BAY) is that part by
itself, with every upgrade group of a frame on; `x=` names the upgrade groups a whole Mech wears (none by default, as it drops).
--src builds from another copy of this folder (the committed one, for a before/after). Each SPEC is a row of four views
(preview_model's). Read only: nothing but the PNG is written. About 6 s a row.
"""
import os
import sys

sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
ARGV = sys.argv[sys.argv.index('--') + 1:]


def take(flag, default=None):
    if flag not in ARGV:
        return default
    k = ARGV.index(flag)
    v = ARGV[k + 1]
    del ARGV[k:k + 2]
    return v


SRC = os.path.abspath(take('--src', HERE))
ZOOM = float(take('--zoom', '1'))
sys.path.insert(0, SRC)

import bmesh
from mathutils import Matrix, Vector

import sf_model as S
import build_mechs as M
import importlib.util

spec = importlib.util.spec_from_file_location('preview_model', os.path.join(HERE, 'preview_model.py'))
P = importlib.util.module_from_spec(spec)
spec.loader.exec_module(P)

LEGS = {'BIPED': M.build_legs_biped, 'QUAD': M.build_legs_quad, 'TRACKS': M.build_tracks, 'HOVER': M.build_hover}
FRAMES = ('LIGHT', 'MEDIUM', 'HEAVY')
EXTRAS = ('Plates1', 'Plates2', 'Plates3', 'Uplink', 'Mast', 'Emitters', 'Nanites', 'Reactive')


def put(out, src, at, mirror=False, skip=()):
    for bm, g in zip(src.parts, src.part_groups):
        if g in skip:
            continue
        if mirror:
            S.xform(bm, Matrix.Diagonal(Vector((-1.0, 1.0, 1.0, 1.0))))
            bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
            bm.normal_update()
        S.xform(bm, Matrix.Translation(Vector(at)))
        out.add(bm)


def weapon(name):
    fn = getattr(M, 'build_w_' + name.lower(), None)
    if fn is None:
        raise SystemExit('no weapon ' + name)
    return fn()


def whole(text):
    words = text.split('+')
    if len(words) == 1:
        w = words[0].upper()
        if w in LEGS:
            return LEGS[w]
        if w in FRAMES:
            return lambda: M.build_frame(w)
        if w in ('BAY', 'BAY_GUN'):
            return getattr(M, 'build_mech_' + w.lower())
        return lambda: weapon(w)

    def build():
        legs, frame = LEGS[words[0].upper()](), M.build_frame(words[1].upper())
        waist = M.POINTS[legs.name]['Waist'][1]
        worn = [x for w in words[2:] if w.startswith('x=') for x in w[2:].split(',')]
        out = S.Model(0, 'WHOLE')
        put(out, legs, (0, 0, 0))
        put(out, frame, (0, waist, 0), skip=[e for e in EXTRAS if e not in worn])
        for w in words[2:]:
            if w.startswith('x='):
                continue
            gun, mount = w.split(':')
            at = M.POINTS[frame.name][mount]
            put(out, weapon(gun), (at[0], at[1] + waist, at[2]), mirror=at[0] < -0.01)
        build.keep = (legs, frame)   # their bmeshes' ids stay taken while this one is drawn
        return out
    return build


P.find_builder = whole
sys.argv = sys.argv[:sys.argv.index('--') + 1] + ARGV
if ZOOM != 1.0:
    _build = P.build

    def zoomed(name):
        obj, tris, rad, top = _build(name)
        return obj, tris, rad / ZOOM, top
    P.build = zoomed
P.main()
