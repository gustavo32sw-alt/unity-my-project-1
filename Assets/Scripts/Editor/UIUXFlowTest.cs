using Eldren.Combat;
using Eldren.Core;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eldren.Characters;
using Eldren.Quests;
using Eldren.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// Joga do menu principal às 5 missões regionais e grava Documentation/ui-flow-check.txt e capturas em Temp/ui-flow.
/// Os saves do jogador são guardados antes de entrar em Play e devolvidos ao sair, mesmo se o teste for interrompido.
[InitializeOnLoad]
public static class UIUXFlowTest
{
    const string Flag = "eldren.uiflow", Back = "eldren.uiflow.scene", Report = "Documentation/ui-flow-check.txt", Shots = "Temp/ui-flow";
    // fora de Temp/, que o Unity apaga ao fechar
    const string Kept = "Library/EldrenSavesGuardados";

    static string log = "";
    static bool failed;
    static InputSettings.BackgroundBehavior background;
    static InputSettings.EditorInputBehaviorInPlayMode editor;

    static UIUXFlowTest() => EditorApplication.playModeStateChanged += s =>
    {
        if (!SessionState.GetBool(Flag, false)) return;
        if (s == PlayModeStateChange.EnteredPlayMode)
        {
            Application.runInBackground = true;
            var host = new GameObject("Teste da UI").AddComponent<EnemyTag>();
            Object.DontDestroyOnLoad(host.gameObject);
            host.StartCoroutine(Safe());
        }
        else if (s == PlayModeStateChange.EnteredEditMode) // depois de OnApplicationQuit, que ainda grava o save do teste
        {
            SessionState.SetBool(Flag, false);
            RestoreSaves();
            string scene = SessionState.GetString(Back, "");
            if (scene != "") EditorSceneManager.OpenScene(scene);
        }
    };

    [MenuItem("Tools/MMORPG/UI & UX/5. Testar fluxo completo em Play")]
    public static void Begin()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        RestoreSaves(); // sobra de um teste que morreu com o editor
        Directory.CreateDirectory(Kept);
        foreach (var f in Directory.GetFiles(Application.persistentDataPath)) File.Copy(f, Path.Combine(Kept, Path.GetFileName(f)));
        SessionState.SetString(Back, UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
        SessionState.SetBool(Flag, true);
        File.WriteAllText(Report, "FALHA o teste não chegou ao fim\n");
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenuScene.unity");
        EditorApplication.ExecuteMenuItem("Window/General/Game"); // com a aba fechada as fotos nunca saem e o teste trava
        EditorApplication.EnterPlaymode();
    }

    static void RestoreSaves()
    {
        if (!Directory.Exists(Kept)) return;
        // tudo que está na pasta agora foi criado pelo teste; o que existia antes está em Kept
        foreach (var f in Directory.GetFiles(Application.persistentDataPath)) File.Delete(f);
        foreach (var f in Directory.GetFiles(Kept)) File.Copy(f, Path.Combine(Application.persistentDataPath, Path.GetFileName(f)));
        Directory.Delete(Kept, true);
    }

    static void Check(bool ok, string text)
    {
        failed |= !ok;
        log += (ok ? "OK    " : "FALHA ") + text + "\n";
    }

    static void OnLog(string text, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) Check(false, "console: " + text + "\n" + stack);
    }

    static IEnumerator Safe()
    {
        log = "";
        failed = false;
        Directory.CreateDirectory(Shots);
        var st = InputSystem.settings;
        background = st.backgroundBehavior;
        editor = st.editorInputBehaviorInPlayMode;
        st.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        st.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        if (!Keyboard.current.enabled) InputSystem.EnableDevice(Keyboard.current);
        Application.logMessageReceived += OnLog;
        try
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(Run());
            while (stack.Count > 0)
            {
                bool more;
                try { more = stack.Peek().MoveNext(); }
                catch (Exception e) { Check(false, "exceção: " + e); break; }
                if (!more) stack.Pop();
                else if (stack.Peek().Current is IEnumerator inner) stack.Push(inner);
                else yield return stack.Peek().Current;
            }
        }
        finally
        {
            Application.logMessageReceived -= OnLog;
            st.backgroundBehavior = background;
            st.editorInputBehaviorInPlayMode = editor;
            File.WriteAllText(Report, (failed ? "FALHA\n" : "OK\n") + log);
        }
        EditorApplication.ExitPlaymode();
    }

    // ---------- ações ----------

    static IEnumerator Wait(float seconds)
    {
        float until = Time.realtimeSinceStartup + seconds; // tempo real: o menu pausa o jogo
        while (Time.realtimeSinceStartup < until) yield return null;
    }

    static IEnumerator Until(Func<bool> done, float seconds, string what)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (!done() && Time.realtimeSinceStartup < until) yield return null;
        Check(done(), what);
    }

    static IEnumerator Press(Key key)
    {
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        yield return null;
        yield return null;
    }

    static IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes($"{Shots}/{name}.jpg", tex.EncodeToJPG(85));
        Object.Destroy(tex);
    }

    static bool Click(string name)
    {
        var b = Object.FindObjectsByType<Button>().FirstOrDefault(x => x.name == name && x.IsInteractable());
        Check(b, "botão " + name);
        if (b) b.onClick.Invoke();
        return b;
    }

    static IEnumerator Talk(string npc, bool confirm)
    {
        var ui = HudController.I.Dialogue;
        QuestGameBridge.FindNpc(npc).Interact();
        yield return null;
        yield return null;
        for (int i = 0; i < 24 && ui.IsOpen; i++)
        {
            bool choosing = Object.FindObjectsByType<Button>().Any(x => x.name == "Principal");
            if (choosing && confirm)
            {
                yield return Wait(0.7f);
                yield return Shot($"dialogo_{npc}_{QuestManager.I.TotalXp}");
                yield return Press(Key.F);
                confirm = false;
            }
            else yield return Press(Key.E);
        }
        Check(!ui.IsOpen, "diálogo fechou: " + npc);
        yield return Wait(0.3f);
    }

    static IEnumerator Go(Vector3 p)
    {
        Game.I.player.Teleport(p + Vector3.up * 0.3f + Vector3.back * 1.2f);
        yield return Wait(0.9f);
    }

    static IEnumerator Points(string id)
    {
        yield return Wait(0.4f);
        bool first = true;
        foreach (var p in Interactable.All.OfType<QuestPoint>().Where(x => x.targetId == id).ToList())
        {
            yield return Go(p.transform.position);
            if (p.type == ObjectiveType.ReachRegion) { Check(!p.Needed, "chegou em " + p.name); continue; }
            var current = Game.I.player.GetComponent<Interactor>().Current;
            Check(current == p, $"alvo de interação: {p.name} (atual: {(current ? current.label : "nenhum")})");
            if (first) yield return Shot("ponto_" + id);
            first = false;
            yield return Press(Key.E);
            yield return Wait(0.3f);
        }
    }

    static void Is(string quest, QuestStatus expected) =>
        Check(QuestManager.I.Status(quest) == expected, $"{quest} = {QuestManager.I.Status(quest)} (esperado {expected})");

    static bool WorldReady => Game.I && Game.I.Quests != null && QuestManager.I && HudController.I;

    // ---------- roteiro ----------

    static IEnumerator Run()
    {
        yield return Menus();
        yield return Quests();
        yield return InGameMenu();
        yield return Finish();
    }

    static IEnumerator Menus()
    {
        yield return Wait(1);
        yield return Shot("menu");
        foreach (var name in new[] { "Servidores", "Opções" })
        {
            Click(name);
            yield return Wait(0.5f);
            yield return Shot("menu_" + name);
        }
        Click("Novo Jogo");
        yield return Wait(0.5f);
        if (CharacterSaveService.HasSave) // com save existente, pede confirmação antes
        {
            yield return Shot("menu_confirmar");
            Click("Criar personagem");
        }
        yield return Until(() => Object.FindAnyObjectByType<CharacterCreationUI>(), 15, "abriu a criação");
        yield return Wait(1.5f);
        yield return Shot("criacao");
        var hero = Object.FindAnyObjectByType<Eldren.Combat.ClassWeapon>();
        Click("Arcanista");
        yield return Wait(1);
        Check(hero && hero.outfit.activeSelf && hero.staff.activeSelf && !hero.sword.activeSelf, "criação mostra o mago com o traje e o cajado");
        yield return Shot("criacao_mago");
        Click("Espadachim");
        yield return Wait(0.3f);
        Check(hero && !hero.outfit.activeSelf && !hero.sword.activeSelf && !hero.staff.activeSelf && !hero.knightArmor[0].activeSelf && hero.swordsman.All(p => p.activeSelf), "trocar de classe veste o Espadachim");
        yield return Shot("criacao_espadachim");
        Click("Cabelo");
        yield return Wait(1.5f);
        Click("Opção 3");
        Click("Cor 4");
        yield return Wait(0.3f);
        foreach (var s in Object.FindObjectsByType<UnityEngine.UI.Slider>()) if (s.name == "Slider altura") s.value = 1;
        Check(Looks(hero), "criação aplica altura e cor do cabelo");
        yield return Shot("criacao_cabelo");
        Click("Olhos");
        Click("Opção 4");
        yield return Wait(0.3f);
        yield return Shot("criacao_olhos");
        Click("Traje");
        Click("Opção 2");
        Click("Cor 6");
        Click("Guardião");
        yield return Wait(1.5f);
        yield return Shot("criacao_traje");
        var field = Object.FindAnyObjectByType<TMPro.TMP_InputField>();
        field.text = "a!";
        Click("Iniciar Jornada");
        yield return Wait(0.3f);
        yield return Shot("criacao_nome_invalido");
        Check(Object.FindAnyObjectByType<CharacterCreationUI>(), "nome inválido não inicia");
        field.text = "Aurora";
        Click("Iniciar Jornada");
        yield return Until(() => WorldReady, 40, "abriu o mundo");
        yield return Wait(2);
        yield return Shot("mundo");
        Check(Looks(Game.I.player.GetComponentInChildren<Eldren.Combat.ClassWeapon>()), "altura e cor do cabelo chegam ao jogo");
        Check(Game.I.PlayerHealth.max == 150 && PlayerStats.I.CharacterName == "Aurora", $"classe aplicada: HP {Game.I.PlayerHealth.max}, {PlayerStats.I.CharacterName}");
        Check(Game.I.Quests.State("Q01") == QuestState.Active && Game.I.Bag.Coins == 0, "jornada nova começa do zero");
    }

    /// Altura máxima e cabelo na cor 4, como escolhido na criação.
    static bool Looks(Eldren.Combat.ClassWeapon hero)
    {
        var block = new MaterialPropertyBlock();
        hero.outfit.GetComponent<Renderer>().GetPropertyBlock(block, 1);
        return Mathf.Approximately(hero.GetComponentInChildren<Animator>().transform.localScale.y, 1.07f)
            && block.GetColor("_BaseColor") == CharacterAppearanceApplier.Swatches[3];
    }

    static IEnumerator Quests()
    {
        yield return Talk("mira", true);
        Is("valebruma", QuestStatus.Active);
        yield return Shot("rastreador");
        yield return Talk("borin", false);
        foreach (var id in new[] { "mercadores", "estalagem", "moleiro" }) yield return Points(id);
        Is("valebruma", QuestStatus.ReadyToTurnIn);
        yield return Shot("placa_moleiro");
        yield return Talk("mira", true);
        Is("valebruma", QuestStatus.Completed);
        Check(Game.I.Bag.Coins == 15 && QuestManager.I.TotalXp == 60, $"recompensa: ouro {Game.I.Bag.Coins}, XP {QuestManager.I.TotalXp}");

        yield return Talk("mira", true);
        Is("mercado", QuestStatus.Active);
        yield return Points("rumor");
        Is("mercado", QuestStatus.ReadyToTurnIn);
        yield return Talk("mira", true);
        Is("mercado", QuestStatus.Completed);

        yield return Talk("lyra", true);
        Is("floresta", QuestStatus.Active);
        var foes = Enemy.All.OrderBy(e => e.TryGetComponent<EnemyTag>(out var t) && t.targetId == "guardiao_musgo" ? 0 : 1).Take(3).ToList();
        yield return Go(foes[0].transform.position);
        yield return Shot("guardiao");
        foreach (var e in foes)
        {
            e.GetComponent<Health>().Damage(9999);
            yield return Wait(0.2f);
        }
        Is("floresta", QuestStatus.ReadyToTurnIn);
        yield return Talk("lyra", true);

        yield return Talk("borin", true);
        Is("mina", QuestStatus.Active);
        yield return Points("cristal_gelo");
        Is("mina", QuestStatus.ReadyToTurnIn);
        yield return Talk("borin", true);

        yield return Talk("eldric", true);
        Is("ruinas", QuestStatus.Active);
        yield return Points("entrada_ruinas");
        yield return Points("runa");
        Is("ruinas", QuestStatus.ReadyToTurnIn);
    }

    static IEnumerator InGameMenu()
    {
        yield return Press(Key.Tab);
        Check(HudController.I.Blocking && Cursor.lockState == CursorLockMode.None && Time.timeScale == 0, "Tab abre, solta o cursor e pausa");
        foreach (var tab in new[] { "Personagem", "Missões", "Mapa", "Inventário", "Habilidades", "Configurações" })
        {
            Click(tab);
            yield return Wait(0.45f);
            yield return Shot("aba_" + tab);
        }
        Graphics();
        OneWeapon("guardiao");
        var wardrobe = Game.I.player.GetComponent<ClassWeapon>();
        wardrobe.Dress("espadachim");
        Check(wardrobe.swordsman.All(p => p.activeInHierarchy) && !wardrobe.shield.activeInHierarchy && !wardrobe.sword.activeInHierarchy && wardrobe.knightArmor.All(p => !p.activeInHierarchy), "Espadachim sai da armadura e do escudo");
        wardrobe.Dress("guardiao");
        yield return Press(Key.Escape);
        yield return Wait(0.4f);
        Check(!HudController.I.Blocking && Time.timeScale == 1, "Esc fecha e devolve o controle");
        yield return Press(Key.J);
        Check(HudController.I.Blocking, "J abre as missões");
        yield return Press(Key.J);
        yield return Wait(0.3f);
        Check(!HudController.I.Blocking, "J fecha as missões");
    }

    /// Com a aba Configurações aberta: cada linha muda o que promete e a sombra ajustada não vaza para o preset.
    static void Graphics()
    {
        var keys = new[] { "gfx.preset", "gfx.shadows", "gfx.bloom", "gfx.ssao", "gfx.vsync", "gfx.fps" };
        var before = keys.Where(PlayerPrefs.HasKey).ToDictionary(k => k, k => PlayerPrefs.GetInt(k));
        UniversalRenderPipelineAsset Urp() => (UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
        try
        {
            for (int i = 0; i < GraphicsQualityManager.Presets.Length; i++)
            {
                GraphicsQualityManager.CurrentPreset = i;
                var p = GraphicsQualityManager.Presets[i];
                Check(QualitySettings.GetQualityLevel() == i && Urp().shadowDistance == p.shadowDistance && Urp().msaaSampleCount == p.msaa
                      && GraphicsQualityManager.Bloom == p.bloom && GraphicsQualityManager.Ssao == p.ssao, "preset " + p.name);
            }
            GraphicsQualityManager.CurrentPreset = 1;
            var panel = Object.FindAnyObjectByType<OptionsPanelUI>().transform;
            void Next(string row) => panel.Find(row + "/Próximo").GetComponent<Button>().onClick.Invoke();
            Next("Qualidade gráfica");
            Check(GraphicsQualityManager.CurrentPreset == 2, "seta da qualidade vai de Médio a Alto");
            Next("Sombras");
            Check(QualitySettings.GetQualityLevel() == 2 && Urp().shadowDistance == 120, "sombra Ultra no preset Alto");
            GraphicsQualityManager.Shadows = 0;
            Check(Urp().shadowDistance == 0, "sombras desligadas");
            Next("Bloom");
            var volume = Object.FindObjectsByType<Volume>().First(v => v.isGlobal);
            Check(volume.profile.TryGet(out Bloom bloom) && !bloom.active && volume.sharedProfile.TryGet(out Bloom asset) && asset.active, "bloom desliga na cena e não no asset");
            Next("Oclusão (SSAO)");
            Check(!GraphicsQualityManager.Ssao, "SSAO desliga");
            Next("VSync");
            Next("VSync");
            GraphicsQualityManager.VSync = false;
            GraphicsQualityManager.FpsLimit = 60;
            Check(QualitySettings.vSyncCount == 0 && Application.targetFrameRate == 60, "limite de 60 FPS sem VSync");
            GraphicsQualityManager.CurrentPreset = 2;
            Check(Urp().shadowDistance == 90 && GraphicsQualityManager.Bloom && GraphicsQualityManager.Ssao, "trocar o preset descarta os ajustes finos");
        }
        finally
        {
            foreach (var k in keys) PlayerPrefs.DeleteKey(k);
            foreach (var kv in before) PlayerPrefs.SetInt(kv.Key, kv.Value);
            if (!before.ContainsKey("gfx.preset")) QualitySettings.SetQualityLevel(2, true);
            GraphicsQualityManager.Apply();
        }
    }

    static void OneWeapon(string classId)
    {
        var weapon = Game.I.player.GetComponent<ClassWeapon>();
        bool mage = classId == "arcanista", swordsman = classId == "espadachim";
        Check(PlayerStats.I.Class.classId == classId && weapon.staff.activeInHierarchy == mage && weapon.sword.activeInHierarchy == (!mage && !swordsman)
              && weapon.swordsman.All(p => p.activeInHierarchy == swordsman)
              && weapon.staff.transform.parent.name == "RightHand", "uma arma só, na mão: " + classId);
        Check(weapon.shield.activeInHierarchy == (!mage && !swordsman), "escudo só com a armadura");
        Check(Object.FindAnyObjectByType<SkillBar>().skills[0].displayName == (mage ? "Cristal Arcano" : "Corte de Espada"), "tecla 1 mostra o ataque da classe");
    }

    static IEnumerator Finish()
    {
        yield return Talk("eldric", true);
        Is("ruinas", QuestStatus.Completed);
        yield return Wait(0.3f);
        Check(QuestManager.I.TotalXp == 730 && PlayerStats.I.Level == 4, $"XP {QuestManager.I.TotalXp}, nível {PlayerStats.I.Level}");

        var bar = Object.FindAnyObjectByType<SkillBar>();
        Game.I.PlayerHealth.Restore(50);
        float mana = PlayerStats.I.Mana;
        yield return Press(Key.Digit3);
        Check(bar.Remaining(2) > 0 && Game.I.PlayerHealth.Current >= 85 && PlayerStats.I.Mana < mana, $"tecla 3 cura e entra em recarga: vida {Game.I.PlayerHealth.Current:0}");
        Check(!bar.Use(1) && bar.Remaining(1) == 0, "escudo é só do mago e não gasta nada");
        Check(!bar.Use(3) && bar.Remaining(3) == 0, "raio de cristal é só do mago e não gasta nada");
        yield return Wait(1);
        yield return Shot("recarga");

        Game.I.Save();
        SceneFader.Load(SceneFader.MainMenu);
        yield return Until(() => Object.FindAnyObjectByType<MainMenuUI>(), 20, "voltou ao menu");
        yield return Wait(1);
        var mage = CharacterSaveService.Load(); // volta como Arcanista para ver o cajado
        mage.classId = "arcanista";
        File.WriteAllText(Path.Combine(Application.persistentDataPath, "personagem.json"), JsonUtility.ToJson(mage, true));
        Click("Continuar");
        yield return Until(() => WorldReady, 40, "Continuar abre o mundo");
        yield return Wait(1);
        Is("ruinas", QuestStatus.Completed);
        Check(QuestManager.I.TotalXp == 730 && PlayerStats.I.CharacterName == "Aurora", "Continuar recupera missões, XP e personagem");
        OneWeapon("arcanista");
        yield return Shot("arcanista");
        // de lado, na vila: a pose de cada magia
        foreach (var (state, frames) in new[] { ("Attack", 4), ("Heavy", 5), ("Guard", 1) })
        {
            var hero = Game.I.player.GetComponentInChildren<Animator>();
            var cam = Camera.main;
            cam.GetComponent<ThirdPersonCamera>().enabled = false;
            var at = Game.I.player.transform.position + Vector3.up * 1.1f;
            cam.transform.position = at + Game.I.player.transform.right * 3.4f + Game.I.player.transform.forward * 1.6f + Vector3.up * 0.4f;
            cam.transform.LookAt(at + Game.I.player.transform.forward * 0.4f);
            var combat = Game.I.player.GetComponent<PlayerCombat>();
            var tip = combat.Staff.castPoint;
            if (state == "Attack") combat.Attack();
            else if (state == "Heavy") combat.Bolt(0, 1);
            else combat.Shield();
            float reach = -9;
            for (int i = 0; i < frames; i++)
            {
                for (float end = Time.time + 0.12f; Time.time < end;)
                {
                    yield return new WaitForEndOfFrame(); // depois de LateUpdate, como na tela
                    reach = Mathf.Max(reach, Vector3.Dot(tip.position - hero.GetBoneTransform(HumanBodyBones.RightHand).position, Game.I.player.transform.forward));
                }
                yield return Shot($"pose_{state}_{i}");
            }
            if (state != "Guard") Check(reach > 0.5f, $"o cristal vai à frente da mão em {state}: {reach:0.00} m");
            yield return Wait(1.7f);
        }
        yield return Magic();
        yield return Creatures();
    }

    /// Olha do jogador para o alvo; a câmera do jogo só obedece ao mouse, então fica desligada no teste.
    static void Look(Vector3 at, float distance)
    {
        var cam = Camera.main.GetComponent<ThirdPersonCamera>();
        cam.enabled = false;
        var me = Game.I.player.transform.position + Vector3.up * 1.6f;
        var dir = (at - me).normalized;
        cam.transform.SetPositionAndRotation(me - dir * distance + Vector3.up * 0.8f + Vector3.Cross(Vector3.up, dir) * 1.2f, Quaternion.identity);
        cam.transform.LookAt(at);
    }

    static IEnumerator Magic()
    {
        var combat = Game.I.player.GetComponent<PlayerCombat>();
        var bar = Object.FindAnyObjectByType<SkillBar>();
        Check(combat.Staff.GetComponentsInChildren<SimpleVFXSpinner>().Length == 2, "anéis do cajado giram");
        var wolf = Enemy.All.First(e => e.name == "Lobo_Branco_Lider");
        Check(Mathf.Abs(wolf.transform.position.y - wolf.GetComponent<UnityEngine.AI.NavMeshAgent>().nextPosition.y) < 0.2f, "lobo líder pisa no chão");
        Game.I.PlayerHealth.Invulnerable = false;
        // em volta do lobo, um lugar sem pedra nem árvore no caminho do cristal
        var clear = Enumerable.Range(0, 12).Select(i => wolf.transform.position + Quaternion.Euler(0, i * 30, 0) * wolf.transform.forward * 9)
            .FirstOrDefault(p => !Physics.SphereCast(p + Vector3.up * 1.2f, 0.5f, wolf.transform.position - p, out var wall, 9) || wall.collider.GetComponentInParent<Health>());
        Game.I.player.Teleport(clear + Vector3.up * 0.3f);
        yield return Wait(0.3f);
        Check(!wolf.GetComponent<Enemy>().Hunting, "líder não vem antes dos menores");

        float Pack() => Enemy.All.Where(e => e.name.StartsWith("Lobo_")).Sum(e => e.GetComponent<Health>().Current); // outro lobo pode entrar na frente
        Look(wolf.transform.position + Vector3.up * 0.6f, 3.5f);
        float before = Pack();
        combat.Attack();
        var anim = Game.I.player.GetComponentInChildren<Animator>();
        bool Playing(string clip) => anim.GetCurrentAnimatorClipInfo(0).Concat(anim.GetNextAnimatorClipInfo(0)).Any(c => c.clip.name.StartsWith(clip));
        yield return Wait(0.15f);
        Check(Playing("Mage_Spearman_Attack1") && !Playing("Sword"), "mago ataca com o cajado, sem golpe de espada");
        yield return Until(() => Object.FindAnyObjectByType<MageBoltProjectile>(), 1, "ataque do mago dispara o cristal");
        yield return Shot("magia_ataque");
        yield return Wait(0.7f);
        Check(Mathf.Approximately(before - Pack(), combat.AttackDamage), $"cristal acerta a matilha: {before - Pack():0} de dano");

        yield return Wait(0.3f);
        Look(wolf.transform.position + Vector3.up * 0.6f, 3.5f);
        before = Pack();
        Check(bar.Use(3) && bar.Remaining(3) > 0, "tecla 4 lança o Raio de Cristal");
        yield return Wait(0.15f);
        Check(Playing("Mage_Hammer_Attack1"), "raio tem animação própria");
        yield return Until(() => Object.FindAnyObjectByType<MageBoltProjectile>(), 1, "raio sai do cajado");
        yield return Shot("magia_raio");
        yield return Until(() => GameObject.Find("VFX_Mage_CrystalEruption(Clone)"), 1.5f, "cristais brotam sob o alvo");
        yield return Wait(0.3f);
        yield return Shot("magia_cristais");
        Check(before - Pack() >= 60, $"raio acerta a matilha: {before - Pack():0} de dano");

        Check(bar.Use(1) && Game.I.PlayerHealth.Invulnerable, "tecla 2 ergue o escudo");
        var trace = "";
        for (float end = Time.time + 0.5f; Time.time < end;)
        {
            yield return null;
            var names = string.Join("+", anim.GetCurrentAnimatorClipInfo(0).Concat(anim.GetNextAnimatorClipInfo(0)).Select(c => c.clip.name.Replace("Mage_", "")));
            var line = $"{names}/v{anim.GetFloat("Speed"):0.0}/g{(anim.GetBool("Grounded") ? 1 : 0)}; ";
            if (!trace.EndsWith(line)) trace += line;
        }
        Directory.CreateDirectory("Temp/mago"); // o Unity limpa a Temp ao fechar
        File.WriteAllText("Temp/mago/guarda.txt", trace);
        Check(Playing("Mage_Hammer_Idle"), $"escudo tem pose de guarda (tocando {string.Join("+", anim.GetCurrentAnimatorClipInfo(0).Concat(anim.GetNextAnimatorClipInfo(0)).Select(c => c.clip.name))}, andar {anim.GetFloat("Speed"):0.00})");
        yield return Shot("magia_escudo");
        yield return Wait(1.5f);
        Check(!Game.I.PlayerHealth.Invulnerable, "escudo acaba");
    }

    static IEnumerator Creatures()
    {
        // os três lobos caçam de verdade: correm, e o bote tira vida
        var pack = Enemy.All.Where(e => e.name.StartsWith("Lobo_")).ToList();
        Check(pack.Count == 3 && pack.All(e => e.OnNavMesh), $"matilha no NavMesh: {pack.Count(e => e.OnNavMesh)}/3");
        var leader = pack.First(e => e.name == "Lobo_Branco_Lider");
        Check(leader.transform.localScale.x > 1.2f && leader.after.Length == 2, "líder é maior e espera os dois menores");
        Check(pack.All(e => e.Bar && e.Bar.Visible), "cada lobo tem a própria barra de vida");
        var small = leader.after[0];
        yield return Wait(0.2f);
        float others = leader.Bar.Fill, mine = small.Bar.Fill;
        small.GetComponent<Health>().Damage(10);
        yield return Wait(0.2f);
        Check(small.Bar.Fill < mine && Mathf.Approximately(leader.Bar.Fill, others), $"vida separada: menor {mine:0.00} -> {small.Bar.Fill:0.00}, líder {others:0.00} -> {leader.Bar.Fill:0.00}");
        yield return Shot("lobos_barras");
        // foco no inimigo: a câmera gira até ele e solta no segundo clique
        var focus = Camera.main.GetComponent<ThirdPersonCamera>();
        focus.enabled = true; // as fotos acima usam a câmera parada
        focus.ToggleLock();
        yield return Wait(0.9f);
        Check(focus.Locked, "clique do scroll foca um inimigo");
        if (focus.Locked)
        {
            float off = Mathf.Abs(Camera.main.WorldToViewportPoint(focus.LockedPoint).x - 0.5f);
            Check(off < 0.08f, $"câmera centraliza o inimigo focado (desvio {off:0.00})");
            yield return Shot("foco_inimigo");
            focus.ToggleLock();
        }
        Check(!focus.Locked, "segundo clique solta o foco");
        Game.I.PlayerHealth.Restore(Game.I.PlayerHealth.max);
        // longe o bastante para terem de correr
        var away = pack[0].transform.position + Vector3.ProjectOnPlane(Game.I.player.transform.position - pack[0].transform.position, Vector3.up).normalized * 8;
        if (UnityEngine.AI.NavMesh.SamplePosition(away, out var spot, 4, UnityEngine.AI.NavMesh.AllAreas)) Game.I.player.Teleport(spot.position + Vector3.up * 0.2f);
        bool ran = false, bit = false;
        float life = Game.I.PlayerHealth.Current, lowest = life;
        for (float end = Time.time + 12; Time.time < end && !(ran && bit && lowest < life);)
        {
            // cura a cada mordida: parado, o jogador morreria e voltaria à vila no meio da medição
            lowest = Mathf.Min(lowest, Game.I.PlayerHealth.Current);
            if (Game.I.PlayerHealth.Current < life) Game.I.PlayerHealth.Restore(life);
            foreach (var e in pack)
            {
                var state = e.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0);
                ran |= state.IsName("Run");
                if (state.IsName("Attack") && state.normalizedTime > 0.45f && !bit) { bit = true; Look(e.transform.position + Vector3.up * 0.5f, 4); yield return Shot("lobo_bote"); }
            }
            yield return null;
        }
        Check(ran && bit && lowest < life, $"lobos correm e mordem: correu={ran}, bote={bit}, vida {life:0} -> {lowest:0}");
        foreach (var e in pack) e.GetComponent<Health>().Damage(9999);
        yield return Wait(1.6f);
        Look(pack[0].transform.position, 4);
        Check(pack.All(e => e.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Dead")), "lobos tombam ao morrer");
        yield return Shot("lobo_morto");

        var boss = Object.FindAnyObjectByType<TreeGuardian>();
        var anim = boss.GetComponentInChildren<Animator>();
        var hp = boss.GetComponent<Health>();
        bool In(string state) => anim.GetCurrentAnimatorStateInfo(0).IsName(state);
        Game.I.player.Teleport(boss.transform.position + boss.transform.forward * 9 + Vector3.up * 0.5f);
        Game.I.PlayerHealth.Restore(Game.I.PlayerHealth.max);
        yield return Wait(1);
        Look(boss.transform.position + Vector3.up * 3.5f, 4);
        yield return Shot("tharok_dormindo");
        Check(In("Idle") && hp.Current == hp.max, "Tharok dorme até ser ferido");
        Game.I.player.GetComponent<PlayerCombat>().Attack();
        yield return Wait(1);
        Check(hp.Current < hp.max, $"cristal acerta Tharok: {hp.Current:0}/{hp.max:0}");
        yield return Until(() => In("Attack"), 10, "Tharok anda até o jogador e ataca");
        life = Game.I.PlayerHealth.Current;
        yield return Wait(0.8f);
        Look(boss.transform.position + Vector3.up * 3, 5);
        yield return Shot("tharok_ergue");
        yield return Wait(0.5f);
        yield return Shot("tharok_golpe");
        Check(Game.I.PlayerHealth.Current < life, $"golpe de Tharok: vida {life:0} -> {Game.I.PlayerHealth.Current:0}");
        Check(Mathf.Abs(boss.transform.position.y - Terrain.activeTerrain.SampleHeight(boss.transform.position) - Terrain.activeTerrain.transform.position.y) < 0.4f, "Tharok pisa no chão");
        hp.Damage(9999);
        yield return Wait(3.2f);
        Check(In("Dead"), "Tharok cai de joelhos");
        yield return Shot("tharok_caido");
    }
}
