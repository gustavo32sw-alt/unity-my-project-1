using System.Collections.Generic;
using System.Linq;
using Eldren.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// Cidade murada em morros, com ruas calçadas, e a Floresta Sombria que se fecha até esconder o mercado.
/// Pode ser repetido: refaz só os grupos "Cidade", "Floresta Sombria" e "Mata dos Sussurros".
public static partial class BlockoutBuilder
{
    const float WallRadius = 102, RingStreet = 64;

    /// Sai da clareira no fim da estrada da vila e desce serpenteando até o mercado.
    static readonly Vector3[] Trail =
    {
        P(-120, 10, -95), P(-142, 9.5f, -135), P(-118, 8.5f, -178), P(-160, 7.5f, -212), P(-210, 6.5f, -198), P(-245, 6, -245),
    };
    static Vector3 Market => Trail[Trail.Length - 1];

    /// centro, raio, altura
    static readonly (Vector2 c, float r, float h)[] Hills =
    {
        (V(-50, 54), 54, 9), (V(64, -52), 48, 6), (V(0, -108), 62, 5),
    };

    static List<(string model, Vector2 at, float r, float yaw)> newHouses;
    static List<(Vector2 at, float r)> pads;

    static float HillAt(float x, float z) => Hills.Sum(k => k.h * (1 - Smooth(0, k.r, Vector2.Distance(V(x, z), k.c))));

    /// Relevo por cima do blockout original: morros da cidade, patamar de cada casa e o vale do mercado.
    static float Relief(float x, float z, float h)
    {
        if (new Vector2(x, z).sqrMagnitude < 170 * 170)
        {
            h += HillAt(x, z);
            Layout();
            float sum = 0, weights = 0, most = 0;
            foreach (var (at, r) in pads)
            {
                float d = Vector2.Distance(V(x, z), at);
                if (d > r + 3) continue;
                float w = 1 - Smooth(r, r + 3, d);
                sum += (12 + HillAt(at.x, at.y)) * w * w;
                weights += w * w;
                most = Mathf.Max(most, w);
            }
            if (weights > 0) h = Mathf.Lerp(h, sum / weights, most);
        }
        float near = float.MaxValue, level = 0;
        for (int i = 0; i < Trail.Length - 1; i++)
        {
            float d = PathDistance(x, z, Trail, i, out float ph);
            if (d < near) { near = d; level = ph; }
        }
        // barrancos dos dois lados: a trilha corre num sulco
        h = Mathf.Lerp(h, level, 1 - Smooth(4, 20, near));
        return Mathf.Lerp(h, Market.y, 1 - Smooth(17, 36, Vector2.Distance(V(x, z), V(Market.x, Market.z))));
    }

    static float TrailDistance(float x, float z) =>
        Enumerable.Range(0, Trail.Length - 1).Min(i => PathDistance(x, z, Trail, i, out _));

    static float RoadDistance(float x, float z)
    {
        float best = float.MaxValue;
        foreach (var path in Paths)
            for (int i = 0; i < path.Length - 1; i++) best = Mathf.Min(best, PathDistance(x, z, path, i, out _));
        return best;
    }

    static float RingDistance(float x, float z) => Mathf.Abs(new Vector2(x, z).magnitude - RingStreet);

    /// Onde cabem casas novas, em fila ao longo das ruas. Só depende do que já está na vila, então repetir dá o mesmo resultado.
    static void Layout()
    {
        if (newHouses != null) return;
        newHouses = new List<(string, Vector2, float, float)>();
        pads = new List<(Vector2, float)>();
        var taken = new List<(Vector2 at, float r)> { (V(0, 0), 17), (V(0, -92), 7), (V(30, 85), 6), (V(-73, 5), 9), (V(73, 19), 11) };
        var root = GameObject.Find("Eldren");
        if (!root) return;
        foreach (var group in new[] { "Valebruma", "Expansão/Prédios", "Etapa C/NPCs", "Etapa C/Recursos", "Etapa C/Pistas" })
            foreach (Transform c in root.transform.Find(group) ?? root.transform)
            {
                var at = V(c.position.x, c.position.z);
                if (at.magnitude > WallRadius || c.name.StartsWith("Prop_WoodenFence")) continue;
                var solid = c.GetComponentsInChildren<MeshRenderer>().Where(r => !r.GetComponent<TextMesh>()).Select(r => r.bounds).ToArray();
                float reach = solid.Length == 0 ? 1 : solid.Max(b => Mathf.Max(b.extents.x, b.extents.z, V(b.center.x - at.x, b.center.z - at.y).magnitude));
                if (reach > 8 || group == "Valebruma" && c.name == "Lanterna") reach = Mathf.Min(reach, 8);
                taken.Add((at, reach + 1));
                if (reach > 2.8f && at.magnitude > 18) pads.Add((at, reach));
            }
        var points = GameObject.Find("UI_QuestPoints");
        if (points) foreach (Transform c in points.transform) taken.Add((V(c.position.x, c.position.z), 3));

        var models = new[] { ("House_1", 4.6f), ("House_2", 5.4f), ("House_1", 4.6f), ("House_2", 5.4f), ("House_1", 4.6f), ("Inn", 7f), ("House_2", 5.4f), ("House_3", 4f) };
        int turn = 0;
        void Try(Vector2 street, Vector2 side, float halfRoad)
        {
            var (model, r) = models[turn % models.Length];
            var at = street + side * (halfRoad + r + 1.2f);
            if (at.magnitude > WallRadius - r - 2.5f || taken.Any(t => Vector2.Distance(t.at, at) < t.r + r - 0.6f)) return;
            if (RoadDistance(at.x, at.y) < 3.4f + r || RingDistance(at.x, at.y) < 2.8f + r) return;
            turn++;
            taken.Add((at, r));
            pads.Add((at, r));
            newHouses.Add((model, at, r, Mathf.Atan2(side.x, side.y) * Mathf.Rad2Deg)); // -Z olha para a rua
        }
        foreach (var path in Paths)
            for (int i = 0; i < path.Length - 1; i++)
            {
                Vector2 a = V(path[i].x, path[i].z), b = V(path[i + 1].x, path[i + 1].z), dir = (b - a).normalized, side = V(-dir.y, dir.x);
                for (float s = 0; s < Vector2.Distance(a, b); s += 2)
                    foreach (int k in new[] { 1, -1 })
                        if ((a + dir * s).magnitude is > 18 and < 98) Try(a + dir * s, side * k, 3.4f);
            }
        foreach (int k in new[] { 1, -1 })
            for (float deg = 0; deg < 360; deg += 2)
            {
                var o = V(Mathf.Sin(deg * Mathf.Deg2Rad), Mathf.Cos(deg * Mathf.Deg2Rad));
                Try(o * RingStreet, o * k, 2.8f);
            }
    }

    [MenuItem("Eldren/Refazer cidade e Floresta Sombria")]
    static void CityOpenScene()
    {
        var scene = SceneManager.GetActiveScene();
        var root = GameObject.Find("Eldren");
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath || !root)
        { Debug.LogError("[Eldren] Abra a cena Eldren_Overworld fora do Play."); return; }
        if (!Backup(scene)) { Debug.LogError("[Eldren] Falha na cópia de segurança; nada mudou."); return; }
        noise = MakeNoise();
        Mats.Clear();
        rng = new System.Random(7);
        newHouses = null;
        try
        {
            foreach (var name in new[] { "Cidade", "Floresta Sombria", "Mata dos Sussurros" })
                if (root.transform.Find(name) is { } old) Object.DestroyImmediate(old.gameObject);
            Layout();
            MoveMarket(root.transform);
            Reshape(scene);
            ClearNature(root.transform);
            BuildCity(root.transform);
            BuildBiomes(root.transform);
            BuildDarkForest(root.transform);
            BuildWhisperWoods(root.transform);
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

    static void MoveMarket(Transform root)
    {
        var anchor = root.Find("Anchors/Anchor shadow_market");
        var shift = Market - anchor.position;
        shift.y = 0;
        if (shift.magnitude < 1) return;
        anchor.position += shift;
        foreach (Transform c in GameObject.Find("UI_QuestPoints").transform)
            if (c.name is "Conversa abafada" or "Caixote marcado" or "Bilhete rasgado") c.position += shift;
        root.Find("Locais (blockout)/Mercado das Sombras").position += shift;
    }

    /// Refaz as alturas e leva junto tudo que está apoiado no chão.
    static void Reshape(Scene scene)
    {
        var things = new List<Transform>();
        void Collect(Transform t)
        {
            if (t.name is "Terreno" or "Limites" or "Sol") return;
            if (t.localPosition == Vector3.zero && t.childCount > 0 && t.GetComponents<Component>().Length == 1)
                foreach (Transform c in t) Collect(c);
            else things.Add(t);
        }
        foreach (var go in scene.GetRootGameObjects())
            if (go.name is "Eldren" or "UI_QuestPoints") Collect(go.transform);
        // o mercado acabou de mudar de lugar: a altura antiga dele não vale no lugar novo
        var before = things.Select(t => TerrainY(t.position.x, t.position.z)).ToArray();

        var d = Terrain.activeTerrain.terrainData;
        int n = d.heightmapResolution;
        var heights = new float[n, n];
        for (int j = 0; j < n; j++)
        {
            if (j % 32 == 0) EditorUtility.DisplayProgressBar("Eldren", "Relevo", j / (float)n);
            for (int i = 0; i < n; i++) heights[j, i] = HeightAt(i / (n - 1f) * Size - Size / 2, j / (n - 1f) * Size - Size / 2) / Height;
        }
        d.SetHeights(0, 0, heights);

        for (int i = 0; i < things.Count; i++)
        {
            var p = things[i].position;
            float now = TerrainY(p.x, p.z);
            bool market = Vector2.Distance(V(p.x, p.z), V(Market.x, Market.z)) < 25;
            things[i].position = P(p.x, market ? now : p.y + now - before[i], p.z);
        }
        Physics.SyncTransforms();
    }

    static void ClearNature(Transform root)
    {
        foreach (var group in new[] { "Natureza", "Expansão/Arbustos", "Expansão/Pedras", "Expansão/Bosques" })
            foreach (var c in root.Find(group).Cast<Transform>().ToArray())
            {
                float x = c.position.x, z = c.position.z, r = V(x, z).magnitude;
                bool tree = TreeNames.Any(c.name.StartsWith), rock = c.name.StartsWith("Rock_");
                float margin = tree ? 4 : rock ? 3 : 1.5f;
                bool city = r < 112 && (RoadDistance(x, z) < 3.4f + margin || RingDistance(x, z) < 2.8f + margin || Mathf.Abs(r - WallRadius) < margin + 1.5f
                    || newHouses.Any(h => Vector2.Distance(h.at, V(x, z)) < h.r + margin));
                if (city || TrailDistance(x, z) < (tree || rock ? 18 : 3) || Vector2.Distance(V(x, z), V(Market.x, Market.z)) < 32) Object.DestroyImmediate(c.gameObject);
            }
        foreach (var c in root.Find("Valebruma").Cast<Transform>().Where(c => c.name.StartsWith("Prop_WoodenFence")).ToArray()) Object.DestroyImmediate(c.gameObject);
        Physics.SyncTransforms();
    }

    static void BuildCity(Transform root)
    {
        var city = Group("Cidade", root, Vector3.zero);
        var homes = Group("Casas", city, Vector3.zero);
        string[] roofs = { "#C4553A", "#B8683C", "#4F6E93", "#A84B45", "#D07A45" };
        for (int i = 0; i < newHouses.Count; i++)
        {
            var (model, at, _, yaw) = newHouses[i];
            var t = Town(homes, model, at.x, at.y, yaw);
            var roof = Mat("Telhado_" + i % roofs.Length, roofs[i % roofs.Length]);
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>())
                r.sharedMaterials = r.sharedMaterials.Select(m => m.name.StartsWith("Town_RoofTiles") ? roof : m).ToArray();
        }
        BuildWall(city);
        Debug.Log($"[Eldren] Cidade: {newHouses.Count} casas novas");
    }

    static void BuildWall(Transform city)
    {
        var v = new List<Vector3>();
        var uv = new List<Vector2>();
        var tris = new[] { new List<int>(), new List<int>(), new List<int>() }; // pedra, telhado, madeira
        void Quad(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 e, float w, float h)
        {
            int k = v.Count;
            v.AddRange(new[] { a, b, c, e });
            uv.AddRange(new[] { V(0, 0), V(w, 0), V(w, h), V(0, h) }.Select(q => q / 3));
            tris[sub].AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
        }
        void Block(int sub, Vector3 bottom, float yaw, Vector3 s)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            Vector3 C(float x, float y, float z) => bottom + q * P(x * s.x / 2, y * s.y, z * s.z / 2);
            Quad(sub, C(1, 0, 1), C(-1, 0, 1), C(-1, 1, 1), C(1, 1, 1), s.x, s.y);
            Quad(sub, C(-1, 0, -1), C(1, 0, -1), C(1, 1, -1), C(-1, 1, -1), s.x, s.y);
            Quad(sub, C(1, 0, -1), C(1, 0, 1), C(1, 1, 1), C(1, 1, -1), s.z, s.y);
            Quad(sub, C(-1, 0, 1), C(-1, 0, -1), C(-1, 1, -1), C(-1, 1, 1), s.z, s.y);
            Quad(sub, C(-1, 1, -1), C(1, 1, -1), C(1, 1, 1), C(-1, 1, 1), s.x, s.z);
        }
        Vector3 On(float deg, float r)
        {
            float x = Mathf.Sin(deg * Mathf.Deg2Rad) * r, z = Mathf.Cos(deg * Mathf.Deg2Rad) * r;
            return P(x, TerrainY(x, z), z);
        }
        void Tower(float deg)
        {
            var c = On(deg, WallRadius) + Vector3.down * 2;
            const int Sides = 14;
            const float R = 2.7f, H = 10.5f;
            for (int i = 0; i < Sides; i++)
            {
                Vector3 D(int k) => Quaternion.Euler(0, k * 360f / Sides, 0) * Vector3.forward;
                Vector3 a = D(i), b = D(i + 1);
                float w = 2 * Mathf.PI * R / Sides;
                Quad(0, c + b * R, c + a * R, c + a * R + Vector3.up * H, c + b * R + Vector3.up * H, w, H);
                var eave = c + Vector3.up * H;
                Quad(1, eave + b * (R + 0.8f), eave + a * (R + 0.8f), eave + Vector3.up * 5, eave + Vector3.up * 5, w, 5);
                Quad(1, eave + a * (R + 0.8f), eave + b * (R + 0.8f), eave, eave, w, 1);
            }
        }

        const float Step = 2.4f;
        bool Open(float deg) { var p = On(deg, WallRadius); return RoadDistance(p.x, p.z) < 5.5f || Mathf.Abs(deg - 180) < 3.2f; }
        for (float deg = 0; deg < 359.9f; deg += Step)
        {
            if (Open(deg)) continue;
            var p = On(deg, WallRadius);
            Block(0, p + Vector3.down * 2.5f, deg, P(4.6f, 7.2f, 1.3f));
            for (int k = -1; k <= 1; k += 2) Block(0, p + Quaternion.Euler(0, deg, 0) * P(k * 1.1f, 4.7f, 0.4f), deg, P(1.1f, 0.9f, 0.5f));
            if (Mathf.Abs(Mathf.DeltaAngle(deg % 45, 0)) < 0.1f || Open(deg - Step) || Open(deg + Step)) Tower(deg);
        }
        // passagens: viga de pedra por cima; ao sul, de onde o jogador vem, o portão está fechado
        for (float deg = 0; deg < 359.9f; deg += Step)
        {
            if (!Open(deg) || Open(deg - Step)) continue;
            float end = deg;
            while (Open(end + Step)) end += Step;
            float mid = (deg + end) / 2;
            var p = On(mid, WallRadius);
            float wide = (end - deg + 2 * Step) * Mathf.Deg2Rad * WallRadius;
            Block(0, p + Vector3.up * 5.4f, mid, P(wide, 1.8f, 1.5f));
            for (float x = -wide / 2 + 1; x < wide / 2; x += 2) Block(0, p + Quaternion.Euler(0, mid, 0) * P(x, 7.2f, 0.4f), mid, P(1.1f, 0.9f, 0.5f));
            if (Mathf.Abs(mid - 180) < 4) Block(2, p + Vector3.down, mid, P(wide, 6.6f, 0.5f));
        }

        var mesh = new UnityEngine.Mesh { name = "Muralha", indexFormat = IndexFormat.UInt32, subMeshCount = 3 };
        mesh.SetVertices(v);
        mesh.SetUVs(0, uv);
        for (int i = 0; i < 3; i++) mesh.SetTriangles(tris[i], i);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        string path = $"{Gen}/Muralha.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        var go = new GameObject("Muralha", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider)) { isStatic = true };
        go.transform.SetParent(city, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshCollider>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterials = new[] { ArtMat("MI_UnevenBrick"), Mat("Telhado_0", "#C4553A"), Mat("Porta", "#4A2F1D") };
    }

    // ---------- florestas ----------

    /// Caminha por uma linha quebrada: ponto, direção e avanço de 0 a 1.
    static IEnumerable<(Vector2 at, Vector2 dir, float t)> Walk(Vector3[] line, float step)
    {
        float total = Enumerable.Range(0, line.Length - 1).Sum(i => Vector2.Distance(V(line[i].x, line[i].z), V(line[i + 1].x, line[i + 1].z))), done = 0;
        for (int i = 0; i < line.Length - 1; i++)
        {
            Vector2 a = V(line[i].x, line[i].z), b = V(line[i + 1].x, line[i + 1].z);
            float len = Vector2.Distance(a, b);
            for (float s = 0; s < len; s += step) yield return (Vector2.Lerp(a, b, s / len), (b - a) / len, (done + s) / total);
            done += len;
        }
    }

    static Transform Leaning(string model, Biome b, System.Random dice, Transform parent, Vector2 at, Vector2 toward, float lean, float scale, bool shadow)
    {
        var axis = Vector3.Cross(Vector3.up, P(toward.x, 0, toward.y));
        var rot = Quaternion.AngleAxis(lean, axis) * Quaternion.Euler(0, (float)dice.NextDouble() * 360, 0);
        PlantTree(model, b, dice, parent, P(at.x, TerrainY(at.x, at.y) - 0.15f, at.y), rot, scale, model.StartsWith("Twisted") ? 0.6f : 0.35f);
        var tree = parent.GetChild(parent.childCount - 1);
        if (model.StartsWith("Twisted"))
        {
            // tronco torto e inclinado: com um cilindro reto a câmera entrava na madeira
            Object.DestroyImmediate(tree.GetComponent<CapsuleCollider>());
            foreach (var f in tree.GetComponentsInChildren<MeshFilter>()) if (Bark(model, f) is { } bark) f.gameObject.AddComponent<MeshCollider>().sharedMesh = bark;
        }
        if (!shadow) foreach (var r in tree.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        return tree;
    }

    /// Só a madeira do modelo, sem as folhas.
    static UnityEngine.Mesh Bark(string model, MeshFilter f)
    {
        string path = $"{Gen}/Tronco_{model}_{f.name}.asset";
        var bark = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(path);
        if (bark) return bark;
        var mats = BioAsset(model).GetComponentsInChildren<MeshRenderer>().First(r => r.name == f.name || r.GetComponent<MeshFilter>().sharedMesh == f.sharedMesh).sharedMaterials;
        var tris = Enumerable.Range(0, mats.Length).Where(i => mats[i].name.StartsWith("Bark_")).SelectMany(i => f.sharedMesh.GetTriangles(i)).ToArray();
        if (tris.Length == 0) return null;
        bark = new UnityEngine.Mesh { indexFormat = f.sharedMesh.indexFormat, vertices = f.sharedMesh.vertices, triangles = tris };
        bark.Optimize();
        AssetDatabase.CreateAsset(bark, path);
        return bark;
    }

    static void Undergrowth(string model, Biome b, Transform parent, Vector2 at, float yaw, float scale, Material glow = null)
    {
        var go = BioModel(model, b, 2, parent, P(at.x, TerrainY(at.x, at.y), at.y), Quaternion.Euler(0, yaw, 0), scale);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            if (glow) r.sharedMaterials = r.sharedMaterials.Select(_ => glow).ToArray();
        }
        var lod = go.AddComponent<LODGroup>();
        lod.SetLODs(new[] { new LOD(glow ? 0.006f : 0.015f, go.GetComponentsInChildren<Renderer>()) });
        lod.RecalculateBounds();
    }

    /// Vaga-lumes: pontinhos que flutuam devagar numa caixa em volta do lugar.
    static void Fireflies(Transform parent, Vector2 at, Color color, float rate)
    {
        var go = new GameObject("Vaga-lumes", typeof(ParticleSystem));
        go.transform.SetParent(parent, false);
        go.transform.position = P(at.x, TerrainY(at.x, at.y) + 1.8f, at.y);
        var ps = go.GetComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4, 8);
        main.startSpeed = 0;
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
        main.startColor = color;
        main.maxParticles = 60;
        main.prewarm = true;
        var emission = ps.emission;
        emission.rateOverTime = rate;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = P(16, 3, 16);
        var drift = ps.noise;
        drift.enabled = true;
        drift.strength = 0.35f;
        drift.frequency = 0.3f;
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(0.4f, 0.5f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
        fade.color = g;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat");
    }

    static void GlowLight(Transform parent, Vector2 at, Color color, float range, float power)
    {
        var l = Group("Brilho", parent, P(at.x, TerrainY(at.x, at.y) + 1, at.y)).gameObject.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.range = range;
        l.intensity = power;
    }

    static void BuildDarkForest(Transform root)
    {
        var g = Group("Floresta Sombria", root, Vector3.zero);
        var wood = Biomes.First(b => b.name == "Mercado");
        var dice = new System.Random(41);
        float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        string Twisted() => "TwistedTree_" + (1 + dice.Next(5));
        var center = V(Market.x, Market.z);
        var stood = new List<Vector2>();
        bool Fits(Vector2 at, float margin, float gap)
        {
            if (RoadDistance(at.x, at.y) < 6 || TrailDistance(at.x, at.y) < margin || Vector2.Distance(at, center) < 16 || at.magnitude < WallRadius + 8 || stood.Any(s => Vector2.Distance(s, at) < gap)) return false;
            stood.Add(at);
            return true;
        }

        // quanto mais fundo, mais perto da trilha, maiores e mais curvadas, até as copas se encontrarem por cima
        foreach (var (at, dir, t) in Walk(Trail, 2))
            foreach (int k in new[] { 1, -1 })
            {
                var side = V(-dir.y, dir.x) * k;
                float gap = Mathf.Lerp(7.5f, 4.6f, t);
                var p = at + side * (Mathf.Lerp(8, 4.6f, t) + R(0, 1.2f));
                if (Fits(p, 4.2f, gap)) Leaning(Twisted(), wood, dice, g, p, -side, Mathf.Lerp(2, 12, t), Mathf.Lerp(0.5f, 0.95f, t) * R(0.9f, 1.15f), true);
                p = at + side * (Mathf.Lerp(15, 11, t) + R(0, 3));
                if (Fits(p, 9, 5)) Leaning(dice.NextDouble() < 0.25 ? "DeadTree_" + (1 + dice.Next(5)) : "Pine_" + (1 + dice.Next(5)), wood, dice, g, p, -side, R(0, 5), R(1.2f, 1.8f), t < 0.3f);
                p = at + side * R(20, 27);
                if (Fits(p, 17, 6)) Leaning("Pine_" + (1 + dice.Next(5)), wood, dice, g, p, -side, 0, R(1.5f, 2.2f), false);
            }
        // em volta do mercado as árvores fecham uma cúpula, com uma fresta no meio
        for (int ring = 0; ring < 2; ring++)
            for (float deg = 0; deg < 360; deg += ring == 0 ? 20 : 15)
            {
                var o = V(Mathf.Sin(deg * Mathf.Deg2Rad), Mathf.Cos(deg * Mathf.Deg2Rad));
                var p = center + o * (ring == 0 ? 19.5f : 26 + R(0, 3));
                if (TrailDistance(p.x, p.y) < 4.2f || stood.Any(s => Vector2.Distance(s, p) < 3)) continue;
                stood.Add(p);
                if (ring == 0) Leaning(Twisted(), wood, dice, g, p, -o, 12, R(1.1f, 1.25f), true);
                else Leaning("Pine_" + (1 + dice.Next(5)), wood, dice, g, p, -o, 0, R(1.8f, 2.4f), false);
            }

        var teal = Mat("Cogumelo_brilho", "#4FD8C8", true);
        var violet = Mat("Cogumelo_violeta", "#A06BFF", true);
        int step = 0;
        foreach (var (at, dir, t) in Walk(Trail, 1.7f))
        {
            foreach (int k in new[] { 1, -1 })
            {
                var p = at + V(-dir.y, dir.x) * (k * R(2.7f, 8));
                if (TrailDistance(p.x, p.y) < 2.5f || Vector2.Distance(p, center) < 13 || stood.Any(s => Vector2.Distance(s, p) < 1.2f)) continue;
                double roll = dice.NextDouble();
                if (roll < 0.45) Undergrowth("Fern_1", wood, g, p, R(0, 360), R(0.13f, 0.24f));
                else if (roll < 0.62) Undergrowth("Bush_Common", wood, g, p, R(0, 360), R(0.7f, 1.2f));
                else if (t > 0.2f) Undergrowth("Mushroom_Common", wood, g, p, R(0, 360), R(0.8f, 1.9f), dice.NextDouble() < 0.7 ? teal : violet);
            }
            if (++step % 16 != 0) continue;
            var edge = at + V(-dir.y, dir.x) * (step % 32 == 0 ? 3.5f : -3.5f);
            if (t > 0.25f) GlowLight(g, edge, new Color(0.35f, 0.9f, 0.85f), 9, 2.2f);
            Fireflies(g, at, t < 0.6f ? new Color(0.75f, 1, 0.55f) : new Color(0.55f, 0.8f, 1), Mathf.Lerp(3, 8, t));
        }
        BuildMarket(root, g, center);

        Sign(g, Ground(-125, -101) + Vector3.up * 3, "Floresta Sombria");
        // as regiões do céu se sobrepõem: cada trecho é mais escuro que o anterior
        var anchors = root.Find("Anchors");
        var old = anchors.Find("Anchor dark_forest");
        if (old) Object.DestroyImmediate(old.gameObject);
        Anchor(anchors, "dark_forest", "Floresta Sombria", -140, -150, 62);
        Sky(anchors.Find("Anchor dark_forest").gameObject, SkyOf("FlorestaSombria_Orla", "#2E4A55", "#5C7676", "#5F7873", 0.7f, "#B9CCC6", "#4E686C", 150), 62, 1);
        Sky(Group("Céu da mata funda", g, Ground(-178, -205)).gameObject, SkyOf("FlorestaSombria_Funda", "#14222E", "#2B404B", "#2A3D47", 0.5f, "#9DB8D8", "#4C6880", 62), 58, 2);
        Sky(anchors.Find("Anchor shadow_market").gameObject, SkyOf("MercadoDasSombras", "#1A1434", "#3B2B5A", "#2E2345", 0.4f, "#B09CE6", "#5E5090", 66), 27, 3);
    }

    static void BuildMarket(Transform root, Transform forest, Vector2 center)
    {
        var places = root.Find("Locais (blockout)");
        var old = places.Find("Mercado das Sombras");
        if (old) Object.DestroyImmediate(old.gameObject);
        var market = Group("Mercado das Sombras", places, Vector3.zero);
        void Put(string model, float x, float z, float yaw) => Town(market, model, center.x + x, center.y + z, yaw);
        foreach (var (model, deg) in new[] { ("MarketStand_1", 150f), ("MarketStand_2", 195f), ("MarketStand_1", 240f), ("MarketStand_2", 285f), ("MarketStand_1", 330f) })
        {
            float x = Mathf.Sin(deg * Mathf.Deg2Rad) * 11.5f, z = Mathf.Cos(deg * Mathf.Deg2Rad) * 11.5f;
            Put(model, x, z, FacePlaza(x, z));
        }
        Put("Cauldron", -2, -1, 0);
        foreach (var (model, x, z, yaw) in new[] { ("Barrel", 9f, -7f, 0f), ("Barrel", 9.8f, -6f, 40f), ("Crate", -8f, -9f, 20f), ("Package_1", 2.5f, -12f, 60f), ("Bags", -12f, 1f, 0f), ("Cart", 13f, 1f, 100f), ("Package_2", -9f, 8f, 15f) })
            Put(model, x, z, yaw);
        foreach (var (x, z) in new[] { (-6f, -6f), (6f, -4f), (-6f, 5f) })
        {
            Lantern(market, center.x + x, center.y + z);
            GlowLight(market, center + V(x, z) * 1.3f, new Color(1, 0.62f, 0.3f), 13, 5);
        }
        GlowLight(market, center + V(-2, -1), new Color(0.65f, 0.4f, 1), 8, 3);
        Fireflies(forest, center, new Color(0.75f, 0.55f, 1), 7);
        Sign(market, P(center.x, Market.y + 4.2f, center.y - 8), "Mercado das Sombras");
    }

    static SkyPreset SkyOf(string name, string zenith, string mid, string fog, float sun, string sunColor, string ambient, float fogEnd)
    {
        string path = $"Assets/Settings/SkyPresets/{name}.asset";
        var p = AssetDatabase.LoadAssetAtPath<SkyPreset>(path);
        if (!p) AssetDatabase.CreateAsset(p = ScriptableObject.CreateInstance<SkyPreset>(), path);
        p.zenithColor = Hex(zenith);
        p.midColor = p.horizonGlowColor = Hex(mid);
        p.horizonColor = p.fogColor = p.cloudLitColor = Hex(fog);
        p.groundColor = Hex(fog) * 0.7f;
        p.cloudShadowColor = Hex(zenith);
        p.cloudCoverage = 0.75f;
        p.sunIntensity = p.sunHaloIntensity = 0.2f * sun;
        p.starsIntensity = 0;
        p.directionalLightColor = Hex(sunColor);
        p.directionalLightIntensity = sun;
        p.fogEnd = fogEnd;
        p.overrideAmbientLight = true;
        p.ambientSkyColor = Hex(ambient);
        p.ambientEquatorColor = Hex(ambient) * 0.9f;
        p.ambientGroundColor = Hex(ambient) * 0.45f;
        p.toonShadowTint = Hex(ambient);
        EditorUtility.SetDirty(p);
        return p;
    }

    static void Sky(GameObject go, SkyPreset preset, float radius, int priority)
    {
        var sphere = Need<SphereCollider>(go);
        sphere.isTrigger = true;
        sphere.radius = radius;
        var so = new SerializedObject(Need<SkyRegionTrigger>(go));
        so.FindProperty("preset").objectReferenceValue = preset;
        so.FindProperty("priority").intValue = priority;
        so.FindProperty("transitionDuration").floatValue = 4;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// Mata de verdade dos dois lados da estrada do norte: pinheiros altos perto, samambaias e cogumelos no pé.
    static void BuildWhisperWoods(Transform root)
    {
        var g = Group("Mata dos Sussurros", root, Vector3.zero);
        var wood = Biomes.First(b => b.name == "Floresta");
        var dice = new System.Random(43);
        float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        var keep = root.Find("Etapa C").GetComponentsInChildren<Transform>().Select(x => V(x.position.x, x.position.z)).Where(p => p.magnitude > 90).ToArray();
        var stood = new List<Vector2>();
        bool Fits(Vector2 at, float margin, float gap, float clear) =>
            at.magnitude > WallRadius + 8 && FreeSpot(at.x, at.y, margin) && !Covered(at.x, at.y, 1.2f)
            && !stood.Any(s => Vector2.Distance(s, at) < gap) && !keep.Any(s => Vector2.Distance(s, at) < clear);
        var glow = Mat("Cogumelo_brilho", "#4FD8C8", true);
        int step = 0;
        foreach (var line in new[] { Paths[0].Skip(2).Take(4).ToArray(), Paths[1].Take(3).ToArray() })
            foreach (var (at, dir, _) in Walk(line, 3))
            {
                foreach (int k in new[] { 1, -1 })
                {
                    var side = V(-dir.y, dir.x) * k;
                    foreach (var (near, far) in new[] { (7f, 11f), (14f, 24f) })
                    {
                        var p = at + side * R(near, far);
                        if (!Fits(p, 6, 6.5f, 6)) continue;
                        stood.Add(p);
                        Leaning(dice.NextDouble() < 0.75 ? "Pine_" + (1 + dice.Next(5)) : "CommonTree_" + (3 + dice.Next(2)), wood, dice, g, p, -side, R(0, 4), R(1.4f, 2.3f), true);
                    }
                    var low = at + side * R(3.6f, 9);
                    if (!Fits(low, 3.4f, 1.3f, 2)) continue;
                    double roll = dice.NextDouble();
                    if (roll < 0.55) Undergrowth("Fern_1", wood, g, low, R(0, 360), R(0.16f, 0.27f));
                    else if (roll < 0.8) Undergrowth("Bush_Common", wood, g, low, R(0, 360), R(0.8f, 1.3f));
                    else Undergrowth("Mushroom_Common", wood, g, low, R(0, 360), R(0.9f, 1.8f), roll < 0.9 ? glow : null);
                }
                if (++step % 10 == 0) Fireflies(g, at, new Color(0.9f, 1, 0.6f), 4);
            }
        Physics.SyncTransforms();
    }
}
