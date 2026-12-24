using BharatOpenWorld.Core;

namespace BharatOpenWorld.Optimization
{
    public struct QualityProfile
    {
        public GraphicsPreset Preset;
        public int TargetFps;
        public float RenderScale;
        public float ShadowDistance;
        public int ShadowCascades;
        public float LodBias;
        public int GlobalTextureMipmapLimit;
        public float CameraFarClip;
        public float ChunkLoadRadius;
        public float ChunkUnloadRadius;
        public int PixelLightCount;

        public static QualityProfile ForPreset(GraphicsPreset preset)
        {
            switch (preset)
            {
                case GraphicsPreset.Low:
                    return new QualityProfile
                    {
                        Preset = GraphicsPreset.Low,
                        TargetFps = 30,
                        RenderScale = 0.72f,
                        ShadowDistance = 28f,
                        ShadowCascades = 1,
                        LodBias = 0.7f,
                        GlobalTextureMipmapLimit = 1,
                        CameraFarClip = 260f,
                        ChunkLoadRadius = 150f,
                        ChunkUnloadRadius = 190f,
                        PixelLightCount = 1
                    };
                case GraphicsPreset.High:
                    return new QualityProfile
                    {
                        Preset = GraphicsPreset.High,
                        TargetFps = 60,
                        RenderScale = 1.0f,
                        ShadowDistance = 72f,
                        ShadowCascades = 2,
                        LodBias = 1.35f,
                        GlobalTextureMipmapLimit = 0,
                        CameraFarClip = 460f,
                        ChunkLoadRadius = 240f,
                        ChunkUnloadRadius = 285f,
                        PixelLightCount = 3
                    };
                default: // Medium — balanced default for TECNO Camon 20 Pro (8GB, Dimensity)
                    return new QualityProfile
                    {
                        Preset = GraphicsPreset.Medium,
                        TargetFps = 45,
                        RenderScale = 0.85f,
                        ShadowDistance = 48f,
                        ShadowCascades = 2,
                        LodBias = 1.0f,
                        GlobalTextureMipmapLimit = 0,
                        CameraFarClip = 360f,
                        ChunkLoadRadius = 195f,
                        ChunkUnloadRadius = 240f,
                        PixelLightCount = 2
                    };
            }
        }
    }

    /// <summary>
    /// Pure C# adaptive graphics scaler & chunk streaming hysteresis calculator.
    /// Avoids rapid thrashing between quality levels or chunk load/unload states.
    /// </summary>
    public class AdaptivePerformanceModel
    {
        private float _smoothedFps = 45f;
        private float _lowFpsTimer;
        private float _highFpsTimer;
        private GraphicsPreset _currentPreset;

        public GraphicsPreset CurrentPreset => _currentPreset;
        public float SmoothedFps => _smoothedFps;

        public AdaptivePerformanceModel(GraphicsPreset initialPreset = GraphicsPreset.Medium)
        {
            _currentPreset = initialPreset;
        }

        public bool RecordFrameSample(float frameDeltaSec, bool autoAdjustEnabled, out GraphicsPreset recommendedPreset)
        {
            recommendedPreset = _currentPreset;
            if (frameDeltaSec <= 0.0005f || frameDeltaSec > 0.5f) return false;

            float instantFps = 1f / frameDeltaSec;
            _smoothedFps = MathUtil.Lerp(_smoothedFps, instantFps, 0.08f);

            if (!autoAdjustEnabled) return false;

            if (_smoothedFps < 26f)
            {
                _lowFpsTimer += frameDeltaSec;
                _highFpsTimer = 0f;
                if (_lowFpsTimer >= 3.5f && _currentPreset > GraphicsPreset.Low)
                {
                    _currentPreset = (GraphicsPreset)((int)_currentPreset - 1);
                    _lowFpsTimer = 0f;
                    recommendedPreset = _currentPreset;
                    return true;
                }
            }
            else if (_smoothedFps > 54f)
            {
                _highFpsTimer += frameDeltaSec;
                _lowFpsTimer = 0f;
                if (_highFpsTimer >= 8.0f && _currentPreset < GraphicsPreset.High)
                {
                    _currentPreset = (GraphicsPreset)((int)_currentPreset + 1);
                    _highFpsTimer = 0f;
                    recommendedPreset = _currentPreset;
                    return true;
                }
            }
            else
            {
                _lowFpsTimer = MathUtil.Max(0f, _lowFpsTimer - frameDeltaSec * 0.5f);
                _highFpsTimer = MathUtil.Max(0f, _highFpsTimer - frameDeltaSec * 0.5f);
            }

            return false;
        }

        public static bool ShouldChunkBeActive(Vec3 chunkCenter, Vec3 focusPos, bool currentlyActive, float loadRadius, float unloadRadius)
        {
            float dist = Vec3.DistanceXZ(chunkCenter, focusPos);
            if (currentlyActive) return dist <= unloadRadius;
            return dist <= loadRadius;
        }
    }
}
