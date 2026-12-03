using System.Collections.Generic;
using NLTB.Core.Events;
using NLTB.Core.Interfaces;
using UnityEngine;

namespace NLTB.Core.Telemetry
{
    /// <summary>
    /// Decoupled telemetry aggregator that lets the F3 Judge Debug Overlay (NLTB.UI) inspect
    /// current Seed, NPC states, Morale/Pain, Limb HP, and active noise events without referencing
    /// NLTB.WorldGen, NLTB.AI, or NLTB.Anatomy directly.
    /// </summary>
    public static class DebugTelemetryRegistry
    {
        private const int MaxNoiseHistoryCapacity = 32;
        private const float DefaultNoiseDisplayLifetimeSeconds = 4.0f;

        private static readonly List<INpcTelemetrySource> NpcSourcesList = new List<INpcTelemetrySource>(32);
        private static readonly NoiseTelemetryEntry[] NoiseRingBuffer = new NoiseTelemetryEntry[MaxNoiseHistoryCapacity];
        private static int _noiseWriteIndex;
        private static int _noiseCount;
        private static IWorldTelemetrySource _worldSource;
        private static bool _isSubscribed;

        public static IReadOnlyList<INpcTelemetrySource> NpcSources => NpcSourcesList;
        public static IWorldTelemetrySource WorldSource => _worldSource;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSubsystemRegistration()
        {
            Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeBeforeSceneLoad()
        {
            EnsureSubscribed();
        }

        /// <summary>
        /// Ensures the registry listens for <see cref="NoiseEmittedEvent"/> on <see cref="GameEventBus"/>.
        /// Safe to call multiple times or from automated tests.
        /// </summary>
        public static void EnsureSubscribed()
        {
            if (_isSubscribed)
            {
                return;
            }

            GameEventBus.Subscribe<NoiseEmittedEvent>(OnNoiseEmitted);
            _isSubscribed = true;
        }

        public static void RegisterNpc(INpcTelemetrySource source)
        {
            if (source == null || NpcSourcesList.Contains(source))
            {
                return;
            }

            NpcSourcesList.Add(source);
        }

        public static void UnregisterNpc(INpcTelemetrySource source)
        {
            if (source == null)
            {
                return;
            }

            NpcSourcesList.Remove(source);
        }

        public static void RegisterWorldSource(IWorldTelemetrySource source)
        {
            _worldSource = source;
        }

        public static void UnregisterWorldSource(IWorldTelemetrySource source)
        {
            if (_worldSource == source)
            {
                _worldSource = null;
            }
        }

        /// <summary>
        /// Copies all currently active (non-expired) noise events into <paramref name="destination"/> without allocating.
        /// </summary>
        public static void CopyActiveNoises(List<NoiseTelemetryEntry> destination, float currentTime)
        {
            if (destination == null)
            {
                return;
            }

            destination.Clear();
            for (int i = 0; i < _noiseCount; i++)
            {
                NoiseTelemetryEntry entry = NoiseRingBuffer[i];
                if (currentTime <= entry.ExpireTime)
                {
                    destination.Add(entry);
                }
            }
        }

        /// <summary>
        /// Resets all registered sources and noise history.
        /// </summary>
        public static void Clear()
        {
            if (_isSubscribed)
            {
                GameEventBus.Unsubscribe<NoiseEmittedEvent>(OnNoiseEmitted);
                _isSubscribed = false;
            }

            NpcSourcesList.Clear();
            _worldSource = null;
            _noiseWriteIndex = 0;
            _noiseCount = 0;
        }

        private static void OnNoiseEmitted(NoiseEmittedEvent evt)
        {
            float eventTime = evt.Timestamp > 0f ? evt.Timestamp : Time.time;
            NoiseTelemetryEntry entry = new NoiseTelemetryEntry(
                evt.Category,
                evt.SourceType,
                evt.WorldPosition,
                evt.Radius,
                evt.Intensity,
                evt.IsInsideVent,
                evt.EmitterEntityId,
                eventTime,
                eventTime + DefaultNoiseDisplayLifetimeSeconds);

            NoiseRingBuffer[_noiseWriteIndex] = entry;
            _noiseWriteIndex = (_noiseWriteIndex + 1) % MaxNoiseHistoryCapacity;
            if (_noiseCount < MaxNoiseHistoryCapacity)
            {
                _noiseCount++;
            }
        }
    }
}
