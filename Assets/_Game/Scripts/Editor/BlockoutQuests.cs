using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// Etapa C: NPCs, recursos, pistas, inimigos e navegação. Tudo no grupo "Etapa C".
/// Os textos em Assets/_Game/Data só são criados se faltarem: depois disso, edite os assets à vontade.
public static partial class BlockoutBuilder
{
    const string Data = "Assets/_Game/Data", QuestReport = "Documentation/stage-c-check.txt";

    [MenuItem("Eldren/Refazer Etapa C (NPCs, missões, inimigos)")]
    static void StageCOpenScene()
    {
        var scene = SceneManager.GetActiveScene();
        var root = GameObject.Find("Eldren");
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath || !root)
        { Debug.LogError("[Eldren] Abra a cena Eldren_Overworld fora do Play."); return; }
        if (!Backup(scene)) { Debug.LogError("[Eldren] Falha na cópia de segurança; nada mudou."); return; }
        noise = MakeNoise();
        Mats.Clear();
        BuildHero(root.transform.Find("Jogador"));
        BuildStageC(root.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    static T DataAsset<T>(string folder, string name, System.Action<T> init) where T : ScriptableObject
    {
        string path = $"{Data}/{folder}/{name}.asset";
        var a = AssetDatabase.LoadAssetAtPath<T>(path);
        if (a) return a;
        Directory.CreateDirectory($"{Data}/{folder}");
        AssetDatabase.Refresh();
        a = ScriptableObject.CreateInstance<T>();
        init(a);
        AssetDatabase.CreateAsset(a, path);
        return a;
    }

    static ItemDef Item(string id, string name, string text) =>
        DataAsset<ItemDef>("Items", id, i => { i.id = id; i.displayName = name; i.description = text; });

    static Objective Goal(string key, string text, int count = 1, string npc = "") =>
        new Objective { key = key, text = text, count = count, npc = npc };

    static QuestDef Quest(string id, string title, string text, string requires, int coins, string reveals, bool any, params Objective[] goals) =>
        DataAsset<QuestDef>("Quests", id, q =>
        {
            q.id = id; q.title = title; q.description = text; q.requires = requires;
            q.coins = coins; q.revealsLocation = reveals; q.anyObjective = any; q.objectives = goals;
        });

    static DialogueEntry Say(string quest, QuestState state, params string[] lines) =>
        new DialogueEntry { quest = quest, state = state, lines = lines };

    static DialogueDef Talk(string npc, string name, string[] fallback, params DialogueEntry[] entries) =>
        DataAsset<DialogueDef>("Dialogue", npc, d => { d.npc = npc; d.displayName = name; d.fallback = fallback; d.entries = entries; });

    static ItemDef[] Items() => new[]
    {
        Item("herb", "Erva-bruma", "Folhas que guardam o orvalho da noite. Mira usa em chás e curativos."),
        Item("wood", "Madeira leve", "Galhos secos e retos. Borin precisa deles para cabos e escoras."),
        Item("surface_ore", "Minério superficial", "Pedra riscada de ferrugem. Ainda não tem comprador; guarde para a ferraria."),
        Item("essence_shard", "Fragmento de Essência", "Lasca morna que as criaturas da floresta deixam ao cair."),
        Item("pulsing_crystal", "Cristal pulsante", "Bate devagar, como um coração. Eldric precisa ver isto."),
    };

    static QuestDef[] Quests() => new[]
    {
        Quest("Q01", "Uma nova jornada", "A caravana deixou você em Valebruma. Conheça quem mantém a vila de pé.", "", 0, "village", false,
            Goal("talk:mira", "Fale com Mira na taverna"), Goal("talk:borin", "Fale com Borin na ferraria"), Goal("talk:lyra", "Fale com Lyra no posto da guilda")),
        Quest("Q02", "Primeiras moedas", "Há trabalho para quem quiser. Qualquer um dos três caminhos vale o mesmo.", "Q01", 30, "", true,
            Goal("deliver:herb", "Entregue ervas-bruma a Mira", 4, "mira"), Goal("deliver:wood", "Entregue madeira a Borin", 4, "borin"), Goal("train", "Derrube os alvos do campo de treino", 3)),
        Quest("Q03", "Além dos portões", "Lyra quer saber o que afasta os animais. Siga a trilha ao norte da vila.", "Q02", 10, "forest", false,
            Goal("reach:clearing", "Explore a primeira clareira"), Goal("reach:trail", "Encontre a bifurcação da trilha")),
        Quest("Q04", "Os caçadores ausentes", "Dois caçadores não voltaram. Procure sinais deles perto da bifurcação.", "Q03", 20, "", false,
            Goal("clue:tracks", "Examine os rastros"), Goal("clue:camp", "Encontre o acampamento"), Goal("clue:journal", "Leia o diário do caçador")),
        Quest("Q05", "O cristal que responde", "O diário fala de uma pedra que pulsa ao lado da trilha. Eldric saberá o que é.", "Q04", 40, "mine", false,
            Goal("item:pulsing_crystal", "Pegue o cristal pulsante"), Goal("deliver:pulsing_crystal", "Leve o cristal a Eldric", 1, "eldric")),
    };

    static readonly QuestState Active = QuestState.Active, Ready = QuestState.ReadyToTurnIn, Done = QuestState.Completed;

    static DialogueDef Mira() => Talk("mira", "Mira", new[] { "Entre, sente. Aqui ninguém fica de pé sem motivo." },
        Say("Q01", Active, "Chegou com a caravana, não foi? Eu sou Mira. A sopa é rala, mas é quente.",
            "Valebruma sempre precisa de mãos dispostas. Você pode começar na ferraria, no mercado ou na trilha.",
            "Fale com Borin, na ferraria do outro lado da praça, e com Lyra, no posto da guilda."),
        Say("Q02", Ready, "Vejo que você não voltou de mãos vazias.", "Erva fica comigo; madeira é com o Borin. Quem receber, paga."),
        Say("Q02", Active, "Preciso de quatro ervas-bruma. Elas crescem perto das hortas e das cercas, com botões claros.",
            "Se preferir, Borin compra madeira, e a guilda paga quem se sai bem no campo de treino."),
        Say("Q03", Active, "Vai passar do portão? Então volte antes do caldo esfriar."),
        Say("Q04", Active, "Os caçadores bebiam naquela mesa. Deixaram a conta aberta; eles nunca fazem isso."),
        Say("Q05", Active, "Eldric quase não sai do arquivo. Bata com força."),
        Say("Q05", Ready, "Tire essa coisa de perto da minha louça. Leve logo para o Eldric."));

    static DialogueDef Borin() => Talk("borin", "Borin", new[] { "Cuidado com a brasa. Ela não pede licença." },
        Say("Q01", Active, "Borin. Se dobra, quebra ou enferruja, passa por mim.",
            "Se a mina parar, nossa vila para junto. Traga minério e eu preparo o que a expedição precisa."),
        Say("Q02", Ready, "Trouxe material? Madeira é comigo. Erva, com a Mira."),
        Say("Q02", Active, "Quatro feixes de madeira leve. Procure galhos caídos perto das árvores; não precisa derrubar nenhuma."),
        Say("Q03", Active, "Na floresta, mantenha a trilha à vista."),
        Say("Q05", Done, "Eldric marcou a mina no seu mapa? As minhas ferramentas ficaram lá dentro. Ainda estamos vendo como abrir a passagem."));

    static DialogueDef Lyra() => Talk("lyra", "Lyra", new[] { "Olhos na linha das árvores. Sempre." },
        Say("Q01", Active, "Lyra, da guilda. Você anda sem fazer barulho; isso é bom.",
            "Os animais estão evitando a clareira. Há luz entre as árvores onde não deveria haver.",
            "Antes de olhar isso de perto, ganhe algumas moedas e a confiança da vila."),
        Say("Q02", Active, "O campo de treino fica a leste. Derrube três alvos e eu pago como se fosse serviço."),
        Say("Q02", Ready, "Entregue o que juntou, ou vá treinar. As duas coisas servem."),
        Say("Q03", Active, "Passe pelo portão norte e siga até a trilha se dividir. As criaturas lá mudaram: ataque e saia de perto."),
        Say("Q04", Active, "Dois caçadores saíram e não voltaram. Procure rastros perto da bifurcação."),
        Say("Q05", Active, "Então eles viram a luz e foram atrás. Ache essa pedra."),
        Say("Q05", Ready, "Eu não toco nisso. Eldric, no arquivo, vai saber o que é."),
        Say("Q05", Done, "Se há gente viva, está para os lados da mina. Vou montar uma busca."));

    static DialogueDef Eldric() => Talk("eldric", "Eldric", new[] { "Hm? O arquivo está fechado para visitas. Volte quando tiver algo que eu ainda não li." },
        Say("Q05", Active, "Uma pedra que pulsa? Não descreva. Traga."),
        Say("Q05", Ready, "Esta marca pertence à era da Ruptura. Preciso ver de onde você o trouxe.",
            "Os cristais de Pedraluz têm o mesmo veio. Vou marcar a mina no seu mapa.",
            "Os caçadores não fugiram do cristal. Eles o seguiram."),
        Say("Q05", Done, "Ainda estou comparando as marcas. A resposta está na mina, não nos livros."));

    static T Need<T>(GameObject go) where T : Component => go.TryGetComponent<T>(out var c) ? c : go.AddComponent<T>();

    static readonly Vector3 NavFrom = new Vector3(0, 12, -88);

    static bool Reachable(Vector3 p)
    {
        var path = new NavMeshPath();
        return NavMesh.SamplePosition(NavFrom, out var a, 4, NavMesh.AllAreas) && NavMesh.SamplePosition(p, out var b, 2.2f, NavMesh.AllAreas)
            && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
    }

    /// Lugar livre, quase plano e alcançável a pé mais próximo do ponto pedido.
    static Vector3 Spot(float x, float z, float clear, float pathMargin = 3)
    {
        for (int i = 0; i < 700; i++)
        {
            float a = i * 2.4f, r = 0.9f * Mathf.Sqrt(i);
            var p = P(x + Mathf.Cos(a) * r, 0, z + Mathf.Sin(a) * r);
            p.y = TerrainY(p.x, p.z);
            if (Terrain.activeTerrain.terrainData.GetSteepness((p.x + Size / 2) / Size, (p.z + Size / 2) / Size) > 24) continue;
            if (NearestPath(p.x, p.z) < pathMargin || Covered(p.x, p.z, clear)) continue;
            if (Physics.OverlapSphere(p + Vector3.up, clear, ~0, QueryTriggerInteraction.Ignore).Any(c => !(c is TerrainCollider))) continue;
            if (Reachable(p)) return p;
        }
        Debug.LogError($"[Eldren] sem lugar livre perto de ({x}, {z})");
        return P(x, TerrainY(x, z), z);
    }

    static NavMeshData BakeNavMesh()
    {
        Physics.SyncTransforms();
        // shortcut: cobre só vila, floresta e bifurcação; ampliar quando mina e ruínas tiverem inimigos
        var bounds = new Bounds(P(60, 40, 85), P(330, 160, 390));
        var sources = new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(bounds, ~(1 << 2), NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
        var settings = NavMesh.GetSettingsByID(0);
        settings.agentRadius = 0.4f;
        settings.agentClimb = 0.2f; // igual ao stepOffset do jogador
        settings.overrideVoxelSize = true;
        settings.voxelSize = 0.2f;
        var data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        string path = $"{Gen}/EldrenNavMesh.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(data, path);
        return data;
    }

    static AnimatorController Controller(string name, params (string state, string clip, float speed)[] states)
    {
        string path = $"{Characters}/{name}.controller";
        AssetDatabase.DeleteAsset(path);
        var ctl = AnimatorController.CreateAnimatorControllerAtPath(path);
        var clips = AssetDatabase.LoadAllAssetsAtPath(Characters + "/UAL2_Standard.fbx").OfType<AnimationClip>().ToDictionary(c => c.name, c => c);
        clips["Hero_Idle"] = AssetDatabase.LoadAssetAtPath<AnimationClip>(Characters + "/Hero_Idle.anim");
        foreach (var (state, clip, speed) in states)
        {
            var s = ctl.layers[0].stateMachine.AddState(state);
            s.motion = clips[clip];
            s.speed = speed;
        }
        return ctl;
    }

    static Transform Person(Transform parent, string fbx, string mat, string hex, string joints, RuntimeAnimatorController ctl)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Characters}/{fbx}.fbx"), parent.gameObject.scene);
        go.name = "Modelo";
        go.transform.SetParent(parent, false);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = r.sharedMaterials.Select(m => m.name.StartsWith("M_Joints") ? Mat(mat + "Juntas", joints, joints == Glow) : Mat(mat, hex)).ToArray();
        var anim = Need<Animator>(go);
        anim.runtimeAnimatorController = ctl;
        anim.applyRootMotion = false;
        return go.transform;
    }

    const string Glow = "#6FD0FF";

    /// Peça simples presa a um osso; posição e tamanho em metros, no eixo do personagem.
    static void Attach(Transform owner, string bone, PrimitiveType type, Vector3 offset, Vector3 size, Material mat, Vector3 euler = default)
    {
        var b = owner.GetComponentsInChildren<Transform>().First(t => t.name.ToLowerInvariant() == bone);
        var s = Shape(type, "Acessório", owner, Vector3.zero, size, mat, false);
        s.isStatic = false;
        s.transform.SetPositionAndRotation(b.position + owner.rotation * offset, owner.rotation * Quaternion.Euler(euler));
        s.transform.SetParent(b, true);
    }

    static Npc MakeNpc(Transform parent, DialogueDef d, Vector3 pos, float yaw, string fbx, string hex, RuntimeAnimatorController ctl)
    {
        var t = Group(d.displayName, parent, pos, yaw);
        Person(t, fbx, d.displayName, hex, "#3A2E28", ctl);
        var col = t.gameObject.AddComponent<CapsuleCollider>();
        col.radius = 0.35f;
        col.height = 1.8f;
        col.center = P(0, 0.9f, 0);
        var n = t.gameObject.AddComponent<Npc>();
        n.dialogue = d;
        n.label = d.displayName;
        return n;
    }

    static void BuildStageC(Transform root)
    {
        rng = new System.Random(11);
        var old = root.Find("Etapa C");
        if (old) Object.DestroyImmediate(old.gameObject);
        var village = root.Find("Valebruma");
        var player = root.Find("Jogador");
        var items = Items();
        var quests = Quests();

        var nav = BakeNavMesh();
        var instance = NavMesh.AddNavMeshData(nav);
        try
        {
            var t = Group("Etapa C", root, Vector3.zero);
            BuildNpcs(t, village);
            BuildResources(t);
            BuildClues(t, root);
            BuildEnemies(t);
            foreach (Transform c in village)
            {
                if (c.name != "Alvo de treino") continue;
                foreach (var part in c.GetComponentsInChildren<Transform>()) part.gameObject.isStatic = false;
                Need<Health>(c.gameObject).max = 36;
                Need<TrainingDummy>(c.gameObject);
            }

            // cenas antigas: o corpo não passava nas portas (ver stepOffset) e as placas apareciam através das paredes
            var cc = player.GetComponent<CharacterController>();
            cc.radius = 0.3f;
            cc.skinWidth = 0.03f;
            cc.stepOffset = 0.2f;
            foreach (var sign in root.GetComponentsInChildren<TextMesh>()) sign.GetComponent<MeshRenderer>().sharedMaterial = SignMat(sign.font);

            Need<Health>(player.gameObject);
            Need<PlayerCombat>(player.gameObject);
            Need<Interactor>(player.gameObject);
            var sys = Group("Jogo", t, Vector3.zero).gameObject;
            sys.AddComponent<NavMeshLoader>().data = nav;
            var hud = sys.AddComponent<GameHud>();
            hud.map = BakeMap();
            hud.mapSize = Size;
            var game = sys.AddComponent<Game>();
            game.quests = quests;
            game.items = items;
            ForestContent.Apply(game); // criaturas da floresta, runas e anéis
            game.player = player.GetComponent<PlayerController>();
            game.hud = hud;
            CheckStageC(t);
        }
        finally { instance.Remove(); }
    }

    static void BuildNpcs(Transform t, Transform village)
    {
        var g = Group("NPCs", t, Vector3.zero);
        var idle = Controller("Npc", ("Idle", "Hero_Idle", 1));
        Humanoid(Characters + "/Mannequin_F.fbx");
        // dentro das casas a posição é relativa à casa, para acompanhar se ela for movida
        Vector3 In(string house, float x, float z) => village.Find(house).TransformPoint(P(x, 0.05f, z));
        float Facing(string house) => village.Find(house).eulerAngles.y + 180;

        var mira = MakeNpc(g, Mira(), In("Taverna de Mira", 0, 2.2f), Facing("Taverna de Mira"), "Mannequin_F", "#B5563C", idle).transform;
        Attach(mira, "head", PrimitiveType.Sphere, P(0, 0.2f, -0.1f), P(0.16f, 0.16f, 0.16f), Mat("Cabelo", "#4A2B1A"));
        Attach(mira, "pelvis", PrimitiveType.Cube, P(0, -0.12f, 0.15f), P(0.34f, 0.5f, 0.03f), Mat("Lona", "#D8CBA8"));

        var borin = MakeNpc(g, Borin(), In("Ferraria de Borin", 0.4f, 0.9f), Facing("Ferraria de Borin"), "UAL2_Standard", "#6B5A48", idle).transform;
        Attach(borin, "head", PrimitiveType.Cube, P(0, -0.02f, 0.1f), P(0.16f, 0.16f, 0.08f), Mat("Barba", "#8A3F1E"));
        Attach(borin, "pelvis", PrimitiveType.Cube, P(0, 0, 0.16f), P(0.4f, 0.7f, 0.03f), Mat("Porta", "#4A2F1D"));

        var lyra = MakeNpc(g, Lyra(), Ground(33, 31.2f), 215, "Mannequin_F", "#3F6B45", idle).transform;
        Attach(lyra, "head", PrimitiveType.Sphere, P(0, 0.12f, -0.04f), P(0.27f, 0.27f, 0.27f), Mat("Capuz", "#2E4A33"));

        var eldric = MakeNpc(g, Eldric(), Ground(-55.2f, 45.5f), 120, "UAL2_Standard", "#4B5A8A", idle).transform;
        Attach(eldric, "head", PrimitiveType.Cube, P(0, -0.1f, 0.1f), P(0.13f, 0.34f, 0.06f), Mat("BarbaBranca", "#DAD7CF"));
    }

    static void Node(Transform parent, string item, string label, Vector3 pos, System.Action<Transform> draw)
    {
        var t = Group(label, parent, pos, rng.Next(360));
        draw(t);
        foreach (var part in t.GetComponentsInChildren<Transform>()) part.gameObject.isStatic = false; // some ao coletar
        var n = t.gameObject.AddComponent<ResourceNode>();
        n.item = item;
        n.label = label;
    }

    static void BuildResources(Transform t)
    {
        var g = Group("Recursos", t, Vector3.zero);
        void Herb(Transform h)
        {
            Model("Nature", "Flower_3_Clump", h, Vector3.zero).transform.localScale = Vector3.one * 1.6f;
            for (int i = 0; i < 5; i++)
                Shape(PrimitiveType.Sphere, "Botão", h, P(Mathf.Cos(i * 1.26f) * 0.3f, 0.55f + i * 0.06f, Mathf.Sin(i * 1.26f) * 0.3f), Vector3.one * 0.13f, Mat("ErvaBruma", "#C9F2E4", true), false);
        }
        void Wood(Transform h)
        {
            for (int i = 0; i < 3; i++)
                Shape(PrimitiveType.Cylinder, "Galho", h, P(i == 2 ? 0 : i * 0.3f - 0.15f, i == 2 ? 0.36f : 0.13f, 0), P(0.24f, 0.7f, 0.24f), Mat("Madeira", "#8A5A34"), false)
                    .transform.localRotation = Quaternion.Euler(90, i * 6, 0);
        }
        void Ore(Transform h)
        {
            Model("Nature", "Rock_2", h, Vector3.zero).transform.localScale = Vector3.one * 0.8f;
            for (int i = 0; i < 4; i++)
                Shape(PrimitiveType.Cube, "Veio", h, P(Mathf.Cos(i * 1.6f) * 0.35f, 0.35f + i * 0.1f, Mathf.Sin(i * 1.6f) * 0.35f), Vector3.one * 0.16f, Mat("Minerio", "#C26A3A"), false)
                    .transform.localRotation = Quaternion.Euler(i * 30, i * 50, 20);
        }
        foreach (var (x, z) in new[] { (-66f, 14f), (-60f, 2f), (-48f, 0f), (-52f, -12f), (-20f, 40f), (-38f, 50f), (14f, 60f), (48f, 112f), (80f, 140f), (120f, 192f) })
            Node(g, "herb", "Erva-bruma", Spot(x, z, 0.9f), Herb);
        foreach (var (x, z) in new[] { (52f, -40f), (58f, -8f), (56f, 38f), (46f, 64f), (28f, -62f), (40f, 98f), (72f, 128f), (52f, 148f), (90f, 192f), (126f, 170f) })
            Node(g, "wood", "Madeira leve", Spot(x, z, 1), Wood);
        foreach (var (x, z) in new[] { (84f, 158f), (112f, 160f), (134f, 188f), (74f, 178f) })
            Node(g, "surface_ore", "Minério superficial", Spot(x, z, 1), Ore);
    }

    static void MakeClue(Transform t, string id, string label, params string[] lines)
    {
        var c = t.gameObject.AddComponent<Clue>();
        c.clue = id;
        c.label = label;
        c.lines = lines;
    }

    static void Zone(Transform parent, string id, float x, float z, float radius)
    {
        var r = Group("Zona " + id, parent, P(x, TerrainY(x, z), z)).gameObject.AddComponent<ReachZone>();
        r.zone = id;
        r.radius = radius;
    }

    static void BuildClues(Transform t, Transform root)
    {
        var g = Group("Pistas", t, Vector3.zero);
        Zone(g, "clearing", 60, 135, 14);
        Zone(g, "trail", 100, 175, 12);

        var dark = Mat("Escuro", "#141210");
        var tracks = Group("Rastros", g, Spot(90, 170, 1.2f), 60);
        for (int i = 0; i < 6; i++)
            Shape(PrimitiveType.Sphere, "Pegada", tracks, P(i % 2 * 0.35f, 0.04f, i * 0.5f - 1.2f), P(0.2f, 0.05f, 0.36f), dark, false);
        Shape(PrimitiveType.Cylinder, "Flecha", tracks, P(0.8f, 0.25f, 0), P(0.05f, 0.45f, 0.05f), Mat("Lona", "#D8CBA8"), false).transform.localRotation = Quaternion.Euler(35, 0, 20);
        MakeClue(tracks, "tracks", "os rastros",
            "Dois pares de botas, fundos na lama. Vinham correndo.", "Uma flecha quebrada aponta para leste, para longe da trilha.");

        var at = Spot(142, 172, 4.5f, 8);
        var camp = Group("Acampamento dos caçadores", g, at, 200);
        Model("Town", "Bags", camp, P(1.8f, 0, 0.6f), 20).transform.localScale = Vector3.one * TownScale;
        Model("Town", "Crate", camp, P(-2f, 0, 0.8f), 35).transform.localScale = Vector3.one * TownScale;
        foreach (int s in new[] { -1, 1 })
            Box("Lona", camp, P(s * 0.75f, 0.85f, 2.4f), P(0.06f, 2.2f, 2.6f), Mat("Lona", "#D8CBA8")).transform.localRotation = Quaternion.Euler(0, 0, s * 38);
        var fire = Group("Fogueira apagada", camp, Vector3.zero);
        for (int i = 0; i < 7; i++)
            Shape(PrimitiveType.Sphere, "Pedra", fire, P(Mathf.Cos(i * 0.9f) * 0.55f, 0.08f, Mathf.Sin(i * 0.9f) * 0.55f), Vector3.one * 0.28f, Mat("Pedra", "#8D8A84"), false);
        Shape(PrimitiveType.Cylinder, "Cinza", fire, P(0, 0.03f, 0), P(0.8f, 0.03f, 0.8f), dark, false);
        MakeClue(fire, "camp", "o acampamento",
            "As cinzas estão frias há dias. A comida ficou no saco, intacta.", "Ninguém desfez o acampamento. Só foram embora.");
        var book = Group("Diário", camp, P(-1.1f, 0, -1.3f), 25);
        Box("Capa", book, P(0, 0.06f, 0), P(0.5f, 0.07f, 0.36f), Mat("CapaDiario", "#8C2F2A"), false);
        Box("Página", book, P(0, 0.1f, 0), P(0.44f, 0.03f, 0.32f), Mat("Pagina", "#EFE6CC"), false);
        MakeClue(book, "journal", "o diário do caçador",
            "“Terceira noite. A pedra ao lado da trilha pulsa quando chegamos perto. Joren diz que ela responde.”",
            "“As criaturas não a guardam. Elas a escutam.”",
            "A última página só tem uma linha: “Vamos seguir o som até a mina.”");

        var shard = root.Find("Locais (blockout)/Cristal pulsante");
        shard.gameObject.isStatic = false;
        var crystal = Need<QuestItem>(shard.gameObject);
        crystal.item = "pulsing_crystal";
        crystal.quest = "Q05";
        crystal.label = "o cristal pulsante";
        crystal.range = 3.2f;
    }

    static void BuildEnemies(Transform t)
    {
        var g = Group("Inimigos", t, Vector3.zero);
        var ctl = Controller("Enemy", ("Idle", "Zombie_Idle_Loop", 1), ("Walk", "Zombie_Walk_Fwd_Loop", 1), ("Run", "Zombie_Walk_Fwd_Loop", 2.4f),
            ("Attack", "Zombie_Scratch", 1.35f), ("Dead", "LayToIdle", 0)); // primeiro quadro = deitado
        var spots = new[] { (66f, 172f), (84f, 206f), (118f, 206f), (150f, 192f), (128f, 150f), (160f, 160f) };
        for (int i = 0; i < spots.Length; i++)
        {
            bool strong = i % 3 == 2;
            var e = Group(strong ? "Eco violeta" : "Eco azul", g, Spot(spots[i].Item1, spots[i].Item2, 1.2f, 8), rng.Next(360));
            var body = Person(e, "UAL2_Standard", strong ? "EcoVioleta" : "EcoAzul", strong ? "#43264F" : "#263A45", strong ? "#C77BFF" : Glow, ctl);
            var glow = strong ? Mat("CristalVioleta", "#B45CFF", true) : Mat("Cristal", "#4FB8FF", true);
            for (int k = 0; k < 4; k++)
                Attach(e, "spine_03", PrimitiveType.Cube, P(k * 0.12f - 0.18f, 0.12f + k % 2 * 0.14f, -0.2f), P(0.09f, 0.38f, 0.09f), glow, P(-40, k * 25 - 40, k * 14 - 20));
            Attach(e, "head", PrimitiveType.Cube, P(0.05f, 0.2f, 0), P(0.07f, 0.28f, 0.07f), glow, P(0, 30, -20));
            var col = e.gameObject.AddComponent<CapsuleCollider>();
            col.radius = 0.4f;
            col.height = 1.8f;
            col.center = P(0, 0.9f, 0);
            var agent = Need<NavMeshAgent>(e.gameObject);
            agent.radius = 0.4f;
            agent.height = 1.8f;
            agent.angularSpeed = 360;
            agent.stoppingDistance = 1.3f;
            agent.enabled = false; // Enemy.Start liga, depois que o NavMesh é carregado
            Need<Health>(e.gameObject).max = strong ? 60 : 36;
            var ai = e.gameObject.AddComponent<Enemy>();
            ai.damage = strong ? 14 : 9;
            ai.dropAmount = strong ? 2 : 1;
            if (strong) e.localScale = Vector3.one * 1.15f;
        }
    }

    /// Foto do vale vista de cima, usada pelo mapa (M).
    static Texture2D BakeMap()
    {
        const int Res = 1024;
        var go = new GameObject("câmera do mapa") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = Size / 2;
        cam.farClipPlane = 600;
        go.transform.SetPositionAndRotation(P(0, 400, 0), Quaternion.Euler(90, 0, 0));
        var rt = new RenderTexture(Res, Res, 24);
        cam.targetTexture = rt;
        bool fog = RenderSettings.fog;
        RenderSettings.fog = false;
        cam.Render();
        RenderSettings.fog = fog;
        RenderTexture.active = rt;
        var tex = new Texture2D(Res, Res, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, Res, Res), 0, 0);
        RenderTexture.active = null;
        cam.targetTexture = null;
        string path = Art + "/Map.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(rt);
        AssetDatabase.ImportAsset(path);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void CheckStageC(Transform t)
    {
        var sb = new StringBuilder();
        foreach (var c in Object.FindObjectsByType<Interactable>().Cast<MonoBehaviour>()
                     .Concat(Object.FindObjectsByType<ReachZone>()).Concat(Object.FindObjectsByType<Enemy>()).Concat(Object.FindObjectsByType<TrainingDummy>()))
        {
            var p = c.transform.position;
            sb.AppendLine($"{(Reachable(p) ? "OK   " : "FALHA")} {c.name} ({p.x:0}, {p.z:0})");
        }
        Directory.CreateDirectory("Documentation");
        File.WriteAllText(QuestReport, sb.ToString());
        if (sb.ToString().Contains("FALHA")) Debug.LogError("[Eldren] Há pontos fora de alcance; veja " + QuestReport);
    }
}
