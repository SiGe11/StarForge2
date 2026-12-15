"""The tanks' roof machine gun (2026-11-25, the user's "machine gun on tanks should be better
visible"): a pintle gun on a ring mount behind a small shield, a belt box in team colour,
spade grips. One model for all four tanks (Mauler, Lancer, Aegis, Ironclad): the game puts
it on each turret's roof at run time (View/RoofGun.cs), turns the whole of it to the gun's
target and slides `Barrel` back for each round. It is drawn a size up (the animals are too):
at the game's camera a real one is a few pixels.

Own art (MIT), registered in Tools/check_licences.py OWN and THIRD-PARTY.md.

    Blender --background --factory-startup --python-expr "import sys; sys.dont_write_bytecode=True" \
        --python Tools/blender/build_roofgun.py -- <out dir>

writes <out dir>/SF_ROOFGUN.fbx and prints the muzzle's place (RoofGun.Muzzle in C# must agree).
Model space as every unit's: y up, +z forward, metres, pivot (the yaw axis) at the ring's foot.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: F401

from sf_model import Model, box, frustum, cyl

MESH_ID = 90          # outside MESH_BASE + n of build_roster (40..) and build_models
BORE_Y = 0.40         # the barrel's axis over the ring's foot
MUZZLE_Z = 1.02       # the flash hider's mouth, ahead of the yaw axis
RECOIL_PIVOT = (0.0, BORE_Y, 0.0)


def build_roofgun():
    m = Model(MESH_ID, 'ROOFGUN')
    # The ring mount and its post: these turn with the gun but never kick.
    m.add(cyl((0, 0.0, 0), 0.30, 0.27, 0.07, 12, 'armor_dark', bevel_w=0.015))
    m.add(cyl((0, 0.07, 0), 0.05, 0.045, 0.24, 8, 'steel', bevel_w=0.0))
    m.add(box((0, 0.29, -0.02), (0.07, 0.035, 0.07), 'dark', bevel_w=0.01))
    # The shield: a plate leaning back, wider than the gun, with a slot for the barrel.
    m.add(frustum((-0.17, 0.42, 0.30), (0.12, 0.17, 0.018), top=(0.85, 1.0), shift=(0.0, -0.03), mat='armor', bevel_w=0.012))
    m.add(frustum((0.17, 0.42, 0.30), (0.12, 0.17, 0.018), top=(0.85, 1.0), shift=(0.0, -0.03), mat='armor', bevel_w=0.012))
    m.add(box((0, 0.30, 0.30), (0.06, 0.055, 0.018), 'armor', bevel_w=0.01))
    m.add(box((0, 0.56, 0.29), (0.06, 0.03, 0.018), 'armor', bevel_w=0.01))
    # The belt box on the left, in team colour (it is what the eye finds first).
    m.add(box((-0.15, 0.36, -0.06), (0.06, 0.08, 0.11), 'team', bevel_w=0.012))
    m.add(box((-0.15, 0.45, -0.06), (0.065, 0.012, 0.115), 'armor_dark', bevel_w=0.006))

    # What kicks back each round: receiver, barrel jacket, barrel, flash hider, grips.
    m.group('Barrel', RECOIL_PIVOT)
    m.add(box((0, BORE_Y, -0.04), (0.065, 0.075, 0.24), 'gunmetal', bevel_w=0.015))
    m.add(box((0, BORE_Y + 0.085, -0.10), (0.05, 0.012, 0.13), 'gunmetal', bevel_w=0.005))   # feed cover
    m.add(box((-0.08, BORE_Y + 0.01, -0.06), (0.018, 0.03, 0.05), 'steel', bevel_w=0.004))  # belt feed
    m.add(cyl((0, BORE_Y, 0.20), 0.052, 0.052, 0.46, 10, 'gunmetal', axis='z', bevel_w=0.0))    # jacket
    for z in (0.26, 0.38, 0.50, 0.62):
        m.add(cyl((0, BORE_Y, z), 0.058, 0.058, 0.025, 10, 'dark', axis='z', bevel_w=0.0))   # cooling rings
    m.add(cyl((0, BORE_Y, 0.66), 0.028, 0.026, 0.28, 8, 'gunmetal', axis='z', bevel_w=0.0))      # barrel
    m.add(cyl((0, BORE_Y, MUZZLE_Z - 0.08), 0.042, 0.046, 0.08, 8, 'dark', axis='z', bevel_w=0.0))  # flash hider
    for x in (-0.05, 0.05):
        m.add(cyl((x, BORE_Y - 0.01, -0.36), 0.018, 0.018, 0.10, 6, 'dark', axis='z', bevel_w=0.0))  # spade grips
    m.group('')
    return m


def main():
    import export_fbx as X
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    if not argv:
        raise SystemExit('usage: ... -- <out dir>')
    out_dir = argv[0]
    os.makedirs(out_dir, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    model = build_roofgun()
    slots, rad, top = X.prepare(model)
    X.bake_ao(model, rad)
    objs, tris = X.export_groups(model, slots, out_dir)
    for o in objs[1:]:
        o.name = '%s_%s' % (model.name, o.name)
    print('ROOFGUN tris=%d radius=%.2f height=%.2f groups=%s slots=%s bore_y=%.2f muzzle_z=%.2f'
          % (tris, rad, top, ','.join(sorted(model.groups)), ','.join(slots), BORE_Y, MUZZLE_Z))


if __name__ == '__main__':
    main()
