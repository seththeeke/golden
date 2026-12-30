using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Golden.Editor
{
    /// <summary>Player builds run by `node scripts/unity.mjs build` (docs/specs/00-foundation.md rule 3.4.7).</summary>
    public static class BuildPlayer
    {
        public const string PlaygroundScene = "Assets/Scenes/Playground/Playground.unity";
        public const string DevelopmentPath = "Builds/Development/Golden.app";

        /// <summary>Builds the playground as a macOS development player.</summary>
        public static void Development()
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { PlaygroundScene },
                locationPathName = DevelopmentPath,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.Development,
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException($"Development build {report.summary.result}: {report.summary.totalErrors} error(s)");
            }
        }
    }
}
