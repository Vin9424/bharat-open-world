using System.Collections.Generic;
using UnityEngine;

namespace BharatOpenWorld.Weather
{
    /// <summary>
    /// Baseline dynamic day-night lighting controller (directional sun arc, sky color, ambient, fog,
    /// and automatic dusk streetlamp toggles). Full rain/thunderstorm particles are planned for Step 10.
    /// </summary>
    public class EnvironmentLightingController : MonoBehaviour
    {
        [SerializeField, Range(0f, 24f)] private float timeOfDayHours = 9.6f; // Pleasant warm Indian morning
        [SerializeField] private float hoursPerRealSecond = 0.008f; // Slow ~2 min per game hour
        [SerializeField] private Light sunLight;
        [SerializeField] private Camera mainCamera;

        private readonly List<Light> _streetLights = new List<Light>();
        private bool _lightsCurrentlyOn;

        public float TimeOfDayHours => timeOfDayHours;
        public bool IsNightOrDusk => timeOfDayHours < 6.2f || timeOfDayHours > 18.2f;

        public void Initialize(Light directionalSun, Camera cam, List<Light> streetLights, float startHours = 9.6f)
        {
            sunLight = directionalSun;
            mainCamera = cam;
            timeOfDayHours = startHours;
            _streetLights.Clear();
            if (streetLights != null) _streetLights.AddRange(streetLights);
            ApplyLightingImmediate();
        }

        public void SetTimeOfDay(float hours)
        {
            timeOfDayHours = ((hours % 24f) + 24f) % 24f;
            ApplyLightingImmediate();
        }

        private void Update()
        {
            timeOfDayHours = (timeOfDayHours + hoursPerRealSecond * Time.deltaTime) % 24f;
            ApplyLightingImmediate();
        }

        private void ApplyLightingImmediate()
        {
            // Sun elevation: rises 06:00, peaks 12:00, sets 18:00.
            float sunPhase = (timeOfDayHours - 6f) / 12f * Mathf.PI;
            float sunElev = Mathf.Sin(sunPhase);
            float pitchDeg = Mathf.Lerp(-12f, 68f, Mathf.Clamp01(sunElev));
            float yawDeg = Mathf.Lerp(75f, 265f, Mathf.Clamp01((timeOfDayHours - 5f) / 14f));

            if (sunLight != null)
            {
                sunLight.transform.rotation = Quaternion.Euler(pitchDeg, yawDeg, 0f);
                float daylight = Mathf.Clamp01((sunElev + 0.12f) / 0.5f);
                Color golden = new Color(1.0f, 0.72f, 0.44f);
                Color noon = new Color(1.0f, 0.96f, 0.88f);
                Color moon = new Color(0.55f, 0.66f, 0.88f);
                sunLight.color = sunElev > 0f
                    ? Color.Lerp(golden, noon, Mathf.Clamp01(sunElev * 1.4f))
                    : moon;
                sunLight.intensity = sunElev > 0f ? Mathf.Lerp(0.45f, 1.38f, daylight) : 0.25f;
            }

            float dayFactor = Mathf.Clamp01((sunElev + 0.15f) / 0.45f);
            Color skyColor = Color.Lerp(new Color(0.08f, 0.11f, 0.20f), new Color(0.52f, 0.74f, 0.94f), dayFactor);
            if (sunElev > -0.1f && sunElev < 0.26f)
            {
                float sunsetT = 1f - Mathf.Abs(sunElev - 0.08f) / 0.18f;
                skyColor = Color.Lerp(skyColor, new Color(0.92f, 0.58f, 0.36f), Mathf.Clamp01(sunsetT * 0.65f));
            }

            if (mainCamera != null)
            {
                mainCamera.clearFlags = CameraClearFlags.SolidColor;
                mainCamera.backgroundColor = skyColor;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.Lerp(skyColor, new Color(0.86f, 0.82f, 0.74f), 0.25f * dayFactor);
            RenderSettings.fogDensity = Mathf.Lerp(0.0052f, 0.0032f, dayFactor);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(new Color(0.18f, 0.22f, 0.30f), new Color(0.52f, 0.54f, 0.58f), dayFactor);

            bool shouldLightBeOn = IsNightOrDusk;
            if (shouldLightBeOn != _lightsCurrentlyOn)
            {
                _lightsCurrentlyOn = shouldLightBeOn;
                for (int i = 0; i < _streetLights.Count; i++)
                {
                    if (_streetLights[i] != null) _streetLights[i].enabled = shouldLightBeOn;
                }
            }
        }
    }
}
