#!/usr/bin/env python3
"""What an upgrade changed without saying so (skill: upgrade-dependency). Reads only; never drives the Editor or installs.
  python3 Tools/upgrade_check.py versions             each tool's version against the one last settled (Tools/versions.txt);
                                                      exit 1 when one moved
  python3 Tools/upgrade_check.py record NAME...       write today's version of these tools as settled
  python3 Tools/upgrade_check.py unity                after a Unity upgrade: version strings, installed Editors, physics engine,
                                                      scripting backend, creature glow, Unity Cloud link; exit 1 on a FAIL
  python3 Tools/upgrade_check.py changed REF [REF2]   Unity settings values and material keywords CHANGED or GONE since REF
                                                      (REF2: a commit; default the working tree). New keys are only counted.
  python3 Tools/upgrade_check.py python INTERPRETER   compile every tracked script with it, syntax and deprecation warnings shown
  python3 Tools/upgrade_check.py selftest             `changed` on the 6.7 upgrade must show the physics engine it lost
"""
import glob
import os
import re
import subprocess
import sys
import time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SETTINGS = ['ProjectSettings', 'Assets/Settings', 'Assets/StarForge/Settings', 'Packages/manifest.json']
NOISE = re.compile(r'(^|/)(serializedVersion|m_AssetVersion|k_Asset(Previous)?Version|m_LastMaterialVersion|m_EditorClassIdentifier)$|/m_Prefilter\w*$')
SKIP = ('ProjectSettings/ProjectAuditorSettings.asset',)   # the auditor window's own preferences
PHYSX, PLACEHOLDER = '4072204805', '3737844653'
VERSION = re.compile(r'\b\d{4}\.\d+\.\d+[abfp]\d+\b')
# Files that tell someone which Editor to open. Records and history (docs/measurements.md, docs/backlog*) stay as written.
LIVE_DOCS = ['CLAUDE.md', 'README.md', 'docs/building.md', '.claude/skills', '.claude/agents', 'Tools/*.py', 'Tools/*.sh']
ENGINE_LINE = 'Assets/StarForge/Scripts/Game/CLAUDE.md'


def git(*args):
    r = subprocess.run(['git', '-c', 'core.quotepath=off', *args], cwd=ROOT, capture_output=True)
    if r.returncode and not (args[0] == 'grep' and r.returncode == 1):   # grep: 1 = no match
        sys.exit('git ' + ' '.join(args) + ': ' + r.stderr.decode(errors='replace').strip())
    return r.stdout.decode(errors='replace')


def text(ref, path):
    """The file at a commit, or in the working tree (ref None); '' when it is not there."""
    if ref is None:
        full = os.path.join(ROOT, path)
        return open(full, encoding='utf-8', errors='replace').read() if os.path.isfile(full) else ''
    r = subprocess.run(['git', 'show', f'{ref}:{path}'], cwd=ROOT, capture_output=True)
    return r.stdout.decode(errors='replace') if r.returncode == 0 else ''


def flat(src):
    """Unity YAML (or manifest JSON) as {key path: value}. An upgrade reorders blocks, so each is known by what it is
    (a document by its m_Name, else its file id; a RefIds entry by its class); other repeated paths are numbered."""
    out, stack, seen = {}, [], {}
    all_lines, names, doc = src.splitlines(), {}, None
    for line in all_lines:
        if line.startswith('--- '):
            doc = line.split('&')[-1]
        elif line.startswith('  m_Name: ') and line[10:].strip():
            names[doc] = line[10:].strip()
    several = sum(line.startswith('--- ') for line in all_lines) > 1
    for i, line in enumerate(all_lines):
        if line.startswith(('%', '---')):
            stack = []
            if several and line.startswith('--- '):
                doc = line.split('&')[-1]
                stack = [(-1, names.get(doc, doc))]
            continue
        rid = re.match(r'^(\s*- )rid: ', line)
        if rid and i + 1 < len(all_lines):
            cls = re.search(r'type: \{class: ([^,]*), ns: ([^,]*)', all_lines[i + 1])
            while stack and stack[-1][0] >= len(rid[1]) - 1:
                stack.pop()
            if cls:
                stack.append((len(rid[1]) - 1, f'{cls[2]}.{cls[1]}'))
            continue
        m = re.match(r'^(\s*(?:- )*)"?([^":{}\[\]]+)"?:(?: (.*))?$', line)
        if not m:
            continue
        depth, key, value = len(m[1]), m[2].strip(), (m[3] or '').strip().rstrip(',')
        while stack and stack[-1][0] >= depth:
            stack.pop()
        path = '/'.join([k for _, k in stack] + [key])
        stack.append((depth, key))
        n = seen[path] = seen.get(path, 0) + 1
        out[path if n == 1 else f'{path}#{n}'] = value
    return out


def keywords(src):
    m = re.search(r'm_ValidKeywords:((?:\n  - .*)*)', src)
    return set(re.findall(r'- (\S+)', m[1])) if m else set()


def short(v):
    return v if len(v) <= 70 else v[:67] + '...'


def changed(a, b=None):
    """Report lines: (kind, text)."""
    git('rev-parse', '--verify', a + '^{commit}')
    span = [a] if b is None else [a, b]
    lines = []
    for path in sorted(git('diff', '--name-only', *span, '--', *SETTINGS).split('\n'), key=lambda p: (not p.startswith(('Pack', 'Proj')), p)):
        if not path or path.endswith('.meta') or path in SKIP:
            continue
        old, new = text(a, path), text(b, path)
        if not old or not new:
            lines.append(('file', f'{path}: ' + ('new file' if new else 'GONE')))
            continue
        fo, fn = flat(old), flat(new)
        added = sum(1 for k in fn if k not in fo)
        rows = [(k, v, fn.get(k)) for k, v in fo.items()
                if fn.get(k) != v and not NOISE.search(k.split('#')[0])]
        if not rows and not added:
            continue
        lines.append(('file', f'{path}: {len(rows)} changed or gone, {added} new'))
        for k, v, w in rows:
            lines.append(('row', f'    {k}: {short(v) or "(empty)"} -> ' + ('GONE' if w is None else short(w) or '(empty)')))
    mats = [p for p in git('diff', '--name-only', *span, '--', '*.mat').split('\n') if p]
    lost = 0
    for path in mats:
        new = text(b, path)
        gone = keywords(text(a, path)) - keywords(new) if new else set()
        if gone:
            lost += 1
            lines.append(('row', f'{path}: keywords GONE: {" ".join(sorted(gone))}'))
    lines.append(('file', f'materials: {len(mats)} differ, {lost} lost a keyword'))
    return lines


def project_version():
    return re.search(r'm_EditorVersion: (\S+)', text(None, 'ProjectSettings/ProjectVersion.txt'))[1]


def newest_backend(log):
    """'PhysX' (or another engine) the last start in this log chose, None when it kept the placeholder, '' when it says nothing."""
    if not os.path.isfile(log):
        return ''
    found = ''
    with open(log, encoding='utf-8', errors='replace') as f:
        for line in f:
            if '[Physics::Module] Initialized fallback backend' in line:
                found = None
            elif '[Physics::Module] Selected backend' in line:
                found = '?'
            elif found == '?' and '[Physics::Module] Name:' in line:
                found = line.split('Name:')[1].strip()
    return found


def check_unity():
    fails = 0

    def say(ok, what):
        nonlocal fails
        fails += ok is False
        print({True: 'ok    ', False: 'FAIL  ', None: 'look  '}[ok] + what)

    version = project_version()
    print('project: ' + version)
    installed = sorted(os.path.basename(d) for d in glob.glob('/Applications/Unity/Hub/Editor/*')
                       if os.path.isdir(os.path.join(d, 'Unity.app')))
    say(version in installed, 'installed Editors: ' + (', '.join(installed) or 'none'))
    if len(installed) > 1:   # Tools/offline_compile.py takes the last by name, whatever the project uses
        say(installed[-1] == version, f'offline_compile.py uses {installed[-1]} (last by name)')

    stale = []
    for line in git('grep', '-nIE', r'[0-9]{4}\.[0-9]+\.[0-9]+[abfp][0-9]+', '--', *LIVE_DOCS).splitlines():
        path, no, body = line.split(':', 2)
        if path.startswith('.claude/skills/upgrade-dependency/'):
            continue
        # only the places that tell someone what to open or what the project is on
        for m in VERSION.finditer(body):
            near = body[max(0, m.start() - 30):m.start()]
            if m[0] != version and re.search(r'Hub/Editor/$|Unity \**$|--editor-version $', near):
                stale.append(f'{path}:{no} says {m[0]}')
    for no, body in enumerate(text(None, ENGINE_LINE).splitlines(), 1):
        m = re.search(r'The engine is (\S+)', body)
        if m and m[1] != version:
            stale.append(f'{ENGINE_LINE}:{no} says {m[1]}')
    say(not stale, 'version strings' + (':\n        ' + '\n        '.join(stale) if stale else ' all name it'))

    backend = flat(text(None, 'ProjectSettings/DynamicsManager.asset')).get('PhysicsManager/m_CurrentBackendId', 'missing')
    say(backend == PHYSX, f'physics engine in DynamicsManager.asset: {backend}'
        + (' (PhysX)' if backend == PHYSX else ' (the PLACEHOLDER: no body moves, no ray hits)' if backend == PLACEHOLDER else ' (not PhysX 4 as known: look)'))
    for name, log in (('Editor', os.path.join(ROOT, 'Logs/Editor.log')),
                      ('player', os.path.expanduser('~/Library/Logs/StarForge/Quenchstone/Player.log'))):
        got = newest_backend(log)
        say(None if got == '' else got == 'PhysX', f'{name} log: ' + ('no physics line (not started since, or another log)' if got == ''
            else 'only the fallback backend' if got is None else 'chose ' + got))

    settings = flat(text(None, 'ProjectSettings/ProjectSettings.asset'))
    mono = settings.get('PlayerSettings/scriptingBackend/Standalone')
    say(mono == '0', f'scripting backend, Standalone: {mono} (0 = Mono, the project rule; 1 = IL2CPP)')
    dark = [p for p in glob.glob(os.path.join(ROOT, 'Assets/StarForge/Map/Creature_Glow_T*.mat'))
            if '_EMISSION' not in keywords(open(p, encoding='utf-8').read())]
    say(not dark, 'creature glow materials keep _EMISSION' if not dark else
        '_EMISSION lost on ' + ', '.join(os.path.basename(p) for p in dark))
    linked = settings.get('PlayerSettings/cloudProjectId', '')
    if linked:
        say(None, 'linked to a Unity Cloud project: since 6.7 builds of a linked project send diagnostic data unless the build profile turns it off')
    print(f'{fails} failed')
    return 1 if fails else 0


RECORD = os.path.join(ROOT, 'Tools/versions.txt')
BLENDER = '/Applications/Blender.app/Contents/MacOS/Blender'
TOOLS_PY = os.path.join(ROOT, 'Art/Source/toolsvenv/bin/python')   # made by `Tools/py setup`
PIP = 'from importlib.metadata import version as v; print(v("%s"))'
# name: command whose first version-like word is the version. The Unity ones are read from the project instead.
TOOLS = {
    'blender': [BLENDER, '--version'],
    'unity-cli': ['unity', '--version'],
    'python3': ['python3', '--version'],                       # Homebrew's: hooks, queue.py, session_commit.py
    'system-python': ['/usr/bin/python3', '--version'],        # Apple's: no numpy or Pillow script since 2026-12-23
    'tools-venv-python': [TOOLS_PY, '--version'],              # Tools/py: every script that needs numpy or Pillow
    'numpy': [TOOLS_PY, '-c', PIP % 'numpy'],
    'pillow': [TOOLS_PY, '-c', PIP % 'pillow'],
    'sound-venv-python': [os.path.join(ROOT, 'Art/Source/soundjudge/venv/bin/python'), '--version'],
    'ffmpeg': ['ffmpeg', '-version'],
    'whisper.cpp': ['whisper-cli', '--version'],
    'git': ['git', '--version'],
    'git-lfs': ['git', 'lfs', 'version'],
    'gh': ['gh', '--version'],
    'uv': ['uv', '--version'],
    'macos': ['sw_vers', '-productVersion'],
}


def tool_versions():
    """All asked at once. No thread pool: Tools/queue.py shadows the module it needs."""
    asked, out = {}, {}
    for name, cmd in TOOLS.items():
        try:
            asked[name] = subprocess.Popen(cmd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, errors='replace')
        except OSError:
            asked[name] = None
    for name, p in asked.items():
        m = None
        if p:
            try:
                said = p.communicate(timeout=30)[0]
                m = re.search(r'\d+(?:\.\d+)+', said) if p.returncode == 0 else None
            except subprocess.TimeoutExpired:
                p.kill()
        out[name] = m[0] if m else 'missing'
    return out


def current_versions():
    out = {'unity': project_version()}
    for name, v in re.findall(r'"(com\.unity\.(?!modules)[^"]+)": "([^"]+)"', text(None, 'Packages/manifest.json')):
        out[name] = v
    out.update(tool_versions())
    return out


def settled_versions():
    rows = [[c.strip() for c in line.split(';', 3)] for line in text(None, 'Tools/versions.txt').splitlines()
            if line.strip() and not line.startswith('#')]
    return {r[0]: r + [''] * (4 - len(r)) for r in rows}


def versions():
    now, was, moved = current_versions(), settled_versions(), 0
    for name in list(now) + [n for n in was if n not in now]:
        old = was[name][1] if name in was else 'not recorded'
        new = now.get(name, 'gone')
        moved += new != old
        print(f'{"same  " if new == old else "MOVED "}{name}: ' + (new if new == old else f'{old} -> {new}')
              + (f'   ({was[name][3]})' if new != old and name in was and was[name][3] else ''))
    print(f'{moved} moved')
    return 1 if moved else 0


def record(names):
    now, was = current_versions(), settled_versions()
    names = list(now) if names == ['--all'] else names
    for name in names:
        if now.get(name, 'missing') == 'missing':
            sys.exit(f'{name}: no version found; known: ' + ', '.join(now))
        was[name] = [name, now[name], time.strftime('%Y-%m-%d'), was[name][3] if name in was else '']
    head = [line for line in text(None, 'Tools/versions.txt').splitlines() if line.startswith('#')]
    with open(RECORD, 'w', encoding='utf-8') as f:
        f.write('\n'.join(head + [' ; '.join(r).rstrip(' ;') for r in was.values()]) + '\n')
    print('recorded: ' + ', '.join(f'{n} {now[n]}' for n in names))
    return 0


def check_python(interpreter):
    code = ('import sys, warnings\nwarnings.simplefilter("always")\nbad = 0\n'
            'for p in sys.stdin.read().split("\\n"):\n'
            '    if not p: continue\n'
            '    with open(p, encoding="utf-8") as f: src = f.read()\n'
            '    with warnings.catch_warnings(record=True) as w:\n'
            '        warnings.simplefilter("always")\n'
            '        try: compile(src, p, "exec")\n'
            '        except (SyntaxError, ValueError) as e: bad += 1; print("FAIL ", p, e)\n'
            '    for x in w: print("warn ", f"{p}:{x.lineno}", x.message)\n'
            'print(sys.version.split()[0] + ":", bad, "do not compile")\nsys.exit(bad > 0)')
    scripts = git('ls-files', '--cached', '--others', '--exclude-standard', '*.py')
    print(f'{len(scripts.split())} scripts', flush=True)
    return subprocess.run([interpreter, '-c', code], cwd=ROOT, input=scripts, text=True).returncode


def selftest():
    bad = 0
    for what, a, b, want in (('6.7 upgrade 1e1c012', '1e1c012^', '1e1c012', f'm_CurrentBackendId: {PHYSX} -> {PLACEHOLDER}'),
                             ('its fix 4f72c9e', '4f72c9e^', '4f72c9e', f'm_CurrentBackendId: {PLACEHOLDER} -> {PHYSX}')):
        lines = [t for _, t in changed(a, b)]
        ok = any(want in t for t in lines)
        bad += not ok
        print(('ok    ' if ok else 'FAIL  ') + f'{what}: {want} ({len(lines)} lines)')
    mat = '  m_ValidKeywords:\n  - _EMISSION\n  - _NORMALMAP\n  m_InvalidKeywords: []\n'
    ok = keywords(mat) - keywords(mat.replace('  - _EMISSION\n', '')) == {'_EMISSION'}
    bad += not ok
    print(('ok    ' if ok else 'FAIL  ') + 'a stripped material keyword is seen')
    lines = changed('HEAD', 'HEAD')
    ok = len(lines) == 1
    bad += not ok
    print(('ok    ' if ok else 'FAIL  ') + 'a commit against itself shows nothing')
    return 1 if bad else 0


def main(argv):
    if len(argv) in (2, 3) and argv[0] == 'changed':
        print('\n'.join(t for _, t in changed(*argv[1:])))
        return 0
    if argv == ['versions']:
        return versions()
    if len(argv) > 1 and argv[0] == 'record':
        return record(argv[1:])
    if len(argv) == 2 and argv[0] == 'python':
        return check_python(argv[1])
    if argv == ['unity']:
        return check_unity()
    if argv in (['selftest'], ['--selftest']):
        return selftest()
    print(__doc__)
    return 0 if argv in (['-h'], ['--help']) else 2


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
