using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Prédios extras, vegetação densa e personagem. Tudo que cria na cena fica no grupo "Expansão",
/// então pode ser refeito sem tocar no resto.
public static partial class BlockoutBuilder
{
    const string Characters = Art + "/Characters";
    const string Prefabs = "Assets/_Game/Prefabs/Environment";
    const float TownScale = 3.2f; // o pacote é em miniatura: a porta tem 0,7 e fica com 2,3 m

    [MenuItem("Eldren/Refazer expansão (prédios, natureza, personagem)")]
    static void ExpandOpenScene()
    {
        var scene = SceneManager.GetActiveScene();
        var root = GameObject.Find("Eldren");
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath || !root)
        { Debug.LogError("[Eldren] Abra a cena Eldren_Overworld fora do Play."); return; }
        if (!Backup(scene)) { Debug.LogError("[Eldren] Falha na cópia de segurança; nada mudou."); return; }
        noise = MakeNoise();
        Mats.Clear();
        Expand(root.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Verify();
    }

    static void Expand(Transform root)
    {
        rng = new System.Random(7);
        var old = root.Find("Expansão");
        if (old) Object.DestroyImmediate(old.gameObject);
        var t = Group("Expansão", root, Vector3.zero);
        BuildTown(root, t);
        Physics.SyncTransforms();
        BuildRocksAndPlants(t);
        BuildBiomes(root);
        BuildGuardian(root);
        BuildGrass();
        BuildHero(root.Find("Jogador"));
        RepairMaterials(root);
        BuildStageC(root);
    }

    /// Religa materiais dos modelos cujo .mat foi apagado e recriado.
    static void RepairMaterials(Transform root)
    {
        foreach (var rend in root.GetComponentsInChildren<MeshRenderer>())
        {
            if (rend.sharedMaterials.All(m => m)) continue;
            var src = PrefabUtility.GetCorrespondingObjectFromSource(rend);
            if (!src || !AssetDatabase.GetAssetPath(src).StartsWith(Art + "/")) continue;
            string file = AssetDatabase.GetAssetPath(src);
            rend.sharedMaterials = src.sharedMaterials.Select(m => m.name.Split(' ')[0])
                .Select(n => file.Contains("/Town/") ? TownMat(Path.GetFileNameWithoutExtension(file), n) : ArtMat(n)).ToArray();
        }
    }

    static readonly Dictionary<string, Dictionary<string, Color>> Mtl = new Dictionary<string, Dictionary<string, Color>>();

    static Material TownMat(string model, string name)
    {
        if (!Mtl.TryGetValue(model, out var colors))
        {
            Mtl[model] = colors = new Dictionary<string, Color>();
            string current = null;
            foreach (var line in File.ReadLines($"{Art}/Town/Models/{model}.mtl"))
            {
                var p = line.Split(' ');
                if (p[0] == "newmtl") current = p[1];
                else if (p[0] == "Kd")
                {
                    float F(int i) => float.Parse(p[i], CultureInfo.InvariantCulture);
                    colors[current] = new Color(F(1), F(2), F(3)).gamma; // o Blender grava em espaço linear
                }
            }
        }
        if (!colors.TryGetValue(name, out var c)) c = Color.gray;
        c = new Color(Mathf.Min(1, c.r * 1.35f), Mathf.Min(1, c.g * 1.35f), Mathf.Min(1, c.b * 1.35f)); // clareia para o sol da cena
        return Mat($"Town_{name}_{ColorUtility.ToHtmlStringRGB(c)}", "#" + ColorUtility.ToHtmlStringRGB(c));
    }

    static Transform Town(Transform parent, string model, float x, float z, float yaw, string sign = null, float scale = TownScale)
    {
        var t = Group(sign ?? model, parent, Ground(x, z), yaw); // frente local -Z, como nas outras casas
        var go = Model("Town", model, t, Vector3.zero, 180, true);
        go.transform.localScale = Vector3.one * scale;
        if (sign != null)
        {
            var b = go.GetComponentInChildren<Renderer>().bounds;
            float reach = Mathf.Max(b.extents.x, b.extents.z);
            if (NearestPath(x, z) < reach + 2) Debug.LogWarning($"[Eldren] {sign} está perto demais de um caminho");
            Sign(t, P(0, 2.9f, -reach - 0.4f), sign + "\n(em breve)");
        }
        return t;
    }

    static float FacePlaza(float x, float z) => Mathf.Atan2(x, z) * Mathf.Rad2Deg; // -Z aponta para o poço

    static void BuildTown(Transform root, Transform t)
    {
        var village = root.Find("Valebruma");
        foreach (var replaced in new[] { "Estábulo", "Poço" })
        {
            var o = village.Find(replaced);
            if (o) Object.DestroyImmediate(o.gameObject);
        }
        var g = Group("Prédios", t, Vector3.zero);
        void Building(string model, string sign, float x, float z) => Town(g, model, x, z, FacePlaza(x, z), sign);
        Building("Mill", "Moinho", 60, -62);
        Building("Sawmill", "Serraria", 62, 54);
        Building("Inn", "Estalagem", -80, -18);
        Building("Bell_Tower", "Torre do sino", 17, -29);
        Building("Stable", "Estábulo", -72, -50);
        Building("House_1", "Casa do ferreiro", -28, -72);
        Building("House_2", "Casa do caçador", 28, -78);
        Building("House_3", "Armazém", 70, -28);
        Building("House_4", "Celeiro", -46, 76);
        Building("House_1", "Casa do pescador", -10, 80);

        Town(g, "Well", 0, 0, 0);
        foreach (var (m, x, z) in new[] { ("MarketStand_1", -10f, 23f), ("MarketStand_2", -21f, 26f), ("MarketStand_1", -48f, 13f), ("Gazebo", 28f, 16f) })
            Town(g, m, x, z, FacePlaza(x, z));
        foreach (var (m, x, z, yaw) in new[]
        {
            ("Bench_1", -8f, -13f, 30f), ("Bench_2", 13f, 5f, -70f), ("Bench_1", -13f, 3f, 90f), ("Barrel", -27f, -29f, 0f), ("Barrel", -27.2f, -30f, 40f),
            ("Bags", -13f, 25f, 20f), ("Package_1", -7f, 25f, 0f), ("Package_2", -23f, 29f, 45f), ("Crate", -45f, 16f, 10f), ("Barrel", -51f, 16f, 0f),
            ("Hay", -60f, -40f, 15f), ("Hay", -61f, -38f, 70f), ("Hay", -44f, 68f, 0f), ("Cart", 50f, -52f, 60f), ("Bonfire_Lit", 76f, 10f, 0f),
            ("Bench_2", 79f, 10f, 90f), ("Cauldron", 35f, -29f, 0f), ("Barrel", 35f, -14f, 0f), ("Sawmill_saw", 50f, 58f, 30f), ("Cart", -60f, -8f, 200f),
        })
            Town(g, m, x, z, yaw);
    }

    static bool FreeSpot(float x, float z, float pathMargin)
    {
        if (Mathf.Abs(x) > 425 || Mathf.Abs(z) > 425 || Mathf.Abs(x - RiverX(z)) < 26 || NearestPath(x, z) < pathMargin) return false;
        // no centro das áreas de chegada fica livre para circular
        if (Flats.Skip(1).Any(f => Vector2.Distance(new Vector2(x, z), new Vector2(f.c.x, f.c.z)) < f.r * 0.7f) || Vector2.Distance(new Vector2(x, z), V(Market.x, Market.z)) < 16) return false;
        float r = new Vector2(x, z).magnitude;
        return r > 110 || (r > 20 && !Covered(x, z, 2.5f));
    }

    /// Há construção sobre este ponto? (o piso das casas não tem colisor, o telhado sim)
    static bool Covered(float x, float z, float radius) =>
        Physics.SphereCastAll(new Vector3(x, 90, z), radius, Vector3.down, 100f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Any(h => !(h.collider is TerrainCollider));

    static float TerrainY(float x, float z)
    {
        var ter = Terrain.activeTerrain;
        return ter.SampleHeight(new Vector3(x, 0, z)) + ter.transform.position.y;
    }

    static void BuildRocksAndPlants(Transform t)
    {
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        Vector2 Pick(int i)
        {
            if (i % 3 == 0) return new Vector2(R(-400, 400), R(-400, 400));
            // perto dos caminhos é onde o jogador realmente vê
            var path = Paths[rng.Next(3)];
            int s = rng.Next(path.Length - 1);
            var p = Vector3.Lerp(path[s], path[s + 1], R(0, 1));
            return new Vector2(p.x + R(-45, 45), p.z + R(-45, 45));
        }

        var rocks = Group("Pedras", t, Vector3.zero);
        for (int made = 0, i = 0; made < 170 && i < 5000; i++)
        {
            var c = Pick(i);
            bool village = c.magnitude < 110;
            if (!FreeSpot(c.x, c.y, 8)) continue;
            made++;
            float big = village ? R(0.8f, 1.5f) : R(1.5f, 5f);
            int count = 3 + rng.Next(4);
            for (int k = 0; k < count; k++)
            {
                float s = k == 0 ? big : big * R(0.2f, 0.55f);
                float a = R(0, Mathf.PI * 2), d = k == 0 ? 0 : big * R(0.7f, 1.4f);
                float x = c.x + Mathf.Cos(a) * d, z = c.y + Mathf.Sin(a) * d;
                if (NearestPath(x, z) < 4 + s) continue;
                var rock = Model("Nature", $"Rock_{1 + rng.Next(5)}", rocks, P(x, TerrainY(x, z) - 0.12f * s, z), R(0, 360));
                rock.transform.localScale = new Vector3(s, s * R(0.8f, 1.2f), s);
                foreach (var f in rock.GetComponentsInChildren<MeshFilter>()) f.gameObject.AddComponent<MeshCollider>().convex = true;
            }
        }

        var plants = Group("Arbustos", t, Vector3.zero);
        string[] kinds = { "Bush", "Bush_Small", "Bush_Flowers", "Bush", "Plant_1", "Plant_2" };
        for (int made = 0, i = 0; made < 700 && i < 10000; i++)
        {
            var c = Pick(i);
            if (!FreeSpot(c.x, c.y, 4)) continue;
            made++;
            var plant = Model("Nature", kinds[rng.Next(kinds.Length)], plants, P(c.x, TerrainY(c.x, c.y), c.y), R(0, 360));
            plant.transform.localScale = Vector3.one * R(1f, 2.4f);
        }
    }

    static void Humanoid(string fbx)
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
        if (imp.animationType == ModelImporterAnimationType.Human) return;
        imp.bakeAxisConversion = true;
        imp.animationType = ModelImporterAnimationType.Human;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        imp.SaveAndReimport();
        var clips = imp.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.name = c.name.Split('|').Last();
            c.loopTime = c.name.EndsWith("_Loop");
            c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
            c.keepOriginalOrientation = c.keepOriginalPositionY = c.keepOriginalPositionXZ = true;
        }
        imp.clipAnimations = clips;
        imp.SaveAndReimport();
    }

    static AnimatorController HeroController()
    {
        const string fbx = Characters + "/UAL2_Standard.fbx";
        Humanoid(fbx);
        var all = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().ToDictionary(c => c.name, c => c);

        string path = Characters + "/Hero.controller";
        AssetDatabase.DeleteAsset(path);
        var ctl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctl.AddParameter("Rate", AnimatorControllerParameterType.Float);
        ctl.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        var sm = ctl.layers[0].stateMachine;
        var idle = sm.AddState("Idle");
        idle.motion = FreeArms(all["Idle_FoldArms_Loop"], "Hero_Idle", 0);
        var walk = sm.AddState("Walk");
        walk.motion = FreeArms(all["Walk_Carry_Loop"], "Hero_Walk", 0.7f);
        walk.speedParameterActive = true;
        walk.speedParameter = "Rate";
        var air = sm.AddState("Air");
        air.motion = JumpClip();
        sm.defaultState = idle;
        void Go(AnimatorState a, AnimatorState b, AnimatorConditionMode mode, float v, string p)
        {
            var tr = a.AddTransition(b);
            tr.hasExitTime = false;
            tr.duration = 0.15f;
            tr.AddCondition(mode, v, p);
        }
        Go(idle, walk, AnimatorConditionMode.Greater, 0.3f, "Speed");
        Go(walk, idle, AnimatorConditionMode.Less, 0.3f, "Speed");
        Go(idle, air, AnimatorConditionMode.IfNot, 0, "Grounded");
        Go(walk, air, AnimatorConditionMode.IfNot, 0, "Grounded");
        Go(air, idle, AnimatorConditionMode.If, 0, "Grounded");
        // golpe e esquiva são chamados por PlayerCombat e voltam sozinhos
        foreach (var (name, clip, speed, blend) in new[] { ("Attack", "Sword_Regular_A", 1f, 0.2f), ("Dodge", "Slide_Start", 1.8f, 0.1f) })
        {
            var s = sm.AddState(name);
            s.motion = all[clip];
            s.speed = speed;
            var back = s.AddTransition(idle);
            back.hasExitTime = true;
            back.exitTime = 0.9f;
            back.duration = blend;
        }
        return ctl;
    }

    /// O único pulo da biblioteca é de ninja, agachado de braços abertos. Este sobe com um joelho à frente e estica as pernas para pousar.
    [MenuItem("Eldren/Refazer animação do pulo")]
    static AnimationClip JumpClip()
    {
        string path = Characters + "/Hero_Jump.anim";
        var idle = AssetDatabase.LoadAssetAtPath<AnimationClip>(Characters + "/Hero_Idle.anim");
        var clip = new AnimationClip { name = "Hero_Jump", frameRate = 60 };
        void Set(string muscle, params float[] v) => // impulso, subida, alto, descida
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), muscle),
                v.Length == 1 ? AnimationCurve.Constant(0, 0.6f, v[0]) : new AnimationCurve(new Keyframe(0, v[0]), new Keyframe(0.12f, v[1]), new Keyframe(0.3f, v[2]), new Keyframe(0.6f, v[3])));
        foreach (var b in AnimationUtility.GetCurveBindings(idle)) Set(b.propertyName, AnimationUtility.GetEditorCurve(idle, b).Evaluate(0));
        foreach (var b in new[] { "Spine", "Chest", "UpperChest" }) { Set(b + " Front-Back", 0.10f, -0.05f, 0.10f, 0.05f); Set(b + " Twist Left-Right", 0); Set(b + " Left-Right", 0); }
        Set("RootQ.x", 0.05f); Set("RootQ.y", 0); Set("RootQ.z", 0); Set("RootQ.w", 0.9987f);
        foreach (var (side, lead) in new[] { ("Right", true), ("Left", false) })
        {
            if (lead) { Set(side + " Upper Leg Front-Back", 0.35f, 0.20f, -0.20f, 0.35f); Set(side + " Lower Leg Stretch", 0.55f, 0.35f, -0.15f, 0.70f); }
            else { Set(side + " Upper Leg Front-Back", 0.45f, 0.75f, 0.65f, 0.50f); Set(side + " Lower Leg Stretch", 0.60f, 0.95f, 0.35f, 0.75f); }
            Set(side + " Upper Leg In-Out", 0); Set(side + " Upper Leg Twist In-Out", 0); Set(side + " Lower Leg Twist In-Out", 0);
            Set(side + " Foot Up-Down", 0, -0.45f, -0.35f, 0.05f);
            Set(side + " Arm Down-Up", -0.50f, -0.40f, -0.20f, -0.25f);
            Set(side + " Arm Front-Back", lead ? new[] { 0f, -0.25f, -0.35f, -0.10f } : new[] { 0f, 0.30f, 0.40f, 0.15f });
            Set(side + " Forearm Stretch", 0.6f, 0.35f, 0.30f, 0.50f);
        }
        AssetDatabase.CreateAsset(clip, path);
        foreach (var name in new[] { "Hero", "Mage" }) // o do mago é uma cópia já pronta do controlador do herói
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>($"{Characters}/{name}.controller") is { } ctl)
            {
                foreach (var s in ctl.layers[0].stateMachine.states) if (s.state.name == "Air") s.state.motion = clip;
                EditorUtility.SetDirty(ctl);
            }
        AssetDatabase.SaveAssets();
        return clip;
    }

    /// A biblioteca só traz caminhada carregando objeto e parado de braços cruzados:
    /// solta os braços e, na caminhada, balança cada um junto com a perna oposta.
    static AnimationClip FreeArms(AnimationClip source, string name, float swing)
    {
        string path = $"{Characters}/{name}.anim";
        var clip = Object.Instantiate(source);
        clip.name = name;
        void Set(string muscle, AnimationCurve curve) =>
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), muscle), curve);
        AnimationCurve Flat(float v) => AnimationCurve.Constant(0, source.length, v);
        foreach (var (side, other) in new[] { ("Left", "Right"), ("Right", "Left") })
        {
            var leg = AnimationUtility.GetEditorCurve(source, EditorCurveBinding.FloatCurve("", typeof(Animator), other + " Upper Leg Front-Back"));
            var arm = Flat(0);
            if (swing > 0 && leg != null)
            {
                float mean = leg.keys.Average(k => k.value);
                arm = new AnimationCurve(leg.keys.Select(k => new Keyframe(k.time, (k.value - mean) * swing)).ToArray());
                for (int i = 0; i < arm.length; i++) arm.SmoothTangents(i, 0);
            }
            Set(side + " Shoulder Down-Up", Flat(0));
            Set(side + " Shoulder Front-Back", Flat(0));
            Set(side + " Arm Down-Up", Flat(-0.55f));
            Set(side + " Arm Front-Back", arm);
            Set(side + " Arm Twist In-Out", Flat(0));
            Set(side + " Forearm Stretch", Flat(0.75f));
            Set(side + " Forearm Twist In-Out", Flat(0));
            Set(side + " Hand Down-Up", Flat(0));
            Set(side + " Hand In-Out", Flat(0));
        }
        if (swing > 0)
        {
            // quem carrega peso se inclina para trás: endireita o tronco, com leve inclinação à frente
            foreach (var part in new[] { "Spine", "Chest", "UpperChest" }) Set(part + " Front-Back", Flat(0));
            Set("Neck Nod Down-Up", Flat(0));
            Set("Head Nod Down-Up", Flat(0));
            Set("RootQ.x", Flat(0.04f));
            Set("RootQ.y", Flat(0));
            Set("RootQ.z", Flat(0));
            Set("RootQ.w", Flat(0.9992f));
            // com o tronco reto as pernas ficariam para trás: recentra a passada (0,6 = perna reta para baixo)
            foreach (var side in new[] { "Left", "Right" })
            {
                string muscle = side + " Upper Leg Front-Back";
                var leg = AnimationUtility.GetEditorCurve(source, EditorCurveBinding.FloatCurve("", typeof(Animator), muscle));
                float shift = StrideCenter - leg.keys.Average(k => k.value);
                Debug.Log($"[Eldren] {muscle}: média {StrideCenter - shift:0.00}, faixa {leg.keys.Min(k => k.value):0.00}..{leg.keys.Max(k => k.value):0.00}");
                Set(muscle, new AnimationCurve(leg.keys.Select(k => new Keyframe(k.time, k.value + shift, k.inTangent, k.outTangent)).ToArray()));
            }
        }
        var st = AnimationUtility.GetAnimationClipSettings(source);
        st.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, st);
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    const float StrideCenter = 0.45f;

    [MenuItem("Eldren/Refazer só o personagem")]
    static void RebuildHero()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath) { Debug.LogError("[Eldren] Abra a cena Eldren_Overworld fora do Play."); return; }
        Mats.Clear();
        BuildHero(GameObject.Find("Jogador").transform);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
    }

    static void BuildHero(Transform player)
    {
        var ctl = HeroController(); // importa o FBX antes de instanciar
        foreach (var n in new[] { "Corpo", "Frente", "Modelo" })
        {
            var o = player.Find(n);
            if (o) Object.DestroyImmediate(o.gameObject);
        }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Characters + "/UAL2_Standard.fbx"), player.gameObject.scene);
        go.name = "Modelo";
        go.transform.SetParent(player, false);
        foreach (var tr in go.GetComponentsInChildren<Transform>()) tr.gameObject.layer = 2;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = r.sharedMaterials.Select(m => m.name.StartsWith("M_Joints") ? Mat("HeroiJuntas", "#3B2A4A") : Mat("Heroi", "#7A3E8C")).ToArray();
        var anim = go.GetComponent<Animator>();
        anim.runtimeAnimatorController = ctl;
        anim.applyRootMotion = false;
        var pc = player.GetComponent<PlayerController>();
        pc.walkSpeed = 3.5f;
        pc.runSpeed = 7f;
        EditorUtility.SetDirty(pc);
    }
}
