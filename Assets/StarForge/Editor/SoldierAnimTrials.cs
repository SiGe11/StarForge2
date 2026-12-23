// SoldierAnimTrials.cs -- the rigged soldier's layered steps and his falls, in numbers and close pictures.
//
// The play ones want a fixed place: TacticalTrials.UseSeed1000 before play, ClearSeed after.
//
//   SoldierAnimTrials.Bench                edit mode, seconds: feet and rifle on the bare rig
//   SoldierAnimTrials.Falls / FallsReport  play, ~1 min: eight deaths, the old look's and today's (Temp/falls_*.png)
//   SoldierAnimTrials.Steps / StepsReport  play, ~1 min: men who walk past a target (Temp/steps_*.png)
//   SoldierAnimTrials.Rough / RoughReport  play, ~40 s: shoved half way down and once still, at 8x, forty at one burst
//   SoldierAnimTrials.Creatures / CreaturesReport  play, ~40 s: the Biolab's four (Temp/creatures_*.png)
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using StarForge.Sim;
using StarForge.View;
using StarForge.World;

namespace StarForge.EditorTools
{
    public static class SoldierAnimTrials
    {
        /// <summary>The bare rig walked on the spot in eight ways at the clips' own pace: how fast a planted foot
        /// slides on the ground (the old look's one way ahead beside it), and how far off the rifle points over the
        /// walk with the target at 0, 30 and 60 degrees aside. Targets: no way over
        /// 1.25 m/s (the walk ahead itself, KayKit's, reads 0.90; the old look up to 4.2), none worse than the old, the rifle within 5 degrees on average, 10 at worst.</summary>
        public static string Bench()
        {
            var prefab = Resources.Load<GameObject>("SoldierRig_T0");
            if (prefab == null) return "no SoldierRig_T0";
            var go = Object.Instantiate(prefab);
            go.hideFlags = HideFlags.DontSave;
            var sb = new StringBuilder();
            try
            {
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var data = go.GetComponent<SoldierBones>();
                var anim = go.GetComponentInChildren<Animator>();
                if (data == null || anim.layerCount < 3) return $"bones listed {data != null}, layers {anim.layerCount}: run SoldierRigBuilder.ReimportAndBuild";
                AnimatorUtility.DeoptimizeTransformHierarchy(anim.gameObject);
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var feet = new[] { SoldierRigView.Find(go.transform, "foot.l"), SoldierRigView.Find(go.transform, "foot.r") };
                var gun = SoldierRigView.Find(go.transform, "Gun");
                var gunRest = data.restRot[SoldierBones.Gun];
                int worse = 0;
                float worstSlide = 0f, worstAim = 0f, worstMean = 0f;
                foreach (var (state, pace) in new[] { ("Walk", 2.5f), ("CrouchWalk", 2.3f) })
                {
                    sb.Append($"{state}, planted foot's slide m/s (old look):");
                    for (int w = 0; w < 8; w++)
                    {
                        float a = w * 45f * Mathf.Deg2Rad;
                        var way = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                        float now = Slide(anim, feet, state, way, way * pace * SoldierRigView.Stride(way), out float real) / SoldierRigView.Stride(way), old = Slide(anim, feet, state, Vector2.up, way * pace, out _);
                        worstSlide = Mathf.Max(worstSlide, now);
                        if (now > old + 0.02f) worse++;
                        sb.Append($" {w * 45}deg {now:0.00} ({old:0.00}) planted at {real:0.00}");
                    }
                    sb.Append($"\n{state}, rifle off its line mean/worst deg:");
                    foreach (float yaw in new[] { -60f, -30f, 0f, 30f, 60f })
                        foreach (var way in new[] { Vector2.up, Vector2.right, Vector2.down })
                        {
                            Start(anim, state, way);
                            anim.SetLayerWeight(SoldierRigView.AimLayer, 1f);
                            anim.SetFloat(SoldierRigView.AimYaw, yaw);
                            float sum = 0f, most = 0f;
                            for (int i = 0; i < 40; i++)
                            {
                                anim.Update(1f / 40f);
                                var line = gun.rotation * Quaternion.Inverse(gunRest) * Vector3.forward;
                                float off = Vector3.Angle(line, Quaternion.Euler(0f, yaw, 0f) * Vector3.forward);
                                sum += off; most = Mathf.Max(most, off);
                            }
                            worstAim = Mathf.Max(worstAim, most); worstMean = Mathf.Max(worstMean, sum / 40f);
                            sb.Append($" {yaw:0}/{(way.x > 0f ? "side" : way.y > 0f ? "ahead" : "back")} {sum / 40f:0.0}/{most:0.0}");
                        }
                    anim.SetLayerWeight(SoldierRigView.AimLayer, 0f);
                    sb.Append('\n');
                }
                sb.Insert(0, $"{(worstSlide < 1.25f && worse == 0 && worstMean < 5f && worstAim < 10f ? "PASS" : "FAIL")}: worst slide {worstSlide:0.00} m/s (under 1.25), {worse} ways worse than the old look, rifle {worstMean:0.0} deg mean, {worstAim:0.0} worst (under 5, 10)\n");
            }
            finally { Object.DestroyImmediate(go); }
            return sb.ToString();
        }

        static void Start(Animator anim, string state, Vector2 way)
        {
            anim.speed = 1f;
            anim.SetFloat(SoldierRigView.MoveX, way.x);
            anim.SetFloat(SoldierRigView.MoveZ, way.y);
            anim.Play(state, 0, 0f);
            anim.Update(0f);
        }

        static float Slide(Animator anim, Transform[] feet, string state, Vector2 way, Vector2 ground, out float real)
        {
            Start(anim, state, way);
            const int N = 120;
            const float dt = 1f / 60f;
            var at = new Vector3[2, N];
            for (int i = 0; i < N; i++)
            {
                anim.Update(dt);
                for (int f = 0; f < 2; f++) at[f, i] = feet[f].position;
            }
            float sum = 0f; int planted = 0; real = 0f;
            for (int f = 0; f < 2; f++)
            {
                float low = float.MaxValue;
                for (int i = 0; i < N; i++) low = Mathf.Min(low, at[f, i].y);
                for (int i = 1; i < N; i++)
                {
                    if (at[f, i].y > low + 0.025f || at[f, i - 1].y > low + 0.025f) continue;
                    var v = (at[f, i] - at[f, i - 1]) / dt;
                    sum += (new Vector2(v.x, v.z) + ground).magnitude;
                    real -= Vector2.Dot(new Vector2(v.x, v.z), ground.normalized);
                    planted++;
                }
            }
            real /= Mathf.Max(1, planted);
            return planted == 0 ? 99f : sum / planted;
        }

        public static string Falls() => Stage<SoldierFallsTrial>("Falls");
        public static string FallsReport() => Report<SoldierFallsTrial>();
        public static string Steps() => Stage<SoldierStepsTrial>("Steps");
        public static string StepsReport() => Report<SoldierStepsTrial>();
        public static string Rough() => Stage<SoldierRoughTrial>("Rough");
        public static string RoughReport() => Report<SoldierRoughTrial>();
        public static string Creatures() => Stage<CreatureFallsTrial>("Creatures");
        public static string CreaturesReport() => Report<CreatureFallsTrial>();

        static string Stage<T>(string name) where T : MonoBehaviour
        {
            if (!EditorApplication.isPlaying) return "not playing";
            foreach (var old in Object.FindObjectsByType<T>()) Object.Destroy(old.gameObject);
            new GameObject("SoldierAnim " + name).AddComponent<T>();
            return $"staging; call SoldierAnimTrials.{name}Report";
        }

        static string Report<T>() where T : BugTrial
        {
            var t = Object.FindAnyObjectByType<T>();
            return t == null ? "no trial running" : t.report;
        }
    }

    /// <summary>Its own small camera, close to a man, into one sheet of pictures: a row a case, a column a moment.
    /// The clock steps evenly meanwhile, or the pictures' own cost would show in the motion.</summary>
    public abstract class CloseLookTrial : TacticalTrial
    {
        const int W = 360, H = 300;
        Camera cam;
        RenderTexture rt;
        Texture2D sheet;
        int rows;
        protected Vector2 stage, along;

        protected void OpenSheet(int columns, int rowCount)
        {
            if (cam == null)
            {
                var go = new GameObject("CloseLook");
                go.transform.SetParent(transform, false);
                cam = go.AddComponent<Camera>();
                cam.CopyFrom(Camera.main);
                cam.enabled = false;
                cam.fieldOfView = 40f;
                cam.nearClipPlane = 0.05f;
                go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
                rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
                cam.targetTexture = rt;
            }
            rows = rowCount;
            if (sheet != null) Destroy(sheet);
            sheet = new Texture2D(columns * W, rows * H, TextureFormat.RGB24, false);
        }

        protected void Shoot(int column, int row, Vector3 at, Vector3 from)
        {
            cam.transform.position = at + from;
            float g = map.HeightAt(new Vector2(cam.transform.position.x, cam.transform.position.z)) + 0.3f;
            if (cam.transform.position.y < g) cam.transform.position = new Vector3(cam.transform.position.x, g, cam.transform.position.z);
            cam.transform.LookAt(at);
            cam.Render();
            var was = RenderTexture.active;
            RenderTexture.active = rt;
            sheet.ReadPixels(new Rect(0, 0, W, H), column * W, (rows - 1 - row) * H);
            RenderTexture.active = was;
        }

        protected void SaveSheet(string name)
        {
            sheet.Apply();
            File.WriteAllBytes($"Temp/{name}.png", sheet.EncodeToPNG());
        }

        /// <summary>A match, the AI silent, 1x on an even clock, and flat open ground with the game's camera over it.</summary>
        protected IEnumerator Open(float length)
        {
            yield return TacticalMatch();
            if (!Ready) { if (report == "staging") report = "no match running"; yield break; }
            HoldStatics();
            Time.timeScale = 1f;
            Time.captureDeltaTime = 1f / 40f;
            if (!FindRange(new System.Random(11), length, out stage, out along)) { report = "no range found"; yield break; }
            var rig = FindAnyObjectByType<RTSCamera>();
            rig.scripted = true;
            rig.JumpTo(stage + along * length * 0.5f);
            rig.ZoomTo(30f);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) yield return null;
        }

        /// <summary>One of ours who lives: a side with nobody left has lost, and defeat greys the picture.</summary>
        protected void Survivor()
        {
            var u = Soldier(0, stage - along * 4f);
            u.noMind = true; u.cooldown = 1e6f;
        }

        protected IEnumerator For(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        protected override void OnDestroy()
        {
            Time.captureDeltaTime = 0f;
            SoldierRigView.OldLook = false;
            var rig = FindAnyObjectByType<RTSCamera>();
            if (rig != null) rig.scripted = false;
            if (rt != null) rt.Release();
            base.OnDestroy();
        }
    }

    /// <summary>Nine ways to die, first in the old look, then in today's, then today's for the other five kinds. Per man: how he went, when he went limp,
    /// when he was down, how high his chest ends, how far a knee or elbow ever bent the wrong way, the widest gap at a
    /// joint, the fastest his chest ever went, and whether he came to rest. Targets: all down (his chest no higher
    /// than on its corner with an arm under it) within 1.6 s, 2.5 for the two that are thrown; the trunk leaning 35 degrees
    /// or more (a Scorcher may end slumped against his tanks: 15), his chest under 0.3 m/s after 4 s; wrong way over 25 degrees for less than
    /// 0.15 s (the blow of landing) and under 15 at rest, gaps under 8 cm, chest over the ground, nobody faster than 9 m/s, all at rest
    /// by 7.7 s.</summary>
    public sealed class SoldierFallsTrial : CloseLookTrial
    {
        static readonly string[] Cases = { "rifle, front", "rifle, front 2", "rifle, behind", "rifle, side", "Mauler, front", "shell beside", "crouched", "prone", "running" };
        static readonly UnitType[] Kinds = { UnitType.Marksman, UnitType.Thumper, UnitType.Scorcher, UnitType.Rocketeer, UnitType.Gunner };
        static float Lies(UnitWreck w) => w.Man != null ? w.Man.LiesUnder : 0.6f;
        static UnitType Kind(int round) => round < 3 ? UnitType.Trooper : Kinds[round - 3];
        static readonly float[] Moments = { 0.1f, 0.25f, 0.4f, 0.6f, 1.0f, 3.5f };

        IEnumerator Start()
        {
            yield return Open(34f);
            if (!Ready || report != "staging") yield break;
            var sb = new StringBuilder();
            int bad = 0;
            // Today's falls are drawn by chance: three rounds of Troopers, then one of every other kind.
            for (int round = 0; round < 3 + Kinds.Length; round++)
            {
                bool old = round == 0;
                report = $"running: {(old ? "old look" : $"today's, round {round} of {2 + Kinds.Length}")}";
                SoldierRigView.OldLook = old;
                var side = new Vector2(-along.y, along.x);
                var men = new List<Unit>();
                Survivor();
                for (int i = 0; i < Cases.Length; i++)
                {
                    var u = Put(Kind(round), 0, stage + along * (2f + i * 3.4f) + side * (i % 2 == 0 ? -3f : 3f));
                    world.CmdHold(new List<Unit> { u });
                    u.hp = 1e6f;
                    u.noMind = true;
                    u.cooldown = 1e6f;
                    u.yaw = Mathf.Atan2(side.x, side.y);   // they fall across the line, not on each other
                    if (i == 6) u.posture = Posture.Crouch;
                    if (i == 7) u.posture = Posture.Prone;
                    men.Add(u);
                }
                yield return For(1.2f);
                world.CmdMove(new List<Unit> { men[8] }, men[8].pos + side * 14f, false, true);
                yield return For(0.9f);
                int before = UnitWreck.Active.Count;
                var mauler = Put(UnitType.Mauler, 1, men[4].pos + side * 14f);
                mauler.noMind = true; mauler.cooldown = 1e6f;
                var from = new Vector3[Cases.Length];
                for (int i = 0; i < Cases.Length; i++)
                {
                    var u = men[i];
                    var f = new Vector2(u.transform.forward.x, u.transform.forward.z);
                    var r = new Vector2(f.y, -f.x);
                    // The camera stands off his right shoulder.
                    from[i] = new Vector3(r.x, 0f, r.y) * 3.4f + new Vector3(f.x, 0f, f.y) * 1.2f + Vector3.up * 1.5f;
                    u.hp = 1f;
                    var shooter = Put(UnitType.Trooper, 1, u.pos + (i == 2 ? -f : i == 3 ? r : f) * 12f);
                    shooter.noMind = true; shooter.cooldown = 1e6f;
                    if (i == 5) world.Damage(u, 1e7f, u.pos + f * 1.2f, null, true);
                    else world.Damage(u, 1e7f, shooter.pos, i == 4 ? mauler : shooter);
                }
                yield return null;
                var wrecks = new List<UnitWreck>();
                for (int i = before; i < UnitWreck.Active.Count; i++)
                    if (UnitWreck.Active[i] != null && UnitWreck.Active[i].type == UnitType.Trooper) wrecks.Add(UnitWreck.Active[i]);
                if (wrecks.Count != Cases.Length) sb.AppendLine($"  {wrecks.Count} wrecks of {Cases.Length}{(old ? " (the old look keeps a prone man apart)" : "")}");
                int n = wrecks.Count;
                var limpAt = new float[n]; var downAt = new float[n]; var wrong = new float[n]; var gap = new float[n]; var fast = new float[n]; var restAt = new float[n];
                var which = new string[n]; var gapAt = new float[n]; var late = new float[n]; var longWrong = new float[n]; var last = new Vector3[n]; var begun = new Vector3[n];
                for (int i = 0; i < n; i++) { limpAt[i] = downAt[i] = restAt[i] = -1f; last[i] = begun[i] = wrecks[i].Centre; }
                OpenSheet(Moments.Length, Mathf.Max(1, n));
                int next = 0;
                for (float t = 0f; t < 7.7f; )   // frozen 7 s after going limp at the latest
                {
                    yield return new WaitForEndOfFrame();
                    float dt = Time.deltaTime;
                    t += dt;
                    for (int i = 0; i < n; i++)
                    {
                        var w = wrecks[i];
                        if (w == null) continue;
                        var c = w.Centre;
                        if (t > dt * 1.5f && t < 6.9f) fast[i] = Mathf.Max(fast[i], (c - last[i]).magnitude / dt);
                        if (t > 4f && t < 6.9f) late[i] = Mathf.Max(late[i], (c - last[i]).magnitude / dt);
                        if (t < 6.9f) last[i] = c;   // after that he may be sinking
                        if (downAt[i] < 0f && c.y - map.HeightAt(new Vector2(c.x, c.z)) < Lies(w)) downAt[i] = t;
                        if (restAt[i] < 0f && w.Frozen) restAt[i] = t;
                        if (w.Man == null || !w.Man.Limp) continue;
                        if (limpAt[i] < 0f) limpAt[i] = t;
                        w.Man.Strain(out float ww, out float gg, out string at);
                        if (ww > 25f) longWrong[i] += dt;
                        if (ww > wrong[i]) { wrong[i] = ww; which[i] = $" ({at} at {t:0.00} s)"; } if (gg > gap[i]) { gap[i] = gg; gapAt[i] = t; }
                    }
                    if (next < Moments.Length && t >= Moments[next])
                    {
                        for (int i = 0; i < n; i++)
                            if (wrecks[i] != null) Shoot(next, i, wrecks[i].Centre * 0.6f + begun[i] * 0.4f, from[Mathf.Min(i, from.Length - 1)]);
                        next++;
                    }
                }
                if (old) SaveSheet("falls_old");
                else if (round != 2) SaveSheet(round == 1 ? "falls_new" : $"falls_{Kind(round)}");
                sb.AppendLine(old ? "the old look:" : $"today's, round {round}, {Kind(round)}:");
                for (int i = 0; i < n; i++)
                {
                    var w = wrecks[i];
                    if (w == null) { sb.AppendLine($"  {i}: gone early"); bad++; continue; }
                    float high = last[i].y - map.HeightAt(new Vector2(last[i].x, last[i].z));
                    float end = 0f;
                    if (w.Man != null && w.Man.Limp) w.Man.Strain(out end, out _);
                    float tilt = w.Man != null ? w.Man.Tilt : 90f;
                    bool ok = old || w.Man != null && downAt[i] >= 0f && downAt[i] < (i == 4 || i == 5 ? 2.5f : 1.6f) && longWrong[i] < 0.15f && end < 15f && gap[i] < 0.08f && high > 0.02f && high < Lies(w) && tilt > (Kind(round) == UnitType.Scorcher ? 15f : 35f) && late[i] < 0.3f && fast[i] < 9f && restAt[i] >= 0f;
                    if (!ok) bad++;
                    sb.AppendLine($"  {(old ? "" : ok ? "ok   " : "BAD  ")}{(n == Cases.Length ? Cases[i] : i.ToString())}: {(w.Man != null ? w.Man.How : "rigid parts")}, limp {limpAt[i]:0.00} s, down {downAt[i]:0.00} s, chest ends {high:0.00} m up (may {Lies(w):0.00}), leaning {tilt:0} deg, moved {Vector3.Distance(begun[i], last[i]):0.0} m, {late[i]:0.00} m/s after 4 s, wrong way {wrong[i]:0} deg{which[i]}, over 25 for {longWrong[i]:0.00} s, {end:0} at rest, gap {gap[i] * 100f:0.0} cm (at {gapAt[i]:0.0} s), fastest {fast[i]:0.0} m/s, at rest {restAt[i]:0.0} s");
                }
                ClearSpawned();
                yield return For(3.5f);
            }
            report = $"{(bad == 0 ? "PASS" : $"FAIL {bad}")}: Temp/falls_old.png, Temp/falls_new.png\n{sb}";
            ReleaseStatics();
            Time.captureDeltaTime = 0f;
        }
    }

    /// <summary>Four men walk a line past an enemy who cannot be killed: standing and crouched on a careful march (the
    /// body goes ahead, the rifle turns), and standing and crouched facing him whatever way they walk (the legs go
    /// sideways and back); a fifth runs and reloads. Per man: the share of the walk (not a run) the rifle was up, its worst error
    /// from the target's bearing while fully up and within reach of the clips, and the ways his feet went. Targets: up
    /// over half the time he had a target within 60 degrees, no error over 12 degrees, both sideways and ahead seen, the
    /// runner's reload shown.</summary>
    public sealed class SoldierStepsTrial : CloseLookTrial
    {
        static readonly string[] Who = { "marching", "marching low", "facing", "facing low", "running, reloads" };

        IEnumerator Start()
        {
            yield return Open(34f);
            if (!Ready || report != "staging") yield break;
            var side = new Vector2(-along.y, along.x);
            var men = new List<Unit>(); var rigs = new List<SoldierRigView>(); var marks = new List<Unit>();
            for (int i = 0; i < Who.Length; i++)
            {
                var at = stage + side * (i * 2.4f - 4.8f) + along * 2f;
                var u = Soldier(0, at);
                u.noMind = i >= 2;
                u.posture = i == 1 || i == 3 ? Posture.Crouch : Posture.Stand;
                u.cooldown = 1e6f;
                u.yaw = Mathf.Atan2(along.x, along.y);
                men.Add(u);
            }
            var mark = Soldier(1, stage + along * 15f + side * 11f);
            mark.noMind = true; mark.cooldown = 1e6f;
            yield return For(1f);
            foreach (var u in men) rigs.Add(u.GetComponentInChildren<UnitView>() != null ? u.GetComponentInChildren<UnitView>().Rig : null);
            var sb = new StringBuilder();
            int bad = 0;
            for (int i = 0; i < men.Count; i++) world.CmdMove(new List<Unit> { men[i] }, men[i].pos + along * 28f, false, i == 4);
            yield return For(0.8f);
            int[] could = new int[5], up = new int[5];
            var worst = new float[5]; var ahead = new float[5]; var across = new float[5]; var back = new float[5]; var act = new float[5];
            const int Columns = 7;
            OpenSheet(Columns, Who.Length);
            int next = 0;
            men[4].reloadAtT = world.time;   // the picture of a reload on the run; what a round spent would stamp
            for (float t = 0f; t < 6.9f; )
            {
                for (int i = 0; i < 4; i++) if (Unit.Live(men[i])) { men[i].target = mark; men[i].posture = i == 1 || i == 3 ? Posture.Crouch : Posture.Stand; men[i].cooldown = 1e6f; }
                yield return new WaitForEndOfFrame();
                t += Time.deltaTime;
                for (int i = 0; i < men.Count; i++)
                {
                    var r = rigs[i]; var u = men[i];
                    if (r == null || !Unit.Live(u)) continue;
                    act[i] = Mathf.Max(act[i], r.ActShare);
                    if (u.Velocity.magnitude < 0.6f) continue;
                    var to = mark.pos - u.pos;
                    float aside = Vector3.SignedAngle(u.transform.forward, new Vector3(to.x, 0f, to.y), Vector3.up);
                    ahead[i] = Mathf.Max(ahead[i], r.Going.y); back[i] = Mathf.Max(back[i], -r.Going.y); across[i] = Mathf.Max(across[i], Mathf.Abs(r.Going.x));
                    if (!r.Walks || Mathf.Abs(aside) > SoldierRigView.AimSide || to.magnitude > u.def.range) continue;
                    could[i]++;
                    if (r.AimShare < 0.99f) continue;
                    up[i]++;
                    worst[i] = Mathf.Max(worst[i], Mathf.Abs(aside - r.AimAside));
                }
                if (next < Columns && t >= 0.3f + next * 0.95f)
                {
                    for (int i = 0; i < men.Count; i++)
                    {
                        var p = men[i].transform.position + Vector3.up * 0.95f;
                        Shoot(next, i, p, new Vector3(side.x, 0f, side.y) * 2f + new Vector3(along.x, 0f, along.y) * 1.6f + Vector3.up * 0.7f);
                    }
                    next++;
                }
            }
            SaveSheet("steps_new");
            // A stab in the middle of a reload on the move: the arms are the stab's. Then the pistol on the move.
            var busy = men[2];
            busy.reloadAtT = world.time;
            yield return For(0.35f);
            float reloading = rigs[2] == null ? -1f : rigs[2].ActShare;
            busy.stabbedAtT = world.time;
            yield return For(0.35f);
            float stabbing = rigs[2] == null ? -1f : rigs[2].ActShare;
            men[3].pistolAtT = world.time;
            yield return For(0.3f);
            float pistol = rigs[3] == null ? -1f : rigs[3].ActShare;
            float pace2 = men[2].Velocity.magnitude, pace3 = men[3].Velocity.magnitude;
            bool gives = reloading > 0.9f && stabbing < 0.05f && pistol > 0.9f;
            if (!gives) bad++;
            sb.AppendLine($"  {(gives ? "ok   " : "BAD  ")}arms' layer: {reloading:0.00} in a reload on the move, {stabbing:0.00} in a stab that breaks it (at {pace2:0.0} m/s); {pistol:0.00} for a pistol shot (at {pace3:0.0} m/s)");
            for (int i = 0; i < men.Count; i++)
            {
                bool ok = i == 4 ? act[i] > 0.95f : up[i] > could[i] / 2 && could[i] > 0 && worst[i] < 12f && (i < 2 || across[i] > 0.8f);
                if (!ok) bad++;
                sb.AppendLine($"  {(ok ? "ok   " : "BAD  ")}{Who[i]}: rifle up {up[i]} of {could[i]} frames with the target in reach, worst error {worst[i]:0.0} deg, feet ahead {ahead[i]:0.00} across {across[i]:0.00} back {back[i]:0.00}, arms' own clip {act[i]:0.00}{(rigs[i] == null ? " NO RIG" : "")}");
            }
            ClearSpawned();
            report = $"{(bad == 0 ? "PASS" : $"FAIL {bad}")}: Temp/steps_new.png\n{sb}";
            ReleaseStatics();
            Time.captureDeltaTime = 0f;
        }
    }

    /// <summary>What the falls do not meet in Falls. Three men are caught by a burst half way down and again once they lie
    /// still; a wounded man is killed; six die at 8x; forty die in one burst, in the old look and today's, for the worst
    /// frame. Targets: joints whole (as Falls), nobody left standing or under the ground, no more than the cap lying, the
    /// worst frame today no more than 25 ms over the old look's (the Editor's; the player's is the fps pair).</summary>
    public sealed class SoldierRoughTrial : CloseLookTrial
    {
        readonly StringBuilder sb = new StringBuilder();
        int bad;

        IEnumerator Start()
        {
            yield return Open(34f);
            if (!Ready || report != "staging") yield break;
            var side = new Vector2(-along.y, along.x);
            report = "running: shoved";
            Survivor();
            yield return Kill(4, side, false, i => i == 3);
            yield return For(0.2f);
            UnitWreck.Blast(map.Ground(stage + along * 6f + side * 1.5f), 9f, 5f);
            yield return Watch("a burst half way down", 4.5f);
            int woken = 0;
            foreach (var w in UnitWreck.Active) if (w != null && w.Man != null && w.Frozen && !others.Contains(w)) woken++;
            UnitWreck.Blast(map.Ground(stage + along * 6f + side * 1.5f), 9f, 5f);
            yield return Watch($"a burst beside {woken} lying still", 2.5f);
            ClearSpawned();
            yield return For(6f);
            report = "running: 8x";
            Time.timeScale = 8f;
            Time.captureDeltaTime = 1f / 5f;   // 8x at 40 fps
            Survivor();
            yield return Kill(6, side, false, i => false);
            yield return Watch("at 8x", 4f);
            Time.timeScale = 1f;
            ClearSpawned();
            yield return For(8f);
            Time.captureDeltaTime = 0f;
            var worst = new float[2]; var usual = new float[2];
            foreach (bool old in new[] { true, false, true, false })
            {
                report = $"running: forty at once, {(old ? "old look" : "today's")}";
                SoldierRigView.OldLook = old;
                int k = old ? 0 : 1;
                Survivor();
                var men = Line(40, side);
                yield return For(1.5f);
                float sum = 0f; int n = 0;
                for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime) { yield return null; sum += Time.unscaledDeltaTime; n++; }
                usual[k] = sum / n * 1000f;
                foreach (var u in men) world.Damage(u, 1e7f, stage + along * 10f, null, true);
                float most = 0f;
                for (float t = 0f; t < 1.5f; t += Time.unscaledDeltaTime) { yield return null; most = Mathf.Max(most, Time.unscaledDeltaTime * 1000f); }
                worst[k] = worst[k] <= 0f ? most : Mathf.Min(worst[k], most);
                yield return For(4f);
                int lying = 0;
                foreach (var w in UnitWreck.Active) if (w != null) lying++;
                if (lying > 37) { bad++; sb.AppendLine($"  BAD  {lying} wrecks lie 5.5 s on"); }
                ClearSpawned();
                yield return For(9f);
            }
            bool cheap = worst[1] < worst[0] + 25f;
            if (!cheap) bad++;
            sb.AppendLine($"  {(cheap ? "ok   " : "BAD  ")}forty at one burst, worst frame of the better of two: old {worst[0]:0} ms (usually {usual[0]:0.0}), today's {worst[1]:0} ms (usually {usual[1]:0.0})");
            report = $"{(bad == 0 ? "PASS" : $"FAIL {bad}")}\n{sb}";
            ReleaseStatics();
        }

        List<Unit> Line(int count, Vector2 side)
        {
            var men = new List<Unit>();
            for (int i = 0; i < count; i++)
            {
                var u = Soldier(0, stage + along * (3f + i % 10 * (count > 10 ? 1.8f : 2.2f)) + side * (i / 10 * 1.8f));
                u.noMind = true; u.cooldown = 1e6f;
                u.yaw = Mathf.Atan2(side.x, side.y);
                men.Add(u);
            }
            return men;
        }

        /// <summary>The wrecks lying from before, another trial's too.</summary>
        readonly HashSet<UnitWreck> others = new HashSet<UnitWreck>();

        IEnumerator Kill(int count, Vector2 side, bool splash, System.Func<int, bool> hurt)
        {
            others.Clear();
            foreach (var w in UnitWreck.Active) others.Add(w);
            var men = Line(count, side);
            yield return For(1.2f);
            var foe = Put(UnitType.Trooper, 1, stage + along * 8f + side * 14f);
            foe.noMind = true; foe.cooldown = 1e6f;
            for (int i = 0; i < count; i++)
            {
                if (hurt(i)) men[i].wounded = true;
                world.Damage(men[i], 1e7f, foe.pos, foe, splash);
            }
            yield return null;
        }

        IEnumerator Watch(string what, float seconds)
        {
            float wrong = 0f, gap = 0f, long25 = 0f, end = 0f, high = 0f, low = 9f;
            int seen = 0;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                yield return new WaitForEndOfFrame();
                seen = 0; end = high = 0f; low = 9f;
                bool over = false;
                foreach (var w in UnitWreck.Active)
                {
                    if (w == null || w.Man == null || !w.Man.Limp || others.Contains(w)) continue;
                    seen++;
                    w.Man.Strain(out float ww, out float gg);
                    wrong = Mathf.Max(wrong, ww); gap = Mathf.Max(gap, gg); end = Mathf.Max(end, ww);
                    over |= ww > 25f;
                    float up = w.Centre.y - map.HeightAt(new Vector2(w.Centre.x, w.Centre.z));
                    high = Mathf.Max(high, up); low = Mathf.Min(low, up);
                }
                if (over) long25 += Time.deltaTime;
            }
            bool ok = seen > 0 && long25 < 0.3f && gap < 0.1f && end < 15f && high < 0.75f && low > 0f;
            if (!ok) bad++;
            sb.AppendLine($"  {(ok ? "ok   " : "BAD  ")}{what}: {seen} men, wrong way {wrong:0} deg (over 25 for {long25:0.00} s in all), {end:0} at the end, gap {gap * 100f:0.0} cm, chests end {low:0.00}..{high:0.00} m up");
        }
    }

    /// <summary>The Biolab's four, each shot from the front and with a shell beside it. Per beast: how far it was
    /// carried, how long it was in the air, whether it lies on the ground along its slope. Targets: down within 2 s,
    /// on the ground to 5 cm, within 5 degrees of its slope, the drawn body within 1 m of that place as it lands (it is
    /// still turned over) and 10 cm lying.</summary>
    public sealed class CreatureFallsTrial : CloseLookTrial
    {
        static readonly UnitType[] Kinds = { UnitType.Skitter, UnitType.Spitter, UnitType.Razorwing, UnitType.Gorehorn };
        static readonly float[] Moments = { 0.1f, 0.3f, 0.55f, 0.9f, 1.5f, 3f };

        IEnumerator Start()
        {
            yield return Open(34f);
            if (!Ready || report != "staging") yield break;
            var side = new Vector2(-along.y, along.x);
            var beasts = new List<Unit>();
            Survivor();
            for (int i = 0; i < 8; i++)
            {
                var u = Put(Kinds[i / 2], 0, stage + along * (2f + i * 4f));
                u.noMind = true; u.cooldown = 1e6f;
                u.yaw = Mathf.Atan2(side.x, side.y);
                beasts.Add(u);
            }
            yield return For(1.5f);
            int before = CreatureCorpse.Active.Count;
            for (int i = 0; i < 8; i++)
            {
                var u = beasts[i];
                u.hp = 1f;
                var shooter = Put(UnitType.Trooper, 1, u.pos + side * 14f);
                shooter.noMind = true; shooter.cooldown = 1e6f;
                if (i % 2 == 1) world.Damage(u, 1e7f, u.pos + side * 1.3f, null, true);
                else world.Damage(u, 1e7f, shooter.pos, shooter);
            }
            yield return null;
            var dead = CreatureCorpse.Active.GetRange(before, CreatureCorpse.Active.Count - before);
            var begun = dead.ConvertAll(c => c.At);
            var downAt = new float[dead.Count]; var off2 = new float[dead.Count];
            OpenSheet(Moments.Length, Mathf.Max(1, dead.Count));
            int next = 0;
            for (float t = 0f; t < 4f; )
            {
                yield return new WaitForEndOfFrame();
                t += Time.deltaTime;
                for (int i = 0; i < dead.Count; i++) if (dead[i] != null) { if (!dead[i].Down) downAt[i] = 0f; else if (downAt[i] == 0f) { downAt[i] = t; off2[i] = dead[i].BodyOff; } }
                if (next < Moments.Length && t >= Moments[next])
                {
                    for (int i = 0; i < dead.Count; i++)
                    {
                        float big = i >= 6 ? 1.9f : 1f;
                        if (dead[i] != null) Shoot(next, i, dead[i].At * 0.5f + begun[i] * 0.5f + Vector3.up * 0.7f, (new Vector3(along.x, 0f, along.y) * 4.2f + new Vector3(side.x, 0f, side.y) * 1.5f + Vector3.up * 2.4f) * big);
                    }
                    next++;
                }
            }
            SaveSheet("creatures_new");
            var sb = new StringBuilder();
            int bad = dead.Count == 8 ? 0 : 1;
            if (bad > 0) sb.AppendLine($"  {dead.Count} corpses of 8");
            for (int i = 0; i < dead.Count; i++)
            {
                if (dead[i] == null) { sb.AppendLine($"  {i}: gone early"); bad++; continue; }
                float off = Mathf.Abs(dead[i].At.y - map.HeightAt(new Vector2(dead[i].At.x, dead[i].At.z)));
                bool ok = off2[i] < 1f && dead[i].BodyOff < 0.1f && dead[i].Down && downAt[i] < 2f && off < 0.05f && dead[i].SlopeError < 5f;
                if (!ok) bad++;
                sb.AppendLine($"  {(ok ? "ok   " : "BAD  ")}{(dead.Count == 8 ? Kinds[i / 2].ToString() : dead[i].name)} {(i % 2 == 1 ? "shell" : "rifle")}: carried {Vector3.Distance(begun[i], dead[i].At):0.0} m, down {downAt[i]:0.00} s, {off * 100f:0} cm off the ground, {dead[i].SlopeError:0.0} deg off its slope, the drawn body {off2[i]:0.00} m from its place landing and {dead[i].BodyOff:0.00} lying");
            }
            ClearSpawned();
            report = $"{(bad == 0 ? "PASS" : $"FAIL {bad}")}: Temp/creatures_new.png\n{sb}";
            ReleaseStatics();
            Time.captureDeltaTime = 0f;
        }
    }
}
