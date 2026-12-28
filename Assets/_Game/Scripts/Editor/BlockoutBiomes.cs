using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// Dá a cada região sua própria vegetação. Troca o modelo de cada árvore, pedra e planta no mesmo lugar,
/// então caminhos e clareiras continuam livres. Pode ser repetido.
public static partial class BlockoutBuilder
{
    class Biome
    {
        public string name;
        public Vector2 center;
        public float radius;
        public string[] leaves;            // árvore, árvore alternativa, arbusto
        public string grassRoot, grassTip;
        public (string model, float scale)[] trees, plants;
    }

    static readonly Biome[] Biomes =
    {
        new Biome { name = "Valebruma", center = new Vector2(0, 0), radius = 130,
            leaves = new[] { "#8FBF3A", "#B9C244", "#6FA83A" }, grassRoot = "#4E7A2A", grassTip = "#A9CF4E",
            trees = new[] { ("CommonTree_1", 1f), ("CommonTree_2", 1f), ("CommonTree_3", 0.9f), ("CommonTree_4", 0.9f), ("CommonTree_5", 1f), ("F1_Tree1", 0.8f), ("F1_Tree2", 0.8f), ("F1_Tree3", 0.7f), ("F1_Tree4", 0.7f) },
            plants = new[] { ("Bush_Common", 0.8f), ("Bush_Common_Flowers", 0.8f), ("F1_BushMid", 0.8f), ("F1_BushLow", 0.8f), ("Flower_3_Group", 0.35f), ("Flower_4_Group", 0.32f), ("F1_Flower1Patch", 1.4f), ("F1_Flower2Patch", 1.4f), ("F1_Flower5Patch", 1.4f), ("Clover_1", 0.35f) } },
        new Biome { name = "Mercado", center = new Vector2(-180, -185), radius = 110,
            leaves = new[] { "#34585A", "#5B4688", "#2F4A52" }, grassRoot = "#26363A", grassTip = "#5A7A78",
            trees = new[] { ("TwistedTree_1", 0.5f), ("TwistedTree_2", 0.45f), ("TwistedTree_3", 0.5f), ("TwistedTree_4", 0.45f), ("TwistedTree_5", 0.5f), ("DeadTree_1", 0.6f) },
            plants = new[] { ("Bush_Common", 0.8f), ("Mushroom_Common", 1.3f), ("Plant_1_Big", 0.3f), ("F1_Flower3Patch", 1.4f), ("Fern_1", 0.2f) } },
        new Biome { name = "Floresta", center = new Vector2(100, 175), radius = 170,
            leaves = new[] { "#3F8F4A", "#62A84E", "#2F7F57" }, grassRoot = "#2F5E3C", grassTip = "#79B56A",
            trees = new[] { ("Pine_1", 1.1f), ("Pine_2", 1.1f), ("Pine_3", 1.1f), ("Pine_4", 1f), ("Pine_5", 1.1f), ("Pine_4", 1.3f), ("CommonTree_3", 1f), ("CommonTree_4", 1f) },
            plants = new[] { ("Fern_1", 0.25f), ("Fern_1", 0.18f), ("Mushroom_Common", 1.2f), ("Mushroom_Common", 0.9f), ("Plant_1", 0.8f), ("Bush_Common", 0.8f), ("Clover_2", 0.35f), ("F1_Foliage1Patch", 1.5f), ("F1_Foliage2Patch", 1.5f), ("F1_Foliage3Patch", 1.5f), ("F1_BushHigh", 0.7f) } },
        new Biome { name = "Mina", center = new Vector2(285, 240), radius = 85,
            leaves = new[] { "#4E9A8A", "#74B3A2", "#5AA38C" }, grassRoot = "#3B6A5C", grassTip = "#7FB596",
            trees = new[] { ("Pine_4", 0.9f), ("Pine_5", 1f), ("Pine_1", 0.9f), ("DeadTree_2", 0.5f) },
            plants = new[] { ("Bush_Common", 0.6f), ("F1_Flower3Patch", 1.4f), ("F1_Foliage4Patch", 1.4f), ("Plant_1", 0.6f) } },
        new Biome { name = "Ruinas", center = new Vector2(-170, 300), radius = 120,
            leaves = new[] { "#7FA596", "#D19A3C", "#8AA67A" }, grassRoot = "#4F6B55", grassTip = "#A3B97E",
            trees = new[] { ("Pine_3", 1f), ("Pine_5", 1.1f), ("CommonTree_3", 0.9f), ("DeadTree_3", 0.6f), ("DeadTree_5", 0.5f) },
            plants = new[] { ("Fern_1", 0.2f), ("Bush_Common", 0.7f), ("Plant_1_Big", 0.25f), ("F1_Flower1Patch", 1.4f), ("F1_Foliage4Patch", 1.4f) } },
    };

    [MenuItem("Eldren/Refazer biomas (árvores, plantas, grama)")]
    static void BiomesOpenScene()
    {
        var scene = SceneManager.GetActiveScene();
        var root = GameObject.Find("Eldren");
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath || !root)
        { Debug.LogError("[Eldren] Abra a cena Eldren_Overworld fora do Play."); return; }
        if (!Backup(scene)) { Debug.LogError("[Eldren] Falha na cópia de segurança; nada mudou."); return; }
        noise = MakeNoise();
        Mats.Clear();
        rng = new System.Random(7);
        try
        {
            BuildBiomes(root.transform);
            BuildGrass();
            Object.FindAnyObjectByType<NavMeshLoader>().data = BakeNavMesh();
            BakeMap();
        }
        finally { EditorUtility.ClearProgressBar(); }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Verify();
    }

    /// Região mais próxima, com a divisa ondulada para não virar um círculo.
    static Biome BiomeAt(float x, float z) =>
        Biomes.OrderBy(b => Vector2.Distance(new Vector2(x, z), b.center) / b.radius).First();

    static Biome BiomeNear(float x, float z) =>
        BiomeAt(x + noise.GetNoise(x * 2, z * 2) * 30, z + noise.GetNoise(z * 2, x * 2) * 30);

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out var c);
        return c;
    }

    static Material BioMat(string name, string shader, string texture, bool leafTexture, System.Action<Material> init)
    {
        if (Mats.TryGetValue(name, out var m) && m) return m;
        string path = $"{Gen}/{name}.mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find(shader)), path);
        m.enableInstancing = true;
        if (texture != null)
        {
            m.SetTexture("_BaseMap", Texture(texture, false));
            // sem isto o recorte some nos mipmaps e as copas ficam ralas ao longe
            if (leafTexture && AssetImporter.GetAtPath(texture) is TextureImporter imp && !imp.mipMapsPreserveCoverage)
            {
                imp.mipMapsPreserveCoverage = true;
                imp.alphaTestReferenceValue = 0.4f;
                imp.SaveAndReimport();
            }
        }
        init(m);
        EditorUtility.SetDirty(m);
        return Mats[name] = m;
    }

    static Material PlantMat(string model, string source, bool leaf, Biome b, int tint)
    {
        const string Mega = Art + "/MegaNature/Textures/", Kit = Art + "/FoliageKit/Textures/";
        bool kit = model.StartsWith("F1_"), kitWood = kit && (model.StartsWith("F1_Tree") || model.StartsWith("F1_Bush"));
        if (source == "Rocks" || source == "PathRocks" || source == "Mushrooms")
            return BioMat("Bio_" + source, "Eldren/Toon/ToonStylized", Mega + source + (source == "Mushrooms" ? "" : "_Diffuse") + ".png", false, m =>
            {
                m.SetFloat("_EnvironmentMode", 1);
                m.SetFloat("_EnableOutline", 0);
                m.SetFloat("_EnableSpecular", 0);
                if (source != "Mushrooms") m.SetColor("_BaseColor", new Color(1.5f, 1.5f, 1.45f)); // textura escura
            });

        string file = kitWood ? (leaf ? "F1_Leaves_Map1" : "bark1_baseColor") : kit ? "F1_Foliage_Map1" : source == "Leaves_Pine" ? "Leaf_Pine" : source;
        bool tinted = kitWood ? leaf : source.StartsWith("Leaves_");
        bool bark = !leaf;
        string name = tinted ? $"Bio_{file}_{b.name}_{tint}" : "Bio_" + file;
        return BioMat(name, "Eldren/Environment/ToonFoliageTree", (kit ? Kit : Mega) + file + ".png", !bark, m =>
        {
            m.SetColor("_BaseColor", tinted ? Hex(b.leaves[tint]) : kit && leaf ? new Color(1.5f, 1.5f, 1.4f) : source == "Bark_DeadTree" ? new Color(2.4f, 2.2f, 2f) : Color.white);
            m.SetFloat("_Cutoff", bark ? 0 : 0.4f);
            m.SetColor("_ShadowTint", new Color(0.553f, 0.620f, 0.784f));
            m.SetFloat("_ShadowThreshold", 0.15f);
            // o balanço cresce com a altura em metros: tronco e copa precisam do mesmo valor para não se separar
            m.SetFloat("_WindSwayStrength", 0.012f);
            m.SetFloat("_WindFlutterStrength", bark ? 0 : 0.035f);
        });
    }

    static GameObject BioAsset(string model) =>
        AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}/{(model.StartsWith("F1_") ? "FoliageKit" : "MegaNature")}/Models/{model}.fbx")
        ?? throw new FileNotFoundException("modelo não importado: " + model);

    static Material[][] BioMats(string model, Biome b, int tint)
    {
        var rends = BioAsset(model).GetComponentsInChildren<MeshRenderer>();
        float top = rends.Max(r => r.bounds.max.y);
        return rends.Select(r => r.sharedMaterials.Select(m =>
        {
            // no FoliageKit todos os materiais se chamam "Lit": a copa é a malha mais alta
            bool leaf = model.StartsWith("F1_Tree") ? r.bounds.max.y >= top - 0.01f : !m.name.StartsWith("Bark_");
            return PlantMat(model, m.name, leaf, b, tint);
        }).ToArray()).ToArray();
    }

    static GameObject BioModel(string model, Biome b, int tint, Transform parent, Vector3 pos, Quaternion rot, float scale)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(BioAsset(model), parent.gameObject.scene);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = Vector3.one * scale;
        var mats = BioMats(model, b, tint);
        var rends = go.GetComponentsInChildren<MeshRenderer>();
        for (int i = 0; i < rends.Length; i++) rends[i].sharedMaterials = mats[i];
        return go;
    }

    static readonly string[] TreeNames = { "NormalTree", "MapleTree", "BirchTree", "PineTree", "CommonTree", "Pine_", "TwistedTree", "DeadTree", "F1_Tree" };
    static readonly string[] PlantNames = { "Bush", "Plant_", "Grass_", "Flower_", "Clover", "Fern", "Mushroom", "F1_" };

    static void BuildBiomes(Transform root)
    {
        // materiais antes: reimportar textura desfaz a posição de modelos recém-criados
        foreach (var b in Biomes)
        {
            foreach (var (model, _) in b.trees) { BioMats(model, b, 0); BioMats(model, b, 1); }
            foreach (var (model, _) in b.plants) BioMats(model, b, 2);
        }
        for (int i = 1; i <= 3; i++) BioMats("Rock_Medium_" + i, Biomes[0], 0);

        var groups = new[] { root.Find("Natureza"), root.Find("Expansão/Arbustos"), root.Find("Expansão/Pedras") };
        var all = groups.Where(g => g).SelectMany(g => g.Cast<Transform>()).ToList();
        int trees = 0, plants = 0, rocks = 0;
        for (int i = 0; i < all.Count; i++)
        {
            if (i % 100 == 0) EditorUtility.DisplayProgressBar("Eldren", "Biomas", i / (float)all.Count);
            var old = all[i];
            var p = old.localPosition;
            // sorteio pela posição: repetir o menu dá o mesmo resultado
            var dice = new System.Random((int)(p.x * 100) * 73856093 ^ (int)(p.z * 100) * 19349663);
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            var biome = BiomeNear(p.x, p.z);

            if (TreeNames.Any(old.name.StartsWith))
            {
                var (model, scale) = biome.trees[dice.Next(biome.trees.Length)];
                var was = old.GetComponent<CapsuleCollider>();
                float radius = model.StartsWith("Twisted") ? 0.6f : was ? was.radius * old.localScale.x : 0.35f;
                scale *= R(0.9f, 1.35f);
                PlantTree(model, biome, dice, old.parent, p, old.localRotation, scale, radius);
                trees++;
            }
            else if (old.name.StartsWith("Rock_"))
            {
                if (old.name.StartsWith("Rock_Medium")) continue;
                var was = old.GetComponentInChildren<Renderer>().bounds;
                var go = BioModel("Rock_Medium_" + (1 + dice.Next(3)), biome, 0, old.parent, p, old.localRotation, 1);
                var now = go.GetComponentInChildren<Renderer>().bounds;
                // nunca maior que a pedra antiga: o que estava livre continua livre
                float s = Mathf.Min(was.size.x / now.size.x, was.size.z / now.size.z);
                // estica só na altura, para as pedras altas continuarem altas
                go.transform.localScale = new Vector3(s, Mathf.Clamp(was.size.y * 0.9f / now.size.y, s, s * 2.2f), s);
                now = go.GetComponentInChildren<Renderer>().bounds;
                go.transform.position += new Vector3(was.center.x - now.center.x, was.min.y - now.min.y, was.center.z - now.center.z);
                foreach (var f in go.GetComponentsInChildren<MeshFilter>()) f.gameObject.AddComponent<MeshCollider>().convex = true;
                foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
                rocks++;
            }
            else if (PlantNames.Any(old.name.StartsWith))
            {
                var (model, scale) = biome.plants[dice.Next(biome.plants.Length)];
                var go = BioModel(model, biome, 2, old.parent, p, old.localRotation, scale * R(0.8f, 1.4f));
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                    if (!model.Contains("Bush")) r.shadowCastingMode = ShadowCastingMode.Off;
                var lod = go.AddComponent<LODGroup>(); // some quando ocupa menos de 1,5% da altura da tela
                lod.SetLODs(new[] { new LOD(0.015f, go.GetComponentsInChildren<Renderer>()) });
                lod.RecalculateBounds();
                plants++;
            }
            else continue;
            Object.DestroyImmediate(old.gameObject);
        }
        BuildGroves(root);
        PaintGround();
        Debug.Log($"[Eldren] Biomas: {trees} árvores, {rocks} pedras, {plants} plantas");
    }

    /// Árvores novas onde havia poucas: mina, ruínas e arredores da vila.
    static void BuildGroves(Transform root)
    {
        var home = root.Find("Expansão");
        var old = home.Find("Bosques");
        if (old) Object.DestroyImmediate(old.gameObject);
        var t = Group("Bosques", home, Vector3.zero);
        Physics.SyncTransforms();
        var story = root.Find("Etapa C");
        var keep = story ? story.GetComponentsInChildren<Transform>().Select(x => new Vector2(x.position.x, x.position.z)).ToArray() : new Vector2[0];
        var dice = new System.Random(23);
        float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        foreach (var (name, count, inner, outer) in new[] { ("Valebruma", 45, 112f, 160f), ("Mina", 70, 30f, 105f), ("Ruinas", 80, 34f, 125f) })
        {
            var b = Biomes.First(x => x.name == name);
            for (int made = 0, tries = 0; made < count && tries < count * 40; tries++)
            {
                float ang = R(0, Mathf.PI * 2), r = R(inner, outer), x = b.center.x + Mathf.Cos(ang) * r, z = b.center.y + Mathf.Sin(ang) * r;
                if (!FreeSpot(x, z, 7) || Covered(x, z, 2f) || keep.Any(k => (k - new Vector2(x, z)).sqrMagnitude < 25)) continue;
                var (model, scale) = b.trees[dice.Next(b.trees.Length)];
                PlantTree(model, b, dice, t, P(x, TerrainY(x, z), z), Quaternion.Euler(0, R(0, 360), 0), scale * R(0.9f, 1.35f), model.StartsWith("Twisted") ? 0.6f : 0.35f);
                Physics.SyncTransforms();
                made++;
            }
        }
    }

    static void PlantTree(string model, Biome b, System.Random dice, Transform parent, Vector3 pos, Quaternion rot, float scale, float radius)
    {
        var go = BioModel(model, b, dice.NextDouble() < 0.3 ? 1 : 0, parent, pos, rot, scale);
        var trunk = go.AddComponent<CapsuleCollider>(); // só o tronco bloqueia; a copa não
        trunk.radius = radius / scale;
        trunk.height = 5 / scale;
        trunk.center = P(0, 2 / scale, 0);
    }

    /// Mesma pintura da textura, em outra cor: o verde original não aceita ser tingido de azul.
    static Texture2D Recolor(string file, string name, Color tint)
    {
        string path = $"{Gen}/{name}.png";
        var src = new Texture2D(2, 2);
        src.LoadImage(File.ReadAllBytes($"{Art}/FoliageKit/Textures/{file}.png"));
        var px = src.GetPixels();
        float mean = px.Average(c => c.grayscale);
        for (int i = 0; i < px.Length; i++) px[i] = tint * Mathf.Lerp(1, px[i].grayscale / mean, 0.8f);
        for (int i = 0; i < px.Length; i++) px[i].a = 1;
        src.SetPixels(px);
        File.WriteAllBytes(path, src.EncodeToPNG());
        Object.DestroyImmediate(src);
        AssetDatabase.ImportAsset(path);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// Texturas pintadas no chão: grama, terra nas estradas, rocha nas encostas, grama fria na mina e nas ruínas, calçamento nas ruas da vila.
    static void PaintGround()
    {
        var d = Terrain.activeTerrain.terrainData;
        TerrainLayer Paint(string name, Texture2D texture, float tile)
        {
            var layer = Layer(name, "#7C9A8A");
            layer.diffuseTexture = texture;
            layer.tileSize = Vector2.one * tile;
            layer.diffuseRemapMax = Vector4.one;
            layer.smoothness = 0;
            EditorUtility.SetDirty(layer);
            return layer;
        }
        const int n = 1024;
        d.alphamapResolution = n;
        var next = new float[n, n, 5];
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float x = i / (n - 1f) * Size - Size / 2, z = j / (n - 1f) * Size - Size / 2;
                float cold = 0;
                foreach (var b in Biomes.Where(b => b.name == "Mina" || b.name == "Ruinas"))
                    cold = Mathf.Max(cold, 1 - Smooth(0.8f, 1.15f, Vector2.Distance(new Vector2(x, z), b.center) / b.radius + noise.GetNoise(x * 2, z * 2) * 0.2f));
                float r = new Vector2(x, z).magnitude, wobble = noise.GetNoise(x * 12, z * 12), road = RoadDistance(x, z);
                bool town = r < WallRadius;
                float stone = !town ? 0 : Mathf.Max(1 - Smooth(3, 3.8f, road + wobble * 0.5f), 1 - Smooth(2.5f, 3.3f, Mathf.Abs(r - RingStreet) + wobble * 0.5f), 1 - Smooth(15, 16, r));
                float dirt = town ? 1 - Smooth(4, 5.5f, Mathf.Min(road, Mathf.Abs(r - RingStreet), r - 12) + wobble) : 1 - Smooth(2.2f, 4, road);
                // a trilha vai ficando estreita e falhada até quase sumir no mato
                if (x < -100 && z < -80) dirt = Mathf.Max(dirt, (1 - Smooth(1.3f, 2.8f, TrailDistance(x, z) + wobble * 1.4f)) * 0.9f, 1 - Smooth(11, 15, Vector2.Distance(new Vector2(x, z), V(Market.x, Market.z)) + wobble * 4));
                dirt = Mathf.Max(0, dirt - stone);
                float rock = town ? 0 : (1 - dirt) * Smooth(28f, 42f, d.GetSteepness(i / (n - 1f), j / (n - 1f)));
                float grass = 1 - stone - dirt - rock;
                next[j, i, 0] = grass * (1 - cold);
                next[j, i, 1] = dirt;
                next[j, i, 2] = rock;
                next[j, i, 3] = grass * cold;
                next[j, i, 4] = stone;
            }
        d.terrainLayers = new[]
        {
            Paint("Grama", Recolor("grass_baseColor", "Chao_Grama", Hex("#7C9F3F")), 14),
            Paint("Terra", Recolor("ground_baseColor", "Chao_Terra", Hex("#B39468")), 7),
            Layer("Rocha", "#77726A"),
            Paint("Grama fria", Recolor("grass_baseColor", "Chao_GramaFria", Hex("#6F9A80")), 14),
            Paint("Calçamento", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Gen}/Chao_Pedra.png"), 6),
        };
        d.SetAlphamaps(0, 0, next);
    }

    static GameObject DetailPrefab(string model, string name, Material[] mats)
    {
        Directory.CreateDirectory(Prefabs);
        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().sharedMesh = BioAsset(model).GetComponentInChildren<MeshFilter>().sharedMesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = mats;
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{Prefabs}/Detail_{name}.prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static void BuildGrass()
    {
        const int Res = 1024;
        var ter = Terrain.activeTerrain;
        var d = ter.terrainData;
        Material Blade(Biome b) => BioMat("Bio_Grama_" + b.name, "Eldren/Environment/ToonStylizedGrass", null, false, m =>
        {
            m.SetColor("_RootColor", Hex(b.grassRoot));
            m.SetColor("_TipColor", Hex(b.grassTip));
            m.SetColor("_ShadowTint", new Color(0.553f, 0.620f, 0.784f));
            m.SetFloat("_WindWaveStrength", 0.12f);
        });
        DetailPrototype Kind(string model, string name, Material[] mats, float w0, float w1, float h0, float h1) => new DetailPrototype
        {
            prototype = DetailPrefab(model, name, mats), usePrototypeMesh = true, useInstancing = true, renderMode = DetailRenderMode.VertexLit,
            minWidth = w0, maxWidth = w1, minHeight = h0, maxHeight = h1,
            healthyColor = Color.white, dryColor = Color.white, noiseSpread = 0.3f, alignToGround = 0.6f,
        };
        // camadas 0-4: grama baixa de cada região; 5-9: grama alta; depois flores e seixos
        int k = Biomes.Length, flowerA = 2 * k, flowerB = flowerA + 1, pebble = flowerA + 2;
        d.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
        d.SetDetailResolution(Res, 32);
        d.detailPrototypes = Biomes.Select(b => Kind("Grass_Common_Short", "Baixa_" + b.name, new[] { Blade(b) }, 1f, 1.5f, 0.28f, 0.42f))
            .Concat(Biomes.Select(b => Kind("Grass_Common_Tall", "Alta_" + b.name, new[] { Blade(b) }, 0.8f, 1.2f, 0.35f, 0.6f)))
            .Concat(new[]
            {
                Kind("F1_Flower1Patch", "Flor_branca", BioMats("F1_Flower1Patch", Biomes[0], 2)[0], 1.1f, 1.6f, 1.1f, 1.6f),
                Kind("F1_Flower4Patch", "Flor_laranja", BioMats("F1_Flower4Patch", Biomes[0], 2)[0], 1.1f, 1.6f, 1.1f, 1.6f),
                Kind("Pebble_Round_1", "Seixo", BioMats("Pebble_Round_1", Biomes[0], 0)[0], 0.6f, 1.3f, 0.6f, 1.3f),
            }).ToArray();

        var maps = d.detailPrototypes.Select(_ => new int[Res, Res]).ToArray();
        var alpha = d.GetAlphamaps(0, 0, d.alphamapWidth, d.alphamapHeight);
        for (int j = 0; j < Res; j++)
            for (int i = 0; i < Res; i++)
            {
                float x = (i + 0.5f) / Res * Size - Size / 2, z = (j + 0.5f) / Res * Size - Size / 2;
                int ai = i * d.alphamapWidth / Res, aj = j * d.alphamapHeight / Res;
                float dirt = alpha[aj, ai, 1] + alpha[aj, ai, 4], rock = alpha[aj, ai, 2];
                if (dirt > 0.3f || Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) > 428 || Mathf.Abs(x - RiverX(z)) < 20) continue;
                if (new Vector2(x, z).sqrMagnitude < 110 * 110 && Covered(x, z, 0.5f)) continue;
                double roll = rng.NextDouble();
                if (rock > 0.4f || dirt > 0.05f) { if (roll < 0.15) maps[pebble][j, i] = 1; continue; }
                int b = System.Array.IndexOf(Biomes, BiomeNear(x, z));
                // no mercado o roxo aparece em manchas sobre a grama da floresta
                if (Biomes[b].name == "Mercado" && noise.GetNoise(x * 9, z * 9) + (float)roll * 0.4f < 0.12f) b = 2;
                float clump = noise.GetNoise(x * 5, z * 5); // manchas de grama alta e clareiras
                bool village = new Vector2(x, z).magnitude < 100; // na vila só grama baixa
                if (!village && clump > -0.1f) maps[k + b][j, i] = roll < 0.4 + clump ? 2 : 1;
                maps[b][j, i] = roll < 0.6 ? 2 : 1;
                if (clump > 0.2f && roll < 0.10) maps[flowerA][j, i] = 1;
                else if (clump < -0.15f && roll < 0.08) maps[flowerB][j, i] = 1;
                if (roll > 0.985) maps[pebble][j, i] = 1;
            }
        for (int layer = 0; layer < maps.Length; layer++) d.SetDetailLayer(0, 0, layer, maps[layer]);
        ter.detailObjectDistance = 90;
        ter.detailObjectDensity = 1;
        EditorUtility.SetDirty(d);
    }
}
