using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Eldren.Environment;

namespace Eldren.Editor
{
    [InitializeOnLoad]
    public static class SkySetupEditor
    {
        private const string ShaderName = "Eldren/Environment/StylizedSkybox";
        private const string MaterialPath = "Assets/Materials/Sky/M_StylizedSkybox.mat";
        private const string PresetsFolder = "Assets/Settings/SkyPresets";

        static SkySetupEditor()
        {
            EditorApplication.delayCall += () =>
            {
                if (AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) == null)
                {
                    SetupAll();
                }
            };
        }

        [MenuItem("Eldren/Environment/Setup Stylized Skybox & Presets")]
        public static void SetupAll()
        {
            Shader skyShader = Shader.Find(ShaderName);
            if (skyShader == null)
            {
                Debug.LogError($"[SkySetupEditor] Shader '{ShaderName}' not found. Make sure StylizedSkybox.shader compiled without errors.");
                return;
            }

            EnsureFolder("Assets/Materials/Sky");
            EnsureFolder(PresetsFolder);

            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (skyMat == null)
            {
                skyMat = new Material(skyShader);
                AssetDatabase.CreateAsset(skyMat, MaterialPath);
            }
            else if (skyMat.shader != skyShader)
            {
                skyMat.shader = skyShader;
                EditorUtility.SetDirty(skyMat);
            }

            SkyPreset valebruma = CreateValebruma();
            CreateMercadoDasSombras();
            CreateFlorestaDosSussurros();
            CreateMinaDePedraluz();
            CreateRuinasDeKaelThar();

            // Apply Skybox Material to active scene's Lighting > Environment
            RenderSettings.skybox = skyMat;
            RenderSettings.fog = true;
            RenderSettings.ambientMode = AmbientMode.Trilight;

            // Ensure a SkyRegionController exists in the active scene
            SkyRegionController controller = UnityEngine.Object.FindFirstObjectByType<SkyRegionController>();
            if (controller == null)
            {
                var go = new GameObject("SkyRegionController");
                controller = go.AddComponent<SkyRegionController>();
                Undo.RegisterCreatedObjectUndo(go, "Create SkyRegionController");
            }

            var serialized = new SerializedObject(controller);
            serialized.FindProperty("skyboxMaterial").objectReferenceValue = skyMat;
            serialized.FindProperty("defaultPreset").objectReferenceValue = valebruma;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            controller.ApplyPresetImmediate(valebruma);
            DynamicGI.UpdateEnvironment();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = skyMat;
            Debug.Log("[SkySetupEditor] Stylized Skybox Material, 5 regional SkyPresets, and SkyRegionController configured successfully!");
        }

        private static SkyPreset CreateOrUpdatePreset(string fileName, Action<SkyPreset> configure)
        {
            string path = $"{PresetsFolder}/{fileName}.asset";
            SkyPreset preset = AssetDatabase.LoadAssetAtPath<SkyPreset>(path);
            if (preset == null)
            {
                preset = ScriptableObject.CreateInstance<SkyPreset>();
                configure(preset);
                AssetDatabase.CreateAsset(preset, path);
            }
            else
            {
                configure(preset);
                EditorUtility.SetDirty(preset);
            }
            return preset;
        }

        private static SkyPreset CreateValebruma()
        {
            return CreateOrUpdatePreset("Valebruma", p =>
            {
                // Manhã clara: topo azul-claro suave, horizonte e névoa azul-pálidos, sol quente, nuvens creme com sombra lavanda-suave
                p.zenithColor = new Color(0.36f, 0.64f, 0.90f, 1f);
                p.midColor = new Color(0.66f, 0.84f, 0.95f, 1f);
                p.horizonColor = new Color(0.86f, 0.93f, 0.98f, 1f);
                p.groundColor = new Color(0.48f, 0.44f, 0.39f, 1f);
                p.horizonHeight = 0f;
                p.horizonSmoothness = 0.38f;
                p.zenithSmoothness = 0.55f;

                p.horizonGlowColor = new Color(1.0f, 0.78f, 0.48f, 1f);
                p.horizonGlowIntensity = 0.30f;
                p.horizonGlowPower = 5.0f;

                p.sunColor = new Color(1.0f, 0.96f, 0.84f, 1f);
                p.sunIntensity = 1.65f;
                p.sunHaloColor = new Color(1.0f, 0.84f, 0.54f, 1f);
                p.sunHaloIntensity = 0.60f;

                p.cloudLitColor = new Color(1.0f, 0.97f, 0.90f, 1f);
                p.cloudShadowColor = new Color(0.71f, 0.66f, 0.84f, 1f);
                p.cloudCoverage = 0.45f;
                p.cloudScale = 2.1f;
                p.cloudSpeed = new Vector2(0.012f, 0.005f);

                p.starsColor = new Color(0.95f, 0.97f, 1f, 1f);
                p.starsIntensity = 0f;

                p.directionalLightColor = new Color(1.0f, 0.93f, 0.79f, 1f);
                p.directionalLightIntensity = 1.35f;
                p.fogColor = new Color(0.72f, 0.85f, 0.96f, 1f);

                p.overrideAmbientLight = true;
                p.ambientSkyColor = new Color(0.62f, 0.80f, 1.00f, 1f);
                p.ambientEquatorColor = new Color(0.86f, 0.90f, 0.88f, 1f);
                p.ambientGroundColor = new Color(0.31f, 0.35f, 0.46f, 1f);

                p.toonShadowTint = new Color(0.42f, 0.44f, 0.60f, 1f); // Azul-lavanda suave
                p.toonShadowInfluence = 1f;
            });
        }

        private static SkyPreset CreateMercadoDasSombras()
        {
            return CreateOrUpdatePreset("MercadoDasSombras", p =>
            {
                // Entardecer: topo azul-índigo/roxo, horizonte âmbar-alaranjado, nuvens roxo-escuro com borda dourada e estrelas discretas
                p.zenithColor = new Color(0.14f, 0.13f, 0.34f, 1f);
                p.midColor = new Color(0.39f, 0.24f, 0.47f, 1f);
                p.horizonColor = new Color(0.95f, 0.52f, 0.24f, 1f);
                p.groundColor = new Color(0.18f, 0.14f, 0.22f, 1f);
                p.horizonHeight = 0.02f;
                p.horizonSmoothness = 0.40f;
                p.zenithSmoothness = 0.52f;

                p.horizonGlowColor = new Color(1.0f, 0.55f, 0.20f, 1f);
                p.horizonGlowIntensity = 0.65f;
                p.horizonGlowPower = 4.2f;

                p.sunColor = new Color(1.0f, 0.78f, 0.45f, 1f);
                p.sunIntensity = 1.45f;
                p.sunHaloColor = new Color(1.0f, 0.52f, 0.24f, 1f);
                p.sunHaloIntensity = 0.80f;

                p.cloudLitColor = new Color(0.98f, 0.76f, 0.42f, 1f);
                p.cloudShadowColor = new Color(0.24f, 0.16f, 0.34f, 1f);
                p.cloudCoverage = 0.50f;
                p.cloudScale = 2.4f;
                p.cloudSpeed = new Vector2(0.016f, 0.004f);

                p.starsColor = new Color(0.98f, 0.94f, 0.88f, 1f);
                p.starsIntensity = 0.55f;

                p.directionalLightColor = new Color(1.0f, 0.66f, 0.38f, 1f);
                p.directionalLightIntensity = 1.05f;
                p.fogColor = new Color(0.76f, 0.45f, 0.32f, 1f);

                p.overrideAmbientLight = true;
                p.ambientSkyColor = new Color(0.29f, 0.24f, 0.46f, 1f);
                p.ambientEquatorColor = new Color(0.72f, 0.44f, 0.32f, 1f);
                p.ambientGroundColor = new Color(0.18f, 0.14f, 0.20f, 1f);

                p.toonShadowTint = new Color(0.29f, 0.23f, 0.42f, 1f); // Roxo-índigo de entardecer
                p.toonShadowInfluence = 1f;
            });
        }

        private static SkyPreset CreateFlorestaDosSussurros()
        {
            return CreateOrUpdatePreset("FlorestaDosSussurros", p =>
            {
                // Luz filtrada: topo azul-esverdeado suave, horizonte verde-claro brumoso
                p.zenithColor = new Color(0.24f, 0.52f, 0.58f, 1f);
                p.midColor = new Color(0.46f, 0.72f, 0.69f, 1f);
                p.horizonColor = new Color(0.74f, 0.88f, 0.75f, 1f);
                p.groundColor = new Color(0.26f, 0.34f, 0.28f, 1f);
                p.horizonHeight = 0f;
                p.horizonSmoothness = 0.42f;
                p.zenithSmoothness = 0.58f;

                p.horizonGlowColor = new Color(0.76f, 0.92f, 0.72f, 1f);
                p.horizonGlowIntensity = 0.25f;
                p.horizonGlowPower = 4.5f;

                p.sunColor = new Color(0.98f, 0.99f, 0.86f, 1f);
                p.sunIntensity = 1.35f;
                p.sunHaloColor = new Color(0.78f, 0.94f, 0.74f, 1f);
                p.sunHaloIntensity = 0.50f;

                p.cloudLitColor = new Color(0.92f, 0.98f, 0.92f, 1f);
                p.cloudShadowColor = new Color(0.50f, 0.66f, 0.64f, 1f);
                p.cloudCoverage = 0.52f;
                p.cloudScale = 2.0f;
                p.cloudSpeed = new Vector2(0.009f, 0.004f);

                p.starsColor = new Color(0.90f, 0.98f, 0.95f, 1f);
                p.starsIntensity = 0f;

                p.directionalLightColor = new Color(0.88f, 0.97f, 0.84f, 1f);
                p.directionalLightIntensity = 1.15f;
                p.fogColor = new Color(0.68f, 0.83f, 0.72f, 1f);

                p.overrideAmbientLight = true;
                p.ambientSkyColor = new Color(0.42f, 0.64f, 0.62f, 1f);
                p.ambientEquatorColor = new Color(0.64f, 0.78f, 0.68f, 1f);
                p.ambientGroundColor = new Color(0.24f, 0.31f, 0.25f, 1f);

                p.toonShadowTint = new Color(0.24f, 0.37f, 0.39f, 1f); // Azul-esverdeado filtrado
                p.toonShadowInfluence = 1f;
            });
        }

        private static SkyPreset CreateMinaDePedraluz()
        {
            return CreateOrUpdatePreset("MinaDePedraluz", p =>
            {
                // Alpino ensolarado: topo azul-celeste limpo, horizonte azul-gelo bem claro
                p.zenithColor = new Color(0.18f, 0.50f, 0.88f, 1f);
                p.midColor = new Color(0.48f, 0.76f, 0.96f, 1f);
                p.horizonColor = new Color(0.84f, 0.94f, 0.99f, 1f);
                p.groundColor = new Color(0.42f, 0.48f, 0.54f, 1f);
                p.horizonHeight = 0f;
                p.horizonSmoothness = 0.34f;
                p.zenithSmoothness = 0.55f;

                p.horizonGlowColor = new Color(0.88f, 0.96f, 1.0f, 1f);
                p.horizonGlowIntensity = 0.18f;
                p.horizonGlowPower = 6.0f;

                p.sunColor = new Color(1.0f, 0.99f, 0.94f, 1f);
                p.sunIntensity = 1.85f;
                p.sunHaloColor = new Color(0.85f, 0.94f, 1.0f, 1f);
                p.sunHaloIntensity = 0.45f;

                p.cloudLitColor = new Color(1.0f, 1.0f, 1.0f, 1f);
                p.cloudShadowColor = new Color(0.66f, 0.78f, 0.90f, 1f);
                p.cloudCoverage = 0.34f;
                p.cloudScale = 2.5f;
                p.cloudSpeed = new Vector2(0.018f, 0.007f);

                p.starsColor = new Color(0.95f, 0.97f, 1f, 1f);
                p.starsIntensity = 0f;

                p.directionalLightColor = new Color(1.0f, 0.98f, 0.93f, 1f);
                p.directionalLightIntensity = 1.50f;
                p.fogColor = new Color(0.82f, 0.92f, 0.98f, 1f);

                p.overrideAmbientLight = true;
                p.ambientSkyColor = new Color(0.46f, 0.70f, 0.94f, 1f);
                p.ambientEquatorColor = new Color(0.78f, 0.88f, 0.96f, 1f);
                p.ambientGroundColor = new Color(0.35f, 0.40f, 0.46f, 1f);

                p.toonShadowTint = new Color(0.36f, 0.48f, 0.65f, 1f); // Azul-gelo alpino
                p.toonShadowInfluence = 1f;
            });
        }

        private static SkyPreset CreateRuinasDeKaelThar()
        {
            return CreateOrUpdatePreset("RuinasDeKaelThar", p =>
            {
                // Alpino dramático: topo azul-ardósia frio, horizonte cinza-azulado pálido com nuvens mais carregadas
                p.zenithColor = new Color(0.18f, 0.25f, 0.36f, 1f);
                p.midColor = new Color(0.37f, 0.45f, 0.55f, 1f);
                p.horizonColor = new Color(0.68f, 0.75f, 0.82f, 1f);
                p.groundColor = new Color(0.24f, 0.27f, 0.32f, 1f);
                p.horizonHeight = 0f;
                p.horizonSmoothness = 0.40f;
                p.zenithSmoothness = 0.50f;

                p.horizonGlowColor = new Color(0.72f, 0.80f, 0.88f, 1f);
                p.horizonGlowIntensity = 0.16f;
                p.horizonGlowPower = 5.0f;

                p.sunColor = new Color(0.92f, 0.95f, 1.0f, 1f);
                p.sunIntensity = 1.10f;
                p.sunHaloColor = new Color(0.70f, 0.78f, 0.88f, 1f);
                p.sunHaloIntensity = 0.35f;

                p.cloudLitColor = new Color(0.78f, 0.83f, 0.89f, 1f);
                p.cloudShadowColor = new Color(0.34f, 0.40f, 0.50f, 1f);
                p.cloudCoverage = 0.68f;
                p.cloudScale = 1.85f;
                p.cloudSpeed = new Vector2(0.024f, 0.010f);

                p.starsColor = new Color(0.88f, 0.93f, 1f, 1f);
                p.starsIntensity = 0.15f;

                p.directionalLightColor = new Color(0.82f, 0.88f, 0.96f, 1f);
                p.directionalLightIntensity = 0.95f;
                p.fogColor = new Color(0.64f, 0.71f, 0.78f, 1f);

                p.overrideAmbientLight = true;
                p.ambientSkyColor = new Color(0.34f, 0.42f, 0.54f, 1f);
                p.ambientEquatorColor = new Color(0.56f, 0.62f, 0.70f, 1f);
                p.ambientGroundColor = new Color(0.22f, 0.25f, 0.30f, 1f);

                p.toonShadowTint = new Color(0.27f, 0.33f, 0.43f, 1f); // Azul-ardósia frio
                p.toonShadowInfluence = 1f;
            });
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
                return;

            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
