using System.Collections.Generic;
using BharatOpenWorld.CameraSystem;
using BharatOpenWorld.Environment;
using BharatOpenWorld.Optimization;
using BharatOpenWorld.Player;
using BharatOpenWorld.SaveSystem;
using BharatOpenWorld.UI;
using BharatOpenWorld.Vehicles;
using BharatOpenWorld.Weather;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BharatOpenWorld.Core
{
    /// <summary>
    /// Root scene orchestrator booting the complete playable Indian village vertical slice.
    /// Auto-builds missing runtime objects so pressing Play in either the generated scene or an empty scene works immediately.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Scene References (Optional — auto-built if empty)")]
        [SerializeField] private PlayerController player;
        [SerializeField] private VehicleController heroVehicle;
        [SerializeField] private ThirdPersonCameraController cameraController;
        [SerializeField] private Light sunLight;
        [SerializeField] private RuntimeAnimatorController playerAnimatorController;

        [Header("Vertical Slice Settings")]
        [SerializeField] private int worldSeed = 1947;
        [SerializeField] private bool showPerformanceOverlay = true;
        [SerializeField] private bool autoQualityAdjustment = true;

        private MaterialLibrary _materials;
        private WorldChunkManager _chunkManager;
        private VillageWorldBuilder _worldBuilder;
        private VehicleInteraction _vehicleInteraction;
        private EnvironmentLightingController _lighting;
        private GraphicsQualityManager _qualityManager;
        private MobileHudController _hud;
        private AudioSource _ambientSource;
        private AudioSource _uiSource;
        private AudioClip _uiClickClip;
        private GameSaveData _saveData;
        private ControlMode _controlMode = ControlMode.OnFoot;
        private bool _isPaused;

        public ControlMode CurrentMode => _controlMode;
        public bool IsPaused => _isPaused;
        public PlayerController Player => player;
        public VehicleController HeroVehicle => heroVehicle;

        private void Awake()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Application.runInBackground = false;
            EnsureEventSystem();

            _saveData = SaveManager.LoadOrCreate();
            _materials = new MaterialLibrary();
            _chunkManager = new WorldChunkManager(64f);

            EnsureWorld();
            EnsureCameraAndSun();
            EnsurePlayerAndVehicle();
            EnsureSystems();
            EnsureHud();

            ApplySavedSettings();
        }

        private void OnDestroy()
        {
            _materials?.Dispose();
        }

        private void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null) return;
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();
        }

        private void EnsureWorld()
        {
            var existingWorld = GameObject.Find("World_IndianVillage");
            if (existingWorld != null && _worldBuilder == null)
            {
                // World already baked by Editor tool — gather point lights for dusk toggle.
                _worldBuilder = new VillageWorldBuilder(_materials, existingWorld.transform);
                var existingLights = existingWorld.GetComponentsInChildren<Light>(true);
                for (int i = 0; i < existingLights.Length; i++)
                {
                    if (existingLights[i].type == LightType.Point)
                        _worldBuilder.StreetLampLights.Add(existingLights[i]);
                }
                return;
            }

            var worldRoot = new GameObject("World_IndianVillage");
            _worldBuilder = new VillageWorldBuilder(_materials, worldRoot.transform);
            _worldBuilder.BuildVillage(worldSeed, _chunkManager);
        }

        private void EnsureCameraAndSun()
        {
            if (cameraController == null)
            {
                var mainCam = Camera.main;
                if (mainCam == null)
                {
                    var camGo = new GameObject("Main Camera");
                    mainCam = camGo.AddComponent<Camera>();
                }
                cameraController = mainCam.GetComponent<ThirdPersonCameraController>();
                if (cameraController == null)
                    cameraController = mainCam.gameObject.AddComponent<ThirdPersonCameraController>();
                if (mainCam.GetComponent<AudioListener>() == null)
                    mainCam.gameObject.AddComponent<AudioListener>();
            }

            if (sunLight == null)
            {
                var existingSun = GameObject.Find("Directional Light");
                if (existingSun != null) sunLight = existingSun.GetComponent<Light>();
            }
            if (sunLight == null)
            {
                var sunGo = new GameObject("Directional Light");
                sunLight = sunGo.AddComponent<Light>();
                sunLight.type = LightType.Directional;
                sunLight.shadows = LightShadows.Soft;
                sunLight.shadowStrength = 0.72f;
                sunLight.shadowBias = 0.04f;
                sunLight.shadowNormalBias = 0.4f;
            }
        }

        private void EnsurePlayerAndVehicle()
        {
            var layout = _worldBuilder.Layout ?? VillageLayoutGenerator.Generate(worldSeed);

            if (player == null)
                player = FindObjectOfType<PlayerController>();
            if (player == null)
            {
                Vector3 pSpawn = new Vector3(layout.PlayerSpawn.X, WorldTerrainMath.SampleHeight(layout.PlayerSpawn.X, layout.PlayerSpawn.Z) + 0.05f, layout.PlayerSpawn.Z);
                player = EntityBuilder.BuildPlayer(_materials, pSpawn, layout.PlayerSpawnYawDeg, playerAnimatorController);
            }

            if (heroVehicle == null)
                heroVehicle = FindObjectOfType<VehicleController>();
            if (heroVehicle == null)
            {
                Vector3 vSpawn = new Vector3(layout.VehicleSpawn.X, WorldTerrainMath.SampleHeight(layout.VehicleSpawn.X, layout.VehicleSpawn.Z) + 0.55f, layout.VehicleSpawn.Z);
                heroVehicle = EntityBuilder.BuildVillageSUV(_materials, vSpawn, layout.VehicleSpawnYawDeg);
            }

            heroVehicle.BindCollisionShakeCallback(intensity => cameraController?.AddShake(intensity));

            _vehicleInteraction = new VehicleInteraction(player, cameraController);
            _vehicleInteraction.RegisterVehicle(heroVehicle);

            cameraController.SetTarget(player.transform, false, true);
        }

        private void EnsureSystems()
        {
            _lighting = gameObject.AddComponent<EnvironmentLightingController>();
            _lighting.Initialize(sunLight, cameraController.GetComponent<Camera>(), _worldBuilder.StreetLampLights, _saveData.timeOfDayHours);

            _qualityManager = gameObject.AddComponent<GraphicsQualityManager>();
            _qualityManager.Initialize(cameraController.GetComponent<Camera>(), (GraphicsPreset)_saveData.graphicsPreset, _saveData.autoQualityEnabled);

            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.clip = SimpleAudioSynthesizer.CreateAmbientWindClip();
            _ambientSource.loop = true;
            _ambientSource.volume = 0.24f;
            _ambientSource.playOnAwake = true;
            _ambientSource.Play();

            _uiClickClip = SimpleAudioSynthesizer.CreateUiClickClip();
            _uiSource = gameObject.AddComponent<AudioSource>();
            _uiSource.playOnAwake = false;
        }

        private void EnsureHud()
        {
            _hud = gameObject.AddComponent<MobileHudController>();
            _hud.Initialize(this, _worldBuilder.Layout ?? VillageLayoutGenerator.Generate(worldSeed));
            _hud.SetPerfOverlayVisible(showPerformanceOverlay);
        }

        private void ApplySavedSettings()
        {
            AudioListener.volume = _saveData.masterVolume;
            _hud.ApplySettings(_saveData.touchSensitivity, _saveData.uiScale, _saveData.graphicsPreset, _saveData.autoQualityEnabled, _saveData.masterVolume);
        }

        private void Update()
        {
            if (_isPaused) return;

            float dt = Time.deltaTime;
            GameInputState input = _hud.SampleInput(_controlMode);

            if (input.EnterExitVehiclePressed)
            {
                PlayUiClick();
                _controlMode = _vehicleInteraction.HandleEnterExitRequest(_controlMode);
                _hud.SetControlMode(_controlMode);
            }

            if (input.InteractPressed && _controlMode == ControlMode.OnFoot)
            {
                if (_vehicleInteraction.NearbyVehicle != null)
                {
                    PlayUiClick();
                    _controlMode = _vehicleInteraction.HandleEnterExitRequest(_controlMode);
                    _hud.SetControlMode(_controlMode);
                }
            }

            if (_controlMode == ControlMode.OnFoot)
            {
                player.TickPlayer(input, cameraController.YawDeg, dt);
                _vehicleInteraction.RefreshProximityPrompt();
                cameraController.StepCamera(input.LookDelta, player.HorizontalSpeed, dt);
            }
            else if (_controlMode == ControlMode.InVehicle)
            {
                player.TickPlayer(default, cameraController.YawDeg, dt);
                var activeV = _vehicleInteraction.ActiveVehicle;
                if (activeV != null && input.HeadlightTogglePressed)
                {
                    PlayUiClick();
                    activeV.ToggleHeadlights();
                }
                float speedMps = activeV != null ? activeV.SpeedMps : 0f;
                cameraController.StepCamera(input.LookDelta, speedMps, dt);
            }

            // Stream distant trees/props around whichever entity the player controls.
            Vector3 focusPos = _controlMode == ControlMode.InVehicle && _vehicleInteraction.ActiveVehicle != null
                ? _vehicleInteraction.ActiveVehicle.transform.position
                : player.transform.position;
            var profile = _qualityManager.ActiveProfile;
            _chunkManager.TickStreaming(focusPos, profile.ChunkLoadRadius, profile.ChunkUnloadRadius, Time.time);

            _hud.UpdateTelemetry(
                player.HealthNormalized,
                player.StaminaNormalized,
                _vehicleInteraction.NearbyVehicle,
                _vehicleInteraction.ActiveVehicle,
                focusPos,
                _controlMode == ControlMode.InVehicle && _vehicleInteraction.ActiveVehicle != null
                    ? _vehicleInteraction.ActiveVehicle.transform.eulerAngles.y
                    : player.transform.eulerAngles.y,
                _qualityManager.SmoothedFps,
                _qualityManager.ManagedMemoryMb,
                _qualityManager.CurrentPreset,
                _lighting.TimeOfDayHours);
        }

        private void FixedUpdate()
        {
            if (_isPaused) return;
            GameInputState input = _controlMode == ControlMode.InVehicle ? _hud.LastInputSnapshot : default;
            heroVehicle?.StepVehiclePhysics(input, Time.fixedDeltaTime);
        }

        // --- Public UI Actions ---

        public void TogglePause()
        {
            PlayUiClick();
            _isPaused = !_isPaused;
            Time.timeScale = _isPaused ? 0f : 1f;
            _hud.SetPaused(_isPaused);
        }

        public void SetGraphicsPreset(GraphicsPreset preset)
        {
            PlayUiClick();
            _saveData.graphicsPreset = (int)preset;
            _qualityManager.ApplyPreset(preset);
        }

        public void SetAutoQuality(bool enabled)
        {
            PlayUiClick();
            autoQualityAdjustment = enabled;
            _saveData.autoQualityEnabled = enabled;
            _qualityManager.SetAutoQuality(enabled);
        }

        public void SetMasterVolume(float volume)
        {
            _saveData.masterVolume = Mathf.Clamp01(volume);
            AudioListener.volume = _saveData.masterVolume;
        }

        public void SetTouchSensitivity(float sens)
        {
            _saveData.touchSensitivity = Mathf.Clamp(sens, 0.3f, 2.5f);
            _hud.SetLookSensitivity(_saveData.touchSensitivity);
        }

        public void SetTimeOfDayPreset(float hours)
        {
            PlayUiClick();
            _lighting?.SetTimeOfDay(hours);
            _saveData.timeOfDayHours = hours;
        }

        public void RespawnAtVillage()
        {
            PlayUiClick();
            var layout = _worldBuilder.Layout ?? VillageLayoutGenerator.Generate(worldSeed);
            if (_controlMode == ControlMode.InVehicle)
            {
                _vehicleInteraction.ExitActiveVehicle();
                _controlMode = ControlMode.OnFoot;
                _hud.SetControlMode(_controlMode);
            }
            Vector3 pSpawn = new Vector3(layout.PlayerSpawn.X, WorldTerrainMath.SampleHeight(layout.PlayerSpawn.X, layout.PlayerSpawn.Z) + 0.1f, layout.PlayerSpawn.Z);
            Vector3 vSpawn = new Vector3(layout.VehicleSpawn.X, WorldTerrainMath.SampleHeight(layout.VehicleSpawn.X, layout.VehicleSpawn.Z) + 0.65f, layout.VehicleSpawn.Z);
            player.TeleportTo(pSpawn, layout.PlayerSpawnYawDeg);
            heroVehicle.TeleportTo(vSpawn, layout.VehicleSpawnYawDeg);
            cameraController.SetTarget(player.transform, false, true);
            if (_isPaused) TogglePause();
        }

        public void SaveGameState()
        {
            PlayUiClick();
            Vector3 p = player.transform.position;
            Vector3 v = heroVehicle.transform.position;
            _saveData.playerX = p.x;
            _saveData.playerY = p.y;
            _saveData.playerZ = p.z;
            _saveData.playerYawDeg = player.transform.eulerAngles.y;
            _saveData.playerHealth = player.CurrentHealth;
            _saveData.wasInVehicle = _controlMode == ControlMode.InVehicle;
            _saveData.vehicleX = v.x;
            _saveData.vehicleY = v.y;
            _saveData.vehicleZ = v.z;
            _saveData.vehicleYawDeg = heroVehicle.transform.eulerAngles.y;
            _saveData.timeOfDayHours = _lighting != null ? _lighting.TimeOfDayHours : 9.6f;

            bool ok = SaveManager.Save(_saveData);
            _hud.ShowToast(ok ? "Game Saved" : "Save Failed");
        }

        public void LoadGameState()
        {
            PlayUiClick();
            _saveData = SaveManager.LoadOrCreate();
            if (_controlMode == ControlMode.InVehicle)
            {
                _vehicleInteraction.ExitActiveVehicle();
                _controlMode = ControlMode.OnFoot;
            }
            player.TeleportTo(new Vector3(_saveData.playerX, _saveData.playerY + 0.08f, _saveData.playerZ), _saveData.playerYawDeg);
            player.SetHealth(_saveData.playerHealth);
            heroVehicle.TeleportTo(new Vector3(_saveData.vehicleX, _saveData.vehicleY + 0.15f, _saveData.vehicleZ), _saveData.vehicleYawDeg);
            _lighting?.SetTimeOfDay(_saveData.timeOfDayHours);
            ApplySavedSettings();
            if (_saveData.wasInVehicle)
            {
                _vehicleInteraction.EnterVehicle(heroVehicle);
                _controlMode = ControlMode.InVehicle;
            }
            _hud.SetControlMode(_controlMode);
            _hud.ShowToast("Save Loaded");
            if (_isPaused) TogglePause();
        }

        public void TogglePerfOverlay()
        {
            PlayUiClick();
            showPerformanceOverlay = !showPerformanceOverlay;
            _hud.SetPerfOverlayVisible(showPerformanceOverlay);
        }

        public void PlayUiClick()
        {
            if (_uiSource != null && _uiClickClip != null)
                _uiSource.PlayOneShot(_uiClickClip, 0.55f);
        }
    }
}
