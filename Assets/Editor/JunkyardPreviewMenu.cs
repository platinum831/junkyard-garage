#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace JunkyardGarage.EditorTools
{
    /// <summary>Menu items that start the screenshot preview and open the Screenshots folder.</summary>
    public static class JunkyardPreviewMenu
    {
        [MenuItem("Junkyard Garage/Take preview screenshots (starts Play mode)")]
        public static void TakePreviewScreenshots()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.Log("Junkyard Garage: Play mode is already on. Press F11 in the Game view for the preview tour, or F12 for one screenshot.");
                return;
            }

            Directory.CreateDirectory(ScreenshotHelper.ScreenshotsFolder);
            string flag = ScreenshotHelper.TourFlagPath;
            Directory.CreateDirectory(Path.GetDirectoryName(flag));
            File.WriteAllText(flag, "tour");
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Junkyard Garage/Open screenshots folder")]
        public static void OpenScreenshotsFolder()
        {
            string folder = ScreenshotHelper.ScreenshotsFolder;
            Directory.CreateDirectory(folder);
            EditorUtility.RevealInFinder(folder);
        }
    }
}
#endif
