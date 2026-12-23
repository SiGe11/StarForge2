"""export_flora.py -- the scanned plants alone, from their bakes.

    Blender --background --factory-startup --python-exit-code 1 \
        --python Tools/blender/export_flora.py -- <out_dir> [--bakes DIR] KIND [KIND ...]

Writes SF_<KIND>.fbx, SF_<KIND>_LOD1.fbx and flora.json (their models.json entries) into
<out_dir>, with export_fbx.py's own exporter. --bakes reads the card layouts and sheets of a
trial bake (bake_tree_sprays.py's <out_dir>) in place of the committed ones; --merge <models.json>
writes the entries into that file. A kind with no bake is refused (the builders would draw the
procedural plant in its place).
"""

import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy

import build_flora as F
import export_fbx as X
import scanned_flora as SF


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    merge = None
    for flag in ("--bakes", "--merge"):
        if flag in argv:
            i = argv.index(flag)
            if flag == "--bakes":
                SF.SCANNED = SF.LEAVES = argv[i + 1]
            else:
                merge = argv[i + 1]
            del argv[i:i + 2]
    out, kinds = argv[0], argv[1:]
    missing = [k for k in kinds if not SF.available(k)]
    if missing or not kinds:
        raise SystemExit("no bake in %s for: %s" % (SF.SCANNED, ", ".join(missing) or "(no kind given)"))
    os.makedirs(out, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    # Built before any is exported: sf_model keys its records by id(bmesh) (export_fbx.main).
    models = {m.name: m for m in (fn() for fn in F.FLORA_BUILDERS) if m.name in kinds}
    lods = {k: F.LOD_BUILDERS[k]() for k in kinds}
    meta = {}
    for name in kinds:
        model = models[name]
        slots, rad, top = X.prepare(model)
        X.bake_ao(model, rad)
        objs, tris = X.export_groups(model, slots, out)
        lod = X.export_lod_model(lods[name], slots, out)
        meta[name] = {"radius": round(rad, 3), "height": round(top, 3), "triangles": tris, "materials": X.fbx_slots(slots),
                      "groups": {}, "chunks": 0, "lod1_triangles": lod, **model.meta}
        for o in objs:
            bpy.data.objects.remove(o)
        print("FLORA %s tris=%d lod1=%d radius=%.2f height=%.2f" % (name, tris, lod, rad, top))
    with open(os.path.join(out, "flora.json"), "w") as fh:
        json.dump(meta, fh, indent=2)
    if merge:
        with open(merge) as fh:
            all_ = json.load(fh)
        all_.update(meta)
        with open(merge, "w") as fh:
            json.dump(all_, fh, indent=2)


if __name__ == "__main__":
    main()
