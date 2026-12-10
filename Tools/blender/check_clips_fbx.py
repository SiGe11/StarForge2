"""check_clips_fbx.py -- compares two rigged FBXs: rest skeleton and every key of every action.
    Blender --background --factory-startup --python-exit-code 1 --python Tools/blender/check_clips_fbx.py -- <old.fbx> <new.fbx> [--plant D]
For a change to a rig's mesh that must leave its clips alone (the soldiers' and celebrants' rigs).
Exit 0 only when the bones' rest places, the action names, each action's curves and every key
(frame and value) are equal and at least one key was compared; anything else prints its lines
and exits 1. `--plant D` adds D to one key of the new file after reading it: the run must then
fail and read D back as the worst difference (the proof that the comparison sees a defect).
"""
import sys

import bpy


def read(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    assert bpy.ops.import_scene.fbx(filepath=path) == {'FINISHED'}, path
    arms = [o for o in bpy.data.objects if o.type == 'ARMATURE']
    assert len(arms) == 1, '%s: %d armatures' % (path, len(arms))
    bones = {b.name: tuple(round(x, 5) for x in (*b.head_local, *b.tail_local, b.matrix_local.to_euler()[1]))
             for b in arms[0].data.bones}
    acts = {}
    for a in bpy.data.actions:
        keys = {}
        for layer in a.layers:
            for strip in layer.strips:
                for cb in strip.channelbags:      # 5.x: Action.fcurves is gone
                    for fc in cb.fcurves:
                        keys[(fc.data_path, fc.array_index)] = [[round(k.co[0], 3), k.co[1]] for k in fc.keyframe_points]
        acts[a.name.split('|')[-1]] = keys
    return bones, acts


def main():
    argv = sys.argv[sys.argv.index('--') + 1:]
    plant = float(argv[argv.index('--plant') + 1]) if '--plant' in argv else 0.0
    b0, a0 = read(argv[0])
    b1, a1 = read(argv[1])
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
    worst, nkeys = 0.0, 0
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
            for (f0, v0), (f1, v1) in zip(k0[c], k1[c]):
                nkeys += 1
                worst = max(worst, abs(v0 - v1), abs(f0 - f1))
    print('CLIPS bones %d / %d, actions %d / %d, keys compared %d, worst difference %.6g, structural faults %d'
          % (len(b0), len(b1), len(a0), len(a1), nkeys, worst, bad))
    if nkeys == 0:
        print('CLIPS UNMEASURED: no key compared')
        sys.exit(1)
    if bad or worst > 0:
        print('CLIPS FAIL')
        sys.exit(1)
    print('CLIPS PASS')


main()
