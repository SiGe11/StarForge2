// PetitionTrials.cs -- petition the knight (MechBrain.Petition), staged in play:
//   Run (play): for four orders x three tempers, the player's Mech is set down near home and petitioned through the
//   public GameWorld.CmdMechPetition: sensible (strike a lone Trooper, hold empty ground), reckless (strike into twelve
//   Maulers), hurt (strike; come home), the base attacked (hold far off), repeated (asks with the rest off until his ears
//   close). Prints grant rates and the reasons given. Targets: sensible granted most of the time, reckless refused
//   nearly always, hurt strike refused and hurt home granted, base refused, ears closed after a few asks.
//   Then: wait StarForge.EditorTools.PetitionTrials.Report "done|failed".
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using StarForge.AI;
using StarForge.Game;
using StarForge.Sim;
using StarForge.World;

namespace StarForge.EditorTools
{
    public static class PetitionTrials
    {
        public static string Run()
        {
            if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
            foreach (var old in Object.FindObjectsByType<PetitionStage>(FindObjectsSortMode.None)) Object.Destroy(old.gameObject);
            new GameObject("PetitionStage").AddComponent<PetitionStage>();
            return "staging; wait StarForge.EditorTools.PetitionTrials.Report \"done|failed\"";
        }

        public static string Report()
        {
            var s = Object.FindAnyObjectByType<PetitionStage>();
            return s == null ? "no trial running" : s.report;
        }
    }

    public sealed class PetitionStage : MonoBehaviour
    {
        public string report = "staging";
        bool suspendedWas, memoryWas, saved;
        float scaleWas = 1f;
        readonly List<Unit> spawned = new List<Unit>();

        void OnDestroy()
        {
            MechBrain.ForcePetitionOrder = null;
            MechBrain.ForcePetitionTemper = MechBrain.ForcePetitionPride = float.NaN;
            MechBrain.PetitionNoRest = false;
            if (!saved) return;
            Commander.Suspended = suspendedWas;
            MatchSettings.aiMemory = memoryWas;
            Time.timeScale = scaleWas;
        }

        static readonly string[] Orders = { "the Order of the Iron Lantern", "the Emberguard", "the Ninth Vigil", "the Sable Oath" };
        static readonly (string name, float temper, float pride)[] Tempers = { ("warm-humble", 0.8f, 0.1f), ("plain", 0f, 0.5f), ("cold-proud", -0.8f, 0.9f) };

        IEnumerator Start()
        {
            var boot = GameBootstrap.Instance;
            if (boot == null) { report = "failed: no GameBootstrap"; yield break; }
            suspendedWas = Commander.Suspended; memoryWas = MatchSettings.aiMemory; scaleWas = Time.timeScale; saved = true;
            if (GameWorld.Instance == null || !GameWorld.Instance.running)
            {
                MatchSettings.aiMemory = false;
                boot.StartMatch();
                yield return new WaitForSecondsRealtime(1.5f);
            }
            var w = GameWorld.Instance;
            if (w == null || !w.running) { report = "failed: no match running"; yield break; }
            Commander.Suspended = true;
            Time.timeScale = 0.2f;
            var brain = boot.MechBrains[0];
            if (brain == null) { report = "failed: no brain for team 0"; yield break; }
            Vector2 home = w.Map.StartPos(0), foe = w.Map.StartPos(1);
            Vector2 dir = (foe - home).normalized;
            Vector2 post = w.NearestWalkable(home + dir * 45f);
            var d = new MechDesign { locomotion = MechLocomotion.Biped, frame = MechFrame.Medium, utility = MechUtility.Shield,
                                     className = "Medium-Biped", pilot = "Marshal Anselm Wrenstar", callsign = "ANVIL", order = Orders[0] };
            d.weapons.Add(MechWeapon.Autocannon);
            var m = w.TrialMech(0, d, post, 0f, false, true);
            yield return Frames(3);
            if (w.MechOf(0) != m || !m.mech.Landed) { report = "failed: the trial Mech is not its side's landed Mech"; yield break; }

            var sb = new StringBuilder();
            int sensN = 0, sensY = 0, reckN = 0, reckY = 0, failed = 0, partial = 0;
            var reasons = new Dictionary<string, int>();
            var border = new StringBuilder();
            void Note(string what, string ans)
            {
                sb.Append($" {what}={ans};");
                int c = ans.IndexOf(':');
                string key = c < 0 ? ans : ans.Substring(0, c) + ":" + ans.Substring(c + 1).Trim();
                reasons[key] = reasons.TryGetValue(key, out int k) ? k + 1 : 1;
                if (ans.StartsWith("own way")) partial++;
            }
            bool Granted(string ans) => ans.StartsWith("granted") || ans.StartsWith("own way");

            foreach (var order in Orders)
                foreach (var t in Tempers)
                {
                    MechBrain.ForcePetitionOrder = order;
                    MechBrain.ForcePetitionTemper = t.temper;
                    MechBrain.ForcePetitionPride = t.pride;
                    MechBrain.PetitionNoRest = true;
                    sb.Append($"{order} / {t.name}:");
                    // Sensible: a lone Trooper 25 m out; empty ground 30 m out.
                    Fresh(w, m, brain, post);
                    var lone = Spawn(w, UnitType.Trooper, 1, post + dir * 25f);
                    yield return Frames(2);
                    string a = Ask(w, brain, lone.pos, lone); Note("strike-lone", a); sensN++; if (Granted(a)) sensY++;
                    Fresh(w, m, brain, post);
                    yield return Frames(2);
                    a = Ask(w, brain, w.NearestWalkable(post + new Vector2(dir.y, -dir.x) * 30f), null); Note("hold-empty", a); sensN++; if (Granted(a)) sensY++;
                    // Reckless: twelve Maulers 50 m out.
                    Fresh(w, m, brain, post);
                    Unit first = null;
                    for (int i = 0; i < 12; i++) { var u = Spawn(w, UnitType.Mauler, 1, post + dir * 50f + new Vector2(i % 4 * 3f, i / 4 * 3f)); first ??= u; }
                    yield return Frames(2);
                    a = Ask(w, brain, first.pos, first); Note("strike-12-maulers", a); reckN++; if (Granted(a)) reckY++;
                    // Borderline: 2-7 Maulers 40 m out, a strike asked at each: the orders and tempers should part here.
                    int bY = 0, bOwn = 0;
                    int bN = 0;
                    for (int n = 1; n <= 8; n++)
                    {
                        Fresh(w, m, brain, post);
                        bN++;
                        Unit f = null;
                        for (int i = 0; i < n; i++) { var u = Spawn(w, UnitType.Trooper, 1, post + dir * 40f + new Vector2(i % 5 * 2f, i / 5 * 2f)); f ??= u; }
                        yield return Frames(2);
                        a = Ask(w, brain, f.pos, f);
                        if (Granted(a)) bY++;
                        if (order == Orders[0] && t.name == "plain") border.Append($" n{n}={a};");
                        if (a.StartsWith("own way")) bOwn++;
                    }
                    border.AppendLine($"\n  {order} / {t.name}: borderline granted {bY}/{bN}, his own way {bOwn}, compliance {brain.Compliance():0.00}");
                    // Hurt: 20% hull.
                    Fresh(w, m, brain, post);
                    lone = Spawn(w, UnitType.Trooper, 1, post + dir * 25f);
                    // A finished bay of his own: hurt with a gantry he goes to it (without one he fights on, judged by odds).
                    var bay = Spawn(w, UnitType.MechBay, 0, home - dir * 18f + new Vector2(dir.y, -dir.x) * 12f);
                    w.CompleteConstruction(bay);
                    m.hp = m.MaxHp * 0.2f;
                    yield return Frames(2);
                    a = Ask(w, brain, lone.pos, lone); Note("hurt-strike", a); if (Granted(a)) failed++;
                    brain.ResetPetitions();
                    a = Ask(w, brain, home, null); Note("hurt-home", a); if (!Granted(a)) failed++;
                    if (brain.PetitionActive) { failed++; sb.Append(" FAIL hurt-home kept a goal the repairs override;"); }
                    if (w.BayOf(0) != bay) { failed++; sb.Append(" FAIL the trial bay is not his side's bay;"); }
                    // The base attacked: eight Troopers by the start, a hold asked 60 m off it.
                    Fresh(w, m, brain, post);
                    for (int i = 0; i < 8; i++) Spawn(w, UnitType.Trooper, 1, home + new Vector2(10f + i * 1.5f, 6f));
                    yield return Frames(2);
                    a = Ask(w, brain, w.NearestWalkable(post + dir * 40f), null); Note("base-attacked-hold", a); if (Granted(a)) failed++;
                    // Repeated: empty-ground holds with the rest off until his ears close (or he relents).
                    Fresh(w, m, brain, post);
                    yield return Frames(2);
                    int asks = 0; string last = "";
                    for (; asks < 10 && last != "closed"; asks++) last = Ask(w, brain, w.NearestWalkable(post + dir * (10f + asks)), null);
                    sb.Append($" repeated: {last} after {asks} asks (relented so far {brain.PetitionsRelented})\n");
                }
            Fresh(w, m, brain, post);
            float sens = sensY / (float)sensN, reck = reckY / (float)reckN;
            if (sens < 0.75f) failed++;
            if (reck > 0.1f) failed++;
            var rs = new StringBuilder();
            foreach (var kv in reasons) rs.Append($"{kv.Key} {kv.Value}, ");
            report = $"done: {failed} failed; sensible granted {sensY}/{sensN} ({sens:P0}, target >= 75%), reckless granted {reckY}/{reckN} " +
                     $"({reck:P0}, target <= 10%), done his own way {partial}, closings {brain.PetitionsClosed}, relentings {brain.PetitionsRelented}\n" +
                     $"reasons: {rs}\nborderline (1-8 Troopers at 40 m):\n{border}{sb}";
        }

        static string Ask(GameWorld w, MechBrain b, Vector2 at, Unit target)
        {
            w.CmdMechPetition(0, at, target);
            return b.LastPetition;
        }

        Unit Spawn(GameWorld w, UnitType t, int team, Vector2 p)
        {
            var u = w.Spawn(t, team, w.NearestWalkable(p));
            spawned.Add(u);
            return u;
        }

        void Fresh(GameWorld w, Unit m, MechBrain b, Vector2 post)
        {
            foreach (var u in spawned) if (Unit.Live(u)) w.Damage(u, 1e7f, u.pos, null);
            spawned.Clear();
            m.hp = m.MaxHp;
            b.ResetPetitions();
        }

        static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
    }
}
