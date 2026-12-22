#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;

namespace JunkyardGarage.EditorTools
{
    /// <summary>Sets the window name and makes sure Main.unity is in Build Settings on first open.</summary>
    [InitializeOnLoad]
    public static class JunkyardProjectSetup
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";

        static JunkyardProjectSetup()
        {
            EditorApplication.delayCall += Apply;
        }

        private static void Apply()
        {
            if (PlayerSettings.productName != "Junkyard Garage")
            {
                PlayerSettings.productName = "Junkyard Garage";
            }
            if (PlayerSettings.companyName != "Junkyard Garage")
            {
                PlayerSettings.companyName = "Junkyard Garage";
            }

            EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
            for (int i = 0; i < current.Length; i++)
            {
                if (current[i].path == ScenePath && current[i].enabled)
                {
                    return;
                }
            }

            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(current);
            bool found = false;
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == ScenePath)
                {
                    scenes[i].enabled = true;
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
#endif
