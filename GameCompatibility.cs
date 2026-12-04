using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using Mono.Cecil;

namespace BD2CutsceneViewer
{
    internal static class GameCompatibility
    {
        internal const string IncompatibleVersionMessage =
            "Incompatible game version. Check for a plugin update on GitHub.\n" +
            "https://github.com/Qzincs/BD2CutsceneViewer/releases";

        internal static GameCutsceneBridge Bind(ManualLogSource logger)
        {
            using (var report = new StringWriter())
            {
                try
                {
                    var runtime = Assembly.Load("Assembly-CSharp").ManifestModule;
                    var path = Path.Combine(Paths.ManagedPath, "Assembly-CSharp.dll");
                    using (var metadata = ModuleDefinition.ReadModule(path))
                    {
                        // Metadata tokens from the DLL on disk must refer to the same module loaded by the game.
                        if (metadata.Mvid != runtime.ModuleVersionId)
                            throw new InvalidOperationException("The installed and loaded game assemblies have different module IDs.");

                        var members = new AssemblyMatcher(report).Match(metadata);
                        if (members != null)
                        {
                            var bridge = new GameCutsceneBridge(runtime, members);
                            logger.LogDebug(report.ToString());
                            logger.LogInfo($"Matched cutscene playback members (game module {metadata.Mvid}).");
                            return bridge;
                        }
                    }
                }
                catch (Exception ex)
                {
                    report.WriteLine(ex);
                }
                logger.LogWarning($"Could not bind cutscene playback members.\n{report}");
                return null;
            }
        }
    }
}
