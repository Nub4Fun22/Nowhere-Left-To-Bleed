using System.Collections.Generic;
using System.IO;
using NLTB.Anatomy;
using NLTB.Core.Data;
using NLTB.Core.Enums;
using NLTB.Player;
using NLTB.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace NLTB.Editor
{
    /// <summary>
    /// One-click Editor generator for Phase 2:
    /// 1. Ensures URP DecalRendererFeature is enabled on UniversalRendererData.
    /// 2. Creates procedural URP blood decal texture + materials and greybox Lit materials.
    /// 3. Generates KitchenKnife, Crowbar, Pistol WeaponData and NPCProfile_CombatDummy ScriptableObjects.
    /// 4. Builds Player_FPS and NPC_AnatomicalDummy (6-limb ConfigurableJoint active ragdoll) prefabs.
    /// 5. Assembles and saves Assets/Scenes/Phase2_CombatSandbox.unity ready to press Play.
    /// </summary>
    public static class Phase2SandboxGenerator
    {
        private const string WeaponsDir = "Assets/ScriptableObjects/Weapons";
        private const string NpcsDir = "Assets/ScriptableObjects/NPCs";
        private const string TexturesDir = "Assets/Art/Textures";
        private const string MaterialsDir = "Assets/Art/Materials";
        private const string PrefabsDir = "Assets/Prefabs";
        private const string ScenesDir = "Assets/Scenes";

        private const string KnifeAssetPath = WeaponsDir + "/Weapon_KitchenKnife.asset";
        private const string CrowbarAssetPath = WeaponsDir + "/Weapon_Crowbar.asset";
        private const string PistolAssetPath = WeaponsDir + "/Weapon_Pistol.asset";
        private const string DummyProfilePath = NpcsDir + "/NPCProfile_CombatDummy.asset";

        private const string InputActionsPath = "Assets/Settings/Input/NLTBInputActions.inputactions";
        private const string BloodTexPath = TexturesDir + "/T_BloodSplatter_Decal.png";
        private const string BloodMatPath = MaterialsDir + "/M_BloodDecal.mat";

        private const string PlayerPrefabPath = PrefabsDir + "/Player_FPS.prefab";
        private const string DummyPrefabPath = PrefabsDir + "/NPC_AnatomicalDummy.prefab";
        private const string SandboxScenePath = ScenesDir + "/Phase2_CombatSandbox.unity";

        [MenuItem("Tools/Nowhere Left To Bleed/Generate Phase 2 Combat Sandbox", false, 10)]
        public static void GeneratePhase2CombatSandbox()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EnsureFoldersExist();
            EnsureUrpDecalRendererFeature();

            Texture2D bloodTex = CreateOrLoadBloodSplatterTexture();
            Material bloodDecalMat = CreateOrLoadBloodDecalMaterial(bloodTex);

            Material floorMat = CreateOrLoadLitMaterial(MaterialsDir + "/M_Greybox_Floor.mat", new Color(0.20f, 0.21f, 0.22f), 0.15f);
            Material wallMat = CreateOrLoadLitMaterial(MaterialsDir + "/M_Greybox_Wall.mat", new Color(0.46f, 0.46f, 0.44f), 0.10f);
            Material coverMat = CreateOrLoadLitMaterial(MaterialsDir + "/M_Greybox_Cover.mat", new Color(0.32f, 0.28f, 0.25f), 0.20f);
            Material dummyTorsoMat = CreateOrLoadLitMaterial(MaterialsDir + "/M_Dummy_Torso.mat", new Color(0.38f, 0.42f, 0.46f), 0.25f);
            Material dummyLimbMat = CreateOrLoadLitMaterial(MaterialsDir + "/M_Dummy_Limb.mat", new Color(0.64f, 0.63f, 0.60f), 0.20f);
            Material dummyHeadMat = CreateOrLoadLitMaterial(MaterialsDir + "/M_Dummy_Head.mat", new Color(0.78f, 0.72f, 0.66f), 0.25f);
            Material dummyPropMat = CreateOrLoadLitMaterial(MaterialsDir + "/M_Dummy_Prop.mat", new Color(0.16f, 0.16f, 0.18f), 0.55f);

            WeaponData knife = CreateOrUpdateKitchenKnife();
            WeaponData crowbar = CreateOrUpdateCrowbar();
            WeaponData pistol = CreateOrUpdatePistol();
            NPCProfileData dummyProfile = CreateOrUpdateDummyProfile();

            GameObject playerPrefab = BuildAndSavePlayerPrefab(new[] { knife, crowbar, pistol });
            GameObject dummyPrefab = BuildAndSaveAnatomicalDummyPrefab(dummyProfile, dummyTorsoMat, dummyLimbMat, dummyHeadMat, dummyPropMat);

            BuildAndSaveSandboxScene(playerPrefab, dummyPrefab, bloodDecalMat, floorMat, wallMat, coverMat, dummyProfile);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[NLTB] Phase 2 Combat Sandbox generated cleanly at '" + SandboxScenePath + "'. Press Play to test Kitchen Knife (1), Crowbar (2), Pistol (3), F3 Telemetry, and F4 Gore Toggle!");
        }

        private static void EnsureFoldersExist()
        {
            string[] folders =
            {
                "Assets/ScriptableObjects",
                WeaponsDir,
                NpcsDir,
                "Assets/Art",
                TexturesDir,
                MaterialsDir,
                PrefabsDir,
                ScenesDir
            };

            for (int i = 0; i < folders.Length; i++)
            {
                if (!AssetDatabase.IsValidFolder(folders[i]))
                {
                    string parent = Path.GetDirectoryName(folders[i]).Replace("\\", "/");
                    string leaf = Path.GetFileName(folders[i]);
                    AssetDatabase.CreateFolder(parent, leaf);
                }
            }
        }

        private static void EnsureUrpDecalRendererFeature()
        {
            string[] rendererGuids = AssetDatabase.FindAssets("t:UniversalRendererData");
            for (int i = 0; i < rendererGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(rendererGuids[i]);
                UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
                if (rendererData == null)
                {
                    continue;
                }

                bool hasDecalFeature = false;
                SerializedObject so = new SerializedObject(rendererData);
                SerializedProperty featuresProp = so.FindProperty("m_RendererFeatures");
                SerializedProperty mapProp = so.FindProperty("m_RendererFeatureMap");

                if (featuresProp == null || mapProp == null)
                {
                    continue;
                }

                for (int f = 0; f < featuresProp.arraySize; f++)
                {
                    Object obj = featuresProp.GetArrayElementAtIndex(f).objectReferenceValue;
                    if (obj is DecalRendererFeature)
                    {
                        hasDecalFeature = true;
                        break;
                    }
                }

                if (hasDecalFeature)
                {
                    continue;
                }

                DecalRendererFeature decalFeature = ScriptableObject.CreateInstance<DecalRendererFeature>();
                decalFeature.name = "DecalRendererFeature";

                AssetDatabase.AddObjectToAsset(decalFeature, rendererData);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(decalFeature, out _, out long localId);

                so.Update();
                int index = featuresProp.arraySize;
                featuresProp.arraySize = index + 1;
                featuresProp.GetArrayElementAtIndex(index).objectReferenceValue = decalFeature;

                mapProp.arraySize = index + 1;
                mapProp.GetArrayElementAtIndex(index).longValue = localId;
                so.ApplyModifiedPropertiesWithoutUndo();

                EditorUtility.SetDirty(rendererData);
                AssetDatabase.SaveAssetIfDirty(rendererData);
                AssetDatabase.ImportAsset(path);
                Debug.Log("[NLTB] Enabled URP DecalRendererFeature on '" + path + "' so blood decals render.");
            }
        }

        private static Texture2D CreateOrLoadBloodSplatterTexture()
        {
            if (!File.Exists(BloodTexPath))
            {
                const int size = 256;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                Color[] pixels = new Color[size * size];
                float half = size * 0.5f;

                Vector2[] droplets =
                {
                    new Vector2(0.58f, 0.34f),
                    new Vector2(-0.62f, 0.28f),
                    new Vector2(0.42f, -0.58f),
                    new Vector2(-0.35f, -0.64f),
                    new Vector2(0.74f, -0.14f),
                    new Vector2(-0.72f, -0.22f),
                    new Vector2(0.12f, 0.72f),
                    new Vector2(-0.18f, 0.66f)
                };
                float[] dropletRadii = { 0.14f, 0.11f, 0.13f, 0.10f, 0.08f, 0.09f, 0.09f, 0.07f };

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float nx = (x - half) / half;
                        float ny = (y - half) / half;
                        float dist = Mathf.Sqrt(nx * nx + ny * ny);
                        float angle = Mathf.Atan2(ny, nx);

                        float coreRadius = 0.48f
                            + 0.14f * Mathf.Sin(angle * 5f + 0.5f)
                            + 0.09f * Mathf.Cos(angle * 9f - 1.2f)
                            + 0.07f * Mathf.PerlinNoise(nx * 4.5f + 2.3f, ny * 4.5f + 7.1f);

                        float alpha = Mathf.Clamp01((coreRadius - dist) * 9.5f);

                        for (int d = 0; d < droplets.Length; d++)
                        {
                            float dDist = Vector2.Distance(new Vector2(nx, ny), droplets[d]);
                            float dAlpha = Mathf.Clamp01((dropletRadii[d] - dDist) * 16f);
                            alpha = Mathf.Max(alpha, dAlpha);
                        }

                        float shade = Mathf.Lerp(0.46f, 0.14f, Mathf.Clamp01(dist * 1.1f));
                        pixels[y * size + x] = new Color(shade, 0.012f, 0.012f, alpha);
                    }
                }

                tex.SetPixels(pixels);
                tex.Apply();

                byte[] pngBytes = tex.EncodeToPNG();
                Object.DestroyImmediate(tex);
                File.WriteAllBytes(BloodTexPath, pngBytes);
                AssetDatabase.ImportAsset(BloodTexPath, ImportAssetOptions.ForceUpdate);

                TextureImporter importer = AssetImporter.GetAtPath(BloodTexPath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.alphaSource = TextureImporterAlphaSource.FromInput;
                    importer.alphaIsTransparency = true;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.mipmapEnabled = true;
                    importer.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(BloodTexPath);
        }

        private static Material CreateOrLoadBloodDecalMaterial(Texture2D bloodTexture)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(BloodMatPath);
            if (mat == null)
            {
                Shader decalShader = null;
                Material defaultUrpDecal = AssetDatabase.LoadAssetAtPath<Material>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Decal.mat");
                if (defaultUrpDecal != null)
                {
                    decalShader = defaultUrpDecal.shader;
                }

                if (decalShader == null)
                {
                    decalShader = Shader.Find("Shader Graphs/Decal") ?? Shader.Find("Universal Render Pipeline/Lit");
                }

                mat = new Material(decalShader)
                {
                    name = "M_BloodDecal"
                };

                AssetDatabase.CreateAsset(mat, BloodMatPath);
            }

            if (bloodTexture != null)
            {
                if (mat.HasProperty("Base_Map"))
                {
                    mat.SetTexture("Base_Map", bloodTexture);
                }

                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", bloodTexture);
                }
            }

            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", new Color(0.85f, 0.05f, 0.05f, 1f));
            }

            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", 0.72f);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrLoadLitMaterial(string assetPath, Color color, float smoothness)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(litShader)
                {
                    name = Path.GetFileNameWithoutExtension(assetPath)
                };
                AssetDatabase.CreateAsset(mat, assetPath);
            }

            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }
            else if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }

            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", smoothness);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static WeaponData CreateOrUpdateKitchenKnife()
        {
            WeaponData asset = LoadOrCreateAsset<WeaponData>(KnifeAssetPath);
            SerializedObject so = new SerializedObject(asset);

            so.FindProperty("weaponId").stringValue = "weapon_kitchen_knife";
            so.FindProperty("displayName").stringValue = "Kitchen Knife";
            so.FindProperty("category").enumValueIndex = (int)WeaponCategory.BladedLight;
            so.FindProperty("primaryDamageType").enumValueIndex = (int)DamageType.Slash;
            so.FindProperty("defaultSlotIndex").intValue = 1;
            so.FindProperty("description").stringValue = "Fast, whisper-quiet blade inflicting severe arterial bleed wounds and lethal stealth strikes.";

            SetAttackProfile(so.FindProperty("lightAttack"),
                baseDamage: 22f, limbTrauma: 1.05f, bleed: 26f, pain: 16f, impulse: 7f,
                range: 1.95f, hitRadius: 0.14f, windup: 0.05f, active: 0.09f, recovery: 0.18f,
                stamina: 8f, hitstop: 0.032f, shakeIntensity: 0.15f, shakeDuration: 0.09f, noiseRadius: 3.0f);

            SetAttackProfile(so.FindProperty("heavyAttack"),
                baseDamage: 46f, limbTrauma: 1.50f, bleed: 44f, pain: 34f, impulse: 15f,
                range: 2.15f, hitRadius: 0.17f, windup: 0.18f, active: 0.12f, recovery: 0.30f,
                stamina: 20f, hitstop: 0.058f, shakeIntensity: 0.30f, shakeDuration: 0.15f, noiseRadius: 5.0f);

            so.FindProperty("stealthDamageMultiplier").floatValue = 2.0f;
            so.FindProperty("canBreakBarricades").boolValue = false;
            so.FindProperty("usesAmmo").boolValue = false;
            so.FindProperty("magazineCapacity").intValue = 0;
            so.FindProperty("startingAmmo").intValue = 0;
            so.FindProperty("maxReserveAmmo").intValue = 0;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static WeaponData CreateOrUpdateCrowbar()
        {
            WeaponData asset = LoadOrCreateAsset<WeaponData>(CrowbarAssetPath);
            SerializedObject so = new SerializedObject(asset);

            so.FindProperty("weaponId").stringValue = "weapon_crowbar";
            so.FindProperty("displayName").stringValue = "Heavy Crowbar";
            so.FindProperty("category").enumValueIndex = (int)WeaponCategory.HeavyMelee;
            so.FindProperty("primaryDamageType").enumValueIndex = (int)DamageType.Blunt;
            so.FindProperty("defaultSlotIndex").intValue = 2;
            so.FindProperty("description").stringValue = "Brutal forged steel bar. Shatters limbs, disarms targets, breaches barricades, and delivers staggering physics impulse.";

            SetAttackProfile(so.FindProperty("lightAttack"),
                baseDamage: 34f, limbTrauma: 1.55f, bleed: 10f, pain: 28f, impulse: 22f,
                range: 2.25f, hitRadius: 0.18f, windup: 0.14f, active: 0.12f, recovery: 0.28f,
                stamina: 18f, hitstop: 0.055f, shakeIntensity: 0.34f, shakeDuration: 0.15f, noiseRadius: 8.0f);

            SetAttackProfile(so.FindProperty("heavyAttack"),
                baseDamage: 62f, limbTrauma: 2.15f, bleed: 20f, pain: 52f, impulse: 38f,
                range: 2.40f, hitRadius: 0.22f, windup: 0.30f, active: 0.14f, recovery: 0.44f,
                stamina: 32f, hitstop: 0.085f, shakeIntensity: 0.58f, shakeDuration: 0.22f, noiseRadius: 12.0f);

            so.FindProperty("stealthDamageMultiplier").floatValue = 1.45f;
            so.FindProperty("canBreakBarricades").boolValue = true;
            so.FindProperty("barricadeDamageLight").floatValue = 25f;
            so.FindProperty("barricadeDamageHeavy").floatValue = 60f;
            so.FindProperty("usesAmmo").boolValue = false;
            so.FindProperty("magazineCapacity").intValue = 0;
            so.FindProperty("startingAmmo").intValue = 0;
            so.FindProperty("maxReserveAmmo").intValue = 0;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static WeaponData CreateOrUpdatePistol()
        {
            WeaponData asset = LoadOrCreateAsset<WeaponData>(PistolAssetPath);
            SerializedObject so = new SerializedObject(asset);

            so.FindProperty("weaponId").stringValue = "weapon_pistol";
            so.FindProperty("displayName").stringValue = "9mm Pistol";
            so.FindProperty("category").enumValueIndex = (int)WeaponCategory.Firearm;
            so.FindProperty("primaryDamageType").enumValueIndex = (int)DamageType.Ballistic;
            so.FindProperty("defaultSlotIndex").intValue = 3;
            so.FindProperty("description").stringValue = "Rare-ammo sidearm with devastating precision limb lethality and a loud acoustic signature that alerts the entire house.";

            SetAttackProfile(so.FindProperty("lightAttack"),
                baseDamage: 52f, limbTrauma: 1.50f, bleed: 30f, pain: 42f, impulse: 24f,
                range: 45f, hitRadius: 0.03f, windup: 0.0f, active: 0.04f, recovery: 0.26f,
                stamina: 0f, hitstop: 0.035f, shakeIntensity: 0.42f, shakeDuration: 0.14f, noiseRadius: 36.0f);

            SetAttackProfile(so.FindProperty("heavyAttack"),
                baseDamage: 52f, limbTrauma: 1.50f, bleed: 30f, pain: 42f, impulse: 24f,
                range: 45f, hitRadius: 0.03f, windup: 0.0f, active: 0.04f, recovery: 0.26f,
                stamina: 0f, hitstop: 0.035f, shakeIntensity: 0.42f, shakeDuration: 0.14f, noiseRadius: 36.0f);

            so.FindProperty("stealthDamageMultiplier").floatValue = 1.25f;
            so.FindProperty("canBreakBarricades").boolValue = false;
            so.FindProperty("usesAmmo").boolValue = true;
            so.FindProperty("magazineCapacity").intValue = 6;
            so.FindProperty("startingAmmo").intValue = 6;
            so.FindProperty("maxReserveAmmo").intValue = 12;
            so.FindProperty("spreadAngleDegrees").floatValue = 0.85f;
            so.FindProperty("gunshotNoiseRadius").floatValue = 36.0f;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static NPCProfileData CreateOrUpdateDummyProfile()
        {
            NPCProfileData asset = LoadOrCreateAsset<NPCProfileData>(DummyProfilePath);
            SerializedObject so = new SerializedObject(asset);

            so.FindProperty("profileId").stringValue = "npc_combat_dummy";
            so.FindProperty("displayName").stringValue = "Test Target";
            so.FindProperty("archetype").enumValueIndex = (int)NpcArchetype.CorruptTarget;
            so.FindProperty("isPrimaryTarget").boolValue = true;
            so.FindProperty("voiceProfileId").stringValue = "voice_sandbox_dummy";
            so.FindProperty("canFightBack").boolValue = false;

            SerializedProperty limbs = so.FindProperty("limbHealth");
            limbs.FindPropertyRelative("HeadMaxHealth").floatValue = 45f;
            limbs.FindPropertyRelative("TorsoMaxHealth").floatValue = 110f;
            limbs.FindPropertyRelative("LeftArmMaxHealth").floatValue = 50f;
            limbs.FindPropertyRelative("RightArmMaxHealth").floatValue = 50f;
            limbs.FindPropertyRelative("LeftLegMaxHealth").floatValue = 60f;
            limbs.FindPropertyRelative("RightLegMaxHealth").floatValue = 60f;
            limbs.FindPropertyRelative("InjuredThresholdNormalized").floatValue = 0.72f;
            limbs.FindPropertyRelative("CrippledThresholdNormalized").floatValue = 0.35f;

            so.FindProperty("painThresholdToStagger").floatValue = 28f;
            so.FindProperty("painThresholdToIncapacitate").floatValue = 135f;
            so.FindProperty("painDecayPerSecond").floatValue = 2.0f;
            so.FindProperty("bleedResistance").floatValue = 0.05f;
            so.FindProperty("brutalTraumaDamageThreshold").floatValue = 35f;
            so.FindProperty("ragdollMassKg").floatValue = 75f;
            so.FindProperty("activeRagdollSpringStrength").floatValue = 550f;
            so.FindProperty("activeRagdollDamper").floatValue = 42f;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static GameObject BuildAndSavePlayerPrefab(WeaponData[] weapons)
        {
            GameObject root = new GameObject("Player_FPS");
            root.tag = "Player";

            CharacterController cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 45f;

            PlayerInputHandler inputHandler = root.AddComponent<PlayerInputHandler>();
            PlayerController playerController = root.AddComponent<PlayerController>();
            root.AddComponent<HitstopController>();
            WeaponController weaponController = root.AddComponent<WeaponController>();
            root.AddComponent<CombatSystem>();

            // Camera rig: CameraPitchPivot -> CameraShakePivot -> Main Camera -> WeaponSocket
            GameObject pitchPivot = new GameObject("CameraPitchPivot");
            pitchPivot.transform.SetParent(root.transform, false);
            pitchPivot.transform.localPosition = new Vector3(0f, 1.62f, 0f);

            GameObject shakePivot = new GameObject("CameraShakePivot");
            shakePivot.transform.SetParent(pitchPivot.transform, false);
            shakePivot.AddComponent<CameraShakeController>();

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(shakePivot.transform, false);
            Camera cam = camObj.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 150f;
            cam.fieldOfView = 80f;
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<UniversalAdditionalCameraData>();

            GameObject weaponSocket = new GameObject("WeaponSocket");
            weaponSocket.transform.SetParent(camObj.transform, false);
            weaponSocket.transform.localPosition = new Vector3(0.28f, -0.24f, 0.52f);

            // Wire serialized fields
            InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (inputAsset != null)
            {
                SerializedObject inputSo = new SerializedObject(inputHandler);
                inputSo.FindProperty("inputActionsAsset").objectReferenceValue = inputAsset;
                inputSo.ApplyModifiedPropertiesWithoutUndo();
            }

            SerializedObject pcSo = new SerializedObject(playerController);
            pcSo.FindProperty("cameraPitchPivot").objectReferenceValue = pitchPivot.transform;
            pcSo.FindProperty("cameraTransform").objectReferenceValue = camObj.transform;
            pcSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject wcSo = new SerializedObject(weaponController);
            wcSo.FindProperty("weaponSocket").objectReferenceValue = weaponSocket.transform;
            SerializedProperty slotsProp = wcSo.FindProperty("weaponSlots");
            slotsProp.arraySize = weapons.Length;
            for (int i = 0; i < weapons.Length; i++)
            {
                slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = weapons[i];
            }
            wcSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildAndSaveAnatomicalDummyPrefab(
            NPCProfileData profile,
            Material torsoMat,
            Material limbMat,
            Material headMat,
            Material propMat)
        {
            GameObject root = new GameObject("NPC_AnatomicalDummy");
            AnatomicalHealth health = root.AddComponent<AnatomicalHealth>();
            ActiveRagdollController ragdoll = root.AddComponent<ActiveRagdollController>();

            // All joint bones strictly use Vector3.one localScale for clean PhysX ConfigurableJoints and DecalProjectors.
            GameObject torso = CreateArticulatedBone(
                root.transform, "Torso", new Vector3(0f, 1.12f, 0f), mass: 30f, linearDamp: 0.45f, angularDamp: 1.2f);
            BoxCollider torsoCol = torso.AddComponent<BoxCollider>();
            torsoCol.size = new Vector3(0.42f, 0.56f, 0.24f);
            Renderer torsoRend = AddVisualPrimitive(torso.transform, "TorsoMesh", PrimitiveType.Cube, Vector3.zero, new Vector3(0.42f, 0.56f, 0.24f), torsoMat);
            Rigidbody torsoRb = torso.GetComponent<Rigidbody>();
            LimbHitbox torsoHitbox = torso.AddComponent<LimbHitbox>();
            torsoHitbox.Configure(health, LimbType.Torso, 1.0f, torsoRb, torsoRend);

            // Head
            GameObject head = CreateArticulatedBone(
                root.transform, "Head", new Vector3(0f, 1.57f, 0f), mass: 6f, linearDamp: 0.35f, angularDamp: 1.5f);
            SphereCollider headCol = head.AddComponent<SphereCollider>();
            headCol.radius = 0.15f;
            Renderer headRend = AddVisualPrimitive(head.transform, "HeadMesh", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.30f, 0.32f, 0.30f), headMat);
            AddVisualPrimitive(head.transform, "VisorFacingMarker", PrimitiveType.Cube, new Vector3(0f, 0.03f, 0.13f), new Vector3(0.18f, 0.05f, 0.05f), propMat);
            Rigidbody headRb = head.GetComponent<Rigidbody>();
            ConfigurableJoint headJoint = ConnectJoint(head, torsoRb, new Vector3(0f, -0.16f, 0f), 32f, 32f, 35f, 25f);
            LimbHitbox headHitbox = head.AddComponent<LimbHitbox>();
            headHitbox.Configure(health, LimbType.Head, 1.75f, headRb, headRend);

            // Left Arm
            GameObject leftArm = CreateArticulatedBone(
                root.transform, "LeftArm", new Vector3(-0.32f, 1.08f, 0f), mass: 5f, linearDamp: 0.35f, angularDamp: 1.2f);
            CapsuleCollider leftArmCol = leftArm.AddComponent<CapsuleCollider>();
            leftArmCol.radius = 0.085f;
            leftArmCol.height = 0.60f;
            Renderer leftArmRend = AddVisualPrimitive(leftArm.transform, "LeftArmMesh", PrimitiveType.Capsule, Vector3.zero, new Vector3(0.17f, 0.30f, 0.17f), limbMat);
            Rigidbody leftArmRb = leftArm.GetComponent<Rigidbody>();
            ConfigurableJoint leftArmJoint = ConnectJoint(leftArm, torsoRb, new Vector3(0.04f, 0.27f, 0f), 75f, 55f, 45f, 65f);
            LimbHitbox leftArmHitbox = leftArm.AddComponent<LimbHitbox>();
            leftArmHitbox.Configure(health, LimbType.LeftArm, 0.90f, leftArmRb, leftArmRend);

            // Right Arm + Held Baton Prop (visibly disarms on RightArm trauma!)
            GameObject rightArm = CreateArticulatedBone(
                root.transform, "RightArm", new Vector3(0.32f, 1.08f, 0f), mass: 5f, linearDamp: 0.35f, angularDamp: 1.2f);
            CapsuleCollider rightArmCol = rightArm.AddComponent<CapsuleCollider>();
            rightArmCol.radius = 0.085f;
            rightArmCol.height = 0.60f;
            Renderer rightArmRend = AddVisualPrimitive(rightArm.transform, "RightArmMesh", PrimitiveType.Capsule, Vector3.zero, new Vector3(0.17f, 0.30f, 0.17f), limbMat);
            Rigidbody rightArmRb = rightArm.GetComponent<Rigidbody>();
            ConfigurableJoint rightArmJoint = ConnectJoint(rightArm, torsoRb, new Vector3(-0.04f, 0.27f, 0f), 75f, 55f, 45f, 65f);
            LimbHitbox rightArmHitbox = rightArm.AddComponent<LimbHitbox>();
            rightArmHitbox.Configure(health, LimbType.RightArm, 0.90f, rightArmRb, rightArmRend);

            GameObject heldBaton = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            heldBaton.name = "HeldBatonProp";
            heldBaton.transform.SetParent(rightArm.transform, false);
            heldBaton.transform.localPosition = new Vector3(0f, -0.30f, 0.18f);
            heldBaton.transform.localRotation = Quaternion.Euler(78f, 0f, 0f);
            heldBaton.transform.localScale = new Vector3(0.055f, 0.26f, 0.055f);
            Collider batonCol = heldBaton.GetComponent<Collider>();
            if (batonCol != null)
            {
                batonCol.enabled = false;
            }
            Renderer batonRend = heldBaton.GetComponent<Renderer>();
            if (batonRend != null && propMat != null)
            {
                batonRend.sharedMaterial = propMat;
            }

            // Left Leg
            GameObject leftLeg = CreateArticulatedBone(
                root.transform, "LeftLeg", new Vector3(-0.13f, 0.44f, 0f), mass: 12f, linearDamp: 0.4f, angularDamp: 1.2f);
            CapsuleCollider leftLegCol = leftLeg.AddComponent<CapsuleCollider>();
            leftLegCol.radius = 0.10f;
            leftLegCol.height = 0.80f;
            Renderer leftLegRend = AddVisualPrimitive(leftLeg.transform, "LeftLegMesh", PrimitiveType.Capsule, Vector3.zero, new Vector3(0.20f, 0.40f, 0.20f), limbMat);
            Rigidbody leftLegRb = leftLeg.GetComponent<Rigidbody>();
            ConfigurableJoint leftLegJoint = ConnectJoint(leftLeg, torsoRb, new Vector3(0f, 0.39f, 0f), 70f, 45f, 22f, 26f);
            LimbHitbox leftLegHitbox = leftLeg.AddComponent<LimbHitbox>();
            leftLegHitbox.Configure(health, LimbType.LeftLeg, 0.95f, leftLegRb, leftLegRend);

            // Right Leg
            GameObject rightLeg = CreateArticulatedBone(
                root.transform, "RightLeg", new Vector3(0.13f, 0.44f, 0f), mass: 12f, linearDamp: 0.4f, angularDamp: 1.2f);
            CapsuleCollider rightLegCol = rightLeg.AddComponent<CapsuleCollider>();
            rightLegCol.radius = 0.10f;
            rightLegCol.height = 0.80f;
            Renderer rightLegRend = AddVisualPrimitive(rightLeg.transform, "RightLegMesh", PrimitiveType.Capsule, Vector3.zero, new Vector3(0.20f, 0.40f, 0.20f), limbMat);
            Rigidbody rightLegRb = rightLeg.GetComponent<Rigidbody>();
            ConfigurableJoint rightLegJoint = ConnectJoint(rightLeg, torsoRb, new Vector3(0f, 0.39f, 0f), 70f, 45f, 22f, 26f);
            LimbHitbox rightLegHitbox = rightLeg.AddComponent<LimbHitbox>();
            rightLegHitbox.Configure(health, LimbType.RightLeg, 0.95f, rightLegRb, rightLegRend);

            LimbHitbox[] allHitboxes =
            {
                headHitbox, torsoHitbox, leftArmHitbox, rightArmHitbox, leftLegHitbox, rightLegHitbox
            };

            ActiveRagdollController.ArticulatedLimbEntry[] limbEntries =
            {
                new ActiveRagdollController.ArticulatedLimbEntry { Limb = LimbType.Head, Body = headRb, Joint = headJoint, BaseSpringMultiplier = 1.1f },
                new ActiveRagdollController.ArticulatedLimbEntry { Limb = LimbType.LeftArm, Body = leftArmRb, Joint = leftArmJoint, BaseSpringMultiplier = 0.8f },
                new ActiveRagdollController.ArticulatedLimbEntry { Limb = LimbType.RightArm, Body = rightArmRb, Joint = rightArmJoint, BaseSpringMultiplier = 0.85f },
                new ActiveRagdollController.ArticulatedLimbEntry { Limb = LimbType.LeftLeg, Body = leftLegRb, Joint = leftLegJoint, BaseSpringMultiplier = 1.25f },
                new ActiveRagdollController.ArticulatedLimbEntry { Limb = LimbType.RightLeg, Body = rightLegRb, Joint = rightLegJoint, BaseSpringMultiplier = 1.25f }
            };

            health.Configure(profile, "Anatomical Dummy", ragdoll, allHitboxes, heldBaton);
            ragdoll.Configure(profile, torsoRb, limbEntries);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, DummyPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildAndSaveSandboxScene(
            GameObject playerPrefab,
            GameObject dummyPrefab,
            Material bloodDecalMat,
            Material floorMat,
            Material wallMat,
            Material coverMat,
            NPCProfileData dummyProfile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Gritty stylized-grime ambient & directional lighting
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.28f, 0.30f, 0.34f);
            RenderSettings.ambientEquatorColor = new Color(0.16f, 0.16f, 0.18f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.08f, 0.09f);

            GameObject keyLightObj = new GameObject("Directional Light (Key)");
            Light keyLight = keyLightObj.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1.0f, 0.93f, 0.84f);
            keyLight.intensity = 1.85f;
            keyLight.shadows = LightShadows.Soft;
            keyLightObj.transform.rotation = Quaternion.Euler(46f, -32f, 0f);

            // Arena geometry
            GameObject envRoot = new GameObject("Environment");
            CreateStaticBox(envRoot.transform, "Floor", new Vector3(0f, -0.25f, 0f), new Vector3(30f, 0.5f, 30f), floorMat);
            CreateStaticBox(envRoot.transform, "Wall_North", new Vector3(0f, 2.5f, 15f), new Vector3(30f, 5f, 0.5f), wallMat);
            CreateStaticBox(envRoot.transform, "Wall_South", new Vector3(0f, 2.5f, -15f), new Vector3(30f, 5f, 0.5f), wallMat);
            CreateStaticBox(envRoot.transform, "Wall_East", new Vector3(15f, 2.5f, 0f), new Vector3(0.5f, 5f, 30f), wallMat);
            CreateStaticBox(envRoot.transform, "Wall_West", new Vector3(-15f, 2.5f, 0f), new Vector3(0.5f, 5f, 30f), wallMat);

            // Concrete blood-splatter backstop walls right behind each dummy
            CreateStaticBox(envRoot.transform, "SplatterBackstop_Left", new Vector3(-3.2f, 1.5f, 4.4f), new Vector3(2.4f, 3.0f, 0.35f), wallMat);
            CreateStaticBox(envRoot.transform, "SplatterBackstop_Center", new Vector3(0f, 1.5f, 5.4f), new Vector3(2.6f, 3.0f, 0.35f), wallMat);
            CreateStaticBox(envRoot.transform, "SplatterBackstop_Right", new Vector3(3.2f, 1.5f, 4.4f), new Vector3(2.4f, 3.0f, 0.35f), wallMat);

            // Tactical waist-high cover & crouch clearance tunnel for player controller tests
            CreateStaticBox(envRoot.transform, "Cover_LowBlock_Left", new Vector3(-4.5f, 0.55f, -1.8f), new Vector3(2.2f, 1.1f, 0.8f), coverMat);
            CreateStaticBox(envRoot.transform, "Cover_LowBlock_Right", new Vector3(4.5f, 0.55f, -1.8f), new Vector3(2.2f, 1.1f, 0.8f), coverMat);
            CreateStaticBox(envRoot.transform, "CrouchTest_Overhang", new Vector3(-8.5f, 1.55f, 0f), new Vector3(3.0f, 0.3f, 4.0f), coverMat);

            // Systems: Pooled URP Blood Decal Manager & Sandbox HUD
            GameObject systemsRoot = new GameObject("Systems");

            GameObject bloodPoolObj = new GameObject("BloodDecalPool");
            bloodPoolObj.transform.SetParent(systemsRoot.transform, false);
            BloodDecalPool decalPool = bloodPoolObj.AddComponent<BloodDecalPool>();
            decalPool.SetDecalMaterial(bloodDecalMat);

            GameObject hudObj = new GameObject("SandboxCombatHud");
            hudObj.transform.SetParent(systemsRoot.transform, false);
            hudObj.AddComponent<SandboxCombatHud>();

            // Player spawn
            GameObject playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            playerInstance.transform.position = new Vector3(0f, 0.05f, -4.5f);
            playerInstance.transform.rotation = Quaternion.identity;

            // 3 Articulated Active Ragdoll Test Dummies
            SpawnDummy(dummyPrefab, scene, "Dummy_Alpha (Knife/Bleed)", new Vector3(-3.2f, 0.02f, 2.2f), Quaternion.Euler(0f, 180f, 0f), dummyProfile);
            SpawnDummy(dummyPrefab, scene, "Dummy_Bravo (Crowbar/Limbs)", new Vector3(0.0f, 0.02f, 3.2f), Quaternion.Euler(0f, 180f, 0f), dummyProfile);
            SpawnDummy(dummyPrefab, scene, "Dummy_Charlie (Pistol/Head)", new Vector3(3.2f, 0.02f, 2.2f), Quaternion.Euler(0f, 180f, 0f), dummyProfile);

            EditorSceneManager.SaveScene(scene, SandboxScenePath);
            AddSceneToBuildSettingsIfMissing(SandboxScenePath);
        }

        private static void SpawnDummy(
            GameObject dummyPrefab,
            Scene scene,
            string instanceName,
            Vector3 position,
            Quaternion rotation,
            NPCProfileData profile)
        {
            GameObject dummy = (GameObject)PrefabUtility.InstantiatePrefab(dummyPrefab, scene);
            dummy.name = instanceName;
            dummy.transform.position = position;
            dummy.transform.rotation = rotation;

            AnatomicalHealth health = dummy.GetComponent<AnatomicalHealth>();
            if (health != null)
            {
                SerializedObject so = new SerializedObject(health);
                so.FindProperty("profileData").objectReferenceValue = profile;
                so.FindProperty("displayNameOverride").stringValue = instanceName;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static GameObject CreateArticulatedBone(
            Transform parent,
            string boneName,
            Vector3 localPos,
            float mass,
            float linearDamp,
            float angularDamp)
        {
            GameObject bone = new GameObject(boneName);
            bone.transform.SetParent(parent, false);
            bone.transform.localPosition = localPos;
            bone.transform.localRotation = Quaternion.identity;
            bone.transform.localScale = Vector3.one;

            Rigidbody rb = bone.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.linearDamping = linearDamp;
            rb.angularDamping = angularDamp;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            return bone;
        }

        private static Renderer AddVisualPrimitive(
            Transform parent,
            string meshName,
            PrimitiveType primitive,
            Vector3 localPos,
            Vector3 localScale,
            Material material)
        {
            GameObject visual = GameObject.CreatePrimitive(primitive);
            visual.name = meshName;
            visual.transform.SetParent(parent, false);
            visual.transform.localPosition = localPos;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = localScale;

            Collider col = visual.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }

            Renderer renderer = visual.GetComponent<Renderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            return renderer;
        }

        private static ConfigurableJoint ConnectJoint(
            GameObject childBone,
            Rigidbody connectedParent,
            Vector3 localAnchor,
            float lowX,
            float highX,
            float limitY,
            float limitZ)
        {
            ConfigurableJoint joint = childBone.AddComponent<ConfigurableJoint>();
            joint.connectedBody = connectedParent;
            joint.autoConfigureConnectedAnchor = true;
            joint.anchor = localAnchor;

            joint.xMotion = ConfigurableJointMotion.Locked;
            joint.yMotion = ConfigurableJointMotion.Locked;
            joint.zMotion = ConfigurableJointMotion.Locked;

            joint.angularXMotion = ConfigurableJointMotion.Limited;
            joint.angularYMotion = ConfigurableJointMotion.Limited;
            joint.angularZMotion = ConfigurableJointMotion.Limited;

            joint.lowAngularXLimit = new SoftJointLimit { limit = -lowX };
            joint.highAngularXLimit = new SoftJointLimit { limit = highX };
            joint.angularYLimit = new SoftJointLimit { limit = limitY };
            joint.angularZLimit = new SoftJointLimit { limit = limitZ };

            joint.rotationDriveMode = RotationDriveMode.Slerp;
            joint.slerpDrive = new JointDrive
            {
                positionSpring = 550f,
                positionDamper = 42f,
                maximumForce = 2000f
            };
            joint.enableCollision = false;
            joint.enablePreprocessing = false;

            return joint;
        }

        private static void CreateStaticBox(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.isStatic = true;
            box.transform.SetParent(parent, false);
            box.transform.position = position;
            box.transform.localScale = scale;

            Renderer rend = box.GetComponent<Renderer>();
            if (rend != null && material != null)
            {
                rend.sharedMaterial = material;
            }
        }

        private static T LoadOrCreateAsset<T>(string assetPath) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            return asset;
        }

        private static void SetAttackProfile(
            SerializedProperty prop,
            float baseDamage,
            float limbTrauma,
            float bleed,
            float pain,
            float impulse,
            float range,
            float hitRadius,
            float windup,
            float active,
            float recovery,
            float stamina,
            float hitstop,
            float shakeIntensity,
            float shakeDuration,
            float noiseRadius)
        {
            prop.FindPropertyRelative("BaseDamage").floatValue = baseDamage;
            prop.FindPropertyRelative("LimbTraumaMultiplier").floatValue = limbTrauma;
            prop.FindPropertyRelative("BleedSeverity").floatValue = bleed;
            prop.FindPropertyRelative("PainImpulse").floatValue = pain;
            prop.FindPropertyRelative("PhysicsImpulseForce").floatValue = impulse;
            prop.FindPropertyRelative("Range").floatValue = range;
            prop.FindPropertyRelative("HitRadius").floatValue = hitRadius;
            prop.FindPropertyRelative("WindupSeconds").floatValue = windup;
            prop.FindPropertyRelative("ActiveWindowSeconds").floatValue = active;
            prop.FindPropertyRelative("RecoverySeconds").floatValue = recovery;
            prop.FindPropertyRelative("StaminaCost").floatValue = stamina;
            prop.FindPropertyRelative("HitstopSeconds").floatValue = hitstop;
            prop.FindPropertyRelative("CameraShakeIntensity").floatValue = shakeIntensity;
            prop.FindPropertyRelative("CameraShakeDuration").floatValue = shakeDuration;
            prop.FindPropertyRelative("NoiseRadius").floatValue = noiseRadius;
        }

        private static void AddSceneToBuildSettingsIfMissing(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == scenePath)
                {
                    return;
                }
            }

            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
