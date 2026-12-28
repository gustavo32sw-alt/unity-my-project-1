using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Eldren.Combat;

namespace Eldren.Editor
{
    /// <summary>
    /// Gera texturas base 512x512, malhas procedurais, materiais URP e os 4 prefabs de VFX
    /// do Cajado do Arcanista, além do prefab pronto do Cajado com CastPoint configurado.
    /// </summary>
    public static class SetupMageStaffVFX
    {
        private const string TexFolder = "Assets/Textures/VFX";
        private const string MeshFolder = "Assets/Models/VFX";
        private const string MatFolder = "Assets/Materials/VFX";
        private const string PrefabFolder = "Assets/Prefabs/VFX";

        private const string StaffFbxPath = "Assets/_Game/Models/MageStaff/tripo_pbr_model_85afb464-d2e9-4328-9d85-5a96a7bcb629.fbx";
        private const string StaffTexPath = "Assets/_Game/Models/MageStaff/fantasy-crystal-ornate-staff-3d-model-eztkbctrjum_Material_01_BaseColor.png";

        [MenuItem("Tools/MMORPG/Setup VFX Cajado Mago")]
        public static void RunSetup()
        {
            Shader animeShader = Shader.Find("Eldren/VFX/VFX_AnimeStylized");
            Shader shieldShader = Shader.Find("Eldren/VFX/VFX_HexShield");
            if (animeShader == null || shieldShader == null)
            {
                Debug.LogError("[SetupMageStaffVFX] Shaders VFX_AnimeStylized ou VFX_HexShield não encontrados.");
                return;
            }

            EnsureFolder(TexFolder);
            EnsureFolder(MeshFolder);
            EnsureFolder(MatFolder);
            EnsureFolder(PrefabFolder);

            // 1. Texturas 512x512 (Bilinear)
            Texture2D texCircle = CreateMagicCircleTexture();
            Texture2D texRibbon = CreateEnergyRibbonTexture();
            Texture2D texStar = CreateStarFlare4Texture();
            Texture2D texHex = CreateHexGridTexture();
            Texture2D texNoise = CreateNoiseTexture();

            // 2. Malhas procedurais simples
            Mesh meshRing = CreateFlatRingMesh(0.74f, 1.0f, 48);
            Mesh meshHelix = CreateHelixRibbonMesh(2.4f, 0.36f, 0.14f, 1.5f, 44);
            Mesh meshDome = CreateHemisphereMesh(1.35f, 24, 14);
            var packCrystal = PackCrystals ? PackCrystals.GetComponentInChildren<MeshFilter>() : null;
            if (!packCrystal)
            {
                Debug.LogError("[SetupMageStaffVFX] Importe o pacote Translucent Crystals (SineVFX) e o patch URP dele.");
                return;
            }
            Mesh meshCrystal = packCrystal.sharedMesh; // 1,95 de altura, em pé no eixo Y

            // 3. Materiais HDR
            Color cyanHdr = new Color(0.22f, 0.74f, 0.97f, 1f) * 2.2f;   // #38BDF8 HDR
            Color whiteHdr = new Color(0.97f, 0.98f, 0.99f, 1f) * 2.6f;  // #F8FAFC HDR
            Color goldHdr = new Color(0.92f, 0.82f, 0.55f, 1f) * 2.0f;   // #EBD28C HDR
            Color iceHdr = new Color(0.49f, 0.83f, 0.99f, 1f) * 1.9f;    // #7DD3FC HDR

            Material matCircleCyan = CreateAnimeVFXMat("Mat_VFX_CircleCyan", animeShader, texCircle, texNoise, cyanHdr, Vector2.zero, true);
            Material matCircleGold = CreateAnimeVFXMat("Mat_VFX_CircleGold", animeShader, texCircle, texNoise, goldHdr, Vector2.zero, true);
            Material matRibbonCyan = CreateAnimeVFXMat("Mat_VFX_RibbonCyan", animeShader, texRibbon, texNoise, cyanHdr, new Vector2(-1.8f, 0f), true);
            Material matRibbonWhite = CreateAnimeVFXMat("Mat_VFX_RibbonWhite", animeShader, texRibbon, texNoise, whiteHdr, new Vector2(-2.4f, 0f), true);
            Material matRibbonGold = CreateAnimeVFXMat("Mat_VFX_RibbonGold", animeShader, texRibbon, texNoise, goldHdr, new Vector2(-1.2f, 0f), true);
            Material matStarSpark = CreateAnimeVFXMat("Mat_VFX_StarSpark", animeShader, texStar, texNoise, whiteHdr, Vector2.zero, true);
            Material matCrystalShard = packCrystal.GetComponent<Renderer>().sharedMaterial;
            Material matHexShield = CreateHexShieldMat("Mat_VFX_HexShield", shieldShader, texHex, iceHdr, cyanHdr);

            // 4. Os 4 prefabs de VFX
            GameObject pCastCircle = BuildCastCirclePrefab(meshRing, matCircleCyan, matCircleGold, matRibbonCyan, matStarSpark);
            GameObject pCrystalBolt = BuildCrystalBoltPrefab(meshCrystal, meshHelix, matCrystalShard, matRibbonCyan, matRibbonWhite, matStarSpark);
            GameObject pManaShield = BuildManaShieldPrefab(meshDome, meshRing, matHexShield, matRibbonGold, matStarSpark, meshCrystal, matCrystalShard);
            GameObject pBurstImpact = BuildBurstImpactPrefab(meshRing, meshCrystal, matStarSpark, matCircleCyan, matCircleGold, matCrystalShard);

            GameObject pEruption = BuildEruptionPrefab(matStarSpark);

            // 5. Prefab do Cajado do Arcanista pronto com CastPoint e MageStaffVFXController
            BuildStaffPrefab(pCastCircle, pCrystalBolt, pManaShield, pBurstImpact, pEruption, meshRing, matRibbonCyan, matStarSpark);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SetupMageStaffVFX] 5 texturas, 3 malhas, 5 prefabs de VFX e PF_CajadoArcanista gerados com sucesso!");
        }

        // ---------------- 1. TEXTURAS 512x512 ----------------

        private static Texture2D CreateMagicCircleTexture()
        {
            const int S = 512;
            var px = new Color32[S * S];
            float half = S * 0.5f;

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);

                    float v = 0f;
                    // Anéis concêntricos nítidos
                    v = Mathf.Max(v, RingMask(r, 0.92f, 0.014f));
                    v = Mathf.Max(v, RingMask(r, 0.84f, 0.008f));
                    v = Mathf.Max(v, RingMask(r, 0.62f, 0.012f));
                    v = Mathf.Max(v, RingMask(r, 0.36f, 0.009f));

                    // Estrela octogonal inscrita (2 quadrados rotacionados a 45 graus)
                    float sq1 = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                    float rx = (dx - dy) * 0.7071f;
                    float ry = (dx + dy) * 0.7071f;
                    float sq2 = Mathf.Max(Mathf.Abs(rx), Mathf.Abs(ry));
                    v = Mathf.Max(v, RingMask(sq1, 0.58f, 0.009f));
                    v = Mathf.Max(v, RingMask(sq2, 0.58f, 0.009f));

                    // Marcações rúnicas entre os anéis externos (16 segmentos)
                    if (r > 0.85f && r < 0.91f)
                    {
                        float tick = Mathf.Abs(Mathf.Sin(ang * 8f));
                        if (tick > 0.92f) v = Mathf.Max(v, 0.95f);
                    }

                    // 4 pontos cardeais com losangos
                    for (int k = 0; k < 4; k++)
                    {
                        float ca = k * Mathf.PI * 0.5f;
                        float cx = Mathf.Cos(ca) * 0.73f;
                        float cy = Mathf.Sin(ca) * 0.73f;
                        float d = Mathf.Abs(dx - cx) + Mathf.Abs(dy - cy);
                        v = Mathf.Max(v, 1f - Edge(0.035f, 0.055f, d));
                    }

                    byte b = (byte)(Mathf.Clamp01(v) * 255);
                    px[y * S + x] = new Color32(b, b, b, b);
                }
            }
            return SaveTexture("VFX_MagicCircle.png", S, px, false);
        }

        private static Texture2D CreateEnergyRibbonTexture()
        {
            const int S = 512;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
            {
                float v = (y + 0.5f) / S;
                float cross = Mathf.Exp(-Mathf.Pow((v - 0.5f) * 4.2f, 2f));
                float core = Mathf.Exp(-Mathf.Pow((v - 0.5f) * 11f, 2f));
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S;
                    float along = Mathf.Sin(u * Mathf.PI);
                    float wave = 0.75f + 0.25f * Mathf.Sin(u * Mathf.PI * 6f);
                    float val = Mathf.Clamp01((cross * 0.65f + core * 0.65f) * along * wave);
                    byte b = (byte)(val * 255);
                    px[y * S + x] = new Color32(b, b, b, b);
                }
            }
            return SaveTexture("VFX_EnergyRibbon.png", S, px, true);
        }

        private static Texture2D CreateStarFlare4Texture()
        {
            const int S = 512;
            var px = new Color32[S * S];
            float half = S * 0.5f;
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half) / half;
                    float dy = Mathf.Abs(y + 0.5f - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float core = Mathf.Exp(-r * 6.5f);
                    float spikeH = Mathf.Exp(-dy * 26f) * Mathf.Clamp01(1f - dx);
                    float spikeV = Mathf.Exp(-dx * 26f) * Mathf.Clamp01(1f - dy);
                    float val = Mathf.Clamp01(core + spikeH + spikeV);
                    byte b = (byte)(val * 255);
                    px[y * S + x] = new Color32(b, b, b, b);
                }
            }
            return SaveTexture("VFX_StarFlare4.png", S, px, false);
        }

        private static Texture2D CreateHexGridTexture()
        {
            const int S = 512;
            var px = new Color32[S * S];
            Vector2 r = new Vector2(1f, 1.7320508f);
            Vector2 h = r * 0.5f;
            Vector2 rn = r.normalized;

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    Vector2 uv = new Vector2((x + 0.5f) / S * 4f, (y + 0.5f) / S * 4f * 1.7320508f);
                    Vector2 a = new Vector2(Mathf.Repeat(uv.x, r.x), Mathf.Repeat(uv.y, r.y)) - h;
                    Vector2 b = new Vector2(Mathf.Repeat(uv.x - h.x, r.x), Mathf.Repeat(uv.y - h.y, r.y)) - h;
                    Vector2 gv = a.sqrMagnitude < b.sqrMagnitude ? a : b;
                    float distToEdge = 0.5f - Mathf.Max(Mathf.Abs(gv.x), Mathf.Abs(gv.x) * rn.x + Mathf.Abs(gv.y) * rn.y);
                    float line = 1f - Edge(0.02f, 0.055f, distToEdge);
                    byte val = (byte)(Mathf.Clamp01(line) * 255);
                    px[y * S + x] = new Color32(val, val, val, 255);
                }
            }
            return SaveTexture("VFX_HexGrid.png", S, px, true);
        }

        private static Texture2D CreateNoiseTexture()
        {
            const int S = 512;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float u = (float)x / S;
                    float v = (float)y / S;
                    float n = Mathf.PerlinNoise(u * 5f + 1.3f, v * 5f + 2.7f) * 0.6f
                            + Mathf.PerlinNoise(u * 11f + 4.1f, v * 11f + 8.9f) * 0.3f
                            + Mathf.PerlinNoise(u * 23f + 9.2f, v * 23f + 3.4f) * 0.1f;
                    byte b = (byte)(Mathf.Clamp01(n) * 255);
                    px[y * S + x] = new Color32(b, b, b, 255);
                }
            }
            return SaveTexture("VFX_DissolveNoise.png", S, px, true);
        }

        /// O smoothstep dos shaders: 0 antes de a, 1 depois de b. Mathf.SmoothStep faz outra conta e deixava as texturas brancas.
        private static float Edge(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        private static float RingMask(float dist, float radius, float thickness)
        {
            float d = Mathf.Abs(dist - radius);
            return 1f - Edge(thickness * 0.4f, thickness, d);
        }

        private static Texture2D SaveTexture(string fileName, int size, Color32[] pixels, bool repeat)
        {
            string path = $"{TexFolder}/{fileName}";
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), path), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.filterMode = FilterMode.Bilinear;
                imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                imp.mipmapEnabled = true;
                imp.sRGBTexture = false;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---------------- 2. MALHAS PROCEDURAIS ----------------

        private static Mesh CreateFlatRingMesh(float innerR, float outerR, int segments)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float ang = t * Mathf.PI * 2f;
                float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
                verts.Add(new Vector3(c * innerR, 0f, s * innerR));
                verts.Add(new Vector3(c * outerR, 0f, s * outerR));
                uvs.Add(new Vector2(t * 2f, 0f));
                uvs.Add(new Vector2(t * 2f, 1f));

                if (i < segments)
                {
                    int idx = i * 2;
                    tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
                    tris.Add(idx + 1); tris.Add(idx + 3); tris.Add(idx + 2);
                }
            }

            var m = new Mesh { name = "Mesh_FlatRing" };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return SaveMeshAsset(m, $"{MeshFolder}/Mesh_FlatRing.asset");
        }

        private static Mesh CreateHelixRibbonMesh(float length, float radius, float width, float turns, int steps)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float z = (t - 0.5f) * length;
                float ang = t * turns * Mathf.PI * 2f;
                float taper = Mathf.Sin(t * Mathf.PI);
                Vector3 center = new Vector3(Mathf.Cos(ang) * radius * taper, Mathf.Sin(ang) * radius * taper, z);
                Vector3 radial = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * (width * 0.5f);

                verts.Add(center - radial);
                verts.Add(center + radial);
                uvs.Add(new Vector2(t, 0f));
                uvs.Add(new Vector2(t, 1f));

                if (i < steps)
                {
                    int idx = i * 2;
                    tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 1);
                    tris.Add(idx + 1); tris.Add(idx + 2); tris.Add(idx + 3);
                }
            }

            var m = new Mesh { name = "Mesh_HelixRibbon" };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return SaveMeshAsset(m, $"{MeshFolder}/Mesh_HelixRibbon.asset");
        }

        private static Mesh CreateHemisphereMesh(float radius, int lonSegs, int latSegs)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int lat = 0; lat <= latSegs; lat++)
            {
                float v = (float)lat / latSegs;
                float phi = v * Mathf.PI * 0.5f;
                float y = Mathf.Sin(phi);
                float r = Mathf.Cos(phi);

                for (int lon = 0; lon <= lonSegs; lon++)
                {
                    float u = (float)lon / lonSegs;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 n = new Vector3(r * Mathf.Cos(theta), y, r * Mathf.Sin(theta));
                    verts.Add(n * radius);
                    norms.Add(n);
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = lonSegs + 1;
            for (int lat = 0; lat < latSegs; lat++)
            {
                for (int lon = 0; lon < lonSegs; lon++)
                {
                    int a = lat * stride + lon;
                    int b = a + stride;
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
                }
            }

            var m = new Mesh { name = "Mesh_Hemisphere" };
            m.SetVertices(verts); m.SetNormals(norms); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return SaveMeshAsset(m, $"{MeshFolder}/Mesh_Hemisphere.asset");
        }

        private static GameObject PackCrystals => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SineVFX/TranslucentCrystals/Prefabs/Crystalsv01.prefab");

        private static Mesh SaveMeshAsset(Mesh mesh, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // ---------------- 3. MATERIAIS ----------------

        private static Material CreateAnimeVFXMat(string name, Shader shader, Texture2D mainTex, Texture2D noiseTex, Color hdrTint, Vector2 scroll, bool additive)
        {
            string path = $"{MatFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = shader;

            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            mat.SetTexture("_MainTex", mainTex);
            mat.SetTexture("_NoiseTex", noiseTex);
            mat.SetVector("_ScrollSpeed", new Vector4(scroll.x, scroll.y, 0f, 0f));
            mat.SetColor("_HDRTint", hdrTint);
            mat.SetFloat("_Dissolve", 0f);
            mat.SetFloat("_UseVertexAlphaAsDissolve", 1f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateHexShieldMat(string name, Shader shader, Texture2D hexTex, Color shieldCol, Color rimCol)
        {
            string path = $"{MatFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = shader;

            mat.SetTexture("_HexTex", hexTex);
            mat.SetFloat("_UseHexTexture", 1f);
            mat.SetColor("_ShieldColor", shieldCol);
            mat.SetColor("_RimColor", rimCol);
            mat.SetFloat("_FresnelPower", 2.5f);
            mat.SetFloat("_HexScale", 2.5f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------------- 4. OS 4 PREFABS DE VFX ----------------

        private static GameObject BuildCastCirclePrefab(Mesh ringMesh, Material matCyan, Material matGold, Material matRibbon, Material matSpark)
        {
            var root = new GameObject("VFX_Mage_CastCircle");
            var pop = root.AddComponent<SimpleVFXScalePop>();
            pop.popDuration = 0.15f;

            // 2 quads concêntricos (cianos/dourados) girando em sentidos opostos
            var q1 = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q1.GetComponent<Collider>());
            q1.name = "Mandala_Externa";
            q1.transform.SetParent(root.transform, false);
            q1.transform.localScale = Vector3.one * 2.1f;
            q1.GetComponent<Renderer>().sharedMaterial = matCyan;
            q1.AddComponent<SimpleVFXSpinner>().angularVelocity = new Vector3(0f, 0f, 45f);

            var q2 = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q2.GetComponent<Collider>());
            q2.name = "Mandala_Interna";
            q2.transform.SetParent(root.transform, false);
            q2.transform.localPosition = new Vector3(0f, 0f, 0.03f);
            q2.transform.localScale = Vector3.one * 1.35f;
            q2.GetComponent<Renderer>().sharedMaterial = matGold;
            q2.AddComponent<SimpleVFXSpinner>().angularVelocity = new Vector3(0f, 0f, -75f);

            // Anel orbital inclinado
            var ringGo = new GameObject("Anel_Orbital");
            ringGo.transform.SetParent(root.transform, false);
            ringGo.transform.localRotation = Quaternion.Euler(65f, 20f, 0f);
            ringGo.transform.localScale = Vector3.one * 1.15f;
            ringGo.AddComponent<MeshFilter>().sharedMesh = ringMesh;
            ringGo.AddComponent<MeshRenderer>().sharedMaterial = matRibbon;
            ringGo.AddComponent<SimpleVFXSpinner>().angularVelocity = new Vector3(0f, 140f, 0f);

            // Partículas de estrelas 4 pontas (~14 faíscas)
            var ps = CreateParticleChild("Estrelas_Faiscas", root.transform, matSpark, 14, 0.9f, 0.16f, 0.45f, true);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.95f;

            return SavePrefab(root, $"{PrefabFolder}/VFX_Mage_CastCircle.prefab");
        }

        private static GameObject BuildCrystalBoltPrefab(Mesh crystalMesh, Mesh helixMesh, Material matCrystal, Material matRibbonCyan, Material matRibbonWhite, Material matSpark)
        {
            var root = new GameObject("VFX_Mage_CrystalBolt");

            // Núcleo de cristal low-poly na ponta
            var core = new GameObject("Nucleo_Cristal");
            core.transform.SetParent(root.transform, false);
            core.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // deitado, ponta para a frente
            core.transform.localScale = new Vector3(0.3f, 0.34f, 0.3f);
            core.AddComponent<MeshFilter>().sharedMesh = crystalMesh;
            core.AddComponent<MeshRenderer>().sharedMaterial = matCrystal;
            core.AddComponent<SimpleVFXSpinner>().angularVelocity = new Vector3(0f, 260f, 0f);

            // 2 fitas helicoidais girando no eixo Z com Scroll UV rápido
            var h1 = new GameObject("Helice_Ciano");
            h1.transform.SetParent(root.transform, false);
            h1.AddComponent<MeshFilter>().sharedMesh = helixMesh;
            h1.AddComponent<MeshRenderer>().sharedMaterial = matRibbonCyan;
            h1.AddComponent<SimpleVFXSpinner>().angularVelocity = new Vector3(0f, 0f, 380f);

            var h2 = new GameObject("Helice_Branca");
            h2.transform.SetParent(root.transform, false);
            h2.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            h2.transform.localScale = Vector3.one * 0.78f;
            h2.AddComponent<MeshFilter>().sharedMesh = helixMesh;
            h2.AddComponent<MeshRenderer>().sharedMaterial = matRibbonWhite;
            h2.AddComponent<SimpleVFXSpinner>().angularVelocity = new Vector3(0f, 0f, -420f);

            // Trail Renderer liso que afina na ponta
            var trail = root.AddComponent<TrailRenderer>();
            trail.sharedMaterial = matRibbonCyan;
            trail.time = 0.28f;
            trail.startWidth = 0.34f;
            trail.endWidth = 0.02f;
            trail.minVertexDistance = 0.08f;

            // Estilhaços de cristal ao redor (~14 partículas)
            var ps = CreateParticleChild("Estilhacos", root.transform, matCrystal, 14, 0.45f, 0.07f, 0.9f, true);
            var psr = ps.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Mesh;
            psr.mesh = crystalMesh;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.15f;

            return SavePrefab(root, $"{PrefabFolder}/VFX_Mage_CrystalBolt.prefab");
        }

        private static GameObject BuildManaShieldPrefab(Mesh domeMesh, Mesh ringMesh, Material matShield, Material matGold, Material matSpark, Mesh crystalMesh, Material matCrystal)
        {
            var root = new GameObject("VFX_Mage_ManaShield");
            root.AddComponent<SimpleVFXScalePop>().popDuration = 0.18f;

            // Semiesfera hexagonal translúcida com Fresnel
            var dome = new GameObject("Domo_Hexagonal");
            dome.transform.SetParent(root.transform, false);
            dome.transform.localPosition = new Vector3(0f, -0.45f, 0f);
            dome.AddComponent<MeshFilter>().sharedMesh = domeMesh;
            dome.AddComponent<MeshRenderer>().sharedMaterial = matShield;

            // 2 anéis rúnicos dourados girando em eixos opostos
            var r1 = new GameObject("Anel_Dourado_1");
            r1.transform.SetParent(root.transform, false);
            r1.transform.localRotation = Quaternion.Euler(24f, 0f, 18f);
            r1.transform.localScale = Vector3.one * 1.48f;
            r1.AddComponent<MeshFilter>().sharedMesh = ringMesh;
            r1.AddComponent<MeshRenderer>().sharedMaterial = matGold;
            r1.AddComponent<SimpleVFXSpinner>().angularVelocity = new Vector3(0f, 55f, 0f);

            var r2 = new GameObject("Anel_Dourado_2");
            r2.transform.SetParent(root.transform, false);
            r2.transform.localRotation = Quaternion.Euler(-28f, 0f, -22f);
            r2.transform.localScale = Vector3.one * 1.32f;
            r2.AddComponent<MeshFilter>().sharedMesh = ringMesh;
            r2.AddComponent<MeshRenderer>().sharedMaterial = matGold;
            r2.AddComponent<SimpleVFXSpinner>().angularVelocity = new Vector3(0f, -72f, 0f);

            // 5 cristais em pé que orbitam o mago
            var orbit = new GameObject("Orbita_Cristais");
            orbit.transform.SetParent(root.transform, false);
            orbit.AddComponent<SimpleVFXSpinner>().angularVelocity = new Vector3(0f, 95f, 0f);
            for (int i = 0; i < 5; i++)
            {
                var c = new GameObject("Cristal_" + i);
                c.transform.SetParent(orbit.transform, false);
                c.transform.localPosition = Quaternion.Euler(0f, i * 72f, 0f) * new Vector3(0f, -0.25f, 1.6f);
                c.transform.localScale = new Vector3(0.17f, 0.2f, 0.17f);
                c.AddComponent<MeshFilter>().sharedMesh = crystalMesh;
                c.AddComponent<MeshRenderer>().sharedMaterial = matCrystal;
            }

            // Partículas sutis de estrelas ao redor (~16)
            var ps = CreateParticleChild("Particulas_Aura", root.transform, matSpark, 16, 1.2f, 0.14f, 0.25f, true);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 1.45f;

            return SavePrefab(root, $"{PrefabFolder}/VFX_Mage_ManaShield.prefab");
        }

        private static GameObject BuildBurstImpactPrefab(Mesh ringMesh, Mesh crystalMesh, Material matSpark, Material matCyan, Material matGold, Material matCrystal)
        {
            var root = new GameObject("VFX_Mage_BurstImpact");

            // Clarão central branco-ciano (Star Flare)
            var psFlash = CreateParticleChild("Clarao_Central", root.transform, matSpark, 1, 0.22f, 2.2f, 0f, false);
            var mainFlash = psFlash.main;
            mainFlash.loop = false;
            var emFlash = psFlash.emission;
            emFlash.rateOverTime = 0f;
            emFlash.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

            // Anéis expansivos (2 anéis que crescem rápido e somem por dissolve)
            var psRings = CreateParticleChild("Aneis_Expansivos", root.transform, matCyan, 2, 0.42f, 2.4f, 0f, false);
            var mainRings = psRings.main;
            mainRings.loop = false;
            var emRings = psRings.emission;
            emRings.rateOverTime = 0f;
            emRings.SetBursts(new[] { new ParticleSystem.Burst(0f, 2) });
            var solRings = psRings.sizeOverLifetime;
            solRings.enabled = true;
            solRings.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.25f, 1f, 1.35f));
            var rRings = psRings.GetComponent<ParticleSystemRenderer>();
            rRings.renderMode = ParticleSystemRenderMode.Mesh;
            rRings.mesh = ringMesh;

            // Explosão radial de 8 cristais low-poly com gravidade leve
            var psCrystals = CreateParticleChild("Cristais_Impacto", root.transform, matCrystal, 8, 0.55f, 0.2f, 5.5f, false);
            var mainC = psCrystals.main;
            mainC.loop = false;
            mainC.gravityModifier = 0.7f;
            var emC = psCrystals.emission;
            emC.rateOverTime = 0f;
            emC.SetBursts(new[] { new ParticleSystem.Burst(0f, 8) });
            var solC = psCrystals.sizeOverLifetime;
            solC.enabled = true;
            solC.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var shC = psCrystals.shape;
            shC.shapeType = ParticleSystemShapeType.Sphere;
            shC.radius = 0.2f;
            var rC = psCrystals.GetComponent<ParticleSystemRenderer>();
            rC.renderMode = ParticleSystemRenderMode.Mesh;
            rC.mesh = crystalMesh;

            // Poeira dourada (~16 partículas)
            var psGold = CreateParticleChild("Poeira_Dourada", root.transform, matGold, 16, 0.58f, 0.16f, 3.8f, false);
            var mainG = psGold.main;
            mainG.loop = false;
            var emG = psGold.emission;
            emG.rateOverTime = 0f;
            emG.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });
            var shG = psGold.shape;
            shG.shapeType = ParticleSystemShapeType.Sphere;
            shG.radius = 0.35f;

            return SavePrefab(root, $"{PrefabFolder}/VFX_Mage_BurstImpact.prefab");
        }

        /// Cacho do Translucent Crystals que brota do chão sob o alvo do Raio de Cristal.
        private static GameObject BuildEruptionPrefab(Material matSpark)
        {
            var root = new GameObject("VFX_Mage_CrystalEruption");
            var pop = root.AddComponent<SimpleVFXScalePop>();
            pop.popDuration = 0.22f;
            pop.vanishAt = 1.3f; // recolhe antes de sumir, aos 1,6 s
            var cluster = (GameObject)PrefabUtility.InstantiatePrefab(PackCrystals, root.transform);
            cluster.transform.localPosition = Vector3.zero;
            cluster.transform.localScale = Vector3.one * 0.36f; // na altura de um lobo: aparece sem tapar o alvo
            foreach (var c in cluster.GetComponentsInChildren<Collider>()) c.enabled = false;
            CreateParticleChild("Faiscas", root.transform, matSpark, 14, 0.8f, 0.16f, 1.4f, true);
            return SavePrefab(root, $"{PrefabFolder}/VFX_Mage_CrystalEruption.prefab");
        }

        private static ParticleSystem CreateParticleChild(string name, Transform parent, Material mat, int maxParticles, float lifetime, float size, float speed, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = Mathf.Max(0.5f, lifetime);
            main.loop = loop;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = size;
            main.maxParticles = maxParticles;

            var em = ps.emission;
            em.rateOverTime = loop ? maxParticles / Mathf.Max(0.2f, lifetime) : 0f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.45f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = grad;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            return ps;
        }

        // ---------------- 5. PREFAB DO CAJADO COM CASTPOINT ----------------

        /// Deixa o cajado com 1,75 m, a haste na vertical e a ponta de baixo na origem.
        /// Medidas deste FBX: o comprimento da malha é o eixo Z (0,0102 unidade) e a haste nasce inclinada.
        public static void FitModel(Transform model)
        {
            const float scale = 1.75f / 0.0102f;
            Vector3 bottom = new Vector3(0f, -0.0050f, 0.001506f); // centro da ponta, com a malha já em pé
            Quaternion straighten = Quaternion.FromToRotation(new Vector3(0f, 1f, -0.205f), Vector3.up);
            model.localScale = Vector3.one * scale;
            model.localRotation = straighten * Quaternion.Euler(-90f, 0f, 0f);
            model.localPosition = -(straighten * bottom * scale);
        }

        private static void BuildStaffPrefab(GameObject pCastCircle, GameObject pCrystalBolt, GameObject pManaShield, GameObject pBurstImpact, GameObject pEruption, Mesh ringMesh, Material matRibbon, Material matSpark)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(StaffFbxPath);
            if (fbx == null)
            {
                Debug.LogWarning("[SetupMageStaffVFX] FBX do cajado não encontrado em " + StaffFbxPath);
                return;
            }

            Texture2D staffTex = AssetDatabase.LoadAssetAtPath<Texture2D>(StaffTexPath);
            Shader toonShader = Shader.Find("Eldren/Toon/ToonStylized") ?? Shader.Find("Universal Render Pipeline/Lit");
            string staffMatPath = $"{MatFolder}/Mat_CajadoArcanista_Toon.mat";
            Material staffMat = AssetDatabase.LoadAssetAtPath<Material>(staffMatPath);
            if (staffMat == null)
            {
                staffMat = new Material(toonShader);
                AssetDatabase.CreateAsset(staffMat, staffMatPath);
            }
            staffMat.SetTexture("_BaseMap", staffTex);
            staffMat.SetColor("_BaseColor", Color.white);
            staffMat.SetFloat("_EnableOutline", 1f);
            staffMat.SetFloat("_OutlineWidth", 0.005f);
            staffMat.enableInstancing = true;
            EditorUtility.SetDirty(staffMat);

            var root = new GameObject("PF_CajadoArcanista");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
            model.name = "Modelo_Cajado";

            var mr = model.GetComponentInChildren<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = staffMat;

            FitModel(model.transform);

            var castPoint = new GameObject("CastPoint");
            castPoint.transform.SetParent(root.transform, false);
            castPoint.transform.localPosition = new Vector3(0f, 1.48f, 0f); // cristal azul, ~85% da altura

            AddCrystalGlow(castPoint.transform, ringMesh, matRibbon, matSpark);

            var ctrl = root.AddComponent<MageStaffVFXController>();
            ctrl.castPoint = castPoint.transform;
            ctrl.castCirclePrefab = pCastCircle;
            ctrl.crystalBoltPrefab = pCrystalBolt;
            ctrl.manaShieldPrefab = pManaShield;
            ctrl.burstImpactPrefab = pBurstImpact;
            ctrl.eruptionPrefab = pEruption;

            SavePrefab(root, $"{PrefabFolder}/PF_CajadoArcanista.prefab");
        }

        /// Magia em repouso: dois anéis de energia cruzados, faíscas que sobem e luz azul no cristal.
        private static void AddCrystalGlow(Transform crystal, Mesh ringMesh, Material matRibbon, Material matSpark)
        {
            for (int i = 0; i < 2; i++)
            {
                var axis = new GameObject("Orbita" + i).transform;
                axis.SetParent(crystal, false);
                axis.localRotation = Quaternion.Euler(i == 0 ? 24f : -32f, i * 70f, 0f);
                var ring = new GameObject("Anel");
                ring.transform.SetParent(axis, false);
                ring.transform.localScale = Vector3.one * (i == 0 ? 0.24f : 0.19f);
                ring.AddComponent<MeshFilter>().sharedMesh = ringMesh;
                var mr = ring.AddComponent<MeshRenderer>();
                mr.sharedMaterial = matRibbon;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ring.AddComponent<SimpleVFXSpinner>().angularVelocity = new Vector3(0f, i == 0 ? 110f : -150f, 0f);
            }

            var sparks = CreateParticleChild("Faiscas", crystal, matSpark, 14, 1.1f, 0.09f, 0.12f, true);
            var main = sparks.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World; // ficam para trás quando o mago corre
            main.gravityModifier = -0.03f;
            var shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;

            var light = new GameObject("Luz").AddComponent<Light>();
            light.transform.SetParent(crystal, false);
            light.type = LightType.Point;
            light.color = new Color(0.35f, 0.8f, 1f);
            light.range = 3f;
            light.intensity = 1.6f;
        }

        private static GameObject SavePrefab(GameObject go, string path)
        {
            var saved = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return saved;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
