using NLTB.Core;
using NLTB.Core.Enums;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NLTB.Player
{
    /// <summary>
    /// New Input System reader with input buffering for Jump, Light/Heavy Attacks, Reload, and Weapon Switching.
    /// Consumes NLTBInputActions.inputactions when assigned, or constructs matching fallback actions at runtime.
    /// Zero legacy UnityEngine.Input usage.
    /// </summary>
    public sealed class PlayerInputHandler : MonoBehaviour
    {
        [Header("Input Action Asset")]
        [SerializeField] private InputActionAsset inputActionsAsset = null;

        [Header("Input Buffering")]
        [Min(0.02f)]
        [SerializeField] private float inputBufferWindowSeconds = 0.16f;
        [SerializeField] private bool lockCursorOnStart = true;

        private InputActionMap _runtimeFallbackPlayerMap;
        private InputActionMap _runtimeFallbackUiMap;

        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _sprintAction;
        private InputAction _crouchAction;
        private InputAction _jumpAction;
        private InputAction _lightAttackAction;
        private InputAction _heavyAttackAction;
        private InputAction _interactAction;
        private InputAction _reloadAction;
        private InputAction _slot1Action;
        private InputAction _slot2Action;
        private InputAction _slot3Action;
        private InputAction _slot4Action;
        private InputAction _weaponCycleAction;
        private InputAction _pauseAction;
        private InputAction _toggleDebugAction;

        private float _jumpBufferExpireTime = -1f;
        private float _attackBufferExpireTime = -1f;
        private AttackType _bufferedAttackType = AttackType.Light;
        private float _reloadBufferExpireTime = -1f;
        private bool _interactQueued;
        private int _requestedWeaponSlot = -1;
        private int _queuedWeaponCycleDelta;
        private bool _isCursorLocked;

        public Vector2 MoveInput { get; private set; }
        public Vector2 LookInput { get; private set; }
        public bool IsSprintHeld { get; private set; }
        public bool IsCrouchHeld { get; private set; }
        public bool IsCursorLocked => _isCursorLocked;

        private void Awake()
        {
            BindActions();
        }

        private void OnEnable()
        {
            EnableActions(true);
            RegisterCallbacks(true);
        }

        private void Start()
        {
            if (lockCursorOnStart)
            {
                SetCursorLocked(true);
            }
        }

        private void OnDisable()
        {
            RegisterCallbacks(false);
            EnableActions(false);
        }

        private void OnDestroy()
        {
            _runtimeFallbackPlayerMap?.Dispose();
            _runtimeFallbackUiMap?.Dispose();
        }

        private void Update()
        {
            if (!_isCursorLocked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                SetCursorLocked(true);
            }

            if (_moveAction != null)
            {
                MoveInput = _moveAction.ReadValue<Vector2>();
            }

            if (_lookAction != null)
            {
                LookInput = _isCursorLocked ? _lookAction.ReadValue<Vector2>() : Vector2.zero;
            }

            IsSprintHeld = _sprintAction != null && _sprintAction.IsPressed();
            IsCrouchHeld = _crouchAction != null && _crouchAction.IsPressed();

            if (_weaponCycleAction != null)
            {
                float scroll = _weaponCycleAction.ReadValue<float>();
                if (scroll > 0.1f)
                {
                    _queuedWeaponCycleDelta = 1;
                }
                else if (scroll < -0.1f)
                {
                    _queuedWeaponCycleDelta = -1;
                }
            }
        }

        public bool HasBufferedJump()
        {
            return Time.unscaledTime <= _jumpBufferExpireTime;
        }

        public bool ConsumeBufferedJump()
        {
            if (!HasBufferedJump())
            {
                return false;
            }

            _jumpBufferExpireTime = -1f;
            return true;
        }

        public bool ConsumeBufferedAttack(out AttackType attackType)
        {
            if (Time.unscaledTime <= _attackBufferExpireTime)
            {
                attackType = _bufferedAttackType;
                _attackBufferExpireTime = -1f;
                return true;
            }

            attackType = AttackType.Light;
            return false;
        }

        public bool ConsumeBufferedReload()
        {
            if (Time.unscaledTime <= _reloadBufferExpireTime)
            {
                _reloadBufferExpireTime = -1f;
                return true;
            }

            return false;
        }

        public bool ConsumeInteractPressed()
        {
            if (!_interactQueued)
            {
                return false;
            }

            _interactQueued = false;
            return true;
        }

        public bool ConsumeWeaponSlotRequest(out int slotIndex)
        {
            if (_requestedWeaponSlot >= 0)
            {
                slotIndex = _requestedWeaponSlot;
                _requestedWeaponSlot = -1;
                return true;
            }

            slotIndex = -1;
            return false;
        }

        public int ConsumeWeaponCycleDelta()
        {
            int delta = _queuedWeaponCycleDelta;
            _queuedWeaponCycleDelta = 0;
            return delta;
        }

        public void SetCursorLocked(bool locked)
        {
            _isCursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void BindActions()
        {
            if (inputActionsAsset != null)
            {
                InputActionMap playerMap = inputActionsAsset.FindActionMap("Player", false);
                InputActionMap uiMap = inputActionsAsset.FindActionMap("UI", false);

                if (playerMap != null)
                {
                    _moveAction = playerMap.FindAction("Move", false);
                    _lookAction = playerMap.FindAction("Look", false);
                    _sprintAction = playerMap.FindAction("Sprint", false);
                    _crouchAction = playerMap.FindAction("Crouch", false);
                    _jumpAction = playerMap.FindAction("JumpVaultMantle", false);
                    _lightAttackAction = playerMap.FindAction("LightAttack", false);
                    _heavyAttackAction = playerMap.FindAction("HeavyAttack", false);
                    _interactAction = playerMap.FindAction("Interact", false);
                    _reloadAction = playerMap.FindAction("Reload", false);
                    _slot1Action = playerMap.FindAction("WeaponSlot1", false);
                    _slot2Action = playerMap.FindAction("WeaponSlot2", false);
                    _slot3Action = playerMap.FindAction("WeaponSlot3", false);
                    _slot4Action = playerMap.FindAction("WeaponSlot4", false);
                    _weaponCycleAction = playerMap.FindAction("WeaponCycle", false);
                }

                if (uiMap != null)
                {
                    _pauseAction = uiMap.FindAction("Pause", false);
                    _toggleDebugAction = uiMap.FindAction("ToggleDebugOverlay", false);
                }
            }

            if (_moveAction == null)
            {
                BuildFallbackActions();
            }
        }

        private void BuildFallbackActions()
        {
            _runtimeFallbackPlayerMap = new InputActionMap("PlayerFallback");

            _moveAction = _runtimeFallbackPlayerMap.AddAction("Move", InputActionType.Value);
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _moveAction.AddBinding("<Gamepad>/leftStick");

            _lookAction = _runtimeFallbackPlayerMap.AddAction("Look", InputActionType.Value, "<Mouse>/delta");
            _sprintAction = _runtimeFallbackPlayerMap.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            _crouchAction = _runtimeFallbackPlayerMap.AddAction("Crouch", InputActionType.Button, "<Keyboard>/leftCtrl");
            _crouchAction.AddBinding("<Keyboard>/c");
            _jumpAction = _runtimeFallbackPlayerMap.AddAction("JumpVaultMantle", InputActionType.Button, "<Keyboard>/space");
            _lightAttackAction = _runtimeFallbackPlayerMap.AddAction("LightAttack", InputActionType.Button, "<Mouse>/leftButton");
            _heavyAttackAction = _runtimeFallbackPlayerMap.AddAction("HeavyAttack", InputActionType.Button, "<Mouse>/rightButton");
            _interactAction = _runtimeFallbackPlayerMap.AddAction("Interact", InputActionType.Button, "<Keyboard>/e");
            _reloadAction = _runtimeFallbackPlayerMap.AddAction("Reload", InputActionType.Button, "<Keyboard>/r");
            _slot1Action = _runtimeFallbackPlayerMap.AddAction("WeaponSlot1", InputActionType.Button, "<Keyboard>/1");
            _slot2Action = _runtimeFallbackPlayerMap.AddAction("WeaponSlot2", InputActionType.Button, "<Keyboard>/2");
            _slot3Action = _runtimeFallbackPlayerMap.AddAction("WeaponSlot3", InputActionType.Button, "<Keyboard>/3");
            _slot4Action = _runtimeFallbackPlayerMap.AddAction("WeaponSlot4", InputActionType.Button, "<Keyboard>/4");
            _weaponCycleAction = _runtimeFallbackPlayerMap.AddAction("WeaponCycle", InputActionType.Value, "<Mouse>/scroll/y");

            _runtimeFallbackUiMap = new InputActionMap("UIFallback");
            _pauseAction = _runtimeFallbackUiMap.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            _toggleDebugAction = _runtimeFallbackUiMap.AddAction("ToggleDebugOverlay", InputActionType.Button, "<Keyboard>/f3");
        }

        private void EnableActions(bool enable)
        {
            if (inputActionsAsset != null && _runtimeFallbackPlayerMap == null)
            {
                if (enable)
                {
                    inputActionsAsset.Enable();
                }
                else
                {
                    inputActionsAsset.Disable();
                }
            }
            else
            {
                if (enable)
                {
                    _runtimeFallbackPlayerMap?.Enable();
                    _runtimeFallbackUiMap?.Enable();
                }
                else
                {
                    _runtimeFallbackPlayerMap?.Disable();
                    _runtimeFallbackUiMap?.Disable();
                }
            }
        }

        private void RegisterCallbacks(bool register)
        {
            BindPerformed(_jumpAction, OnJumpPerformed, register);
            BindPerformed(_lightAttackAction, OnLightAttackPerformed, register);
            BindPerformed(_heavyAttackAction, OnHeavyAttackPerformed, register);
            BindPerformed(_interactAction, OnInteractPerformed, register);
            BindPerformed(_reloadAction, OnReloadPerformed, register);
            BindPerformed(_slot1Action, OnSlot1Performed, register);
            BindPerformed(_slot2Action, OnSlot2Performed, register);
            BindPerformed(_slot3Action, OnSlot3Performed, register);
            BindPerformed(_slot4Action, OnSlot4Performed, register);
            BindPerformed(_pauseAction, OnPausePerformed, register);
            BindPerformed(_toggleDebugAction, OnToggleDebugPerformed, register);
        }

        private static void BindPerformed(InputAction action, System.Action<InputAction.CallbackContext> callback, bool register)
        {
            if (action == null)
            {
                return;
            }

            if (register)
            {
                action.performed += callback;
            }
            else
            {
                action.performed -= callback;
            }
        }

        private void OnJumpPerformed(InputAction.CallbackContext ctx)
        {
            _jumpBufferExpireTime = Time.unscaledTime + inputBufferWindowSeconds;
        }

        private void OnLightAttackPerformed(InputAction.CallbackContext ctx)
        {
            if (!_isCursorLocked)
            {
                return;
            }

            _bufferedAttackType = AttackType.Light;
            _attackBufferExpireTime = Time.unscaledTime + inputBufferWindowSeconds;
        }

        private void OnHeavyAttackPerformed(InputAction.CallbackContext ctx)
        {
            if (!_isCursorLocked)
            {
                return;
            }

            _bufferedAttackType = AttackType.Heavy;
            _attackBufferExpireTime = Time.unscaledTime + inputBufferWindowSeconds;
        }

        private void OnInteractPerformed(InputAction.CallbackContext ctx)
        {
            _interactQueued = true;
        }

        private void OnReloadPerformed(InputAction.CallbackContext ctx)
        {
            _reloadBufferExpireTime = Time.unscaledTime + inputBufferWindowSeconds;
        }

        private void OnSlot1Performed(InputAction.CallbackContext ctx) => _requestedWeaponSlot = 0;
        private void OnSlot2Performed(InputAction.CallbackContext ctx) => _requestedWeaponSlot = 1;
        private void OnSlot3Performed(InputAction.CallbackContext ctx) => _requestedWeaponSlot = 2;
        private void OnSlot4Performed(InputAction.CallbackContext ctx) => _requestedWeaponSlot = 3;

        private void OnPausePerformed(InputAction.CallbackContext ctx)
        {
            SetCursorLocked(!_isCursorLocked);
        }

        private void OnToggleDebugPerformed(InputAction.CallbackContext ctx)
        {
            GameSettings.ToggleDebugOverlay();
        }
    }
}
