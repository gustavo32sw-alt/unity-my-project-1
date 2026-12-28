using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Eldren.Core
{
    /// Presets gráficos e ajustes finos, gravados em PlayerPrefs e reaplicados a cada cena.
    /// Resolução e modo de tela não têm chave própria: o player do Unity já grava os dois.
    public static class GraphicsQualityManager
    {
        public class Preset
        {
            public string name;
            public float renderScale, shadowDistance, lodBias, detailDistance;
            public int msaa, shadowResolution, cascades;
            public bool bloom, ssao;
        }

        /// Na ordem dos níveis de Quality Settings. Quem mudar aqui roda Tools > MMORPG > Setup Sistema de Graficos.
        public static readonly Preset[] Presets =
        {
            new() { name = "Baixo", renderScale = 0.85f, msaa = 1, shadowResolution = 1024, shadowDistance = 35, cascades = 1, lodBias = 1, detailDistance = 40 },
            new() { name = "Médio", renderScale = 1, msaa = 2, shadowResolution = 2048, shadowDistance = 60, cascades = 2, lodBias = 1.5f, detailDistance = 60, bloom = true },
            new() { name = "Alto", renderScale = 1, msaa = 4, shadowResolution = 2048, shadowDistance = 90, cascades = 4, lodBias = 2, detailDistance = 90, bloom = true, ssao = true },
            new() { name = "Ultra", renderScale = 1, msaa = 4, shadowResolution = 4096, shadowDistance = 120, cascades = 4, lodBias = 3, detailDistance = 130, bloom = true, ssao = true },
        };

        /// Posição dos renderers em cada URP Asset.
        public const int RendererWithSsao = 0, RendererWithoutSsao = 1;

        const string PresetKey = "gfx.preset", ShadowsKey = "gfx.shadows", BloomKey = "gfx.bloom", SsaoKey = "gfx.ssao", VSyncKey = "gfx.vsync", FpsKey = "gfx.fps";

        /// Trocar o preset descarta os ajustes finos de sombra, bloom e SSAO.
        public static int CurrentPreset
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(PresetKey, QualitySettings.GetQualityLevel()), 0, Presets.Length - 1);
            set
            {
                PlayerPrefs.DeleteKey(ShadowsKey);
                PlayerPrefs.DeleteKey(BloomKey);
                PlayerPrefs.DeleteKey(SsaoKey);
                Set(PresetKey, value);
            }
        }

        /// 0 = desligadas; de 1 a 4, a sombra do preset correspondente.
        public static int Shadows { get => Mathf.Clamp(PlayerPrefs.GetInt(ShadowsKey, CurrentPreset + 1), 0, Presets.Length); set => Set(ShadowsKey, value); }
        public static bool Bloom { get => GetBool(BloomKey, Presets[CurrentPreset].bloom); set => Set(BloomKey, value ? 1 : 0); }
        public static bool Ssao { get => GetBool(SsaoKey, Presets[CurrentPreset].ssao); set => Set(SsaoKey, value ? 1 : 0); }
        public static bool VSync { get => GetBool(VSyncKey, true); set => Set(VSyncKey, value ? 1 : 0); }
        /// -1 = ilimitado. O Unity ignora o limite enquanto o VSync está ligado.
        public static int FpsLimit { get => PlayerPrefs.GetInt(FpsKey, -1); set => Set(FpsKey, value); }

        static bool GetBool(string key, bool fallback) => PlayerPrefs.GetInt(key, fallback ? 1 : 0) == 1;
        static void Set(string key, int value) { PlayerPrefs.SetInt(key, value); Apply(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
#if UNITY_EDITOR
            Application.quitting -= RestoreAssets;
            Application.quitting += RestoreAssets;
#endif
            Apply();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Apply();

        public static void Apply()
        {
            int preset = CurrentPreset;
            if (QualitySettings.GetQualityLevel() != preset) QualitySettings.SetQualityLevel(preset, true);
            QualitySettings.vSyncCount = VSync ? 1 : 0; // depois do preset, que traz o próprio valor
            Application.targetFrameRate = FpsLimit;

            if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset urp)
            {
                ApplyShadows(urp, Presets[Mathf.Max(Shadows - 1, 0)]);
                if (Shadows == 0) urp.shadowDistance = 0;
            }
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
                cam.GetUniversalAdditionalCameraData().SetRenderer(Ssao ? RendererWithSsao : RendererWithoutSsao);
            foreach (var volume in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include))
                // .profile é uma cópia da cena: o asset fica intacto
                if (volume.sharedProfile && volume.profile.TryGet(out Bloom bloom)) bloom.active = Bloom;
        }

        static void ApplyShadows(UniversalRenderPipelineAsset urp, Preset p)
        {
            urp.shadowDistance = p.shadowDistance;
            urp.mainLightShadowmapResolution = p.shadowResolution;
            urp.shadowCascadeCount = p.cascades;
        }

#if UNITY_EDITOR
        /// No Editor os URP Assets são os do projeto: ao sair do Play voltam ao valor do preset.
        static void RestoreAssets()
        {
            for (int i = 0; i < Presets.Length && i < QualitySettings.count; i++)
                if (QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset urp) ApplyShadows(urp, Presets[i]);
        }
#endif
    }
}
