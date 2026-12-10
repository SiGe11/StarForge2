"""preview_model.py -- look at a built model without the Editor: front quarter, side, back quarter and top.

    Blender -b --factory-startup --python Tools/blender/preview_model.py -- <out.png> NAME [NAME ...] [--res 640]

NAME is a builder's model name (TROOPER, GUNNER, BIOLAB, SWIFT, ...; any `build_<name>` in
build_models.py, build_models_ext.py, build_roster.py, or build_biolab_creatures.py's statics). Each
model is prepared and AO-baked as the exporter does, keeps its palette slots as preview materials
(team = blue), and is rendered in four views on one row; several names stack as rows. Read only:
nothing under Assets/ is written. About 4 s a model (EEVEE).
"""
import math
import os
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy
from mathutils import Vector

import sf_model as S
import export_fbx as X

TEAM = (0.08, 0.28, 0.75)
VIEWS = ((205.0, 24.0), (270.0, 12.0), (25.0, 24.0), (205.0, 62.0))   # yaw, pitch: as ModelSheet's front/back, a side, from above


def find_builder(name):
    import build_models as B
    import build_models_ext as E
    import build_roster as R
    mods = [B, E, R]
    try:
        import build_biolab_creatures as C
        mods.append(C)
    except ImportError:
        pass
    fn = 'build_' + name.lower()
    for mod in mods:
        if hasattr(mod, fn):
            return getattr(mod, fn)
    raise SystemExit('no builder %s' % fn)


def ao_material(slot):
    """The palette entry's colour times the baked occlusion (colour R), team entries tinted blue."""
    r, g, b, rough, metal, team, emis, _ = S.MATERIALS[slot]
    if team > 0:
        r, g, b = (c * (1 - team) + t * team for c, t in zip((r, g, b), TEAM))
    mat = bpy.data.materials.new('pv_' + slot)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes['Principled BSDF']
    bsdf.inputs['Roughness'].default_value = rough
    bsdf.inputs['Metallic'].default_value = metal * 0.5
    col = nt.nodes.new('ShaderNodeVertexColor')
    col.layer_name = 'Col'
    sep = nt.nodes.new('ShaderNodeSeparateColor')
    nt.links.new(col.outputs['Color'], sep.inputs['Color'])
    mul = nt.nodes.new('ShaderNodeMix')
    mul.data_type = 'RGBA'
    mul.blend_type = 'MULTIPLY'
    mul.inputs['Factor'].default_value = 1.0
    mul.inputs['A'].default_value = (r, g, b, 1.0)
    nt.links.new(sep.outputs['Red'], mul.inputs['B'])
    nt.links.new(mul.outputs['Result'], bsdf.inputs['Base Color'])
    if emis > 0:
        bsdf.inputs['Emission Color'].default_value = (r, g, b, 1.0)
        bsdf.inputs['Emission Strength'].default_value = emis
    return mat


def build(name):
    # Records are keyed by id(bmesh): the model before this one is freed, and a part here that reuses
    # an id would inherit its bounds record (sf_model._EXPECT) or its flat shading.
    S._EXPECT.clear()
    S._FLAT.clear()
    model = find_builder(name)()
    slots, rad, top = X.prepare(model)
    X.bake_ao(model, rad)
    obj, tris = X.make_object(name, model.parts, slots)
    for i, slot in enumerate(slots):
        obj.data.materials[i] = ao_material(slot)
    return obj, tris, rad, top


def main():
    argv = sys.argv[sys.argv.index('--') + 1:]
    res = 640
    if '--res' in argv:
        k = argv.index('--res')
        res = int(argv[k + 1])
        del argv[k:k + 2]
    out, names = argv[0], argv[1:]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.film_transparent = False
    scene.view_settings.view_transform = 'Standard'
    world = bpy.data.worlds.new('w')
    world.use_nodes = True
    world.node_tree.nodes['Background'].inputs[0].default_value = (0.26, 0.28, 0.32, 1.0)
    world.node_tree.nodes['Background'].inputs[1].default_value = 1.0
    scene.world = world
    for nm, energy, rot in (('key', 3.2, (50, 0, -35)), ('fill', 0.9, (65, 0, 150))):
        sun = bpy.data.objects.new(nm, bpy.data.lights.new(nm, 'SUN'))
        sun.data.energy = energy
        sun.rotation_euler = tuple(math.radians(a) for a in rot)
        scene.collection.objects.link(sun)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    cam.data.type = 'ORTHO'
    scene.collection.objects.link(cam)
    scene.camera = cam
    scene.render.resolution_x = scene.render.resolution_y = res

    tiles = []
    for name in names:
        obj, tris, rad, top = build(name)
        print('PREVIEW %-18s %5d tris  radius %.2f  height %.2f' % (name, tris, rad, top))
        centre = Vector((0.0, 0.0, top * 0.5))
        cam.data.ortho_scale = max(2.0 * rad, top) * 1.25
        row = []
        for k, (yaw, pitch) in enumerate(VIEWS):
            # Unity yaw about +Y with the model facing +Z; in Blender the model faces +Y, up +Z.
            y, p = math.radians(yaw), math.radians(pitch)
            view = Vector((-math.sin(y) * math.cos(p), -math.cos(y) * math.cos(p), math.sin(p)))
            cam.location = centre + view * 40.0
            cam.rotation_mode = 'QUATERNION'
            cam.rotation_quaternion = (-view).to_track_quat('-Z', 'Y')
            path = '%s.%s.%d.png' % (out, name, k)
            scene.render.filepath = path
            assert bpy.ops.render.render(write_still=True) == {'FINISHED'}
            row.append(path)
        tiles.append(row)
        bpy.data.objects.remove(obj)

    # One sheet: rows of four.
    sheet = bpy.data.images.new('sheet', res * len(VIEWS), res * len(tiles), alpha=False)
    import numpy as np
    px = np.zeros((res * len(tiles), res * len(VIEWS), 4), dtype=np.float32)
    for r, row in enumerate(tiles):
        for c, path in enumerate(row):
            img = bpy.data.images.load(path)
            a = np.empty(res * res * 4, dtype=np.float32)
            img.pixels.foreach_get(a)
            y0 = (len(tiles) - 1 - r) * res
            px[y0:y0 + res, c * res:(c + 1) * res] = a.reshape(res, res, 4)
            bpy.data.images.remove(img)
            os.remove(path)
    sheet.pixels.foreach_set(px.ravel())
    sheet.filepath_raw = out
    sheet.file_format = 'PNG'
    sheet.save()
    print('PREVIEW wrote', out)


if __name__ == '__main__':
    main()
