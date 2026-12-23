// WallLamps.cs -- a company's lamps on the coping of a field wall: true flame behind glass in the wing's colour, one for each
// squad, dark until the flame reaches it (lore section 4, the wall). For a walk on foot and a field's closing shot; nothing
// of the match's is touched.
using System.Collections;
using System.Collections.Generic;
using StarForge.World;
using UnityEngine;

namespace StarForge.View
{
    public sealed class WallLamps : MonoBehaviour
    {
        readonly List<(Renderer glass, Light light)> lamps = new List<(Renderer, Light)>();
        Material dark, lit;
        public int Count => lamps.Count;
        public int Lit { get; private set; }

        /// <summary>One by each place, on the nearest wall that stands within 6 m of it (none there: on the ground).</summary>
        public static WallLamps Make(GameWorld world, int team, IEnumerable<Vector2> places, Transform under = null)
        {
            var all = new GameObject("WallLamps").AddComponent<WallLamps>();
            if (under != null) all.transform.SetParent(under, false);
            Color glass = FXDirector.LampGlass(team, false, FXDirector.LampFlame);
            var shader = Shader.Find("StarForge/Unit");
            all.dark = new Material(shader) { name = "Wall lamp (dark)" };
            all.dark.SetColor("_BaseColor", glass * 0.35f);
            all.lit = new Material(shader) { name = "Wall lamp (lit)" };
            all.lit.SetColor("_BaseColor", glass);
            all.lit.SetColor("_EmissionColor", glass * 3.2f);
            foreach (var at in places) all.Put(world, at, glass);
            return all;
        }

        void Put(GameWorld world, Vector2 at, Color ink)
        {
            Vector3 on = world.Map.Ground(at);
            CoverWall best = null;
            foreach (var c in world.Walls) if (!c.smashed && (best == null || c.Distance(at) < best.Distance(at))) best = c;
            if (best != null && best.Distance(at) < 6f)
            {
                var p = Vector2.MoveTowards(best.Closest(at), best.Mid, 0.4f);
                on = new Vector3(p.x, best.top, p.y);
            }
            var glass = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            glass.name = "Lamp";
            DestroyImmediate(glass.GetComponent<Collider>());
            glass.transform.SetParent(transform, false);
            glass.transform.position = on + Vector3.up * 0.17f;
            glass.transform.localScale = new Vector3(0.24f, 0.17f, 0.24f);
            var r = glass.GetComponent<Renderer>();
            r.sharedMaterial = dark;
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.transform.position = on + Vector3.up * 0.55f;
            l.type = LightType.Point;
            l.range = 7f;
            l.intensity = 4.5f;
            l.color = ink;
            l.enabled = false;
            lamps.Add((r, l));
        }

        /// <summary>The next one takes the flame.</summary>
        public void Next()
        {
            if (Lit >= lamps.Count) return;
            lamps[Lit].glass.sharedMaterial = lit;
            lamps[Lit].light.enabled = true;
            Lit++;
        }

        /// <summary>Lamp to lamp along the wall.</summary>
        public void PassAlong(float apart) => StartCoroutine(Pass(apart));
        IEnumerator Pass(float apart) { while (Lit < lamps.Count) { Next(); yield return new WaitForSeconds(apart); } }

        void OnDestroy()
        {
            if (dark != null) Destroy(dark);
            if (lit != null) Destroy(lit);
        }
    }
}
