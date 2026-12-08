// FXDirector.Tactical.cs — two readability aids, presentation only (audit proposal 7).
// The tactical view (a held key, PlayerController): the world muted by the fog pass (_SF_Tactical)
// and every unit and structure the player sees now drawn over it in its side's flat colour by
// TacticalFeature, tagged here through rendering-layer bits 24-31 (TacticalLayer). The fog rule is
// the health bars': own, spectating or visibleToPlayer; an enemy structure only seen before shows
// in its side's remembered colour; nothing else unseen is tagged (the pass draws over the fog, so
// what is not tagged is what stays hidden). Deserters, the wounded, celebrants and the twin house
// keep colours of their own. Far-zoom markers: past MarkerFrom metres of camera distance a small
// side-coloured badge per unit by class (Resources/TacticalMarkers.png, Tools/pack_markers.py),
// drawn like the health bars under the same fog rule; PlayerPrefs sf_markers 0 turns them off.
using System.Collections.Generic;
using UnityEngine;
using StarForge.Game;
using StarForge.Sim;
using StarForge.World;

namespace StarForge.View
{
    public sealed partial class FXDirector
    {
        /// <summary>Held this frame (PlayerController writes it every frame from the key).</summary>
        public static bool TacticalHeld;
        /// <summary>Trials: the view forced to this strength (0..1), or -1 to follow the key. Reset at play entry.</summary>
        public static float TacticalForce = -1f;
        /// <summary>Trials: markers drawn at any distance (1), never (0), or by the setting and the zoom (-1).</summary>
        public static int MarkersForce = -1;
        /// <summary>Trials: this unit's marker is left out (to render the picture without it).</summary>
        public static Unit MarkerSkip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetTacticalStatics()
        {
            TacticalHeld = false; TacticalForce = -1f; MarkersForce = -1; MarkerSkip = null; markersCached = -1;
            TacticalLayer.Strength = 0f;
        }

        public const string MarkersPref = "sf_markers";
        /// <summary>The setting, read once (a native call, registry-backed on Windows) until <see cref="MarkersChanged"/>.
        /// `-sfnomarkers` turns them off for a run (the fps A/B; benchmark overviews carry them since 2026-12-08).</summary>
        public static bool MarkersOn
        {
            get
            {
                if (markersCached < 0)
                    markersCached = PlayerPrefs.GetInt(MarkersPref, 1) != 0
                                    && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-sfnomarkers") < 0 ? 1 : 0;
                return markersCached == 1;
            }
        }
        static int markersCached = -1;
        /// <summary>Call after writing <see cref="MarkersPref"/> (the Settings row, when it comes).</summary>
        public static void MarkersChanged() => markersCached = -1;
        /// <summary>Camera distance where markers begin to show, and where they are fully up.</summary>
        public const float MarkerFrom = 100f, MarkerFull = 118f;

        /// <summary>One flat colour a side (linear, under bloom's threshold once shaded): blue, red, then
        /// the green and yellow sides to come. Parametric: a fifth side reads the house's stone.</summary>
        public static readonly Color[] TacticalSides =
        {
            new Color(0.06f, 0.36f, 0.90f), new Color(0.90f, 0.08f, 0.04f),
            new Color(0.10f, 0.72f, 0.10f), new Color(0.90f, 0.68f, 0.04f),
        };
        /// <summary>A wing's colour (World/Wings index: Blue 0, Red 1, Green 2, Yellow 3).</summary>
        public static Color TacticalSide(int wing) => wing >= 0 && wing < TacticalSides.Length ? TacticalSides[wing] : TacHouse;
        /// <summary>The colour of the wing a team wears this match.</summary>
        public static Color TacticalSideOf(int team) => TacticalSide(Wings.Of(team));

        static readonly Color TacDeserter = new Color(0.80f, 0.70f, 0.38f);
        static readonly Color TacCelebrant = new Color(0.78f, 0.66f, 0.90f);
        static readonly Color TacHouse = new Color(0.80f, 0.80f, 0.74f);

        // Codes in _SF_TacColors: 1-4 a side seen, 5-8 remembered, 9-12 wounded, 13 deserter, 14 celebrant, 15 house.
        const int CodeSide = 1, CodeMemory = 5, CodeWounded = 9, CodeDeserter = 13, CodeCelebrant = 14, CodeHouse = 15;

        public static Color TacticalCodeColor(int code)
        {
            if (code >= CodeSide && code < CodeMemory) return TacticalSide(code - CodeSide);
            if (code >= CodeMemory && code < CodeWounded)
            {
                var c = TacticalSide(code - CodeMemory);
                float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                return Color.Lerp(c, new Color(l, l, l), 0.4f) * 0.55f;
            }
            if (code >= CodeWounded && code < CodeDeserter) return Color.Lerp(TacticalSide(code - CodeWounded), new Color(0.9f, 0.9f, 0.9f), 0.55f);
            if (code == CodeDeserter) return TacDeserter;
            if (code == CodeCelebrant) return TacCelebrant;
            if (code == CodeHouse) return TacHouse;
            return Color.clear;
        }

        static readonly int TacColorsId = Shader.PropertyToID("_SF_TacColors"), TacticalId = Shader.PropertyToID("_SF_Tactical");
        readonly Vector4[] tacColors = new Vector4[16];
        float tacStrength;
        readonly Dictionary<Object, List<Renderer>> tacRends = new Dictionary<Object, List<Renderer>>(512);
        HashSet<Renderer> tacTagged = new HashSet<Renderer>(), tacNow = new HashSet<Renderer>();
        readonly List<Object> tacGone = new List<Object>(64);
        int tacCursor;

        /// <summary>The tactical view's strength now, 0..1.</summary>
        public float TacticalStrength => tacStrength;

        void TacticalTick()
        {
            float want = TacticalForce >= 0f ? Mathf.Clamp01(TacticalForce) : (TacticalHeld ? 1f : 0f);
            // Eased on real time so it works paused; a trial's force is at once.
            tacStrength = TacticalForce >= 0f ? want : Mathf.MoveTowards(tacStrength, want, Time.unscaledDeltaTime / 0.12f);
            if (tacStrength <= 0f)
            {
                // Released: lists kept (refreshed round-robin while held), or every press rebuilt them all.
                if (TacticalLayer.Strength > 0f || tacTagged.Count > 0) EndTactical(true);
                return;
            }
            TacticalLayer.Strength = tacStrength;
            Shader.SetGlobalFloat(TacticalId, tacStrength);
            for (int i = 0; i < 16; i++) tacColors[i] = TacticalCodeColor(i);
            Shader.SetGlobalVectorArray(TacColorsId, tacColors);
            TagForTactical();
        }

        /// <summary>Every tag taken off and the pass stopped: on release, a match's end, the director going.</summary>
        void EndTactical(bool keepLists = false)
        {
            foreach (var r in tacTagged)
                if (r != null) r.renderingLayerMask = TacticalLayer.Without(r.renderingLayerMask);
            tacTagged.Clear();
            tacNow.Clear();
            if (!keepLists) tacRends.Clear();
            tacStrength = 0f;
            TacticalLayer.Strength = 0f;
            Shader.SetGlobalFloat(TacticalId, 0f);
        }

        int TacticalCode(Unit u, int me)
        {
            // By wing, never by team (Green against Yellow draws green and yellow).
            int side = Mathf.Max(0, Wings.Of(u.team));
            bool seen = u.team == me || MatchSettings.spectate || u.visibleToPlayer;
            if (!seen) return u.def.building && u.everSeenByPlayer ? CodeMemory + side : 0;
            if (u.deserted) return CodeDeserter;
            if (u.wounded) return CodeWounded + side;
            return CodeSide + side;
        }

        void TagForTactical()
        {
            int me = player != null ? player.team : 0;
            // Renderer lists are taken once and refreshed a few a frame (a cape or a rebuilt model
            // joins within a second or so; a wreck handed off leaves at its unit's next refresh).
            int n = world.units.Count, refreshBudget = 24;
            tacNow.Clear();
            for (int k = 0; k < n; k++)
            {
                var u = world.units[k];
                if (u == null || u.dying || u.def.neutral) continue;
                int code = TacticalCode(u, me);
                if (code == 0) continue;
                bool due = (k + tacCursor) % n < refreshBudget;
                TagAll(RendsOf(u, u.gameObject, due), code);
            }
            tacCursor = (tacCursor + refreshBudget) % Mathf.Max(1, n);

            for (int i = 0; i < celebrantViews.Count; i++) TagFigure(celebrantViews[i], me);
            for (int i = 0; i < sisterViews.Count; i++) TagFigure(sisterViews[i], me);

            var house = world.Sanct;
            if (house != null && house.piece != null && house.piece.activeInHierarchy
                && (MatchSettings.spectate || world.Explored(me, house.centre)))
                TagAll(RendsOf(house.piece, house.piece, false), CodeHouse);

            // What was tagged last frame and not now goes back as it was.
            foreach (var r in tacTagged)
                if (r != null && !tacNow.Contains(r)) r.renderingLayerMask = TacticalLayer.Without(r.renderingLayerMask);
            (tacTagged, tacNow) = (tacNow, tacTagged);

            // Entries of units gone: dropped now and then.
            if (tacCursor < refreshBudget)
            {
                tacGone.Clear();
                foreach (var key in tacRends.Keys)
                    if (key == null || (key is Unit gu && (gu.dying || !Unit.Live(gu)))) tacGone.Add(key);
                foreach (var key in tacGone) tacRends.Remove(key);
            }
        }

        void TagFigure(CelebrantView v, int me)
        {
            if (v.go == null || !v.go.activeInHierarchy) return;
            var p = v.go.transform.position;
            if (!MatchSettings.spectate && !world.Visible(me, new Vector2(p.x, p.z))) return;
            TagAll(RendsOf(v.go, v.go, false), CodeCelebrant);
        }

        List<Renderer> RendsOf(Object key, GameObject root, bool refresh)
        {
            if (!tacRends.TryGetValue(key, out var list))
            {
                list = new List<Renderer>(8);
                tacRends[key] = list;
                refresh = true;
            }
            if (refresh)
            {
                list.Clear();
                if (root != null) root.GetComponentsInChildren(false, list);
            }
            return list;
        }

        void TagAll(List<Renderer> list, int code)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var r = list[i];
                if (r == null || r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                uint want = TacticalLayer.With(r.renderingLayerMask, code);
                if (r.renderingLayerMask != want) r.renderingLayerMask = want;
                tacNow.Add(r);
            }
        }

        /// <summary>The layer an overlay batch draws on: tagged while the view is up, so TacticalFeature
        /// draws it again over the muted picture.</summary>
        uint OverlayLayer => tacStrength > 0f ? TacticalLayer.With(1u, 0) : 1u;

        // ------------------------------------------------------------ far-zoom markers
        readonly Batch classMarks = new Batch();
        Material markerMaterial;

        /// <summary>Atlas cells, one per class (Tools/pack_markers.py's order).</summary>
        public enum MarkerClass { Infantry, Vehicle, Aircraft, Creature, Worker, Mech, Structure }
        const int MarkerCells = 8;

        public static MarkerClass ClassOf(UnitDef d)
        {
            if (d.building) return MarkerClass.Structure;
            if (d.type == UnitType.Mech) return MarkerClass.Mech;
            if (d.harvester) return MarkerClass.Worker;
            if (d.organic) return MarkerClass.Creature;
            if (d.flying) return MarkerClass.Aircraft;
            if (d.bodyRadius > 0f) return MarkerClass.Infantry;
            return MarkerClass.Vehicle;
        }

        /// <summary>How far up the markers are at this camera distance, 0..1.</summary>
        public static float MarkerLevel(float distance)
        {
            if (MarkersForce == 0) return 0f;
            if (MarkersForce == 1) return 1f;
            if (!MarkersOn) return 0f;
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(MarkerFrom, MarkerFull, distance));
        }

        /// <summary>Where a unit's marker sits: over its middle, an aircraft where it flies.</summary>
        public static Vector3 MarkerPoint(Unit u) =>
            u.def.flying ? GameWorld.AirPoint(u) : u.Ground + Vector3.up * (u.def.visualHeight * 0.55f);

        bool MarkerReady()
        {
            if (markerMaterial != null) return true;
            if (barMaterial == null) return false;
            var atlas = Resources.Load<Texture2D>("TacticalMarkers");
            if (atlas == null) return false;
            markerMaterial = new Material(barMaterial) { name = "SF_Markers (runtime)" };
            markerMaterial.SetTexture("_MarkerTex", atlas);
            return true;
        }

        void AddMarker(Unit u, int code, Vector3 at, Camera camera, float level)
        {
            Color c = TacticalCodeColor(code);
            c.a = level;
            var cls = ClassOf(u.def);
            float tan = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            // About 22 px on the Neo's 1139 rows whatever the distance (structures 30, the Mech 26).
            float px = cls == MarkerClass.Structure ? 30f : cls == MarkerClass.Mech ? 26f : 22f;
            float size = Vector3.Distance(camera.transform.position, at) * tan * 2f * px / 1139f;
            var rect = new Vector4((int)cls / (float)MarkerCells, 0f, 1f / MarkerCells, 1f);
            classMarks.Add(Matrix4x4.TRS(at, Quaternion.identity, new Vector3(size, size, 1f)), c, new Vector4(3f, 0f, 0f, 0f), rect);
        }

        void DrawMarkers(int me)
        {
            if (rig == null || rig.cam == null) return;
            float level = MarkerLevel(rig.distance);
            if (level <= 0f || !MarkerReady()) return;
            foreach (var u in world.units)
            {
                if (u == null || u.dying || u.def.neutral || ReferenceEquals(u, MarkerSkip)) continue;
                int code = TacticalCode(u, me);
                if (code == 0) continue;
                AddMarker(u, code, MarkerPoint(u), rig.cam, level);
            }
            classMarks.Draw(quad, markerMaterial, OverlayLayer);
        }

        /// <summary>Trials: one unit's marker queued now at <paramref name="at"/>, full strength, for a
        /// camera render later this frame (ReadabilityTrials' markers mode). False if it has none.</summary>
        public bool DrawMarkerNow(Unit u, Vector3 at, Camera camera)
        {
            int me = player != null ? player.team : 0;
            int code = TacticalCode(u, me);
            if (code == 0 || camera == null || !MarkerReady()) return false;
            AddMarker(u, code, at, camera, 1f);
            classMarks.Draw(quad, markerMaterial, OverlayLayer);
            return true;
        }

        void DropMarkerMaterial()
        {
            if (markerMaterial != null) { Destroy(markerMaterial); markerMaterial = null; }
        }
    }
}
