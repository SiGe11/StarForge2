"""build_creatures.py -- the Biolab's creatures: our own bodies on Quaternius's rigs and cycles.

    Blender -b --factory-startup --python Tools/blender/build_creatures.py -- preview <dir> [NAME ...]
    Blender -b --factory-startup --python Tools/blender/build_creatures.py -- export [<fauna dir>] [NAME ...]

Each creature keeps the armature and every animation of one of Quaternius's CC0 animals
(Art/Source/quaternius, fetched by Tools/fetch_assets.py): the spider, frog and wasp of the Easy
Animated Enemy Pack, the cow of the Farm Animals Pack. The animal's own mesh is thrown away. The
body here is built on the bones (2026-12-09; before that the animals' meshes with horns added):

    SKITTER     the spider: a shielded carapace over eight eyes and hooked fangs, a ribbed abdomen
                with spines and venom sacs, plated knees on jointed legs
    SPITTER     the reed-bed frog: a squat toad with a glowing throat sac and acid blisters down
                its back, horned brows, a warted hide
    RAZORWING   the wasp: compound eyes, mandibles, a banded abdomen curled under to a scythe
                of a sting, two pairs of veined wings
    GOREHORN    the feral cattle: a humped, plated aurochs with great forward tusks, swept
                horns, bone shields over spine and shoulders, a club on its tail

Flesh is lofted along the bones (rings weighted to the bone they sit on, half and half at a
joint, so it bends); chitin, horn, plate and eyes are bound whole to one bone. Slots, by name
(Editor/PrefabBuilder.CreatureParts colours them per wing): Skin, Belly, Chitin, Wing, Dark,
Snout, Sting, Eye, Pupil, Horn, Plate, Glow. Every creature is unwrapped into its quarter of one
sheet, Art/Fauna/Creature_detail.png (occlusion, mottling and edge wear, grey: the materials
multiply it into their colour as the base map; its mean over a creature is DETAIL_MEAN and the
materials' colours are raised by 1 / DETAIL_MEAN, so a part is as bright as its colour says). `export` writes the four FBX with every action
and that sheet; one NAME rebuilds that creature and only its quarter. `preview` writes
<dir>/<name>.png (three views, the blue wing's colours, the sheet applied) and nothing else.

Positions are Blender world space of the imported file (Z up); the spider, frog and cow face -Y,
the wasp +X and hangs upright.
"""

import math
import os
import sys

sys.dont_write_bytecode = True

import bpy
import numpy as np
from mathutils import Vector

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, 'Art', 'Source', 'quaternius')
EASY = os.path.join(SRC, 'Easy_Enemy_Pack', 'Easy Animated Enemy Pack - Jan 2019', 'FBX')
FARM = os.path.join(SRC, 'Farm_Animals_by_Quaternius', 'Farm Animals by @Quaternius', 'FBX')
FAUNA = os.path.join(ROOT, 'Assets', 'StarForge', 'Art', 'Fauna')
SHEET = 'Creature_detail.png'
TILE = 512                       # a creature's quarter of the sheet (1024 x 1024 in all: they are small on screen)
DETAIL_MEAN = 0.62              # the sheet's mean over a creature: PrefabBuilder.CreatureDetailGain is 1 / this (at 0.8 the lit half clipped white and lost the hide)
QUARTER = {'Creature_Skitter': (0, 0), 'Creature_Spitter': (1, 0), 'Creature_Razorwing': (0, 1), 'Creature_Gorehorn': (1, 1)}

# The hide: prompt 22 of docs/lore/prompts.md (Google Gemini, 2026-12-15), multiplied into the soft parts.
# One repeat spans HIDE_TILE of the creature's diagonal (16 of its large scales across); HIDE is how much of
# its light and dark each slot takes, HIDE_MEAN the picture's own mean.
HIDE_SRC = os.path.join(ROOT, 'Art', 'Source', 'llm', 'creature_hide.jpg')
HIDE_TILE, HIDE_MEAN = 0.42, 0.495
HIDE = {'Skin': 0.75, 'Belly': 0.5, 'Dark': 0.5, 'Snout': 0.4}
NO_HIDE = '--no-hide' in sys.argv

Z = Vector((0.0, 0.0, 1.0))

# Preview colours: the blue wing's (World/Wings.cs, Editor/PrefabBuilder.CreatureParts). name -> (colour, glow)
MARK = (0.16, 0.42, 0.78)
LOOK = {
    'Horn': ((0.70, 0.64, 0.52), 0.0), 'Plate': ((0.08, 0.10, 0.20), 0.0), 'Glow': ((0.08, 0.21, 0.39), 2.4),
    'Eye': (MARK, 2.4), 'Pupil': ((0.02, 0.02, 0.02), 0.0), 'Chitin': ((0.04, 0.04, 0.05), 0.0),
    'Wing': ((0.30, 0.32, 0.36), 0.0), 'Sting': ((0.10, 0.25, 0.47), 1.0), 'Dark': ((0.05, 0.05, 0.06), 0.0),
    'Snout': ((0.18, 0.08, 0.08), 0.0), 'Belly': ((0.33, 0.38, 0.43), 0.0), 'Skin': ((0.10, 0.16, 0.17), 0.0),
}
SKIN = {'Creature_Skitter': (0.05, 0.06, 0.10), 'Creature_Spitter': (0.10, 0.16, 0.17),
        'Creature_Razorwing': (0.13, 0.34, 0.62), 'Creature_Gorehorn': (0.13, 0.12, 0.15)}


# ---------------------------------------------------------------- pieces
class Piece:
    """Vertices, faces and per-vertex bone weights of one part, with its slot."""

    def __init__(self, verts, faces, weights, smooth=True):
        self.verts, self.faces, self.weights, self.smooth = verts, faces, weights, smooth
        self.slot = 'Skin'
        self._face_out()

    def _face_out(self):
        """Closed parts only: flip every face if the volume comes out negative."""
        vol = 0.0
        for f in self.faces:
            a = self.verts[f[0]]
            for i in range(1, len(f) - 1):
                vol += a.dot(self.verts[f[i]].cross(self.verts[f[i + 1]]))
        if vol < 0.0:
            self.faces = [tuple(reversed(f)) for f in self.faces]


def frame(d, hint=Z):
    side = d.cross(hint)
    if side.length < 1e-4:
        side = d.cross(Vector((1.0, 0.0, 0.0)))
    side.normalize()
    return side, side.cross(d).normalized()


def _spec(r):
    """A ring's radii as (across, up, down)."""
    if isinstance(r, (int, float)):
        return (float(r),) * 3
    return (r[0], r[1], r[1]) if len(r) == 2 else tuple(r)


def _w(b):
    return dict(b) if isinstance(b, dict) else {b: 1.0}


def _mix(a, b, t):
    out = {}
    for k, v in a.items():
        out[k] = out.get(k, 0.0) + v * (1.0 - t)
    for k, v in b.items():
        out[k] = out.get(k, 0.0) + v * t
    return {k: v for k, v in out.items() if v > 1e-4}


def _resample(pts, radii, bones, k):
    """k rings a span, Catmull-Rom through the points and the radii, weights mixed along."""
    if k <= 1 or len(pts) < 3:
        return pts, radii, bones
    n = len(pts)

    def cr(a, b, c, d, t):
        return 0.5 * ((2 * b) + (-a + c) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (-a + 3 * b - 3 * c + d) * t * t * t)

    P, R, B = [], [], []
    for i in range(n - 1):
        i0, i1, i2, i3 = max(i - 1, 0), i, i + 1, min(i + 2, n - 1)
        for j in range(k):
            t = j / k
            P.append(cr(pts[i0], pts[i1], pts[i2], pts[i3], t))
            R.append(tuple(max(1e-4, cr(radii[i0][c], radii[i1][c], radii[i2][c], radii[i3][c], t)) for c in range(3)))
            B.append(_mix(bones[i1], bones[i2], t))
    P.append(pts[-1]); R.append(radii[-1]); B.append(bones[-1])
    return P, R, B


def loft(rings, seg=8, hint=Z, sq=2.0, smooth=True, round0=0.5, round1=0.5, resample=1):
    """A tube through `rings`: (point, radii, bone). radii: r | (across, up) | (across, up, down);
    bone: a name or {name: weight}. `sq` over 2 squares the section. The ends close on a point
    `round` x the radius beyond them (0 = a flat cap)."""
    pts = [Vector(r[0]) for r in rings]
    radii = [_spec(r[1]) for r in rings]
    bones = [_w(r[2]) for r in rings]
    pts, radii, bones = _resample(pts, radii, bones, resample)
    n = len(pts)
    dirs = [(pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized() for i in range(n)]
    side, up = frame(dirs[0], Vector(hint))
    verts, weights, faces = [], [], []
    e = 2.0 / sq
    for i in range(n):
        if i > 0:
            q = dirs[i - 1].rotation_difference(dirs[i])
            side, up = q @ side, q @ up
        rx, ru, rd = radii[i]
        for k in range(seg):
            a = 2.0 * math.pi * k / seg
            c, s = math.cos(a), math.sin(a)
            cx = math.copysign(abs(c) ** e, c)
            sz = math.copysign(abs(s) ** e, s)
            verts.append(pts[i] + side * (cx * rx) + up * (sz * (ru if s >= 0 else rd)))
            weights.append(bones[i])
    for i in range(n - 1):
        for k in range(seg):
            a, b = i * seg + k, i * seg + (k + 1) % seg
            faces.append((a, b, b + seg, a + seg))
    for end, rnd, d in ((0, round0, -dirs[0]), (n - 1, round1, dirs[-1])):
        tip = len(verts)
        verts.append(pts[end] + d * (rnd * max(radii[end][0], radii[end][1])))
        weights.append(bones[end])
        for k in range(seg):
            a, b = end * seg + k, end * seg + (k + 1) % seg
            faces.append((b, a, tip) if end == 0 else (a, b, tip))
    return Piece(verts, faces, weights, smooth)


def ball(c, r, bone, axes=None, u=10, v=6, smooth=True):
    """An ellipsoid: `r` its half-extents along `axes` (default X, Y, Z)."""
    c = Vector(c)
    r = (r, r, r) if isinstance(r, (int, float)) else r
    ax = [Vector(a).normalized() for a in axes] if axes else [Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))]
    verts = [c + ax[2] * r[2]]
    for j in range(1, v):
        ph = math.pi * j / v
        for i in range(u):
            th = 2.0 * math.pi * i / u
            verts.append(c + ax[0] * (r[0] * math.sin(ph) * math.cos(th)) + ax[1] * (r[1] * math.sin(ph) * math.sin(th))
                         + ax[2] * (r[2] * math.cos(ph)))
    verts.append(c - ax[2] * r[2])
    faces = []
    for i in range(u):
        faces.append((0, 1 + i, 1 + (i + 1) % u))
        base = 1 + (v - 2) * u
        faces.append((len(verts) - 1, base + (i + 1) % u, base + i))
    for j in range(v - 2):
        for i in range(u):
            a, b = 1 + j * u + i, 1 + j * u + (i + 1) % u
            faces.append((a, a + u, b + u, b))
    return Piece(verts, faces, [_w(bone)] * len(verts), smooth)


def spike(base, d, length, r, bone, seg=5):
    base, d = Vector(base), Vector(d).normalized()
    return loft([(base, r, bone), (base + d * (length * 0.45), r * 0.62, bone), (base + d * length, r * 0.06, bone)],
                seg=seg, round0=0.0, round1=0.6)


def horn(base, d0, d1, length, r, bone, steps=6, seg=6, power=0.9, hint=Z):
    """A tapering horn from `base`, leaving along d0 and ending along d1."""
    d0, d1 = Vector(d0).normalized(), Vector(d1).normalized()
    p = Vector(base)
    rings = []
    for i in range(steps + 1):
        t = i / steps
        d = (d0 * (1 - t) + d1 * t).normalized()
        if i > 0:
            p = p + d * (length / steps)
        rings.append((p.copy(), r * (1.0 - t) ** power + 0.004, bone))
    return loft(rings, seg=seg, hint=hint, round0=0.0, round1=1.5)


def lerp(a, b, t):
    return Vector(a) * (1.0 - t) + Vector(b) * t


# ---------------------------------------------------------------- one creature
class Creature:
    def __init__(self, name, path):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        assert bpy.ops.import_scene.fbx(filepath=path) == {'FINISHED'}
        self.name = name
        self.arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
        for o in [o for o in bpy.data.objects if o.type == 'MESH']:
            bpy.data.objects.remove(o)                       # the animal's own body goes
        self.pieces = []

    def H(self, bone):
        return self.arm.matrix_world @ self.arm.data.bones[bone].head_local

    def T(self, bone):
        return self.arm.matrix_world @ self.arm.data.bones[bone].tail_local

    def add(self, piece, slot):
        piece.slot = slot
        self.pieces.append(piece)
        return piece

    def mirror(self, fn):
        """fn(s, L) for the left (+x, s = 1) and the right side; L is the bones' suffix."""
        fn(1, '.L')
        fn(-1, '.R')

    # ---- mesh
    def assemble(self):
        verts, faces, slots, smooth, weights = [], [], [], [], []
        names = []
        for p in self.pieces:
            base = len(verts)
            verts.extend(p.verts)
            weights.extend(p.weights)
            if p.slot not in names:
                names.append(p.slot)
            for f in p.faces:
                faces.append(tuple(base + i for i in f))
                slots.append(names.index(p.slot))
                smooth.append(p.smooth)
        bones = set(self.arm.data.bones.keys())
        missing = sorted({b for w in weights for b in w} - bones)
        assert not missing, '%s: parts on bones the rig lacks: %s' % (self.name, missing)
        me = bpy.data.meshes.new(self.name)
        me.from_pydata([tuple(v) for v in verts], [], faces)
        me.polygons.foreach_set('material_index', slots)
        me.polygons.foreach_set('use_smooth', smooth)
        me.update()
        me.set_sharp_from_angle(angle=math.radians(48.0))
        obj = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(obj)
        for n in names:
            me.materials.append(bpy.data.materials.new(n))
        groups = {}
        for i, w in enumerate(weights):
            total = sum(w.values())
            for b, x in w.items():
                if b not in groups:
                    groups[b] = obj.vertex_groups.new(name=b)
                groups[b].add([i], x / total, 'REPLACE')
        self.obj, self.slots = obj, names
        self.tris = sum(len(f) - 2 for f in faces)
        return obj

    def unwrap(self):
        obj = self.obj
        bpy.ops.object.select_all(action='DESELECT')
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        assert bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.004) == {'FINISHED'}
        bpy.ops.object.mode_set(mode='OBJECT')

    def bake(self, samples):
        """Occlusion x mottling x edge wear, linear, as a TILE x TILE array (rows bottom first)."""
        obj = self.obj
        scene = bpy.context.scene
        scene.render.engine = 'CYCLES'
        scene.cycles.device = 'CPU'
        scene.cycles.samples = samples
        lo = Vector((min(v.co.x for v in obj.data.vertices), min(v.co.y for v in obj.data.vertices), min(v.co.z for v in obj.data.vertices)))
        hi = Vector((max(v.co.x for v in obj.data.vertices), max(v.co.y for v in obj.data.vertices), max(v.co.z for v in obj.data.vertices)))
        size = (hi - lo).length
        world = bpy.data.worlds.new('w')
        scene.world = world
        world.light_settings.distance = size * 0.11
        # The ground it stands on, so bellies and soles are shaded (a flyer has none near).
        bpy.ops.mesh.primitive_plane_add(size=size * 6.0, location=((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, min(lo.z, 0.0) - 0.02))
        ground = bpy.context.active_object
        hide = None
        if os.path.exists(HIDE_SRC) and not NO_HIDE:
            hide = bpy.data.images.load(HIDE_SRC, check_existing=True)
            hide.colorspace_settings.name = 'Non-Color'
        elif not NO_HIDE:
            sys.exit('%s is missing (git-ignored, not fetchable again): --no-hide bakes without it' % HIDE_SRC)
        out = []
        for kind in ('AO', 'EMIT'):
            img = bpy.data.images.new('bake_' + kind, TILE, TILE, alpha=False, float_buffer=True)
            for slot in obj.material_slots:
                m = slot.material
                m.use_nodes = True
                nt = m.node_tree
                nt.nodes.clear()
                tex = nt.nodes.new('ShaderNodeTexImage')
                tex.image = img
                emit = nt.nodes.new('ShaderNodeEmission')
                outn = nt.nodes.new('ShaderNodeOutputMaterial')
                # Mottling in object space (no seam between islands) and brighter edges.
                coord = nt.nodes.new('ShaderNodeTexCoord')
                noise = nt.nodes.new('ShaderNodeTexNoise')
                fine = MOTTLE.get(m.name, MOTTLE['*'])
                noise.inputs['Scale'].default_value = fine[0] / size
                noise.inputs['Detail'].default_value = 4.0
                noise.inputs['Roughness'].default_value = 0.6
                nt.links.new(coord.outputs['Object'], noise.inputs['Vector'])
                ramp = nt.nodes.new('ShaderNodeMapRange')
                ramp.inputs['From Min'].default_value = 0.3
                ramp.inputs['From Max'].default_value = 0.7
                ramp.inputs['To Min'].default_value = 1.0 - fine[1]
                ramp.inputs['To Max'].default_value = 1.0
                nt.links.new(noise.outputs['Factor' if 'Factor' in noise.outputs else 'Fac'], ramp.inputs['Value'])
                geo = nt.nodes.new('ShaderNodeNewGeometry')
                edge = nt.nodes.new('ShaderNodeMapRange')
                edge.inputs['From Min'].default_value = 0.47
                edge.inputs['From Max'].default_value = 0.62
                edge.inputs['To Min'].default_value = 0.80
                edge.inputs['To Max'].default_value = 1.0
                nt.links.new(geo.outputs['Pointiness'], edge.inputs['Value'])
                mul = nt.nodes.new('ShaderNodeMath')
                mul.operation = 'MULTIPLY'
                nt.links.new(ramp.outputs['Result'], mul.inputs[0])
                nt.links.new(edge.outputs['Result'], mul.inputs[1])
                value = mul.outputs['Value']
                if hide is not None and HIDE.get(m.name):
                    # The hide, box-projected in object space: no seam between islands, and a
                    # scale is as large on the leg as on the flank.
                    mapping = nt.nodes.new('ShaderNodeMapping')
                    mapping.inputs['Scale'].default_value = (1.0 / (HIDE_TILE * size),) * 3
                    nt.links.new(coord.outputs['Object'], mapping.inputs['Vector'])
                    scales = nt.nodes.new('ShaderNodeTexImage')
                    scales.image = hide
                    scales.projection = 'BOX'
                    scales.projection_blend = 0.25
                    nt.links.new(mapping.outputs['Vector'], scales.inputs['Vector'])
                    over = nt.nodes.new('ShaderNodeMapRange')       # 1 at its mean, its strength either side
                    over.clamp = False
                    k = HIDE[m.name]
                    over.inputs['From Min'].default_value = 0.0
                    over.inputs['From Max'].default_value = 1.0
                    over.inputs['To Min'].default_value = 1.0 - k
                    over.inputs['To Max'].default_value = 1.0 - k + k / HIDE_MEAN
                    nt.links.new(scales.outputs['Color'], over.inputs['Value'])
                    both = nt.nodes.new('ShaderNodeMath')
                    both.operation = 'MULTIPLY'
                    nt.links.new(value, both.inputs[0])
                    nt.links.new(over.outputs['Result'], both.inputs[1])
                    value = both.outputs['Value']
                nt.links.new(value, emit.inputs['Color'])
                nt.links.new(emit.outputs['Emission'], outn.inputs['Surface'])
                nt.nodes.active = tex
            bpy.ops.object.select_all(action='DESELECT')
            obj.select_set(True)
            bpy.context.view_layer.objects.active = obj
            assert bpy.ops.object.bake(type=kind, margin=8, use_clear=True) == {'FINISHED'}
            a = np.empty(TILE * TILE * 4, dtype=np.float32)
            img.pixels.foreach_get(a)
            out.append(a.reshape(TILE, TILE, 4)[:, :, 0].copy())
            bpy.data.images.remove(img)
        bpy.data.objects.remove(ground)
        ao, pattern = out
        ao = np.clip(ao, 0.0, 1.0) ** 1.15
        covered = pattern > 1e-4                      # the pattern is never black on a face
        tile = np.clip((0.30 + 0.70 * ao) * pattern, 0.0, 1.0)
        # Mean exactly DETAIL_MEAN where the creature is (PrefabBuilder.CreatureMat multiplies its
        # colours by 1 / DETAIL_MEAN, so a part keeps its brightness), and that grey between the
        # islands, which the far mip levels blend in.
        tile = np.clip(tile * (DETAIL_MEAN / float(tile[covered].mean())), 0.0, 1.0)
        tile[~covered] = DETAIL_MEAN
        return tile

    # ---- output
    def plain_materials(self):
        for slot in self.obj.material_slots:
            m = slot.material
            c = SKIN[self.name] if m.name == 'Skin' else LOOK[m.name][0]
            # The bake left its own nodes in the tree (an image node whose image is gone, an
            # emission, no Principled BSDF), and Blender 5.3 ignores `use_nodes = False`. Cleared,
            # the FBX writer finds no shader and takes the material's own colour, as it did before.
            m.node_tree.nodes.clear()
            m.diffuse_color = (*c, 1.0)

    def to_quarter(self):
        qx, qy = QUARTER[self.name]
        uv = self.obj.data.uv_layers.active.data
        for l in uv:
            l.uv = ((l.uv[0] + qx) * 0.5, (l.uv[1] + qy) * 0.5)

    def skin(self):
        obj = self.obj
        obj.parent = self.arm
        obj.matrix_parent_inverse = self.arm.matrix_world.inverted()
        obj.modifiers.new('Armature', 'ARMATURE').object = self.arm

    def export(self, path):
        bpy.ops.object.select_all(action='DESELECT')
        self.obj.select_set(True)
        self.arm.select_set(True)
        bpy.context.view_layer.objects.active = self.arm
        done = bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'ARMATURE', 'MESH'},
                                        add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True,
                                        bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
                                        path_mode='STRIP', use_armature_deform_only=False, mesh_smooth_type='OFF')
        assert done == {'FINISHED'}, path

    def pose(self, clip, at):
        """Skinned and standing in `clip` (a part of its name), `at` 0..1 of the way through."""
        self.skin()
        act = [a for a in bpy.data.actions if clip.lower() in a.name.lower()][0]
        ad = self.arm.animation_data or self.arm.animation_data_create()
        ad.action = act
        if getattr(ad, 'action_slot', None) is None and getattr(act, 'slots', None):
            ad.action_slot = act.slots[0]
        f0, f1 = act.frame_range
        bpy.context.scene.frame_set(int(round(f0 + (f1 - f0) * at)))
        bpy.context.view_layer.update()

    def posed_points(self):
        dg = bpy.context.evaluated_depsgraph_get()
        ev = self.obj.evaluated_get(dg)
        me = ev.to_mesh()
        co = [ev.matrix_world @ v.co for v in me.vertices]
        ev.to_mesh_clear()
        return co

    def preview(self, tile, path, res=640):
        """Three views with the wing's colours and the sheet's quarter multiplied in."""
        obj = self.obj
        scene = bpy.context.scene
        img = bpy.data.images.new('tile', TILE, TILE, alpha=False, float_buffer=True)
        img.colorspace_settings.name = 'Non-Color'
        img.pixels.foreach_set(np.repeat(tile[:, :, None], 4, axis=2).astype(np.float32).ravel())
        for slot in obj.material_slots:
            m = slot.material
            col, glow = (SKIN[self.name], 0.0) if m.name == 'Skin' else LOOK[m.name]
            m.use_nodes = True
            nt = m.node_tree
            nt.nodes.clear()
            tex = nt.nodes.new('ShaderNodeTexImage')
            tex.image = img
            bsdf = nt.nodes.new('ShaderNodeBsdfPrincipled')
            outn = nt.nodes.new('ShaderNodeOutputMaterial')
            mix = nt.nodes.new('ShaderNodeMix')
            mix.data_type = 'RGBA'
            mix.blend_type = 'MULTIPLY'
            mix.inputs['Factor'].default_value = 1.0
            mix.inputs['A'].default_value = (*col, 1.0)
            nt.links.new(tex.outputs['Color'], mix.inputs['B'])
            nt.links.new(mix.outputs['Result'], bsdf.inputs['Base Color'])
            bsdf.inputs['Roughness'].default_value = 0.55
            if glow > 0:
                bsdf.inputs['Emission Color'].default_value = (*col, 1.0)
                bsdf.inputs['Emission Strength'].default_value = glow * 0.5
            nt.links.new(bsdf.outputs['BSDF'], outn.inputs['Surface'])
        scene.render.engine = 'BLENDER_EEVEE'
        scene.view_settings.view_transform = 'Standard'
        world = scene.world or bpy.data.worlds.new('w')
        scene.world = world
        world.use_nodes = True
        bg = world.node_tree.nodes['Background']
        bg.inputs[0].default_value = (0.42, 0.46, 0.50, 1.0)
        bg.inputs[1].default_value = 1.0
        for nm, energy, rot in (('key', 4.0, (50, 0, -35)), ('fill', 1.2, (65, 0, 150))):
            sun = bpy.data.objects.new(nm, bpy.data.lights.new(nm, 'SUN'))
            sun.data.energy = energy
            sun.rotation_euler = tuple(math.radians(a) for a in rot)
            scene.collection.objects.link(sun)
        co = self.posed_points()
        lo = Vector((min(p.x for p in co), min(p.y for p in co), min(p.z for p in co)))
        hi = Vector((max(p.x for p in co), max(p.y for p in co), max(p.z for p in co)))
        bpy.ops.mesh.primitive_plane_add(size=(hi - lo).length * 8.0, location=((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, min(lo.z, 0.0) - 0.01))
        g = bpy.data.materials.new('ground')
        g.diffuse_color = (0.20, 0.24, 0.16, 1.0)
        g.use_nodes = True
        g.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.20, 0.24, 0.16, 1.0)
        bpy.context.active_object.data.materials.append(g)
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
        cam.data.type = 'ORTHO'
        cam.data.ortho_scale = (hi - lo).length * 0.95
        scene.collection.objects.link(cam)
        scene.camera = cam
        scene.render.resolution_x = scene.render.resolution_y = res
        centre = (lo + hi) * 0.5
        front = FACING[self.name]
        yaw0 = math.atan2(front[1], front[0])
        shots = []
        for k, (yaw, pitch) in enumerate(((35.0, 28.0), (100.0, 12.0), (205.0, 40.0))):
            y, p = yaw0 + math.radians(yaw), math.radians(pitch)
            view = Vector((math.cos(y) * math.cos(p), math.sin(y) * math.cos(p), math.sin(p)))
            cam.location = centre + view * (hi - lo).length * 4.0
            cam.rotation_mode = 'QUATERNION'
            cam.rotation_quaternion = (-view).to_track_quat('-Z', 'Y')
            scene.render.filepath = '%s.%d.png' % (path, k)
            assert bpy.ops.render.render(write_still=True) == {'FINISHED'}
            shots.append(scene.render.filepath)
        px = np.zeros((res, res * len(shots), 4), dtype=np.float32)
        for k, s in enumerate(shots):
            im = bpy.data.images.load(s)
            a = np.empty(res * res * 4, dtype=np.float32)
            im.pixels.foreach_get(a)
            px[:, k * res:(k + 1) * res] = a.reshape(res, res, 4)
            bpy.data.images.remove(im)
            os.remove(s)
        sheet = bpy.data.images.new('sheet', res * len(shots), res, alpha=False)
        sheet.pixels.foreach_set(px.ravel())
        sheet.filepath_raw = path
        sheet.file_format = 'PNG'
        sheet.save()


# How fine and how deep each slot's mottling is: (cells across the creature, depth).
MOTTLE = {'*': (18.0, 0.16), 'Skin': (26.0, 0.30), 'Belly': (20.0, 0.18), 'Horn': (40.0, 0.22), 'Plate': (30.0, 0.26),
          'Chitin': (34.0, 0.22), 'Wing': (60.0, 0.30), 'Glow': (10.0, 0.0), 'Eye': (10.0, 0.0), 'Sting': (10.0, 0.0)}
FACING = {'Creature_Skitter': (0, -1), 'Creature_Spitter': (0, -1), 'Creature_Razorwing': (1, 0), 'Creature_Gorehorn': (0, -1)}


# ---------------------------------------------------------------- the creatures
def arthro_leg(c, bones, r, seg=6, knee='Plate', spur=True):
    """A jointed leg on three bones: thigh, a plated knee, shank with spurs, a clawed foot."""
    b1, b2, b3 = bones
    p0, p1, p2, p3 = c.H(b1), c.T(b1), c.T(b2), c.T(b3)
    c.add(ball(p0, r * 1.25, b1, u=6, v=3), 'Chitin')
    c.add(loft([(p0, r * 0.95, b1), (lerp(p0, p1, 0.4), r * 1.25, b1), (p1, r * 0.85, b1)], seg=seg, smooth=False, round0=0.2, round1=0.2), 'Chitin')
    c.add(ball(p1, r * 1.12, b2, u=6, v=4), knee)
    c.add(loft([(p1, r * 0.80, b2), (lerp(p1, p2, 0.5), r * 0.86, b2), (p2, r * 0.58, b2)], seg=seg, smooth=False, round0=0.2, round1=0.2), 'Chitin')
    c.add(ball(p2, r * 0.74, b3, u=5, v=3), 'Chitin')
    mid = lerp(p2, p3, 0.55)
    c.add(loft([(p2, r * 0.56, b3), (mid, r * 0.42, b3)], seg=5, smooth=False, round0=0.2, round1=0.0), 'Chitin')
    c.add(loft([(mid, r * 0.40, b3), (lerp(mid, p3, 0.6), r * 0.26, b3), (p3, r * 0.05, b3)], seg=5, round0=0.0, round1=0.8), 'Horn')
    if spur:
        d = (p2 - p1).normalized()
        out = (lerp(p1, p2, 0.5) - c.H('Body' if 'Body' in c.arm.data.bones else b1))
        out.z = abs(out.z) + 0.6
        out.normalize()
        c.add(spike(lerp(p1, p2, 0.42), out + d * 0.5, r * 3.0, r * 0.46, b2, seg=4), 'Horn')


def skitter():
    c = Creature('Creature_Skitter', os.path.join(EASY, 'Spider.fbx'))
    # The front body: a dark carapace with a shield over it and the head under its brow.
    c.add(ball((0, 0.12, 0.84), (0.60, 0.80, 0.36), 'Thorax', u=14, v=8), 'Skin')
    c.add(ball((0, 0.24, 0.97), (0.47, 0.60, 0.31), 'Thorax', u=12, v=7), 'Plate')
    for s in (1, -1):                                   # the shield's rim spines
        for y, k in ((-0.05, 0.9), (0.30, 1.0), (0.62, 0.8)):
            c.add(spike((0.36 * s * k, y, 1.14), (0.7 * s, 0.25, 0.75), 0.26, 0.06, 'Thorax', seg=4), 'Horn')
    c.add(ball((0, -0.50, 0.80), (0.40, 0.36, 0.31), 'Head', u=12, v=7), 'Skin')
    for s in (1, -1):
        c.add(ball((0.15 * s, -0.80, 0.90), 0.090, 'Head', u=8, v=5), 'Eye')
        c.add(ball((0.29 * s, -0.67, 0.97), 0.064, 'Head', u=7, v=4), 'Eye')
        c.add(ball((0.11 * s, -0.65, 1.06), 0.046, 'Head', u=6, v=4), 'Eye')
        c.add(ball((0.34 * s, -0.46, 1.01), 0.046, 'Head', u=6, v=4), 'Eye')
        # Jaws and the fangs hooked under them.
        a, b = Vector((0.15 * s, -0.74, 0.72)), Vector((0.17 * s, -1.03, 0.47))
        c.add(loft([(a, 0.15, 'Head'), (b, 0.115, 'Head')], seg=7, round0=0.3, round1=0.5), 'Chitin')
        c.add(horn(b + Vector((0, 0, -0.04)), (0, -0.35, -1), (-0.55 * s, 0.4, -0.75), 0.50, 0.08, 'Head'), 'Horn')
        # Feelers.
        p0, p1, p2 = Vector((0.32 * s, -0.62, 0.70)), Vector((0.47 * s, -1.08, 0.66)), Vector((0.39 * s, -1.42, 0.34))
        c.add(loft([(p0, 0.08, 'Head'), (p1, 0.065, 'Head')], seg=6, smooth=False, round0=0.2, round1=0.4), 'Chitin')
        c.add(loft([(p1, 0.06, 'Head'), (p2, 0.02, 'Head')], seg=5, smooth=False, round0=0.3, round1=0.8), 'Chitin')
    c.add(ball((0, 0.80, 0.86), (0.24, 0.24, 0.21), 'Thorax', u=8, v=5), 'Chitin')
    # The abdomen: ribbed with plates, a spine on every rib, venom sacs shining through.
    ac, ar = Vector((0, 1.66, 1.02)), (0.76, 1.02, 0.64)
    c.add(ball(ac, ar, 'Abdomen', u=16, v=10), 'Skin')
    for i, y in enumerate((1.02, 1.36, 1.72, 2.08, 2.38)):
        k = math.sqrt(max(0.05, 1.0 - ((y - ac.y) / ar[1]) ** 2))
        rx, rz = ar[0] * k + 0.055, ar[2] * k + 0.035
        c.add(ball((0, y, ac.z + 0.05), (rx, rz, 0.15), 'Abdomen', axes=((1, 0, 0), (0, 0, 1), (0, 1, 0)), u=14, v=4), 'Plate')
        top = ac.z + 0.05 + rz
        c.add(spike((0, y, top - 0.05), (0, 0.5, 1), 0.30 + 0.34 * k, 0.085, 'Abdomen'), 'Horn')
        for s in (1, -1):
            c.add(spike((rx * 0.70 * s, y, ac.z + 0.05 + rz * 0.66), (0.8 * s, 0.3, 0.62), 0.16 + 0.22 * k, 0.06, 'Abdomen', seg=4), 'Horn')
    c.add(ball((0, 2.64, 1.02), (0.25, 0.20, 0.23), 'Abdomen', u=9, v=6), 'Glow')
    for s in (1, -1):
        c.add(ball((0.56 * s, 1.54, 1.30), (0.15, 0.13, 0.13), 'Abdomen', u=8, v=5), 'Glow')
        c.add(ball((0.55 * s, 1.90, 1.28), (0.15, 0.13, 0.13), 'Abdomen', u=8, v=5), 'Glow')
        c.add(spike((0.14 * s, 2.58, 0.78), (0.3 * s, 1, -0.45), 0.28, 0.07, 'Abdomen', seg=4), 'Chitin')
    for leg in ('FrontLeg', 'MidFrontLeg', 'MidBackLeg', 'BackLeg'):
        for sfx in ('.L', '.R'):
            arthro_leg(c, [leg + sfx, leg + '2' + sfx, leg + '3' + sfx], 0.115)
    return c


def razorwing():
    c = Creature('Creature_Razorwing', os.path.join(EASY, 'Wasp.fbx'))
    X, Y = Vector((1, 0, 0)), Vector((0, 1, 0))
    # Thorax under a humped shield.
    c.add(ball((0.42, 0.03, 2.66), (0.54, 0.43, 0.46), 'Thorax', u=14, v=8), 'Chitin')
    c.add(ball((0.34, 0.03, 2.86), (0.42, 0.37, 0.32), 'Thorax', u=12, v=7), 'Plate')
    for i, x in enumerate((0.62, 0.36, 0.10)):
        c.add(spike((x, 0.03, 3.12 - 0.03 * i), (-0.55, 0, 1), 0.42 + 0.10 * i, 0.075, 'Thorax'), 'Horn')
    c.add(ball((0.90, 0.03, 2.84), (0.22, 0.20, 0.20), 'Neck', u=8, v=5), 'Chitin')
    # The head: a marked face between two great eyes, mandibles, feelers.
    hd = (c.T('Head') - c.H('Head')).normalized()
    hu = frame(hd, Y)[0] * -1.0 if frame(hd, Y)[0].z < 0 else frame(hd, Y)[0]
    hc = Vector((1.30, 0.03, 2.80))
    c.add(ball(hc, (0.40, 0.38, 0.36), 'Head', axes=(hd, Y, hu), u=12, v=7), 'Skin')
    c.add(ball(hc + hu * 0.20 - hd * 0.05, (0.30, 0.30, 0.22), 'Head', axes=(hd, Y, hu), u=10, v=6), 'Chitin')
    for s in (1, -1):
        c.add(ball(hc + Y * (0.27 * s) + hu * 0.08 + hd * 0.10, (0.21, 0.13, 0.25), 'Head', axes=(hd, Y, hu), u=10, v=6), 'Eye')
        jaw = hc + hd * 0.34 + Y * (0.15 * s) - hu * 0.14
        c.add(horn(jaw, hd + Y * (0.5 * s) - hu * 0.2, hd * 0.4 - Y * (0.9 * s) - hu * 0.5, 0.62, 0.085, 'Head'), 'Horn')
        f0 = hc + hu * 0.30 + Y * (0.13 * s) + hd * 0.10
        f1 = f0 + hu * 0.42 + hd * 0.30 + Y * (0.16 * s)
        f2 = f1 + hd * 0.52 - hu * 0.10 + Y * (0.10 * s)
        c.add(loft([(f0, 0.045, 'Head'), (f1, 0.035, 'Head'), (f2, 0.014, 'Head')], seg=5, smooth=False, round0=0.2, round1=0.6), 'Chitin')
    # The abdomen, three bands curled under, each ringed in the wing's colour, and the sting.
    prev = Vector((0.20, 0.05, 2.42))
    c.add(loft([(prev, 0.13, 'Thorax'), (c.H('Abdomen'), 0.11, 'Abdomen')], seg=7, round0=0.3, round1=0.3), 'Chitin')
    for bone, along, across in (('Abdomen', 0.40, 0.36), ('Abdomen2', 0.50, 0.46), ('Abdomen3', 0.50, 0.37)):
        h, t = c.H(bone), c.T(bone)
        d = (t - h).normalized()
        side = frame(d, Y)[0]
        mid = lerp(h, t, 0.5)
        c.add(ball(mid, (along, across, across), bone, axes=(d, Y, side), u=12, v=8), 'Chitin')
        c.add(ball(mid - d * (along * 0.12), (across + 0.05, across + 0.05, along * 0.46), bone, axes=(Y, side, d), u=12, v=4), 'Skin')
        back = side if side.x < 0 else -side                     # the abdomen's back looks away from the head
        c.add(spike(mid + back * (across * 0.92), back + d * 0.3, 0.34, 0.07, bone, seg=4), 'Horn')
    h, t = c.H('Sting'), c.T('Sting')
    c.add(ball(h, (0.20, 0.20, 0.20), 'Abdomen3', u=9, v=6), 'Glow')
    c.add(horn(h, (t - h), Vector((1.0, 0, 0.75)), 1.25, 0.13, 'Sting', steps=7, hint=Y), 'Sting')
    # Wings: a long fore pair and a shorter hind pair, veined along the leading edge.
    def wings(s, L):
        h, t = c.H('Wing' + L), c.T('Wing' + L)
        d = (t - h).normalized()
        chord = (Vector((0.75, 0, 0.66)) - d * d.dot(Vector((0.75, 0, 0.66)))).normalized()
        nrm = d.cross(chord).normalized()
        for k, (length, width, drop, back) in enumerate(((1.20, 0.40, 0.0, 0.0), (0.84, 0.30, -0.36, 0.10))):
            root = h + chord * drop - d * back
            mid = root + d * length
            c.add(ball(mid + nrm * (0.03 * k), (length, width, 0.014), 'Wing' + L, axes=(d, chord, nrm), u=14, v=4), 'Wing')
            edge = root + chord * (width * 0.78)
            c.add(loft([(root, 0.045, 'Wing' + L), (edge + d * length * 0.9, 0.03, 'Wing' + L), (mid + d * length * 0.96, 0.012, 'Wing' + L)],
                       seg=4, smooth=False, round0=0.2, round1=0.5), 'Chitin')
    c.mirror(wings)
    for leg, r in (('TopLeg', 0.058), ('MidLeg', 0.062), ('BottomLeg', 0.066)):
        for sfx in ('.L', '.R'):
            arthro_leg(c, [leg + '1' + sfx, leg + '2' + sfx, leg + '3' + sfx], r, seg=5, spur=False)
    return c


def spitter():
    c = Creature('Creature_Spitter', os.path.join(EASY, 'Frog.fbx'))
    # One hide from rump to snout: wide and low, the skull broader than the neck.
    spine = [
        ((0, 1.36, 0.56), (0.30, 0.22, 0.22), 'Back'),
        ((0, 1.02, 0.66), (0.62, 0.40, 0.38), {'Back': 0.5, 'Hips': 0.5}),
        ((0, 0.55, 0.80), (0.80, 0.52, 0.52), 'Hips'),
        ((0, 0.05, 0.92), (0.86, 0.56, 0.60), 'Torso'),
        ((0, -0.45, 1.00), (0.80, 0.50, 0.58), {'Torso': 0.5, 'Shoulders': 0.5}),
        ((0, -0.80, 1.02), (0.70, 0.42, 0.50), 'Neck'),
        ((0, -1.12, 1.03), (0.72, 0.40, 0.44), 'Head'),
        ((0, -1.45, 0.97), (0.62, 0.30, 0.34), 'Head'),
        ((0, -1.70, 0.90), (0.40, 0.18, 0.20), 'Head'),
    ]
    c.add(loft(spine, seg=14, sq=2.3, resample=2, round0=0.5, round1=0.4), 'Skin')
    # Pale belly and the lower jaw.
    belly = [((0, 0.95, 0.50), (0.46, 0.20, 0.24), 'Hips'), ((0, 0.30, 0.52), (0.74, 0.26, 0.32), 'Torso'),
             ((0, -0.40, 0.62), (0.70, 0.26, 0.30), 'Shoulders'), ((0, -1.10, 0.80), (0.64, 0.20, 0.20), 'Head'),
             ((0, -1.62, 0.84), (0.42, 0.12, 0.12), 'Head')]
    c.add(loft(belly, seg=12, sq=2.3, resample=2, round0=0.5, round1=0.4), 'Belly')
    # The acid: a swollen throat sac, and blisters in two rows down the back.
    c.add(ball((0, -1.02, 0.60), (0.50, 0.46, 0.34), 'Neck', u=12, v=7), 'Glow')
    for s in (1, -1):
        for y, r, x, z in ((-0.42, 0.17, 0.36, 1.50), (0.05, 0.20, 0.42, 1.44), (0.52, 0.17, 0.38, 1.28), (0.94, 0.12, 0.28, 1.04)):
            c.add(ball((x * s, y, z), (r, r * 1.15, r * 0.8), 'Torso' if y < 0.4 else 'Hips', u=8, v=5), 'Glow')
    for y, l in ((-0.62, 0.30), (-0.20, 0.42), (0.26, 0.44), (0.70, 0.36), (1.06, 0.26)):
        z = 1.46 if y < 0.3 else (1.36 if y < 0.8 else 1.08)
        c.add(spike((0, y, z - 0.06), (0, 0.45, 1), l, 0.085, 'Torso' if y < 0.4 else 'Hips'), 'Horn')
    # Eyes on turrets under horned brows, a wide mouth with tusks at its corners.
    for s in (1, -1):
        c.add(ball((0.42 * s, -1.10, 1.36), (0.22, 0.24, 0.20), 'Head', u=10, v=6), 'Skin')
        c.add(ball((0.50 * s, -1.16, 1.40), (0.14, 0.16, 0.15), 'Head', u=9, v=6), 'Eye')
        c.add(ball((0.615 * s, -1.20, 1.41), (0.03, 0.10, 0.035), 'Head', u=6, v=4), 'Pupil')
        c.add(horn((0.36 * s, -1.02, 1.50), (0.35 * s, 0.3, 1), (0.3 * s, 1, 0.2), 0.62, 0.10, 'Head'), 'Horn')
        c.add(horn((0.30 * s, -1.30, 1.36), (0.2 * s, -0.2, 1), (0.15 * s, 0.9, 0.5), 0.30, 0.07, 'Head'), 'Horn')
        c.add(horn((0.52 * s, -1.50, 0.86), (0.5 * s, -0.8, -0.1), (0.1 * s, -0.3, 1), 0.46, 0.075, 'Head'), 'Horn')
        c.add(ball((0.13 * s, -1.80, 0.98), (0.045, 0.04, 0.03), 'Head', u=6, v=4), 'Pupil')
        for y, z, r in ((0.10, 0.98, 0.10), (-0.30, 0.90, 0.085), (0.52, 0.86, 0.09), (-0.05, 0.66, 0.075)):
            k = 0.80 if z > 0.8 else 0.74
            c.add(ball((k * s, y, z), (r * 0.8, r * 1.3, r * 1.1), 'Torso' if y < 0.4 else 'Hips', u=7, v=4), 'Skin')
    c.add(loft([((0.56, -1.56, 0.90), (0.03, 0.035), 'Head'), ((0.30, -1.76, 0.875), (0.03, 0.035), 'Head'), ((0, -1.85, 0.87), (0.03, 0.035), 'Head'),
                ((-0.30, -1.76, 0.875), (0.03, 0.035), 'Head'), ((-0.56, -1.56, 0.90), (0.03, 0.035), 'Head')], seg=5, round0=0.5, round1=0.5), 'Pupil')

    def legs(s, L):
        fl = 'FrontLeg.L' if s > 0 else 'FrontLeg.L.001'
        a, b, d = c.T(fl), c.T('FrontUpLeg' + L), c.T('FrontLowLeg' + L)
        c.add(loft([(c.H(fl) * 0.6 + a * 0.4, 0.26, fl), (a, 0.23, {fl: 0.5, 'FrontUpLeg' + L: 0.5}), (lerp(a, b, 0.5), 0.20, 'FrontUpLeg' + L),
                    (b, 0.16, {'FrontUpLeg' + L: 0.5, 'FrontLowLeg' + L: 0.5}), (lerp(b, d, 0.55), 0.14, 'FrontLowLeg' + L),
                    (d + Vector((0, 0, 0.10)), 0.11, 'FrontLowLeg' + L)], seg=9, resample=2), 'Skin')
        for ang, l in ((-40, 0.40), (0, 0.48), (40, 0.40)):
            t = math.radians(ang) * s
            dv = Vector((math.sin(t) * 0.9 + 0.25 * s, -math.cos(t), 0)).normalized()
            base = d + Vector((0, 0, 0.07))
            c.add(loft([(base, (0.07, 0.06), 'FrontLowLeg' + L), (base + dv * l + Vector((0, 0, -0.02)), (0.05, 0.035), 'FrontLowLeg' + L)], seg=6, round1=1.0), 'Skin')
            c.add(spike(base + dv * l + Vector((0, 0, -0.01)), dv + Vector((0, 0, -0.25)), 0.16, 0.035, 'FrontLowLeg' + L, seg=4), 'Horn')
        hip, knee, heel, toe = c.T('BackHip' + L), c.T('BackLeg' + L), c.T('BackUpLeg' + L), c.T('BackLowLeg' + L)
        c.add(loft([(lerp(c.H('BackHip' + L), hip, 0.5), 0.34, 'BackHip' + L), (lerp(hip, knee, 0.25), (0.33, 0.36), 'BackLeg' + L),
                    (lerp(hip, knee, 0.65), (0.27, 0.30), 'BackLeg' + L), (knee, 0.20, {'BackLeg' + L: 0.5, 'BackUpLeg' + L: 0.5}),
                    (lerp(knee, heel, 0.45), (0.19, 0.21), 'BackUpLeg' + L), (heel, 0.13, {'BackUpLeg' + L: 0.5, 'BackLowLeg' + L: 0.5}),
                    (lerp(heel, toe, 0.6), (0.12, 0.08), 'BackLowLeg' + L), (toe, (0.13, 0.06), 'BackLowLeg' + L)], seg=9, resample=2), 'Skin')
        fd = (toe - heel)
        fd.z = 0
        fd.normalize()
        for ang, l in ((-34, 0.44), (-8, 0.56), (20, 0.50)):
            t = math.radians(ang) * s
            dv = Vector((fd.x * math.cos(t) - fd.y * math.sin(t), fd.x * math.sin(t) + fd.y * math.cos(t), 0))
            c.add(loft([(toe, (0.065, 0.05), 'BackLowLeg' + L), (toe + dv * l, (0.05, 0.03), 'BackLowLeg' + L)], seg=6, round1=1.0), 'Skin')
            c.add(spike(toe + dv * l, dv + Vector((0, 0, -0.2)), 0.15, 0.03, 'BackLowLeg' + L, seg=4), 'Horn')
    c.mirror(legs)
    return c


def gorehorn():
    c = Creature('Creature_Gorehorn', os.path.join(FARM, 'Cow.fbx'))
    X = Vector((1, 0, 0))
    # The barrel: deep in the chest, a bison's hump over the shoulders, falling to the rump.
    trunk = [
        ((0, 3.20, 3.30), (0.60, 0.70, 0.80), 'Back'),
        ((0, 2.55, 3.25), (1.12, 1.25, 1.20), 'Back'),
        ((0, 1.60, 3.20), (1.28, 1.30, 1.36), 'Hips'),
        ((0, 0.50, 3.15), (1.34, 1.30, 1.44), 'Hips'),
        ((0, -0.70, 3.15), (1.36, 1.50, 1.52), 'Torso'),
        ((0, -1.70, 3.20), (1.36, 2.00, 1.62), {'Torso': 0.5, 'Shoulders': 0.5}),
        ((0, -2.50, 3.40), (1.20, 1.80, 1.55), 'Shoulders'),
        ((0, -3.10, 3.80), (0.95, 1.20, 1.25), {'Shoulders': 0.5, 'Neck': 0.5}),
        ((0, -3.65, 4.20), (0.78, 0.85, 0.95), 'Neck'),
    ]
    c.add(loft(trunk, seg=14, sq=2.5, resample=2, round0=0.6, round1=0.3), 'Skin')
    # Head: a heavy skull dropped from the neck to a broad dark muzzle.
    hh, ht = c.H('Head'), c.T('Head')
    hd = (ht - hh).normalized()
    hup = hd.cross(X).normalized()
    if hup.z < 0:
        hup = -hup
    skull = [(hh - hd * 0.40, (0.80, 0.82, 0.74), {'Neck': 0.5, 'Head': 0.5}), (lerp(hh, ht, 0.30), (0.84, 0.76, 0.70), 'Head'),
             (lerp(hh, ht, 0.66), (0.66, 0.56, 0.54), 'Head'), (lerp(hh, ht, 0.96), (0.54, 0.44, 0.42), 'Head')]
    c.add(loft(skull, seg=12, sq=2.4, resample=2, round0=0.4, round1=0.2), 'Skin')
    c.add(ball(lerp(hh, ht, 1.07), (0.53, 0.28, 0.39), 'Head', axes=(X, hd, hup), u=10, v=6), 'Snout')

    def at(t, side, up):                                 # a point on the head: along it, out to a side, above its line
        return lerp(hh, ht, t) + Vector((side, 0, 0)) + hup * up

    for s in (1, -1):
        c.add(ball(at(0.32, 0.74 * s, 0.24), (0.11, 0.17, 0.12), 'Head', axes=(X, hd, hup), u=7, v=5), 'Eye')
        c.add(ball(at(1.12, 0.21 * s, 0.18), (0.09, 0.05, 0.07), 'Head', u=6, v=4), 'Dark')
        # Horns swept out and forward; tusks from the jaw, forward and up: the silhouette.
        c.add(horn(at(0.10, 0.62 * s, 0.52), (0.9 * s, 0.1, 0.5), (0.35 * s, -1, 0.45), 2.7, 0.31, 'Head', steps=8, seg=7), 'Horn')
        c.add(horn(at(0.74, 0.47 * s, -0.33), (0.45 * s, -1, -0.25), (0.12 * s, -0.45, 1), 2.8, 0.29, 'Head', steps=8, seg=7), 'Horn')
        c.add(ball(at(0.74, 0.49 * s, -0.33), (0.31, 0.35, 0.29), 'Head', u=8, v=5), 'Dark')
    # A bone boss over the brow, a plate down the nose, a spiked crest.
    c.add(ball(at(0.22, 0, 0.64), (0.80, 0.78, 0.26), 'Head', axes=(X, hd, hup), u=12, v=6), 'Plate')
    c.add(ball(at(0.64, 0, 0.47), (0.48, 0.50, 0.16), 'Head', axes=(X, hd, hup), u=10, v=5), 'Plate')
    for s in (-1, 0, 1):
        c.add(spike(at(0.12, 0.38 * s, 0.80), hup + Vector((0.3 * s, 0.35, 0)), 0.70, 0.14, 'Head'), 'Horn')
    # Dewlap under the neck.
    c.add(loft([((0, -3.70, 3.55), (0.22, 0.30), 'Neck'), ((0, -3.10, 2.70), (0.30, 0.50), 'Shoulders'), ((0, -2.40, 1.90), (0.34, 0.45), 'Torso'),
                ((0, -1.70, 1.62), (0.26, 0.25), 'Torso')], seg=8, resample=2), 'Skin')
    # Bone shields: saddle plates lapping down the back, each with its spine and a hook at either
    # rim; a great shield over each shoulder and one on each haunch.
    saddle = [(-3.35, 5.00, 'Neck', 0.80, 0.7), (-2.65, 5.20, 'Shoulders', 1.12, 1.1), (-1.85, 5.22, 'Shoulders', 1.30, 1.5), (-1.00, 4.86, 'Torso', 1.34, 1.2),
              (-0.15, 4.56, 'Torso', 1.32, 0.9), (0.70, 4.46, 'Hips', 1.30, 0.8), (1.55, 4.50, 'Hips', 1.26, 0.7), (2.35, 4.48, 'Back', 1.14, 0.7), (3.00, 4.15, 'Back', 0.80, 0.5)]
    tilt = Vector((0, 1, 0.16)).normalized()
    upv = Vector((0, -tilt.z, tilt.y))
    for i, (y, top, bone, w, sp) in enumerate(saddle):
        zc = top - 0.55
        c.add(ball((0, y, zc), (w + 0.10, 0.54, 0.70), bone, axes=(X, tilt, upv), u=12, v=5), 'Plate')
        c.add(spike((0, y + 0.10, top + 0.02), upv + tilt * 0.5, sp, 0.13 + 0.07 * sp, bone, seg=6), 'Horn')
        if 0 < i < 8:
            for s in (1, -1):
                c.add(spike(((w + 0.02) * s, y, zc + 0.05), (1 * s, 0.25, 0.30), 0.52, 0.12, bone, seg=4), 'Horn')
    for s in (1, -1):
        c.add(ball((1.30 * s, -2.05, 2.95), (0.30, 0.88, 0.98), 'Shoulders', axes=(Vector((1, 0, 0.22 * s)), Vector((0, 1, 0)), Vector((-0.22 * s, 0, 1))), u=12, v=6), 'Plate')
        c.add(spike((1.52 * s, -2.20, 3.10), (1 * s, -0.35, 0.15), 0.95, 0.19, 'Shoulders', seg=6), 'Horn')
        c.add(ball((1.26 * s, 2.25, 3.05), (0.26, 0.80, 0.86), 'Back', u=12, v=6), 'Plate')
        c.add(spike((1.46 * s, 2.35, 3.15), (1 * s, 0.35, 0.2), 0.70, 0.15, 'Back', seg=5), 'Horn')

    def legs(s, L):
        for fr in ('Front', 'Back'):
            sh, el, ft = c.T(fr + 'Leg' + L), c.T(fr + 'UpLeg' + L), c.T(fr + 'LowLeg' + L)
            top = sh + Vector((-0.20 * s, 0, 0.30))
            big = 0.66 if fr == 'Front' else 0.72
            fwd = -1 if fr == 'Front' else 1
            rings = [(top, (big * 0.9, big), fr + 'Leg' + L), (lerp(sh, el, 0.30), (big * 0.8, big * 0.95), fr + 'UpLeg' + L),
                     (lerp(sh, el, 0.75), (0.44, 0.52), fr + 'UpLeg' + L), (el, (0.34, 0.38), {fr + 'UpLeg' + L: 0.5, fr + 'LowLeg' + L: 0.5}),
                     (lerp(el, ft, 0.40), (0.31, 0.35), fr + 'LowLeg' + L), (lerp(el, ft, 0.80), (0.30, 0.33), fr + 'LowLeg' + L)]
            c.add(loft(rings, seg=10, sq=2.3, resample=2, round0=0.5, round1=0.2), 'Skin')
            c.add(loft([(lerp(el, ft, 0.74), (0.34, 0.38), fr + 'LowLeg' + L), (ft + Vector((0, -0.05, 0.02)), (0.43, 0.50), fr + 'LowLeg' + L)],
                       seg=8, round0=0.3, round1=0.0), 'Dark')
            c.add(ball(el + Vector((0, 0.14 * fwd, 0.05)), (0.37, 0.34, 0.42), fr + 'LowLeg' + L, u=8, v=5), 'Plate')
            c.add(spike(el + Vector((0.05 * s, 0.36 * fwd, 0.12)), (0.2 * s, fwd, 0.5), 0.46, 0.11, fr + 'LowLeg' + L, seg=4), 'Horn')
    c.mirror(legs)
    # Tail to a spiked club.
    tail = [(c.H('Tail1') + Vector((0, -0.5, -0.5)), 0.26, 'Back'), (c.H('Tail1'), 0.22, 'Tail1'), (c.T('Tail1'), 0.17, {'Tail1': 0.5, 'Tail2': 0.5}),
            (c.T('Tail2'), 0.14, {'Tail2': 0.5, 'Tail3': 0.5}), (c.T('Tail3'), 0.12, {'Tail3': 0.5, 'Tail4': 0.5}), (c.T('Tail4') + Vector((0, 0, 0.2)), 0.11, 'Tail4')]
    c.add(loft(tail, seg=7, resample=2), 'Skin')
    tt = c.T('Tail4')
    c.add(ball(tt, (0.36, 0.36, 0.42), 'Tail4', u=9, v=6), 'Plate')
    for k in range(6):
        a = 2 * math.pi * k / 6
        d = Vector((math.cos(a), math.sin(a), -0.15))
        c.add(spike(tt + d.normalized() * 0.27, d, 0.46, 0.10, 'Tail4', seg=4), 'Horn')
    return c


CREATURES = {'Creature_Skitter': skitter, 'Creature_Spitter': spitter, 'Creature_Razorwing': razorwing, 'Creature_Gorehorn': gorehorn}


def _encode(v):
    """Linear to sRGB, as the PNG stores it (Unity imports the sheet as sRGB)."""
    v = np.asarray(v, dtype=np.float32)
    return np.where(v <= 0.0031308, v * 12.92, 1.055 * np.power(np.maximum(v, 1e-6), 1 / 2.4) - 0.055)


def _read_sheet(path, size):
    """A sheet's stored values, or None when there is none there or it is another size."""
    if not os.path.exists(path):
        return None
    old = bpy.data.images.load(path)
    old.colorspace_settings.name = 'Non-Color'
    px = None
    if old.size[0] == size and old.size[1] == size:
        a = np.empty(size * size * 4, dtype=np.float32)
        old.pixels.foreach_get(a)
        px = a.reshape(size, size, 4)[:, :, 0].copy()
    bpy.data.images.remove(old)
    return px


def write_sheet(path, tiles):
    """The four quarters into one sRGB PNG. A quarter not rebuilt keeps what the file there has, else what
    the game's own sheet has (one NAME exported into an empty staging folder)."""
    size = TILE * 2
    px = None
    if len(tiles) < len(QUARTER):
        for src in (path, os.path.join(FAUNA, SHEET)):
            px = _read_sheet(src, size)
            if px is not None:
                break
        if px is None:
            print('WARNING: no %d px sheet to take the other quarters from: they are left plain' % size)
    if px is None:
        px = np.full((size, size), float(_encode(DETAIL_MEAN)), dtype=np.float32)
    for name, tile in tiles.items():
        qx, qy = QUARTER[name]
        px[qy * TILE:(qy + 1) * TILE, qx * TILE:(qx + 1) * TILE] = _encode(tile)
    img = bpy.data.images.new('sheet', size, size, alpha=False)
    img.colorspace_settings.name = 'Non-Color'
    rgba = np.repeat(px[:, :, None], 4, axis=2).astype(np.float32)
    rgba[:, :, 3] = 1.0
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw = path
    img.file_format = 'PNG'
    img.save()


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    names = {n.split('_')[1].upper(): n for n in CREATURES}
    usage = 'usage: -- preview <dir> [NAME ...] [--pose Clip:0.4]  |  -- export [<dir>] [NAME ...]   (NAME: %s)' % ', '.join(names)
    if not argv or argv[0] not in ('preview', 'export'):
        sys.exit(usage)
    mode, rest = argv[0], [a for a in argv[1:] if a != '--no-hide']
    pose = None
    if '--pose' in rest:
        k = rest.index('--pose')
        clip, at = rest[k + 1].split(':')
        pose = (clip, float(at))
        del rest[k:k + 2]
    out_dir = None
    if rest and rest[0].upper() not in names:
        # A folder is written as a path or exists already: a mistyped NAME must not become one.
        if os.sep not in rest[0] and not os.path.isdir(rest[0]):
            sys.exit('%r is neither a creature nor a folder (write a new folder with a /)\n%s' % (rest[0], usage))
        out_dir = rest.pop(0)
    bad = [n for n in rest if n.upper() not in names]
    if bad:
        sys.exit('unknown creature %s\n%s' % (', '.join(bad), usage))
    if out_dir is None:
        if mode == 'preview':
            sys.exit('preview needs a folder (outside Assets/)\n' + usage)       # never PNGs into Art/Fauna
        out_dir = FAUNA
    only = {names[n.upper()] for n in rest}
    os.makedirs(out_dir, exist_ok=True)
    tiles = {}
    for name, fn in CREATURES.items():
        if only and name not in only:
            continue
        c = fn()
        c.assemble()
        c.unwrap()
        tile = c.bake(24 if mode == 'preview' else 128)
        if mode == 'preview':
            if pose:
                c.pose(*pose)
            c.preview(tile, os.path.join(out_dir, name + ('_%s%02d' % (pose[0], round(pose[1] * 100)) if pose else '') + '.png'))
        else:
            c.plain_materials()
            c.to_quarter()
            c.skin()
            c.export(os.path.join(out_dir, name + '.fbx'))
            tiles[name] = tile
        print('%-20s %6d tris  slots %s' % (name, c.tris, ', '.join(c.slots)))
    if tiles:
        write_sheet(os.path.join(out_dir, SHEET), tiles)
        print('wrote', os.path.join(out_dir, SHEET))


if __name__ == '__main__':
    main()
