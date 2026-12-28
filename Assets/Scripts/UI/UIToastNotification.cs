using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Eldren.UI
{
    /// Aviso no topo central: área descoberta, missão aceita, objetivo e conclusão. Um por vez, em fila.
    public class UIToastNotification : MonoBehaviour
    {
        [SerializeField] TextMeshProUGUI title, subtitle;
        [SerializeField] UIPanelTransition panel;

        Queue<(string title, string subtitle)> queue = new Queue<(string, string)>(), held = new Queue<(string, string)>();
        float hideAt, nextAt;

        public void Show(string text, string sub = "") => queue.Enqueue((text, sub));

        /// Menu aberto: o aviso na tela some e os da fila esperam; só aparecem os do próprio menu.
        public void Hold(bool on)
        {
            hideAt = 0;
            (queue, held) = (held, queue);
            if (!on) held.Clear();
        }

        void Update()
        {
            if (panel.Visible)
            {
                // com fila, cada aviso fica menos tempo, para não atrasar o seguinte
                if (Time.unscaledTime < (queue.Count > 0 ? hideAt - 1.5f : hideAt)) return;
                panel.Show(false);
                nextAt = Time.unscaledTime + panel.duration;
                return;
            }
            if (queue.Count == 0 || Time.unscaledTime < nextAt) return;
            var (text, sub) = queue.Dequeue();
            title.text = text;
            subtitle.text = sub;
            subtitle.gameObject.SetActive(!string.IsNullOrEmpty(sub));
            panel.Show(true);
            hideAt = Time.unscaledTime + 3;
        }

        public void Build(AnimeUITheme t)
        {
            var p = UIFactory.Panel("Aviso", transform, t, AnimeUITheme.Alpha(t.gold, 0.72f)).Place(0.5f, 1, 0, -96, 580, 0);
            UIFactory.Column(p.rectTransform, 4, 44, 14);
            // Ornamentos Genshin Impact (linhas douradas laterais + estrela 4 pontas)
            var lineL = UIFactory.Img("LinhaEsq", p.transform, null, AnimeUITheme.Alpha(t.gold, 0.75f)).Place(0, 0.5f, 16, 0, 56, 1.5f);
            lineL.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var lineR = UIFactory.Img("LinhaDir", p.transform, null, AnimeUITheme.Alpha(t.gold, 0.75f)).Place(1, 0.5f, -16, 0, 56, 1.5f);
            lineR.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            title = UIFactory.Text("Título", p.transform, t, "Valebruma", 26, t.pearl, TextAlignmentOptions.Center);
            subtitle = UIFactory.Text("Subtítulo", p.transform, t, "Área descoberta", 16, t.gold, TextAlignmentOptions.Center);
            foreach (float side in new[] { 0f, 1f })
            {
                var d = UIFactory.Img("Estrela", p.transform, t.star4 ? t.star4 : t.diamond, t.gold).Place(side, 0.5f, side == 0 ? 16 : -16, 0, 14, 14);
                d.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            }
            panel = UIPanelTransition.Add(p, t, Vector2.up);
        }
    }
}
