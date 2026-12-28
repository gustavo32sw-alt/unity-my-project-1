using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Eldren.UI
{
    /// Rótulo de local no mundo: gira para a câmera e some com a distância.
    public class WorldHubLabel : MonoBehaviour
    {
        public float fadeStart = 32, fadeEnd = 48;
        public float turnSpeed = 10;
        [Tooltip("Mais perto que isto o rótulo encolhe, para não tomar a tela")]
        public float fullSizeDistance = 14;

        [SerializeField] TextMeshProUGUI label;
        [SerializeField] CanvasGroup group;
        [SerializeField] Canvas canvas;

        Vector3 size;

        void Awake() => size = transform.localScale;

        public void SetText(string title, string subtitle = "")
        {
            label.text = string.IsNullOrEmpty(subtitle) ? title : $"{title}\n<size=70%><color=#EBD28C>{subtitle}</color></size>";
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (!cam) return;
            var away = transform.position - cam.transform.position;
            float alpha = Mathf.InverseLerp(fadeEnd, fadeStart, away.magnitude);
            bool visible = alpha > 0;
            if (visible && !canvas.enabled) transform.rotation = cam.transform.rotation; // reaparece já virado
            canvas.enabled = visible;
            if (!visible) return;
            group.alpha = alpha;
            transform.localScale = size * Mathf.Min(1, away.magnitude / fullSizeDistance);
            transform.rotation = Quaternion.Slerp(transform.rotation, cam.transform.rotation, turnSpeed * Time.unscaledDeltaTime);
        }

        public static WorldHubLabel Create(AnimeUITheme t)
        {
            var c = UIFactory.WorldCanvas("PF_WorldHubLabel", 600, 160);
            var l = c.gameObject.AddComponent<WorldHubLabel>();
            l.canvas = c;
            l.group = c.GetComponent<CanvasGroup>();
            var pill = UIFactory.Img("Fundo", c.transform, t.panel, AnimeUITheme.Alpha(t.glass, 0.6f)).Place(0.5f, 0.5f, 0, 0, 0, 0);
            var h = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(34, 34, 12, 14);
            h.childControlWidth = h.childControlHeight = true;
            var fit = pill.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var line = UIFactory.Img("Borda", pill.transform, t.panelLine, AnimeUITheme.Alpha(t.gold, 0.7f)).Stretch();
            line.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            l.label = UIFactory.Text("Texto", pill.transform, t, "Local", 48, t.pearl, TextAlignmentOptions.Center);
            l.label.textWrappingMode = TextWrappingModes.NoWrap;
            return l;
        }
    }
}
