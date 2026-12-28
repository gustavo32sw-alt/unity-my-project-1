using Eldren.Characters;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Eldren.UI
{
    /// Menu principal: pilha à direita e câmera girando devagar no panorama de Valebruma.
    public class MainMenuUI : MonoBehaviour
    {
        public Transform panoramaCamera;
        public float degreesPerSecond = 1.5f;

        [SerializeField] Button resume, create, servers, options, quit, closeServers, closeOptions, confirmNew, cancelNew;
        [SerializeField] UIPanelTransition serversPanel, optionsPanel, confirmPanel;

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            GameSettings.Apply();
            bool saved = CharacterSaveService.HasSave;
            resume.interactable = saved;
            resume.onClick.AddListener(() => SceneFader.Load(SceneFader.World));
            create.onClick.AddListener(() =>
            {
                if (saved) Only(confirmPanel);
                else SceneFader.Load(SceneFader.Creation);
            });
            confirmNew.onClick.AddListener(() => SceneFader.Load(SceneFader.Creation));
            servers.onClick.AddListener(() => Only(serversPanel));
            options.onClick.AddListener(() => Only(optionsPanel));
            foreach (var b in new[] { closeServers, closeOptions, cancelNew }) b.onClick.AddListener(() => Only(null));
            quit.onClick.AddListener(Application.Quit);
        }

        void Only(UIPanelTransition panel)
        {
            foreach (var p in new[] { serversPanel, optionsPanel, confirmPanel }) p.Show(p == panel && !p.Visible);
        }

        void Update()
        {
            if (panoramaCamera) panoramaCamera.Rotate(0, degreesPerSecond * Time.deltaTime, 0, Space.World);
        }

        public void Build(AnimeUITheme t)
        {
            var title = UIFactory.Text("Título", transform, t, "VALE DE ELDREN", 64, t.pearl, TextAlignmentOptions.Right).Place(1, 1, -110, -150, 800, 80);
            title.characterSpacing = 8;
            UIFactory.Img("Linha", transform, null, AnimeUITheme.Alpha(t.gold, 0.8f)).Place(1, 1, -110, -240, 420, 2);

            Button Item(string label, int i, bool accent = false)
            {
                var b = UIFactory.Pill(label, transform, t, label, accent, 26).Place(1, 0.5f, -110, 110 - i * 82, 420, 64);
                UIFactory.Img("Losango", b.transform, t.diamond, accent ? t.gold : t.cyan).Place(0, 0.5f, 26, 0, 14, 14);
                return b;
            }
            resume = Item("Continuar", 0, true);
            create = Item("Novo Jogo", 1);
            servers = Item("Servidores", 2);
            options = Item("Opções", 3);
            quit = Item("Sair", 4);

            UIPanelTransition Modal(string name, float h, out Button close, string closeLabel)
            {
                var p = UIFactory.Panel(name, transform, t, AnimeUITheme.Alpha(t.gold, 0.6f)).Place(0.5f, 0.5f, -220, 0, 760, h);
                p.color = AnimeUITheme.Alpha(t.glass, 0.92f);
                p.raycastTarget = true;
                UIFactory.Text("Título", p.transform, t, name, 32, t.gold).Place(0, 1, 60, -34, 600, 44);
                close = UIFactory.Pill(closeLabel, p.transform, t, closeLabel).Place(1, 0, -50, 34, 200, 52);
                return UIPanelTransition.Add(p, t, Vector2.right);
            }

            serversPanel = Modal("Servidores", 440, out closeServers, "Fechar");
            var rows = new[] { ("Valebruma", "Online", "24 ms", t.hpTop), ("Pedraluz", "Cheio", "31 ms", t.gold), ("Kael'Thar", "Manutenção", "-", t.danger) };
            for (int i = 0; i < rows.Length; i++)
            {
                var r = UIFactory.Panel(rows[i].Item1, serversPanel.transform, t, AnimeUITheme.Alpha(t.pearl, 0.2f)).Place(0.5f, 1, 0, -100 - i * 68, 660, 56);
                UIFactory.Img("Estado", r.transform, t.circle, rows[i].Item4).Place(0, 0.5f, 24, 0, 14, 14);
                UIFactory.Text("Nome", r.transform, t, rows[i].Item1, 22, t.pearl).Place(0, 0.5f, 56, 0, 260, 40);
                UIFactory.Text("Situação", r.transform, t, rows[i].Item2, 20, t.textSecondary).Place(0, 0.5f, 330, 0, 180, 40);
                UIFactory.Text("Ping", r.transform, t, rows[i].Item3, 20, t.textSecondary, TextAlignmentOptions.Right).Place(1, 0.5f, -28, 0, 100, 40);
            }
            // lista de demonstração: ainda não existe rede no projeto
            UIFactory.Text("Nota", serversPanel.transform, t, "Demonstração: o jogo ainda é offline.", 18, t.textSecondary).Place(0, 0, 60, 44, 420, 30);

            optionsPanel = Modal("Opções", 750, out closeOptions, "Fechar");
            UIFactory.Rect("Opções", optionsPanel.transform).Place(0, 1, 60, -100, 640, 510).gameObject.AddComponent<OptionsPanelUI>().Build(t);

            confirmPanel = Modal("Começar de novo?", 300, out cancelNew, "Cancelar");
            UIFactory.Text("Aviso", confirmPanel.transform, t, "O personagem e o progresso atuais serão substituídos ao iniciar a jornada. Uma cópia do save anterior fica guardada.", 22, t.pearl, TextAlignmentOptions.TopLeft)
                .Place(0, 1, 60, -96, 640, 100);
            confirmNew = UIFactory.Pill("Criar personagem", confirmPanel.transform, t, "Criar personagem", true).Place(1, 0, -270, 34, 260, 52);
        }
    }
}
