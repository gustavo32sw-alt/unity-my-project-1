using UnityEngine;
using UnityEngine.UI;

namespace Eldren.UI
{
    /// Barra de vida em cima de cada inimigo; some quando ele morre ou está longe.
    public class EnemyHealthBar : MonoBehaviour
    {
        const float Range = 25;

        Health health;
        Canvas canvas;
        RectTransform fill;
        float height;

        public bool Visible => canvas.enabled;
        public float Fill => fill.anchorMax.x;

        public static EnemyHealthBar Attach(Health health, float height)
        {
            var c = UIFactory.WorldCanvas("BarraVida " + health.name, 80, 9);
            var bar = c.gameObject.AddComponent<EnemyHealthBar>();
            bar.health = health;
            bar.canvas = c;
            bar.height = height;
            Box(c.transform, new Color(0.05f, 0.06f, 0.1f, 0.85f), Vector2.zero);
            bar.fill = Box(c.transform, new Color(0.9f, 0.22f, 0.27f), Vector2.one * 2);
            return bar;
        }

        static RectTransform Box(Transform parent, Color color, Vector2 margin)
        {
            var rect = (RectTransform)new GameObject("Faixa", typeof(Image)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = margin;
            rect.offsetMax = -margin;
            var image = rect.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        void LateUpdate()
        {
            if (!health) { Destroy(gameObject); return; }
            var cam = Camera.main;
            if (!cam) return;
            var at = health.transform.position + Vector3.up * height;
            canvas.enabled = health.gameObject.activeInHierarchy && health.Current > 0 && (at - cam.transform.position).magnitude < Range;
            if (!canvas.enabled) return;
            transform.SetPositionAndRotation(at, cam.transform.rotation);
            fill.anchorMax = new Vector2(health.Current / health.max, 1);
        }
    }
}
