using NLTB.Core;
using NLTB.Core.Data;
using NLTB.Core.Enums;
using NLTB.Core.Events;
using UnityEngine;

namespace NLTB.Player
{
    /// <summary>
    /// Manages the player's ScriptableObject-driven weapon arsenal (Kitchen Knife, Crowbar, Pistol),
    /// per-weapon ammo tracking, slot switching, and procedural first-person weapon viewmodel feedback.
    /// </summary>
    public sealed class WeaponController : MonoBehaviour
    {
        [Header("Arsenal (WeaponData ScriptableObjects)")]
        [SerializeField] private WeaponData[] weaponSlots = new WeaponData[0];
        [SerializeField] private Transform weaponSocket = null;
        [SerializeField] private int startingSlotIndex = 0;

        [Header("Procedural Viewmodel Feel")]
        [SerializeField] private Vector3 restLocalPosition = new Vector3(0.28f, -0.24f, 0.52f);
        [SerializeField] private float swayAmount = 0.015f;
        [SerializeField] private float bobFrequency = 9.5f;
        [SerializeField] private float bobAmplitude = 0.012f;
        [SerializeField] private float animationReturnSpeed = 12f;

        private PlayerInputHandler _input;
        private PlayerController _playerController;

        private int _activeSlotIndex = -1;
        private int[] _magazineAmmo = new int[0];
        private int[] _reserveAmmo = new int[0];

        private GameObject _activeViewModel;
        private Light _muzzleFlashLight;
        private float _muzzleFlashTimer;
        private float _bobTime;

        private Vector3 _proceduralOffset;
        private Vector3 _proceduralEulerOffset;
        private float _swingAnimTimer;
        private float _swingAnimDuration = 0.2f;
        private AttackType _currentSwingAnimType = AttackType.Light;
        private bool _isPlayingSwingAnim;

        public WeaponData ActiveWeapon =>
            _activeSlotIndex >= 0 && _activeSlotIndex < weaponSlots.Length
                ? weaponSlots[_activeSlotIndex]
                : null;

        public int ActiveSlotIndex => _activeSlotIndex;
        public int WeaponCount => weaponSlots != null ? weaponSlots.Length : 0;

        public int CurrentMagazineAmmo =>
            _activeSlotIndex >= 0 && _activeSlotIndex < _magazineAmmo.Length
                ? _magazineAmmo[_activeSlotIndex]
                : 0;

        public int CurrentReserveAmmo =>
            _activeSlotIndex >= 0 && _activeSlotIndex < _reserveAmmo.Length
                ? _reserveAmmo[_activeSlotIndex]
                : 0;

        private void Awake()
        {
            _input = GetComponent<PlayerInputHandler>();
            _playerController = GetComponent<PlayerController>();

            if (weaponSocket == null && _playerController != null && _playerController.CameraTransform != null)
            {
                GameObject socketObj = new GameObject("WeaponSocket");
                socketObj.transform.SetParent(_playerController.CameraTransform, false);
                weaponSocket = socketObj.transform;
            }

            InitializeAmmoPools();
        }

        private void Start()
        {
            if (weaponSlots != null && weaponSlots.Length > 0)
            {
                EquipSlot(Mathf.Clamp(startingSlotIndex, 0, weaponSlots.Length - 1), force: true);
            }
        }

        private void Update()
        {
            HandleWeaponSwitchInput();
            UpdateViewModelAnimation(Time.deltaTime);
        }

        /// <summary>
        /// Configures weapon slots programmatically (used by runtime setups or sandbox generator).
        /// </summary>
        public void SetWeaponSlots(WeaponData[] slots)
        {
            weaponSlots = slots ?? new WeaponData[0];
            InitializeAmmoPools();
            if (weaponSlots.Length > 0)
            {
                EquipSlot(0, force: true);
            }
        }

        public bool EquipSlot(int slotIndex, bool force = false)
        {
            if (weaponSlots == null || slotIndex < 0 || slotIndex >= weaponSlots.Length)
            {
                return false;
            }

            if (weaponSlots[slotIndex] == null)
            {
                return false;
            }

            if (!force && slotIndex == _activeSlotIndex)
            {
                return false;
            }

            _activeSlotIndex = slotIndex;
            _isPlayingSwingAnim = false;
            _proceduralOffset = new Vector3(0f, -0.18f, -0.06f);
            _proceduralEulerOffset = new Vector3(28f, 0f, 0f);

            RebuildViewModel(weaponSlots[_activeSlotIndex]);
            PublishEquippedState();
            return true;
        }

        public bool CanFireCurrentWeapon()
        {
            WeaponData weapon = ActiveWeapon;
            if (weapon == null)
            {
                return false;
            }

            return !weapon.UsesAmmo || CurrentMagazineAmmo > 0;
        }

        public bool TryConsumeAmmo(int amount = 1)
        {
            WeaponData weapon = ActiveWeapon;
            if (weapon == null || !weapon.UsesAmmo)
            {
                return true;
            }

            if (_magazineAmmo[_activeSlotIndex] < amount)
            {
                return false;
            }

            _magazineAmmo[_activeSlotIndex] -= amount;
            PublishEquippedState();
            return true;
        }

        public bool TryReload()
        {
            WeaponData weapon = ActiveWeapon;
            if (weapon == null || !weapon.UsesAmmo)
            {
                return false;
            }

            int needed = weapon.MagazineCapacity - _magazineAmmo[_activeSlotIndex];
            if (needed <= 0 || _reserveAmmo[_activeSlotIndex] <= 0)
            {
                return false;
            }

            int loaded = Mathf.Min(needed, _reserveAmmo[_activeSlotIndex]);
            _magazineAmmo[_activeSlotIndex] += loaded;
            _reserveAmmo[_activeSlotIndex] -= loaded;

            _proceduralOffset += new Vector3(0f, -0.14f, -0.04f);
            _proceduralEulerOffset += new Vector3(32f, -15f, 12f);
            PublishEquippedState();
            return true;
        }

        /// <summary>
        /// Triggers procedural swing/recoil feedback on the active viewmodel.
        /// </summary>
        public void PlayAttackAnimation(AttackType attackType, float durationSeconds)
        {
            WeaponData weapon = ActiveWeapon;
            if (weapon == null)
            {
                return;
            }

            if (weapon.Category == WeaponCategory.Firearm)
            {
                _proceduralOffset += new Vector3(0f, 0.03f, -0.11f);
                _proceduralEulerOffset += new Vector3(-22f, Random.Range(-3f, 3f), Random.Range(-4f, 4f));
                TriggerMuzzleFlash();
                return;
            }

            _isPlayingSwingAnim = true;
            _currentSwingAnimType = attackType;
            _swingAnimDuration = Mathf.Max(0.12f, durationSeconds);
            _swingAnimTimer = 0f;
        }

        /// <summary>
        /// Triggers a crisp recoil jolt when a melee weapon connects with bone, flesh, or a barricade.
        /// </summary>
        public void PlayImpactKick(float intensity)
        {
            _proceduralOffset += new Vector3(0f, -0.02f, -0.06f * Mathf.Clamp01(intensity));
            _proceduralEulerOffset += new Vector3(-8f * intensity, 0f, Random.Range(-6f, 6f) * intensity);
        }

        private void InitializeAmmoPools()
        {
            int count = weaponSlots != null ? weaponSlots.Length : 0;
            _magazineAmmo = new int[count];
            _reserveAmmo = new int[count];

            for (int i = 0; i < count; i++)
            {
                WeaponData data = weaponSlots[i];
                if (data != null && data.UsesAmmo)
                {
                    _magazineAmmo[i] = data.StartingAmmo > 0 ? data.StartingAmmo : data.MagazineCapacity;
                    _reserveAmmo[i] = data.MaxReserveAmmo;
                }
            }
        }

        private void HandleWeaponSwitchInput()
        {
            if (_input == null || weaponSlots == null || weaponSlots.Length == 0)
            {
                return;
            }

            if (_input.ConsumeWeaponSlotRequest(out int requestedSlot))
            {
                EquipSlot(requestedSlot);
            }

            int cycleDelta = _input.ConsumeWeaponCycleDelta();
            if (cycleDelta != 0 && weaponSlots.Length > 1)
            {
                int next = (_activeSlotIndex + cycleDelta + weaponSlots.Length) % weaponSlots.Length;
                EquipSlot(next);
            }
        }

        private void UpdateViewModelAnimation(float dt)
        {
            if (weaponSocket == null)
            {
                return;
            }

            if (_muzzleFlashLight != null && _muzzleFlashTimer > 0f)
            {
                _muzzleFlashTimer -= Time.unscaledDeltaTime;
                if (_muzzleFlashTimer <= 0f)
                {
                    _muzzleFlashLight.enabled = false;
                }
            }

            Vector2 look = _input != null ? _input.LookInput : Vector2.zero;
            Vector3 sway = new Vector3(
                Mathf.Clamp(-look.x * 0.001f, -swayAmount, swayAmount),
                Mathf.Clamp(-look.y * 0.001f, -swayAmount, swayAmount),
                0f);

            float speedFactor = _playerController != null && _playerController.IsGrounded
                ? _playerController.NormalizedHorizontalSpeed
                : 0f;

            Vector3 bob = Vector3.zero;
            if (speedFactor > 0.08f)
            {
                _bobTime += dt * bobFrequency * (0.7f + speedFactor * 0.7f);
                bob.x = Mathf.Cos(_bobTime * 0.5f) * bobAmplitude * speedFactor;
                bob.y = Mathf.Abs(Mathf.Sin(_bobTime)) * -bobAmplitude * speedFactor;
            }

            Vector3 swingPos = Vector3.zero;
            Vector3 swingEuler = Vector3.zero;
            if (_isPlayingSwingAnim)
            {
                _swingAnimTimer += dt;
                float t = Mathf.Clamp01(_swingAnimTimer / _swingAnimDuration);
                if (t >= 1f)
                {
                    _isPlayingSwingAnim = false;
                }
                else if (_currentSwingAnimType == AttackType.Heavy)
                {
                    if (t < 0.35f)
                    {
                        float p = t / 0.35f;
                        swingPos = Vector3.Lerp(Vector3.zero, new Vector3(0.08f, 0.16f, -0.10f), p);
                        swingEuler = Vector3.Lerp(Vector3.zero, new Vector3(-55f, 18f, -20f), p);
                    }
                    else
                    {
                        float p = (t - 0.35f) / 0.65f;
                        float curve = Mathf.Sin(p * Mathf.PI);
                        swingPos = new Vector3(-0.14f * curve, -0.18f * curve, 0.22f * curve);
                        swingEuler = new Vector3(68f * curve, -34f * curve, 26f * curve);
                    }
                }
                else
                {
                    float curve = Mathf.Sin(t * Mathf.PI);
                    swingPos = new Vector3(-0.18f * curve, -0.05f * curve, 0.18f * curve);
                    swingEuler = new Vector3(24f * curve, -52f * curve, 38f * curve);
                }
            }

            float lerpStep = Mathf.Clamp01(dt * animationReturnSpeed);
            _proceduralOffset = Vector3.Lerp(_proceduralOffset, Vector3.zero, lerpStep);
            _proceduralEulerOffset = Vector3.Lerp(_proceduralEulerOffset, Vector3.zero, lerpStep);

            weaponSocket.localPosition = Vector3.Lerp(
                weaponSocket.localPosition,
                restLocalPosition + sway + bob + _proceduralOffset + swingPos,
                Mathf.Clamp01(dt * 24f));

            weaponSocket.localRotation = Quaternion.Slerp(
                weaponSocket.localRotation,
                Quaternion.Euler(_proceduralEulerOffset + swingEuler),
                Mathf.Clamp01(dt * 24f));
        }

        private void RebuildViewModel(WeaponData weapon)
        {
            if (_activeViewModel != null)
            {
                Destroy(_activeViewModel);
                _activeViewModel = null;
                _muzzleFlashLight = null;
            }

            if (weaponSocket == null || weapon == null)
            {
                return;
            }

            if (weapon.ViewModelPrefab != null)
            {
                _activeViewModel = Instantiate(weapon.ViewModelPrefab, weaponSocket);
                _activeViewModel.transform.localPosition = Vector3.zero;
                _activeViewModel.transform.localRotation = Quaternion.identity;
                DisableCollidersRecursive(_activeViewModel);
                return;
            }

            _activeViewModel = BuildProceduralGreyboxViewModel(weapon, weaponSocket);
        }

        private GameObject BuildProceduralGreyboxViewModel(WeaponData weapon, Transform parent)
        {
            GameObject root = new GameObject($"ViewModel_{weapon.WeaponId}");
            root.transform.SetParent(parent, false);

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material darkMetal = CreateTempMat(litShader, new Color(0.14f, 0.15f, 0.17f));
            Material brightSteel = CreateTempMat(litShader, new Color(0.72f, 0.75f, 0.78f));
            Material crimsonAccent = CreateTempMat(litShader, new Color(0.55f, 0.11f, 0.11f));

            switch (weapon.Category)
            {
                case WeaponCategory.BladedLight:
                    AddPart(root.transform, "Handle", PrimitiveType.Cube, new Vector3(0f, -0.04f, 0f), new Vector3(0.032f, 0.13f, 0.038f), Vector3.zero, darkMetal);
                    AddPart(root.transform, "Guard", PrimitiveType.Cube, new Vector3(0f, 0.03f, 0.01f), new Vector3(0.055f, 0.014f, 0.06f), Vector3.zero, brightSteel);
                    AddPart(root.transform, "Blade", PrimitiveType.Cube, new Vector3(0f, 0.15f, 0.012f), new Vector3(0.008f, 0.24f, 0.042f), new Vector3(6f, 0f, 0f), brightSteel);
                    root.transform.localRotation = Quaternion.Euler(22f, -10f, 8f);
                    break;

                case WeaponCategory.HeavyMelee:
                    AddPart(root.transform, "Shaft", PrimitiveType.Cube, new Vector3(0f, 0.12f, 0f), new Vector3(0.035f, 0.56f, 0.035f), Vector3.zero, crimsonAccent);
                    AddPart(root.transform, "HookTop", PrimitiveType.Cube, new Vector3(0f, 0.41f, 0.07f), new Vector3(0.04f, 0.042f, 0.16f), new Vector3(18f, 0f, 0f), brightSteel);
                    AddPart(root.transform, "ClawTip", PrimitiveType.Cube, new Vector3(0f, 0.37f, 0.14f), new Vector3(0.048f, 0.075f, 0.025f), new Vector3(-20f, 0f, 0f), brightSteel);
                    root.transform.localRotation = Quaternion.Euler(14f, -14f, 6f);
                    break;

                case WeaponCategory.Firearm:
                    AddPart(root.transform, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.06f, -0.05f), new Vector3(0.04f, 0.13f, 0.055f), new Vector3(-16f, 0f, 0f), darkMetal);
                    AddPart(root.transform, "Slide", PrimitiveType.Cube, new Vector3(0f, 0.025f, 0.05f), new Vector3(0.044f, 0.055f, 0.24f), Vector3.zero, brightSteel);
                    AddPart(root.transform, "Barrel", PrimitiveType.Cylinder, new Vector3(0f, 0.025f, 0.17f), new Vector3(0.018f, 0.035f, 0.018f), new Vector3(90f, 0f, 0f), darkMetal);

                    GameObject flashObj = new GameObject("MuzzleFlashLight");
                    flashObj.transform.SetParent(root.transform, false);
                    flashObj.transform.localPosition = new Vector3(0f, 0.03f, 0.24f);
                    _muzzleFlashLight = flashObj.AddComponent<Light>();
                    _muzzleFlashLight.type = LightType.Point;
                    _muzzleFlashLight.color = new Color(1f, 0.72f, 0.35f);
                    _muzzleFlashLight.intensity = 6f;
                    _muzzleFlashLight.range = 6f;
                    _muzzleFlashLight.enabled = false;
                    break;

                default:
                    AddPart(root.transform, "WeaponBody", PrimitiveType.Cube, Vector3.zero, new Vector3(0.05f, 0.35f, 0.05f), Vector3.zero, darkMetal);
                    break;
            }

            return root;
        }

        private static void AddPart(
            Transform parent,
            string partName,
            PrimitiveType primitive,
            Vector3 localPos,
            Vector3 localScale,
            Vector3 localEuler,
            Material material)
        {
            GameObject part = GameObject.CreatePrimitive(primitive);
            part.name = partName;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = localScale;
            part.transform.localRotation = Quaternion.Euler(localEuler);

            Collider col = part.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            Renderer renderer = part.GetComponent<Renderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private static Material CreateTempMat(Shader shader, Color color)
        {
            if (shader == null)
            {
                return null;
            }

            Material mat = new Material(shader);
            mat.color = color;
            return mat;
        }

        private static void DisableCollidersRecursive(GameObject root)
        {
            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
            }
        }

        private void TriggerMuzzleFlash()
        {
            if (_muzzleFlashLight != null)
            {
                _muzzleFlashLight.enabled = true;
                _muzzleFlashTimer = 0.045f;
            }
        }

        private void PublishEquippedState()
        {
            WeaponData weapon = ActiveWeapon;
            if (weapon == null)
            {
                return;
            }

            GameEventBus.Publish(new PlayerWeaponEquippedEvent(
                weapon.WeaponId,
                weapon.DisplayName,
                weapon.Category,
                _activeSlotIndex,
                CurrentMagazineAmmo,
                CurrentReserveAmmo));
        }
    }
}
