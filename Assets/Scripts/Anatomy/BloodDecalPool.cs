using NLTB.Core;
using NLTB.Core.Enums;
using NLTB.Core.Events;
using NLTB.Core.Interfaces;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace NLTB.Anatomy
{
    /// <summary>
    /// Object-pooled URP <see cref="DecalProjector"/> system delivering wound decals, directional wall/floor blood splatters,
    /// and persistent bleeding trails at locked 60 FPS with zero runtime allocations.
    /// Dynamically respects <see cref="GameSettings.GoreLevel"/> (Brutal vs. Standard).
    /// </summary>
    public sealed class BloodDecalPool : MonoBehaviour
    {
        [Header("Pool Sizing")]
        [Range(16, 160)] [SerializeField] private int brutalPoolCapacity = 72;
        [Range(8, 48)] [SerializeField] private int standardGoreMaxActive = 18;

        [Header("URP Decal Material")]
        [SerializeField] private Material bloodDecalMaterial = null;
        [SerializeField] private LayerMask splatterSurfaceMask = ~0;

        [Header("Decal Dimensions & Ranges")]
        [Min(0.05f)] [SerializeField] private float woundDecalSize = 0.26f;
        [Min(0.1f)] [SerializeField] private float splatterMinSize = 0.55f;
        [Min(0.2f)] [SerializeField] private float splatterMaxSize = 1.25f;
        [Min(0.05f)] [SerializeField] private float bleedTrailSize = 0.34f;
        [Min(0.5f)] [SerializeField] private float splatterRaycastDistance = 4.5f;
        [Min(0.1f)] [SerializeField] private float projectionDepth = 0.45f;

        private const int RaycastBufferSize = 12;

        private DecalProjector[] _pool = new DecalProjector[0];
        private readonly RaycastHit[] _rayHits = new RaycastHit[RaycastBufferSize];
        private Transform _poolRoot;
        private Material _runtimeFallbackMaterial;
        private Texture2D _runtimeFallbackTexture;
        private int _nextWriteIndex;
        private int _activeDecalCount;

        public int ActiveDecalCount => _activeDecalCount;
        public int PoolCapacity => _pool.Length;

        private void Awake()
        {
            EnsureDecalMaterial();
            InitializePool();
        }

        private void OnEnable()
        {
            GameEventBus.Subscribe<LimbDamagedEvent>(OnLimbDamaged);
            GameEventBus.Subscribe<BleedTickEvent>(OnBleedTick);
            GameEventBus.Subscribe<GoreLevelChangedEvent>(OnGoreLevelChanged);
        }

        private void OnDisable()
        {
            GameEventBus.Unsubscribe<LimbDamagedEvent>(OnLimbDamaged);
            GameEventBus.Unsubscribe<BleedTickEvent>(OnBleedTick);
            GameEventBus.Unsubscribe<GoreLevelChangedEvent>(OnGoreLevelChanged);
        }

        private void OnDestroy()
        {
            if (_runtimeFallbackMaterial != null)
            {
                Destroy(_runtimeFallbackMaterial);
            }

            if (_runtimeFallbackTexture != null)
            {
                Destroy(_runtimeFallbackTexture);
            }
        }

        /// <summary>
        /// Assigns the URP decal material programmatically (used by Editor sandbox generator).
        /// </summary>
        public void SetDecalMaterial(Material material)
        {
            bloodDecalMaterial = material;
        }

        /// <summary>
        /// Clears all active blood decals back into the pool immediately.
        /// </summary>
        public void ClearAllDecals()
        {
            for (int i = 0; i < _pool.Length; i++)
            {
                DeactivateDecal(_pool[i]);
            }

            _nextWriteIndex = 0;
            _activeDecalCount = 0;
        }

        private void InitializePool()
        {
            GameObject rootObj = new GameObject("BloodDecalPool_Root");
            rootObj.transform.SetParent(transform, false);
            _poolRoot = rootObj.transform;

            int capacity = Mathf.Max(16, brutalPoolCapacity);
            _pool = new DecalProjector[capacity];

            for (int i = 0; i < capacity; i++)
            {
                GameObject decalObj = new GameObject($"BloodDecal_{i:00}");
                decalObj.transform.SetParent(_poolRoot, false);

                DecalProjector projector = decalObj.AddComponent<DecalProjector>();
                projector.material = bloodDecalMaterial != null ? bloodDecalMaterial : _runtimeFallbackMaterial;
                projector.drawDistance = 40f;
                projector.fadeScale = 0.9f;
                projector.startAngleFade = 120f;
                projector.endAngleFade = 180f;
                projector.scaleMode = DecalScaleMode.InheritFromHierarchy;
                projector.pivot = Vector3.zero;
                projector.size = new Vector3(0.5f, 0.5f, projectionDepth);

                decalObj.SetActive(false);
                _pool[i] = projector;
            }
        }

        private void OnLimbDamaged(LimbDamagedEvent evt)
        {
            if (_pool.Length == 0)
            {
                return;
            }

            bool isBrutal = GameSettings.IsBrutalGoreEnabled;
            float goreScale = isBrutal ? 1.0f : 0.62f;

            // 1. Localized wound decal attached directly onto the struck articulated limb bone
            if (AnatomicalHealth.TryGetLimbTransform(evt.TargetEntityId, evt.Limb, out Transform limbTransform))
            {
                float woundSize = woundDecalSize * goreScale * (evt.IsBrutalTrauma ? 1.35f : 1.0f);
                SpawnDecal(
                    evt.DamageInfo.HitPoint + evt.DamageInfo.HitNormal * 0.02f,
                    -evt.DamageInfo.HitNormal,
                    woundSize,
                    projectionDepth * 0.6f,
                    limbTransform,
                    isBrutal ? 0.96f : 0.72f);
            }

            // 2. Directional arterial blood splatters projected onto walls/floor behind the victim
            int splatterCount = isBrutal ? (evt.IsBrutalTrauma ? 3 : 2) : 1;
            Vector3 baseDir = evt.DamageInfo.HitDirection.sqrMagnitude > 0.001f
                ? evt.DamageInfo.HitDirection.normalized
                : Vector3.forward;

            for (int i = 0; i < splatterCount; i++)
            {
                Vector3 sprayDir = baseDir;
                if (i > 0)
                {
                    sprayDir = (baseDir + new Vector3(
                        Random.Range(-0.32f, 0.32f),
                        Random.Range(-0.48f, 0.12f),
                        Random.Range(-0.32f, 0.32f))).normalized;
                }
                else
                {
                    sprayDir = (baseDir + Vector3.down * 0.18f).normalized;
                }

                if (TryRaycastEnvironment(evt.DamageInfo.HitPoint, sprayDir, splatterRaycastDistance, out RaycastHit envHit))
                {
                    float size = Random.Range(splatterMinSize, splatterMaxSize) * goreScale * (evt.IsBrutalTrauma ? 1.25f : 0.9f);
                    SpawnDecal(
                        envHit.point + envHit.normal * 0.03f,
                        -envHit.normal,
                        size,
                        projectionDepth,
                        null,
                        isBrutal ? 0.95f : 0.68f);
                }
            }

            // 3. Floor drip beneath heavy impacts in Brutal mode
            if (isBrutal && TryRaycastEnvironment(evt.DamageInfo.HitPoint, Vector3.down, 3.0f, out RaycastHit floorHit))
            {
                float poolSize = Random.Range(0.45f, 0.85f) * (evt.IsBrutalTrauma ? 1.3f : 1.0f);
                SpawnDecal(
                    floorHit.point + floorHit.normal * 0.02f,
                    -floorHit.normal,
                    poolSize,
                    projectionDepth,
                    null,
                    0.92f);
            }
        }

        private void OnBleedTick(BleedTickEvent evt)
        {
            if (_pool.Length == 0)
            {
                return;
            }

            bool isBrutal = GameSettings.IsBrutalGoreEnabled;
            if (!isBrutal && evt.BleedIntensity < 0.45f)
            {
                return;
            }

            if (TryRaycastEnvironment(evt.WorldPosition + Vector3.up * 0.15f, Vector3.down, 3.0f, out RaycastHit floorHit))
            {
                float size = bleedTrailSize * (isBrutal ? 1f : 0.6f) * Random.Range(0.75f, 1.3f);
                SpawnDecal(
                    floorHit.point + floorHit.normal * 0.02f,
                    -floorHit.normal,
                    size,
                    projectionDepth * 0.75f,
                    null,
                    isBrutal ? 0.88f : 0.58f);
            }
        }

        private void OnGoreLevelChanged(GoreLevelChangedEvent evt)
        {
            if (evt.NewLevel != GoreLevel.Standard)
            {
                return;
            }

            int cap = Mathf.Min(standardGoreMaxActive, _pool.Length);
            int kept = 0;

            for (int offset = 1; offset <= _pool.Length; offset++)
            {
                int idx = (_nextWriteIndex - offset + _pool.Length) % _pool.Length;
                DecalProjector proj = _pool[idx];
                if (proj == null || !proj.gameObject.activeSelf)
                {
                    continue;
                }

                if (kept < cap)
                {
                    proj.fadeFactor = Mathf.Min(proj.fadeFactor, 0.65f);
                    kept++;
                }
                else
                {
                    DeactivateDecal(proj);
                }
            }

            _activeDecalCount = kept;
        }

        private void SpawnDecal(
            Vector3 worldPosition,
            Vector3 projectionForward,
            float sizeXY,
            float depth,
            Transform attachParent,
            float fadeFactor)
        {
            int activeLimit = GameSettings.IsBrutalGoreEnabled
                ? _pool.Length
                : Mathf.Min(standardGoreMaxActive, _pool.Length);

            if (activeLimit <= 0)
            {
                return;
            }

            int slotIndex = _nextWriteIndex % activeLimit;
            _nextWriteIndex = (slotIndex + 1) % activeLimit;

            DecalProjector projector = _pool[slotIndex];
            if (projector == null)
            {
                return;
            }

            bool wasAlreadyActive = projector.gameObject.activeSelf;

            Transform targetParent = attachParent != null ? attachParent : _poolRoot;
            projector.transform.SetParent(targetParent, false);
            projector.transform.position = worldPosition;

            Vector3 forward = projectionForward.sqrMagnitude > 0.0001f ? projectionForward.normalized : Vector3.down;
            Vector3 referenceUp = Mathf.Abs(Vector3.Dot(forward, Vector3.up)) > 0.92f ? Vector3.forward : Vector3.up;
            Quaternion alignedRot = Quaternion.LookRotation(forward, referenceUp);
            Quaternion randomRoll = Quaternion.AngleAxis(Random.Range(0f, 360f), Vector3.forward);
            projector.transform.rotation = alignedRot * randomRoll;
            projector.transform.localScale = Vector3.one;

            projector.size = new Vector3(sizeXY, sizeXY, depth);
            projector.fadeFactor = Mathf.Clamp01(fadeFactor);
            projector.gameObject.SetActive(true);

            if (!wasAlreadyActive)
            {
                _activeDecalCount = Mathf.Min(activeLimit, _activeDecalCount + 1);
            }
        }

        private void DeactivateDecal(DecalProjector projector)
        {
            if (projector == null)
            {
                return;
            }

            if (_poolRoot != null && projector.transform.parent != _poolRoot)
            {
                projector.transform.SetParent(_poolRoot, false);
            }

            projector.gameObject.SetActive(false);
        }

        private bool TryRaycastEnvironment(Vector3 origin, Vector3 direction, float distance, out RaycastHit closestEnvHit)
        {
            int count = Physics.RaycastNonAlloc(origin, direction, _rayHits, distance, splatterSurfaceMask, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            closestEnvHit = default;
            bool found = false;

            for (int i = 0; i < count; i++)
            {
                RaycastHit candidate = _rayHits[i];
                if (candidate.collider == null)
                {
                    continue;
                }

                // Skip character limb colliders so wall/floor splatters land on world geometry
                if (candidate.collider.GetComponent<ILimbHitbox>() != null ||
                    candidate.collider.GetComponentInParent<ILimbHitbox>() != null)
                {
                    continue;
                }

                if (candidate.distance < bestDist)
                {
                    bestDist = candidate.distance;
                    closestEnvHit = candidate;
                    found = true;
                }
            }

            return found;
        }

        private void EnsureDecalMaterial()
        {
            if (bloodDecalMaterial != null)
            {
                return;
            }

            Shader decalShader = Shader.Find("Shader Graphs/Decal") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (decalShader == null)
            {
                return;
            }

            _runtimeFallbackTexture = GenerateRuntimeBloodTexture(128);
            _runtimeFallbackMaterial = new Material(decalShader)
            {
                name = "Runtime_BloodDecal_Fallback"
            };

            if (_runtimeFallbackMaterial.HasProperty("Base_Map"))
            {
                _runtimeFallbackMaterial.SetTexture("Base_Map", _runtimeFallbackTexture);
            }

            if (_runtimeFallbackMaterial.HasProperty("_BaseMap"))
            {
                _runtimeFallbackMaterial.SetTexture("_BaseMap", _runtimeFallbackTexture);
            }

            if (_runtimeFallbackMaterial.HasProperty("_BaseColor"))
            {
                _runtimeFallbackMaterial.SetColor("_BaseColor", new Color(0.58f, 0.03f, 0.03f, 1f));
            }
        }

        private static Texture2D GenerateRuntimeBloodTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "RuntimeBloodSplatter",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color[] pixels = new Color[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float angle = Mathf.Atan2(ny, nx);

                    float organicEdge = 0.56f
                        + 0.16f * Mathf.Sin(angle * 5f + 0.8f)
                        + 0.10f * Mathf.Cos(angle * 11f - 1.4f)
                        + 0.08f * Mathf.PerlinNoise(nx * 3.5f + 4.2f, ny * 3.5f + 1.9f);

                    float alpha = Mathf.Clamp01((organicEdge - dist) * 6.5f);
                    float darkCore = Mathf.Lerp(0.45f, 0.16f, Mathf.Clamp01(dist * 1.15f));
                    pixels[y * size + x] = new Color(darkCore, 0.015f, 0.015f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            return tex;
        }
    }
}
