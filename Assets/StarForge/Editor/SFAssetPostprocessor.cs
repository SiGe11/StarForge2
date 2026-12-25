// SFAssetPostprocessor.cs — import settings for StarForge art, so dropping a
// re-exported FBX or a new texture into the folder needs no manual setup.
using System.IO;
using UnityEditor;
using UnityEngine;

namespace StarForge.EditorTools
{
    public class SFAssetPostprocessor : AssetPostprocessor
    {
        public const string TextureDir = "Assets/StarForge/Art/Textures/";
        public const string ModelDir = "Assets/StarForge/Art/Models/";
        public const string UiArtDir = "Assets/StarForge/UI/Art/";
        public const string HudArtDir = "Assets/StarForge/UI/Hud/";
        /// <summary>The command cards' emblems (Tools/pack_emblems.py; View/Emblems loads them by name).</summary>
        public const string EmblemDir = "Assets/StarForge/Resources/Emblems/";

        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith(FaunaDir) && Path.GetFileNameWithoutExtension(assetPath).EndsWith("_palette"))
            {
                // An animal's colours, one texel per part (Tools/blender/build_songbird.py):
                // every face's UVs sit on a texel centre, so no filtering, no mipmaps.
                var pi = (TextureImporter)assetImporter;
                pi.sRGBTexture = true;
                pi.mipmapEnabled = false;
                pi.filterMode = FilterMode.Point;
                pi.wrapMode = TextureWrapMode.Clamp;
                pi.textureCompression = TextureImporterCompression.Uncompressed;
                pi.npotScale = TextureImporterNPOTScale.None;
                return;
            }
            if (assetPath.StartsWith(HudArtDir) || assetPath.StartsWith(EmblemDir))
            {
                // The HUD's 9-slice frames (Tools/pack_hud_frame.py) and the cards' emblems (128 px drawn at
                // 56: 112 on a Retina panel, 2:1 on a 1x one): small, so no compression;
                // drawn at slice scale 0.5, 1:1 on a Retina panel and 2:1 on a 1x one, which
                // bilinear covers, so no mips (a mip picked by a stretched side's long axis
                // would blur it); alpha is the frame's coverage; clamped, or bilinear
                // filtering pulls the opposite edge into each side.
                var hi = (TextureImporter)assetImporter;
                hi.textureType = TextureImporterType.Default;
                hi.sRGBTexture = true;
                hi.alphaSource = TextureImporterAlphaSource.FromInput;
                hi.alphaIsTransparency = true;
                hi.mipmapEnabled = false;
                hi.filterMode = FilterMode.Bilinear;
                hi.wrapMode = TextureWrapMode.Clamp;
                hi.npotScale = TextureImporterNPOTScale.None;
                hi.textureCompression = TextureImporterCompression.Uncompressed;
                return;
            }
            if (assetPath.StartsWith(UiArtDir))
            {
                // The menu's illustrations are not powers of two (npotScale None keeps their aspect for UI Toolkit),
                // and an NPOT texture with a mip chain stays RGBA32 (keyart 21.5 MiB, each portrait 5.5 MiB in the player).
                // Without mips they take BC7 at their own size (keyart 4 MiB, mean error 0.6/255; SizeTrials.UiArtFormats).
                // Only keyart (a full-window backdrop, shown near its size) passes the minification check at 1, 1/2 and 1/3
                // (SizeTrials.UiCompare): the portraits are drawn at about a third of their size, where 7-9% of their texels
                // came out more than 8 levels off without mips (limit 4%), so they keep theirs.
                ((TextureImporter)assetImporter).mipmapEnabled = !assetPath.EndsWith("/keyart.jpg");
                return;
            }
            if (!assetPath.StartsWith(TextureDir)) return;
            var ti = (TextureImporter)assetImporter;
            string file = Path.GetFileNameWithoutExtension(assetPath);

            ti.maxTextureSize = 1024;
            ti.mipmapEnabled = true;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.anisoLevel = 4;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;

            if (assetPath.Contains("/Leaves/") && file.EndsWith("_col"))
            {
                // Leaf-spray cards (Tools/blender/make_leaf_cards.py) and the scanned
                // trees' baked clusters (bake_scanned_flora.py): alpha is coverage, and
                // the mipmaps keep it, or distant crowns thin out to nothing.
                ti.sRGBTexture = true;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = true;
                ti.mipMapsPreserveCoverage = true;
                ti.alphaTestReferenceValue = 0.45f;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = 1024;
            }
            else if (file.EndsWith("_nrm"))
            {
                // Scanned normal maps (Tools/fetch_assets.py): already OpenGL
                // tangent space, imported as they are. The leaf-card atlases' tiles
                // must not wrap into each other.
                ti.textureType = TextureImporterType.NormalMap;
                ti.convertToNormalmap = false;
                if (assetPath.Contains("/Leaves/")) ti.wrapMode = TextureWrapMode.Clamp;
            }
            else if (file.EndsWith("_ch"))
            {
                // Colour in RGB, height in A (Tools/blender/pack_textures.py): the
                // alpha is data, never transparency.
                ti.sRGBTexture = true;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = false;
            }
            else if (file.EndsWith("_n"))
            {
                // A grayscale height map (the hull plating's, Tools/make_panel_texture.py,
                // or the original's water photograph) turned into a normal map on import,
                // as the original's Sobel pass did on the CPU. Water swell has tiny
                // per-texel gradients and needs far more gain.
                ti.textureType = TextureImporterType.NormalMap;
                ti.convertToNormalmap = true;
                ti.normalmapFilter = TextureImporterNormalFilter.Sobel;
                ti.heightmapScale = file.StartsWith("water") ? 0.25f : 0.08f;
            }
            else if (file.StartsWith("foliage_"))
            {
                // Data (Tools/make_leaf_textures.py): leaf normal xy, occlusion, shade.
                ti.sRGBTexture = false;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = false;
                ti.maxTextureSize = 512;
            }
            else if (file == "smoke_puffs")
            {
                // Data, not colour: normal xy, occlusion, coverage (Tools/make_smoke_puffs.py).
                ti.sRGBTexture = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = false;
            }
            else if (file.StartsWith("fx_"))
            {
                // Simulated flipbooks (Tools/blender/render_flipbooks.py): 8x8 cells (256, or
                // 384 for the explosion's 3072 sheet), four data channels premultiplied by
                // coverage -- sun-lit smoke, fire, sky-lit smoke, coverage (SF_Flipbook).
                ti.sRGBTexture = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = false;
                ti.maxTextureSize = 4096;
                // Scaled up to the next power of two: kept at 3072 the sheet is never
                // block-compressed (RGBA32, 50 MB with mips, even with BC7 asked for by name);
                // at 4096 it is BC7, 22 MB.
                ti.npotScale = TextureImporterNPOTScale.ToLarger;
            }
            else if (file == "explosion" || file == "flames" || file == "particles" || file == "scorch")
            {
                // Bright-on-black sheets: coverage comes from luminance.
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.alphaSource = TextureImporterAlphaSource.FromGrayScale;
                ti.alphaIsTransparency = false;
            }
            else if (file.StartsWith("sf_ui_") || file.StartsWith("sf_decal_"))
            {
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = true;
                ti.maxTextureSize = 512;
            }
            else if (file == "armor" || file == "iron")
            {
                // Plating (a hull's, the infantry's) in red and green, the chipped paint's field in
                // blue (Tools/pack_surfaces.py), where a struck plate shows its damage in alpha
                // (Tools/pack_marks.py): data SF_Unit reads with the panels, never
                // transparency (which would bleed the colour into the unstruck plate).
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = false;
            }
            else if (file == "fog_unknown")
            {
                // The survey grid over ground never seen (SF_FogOfWar): one channel of
                // lines two texels wide at 2048, so it keeps its size; trilinear, since
                // from the overview a line is finer than a pixel.
                ti.textureType = TextureImporterType.SingleChannel;
                ti.sRGBTexture = false;
                ti.maxTextureSize = 2048;
                ti.filterMode = FilterMode.Trilinear;
                // The channel to keep is only in the settings block (the importer's own
                // default for this type is alpha, which a grey PNG does not have).
                var one = new TextureImporterSettings();
                ti.ReadTextureSettings(one);
                one.singleChannelComponent = TextureImporterSingleChannelComponent.Red;
                ti.SetTextureSettings(one);
            }
            else if (file == "cape_fabric")
            {
                // The capes' weave and embroidered band (InfantryCape): the band runs on along
                // each trim past the texture's width, mirrored so it never shows a seam.
                ti.wrapModeU = TextureWrapMode.Mirror;
                ti.wrapModeV = TextureWrapMode.Repeat;
            }
            else if (file == "sky_day")
            {
                // The day sky (Tools/blender/pack_sky.py): linear light in half floats, a latitude-longitude
                // picture for Skybox/Panoramic. It joins up round the horizon and never pole to pole
                // (wrapped in V, the zenith's row filtered into the ground's). BC6H in the player.
                ti.sRGBTexture = false;
                ti.alphaSource = TextureImporterAlphaSource.None;
                ti.wrapModeU = TextureWrapMode.Repeat;
                ti.wrapModeV = TextureWrapMode.Clamp;
                ti.anisoLevel = 1;
            }
        }

        public const string AudioDir = "Assets/StarForge/Audio/";

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(AudioDir)) return;
            var ai = (AudioImporter)assetImporter;
            var set = ai.defaultSampleSettings;
            set.compressionFormat = AudioCompressionFormat.Vorbis;
            if (assetPath.Contains("/Music/"))
            {
                // Three 48 s stems: streamed, not held decoded in memory.
                set.loadType = AudioClipLoadType.Streaming;
                set.quality = 0.55f;
            }
            else if (assetPath.Contains("/Ambience/") && !Path.GetFileName(assetPath).StartsWith("bird"))
            {
                set.loadType = AudioClipLoadType.CompressedInMemory;
                set.quality = 0.5f;
            }
            else
            {
                // Short effects, played many times a second in a fight.
                set.loadType = AudioClipLoadType.DecompressOnLoad;
                set.quality = 0.7f;
            }
            ai.defaultSampleSettings = set;
            ai.forceToMono = false;
            ai.loadInBackground = assetPath.Contains("/Music/");
        }

        public const string FaunaDir = "Assets/StarForge/Art/Fauna/";

        void OnPreprocessModel()
        {
            if (assetPath.StartsWith(FaunaDir))
            {
                // Quaternius's animals (Tools/pack_fauna.py): rigged, with their cycles
                // as legacy clips View/Fauna.cs plays directly. Their materials are
                // plain grey, so none are imported; SceneAssembler colours them.
                var fm = (ModelImporter)assetImporter;
                fm.globalScale = 1f;
                fm.useFileScale = true;
                fm.bakeAxisConversion = true;
                fm.importCameras = false;
                fm.importLights = false;
                fm.importBlendShapes = false;
                fm.animationType = ModelImporterAnimationType.Legacy;
                fm.importAnimation = true;
                fm.animationWrapMode = WrapMode.Loop;
                // The Biolab's creatures (Tools/blender/build_creatures.py) keep their materials'
                // names, which PrefabBuilder colours them by: the submesh order is not the file's
                // slot order (the wasp's wings took its stripes' colour by index).
                fm.materialImportMode = Path.GetFileName(assetPath).StartsWith("Creature_")
                    ? ModelImporterMaterialImportMode.ImportStandard : ModelImporterMaterialImportMode.None;
                fm.isReadable = false;
                return;
            }
            if (!assetPath.StartsWith(ModelDir)) return;
            var mi = (ModelImporter)assetImporter;
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.bakeAxisConversion = true;
            mi.importNormals = ModelImporterNormals.Import;
            mi.importTangents = ModelImporterTangents.CalculateMikk;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importBlendShapes = false;
            // The ore stays readable: a runtime NavMesh rebuild now and then took an ore node's
            // meshes in spite of its ignore modifier, which the Editor reads and a player cannot
            // ("does not allow read access"), so the two built different tiles (BugTrials.OreSourceRead).
            mi.isReadable = assetPath.EndsWith("/SF_ORE.fbx");
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.optimizeMeshPolygons = true;
            mi.optimizeMeshVertices = true;
            // Keep the Blender slot names on embedded materials; the prefab
            // builder remaps each slot to a URP material by that name.
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            // A rigged soldier (Tools/blender/build_soldier_rig.py): its clips drive it through
            // an Animator, with the bones' transforms optimised away (no hierarchy to update).
            if (assetPath.EndsWith(RigSuffix))
            {
                mi.animationType = ModelImporterAnimationType.Generic;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = true;
                mi.animationCompression = ModelImporterAnimationCompression.Optimal;
                mi.optimizeGameObjects = true;
                mi.removeConstantScaleCurves = true;   // every scale in every clip is 1
                // Each part is bound whole to one bone.
                mi.skinWeights = ModelImporterSkinWeights.Custom;
                mi.maxBonesPerVertex = 1;
                // The field celebrant (build_celebrant_rig.py): cloth over the joints takes two bones a vertex, and her
                // lamp's bones stay in the hierarchy (FXDirector.Celebrants scales LampLight to put the lamp out).
                if (assetPath.Contains("/SF_CELEBRANT") || assetPath.EndsWith("/SF_SISTER_RIG.fbx") || assetPath.Contains("/SF_SHIRT")) { mi.maxBonesPerVertex = 2; mi.optimizeGameObjects = false; mi.removeConstantScaleCurves = false; }   // her skirt bones hold a non-rest scale kneeling
                // A soldier's chest stays a transform the Animator drives: his cape rides it (SoldierRigBuilder's CapeAnchor).
                if (mi.optimizeGameObjects)
                {
                    string chest = System.Array.Find(mi.transformPaths ?? new string[0], t => t.EndsWith("/chest")) ?? RigChest;
                    mi.extraExposedTransformPaths = new[] { chest };
                }
            }
        }

        /// <summary>What SF_Unit's vertex stage looks for in a rest position's w (a mesh without the channel
        /// reads 0 or 1 there, by the platform).</summary>
        public const float RestFlag = 2f;

        /// <summary>A rig's mesh keeps Blender's axes (the armature carries the turn, SoldierRigBuilder.AddCapeAnchor):
        /// this stands it up and faces it as its static model stands (SF_TROOPER.fbx against SF_TROOPER_RIG.fbx),
        /// so a soldier's trunk, head and legs carry the very plating and chips his model and icon show
        /// (RigRestTrials.Check: a rest point's nearest model vertex, median 0.0002 m). The arms are bound
        /// held out, so theirs are their own.</summary>
        public static readonly Quaternion RestUpright = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(90f, 0f, 0f);

        /// <summary>A skinned mesh takes its bind pose along as two more vertex channels (TEXCOORD1 the position
        /// with RestFlag in w, TEXCOORD2 the normal, both stood upright): SF_Unit anchors its plating, paint
        /// chips and char there, or they slide over every limb that moves (the shader is handed posed
        /// positions). A rigid image of the posed surface, which is all the detail asks. TEXCOORD1 on purpose:
        /// the one channel the player's vertex compression leaves at full floats. A rig imported before this
        /// has no channel and draws as it did: RigRestTrials.Reimport brings it in, .Check proves it.</summary>
        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith(ModelDir)) return;
            if (!assetPath.EndsWith(RigSuffix)) { MarkLooseParts(root); return; }
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = smr.sharedMesh;
                if (mesh == null) continue;
                var at = mesh.vertices;
                var normals = mesh.normals;
                var rest = new System.Collections.Generic.List<Vector4>(at.Length);
                var restNormal = new System.Collections.Generic.List<Vector3>(at.Length);
                for (int i = 0; i < at.Length; i++)
                {
                    Vector3 p = RestUpright * at[i];
                    rest.Add(new Vector4(p.x, p.y, p.z, RestFlag));
                    restNormal.Add(i < normals.Length ? RestUpright * normals[i] : Vector3.up);
                }
                mesh.SetUVs(1, rest);
                mesh.SetUVs(2, restNormal);
            }
        }

        /// <summary>Vertex colour A: the damage each part of View/LooseParts goes at, 1 on all that stays. A part is a
        /// shell of its own in the mesh, found by its middle and size; whatever lies wholly within its box (straps,
        /// rivets, a sight's glass) goes with it.</summary>
        void MarkLooseParts(GameObject root)
        {
            string model = Path.GetFileNameWithoutExtension(assetPath);
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = mf.sharedMesh;
                if (mesh == null) continue;
                var rows = System.Array.FindAll(StarForge.View.LooseParts.All, p => p.model == model && p.mesh == StarForge.View.LooseParts.MeshName(mesh));
                if (rows.Length == 0) continue;
                var at = mesh.vertices;
                var colours = mesh.colors32;
                if (colours.Length != at.Length) { Debug.LogError($"LooseParts: {model} has no vertex colours"); continue; }
                // Shells: triangles joined through corners at the same place (hard edges split the vertices).
                var up = new int[at.Length];
                var byPlace = new System.Collections.Generic.Dictionary<Vector3Int, int>();
                int Top(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
                for (int i = 0; i < at.Length; i++)
                {
                    up[i] = i;
                    var cell = Vector3Int.RoundToInt(at[i] * 5000f);
                    if (byPlace.TryGetValue(cell, out int same)) up[i] = Top(same); else byPlace[cell] = i;
                }
                var tris = mesh.triangles;
                for (int k = 0; k < tris.Length; k += 3) { up[Top(tris[k])] = Top(tris[k + 1]); up[Top(tris[k + 1])] = Top(tris[k + 2]); }
                var box = new System.Collections.Generic.Dictionary<int, Bounds>();
                for (int i = 0; i < at.Length; i++)
                {
                    int s = Top(i);
                    if (box.TryGetValue(s, out var b)) { b.Encapsulate(at[i]); box[s] = b; } else box[s] = new Bounds(at[i], Vector3.zero);
                }
                var goes = new System.Collections.Generic.Dictionary<int, float>();
                int found = 0;
                foreach (var row in rows)
                {
                    bool hit = false;
                    foreach (var b in box.Values) hit |= (b.center - row.at).magnitude < 0.04f && (b.size - row.size).magnitude < 0.06f;
                    if (!hit) { Debug.LogError($"LooseParts: no shell in {model} at {row.at} of size {row.size}: measure the part again"); continue; }
                    found++;
                    var whole = new Bounds(row.at, row.size + Vector3.one * 0.12f);
                    foreach (var kv in box)
                        if (whole.Contains(kv.Value.min) && whole.Contains(kv.Value.max)) goes[kv.Key] = row.lostAt;
                }
                for (int i = 0; i < at.Length; i++) colours[i].a = goes.TryGetValue(Top(i), out float when) ? (byte)Mathf.RoundToInt(when * 255f) : (byte)255;
                mesh.colors32 = colours;
                Debug.Log($"LooseParts: {model}/{mesh.name}: {found} of {rows.Length} parts found, {goes.Count} shells of {box.Count} marked");
            }
        }

        public const string RigSuffix = "_RIG.fbx";
        /// <summary>The chest bone's path in a soldier rig (build_soldier_rig.py: armature 'Soldier', KayKit's bones),
        /// used when the importer has no paths yet (a first import).</summary>
        public const string RigChest = "Soldier/root/hips/spine/chest";
        /// <summary>The rig's clips that play round and round; the rest run once.</summary>
        static readonly string[] RigLoops = { "Idle", "Walk", "Run", "Sneak", "CrouchWalk", "CrouchIdle", "CrouchAim", "Crawl", "ProneAim", "Aim", "PistolAim", "CrouchPistol", "RunPistol",
            "WalkBack", "WalkLeft", "WalkRight", "CrouchBack", "CrouchLeft", "CrouchRight", "WalkAimL", "WalkAim", "WalkAimR",
            "CrouchWalkAimL", "CrouchWalkAim", "CrouchWalkAimR", "MovePistol", "LowPistol",
            // The wounded and the drag (GameWorld.Wounds), and the field celebrant's own (Idle and Walk above).
            "DragWalk", "WoundedLie", "WoundedDragged", "WoundedCrawl", "IdleLampUp", "Comfort", "Drag", "Vigil" };

        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(ModelDir) || !assetPath.EndsWith(RigSuffix)) return;
            var mi = (ModelImporter)assetImporter;
            var clips = mi.defaultClipAnimations;
            foreach (var c in clips)
            {
                // Blender writes "armature|action".
                int bar = c.name.LastIndexOf('|');
                if (bar >= 0) c.name = c.name.Substring(bar + 1);
                c.loopTime = System.Array.IndexOf(RigLoops, c.name) >= 0;
                c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = false;
            }
            mi.clipAnimations = clips;
        }
    }
}
