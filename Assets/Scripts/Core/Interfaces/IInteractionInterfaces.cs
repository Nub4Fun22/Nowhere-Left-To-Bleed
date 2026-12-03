using NLTB.Core.Enums;
using UnityEngine;

namespace NLTB.Core.Interfaces
{
    /// <summary>
    /// Contract for world objects the player can interact with via the Interact input (E).
    /// </summary>
    public interface IInteractable
    {
        InteractableType Type { get; }
        string InteractionPrompt { get; }
        Transform InteractionTransform { get; }
        bool CanInteract(int actorEntityId);
        void Interact(int actorEntityId, Vector3 actorPosition);
    }

    /// <summary>
    /// Contract for doors/entryways that NPCs can barricade and players can breach with heavy weapons.
    /// </summary>
    public interface IBarricadeable
    {
        int BarricadeId { get; }
        bool IsBarricaded { get; }
        float BarricadeIntegrity { get; }
        float MaxBarricadeIntegrity { get; }
        Vector3 WorldPosition { get; }
        bool TryApplyBarricade(int npcEntityId);
        bool ApplyBreachDamage(float damage, int attackerEntityId, Vector3 hitPoint, Vector3 hitDirection);
    }

    /// <summary>
    /// Contract for air vent entry/exit nodes used by tactical traversal and WorldGen connectivity.
    /// </summary>
    public interface IVentNode
    {
        int VentNodeId { get; }
        int ConnectedRoomId { get; }
        Vector3 EntryPosition { get; }
        Vector3 CrawlDirection { get; }
        bool IsAccessible { get; }
    }

    /// <summary>
    /// Contract for house utilities (PowerBox, PhoneLine) that can be cut to disrupt lighting or police calls.
    /// </summary>
    public interface IUtilitySabotageable
    {
        int UtilityId { get; }
        UtilityType UtilityKind { get; }
        bool IsDisabled { get; }
        Vector3 WorldPosition { get; }
        bool TrySabotage(int actorEntityId);
    }

    /// <summary>
    /// Contract for entities capable of emitting audible noise events into the GameEventBus.
    /// </summary>
    public interface INoiseEmitter
    {
        int EmitterEntityId { get; }
        void EmitNoise(NoiseCategory category, float radius, float intensity, bool isInsideVent = false);
    }
}
