using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;

namespace JunkyardGarage.EditorTools
{
    public static class WindowsPreview
    {
        [MenuItem("Junkyard Garage/Build Windows preview")]
        public static void Build()
        {
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Windows"));
            Directory.CreateDirectory(folder);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                target = BuildTarget.StandaloneWindows64,
                locationPathName = Path.Combine(folder, "Junkyard Garage.exe"),
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("Windows build failed: " + report.summary.result);
            Debug.Log("Windows preview built at " + folder);
        }
    }
}
