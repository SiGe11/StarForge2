"""check_slots_fbx.py -- after a change of palette slots only: which faces changed slot, and that no face came or went.

    Blender --background --factory-startup --python-exit-code 1 --python Tools/blender/check_slots_fbx.py -- \
        <old_dir> <new_dir> --allow old>new[,old>new...] [--plant] [NAME.fbx ...]

For every SF_*.fbx in <new_dir> with an old copy (a rigged one too), object by object: the same faces
(centre to a tenth of a millimetre, normal to a hundredth) and each face's slot, or palette entry
(colour G, every corner), either unchanged or one of the allowed moves. Prints the moves per file
with their face counts and exits 1 on a face lost or added, a move not allowed, a face of the new file
with mixed or out-of-range G, two faces at one place of which one changed (which moved cannot be told),
a file with no face compared, or no move at all in the whole run (nothing was changed: UNMEASURED).
`--plant` is the control: it reads one moved face of each new file as 'armor' and must make every such
file fail. It does not look at occlusion (R), B, A, UVs or weights, and only at files in <new_dir>: a
model changed in a builder and never exported is not there to fail. It compares Blender's reading of
the files, not Unity's.
"""
import os
import sys
from collections import Counter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True

import bpy

import sf_model as S


def base_name(name):
    dot = name.find('.')
    return name[:dot] if dot > 0 else name


def read(path):
    """{(object, face key): [slot name, ...]} -- a list, since two faces can share a key."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    assert bpy.ops.import_scene.fbx(filepath=path, colors_type='LINEAR', use_custom_normals=False) == {'FINISHED'}
    out = {}
    for ob in bpy.data.objects:
        if ob.type != 'MESH':
            continue
        me = ob.data
        names = [base_name(m.name) if m is not None else '' for m in me.materials]
        attr = me.color_attributes.get('Col') or (me.color_attributes[0] if len(me.color_attributes) else None)
        corner = attr is not None and attr.domain == 'CORNER'
        for p in me.polygons:
            slot = names[p.material_index] if p.material_index < len(names) else ''
            if slot == 'palette' and attr is not None:
                gs = {round(attr.data[l if corner else me.loops[l].vertex_index].color[1] * 255.0)
                      for l in range(p.loop_start, p.loop_start + p.loop_total)}
                if len(gs) != 1:
                    slot = 'MIXED'
                else:
                    g = gs.pop()
                    slot = S.MAT_NAMES[g] if 0 <= g < len(S.MAT_NAMES) else 'bad %d' % g
            c, n = p.center, p.normal
            key = (base_name(ob.name), round(c.x, 4), round(c.y, 4), round(c.z, 4), round(n.x, 2), round(n.y, 2), round(n.z, 2))
            out.setdefault(key, []).append(slot)
    return out


def main():
    argv = sys.argv[sys.argv.index('--') + 1:]
    old_dir, new_dir = argv[0], argv[1]
    allow, plant, only = set(), False, set()
    i = 2
    while i < len(argv):
        if argv[i] == '--allow':
            allow = {tuple(m.split('>')) for m in argv[i + 1].split(',')}; i += 2
        elif argv[i] == '--plant':
            plant = True; i += 1
        else:
            only.add(argv[i]); i += 1
    files = sorted(f for f in os.listdir(new_dir) if f.startswith('SF_') and f.endswith('.fbx') and (not only or f in only))
    bad = compared = moved_total = 0
    for f in files:
        if not os.path.exists(os.path.join(old_dir, f)):
            print('SLOTS %s: no old copy, not compared' % f); bad += 1; continue
        old, new = read(os.path.join(old_dir, f)), read(os.path.join(new_dir, f))
        faces = sum(len(v) for v in new.values())
        lost = sum(max(0, len(v) - len(new.get(k, []))) for k, v in old.items())
        added = sum(max(0, len(v) - len(old.get(k, []))) for k, v in new.items())
        moves = Counter()
        planted = False
        unclear = 0
        odd = sum(1 for slots in new.values() for x in slots if x == 'MIXED' or x.startswith('bad '))
        for k, slots in new.items():
            was = sorted(old.get(k, []))
            now = sorted(slots)
            if len(was) != len(now):
                continue
            # Faces sharing a key: pair what is unchanged first, the rest in order.
            rest_was = list((Counter(was) - Counter(now)).elements())
            rest_now = list((Counter(now) - Counter(was)).elements())
            if rest_now and len(now) > 1:
                unclear += len(rest_now)
            for a, b in zip(sorted(rest_was), sorted(rest_now)):
                if plant and not planted:
                    b = 'armor'; planted = True
                moves[(a, b)] += 1
        wrong = {m: n for m, n in moves.items() if m not in allow}
        moved = sum(moves.values())
        moved_total += moved
        compared += faces
        ok = not lost and not added and not wrong and not unclear and not odd and faces > 0
        bad += 0 if ok else 1
        text = ', '.join('%s>%s %d' % (a, b, n) for (a, b), n in sorted(moves.items())) or 'no face moved'
        if unclear or odd:
            text += '  [%d moved among faces sharing a place, %d with mixed or bad G]' % (unclear, odd)
        print('SLOTS %s: %s  %d faces, %d lost, %d added; %s%s' % (
            f, 'ok' if ok else 'FAIL', faces, lost, added, text,
            '' if not wrong else '  NOT ALLOWED: ' + ', '.join('%s>%s %d' % (a, b, n) for (a, b), n in sorted(wrong.items()))))
    verdict = 'UNMEASURED' if compared == 0 or moved_total == 0 else 'FAIL' if bad else 'PASS'
    print('check_slots_fbx: %s  %d files, %d faces compared, %d moved, %d files off' % (verdict, len(files), compared, moved_total, bad))
    if verdict != 'PASS':
        sys.exit(1)


main()
