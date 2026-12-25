// FXDirector.Damage.cs -- a part shot off a machine (backlog 15; View/LooseParts, thrown by UnitView): sparks, one
// piece about the part's size and a few splinters, on the heavy debris system. No smoke and no flame: those mean a
// thing is burning.
using UnityEngine;

namespace StarForge.View
{
    public sealed partial class FXDirector
    {
        /// <summary>Parts thrown so far (trials read differences).</summary>
        public int PartsTornOff;

        public void PartTornOff(Vector3 at, Vector3 outward, Vector3 velocity, float size)
        {
            PartsTornOff++;
            for (int i = 0; i < 6; i++)
                Emit(sparks, at, outward * Random.Range(2f, 5f) + Random.insideUnitSphere * 3f + Vector3.up * 2f, 0.14f,
                     Random.Range(0.2f, 0.45f), new Color(1f, Random.Range(0.6f, 0.8f), 0.3f));
            var scrap = heavyDebris != null ? heavyDebris : debris;
            if (scrap == null) return;
            for (int i = 0; i < 5; i++)
            {
                float g = Random.Range(0.45f, 0.75f);
                scrap.Emit(new ParticleSystem.EmitParams
                {
                    position = at,
                    velocity = velocity * 0.6f + outward * Random.Range(1.5f, 3.5f) + Random.insideUnitSphere * (i == 0 ? 0.6f : 2f) + Vector3.up * Random.Range(2.5f, 5f),
                    startSize = i == 0 ? Mathf.Clamp(size * 0.45f, 0.15f, 0.40f) : Random.Range(0.05f, 0.11f),
                    startLifetime = i == 0 ? 6f : Random.Range(2.5f, 4f),
                    startColor = new Color(g, g * 0.98f, g * 0.95f),
                    rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f)),
                    applyShapeToPosition = false
                }, 1);
            }
        }
    }
}
