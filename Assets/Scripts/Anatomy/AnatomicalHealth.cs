using System;
using System.Collections.Generic;
using NLTB.Core;
using NLTB.Core.Data;
using NLTB.Core.Enums;
using NLTB.Core.Events;
using NLTB.Core.Interfaces;
using NLTB.Core.Telemetry;
using UnityEngine;

namespace NLTB.Anatomy
{
    /// <summary>
    /// Tracks localized anatomical integrity across all 6 limbs (Head, Torso, LeftArm, RightArm, LeftLeg, RightLeg),
    /// pain shock, bleeding wounds, disarming, mobility degradation, and telemetry snapshots.
    /// Zero single-HP-bar deaths: incapacitation arises from lethal Head/Torso trauma, extreme pain shock, or bleed-out.
    /// </summary>
    public sealed class AnatomicalHealth : MonoBehaviour, IAnatomicalEntity, INpcTelemetrySource
    {
        private const int LimbCount = 6;

        private struct LimbRuntimeState
        {
            public float CurrentHealth;
            public float MaxHealth;
            public LimbCondition Condition;
            public float BleedRate;
        }

        // Fast internal lookup for BloodDecalPool within NLTB.Anatomy to attach wound decals to struck limb bones.
        private static readonly Dictionary<int, AnatomicalHealth> ActiveInstances = new Dictionary<int, AnatomicalHealth>(32);

        [Header("Profile & Identity")]
        [SerializeField] private NPCProfileData profileData = null;
        [SerializeField] private string displayNameOverride = "";

        [Header("Wiring")]
        [SerializeField] private ActiveRagdollController ragdollController = null;
        [SerializeField] private LimbHitbox[] limbHitboxes = new LimbHitbox[0];
        [SerializeField] private GameObject heldRightHandItem = null;
        [SerializeField] private string heldItemId = "prop_baton";

        [Header("Bleeding & Shock")]
        [Min(0.15f)] [SerializeField] private float bleedTickIntervalSeconds = 1.15f;
        [Min(0f)] [SerializeField] private float bleedDamageToTorsoFactor = 0.25f;

        private readonly LimbRuntimeState[] _limbs = new LimbRuntimeState[LimbCount];
        private readonly LimbHitbox[] _hitboxByLimb = new LimbHitbox[LimbCount];

        private float _totalPain;
        private float _maxPain = 120f;
        private float _painStaggerThreshold = 30f;
        private float _painDecayPerSecond = 2.5f;
        private float _bleedResistance = 0.1f;
        private float _brutalTraumaThreshold = 32f;
        private float _injuredThresholdNorm = 0.70f;
        private float _crippledThresholdNorm = 0.30f;
        private float _bleedTickTimer;

        private bool _isIncapacitated;
        private bool _leftArmUsable = true;
        private bool _rightArmUsable = true;
        private bool _isDisarmed;
        private MobilityStatus _currentMobility = MobilityStatus.Normal;
        private string _lastStateReason = "Standing";

        public int EntityId => gameObject.GetInstanceID();
        public bool IsDestroyed => _isIncapacitated;
        public bool IsIncapacitated => _isIncapacitated;
        public MobilityStatus CurrentMobility => _currentMobility;
        public float TotalPain => _totalPain;
        public float MaxPain => _maxPain;
        public NPCProfileData ProfileData => profileData;
        public bool IsArmed => !_isDisarmed && heldRightHandItem != null && _rightArmUsable;

        public string DisplayName
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(displayNameOverride))
                {
                    return displayNameOverride;
                }

                return profileData != null ? profileData.DisplayName : gameObject.name;
            }
        }

        public float CurrentMoveSpeedMultiplier
        {
            get
            {
                float limpMult = profileData != null ? profileData.Locomotion.LimpSpeedMultiplier : 0.52f;
                float crawlMult = profileData != null ? profileData.Locomotion.CrawlSpeedMultiplier : 0.24f;

                switch (_currentMobility)
                {
                    case MobilityStatus.Limping: return limpMult;
                    case MobilityStatus.Kneeling: return crawlMult * 0.85f;
                    case MobilityStatus.Crawling: return crawlMult;
                    case MobilityStatus.Immobile: return 0f;
                    default: return 1f;
                }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticRegistry()
        {
            ActiveInstances.Clear();
        }

        internal static bool TryGetLimbTransform(int entityId, LimbType limb, out Transform limbTransform)
        {
            if (ActiveInstances.TryGetValue(entityId, out AnatomicalHealth health))
            {
                int index = (int)limb;
                if (index >= 0 && index < LimbCount && health._hitboxByLimb[index] != null)
                {
                    limbTransform = health._hitboxByLimb[index].HitboxTransform;
                    return true;
                }
            }

            limbTransform = null;
            return false;
        }

        private void Awake()
        {
            if (ragdollController == null)
            {
                ragdollController = GetComponent<ActiveRagdollController>();
            }

            if (limbHitboxes == null || limbHitboxes.Length == 0)
            {
                limbHitboxes = GetComponentsInChildren<LimbHitbox>(true);
            }

            for (int i = 0; i < limbHitboxes.Length; i++)
            {
                LimbHitbox hb = limbHitboxes[i];
                if (hb != null)
                {
                    _hitboxByLimb[(int)hb.Limb] = hb;
                }
            }

            InitializeAnatomyFromProfile();
        }

        private void OnEnable()
        {
            ActiveInstances[EntityId] = this;
            DebugTelemetryRegistry.RegisterNpc(this);
        }

        private void OnDisable()
        {
            ActiveInstances.Remove(EntityId);
            DebugTelemetryRegistry.UnregisterNpc(this);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            UpdateBleeding(dt);
            UpdatePainDecay(dt);
        }

        /// <summary>
        /// Programmatic configuration used by Editor builders and procedural spawners.
        /// </summary>
        public void Configure(
            NPCProfileData profile,
            string customName,
            ActiveRagdollController ragdoll,
            LimbHitbox[] hitboxes,
            GameObject rightHandItem)
        {
            profileData = profile;
            displayNameOverride = customName;
            ragdollController = ragdoll;
            limbHitboxes = hitboxes ?? new LimbHitbox[0];
            heldRightHandItem = rightHandItem;
        }

        public LimbCondition GetLimbCondition(LimbType limb) => _limbs[(int)limb].Condition;
        public float GetLimbHealth(LimbType limb) => _limbs[(int)limb].CurrentHealth;
        public float GetLimbMaxHealth(LimbType limb) => _limbs[(int)limb].MaxHealth;

        public bool CanUseArm(LimbType armLimb)
        {
            if (_isIncapacitated)
            {
                return false;
            }

            if (armLimb == LimbType.LeftArm)
            {
                return _leftArmUsable;
            }

            if (armLimb == LimbType.RightArm)
            {
                return _rightArmUsable;
            }

            return false;
        }

        /// <summary>
        /// Generic <see cref="IDamageable"/> entry point defaulting to the target limb inside <paramref name="damageInfo"/>.
        /// </summary>
        public DamageResult ApplyDamage(in DamageInfo damageInfo)
        {
            LimbHitbox hitbox = _hitboxByLimb[(int)damageInfo.TargetLimb];
            return ReceiveLimbDamage(hitbox, in damageInfo);
        }

        /// <summary>
        /// Resolves localized anatomical trauma on a specific <see cref="LimbHitbox"/>,
        /// triggers active ragdoll impulses, evaluates crippling/disarming/incapacitation, and publishes events.
        /// </summary>
        public DamageResult ReceiveLimbDamage(LimbHitbox hitbox, in DamageInfo damageInfo)
        {
            LimbType limb = hitbox != null ? hitbox.Limb : damageInfo.TargetLimb;
            int limbIndex = (int)limb;
            float hitboxMult = hitbox != null ? hitbox.DamageMultiplier : 1f;

            // Even after incapacitation, allow physics ragdoll impulses and blood decals!
            if (_isIncapacitated)
            {
                float postMortemImpulse = damageInfo.PhysicsImpulseForce * 0.85f;
                Vector3 impulseVec = damageInfo.HitDirection * postMortemImpulse;
                if (ragdollController != null)
                {
                    ragdollController.ApplyDirectionalImpulse(limb, damageInfo.HitPoint, impulseVec, 0.25f);
                }

                GameEventBus.Publish(new LimbDamagedEvent(
                    EntityId,
                    limb,
                    in damageInfo,
                    0f,
                    _limbs[limbIndex].CurrentHealth,
                    _limbs[limbIndex].MaxHealth,
                    _limbs[limbIndex].Condition,
                    _limbs[limbIndex].Condition,
                    _totalPain,
                    damageInfo.RawDamage >= _brutalTraumaThreshold));

                return new DamageResult(
                    true,
                    EntityId,
                    limb,
                    0f,
                    _limbs[limbIndex].CurrentHealth,
                    _limbs[limbIndex].MaxHealth,
                    _limbs[limbIndex].Condition,
                    false,
                    false,
                    false,
                    damageInfo.RawDamage >= _brutalTraumaThreshold);
            }

            ref LimbRuntimeState state = ref _limbs[limbIndex];
            LimbCondition previousCondition = state.Condition;

            float appliedDamage = Mathf.Max(0f, damageInfo.RawDamage * hitboxMult * damageInfo.LimbTraumaMultiplier);
            state.CurrentHealth = Mathf.Max(0f, state.CurrentHealth - appliedDamage);
            state.Condition = EvaluateLimbCondition(state.CurrentHealth, state.MaxHealth);

            if (damageInfo.BleedSeverity > 0f)
            {
                float bleedAddition = damageInfo.BleedSeverity * (1f - _bleedResistance) * 0.15f;
                state.BleedRate = Mathf.Min(18f, state.BleedRate + bleedAddition);
            }

            bool crossedIntoCrippledOrWorse =
                previousCondition < LimbCondition.Crippled && state.Condition >= LimbCondition.Crippled;
            bool crossedIntoDestroyed =
                previousCondition < LimbCondition.Destroyed && state.Condition == LimbCondition.Destroyed;

            float painMultiplier = limb == LimbType.Head ? 1.5f : 1.0f;
            if (crossedIntoCrippledOrWorse)
            {
                painMultiplier *= 1.45f;
            }

            float painDelta = damageInfo.PainImpulse * painMultiplier;
            _totalPain = Mathf.Min(_maxPain * 1.25f, _totalPain + painDelta);

            bool isBrutalTrauma =
                appliedDamage >= _brutalTraumaThreshold ||
                crossedIntoDestroyed ||
                (crossedIntoCrippledOrWorse && damageInfo.AttackType == AttackType.Heavy);

            if (hitbox != null)
            {
                hitbox.UpdateTraumaVisual(state.Condition);
            }

            bool causedDisarm = false;
            if (crossedIntoCrippledOrWorse || crossedIntoDestroyed)
            {
                causedDisarm = HandleLimbCrippledConsequence(limb, state.Condition, damageInfo.HitPoint, damageInfo.HitDirection);
            }

            // Apply directional physics impulse (amplified for Head/Torso heavy impacts)
            ApplyPhysicsReaction(limb, in damageInfo, crossedIntoCrippledOrWorse, isBrutalTrauma);

            GameEventBus.Publish(new LimbDamagedEvent(
                EntityId,
                limb,
                in damageInfo,
                appliedDamage,
                state.CurrentHealth,
                state.MaxHealth,
                previousCondition,
                state.Condition,
                _totalPain,
                isBrutalTrauma));

            bool causedIncapacitation = CheckAndApplyIncapacitation(limb, damageInfo.DamageType, damageInfo.SourceEntityId, damageInfo.HitPoint);

            return new DamageResult(
                true,
                EntityId,
                limb,
                appliedDamage,
                state.CurrentHealth,
                state.MaxHealth,
                state.Condition,
                crossedIntoCrippledOrWorse,
                causedDisarm,
                causedIncapacitation,
                isBrutalTrauma);
        }

        public NpcTelemetrySnapshot CaptureTelemetrySnapshot()
        {
            NpcAIState derivedSandboxState = _isIncapacitated
                ? NpcAIState.Incapacitated
                : (_currentMobility == MobilityStatus.Crawling || _currentMobility == MobilityStatus.Kneeling
                    ? NpcAIState.WoundedCrawl
                    : NpcAIState.IdleRoutine);

            float maxMorale = profileData != null ? profileData.Psychology.MaxMorale : 100f;
            float baseMorale = profileData != null ? profileData.Psychology.BaseMorale : 75f;
            float estimatedMorale = Mathf.Clamp(baseMorale - _totalPain * 0.6f, 0f, maxMorale);

            Vector3 worldPos = ragdollController != null && ragdollController.TorsoBody != null
                ? ragdollController.TorsoBody.position
                : transform.position;

            return new NpcTelemetrySnapshot(
                EntityId,
                DisplayName,
                profileData != null ? profileData.Archetype : NpcArchetype.CorruptTarget,
                profileData != null && profileData.IsPrimaryTarget,
                worldPos,
                derivedSandboxState,
                _lastStateReason,
                estimatedMorale,
                maxMorale,
                _totalPain,
                _maxPain,
                _totalPain > 0.1f ? 1f : 0f,
                _currentMobility,
                IsArmed,
                CreateLimbTelemetry(LimbType.Head),
                CreateLimbTelemetry(LimbType.Torso),
                CreateLimbTelemetry(LimbType.LeftArm),
                CreateLimbTelemetry(LimbType.RightArm),
                CreateLimbTelemetry(LimbType.LeftLeg),
                CreateLimbTelemetry(LimbType.RightLeg));
        }

        private void InitializeAnatomyFromProfile()
        {
            if (profileData != null)
            {
                _maxPain = profileData.PainThresholdToIncapacitate;
                _painStaggerThreshold = profileData.PainThresholdToStagger;
                _painDecayPerSecond = profileData.PainDecayPerSecond;
                _bleedResistance = profileData.BleedResistance;
                _brutalTraumaThreshold = profileData.BrutalTraumaDamageThreshold;
                _injuredThresholdNorm = profileData.LimbHealth.InjuredThresholdNormalized;
                _crippledThresholdNorm = profileData.LimbHealth.CrippledThresholdNormalized;
            }

            for (int i = 0; i < LimbCount; i++)
            {
                LimbType limb = (LimbType)i;
                float maxHp = profileData != null ? profileData.LimbHealth.GetMaxHealth(limb) : GetFallbackLimbHealth(limb);
                _limbs[i] = new LimbRuntimeState
                {
                    CurrentHealth = maxHp,
                    MaxHealth = maxHp,
                    Condition = LimbCondition.Healthy,
                    BleedRate = 0f
                };
            }
        }

        private static float GetFallbackLimbHealth(LimbType limb)
        {
            switch (limb)
            {
                case LimbType.Head: return 45f;
                case LimbType.Torso: return 100f;
                case LimbType.LeftArm:
                case LimbType.RightArm: return 55f;
                case LimbType.LeftLeg:
                case LimbType.RightLeg: return 65f;
                default: return 65f;
            }
        }

        private LimbCondition EvaluateLimbCondition(float currentHp, float maxHp)
        {
            if (currentHp <= 0.01f)
            {
                return LimbCondition.Destroyed;
            }

            float norm = maxHp > 0.001f ? currentHp / maxHp : 0f;
            if (norm <= _crippledThresholdNorm)
            {
                return LimbCondition.Crippled;
            }

            if (norm <= _injuredThresholdNorm)
            {
                return LimbCondition.Injured;
            }

            return LimbCondition.Healthy;
        }

        private bool HandleLimbCrippledConsequence(LimbType limb, LimbCondition newCondition, Vector3 hitPoint, Vector3 hitDir)
        {
            bool causedDisarm = false;

            if (limb == LimbType.LeftArm)
            {
                _leftArmUsable = false;
                _lastStateReason = "Left Arm Crippled";
                if (ragdollController != null)
                {
                    ragdollController.SetLimbCrippled(LimbType.LeftArm, true);
                }
            }
            else if (limb == LimbType.RightArm)
            {
                _rightArmUsable = false;
                _lastStateReason = "Right Arm Crippled";
                if (ragdollController != null)
                {
                    ragdollController.SetLimbCrippled(LimbType.RightArm, true);
                }

                if (!_isDisarmed && heldRightHandItem != null)
                {
                    DisarmHeldItem(limb, hitDir);
                    causedDisarm = true;
                    _lastStateReason = "Disarmed (Right Arm Trauma)";
                }
            }
            else if (limb == LimbType.LeftLeg || limb == LimbType.RightLeg)
            {
                if (ragdollController != null)
                {
                    ragdollController.SetLimbCrippled(limb, true);
                }

                RecalculateMobility();
            }

            GameEventBus.Publish(new LimbCrippledEvent(
                EntityId,
                limb,
                newCondition,
                _currentMobility,
                hitPoint,
                causedDisarm));

            return causedDisarm;
        }

        private void RecalculateMobility()
        {
            LimbCondition leftLeg = _limbs[(int)LimbType.LeftLeg].Condition;
            LimbCondition rightLeg = _limbs[(int)LimbType.RightLeg].Condition;

            MobilityStatus nextMobility;
            if (_isIncapacitated)
            {
                nextMobility = MobilityStatus.Immobile;
            }
            else if (leftLeg >= LimbCondition.Crippled && rightLeg >= LimbCondition.Crippled)
            {
                nextMobility = MobilityStatus.Crawling;
                _lastStateReason = "Both Legs Crippled -> Crawling";
            }
            else if (leftLeg == LimbCondition.Destroyed || rightLeg == LimbCondition.Destroyed)
            {
                nextMobility = MobilityStatus.Kneeling;
                _lastStateReason = "Leg Destroyed -> Kneeling";
            }
            else if (leftLeg == LimbCondition.Crippled || rightLeg == LimbCondition.Crippled)
            {
                nextMobility = MobilityStatus.Limping;
                _lastStateReason = "Leg Crippled -> Limping";
            }
            else
            {
                nextMobility = MobilityStatus.Normal;
            }

            if (nextMobility != _currentMobility)
            {
                _currentMobility = nextMobility;
                if (ragdollController != null)
                {
                    ragdollController.SetMobilityPosture(_currentMobility);
                }
            }
        }

        private void DisarmHeldItem(LimbType injuredArm, Vector3 knockDirection)
        {
            _isDisarmed = true;
            if (heldRightHandItem == null)
            {
                return;
            }

            Vector3 dropPos = heldRightHandItem.transform.position;
            heldRightHandItem.transform.SetParent(null, true);

            Collider col = heldRightHandItem.GetComponent<Collider>();
            if (col == null)
            {
                col = heldRightHandItem.AddComponent<BoxCollider>();
            }
            col.enabled = true;

            Rigidbody rb = heldRightHandItem.GetComponent<Rigidbody>();
            if (rb == null)
            {
                rb = heldRightHandItem.AddComponent<Rigidbody>();
            }

            rb.mass = 1.2f;
            rb.isKinematic = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            Vector3 toss = (knockDirection + Vector3.up * 0.65f + UnityEngine.Random.insideUnitSphere * 0.35f).normalized * 3.8f;
            rb.AddForce(toss, ForceMode.Impulse);
            rb.AddTorque(UnityEngine.Random.insideUnitSphere * 6f, ForceMode.Impulse);

            GameEventBus.Publish(new EntityDisarmedEvent(EntityId, injuredArm, heldItemId, dropPos));
        }

        private void ApplyPhysicsReaction(LimbType limb, in DamageInfo damageInfo, bool causedCripple, bool isBrutalTrauma)
        {
            float limbForceScale = 1.0f;
            float staggerSeconds = 0.22f;

            if (limb == LimbType.Head)
            {
                limbForceScale = 1.55f;
                staggerSeconds = 0.45f;
            }
            else if (limb == LimbType.Torso)
            {
                limbForceScale = 1.25f;
                staggerSeconds = 0.36f;
            }

            if (causedCripple || isBrutalTrauma || damageInfo.AttackType == AttackType.Heavy)
            {
                limbForceScale *= 1.35f;
                staggerSeconds = Mathf.Max(staggerSeconds, 0.50f);
            }

            if (_totalPain >= _painStaggerThreshold)
            {
                staggerSeconds += 0.15f;
            }

            Vector3 impulseVector = damageInfo.HitDirection * (damageInfo.PhysicsImpulseForce * limbForceScale);

            if (ragdollController != null)
            {
                ragdollController.ApplyDirectionalImpulse(limb, damageInfo.HitPoint, impulseVector, staggerSeconds);
            }

            GameEventBus.Publish(new RagdollImpulseEvent(
                EntityId,
                limb,
                damageInfo.HitPoint,
                impulseVector,
                staggerSeconds));
        }

        private bool CheckAndApplyIncapacitation(LimbType struckLimb, DamageType damageType, int attackerId, Vector3 hitPoint)
        {
            if (_isIncapacitated)
            {
                return false;
            }

            bool lethalHead = _limbs[(int)LimbType.Head].Condition == LimbCondition.Destroyed;
            bool lethalTorso = _limbs[(int)LimbType.Torso].Condition == LimbCondition.Destroyed;
            bool painShock = _totalPain >= _maxPain;

            if (!lethalHead && !lethalTorso && !painShock)
            {
                return false;
            }

            _isIncapacitated = true;
            _currentMobility = MobilityStatus.Immobile;

            if (lethalHead)
            {
                _lastStateReason = "Incapacitated (Lethal Head Trauma)";
            }
            else if (lethalTorso)
            {
                _lastStateReason = damageType == DamageType.Bleed
                    ? "Incapacitated (Exsanguination)"
                    : "Incapacitated (Lethal Torso Trauma)";
            }
            else
            {
                _lastStateReason = "Incapacitated (Pain Shock)";
            }

            if (!_isDisarmed && heldRightHandItem != null)
            {
                DisarmHeldItem(LimbType.RightArm, Vector3.up);
            }

            if (ragdollController != null)
            {
                ragdollController.EnterFullRagdoll();
            }

            GameEventBus.Publish(new EntityIncapacitatedEvent(
                EntityId,
                profileData != null && profileData.IsPrimaryTarget,
                struckLimb,
                damageType,
                attackerId,
                hitPoint));

            return true;
        }

        private void UpdateBleeding(float dt)
        {
            float totalBleed = 0f;
            LimbType worstBleedingLimb = LimbType.Torso;
            float worstRate = 0f;

            for (int i = 0; i < LimbCount; i++)
            {
                float rate = _limbs[i].BleedRate;
                if (rate > 0.05f)
                {
                    totalBleed += rate;
                    if (rate > worstRate)
                    {
                        worstRate = rate;
                        worstBleedingLimb = (LimbType)i;
                    }

                    // Gradual clotting on light wounds unless destroyed
                    if (_limbs[i].Condition < LimbCondition.Destroyed)
                    {
                        _limbs[i].BleedRate = Mathf.Max(0f, rate - 0.12f * dt);
                    }
                }
            }

            if (totalBleed <= 0.1f)
            {
                return;
            }

            if (!_isIncapacitated)
            {
                float torsoBleedDamage = totalBleed * bleedDamageToTorsoFactor * dt;
                ref LimbRuntimeState torso = ref _limbs[(int)LimbType.Torso];
                torso.CurrentHealth = Mathf.Max(0f, torso.CurrentHealth - torsoBleedDamage);
                torso.Condition = EvaluateLimbCondition(torso.CurrentHealth, torso.MaxHealth);

                if (torso.Condition == LimbCondition.Destroyed)
                {
                    Vector3 pos = ragdollController != null && ragdollController.TorsoBody != null
                        ? ragdollController.TorsoBody.position
                        : transform.position;
                    CheckAndApplyIncapacitation(LimbType.Torso, DamageType.Bleed, 0, pos);
                }
            }

            _bleedTickTimer += dt * (1f + Mathf.Min(1.5f, totalBleed * 0.12f));
            if (_bleedTickTimer >= bleedTickIntervalSeconds)
            {
                _bleedTickTimer = 0f;
                Transform bleedSource = _hitboxByLimb[(int)worstBleedingLimb] != null
                    ? _hitboxByLimb[(int)worstBleedingLimb].HitboxTransform
                    : transform;

                GameEventBus.Publish(new BleedTickEvent(
                    EntityId,
                    worstBleedingLimb,
                    bleedSource.position,
                    Mathf.Clamp01(totalBleed / 10f)));
            }
        }

        private void UpdatePainDecay(float dt)
        {
            if (_isIncapacitated || _totalPain <= 0f)
            {
                return;
            }

            _totalPain = Mathf.Max(0f, _totalPain - _painDecayPerSecond * dt);
        }

        private LimbTelemetryEntry CreateLimbTelemetry(LimbType limb)
        {
            LimbRuntimeState state = _limbs[(int)limb];
            return new LimbTelemetryEntry(limb, state.CurrentHealth, state.MaxHealth, state.Condition);
        }
    }
}
