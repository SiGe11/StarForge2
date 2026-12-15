"""check_parts.py -- floating parts and flush faces of built models, and what a change did to them.

    Blender --background --factory-startup --python-exit-code 1 --python Tools/blender/check_parts.py -- \
        NAME [NAME ...] [--against DIR] [--plant D]

Builds each model in memory with the builders beside this file (nothing is written) and reads, per part:
  GAP       its smallest distance to any other part (from its vertices to their faces and from theirs
            to its own), when over 5 mm with no edge through another part and no vertex inside one:
            the part hangs in the air (a glow band stood off its drum on purpose reads here too);
  COPLANAR  how many of its faces lie within 1 mm of another part's face looking the same way: the two
            z-fight wherever both are seen;
  off       how far it stands from the others over most of itself: the 90th percentile of its vertices'
            distances to the nearest other part. GAP is the smallest distance, so a part still touching
            at one corner while what it lies on has drawn back under the rest reads GAP 0 (a glow band
            over a drum whose rim was rounded away under it).
Most models carry flags that are meant or never seen, so a run alone only lists them. `--against DIR`
(another copy of this folder: `git archive HEAD Tools/blender | tar -x -C <dir>` gives the committed
one, DIR = <dir>/Tools/blender) builds the same models from there too and prints only what differs;
exit 1 when a part is flagged that was not, a gap grew by over 5 mm, a seated part of unchanged shape
(same vertex count, `off` at most 10 cm before) stands off over 5 mm more than it did, or a model's
builder is missing. A larger part's `off` is mostly its own size, so its growth is only listed
(`farther`); a part whose own shape changed is not compared on it (its vertices are other points): the
run says how many were. Rounding a mass moves what lies on it a little farther: read the list, do not
expect it empty.
`--plant D` is the control: a 6 cm needle D metres over the model's topmost vertex and a plate flush in its widest
level face must both be read back (the needle's gap as D, its `off` as D + its 6 cm height), and the run
exits 1 saying so.
Exit 1 too when a model has no parts (nothing examined is not a pass).
"""
import os
import sys

from mathutils import Vector
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
MODULES = ('build_models', 'build_models_ext', 'build_roster', 'build_mechs')
GAP, FLUSH = 0.005, 0.001
SEATED = 0.10   # a part within this of the others over 90% of itself lies on something: `off` is then its standoff
DIRS = [Vector(d).normalized() for d in ((1, .13, .07), (-.11, 1, .17), (.05, -.19, 1))]


def load(src):
    """The builder modules of `src`, imported fresh (a second copy must not get the first's)."""
    src = os.path.abspath(src)
    for key, mod in list(sys.modules.items()):
        if os.path.dirname(os.path.abspath(getattr(mod, '__file__', None) or '/')) != src and key not in MODULES + ('sf_model',):
            continue
        if key != '__main__':
            del sys.modules[key]
    sys.path.insert(0, src)
    try:
        mods = [__import__(m) for m in MODULES]
        return __import__('sf_model'), mods
    finally:
        sys.path.remove(src)


def builder(mods, name):
    for m in mods:
        fn = getattr(m, 'build_' + name.lower(), None)
        if fn:
            return fn
    return None


def crossings(bvh, p, d):
    n = 0
    while True:
        hit = bvh.ray_cast(p, d)[0]
        if hit is None:
            return n
        n, p = n + 1, hit + d * 1e-6


def inside(bvh, p):
    return sum(crossings(bvh, p, d) % 2 for d in DIRS) >= 2


def measure(S, model, plant=None):
    """One record a part: slot, group, box centre, gap (m; 0 when it touches) and coplanar faces."""
    parts, groups = list(model.parts), list(model.part_groups)
    if plant is not None:
        top = max((v.co for p in parts for v in p.verts), key=lambda co: co.y)
        # A level face of any part: a tyre's facets are tilted, and a level plate is flush with none of them.
        for p in parts:
            p.normal_update()
        face = max((f for p in parts for f in p.faces if f.normal.y > 0.9999), key=lambda f: f.calc_area())
        c = face.calc_center_median()
        # A needle, not a cube: its top's nearest point is then the model's top vertex whatever lies round it.
        parts.append(S.box((top.x, top.y + plant + 0.03, top.z), (0.0005, 0.03, 0.0005), 'team', bevel_w=0.0))
        parts.append(S.box((c.x, c.y - 0.01, c.z), (0.02, 0.01, 0.02), 'team', bevel_w=0.0))
        groups += ['', '']
    for p in parts:
        p.normal_update()
        p.faces.ensure_lookup_table()
    bvhs = [BVHTree.FromBMesh(p) for p in parts]
    layer = S._layer
    out, faces = [], 0
    for i, p in enumerate(parts):
        others = [j for j in range(len(parts)) if j != i]
        # Each of its vertices to the nearest other part.
        own = sorted(min([hit[3] for j in others for hit in (bvhs[j].find_nearest(v.co),) if hit[0] is not None],
                         default=0.0) for v in p.verts)
        off = own[int(0.9 * (len(own) - 1))] if own else 0.0
        # Both ways: a wide face over a small part's corner is near it at none of its own vertices.
        gap = min(own[:1]
                  + [hit[3] for j in others for v in parts[j].verts
                     for hit in (bvhs[i].find_nearest(v.co),) if hit[0] is not None], default=0.0)
        if gap > GAP:
            for e in p.edges:
                a, b = e.verts[0].co, e.verts[1].co
                d = b - a
                length = d.length
                if length < 1e-7:
                    continue
                d /= length
                if any(bvhs[j].ray_cast(a, d, length)[0] is not None for j in others):
                    gap = 0.0
                    break
        if gap > GAP and (any(inside(bvhs[j], v.co) for v in p.verts for j in others)
                          or any(inside(bvhs[i], v.co) for j in others for v in parts[j].verts)):
            gap = 0.0
        flush = 0
        for f in p.faces:
            faces += 1
            c, n = f.calc_center_median(), f.normal
            for j in others:
                hit = bvhs[j].find_nearest(c, FLUSH)
                if hit[0] is not None and hit[1].dot(n) > 0.999:
                    flush += 1
                    break
        lo = [min(v.co[k] for v in p.verts) for k in range(3)]
        hi = [max(v.co[k] for v in p.verts) for k in range(3)]
        out.append({'slot': S.MAT_NAMES[p.faces[0][layer(p)]] if p.faces else '-', 'group': groups[i] or '-',
                    'at': [(lo[k] + hi[k]) * 0.5 for k in range(3)], 'gap': gap if gap > GAP else 0.0, 'flush': flush,
                    'off': off, 'verts': len(p.verts)})
    return out, faces


def flags(r):
    return ('GAP ' if r['gap'] else '') + ('COPLANAR' if r['flush'] else '')


def line(i, r):
    return 'part %3d %-11s %-9s at (%6.2f,%6.2f,%6.2f) gap %.4f coplanar %d off %.4f  %s' % (
        i, r['slot'], r['group'], *r['at'], r['gap'], r['flush'], r['off'], flags(r))


def twin(r, before):
    """The same part in the other build: same slot and group, box centre within 5 cm."""
    best, at = None, 0.05
    for b in before:
        d = max(abs(r['at'][k] - b['at'][k]) for k in range(3))
        if b['slot'] == r['slot'] and b['group'] == r['group'] and d <= at:
            best, at = b, d
    return best


def run(src, names, plant=None):
    S, mods = load(src)
    res = {}
    for name in names:
        fn = builder(mods, name)
        if fn is None:
            res[name] = None
            continue
        S._EXPECT.clear()
        S._FLAT.clear()
        res[name] = measure(S, fn(), plant)
    return res


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    names, against, plant = [], None, None
    it = iter(argv)
    for a in it:
        if a == '--against':
            against = next(it)
        elif a == '--plant':
            plant = float(next(it))
        else:
            names.append(a)
    if not names:
        sys.exit(__doc__)
    now = run(HERE, names, plant)
    old = run(against, names) if against else {}
    bad = False
    for name in names:
        if now[name] is None or (against and old[name] is None):
            print('PARTS %s: no builder named build_%s%s' % (name, name.lower(), '' if now[name] is None else ' in ' + against))
            bad = True
            continue
        recs, faces = now[name]
        if not recs or not faces:
            print('PARTS %s: UNMEASURED, nothing examined' % name)
            bad = True
            continue
        flagged = [(i, r) for i, r in enumerate(recs) if flags(r)]
        print('PARTS %s: %d parts, %d faces examined, %d hang free, %d with flush faces' % (
            name, len(recs), faces, sum(1 for _, r in flagged if r['gap']), sum(1 for _, r in flagged if r['flush'])))
        if plant is not None:
            cube, plate = recs[-2], recs[-1]
            read = abs(cube['gap'] - plant) < 0.001 and plate['flush'] > 0 and abs(cube['off'] - plant - 0.06) < 0.001
            print('  planted: a needle %.4f m over the top reads gap %.4f and off %.4f (want %.4f), a flush plate reads %d coplanar face(s): %s' % (
                plant, cube['gap'], cube['off'], plant + 0.06, plate['flush'], 'READ BACK' if read else 'MISSED'))
            bad = True
            continue
        if not against:
            for i, r in flagged:
                print('  ' + line(i, r))
            continue
        before = old[name][0]
        same = 0
        for i, r in flagged:
            b = twin(r, before)
            if b is None:
                print('  NEW PART  ' + line(i, r))
                bad = True
            elif (r['gap'] > 0) > (b['gap'] > 0) or (r['flush'] > 0) > (b['flush'] > 0):
                print('  NEW FLAG  ' + line(i, r) + '   (was gap %.4f coplanar %d)' % (b['gap'], b['flush']))
                bad = True
            elif r['gap'] > b['gap'] + GAP:
                print('  WIDER     ' + line(i, r) + '   (was gap %.4f)' % b['gap'])
                bad = True
            elif abs(r['gap'] - b['gap']) > 0.001 or r['flush'] != b['flush']:
                print('  changed   ' + line(i, r) + '   (was gap %.4f coplanar %d)' % (b['gap'], b['flush']))
            else:
                same += 1
        # Standing off: every part, flagged or not, against its twin of the same shape.
        compared = reshaped = unmatched = 0
        for i, r in enumerate(recs):
            b = twin(r, before)
            if b is None:
                unmatched += 1
            elif b['verts'] != r['verts']:
                reshaped += 1
            else:
                compared += 1
                if r['off'] > b['off'] + GAP and b['off'] <= SEATED:
                    print('  STANDS OFF ' + line(i, r) + '   (was off %.4f)' % b['off'])
                    bad = True
                elif r['off'] > b['off'] + GAP:
                    print('  farther   ' + line(i, r) + '   (was off %.4f)' % b['off'])
        print('  standing off: %d part(s) of unchanged shape compared, %d reshaped and %d without a twin not compared' % (
            compared, reshaped, unmatched))
        gone = [(i, b) for i, b in enumerate(before) if flags(b) and not any(
            flags(r) and twin(r, [b]) is not None for r in recs)]
        for i, b in gone:
            print('  gone      ' + line(i, b))
        print('  %d flagged part(s) as before, %d no longer flagged' % (same, len(gone)))
    if plant is not None:
        sys.exit('check_parts: planted run (a control, never a pass)')
    if bad:
        sys.exit('check_parts: FAIL')
    print('check_parts: %s' % ('no new flag against ' + against if against else 'listed (compare with --against)'))


if __name__ == '__main__':
    main()
