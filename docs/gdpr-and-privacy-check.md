# GDPR and ePrivacy (Cookie Law) Technical Check

> [!IMPORTANT]
> **This is a technical check, not legal advice.**
> Prepared on **2026-12-28** for backlog item **44** (feeds into **#99** Final licence and legal review before release).
> **Review note:** This audit was performed with **Gemini** and **needs human review** (and re-checking after Gap 1 is fixed).
> **Correction (2026-12-31):** the connections below were measured on the **test build** (`Builds/Quenchstone.app`), which is never uploaded. The **release build** (`BuildMac.BuildRelease`, engine diagnostics off) holds no Unity service address, and `Tools/check_release.py` saw no network connection at its title (looked four times a second). Read Gap 1 with that in mind; backlog item 132 reviews this document.

## Summary

- **Quenchstone's own C# code makes 0 network calls** (no HTTP requests, sockets, analytics SDKs, crash reporting calls, accounts, or servers).
- **However, the built Unity player (`Builds/Quenchstone.app`) attempts outbound HTTPS connections on startup** to `config.uca.cloud.unity3d.com:443` and `cdp.cloud.unity3d.com:443` because Unity's Hardware Statistics (`submitAnalytics: 1`) and `UnityConnectSettings` (`m_Enabled: 1`, `UnityAnalyticsSettings.m_InitializeOnStartup: 1`) are enabled in `ProjectSettings/`.
- All player saves, AI memory, service records, and settings are stored **locally only** on the player's machine.
- For the planned **itch.io** page and **GitHub** repository, platform cookies and analytics are controlled by itch.io and GitHub respectively. Quenchstone has no own web server or cookies.

---

## 1. What the game stores locally

On macOS, `Application.persistentDataPath` resolves to `~/Library/Application Support/StarForge/Quenchstone` (`Assets/StarForge/Scripts/Game/SaveFolder.cs:2-4`); on Windows it will resolve to `AppData/LocalLow/StarForge/Quenchstone`. `PlayerPrefs` are stored locally under bundle id `com.starforge.game` on macOS.

| Data | Location / Key | File reference | Purpose | Contains personal data? |
|---|---|---|---|---|
| **AI memory of player playstyle** | `starforge_ai_memory.json` (`persistentDataPath`, sealed) | `Assets/StarForge/Scripts/AI/AIMemory.cs:16-50` | Learned bandit weights, style histogram (`aggression`, `expansion`, etc.), recent plans/wins, generated fictional officer names | Behavioral profile of play style only; no name, email, IP, or account ID. Local only. |
| **Season save** | `starforge_season.json` (`persistentDataPath`, sealed) | `Assets/StarForge/Scripts/Game/Season.cs:36-77` | Active 9-engagement run state, wing choice, results, fictional veterans | Gameplay progress only; local only. |
| **Campaign save** | `starforge_campaign.json` (`persistentDataPath`, sealed) | `Assets/StarForge/Scripts/Campaign/CampaignData.cs:51-126` | Campaign mission results, fictional squad roll/fallen/notes, embedded rival `AIMemoryData` | Gameplay progress only; local only. |
| **Service record** | `PlayerPrefs` key `sf_service_record` (sealed) | `Assets/StarForge/UI/MenuData.cs:107-156` | Match win/loss counts and record | Gameplay stats only; local only. |
| **Settings & preferences** | `PlayerPrefs`: `sf_vol_master`, `sf_vol_music`, `sf_vol_effects`, `sf_vol_ambience`, `sf_edge_pan`, `sf_pan_speed`, `sf_rotate_speed`, `sf_markers`, `sf_quality`, `sf_gfx_custom`, `sf_fps_cap`, `sf_vsync`, `sf_ui_size`, `sf_wing_player`, `sf_wing_across`, `sf_no_mechs`, display resolution/mode keys | `Assets/StarForge/UI/MenuData.cs:17-97`, `UI/MenuController.cs:1014`, `View/AudioDirector.cs:91`, `View/AudioDirector.Mix.cs:19`, `View/DisplaySettings.cs:26`, `View/QualityController.cs:56`, `View/FXDirector.Tactical.cs:37` | Audio, graphics, camera, and menu preferences | Technical preferences only; local only. |
| **Save-seal migration flags** | `PlayerPrefs` flags for `"season"`, `"record"`, `"memory"`, `"campaign"` | `Assets/StarForge/Scripts/Game/SaveSeal.cs:3-117` | Tracks whether each save store has been HMAC-sealed | Local integrity flag only. |
| **Player log** | Unity default player log (`usePlayerLog: 1`) | `ProjectSettings/ProjectSettings.asset:111` | Local runtime/error log | Local only (not uploaded by the game). |
| **Dev/eval artifacts (test builds & Editor only)** | `starforge_ai_eval.txt`, `.journal`, `sf_eval_*` prefs | `Assets/StarForge/Scripts/Game/AIEvalRunner.cs:24-32`, `AIEvalRunner.Journal.cs:26-74` | AI evaluation and benchmarking outputs | Dev-only flags stripped in release builds (`DevFlags.Args`). |

Legacy folder migration (`Assets/StarForge/Scripts/Game/SaveFolder.cs:20-23`) copies files from the pre-rename `StarForge/StarForge` folder into `StarForge/Quenchstone` once and leaves a `.moved_from_StarForge` marker file locally.

---

## 2. Network audit (code, packages, settings, and live player test)

### 2.1 Code grep (`Assets/StarForge/`, `.cs`, `.uxml`, `.uss`)
Command run:
```sh
grep -rnE "UnityWebRequest|HttpClient|WebClient|System\.Net|Socket|TcpClient|UdpClient|WWW\b|Analytics|CrashReport|RemoteSettings|UnityServices|CloudProject|PerformanceReporting|OpenURL|http://|https://" Assets/StarForge/ --include="*.cs" --include="*.uxml" --include="*.uss"
```
**Result:** **0 runtime network calls.** The sole match was an Editor-only test method:
- `Assets/StarForge/Editor/FriendFireTrials.cs:46`: `public static string CrashReport() => Report<AirCrashTrial>();` (aircraft crash trial, unrelated to Unity Crash Reporting).

### 2.2 Packages (`Packages/manifest.json`)
No third-party networking, analytics, ads, or crash-reporting packages are installed. However, built-in Unity engine modules are present in `Packages/manifest.json:39-44`:
- `com.unity.modules.unityanalytics` (`1.0.0`)
- `com.unity.modules.unitywebrequest` and sub-modules (`assetbundle`, `audio`, `texture`, `www`)

Corresponding DLLs present in `Builds/Quenchstone.app/Contents/Resources/Data/ScriptingAssemblies.json`:
- `UnityEngine.UnityConnectModule.dll`
- `UnityEngine.UnityAnalyticsModule.dll`
- `UnityEngine.UnityAnalyticsCommonModule.dll`
- `UnityEngine.PerformanceReportingModule.dll`
- `UnityEngine.CrashReportingModule.dll`
- `UnityEngine.ShaderVariantAnalyticsModule.dll`
- `UnityEngine.UnityWebRequest*Module.dll`

### 2.3 Unity ProjectSettings
- `ProjectSettings/ProjectSettings.asset:110`: `submitAnalytics: 1` (Hardware Statistics enabled)
- `ProjectSettings/ProjectSettings.asset:605`: `enableCrashReportAPI: 0`
- `ProjectSettings/ProjectSettings.asset:975`: `cloudProjectId: 5ff79116-5dcf-45bb-9cea-735f4b57e82b`
- `ProjectSettings/ProjectSettings.asset:979`: `organizationId: sige_11`
- `ProjectSettings/ProjectSettings.asset:980`: `cloudEnabled: 0`
- `ProjectSettings/UnityConnectSettings.asset:7`: `m_Enabled: 1`
- `ProjectSettings/UnityConnectSettings.asset:15`: `InsightsSettings.m_Enabled: 0`
- `ProjectSettings/UnityConnectSettings.asset:19`: `CrashReportingSettings.m_EnableCloudDiagnosticsReporting: 0`
- `ProjectSettings/UnityConnectSettings.asset:23`: `UnityPurchasingSettings.m_Enabled: 0`
- `ProjectSettings/UnityConnectSettings.asset:26-28`: `UnityAnalyticsSettings.m_Enabled: 0`, **`m_InitializeOnStartup: 1`**
- `ProjectSettings/UnityConnectSettings.asset:31`: `UnityAdsSettings.m_Enabled: 0`
- `ProjectSettings/UnityConnectSettings.asset:39`: `PerformanceReportingSettings.m_Enabled: 0`

URLs baked into `Builds/Quenchstone.app/Contents/Resources/Data/globalgamemanagers`:
- `https://api.uca.cloud.unity3d.com/v1/events`
- `https://cdp.cloud.unity3d.com/v1/events`
- `https://config.uca.cloud.unity3d.com`
- `https://dashboard.unity3d.com`
- `https://engine-data.services.api.unity.com/v1/stack-traces`
- `https://engine-data.unity3d.com`
- `https://perf-events.cloud.unity3d.com`

### 2.4 Windowless player run verification (2026-12-28)
Command run (sandboxed, no outbound network access, windowless):
```sh
Builds/Quenchstone.app/Contents/MacOS/Quenchstone -batchmode -nographics -sfmute -logFile /tmp/sf_gdpr_player.log
```
Observed in `/tmp/sf_gdpr_player.log`:
```text
Curl error 6: Could not resolve: config.uca.cloud.unity3d.com:443
Curl error 6: Could not resolve: cdp.cloud.unity3d.com:443
```
**Finding:** Even with `UnityAnalyticsSettings.m_Enabled: 0` and zero C# network code, the built player **actively attempts outbound HTTPS connections on startup** to Unity's cloud config and CDP event endpoints. (No open sockets persisted in `lsof` at +6 s because DNS resolution failed immediately inside the sandbox.)

---

## 3. External pages (GitHub and planned itch.io page)

- **GitHub repository (`github.com/SiGe11/StarForge2`):** Hosted by GitHub, which acts as platform/controller for visitor logs, authentication, and site cookies under the [GitHub General Privacy Statement](https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement).
- **Planned itch.io page (`docs/store-draft.md`, unpublished):** Hosted by itch.io. Per itch.io's published policies ([Privacy Policy](https://itch.io/docs/legal/privacy-policy) and Cookie Policy), itch.io sets essential session/CSRF cookies (`itchio`, `itchio_token`) and uses infrastructure/analytics providers such as Cloudflare and Google Analytics at the platform level. Downloadable games do not run inside an itch.io browser frame; any telemetry inside the downloaded binary is the developer's responsibility to disclose (or disable).
- **No own website, newsletter, payment flow, ads, or accounts exist.**

---

## 4. What applies (official texts)

- **GDPR — Regulation (EU) 2016/679** ([EUR-Lex](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX%3A32016R0679)):
  - **Article 4(1):** "Personal data" includes online identifiers (e.g., IP addresses, device/analytics identifiers) sent to a server. Purely local, offline gameplay files that never leave the device and do not identify a natural person do not involve controller processing of personal data.
  - **Article 6 & Article 13:** If the built Unity player sends startup telemetry (hardware specs, IP address, session/config pings) to Unity Technologies (`config.uca.cloud.unity3d.com`, `cdp.cloud.unity3d.com`), that constitutes an outbound data transfer/processing requiring disclosure (and a legal basis, or removal of the telemetry).
- **ePrivacy Directive — Directive 2002/58/EC, Article 5(3)** (as amended by Directive 2009/136/EC, [EUR-Lex](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX%3A32002L0058)):
  - Applies to storing or accessing information on a user's terminal equipment (not limited to HTTP cookies, and not limited to personal data).
  - Local saves and settings requested by the player (saving game progress, audio/display settings) fall under the **strictly necessary** exemption.
  - Non-essential telemetry/analytics accessed from or sent from the player's device (such as Unity HWStats/CDP telemetry) does **not** fall under the strictly necessary exemption without prior informed consent — the cleanest compliance path for a free, offline single-player game is to **disable it completely**.

---

## 5. Gaps found

1. **Gap 1 — Real work (before #99 / public release): Disable Unity startup telemetry in the player build.**
   - Currently `Builds/Quenchstone.app` attempts HTTPS connections to `config.uca.cloud.unity3d.com:443` and `cdp.cloud.unity3d.com:443` on startup.
   - Fix path (to be done in a Unity Editor round + fresh player build & log check):
     - Disable Hardware Statistics (`submitAnalytics: 0` in `ProjectSettings/ProjectSettings.asset` / Player Settings).
     - Set `UnityConnectSettings.asset`: `m_Enabled: 0` and `UnityAnalyticsSettings.m_InitializeOnStartup: 0` (or remove/unlink `com.unity.modules.unityanalytics` if unused by dependencies).
     - Re-verify with a windowless player run that `Curl error 6` / outbound requests to `*.cloud.unity3d.com` no longer appear.
     - Until fixed, **do not claim** in store text or README that "nothing is sent over the network."
2. **Gap 2 — Fixed in this round: `SECURITY.md` accuracy.**
   - `SECURITY.md` previously noted "Unity's engine analytics setting is not measured." Updated to record the measured result.
3. **Gap 3 — Store draft / README privacy line (small, finalize after Gap 1).**
   - `docs/store-draft.md` currently states: *"Saves and the opponent's memory of you stay on your Mac. There is no account and no server."* That is accurate for game code, and becomes fully accurate for the whole binary once Gap 1 is closed.

---

## 6. Proposed privacy line (for `docs/store-draft.md` and `README.md`, once Gap 1 is fixed)

> **Your data.** Quenchstone stores saves, settings, and the AI opponent's memory of your playstyle locally on your computer. The game has no accounts, no ads, no servers, and sends no gameplay or analytics data. Downloads and pages on GitHub and itch.io are governed by those platforms' own privacy and cookie policies.
