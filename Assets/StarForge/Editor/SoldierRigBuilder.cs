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

        /// <summary>The three layers SoldierRigView plays: Base, every clip a state, the two walks blended by the way
        /// he goes; Aim, in step with it (a synced layer), the walks' aimed trunk and arms by how far aside his target
        /// is; Act, the arms' own clock. The upper two move only what hangs from the spine, the rifle and side arms too.
        /// </summary>
        static string Layers(AnimatorController ctrl, List<AnimationClip> clips)
        {
            foreach (var p in new[] { "MoveX", "MoveZ", "AimYaw", "ActSpeed" })
                ctrl.AddParameter(new AnimatorControllerParameter { name = p, type = AnimatorControllerParameterType.Float, defaultFloat = p == "MoveZ" || p == "ActSpeed" ? 1f : 0f });
            AnimationClip Clip(string n) => clips.Find(c => c.name == n);
            string missing = "", inStep = "";
            foreach (var n in new[] { "WalkBack", "WalkLeft", "WalkRight", "CrouchBack", "CrouchLeft", "CrouchRight", "WalkAimL", "WalkAim", "WalkAimR", "CrouchWalkAimL",
                                      "CrouchWalkAim", "CrouchWalkAimR", "MovePistol", "MovePistolFire", "MoveReload", "LowPistol", "LowPistolFire", "LowReload", "FallBack", "FallBuckle", "FallFront" })
                if (Clip(n) == null) missing += " " + n;
            BlendTree Tree(string name, BlendTreeType type)
            {
                var t = new BlendTree { name = name, blendType = type, useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
                AssetDatabase.AddObjectToAsset(t, ctrl);
                return t;
            }
            BlendTree Ways(string ahead, string stance)
            {
                var t = Tree(ahead, BlendTreeType.SimpleDirectional2D);
                t.blendParameter = "MoveX"; t.blendParameterY = "MoveZ";
                t.AddChild(Clip(ahead), Vector2.up);
                t.AddChild(Clip(stance + "Back"), Vector2.down);
                t.AddChild(Clip(stance + "Left"), Vector2.left);
                t.AddChild(Clip(stance + "Right"), Vector2.right);
                // Half ahead, half aside: two clips at once, so the same foot has to be up in both.
                var steps = t.children;
                for (int i = 1; i < steps.Length; i++)
                {
                    steps[i].cycleOffset = InStep((AnimationClip)steps[0].motion, (AnimationClip)steps[i].motion);
                    inStep += $" {steps[i].motion.name} {steps[i].cycleOffset:0.00}";
                }
                t.children = steps;
                return t;
            }
            BlendTree Sides(string clip)
            {
                var t = Tree(clip + "Aim", BlendTreeType.Simple1D);
                t.blendParameter = "AimYaw";
                float side = StarForge.World.SoldierRigView.AimSide;
                t.AddChild(Clip(clip + "AimL"), -side);
                t.AddChild(Clip(clip + "Aim"), 0f);
                t.AddChild(Clip(clip + "AimR"), side);
                return t;
            }
            var sm = ctrl.layers[0].stateMachine;
            AnimatorState walk = null, crouch = null;
            foreach (var c in clips)
            {
                var st = sm.AddState(c.name);
                st.motion = missing.Length > 0 ? c : c.name == "Walk" ? Ways("Walk", "Walk") : c.name == "CrouchWalk" ? Ways("CrouchWalk", "Crouch") : c;
                if (c.name == "Walk") walk = st;
                if (c.name == "CrouchWalk") crouch = st;
                if (c.name == "Idle") sm.defaultState = st;
            }
            if (missing.Length > 0) return "ONE LAYER ONLY, clips missing:" + missing;

            var mask = new AvatarMask { name = "Upper" };
            var paths = ((ModelImporter)AssetImporter.GetAtPath($"{SFAssetPostprocessor.ModelDir}SF_{Model}.fbx")).transformPaths;
            mask.transformCount = paths.Length;
            int upper = 0;
            for (int i = 0; i < paths.Length; i++)
            {
                bool on = paths[i].Contains("/spine");
                mask.SetTransformPath(i, paths[i]);
                mask.SetTransformActive(i, on);
                if (on) upper++;
            }
            AssetDatabase.AddObjectToAsset(mask, ctrl);
            AnimatorControllerLayer Layer(string name)
            {
                var m = new AnimatorStateMachine { name = name, hideFlags = HideFlags.HideInHierarchy };
                AssetDatabase.AddObjectToAsset(m, ctrl);
                return new AnimatorControllerLayer { name = name, stateMachine = m, avatarMask = mask, blendingMode = AnimatorLayerBlendingMode.Override, defaultWeight = 0f };
            }
            var aim = Layer("Aim");
            aim.syncedLayerIndex = 0;
            aim.syncedLayerAffectsTiming = false;
            aim.SetOverrideMotion(walk, Sides("Walk"));
            aim.SetOverrideMotion(crouch, Sides("CrouchWalk"));
            ctrl.AddLayer(aim);
            var act = Layer("Act");
            foreach (var n in new[] { "MovePistol", "MovePistolFire", "MoveReload", "LowPistol", "LowPistolFire", "LowReload" })
            {
                var st = act.stateMachine.AddState(n);
                st.motion = Clip(n);
                st.speedParameterActive = true;
                st.speedParameter = "ActSpeed";
                if (n == "MovePistol") act.stateMachine.defaultState = st;
            }
            ctrl.AddLayer(act);
            return $"{ctrl.layers.Length} layers, {upper} of {paths.Length} bones in the upper two, in step with the walk ahead from:{inStep}";
        }

        /// <summary>How far into <paramref name="other"/>'s cycle (0..1) its feet stand as <paramref name="lead"/>'s do at the start of its own.</summary>
        static float InStep(AnimationClip lead, AnimationClip other)
        {
            const int N = 48;
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"{SFAssetPostprocessor.ModelDir}SF_{Model}.fbx"));
            try
            {
                AnimatorUtility.DeoptimizeTransformHierarchy(go);
                Transform l = StarForge.World.SoldierRigView.Find(go.transform, "foot.l"), r = StarForge.World.SoldierRigView.Find(go.transform, "foot.r");
                float[] Lift(AnimationClip c)
                {
                    var h = new float[N];
                    for (int i = 0; i < N; i++) { c.SampleAnimation(go, c.length * i / N); h[i] = l.position.y - r.position.y; }
                    return h;
                }
                float[] a = Lift(lead), b = Lift(other);
                int best = 0; float most = float.MinValue;
                for (int o = 0; o < N; o++)
                {
                    float sum = 0f;
                    for (int i = 0; i < N; i++) sum += a[i] * b[(i + o) % N];
                    if (sum > most) { most = sum; best = o; }
                }
                return best / (float)N;
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>The bones a dead man goes limp on (SoldierBones): where each stands in the bind pose and the box of
        /// what is bound to it, read off this kind's own mesh.</summary>
        static string AddBones(GameObject root, SkinnedMeshRenderer smr)
        {
            var copy = Object.Instantiate(root);
            try
            {
                copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                AnimatorUtility.DeoptimizeTransformHierarchy(copy.GetComponentInChildren<Animator>().gameObject);
                var skin = copy.GetComponentInChildren<SkinnedMeshRenderer>();
                var bones = skin.bones;
                var mesh = smr.sharedMesh;
                var bind = mesh.bindposes;
                var verts = mesh.vertices;
                var weights = mesh.boneWeights;
                if (bones.Length != bind.Length || weights.Length != verts.Length || verts.Length == 0) return $"NO bone table: {bones.Length} bones, {bind.Length} binds, {weights.Length} weights, {verts.Length} vertices";
                Matrix4x4 rootFromMesh = root.transform.worldToLocalMatrix * smr.transform.localToWorldMatrix * Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f));
                var order = StarForge.View.SoldierBones.Order;
                int n = order.Length;
                var index = new int[n];
                var owner = new int[bones.Length];
                for (int i = 0; i < n; i++)
                {
                    index[i] = System.Array.FindIndex(bones, b => b != null && b.name == order[i]);
                    if (index[i] < 0) return $"NO bone table: no {order[i]} among {string.Join(" ", System.Array.ConvertAll(bones, b => b == null ? "-" : b.name))}";
                }
                // A bone with no body of its own (a hand, a foot, the spine) goes with the nearest above it that has one.
                for (int b = 0; b < bones.Length; b++)
                {
                    owner[b] = 0;
                    for (var t = bones[b]; t != null; t = t.parent)
                    {
                        int k = System.Array.IndexOf(order, t.name);
                        if (k >= 0) { owner[b] = k; break; }
                    }
                }
                var pts = new List<Vector3>[n];
                for (int i = 0; i < n; i++) pts[i] = new List<Vector3>();
                for (int v = 0; v < verts.Length; v++)
                {
                    int o = owner[weights[v].boneIndex0];
                    pts[o].Add(bind[index[o]].MultiplyPoint3x4(verts[v]));
                }
                var table = root.AddComponent<StarForge.View.SoldierBones>();
                table.names = (string[])order.Clone();
                table.parents = (int[])StarForge.View.SoldierBones.Parents.Clone();
                table.restPos = new Vector3[n]; table.restRot = new Quaternion[n]; table.centre = new Vector3[n]; table.size = new Vector3[n];
                var said = new List<string>();
                for (int i = 0; i < n; i++)
                {
                    Matrix4x4 rest = rootFromMesh * bind[index[i]].inverse;
                    table.restPos[i] = rest.GetColumn(3);
                    table.restRot[i] = rest.rotation;
                    // Masts, barrels and plate edges stick out of the box they would make: the middle nine tenths.
                    Vector3 lo = default, hi = default;
                    for (int a = 0; a < 3; a++)
                    {
                        var c = pts[i].ConvertAll(p => p[a]);
                        c.Sort();
                        if (c.Count == 0) return $"NO bone table: nothing bound to {order[i]}";
                        lo[a] = c[(int)(c.Count * 0.05f)]; hi[a] = c[Mathf.Min(c.Count - 1, (int)(c.Count * 0.95f))];
                    }
                    table.centre[i] = (lo + hi) * 0.5f;
                    table.size[i] = Vector3.Max(hi - lo, Vector3.one * 0.06f);
                    said.Add($"{order[i]} at {table.restPos[i].ToString("0.00")} box {table.size[i].ToString("0.00")}");
                }
                return "bones: " + string.Join(", ", said);
            }
            finally { Object.DestroyImmediate(copy); }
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
            string layers = Layers(ctrl, clips);

            string info = "";
            var anchors = new List<string>();
            var made = new List<string>();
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
                string anchor = AddCapeAnchor(root.transform, smr) + "; " + AddBones(root, smr);
                string prefab = kind == "Trooper" ? $"{Dir}/SoldierRig_T{team}.prefab" : $"{Dir}/SoldierRig_{kind}_T{team}.prefab";
                PrefabUtility.SaveAsPrefabAsset(root, prefab);
                made.Add(prefab);
                info = $"{layers}; {smr.sharedMesh.vertexCount} vertices, {smr.sharedMesh.subMeshCount} submeshes, {smr.bones.Length} bones exposed, avatar {(anim.avatar != null && anim.avatar.isValid)}, mesh bounds {smr.sharedMesh.bounds.size}";
                anchors.Add($"{kind} T{team}: {anchor}");
                Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
            // The controller was made anew under its old GUID: a prefab already loaded has none until it is read again.
            foreach (var prefab in made) AssetDatabase.ImportAsset(prefab, ImportAssetOptions.ForceUpdate);
            return $"SoldierRig: {clips.Count} clips ({string.Join(", ", clips.ConvertAll(c => $"{c.name} {c.length:0.00}s{(c.isLooping ? " loop" : "")}"))}); {info}\n" + string.Join("\n", anchors);
        }
    }
}
