namespace NLTB.Core.Enums
{
    /// <summary>
    /// High-level weapon class determining handling, stealth profile, and utility roles.
    /// </summary>
    public enum WeaponCategory
    {
        BladedLight = 0,
        HeavyMelee = 1,
        Firearm = 2,
        Improvised = 3
    }

    /// <summary>
    /// Attack cadence executed by the player or armed NPCs.
    /// </summary>
    public enum AttackType
    {
        Light = 0,
        Heavy = 1,
        StealthFinish = 2
    }

    /// <summary>
    /// Tactical traversal state of the first-person player controller.
    /// </summary>
    public enum TraversalState
    {
        Grounded = 0,
        Sprinting = 1,
        Crouching = 2,
        Airborne = 3,
        Vaulting = 4,
        Mantling = 5,
        VentCrawling = 6
    }
}
