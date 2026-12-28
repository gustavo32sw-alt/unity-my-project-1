using System.Collections.Generic;
using System.Linq;
using Eldren.Characters;
using Eldren.Quests;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Eldren.UI
{
    /// HUD principal e ponto de entrada da UI nova. O GameHud antigo repassa para cá quando este objeto existe na cena.
    public class HudController : MonoBehaviour
    {
        public static HudController I { get; private set; }

        [SerializeField] AnimeUITheme theme;
        [SerializeField] UIPanelTransition hud;
        [SerializeField] UIToastNotification toasts;
        [SerializeField] DialogueQuestUI dialogue;
        [SerializeField] InGameMenuController menu;
        [SerializeField] PlayerStats stats;
        [SerializeField] SkillBar skills;
        [SerializeField] NpcMarkerUI npcMarker;

        [SerializeField] TextMeshProUGUI level, hpText, mpText, prompt;
        [SerializeField] SlantedBar hp, mp;
        [SerializeField] Image xp;
        [SerializeField] UIPanelTransition promptPanel;
        [SerializeField] Image[] cooldowns, flashes;
        [SerializeField] TextMeshProUGUI[] cooldownTexts;
        [SerializeField] RectTransform[] waypoints;
        [SerializeField] TextMeshProUGUI[] distances;

        int changedFrame = -1;
        float nextTargets;
        List<Vector3> targets = new List<Vector3>();
        bool[] cooling;
        Interactor interactor;
        Canvas canvas;

        // o quadro da troca também conta: a tecla que fecha não pode reabrir, pular ou atacar
        public bool Blocking => menu.IsOpen || dialogue.IsOpen || Time.frameCount == changedFrame;
        public DialogueQuestUI Dialogue => dialogue;
        public AnimeUITheme Theme => theme;

        public void MarkChange() => changedFrame = Time.frameCount;
        public void Toast(string title, string sub = "") => toasts.Show(title, sub);
        public void HoldToasts(bool on) => toasts.Hold(on);

        void Awake()
        {
            I = this;
            canvas = GetComponentInParent<Canvas>();
            stats.OnHealthChanged += (now, max) => { hp.Fill = now / max; hpText.text = $"{Mathf.CeilToInt(now)}/{max:0}"; };
            stats.OnManaChanged += (now, max) => { mp.Fill = now / max; mpText.text = $"{Mathf.FloorToInt(now)}/{max:0}"; };
            stats.OnXpChanged += (lv, into, need) => { level.text = "Lv. " + lv; xp.rectTransform.anchorMax = new Vector2(need > 0 ? Mathf.Clamp01((float)into / need) : 0, 1); };
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            Time.timeScale = 1;
        }

        void Start()
        {
            cooling = new bool[cooldowns.Length];
            cooldowns[0].transform.parent.Find("Ícone").GetComponent<Image>().sprite = skills.skills[0].icon; // o do mago não é a espada
            for (int i = 0; i < cooldowns.Length; i++) // magia apagada para quem não tem o cajado
                if (SkillBar.Locked(skills.skills[i])) cooldowns[i].transform.parent.gameObject.AddComponent<CanvasGroup>().alpha = 0.4f;
            interactor = Game.I.player.GetComponent<Interactor>();
            GameSettings.Apply();
            foreach (var n in Interactable.All.OfType<Npc>()) Instantiate(npcMarker).npc = n;

            // aparência escolhida na criação; sem personagem salvo o modelo fica como está.
            var look = CharacterSaveService.Load();
            var model = Game.I.player.GetComponentInChildren<Animator>();
            if (look != null && model) model.gameObject.AddComponent<CharacterAppearanceApplier>().Apply(look);
        }

        void LateUpdate()
        {
            if (Game.I.Quests == null) return;
            bool clear = !menu.IsOpen && !dialogue.IsOpen;
            if (hud.Visible != clear) hud.Show(clear);
            Prompt();
            Hotbar();
            Waypoints();
        }

        void Prompt()
        {
            var target = Blocking ? null : interactor.Current;
            if (target) prompt.text = $"<color=#EBD28C>[{interactor.key}]</color>  {target.Verb} {target.label}";
            if (promptPanel.Visible != (bool)target) promptPanel.Show(target);
        }

        void Hotbar()
        {
            for (int i = 0; i < cooldowns.Length; i++)
            {
                float left = skills.Remaining(i);
                cooldowns[i].fillAmount = left > 0 ? left / skills.skills[i].cooldown : 0;
                cooldownTexts[i].text = left <= 0 ? "" : left < 1 ? left.ToString("0.0") : Mathf.CeilToInt(left).ToString();
                var c = flashes[i].color;
                if (cooling[i] && left <= 0) c.a = 0.8f; // acabou de ficar pronta
                else c.a = Mathf.MoveTowards(c.a, 0, Time.unscaledDeltaTime * 2.5f);
                flashes[i].color = c;
                cooling[i] = left > 0;
            }
        }

        void Waypoints()
        {
            if (Time.unscaledTime >= nextTargets)
            {
                nextTargets = Time.unscaledTime + 0.25f;
                targets = QuestGameBridge.TrackedTargets();
            }
            var cam = Camera.main;
            for (int i = 0; i < waypoints.Length; i++)
            {
                bool on = cam && !Blocking && i < targets.Count;
                Vector3 p = on ? cam.WorldToScreenPoint(targets[i] + Vector3.up * 3f) : Vector3.back;
                on &= p.z > 0;
                if (waypoints[i].gameObject.activeSelf != on) waypoints[i].gameObject.SetActive(on);
                if (!on) continue;
                waypoints[i].anchoredPosition = new Vector2(p.x, p.y) / canvas.scaleFactor;
                distances[i].text = $"{Vector3.Distance(Game.I.player.transform.position, targets[i]):0} m";
            }
        }

        // ---------- montagem no Editor ----------

        public static void Bar(Transform parent, string name, AnimeUITheme t, Color top, Color bottom, float ax, float x, float y, float w, float h, out SlantedBar bar)
        {
            SlantedBar Make(string n, Transform p, Color a, Color b)
            {
                var s = UIFactory.Rect(n, p).gameObject.AddComponent<SlantedBar>();
                s.top = a;
                s.bottom = b;
                s.slant = h * 0.8f;
                s.raycastTarget = false;
                return s;
            }
            // moldura clara de 1 px por trás do fundo escuro
            var frame = Make(name, parent, AnimeUITheme.Alpha(t.pearl, 0.7f), AnimeUITheme.Alpha(t.pearl, 0.7f)).Place(ax, 1, x, y, w, h);
            Make("Fundo", frame.transform, t.glass, t.glass).Stretch(1.5f, 1.5f, 1.5f, 1.5f);
            bar = Make("Valor", frame.transform, top, bottom).Stretch(1.5f, 1.5f, 1.5f, 1.5f);
        }

        public void Build(AnimeUITheme t, PlayerStats playerStats, SkillBar skillBar, NpcMarkerUI marker,
            UIToastNotification toast, DialogueQuestUI talk, InGameMenuController inGameMenu)
        {
            theme = t;
            stats = playerStats;
            skills = skillBar;
            npcMarker = marker;
            toasts = toast;
            dialogue = talk;
            menu = inGameMenu;
            hud = UIPanelTransition.Add(this, t, Vector2.zero, false);

            var points = UIFactory.Rect("Marcadores de objetivo", transform).Stretch();
            waypoints = new RectTransform[5];
            distances = new TextMeshProUGUI[5];
            for (int i = 0; i < waypoints.Length; i++)
            {
                var w = UIFactory.Rect("Objetivo", points).Place(0, 0, 0, 0, 120, 56);
                w.pivot = new Vector2(0.5f, 0);
                UIFactory.Img("Losango", w, t.diamond, t.gold).Place(0.5f, 1, 0, 0, 22, 22);
                distances[i] = UIFactory.Text("Distância", w, t, "", 18, t.pearl, TextAlignmentOptions.Center).Place(0.5f, 0, 0, 4, 120, 26);
                waypoints[i] = w;
                w.gameObject.SetActive(false);
            }
            Portrait(t);
            Hotbar(t);

            var p = UIFactory.Panel("Interação", transform, t, AnimeUITheme.Alpha(t.gold, 0.7f)).Place(0.5f, 0, 0, 184, 440, 48);
            UIFactory.Img("Estrela", p.transform, t.star4 ? t.star4 : t.diamond, t.gold).Place(0, 0.5f, 18, 0, 14, 14);
            prompt = UIFactory.Text("Texto", p.transform, t, "", 20, t.pearl, TextAlignmentOptions.Center).Stretch(36, 0, 16, 0);
            promptPanel = UIPanelTransition.Add(p, t, Vector2.down);

            var hintBg = UIFactory.Panel("Atalhos", transform, t, AnimeUITheme.Alpha(t.pearl, 0.16f)).Place(0, 0, 24, 16, 670, 28);
            hintBg.color = AnimeUITheme.Alpha(t.glass, 0.58f);
            UIFactory.Text("Texto", hintBg.transform, t, "Esc/Tab Menu  ·  J Missões  ·  I Bolsa  ·  M Mapa  ·  T Rastreador  ·  Ctrl Esquivar", 14,
                AnimeUITheme.Alpha(t.textSecondary, 0.88f), TextAlignmentOptions.Center).Stretch(12, 0, 12, 0);
        }

        void Portrait(AnimeUITheme t)
        {
            var root = UIFactory.Rect("Jogador", transform).Place(0, 1, 28, -24, 480, 108);

            // Medalhão circular estilo Genshin/SAO com anel duplo dourado + ciano
            var face = UIFactory.Img("Retrato", root, t.circle, t.Glass).Place(0, 1, 0, 0, 92, 92);
            UIFactory.Img("Ícone", face.transform, t.Icon("person"), t.cyan).Place(0.5f, 0.5f, 0, 0, 48, 48);
            UIFactory.Img("Anel Externo", face.transform, t.ring, t.gold).Stretch();
            UIFactory.Img("Anel Interno", face.transform, t.ring, AnimeUITheme.Alpha(t.cyan, 0.55f)).Stretch(5, 5, 5, 5);

            // Pílula de Nível com estrela 4 pontas
            var lvBadge = UIFactory.Panel("NívelBadge", root, t, AnimeUITheme.Alpha(t.gold, 0.65f)).Place(0, 1, 104, -2, 106, 26);
            UIFactory.Img("Estrela", lvBadge.transform, t.star4 ? t.star4 : t.diamond, t.gold).Place(0, 0.5f, 10, 0, 13, 13);
            level = UIFactory.Text("Nível", lvBadge.transform, t, "Lv. 1", 17, t.gold, TextAlignmentOptions.Center).Stretch(22, 0, 6, 0);

            // Barras SAO inclinadas com moldura nítida e valores alinhados
            Bar(root, "HP", t, t.hpTop, t.hpBottom, 0, 104, -34, 344, 22, out hp);
            hpText = UIFactory.Text("Valor HP", root, t, "", 16, t.pearl, TextAlignmentOptions.Right).Place(0, 1, 224, -4, 220, 24);
            Bar(root, "MP", t, t.cyan, new Color(0.14f, 0.55f, 0.88f, 1f), 0, 104, -62, 268, 10, out mp);
            mpText = UIFactory.Text("Valor MP", root, t, "", 14, t.textSecondary, TextAlignmentOptions.Left).Place(0, 1, 380, -56, 98, 20);
        }

        void Hotbar(AnimeUITheme t)
        {
            int n = skills.skills.Length;
            float spacing = 84f;
            float totalW = n * spacing;
            var root = UIFactory.Rect("Hotbar", transform).Place(0.5f, 0, 0, 48, totalW, 104);
            cooldowns = new Image[n];
            flashes = new Image[n];
            cooldownTexts = new TextMeshProUGUI[n];

            for (int i = 0; i < n; i++)
            {
                var s = skills.skills[i];
                bool off = s.effect == SkillEffect.Unavailable;
                var slot = UIFactory.Img("Slot " + s.key, root, t.circle, AnimeUITheme.Alpha(t.glass, off ? 0.55f : 0.88f)).Place(0, 1, i * spacing + 7, 0, 70, 70);
                UIFactory.Img("Ícone", slot.transform, s.icon, AnimeUITheme.Alpha(t.pearl, off ? 0.30f : 0.96f)).Place(0.5f, 0.5f, 0, 0, 36, 36);

                var cd = UIFactory.Img("Recarga", slot.transform, t.circle, AnimeUITheme.Alpha(t.glass, 0.82f)).Stretch();
                cd.type = Image.Type.Filled;
                cd.fillMethod = Image.FillMethod.Radial360;
                cd.fillOrigin = (int)Image.Origin360.Top;
                cd.fillClockwise = false;
                cd.fillAmount = 0;
                cooldowns[i] = cd;

                flashes[i] = UIFactory.Img("Pronta", slot.transform, t.circle, AnimeUITheme.Alpha(t.cyan, 0)).Stretch();
                UIFactory.Img("Anel", slot.transform, t.ring, off ? AnimeUITheme.Alpha(t.pearl, 0.28f) : AnimeUITheme.Alpha(t.gold, 0.85f)).Stretch();
                UIFactory.Img("AnelInterno", slot.transform, t.ring, AnimeUITheme.Alpha(t.pearl, off ? 0.1f : 0.25f)).Stretch(4, 4, 4, 4);
                cooldownTexts[i] = UIFactory.Text("Segundos", slot.transform, t, "", 24, t.pearl, TextAlignmentOptions.Center).Stretch();

                // Badge da tecla estilo Genshin
                var keyBg = UIFactory.Img("TeclaBg", slot.transform, t.circle, AnimeUITheme.Alpha(t.glass, 0.95f)).Place(0.5f, 0, 0, -10, 26, 22);
                UIFactory.Img("TeclaAnel", keyBg.transform, t.ring, AnimeUITheme.Alpha(t.gold, 0.65f)).Stretch();
                UIFactory.Text("Tecla", keyBg.transform, t, s.key, 13, t.gold, TextAlignmentOptions.Center).Stretch();
            }

            // Barra de XP fina estilo Genshin com ornamento em losango nas pontas
            var line = UIFactory.Img("XP", transform, null, AnimeUITheme.Alpha(t.glass, 0.75f)).Place(0.5f, 0, 0, 36, totalW, 4);
            xp = UIFactory.Img("Valor", line.transform, null, t.xp).Stretch();
            xp.rectTransform.anchorMax = new Vector2(0, 1); // Filled sem sprite aparece sempre cheio; a largura é que mostra o XP
            UIFactory.Img("XpEsq", line.transform, t.diamond, t.gold).Place(0, 0.5f, -6, 0, 10, 10);
            UIFactory.Img("XpDir", line.transform, t.diamond, t.gold).Place(1, 0.5f, 6, 0, 10, 10);
        }
    }
}
