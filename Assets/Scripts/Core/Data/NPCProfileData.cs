using System;
using NLTB.Core.Enums;
using UnityEngine;

namespace NLTB.Core.Data
{
    /// <summary>
    /// Per-limb anatomical health pools replacing traditional single-HP-bar enemy deaths.
    /// </summary>
    [Serializable]
    public struct LimbHealthProfile
    {
        [Min(1f)] public float HeadMaxHealth;
        [Min(1f)] public float TorsoMaxHealth;
        [Min(1f)] public float LeftArmMaxHealth;
        [Min(1f)] public float RightArmMaxHealth;
        [Min(1f)] public float LeftLegMaxHealth;
        [Min(1f)] public float RightLegMaxHealth;

        [Range(0.1f, 0.9f)]
        [Tooltip("Normalized limb HP threshold below which the limb transitions from Healthy to Injured.")]
        public float InjuredThresholdNormalized;

        [Range(0.05f, 0.7f)]
        [Tooltip("Normalized limb HP threshold below which the limb becomes Crippled (limping/disarming).")]
        public float CrippledThresholdNormalized;

        public float GetMaxHealth(LimbType limb)
        {
            switch (limb)
            {
                case LimbType.Head: return HeadMaxHealth;
                case LimbType.Torso: return TorsoMaxHealth;
                case LimbType.LeftArm: return LeftArmMaxHealth;
                case LimbType.RightArm: return RightArmMaxHealth;
                case LimbType.LeftLeg: return LeftLegMaxHealth;
                case LimbType.RightLeg: return RightLegMaxHealth;
                default: return TorsoMaxHealth;
            }
        }

        public void Validate()
        {
            HeadMaxHealth = Mathf.Max(1f, HeadMaxHealth);
            TorsoMaxHealth = Mathf.Max(1f, TorsoMaxHealth);
            LeftArmMaxHealth = Mathf.Max(1f, LeftArmMaxHealth);
            RightArmMaxHealth = Mathf.Max(1f, RightArmMaxHealth);
            LeftLegMaxHealth = Mathf.Max(1f, LeftLegMaxHealth);
            RightLegMaxHealth = Mathf.Max(1f, RightLegMaxHealth);
            InjuredThresholdNormalized = Mathf.Clamp(InjuredThresholdNormalized, 0.2f, 0.95f);
            CrippledThresholdNormalized = Mathf.Clamp(CrippledThresholdNormalized, 0.05f, InjuredThresholdNormalized - 0.05f);
        }
    }

    /// <summary>
    /// Utility AI personality weights and contagious morale parameters driving slasher-movie behavior.
    /// </summary>
    [Serializable]
    public struct NpcPsychologyProfile
    {
        [Min(10f)] public float BaseMorale;
        [Min(10f)] public float MaxMorale;

        [Range(0f, 1f)]
        [Tooltip("Higher courage resists morale drops and biases utility toward FightBack / AlertSearch.")]
        public float Courage;

        [Range(0f, 1f)]
        [Tooltip("Higher aggression biases armed NPCs to confront the player rather than barricade or flee.")]
        public float Aggression;

        [Range(0f, 1f)]
        [Tooltip("Higher self-preservation favors BarricadeRoom, CallPolice, and PanicFlee.")]
        public float SelfPreservation;

        [Header("Contagious Morale Drops")]
        [Min(0f)] public float WitnessBrutalTraumaMoraleDrop;
        [Min(0f)] public float WitnessAllyDownedMoraleDrop;
        [Min(0f)] public float SelfLimbCrippledMoraleDrop;
        [Min(0f)] public float PainMoraleDrainPerPoint;
        [Min(0f)] public float MoraleRecoveryPerSecond;

        [Header("State Thresholds & Utility Weights")]
        [Range(0f, 1f)] public float PanicMoraleThresholdNormalized;
        [Range(0f, 1f)] public float HideOrBegMoraleThresholdNormalized;
        [Range(0f, 1f)] public float FightBackMinMoraleNormalized;
        [Range(0f, 2f)] public float BarricadePreferenceWeight;
        [Range(0f, 2f)] public float CallPolicePreferenceWeight;
        [Min(1f)] public float PoliceCallDurationSeconds;
        [Min(0.5f)] public float BarricadeBuildDurationSeconds;

        public void Validate()
        {
            MaxMorale = Mathf.Max(10f, MaxMorale);
            BaseMorale = Mathf.Clamp(BaseMorale, 1f, MaxMorale);
            Courage = Mathf.Clamp01(Courage);
            Aggression = Mathf.Clamp01(Aggression);
            SelfPreservation = Mathf.Clamp01(SelfPreservation);
            WitnessBrutalTraumaMoraleDrop = Mathf.Max(0f, WitnessBrutalTraumaMoraleDrop);
            WitnessAllyDownedMoraleDrop = Mathf.Max(0f, WitnessAllyDownedMoraleDrop);
            SelfLimbCrippledMoraleDrop = Mathf.Max(0f, SelfLimbCrippledMoraleDrop);
            PainMoraleDrainPerPoint = Mathf.Max(0f, PainMoraleDrainPerPoint);
            MoraleRecoveryPerSecond = Mathf.Max(0f, MoraleRecoveryPerSecond);
            PanicMoraleThresholdNormalized = Mathf.Clamp01(PanicMoraleThresholdNormalized);
            HideOrBegMoraleThresholdNormalized = Mathf.Clamp(HideOrBegMoraleThresholdNormalized, 0f, PanicMoraleThresholdNormalized);
            FightBackMinMoraleNormalized = Mathf.Clamp01(FightBackMinMoraleNormalized);
            BarricadePreferenceWeight = Mathf.Clamp(BarricadePreferenceWeight, 0f, 2f);
            CallPolicePreferenceWeight = Mathf.Clamp(CallPolicePreferenceWeight, 0f, 2f);
            PoliceCallDurationSeconds = Mathf.Max(1f, PoliceCallDurationSeconds);
            BarricadeBuildDurationSeconds = Mathf.Max(0.5f, BarricadeBuildDurationSeconds);
        }
    }

    /// <summary>
    /// Vision cone, hearing sensitivity (including air vent noise), and contagion witness ranges.
    /// </summary>
    [Serializable]
    public struct NpcPerceptionProfile
    {
        [Min(1f)] public float VisionRange;
        [Range(10f, 90f)] public float VisionHalfAngleDegrees;
        [Min(0.5f)] public float PeripheralVisionRange;
        [Range(0.1f, 1f)] public float DarknessVisionMultiplier;

        [Min(0.1f)] public float HearingSensitivity;
        [Min(0.1f)] public float VentNoiseSensitivityMultiplier;
        [Min(1f)] public float ContagionWitnessRadius;

        [Min(0.1f)] public float AlertRiseRatePerSecond;
        [Min(0.05f)] public float AlertDecayRatePerSecond;
        [Min(1f)] public float InvestigationDurationSeconds;

        public void Validate()
        {
            VisionRange = Mathf.Max(1f, VisionRange);
            VisionHalfAngleDegrees = Mathf.Clamp(VisionHalfAngleDegrees, 10f, 90f);
            PeripheralVisionRange = Mathf.Clamp(PeripheralVisionRange, 0.5f, VisionRange);
            DarknessVisionMultiplier = Mathf.Clamp(DarknessVisionMultiplier, 0.1f, 1f);
            HearingSensitivity = Mathf.Max(0.1f, HearingSensitivity);
            VentNoiseSensitivityMultiplier = Mathf.Max(0.1f, VentNoiseSensitivityMultiplier);
            ContagionWitnessRadius = Mathf.Max(1f, ContagionWitnessRadius);
            AlertRiseRatePerSecond = Mathf.Max(0.1f, AlertRiseRatePerSecond);
            AlertDecayRatePerSecond = Mathf.Max(0.05f, AlertDecayRatePerSecond);
            InvestigationDurationSeconds = Mathf.Max(1f, InvestigationDurationSeconds);
        }
    }

    /// <summary>
    /// Movement speeds modulated dynamically by localized leg trauma (limping, kneeling, crawling).
    /// </summary>
    [Serializable]
    public struct NpcLocomotionProfile
    {
        [Min(0.5f)] public float WalkSpeed;
        [Min(0.5f)] public float AlertSearchSpeed;
        [Min(1f)] public float SprintFleeSpeed;
        [Range(0.2f, 0.9f)] public float LimpSpeedMultiplier;
        [Range(0.1f, 0.5f)] public float CrawlSpeedMultiplier;
        [Min(60f)] public float TurnSpeedDegreesPerSecond;

        public void Validate()
        {
            WalkSpeed = Mathf.Max(0.5f, WalkSpeed);
            AlertSearchSpeed = Mathf.Max(0.5f, AlertSearchSpeed);
            SprintFleeSpeed = Mathf.Max(WalkSpeed, SprintFleeSpeed);
            LimpSpeedMultiplier = Mathf.Clamp(LimpSpeedMultiplier, 0.2f, 0.9f);
            CrawlSpeedMultiplier = Mathf.Clamp(CrawlSpeedMultiplier, 0.1f, 0.5f);
            TurnSpeedDegreesPerSecond = Mathf.Max(60f, TurnSpeedDegreesPerSecond);
        }
    }

    /// <summary>
    /// ScriptableObject defining an NPC archetype's localized anatomical health, active ragdoll tuning,
    /// Utility AI psychology weights, contagious fear response, and offline TTS voice profile.
    /// </summary>
    [CreateAssetMenu(fileName = "NPCProfile_New", menuName = "NLTB/Data/NPC Profile Data", order = 2)]
    public class NPCProfileData : ScriptableObject
    {
        [Header("Identity & Role")]
        [SerializeField] private string profileId = "npc_corrupt_target";
        [SerializeField] private string displayName = "Corrupt Target";
        [SerializeField] private NpcArchetype archetype = NpcArchetype.CorruptTarget;
        [SerializeField] private bool isPrimaryTarget = true;
        [SerializeField] private string voiceProfileId = "voice_male_panicked_01";
        [SerializeField] private bool canFightBack = true;
        [SerializeField] private WeaponData startingWeapon = null;

        [Header("Anatomical Health & Active Ragdoll")]
        [SerializeField] private LimbHealthProfile limbHealth = new LimbHealthProfile
        {
            HeadMaxHealth = 45f,
            TorsoMaxHealth = 100f,
            LeftArmMaxHealth = 55f,
            RightArmMaxHealth = 55f,
            LeftLegMaxHealth = 65f,
            RightLegMaxHealth = 65f,
            InjuredThresholdNormalized = 0.70f,
            CrippledThresholdNormalized = 0.30f
        };

        [Min(10f)] [SerializeField] private float painThresholdToStagger = 30f;
        [Min(20f)] [SerializeField] private float painThresholdToIncapacitate = 120f;
        [Min(0f)] [SerializeField] private float painDecayPerSecond = 2.5f;
        [Range(0f, 0.9f)] [SerializeField] private float bleedResistance = 0.1f;
        [Min(5f)] [SerializeField] private float brutalTraumaDamageThreshold = 32f;
        [Min(30f)] [SerializeField] private float ragdollMassKg = 75f;
        [Min(10f)] [SerializeField] private float activeRagdollSpringStrength = 650f;
        [Min(1f)] [SerializeField] private float activeRagdollDamper = 45f;

        [Header("Emergent Slasher Psychology & Utility AI")]
        [SerializeField] private NpcPsychologyProfile psychology = new NpcPsychologyProfile
        {
            BaseMorale = 75f,
            MaxMorale = 100f,
            Courage = 0.45f,
            Aggression = 0.35f,
            SelfPreservation = 0.70f,
            WitnessBrutalTraumaMoraleDrop = 35f,
            WitnessAllyDownedMoraleDrop = 45f,
            SelfLimbCrippledMoraleDrop = 40f,
            PainMoraleDrainPerPoint = 0.45f,
            MoraleRecoveryPerSecond = 1.5f,
            PanicMoraleThresholdNormalized = 0.35f,
            HideOrBegMoraleThresholdNormalized = 0.15f,
            FightBackMinMoraleNormalized = 0.50f,
            BarricadePreferenceWeight = 1.15f,
            CallPolicePreferenceWeight = 1.25f,
            PoliceCallDurationSeconds = 9.0f,
            BarricadeBuildDurationSeconds = 3.5f
        };

        [Header("Perception (Vision, Hearing & Vents)")]
        [SerializeField] private NpcPerceptionProfile perception = new NpcPerceptionProfile
        {
            VisionRange = 16f,
            VisionHalfAngleDegrees = 55f,
            PeripheralVisionRange = 3.5f,
            DarknessVisionMultiplier = 0.45f,
            HearingSensitivity = 1.0f,
            VentNoiseSensitivityMultiplier = 1.35f,
            ContagionWitnessRadius = 14f,
            AlertRiseRatePerSecond = 0.85f,
            AlertDecayRatePerSecond = 0.12f,
            InvestigationDurationSeconds = 6.5f
        };

        [Header("Locomotion")]
        [SerializeField] private NpcLocomotionProfile locomotion = new NpcLocomotionProfile
        {
            WalkSpeed = 1.85f,
            AlertSearchSpeed = 2.65f,
            SprintFleeSpeed = 4.9f,
            LimpSpeedMultiplier = 0.52f,
            CrawlSpeedMultiplier = 0.24f,
            TurnSpeedDegreesPerSecond = 360f
        };

        public string ProfileId => profileId;
        public string DisplayName => displayName;
        public NpcArchetype Archetype => archetype;
        public bool IsPrimaryTarget => isPrimaryTarget;
        public string VoiceProfileId => voiceProfileId;
        public bool CanFightBack => canFightBack;
        public WeaponData StartingWeapon => startingWeapon;

        public LimbHealthProfile LimbHealth => limbHealth;
        public float PainThresholdToStagger => painThresholdToStagger;
        public float PainThresholdToIncapacitate => painThresholdToIncapacitate;
        public float PainDecayPerSecond => painDecayPerSecond;
        public float BleedResistance => bleedResistance;
        public float BrutalTraumaDamageThreshold => brutalTraumaDamageThreshold;
        public float RagdollMassKg => ragdollMassKg;
        public float ActiveRagdollSpringStrength => activeRagdollSpringStrength;
        public float ActiveRagdollDamper => activeRagdollDamper;

        public NpcPsychologyProfile Psychology => psychology;
        public NpcPerceptionProfile Perception => perception;
        public NpcLocomotionProfile Locomotion => locomotion;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(profileId))
            {
                profileId = name.ToLowerInvariant().Replace(" ", "_");
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                displayName = name;
            }

            limbHealth.Validate();
            psychology.Validate();
            perception.Validate();
            locomotion.Validate();

            painThresholdToStagger = Mathf.Max(10f, painThresholdToStagger);
            painThresholdToIncapacitate = Mathf.Max(painThresholdToStagger + 10f, painThresholdToIncapacitate);
            painDecayPerSecond = Mathf.Max(0f, painDecayPerSecond);
            bleedResistance = Mathf.Clamp(bleedResistance, 0f, 0.9f);
            brutalTraumaDamageThreshold = Mathf.Max(5f, brutalTraumaDamageThreshold);
            ragdollMassKg = Mathf.Max(30f, ragdollMassKg);
            activeRagdollSpringStrength = Mathf.Max(10f, activeRagdollSpringStrength);
            activeRagdollDamper = Mathf.Max(1f, activeRagdollDamper);
        }
    }
}
