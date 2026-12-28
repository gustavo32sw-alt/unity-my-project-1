using Eldren.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Eldren.Quests
{
    /// Painel da missão rastreada, abaixo do minimapa. Recolhe no botão ou na tecla T.
    public class QuestTrackerUI : MonoBehaviour
    {
        [SerializeField] TextMeshProUGUI title, goals;
        [SerializeField] Button toggle;
        [SerializeField] RectTransform chevron;
        [SerializeField] GameObject panel;

        bool collapsed;
        float nextRefresh;

        void Start() => toggle.onClick.AddListener(Toggle);

        void Toggle()
        {
            collapsed = !collapsed;
            chevron.localRotation = Quaternion.Euler(0, 0, collapsed ? 90 : 180);
            nextRefresh = 0;
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame && !HudController.I.Blocking) Toggle();
            if (Time.unscaledTime < nextRefresh || Game.I.Quests == null) return;
            nextRefresh = Time.unscaledTime + 0.25f;
            var v = QuestGameBridge.TrackedQuest();
            panel.SetActive(v != null);
            if (v == null) return;
            title.text = v.title;
            goals.gameObject.SetActive(!collapsed);
            goals.text = !v.story && v.status == QuestStatus.ReadyToTurnIn
                ? $"<color=#EBD28C>{v.note}</color>"
                : (string.IsNullOrEmpty(v.note) ? "" : $"<i>{v.note}</i>\n") + v.GoalsText;
        }

        public void Build(AnimeUITheme t)
        {
            var p = UIFactory.Panel("Rastreador", transform, t, AnimeUITheme.Alpha(t.gold, 0.45f)).Place(1, 1, -28, -284, 320, 0);
            panel = p.gameObject;
            var col = UIFactory.Column(p.rectTransform, 6, 0, 14);
            col.padding = new RectOffset(42, 38, 12, 14);

            // Barra vertical dourada à esquerda (assinatura Genshin)
            var accentBar = UIFactory.Img("BarraLateral", p.transform, null, AnimeUITheme.Alpha(t.gold, 0.85f)).Place(0, 0.5f, 6, 0, 3, 0);
            accentBar.rectTransform.anchorMin = new Vector2(0, 0.12f);
            accentBar.rectTransform.anchorMax = new Vector2(0, 0.88f);
            accentBar.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            title = UIFactory.Text("Título", p.transform, t, "Missão", 20, t.gold);
            goals = UIFactory.Text("Objetivos", p.transform, t, "", 17, t.pearl);
            var d = UIFactory.Img("Estrela", p.transform, t.star4 ? t.star4 : t.diamond, t.gold).Place(0, 1, 16, -18, 16, 16);
            d.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            var hit = UIFactory.Img("Recolher", p.transform, t.circle, AnimeUITheme.Alpha(t.slot, 0.85f)).Place(1, 1, -10, -12, 26, 26);
            hit.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UIFactory.Img("Anel", hit.transform, t.ring, AnimeUITheme.Alpha(t.gold, 0.5f)).Stretch();
            toggle = hit.Clickable();
            chevron = UIFactory.Img("Seta", hit.transform, t.arrow, t.pearl).Place(0.5f, 0.5f, 0, 0, 11, 11).rectTransform;
            chevron.localRotation = Quaternion.Euler(0, 0, 180);
        }
    }
}
