using NLTB.Core.Enums;
using NLTB.Core.Interfaces;
using UnityEngine;

namespace NLTB.Anatomy
{
    /// <summary>
    /// Attached to each articulated body-part collider (Head, Torso, LeftArm, RightArm, LeftLeg, RightLeg).
    /// Implements <see cref="ILimbHitbox"/> so weapons resolve localized trauma without referencing NLTB.Anatomy.
    /// </summary>
    public sealed class LimbHitbox : MonoBehaviour, ILimbHitbox
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");

        [Header("Limb Mapping")]
        [SerializeField] private LimbType limb = LimbType.Torso;
        [Min(0.1f)] [SerializeField] private float damageMultiplier = 1.0f;
        [SerializeField] private AnatomicalHealth ownerHealth = null;
        [SerializeField] private Rigidbody limbRigidbody = null;
        [SerializeField] private Renderer visualRenderer = null;

        [Header("Greybox Trauma Visual Feedback")]
        [SerializeField] private bool enableTraumaTint = true;
        [SerializeField] private Color injuredTint = new Color(0.85f, 0.35f, 0.25f, 1f);
        [SerializeField] private Color crippledTint = new Color(0.65f, 0.12f, 0.12f, 1f);
        [SerializeField] private Color destroyedTint = new Color(0.28f, 0.04f, 0.04f, 1f);

        private MaterialPropertyBlock _propertyBlock;
        private Color _originalColor = Color.gray;
        private bool _hasCachedColor;

        public int OwnerEntityId => ownerHealth != null ? ownerHealth.EntityId : gameObject.GetInstanceID();
        public LimbType Limb => limb;
        public float DamageMultiplier => damageMultiplier;
        public Transform HitboxTransform => transform;
        public Rigidbody LimbRigidbody => limbRigidbody;

        private void Awake()
        {
            if (ownerHealth == null)
            {
                ownerHealth = GetComponentInParent<AnatomicalHealth>();
            }

            if (limbRigidbody == null)
            {
                limbRigidbody = GetComponent<Rigidbody>();
            }

            if (visualRenderer == null)
            {
                visualRenderer = GetComponentInChildren<Renderer>();
            }

            CacheBaseColor();
        }

        /// <summary>
        /// Programmatic setup helper used by runtime spawners and Editor sandbox builders.
        /// </summary>
        public void Configure(
            AnatomicalHealth owner,
            LimbType limbType,
            float multiplier,
            Rigidbody body,
            Renderer targetRenderer)
        {
            ownerHealth = owner;
            limb = limbType;
            damageMultiplier = Mathf.Max(0.1f, multiplier);
            limbRigidbody = body;
            visualRenderer = targetRenderer;
        }

        public DamageResult ApplyLimbDamage(in DamageInfo damageInfo)
        {
            if (ownerHealth == null)
            {
                return DamageResult.Ignored;
            }

            return ownerHealth.ReceiveLimbDamage(this, in damageInfo);
        }

        /// <summary>
        /// Updates per-renderer trauma tint via MaterialPropertyBlock (zero material instance allocation).
        /// </summary>
        public void UpdateTraumaVisual(LimbCondition condition)
        {
            if (!enableTraumaTint || visualRenderer == null)
            {
                return;
            }

            CacheBaseColor();

            if (_propertyBlock == null)
            {
                _propertyBlock = new MaterialPropertyBlock();
            }

            Color targetColor;
            switch (condition)
            {
                case LimbCondition.Injured:
                    targetColor = Color.Lerp(_originalColor, injuredTint, 0.55f);
                    break;
                case LimbCondition.Crippled:
                    targetColor = crippledTint;
                    break;
                case LimbCondition.Destroyed:
                    targetColor = destroyedTint;
                    break;
                default:
                    targetColor = _originalColor;
                    break;
            }

            visualRenderer.GetPropertyBlock(_propertyBlock);
            _propertyBlock.SetColor(BaseColorId, targetColor);
            _propertyBlock.SetColor(LegacyColorId, targetColor);
            visualRenderer.SetPropertyBlock(_propertyBlock);
        }

        private void CacheBaseColor()
        {
            if (_hasCachedColor || visualRenderer == null || visualRenderer.sharedMaterial == null)
            {
                return;
            }

            Material mat = visualRenderer.sharedMaterial;
            if (mat.HasProperty(BaseColorId))
            {
                _originalColor = mat.GetColor(BaseColorId);
            }
            else if (mat.HasProperty(LegacyColorId))
            {
                _originalColor = mat.GetColor(LegacyColorId);
            }

            _hasCachedColor = true;
        }
    }
}
