// AudioTrials.cs — the mix by numbers: nothing here can be listened to from an agent's side.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using StarForge.AI;
using StarForge.Game;
using StarForge.Sim;
using StarForge.View;
using StarForge.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace StarForge.EditorTools
{
    public static class AudioTrials
    {
        static string Stage<T>(string name) where T : BugTrial
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<T>();
            if (old != null) Object.Destroy(old.gameObject);
            new GameObject(name + "Trial").AddComponent<T>();
            return $"staging; call {name}Report in about a minute";
        }
        static string Report<T>() where T : BugTrial
        {
            var r = Object.FindAnyObjectByType<T>();
            return r == null ? "no trial running" : r.report;
        }

        /// <summary>The buses with the game's own sound at zero, by test tones: the limiter's curve, how deep the
        /// radio, the bell and the chant duck the music and the ambience, what the far view takes off. Target: no
        /// peak at 1.0 or over with the limiter; music down 6 dB or more under each, back within 3 s of its end.</summary>
        public static string Bench() => Stage<AudioBenchTrial>("Bench");
        public static string BenchReport() => Report<AudioBenchTrial>();

        /// <summary>Two Mechs and their tanks and riflemen at each other before the camera, in 4 s blocks with the
        /// mixer out, in, in, out ...: peak, samples over full scale and loudness at the listener, and the audio
        /// thread's load. Target: with the mixer no sample over 1.0 where without it there are.</summary>
        public static string Fight() => Stage<AudioFightTrial>("Fight");
        /// <summary>The same at the volume the game comes with: what the limiter does to an ordinary big fight. Target:
        /// loudness within 1 dB of the fight without it, and a Mech's death no quieter than the fight (without: 1 dB louder).</summary>
        public static string FightDefault()
        {
            string r = Stage<AudioFightTrial>("Fight");
            foreach (var t in Object.FindObjectsByType<AudioFightTrial>()) t.level = 0.7f;
            return r;
        }
        public static string FightReport() => Report<AudioFightTrial>();

        /// <summary>Each shared bed with its source on the left of the picture, then the camera turned about so the
        /// same source is on the right. Target: every bed heard, its pan at -0.3 or less and then +0.3 or more
        /// (a lake 0.2: it lies along a whole side).</summary>
        public static string Pan() => Stage<AudioPanTrial>("Pan");
        public static string PanReport() => Report<AudioPanTrial>();
    }

    /// <summary>Everything the listener hears, read where it leaves for the speakers.</summary>
    public sealed class ListenerTap : MonoBehaviour
    {
        readonly object gate = new object();
        float peak; double sum; long n, over;
        public struct Reading { public float peak, rms; public long samples, over; }
        void OnAudioFilterRead(float[] data, int channels)
        {
            float p = 0f; double s = 0; long o = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float a = data[i] < 0f ? -data[i] : data[i];
                if (a > p) p = a;
                if (a > 1f) o++;
                s += (double)a * a;
            }
            lock (gate) { if (p > peak) peak = p; sum += s; n += data.Length; over += o; }
        }
        public Reading Take()
        {
            lock (gate)
            {
                var r = new Reading { peak = peak, rms = n > 0 ? (float)System.Math.Sqrt(sum / n) : 0f, samples = n, over = over };
                peak = 0f; sum = 0; n = over = 0;
                return r;
            }
        }
        public static ListenerTap On()
        {
            var l = Object.FindAnyObjectByType<AudioListener>();
            var t = l.GetComponent<ListenerTap>();
            return t != null ? t : l.gameObject.AddComponent<ListenerTap>();
        }
        public static float Db(float a) => 20f * Mathf.Log10(Mathf.Max(1e-6f, a));
    }

    public sealed class AudioBenchTrial : BugTrial
    {
        AudioDirector audio;
        float master = -1f, effects, ambience;
        readonly List<GameObject> made = new List<GameObject>();

        AudioSource Tone(float hz, float level, AudioMixerGroup to)
        {
            const int sr = 48000;
            var d = new float[sr];
            for (int i = 0; i < sr; i++) d[i] = Mathf.Sin(2f * Mathf.PI * hz * i / sr);
            var c = AudioClip.Create("tone" + hz, sr, 1, sr, false);
            c.SetData(d, 0);
            return Play(c, level, to, true);
        }
        AudioSource Play(AudioClip c, float level, AudioMixerGroup to, bool loop)
        {
            var go = new GameObject("tone");
            made.Add(go);
            var s = go.AddComponent<AudioSource>();
            s.clip = c; s.loop = loop; s.volume = level; s.outputAudioMixerGroup = to;
            s.Play();
            return s;
        }
        void Clear() { foreach (var g in made) if (g != null) Destroy(g); made.Clear(); }

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            Time.timeScale = 1f;
            audio = FindAnyObjectByType<AudioDirector>();
            var rig = FindAnyObjectByType<RTSCamera>();
            if (audio.Mixer == null) { report = "FAIL no mixer loaded"; ReleaseStatics(); yield break; }
            var tap = ListenerTap.On();
            var sb = new StringBuilder("done:\n");
            master = audio.masterVolume; effects = audio.effectsVolume; ambience = audio.ambienceVolume;
            rig.scripted = true;
            rig.Snap(map.StartPos(0), rig.yaw, 60f);
            yield return Quiet(audio, 1.5f);
            tap.Take();
            yield return new WaitForSecondsRealtime(0.5f);
            sb.AppendLine($"  the game's sound at zero: peak {tap.Take().peak:0.0000}; muted={EditorUtility.audioMasterMute}, {AudioSettings.outputSampleRate} Hz, spectate={MatchSettings.spectate}");

            // The limiter: a 300 Hz tone and short bursts, their sum rising, over the Effects bus.
            var fx = audio.GroupOf(AudioDirector.Bus.Effects);
            report = "running: limiter";
            sb.Append($"  SF_Mixer: tone in>out:");
            foreach (float a in new[] { 0.25f, 0.5f, 1f, 2f, 4f })
            {
                int k = Mathf.CeilToInt(a);
                for (int i = 0; i < k; i++) Tone(300f, a / k, fx);
                yield return new WaitForSecondsRealtime(0.5f);
                tap.Take();
                yield return new WaitForSecondsRealtime(0.4f);
                sb.Append($" {a:0.##}>{tap.Take().peak:0.00}");
                Clear();
                yield return new WaitForSecondsRealtime(0.35f);
            }
            sb.Append("; bursts:");
            var shot = audio.bank.cannon[0];
            foreach (int k in new[] { 1, 3, 6 })
            {
                tap.Take();
                for (int i = 0; i < k; i++) Play(shot, 0.9f, fx, false);
                yield return new WaitForSecondsRealtime(1.2f);
                var r = tap.Take();
                sb.Append($" {k} shells peak {r.peak:0.00} over {r.over}");
                Clear();
                yield return new WaitForSecondsRealtime(0.3f);
            }
            sb.AppendLine();
            tap.Take();
            for (int i = 0; i < 6; i++) Play(audio.bank.cannon[0], 0.9f, null, false);
            yield return new WaitForSecondsRealtime(1.2f);
            { var r = tap.Take(); sb.AppendLine($"  no mixer: 6 shells peak {r.peak:0.00} over {r.over}"); }
            Clear();

            // The duck, heard: a tone on the bus, the game's own sources at zero.
            int me = FindAnyObjectByType<PlayerController>().team;
            foreach (var bus in new[] { AudioDirector.Bus.Music, AudioDirector.Bus.Ambience })
            {
                Tone(440f, 0.3f, audio.GroupOf(bus));
                foreach (string what in new[] { "radio", "soft radio", "bell", "hand bell", "chant" })
                {
                    if (bus == AudioDirector.Bus.Ambience && (what == "soft radio" || what == "hand bell")) continue;
                    report = $"running: {bus} under {what}";
                    yield return new WaitForSecondsRealtime(0.4f);
                    tap.Take();
                    yield return new WaitForSecondsRealtime(0.4f);
                    float open = tap.Take().rms;
                    float at = Time.realtimeSinceStartup;
                    if (what.EndsWith("radio"))
                        world.Raise(new GameEvent { kind = GameEventKind.MechAdvice, team = me, advice = what == "radio" ? MechAdviceKind.Attack : MechAdviceKind.Morale, text = "", pos = Vector3.zero });
                    else world.Raise(new GameEvent { kind = GameEventKind.Quenching, index = what == "bell" ? 0 : what == "hand bell" ? 2 : 1, pos = Vector3.zero });
                    float deepest = 9f, downAt = -1f, upAt = -1f, endAt = -1f;
                    float until = at + (what == "bell" ? 11f : what == "chant" ? 9f : 6f);
                    bool cut = false;
                    while (Time.realtimeSinceStartup < until)
                    {
                        yield return new WaitForSecondsRealtime(0.06f);
                        float t = Time.realtimeSinceStartup - at;
                        // Nothing ends the chant early but the dawn's hand bell: 6 s in, ring it.
                        if (what == "chant" && !cut && t > 5f)
                        {
                            cut = true;
                            sb.Append($"  {bus} under chant 5 s in: {ListenerTap.Db(tap.Take().rms) - ListenerTap.Db(open):0.0} dB\n");
                            world.Raise(new GameEvent { kind = GameEventKind.Quenching, index = 2, pos = Vector3.zero });
                            continue;
                        }
                        float now = ListenerTap.Db(tap.Take().rms) - ListenerTap.Db(open);
                        if (now < deepest) deepest = now;
                        if (downAt < 0f && now < -3f) downAt = t;
                        if (now < deepest + 0.5f) endAt = t;
                        if (downAt >= 0f && upAt < 0f && t > endAt + 0.1f && now > -0.5f) upAt = t;
                    }
                    sb.AppendLine($"  {bus} under {what}: deepest {deepest:0.0} dB, 3 dB down after {downAt:0.00} s, held to {endAt:0.0} s, back at {upAt:0.0} s");
                }
                Clear();
            }

            // The sliders over whole buses: half is 6 dB down.
            report = "running: sliders";
            foreach (var bus in new[] { AudioDirector.Bus.Effects, AudioDirector.Bus.Ambience })
            {
                Tone(440f, 0.3f, audio.GroupOf(bus));
                var db = new float[3];
                for (int k = 0; k < 3; k++)
                {
                    float v = k == 0 ? 1f : k == 1 ? 0.5f : 0f;
                    if (bus == AudioDirector.Bus.Effects) audio.effectsVolume = v; else audio.ambienceVolume = v;
                    yield return new WaitForSecondsRealtime(0.4f);
                    tap.Take();
                    yield return new WaitForSecondsRealtime(0.3f);
                    db[k] = ListenerTap.Db(tap.Take().rms);
                }
                Restore(false);
                sb.AppendLine($"  {bus} slider: at 50% {db[1] - db[0]:0.0} dB, at 0% {db[2] - db[0]:0.0} dB");
                Clear();
                yield return new WaitForSecondsRealtime(0.4f);
            }

            // Garbage: the mix and the pans every frame, a level changing each time.
            {
                System.Action<float> D(string m) => (System.Action<float>)System.Delegate.CreateDelegate(typeof(System.Action<float>), audio, typeof(AudioDirector).GetMethod(m, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic));
                System.Action<float> mix = D("MixTick"), pans = D("PanBeds");
                mix(0.01f); pans(0.01f);
                int gcs = System.GC.CollectionCount(0);
                long before = System.GC.GetTotalMemory(false);
                for (int i = 0; i < 20000; i++) { audio.effectsVolume = (i & 1) == 0 ? 1f : 0.5f; mix(0.01f); pans(0.01f); }
                long grew = System.GC.GetTotalMemory(false) - before;
                Restore(false);
                sb.AppendLine($"  garbage in 20,000 mix and pan steps: {grew} bytes, {System.GC.CollectionCount(0) - gcs} collections (target 0)");
            }

            // The far view.
            report = "running: zoom";
            foreach (float hz in new[] { 400f, 8000f })
            {
                Tone(hz, 0.2f, fx);
                sb.Append($"  Effects at {hz:0} Hz by camera distance:");
                float near = 0f;
                foreach (float d in new[] { 26f, 72f, 110f, 150f })
                {
                    rig.Snap(rig.Focus, rig.yaw, d);
                    yield return new WaitForSecondsRealtime(0.4f);
                    tap.Take();
                    yield return new WaitForSecondsRealtime(0.3f);
                    float r = ListenerTap.Db(tap.Take().rms);
                    if (d == 26f) near = r;
                    sb.Append($" {d:0} m {r - near:0.0} dB");
                }
                sb.AppendLine();
                Clear();
            }
            report = sb.ToString();
            ReleaseStatics();
            Restore();
        }

        IEnumerator Quiet(AudioDirector a, float s) { a.masterVolume = 0f; yield return new WaitForSecondsRealtime(s); }

        void Restore(bool all = true)
        {
            if (audio == null || master < 0f) return;
            audio.effectsVolume = effects; audio.ambienceVolume = ambience;
            if (all) audio.masterVolume = master;
        }
        protected override void OnDestroy() { Clear(); Restore(); base.OnDestroy(); }
    }

    public sealed class AudioFightTrial : BugTrial
    {
        AudioDirector audio;
        float master = -1f;
        public float level = 1f;
        const float Block = 4f;

        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            Time.timeScale = 1f;
            audio = FindAnyObjectByType<AudioDirector>();
            var rig = FindAnyObjectByType<RTSCamera>();
            if (audio.Mixer == null) { report = "FAIL no mixer loaded"; ReleaseStatics(); yield break; }
            var tap = ListenerTap.On();
            if (!FindField(new System.Random(6301), out var at, out var dir)) { report = "no field"; ReleaseStatics(); yield break; }
            rig.scripted = true;
            rig.Snap(at, rig.yaw, 60f);
            var side = new Vector2(-dir.y, dir.x);
            Unit Mech(int t) => world.TrialMech(t, MechParts.Generate(t == 0 ? 777u : 4242u), world.NearestWalkable(at + dir * (t == 0 ? -16f : 16f)), 0f, false);
            var mechs = new[] { Mech(0), Mech(1) };
            spawned.AddRange(mechs);
            var men = new List<Unit>();
            void Fill()
            {
                men.RemoveAll(Out);   // the struck down fire no more: the fight is topped up for them too
                for (int t = 0; t < 2; t++)
                    foreach (var (type, want) in new[] { (UnitType.Mauler, 8), (UnitType.Trooper, 10), (UnitType.Gunner, 4) })
                        for (int have = men.Count(u => u.team == t && u.Type == type); have < want; have++)
                        {
                            float row = type == UnitType.Mauler ? 22f : 14f;
                            var u = Put(type, t, world.NearestWalkable(at + dir * (t == 0 ? -row : row) + side * ((have - want * 0.5f) * 3.5f)));
                            if (u == null) continue;
                            men.Add(u);
                            world.CmdMove(new List<Unit> { u }, at, true);
                        }
                foreach (var m in mechs) if (Unit.Live(m)) m.hp = m.MaxHp;
            }
            Fill();
            yield return Wait(4f);
            // The player's slider at its top: the default 0.7 peaked at 1.07 in one run of four blocks (2026-12-23).
            master = audio.masterVolume;
            audio.masterVolume = level;
            var arms = new[] { new Arm("without"), new Arm("with") };
            int[] order = { 0, 1, 1, 0, 0, 1, 1, 0 };
            for (int b = 0; b < order.Length; b++)
            {
                report = $"running: block {b + 1} of {order.Length}";
                Fill();
                yield return Measure(tap, arms[order[b]], order[b] == 1, Block, null);
            }
            // The loudest thing in a match, once each way.
            for (int k = 0; k < 2; k++)
            {
                report = "running: a Mech's death";
                Fill();
                var victim = mechs[k];
                if (!Unit.Live(victim)) { victim = Mech(k); spawned.Add(victim); yield return Wait(1f); }
                yield return Measure(tap, new Arm(k == 0 ? "without" : "with") { deathOf = arms[k] }, k == 1, 5f, () => world.Damage(victim, 1e6f, victim.pos + Vector2.right, null));
            }
            audio.UseMixer(true);
            var sb = new StringBuilder("done:\n");
            foreach (var a in arms) sb.AppendLine(a.Line());
            foreach (var a in arms) sb.AppendLine($"  {a.name,-8} loudest quarter second: the fight {ListenerTap.Db(a.loudest):0.0} dB, a Mech's death {ListenerTap.Db(a.deathLoudest):0.0} dB");
            bool ok = arms[1].over == 0 && arms[1].peak < 1f && arms[1].deathOver == 0;
            sb.AppendLine(arms[0].peak < 1f ? "  the fight never went over full scale without the mixer: this run shows nothing about the limiter"
                                            : ok ? "  PASS" : "  FAIL over full scale with the mixer");
            sb.Append($"  field {at}, 1x, camera 60 m, master volume {audio.masterVolume:0.00}, muted={EditorUtility.audioMasterMute}");
            report = sb.ToString();
            audio.masterVolume = master;
            ReleaseStatics();
        }

        sealed class Arm
        {
            public readonly string name; public Arm deathOf;
            public float peak, load, loadMost, deathPeak, loudest, deathLoudest; public double sum; public long n, over, deathOver; public int frames, voices, blocks;
            public readonly StringBuilder peaks = new StringBuilder();
            public Arm(string n) { name = n; }
            public string Line() => $"  mixer {name,-8} peak {peak:0.00}, over 1.0: {over} of {n} samples, rms {ListenerTap.Db((float)System.Math.Sqrt(sum / System.Math.Max(1, n))):0.0} dB; " +
                $"DSP load {load / Mathf.Max(1, frames) * 100f:0.00}% (most {loadMost * 100f:0.00}%), up to {voices} playing; block peaks{peaks}; a Mech's death: peak {deathPeak:0.00}, over {deathOver}";
        }

        IEnumerator Measure(ListenerTap tap, Arm a, bool mixer, float seconds, System.Action start)
        {
            audio.UseMixer(mixer);
            yield return new WaitForSecondsRealtime(0.5f);
            tap.Take();
            start?.Invoke();
            var sources = audio.GetComponents<AudioSource>();
            float until = Time.realtimeSinceStartup + seconds, next = Time.realtimeSinceStartup + 0.25f, loudest = 0f;
            var r = new ListenerTap.Reading();
            double sum = 0;
            void Window() { var w = tap.Take(); r.peak = Mathf.Max(r.peak, w.peak); r.over += w.over; r.samples += w.samples; sum += (double)w.rms * w.rms * w.samples; if (w.samples > 12000) loudest = Mathf.Max(loudest, w.rms); }
            while (Time.realtimeSinceStartup < until)
            {
                if (Time.realtimeSinceStartup >= next) { next += 0.25f; Window(); }
                float l = UnityStats.audioDSPLoad;
                a.load += l; a.loadMost = Mathf.Max(a.loadMost, l); a.frames++;
                int p = 0;
                foreach (var s in sources) if (s.isPlaying && !s.isVirtual) p++;
                a.voices = Mathf.Max(a.voices, p);
                yield return null;
            }
            Window();
            r.rms = (float)System.Math.Sqrt(sum / System.Math.Max(1, r.samples));
            if (a.deathOf != null) { a.deathOf.deathLoudest = loudest; a.deathOf.deathPeak = r.peak; a.deathOf.deathOver = r.over; yield break; }
            a.peak = Mathf.Max(a.peak, r.peak); a.over += r.over; a.n += r.samples; a.sum += (double)r.rms * r.rms * r.samples;
            a.loudest = Mathf.Max(a.loudest, loudest);
            a.peaks.Append($" {r.peak:0.00}");
        }

        protected override void OnDestroy() { if (audio != null) { audio.UseMixer(true); if (master >= 0f) audio.masterVolume = master; } base.OnDestroy(); }
    }

    public sealed class AudioPanTrial : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            Time.timeScale = 1f;
            var audio = FindAnyObjectByType<AudioDirector>();
            var rig = FindAnyObjectByType<RTSCamera>();
            var src = audio.GetComponents<AudioSource>().Where(s => s.loop && s.clip != null).ToArray();
            rig.scripted = true;
            var sb = new StringBuilder("done:\n");
            int bad = 0;
            var rng = new System.Random(6302);
            if (!FindField(rng, out var at, out _)) { report = "no field"; ReleaseStatics(); yield break; }
            const float off = 26f;   // well to the side at a 50 m camera: 0.43 of the way out by PanOf
            // The camera stands with the spot this far to its left; turned about, the same spot is to its right.
            Vector2 Right(float yaw) { var r = Quaternion.Euler(0f, yaw, 0f) * Vector3.right; return new Vector2(r.x, r.z); }

            IEnumerator Both(string what, string clip, Vector2 spot, float yaw, float least = 0.3f)
            {
                report = $"running: {what}";
                var s = src.FirstOrDefault(x => x.clip.name == clip);
                if (s == null) { sb.AppendLine($"  {what}: no source plays {clip}"); bad++; yield break; }
                var f = spot + Right(yaw) * off;
                var pan = new float[2]; var vol = new float[2];
                for (int k = 0; k < 2; k++)
                {
                    rig.Snap(f, yaw + 180f * k, 50f);
                    yield return new WaitForSecondsRealtime(2f);
                    pan[k] = s.panStereo; vol[k] = s.volume;
                }
                bool ok = pan[0] <= -least && pan[1] >= least && Mathf.Min(vol[0], vol[1]) > 0.002f;
                if (!ok) bad++;
                sb.AppendLine($"  {what,-26} left {pan[0]:0.00}, right {pan[1]:0.00} (volume {vol[0]:0.000}, {vol[1]:0.000}) {(ok ? "ok" : "FAIL")}");
            }

            var mech = world.TrialMech(0, MechParts.Generate(777u), at, 0f, false);
            spawned.Add(mech);
            yield return Wait(1f);
            yield return Both("a Mech's hum", audio.bank.mechHum.name, mech.pos, 0f);
            Remove(mech);
            yield return Wait(1f);

            var kestrel = Put(UnitType.Kestrel, 0, at);
            yield return Wait(1f);
            yield return Both("an aircraft's drive", audio.bank.engineHover.name, kestrel.pos, 0f);
            Remove(kestrel);

            // Our own house: the enemy's is heard only while seen.
            var house = Put(UnitType.Bunkhouse, 0, at);
            house.hp = 1e6f;
            house.burnStart = world.time;
            house.burnUntil = world.time + 60f;
            yield return Wait(3f);
            yield return Both("a burning Bunkhouse", audio.bank.fire.name, house.pos, 0f);
            sb.AppendLine($"    plants burning beside it: {world.Plants.burning.Count}");
            Remove(house);
            yield return Wait(1f);

            var torch = Put(UnitType.Scorcher, 0, at);
            var wall = Put(UnitType.Bunkhouse, 1, at + Vector2.up * 6f);
            wall.hp = 1e6f;
            world.CmdAttack(new List<Unit> { torch }, wall);
            yield return Wait(4f);
            yield return Both("a Scorcher's jet", audio.bank.mechFlamer.name, torch.pos, 0f);
            Remove(torch);
            Remove(wall);

            // Water: dry ground with the lake on one side only.
            bool found = false;
            for (int tries = 0; tries < 6000 && !found; tries++)
            {
                var p = new Vector2((float)rng.NextDouble(), (float)rng.NextDouble()) * world.MapSize;
                if (!map.InBounds(p, 35f) || map.WaterDepth(p) > -0.2f) continue;
                float yaw = (float)rng.NextDouble() * 360f;
                var r = Right(yaw);
                int left = 0, right = 0;
                for (int i = 1; i <= 3; i++)
                    for (int j = -1; j <= 1; j++)
                    {
                        var up = new Vector2(-r.y, r.x) * (j * 6f);
                        if (map.WaterDepth(p - r * (i * 9f) + up) > 0.05f) left++;
                        if (map.WaterDepth(p + r * (i * 9f) + up) > 0.05f) right++;
                    }
                if (left < 7 || right > 0) continue;
                found = true;
                yield return Both("a lake", audio.bank.water.name, p - r * off, yaw, 0.2f);
            }
            if (!found) { sb.AppendLine("  a lake: no one-sided shore found"); bad++; }
            sb.Append(bad == 0 ? "  PASS" : $"  FAIL {bad}");
            report = sb.ToString();
            ReleaseStatics();
        }
    }
}
