using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Eldren.Environment;
using Eldren.Visuals;

namespace Eldren.Editor
{
    /// <summary>
    /// Aplica de forma não-destrutiva o Skybox, Fog, Volume Profile, Vento Global e
    /// SkyRegionTriggers nos LocationAnchors da cena aberta (Eldren_Overworld),
    /// sem alterar terreno, construções, NPCs ou lógica existente.
    /// </summary>
    public static class ApplyVisualsToOverworld
    {
        [MenuItem("Tools/MMORPG/Aplicar Visual na Cena Aberta (Nao-Destrutivo)")]
        public static void ApplyToActiveScene()
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            if (!activeScene.IsValid() || !activeScene.isLoaded)
            {
                Debug.LogError("[ApplyVisualsToOverworld] Nenhuma cena válida está aberta.");
                return;
            }

            // 1. Skybox Material + Fog + Sun
            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sky/M_StylizedSkybox.mat");
            if (skyMat == null)
            {
                Debug.LogError("[ApplyVisualsToOverworld] M_StylizedSkybox.mat não encontrado em Assets/Materials/Sky.");
                return;
            }

            RenderSettings.skybox = skyMat;
            RenderSettings.fog = true;
            RenderSettings.ambientMode = AmbientMode.Trilight;

            Light sunLight = FindDirectionalLight();
            if (sunLight != null)
            {
                RenderSettings.sun = sunLight;
            }

            // 2. Ativa Post-Processing e Skybox na Câmera Principal
            Camera mainCam = Camera.main;
            if (mainCam == null)
                mainCam = Object.FindFirstObjectByType<Camera>();

            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.Skybox;
                var urpCam = mainCam.GetComponent<UniversalAdditionalCameraData>();
                if (urpCam == null)
                    urpCam = Undo.AddComponent<UniversalAdditionalCameraData>(mainCam.gameObject);
                urpCam.renderPostProcessing = true;
                EditorUtility.SetDirty(mainCam.gameObject);
            }

            // 3. Global Volume com AnimeToonVolumeProfile
            VolumeProfile volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/Visuals/AnimeToonVolumeProfile.asset");
            if (volumeProfile != null)
            {
                Volume existingVol = Object.FindFirstObjectByType<Volume>();
                if (existingVol == null)
                {
                    var volGo = new GameObject("Global Volume");
                    Undo.RegisterCreatedObjectUndo(volGo, "Create Global Volume");
                    existingVol = volGo.AddComponent<Volume>();
                }
                existingVol.isGlobal = true;
                existingVol.sharedProfile = volumeProfile;
                EditorUtility.SetDirty(existingVol.gameObject);
            }

            // 4. EnvironmentControllers (SkyRegionController + GlobalWindController + ToonRegionVisuals)
            SkyPreset valebruma = AssetDatabase.LoadAssetAtPath<SkyPreset>("Assets/Settings/SkyPresets/Valebruma.asset");
            SkyPreset mercado = AssetDatabase.LoadAssetAtPath<SkyPreset>("Assets/Settings/SkyPresets/MercadoDasSombras.asset");
            SkyPreset floresta = AssetDatabase.LoadAssetAtPath<SkyPreset>("Assets/Settings/SkyPresets/FlorestaDosSussurros.asset");
            SkyPreset mina = AssetDatabase.LoadAssetAtPath<SkyPreset>("Assets/Settings/SkyPresets/MinaDePedraluz.asset");
            SkyPreset ruinas = AssetDatabase.LoadAssetAtPath<SkyPreset>("Assets/Settings/SkyPresets/RuinasDeKaelThar.asset");

            SkyRegionController skyCtrl = Object.FindFirstObjectByType<SkyRegionController>();
            GlobalWindController windCtrl = Object.FindFirstObjectByType<GlobalWindController>();
            ToonRegionVisuals regionVisuals = Object.FindFirstObjectByType<ToonRegionVisuals>();

            GameObject envGo = skyCtrl != null ? skyCtrl.gameObject : GameObject.Find("EnvironmentControllers");
            if (envGo == null)
            {
                envGo = new GameObject("EnvironmentControllers");
                Undo.RegisterCreatedObjectUndo(envGo, "Create EnvironmentControllers");
            }

            if (skyCtrl == null) skyCtrl = Undo.AddComponent<SkyRegionController>(envGo);
            if (windCtrl == null) windCtrl = Undo.AddComponent<GlobalWindController>(envGo);
            if (regionVisuals == null) regionVisuals = Undo.AddComponent<ToonRegionVisuals>(envGo);

            var skySo = new SerializedObject(skyCtrl);
            skySo.FindProperty("skyboxMaterial").objectReferenceValue = skyMat;
            if (sunLight != null)
                skySo.FindProperty("directionalLight").objectReferenceValue = sunLight;
            skySo.FindProperty("defaultPreset").objectReferenceValue = valebruma;
            skySo.ApplyModifiedProperties();

            var visSo = new SerializedObject(regionVisuals);
            visSo.FindProperty("skyController").objectReferenceValue = skyCtrl;
            visSo.FindProperty("windController").objectReferenceValue = windCtrl;
            var presetsProp = visSo.FindProperty("regionPresets");
            presetsProp.arraySize = 5;
            presetsProp.GetArrayElementAtIndex(0).objectReferenceValue = valebruma;
            presetsProp.GetArrayElementAtIndex(1).objectReferenceValue = mercado;
            presetsProp.GetArrayElementAtIndex(2).objectReferenceValue = floresta;
            presetsProp.GetArrayElementAtIndex(3).objectReferenceValue = mina;
            presetsProp.GetArrayElementAtIndex(4).objectReferenceValue = ruinas;
            visSo.ApplyModifiedProperties();

            if (valebruma != null)
                skyCtrl.ApplyPresetImmediate(valebruma);
            windCtrl.ApplyClimatePreset(GlobalWindController.WindClimatePreset.ValebrumaCalm, 0f);

            // 5. Configura SkyRegionTriggers nos LocationAnchors existentes
            int triggersConfigured = 0;
            LocationAnchor[] anchors = Object.FindObjectsByType<LocationAnchor>(FindObjectsSortMode.None);
            foreach (var anchor in anchors)
            {
                SkyPreset preset = ResolvePresetForAnchor(anchor, valebruma, mercado, floresta, mina, ruinas);
                if (preset == null)
                    continue;

                var sphere = anchor.GetComponent<SphereCollider>();
                if (sphere == null)
                    sphere = Undo.AddComponent<SphereCollider>(anchor.gameObject);
                sphere.isTrigger = true;
                sphere.radius = Mathf.Max(5f, anchor.radius);

                var trigger = anchor.GetComponent<SkyRegionTrigger>();
                if (trigger == null)
                    trigger = Undo.AddComponent<SkyRegionTrigger>(anchor.gameObject);

                var trigSo = new SerializedObject(trigger);
                trigSo.FindProperty("preset").objectReferenceValue = preset;
                trigSo.FindProperty("playerTag").stringValue = "Player";
                trigSo.FindProperty("transitionDuration").floatValue = 2.5f;
                trigSo.ApplyModifiedProperties();

                EditorUtility.SetDirty(anchor.gameObject);
                triggersConfigured++;
            }

            DynamicGI.UpdateEnvironment();
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);

            Debug.Log($"[ApplyVisualsToOverworld] Visual aplicado em '{activeScene.name}'! Skybox, Global Volume, Vento e {triggersConfigured} SkyRegionTriggers configurados e cena salva.");
        }

        private static Light FindDirectionalLight()
        {
            if (RenderSettings.sun != null && RenderSettings.sun.type == LightType.Directional)
                return RenderSettings.sun;

            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.type == LightType.Directional)
                    return light;
            }
            return null;
        }

        private static SkyPreset ResolvePresetForAnchor(
            LocationAnchor anchor,
            SkyPreset valebruma,
            SkyPreset mercado,
            SkyPreset floresta,
            SkyPreset mina,
            SkyPreset ruinas)
        {
            string key = $"{anchor.id} {anchor.name}".ToLowerInvariant();
            if (key.Contains("village") || key.Contains("valebruma")) return valebruma;
            if (key.Contains("shadow") || key.Contains("market") || key.Contains("mercado")) return mercado;
            if (key.Contains("forest") || key.Contains("floresta")) return floresta;
            if (key.Contains("mine") || key.Contains("mina") || key.Contains("pedraluz")) return mina;
            if (key.Contains("ruin") || key.Contains("kael")) return ruinas;
            return null;
        }
    }
}
