using System;
using BharatOpenWorld.Core;
using UnityEngine;

namespace BharatOpenWorld.Vehicles
{
    /// <summary>
    /// Physics-driven vehicle MonoBehaviour using Rigidbody + WheelColliders + anti-roll bars,
    /// visual wheel sync, lights, engine/horn audio, collision shake, and safe exit position queries.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class VehicleController : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private string vehicleId = "VillageSUV";
        [SerializeField] private string displayName = "Village SUV";
        [SerializeField] private VehicleKind vehicleKind = VehicleKind.SUV;
        [SerializeField] private float massKg = 1480f;
        [SerializeField] private Vector3 centerOfMassOffset = new Vector3(0f, -0.48f, 0.08f);
        [SerializeField] private float antiRollForce = 7500f;
        [SerializeField] private float enterRadius = 3.4f;

        [Header("Wheel Colliders")]
        [SerializeField] private WheelCollider wheelFL;
        [SerializeField] private WheelCollider wheelFR;
        [SerializeField] private WheelCollider wheelRL;
        [SerializeField] private WheelCollider wheelRR;

        [Header("Visual Meshes")]
        [SerializeField] private Transform meshFL;
        [SerializeField] private Transform meshFR;
        [SerializeField] private Transform meshRL;
        [SerializeField] private Transform meshRR;
        [SerializeField] private Transform steeringWheelTransform;
        [SerializeField] private Transform driverSeatTransform;

        [Header("Lights")]
        [SerializeField] private Light[] headlightSpots;
        [SerializeField] private Renderer[] headlightLensRenderers;
        [SerializeField] private Renderer[] brakeLightRenderers;
        [SerializeField] private Renderer[] reverseLightRenderers;

        [Header("Audio")]
        [SerializeField] private AudioSource engineSource;
        [SerializeField] private AudioSource hornSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip doorClip;

        private Rigidbody _rb;
        private VehicleDrivetrainModel _drivetrain;
        private VehicleDrivetrainOutput _lastOutput;
        private bool _hasDriver;
        private bool _headlightsOn;
        private Quaternion _steeringWheelBaseRot;
        private MaterialPropertyBlock _mpb;
        private Action<float> _onCollisionShake;

        public string VehicleId => vehicleId;
        public string DisplayName => displayName;
        public float EnterRadius => enterRadius;
        public Transform DriverSeat => driverSeatTransform != null ? driverSeatTransform : transform;
        public bool HasDriver => _hasDriver;
        public bool HeadlightsOn => _headlightsOn;
        public float SpeedKmh => _lastOutput.SpeedKmh;
        public float SpeedMps => _rb != null ? _rb.velocity.magnitude : 0f;
        public int CurrentGear => _lastOutput.CurrentGear;

        private static readonly Color BrakeOffCol = new Color(0.28f, 0.03f, 0.03f);
        private static readonly Color BrakeOnCol = new Color(1.0f, 0.08f, 0.04f);
        private static readonly Color ReverseOffCol = new Color(0.22f, 0.22f, 0.22f);
        private static readonly Color ReverseOnCol = new Color(1.0f, 0.96f, 0.85f);
        private static readonly Color HeadlightOffCol = new Color(0.55f, 0.58f, 0.62f);
        private static readonly Color HeadlightOnCol = new Color(1.0f, 0.95f, 0.78f);

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _mpb = new MaterialPropertyBlock();
            ConfigureRigidbody();
            _drivetrain = new VehicleDrivetrainModel(VehicleDrivetrainSettings.CreatePreset(vehicleKind));
            if (steeringWheelTransform != null)
                _steeringWheelBaseRot = steeringWheelTransform.localRotation;
            gameObject.tag = GameConstants.VehicleTag;
            UpdateLightsVisual(false, false);
        }

        private void ConfigureRigidbody()
        {
            _rb.mass = massKg;
            _rb.drag = 0.04f;
            _rb.angularDrag = 0.6f;
            _rb.centerOfMass = centerOfMassOffset;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        public void SetupRuntimeReferences(
            WheelCollider fl, WheelCollider fr, WheelCollider rl, WheelCollider rr,
            Transform mfl, Transform mfr, Transform mrl, Transform mrr,
            Transform steeringWheel, Transform seat,
            Light[] headSpots, Renderer[] headLenses, Renderer[] brakeLenses, Renderer[] revLenses,
            AudioClip engineLoop, AudioClip hornClip, AudioClip doorSound)
        {
            wheelFL = fl; wheelFR = fr; wheelRL = rl; wheelRR = rr;
            meshFL = mfl; meshFR = mfr; meshRL = mrl; meshRR = mrr;
            steeringWheelTransform = steeringWheel;
            driverSeatTransform = seat;
            headlightSpots = headSpots;
            headlightLensRenderers = headLenses;
            brakeLightRenderers = brakeLenses;
            reverseLightRenderers = revLenses;
            doorClip = doorSound;

            if (steeringWheelTransform != null)
                _steeringWheelBaseRot = steeringWheelTransform.localRotation;

            engineSource = gameObject.AddComponent<AudioSource>();
            engineSource.clip = engineLoop;
            engineSource.loop = true;
            engineSource.playOnAwake = false;
            engineSource.spatialBlend = 0.75f;
            engineSource.volume = 0f;

            hornSource = gameObject.AddComponent<AudioSource>();
            hornSource.clip = hornClip;
            hornSource.loop = true;
            hornSource.playOnAwake = false;
            hornSource.spatialBlend = 0.6f;
            hornSource.volume = 0.6f;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0.5f;
        }

        public void BindCollisionShakeCallback(Action<float> onShake)
        {
            _onCollisionShake = onShake;
        }

        public void SetHasDriver(bool hasDriver)
        {
            _hasDriver = hasDriver;
            if (sfxSource != null && doorClip != null)
                sfxSource.PlayOneShot(doorClip, 0.7f);

            if (engineSource != null && engineSource.clip != null)
            {
                if (hasDriver && !engineSource.isPlaying) engineSource.Play();
            }
            if (!hasDriver && hornSource != null && hornSource.isPlaying)
                hornSource.Stop();
        }

        public void SetHeadlights(bool on)
        {
            _headlightsOn = on;
            UpdateLightsVisual(_lastOutput.BrakeLightsOn, _lastOutput.ReverseLightsOn);
        }

        public void ToggleHeadlights()
        {
            SetHeadlights(!_headlightsOn);
        }

        public void TeleportTo(Vector3 pos, float yawDeg)
        {
            if (_rb != null)
            {
                _rb.velocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yawDeg, 0f));
            _drivetrain?.Reset();
        }

        public void StepVehiclePhysics(GameInputState input, float fixedDt)
        {
            if (_rb == null || _drivetrain == null) return;

            float signedForwardSpeed = Vector3.Dot(_rb.velocity, transform.forward);
            _lastOutput = _drivetrain.Step(
                input.Throttle,
                input.Brake,
                input.Steer,
                input.HandbrakeHeld,
                signedForwardSpeed,
                _hasDriver,
                fixedDt);

            ApplyWheelForces(_lastOutput);
            ApplyAntiRollBar(wheelFL, wheelFR);
            ApplyAntiRollBar(wheelRL, wheelRR);
            ClampToWorldBounds(GameConstants.WorldHalfSize - 9f);
            UpdateWheelVisuals();
            UpdateLightsVisual(_lastOutput.BrakeLightsOn, _lastOutput.ReverseLightsOn);
            UpdateAudio(input.HornHeld && _hasDriver, fixedDt);

            if (steeringWheelTransform != null)
            {
                steeringWheelTransform.localRotation = _steeringWheelBaseRot * Quaternion.Euler(0f, 0f, _lastOutput.SteeringWheelAngleDeg);
            }
        }

        private void ApplyWheelForces(VehicleDrivetrainOutput output)
        {
            if (wheelFL != null) wheelFL.steerAngle = output.SteerAngleDeg;
            if (wheelFR != null) wheelFR.steerAngle = output.SteerAngleDeg;

            // AWD torque split gives responsive village dirt-road hill climbs on mobile controls.
            float frontTorque = output.MotorTorqueNm * 0.4f;
            float rearTorque = output.MotorTorqueNm * 0.6f;

            if (wheelFL != null) { wheelFL.motorTorque = frontTorque; wheelFL.brakeTorque = output.BrakeTorqueNm; }
            if (wheelFR != null) { wheelFR.motorTorque = frontTorque; wheelFR.brakeTorque = output.BrakeTorqueNm; }
            if (wheelRL != null) { wheelRL.motorTorque = rearTorque; wheelRL.brakeTorque = output.BrakeTorqueNm + output.RearHandbrakeTorqueNm; }
            if (wheelRR != null) { wheelRR.motorTorque = rearTorque; wheelRR.brakeTorque = output.BrakeTorqueNm + output.RearHandbrakeTorqueNm; }
        }

        private void ApplyAntiRollBar(WheelCollider left, WheelCollider right)
        {
            if (left == null || right == null) return;
            float travelL = 1f;
            float travelR = 1f;

            bool groundedL = left.GetGroundHit(out WheelHit hitL);
            if (groundedL && left.suspensionDistance > 0.01f)
                travelL = (-left.transform.InverseTransformPoint(hitL.point).y - left.radius) / left.suspensionDistance;

            bool groundedR = right.GetGroundHit(out WheelHit hitR);
            if (groundedR && right.suspensionDistance > 0.01f)
                travelR = (-right.transform.InverseTransformPoint(hitR.point).y - right.radius) / right.suspensionDistance;

            float force = (travelL - travelR) * antiRollForce;
            if (groundedL) _rb.AddForceAtPosition(left.transform.up * -force, left.transform.position);
            if (groundedR) _rb.AddForceAtPosition(right.transform.up * force, right.transform.position);
        }

        private void ClampToWorldBounds(float halfExtent)
        {
            Vector3 p = _rb.position;
            if (Mathf.Abs(p.x) > halfExtent || Mathf.Abs(p.z) > halfExtent)
            {
                p.x = Mathf.Clamp(p.x, -halfExtent, halfExtent);
                p.z = Mathf.Clamp(p.z, -halfExtent, halfExtent);
                _rb.position = p;
                _rb.velocity *= 0.25f;
            }
            if (p.y < -8f)
            {
                TeleportTo(new Vector3(2.3f, 1.2f, -5.5f), 0f);
            }
        }

        private void UpdateWheelVisuals()
        {
            SyncWheel(wheelFL, meshFL);
            SyncWheel(wheelFR, meshFR);
            SyncWheel(wheelRL, meshRL);
            SyncWheel(wheelRR, meshRR);
        }

        private static void SyncWheel(WheelCollider col, Transform visual)
        {
            if (col == null || visual == null) return;
            col.GetWorldPose(out Vector3 pos, out Quaternion rot);
            visual.SetPositionAndRotation(pos, rot);
        }

        private void UpdateLightsVisual(bool brakeOn, bool reverseOn)
        {
            if (headlightSpots != null)
            {
                for (int i = 0; i < headlightSpots.Length; i++)
                    if (headlightSpots[i] != null) headlightSpots[i].enabled = _headlightsOn;
            }
            ApplyEmissiveColor(headlightLensRenderers, _headlightsOn ? HeadlightOnCol : HeadlightOffCol, _headlightsOn ? 2.4f : 0f);
            ApplyEmissiveColor(brakeLightRenderers, brakeOn ? BrakeOnCol : BrakeOffCol, brakeOn ? 2.8f : (_headlightsOn ? 0.55f : 0f));
            ApplyEmissiveColor(reverseLightRenderers, reverseOn ? ReverseOnCol : ReverseOffCol, reverseOn ? 2.1f : 0f);
        }

        private void ApplyEmissiveColor(Renderer[] renderers, Color col, float emissionScale)
        {
            if (renderers == null || _mpb == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                renderers[i].GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", col);
                _mpb.SetColor("_Color", col);
                _mpb.SetColor("_EmissionColor", col * emissionScale);
                renderers[i].SetPropertyBlock(_mpb);
            }
        }

        private void UpdateAudio(bool hornHeld, float dt)
        {
            if (engineSource != null && engineSource.clip != null)
            {
                float targetPitch = Mathf.Lerp(0.75f, 2.05f, _lastOutput.NormalizedRpm);
                float targetVol = _hasDriver ? Mathf.Lerp(0.18f, 0.42f, _lastOutput.NormalizedRpm) : 0f;
                engineSource.pitch = Mathf.Lerp(engineSource.pitch, targetPitch, dt * 8f);
                engineSource.volume = Mathf.Lerp(engineSource.volume, targetVol, dt * 6f);
                if (!_hasDriver && engineSource.volume < 0.01f && engineSource.isPlaying)
                    engineSource.Stop();
            }

            if (hornSource != null && hornSource.clip != null)
            {
                if (hornHeld && !hornSource.isPlaying) hornSource.Play();
                else if (!hornHeld && hornSource.isPlaying) hornSource.Stop();
            }
        }

        /// <summary>
        /// Finds a clear capsule position around the vehicle so the player never spawns inside walls or rocks.
        /// </summary>
        public Vector3 FindSafeExitPosition()
        {
            Vector3[] localOffsets =
            {
                new Vector3(-2.15f, 0.25f, 0.1f), // Left driver door (standard Indian right-side driver/left fallback)
                new Vector3(2.15f, 0.25f, 0.1f),  // Right door
                new Vector3(0f, 0.25f, -3.2f),    // Rear
                new Vector3(0f, 2.35f, 0f)        // Roof emergency fallback
            };

            int mask = ~((1 << GameConstants.PlayerLayer) | (1 << GameConstants.VehicleLayer) | (1 << GameConstants.WaterLayer));
            for (int i = 0; i < localOffsets.Length; i++)
            {
                Vector3 candidate = transform.TransformPoint(localOffsets[i]);
                if (!Physics.CheckCapsule(candidate + Vector3.up * 0.35f, candidate + Vector3.up * 1.45f, 0.34f, mask, QueryTriggerInteraction.Ignore))
                {
                    return candidate;
                }
            }
            return transform.position + Vector3.up * 2.4f;
        }

        private void OnCollisionEnter(Collision collision)
        {
            float impact = collision.relativeVelocity.magnitude;
            if (impact > 4.5f && _hasDriver)
            {
                _onCollisionShake?.Invoke(Mathf.Clamp01(impact / 22f) * 0.45f);
            }
        }
    }
}
