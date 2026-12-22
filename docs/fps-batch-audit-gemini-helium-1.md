# `Tools/fps_batch.py` Audit & Proposed Changes (Gemini Helium, 2026-12-21)

> Read-only audit of [fps_batch.py](../Tools/fps_batch.py) (baseline commit `710343a`, restored by revert `ee6295b` of premature fix `6df2859`). Linked from backlog item **83** (`**priority**`).

## Summary

- [fps_batch.py](../Tools/fps_batch.py) is the resumable mirrored fps-pair runner queued for the next away window (`Builds/fps_batch_2026-12/` is currently empty, so it has not been run yet).
- Inspection found **concrete correctness, reliability, and test-coverage gaps** — most notably that `--dry-run` mutates disk before returning, journal/meta JSON writes are non-atomic, and an interrupted run can leave the player process running or `p.wait()` hung forever.
- This document proposes scoped fixes and a fast isolated `--selftest` mode. **No code changes are applied here** (the earlier premature commit `6df2859` was reverted in `ee6295b`).

---

## Findings in `Tools/fps_batch.py`

### High severity

1. **`--dry-run` mutates disk before returning** (`lines 169–185`)
   - `os.makedirs(d, exist_ok=True)` runs unconditionally (`line 169`).
   - On a build mismatch, `shutil.move(jp, ...)` archives `journal.json` (`lines 173–175`).
   - For any pair with partial files not in `journal.json`, `void_pair(d, name)` moves them into `void/` (`lines 179–181`).
   - Only afterwards does `if a.dry_run: return 0` execute (`line 185`), contradicting the docstring (`--dry-run: plan and guard check only, no launch`).

2. **Non-atomic JSON/text writes and leaked file handles** (`lines 121, 123, 147, 172, 186, 210, 216`)
   - `json.dump(j, open(jp, "w"), indent=1)` writes directly in place without `with` or temp-file swap. A crash, kill, or power loss mid-write corrupts `journal.json` and breaks resume.
   - Same pattern for `.meta.json` and fake report `.txt`. In `--fake` mode, `.meta.json` is also written twice (once inside `run_one` at `line 123`, then again in `main` at `line 210` only to add `build`).

3. **Player teardown & crash safety** (`lines 126–148`)
   - On `KeyboardInterrupt` or unexpected exception while polling, the spawned `Quenchstone` player process is left running.
   - On an intruder taint (`ed or fn`), `p.terminate(); p.wait()` (`line 144`) has no timeout and can hang indefinitely if the player wedges.
   - `p.returncode` is neither recorded in `meta` nor checked (a crashing player that left or touched a report could avoid tainting).
   - `subprocess.run(["open", "-a", APP])` (`line 132`) has no timeout or error handling.

### Medium severity

4. **Archive and void filename collisions** (`lines 151–156, 175`)
   - `shutil.move(jp, os.path.join(d, f"journal.{j['build']}.json"))` (`line 175`) silently overwrites an earlier archived journal if builds are switched back and forth.
   - `void_pair()` (`lines 153–156`) timestamps to the second (`%m%d_%H%M%S`), so two voids within the same second clobber the earlier file in `void/`.

5. **Brittle macOS probes** (`lines 58, 61–62, 116–118`)
   - `sh()` (`line 58`) has no `timeout=` and does not catch `OSError`/`subprocess.SubprocessError`, so a hung `ioreg`, `lsappinfo`, `pmset`, or `ps` stalls the watcher forever.
   - `load1()` (`line 62`) indexes `.split()[1]` and calls `float(...)` with no guard; empty or unexpected `sysctl` output raises `IndexError`/`ValueError`.
   - `locked` (`line 117`) uses a literal substring match `'"CGSSessionScreenIsLocked":true'` instead of parsing the JSON (unlike `Tools/preflight.py`), so whitespace changes or non-console user entries produce wrong results.
   - `locked` and `batt` are recorded only at run start, not end; a mid-run screen lock (which caps the player at 20 fps) goes unnoticed in metadata and logs.

6. **Minor robustness gaps** (`lines 100–105, 186, 190`)
   - `build_id()` (`line 103`) raises a raw `FileNotFoundError` traceback if `Builds/Quenchstone.app/.../Assembly-CSharp.dll` does not exist yet.
   - `open(LANE, "a+")` (`line 186`) fails if `.git/sf_queue/` does not exist yet (e.g., fresh clone), and the file handle is not explicitly closed in a `try/finally`.
   - `caffeinate -dims -w <pid>` (`line 190`) is spawned even in `--fake` mode.

### Low severity / maintainability

7. **No automated self-test**
   - Unlike `Tools/queue.py selftest`, `fps_batch.py` has no fast unit/integration check for planning, mirroring, dry-run non-mutation, atomic journaling, build-change archiving, resume skipping, or taint voiding/retry exhaustion.

---

## Proposed changes

1. **Dry-run read-only guarantee:** guard `os.makedirs`, journal archiving, and `void_pair` behind `if not a.dry_run:`; in `--dry-run`, log `"dry-run: would archive ..."` / `"dry-run: would void ..."` and handle a nonexistent `--dir` cleanly.
2. **Atomic file helpers:** add `write_text_atomic()` (temp file in target dir + `flush` + `os.fsync` + `os.replace`, unlink temp in `finally`), `write_json_atomic()`, and `read_json()`. Pass `bid` into `run_one()` so `.meta.json` is written once.
3. **Bounded player teardown & metadata:** add `stop_player(p, timeout=10)` (`terminate` → `wait(timeout)` → `kill` → `wait(5)`), wrap the poll loop in `try/except BaseException` to stop the player on interrupt/error, bound `open -a` with `timeout=10`, record `rc`, `locked_end`, and `batt_end`, log a warning when locked at start or mid-run, and taint non-zero exits.
4. **Collision-safe archive/void names:** add `archive_path(d, old_bid)` that appends a timestamp/counter suffix if `journal.<old_bid>.json` already exists; make `void_pair()` sort entries and append a counter suffix if the destination exists.
5. **Resilient probes:** add `timeout=15` and error catching to `sh()`; return `None` from `load1()` on malformed output and report `"load1 unreadable"` in `quiet_reason()`; add `parse_screen_locked(console_json)` matching `Tools/preflight.py`'s JSON/console-user logic.
6. **Startup/cleanup polish:** return exit code `2` with a clear message if `DLL` is missing; `os.makedirs(os.path.dirname(LANE), exist_ok=True)` and close `lane` in `finally`; skip `caffeinate` when `--fake`.
7. **Add `--selftest`:** isolated temp-directory checks (no `Builds/` or `.git/sf_queue/` writes) covering:
   - `plan()` ordering, mirroring, and `--only`
   - `parse_screen_locked()` (compact, spaced, console-user selection, invalid JSON)
   - `load1()` valid, empty, and invalid output
   - `write_json_atomic()` round-trip and no stray `.tmp`
   - `archive_path()` and `void_pair()` collision avoidance
   - `--dry-run` non-mutation (missing dir, old journal, partial pair file)
   - missing DLL clean exit `2`
   - fake run + archive + void + resume skipping finished pairs
   - taint retry exhaustion exit `5` and voiding
   - *(Optional polish over the reverted draft: also stub `quiet_reason()` and `front_name()` inside `selftest()` so it does not query the live host.)*

### Verification plan (when implemented)

- `python3 -m py_compile Tools/fps_batch.py`
- `python3 Tools/fps_batch.py --selftest` (expect exit `0`, all checks OK)
- `python3 Tools/fps_batch.py --dry-run` against the real repo (expect exit `0`, `Builds/fps_batch_2026-12/` unchanged)
- Note: a previously run prototype (`6df2859`, reverted in `ee6295b`) passed `py_compile`, 31 selftest checks, and `--dry-run` on `7ad8621c8819`.

### Explicit non-changes (keep guard policy unchanged)

- Do **not** alter `CPU_OK`, the `1.5` `load1` threshold, or start tainting on locked screens without the author's decision (keeping `preflight.py`'s policy: warn and record, don't refuse/void).

---

## Other small non-backlog findings noticed during the same scan

Separate from `fps_batch.py` (not part of item 83 unless the author folds them in):

- [README.md](../README.md) lines 32 and 126 still say Unity **`6000.7.0f1`**, while [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt) is **`6000.7.1f1`**.
- [AIEvalRunner.Journal.cs](../Assets/StarForge/Scripts/Game/AIEvalRunner.Journal.cs) lines 317–323: `WriteAtomic()` uses `File.Delete` followed by `File.Move` instead of `File.Replace` (which [Season.cs](../Assets/StarForge/Scripts/Game/Season.cs) line 314 already uses).
- [MenuData.cs](../Assets/StarForge/UI/MenuData.cs) lines 118–132: `ServiceRecord.Load()` does not sanitize negative counters or `null` entries in `recent` on deserialization (unlike `Season.Sane()`).
