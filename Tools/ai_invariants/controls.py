#!/usr/bin/env python3
"""Backlog 80's controls: every planted break must fail the check, every harmless idiom must pass.

Plants one probe at a time into a scratch copy of Commander.cs (never Assets/), compiles it with
`Tools/offline_compile.py --use`, and reads the exit code and the rule named. Then checks the driver's own
paths (a peer's file only warns, a bad table line or an analyzer crash never blocks). ~5 s a probe.
Run after any change to AiInvariants.cs, check.py or the table: python3 Tools/ai_invariants/controls.py
Exit 0 when every control holds.
"""
import os
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
TARGET = 'Assets/StarForge/Scripts/AI/Commander.cs'
AT = "        bool Barred(Vector2 p)\n        {\n"

# (name, rule it must fail with or None to pass, line put first in Barred(), or (old, new) replaced in the file)
PROBES = [
    ('enemy without Sees', 'SFAI2', 'foreach (var x in w.units) { if (x == null || x.dying) continue; if ((x.pos - p).magnitude < 10f && x.team != team) return true; }'),
    ('any enemy, by type', 'SFAI2', 'foreach (var u in w.units) { if (u.team == team || u.dying) continue; if (u.Type != UnitType.Ore) continue; return true; }'),
    ('a flag from enemies', 'SFAI2', 'bool e0 = false; foreach (var u in w.units) { if (u.team == team) continue; e0 = true; } if (e0) return true;'),
    ('a count of all', 'SFAI2', 'int n0 = 0; foreach (var u in w.units) n0++; if (n0 > 900) return true;'),
    ('Visible on a unit', 'SFAI2', 'foreach (var u in w.units) { if (u.team == team) continue; if (!w.Visible(team, u.pos)) continue; single.Add(u); }'),
    ('filter on a derived local', 'SFAI2', 'foreach (var u in w.units) { var t2 = u.target; if (t2 != null && t2.team == team) single.Add(u); }'),
    ('Sees on another unit', 'SFAI2', 'foreach (var u in w.units) { if (!w.Sees(team, u.target)) continue; single.Add(u); }'),
    ('a mutating call before the filter', 'SFAI2', 'foreach (var u in w.units) { bool gone = single.Remove(u); if (u.team != team) continue; }'),
    ('a loop after a filtered one', 'SFAI2', 'for (int i = 0; i < w.units.Count; i++) { var e1 = w.units[i]; if (e1.team != team) continue; single.Add(e1); } '
                                            'foreach (var u in w.units) { { int k = 0; k++; } single.Add(u); }'),
    ('units outside a loop', 'SFAI2', 'if (w.units.Count > 900) return true;'),
    ('the enemy fog', 'SFAI1', 'if (w.Visible(1 - team, p)) return true;'),
    ('the enemy last-look grid', 'SFAI1', 'if (w.Staleness(1 - team, p) > 0f) return true;'),
    ('a local named team', 'SFAI1', '{ int team = 1 - this.team; if (w.Visible(team, p)) return true; }'),
    ('a World helper handed the world', 'SFAI1', 'if (StarForge.World.MechArmoury.Read(w, team).enemyMech) return true;'),
    ('a GameWorld member not in the table', 'SFAI1', 'if (GameWorld.CheatOreGift < 0) return true;'),
    ('an unpaid order', 'SFAI3', 'if (focusTarget != null) w.CmdStop(Single(focusTarget));'),
    ('a write to a unit', 'SFAI4', 'if (focusTarget != null) focusTarget.hp = 0f;'),
    ('a second leak in an allowed loop', 'SFAI2', (
        '                if (n != null && !n.dying && n.Type == UnitType.Ore && n.oreLeft > 0) { minedOut = false; break; }\n',
        '            {\n                if (n != null && n.team != team && n.hp > 0f) minedOutCheckAt = w.time;\n'
        '                if (n != null && !n.dying && n.Type == UnitType.Ore && n.oreLeft > 0) { minedOut = false; break; }\n            }\n')),
    # Harmless idioms: must pass.
    ('ok: enemies filtered by Sees', None, 'foreach (var x in w.units) { if (x == null || x.team == team) continue; if (!w.Sees(team, x)) continue; if ((x.pos - p).magnitude < 3f) return true; }'),
    ('ok: own units in a gate', None, 'foreach (var x in w.units) if (x != null && x.team == team && x.Type == UnitType.Foundry && (x.pos - p).magnitude < 3f) return true;'),
    ('ok: a break before any filter', None, 'foreach (var x in w.units) { if (single.Count > 3) break; if (x == null || x.team != team) continue; single.Add(x); }'),
    ('ok: ore filtered by Visible', None, 'foreach (var x in w.units) { if (x == null || x.Type != UnitType.Ore) continue; if (!w.Visible(team, x.pos)) continue; if ((x.pos - p).magnitude < 3f) return true; }'),
    ('ok: if (Pay(...)) order', None, 'if (focusTarget != null && Pay(1, "x")) w.CmdStop(Single(focusTarget));'),
    ('ok: a paid local', None, '{ bool paid = Pay(1, "x"); if (!paid) return false; w.CmdStop(Single(focusTarget)); }'),
]


def run_probe(src, probe, scratch):
    name, rule, plant = probe
    if isinstance(plant, tuple):
        assert src.count(plant[0]) == 1, name
        text = src.replace(plant[0], plant[1])
    else:
        assert src.count(AT) == 1
        text = src.replace(AT, AT + '            ' + plant + '\n')
    copy = os.path.join(scratch, 'Commander.cs')
    with open(copy, 'w') as fh:
        fh.write(text)
    p = subprocess.run([sys.executable, 'Tools/offline_compile.py', '--use', TARGET + '=' + copy],
                       cwd=ROOT, capture_output=True, text=True)
    fails = [l for l in p.stdout.splitlines() if l.startswith('ai-invariants: FAIL ')]
    errs = [l for l in p.stdout.splitlines() if ' error ' in l]
    if errs:
        return False, 'probe does not compile: ' + errs[0][:200]
    if rule is None:
        return p.returncode == 0 and not fails, 'exit %d, %d FAIL line(s)' % (p.returncode, len(fails))
    named = [l for l in fails if (' %s ' % rule) in l]
    return p.returncode == 1 and bool(named), 'exit %d, %s' % (p.returncode, (named or fails or ['no FAIL line'])[0][15:140])


def driver_checks():
    """check.py's own paths, without the compiler."""
    sys.path.insert(0, HERE)
    import check
    out = []
    hit = ('Assets/StarForge/Scripts/AI/Commander.cs(10,5): warning SFAI2: '
           'SFAI2|Assets/StarForge/Scripts/AI/Commander.cs|Commander.Zz|probe\n'
           'warning SFAI9: SFAI9|-|-|ran: 1 type(s) in scope\n')
    bad, lines = check.judge(hit, '', lambda p: False, False)
    out.append(('a peer file only warns', not bad and any('warning SFAI2' in l for l in lines)))
    bad, lines = check.judge(hit, '', lambda p: True, False)
    out.append(('a checked file fails', bad))
    bad, lines = check.judge('warning CS8034: Unable to load Analyzer assembly /x/AiInvariants-1.dll : boom\n', '', lambda p: True, True)
    out.append(('an analyzer that will not load: NOT RUN', not bad and 'NOT RUN' in lines[0]))
    bad, lines = check.judge('', '', lambda p: True, True)
    out.append(('no sign it ran: NOT RUN', not bad and 'NOT RUN' in lines[0]))
    keep = check.TABLE
    with tempfile.NamedTemporaryFile('w', suffix='.txt', delete=False) as fh:
        fh.write('allow SFAI2 Commander.cs Commander.Zz one not a number\n')
    try:
        check.TABLE = fh.name
        bad, lines = check.judge(hit, '', lambda p: False, False)
        out.append(('a bad allow line is told, blocks nothing', not bad and any('table problem' in l for l in lines)))
    finally:
        check.TABLE = keep
        os.remove(fh.name)
    return out


def main():
    src = open(os.path.join(ROOT, TARGET)).read()
    failed = 0
    with tempfile.TemporaryDirectory(prefix='sf_ai_controls_') as scratch:
        for probe in PROBES:
            ok, why = run_probe(src, probe, scratch)
            failed += not ok
            print('%-4s %-36s %s' % ('ok' if ok else 'BAD', probe[0], why))
    for name, ok in driver_checks():
        failed += not ok
        print('%-4s %s' % ('ok' if ok else 'BAD', name))
    print('controls: %s (%d of %d held)' % ('all held' if not failed else 'FAILED', len(PROBES) + 5 - failed, len(PROBES) + 5))
    sys.exit(1 if failed else 0)


if __name__ == '__main__':
    main()
