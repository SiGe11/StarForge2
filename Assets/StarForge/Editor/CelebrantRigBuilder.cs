// CelebrantRigBuilder.cs -- the field celebrant's prefab and Animator, from SF_CELEBRANT_RIG.fbx
// (Tools/blender/build_celebrant_rig.py). Run after the model is re-exported, and after Build step 1
// (it takes the palette's materials). One prefab for both sides: the user's call (2026-11-25), celebrants
// carry no mark of their wing. Drawn by View/FXDirector.Celebrants (Resources/CelebrantRig).
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.EditorTools
{
    [NoAutoStaticsCleanup]
    public static class CelebrantRigBuilder
    {
        const string Model = "CELEBRANT_RIG";
        const string Dir = "Assets/StarForge/Resources";
        const string ControllerPath = Dir + "/CelebrantRig.controller";
        // Variant A carries the clips; B-D (other faces, ages, skin and build) and the twin house's vigil-sister
        // are mesh and the same skeleton and play A's (as the soldier types play the Trooper's).
        static readonly (string model, string prefab)[] Figures =
            { ("CELEBRANT_RIG", "CelebrantRig"), ("CELEBRANT_B_RIG", "CelebrantRig_B"), ("CELEBRANT_C_RIG", "CelebrantRig_C"),
              ("CELEBRANT_D_RIG", "CelebrantRig_D"), ("SISTER_RIG", "SisterRig") };
        // Soldiers out of the iron (build_shirt_rig.py), for the campaign's walks: the same skeleton, A's Idle and Walk.
        static readonly (string model, string prefab)[] Shirts = { ("SHIRT_RIG", "ShirtRig"), ("SHIRT_B_RIG", "ShirtRig_B"), ("SHIRT_C_RIG", "ShirtRig_C") };

        [MenuItem("StarForge/Build/2c Celebrant Rig", priority = 4)]
        public static void BuildMenu() => Debug.Log(Build());

        /// <summary>After a change to the import rule: the FBX's bytes did not change, so nothing reimports it by itself.</summary>
        public static string ReimportAndBuild()
        {
            AssetDatabase.ImportAsset($"{SFAssetPostprocessor.ModelDir}SF_{Model}.fbx", ImportAssetOptions.ForceUpdate);
            return Build();
        }

        public static string Build()
        {
            string fbx = $"{SFAssetPostprocessor.ModelDir}SF_{Model}.fbx";
            if (!File.Exists(fbx)) return $"SF_{Model}.fbx is not there";
            var clips = new List<AnimationClip>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbx))
                if (o is AnimationClip c && !c.name.StartsWith("__preview__")) clips.Add(c);
            if (clips.Count == 0) return $"SF_{Model}.fbx has no clips: has it been imported?";

            if (File.Exists(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var sm = ctrl.layers[0].stateMachine;
            foreach (var c in clips)
            {
                var st = sm.AddState(c.name);
                st.motion = c;
                if (c.name == "Idle") sm.defaultState = st;
            }

            string info = Make(Figures, ctrl) + Make(Shirts, ctrl);
            return $"CelebrantRig: {clips.Count} clips ({string.Join(", ", clips.ConvertAll(c => $"{c.name} {c.length:0.00}s{(c.isLooping ? " loop" : "")}"))}){info}";
        }

        /// <summary>The shirts alone, on the Animator there is: the celebrants' prefabs stay as they are.</summary>
        public static string BuildShirts()
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (ctrl == null) return "no CelebrantRig.controller: run Build first";
            foreach (var (model, _) in Shirts) AssetDatabase.ImportAsset($"{SFAssetPostprocessor.ModelDir}SF_{model}.fbx", ImportAssetOptions.ForceUpdate);
            return "shirts" + Make(Shirts, ctrl);
        }

        static string Make((string model, string prefab)[] figures, AnimatorController ctrl)
        {
            string info = "";
            foreach (var (model, prefab) in figures)
            {
                if (!File.Exists($"{SFAssetPostprocessor.ModelDir}SF_{model}.fbx")) continue;
                var go = ModelFactory.Create(model, 0);
                // The writer's axes with no space baking bring the model in facing -Z (as the soldier's): turned here.
                var root = new GameObject(prefab);
                go.transform.SetParent(root.transform, false);
                go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var anim = go.GetComponentInChildren<Animator>();
                anim.runtimeAnimatorController = ctrl;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.CullCompletely;
                foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    smr.quality = SkinQuality.Bone2;
                    smr.skinnedMotionVectors = false;
                    smr.updateWhenOffscreen = false;
                    // Kneeling, dragging and fallen she reaches past the T she was bound in.
                    smr.localBounds = new Bounds(Vector3.zero, Vector3.one * 4f);
                }
                bool lamp = false, stole = false;
                foreach (var t in root.GetComponentsInChildren<Transform>(true)) { if (t.name == "LampLight") lamp = true; if (t.name.Contains("QuenchStole")) stole = true; }
                PrefabUtility.SaveAsPrefabAsset(root, $"{Dir}/{prefab}.prefab");
                var body = go.GetComponentInChildren<SkinnedMeshRenderer>();
                info += $"; {prefab}: {body.sharedMesh.vertexCount} vertices, {body.sharedMesh.triangles.Length / 3} triangles, {body.bones.Length} bones, " +
                        $"LampLight {(lamp ? "found" : "MISSING")}, stole {(stole ? "yes" : "no")}, avatar {(anim.avatar != null && anim.avatar.isValid)}";
                Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
            return info;
        }
    }
}
