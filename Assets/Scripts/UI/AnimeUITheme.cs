using System;
using TMPro;
using UnityEngine;

namespace Eldren.UI
{
    /// Paleta, fontes, formas e tempos de toda a interface. Mudar aqui e gerar de novo muda tudo.
    [CreateAssetMenu(menuName = "Eldren/UI/Tema")]
    public class AnimeUITheme : ScriptableObject
    {
        [Header("Cores (Estilo SAO + Genshin Impact)")]
        public Color glass = Hex("#101826");
        [Range(0.4f, 1f)] public float glassOpacity = 0.85f;
        public Color pearl = Hex("#F6F2E9");
        public Color gold = Hex("#E5C16C");
        public Color cyan = Hex("#4CE0FF");
        public Color hpTop = Hex("#7AF05B");
        public Color hpBottom = Hex("#24B865");
        public Color mp = Hex("#4CE0FF");
        public Color slot = Hex("#1A2639");
        public Color xp = Hex("#E5C16C");
        public Color textSecondary = Hex("#B8C4D6");
        public Color danger = Hex("#FF6B6B");

        [Header("Texto (TMP SDF)")]
        public TMP_FontAsset font;
        [Tooltip("Material com Underlay escuro, para contraste sobre o cenário")]
        public Material fontMaterial;
        [Tooltip("Material com gradiente e granulação sutil para painéis de vidro")]
        public Material glassMaterial;

        [Header("Animação (segundos / unidades de tela)")]
        public float fadeTime = 0.18f;
        public float slide = 24;

        [Header("Formas geradas pelo SetupUIUXSystem")]
        public Sprite circle;
        public Sprite ring, panel, panelLine, diamond, diamondLine, arrow, star4, cornerFiligree, glowRadial;
        public Sprite[] icons;

        public Color Glass => new Color(glass.r, glass.g, glass.b, glassOpacity);
        public Sprite Icon(string id) => Array.Find(icons, s => s && s.name == "icon_" + id);

        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
        public static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
