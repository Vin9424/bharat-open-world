using BharatOpenWorld.Core;
using BharatOpenWorld.Environment;
using BharatOpenWorld.Vehicles;
using UnityEngine;
using UnityEngine.UI;

namespace BharatOpenWorld.UI
{
    /// <summary>
    /// Responsive Android-first HUD, multi-touch control rig, zero-extra-camera radar minimap,
    /// vehicle speedometer, interaction prompt, FPS telemetry, and pause/settings menu.
    /// Uses built-in runtime fonts so no TMP Essentials import modal blocks first play.
    /// </summary>
    public class MobileHudController : MonoBehaviour
    {
        private GameBootstrap _game;
        private Canvas _canvas;
        private CanvasScaler _scaler;
        private Font _font;

        private GameObject _onFootPanel;
        private GameObject _vehiclePanel;
        private GameObject _pauseOverlay;
        private GameObject _perfBadgeGo;
        private GameObject _drivePromptGo;

        private VirtualJoystick _joystick;
        private TouchLookZone _lookZone;
        private HoldButton _sprintBtn;
        private TapActionButton _jumpBtn;
        private TapActionButton _interactBtn;
        private TapActionButton _enterVehicleBtn;

        private HoldButton _steerLeftBtn;
        private HoldButton _steerRightBtn;
        private HoldButton _gasBtn;
        private HoldButton _brakeBtn;
        private HoldButton _handbrakeBtn;
        private HoldButton _hornBtn;
        private TapActionButton _headlightBtn;
        private TapActionButton _exitVehicleBtn;

        private Image _healthFill;
        private Image _staminaFill;
        private Text _drivePromptText;
        private Text _speedText;
        private Text _gearText;
        private Text _perfText;
        private Text _clockText;
        private Text _toastText;
        private float _toastTimer;

        private RectTransform _minimapArrow;
        private RectTransform _minimapVehicleDot;
        private float _minimapHalfWorld = GameConstants.WorldHalfSize;
        private float _minimapSizePx = 152f;
        private Texture2D _minimapTex;

        private Slider _volumeSlider;
        private Slider _sensSlider;
        private Text _qualityLabel;

        public GameInputState LastInputSnapshot { get; private set; }

        private static readonly Color PanelDark = new Color(0.06f, 0.08f, 0.11f, 0.62f);
        private static readonly Color AccentSaffron = new Color(0.95f, 0.50f, 0.14f, 0.92f);
        private static readonly Color AccentGreen = new Color(0.18f, 0.68f, 0.36f, 0.90f);
        private static readonly Color AccentRed = new Color(0.84f, 0.22f, 0.18f, 0.88f);
        private static readonly Color BtnTranslucent = new Color(0.12f, 0.15f, 0.20f, 0.62f);

        public void Initialize(GameBootstrap game, VillageLayoutData layout)
        {
            _game = game;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

            BuildCanvas();
            BuildTouchLookLayer();
            BuildTopHud(layout);
            BuildOnFootControls();
            BuildVehicleControls();
            BuildDrivePrompt();
            BuildPauseMenu();

            SetControlMode(ControlMode.OnFoot);
        }

        private void OnDestroy()
        {
            if (_minimapTex != null) Destroy(_minimapTex);
        }

        public void ApplySettings(float sensitivity, float uiScale, int graphicsPreset, bool autoQuality, float masterVolume)
        {
            SetLookSensitivity(sensitivity);
            if (_scaler != null)
                _scaler.scaleFactor = Mathf.Clamp(uiScale, 0.75f, 1.35f);
            if (_volumeSlider != null) _volumeSlider.SetValueWithoutNotify(masterVolume);
            if (_sensSlider != null) _sensSlider.SetValueWithoutNotify(sensitivity);
            if (_qualityLabel != null)
                _qualityLabel.text = $"QUALITY: {(GraphicsPreset)graphicsPreset}{(autoQuality ? " (AUTO)" : "")}";
        }

        public void SetLookSensitivity(float sensitivity)
        {
            if (_lookZone != null) _lookZone.SensitivityScale = sensitivity;
        }

        public void SetControlMode(ControlMode mode)
        {
            if (_onFootPanel != null) _onFootPanel.SetActive(mode == ControlMode.OnFoot);
            if (_vehiclePanel != null) _vehiclePanel.SetActive(mode == ControlMode.InVehicle);
            if (mode != ControlMode.OnFoot && _drivePromptGo != null)
                _drivePromptGo.SetActive(false);
        }

        public void SetPaused(bool paused)
        {
            if (_pauseOverlay != null) _pauseOverlay.SetActive(paused);
        }

        public void SetPerfOverlayVisible(bool visible)
        {
            if (_perfBadgeGo != null) _perfBadgeGo.SetActive(visible);
        }

        public void ShowToast(string message, float durationSec = 2.0f)
        {
            if (_toastText == null) return;
            _toastText.text = message;
            _toastText.gameObject.SetActive(true);
            _toastTimer = durationSec;
        }

        public GameInputState SampleInput(ControlMode mode)
        {
            var s = new GameInputState();

            // Multi-touch camera look + right-mouse Editor fallback.
            Vec2 look = _lookZone != null ? _lookZone.ConsumeDelta() : Vec2.Zero;
            if (Input.GetMouseButton(1))
            {
                look.X += Input.GetAxis("Mouse X") * 16f;
                look.Y += Input.GetAxis("Mouse Y") * 16f;
            }
            s.LookDelta = look;

            if (mode == ControlMode.OnFoot)
            {
                Vec2 move = _joystick != null ? _joystick.Value : Vec2.Zero;
                float kbX = Input.GetAxisRaw("Horizontal");
                float kbY = Input.GetAxisRaw("Vertical");
                if (Mathf.Abs(kbX) > 0.05f || Mathf.Abs(kbY) > 0.05f)
                    move = Vec2.ClampMagnitude(new Vec2(kbX, kbY), 1f);

                s.Move = move;
                s.SprintHeld = (_sprintBtn != null && _sprintBtn.IsHeld)
                    || TouchInputMath.ShouldAutoSprint(move)
                    || Input.GetKey(KeyCode.LeftShift);
                s.JumpPressed = (_jumpBtn != null && _jumpBtn.ConsumePressed()) || Input.GetKeyDown(KeyCode.Space);
                s.InteractPressed = (_interactBtn != null && _interactBtn.ConsumePressed()) || Input.GetKeyDown(KeyCode.F);
                s.EnterExitVehiclePressed = (_enterVehicleBtn != null && _enterVehicleBtn.ConsumePressed()) || Input.GetKeyDown(KeyCode.E);
            }
            else if (mode == ControlMode.InVehicle)
            {
                float steer = 0f;
                if (_steerLeftBtn != null && _steerLeftBtn.IsHeld) steer -= 1f;
                if (_steerRightBtn != null && _steerRightBtn.IsHeld) steer += 1f;
                float kbSteer = Input.GetAxisRaw("Horizontal");
                if (Mathf.Abs(kbSteer) > 0.05f) steer = kbSteer;

                float gas = (_gasBtn != null && _gasBtn.IsHeld) ? 1f : Mathf.Max(0f, Input.GetAxisRaw("Vertical"));
                float brake = (_brakeBtn != null && _brakeBtn.IsHeld) ? 1f : Mathf.Max(0f, -Input.GetAxisRaw("Vertical"));

                s.Steer = Mathf.Clamp(steer, -1f, 1f);
                s.Throttle = Mathf.Clamp01(gas);
                s.Brake = Mathf.Clamp01(brake);
                s.HandbrakeHeld = (_handbrakeBtn != null && _handbrakeBtn.IsHeld) || Input.GetKey(KeyCode.Space);
                s.HornHeld = (_hornBtn != null && _hornBtn.IsHeld) || Input.GetKey(KeyCode.H);
                s.HeadlightTogglePressed = (_headlightBtn != null && _headlightBtn.ConsumePressed()) || Input.GetKeyDown(KeyCode.L);
                s.EnterExitVehiclePressed = (_exitVehicleBtn != null && _exitVehicleBtn.ConsumePressed()) || Input.GetKeyDown(KeyCode.E);
            }

            if (Input.GetKeyDown(KeyCode.Escape))
                _game?.TogglePause();

            LastInputSnapshot = s;
            return s;
        }

        public void UpdateTelemetry(
            float healthNorm,
            float staminaNorm,
            VehicleController nearbyVehicle,
            VehicleController activeVehicle,
            Vector3 focusWorldPos,
            float focusYawDeg,
            float fps,
            float memMb,
            GraphicsPreset activePreset,
            float timeOfDayHours)
        {
            if (_healthFill != null) _healthFill.fillAmount = Mathf.Clamp01(healthNorm);
            if (_staminaFill != null) _staminaFill.fillAmount = Mathf.Clamp01(staminaNorm);

            if (_drivePromptGo != null)
            {
                bool show = activeVehicle == null && nearbyVehicle != null;
                _drivePromptGo.SetActive(show);
                if (show && _drivePromptText != null)
                    _drivePromptText.text = $"DRIVE  {nearbyVehicle.DisplayName.ToUpperInvariant()}";
            }

            if (activeVehicle != null && _speedText != null && _gearText != null)
            {
                _speedText.text = $"{Mathf.RoundToInt(activeVehicle.SpeedKmh)}";
                int g = activeVehicle.CurrentGear;
                _gearText.text = g < 0 ? "R" : (g == 0 ? "N" : $"G{g}");
            }

            if (_perfBadgeGo != null && _perfBadgeGo.activeSelf && _perfText != null)
            {
                _perfText.text = $"{fps:0} FPS | {memMb:0} MB | {activePreset.ToString().ToUpperInvariant()}";
            }

            if (_clockText != null)
            {
                int hh = Mathf.FloorToInt(timeOfDayHours) % 24;
                int mm = Mathf.FloorToInt((timeOfDayHours - Mathf.Floor(timeOfDayHours)) * 60f);
                _clockText.text = $"{hh:00}:{mm:00}";
            }

            UpdateMinimapMarker(_minimapArrow, focusWorldPos, focusYawDeg);
            if (_game != null && _game.HeroVehicle != null)
            {
                _minimapVehicleDot.gameObject.SetActive(activeVehicle == null);
                UpdateMinimapMarker(_minimapVehicleDot, _game.HeroVehicle.transform.position, 0f);
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastText != null)
                    _toastText.gameObject.SetActive(false);
            }
        }

        private void UpdateMinimapMarker(RectTransform marker, Vector3 worldPos, float yawDeg)
        {
            if (marker == null) return;
            float nx = Mathf.Clamp(worldPos.x / _minimapHalfWorld, -0.92f, 0.92f);
            float nz = Mathf.Clamp(worldPos.z / _minimapHalfWorld, -0.92f, 0.92f);
            float halfPx = _minimapSizePx * 0.46f;
            marker.anchoredPosition = new Vector2(nx * halfPx, nz * halfPx);
            marker.localRotation = Quaternion.Euler(0f, 0f, -yawDeg);
        }

        private void BuildCanvas()
        {
            var go = new GameObject("GameHUD_Canvas");
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            _scaler = go.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(1280f, 720f);
            _scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
        }

        private void BuildTouchLookLayer()
        {
            // Invisible right-screen drag surface sits behind buttons so swipes rotate camera smoothly.
            var pad = CreatePanel("TouchLookZone", _canvas.transform, new Vector2(0.32f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
            var img = pad.GetComponent<Image>();
            img.raycastTarget = true;
            _lookZone = pad.AddComponent<TouchLookZone>();
        }

        private void BuildTopHud(VillageLayoutData layout)
        {
            // Top-left Radar Minimap (drawn once into a tiny Texture2D — zero extra URP render pass!).
            _minimapTex = RenderMinimapTexture(layout, 128);
            var mapFrame = CreatePanel("MinimapFrame", _canvas.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -18f), new Vector2(_minimapSizePx + 10f, _minimapSizePx + 10f), PanelDark);
            SetAnchorPivot(mapFrame.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f));

            var rawGo = new GameObject("MapImage");
            rawGo.transform.SetParent(mapFrame.transform, false);
            var rawImg = rawGo.AddComponent<RawImage>();
            rawImg.texture = _minimapTex;
            var rawRt = rawGo.GetComponent<RectTransform>();
            rawRt.anchorMin = Vector2.zero;
            rawRt.anchorMax = Vector2.one;
            rawRt.offsetMin = new Vector2(5f, 5f);
            rawRt.offsetMax = new Vector2(-5f, -5f);

            var vehDotGo = CreatePanel("VehicleDot", rawGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f), new Color(1f, 0.85f, 0.16f));
            vehDotGo.GetComponent<Image>().raycastTarget = false;
            _minimapVehicleDot = vehDotGo.GetComponent<RectTransform>();

            var arrowGo = CreatePanel("PlayerMarker", rawGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(11f, 15f), AccentSaffron);
            arrowGo.GetComponent<Image>().raycastTarget = false;
            _minimapArrow = arrowGo.GetComponent<RectTransform>();

            // Health & Stamina bars underneath minimap.
            var vitalsBg = CreatePanel("Vitals", _canvas.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -186f), new Vector2(162f, 34f), PanelDark);
            SetAnchorPivot(vitalsBg.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f));
            _healthFill = CreateBar(vitalsBg.transform, "HealthBar", new Vector2(8f, -7f), new Vector2(146f, 9f), new Color(0.24f, 0.82f, 0.38f));
            _staminaFill = CreateBar(vitalsBg.transform, "StaminaBar", new Vector2(8f, -20f), new Vector2(146f, 7f), new Color(0.95f, 0.72f, 0.22f));

            // Top-right Pause button, Clock & FPS/RAM profiling chip.
            var pauseGo = CreateButton("PauseBtn", _canvas.transform, new Vector2(1f, 1f), new Vector2(-18f, -18f), new Vector2(92f, 44f), "PAUSE", PanelDark, () => _game?.TogglePause());
            SetAnchorPivot(pauseGo.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f));

            var clockBg = CreatePanel("Clock", _canvas.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-118f, -18f), new Vector2(78f, 44f), PanelDark);
            SetAnchorPivot(clockBg.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f));
            _clockText = CreateText(clockBg.transform, "ClockText", "09:30", 17, Color.white, TextAnchor.MiddleCenter);

            _perfBadgeGo = CreatePanel("PerfBadge", _canvas.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -70f), new Vector2(210f, 30f), new Color(0.04f, 0.06f, 0.09f, 0.72f));
            SetAnchorPivot(_perfBadgeGo.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f));
            _perfText = CreateText(_perfBadgeGo.transform, "PerfText", "45 FPS | 0 MB | MEDIUM", 12, new Color(0.65f, 0.96f, 0.72f), TextAnchor.MiddleCenter);

            // Center toast notification text.
            var toastGo = new GameObject("Toast");
            toastGo.transform.SetParent(_canvas.transform, false);
            var tRt = toastGo.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 1f);
            tRt.anchorMax = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -68f);
            tRt.sizeDelta = new Vector2(280f, 38f);
            _toastText = toastGo.AddComponent<Text>();
            _toastText.font = _font;
            _toastText.fontSize = 20;
            _toastText.alignment = TextAnchor.MiddleCenter;
            _toastText.color = new Color(1f, 0.94f, 0.72f);
            _toastText.raycastTarget = false;
            toastGo.SetActive(false);
        }

        private void BuildOnFootControls()
        {
            _onFootPanel = CreatePanel("OnFootControls", _canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0));
            _onFootPanel.GetComponent<Image>().raycastTarget = false;

            // Left Virtual Joystick.
            var joyBg = CreatePanel("JoystickBg", _onFootPanel.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(138f, 132f), new Vector2(182f, 182f), new Color(1f, 1f, 1f, 0.16f));
            var joyKnob = CreatePanel("JoystickKnob", joyBg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(74f, 74f), new Color(1f, 1f, 1f, 0.56f));
            joyKnob.GetComponent<Image>().raycastTarget = false;
            _joystick = joyBg.AddComponent<VirtualJoystick>();
            _joystick.Configure(joyBg.GetComponent<RectTransform>(), joyKnob.GetComponent<RectTransform>(), 72f);

            // Right-side On-Foot action buttons.
            _jumpBtn = CreateTapButton("JumpBtn", _onFootPanel.transform, new Vector2(1f, 0f), new Vector2(-108f, 108f), new Vector2(96f, 96f), "JUMP", AccentSaffron);
            _sprintBtn = CreateHoldButton("SprintBtn", _onFootPanel.transform, new Vector2(1f, 0f), new Vector2(-224f, 86f), new Vector2(82f, 82f), "RUN", BtnTranslucent);
            _interactBtn = CreateTapButton("InteractBtn", _onFootPanel.transform, new Vector2(1f, 0f), new Vector2(-104f, 224f), new Vector2(76f, 76f), "USE", BtnTranslucent);
            _enterVehicleBtn = CreateTapButton("EnterVehicleBtn", _onFootPanel.transform, new Vector2(1f, 0f), new Vector2(-206f, 198f), new Vector2(88f, 88f), "DRIVE", AccentGreen);
        }

        private void BuildVehicleControls()
        {
            _vehiclePanel = CreatePanel("VehicleControls", _canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0));
            _vehiclePanel.GetComponent<Image>().raycastTarget = false;

            // Left steering buttons (responsive thumb pads).
            _steerLeftBtn = CreateHoldButton("SteerLeftBtn", _vehiclePanel.transform, new Vector2(0f, 0f), new Vector2(102f, 114f), new Vector2(114f, 114f), "◀", BtnTranslucent);
            _steerRightBtn = CreateHoldButton("SteerRightBtn", _vehiclePanel.transform, new Vector2(0f, 0f), new Vector2(236f, 114f), new Vector2(114f, 114f), "▶", BtnTranslucent);

            // Right pedals + handbrake/horn/lights/exit.
            _gasBtn = CreateHoldButton("GasBtn", _vehiclePanel.transform, new Vector2(1f, 0f), new Vector2(-94f, 124f), new Vector2(108f, 156f), "GAS", AccentGreen);
            _brakeBtn = CreateHoldButton("BrakeBtn", _vehiclePanel.transform, new Vector2(1f, 0f), new Vector2(-224f, 102f), new Vector2(104f, 104f), "BRK\nREV", AccentRed);
            _handbrakeBtn = CreateHoldButton("HandbrakeBtn", _vehiclePanel.transform, new Vector2(1f, 0f), new Vector2(-334f, 84f), new Vector2(76f, 76f), "H-BRK", PanelDark);
            _hornBtn = CreateHoldButton("HornBtn", _vehiclePanel.transform, new Vector2(1f, 0f), new Vector2(-224f, 224f), new Vector2(74f, 74f), "HORN", AccentSaffron);
            _headlightBtn = CreateTapButton("LightsBtn", _vehiclePanel.transform, new Vector2(1f, 0f), new Vector2(-318f, 186f), new Vector2(72f, 72f), "LIGHT", PanelDark);
            _exitVehicleBtn = CreateTapButton("ExitBtn", _vehiclePanel.transform, new Vector2(1f, 0f), new Vector2(-94f, 248f), new Vector2(88f, 66f), "EXIT", AccentRed);

            // Bottom-center Speedometer pill.
            var speedBg = CreatePanel("Speedometer", _vehiclePanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 54f), new Vector2(168f, 78f), PanelDark);
            _speedText = CreateText(speedBg.transform, "SpeedVal", "0", 36, Color.white, TextAnchor.MiddleCenter);
            _speedText.rectTransform.offsetMin = new Vector2(0f, 14f);
            _speedText.rectTransform.offsetMax = new Vector2(-38f, 0f);
            var kmh = CreateText(speedBg.transform, "KmhLbl", "KM/H", 11, new Color(0.8f, 0.84f, 0.9f), TextAnchor.LowerCenter);
            kmh.rectTransform.offsetMin = new Vector2(0f, 6f);
            kmh.rectTransform.offsetMax = new Vector2(-38f, 0f);
            _gearText = CreateText(speedBg.transform, "GearVal", "N", 24, AccentSaffron, TextAnchor.MiddleRight);
            _gearText.rectTransform.offsetMax = new Vector2(-14f, 0f);
        }

        private void BuildDrivePrompt()
        {
            _drivePromptGo = CreateButton("DrivePrompt", _canvas.transform, new Vector2(0.5f, 0f), new Vector2(0f, 118f), new Vector2(280f, 52f), "DRIVE VILLAGE SUV", AccentGreen, () =>
            {
                if (_game != null && _game.CurrentMode == ControlMode.OnFoot)
                {
                    _enterVehicleBtn?.Trigger();
                }
            });
            _drivePromptText = _drivePromptGo.GetComponentInChildren<Text>();
            _drivePromptGo.SetActive(false);
        }

        private void BuildPauseMenu()
        {
            _pauseOverlay = CreatePanel("PauseOverlay", _canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.05f, 0.08f, 0.82f));

            var card = CreatePanel("PauseCard", _pauseOverlay.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 470f), new Color(0.10f, 0.13f, 0.18f, 0.96f));
            var title = CreateText(card.transform, "Title", "BHARAT OPEN WORLD", 26, AccentSaffron, TextAnchor.UpperCenter);
            title.rectTransform.offsetMax = new Vector2(0f, -18f);

            var sub = CreateText(card.transform, "Subtitle", "Vertical Slice — Indian Village (Android URP)", 13, new Color(0.76f, 0.80f, 0.86f), TextAnchor.UpperCenter);
            sub.rectTransform.offsetMax = new Vector2(0f, -52f);

            // Graphics preset row.
            _qualityLabel = CreateText(card.transform, "QualityLbl", "QUALITY: MEDIUM (AUTO)", 14, Color.white, TextAnchor.MiddleCenter);
            _qualityLabel.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            _qualityLabel.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _qualityLabel.rectTransform.anchoredPosition = new Vector2(0f, -92f);
            _qualityLabel.rectTransform.sizeDelta = new Vector2(360f, 24f);

            CreateCardButton(card.transform, "LOW", new Vector2(-130f, -128f), new Vector2(116f, 38f), PanelDark, () => { _game?.SetGraphicsPreset(GraphicsPreset.Low); _qualityLabel.text = "QUALITY: LOW"; });
            CreateCardButton(card.transform, "MEDIUM", new Vector2(0f, -128f), new Vector2(116f, 38f), AccentSaffron, () => { _game?.SetGraphicsPreset(GraphicsPreset.Medium); _qualityLabel.text = "QUALITY: MEDIUM"; });
            CreateCardButton(card.transform, "HIGH", new Vector2(130f, -128f), new Vector2(116f, 38f), PanelDark, () => { _game?.SetGraphicsPreset(GraphicsPreset.High); _qualityLabel.text = "QUALITY: HIGH"; });

            // Time-of-day quick switchers for lighting inspection.
            CreateCardButton(card.transform, "MORNING", new Vector2(-171f, -182f), new Vector2(104f, 34f), BtnTranslucent, () => _game?.SetTimeOfDayPreset(8.2f));
            CreateCardButton(card.transform, "NOON", new Vector2(-57f, -182f), new Vector2(104f, 34f), BtnTranslucent, () => _game?.SetTimeOfDayPreset(12.5f));
            CreateCardButton(card.transform, "SUNSET", new Vector2(57f, -182f), new Vector2(104f, 34f), BtnTranslucent, () => _game?.SetTimeOfDayPreset(17.7f));
            CreateCardButton(card.transform, "NIGHT", new Vector2(171f, -182f), new Vector2(104f, 34f), BtnTranslucent, () => _game?.SetTimeOfDayPreset(21.5f));

            // Audio & touch sensitivity sliders.
            _volumeSlider = CreateLabeledSlider(card.transform, "Master Volume", new Vector2(0f, -238f), 0f, 1f, 0.85f, v => _game?.SetMasterVolume(v));
            _sensSlider = CreateLabeledSlider(card.transform, "Camera Touch Sensitivity", new Vector2(0f, -296f), 0.35f, 2.2f, 1.0f, v => _game?.SetTouchSensitivity(v));

            // Save / Load / Respawn / FPS Toggle.
            CreateCardButton(card.transform, "SAVE", new Vector2(-160f, -356f), new Vector2(128f, 40f), AccentGreen, () => _game?.SaveGameState());
            CreateCardButton(card.transform, "LOAD", new Vector2(-18f, -356f), new Vector2(128f, 40f), BtnTranslucent, () => _game?.LoadGameState());
            CreateCardButton(card.transform, "RESPAWN", new Vector2(124f, -356f), new Vector2(128f, 40f), AccentRed, () => _game?.RespawnAtVillage());

            CreateCardButton(card.transform, "FPS HUD", new Vector2(-115f, -418f), new Vector2(180f, 44f), BtnTranslucent, () => _game?.TogglePerfOverlay());
            CreateCardButton(card.transform, "RESUME", new Vector2(95f, -418f), new Vector2(210f, 44f), AccentGreen, () => _game?.TogglePause());

            _pauseOverlay.SetActive(false);
        }

        private Texture2D RenderMinimapTexture(VillageLayoutData layout, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];

            for (int py = 0; py < size; py++)
            {
                float wz = Mathf.Lerp(-_minimapHalfWorld, _minimapHalfWorld, (float)py / (size - 1));
                for (int px = 0; px < size; px++)
                {
                    float wx = Mathf.Lerp(-_minimapHalfWorld, _minimapHalfWorld, (float)px / (size - 1));
                    var biome = WorldTerrainMath.ClassifyBiome(wx, wz);
                    Color c;
                    switch (biome)
                    {
                        case BiomeKind.AsphaltRoad: c = new Color(0.24f, 0.25f, 0.27f); break;
                        case BiomeKind.DirtRoad: c = new Color(0.58f, 0.45f, 0.30f); break;
                        case BiomeKind.RiverBed: c = new Color(0.18f, 0.46f, 0.62f); break;
                        case BiomeKind.FarmCrop: c = new Color(0.76f, 0.66f, 0.22f); break;
                        case BiomeKind.HillSlope: c = new Color(0.42f, 0.38f, 0.30f); break;
                        case BiomeKind.VillageGround: c = new Color(0.48f, 0.42f, 0.32f); break;
                        default: c = new Color(0.24f, 0.38f, 0.20f); break;
                    }
                    if (WorldTerrainMath.IsOnBridge(wx, wz))
                        c = new Color(0.84f, 0.72f, 0.32f);
                    pixels[py * size + px] = c;
                }
            }

            if (layout != null)
            {
                for (int i = 0; i < layout.Buildings.Count; i++)
                {
                    var b = layout.Buildings[i];
                    int mx = Mathf.RoundToInt((b.Position.X + _minimapHalfWorld) / (_minimapHalfWorld * 2f) * (size - 1));
                    int my = Mathf.RoundToInt((b.Position.Z + _minimapHalfWorld) / (_minimapHalfWorld * 2f) * (size - 1));
                    for (int dy = -2; dy <= 2; dy++)
                        for (int dx = -2; dx <= 2; dx++)
                        {
                            int tx = mx + dx, ty = my + dy;
                            if (tx >= 0 && tx < size && ty >= 0 && ty < size)
                                pixels[ty * size + tx] = new Color(0.92f, 0.86f, 0.78f);
                        }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private Text CreateText(Transform parent, string name, string content, int size, Color color, TextAnchor align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        private Image CreateBar(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            var bg = CreatePanel(name + "_BG", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size, new Color(0f, 0f, 0f, 0.55f));
            SetAnchorPivot(bg.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f));
            var fillGo = CreatePanel(name + "_Fill", bg.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, color);
            var img = fillGo.GetComponent<Image>();
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 1f;
            img.raycastTarget = false;
            return img;
        }

        private GameObject CreateButton(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string label, Color bgCol, UnityEngine.Events.UnityAction onClick)
        {
            var go = CreatePanel(name, parent, anchor, anchor, pos, size, bgCol);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            CreateText(go.transform, "Lbl", label, 15, Color.white, TextAnchor.MiddleCenter);
            return go;
        }

        private void CreateCardButton(Transform card, string label, Vector2 posFromTopCenter, Vector2 size, Color col, UnityEngine.Events.UnityAction onClick)
        {
            var go = CreateButton($"Btn_{label}", card, new Vector2(0.5f, 1f), posFromTopCenter, size, label, col, onClick);
            SetAnchorPivot(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f));
        }

        private HoldButton CreateHoldButton(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string label, Color col)
        {
            var go = CreatePanel(name, parent, anchor, anchor, pos, size, col);
            var img = go.GetComponent<Image>();
            var hb = go.AddComponent<HoldButton>();
            hb.Configure(img, col);
            CreateText(go.transform, "Lbl", label, 18, Color.white, TextAnchor.MiddleCenter);
            return hb;
        }

        private TapActionButton CreateTapButton(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string label, Color col)
        {
            var go = CreatePanel(name, parent, anchor, anchor, pos, size, col);
            var tb = go.AddComponent<TapActionButton>();
            CreateText(go.transform, "Lbl", label, 16, Color.white, TextAnchor.MiddleCenter);
            return tb;
        }

        private Slider CreateLabeledSlider(Transform card, string label, Vector2 posFromTop, float min, float max, float val, UnityEngine.Events.UnityAction<float> onChanged)
        {
            var container = CreatePanel($"Slider_{label}", card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), posFromTop, new Vector2(420f, 44f), new Color(0, 0, 0, 0));
            SetAnchorPivot(container.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f));
            var txt = CreateText(container.transform, "Lbl", label, 13, new Color(0.84f, 0.88f, 0.92f), TextAnchor.UpperLeft);
            txt.rectTransform.offsetMax = Vector2.zero;

            var track = CreatePanel("Track", container.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 10f), new Vector2(0f, 10f), new Color(0.24f, 0.28f, 0.34f));
            var fillArea = CreatePanel("FillArea", track.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0));
            var fill = CreatePanel("Fill", fillArea.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, AccentSaffron);
            var handle = CreatePanel("Handle", track.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f), Color.white);

            var slider = container.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = val;
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        private static void SetAnchorPivot(RectTransform rt, Vector2 pivot, Vector2 anchor)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
        }
    }
}
