"""check_sweep.py -- what a turret turns through: HULL parts against TURRET parts over a full turn.

    Blender --background --factory-startup --python-exit-code 1 --python Tools/blender/check_sweep.py -- \
        HULL TURRET --mount Y [--step 3] [--against <a committed copy of this folder>] [--plant D]

Builds both in memory (writes nothing), stands the turret at (0, Y, 0) on the hull as PrefabBuilder
does (Mauler 1.40, Lancer 1.18: its `Turret` child's localPosition) and turns it about Y in
`--step` degree steps. For every pair of a hull part and a turret part whose surfaces cross at some
angle it prints the angles hit, the deepest a vertex of one stood inside the other (0 when only
edges crossed) and where. check_parts.py cannot see this: it reads each model at rest and alone.

Alone it only lists: a turret sits in its ring and over its deck, so most models carry pairs that
are meant. With --against it exits 1 on a pair the committed builders did not have, or one 5 mm
deeper. --plant D is the control: a post on the hull under the turret's lowest vertex, its top D
above that vertex, must be listed with depth D.
"""
import math
import os
import sys

from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import check_parts as CP   # noqa: E402  (load, builder, inside)

DEEPER = 0.005


def trees(parts, mat=None):
    out = []
    for p in parts:
        vs = [(mat @ v.co) if mat else v.co.copy() for v in p.verts]
        polys = [[v.index for v in f.verts] for f in p.faces]
        out.append((vs, BVHTree.FromPolygons(vs, polys)))
    return out


def key(S, part):
    lo = Vector((min(v.co.x for v in part.verts), min(v.co.y for v in part.verts), min(v.co.z for v in part.verts)))
    hi = Vector((max(v.co.x for v in part.verts), max(v.co.y for v in part.verts), max(v.co.z for v in part.verts)))
    c = (lo + hi) / 2
    part.faces.ensure_lookup_table()
    slot = S.MAT_NAMES[part.faces[0][S._layer(part)]] if part.faces else '-'
    return '%s@%.2f,%.2f,%.2f' % (slot, c.x, c.y, c.z)


def depth(points, bvh):
    """The deepest of `points` inside the closed surface `bvh` (0 when none is)."""
    d = 0.0
    for p in points:
        if CP.inside(bvh, p):
            near = bvh.find_nearest(p)
            if near[0] is not None:
                d = max(d, (near[0] - p).length)
    return d


def run(src, hull, turret, mount, step, plant=None):
    S, mods = CP.load(src)
    out = {}
    fh, ft = CP.builder(mods, hull), CP.builder(mods, turret)
    if not fh or not ft:
        sys.exit('check_sweep: no builder for %s' % (hull if not fh else turret))
    for d in (getattr(S, '_EXPECT', None), getattr(S, '_FLAT', None)):
        if d is not None:
            d.clear()
    H, T = fh(), ft()
    hp, tp = list(H.parts), list(T.parts)
    for p in hp + tp:
        p.verts.ensure_lookup_table()
        p.faces.ensure_lookup_table()
        for i, v in enumerate(p.verts):
            v.index = i
    if plant is not None:
        low = min((v.co for p in tp for v in p.verts), key=lambda co: (co.y, co.x, co.z))
        top = mount + low.y + plant
        post = S.box((low.x, top - 0.15, low.z), (0.06, 0.15, 0.06), 'team', bevel_w=0.0)
        post.verts.ensure_lookup_table()
        post.faces.ensure_lookup_table()
        for i, v in enumerate(post.verts):
            v.index = i
        hp.append(post)
    hk = [key(S, p) for p in hp]
    tk = [key(S, p) for p in tp]
    if plant is not None:
        hk[-1] = 'PLANTED'
    ht = trees(hp)
    angles = list(range(0, 360, step))
    for a in angles:
        m = Matrix.Translation((0.0, mount, 0.0)) @ Matrix.Rotation(math.radians(a), 4, 'Y')
        tt = trees(tp, m)
        for i, (hv, hb) in enumerate(ht):
            for j, (tv, tb) in enumerate(tt):
                if not hb.overlap(tb):
                    continue
                d = max(depth(tv, hb), depth(hv, tb))
                r = out.setdefault((hk[i], tk[j]), {'n': 0, 'd': 0.0, 'at': a})
                r['n'] += 1
                if d > r['d']:
                    r['d'], r['at'] = d, a
    return out, len(hp), len(tp), len(angles)


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    names, against, plant, mount, step = [], None, None, None, 3
    it = iter(argv)
    for a in it:
        if a == '--against':
            against = next(it)
        elif a == '--plant':
            plant = float(next(it))
        elif a == '--mount':
            mount = float(next(it))
        elif a == '--step':
            step = int(next(it))
        else:
            names.append(a)
    if len(names) != 2 or mount is None:
        sys.exit(__doc__)
    now, nh, nt, na = run(HERE, names[0], names[1], mount, step, plant)
    old = run(against, names[0], names[1], mount, step)[0] if against else {}
    bad = 0
    for (h, t), r in sorted(now.items(), key=lambda kv: -kv[1]['d']):
        was = old.get((h, t))
        tag = ''
        if against:
            if was is None:
                tag, bad = '  NEW', bad + 1
            elif r['d'] > was['d'] + DEEPER:
                tag, bad = '  DEEPER (was %.4f)' % was['d'], bad + 1
        if tag or not against or h == 'PLANTED':
            print('  hull %-28s turret %-28s %3d of %d angles, deepest %.4f at %3d deg%s'
                  % (h, t, r['n'], na, r['d'], r['at'], tag))
    if nh * nt * na == 0:
        print('SWEEP %s under %s: UNMEASURED (nothing compared)' % (names[0], names[1]))
        sys.exit(1)
    print('SWEEP %s under %s at y %.2f: %d x %d parts over %d angles, %d pairs cross%s'
          % (names[0], names[1], mount, nh, nt, na, len(now),
             (', %d new or deeper against %s' % (bad, against)) if against else ''))
    if plant is not None:
        got = max((r['d'] for (h, t), r in now.items() if h == 'PLANTED'), default=None)
        print('SWEEP planted %.4f, read %s' % (plant, 'nothing' if got is None else '%.4f' % got))
        sys.exit(1)
    if against and bad:
        sys.exit(1)


if __name__ == '__main__':
    main()
