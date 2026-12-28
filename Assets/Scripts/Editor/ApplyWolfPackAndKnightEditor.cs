using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Eldren.Editor
{
    public static class ApplyWolfPackAndKnightEditor
    {
        private const string WolvesFbxPath = "Assets/_Game/Models/Wolves/tripo_pbr_model_b13a4eed-95ae-4874-ac24-e7389a145cb6.fbx";
        private const string WolvesTexPath = "Assets/_Game/Models/Wolves/three-stylized-wolves-3d-model-swcycqbddtd_Material_01_BaseColor.png";
        private const string KnightFbxPath = "Assets/_Game/Models/PlayerKnight/tripo_pbr_model_f1377ab4-9f80-46a3-9e04-cb66a1c354d9.fbx";
        private const string KnightTexPath = "Assets/_Game/Models/PlayerKnight/anime-knight-warrior-3d-model-vsnprhfwifb_Material_01_BaseColor.png";

        private const string WolvesMatPath = "Assets/_Game/Materials/Mat_Wolves_Toon.mat";
        private const string KnightMatPath = "Assets/_Game/Materials/Mat_PlayerKnight_Toon.mat";
        private const string WolfAnimCtrlPath = "Assets/_Game/Models/Wolves/WolfEmptyController.controller";

        [MenuItem("Tools/MMORPG/Aplicar Lobo Lider + Matilha e Personagem")]
        public static void ApplyAll()
        {
            // 1. Garantir importação legível dos FBXs e textura dos lobos
            EnsureModelReadable(WolvesFbxPath);
            EnsureModelReadable(KnightFbxPath);
            EnsureTextureSettings(WolvesTexPath, readable: true);
            EnsureTextureSettings(KnightTexPath, readable: false);

            Texture2D wolvesTex = AssetDatabase.LoadAssetAtPath<Texture2D>(WolvesTexPath);
            Texture2D knightTex = AssetDatabase.LoadAssetAtPath<Texture2D>(KnightTexPath);

            // 2. Criar materiais ToonStylized
            Material wolvesMat = CreateToonMaterial(WolvesMatPath, wolvesTex);
            Material knightMat = CreateToonMaterial(KnightMatPath, knightTex);

            // 3. Separar os 3 lobos e identificar o Lobo Branco pelo brilho médio na textura
            var wolfMeshes = SplitAndNormalizeWolves(wolvesTex);
            if (wolfMeshes == null || wolfMeshes.Length < 3)
            {
                Debug.LogError("[ApplyWolfPackAndKnight] Não foi possível separar os 3 lobos do FBX.");
                return;
            }

            // 4. Normalizar o cavaleiro (pivô na base, altura 1.85m)
            Mesh knightMesh = NormalizeSingleMesh(
                KnightFbxPath,
                "Assets/_Game/Models/PlayerKnight/Knight_Normalized.asset",
                targetHeight: 1.85f);

            if (knightMesh == null)
            {
                Debug.LogError("[ApplyWolfPackAndKnight] Não foi possível normalizar a malha do cavaleiro.");
                return;
            }

            // 5. Controller vazio para evitar NullReferenceException em Enemy.Play()
            AnimatorController wolfAnimCtrl = EnsureEmptyAnimatorController(WolfAnimCtrlPath);

            // 6. Aplicar na cena aberta (Eldren_Overworld)
            ApplyKnightToPlayer(knightMesh, knightMat);
            var oldPack = GameObject.Find("Matilha do Lobo Branco");
            if (oldPack) UnityEngine.Object.DestroyImmediate(oldPack);
            ApplyWolfPackToScene(wolfMeshes, wolvesMat, wolfAnimCtrl);
            RigCreatures.RigWolves(); // as malhas aplicadas acima são estátuas

            var activeScene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ApplyWolfPackAndKnight] Personagem atualizado e Matilha de Lobos (Lobo Branco Líder + 2 subordinados em hierarquia) aplicada com sucesso!");
        }

        private static void EnsureModelReadable(string fbxPath)
        {
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer != null && !importer.isReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
        }

        private static void EnsureTextureSettings(string texPath, bool readable)
        {
            var importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (importer != null && (importer.isReadable != readable || !importer.sRGBTexture))
            {
                importer.isReadable = readable;
                importer.sRGBTexture = true;
                importer.SaveAndReimport();
            }
        }

        private static Material CreateToonMaterial(string path, Texture2D baseTex)
        {
            Shader shader = Shader.Find("Eldren/Toon/ToonStylized");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Lit");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetTexture("_BaseMap", baseTex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_EnvironmentMode", 0f);
            mat.SetFloat("_ShadowThreshold", 0.08f);
            mat.SetFloat("_ShadowSmoothness", 0.04f);
            mat.SetFloat("_UseGlobalShadowTint", 1f);
            mat.SetFloat("_EnableSpecular", 1f);
            mat.SetFloat("_SpecularSize", 0.85f);
            mat.SetFloat("_SpecularIntensity", 0.45f);
            mat.SetFloat("_RimIntensity", 0.55f);
            mat.SetFloat("_EnableOutline", 1f);
            mat.SetColor("_OutlineColor", new Color(0.165f, 0.129f, 0.110f, 1f));
            mat.SetFloat("_OutlineWidth", 0.006f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Mesh[] SplitAndNormalizeWolves(Texture2D wolvesTex)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(WolvesFbxPath);
            if (fbx == null) return null;

            MeshFilter mf = fbx.GetComponentInChildren<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return null;

            Mesh src = mf.sharedMesh;
            Matrix4x4 bakeMatrix = mf.transform.localToWorldMatrix;

            int vCount = src.vertexCount;
            Vector3[] verts = src.vertices;
            Vector3[] norms = src.normals;
            Vector2[] uvs = src.uv;
            int[] tris = src.triangles;

            // Os 3 lobos no FBX estão alinhados ao longo do eixo Z em World Space com lacunas vazias entre eles.
            float minZ = float.MaxValue, maxZ = float.MinValue;
            float[] worldZ = new float[vCount];
            for (int i = 0; i < vCount; i++)
            {
                float z = bakeMatrix.MultiplyPoint3x4(verts[i]).z;
                worldZ[i] = z;
                if (z < minZ) minZ = z;
                if (z > maxZ) maxZ = z;
            }

            float spanZ = Mathf.Max(0.0001f, maxZ - minZ);
            const int binCount = 36;
            int[] zBins = new int[binCount];
            for (int i = 0; i < vCount; i++)
            {
                int b = Mathf.Clamp((int)((worldZ[i] - minZ) / spanZ * (binCount - 0.001f)), 0, binCount - 1);
                zBins[b]++;
            }

            // Encontra os 2 vales vazios (ou mínimos) que separam os 3 lobos em Z
            var emptyBins = new List<int>();
            for (int b = 2; b < binCount - 2; b++)
            {
                if (zBins[b] == 0)
                    emptyBins.Add(b);
            }

            float split1 = minZ + spanZ * 0.333f;
            float split2 = minZ + spanZ * 0.666f;

            if (emptyBins.Count >= 2)
            {
                // Agrupa bins vazios contíguos e pega os centros dos 2 gaps
                var gaps = new List<float>();
                int start = emptyBins[0];
                int prev = emptyBins[0];
                for (int i = 1; i < emptyBins.Count; i++)
                {
                    if (emptyBins[i] == prev + 1)
                    {
                        prev = emptyBins[i];
                    }
                    else
                    {
                        gaps.Add(minZ + ((start + prev + 1) * 0.5f / binCount) * spanZ);
                        start = prev = emptyBins[i];
                    }
                }
                gaps.Add(minZ + ((start + prev + 1) * 0.5f / binCount) * spanZ);

                if (gaps.Count >= 2)
                {
                    split1 = gaps[0];
                    split2 = gaps[gaps.Count - 1];
                }
            }

            int[] vertexCluster = new int[vCount];
            for (int i = 0; i < vCount; i++)
            {
                float z = worldZ[i];
                vertexCluster[i] = z < split1 ? 0 : (z < split2 ? 1 : 2);
            }

            return BuildAndSaveThreeWolfMeshes(verts, norms, uvs, tris, vertexCluster, bakeMatrix, wolvesTex);
        }

        private static Mesh[] BuildAndSaveThreeWolfMeshes(
            Vector3[] verts,
            Vector3[] norms,
            Vector2[] uvs,
            int[] tris,
            int[] vertexCluster,
            Matrix4x4 bakeMatrix,
            Texture2D wolvesTex)
        {
            var clusterTris = new List<int>[3] { new List<int>(), new List<int>(), new List<int>() };
            for (int i = 0; i < tris.Length; i += 3)
            {
                int c = vertexCluster[tris[i]];
                clusterTris[c].Add(tris[i]);
                clusterTris[c].Add(tris[i + 1]);
                clusterTris[c].Add(tris[i + 2]);
            }

            float[] brightness = new float[3];
            Mesh[] rawMeshes = new Mesh[3];

            for (int k = 0; k < 3; k++)
            {
                var cTris = clusterTris[k];
                var remap = new Dictionary<int, int>();
                var newVerts = new List<Vector3>();
                var newNorms = new List<Vector3>();
                var newUvs = new List<Vector2>();
                var newTris = new List<int>(cTris.Count);

                float lumSum = 0f;
                int lumCount = 0;

                for (int i = 0; i < cTris.Count; i++)
                {
                    int oldIdx = cTris[i];
                    if (!remap.TryGetValue(oldIdx, out int newIdx))
                    {
                        newIdx = newVerts.Count;
                        remap[oldIdx] = newIdx;

                        Vector3 v = bakeMatrix.MultiplyPoint3x4(verts[oldIdx]);
                        Vector3 n = norms != null && norms.Length > oldIdx
                            ? bakeMatrix.MultiplyVector(norms[oldIdx]).normalized
                            : Vector3.up;
                        Vector2 uv = uvs != null && uvs.Length > oldIdx ? uvs[oldIdx] : Vector2.zero;

                        newVerts.Add(v);
                        newNorms.Add(n);
                        newUvs.Add(uv);

                        if (wolvesTex != null && (newIdx % 8 == 0))
                        {
                            Color col = wolvesTex.GetPixelBilinear(uv.x, uv.y);
                            lumSum += col.r * 0.299f + col.g * 0.587f + col.b * 0.114f;
                            lumCount++;
                        }
                    }
                    newTris.Add(newIdx);
                }

                brightness[k] = lumCount > 0 ? lumSum / lumCount : 0f;
                rawMeshes[k] = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                rawMeshes[k].SetVertices(newVerts);
                rawMeshes[k].SetNormals(newNorms);
                rawMeshes[k].SetUVs(0, newUvs);
                rawMeshes[k].SetTriangles(newTris, 0);
            }

            // O lobo com maior brilho médio na textura BaseColor é o Lobo Branco (Líder)
            int whiteIdx = 0;
            if (brightness[1] > brightness[whiteIdx]) whiteIdx = 1;
            if (brightness[2] > brightness[whiteIdx]) whiteIdx = 2;

            var orderedIndices = new List<int> { whiteIdx };
            for (int k = 0; k < 3; k++)
                if (k != whiteIdx) orderedIndices.Add(k);

            string[] assetPaths =
            {
                "Assets/_Game/Models/Wolves/Wolf_WhiteLeader.asset",
                "Assets/_Game/Models/Wolves/Wolf_PackMember_1.asset",
                "Assets/_Game/Models/Wolves/Wolf_PackMember_2.asset"
            };
            float[] targetHeights = { 1.35f, 1.05f, 1.05f };

            Mesh[] finalMeshes = new Mesh[3];
            for (int i = 0; i < 3; i++)
            {
                Mesh m = rawMeshes[orderedIndices[i]];
                CenterAndScaleMesh(m, targetHeights[i]);
                SaveMeshAsset(m, assetPaths[i]);
                finalMeshes[i] = AssetDatabase.LoadAssetAtPath<Mesh>(assetPaths[i]);
            }

            Debug.Log($"[ApplyWolfPackAndKnight] Lobos separados! Brilhos: [{brightness[0]:F3}, {brightness[1]:F3}, {brightness[2]:F3}] -> Líder Branco: índice {whiteIdx}.");
            return finalMeshes;
        }

        private static Mesh NormalizeSingleMesh(string fbxPath, string outAssetPath, float targetHeight)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null) return null;

            MeshFilter mf = fbx.GetComponentInChildren<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return null;

            Mesh src = mf.sharedMesh;
            Matrix4x4 bakeMatrix = mf.transform.localToWorldMatrix;

            Vector3[] verts = src.vertices;
            Vector3[] norms = src.normals;
            Vector3[] bakedVerts = new Vector3[verts.Length];
            Vector3[] bakedNorms = new Vector3[norms.Length];

            for (int i = 0; i < verts.Length; i++)
            {
                bakedVerts[i] = bakeMatrix.MultiplyPoint3x4(verts[i]);
                if (i < norms.Length)
                    bakedNorms[i] = bakeMatrix.MultiplyVector(norms[i]).normalized;
            }

            Mesh m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(bakedVerts);
            m.SetNormals(bakedNorms);
            m.SetUVs(0, src.uv);
            m.SetTriangles(src.triangles, 0);

            CenterAndScaleMesh(m, targetHeight);
            SaveMeshAsset(m, outAssetPath);
            return AssetDatabase.LoadAssetAtPath<Mesh>(outAssetPath);
        }

        private static void CenterAndScaleMesh(Mesh mesh, float targetHeight)
        {
            mesh.RecalculateBounds();
            Bounds b = mesh.bounds;
            float height = Mathf.Max(0.0001f, b.size.y);
            float scale = targetHeight / height;

            Vector3 pivot = new Vector3(b.center.x, b.min.y, b.center.z);
            Vector3[] verts = mesh.vertices;
            for (int i = 0; i < verts.Length; i++)
            {
                verts[i] = (verts[i] - pivot) * scale;
            }
            mesh.SetVertices(verts);
            mesh.RecalculateBounds();
        }

        private static void SaveMeshAsset(Mesh mesh, string path)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                EditorUtility.SetDirty(existing);
            }
            else
            {
                AssetDatabase.CreateAsset(mesh, path);
            }
        }

        private static AnimatorController EnsureEmptyAnimatorController(string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null) return existing;

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            var sm = ctrl.layers[0].stateMachine;
            sm.AddState("Idle");
            sm.AddState("Walk");
            sm.AddState("Run");
            sm.AddState("Attack");
            sm.AddState("Dead");
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static void ApplyKnightToPlayer(Mesh knightMesh, Material knightMat)
        {
            PlayerController pc = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            if (pc == null)
            {
                Debug.LogWarning("[ApplyWolfPackAndKnight] PlayerController não encontrado na cena.");
                return;
            }

            // Desativa o modelo manequim anterior sem apagar (backup seguro)
            Transform oldModel = pc.transform.Find("Modelo");
            if (oldModel != null && oldModel.gameObject.activeSelf)
            {
                Undo.RecordObject(oldModel.gameObject, "Disable Old Player Model");
                oldModel.gameObject.SetActive(false);
            }

            Transform knightTr = pc.transform.Find("KnightModelo");
            GameObject knightGo;
            if (knightTr == null)
            {
                knightGo = new GameObject("KnightModelo");
                Undo.RegisterCreatedObjectUndo(knightGo, "Create KnightModelo");
                knightGo.transform.SetParent(pc.transform, false);
            }
            else
            {
                knightGo = knightTr.gameObject;
            }

            knightGo.transform.localPosition = Vector3.zero;
            knightGo.transform.localRotation = Quaternion.identity;
            knightGo.transform.localScale = Vector3.one;

            var mf = knightGo.GetComponent<MeshFilter>();
            if (mf == null) mf = Undo.AddComponent<MeshFilter>(knightGo);
            var mr = knightGo.GetComponent<MeshRenderer>();
            if (mr == null) mr = Undo.AddComponent<MeshRenderer>(knightGo);
            mf.sharedMesh = knightMesh;
            mr.sharedMaterial = knightMat;
            EditorUtility.SetDirty(pc.gameObject);
        }

        private static void ApplyWolfPackToScene(Mesh[] wolfMeshes, Material wolvesMat, AnimatorController wolfAnimCtrl)
        {
            // Posiciona próximo à Floresta dos Sussurros (ou centro do mapa se não houver)
            Vector3 targetPos = new Vector3(88f, 25f, 162f);
            GameObject forestAnchor = GameObject.Find("/Eldren/Anchors/Anchor forest");
            if (forestAnchor != null)
                targetPos = forestAnchor.transform.position + new Vector3(-12f, 0f, -12f);

            if (NavMesh.SamplePosition(targetPos, out NavMeshHit navHit, 25f, NavMesh.AllAreas))
                targetPos = navHit.position;
            else if (Physics.Raycast(targetPos + Vector3.up * 80f, Vector3.down, out RaycastHit hit, 200f))
                targetPos = hit.point;

            GameObject existingLeader = GameObject.Find("Lobo_Branco_Lider");
            if (existingLeader != null)
                Undo.DestroyObjectImmediate(existingLeader);

            // Pai da hierarquia = Lobo Branco (Líder da Matilha)
            GameObject leader = new GameObject("Lobo_Branco_Lider");
            Undo.RegisterCreatedObjectUndo(leader, "Create Lobo Branco Lider");

            Transform enemiesParent = GameObject.Find("/Eldren/Etapa C/Inimigos")?.transform;
            if (enemiesParent != null)
                leader.transform.SetParent(enemiesParent, false);

            leader.transform.position = targetPos;
            leader.transform.rotation = Quaternion.Euler(0f, 150f, 0f);

            var leaderMf = leader.AddComponent<MeshFilter>();
            leaderMf.sharedMesh = wolfMeshes[0];
            var leaderMr = leader.AddComponent<MeshRenderer>();
            leaderMr.sharedMaterial = wolvesMat;

            var leaderCol = leader.AddComponent<CapsuleCollider>();
            leaderCol.center = new Vector3(0f, 0.7f, 0f);
            leaderCol.radius = 0.65f;
            leaderCol.height = 1.6f;

            var leaderAgent = leader.AddComponent<NavMeshAgent>();
            leaderAgent.radius = 0.6f;
            leaderAgent.height = 1.4f;
            leaderAgent.speed = 4.6f;

            var leaderHealth = leader.AddComponent<Health>();
            leaderHealth.max = 180f;

            var leaderAnim = leader.AddComponent<Animator>();
            leaderAnim.runtimeAnimatorController = wolfAnimCtrl;

            var leaderEnemy = leader.AddComponent<Enemy>();
            leaderEnemy.sight = 16f;
            leaderEnemy.leash = 32f;
            leaderEnemy.damage = 18f;
            leaderEnemy.chaseSpeed = 4.8f;

            // Demais lobos como filhos diretos do Lobo Branco Líder na hierarquia
            Vector3[] offsets =
            {
                new Vector3(-2.1f, 0f, -1.9f),
                new Vector3(2.1f, 0f, -1.9f)
            };

            for (int i = 0; i < 2; i++)
            {
                GameObject sub = new GameObject($"Lobo_Matilha_{i + 1}");
                Undo.RegisterCreatedObjectUndo(sub, "Create Lobo Matilha");
                sub.transform.SetParent(leader.transform, false);
                sub.transform.localPosition = offsets[i];
                sub.transform.localRotation = Quaternion.identity;

                var subMf = sub.AddComponent<MeshFilter>();
                subMf.sharedMesh = wolfMeshes[i + 1];
                var subMr = sub.AddComponent<MeshRenderer>();
                subMr.sharedMaterial = wolvesMat;

                var subCol = sub.AddComponent<CapsuleCollider>();
                subCol.center = new Vector3(0f, 0.55f, 0f);
                subCol.radius = 0.5f;
                subCol.height = 1.3f;

                var subHealth = sub.AddComponent<Health>();
                subHealth.max = 95f;
            }
        }
    }
}
