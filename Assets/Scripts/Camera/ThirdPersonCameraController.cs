using BharatOpenWorld.Core;
using UnityEngine;

namespace BharatOpenWorld.CameraSystem
{
    /// <summary>
    /// Third-person orbit and GTA-style vehicle chase camera with SphereCast wall occlusion avoidance
    /// and subtle landing/collision shake impulses.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ThirdPersonCameraController : MonoBehaviour
    {
        private ThirdPersonCameraModel _model;
        private Camera _cam;
        private Transform _target;
        private bool _isVehicleMode;
        private float _shakeIntensity;
        private float _shakeDecay = 3.2f;
        private int _occlusionMask;

        public float YawDeg => _model != null ? _model.YawDeg : transform.eulerAngles.y;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.nearClipPlane = 0.25f;
            _cam.farClipPlane = 360f;
            _model = new ThirdPersonCameraModel(ThirdPersonCameraSettings.Default, 20f, 14f);
            // Ignore Player, Vehicle, and Water layers so camera never snaps abruptly onto target hood/head.
            _occlusionMask = ~((1 << GameConstants.PlayerLayer) | (1 << GameConstants.VehicleLayer) | (1 << GameConstants.WaterLayer));
            gameObject.tag = GameConstants.MainCameraTag;
        }

        public void SetTarget(Transform target, bool isVehicle, bool snapImmediately = false)
        {
            _target = target;
            _isVehicleMode = isVehicle;
            if (snapImmediately && target != null)
            {
                Vec3 pos = new Vec3(target.position.x, target.position.y, target.position.z);
                _model.SnapBehind(pos, target.eulerAngles.y, isVehicle);
                ApplyPose(0f, Vec2.Zero, 0.016f);
            }
        }

        public void AddShake(float intensity)
        {
            _shakeIntensity = Mathf.Clamp(_shakeIntensity + intensity, 0f, 0.6f);
        }

        public void StepCamera(Vec2 lookDelta, float targetSpeedMps, float dt)
        {
            if (_target == null) return;
            ApplyPose(targetSpeedMps, lookDelta, dt);
        }

        private void ApplyPose(float targetSpeedMps, Vec2 lookDelta, float dt)
        {
            Vec3 targetPos = new Vec3(_target.position.x, _target.position.y, _target.position.z);
            var pose = _model.Step(targetPos, _target.eulerAngles.y, targetSpeedMps, lookDelta, _isVehicleMode, dt);

            Vector3 pivot = new Vector3(pose.PivotPosition.X, pose.PivotPosition.Y, pose.PivotPosition.Z);
            Vector3 desired = new Vector3(pose.DesiredCameraPosition.X, pose.DesiredCameraPosition.Y, pose.DesiredCameraPosition.Z);
            Vector3 toCam = desired - pivot;
            float desiredDist = toCam.magnitude;

            Vector3 finalPos = desired;
            if (desiredDist > 0.01f)
            {
                Vector3 dir = toCam / desiredDist;
                if (Physics.SphereCast(pivot, 0.28f, dir, out RaycastHit hit, desiredDist, _occlusionMask, QueryTriggerInteraction.Ignore))
                {
                    float safeDist = _model.ResolveCollisionDistance(hit.distance, desiredDist);
                    finalPos = pivot + dir * safeDist;
                }
            }

            if (_shakeIntensity > 0.002f)
            {
                Vector3 shake = new Vector3(
                    Mathf.Sin(Time.unscaledTime * 47f),
                    Mathf.Cos(Time.unscaledTime * 59f),
                    0f) * _shakeIntensity * 0.25f;
                finalPos += shake;
                _shakeIntensity = Mathf.MoveTowards(_shakeIntensity, 0f, _shakeDecay * dt);
            }

            transform.position = finalPos;
            transform.LookAt(pivot);
            _cam.fieldOfView = pose.FieldOfView;
        }
    }
}
