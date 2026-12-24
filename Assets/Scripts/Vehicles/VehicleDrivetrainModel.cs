using BharatOpenWorld.Core;

namespace BharatOpenWorld.Vehicles
{
    public enum VehicleKind
    {
        IndianCar = 0,
        SUV = 1,
        PickupTruck = 2,
        Jeep = 3,
        Motorcycle = 4
    }

    public struct VehicleDrivetrainSettings
    {
        public float MaxMotorTorqueNm;
        public float MaxBrakeTorqueNm;
        public float HandbrakeTorqueNm;
        public float MaxForwardSpeedKmh;
        public float MaxReverseSpeedKmh;
        public float MaxSteerAngleDeg;
        public float HighSpeedSteerFactor;
        public float SteerResponseRate;
        public float IdleRpm;
        public float MaxRpm;
        public int ForwardGears;
        public float ReverseSwitchSpeedMps;
        public float EngineBrakeDragTorqueNm;

        public static VehicleDrivetrainSettings VillageSUV => new VehicleDrivetrainSettings
        {
            MaxMotorTorqueNm = 2350f,
            MaxBrakeTorqueNm = 4200f,
            HandbrakeTorqueNm = 6000f,
            MaxForwardSpeedKmh = 115f,
            MaxReverseSpeedKmh = 32f,
            MaxSteerAngleDeg = 32f,
            HighSpeedSteerFactor = 0.42f,
            SteerResponseRate = 6.5f,
            IdleRpm = 850f,
            MaxRpm = 6200f,
            ForwardGears = 5,
            ReverseSwitchSpeedMps = 1.25f,
            EngineBrakeDragTorqueNm = 340f
        };

        public static VehicleDrivetrainSettings CreatePreset(VehicleKind kind)
        {
            switch (kind)
            {
                case VehicleKind.IndianCar:
                    return new VehicleDrivetrainSettings
                    {
                        MaxMotorTorqueNm = 1650f, MaxBrakeTorqueNm = 3200f, HandbrakeTorqueNm = 4800f,
                        MaxForwardSpeedKmh = 110f, MaxReverseSpeedKmh = 28f, MaxSteerAngleDeg = 34f,
                        HighSpeedSteerFactor = 0.45f, SteerResponseRate = 7.5f, IdleRpm = 900f, MaxRpm = 6400f,
                        ForwardGears = 5, ReverseSwitchSpeedMps = 1.1f, EngineBrakeDragTorqueNm = 260f
                    };
                case VehicleKind.PickupTruck:
                    return new VehicleDrivetrainSettings
                    {
                        MaxMotorTorqueNm = 2800f, MaxBrakeTorqueNm = 4800f, HandbrakeTorqueNm = 6500f,
                        MaxForwardSpeedKmh = 95f, MaxReverseSpeedKmh = 26f, MaxSteerAngleDeg = 30f,
                        HighSpeedSteerFactor = 0.40f, SteerResponseRate = 5.5f, IdleRpm = 800f, MaxRpm = 5000f,
                        ForwardGears = 5, ReverseSwitchSpeedMps = 1.2f, EngineBrakeDragTorqueNm = 420f
                    };
                case VehicleKind.Jeep:
                    return new VehicleDrivetrainSettings
                    {
                        MaxMotorTorqueNm = 2600f, MaxBrakeTorqueNm = 4000f, HandbrakeTorqueNm = 5800f,
                        MaxForwardSpeedKmh = 98f, MaxReverseSpeedKmh = 30f, MaxSteerAngleDeg = 35f,
                        HighSpeedSteerFactor = 0.44f, SteerResponseRate = 6.2f, IdleRpm = 820f, MaxRpm = 5600f,
                        ForwardGears = 4, ReverseSwitchSpeedMps = 1.2f, EngineBrakeDragTorqueNm = 380f
                    };
                case VehicleKind.Motorcycle:
                    return new VehicleDrivetrainSettings
                    {
                        MaxMotorTorqueNm = 950f, MaxBrakeTorqueNm = 2100f, HandbrakeTorqueNm = 2400f,
                        MaxForwardSpeedKmh = 120f, MaxReverseSpeedKmh = 8f, MaxSteerAngleDeg = 28f,
                        HighSpeedSteerFactor = 0.35f, SteerResponseRate = 9.0f, IdleRpm = 1200f, MaxRpm = 8800f,
                        ForwardGears = 5, ReverseSwitchSpeedMps = 0.6f, EngineBrakeDragTorqueNm = 160f
                    };
                default:
                    return VillageSUV;
            }
        }
    }

    public struct VehicleDrivetrainOutput
    {
        public float MotorTorqueNm;
        public float BrakeTorqueNm;
        public float RearHandbrakeTorqueNm;
        public float SteerAngleDeg;
        public float SpeedKmh;
        public int CurrentGear; // -1 reverse, 0 neutral, 1..N forward
        public float EngineRpm;
        public float NormalizedRpm;
        public bool BrakeLightsOn;
        public bool ReverseLightsOn;
        public float SteeringWheelAngleDeg;
    }

    /// <summary>
    /// Pure C# vehicle drivetrain, smart reverse braking, speed-sensitive steering, and gear/RPM model.
    /// </summary>
    public class VehicleDrivetrainModel
    {
        private readonly VehicleDrivetrainSettings _settings;
        private float _currentSteerInput;
        private float _currentRpm;
        private int _currentGear = 1;

        public float CurrentSteerInput => _currentSteerInput;
        public int CurrentGear => _currentGear;

        public VehicleDrivetrainModel(VehicleDrivetrainSettings settings)
        {
            _settings = settings;
            _currentRpm = settings.IdleRpm;
        }

        public void Reset()
        {
            _currentSteerInput = 0f;
            _currentRpm = _settings.IdleRpm;
            _currentGear = 1;
        }

        public VehicleDrivetrainOutput Step(
            float throttleInput,
            float brakeInput,
            float steerInput,
            bool handbrakeHeld,
            float signedForwardSpeedMps,
            bool hasDriver,
            float dt)
        {
            dt = MathUtil.Clamp(dt, 0f, 0.05f);
            throttleInput = hasDriver ? MathUtil.Clamp01(throttleInput) : 0f;
            brakeInput = hasDriver ? MathUtil.Clamp01(brakeInput) : 0f;
            steerInput = hasDriver ? MathUtil.Clamp(steerInput, -1f, 1f) : 0f;

            float absSpeedMps = MathUtil.Abs(signedForwardSpeedMps);
            float absSpeedKmh = absSpeedMps * 3.6f;

            _currentSteerInput = MathUtil.MoveTowards(_currentSteerInput, steerInput, _settings.SteerResponseRate * dt);
            float speedNorm = MathUtil.Clamp01(absSpeedKmh / MathUtil.Max(1f, _settings.MaxForwardSpeedKmh));
            float steerLimit = MathUtil.Lerp(_settings.MaxSteerAngleDeg, _settings.MaxSteerAngleDeg * _settings.HighSpeedSteerFactor, speedNorm);
            float steerAngleDeg = _currentSteerInput * steerLimit;

            float motorTorque = 0f;
            float brakeTorque = 0f;
            float rearHandbrakeTorque = 0f;
            bool brakeLightsOn = false;
            bool reverseLightsOn = false;

            if (!hasDriver)
            {
                brakeTorque = _settings.MaxBrakeTorqueNm * 0.65f;
                rearHandbrakeTorque = _settings.HandbrakeTorqueNm * 0.5f;
                _currentGear = 0;
            }
            else if (handbrakeHeld)
            {
                rearHandbrakeTorque = _settings.HandbrakeTorqueNm;
                brakeTorque = _settings.MaxBrakeTorqueNm * 0.25f;
                brakeLightsOn = true;
            }
            else if (brakeInput > 0.05f)
            {
                if (signedForwardSpeedMps > _settings.ReverseSwitchSpeedMps)
                {
                    // Moving forward -> brake hard.
                    brakeTorque = _settings.MaxBrakeTorqueNm * brakeInput;
                    brakeLightsOn = true;
                }
                else
                {
                    // Nearly stopped or rolling backward -> engage reverse cleanly (GTA style).
                    if (absSpeedKmh < _settings.MaxReverseSpeedKmh)
                    {
                        float revTaper = 1f - MathUtil.Clamp01(absSpeedKmh / _settings.MaxReverseSpeedKmh);
                        motorTorque = -_settings.MaxMotorTorqueNm * 0.68f * brakeInput * (0.25f + 0.75f * revTaper);
                    }
                    else
                    {
                        brakeTorque = _settings.MaxBrakeTorqueNm * 0.35f;
                    }
                    _currentGear = -1;
                    reverseLightsOn = true;
                    brakeLightsOn = absSpeedMps < 0.8f;
                }
            }
            else if (throttleInput > 0.05f)
            {
                if (signedForwardSpeedMps < -_settings.ReverseSwitchSpeedMps)
                {
                    // Rolling backward and pressing gas -> brake first.
                    brakeTorque = _settings.MaxBrakeTorqueNm * throttleInput;
                    brakeLightsOn = true;
                }
                else
                {
                    if (absSpeedKmh < _settings.MaxForwardSpeedKmh)
                    {
                        float fwdTaper = 1f - MathUtil.Clamp01(absSpeedKmh / _settings.MaxForwardSpeedKmh);
                        motorTorque = _settings.MaxMotorTorqueNm * throttleInput * (0.3f + 0.7f * fwdTaper);
                    }
                    _currentGear = ComputeForwardGear(absSpeedKmh);
                }
            }
            else
            {
                // Gentle engine braking when coasting.
                brakeTorque = _settings.EngineBrakeDragTorqueNm;
                _currentGear = absSpeedKmh < 1.2f ? 0 : (signedForwardSpeedMps < 0f ? -1 : ComputeForwardGear(absSpeedKmh));
            }

            // Compute smooth engine RPM for audio synthesis.
            float targetRpm;
            if (!hasDriver)
            {
                targetRpm = 0f;
            }
            else if (_currentGear <= 0)
            {
                float load = _currentGear == -1 ? brakeInput : throttleInput * 0.4f;
                targetRpm = MathUtil.Lerp(_settings.IdleRpm, _settings.MaxRpm * 0.52f, MathUtil.Clamp01(absSpeedKmh / 35f + load * 0.35f));
            }
            else
            {
                float gearSpan = _settings.MaxForwardSpeedKmh / _settings.ForwardGears;
                float gearMin = (_currentGear - 1) * gearSpan * 0.72f;
                float inGearNorm = MathUtil.Clamp01((absSpeedKmh - gearMin) / MathUtil.Max(1f, gearSpan * 1.1f));
                targetRpm = MathUtil.Lerp(_settings.IdleRpm + 350f, _settings.MaxRpm * 0.96f, inGearNorm);
                if (throttleInput > 0.1f)
                    targetRpm = MathUtil.Min(_settings.MaxRpm, targetRpm + throttleInput * 450f);
            }

            float rpmRate = hasDriver ? 7.5f : 3.0f;
            _currentRpm = MathUtil.Lerp(_currentRpm, targetRpm, 1f - MathUtil.Exp(-rpmRate * dt));
            float normRpm = MathUtil.Clamp01((_currentRpm - _settings.IdleRpm) / MathUtil.Max(1f, _settings.MaxRpm - _settings.IdleRpm));

            return new VehicleDrivetrainOutput
            {
                MotorTorqueNm = motorTorque,
                BrakeTorqueNm = brakeTorque,
                RearHandbrakeTorqueNm = rearHandbrakeTorque,
                SteerAngleDeg = steerAngleDeg,
                SpeedKmh = absSpeedKmh,
                CurrentGear = _currentGear,
                EngineRpm = _currentRpm,
                NormalizedRpm = normRpm,
                BrakeLightsOn = brakeLightsOn,
                ReverseLightsOn = reverseLightsOn,
                SteeringWheelAngleDeg = -_currentSteerInput * 135f
            };
        }

        private int ComputeForwardGear(float speedKmh)
        {
            float gearSpan = _settings.MaxForwardSpeedKmh / MathUtil.Max(1, _settings.ForwardGears);
            int gear = (int)(speedKmh / MathUtil.Max(1f, gearSpan)) + 1;
            if (gear < 1) gear = 1;
            if (gear > _settings.ForwardGears) gear = _settings.ForwardGears;
            return gear;
        }
    }
}
