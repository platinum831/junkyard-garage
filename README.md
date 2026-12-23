# Junkyard Garage — Unity rebuild

## Play the Windows build

[Download Junkyard Garage](https://raw.githubusercontent.com/platinum831/junkyard-garage/windows-download/Download%20Junkyard%20Garage.exe) for the complete installed vehicle set. The installer is unsigned. Open Roadmap.html locally for the current feature list. The original prototype notes below describe an earlier build.

## Rebuild the vehicle models

The 71 profiles use 65 replacements adapted from 46 [Poly Molly](https://polymolly.dev/) designs and six previously imported vehicles. Some profiles share a base mesh with different options or workshop fittings. The six retained imports, including the JCB, require the original local resources. The following commands only rebuild the 65 replacements.

From the project root with Python 3 and Unity closed, run

```sh
python -m pip install numpy pillow
python BakeOnlineFleet.py --download
```

This fetches the free models through the [official service](https://polymolly.dev/agents) using the recipes in Tools/Fleet. Run again without --download to use the local cache. Add --only 0 to rebuild just profile 0. Keep OnlineFleet and Assets/Resources/LocalFleet local under the [asset license](https://polymolly.dev/license). A checkout without those files uses fallback bodies. After importing in Unity, run **Junkyard > Verify fleet teardown and customization** to check the complete local collection.

## Original prototype notes

- **Built-in render pipeline.** The game has no need for URP features. Built-in has fewer packages and fewer setup steps for a desktop game. If you later want URP lighting, post effects, or better scaling to low-end hardware, that is a project-wide change and a good reason to switch.

## First-open checklist (Unity 2022.3)

1. In Unity Hub, choose **Add project from disk** and pick this repository folder. Open it with **Unity 2022.3 LTS**. If Hub asks to upgrade the project, say yes (any 2022.3 patch is fine).
2. Wait for the import to finish. The Console should show **no red errors**. If it does, open the **Project** window, double-click any red entry to see the file and line, and send me the message.
3. Check that Unity created `Assets/Scenes/Main.unity` and that **File > Build Settings** lists it as scene 0. `Assets/Editor/JunkyardProjectSetup.cs` should add it on first open. If it is missing, drag `Main.unity` into the Scenes In Build list.
4. Open `Main.unity` and press **Play**. The title screen should appear over an orbiting view of the town. The Game view should be **16:9** (for example 1920x1080); other shapes will crop the fixed-size panels.
5. Click **New game**, press **E** at Bay 01, and check the garage panel. Close it, press **F** near Daisy, drive one job, then press **F5** and check the toast says `Game saved.`.
6. Stop Play mode, press **Play** again, and click **Continue**. The save should load.

If a step fails, tell me: the exact Console text (red entries with file and line), what you clicked, and what you expected. A screenshot of a broken panel helps too.

## Preview screenshots (no build needed)

1. Open the project in Unity 2022.3 and set the Game view to **16:9** (for example 1920x1080) so the images are wide.
2. Choose **Junkyard Garage > Take preview screenshots (starts Play mode)** from the top menu. Or press **Play** yourself, then press **F11** in the Game view.
3. The tour visits 14 screens and saves one PNG for each in `Screenshots/` at the project root: title, town on foot, garage Tune tab, garage Vehicles tab, job board, pause menu, how to play, and Daisy, Wasp and Bruno in third person and first person, plus the Vehicles tab with all three owned.
4. When the tour ends, Play mode stops by itself. The tour starts a new game and adds tour cash, but it backs up your save file first and puts it back at the end.
5. Press **F12** at any time (for example while driving) to save one screenshot of the current view as `shot-YYYYMMDD-HHMMSS.png`. **Junkyard Garage > Open screenshots folder** opens the folder.

Send me the images and I will check the layout and fix what is wrong. If a screen looks broken, also send the Console text.

## Included so far

- Title screen with an orbiting town view, Continue, New Game, How to Play, and Quit.
- Town block: ring road, sidewalks, nine outer buildings, a park, scrap piles, fences, trees, streetlights, and a boundary around the playable area.
- Bay 01: a garage building and one bay pad.
- Three vehicles built in code, each with its own repairs, upgrades, paint, condition, and save slot:
  - **Daisy** (compact hatchback, $0, owned at start): the balanced starter.
  - **Bruno** (tow truck, $650): heavy and slow, 2,800 kg, strong brakes, dual rear wheels, flatbed with boom, cable, hook, headache rack, and amber roof beacons.
  - **Wasp** (motorcycle, $420): light and quick, 210 kg, 2 wheels in a line, top speed about 118 km/h, a rider in third person, and a lean into turns.
- Garage **Vehicles** tab: compare top speed, weight, wheel count, and drive; buy unowned vehicles; move an owned vehicle to Bay 01. A swap also resets the player to the bay on foot.
- Driving: arcade handling using WheelColliders (rear-wheel drive, front pull on Daisy, rear-driven bike with locked roll and visual lean), handbrake, third-person chase camera, first-person camera, speed readout, and automatic headlights at night. Camera anchors and tuning are per vehicle.
- On foot: walk, run, jump, enter and leave the car, open Bay 01, and open the job board.
- Repair and upgrades: four repairable parts (engine, body, tires, battery), three upgrade lines (engine, tires, suspension), and six paint colors.
- Visible changes: rust patches, wheel size, hood scoop, rear wing, and paint color.
- Jobs: six customers and routes, three offers at a time, pickup and drop-off marker, timer, bonus pay for time left, abandon option.
- Day and night: about 10 minutes per full day, moving sun and moon, changing sky, ambient light, fog, glowing windows, streetlights, and headlights.
- Save and load: JSON file with money, day, time, every vehicle's ownership, condition, upgrades, and paint, the selected vehicle, active job, job counts, and car and player positions. Autosave every 20 seconds and after changes, plus F5 and a Save Game button. Version 1 saves (Daisy only) load into Daisy's slot.
- Pause menu with Resume, Save, Reset Car to Bay 01, How to Play, Return to Title, and Quit.
- Preview screenshots: **F12** saves one PNG, **F11** runs a 14-screen tour, and a **Junkyard Garage** menu starts the tour and opens the `Screenshots/` folder. The tour keeps your save file safe.

## Not added yet

- More vehicles beyond Daisy, Bruno, and Wasp (for example garbage truck, fire truck, tanker, backhoe, monster truck).
- Vehicle jobs or cargo that needs a specific vehicle (the tow truck cannot tow yet).
- Deeper custom shop: two-tone paint, graphics, underglow, and other mods. Only single-color paint is here.
- More bays and building add-ons.
- Achievements and daily goals.
- Audio (engine, impacts, UI sounds, music). The scene has an AudioListener, but no sounds play yet.
- Gamepad support.
- Mac build. There is no Windows-only game code, so a Mac build should only need the usual Unity platform switch, but it has not been tried.

No multiplayer, accounts, or real-money shop were added.

## Run it

1. Install **Unity 2022.3 LTS**. The version in `ProjectSettings/ProjectVersion.txt` is `2022.3.20f1`; any 2022.3 LTS patch should open it, and a newer Unity version will ask to upgrade the project.
2. In Unity Hub, choose **Add project from disk** and select this repository folder.
3. Let Unity import and compile. On first open, the small editor script in `Assets/Editor/JunkyardProjectSetup.cs` sets the product and company name and adds `Assets/Scenes/Main.unity` to Build Settings. Unity should also create the missing default project settings files on first open.
4. Open `Assets/Scenes/Main.unity` if it is not already open, then press **Play**.
5. Use **File > Build Settings**, pick **Windows x86_64**, and build.

The scene is intentionally empty. The town, car, camera, UI, and game manager are all created in code by `GameBootstrap` when the scene starts. There are no prefabs or inspector links to set up.

## Controls

| Action | On foot | In the car |
| --- | --- | --- |
| Move / drive | `W A S D` or arrow keys | `W` / `S` accelerate, brake, reverse; `A` / `D` steer |
| Look | Mouse | — |
| Run / jump | `Shift`, `Space` | `Space` is the handbrake |
| Enter / leave car | `F` near your vehicle | `F` at low speed |
| Use garage or job board | `E` near them | `E` when stopped |
| Job board shortcut | `Tab` | `Tab` |
| Change camera | — | `C` (third person or first person) |
| Quick save | `F5` | `F5` |
| Pause / close panel / back | `Esc` | `Esc` |

## First five minutes

1. Press **E** at Bay 01 and repair Daisy. You start with $300. A full repair costs $261; you can also repair only some parts and save cash.
2. Walk to Daisy and press **F**. Drive south down the yard driveway and onto the ring road.
3. Press **Tab**, take a job, and follow the tall beam: cyan is the pickup, amber is the drop-off. Drive into the beam within the time limit to get paid.
4. Come back to Bay 01 to buy upgrades, or repaint Daisy for $40.
5. Open Bay 01 and use the **Vehicles** tab to buy Wasp ($420) or Bruno ($650). Repairs cost more on Bruno and less on Wasp, and each vehicle keeps its own condition, upgrades, and paint.
6. If the car gets stuck or flips, press **Esc** and choose **Reset car to Bay 01**.

## Save file

The save is written by `SaveSystem` to:

`Application.persistentDataPath/junkyard-garage-save.json`

On Windows this is normally:

`%USERPROFILE%\AppData\LocalLow\Junkyard Garage\Junkyard Garage\junkyard-garage-save.json`

Delete that file to start with no save. The game stores progress and vehicle and player poses, not physics motion. Loading drops the vehicle back on the ground at its saved position.

## Code map

| Area | Files |
| --- | --- |
| Startup and game flow | `Assets/Scripts/Core/GameBootstrap.cs`, `GameManager.cs`, `GameData.cs`, `SaveSystem.cs` |
| Materials and shaders | `Assets/Scripts/Core/Mat.cs`, `Assets/Resources/Shaders/*.shader` |
| Vehicle | `Assets/Scripts/Vehicles/VehicleCatalog.cs`, `VehicleVisualBuilder.cs`, `VehicleController.cs` |
| Player and camera | `Assets/Scripts/Player/PlayerController.cs`, `CameraDirector.cs` |
| Town | `Assets/Scripts/World/WorldBuilder.cs`, `WorldBuilder.Landmarks.cs`, `DayNightCycle.cs` |
| Jobs | `Assets/Scripts/World/JobCatalog.cs`, `JobMarker.cs` |
| UI | `Assets/Scripts/UI/UIFactory.cs`, `UIManager.cs`, `UIManager.Panels.cs` |
| Editor setup | `Assets/Editor/JunkyardProjectSetup.cs` |

All tuning numbers and key positions are in `GameBalance` in `GameData.cs`. Job routes and pay are in `JobCatalog.cs`. Town geometry is in `WorldBuilder*.cs` and must match those positions.

## Step plan

1. **Done:** vertical slice — town block, Bay 01, Daisy, repairs and upgrades, jobs, save and load, day and night.
2. **Done (first part):** three vehicles (Daisy, tow truck Bruno, motorcycle Wasp), per-vehicle tuning and saves, buying and a vehicle picker in the garage. **Next:** more body styles (garbage truck, fire truck, tanker, backhoe, monster truck) and jobs that need a specific vehicle.
3. **Town add-ons:** more bays, tools, and building upgrades, each with a cash price and a visible change.
4. **Achievements and daily goals:** unlock conditions, rewards, and a goals panel that resets each in-game day.
5. **Audio:** engine loop, tire and impact sounds, UI clicks, cash and job cues, and ambient town sound.
6. **Gamepad and Mac:** add gamepad input as an option, then build and check on macOS.

Deeper customization (two-tone, graphics, underglow, extra mods) fits naturally between steps 2 and 3.

## Test status

**What was checked**

- The runtime C# scripts (including the vehicle specs, Bruno and Wasp models, two-wheel physics path, save slot migration, the Vehicles tab, and the screenshot helper) compile with 0 errors and 0 warnings in a .NET 8 build against Unity reference assemblies (`UnityEngine.Modules` 2021.3.33 and `UnityEngine.UI` 2018.3.5.1). These are older than the 2022.3 target, so this is a strong type check, not a guarantee for every 2022.3 API. The editor scripts (`Assets/Editor`) also compile with 0 errors in a second build with `UNITY_EDITOR` set and small UnityEditor stubs.
- The project manifest is valid JSON, and the scene, scene meta, and build settings files are present and linked by the same GUID.
- Headless logic checks pass: `dotnet run --project Tools/HeadlessTests` runs 122 checks on the real save, catalog, economy and job code (with a small stand-in for Unity types). It needs .NET SDK 8. It covers save round trips, version 1 save migration, broken saves, new game state, repair and upgrade costs, and job offers. It does not cover Unity, physics, UI or visuals.

**What was not checked**

- Unity Editor was not available in this environment, so the project was **not opened, compiled by Unity, or run**.
- No one has played the build. Driving feel, WheelCollider tuning, camera framing, UI layout, text sizes, sign billboard sizes, shader look, day/night timing, and save/load at runtime are all unverified.
- Bruno and Wasp are new and untested in Unity: their model proportions, first-person eye positions, bike stability and lean, truck braking and turning, the garage Vehicles tab layout, and save migration from a version 1 save all need a Play-mode check.
- The shaders, the scene file, and the editor setup script were not compiled or loaded by Unity. The editor setup script only received a separate syntax check against stubs.
- No Windows build or Mac build was made.
- The screenshot helper and preview tour (F11, F12, and the Junkyard Garage menu) were not run in Unity. They type-check only. The first real run will show if the tour timing, the `Screenshots/` folder location, or the save backup and restore need changes.

Please run it and tell me what breaks or feels wrong. The first things to check are console errors on Play, the title screen layout, opening Bay 01, entering Daisy, one complete job with a save and Continue, then the Vehicles tab (buy Wasp and Bruno, drive both, save and Continue).
