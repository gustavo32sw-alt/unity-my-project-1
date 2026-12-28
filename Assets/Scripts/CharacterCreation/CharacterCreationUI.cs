using Eldren.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Eldren.Characters
{
    /// Tela de criação: classe à esquerda, aparência à direita, personagem no centro, nome e início no rodapé.
    public class CharacterCreationUI : MonoBehaviour
    {
        static readonly string[] Tabs = { "Aparência", "Cabelo", "Olhos", "Traje" };

        [SerializeField] AnimeUITheme theme;
        [SerializeField] CharacterClassDefinition[] classes;
        [SerializeField] Eldren.Combat.ClassWeapon hero; // o personagem do jogo, vestido conforme a classe
        [SerializeField] CharacterTurntable turntable;
        [SerializeField] Button back, random, start;
        [SerializeField] Button[] cards, tabs, options, swatches;
        [SerializeField] Slider height, build;
        [SerializeField] TMP_InputField nameField;
        [SerializeField] TextMeshProUGUI warning;

        readonly CharacterCustomizationData data = new CharacterCustomizationData();
        CharacterAppearanceApplier applier;
        int tab;

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            data.classId = classes[0].classId;
            applier = hero.GetComponentInChildren<Animator>().gameObject.AddComponent<CharacterAppearanceApplier>();
            back.onClick.AddListener(() => SceneFader.Load(SceneFader.MainMenu));
            random.onClick.AddListener(Randomize);
            start.onClick.AddListener(Begin);
            for (int i = 0; i < cards.Length; i++) { int n = i; cards[i].onClick.AddListener(() => { data.classId = classes[n].classId; Refresh(); }); }
            for (int i = 0; i < tabs.Length; i++) { int n = i; tabs[i].onClick.AddListener(() => { tab = n; Refresh(); }); }
            for (int i = 0; i < options.Length; i++) { int n = i; options[i].onClick.AddListener(() => Choose(n)); }
            for (int i = 0; i < swatches.Length; i++) { int n = i; swatches[i].onClick.AddListener(() => { ColorChoice = ColorChoice == n && tab != 2 ? -1 : n; Refresh(); }); }
            height.onValueChanged.AddListener(v => { data.height = v; applier.Apply(data); });
            build.onValueChanged.AddListener(v => { data.build = v; applier.Apply(data); });
            nameField.onValueChanged.AddListener(v => { data.characterName = v.Trim(); warning.text = ""; });
            warning.text = "";
            Refresh();
        }

        int Option
        {
            get => tab == 0 ? data.body : tab == 1 ? data.hair : tab == 2 ? data.eyes : data.outfit;
            set { if (tab == 0) data.body = value; else if (tab == 1) data.hair = value; else if (tab == 2) data.eyes = value; else data.outfit = value; }
        }

        /// Menos nos olhos, clicar de novo na mesma cor volta à original.
        int ColorChoice
        {
            get => tab == 0 ? data.bodyColor : tab == 1 ? data.hairColor : tab == 2 ? data.eyeColor : data.outfitColor;
            set { if (tab == 0) data.bodyColor = value; else if (tab == 1) data.hairColor = value; else if (tab == 2) data.eyeColor = value; else data.outfitColor = value; }
        }

        void Choose(int n)
        {
            Option = n;
            if (tab == 0) // as silhuetas são pontos de partida para os sliders
            {
                data.height = new[] { 0.5f, 0.6f, 0.75f, 0.4f }[n];
                data.build = new[] { 0.5f, 0.1f, 0.65f, 1f }[n];
            }
            Refresh();
        }

        void Randomize()
        {
            int colors = CharacterAppearanceApplier.Swatches.Length;
            data.classId = classes[Random.Range(0, classes.Length)].classId;
            data.body = Random.Range(0, 4);
            data.hair = Random.Range(0, 4);
            data.eyes = Random.Range(0, 4);
            data.outfit = Random.Range(0, 4);
            data.bodyColor = Random.Range(-1, colors);
            data.hairColor = Random.Range(0, colors);
            data.eyeColor = Random.Range(0, colors);
            data.outfitColor = Random.Range(-1, colors);
            data.height = Random.value;
            data.build = Random.value;
            Refresh();
        }

        void Refresh()
        {
            var off = AnimeUITheme.Alpha(theme.pearl, 0.3f);
            for (int i = 0; i < cards.Length; i++) Mark(cards[i], classes[i].classId == data.classId ? theme.gold : off);
            for (int i = 0; i < tabs.Length; i++) Mark(tabs[i], i == tab ? theme.cyan : off);
            var names = tab == 0 ? CharacterAppearanceApplier.Bodies : tab == 1 ? CharacterAppearanceApplier.Hair : tab == 2 ? CharacterAppearanceApplier.Eyes : CharacterAppearanceApplier.Outfits;
            for (int i = 0; i < options.Length; i++)
            {
                options[i].Label(names[i]);
                Mark(options[i], i == Option ? theme.gold : off);
            }
            for (int i = 0; i < swatches.Length; i++) swatches[i].transform.Find("Borda").GetComponent<Image>().color = i == ColorChoice ? theme.gold : off;
            height.SetValueWithoutNotify(data.height);
            build.SetValueWithoutNotify(data.build);
            applier.Apply(data);
            hero.Dress(data.classId);
            turntable.Focus(tab == 1 || tab == 2);
        }

        static void Mark(Button b, Color c) => b.transform.Find("Borda").GetComponent<Image>().color = c;

        void Begin()
        {
            string error = CharacterSaveService.NameError(nameField.text);
            warning.text = error ?? "";
            if (error != null) return;
            data.characterName = nameField.text.Trim();
            start.interactable = false;
            CharacterSaveService.BeginJourney(data);
            SceneFader.Load(SceneFader.World);
        }

        // ---------- montagem no Editor ----------

        public void Build(AnimeUITheme t, CharacterClassDefinition[] all, CharacterTurntable table, Eldren.Combat.ClassWeapon character)
        {
            theme = t;
            classes = all;
            hero = character;
            turntable = table;
            UIFactory.Text("Título", transform, t, "Criação de Personagem", 40, t.pearl, TextAlignmentOptions.Center).Place(0.5f, 1, 0, -36, 800, 54);
            UIFactory.Img("Linha", transform, null, AnimeUITheme.Alpha(t.gold, 0.8f)).Place(0.5f, 1, 0, -96, 300, 2);
            back = UIFactory.Pill("Voltar", transform, t, "Voltar", false, 20).Place(0, 1, 48, -40, 140, 46);
            random = UIFactory.Pill("Aleatorizar", transform, t, "Aleatorizar", false, 20).Place(1, 1, -48, -40, 190, 46);
            UIFactory.Img("Ícone", random.transform, t.Icon("dice"), t.gold).Place(0, 0.5f, 14, 0, 22, 22);

            cards = new Button[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                var c = UIFactory.Panel(all[i].displayName, transform, t).Place(0, 0.5f, 48, 232 - i * 152, 400, 138);
                UIFactory.Img("Ícone", c.transform, all[i].icon, t.cyan).Place(0, 0.5f, 22, 0, 60, 60);
                UIFactory.Text("Nome", c.transform, t, all[i].displayName, 24, t.pearl).Place(0, 1, 102, -12, 280, 32);
                UIFactory.Text("Descrição", c.transform, t, all[i].description, 16, t.textSecondary, TextAlignmentOptions.TopLeft).Place(0, 1, 102, -44, 284, 58);
                UIFactory.Text("Atributos", c.transform, t, $"<color=#7CE84F>HP {all[i].baseHealth:0}</color>   <color=#38BDF8>MP {all[i].baseMana:0}</color>", 17, t.pearl).Place(0, 0, 102, 8, 280, 26);
                cards[i] = c.Clickable();
            }

            var right = UIFactory.Panel("Painel de aparência", transform, t).Place(1, 0.5f, -48, 0, 460, 640);
            right.raycastTarget = true;
            tabs = new Button[4];
            for (int i = 0; i < 4; i++) tabs[i] = UIFactory.Pill(Tabs[i], right.transform, t, Tabs[i], false, 17).Place(0, 1, 20 + i * 106, -20, 102, 42);
            options = new Button[4];
            for (int i = 0; i < 4; i++)
            {
                var o = UIFactory.Pill("Opção " + (i + 1), right.transform, t, "", false, 18).Place(0, 1, 20 + i % 2 * 214, -86 - i / 2 * 126, 206, 116);
                o.GetComponentInChildren<TextMeshProUGUI>().Stretch(8, 8, 8, 78);
                UIFactory.Img("Silhueta", o.transform, t.Icon("person"), AnimeUITheme.Alpha(t.cyan, 0.8f)).Place(0.5f, 1, 0, -12, 60, 60);
                options[i] = o;
            }
            UIFactory.Text("Cor", right.transform, t, "Cor", 19, t.textSecondary).Place(0, 1, 24, -350, 200, 28);
            var colors = CharacterAppearanceApplier.Swatches;
            swatches = new Button[colors.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                var s = UIFactory.Img("Cor " + (i + 1), right.transform, t.circle, colors[i]).Place(0, 1, 22 + i * 60, -386, 50, 50);
                UIFactory.Img("Borda", s.transform, t.ring, t.pearl).Stretch(-3, -3, -3, -3);
                swatches[i] = s.Clickable();
                // a cor mostrada tem de ser a cor aplicada
                var tint = swatches[i].colors;
                tint.normalColor = tint.selectedColor = Color.white;
                swatches[i].colors = tint;
            }
            UIFactory.Text("Altura", right.transform, t, "Altura", 19, t.textSecondary).Place(0, 1, 24, -470, 100, 30);
            height = UIFactory.Slider("Slider altura", right.transform, t, 0, 1, 0.5f).Place(0, 1, 130, -470, 300, 30);
            UIFactory.Text("Porte", right.transform, t, "Porte", 19, t.textSecondary).Place(0, 1, 24, -530, 100, 30);
            build = UIFactory.Slider("Slider porte", right.transform, t, 0, 1, 0.5f).Place(0, 1, 130, -530, 300, 30);
            UIFactory.Text("Dica", right.transform, t, "Arraste no centro para girar", 16, t.textSecondary, TextAlignmentOptions.Center).Place(0.5f, 0, 0, 18, 400, 26);

            var box = UIFactory.Panel("Nome", transform, t, AnimeUITheme.Alpha(t.gold, 0.6f)).Place(0.5f, 0, -150, 56, 420, 60);
            nameField = Field(box, t);
            warning = UIFactory.Text("Aviso", transform, t, "Aviso", 18, t.danger, TextAlignmentOptions.Center).Place(0.5f, 0, -150, 120, 620, 28);
            start = UIFactory.Pill("Iniciar Jornada", transform, t, "Iniciar Jornada", true, 24).Place(0.5f, 0, 215, 56, 280, 60);
        }

        static TMP_InputField Field(Image box, AnimeUITheme t)
        {
            box.raycastTarget = true;
            var f = box.gameObject.AddComponent<TMP_InputField>();
            var area = UIFactory.Rect("Área", box.transform).Stretch(24, 6, 24, 6);
            area.gameObject.AddComponent<RectMask2D>();
            var hint = UIFactory.Text("Dica", area, t, "Nome do Aventureiro", 24, AnimeUITheme.Alpha(t.textSecondary, 0.7f)).Stretch();
            var text = UIFactory.Text("Texto", area, t, "", 24, t.pearl).Stretch();
            text.textWrappingMode = TextWrappingModes.NoWrap;
            f.targetGraphic = box;
            f.textViewport = area;
            f.textComponent = text;
            f.placeholder = hint;
            f.fontAsset = t.font;
            f.pointSize = 24;
            f.characterLimit = 16;
            f.caretColor = t.cyan;
            f.customCaretColor = true;
            f.selectionColor = AnimeUITheme.Alpha(t.cyan, 0.35f);
            return f;
        }
    }
}
