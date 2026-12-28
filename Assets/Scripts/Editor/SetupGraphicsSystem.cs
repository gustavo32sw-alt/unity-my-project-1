using System.Linq;
using Eldren.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// Gera um URP Asset por preset de GraphicsQualityManager e refaz os níveis de Quality Settings.
public static class SetupGraphicsSystem
{
    const string Dir = "Assets/Settings/", Base = Dir + "PC_RPAsset.asset", WithSsao = Dir + "PC_Renderer.asset", WithoutSsao = Dir + "PC_Renderer_SemSSAO.asset";
    const int Default = 2; // Alto
    static readonly string[] Files = { "URP_Baixo", "URP_Medio", "URP_Alto", "URP_Ultra" };

    [MenuItem("Tools/MMORPG/Setup Sistema de Graficos")]
    public static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Copy(WithSsao, WithoutSsao);
        foreach (var f in AssetDatabase.LoadAllAssetsAtPath(WithoutSsao).OfType<ScreenSpaceAmbientOcclusion>())
        {
            f.SetActive(false);
            EditorUtility.SetDirty(f);
        }
        var assets = GraphicsQualityManager.Presets.Select((p, i) => Pipeline(p, Dir + Files[i] + ".asset")).ToArray();
        QualityLevels(assets);
        AssetDatabase.SaveAssets();
        QualitySettings.SetQualityLevel(Default, true);
        Verify();
    }

    static void Copy(string from, string to)
    {
        if (!AssetDatabase.LoadMainAssetAtPath(to) && !AssetDatabase.CopyAsset(from, to)) throw new System.IO.IOException($"Não copiou {from} para {to}");
    }

    static UniversalRenderPipelineAsset Pipeline(GraphicsQualityManager.Preset p, string path)
    {
        Copy(Base, path);
        var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
        urp.renderScale = p.renderScale;
        urp.msaaSampleCount = p.msaa;
        urp.shadowDistance = p.shadowDistance;
        urp.mainLightShadowmapResolution = p.shadowResolution;
        urp.shadowCascadeCount = p.cascades;
        var so = new SerializedObject(urp);
        var list = so.FindProperty("m_RendererDataList");
        list.arraySize = 2;
        list.GetArrayElementAtIndex(GraphicsQualityManager.RendererWithSsao).objectReferenceValue = AssetDatabase.LoadMainAssetAtPath(WithSsao);
        list.GetArrayElementAtIndex(GraphicsQualityManager.RendererWithoutSsao).objectReferenceValue = AssetDatabase.LoadMainAssetAtPath(WithoutSsao);
        so.FindProperty("m_DefaultRendererIndex").intValue = p.ssao ? GraphicsQualityManager.RendererWithSsao : GraphicsQualityManager.RendererWithoutSsao;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(urp);
        return urp;
    }

    static void QualityLevels(UniversalRenderPipelineAsset[] assets)
    {
        var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
        var levels = so.FindProperty("m_QualitySettings");
        // o último nível (PC, ou Ultra ao rodar de novo) serve de molde para todos
        while (levels.arraySize > 1) levels.DeleteArrayElementAtIndex(0);
        while (levels.arraySize < assets.Length) levels.InsertArrayElementAtIndex(0);
        for (int i = 0; i < assets.Length; i++)
        {
            var p = GraphicsQualityManager.Presets[i];
            var q = levels.GetArrayElementAtIndex(i);
            q.FindPropertyRelative("name").stringValue = p.name;
            q.FindPropertyRelative("customRenderPipeline").objectReferenceValue = assets[i];
            q.FindPropertyRelative("lodBias").floatValue = p.lodBias;
            q.FindPropertyRelative("terrainQualityOverrides").intValue = (int)TerrainQualityOverrides.DetailDistance;
            q.FindPropertyRelative("terrainDetailDistance").floatValue = p.detailDistance;
            q.FindPropertyRelative("excludedTargetPlatforms").ClearArray();
        }
        // plataformas que usavam o nível PC (1) passam ao Alto; as que usavam Mobile (0) ficam no Baixo
        var platforms = so.FindProperty("m_PerPlatformDefaultQuality");
        for (int i = 0; i < platforms.arraySize; i++)
        {
            var level = platforms.GetArrayElementAtIndex(i).FindPropertyRelative("second");
            if (level.intValue > 0) level.intValue = Default;
        }
        so.FindProperty("m_CurrentQuality").intValue = Default;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Verify()
    {
        bool ok = QualitySettings.count == Files.Length;
        for (int i = 0; ok && i < Files.Length; i++)
        {
            var p = GraphicsQualityManager.Presets[i];
            var urp = QualitySettings.GetRenderPipelineAssetAt(i) as UniversalRenderPipelineAsset;
            ok = urp && QualitySettings.names[i] == p.name && urp.supportsMainLightShadows && urp.rendererDataList.Length == 2
                 && Mathf.Approximately(urp.shadowDistance, p.shadowDistance) && urp.mainLightShadowmapResolution == p.shadowResolution
                 && urp.shadowCascadeCount == p.cascades && urp.msaaSampleCount == p.msaa && Mathf.Approximately(urp.renderScale, p.renderScale);
        }
        if (ok) Debug.Log("[Eldren] Sistema de gráficos pronto: Baixo, Médio, Alto (atual) e Ultra.");
        else Debug.LogError("[Eldren] Os níveis de qualidade não conferem com GraphicsQualityManager.Presets.");
    }
}
