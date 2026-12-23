// CreatureCorpse.cs — a Biolab creature's death: no wreck of rigid parts, the animal's own
// death clip played out as the blow carries it: slid along by its own pace and the push of
// the shot, thrown by a burst, tumbling out of the air if it flew; it comes to lie along the
// slope it lands on, a while, then sinks into the ground. A burst beside it throws it again.
// Presentation only, like UnitWreck: the unit itself is gone from the simulation.
using System.Collections.Generic;
using UnityEngine;
using StarForge.World;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.View
{
    [NoAutoStaticsCleanup]
    public sealed class CreatureCorpse : MonoBehaviour
    {
        /// <summary>Corpses lying now; past the cap the oldest sinks early.</summary>
        public static readonly List<CreatureCorpse> Active = new List<CreatureCorpse>(32);
        const int Cap = 40;
        const float Gravity = 9.81f;

        Transform body;
        MapInfo map;
        float age, lieFor, sinkFor = 2f, sunk;
        // The point it stands on, its speed, and how far it has turned over about its middle.
        Vector3 at, vel;
        Quaternion standing, slope = Quaternion.identity;
        Vector3 rollAbout;
        float roll, rollSpeed, middle, heft;
        bool airborne, settled;

        /// <summary>For the checks: how far it lies from where it was, whether it is down, how it leans on its slope.</summary>
        public Vector3 At => at;
        public bool Down => !airborne;
        /// <summary>How far the drawn body's own point is from where it lies.</summary>
        public float BodyOff => body == null ? 0f : Vector3.Distance(body.position + Vector3.up * (sunk * 1.2f), at);
        public float SlopeError => Quaternion.Angle(slope, SlopeAt());

        /// <summary>Takes over <paramref name="body"/> (the creature's model) at its pose and plays
        /// <paramref name="death"/> on <paramref name="anim"/> (if it has one).</summary>
        public static void Create(Unit unit, Transform body, Animation anim, string death, Vector3 velocity)
        {
            if (body == null) return;
            var go = new GameObject("Corpse " + unit.def.displayName);
            go.transform.SetPositionAndRotation(body.position, body.rotation);
            var c = go.AddComponent<CreatureCorpse>();
            c.body = body;
            c.map = unit.World.Map;
            body.SetParent(go.transform, true);
            c.at = body.position;
            c.standing = body.rotation;
            c.middle = Mathf.Max(0.3f, unit.def.visualHeight - unit.def.altitude) * 0.45f;   // a flyer's height has its altitude in it
            // A Skitter is flung about, a Gorehorn staggers.
            c.heft = Mathf.Clamp(0.55f / Mathf.Max(0.3f, unit.def.radius), 0.25f, 1.2f);
            Vector3 k = new Vector3(unit.killDir.x, 0f, unit.killDir.y);
            float force = Mathf.Clamp01(unit.killForce);
            c.vel = Vector3.ClampMagnitude(new Vector3(velocity.x, 0f, velocity.z), 8f) * 0.8f + k * ((0.5f + 3f * force) * c.heft);
            c.airborne = c.at.y - c.Ground() > 0.3f;
            if (force >= 0.6f && !c.airborne) { c.vel.y = 3.2f * force * c.heft; c.airborne = c.vel.y > 1f; }
            if (c.airborne) c.Tumble(k.sqrMagnitude > 0.01f ? k : body.forward, 1.5f + 3f * force);
            c.lieFor = Random.Range(6f, 9f);
            if (anim != null && !string.IsNullOrEmpty(death) && anim.GetClip(death) != null)
            {
                var st = anim[death];
                st.wrapMode = WrapMode.ClampForever;
                st.speed = 1f;
                anim.CrossFade(death, 0.08f);
            }
            Active.Add(c);
            if (Active.Count > Cap) Active[0].lieFor = Mathf.Min(Active[0].lieFor, Active[0].age);
        }

        /// <summary>A burst nearby (UnitWreck.Blast): what lies within reach is thrown again.</summary>
        public static void Blast(Vector3 from, float radius, float strength)
        {
            foreach (var c in Active) if (c != null) c.Shove(from, radius, strength);
        }

        void Shove(Vector3 from, float radius, float strength)
        {
            // Too near its end to land and lie again: left alone (as UnitWreck).
            if (age + 3f > lieFor) return;
            var away = at - from; away.y = 0f;
            float share = 1f - away.magnitude / Mathf.Max(0.1f, radius);
            if (share <= 0f) return;
            away = away.sqrMagnitude > 1e-3f ? away.normalized : Vector3.forward;
            float push = strength * heft * share;
            if (push < 0.4f) return;
            vel += away * (push * 0.8f) + Vector3.up * (push * 0.6f);
            settled = false;
            if (vel.y > 1f && !airborne) { airborne = true; Tumble(away, push * 0.6f); }
        }

        void Tumble(Vector3 way, float speed)
        {
            // About its own long or short axis, the way it is going: never so far that it comes down on its back.
            rollAbout = Vector3.Cross(Vector3.up, way).normalized;
            rollSpeed = Mathf.Min(speed, 4f) * Mathf.Rad2Deg * 0.5f;
        }

        float Ground() => map.HeightAt(new Vector2(at.x, at.z));

        Quaternion SlopeAt() => Quaternion.FromToRotation(Vector3.up, map.NormalAt(new Vector2(at.x, at.z)));

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (dt <= 0f) return;
            age += dt;
            if (body == null) { Destroy(gameObject); return; }
            if (airborne)
            {
                vel.y -= Gravity * dt;
                at += vel * dt;
                roll = Mathf.Clamp(roll + rollSpeed * dt, -55f, 55f);
                float g = Ground();
                if (at.y <= g)
                {
                    at.y = g;
                    float hard = -vel.y;
                    airborne = false;
                    // A hard landing gives back a little; then it slides.
                    if (hard > 5f && !settled) { vel.y = hard * 0.18f; airborne = true; settled = true; rollSpeed *= -0.4f; }
                    else vel.y = 0f;
                    vel.x *= 0.6f; vel.z *= 0.6f;
                    if (hard > 2.5f && FXDirector.Current != null) FXDirector.Current.Landed(at, Mathf.Min(hard, 9f), Mathf.Clamp(middle, 0.3f, 1.5f));
                }
            }
            else
            {
                // Sliding to a stop on its belly.
                vel.y = 0f;
                at += vel * dt;
                vel *= Mathf.Exp(-4.5f * dt);
                at.y = Ground();
                roll = Mathf.MoveTowards(roll, 0f, 220f * dt);
                slope = Quaternion.RotateTowards(slope, SlopeAt(), 90f * dt);
            }
            if (age > lieFor && !airborne)
            {
                sunk += dt / sinkFor;
                if (sunk >= 1f) { Destroy(gameObject); return; }
            }
            var over = Quaternion.AngleAxis(roll, rollAbout);
            var turn = slope * over;
            var mid = Vector3.up * middle;
            body.SetPositionAndRotation(at + mid - over * mid + Vector3.down * (sunk * 1.2f), turn * standing);
        }

        void OnDestroy() => Active.Remove(this);
    }
}
