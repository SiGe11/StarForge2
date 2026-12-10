"""check_clips_fbx.py -- compares two rigged FBXs: rest skeleton and every key of every action.
    Blender --background --factory-startup --python-exit-code 1 --python Tools/blender/check_clips_fbx.py -- <old.fbx> <new.fbx> [--plant D | --plant-roll R]
For a change to a rig's mesh that must leave its clips alone (the soldiers' and celebrants' rigs).
Exit 0 only when the bones (parent and whole rest matrix), the action names, each action's curves
and every key (frame, value, interpolation and both handles) are equal and at least one key was
compared; anything else prints its lines and exits 1. Two files with no action at all (the five
soldier rigs that borrow the Trooper's clips) pass on their skeletons alone, and the line says so.
`--plant D` adds D to one key of the new file after reading it: the run must then fail and read D
back as the worst difference. `--plant-roll R` rolls the new file's most upright bone by R radians
about its own length: the run must fail naming that bone (head, tail and one Euler angle, the
first version's record, passed a rolled upright bone). Actions are matched by their whole names.
Blender's reading of the two files is compared, not Unity's: the importer puts key times on the
scene's 24 fps, so a file with another time base and the same lengths reads the same.
"""
import sys

import bpy
from mathutils import Matrix, Vector


def read(path, roll=0.0):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    assert bpy.ops.import_scene.fbx(filepath=path) == {'FINISHED'}, path
    arms = [o for o in bpy.data.objects if o.type == 'ARMATURE']
    assert len(arms) == 1, '%s: %d armatures' % (path, len(arms))
    rest = {b.name: b.matrix_local.copy() for b in arms[0].data.bones}
    if roll:
        # the bone standing most upright: its roll is the one a head/tail record cannot see
        name = max(rest, key=lambda n: abs((rest[n].to_3x3() @ Vector((0.0, 1.0, 0.0))).z))
        rest[name] = rest[name] @ Matrix.Rotation(roll, 4, 'Y')
        print('CLIPS planted a roll of %g rad on bone %s' % (roll, name))
    bones = {b.name: (b.parent.name if b.parent else None,
                      tuple(round(x, 5) for row in rest[b.name] for x in row), round(b.length, 5))
             for b in arms[0].data.bones}
    acts = {}
    for a in bpy.data.actions:
        keys = {}
        bags = 0
        for layer in a.layers:
            for strip in layer.strips:
                for cb in strip.channelbags:      # 5.x: Action.fcurves is gone
                    bags += 1
                    for fc in cb.fcurves:
                        curve = (bags, fc.data_path, fc.array_index)
                        assert curve not in keys, '%s: curve %s twice in %s' % (path, curve, a.name)
                        # frame, value, then what shapes the curve between keys
                        keys[curve] = [[round(k.co[0], 3), k.co[1], k.interpolation,
                                        k.handle_left[0], k.handle_left[1], k.handle_right[0], k.handle_right[1]]
                                       for k in fc.keyframe_points]
        name = a.name
        assert name not in acts, '%s: two actions named %s' % (path, name)
        acts[name] = keys
    return bones, acts


def main():
    argv = sys.argv[sys.argv.index('--') + 1:]
    plant = float(argv[argv.index('--plant') + 1]) if '--plant' in argv else 0.0
    roll = float(argv[argv.index('--plant-roll') + 1]) if '--plant-roll' in argv else 0.0
    b0, a0 = read(argv[0])
    b1, a1 = read(argv[1], roll)
    if plant:
        name = sorted(a1)[len(a1) // 2]
        curve = sorted(a1[name])[0]
        a1[name][curve][len(a1[name][curve]) // 2][1] += plant
        print('CLIPS planted %g on %s %s' % (plant, name, curve))
    bad = 0
    for k in sorted(set(b0) | set(b1)):
        if b0.get(k) != b1.get(k):
            bad += 1
            print('CLIPS bone %s: %s / %s' % (k, b0.get(k), b1.get(k)))
    for name in sorted(set(a0) ^ set(a1)):
        bad += 1
        print('CLIPS action %s only in the %s file' % (name, 'old' if name in a0 else 'new'))
    worst, shape, nkeys = 0.0, 0.0, 0
    for name in sorted(set(a0) & set(a1)):
        k0, k1 = a0[name], a1[name]
        if set(k0) != set(k1):
            bad += 1
            print('CLIPS %s: curves differ (%d / %d)' % (name, len(k0), len(k1)))
        for c in sorted(set(k0) & set(k1)):
            if len(k0[c]) != len(k1[c]):
                bad += 1
                print('CLIPS %s %s: key count %d / %d' % (name, c, len(k0[c]), len(k1[c])))
                continue
            for q0, q1 in zip(k0[c], k1[c]):
                nkeys += 1
                if q0[2] != q1[2]:
                    bad += 1
                    print('CLIPS %s %s frame %s: interpolation %s / %s' % (name, c, q0[0], q0[2], q1[2]))
                worst = max(worst, abs(q0[1] - q1[1]), abs(q0[0] - q1[0]))
                shape = max(shape, max(abs(a - b) for a, b in zip(q0[3:], q1[3:])))
    print('CLIPS bones %d / %d, actions %d / %d, keys compared %d, worst difference %.6g, worst handle difference %.6g, structural faults %d'
          % (len(b0), len(b1), len(a0), len(a1), nkeys, worst, shape, bad))
    if not b0 or not b1:
        print('CLIPS UNMEASURED: no bone read')
        sys.exit(1)
    if not a0 and not a1:
        if bad:
            print('CLIPS FAIL')
            sys.exit(1)
        print('CLIPS SKELETON PASS: neither file has clips, %d bones compared (parent, rest matrix, length)' % len(b0))
        return
    if nkeys == 0:
        print('CLIPS UNMEASURED: no key compared')
        sys.exit(1)
    if bad or worst > 0 or shape > 0:
        print('CLIPS FAIL')
        sys.exit(1)
    print('CLIPS PASS')


main()
