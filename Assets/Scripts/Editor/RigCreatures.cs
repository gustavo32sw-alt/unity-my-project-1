using System.Collections.Generic;
using System.Linq;
using Eldren.Quests;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Bone = AutoSkin.Bone;
using Mesh = UnityEngine.Mesh;

/// Esqueleto e animações dos lobos e do Tharok: as malhas do Tripo são estátuas.
/// Os ossos não têm rotação própria, então um conjunto de animações serve aos três lobos.
public static class RigCreatures
{
    const string Wolves = "Assets/_Game/Models/Wolves/", Boss = "Assets/_Game/Art/Guardian/";
    const string Child = "Animado", Root = "Corpo";
    const float Rate = 30, Tall = 7; // quadros por segundo; altura do Tharok em metros

    static Vector3 V(float x, float y, float z) => new(x, y, z);

    // ---------- lobos ----------

    /// Alturas e profundidades (y, z) medidas em cada malha, já centrada, na altura do jogo e com o tronco alinhado a +Z.
    class Wolf
    {
        public string name, file;
        public float height, yaw, shift, health, damage;
        public Vector2[] spine, tail, front, hind; // spine: quadril, lombo, peito, pescoço, cabeça, focinho
        public bool raisedPaw;
    }

    static readonly Wolf[] Pack =
    {
        new() { name = "Lobo_Branco_Lider", file = "lobo_lider", height = 1.36f, yaw = 15.4f, shift = .008f, health = 180, damage = 18,
            spine = new Vector2[] { new(.72f, -.28f), new(.72f, -.05f), new(.74f, .18f), new(.86f, .44f), new(1.04f, .57f), new(1.0f, .80f) },
            tail = new Vector2[] { new(.80f, -.42f), new(.60f, -.57f), new(.42f, -.70f), new(.24f, -.86f) },
            front = new Vector2[] { new(.66f, .42f), new(.44f, .35f), new(.18f, .42f), new(.03f, .56f) },
            hind = new Vector2[] { new(.66f, -.27f), new(.43f, -.21f), new(.25f, -.36f), new(.10f, -.33f), new(.03f, -.22f) } },
        new() { name = "Lobo_Matilha_1", file = "lobo_marrom", height = 1.06f, yaw = 11.3f, shift = .022f, health = 95, damage = 10, raisedPaw = true,
            spine = new Vector2[] { new(.68f, -.25f), new(.68f, -.02f), new(.70f, .2f), new(.76f, .48f), new(.80f, .64f), new(.70f, .86f) },
            tail = new Vector2[] { new(.74f, -.38f), new(.57f, -.55f), new(.42f, -.72f), new(.28f, -.90f) },
            front = new Vector2[] { new(.62f, .42f), new(.42f, .35f), new(.19f, .44f), new(.03f, .58f) },
            hind = new Vector2[] { new(.60f, -.23f), new(.42f, -.18f), new(.25f, -.32f), new(.10f, -.28f), new(.03f, -.17f) } },
        new() { name = "Lobo_Matilha_2", file = "lobo_cinza", height = 1.06f, yaw = 4.7f, shift = .023f, health = 95, damage = 10,
            spine = new Vector2[] { new(.60f, -.23f), new(.60f, 0), new(.62f, .17f), new(.74f, .40f), new(.86f, .51f), new(.76f, .70f) },
            tail = new Vector2[] { new(.66f, -.32f), new(.50f, -.46f), new(.35f, -.58f), new(.22f, -.74f) },
            front = new Vector2[] { new(.54f, .32f), new(.36f, .28f), new(.17f, .35f), new(.03f, .46f) },
            hind = new Vector2[] { new(.54f, -.22f), new(.36f, -.17f), new(.22f, -.30f), new(.10f, -.27f), new(.03f, -.17f) } },
    };

    static Bone[] WolfBones(Wolf w)
    {
        var b = new List<Bone>();
        int Add(string name, int parent, Vector2 a, Vector2 z, float xa, float xz, float radius, float cap = 9)
        { b.Add(new Bone(name, parent, V(xa, a.x, a.y), V(xz, z.x, z.y), radius, cap)); return b.Count - 1; }
        int hips = Add("Quadril", -1, w.spine[0], w.spine[1], 0, 0, .09f);
        int loin = Add("Lombo", hips, w.spine[1], w.spine[2], 0, 0, .10f);
        int chest = Add("Peito", loin, w.spine[2], w.spine[3], 0, 0, .10f);
        int neck = Add("Pescoco", chest, w.spine[3], w.spine[4], 0, 0, .07f);
        Add("Cabeca", neck, w.spine[4], w.spine[5], 0, -.05f, .06f);
        int tail = hips;
        for (int i = 0; i < 3; i++) tail = Add("Rabo" + (i + 1), tail, w.tail[i], w.tail[i + 1], 0, 0, .03f);
        foreach (var (side, s) in new[] { ("E", -1f), ("D", 1f) })
        {
            float[] fx = { .12f, .13f, .13f, .15f }, hx = { .13f, .15f, .17f, .20f, .23f };
            int leg = chest;
            for (int i = 0; i < 3; i++) leg = Add("Frente" + side + (i + 1), leg, w.front[i], w.front[i + 1], s * fx[i], s * fx[i + 1], .03f, i == 0 ? .16f : 9);
            leg = hips;
            for (int i = 0; i < 4; i++) leg = Add("Tras" + side + (i + 1), leg, w.hind[i], w.hind[i + 1], s * hx[i], s * hx[i + 1], .03f, i == 0 ? .2f : 9);
        }
        if (w.raisedPaw) // malha esculpida com a pata direita no ar: prende como está, Straighten() põe no chão
        {
            Vector3[] up = { V(.13f, .62f, .42f), V(.13f, .40f, .43f), V(.12f, .25f, .56f), V(.13f, .05f, .54f) };
            for (int i = 0; i < 3; i++) { var leg = b.Find(x => x.name == "FrenteD" + (i + 1)); leg.at = up[i]; leg.tip = up[i + 1]; }
        }
        return b.ToArray();
    }

    [MenuItem("Tools/MMORPG/Criaturas/1. Esqueleto e animações dos lobos")]
    public static void RigWolves()
    {
        var enemies = GameObject.Find("Eldren/Etapa C/Inimigos");
        var all = enemies ? enemies.GetComponentsInChildren<Transform>(true) : null;
        var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:Material Mat_Wolves").FirstOrDefault() ?? ""));
        var leader = all?.FirstOrDefault(t => t.name == Pack[0].name);
        if (!leader) { Debug.LogError("[RigCreatures] Abra a cena Eldren_Overworld com a matilha aplicada."); return; }
        var drawn = leader.GetComponentInChildren<Renderer>(true);
        if (drawn) mat = drawn.sharedMaterial;
        if (!mat) { Debug.LogError("[RigCreatures] Material dos lobos não encontrado."); return; }

        // um agente de navegação dentro do outro briga pela posição: a matilha vira um grupo de três lobos
        var group = enemies.transform.Find("Matilha do Lobo Branco");
        if (!group)
        {
            group = new GameObject("Matilha do Lobo Branco").transform;
            group.SetParent(enemies.transform, false);
        }

        RuntimeAnimatorController ctl = null;
        foreach (var w in Pack)
        {
            var go = all.First(t => t.name == w.name).gameObject;
            go.transform.SetParent(group, true);
            var bones = WolfBones(w);
            var mesh = WolfMesh(w, ref bones);
            foreach (var c in new Component[] { go.GetComponent<MeshRenderer>(), go.GetComponent<MeshFilter>(), go.GetComponent<Animator>() }) if (c) Object.DestroyImmediate(c);
            var body = Body(go.transform, bones, out var t);
            Skin(body, "Malha", AutoSkin.Save(mesh, $"{Wolves}{w.name}_Skinned.asset"), t, mat, w.height * 1.6f);
            ctl ??= WolfClips(body, bones, t);
            body.gameObject.AddComponent<Animator>().runtimeAnimatorController = ctl;

            var col = go.GetComponent<CapsuleCollider>();
            col.direction = 2; // deitada, ao longo do corpo
            col.radius = w.height * .3f;
            col.height = w.height * 1.2f;
            col.center = V(0, w.height * .42f, w.height * .1f);
            var agent = Need<NavMeshAgent>(go);
            agent.baseOffset = 0; // estava em 1,35: o líder andava no ar
            agent.radius = .5f;
            agent.height = w.height;
            agent.angularSpeed = 360;
            agent.acceleration = 14;
            agent.stoppingDistance = 1.3f;
            agent.enabled = false; // Enemy.Start liga, depois que o NavMesh é carregado
            Need<Health>(go).max = w.health;
            Need<EnemyTag>(go).displayName = w.name == Pack[0].name ? "Lobo Branco" : "Lobo da Matilha";
            var ai = Need<Enemy>(go);
            ai.damage = w.damage;
            ai.sight = 16;
            ai.leash = 32;
            ai.chaseSpeed = 4.8f;
            Drop(go.transform);
        }
        Leader(group);
        Finish("lobos", enemies);
    }

    /// O líder é maior e espera os dois menores caírem.
    public static void Leader(Transform group)
    {
        var wolves = group.GetComponentsInChildren<Enemy>(true);
        var leader = wolves.First(e => e.name == Pack[0].name);
        leader.transform.localScale = Vector3.one * 1.25f;
        leader.attackRange = 2.4f;
        var agent = leader.GetComponent<NavMeshAgent>();
        agent.stoppingDistance = 1.9f; // o corpo maior entrava no jogador e o empurrava
        EditorUtility.SetDirty(agent);
        leader.sight = 22;
        leader.after = wolves.Where(e => e != leader).ToArray();
        EditorUtility.SetDirty(leader);
        EditorUtility.SetDirty(leader.transform);
    }

    static Mesh WolfMesh(Wolf w, ref Bone[] bones)
    {
        var (raw, rawNormals, uv, tris) = AutoSkin.Read(Wolves + w.file + ".bytes");
        // o arquivo olha para -X; o jogo anda para +Z
        var p = System.Array.ConvertAll(raw, v => V(v.z, v.y, -v.x));
        var box = GeometryUtility.CalculateBounds(p, Matrix4x4.identity);
        var turn = Quaternion.Euler(0, -w.yaw, 0);
        float scale = w.height / box.size.y;
        var origin = V(box.center.x, box.min.y, box.center.z);
        p = System.Array.ConvertAll(p, v => turn * ((v - origin) * scale - V(w.shift, 0, 0)));
        var n = System.Array.ConvertAll(rawNormals, v => turn * V(v.z, v.y, -v.x));
        var weights = AutoSkin.Weights(p, tris, bones, .012f, LeftLeg, RightLeg);
        if (w.raisedPaw) Straighten(p, n, weights, bones);
        return Build(w.name, p, n, uv, tris, weights, bones);
    }

    // índices de WolfBones: 8..14 pernas esquerdas, 15..21 direitas; uma nunca puxa a outra
    static bool LeftLeg(int b) => b is > 8 and < 11 or > 11 and < 15;
    static bool RightLeg(int b) => b is > 15 and < 18 or > 18 and < 22;

    /// Põe a perna direita da frente na direção da esquerda e assa o resultado na malha.
    static void Straighten(Vector3[] p, Vector3[] n, BoneWeight[] weights, Bone[] bones)
    {
        var root = new GameObject("tmp").transform;
        var t = AutoSkin.Skeleton(root, bones);
        int right = System.Array.FindIndex(bones, b => b.name == "FrenteD1"), left = System.Array.FindIndex(bones, b => b.name == "FrenteE1");
        for (int i = 0; i < 3; i++)
        {
            var goal = bones[left + i].tip - bones[left + i].at;
            goal.x = -goal.x;
            t[right + i].rotation = Quaternion.FromToRotation(bones[right + i].tip - bones[right + i].at, goal);
        }
        var m = t.Select((x, i) => x.localToWorldMatrix * Matrix4x4.Translate(-bones[i].at)).ToArray();
        for (int i = 0; i < p.Length; i++)
        {
            var w = weights[i];
            Vector3 Mix(System.Func<Matrix4x4, Vector3> f) => f(m[w.boneIndex0]) * w.weight0 + f(m[w.boneIndex1]) * w.weight1 + f(m[w.boneIndex2]) * w.weight2 + f(m[w.boneIndex3]) * w.weight3;
            Vector3 from = p[i], normal = n[i];
            p[i] = Mix(x => x.MultiplyPoint3x4(from));
            n[i] = Mix(x => x.MultiplyVector(normal)).normalized;
        }
        for (int i = right; i < right + 3; i++)
        {
            bones[i].tip = t[i].position + t[i].rotation * (bones[i].tip - bones[i].at);
            bones[i].at = t[i].position;
        }
        Object.DestroyImmediate(root.gameObject);
    }

    static RuntimeAnimatorController WolfClips(Transform body, Bone[] bones, Transform[] t)
    {
        string[] feet = { "FrenteE3", "FrenteD3", "TrasE4", "TrasD4" };

        // passo: apoio (pata vai para trás) e balanço (dobra e volta para a frente); -X leva a perna à frente
        void Leg(Pose p, string leg, float phase, float duty, float reach, float lift)
        {
            bool front = leg[0] == 'F';
            float u = Mathf.Repeat(phase, 1), k = Mathf.Clamp01((u - duty) / (1 - duty));
            float swing = u < duty ? Mathf.Lerp(-reach, reach, u / duty) : Mathf.SmoothStep(reach, -reach, k), up = u < duty ? 0 : Mathf.Sin(k * Mathf.PI) * lift;
            if (front) { p.R(leg + 1, swing + up * .2f); p.R(leg + 2, -up); p.R(leg + 3, up * 1.3f); }
            else { p.R(leg + 1, swing - up * .4f); p.R(leg + 2, up); p.R(leg + 3, -up * .8f); p.R(leg + 4, up * .5f); }
        }
        void Tail(Pose p, float lift, float sway, float phase)
        { for (int i = 1; i <= 3; i++) p.R("Rabo" + i, i == 1 ? lift : lift * .2f, Mathf.Sin((phase - i * .13f) * Mathf.PI * 2) * sway); }

        return Controller(Wolves + "Lobo.controller",
            ("Idle", Clip(body, bones, t, feet, 4, true, (s, p) =>
            {
                float breath = Mathf.Sin(s / 2 * Mathf.PI * 2), slow = Mathf.Sin(s / 4 * Mathf.PI * 2);
                p.R("Peito", breath * .9f);
                p.R("Pescoco", breath * 1.5f + Mathf.Max(0, slow) * 5, slow * 9);
                p.R("Cabeca", -Mathf.Max(0, slow) * 4, slow * 13, slow * 3);
                Tail(p, 3, 7, s / 2);
            })),
            ("Walk", Clip(body, bones, t, feet, .8f, true, (s, p) =>
            {
                float u = s / .8f, a = Mathf.PI * 2;
                Leg(p, "TrasE", u, .62f, 22, 34); Leg(p, "FrenteE", u + .75f, .62f, 22, 38);
                Leg(p, "TrasD", u + .5f, .62f, 22, 34); Leg(p, "FrenteD", u + .25f, .62f, 22, 38);
                p.R("Quadril", 0, 0, Mathf.Sin(u * a) * 2);
                p.R("Lombo", 0, Mathf.Sin(u * a) * 4);
                p.R("Peito", 0, -Mathf.Sin(u * a) * 4);
                p.R("Pescoco", 6 + Mathf.Sin(u * a * 2) * 3);
                p.R("Cabeca", -4 - Mathf.Sin(u * a * 2) * 2);
                Tail(p, 6, 8, u);
            })),
            ("Run", Clip(body, bones, t, feet, .46f, true, (s, p) =>
            {
                float u = s / .46f, a = Mathf.PI * 2, wave = Mathf.Sin(u * a);
                Leg(p, "TrasE", u, .42f, 40, 48); Leg(p, "TrasD", u + .1f, .42f, 40, 48);
                Leg(p, "FrenteE", u + .5f, .42f, 40, 60); Leg(p, "FrenteD", u + .62f, .42f, 40, 60);
                p.R("Quadril", wave * 7);
                p.R("Lombo", -wave * 9);
                p.R("Peito", -wave * 6);
                p.R("Pescoco", 16 + wave * 7);
                p.R("Cabeca", -12);
                p.lift = .06f + Mathf.Cos(u * a * 2) * .04f;
                Tail(p, 34, 4, u);
            })),
            // o golpe acerta em Enemy.windup = 0,7 s
            ("Attack", Clip(body, bones, t, feet, 1.3f, false, (s, p) =>
            {
                float crouch = K(s, (0, 0), (.4f, 1), (.55f, .4f), (.7f, 0), (1.3f, 0)), leap = K(s, (.4f, 0), (.68f, 1), (.85f, .8f), (1.25f, 0)), bite = K(s, (.55f, 0), (.68f, 1), (.78f, 0));
                p.move = V(0, 0, -.14f * crouch + .5f * leap);
                p.lift = .22f * K(s, (.42f, 0), (.6f, 1), (.78f, 0));
                p.R("Quadril", crouch * 5 - leap * 12);
                p.R("Lombo", leap * 6);
                p.R("Peito", crouch * 6 + leap * 4);
                p.R("Pescoco", crouch * 24 + leap * 14);
                p.R("Cabeca", -crouch * 22 - leap * 22 + bite * 34, 0, bite * 16);
                foreach (var side in new[] { "E", "D" })
                {
                    p.R("Frente" + side + 1, crouch * 24 - leap * 42); p.R("Frente" + side + 2, -crouch * 40 - leap * 8); p.R("Frente" + side + 3, crouch * 18 + leap * 20);
                    p.R("Tras" + side + 1, -crouch * 26 + leap * 40); p.R("Tras" + side + 2, crouch * 42 - leap * 14); p.R("Tras" + side + 3, -crouch * 30 + leap * 14); p.R("Tras" + side + 4, crouch * 14);
                }
                Tail(p, 10 + leap * 30, 3, s);
            })),
            ("Dead", Clip(body, bones, t, null, 1.1f, false, (s, p) =>
            {
                float buckle = K(s, (0, 0), (.3f, 1), (.7f, 0)), fall = K(s, (.15f, 0), (.7f, 1), (.82f, .95f), (.95f, 1));
                p.move = V(.55f * fall, .16f * fall - .1f * buckle, 0);
                p.turn = V(0, 0, 86 * fall);
                p.R("Pescoco", 14 * buckle + 6 * fall, 0, 10 * fall);
                p.R("Cabeca", 0, 0, 8 * fall);
                foreach (var (side, k) in new[] { ("E", 1f), ("D", .6f) })
                {
                    p.R("Frente" + side + 1, 14 * buckle - 14 * fall * k); p.R("Frente" + side + 2, -36 * buckle - 22 * fall * k); p.R("Frente" + side + 3, 34 * fall);
                    p.R("Tras" + side + 1, -16 * buckle - 6 * fall * k); p.R("Tras" + side + 2, 34 * buckle + 20 * fall * k); p.R("Tras" + side + 3, -20 * fall);
                }
                Tail(p, -8 * fall, 0, 0);
            })));
    }

    // ---------- Tharok ----------

    static Bone[] BossBones()
    {
        var b = new List<Bone>();
        int Add(string name, int parent, Vector3 at, Vector3 tip, float radius, float cap = 9)
        { b.Add(new Bone(name, parent, at * Tall, tip * Tall, radius * Tall, cap * Tall)); return b.Count - 1; }
        int hips = Add("Quadril", -1, V(0, .42f, 0), V(0, .49f, 0), .06f);
        int belly = Add("Barriga", hips, V(0, .52f, .01f), V(0, .59f, .01f), .06f);
        int chest = Add("Peito", belly, V(0, .62f, .01f), V(0, .73f, .0f), .09f);
        Add("Cabeca", chest, V(0, .77f, .05f), V(0, .88f, .07f), .05f);
        foreach (var (side, s) in new[] { ("E", -1f), ("D", 1f) })
        {
            int arm = Add("Ombro" + side, chest, V(s * .13f, .72f, 0), V(s * .20f, .71f, 0), .05f);
            arm = Add("Braco" + side, arm, V(s * .20f, .67f, 0), V(s * .235f, .55f, 0), .035f);
            arm = Add("Antebraco" + side, arm, V(s * .24f, .54f, 0), V(s * .29f, .40f, .02f), .045f);
            Add("Mao" + side, arm, V(s * .28f, .36f, .04f), V(s * .27f, .25f, .07f), .03f);
            int leg = Add("Coxa" + side, hips, V(s * .10f, .41f, 0), V(s * .105f, .27f, 0), .04f);
            leg = Add("Canela" + side, leg, V(s * .105f, .25f, 0), V(s * .125f, .08f, 0), .04f);
            Add("Pe" + side, leg, V(s * .125f, .05f, 0), V(s * .13f, .02f, .09f), .02f);
        }
        return b.ToArray();
    }

    [MenuItem("Tools/MMORPG/Criaturas/2. Esqueleto e animações do Tharok")]
    public static void RigTharok()
    {
        var boss = GameObject.Find("Eldren/Locais (blockout)/Ruínas de Kael'Thar/Tharok");
        var group = boss ? boss.GetComponent<LODGroup>() : null;
        if (!group) { Debug.LogError("[RigCreatures] Abra a cena Eldren_Overworld com o Tharok nas ruínas."); return; }
        var mat = boss.GetComponentInChildren<Renderer>().sharedMaterial;
        for (int i = 0; i < 2; i++) { var still = boss.transform.Find("LOD" + i); if (still) Object.DestroyImmediate(still.gameObject); }

        var bones = BossBones();
        var body = Body(boss.transform, bones, out var t);
        var skins = new Renderer[2];
        for (int i = 0; i < 2; i++)
        {
            var source = AssetDatabase.LoadAllAssetsAtPath($"{Boss}TreeGuardian_LOD{i}.obj").OfType<Mesh>().First();
            using var data = MeshUtility.AcquireReadOnlyMeshData(source);
            using var p = new Unity.Collections.NativeArray<Vector3>(source.vertexCount, Unity.Collections.Allocator.Temp);
            using var n = new Unity.Collections.NativeArray<Vector3>(source.vertexCount, Unity.Collections.Allocator.Temp);
            using var uv = new Unity.Collections.NativeArray<Vector2>(source.vertexCount, Unity.Collections.Allocator.Temp);
            using var tris = new Unity.Collections.NativeArray<int>((int)source.GetIndexCount(0), Unity.Collections.Allocator.Temp);
            data[0].GetVertices(p);
            data[0].GetNormals(n);
            data[0].GetUVs(0, uv);
            data[0].GetIndices(tris, 0);
            var points = p.Select(v => v * Tall).ToArray();
            // antebraços e mãos nunca puxam o quadril nem as pernas
            var weights = AutoSkin.Weights(points, tris.ToArray(), bones, .07f, b => b is 6 or 7 or 13 or 14, b => b is <= 1 or 8 or 9 or 10 or 15 or 16 or 17);
            skins[i] = Skin(body, "LOD" + i, AutoSkin.Save(Build("Tharok_LOD" + i, points, n.ToArray(), uv.ToArray(), tris.ToArray(), weights, bones), $"{Boss}Tharok_LOD{i}_Skinned.asset"), t, mat, Tall * 1.7f);
        }
        group.SetLODs(new[] { new LOD(0.35f, new[] { skins[0] }), new LOD(0.02f, new[] { skins[1] }) });
        group.RecalculateBounds();
        body.gameObject.AddComponent<Animator>().runtimeAnimatorController = BossClips(body, bones, t);

        var old = boss.GetComponent<CapsuleCollider>();
        if (old) Object.DestroyImmediate(old);
        var col = Need<CharacterController>(boss); // anda pelas ruínas sem NavMesh, batendo nos pilares
        col.height = Tall;
        col.radius = Tall * .17f;
        col.center = Vector3.up * (Tall / 2 + col.skinWidth);
        col.stepOffset = .6f;
        Need<Health>(boss).max = 600;
        Need<EnemyTag>(boss).displayName = "Tharok, o Guardião";
        Need<TreeGuardian>(boss).slamEffect = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX/VFX_Mage_BurstImpact.prefab");
        Finish("Tharok", boss);
    }

    static RuntimeAnimatorController BossClips(Transform body, Bone[] bones, Transform[] t)
    {
        string[] feet = { "PeE", "PeD" };
        var sides = new[] { ("E", -1f), ("D", 1f) };

        AnimationClip Gait(float length, float reach, float lift, float lean) => Clip(body, bones, t, feet, length, true, (s, p) =>
        {
            float u = s / length;
            foreach (var (side, sign) in sides)
            {
                float v = Mathf.Repeat(u + (sign > 0 ? .5f : 0), 1), k = Mathf.Clamp01((v - .58f) / .42f), swing = v < .58f ? Mathf.Lerp(-reach, reach, v / .58f) : Mathf.SmoothStep(reach, -reach, k), up = v < .58f ? 0 : Mathf.Sin(k * Mathf.PI);
                p.R("Coxa" + side, swing - up * lift * .6f - lean);
                p.R("Canela" + side, up * lift + 4);
                p.R("Pe" + side, -swing * .7f - up * lift * .3f + lean - 4);
                p.R("Ombro" + side, -swing * .2f);
                p.R("Braco" + side, -swing * .9f - 6, 0, sign * 5);
                p.R("Antebraco" + side, -14 - lean);
            }
            float roll = Mathf.Sin(u * Mathf.PI * 2);
            p.R("Quadril", lean, 0, roll * 2.5f);
            p.R("Barriga", 0, roll * 4, -roll * 2);
            p.R("Peito", lean * .4f, roll * 4, -roll * 2);
            p.R("Cabeca", -lean, -roll * 7, roll * 1.5f);
        });

        return Controller(Boss + "Tharok.controller",
            ("Idle", Clip(body, bones, t, feet, 5, true, (s, p) =>
            {
                float breath = Mathf.Sin(s / 5 * Mathf.PI * 2), late = Mathf.Sin((s / 5 - .12f) * Mathf.PI * 2);
                p.R("Barriga", breath * 1.2f);
                p.R("Peito", -breath * 2.2f);
                p.R("Cabeca", 7 + late * 2.5f, Mathf.Sin(s / 5 * Mathf.PI * 2 + 1) * 4);
                foreach (var (side, sign) in sides)
                {
                    p.R("Ombro" + side, 0, 0, sign * breath * 2.5f);
                    p.R("Braco" + side, late * 1.5f, 0, sign * (2 + late * 1.5f));
                    p.R("Antebraco" + side, -6 - late * 3);
                    p.R("Mao" + side, late * 4);
                }
            })),
            ("Walk", Gait(2, 13, 26, 4)),
            ("Run", Gait(1.3f, 21, 40, 9)),
            // os punhos batem no chão em TreeGuardian.windup = 1,2 s
            ("Attack", Clip(body, bones, t, feet, 2.2f, false, (s, p) =>
            {
                float raise = K(s, (0, 0), (.75f, 1), (1, 1), (1.2f, 0)), slam = K(s, (1, 0), (1.2f, 1), (1.55f, 1), (2.2f, 0)), shake = s > 1.2f ? Mathf.Sin((s - 1.2f) * 45) * Mathf.Exp((1.2f - s) * 7) : 0;
                p.R("Quadril", -raise * 5 + slam * 20);
                p.R("Barriga", -raise * 7 + slam * 18 + shake * 2);
                p.R("Peito", -raise * 10 + slam * 18);
                p.R("Cabeca", raise * 6 - slam * 26);
                foreach (var (side, sign) in sides)
                {
                    p.R("Ombro" + side, -raise * 28 - slam * 6);
                    p.R("Braco" + side, -raise * 120 - slam * 48, 0, sign * raise * 8 - sign * slam * 10);
                    p.R("Antebraco" + side, -raise * 40 - slam * 6);
                    p.R("Mao" + side, -raise * 15);
                    p.R("Coxa" + side, raise * 5 - slam * 52, 0, sign * slam * 5);
                    p.R("Canela" + side, slam * 56);
                    p.R("Pe" + side, -slam * 24);
                }
            })),
            // cai de joelhos e dorme: a Essência se apaga, mas ele não se desfaz
            ("Dead", Clip(body, bones, t, null, 2.6f, false, (s, p) =>
            {
                float sway = K(s, (0, 0), (.45f, 1), (.9f, 0)), kneel = K(s, (.4f, 0), (1.25f, 1)), slump = K(s, (1.1f, 0), (2.1f, 1), (2.35f, .94f), (2.6f, 1));
                p.move = V(0, -1.28f * kneel, -.35f * kneel);
                p.R("Quadril", -sway * 6 + kneel * 6 + slump * 10);
                p.R("Barriga", -sway * 6 + slump * 20);
                p.R("Peito", slump * 20);
                p.R("Cabeca", -sway * 14 + slump * 26, 0, slump * 6);
                foreach (var (side, sign) in sides)
                {
                    p.R("Coxa" + side, sway * 6 - kneel * 20 - slump * 10, 0, sign * kneel * 4);
                    p.R("Canela" + side, kneel * 100);
                    p.R("Pe" + side, kneel * 30);
                    p.R("Braco" + side, sway * 12 - slump * 34, 0, sign * sway * 14);
                    p.R("Antebraco" + side, -sway * 16 - slump * 8);
                }
            })));
    }

    // ---------- comum ----------

    class Pose
    {
        public readonly Dictionary<string, Quaternion> bones = new();
        public Vector3 move, turn;
        public float lift; // altura acima do apoio
        public void R(string bone, float x, float y = 0, float z = 0) => bones[bone] = Quaternion.Euler(x, y, z);
    }

    /// Valor entre chaves (tempo, valor), com partida e chegada suaves.
    static float K(float s, params (float t, float v)[] keys)
    {
        if (s <= keys[0].t) return keys[0].v;
        for (int i = 1; i < keys.Length; i++)
            if (s < keys[i].t) return Mathf.SmoothStep(keys[i - 1].v, keys[i].v, (s - keys[i - 1].t) / (keys[i].t - keys[i - 1].t));
        return keys[^1].v;
    }

    /// Amostra a pose a 30 quadros por segundo. Com `feet`, o corpo sobe e desce para a pata mais baixa ficar sempre no chão.
    static AnimationClip Clip(Transform body, Bone[] bones, Transform[] t, string[] feet, float length, bool loop, System.Action<float, Pose> pose)
    {
        var clip = new AnimationClip { frameRate = Rate };
        var root = body.Find(Root);
        int frames = Mathf.RoundToInt(length * Rate);
        var curves = t.Prepend(root).Select(_ => Enumerable.Range(0, 4).Select(_ => new AnimationCurve()).ToArray()).ToArray();
        var move = Enumerable.Range(0, 3).Select(_ => new AnimationCurve()).ToArray();
        for (int f = 0; f <= frames; f++)
        {
            float s = f * length / frames;
            var p = new Pose();
            pose(s, p);
            root.localRotation = Quaternion.Euler(p.turn);
            for (int i = 0; i < t.Length; i++) t[i].localRotation = p.bones.TryGetValue(bones[i].name, out var q) ? q : Quaternion.identity;
            foreach (var name in p.bones.Keys) if (!bones.Any(b => b.name == name)) Debug.LogError("[RigCreatures] osso inexistente: " + name);
            root.localPosition = Vector3.zero;
            float ground = 0;
            if (feet != null)
                ground = Enumerable.Range(0, t.Length).Where(i => feet.Contains(bones[i].name))
                    .Min(i => Mathf.Min(body.InverseTransformPoint(t[i].TransformPoint(bones[i].tip - bones[i].at)).y - bones[i].tip.y, body.InverseTransformPoint(t[i].position).y - bones[i].at.y));
            var at = p.move + Vector3.up * (p.lift - ground);
            for (int k = 0; k < 3; k++) move[k].AddKey(s, at[k]);
            for (int i = 0; i <= t.Length; i++)
            {
                var r = i == 0 ? root.localRotation : t[i - 1].localRotation;
                for (int k = 0; k < 4; k++) curves[i][k].AddKey(s, r[k]);
            }
        }
        for (int i = 0; i <= t.Length; i++)
            for (int k = 0; k < 4; k++)
                clip.SetCurve(AnimationUtility.CalculateTransformPath(i == 0 ? root : t[i - 1], body), typeof(Transform), "localRotation." + "xyzw"[k], curves[i][k]);
        for (int k = 0; k < 3; k++) clip.SetCurve(Root, typeof(Transform), "localPosition." + "xyz"[k], move[k]);
        clip.EnsureQuaternionContinuity();
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        foreach (var x in t.Prepend(root)) x.localRotation = Quaternion.identity;
        root.localPosition = Vector3.zero;
        return clip;
    }

    /// Estados com os nomes que Enemy.Play e TreeGuardian usam; os clipes ficam dentro do próprio arquivo.
    static AnimatorController Controller(string path, params (string name, AnimationClip clip)[] states)
    {
        AssetDatabase.DeleteAsset(path);
        var ctl = AnimatorController.CreateAnimatorControllerAtPath(path);
        foreach (var (name, clip) in states)
        {
            clip.name = System.IO.Path.GetFileNameWithoutExtension(path) + "_" + name;
            AssetDatabase.AddObjectToAsset(clip, ctl);
            ctl.layers[0].stateMachine.AddState(name).motion = clip;
        }
        return ctl;
    }

    static Transform Body(Transform owner, Bone[] bones, out Transform[] t)
    {
        var old = owner.Find(Child);
        if (old) Object.DestroyImmediate(old.gameObject);
        var body = new GameObject(Child).transform;
        var root = new GameObject(Root).transform;
        root.SetParent(body, false);
        t = AutoSkin.Skeleton(root, bones);
        body.SetParent(owner, false);
        return body;
    }

    static Mesh Build(string name, Vector3[] p, Vector3[] n, Vector2[] uv, int[] tris, BoneWeight[] weights, Bone[] bones)
    {
        var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = p, normals = n, uv = uv, boneWeights = weights, triangles = tris };
        mesh.bindposes = bones.Select(b => Matrix4x4.Translate(-b.at)).ToArray();
        mesh.RecalculateBounds();
        return mesh;
    }

    static SkinnedMeshRenderer Skin(Transform body, string name, Mesh mesh, Transform[] t, Material mat, float reach)
    {
        var skin = new GameObject(name).AddComponent<SkinnedMeshRenderer>();
        skin.transform.SetParent(body, false);
        skin.sharedMesh = mesh;
        skin.bones = t;
        skin.rootBone = t[0];
        skin.sharedMaterial = mat;
        skin.localBounds = new Bounds(Vector3.zero, Vector3.one * reach); // cobre bote e queda
        return skin;
    }

    /// Encosta no terreno: a posição salva do líder incluía os 1,35 m do agente.
    static void Drop(Transform t)
    {
        var p = t.position;
        p.y = Terrain.activeTerrain.SampleHeight(p) + Terrain.activeTerrain.transform.position.y;
        t.position = p;
    }

    static T Need<T>(GameObject go) where T : Component => go.TryGetComponent<T>(out var c) ? c : go.AddComponent<T>();

    static void Finish(string what, GameObject go)
    {
        EditorSceneManager.MarkSceneDirty(go.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[RigCreatures] Pronto: " + what + ".");
    }
}
