using System.Linq;
using Eldren.Quests;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

/// Criaturas da floresta no lugar dos bonecos inimigos, e as runas e anéis que elas derrubam.
public static class ForestContent
{
    const string Models = "Assets/_Game/Models/Forest/", Items = "Assets/_Game/Data/Items/";

    // id (igual ao modelo), nome, descrição, ataque, vida, mana, velocidade
    static readonly (string id, string name, string text, float attack, float health, float mana, float speed)[] Gear =
    {
        ("runa_fogo", "Runa de Fogo", "Brasa presa em bronze. O golpe sai mais quente.", 4, 0, 0, 0),
        ("runa_vento", "Runa de Vento", "Leve como folha. Os passos também ficam.", 0, 0, 0, 0.8f),
        ("runa_gelo", "Runa de Gelo", "Fria e calma. Ajuda a concentrar a magia.", 0, 0, 25, 0),
        ("runa_mare", "Runa da Maré", "Vai e volta, como o fôlego.", 0, 15, 15, 0),
        ("runa_sombra", "Runa da Sombra", "Quem a carrega chega sem ser visto.", 3, 0, 0, 0.3f),
        ("runa_natureza", "Runa da Natureza", "Ainda está brotando.", 0, 30, 0, 0),
        ("runa_guarda", "Runa da Guarda", "Pesada e firme como um escudo.", 0, 45, 0, 0),
        ("runa_ruptura", "Runa da Ruptura", "Rachada ao meio, e ainda assim corta.", 6, 0, 0, 0),
        ("anel_0", "Anel da Folha", "Bronze com uma pedra verde.", 0, 20, 0, 0),
        ("anel_1", "Anel do Crepúsculo", "Metal escurecido com uma pedra azul.", 0, 0, 20, 0),
        ("anel_2", "Anel da Brasa", "Ferro escuro que continua morno.", 3, 0, 0, 0),
        ("anel_3", "Anel de Âmbar", "Ferro bruto com âmbar antigo.", 0, 35, 0, 0),
        ("anel_4", "Anel de Safira", "Prata trabalhada com uma safira.", 0, 0, 30, 0),
        ("anel_5", "Anel da Lanterna", "A pedra laranja acende no escuro.", 2, 0, 10, 0),
        ("anel_6", "Anel de Prata", "Simples e leve.", 0, 0, 0, 0.4f),
        ("anel_7", "Anel do Cristal", "Um cristal azul em garras de prata.", 2, 15, 0, 0),
    };

    // modelo, nome, altura, raio
    static readonly (string model, string name, float height, float radius)[] Mobs =
    {
        ("mob_bolota", "Duende Bolota", 1.35f, 0.4f), ("mob_galho", "Cervo Silvestre", 1.9f, 0.5f), ("mob_musgoso", "Xamã Musgoso", 1.75f, 0.55f),
        ("mob_bolota", "Duende Bolota", 1.35f, 0.4f), ("mob_galho", "Cervo Silvestre", 1.9f, 0.5f), ("mob_cogumelao", "Toco Cogumelo", 1.8f, 0.75f),
    };

    [MenuItem("Tools/MMORPG/Instalar criaturas, runas e anéis")]
    public static void Install()
    {
        var game = Object.FindAnyObjectByType<Game>(FindObjectsInactive.Include);
        if (!game) { Debug.LogError("Abra a cena Eldren_Overworld."); return; }
        Apply(game);
        EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
        AssetDatabase.SaveAssets();
    }

    public static void Apply(Game game)
    {
        var made = Gear.Select(Item).ToArray();
        game.items = game.items.Where(i => i && made.All(m => m.id != i.id)).Concat(made).ToArray();
        EditorUtility.SetDirty(game);

        var enemies = Object.FindObjectsByType<Enemy>(FindObjectsInactive.Include)
            .Where(e => e.gameObject.scene == game.gameObject.scene && e.transform.parent && e.transform.parent.name == "Inimigos")
            .OrderBy(e => e.transform.GetSiblingIndex()).ToArray();
        var controller = Controller();
        var mat = Material("Mat_Mobs_Toon", "mobs");
        for (int i = 0; i < enemies.Length; i++) Dress(enemies[i], Mobs[i % Mobs.Length], mat, controller, made.Select(m => m.id).ToArray());
        Debug.Log($"[Eldren] {made.Length} runas e anéis; {enemies.Length} criaturas.");
    }

    static ItemDef Item((string id, string name, string text, float attack, float health, float mana, float speed) g)
    {
        var icon = Models + "Icons/" + g.id + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(icon);
        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        var path = Items + g.id + ".asset";
        var item = AssetDatabase.LoadAssetAtPath<ItemDef>(path);
        if (!item) AssetDatabase.CreateAsset(item = ScriptableObject.CreateInstance<ItemDef>(), path);
        item.id = g.id;
        item.displayName = g.name;
        item.description = g.text;
        item.slot = g.id.StartsWith("runa") ? ItemDef.Slot.Runa : ItemDef.Slot.Anel;
        (item.attack, item.health, item.mana, item.speed) = (g.attack, g.health, g.mana, g.speed);
        item.icon = AssetDatabase.LoadAssetAtPath<Sprite>(icon);
        EditorUtility.SetDirty(item);
        return item;
    }

    static Material Material(string name, string texture)
    {
        var path = Models + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat) return mat;
        AssetDatabase.CopyAsset("Assets/_Game/Models/Equipment/Mat_Equipamentos_Toon.mat", path);
        mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        foreach (var slot in mat.GetTexturePropertyNames())
            if (mat.GetTexture(slot)) mat.SetTexture(slot, null);
        mat.SetColor("_EmissionColor", Color.black);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_SpecularIntensity", 0);
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Models + texture + ".png"));
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void Dress(Enemy enemy, (string model, string name, float height, float radius) mob, Material mat, AnimatorController controller, string[] loot)
    {
        var root = enemy.transform;
        foreach (var child in root.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
        foreach (var anim in enemy.GetComponents<Animator>()) Object.DestroyImmediate(anim);
        root.localScale = Vector3.one;
        root.name = mob.name;

        // o Animator fica em "Corpo" e as animações mexem em "Modelo": o agente continua dono da posição
        var body = new GameObject("Corpo").transform;
        body.SetParent(root, false);
        body.gameObject.AddComponent<Animator>().runtimeAnimatorController = controller;
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Models + mob.model + ".obj"));
        var shape = new GameObject("Modelo").transform;
        shape.SetParent(body, false);
        foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
        {
            var part = new GameObject("Malha");
            part.transform.SetParent(shape, false);
            part.layer = enemy.gameObject.layer;
            part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }
        Object.DestroyImmediate(model);

        var col = enemy.GetComponent<CapsuleCollider>();
        col.radius = mob.radius;
        col.height = mob.height;
        col.center = Vector3.up * (mob.height / 2);
        var agent = enemy.GetComponent<NavMeshAgent>();
        agent.radius = mob.radius;
        agent.height = mob.height;
        if (!enemy.TryGetComponent<EnemyTag>(out var tag)) tag = enemy.gameObject.AddComponent<EnemyTag>();
        tag.displayName = mob.name; // o targetId das missões continua o mesmo
        enemy.loot = loot;
        enemy.lootChance = mob.radius > 0.5f ? 0.6f : 0.3f; // os grandes largam mais
        EditorUtility.SetDirty(enemy);
        EditorUtility.SetDirty(tag);
    }

    // ---------- animação sem esqueleto: o corpo inteiro balança, avança e tomba ----------

    static AnimatorController Controller()
    {
        var path = Models + "Criatura.controller";
        var made = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (made) return made;
        made = AnimatorController.CreateAnimatorControllerAtPath(path);
        var states = made.layers[0].stateMachine;
        void State(string name, bool loop, params (float t, float y, float z, float pitch, float roll, float squash)[] keys)
        {
            var clip = new AnimationClip { name = name };
            void Curve(string property, System.Func<int, float> value) =>
                clip.SetCurve("Modelo", typeof(Transform), property, new AnimationCurve(keys.Select((k, i) => new Keyframe(k.t, value(i))).ToArray()));
            Curve("localPosition.x", i => 0);
            Curve("localPosition.y", i => keys[i].y);
            Curve("localPosition.z", i => keys[i].z);
            Curve("localEulerAnglesRaw.x", i => keys[i].pitch);
            Curve("localEulerAnglesRaw.y", i => 0);
            Curve("localEulerAnglesRaw.z", i => keys[i].roll);
            Curve("localScale.x", i => 1 - keys[i].squash / 2);
            Curve("localScale.y", i => 1 + keys[i].squash);
            Curve("localScale.z", i => 1 - keys[i].squash / 2);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.AddObjectToAsset(clip, made);
            states.AddState(name).motion = clip;
        }
        State("Idle", true, (0, 0, 0, 0, 0, 0), (1.1f, 0, 0, 0, 0, 0.035f), (2.2f, 0, 0, 0, 0, 0));
        State("Walk", true, (0, 0, 0, 3, 6, 0), (0.18f, 0.08f, 0, 3, 0, 0.02f), (0.36f, 0, 0, 3, -6, 0), (0.54f, 0.08f, 0, 3, 0, 0.02f), (0.72f, 0, 0, 3, 6, 0));
        State("Run", true, (0, 0, 0, 10, 8, -0.03f), (0.11f, 0.17f, 0, 12, 0, 0.04f), (0.22f, 0, 0, 10, -8, -0.03f), (0.33f, 0.17f, 0, 12, 0, 0.04f), (0.44f, 0, 0, 10, 8, -0.03f));
        // o golpe acerta aos 0,7 s, o mesmo preparo de Enemy.windup
        State("Attack", false, (0, 0, 0, 0, 0, 0), (0.55f, 0.05f, -0.25f, -18, 0, -0.08f), (0.7f, 0.1f, 0.6f, 28, 0, 0.1f), (0.95f, 0, 0.45f, 18, 0, 0), (1.3f, 0, 0, 0, 0, 0));
        State("Dead", false, (0, 0, 0, 0, 0, 0), (0.25f, 0.2f, -0.1f, -20, 0, 0.05f), (0.7f, 0.25f, -0.35f, -88, 0, 0), (0.9f, 0.22f, -0.35f, -84, 0, 0), (1.1f, 0.25f, -0.35f, -88, 0, 0));
        states.defaultState = states.states.First(s => s.state.name == "Idle").state;
        return made;
    }
}
