// AudioDirector.cs — every sound in a match: effects, ambience and music.
//
// Effects are recordings (Tools/make_audio.py builds Audio/Sfx, SceneAssembler
// hands them over in a SoundBank), several takes per sound picked at random and
// pitched a little, so a volley is not one sample repeated. Explosions, impacts
// and the interface come from Kenney's CC0 packs; the guns are real firearms
// recorded from beside the shooter and again at a distance and mixed into one
// shot (the Mauler's is a 12-gauge pitched down an octave), and a felled tree
// cracks, groans and crashes with a CC0 recording of a tree coming down.
// Anything missing from the bank falls back to the sounds this class
// synthesises at startup, as it did before there were recordings.
//
// RTS mixing is relative to the camera's focus, not a 3D listener: loudness
// falls off with distance from the point being looked at, pan follows screen x,
// and only what the player can see makes a sound.
//
// Everything goes out through a mixer (AudioDirector.Mix.cs): a bus a family, a limiter over all, the music
// and the ambience ducked under the radio, the bells and the chant.
//
// Ambience is looped beds whose levels follow the view: wind (stronger zoomed
// out), water when the view holds a lake, a fire's roar and crackle when plants
// burn nearby, the drive under moving Skimmers, the knock of Diggers at work, and birdsong over green ground that falls silent for a while after
// an explosion nearby.
//
// Music is recorded CC0 tracks from OpenGameArt (Audio/Music, copied there by
// make_audio.py), one mood at a time: calm (piano and strings) when nothing is
// happening, tension (a dark, quiet loop) when armies gather or the enemy is in
// sight, combat (an orchestral battle theme) while fighting is on screen. A mood
// has to hold for a while before the music follows it, and moods crossfade
// slowly; every track plays at one loudness (music.json), well under the effects.
//
// Maulers are not a bed: each of the three loudest in earshot has a voice of its
// own (TankVoice), its engine and its tracks on two looping sources panned to
// where it is, the engine revving with how hard it works and the clatter running
// faster the faster it goes. A bed shared by every tank in view could not say
// where the one coming at you is, or that it has just started to move.
using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using StarForge.Game;
using StarForge.Sim;
using StarForge.World;
using Random = UnityEngine.Random;

namespace StarForge.View
{
    [Serializable]
    public sealed class SoundBank
    {
        public AudioClip[] rifle, cannon, pulse, bolt, boom, bigBoom, rumble, thud, hitMetal, crystal, rock, mine, stomp, shield, build;
        [Tooltip("Built by make_audio.py: a shell landing and a structure going up, with the thump and the rolling report Kenney's crunches have no low end for.")]
        public AudioClip[] blast, blastBig;
        [Tooltip("Built by make_audio.py: a soldier's side arms.")]
        public AudioClip[] pistol, knife, grenade, flashBang, smokePop, machineGun;
        [Tooltip("A tree splitting and groaning as it goes over, its crash as it lands, and a bush flattened under a Mauler.")]
        public AudioClip[] treeFall, treeCrash, crush;
        [Tooltip("Looped beds: the Mauler's engine, its track clatter, and the Skimmer's drive.")]
        public AudioClip engineHeavy, engineTracks, engineHover;
        public AudioClip uiSelect, uiClick, uiMove, uiAttack, uiError, uiDone, uiNotice, uiAlert, uiPromote, uiPlace;
        public AudioClip wind, water, fire;
        public AudioClip[] birds;
        public AudioClip[] musicCalm, musicTension, musicCombat;
        [Tooltip("Each music clip's RMS loudness (music.json), in the same order, so all play at one level.")]
        public float[] rmsCalm, rmsTension, rmsCombat;
        [Tooltip("The Mech's, built by make_audio.py --mech: footfalls, leg hydraulics, its guns, the comms chirp.")]
        public AudioClip[] mechStep, mechServo, mechAutocannon, mechGatling, mechMissile, mechMortar, mechLaser, mechRailgun, mechRadio;
        [Tooltip("The Mech coming down from orbit, landing; the flamer's roar and the reactor's hum (loops).")]
        public AudioClip mechDrop, mechLand, mechFlamer, mechHum;
        [Tooltip("Night maps (World/GameWorld.Night): the great bell at vespers, a hand bell at lauds, the chant (with its own fades) at the Quenching's darkening. Built by make_audio.py --bells.")]
        public AudioClip bellVespers, bellHand, chant;
    }

    // Statics reset at every play entry and exit (domain reload off).
    [AutoStaticsCleanup]
    public sealed partial class AudioDirector : MonoBehaviour
    {
        public GameWorld world;
        public PlayerController player;
        public RTSCamera rig;
        public SoundBank bank = new SoundBank();
        [Range(0f, 1f)] public float masterVolume = 0.7f;
        [Range(0f, 0.2f), Tooltip("The RMS level every music track is played at (before the master volume): low, under the effects.")]
        public float musicLoudness = 0.05f;
        /// <summary>The player's music slider (Settings > Audio), on top of the master volume.</summary>
        [System.NonSerialized] public float musicVolume = 1f;

        /// <summary>Saved by the settings menu, read back here at every scene start. Absent keys
        /// leave the scene's values, so a machine that never opened the menu sounds as before.
        /// Nothing here touches <c>AudioListener.volume</c> (the test runs' mute).</summary>
        public const string MasterKey = "sf_vol_master", MusicKey = "sf_vol_music";

        public enum MenuCue { Hover, Select, Back, Open, Confirm, Error }

        /// <summary>The menus' sounds, on the interface source, scaled by the master volume and <paramref name="gain"/>.</summary>
        public void Menu(MenuCue cue, float gain)
        {
            if (ui == null || gain <= 0f) return;
            switch (cue)
            {
                case MenuCue.Hover: PlayUI(bank.uiClick != null ? bank.uiClick : click, 0.07f * gain, 1.45f); break;
                case MenuCue.Select: PlayUI(bank.uiSelect != null ? bank.uiSelect : click, 0.28f * gain, 1f); break;
                case MenuCue.Back: PlayUI(bank.uiMove != null ? bank.uiMove : click, 0.22f * gain, 0.85f); break;
                case MenuCue.Open: PlayUI(bank.uiNotice != null ? bank.uiNotice : good, 0.18f * gain, 1.1f); break;
                case MenuCue.Confirm: PlayUI(bank.uiDone != null ? bank.uiDone : good, 0.4f * gain, 1f); break;
                default: PlayUI(bank.uiError != null ? bank.uiError : warn, 0.3f * gain, 1f); break;
            }
        }

        const int SR = 44100;
        AudioClip rifle, cannon, pulse, bolt, boom, bigBoom, crystal, click, warn, good, promote, wind;
        readonly List<AudioSource> voices = new List<AudioSource>();
        readonly Dictionary<object, float> lastPlayed = new Dictionary<object, float>();
        AudioSource ui, windSrc, waterSrc, fireSrc, hoverSrc, birdSrc;

        /// <summary>One Mauler heard as itself (see the header).</summary>
        sealed class TankVoice
        {
            public AudioSource engine, tracks;
            public Unit unit;
            public bool wanted;
            public float level, load, speed;
        }
        const int TankVoices = 3;
        readonly TankVoice[] tanks = new TankVoice[TankVoices];
        readonly List<(float score, Unit unit)> tankPick = new List<(float, Unit)>(16);
        [NoAutoStaticsCleanup] static readonly Comparison<(float score, Unit unit)> LoudestFirst = (a, b) => b.score.CompareTo(a.score);
        float nextTankScan;
        // Music: two sources crossfading; the mood playing and the one asked for.
        readonly AudioSource[] music = new AudioSource[2];
        readonly float[] musicGain = new float[2];
        readonly int[] musicMood = { -1, -1 };
        int front = -1, mood = -1, wantMood, lastCalm = -1;
        float moodSince, fade;
        readonly float[] moodLevel = new float[3];
        int next;
        float underAttackT = -99f;
        uint noiseState = 0x12345678;
        float combatHeat, birdsQuietUntil, nextBird, nextMine, nextScan, fireAlertT = -99f;
        float waterNear, fireNear, hoverMoving, enemiesInSight;
        // The Mechs: their reactor hum, the flamer's roar, sounds held back a moment.
        AudioSource humSrc, flamerSrc;
        float humNear, flamerNear;
        struct Pending { public float at; public Vector3 pos; public AudioClip clip; public float volume, pitch; }
        readonly List<Pending> pending = new List<Pending>(8);
        // A dying Mech's reactor running away: the hum pitched up into a scream until the core goes (MechWreck's beats).
        AudioSource coreSrc;
        float coreFrom = -1f, coreTo = -1f;
        Vector3 corePos;
        /// <summary>For trials (MechDeathLook): queued sounds played so far, and the reactor scream's pitch now (0 silent).</summary>
        public static int LaterPlayed;
        public static float CoreWhinePitch { get; private set; }

        void Awake()
        {
            if (world == null) world = FindAnyObjectByType<GameWorld>();
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (rig == null) rig = FindAnyObjectByType<RTSCamera>();
            masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterKey, masterVolume));
            musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 1f));
            LoadMixer();
            Synthesize();
            for (int i = 0; i < 24; i++) voices.Add(NewSource(Bus.Effects));
            ui = NewSource(Bus.Interface);
            comms = NewSource(Bus.Voices);
            windSrc = Loop(bank.wind != null ? bank.wind : wind, Bus.Ambience);
            waterSrc = Loop(bank.water, Bus.Ambience);
            fireSrc = Loop(bank.fire, Bus.Ambience);
            for (int i = 0; i < TankVoices; i++)
                tanks[i] = new TankVoice { engine = Loop(bank.engineHeavy), tracks = Loop(bank.engineTracks) };
            hoverSrc = Loop(bank.engineHover);
            humSrc = Loop(bank.mechHum);
            coreSrc = Loop(bank.mechHum);
            flamerSrc = Loop(bank.mechFlamer);
            birdSrc = NewSource(Bus.Ambience);
            StartMusic();
        }

        AudioSource Loop(AudioClip clip, Bus bus = Bus.Effects)
        {
            if (clip == null) return null;
            var s = NewSource(bus);
            s.clip = clip;
            s.loop = true;
            s.volume = 0f;
            // Start each bed somewhere different in its loop, so they never line up.
            s.timeSamples = Random.Range(0, Mathf.Max(1, clip.samples - 1));
            s.Play();
            return s;
        }

        void StartMusic()
        {
            for (int i = 0; i < 2; i++)
            {
                var src = music[i] = NewSource(Bus.Music);
                src.volume = 0f;
            }
        }

        /// <summary>How much each mood is playing now (calm, tension, combat), 0..1; for the benchmark report.</summary>
        public Vector3 MusicLevels => new Vector3(moodLevel[0], moodLevel[1], moodLevel[2]);

        void OnEnable()
        {
            if (world != null) world.Event += OnEvent;
            if (player != null)
            {
                player.OrderMarker += OnOrder;
                player.SelectionChanged += OnSelect;
            }
            MechView.Footfall += OnFootfall;
        }

        void OnDisable()
        {
            if (world != null) world.Event -= OnEvent;
            if (player != null)
            {
                player.OrderMarker -= OnOrder;
                player.SelectionChanged -= OnSelect;
            }
            MechView.Footfall -= OnFootfall;
        }

        /// <summary>A Mech's foot coming down: the ground taking a building's weight and,
        /// now and then, the hydraulics in the leg.</summary>
        void OnFootfall(Unit u, Vector3 at, float weight)
        {
            if (u == null || !(u.visibleToPlayer || MatchSettings.spectate || u.team == (player != null ? player.team : 0))) return;
            PlayAt(at, bank.mechStep, 0.30f + 0.35f * weight, 0.06f);
            if (Random.value < 0.45f) PlayAt(at + Vector3.up * 3f, bank.mechServo, 0.18f, 0.2f);
        }

        // ------------------------------------------------------------ events
        void OnSelect() => PlayUI(bank.uiSelect != null ? bank.uiSelect : click, 0.3f, bank.uiSelect != null ? 1f : 1.25f);

        void OnOrder(Vector3 pos, int kind)
        {
            if (kind == 1) PlayUI(bank.uiAttack != null ? bank.uiAttack : click, 0.35f, bank.uiAttack != null ? 1f : 0.8f);
            else if (kind == 3) PlayUI(bank.uiPlace != null ? bank.uiPlace : click, 0.4f, 1f);
            else PlayUI(bank.uiMove != null ? bank.uiMove : click, 0.35f, 1f);
        }

        float oreRingQuietUntil;

        void OnEvent(GameEvent e)
        {
            int me = player != null ? player.team : 0;
            switch (e.kind)
            {
                case GameEventKind.Fire when e.type == UnitType.Mech:
                    if (!Seen(e.pos)) return;
                    Heat(e.pos, 0.1f);
                    if (e.projectileKind == 4) PlayAt(e.pos, bank.mechAutocannon, 0.62f, 0.08f, cannon);
                    else if (e.projectileKind == 5) PlayAt(e.pos, bank.mechMissile, 0.45f, 0.07f, pulse);
                    else if (e.projectileKind == 6) { PlayAt(e.pos, bank.mechMortar, 0.9f, 0.2f, cannon); PlayAt(e.pos, bank.thud, 0.4f, 0.2f); }
                    break;
                case GameEventKind.Beam:
                    if (!Seen(e.pos) && !Seen(e.end)) return;
                    Heat(e.pos, 0.05f);
                    switch ((MechWeapon)e.projectileKind)
                    {
                        // The rotary cannon's bursts are 0.6 s of rounds: one covers a volley.
                        case MechWeapon.Gatling: PlayAt(e.pos, bank.mechGatling, 0.5f, 0.52f, rifle); break;
                        case MechWeapon.Laser: PlayAt(e.pos, bank.mechLaser, 0.62f, 0.12f, bolt); break;
                        case MechWeapon.Railgun: PlayAt(e.pos, bank.mechRailgun, 1f, 0.3f, cannon); PlayAt(e.end, bank.hitMetal, 0.3f, 0.1f); break;
                    }
                    break;
                case GameEventKind.AnimalBite:
                    if (!Seen(e.pos)) return;
                    PlayAt(e.pos, bank.stomp, 0.3f, 0.2f);
                    break;
                case GameEventKind.MechInbound:
                    if (e.team != me && !Seen(e.pos)) return;
                    // The roar and the retro-rockets, timed so the braking burns come just
                    // before it strikes the ground.
                    if (bank.mechDrop != null)
                        pending.Add(new Pending { at = Time.time + GameWorld.MechInboundLead - 5.3f, pos = e.pos, clip = bank.mechDrop, volume = 0.8f });
                    break;
                case GameEventKind.MechLanded:
                    if (!Seen(e.pos)) return;
                    Heat(e.pos, 0.5f);
                    QuietBirds(e.pos);
                    PlayAt(e.pos, bank.mechLand, 1f, 0.3f, bigBoom);
                    PlayAt(e.pos, bank.rumble, 0.6f, 0.3f);
                    break;
                case GameEventKind.MechAdvice when e.team == me:
                    // A repeat the player has already heard makes no sound; the Mech's flavour a softer one.
                    if (!e.repeat) PlayRadio(e.advice == MechAdviceKind.Morale ? 0.2f : 0.5f);
                    break;
                case GameEventKind.Quenching:
                    NightBell(e.index);
                    break;
                case GameEventKind.SquadReport when e.team == me:
                    PlayRadio(0.3f);
                    break;
                case GameEventKind.UpgradeComplete when e.team == me:
                case GameEventKind.ArmyUpgradeComplete when e.team == me:
                    PlayUI(bank.uiPromote != null ? bank.uiPromote : promote, 0.5f, 1f);
                    break;
                case GameEventKind.Impact when e.projectileKind == GameWorld.ProjFrag:
                    if (!Seen(e.pos)) return;
                    Heat(e.pos, 0.12f);
                    PlayAt(e.pos, bank.grenade != null && bank.grenade.Length > 0 ? bank.grenade : bank.blast, 0.62f, 0.05f, boom);
                    QuietBirds(e.pos);
                    break;
                case GameEventKind.Impact when e.projectileKind == GameWorld.ProjFlash:
                    if (!Seen(e.pos)) return;
                    PlayAt(e.pos, bank.flashBang != null && bank.flashBang.Length > 0 ? bank.flashBang : bank.boom, 0.7f, 0.05f, boom);
                    QuietBirds(e.pos);
                    break;
                case GameEventKind.Impact when e.projectileKind == GameWorld.ProjSmoke:
                    if (!Seen(e.pos)) return;
                    PlayAt(e.pos, bank.smokePop != null && bank.smokePop.Length > 0 ? bank.smokePop : bank.thud, 0.4f, 0.05f);
                    break;
                case GameEventKind.Impact when (e.projectileKind >= 5 && e.projectileKind <= 7) || e.projectileKind == GameWorld.ProjLob || e.projectileKind == GameWorld.ProjRocket:
                    if (!Seen(e.pos)) return;
                    Heat(e.pos, 0.2f);
                    if (e.projectileKind == 5) PlayAt(e.pos, bank.boom, 0.4f, 0.06f, boom);
                    else PlayAt(e.pos, bank.blast != null && bank.blast.Length > 0 ? bank.blast : bank.boom, e.projectileKind == 6 ? 0.8f : 0.5f, 0.06f, boom);
                    QuietBirds(e.pos);
                    break;
                case GameEventKind.Fire:
                    if (!Seen(e.pos)) return;
                    Heat(e.pos, 0.06f);
                    switch (e.projectileKind)
                    {
                        case 1:
                            PlayAt(e.pos, bank.cannon, 0.92f, 0.06f, cannon);
                            PlayAt(e.pos, bank.thud, 0.42f, 0.06f);
                            break;
                        // The wider roster borrows the Mech's guns' recordings, quieter for smaller arms.
                        case 4: PlayAt(e.pos, bank.mechAutocannon, 0.42f, 0.08f, cannon); break;
                        case 5: PlayAt(e.pos, bank.mechMissile, 0.36f, 0.07f, pulse); break;
                        case GameWorld.ProjLob: PlayAt(e.pos, bank.mechMortar, 0.45f, 0.15f, cannon); PlayAt(e.pos, bank.thud, 0.2f, 0.15f); break;
                        case GameWorld.ProjSniper: PlayAt(e.pos, bank.rifle, 0.62f, 0.02f, rifle); PlayAt(e.pos, bank.thud, 0.15f, 0.05f); break;
                        case GameWorld.ProjAP: PlayAt(e.pos, bank.cannon, 0.7f, 0.08f, cannon); break;
                        case GameWorld.ProjPistol: PlayAt(e.pos, bank.pistol != null && bank.pistol.Length > 0 ? bank.pistol : bank.rifle, 0.3f, 0.02f, rifle); break;
                        case GameWorld.ProjMG: PlayAt(e.pos, bank.machineGun != null && bank.machineGun.Length > 0 ? bank.machineGun : bank.rifle, 0.42f, 0.02f, rifle); break;
                        case GameWorld.ProjKnife: PlayAt(e.pos, bank.knife != null && bank.knife.Length > 0 ? bank.knife : bank.thud, 0.35f, 0.05f); break;
                        case GameWorld.ProjFrag:
                        case GameWorld.ProjSmoke:
                        case GameWorld.ProjFlash: break;
                        case GameWorld.ProjAcid: PlayAt(e.pos, bank.pulse, 0.18f, 0.12f, pulse); break;
                        case GameWorld.ProjClaw:
                            if (e.type == UnitType.Gorehorn) { PlayAt(e.pos, bank.stomp, 0.55f, 0.15f); PlayAt(e.pos, bank.thud, 0.35f, 0.15f); }
                            else PlayAt(e.pos, bank.stomp, 0.12f, 0.2f);
                            break;
                        case GameWorld.ProjRocket: PlayAt(e.pos, bank.mechMissile, 0.42f, 0.07f, pulse); break;
                        case GameWorld.ProjGlaive: PlayAt(e.pos, bank.bolt, 0.2f, 0.1f, bolt); break;
                        case 2: PlayAt(e.pos, bank.pulse, 0.3f, 0.03f, pulse); break;
                        case 3: PlayAt(e.pos, bank.bolt, 0.4f, 0.04f, bolt); break;
                        // A rifle at 0.22 was lost once tanks and shells got their weight:
                        // the shot was playing, under everything else.
                        default: PlayAt(e.pos, bank.rifle, e.type == UnitType.Worker ? 0.16f : 0.40f, 0.025f, rifle); break;
                    }
                    break;
                // A machine gun's round in the dirt (FXDirector.MGImpact): dust, no ping.
                case GameEventKind.Impact when e.projectileKind == GameWorld.ProjMG && e.scale < 0.4f:
                    break;
                case GameEventKind.Impact:
                    if (!Seen(e.pos)) return;
                    Heat(e.pos, e.scale > 1f ? 0.25f : 0.03f);
                    if (e.scale > 1f)
                    {
                        // The built blast if make_audio.py has run, Kenney's crunch if not.
                        PlayAt(e.pos, bank.blast != null && bank.blast.Length > 0 ? bank.blast : bank.boom, 0.62f, 0.05f, boom);
                        QuietBirds(e.pos);
                    }
                    else PlayAt(e.pos, bank.hitMetal, 0.09f, 0.07f);
                    break;
                case GameEventKind.OreStruck:
                    // Quenchstone rings when struck (GameWorld.Ore); a burst of rounds is not a burst of chimes.
                    if (!Seen(e.pos) || Time.time < oreRingQuietUntil) return;
                    oreRingQuietUntil = Time.time + 0.12f;
                    PlayAt(e.pos, bank.crystal, Mathf.Clamp(0.14f + 0.06f * e.scale, 0.14f, 0.4f), 0.18f, crystal);
                    break;
                case GameEventKind.OreBurst:
                    if (!Seen(e.pos)) return;
                    Heat(e.pos, 0.3f);
                    QuietBirds(e.pos);
                    PlayAt(e.pos, bank.grenade != null && bank.grenade.Length > 0 ? bank.grenade : bank.blast, 0.55f, 0.08f, boom);
                    PlayAt(e.pos, bank.crystal, 0.7f, 0.12f, crystal);
                    break;
                case GameEventKind.Death:
                    // A Mech staged by its wreck (shown at its fall: the spotted flag outlives the fog cell) plays.
                    if (!Seen(e.pos) && !(e.type == UnitType.Mech && MechWreck.Staged(e.unit))) return;
                    Heat(e.pos, 0.4f);
                    QuietBirds(e.pos);
                    if (e.type == UnitType.Ore) { PlayAt(e.pos, bank.crystal, 0.6f, 0.1f); PlayAt(e.pos, crystal, 0.35f, 0.1f); }
                    else if (e.type == UnitType.Boulder) { PlayAt(e.pos, bank.rock, 0.55f, 0.05f, boom); PlayAt(e.pos, bank.stomp, 0.3f, 0.05f); }
                    // A rifleman does not blow up: the round rings off his armour and he
                    // goes down (the wreck, UnitWreck, is him falling).
                    else if (e.type == UnitType.Trooper || e.unit != null && e.unit.def.upgradeClass == UnitClass.Infantry)
                        { PlayAt(e.pos, bank.hitMetal, 0.28f, 0.05f); PlayAt(e.pos, bank.stomp, 0.22f, 0.08f); }
                    // A creature goes down with a thud, not a bang.
                    else if (e.unit != null && e.unit.def.organic) { PlayAt(e.pos, bank.stomp, 0.3f, 0.1f); PlayAt(e.pos, bank.thud, 0.2f, 0.1f); }
                    else if (e.type == UnitType.Mech)
                    {
                        if (MechWreck.Staged(e.unit)) MechDeathSounds(e);
                        else
                        {
                            // The reactor: the loudest thing in a match.
                            PlayAt(e.pos, bank.blastBig != null && bank.blastBig.Length > 0 ? bank.blastBig : bank.bigBoom, 1f, 0.2f, bigBoom);
                            PlayAt(e.pos, bank.rumble, 0.9f, 0.2f);
                            PlayAt(e.pos, bank.mechLand, 0.7f, 0.2f);
                        }
                    }
                    else if (e.unit != null && e.unit.def.building)
                    {
                        PlayAt(e.pos, bank.blastBig != null && bank.blastBig.Length > 0 ? bank.blastBig : bank.bigBoom, 1f, 0.2f, bigBoom);
                        PlayAt(e.pos, bank.rumble, 0.7f, 0.2f);
                    }
                    else
                    {
                        bool heavy = e.type == UnitType.Mauler || e.unit != null && e.unit.def.heavyArmour;
                        PlayAt(e.pos, heavy && bank.blast != null && bank.blast.Length > 0 ? bank.blast : bank.boom,
                               heavy ? 0.8f : 0.65f, 0.05f, boom);
                        if (heavy) PlayAt(e.pos, bank.thud, 0.6f, 0.1f);
                    }
                    break;
                case GameEventKind.PlantFelled:
                {
                    // The trunk splitting and the tree groaning as it goes over -- or,
                    // for a bush under a Mauler, just the rush of leaves.
                    if (!Seen(e.pos)) return;
                    var veg = world.Plants;
                    bool bush = veg != null && e.index >= 0 && e.index < veg.plants.Length && veg.KindOf(e.index).bush;
                    if (bush) PlayAt(e.pos, bank.crush, 0.3f, 0.1f);
                    else PlayAt(e.pos, bank.treeFall, 0.45f * Mathf.Clamp(e.scale, 0.7f, 1.3f), 0.12f);
                    break;
                }
                case GameEventKind.PlantCrushed:
                    // A fallen trunk splitting under a Mauler's tracks.
                    if (Seen(e.pos)) PlayAt(e.pos, bank.crush, 0.4f, 0.2f);
                    break;
                case GameEventKind.PlantLanded:
                    // And the crash as it lands, quieter than any explosion.
                    if (Seen(e.pos)) PlayAt(e.pos, bank.treeCrash, 0.5f * Mathf.Clamp(e.scale, 0.7f, 1.3f), 0.15f, boom);
                    break;
                case GameEventKind.StructurePlaced when e.team == me:
                    PlayAt(e.pos, bank.build, 0.25f, 0.5f);
                    break;
                case GameEventKind.UnderAttack when e.team == me:
                    if (Time.unscaledTime - underAttackT > 10f) { underAttackT = Time.unscaledTime; PlayUI(bank.uiAlert != null ? bank.uiAlert : warn, 0.6f, 1f); }
                    break;
                case GameEventKind.Desertion when e.team == me:
                    PlayUI(bank.uiAlert != null ? bank.uiAlert : warn, 0.6f, 1f);
                    break;
                case GameEventKind.StructureComplete when e.team == me:
                    PlayUI(bank.uiDone != null ? bank.uiDone : good, 0.5f, 1f);
                    break;
                case GameEventKind.StructureIgnited when e.team == me:
                    if (Time.unscaledTime - fireAlertT > 10f) { fireAlertT = Time.unscaledTime; PlayUI(bank.uiAlert != null ? bank.uiAlert : warn, 0.45f, 1f); }
                    break;
                case GameEventKind.Notice when e.team == me:
                    PlayUI(bank.uiNotice != null ? bank.uiNotice : good, 0.45f, 1f);
                    break;
                case GameEventKind.Promoted when e.team == me:
                    PlayUI(bank.uiPromote != null ? bank.uiPromote : promote, 0.5f, 1f);
                    break;
                case GameEventKind.Refused when e.team == me:
                    PlayUI(bank.uiError != null ? bank.uiError : warn, 0.4f, bank.uiError != null ? 1f : 1.4f);
                    break;
            }
        }

        bool Seen(Vector3 p) => MatchSettings.spectate || world.Visible(player != null ? player.team : 0, new Vector2(p.x, p.z));

        float Attenuation(Vector3 pos)
        {
            if (rig == null) return 0f;
            float dist = Vector2.Distance(rig.Focus, new Vector2(pos.x, pos.z));
            float att = Mathf.Clamp01(1f - dist / 160f);
            return att * att;
        }

        /// <summary>Fighting the player can hear warms the music; far from the view it counts less.</summary>
        void Heat(Vector3 pos, float amount) => combatHeat = Mathf.Min(3f, combatHeat + amount * (0.35f + 0.65f * Attenuation(pos)));

        void QuietBirds(Vector3 pos)
        {
            if (Attenuation(pos) > 0.15f) birdsQuietUntil = Time.unscaledTime + Random.Range(18f, 30f);
        }

        void PlayAt(Vector3 pos, AudioClip[] takes, float volume, float minGap, AudioClip fallback = null)
        {
            if (takes != null && takes.Length > 0) PlayAt(pos, takes[Random.Range(0, takes.Length)], volume, minGap, (object)takes);
            else if (fallback != null) PlayAt(pos, fallback, volume, minGap);
        }

        void PlayAt(Vector3 pos, AudioClip clip, float volume, float minGap) => PlayAt(pos, clip, volume, minGap, (object)clip);

        /// <summary>A Mech's death as MechWreck and FXDirector stage it (the same beats, from its id): the breach, the
        /// reactor running away into a scream with a crack at each cook-off, then the core -- the deepest boom of the
        /// match, its rolling tail, the wreck coming down -- and the ammunition still going. Queued now, played by the clock.</summary>
        void MechDeathSounds(GameEvent e)
        {
            int id = e.unit.id;
            float now = Time.time, core = MechWreck.CoreAt(id);
            PlayAt(e.pos, Take(bank.blast, bank.boom) ?? boom, 0.9f, 0f);
            PlayAt(e.pos, bank.hitMetal, 0.6f, 0f);
            coreFrom = now; coreTo = now + core; corePos = e.pos;
            for (int k = 0; k < MechWreck.CookOffs; k++) Later(now + MechWreck.CookOffAt(id, k), e.pos, Take(bank.boom, bank.blast) ?? boom, 0.55f, 0f);
            Later(now + core, e.pos, Take(bank.blastBig, bank.bigBoom) ?? bigBoom, 1f, 0.78f);
            Later(now + core + 0.03f, e.pos, Take(bank.bigBoom, bank.blastBig) ?? bigBoom, 0.9f, 0.62f);
            Later(now + core + 0.15f, e.pos, Take(bank.rumble, null), 1f, 0.75f);
            Later(now + core + 1.0f, e.pos, Take(bank.rumble, null), 0.75f, 0.58f);
            Later(now + core + 1.6f, e.pos, bank.mechLand, 0.75f, 0.85f);
            Later(now + core + 2.1f, e.pos, Take(bank.crush, bank.thud), 0.6f, 0f);
            for (int k = 0; k < MechWreck.Afters; k++) Later(now + MechWreck.AfterAt(id, k), e.pos, Take(bank.blast, bank.boom) ?? boom, 0.5f, 0f);
        }

        static AudioClip Take(AudioClip[] a, AudioClip[] b) =>
            a != null && a.Length > 0 ? a[Random.Range(0, a.Length)] : b != null && b.Length > 0 ? b[Random.Range(0, b.Length)] : null;

        void Later(float at, Vector3 pos, AudioClip clip, float volume, float pitch)
        {
            if (clip != null && pending.Count < 48) pending.Add(new Pending { at = at, pos = pos, clip = clip, volume = volume, pitch = pitch });
        }

        /// <summary>The dying reactor's scream, rising until the core goes, cut as it does.</summary>
        void CoreWhine(float dt, bool paused)
        {
            if (coreSrc == null) return;
            float now = Time.time;
            if (paused || coreFrom < 0f || now < coreFrom || now >= coreTo) { Fade(coreSrc, 0f, dt, 12f); CoreWhinePitch = 0f; return; }
            float x = (now - coreFrom) / Mathf.Max(0.1f, coreTo - coreFrom);
            coreSrc.pitch = Mathf.Lerp(0.9f, 2.7f, x * x);
            coreSrc.volume = (0.3f + 0.7f * x) * Attenuation(corePos) * masterVolume;
            coreSrc.panStereo = PanOf(corePos);
            CoreWhinePitch = coreSrc.pitch;
        }

        void PlayAt(Vector3 pos, AudioClip clip, float volume, float minGap, object key, float pitch = 0f)
        {
            if (clip == null || rig == null || rig.cam == null) return;
            if (lastPlayed.TryGetValue(key, out float t) && Time.unscaledTime - t < minGap) return;
            float att = Attenuation(pos);
            if (att < 0.02f) return;
            lastPlayed[key] = Time.unscaledTime;
            var s = FreeVoice();
            s.clip = clip;
            s.volume = volume * att * masterVolume;
            s.pitch = pitch > 0f ? pitch * Random.Range(0.97f, 1.03f) : Random.Range(0.92f, 1.08f);
            s.panStereo = PanOf(pos);
            s.Play();
        }

        /// <summary>A voice for a new one-shot: an idle one if there is any, and only if
        /// every voice is busy, the one nearest its end. Handing them out in strict
        /// rotation cut shells' and bursts' rolling tails short whenever a volley of rifle
        /// fire came through, and cut rifle shots off in turn.</summary>
        AudioSource FreeVoice()
        {
            int n = voices.Count;
            for (int k = 0; k < n; k++)
            {
                var v = voices[(next + k) % n];
                if (!v.isPlaying) { next = (next + k + 1) % n; return v; }
            }
            AudioSource best = voices[next];
            float left = float.MaxValue;
            foreach (var v in voices)
            {
                if (v.clip == null) return v;
                float remaining = (v.clip.length - v.time) / Mathf.Max(0.01f, v.pitch);
                if (remaining < left) { left = remaining; best = v; }
            }
            return best;
        }

        /// <summary>Night maps only (day maps ring nothing): the great bell at vespers; in a Quenching one
        /// stroke and the chant at the darkening, a hand bell at lauds. Silent until Build step 4 wires them.</summary>
        AudioSource bellSrc, chantSrc;
        /// <summary>The chant's level against the master volume: the Quenching's 0.35, the liturgy's 0.3.</summary>
        float chantLevel = 0.35f;

        /// <summary>Every frame: the chant follows the master volume, pauses with the game and stops at the match's end.</summary>
        void NightAudioTick(bool paused)
        {
            if (chantSrc == null || chantSrc.clip == null) return;
            if (world != null && world.winner >= 0) { if (chantSrc.isPlaying) chantSrc.Stop(); return; }
            if (paused) { if (chantSrc.isPlaying) chantSrc.Pause(); return; }
            chantSrc.UnPause();
            chantSrc.volume = chantLevel * masterVolume;
        }
        void NightBell(int phase)
        {
            if (bank == null) return;
            // Sources of their own: a bell's pitch is not the UI one-shots' to share, and the chant can be stopped.
            if (bellSrc == null) bellSrc = NewSource(Bus.Liturgy);
            if (chantSrc == null) chantSrc = NewSource(Bus.Liturgy);
            if (phase == 0) { if (bank.bellVespers != null) { bellSrc.pitch = 1f; Toll(bank.bellVespers, 0.55f); } }
            else if (phase == 1)
            {
                if (bank.bellVespers != null) { bellSrc.pitch = 0.94f; Toll(bank.bellVespers, 0.4f); }
                if (bank.chant != null) { chantLevel = 0.35f; chantSrc.clip = bank.chant; chantSrc.volume = chantLevel * masterVolume; chantSrc.Play(); }   // its own fades are in the clip
            }
            else if (phase == 3)
            {
                // The Taking of the Light (a night map's Great Liturgy): a hand bell as the lamps go out, the chant.
                if (bank.bellHand != null) { bellSrc.pitch = 0.97f; Toll(bank.bellHand, 0.35f); }
                if (bank.chant != null) { chantLevel = 0.3f; chantSrc.clip = bank.chant; chantSrc.volume = chantLevel * masterVolume; chantSrc.Play(); }
            }
            else if (phase == 2)
            {
                if (chantSrc.isPlaying) chantSrc.Stop();
                if (bank.bellHand != null) { bellSrc.pitch = 1f; Toll(bank.bellHand, 0.5f); }
            }
        }

        void Toll(AudioClip clip, float volume)
        {
            bellSrc.PlayOneShot(clip, volume * masterVolume);
            DuckForBell(clip, bellSrc.pitch);
        }

        void PlayUI(AudioClip clip, float volume, float pitch)
        {
            if (clip == null) return;
            ui.pitch = pitch;
            ui.PlayOneShot(clip, volume * masterVolume);
        }

        // ------------------------------------------------------------ ambience and music
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool paused = Time.timeScale < 0.01f;
            NightAudioTick(paused);
            combatHeat = Mathf.Max(0f, combatHeat * Mathf.Exp(-dt / 7f) - dt * 0.01f);
            if (Time.unscaledTime >= nextScan) { nextScan = Time.unscaledTime + 0.25f; ScanView(); }

            PanBeds(dt);   // before the fades: a bed still silent starts at its place instead of sliding there

            float zoom = rig != null ? Mathf.InverseLerp(rig.minDistance, rig.maxDistance, rig.distance) : 0.5f;
            Fade(windSrc, (0.1f + 0.14f * zoom) * masterVolume, dt, 1.5f);
            Fade(waterSrc, 0.3f * waterNear * (1f - 0.5f * zoom) * masterVolume, dt, 1.5f);
            Fade(fireSrc, 0.55f * Mathf.Clamp01(fireNear) * (1f - 0.35f * Far) * masterVolume, dt, 2.5f);
            Tanks(dt, paused);
            Fade(hoverSrc, (paused ? 0f : 0.12f * Mathf.Clamp01(hoverMoving)) * masterVolume, dt, 3f);
            Fade(humSrc, (paused ? 0f : 0.22f * Mathf.Clamp01(humNear)) * masterVolume, dt, 2f);
            Fade(flamerSrc, (paused ? 0f : 0.5f * Mathf.Clamp01(flamerNear)) * masterVolume, dt, 6f);
            for (int i = pending.Count - 1; i >= 0; i--)
                if (Time.time >= pending[i].at) { var p = pending[i]; PlayAt(p.pos, p.clip, p.volume, 0f, (object)p.clip, p.pitch); pending.RemoveAt(i); LaterPlayed++; }
            CoreWhine(dt, paused);
            Birds();
            Mining();
            Music(dt);
            MixTick(dt);
        }

        /// <summary>Give the loudest Maulers in earshot a voice each and drive it: the
        /// engine idles low and quiet, and climbs in pitch and level with the load -- a
        /// standing start, a hill, a boulder being shouldered aside -- while the tracks
        /// come in with the speed and clatter faster the faster it goes.</summary>
        void Tanks(float dt, bool paused)
        {
            if (tanks[0] == null || world == null || rig == null) return;
            if (Time.unscaledTime >= nextTankScan)
            {
                nextTankScan = Time.unscaledTime + 0.2f;
                tankPick.Clear();
                foreach (var u in world.units)
                {
                    bool tracked = u != null && u.mech != null && u.mech.design != null && u.mech.design.locomotion == MechLocomotion.Tracks && u.mech.Landed;
                    if (u == null || u.dying || (u.Type != UnitType.Mauler && !tracked) || !u.Complete) continue;
                    if (!(u.visibleToPlayer || MatchSettings.spectate)) continue;
                    float att = Attenuation(u.Ground);
                    if (att < 0.03f) continue;
                    float spd = u.agent != null && u.agent.enabled ? u.agent.velocity.magnitude : 0f;
                    tankPick.Add((att * (tracked ? 1.5f : 1f) * (0.35f + Mathf.Clamp01(spd / Mathf.Max(1f, u.Speed))), u));
                }
                tankPick.Sort(LoudestFirst);
                int keep = Mathf.Min(TankVoices, tankPick.Count);
                foreach (var v in tanks) v.wanted = false;
                // Tanks that already have a voice keep it, so a voice is not torn
                // off one tank and put on another every time the order shuffles.
                for (int k = 0; k < keep; k++)
                    foreach (var v in tanks)
                        if (v.unit == tankPick[k].unit) { v.wanted = true; break; }
                for (int k = 0; k < keep; k++)
                {
                    var u = tankPick[k].unit;
                    bool has = false;
                    foreach (var v in tanks) if (v.unit == u) { has = true; break; }
                    if (has) continue;
                    // A voice that has faded out is free for the next tank.
                    foreach (var v in tanks)
                        if (!v.wanted && v.level < 0.02f) { v.unit = u; v.wanted = true; v.load = 0f; v.speed = 0f; break; }
                }
            }

            foreach (var v in tanks)
            {
                if (v.engine == null) continue;
                var u = v.unit;
                float want = 0f, load = 0f, thr = 0f, pan = 0f;
                if (v.wanted && Unit.Live(u) && !paused)
                {
                    var at = u.Ground;
                    want = Attenuation(at);
                    float spd = u.agent != null && u.agent.enabled ? u.agent.velocity.magnitude : 0f;
                    thr = Mathf.Clamp01(spd / Mathf.Max(1f, u.Speed));
                    // Full engine and no speed is a tank pushing something out of its way.
                    load = u.Moving && thr < 0.25f ? 0.9f : thr;
                    pan = PanOf(at);
                }
                v.level = Mathf.MoveTowards(v.level, want, dt * 1.6f);
                // The engine takes a moment to spool up and down; the tracks follow the
                // hull's actual speed more closely.
                v.load = Mathf.Lerp(v.load, load, 1f - Mathf.Exp(-dt * 2.2f));
                v.speed = Mathf.Lerp(v.speed, thr, 1f - Mathf.Exp(-dt * 4f));
                v.engine.volume = v.level * (0.12f + 0.34f * v.load) * masterVolume;
                v.engine.pitch = 0.80f + 0.34f * v.load;
                v.engine.panStereo = pan;
                if (v.tracks != null)
                {
                    v.tracks.volume = v.level * 0.36f * Mathf.Clamp01(v.speed * 1.5f) * masterVolume;
                    v.tracks.pitch = 0.68f + 0.55f * v.speed;
                    v.tracks.panStereo = pan;
                }
                if (!v.wanted && v.level < 0.005f) v.unit = null;
                // A tank voice nobody is using is paused, not left playing at zero: Unity
                // mixes 32 voices, and six silent loops held six of them.
                bool live = v.unit != null || v.level > 0.005f;
                if (!live && v.engine.isPlaying) { v.engine.Pause(); if (v.tracks != null) v.tracks.Pause(); }
                else if (live && !v.engine.isPlaying) { v.engine.UnPause(); if (v.tracks != null) v.tracks.UnPause(); }
            }
        }

        static void Fade(AudioSource s, float target, float dt, float rate)
        {
            if (s != null) s.volume = Mathf.MoveTowards(s.volume, target, dt * rate * Mathf.Max(0.05f, Mathf.Abs(target - s.volume) + 0.05f));
        }

        void ScanView()
        {
            if (world == null || rig == null) return;
            var map = world.Map;
            Vector2 f = rig.Focus;
            // Water: the share of a ring of points round the view that is lake.
            int wet = 0, n = 0;
            waterPlace.Begin(); firePlace.Begin(); hoverPlace.Begin(); humPlace.Begin(); flamerPlace.Begin();
            for (int r = 1; r <= 3; r++)
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.PI / 4f;
                    var p = f + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 9f;
                    if (!map.InBounds(p)) continue;
                    n++;
                    if (map.WaterDepth(p) > 0.05f) { wet++; waterPlace.Add(map.Ground(p), 1f); }
                }
            waterNear = n > 0 ? Mathf.Clamp01(wet / (float)n * 2.5f) : 0f;

            fireNear = 0f;
            var veg = world.Plants;
            if (veg != null)
                foreach (int i in veg.burning)
                {
                    var p = veg.plants[i].pos;
                    if (!Seen(p)) continue;
                    float heat = veg.live[i].fire * Attenuation(p) * 0.6f;
                    fireNear += heat;
                    firePlace.Add(p, heat);
                }
            // A burning structure roars like a stand of trees.
            foreach (var u in world.units)
                if (u != null && !u.dying && u.OnFire && (u.visibleToPlayer || u.team == (player != null ? player.team : 0)))
                {
                    float heat = u.FireHeat * Attenuation(u.Ground) * 1.2f;
                    fireNear += heat;
                    firePlace.Add(u.Ground, heat);
                }

            hoverMoving = enemiesInSight = humNear = flamerNear = 0f;
            int me = player != null ? player.team : 0;
            foreach (var u in world.units)
            {
                if (u == null || u.dying || !u.def.IsMobile) continue;
                bool seen = u.team == me || MatchSettings.spectate || u.visibleToPlayer;
                if (!seen) continue;
                if (u.team != me && u.def.IsArmy) enemiesInSight += 1f;
                if (u.mech != null && u.mech.Landed)
                {
                    float a = Attenuation(u.Ground);
                    if (u.team != me) enemiesInSight += 4f;
                    // The hum and the flamer are as loud as their nearest: squared, that one leads the place too.
                    humNear = Mathf.Max(humNear, a);
                    humPlace.Add(u.Ground, a * a);
                    foreach (var g in u.mech.guns)
                        if (g.part.Flame && g.firing > 0.3f) { flamerNear = Mathf.Max(flamerNear, a * 1.4f); flamerPlace.Add(u.Ground, a * a * 2f); }
                    if (u.mech.design.locomotion == MechLocomotion.Hover && u.agent != null && u.agent.enabled)
                        Hovering(u.Ground, a * (0.5f + Mathf.Clamp01(u.agent.velocity.magnitude / 4f)));
                }
                // A Scorcher's jet is the Mech flamer's roar, smaller.
                if (u.Type == UnitType.Scorcher && Unit.Live(u.target) && u.cooldown > 0f && u.Dist(u.target) - u.target.def.radius <= u.def.range)
                {
                    float a = Attenuation(u.Ground);
                    flamerNear = Mathf.Max(flamerNear, a * 0.7f);
                    flamerPlace.Add(u.Ground, a * a * 0.5f);
                }
                // Aircraft hum like a Skimmer, a little louder.
                if (u.def.flying) { Hovering(u.Ground, Attenuation(u.Ground) * 0.5f); continue; }
                if (u.agent == null || !u.agent.enabled || u.agent.velocity.sqrMagnitude < 0.5f) continue;
                float att = Attenuation(u.Ground);
                if (u.Type == UnitType.Skimmer) Hovering(u.Ground, att * 0.4f);
            }
            if (MatchSettings.spectate) enemiesInSight *= 0.5f;
            waterPlace.End(); firePlace.End(); hoverPlace.End(); humPlace.End(); flamerPlace.End();
        }

        void Hovering(Vector3 at, float level) { hoverMoving += level; hoverPlace.Add(at, level); }

        void Birds()
        {
            var clips = bank.birds;
            if (clips == null || clips.Length == 0 || birdSrc == null || rig == null) return;
            float now = Time.unscaledTime;
            if (now < nextBird) return;
            nextBird = now + Random.Range(1.8f, 6.5f);
            if (now < birdsQuietUntil || combatHeat > 0.6f || Time.timeScale < 0.01f) return;
            // Over green ground, and less the higher the camera is.
            float zoom = Mathf.InverseLerp(rig.minDistance, rig.maxDistance, rig.distance);
            if (Random.value < zoom * 0.7f) return;
            birdSrc.pitch = Random.Range(0.88f, 1.15f);
            birdSrc.panStereo = Random.Range(-0.8f, 0.8f);
            birdSrc.PlayOneShot(clips[Random.Range(0, clips.Length)], Random.Range(0.08f, 0.18f) * masterVolume * (1f - waterNear * 0.3f));
        }

        void Mining()
        {
            if (bank.mine == null || bank.mine.Length == 0 || world == null || Time.timeScale < 0.01f) return;
            float now = Time.unscaledTime;
            if (now < nextMine) return;
            nextMine = now + Random.Range(0.35f, 0.7f);
            int me = player != null ? player.team : 0;
            foreach (var u in world.units)
            {
                // At its ore and mining (Unit.working, as FXDirector's dust): keyed on an empty
                // load, a Digger topping up a part load mined in silence.
                if (u == null || u.dying || !u.def.harvester || u.order != Order.Harvest || !u.working) continue;
                if (u.agent != null && u.agent.enabled && u.agent.velocity.sqrMagnitude > 0.3f) continue;
                if (u.team != me && !MatchSettings.spectate && !u.visibleToPlayer) continue;
                if (Random.value > 0.35f) continue;
                PlayAt(u.Ground, bank.mine, 0.12f, 0.12f);
                break;
            }
        }

        void Music(float dt)
        {
            if (music[0] == null || bank.musicCalm == null || bank.musicCalm.Length == 0) return;
            bool inMatch = world != null && world.running;
            float now = Time.unscaledTime;
            // The mood the game is in. Combat and tension are asked for at once and
            // let go of slowly, so a lull in a fight does not drop to the calm music.
            int asked = 0;
            if (inMatch)
            {
                if (combatHeat > 1.0f) asked = 2;
                else if (combatHeat > 0.35f || enemiesInSight >= 3f || now - underAttackT < 20f) asked = 1;
            }
            if (asked != wantMood) { wantMood = asked; moodSince = now; }
            float hold = wantMood > mood ? 2.5f : wantMood == 1 ? 12f : 15f;
            if (wantMood != mood && now - moodSince > (mood < 0 ? 0f : hold)) Play(wantMood);

            // Crossfade: the front source rises, the other falls, both on a smoothstep.
            fade = Mathf.MoveTowards(fade, 1f, dt / (mood == 2 ? 3f : 6f));
            float k = fade * fade * (3f - 2f * fade);
            for (int i = 0; i < 2; i++)
            {
                var src = music[i];
                if (src.clip == null) continue;
                float level = i == front ? k : (1f - k) * (musicMood[i] >= 0 ? 1f : 0f);
                src.volume = level * musicGain[i] * masterVolume * musicVolume;
                if (i != front && k >= 1f && src.isPlaying) src.Stop();
            }
            for (int m = 0; m < 3; m++) moodLevel[m] = 0f;
            for (int i = 0; i < 2; i++)
                if (musicMood[i] >= 0 && music[i].isPlaying) moodLevel[musicMood[i]] += i == front ? k : 1f - k;
            // A calm track that has ended gives way to the next one.
            if (front >= 0 && mood == 0 && !music[front].isPlaying && bank.musicCalm.Length > 1) Play(0);
        }

        void Play(int m)
        {
            var clips = m == 0 ? bank.musicCalm : m == 1 ? bank.musicTension : bank.musicCombat;
            var rms = m == 0 ? bank.rmsCalm : m == 1 ? bank.rmsTension : bank.rmsCombat;
            mood = m;
            if (clips == null || clips.Length == 0) return;
            int pick = Random.Range(0, clips.Length);
            if (m == 0 && clips.Length > 1 && pick == lastCalm) pick = (pick + 1) % clips.Length;
            if (m == 0) lastCalm = pick;
            int next = front < 0 ? 0 : 1 - front;
            var src = music[next];
            src.Stop();
            src.clip = clips[pick];
            // The calm set plays through its tracks in turn; the others loop.
            src.loop = m != 0 || clips.Length == 1;
            float r = rms != null && pick < rms.Length && rms[pick] > 1e-4f ? rms[pick] : 0.1f;
            musicGain[next] = Mathf.Min(1f, musicLoudness / r);
            musicMood[next] = m;
            src.volume = 0f;
            src.Play();
            front = next;
            fade = 0f;
        }

        // ------------------------------------------------------------ synthesis
        float Noise()
        {
            noiseState ^= noiseState << 13;
            noiseState ^= noiseState >> 17;
            noiseState ^= noiseState << 5;
            return (noiseState & 0xFFFFFF) / (float)0x800000 - 1f;
        }

        static AudioClip Clip(string name, float[] data)
        {
            float peak = 1e-4f;
            foreach (var v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            for (int i = 0; i < data.Length; i++) data[i] = data[i] / peak * 0.9f;
            var c = AudioClip.Create(name, data.Length, 1, SR, false);
            c.SetData(data, 0);
            return c;
        }

        void Synthesize()
        {
            rifle = Clip("rifle", Burst(0.14f, 42f, 0.35f, 2600f, 1500f));
            pulse = Clip("pulse", Sweep(0.2f, 1500f, 420f, 18f, 0.15f));
            bolt = Clip("bolt", Sweep(0.26f, 520f, 160f, 12f, 0.3f));
            cannon = Clip("cannon", Thump(0.9f, 90f, 38f, 5.5f, 0.75f, 700f));
            boom = Clip("boom", Thump(1.5f, 60f, 30f, 3.2f, 1f, 420f));
            bigBoom = Clip("bigboom", Thump(3f, 45f, 22f, 1.6f, 1f, 260f));
            crystal = Clip("crystal", Chime(0.8f, new[] { 1760f, 2637f, 3520f, 4186f }, 6f));
            click = Clip("click", Sweep(0.05f, 1400f, 900f, 60f, 0f));
            warn = Clip("warn", Tones(0.42f, new[] { 520f, 390f }, 9f));
            good = Clip("good", Tones(0.36f, new[] { 523f, 784f }, 10f));
            promote = Clip("promote", Tones(0.5f, new[] { 523f, 659f, 1046f }, 8f));
            wind = Clip("wind", Wind(8f));
        }

        float[] Burst(float seconds, float decay, float click, float lowpass, float body)
        {
            int n = (int)(SR * seconds);
            var d = new float[n];
            float lp = 0f, a = Mathf.Exp(-2f * Mathf.PI * lowpass / SR);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                lp = Mathf.Lerp(Noise(), lp, a);
                float env = Mathf.Exp(-t * decay);
                d[i] = lp * env + click * Mathf.Sin(2f * Mathf.PI * body * t) * Mathf.Exp(-t * 90f);
            }
            return d;
        }

        static float[] Sweep(float seconds, float f0, float f1, float decay, float grit)
        {
            int n = (int)(SR * seconds);
            var d = new float[n];
            float phase = 0f;
            uint s = 99;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float f = Mathf.Lerp(f0, f1, Mathf.Sqrt(t / seconds));
                phase += 2f * Mathf.PI * f / SR;
                s ^= s << 13; s ^= s >> 17; s ^= s << 5;
                float nz = (s & 0xFFFF) / 32768f - 1f;
                d[i] = (Mathf.Sin(phase) + Mathf.Sign(Mathf.Sin(phase)) * 0.25f + nz * grit) * Mathf.Exp(-t * decay) * Mathf.Min(1f, t * 800f);
            }
            return d;
        }

        float[] Thump(float seconds, float f0, float f1, float decay, float noiseAmt, float lowpass)
        {
            int n = (int)(SR * seconds);
            var d = new float[n];
            float phase = 0f, lp = 0f, lp2 = 0f;
            float a = Mathf.Exp(-2f * Mathf.PI * lowpass / SR);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float f = Mathf.Lerp(f1, f0, Mathf.Exp(-t * 6f));
                phase += 2f * Mathf.PI * f / SR;
                lp = Mathf.Lerp(Noise(), lp, a);
                lp2 = Mathf.Lerp(lp, lp2, a);
                float crackle = Noise() * Mathf.Exp(-t * 30f) * 0.35f;
                d[i] = (Mathf.Sin(phase) * Mathf.Exp(-t * decay * 1.8f) * 0.9f + lp2 * 2.5f * noiseAmt * Mathf.Exp(-t * decay) + crackle)
                       * Mathf.Min(1f, t * 400f);
            }
            return d;
        }

        static float[] Chime(float seconds, float[] freqs, float decay)
        {
            int n = (int)(SR * seconds);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float v = 0f;
                for (int k = 0; k < freqs.Length; k++)
                    v += Mathf.Sin(2f * Mathf.PI * freqs[k] * t) * Mathf.Exp(-t * decay * (1f + k * 0.6f)) / (1f + k);
                d[i] = v * Mathf.Min(1f, t * 600f);
            }
            return d;
        }

        static float[] Tones(float seconds, float[] freqs, float decay)
        {
            int n = (int)(SR * seconds);
            var d = new float[n];
            float step = seconds / freqs.Length;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                int k = Mathf.Min(freqs.Length - 1, (int)(t / step));
                float lt = t - k * step;
                float env = Mathf.Exp(-lt * decay) * Mathf.Min(1f, lt * 300f);
                d[i] = (Mathf.Sin(2f * Mathf.PI * freqs[k] * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * freqs[k] * t)) * env;
            }
            return d;
        }

        float[] Wind(float seconds)
        {
            int n = (int)(SR * seconds);
            var d = new float[n];
            float lp = 0f, lp2 = 0f;
            float a = Mathf.Exp(-2f * Mathf.PI * 300f / SR);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                lp = Mathf.Lerp(Noise(), lp, a);
                lp2 = Mathf.Lerp(lp, lp2, a);
                float gust = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * t / seconds * 2f) * Mathf.Sin(2f * Mathf.PI * t / seconds * 3f + 1f);
                d[i] = lp2 * gust;
            }
            // Crossfade the ends so the loop has no seam.
            int fade = SR / 2;
            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade;
                d[i] = d[i] * k + d[n - fade + i] * (1f - k);
            }
            System.Array.Resize(ref d, n - fade);
            return d;
        }
    }
}
