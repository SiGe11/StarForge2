// DevFlags.cs — the one place the game reads its -sf test flags from (backlog 45).
//
// The public release (BuildMac.BuildRelease) is compiled with QUENCHSTONE_RELEASE, and there Args is empty: no -sf
// flag exists for it. The Editor, Builds/Quenchstone.app and the evaluation player read the command line as before.
// Unity's own arguments (-screen-width, -logFile, ...) are not flags of ours and work in every build.
// A new flag reads DevFlags.Args; BuildRelease refuses to build while a runtime script asks Environment itself.
using System;
using UnityEngine;

namespace StarForge.Game
{
    public static class DevFlags
    {
#if QUENCHSTONE_RELEASE
        public const bool Release = true;
        public static string[] Args => Array.Empty<string>();
#else
        public const bool Release = false;
        public static string[] Args => Environment.GetCommandLineArgs();
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Say()
        {
            if (Application.isEditor) return;
            Debug.Log($"[StarForge] {Application.productName} {Application.version}, " +
                      (Release ? "release build: the -sf test flags are not read" : "test build: the -sf test flags are read"));
        }
    }
}
