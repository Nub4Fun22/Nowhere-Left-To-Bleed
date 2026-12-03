using System;
using NLTB.Core.Enums;
using NLTB.Core.Interfaces;
using UnityEngine;

namespace NLTB.Core.Data
{
    /// <summary>
    /// Tunable combat metrics for a single weapon swing or shot mode (Light vs. Heavy).
    /// </summary>
    [Serializable]
    public struct WeaponAttackProfile
    {
        [Min(0f)]
        [Tooltip("Base anatomical damage applied to the struck limb before hitbox multipliers.")]
        public float BaseDamage;

        [Min(0.1f)]
        [Tooltip("Multiplier on limb trauma (high values fracture bones, disarm arms, or cripple legs faster).")]
        public float LimbTraumaMultiplier;

        [Min(0f)]
        [Tooltip("Bleed severity added to the struck limb (drives bleed-out rate and persistent blood trails).")]
        public float BleedSeverity;

        [Min(0f)]
        [Tooltip("Immediate pain spike injected into the target's anatomy/psychology systems.")]
        public float PainImpulse;

        [Min(0f)]
        [Tooltip("Directional physics impulse force applied to the active ragdoll body part.")]
        public float PhysicsImpulseForce;

        [Min(0.25f)]
        [Tooltip("Effective hit reach in meters (melee reach or firearm raycast range).")]
        public float Range;

        [Min(0.01f)]
        [Tooltip("SphereCast radius for melee sweeps or projectile forgiveness.")]
        public float HitRadius;

        [Min(0f)]
        [Tooltip("Windup time in seconds before the active hit frames begin.")]
        public float WindupSeconds;

        [Min(0.02f)]
        [Tooltip("Active hit detection window in seconds.")]
        public float ActiveWindowSeconds;

        [Min(0.05f)]
        [Tooltip("Recovery cooldown before the next attack can begin (input-buffered).")]
        public float RecoverySeconds;

        [Min(0f)]
        [Tooltip("Player stamina consumed when committing to this attack.")]
        public float StaminaCost;

        [Range(0f, 0.25f)]
        [Tooltip("Frame-accurate hitstop freeze duration on flesh/bone impact.")]
        public float HitstopSeconds;

        [Min(0f)]
        [Tooltip("Directional camera shake amplitude on impact or discharge.")]
        public float CameraShakeIntensity;

        [Min(0f)]
        [Tooltip("Duration of directional camera shake in seconds.")]
        public float CameraShakeDuration;

        [Min(0f)]
        [Tooltip("Audible noise radius emitted into AI Hearing Perception when performing this attack.")]
        public float NoiseRadius;

        public float TotalCycleSeconds => WindupSeconds + ActiveWindowSeconds + RecoverySeconds;

        public void Validate()
        {
            BaseDamage = Mathf.Max(0f, BaseDamage);
            LimbTraumaMultiplier = Mathf.Max(0.1f, LimbTraumaMultiplier);
            BleedSeverity = Mathf.Max(0f, BleedSeverity);
            PainImpulse = Mathf.Max(0f, PainImpulse);
            PhysicsImpulseForce = Mathf.Max(0f, PhysicsImpulseForce);
            Range = Mathf.Max(0.25f, Range);
            HitRadius = Mathf.Max(0.01f, HitRadius);
            WindupSeconds = Mathf.Max(0f, WindupSeconds);
            ActiveWindowSeconds = Mathf.Max(0.02f, ActiveWindowSeconds);
            RecoverySeconds = Mathf.Max(0.05f, RecoverySeconds);
            StaminaCost = Mathf.Max(0f, StaminaCost);
            HitstopSeconds = Mathf.Clamp(HitstopSeconds, 0f, 0.25f);
            CameraShakeIntensity = Mathf.Max(0f, CameraShakeIntensity);
            CameraShakeDuration = Mathf.Max(0f, CameraShakeDuration);
            NoiseRadius = Mathf.Max(0f, NoiseRadius);
        }
    }

    /// <summary>
    /// ScriptableObject defining a weapon's tactical role, anatomical trauma profile,
    /// barricade-breaking capability, firearm ammo constraints, and offline audio cue IDs.
    /// Supports Kitchen Knife, Crowbar/Hatchet, Pistol, and additional weapons without code changes.
    /// </summary>
    [CreateAssetMenu(fileName = "Weapon_New", menuName = "NLTB/Data/Weapon Data", order = 1)]
    public class WeaponData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string weaponId = "weapon_knife";
        [SerializeField] private string displayName = "Kitchen Knife";
        [SerializeField] private WeaponCategory category = WeaponCategory.BladedLight;
        [SerializeField] private DamageType primaryDamageType = DamageType.Slash;
        [Range(1, 4)]
        [SerializeField] private int defaultSlotIndex = 1;
        [TextArea(2, 4)]
        [SerializeField] private string description = "Fast, quiet bladed weapon suited for stealth ambushes and heavy bleed trauma.";

        [Header("Attack Profiles")]
        [SerializeField] private WeaponAttackProfile lightAttack = new WeaponAttackProfile
        {
            BaseDamage = 24f,
            LimbTraumaMultiplier = 1.0f,
            BleedSeverity = 18f,
            PainImpulse = 16f,
            PhysicsImpulseForce = 6f,
            Range = 1.85f,
            HitRadius = 0.14f,
            WindupSeconds = 0.08f,
            ActiveWindowSeconds = 0.10f,
            RecoverySeconds = 0.22f,
            StaminaCost = 10f,
            HitstopSeconds = 0.035f,
            CameraShakeIntensity = 0.14f,
            CameraShakeDuration = 0.10f,
            NoiseRadius = 3.5f
        };

        [SerializeField] private WeaponAttackProfile heavyAttack = new WeaponAttackProfile
        {
            BaseDamage = 48f,
            LimbTraumaMultiplier = 1.65f,
            BleedSeverity = 32f,
            PainImpulse = 34f,
            PhysicsImpulseForce = 18f,
            Range = 2.0f,
            HitRadius = 0.18f,
            WindupSeconds = 0.24f,
            ActiveWindowSeconds = 0.14f,
            RecoverySeconds = 0.36f,
            StaminaCost = 24f,
            HitstopSeconds = 0.065f,
            CameraShakeIntensity = 0.32f,
            CameraShakeDuration = 0.16f,
            NoiseRadius = 6.0f
        };

        [Header("Stealth & Environmental Utility")]
        [Min(1f)]
        [SerializeField] private float stealthDamageMultiplier = 1.75f;
        [SerializeField] private bool canBreakBarricades = false;
        [Min(0f)]
        [SerializeField] private float barricadeDamageLight = 12f;
        [Min(0f)]
        [SerializeField] private float barricadeDamageHeavy = 45f;

        [Header("Firearm Settings (Pistol / Ranged)")]
        [SerializeField] private bool usesAmmo = false;
        [Min(0)]
        [SerializeField] private int magazineCapacity = 0;
        [Min(0)]
        [SerializeField] private int startingAmmo = 0;
        [Min(0)]
        [SerializeField] private int maxReserveAmmo = 0;
        [Range(0f, 15f)]
        [SerializeField] private float spreadAngleDegrees = 1.5f;
        [Min(0f)]
        [SerializeField] private float gunshotNoiseRadius = 32f;

        [Header("Presentation & Offline Audio Cues")]
        [SerializeField] private GameObject viewModelPrefab = null;
        [SerializeField] private GameObject worldPickupPrefab = null;
        [SerializeField] private string equipAudioCueId = "sfx_weapon_equip";
        [SerializeField] private string lightSwingAudioCueId = "sfx_weapon_swing_light";
        [SerializeField] private string heavySwingAudioCueId = "sfx_weapon_swing_heavy";
        [SerializeField] private string fleshImpactAudioCueId = "sfx_impact_flesh";
        [SerializeField] private string hardSurfaceImpactAudioCueId = "sfx_impact_surface";
        [SerializeField] private string dryFireAudioCueId = "sfx_pistol_dryfire";

        public string WeaponId => weaponId;
        public string DisplayName => displayName;
        public WeaponCategory Category => category;
        public DamageType PrimaryDamageType => primaryDamageType;
        public int DefaultSlotIndex => defaultSlotIndex;
        public string Description => description;

        public WeaponAttackProfile LightAttack => lightAttack;
        public WeaponAttackProfile HeavyAttack => heavyAttack;

        public float StealthDamageMultiplier => stealthDamageMultiplier;
        public bool CanBreakBarricades => canBreakBarricades;
        public float BarricadeDamageLight => barricadeDamageLight;
        public float BarricadeDamageHeavy => barricadeDamageHeavy;

        public bool UsesAmmo => usesAmmo;
        public int MagazineCapacity => magazineCapacity;
        public int StartingAmmo => startingAmmo;
        public int MaxReserveAmmo => maxReserveAmmo;
        public float SpreadAngleDegrees => spreadAngleDegrees;
        public float GunshotNoiseRadius => gunshotNoiseRadius;

        public GameObject ViewModelPrefab => viewModelPrefab;
        public GameObject WorldPickupPrefab => worldPickupPrefab;
        public string EquipAudioCueId => equipAudioCueId;
        public string LightSwingAudioCueId => lightSwingAudioCueId;
        public string HeavySwingAudioCueId => heavySwingAudioCueId;
        public string FleshImpactAudioCueId => fleshImpactAudioCueId;
        public string HardSurfaceImpactAudioCueId => hardSurfaceImpactAudioCueId;
        public string DryFireAudioCueId => dryFireAudioCueId;

        /// <summary>
        /// Returns the appropriate attack profile for the requested attack cadence.
        /// </summary>
        public WeaponAttackProfile GetAttackProfile(AttackType attackType)
        {
            return attackType == AttackType.Heavy || attackType == AttackType.StealthFinish
                ? heavyAttack
                : lightAttack;
        }

        /// <summary>
        /// Returns the barricade breach damage for the requested attack cadence.
        /// </summary>
        public float GetBarricadeDamage(AttackType attackType)
        {
            if (!canBreakBarricades)
            {
                return 0f;
            }

            return attackType == AttackType.Heavy ? barricadeDamageHeavy : barricadeDamageLight;
        }

        /// <summary>
        /// Constructs an immutable <see cref="DamageInfo"/> payload for an anatomical hit using this weapon's data.
        /// </summary>
        public DamageInfo CreateDamageInfo(
            int sourceEntityId,
            LimbType targetLimb,
            AttackType attackType,
            Vector3 hitPoint,
            Vector3 hitNormal,
            Vector3 hitDirection,
            bool isStealthHit)
        {
            WeaponAttackProfile profile = GetAttackProfile(attackType);
            float stealthMult = isStealthHit ? stealthDamageMultiplier : 1f;

            return new DamageInfo(
                sourceEntityId,
                weaponId,
                primaryDamageType,
                targetLimb,
                attackType,
                profile.BaseDamage * stealthMult,
                profile.LimbTraumaMultiplier,
                profile.BleedSeverity * stealthMult,
                profile.PainImpulse * stealthMult,
                profile.PhysicsImpulseForce,
                hitPoint,
                hitNormal,
                hitDirection,
                isStealthHit);
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(weaponId))
            {
                weaponId = name.ToLowerInvariant().Replace(" ", "_");
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                displayName = name;
            }

            defaultSlotIndex = Mathf.Clamp(defaultSlotIndex, 1, 4);
            stealthDamageMultiplier = Mathf.Max(1f, stealthDamageMultiplier);
            barricadeDamageLight = Mathf.Max(0f, barricadeDamageLight);
            barricadeDamageHeavy = Mathf.Max(0f, barricadeDamageHeavy);

            lightAttack.Validate();
            heavyAttack.Validate();

            magazineCapacity = Mathf.Max(0, magazineCapacity);
            startingAmmo = Mathf.Clamp(startingAmmo, 0, magazineCapacity);
            maxReserveAmmo = Mathf.Max(0, maxReserveAmmo);
            spreadAngleDegrees = Mathf.Clamp(spreadAngleDegrees, 0f, 15f);
            gunshotNoiseRadius = Mathf.Max(0f, gunshotNoiseRadius);
        }
    }
}
