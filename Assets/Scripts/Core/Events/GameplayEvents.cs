using NLTB.Core.Enums;

namespace NLTB.Core.Events
{
    /// <summary>
    /// Published when the overall run lifecycle transitions (Menu, Generating, Active, Paused, Victory, Defeat).
    /// </summary>
    public readonly struct RunStateChangedEvent : IGameEvent
    {
        public readonly RunLifecycleState PreviousState;
        public readonly RunLifecycleState NewState;
        public readonly string Reason;

        public RunStateChangedEvent(RunLifecycleState previousState, RunLifecycleState newState, string reason = "")
        {
            PreviousState = previousState;
            NewState = newState;
            Reason = reason ?? string.Empty;
        }
    }

    /// <summary>
    /// Published whenever mission objective progress changes (targets eliminated or objective stolen/escaped).
    /// </summary>
    public readonly struct ObjectiveUpdatedEvent : IGameEvent
    {
        public readonly RunObjectiveType ObjectiveType;
        public readonly string ObjectiveLabel;
        public readonly int CompletedCount;
        public readonly int RequiredCount;
        public readonly bool IsCompleted;

        public ObjectiveUpdatedEvent(
            RunObjectiveType objectiveType,
            string objectiveLabel,
            int completedCount,
            int requiredCount,
            bool isCompleted)
        {
            ObjectiveType = objectiveType;
            ObjectiveLabel = objectiveLabel ?? string.Empty;
            CompletedCount = completedCount;
            RequiredCount = requiredCount;
            IsCompleted = isCompleted;
        }
    }

    /// <summary>
    /// Published when the player toggles Gore Level (Brutal / Standard) from Settings or Pause Menu.
    /// </summary>
    public readonly struct GoreLevelChangedEvent : IGameEvent
    {
        public readonly GoreLevel PreviousLevel;
        public readonly GoreLevel NewLevel;

        public GoreLevelChangedEvent(GoreLevel previousLevel, GoreLevel newLevel)
        {
            PreviousLevel = previousLevel;
            NewLevel = newLevel;
        }
    }

    /// <summary>
    /// Published when the Judge Debug Overlay (F3) visibility is toggled.
    /// </summary>
    public readonly struct DebugOverlayToggledEvent : IGameEvent
    {
        public readonly bool IsVisible;

        public DebugOverlayToggledEvent(bool isVisible)
        {
            IsVisible = isVisible;
        }
    }
}
