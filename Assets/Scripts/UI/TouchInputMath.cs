using BharatOpenWorld.Core;

namespace BharatOpenWorld.UI
{
    /// <summary>
    /// Pure C# touch joystick and camera-look math helpers for Android multi-touch input.
    /// </summary>
    public static class TouchInputMath
    {
        public static Vec2 ProcessJoystick(Vec2 rawLocalOffset, float maxRadiusPx, float deadzoneNormalized)
        {
            if (maxRadiusPx <= 1f) return Vec2.Zero;
            deadzoneNormalized = MathUtil.Clamp(deadzoneNormalized, 0f, 0.5f);

            Vec2 normalized = new Vec2(rawLocalOffset.X / maxRadiusPx, rawLocalOffset.Y / maxRadiusPx);
            normalized = Vec2.ClampMagnitude(normalized, 1f);

            float mag = normalized.Magnitude;
            if (mag <= deadzoneNormalized) return Vec2.Zero;

            float remappedMag = (mag - deadzoneNormalized) / (1f - deadzoneNormalized);
            remappedMag = MathUtil.Clamp01(remappedMag);

            // Gentle quadratic blend gives fine walk control near center and snappy run at outer rim.
            float shapedMag = MathUtil.Lerp(remappedMag, remappedMag * remappedMag, 0.25f);
            Vec2 dir = normalized.Normalized;
            return dir * shapedMag;
        }

        public static Vec2 NormalizeLookDelta(Vec2 pixelDelta, float referenceDpi, float sensitivityScale)
        {
            float dpiScale = referenceDpi > 60f ? (160f / referenceDpi) : 1f;
            float factor = dpiScale * MathUtil.Clamp(sensitivityScale, 0.2f, 3.0f);
            return new Vec2(pixelDelta.X * factor, pixelDelta.Y * factor);
        }

        public static bool ShouldAutoSprint(Vec2 joystickOutput, float threshold = 0.92f)
        {
            return joystickOutput.Magnitude >= threshold;
        }
    }
}
