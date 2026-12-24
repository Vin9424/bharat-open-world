using UnityEngine;

namespace BharatOpenWorld.Player
{
    /// <summary>
    /// Animates the player via an assigned Unity Animator Controller when present,
    /// and simultaneously drives a clean articulated humanoid rig fallback for the built-in vertical slice character.
    /// </summary>
    public class PlayerVisualAnimator : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int GroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int SprintingHash = Animator.StringToHash("IsSprinting");
        private static readonly int JumpingHash = Animator.StringToHash("IsJumping");
        private static readonly int DrivingHash = Animator.StringToHash("IsDriving");
        private static readonly int VerticalVelHash = Animator.StringToHash("VerticalVelocity");

        [SerializeField] private Animator animator;
        [SerializeField] private Transform bodyRoot;
        [SerializeField] private Transform torsoPivot;
        [SerializeField] private Transform headPivot;
        [SerializeField] private Transform leftArmPivot;
        [SerializeField] private Transform rightArmPivot;
        [SerializeField] private Transform leftLegPivot;
        [SerializeField] private Transform rightLegPivot;

        private float _gaitPhase;
        private float _landingSquash;

        public void ConfigureRig(
            Animator assignedAnimator,
            Transform root,
            Transform torso,
            Transform head,
            Transform leftArm,
            Transform rightArm,
            Transform leftLeg,
            Transform rightLeg)
        {
            animator = assignedAnimator;
            bodyRoot = root;
            torsoPivot = torso;
            headPivot = head;
            leftArmPivot = leftArm;
            rightArmPivot = rightArm;
            leftLegPivot = leftLeg;
            rightLegPivot = rightLeg;
        }

        public void UpdateAnimation(PlayerLocomotionOutput motion, float dt)
        {
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetFloat(SpeedHash, motion.HorizontalSpeed, 0.08f, dt);
                animator.SetBool(GroundedHash, motion.IsGrounded);
                animator.SetBool(SprintingHash, motion.IsSprinting);
                animator.SetBool(JumpingHash, motion.AnimState == PlayerAnimationState.Jump);
                animator.SetBool(DrivingHash, motion.AnimState == PlayerAnimationState.Driving);
                animator.SetFloat(VerticalVelHash, motion.VerticalVelocity);
            }

            if (bodyRoot == null || torsoPivot == null) return;

            if (motion.LandTriggered)
                _landingSquash = Mathf.Clamp01(motion.ImpactSpeed / 14f) * 0.2f;
            _landingSquash = Mathf.MoveTowards(_landingSquash, 0f, dt * 1.4f);

            float speedNorm = Mathf.Clamp01(motion.HorizontalSpeed / 5.4f);
            float sprintBoost = motion.IsSprinting ? 1.35f : 1f;

            if (motion.AnimState == PlayerAnimationState.Driving)
            {
                SetLocalRot(torsoPivot, 8f, 0f, 0f);
                SetLocalRot(headPivot, -4f, 0f, 0f);
                SetLocalRot(leftArmPivot, -58f, 0f, 10f);
                SetLocalRot(rightArmPivot, -58f, 0f, -10f);
                SetLocalRot(leftLegPivot, -78f, 0f, 4f);
                SetLocalRot(rightLegPivot, -78f, 0f, -4f);
                bodyRoot.localPosition = Vector3.zero;
                bodyRoot.localScale = Vector3.one;
                return;
            }

            if (!motion.IsGrounded)
            {
                float rise = Mathf.Clamp(motion.VerticalVelocity / 8f, -1f, 1f);
                SetLocalRot(torsoPivot, -rise * 8f + 10f, 0f, 0f);
                SetLocalRot(headPivot, 0f, 0f, 0f);
                SetLocalRot(leftArmPivot, -35f - rise * 25f, 0f, 14f);
                SetLocalRot(rightArmPivot, -20f - rise * 18f, 0f, -14f);
                SetLocalRot(leftLegPivot, rise > 0f ? -32f : 18f, 0f, 0f);
                SetLocalRot(rightLegPivot, rise > 0f ? 14f : -28f, 0f, 0f);
                bodyRoot.localPosition = Vector3.zero;
                bodyRoot.localScale = new Vector3(0.97f, 1.04f, 0.97f);
                return;
            }

            if (motion.HorizontalSpeed > 0.2f)
            {
                _gaitPhase += dt * (4.2f + speedNorm * 6.8f) * sprintBoost;
                float swing = Mathf.Sin(_gaitPhase) * (18f + speedNorm * 24f) * (motion.IsSprinting ? 1.18f : 1f);
                float bob = Mathf.Abs(Mathf.Sin(_gaitPhase)) * (0.04f + speedNorm * 0.055f);
                float forwardLean = motion.IsSprinting ? 14f : (speedNorm * 7f);

                SetLocalRot(torsoPivot, forwardLean, Mathf.Sin(_gaitPhase) * 4.5f, 0f);
                SetLocalRot(headPivot, -forwardLean * 0.65f, 0f, 0f);
                SetLocalRot(leftLegPivot, swing, 0f, 0f);
                SetLocalRot(rightLegPivot, -swing, 0f, 0f);
                SetLocalRot(leftArmPivot, -swing * 0.85f, 0f, 6f);
                SetLocalRot(rightArmPivot, swing * 0.85f, 0f, -6f);
                bodyRoot.localPosition = new Vector3(0f, bob - _landingSquash * 0.25f, 0f);
            }
            else
            {
                _gaitPhase += dt * 1.9f;
                float breathe = Mathf.Sin(_gaitPhase) * 1.5f;
                SetLocalRot(torsoPivot, breathe * 0.8f, 0f, 0f);
                SetLocalRot(headPivot, -breathe * 0.5f, Mathf.Sin(_gaitPhase * 0.5f) * 3f, 0f);
                SetLocalRot(leftLegPivot, 0f, 0f, 1.5f);
                SetLocalRot(rightLegPivot, 0f, 0f, -1.5f);
                SetLocalRot(leftArmPivot, breathe, 0f, 4f);
                SetLocalRot(rightArmPivot, -breathe, 0f, -4f);
                bodyRoot.localPosition = new Vector3(0f, -_landingSquash * 0.3f, 0f);
            }

            float sy = 1f - _landingSquash;
            float sxz = 1f + _landingSquash * 0.4f;
            bodyRoot.localScale = new Vector3(sxz, sy, sxz);
        }

        private static void SetLocalRot(Transform t, float x, float y, float z)
        {
            if (t != null) t.localRotation = Quaternion.Euler(x, y, z);
        }
    }
}
