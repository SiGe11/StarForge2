// Emblems.cs -- the command cards' emblems: engraved iron medallions made with an image model
// (Resources/Emblems, Tools/pack_emblems.py, prompt 19), drawn in place of a card's glyph.
using System.Collections.Generic;
using StarForge.World;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.View
{
    [NoAutoStaticsCleanup]
    public static class Emblems
    {
        // Kept found or not: a missing file stays null (the card keeps its glyph) and is not looked for again.
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => cache.Clear();

        /// <summary>The emblem named (emblem_&lt;name&gt;.png), or null.</summary>
        public static Texture2D Get(string name)
        {
            if (cache.TryGetValue(name, out var t)) return t;
            t = Resources.Load<Texture2D>("Emblems/emblem_" + name);
            cache[name] = t;
            return t;
        }

        static readonly string[] Mech = { "mech_servos", "mech_armour", "mech_weapons", "mech_hardpoint", "mech_targeting" };
        static readonly string[] Army = { "inf_weapons", "inf_armour", "veh_weapons", "veh_plating", "creature_venom", "creature_carapace", "mech_hunter" };

        public static Texture2D Of(MechUpgrade up) => (int)up < Mech.Length ? Get(Mech[(int)up]) : null;
        public static Texture2D Of(ArmyUpgrade up) => (int)up < Army.Length ? Get(Army[(int)up]) : null;
    }
}
