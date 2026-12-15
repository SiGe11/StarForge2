"""Every Mech weapon on every mount it fits, against the frame that carries it.

    Blender --background --factory-startup --python-exit-code 1 --python Tools/blender/check_mounts.py -- \\
        [--against DIR] [--frames LIGHT,MEDIUM,HEAVY] [--plant D]

check_parts reads a model alone and check_sweep turns a torso over its legs: neither sees a launcher standing
in the targeting dish. This sets each weapon as the game does (left mounts mirrored, arm guns at -18, 0 and +14
degrees, Barrel and Tube at rest and at full recoil, the rotary cannon's Spin, the Flame Tower through a full
turn at 10 degrees) against all of the frame, upgrade groups included, and prints for each frame, mount, weapon
and frame group (`-` is the body) the deepest a vertex of one stands inside the other, in metres. Depths on the
body are mostly meant (a gun's block sleeves the forearm). With --against (a committed copy of this folder) it
exits 1 on a row over 5 cm and more than 1 cm deeper than there. --plant D is the control: a peg standing D in
a launcher on the medium frame's right shoulder, as group PLANT; it must read D back, and is never a pass.
Writes nothing. About a minute and a half a folder."""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import check_parts as CP
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

# MechParts.Fits, and the travel of MechView's recoil.
FIT = {'arm': ('AUTOCANNON', 'GATLING', 'LASER', 'FLAMER', 'RAILGUN'),
       'top': ('AUTOCANNON', 'MISSILES', 'MORTAR', 'LASER', 'RAILGUN', 'FLAMETOWER')}
TRAVEL = {'RAILGUN': 0.55, 'MORTAR': 0.4}
TUBE = Vector((0, math.sin(math.radians(55)), math.cos(math.radians(55))))
FLOOR, SLACK = 0.05, 0.01


def solid(part, mat):
    vs = [mat @ v.co for v in part.verts]
    lo = Vector([min(v[i] for v in vs) for i in range(3)])
    hi = Vector([max(v[i] for v in vs) for i in range(3)])
    for i, v in enumerate(part.verts):
        v.index = i
    return vs, lo, hi, BVHTree.FromPolygons(vs, [[v.index for v in f.verts] for f in part.faces])


def depth(points, tree):
    d = 0.0
    for q in points:
        if CP.inside(tree, q):
            near = tree.find_nearest(q)[0]
            if near is not None:
                d = max(d, (near - q).length)
    return d


def poses(W, name):
    """(the moving group, its matrix) at each end of its travel; (None, None) for a weapon that has none."""
    def about(g, deg, axis):
        piv = Vector(W.groups[g])
        return Matrix.Translation(piv) @ Matrix.Rotation(math.radians(deg), 4, axis) @ Matrix.Translation(-piv)
    if name == 'FLAMETOWER':
        return [('Turret', about('Turret', a, 'Y')) for a in range(0, 360, 10)]
    if name == 'GATLING':
        return [('Spin', about('Spin', a, 'Z')) for a in (0, 30)]
    if name in ('AUTOCANNON', 'RAILGUN'):
        return [('Barrel', Matrix.Translation((0, 0, -TRAVEL.get(name, 0.3) * k))) for k in (0.0, 1.0)]
    if name == 'MORTAR':
        return [('Tube', Matrix.Translation(-TUBE * TRAVEL[name] * k)) for k in (0.0, 0.5, 1.0)]
    return [(None, None)]


def measure(folder, kinds, plant=None):
    S, mods = CP.load(folder)
    BM = [m for m in mods if hasattr(m, 'FRAME_MOUNTS')][0]
    S._EXPECT.clear()
    S._FLAT.clear()
    weapons = {w: getattr(BM, 'build_w_' + w.lower())() for w in sorted(set(FIT['arm'] + FIT['top']))}
    rows, pairs = {}, 0
    for kind in kinds:
        F = BM.build_frame(kind)
        frame = [(g or '-',) + solid(p, Matrix.Identity(4)) for p, g in zip(F.parts, F.part_groups)]
        for mount, fits, xyz in BM.FRAME_MOUNTS[kind]:
            at = Vector(xyz) * BM.FRAME_SCALE[kind]
            mirror = Matrix.Diagonal(Vector((-1.0 if at.x < -0.01 else 1.0, 1, 1, 1)))
            extra = []
            if plant is not None and (kind, mount) == ('MEDIUM', 'ShoulderR'):
                body = max(weapons['MISSILES'].parts, key=lambda p: p.calc_volume())
                _, lo, hi, tree = solid(body, Matrix.Translation(at))
                hit, n = tree.ray_cast(Vector((lo.x - 1, (lo.y + hi.y) / 2, (lo.z + hi.z) / 2)), Vector((1, 0, 0)))[:2]
                peg = S.box((0, 0, 0.1 - plant), (0.01, 0.01, 0.1), 'steel', bevel_w=0.0)     # its foot D under the face it stands on
                for v in peg.verts:
                    v.co = hit + n.to_track_quat('Z', 'Y') @ v.co
                extra = [('PLANT',) + solid(peg, Matrix.Identity(4))]
            for name in FIT[fits]:
                W = weapons[name]
                worst = {}
                for pitch in ((-18, 0, 14) if fits == 'arm' else (0,)):
                    stand = Matrix.Translation(at) @ Matrix.Rotation(math.radians(pitch), 4, 'X') @ mirror
                    for n, (moving, move) in enumerate(poses(W, name)):
                        for p, g in zip(W.parts, W.part_groups):
                            if n and g != moving:
                                continue                    # it stands as in the first pose
                            vs, lo, hi, tree = solid(p, stand @ move if g and g == moving else stand)
                            for group, fvs, flo, fhi, ftree in frame + extra:
                                if any(lo[i] > fhi[i] or flo[i] > hi[i] for i in range(3)):
                                    continue
                                pairs += 1
                                if tree.overlap(ftree):
                                    worst[group] = max(worst.get(group, 0.0), depth(vs, ftree), depth(fvs, tree))
                rows[(kind, mount, name)] = worst
    return rows, pairs


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    against, plant, kinds = None, None, ['LIGHT', 'MEDIUM', 'HEAVY']
    it = iter(argv)
    for a in it:
        if a == '--against':
            against = next(it)
        elif a == '--plant':
            plant = float(next(it))
        elif a == '--frames':
            kinds = next(it).split(',')
        else:
            sys.exit('check_mounts: unknown argument %s' % a)
    old = measure(against, kinds)[0] if against else None
    new, pairs = measure(os.path.dirname(os.path.abspath(__file__)), kinds, plant)
    bad = 0
    for row, worst in new.items():
        for group in sorted(set(worst) | set(old[row] if old else ())):
            d = worst.get(group, 0.0)
            was = old[row].get(group, 0.0) if old else None
            worse = old is not None and group != 'PLANT' and d > FLOOR and d > was + SLACK
            bad += worse
            if max(d, was or 0.0) >= 0.02:
                print('MOUNT %-6s %-9s %-10s %-9s %.3f%s%s' % (row + (group, d, '' if was is None else '  was %.3f' % was, '  DEEPER' if worse else '')))
    print('check_mounts: %d weapon and mount pairs, %d part pairs looked at, %d rows deeper' % (len(new), pairs, bad))
    if plant is not None:
        got = new.get(('MEDIUM', 'ShoulderR', 'MISSILES'), {}).get('PLANT', 0.0)
        print('check_mounts: planted %.4f, read %.4f: %s (a control, never a pass)' % (plant, got, 'READ BACK' if abs(got - plant) < 0.001 else 'NOT READ BACK'))
    if bad or plant is not None or not pairs:
        sys.exit(1)


main()
