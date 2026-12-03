using NLTB.Core.Enums;
using UnityEngine;

namespace NLTB.Core.Events
{
    /// <summary>
    /// Unified world sound event consumed by AI Hearing Perception, Audio, and F3 Judge Debug Overlay.
    /// </summary>
    public readonly struct NoiseEmittedEvent : IGameEvent
    {
        public readonly NoiseCategory Category;
        public readonly NoiseSourceType SourceType;
        public readonly Vector3 WorldPosition;
        public readonly float Radius;
        public readonly float Intensity;
        public readonly int EmitterEntityId;
        public readonly bool IsInsideVent;
        public readonly float Timestamp;

        public NoiseEmittedEvent(
            NoiseCategory category,
            NoiseSourceType sourceType,
            Vector3 worldPosition,
            float radius,
            float intensity,
            int emitterEntityId,
            bool isInsideVent,
            float timestamp)
        {
            Category = category;
            SourceType = sourceType;
            WorldPosition = worldPosition;
            Radius = radius;
            Intensity = intensity;
            EmitterEntityId = emitterEntityId;
            IsInsideVent = isInsideVent;
            Timestamp = timestamp;
        }
    }

    /// <summary>
    /// Published whenever an NPC transitions between Utility-AI-driven FSM states.
    /// </summary>
    public readonly struct NpcStateChangedEvent : IGameEvent
    {
        public readonly int NpcEntityId;
        public readonly string DisplayName;
        public readonly NpcAIState PreviousState;
        public readonly NpcAIState NewState;
        public readonly Vector3 WorldPosition;
        public readonly string Reason;

        public NpcStateChangedEvent(
            int npcEntityId,
            string displayName,
            NpcAIState previousState,
            NpcAIState newState,
            Vector3 worldPosition,
            string reason)
        {
            NpcEntityId = npcEntityId;
            DisplayName = displayName ?? "NPC";
            PreviousState = previousState;
            NewState = newState;
            WorldPosition = worldPosition;
            Reason = reason ?? string.Empty;
        }
    }

    /// <summary>
    /// Published when an NPC's morale or pain shifts due to direct trauma, contagious panic, or recovery.
    /// </summary>
    public readonly struct NpcMoraleChangedEvent : IGameEvent
    {
        public readonly int NpcEntityId;
        public readonly float Morale;
        public readonly float MaxMorale;
        public readonly float Pain;
        public readonly float MaxPain;
        public readonly string TriggerReason;

        public NpcMoraleChangedEvent(
            int npcEntityId,
            float morale,
            float maxMorale,
            float pain,
            float maxPain,
            string triggerReason)
        {
            NpcEntityId = npcEntityId;
            Morale = morale;
            MaxMorale = maxMorale;
            Pain = pain;
            MaxPain = maxPain;
            TriggerReason = triggerReason ?? string.Empty;
        }
    }

    /// <summary>
    /// Published when an NPC registers a sensory stimulus (sight, footsteps, vent noise, witnessed trauma).
    /// </summary>
    public readonly struct NpcAlertedEvent : IGameEvent
    {
        public readonly int NpcEntityId;
        public readonly PerceptionStimulusType StimulusType;
        public readonly float AlertLevel;
        public readonly Vector3 PerceivedPosition;

        public NpcAlertedEvent(
            int npcEntityId,
            PerceptionStimulusType stimulusType,
            float alertLevel,
            Vector3 perceivedPosition)
        {
            NpcEntityId = npcEntityId;
            StimulusType = stimulusType;
            AlertLevel = alertLevel;
            PerceivedPosition = perceivedPosition;
        }
    }

    /// <summary>
    /// Published throughout an NPC's CallPolice action so HUD, Audio, and Run Manager can respond.
    /// </summary>
    public readonly struct PoliceCallStateChangedEvent : IGameEvent
    {
        public readonly int NpcEntityId;
        public readonly PoliceCallStatus Status;
        public readonly float ProgressNormalized;
        public readonly Vector3 WorldPosition;

        public PoliceCallStateChangedEvent(
            int npcEntityId,
            PoliceCallStatus status,
            float progressNormalized,
            Vector3 worldPosition)
        {
            NpcEntityId = npcEntityId;
            Status = status;
            ProgressNormalized = progressNormalized;
            WorldPosition = worldPosition;
        }
    }

    /// <summary>
    /// Published by AI/Anatomy to trigger offline-generated AI TTS voice barks via the decoupled Audio module.
    /// </summary>
    public readonly struct VoiceBarkRequestedEvent : IGameEvent
    {
        public readonly int SpeakerEntityId;
        public readonly string VoiceProfileId;
        public readonly VoiceBarkCategory Category;
        public readonly Vector3 WorldPosition;
        public readonly float PitchVariance;
        public readonly float AudibleNoiseRadius;

        public VoiceBarkRequestedEvent(
            int speakerEntityId,
            string voiceProfileId,
            VoiceBarkCategory category,
            Vector3 worldPosition,
            float pitchVariance = 0.05f,
            float audibleNoiseRadius = 10f)
        {
            SpeakerEntityId = speakerEntityId;
            VoiceProfileId = voiceProfileId ?? string.Empty;
            Category = category;
            WorldPosition = worldPosition;
            PitchVariance = pitchVariance;
            AudibleNoiseRadius = audibleNoiseRadius;
        }
    }
}
