using UnityEngine;

namespace Eldren.UI
{
    /// Fade + deslize leve, em tempo real (funciona com o jogo pausado).
    [RequireComponent(typeof(CanvasGroup))]
    public class UIPanelTransition : MonoBehaviour
    {
        public float duration = 0.2f;
        [Tooltip("De onde o painel desliza ao abrir")]
        public Vector2 offset = new Vector2(0, -28);
        public bool startHidden = true;

        CanvasGroup group;
        RectTransform rect;
        Vector2 home;
        float t;

        public bool Visible { get; private set; }

        void Awake() => Init();

        void Init()
        {
            if (group) return;
            group = GetComponent<CanvasGroup>();
            rect = (RectTransform)transform;
            home = rect.anchoredPosition;
            Visible = !startHidden;
            t = Visible ? 1 : 0;
            Apply();
        }

        public void Show(bool visible, bool instant = false)
        {
            Init();
            Visible = visible;
            if (instant) t = visible ? 1 : 0;
            Apply();
        }

        void Update()
        {
            float goal = Visible ? 1 : 0;
            if (t == goal) return;
            t = Mathf.MoveTowards(t, goal, Time.unscaledDeltaTime / Mathf.Max(0.01f, duration));
            Apply();
        }

        void Apply()
        {
            float e = 1 - (1 - t) * (1 - t);
            group.alpha = e;
            // fechando já não aceita clique
            group.interactable = group.blocksRaycasts = Visible;
            rect.anchoredPosition = home + offset * (1 - e);
        }

        public static UIPanelTransition Add(Component c, AnimeUITheme theme, Vector2 direction, bool hidden = true)
        {
            var p = c.gameObject.AddComponent<UIPanelTransition>();
            p.duration = theme.fadeTime;
            p.offset = direction * theme.slide;
            p.startHidden = hidden;
            // Garante estado limpo já no Edit Mode para não sobrepor painéis na cena
            var cg = c.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.alpha = hidden ? 0f : 1f;
                cg.interactable = !hidden;
                cg.blocksRaycasts = !hidden;
            }
            return p;
        }
    }
}
