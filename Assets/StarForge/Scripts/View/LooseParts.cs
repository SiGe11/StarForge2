// LooseParts.cs -- what a machine loses as it is shot up (backlog 15): stowage bins, skirts, exhausts, a wing tip.
// One table for both sides of it: SFAssetPostprocessor finds each part's shell in the model at import and writes the
// damage it goes at into vertex colour alpha (SF_Unit collapses those vertices, in every pass: no discard), and
// UnitView reads the same rows to throw the scrap when one goes. Only what is bolted on over closed hull is listed.
// A row whose shell the import does not find is an error there: after remodelling, measure the parts again.
using System.Collections.Generic;
using UnityEngine;

namespace StarForge.View
{
    public static class LooseParts
    {
        public readonly struct Part
        {
            public readonly string model;
            /// <summary>The mesh the shell is in: the model's own, or a group of it (the frame of `at` is that mesh's).</summary>
            public readonly string mesh;
            /// <summary>The shell's middle and size in the model's own frame (metres, y up, z ahead).</summary>
            public readonly Vector3 at, size;
            /// <summary>The damage (UnitView.Hurt, 0..1) it goes at, before the unit's own share.</summary>
            public readonly float lostAt;
            public Part(string model, float x, float y, float z, float sx, float sy, float sz, float lostAt, string mesh = null)
            {
                this.mesh = mesh ?? model.Substring(3);
                this.model = model; at = new Vector3(x, y, z); size = new Vector3(sx, sy, sz);
                // As the vertex colour holds it, or the shader and UnitView would part company.
                this.lostAt = Mathf.Round(lostAt * 255f) / 255f;
            }
        }

        public static readonly Part[] All =
        {
            new Part("SF_MAULER_HULL", 1.53f, 1.415f, 0.48f, 0.22f, 0.20f, 0.54f, 0.25f),
            new Part("SF_MAULER_HULL", -1.34f, 1.40f, 0.90f, 0.52f, 0.22f, 0.64f, 0.40f),
            new Part("SF_MAULER_HULL", -1.38f, 1.405f, -1.14f, 0.18f, 0.17f, 0.84f, 0.52f),
            new Part("SF_MAULER_HULL", 1.34f, 1.42f, -1.30f, 0.60f, 0.26f, 0.80f, 0.66f),
            new Part("SF_MAULER_HULL", 1.595f, 1.06f, -0.12f, 0.16f, 0.44f, 0.79f, 0.35f),
            new Part("SF_MAULER_HULL", -1.595f, 1.06f, 0.78f, 0.16f, 0.44f, 0.79f, 0.60f),
            new Part("SF_MAULER_TURRET", 0.62f, 0.54f, 0.10f, 0.15f, 0.21f, 0.48f, 0.45f),
            new Part("SF_MAULER_TURRET", -0.62f, 0.54f, 0.10f, 0.15f, 0.21f, 0.48f, 0.70f),
            new Part("SF_LANCER_HULL", 1.20f, 1.155f, -1.05f, 0.32f, 0.11f, 0.72f, 0.28f),
            new Part("SF_LANCER_HULL", 1.425f, 0.92f, 0f, 0.12f, 0.34f, 0.80f, 0.40f),
            new Part("SF_LANCER_HULL", -1.425f, 0.92f, 0.90f, 0.12f, 0.34f, 0.80f, 0.52f),
            new Part("SF_LANCER_HULL", -1.425f, 0.92f, -0.90f, 0.12f, 0.34f, 0.80f, 0.68f),
            new Part("SF_LANCER_TURRET", 0f, 0.42f, -0.86f, 0.72f, 0.05f, 0.24f, 0.58f),
            new Part("SF_AEGIS_HULL", 1.06f, 1.185f, -1.12f, 0.29f, 0.19f, 0.64f, 0.30f),
            new Part("SF_AEGIS_HULL", 0.86f, 1.20f, -0.40f, 0.08f, 0.40f, 1.60f, 0.45f),
            new Part("SF_AEGIS_HULL", 0.45f, 1.40f, -1.40f, 0.50f, 0.16f, 0.60f, 0.56f),
            new Part("SF_AEGIS_HULL", -0.18f, 0.97f, -1.775f, 0.74f, 0.74f, 0.25f, 0.70f),
            new Part("SF_AEGIS_TURRET", 0f, 0.158f, 0.082f, 0.80f, 0.73f, 0.34f, 0.62f, "Head"),
            new Part("SF_MECHHUNTER_HULL", 0.66f, 0.88f, 0.05f, 0.06f, 0.20f, 1.40f, 0.35f),
            new Part("SF_MECHHUNTER_HULL", -0.66f, 0.88f, 0.05f, 0.06f, 0.20f, 1.40f, 0.60f),
            new Part("SF_SKIMMER", 0.80f, 1.08f, -0.822f, 0.06f, 0.44f, 0.59f, 0.42f),
            new Part("SF_SKIMMER", -0.80f, 0.43f, -0.40f, 0.36f, 0.06f, 0.38f, 0.60f),
            new Part("SF_SWIFT", 1.19f, 0.358f, -0.985f, 0.30f, 0.05f, 0.20f, 0.28f),
            new Part("SF_SWIFT", 1.56f, 0.36f, -0.573f, 0.39f, 0.09f, 0.72f, 0.45f),
            new Part("SF_SWIFT", -0.69f, 0.358f, -1.05f, 0.67f, 0.05f, 0.25f, 0.62f),
            new Part("SF_KESTREL", 0.435f, 0.42f, -0.86f, 0.07f, 0.34f, 0.44f, 0.30f),
            new Part("SF_KESTREL", -0.66f, 0.694f, 0f, 0.34f, 0.03f, 0.44f, 0.45f),
            new Part("SF_KESTREL", -0.435f, 0.42f, -0.86f, 0.07f, 0.34f, 0.44f, 0.60f),
            new Part("SF_HAULER", 1.10f, 1.20f, -0.55f, 0.10f, 0.60f, 0.12f, 0.30f),
            new Part("SF_HAULER", -1.10f, 1.20f, 0.20f, 0.10f, 0.60f, 0.12f, 0.45f),
            new Part("SF_HAULER", 1.02f, 1.40f, -0.55f, 0.06f, 0.36f, 1.60f, 0.55f),
            new Part("SF_HAULER", -0.50f, 1.95f, 0.85f, 0.20f, 0.50f, 0.20f, 0.66f),
            new Part("SF_WORKER", -0.74f, 0.885f, -0.28f, 0.24f, 0.24f, 0.54f, 0.40f),
            new Part("SF_WORKER", -0.30f, 1.22f, 0.54f, 0.42f, 0.26f, 0.06f, 0.52f),
            new Part("SF_WORKER", 0.30f, 1.51f, -0.02f, 0.17f, 0.42f, 0.17f, 0.66f),
            new Part("SF_PROSPECTOR", 0.79f, 1.18f, -0.62f, 0.07f, 0.28f, 1.04f, 0.35f),
            new Part("SF_PROSPECTOR", -0.665f, 1.08f, 0.78f, 0.06f, 0.34f, 0.76f, 0.50f),
            new Part("SF_PROSPECTOR", -0.52f, 1.41f, 0.20f, 0.14f, 0.62f, 0.14f, 0.68f),
            new Part("SF_IRONCLAD_TORSO", -0.33f, 1.18f, -0.12f, 0.42f, 0.05f, 0.50f, 0.30f),
            new Part("SF_IRONCLAD_TORSO", -0.46f, 1.17f, -1.00f, 0.13f, 0.66f, 0.14f, 0.50f),
            new Part("SF_IRONCLAD_TORSO", 0f, 0.60f, 0.642f, 1.16f, 0.76f, 0.19f, 0.72f),
        };

        /// <summary>A part on one unit: where it hangs, and the damage it goes at on this unit (as SF_Unit reckons it).</summary>
        public struct Hung { public Transform on; public Vector3 at; public float size, lostAt; public bool lost; }

        /// <summary>The unit's own share, so two hurt tanks of a kind lose their parts in another order: SF_Unit's SFPartLost.</summary>
        public static float LostAt(float lostAt, float seed) => lostAt + (Mathf.Repeat(lostAt * 13.7f + seed, 1f) - 0.5f) * 0.2f;

        public static string MeshName(Mesh mesh) => mesh.name.StartsWith("SF_") ? mesh.name.Substring(3) : mesh.name;

        /// <summary>The parts this model carries, or null.</summary>
        public static Hung[] On(Renderer[] renderers, float seed)
        {
            List<Hung> list = null;
            // Groups share names between models (Head): the unit must carry the model itself too.
            string Mesh(Renderer r)
            {
                var mf = r != null ? r.GetComponent<MeshFilter>() : null;
                return mf != null && mf.sharedMesh != null ? MeshName(mf.sharedMesh) : "";
            }
            var names = new string[renderers.Length];
            for (int i = 0; i < names.Length; i++) names[i] = Mesh(renderers[i]);
            for (int i = 0; i < names.Length; i++)
            {
                if (names[i].Length == 0) continue;
                foreach (var p in All)
                    if (p.mesh == names[i] && System.Array.IndexOf(names, p.model.Substring(3)) >= 0)
                        (list ??= new List<Hung>()).Add(new Hung { on = renderers[i].transform, at = p.at, size = Mathf.Max(p.size.x, p.size.y, p.size.z), lostAt = LostAt(Mathf.Round(p.lostAt * 255f) / 255f, seed) });
            }
            return list?.ToArray();
        }
    }
}
