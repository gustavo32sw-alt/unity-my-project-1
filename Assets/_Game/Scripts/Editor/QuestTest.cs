using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

/// Joga de Q01 a Q05 com teclado e controle simulados, em saves próprios ("teste-..."), sem tocar no do jogador.
public static class QuestTest
{
    static PlayerController pc;
    static Transform aim;
    static Gamepad pad;
    static Action<bool, string> check;
    static int errors;

    static QuestLog Q => Game.I.Quests;
    static QuestState S(string id) => Q.State(id);

    static void OnLog(string text, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        if (!stack.Contains("_Game/Scripts") && !text.Contains("_Game")) return; // erros de outros pacotes do editor
        errors++;
        check(false, "erro no console: " + text);
    }

    public static IEnumerator Run(PlayerController player, Action<bool, string> report)
    {
        pc = player;
        check = report;
        errors = 0;
        Clean();
        Application.logMessageReceived += OnLog;
        pad = InputSystem.AddDevice<Gamepad>();
        var cam = pc.cam;
        aim = new GameObject("mira do teste").transform;
        pc.cam = aim;
        try
        {
            foreach (var step in new Func<IEnumerator>[] { Q01, () => Q02("train"), () => Q02("wood"), () => Q02("herb"), Q03Q04, Q05, Combat, DeathAndSave })
            {
                var run = Flatten(step());
                while (true)
                {
                    try { if (!run.MoveNext()) break; }
                    catch (Exception e) { check(false, e.Message); yield break; }
                    yield return run.Current;
                }
            }
        }
        finally
        {
            Release();
            pc.cam = cam;
            InputSystem.RemoveDevice(pad);
            Application.logMessageReceived -= OnLog;
            Time.timeScale = 1;
            Object.Destroy(aim.gameObject);
            Clean();
        }
        check(errors == 0, $"console: {errors} erros do jogo");
    }

    static IEnumerator Flatten(IEnumerator root)
    {
        var stack = new System.Collections.Generic.Stack<IEnumerator>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            if (!stack.Peek().MoveNext()) stack.Pop();
            else if (stack.Peek().Current is IEnumerator inner) stack.Push(inner);
            else yield return stack.Peek().Current;
        }
    }

    static void Clean()
    {
        foreach (var f in Directory.GetFiles(Application.persistentDataPath, "teste*")) File.Delete(f);
    }

    static void Release()
    {
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        InputSystem.QueueStateEvent(pad, new GamepadState());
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

    static IEnumerator Click(GamepadButton b)
    {
        InputSystem.QueueStateEvent(pad, new GamepadState(b));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(pad, new GamepadState());
        yield return null;
    }

    static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

    /// Corre de verdade até o ponto, contornando obstáculos pelo NavMesh.
    static IEnumerator Go(string name, Func<Vector3> target, float near, Func<bool> done = null)
    {
        var path = new NavMeshPath();
        float limit = Time.time + 6, replan = 0;
        var last = pc.transform.position;
        int corner = 1;
        while (Flat(pc.transform.position, target()) > near && !(done != null && done()))
        {
            if (Flat(pc.transform.position, last) > 1) { last = pc.transform.position; limit = Time.time + 6; }
            if (Time.time > limit)
            {
                throw new Exception($"não chegou a {name}: parou em {pc.transform.position:0.00}, alvo {target()}, canto {corner} de [{string.Join(" ", path.corners.Select(c => c.ToString("0.0")))}], mira {aim.eulerAngles.y:0}, menu {Game.I.hud.Blocking}, dash {pc.Dash}, {PlayTest.InputState}, encostado em: "
                    + string.Join(", ", Physics.OverlapCapsule(pc.transform.position + Vector3.up * 0.35f, pc.transform.position + Vector3.up * 1.5f, 0.45f).Select(c => c.transform.parent ? c.transform.parent.name + "/" + c.name : c.name)));
            }
            Time.timeScale = 4;
            if (Time.time > replan)
            {
                replan = Time.time + 1;
                corner = 1;
                NavMesh.SamplePosition(pc.transform.position, out var a, 5, NavMesh.AllAreas);
                NavMesh.SamplePosition(target(), out var b, 5, NavMesh.AllAreas);
                NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
            }
            var c = path.corners;
            while (corner < c.Length - 1 && Flat(pc.transform.position, c[corner]) < 0.35f) corner++;
            var next = corner < c.Length ? c[corner] : target();
            var d = next - pc.transform.position;
            d.y = 0;
            if (d.sqrMagnitude > 0.001f) aim.rotation = Quaternion.LookRotation(d);
            bool walk = Flat(pc.transform.position, next) < 1.5f;
            InputSystem.QueueStateEvent(Keyboard.current, walk ? new KeyboardState(Key.W) : new KeyboardState(Key.W, Key.LeftShift));
            yield return null;
        }
        Time.timeScale = 1;
        Release();
        yield return null;
        yield return null;
    }

    static IEnumerator Use(Interactable i)
    {
        yield return (Go(i.label, () => i.transform.position, i.range * 0.6f));
        var it = pc.GetComponent<Interactor>();
        if (it.Current != i) check(false, $"alvo de interação em {i.label}: {(it.Current ? it.Current.label : "nenhum")}");
        yield return (Press(Key.E));
        if (i is Npc || i is Clue)
        {
            if (!Game.I.hud.Talking) check(false, "o diálogo não abriu: " + i.label);
            if (i is Npc) yield return (Shot("c_" + i.label));
        }
        for (int n = 0; n < 12 && Game.I.hud.Talking; n++) yield return (Press(Key.E));
        if (Game.I.hud.Blocking) check(false, "o diálogo não fechou: " + i.label);
    }

    static IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        Directory.CreateDirectory("Temp/shots");
        File.WriteAllBytes($"Temp/shots/{name}.png", tex.EncodeToPNG());
        Object.Destroy(tex);
    }

    static Npc Find(string id) => Interactable.All.OfType<Npc>().First(n => n.dialogue.npc == id);

    static Interactable Nearest(Func<Interactable, bool> match) =>
        Interactable.All.Where(i => i.Available && match(i)).OrderBy(i => Flat(i.transform.position, pc.transform.position)).First();

    static void State(string quest, QuestState expected) => check(S(quest) == expected, $"{quest} = {S(quest)} (esperado {expected})");

    static IEnumerator Q01()
    {
        SaveSystem.Delete("teste");
        Game.I.Load("teste");
        yield return null;
        State("Q01", QuestState.Active);
        State("Q02", QuestState.Locked);
        yield return (Press(Key.M));
        check(!Game.I.hud.Blocking, "mapa bloqueado antes de Q01");
        foreach (var n in new[] { "mira", "borin", "lyra" }) yield return (Use(Find(n)));
        State("Q01", QuestState.Completed);
        State("Q02", QuestState.Active);
        yield return (Press(Key.M));
        check(Game.I.hud.Blocking, "mapa abre depois de Q01");
        yield return (Shot("c_mapa"));
        yield return (Press(Key.M));
        yield return null;
        Game.I.Save();
    }

    static IEnumerator Q02(string way)
    {
        // cada caminho parte do mesmo save
        string slot = "teste-" + way;
        File.Copy(SaveSystem.PathFor("teste"), SaveSystem.PathFor(slot), true);
        Game.I.Load(slot);
        yield return null;
        State("Q02", QuestState.Active);
        if (way == "train")
        {
            foreach (var d in Object.FindObjectsByType<TrainingDummy>())
            {
                yield return (Go("alvo", () => d.transform.position, 1.5f));
                yield return (Fight(d.GetComponent<Health>()));
            }
        }
        else
        {
            for (int i = 0; i < 4; i++) yield return (Use(Nearest(n => n is ResourceNode r && r.item == way)));
            check(Game.I.Bag.Count(way) == 4, $"coletou 4 de {way}: {Game.I.Bag.Count(way)}");
            State("Q02", QuestState.ReadyToTurnIn);
            yield return (Use(Find(way == "herb" ? "mira" : "borin")));
            check(Game.I.Bag.Count(way) == 0, $"{way} saiu da bolsa na entrega");
        }
        State("Q02", QuestState.Completed);
        State("Q03", QuestState.Active);
        check(Game.I.Bag.Coins == 30, $"moedas pelo caminho {way}: {Game.I.Bag.Coins}");
    }

    static IEnumerator Fight(Health target)
    {
        float limit = Time.time + 25;
        while (target.Current > 0 && Time.time < limit)
        {
            var d = target.transform.position - pc.transform.position;
            d.y = 0;
            aim.rotation = Quaternion.LookRotation(d);
            // um passo na direção do alvo vira o personagem para ele
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W));
            for (float t = 0; t < 0.12f || (d.magnitude > 2 && t < 0.4f); t += Time.deltaTime) yield return null;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            yield return (Click(GamepadButton.West));
            yield return new WaitForSeconds(0.55f);
        }
        Vector3 me = pc.transform.position + Vector3.up, gap = target.transform.position + Vector3.up - me;
        var wall = Physics.RaycastAll(me, gap, gap.magnitude, ~0, QueryTriggerInteraction.Ignore).Select(h => h.collider.name);
        check(target.Current <= 0, $"derrotou {target.name}" + (target.Current > 0 ? $": vida {target.Current:0}, a {gap.magnitude:0.0} m de {me:0.0}, entre os dois: {string.Join(", ", wall)}" : ""));
    }

    static IEnumerator Q03Q04()
    {
        foreach (var id in new[] { "clearing", "trail" })
        {
            var z = ReachZone.All.First(r => r.zone == id);
            yield return (Go("zona " + id, () => z.transform.position, z.radius * 0.5f));
        }
        State("Q03", QuestState.Completed);
        State("Q04", QuestState.Active);
        check(Game.I.Discovered.Contains("forest"), "floresta no mapa");
        yield return (Shot("c_floresta"));
        foreach (var id in new[] { "tracks", "camp", "journal" })
            yield return (Use(Interactable.All.OfType<Clue>().First(c => c.clue == id)));
        yield return (Shot("c_acampamento"));
        State("Q04", QuestState.Completed);
        State("Q05", QuestState.Active);
    }

    static IEnumerator Q05()
    {
        check(!Game.I.Discovered.Contains("mine"), "mina ainda fora do mapa");
        yield return (Use(Interactable.All.OfType<QuestItem>().First()));
        State("Q05", QuestState.ReadyToTurnIn);
        yield return (Use(Find("eldric")));
        State("Q05", QuestState.Completed);
        check(Game.I.Discovered.Contains("mine"), "mina marcada no mapa");
        check(Game.I.Bag.Count("pulsing_crystal") == 0, "cristal entregue");
        check(Game.I.Bag.Coins == 100, $"moedas ao fim de Q05: {Game.I.Bag.Coins} (esperado 100)");
    }

    static IEnumerator Combat()
    {
        check(Enemy.All.Count >= 6 && Enemy.All.All(e => e.OnNavMesh), $"inimigos no NavMesh: {Enemy.All.Count(e => e.OnNavMesh)}/{Enemy.All.Count}");
        var foe = Enemy.All.Where(e => e.Alive).OrderBy(e => Flat(e.transform.position, pc.transform.position)).First();
        yield return (Go("inimigo", () => foe.transform.position, 6));
        // parado, tem de levar golpe
        Game.I.PlayerHealth.Restore(100);
        float limit = Time.time + 10;
        while (Game.I.PlayerHealth.Current >= 100 && Time.time < limit) yield return null;
        check(Game.I.PlayerHealth.Current < 100, $"o inimigo persegue e acerta: vida {Game.I.PlayerHealth.Current:0}");
        yield return (Shot("c_combate"));

        // a esquiva não pode deixar passar dano enquanto dura
        float before = Game.I.PlayerHealth.Current;
        yield return (Click(GamepadButton.East));
        bool safe = Game.I.PlayerHealth.Invulnerable;
        Game.I.PlayerHealth.Damage(5);
        check(safe && Game.I.PlayerHealth.Current == before, "esquiva protege");
        yield return new WaitForSeconds(0.6f);
        check(!Game.I.PlayerHealth.Invulnerable, "proteção da esquiva termina");

        int shards = Game.I.Bag.Count("essence_shard");
        yield return (Fight(foe.GetComponent<Health>()));
        check(!foe.Alive && Game.I.Bag.Count("essence_shard") > shards, "inimigo deixa fragmento");
    }

    static IEnumerator DeathAndSave()
    {
        int coins = Game.I.Bag.Coins;
        int shards = Game.I.Bag.Count("essence_shard");
        Game.I.PlayerHealth.Damage(9999);
        yield return null;
        yield return null;
        check(Flat(pc.transform.position, new Vector3(0, 0, -90)) < 2 && Game.I.PlayerHealth.Current == Game.I.PlayerHealth.max, $"derrota leva à vila: {pc.transform.position}");
        check(Game.I.Bag.Coins == coins && Game.I.Bag.Count("essence_shard") == shards, "derrota não tira nada");

        Game.I.Save();
        string slot = "teste-herb";
        Game.I.Load("teste-vazio");
        check(S("Q05") == QuestState.Locked && Game.I.Bag.Coins == 0, "save novo começa do zero");
        Game.I.Load(slot);
        check(new[] { "Q01", "Q02", "Q03", "Q04", "Q05" }.All(q => S(q) == QuestState.Completed) && Game.I.Bag.Coins == coins
            && Game.I.Bag.Count("essence_shard") == shards && Game.I.Discovered.Contains("mine"), "recarregar recupera missões, bolsa, moedas e mapa");

        File.WriteAllText(SaveSystem.PathFor("teste-ruim"), "{ isto não é um save");
        Game.I.Load("teste-ruim");
        check(S("Q01") == QuestState.Active && Directory.GetFiles(Application.persistentDataPath, "teste-ruim*.ilegivel").Length == 1, "save ilegível é guardado e o jogo abre");
        Game.I.Load("teste-vazio");
    }
}
