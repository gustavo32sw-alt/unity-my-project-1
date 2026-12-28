using System.Linq;
using Eldren.Quests;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Eldren.UI
{
    /// Menu flutuante (Esc/Tab). J, I e M abrem direto na aba. O cursor e a câmera orbital são
    /// liberados e presos pela ThirdPersonCamera, que já observa GameHud.Blocking.
    public class InGameMenuController : MonoBehaviour
    {
        enum Tab { Character, Quests, Map, Bag, Skills, Settings }

        static readonly (string name, string icon)[] Tabs =
        {
            ("Personagem", "person"), ("Missões", "scroll"), ("Mapa", "map"), ("Inventário", "bag"), ("Habilidades", "star"), ("Configurações", "gear"),
        };

        [SerializeField] AnimeUITheme theme;
        [SerializeField] SkillBar skills;
        [SerializeField] UIPanelTransition column, panel;
        [SerializeField] Button[] buttons;
        [SerializeField] TextMeshProUGUI title;
        [SerializeField] RectTransform content, link;
        [SerializeField] GameObject settings;
        [SerializeField] Button save, toMenu, quit, closeButton;
        [SerializeField] CharacterPreviewStudio previewStudio;

        const float ButtonWidth = 339;

        Tab tab;
        int questFilter;
        string selectedQuest, selectedItem, selectedPlace;

        public bool IsOpen { get; private set; }

        static bool MapUnlocked => Game.I.Quests.State("Q01") == QuestState.Completed;

        void Start()
        {
            for (int i = 0; i < buttons.Length; i++) { int n = i; buttons[i].onClick.AddListener(() => Select((Tab)n)); }
            if (closeButton) closeButton.onClick.AddListener(Close);
            save.onClick.AddListener(() => { Game.I.Save(); HudController.I.Toast("Jogo salvo"); });
            toMenu.onClick.AddListener(() => { Game.I.Save(); SceneFader.Load(SceneFader.MainMenu); });
            quit.onClick.AddListener(() => { Game.I.Save(); Application.Quit(); });
        }

        void Update()
        {
            if (Game.I.Quests == null || HudController.I.Dialogue.IsOpen) return;
            var k = Keyboard.current;
            var g = Gamepad.current;
            bool Pressed(Key key) => k != null && k[key].wasPressedThisFrame;
            // a tecla que fechou o diálogo neste quadro não pode abrir o menu
            if (!IsOpen && HudController.I.Blocking) return;
            if (Pressed(Key.Escape) || Pressed(Key.Tab) || (g != null && g.startButton.wasPressedThisFrame))
            {
                if (IsOpen) Close();
                else Open(tab);
            }
            else if (Pressed(Key.J)) Toggle(Tab.Quests);
            else if (Pressed(Key.I)) Toggle(Tab.Bag);
            else if (Pressed(Key.M))
            {
                if (MapUnlocked) Toggle(Tab.Map);
                else HudController.I.Toast("Você ainda não tem um mapa");
            }
        }

        void Toggle(Tab t)
        {
            if (IsOpen && tab == t) Close();
            else Open(t);
        }

        void Open(Tab t)
        {
            if (!IsOpen)
            {
                IsOpen = true;
                HudController.I.MarkChange();
                Time.timeScale = 0; // o mundo continua visível, mas ninguém apanha no menu
                column.Show(true);
                panel.Show(true);
                HudController.I.HoldToasts(true);
            }
            Select(t);
        }

        void Close()
        {
            IsOpen = false;
            HudController.I.MarkChange();
            Time.timeScale = 1;
            column.Show(false);
            panel.Show(false);
            HudController.I.HoldToasts(false);
            if (previewStudio) previewStudio.SetMenuState(false, false);
            EventSystem.current.SetSelectedGameObject(null); // Espaço não pode reativar o último botão
        }

        void Select(Tab t)
        {
            tab = t;
            Color activeBorder = Color.Lerp(theme.pearl, theme.cyan, 0.45f);
            Color activeFill = new Color(0.17f, 0.37f, 0.47f, 0.97f);
            Color idleFill = new Color(0.13f, 0.16f, 0.21f, 0.96f);

            for (int i = 0; i < buttons.Length; i++)
            {
                bool active = i == (int)t;
                var img = buttons[i].GetComponent<Image>();
                if (img) img.color = active ? activeFill : idleFill;

                var border = buttons[i].transform.Find("Borda")?.GetComponent<Image>();
                if (border) border.color = active ? activeBorder : AnimeUITheme.Alpha(theme.pearl, 0.25f);

                var icon = buttons[i].transform.Find("Ícone")?.GetComponent<Image>();
                if (icon) icon.color = active ? theme.pearl : AnimeUITheme.Alpha(theme.textSecondary, 0.85f);

                var label = buttons[i].transform.Find("Texto")?.GetComponent<TextMeshProUGUI>();
                if (label) label.color = active ? theme.pearl : theme.textSecondary;
            }

            link.anchoredPosition = new Vector2(ButtonWidth, ((RectTransform)buttons[(int)t].transform).anchoredPosition.y);
            title.text = Tabs[(int)t].name;
            settings.SetActive(t == Tab.Settings);
            UIFactory.Clear(content);
            if (previewStudio) previewStudio.SetMenuState(IsOpen, t == Tab.Character);
            switch (t)
            {
                case Tab.Character: Character(); break;
                case Tab.Quests: Quests(); break;
                case Tab.Map: Map(); break;
                case Tab.Bag: Bag(); break;
                case Tab.Skills: Skills(); break;
            }
        }

        TextMeshProUGUI Say(Transform parent, string text, float size, Color color, float x, float y, float w, float h, TextAlignmentOptions align = TextAlignmentOptions.TopLeft) =>
            UIFactory.Text("Texto", parent, theme, text, size, color, align).Place(0, 1, x, y, w, h);

        // ---------- abas ----------

        void Character()
        {
            var s = PlayerStats.I;
            var hp = Game.I.PlayerHealth;

            // Personagem em 3D (RenderTexture transparente) sobre o anel de luz
            if (previewStudio != null)
            {
                UIFactory.Img("Aura", content, theme.glowRadial, AnimeUITheme.Alpha(theme.cyan, 0.10f)).Place(0, 1, 125, -40, 360, 480);
                UIFactory.Img("Luz do anel", content, theme.glowRadial, AnimeUITheme.Alpha(theme.cyan, 0.30f)).Place(0, 1, 135, -400, 340, 250);
                UIFactory.Img("Anel", content, theme.ring, AnimeUITheme.Alpha(theme.cyan, 0.95f)).Place(0, 1, 163, -491, 284, 76);
                UIFactory.Img("Anel interno", content, theme.ring, AnimeUITheme.Alpha(theme.pearl, 0.35f)).Place(0, 1, 183, -497, 244, 64);

                var raw = UIFactory.Rect("Preview3D", content).gameObject.AddComponent<RawImage>().Place(0, 1, 95, -15, 420, 560);
                raw.texture = previewStudio.Texture;
                raw.raycastTarget = false;
            }

            // 8 espaços de equipamento em losango de borda dupla (x, y = centro)
            foreach (var (label, iconName, x, y, slot) in new[]
            {
                ("Elmo", "helmet", 88, 80, ItemDef.Slot.Nenhum), ("Peitoral", "chest", 88, 222, ItemDef.Slot.Nenhum), ("Botas", "boots", 88, 364, ItemDef.Slot.Nenhum), ("Runa", "crystal", 88, 506, ItemDef.Slot.Runa),
                ("Arma", "sword", 523, 80, ItemDef.Slot.Nenhum), ("Escudo", "shield", 523, 222, ItemDef.Slot.Nenhum), ("Amuleto", "amulet", 523, 364, ItemDef.Slot.Nenhum), ("Anel", "star", 523, 506, ItemDef.Slot.Anel),
            })
            {
                var worn = slot == ItemDef.Slot.Nenhum ? null : Game.I.Equipped(slot);
                Image Centered(string n, Sprite sprite, Color c, float size) => UIFactory.Img(label + n, content, sprite, c).Place(0, 1, x - size / 2, -y + size / 2, size, size);
                var frame = Centered("", theme.diamond, AnimeUITheme.Alpha(theme.glass, 0.96f), 102);
                Centered(" borda", theme.diamondLine, worn ? theme.gold : AnimeUITheme.Alpha(theme.pearl, 0.8f), 102);
                Centered(" borda interna", theme.diamondLine, AnimeUITheme.Alpha(theme.pearl, 0.25f), 88);
                if (worn) Centered(" ícone", worn.icon, Color.white, 68);
                else Centered(" ícone", theme.Icon(iconName), AnimeUITheme.Alpha(theme.pearl, 0.85f), 42);
                Say(content, worn ? worn.displayName : label, worn ? 15 : 17, theme.pearl, x - 85, -y - 54, 170, 26, TextAlignmentOptions.Top);
                if (!worn) continue;
                frame.raycastTarget = true;
                frame.Clickable().onClick.AddListener(() => { Game.I.ToggleEquip(worn); Select(Tab.Character); }); // clicar tira
            }

            UIFactory.Img("Divisor vertical", content, null, AnimeUITheme.Alpha(theme.pearl, 0.16f)).Place(0, 1, 634, -10, 1, 560);

            // Coluna de atributos (cy = centro de cada linha)
            const float ax = 674, aw = 406;
            void Row(string label, string value, float cy, float indent = 0)
            {
                Say(content, label, 20, theme.pearl, ax + indent, -cy + 14, 220, 28, TextAlignmentOptions.Left);
                Say(content, value, 20, theme.pearl, ax + 200, -cy + 14, aw - 200, 28, TextAlignmentOptions.Right);
            }
            void Bar(string label, float now, float max, Color fill, float cy)
            {
                Row(label, $"{now:0} / {max:0}", cy);
                var track = UIFactory.Img(label + " trilho", content, null, AnimeUITheme.Alpha(theme.pearl, 0.22f)).Place(0, 1, ax, -cy - 20, aw, 5);
                UIFactory.Img(label + " valor", track.transform, null, fill).Stretch().rectTransform.anchorMax = new Vector2(max > 0 ? Mathf.Clamp01(now / max) : 0, 1);
            }

            var (level, into, need) = PlayerStats.LevelFor(QuestManager.I.TotalXp);
            Say(content, s.CharacterName, 31, theme.pearl, ax, -57, aw, 44, TextAlignmentOptions.Left);
            var badge = UIFactory.Img("Nível", content, theme.panel, new Color(0.62f, 0.52f, 0.33f, 0.95f)).Place(0, 1, ax, -107, 76, 28);
            Say(badge.transform, $"Lv. {level}", 17, theme.pearl, 0, 0, 76, 28, TextAlignmentOptions.Center);
            Say(content, s.Class ? s.Class.displayName : "Sem classe", 20, theme.pearl, ax + 88, -107, 300, 28, TextAlignmentOptions.Left);

            Bar("HP", hp.Current, hp.max, AnimeUITheme.Hex("#4FC765"), 188);
            Bar("MP", s.Mana, s.maxMana, AnimeUITheme.Hex("#3F9FDB"), 246);
            Bar("XP", into, need, theme.gold, 304);

            Row("Ataque", $"{Game.I.player.GetComponent<PlayerCombat>().AttackDamage:0}", 392);
            Row("Velocidade", $"{Game.I.player.runSpeed + Game.I.Bonus(i => i.speed):0.0} m/s", 439);
            UIFactory.Img("Divisor ouro", content, null, AnimeUITheme.Alpha(theme.pearl, 0.2f)).Place(0, 1, ax, -478, aw, 1);
            UIFactory.Img("Moeda", content, theme.Icon("coin"), theme.gold).Place(0, 1, ax, -504, 26, 26);
            Row("Ouro", Game.I.Bag.Coins.ToString(), 517, 38);
        }

        void Quests()
        {
            var filters = new[] { "Ativas", "Concluídas", "Disponíveis" };
            for (int i = 0; i < filters.Length; i++)
            {
                int n = i;
                UIFactory.Pill(filters[i], content, theme, filters[i], i == questFilter, 18).Place(0, 1, i * 136, 0, 130, 42)
                    .onClick.AddListener(() => { questFilter = n; selectedQuest = null; Select(Tab.Quests); });
            }
            var list = QuestGameBridge.All().Where(v => questFilter == 0 ? v.Running : questFilter == 1 ? v.status == QuestStatus.Completed : v.available).ToList();
            var tracked = QuestGameBridge.TrackedQuest();
            var rows = UIFactory.Scroll("Lista", content, out var scroll);
            scroll.Place(0, 1, 0, -60, 402, 540);
            if (list.Count == 0) UIFactory.Text("Vazio", rows, theme, "Nenhuma missão aqui.", 20, theme.textSecondary).Height(40);
            var q = list.FirstOrDefault(v => v.id == selectedQuest) ?? list.FirstOrDefault();
            foreach (var v in list)
            {
                var b = UIFactory.Pill(v.title, rows, theme, $"{v.title}\n<size=70%><color=#EBD28C>{v.region}</color></size>", v == q, 20).Height(66);
                if (tracked != null && tracked.id == v.id) UIFactory.Img("Rastreada", b.transform, theme.diamond, theme.gold).Place(0, 0.5f, 14, 0, 14, 14);
                b.onClick.AddListener(() => { selectedQuest = v.id; Select(Tab.Quests); });
            }
            if (q == null) return;

            const float x = 440, w = 620;
            Say(content, q.title, 30, theme.pearl, x, 0, w, 42);
            Say(content, $"{q.region}   ·   Nível recomendado {q.level}", 19, theme.gold, x, -44, w, 28);
            Say(content, q.summary, 21, theme.textSecondary, x, -84, w, 100);
            Say(content, "Objetivos" + (string.IsNullOrEmpty(q.note) ? "" : $"  <size=80%><color=#CBD5E1>{q.note}</color></size>"), 22, theme.gold, x, -196, w, 32);
            Say(content, q.GoalsText, 20, theme.pearl, x, -232, w, 170);
            if (q.rewards != "")
            {
                Say(content, "Recompensas", 22, theme.gold, x, -420, w, 32);
                Say(content, q.rewards, 20, theme.pearl, x, -454, w, 60);
            }
            if (!q.Running) return;
            var track = UIFactory.Pill("Rastrear", content, theme, tracked?.id == q.id ? "Rastreada" : "Rastrear", true, 20).Place(0, 1, x, -546, 200, 50);
            track.interactable = tracked?.id != q.id;
            track.onClick.AddListener(() => { QuestManager.I.Track(q.id); Select(Tab.Quests); });
            if (q.story) return; // a história não pode ser abandonada
            UIFactory.Pill("Abandonar", content, theme, "Abandonar", false, 20).Place(0, 1, x + 216, -546, 200, 50)
                .onClick.AddListener(() => { QuestManager.I.Abandon(q.id); Select(Tab.Quests); });
        }

        void Map()
        {
            if (!MapUnlocked)
            {
                Say(content, "Você ainda não tem um mapa.\nConheça os moradores de Valebruma para receber um.", 24, theme.textSecondary, 0, -20, 900, 80);
                return;
            }
            const float size = 600;
            float world = Game.I.hud.mapSize;
            var map = UIFactory.Rect("Mapa", content).gameObject.AddComponent<RawImage>().Place(0, 1, 0, 0, size, size);
            map.texture = Game.I.hud.map;
            map.color = new Color(1, 1, 1, 0.92f);
            UIFactory.Img("Borda", map.transform, theme.panelLine, AnimeUITheme.Alpha(theme.gold, 0.7f)).Stretch();
            T At<T>(T c, Vector3 p, float s) where T : Component => c.Place(0, 0, p.x / world * size + size / 2 - s / 2, p.z / world * size + size / 2 - s / 2, s, s);

            foreach (var a in Game.I.Anchors)
            {
                bool known = Game.I.Discovered.Contains(a.id);
                var pin = At(UIFactory.Img(a.id, map.transform, theme.circle, known ? theme.cyan : AnimeUITheme.Alpha(theme.textSecondary, 0.6f)), a.transform.position, 26);
                UIFactory.Img("Anel", pin.transform, theme.ring, a.id == selectedPlace ? theme.gold : theme.pearl).Stretch(-4, -4, -4, -4);
                UIFactory.Text("Nome", pin.transform, theme, known ? a.displayName : "???", 17, theme.pearl, TextAlignmentOptions.Center).Place(0.5f, 0, 0, -28, 220, 24);
                pin.Clickable().onClick.AddListener(() => { selectedPlace = a.id; Select(Tab.Map); });
            }
            foreach (var t in QuestGameBridge.TrackedTargets()) At(UIFactory.Img("Objetivo", map.transform, theme.diamond, theme.gold), t, 22);
            var me = Game.I.player.transform;
            var arrow = At(UIFactory.Img("Você", map.transform, theme.arrow, theme.pearl), me.position, 26).rectTransform;
            arrow.pivot = Vector2.one / 2;
            arrow.anchoredPosition += Vector2.one * 13;
            arrow.localRotation = Quaternion.Euler(0, 0, -me.eulerAngles.y);

            var place = Game.I.Anchors.FirstOrDefault(a => a.id == selectedPlace);
            const float x = 640, w = 420;
            if (!place) Say(content, "Clique em um marcador para ver o local.", 21, theme.textSecondary, x, 0, w, 60);
            else if (!Game.I.Discovered.Contains(place.id)) Say(content, "Local desconhecido\n<size=75%><color=#CBD5E1>Explore para descobrir.</color></size>", 28, theme.pearl, x, 0, w, 80);
            else
            {
                Say(content, place.displayName, 28, theme.pearl, x, 0, w, 40);
                Say(content, place.safeZone ? "Zona segura" : "Área selvagem", 20, theme.gold, x, -42, w, 28);
                Say(content, $"{Vector3.Distance(me.position, place.transform.position):0} m de distância", 20, theme.textSecondary, x, -72, w, 28);
                var here = QuestGameBridge.All().Where(v => v.region == place.displayName && v.status != QuestStatus.Completed && (v.Running || v.available)).Select(v => v.title);
                Say(content, "<color=#EBD28C>Missões</color>\n" + (here.Any() ? string.Join("\n", here) : "Nenhuma no momento"), 20, theme.textSecondary, x, -120, w, 120);
            }
            var tracked = QuestGameBridge.TrackedQuest();
            if (tracked != null) Say(content, $"<color=#EBD28C>Rastreando</color>\n{tracked.title}\n<size=85%>{tracked.GoalsText}</size>", 20, theme.pearl, x, -300, w, 260);
        }

        void Bag()
        {
            const int columns = 6, minimum = 30;
            var items = Game.I.Bag.Items;
            int count = Mathf.Max(minimum, (items.Count + columns - 1) / columns * columns);
            var rows = UIFactory.Scroll("Grade", content, out var scroll);
            scroll.Place(0, 1, 0, 0, 620, 600);
            DestroyImmediate(rows.GetComponent<VerticalLayoutGroup>()); // a grade substitui a coluna no mesmo objeto
            var grid = rows.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(94, 94);
            grid.spacing = new Vector2(8, 8);
            for (int i = 0; i < count; i++)
            {
                var stack = i < items.Count ? items[i] : null;
                var cell = UIFactory.Panel("Espaço", rows, theme, stack != null && stack.id == selectedItem ? theme.gold : AnimeUITheme.Alpha(theme.pearl, 0.2f));
                if (stack == null) continue;
                var def = Game.I.items.FirstOrDefault(d => d.id == stack.id);
                if (def && def.icon) UIFactory.Img("Ícone", cell.transform, def.icon, Color.white).Place(0.5f, 0.5f, 0, 4, 70, 70);
                else UIFactory.Text("Nome", cell.transform, theme, Game.I.ItemName(stack.id), 15, theme.pearl, TextAlignmentOptions.Center).Stretch(6, 22, 6, 6);
                if (def && def.slot != ItemDef.Slot.Nenhum && Game.I.Equipped(def.slot) == def) UIFactory.Img("Equipado", cell.transform, theme.diamond, theme.gold).Place(0, 1, 6, -6, 16, 16);
                UIFactory.Text("Quantidade", cell.transform, theme, "x" + stack.count, 16, theme.gold, TextAlignmentOptions.Right).Place(1, 0, -10, 4, 70, 22);
                cell.Clickable().onClick.AddListener(() => { selectedItem = stack.id; Select(Tab.Bag); });
            }
            const float x = 660, w = 400;
            Say(content, $"Ouro  <color=#EBD28C>{Game.I.Bag.Coins}</color>", 22, theme.textSecondary, x, 0, w, 32);
            var chosen = items.FirstOrDefault(s => s.id == selectedItem);
            if (chosen == null)
            {
                Say(content, items.Count == 0 ? "A bolsa está vazia." : "Escolha um item para ver os detalhes.", 20, theme.textSecondary, x, -60, w, 60);
                return;
            }
            Say(content, Game.I.ItemName(chosen.id), 28, theme.pearl, x, -60, w, 40);
            Say(content, "Quantidade: " + chosen.count, 20, theme.gold, x, -102, w, 28);
            var item = Game.I.items.FirstOrDefault(d => d.id == chosen.id);
            Say(content, item?.description ?? "", 20, theme.textSecondary, x, -142, w, 200);
            if (!item || item.slot == ItemDef.Slot.Nenhum) return;
            Say(content, item.Bonuses, 22, theme.gold, x, -350, w, 100);
            UIFactory.Pill("Equipar", content, theme, Game.I.Equipped(item.slot) == item ? "Remover" : "Equipar", true, 20).Place(0, 1, x, -470, 200, 50)
                .onClick.AddListener(() => { Game.I.ToggleEquip(item); Select(Tab.Bag); });
        }

        void Skills()
        {
            for (int i = 0; i < skills.skills.Length; i++)
            {
                var s = skills.skills[i];
                var row = UIFactory.Panel(s.displayName, content, theme, AnimeUITheme.Alpha(theme.pearl, 0.2f)).Place(0, 1, 0, -i * 100, 1060, 90);
                UIFactory.Img("Círculo", row.transform, theme.circle, AnimeUITheme.Alpha(theme.slot, 0.2f)).Place(0, 0.5f, 18, 0, 64, 64);
                UIFactory.Img("Ícone", row.transform, s.icon, theme.pearl).Place(0, 0.5f, 32, 0, 36, 36);
                Say(row.transform, $"{s.displayName}  <size=75%><color=#EBD28C>[{s.key}]</color></size>", 23, theme.pearl, 104, -12, 420, 32);
                Say(row.transform, s.description, 18, theme.textSecondary, 104, -46, 640, 40);
                Say(row.transform, s.effect == SkillEffect.Unavailable ? "Em breve" : $"<color=#38BDF8>{s.manaCost:0} MP</color>   {s.cooldown:0.#} s", 20, theme.pearl, 780, -30, 256, 30, TextAlignmentOptions.TopRight);
            }
        }

        // ---------- montagem no Editor ----------

        public void Build(AnimeUITheme t, SkillBar bar)
        {
            theme = t;
            skills = bar;

            previewStudio = gameObject.AddComponent<CharacterPreviewStudio>();

            var col = UIFactory.Rect("Coluna", transform).Place(0, 0.5f, 72, -43, ButtonWidth, 640);
            column = UIPanelTransition.Add(col.gameObject.AddComponent<CanvasGroup>(), t, Vector2.up);
            buttons = new Button[Tabs.Length];
            for (int i = 0; i < Tabs.Length; i++)
            {
                var b = UIFactory.Pill(Tabs[i].name, col, t, Tabs[i].name, false, 24).Place(0, 1, 0, -16 - i * 106, ButtonWidth, 75);
                buttons[i] = b;
                var label = b.GetComponentInChildren<TextMeshProUGUI>();
                label.alignment = TextAlignmentOptions.Left;
                label.Stretch(84, 2, 14, 2);
                var icon = UIFactory.Img("Ícone", b.transform, t.Icon(Tabs[i].icon), t.textSecondary).Place(0, 0.5f, 26, 0, 34, 34);
                if (i > 0) continue;
                icon.Place(0, 0.5f, 31, 0, 24, 24); // a pessoa fica dentro de um aro
                UIFactory.Img("Aro", b.transform, t.ring, t.pearl).Place(0, 0.5f, 22, 0, 42, 42);
            }
            // Fio de luz do botão ativo até a borda do painel
            link = UIFactory.Rect("Ligação", col).Place(0, 1, ButtonWidth, -16, 87, 75);
            UIFactory.Img("Fio", link, null, AnimeUITheme.Alpha(t.cyan, 0.85f)).Place(0.5f, 0.5f, 0, 0, 87, 2);
            UIFactory.Img("Brilho", link, t.glowRadial, AnimeUITheme.Alpha(t.cyan, 0.8f)).Place(1, 0.5f, 22, 0, 44, 44);
            UIFactory.Img("Nó", link, t.circle, t.pearl).Place(1, 0.5f, 5, 0, 10, 10);

            var p = UIFactory.Panel("Painel", transform, t, AnimeUITheme.Alpha(t.gold, 0.5f)).Place(0, 0.5f, 498, -43, 1336, 850);
            p.color = new Color(0.09f, 0.115f, 0.15f, 0.95f); // mais fechado que o HUD: o cenário só aparece de leve
            p.raycastTarget = true;
            panel = UIPanelTransition.Add(p, t, Vector2.right);

            // Filigrana nos 4 cantos; o pivô no centro mantém cada uma dentro do painel ao girar
            for (int i = 0; i < 4; i++)
            {
                float ax = i == 1 || i == 2 ? 1 : 0, ay = i < 2 ? 1 : 0;
                var c = UIFactory.Img("Filigrana", p.transform, t.cornerFiligree, AnimeUITheme.Alpha(t.gold, 0.5f)).Place(ax, ay, ax == 0 ? 30 : -30, ay == 0 ? 30 : -30, 36, 36).rectTransform;
                c.pivot = Vector2.one / 2;
                c.localRotation = Quaternion.Euler(0, 0, -90 * i);
            }

            UIFactory.Img("Estrela", p.transform, t.star4, t.gold).Place(0, 1, 44, -41, 26, 26);
            title = UIFactory.Text("Título", p.transform, t, "Menu", 32, t.pearl).Place(0, 1, 88, -30, 700, 48);
            closeButton = UIFactory.Img("Fechar", p.transform, t.Icon("close"), t.pearl).Place(1, 1, -45, -41, 28, 28).Clickable();

            UIFactory.Img("Linha", p.transform, null, AnimeUITheme.Alpha(t.gold, 0.55f)).Place(0.5f, 1, 0, -98, 1250, 1.5f);
            foreach (float side in new[] { 0f, 1f })
                UIFactory.Img("Ponta", p.transform, t.diamond, t.gold).Place(side, 1, side == 0 ? 38 : -38, -94, 9, 9);

            // as abas foram desenhadas em 1060x618; a escala as leva ao painel maior
            content = UIFactory.Rect("Conteúdo", p.transform).Place(0, 1, 60, -118, 1060, 618);
            content.localScale = Vector3.one * 1.13f;

            settings = UIFactory.Rect("Configurações", p.transform).Place(0, 1, 60, -118, 1060, 618).gameObject;
            settings.transform.localScale = content.localScale;
            UIFactory.Rect("Opções", settings.transform).Place(0, 1, 0, -10, 640, 510).gameObject.AddComponent<OptionsPanelUI>().Build(t);
            save = UIFactory.Pill("Salvar jogo", settings.transform, t, "Salvar jogo", true).Place(0, 0, 0, 30, 220, 54);
            toMenu = UIFactory.Pill("Menu principal", settings.transform, t, "Salvar e ir ao menu").Place(0, 0, 240, 30, 280, 54);
            quit = UIFactory.Pill("Sair", settings.transform, t, "Salvar e sair").Place(0, 0, 540, 30, 220, 54);
            settings.SetActive(false);
        }
    }
}
