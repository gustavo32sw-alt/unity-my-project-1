using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eldren.Characters;
using Eldren.Quests;
using Eldren.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// Gera a interface: tema, dados e prefabs (1), Canvas na cena do mundo (2), cenas de menu (3).
/// Dados já existentes (missões, habilidades, classes, tema) nunca são sobrescritos; prefabs, Canvas e cenas de menu são refeitos.
public static class SetupUIUXSystem
{
    const string Menu = "Tools/MMORPG/UI & UX/", Root = "Assets/Settings/UI", Prefabs = Root + "/Prefabs";
    const string MenuScene = "Assets/Scenes/MainMenuScene.unity", CreationScene = "Assets/Scenes/CharacterCreationScene.unity";
    const string WorldScene = "Assets/_Game/Scenes/Eldren_Overworld.unity", Characters = "Assets/_Game/Art/Characters";

    // ---------- 1. tema, dados e prefabs ----------

    [MenuItem(Menu + "1. Gerar Tema, Quests e Prefabs Base")]
    public static void BuildAssets()
    {
        if (!TMP_Settings.instance || !TMP_Settings.defaultFontAsset)
        {
            Debug.LogError("[Eldren] Falta o TMP Essential Resources: Window > TextMeshPro > Import TMP Essential Resources.");
            return;
        }
        var t = Theme();
        Quests();
        Skills(t);
        Classes(t);
        SavePrefab(WorldHubLabel.Create(t).gameObject);
        SavePrefab(NpcMarkerUI.Create(t).gameObject);
        SavePrefab(DamageNumberPool.CreatePrefab(t).gameObject);
        AssetDatabase.SaveAssets();
        Debug.Log("[Eldren] Tema, 5 missões, 6 habilidades, 4 classes e 3 prefabs prontos em " + Root);
    }

    static T Asset<T>(string folder, string name, Action<T> init) where T : ScriptableObject
    {
        string path = $"{Root}/{folder}/{name}.asset".Replace("//", "/");
        var a = AssetDatabase.LoadAssetAtPath<T>(path);
        if (a) return a;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        AssetDatabase.Refresh();
        a = ScriptableObject.CreateInstance<T>();
        init(a);
        AssetDatabase.CreateAsset(a, path);
        return a;
    }

    static AnimeUITheme Theme()
    {
        var t = Asset<AnimeUITheme>("", "AnimeUITheme", _ => { });
        if (!t.font) t.font = TMP_Settings.defaultFontAsset;
        if (!t.fontMaterial)
        {
            // sombra escura fina: garante leitura sobre céu claro e neve
            var m = new Material(t.font.material) { name = "AnimeUI Texto" };
            m.EnableKeyword("UNDERLAY_ON");
            m.SetColor("_UnderlayColor", new Color(0.03f, 0.05f, 0.08f, 0.75f));
            m.SetFloat("_UnderlayOffsetX", 0.4f);
            m.SetFloat("_UnderlayOffsetY", -0.4f);
            m.SetFloat("_UnderlaySoftness", 0.25f);
            AssetDatabase.CreateAsset(m, Root + "/AnimeUI Texto.mat");
            t.fontMaterial = m;
        }
        UIUXSprites.RegenerateShapes();
        EnsurePreviewLayer();
        t.glass = AnimeUITheme.Hex("#101826");
        t.glassOpacity = 0.85f;
        t.pearl = AnimeUITheme.Hex("#F6F2E9");
        t.gold = AnimeUITheme.Hex("#E5C16C");
        t.cyan = AnimeUITheme.Hex("#4CE0FF");
        t.hpTop = AnimeUITheme.Hex("#7AF05B");
        t.hpBottom = AnimeUITheme.Hex("#24B865");
        t.mp = AnimeUITheme.Hex("#4CE0FF");
        t.slot = AnimeUITheme.Hex("#1A2639");
        t.xp = AnimeUITheme.Hex("#E5C16C");
        t.textSecondary = AnimeUITheme.Hex("#B8C4D6");
        t.danger = AnimeUITheme.Hex("#FF6B6B");

        t.circle = UIUXSprites.Get("circle");
        t.ring = UIUXSprites.Get("ring");
        t.panel = UIUXSprites.Get("panel");
        t.panelLine = UIUXSprites.Get("panelLine");
        t.diamond = UIUXSprites.Get("diamond");
        t.diamondLine = UIUXSprites.Get("diamondLine");
        t.arrow = UIUXSprites.Get("arrow");
        t.star4 = UIUXSprites.Get("star4");
        t.cornerFiligree = UIUXSprites.Get("corner_filigree");
        t.glowRadial = UIUXSprites.Get("glow_radial");
        t.icons = UIUXSprites.AllIcons();

        var glassShader = Shader.Find("Eldren/UI/AnimeGlassUI");
        if (glassShader != null)
        {
            string matPath = Root + "/AnimeGlassUI.mat";
            var gm = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (gm == null)
            {
                gm = new Material(glassShader);
                AssetDatabase.CreateAsset(gm, matPath);
            }
            else if (gm.shader != glassShader)
            {
                gm.shader = glassShader;
            }
            // multiplicam a cor de cada painel: valores escuros aqui apagariam o azul e deixariam o cenário vazar
            gm.SetColor("_TopColor", Color.white);
            gm.SetColor("_BottomColor", new Color(0.82f, 0.84f, 0.88f, 1f));
            gm.SetColor("_SheenColor", new Color(0.30f, 0.88f, 1.0f, 0.012f));
            EditorUtility.SetDirty(gm);
            t.glassMaterial = gm;
        }
        EditorUtility.SetDirty(t);
        return t;
    }

    static void EnsurePreviewLayer()
    {
        if (LayerMask.NameToLayer(CharacterPreviewStudio.PreviewLayerName) >= 0) return;
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tagManager.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            var sp = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(sp.stringValue))
            {
                sp.stringValue = CharacterPreviewStudio.PreviewLayerName;
                tagManager.ApplyModifiedProperties();
                break;
            }
        }
    }

    static QuestObjective Goal(ObjectiveType type, string target, string text, int count = 1) =>
        new QuestObjective { type = type, targetId = target, text = text, count = count };

    static QuestDefinition Quest(string id, string title, string region, int level, string requires, string npc, string summary, string offer, string done,
        int xp, int gold, QuestRewardItem item, params QuestObjective[] goals) => Asset<QuestDefinition>("Quests", id, q =>
    {
        q.questId = id; q.title = title; q.regionName = region; q.recommendedLevel = level; q.prerequisiteQuestId = requires; q.giverNpcId = npc;
        q.summary = summary; q.offerText = offer; q.turnInText = done; q.objectives = goals;
        q.rewards = new QuestRewards { xp = xp, gold = gold, items = item == null ? new QuestRewardItem[0] : new[] { item } };
    });

    static QuestRewardItem Item(string name, string id, int count = 1) => new QuestRewardItem { displayName = name, itemId = id, count = count };

    static QuestDefinition[] Quests() => new[]
    {
        Quest("valebruma", "Rostos de Valebruma", "Valebruma", 1, "", "mira",
            "Mira quer que você conheça os cantos da vila antes de sair por aí.",
            "Quem não conhece a vila se perde nela. Dê uma volta: a ferraria, o ponto dos mercadores, a estalagem. E leia o aviso na casa do moleiro.",
            "Agora você sabe onde bater quando precisar. Tome, por ter ouvido até o fim.",
            60, 15, Item("Erva-bruma", "herb", 2),
            Goal(ObjectiveType.TalkToNpc, "borin", "Apresente-se ao ferreiro Borin"), Goal(ObjectiveType.ReachRegion, "mercadores", "Visite o ponto dos mercadores"),
            Goal(ObjectiveType.ReachRegion, "estalagem", "Encontre a estalagem"), Goal(ObjectiveType.ReachRegion, "moleiro", "Leia o aviso da casa do moleiro")),
        Quest("mercado", "Rumores no Mercado", "Mercado das Sombras", 2, "valebruma", "mira",
            "Há gente acampada a oeste vendendo o que não devia. Mira quer saber o que dizem por lá.",
            "Tem um acampamento a oeste que não gosta de lanternas. Vá, escute e não compre nada.",
            "Pedra azul, homens sem nome e um guardião na floresta? Isso explica o silêncio das trilhas.",
            90, 25, null,
            Goal(ObjectiveType.ReachRegion, "shadow_market", "Chegue ao Mercado das Sombras"), Goal(ObjectiveType.Collect, "rumor", "Investigue os rumores", 3)),
        Quest("floresta", "O Guardião de Musgo", "Floresta dos Sussurros", 3, "valebruma", "lyra",
            "Os ecos da floresta estão mais ousados, e algo maior caminha entre eles.",
            "Os ecos estão descendo a trilha. Diminua o número deles e enfrente o que os lidera: o Guardião de Musgo.",
            "Ouvi a queda daqui. A guilda paga, e eu não esqueço.",
            150, 40, Item("Fragmento de Essência", "essence_shard", 2),
            Goal(ObjectiveType.Kill, "", "Derrote ecos da floresta", 3), Goal(ObjectiveType.Kill, "guardiao_musgo", "Enfrente o Guardião de Musgo")),
        Quest("mina", "Cristais de Pedraluz", "Mina de Pedraluz", 4, "floresta", "borin",
            "Borin precisa de cristais azul-gelo, que afloram perto da mina, além da ponte do rio.",
            "Além da ponte do rio, perto da mina, brotam cristais azul-gelo. Três bastam. Não bata neles.",
            "Frios como a manhã. Com isto eu faço uma lâmina que não perde o fio.",
            180, 50, Item("Minério superficial", "surface_ore", 3),
            Goal(ObjectiveType.Collect, "cristal_gelo", "Colete cristais azul-gelo", 3)),
        Quest("ruinas", "As Runas de Kael'Thar", "Ruínas de Kael'Thar", 5, "mina", "eldric",
            "Eldric acredita que as runas das ruínas ao norte são da era da Ruptura.",
            "As ruínas ao norte têm runas que ninguém copiou direito. Vá até a entrada e descreva o que vir. Sem poesia.",
            "Três marcas, a mesma mão. Então a Ruptura começou lá.",
            250, 80, Item("Tradução de Eldric", ""),
            Goal(ObjectiveType.ReachRegion, "entrada_ruinas", "Alcance a entrada das ruínas"), Goal(ObjectiveType.Collect, "runa", "Investigue as runas", 3)),
    };

    static SkillDefinition Skill(string file, AnimeUITheme t, string name, string key, string icon, float mana, float cooldown, SkillEffect effect, float amount, string text) =>
        Asset<SkillDefinition>("Skills", file, s =>
        {
            s.displayName = name; s.key = key; s.icon = t.Icon(icon); s.manaCost = mana; s.cooldown = cooldown; s.effect = effect; s.amount = amount; s.description = text;
        });

    public static SkillDefinition MageAttack(AnimeUITheme t) =>
        Skill("1_CristalArcano", t, "Cristal Arcano", "1", "crystal", 0, 0.65f, SkillEffect.Attack, 0, "O cajado dispara um cristal no alvo. O mesmo do clique do mouse.");

    public static SkillDefinition[] Skills(AnimeUITheme t) => new[]
    {
        Skill("1_CorteDeEspada", t, "Corte de Espada", "1", "sword", 0, 0.65f, SkillEffect.Attack, 0, "Golpe rápido à frente. O mesmo do clique do mouse."),
        Skill("2_Bloqueio", t, "Bloqueio", "2", "shield", 5, 4, SkillEffect.Shield, 0, "Arcanista: uma cúpula de cristal anula os golpes por um instante."),
        Skill("3_CuraDaFloresta", t, "Cura da Floresta", "3", "leaf", 25, 12, SkillEffect.Heal, 35, "A bruma da floresta fecha feridas. Recupera 35 de vida."),
        Skill("4_RaioDeCristal", t, "Raio de Cristal", "4", "bolt", 20, 8, SkillEffect.Bolt, 60, "Arcanista: dispara do cajado um grande cristal azul-gelo que causa 60 de dano."),
        Skill("5_Arrancada", t, "Arrancada", "5", "dash", 10, 3, SkillEffect.Dodge, 0, "Avança depressa e ignora golpes durante o movimento."),
        Skill("Q_PocaoDeVida", t, "Poção de Vida", "Q", "potion", 0, 30, SkillEffect.Heal, 50, "Um gole amargo que recupera 50 de vida."),
    };

    static CharacterClassDefinition Class(string id, AnimeUITheme t, string name, string icon, float hp, float mp, string text) =>
        Asset<CharacterClassDefinition>("Classes", name, c => { c.classId = id; c.displayName = name; c.icon = t.Icon(icon); c.baseHealth = hp; c.baseMana = mp; c.description = text; });

    static CharacterClassDefinition[] Classes(AnimeUITheme t) => new[]
    {
        Class("espadachim", t, "Espadachim", "sword", 120, 80, "Lâmina rápida e passo firme na linha de frente."),
        Class("arcanista", t, "Arcanista", "star", 85, 140, "Molda a luz dos cristais, frágil mas certeiro."),
        Class("patrulheiro", t, "Patrulheiro", "bow", 100, 100, "Lê trilhas e escolhe a hora do primeiro golpe."),
        Class("guardiao", t, "Guardião", "shield", 150, 60, "Muralha viva, difícil de derrubar."),
    };

    static void SavePrefab(GameObject go)
    {
        Directory.CreateDirectory(Prefabs);
        PrefabUtility.SaveAsPrefabAsset(go, $"{Prefabs}/{go.name}.prefab");
        Object.DestroyImmediate(go);
    }

    static T Prefab<T>(string name) where T : Component => AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/{name}.prefab").GetComponent<T>();

    // ---------- 2. HUD e missões na cena do mundo ----------

    [MenuItem(Menu + "2. Montar HUD + Quest UI na Cena Atual")]
    public static void BuildHud()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var game = Object.FindAnyObjectByType<Game>();
        if (!game) { Debug.LogError("[Eldren] Abra a cena do mundo (com o objeto Jogo) antes de montar o HUD."); return; }
        BuildAssets();
        var scene = SceneManager.GetActiveScene();
        string copy = $"Assets/_Game/Backup/{DateTime.Now:yyyyMMdd-HHmmss}-antes-ui";
        Directory.CreateDirectory(copy);
        AssetDatabase.Refresh();
        if (!EditorSceneManager.SaveScene(scene, $"{copy}/{scene.name}.unity", true)) { Debug.LogError("[Eldren] Falha na cópia de segurança; nada mudou."); return; }

        var t = Theme();
        foreach (var name in new[] { "UI_System", "UI_QuestPoints" })
        {
            var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);
            if (old) Object.DestroyImmediate(old);
        }

        var root = new GameObject("UI_System");
        var manager = root.AddComponent<QuestManager>();
        manager.quests = Quests();
        root.AddComponent<QuestGameBridge>();
        var stats = root.AddComponent<PlayerStats>();
        stats.Build(Classes(t));
        var skills = root.AddComponent<SkillBar>();
        skills.skills = Skills(t);
        skills.mageAttack = MageAttack(t);
        var damage = root.AddComponent<DamageNumberPool>();
        damage.Build(t, Prefab<TextMeshPro>("PF_DamageNumber"));

        T Layer<T>(string name, int order, bool clickable) where T : Component =>
            UIFactory.Rect(typeof(T).Name, UIFactory.ScreenCanvas(name, root.transform, order, clickable).transform).Stretch().gameObject.AddComponent<T>();
        var hud = Layer<HudController>("Canvas HUD", 0, true);
        var talk = Layer<DialogueQuestUI>("Canvas Diálogo", 10, true);
        var menu = Layer<InGameMenuController>("Canvas Menu", 20, true);
        menu.GetComponentInParent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // cabe inteiro em 16:10 e 4:3
        var toast = Layer<UIToastNotification>("Canvas Avisos", 30, false);
        toast.Build(t);
        talk.Build(t);
        menu.Build(t, skills);
        hud.Build(t, stats, skills, Prefab<NpcMarkerUI>("PF_NpcMarker"), toast, talk, menu);
        T Part<T>() where T : Component => UIFactory.Rect(typeof(T).Name, hud.transform).Stretch().gameObject.AddComponent<T>();
        Part<MinimapController>().Build(t);
        Part<QuestTrackerUI>().Build(t);
        Part<TargetFrameUI>().Build(t, damage);
        Events(root.transform);

        int signs = ReplaceSigns(game);
        QuestPoints(t);
        TagGuardian();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[Eldren] HUD montado; {signs} placas trocadas por rótulos nítidos. Cópia da cena em {copy}");
    }

    static void Events(Transform parent)
    {
        if (Object.FindAnyObjectByType<EventSystem>()) return;
        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        go.transform.SetParent(parent, false);
        go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    static WorldHubLabel Label(Transform parent, Vector3 at, string title, string sub)
    {
        var l = ((GameObject)PrefabUtility.InstantiatePrefab(Prefab<WorldHubLabel>("PF_WorldHubLabel").gameObject)).GetComponent<WorldHubLabel>();
        l.transform.SetParent(parent, true);
        l.transform.position = at;
        l.SetText(title, sub);
        return l;
    }

    /// Troca cada TextMesh antigo por PF_WorldHubLabel no mesmo objeto de placa.
    static int ReplaceSigns(Game game)
    {
        var old = Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include);
        var regions = Object.FindObjectsByType<LocationAnchor>();
        foreach (var tm in old)
        {
            bool soon = tm.text.Contains("(em breve)");
            string title = tm.text.Replace("(em breve)", "").Trim();
            var holder = tm.gameObject;
            var l = Label(holder.transform, holder.transform.position + Vector3.up * 0.3f, title, soon ? "(em breve)" : "");
            if (regions.Any(a => a.displayName == title)) // nomes de região se leem de mais longe
            {
                l.transform.localScale *= 2;
                l.fadeStart = 80;
                l.fadeEnd = 120;
            }
            var mesh = holder.GetComponent<MeshRenderer>();
            Object.DestroyImmediate(tm);
            if (mesh) Object.DestroyImmediate(mesh);
        }
        return old.Length;
    }

    static float Ground(float x, float z)
    {
        var terrain = Terrain.activeTerrain;
        return terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y;
    }

    /// Chão livre e quase plano mais próximo, em espiral.
    static Vector3 Free(float x, float z)
    {
        for (int i = 0; i < 400; i++)
        {
            float a = i * 2.4f, r = 0.7f * Mathf.Sqrt(i);
            var p = new Vector3(x + Mathf.Cos(a) * r, 0, z + Mathf.Sin(a) * r);
            p.y = Ground(p.x, p.z);
            bool flat = Mathf.Abs(Ground(p.x + 1, p.z) - p.y) < 0.5f && Mathf.Abs(Ground(p.x, p.z + 1) - p.y) < 0.5f;
            if (flat && !Physics.OverlapSphere(p + Vector3.up, 0.8f, ~0, QueryTriggerInteraction.Ignore).Any(c => !(c is TerrainCollider))) return p;
        }
        Debug.LogWarning($"[Eldren] Sem chão livre perto de ({x}, {z})");
        return new Vector3(x, Ground(x, z), z);
    }

    static void QuestPoints(AnimeUITheme t)
    {
        Physics.SyncTransforms();
        var root = new GameObject("UI_QuestPoints").transform;

        QuestPoint Point(string name, ObjectiveType type, string id, Vector3 at, float range, string message)
        {
            var p = new GameObject(name).AddComponent<QuestPoint>();
            p.transform.SetParent(root);
            p.transform.position = at;
            p.type = type;
            p.targetId = id;
            p.label = name;
            p.range = range;
            p.message = message;
            return p;
        }
        void Thing(string name, string verb, string id, string icon, Color color, Vector3 at, string message)
        {
            var p = Point(name, ObjectiveType.Collect, id, at, 3, message);
            p.verb = verb;
            // shortcut: marcador de UI no lugar do objeto; trocar "visual" por um modelo 3D quando existir
            var l = Label(p.transform, at + Vector3.up * 1.1f, name, "");
            l.name = "Marcador";
            l.fadeStart = 30;
            l.fadeEnd = 45;
            UIFactory.Img("Ícone", l.transform, t.Icon(icon), color).Place(0.5f, 0.5f, 0, 85, 80, 80);
            p.visual = l.gameObject;
            l.gameObject.SetActive(false);
        }
        // ponto diante da placa de um prédio
        void AtSign(string sign, string id, string message)
        {
            var l = Object.FindObjectsByType<WorldHubLabel>().FirstOrDefault(x => x.transform.parent && x.transform.parent.name.Contains(sign));
            if (!l) { Debug.LogError("[Eldren] Placa não encontrada: " + sign); return; }
            var holder = l.transform.parent;
            var at = holder.position - holder.forward * 2;
            Point(sign, ObjectiveType.ReachRegion, id, new Vector3(at.x, Ground(at.x, at.z), at.z), 7, message);
        }

        AtSign("Lote livre", "mercadores", "Barracas vazias. Os mercadores chegam com a próxima caravana.");
        AtSign("Estalagem", "estalagem", "A estalagem ainda não abriu, mas a chaminé já tem fuligem.");
        AtSign("Casa do moleiro", "moleiro", "Aviso na porta: \"Fechado até a roda voltar a girar\".");

        var ice = new Color(0.62f, 0.9f, 1f);
        Thing("Conversa abafada", "Escutar", "rumor", "scroll", t.gold, Free(-239, -240), "\"Pagam bem por pedra azul. Não perguntam de onde veio.\"");
        Thing("Caixote marcado", "Examinar", "rumor", "scroll", t.gold, Free(-252, -241), "O caixote tem o selo de Pedraluz, raspado à pressa.");
        Thing("Bilhete rasgado", "Ler", "rumor", "scroll", t.gold, Free(-241, -247), "\"...o guardião despertou. Evitem a floresta depois do sino.\"");
        foreach (var (x, z) in new[] { (276f, 232f), (284f, 244f), (292f, 234f) })
            Thing("Cristal azul-gelo", "Coletar", "cristal_gelo", "crystal", ice, Free(x, z), "");
        var gate = Free(-170, 296);
        Point("Entrada das ruínas", ObjectiveType.ReachRegion, "entrada_ruinas", gate, 16, "O ar aqui vibra baixo, como uma corda esticada.");
        Thing("Runa partida", "Investigar", "runa", "star", t.cyan, Free(-179, 301), "Uma espiral que se fecha sobre si mesma.");
        Thing("Runa do portal", "Investigar", "runa", "star", t.cyan, Free(-170, 304), "Os traços ainda brilham onde a mão os tocou.");
        Thing("Runa do vigia", "Investigar", "runa", "star", t.cyan, Free(-161, 299), "Um olho aberto, voltado para o sul: para Valebruma.");
    }

    /// Não existe modelo do Guardião de Musgo: o eco violeta mais afastado recebe o nome, sem mudar atributos.
    static void TagGuardian()
    {
        var all = Object.FindObjectsByType<Enemy>();
        if (all.Any(e => e.TryGetComponent<EnemyTag>(out var t) && t.targetId == "guardiao_musgo") || all.Length == 0) return;
        var pick = all.Where(e => e.name.Contains("violeta")).DefaultIfEmpty(all[0]).OrderByDescending(e => e.transform.position.x).First();
        var tag = pick.gameObject.AddComponent<EnemyTag>();
        tag.targetId = "guardiao_musgo";
        tag.displayName = "Guardião de Musgo";
    }

    // ---------- 3. cenas de menu ----------

    [MenuItem(Menu + "3. Montar Cenas MainMenu e CharacterCreation")]
    public static void BuildMenus()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildAssets();
        var t = Theme();
        string back = SceneManager.GetActiveScene().path;
        var sky = Panorama();
        MainMenu(t, sky);
        Creation(t, sky);
        var first = new[] { MenuScene, CreationScene, WorldScene };
        EditorBuildSettings.scenes = first.Select(p => new EditorBuildSettingsScene(p, true))
            .Concat(EditorBuildSettings.scenes.Where(s => !first.Contains(s.path))).ToArray();
        if (!string.IsNullOrEmpty(back)) EditorSceneManager.OpenScene(back);
        AssetDatabase.SaveAssets();
        Debug.Log("[Eldren] MainMenuScene e CharacterCreationScene prontas e no Build Settings.");
    }

    /// Fotografa Valebruma em seis direções e monta um céu: o menu mostra a vila em 3D sem carregar o mundo.
    static Material Panorama()
    {
        const string dir = Root + "/Panorama";
        string path = dir + "/Valebruma.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) return m; // para atualizar as fotos, use o menu 6
        EditorSceneManager.OpenScene(WorldScene);
        PhotographPanorama();
        m = new Material(Shader.Find("Skybox/6 Sided"));
        foreach (var (face, _, _) in PanoramaFaces)
        {
            var im = (TextureImporter)AssetImporter.GetAtPath($"{dir}/{face}.jpg");
            im.wrapMode = TextureWrapMode.Clamp; // sem isto aparecem emendas
            im.mipmapEnabled = false;
            im.maxTextureSize = 2048;
            im.SaveAndReimport();
            m.SetTexture(face, AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{face}.jpg"));
        }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // nas faces do Skybox/6 Sided, "Left" é +X e "Right" é -X
    static readonly (string face, int yaw, int pitch)[] PanoramaFaces =
        { ("_FrontTex", 0, 0), ("_LeftTex", 90, 0), ("_BackTex", 180, 0), ("_RightTex", 270, 0), ("_UpTex", 0, -90), ("_DownTex", 0, 90) };

    /// O fundo do menu é uma foto: refaça sempre que a luz ou a vila mudarem.
    [MenuItem(Menu + "6. Refotografar fundo do menu (cena do mundo aberta)")]
    public static void PhotographPanorama()
    {
        if (SceneManager.GetActiveScene().path != WorldScene) { Debug.LogError("[Eldren] Abra a cena do mundo antes de fotografar."); return; }
        const string dir = Root + "/Panorama";
        Directory.CreateDirectory(dir);
        var urp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        var (distance, resolution) = (urp.shadowDistance, urp.mainLightShadowmapResolution);
        urp.shadowDistance = 200; // a foto não custa quadros: sombra na vila inteira
        urp.mainLightShadowmapResolution = 4096;
        const int size = 2048;
        var cam = new GameObject("foto").AddComponent<Camera>();
        cam.transform.position = new Vector3(0, Ground(0, 0) + 11, -2);
        cam.fieldOfView = 90;
        cam.aspect = 1;
        cam.farClipPlane = 1500;
        cam.cullingMask = ~(1 << 5);
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        foreach (var (face, yaw, pitch) in PanoramaFaces)
        {
            cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes($"{dir}/{face}.jpg", tex.EncodeToJPG(90));
        }
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(cam.gameObject);
        urp.shadowDistance = distance;
        urp.mainLightShadowmapResolution = resolution;
        AssetDatabase.Refresh();
    }

    static Camera MenuCamera(Material sky, float fov)
    {
        RenderSettings.skybox = sky;
        var cam = new GameObject("Câmera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        cam.tag = "MainCamera";
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.05f;
        return cam;
    }

    static void MainMenu(AnimeUITheme t, Material sky)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var cam = MenuCamera(sky, 50);
        cam.transform.rotation = Quaternion.Euler(4, 0, 0);
        var ui = UIFactory.Rect("MainMenuUI", UIFactory.ScreenCanvas("Canvas Menu Principal", null, 0, true).transform).Stretch().gameObject.AddComponent<MainMenuUI>();
        ui.panoramaCamera = cam.transform;
        ui.Build(t);
        Events(null);
        EditorSceneManager.SaveScene(scene, MenuScene);
    }

    static void Creation(AnimeUITheme t, Material sky)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var cam = MenuCamera(sky, 34);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.62f, 0.72f);
        var sun = new GameObject("Luz").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.3f;
        sun.color = new Color(1, 0.96f, 0.88f);
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(38, 28, 0);

        Material Stage(string name, string hex)
        {
            string path = $"{Root}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = AnimeUITheme.Hex(hex) };
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
        void Disc(string name, float radius, float height, float y, Material m)
        {
            var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            d.name = name;
            d.transform.localScale = new Vector3(radius * 2, height / 2, radius * 2);
            d.transform.position = new Vector3(0, y - height / 2, 0);
            d.GetComponent<Renderer>().sharedMaterial = m;
        }
        Disc("Pedestal", 0.85f, 0.12f, 0, Stage("Pedestal", "#2A3648"));
        Disc("Pedestal borda", 0.92f, 0.08f, -0.05f, Stage("Pedestal dourado", "#EBD28C"));

        // o mesmo personagem do jogo (MageOutfit.Build grava o prefab)
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MageOutfit.Preview));
        model.transform.rotation = Quaternion.Euler(0, 180, 0);
        Transform View(string name, Vector3 at)
        {
            var v = new GameObject(name).transform;
            v.position = at;
            return v;
        }
        var body = View("CamBody", new Vector3(0, 0.88f, -4.3f));
        var face = View("CamFace", new Vector3(0, 1.66f, -1.35f));
        cam.transform.SetPositionAndRotation(body.position, body.rotation);

        var root = UIFactory.Rect("CharacterCreationUI", UIFactory.ScreenCanvas("Canvas Criação", null, 0, true).transform).Stretch();
        // primeiro filho: os painéis ficam por cima e recebem o clique antes
        var drag = UIFactory.Img("Área de giro", root, null, Color.clear).Stretch();
        drag.raycastTarget = true;
        var table = drag.gameObject.AddComponent<CharacterTurntable>();
        table.target = model.transform;
        table.view = cam.transform;
        table.camBody = body;
        table.camFace = face;
        root.gameObject.AddComponent<CharacterCreationUI>().Build(t, Classes(t), table, model.GetComponent<Eldren.Combat.ClassWeapon>());
        Events(null);
        EditorSceneManager.SaveScene(scene, CreationScene);
    }

    // ---------- 4. autoteste das regras ----------

    [MenuItem(Menu + "4. Autoteste das regras (missões, nome, nível)")]
    public static bool SelfTest()
    {
        var fails = new List<string>();
        void Check(bool ok, string what) { if (!ok) fails.Add(what); }
        string file = Path.Combine(Path.GetTempPath(), "eldren-autoteste-" + Guid.NewGuid() + ".json");
        var go = new GameObject("autoteste") { hideFlags = HideFlags.HideAndDontSave };
        var a = ScriptableObject.CreateInstance<QuestDefinition>();
        var b = ScriptableObject.CreateInstance<QuestDefinition>();
        try
        {
            a.questId = "a"; a.giverNpcId = "npc"; a.rewards.xp = 120;
            a.objectives = new[] { Goal(ObjectiveType.Kill, "", "", 2), Goal(ObjectiveType.Collect, "x", "") };
            b.questId = "b"; b.giverNpcId = "npc"; b.prerequisiteQuestId = "a";
            b.objectives = new[] { Goal(ObjectiveType.TalkToNpc, "y", "") };
            var m = go.AddComponent<QuestManager>();
            m.quests = new[] { a, b };
            m.Load(file);
            int updates = 0;
            m.OnObjectiveUpdated += (_, _) => updates++;
            m.Report(ObjectiveType.Kill, "eco");
            Check(updates == 0, "missão não aceita não avança");
            Check(!m.Accept("b"), "pré-requisito bloqueia");
            Check(m.OfferFrom("npc") == a, "NPC oferece a primeira");
            Check(m.Accept("a") && !m.Accept("a"), "aceita uma vez só");
            m.Report(ObjectiveType.Kill, "eco", 5);
            m.Report(ObjectiveType.Collect, "outro");
            Check(m.Record("a").counts[0] == 2 && m.Record("a").counts[1] == 0 && updates == 1, "contagem tem teto e respeita o alvo");
            Check(!m.TurnIn("a"), "não entrega incompleta");
            m.Load(file);
            Check(m.Status("a") == QuestStatus.Active && m.Record("a").counts[0] == 2 && m.Tracked == "a", "progresso volta do JSON");
            m.Report(ObjectiveType.Collect, "x");
            Check(m.Status("a") == QuestStatus.ReadyToTurnIn && m.ReadyFor("npc") == a, "fica pronta para entregar");
            Check(m.TurnIn("a") && !m.TurnIn("a") && m.TotalXp == 120, "recompensa uma vez só");
            Check(m.Accept("b"), "libera a seguinte");
            m.Abandon("b");
            Check(m.Status("b") == QuestStatus.NotStarted && m.CanAccept(b) && m.Tracked == "", "abandonar permite refazer");
            m.Abandon("a");
            Check(m.Status("a") == QuestStatus.Completed, "concluída não é abandonada");
            File.WriteAllText(file, "{ estragado");
            m.Load(file);
            Check(m.Status("a") == QuestStatus.NotStarted && Directory.GetFiles(Path.GetTempPath(), Path.GetFileName(file) + ".*.ilegivel").Length == 1, "JSON estragado é guardado, não apagado");

            Check(PlayerStats.LevelFor(0) == (1, 0, 100) && PlayerStats.LevelFor(99).level == 1 && PlayerStats.LevelFor(100) == (2, 0, 200) && PlayerStats.LevelFor(300).level == 3, "curva de nível");
            Check(CharacterSaveService.NameError("Lía 2") == null && CharacterSaveService.NameError("  ab ") != null && CharacterSaveService.NameError("a<b>c") != null
                && CharacterSaveService.NameError(null) != null && CharacterSaveService.NameError("1abc") != null, "validação do nome");
        }
        finally
        {
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(a);
            Object.DestroyImmediate(b);
            foreach (var f in Directory.GetFiles(Path.GetTempPath(), Path.GetFileName(file) + "*")) File.Delete(f);
        }
        if (fails.Count == 0) Debug.Log("[Eldren] Autoteste da UI: OK");
        else Debug.LogError("[Eldren] Autoteste da UI falhou: " + string.Join("; ", fails));
        return fails.Count == 0;
    }
}
