using BharatOpenWorld.Core;

namespace BharatOpenWorld.Player
{
    public enum PlayerAnimationState
    {
        Idle = 0,
        Walk = 1,
        Run = 2,
        Sprint = 3,
        Jump = 4,
        Fall = 5,
        Land = 6,
        Driving = 7
    }

    public struct PlayerLocomotionSettings
    {
        public float WalkSpeed;
        public float RunSpeed;
        public float SprintSpeed;
        public float GroundAcceleration;
        public float GroundDeceleration;
        public float AirControlFactor;
        public float TurnSpeedDegPerSec;
        public float JumpHeight;
        public float Gravity;
        public float TerminalFallSpeed;
        public float CoyoteTimeSec;
        public float JumpBufferSec;
        public float LandRecoverySec;
        public float MaxStamina;
        public float StaminaDrainPerSec;
        public float StaminaRegenPerSec;
        public float WalkStrideMeters;
        public float RunStrideMeters;

        public static PlayerLocomotionSettings Default => new PlayerLocomotionSettings
        {
            WalkSpeed = 2.2f,
            RunSpeed = 5.4f,
            SprintSpeed = 8.0f,
            GroundAcceleration = 22f,
            GroundDeceleration = 26f,
            AirControlFactor = 0.35f,
            TurnSpeedDegPerSec = 540f,
            JumpHeight = 1.35f,
            Gravity = -21.5f,
            TerminalFallSpeed = -35f,
            CoyoteTimeSec = 0.14f,
            JumpBufferSec = 0.14f,
            LandRecoverySec = 0.18f,
            MaxStamina = 100f,
            StaminaDrainPerSec = 18f,
            StaminaRegenPerSec = 14f,
            WalkStrideMeters = 1.05f,
            RunStrideMeters = 1.65f
        };
    }

    public struct PlayerLocomotionOutput
    {
        public Vec3 Displacement;
        public float FacingYawDeg;
        public float HorizontalSpeed;
        public float VerticalVelocity;
        public bool IsGrounded;
        public bool IsSprinting;
        public bool JumpTriggered;
        public bool LandTriggered;
        public float ImpactSpeed;
        public bool FootstepTriggered;
        public float StaminaNormalized;
        public PlayerAnimationState AnimState;
    }

    /// <summary>
    /// Pure C# deterministic third-person locomotion controller state machine.
    /// Separates physics math from MonoBehaviour for predictable Android frame timing and unit testing.
    /// </summary>
    public class PlayerLocomotionModel
    {
        private readonly PlayerLocomotionSettings _settings;

        private float _facingYawDeg;
        private Vec2 _horizontalVelocity;
        private float _verticalVelocity;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _landTimer;
        private bool _wasGrounded = true;
        private float _stamina;
        private bool _staminaExhausted;
        private float _stepDistanceAccum;
        private bool _isInVehicle;

        public float FacingYawDeg => _facingYawDeg;
        public float Stamina => _stamina;
        public float VerticalVelocity => _verticalVelocity;
        public float HorizontalSpeed => _horizontalVelocity.Magnitude;
        public bool IsInVehicle => _isInVehicle;

        public PlayerLocomotionModel(PlayerLocomotionSettings settings, float initialYawDeg = 0f)
        {
            _settings = settings;
            _facingYawDeg = MathUtil.NormalizeAngleDeg(initialYawDeg);
            _stamina = settings.MaxStamina;
            _coyoteTimer = settings.CoyoteTimeSec;
        }

        public void SetInVehicle(bool inVehicle, float yawDeg = 0f)
        {
            _isInVehicle = inVehicle;
            if (inVehicle)
            {
                _horizontalVelocity = Vec2.Zero;
                _verticalVelocity = 0f;
                _jumpBufferTimer = 0f;
                _stepDistanceAccum = 0f;
            }
            else
            {
                _facingYawDeg = MathUtil.NormalizeAngleDeg(yawDeg);
                _horizontalVelocity = Vec2.Zero;
                _verticalVelocity = -0.5f;
                _wasGrounded = true;
            }
        }

        public void ResetMotion(float yawDeg)
        {
            _facingYawDeg = MathUtil.NormalizeAngleDeg(yawDeg);
            _horizontalVelocity = Vec2.Zero;
            _verticalVelocity = 0f;
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            _landTimer = 0f;
            _stepDistanceAccum = 0f;
        }

        public PlayerLocomotionOutput Step(Vec2 moveInput, bool sprintHeld, bool jumpPressed, bool isGrounded, float cameraYawDeg, float dt)
        {
            dt = MathUtil.Clamp(dt, 0f, 0.05f);

            var output = new PlayerLocomotionOutput
            {
                IsGrounded = isGrounded,
                FacingYawDeg = _facingYawDeg
            };

            if (_isInVehicle)
            {
                output.AnimState = PlayerAnimationState.Driving;
                output.StaminaNormalized = _settings.MaxStamina > 0f ? _stamina / _settings.MaxStamina : 1f;
                return output;
            }

            if (jumpPressed)
                _jumpBufferTimer = _settings.JumpBufferSec;
            else
                _jumpBufferTimer = MathUtil.Max(0f, _jumpBufferTimer - dt);

            bool landedNow = isGrounded && !_wasGrounded && _verticalVelocity < -2.2f;
            if (landedNow)
            {
                output.LandTriggered = true;
                output.ImpactSpeed = -_verticalVelocity;
                _landTimer = _settings.LandRecoverySec;
            }
            _wasGrounded = isGrounded;

            if (isGrounded)
            {
                _coyoteTimer = _settings.CoyoteTimeSec;
                if (_landTimer > 0f) _landTimer = MathUtil.Max(0f, _landTimer - dt);
            }
            else
            {
                _coyoteTimer = MathUtil.Max(0f, _coyoteTimer - dt);
            }

            Vec2 clampedInput = Vec2.ClampMagnitude(moveInput, 1f);
            float inputMag = clampedInput.Magnitude;

            // Stamina hysteresis avoids jitter when holding sprint at 0%.
            bool wantsSprint = sprintHeld && inputMag > 0.55f && isGrounded && !_staminaExhausted;
            if (wantsSprint)
            {
                _stamina = MathUtil.Max(0f, _stamina - _settings.StaminaDrainPerSec * dt);
                if (_stamina <= 0.01f) _staminaExhausted = true;
            }
            else
            {
                float regenScale = inputMag > 0.1f ? 0.65f : 1f;
                _stamina = MathUtil.Min(_settings.MaxStamina, _stamina + _settings.StaminaRegenPerSec * regenScale * dt);
                if (_staminaExhausted && _stamina >= _settings.MaxStamina * 0.25f)
                    _staminaExhausted = false;
            }

            // Camera-relative planar movement direction (Unity Y-up: forward at yaw=0 is +Z, right is +X).
            float sinCam = MathUtil.SinDeg(cameraYawDeg);
            float cosCam = MathUtil.CosDeg(cameraYawDeg);
            Vec2 wishDir = new Vec2(
                clampedInput.X * cosCam + clampedInput.Y * sinCam,
                -clampedInput.X * sinCam + clampedInput.Y * cosCam);
            if (wishDir.SqrMagnitude > 1e-6f)
                wishDir = wishDir.Normalized;

            float targetSpeed = 0f;
            if (inputMag > 0.08f)
            {
                if (wantsSprint)
                {
                    targetSpeed = _settings.SprintSpeed;
                }
                else if (inputMag < 0.55f)
                {
                    float t = MathUtil.Clamp01((inputMag - 0.08f) / 0.47f);
                    targetSpeed = MathUtil.Lerp(_settings.WalkSpeed * 0.55f, _settings.WalkSpeed, t);
                }
                else
                {
                    float t = MathUtil.Clamp01((inputMag - 0.55f) / 0.45f);
                    targetSpeed = MathUtil.Lerp(_settings.WalkSpeed, _settings.RunSpeed, t);
                }
            }

            Vec2 targetVel = wishDir * targetSpeed;
            float accelRate = inputMag > 0.08f ? _settings.GroundAcceleration : _settings.GroundDeceleration;
            if (!isGrounded) accelRate *= _settings.AirControlFactor;

            float maxDelta = accelRate * dt;
            _horizontalVelocity.X = MathUtil.MoveTowards(_horizontalVelocity.X, targetVel.X, maxDelta);
            _horizontalVelocity.Y = MathUtil.MoveTowards(_horizontalVelocity.Y, targetVel.Y, maxDelta);

            // Smooth facing rotation toward movement direction.
            if (inputMag > 0.1f)
            {
                float targetYaw = MathUtil.Atan2Deg(wishDir.X, wishDir.Y);
                float turnRate = isGrounded ? _settings.TurnSpeedDegPerSec : _settings.TurnSpeedDegPerSec * 0.45f;
                _facingYawDeg = MathUtil.MoveTowardsAngleDeg(_facingYawDeg, targetYaw, turnRate * dt);
            }

            // Jump execution (coyote time + jump buffer).
            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                _verticalVelocity = MathUtil.Sqrt(2f * _settings.JumpHeight * MathUtil.Abs(_settings.Gravity));
                _coyoteTimer = 0f;
                _jumpBufferTimer = 0f;
                isGrounded = false;
                _wasGrounded = false;
                output.JumpTriggered = true;
            }
            else if (isGrounded && _verticalVelocity < 0f)
            {
                // Slight downward stick velocity keeps CharacterController grounded down village slopes.
                _verticalVelocity = -2.0f;
            }
            else
            {
                _verticalVelocity = MathUtil.Max(_settings.TerminalFallSpeed, _verticalVelocity + _settings.Gravity * dt);
            }

            float horizSpeed = _horizontalVelocity.Magnitude;

            // Footstep cadence.
            if (isGrounded && horizSpeed > 0.4f)
            {
                _stepDistanceAccum += horizSpeed * dt;
                float stride = horizSpeed > _settings.WalkSpeed + 0.8f ? _settings.RunStrideMeters : _settings.WalkStrideMeters;
                if (wantsSprint) stride *= 1.15f;
                if (_stepDistanceAccum >= stride)
                {
                    _stepDistanceAccum -= stride;
                    output.FootstepTriggered = true;
                }
            }
            else
            {
                _stepDistanceAccum = 0f;
            }

            PlayerAnimationState animState;
            if (!isGrounded)
                animState = _verticalVelocity > 0.25f ? PlayerAnimationState.Jump : PlayerAnimationState.Fall;
            else if (_landTimer > 0f && horizSpeed < 1.2f)
                animState = PlayerAnimationState.Land;
            else if (horizSpeed < 0.25f)
                animState = PlayerAnimationState.Idle;
            else if (wantsSprint && horizSpeed > _settings.RunSpeed + 0.4f)
                animState = PlayerAnimationState.Sprint;
            else if (horizSpeed <= _settings.WalkSpeed + 0.5f)
                animState = PlayerAnimationState.Walk;
            else
                animState = PlayerAnimationState.Run;

            output.Displacement = new Vec3(_horizontalVelocity.X * dt, _verticalVelocity * dt, _horizontalVelocity.Y * dt);
            output.FacingYawDeg = _facingYawDeg;
            output.HorizontalSpeed = horizSpeed;
            output.VerticalVelocity = _verticalVelocity;
            output.IsGrounded = isGrounded;
            output.IsSprinting = wantsSprint;
            output.StaminaNormalized = _settings.MaxStamina > 0f ? _stamina / _settings.MaxStamina : 1f;
            output.AnimState = animState;
            return output;
        }
    }
}
