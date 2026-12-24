# Bharat Open World (Unity URP Android)

Playable third-person open-world **Indian Village Vertical Slice** built for **Android (URP)** and calibrated for mid-range hardware such as the **TECNO Camon 20 Pro (8 GB RAM, MediaTek Dimensity series, 30–60 FPS)**.

> **Honest Status Note:** All C# scripts, shaders, procedural PBR textures, audio synthesizer, scene/prefab builders, and Android APK build automation are implemented and verified with `.NET 8` compilation + 20 automated simulation unit tests. Because Unity Editor is not installed on this remote Linux build VM, **no APK has been built yet** and **Unity Play Mode / on-device Android testing must be run next** using the steps below.

---

## Opening & Building the Vertical Slice in Unity

1. **Install Unity 2022.3 LTS** (recommended `2022.3.42f1` or newer `2022.3.x`) via **Unity Hub** with modules:
   - **Android Build Support**
   - **OpenJDK** + **Android SDK & NDK Tools**
2. In Unity Hub, click **Add → Add project from disk** and select `/home/antigravity/BharatOpenWorld`.
3. Once Unity finishes importing `Packages/manifest.json`:
   - Click menu: **`Bharat Open World → 1. Build Complete Vertical Slice Scene`**
     - Creates `Assets/Settings/BharatURP_Mobile.asset` + renderer
     - Configures tags/layers (`Vehicle`, `Player`, `Environment`)
     - Builds `Assets/Animations/PlayerAnimator.controller`
     - Saves `PlayerCharacter.prefab` & `VillageSUV.prefab`
     - Creates `Assets/Scenes/IndianVillage_VerticalSlice.unity` and adds it to Build Settings
4. Press **Play** in the Editor to explore immediately (keyboard/mouse fallback is enabled automatically!).
5. To configure and build the Android APK:
   - Click **`Bharat Open World → 2. Configure Android (TECNO Camon 20 Pro)`**
   - Click **`Bharat Open World → 3. Build Android APK`**
   - Output: `Builds/Android/BharatOpenWorld_VerticalSlice.apk`

Headless CLI build (on a machine with Unity + license):
```bash
unity -batchmode -nographics -quit -projectPath . \
  -executeMethod BharatOpenWorld.EditorTools.AndroidBuildTool.BuildApk \
  -logFile build_android.log
```

---

## Controls

### Mobile Touch (Android)
- **On-Foot:** Left virtual joystick (push outer ring to auto-sprint) | Right-screen drag to rotate camera | `JUMP`, `RUN`, `USE`, `DRIVE`
- **Vehicle:** Left `◀` / `▶` steer buttons | Right `GAS`, `BRK/REV` (GTA-style brake then reverse), `H-BRK`, `HORN`, `LIGHT`, `EXIT`

### Unity Editor Keyboard / Mouse Fallback
- **On-Foot:** `WASD` move | `Shift` sprint | `Space` jump | `E` enter SUV | **Right-Mouse Drag** rotate camera | `Esc` pause
- **Vehicle:** `W`/`S` gas & brake/reverse | `A`/`D` steer | `Space` handbrake | `H` horn | `L` headlights | `E` exit SUV

---

## Optional External Assets (To Upgrade From Procedural Prototypes)

The vertical slice runs with **zero external asset dependencies** using built-in procedural meshes, textures, normal maps, and synthesized PCM audio. To upgrade visual realism later:

1. **Human Character (`Assets/Models/Player/`):** Download a rigged humanoid + Idle/Walk/Run/Sprint/Jump/Fall/Driving FBX clips from **Mixamo** → set Rig to **Humanoid** → assign clips to states in `Assets/Animations/PlayerAnimator.controller`.
2. **Vehicles (`Assets/Models/Vehicles/`):** Import low/mid-poly Indian cars/SUVs/autos/motorcycles (15k–40k tris, separated wheel meshes) → attach `VehicleController`, 4× `WheelCollider`s, and a `VehicleConfig` ScriptableObject.
3. **PBR Textures & Audio (`Assets/Textures/`, `Assets/Audio/`):** Replace procedural textures with ASTC-compressed 512–1024 px CC0 textures (e.g., Poly Haven) and real engine/horn/ambient village audio recordings.
4. **Never** check proprietary paid assets into public repositories.

---

## Project Structure & Testing

```
Assets/
  Animations/         # Generated Animator Controller
  Audio/              # Drop external foley clips here (runtime synth active now)
  Editor/             # One-click scene builder & Android APK build pipeline
  Materials/
  Models/
  Prefabs/            # Player/, Vehicles/, Buildings/, Environment/
  Scenes/             # IndianVillage_VerticalSlice.unity
  Scripts/
    AI/               # Step 8 (NOT STARTED)
    Camera/           # ThirdPersonCameraModel + Controller
    Core/             # CoreTypes, GameBootstrap, EntityBuilder, Textures, Materials, Audio
    Environment/      # WorldTerrainMath, VillageLayoutGenerator, WorldBuilder, ChunkManager
    Missions/         # Step 9 (NOT STARTED)
    Optimization/     # AdaptivePerformanceModel, GraphicsQualityManager, SimpleObjectPool
    Player/           # PlayerLocomotionModel, PlayerController, PlayerVisualAnimator
    SaveSystem/       # SaveDataSchema, SaveManager (atomic JSON)
    Settings/
    UI/               # TouchInputMath, MobileControls, MobileHudController
    Vehicles/         # VehicleConfig, DrivetrainModel, VehicleController, VehicleInteraction
    Weather/          # EnvironmentLightingController (day-night baseline)
  Shaders/            # VertexColorLit.shader (URP mobile terrain)
  Textures/
  UI/
Tests~/               # Ignored by Unity; .NET 8 unit tests + Unity API compile-check
```

Run automated checks locally with `.NET 8`:
```bash
dotnet run --project Tests~/BharatOpenWorld.CoreTests.csproj
dotnet build Tests~/BharatOpenWorld.UnityCompileCheck.csproj
```

---

## Standalone Native Android APK (`NativeAndroid~/`)

In addition to the Unity URP project at the root of this repository, [`NativeAndroid~/`](NativeAndroid~/) contains a **standalone native Java + OpenGL ES 2.0/3.0 Android port** of the Indian village vertical slice (ignored by Unity via the `~` suffix).

- **Prebuilt Signed Debug APK (Direct Download):** [**Download `BharatOpenWorld_Native.apk`**](https://github.com/Vin9424/bharat-open-world/raw/main/Releases~/BharatOpenWorld_Native.apk) (~49 KB, `minSdk 24`, `targetSdk 34`, APK Signature Scheme v2 + v3 verified). Also see the [**v0.1.0-native Release notes**](https://github.com/Vin9424/bharat-open-world/releases/tag/v0.1.0-native).
- **Important distinction:** This APK is the standalone OpenGL ES port — **not** the Unity URP build. To build the full Unity URP APK in the cloud without a PC, add `UNITY_LICENSE`, `UNITY_EMAIL`, and `UNITY_PASSWORD` secrets and run the `.github/workflows/build-unity-android.yml` workflow.
- **Note:** On-device testing on a TECNO Camon 20 Pro has not yet been run by the build environment. If Android asks to allow installing unknown apps when opening the `.apk`, confirm the prompt to install.
