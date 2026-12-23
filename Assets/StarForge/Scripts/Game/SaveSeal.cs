// SaveSeal.cs -- an integrity seal on the saves a player could hand-edit: the Season file (Game/Season), the campaign's
// (Campaign/CampaignData), the service
// record in PlayerPrefs (UI/MenuData) and the AI memory file (AI/AIMemory).
//
// HONESTY NOTE: the key below is in this PUBLIC source. The seal only stops casual hand edits of the JSON (a changed
// tally, a swapped file, a half-saved copy); anyone who reads this file can compute a valid seal for whatever they
// write. It is not security, and it must not be mistaken for it. It never executes anything it reads: a save that
// fails its seal is simply not used.
//
// Format: the JSON, a newline, "#seal:" and the base64 HMAC-SHA256 of  tag + NUL + JSON  (the tag names the store, so one
// store's sealed file moved into another's place fails). Legacy: a save with no seal is accepted until the first sealed
// save of that store on this machine (PlayerPrefs flag), so nobody loses progress; every save seals it. After that an
// unsealed or badly sealed save is untrusted: the caller starts fresh (or drops the parts), logging one line (no UI).
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace StarForge.Game
{
    [NoAutoStaticsCleanup]
    public static class SaveSeal
    {
        public enum Verdict { Sealed, Legacy, Untrusted }

        // Public on purpose (see the note above): it keeps honest players' files honest, nothing more.
        const string Key = "quenchstone-save-seal/1 : keeps hand edits out, not a secret";
        const string Mark = "\n#seal:";
        static readonly HashSet<string> told = new HashSet<string>();

        static string FlagKey(string tag) => "sf_sealed_" + tag;

        static string Mac(string tag, string payload)
        {
            using (var h = new HMACSHA256(Encoding.UTF8.GetBytes(Key)))
                return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(tag + "\0" + payload)));
        }

        /// <summary>The payload with its seal. Pure: the caller calls <see cref="MarkSealed"/> only after the write succeeded,
        /// so a failed write never makes the old unsealed file untrusted.</summary>
        public static string Seal(string tag, string payload) => payload + Mark + Mac(tag, payload);

        /// <summary>This store has been written sealed on this machine: from now on an unsealed save is untrusted.</summary>
        public static void MarkSealed(string tag)
        {
            try { if (PlayerPrefs.GetInt(FlagKey(tag), 0) != 1) { PlayerPrefs.SetInt(FlagKey(tag), 1); PlayerPrefs.Save(); } }
            catch (Exception) { }
        }

        /// <summary>What <paramref name="text"/> is: the payload to parse when Sealed or Legacy, null when Untrusted
        /// (one log line per store and reason).</summary>
        public static Verdict Open(string tag, string text, out string payload)
        {
            payload = text ?? "";
            int at = payload.LastIndexOf(Mark, StringComparison.Ordinal);
            if (at < 0)
            {
                bool sealedBefore = false;
                try { sealedBefore = PlayerPrefs.GetInt(FlagKey(tag), 0) == 1; } catch (Exception) { }
                if (!sealedBefore) return Verdict.Legacy;
                payload = null;
                Tell(tag, "has no seal");
                return Verdict.Untrusted;
            }
            string body = payload.Substring(0, at), seal = payload.Substring(at + Mark.Length).Trim();
            if (!Same(seal, Mac(tag, body)))
            {
                payload = null;
                Tell(tag, "fails its seal");
                return Verdict.Untrusted;
            }
            payload = body;
            return Verdict.Sealed;
        }

        static bool Same(string a, string b)   // fixed-time, so a edit cannot be walked towards a seal
        {
            if (a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }

        static void Tell(string tag, string why)
        {
            if (told.Add(tag + why)) Debug.LogWarning($"[StarForge] the {tag} save {why}: not trusted, starting without it");
        }

        /// <summary>For trials: act as a machine that never sealed this store (a legacy save), and let the log speak again.</summary>
        public static void ForgetSealed(string tag)
        {
            PlayerPrefs.DeleteKey(FlagKey(tag));
            told.Clear();
        }

        // The flag lives in PlayerPrefs (the Editor's and the player's are separate) while the files are shared. A trial that
        // puts a saved file back calls Reconcile with what it put back: a legacy text with the flag at 1 is the one bad state
        // (the real file would read as untrusted and the next save overwrite it); a sealed or absent file leaves the flag.
        // Stateless on purpose: it is safe under nesting and domain reloads (a snapshot pref was not).
        public static void Reconcile(string tag, string restoredText)
        {
            if (restoredText != null && restoredText.Length > 0 && restoredText.IndexOf(Mark, StringComparison.Ordinal) < 0)
                RestoreFlag(tag, false);
        }
        /// <summary>Heal: every store back to "never sealed here" (its real file, if unsealed, loads as legacy again).</summary>
        public static string ForgetAll()
        {
            foreach (var t in new[] { "season", "record", "memory", "campaign" }) { PlayerPrefs.DeleteKey(FlagKey(t)); }
            PlayerPrefs.Save();
            told.Clear();
            return "seal flags cleared";
        }

        public static bool SealedBefore(string tag) => PlayerPrefs.GetInt(FlagKey(tag), 0) == 1;
        public static void RestoreFlag(string tag, bool was) { if (was) PlayerPrefs.SetInt(FlagKey(tag), 1); else PlayerPrefs.DeleteKey(FlagKey(tag)); PlayerPrefs.Save(); told.Clear(); }
    }
}
