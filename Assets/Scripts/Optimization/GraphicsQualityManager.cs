using BharatOpenWorld.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BharatOpenWorld.Optimization
{
    /// <summary>
    /// Applies LOW / MEDIUM / HIGH mobile graphics presets calibrated for TECNO Camon 20 Pro
    /// (8GB RAM, MediaTek Dimensity), monitors FPS/memory, and optionally auto-scales quality.
    /// </summary>
    public class GraphicsQualityManager : MonoBehaviour
    {
        [SerializeField] private GraphicsPreset currentPreset = GraphicsPreset.Medium;
        [SerializeField] private bool autoQualityEnabled = true;

        private AdaptivePerformanceModel _model;
        private Camera _mainCam;
        private UniversalRenderPipelineAsset _urpAsset;
        private float _statsRefreshTimer;

        public GraphicsPreset CurrentPreset => currentPreset;
        public QualityProfile ActiveProfile => QualityProfile.ForPreset(currentPreset);
        public bool AutoQualityEnabled => autoQualityEnabled;
        public float SmoothedFps => _model != null ? _model.SmoothedFps : 0f;
        public float ManagedMemoryMb { get; private set; }

        public void Initialize(Camera mainCam, GraphicsPreset preset, bool autoAdjust)
        {
            _mainCam = mainCam;
            _urpAsset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            currentPreset = preset;
            autoQualityEnabled = autoAdjust;
            _model = new AdaptivePerformanceModel(preset);
            ApplyPreset(preset);
        }

        public void SetAutoQuality(bool enabled)
        {
            autoQualityEnabled = enabled;
        }

        public void ApplyPreset(GraphicsPreset preset)
        {
            currentPreset = preset;
            var profile = QualityProfile.ForPreset(preset);

            Application.targetFrameRate = profile.TargetFps;
            QualitySettings.vSyncCount = 0;
            QualitySettings.lodBias = profile.LodBias;
            QualitySettings.globalTextureMipmapLimit = profile.GlobalTextureMipmapLimit;
            QualitySettings.shadowDistance = profile.ShadowDistance;
            QualitySettings.pixelLightCount = profile.PixelLightCount;

            if (_mainCam != null)
            {
                _mainCam.farClipPlane = profile.CameraFarClip;
            }

            if (_urpAsset != null)
            {
                _urpAsset.renderScale = profile.RenderScale;
                _urpAsset.shadowDistance = profile.ShadowDistance;
                _urpAsset.shadowCascadeCount = profile.ShadowCascades;
                _urpAsset.supportsHDR = preset == GraphicsPreset.High;
            }
        }

        private void Update()
        {
            if (_model == null) return;
            if (_model.RecordFrameSample(Time.unscaledDeltaTime, autoQualityEnabled, out GraphicsPreset recommended))
            {
                ApplyPreset(recommended);
            }

            _statsRefreshTimer += Time.unscaledDeltaTime;
            if (_statsRefreshTimer >= 0.5f)
            {
                _statsRefreshTimer = 0f;
                ManagedMemoryMb = System.GC.GetTotalMemory(false) / (1024f * 1024f);
            }
        }
    }
}
