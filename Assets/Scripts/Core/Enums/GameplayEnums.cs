namespace NLTB.Core.Enums
{
    /// <summary>
    /// High-level game mode selection.
    /// </summary>
    public enum GameMode
    {
        StoryIntro = 0,
        QuickStartSeeded = 1
    }

    /// <summary>
    /// Selectable mission objective for Quick Start seeded runs.
    /// </summary>
    public enum RunObjectiveType
    {
        EliminateTargets = 0,
        StealAndEscape = 1
    }

    /// <summary>
    /// Overall match/run lifecycle state.
    /// </summary>
    public enum RunLifecycleState
    {
        MainMenu = 0,
        GeneratingWorld = 1,
        Active = 2,
        Paused = 3,
        Victory = 4,
        Defeat = 5
    }

    /// <summary>
    /// Modular room classifications used by the seeded HouseGenerator.
    /// </summary>
    public enum RoomType
    {
        Foyer = 0,
        Hallway = 1,
        Kitchen = 2,
        LivingRoom = 3,
        Bedroom = 4,
        Bathroom = 5,
        Study = 6,
        Basement = 7,
        UtilityRoom = 8,
        RoofAccess = 9
    }

    /// <summary>
    /// House utility systems that the player can sabotage to disable lighting or phone calls.
    /// </summary>
    public enum UtilityType
    {
        PowerBox = 0,
        PhoneLine = 1
    }

    /// <summary>
    /// World interaction affordances available via the player's Interact action.
    /// </summary>
    public enum InteractableType
    {
        Door = 0,
        Barricade = 1,
        VentGrate = 2,
        ObjectiveItem = 3,
        PowerBox = 4,
        PhoneLine = 5,
        WeaponPickup = 6,
        AmmoPickup = 7,
        EscapeExit = 8
    }
}
