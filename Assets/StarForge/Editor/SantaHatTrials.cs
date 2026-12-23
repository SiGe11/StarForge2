// SantaHatTrials.cs — checks for the Christmas hats (View/SantaHat, backlog 108).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using StarForge.Game;
using StarForge.Sim;
using StarForge.UI;
using StarForge.View;
using StarForge.World;
using Object = UnityEngine.Object;

namespace StarForge.EditorTools
{
    public static class SantaHatTrials
    {
        /// <summary>At once, edit mode too: the date's edges, the calendars, the kinds of match and the share over
        /// 1,000 unit ids on five maps (target 12% +-3 on each). Good: "0 wrong".</summary>
        public static string Check()
        {
            var sb = new StringBuilder();
            int wrong = 0;
            void Is(string what, bool got, bool want) { if (got != want) { wrong++; sb.AppendLine($"WRONG {what}: {got}, want {want}"); } }
            void Day(int y, int m, int d, int h, int min, bool want) => Is($"{y}-{m:00}-{d:00} {h:00}:{min:00}", SantaHat.InSeason(new DateTime(y, m, d, h, min, 59)), want);
            Day(2026, 12, 24, 17, 59, false); Day(2026, 12, 24, 18, 0, true); Day(2026, 12, 25, 0, 0, true); Day(2026, 12, 31, 23, 59, true);
            Day(2027, 1, 1, 0, 0, true); Day(2027, 1, 1, 23, 59, true); Day(2027, 1, 2, 0, 0, false); Day(2026, 12, 23, 20, 0, false);
            Day(2026, 11, 25, 20, 0, false); Day(2026, 7, 1, 12, 0, false);
            foreach (var id in new[] { "gregorian", "iso8601", "" }) Is($"calendar '{id}'", SantaHat.Gregorian(id), true);
            foreach (var id in new[] { "buddhist", "japanese", "hebrew", "islamic", "windows 7" }) Is($"calendar '{id}'", SantaHat.Gregorian(id), false);
            Is("skirmish", SantaHat.Skirmish(true, false, false), true);
            Is("season", SantaHat.Skirmish(true, true, false), false);
            Is("mission", SantaHat.Skirmish(true, false, true), false);
            Is("test run", SantaHat.Skirmish(false, false, false), false);
            Is("fixed seed", NightRules.RealMatch(true, true), false);
            Is("not from the menu", NightRules.RealMatch(false, false), false);
            var bulge = SantaHat.Bulge();
            for (int p = 0; p < 3; p++) Is($"hat part {p} faces out ({bulge[p]:0.00} l)", bulge[p] > 0f, true);
            sb.AppendLine($"hat parts, litres: {bulge[0]:0.00} {bulge[1]:0.00} {bulge[2]:0.00}");
            sb.Append("share over 1,000 ids:");
            foreach (uint seed in new uint[] { 1000, 2090223571, 3469857940, 7, 123456789 })
            {
                int n = 0;
                for (int id = 1; id <= 1000; id++) if (SantaHat.Drawn(id, seed)) n++;
                sb.Append($" {n / 10f:0.0}%");
                if (n < 90 || n > 150) wrong++;
            }
            return $"{wrong} wrong; this system's calendar '{SantaHat.SystemCalendar()}', culture '{System.Globalization.CultureInfo.CurrentCulture.Name}'\n{sb}";
        }

        /// <summary>Play, ~40 s. A match begun on 25 December as if deployed from the menu puts hats on about 12% of 300
        /// soldiers of both sides, and the same as an agent's play on none; then, forced on: the nine soldier types standing, lying and dead (Temp/santa_sheet.png, a row each), an enemy's hat hidden with
        /// him, a Digger without one, no hat left after its wearers. Good: "0 wrong" and a hat on every cowl.</summary>
        public static string Look()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            var old = Object.FindAnyObjectByType<SantaHatField>();
            if (old != null) Object.Destroy(old.gameObject);
            new GameObject("SantaHatField").AddComponent<SantaHatField>();
            return "staging; call LookReport";
        }
        public static string LookReport()
        {
            var r = Object.FindAnyObjectByType<SantaHatField>();
            return r == null ? "no trial running" : r.report;
        }
    }

    public sealed class SantaHatField : BugTrial
    {
        static readonly UnitType[] Soldiers = { UnitType.Trooper, UnitType.Thumper, UnitType.Scorcher, UnitType.Marksman, UnitType.Rocketeer, UnitType.Gunner, UnitType.Pathfinder, UnitType.Yeoman, UnitType.Douser };
        const int W = 300, H = 300;
        readonly List<Unit> lying = new List<Unit>();
        Texture2D sheet;

        void Update() { foreach (var u in lying) if (Unit.Live(u)) u.posture = Posture.Prone; }
        void LateUpdate() => Update();

        static int Hats() => Object.FindObjectsByType<SantaHat>(FindObjectsInactive.Include).Length;
        static bool Drawn(Unit u)
        {
            var h = u.GetComponentInChildren<SantaHat>(true);
            return h != null && h.gameObject.activeInHierarchy && h.GetComponent<MeshRenderer>().enabled;
        }

        void Snap(Vector3 at, Vector3 from, int col, int row)
        {
            var go = new GameObject("SantaCam");
            var cam = go.AddComponent<Camera>();
            go.transform.position = from;
            go.transform.LookAt(at);
            cam.fieldOfView = 34f;
            cam.nearClipPlane = 0.05f;
            var rt = new RenderTexture(W, H, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            sheet.ReadPixels(new Rect(0, 0, W, H), W * col, H * (3 - row));
            RenderTexture.active = null;
            cam.targetTexture = null;
            Destroy(rt); Destroy(go);
        }

        IEnumerator Start()
        {
            bool menu = MenuController.DeployedFromMenu;
            world = GameWorld.Instance;
            if (GameBootstrap.Instance == null || world == null || world.running) { report = "INCOMPLETE: wants a fresh play at the menu"; yield break; }
            // The game's own start, for this one call not an agent's play, by day.
            const string Agent = "sf_agent_play";
            bool agent = SessionState.GetBool(Agent, false);
            int night = NightRules.Force;
            MatchSettings.aiMemory = false;
            MatchSettings.spectate = false;
            SantaHat.TestDate = new DateTime(2026, 12, 25, 12, 0, 0);
            MenuController.DeployedFromMenu = true;
            bool onMenu, onAgent;
            try
            {
                NightRules.Force = 0;
                SessionState.SetBool(Agent, false);
                GameBootstrap.Instance.StartMatch();
                onMenu = SantaHat.On;
                SessionState.SetBool(Agent, true);
                SantaHat.BeginMatch(SantaHat.Skirmish(NightRules.RealMatch(true, MatchSettings.fixedSeed), false, false));
                onAgent = SantaHat.On;
                SessionState.SetBool(Agent, false);
                SantaHat.BeginMatch(SantaHat.Skirmish(NightRules.RealMatch(true, MatchSettings.fixedSeed), false, false));
            }
            finally
            {
                SessionState.SetBool(Agent, agent);
                NightRules.Force = night;
                MenuController.DeployedFromMenu = menu;
            }
            yield return EnsureMatch();
            yield return new WaitForSecondsRealtime(1.5f);
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            Time.timeScale = 1f;
            var sb = new StringBuilder();
            int wrong = 0;
            void Is(string what, bool ok) { if (!ok) wrong++; sb.AppendLine((ok ? "ok    " : "WRONG ") + what); }
            using (var errors = new RosterTrials.ErrorCount())
            {
                if (!FindField(new System.Random(7), out var b, out var d)) { report = "no field"; ReleaseStatics(); yield break; }
                var cam = Object.FindAnyObjectByType<RTSCamera>();
                if (cam != null) cam.JumpTo(b);
                var side = new Vector2(-d.y, d.x);

                Is($"25 December from the menu: on {onMenu}; as an agent's play: on {onAgent}", onMenu && !onAgent);
                int want = 0;
                for (int i = 0; i < 300; i++)
                {
                    var u = Put(UnitType.Trooper, i % 2, world.NearestWalkable((i % 2 == 0 ? b : map.StartPos(1)) + side * (i % 20 - 10) * 1.5f + d * (i / 20) * 1.5f, 6f));
                    if (SantaHat.Drawn(u.id, world.Map.seed)) want++;
                }
                yield return null; yield return null;
                int[] worn = new int[2];
                foreach (var u in spawned) if (u.GetComponentInChildren<SantaHat>(true) != null) worn[u.team]++;
                int all = worn[0] + worn[1];
                Is($"300 Troopers: {worn[0]} hats on ours, {worn[1]} on theirs ({all / 3f:0.0}%), drawn {want}", all == want && all >= 18 && all <= 54 && worn[0] > 0 && worn[1] > 0);
                SantaHat.TestDate = null;
                SantaHat.Force = 0;
                ClearSpawned();
                yield return Wait(2f);

                SantaHat.Force = 1;
                sheet = new Texture2D(W * Soldiers.Length, H * 4, TextureFormat.RGB24, false);
                var men = new List<Unit>();
                for (int i = 0; i < Soldiers.Length; i++) men.Add(Put(Soldiers[i], 0, world.NearestWalkable(b + side * (i - 4f) * 3.5f, 2f)));
                var digger = Put(UnitType.Worker, 0, world.NearestWalkable(b - d * 6f, 3f));
                // As far from everything of ours as the map goes: the enemy's own start.
                var foe = Put(UnitType.Trooper, 1, world.NearestWalkable(map.StartPos(1) + side * 14f, 6f));
                yield return Wait(0.6f);
                int drawn = 0;
                foreach (var u in men) if (Drawn(u)) drawn++;
                Is($"{drawn} of {men.Count} soldiers show a hat", drawn == men.Count);
                Is("no hat on a Digger", digger.GetComponentInChildren<SantaHat>(true) == null);
                bool made = foe.GetComponentInChildren<SantaHat>(true) != null;
                Is($"an enemy out of sight (seen {foe.visibleToPlayer}): hat made {made}, drawn {Drawn(foe)}", made && !foe.visibleToPlayer && !Drawn(foe));
                var near = Put(UnitType.Trooper, 1, world.NearestWalkable(b + d * 9f, 2f));
                near.hp *= 50f;
                float until = world.time + 4f;
                while (!near.visibleToPlayer && world.time < until) yield return null;
                yield return null;
                Is($"an enemy in sight (seen {near.visibleToPlayer}): drawn {Drawn(near)}", near.visibleToPlayer && Drawn(near));
                Remove(near);

                yield return new WaitForEndOfFrame();
                for (int i = 0; i < men.Count; i++)
                {
                    var tr = men[i].transform;
                    var head = tr.position + Vector3.up * 1.55f;
                    Snap(head, head + tr.forward * 3f + tr.right * 1.6f + Vector3.up * 0.9f, i, 0);
                    Snap(head, head - tr.forward * 3f - tr.right * 1.6f + Vector3.up * 0.9f, i, 1);
                }
                lying.AddRange(men);
                yield return Wait(2.5f);
                yield return new WaitForEndOfFrame();
                for (int i = 0; i < men.Count; i++)
                {
                    var tr = men[i].transform;
                    var at = tr.position + tr.forward * 0.5f + Vector3.up * 0.35f;
                    Snap(at, at + tr.forward * 2.4f + tr.right * 2.2f + Vector3.up * 2f, i, 2);
                }
                // One killed as he lies keeps it on his rig.
                var flat = Put(UnitType.Trooper, 0, world.NearestWalkable(b - d * 4f, 2f));
                lying.Add(flat);
                yield return Wait(1.5f);
                var flatHat = flat.GetComponentInChildren<SantaHat>(true);
                Remove(flat);
                yield return Wait(1.6f);
                Is("killed lying down, his hat stays drawn", flatHat != null && flatHat.gameObject.activeInHierarchy && flatHat.GetComponent<MeshRenderer>().enabled);
                lying.Clear();
                foreach (var u in men) u.posture = Posture.Stand;
                yield return Wait(2f);
                var hats = new List<SantaHat>();
                foreach (var u in men) { hats.Add(u.GetComponentInChildren<SantaHat>(true)); u.posture = Posture.Stand; Remove(u); }
                yield return Wait(2.2f);
                yield return new WaitForEndOfFrame();
                int kept = 0;
                for (int i = 0; i < hats.Count; i++)
                {
                    var h = hats[i];
                    if (h == null) continue;
                    if (h.gameObject.activeInHierarchy && h.GetComponent<MeshRenderer>().enabled) kept++;
                    var at = h.transform.position;
                    Snap(at, at + new Vector3(2f, 2.2f, 2f), i, 3);
                }
                Is($"{kept} of {hats.Count} dead keep their hat", kept == hats.Count);
                sheet.Apply();
                System.IO.Directory.CreateDirectory("Temp");
                System.IO.File.WriteAllBytes("Temp/santa_sheet.png", sheet.EncodeToPNG());
                ClearSpawned();
                report = "waiting for the wrecks to go";
                Time.timeScale = 3f;
                until = world.time + 60f;
                while (Hats() > 0 && world.time < until) yield return Wait(1f);
                Is($"{Hats()} hats left after their wearers", Hats() == 0);
                Is($"{errors.count} errors {errors.first}", errors.count == 0);
            }
            SantaHat.Force = -1;
            ReleaseStatics();
            report = $"{wrong} wrong\n{sb}Temp/santa_sheet.png";
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            SantaHat.Force = -1;
            SantaHat.TestDate = null;
            if (sheet != null) Destroy(sheet);
        }
    }
}
