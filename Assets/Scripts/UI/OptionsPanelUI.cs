using System;
using System.Linq;
using Eldren.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Eldren.UI
{
    /// Som, mouse e gráficos. O mesmo painel serve aos dois menus.
    public class OptionsPanelUI : MonoBehaviour
    {
        enum Row { Resolution, Display, Preset, Shadows, Bloom, Ssao, VSync, Fps }
        static readonly string[] RowNames = { "Resolução", "Modo de tela", "Qualidade gráfica", "Sombras", "Bloom", "Oclusão (SSAO)", "VSync", "Limite de FPS" };

        static readonly (FullScreenMode mode, string name)[] Displays =
            { (FullScreenMode.ExclusiveFullScreen, "Tela cheia"), (FullScreenMode.FullScreenWindow, "Sem bordas"), (FullScreenMode.Windowed, "Janela") };
        static readonly int[] FpsLimits = { 30, 60, 120, -1 };

        [SerializeField] Slider volume, sensitivity;
        [SerializeField] TextMeshProUGUI volumeText, sensitivityText;
        [SerializeField] Button[] back, next; // na ordem de Row
        [SerializeField] TextMeshProUGUI[] values;

        Resolution[] resolutions;
        int resolution, display;

        void Start()
        {
            resolutions = Screen.resolutions.GroupBy(r => (r.width, r.height)).Select(g => g.Last()).ToArray();
            resolution = Array.FindIndex(resolutions, r => r.width == Screen.width && r.height == Screen.height);
            if (resolution < 0) resolution = resolutions.Length - 1;
            display = Mathf.Max(0, Array.FindIndex(Displays, d => d.mode == Screen.fullScreenMode));
            volume.SetValueWithoutNotify(GameSettings.Volume);
            sensitivity.SetValueWithoutNotify(GameSettings.Sensitivity);
            volume.onValueChanged.AddListener(v => { GameSettings.Volume = v; Refresh(); });
            sensitivity.onValueChanged.AddListener(v => { GameSettings.Sensitivity = v; Refresh(); });
            for (int i = 0; i < values.Length; i++)
            {
                var row = (Row)i;
                back[i].onClick.AddListener(() => Step(row, -1));
                next[i].onClick.AddListener(() => Step(row, 1));
            }
            Refresh();
        }

        void Step(Row row, int d)
        {
            int Move(int value, int count) => Mathf.Clamp(value + d, 0, count - 1);
            switch (row)
            {
                case Row.Resolution:
                    if (resolutions.Length == 0) return;
                    resolution = Move(resolution, resolutions.Length);
                    ApplyScreen();
                    break;
                case Row.Display: display = Move(display, Displays.Length); ApplyScreen(); break;
                case Row.Preset: GraphicsQualityManager.CurrentPreset = Move(GraphicsQualityManager.CurrentPreset, GraphicsQualityManager.Presets.Length); break;
                case Row.Shadows: GraphicsQualityManager.Shadows = Move(GraphicsQualityManager.Shadows, GraphicsQualityManager.Presets.Length + 1); break;
                case Row.Bloom: GraphicsQualityManager.Bloom = !GraphicsQualityManager.Bloom; break;
                case Row.Ssao: GraphicsQualityManager.Ssao = !GraphicsQualityManager.Ssao; break;
                case Row.VSync: GraphicsQualityManager.VSync = !GraphicsQualityManager.VSync; break;
                case Row.Fps: GraphicsQualityManager.FpsLimit = FpsLimits[Move(Mathf.Max(0, Array.IndexOf(FpsLimits, GraphicsQualityManager.FpsLimit)), FpsLimits.Length)]; break;
            }
            Refresh();
        }

        void ApplyScreen()
        {
            if (resolutions.Length > 0) Screen.SetResolution(resolutions[resolution].width, resolutions[resolution].height, Displays[display].mode);
            else Screen.fullScreenMode = Displays[display].mode;
        }

        void Refresh()
        {
            static string OnOff(bool on) => on ? "Ligado" : "Desligado";
            int shadows = GraphicsQualityManager.Shadows, fps = GraphicsQualityManager.FpsLimit;
            void Show(Row row, string text) => values[(int)row].text = text;
            volumeText.text = $"{GameSettings.Volume * 100:0}%";
            sensitivityText.text = $"{GameSettings.Sensitivity:0.0}x";
            Show(Row.Resolution, resolutions.Length > 0 ? $"{resolutions[resolution].width} x {resolutions[resolution].height}" : "-");
            Show(Row.Display, Displays[display].name);
            Show(Row.Preset, GraphicsQualityManager.Presets[GraphicsQualityManager.CurrentPreset].name);
            Show(Row.Shadows, shadows == 0 ? "Desligadas" : GraphicsQualityManager.Presets[shadows - 1].name);
            Show(Row.Bloom, OnOff(GraphicsQualityManager.Bloom));
            Show(Row.Ssao, OnOff(GraphicsQualityManager.Ssao));
            Show(Row.VSync, OnOff(GraphicsQualityManager.VSync));
            Show(Row.Fps, GraphicsQualityManager.VSync ? "Pelo VSync" : fps < 0 ? "Ilimitado" : $"{fps}");
            back[(int)Row.Fps].interactable = next[(int)Row.Fps].interactable = !GraphicsQualityManager.VSync;
        }

        public void Build(AnimeUITheme t)
        {
            RectTransform NewRow(string name, int i)
            {
                var r = UIFactory.Rect(name, transform).Place(0, 1, 0, -i * 51, 640, 46);
                UIFactory.Text("Nome", r, t, name, 22, t.pearl).Place(0, 0.5f, 0, 0, 250, 40);
                return r;
            }
            Slider Slide(string name, int i, float min, float max, out TextMeshProUGUI value)
            {
                var r = NewRow(name, i);
                value = UIFactory.Text("Valor", r, t, "", 20, t.gold, TextAlignmentOptions.Right).Place(1, 0.5f, 0, 0, 80, 40);
                return UIFactory.Slider("Slider", r, t, min, max, 1).Place(0, 0.5f, 250, 0, 300, 28);
            }
            volume = Slide("Volume geral", 0, 0, 1, out volumeText);
            sensitivity = Slide("Sensibilidade do mouse", 1, 0.2f, 3, out sensitivityText);
            back = new Button[RowNames.Length];
            next = new Button[RowNames.Length];
            values = new TextMeshProUGUI[RowNames.Length];
            for (int i = 0; i < RowNames.Length; i++)
            {
                var r = NewRow(RowNames[i], i + 2);
                back[i] = UIFactory.Pill("Anterior", r, t, "<").Place(0, 0.5f, 250, 0, 48, 44);
                next[i] = UIFactory.Pill("Próximo", r, t, ">").Place(1, 0.5f, 0, 0, 48, 44);
                values[i] = UIFactory.Text("Valor", r, t, "", 20, t.gold, TextAlignmentOptions.Center).Place(0, 0.5f, 306, 0, 278, 40);
            }
        }
    }
}
