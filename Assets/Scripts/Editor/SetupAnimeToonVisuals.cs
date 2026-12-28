using System;
using System.IO;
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
    /// Ferramenta de Editor para gerar o perfil de pós-processamento URP, textura Ramp 3 faixas,
    /// materiais Toon base e a cena de teste visual (VisualTestScene).
    /// </summary>
    public static class SetupAnimeToonVisuals
    {
        private const string ToonShaderName = "Eldren/Toon/ToonStylized";
        private const string CharacterShaderName = "Eldren/Toon/ToonAnimeCharacter";
        private const string VisualsFolder = "Assets/Settings/Visuals";
        private const string MaterialsFolder = "Assets/Materials/Toon";
        private const string ScenesFolder = "Assets/Scenes";

        private const string RampPath = VisualsFolder + "/ToonRamp_3Band.png";
        private const string FaceMapPath = VisualsFolder + "/FaceShadow_Default.png";
        private const string VolumeProfilePath = VisualsFolder + "/AnimeToonVolumeProfile.asset";
        private const string TestScenePath = ScenesFolder + "/VisualTestScene.unity";

        private static readonly Color ShadowTint = new Color(0.553f, 0.620f, 0.784f, 1f);  // #8D9EC8
        private static readonly Color OutlineWarm = new Color(0.275f, 0.224f, 0.212f, 1f); // #463936
        private static readonly Color OutlineCool = new Color(0.227f, 0.275f, 0.376f, 1f); // #3A4660
        private static readonly Color RimGold = new Color(1f, 0.957f, 0.851f, 1f);

        [MenuItem("Tools/MMORPG/Setup Estilo Visual")]
        public static void RunSetup()
        {
            // A cena de teste substitui a que está aberta: oferece salvar e volta para ela no fim
            string previousScene = EditorSceneManager.GetActiveScene().path;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Shader toonShader = Shader.Find(ToonShaderName);
            Shader characterShader = Shader.Find(CharacterShaderName);
            if (toonShader == null || characterShader == null)
            {
                Debug.LogError($"[SetupAnimeToonVisuals] Shader '{ToonShaderName}' ou '{CharacterShaderName}' não encontrado. Verifique erros de compilação no Console.");
                return;
            }

            EnsureFolder(VisualsFolder);
            EnsureFolder(MaterialsFolder);
            EnsureFolder(ScenesFolder);

            // Gera o céu e os presets só quando faltam, para não desfazer ajustes manuais neles
            if (AssetDatabase.FindAssets("t:SkyPreset", new[] { "Assets/Settings" }).Length < 5)
                SkySetupEditor.SetupAll();

            // 1. Textura Ramp padrão de 3 faixas (64x4, Point + Clamp)
            Texture2D rampTex = CreateOrUpdateRampTexture();
            Texture2D faceMap = CreateOrUpdateFaceMap();

            // 2. VolumeProfile global (Bloom discreto + Color Adjustments + Tonemapping Neutral)
            VolumeProfile volumeProfile = CreateOrUpdateVolumeProfile();

            // 3. Materiais base de exemplo
            Material matCharacter = CreateOrUpdateMaterial("Mat_Character_Base", toonShader, m =>
            {
                m.SetFloat("_EnvironmentMode", 0f);
                m.SetColor("_BaseColor", new Color(0.86f, 0.72f, 0.58f, 1f));
                m.SetFloat("_ShadowThreshold", 0.12f);
                m.SetFloat("_ShadowSmoothness", 0.03f);
                m.SetFloat("_MidBandThreshold", 0.54f);
                m.SetFloat("_MidBandStrength", 0.35f);
                m.SetFloat("_UseRampTex", 1f);
                m.EnableKeyword("_USE_RAMP_TEX");
                m.SetTexture("_RampTex", rampTex);
                m.SetColor("_ShadowTint", ShadowTint);
                m.SetFloat("_UseGlobalShadowTint", 0.35f);

                m.SetFloat("_EnableSpecular", 1f);
                m.SetColor("_SpecularColor", new Color(1f, 0.96f, 0.88f, 1f));
                m.SetFloat("_SpecularSize", 0.96f);
                m.SetFloat("_SpecularSmoothness", 0.005f);
                m.SetFloat("_SpecularIntensity", 0.35f);

                m.SetColor("_RimColor", RimGold);
                m.SetFloat("_RimPower", 3.5f);
                m.SetFloat("_RimThreshold", 0.25f);
                m.SetFloat("_RimIntensity", 0.40f);

                m.SetColor("_EmissionColor", Color.black);
                m.SetFloat("_EmissionIntensity", 0f);

                m.SetFloat("_EnableOutline", 1f);
                m.SetColor("_OutlineColor", OutlineWarm);
                m.SetFloat("_OutlineWidth", 0.006f);
                m.SetFloat("_AmbientStrength", 0.2f);
                m.enableInstancing = true;
            });

            Material matGuardiao = CreateOrUpdateMaterial("Mat_Enemy_Guardiao", toonShader, m =>
            {
                m.SetFloat("_EnvironmentMode", 0f);
                m.SetColor("_BaseColor", new Color(0.32f, 0.42f, 0.34f, 1f)); // Pedra e musgo
                m.SetFloat("_ShadowThreshold", 0.10f);
                m.SetFloat("_ShadowSmoothness", 0.03f);
                m.SetFloat("_UseRampTex", 1f);
                m.EnableKeyword("_USE_RAMP_TEX");
                m.SetTexture("_RampTex", rampTex);
                m.SetColor("_ShadowTint", ShadowTint);
                m.SetFloat("_UseGlobalShadowTint", 0.35f);

                m.SetFloat("_EnableSpecular", 1f);
                m.SetColor("_SpecularColor", new Color(0.82f, 0.96f, 0.72f, 1f));
                m.SetFloat("_SpecularSize", 0.97f);
                m.SetFloat("_SpecularSmoothness", 0.005f);
                m.SetFloat("_SpecularIntensity", 0.2f);

                m.SetColor("_RimColor", RimGold);
                m.SetFloat("_RimThreshold", 0.25f);
                m.SetFloat("_RimIntensity", 0.35f);

                // Núcleo turquesa: fica em 0 até existir um Emission Map, senão o corpo inteiro brilharia
                m.SetColor("_EmissionColor", new Color(0.20f, 0.90f, 0.85f, 1f) * 2f);
                m.SetFloat("_EmissionIntensity", 0f);

                m.SetFloat("_EnableOutline", 1f);
                m.SetColor("_OutlineColor", OutlineCool);
                m.SetFloat("_OutlineWidth", 0.008f);
                m.SetFloat("_AmbientStrength", 0.2f);
                m.enableInstancing = true;
            });

            Material matWoodStone = CreateOrUpdateMaterial("Mat_Prop_WoodStone", toonShader, m =>
            {
                m.SetFloat("_EnvironmentMode", 1f); // Modo Environment
                m.SetColor("_BaseColor", new Color(0.55f, 0.48f, 0.42f, 1f));
                m.SetFloat("_ShadowThreshold", 0.08f);
                m.SetFloat("_ShadowSmoothness", 0.05f);
                m.SetFloat("_UseRampTex", 1f);
                m.EnableKeyword("_USE_RAMP_TEX");
                m.SetTexture("_RampTex", rampTex);
                m.SetColor("_ShadowTint", ShadowTint);
                m.SetFloat("_UseGlobalShadowTint", 0.35f);

                m.SetFloat("_EnableSpecular", 0f); // Fosco para madeira/pedra
                m.SetFloat("_RimIntensity", 0.30f);
                m.SetColor("_EmissionColor", Color.black);
                m.SetFloat("_EmissionIntensity", 0f);

                m.SetFloat("_EnableOutline", 0f); // Outline desligado no prop base
                m.SetColor("_OutlineColor", OutlineWarm);
                m.SetFloat("_OutlineWidth", 0.004f);
                m.SetFloat("_AmbientStrength", 0.2f);
                m.enableInstancing = true;
            });

            Material matCrystal = CreateOrUpdateMaterial("Mat_Emissive_Crystal", toonShader, m =>
            {
                m.SetFloat("_EnvironmentMode", 0f);
                m.SetColor("_BaseColor", new Color(0.25f, 0.55f, 0.80f, 1f));
                m.SetFloat("_UseRampTex", 0f);
                m.DisableKeyword("_USE_RAMP_TEX");
                m.SetFloat("_UseGlobalShadowTint", 0.35f);

                m.SetFloat("_EnableSpecular", 1f);
                m.SetColor("_SpecularColor", Color.white);
                m.SetFloat("_SpecularSize", 0.95f);
                m.SetFloat("_SpecularSmoothness", 0.005f);
                m.SetFloat("_SpecularIntensity", 0.6f);

                m.SetColor("_RimColor", new Color(0.55f, 0.94f, 1.0f, 1f));
                m.SetFloat("_RimIntensity", 0.5f);

                // HDR para ativar apenas o Bloom discreto (Threshold ~1.15)
                m.SetColor("_EmissionColor", new Color(0.10f, 0.62f, 1.0f, 1f) * 1.4f);
                m.SetFloat("_EmissionIntensity", 1.0f);

                m.SetFloat("_EnableOutline", 1f);
                m.SetColor("_OutlineColor", OutlineCool);
                m.SetFloat("_OutlineWidth", 0.004f);
                m.SetFloat("_AmbientStrength", 0.2f);
                m.enableInstancing = true;
            });

            Material matRune = CreateOrUpdateMaterial("Mat_Emissive_Rune", toonShader, m =>
            {
                m.SetFloat("_EnvironmentMode", 1f);
                m.SetColor("_BaseColor", new Color(0.32f, 0.36f, 0.34f, 1f));
                m.SetFloat("_UseGlobalShadowTint", 0.35f);
                m.SetFloat("_EnableSpecular", 0f);

                // Água-marinha HDR (Ruínas de Kael'Thar)
                m.SetColor("_EmissionColor", new Color(0.08f, 0.90f, 0.68f, 1f) * 1.4f);
                m.SetFloat("_EmissionIntensity", 1.0f);

                m.SetFloat("_EnableOutline", 0f);
                m.SetFloat("_AmbientStrength", 0.2f);
                m.enableInstancing = true;
            });

            Material matFace = CreateOrUpdateMaterial("Mat_Character_Face", characterShader, m =>
            {
                m.SetFloat("_Part", 1f);
                m.EnableKeyword("_PART_FACE");
                m.SetColor("_BaseColor", new Color(0.96f, 0.80f, 0.69f, 1f));
                m.SetTexture("_FaceShadowMap", faceMap);
                m.SetFloat("_EnableSpecular", 0f);
                m.SetFloat("_RimIntensity", 0.2f);
                m.SetFloat("_OutlineWidth", 0.004f);
                m.SetFloat("_AmbientStrength", 0.2f);
                m.enableInstancing = true;
            });

            Material matHair = CreateOrUpdateMaterial("Mat_Character_Hair", characterShader, m =>
            {
                m.SetFloat("_Part", 2f);
                m.EnableKeyword("_PART_HAIR");
                m.SetColor("_BaseColor", new Color(0.36f, 0.23f, 0.15f, 1f)); // castanho
                m.SetFloat("_EnableSpecular", 0f); // o brilho vem do arco
                m.SetFloat("_OutlineWidth", 0.005f);
                m.SetFloat("_AmbientStrength", 0.2f);
                m.enableInstancing = true;
            });

            // 4. Cena de teste visual (VisualTestScene)
            CreateVisualTestScene(volumeProfile, matCharacter, matFace, matHair, matGuardiao, matWoodStone, matCrystal, matRune);

            if (!string.IsNullOrEmpty(previousScene))
                EditorSceneManager.OpenScene(previousScene);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SetupAnimeToonVisuals] Estilo visual anime configurado. Cena de teste em Assets/Scenes/VisualTestScene.unity.");
        }

        private static Texture2D CreateOrUpdateRampTexture()
        {
            const int width = 64;
            const int height = 4;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

            for (int x = 0; x < width; x++)
            {
                float t = x / (float)(width - 1);
                // 3 faixas nítidas: Sombra (0.0), Meio-tom (0.52), Luz plena (1.0)
                float v = t < 0.36f ? 0.0f : (t < 0.68f ? 0.55f : 1.0f);
                Color c = new Color(v, v, v, 1f);
                for (int y = 0; y < height; y++)
                {
                    tex.SetPixel(x, y, c);
                }
            }
            return SaveDataTexture(tex, RampPath, FilterMode.Point);
        }

        /// <summary>
        /// Mapa de sombra facial neutro: o resultado é o de um rosto liso, sem nariz.
        /// Serve de ponto de partida até existir um mapa pintado para o personagem final.
        /// </summary>
        private static Texture2D CreateOrUpdateFaceMap()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int x = 0; x < size; x++)
            {
                float side = (x + 0.5f) / size * 2f - 1f;
                float v = 0.5f + Mathf.Asin(side) / Mathf.PI; // até que ângulo (0..1 = 0..180°) este ponto segue iluminado
                for (int y = 0; y < size; y++)
                    tex.SetPixel(x, y, new Color(v, v, v, 1f));
            }
            return SaveDataTexture(tex, FaceMapPath, FilterMode.Bilinear);
        }

        private static Texture2D SaveDataTexture(Texture2D tex, string assetPath, FilterMode filter)
        {
            File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), assetPath), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                importer.filterMode = filter;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.sRGBTexture = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static VolumeProfile CreateOrUpdateVolumeProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            // Remove referências vazias: os efeitos só persistem se forem gravados dentro do asset
            profile.components.RemoveAll(c => c == null);

            // Bloom discreto (apenas emissivos HDR > 1.1 brilham sem estourar neve/terreno)
            if (!profile.TryGet(out Bloom bloom))
                bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.25f);
            bloom.scatter.Override(0.65f);

            // Color Adjustments para clima vibrante anime
            if (!profile.TryGet(out ColorAdjustments colorAdj))
                colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.active = true;
            colorAdj.postExposure.Override(0.1f);
            colorAdj.contrast.Override(14f);
            colorAdj.saturation.Override(12f);

            // Sombras frias azul-lavanda e altas-luzes creme
            if (!profile.TryGet(out ShadowsMidtonesHighlights smh))
                smh = profile.Add<ShadowsMidtonesHighlights>(true);
            smh.active = true;
            smh.shadows.Override(new Vector4(0.94f, 0.95f, 1.08f, 0f));
            smh.highlights.Override(new Vector4(1.04f, 1.01f, 0.95f, 0f));

            // Tonemapping Neutral para manter as cores fiéis e vibrantes
            if (!profile.TryGet(out Tonemapping tonemapping))
                tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.active = true;
            tonemapping.mode.Override(TonemappingMode.Neutral);

            foreach (VolumeComponent component in profile.components)
            {
                if (!AssetDatabase.Contains(component))
                    AssetDatabase.AddObjectToAsset(component, profile);
                EditorUtility.SetDirty(component);
            }
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static Material CreateOrUpdateMaterial(string matName, Shader shader, Action<Material> configure)
        {
            string path = $"{MaterialsFolder}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            configure(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreateVisualTestScene(
            VolumeProfile volumeProfile,
            Material matCharacter,
            Material matFace,
            Material matHair,
            Material matGuardiao,
            Material matWoodStone,
            Material matCrystal,
            Material matRune)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Directional Light principal
            var sunGo = new GameObject("Directional Light");
            var sunLight = sunGo.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.color = new Color(1f, 0.94f, 0.82f, 1f);
            sunLight.intensity = 1.35f;
            sunLight.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            RenderSettings.sun = sunLight;

            // 2. Point Light quente (simulando fogueira / lampião)
            var pointGo = new GameObject("Point Light (Lampiao)");
            var pointLight = pointGo.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(1.0f, 0.62f, 0.25f, 1f);
            pointLight.intensity = 4.5f;
            pointLight.range = 8f;
            pointGo.transform.position = new Vector3(-1.8f, 1.4f, -1.2f);

            // 3. Global Volume com AnimeToonVolumeProfile
            var volumeGo = new GameObject("Global Volume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = volumeProfile;

            // 4. Skybox + SkyRegionController + GlobalWindController + ToonRegionVisuals
            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sky/M_StylizedSkybox.mat");
            if (skyMat != null)
                RenderSettings.skybox = skyMat;
            RenderSettings.fog = true;

            var envGo = new GameObject("EnvironmentControllers");
            var skyCtrl = envGo.AddComponent<SkyRegionController>();
            var windCtrl = envGo.AddComponent<GlobalWindController>();
            var regionVisuals = envGo.AddComponent<ToonRegionVisuals>();

            SkyPreset valebruma = AssetDatabase.LoadAssetAtPath<SkyPreset>("Assets/Settings/SkyPresets/Valebruma.asset");
            SkyPreset mercado = AssetDatabase.LoadAssetAtPath<SkyPreset>("Assets/Settings/SkyPresets/MercadoDasSombras.asset");
            SkyPreset floresta = AssetDatabase.LoadAssetAtPath<SkyPreset>("Assets/Settings/SkyPresets/FlorestaDosSussurros.asset");
            SkyPreset mina = AssetDatabase.LoadAssetAtPath<SkyPreset>("Assets/Settings/SkyPresets/MinaDePedraluz.asset");
            SkyPreset ruinas = AssetDatabase.LoadAssetAtPath<SkyPreset>("Assets/Settings/SkyPresets/RuinasDeKaelThar.asset");

            var skySo = new SerializedObject(skyCtrl);
            skySo.FindProperty("skyboxMaterial").objectReferenceValue = skyMat;
            skySo.FindProperty("directionalLight").objectReferenceValue = sunLight;
            skySo.FindProperty("defaultPreset").objectReferenceValue = valebruma;
            skySo.ApplyModifiedPropertiesWithoutUndo();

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
            visSo.ApplyModifiedPropertiesWithoutUndo();

            if (valebruma != null)
                skyCtrl.ApplyPresetImmediate(valebruma);

            // 5. Chão e objetos de teste
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground_Stone";
            ground.transform.localScale = new Vector3(3f, 1f, 3f);
            ground.GetComponent<Renderer>().sharedMaterial = matWoodStone;

            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Test_Character";
            player.transform.position = new Vector3(-0.8f, 1f, 0f);
            player.GetComponent<Renderer>().sharedMaterial = matCharacter;

            CreateTestHead(player.transform.position + Vector3.up * 1.3f, matFace, matHair);

            var enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemy.name = "Test_GuardiaoDeMusgo";
            enemy.transform.position = new Vector3(1.1f, 1.15f, 0.3f);
            enemy.transform.localScale = new Vector3(1.15f, 1.15f, 1.15f);
            enemy.GetComponent<Renderer>().sharedMaterial = matGuardiao;

            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "Guardiao_NucleoRunico";
            core.transform.position = enemy.transform.position + new Vector3(0f, 0.35f, -0.5f);
            core.transform.localScale = Vector3.one * 0.3f;
            core.GetComponent<Renderer>().sharedMaterial = matRune;

            var propBlock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            propBlock.name = "Prop_WoodStone";
            propBlock.transform.position = new Vector3(-2.6f, 0.5f, 0.8f);
            propBlock.transform.rotation = Quaternion.Euler(0f, 50f, 0f); // mostra uma face na luz e outra na sombra
            propBlock.GetComponent<Renderer>().sharedMaterial = matWoodStone;

            var crystal = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crystal.name = "Crystal_Pedraluz";
            crystal.transform.position = new Vector3(2.8f, 0.65f, -0.5f);
            crystal.transform.localScale = new Vector3(0.7f, 1.3f, 0.7f);
            crystal.GetComponent<Renderer>().sharedMaterial = matCrystal;

            var runeStone = GameObject.CreatePrimitive(PrimitiveType.Cube);
            runeStone.name = "Rune_KaelThar";
            runeStone.transform.position = new Vector3(0.2f, 0.6f, 2.2f);
            runeStone.transform.localScale = new Vector3(0.9f, 1.2f, 0.4f);
            runeStone.GetComponent<Renderer>().sharedMaterial = matRune;

            // 6. Câmera principal com Pós-Processamento ativo
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            camGo.transform.position = new Vector3(0.2f, 2.3f, -6.0f);
            camGo.transform.LookAt(new Vector3(0.2f, 1.0f, 0.2f));

            EditorSceneManager.SaveScene(scene, TestScenePath);
        }

        /// <summary>Cabeça de teste virada para a câmera (-Z): rosto com UV frontal e cabelo atrás.</summary>
        private static void CreateTestHead(Vector3 position, Material matFace, Material matHair)
        {
            var head = new GameObject("Test_Head");
            head.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 180f, 0f));

            var face = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            face.name = "Rosto";
            face.transform.SetParent(head.transform, false);
            face.transform.localScale = Vector3.one * 0.5f;
            face.GetComponent<Renderer>().sharedMaterial = matFace;

            // Projeção frontal: U cresce para a direita do personagem (+X), como o mapa espera
            var filter = face.GetComponent<MeshFilter>();
            Mesh mesh = UnityEngine.Object.Instantiate(filter.sharedMesh);
            mesh.name = "RostoTeste";
            mesh.uv = Array.ConvertAll(mesh.vertices, v => new Vector2(v.x + 0.5f, v.y + 0.5f));
            filter.sharedMesh = mesh;

            var hair = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hair.name = "Cabelo";
            hair.transform.SetParent(head.transform, false);
            hair.transform.localPosition = new Vector3(0f, 0.1f, -0.08f);
            hair.transform.localScale = Vector3.one * 0.56f;
            hair.GetComponent<Renderer>().sharedMaterial = matHair;

            head.AddComponent<FaceLightDirection>();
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
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
