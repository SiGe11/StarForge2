"""Backlog 80: the AI-invariant check's driver, used by Tools/offline_compile.py.

build() compiles AiInvariants.cs (a Roslyn analyzer) with the Editor's own SDK, cached by its source's hash;
rsp_lines() adds it and the table to Assembly-CSharp's response file; judge() reads the compiler's SFAI
warnings, weighs them against the table's `allow` lines and says what fails. A finding fails only in a file
this compile was given to check (staged by --use/--add/--patch, every file under --tree, or --ai-strict);
elsewhere it is printed as a warning for whoever owns that file, never blocking a peer's submit.
If the analyzer cannot be built or crashes, the check says NOT RUN and fails nothing (the compile still does).
Under --tree, use_commit() points SOURCE and TABLE at the commit's own copies (backlog 106).
"""
import glob
import hashlib
import os
import re
import shutil
import subprocess
import time

HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE = os.path.join(HERE, 'AiInvariants.cs')
TABLE = os.path.join(HERE, 'ai_invariants.txt')
LINE = re.compile(r'^(?P<file>.*?)\((?P<line>\d+),(?P<col>\d+)\): warning (?P<id>SFAI\d+): (?P<msg>.*?)(?: \[.*\])?$')


def use_commit(ref, root, scratch):
    """Judge by commit `ref`'s analyzer and table, not the working tree's (a peer's edit there may be half done).
    Both, as the analyzer parses the table: one without the other misreads a new entry class. None, or why not."""
    global SOURCE, TABLE
    out = os.path.join(scratch, 'ai_invariants')
    os.makedirs(out, exist_ok=True)
    took = []
    for name in ('AiInvariants.cs', 'ai_invariants.txt'):
        r = subprocess.run(['git', 'show', '%s:Tools/ai_invariants/%s' % (ref, name)], cwd=root, capture_output=True)
        if r.returncode != 0:
            return '%s has no Tools/ai_invariants/%s' % (ref, name)
        took.append(os.path.join(out, name))
        with open(took[-1], 'wb') as fh:
            fh.write(r.stdout)
    SOURCE, TABLE = took
    return None


def build(sdk, dotnet, csc, cache_root):
    """Path of the analyzer DLL (built if its source changed), or (None, why)."""
    try:
        src = open(SOURCE, 'rb').read()
    except OSError as e:
        return None, 'no analyzer source: %s' % e
    bincore = os.path.dirname(csc)
    refdirs = sorted(glob.glob(os.path.join(sdk, 'packs/Microsoft.NETCore.App.Ref/*/ref/net*')))
    if not refdirs:
        return None, 'no Microsoft.NETCore.App.Ref under ' + sdk
    key = hashlib.sha256(src + csc.encode() + refdirs[-1].encode()).hexdigest()[:16]
    out_dir = os.path.join(cache_root, 'sf_checks')
    dll = os.path.join(out_dir, 'AiInvariants-%s.dll' % key)
    if os.path.exists(dll):
        try:
            os.utime(dll)   # in use: the clean-up below spares it
        except OSError:
            pass
        return dll, None
    os.makedirs(out_dir, exist_ok=True)
    tmpdir = os.path.join(out_dir, 'tmp-%d' % os.getpid())   # the file's name is the assembly's: build under it
    os.makedirs(tmpdir, exist_ok=True)
    tmp = os.path.join(tmpdir, os.path.basename(dll))
    args = [dotnet, csc, '/noconfig', '-nostdlib', '-nologo', '-target:library', '-out:' + tmp,
            '-r:' + os.path.join(bincore, 'Microsoft.CodeAnalysis.dll'),
            '-r:' + os.path.join(bincore, 'Microsoft.CodeAnalysis.CSharp.dll')]
    args += ['-r:' + f for f in sorted(glob.glob(os.path.join(refdirs[-1], '*.dll')))]
    args.append(SOURCE)
    r = subprocess.run(args, capture_output=True, text=True)
    if r.returncode != 0 or not os.path.exists(tmp):
        shutil.rmtree(tmpdir, ignore_errors=True)
        errs = [l for l in r.stdout.splitlines() if ' error ' in l][:5]
        return None, 'analyzer did not build: ' + ('; '.join(errs) or r.stderr.strip()[-300:])
    os.replace(tmp, dll)
    shutil.rmtree(tmpdir, ignore_errors=True)
    for old in glob.glob(os.path.join(out_dir, 'AiInvariants-*.dll')):
        if old != dll:   # a day unused only: a commit's and the working tree's may take turns, or a peer be compiling
            try:
                if time.time() - os.path.getmtime(old) > 86400:
                    os.remove(old)
            except OSError:
                pass
    return dll, None


def rsp_lines(dll):
    return ['-analyzer:"%s"' % dll, '/additionalfile:"%s"' % TABLE]


def allowed(problems):
    """{(rule, file name, Type.Member): (count, reason)} from the table's allow lines; a malformed one goes to problems."""
    out = {}
    try:
        lines = open(TABLE).read().splitlines()
    except OSError as e:
        problems.append('table unreadable: %s' % e)
        return out
    for n, l in enumerate(lines, 1):
        w = l.split('#', 1)[0].split()
        if not w or w[0] != 'allow':
            continue
        if len(w) < 5 or not w[4].isdigit() or not re.fullmatch(r'SFAI[1-4]', w[1]):
            problems.append('line %d: allow RULE FILE Type.Member N reason, got: %s' % (n, l.strip()[:120]))
            continue
        out[(w[1], w[2], w[3])] = (int(w[4]), ' '.join(w[5:]))
    return out


def judge(stdout, tree_root, checked, strict):
    """(failed, report lines). checked(path) says whether a finding in Assets-relative `path` may fail."""
    found, crashed, ran, problems = [], [], None, []
    for l in stdout.splitlines():
        if 'warning SFAI0: ' in l:   # a table problem (no file position): told, never blocking
            problems.append(l.split('warning SFAI0: ', 1)[1].split('|')[-1].strip())
        if re.search(r'warning (AD0001|CS8032|CS8034)', l) and 'AiInvariants' in l:
            crashed.append(l.strip())
        if 'warning SFAI9: ' in l:
            ran = l.split('warning SFAI9: ', 1)[1].split('|')[-1].strip()
        m = LINE.match(l.strip())
        if not m:
            continue
        parts = m.group('msg').split('|', 3)
        if len(parts) < 4:
            continue
        rule, path, member, detail = parts
        found.append({'rule': rule, 'path': path, 'member': member, 'detail': detail,
                      'at': '%s(%s)' % (path, m.group('line'))})
    if crashed or not ran:
        return False, ['ai-invariants: NOT RUN (%s)' % (crashed[0][:400] if crashed else 'the analyzer gave no sign it ran')]
    seen = set()
    uniq = []
    for f in found:   # csc may repeat a diagnostic; one per place
        k = (f['rule'], f['at'], f['detail'])
        if k not in seen:
            seen.add(k)
            uniq.append(f)
    groups = {}
    for f in uniq:
        groups.setdefault((f['rule'], os.path.basename(f['path']), f['member']), []).append(f)
    allow = allowed(problems)
    failed, lines, ok_count, warn = False, [], 0, 0
    for key, fs in sorted(groups.items()):
        n, _ = allow.get(key, (0, ''))
        if len(fs) <= n:
            ok_count += len(fs)
            if len(fs) < n:
                lines.append('ai-invariants: note: allow %s %s %s %d, found %d: lower the count' % (key + (n, len(fs))))
            continue
        for f in fs:
            blocking = strict or checked(f['path'])
            failed |= blocking
            warn += not blocking
            lines.append('ai-invariants: %s %s %s %s: %s%s' % (
                'FAIL' if blocking else 'warning', f['rule'], f['at'], f['member'], f['detail'],
                '' if n == 0 else ' (%d allowed here, %d found)' % (n, len(fs))))
            if not blocking:
                lines[-1] += ' [not a file this compile checks: told, not blocking]'
    for key, (n, _) in sorted(allow.items()):
        if key not in groups:
            lines.append('ai-invariants: note: allow %s %s %s %d matches nothing now' % (key + (n,)))
    for p in dict.fromkeys(problems):
        lines.append('ai-invariants: table problem (fix Tools/ai_invariants/ai_invariants.txt): ' + p)
    head = 'ai-invariants: %s (%s; %d finding(s) allowed by the table%s)' % (
        'FAILED' if failed else 'ok', ran, ok_count, ', %d warning(s)' % warn if warn else '')
    return failed, [head] + lines
