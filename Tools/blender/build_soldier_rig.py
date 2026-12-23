"""build_soldier_rig.py -- a skeleton under the Trooper, with KayKit's clips on it.

    Blender --background --factory-startup --python Tools/blender/build_soldier_rig.py -- preview <png> [front|side]
    Blender --background --factory-startup --python Tools/blender/build_soldier_rig.py -- export <out_dir>
    Blender --background --factory-startup --python Tools/blender/build_soldier_rig.py -- check

The soldier stays the model build_models.py makes: its parts are bound rigidly, each to
one bone, so armour plates never stretch and a vertex costs one bone. The skeleton is
KayKit's Rig_Medium with its bones moved to the Trooper's proportions and their directions
and rolls left alone, so a clip's local rotations apply as they are; only the hips' travel
is scaled, by the difference in leg length. The arms are modelled hanging and the rig's
rest pose is KayKit's T, so the arm parts are turned into the T for binding.

KayKit gives the legs, hips and trunk. Its mannequin's arms suit a huge head on short
limbs, so the upper body is ours: a Hold says where the rifle sits against the chest and
where it points, and the arms are solved each frame to reach it (or to where the source's
hands are, scaled to this wider chest, for a hand that is not on the rifle). The rifle is
its own bone under the chest, keyed in every clip, so it can change hands.

Space: export_fbx writes a game point (x, y, z) to Blender as (x, z, y). Here the parts
then turn 180 degrees about Blender's Z, to (-x, -z, y): KayKit's own orientation (facing
-Y), which the FBX writer with no space baking takes to Unity's +Z forward.

The wounded and the drag (DragWalk, FallWounded, WoundedLie, WoundedDragged, WoundedCrawl) are written
out whole further down (KayKit has neither): `check` prints their numbers after the old clips' (the
collar's point, the dragged man's root-to-collar distance, the gaits' speed over the ground).

The crouched gaits, the steps back and aside, and one of the falls come from other skeletons
(soldier_sources.py: 100STYLE, CC BY 4.0; Universal Animation Library, CC0). A man's upper body may
aim over them: the *Aim clips are his whole body in the same step, and the game plays their trunk and
arms alone over the legs (SoldierRigBuilder's layers), so they are baked against the very hips they ride.

Sources: Art/Source/kaykit (KayKit Character Animations, CC0), Art/Source/mocap, Art/Source/quaternius
(Tools/fetch_assets.py).
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy
import bmesh
from mathutils import Matrix, Quaternion, Vector

import build_models as B
import build_roster as R
import export_fbx as X
import soldier_sources as F
from sf_model import box, sphere

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
KAYKIT = os.path.join(ROOT, 'Art', 'Source', 'kaykit', 'KayKit_Character_Animations',
                      'KayKit_Character_Animations_1.1', 'Animations', 'gltf', 'Rig_Medium')
PACKS = ('General', 'MovementBasic', 'MovementAdvanced', 'CombatRanged', 'CombatMelee', 'Simulation')
FPS = 24

LOWER = ('root', 'hips', 'upperleg.l', 'lowerleg.l', 'foot.l', 'toes.l',
         'upperleg.r', 'lowerleg.r', 'foot.r', 'toes.r')
UPPER = ('spine', 'chest', 'head', 'upperarm.l', 'lowerarm.l', 'wrist.l', 'hand.l',
         'upperarm.r', 'lowerarm.r', 'wrist.r', 'hand.r')
BONES = LOWER + UPPER

# How much further the Trooper's hips travel than KayKit's: joint heights 0.80 and 0.519.
LEG_RATIO = 0.80 / 0.519

# Where the arms are modelled, game space (x on the right): shoulder, elbow, wrist.
SHOULDER = (0.47, 1.40, 0.00)
ELBOW = (0.47, 1.07, 0.05)
WRIST = (0.45, 0.90, 0.22)
# The forearm is drawn out along its own block at binding: modelled short, it could not reach a rifle held in
# front of the chest from these shoulders.
FOREARM_STRETCH = 1.8
FOREARM = 0.40                 # elbow to hand
# Where each side arm hangs, game space. Which clips have it in his right hand; a grenade leaves it
# partway through the throw (u), and the world's throw lets go at about the same moment.
SIDE_ARMS = {'Pistol': (0.31, 1.03, 0.16), 'Knife': (-0.17, 1.36, 0.23), 'Grenade': (0.0, 1.30, 0.0)}
IN_HAND = {'Stab': 'Knife', 'Throw': 'Grenade', 'PistolAim': 'Pistol', 'PistolFire': 'Pistol',
           'CrouchPistol': 'Pistol', 'RunPistol': 'Pistol', 'MovePistol': 'Pistol', 'MovePistolFire': 'Pistol',
           'LowPistol': 'Pistol', 'LowPistolFire': 'Pistol'}
THROW_RELEASE = 0.42
# The pistol held out, against the chest but level whatever the trunk does (right, up, forward).
PISTOL_AT = (0.36, 0.24, 0.70)
# The top of the forearm's block as modelled, which goes on the elbow (game space).
FOREARM_TOP = (0.45, 1.105, 0.16)
# The rifle, game space: the point that goes in the right hand; the left hand's, ahead of it.
GRIP = (0.30, 1.12, 0.22)
FOREGRIP = (0.30, 1.10, 0.46)
# Where a free hand goes, against the source's, relative to the chest: across, forward, up.
HAND_SCALE = (1.35, 1.7, 1.5)
# From this share of an arm's length the reach is eased toward straight, not cut off there: at
# a hard limit the elbow snaps straight in one frame when the hand passes it.
SOFT_REACH = 0.88
# Which way the elbows hang when the hands are on the rifle (right, up, forward).
POLE = {'r': (0.7, -1.0, -0.2), 'l': (-0.8, -1.0, -0.2)}
POLE_LEAN = 0.08


def g2b(p):
    """A game point in the rig's Blender space."""
    return Vector((-p[0], -p[2], p[1]))


def bone_heads():
    """Each bone's head in the Trooper, game space (x on the right; .l is x < 0). The arm
    bones are laid out from the shoulder, in the T."""
    h = {'root': (0, 0, 0), 'hips': (0, 0.64, 0), 'spine': (0, 0.94, 0),
         'chest': (0, 1.18, -0.01), 'head': (0, 1.64, 0)}
    for n, s in (('l', -1), ('r', 1)):
        h['upperleg.' + n] = (0.27 * s, 0.80, 0.00)
        h['lowerleg.' + n] = (0.27 * s, 0.40, 0.00)
        h['foot.' + n] = (0.27 * s, 0.13, 0.02)
        h['toes.' + n] = (0.27 * s, 0.04, 0.20)
    return h


# ------------------------------------------------------------ the rifle's holds
def hold(grip=(0.14, 0.0, 0.30), yaw=0.0, pitch=0.0, follow=1.0, twist=0.0, right='grip', left='fore'):
    """`grip`: right hand's place on the rifle against the chest (right, up, forward), or
    'hand.r' to go where the source's right hand goes. `yaw`/`pitch`: where it points,
    degrees right and up. `follow`: how much it sways with the chest (0 stays level on the
    target). `twist`: degrees the trunk turns toward the rifle, the head staying ahead.
    `right`/`left`: 'grip', 'fore' or 'mapped' (the source's hand, scaled)."""
    return dict(grip=grip, yaw=yaw, pitch=pitch, follow=follow, twist=twist, right=right, left=left)


READY = hold((0.00, -0.08, 0.26), yaw=-26, pitch=-20, twist=20)
# Bent forward the chest takes the rifle with it: most of that is left out, or it digs the ground.
LOW_READY = hold((0.08, -0.04, 0.32), yaw=-22, pitch=-10, follow=0.3, twist=18)
PORT = hold((0.18, -0.06, 0.28), yaw=-46, pitch=18, twist=6)
AIM = hold((0.08, 0.10, 0.34), follow=0.0, twist=36)
CRAWL = hold('hand.r', pitch=-4, follow=0.0, left='mapped')
PRONE = hold((0.06, 0.30, 0.12), follow=0.0, twist=0.0)
CARRY = hold((-0.34, -0.42, 0.16), yaw=-24, pitch=-58, right='mapped', left='grip')
PISTOL = dict(CARRY, right='pistol', recoil=0.0)


AIM_SIDE = 60.0                 # degrees the outer aim clips point aside (SoldierRigView.AimSide)


def aim_to(yaw):
    """AIM turned `yaw` degrees to his right over legs that go straight on: the trunk brings it round."""
    return hold((0.08, 0.10, 0.34), yaw=yaw, follow=0.0, twist=36 + yaw)


def fire(u):
    k = max(0.0, 1.0 - u * 2.6)
    return hold((0.08, 0.10 + 0.012 * k, 0.34 - 0.07 * k), pitch=4.0 * k, follow=0.0, twist=36)


def prone_reload(u):
    h = dict(PRONE)
    h['left_path'] = u
    return h


def pistol_fire(u):
    return dict(PISTOL, recoil=max(0.0, 1.0 - u * 2.6))


def prone_fire(u):
    k = max(0.0, 1.0 - u * 2.6)
    return hold((0.06, 0.30 + 0.010 * k, 0.12 - 0.05 * k), pitch=3.0 * k, follow=0.0, twist=0.0)


def reload_(u):
    h = hold((0.12, 0.0, 0.26), yaw=-12, pitch=28, twist=18)
    h['left_path'] = u
    return h


# Name, source of the legs and trunk, the hold, seconds (None: the source's), source held at
# that point of its cycle (None: it plays; 'feet': where the feet are closest), loops.
SPECS = [
    ('Idle',       'Idle_A',               READY, None, None, True),
    ('Walk',       'Walking_A',            READY, None, None, True),
    ('Run',        'Running_A',            PORT,  None, None, True),
    ('Sneak',      'Sneaking',             LOW_READY, None, None, True),
    ('CrouchWalk', 'crouch:FR:0',          LOW_READY, None, None, True),
    ('CrouchIdle', 'Crouching',            LOW_READY, 1.0, 'feet', True),
    ('CrouchAim',  'Crouching',            AIM,   1.0,  'feet', True),
    ('Crawl',      'Crawling',             CRAWL, None, None, True),
    ('ProneAim',   'Crawling',             PRONE, 1.0,  0.0,  True),
    ('Aim',        'Idle_A',               AIM,   None, None, True),
    ('Fire',       'Idle_A',               fire,  0.35, 0.0,  False),
    ('CrouchFire', 'Crouching',            fire,  0.35, 'feet', False),
    ('ProneFire',  'Crawling',             prone_fire, 0.35, 0.0, False),
    ('Reload',     'Idle_A',               reload_, 2.0, 0.0, False),
    ('Throw',      'Throw',                CARRY, None, None, False),
    ('Stab',       'Melee_1H_Attack_Stab', CARRY, None, None, False),
    ('Dive',       'Dodge_Forward',        PORT,  None, None, False),
    ('Vault',      'Jump_Full_Short',      PORT,  None, None, False),
    ('Hit',        'Hit_A',                READY, None, None, False),
    # Reloading low, and the pistol: the rifle in the left hand, the right arm held out to the line of fire.
    ('CrouchReload', 'Crouching',          reload_, 2.0, 'feet', False),
    ('ProneReload',  'Crawling',           prone_reload, 2.0, 0.0, False),
    ('PistolAim',    'Idle_A',             PISTOL, None, None, True),
    ('PistolFire',   'Idle_A',             pistol_fire, 0.4, 0.0, False),
    ('CrouchPistol', 'Crouching',          PISTOL, 1.0, 'feet', True),
    ('RunPistol',    'Running_A',          PISTOL, None, None, True),
    # Legs going another way than he faces, in step with the way ahead (the game blends the four).
    ('WalkBack',     'walk:BR:180',        READY, None, None, True),
    ('WalkLeft',     'walk:SR:90',         READY, None, None, True),
    ('WalkRight',    'walk:SR:-90',        READY, None, None, True),
    ('CrouchBack',   'crouch:BR:180',      LOW_READY, None, None, True),
    ('CrouchLeft',   'crouch:SR:90',       LOW_READY, None, None, True),
    ('CrouchRight',  'crouch:SR:-90',      LOW_READY, None, None, True),
    # The aim over the step (only the trunk and arms are played): to his left, ahead, to his right.
    ('WalkAimL',     'Walking_A',          aim_to(-AIM_SIDE), None, None, True),
    ('WalkAim',      'Walking_A',          aim_to(0.0),       None, None, True),
    ('WalkAimR',     'Walking_A',          aim_to(AIM_SIDE),  None, None, True),
    ('CrouchWalkAimL', 'crouch:FR:0',      aim_to(-AIM_SIDE), None, None, True),
    ('CrouchWalkAim',  'crouch:FR:0',      aim_to(0.0),       None, None, True),
    ('CrouchWalkAimR', 'crouch:FR:0',      aim_to(AIM_SIDE),  None, None, True),
    # What the arms do on the move (trunk and arms again), over hips held where the step has them level.
    ('MovePistol',     'Walking_A',        PISTOL,      1.0, 'level', True),
    ('MovePistolFire', 'Walking_A',        pistol_fire, 0.4, 'level', False),
    ('MoveReload',     'Walking_A',        reload_,     2.0, 'level', False),
    ('LowPistol',      'crouch:FR:0',      PISTOL,      1.0, 'level', True),
    ('LowPistolFire',  'crouch:FR:0',      pistol_fire, 0.4, 'level', False),
    ('LowReload',      'crouch:FR:0',      reload_,     2.0, 'level', False),
    # How he goes down: the game plays the start and lets him go limp from there (UnitWreck).
    ('FallBack',     'Death_A',            READY, None, None, False),
    ('FallBuckle',   'ual:Death01',        READY, 1.5,  None, False),
    ('FallFront',    'Death_B',            READY, 1.2,  lambda u: 0.36 + 0.64 * u, False),
]


# ------------------------------------------------------------ the source
def load_sources():
    """Import the packs; keep one armature and every action. Returns (armature, actions)."""
    arm = None
    for pack in PACKS:
        assert bpy.ops.import_scene.gltf(filepath=os.path.join(KAYKIT, 'Rig_Medium_%s.glb' % pack)) == {'FINISHED'}, pack
        for o in list(bpy.data.objects):
            if o.type == 'ARMATURE' and arm is None:
                arm = o
            elif o is not arm:
                bpy.data.objects.remove(o, do_unlink=True)
    arm.name = 'Soldier'
    arm.data.name = 'Soldier'
    arm.animation_data_clear()
    return arm, {a.name: a for a in bpy.data.actions}


def curves(action):
    out = {}
    for layer in action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                for fc in bag.fcurves:
                    out[(fc.data_path, fc.array_index)] = fc
    return out


class Clip:
    """A source action read through its curves, at any time in its cycle."""

    def __init__(self, action):
        self.curves = curves(action)
        self.start, self.end = action.frame_range
        self.seconds = max(1.0, self.end - self.start) / FPS

    def rot(self, bone, u):
        path = 'pose.bones["%s"].rotation_quaternion' % bone
        f = self.start + (self.end - self.start) * u
        q = [(self.curves[(path, i)].evaluate(f) if (path, i) in self.curves else (1.0 if i == 0 else 0.0)) for i in range(4)]
        return Quaternion(q).normalized()

    def loc(self, bone, u):
        path = 'pose.bones["%s"].location' % bone
        f = self.start + (self.end - self.start) * u
        return Vector([(self.curves[(path, i)].evaluate(f) if (path, i) in self.curves else 0.0) for i in range(3)])


# ------------------------------------------------------------ gaits from motion capture
# Name of the stance: seconds a cycle, metres a second its feet go at speed 1 (SoldierRigView's
# WalkFeet and CrouchFeet). 100STYLE's crouch goes at 1.2 m/s, the game's at 2.3 and up: the steps are
# quicker and drawn out along the way he goes, each foot about its own middle.
STANCES = {'crouch': (0.64, 2.3), 'walk': (0.70, 2.5)}


class GaitClip:
    """Legs of a 100STYLE cycle (`stance:take:way`), hips and trunk in step with the stance's way ahead, so
    one aim over them fits every direction."""

    def __init__(self, R, name):
        self.R = R
        self.stance, code, way = name.split(':')
        self.seconds, self.feet = STANCES[self.stance]
        self.g = F.StyleGait(code, float(way))
        self.ahead = self.g if (code, way) == ('FR', '0') else F.StyleGait('FR', 0.0)
        rest = R.rest
        self.scale = sum((rest[b][0].to_translation() - rest[a][0].to_translation()).length for a, b in (('upperleg.l', 'lowerleg.l'), ('lowerleg.l', 'foot.l'))) / self.g.leg
        n = 24
        J = [self.g.at(i / n) for i in range(n)]
        self.mid = {j: sum((k[j][0] for k in J), Vector()) / n for j in ('Hips', 'LeftAnkle', 'RightAnkle')}
        r = math.radians(float(way))
        self.way = Vector((math.sin(r), -math.cos(r), 0.0))
        natural = self.g.pace * (self.g.b - self.g.a) / 60.0 * self.scale
        self.stretch = self.feet * self.seconds / natural
        q = [self.ahead.at(i / n)['Hips'][1] for i in range(n)]
        m = q[0].copy()
        for i, k in enumerate(q[1:]):
            m = m.slerp(k, 1.0 / (i + 2))
        self.level = m.inverted()
        crouch = R.clips['Crouching']
        self.still = {b: crouch.rot(b, R.feet_together(crouch)) for b in ('hips', 'spine', 'chest', 'head')}

    def pose(self, u):
        rest, J = self.R.rest, self.g.at(u)
        pose = {b: (Quaternion(), Vector()) for b in BONES}
        sway = self.scale * (J['Hips'][0] - self.mid['Hips'])
        if self.stance == 'walk':
            # Walking_A's own trunk, which the aim over it was solved on; its left foot comes down at WALK_DOWN.
            walk, at = self.R.clips['Walking_A'], (u + WALK_DOWN) % 1.0
            for b in ('hips', 'spine', 'chest', 'head'):
                pose[b] = (walk.rot(b, at), Vector())
            high = rest['hips'][0].to_translation().z - 0.05
        else:
            for b, q in self.still.items():
                pose[b] = (q, Vector())
            dev = self.ahead.at(u)['Hips'][1] @ self.level
            face(rest, pose, 'hips', Quaternion().slerp(dev, 0.6) @ (rest['hips'][0].to_quaternion() @ self.still['hips'] @ rest['hips'][0].to_quaternion().inverted()))
            high = self.R.crouch
        move(rest, pose, 'hips', Vector((sway.x, sway.y, high + sway.z)))
        for n, side in (('l', 'Left'), ('r', 'Right')):
            foot = J[side + 'Ankle'][0]
            home = rest['foot.' + n][0].to_translation()
            off = foot - self.mid[side + 'Ankle']
            off.z = 0.0
            along = self.way * off.dot(self.way)
            at = Vector((home.x, 0.0, home.z)) + self.scale * ((off - along) + along * self.stretch)
            at.z += self.scale * max(0.0, foot.z - self.g.floor[side + 'Ankle'])
            knee = J[side + 'Knee'][0] - 0.5 * (J[side + 'Hip'][0] + foot)
            solve_leg(rest, pose, n, at, knee + Vector((0.0, -0.15, 0.0)))
            face(rest, pose, 'foot.' + n, J[side + 'Ankle'][1])
        return pose


WALK_DOWN = 0.0


# ------------------------------------------------------------ the rig
def fit_skeleton(arm):
    """Move KayKit's bones to the Trooper, directions and rolls untouched; add the rifle's."""
    bpy.context.view_layer.objects.active = arm
    arm.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm.data.edit_bones
    dirs = {b.name: (b.tail - b.head).normalized() for b in eb}
    lens = {b.name: (b.tail - b.head).length for b in eb}
    for b in eb:
        b.use_connect = False
    for name, p in bone_heads().items():
        eb[name].head = g2b(p)
        eb[name].tail = eb[name].head + dirs[name] * lens[name] * LEG_RATIO
    upper = (Vector(ELBOW) - Vector(SHOULDER)).length
    for n, s in (('l', -1), ('r', 1)):
        at = g2b((SHOULDER[0] * s, SHOULDER[1], SHOULDER[2]))
        for bone, length in (('upperarm.', upper), ('lowerarm.', FOREARM * 0.75), ('wrist.', FOREARM * 0.25), ('hand.', 0.07)):
            b = eb[bone + n]
            b.head = at
            b.tail = at + dirs[bone + n] * length
            at = b.tail.copy()
    for b in [b for b in eb if b.name.startswith('handslot')]:
        eb.remove(b)
    gun = eb.new('Gun')
    gun.head = g2b(GRIP)
    gun.tail = gun.head + Vector((0.0, -0.3, 0.0))
    gun.parent = eb['chest']
    # What he carries besides the rifle: each its own bone under the chest, keyed in every clip.
    for name, at in SIDE_ARMS.items():
        b = eb.new(name)
        b.head = g2b(at)
        b.tail = b.head + Vector((0.0, 0.0, -0.12))
        b.parent = eb['chest']
    bpy.ops.object.mode_set(mode='OBJECT')


NO_PALETTE = ('crystal', 'ore_glow', 'rock', 'bark', 'leaf', 'needle')   # each needs its own material


def part_bone(c, group):
    """Which bone a part rides, by where it is modelled (its centre, game space)."""
    if group == 'Gun' or group in SIDE_ARMS:
        return group
    if group in ('LegL', 'LegR'):
        n = 'l' if group == 'LegL' else 'r'
        return ('upperleg.' if c.y >= 0.47 else 'lowerleg.' if c.y >= 0.14 else 'foot.') + n
    n = 'l' if c.x < 0 else 'r'
    if abs(c.x) >= 0.33 and c.y < 1.30:
        return ('upperarm.' if c.y >= 1.08 else 'lowerarm.') + n
    # No part rides the head bone: the iron has no helm, and the cowl with its eye-slit is the
    # breastplate's (2026-12-15; the helm's parts rode it until then). The bone stays, for the clips.
    return 'hips' if c.y < 1.08 else 'chest'


def centroid(part):
    c = Vector()
    for v in part.verts:
        c += v.co
    return c / max(1, len(part.verts))


def about(pivot, rot, to=None):
    """A turn about `pivot` that also carries it to `to`."""
    return Matrix.Translation(to if to is not None else pivot) @ rot.to_matrix().to_4x4() @ Matrix.Translation(-pivot)


def stretch(pivot, axis, k):
    """Scale by `k` along `axis` through `pivot`."""
    a = axis.normalized()
    m = Matrix.Identity(3)
    for i in range(3):
        for j in range(3):
            m[i][j] += (k - 1.0) * a[i] * a[j]
    return Matrix.Translation(pivot) @ m.to_4x4() @ Matrix.Translation(-pivot)


def add_side_arms(m):
    """Pistol at the right hip and knife on the chest, both hanging point down (the way each is held in
    the hand is worked out from that: `Retarget`), grenades on the belt, and the one that gets thrown
    out of sight inside the chest until it is in his hand. Bigger than life, or they do not read at
    this camera."""
    x, y, z = SIDE_ARMS['Pistol']
    m.group('Pistol', (x, y, z))
    m.add(box((x, y - 0.13, z + 0.02), (0.026, 0.15, 0.036), 'dark', bevel_w=0.008))
    m.add(box((x, y - 0.12, z + 0.02), (0.018, 0.13, 0.042), 'gunmetal', bevel_w=0.006))
    m.add(box((x, y + 0.01, z - 0.05), (0.022, 0.03, 0.05), 'dark', bevel_w=0.006))
    x, y, z = SIDE_ARMS['Knife']
    m.group('Knife', (x, y, z))
    m.add(box((x, y - 0.20, z), (0.009, 0.17, 0.034), 'bare', bevel_w=0.003))
    m.add(box((x, y - 0.03, z), (0.016, 0.012, 0.05), 'armor_dark', bevel_w=0.003))
    m.add(box((x, y + 0.04, z), (0.018, 0.06, 0.022), 'dark', bevel_w=0.006))
    x, y, z = SIDE_ARMS['Grenade']
    m.group('Grenade', (x, y, z))
    m.add(sphere((x, y, z), 0.085, 8, 6, 'armor_dark'))
    m.group('')
    for side in (1, -1):
        m.add(sphere((0.10 * side, 1.10, 0.26), 0.07, 8, 6, 'armor_dark'))


def build_soldier(arm, model, kind='TROOPER'):
    """Merge the model's parts on the skeleton, each bound whole to its bone."""
    add_side_arms(model)
    bones = [part_bone(centroid(p), g) for p, g in zip(model.parts, model.part_groups)]
    slots, rad, _ = X.prepare(model)
    X.bake_ao(model, rad)
    turn = Matrix.Rotation(math.pi, 4, 'Z')
    data = arm.data.bones
    moves = {}

    def along(bone):
        # In the armature's space: a Bone's own `vector` is against its parent, which bound the forearm
        # 90 degrees off the bone that moves it, so it never reached the hand.
        return data[bone].tail_local - data[bone].head_local

    down = g2b((0.0, -1.0, 0.0))
    for n, s in (('l', -1), ('r', 1)):
        sh, el = (g2b((p[0] * s, p[1], p[2])) for p in (SHOULDER, ELBOW))
        top = g2b((FOREARM_TOP[0] * s, FOREARM_TOP[1], FOREARM_TOP[2]))
        moves['upperarm.' + n] = about(sh, (el - sh).rotation_difference(along('upperarm.' + n)))
        # Stretched along the block's own axis, or it shears into a tray.
        moves['lowerarm.' + n] = (about(top, down.rotation_difference(along('lowerarm.' + n)),
                                        data['lowerarm.' + n].head_local.copy())
                                  @ stretch(top, down, FOREARM_STRETCH))
    ranges = {}
    first = 0
    for part, bone in zip(model.parts, bones):
        bmesh.ops.transform(part, matrix=turn, verts=part.verts[:])
        if bone in moves:
            bmesh.ops.transform(part, matrix=moves[bone], verts=part.verts[:])
        part.normal_update()
        ranges.setdefault(bone, []).append((first, first + len(part.verts)))
        first += len(part.verts)

    obj, tris = X.make_object(kind, model.parts, slots)
    for bone, spans in ranges.items():
        vg = obj.vertex_groups.new(name=bone)
        for a, b in spans:
            vg.add(list(range(a, b)), 1.0, 'REPLACE')
    obj.parent = arm
    obj.modifiers.new('Armature', 'ARMATURE').object = arm
    return obj, tris


def set_pose(arm, pose):
    for b, (q, l) in pose.items():
        pb = arm.pose.bones[b]
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = q
        pb.location = l


def capture_rest(arm):
    """Bone -> (rest matrix, parent name), parents first."""
    out = {}

    def walk(b):
        out[b.name] = (b.matrix_local.copy(), b.parent.name if b.parent else None)
        for c in b.children:
            walk(c)
    for b in arm.data.bones:
        if b.parent is None:
            walk(b)
    return out


def fk(rest, pose):
    """Bone -> pose matrix in the armature's space, from local (rotation, location)."""
    out = {}
    for name, (m, parent) in rest.items():
        q, l = pose.get(name, (Quaternion(), Vector()))
        local = (rest[parent][0].inverted() @ m) if parent else m
        at = (out[parent] @ local) if parent else local
        out[name] = at @ Matrix.Translation(l) @ q.to_matrix().to_4x4()
    return out


def arm_lengths(rest, side):
    n = '.' + side
    return ((rest['lowerarm' + n][0].to_translation() - rest['upperarm' + n][0].to_translation()).length,
            (rest['hand' + n][0].to_translation() - rest['lowerarm' + n][0].to_translation()).length)


def within_reach(rest, P, side, at):
    """Where the hand really gets to, going for `at`: past SOFT_REACH eased toward straight."""
    shoulder = P['upperarm.' + side].to_translation()
    length = sum(arm_lengths(rest, side))
    to = at - shoulder
    r = to.length / length
    if r > SOFT_REACH:
        r = SOFT_REACH + (0.999 - SOFT_REACH) * (1.0 - math.exp(-(r - SOFT_REACH) / (0.999 - SOFT_REACH)))
    return shoulder + to.normalized() * (r * length)


def solve_arm(rest, pose, P, side, hand_at, pole, eased=False):
    """Two bones from the shoulder toward `hand_at`, the elbow toward `pole`. Writes into
    `pose`. `P`: the pose matrices, for the chest. `eased`: `hand_at` is within reach already."""
    n = '.' + side
    shoulder = P['upperarm' + n].to_translation()
    a, b = arm_lengths(rest, side)
    to = (hand_at if eased else within_reach(rest, P, side, hand_at)) - shoulder
    d = max(1e-4, to.length)
    u = to.normalized()
    cos_a = max(-1.0, min(1.0, (a * a + d * d - b * b) / (2.0 * a * d)))
    off = pole - u * pole.dot(u)
    off = off.normalized() if off.length > 1e-4 else u.orthogonal().normalized()
    elbow = shoulder + u * (a * cos_a) + off * (a * math.sqrt(max(0.0, 1.0 - cos_a * cos_a)))

    def aim(bone, parent_matrix, want):
        m, parent = rest[bone]
        base = parent_matrix @ (rest[parent][0].inverted() @ m)
        y = base.to_3x3() @ Vector((0.0, 1.0, 0.0))
        q = base.to_quaternion().inverted() @ y.rotation_difference(want) @ base.to_quaternion()
        pose[bone] = (q, Vector())
        return base @ q.to_matrix().to_4x4()

    upper = aim('upperarm' + n, P['chest'], elbow - shoulder)
    aim('lowerarm' + n, upper, shoulder + u * d - elbow)
    pose['wrist' + n] = (Quaternion(), Vector())
    pose['hand' + n] = (Quaternion(), Vector())


# ------------------------------------------------------------ posing by hand
# For the clips KayKit has nothing for (the drag, the wounded; build_celebrant_rig.py uses these too).
def base(rest, P, bone):
    """Where `bone` rests against its posed parent, in the armature's space."""
    m, parent = rest[bone]
    return P[parent] @ (rest[parent][0].inverted() @ m) if parent else m


def turn(rest, pose, bone, axis, deg):
    """Turn `bone` about an axis of the armature's space, on top of what it has."""
    bq = base(rest, fk(rest, pose), bone).to_quaternion()
    q, l = pose.get(bone, (Quaternion(), Vector()))
    pose[bone] = (bq.inverted() @ (Quaternion(axis, math.radians(deg)) @ (bq @ q)), l)


def aim(rest, pose, bone, want, toward=None):
    """Point `bone` along `want` (armature space): the shortest turn from where it rests on its parent.
    `toward`: the bone whose head is to lie that way (the legs' joints do not sit on their parents'
    own lines: KayKit's directions were kept and the heads moved); None: the bone's own length."""
    bq = base(rest, fk(rest, pose), bone).to_quaternion()
    y = Vector((0.0, 1.0, 0.0))
    if toward is not None:
        y = rest[bone][0].to_quaternion().inverted() @ (rest[toward][0].to_translation() - rest[bone][0].to_translation())
    y = bq @ y
    pose[bone] = (bq.inverted() @ y.rotation_difference(want.normalized()) @ bq, pose.get(bone, (None, Vector()))[1])


def move(rest, pose, bone, at):
    """Put `bone`'s joint at `at` (armature space), its turn left as it is."""
    m = base(rest, fk(rest, pose), bone)
    pose[bone] = (pose.get(bone, (Quaternion(), None))[0], m.to_3x3().inverted() @ (at - m.to_translation()))


def face(rest, pose, bone, world):
    """Give `bone` the turn `world` (armature space) on top of its rest."""
    bq = base(rest, fk(rest, pose), bone).to_quaternion()
    pose[bone] = (bq.inverted() @ (world @ rest[bone][0].to_quaternion()), pose.get(bone, (None, Vector()))[1])


def eased(d, limit, soft=0.96):
    """`d` held under `limit`, eased from `soft` of it (the knee and the elbow snap straight at a hard stop)."""
    s = soft * limit
    if d <= s:
        return d
    return s + (limit * 0.999 - s) * (1.0 - math.exp(-(d - s) / (limit * 0.999 - s)))


def solve_leg(rest, pose, n, ankle, pole):
    """Thigh and shin from the hip to `ankle`, the knee toward `pole` (armature space). Returns the
    ankle it got to (short of `ankle` when that is out of the leg's reach)."""
    hip = base(rest, fk(rest, pose), 'upperleg.' + n).to_translation()
    a = (rest['lowerleg.' + n][0].to_translation() - rest['upperleg.' + n][0].to_translation()).length
    b = (rest['foot.' + n][0].to_translation() - rest['lowerleg.' + n][0].to_translation()).length
    to = ankle - hip
    d = max(1e-4, eased(to.length, a + b))
    u = to.normalized()
    cos_a = max(-1.0, min(1.0, (a * a + d * d - b * b) / (2.0 * a * d)))
    off = pole - u * pole.dot(u)
    off = off.normalized() if off.length > 1e-4 else u.orthogonal().normalized()
    knee = hip + u * (a * cos_a) + off * (a * math.sqrt(max(0.0, 1.0 - cos_a * cos_a)))
    aim(rest, pose, 'upperleg.' + n, knee - hip, 'lowerleg.' + n)
    aim(rest, pose, 'lowerleg.' + n, hip + u * d - knee, 'foot.' + n)
    return hip + u * d


def mix(a, b, t):
    """Pose `a` toward pose `b` by `t`, bone by bone."""
    out = {}
    for bone in set(a) | set(b):
        qa, la = a.get(bone, (Quaternion(), Vector()))
        qb, lb = b.get(bone, (Quaternion(), Vector()))
        out[bone] = (qa.slerp(qb, t), la.lerp(lb, t))
    return out


def smooth(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3.0 - 2.0 * t)


def steps(rest, u, step, lift, duty=0.55, middle=0.0):
    """A walk written out, for the drag (KayKit's crouch is a bounding run: slowed to a drag's pace
    neither foot is down half the time). Backwards: each foot stands `duty` of the cycle, carried
    forward under the body, then is lifted and set down `step` behind. Returns side -> (ankle, how far
    through its swing, 0 while it stands). One foot is always down."""
    out = {}
    for n, late in (('l', 0.0), ('r', 0.5)):
        o = rest['foot.' + n][0].to_translation()
        f = (u + late) % 1.0
        if f < duty:
            out[n] = (Vector((o.x, middle + step * (0.5 - f / duty), o.z)), 0.0)
        else:
            t = (f - duty) / (1.0 - duty)
            out[n] = (Vector((o.x, middle + step * (smooth(t) - 0.5), o.z + lift * math.sin(math.pi * t))), max(t, 1e-6))
    return out


class Retarget:
    def __init__(self, rest_src, rest, clips):
        self.src, self.rest, self.clips = rest_src, rest, clips
        self.chest0 = rest['chest'][0].to_quaternion()
        self.grip = g2b(GRIP)
        self.feet = {}
        self._crouch = self._collar = None

    @property
    def crouch(self):
        """The hips' height in KayKit's crouch, on this rig: the middle of its bob."""
        if self._crouch is None:
            clip = self.clips['Crouching']
            zs = [fk(self.rest, {'hips': (clip.rot('hips', i / 12.0), clip.loc('hips', i / 12.0) * LEG_RATIO)})['hips'].to_translation().z for i in range(12)]
            self._crouch = 0.5 * (min(zs) + max(zs))
        return self._crouch

    @property
    def collar_back(self):
        """How far behind his root his collar is when he lies: the dragged man is hung from it there, so
        lying and dragged he is in one place."""
        if self._collar is None:
            self._collar = collar_of(self, lying(self, tilt=DRAG_TILT)).y
        return self._collar

    def feet_together(self, clip):
        """The point of a walking cycle to stand on: the feet closest and both down."""
        if clip not in self.feet:
            def apart(u):
                P = fk(self.src, {b: (clip.rot(b, u), Vector()) for b in BONES})
                d = P['foot.l'].to_translation() - P['foot.r'].to_translation()
                return d.y ** 2 + (2.0 * d.z) ** 2
            self.feet[clip] = min((i / 24.0 for i in range(24)), key=apart)
        return self.feet[clip]

    def level(self, clip):
        """The point of a gait where the hips are turned least from their middle."""
        key = (id(clip), 'level')
        if key not in self.feet:
            hips = [(clip.rot('hips', i / 24.0) if isinstance(clip, Clip) else clip.pose(i / 24.0)['hips'][0]) for i in range(24)]
            self.feet[key] = min(range(24), key=lambda i: sum(hips[i].rotation_difference(q).angle ** 2 for q in hips)) / 24.0
        return self.feet[key]

    def clip(self, source):
        """KayKit's own by name; `stance:take:way` a gait of 100STYLE's, `ual:name` one of the Universal
        Animation Library's, each made the first time it is asked for."""
        if source not in self.clips:
            if source.startswith('ual:'):
                F.UniversalClip.load()
                self.clips[source] = F.UniversalClip(source[4:], self.rest)
                F.UniversalClip.unload()
            else:
                self.clips[source] = GaitClip(self, source)
        return self.clips[source]

    def __call__(self, spec, u):
        """The soldier in `spec` at `u` (0-1) of its length: bone -> (rotation, location)."""
        name, source, held, _, freeze, _ = spec
        clip = self.clip(source)
        cu = self.feet_together(clip) if freeze == 'feet' else self.level(clip) if freeze == 'level' else freeze(u) if callable(freeze) else freeze if freeze is not None else u
        if isinstance(clip, Clip):
            raw = {b: (clip.rot(b, cu), clip.loc(b, cu) if b in ('root', 'hips') else Vector()) for b in BONES}
            pose = {b: (q, l * LEG_RATIO) for b, (q, l) in raw.items()}
        else:                           # another skeleton's motion, given on this rig already: only its hands are not used
            pose = clip.pose(cu)
            raw = {}
        h = held(u) if callable(held) else held
        if 'author' in h:               # the wounded and the drag are written out whole (see `wounded`)
            return h['author'](self, spec, u, pose)

        # The trunk turns toward the rifle about its own axis, the head staying ahead.
        if h['twist']:
            a = -math.radians(h['twist'])
            turn = Quaternion((0.0, 1.0, 0.0), a * 0.5)
            for b in ('spine', 'chest'):
                pose[b] = (pose[b][0] @ turn, pose[b][1])
            pose['head'] = (pose['head'][0] @ Quaternion((0.0, 1.0, 0.0), -a), Vector())

        Ps = fk(self.src, raw)
        Pt = fk(self.rest, pose)
        chest = Pt['chest']
        chest_at = chest.to_translation()
        chest_turn = chest.to_quaternion() @ self.chest0.inverted()

        def mapped(side):
            n = '.' + side
            src_turn = Ps['chest'].to_quaternion() @ self.src['chest'][0].to_quaternion().inverted()
            rel = src_turn.inverted() @ (Ps['hand' + n].to_translation() - Ps['chest'].to_translation())
            return chest_at + chest_turn @ Vector((rel.x * HAND_SCALE[0], rel.y * HAND_SCALE[1], rel.z * HAND_SCALE[2]))

        def against_chest(p):
            return chest_at + chest_turn @ Vector((-p[0], -p[2], p[1]))

        follows_hand = h['grip'] == 'hand.r'
        grip_at = within_reach(self.rest, Pt, 'r', mapped('r')) if follows_hand else against_chest(h['grip'])
        aim_turn = Matrix.Rotation(-math.radians(h['yaw']), 3, 'Z') @ Matrix.Rotation(-math.radians(h['pitch']), 3, 'X')
        sway = Quaternion().slerp(chest_turn, h['follow']).to_matrix()
        rifle = Matrix.Translation(grip_at) @ (sway @ aim_turn).to_4x4() @ Matrix.Translation(-self.grip)

        # The rifle's bone: its place in the armature, against the chest it hangs from.
        rg = self.rest['Gun'][0]
        local = (chest @ (self.rest['chest'][0].inverted() @ rg)).inverted() @ (rifle @ rg)
        pose['Gun'] = (local.to_quaternion(), local.to_translation())

        fore_at = rifle @ g2b(FOREGRIP)
        for side, want in (('r', h['right']), ('l', h['left'])):
            n = '.' + side
            mid = (Ps['upperarm' + n].to_translation() + Ps['hand' + n].to_translation()) * 0.5
            # The source's elbow says which way the arm bends, until its arm is nearly straight
            # and says nothing: the fixed lean takes over there, or the elbow flips sides.
            source_pole = Ps['lowerarm' + n].to_translation() - mid + g2b(POLE[side]).normalized() * POLE_LEAN
            if want == 'mapped':
                solve_arm(self.rest, pose, Pt, side, mapped(side), source_pole)
                continue
            if want == 'pistol':
                k = h['recoil']
                at = chest_at + g2b((PISTOL_AT[0], PISTOL_AT[1] + 0.04 * k, PISTOL_AT[2] - 0.06 * k))
                solve_arm(self.rest, pose, Pt, side, at, g2b(POLE[side]))
                continue
            if side == 'r' and follows_hand:
                solve_arm(self.rest, pose, Pt, side, grip_at, source_pole, eased=True)
                continue
            at = grip_at if want == 'grip' else fore_at
            if side == 'l' and 'left_path' in h:
                # A reload: the left hand off the rifle to the belt and back with a magazine.
                t = h['left_path']
                mag = rifle @ g2b((GRIP[0], GRIP[1] - 0.14, GRIP[2] + 0.14))
                belt = against_chest((-0.26, -0.40, 0.14))
                if t < 0.2:
                    at = fore_at.lerp(mag, t / 0.2)
                elif t < 0.45:
                    at = mag.lerp(belt, (t - 0.2) / 0.25)
                elif t < 0.7:
                    at = belt.lerp(mag, (t - 0.45) / 0.25)
                elif t < 0.85:
                    at = mag
                else:
                    at = mag.lerp(fore_at, (t - 0.85) / 0.15)
            solve_arm(self.rest, pose, Pt, side, at, g2b(POLE[side]))

        # The side arms hang where they are modelled unless this clip has one in his hand.
        for b in SIDE_ARMS:
            pose[b] = (Quaternion(), Vector())
        prop = IN_HAND.get(name)
        if prop and (name != 'Throw' or u < THROW_RELEASE):
            Pf = fk(self.rest, pose)
            hand = Pf['hand.r'].to_translation()
            fore = (hand - Pf['lowerarm.r'].to_translation()).normalized()
            if 'recoil' in h:
                # The pistol lies along the line of fire, not the forearm, and kicks up.
                fore = (g2b((0.0, 0.0, 1.0)) + g2b((0.0, 1.0, 0.0)) * (0.25 * h['recoil'])).normalized()
            side_ = fore.cross(Vector((0.0, 0.0, 1.0)))
            side_ = side_.normalized() if side_.length > 1e-3 else Vector((1.0, 0.0, 0.0))
            up = side_.cross(fore).normalized()
            rest_along, rest_up = g2b((0.0, -1.0, 0.0)), g2b((0.0, 0.0, 1.0))
            to = Matrix((fore, up, fore.cross(up))).transposed()
            frm = Matrix((rest_along, rest_up, rest_along.cross(rest_up))).transposed()
            rg = self.rest[prop][0]
            placed = Matrix.Translation(hand + fore * 0.05) @ (to @ frm.inverted()).to_4x4() @ Matrix.Translation(-rg.to_translation())
            local = (chest @ (self.rest['chest'][0].inverted() @ rg)).inverted() @ (placed @ rg)
            pose[prop] = (local.to_quaternion(), local.to_translation())
        return pose


# ------------------------------------------------------------ the wounded and the drag
# Written out whole: KayKit has no drag and nothing wounded. A wounded man lies on his back where
# Death_A lays him, his head behind his root and his feet toward his forward; lying, dragged and
# crawling are one pose with small changes, so the three blend without a pop. He is dragged by the
# collar, head first, and crawls the same way (pushing with his right heel): both go against his forward.
COLLAR = (0.0, 1.66, -0.20)     # game space: the rim of his collar behind his neck, between the dragger's hands
COLLAR_HALF = 0.14              # the hands either side of it
DRAG_REACH = 0.52               # the collar in front of the dragger's root; build_celebrant_rig.py holds the same point
DRAG_UP = 0.555                 # and above the ground: where a man lying on his pack has it when he is lifted by it
DRAG_SECONDS = 26.0 / FPS       # one cycle (two steps) of both drags and of the dragged man's sway
DRAG_STEP, DRAG_DUTY = 0.54, 0.55
LIE_HIPS = (0.69, 0.135)        # lying: his hips behind his root (where Death_A leaves them) and above the ground
LIE_TILT = 31.0                 # degrees his trunk is propped up by the pack under it
DRAG_TILT = 35.0                # dragged: lifted by the collar, the pack clear of the ground
CRAWL_STROKE = 0.34             # metres his heel pushes him a cycle
X_AXIS = Vector((1.0, 0.0, 0.0))
Y_AXIS = Vector((0.0, 1.0, 0.0))


def authored(fn, **more):
    h = hold(right='free', left='free')
    h['author'] = fn
    h.update(more)
    return h


def swell(u):
    """0 at both ends of a loop and 1 in its middle, with no kink at the seam."""
    return 0.5 - 0.5 * math.cos(2.0 * math.pi * u)


def rifle_at(R, pose, grip, yaw, pitch, follow):
    """The rifle with its grip at `grip` against the chest (right, up, forward), pointing `yaw` right and
    `pitch` up, swaying `follow` with the chest. Returns where its grip is."""
    P = fk(R.rest, pose)
    chest = P['chest']
    chest_turn = chest.to_quaternion() @ R.chest0.inverted()
    grip_at = chest.to_translation() + chest_turn @ Vector((-grip[0], -grip[2], grip[1]))
    aim_turn = Matrix.Rotation(-math.radians(yaw), 3, 'Z') @ Matrix.Rotation(-math.radians(pitch), 3, 'X')
    sway = Quaternion().slerp(chest_turn, follow).to_matrix()
    rifle = Matrix.Translation(grip_at) @ (sway @ aim_turn).to_4x4() @ Matrix.Translation(-R.grip)
    rg = R.rest['Gun'][0]
    local = (chest @ (R.rest['chest'][0].inverted() @ rg)).inverted() @ (rifle @ rg)
    pose['Gun'] = (local.to_quaternion(), local.to_translation())
    for b in SIDE_ARMS:
        pose[b] = (Quaternion(), Vector())
    return grip_at


def collar_of(R, pose):
    """Where his collar is (the point he is dragged by)."""
    return fk(R.rest, pose)['chest'] @ (R.rest['chest'][0].inverted() @ g2b(COLLAR))


def lying(R, tilt=LIE_TILT, draw=0.0, lift=0.0, slide=0.0, head=(0.0, 0.0), sway=0.0, limp=0.0, collar=None):
    """On his back. `tilt`: degrees his trunk is raised; `draw`: 0-1, his right knee drawn up, the foot
    flat on the ground, `lift` metres off it and `slide` metres further out; `head`: degrees it is raised
    and rolled; `sway`: metres his hips swing aside; `limp`: 0-1, the hand off his belly, trailing;
    `collar`: where the collar is held (the body is hung from it), or None: the hips lie where Death_A
    left them."""
    rest = R.rest
    pose = {b: (Quaternion(), Vector()) for b in rest}
    face(rest, pose, 'hips', Quaternion(X_AXIS, math.radians(tilt - 90.0)))
    move(rest, pose, 'hips', Vector((sway, LIE_HIPS[0], LIE_HIPS[1])))
    if collar is not None:
        move(rest, pose, 'hips', fk(rest, pose)['hips'].to_translation() + collar - collar_of(R, pose))
    turn(rest, pose, 'head', X_AXIS, 8.0 - head[0])
    turn(rest, pose, 'head', Y_AXIS, head[1])
    P = fk(rest, pose)
    for n, s in (('l', 1.0), ('r', -1.0)):
        hip = P['upperleg.' + n].to_translation()
        out = Vector((hip.x + 0.03 * s, hip.y - 0.66, 0.24))             # the leg out flat, the heel on the ground
        k = draw if n == 'r' else 0.0
        near = Vector((hip.x, hip.y - 0.40 - slide, rest['foot.' + n][0].to_translation().z + lift))
        solve_leg(rest, pose, n, out.lerp(near, k), Vector((0.12 * s, -0.2, 1.0)))
        face(rest, pose, 'foot.' + n, Quaternion(X_AXIS, math.radians(-78.0 * (1.0 - k))) @ Quaternion(Vector((0.0, 0.0, 1.0)), math.radians(14.0 * s * (1.0 - k))))
    # the rifle along his right side, its muzzle toward his feet, his right hand on its grip
    grip_at = rifle_at(R, pose, (0.44, -0.36, 0.19), 0.0, -79.0, 1.0)
    P = fk(rest, pose)
    solve_arm(rest, pose, P, 'r', grip_at, Vector((-1.0, 0.3, 0.2)))
    # his left hand on his belly; let go, it trails beside him
    belly = P['spine'] @ (rest['spine'][0].inverted() @ g2b((-0.07, 1.00, 0.25)))
    beside = P['upperarm.l'].to_translation() + Vector((0.16, -0.50, -0.02))
    solve_arm(rest, pose, P, 'l', belly.lerp(Vector((beside.x, beside.y, max(0.12, beside.z - 0.2))), limp), Vector((1.0, 0.3, 0.4)))
    return pose


def wounded_lie(R, spec, u, pose):
    """Lying wounded: he breathes, his head rolls, his right knee comes up and is let down."""
    k = smooth(swell(u))
    return lying(R, tilt=LIE_TILT + 0.6 * math.sin(4.0 * math.pi * u), draw=0.85 * k, head=(4.0 * k, 7.0 * math.sin(2.0 * math.pi * u)))


def fall_wounded(R, spec, u, pose):
    """Death_A, his rifle at the ready as he goes; the last third settles into the lying pose's first frame."""
    falling = R(('Fall', 'Death_A', READY, None, min(1.0, u / 0.8), False), 0.0)
    return mix(falling, wounded_lie(R, spec, 0.0, None), smooth((u - 0.5) / 0.5))


def wounded_dragged(R, spec, u, pose):
    """Dragged by the collar, head first: lifted a little by it, his heels trailing, his head lolling; he
    sways with the dragger's two steps."""
    step = math.sin(4.0 * math.pi * u)
    collar = Vector((0.012 * math.sin(2.0 * math.pi * u), R.collar_back, DRAG_UP + 0.012 * step))
    return lying(R, tilt=DRAG_TILT + 1.2 * step, head=(-6.0 + 2.0 * step, 9.0 * math.sin(2.0 * math.pi * u)), sway=0.015 * math.sin(2.0 * math.pi * u),
                 limp=0.0, collar=collar)


def wounded_crawl(R, spec, u, pose):
    """Crawling on his back, head first: his right heel is set down near him and pushes him along
    (CRAWL_STROKE while it is down, over CRAWL_DOWN of the cycle), then is lifted and drawn up again.
    His left leg trails."""
    up = 1.0 - CRAWL_DOWN                # the cycle starts with the leg out, as he lies: first it is drawn up
    if u < up:
        t = smooth(u / up)
        draw, slide, lift = smooth(u / (0.35 * up)), CRAWL_STROKE * (1.0 - t) - 0.05, 0.06 * math.sin(math.pi * t)
    else:
        t = (u - up) / CRAWL_DOWN
        draw, slide, lift = 1.0 - smooth((t - 0.8) / 0.2), CRAWL_STROKE * t - 0.05, 0.0      # at the end the leg lies out again
    heave = math.sin(math.pi * max(0.0, (u - up) / CRAWL_DOWN))
    return lying(R, tilt=LIE_TILT + 2.5 * heave, draw=draw, slide=slide, lift=lift, head=(8.0 * heave, -5.0 * math.sin(2.0 * math.pi * u)),
                 sway=0.012 * math.sin(2.0 * math.pi * u))


CRAWL_DOWN = 0.55
CRAWL_SECONDS = 1.6


def drag_walk(R, spec, u, pose):
    """Dragging a man by his collar, walking backwards: hips and trunk are KayKit's crouch played
    backwards (the spec's time), lower and bent further; the steps are written out (`steps`); both
    hands hold the collar's point against the root; the rifle hangs at his left side, muzzle down."""
    rest = R.rest
    pose = {b: (pose[b] if b in ('root', 'hips', 'spine', 'chest', 'head') else (Quaternion(), Vector())) for b in rest}
    at = fk(rest, pose)['hips'].to_translation()
    move(rest, pose, 'hips', Vector((at.x * 0.5, DRAG_HIPS[0], DRAG_HIPS[1] + 0.5 * (at.z - R.crouch))))
    turn(rest, pose, 'hips', X_AXIS, DRAG_BEND[0])
    turn(rest, pose, 'spine', X_AXIS, DRAG_BEND[1])
    turn(rest, pose, 'head', X_AXIS, -30.0)
    for n, (ankle, swing) in steps(rest, u, DRAG_STEP, 0.08, DRAG_DUTY, DRAG_FEET).items():
        s = 1.0 if n == 'l' else -1.0
        solve_leg(rest, pose, n, ankle + Vector((0.05 * s, 0.0, 0.0)), Vector((0.7 * s, -1.0, 0.4)))
        face(rest, pose, 'foot.' + n, Quaternion(Vector((0.0, 0.0, 1.0)), math.radians(9.0 * s)))
    rifle_at(R, pose, (-0.46, -0.20, 0.08), -8.0, -76.0, 0.3)
    heave = 0.012 * math.sin(4.0 * math.pi * u)
    P = fk(rest, pose)
    for n, s in (('l', 1.0), ('r', -1.0)):
        solve_arm(rest, pose, P, n, Vector((COLLAR_HALF * s, -DRAG_REACH, DRAG_UP + heave)), Vector((0.8 * s, 0.5, 0.1)))
    return pose


DRAG_FEET = 0.12                # the middle of the dragger's steps, against his root
DRAG_HIPS = (0.16, 0.60)        # his hips in the drag: behind his root, and their height
DRAG_BEND = (10.0, 22.0)        # degrees his hips and his spine bend beyond the crouch

SPECS += [
    ('DragWalk',       'Crouching', authored(drag_walk),       DRAG_SECONDS,  lambda u: 1.0 - u, True),
    ('FallWounded',    'Death_A',   authored(fall_wounded),    1.0,           1.0, False),
    ('WoundedLie',     'Death_A',   authored(wounded_lie),     3.2,           1.0, True),
    ('WoundedDragged', 'Death_A',   authored(wounded_dragged), DRAG_SECONDS,  1.0, True),
    ('WoundedCrawl',   'Death_A',   authored(wounded_crawl),   CRAWL_SECONDS, 1.0, True),
]


# ------------------------------------------------------------ the actions
def spec_seconds(spec, clips):
    return spec[3] if spec[3] is not None else clips[spec[1]].seconds


def load_foreign(retarget):
    """Every source the specs name that is not KayKit's, before anything asks how long it is."""
    for spec in SPECS:
        retarget.clip(spec[1])


def write_action(arm, retarget, spec, clips):
    name = spec[0]
    frames = max(2, int(round(spec_seconds(spec, clips) * FPS)))
    keys = {}
    for i in range(frames + 1):
        pose = retarget(spec, i / float(frames))
        for b, (q, l) in pose.items():
            k = keys.setdefault(b, ([], []))
            if k[0] and k[0][-1].dot(q) < 0.0:
                q = Quaternion((-q.w, -q.x, -q.y, -q.z))
            k[0].append(q)
            k[1].append(l)
    act = bpy.data.actions.new('new_' + name)   # a source action may hold the name yet
    act.use_fake_user = True
    slot = act.slots.new(id_type='OBJECT', name=arm.name)
    strip = act.layers.new('Layer').strips.new(type='KEYFRAME')
    bag = strip.channelbag(slot, ensure=True)

    def curve(path, index, group, values):
        fc = bag.fcurves.new(path, index=index, group_name=group)
        fc.keyframe_points.add(len(values))
        flat = []
        for f, v in enumerate(values):
            flat += [f, v]
        fc.keyframe_points.foreach_set('co', flat)
        for kp in fc.keyframe_points:
            kp.interpolation = 'LINEAR'
        fc.update()

    for b, (qs, ls) in keys.items():
        for i in range(4):
            curve('pose.bones["%s"].rotation_quaternion' % b, i, b, [q[i] for q in qs])
        if b in ('root', 'hips', 'Gun') or b in SIDE_ARMS:
            for i in range(3):
                curve('pose.bones["%s"].location' % b, i, b, [l[i] for l in ls])
    return act, slot


def merge_materials(soldier, slots):
    """One material for the whole soldier, so a soldier is one draw in each pass: colour G says
    which palette slot a face is (SF_Unit's _UsePalette, SFMaterialLibrary.BuildPalette). Corners,
    not vertices: a part's faces can share a vertex and still differ in slot."""
    me = soldier.data
    for slot in slots:
        if slot in NO_PALETTE:
            raise RuntimeError('the palette cannot draw slot %s' % slot)
    index = [X.S.MAT_INDEX[s] / 255.0 for s in slots]
    old = me.color_attributes['Col']
    col = [tuple(old.data[v].color) for v in range(len(me.vertices))]
    new = me.color_attributes.new('Pal', 'FLOAT_COLOR', 'CORNER')
    for poly in me.polygons:
        for li in poly.loop_indices:
            c = col[me.loops[li].vertex_index]
            new.data[li].color = (c[0], index[poly.material_index], c[2], c[3])
    me.color_attributes.remove(me.color_attributes['Col'])
    me.color_attributes['Pal'].name = 'Col'
    me.color_attributes.active_color = me.color_attributes['Col']
    me.materials.clear()
    me.materials.append(bpy.data.materials.new('palette'))
    me.polygons.foreach_set('material_index', [0] * len(me.polygons))
    me.update()


def export(arm, soldier, retarget, clips, out_dir, kind='TROOPER'):
    # Only the Trooper's file carries clips: the other infantry stand on the same skeleton and play them
    # (SoldierRigBuilder gives them all one controller), so five sets of the same clips are never loaded.
    scene = bpy.context.scene
    scene.render.fps = FPS
    merge_materials(soldier, [m.name for m in soldier.data.materials])
    source = list(bpy.data.actions)
    made = [write_action(arm, retarget, s, clips) for s in SPECS] if kind == 'TROOPER' else []
    for a in source:
        bpy.data.actions.remove(a)
    for a, _ in made:
        a.name = a.name[len('new_'):]
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'
    if made:
        arm.animation_data_create()
        arm.animation_data.action = made[0][0]
        arm.animation_data.action_slot = made[0][1]
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    soldier.select_set(True)
    bpy.context.view_layer.objects.active = arm
    path = os.path.join(out_dir, 'SF_%s_RIG.fbx' % kind)
    done = bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'ARMATURE', 'MESH'},
        apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y', bake_space_transform=False,
        mesh_smooth_type='FACE', use_mesh_modifiers=False, colors_type='LINEAR',
        add_leaf_bones=False, use_armature_deform_only=False,
        bake_anim=bool(made), bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_step=1.0, bake_anim_simplify_factor=1.0,
        path_mode='STRIP')
    assert done == {'FINISHED'}, path
    print('EXPORTED %s  %.2f MB, %d clips' % (path, os.path.getsize(path) / 1e6, len(made)))


# ------------------------------------------------------------ the picture
ROW = 5.4  # metres between a sheet's rows, so no figure stands on the label behind it


def label(scene, text, at, yaw):
    cu = bpy.data.curves.new(text, 'FONT')
    cu.body = text
    cu.size = 0.3
    cu.align_x = 'CENTER'
    ob = bpy.data.objects.new(text, cu)
    ob.location = at
    ob.rotation_euler = (math.radians(60), 0.0, yaw)
    scene.collection.objects.link(ob)
    if 'label' not in bpy.data.materials:
        mat = bpy.data.materials.new('label')
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes['Principled BSDF']
        bsdf.inputs['Base Color'].default_value = (1.0, 1.0, 0.8, 1.0)
        bsdf.inputs['Emission Color'].default_value = (1.0, 1.0, 0.8, 1.0)
        bsdf.inputs['Emission Strength'].default_value = 1.0
    cu.materials.append(bpy.data.materials['label'])


def preview(arm, soldier, poses, path, yaw_deg=25.0, columns=6):
    """`poses`: (label, pose). A sheet of the soldier, one figure a pose."""
    scene = bpy.context.scene
    yaw = math.radians(yaw_deg)
    across = Vector((math.cos(yaw), math.sin(yaw), 0.0))
    back = Vector((-math.sin(yaw), math.cos(yaw), 0.0))
    for i, (name, pose) in enumerate(poses):
        a = arm.copy()
        m = soldier.copy()
        scene.collection.objects.link(a)
        scene.collection.objects.link(m)
        m.parent = a
        m.modifiers['Armature'].object = a
        set_pose(a, pose)
        a.location = across * ((i % columns) * 3.1) + back * ((i // columns) * ROW)
        label(scene, name, a.location - back * 1.25 + Vector((0.0, 0.0, 0.02)), yaw)
    arm.hide_render = soldier.hide_render = True
    rows = (len(poses) + columns - 1) // columns
    mid = across * ((columns - 1) * 1.55) + back * ((rows - 1) * ROW * 0.5 - 0.3) + Vector((0.0, 0.0, 0.5))

    if 'team' in bpy.data.materials:
        bsdf = bpy.data.materials['team'].node_tree.nodes.get('Principled BSDF')
        bsdf.inputs['Base Color'].default_value = (0.08, 0.28, 0.75, 1.0)
    bpy.ops.mesh.primitive_plane_add(size=120.0, location=(mid.x, mid.y, 0.0))
    mat = bpy.data.materials.new('ground')
    mat.use_nodes = True
    mat.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.30, 0.32, 0.26, 1.0)
    bpy.context.active_object.data.materials.append(mat)

    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
    sun.data.energy = 3.0
    sun.rotation_euler = (math.radians(50), 0.0, math.radians(35) + yaw)
    scene.collection.objects.link(sun)
    world = bpy.data.worlds.new('w')
    world.use_nodes = True
    world.node_tree.nodes['Background'].inputs[0].default_value = (0.5, 0.55, 0.65, 1.0)
    scene.world = world

    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = columns * 3.1 * 1.02
    pitch = math.radians(33)
    view = -back * math.cos(pitch) + Vector((0.0, 0.0, math.sin(pitch)))
    cam.location = mid + view * 60.0
    cam.rotation_mode = 'QUATERNION'
    cam.rotation_quaternion = (-view).to_track_quat('-Z', 'Y')
    scene.collection.objects.link(cam)
    scene.camera = cam
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 12
    scene.render.resolution_x = 1800
    scene.render.resolution_y = int(1800 * (rows * ROW * math.sin(pitch) + 1.8) / (columns * 3.1 * 1.02))
    scene.render.filepath = path
    assert bpy.ops.render.render(write_still=True) == {'FINISHED'}


def stride(retarget, rest, clips):
    """How fast the feet move over the ground in the walking clips, metres a second at the clip's own
    speed: the sole furthest down its cycle, while it is planted (SoldierRigView follows it)."""
    for spec in SPECS:
        if spec[0] not in ('Walk', 'Run', 'Sneak', 'CrouchWalk', 'Crawl', 'DragWalk') and not spec[0].endswith(('Back', 'Left', 'Right')) or spec[0].startswith('Fall'):
            continue
        seconds = spec_seconds(spec, clips)
        frames = max(8, int(round(seconds * FPS)))
        across = spec[0].endswith(('Left', 'Right'))  # the way he goes: his side, or ahead
        path = {'l': [], 'r': []}
        for i in range(frames):
            P = fk(rest, retarget(spec, i / float(frames)))
            for n in ('l', 'r'):
                f = P['foot.' + n].to_translation()
                path[n].append((f.x if across else f.y, f.z))
        speeds = []
        for n in ('l', 'r'):
            low = min(z for _, z in path[n])
            for i in range(frames):
                y0, z0 = path[n][i]
                y1, _ = path[n][(i + 1) % frames]
                if z0 < low + 0.03:
                    speeds.append(abs(y1 - y0) * frames / seconds)
        speeds.sort()
        print('STRIDE %-11s %.2f s a cycle, feet planted %2d%% of it, %.2f m/s (median), %.2f (upper quarter)' % (
            spec[0], seconds, 50 * len(speeds) / frames, speeds[len(speeds) // 2], speeds[3 * len(speeds) // 4]))


def check(retarget, rest, clips):
    """What can be read from numbers, per clip over its length: how far each hand on the rifle
    misses it (target under 2 cm), how much of each arm's length it uses (target under 0.95: no
    arm at full stretch), the largest step an elbow takes in one frame, the seam between a
    looping clip's ends, the rifle's pitch and yaw at a quarter of the clip, and the soles' height."""
    print('CHECK clip        r miss l miss  r reach l reach  elbow step  seam  pitch   yaw  soles low..high')
    grip, fore = g2b(GRIP), g2b(FOREGRIP)
    rg = rest['Gun'][0]
    for spec in SPECS:
        held = spec[2]
        frames = max(2, int(round(spec_seconds(spec, clips) * FPS)))
        miss = {'r': 0.0, 'l': 0.0}
        reach = {'r': 0.0, 'l': 0.0}
        soles = []
        step = seam = pitch = yaw = 0.0
        elbows = first = None
        for i in range(frames + 1):
            u = i / float(frames)
            P = fk(rest, retarget(spec, u))
            rifle = P['Gun'] @ rg.inverted()
            h = held(u) if callable(held) else held
            for side, want in (('r', h['right']), ('l', h['left'])):
                hand = P['hand.' + side].to_translation()
                if want == 'grip' or want == 'fore':
                    if not (side == 'l' and 'left_path' in h):
                        miss[side] = max(miss[side], (hand - rifle @ (grip if want == 'grip' else fore)).length)
                length = sum(arm_lengths(rest, side))
                reach[side] = max(reach[side], (hand - P['upperarm.' + side].to_translation()).length / length)
            now = (P['lowerarm.l'].to_translation(), P['lowerarm.r'].to_translation())
            if elbows is not None:
                step = max(step, (now[0] - elbows[0]).length, (now[1] - elbows[1]).length)
            else:
                first = now
            elbows = now
            for n in ('l', 'r'):
                soles.append(P['foot.' + n].to_translation().z - rest['foot.' + n][0].to_translation().z)
            if i == frames // 4:
                d = rifle.to_3x3() @ Vector((0.0, -1.0, 0.0))
                pitch = math.degrees(math.asin(max(-1.0, min(1.0, d.z))))
                yaw = math.degrees(math.atan2(-d.x, -d.y))
        if spec[5]:
            seam = max((elbows[0] - first[0]).length, (elbows[1] - first[1]).length)
        print('CHECK %-11s %6.3f %6.3f  %7.2f %7.2f  %10.3f %5.3f %6.1f %5.1f  %5.2f..%.2f' % (
            spec[0], miss['r'], miss['l'], reach['r'], reach['l'], step, seam, pitch, yaw, min(soles), max(soles)))
    check_wounded(retarget, rest, clips)
    stride(retarget, rest, clips)


def pose_gap(rest, a, b):
    """How far two poses are apart: the largest distance between a bone's two places (m), the largest
    angle between its two turns (degrees)."""
    Pa, Pb = fk(rest, a), fk(rest, b)
    far = max((Pa[k].to_translation() - Pb[k].to_translation()).length for k in rest)
    ang = max(math.degrees(Pa[k].to_quaternion().rotation_difference(Pb[k].to_quaternion()).angle) for k in rest)
    return far, min(ang, 360.0 - ang)


def check_wounded(retarget, rest, clips):
    """The drag and the wounded in numbers: the hands on the collar's point, where the dragged man's
    collar is against his root (the game stands him that far, plus DRAG_REACH, before the one who drags
    him), how far apart the lying poses are that blend into each other, and the two new gaits' speed
    over the ground."""
    by = {s[0]: s for s in SPECS}
    frames = lambda name: max(2, int(round(spec_seconds(by[name], clips) * FPS)))
    miss = 0.0
    n = frames('DragWalk')
    speeds = []
    was = None
    for i in range(n + 1):
        u = i / float(n)
        P = fk(rest, retarget(by['DragWalk'], u))
        for k, s in (('l', 1.0), ('r', -1.0)):
            miss = max(miss, (P['hand.' + k].to_translation() - Vector((COLLAR_HALF * s, -DRAG_REACH, DRAG_UP))).length - 0.0125)
        down = steps(rest, u, DRAG_STEP, 0.08, DRAG_DUTY, DRAG_FEET)
        now = {k: P['foot.' + k].to_translation().y for k in 'lr'}
        if was is not None:
            speeds += [abs(now[k] - was[0][k]) * n / spec_seconds(by['DragWalk'], clips) for k in 'lr' if down[k][1] == 0.0 and was[1][k][1] == 0.0]
        was = (now, down)
    print('DRAG  DragWalk: hands hold a point %.2f m before his root, %.3f m up, %.2f m either side (missed by up to %.3f m beyond its 1.2 cm heave)' % (
        DRAG_REACH, DRAG_UP, COLLAR_HALF, max(0.0, miss)))
    print('FEET  DragWalk       %.2f m/s over the ground at speed 1 (%.2f m a step, each foot down %.0f%% of the %.3f s cycle; the standing foot was measured at %.2f)' % (
        DRAG_STEP / (DRAG_DUTY * spec_seconds(by['DragWalk'], clips)), DRAG_STEP, 100 * DRAG_DUTY, spec_seconds(by['DragWalk'], clips), sum(speeds) / len(speeds)))
    n = frames('WoundedDragged')
    back, up = [], []
    for i in range(n + 1):
        c = collar_of(retarget, retarget(by['WoundedDragged'], i / float(n)))
        back.append(c.y)
        up.append(c.z)
    lie = collar_of(retarget, retarget(by['WoundedLie'], 0.0))
    print('DRAG  WoundedDragged: his collar lies %.3f..%.3f m behind his root (root-to-collar), %.3f..%.3f m up; lying (WoundedLie) it is %.3f m behind, %.3f up' % (
        min(back), max(back), min(up), max(up), lie.y, lie.z))
    print('DRAG  so the dragged man\'s root stands %.2f m before the dragger\'s root (%.2f + %.2f), both facing the same way' % (
        DRAG_REACH + retarget.collar_back, DRAG_REACH, retarget.collar_back))
    n = frames('WoundedCrawl')
    seconds = spec_seconds(by['WoundedCrawl'], clips)
    v = []
    was = None
    for i in range(n + 1):
        u = i / float(n)
        y = fk(rest, retarget(by['WoundedCrawl'], u))['foot.r'].to_translation().y
        if was is not None and 1.0 - CRAWL_DOWN + 1.0 / n - 1e-6 <= u <= 1.0 - 0.2 * CRAWL_DOWN:
            v.append(abs(y - was) * n / seconds)
        was = y
    print('FEET  WoundedCrawl   %.2f m/s over the ground while his heel pushes (%.2f m a push, the heel down %.0f%% of the %.2f s cycle); he goes head first, against his forward' % (
        sum(v) / len(v), CRAWL_STROKE, 100 * CRAWL_DOWN, seconds))
    for a, ua, b, ub in (('FallWounded', 1.0, 'WoundedLie', 0.0), ('WoundedLie', 0.0, 'WoundedDragged', 0.0), ('WoundedLie', 0.0, 'WoundedCrawl', 0.0),
                         ('WoundedDragged', 0.0, 'WoundedCrawl', 0.0), ('WoundedLie', 0.5, 'WoundedDragged', 0.5), ('WoundedLie', 0.5, 'WoundedCrawl', 0.5),
                         ('Idle', 0.0, 'FallWounded', 0.0), ('CrouchIdle', 0.0, 'DragWalk', 0.0)):
        far, ang = pose_gap(rest, retarget(by[a], ua), retarget(by[b], ub))
        print('JOIN  %-14s %.1f to %-14s %.1f: bones up to %.3f m and %5.1f degrees apart' % (a, ua, b, ub, far, ang))


INFANTRY = {'TROOPER': B.build_trooper, 'MARKSMAN': R.build_marksman, 'THUMPER': R.build_thumper,
            'SCORCHER': R.build_scorcher, 'ROCKETEER': R.build_rocketeer, 'GUNNER': R.build_gunner}


def main():
    argv = sys.argv[sys.argv.index('--') + 1:]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    arm, actions = load_sources()
    rest_src = capture_rest(arm)
    fit_skeleton(arm)
    rest = capture_rest(arm)
    clips = {name: Clip(a) for name, a in actions.items()}
    retarget = Retarget(rest_src, rest, clips)
    bpy.context.scene.render.fps = FPS
    load_foreign(retarget)
    # The type goes last: preview <png> [view] [TYPE], export <dir> [TYPE].
    kind = argv[-1] if argv[-1] in INFANTRY else 'TROOPER'
    soldier, tris = build_soldier(arm, INFANTRY[kind](), kind)
    print('SOLDIER %d triangles, %d bones' % (tris, len(arm.data.bones)))
    if argv[0] == 'preview':
        at = {'Walk': 0.25, 'Run': 0.25, 'Sneak': 0.25, 'CrouchWalk': 0.25, 'Crawl': 0.25, 'Fire': 0.05,
              'Reload': 0.35, 'Throw': 0.45, 'Stab': 0.45, 'Dive': 0.5, 'Vault': 0.4, 'Hit': 0.3}
        poses = [(s[0], retarget(s, at.get(s[0], 0.0))) for s in SPECS]
        view = argv[2] if len(argv) > 2 and argv[2] in ('front', 'side', 'back') else 'front'
        preview(arm, soldier, poses, os.path.abspath(argv[1]), {'front': 25.0, 'side': 80.0, 'back': 155.0}[view])
    elif argv[0] == 'export':
        export(arm, soldier, retarget, clips, os.path.abspath(argv[1]), kind)
    elif argv[0] == 'stride':
        stride(retarget, rest, clips)
    elif argv[0] == 'check':
        check(retarget, rest, clips)


if __name__ == '__main__':
    main()
