using UnityEngine;
using UnityEngine.UI;

namespace Eldren.UIPrototype
{
    /// <summary>
    /// Barra inclinada estilo SAO (paralelogramo ou ponta inclinada) com gradiente vertical e reflexo especular.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class PrototypeSlantedBar : MaskableGraphic
    {
        public Color topColor = Color.white;
        public Color bottomColor = Color.white;
        public float slant = 12f;
        public float leftSlant = 12f;
        public bool specularHighlight = true;
        [SerializeField, Range(0f, 1f)] float fill = 1f;

        public float Fill
        {
            get => fill;
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Approximately(value, fill)) return;
                fill = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            float usableW = Mathf.Max(0f, r.width - leftSlant);
            float w = usableW * fill;
            if (w <= 0.5f) return;

            float rCut = Mathf.Min(slant, w + leftSlant);
            Color top = topColor * color;
            Color bot = bottomColor * color;

            float xBL = r.xMin;
            float xTL = r.xMin + leftSlant;
            float xTR = xTL + w;
            float xBR = Mathf.Max(xBL, xTR - rCut);

            vh.AddVert(new Vector3(xBL, r.yMin), bot, Vector2.zero);
            vh.AddVert(new Vector3(xTL, r.yMax), top, Vector2.up);
            vh.AddVert(new Vector3(xTR, r.yMax), top, Vector2.one);
            vh.AddVert(new Vector3(xBR, r.yMin), bot, Vector2.right);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);

            if (specularHighlight && r.height >= 6f)
            {
                float ratio = 0.38f;
                float yMid = Mathf.Lerp(r.yMax, r.yMin, ratio);
                float xMidL = Mathf.Lerp(xTL, xBL, ratio);
                float xMidR = Mathf.Lerp(xTR, xBR, ratio);

                Color hiTop = new Color(1f, 1f, 1f, 0.38f * color.a);
                Color hiBot = new Color(1f, 1f, 1f, 0.03f * color.a);

                int idx = vh.currentVertCount;
                vh.AddVert(new Vector3(xMidL, yMid), hiBot, Vector2.zero);
                vh.AddVert(new Vector3(xTL, r.yMax), hiTop, Vector2.up);
                vh.AddVert(new Vector3(xTR, r.yMax), hiTop, Vector2.one);
                vh.AddVert(new Vector3(xMidR, yMid), hiBot, Vector2.right);
                vh.AddTriangle(idx + 0, idx + 1, idx + 2);
                vh.AddTriangle(idx + 2, idx + 3, idx + 0);
            }
        }
    }

    /// <summary>
    /// Placa geométrica em paralelogramo / trapézio (usada no Dock da Hotbar, Abas de Pasta do Chat e Fitas do Minimapa).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class PrototypeAngledPlate : MaskableGraphic
    {
        public Color topColor = new Color(0.95f, 0.97f, 0.99f, 0.95f);
        public Color bottomColor = new Color(0.84f, 0.89f, 0.93f, 0.96f);
        [Tooltip("Deslocamento X do canto superior esquerdo")]
        public float topLeftInset = 24f;
        [Tooltip("Deslocamento X do canto superior direito (positivo encolhe para dentro, negativo inclina para fora)")]
        public float topRightInset = -24f;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            Color top = topColor * color;
            Color bot = bottomColor * color;

            Vector3 bl = new Vector3(r.xMin, r.yMin);
            Vector3 tl = new Vector3(r.xMin + topLeftInset, r.yMax);
            Vector3 tr = new Vector3(r.xMax - topRightInset, r.yMax);
            Vector3 br = new Vector3(r.xMax, r.yMin);

            vh.AddVert(bl, bot, Vector2.zero);
            vh.AddVert(tl, top, Vector2.up);
            vh.AddVert(tr, top, Vector2.one);
            vh.AddVert(br, bot, Vector2.right);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }
    }
}
