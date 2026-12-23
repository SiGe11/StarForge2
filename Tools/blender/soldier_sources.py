"""soldier_sources.py -- motion from other skeletons, on the soldier's rig (build_soldier_rig.py).

KayKit's clips copy over bone for bone (the soldier stands on KayKit's skeleton). These do not:

    UniversalClip   Quaternius, Universal Animation Library (CC0): a glTF on Rigify's deform bones
    StyleGait       Ian Mason, 100STYLE (CC BY 4.0): BVH motion capture, one cycle cut out of a take

Both sources rest in a T facing the way the soldier's rig does, so a bone's turn away from its own
rest, in the armature's space, is the same turn on ours, whatever its axes. Fetch: Tools/fetch_assets.py --mocap.
"""
import csv
import math
import os

import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
UAL = os.path.join(ROOT, 'Art', 'Source', 'quaternius', 'Universal_Animation_Library', 'Animation Library[Standard]',
                   'Godot', 'AnimationLibrary_Godot_Standard.glb')
STYLE = os.path.join(ROOT, 'Art', 'Source', 'mocap', '100STYLE_Crouched')

UAL_BONES = {'hips': 'DEF-hips', 'spine': 'DEF-spine.001', 'chest': 'DEF-spine.003', 'head': 'DEF-head'}
for _n, _s in (('l', 'L'), ('r', 'R')):
    UAL_BONES.update({'upperarm.' + _n: 'DEF-upper_arm.' + _s, 'lowerarm.' + _n: 'DEF-forearm.' + _s, 'hand.' + _n: 'DEF-hand.' + _s,
                      'upperleg.' + _n: 'DEF-thigh.' + _s, 'lowerleg.' + _n: 'DEF-shin.' + _s, 'foot.' + _n: 'DEF-foot.' + _s, 'toes.' + _n: 'DEF-toe.' + _s})


def local_pose(rest, turns, hips_at):
    """Our pose from each bone's turn away from rest (armature space) and where the hips' joint is.
    A bone the source has not keeps its parent's turn."""
    world, pose = {}, {}
    for name, (m, parent) in rest.items():
        up = world[parent] if parent else Quaternion()
        t = turns.get(name, up)
        world[name] = t
        bq = m.to_quaternion()
        pose[name] = ((up @ bq).inverted() @ (t @ bq), Vector())
    m, parent = rest['hips']
    base = rest[parent][0] @ (rest[parent][0].inverted() @ m) if parent else m
    pose['hips'] = (pose['hips'][0], m.to_3x3().inverted() @ (hips_at - base.to_translation()))
    return pose


class UniversalClip:
    """One action of the Universal Animation Library, read at any time as a pose of our rig."""
    arm = None

    @classmethod
    def load(cls):
        before = set(bpy.data.actions)
        assert bpy.ops.import_scene.gltf(filepath=UAL) == {'FINISHED'}, UAL
        cls.arm = next(o for o in bpy.context.selected_objects if o.type == 'ARMATURE')
        cls.actions = {a.name: a for a in bpy.data.actions if a not in before}
        for o in [o for o in bpy.context.selected_objects if o is not cls.arm]:
            bpy.data.objects.remove(o, do_unlink=True)
        # The rest pose is Rigify's A; the library's own T is what stands as ours does.
        cls.rest = cls.sample(next(a for n, a in cls.actions.items() if 'TPose' in n), 0.0)

    @classmethod
    def unload(cls):
        for a in cls.actions.values():
            bpy.data.actions.remove(a)
        bpy.data.objects.remove(cls.arm, do_unlink=True)

    @classmethod
    def sample(cls, action, u):
        cls.arm.animation_data_create()
        cls.arm.animation_data.action = action
        cls.arm.animation_data.action_slot = action.slots[0]
        a, b = action.frame_range
        f = a + (b - a) * u
        bpy.context.scene.frame_set(int(f), subframe=f - int(f))
        w = cls.arm.matrix_world
        return {ours: (w @ cls.arm.pose.bones[theirs].matrix) for ours, theirs in UAL_BONES.items()}

    def __init__(self, name, rest, step=1.0 / 48.0):
        act = next(a for n, a in self.actions.items() if n.split('.')[0] == name)
        a, b = act.frame_range
        self.seconds = (b - a) / bpy.context.scene.render.fps
        n = max(2, int(round(self.seconds * 24)))
        scale = rest['upperleg.l'][0].to_translation().z / self.rest['upperleg.l'].to_translation().z
        self.poses = []
        for i in range(n + 1):
            P = self.sample(act, i / n)
            turns = {k: (m.to_quaternion() @ self.rest[k].to_quaternion().inverted()) for k, m in P.items()}
            h = P['hips'].to_translation() - self.rest['hips'].to_translation()
            self.poses.append(local_pose(rest, turns, rest['hips'][0].to_translation() + h * scale))

    def pose(self, u):
        x = max(0.0, min(1.0, u)) * (len(self.poses) - 1)
        i = min(int(x), len(self.poses) - 2)
        a, b = self.poses[i], self.poses[i + 1]
        return {k: (a[k][0].slerp(b[k][0], x - i), a[k][1].lerp(b[k][1], x - i)) for k in a}


# ------------------------------------------------------------ 100STYLE
# BVH (y up, facing +z, his left +x) to the rig's Blender space (z up, facing -y, his left +x).
YUP = Matrix(((1, 0, 0), (0, 0, -1), (0, 1, 0)))
LEGS = ('Hips', 'LeftHip', 'LeftKnee', 'LeftAnkle', 'RightHip', 'RightKnee', 'RightAnkle')


class Take:
    """A 100STYLE file between its cut marks: joint places (m) and turns, 60 a second."""
    cache = {}

    def __new__(cls, code):
        if code not in cls.cache:
            cls.cache[code] = t = super().__new__(cls)
            t.read(code)
        return cls.cache[code]

    def read(self, code):
        with open(os.path.join(STYLE, 'Frame_Cuts.csv')) as f:
            cut = next(r for r in csv.DictReader(f) if r['STYLE_NAME'] == 'Crouched')
        head, motion = open(os.path.join(STYLE, 'Crouched_%s.bvh' % code)).read().split('MOTION')
        self.joints, stack, order = {}, [], []
        name = None
        for line in head.split('\n'):
            w = line.split()
            if not w:
                continue
            if w[0] in ('ROOT', 'JOINT'):
                name = w[1]
                order.append(name)
                self.joints[name] = [None, stack[-1] if stack else None]
            elif w[0] == 'End':
                name = None
            elif w[0] == '{':
                stack.append(name if name else '_end')
            elif w[0] == '}':
                stack.pop()
            elif w[0] == 'OFFSET' and name:
                self.joints[name][0] = Vector([float(x) for x in w[1:4]]) * 0.01
        rows = motion.strip().split('\n')[2:]
        self.data = np.array([[float(x) for x in r.split()] for r in rows[int(cut[code + '_START']):int(cut[code + '_STOP'])]])
        # Hips and legs of every frame at once (numpy: a take is 4,000 frames).
        def about(axis, deg):
            c, si = np.cos(np.radians(deg)), np.sin(np.radians(deg))
            m = np.zeros((len(deg), 3, 3))
            a, b = (axis + 1) % 3, (axis + 2) % 3
            m[:, axis, axis] = 1.0
            m[:, a, a] = m[:, b, b] = c
            m[:, b, a], m[:, a, b] = si, -si
            return m
        flip = np.array(YUP)
        world, self.places, self.turns = {}, {}, {}
        for k, name in enumerate(order):
            if name not in LEGS:
                continue
            off, parent = self.joints[name]
            c = self.data[:, 3 + 3 * k:6 + 3 * k]
            r = about(1, c[:, 0]) @ about(0, c[:, 1]) @ about(2, c[:, 2])
            if parent:
                pp, pr = world[parent]
                world[name] = (pp + pr @ np.array(off), pr @ r)
            else:
                world[name] = (self.data[:, :3] * 0.01, r)
            self.places[name] = world[name][0] @ flip.T
            self.turns[name] = flip @ world[name][1] @ flip.T
        self.kept = {}

    def frame(self, i):
        """Joint -> (place, turn from the T), the rig's space."""
        if i not in self.kept:
            self.kept[i] = {n: (Vector(self.places[n][i]), Matrix(self.turns[n][i]).to_quaternion()) for n in self.places}
        return self.kept[i]


class StyleGait:
    """One cycle of a take's legs, going one way. `way`: degrees he travels, 0 ahead, 90 to his left, 180 back.
    The cycle starts as the left foot is set down. Gives hips and feet; the stride is stretched by the caller."""

    def __init__(self, code, way):
        t = Take(code)
        n = len(t.data)
        self.way = way
        lz = t.places['LeftAnkle'][:, 2]
        hip = t.places['Hips'][:, :2]
        # The left foot's lift, smoothed; a cycle runs from one of its set-downs to the next.
        k = np.ones(7) / 7.0
        s = np.convolve(lz, k, 'same')
        level = np.percentile(s, 30) + 0.3 * (np.percentile(s, 97) - np.percentile(s, 30))
        down = [i for i in range(8, n - 8) if s[i - 1] > level >= s[i]]
        best = None
        for a, b in zip(down, down[1:]):
            if not 30 <= b - a <= 100:
                continue
            go = Vector(hip[b] - hip[a])
            pace = go.length * 60.0 / (b - a)
            A, B, M = t.frame(a), t.frame(b), t.frame((a + b) // 2)
            fwd = (M['Hips'][1] @ Vector((0.0, -1.0, 0.0))).to_2d()
            turn = math.degrees(math.atan2(fwd.x * go.y - fwd.y * go.x, fwd.dot(go)))
            off = abs((turn - way + 180.0) % 360.0 - 180.0)
            if off > 25.0:
                continue
            seam = sum(math.degrees(A[j][1].rotation_difference(B[j][1]).angle) for j in ('Hips', 'LeftHip', 'RightHip', 'LeftKnee', 'RightKnee', 'LeftAnkle', 'RightAnkle'))
            cost = seam - 60.0 * pace        # steady, and brisk: the game's crouch is a quick one
            if best is None or cost < best[0]:
                best = (cost, a, b, go, pace, turn, seam)
        assert best, 'no cycle of %s goes %.0f degrees' % (code, way)
        _, self.a, self.b, go, self.pace, self.turn, self.seam = best
        self.take, self.code = t, code
        self.leg = sum(t.joints[j][0].length for j in ('LeftKnee', 'LeftAnkle'))
        want = Vector((math.sin(math.radians(way)), -math.cos(math.radians(way))))
        self.square = Quaternion((0.0, 0.0, 1.0), math.atan2(go.x * want.y - go.y * want.x, go.dot(want)))
        self.go = go
        self.floor = {n_: float(np.percentile(t.places[n_][self.a:self.b, 2], 5)) for n_ in ('LeftAnkle', 'RightAnkle')}
        self.hips_z = float(np.mean(t.places['Hips'][self.a:self.b, 2]))

    def raw(self, u):
        x = self.a + (self.b - self.a) * u
        i = int(x)
        A, B = self.take.frame(i), self.take.frame(min(i + 1, len(self.take.data) - 1))
        at = self.take.places['Hips'][self.a]
        start = Vector((at[0], at[1], 0.0)) + Vector((self.go.x, self.go.y, 0.0)) * u
        return {j: (self.square @ (A[j][0].lerp(B[j][0], x - i) - start), self.square @ A[j][1].slerp(B[j][1], x - i)) for j in A}

    def at(self, u):
        """Joint -> (place against a point that goes with him, turn), closed into a loop: what the ends
        differ by is paid back evenly over the cycle."""
        u %= 1.0
        P, A, B = self.raw(u), self.raw(0.0), self.raw(1.0)
        out = {}
        for j, (p, q) in P.items():
            back = A[j][1] @ B[j][1].inverted()
            fix = Quaternion().slerp(back if u >= 0.5 else back.inverted(), abs(u - 0.5))
            out[j] = (p + (A[j][0] - B[j][0]) * (u - 0.5), fix @ q)
        return out
