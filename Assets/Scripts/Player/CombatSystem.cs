using System.Collections.Generic;
using NLTB.Core;
using NLTB.Core.Data;
using NLTB.Core.Enums;
using NLTB.Core.Events;
using NLTB.Core.Interfaces;
using UnityEngine;

namespace NLTB.Player
{
    /// <summary>
    /// Executes WeaponData-driven Light/Heavy melee sweeps and hitscan firearm discharges.
    /// Resolves localized <see cref="ILimbHitbox"/> strikes, <see cref="IBarricadeable"/> breaches,
    /// and emits Hitstop, Directional Camera Shake, Noise, and Impact events through <see cref="GameEventBus"/>.
    /// </summary>
    [RequireComponent(typeof(PlayerInputHandler))]
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(WeaponController))]
    public sealed class CombatSystem : MonoBehaviour
    {
        private enum CombatPhase
        {
            Idle = 0,
            Windup = 1,
            Active = 2,
            Recovery = 3
        }

        [Header("Hit Detection")]
        [SerializeField] private LayerMask hitLayerMask = ~0;
        [SerializeField] private bool drawBulletTracers = true;
        [Min(0.01f)] [SerializeField] private float tracerDurationSeconds = 0.055f;

        private const int HitBufferCapacity = 24;

        private PlayerInputHandler _input;
        private PlayerController _playerController;
        private WeaponController _weaponController;

        private readonly RaycastHit[] _hitBuffer = new RaycastHit[HitBufferCapacity];
        private readonly HashSet<int> _hitEntitiesThisSwing = new HashSet<int>();

        private CombatPhase _phase = CombatPhase.Idle;
        private float _phaseTimer;
        private WeaponData _committedWeapon;
        private AttackType _committedAttackType;
        private WeaponAttackProfile _committedProfile;
        private bool _hasFiredFirearmThisCycle;

        private LineRenderer _tracerRenderer;
        private float _tracerRemainingTime;

        private void Awake()
        {
            _input = GetComponent<PlayerInputHandler>();
            _playerController = GetComponent<PlayerController>();
            _weaponController = GetComponent<WeaponController>();

            if (drawBulletTracers)
            {
                SetupTracerRenderer();
            }
        }

        private void Update()
        {
            UpdateTracer(Time.unscaledDeltaTime);

            if (_input.ConsumeBufferedReload() && _phase == CombatPhase.Idle)
            {
                _weaponController.TryReload();
            }

            if (_phase == CombatPhase.Idle)
            {
                if (_input.ConsumeBufferedAttack(out AttackType requestedAttack))
                {
                    TryStartAttack(requestedAttack);
                }

                return;
            }

            AdvanceCombatStateMachine(Time.deltaTime);
        }

        private void TryStartAttack(AttackType attackType)
        {
            WeaponData weapon = _weaponController.ActiveWeapon;
            if (weapon == null)
            {
                return;
            }

            WeaponAttackProfile profile = weapon.GetAttackProfile(attackType);

            if (weapon.UsesAmmo)
            {
                if (!_weaponController.CanFireCurrentWeapon())
                {
                    // Dry fire feedback
                    GameEventBus.Publish(new CameraShakeRequestedEvent(Vector3.back, 0.06f, 0.06f));
                    _playerController.EmitNoise(NoiseCategory.MeleeSwing, 2.5f, 0.15f);
                    return;
                }
            }
            else if (!_playerController.TryConsumeStamina(profile.StaminaCost))
            {
                return;
            }

            _committedWeapon = weapon;
            _committedAttackType = attackType;
            _committedProfile = profile;
            _hitEntitiesThisSwing.Clear();
            _hasFiredFirearmThisCycle = false;

            _weaponController.PlayAttackAnimation(attackType, profile.TotalCycleSeconds);

            if (profile.WindupSeconds > 0.001f)
            {
                _phase = CombatPhase.Windup;
                _phaseTimer = profile.WindupSeconds;
            }
            else
            {
                EnterActivePhase();
            }
        }

        private void AdvanceCombatStateMachine(float dt)
        {
            _phaseTimer -= dt;

            if (_phase == CombatPhase.Windup)
            {
                if (_phaseTimer <= 0f)
                {
                    EnterActivePhase();
                }
            }
            else if (_phase == CombatPhase.Active)
            {
                if (_committedWeapon.Category == WeaponCategory.Firearm)
                {
                    if (!_hasFiredFirearmThisCycle)
                    {
                        _hasFiredFirearmThisCycle = true;
                        ExecuteFirearmShot();
                    }
                }
                else
                {
                    ExecuteMeleeSweep();
                }

                if (_phaseTimer <= 0f)
                {
                    _phase = CombatPhase.Recovery;
                    _phaseTimer = _committedProfile.RecoverySeconds;
                }
            }
            else if (_phase == CombatPhase.Recovery)
            {
                if (_phaseTimer <= 0f)
                {
                    _phase = CombatPhase.Idle;
                    _committedWeapon = null;
                }
            }
        }

        private void EnterActivePhase()
        {
            _phase = CombatPhase.Active;
            _phaseTimer = _committedProfile.ActiveWindowSeconds;

            Transform cam = _playerController.CameraTransform;
            Vector3 origin = cam != null ? cam.position : transform.position + Vector3.up * 1.5f;
            Vector3 dir = cam != null ? cam.forward : transform.forward;

            if (_committedWeapon.Category == WeaponCategory.Firearm)
            {
                _hasFiredFirearmThisCycle = true;
                ExecuteFirearmShot();
            }
            else
            {
                GameEventBus.Publish(new PlayerAttackPerformedEvent(
                    _committedWeapon.WeaponId,
                    _committedWeapon.Category,
                    _committedAttackType,
                    origin,
                    dir,
                    _weaponController.CurrentMagazineAmmo));

                _playerController.EmitNoise(
                    NoiseCategory.MeleeSwing,
                    _committedProfile.NoiseRadius,
                    _committedAttackType == AttackType.Heavy ? 0.65f : 0.35f);

                ExecuteMeleeSweep();
            }
        }

        private void ExecuteMeleeSweep()
        {
            Transform cam = _playerController.CameraTransform;
            Vector3 origin = cam != null ? cam.position : transform.position + Vector3.up * 1.5f;
            Vector3 direction = cam != null ? cam.forward : transform.forward;

            int hitCount = Physics.SphereCastNonAlloc(
                origin,
                _committedProfile.HitRadius,
                direction,
                _hitBuffer,
                _committedProfile.Range,
                hitLayerMask,
                QueryTriggerInteraction.Ignore);

            if (hitCount <= 0)
            {
                return;
            }

            SortHitsByDistance(hitCount);

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _hitBuffer[i];
                if (IsSelfCollider(hit.collider))
                {
                    continue;
                }

                if (TryResolveAnatomicalHit(hit, direction))
                {
                    return;
                }

                if (TryResolveBarricadeHit(hit, direction))
                {
                    return;
                }

                if (TryResolveDamageablePropHit(hit, direction))
                {
                    return;
                }

                // Static world impact (only once per swing)
                if (_hitEntitiesThisSwing.Add(hit.collider.GetInstanceID()))
                {
                    PublishWorldImpact(hit.point, hit.normal, direction, false, LimbType.Torso, _committedProfile.PhysicsImpulseForce * 0.35f);
                    GameEventBus.Publish(new CameraShakeRequestedEvent(-direction, _committedProfile.CameraShakeIntensity * 0.45f, _committedProfile.CameraShakeDuration * 0.6f));
                    _weaponController.PlayImpactKick(0.4f);
                }

                return;
            }
        }

        private void ExecuteFirearmShot()
        {
            if (!_weaponController.TryConsumeAmmo(1))
            {
                return;
            }

            Transform cam = _playerController.CameraTransform;
            Vector3 origin = cam != null ? cam.position : transform.position + Vector3.up * 1.5f;
            Vector3 forward = cam != null ? cam.forward : transform.forward;
            Vector3 direction = ApplySpread(forward, _committedWeapon.SpreadAngleDegrees);

            GameEventBus.Publish(new PlayerAttackPerformedEvent(
                _committedWeapon.WeaponId,
                _committedWeapon.Category,
                _committedAttackType,
                origin,
                direction,
                _weaponController.CurrentMagazineAmmo));

            // Loud gunshot noise for AI perception & F3 telemetry
            _playerController.EmitNoise(
                NoiseCategory.Gunshot,
                Mathf.Max(_committedWeapon.GunshotNoiseRadius, _committedProfile.NoiseRadius),
                1.0f);

            // Firearm recoil camera kick
            Vector3 recoilKick = (-forward * 0.7f + Vector3.up * 0.7f).normalized;
            GameEventBus.Publish(new CameraShakeRequestedEvent(
                recoilKick,
                _committedProfile.CameraShakeIntensity,
                _committedProfile.CameraShakeDuration));

            Vector3 tracerStart = origin + (cam != null ? cam.right * 0.14f - cam.up * 0.10f + cam.forward * 0.4f : Vector3.zero);
            Vector3 tracerEnd = origin + direction * _committedProfile.Range;

            int hitCount = Physics.RaycastNonAlloc(
                origin,
                direction,
                _hitBuffer,
                _committedProfile.Range,
                hitLayerMask,
                QueryTriggerInteraction.Ignore);

            if (hitCount > 0)
            {
                SortHitsByDistance(hitCount);

                for (int i = 0; i < hitCount; i++)
                {
                    RaycastHit hit = _hitBuffer[i];
                    if (IsSelfCollider(hit.collider))
                    {
                        continue;
                    }

                    tracerEnd = hit.point;

                    if (TryResolveAnatomicalHit(hit, direction))
                    {
                        break;
                    }

                    if (TryResolveBarricadeHit(hit, direction))
                    {
                        break;
                    }

                    if (TryResolveDamageablePropHit(hit, direction))
                    {
                        break;
                    }

                    PublishWorldImpact(hit.point, hit.normal, direction, false, LimbType.Torso, _committedProfile.PhysicsImpulseForce * 0.5f);
                    break;
                }
            }

            ShowTracer(tracerStart, tracerEnd);
        }

        private bool TryResolveAnatomicalHit(in RaycastHit hit, Vector3 direction)
        {
            ILimbHitbox hitbox = hit.collider.GetComponent<ILimbHitbox>() ?? hit.collider.GetComponentInParent<ILimbHitbox>();
            if (hitbox == null)
            {
                return false;
            }

            if (!_hitEntitiesThisSwing.Add(hitbox.OwnerEntityId))
            {
                return true;
            }

            bool isStealthHit = _playerController.IsCrouching && _committedWeapon.Category == WeaponCategory.BladedLight;
            DamageInfo damageInfo = _committedWeapon.CreateDamageInfo(
                _playerController.EmitterEntityId,
                hitbox.Limb,
                _committedAttackType,
                hit.point,
                hit.normal,
                direction,
                isStealthHit);

            DamageResult result = hitbox.ApplyLimbDamage(in damageInfo);
            if (!result.WasApplied)
            {
                return true;
            }

            PublishWorldImpact(hit.point, hit.normal, direction, true, hitbox.Limb, _committedProfile.PhysicsImpulseForce);

            float hitstopMultiplier = 1f;
            float shakeMultiplier = 1f;
            if (result.CausedIncapacitation || result.CausedCripple || result.IsBrutalTrauma)
            {
                hitstopMultiplier = 1.45f;
                shakeMultiplier = 1.35f;
            }

            if (_committedProfile.HitstopSeconds > 0.001f)
            {
                GameEventBus.Publish(new HitstopRequestedEvent(_committedProfile.HitstopSeconds * hitstopMultiplier, 0.035f));
            }

            GameEventBus.Publish(new CameraShakeRequestedEvent(
                direction,
                _committedProfile.CameraShakeIntensity * shakeMultiplier,
                _committedProfile.CameraShakeDuration * shakeMultiplier));

            _weaponController.PlayImpactKick(shakeMultiplier);
            return true;
        }

        private bool TryResolveBarricadeHit(in RaycastHit hit, Vector3 direction)
        {
            IBarricadeable barricade = hit.collider.GetComponent<IBarricadeable>() ?? hit.collider.GetComponentInParent<IBarricadeable>();
            if (barricade == null || !barricade.IsBarricaded)
            {
                return false;
            }

            if (!_hitEntitiesThisSwing.Add(barricade.BarricadeId))
            {
                return true;
            }

            float breachDamage = _committedWeapon.GetBarricadeDamage(_committedAttackType);
            if (breachDamage > 0f)
            {
                barricade.ApplyBreachDamage(breachDamage, _playerController.EmitterEntityId, hit.point, direction);
                _playerController.EmitNoise(NoiseCategory.BarricadeBreak, 16f, 0.85f);
                GameEventBus.Publish(new HitstopRequestedEvent(_committedProfile.HitstopSeconds * 1.15f, 0.04f));
                GameEventBus.Publish(new CameraShakeRequestedEvent(-direction, _committedProfile.CameraShakeIntensity * 1.1f, _committedProfile.CameraShakeDuration));
                _weaponController.PlayImpactKick(1.0f);
            }
            else
            {
                GameEventBus.Publish(new CameraShakeRequestedEvent(-direction, 0.1f, 0.08f));
                _weaponController.PlayImpactKick(0.35f);
            }

            PublishWorldImpact(hit.point, hit.normal, direction, false, LimbType.Torso, _committedProfile.PhysicsImpulseForce);
            return true;
        }

        private bool TryResolveDamageablePropHit(in RaycastHit hit, Vector3 direction)
        {
            IDamageable damageable = hit.collider.GetComponent<IDamageable>() ?? hit.collider.GetComponentInParent<IDamageable>();
            if (damageable == null)
            {
                return false;
            }

            if (!_hitEntitiesThisSwing.Add(damageable.EntityId))
            {
                return true;
            }

            DamageInfo damageInfo = _committedWeapon.CreateDamageInfo(
                _playerController.EmitterEntityId,
                LimbType.Torso,
                _committedAttackType,
                hit.point,
                hit.normal,
                direction,
                false);

            damageable.ApplyDamage(in damageInfo);
            PublishWorldImpact(hit.point, hit.normal, direction, false, LimbType.Torso, _committedProfile.PhysicsImpulseForce);
            GameEventBus.Publish(new CameraShakeRequestedEvent(-direction, _committedProfile.CameraShakeIntensity * 0.7f, _committedProfile.CameraShakeDuration));
            _weaponController.PlayImpactKick(0.65f);
            return true;
        }

        private void PublishWorldImpact(
            Vector3 point,
            Vector3 normal,
            Vector3 direction,
            bool hitAnatomical,
            LimbType limb,
            float impactForce)
        {
            GameEventBus.Publish(new WeaponImpactEvent(
                _committedWeapon.WeaponId,
                _committedWeapon.PrimaryDamageType,
                point,
                normal,
                direction,
                hitAnatomical,
                limb,
                impactForce));
        }

        private bool IsSelfCollider(Collider col)
        {
            return col == null || col.transform.root == transform.root;
        }

        private void SortHitsByDistance(int count)
        {
            for (int i = 1; i < count; i++)
            {
                RaycastHit key = _hitBuffer[i];
                int j = i - 1;
                while (j >= 0 && _hitBuffer[j].distance > key.distance)
                {
                    _hitBuffer[j + 1] = _hitBuffer[j];
                    j--;
                }

                _hitBuffer[j + 1] = key;
            }
        }

        private static Vector3 ApplySpread(Vector3 forward, float spreadDegrees)
        {
            if (spreadDegrees <= 0.001f)
            {
                return forward.normalized;
            }

            float yaw = Random.Range(-spreadDegrees, spreadDegrees);
            float pitch = Random.Range(-spreadDegrees, spreadDegrees);
            return (Quaternion.Euler(pitch, yaw, 0f) * forward).normalized;
        }

        private void SetupTracerRenderer()
        {
            GameObject tracerObj = new GameObject("BulletTracer");
            tracerObj.transform.SetParent(transform, false);
            _tracerRenderer = tracerObj.AddComponent<LineRenderer>();
            _tracerRenderer.positionCount = 2;
            _tracerRenderer.startWidth = 0.015f;
            _tracerRenderer.endWidth = 0.006f;
            _tracerRenderer.useWorldSpace = true;
            _tracerRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _tracerRenderer.receiveShadows = false;
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (unlit != null)
            {
                Material mat = new Material(unlit);
                mat.color = new Color(1f, 0.88f, 0.45f, 0.9f);
                _tracerRenderer.sharedMaterial = mat;
            }

            _tracerRenderer.enabled = false;
        }

        private void ShowTracer(Vector3 start, Vector3 end)
        {
            if (_tracerRenderer == null)
            {
                return;
            }

            _tracerRenderer.SetPosition(0, start);
            _tracerRenderer.SetPosition(1, end);
            _tracerRenderer.enabled = true;
            _tracerRemainingTime = tracerDurationSeconds;
        }

        private void UpdateTracer(float unscaledDt)
        {
            if (_tracerRenderer == null || !_tracerRenderer.enabled)
            {
                return;
            }

            _tracerRemainingTime -= unscaledDt;
            if (_tracerRemainingTime <= 0f)
            {
                _tracerRenderer.enabled = false;
            }
        }
    }
}
