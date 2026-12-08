// SoldierRigBuilder.cs -- the rigged soldier's prefabs and Animator, from SF_TROOPER_RIG.fbx
// (Tools/blender/build_soldier_rig.py). Run after the model is re-exported, and after Build
// step 1 (it takes the palette's materials). The prefabs sit in Resources until a unit uses them.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace StarForge.EditorTools
{
    public static class SoldierRigBuilder
    {
        // build_soldier_rig.py's chest head, game space (the prefab root's: the model faces +Z).
        static readonly Vector3 ChestHead = new Vector3(0f, 1.18f, -0.01f);

        /// <summary>His cape rides his chest (InfantryCape, SoldierRigView.CapeAnchor): an empty under the exposed
        /// chest bone, placed so that in the bind pose it stands at InfantryCape.Origin, turned as the body. The bind
        /// is the mesh's bind pose for the bone whose head is the chest's, not the exposed transform's default
        /// (that is whatever pose the writer left the armature in).</summary>
        static string AddCapeAnchor(Transform root, SkinnedMeshRenderer smr)
        {
            var chest = Find(root, "chest");
            if (chest == null) return "NO chest exposed (SFAssetPostprocessor.RigChest): capes hang on the rigid body";
            var bind = smr.sharedMesh.bindposes;
            // The rig mesh keeps Blender's axes (up is its -Z; the armature carries the turn, and the mesh's
            // own node is not turned): +90 about X brings it upright. The exposed chest's default is no help:
            // it holds a posed frame (turned ~31 deg), not the bind.
            Matrix4x4 rootFromMesh = root.worldToLocalMatrix * smr.transform.localToWorldMatrix * Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f));
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < bind.Length; i++)
            {
                float d = Vector3.Distance((rootFromMesh * bind[i].inverse).GetColumn(3), ChestHead);
                if (d < bestD) { bestD = d; best = i; }
            }
            if (best < 0 || bestD > 0.03f) return $"NO bone at the chest's head (nearest {bestD:0.000} m): capes hang on the rigid body";
            Matrix4x4 chestBind = rootFromMesh * bind[best].inverse;
            Matrix4x4 local = chestBind.inverse * Matrix4x4.Translate(StarForge.View.InfantryCape.Origin);
            var a = new GameObject("CapeAnchor").transform;
            a.SetParent(chest, false);
            a.localPosition = local.GetColumn(3);
            a.localRotation = local.rotation;
            a.localScale = local.lossyScale;
            Matrix4x4 now = root.worldToLocalMatrix * chest.localToWorldMatrix;
            return $"cape anchor on bind pose {best} ({bestD * 100f:0.0} cm off the chest's head; bind at {(Vector3)chestBind.GetColumn(3)} turned {chestBind.rotation.eulerAngles} scale {chestBind.lossyScale}; the exposed chest's default at {(Vector3)now.GetColumn(3)} turned {now.rotation.eulerAngles})";
        }

        static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var f = Find(t.GetChild(i), name);
                if (f != null) return f;
            }
            return null;
        }

        const string Model = "TROOPER_RIG";
        const string Dir = "Assets/StarForge/Resources";
        const string ControllerPath = Dir + "/SoldierRig.controller";
        static readonly string[] Kinds = { "Trooper", "Marksman", "Thumper", "Scorcher", "Rocketeer", "Gunner" };

        [MenuItem("StarForge/Build/2b Soldier Rig", priority = 3)]
        public static void BuildMenu() => Debug.Log(Build());

        /// <summary>After a change to the import rule (a looping clip, say): the FBX's bytes did not change, so nothing reimports it by itself.</summary>
        public static string ReimportAndBuild()
        {
            AssetDatabase.ImportAsset($"{SFAssetPostprocessor.ModelDir}SF_{Model}.fbx", ImportAssetOptions.ForceUpdate);
            return Build();
        }

        public static string Build()
        {
            var clips = new List<AnimationClip>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath($"{SFAssetPostprocessor.ModelDir}SF_{Model}.fbx"))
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

            string info = "";
            var anchors = new List<string>();
            // The other infantry stand on the same skeleton, so one controller and one set of clips does for all.
            foreach (var kind in Kinds)
            for (int team = 0; team < 2; team++)
            {
                string model = kind == "Trooper" ? Model : kind.ToUpperInvariant() + "_RIG";
                if (!File.Exists($"{SFAssetPostprocessor.ModelDir}SF_{model}.fbx")) continue;
                var go = ModelFactory.Create(model, team);
                // The writer's axes with no space baking bring the model in facing -Z (as
                // Tools/blender/export_fbx.py found of its own first write): turned here.
                var root = new GameObject("SoldierRig");
                go.transform.SetParent(root.transform, false);
                go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var anim = go.GetComponentInChildren<Animator>();
                anim.runtimeAnimatorController = ctrl;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.CullCompletely;
                var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
                smr.quality = SkinQuality.Bone1;
                smr.skinnedMotionVectors = false;
                smr.updateWhenOffscreen = false;
                // The clips reach further than the T the mesh was bound in (a crawl lies forward),
                // and the import leaves the mesh's own axes Z up: a box that holds him either way.
                smr.localBounds = new Bounds(Vector3.zero, Vector3.one * 5f);
                string anchor = AddCapeAnchor(root.transform, smr);
                PrefabUtility.SaveAsPrefabAsset(root, kind == "Trooper" ? $"{Dir}/SoldierRig_T{team}.prefab" : $"{Dir}/SoldierRig_{kind}_T{team}.prefab");
                info = $"{smr.sharedMesh.vertexCount} vertices, {smr.sharedMesh.subMeshCount} submeshes, {smr.bones.Length} bones exposed, avatar {(anim.avatar != null && anim.avatar.isValid)}, mesh bounds {smr.sharedMesh.bounds.size}";
                anchors.Add($"{kind} T{team}: {anchor}");
                Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
            return $"SoldierRig: {clips.Count} clips ({string.Join(", ", clips.ConvertAll(c => $"{c.name} {c.length:0.00}s{(c.isLooping ? " loop" : "")}"))}); {info}\n" + string.Join("\n", anchors);
        }
    }
}
