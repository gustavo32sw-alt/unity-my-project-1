using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// Entra em Play, anda, corre e pula com teclado simulado e grava Documentation/play-check.txt.
[InitializeOnLoad]
public static class PlayTest
{
    const string Flag = "eldren.playtest", Quests = "eldren.playtest.quests";
    static string Report => SessionState.GetBool(Quests, false) ? "Documentation/quest-check.txt" : "Documentation/play-check.txt";
    static string log;
    static bool failed;
    static InputSettings.BackgroundBehavior background;
    static InputSettings.EditorInputBehaviorInPlayMode editor;

    static void Restore()
    {
        InputSystem.settings.backgroundBehavior = background;
        InputSystem.settings.editorInputBehaviorInPlayMode = editor;
    }

    static PlayTest() => EditorApplication.playModeStateChanged += s =>
    {
        if (!SessionState.GetBool(Flag, false)) return;
        if (s == PlayModeStateChange.EnteredPlayMode)
        {
            Application.runInBackground = true;
            var pc = Object.FindAnyObjectByType<PlayerController>();
            pc.StartCoroutine(Run(pc));
        }
        else if (s == PlayModeStateChange.ExitingPlayMode)
        {
            SessionState.SetBool(Flag, false);
            if (log == null) return;
            Restore();
            File.WriteAllText(Report, "FALHA o Play foi interrompido antes do fim\n" + log);
        }
    };

    [MenuItem("Eldren/Testar jogador em Play")]
    static void BeginMovement() => Begin(false);

    [MenuItem("Eldren/Testar missões Q01–Q05 em Play")]
    static void BeginQuests() => Begin(true);

    static void Begin(bool quests)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        SessionState.SetBool(Quests, quests);
        SessionState.SetBool(Flag, true);
        EditorApplication.EnterPlaymode();
    }

    public static string InputState => $"teclado ligado={Keyboard.current.enabled}, W={Keyboard.current.wKey.isPressed}, foco={Application.isFocused}, tempo x{Time.timeScale}";

    static IEnumerator Run(PlayerController pc)
    {
        log = "";
        failed = false;
        var st = InputSystem.settings;
        background = st.backgroundBehavior;
        editor = st.editorInputBehaviorInPlayMode;
        st.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        st.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        // sem foco no editor, o teclado pode já estar desligado quando a opção acima muda
        if (!Keyboard.current.enabled) InputSystem.EnableDevice(Keyboard.current);

        yield return new WaitForSeconds(1);
        log += $"      entrada: {InputState}\n";
        if (SessionState.GetBool(Quests, false))
            yield return pc.StartCoroutine(QuestTest.Run(pc, (ok, text) => { failed |= !ok; log += (ok ? "OK    " : "FALHA ") + text + "\n"; }));
        else yield return pc.StartCoroutine(Movement(pc));

        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        Restore();
        File.WriteAllText(Report, (failed ? "FALHA\n" : "OK\n") + log);
        log = null;
        EditorApplication.ExitPlaymode();
    }

    static IEnumerator Movement(PlayerController pc)
    {
        // save próprio, para partir do início sem tocar no do jogador
        SaveSystem.Delete("teste");
        Game.I.Load("teste");
        yield return pc.StartCoroutine(Phase(pc, "parado", 1.5f, 0, "Idle"));
        yield return pc.StartCoroutine(Phase(pc, "andar", 3, pc.walkSpeed, "Walk", Key.W));
        yield return pc.StartCoroutine(Phase(pc, "correr", 3, pc.runSpeed, "Walk", Key.W, Key.LeftShift));
        yield return pc.StartCoroutine(Phase(pc, "pular", 0.35f, 0, "Air", Key.Space));
        yield return new WaitForSeconds(1);
        yield return pc.StartCoroutine(Phase(pc, "aterrissar", 0.5f, 0, "Idle"));
        foreach (var (name, x, z) in new[] { ("vila", 0f, -20f), ("mercado", -95f, -80f), ("floresta", 135f, 185f), ("mina", 245f, 222f), ("ruínas", -120f, 272f) })
            yield return pc.StartCoroutine(Region(pc, name, x, z));
    }

    /// Mede o desempenho parado em cada região.
    static IEnumerator Region(PlayerController pc, string name, float x, float z)
    {
        var body = pc.GetComponent<CharacterController>();
        body.enabled = false;
        var ground = Terrain.activeTerrain;
        pc.transform.position = new Vector3(x, ground.SampleHeight(new Vector3(x, 0, z)) + ground.transform.position.y + 0.2f, z);
        body.enabled = true;
        yield return new WaitForSeconds(0.8f); // carga de texturas e sombras fica fora da conta
        ScreenShot("regiao_" + name, pc.transform.position);
        yield return null;
        var times = new System.Collections.Generic.List<float>();
        for (float t = 0; t < 2; t += Time.unscaledDeltaTime) { yield return null; times.Add(Time.unscaledDeltaTime); }
        times.Sort();
        log += $"      {name}: {1 / times[times.Count / 2]:0} fps na mediana, {1 / times[times.Count * 95 / 100]:0} nos 5% piores\n";
    }

    static IEnumerator Phase(PlayerController pc, string name, float seconds, float speed, string state, params Key[] keys)
    {
        var anim = pc.GetComponentInChildren<Animator>();
        var from = pc.transform.position;
        float start = Time.time;
        int frame = Time.frameCount;
        bool shot = false;
        float lowest = 9;
        while (Time.time - start < seconds)
        {
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys));
            yield return new WaitForEndOfFrame();
            foreach (var foot in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
                lowest = Mathf.Min(lowest, anim.GetBoneTransform(foot).position.y - pc.transform.position.y);
            if (!shot && Time.time - start > seconds * 0.7f)
            {
                shot = true;
                ScreenShot(name, pc.transform.position);
            }
        }
        var moved = pc.transform.position - from;
        moved.y = 0;
        float measured = moved.magnitude / (Time.time - start);
        bool inState = anim.GetCurrentAnimatorStateInfo(0).IsName(state) || anim.GetNextAnimatorStateInfo(0).IsName(state);
        bool feet = keys.Length != 1 || keys[0] != Key.W || Mathf.Abs(lowest - 0.08f) < 0.1f; // tornozelo rente ao chão
        bool ok = inState && feet && Mathf.Abs(measured - speed) < 0.6f;
        failed |= !ok;
        log += $"{(ok ? "OK   " : "FALHA")} {name}: {measured:0.0} m/s (esperado {speed:0.0}), animação {state}={inState}, {(Time.frameCount - frame) / (Time.time - start):0} fps, tornozelo mais baixo {lowest:0.00} m, posição {pc.transform.position}{(Game.I.hud.Blocking ? ", PAINEL ABERTO: tecla real digitada durante o teste?" : "")}\n";
    }

    static void ScreenShot(string name, Vector3 p)
    {
        var go = new GameObject("câmera de teste");
        var cam = go.AddComponent<Camera>();
        var rt = new RenderTexture(800, 500, 24);
        cam.targetTexture = rt;
        go.transform.position = p + new Vector3(3, 1.5f, 1);
        go.transform.LookAt(p + Vector3.up);
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(800, 500, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 800, 500), 0, 0);
        Directory.CreateDirectory("Temp/shots");
        File.WriteAllBytes($"Temp/shots/p_{name}.png", tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.Destroy(tex);
        Object.Destroy(rt);
        Object.Destroy(go);
    }
}
