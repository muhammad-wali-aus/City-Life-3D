# City Life 3D  (Unity 2022.3.62f3)

A low-poly third-person open city sandbox: walk, run, jump, drive real 3D cars, dodge traffic, and earn money on delivery jobs.
All art is real 3D models (Kenney CC0 kits) – no cube cities.

## 1. Install & run (5 minutes)

1. Install **Unity 2022.3.62f3** (Unity Hub) – Built-in Render Pipeline, no extra modules needed for Play mode.
2. Unity Hub → **Add project from disk** → select this `CityLife3D` folder.
3. Open it. Unity downloads the **glTFast** package (needed for the `.glb` models) and imports ~160 models. The first import takes a few minutes.
4. When import finishes, the project **builds the game scene automatically** (progress bar "City Life 3D"). When the "scene has been built" dialog appears, press **Play**.
   * Scene file: `Assets/Scenes/CityLife3D.unity` (also added to Build Settings).
   * If nothing happens: menu **City Life 3D → Build Game Scene**.
5. Optional Windows build: menu **City Life 3D → Build Windows Executable** (needs *Windows Build Support* installed) → `Builds/CityLife3D/CityLife3D.exe`.

## 2. Controls

| Key | Action |
|---|---|
| W A S D | Move / drive |
| Mouse | Look (camera) |
| Shift | Run |
| Space | Jump · handbrake (in car) |
| E | Enter / exit nearest car (stand next to it) |
| F | Start a delivery job (at a blue depot beam) |
| R | Reset / un-flip car |
| H | Horn |
| C | Cycle camera: chase / far / hood |
| Backspace | Cancel current job |
| Esc | Pause menu |

## 3. How to play
* You start on a sidewalk next to three parked cars. Press **E** next to one to drive.
* Blue beams on the minimap and in the world are **job depots** (Joe's Pizza, Parcel Post, Burger Barn). Stand near one and press **F**.
* A yellow beam marks the **drop-off** (7 destinations; at least 90 m away). Reach it (slow down below ~45 km/h) to get paid. Faster than the par time = bonus money.
* Money is saved between sessions.

## 4. What's in the project

```
Assets/
  Models/        Kenney glTF models (cars, characters, commercial, suburban, roads, nature)
  Resources/     Audio (generated WAVs + city ambience), Fonts
  Scripts/
    Core/        CityLayout (grid shared by editor+runtime), GameManager, GameSettings, AudioManager
    Player/      PlayerController, CameraController, InteractionSystem
    Vehicles/    VehicleController (WheelCollider car, speedometer data, reset, horn, engine audio)
    AI/          TrafficCar/TrafficManager, TrafficLights, Pedestrian/PedestrianManager
    Missions/    Mission (abstract), DeliveryMission, MissionManager, depots/locations
    UI/          GameUI (menu/settings/controls/pause/HUD/toasts), UIFactory, Minimap
    World/       Marker behaviours
  Editor/        CityBuilder (generates the whole scene; menu "City Life 3D")
  Materials/ Prefabs/ Scenes/   (generated)
```
* **City**: 25×25 tile grid (300 m × 300 m), 16 blocks – residential, downtown towers, shops with parking, gas station with canopy/pumps, two parks; ring road, crosswalks, streetlights, working traffic lights, forest backdrop.
* **Traffic**: 16 AI cars on right-hand lanes, obey lights, brake for obstacles. **Pedestrians**: 36 animated NPCs on sidewalk graph. Both are kinematic/lightweight.
* **Performance for old PCs**: shared materials + static batching, Gamma colour space, no real-time GI, 3 graphics presets (Settings → Graphics: Low disables shadows & shortens view distance), minimap rendered every other frame.

## 5. Extending
* **New mission type**: derive from `Mission` (see `DeliveryMission`), fill `objectives`, add a start trigger in `MissionManager`.
* **More cars**: add the model name to `TrafficCarNames` / `BuildParkedPlayerCars` in `Assets/Editor/CityBuilder.Actors.cs`, rebuild the scene.
* **Change the city**: edit `Assets/Scripts/Core/CityLayout.cs` (road lines + block types) and re-run *Build Game Scene*.
* The builder is safe to re-run; it recreates the scene and prefabs.

## 6. Troubleshooting
* **Models are pink / scene not built**: open *Window → Package Manager*, check **glTFast** is installed (else *+ → Add package by name → `com.unity.cloud.gltfast`*), wait for the import, run *City Life 3D → Build Game Scene*.
* **Console shows compile errors**: please send them – the project was written and syntax-checked outside the Unity editor (see below).
* **Characters don't animate**: select a character `.glb` → Inspector → glTFast importer → *Animation: Legacy*.
* **Car handling too twitchy/slow**: tweak the public fields on `VehicleController`.

## 7. Honest status
Authored without a Unity editor available, so it has been syntax-checked but **not compiled or play-tested in Unity**, and no `.exe` is included (needs Unity + Windows Build Support). Expect to do a short tuning pass (handling, spawn positions). Ambient occlusion needs the Post Processing package and is not included.
