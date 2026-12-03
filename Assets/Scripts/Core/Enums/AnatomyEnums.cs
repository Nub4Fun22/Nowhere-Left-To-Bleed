namespace NLTB.Core.Enums
{
    /// <summary>
    /// Anatomical hit zones tracked independently per character.
    /// </summary>
    public enum LimbType
    {
        Head = 0,
        Torso = 1,
        LeftArm = 2,
        RightArm = 3,
        LeftLeg = 4,
        RightLeg = 5
    }

    /// <summary>
    /// Functional integrity state of an individual limb.
    /// </summary>
    public enum LimbCondition
    {
        Healthy = 0,
        Injured = 1,
        Crippled = 2,
        Destroyed = 3
    }

    /// <summary>
    /// Locomotion capability derived from leg trauma and total pain.
    /// </summary>
    public enum MobilityStatus
    {
        Normal = 0,
        Limping = 1,
        Kneeling = 2,
        Crawling = 3,
        Immobile = 4
    }

    /// <summary>
    /// Damage classifications that govern bleed rates, limb trauma, ragdoll impulse, and audio/VFX cues.
    /// </summary>
    public enum DamageType
    {
        Slash = 0,
        Blunt = 1,
        Hack = 2,
        Ballistic = 3,
        Bleed = 4
    }

    /// <summary>
    /// Player-configurable visual gore intensity exposed in the Pause / Settings menu.
    /// </summary>
    public enum GoreLevel
    {
        Standard = 0,
        Brutal = 1
    }
}
