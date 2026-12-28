using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Eldren.UIPrototype
{
    /// <summary>
    /// Micro-interação tátil (hover, press, realce de borda e ganchos para efeitos sonoros).
    /// </summary>
    public class PrototypeHoverFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public float hoverScale = 1.032f;
        public float pressScale = 0.968f;
        public float speed = 14f;
        public Graphic borderGraphic;
        public Color normalBorder = new Color(0.96f, 0.95f, 0.91f, 0.35f);
        public Color hoverBorder = new Color(0.92f, 0.78f, 0.45f, 0.95f);
        public Graphic glowGraphic;
        public float hoverGlowAlpha = 0.22f;

        [Header("Ganchos de Som (Opcional)")]
        public UnityEvent onHoverSound;
        public UnityEvent onClickSound;

        bool hovered;
        bool pressed;
        Vector3 baseScale = Vector3.one;

        void Awake()
        {
            baseScale = transform.localScale;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            onHoverSound?.Invoke();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            pressed = true;
            onClickSound?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            pressed = false;
        }

        void Update()
        {
            float targetMult = pressed ? pressScale : (hovered ? hoverScale : 1f);
            Vector3 goal = baseScale * targetMult;
            transform.localScale = Vector3.Lerp(transform.localScale, goal, Mathf.Clamp01(Time.unscaledDeltaTime * speed));

            if (borderGraphic != null)
            {
                Color targetBorder = hovered ? hoverBorder : normalBorder;
                borderGraphic.color = Color.Lerp(borderGraphic.color, targetBorder, Mathf.Clamp01(Time.unscaledDeltaTime * speed));
            }

            if (glowGraphic != null)
            {
                Color c = glowGraphic.color;
                float goalA = hovered ? hoverGlowAlpha : 0f;
                c.a = Mathf.Lerp(c.a, goalA, Mathf.Clamp01(Time.unscaledDeltaTime * speed));
                glowGraphic.color = c;
            }
        }
    }
}
