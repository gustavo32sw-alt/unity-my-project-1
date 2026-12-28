using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Eldren.UI;

/// Fachada da interface para o resto do jogo. Com o Canvas novo (HudController) na cena, só repassa;
/// sem ele, o HUD antigo em IMGUI continua valendo como reserva.
public class GameHud : MonoBehaviour
{
    enum Panel { None, Dialogue, Journal, Bag, Map, Pause }

    public Texture2D map;
    public float mapSize = 900;

    Panel panel;
    string speaker;
    string[] lines;
    int line, openedFrame = -1;
    bool confirmNew;
    readonly List<(string text, float until)> toasts = new List<(string, float)>();
    GUIStyle text, title, box, small, button;

    // o quadro da troca também conta: a tecla que fecha não pode reabrir, pular ou atacar
    public bool Blocking => HudController.I ? HudController.I.Blocking : panel != Panel.None || Time.frameCount == openedFrame;
    public bool Talking => HudController.I ? HudController.I.Dialogue.IsOpen : panel == Panel.Dialogue;
    bool MapUnlocked => Game.I.Quests.State("Q01") == QuestState.Completed;

    public void Toast(string message)
    {
        if (HudController.I) HudController.I.Toast(message);
        else toasts.Add((message, Time.unscaledTime + 4));
    }

    public void Talk(string who, string[] what)
    {
        if (HudController.I) { HudController.I.Dialogue.Open(who, what); return; }
        speaker = who;
        lines = what;
        line = 0;
        Open(Panel.Dialogue);
    }

    void Open(Panel p)
    {
        panel = p;
        openedFrame = Time.frameCount;
        confirmNew = false;
        Time.timeScale = p == Panel.Pause ? 0 : 1;
        Game.I.PlayerHealth.Invulnerable = p == Panel.Dialogue; // ninguém apanha lendo
    }

    void OnDestroy() => Time.timeScale = 1;

    public void Advance()
    {
        if (HudController.I) HudController.I.Dialogue.Advance();
        else if (panel == Panel.Dialogue && ++line >= lines.Length) Open(Panel.None);
    }

    void Update()
    {
        if (HudController.I) return;
        toasts.RemoveAll(t => t.until < Time.unscaledTime);
        var k = Keyboard.current;
        var g = Gamepad.current;
        var m = Mouse.current;
        bool Pressed(Key key) => k != null && k[key].wasPressedThisFrame;
        if (panel == Panel.Dialogue)
        {
            bool next = Pressed(Key.E) || Pressed(Key.Space) || Pressed(Key.Enter) || (m != null && m.leftButton.wasPressedThisFrame) || (g != null && g.buttonSouth.wasPressedThisFrame);
            if (next && Time.frameCount > openedFrame) Advance();
            return;
        }
        if (Pressed(Key.Escape) || (g != null && g.startButton.wasPressedThisFrame)) Open(panel == Panel.None ? Panel.Pause : Panel.None);
        else if (panel == Panel.Pause) return;
        else if (Pressed(Key.J)) Toggle(Panel.Journal);
        else if (Pressed(Key.I)) Toggle(Panel.Bag);
        else if (Pressed(Key.M))
        {
            if (MapUnlocked) Toggle(Panel.Map);
            else Toast("Você ainda não tem um mapa.");
        }
    }

    void Toggle(Panel p) => Open(panel == p ? Panel.None : p);

    void Styles()
    {
        if (text != null) return;
        text = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true, richText = true };
        title = new GUIStyle(text) { fontSize = 24, fontStyle = FontStyle.Bold };
        small = new GUIStyle(text) { fontSize = 14 };
        button = new GUIStyle(GUI.skin.button) { fontSize = 18 };
        var bg = new Texture2D(1, 1);
        bg.SetPixel(0, 0, new Color(0.06f, 0.06f, 0.09f, 0.88f));
        bg.Apply();
        box = new GUIStyle { normal = { background = bg }, padding = new RectOffset(18, 18, 14, 14) };
    }

    void OnGUI()
    {
        if (HudController.I || Game.I == null || Game.I.Quests == null) return;
        Styles();
        float s = Screen.height / 720f, w = Screen.width / s;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
        const float h = 720;

        Bars();
        if (!Blocking)
        {
            Markers(s);
            Tracker(w);
            var target = Game.I.player.GetComponent<Interactor>().Current;
            if (target) Centered(new Rect(w / 2 - 200, h - 170, 400, 40), $"[E]  {target.Verb} {target.label}");
            GUI.Label(new Rect(14, h - 30, w, 24), "WASD mover · Shift correr · Espaço pular · Clique atacar · Ctrl esquivar · E interagir · J diário · I bolsa · M mapa · Esc menu", small);
        }
        for (int i = 0; i < toasts.Count; i++) Centered(new Rect(w / 2 - 260, 60 + i * 42, 520, 36), toasts[i].text);

        switch (panel)
        {
            case Panel.Dialogue: Dialogue(w, h); break;
            case Panel.Journal: Window(w, h, "Diário", Journal); break;
            case Panel.Bag: Window(w, h, "Bolsa", BagPanel); break;
            case Panel.Map: MapPanel(w, h); break;
            case Panel.Pause: Window(w, h, "Pausa", Pause); break;
        }
    }

    void Centered(Rect r, string message)
    {
        GUI.Box(r, GUIContent.none, box);
        GUI.Label(r, message, new GUIStyle(text) { alignment = TextAnchor.MiddleCenter });
    }

    void Bars()
    {
        var hp = Game.I.PlayerHealth;
        GUI.Box(new Rect(14, 14, 230, 58), GUIContent.none, box);
        Fill(new Rect(24, 24, 210, 14), new Color(0.25f, 0.08f, 0.08f));
        Fill(new Rect(24, 24, 210 * hp.Current / hp.max, 14), new Color(0.8f, 0.2f, 0.2f));
        GUI.Label(new Rect(24, 42, 210, 26), $"Vida {hp.Current:0}/{hp.max:0}    Moedas {Game.I.Bag.Coins}", small);
    }

    static void Fill(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    static string Line(QuestDef d, QuestProgress p, int i)
    {
        var o = d.objectives[i];
        int have = p.counts[i];
        if (have < o.count && o.key.StartsWith("deliver:")) have = Mathf.Min(o.count, Game.I.Bag.Count(o.key.Substring(8)));
        return (p.counts[i] >= o.count ? "<color=#8fd18f>✓ " : "<color=#ffffff>• ") + o.text + (o.count > 1 ? $" ({have}/{o.count})" : "") + "</color>";
    }

    void Tracker(float w)
    {
        GUILayout.BeginArea(new Rect(w - 350, 14, 336, 400));
        foreach (var (d, p) in Game.I.Quests.Current)
        {
            GUILayout.BeginVertical(box);
            GUILayout.Label(d.title, title);
            if (d.anyObjective) GUILayout.Label("Escolha um caminho:", small);
            for (int i = 0; i < d.objectives.Length; i++) GUILayout.Label(Line(d, p, i), small);
            GUILayout.EndVertical();
        }
        GUILayout.EndArea();
    }

    /// Ponto mais próximo que resolve cada objetivo pendente.
    public static IEnumerable<Vector3> Targets()
    {
        var player = Game.I.player.transform.position;
        foreach (var o in Game.I.Quests.Pending)
        {
            var spots = Interactable.All.Where(i => i.Serves(o)).Select(i => i.transform.position)
                .Concat(ReachZone.All.Where(z => o.key == "reach:" + z.zone).Select(z => z.transform.position));
            if (o.key == "train") spots = spots.Concat(FindObjectsByType<TrainingDummy>().Select(t => t.transform.position));
            var list = spots.ToList();
            if (list.Count > 0) yield return list.OrderBy(p => (p - player).sqrMagnitude).First();
        }
    }

    void Markers(float s)
    {
        if (Event.current.type != EventType.Repaint) return;
        var cam = Camera.main;
        foreach (var t in Targets())
        {
            var p = cam.WorldToScreenPoint(t + Vector3.up * 2.4f);
            if (p.z < 0) continue;
            var at = new Vector2(p.x / s, (Screen.height - p.y) / s);
            float d = Vector3.Distance(Game.I.player.transform.position, t);
            GUI.Label(new Rect(at.x - 60, at.y - 40, 120, 44), $"<color=#ffd35a><b>◆</b>\n{d:0} m</color>", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
        }
    }

    void Dialogue(float w, float h)
    {
        var r = new Rect(w / 2 - 420, h - 230, 840, 170);
        GUI.Box(r, GUIContent.none, box);
        GUI.Label(new Rect(r.x + 24, r.y + 14, 790, 32), speaker, title);
        GUI.Label(new Rect(r.x + 24, r.y + 52, 790, 84), lines[line], text);
        GUI.Label(new Rect(r.x + 24, r.y + 138, 790, 24), $"[E] continuar   {line + 1}/{lines.Length}", small);
    }

    void Window(float w, float h, string name, System.Action body)
    {
        GUILayout.BeginArea(new Rect(w / 2 - 300, 90, 600, h - 180), box);
        GUILayout.Label(name, title);
        body();
        GUILayout.EndArea();
    }

    void Journal()
    {
        foreach (var d in Game.I.quests)
        {
            var p = Game.I.Quests.Get(d.id);
            if (p.state == QuestState.Locked) continue;
            bool done = p.state == QuestState.Completed;
            GUILayout.Label(done ? $"<color=#8fd18f>✓ {d.title}</color>" : $"<b>{d.title}</b>", text);
            if (done) continue;
            GUILayout.Label(d.description, small);
            for (int i = 0; i < d.objectives.Length; i++) GUILayout.Label(Line(d, p, i), small);
        }
    }

    void BagPanel()
    {
        GUILayout.Label($"Moedas: {Game.I.Bag.Coins}", text);
        if (Game.I.Bag.Items.Count == 0) GUILayout.Label("Vazia.", text);
        foreach (var i in Game.I.Bag.Items)
        {
            GUILayout.Label($"{Game.I.ItemName(i.id)}  x{i.count}", text);
            GUILayout.Label(Game.I.items.FirstOrDefault(d => d.id == i.id)?.description ?? "", small);
        }
    }

    void Pause()
    {
        if (GUILayout.Button("Continuar", button)) Open(Panel.None);
        if (GUILayout.Button("Salvar", button)) { Game.I.Save(); Toast("Jogo salvo."); }
        if (!confirmNew) { if (GUILayout.Button("Novo jogo", button)) confirmNew = true; }
        else
        {
            GUILayout.Label("Isto apaga o progresso salvo e não pode ser desfeito.", text);
            if (GUILayout.Button("Apagar e recomeçar", button)) { Open(Panel.None); Game.I.NewGame(); }
            if (GUILayout.Button("Cancelar", button)) confirmNew = false;
        }
        if (GUILayout.Button("Salvar e sair", button)) { Game.I.Save(); Application.Quit(); }
    }

    void MapPanel(float w, float h)
    {
        var r = new Rect(w / 2 - 300, 60, 600, 600);
        GUI.Box(new Rect(r.x - 10, r.y - 10, 620, 620), GUIContent.none, box);
        GUI.DrawTexture(r, map);
        Vector2 At(Vector3 p) => new Vector2(r.x + (p.x / mapSize + 0.5f) * r.width, r.y + (0.5f - p.z / mapSize) * r.height);
        var style = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        foreach (var a in Game.I.Anchors.Where(a => Game.I.Discovered.Contains(a.id)))
        {
            var p = At(a.transform.position);
            Fill(new Rect(p.x - 4, p.y - 4, 8, 8), Color.white);
            GUI.Label(new Rect(p.x - 90, p.y + 4, 180, 22), a.displayName, style);
        }
        foreach (var t in Targets())
        {
            var p = At(t);
            Fill(new Rect(p.x - 5, p.y - 5, 10, 10), new Color(1, 0.8f, 0.3f));
        }
        var me = At(Game.I.player.transform.position);
        Fill(new Rect(me.x - 5, me.y - 5, 10, 10), new Color(0.3f, 0.7f, 1));
        GUI.Label(new Rect(r.x, r.yMax - 26, r.width, 24), "Azul: você   Amarelo: objetivo", style);
    }
}
