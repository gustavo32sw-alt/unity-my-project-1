using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Eldren.UI
{
    /// Peças de interface usadas pelo gerador do Editor e pelas listas montadas em jogo.
    /// Textos e imagens decorativas nascem com Raycast Target desligado.
    public static class UIFactory
    {
        public static RectTransform Rect(string name, Transform parent)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.SetParent(parent, false);
            r.gameObject.layer = parent ? parent.gameObject.layer : 5;
            return r;
        }

        /// Âncora e pivô no mesmo ponto: (0,1) é o canto superior esquerdo.
        public static T Place<T>(this T c, float ax, float ay, float x, float y, float w, float h) where T : Component
        {
            var r = (RectTransform)c.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(ax, ay);
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(w, h);
            return c;
        }

        public static T Stretch<T>(this T c, float left = 0, float bottom = 0, float right = 0, float top = 0) where T : Component
        {
            var r = (RectTransform)c.transform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.offsetMin = new Vector2(left, bottom);
            r.offsetMax = new Vector2(-right, -top);
            return c;
        }

        public static Image Img(string name, Transform parent, Sprite sprite, Color color)
        {
            var i = Rect(name, parent).gameObject.AddComponent<Image>();
            i.sprite = sprite;
            i.color = color;
            i.raycastTarget = false;
            if (sprite && sprite.border != Vector4.zero) i.type = Image.Type.Sliced;
            return i;
        }

        /// Vidro escuro com gradiente, brilho diagonal e borda fina.
        public static Image Panel(string name, Transform parent, AnimeUITheme t, Color? line = null)
        {
            var p = Img(name, parent, t.panel, t.Glass);
            if (t.glassMaterial) p.material = t.glassMaterial;
            var border = Img("Borda", p.transform, t.panelLine, line ?? AnimeUITheme.Alpha(t.pearl, 0.45f)).Stretch();
            border.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            return p;
        }

        public static TextMeshProUGUI Text(string name, Transform parent, AnimeUITheme t, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var x = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            x.font = t.font;
            if (t.fontMaterial) x.fontSharedMaterial = t.fontMaterial;
            x.text = text;
            x.fontSize = size;
            x.characterSpacing = 1.5f;
            x.color = color;
            x.alignment = align;
            x.raycastTarget = false;
            return x;
        }

        /// Deixa a imagem clicável; o realce vem da tinta do Button.
        public static Button Clickable(this Image image)
        {
            image.raycastTarget = true;
            var b = image.gameObject.AddComponent<Button>();
            b.targetGraphic = image;
            var c = b.colors;
            c.normalColor = c.selectedColor = new Color(0.75f, 0.78f, 0.84f, 1);
            c.highlightedColor = Color.white;
            c.pressedColor = new Color(0.55f, 0.75f, 0.9f, 1);
            c.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.45f);
            c.fadeDuration = 0.1f;
            b.colors = c;
            return b;
        }

        /// Botão elegante estilo SAO + Genshin. accent dá o destaque dourado-ciano das ações principais.
        public static Button Pill(string name, Transform parent, AnimeUITheme t, string label, bool accent = false, float size = 21)
        {
            var backColor = accent ? new Color(0.14f, 0.38f, 0.54f, 0.96f) : new Color(0.12f, 0.18f, 0.28f, 0.92f);
            var back = Img(name, parent, t.panel, backColor);
            if (t.glassMaterial) back.material = t.glassMaterial;
            var border = Img("Borda", back.transform, t.panelLine, accent ? t.gold : AnimeUITheme.Alpha(t.pearl, 0.32f)).Stretch();
            border.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            // Brilho sutil no topo para dar profundidade de vidro
            var sheen = Img("Brilho", back.transform, null, AnimeUITheme.Alpha(accent ? t.cyan : t.pearl, 0.08f)).Place(0.5f, 1, 0, -2, 0, 2);
            sheen.rectTransform.anchorMin = new Vector2(0.04f, 1f);
            sheen.rectTransform.anchorMax = new Vector2(0.96f, 1f);
            sheen.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Text("Texto", back.transform, t, label, size, t.pearl, TextAlignmentOptions.Center).Stretch(14, 2, 14, 2);
            return back.Clickable();
        }

        public static void Label(this Button b, string text) => b.GetComponentInChildren<TextMeshProUGUI>().text = text;

        /// Slider fino com pino em losango.
        public static Slider Slider(string name, Transform parent, AnimeUITheme t, float min, float max, float value)
        {
            var root = Rect(name, parent);
            // área invisível, para o clique não exigir acertar a linha fina
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var line = Img("Trilho", root, null, AnimeUITheme.Alpha(t.pearl, 0.3f)).Stretch();
            line.rectTransform.anchorMin = new Vector2(0, 0.5f);
            line.rectTransform.anchorMax = new Vector2(1, 0.5f);
            line.rectTransform.sizeDelta = new Vector2(-20, 3);
            var area = Rect("Área", root).Stretch(10, 0, 10, 0);
            // o Slider estica o preenchimento na altura do pai, então o pai é a linha de 3 px
            var bar = Rect("Barra", area);
            bar.anchorMin = new Vector2(0, 0.5f);
            bar.anchorMax = new Vector2(1, 0.5f);
            bar.sizeDelta = new Vector2(0, 3);
            var fr = Img("Preenchido", bar, null, t.cyan).Stretch().rectTransform;
            var handle = Img("Pino", area, t.diamond, t.gold);
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(24, 0);
            handle.preserveAspect = true;
            var s = root.gameObject.AddComponent<Slider>();
            s.targetGraphic = handle;
            s.fillRect = fr;
            s.handleRect = handle.rectTransform;
            s.minValue = min;
            s.maxValue = max;
            s.value = value;
            return s;
        }

        /// Lista com rolagem vertical; devolve o conteúdo, onde as linhas são adicionadas.
        public static RectTransform Scroll(string name, Transform parent, out RectTransform root, float spacing = 8)
        {
            root = Rect(name, parent);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            root.gameObject.AddComponent<RectMask2D>();
            var content = Rect("Conteúdo", root);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            Column(content, spacing);
            var s = root.gameObject.AddComponent<ScrollRect>();
            s.content = content;
            s.viewport = root;
            s.horizontal = false;
            s.movementType = ScrollRect.MovementType.Clamped;
            s.scrollSensitivity = 30;
            return content;
        }

        /// Empilha os filhos na vertical e cresce com eles.
        public static VerticalLayoutGroup Column(RectTransform r, float spacing, int padX = 0, int padY = 0)
        {
            var v = r.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(padX, padX, padY, padY);
            v.childControlWidth = v.childControlHeight = v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            r.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return v;
        }

        public static T Height<T>(this T c, float h) where T : Component
        {
            var e = c.gameObject.AddComponent<LayoutElement>();
            e.minHeight = e.preferredHeight = h;
            return c;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var go = t.GetChild(i).gameObject;
                go.SetActive(false); // Destroy só age no fim do quadro; sem isto o layout contaria os antigos
                Object.Destroy(go);
            }
        }

        public static Canvas ScreenCanvas(string name, Transform parent, int order, bool clickable)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.matchWidthOrHeight = 0.5f;
            if (clickable) go.AddComponent<GraphicRaycaster>();
            return c;
        }

        /// Canvas no mundo: letra grande em escala 0.01, para o SDF ficar liso de perto e de longe.
        public static Canvas WorldCanvas(string name, float w, float h, float scale = 0.01f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            go.layer = 5;
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            ((RectTransform)go.transform).sizeDelta = new Vector2(w, h);
            go.transform.localScale = Vector3.one * scale;
            return c;
        }
    }
}
