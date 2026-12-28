using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Gera o blockout da Etapa B. Nunca sobrescreve a cena: apague-a para gerar de novo.
[InitializeOnLoad]
public static partial class BlockoutBuilder
{
    const string ScenePath = "Assets/_Game/Scenes/Eldren_Overworld.unity";
    const string Gen = "Assets/_Game/Materials";
    const string Report = "Documentation/stage-b-check.txt";
    const float Size = 900f, Height = 150f;

    static BlockoutBuilder()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(ScenePath) && !EditorApplication.isPlayingOrWillChangePlaymode) Build();
        };
    }

    static Vector3 P(float x, float h, float z) => new Vector3(x, h, z);

    // y = altura do terreno em cada ponto do caminho
    static readonly Vector3[][] Paths =
    {
        new[] { P(0,12,-90), P(0,12,0), P(30,12,85), P(60,18,135), P(100,25,175), P(185,36,195), P(285,50,240) },
        new[] { P(100,25,175), P(20,50,235), P(-80,82,255), P(-108,90,269), P(-170,90,300) },
        new[] { P(0,12,0), P(-20,12,-45), P(-55,11,-60), P(-120,10,-95) },
        new[] { P(0,12,0), P(-26,12,-24) },
        new[] { P(0,12,0), P(32,12,-20) },
        new[] { P(0,12,0), P(30,12,30) },
        new[] { P(0,12,0), P(70,12,18) },
        new[] { P(0,12,0), P(-62,12,40) },
    };

    // zonas planas: x, altura, z + raio
    static readonly (Vector3 c, float r)[] Flats =
    {
        (P(0,12,0), 100), (P(100,25,175), 24), (P(285,50,240), 40), (P(-170,90,300), 45), (P(-120,10,-95), 22),
    };

    static FastNoiseLite noise;
    static System.Random rng;

    static float Smooth(float a, float b, float v)
    {
        float t = Mathf.Clamp01((v - a) / (b - a));
        return t * t * (3 - 2 * t);
    }

    static float RiverX(float z) => -320f + 22f * Mathf.Sin(z / 70f);

    static float PathDistance(float x, float z, Vector3[] path, int i, out float h)
    {
        Vector2 a = new Vector2(path[i].x, path[i].z), b = new Vector2(path[i + 1].x, path[i + 1].z), p = new Vector2(x, z);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
        h = Mathf.Lerp(path[i].y, path[i + 1].y, t);
        return Vector2.Distance(p, a + (b - a) * t);
    }

    static float NearestPath(float x, float z) =>
        Mathf.Min(RoadDistance(x, z), TrailDistance(x, z), new Vector2(x, z).sqrMagnitude < WallRadius * WallRadius ? RingDistance(x, z) : float.MaxValue);

    static float HeightAt(float x, float z)
    {
        float sum = 0, weights = 0;
        foreach (var path in Paths)
            foreach (var p in path)
            {
                float d2 = (x - p.x) * (x - p.x) + (z - p.z) * (z - p.z);
                float w = 1f / (d2 * d2 + 1e5f);
                sum += p.y * w;
                weights += w;
            }
        float h = sum / weights + noise.GetNoise(x, z) * 9f;

        float ps = 0, pw = 0, blend = 0;
        foreach (var path in Paths)
            for (int i = 0; i < path.Length - 1; i++)
            {
                float w = 1f - Smooth(5f, 28f, PathDistance(x, z, path, i, out float ph));
                if (w <= 0) continue;
                float w4 = w * w * w * w + 1e-6f;
                ps += ph * w4;
                pw += w4;
                blend = Mathf.Max(blend, w);
            }
        if (pw > 0) h = Mathf.Lerp(h, ps / pw, blend);

        foreach (var (c, r) in Flats)
            h = Mathf.Lerp(h, c.y, 1f - Smooth(r, r + 25f, Vector2.Distance(new Vector2(x, z), new Vector2(c.x, c.z))));

        h = Relief(x, z, h);
        h = Mathf.Lerp(3f, h, Smooth(8f, 28f, Mathf.Abs(x - RiverX(z))));
        h += Smooth(385f, 440f, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z))) * 55f; // cordilheira da borda
        return h;
    }

    static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();

    static Material Mat(string name, string hex, bool glow = false)
    {
        if (Mats.TryGetValue(name, out var m) && m) return m;
        string path = $"{Gen}/{name}.mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = c, enableInstancing = true };
            m.SetFloat("_Smoothness", 0.05f);
            if (glow)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * 2f);
            }
            AssetDatabase.CreateAsset(m, path);
        }
        return Mats[name] = m;
    }

    static GameObject Shape(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collide = true)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        var col = go.GetComponent<Collider>();
        if (!collide) Object.DestroyImmediate(col);
        else if (type == PrimitiveType.Cylinder)
        {
            // o cilindro vem com cápsula arredondada; a malha convexa acompanha o que se vê
            Object.DestroyImmediate(col);
            go.AddComponent<MeshCollider>().convex = true;
        }
        go.isStatic = true;
        return go;
    }

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collide = true) =>
        Shape(PrimitiveType.Cube, name, parent, pos, scale, mat, collide);

    static Transform Group(string name, Transform parent, Vector3 pos, float yaw = 0)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        t.localRotation = Quaternion.Euler(0, yaw, 0);
        return t;
    }

    static Vector3 Ground(float x, float z) => new Vector3(x, HeightAt(x, z), z);

    static void Sign(Transform parent, Vector3 pos, string text)
    {
        var t = Group("Placa " + text, parent, pos);
        var tm = t.gameObject.AddComponent<TextMesh>();
        tm.text = text;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.fontSize = 64;
        tm.characterSize = 0.08f;
        tm.color = Color.white;
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.font = font;
        t.GetComponent<MeshRenderer>().sharedMaterial = SignMat(font);
    }

    static Material SignMat(Font font)
    {
        string path = $"{Gen}/Placa.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) return m;
        m = new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Game/Shaders/Sign.shader")) { mainTexture = font.material.mainTexture };
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    const string Art = "Assets/_Game/Art";

    // material do OBJ -> (textura, normal, recorte por alfa)
    static Material ArtMat(string name)
    {
        bool village = name.StartsWith("MI_");
        if (name == "MI_WindowGlass") return Mat("Vidro", "#2B3A4A");
        string tex = village ? "T_" + name.Substring(3).Replace("_Wear", "") + "_BaseColor.png"
            : name == "Rock" ? "Rocks.jpg"
            : name == "None" ? "Grass.png"
            : name.EndsWith("_Bark") ? name + ".jpg" : name + ".png";
        if (Mats.TryGetValue(name, out var m) && m) return m;
        string folder = $"{Art}/{(village ? "Village" : "Nature")}/Textures/";
        string path = $"{Gen}/{name}.mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            bool cutout = name.EndsWith("Leaves") || name == "Flowers" || name == "None" || name == "Grass";
            var baseMap = Texture(folder + tex, false);
            if (!baseMap) Debug.LogWarning($"[Eldren] sem textura para o material {name}");
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true, mainTexture = baseMap };
            m.SetFloat("_Smoothness", 0.08f);
            // texturas escuras do pacote: clareia para combinar com o chão
            if (name == "Grass" || name == "None") m.color = new Color(1.35f, 1.5f, 1.15f);
            if (name == "Rock") m.color = new Color(2.2f, 2.15f, 2.05f);
            if (village && File.Exists(folder + tex.Replace("BaseColor", "Normal")))
            {
                m.SetTexture("_BumpMap", Texture(folder + tex.Replace("BaseColor", "Normal"), true));
                m.EnableKeyword("_NORMALMAP");
            }
            if (cutout)
            {
                m.SetFloat("_AlphaClip", 1);
                m.SetFloat("_Cutoff", 0.4f);
                m.SetFloat("_Cull", 0);
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }
            AssetDatabase.CreateAsset(m, path);
        }
        return Mats[name] = m;
    }

    static Texture2D Texture(string path, bool normal)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return null;
        var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        if (imp.textureType != type || imp.maxTextureSize != 1024)
        {
            imp.textureType = type;
            imp.maxTextureSize = 1024;
            imp.alphaIsTransparency = !normal;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static GameObject Model(string pack, string name, Transform parent, Vector3 pos, float yaw = 0, bool meshCollider = false)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}/{pack}/Models/{name}.obj");
        if (!asset) throw new FileNotFoundException("modelo não importado: " + name);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent.gameObject.scene);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        foreach (var rend in go.GetComponentsInChildren<MeshRenderer>())
        {
            rend.sharedMaterials = rend.sharedMaterials.Select(x => pack == "Town" ? TownMat(name, x.name.Split(' ')[0]) : ArtMat(x.name.Split(' ')[0])).ToArray();
            if (meshCollider) rend.gameObject.AddComponent<MeshCollider>();
        }
        foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
        return go;
    }

    /// Casa modular (módulos de 2 m). Frente local é -Z; +Z é a face externa das peças do kit.
    static Transform House(Transform parent, string name, float x, float z, float yaw, int w, int d, bool open)
    {
        var t = Group(name, parent, Ground(x, z), yaw);
        int front = w / 2, side = d / 2, door = front / 2;

        void Wall(Vector3 pos, float wallYaw, bool isDoor, bool window)
        {
            var piece = isDoor ? "Wall_Plaster_Door_Flat" : window ? "Wall_Plaster_Window_Wide_Flat" : "Wall_Plaster_Straight";
            var wall = Model("Village", piece, t, pos, wallYaw, true).transform;
            if (window) Model("Village", "Window_Wide_Flat1", wall, Vector3.zero);
            if (isDoor) Model("Village", "DoorFrame_Flat_WoodDark", wall, Vector3.zero);
        }
        for (int i = 0; i < front; i++)
        {
            float px = -w / 2f + 1 + i * 2;
            Wall(P(px, 0, -d / 2f), 180, i == door, i != door && i % 2 == 0);
            Wall(P(px, 0, d / 2f), 0, false, i == door);
            if (i == door && !open)
            {
                // o pivô da porta é a dobradiça: centraliza pelo volume desenhado
                var leaf = Model("Village", "Door_2_Flat", t, P(px, 0, -d / 2f), 180, true);
                var center = t.InverseTransformPoint(leaf.GetComponentInChildren<Renderer>().bounds.center);
                leaf.transform.localPosition += P(px - center.x, 0, 0);
            }
        }
        for (int i = 0; i < side; i++)
        {
            float pz = -d / 2f + 1 + i * 2;
            Wall(P(w / 2f, 0, pz), 90, false, i % 2 == 1);
            Wall(P(-w / 2f, 0, pz), -90, false, i % 2 == 1);
        }
        foreach (var (cx, cz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
            Model("Village", "Corner_Exterior_Wood", t, P(cx * w / 2f, 0, cz * d / 2f));
        for (int i = 0; i < front; i++)
            for (int j = 0; j < side; j++)
                Model("Village", "Floor_WoodDark", t, P(-w / 2f + 1 + i * 2, 0.02f, -d / 2f + 1 + j * 2));

        Model("Village", $"Roof_RoundTiles_{w}x{d}", t, P(0, 3, 0), 0, true);
        Model("Village", $"Roof_Front_Brick{w}", t, P(0, 3, d / 2f));
        Model("Village", $"Roof_Front_Brick{w}", t, P(0, 3, -d / 2f), 180);
        Sign(t, P(0, 2.75f, -d / 2f - 0.5f), open ? name : name + "\n(em breve)");
        return t;
    }

    static void Lantern(Transform parent, float x, float z)
    {
        var t = Group("Lanterna", parent, Ground(x, z));
        Box("Poste", t, P(0, 1.4f, 0), P(0.15f, 2.8f, 0.15f), Mat("Porta", "#4A2F1D"));
        Box("Luz", t, P(0, 2.9f, 0), P(0.35f, 0.35f, 0.35f), Mat("Lanterna", "#FFB45A", true), false);
        var l = Group("Ponto de luz", t, P(0, 2.9f, 0)).gameObject.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.7f, 0.35f);
        l.range = 10f;
        l.intensity = 4f;
    }

    static void Tree(Transform parent, float x, float z, bool pine)
    {
        var kinds = new[] { "NormalTree", "MapleTree", "BirchTree" };
        string kind = pine ? "PineTree" : kinds[rng.Next(kinds.Length)];
        var go = Model("Nature", $"{kind}_{1 + rng.Next(5)}", parent, Ground(x, z), rng.Next(360));
        go.transform.localScale = Vector3.one * (0.9f + (float)rng.NextDouble() * 0.6f);
        var trunk = go.AddComponent<CapsuleCollider>(); // só o tronco bloqueia; a copa não
        trunk.radius = 0.3f;
        trunk.height = 4f;
        trunk.center = P(0, 2, 0);
    }

    static void Anchor(Transform parent, string id, string label, float x, float z, float radius, bool safe = false)
    {
        var a = Group("Anchor " + id, parent, Ground(x, z)).gameObject.AddComponent<LocationAnchor>();
        a.id = id;
        a.displayName = label;
        a.radius = radius;
        a.safeZone = safe;
    }

    static TerrainLayer Layer(string name, string hex)
    {
        string path = $"{Gen}/{name}.terrainlayer";
        var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (layer) return layer;
        ColorUtility.TryParseHtmlString(hex, out var c);
        var tex = new Texture2D(64, 64);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                var px = c * (0.9f + (float)rng.NextDouble() * 0.2f);
                px.a = 0; // o terreno do URP lê o alfa como brilho
                tex.SetPixel(x, y, px);
            }
        tex.Apply();
        AssetDatabase.CreateAsset(tex, $"{Gen}/{name}_tex.asset");
        layer = new TerrainLayer { diffuseTexture = tex, tileSize = new Vector2(8, 8) };
        AssetDatabase.CreateAsset(layer, path);
        return layer;
    }

    static void BuildTerrain(Transform root)
    {
        var data = new TerrainData { heightmapResolution = 513, alphamapResolution = 512 };
        data.size = new Vector3(Size, Height, Size);
        AssetDatabase.CreateAsset(data, $"{Gen}/EldrenTerrain.asset");
        int n = data.heightmapResolution;
        var heights = new float[n, n];
        for (int j = 0; j < n; j++)
        {
            if (j % 32 == 0) EditorUtility.DisplayProgressBar("Eldren", "Terreno", j / (float)n);
            for (int i = 0; i < n; i++)
                heights[j, i] = HeightAt(i / (n - 1f) * Size - Size / 2, j / (n - 1f) * Size - Size / 2) / Height;
        }
        data.SetHeights(0, 0, heights);

        data.terrainLayers = new[] { Layer("Grama", "#5E8A45"), Layer("Terra", "#9A7650"), Layer("Rocha", "#77726A") };
        int a = data.alphamapResolution;
        var map = new float[a, a, 3];
        for (int j = 0; j < a; j++)
            for (int i = 0; i < a; i++)
            {
                float u = i / (a - 1f), v = j / (a - 1f);
                float x = u * Size - Size / 2, z = v * Size - Size / 2;
                float rock = Smooth(28f, 42f, data.GetSteepness(u, v));
                float dirt = 1f - Smooth(2.2f, 4f, NearestPath(x, z));
                dirt = Mathf.Max(dirt, 1f - Smooth(12f, 14f, new Vector2(x, z).magnitude));
                map[j, i, 1] = dirt;
                map[j, i, 2] = (1 - dirt) * rock;
                map[j, i, 0] = 1 - dirt - map[j, i, 2];
            }
        data.SetAlphamaps(0, 0, map);
        var go = Terrain.CreateTerrainGameObject(data);
        go.name = "Terreno";
        go.transform.SetParent(root, false);
        go.transform.position = new Vector3(-Size / 2, 0, -Size / 2);
        go.isStatic = true;
    }

    static void BuildBounds(Transform root)
    {
        var t = Group("Limites", root, Vector3.zero);
        for (int s = -1; s <= 1; s += 2)
        {
            foreach (var go in new[]
            {
                Box("Parede X", t, P(s * 430, 75, 0), P(2, 150, 862), Mat("Porta", "#4A2F1D")),
                Box("Parede Z", t, P(0, 75, s * 430), P(862, 150, 2), Mat("Porta", "#4A2F1D")),
            })
                Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
        }
        // rio: água visível e barreira na margem leste
        for (float z = -430; z < 430; z += 20)
        {
            float x = RiverX(z + 10);
            float yaw = Mathf.Atan2(RiverX(z + 20) - RiverX(z), 20) * Mathf.Rad2Deg;
            var water = Box("Água", t, P(x, 5f, z + 10), P(36, 0.2f, 22), Mat("Agua", "#3C7FA6"), false);
            water.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var wall = Box("Margem", t, P(x + 14, 20, z + 10), P(1, 40, 22), Mat("Porta", "#4A2F1D"));
            wall.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            Object.DestroyImmediate(wall.GetComponent<MeshRenderer>());
        }
    }

    static void BuildVillage(Transform root)
    {
        var v = Group("Valebruma", root, Vector3.zero);
        var stone = Mat("Pedra", "#8D8A84");
        var wood = Mat("Madeira", "#8A5A34");
        var dark = Mat("Porta", "#4A2F1D");

        var well = Group("Poço", v, Ground(0, 0));
        Shape(PrimitiveType.Cylinder, "Borda", well, P(0, 0.5f, 0), P(3, 0.5f, 3), stone);
        for (int s = -1; s <= 1; s += 2) Box("Pilar", well, P(s * 1.2f, 1.6f, 0), P(0.2f, 2.4f, 0.2f), wood);
        Box("Cobertura", well, P(0, 2.9f, 0), P(3.2f, 0.2f, 2f), Mat("Telhado", "#3F6B45"));

        var tavern = House(v, "Taverna de Mira", -34, -24, -90, 8, 10, true);
        Box("Balcão", tavern, P(0, 0.6f, 3.5f), P(5, 1.2f, 0.8f), wood);
        foreach (var x in new[] { -2.8f, 2.8f })
            Shape(PrimitiveType.Cylinder, "Mesa", tavern, P(x, 0.45f, -0.5f), P(1.4f, 0.45f, 1.4f), dark);

        var forge = House(v, "Ferraria de Borin", 40, -20, 90, 8, 8, true);
        Box("Forno", forge, P(-2.6f, 1.2f, 2.6f), P(2, 2.4f, 1.6f), stone);
        Box("Brasa", forge, P(-2.6f, 0.9f, 1.75f), P(1.1f, 0.6f, 0.1f), Mat("Lanterna", "#FFB45A", true), false);
        Box("Bigorna", forge, P(-1.5f, 0.5f, 0.6f), P(1.1f, 1f, 0.5f), Mat("Ferro", "#3A3D42"));
        Box("Bancada", forge, P(1.6f, 0.55f, 3), P(3, 1.1f, 1), wood);
        Model("Village", "Prop_Crate", forge, P(3, 0, -0.5f), 0, true);
        Model("Village", "Prop_Crate", forge, P(3, 0, 0.7f), 15, true);
        Model("Village", "Prop_Chimney", forge, P(-2.6f, 4, 2.6f));

        House(v, "Posto da guilda", 30, 37, 0, 8, 8, false);
        House(v, "Arquivo de Eldric", -62, 47, -90, 6, 8, false);
        House(v, "Estábulo", -70, -46, -90, 8, 12, false);
        House(v, "Casa do moleiro", 22, -50, 0, 6, 8, false);
        House(v, "Casa da tecelã", -18, 52, 0, 6, 8, false);

        foreach (var (x, z) in new[] { (-40f, 22f), (-33f, 32f), (-24f, 36f) })
        {
            var lot = Group("Lote comercial", v, Ground(x, z));
            Box("Bancada vazia", lot, P(0, 0.5f, 0), P(3, 1, 1.2f), wood);
            Sign(lot, P(0, 2, 0), "Lote livre");
        }
        for (int i = 0; i < 3; i++)
        {
            var dummy = Group("Alvo de treino", v, Ground(70 + i * 4, 18 + i * 3));
            Box("Poste", dummy, P(0, 0.9f, 0), P(0.2f, 1.8f, 0.2f), wood);
            Shape(PrimitiveType.Sphere, "Alvo", dummy, P(0, 1.9f, 0), Vector3.one * 0.7f, Mat("Alvo", "#B5402F"));
        }
        Sign(v, Ground(72, 14) + Vector3.up * 3, "Campo de treino");
        for (int i = 0; i < 4; i++)
            for (int j = 0; j < 5; j++)
                Model("Nature", i % 2 == 0 ? "Plant_1" : "Plant_2", v, Ground(-78 + i * 3, j * 2.5f));
        Sign(v, Ground(-73, 5) + Vector3.up * 2.5f, "Hortas");

        var gate = Group("Portão da floresta", v, Ground(30, 85), 25);
        for (int s = -1; s <= 1; s += 2) Box("Coluna", gate, P(s * 4, 2.5f, 0), P(1, 5, 1), wood);
        Box("Trave", gate, P(0, 5.2f, 0), P(10, 0.6f, 1), wood);
        Sign(gate, P(0, 6.2f, 0), "Floresta dos Sussurros");

        Model("Village", "Prop_Wagon", v, Ground(5, -92), 0, true);
        Model("Village", "Prop_Crate", v, Ground(6.8f, -90), 20, true);

        foreach (var (x, z) in new[] { (-13f, -2f), (8f, -12f), (-4f, 12f), (13f, -2f), (4f, -45f), (-4f, -75f), (11f, 48f), (20f, 70f), (-27f, -18f), (33f, -13f) })
            Lantern(v, x, z);

        // cerca ao redor da vila, aberta onde há caminho
        for (float deg = 0; deg < 360; deg += 1.15f)
        {
            float x = Mathf.Sin(deg * Mathf.Deg2Rad) * 102, z = Mathf.Cos(deg * Mathf.Deg2Rad) * 102;
            if (NearestPath(x, z) < 4) continue;
            var fence = Model("Village", "Prop_WoodenFence_Single", v, Ground(x, z), deg);
            var box = fence.AddComponent<BoxCollider>();
            box.center = P(0, 0.4f, 0);
            box.size = P(2.05f, 0.8f, 0.15f);
        }
    }

    static void BuildPlaces(Transform root)
    {
        var p = Group("Locais (blockout)", root, Vector3.zero);
        var rock = Mat("Pedra", "#8D8A84");
        var wood = Mat("Madeira", "#8A5A34");
        var crystal = Mat("Cristal", "#4FB8FF", true);

        var mine = Group("Entrada da mina", p, Ground(300, 250), 60);
        for (int s = -1; s <= 1; s += 2) Box("Suporte", mine, P(s * 3.5f, 2.5f, 0), P(0.8f, 5, 0.8f), wood);
        Box("Viga", mine, P(0, 5.3f, 0), P(8.6f, 0.8f, 1), wood);
        Box("Boca fechada", mine, P(0, 2.5f, 1), P(6.2f, 5, 0.5f), Mat("Escuro", "#141210"));
        Sign(mine, P(0, 6.6f, 0), "Mina de Pedraluz");

        var ruins = Group("Ruínas de Kael'Thar", p, Ground(-170, 312));
        for (int i = -2; i <= 2; i++)
            foreach (var z in new[] { 0f, 12f })
                Box("Pilar", ruins, P(i * 7, 3, z), P(1.4f, 6 - Mathf.Abs(i), 1.4f), rock);
        Sign(ruins, P(0, 9, 0), "Ruínas de Kael'Thar");

        var market = Group("Mercado das Sombras", p, Ground(-128, -101));
        for (int i = 0; i < 3; i++) Box("Banca", market, P(i * 4 - 4, 0.6f, 0), P(2.5f, 1.2f, 1.2f), Mat("Porta", "#4A2F1D"));
        Sign(market, P(0, 3.5f, 0), "Mercado (em breve)");

        var shard = Box("Cristal pulsante", p, Ground(108, 182) + Vector3.up, P(0.8f, 2.4f, 0.8f), crystal);
        shard.transform.rotation = Quaternion.Euler(12, 45, 8);
    }

    static void BuildNature(Transform root)
    {
        var t = Group("Natureza", root, Vector3.zero);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        bool Free(float x, float z, float margin) =>
            NearestPath(x, z) > margin && Mathf.Abs(x - RiverX(z)) > 26 && new Vector2(x, z).magnitude > 106 &&
            Flats.Skip(1).All(f => Vector2.Distance(new Vector2(x, z), new Vector2(f.c.x, f.c.z)) > f.r);

        void Scatter(int count, bool pine, System.Func<Vector2> pick)
        {
            for (int made = 0, tries = 0; made < count && tries < count * 20; tries++)
            {
                var q = pick();
                if (Mathf.Abs(q.x) > 425 || Mathf.Abs(q.y) > 425 || !Free(q.x, q.y, 7)) continue;
                Tree(t, q.x, q.y, pine);
                made++;
            }
        }
        Scatter(450, false, () =>
        {
            float ang = R(0, Mathf.PI * 2), r = Mathf.Sqrt(R(0, 1)) * 180;
            return new Vector2(100 + Mathf.Cos(ang) * r, 175 + Mathf.Sin(ang) * r);
        });
        Scatter(250, true, () =>
        {
            float ang = R(0, Mathf.PI * 2), r = Mathf.Sqrt(R(0, 1)) * 190;
            return new Vector2(100 + Mathf.Cos(ang) * r, 175 + Mathf.Sin(ang) * r);
        });
        Scatter(600, true, () => new Vector2(R(-420, 420), R(-420, 420)));

        foreach (var (x, z) in new[] { (-20f, 75f), (55f, 55f), (-55f, -70f), (50f, -65f), (-85f, 30f), (85f, -30f) })
            Tree(t, x, z, false);

        for (int i = 0; i < 180; i++)
        {
            float x = R(-400, 400), z = R(-400, 400);
            if (!Free(x, z, 6)) continue;
            var rk = Model("Nature", $"Rock_{1 + rng.Next(5)}", t, Ground(x, z), R(0, 360));
            rk.transform.localScale = Vector3.one * R(1f, 3f);
            foreach (var f in rk.GetComponentsInChildren<MeshFilter>()) f.gameObject.AddComponent<MeshCollider>().convex = true;
        }

        // vegetação rasteira, sem colisão
        // shortcut: sem LOD/culling por distância; medir na build antes de adensar
        string[] ground = { "Bush", "Bush_Small", "Bush_Flowers", "Grass_Large", "Grass_Small", "Grass_Large", "Flower_1_Clump", "Flower_3_Clump" };
        for (int made = 0, tries = 0; made < 1600 && tries < 20000; tries++)
        {
            bool inForest = made % 3 != 0;
            float x = inForest ? 100 + R(-150, 150) : R(-100, 100), z = inForest ? 175 + R(-150, 150) : R(-100, 100);
            bool village = new Vector2(x, z).magnitude < 100;
            if (NearestPath(x, z) < 4 || (village && new Vector2(x, z).magnitude < 75)) continue;
            var plant = Model("Nature", ground[rng.Next(ground.Length)], t, Ground(x, z), R(0, 360));
            plant.transform.localScale = Vector3.one * R(0.8f, 1.6f);
            made++;
        }
    }

    static void BuildPlayerAndLight(Transform root)
    {
        var sun = Group("Sol", root, Vector3.zero).gameObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.92f, 0.78f);
        sun.intensity = 1.4f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(38, -65, 0);
        RenderSettings.sun = sun;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 90;
        RenderSettings.fogEndDistance = 520;
        RenderSettings.fogColor = new Color(0.66f, 0.74f, 0.78f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.65f, 0.8f);
        RenderSettings.ambientEquatorColor = new Color(0.45f, 0.45f, 0.4f);
        RenderSettings.ambientGroundColor = new Color(0.2f, 0.18f, 0.14f);

        var player = new GameObject("Jogador") { layer = 2, tag = "Player" }; // 2 = Ignore Raycast
        player.transform.SetParent(root, false);
        player.transform.position = Ground(0, -90) + Vector3.up * 0.1f;
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.3f;
        cc.skinWidth = 0.03f;
        cc.center = P(0, 0.9f, 0);
        cc.slopeLimit = 45;
        cc.stepOffset = 0.2f; // o corpo sobe isto antes de avançar: com 0,4 batia na verga das portas
        var body = Shape(PrimitiveType.Capsule, "Corpo", player.transform, P(0, 0.9f, 0), P(0.8f, 0.9f, 0.8f), Mat("Heroi", "#7A3E8C"), false);
        var nose = Box("Frente", player.transform, P(0, 1.45f, 0.38f), P(0.4f, 0.15f, 0.12f), Mat("Lona", "#D8CBA8"), false);
        body.isStatic = nose.isStatic = false;
        body.layer = nose.layer = 2;

        var camGo = new GameObject("Câmera") { tag = "MainCamera" };
        camGo.transform.SetParent(root, false);
        camGo.transform.position = player.transform.position + P(0, 4, -7);
        var cam = camGo.AddComponent<Camera>();
        cam.farClipPlane = 700;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<ThirdPersonCamera>().target = player.transform;
        player.AddComponent<PlayerController>().cam = camGo.transform;
        camGo.AddComponent<RegionHud>().player = player.transform;
    }

    static void BuildAnchors(Transform root)
    {
        var t = Group("Anchors", root, Vector3.zero);
        Anchor(t, "village", "Valebruma", 0, 0, 110, true);
        Anchor(t, "forest", "Floresta dos Sussurros", 100, 175, 180);
        Anchor(t, "mine", "Mina de Pedraluz", 285, 240, 75);
        Anchor(t, "ruins", "Ruínas de Kael'Thar", -170, 300, 100);
        Anchor(t, "shadow_market", "Mercado das Sombras", Market.x, Market.z, 30);
    }

    [MenuItem("Eldren/Verificar caminhos")]
    static void Verify()
    {
        noise = MakeNoise();
        Physics.SyncTransforms();
        var routes = new Dictionary<string, Vector2[]>
        {
            ["caravana-praça-portão"] = new[] { V(0, -90), V(0, -10), V(7, 0), V(0, 10), V(30, 85) },
            ["praça-ferraria"] = new[] { V(7, 0), V(33, -21), V(39, -21) },
            ["praça-taverna"] = new[] { V(-7, 0), V(-26, -23), V(-33, -23) },
            ["portão-mina"] = new[] { V(30, 85), V(60, 135), V(100, 175), V(185, 195), V(285, 240) },
            ["floresta-ruínas"] = new[] { V(100, 175), V(20, 235), V(-80, 255), V(-108, 269), V(-170, 300) },
            ["praça-mercado"] = new[] { V(-7, 0), V(-20, -45), V(-55, -60) }.Concat(Trail.SkipLast(1).Select(p => V(p.x, p.z))).Append(V(-241, -240)).ToArray(),
            ["rua do anel"] = Enumerable.Range(0, 73).Select(i => V(Mathf.Sin(i * 5 * Mathf.Deg2Rad), Mathf.Cos(i * 5 * Mathf.Deg2Rad)) * RingStreet).ToArray(),
        };
        var sb = new StringBuilder();
        var terrain = Object.FindAnyObjectByType<Terrain>();
        foreach (var route in routes)
        {
            var problems = new List<string>();
            float maxSlope = 0;
            for (int i = 0; i < route.Value.Length - 1; i++)
            {
                Vector2 a = route.Value[i], b = route.Value[i + 1];
                int steps = Mathf.CeilToInt(Vector2.Distance(a, b) / 0.5f);
                for (int s = 0; s <= steps; s++)
                {
                    var q = Vector2.Lerp(a, b, s / (float)steps);
                    float slope = terrain.terrainData.GetSteepness((q.x + Size / 2) / Size, (q.y + Size / 2) / Size);
                    maxSlope = Mathf.Max(maxSlope, slope);
                    float h = terrain.SampleHeight(new Vector3(q.x, 0, q.y));
                    var hits = Physics.OverlapCapsule(new Vector3(q.x, h + 0.85f, q.y), new Vector3(q.x, h + 1.45f, q.y), 0.4f, ~0, QueryTriggerInteraction.Ignore)
                        .Where(c => !(c is TerrainCollider) && !(c is CharacterController)).ToArray();
                    if (hits.Length > 0 && problems.Count < 5)
                        problems.Add($"  bloqueio em ({q.x:0},{q.y:0}): {hits[0].transform.parent?.name}/{hits[0].name}");
                }
            }
            bool ok = problems.Count == 0 && maxSlope < 40;
            sb.AppendLine($"{(ok ? "OK   " : "FALHA")} {route.Key}: inclinação máx {maxSlope:0.0}°");
            problems.ForEach(x => sb.AppendLine(x));
        }
        Directory.CreateDirectory("Documentation");
        File.WriteAllText(Report, sb.ToString());
        Debug.Log("[Eldren] Verificação de caminhos:\n" + sb);
    }

    static Vector2 V(float x, float z) => new Vector2(x, z);

    static FastNoiseLite MakeNoise()
    {
        var n = new FastNoiseLite(1234);
        n.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
        n.SetFractalType(FastNoiseLite.FractalType.FBm);
        n.SetFractalOctaves(4);
        n.SetFrequency(0.008f);
        return n;
    }

    /// Guarda a cena aberta e o terreno (que fica em asset separado) antes de gerar por cima.
    static bool Backup(Scene open)
    {
        string dir = "Assets/_Game/Backup/" + System.DateTime.Now.ToString("yyyyMMdd-HHmmss");
        Directory.CreateDirectory(dir);
        AssetDatabase.Refresh();
        AssetDatabase.SaveAssets();
        return EditorSceneManager.SaveScene(open, dir + "/Eldren_Overworld.unity", true)
            && AssetDatabase.CopyAsset($"{Gen}/EldrenTerrain.asset", dir + "/EldrenTerrain.asset");
    }

    [MenuItem("Eldren/Gerar blockout (se não existir)")]
    static void Build()
    {
        if (File.Exists(ScenePath)) { Debug.LogWarning("[Eldren] A cena já existe; apague-a para gerar de novo."); return; }
        var previous = SceneManager.GetActiveScene();
        bool wasDirty = previous.isDirty, same = previous.path == ScenePath;
        if (same && wasDirty && !Backup(previous)) { Debug.LogError("[Eldren] Falha ao salvar a cópia de segurança; nada foi gerado."); return; }
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, same ? NewSceneMode.Single : NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            noise = MakeNoise();
            rng = new System.Random(42);
            Mats.Clear();
            Directory.CreateDirectory(Gen);
            AssetDatabase.Refresh();
            // antes de instanciar: reimportar textura desfaz a posição de modelos recém-criados
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Art + "/Village", Art + "/Nature" }))
                foreach (var rend in AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)).GetComponentsInChildren<MeshRenderer>())
                    foreach (var mat in rend.sharedMaterials) ArtMat(mat.name.Split(' ')[0]);
            var root = new GameObject("Eldren").transform;
            BuildTerrain(root);
            BuildBounds(root);
            BuildVillage(root);
            BuildPlaces(root);
            BuildNature(root);
            BuildAnchors(root);
            BuildPlayerAndLight(root);
            Expand(root);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            var list = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            // só troca a cena aberta se não houver trabalho não salvo
            if (!wasDirty) EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Verify();
            Debug.Log("[Eldren] cena gerada");
        }
        finally { EditorUtility.ClearProgressBar(); }
    }
}
