using NLTB.Core;
using NLTB.Core.Enums;
using NLTB.Core.Events;
using NLTB.Core.Interfaces;
using UnityEngine;

namespace NLTB.Player
{
    /// <summary>
    /// Responsive First-Person Controller powered by CharacterController and Unity's New Input System.
    /// Supports WASD movement, Mouse look, Sprint with Stamina/Exhaustion, Crouch with ceiling clearance,
    /// Jump with Coyote Time + Input Buffering, and footstep NoiseEmittedEvent broadcasts.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputHandler))]
    public sealed class PlayerController : MonoBehaviour, INoiseEmitter
    {
        [Header("References")]
        [SerializeField] private Transform cameraPitchPivot = null;
        [SerializeField] private Transform cameraTransform = null;

        [Header("Locomotion")]
        [Min(0.5f)] [SerializeField] private float walkSpeed = 4.6f;
        [Min(1f)] [SerializeField] private float sprintSpeed = 7.4f;
        [Min(0.5f)] [SerializeField] private float crouchSpeed = 2.6f;
        [Min(1f)] [SerializeField] private float groundAcceleration = 18f;
        [Min(1f)] [SerializeField] private float airAcceleration = 6f;
        [Min(0.1f)] [SerializeField] private float jumpHeight = 1.25f;
        [SerializeField] private float gravity = -22f;
        [Min(0f)] [SerializeField] private float coyoteTimeSeconds = 0.12f;

        [Header("Look")]
        [Min(0.05f)] [SerializeField] private float baseMouseSensitivity = 0.16f;
        [Range(40f, 89f)] [SerializeField] private float maxPitchDegrees = 85f;

        [Header("Crouch")]
        [Min(0.8f)] [SerializeField] private float standingHeight = 1.8f;
        [Min(0.5f)] [SerializeField] private float crouchingHeight = 1.05f;
        [Min(0.4f)] [SerializeField] private float standingCameraY = 1.62f;
        [Min(0.3f)] [SerializeField] private float crouchingCameraY = 0.90f;
        [Min(1f)] [SerializeField] private float crouchTransitionSpeed = 12f;
        [SerializeField] private LayerMask ceilingCheckMask = ~0;

        [Header("Stamina")]
        [Min(10f)] [SerializeField] private float maxStamina = 100f;
        [Min(0f)] [SerializeField] private float sprintStaminaDrainPerSecond = 22f;
        [Min(0f)] [SerializeField] private float jumpStaminaCost = 10f;
        [Min(0f)] [SerializeField] private float staminaRegenPerSecond = 26f;
        [Min(0f)] [SerializeField] private float staminaRegenDelaySeconds = 0.75f;
        [Range(5f, 50f)] [SerializeField] private float exhaustionRecoveryThreshold = 22f;

        [Header("Footstep Noise")]
        [Min(0.2f)] [SerializeField] private float walkStepIntervalMeters = 1.85f;
        [Min(0.2f)] [SerializeField] private float sprintStepIntervalMeters = 2.35f;
        [Min(0f)] [SerializeField] private float walkNoiseRadius = 6f;
        [Min(0f)] [SerializeField] private float sprintNoiseRadius = 14f;
        [Min(0f)] [SerializeField] private float crouchNoiseRadius = 2f;

        private CharacterController _controller;
        private PlayerInputHandler _input;

        private float _pitch;
        private Vector3 _horizontalVelocity;
        private float _verticalVelocity;
        private float _lastGroundedTime = -10f;
        private bool _isCrouching;
        private float _currentStamina;
        private float _lastPublishedStamina = -1f;
        private bool _isExhausted;
        private float _staminaRegenBlockedUntil;
        private float _footstepDistanceAccumulator;
        private TraversalState _currentTraversalState = TraversalState.Grounded;

        public int EmitterEntityId => gameObject.GetInstanceID();
        public Transform CameraTransform => cameraTransform != null ? cameraTransform : cameraPitchPivot;
        public Transform CameraPitchPivot => cameraPitchPivot;
        public bool IsCrouching => _isCrouching;
        public bool IsExhausted => _isExhausted;
        public float CurrentStamina => _currentStamina;
        public float MaxStamina => maxStamina;
        public float NormalizedHorizontalSpeed => walkSpeed > 0.01f ? Mathf.Clamp01(_horizontalVelocity.magnitude / sprintSpeed) : 0f;
        public bool IsGrounded => _controller != null && _controller.isGrounded;
        public TraversalState CurrentTraversalState => _currentTraversalState;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _input = GetComponent<PlayerInputHandler>();
            _currentStamina = maxStamina;

            if (cameraPitchPivot == null)
            {
                Camera childCam = GetComponentInChildren<Camera>();
                if (childCam != null)
                {
                    cameraPitchPivot = childCam.transform.parent != null ? childCam.transform.parent : childCam.transform;
                    cameraTransform = childCam.transform;
                }
            }
            else if (cameraTransform == null)
            {
                Camera childCam = cameraPitchPivot.GetComponentInChildren<Camera>();
                cameraTransform = childCam != null ? childCam.transform : cameraPitchPivot;
            }
        }

        private void Start()
        {
            PublishStamina(force: true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            UpdateLook();
            UpdateCrouch(dt);
            UpdateMovement(dt);
            UpdateStamina(dt);
            UpdateTraversalState();
        }

        /// <summary>
        /// Attempts to spend stamina (e.g., melee swing or heavy cleave). Returns false if exhausted or insufficient.
        /// </summary>
        public bool TryConsumeStamina(float amount)
        {
            if (amount <= 0f)
            {
                return true;
            }

            if (_isExhausted || _currentStamina < amount * 0.5f)
            {
                return false;
            }

            _currentStamina = Mathf.Max(0f, _currentStamina - amount);
            _staminaRegenBlockedUntil = Time.time + staminaRegenDelaySeconds;

            if (_currentStamina <= 0.01f)
            {
                _isExhausted = true;
            }

            PublishStamina(force: true);
            return true;
        }

        /// <summary>
        /// Publishes a world noise event from this player onto <see cref="GameEventBus"/>.
        /// </summary>
        public void EmitNoise(NoiseCategory category, float radius, float intensity, bool isInsideVent = false)
        {
            if (radius <= 0.01f)
            {
                return;
            }

            GameEventBus.Publish(new NoiseEmittedEvent(
                category,
                NoiseSourceType.Player,
                transform.position,
                radius,
                Mathf.Clamp01(intensity),
                EmitterEntityId,
                isInsideVent,
                Time.time));
        }

        private void UpdateLook()
        {
            Vector2 look = _input.LookInput;
            if (look.sqrMagnitude <= 0.000001f)
            {
                return;
            }

            float sensitivity = baseMouseSensitivity * GameSettings.MouseSensitivity;
            float yawDelta = look.x * sensitivity;
            float pitchDelta = look.y * sensitivity;

            transform.Rotate(Vector3.up, yawDelta, Space.World);
            _pitch = Mathf.Clamp(_pitch - pitchDelta, -maxPitchDegrees, maxPitchDegrees);

            if (cameraPitchPivot != null)
            {
                cameraPitchPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        private void UpdateCrouch(float dt)
        {
            bool wantsCrouch = _input.IsCrouchHeld;
            if (!wantsCrouch && _isCrouching && !CanStandUp())
            {
                wantsCrouch = true;
            }

            _isCrouching = wantsCrouch;

            float targetHeight = _isCrouching ? crouchingHeight : standingHeight;
            float previousHeight = _controller.height;
            float newHeight = Mathf.Lerp(previousHeight, targetHeight, dt * crouchTransitionSpeed);
            _controller.height = newHeight;
            _controller.center = new Vector3(0f, newHeight * 0.5f, 0f);

            if (cameraPitchPivot != null)
            {
                Vector3 camPos = cameraPitchPivot.localPosition;
                float targetCamY = _isCrouching ? crouchingCameraY : standingCameraY;
                camPos.y = Mathf.Lerp(camPos.y, targetCamY, dt * crouchTransitionSpeed);
                cameraPitchPivot.localPosition = camPos;
            }
        }

        private bool CanStandUp()
        {
            float clearanceNeeded = standingHeight - _controller.height;
            if (clearanceNeeded <= 0.02f)
            {
                return true;
            }

            float radius = Mathf.Max(0.1f, _controller.radius - 0.04f);
            Vector3 origin = transform.position + Vector3.up * (_controller.height - radius);
            return !Physics.SphereCast(origin, radius, Vector3.up, out _, clearanceNeeded + 0.05f, ceilingCheckMask, QueryTriggerInteraction.Ignore);
        }

        private void UpdateMovement(float dt)
        {
            bool grounded = _controller.isGrounded;
            if (grounded)
            {
                _lastGroundedTime = Time.time;
                if (_verticalVelocity < 0f)
                {
                    _verticalVelocity = -2f;
                }
            }

            Vector2 move = _input.MoveInput;
            if (move.sqrMagnitude > 1f)
            {
                move.Normalize();
            }

            bool wantsSprint = _input.IsSprintHeld && !_isCrouching && move.y > 0.1f && !_isExhausted && _currentStamina > 1f;
            float targetSpeed = _isCrouching ? crouchSpeed : (wantsSprint ? sprintSpeed : walkSpeed);

            Vector3 desiredDirection = (transform.right * move.x + transform.forward * move.y);
            Vector3 targetVelocity = desiredDirection * targetSpeed;
            float accel = grounded ? groundAcceleration : airAcceleration;
            _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, targetVelocity, accel * dt);

            bool withinCoyote = (Time.time - _lastGroundedTime) <= coyoteTimeSeconds;
            if (withinCoyote && _input.HasBufferedJump() && !_isCrouching && TryConsumeStamina(jumpStaminaCost))
            {
                _input.ConsumeBufferedJump();
                _verticalVelocity = Mathf.Sqrt(2f * Mathf.Abs(gravity) * jumpHeight);
                _lastGroundedTime = -10f;
            }

            _verticalVelocity += gravity * dt;

            Vector3 frameDisplacement = (_horizontalVelocity + Vector3.up * _verticalVelocity) * dt;
            _controller.Move(frameDisplacement);

            if (grounded && _horizontalVelocity.magnitude > 0.35f)
            {
                _footstepDistanceAccumulator += _horizontalVelocity.magnitude * dt;
                float interval = wantsSprint ? sprintStepIntervalMeters : walkStepIntervalMeters;
                if (_footstepDistanceAccumulator >= interval)
                {
                    _footstepDistanceAccumulator = 0f;
                    if (_isCrouching)
                    {
                        EmitNoise(NoiseCategory.FootstepWalk, crouchNoiseRadius, 0.25f);
                    }
                    else if (wantsSprint)
                    {
                        EmitNoise(NoiseCategory.FootstepSprint, sprintNoiseRadius, 0.9f);
                    }
                    else
                    {
                        EmitNoise(NoiseCategory.FootstepWalk, walkNoiseRadius, 0.55f);
                    }
                }
            }
            else
            {
                _footstepDistanceAccumulator = 0f;
            }

            if (wantsSprint && grounded && _horizontalVelocity.magnitude > walkSpeed + 0.25f)
            {
                _currentStamina = Mathf.Max(0f, _currentStamina - sprintStaminaDrainPerSecond * dt);
                _staminaRegenBlockedUntil = Time.time + staminaRegenDelaySeconds;
                if (_currentStamina <= 0.01f)
                {
                    _isExhausted = true;
                }
            }
        }

        private void UpdateStamina(float dt)
        {
            if (Time.time >= _staminaRegenBlockedUntil && _currentStamina < maxStamina)
            {
                _currentStamina = Mathf.Min(maxStamina, _currentStamina + staminaRegenPerSecond * dt);
                if (_isExhausted && _currentStamina >= exhaustionRecoveryThreshold)
                {
                    _isExhausted = false;
                }
            }

            PublishStamina(force: false);
        }

        private void PublishStamina(bool force)
        {
            if (!force && Mathf.Abs(_currentStamina - _lastPublishedStamina) < 0.5f)
            {
                return;
            }

            _lastPublishedStamina = _currentStamina;
            GameEventBus.Publish(new PlayerStaminaChangedEvent(_currentStamina, maxStamina, _isExhausted));
        }

        private void UpdateTraversalState()
        {
            TraversalState nextState;
            if (!_controller.isGrounded)
            {
                nextState = TraversalState.Airborne;
            }
            else if (_isCrouching)
            {
                nextState = TraversalState.Crouching;
            }
            else if (_input.IsSprintHeld && !_isExhausted && _horizontalVelocity.magnitude > walkSpeed + 0.5f)
            {
                nextState = TraversalState.Sprinting;
            }
            else
            {
                nextState = TraversalState.Grounded;
            }

            if (nextState != _currentTraversalState)
            {
                TraversalState previous = _currentTraversalState;
                _currentTraversalState = nextState;
                GameEventBus.Publish(new PlayerTraversalStateChangedEvent(
                    previous,
                    nextState,
                    transform.position,
                    nextState == TraversalState.VentCrawling));
            }
        }
    }
}
