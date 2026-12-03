using NLTB.Core.Enums;
using UnityEngine;

namespace NLTB.Core.Events
{
    /// <summary>
    /// Published when the deterministic HouseGenerator starts building a run from a seed.
    /// </summary>
    public readonly struct LevelGenerationStartedEvent : IGameEvent
    {
        public readonly int Seed;
        public readonly string SeedCode;
        public readonly GameMode Mode;
        public readonly RunObjectiveType ObjectiveType;

        public LevelGenerationStartedEvent(int seed, string seedCode, GameMode mode, RunObjectiveType objectiveType)
        {
            Seed = seed;
            SeedCode = seedCode ?? string.Empty;
            Mode = mode;
            ObjectiveType = objectiveType;
        }
    }

    /// <summary>
    /// Published once modular rooms, vents, utilities, and spawn points have finished generating.
    /// </summary>
    public readonly struct LevelGeneratedEvent : IGameEvent
    {
        public readonly int Seed;
        public readonly string SeedCode;
        public readonly int RoomCount;
        public readonly int VentNodeCount;
        public readonly int TargetCount;
        public readonly Vector3 PlayerSpawnPosition;
        public readonly Quaternion PlayerSpawnRotation;

        public LevelGeneratedEvent(
            int seed,
            string seedCode,
            int roomCount,
            int ventNodeCount,
            int targetCount,
            Vector3 playerSpawnPosition,
            Quaternion playerSpawnRotation)
        {
            Seed = seed;
            SeedCode = seedCode ?? string.Empty;
            RoomCount = roomCount;
            VentNodeCount = ventNodeCount;
            TargetCount = targetCount;
            PlayerSpawnPosition = playerSpawnPosition;
            PlayerSpawnRotation = playerSpawnRotation;
        }
    }

    /// <summary>
    /// Published after runtime NavMeshSurface rebaking completes so AI agents can safely enable navigation.
    /// </summary>
    public readonly struct NavMeshRebakedEvent : IGameEvent
    {
        public readonly int Seed;
        public readonly float BakeDurationMilliseconds;

        public NavMeshRebakedEvent(int seed, float bakeDurationMilliseconds)
        {
            Seed = seed;
            BakeDurationMilliseconds = bakeDurationMilliseconds;
        }
    }

    /// <summary>
    /// Published when a door barricade is constructed by an NPC, damaged by the player, or breached.
    /// </summary>
    public readonly struct BarricadeStateChangedEvent : IGameEvent
    {
        public readonly int BarricadeId;
        public readonly Vector3 WorldPosition;
        public readonly bool IsBarricaded;
        public readonly float CurrentIntegrity;
        public readonly float MaxIntegrity;
        public readonly int ActorEntityId;

        public BarricadeStateChangedEvent(
            int barricadeId,
            Vector3 worldPosition,
            bool isBarricaded,
            float currentIntegrity,
            float maxIntegrity,
            int actorEntityId)
        {
            BarricadeId = barricadeId;
            WorldPosition = worldPosition;
            IsBarricaded = isBarricaded;
            CurrentIntegrity = currentIntegrity;
            MaxIntegrity = maxIntegrity;
            ActorEntityId = actorEntityId;
        }
    }

    /// <summary>
    /// Published when the player sabotages house power or phone lines, interrupting active police calls or darkening rooms.
    /// </summary>
    public readonly struct UtilitySabotagedEvent : IGameEvent
    {
        public readonly int UtilityId;
        public readonly UtilityType UtilityKind;
        public readonly Vector3 WorldPosition;
        public readonly int ActorEntityId;

        public UtilitySabotagedEvent(int utilityId, UtilityType utilityKind, Vector3 worldPosition, int actorEntityId)
        {
            UtilityId = utilityId;
            UtilityKind = utilityKind;
            WorldPosition = worldPosition;
            ActorEntityId = actorEntityId;
        }
    }
}
