// SFSeamChart.cs -- the seam chart on the Annalist's table: the valley from above, its facing seams, a node for each field.
// What the campaign has fought over is drawn as taken out of the ground (docs/campaign/campaign-design.md, section 6).
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace StarForge.UI
{
    [UxmlElement]
    public partial class SFSeamChart : VisualElement
    {
        // The fields up the valley, in the order they come (shares of the chart), and the seams' two lines either side of them.
        static readonly Vector2[] At = { new Vector2(0.10f, 0.80f), new Vector2(0.29f, 0.62f), new Vector2(0.49f, 0.60f), new Vector2(0.68f, 0.41f), new Vector2(0.88f, 0.26f) };
        static readonly Color Ground = new Color(0.66f, 0.83f, 1f, 0.13f), Teal = new Color(0.30f, 0.85f, 0.78f, 0.95f), Bare = new Color(0.62f, 0.60f, 0.56f, 0.45f),
                              Star = new Color(0.66f, 0.83f, 1f, 1f), Shut = new Color(0.45f, 0.50f, 0.56f, 0.7f);
        string[] ids = Array.Empty<string>();
        Func<string, bool> won, open;
        string pick;

        public SFSeamChart()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void Set(string[] fields, Func<string, bool> isWon, Func<string, bool> isOpen, string picked)
        {
            ids = fields; won = isWon; open = isOpen; pick = picked;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext mgc)
        {
            float w = contentRect.width, h = contentRect.height;
            if (w < 8f || h < 8f || won == null) return;
            var p = mgc.painter2D;
            int n = Mathf.Min(ids.Length, At.Length);
            Vector2 P(Vector2 v) => new Vector2(v.x * w, v.y * h);
            // The slopes on both sides of the valley, as a surveyor's lines.
            p.lineWidth = 1f;
            p.strokeColor = Ground;
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < 4; k++)
                {
                    float off = side * (0.30f + k * 0.085f);
                    p.BeginPath();
                    for (int i = 0; i <= 24; i++)
                    {
                        float x = i / 24f, y = Mathf.Lerp(0.86f, 0.20f, x) + off + 0.035f * Mathf.Sin(x * 9f + k * 1.3f + side) + 0.02f * Mathf.Sin(x * 21f + k);
                        var q = P(new Vector2(x, Mathf.Clamp01(y)));
                        if (i == 0) p.MoveTo(q); else p.LineTo(q);
                    }
                    p.Stroke();
                }
            // Each field's pair of facing seams: teal in the ground, bare where it has been fought over.
            for (int i = 0; i < n; i++)
            {
                Vector2 along = (At[Mathf.Min(i + 1, At.Length - 1)] - At[Mathf.Max(i - 1, 0)]).normalized, across = new Vector2(-along.y, along.x);
                p.strokeColor = won(ids[i]) ? Bare : Teal;
                p.lineWidth = won(ids[i]) ? 1.5f : 3f;
                for (int side = -1; side <= 1; side += 2)
                {
                    p.BeginPath();
                    for (int k = 0; k <= 5; k++)
                    {
                        float t = (k / 5f - 0.5f) * 0.13f;
                        var q = P(At[i] + along * t + across * side * (0.10f + 0.012f * ((k * 7 + i * 3) % 3)));
                        if (k == 0) p.MoveTo(q); else p.LineTo(q);
                    }
                    p.Stroke();
                }
            }
            // The way up the valley, and the fields on it.
            p.lineWidth = 1.5f;
            for (int i = 1; i < n; i++)
            {
                p.strokeColor = won(ids[i - 1]) ? Star : Shut;
                p.BeginPath();
                p.MoveTo(P(At[i - 1]));
                p.LineTo(P(At[i]));
                p.Stroke();
            }
            for (int i = 0; i < n; i++)
            {
                var c = P(At[i]);
                bool w0 = won(ids[i]), o = open(ids[i]);
                p.fillColor = w0 ? Star : new Color(0.03f, 0.05f, 0.08f, 1f);
                p.strokeColor = w0 || o ? Star : Shut;
                p.lineWidth = 2f;
                p.BeginPath(); p.Arc(c, 6f, 0f, 360f); p.ClosePath(); p.Fill(); p.Stroke();
                if (ids[i] != pick) continue;
                p.lineWidth = 1.5f;
                p.BeginPath(); p.Arc(c, 12f, 0f, 360f); p.ClosePath(); p.Stroke();
            }
        }
    }
}
