using NLTB.Core.Enums;
using UnityEngine;

namespace NLTB.Core.Events
{
    /// <summary>
    /// Published when the player equips or switches to a weapon slot.
    /// </summary>
    public readonly struct PlayerWeaponEquippedEvent : IGameEvent
    {
        public readonly string WeaponId;
        public readonly string DisplayName;
        public readonly WeaponCategory Category;
        public readonly int SlotIndex;
        public readonly int CurrentAmmo;
        public readonly int ReserveAmmo;

        public PlayerWeaponEquippedEvent(
            string weaponId,
            string displayName,
            WeaponCategory category,
            int slotIndex,
            int currentAmmo,
            int reserveAmmo)
        {
            WeaponId = weaponId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Category = category;
            SlotIndex = slotIndex;
            CurrentAmmo = currentAmmo;
            ReserveAmmo = reserveAmmo;
        }
    }

    /// <summary>
    /// Published when the player executes a light, heavy, or stealth attack.
    /// </summary>
    public readonly struct PlayerAttackPerformedEvent : IGameEvent
    {
        public readonly string WeaponId;
        public readonly WeaponCategory Category;
        public readonly AttackType AttackType;
        public readonly Vector3 Origin;
        public readonly Vector3 Direction;
        public readonly int RemainingAmmo;

        public PlayerAttackPerformedEvent(
            string weaponId,
            WeaponCategory category,
            AttackType attackType,
            Vector3 origin,
            Vector3 direction,
            int remainingAmmo)
        {
            WeaponId = weaponId ?? string.Empty;
            Category = category;
            AttackType = attackType;
            Origin = origin;
            Direction = direction;
            RemainingAmmo = remainingAmmo;
        }
    }

    /// <summary>
    /// Published when any weapon connects with flesh, wood, metal, or concrete.
    /// Consumed by Audio, VFX, and Gore systems.
    /// </summary>
    public readonly struct WeaponImpactEvent : IGameEvent
    {
        public readonly string WeaponId;
        public readonly DamageType DamageType;
        public readonly Vector3 HitPoint;
        public readonly Vector3 HitNormal;
        public readonly Vector3 HitDirection;
        public readonly bool HitAnatomicalTarget;
        public readonly LimbType HitLimb;
        public readonly float ImpactForce;

        public WeaponImpactEvent(
            string weaponId,
            DamageType damageType,
            Vector3 hitPoint,
            Vector3 hitNormal,
            Vector3 hitDirection,
            bool hitAnatomicalTarget,
            LimbType hitLimb,
            float impactForce)
        {
            WeaponId = weaponId ?? string.Empty;
            DamageType = damageType;
            HitPoint = hitPoint;
            HitNormal = hitNormal;
            HitDirection = hitDirection;
            HitAnatomicalTarget = hitAnatomicalTarget;
            HitLimb = hitLimb;
            ImpactForce = impactForce;
        }
    }

    /// <summary>
    /// Published when the player's stamina changes materially (sprint, attack, vault, mantle).
    /// </summary>
    public readonly struct PlayerStaminaChangedEvent : IGameEvent
    {
        public readonly float CurrentStamina;
        public readonly float MaxStamina;
        public readonly bool IsExhausted;

        public PlayerStaminaChangedEvent(float currentStamina, float maxStamina, bool isExhausted)
        {
            CurrentStamina = currentStamina;
            MaxStamina = maxStamina;
            IsExhausted = isExhausted;
        }
    }

    /// <summary>
    /// Published when the player enters or exits tactical parkour states (Vaulting, Mantling, VentCrawling, etc.).
    /// </summary>
    public readonly struct PlayerTraversalStateChangedEvent : IGameEvent
    {
        public readonly TraversalState PreviousState;
        public readonly TraversalState NewState;
        public readonly Vector3 WorldPosition;
        public readonly bool IsInsideVent;

        public PlayerTraversalStateChangedEvent(
            TraversalState previousState,
            TraversalState newState,
            Vector3 worldPosition,
            bool isInsideVent)
        {
            PreviousState = previousState;
            NewState = newState;
            WorldPosition = worldPosition;
            IsInsideVent = isInsideVent;
        }
    }

    /// <summary>
    /// Published when player health changes (e.g., from a fighting-back NPC).
    /// </summary>
    public readonly struct PlayerHealthChangedEvent : IGameEvent
    {
        public readonly float CurrentHealth;
        public readonly float MaxHealth;
        public readonly float Delta;

        public PlayerHealthChangedEvent(float currentHealth, float maxHealth, float delta)
        {
            CurrentHealth = currentHealth;
            MaxHealth = maxHealth;
            Delta = delta;
        }
    }

    /// <summary>
    /// Requests a frame-accurate hitstop freeze/slowdown for visceral impact feel.
    /// </summary>
    public readonly struct HitstopRequestedEvent : IGameEvent
    {
        public readonly float DurationSeconds;
        public readonly float TargetTimeScale;

        public HitstopRequestedEvent(float durationSeconds, float targetTimeScale = 0.04f)
        {
            DurationSeconds = durationSeconds;
            TargetTimeScale = targetTimeScale;
        }
    }

    /// <summary>
    /// Requests a directional camera shake impulse on weapon strikes, gunshots, or heavy impacts.
    /// </summary>
    public readonly struct CameraShakeRequestedEvent : IGameEvent
    {
        public readonly Vector3 Direction;
        public readonly float Intensity;
        public readonly float DurationSeconds;

        public CameraShakeRequestedEvent(Vector3 direction, float intensity, float durationSeconds)
        {
            Direction = direction;
            Intensity = intensity;
            DurationSeconds = durationSeconds;
        }
    }
}
