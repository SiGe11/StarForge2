// MapLayout.cs -- how big a field is, where its sides stand and how its ore is turned round the centre
// (backlog 32, docs/alliances-design.md section 4). An input of MapGenerator.Generate, so a mission can bring its own.
//
// Pair is the 1 v 1 field as it always was, to the bit: every count and draw of the generator is worked out from
// the layout so that Pair gives the numbers that stood there as constants.
using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace StarForge.World
{
    [NoAutoStaticsCleanup]
    public sealed class MapLayout
    {
        /// <summary>The field the generator's fixed counts (rocks, groves, walls) were set for.</summary>
        const float PairSize = 256f;

        public readonly string name;
        /// <summary>The field's side in metres; a multiple of 16 (the coarsest grid's cell is 8 m, and the half of it stays whole).</summary>
        public readonly float size;
        /// <summary>The flattened places: first those a side starts on (place i is side i's), then the free ones.</summary>
        public readonly Vector2[] places;
        /// <summary>How many of the places hold a side.</summary>
        public readonly int starts;
        /// <summary>How many times an outcrop is laid round the centre. Always even, so the half turn, its twin through
        /// the centre, is there (the lore's facing seams).</summary>
        public readonly int ring;
        /// <summary>Outcrops scattered besides the home seams, and the rings of three or four laid first (Foundry sites).</summary>
        public readonly int scattered, bigRings;

        public MapLayout(string name, float size, Vector2[] places, int starts, int ring, int scattered, int bigRings)
        {
            if (ring < 2 || ring % 2 != 0) throw new ArgumentException($"map layout {name}: a ring of {ring} has no twin through the centre");
            if (size % 16f != 0f) throw new ArgumentException($"map layout {name}: {size} m is no multiple of 16");
            this.name = name; this.size = size; this.places = places; this.starts = starts;
            this.ring = ring; this.scattered = scattered; this.bigRings = bigRings;
        }

        /// <summary>1 v 1.</summary>
        public static readonly MapLayout Pair = new MapLayout("Pair", PairSize,
            new[] { new Vector2(0.22f * PairSize, 0.26f * PairSize), new Vector2(0.78f * PairSize, 0.74f * PairSize) },
            starts: 2, ring: 2, scattered: 26, bigRings: 2);

        /// <summary>Four sides on a square of 200 m: south-west, north-east, south-east, north-west. Allies are to be
        /// neighbours (0 and 2, 1 and 3), never across: then each side's twin ore is a foe's.</summary>
        public static readonly MapLayout Four = new MapLayout("Four", 320f,
            new[] { new Vector2(60f, 60f), new Vector2(260f, 260f), new Vector2(260f, 60f), new Vector2(60f, 260f) },
            starts: 4, ring: 4, scattered: 52, bigRings: 2);

        /// <summary>Three sides on a triangle, 107 m from the centre; the point across from each base is free ground with
        /// the twin of its home ore.</summary>
        public static readonly MapLayout Three = new MapLayout("Three", 320f, Triangle(320f, 107.0, 15.0),
            starts: 3, ring: 6, scattered: 30, bigRings: 1);

        public static readonly MapLayout[] All = { Pair, Three, Four };

        /// <summary>The layout of this name, else Pair.</summary>
        public static MapLayout Named(string name)
        {
            foreach (var l in All) if (l.name == name) return l;
            return Pair;
        }

        static Vector2[] Triangle(float size, double radius, double from)
        {
            var at = new Vector2[6];
            double m = size * 0.5;
            for (int i = 0; i < 6; i++)
            {
                double t = Math.PI / 180.0 * (from + (i < 3 ? 120 * i : 60 + 120 * (i - 3)));
                at[i] = new Vector2((float)(m + radius * Math.Cos(t)), (float)(m + radius * Math.Sin(t)));
            }
            return at;
        }

        /// <summary>A count (or a number of tries) set for the 256 m field, grown with this one's area; as it stands on that field.</summary>
        public int Count(int onPair)
        {
            float k = size / PairSize;
            return Mathf.RoundToInt(onPair * (k * k));
        }

        /// <summary>How far the nearest place is, a side on it or not.</summary>
        public float Nearest(Vector2 p)
        {
            float m = (p - places[0]).magnitude;
            for (int i = 1; i < places.Length; i++) m = Mathf.Min(m, (p - places[i]).magnitude);
            return m;
        }

        public Vector2 Centre => new Vector2(size * 0.5f, size * 0.5f);

        public Vector2 Twin(Vector2 p) => new Vector2(size, size) - p;

        /// <summary>p turned i steps of the ring round the centre. The half turn is Twin, exactly.</summary>
        public Vector2 Turn(Vector2 p, int i)
        {
            if (i == 0) return p;
            if (i * 2 == ring) return Twin(p);
            double a = Math.PI * 2.0 * i / ring, c = Math.Cos(a), s = Math.Sin(a), m = size * 0.5, x = p.x - m, y = p.y - m;
            return new Vector2((float)(m + x * c - y * s), (float)(m + x * s + y * c));
        }
    }
}
