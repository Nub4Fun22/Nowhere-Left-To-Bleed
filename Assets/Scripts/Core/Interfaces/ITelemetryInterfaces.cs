using NLTB.Core.Enums;
using UnityEngine;

namespace NLTB.Core.Interfaces
{
    /// <summary>
    /// Zero-allocation snapshot of a single limb's current health and trauma state for telemetry.
    /// </summary>
    public readonly struct LimbTelemetryEntry
    {
        public readonly LimbType Limb;
        public readonly float CurrentHealth;
        public readonly float MaxHealth;
        public readonly LimbCondition Condition;

        public float NormalizedHealth => MaxHealth > 0.001f ? Mathf.Clamp01(CurrentHealth / MaxHealth) : 0f;

        public LimbTelemetryEntry(LimbType limb, float currentHealth, float maxHealth, LimbCondition condition)
        {
            Limb = limb;
            CurrentHealth = currentHealth;
            MaxHealth = maxHealth;
            Condition = condition;
        }
    }

    /// <summary>
    /// Fixed-layout snapshot of an NPC's AI state, psychology, and anatomical health for the F3 Judge Debug Overlay.
    /// Uses inline limb fields to avoid per-frame array allocations.
    /// </summary>
    public readonly struct NpcTelemetrySnapshot
    {
        public readonly int EntityId;
        public readonly string DisplayName;
        public readonly NpcArchetype Archetype;
        public readonly bool IsPrimaryTarget;
        public readonly Vector3 WorldPosition;
        public readonly NpcAIState CurrentState;
        public readonly string StateReason;
        public readonly float Morale;
        public readonly float MaxMorale;
        public readonly float Pain;
        public readonly float MaxPain;
        public readonly float AlertLevel;
        public readonly MobilityStatus Mobility;
        public readonly bool IsArmed;
        public readonly LimbTelemetryEntry Head;
        public readonly LimbTelemetryEntry Torso;
        public readonly LimbTelemetryEntry LeftArm;
        public readonly LimbTelemetryEntry RightArm;
        public readonly LimbTelemetryEntry LeftLeg;
        public readonly LimbTelemetryEntry RightLeg;

        public NpcTelemetrySnapshot(
            int entityId,
            string displayName,
            NpcArchetype archetype,
            bool isPrimaryTarget,
            Vector3 worldPosition,
            NpcAIState currentState,
            string stateReason,
            float morale,
            float maxMorale,
            float pain,
            float maxPain,
            float alertLevel,
            MobilityStatus mobility,
            bool isArmed,
            LimbTelemetryEntry head,
            LimbTelemetryEntry torso,
            LimbTelemetryEntry leftArm,
            LimbTelemetryEntry rightArm,
            LimbTelemetryEntry leftLeg,
            LimbTelemetryEntry rightLeg)
        {
            EntityId = entityId;
            DisplayName = displayName ?? "NPC";
            Archetype = archetype;
            IsPrimaryTarget = isPrimaryTarget;
            WorldPosition = worldPosition;
            CurrentState = currentState;
            StateReason = stateReason ?? string.Empty;
            Morale = morale;
            MaxMorale = maxMorale;
            Pain = pain;
            MaxPain = maxPain;
            AlertLevel = alertLevel;
            Mobility = mobility;
            IsArmed = isArmed;
            Head = head;
            Torso = torso;
            LeftArm = leftArm;
            RightArm = rightArm;
            LeftLeg = leftLeg;
            RightLeg = rightLeg;
        }

        public LimbTelemetryEntry GetLimb(LimbType limb)
        {
            switch (limb)
            {
                case LimbType.Head: return Head;
                case LimbType.Torso: return Torso;
                case LimbType.LeftArm: return LeftArm;
                case LimbType.RightArm: return RightArm;
                case LimbType.LeftLeg: return LeftLeg;
                case LimbType.RightLeg: return RightLeg;
                default: return Torso;
            }
        }
    }

    /// <summary>
    /// Snapshot of current seeded world generation and mission status for the F3 Judge Debug Overlay.
    /// </summary>
    public readonly struct WorldTelemetrySnapshot
    {
        public readonly int Seed;
        public readonly string SeedCode;
        public readonly GameMode Mode;
        public readonly RunObjectiveType ObjectiveType;
        public readonly RunLifecycleState RunState;
        public readonly int RoomCount;
        public readonly int VentNodeCount;
        public readonly int TargetsRemaining;
        public readonly int TargetsTotal;
        public readonly bool PowerDisabled;
        public readonly bool PhoneLineDisabled;

        public WorldTelemetrySnapshot(
            int seed,
            string seedCode,
            GameMode mode,
            RunObjectiveType objectiveType,
            RunLifecycleState runState,
            int roomCount,
            int ventNodeCount,
            int targetsRemaining,
            int targetsTotal,
            bool powerDisabled,
            bool phoneLineDisabled)
        {
            Seed = seed;
            SeedCode = seedCode ?? string.Empty;
            Mode = mode;
            ObjectiveType = objectiveType;
            RunState = runState;
            RoomCount = roomCount;
            VentNodeCount = ventNodeCount;
            TargetsRemaining = targetsRemaining;
            TargetsTotal = targetsTotal;
            PowerDisabled = powerDisabled;
            PhoneLineDisabled = phoneLineDisabled;
        }
    }

    /// <summary>
    /// Recorded noise event entry retained briefly in DebugTelemetryRegistry for visualization on F3 overlay.
    /// </summary>
    public readonly struct NoiseTelemetryEntry
    {
        public readonly NoiseCategory Category;
        public readonly NoiseSourceType SourceType;
        public readonly Vector3 WorldPosition;
        public readonly float Radius;
        public readonly float Intensity;
        public readonly bool IsInsideVent;
        public readonly int EmitterEntityId;
        public readonly float Timestamp;
        public readonly float ExpireTime;

        public NoiseTelemetryEntry(
            NoiseCategory category,
            NoiseSourceType sourceType,
            Vector3 worldPosition,
            float radius,
            float intensity,
            bool isInsideVent,
            int emitterEntityId,
            float timestamp,
            float expireTime)
        {
            Category = category;
            SourceType = sourceType;
            WorldPosition = worldPosition;
            Radius = radius;
            Intensity = intensity;
            IsInsideVent = isInsideVent;
            EmitterEntityId = emitterEntityId;
            Timestamp = timestamp;
            ExpireTime = expireTime;
        }
    }

    /// <summary>
    /// Implemented by NPC controllers so UI telemetry can read live state without referencing NLTB.AI or NLTB.Anatomy.
    /// </summary>
    public interface INpcTelemetrySource
    {
        int EntityId { get; }
        NpcTelemetrySnapshot CaptureTelemetrySnapshot();
    }

    /// <summary>
    /// Implemented by the active level/run manager so UI telemetry can display seed and run state without referencing NLTB.WorldGen.
    /// </summary>
    public interface IWorldTelemetrySource
    {
        WorldTelemetrySnapshot CaptureWorldSnapshot();
    }
}
