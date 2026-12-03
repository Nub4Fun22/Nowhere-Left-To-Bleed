using NLTB.Core.Enums;
using UnityEngine;

namespace NLTB.Core.Interfaces
{
    /// <summary>
    /// Immutable payload describing a single anatomical or structural hit.
    /// Value type to guarantee zero heap allocations during combat loops.
    /// </summary>
    public readonly struct DamageInfo
    {
        public readonly int SourceEntityId;
        public readonly string SourceWeaponId;
        public readonly DamageType DamageType;
        public readonly LimbType TargetLimb;
        public readonly AttackType AttackType;
        public readonly float RawDamage;
        public readonly float LimbTraumaMultiplier;
        public readonly float BleedSeverity;
        public readonly float PainImpulse;
        public readonly float PhysicsImpulseForce;
        public readonly Vector3 HitPoint;
        public readonly Vector3 HitNormal;
        public readonly Vector3 HitDirection;
        public readonly bool IsStealthHit;

        public DamageInfo(
            int sourceEntityId,
            string sourceWeaponId,
            DamageType damageType,
            LimbType targetLimb,
            AttackType attackType,
            float rawDamage,
            float limbTraumaMultiplier,
            float bleedSeverity,
            float painImpulse,
            float physicsImpulseForce,
            Vector3 hitPoint,
            Vector3 hitNormal,
            Vector3 hitDirection,
            bool isStealthHit)
        {
            SourceEntityId = sourceEntityId;
            SourceWeaponId = sourceWeaponId ?? string.Empty;
            DamageType = damageType;
            TargetLimb = targetLimb;
            AttackType = attackType;
            RawDamage = rawDamage;
            LimbTraumaMultiplier = limbTraumaMultiplier;
            BleedSeverity = bleedSeverity;
            PainImpulse = painImpulse;
            PhysicsImpulseForce = physicsImpulseForce;
            HitPoint = hitPoint;
            HitNormal = hitNormal;
            HitDirection = hitDirection.sqrMagnitude > 0.0001f ? hitDirection.normalized : Vector3.forward;
            IsStealthHit = isStealthHit;
        }
    }

    /// <summary>
    /// Outcome returned synchronously to a weapon/attacker after applying damage to a limb or object.
    /// </summary>
    public readonly struct DamageResult
    {
        public readonly bool WasApplied;
        public readonly int TargetEntityId;
        public readonly LimbType HitLimb;
        public readonly float AppliedDamage;
        public readonly float RemainingLimbHealth;
        public readonly float MaxLimbHealth;
        public readonly LimbCondition NewCondition;
        public readonly bool CausedCripple;
        public readonly bool CausedDisarm;
        public readonly bool CausedIncapacitation;
        public readonly bool IsBrutalTrauma;

        public DamageResult(
            bool wasApplied,
            int targetEntityId,
            LimbType hitLimb,
            float appliedDamage,
            float remainingLimbHealth,
            float maxLimbHealth,
            LimbCondition newCondition,
            bool causedCripple,
            bool causedDisarm,
            bool causedIncapacitation,
            bool isBrutalTrauma)
        {
            WasApplied = wasApplied;
            TargetEntityId = targetEntityId;
            HitLimb = hitLimb;
            AppliedDamage = appliedDamage;
            RemainingLimbHealth = remainingLimbHealth;
            MaxLimbHealth = maxLimbHealth;
            NewCondition = newCondition;
            CausedCripple = causedCripple;
            CausedDisarm = causedDisarm;
            CausedIncapacitation = causedIncapacitation;
            IsBrutalTrauma = isBrutalTrauma;
        }

        public static DamageResult Ignored => new DamageResult(
            false, 0, LimbType.Torso, 0f, 0f, 0f, LimbCondition.Healthy, false, false, false, false);
    }

    /// <summary>
    /// Contract for non-anatomical destructible world props (e.g., doors, barricades, glass, fuse boxes).
    /// </summary>
    public interface IDamageable
    {
        int EntityId { get; }
        bool IsDestroyed { get; }
        DamageResult ApplyDamage(in DamageInfo damageInfo);
    }

    /// <summary>
    /// Contract attached to each individual articulated body-part collider (Head, Torso, Arms, Legs).
    /// Enables Player weapons to resolve localized hits without directly referencing Anatomy concrete classes.
    /// </summary>
    public interface ILimbHitbox
    {
        int OwnerEntityId { get; }
        LimbType Limb { get; }
        float DamageMultiplier { get; }
        Transform HitboxTransform { get; }
        DamageResult ApplyLimbDamage(in DamageInfo damageInfo);
    }

    /// <summary>
    /// Contract for any character possessing per-limb anatomical health, pain, and physical trauma states.
    /// </summary>
    public interface IAnatomicalEntity : IDamageable
    {
        bool IsIncapacitated { get; }
        MobilityStatus CurrentMobility { get; }
        float TotalPain { get; }
        float MaxPain { get; }
        LimbCondition GetLimbCondition(LimbType limb);
        float GetLimbHealth(LimbType limb);
        float GetLimbMaxHealth(LimbType limb);
        bool CanUseArm(LimbType armLimb);
    }
}
