// AudioDirector.Mix.cs — the buses, what ducks what, the far view's softening, and where a bed is heard from.
//
// Every source plays into a group of Resources/Audio/SF_Mixer (made by Editor/AudioMixerBuilder): Music,
// Ambience (wind, water, fire, birds), Effects (guns, blasts, machines), Interface, Voices (the comms; the
// voiced lines will join it) and Liturgy (bells and chant), under a Master that holds the peak limiter.
// Levels between sounds stay where they were, on the sources; the groups carry only what moves a whole
// family at once: the player's sliders, the duck and the zoom.
using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Audio;

namespace StarForge.View
{
    public sealed partial class AudioDirector
    {
        public const string MixerPath = "Audio/SF_Mixer";
        /// <summary>The players' sliders over whole buses; absent keys mean full.</summary>
        public const string EffectsKey = "sf_vol_effects", AmbienceKey = "sf_vol_ambience";
        [NonSerialized] public float effectsVolume = 1f, ambienceVolume = 1f;

        public enum Bus { Music, Ambience, Effects, Interface, Voices, Liturgy }
        const int Buses = 6;
        /// <summary>The exposed volume of each bus, in <see cref="Bus"/>'s order, and the effects' lowpass.</summary>
        static readonly string[] BusParam = { "MusicVolume", "AmbienceVolume", "EffectsVolume", "InterfaceVolume", "VoicesVolume", "LiturgyVolume" };
        const string CutoffParam = "EffectsCutoff";

        /// <summary>The A/B: every source straight to the listener (<c>-sfnomixer</c> on the player). It takes away the
        /// limiter, the ducks, the far view's softening and the two bus sliders; the panning stays.</summary>
        [NoAutoStaticsCleanup] static readonly bool OffByFlag = Array.IndexOf(Environment.GetCommandLineArgs(), "-sfnomixer") >= 0;

        public AudioMixer Mixer { get; private set; }
        readonly AudioMixerGroup[] groups = new AudioMixerGroup[Buses];
        readonly System.Collections.Generic.List<(AudioSource src, Bus bus)> routed = new System.Collections.Generic.List<(AudioSource, Bus)>(56);
        readonly float[] busSet = new float[Buses];
        float cutoffSet = -1f;
        bool mixing;

        AudioSource comms;   // the Mech's and the squads' radio: a source of its own, so it has a bus of its own

        void LoadMixer()
        {
            effectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey, 1f));
            ambienceVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(AmbienceKey, 1f));
            for (int i = 0; i < Buses; i++) busSet[i] = float.NaN;
            Mixer = Resources.Load<AudioMixer>(MixerPath);
            if (Mixer == null) { Debug.LogWarning("[StarForge] No audio mixer in Resources: run StarForge/Build/Audio Mixer. Sounds play without the limiter, the ducks and the Effects and Ambience sliders."); return; }
            foreach (var g in Mixer.FindMatchingGroups(string.Empty))
                if (Enum.TryParse(g.name, out Bus b)) groups[(int)b] = g;
            mixing = !OffByFlag;
        }

        /// <summary>A source of this object on its bus.</summary>
        AudioSource Route(AudioSource s, Bus bus)
        {
            if (s == null) return null;
            routed.Add((s, bus));
            s.outputAudioMixerGroup = mixing ? groups[(int)bus] : null;
            return s;
        }

        AudioSource NewSource(Bus bus)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            return Route(s, bus);
        }

        /// <summary>For trials: the mixer in or out of the way of everything playing, now.</summary>
        public void UseMixer(bool on)
        {
            mixing = on && Mixer != null;
            foreach (var (s, b) in routed) if (s != null) s.outputAudioMixerGroup = mixing ? groups[(int)b] : null;
        }

        public AudioMixerGroup GroupOf(Bus b) => groups[(int)b];

        // ------------------------------------------------------------ ducking
        // What is told to the player goes over what only sets the mood. Two holds (the radio, a bell), and the
        // chant for as long as it sings; the deepest wins, falling fast and coming back slowly.
        const float RadioMusicDb = -8f, RadioAmbienceDb = -5f;
        const float BellMusicDb = -10f, BellAmbienceDb = -6f;
        const float DuckFall = 70f, DuckRise = 7f;   // dB a second
        /// <summary>A chirp is 0.4 s: held on a little, a run of calls does not pump the music.</summary>
        const float RadioHold = 0.5f;
        /// <summary>The chant's own fade at its end: the music comes back under it.</summary>
        const float ChantFade = 5f;
        float radioUntil = -1f, radioDeep, bellUntil = -1f, musicDuck, ambienceDuck;

        /// <summary>The comms chirp, and the duck under it: in full at the level of a spoken order (0.5), less for
        /// the softer remarks, so chatter does not pump the music.</summary>
        void PlayRadio(float volume)
        {
            var takes = bank.mechRadio;
            if (takes == null || takes.Length == 0 || comms == null) return;
            var clip = takes[UnityEngine.Random.Range(0, takes.Length)];
            comms.PlayOneShot(clip, volume * masterVolume);
            float now = Time.unscaledTime, deep = Mathf.Clamp01(volume / 0.5f);
            radioDeep = now < radioUntil ? Mathf.Max(radioDeep, deep) : deep;
            radioUntil = now + clip.length + RadioHold;
        }

        /// <summary>A bell's stroke: held under while it speaks, let up into its long tail.</summary>
        void DuckForBell(AudioClip clip, float pitch) =>
            bellUntil = Time.unscaledTime + Mathf.Min(5f, clip.length * 0.5f) / Mathf.Max(0.1f, pitch);

        void MixTick(float dt)
        {
            float now = Time.unscaledTime, m = 0f, a = 0f;
            if (now < radioUntil) { m = RadioMusicDb * radioDeep; a = RadioAmbienceDb * radioDeep; }
            bool chant = chantSrc != null && chantSrc.isPlaying && chantSrc.clip != null && chantSrc.time < chantSrc.clip.length - ChantFade;
            if (now < bellUntil || chant) { m = Mathf.Min(m, BellMusicDb); a = Mathf.Min(a, BellAmbienceDb); }
            musicDuck = Mathf.MoveTowards(musicDuck, m, dt * (m < musicDuck ? DuckFall : DuckRise));
            ambienceDuck = Mathf.MoveTowards(ambienceDuck, a, dt * (a < ambienceDuck ? DuckFall : DuckRise));

            if (!mixing) return;
            float far = Far;
            SetBus(Bus.Music, musicDuck);
            SetBus(Bus.Ambience, ambienceDuck + Db(ambienceVolume));
            SetBus(Bus.Effects, FarDb * far + Db(effectsVolume));
            // Even steps to the ear, not in hertz.
            float cut = NearCutoff * Mathf.Pow(FarCutoff / NearCutoff, far);
            if (Mathf.Abs(cut - cutoffSet) > cut * 0.01f && Mixer.SetFloat(CutoffParam, cut)) cutoffSet = cut;
        }

        static float Db(float level) => level <= 0.0001f ? -80f : Mathf.Max(-80f, 20f * Mathf.Log10(level));

        void SetBus(Bus b, float db)
        {
            db = Mathf.Max(-80f, db);
            int i = (int)b;
            if (!(Mathf.Abs(db - busSet[i]) <= 0.02f) && Mixer.SetFloat(BusParam[i], db)) busSet[i] = db;   // NaN: not set yet
        }

        // ------------------------------------------------------------ the far view
        /// <summary>From the distance a match opens at outward the fight is heard from higher up: a little quieter
        /// and duller. Nothing changes closer in, so the levels tuned there hold.</summary>
        const float NearZoom = 72f, FarDb = -4f, NearCutoff = 22000f, FarCutoff = 9000f;
        float Far => rig == null ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(NearZoom, rig.maxDistance, rig.distance));

        // ------------------------------------------------------------ where a sound is
        const float PanWidth = 1.4f, PanMost = 0.9f;

        /// <summary>Left or right as the picture has it. Behind the camera the projection swaps the two sides, so
        /// there it goes by the camera's own right.</summary>
        float PanOf(Vector3 pos)
        {
            if (rig == null || rig.cam == null) return 0f;
            Vector3 vp = rig.cam.WorldToViewportPoint(pos);
            if (vp.z <= 0.01f) return Mathf.Clamp(rig.cam.transform.InverseTransformPoint(pos).x * 0.05f, -PanMost, PanMost);
            return Mathf.Clamp((vp.x - 0.5f) * PanWidth, -PanMost, PanMost);
        }

        /// <summary>Where one shared bed comes from: the middle of what feeds it, by how loud each is. One bed cannot
        /// be on both sides at once, so with sources left and right it stays between them.</summary>
        struct BedPlace
        {
            Vector3 sum, at;
            float weight, pan;
            bool known;
            public void Begin() { sum = Vector3.zero; weight = 0f; }
            public void Add(Vector3 pos, float w) { if (w > 0f) { sum += pos * w; weight += w; } }
            /// <summary>Nothing feeding it: the last place stands while the bed fades out.</summary>
            public void End() { if (weight > 1e-5f) { at = sum / weight; known = true; } }
            /// <summary>Follows the camera each frame between scans; a jump of the middle is eased over.</summary>
            public void Apply(AudioDirector d, AudioSource s, float dt, float width = 1f, float most = PanMost)
            {
                if (s == null || !known) return;
                float want = Mathf.Clamp(d.PanOf(at) * width, -most, most);
                pan = s.volume < 0.002f ? want : Mathf.Lerp(pan, want, 1f - Mathf.Exp(-dt * 8f));
                s.panStereo = pan;
            }
        }
        BedPlace waterPlace, firePlace, hoverPlace, humPlace, flamerPlace;

        void PanBeds(float dt)
        {
            // Water is judged on a ring round the view, so a lake along one whole side has its middle only a few
            // metres off: widened to be heard there, and never far out, since water lies all round.
            waterPlace.Apply(this, waterSrc, dt, 3f, 0.6f);
            firePlace.Apply(this, fireSrc, dt);
            hoverPlace.Apply(this, hoverSrc, dt);
            humPlace.Apply(this, humSrc, dt);
            flamerPlace.Apply(this, flamerSrc, dt);
        }
    }
}
