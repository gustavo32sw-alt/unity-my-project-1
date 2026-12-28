using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Eldren.UIPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Eldren.UIPrototype.Editor
{
    /// <summary>
    /// Monta o protótipo isolado fiel à imagem de referência Pearl-Silver &amp; Champagne Gold (SAO / Genshin Daylight).
    /// Zero alteração nos arquivos originais do projeto.
    /// </summary>
    public static class BuildUIPrototypeScene
    {
        const string SourceWorldScene = "Assets/_Game/Scenes/Eldren_Overworld.unity";
        const string ProtoRoot = "Assets/UIPrototype";
        const string GenDir = ProtoRoot + "/Generated";
        const string SpriteDir = GenDir + "/Sprites";
        public const string ProtoScenePath = ProtoRoot + "/Scenes/Eldren_UI_Prototype.unity";

        // Paleta Fiel à Referência (Porcelana Perolada + Prata + Ouro Champagne + Ardósia Escura)
        static readonly Color ColPearlTop = Hex("#F3F7FA");
        static readonly Color ColPearlCard = Hex("#E8EEF3");
        static readonly Color ColPearlSub = Hex("#D6E0E8");
        static readonly Color ColRecessedInput = Hex("#BCC8D3");
        static readonly Color ColSilverBorder = Hex("#ABB8C5");
        static readonly Color ColInkDark = Hex("#222F3D");
        static readonly Color ColInkSec = Hex("#4B5B6B");
        static readonly Color ColTealAccent = Hex("#1D849B");
        static readonly Color ColEmerald = Hex("#1E8E48");
        static readonly Color ColBronzeTitle = Hex("#7E561D");
        static readonly Color ColGold = Hex("#E2BE70");
        static readonly Color ColGoldDeep = Hex("#B68B3A");
        static readonly Color ColMedallionDark = Hex("#2E3E4B");
        static readonly Color ColTrackDark = Hex("#24313C");
        static readonly Color ColHpTop = Hex("#9DF25E");
        static readonly Color ColHpBot = Hex("#2FB64D");
        static readonly Color ColMpTop = Hex("#6BF0FF");
        static readonly Color ColMpBot = Hex("#167CB8");

        static TMP_FontAsset font;
        static Material fontDarkMat;   // Para textos claros sobre fundo escuro (Nv.3, 108/120 na barra, EXP, teclas)
        static Material glassPearlMat; // Material perolado fosco

        static Sprite spPanel, spPanelBorder, spPanelInner, spShadowPanel, spCornerGold;
        static Sprite spCircle, spRing, spRingThick, spShadowCircle, spRadarGrid;
        static Sprite spDiamond, spDiamondLine, spShadowDiamond;
        static Sprite spStar4, spArrow, spGradH, spGradV, spGlowRadial;
        static readonly Dictionary<string, Sprite> iconMap = new Dictionary<string, Sprite>();

        [MenuItem("Tools/MMORPG/UI & UX/Protótipo Isolado: Gerar e Abrir Cena de Teste")]
        public static void BuildIsolatedPrototype()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[UIPrototype] Saia do Play Mode antes de gerar e abrir a cena isolada de protótipo.");
                return;
            }

            Directory.CreateDirectory(SpriteDir);
            Directory.CreateDirectory(ProtoRoot + "/Scenes");

            GenerateAllSprites();
            SetupMaterials();

            if (File.Exists(SourceWorldScene))
            {
                File.Copy(SourceWorldScene, ProtoScenePath, true);
                AssetDatabase.ImportAsset(ProtoScenePath);
                EditorSceneManager.OpenScene(ProtoScenePath, OpenSceneMode.Single);
                SanitizeClonedWorldForSafePreview();
            }
            else
            {
                var empty = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(empty, ProtoScenePath);
            }

            BuildCompleteUIHierarchy();

            var active = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(active);
            EditorSceneManager.SaveScene(active, ProtoScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[UIPrototype] Cena Pearl-Silver & Gold pronta em: " + ProtoScenePath);
        }

        static void SanitizeClonedWorldForSafePreview()
        {
            var scene = SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "UI_System" || root.name == "UI_QuestPoints" || root.name == "UI_Prototype_Showcase")
                    Object.DestroyImmediate(root);
            }

            foreach (var wl in Object.FindObjectsByType<Eldren.UI.WorldHubLabel>(FindObjectsInactive.Include))
            {
                Transform holder = wl.transform.parent;
                string signTitle = holder ? holder.name : "Local";
                Vector3 pos = wl.transform.position;
                Object.DestroyImmediate(wl.gameObject);
                if (holder) CreatePearlWorldSign(holder, pos, signTitle);
            }

            string[] dependentTypesFirst =
            {
                "Game", "GameHud", "RegionHud", "PlayerController", "PlayerCombat", "ThirdPersonCamera",
                "Interactor", "Enemy", "EnemyTag", "TreeGuardian", "TrainingDummy",
                "Npc", "Clue", "QuestItem", "ResourceNode", "ReachZone", "NavMeshLoader", "ClassWeapon"
            };

            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            {
                if (mb == null) continue;
                if (dependentTypesFirst.Contains(mb.GetType().Name))
                    Object.DestroyImmediate(mb);
            }

            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            {
                if (mb == null) continue;
                if (mb.GetType().Name == "Health")
                    Object.DestroyImmediate(mb);
            }

            foreach (var cc in Object.FindObjectsByType<CharacterController>(FindObjectsInactive.Include))
                if (cc != null) Object.DestroyImmediate(cc);

            foreach (var agent in Object.FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsInactive.Include))
                if (agent != null) Object.DestroyImmediate(agent);

            var playerGo = GameObject.Find("Jogador");
            var cam = Camera.main;
            if (playerGo != null && cam != null)
            {
                var anim = playerGo.GetComponentInChildren<Animator>();
                if (anim != null) anim.applyRootMotion = false;
                Vector3 pPos = playerGo.transform.position;
                Vector3 forward = playerGo.transform.forward;
                cam.transform.position = pPos - forward * 4.4f + Vector3.up * 2.35f;
                cam.transform.LookAt(pPos + Vector3.up * 1.45f + forward * 6f);
            }
        }

        static void CreatePearlWorldSign(Transform parent, Vector3 worldPos, string rawName)
        {
            string clean = rawName.Replace("Placa", "").Replace("placa", "").Replace("_", " ").Trim();
            if (string.IsNullOrEmpty(clean)) clean = "Valebruma";

            var go = new GameObject("ProtoWorldSign_" + clean, typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            go.layer = 5;
            go.transform.SetParent(parent, true);
            go.transform.position = worldPos;
            if (Camera.main) go.transform.rotation = Camera.main.transform.rotation;

            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            ((RectTransform)go.transform).sizeDelta = new Vector2(520, 120);
            go.transform.localScale = Vector3.one * 0.0085f;

            var card = PearlCard("FundoPlaca", go.transform, Alpha(ColPearlTop, 0.93f), ColGold, true);
            Place(card, 0.5f, 0.5f, 0, 0, 340, 62);
            Place(Img("Estrela", card.transform, spStar4, ColBronzeTitle), 0, 0.5f, 18, 0, 18, 18);
            Stretch(Txt("Texto", card.transform, clean, 28, ColInkDark, TextAlignmentOptions.Center, FontStyles.Bold), 36, 4, 18, 4);
        }

        // =====================================================================
        // 1. SPRITES PROCEDURAIS (SOMBRAS SUAVES, CANTONEIRAS DE OURO E ÍCONES SAO)
        // =====================================================================

        static void GenerateAllSprites()
        {
            spShadowPanel = EnsureSprite("pearl_shadow_panel", 96, 32, (x, y) =>
            {
                float d = ChamferDist(x, y, 48f, 26f, 44f);
                float t = Mathf.Clamp01(1f - Mathf.Max(0f, d) / 21f);
                return t * t * (3f - 2f * t);
            });

            spPanel = EnsureSprite("pearl_panel", 64, 18, (x, y) => Mathf.Clamp01(0.5f - ChamferDist(x, y, 32f, 30.5f, 51.5f)));
            spPanelBorder = EnsureSprite("pearl_panel_border", 64, 18, (x, y) =>
            {
                float d = ChamferDist(x, y, 32f, 30.5f, 51.5f);
                return Mathf.Clamp01(0.5f - (Mathf.Abs(d + 1.0f) - 1.0f));
            });
            spPanelInner = EnsureSprite("pearl_panel_inner", 64, 18, (x, y) =>
            {
                float d = ChamferDist(x, y, 32f, 27.5f, 46.8f);
                return Mathf.Clamp01(0.5f - (Mathf.Abs(d + 0.8f) - 0.8f));
            });

            spShadowCircle = EnsureSprite("pearl_shadow_circle", 192, 0, (x, y) =>
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(96f, 96f));
                float t = Mathf.Clamp01(1f - Mathf.Max(0f, r - 56f) / 38f);
                return t * t * (3f - 2f * t);
            });

            spCircle = EnsureSprite("pearl_circle", 192, 0, (x, y) =>
                Mathf.Clamp01(0.5f - (Vector2.Distance(new Vector2(x, y), new Vector2(96f, 96f)) - 93f)));

            spRing = EnsureSprite("pearl_ring", 192, 0, (x, y) =>
                Mathf.Clamp01(0.5f - (Mathf.Abs(Vector2.Distance(new Vector2(x, y), new Vector2(96f, 96f)) - 91.5f) - 1.6f)));

            spRingThick = EnsureSprite("pearl_ring_thick", 192, 0, (x, y) =>
                Mathf.Clamp01(0.5f - (Mathf.Abs(Vector2.Distance(new Vector2(x, y), new Vector2(96f, 96f)) - 89.5f) - 3.6f)));

            // Grade de radar sutil para o minimapa estilo referência
            spRadarGrid = EnsureSprite("pearl_radar_grid", 192, 0, (x, y) =>
            {
                Vector2 p = new Vector2(x - 96f, y - 96f);
                float r = p.magnitude;
                if (r > 92f) return 0f;
                float ring1 = Mathf.Clamp01(1f - Mathf.Abs(r - 36f) / 1.2f) * 0.35f;
                float ring2 = Mathf.Clamp01(1f - Mathf.Abs(r - 68f) / 1.2f) * 0.35f;
                float cross = (Mathf.Abs(p.x) < 0.8f || Mathf.Abs(p.y) < 0.8f) ? 0.25f : 0f;
                float edgeVig = Mathf.SmoothStep(56f, 92f, r) * 0.55f;
                return Mathf.Clamp01(ring1 + ring2 + cross + edgeVig);
            });

            spShadowDiamond = EnsureSprite("pearl_shadow_diamond", 160, 0, (x, y) =>
            {
                float d = (Mathf.Abs(x - 80f) + Mathf.Abs(y - 80f) - 50f) * 0.7071f;
                float t = Mathf.Clamp01(1f - Mathf.Max(0f, d) / 22f);
                return t * t * (3f - 2f * t);
            });

            spDiamond = EnsureSprite("pearl_diamond", 128, 0, (x, y) =>
                Mathf.Clamp01(0.5f - ((Mathf.Abs(x - 64f) + Mathf.Abs(y - 64f) - 61f) * 0.7071f)));

            spDiamondLine = EnsureSprite("pearl_diamond_line", 128, 0, (x, y) =>
                Mathf.Clamp01(0.5f - (Mathf.Abs((Mathf.Abs(x - 64f) + Mathf.Abs(y - 64f) - 57f) * 0.7071f) - 2.2f)));

            spGlowRadial = EnsureSprite("pearl_glow_radial", 192, 0, (x, y) =>
            {
                float d = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), new Vector2(96f, 96f)) / 95f);
                return d * d * (3f - 2f * d);
            });

            spGradH = EnsureSprite("pearl_grad_h", 64, 0, (x, y) => Mathf.Pow(Mathf.Clamp01(1f - x / 63f), 1.6f));
            spGradV = EnsureSprite("pearl_grad_v", 64, 0, (x, y) => Mathf.Pow(Mathf.Clamp01(1f - y / 63f), 1.45f));

            var polyIcons = new Dictionary<string, string[]>
            {
                ["star4"] = new[] { ".5,.98 .61,.61 .98,.5 .61,.39 .5,.02 .39,.39 .02,.5 .39,.61" },
                ["arrow"] = new[] { ".5,.96 .86,.10 .5,.30 .14,.10" },
                // Cantoneira chanfrada metálica dourada (estilo exato da referência!)
                ["corner_gold"] = new[] { ".04,.64 .36,.96 .94,.96 .88,.84 .40,.84 .16,.60 .16,.12 .04,.06" },
                // Espadas cruzadas (ícone 1 e retrato da referência!)
                ["crossed_swords"] = new[]
                {
                    ".16,.78 .24,.86 .84,.26 .76,.18",
                    ".14,.88 .28,.84 .18,.74",
                    ".68,.34 .84,.18 .88,.22 .72,.38",
                    ".76,.86 .84,.78 .24,.18 .16,.26",
                    ".86,.88 .82,.74 .72,.84",
                    ".12,.22 .16,.18 .32,.34 .28,.38"
                },
                // Cálice / Taça dourada (ícone 2 da referência!)
                ["chalice"] = new[]
                {
                    ".26,.86 .74,.86 .70,.54 .56,.42 .44,.42 .30,.54",
                    ".45,.20 .55,.20 .55,.44 .45,.44",
                    ".30,.12 .70,.12 .66,.20 .34,.20"
                },
                ["plus"] = new[] { ".40,.14 .60,.14 .60,.86 .40,.86", ".14,.40 .86,.40 .86,.60 .14,.60" },
                ["sword"] = new[] { ".45,.30 .55,.30 .56,.83 .5,.97 .44,.83", ".26,.23 .74,.23 .74,.30 .26,.30", ".46,.04 .54,.04 .54,.23 .46,.23" },
                ["shield"] = new[] { ".5,.96 .86,.82 .86,.48 .71,.20 .5,.04 .29,.20 .14,.48 .14,.82", "-.47,.20 .53,.20 .53,.80 .47,.80", "-.28,.55 .72,.55 .72,.61 .28,.61" },
                ["leaf"] = new[] { ".14,.16 .18,.56 .48,.86 .90,.90 .84,.46 .54,.18", "-.12,.14 .17,.10 .72,.68 .67,.73" },
                ["bolt"] = new[] { ".58,.97 .20,.45 .46,.45 .36,.03 .80,.58 .54,.58" },
                // Frasco inclinado (ícone Q da referência!)
                ["vial"] = new[] { ".22,.28 .46,.12 .82,.64 .58,.80", ".60,.72 .78,.86 .88,.76 .70,.62", "-.30,.32 .46,.22 .66,.52 .50,.62" },
                ["potion"] = new[] { "c .5 .34 .30", ".40,.50 .60,.50 .60,.83 .40,.83", ".32,.83 .68,.83 .68,.93 .32,.93", "-c .40 .39 .07" },
                ["crystal"] = new[] { ".5,.97 .76,.62 .63,.05 .37,.05 .24,.62", "-.48,.12 .52,.12 .52,.64 .48,.64" },
                ["scroll"] = new[] { ".18,.08 .82,.08 .82,.92 .18,.92", "-.30,.68 .70,.68 .70,.75 .30,.75", "-.30,.48 .70,.48 .70,.55 .30,.55", "-.30,.28 .56,.28 .56,.35 .30,.35" },
                ["bag"] = new[] { ".34,.82 .66,.82 .66,.92 .34,.92", "-.40,.82 .60,.82 .60,.88 .40,.88", ".18,.14 .82,.14 .85,.66 .74,.82 .26,.82 .15,.66", "-.26,.54 .74,.54 .74,.60 .26,.60" },
                ["person"] = new[] { "c .5 .73 .17", ".16,.08 .21,.37 .36,.50 .64,.50 .79,.37 .84,.08" },
                ["gear"] = new[] { "c .5 .5 .32", ".42,.05 .58,.05 .58,.95 .42,.95", ".05,.42 .95,.42 .95,.58 .05,.58", ".24,.13 .87,.76 .76,.87 .13,.24", ".76,.13 .87,.24 .24,.87 .13,.76", "-c .5 .5 .15" },
                ["helmet"] = new[] { "c .5 .56 .32", ".18,.22 .32,.22 .36,.52 .64,.52 .68,.22 .82,.22 .82,.56 .18,.56", "-.45,.20 .55,.20 .55,.46 .45,.46" },
                ["chest"] = new[] { ".22,.86 .38,.86 .44,.72 .56,.72 .62,.86 .78,.86 .88,.64 .76,.52 .72,.12 .28,.12 .24,.52 .12,.64", "-.47,.18 .53,.18 .53,.66 .47,.66" },
                ["boots"] = new[] { ".20,.14 .46,.14 .46,.32 .36,.32 .36,.84 .20,.84", ".54,.14 .86,.14 .86,.28 .72,.32 .72,.84 .54,.84" },
                ["amulet"] = new[] { ".24,.88 .32,.88 .50,.56 .68,.88 .76,.88 .54,.50 .46,.50", ".50,.52 .68,.30 .50,.08 .32,.30", "-.50,.42 .58,.30 .50,.18 .42,.30" },
                ["coin"] = new[] { "c .5 .5 .42", "-c .5 .5 .30", ".45,.28 .55,.28 .55,.72 .45,.72" },
                ["close"] = new[] { ".18,.24 .24,.18 .82,.76 .76,.82", ".76,.18 .82,.24 .24,.82 .18,.76" },
                ["ore"] = new[] { ".16,.18 .84,.18 .92,.52 .66,.86 .30,.82 .10,.48", "-.34,.42 .58,.68 .64,.62 .40,.36" },
            };

            foreach (var kv in polyIcons)
                iconMap[kv.Key] = EnsurePolyIcon("pearl_icon_" + kv.Key, kv.Value);

            spStar4 = iconMap["star4"];
            spArrow = iconMap["arrow"];
            spCornerGold = iconMap["corner_gold"];
        }

        static float ChamferDist(float x, float y, float center, float halfBox, float cutSum)
        {
            float ax = Mathf.Abs(x - center);
            float ay = Mathf.Abs(y - center);
            return Mathf.Max(Mathf.Max(ax - halfBox, ay - halfBox), (ax + ay - cutSum) * 0.7071f);
        }

        static Sprite EnsureSprite(string name, int size, int border, Func<float, float, float> alphaFn)
        {
            string path = $"{SpriteDir}/{name}.png";
            if (!File.Exists(path))
            {
                var px = new Color32[size * size];
                for (int i = 0; i < px.Length; i++)
                {
                    float a = Mathf.Clamp01(alphaFn(i % size + 0.5f, i / size + 0.5f));
                    px[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * a));
                }
                WritePngSprite(path, size, px, border);
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Sprite EnsurePolyIcon(string name, string[] parts)
        {
            string path = $"{SpriteDir}/{name}.png";
            if (!File.Exists(path))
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
                        float x = (i % size + (s % sub + 0.5f) / sub) / size;
                        float y = (i / size + (s / sub + 0.5f) / sub) / size;
                        bool on = false;
                        foreach (var (cut, inside) in shapes) if (inside(x, y)) on = !cut;
                        if (on) hits++;
                    }
                    px[i] = new Color32(255, 255, 255, (byte)(255 * hits / (sub * sub)));
                }
                WritePngSprite(path, size, px, 0);
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void WritePngSprite(string path, int size, Color32[] px, int border)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var im = (TextureImporter)AssetImporter.GetAtPath(path);
            im.textureType = TextureImporterType.Sprite;
            im.spriteImportMode = SpriteImportMode.Single;
            im.alphaIsTransparency = true;
            im.mipmapEnabled = border == 0;
            im.filterMode = border == 0 ? FilterMode.Trilinear : FilterMode.Bilinear;
            im.wrapMode = TextureWrapMode.Clamp;
            im.textureCompression = TextureImporterCompression.Uncompressed;
            im.spriteBorder = Vector4.one * border;
            im.SaveAndReimport();
        }

        static void SetupMaterials()
        {
            font = TMP_Settings.defaultFontAsset;
            if (font == null)
                font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

            string darkTextPath = GenDir + "/PrototypeTextOnDark.mat";
            fontDarkMat = AssetDatabase.LoadAssetAtPath<Material>(darkTextPath);
            if (fontDarkMat == null && font != null)
            {
                fontDarkMat = new Material(font.material) { name = "PrototypeTextOnDark" };
                AssetDatabase.CreateAsset(fontDarkMat, darkTextPath);
            }
            if (fontDarkMat != null)
            {
                fontDarkMat.EnableKeyword("OUTLINE_ON");
                fontDarkMat.EnableKeyword("UNDERLAY_ON");
                fontDarkMat.SetFloat("_OutlineWidth", 0.12f);
                fontDarkMat.SetColor("_OutlineColor", new Color(0.08f, 0.11f, 0.15f, 0.92f));
                fontDarkMat.SetColor("_UnderlayColor", new Color(0.04f, 0.06f, 0.10f, 0.85f));
                fontDarkMat.SetFloat("_UnderlayOffsetX", 0.5f);
                fontDarkMat.SetFloat("_UnderlayOffsetY", -0.6f);
                fontDarkMat.SetFloat("_UnderlaySoftness", 0.28f);
                EditorUtility.SetDirty(fontDarkMat);
            }

            var shader = Shader.Find("Eldren/UIPrototype/PrototypeGlassUI");
            string glassMatPath = GenDir + "/PrototypePearlGlass.mat";
            glassPearlMat = AssetDatabase.LoadAssetAtPath<Material>(glassMatPath);
            if (glassPearlMat == null && shader != null)
            {
                glassPearlMat = new Material(shader) { name = "PrototypePearlGlass" };
                AssetDatabase.CreateAsset(glassPearlMat, glassMatPath);
            }
            if (glassPearlMat != null && shader != null)
            {
                glassPearlMat.shader = shader;
                glassPearlMat.SetColor("_TopColor", new Color(1.04f, 1.05f, 1.06f, 1f));
                glassPearlMat.SetColor("_BottomColor", new Color(0.88f, 0.91f, 0.94f, 1f));
                glassPearlMat.SetColor("_SheenColor", new Color(1f, 1f, 1f, 0.16f));
                glassPearlMat.SetColor("_WarmGlow", new Color(0.90f, 0.76f, 0.45f, 0.06f));
                EditorUtility.SetDirty(glassPearlMat);
            }
        }

        // =====================================================================
        // 2. COMPONENTES BASE ESTILO REFERÊNCIA (PORCELANA PEROLADA + OURO)
        // =====================================================================

        static RectTransform Rect(string name, Transform parent)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.SetParent(parent, false);
            r.gameObject.layer = 5;
            return r;
        }

        static T Place<T>(T c, float ax, float ay, float x, float y, float w, float h) where T : Component
        {
            var r = (RectTransform)c.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(ax, ay);
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(w, h);
            return c;
        }

        static T Stretch<T>(T c, float left = 0, float bottom = 0, float right = 0, float top = 0) where T : Component
        {
            var r = (RectTransform)c.transform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.offsetMin = new Vector2(left, bottom);
            r.offsetMax = new Vector2(-right, -top);
            return c;
        }

        static Image Img(string name, Transform parent, Sprite sp, Color col)
        {
            var i = Rect(name, parent).gameObject.AddComponent<Image>();
            i.sprite = sp;
            i.color = col;
            i.raycastTarget = false;
            if (sp && sp.border != Vector4.zero) i.type = Image.Type.Sliced;
            return i;
        }

        /// <summary>Texto limpo escuro para fundos perolados claros (sem outline preto pesado).</summary>
        static TextMeshProUGUI Txt(string name, Transform parent, string text, float size, Color col,
            TextAlignmentOptions align = TextAlignmentOptions.Left, FontStyles style = FontStyles.Normal, bool onDark = false)
        {
            var t = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font;
            if (onDark && fontDarkMat != null) t.fontSharedMaterial = fontDarkMat;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.characterSpacing = 0.6f;
            t.color = col;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>
        /// Painel perolado fosco estilo SAO/Genshin com sombra difusa suave, aro interno branco e cantoneiras douradas!
        /// </summary>
        static Image PearlCard(string name, Transform parent, Color fill, Color borderCol,
            bool goldCorners = true, float shadowSpread = 20f, float shadowDropY = 8f, float shadowAlpha = 0.45f)
        {
            var card = Img(name, parent, spPanel, fill);
            if (glassPearlMat) card.material = glassPearlMat;

            var sh = Img("DropShadow", card.transform, spShadowPanel, new Color(0.05f, 0.09f, 0.14f, shadowAlpha));
            Stretch(sh, -shadowSpread, -(shadowSpread + shadowDropY), -shadowSpread, -(shadowSpread - shadowDropY * 0.5f));
            sh.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            // Chanfro branco puro interno (bevel de porcelana da referência)
            var innerWhite = Img("BevelBranco", card.transform, spPanelInner, new Color(1f, 1f, 1f, 0.85f));
            Stretch(innerWhite, 2, 2, 2, 2);
            innerWhite.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            // Borda externa
            var b = Img("Borda", card.transform, spPanelBorder, borderCol);
            Stretch(b);
            b.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            if (goldCorners)
            {
                // Cantoneiras metálicas douradas nos cantos chanfrados (igual à imagem de referência!)
                var corners = new (float ax, float ay, float rot)[]
                {
                    (0f, 1f, 0f),
                    (1f, 1f, -90f),
                    (1f, 0f, -180f),
                    (0f, 0f, -270f)
                };
                for (int i = 0; i < corners.Length; i++)
                {
                    var (ax, ay, rot) = corners[i];
                    var cg = Img("CantoneiraOuro_" + i, card.transform, spCornerGold, ColGold);
                    Place(cg, ax, ay, ax == 0 ? 15f : -15f, ay == 0 ? 15f : -15f, 34f, 34f);
                    cg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    cg.rectTransform.localRotation = Quaternion.Euler(0, 0, rot);
                    cg.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                }
            }
            return card;
        }

        static Button PearlButton(string name, Transform parent, string label, bool goldAccent = false, float fontSize = 17f, string iconId = null)
        {
            Color bg = goldAccent ? new Color(0.89f, 0.74f, 0.42f, 0.98f) : Alpha(ColPearlTop, 0.96f);
            Color border = goldAccent ? ColGoldDeep : ColSilverBorder;
            Color ink = goldAccent ? Hex("#3A270A") : ColInkDark;

            var card = PearlCard(name, parent, bg, border, !goldAccent, 12f, 5f, 0.38f);
            card.raycastTarget = true;

            float leftPad = 14f;
            if (!string.IsNullOrEmpty(iconId) && iconMap.TryGetValue(iconId, out var ic))
            {
                var icImg = Img("Icone", card.transform, ic, goldAccent ? Hex("#3A270A") : ColGoldDeep);
                Place(icImg, 0f, 0.5f, 14f, 0f, 20f, 20f);
                leftPad = 40f;
            }

            var txt = Txt("Texto", card.transform, label, fontSize, ink,
                string.IsNullOrEmpty(iconId) ? TextAlignmentOptions.Center : TextAlignmentOptions.Left, FontStyles.Bold);
            Stretch(txt, leftPad, 2, 12, 2);

            var btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = card;
            var fx = card.gameObject.AddComponent<PrototypeHoverFX>();
            fx.borderGraphic = card.transform.Find("Borda")?.GetComponent<Graphic>();
            fx.normalBorder = border;
            fx.hoverBorder = ColGoldDeep;
            return btn;
        }

        static void BuildSAOSlantedGauge(Transform parent, string name, float x, float y, float w, float h,
            Color fillTop, Color fillBot, float fillRatio, float ghostRatio,
            out PrototypeSlantedBar mainBar, out PrototypeSlantedBar ghostBar)
        {
            var holder = Rect(name, parent);
            Place(holder, 0f, 1f, x, y, w, h);

            float sk = h * 0.55f;

            // Moldura metálica cinza-prata ao redor do trilho
            var rim = Rect("Moldura", holder).gameObject.AddComponent<PrototypeSlantedBar>();
            rim.topColor = Hex("#8E9DAB");
            rim.bottomColor = Hex("#B9C6D2");
            rim.leftSlant = sk;
            rim.slant = sk;
            rim.specularHighlight = false;
            rim.raycastTarget = false;
            Stretch(rim);

            // Trilho escuro recuado (#24313C igual à imagem de referência)
            var track = Rect("Trilho", holder).gameObject.AddComponent<PrototypeSlantedBar>();
            track.topColor = Hex("#1B252E");
            track.bottomColor = ColTrackDark;
            track.leftSlant = sk - 1.5f;
            track.slant = sk - 1.5f;
            track.specularHighlight = false;
            track.raycastTarget = false;
            Stretch(track, 2f, 2f, 2f, 2f);

            // Barra fantasma de dano residual
            ghostBar = Rect("Ghost", holder).gameObject.AddComponent<PrototypeSlantedBar>();
            ghostBar.topColor = Hex("#FFE082");
            ghostBar.bottomColor = Hex("#EF6C57");
            ghostBar.leftSlant = sk - 1.5f;
            ghostBar.slant = sk - 1.5f;
            ghostBar.specularHighlight = false;
            ghostBar.raycastTarget = false;
            ghostBar.Fill = ghostRatio;
            Stretch(ghostBar, 2f, 2f, 2f, 2f);

            // Barra principal brilhante
            mainBar = Rect("Valor", holder).gameObject.AddComponent<PrototypeSlantedBar>();
            mainBar.topColor = fillTop;
            mainBar.bottomColor = fillBot;
            mainBar.leftSlant = sk - 1.5f;
            mainBar.slant = sk - 1.5f;
            mainBar.specularHighlight = true;
            mainBar.raycastTarget = false;
            mainBar.Fill = fillRatio;
            Stretch(mainBar, 2f, 2f, 2f, 2f);
        }

        // =====================================================================
        // 3. HIERARQUIA COMPLETA 1:1 COM A IMAGEM DE REFERÊNCIA
        // =====================================================================

        static void BuildCompleteUIHierarchy()
        {
            var rootGo = new GameObject("UI_Prototype_Showcase");
            var ctrl = rootGo.AddComponent<PrototypeShowcaseController>();
            ctrl.sharedFont = font;
            ctrl.showcaseCamera = Camera.main ? Camera.main.transform : null;

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(rootGo.transform, false);
                es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            var canvas = MakeOverlayCanvas("Canvas_UI_Prototype", rootGo.transform, 50);

            ctrl.hudGroup = MakeScreenLayer("1_Layer_HUD_Referencia", canvas.transform, true);
            ctrl.dialogueGroup = MakeScreenLayer("2_Layer_Dialogo_Pearl", canvas.transform, false);
            ctrl.menuGroup = MakeScreenLayer("3_Layer_Menu_Pearl", canvas.transform, false);
            ctrl.mainMenuGroup = MakeScreenLayer("4_Layer_MainMenu_Pearl", canvas.transform, false);
            ctrl.toastGroup = MakeScreenLayer("5_Layer_Toast_Pearl", canvas.transform, false);
            ctrl.toastGroup.blocksRaycasts = false;
            ctrl.toastGroup.interactable = false;

            BuildReferenceHudLayer(ctrl.hudGroup.transform, ctrl);
            BuildPearlDialogueLayer(ctrl.dialogueGroup.transform, ctrl);
            BuildPearlInGameMenuLayer(ctrl.menuGroup.transform, ctrl);
            BuildPearlMainMenuLayer(ctrl.mainMenuGroup.transform, ctrl);
            BuildPearlToastBanner(ctrl.toastGroup.transform, ctrl);
            BuildTopPrototypeDemoBar(canvas.transform, ctrl);
        }

        static Canvas MakeOverlayCanvas(string name, Transform parent, int order)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.matchWidthOrHeight = 0.5f;
            return c;
        }

        static CanvasGroup MakeScreenLayer(string name, Transform parent, bool visibleInEditMode)
        {
            var r = Rect(name, parent);
            Stretch(r);
            var cg = r.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = visibleInEditMode ? 1f : 0f;
            cg.interactable = visibleInEditMode;
            cg.blocksRaycasts = visibleInEditMode;
            return cg;
        }

        // -------------------- TELA 1: HUD FIEL À IMAGEM DE REFERÊNCIA --------------------

        static void BuildReferenceHudLayer(Transform parent, PrototypeShowcaseController ctrl)
        {
            // === 1. TOPO ESQUERDO: MEDALHÃO DE ESPADAS CRUZADAS + PLACA PEROLADA ===
            var pRoot = Rect("TopLeft_PlayerStatus", parent);
            Place(pRoot, 0f, 1f, 34f, -30f, 590f, 152f);

            // Placa perolada acoplada à direita do medalhão
            var statusCard = PearlCard("PlacaPeroladaStatus", pRoot, Alpha(ColPearlTop, 0.94f), ColSilverBorder, true, 22f, 9f, 0.45f);
            Place(statusCard, 0f, 1f, 78f, -10f, 496f, 126f);

            // Linha 1: Kaelen · Espadachim   108/120
            Place(Txt("NomeClasse", statusCard.transform, "Kaelen · <color=#1D849B>Espadachim</color>", 22f, ColInkDark, TextAlignmentOptions.Left, FontStyles.Bold), 0f, 1f, 64f, -13f, 290f, 30f);
            ctrl.hpHeaderValueText = Place(Txt("TopoHP", statusCard.transform, "108/120", 21f, ColInkDark, TextAlignmentOptions.Right, FontStyles.Bold), 1f, 1f, -26f, -14f, 120f, 28f);

            // Linha 2: Rótulo HP + Barra Verde Brilhante com valor interno "108 / 120"
            Place(Txt("LblHP", statusCard.transform, "HP", 16f, ColInkSec, TextAlignmentOptions.Left, FontStyles.Bold), 0f, 1f, 62f, -51f, 36f, 24f);
            BuildSAOSlantedGauge(statusCard.transform, "BarraHP", 94f, -49f, 372f, 26f, ColHpTop, ColHpBot, 108f / 120f, 108f / 120f, out ctrl.hpBar, out ctrl.hpGhostBar);
            ctrl.hpValueText = Place(Txt("TxtDentroHP", statusCard.transform, "108 / 120", 14.5f, Color.white, TextAlignmentOptions.Right, FontStyles.Bold, true), 0f, 1f, 280f, -50f, 170f, 24f);

            // Linha 3: Ícone "+" + Barra Azul/Ciano + "64 / 80" à direita
            Place(Img("IconeMais", statusCard.transform, iconMap["plus"], ColInkSec), 0f, 1f, 64f, -89f, 18f, 18f);
            BuildSAOSlantedGauge(statusCard.transform, "BarraMP", 94f, -86f, 276f, 22f, ColMpTop, ColMpBot, 64f / 80f, 64f / 80f, out ctrl.mpBar, out _);
            ctrl.mpValueText = Place(Txt("TxtMP", statusCard.transform, "64 / 80", 17f, ColInkDark, TextAlignmentOptions.Right, FontStyles.Bold), 1f, 1f, -24f, -84f, 104f, 24f);

            // Medalhão Circular Escuro com Aro Duplo de Ouro e Espadas Cruzadas (por cima da borda esquerda da placa)
            var med = Rect("MedalhaoClasse", pRoot);
            Place(med, 0f, 1f, 0f, 0f, 134f, 134f);

            Stretch(Img("SombraMed", med, spShadowCircle, new Color(0.04f, 0.08f, 0.13f, 0.62f)), -16, -20, -16, -12);
            Stretch(Img("AroOuroExterno", med, spCircle, ColGold), 2, 2, 2, 2);
            Stretch(Img("AroPrataMeio", med, spCircle, ColPearlTop), 7, 7, 7, 7);
            Stretch(Img("FundoArdosia", med, spCircle, ColMedallionDark), 11, 11, 11, 11);
            Stretch(Img("AroOuroInterno", med, spRing, Alpha(ColGold, 0.78f)), 14, 14, 14, 14);

            // Ponteira dourada no topo do medalhão (igual à referência!)
            Place(Img("PonteiraTopo", med, spArrow, ColGold), 0.5f, 1f, 0f, 6f, 20f, 16f);

            // Espadas cruzadas douradas no centro
            Place(Img("SombraEspadas", med, iconMap["crossed_swords"], new Color(0, 0, 0, 0.45f)), 0.5f, 0.5f, 1.5f, -2f, 58f, 58f);
            Place(Img("EspadasCruzadas", med, iconMap["crossed_swords"], ColGold), 0.5f, 0.5f, 0f, 0f, 58f, 58f);

            // Placa chanfrada "Nv.3" na base do medalhão
            var lvPlaque = PearlCard("PlacaNivel", med, ColMedallionDark, ColGold, false, 10f, 4f, 0.55f);
            lvPlaque.material = null;
            Place(lvPlaque, 0.5f, 0f, 0f, -6f, 88f, 32f);
            Stretch(Txt("TxtNv", lvPlaque.transform, "Nv.3", 18f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, true));

            // === 2. TOPO DIREITO: FITAS PEROLADAS + MINIMAPA RADAR DOURADO ===
            var trRoot = Rect("TopRight_MinimapCluster", parent);
            Place(trRoot, 1f, 1f, -34f, -24f, 540f, 194f);

            // Tag superior "SAFE AREA"
            var safeTag = Img("SafeAreaTag", trRoot, spPanel, Alpha(Hex("#CBE6DF"), 0.92f));
            Place(safeTag, 1f, 1f, -158f, -16f, 108f, 22f);
            Stretch(Txt("SafeTxt", safeTag.transform, "SAFE AREA", 11.5f, Hex("#197A56"), TextAlignmentOptions.Center, FontStyles.Bold));

            // Fita 1 (estendendo para a esquerda da bússola): "Valebruma - Segura"
            var rib1 = PearlCard("FitaRegiao", trRoot, Alpha(ColPearlTop, 0.95f), ColGold, false, 16f, 6f, 0.40f);
            Place(rib1, 1f, 1f, -138f, -38f, 344f, 46f);
            Place(Img("FrisoEsq1", rib1.transform, spCornerGold, ColGold), 0f, 0.5f, 16f, 0f, 30f, 30f).rectTransform.localRotation = Quaternion.Euler(0, 0, 45f);
            Stretch(Txt("TxtRegiao", rib1.transform, "Valebruma - <color=#1E8E48>Segura</color>", 20f, ColInkDark, TextAlignmentOptions.Center, FontStyles.Bold), 26, 2, 42, 2);

            // Fita 2 abaixo: "⚡ Testar Dano HP" (clicável!)
            ctrl.testDamageButton = PearlButton("FitaTestarDano", trRoot, "Testar Dano HP", false, 18f, "bolt");
            Place(ctrl.testDamageButton, 1f, 1f, -142f, -94f, 306f, 44f);

            // Bússola Radar Circular à direita (sobrepondo a ponta direita das fitas, igual à referência!)
            var compass = Rect("BussolaRadar", trRoot);
            Place(compass, 1f, 1f, 0f, -6f, 178f, 178f);

            Stretch(Img("SombraRadar", compass, spShadowCircle, new Color(0.03f, 0.07f, 0.12f, 0.62f)), -18, -22, -18, -12);

            // Pontas cardeais douradas externas
            Place(Img("PontaOeste", compass, spDiamond, ColGold), 0f, 0.5f, -5f, 0f, 18f, 18f);
            Place(Img("PontaLeste", compass, spDiamond, ColGold), 1f, 0.5f, 5f, 0f, 18f, 18f);
            Place(Img("PontaSul", compass, spDiamond, ColGold), 0.5f, 0f, 0f, -5f, 18f, 18f);

            Stretch(Img("AroOuro Grosso", compass, spCircle, ColGold));
            Stretch(Img("AroEscuro", compass, spCircle, Hex("#1C343D")), 7, 7, 7, 7);

            var mapMask = Img("MascaraRadar", compass, spCircle, Color.white);
            Stretch(mapMask, 10, 10, 10, 10);
            mapMask.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var mapTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Map.png");
            var rawMap = Rect("MapaFundo", mapMask.transform).gameObject.AddComponent<RawImage>();
            Stretch(rawMap);
            rawMap.texture = mapTex;
            rawMap.uvRect = new Rect(0.41f, 0.41f, 0.18f, 0.18f);
            rawMap.color = new Color(0.42f, 0.68f, 0.68f, 0.85f); // Tinta radar verde-azulada da referência!
            rawMap.raycastTarget = false;

            Stretch(Img("GradeRadar", mapMask.transform, spRadarGrid, new Color(0.75f, 0.96f, 0.98f, 0.55f)));
            Stretch(Img("AnelInternoOuro", compass, spRing, Alpha(ColGold, 0.72f)), 11, 11, 11, 11);

            // Medalhão "N" escuro no topo da bússola
            var nBadge = Img("BadgeNorte", compass, spCircle, ColMedallionDark);
            Place(nBadge, 0.5f, 1f, 0f, 7f, 30f, 30f);
            Stretch(Img("AroN", nBadge.transform, spRing, ColGold));
            Stretch(Txt("TxtN", nBadge.transform, "N", 15f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, true));

            // Estrela e ponto de missão + Seta Ciano central
            Place(Img("EstrelaPin", compass, spStar4, Hex("#E2F8FF")), 0.5f, 0.5f, 34f, 26f, 20f, 20f);
            Place(Img("PontoOuro", compass, spCircle, ColGold), 0.5f, 0.5f, -26f, -28f, 8f, 8f);
            ctrl.minimapPlayerArrow = Place(Img("SetaCentro", compass, spArrow, Hex("#7AF0FF")), 0.5f, 0.5f, 0f, 0f, 26f, 26f).rectTransform;

            // === 3. DIREITA: RASTREADOR DE MISSÕES PEROLADO ("✦ Rostos de Valebruma") ===
            var qtCard = PearlCard("QuestTracker_Pearl", parent, Alpha(ColPearlTop, 0.93f), ColSilverBorder, true, 22f, 10f, 0.44f);
            Place(qtCard, 1f, 1f, -34f, -242f, 520f, 214f);

            // Cabeçalho claro com estrela bronze e pílula "Nv.1"
            Place(Img("EstrelaQuest", qtCard.transform, spStar4, ColBronzeTitle), 0f, 1f, 24f, -20f, 22f, 22f);
            ctrl.questTrackerTitle = Place(Txt("TituloQuest", qtCard.transform, "Rostos de Valebruma", 22f, ColBronzeTitle, TextAlignmentOptions.Left, FontStyles.Bold), 0f, 1f, 56f, -16f, 340f, 30f);

            var nvPill = Img("PillNv1", qtCard.transform, spPanel, ColPearlSub);
            Place(nvPill, 1f, 1f, -22f, -16f, 68f, 30f);
            nvPill.raycastTarget = true;
            Stretch(Txt("TxtNv1", nvPill.transform, "Nv.1", 16f, ColInkDark, TextAlignmentOptions.Center, FontStyles.Bold));
            ctrl.questTrackerToggle = nvPill.gameObject.AddComponent<Button>();

            Place(Img("DivisorQuest", qtCard.transform, null, Hex("#C7D3DE")), 0.5f, 1f, 0f, -58f, 476f, 1.5f);

            var goalsRoot = Rect("ObjetivosQuest", qtCard.transform);
            Place(goalsRoot, 0f, 1f, 24f, -72f, 472f, 128f);
            ctrl.questTrackerGoalsRoot = goalsRoot.gameObject;

            var qRows = new (string label, string right, bool done)[]
            {
                ("Fale com o ferreiro Borin", "OK", true),
                ("Encontre a estalagem", "34m", false),
                ("Aviso na casa do moleiro", "58m", false)
            };
            for (int i = 0; i < qRows.Length; i++)
            {
                var r = Rect("QRow_" + i, goalsRoot);
                Place(r, 0f, 1f, 0f, -i * 41f, 472f, 36f);
                Place(Img("Losango", r, qRows[i].done ? spDiamond : spDiamondLine, qRows[i].done ? ColEmerald : ColInkDark), 0f, 0.5f, 4f, 0f, 15f, 15f);
                Place(Txt("Texto", r, qRows[i].label, 19f, ColInkDark, TextAlignmentOptions.Left, FontStyles.Normal), 0f, 0.5f, 28f, 0f, 360f, 30f);
                Place(Txt("Dist", r, qRows[i].right, 19f, qRows[i].done ? ColEmerald : ColTealAccent, TextAlignmentOptions.Right, FontStyles.Bold), 1f, 0.5f, -4f, 0f, 84f, 30f);
            }

            // === 4. CANTO INFERIOR ESQUERDO: CHAT COM ABAS TRAPEZOIDAIS DE PASTA ===
            BuildReferenceChatBox(parent, ctrl);

            // === 5. CANTO INFERIOR DIREITO: DOCK PARALELOGRAMO INCLINADO + BARRA EXP ===
            BuildReferenceSlantedHotbar(parent, ctrl);
        }

        static void BuildReferenceChatBox(Transform parent, PrototypeShowcaseController ctrl)
        {
            var chatRoot = Rect("BottomLeft_ChatFolder", parent);
            Place(chatRoot, 0f, 0f, 34f, 28f, 596f, 272f);

            // 3 Abas Trapezoidais estilo pasta no topo esquerdo ("Geral", "Combate", "Missões")
            string[] tabNames = { "Geral", "Combate", "Missões" };
            ctrl.chatTabButtons = new Button[tabNames.Length];
            for (int i = 0; i < tabNames.Length; i++)
            {
                bool active = i == 0;
                var tabHolder = Rect("ChatTab_" + tabNames[i], chatRoot);
                Place(tabHolder, 0f, 1f, 6f + i * 136f, 0f, 144f, 44f);

                var plate = tabHolder.gameObject.AddComponent<PrototypeAngledPlate>();
                plate.topLeftInset = 14f;
                plate.topRightInset = 18f;
                plate.topColor = active ? ColPearlTop : Hex("#CBD5DF");
                plate.bottomColor = active ? ColPearlCard : Hex("#B8C4D0");
                plate.raycastTarget = true;

                // Friso dourado na aba ativa (igual à aba Geral da referência!)
                var goldTrim = Img("FrisoOuro", tabHolder, null, ColGold);
                Place(goldTrim, 0.5f, 1f, -2f, -2f, 110f, 3.5f);
                goldTrim.enabled = active;

                Stretch(Txt("Lbl", tabHolder, tabNames[i], 18f, active ? ColInkDark : ColInkSec, TextAlignmentOptions.Center, FontStyles.Bold), 12, 2, 12, 2);

                var btn = tabHolder.gameObject.AddComponent<Button>();
                btn.targetGraphic = plate;
                ctrl.chatTabButtons[i] = btn;
            }

            // Corpo principal perolado do Chat com cantoneiras douradas
            var body = PearlCard("CorpoChatPerolado", chatRoot, Alpha(ColPearlTop, 0.94f), ColSilverBorder, true, 22f, 10f, 0.46f);
            Place(body, 0f, 0f, 0f, 0f, 596f, 232f);
            ctrl.chatBodyRoot = body.gameObject;

            // ScrollView de mensagens
            var scrollGo = Rect("ChatScrollView", body.transform);
            Place(scrollGo, 0f, 1f, 22f, -16f, 552f, 142f);
            var sr = scrollGo.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;

            var vp = Rect("Viewport", scrollGo);
            Stretch(vp);
            vp.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.005f);
            vp.gameObject.AddComponent<RectMask2D>();

            var content = Rect("Content", vp);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.padding = new RectOffset(2, 4, 2, 4);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = vp;
            sr.content = content;
            ctrl.chatScrollRect = sr;
            ctrl.chatMessagesContent = content;

            // Mensagens idênticas à imagem de referência já visíveis no Edit Mode!
            string[] refLines =
            {
                "<color=#1A759F><b>[Sistema]</b></color> Bem-vindo a Valebruma.",
                "<color=#9A671E><b>[Missão]</b></color> Borin marcou a Mina no mapa.",
                "<color=#1E8A46><b>[Mira]</b></color> As lanternas do leste estão acesas!"
            };
            for (int i = 0; i < refLines.Length; i++)
                Txt("Line_" + i, content, refLines[i], 18.5f, ColInkDark);

            // Campo de texto cinza-azulado recuado ("Enviar mensagem...") + Botão Dourado "Ir"
            var inputBg = Img("CampoMensagem", body.transform, spPanel, ColRecessedInput);
            Place(inputBg, 0f, 0f, 20f, 16f, 488f, 46f);
            inputBg.raycastTarget = true;
            Stretch(Img("BordaInterna", inputBg.transform, spPanelBorder, Hex("#9AA8B6")));

            var textArea = Rect("TextArea", inputBg.transform);
            Stretch(textArea, 16, 6, 16, 6);
            textArea.gameObject.AddComponent<RectMask2D>();
            var ph = Stretch(Txt("Placeholder", textArea, "Enviar mensagem...", 18f, Hex("#556474")));
            var inpTxt = Stretch(Txt("Texto", textArea, "", 18f, ColInkDark));
            inpTxt.textWrappingMode = TextWrappingModes.NoWrap;

            var field = inputBg.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = inputBg;
            field.textViewport = textArea;
            field.textComponent = inpTxt;
            field.placeholder = ph;
            field.fontAsset = font;
            field.pointSize = 18f;
            field.caretColor = ColInkDark;
            field.customCaretColor = true;
            ctrl.chatInput = field;

            // Botão metálico dourado "Ir" à direita
            ctrl.chatSendButton = PearlButton("BtnIr", body.transform, "Ir", true, 19f);
            Place(ctrl.chatSendButton, 1f, 0f, -20f, 16f, 60f, 46f);
        }

        static void BuildReferenceSlantedHotbar(Transform parent, PrototypeShowcaseController ctrl)
        {
            var dockRoot = Rect("BottomRight_SlantedHotbar", parent);
            Place(dockRoot, 1f, 0f, -38f, 24f, 610f, 152f);

            // Sombra do Dock Paralelogramo
            var dockShadow = Rect("SombraDock", dockRoot).gameObject.AddComponent<PrototypeAngledPlate>();
            dockShadow.topLeftInset = 32f;
            dockShadow.topRightInset = -32f;
            dockShadow.topColor = new Color(0.04f, 0.08f, 0.13f, 0.42f);
            dockShadow.bottomColor = new Color(0.02f, 0.05f, 0.10f, 0.55f);
            dockShadow.raycastTarget = false;
            Place(dockShadow, 0.5f, 0f, -10f, 32f, 566f, 108f);

            // Borda externa prata-dourada do Dock Paralelogramo
            var dockRim = Rect("BordaDock", dockRoot).gameObject.AddComponent<PrototypeAngledPlate>();
            dockRim.topLeftInset = 32f;
            dockRim.topRightInset = -32f;
            dockRim.topColor = Color.white;
            dockRim.bottomColor = ColGold;
            dockRim.raycastTarget = false;
            Place(dockRim, 0.5f, 0f, -14f, 40f, 564f, 106f);

            // Placa principal perolada inclinada em paralelogramo (igual ao canto inferior direito da referência!)
            var dockPlate = Rect("PlacaParalelogramo", dockRoot).gameObject.AddComponent<PrototypeAngledPlate>();
            dockPlate.topLeftInset = 31f;
            dockPlate.topRightInset = -31f;
            dockPlate.topColor = Alpha(ColPearlTop, 0.95f);
            dockPlate.bottomColor = Alpha(ColPearlSub, 0.96f);
            dockPlate.raycastTarget = false;
            Place(dockPlate, 0.5f, 0f, -14f, 43f, 556f, 100f);

            // 5 Medalhões Circulares Escuros com Aro Grosso de Ouro (1, 2, 3, 4, Q — fiéis à referência!)
            var slots = new (string key, string ic, Color icCol)[]
            {
                ("1", "crossed_swords", ColGold),
                ("2", "chalice", ColGold),
                ("3", "leaf", Hex("#7EE868")),
                ("4", "bolt", Color.white),
                ("Q", "vial", Hex("#6BF2FF"))
            };

            int n = slots.Length;
            ctrl.hotbarSlots = new Button[n];
            ctrl.hotbarCooldownFills = new Image[n];
            ctrl.hotbarCooldownTexts = new TextMeshProUGUI[n];
            ctrl.hotbarReadyFlashes = new Image[n];

            float startX = -((n - 1) * 100f) * 0.5f + 4f;
            for (int i = 0; i < n; i++)
            {
                var (key, icId, icCol) = slots[i];
                var sHolder = Rect("Slot_" + key, dockPlate.transform);
                Place(sHolder, 0.5f, 0.5f, startX + i * 100f, 4f, 80f, 80f);

                Stretch(Img("SombraSlot", sHolder, spShadowCircle, new Color(0.05f, 0.09f, 0.14f, 0.55f)), -10, -14, -10, -6);
                var outerGold = Img("AroOuro", sHolder, spCircle, ColGold);
                Stretch(outerGold);
                var well = Img("MioloArdosia", sHolder, spCircle, ColMedallionDark);
                Stretch(well, 5, 5, 5, 5);
                well.raycastTarget = true;

                Stretch(Img("BrilhoInterno", sHolder, spGlowRadial, Alpha(icCol, 0.20f)), 10, 10, 10, 10);
                Place(Img("SombraIc", sHolder, iconMap[icId], new Color(0, 0, 0, 0.45f)), 0.5f, 0.5f, 1.5f, -2f, 40f, 40f);
                Place(Img("Icone", sHolder, iconMap[icId], icCol), 0.5f, 0.5f, 0f, 0f, 40f, 40f);

                var cd = Img("Cooldown", sHolder, spCircle, new Color(0.06f, 0.09f, 0.14f, 0.80f));
                Stretch(cd, 5, 5, 5, 5);
                cd.type = Image.Type.Filled;
                cd.fillMethod = Image.FillMethod.Radial360;
                cd.fillOrigin = (int)Image.Origin360.Top;
                cd.fillClockwise = false;
                cd.fillAmount = 0f;
                ctrl.hotbarCooldownFills[i] = cd;

                ctrl.hotbarReadyFlashes[i] = Stretch(Img("Flash", sHolder, spCircle, Alpha(ColMpTop, 0f)), 4, 4, 4, 4);
                ctrl.hotbarCooldownTexts[i] = Stretch(Txt("TxtCD", sHolder, "", 22f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, true));

                // Keycap escura na base ("1", "2", "3", "4", "Q")
                var keyCap = Img("Keycap", sHolder, spPanel, Hex("#2B3844"));
                Place(keyCap, 0.5f, 0f, 0f, -8f, 30f, 24f);
                Stretch(Img("BordaKey", keyCap.transform, spPanelBorder, ColGold));
                Stretch(Txt("KeyTxt", keyCap.transform, key, 14f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold, true));

                var btn = well.gameObject.AddComponent<Button>();
                btn.targetGraphic = well;
                var fx = sHolder.gameObject.AddComponent<PrototypeHoverFX>();
                fx.hoverScale = 1.07f;
                fx.pressScale = 0.94f;
                ctrl.hotbarSlots[i] = btn;
            }

            // Barra "EXP" Dourada logo abaixo do Dock (fiel ao rodapé direito da referência!)
            Place(Txt("LblEXP", dockRoot, "EXP", 16f, Hex("#FCE5A2"), TextAlignmentOptions.Left, FontStyles.Bold, true), 0f, 0f, 26f, 4f, 52f, 22f);
            var expTrack = Img("TrilhoEXP", dockRoot, spPanel, Hex("#262D34"));
            Place(expTrack, 0f, 0f, 76f, 8f, 488f, 14f);
            Stretch(Img("BordaEXP", expTrack.transform, spPanelBorder, ColGoldDeep));

            var expFill = Img("FillEXP", expTrack.transform, null, ColGold);
            expFill.rectTransform.anchorMin = Vector2.zero;
            expFill.rectTransform.anchorMax = new Vector2(0.68f, 1f);
            expFill.rectTransform.offsetMin = new Vector2(3f, 3f);
            expFill.rectTransform.offsetMax = new Vector2(-3f, -3f);
            ctrl.xpFillRect = expFill.rectTransform;
        }

        // -------------------- TELA 2: DIÁLOGO DE NPC NO TEMA PEARL & GOLD --------------------

        static void BuildPearlDialogueLayer(Transform parent, PrototypeShowcaseController ctrl)
        {
            var scrim = Img("VinhetaSuave", parent, spGradV, new Color(0.05f, 0.09f, 0.14f, 0.58f));
            scrim.rectTransform.anchorMin = Vector2.zero;
            scrim.rectTransform.anchorMax = new Vector2(1f, 0f);
            scrim.rectTransform.pivot = new Vector2(0.5f, 0f);
            scrim.rectTransform.sizeDelta = new Vector2(0f, 380f);

            var catcher = Stretch(Img("ClickAvancar", parent, null, new Color(0, 0, 0, 0.01f)));
            catcher.raycastTarget = true;
            ctrl.dialogueNextZoneButton = catcher.gameObject.AddComponent<Button>();

            var box = PearlCard("CaixaDialogoPearl", parent, Alpha(ColPearlTop, 0.96f), ColGold, true, 26f, 12f, 0.52f);
            Place(box, 0.5f, 0f, 0f, 38f, 1180f, 264f);
            box.raycastTarget = true;

            // Medalhão do NPC à esquerda
            var npcMed = Rect("MedalhaoNPC", box.transform);
            Place(npcMed, 0f, 0.5f, 34f, 6f, 122f, 122f);
            Stretch(Img("Sombra", npcMed, spShadowCircle, new Color(0.04f, 0.08f, 0.14f, 0.5f)), -12, -16, -12, -8);
            Stretch(Img("AroOuro", npcMed, spCircle, ColGold));
            Stretch(Img("Fundo", npcMed, spCircle, ColMedallionDark), 6, 6, 6, 6);
            Place(Img("Avatar", npcMed, iconMap["person"], ColGold), 0.5f, 0.5f, 0f, 0f, 60f, 60f);

            // Placa de nome elevada
            var badge = PearlCard("NomeNPC", box.transform, ColMedallionDark, ColGold, false, 12f, 5f, 0.5f);
            badge.material = null;
            Place(badge, 0f, 1f, 182f, 20f, 356f, 46f);
            Place(Img("Estrela", badge.transform, spStar4, ColGold), 0f, 0.5f, 16f, 0f, 18f, 18f);
            ctrl.dialogueSpeakerText = Stretch(Txt("Speaker", badge.transform, "Mira · <color=#7AF0FF>Guardiã de Valebruma</color>", 20f, Color.white, TextAlignmentOptions.Left, FontStyles.Bold, true), 44, 2, 16, 2);

            ctrl.dialogueBodyText = Place(Txt("TextoFala", box.transform,
                "Que bom que você chegou! Os ventos que descem da Floresta dos Sussurros trouxeram ecos inquietos para perto dos muros de Valebruma.",
                22.5f, ColInkDark, TextAlignmentOptions.TopLeft), 0f, 1f, 186f, -38f, 946f, 118f);

            Place(Img("Div", box.transform, null, Hex("#C7D3DE")), 0f, 0f, 186f, 80f, 946f, 1.5f);

            var rwStrip = Rect("RecompensasIntegrada", box.transform);
            Place(rwStrip, 0f, 0f, 186f, 16f, 540f, 52f);
            ctrl.dialogueRewardStrip = rwStrip.gameObject;

            var chips = new (string txt, string ic, Color c)[]
            {
                ("+240 XP", "star4", ColTealAccent),
                ("+60 Ouro", "coin", ColBronzeTitle),
                ("2x Essência", "crystal", Hex("#7C3AED"))
            };
            for (int i = 0; i < chips.Length; i++)
            {
                var ch = PearlCard("Chip_" + i, rwStrip, ColPearlCard, Alpha(chips[i].c, 0.55f), false, 8f, 3f, 0.3f);
                Place(ch, 0f, 0.5f, i * 164f, 0f, 154f, 42f);
                Place(Img("Ic", ch.transform, iconMap[chips[i].ic], chips[i].c), 0f, 0.5f, 12f, 0f, 20f, 20f);
                Stretch(Txt("Tx", ch.transform, chips[i].txt, 15.5f, ColInkDark, TextAlignmentOptions.Left, FontStyles.Bold), 38, 2, 8, 2);
            }

            ctrl.dialogueAcceptButton = PearlButton("BtnAceitar", box.transform, "[F] Aceitar Missão", true, 18f, "star4");
            Place(ctrl.dialogueAcceptButton, 1f, 0f, -34f, 18f, 234f, 48f);

            ctrl.dialogueDeclineButton = PearlButton("BtnRecusar", box.transform, "[E] Agora não", false, 17f);
            Place(ctrl.dialogueDeclineButton, 1f, 0f, -280f, 18f, 176f, 48f);

            ctrl.dialogueStepHint = Place(Txt("Dica", box.transform, "[Clique / E] Continuar   (1/3)", 16f, ColInkSec, TextAlignmentOptions.Right, FontStyles.Bold), 1f, 0f, -38f, 26f, 320f, 24f);
        }

        // -------------------- TELA 3: MENU IN-GAME NO TEMA PEARL & GOLD --------------------

        static void BuildPearlInGameMenuLayer(Transform parent, PrototypeShowcaseController ctrl)
        {
            var scrim = Stretch(Img("BackdropMenu", parent, null, new Color(0.08f, 0.13f, 0.19f, 0.58f)));
            scrim.raycastTarget = true;

            var navCol = Rect("ColunaAbas", parent);
            Place(navCol, 0f, 0.5f, 76f, -18f, 304f, 760f);

            var tabDefs = new (string label, string icon)[]
            {
                ("Personagem", "person"),
                ("Missões", "scroll"),
                ("Inventário", "bag"),
                ("Habilidades", "bolt"),
                ("Configurações", "gear")
            };

            ctrl.menuSideTabButtons = new Button[tabDefs.Length];
            for (int i = 0; i < tabDefs.Length; i++)
            {
                var b = PearlButton("Tab_" + tabDefs[i].label, navCol, "", false, 20f);
                Place(b, 0f, 1f, 0f, -80f - i * 96f, 304f, 76f);

                var activeBar = Place(Img("BarraAtiva", b.transform, null, ColGoldDeep), 0f, 0.5f, 6f, 0f, 5f, 46f);
                activeBar.enabled = i == 1;

                var med = Place(Img("Med", b.transform, spCircle, ColMedallionDark), 0f, 0.5f, 22f, 0f, 46f, 46f);
                Stretch(Img("Aro", med.transform, spRing, ColGold));
                Place(Img("Ic", med.transform, iconMap[tabDefs[i].icon], ColGold), 0.5f, 0.5f, 0f, 0f, 24f, 24f);

                var lbl = b.transform.Find("Texto").GetComponent<TextMeshProUGUI>();
                lbl.text = tabDefs[i].label;
                lbl.alignment = TextAlignmentOptions.Left;
                Stretch(lbl, 80, 2, 16, 2);

                ctrl.menuSideTabButtons[i] = b;
            }

            var link = Place(Rect("ConectorOuro", navCol), 0f, 1f, 304f, -176f, 56f, 76f);
            Place(Img("Fio", link, null, ColGold), 0.5f, 0.5f, 0f, 0f, 56f, 3f);
            Place(Img("No", link, spDiamond, ColGoldDeep), 1f, 0.5f, 0f, 0f, 14f, 14f);
            ctrl.menuActiveIndicator = link;

            var win = PearlCard("JanelaMenuPearl", parent, Alpha(ColPearlTop, 0.96f), ColGold, true, 30f, 14f, 0.52f);
            Place(win, 0f, 0.5f, 436f, -18f, 1404f, 820f);
            win.raycastTarget = true;

            Place(Img("Estrela", win.transform, spStar4, ColBronzeTitle), 0f, 1f, 42f, -28f, 28f, 28f);
            ctrl.menuHeaderTitle = Place(Txt("Tit", win.transform, "Diário de Missões", 30f, ColInkDark, TextAlignmentOptions.Left, FontStyles.Bold), 0f, 1f, 84f, -20f, 780f, 38f);
            ctrl.menuHeaderSubtitle = Place(Txt("Sub", win.transform, "Acompanhe jornadas da história e contratos regionais", 16.5f, ColTealAccent, TextAlignmentOptions.Left, FontStyles.Bold), 0f, 1f, 84f, -58f, 820f, 24f);

            ctrl.menuCloseButton = PearlButton("BtnFechar", win.transform, "Fechar [Esc]", true, 16f, "close");
            Place(ctrl.menuCloseButton, 1f, 1f, -38f, -26f, 174f, 46f);

            Place(Img("Div", win.transform, null, Hex("#C3D0DC")), 0.5f, 1f, 0f, -96f, 1324f, 2f);

            var pageHolder = Place(Rect("Paginas", win.transform), 0f, 1f, 42f, -118f, 1320f, 664f);
            ctrl.menuTabPages = new GameObject[5];
            ctrl.menuTabPages[0] = BuildPearlCharacterPage(pageHolder);
            ctrl.menuTabPages[1] = BuildPearlQuestsPage(pageHolder, ctrl);
            ctrl.menuTabPages[2] = BuildPearlInventoryPage(pageHolder, ctrl);
            ctrl.menuTabPages[3] = BuildPearlSkillsPage(pageHolder);
            ctrl.menuTabPages[4] = BuildPearlOptionsPage(pageHolder);

            for (int i = 0; i < ctrl.menuTabPages.Length; i++)
                ctrl.menuTabPages[i].SetActive(i == 1);
        }

        static GameObject BuildPearlQuestsPage(Transform parent, PrototypeShowcaseController ctrl)
        {
            var page = Stretch(Rect("Page_Quests", parent));

            var qCards = new (string title, string reg, string badge)[]
            {
                ("Rostos de Valebruma", "História · Valebruma", "RASTREADA"),
                ("O Guardião de Musgo", "Floresta dos Sussurros", "EM CURSO"),
                ("Cristais de Pedraluz", "Mina de Pedraluz", "DISPONÍVEL")
            };

            ctrl.questListButtons = new Button[qCards.Length];
            for (int i = 0; i < qCards.Length; i++)
            {
                var qc = PearlButton("QCard_" + i, page, "", false, 18f);
                Place(qc, 0f, 1f, 0f, -i * 104f, 452f, 90f);
                qc.transform.Find("Texto").gameObject.SetActive(false);

                Place(Img("Ic", qc.transform, spStar4, ColBronzeTitle), 0f, 0.5f, 18f, 0f, 24f, 24f);
                Place(Txt("T", qc.transform, qCards[i].title, 20f, ColInkDark, TextAlignmentOptions.Left, FontStyles.Bold), 0f, 1f, 54f, -15f, 270f, 28f);
                Place(Txt("R", qc.transform, qCards[i].reg, 15.5f, ColTealAccent, TextAlignmentOptions.Left, FontStyles.Bold), 0f, 0f, 54f, 15f, 270f, 22f);
                Place(Txt("B", qc.transform, qCards[i].badge, 12f, ColBronzeTitle, TextAlignmentOptions.Right, FontStyles.Bold), 1f, 1f, -18f, -16f, 110f, 22f);
                ctrl.questListButtons[i] = qc;
            }

            var dossier = PearlCard("DossiePearl", page, ColPearlCard, ColSilverBorder, true, 16f, 6f, 0.35f);
            Place(dossier, 1f, 1f, 0f, 0f, 836f, 650f);

            ctrl.questDetailTitle = Place(Txt("Tit", dossier.transform, "Rostos de Valebruma", 28f, ColBronzeTitle, TextAlignmentOptions.Left, FontStyles.Bold), 0f, 1f, 32f, -22f, 760f, 36f);
            ctrl.questDetailRegion = Place(Txt("Reg", dossier.transform, "História · Valebruma · Nv. 1", 17f, ColTealAccent, TextAlignmentOptions.Left, FontStyles.Bold), 0f, 1f, 32f, -60f, 760f, 24f);
            ctrl.questDetailSummary = Place(Txt("Sum", dossier.transform,
                "Mira quer que você conheça os pontos vitais da vila e converse com os artesãos locais antes de partir para as estradas selvagens.",
                18.5f, ColInkDark, TextAlignmentOptions.TopLeft), 0f, 1f, 32f, -102f, 772f, 76f);

            var gBox = PearlCard("SubObjetivos", dossier.transform, ColPearlTop, ColSilverBorder, false, 10f, 4f, 0.25f);
            Place(gBox, 0f, 1f, 28f, -188f, 780f, 206f);
            Place(Txt("H", gBox.transform, "OBJETIVOS DA MISSÃO", 14f, ColInkSec, TextAlignmentOptions.Left, FontStyles.Bold), 0f, 1f, 22f, -14f, 340f, 20f);
            ctrl.questDetailGoals = Place(Txt("G", gBox.transform,
                "<color=#1E8E48><b>◆ Fale com o ferreiro Borin   (OK)</b></color>\n<color=#222E3C>◇ Encontre a estalagem   <color=#1D8299><b>34m</b></color></color>\n<color=#222E3C>◇ Aviso na casa do moleiro   <color=#1D8299><b>58m</b></color></color>",
                19f, ColInkDark, TextAlignmentOptions.TopLeft), 0f, 1f, 22f, -46f, 736f, 144f);
            ctrl.questDetailGoals.lineSpacing = 14f;

            var rBox = PearlCard("SubRecompensas", dossier.transform, ColPearlTop, ColGold, false, 10f, 4f, 0.25f);
            Place(rBox, 0f, 1f, 28f, -414f, 780f, 128f);
            Place(Txt("HR", rBox.transform, "RECOMPENSAS", 14f, ColBronzeTitle, TextAlignmentOptions.Left, FontStyles.Bold), 0f, 1f, 22f, -14f, 260f, 20f);
            ctrl.questDetailRewardLabel = Place(Txt("RL", rBox.transform, "+120 XP   ·   +25 Ouro   ·   2x Erva-bruma", 18f, ColInkDark, TextAlignmentOptions.Left, FontStyles.Bold), 0f, 0f, 22f, 26f, 720f, 36f);

            ctrl.questTrackActionBtn = PearlButton("BtnFixar", dossier.transform, "Fixar no Rastreador", true, 18f, "star4");
            Place(ctrl.questTrackActionBtn, 1f, 0f, -28f, 24f, 264f, 52f);

            return page.gameObject;
        }

        static GameObject BuildPearlInventoryPage(Transform parent, PrototypeShowcaseController ctrl)
        {
            var page = Stretch(Rect("Page_Bag", parent));

            var items = new (string name, string rarity, Color col, string icon, int count, string desc)[]
            {
                ("Elixir de Valebruma", "Raro · Consumível", ColTealAccent, "vial", 5, "Destilado cristalino preparado pelos curandeiros da vila. Restaura imediatamente 35 pontos de Vida."),
                ("Cristal Azul-Gelo", "Épico · Material Rúnico", Hex("#7C3AED"), "crystal", 3, "Cristal puro colhido nas margens frias de Pedraluz. Vibra na presença de aço encantado."),
                ("Espadas Gêmeas de Aincrad", "Lendário · Arma", ColBronzeTitle, "crossed_swords", 1, "Par de lâminas forjadas por Borin com ligas douradas (+24 Ataque)."),
                ("Erva-Bruma Fresca", "Comum · Reagente", ColEmerald, "leaf", 12, "Folhas aromáticas colhidas sob a neblina matinal da vila."),
                ("Cálice da Alvorada", "Lendário · Relíquia", ColBronzeTitle, "chalice", 1, "Relíquia cerimonial dourada que amplia a regeneração de Mana em +25%."),
                ("Minério de Pedraluz", "Raro · Forja", ColTealAccent, "ore", 8, "Veio metálico com reflexos prateados para reforço de escudos.")
            };

            ctrl.bagEntries.Clear();
            ctrl.bagSlotButtons = new Button[24];

            var gridCard = PearlCard("GradeMochila", page, ColPearlCard, ColSilverBorder, true, 16f, 6f, 0.35f);
            Place(gridCard, 0f, 1f, 0f, 0f, 824f, 650f);
            Place(Txt("Tit", gridCard.transform, "MOCHILA DO AVENTUREIRO   (6 / 24)", 16f, ColInkDark, TextAlignmentOptions.Left, FontStyles.Bold), 0f, 1f, 24f, -18f, 440f, 24f);
            Place(Txt("Ouro", gridCard.transform, "1.480 Ouro", 18f, ColBronzeTitle, TextAlignmentOptions.Right, FontStyles.Bold), 1f, 1f, -24f, -18f, 180f, 24f);

            for (int i = 0; i < 24; i++)
            {
                int cx = i % 6, cy = i / 6;
                bool has = i < items.Length;
                var cell = PearlCard("Slot_" + i, gridCard.transform, has ? ColPearlTop : ColPearlSub, has ? ColGold : ColSilverBorder, false, 8f, 3f, 0.25f);
                Place(cell, 0f, 1f, 24f + cx * 131f, -58f - cy * 140f, 120f, 126f);
                cell.raycastTarget = true;

                if (has)
                {
                    var it = items[i];
                    ctrl.bagEntries.Add(new PrototypeShowcaseController.BagEntry
                    {
                        name = it.name, rarity = it.rarity, desc = it.desc,
                        rarityColor = it.col, icon = iconMap[it.icon], count = it.count
                    });

                    var med = Place(Img("Med", cell.transform, spCircle, ColMedallionDark), 0.5f, 0.5f, 0f, 8f, 68f, 68f);
                    Stretch(Img("Aro", med.transform, spRing, ColGold));
                    Place(Img("Ic", med.transform, iconMap[it.icon], ColGold), 0.5f, 0.5f, 0f, 0f, 36f, 36f);
                    Place(Txt("Qtd", cell.transform, "x" + it.count, 15f, ColInkDark, TextAlignmentOptions.Right, FontStyles.Bold), 1f, 0f, -10f, 6f, 54f, 22f);
                }

                ctrl.bagSlotButtons[i] = cell.gameObject.AddComponent<Button>();
            }

            var insp = PearlCard("InspetorPearl", page, ColPearlTop, ColGold, true, 16f, 6f, 0.38f);
            Place(insp, 1f, 1f, 0f, 0f, 466f, 650f);

            var bigMed = Place(Img("BigMed", insp.transform, spCircle, ColMedallionDark), 0.5f, 1f, 0f, -48f, 124f, 124f);
            Stretch(Img("Aro", bigMed.transform, spRingThick, ColGold));
            ctrl.bagInspectorIcon = Place(Img("BigIc", bigMed.transform, iconMap["vial"], ColGold), 0.5f, 0.5f, 0f, 0f, 64f, 64f);

            ctrl.bagInspectorName = Place(Txt("Nm", insp.transform, items[0].name, 24f, ColInkDark, TextAlignmentOptions.Center, FontStyles.Bold), 0.5f, 1f, 0f, -190f, 410f, 34f);
            ctrl.bagInspectorRarity = Place(Txt("Rar", insp.transform, items[0].rarity, 16f, ColTealAccent, TextAlignmentOptions.Center, FontStyles.Bold), 0.5f, 1f, 0f, -228f, 410f, 24f);
            ctrl.bagInspectorDesc = Place(Txt("Ds", insp.transform, items[0].desc, 18f, ColInkSec, TextAlignmentOptions.TopLeft), 0.5f, 1f, 0f, -280f, 396f, 220f);

            ctrl.bagUseItemButton = PearlButton("BtnUsar", insp.transform, "Usar / Equipar Item", true, 18f, "star4");
            Place(ctrl.bagUseItemButton, 0.5f, 0f, 0f, 28f, 396f, 54f);

            return page.gameObject;
        }

        static GameObject BuildPearlCharacterPage(Transform parent)
        {
            var page = Stretch(Rect("Page_Character", parent));
            var left = PearlCard("EquipCard", page, ColPearlCard, ColSilverBorder, true, 16f, 6f, 0.35f);
            Place(left, 0f, 1f, 0f, 0f, 700f, 650f);
            Place(Img("HeroMed", left.transform, spCircle, ColMedallionDark), 0.5f, 0.5f, 0f, 10f, 220f, 220f);
            Place(Img("HeroIc", left.transform, iconMap["crossed_swords"], ColGold), 0.5f, 0.5f, 0f, 10f, 110f, 110f);

            var right = PearlCard("StatsCard", page, ColPearlTop, ColGold, true, 16f, 6f, 0.35f);
            Place(right, 1f, 1f, 0f, 0f, 588f, 650f);
            Place(Txt("Nm", right.transform, "Kaelen · <color=#1D849B>Espadachim</color>", 28f, ColInkDark, TextAlignmentOptions.Left, FontStyles.Bold), 0f, 1f, 32f, -26f, 500f, 36f);

            var rows = new[] { ("HP Máximo", "108 / 120"), ("Mana Astral", "64 / 80"), ("Ataque Físico", "54 (+18)"), ("Defesa", "42 (+12)"), ("Velocidade", "6.4 m/s") };
            for (int i = 0; i < rows.Length; i++)
            {
                var r = PearlCard("R_" + i, right.transform, ColPearlCard, ColSilverBorder, false, 6f, 2f, 0.2f);
                Place(r, 0.5f, 1f, 0f, -96f - i * 92f, 524f, 74f);
                Place(Txt("K", r.transform, rows[i].Item1, 18f, ColInkSec, TextAlignmentOptions.Left, FontStyles.Bold), 0f, 0.5f, 24f, 0f, 260f, 28f);
                Place(Txt("V", r.transform, rows[i].Item2, 20f, ColInkDark, TextAlignmentOptions.Right, FontStyles.Bold), 1f, 0.5f, -24f, 0f, 220f, 28f);
            }
            return page.gameObject;
        }

        static GameObject BuildPearlSkillsPage(Transform parent)
        {
            var page = Stretch(Rect("Page_Skills", parent));
            var list = new[]
            {
                ("Corte Duplo [1]", "crossed_swords", "Golpe duplo veloz sem custo de energia."),
                ("Cálice da Égide [2]", "chalice", "Bênção dourada que reduz o dano recebido."),
                ("Bruma Curativa [3]", "leaf", "Restaura 35 pontos de Vida imediatamente."),
                ("Raio Astral [4]", "bolt", "Disparo luminoso de longo alcance.")
            };
            for (int i = 0; i < list.Length; i++)
            {
                var c = PearlCard("Sk_" + i, page, ColPearlTop, ColGold, false, 12f, 5f, 0.3f);
                Place(c, 0f, 1f, (i % 2) * 672f, -(i / 2) * 210f, 644f, 184f);
                var m = Place(Img("M", c.transform, spCircle, ColMedallionDark), 0f, 0.5f, 24f, 0f, 88f, 88f);
                Stretch(Img("A", m.transform, spRingThick, ColGold));
                Place(Img("I", m.transform, iconMap[list[i].Item2], ColGold), 0.5f, 0.5f, 0f, 0f, 44f, 44f);
                Place(Txt("T", c.transform, list[i].Item1, 22f, ColInkDark, TextAlignmentOptions.Left, FontStyles.Bold), 0f, 1f, 134f, -28f, 460f, 30f);
                Place(Txt("D", c.transform, list[i].Item3, 17.5f, ColInkSec, TextAlignmentOptions.TopLeft), 0f, 1f, 134f, -70f, 470f, 84f);
            }
            return page.gameObject;
        }

        static GameObject BuildPearlOptionsPage(Transform parent)
        {
            var page = Stretch(Rect("Page_Options", parent));
            var c = PearlCard("OptCard", page, ColPearlTop, ColSilverBorder, true, 16f, 6f, 0.35f);
            Place(c, 0.5f, 1f, 0f, 0f, 900f, 540f);
            var opts = new[] { ("Resolução", "1920 x 1080"), ("Tema da Interface", "Pearl-Silver & Champagne Gold (SAO)"), ("Sombras da UI", "Difusas Ativadas"), ("Qualidade URP", "Alta · Anime Daylight") };
            for (int i = 0; i < opts.Length; i++)
            {
                var r = PearlCard("O_" + i, c.transform, ColPearlCard, ColSilverBorder, false, 6f, 2f, 0.2f);
                Place(r, 0.5f, 1f, 0f, -36f - i * 112f, 820f, 86f);
                Place(Txt("K", r.transform, opts[i].Item1, 19f, ColInkDark, TextAlignmentOptions.Left, FontStyles.Bold), 0f, 0.5f, 26f, 0f, 340f, 30f);
                Place(Txt("V", r.transform, opts[i].Item2, 19f, ColTealAccent, TextAlignmentOptions.Right, FontStyles.Bold), 1f, 0.5f, -26f, 0f, 420f, 30f);
            }
            return page.gameObject;
        }

        // -------------------- TELA 4: MENU PRINCIPAL PEARL & GOLD --------------------

        static void BuildPearlMainMenuLayer(Transform parent, PrototypeShowcaseController ctrl)
        {
            var rightScrim = Img("ScrimClaro", parent, spGradH, new Color(0.08f, 0.14f, 0.20f, 0.62f));
            rightScrim.rectTransform.anchorMin = new Vector2(1f, 0f);
            rightScrim.rectTransform.anchorMax = new Vector2(1f, 1f);
            rightScrim.rectTransform.pivot = new Vector2(1f, 0.5f);
            rightScrim.rectTransform.sizeDelta = new Vector2(960f, 0f);
            rightScrim.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

            Place(Txt("Sub", parent, "✦   SWORD & SORCERY ONLINE   ✦", 16f, ColGold, TextAlignmentOptions.Right, FontStyles.Bold, true), 1f, 1f, -110f, -120f, 680f, 26f);
            var t = Place(Txt("Tit", parent, "VALE DE ELDREN", 66f, Color.white, TextAlignmentOptions.Right, FontStyles.Bold, true), 1f, 1f, -108f, -152f, 840f, 84f);
            t.characterSpacing = 6f;

            var btns = new (string lbl, string ic, bool gold)[]
            {
                ("Continuar Jornada", "crossed_swords", true),
                ("Novo Personagem", "person", false),
                ("Configurações", "gear", false)
            };
            for (int i = 0; i < btns.Length; i++)
            {
                var b = PearlButton("MBtn_" + i, parent, btns[i].lbl, btns[i].gold, 21f, btns[i].ic);
                Place(b, 1f, 0.5f, -110f, 60f - i * 88f, 440f, 68f);
                if (i == 0) ctrl.mainMenuContinueButton = b;
                else if (i == 1) ctrl.mainMenuNewGameButton = b;
                else ctrl.mainMenuOptionsButton = b;
            }
        }

        static void BuildPearlToastBanner(Transform parent, PrototypeShowcaseController ctrl)
        {
            var banner = PearlCard("ToastPearl", parent, Alpha(ColPearlTop, 0.96f), ColGold, true, 20f, 8f, 0.48f);
            Place(banner, 0.5f, 1f, 0f, -74f, 520f, 76f);
            Place(Img("E1", banner.transform, spStar4, ColBronzeTitle), 0f, 0.5f, 20f, 0f, 18f, 18f);
            Place(Img("E2", banner.transform, spStar4, ColBronzeTitle), 1f, 0.5f, -20f, 0f, 18f, 18f);
            ctrl.toastTitleText = Place(Txt("T1", banner.transform, "Valebruma - Segura", 22f, ColInkDark, TextAlignmentOptions.Center, FontStyles.Bold), 0.5f, 1f, 0f, -11f, 430f, 28f);
            ctrl.toastSubText = Place(Txt("T2", banner.transform, "Visual Pearl-Silver & Gold Ativo", 15f, ColTealAccent, TextAlignmentOptions.Center, FontStyles.Bold), 0.5f, 0f, 0f, 11f, 430f, 22f);
        }

        static void BuildTopPrototypeDemoBar(Transform canvasTransform, PrototypeShowcaseController ctrl)
        {
            var bar = PearlCard("BarraDemoTopo", canvasTransform, Alpha(ColPearlTop, 0.95f), ColGold, false, 14f, 5f, 0.38f);
            Place(bar, 0.5f, 1f, 0f, -10f, 796f, 40f);
            ctrl.demoBarRoot = bar.gameObject;

            string[] labels = { "[F1] HUD", "[F2] Diálogo", "[F3] Missões", "[F4] Bolsa", "[F5] Herói", "[F6] Título" };
            ctrl.demoModeButtons = new Button[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                var b = PearlButton("M_" + i, bar.transform, labels[i], i == 0, 13.5f);
                Place(b, 0f, 0.5f, 10f + i * 130f, 0f, 122f, 28f);
                ctrl.demoModeButtons[i] = b;
            }
        }

        static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
        static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
