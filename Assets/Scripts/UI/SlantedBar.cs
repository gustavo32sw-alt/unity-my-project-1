using UnityEngine;
using UnityEngine.UI;

namespace Eldren.UI
{
    /// Barra angular estilo SAO: ponta direita inclinada e gradiente vertical, só com VertexHelper.
    [RequireComponent(typeof(CanvasRenderer))]
    public class SlantedBar : MaskableGraphic
    {
        public Color top = Color.white, bottom = Color.white;
        public float slant = 12;
        [SerializeField, Range(0, 1)] float fill = 1;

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
            var r = GetPixelAdjustedRect();
            float w = r.width * fill;
            if (w <= 0) return;
            float cut = Mathf.Min(slant, w);
            Color a = top * color, b = bottom * color;
            vh.AddVert(new Vector3(r.xMin, r.yMin), b, Vector2.zero);
            vh.AddVert(new Vector3(r.xMin, r.yMax), a, Vector2.up);
            vh.AddVert(new Vector3(r.xMin + w, r.yMax), a, Vector2.one);
            vh.AddVert(new Vector3(r.xMin + w - cut, r.yMin), b, Vector2.right);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }
    }
}
