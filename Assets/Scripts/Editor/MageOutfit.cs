using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Eldren.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Mesh = UnityEngine.Mesh;

/// <summary>
/// Veste o personagem base com os trajes do Blockbench (Modelos/traje_arcanista.bbmodel e traje_aventureiro.bbmodel):
/// a roupa herda os pesos da pele mais próxima, e do corpo sobra só o que aparece fora dela.
/// </summary>
public static class MageOutfit
{
    const string Folder = "Assets/_Game/Models/Equipment/", Palette = Folder + "paleta_roupas.png";
    const string Source = Folder + "Mat_Equipamentos_Toon.mat", Cloth = Folder + "Mat_Roupas_Toon.mat", Hair = Folder + "Mat_Cabelo_Toon.mat";
    const string BodyPath = "Assets/_Game/Models/PlayerBase/Base_Vestido.asset", FullBody = "Assets/_Game/Models/PlayerBase/Base_Skinned.asset";
    const string Mage = "traje_arcanista", Adventurer = "traje_aventureiro", Swordsman = "traje_espadachim", Prefix = "Equip_";

    [MenuItem("Tools/MMORPG/Vestir o Arcanista")]
    public static void Build()
    {
        var choice = Object.FindAnyObjectByType<ClassWeapon>(FindObjectsInactive.Include);
        if (!choice) { Debug.LogError("ClassWeapon não está na cena aberta."); return; }
        var knight = choice.transform.Find("KnightAnimado").gameObject; // o manequim escondido também tem Animator
        Dress(knight);
        EditorSceneManager.MarkSceneDirty(knight.scene);
        AssetDatabase.SaveAssets();
    }

    public static void Dress(GameObject knight)
    {
        var choice = knight.transform.parent.GetComponent<ClassWeapon>();
        foreach (var name in new[] { Mage, Adventurer, Swordsman, "bracos", "luvas" })
            if (knight.transform.Find(Prefix + name) is { } old) Object.DestroyImmediate(old.gameObject);
        var body = knight.transform.Find("Malha").GetComponent<SkinnedMeshRenderer>();
        var full = AssetDatabase.LoadAssetAtPath<Mesh>(FullBody);
        var cloth = Toon(Cloth, AssetDatabase.LoadAssetAtPath<Texture2D>(Flat(Palette)), Color.white);
        cloth.SetFloat("_SpecularIntensity", 0); // tecido não brilha: o brilho acendia faces inteiras, como retalhos
        var hair = Toon(Hair, null, new Color(0.17f, 0.176f, 0.21f));

        var green = Toon(Folder + "Mat_Espadachim_Toon.mat", AssetDatabase.LoadAssetAtPath<Texture2D>(Flat(Folder + "paleta_espadachim.png")), Color.white);
        green.SetFloat("_SpecularIntensity", 0);
        var blond = Toon(Folder + "Mat_CabeloLoiro_Toon.mat", null, new Color(0.76f, 0.57f, 0.31f));

        SkinnedMeshRenderer Wear(string name, params Material[] materials) => Put(name, Suit(Folder + name + ".obj", full, body.bones), materials);
        SkinnedMeshRenderer Put(string name, Mesh mesh, params Material[] materials)
        {
            AssetDatabase.CreateAsset(mesh, Folder + name + "_Skinned.asset");
            var worn = new GameObject(Prefix + name).AddComponent<SkinnedMeshRenderer>();
            worn.transform.SetParent(knight.transform, false);
            worn.gameObject.layer = body.gameObject.layer;
            worn.sharedMesh = mesh;
            worn.bones = body.bones;
            worn.rootBone = body.rootBone;
            worn.localBounds = body.localBounds;
            worn.sharedMaterials = materials;
            return worn;
        }
        var robe = Wear(Mage, cloth, hair);
        robe.gameObject.SetActive(false);
        Wear(Adventurer, cloth, hair);
        Vector3 wrist = new(0.392f, 1.008f, 0.008f), hand = new Vector3(0.095f, -0.17f, 0.06f).normalized;
        Vector3 sleeve = new(0.23f, 1.337f, -0.051f), arm = new Vector3(0.097f, -0.235f, -0.004f).normalized; // dentro da manga curta
        // x sempre positivo: os dois lados são iguais
        var bare = Trim(full, p => p.x > 0.18f && p.y < 1.46f && Vector3.Dot(p - sleeve, arm) > 0 && Vector3.Dot(p - wrist, hand) < 0);
        var gloves = Trim(full, p => p.x > 0.26f && Vector3.Dot(p - wrist, hand) is > -0.03f and < 0.118f, 0.004f, new Vector2(7.5f / 8, 1 - 0.5f / 8)); // couro escuro da paleta
        var swordsman = new[] { Wear(Swordsman, green, blond), Put("bracos", bare, body.sharedMaterials), Put("luvas", gloves, green) }.Select(r => r.gameObject);
        // Sobra do corpo só o que aparece fora dos trajes: cabeça, pescoço e mãos. O resto furaria o tecido.
        var shown = Trim(full, p => p.y > 1.46f && p.x < 0.14f || p.x > 0.26f && Vector3.Dot(p - wrist, hand) > -0.03f);
        AssetDatabase.CreateAsset(shown, BodyPath);
        body.sharedMesh = shown;

        choice.outfit = robe.gameObject;
        choice.swordsman = swordsman.Append(knight.GetComponentsInChildren<Transform>(true).First(t => t.name == Prefix + "espada_espadachim").gameObject).ToArray();
        foreach (var piece in choice.swordsman) piece.SetActive(false);
        choice.knightArmor = knight.GetComponentsInChildren<Transform>(true)
            .Where(t => new[] { Adventurer, "peitoral", "ombreira", "bracadeira" }.Any(n => t.name.StartsWith(Prefix + n)))
            .Select(t => t.gameObject).ToArray();
        EditorUtility.SetDirty(choice);
        SavePreview(choice);
    }

    public const string Preview = "Assets/_Game/Art/Characters/PersonagemCriacao.prefab";

    /// Só o visual do jogador (modelo e trocas de classe), para a tela de criação mostrar o mesmo personagem do jogo.
    static void SavePreview(ClassWeapon choice)
    {
        var copy = Object.Instantiate(choice.gameObject);
        var hero = new GameObject("Personagem");
        copy.transform.Find("KnightAnimado").SetParent(hero.transform, false);
        // as referências apontam para os filhos que acabaram de mudar de pai
        EditorUtility.CopySerialized(copy.GetComponent<ClassWeapon>(), hero.AddComponent<ClassWeapon>());
        PrefabUtility.SaveAsPrefabAsset(hero, Preview);
        Object.DestroyImmediate(hero);
        Object.DestroyImmediate(copy);
    }

    static string Flat(string palette)
    {
        AssetDatabase.ImportAsset(palette);
        var importer = (TextureImporter)AssetImporter.GetAtPath(palette);
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return palette;
    }

    static Material Toon(string path, Texture2D map, Color color)
    {
        var made = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (made) return made; // a cor pode ter sido ajustada no Inspector
        AssetDatabase.CopyAsset(Source, path);
        made = AssetDatabase.LoadAssetAtPath<Material>(path);
        foreach (var slot in made.GetTexturePropertyNames())
            if (made.GetTexture(slot)) made.SetTexture(slot, null);
        made.SetColor("_EmissionColor", Color.black); // sem mapa, o branco padrão estoura tudo
        made.SetTexture("_BaseMap", map);
        made.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(made);
        return made;
    }

    static Mesh Suit(string model, Mesh body, Transform[] bones)
    {
        var points = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var weights = new List<BoneWeight>();
        List<int> cloth = new(), hair = new(); // cabelo em material próprio, para trocar a cor
        Vector3[] skin = body.vertices;
        var skinWeights = body.boneWeights;
        // o importador da Unity junta tudo numa malha só, e os pesos dependem do nome de cada peça
        var v = new List<Vector3>();
        var t = new List<Vector2>();
        var vn = new List<Vector3>();
        var seen = new Dictionary<string, int>();
        var joined = new List<(string, Vector3)>(); // peça e lugar de cada ponto, para alisar a luz entre faces vizinhas
        string part = "";
        foreach (var line in File.ReadLines(model))
        {
            var f = line.Split(' ');
            float N(int i) => float.Parse(f[i], CultureInfo.InvariantCulture);
            // o X espelha, como no importador: o OBJ tem a mão contrária
            if (f[0] == "o") part = f[1];
            else if (f[0] == "v") v.Add(new Vector3(-N(1), N(2), N(3)));
            else if (f[0] == "vt") t.Add(new Vector2(N(1), N(2)));
            else if (f[0] == "vn") vn.Add(new Vector3(-N(1), N(2), N(3)));
            else if (f[0] == "f")
            {
                var corner = new int[f.Length - 1];
                for (int i = 0; i < corner.Length; i++)
                {
                    var key = part + " " + f[i + 1];
                    if (!seen.TryGetValue(key, out corner[i]))
                    {
                        var ids = f[i + 1].Split('/').Select(x => int.Parse(x) - 1).ToArray();
                        seen[key] = corner[i] = points.Count;
                        points.Add(v[ids[0]]);
                        uvs.Add(t[ids[1]]);
                        normals.Add(vn[ids[2]]);
                        joined.Add((part, v[ids[0]]));
                        weights.Add(Weight(part, v[ids[0]], bones, skin, skinWeights));
                    }
                }
                // forro e tecido precisam da mesma diagonal, senão se cruzam quando a perna dobra: parte do canto mais baixo
                int start = Enumerable.Range(0, corner.Length).OrderBy(i => Mathf.Round(points[corner[i]].y * 20))
                    .ThenBy(i => points[corner[i]].x).ThenBy(i => points[corner[i]].z).First();
                int At(int i) => corner[(start + i) % corner.Length];
                for (int i = 2; i < corner.Length; i++) (part == "cabelo" ? hair : cloth).AddRange(new[] { At(0), At(i), At(i - 1) });
            }
        }
        var made = new Mesh { name = Path.GetFileNameWithoutExtension(model) };
        made.SetVertices(points);
        // o Blockbench exporta luz chapada por face: junta as vizinhas, menos em quina de verdade e no cabelo
        var around = joined.Select((at, i) => (at, i)).ToLookup(x => x.at, x => normals[x.i]);
        made.SetNormals(normals.Select((n, i) => joined[i].Item1 == "cabelo" ? n
            : around[joined[i]].Where(o => Vector3.Dot(o, n) > 0.45f).Aggregate(Vector3.zero, (a, o) => a + o).normalized).ToList());
        made.SetUVs(0, uvs);
        made.subMeshCount = 2;
        made.SetTriangles(cloth, 0);
        made.SetTriangles(hair, 1);
        made.boneWeights = weights.ToArray();
        made.bindposes = body.bindposes;
        made.RecalculateBounds();
        return made;
    }

    static BoneWeight Weight(string part, Vector3 p, Transform[] bones, Vector3[] skin, BoneWeight[] skinWeights)
    {
        var mix = new Dictionary<string, float>();
        void Add(string bone, float w) { if (w > 0.001f) mix[bone] = mix.TryGetValue(bone, out var had) ? had + w : w; }
        // tronco: quadril, coluna e peito conforme a altura
        void Trunk(float share)
        {
            float spine = Mathf.InverseLerp(0.96f, 1.08f, p.y), chest = Mathf.InverseLerp(1.08f, 1.23f, p.y);
            Add("Hips", share * (1 - spine));
            Add("Spine", share * (spine - chest));
            Add("Chest", share * chest);
        }

        if (part.StartsWith("chapeu") || part == "cabelo") Add("Head", 1);
        else if (part.StartsWith("bainha")) Add("Chest", 1);
        else if (part.StartsWith("saia"))
        {
            float leg = Mathf.InverseLerp(0.96f, 0.60f, p.y) * 0.95f, knee = Mathf.InverseLerp(0.55f, 0.30f, p.y) * 0.85f; // menos que isso e a bota fura a barra por trás
            float right = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.15f, 0.15f, p.x));
            Trunk(1 - leg);
            Add("RightUpperLeg", leg * right * (1 - knee));
            Add("RightLowerLeg", leg * right * knee);
            Add("LeftUpperLeg", leg * (1 - right) * (1 - knee));
            Add("LeftLowerLeg", leg * (1 - right) * knee);
        }
        else if (new[] { "cinto", "fivela", "cristal", "correia" }.Any(part.StartsWith)) Trunk(1);
        else if (part.StartsWith("gola")) Add("Chest", 1);
        else
        {
            int near = 0;
            float best = float.MaxValue;
            for (int i = 0; i < skin.Length; i++)
            {
                float d = (skin[i] - p).sqrMagnitude;
                if (d < best) { best = d; near = i; }
            }
            return skinWeights[near];
        }

        var top = mix.OrderByDescending(k => k.Value).Take(4).ToList();
        float total = top.Sum(k => k.Value);
        int Index(int i) => i < top.Count ? System.Array.FindIndex(bones, b => b.name == top[i].Key) : 0;
        float Share(int i) => i < top.Count ? top[i].Value / total : 0;
        return new BoneWeight
        {
            boneIndex0 = Index(0), boneIndex1 = Index(1), boneIndex2 = Index(2), boneIndex3 = Index(3),
            weight0 = Share(0), weight1 = Share(1), weight2 = Share(2), weight3 = Share(3),
        };
    }

    /// Pedaço do corpo que passa em "seen"; pode engrossar e virar uma cor só da paleta, como nas luvas.
    static Mesh Trim(Mesh source, System.Func<Vector3, bool> seen, float grow = 0, Vector2? color = null)
    {
        var w = source.boneWeights;
        var v = source.vertices;
        var n = source.normals;
        var uv = source.uv;
        var map = new int[v.Length];
        var used = new List<int>();
        var tris = new List<int>();
        var all = source.triangles;
        bool Seen(int i) => seen(new Vector3(Mathf.Abs(v[i].x), v[i].y, v[i].z));
        for (int i = 0; i < all.Length; i += 3)
        {
            if (!(Seen(all[i]) && Seen(all[i + 1]) && Seen(all[i + 2]))) continue;
            for (int k = 0; k < 3; k++)
            {
                int at = all[i + k];
                if (map[at] == 0) { used.Add(at); map[at] = used.Count; }
                tris.Add(map[at] - 1);
            }
        }
        var made = new Mesh { name = "Base_Vestido", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        made.SetVertices(used.Select(i => v[i] + n[i] * grow).ToArray());
        made.SetNormals(used.Select(i => n[i]).ToArray());
        made.SetUVs(0, used.Select(i => color ?? uv[i]).ToArray());
        made.SetTriangles(tris, 0);
        made.boneWeights = used.Select(i => w[i]).ToArray();
        made.bindposes = source.bindposes;
        made.RecalculateBounds();
        return made;
    }
}
