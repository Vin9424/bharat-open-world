using BharatOpenWorld.Core;
using BharatOpenWorld.Environment;
using UnityEngine;

namespace BharatOpenWorld.Player
{
    /// <summary>
    /// Third-person player MonoBehaviour wrapping CharacterController, deterministic locomotion physics,
    /// footstep/landing audio, health/stamina, and vehicle proximity checks.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerVisualAnimator visualAnimator;
        [SerializeField] private AudioSource sfxSource;

        [Header("Audio Clips")]
        [SerializeField] private AudioClip footstepDirtClip;
        [SerializeField] private AudioClip footstepAsphaltClip;
        [SerializeField] private AudioClip landClip;

        [Header("Stats")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float currentHealth = 100f;

        private CharacterController _cc;
        private PlayerLocomotionModel _locomotion;
        private bool _isGrounded;
        private float _lastFootstepPitchToggle = 1f;

        public float HealthNormalized => maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 1f;
        public float StaminaNormalized { get; private set; } = 1f;
        public float CurrentHealth => currentHealth;
        public float HorizontalSpeed => _locomotion != null ? _locomotion.HorizontalSpeed : 0f;
        public bool IsInVehicle => _locomotion != null && _locomotion.IsInVehicle;
        public PlayerAnimationState CurrentAnimState { get; private set; } = PlayerAnimationState.Idle;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            ConfigureCharacterController();
            if (visualAnimator == null)
                visualAnimator = GetComponent<PlayerVisualAnimator>();
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.spatialBlend = 0.25f;
                sfxSource.playOnAwake = false;
            }
            _locomotion = new PlayerLocomotionModel(PlayerLocomotionSettings.Default, transform.eulerAngles.y);
            gameObject.tag = GameConstants.PlayerTag;
        }

        private void ConfigureCharacterController()
        {
            _cc.height = 1.80f;
            _cc.radius = 0.34f;
            _cc.center = new Vector3(0f, 0.90f, 0f);
            _cc.stepOffset = 0.42f;
            _cc.slopeLimit = 46f;
            _cc.skinWidth = 0.04f;
        }

        public void SetAudioClips(AudioClip dirtStep, AudioClip asphaltStep, AudioClip land)
        {
            footstepDirtClip = dirtStep;
            footstepAsphaltClip = asphaltStep;
            landClip = land;
        }

        public void SetVisualAnimator(PlayerVisualAnimator anim)
        {
            visualAnimator = anim;
        }

        public void SetHealth(float health)
        {
            currentHealth = Mathf.Clamp(health, 1f, maxHealth);
        }

        public void ApplyWorldBoundsClamp(float halfExtent)
        {
            Vector3 p = transform.position;
            float clampedX = Mathf.Clamp(p.x, -halfExtent, halfExtent);
            float clampedZ = Mathf.Clamp(p.z, -halfExtent, halfExtent);
            if (!Mathf.Approximately(clampedX, p.x) || !Mathf.Approximately(clampedZ, p.z))
            {
                TeleportTo(new Vector3(clampedX, p.y, clampedZ), transform.eulerAngles.y);
            }
        }

        public void TeleportTo(Vector3 worldPos, float yawDeg)
        {
            bool prevEnabled = _cc.enabled;
            _cc.enabled = false;
            transform.SetPositionAndRotation(worldPos, Quaternion.Euler(0f, yawDeg, 0f));
            _cc.enabled = prevEnabled;
            _locomotion?.ResetMotion(yawDeg);
        }

        public void SetInVehicle(bool inVehicle, Transform seatTransform = null, float exitYawDeg = 0f)
        {
            _locomotion.SetInVehicle(inVehicle, exitYawDeg);
            if (inVehicle)
            {
                _cc.enabled = false;
                if (seatTransform != null)
                {
                    transform.SetParent(seatTransform, false);
                    transform.localPosition = Vector3.zero;
                    transform.localRotation = Quaternion.identity;
                }
                SetBodyVisible(false);
            }
            else
            {
                transform.SetParent(null, true);
                SetBodyVisible(true);
                _cc.enabled = true;
            }
        }

        private void SetBodyVisible(bool visible)
        {
            var renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].enabled = visible;
        }

        public void TickPlayer(GameInputState input, float cameraYawDeg, float dt)
        {
            if (_locomotion == null) return;

            if (_locomotion.IsInVehicle)
            {
                var driveOut = _locomotion.Step(Vec2.Zero, false, false, true, cameraYawDeg, dt);
                CurrentAnimState = driveOut.AnimState;
                StaminaNormalized = driveOut.StaminaNormalized;
                if (visualAnimator != null) visualAnimator.UpdateAnimation(driveOut, dt);
                return;
            }

            _isGrounded = CheckGrounded();
            var output = _locomotion.Step(input.Move, input.SprintHeld, input.JumpPressed, _isGrounded, cameraYawDeg, dt);

            Vector3 moveVec = new Vector3(output.Displacement.X, output.Displacement.Y, output.Displacement.Z);
            if (_cc.enabled)
            {
                _cc.Move(moveVec);
            }
            transform.rotation = Quaternion.Euler(0f, output.FacingYawDeg, 0f);

            // Safety recovery if player walks into deep river bottom or falls below world.
            if (transform.position.y < -12f)
            {
                float safeY = WorldTerrainMath.SampleHeight(transform.position.x, transform.position.z) + 1.2f;
                TeleportTo(new Vector3(transform.position.x, Mathf.Max(safeY, 0.5f), transform.position.z), output.FacingYawDeg);
            }

            ApplyWorldBoundsClamp(GameConstants.WorldHalfSize - 6f);

            StaminaNormalized = output.StaminaNormalized;
            CurrentAnimState = output.AnimState;

            if (output.FootstepTriggered) PlayFootstep();
            if (output.LandTriggered && landClip != null && sfxSource != null)
                sfxSource.PlayOneShot(landClip, Mathf.Clamp01(output.ImpactSpeed / 14f) * 0.7f);

            if (visualAnimator != null)
                visualAnimator.UpdateAnimation(output, dt);
        }

        private bool CheckGrounded()
        {
            if (_cc.isGrounded) return true;
            Vector3 origin = transform.position + Vector3.up * 0.36f;
            float dist = 0.44f;
            return Physics.SphereCast(origin, 0.24f, Vector3.down, out _, dist, ~((1 << GameConstants.PlayerLayer) | (1 << GameConstants.WaterLayer)), QueryTriggerInteraction.Ignore);
        }

        private void PlayFootstep()
        {
            if (sfxSource == null) return;
            bool onAsphalt = WorldTerrainMath.DistanceToMainAsphaltRoad(transform.position.x, transform.position.z) <= WorldTerrainMath.RoadHalfWidthMain + 0.5f;
            AudioClip clip = onAsphalt ? (footstepAsphaltClip ?? footstepDirtClip) : (footstepDirtClip ?? footstepAsphaltClip);
            if (clip == null) return;

            _lastFootstepPitchToggle = _lastFootstepPitchToggle > 1f ? 0.94f : 1.06f;
            sfxSource.pitch = _lastFootstepPitchToggle;
            sfxSource.PlayOneShot(clip, 0.48f);
        }
    }
}
