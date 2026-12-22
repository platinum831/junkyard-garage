using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace JunkyardGarage
{
    /// <summary>
    /// Saves screenshots of the game as PNG files in the Screenshots folder.
    /// F12 saves one image. F11 runs a short preview tour of the game and then stops Play mode.
    /// The tour backs up and restores the save file, so it never costs the player progress.
    /// </summary>
    public sealed class ScreenshotHelper : MonoBehaviour
    {
        public const string TourFlagFileName = "jg-preview-tour.flag";

        private const KeyCode SingleKey = KeyCode.F12;
        private const KeyCode TourKey = KeyCode.F11;
        private const float FileWaitSeconds = 4f;

        private GameManager game;
        private bool tourRunning;
        private int shotsTaken;

        /// <summary>The folder next to the project (in a build: next to the game folder).</summary>
        public static string ScreenshotsFolder
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots")); }
        }

        /// <summary>The editor menu writes this file, then starts Play mode. The game reads it in Start.</summary>
        public static string TourFlagPath
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", TourFlagFileName)); }
        }

        public void Initialize(GameManager manager)
        {
            game = manager;
        }

        private void Start()
        {
            if (File.Exists(TourFlagPath))
            {
                try
                {
                    File.Delete(TourFlagPath);
                }
                catch (Exception)
                {
                    // The flag only starts the tour. A failed delete is harmless.
                }
                BeginTour();
            }
        }

        private void Update()
        {
            if (game == null || tourRunning)
            {
                return;
            }
            if (Input.GetKeyDown(SingleKey))
            {
                string fileName = "shot-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".png";
                StartCoroutine(TakeSingle(fileName));
            }
            else if (Input.GetKeyDown(TourKey))
            {
                BeginTour();
            }
        }

        private void BeginTour()
        {
            if (tourRunning || game == null)
            {
                return;
            }
            tourRunning = true;
            shotsTaken = 0;
            StartCoroutine(RunTour());
        }

        private IEnumerator TakeSingle(string fileName)
        {
            string path = Path.Combine(ScreenshotsFolder, fileName);
            yield return CaptureFile(path);
            if (File.Exists(path) && game.UI != null)
            {
                game.UI.ShowToast("Screenshot saved: " + fileName, 2.4f);
            }
        }

        /// <summary>Visits the main screens and saves one PNG for each.</summary>
        private IEnumerator RunTour()
        {
            // Keep the player's save safe: the tour starts a new game and buys vehicles.
            bool hadSave = SaveSystem.HasSave;
            byte[] saveBackup = null;
            if (hadSave)
            {
                try
                {
                    saveBackup = File.ReadAllBytes(SaveSystem.SavePath);
                }
                catch (Exception ex)
                {
                    hadSave = false;
                    Debug.LogWarning("Junkyard Garage: could not back up the save for the preview tour. " + ex.Message);
                }
            }

            Debug.Log("Junkyard Garage: preview tour started. Images go to " + ScreenshotsFolder);
            game.UI.ShowToast("Preview tour: taking screenshots...", 2f);

            // 01: title screen (wait for the toast to fade first).
            yield return Shot("tour-01-title.png", 2.8f);

            // 02: town on foot, start of a new game.
            game.StartNewGame();
            yield return Shot("tour-02-town-on-foot.png", 0.9f);

            // 03: garage, Tune tab.
            game.OpenGarage();
            yield return Shot("tour-03-garage-tune.png", 0.5f);

            // 04: garage, Vehicles tab (starter money: Wasp and Bruno show a shortfall note).
            game.UI.ShowGarageTab(true);
            yield return Shot("tour-04-garage-vehicles.png", 0.5f);

            // 05: job board.
            game.ClosePanel();
            game.OpenJobs();
            yield return Shot("tour-05-job-board.png", 0.5f);

            // 06: pause menu.
            game.ClosePanel();
            game.OpenPause();
            yield return Shot("tour-06-pause-menu.png", 0.5f);

            // 07: how to play.
            game.OpenHowToPlay();
            yield return Shot("tour-07-how-to-play.png", 0.5f);
            game.CloseHowToPlay();
            game.Resume();

            // 08 and 09: Daisy, third person and first person.
            game.EnterCar();
            yield return Shot("tour-08-daisy-third-person.png", 0.9f);
            game.Cam.ToggleCarCamera();
            yield return Shot("tour-09-daisy-first-person.png", 0.6f);
            game.Cam.ToggleCarCamera();

            // Tour money, so the two locked vehicles can be bought for the last images.
            game.OpenGarage();
            game.UI.ShowGarageTab(true);
            game.Data.money = 5000f;

            // 10 and 11: Wasp.
            game.BuyVehicle(VehicleCatalog.IndexOf("wasp"));
            game.ClosePanel();
            game.EnterCar();
            yield return Shot("tour-10-wasp-third-person.png", 0.9f);
            game.Cam.ToggleCarCamera();
            yield return Shot("tour-11-wasp-first-person.png", 0.6f);
            game.Cam.ToggleCarCamera();

            // 12 and 13: Bruno.
            game.OpenGarage();
            game.BuyVehicle(VehicleCatalog.IndexOf("bruno"));
            game.ClosePanel();
            game.EnterCar();
            yield return Shot("tour-12-bruno-third-person.png", 0.9f);
            game.Cam.ToggleCarCamera();
            yield return Shot("tour-13-bruno-first-person.png", 0.6f);
            game.Cam.ToggleCarCamera();

            // 14: garage, Vehicles tab with all three owned (wait for the toast to fade).
            game.OpenGarage();
            yield return Shot("tour-14-garage-all-vehicles.png", 4.5f);

            // Put the player's save back before Play mode stops.
            try
            {
                if (hadSave && saveBackup != null)
                {
                    File.WriteAllBytes(SaveSystem.SavePath, saveBackup);
                }
                else if (File.Exists(SaveSystem.SavePath))
                {
                    File.Delete(SaveSystem.SavePath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Junkyard Garage: could not restore the save after the preview tour. " + ex.Message);
            }

            Debug.Log("Junkyard Garage: preview tour done. " + shotsTaken + " images saved to " + ScreenshotsFolder);
            if (game.UI != null)
            {
                game.UI.ShowToast("Preview tour done: " + shotsTaken + " images in the Screenshots folder. Play mode stops now.", 1.2f);
            }
            yield return new WaitForSecondsRealtime(1.5f);

            tourRunning = false;
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>Waits, then saves one screenshot of the current view.</summary>
        private IEnumerator Shot(string fileName, float waitSeconds)
        {
            if (waitSeconds > 0f)
            {
                yield return new WaitForSecondsRealtime(waitSeconds);
            }
            yield return CaptureFile(Path.Combine(ScreenshotsFolder, fileName));
        }

        private IEnumerator CaptureFile(string path)
        {
            try
            {
                Directory.CreateDirectory(ScreenshotsFolder);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Junkyard Garage: could not make the Screenshots folder. " + ex.Message);
                yield break;
            }

            if (File.Exists(path))
            {
                try
                {
                    File.Delete(path);
                }
                catch (Exception)
                {
                    // The old image is replaced on most systems.
                }
            }

            ScreenCapture.CaptureScreenshot(path);

            // The file is written after the frame ends. Wait for it, but never hang the tour.
            float deadline = Time.realtimeSinceStartup + FileWaitSeconds;
            yield return null;
            while (!File.Exists(path) || new FileInfo(path).Length == 0)
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    Debug.LogWarning("Junkyard Garage: screenshot was not written: " + path);
                    yield break;
                }
                yield return null;
            }

            shotsTaken++;
            Debug.Log("Junkyard Garage: screenshot saved: " + path);
            yield return new WaitForSecondsRealtime(0.2f);
        }
    }
}
