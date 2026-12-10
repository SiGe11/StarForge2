---
name: blender-scripting
description: Write, change or debug a headless Blender (bpy) script in Quenchstone's model, rig, bake or render pipeline (Tools/blender/*.py) - the Blender 5.3 API as it really is (what changed since 4.x), headless traps with their fixes, and how to make a model or rig check that can be trusted. Use for any bpy code, any Blender error or surprising Blender result, and before writing a new measurement script for an exported model.
---

# Blender scripting (headless, Blender 5.3)

The contract with Unity is `Tools/blender/CLAUDE.md`: one palette material, vertex colour R = occlusion and G = palette index, the group names `UnitView` animates, no nested groups, the -Z flip, bones never added or renamed, exports staged outside `Assets/`. **It wins over anything in `references/`**, which is general Blender knowledge from outside, not this pipeline's rules. Read it first if no `[StarForge area notes: Tools/blender/CLAUDE.md` block is in the conversation yet.

## Run
- `/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --python-exit-code 1 --python <script> -- <args>`. **`--python-exit-code 1` goes before `--python`**: without it, or after it, a script that raises exits 0 (measured on 5.3.0, again on 5.3.1: 1 before, 0 after, 0 without). A pipe into `tail`/`grep` hides the code too, unless `set -o pipefail`.
- Blender's Python ignores environment variables unless started with `--python-use-system-env` (measured: `PYTHONHASHSEED=0` left hash randomisation on without it). For bytecode, `--python-expr "import sys; sys.dont_write_bytecode=True"` first (area notes).
- Bakes and all-model exports in the background (Bash `run_in_background`): a foreground call times out at 2 minutes.
- The bundled Python has numpy and nothing else; it is the scripts' image library too.

## Write
- **Check every bpy name against Blender 5.3, never against memory**: [references/api-changes-5x.md](references/api-changes-5x.md) (4.x to 5.3), or ask Blender itself in a `--python-expr`: `T.bl_rna.properties.keys()`, `T.bl_rna.functions.keys()`, `[i.identifier for i in T.bl_rna.properties[p].enum_items]`. Invented and 4.x-era names are the commonest failure of written bpy code.
- Measured on 5.3.0 here (2026-12-10; `use_nodes` again on 5.3.1): `Material.use_nodes = False` is **ignored** (it stays True and warns it goes in 6.0): a script can no longer switch a material's nodes off; `Action.fcurves` is gone (channelbags; `build_soldier_rig.py` has the pattern); `Material.blend_method` still exists beside `surface_render_method`.
- Data API over operators (`bpy.data`, `bmesh`, numpy `foreach_get`/`foreach_set`). An operator you cannot avoid runs under `bpy.context.temp_override(...)`, and its result is asserted `{'FINISHED'}`.
- A Blender error or a surprise (an exit code of 0 on failure, builds differing run to run, an action that does not play, a crash after removing data, a bone-parented part jumping, a mirrored part shading dark, a boolean gone wrong): [references/bpy-pitfalls.md](references/bpy-pitfalls.md), at the matching section.

## Check
- **A check counts only after it went red on a planted defect of known size and read that size back**, and a PASS says how much it examined (parts, frames, pairs: 0 examined is UNMEASURED, never PASS). The five tests, a signed-penetration snippet and the questions to ask of any check: [references/trusting-checks.md](references/trusting-checks.md). Look at a render *and* measure: a picture is a weak check for gaps, contact and position.
- Use the pipeline's checks before writing one: `preview_model.py`, `pose_preview.py`, `check_palette_fbx.py`, `build_soldier_rig.py -- check`, `build_celebrant_rig.py -- check`, `roof_profile.py` (area notes). A new check goes beside them under `Tools/blender/`, so the next change can rerun it.

## Sources
`references/` is MIT text from outside, registered in `THIRD-PARTY.md` (commit, author, what we changed); each file opens with its source and keeps its licence beside it. Left out on purpose: upstream's Unity FBX presets (`bake_space_transform` on static meshes, applied scale, PBR material maps: against the contract), Rigify and humanoid rigging, glTF export, and the scene, lighting and render recipes.
