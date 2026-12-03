using NLTB.Core;
using NLTB.Core.Events;
using UnityEngine;

namespace NLTB.Player
{
    /// <summary>
    /// Applies directional impact punch and damped Perlin-noise trauma shake to a child camera pivot.
    /// Runs in unscaled time so weapon impacts feel tactile even during hitstop freeze frames.
    /// </summary>
    public sealed class CameraShakeController : MonoBehaviour
    {
        [Header("Shake Tuning")]
        [Min(0.01f)] [SerializeField] private float maxPositionalOffsetMeters = 0.08f;
        [Min(0.5f)] [SerializeField] private float maxRotationalDegrees = 4.5f;
        [Min(1f)] [SerializeField] private float noiseFrequency = 28f;
        [Min(1f)] [SerializeField] private float punchReturnSpeed = 22f;

        private Vector3 _baseLocalPosition;
        private Quaternion _baseLocalRotation;

        private float _trauma;
        private float _traumaDecayRate = 4f;
        private Vector3 _directionalPunchLocal;
        private float _noiseSeed;

        private void Awake()
        {
            _baseLocalPosition = transform.localPosition;
            _baseLocalRotation = transform.localRotation;
            _noiseSeed = Random.Range(0f, 100f);
        }

        private void OnEnable()
        {
            GameEventBus.Subscribe<CameraShakeRequestedEvent>(OnCameraShakeRequested);
        }

        private void OnDisable()
        {
            GameEventBus.Unsubscribe<CameraShakeRequestedEvent>(OnCameraShakeRequested);
            transform.localPosition = _baseLocalPosition;
            transform.localRotation = _baseLocalRotation;
            _trauma = 0f;
            _directionalPunchLocal = Vector3.zero;
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f)
            {
                return;
            }

            _directionalPunchLocal = Vector3.Lerp(_directionalPunchLocal, Vector3.zero, Mathf.Clamp01(dt * punchReturnSpeed));

            if (_trauma <= 0.0001f && _directionalPunchLocal.sqrMagnitude <= 0.000001f)
            {
                transform.localPosition = _baseLocalPosition;
                transform.localRotation = _baseLocalRotation;
                return;
            }

            float shakePower = _trauma * _trauma;
            float t = Time.unscaledTime * noiseFrequency;

            float noiseX = (Mathf.PerlinNoise(_noiseSeed + 1.1f, t) * 2f - 1f) * maxPositionalOffsetMeters * shakePower;
            float noiseY = (Mathf.PerlinNoise(_noiseSeed + 7.3f, t) * 2f - 1f) * maxPositionalOffsetMeters * shakePower;

            float pitch = (Mathf.PerlinNoise(_noiseSeed + 13.7f, t) * 2f - 1f) * maxRotationalDegrees * shakePower;
            float yaw = (Mathf.PerlinNoise(_noiseSeed + 21.9f, t) * 2f - 1f) * maxRotationalDegrees * shakePower;
            float roll = (Mathf.PerlinNoise(_noiseSeed + 31.3f, t) * 2f - 1f) * (maxRotationalDegrees * 1.25f) * shakePower;

            // Directional pitch kick (upward recoil on gunshots / downward cleave feel on heavy melee)
            float directionalPitch = -_directionalPunchLocal.y * 18f + _directionalPunchLocal.z * 14f;
            float directionalRoll = -_directionalPunchLocal.x * 20f;

            transform.localPosition = _baseLocalPosition + _directionalPunchLocal + new Vector3(noiseX, noiseY, 0f);
            transform.localRotation = _baseLocalRotation * Quaternion.Euler(pitch + directionalPitch, yaw, roll + directionalRoll);

            _trauma = Mathf.Max(0f, _trauma - _traumaDecayRate * dt);
        }

        private void OnCameraShakeRequested(CameraShakeRequestedEvent evt)
        {
            float intensity = Mathf.Clamp01(evt.Intensity);
            _trauma = Mathf.Clamp01(_trauma + intensity);

            float duration = Mathf.Max(0.05f, evt.DurationSeconds);
            _traumaDecayRate = Mathf.Max(1.5f, _trauma / duration);

            Vector3 localDir = transform.parent != null
                ? transform.parent.InverseTransformDirection(evt.Direction)
                : evt.Direction;

            if (localDir.sqrMagnitude > 0.0001f)
            {
                localDir.Normalize();
            }

            _directionalPunchLocal += localDir * (maxPositionalOffsetMeters * intensity * 0.85f);
            _directionalPunchLocal = Vector3.ClampMagnitude(_directionalPunchLocal, maxPositionalOffsetMeters * 1.4f);
        }
    }
}
