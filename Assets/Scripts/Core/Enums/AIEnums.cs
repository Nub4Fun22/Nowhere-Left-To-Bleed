namespace NLTB.Core.Enums
{
    /// <summary>
    /// Emergent Slasher-Movie AI state machine states driven by Utility AI scoring.
    /// </summary>
    public enum NpcAIState
    {
        IdleRoutine = 0,
        InvestigateNoise = 1,
        AlertSearch = 2,
        BarricadeRoom = 3,
        CallPolice = 4,
        FightBack = 5,
        PanicFlee = 6,
        HideOrBeg = 7,
        WoundedCrawl = 8,
        Incapacitated = 9
    }

    /// <summary>
    /// Behavioral archetype for NPC profiles.
    /// </summary>
    public enum NpcArchetype
    {
        Civilian = 0,
        Bodyguard = 1,
        CorruptTarget = 2,
        Informant = 3
    }

    /// <summary>
    /// Semantic sound classification consumed by AI hearing perception and debug telemetry.
    /// </summary>
    public enum NoiseCategory
    {
        FootstepWalk = 0,
        FootstepSprint = 1,
        VentCrawl = 2,
        MeleeSwing = 3,
        BarricadeBreak = 4,
        Gunshot = 5,
        DoorSlam = 6,
        VoiceScream = 7,
        ObjectImpact = 8,
        UtilitySabotage = 9
    }

    /// <summary>
    /// Origin faction or category for an emitted world noise.
    /// </summary>
    public enum NoiseSourceType
    {
        Player = 0,
        Npc = 1,
        Environment = 2
    }

    /// <summary>
    /// Sensory trigger type that elevates NPC alertness or alters morale.
    /// </summary>
    public enum PerceptionStimulusType
    {
        Visual = 0,
        Audio = 1,
        VentAudio = 2,
        TraumaWitness = 3,
        AllyDowned = 4,
        DamageTaken = 5
    }

    /// <summary>
    /// Lifecycle status of an NPC's attempt to summon law enforcement.
    /// </summary>
    public enum PoliceCallStatus
    {
        Started = 0,
        InProgress = 1,
        InterruptedByPlayer = 2,
        InterruptedByUtilityCut = 3,
        Completed = 4
    }

    /// <summary>
    /// Offline AI TTS/SFX voice bark categories routed through the Audio module.
    /// </summary>
    public enum VoiceBarkCategory
    {
        IdleChatter = 0,
        HearNoise = 1,
        HearVentNoise = 2,
        SpotPlayer = 3,
        BarricadeWarning = 4,
        CallingPolice = 5,
        PainGrunt = 6,
        LimbTraumaScream = 7,
        AllyDownedPanic = 8,
        BegForMercy = 9,
        TauntFightBack = 10
    }
}
