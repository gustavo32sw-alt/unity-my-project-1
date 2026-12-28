using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Tharok, guardião de madeira e pedra, em repouso nas ruínas. O esqueleto e as animações vêm de RigCreatures.
public static partial class BlockoutBuilder
{
    const string Guardian = Art + "/Guardian/TreeGuardian";

    [MenuItem("Eldren/Refazer Tharok (ruínas)")]
    static void GuardianOpenScene()
    {
        var scene = SceneManager.GetActiveScene();
        var root = GameObject.Find("Eldren");
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath || !root)
        { Debug.LogError("[Eldren] Abra a cena Eldren_Overworld fora do Play."); return; }
        if (!Backup(scene)) { Debug.LogError("[Eldren] Falha na cópia de segurança; nada mudou."); return; }
        BuildGuardian(root.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Verify();
    }

    static void BuildGuardian(Transform root)
    {
        var ruins = root.Find("Locais (blockout)/Ruínas de Kael'Thar");
        var old = ruins.Find("Tharok");
        if (old) Object.DestroyImmediate(old.gameObject);
        var g = MakeGuardian(7);
        g.transform.SetParent(ruins, false);
        g.transform.position = P(-170, TerrainY(-170, 308), 308);
        g.transform.rotation = Quaternion.Euler(0, 180, 0); // de frente para quem chega pela trilha
        RigCreatures.RigTharok();
    }

    /// height em metros; a frente do objeto criado é +Z.
    static GameObject MakeGuardian(float height)
    {
        var mat = GuardianMat();
        var go = new GameObject("Tharok");
        var lods = new Renderer[2];
        for (int i = 0; i < 2; i++)
        {
            var part = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Guardian}_LOD{i}.obj"));
            part.name = "LOD" + i;
            part.transform.SetParent(go.transform, false);
            part.transform.localScale = Vector3.one * height;
            lods[i] = part.GetComponentInChildren<MeshRenderer>();
            lods[i].sharedMaterial = mat;
        }
        var group = go.AddComponent<LODGroup>();
        group.SetLODs(new[] { new LOD(0.35f, new[] { lods[0] }), new LOD(0.02f, new[] { lods[1] }) });
        group.RecalculateBounds();
        var body = go.AddComponent<CapsuleCollider>();
        body.height = height;
        body.radius = height * 0.17f;
        body.center = Vector3.up * height / 2;
        return go;
    }

    static Material GuardianMat()
    {
        string glow = Guardian + "_Glow.png", path = $"{Gen}/Guardiao.mat";
        if (!File.Exists(glow)) // só as runas e cristais ciano brilham
        {
            var src = new Texture2D(2, 2);
            src.LoadImage(File.ReadAllBytes(Guardian + "_BaseColor.png"));
            var mask = new Texture2D(1024, 1024, TextureFormat.RGB24, false);
            for (int y = 0; y < 1024; y++)
                for (int x = 0; x < 1024; x++)
                {
                    var c = src.GetPixelBilinear((x + 0.5f) / 1024, (y + 0.5f) / 1024);
                    mask.SetPixel(x, y, c * Mathf.Clamp01((Mathf.Min(c.g, c.b) - c.r - 0.2f) * 4));
                }
            File.WriteAllBytes(glow, mask.EncodeToPNG());
            Object.DestroyImmediate(src);
            Object.DestroyImmediate(mask);
            AssetDatabase.ImportAsset(glow);
        }
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Eldren/Toon/ToonStylized")), path);
        if (AssetImporter.GetAtPath(Guardian + "_BaseColor.png") is TextureImporter imp && imp.maxTextureSize != 2048)
        {
            imp.maxTextureSize = 2048;
            imp.SaveAndReimport();
        }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Guardian + "_BaseColor.png"));
        m.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(glow));
        m.SetColor("_EmissionColor", Color.white);
        m.SetFloat("_EmissionIntensity", 2);
        m.SetFloat("_EnableSpecular", 0);
        EditorUtility.SetDirty(m);
        return m;
    }
}
