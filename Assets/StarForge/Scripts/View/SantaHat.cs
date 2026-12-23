// SantaHat.cs — Christmas (backlog 108, the author's note of 2026-12-23): from 24 December 18:00 to the end of
// 1 January (the octave's last day), by the computer's clock and only where its calendar is Gregorian, 12% of the
// infantry in a Skirmish wear a Santa hat. Look only: UnitView makes it, the simulation never knows.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Scripting.LifecycleManagement;
using StarForge.Sim;
using StarForge.World;

namespace StarForge.View
{
    [NoAutoStaticsCleanup]
    public sealed class SantaHat : MonoBehaviour
    {
        public const float Chance = 0.12f;

        /// <summary>For trials: -1 the rule decides, 0 nobody, 1 every soldier. Cleared at every play entry.</summary>
        public static int Force = -1;
        /// <summary>The date instead of the clock's: a trial's, or the player's -sfdate. Cleared at every play entry.</summary>
        public static DateTime? TestDate;
        /// <summary>This match has hats: decided once, at its start (<see cref="BeginMatch"/>).</summary>
        public static bool On { get; private set; }

        // On the cowl's lid (build_models.build_trooper: top at 1.87, 0.17 x 0.14 half-wide), in body space.
        static readonly Vector3 Seat = new Vector3(0f, 1.845f, -0.013f);
        static Mesh hatMesh;
        static Material hatMat;

        MeshRenderer mr;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Force = -1;
            On = false;
            TestDate = null;
            if (Application.isEditor) return;   // the Editor's command line is Unity's own
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-sfdate");
            if (i >= 0 && i + 1 < args.Length && DateTime.TryParse(args[i + 1], System.Globalization.CultureInfo.InvariantCulture,
                                                                   System.Globalization.DateTimeStyles.None, out var d)) TestDate = d;
        }

        /// <summary>Before anything spawns. <paramref name="skirmish"/>: a real match from the setup screen, played or
        /// observed (GameBootstrap.StartMatch).</summary>
        public static void BeginMatch(bool skirmish)
        {
            var now = TestDate ?? DateTime.Now;
            On = skirmish && InSeason(now) && Gregorian(SystemCalendar());
            if (TestDate != null) Debug.Log($"[SantaHat] {now:yyyy-MM-dd HH:mm}, calendar '{SystemCalendar()}', skirmish {skirmish}: hats {(On ? "on" : "off")}");
        }

        /// <summary>A match of the player's own from the setup screen: no Season engagement, mission or test.</summary>
        public static bool Skirmish(bool realMatch, bool season, bool mission) => realMatch && !season && !mission;

        /// <summary>DateTime's Month and Day are Gregorian whatever the culture.</summary>
        public static bool InSeason(DateTime t) =>
            t.Month == 12 && (t.Day > 24 || t.Day == 24 && t.Hour >= 18) || t.Month == 1 && t.Day == 1;

        /// <summary>A hash of the unit and the map, never the match's stream.</summary>
        public static bool Drawn(int unitId, uint mapSeed) =>
            (NightRules.Hash((uint)unitId * 0x9E3779B1u ^ mapSeed ^ 0x5A17AC1Au) & 0xFFFFFF) / 16777216f < Chance;

        public static bool Wears(Unit u) =>
            Force != 0 && (On || Force == 1) && InfantryCape.Eligible(u.def) && (Force == 1 || Drawn(u.id, u.World.Map.seed));

        // ---- the system's calendar ----
        // CultureInfo does not know it: Unity's Mono reads en-US on macOS whatever is set, so the system is asked.

        /// <summary>An id that could not be read counts as Gregorian, nearly every computer's.</summary>
        public static bool Gregorian(string id) => string.IsNullOrEmpty(id) || id == "gregorian" || id == "iso8601";

        /// <summary>The calendar the user's system is set to ("gregorian", "buddhist", ...), empty if unknown.</summary>
        public static string SystemCalendar()
        {
            try
            {
#if UNITY_EDITOR_OSX || (UNITY_STANDALONE_OSX && !UNITY_EDITOR)
                IntPtr cal = CFCalendarCopyCurrent();
                if (cal == IntPtr.Zero) return "";
                var b = new byte[64];
                bool ok = CFStringGetCString(CFCalendarGetIdentifier(cal), b, (IntPtr)b.Length, 0x08000100) != 0;   // UTF-8
                CFRelease(cal);
                int n = Array.IndexOf(b, (byte)0);
                return ok && n > 0 ? System.Text.Encoding.UTF8.GetString(b, 0, n) : "";
#elif UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
                var s = new System.Text.StringBuilder(16);
                if (GetLocaleInfoEx(null, 0x1009, s, s.Capacity) == 0 || !int.TryParse(s.ToString(), out int id)) return "";   // LOCALE_ICALENDARTYPE
                return id == 1 || id == 2 || id >= 9 && id <= 12 ? "gregorian" : "windows " + id;   // CAL_GREGORIAN and its language forms
#else
                return "";
#endif
            }
            catch (Exception) { return ""; }
        }

#if UNITY_EDITOR_OSX || (UNITY_STANDALONE_OSX && !UNITY_EDITOR)
        const string CF = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
        [DllImport(CF)] static extern IntPtr CFCalendarCopyCurrent();
        [DllImport(CF)] static extern IntPtr CFCalendarGetIdentifier(IntPtr calendar);
        [DllImport(CF)] static extern byte CFStringGetCString(IntPtr s, byte[] buffer, IntPtr size, uint encoding);
        [DllImport(CF)] static extern void CFRelease(IntPtr o);
#elif UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern int GetLocaleInfoEx(string locale, uint type, System.Text.StringBuilder data, int size);
#endif

        // ---- the hat ----

        /// <summary>On the rig's chest <paramref name="anchor"/> (the cowl is the breastplate's: no head bone moves it),
        /// or with none on the rigid <paramref name="body"/>.</summary>
        public static SantaHat Make(Transform body, Transform anchor)
        {
            var fx = FXDirector.Current;
            if (body == null || fx == null || fx.debrisMaterial == null) return null;
            // Unity's null check, not ??=: the statics outlive a play session, the native objects may not.
            if (hatMat == null)
            {
                hatMat = new Material(fx.debrisMaterial) { name = "SF_SantaHat" };   // as the cape: no new shader or variant
                hatMat.SetColor("_BaseColor", Color.white);
            }
            if (hatMesh == null) hatMesh = BuildMesh();
            var go = new GameObject("SantaHat");
            // The anchor stands at the cape's Origin in the bind pose, turned as the body.
            go.transform.SetParent(anchor != null ? anchor : body, false);
            go.transform.localPosition = anchor != null ? Seat - InfantryCape.Origin : Seat;
            go.AddComponent<MeshFilter>().sharedMesh = hatMesh;
            var hat = go.AddComponent<SantaHat>();
            hat.mr = go.AddComponent<MeshRenderer>();
            hat.mr.sharedMaterial = hatMat;
            hat.mr.shadowCastingMode = ShadowCastingMode.Off;   // Particles/Simple Lit has no shadow pass
            return hat;
        }

        /// <summary>Hidden by the fog with its wearer (UnitView's renderer list is older than the hat).</summary>
        public void Show(bool visible) { if (mr.enabled != visible) mr.enabled = visible; }

        /// <summary>He fell from his feet: his rig is off and his wreck is the rigid body. After UnitWreck.Create, which
        /// boxes the body by its meshes: the hat must not be in the box.</summary>
        public void Rehang(Transform body)
        {
            transform.SetParent(body, false);
            transform.localPosition = Seat;
            transform.localRotation = Quaternion.identity;
        }

        /// <summary>For trials: each part's volume about its own middle in litres (cloth, band, bobble), negative if its
        /// faces look inward (the first version's did, and showed its far inner wall).</summary>
        public static float[] Bulge()
        {
            var m = BuildMesh(false);
            var v = m.vertices; var t = m.triangles;
            var ends = new[] { 8 * 17, 17 * 17, 26 * 17 };
            var sum = new float[3];
            for (int p = 0; p < 3; p++)
            {
                int from = p == 0 ? 0 : ends[p - 1];
                Vector3 mid = Vector3.zero;
                for (int i = from; i < ends[p]; i++) mid += v[i] / (ends[p] - from);
                for (int i = 0; i < t.Length; i += 3)
                    if (t[i] >= from && t[i] < ends[p])
                        sum[p] += Vector3.Dot(v[t[i]] - mid, Vector3.Cross(v[t[i + 1]] - mid, v[t[i + 2]] - mid)) / 6f * 1000f;
            }
            DestroyImmediate(m);
            return sum;
        }

        static Mesh BuildMesh(bool upload = true)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            Color red = new Color(0.80f, 0.07f, 0.08f).linear, white = new Color(0.95f, 0.94f, 0.91f).linear;
            const int Seg = 16;

            // A ring of `Seg` points joined to the one before; the normals come from the finished surface.
            void Rings(int rings, Func<int, int, Vector3> at, Color col)
            {
                int first = v.Count;
                for (int r = 0; r < rings; r++)
                    for (int s = 0; s <= Seg; s++) { v.Add(at(r, s)); c.Add(col); }
                for (int r = 0; r + 1 < rings; r++)
                    for (int s = 0; s < Seg; s++)
                    {
                        int a = first + r * (Seg + 1) + s, b = a + Seg + 1;
                        t.Add(a); t.Add(a + 1); t.Add(b);   // facing out (SantaHatTrials.Check: Bulge)
                        t.Add(a + 1); t.Add(b + 1); t.Add(b);
                    }
            }
            // The cowl's plan: a rounded rectangle (superellipse), not an ellipse its corners would come through.
            Vector3 Plan(int s, float x, float z)
            {
                float a = -s * Mathf.PI * 2f / Seg, k = Mathf.Cos(a), m = Mathf.Sin(a);
                return new Vector3(Mathf.Sign(k) * Mathf.Pow(Mathf.Abs(k), 0.72f) * x, 0f, Mathf.Sign(m) * Mathf.Pow(Mathf.Abs(m), 0.72f) * z);
            }
            // The cloth: up, over and down to his left.
            var path = new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 0.10f, -0.005f), new Vector3(-0.015f, 0.20f, -0.015f), new Vector3(-0.06f, 0.29f, -0.02f),
                               new Vector3(-0.14f, 0.335f, -0.02f), new Vector3(-0.225f, 0.31f, -0.015f), new Vector3(-0.28f, 0.235f, -0.01f), new Vector3(-0.30f, 0.15f, 0f) };
            var wide = new[] { 1f, 0.95f, 0.80f, 0.62f, 0.45f, 0.31f, 0.20f, 0.10f };
            Rings(path.Length, (r, s) =>
            {
                Vector3 along = path[Mathf.Min(r + 1, path.Length - 1)] - path[Mathf.Max(r - 1, 0)];
                if (r == 0) along = Vector3.up;
                return path[r] + Quaternion.FromToRotation(Vector3.up, along) * Plan(s, 0.185f * wide[r], 0.155f * wide[r]);
            }, red);
            // The fur band round the cowl's top, and the bobble.
            const int Tube = 8;
            Rings(Tube + 1, (r, s) =>
            {
                float a = Mathf.PI - r * Mathf.PI * 2f / Tube;   // the tube's own seam on the inner side, against the cowl
                return Plan(s, 0.196f + 0.036f * Mathf.Cos(a), 0.166f + 0.036f * Mathf.Cos(a)) + Vector3.up * (0.01f - 0.045f * Mathf.Sin(a));
            }, white);
            Rings(9, (r, s) =>
            {
                float lat = (r / 8f - 0.5f) * Mathf.PI, lon = -s * Mathf.PI * 2f / Seg;
                return new Vector3(-0.30f, 0.11f, 0f) + 0.066f * new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
            }, white);

            var mesh = new Mesh { name = "SF_SantaHat" };
            mesh.SetVertices(v);
            mesh.SetColors(c);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            // Closed rings hold their seam twice: one normal for both, or a crease shows.
            mesh.GetNormals(n);
            for (int i = 0; i + Seg < n.Count; i += Seg + 1) n[i] = n[i + Seg] = (n[i] + n[i + Seg]).normalized;
            mesh.SetNormals(n);
            mesh.RecalculateBounds();
            if (upload) mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
