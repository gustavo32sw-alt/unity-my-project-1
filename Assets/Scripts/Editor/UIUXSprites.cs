using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// Desenha as formas e os ícones da interface em PNG. Só cria o que falta: um PNG trocado à mão é mantido.
public static class UIUXSprites
{
    const string Dir = "Assets/Settings/UI/Sprites";

    // Cada parte: polígono "x,y x,y ..." ou círculo "c x y r", de 0 a 1 com y para cima. "-" na frente recorta.
    static readonly Dictionary<string, string[]> Icons = new Dictionary<string, string[]>
    {
        ["person"] = new[] { "c .5 .74 .17", ".16,.08 .2,.36 .36,.5 .64,.5 .8,.36 .84,.08" },
        ["scroll"] = new[] { ".2,.08 .8,.08 .8,.92 .2,.92", "-.32,.68 .68,.68 .68,.75 .32,.75", "-.32,.48 .68,.48 .68,.55 .32,.55", "-.32,.28 .54,.28 .54,.35 .32,.35" },
        ["map"] = new[] { ".07,.2 .33,.1 .33,.8 .07,.9", ".37,.1 .63,.2 .63,.9 .37,.8", ".67,.2 .93,.1 .93,.8 .67,.9" },
        // Mochila estilizada (substitui o antigo formato que parecia cadeado)
        ["bag"] = new[] { ".34,.82 .66,.82 .66,.92 .34,.92", "-.40,.82 .60,.82 .60,.88 .40,.88", ".20,.14 .80,.14 .84,.66 .74,.82 .26,.82 .16,.66", "-.26,.54 .74,.54 .74,.60 .26,.60", "-.44,.44 .56,.44 .56,.54 .44,.54", "-.28,.22 .72,.22 .72,.38 .28,.38" },
        ["star"] = new[] { ".5,.97 .6,.6 .97,.5 .6,.4 .5,.03 .4,.4 .03,.5 .4,.6" },
        ["gear"] = new[] { "c .5 .5 .32", ".42,.05 .58,.05 .58,.95 .42,.95", ".05,.42 .95,.42 .95,.58 .05,.58", ".24,.13 .87,.76 .76,.87 .13,.24", ".76,.13 .87,.24 .24,.87 .13,.76", "-c .5 .5 .15" },
        ["sword"] = new[] { ".45,.32 .55,.32 .55,.84 .5,.97 .45,.84", ".28,.25 .72,.25 .72,.32 .28,.32", ".46,.04 .54,.04 .54,.25 .46,.25" },
        ["shield"] = new[] { ".5,.96 .86,.82 .86,.5 .72,.22 .5,.04 .28,.22 .14,.5 .14,.82", "-.47,.2 .53,.2 .53,.8 .47,.8", "-.28,.55 .72,.55 .72,.61 .28,.61" },
        ["leaf"] = new[] { ".12,.14 .16,.56 .46,.86 .92,.92 .86,.46 .56,.16", "-.08,.12 .13,.07 .74,.7 .7,.74" },
        ["bolt"] = new[] { ".58,.97 .2,.45 .46,.45 .36,.03 .8,.58 .54,.58" },
        ["dash"] = new[] { ".04,.2 .18,.2 .42,.5 .18,.8 .04,.8 .28,.5", ".32,.2 .46,.2 .7,.5 .46,.8 .32,.8 .56,.5", ".6,.2 .74,.2 .98,.5 .74,.8 .6,.8 .84,.5" },
        ["potion"] = new[] { "c .5 .34 .3", ".4,.5 .6,.5 .6,.84 .4,.84", ".32,.84 .68,.84 .68,.94 .32,.94", "-c .4 .4 .07" },
        ["bow"] = new[] { "c .3 .5 .46", "-c .24 .5 .42", "-0,0 .3,0 .3,1 0,1", ".3,.05 .33,.05 .33,.95 .3,.95", ".12,.475 .84,.475 .84,.525 .12,.525", ".82,.4 .98,.5 .82,.6" },
        ["crystal"] = new[] { ".5,.97 .74,.64 .62,.04 .38,.04 .26,.64", "-.485,.1 .515,.1 .515,.6 .485,.6" },
        ["dice"] = new[] { ".1,.1 .9,.1 .9,.9 .1,.9", "-c .3 .7 .08", "-c .5 .5 .08", "-c .7 .3 .08", "-c .7 .7 .08", "-c .3 .3 .08" },
        // Novos ícones: marca-d'água de equipamento, moeda e botão fechar
        ["helmet"] = new[] { "c .5 .56 .32", ".18,.22 .32,.22 .36,.52 .64,.52 .68,.22 .82,.22 .82,.56 .18,.56", "-.45,.20 .55,.20 .55,.46 .45,.46", "-.26,.44 .42,.44 .42,.52 .26,.52", "-.58,.44 .74,.44 .74,.52 .58,.52" },
        ["chest"] = new[] { ".22,.86 .38,.86 .44,.72 .56,.72 .62,.86 .78,.86 .88,.64 .76,.52 .72,.12 .28,.12 .24,.52 .12,.64", "-.47,.18 .53,.18 .53,.66 .47,.66" },
        ["boots"] = new[] { ".20,.14 .46,.14 .46,.32 .36,.32 .36,.84 .20,.84", ".54,.14 .86,.14 .86,.28 .72,.32 .72,.84 .54,.84" },
        ["amulet"] = new[] { ".24,.88 .32,.88 .50,.56 .68,.88 .76,.88 .54,.50 .46,.50", ".50,.52 .68,.30 .50,.08 .32,.30", "-.50,.42 .58,.30 .50,.18 .42,.30" },
        ["coin"] = new[] { "c .5 .5 .42", "-c .5 .5 .31", ".46,.30 .54,.30 .54,.70 .46,.70" },
        ["close"] = new[] { ".18,.24 .24,.18 .82,.76 .76,.82", ".76,.18 .82,.24 .24,.82 .18,.76" },
    };

    public static Sprite Get(string name, bool forceRedraw = false)
    {
        string path = $"{Dir}/{name}.png";
        if (forceRedraw || !File.Exists(path)) Draw(name, path);
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    public static void RegenerateShapes()
    {
        foreach (var s in new[] { "circle", "ring", "panel", "panelLine", "diamond", "diamondLine", "arrow", "star4",
            "corner_filigree", "glow_radial",
            "icon_person", "icon_scroll", "icon_map", "icon_bag", "icon_star", "icon_gear",
            "icon_helmet", "icon_chest", "icon_boots", "icon_sword", "icon_shield", "icon_amulet", "icon_coin", "icon_close" })
            Get(s, true);
    }

    public static Sprite[] AllIcons() => Icons.Keys.Select(k => Get("icon_" + k)).ToArray();

    static void Draw(string name, string path)
    {
        float Len(float x, float y) => Mathf.Sqrt(x * x + y * y);
        // distância até a borda em pixels, negativa por dentro; a transição de 1 px dá a borda lisa
        switch (name)
        {
            case "circle": Save(path, 256, 0, (x, y) => Len(x - 128, y - 128) - 126); return;
            case "ring": Save(path, 256, 0, (x, y) => Mathf.Abs(Len(x - 128, y - 128) - 123.5f) - 1.8f); return;
            case "panel": Save(path, 64, 18, (x, y) => Chamfer(x, y)); return;
            case "panelLine": Save(path, 64, 18, (x, y) => Mathf.Abs(Chamfer(x, y) + 0.8f) - 0.7f); return;
            case "diamond": Save(path, 128, 0, (x, y) => (Mathf.Abs(x - 64) + Mathf.Abs(y - 64) - 62) * 0.707f); return;
            case "diamondLine": Save(path, 128, 0, (x, y) => Mathf.Abs((Mathf.Abs(x - 64) + Mathf.Abs(y - 64) - 59) * 0.707f) - 1.4f); return;
            case "arrow": SaveIcon(path, new[] { ".5,.97 .88,.08 .5,.28 .12,.08" }); return;
            case "star4": SaveIcon(path, new[] { ".5,.98 .6,.6 .98,.5 .6,.4 .5,.02 .4,.4 .02,.5 .4,.6" }); return;
            case "corner_filigree":
                SaveIcon(path, new[]
                {
                    ".08,.92 .66,.92 .66,.86 .14,.86 .14,.34 .08,.34",
                    ".24,.76 .44,.76 .44,.72 .28,.72 .28,.56 .24,.56",
                    ".16,.84 .25,.90 .31,.84 .25,.78"
                });
                return;
            case "glow_radial":
                SaveRadialGlow(path, 256);
                return;
            default: SaveIcon(path, Icons[name.Substring("icon_".Length)]); return;
        }
    }

    static void SaveRadialGlow(string path, int size)
    {
        var px = new Color32[size * size];
        float half = size * 0.5f;
        for (int i = 0; i < px.Length; i++)
        {
            float dx = (i % size + 0.5f - half) / half;
            float dy = (i / size + 0.5f - half) / half;
            float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
            float a = d * d * (3f - 2f * d);
            px[i] = new Color32(255, 255, 255, (byte)(255 * a));
        }
        Write(path, size, px, 0);
    }

    // Painel chanfrado moderno estilo SAO + Genshin Impact (cantos cortados a 45 graus)
    static float Chamfer(float x, float y)
    {
        float ax = Mathf.Abs(x - 32f);
        float ay = Mathf.Abs(y - 32f);
        float box = Mathf.Max(ax - 30.5f, ay - 30.5f);
        float cut = (ax + ay - 51.5f) * 0.7071f;
        return Mathf.Max(box, cut);
    }

    static float Round(float x, float y)
    {
        const float half = 31, radius = 20;
        float dx = Mathf.Max(Mathf.Abs(x - 32) - half + radius, 0), dy = Mathf.Max(Mathf.Abs(y - 32) - half + radius, 0);
        return Mathf.Sqrt(dx * dx + dy * dy) - radius;
    }

    static void Save(string path, int size, int border, Func<float, float, float> distance)
    {
        var px = new Color32[size * size];
        for (int i = 0; i < px.Length; i++)
            px[i] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(0.5f - distance(i % size + 0.5f, i / size + 0.5f))));
        Write(path, size, px, border);
    }

    static void SaveIcon(string path, string[] parts)
    {
        const int size = 128, sub = 4;
        float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        var shapes = parts.Select(p =>
        {
            bool cut = p[0] == '-';
            string body = cut ? p.Substring(1) : p;
            if (body[0] == 'c')
            {
                var n = body.Split(' ').Skip(1).Select(F).ToArray();
                return (cut, inside: (Func<float, float, bool>)((x, y) => (x - n[0]) * (x - n[0]) + (y - n[1]) * (y - n[1]) < n[2] * n[2]));
            }
            var v = body.Split(' ').Select(q => q.Split(',')).Select(q => new Vector2(F(q[0]), F(q[1]))).ToArray();
            return (cut, inside: (Func<float, float, bool>)((x, y) =>
            {
                bool odd = false;
                for (int i = 0, j = v.Length - 1; i < v.Length; j = i++)
                    if (v[i].y > y != v[j].y > y && x < (v[j].x - v[i].x) * (y - v[i].y) / (v[j].y - v[i].y) + v[i].x) odd = !odd;
                return odd;
            }));
        }).ToArray();

        var px = new Color32[size * size];
        for (int i = 0; i < px.Length; i++)
        {
            int hits = 0;
            for (int s = 0; s < sub * sub; s++)
            {
                float x = (i % size + (s % sub + 0.5f) / sub) / size, y = (i / size + (s / sub + 0.5f) / sub) / size;
                bool on = false;
                foreach (var (cut, inside) in shapes) if (inside(x, y)) on = !cut;
                if (on) hits++;
            }
            px[i] = new Color32(255, 255, 255, (byte)(255 * hits / (sub * sub)));
        }
        Write(path, size, px, 0);
    }

    static void Write(string path, int size, Color32[] px, int border)
    {
        Directory.CreateDirectory(Dir);
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var im = (TextureImporter)AssetImporter.GetAtPath(path);
        im.textureType = TextureImporterType.Sprite;
        im.spriteImportMode = SpriteImportMode.Single;
        im.alphaIsTransparency = true;
        im.mipmapEnabled = border == 0; // os ícones aparecem bem menores que o arquivo
        im.filterMode = border == 0 ? FilterMode.Trilinear : FilterMode.Bilinear;
        im.wrapMode = TextureWrapMode.Clamp;
        im.textureCompression = TextureImporterCompression.Uncompressed;
        im.spriteBorder = Vector4.one * border;
        im.SaveAndReimport();
    }
}
