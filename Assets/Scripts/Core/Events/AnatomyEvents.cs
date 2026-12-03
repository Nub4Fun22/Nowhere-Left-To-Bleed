using NLTB.Core.Enums;
using NLTB.Core.Interfaces;
using UnityEngine;

namespace NLTB.Core.Events
{
    /// <summary>
    /// Published whenever a localized limb hitbox takes damage.
    /// Consumed by Gore/Decal Pooler, AI Contagion/Perception, Audio, and UI telemetry.
    /// </summary>
    public readonly struct LimbDamagedEvent : IGameEvent
    {
        public readonly int TargetEntityId;
        public readonly LimbType Limb;
        public readonly DamageInfo DamageInfo;
        public readonly float AppliedDamage;
        public readonly float RemainingLimbHealth;
        public readonly float MaxLimbHealth;
        public readonly LimbCondition PreviousCondition;
        public readonly LimbCondition NewCondition;
        public readonly float TotalPain;
        public readonly bool IsBrutalTrauma;

        public LimbDamagedEvent(
            int targetEntityId,
            LimbType limb,
            in DamageInfo damageInfo,
            float appliedDamage,
            float remainingLimbHealth,
            float maxLimbHealth,
            LimbCondition previousCondition,
            LimbCondition newCondition,
            float totalPain,
            bool isBrutalTrauma)
        {
            TargetEntityId = targetEntityId;
            Limb = limb;
            DamageInfo = damageInfo;
            AppliedDamage = appliedDamage;
            RemainingLimbHealth = remainingLimbHealth;
            MaxLimbHealth = maxLimbHealth;
            PreviousCondition = previousCondition;
            NewCondition = newCondition;
            TotalPain = totalPain;
            IsBrutalTrauma = isBrutalTrauma;
        }
    }

    /// <summary>
    /// Published when a limb crosses into Crippled or Destroyed condition, triggering physical consequences.
    /// </summary>
    public readonly struct LimbCrippledEvent : IGameEvent
    {
        public readonly int TargetEntityId;
        public readonly LimbType Limb;
        public readonly LimbCondition NewCondition;
        public readonly MobilityStatus ResultingMobility;
        public readonly Vector3 WorldPosition;
        public readonly bool CausedDisarm;

        public LimbCrippledEvent(
            int targetEntityId,
            LimbType limb,
            LimbCondition newCondition,
            MobilityStatus resultingMobility,
            Vector3 worldPosition,
            bool causedDisarm)
        {
            TargetEntityId = targetEntityId;
            Limb = limb;
            NewCondition = newCondition;
            ResultingMobility = resultingMobility;
            WorldPosition = worldPosition;
            CausedDisarm = causedDisarm;
        }
    }

    /// <summary>
    /// Published when arm trauma forces an entity to drop its held weapon or phone.
    /// </summary>
    public readonly struct EntityDisarmedEvent : IGameEvent
    {
        public readonly int EntityId;
        public readonly LimbType InjuredArm;
        public readonly string DroppedItemId;
        public readonly Vector3 WorldPosition;

        public EntityDisarmedEvent(int entityId, LimbType injuredArm, string droppedItemId, Vector3 worldPosition)
        {
            EntityId = entityId;
            InjuredArm = injuredArm;
            DroppedItemId = droppedItemId ?? string.Empty;
            WorldPosition = worldPosition;
        }
    }

    /// <summary>
    /// Published when an entity becomes incapacitated from lethal head/torso trauma, severe pain shock, or blood loss.
    /// Consumed by AI Contagious Morale, Objective Tracker, Audio, and UI.
    /// </summary>
    public readonly struct EntityIncapacitatedEvent : IGameEvent
    {
        public readonly int EntityId;
        public readonly bool IsPrimaryTarget;
        public readonly LimbType LethalLimb;
        public readonly DamageType CauseOfIncapacitation;
        public readonly int AttackerEntityId;
        public readonly Vector3 WorldPosition;

        public EntityIncapacitatedEvent(
            int entityId,
            bool isPrimaryTarget,
            LimbType lethalLimb,
            DamageType causeOfIncapacitation,
            int attackerEntityId,
            Vector3 worldPosition)
        {
            EntityId = entityId;
            IsPrimaryTarget = isPrimaryTarget;
            LethalLimb = lethalLimb;
            CauseOfIncapacitation = causeOfIncapacitation;
            AttackerEntityId = attackerEntityId;
            WorldPosition = worldPosition;
        }
    }

    /// <summary>
    /// Published when a heavy impact triggers a directional physics impulse on an active ragdoll limb.
    /// </summary>
    public readonly struct RagdollImpulseEvent : IGameEvent
    {
        public readonly int TargetEntityId;
        public readonly LimbType Limb;
        public readonly Vector3 HitPoint;
        public readonly Vector3 ImpulseVector;
        public readonly float StaggerDuration;

        public RagdollImpulseEvent(
            int targetEntityId,
            LimbType limb,
            Vector3 hitPoint,
            Vector3 impulseVector,
            float staggerDuration)
        {
            TargetEntityId = targetEntityId;
            Limb = limb;
            HitPoint = hitPoint;
            ImpulseVector = impulseVector;
            StaggerDuration = staggerDuration;
        }
    }

    /// <summary>
    /// Published periodically by bleeding characters so the pooled URP Decal Projector can leave persistent blood trails.
    /// </summary>
    public readonly struct BleedTickEvent : IGameEvent
    {
        public readonly int EntityId;
        public readonly LimbType BleedingLimb;
        public readonly Vector3 WorldPosition;
        public readonly float BleedIntensity;

        public BleedTickEvent(int entityId, LimbType bleedingLimb, Vector3 worldPosition, float bleedIntensity)
        {
            EntityId = entityId;
            BleedingLimb = bleedingLimb;
            WorldPosition = worldPosition;
            BleedIntensity = bleedIntensity;
        }
    }
}
