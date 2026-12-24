namespace BharatOpenWorld.Core
{
    /// <summary>
    /// Shared lightweight 2D vector used by pure C# simulation models
    /// so core gameplay math can be compiled and unit-tested independently of UnityEngine.
    /// </summary>
    public struct Vec2
    {
        public float X;
        public float Y;

        public Vec2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float SqrMagnitude => X * X + Y * Y;
        public float Magnitude => (float)System.Math.Sqrt(SqrMagnitude);

        public Vec2 Normalized
        {
            get
            {
                float mag = Magnitude;
                return mag > 1e-5f ? new Vec2(X / mag, Y / mag) : Zero;
            }
        }

        public static readonly Vec2 Zero = new Vec2(0f, 0f);

        public static Vec2 ClampMagnitude(Vec2 v, float maxLength)
        {
            float sqr = v.SqrMagnitude;
            if (sqr <= maxLength * maxLength) return v;
            float inv = maxLength / (float)System.Math.Sqrt(sqr);
            return new Vec2(v.X * inv, v.Y * inv);
        }

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator *(Vec2 a, float s) => new Vec2(a.X * s, a.Y * s);
    }

    /// <summary>
    /// Shared lightweight 3D vector used by pure C# simulation models.
    /// </summary>
    public struct Vec3
    {
        public float X;
        public float Y;
        public float Z;

        public Vec3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public float SqrMagnitude => X * X + Y * Y + Z * Z;
        public float Magnitude => (float)System.Math.Sqrt(SqrMagnitude);

        public Vec3 Normalized
        {
            get
            {
                float mag = Magnitude;
                return mag > 1e-5f ? new Vec3(X / mag, Y / mag, Z / mag) : Zero;
            }
        }

        public static readonly Vec3 Zero = new Vec3(0f, 0f, 0f);
        public static readonly Vec3 Up = new Vec3(0f, 1f, 0f);

        public static float Dot(Vec3 a, Vec3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        public static float Distance(Vec3 a, Vec3 b) => (a - b).Magnitude;

        public static float DistanceXZ(Vec3 a, Vec3 b)
        {
            float dx = a.X - b.X;
            float dz = a.Z - b.Z;
            return (float)System.Math.Sqrt(dx * dx + dz * dz);
        }

        public static Vec3 Lerp(Vec3 a, Vec3 b, float t)
        {
            t = MathUtil.Clamp01(t);
            return new Vec3(
                a.X + (b.X - a.X) * t,
                a.Y + (b.Y - a.Y) * t,
                a.Z + (b.Z - a.Z) * t);
        }

        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator *(Vec3 a, float s) => new Vec3(a.X * s, a.Y * s, a.Z * s);
    }

    /// <summary>
    /// Shared deterministic math utilities for engine-agnostic gameplay models.
    /// </summary>
    public static class MathUtil
    {
        public const float Deg2Rad = (float)(System.Math.PI / 180.0);
        public const float Rad2Deg = (float)(180.0 / System.Math.PI);

        public static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float SmoothStep(float edge0, float edge1, float x)
        {
            if (System.Math.Abs(edge1 - edge0) < 1e-6f) return x >= edge1 ? 1f : 0f;
            float t = Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        public static float MoveTowards(float current, float target, float maxDelta)
        {
            if (System.Math.Abs(target - current) <= maxDelta) return target;
            return current + System.Math.Sign(target - current) * maxDelta;
        }

        public static float DeltaAngleDeg(float current, float target)
        {
            float delta = ((target - current) % 360f + 540f) % 360f - 180f;
            return delta;
        }

        public static float MoveTowardsAngleDeg(float current, float target, float maxDelta)
        {
            float delta = DeltaAngleDeg(current, target);
            if (-maxDelta < delta && delta < maxDelta) return target;
            return NormalizeAngleDeg(current + System.Math.Sign(delta) * maxDelta);
        }

        public static float LerpAngleDeg(float a, float b, float t)
        {
            float delta = DeltaAngleDeg(a, b);
            return NormalizeAngleDeg(a + delta * Clamp01(t));
        }

        public static float NormalizeAngleDeg(float angle)
        {
            angle %= 360f;
            if (angle < 0f) angle += 360f;
            return angle;
        }

        public static float SinDeg(float deg) => (float)System.Math.Sin(deg * Deg2Rad);
        public static float CosDeg(float deg) => (float)System.Math.Cos(deg * Deg2Rad);
        public static float Atan2Deg(float y, float x) => (float)System.Math.Atan2(y, x) * Rad2Deg;
        public static float Exp(float x) => (float)System.Math.Exp(x);
        public static float Sqrt(float x) => x <= 0f ? 0f : (float)System.Math.Sqrt(x);
        public static float Abs(float x) => x < 0f ? -x : x;
        public static float Sign(float x) => x > 0f ? 1f : (x < 0f ? -1f : 0f);
        public static float Max(float a, float b) => a > b ? a : b;
        public static float Min(float a, float b) => a < b ? a : b;
    }

    /// <summary>
    /// Normalized unified input state fed from Mobile touch controls and Editor keyboard/mouse.
    /// </summary>
    public struct GameInputState
    {
        public Vec2 Move;
        public Vec2 LookDelta;
        public bool SprintHeld;
        public bool JumpPressed;
        public bool InteractPressed;
        public bool EnterExitVehiclePressed;

        // Vehicle controls
        public float Throttle;
        public float Brake;
        public float Steer;
        public bool HandbrakeHeld;
        public bool HornHeld;
        public bool HeadlightTogglePressed;

        public void ClearOneShotEvents()
        {
            LookDelta = Vec2.Zero;
            JumpPressed = false;
            InteractPressed = false;
            EnterExitVehiclePressed = false;
            HeadlightTogglePressed = false;
        }
    }

    /// <summary>
    /// High-level player control mode driving camera, physics, and HUD layout.
    /// </summary>
    public enum ControlMode
    {
        OnFoot = 0,
        InVehicle = 1,
        Paused = 2
    }

    /// <summary>
    /// Device graphics preset calibrated for Android mid-range hardware.
    /// </summary>
    public enum GraphicsPreset
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    /// <summary>
    /// Centralized layer and tag constants shared across builders and runtime scripts.
    /// </summary>
    public static class GameConstants
    {
        public const int GroundLayer = 0;
        public const int PlayerLayer = 8;
        public const int VehicleLayer = 9;
        public const int EnvironmentLayer = 10;
        public const int WaterLayer = 4;

        public const string PlayerTag = "Player";
        public const string VehicleTag = "Vehicle";
        public const string MainCameraTag = "MainCamera";

        public const float DefaultChunkSize = 120f;
        public const float WorldHalfSize = 160f;
    }
}
