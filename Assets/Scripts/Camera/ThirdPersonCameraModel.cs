using BharatOpenWorld.Core;

namespace BharatOpenWorld.CameraSystem
{
    public struct ThirdPersonCameraSettings
    {
        public float OnFootDistance;
        public float OnFootMinPitch;
        public float OnFootMaxPitch;
        public float OnFootPivotHeight;
        public float OnFootFov;

        public float VehicleDistance;
        public float VehicleMinPitch;
        public float VehicleMaxPitch;
        public float VehiclePivotHeight;
        public float VehicleBaseFov;
        public float VehicleMaxFov;
        public float VehicleRealignDelaySec;
        public float VehicleRealignSpeed;

        public float LookSensitivityX;
        public float LookSensitivityY;
        public float PositionSharpness;
        public float DistanceSharpness;
        public float CollisionPadding;
        public float MinAllowedDistance;

        public static ThirdPersonCameraSettings Default => new ThirdPersonCameraSettings
        {
            OnFootDistance = 4.6f,
            OnFootMinPitch = -18f,
            OnFootMaxPitch = 62f,
            OnFootPivotHeight = 1.65f,
            OnFootFov = 58f,

            VehicleDistance = 7.4f,
            VehicleMinPitch = -5f,
            VehicleMaxPitch = 45f,
            VehiclePivotHeight = 2.05f,
            VehicleBaseFov = 60f,
            VehicleMaxFov = 74f,
            VehicleRealignDelaySec = 1.8f,
            VehicleRealignSpeed = 3.2f,

            LookSensitivityX = 0.22f,
            LookSensitivityY = 0.16f,
            PositionSharpness = 14f,
            DistanceSharpness = 9f,
            CollisionPadding = 0.35f,
            MinAllowedDistance = 1.2f
        };
    }

    public struct CameraPose
    {
        public Vec3 PivotPosition;
        public Vec3 DesiredCameraPosition;
        public float YawDeg;
        public float PitchDeg;
        public float Distance;
        public float FieldOfView;
    }

    /// <summary>
    /// Pure C# third-person orbit camera math supporting on-foot and GTA-style vehicle chase modes.
    /// </summary>
    public class ThirdPersonCameraModel
    {
        private readonly ThirdPersonCameraSettings _settings;

        private float _yawDeg;
        private float _pitchDeg;
        private float _currentDistance;
        private float _currentFov;
        private float _timeSinceManualLook;
        private Vec3 _smoothedPivot;
        private bool _pivotInitialized;

        public float YawDeg => _yawDeg;
        public float PitchDeg => _pitchDeg;

        public ThirdPersonCameraModel(ThirdPersonCameraSettings settings, float initialYawDeg = 0f, float initialPitchDeg = 14f)
        {
            _settings = settings;
            _yawDeg = MathUtil.NormalizeAngleDeg(initialYawDeg);
            _pitchDeg = MathUtil.Clamp(initialPitchDeg, settings.OnFootMinPitch, settings.OnFootMaxPitch);
            _currentDistance = settings.OnFootDistance;
            _currentFov = settings.OnFootFov;
        }

        public void SnapBehind(Vec3 targetPosition, float targetYawDeg, bool isVehicle)
        {
            _yawDeg = MathUtil.NormalizeAngleDeg(targetYawDeg);
            _pitchDeg = isVehicle ? 16f : 14f;
            float height = isVehicle ? _settings.VehiclePivotHeight : _settings.OnFootPivotHeight;
            _smoothedPivot = new Vec3(targetPosition.X, targetPosition.Y + height, targetPosition.Z);
            _currentDistance = isVehicle ? _settings.VehicleDistance : _settings.OnFootDistance;
            _currentFov = isVehicle ? _settings.VehicleBaseFov : _settings.OnFootFov;
            _timeSinceManualLook = _settings.VehicleRealignDelaySec;
            _pivotInitialized = true;
        }

        public CameraPose Step(
            Vec3 targetPosition,
            float targetYawDeg,
            float targetSpeedMps,
            Vec2 lookDelta,
            bool isVehicle,
            float dt)
        {
            dt = MathUtil.Clamp(dt, 0f, 0.05f);

            bool userLooked = MathUtil.Abs(lookDelta.X) > 0.01f || MathUtil.Abs(lookDelta.Y) > 0.01f;
            if (userLooked)
            {
                _yawDeg = MathUtil.NormalizeAngleDeg(_yawDeg + lookDelta.X * _settings.LookSensitivityX);
                _pitchDeg -= lookDelta.Y * _settings.LookSensitivityY;
                _timeSinceManualLook = 0f;
            }
            else
            {
                _timeSinceManualLook += dt;
            }

            float minPitch = isVehicle ? _settings.VehicleMinPitch : _settings.OnFootMinPitch;
            float maxPitch = isVehicle ? _settings.VehicleMaxPitch : _settings.OnFootMaxPitch;
            _pitchDeg = MathUtil.Clamp(_pitchDeg, minPitch, maxPitch);

            // Auto-align chase camera behind moving vehicle after touch-look idle delay.
            if (isVehicle && _timeSinceManualLook >= _settings.VehicleRealignDelaySec && targetSpeedMps > 2.2f)
            {
                float alignAlpha = 1f - MathUtil.Exp(-_settings.VehicleRealignSpeed * dt);
                _yawDeg = MathUtil.LerpAngleDeg(_yawDeg, targetYawDeg, alignAlpha);
                _pitchDeg = MathUtil.Lerp(_pitchDeg, 16f, alignAlpha * 0.5f);
            }

            float pivotHeight = isVehicle ? _settings.VehiclePivotHeight : _settings.OnFootPivotHeight;
            Vec3 desiredPivot = new Vec3(targetPosition.X, targetPosition.Y + pivotHeight, targetPosition.Z);
            if (!_pivotInitialized)
            {
                _smoothedPivot = desiredPivot;
                _pivotInitialized = true;
            }
            else
            {
                float posAlpha = 1f - MathUtil.Exp(-_settings.PositionSharpness * dt);
                _smoothedPivot = Vec3.Lerp(_smoothedPivot, desiredPivot, posAlpha);
            }

            float speedFactor = MathUtil.Clamp01(targetSpeedMps / 25f);
            float targetDistance = isVehicle
                ? _settings.VehicleDistance + speedFactor * 1.15f
                : _settings.OnFootDistance;
            float distAlpha = 1f - MathUtil.Exp(-_settings.DistanceSharpness * dt);
            _currentDistance = MathUtil.Lerp(_currentDistance, targetDistance, distAlpha);

            float targetFov = isVehicle
                ? MathUtil.Lerp(_settings.VehicleBaseFov, _settings.VehicleMaxFov, speedFactor)
                : _settings.OnFootFov + MathUtil.Clamp01((targetSpeedMps - 5f) / 4f) * 3.5f;
            _currentFov = MathUtil.Lerp(_currentFov, targetFov, distAlpha);

            Vec3 backOffset = ComputeOrbitOffset(_yawDeg, _pitchDeg, _currentDistance);

            return new CameraPose
            {
                PivotPosition = _smoothedPivot,
                DesiredCameraPosition = _smoothedPivot + backOffset,
                YawDeg = _yawDeg,
                PitchDeg = _pitchDeg,
                Distance = _currentDistance,
                FieldOfView = _currentFov
            };
        }

        public float ResolveCollisionDistance(float rawHitDistance, float desiredDistance)
        {
            float safe = rawHitDistance - _settings.CollisionPadding;
            return MathUtil.Clamp(safe, _settings.MinAllowedDistance, desiredDistance);
        }

        public static Vec3 ComputeOrbitOffset(float yawDeg, float pitchDeg, float distance)
        {
            float cosPitch = MathUtil.CosDeg(pitchDeg);
            float sinPitch = MathUtil.SinDeg(pitchDeg);
            float sinYaw = MathUtil.SinDeg(yawDeg);
            float cosYaw = MathUtil.CosDeg(yawDeg);

            // Behind target (-forward): forward at yaw=0 is (0, 0, +1), so camera sits at (0, +sinPitch, -cosPitch).
            return new Vec3(
                -sinYaw * cosPitch * distance,
                sinPitch * distance,
                -cosYaw * cosPitch * distance);
        }
    }
}
