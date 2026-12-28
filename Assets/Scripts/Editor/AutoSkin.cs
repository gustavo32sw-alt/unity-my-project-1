using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Mesh = UnityEngine.Mesh;

/// Prende uma malha parada a um esqueleto. Usado pelo cavaleiro, pelos bichos e pelo guardião.
public static class AutoSkin
{
    /// Osso: junta, ponta e raio do miolo (posições medidas no modelo, já de frente para +Z).
    /// `cap` é a distância máxima, em linha reta, em que o osso puxa a malha.
    public class Bone
    {
        public string name;
        public int parent;
        public Vector3 at, tip;
        public float radius, cap;
        public Bone(string name, int parent, Vector3 at, Vector3 tip, float radius, float cap = 9)
        { this.name = name; this.parent = parent; this.at = at; this.tip = tip; this.radius = radius; this.cap = cap; }
    }

    /// Malha reduzida fora da Unity (D:/Hunyuan3D-2/reduzir.py): contagens, depois posição/normal/uv por vértice e os índices.
    public static (Vector3[] points, Vector3[] normals, Vector2[] uv, int[] tris) Read(string path)
    {
        using var r = new BinaryReader(File.OpenRead(path));
        int n = r.ReadInt32(), m = r.ReadInt32();
        var p = new Vector3[n];
        var nor = new Vector3[n];
        var uv = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            p[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            nor[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()).normalized;
            uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
        }
        var t = new int[m];
        for (int i = 0; i < m; i++) t[i] = r.ReadInt32();
        return (p, nor, uv, t);
    }

    /// Ossos sem rotação própria: as animações giram a partir de zero e servem a qualquer bicho com os mesmos nomes.
    public static Transform[] Skeleton(Transform root, Bone[] bones)
    {
        var t = new Transform[bones.Length];
        for (int i = 0; i < t.Length; i++)
        {
            t[i] = new GameObject(bones[i].name).transform;
            t[i].SetParent(bones[i].parent < 0 ? root : t[bones[i].parent], false);
            t[i].position = bones[i].at;
        }
        return t;
    }

    /// Troca o arquivo inteiro: copiar uma malha por cima da outra deixava os dados da GPU com o tamanho antigo
    /// e o Unity parava de desenhar o personagem.
    public static T Save<T>(T made, string path) where T : Object
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        AssetDatabase.CreateAsset(made, path);
        return made;
    }

    static float Distance(Vector3 p, Bone b)
    {
        var d = b.tip - b.at;
        return Vector3.Distance(p, b.at + d * Mathf.Clamp01(Vector3.Dot(p - b.at, d) / d.sqrMagnitude));
    }

    /// Pesos pela distância percorrida por dentro do corpo (voxels), para o braço não puxar o tronco ao lado.
    /// `clash`: dois grupos de ossos que encostam na malha mas nunca dividem um ponto (mão e cinto).
    public static BoneWeight[] Weights(Vector3[] points, int[] tris, Bone[] Bones, float Cell, System.Func<int, bool> clashA = null, System.Func<int, bool> clashB = null)
    {
        var box = GeometryUtility.CalculateBounds(points, Matrix4x4.identity);
        var min = box.min - Vector3.one * Cell * 2;
        int nx = Mathf.CeilToInt(box.size.x / Cell) + 5, ny = Mathf.CeilToInt(box.size.y / Cell) + 5, nz = Mathf.CeilToInt(box.size.z / Cell) + 5;
        int count = nx * ny * nz, bones = Bones.Length;
        Vector3 Center(int i) => min + new Vector3(i % nx + .5f, i / nx % ny + .5f, i / (nx * ny) + .5f) * Cell;
        int At(Vector3 p) { var g = (p - min) / Cell; return (int)g.x + nx * ((int)g.y + ny * (int)g.z); }

        // casca: percorre cada triângulo em passos menores que o voxel; o miolo vem de fora para dentro
        var shell = new bool[count];
        for (int t = 0; t < tris.Length; t += 3)
        {
            Vector3 a = points[tris[t]], ab = points[tris[t + 1]] - a, ac = points[tris[t + 2]] - a;
            int n = Mathf.CeilToInt(Mathf.Max(ab.magnitude, ac.magnitude, (ab - ac).magnitude) / (Cell * 0.6f)) + 1;
            for (int i = 0; i <= n; i++) for (int j = 0; j <= n - i; j++) shell[At(a + ab * ((float)i / n) + ac * ((float)j / n))] = true;
        }
        var outside = new bool[count];
        var fill = new Stack<int>();
        fill.Push(0);
        outside[0] = true;
        while (fill.Count > 0)
        {
            int i = fill.Pop(), x = i % nx, y = i / nx % ny, z = i / (nx * ny);
            void Try(bool inside, int n) { if (inside && !outside[n] && !shell[n]) { outside[n] = true; fill.Push(n); } }
            Try(x > 0, i - 1); Try(x < nx - 1, i + 1);
            Try(y > 0, i - nx); Try(y < ny - 1, i + nx);
            Try(z > 0, i - nx * ny); Try(z < nz - 1, i + nx * ny);
        }
        // a borda da grade é sempre "fora", então os vizinhos de um voxel sólido nunca saem do vetor
        var solid = Enumerable.Range(0, count).Where(i => !outside[i]).ToArray();

        var steps = new List<(int offset, int cost)>();
        for (int z = -1; z <= 1; z++) for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
        {
            int axes = Mathf.Abs(x) + Mathf.Abs(y) + Mathf.Abs(z);
            if (axes > 0) steps.Add((x + nx * (y + ny * z), axes == 1 ? 10 : axes == 2 ? 14 : 17));
        }

        var grid = new float[bones][];
        for (int b = 0; b < bones; b++)
        {
            var bone = Bones[b];
            var dist = new int[count];
            System.Array.Fill(dist, int.MaxValue);
            var buckets = new List<List<int>>();
            void Push(int i, int d)
            {
                if (d >= dist[i]) return;
                dist[i] = d;
                while (buckets.Count <= d) buckets.Add(null);
                (buckets[d] ??= new List<int>()).Add(i);
            }
            foreach (int i in solid) if (Distance(Center(i), bone) <= bone.radius) Push(i, 0);
            for (int d = 0; d < buckets.Count; d++)
            {
                if (buckets[d] == null) continue;
                for (int k = 0; k < buckets[d].Count; k++)
                {
                    int i = buckets[d][k];
                    if (dist[i] != d) continue;
                    foreach (var (offset, cost) in steps) if (!outside[i + offset]) Push(i + offset, d + cost);
                }
                buckets[d] = null;
            }
            var w = grid[b] = new float[count];
            foreach (int i in solid)
            {
                float straight = Distance(Center(i), bone);
                if (straight > bone.cap) continue;
                float meters = dist[i] == int.MaxValue ? straight + 1 : dist[i] * Cell / 10; // peça solta: usa a linha reta
                w[i] = Mathf.Pow(meters + Cell * 2, -4);
            }
        }

        // normaliza e suaviza dentro do corpo, para a dobra não ficar em degraus
        foreach (int i in solid)
        {
            float sum = 0;
            for (int b = 0; b < bones; b++) sum += grid[b][i];
            for (int b = 0; b < bones; b++) grid[b][i] /= sum;
        }
        var near = new[] { 1, -1, nx, -nx, nx * ny, -nx * ny };
        for (int b = 0; b < bones; b++)
            for (int pass = 0; pass < 3; pass++)
            {
                var next = new float[count];
                foreach (int i in solid)
                {
                    float sum = grid[b][i];
                    int n = 1;
                    foreach (int o in near) if (!outside[i + o]) { sum += grid[b][i + o]; n++; }
                    next[i] = sum / n;
                }
                grid[b] = next;
            }

        var result = new BoneWeight[points.Length];
        var mix = new float[bones];
        for (int v = 0; v < points.Length; v++)
        {
            System.Array.Clear(mix, 0, bones);
            var g = (points[v] - min) / Cell - Vector3.one * .5f;
            int x = Mathf.FloorToInt(g.x), y = Mathf.FloorToInt(g.y), z = Mathf.FloorToInt(g.z);
            float fx = g.x - x, fy = g.y - y, fz = g.z - z;
            for (int c = 0; c < 8; c++)
            {
                int i = x + (c & 1) + nx * (y + (c >> 1 & 1) + ny * (z + (c >> 2)));
                if (outside[i]) continue;
                float part = ((c & 1) == 1 ? fx : 1 - fx) * ((c >> 1 & 1) == 1 ? fy : 1 - fy) * (c >> 2 == 1 ? fz : 1 - fz);
                for (int b = 0; b < bones; b++) mix[b] += part * grid[b][i];
            }
            if (clashA != null)
            {
                float one = 0, other = 0;
                for (int b = 0; b < bones; b++) { if (clashA(b)) one += mix[b]; else if (clashB(b)) other += mix[b]; }
                for (int b = 0; b < bones; b++) if (one > other ? clashB(b) : clashA(b)) mix[b] = 0;
            }
            result[v] = Top4(mix);
        }
        return result;
    }

    static BoneWeight Top4(float[] mix)
    {
        int a = 0, b = 0, c = 0, d = 0;
        float wa = -1, wb = -1, wc = -1, wd = -1;
        for (int i = 0; i < mix.Length; i++)
        {
            float w = mix[i];
            if (w > wa) { d = c; wd = wc; c = b; wc = wb; b = a; wb = wa; a = i; wa = w; }
            else if (w > wb) { d = c; wd = wc; c = b; wc = wb; b = i; wb = w; }
            else if (w > wc) { d = c; wd = wc; c = i; wc = w; }
            else if (w > wd) { d = i; wd = w; }
        }
        float sum = wa + wb + wc + wd;
        return new BoneWeight { boneIndex0 = a, boneIndex1 = b, boneIndex2 = c, boneIndex3 = d, weight0 = wa / sum, weight1 = wb / sum, weight2 = wc / sum, weight3 = wd / sum };
    }
}
