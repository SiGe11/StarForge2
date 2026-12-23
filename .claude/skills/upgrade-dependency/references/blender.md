# Blender

What hangs on it: every script in `Tools/blender/`, so every model, rig, bake and flipbook. Nothing of Blender ships. A new version is worth it only if the output stays the same or gets better on purpose.

## Read
- `https://developer.blender.org/docs/release_notes/<5.4>/` (`python_api/`, `animation_rigging/`) and `https://developer.blender.org/docs/release_notes/compatibility/`, for every version between.
- Grep `Tools/blender/*.py` for each removed name. Then ask the new Blender itself, as the `blender-scripting` skill shows (`bl_rna.properties.keys()`).
- Its bundled Python and numpy can move too. Look at the FBX exporter most: axes, custom normals, vertex colours and empty objects are the contract with Unity (`Tools/blender/CLAUDE.md`).

## Before
Install the new version *beside* the old one (another app name), after his yes. The scripts and notes name `/Applications/Blender.app`, so the new one takes that name only at the end.

`Art/Models` in git is not a safe old side: it may be older than the scripts. Export with the **old** Blender to a folder outside `Assets/`, from committed scripts, then the same with the new one:
```bash
"$B" --background --factory-startup --python-exit-code 1 --python-expr "import sys; sys.dont_write_bytecode=True" --python Tools/blender/export_fbx.py -- <dir>
```
All models are three runs in order: `export_fbx.py`, `build_roster.py`, `build_mechs.py`; rigs, creatures, flora and rocks have their own (`Tools/blender/CLAUDE.md`). Run in the background, one Blender at a time, not beside an fps run.

## Compare
1. Every run exits 0; read stderr for deprecation warnings.
2. The same files, and `models.json` and `mechs.json` the same.
3. `check_palette_fbx.py -- <old_dir> <new_dir>`: 0 merged files off. Occlusion on rocks and the ore crystals shifts from run to run on one version too; when in doubt, compare old against old first.
4. `build_soldier_rig.py -- check`, `build_celebrant_rig.py -- check`, `check_clips_fbx.py` for skeletons and clips.
5. `preview_model.py` of one infantryman, one tank, one structure and one Mech from both, side by side.
6. Bakes (Cycles) and flipbooks only when one is due anyway: a new sampler changes the noise, so compare the look, not the bytes.

**Same output: commit no model**, only versions and notes; re-exported FBX files are LFS weight for nothing. Different on purpose: export, copy in only what changed, Build step 2 and every later one, `ModelSheet` A/B/C.

## Settle
Version in `Tools/blender/CLAUDE.md` and in the `blender-scripting` skill; re-measure that skill's "measured on" claims (exit code of `--python-exit-code`, `use_nodes`) and add new rows to its `api-changes-5x.md` under "Measured here". `upgrade_check.py record blender`.

## What is coming, known on 2026-12-23
5.4 is due in May 2027 ([Python notes](https://developer.blender.org/docs/release_notes/5.4/python_api/)). 6.0 removes `Material.use_nodes`, which our scripts still set (`git grep use_nodes -- Tools/blender`). 5.2 is the LTS.
