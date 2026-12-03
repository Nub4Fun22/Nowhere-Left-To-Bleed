using System;
using NLTB.Core.Data;
using NLTB.Core.Enums;
using UnityEngine;

namespace NLTB.Anatomy
{
    /// <summary>
    /// Physics-driven Active Ragdoll built on Unity PhysX ConfigurableJoint SlerpDrives and a PD upright balance controller.
    /// Responds dynamically to localized limb crippling (limping lean, kneeling/crawling height drop, limp arms),
    /// directional impact staggers, and full ragdoll collapse upon incapacitation.
    /// </summary>
    public sealed class ActiveRagdollController : MonoBehaviour
    {
        [Serializable]
        public struct ArticulatedLimbEntry
        {
            public LimbType Limb;
            public Rigidbody Body;
            public ConfigurableJoint Joint;
            public float BaseSpringMultiplier;
        }

        [Header("Profile & Core Rig")]
        [SerializeField] private NPCProfileData profileData = null;
        [SerializeField] private Rigidbody torsoBody = null;
        [SerializeField] private ArticulatedLimbEntry[] articulatedLimbs = new ArticulatedLimbEntry[0];

        [Header("Active Balance PD Controller")]
        [SerializeField] private LayerMask groundMask = ~0;
        [Min(0.3f)] [SerializeField] private float standingTorsoHeight = 1.12f;
        [Min(0.2f)] [SerializeField] private float limpingTorsoHeight = 1.00f;
        [Min(0.2f)] [SerializeField] private float kneelingTorsoHeight = 0.62f;
        [Min(0.15f)] [SerializeField] private float crawlingTorsoHeight = 0.34f;
        [Min(10f)] [SerializeField] private float heightSpringStrength = 950f;
        [Min(1f)] [SerializeField] private float heightDamper = 110f;
        [Min(10f)] [SerializeField] private float uprightTorqueStrength = 420f;
        [Min(1f)] [SerializeField] private float uprightTorqueDamper = 48f;
        [Min(0.5f)] [SerializeField] private float groundCheckDistance = 2.4f;

        [Header("Joint Drive Tuning")]
        [Min(10f)] [SerializeField] private float defaultJointSpring = 550f;
        [Min(1f)] [SerializeField] private float defaultJointDamper = 42f;
        [Min(0f)] [SerializeField] private float crippledLimbSpring = 18f;
        [Min(0f)] [SerializeField] private float crippledLimbDamper = 6f;

        private readonly bool[] _limbCrippled = new bool[6];
        private MobilityStatus _mobilityStatus = MobilityStatus.Normal;
        private bool _isFullRagdoll;
        private float _staggerRemainingSeconds;
        private float _activeSpringStrength;
        private float _activeDamper;
        private Quaternion _desiredFacingRotation;

        public Rigidbody TorsoBody => torsoBody;
        public bool IsFullRagdoll => _isFullRagdoll;
        public bool IsStaggered => _staggerRemainingSeconds > 0f;

        private void Awake()
        {
            _activeSpringStrength = profileData != null ? profileData.ActiveRagdollSpringStrength : defaultJointSpring;
            _activeDamper = profileData != null ? profileData.ActiveRagdollDamper : defaultJointDamper;

            if (torsoBody != null)
            {
                _desiredFacingRotation = Quaternion.Euler(0f, torsoBody.rotation.eulerAngles.y, 0f);
            }
            else
            {
                _desiredFacingRotation = transform.rotation;
            }

            DisableSelfCollisions();
            ApplyJointDriveProfile(1f);
        }

        private void FixedUpdate()
        {
            if (_isFullRagdoll || torsoBody == null)
            {
                return;
            }

            float dt = Time.fixedDeltaTime;
            float balanceScale = 1f;

            if (_staggerRemainingSeconds > 0f)
            {
                _staggerRemainingSeconds = Mathf.Max(0f, _staggerRemainingSeconds - dt);
                balanceScale = 0.22f;
                if (_staggerRemainingSeconds <= 0f)
                {
                    ApplyJointDriveProfile(1f);
                }
            }

            ApplyActiveTorsoBalance(balanceScale);
        }

        /// <summary>
        /// Programmatic setup helper used by Editor builders and spawners.
        /// </summary>
        public void Configure(NPCProfileData profile, Rigidbody torso, ArticulatedLimbEntry[] limbs)
        {
            profileData = profile;
            torsoBody = torso;
            articulatedLimbs = limbs ?? new ArticulatedLimbEntry[0];
        }

        /// <summary>
        /// Updates posture height and lean when leg trauma degrades mobility (Limping, Kneeling, Crawling).
        /// </summary>
        public void SetMobilityPosture(MobilityStatus status)
        {
            _mobilityStatus = status;
            if (status == MobilityStatus.Immobile)
            {
                EnterFullRagdoll();
                return;
            }

            ApplyJointDriveProfile(_staggerRemainingSeconds > 0f ? 0.2f : 1f);
        }

        /// <summary>
        /// Softens the ConfigurableJoint drive on a crippled limb so arms hang slack or legs buckle visibly.
        /// </summary>
        public void SetLimbCrippled(LimbType limb, bool isCrippled)
        {
            int idx = (int)limb;
            if (idx < 0 || idx >= _limbCrippled.Length)
            {
                return;
            }

            _limbCrippled[idx] = isCrippled;
            if (!_isFullRagdoll)
            {
                ApplyJointDriveProfile(_staggerRemainingSeconds > 0f ? 0.2f : 1f);
            }
        }

        /// <summary>
        /// Applies a localized directional physics impulse at the exact strike point and briefly softens muscles for stagger.
        /// </summary>
        public void ApplyDirectionalImpulse(LimbType struckLimb, Vector3 hitPoint, Vector3 impulseVector, float staggerDuration)
        {
            Rigidbody targetBody = GetLimbRigidbody(struckLimb) ?? torsoBody;
            if (targetBody == null)
            {
                return;
            }

            if (!_isFullRagdoll && staggerDuration > 0.01f)
            {
                _staggerRemainingSeconds = Mathf.Max(_staggerRemainingSeconds, staggerDuration);
                ApplyJointDriveProfile(0.18f);
            }

            // Clamp extreme impulse spikes so PhysX ragdolls stay grounded and cinematic at 60 FPS
            Vector3 clampedImpulse = Vector3.ClampMagnitude(impulseVector, 55f);
            targetBody.AddForceAtPosition(clampedImpulse, hitPoint, ForceMode.Impulse);

            if (torsoBody != null && targetBody != torsoBody)
            {
                torsoBody.AddForce(clampedImpulse * 0.35f, ForceMode.Impulse);
            }
        }

        /// <summary>
        /// Releases all upright springs and joint muscle drives so the character collapses into a full dead ragdoll.
        /// </summary>
        public void EnterFullRagdoll()
        {
            if (_isFullRagdoll)
            {
                return;
            }

            _isFullRagdoll = true;
            _staggerRemainingSeconds = 0f;

            for (int i = 0; i < articulatedLimbs.Length; i++)
            {
                ConfigurableJoint joint = articulatedLimbs[i].Joint;
                if (joint == null)
                {
                    continue;
                }

                JointDrive deadDrive = new JointDrive
                {
                    positionSpring = 0f,
                    positionDamper = 2.5f,
                    maximumForce = 100f
                };
                joint.slerpDrive = deadDrive;
            }

            if (torsoBody != null)
            {
                torsoBody.linearDamping = 0.25f;
                torsoBody.angularDamping = 0.4f;
            }
        }

        public Rigidbody GetLimbRigidbody(LimbType limb)
        {
            if (limb == LimbType.Torso)
            {
                return torsoBody;
            }

            for (int i = 0; i < articulatedLimbs.Length; i++)
            {
                if (articulatedLimbs[i].Limb == limb && articulatedLimbs[i].Body != null)
                {
                    return articulatedLimbs[i].Body;
                }
            }

            return torsoBody;
        }

        private void ApplyActiveTorsoBalance(float balanceScale)
        {
            Vector3 torsoPos = torsoBody.position;
            float targetHeight = GetTargetTorsoHeight();

            // Raycast straight down ignoring our own ragdoll colliders to find supporting floor height
            float groundY = torsoPos.y - targetHeight;
            RaycastHit[] hits = Physics.RaycastAll(torsoPos, Vector3.down, groundCheckDistance, groundMask, QueryTriggerInteraction.Ignore);
            float nearestDist = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider.transform.root == transform.root)
                {
                    continue;
                }

                if (hits[i].distance < nearestDist)
                {
                    nearestDist = hits[i].distance;
                    groundY = hits[i].point.y;
                }
            }

            if (nearestDist < float.MaxValue)
            {
                float currentHeight = torsoPos.y - groundY;
                float heightError = targetHeight - currentHeight;
                float verticalVel = torsoBody.linearVelocity.y;
                float springForce = (heightError * heightSpringStrength - verticalVel * heightDamper) * balanceScale;
                springForce = Mathf.Clamp(springForce, -350f, 900f);
                torsoBody.AddForce(Vector3.up * springForce, ForceMode.Force);
            }

            // Compute desired upright rotation with subtle injured tilt if limping/crawling
            Quaternion postureTilt = GetPostureTilt();
            Quaternion targetRotation = _desiredFacingRotation * postureTilt;

            Quaternion deltaRotation = targetRotation * Quaternion.Inverse(torsoBody.rotation);
            deltaRotation.ToAngleAxis(out float angleDeg, out Vector3 axis);
            if (angleDeg > 180f)
            {
                angleDeg -= 360f;
            }

            if (Mathf.Abs(angleDeg) > 0.05f && axis.sqrMagnitude > 0.0001f)
            {
                Vector3 torque = axis.normalized * (angleDeg * Mathf.Deg2Rad * uprightTorqueStrength * balanceScale);
                Vector3 damping = -torsoBody.angularVelocity * (uprightTorqueDamper * balanceScale);
                torsoBody.AddTorque(torque + damping, ForceMode.Force);
            }

            // Gentle horizontal velocity damping while standing still so active dummy stays planted unless struck
            Vector3 horizontalVel = new Vector3(torsoBody.linearVelocity.x, 0f, torsoBody.linearVelocity.z);
            torsoBody.AddForce(-horizontalVel * (24f * balanceScale), ForceMode.Force);
        }

        private float GetTargetTorsoHeight()
        {
            switch (_mobilityStatus)
            {
                case MobilityStatus.Limping: return limpingTorsoHeight;
                case MobilityStatus.Kneeling: return kneelingTorsoHeight;
                case MobilityStatus.Crawling: return crawlingTorsoHeight;
                default: return standingTorsoHeight;
            }
        }

        private Quaternion GetPostureTilt()
        {
            if (_mobilityStatus == MobilityStatus.Crawling)
            {
                return Quaternion.Euler(72f, 0f, 0f);
            }

            if (_mobilityStatus == MobilityStatus.Kneeling)
            {
                return Quaternion.Euler(20f, 0f, 0f);
            }

            if (_mobilityStatus == MobilityStatus.Limping)
            {
                float roll = _limbCrippled[(int)LimbType.LeftLeg] ? 14f : -14f;
                return Quaternion.Euler(8f, 0f, roll);
            }

            return Quaternion.identity;
        }

        private void ApplyJointDriveProfile(float globalScale)
        {
            for (int i = 0; i < articulatedLimbs.Length; i++)
            {
                ArticulatedLimbEntry entry = articulatedLimbs[i];
                if (entry.Joint == null)
                {
                    continue;
                }

                bool isCrippled = _limbCrippled[(int)entry.Limb];
                float baseMult = entry.BaseSpringMultiplier > 0.01f ? entry.BaseSpringMultiplier : 1f;

                float spring = isCrippled
                    ? crippledLimbSpring
                    : _activeSpringStrength * baseMult * globalScale;

                float damper = isCrippled
                    ? crippledLimbDamper
                    : _activeDamper * baseMult * Mathf.Max(0.35f, globalScale);

                JointDrive drive = new JointDrive
                {
                    positionSpring = spring,
                    positionDamper = damper,
                    maximumForce = 2000f
                };

                entry.Joint.rotationDriveMode = RotationDriveMode.Slerp;
                entry.Joint.slerpDrive = drive;
                entry.Joint.enableCollision = false;
            }
        }

        private void DisableSelfCollisions()
        {
            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                for (int j = i + 1; j < colliders.Length; j++)
                {
                    if (colliders[i] != null && colliders[j] != null)
                    {
                        Physics.IgnoreCollision(colliders[i], colliders[j], true);
                    }
                }
            }
        }
    }
}
