// DamageTrials.cs -- visible damage (backlog 15): that it shows, grows with the health lost and takes parts with it.
// Sheet (edit mode, seconds): machines, structures and a soldier at 100, 75, 50 and 25% health, Temp/damage_sheet_*.png,
// with the share of each model's own pixels that differ from the whole one. Look (play mode, ~40 s): real units at
// three health levels, near and at the match's distance, Temp/damage_look_*.png, and the parts each has lost.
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
    public static class DamageTrials
    {
        static readonly float[] Health = { 1f, 0.75f, 0.5f, 0.25f };

        /// <summary>The importer writes the loose parts into the models (SFAssetPostprocessor.MarkLooseParts): a Library
        /// imported before a change of View/LooseParts keeps the old ones, silently. Reimports only the models listed.</summary>
        public static string Reimport()
        {
            if (EditorApplication.isPlaying) return "edit mode only";
            var done = new HashSet<string>();
            foreach (var p in LooseParts.All)
                if (done.Add(p.model)) AssetDatabase.ImportAsset(SFAssetPostprocessor.ModelDir + p.model + ".fbx", ImportAssetOptions.ForceUpdate);
            return $"{done.Count} models reimported\n" + Check();
        }

        /// <summary>Every row of LooseParts is in its model as the shader reads it. Target: no row missing.</summary>
        public static string Check()
        {
            int ok = 0;
            var bad = new StringBuilder();
            foreach (var p in LooseParts.All)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(SFAssetPostprocessor.ModelDir + p.model + ".fbx");
                int corners = 0;
                if (src != null)
                    foreach (var mf in src.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (LooseParts.MeshName(mf.sharedMesh) != p.mesh) continue;
                        var at = mf.sharedMesh.vertices; var c = mf.sharedMesh.colors;
                        var box = new Bounds(p.at, p.size + Vector3.one * 0.13f);
                        for (int i = 0; i < c.Length; i++) if (Mathf.Abs(c[i].a - p.lostAt) < 0.003f && box.Contains(at[i])) corners++;
                    }
                if (corners >= 8) ok++; else bad.AppendLine($"  {p.model} at {p.at}: {corners} corners marked");
            }
            return $"{(bad.Length == 0 ? "PASS" : "FAIL")}: {ok} of {LooseParts.All.Length} loose parts marked\n{bad}";
        }

        public static string Sheet()
        {
            if (EditorApplication.isPlaying) return "edit mode only";
            var sb = new StringBuilder();
            bool grows = true;
            grows &= Shoot("vehicles", new[] { "MAULER_HULL", "MAULER_TURRET", "LANCER_HULL", "AEGIS_HULL", "SWIFT", "SKIMMER", "WORKER", "IRONCLAD_TORSO" }, 2.6f, sb);
            grows &= Shoot("structures", new[] { "GARRISON", "FOUNDRY", "BUNKHOUSE", "WORKSHOP", "ARMORY", "SENTINEL_BASE" }, 1.1f, sb, new[] { 4.3f, 5f, 2.4f, 5f, 3.6f, 1.7f });
            grows &= Shoot("soldiers", new[] { "TROOPER", "MARKSMAN", "THUMPER", "GUNNER" }, 0f, sb);
            return (grows ? "PASS: every model's marks grow at each step\n" : "FAIL: a model's marks do not grow\n") + sb;
        }

        /// <summary>A burnt-out wreck once its glow has cooled (UnitWreck ends at 0.9 x 0.6): whole, cooled by _Damage alone (the
        /// look until 2026-12-26), just burnt, and cooled as a wreck is drawn. Target: cooled no brighter than just burnt.</summary>
        public static string Wrecks()
        {
            if (EditorApplication.isPlaying) return "edit mode only";
            var sb = new StringBuilder();
            bool dark = Shoot("wrecks", new[] { "MAULER_HULL", "MAULER_TURRET", "LANCER_HULL", "SWIFT", "SKIMMER", "WORKER", "MECH_FRAME_HEAVY", "MECH_LEGS_BIPED", "MECH_W_MORTAR" }, 2.6f, sb, null, true);
            return (dark ? "PASS: every wreck stays as black as it burnt\n" : "FAIL: a wreck goes pale as it cools\n") + sb;
        }

        static bool Shoot(string name, string[] models, float fine, StringBuilder sb, float[] radii = null, bool wrecks = false)
        {
            const int Res = 480;
            var stage = new GameObject("__Damage") { hideFlags = HideFlags.DontSave };
            stage.transform.position = new Vector3(5000f, 0f, 5000f);
            var camGo = new GameObject("Cam");
            camGo.transform.SetParent(stage.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.30f, 0.33f, 0.28f, 0f);
            cam.fieldOfView = 26f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 200f; cam.enabled = false;
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            var off = new List<Light>();
            foreach (var l in Object.FindObjectsByType<Light>()) if (l.enabled) { l.enabled = false; off.Add(l); }
            foreach (var (power, turn) in new[] { (1.5f, Quaternion.Euler(40f, -35f, 0f)), (0.5f, Quaternion.Euler(20f, 150f, 0f)) })
            {
                var go = new GameObject("Light"); go.transform.SetParent(stage.transform, false); go.transform.rotation = turn;
                var l = go.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = power;
            }
            var rt = new RenderTexture(Res, Res, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            var tex = new Texture2D(Res, Res, TextureFormat.RGBA32, false);
            var sheet = new Texture2D(Res * Health.Length, Res * models.Length, TextureFormat.RGBA32, false);
            var mpb = new MaterialPropertyBlock();
            bool grows = true;
            try
            {
                for (int m = 0; m < models.Length; m++)
                {
                    var go = ModelFactory.Create(models[m], m % 2, stage.transform);
                    go.transform.localRotation = Quaternion.Euler(0f, 215f, 0f);
                    var rs = go.GetComponentsInChildren<Renderer>();
                    var b = new Bounds(rs[0].bounds.center, Vector3.zero);
                    foreach (var r in rs) b.Encapsulate(r.bounds);
                    camGo.transform.rotation = Quaternion.Euler(38f, 0f, 0f);
                    camGo.transform.position = b.center - camGo.transform.forward * (b.extents.magnitude / Mathf.Tan(13f * Mathf.Deg2Rad) * 0.95f);
                    Color32[] whole = null;
                    float before = 0f;
                    if (radii != null) fine = UnitView.MarksPerMetre(true, radii[m]);   // the defs' radius
                    sb.Append($"  {models[m]}:");
                    for (int k = 0; k < Health.Length; k++)
                    {
                        float hurt = Mathf.Clamp01((1f - Health[k] - 0.1f) / 0.9f);
                        foreach (var r in rs)
                        {
                            mpb.Clear();
                            mpb.SetFloat("_Damage", fine > 0f ? hurt : hurt * 0.6f);
                            mpb.SetFloat("_Torn", fine > 0f ? hurt : 0f);
                            mpb.SetFloat("_Blood", fine > 0f ? 0f : hurt);
                            mpb.SetVector("_DamageSeed", new Vector4(3.1f + m * 2.3f, 5.7f + m, 1.9f + m * 1.7f, fine));
                            if (wrecks)
                            {
                                mpb.SetFloat("_Damage", k == 0 ? 0f : k == 2 ? 0.9f : 0.54f);
                                mpb.SetFloat("_Torn", k < 2 ? 0f : 0.85f);
                                mpb.SetFloat("_Wreck", k < 2 ? 0f : 0.9f);
                                if (k < 2) mpb.SetVector("_DamageSeed", Vector4.zero);
                                if (models[m].StartsWith("MECH_"))      // MechWreck's own: 0.95, cooled 0.57, char alone
                                {
                                    mpb.SetFloat("_Damage", k == 0 ? 0f : k == 2 ? 0.95f : 0.57f);
                                    mpb.SetFloat("_Torn", 0f);
                                    mpb.SetFloat("_Wreck", k < 2 ? 0f : 0.95f);
                                    mpb.SetVector("_DamageSeed", Vector4.zero);
                                }
                            }
                            r.SetPropertyBlock(mpb);
                        }
                        cam.Render();
                        var prev = RenderTexture.active; RenderTexture.active = rt;
                        tex.ReadPixels(new Rect(0, 0, Res, Res), 0, 0); RenderTexture.active = prev;
                        var px = tex.GetPixels32();
                        sheet.SetPixels32(k * Res, (models.Length - 1 - m) * Res, Res, Res, px);
                        if (wrecks)
                        {
                            if (k == 0) whole = px;
                            long sum = 0; int on = 0;
                            for (int i = 0; i < px.Length; i++) if (whole[i].a >= 128) { on++; sum += px[i].r + px[i].g + px[i].b; }
                            float light = sum / (3f * Mathf.Max(1, on));
                            sb.Append($" {(k == 0 ? "whole" : k == 1 ? "old cooled" : k == 2 ? "just burnt" : "cooled")} {light:0.0}{(k < 3 ? "," : "")}");
                            if (k == 2) before = light;
                            if (k == 3) grows &= light <= before * 1.02f;
                            continue;
                        }
                        if (k == 0) { whole = px; continue; }
                        int own = 0, moved = 0;
                        for (int i = 0; i < px.Length; i++)
                        {
                            if (whole[i].a < 128) continue;
                            own++;
                            if (Mathf.Abs(px[i].r - whole[i].r) + Mathf.Abs(px[i].g - whole[i].g) + Mathf.Abs(px[i].b - whole[i].b) > 36) moved++;
                        }
                        float share = 100f * moved / Mathf.Max(1, own);
                        sb.Append($" {Health[k] * 100f:0}% health {share:0.0}% marked{(k < Health.Length - 1 ? "," : "")}");
                        grows &= share > before + 0.5f;
                        before = share;
                    }
                    sb.AppendLine();
                    Object.DestroyImmediate(go);
                }
                sheet.Apply();
                Directory.CreateDirectory("Temp");
                File.WriteAllBytes($"Temp/damage_sheet_{name}.png", sheet.EncodeToPNG());
            }
            finally
            {
                foreach (var l in off) if (l != null) l.enabled = true;
                cam.targetTexture = null;
                Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(sheet); Object.DestroyImmediate(stage);
            }
            return grows;
        }

        public static string Look() => Stage();
        public static string LookReport() => Object.FindAnyObjectByType<DamageLook>() is { } t ? t.report : "no trial running";

        static string Stage()
        {
            if (!EditorApplication.isPlaying) return "not playing";
            foreach (var old in Object.FindObjectsByType<DamageLook>()) Object.DestroyImmediate(old.gameObject);
            new GameObject("DamageLook").AddComponent<DamageLook>();
            return "staging; call LookReport";
        }
    }

    /// <summary>Real units in our own base, a column a kind and a row a health level (75, 50, 25%). Target: 0 surface
    /// faults, parts lost growing from row to row, as many thrown as lost, and all back once mended.</summary>
    public sealed class DamageLook : BugTrial
    {
        IEnumerator Start()
        {
            yield return EnsureMatch();
            if (!Ready) { report = "no match running"; yield break; }
            HoldStatics();
            Time.timeScale = 1f;
            var rig = Object.FindAnyObjectByType<RTSCamera>();
            var sb = new StringBuilder();
            bool ok = true;
            var sets = new[]
            {
                ("vehicles", new[] { UnitType.Mauler, UnitType.Lancer, UnitType.Aegis, UnitType.Ironclad, UnitType.Hauler }, 5.5f, 24f),
                ("soldiers", new[] { UnitType.Trooper, UnitType.Marksman, UnitType.Thumper, UnitType.Gunner, UnitType.Rocketeer }, 2.2f, 14f),
                ("structures", new[] { UnitType.Bunkhouse, UnitType.Garrison }, 13f, 40f),
            };
            Vector2 home = map.StartPos(0), toThem = (map.StartPos(1) - home).normalized;
            foreach (var (name, types, gap, dist) in sets)
            {
                Vector2 b = world.NearestWalkable(home + toThem * 22f, 10f);
                Vector3 cr = rig != null ? rig.transform.right : Vector3.right;
                var side = new Vector2(cr.x, cr.z).normalized;
                var d = new Vector2(-side.y, side.x);
                var rows = new List<Unit>[3];
                var all = new List<Unit>();
                for (int k = 0; k < 3; k++)
                {
                    rows[k] = new List<Unit>();
                    for (int i = 0; i < types.Length; i++)
                    {
                        Vector2 p = b + side * ((i - (types.Length - 1) * 0.5f) * gap) + d * ((1 - k) * gap);
                        bool stands = Defs.Get(types[i]).building;
                        var u = Put(types[i], 0, stands ? p : world.NearestWalkable(p, 3f));
                        u.yaw = Mathf.Atan2(-d.x, -d.y) + 0.5f;
                        rows[k].Add(u); all.Add(u);
                    }
                }
                if (!Defs.Get(types[0]).building) world.CmdHold(all);
                if (rig != null) { rig.JumpTo(b); rig.ZoomTo(dist); }
                yield return new WaitForSecondsRealtime(1.5f);
                var fx = FXDirector.Current;
                int thrown = fx != null ? fx.PartsTornOff : 0;
                float[] health = { 0.75f, 0.5f, 0.25f };
                for (int k = 0; k < 3; k++) foreach (var u in rows[k]) if (Unit.Live(u)) u.hp = u.MaxHp * health[k];
                yield return new WaitForSecondsRealtime(0.25f);
                ScreenCapture.CaptureScreenshot(Path.GetFullPath($"Temp/damage_look_{name}_shed.png"), 1);
                yield return new WaitForSecondsRealtime(1.5f);
                int faults = 0, lostAll = 0, last = -1;
                sb.Append($"{name}:");
                for (int k = 0; k < 3; k++)
                {
                    int lost = 0, of = 0;
                    foreach (var u in rows[k])
                    {
                        var v = Unit.Live(u) ? u.GetComponentInChildren<UnitView>() : null;
                        if (v == null) { faults++; continue; }
                        string f = v.SurfaceFault();
                        if (f != null) { faults++; sb.Append($" [{f}]"); }
                        var n = v.PartsLost(); lost += n.x; of += n.y;
                    }
                    sb.Append($" {health[k] * 100f:0}%: {lost} of {of} parts lost;");
                    if (name == "vehicles") ok &= lost > last;
                    last = lost; lostAll += lost;
                }
                thrown = (fx != null ? fx.PartsTornOff : 0) - thrown;
                ok &= faults == 0 && thrown == lostAll;
                foreach (var (tag, at) in new[] { ("near", dist), ("match", name == "structures" ? 60f : 45f) })
                {
                    if (rig != null) rig.ZoomTo(at);
                    yield return new WaitForSecondsRealtime(2f);
                    ScreenCapture.CaptureScreenshot(Path.GetFullPath($"Temp/damage_look_{name}_{tag}.png"), 2);
                    yield return new WaitForSecondsRealtime(0.5f);
                }
                foreach (var u in all) if (Unit.Live(u)) u.hp = u.MaxHp;
                yield return new WaitForSecondsRealtime(0.4f);
                int still = 0;
                foreach (var u in all) { var v = Unit.Live(u) ? u.GetComponentInChildren<UnitView>() : null; if (v != null) still += v.PartsLost().x; }
                ok &= still == 0;
                sb.AppendLine($" thrown {thrown} of {lostAll}, surface faults {faults}, still lost once mended {still}");
                ClearSpawned();
                yield return new WaitForSecondsRealtime(1.5f);
            }
            // A tank that had lost parts, killed: its wreck keeps them lost while its char cools.
            {
                Vector2 b = world.NearestWalkable(home + toThem * 22f, 10f);
                var tank = Put(UnitType.Mauler, 0, b);
                world.CmdHold(new List<Unit> { tank });
                if (rig != null) { rig.JumpTo(b); rig.ZoomTo(18f); }
                yield return new WaitForSecondsRealtime(1.5f);
                tank.hp = tank.MaxHp * 0.25f;
                yield return new WaitForSecondsRealtime(1f);
                tank.BeginDeath();
                var mpb = new MaterialPropertyBlock();
                float least = 1f, waited = 0f, lowChar = 1f, black = 1f;
                int read = 0;
                foreach (float at in new[] { 0.1f, 0.6f, 4f, 10f })
                {
                    yield return new WaitForSecondsRealtime(at - waited);
                    waited = at;
                    foreach (var w in Object.FindObjectsByType<UnitWreck>())
                        foreach (var r in w.GetComponentsInChildren<MeshRenderer>())
                        {
                            r.GetPropertyBlock(mpb);
                            if (!mpb.HasFloat("_Torn")) continue;
                            read++; least = Mathf.Min(least, mpb.GetFloat("_Torn")); lowChar = Mathf.Min(lowChar, mpb.GetFloat("_Damage"));
                            if (at > 0.5f) black = Mathf.Min(black, mpb.GetFloat("_Wreck"));
                        }
                    ScreenCapture.CaptureScreenshot(Path.GetFullPath($"Temp/damage_look_wreck_{at:0.0}.png"), 1);
                }
                yield return new WaitForSecondsRealtime(0.5f);   // a picture is taken at the frame's end: the next tank, put on the same spot, stood in the last
                ok &= read > 0 && least >= 0.85f && black >= 0.85f;
                sb.AppendLine($"wreck: {read} renderers read over 10 s, torn never under {least:0.00} (target 0.85), black never under {black:0.00} (target 0.85) while the glow fell to {lowChar:0.00}");
            }
            // A small repair brings nothing back, a real one does; and what is struck out of sight is not told.
            {
                Vector2 b = world.NearestWalkable(home + toThem * 22f, 10f), far = map.StartPos(1) - toThem * 30f;
                var tank = Put(UnitType.Mauler, 0, b);
                var foe = Put(UnitType.Mauler, 1, world.NearestWalkable(far, 10f));
                var post = Put(UnitType.Sentinel, 1, far + new Vector2(-toThem.y, toThem.x) * 14f);
                post.everSeenByPlayer = true;
                world.CmdHold(new List<Unit> { tank, foe });
                yield return new WaitForSecondsRealtime(1f);
                UnitView tv = tank.GetComponentInChildren<UnitView>(), fv = foe.GetComponentInChildren<UnitView>(), pv = post.GetComponentInChildren<UnitView>();
                var fx = FXDirector.Current;
                tank.hp = tank.MaxHp * 0.25f; yield return new WaitForSecondsRealtime(0.4f);
                int hurt = tv.PartsLost().x;
                tank.hp = tank.MaxHp * 0.30f; yield return new WaitForSecondsRealtime(0.4f);
                int little = tv.PartsLost().x;
                tank.hp = tank.MaxHp * 0.60f; yield return new WaitForSecondsRealtime(0.4f);
                int much = tv.PartsLost().x;
                bool mends = hurt > 0 && little == hurt && much < hurt;
                int thrown = fx.PartsTornOff;
                foe.hp = foe.MaxHp * 0.25f; post.hp = post.MaxHp * 0.4f;
                yield return new WaitForSecondsRealtime(0.6f);
                bool hidden = !foe.visibleToPlayer && !post.visibleToPlayer;
                float remembered = pv.Torn;
                bool spectate = StarForge.Game.MatchSettings.spectate;
                StarForge.Game.MatchSettings.spectate = true;
                yield return new WaitForSecondsRealtime(0.6f);
                int lost = fv.PartsLost().x; float seen = pv.Torn;
                StarForge.Game.MatchSettings.spectate = spectate;
                thrown = fx.PartsTornOff - thrown;
                bool secret = hidden && thrown == 0 && lost > 0 && remembered == 0f && seen > 0.3f;
                ok &= mends && secret;
                sb.AppendLine($"mending: {hurt} parts lost at 25%, {little} at 30% (same), {much} at 60% (fewer){(mends ? "" : " BAD")}");
                sb.AppendLine($"out of sight{(hidden ? "" : " (WAS SEEN)")}: enemy tank lost {lost} parts unseen, {thrown} thrown once seen (target 0); enemy Sentinel drawn torn {remembered:0.00} while remembered (target 0), {seen:0.00} once seen{(secret ? "" : " BAD")}");
            }
            report = (ok ? "PASS\n" : "FAIL\n") + sb + AgentPlay.FXCounts();
            ReleaseStatics();
        }
    }
}
