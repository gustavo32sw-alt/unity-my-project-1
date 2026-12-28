using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static AutoSkin;
using Mesh = UnityEngine.Mesh;

/// O corpo base (homem de sunga, sem cabelo) veio do gerador 3D como malha parada. Aqui ele ganha esqueleto, pesos e
/// avatar Humanoid, e as roupas de cada classe são vestidas por cima (EquipKnightEditor e MageOutfit).
/// O filho continua se chamando KnightAnimado porque outros scripts o procuram por esse nome.
public static class RigKnightEditor
{
    const string Folder = "Assets/_Game/Models/PlayerBase/";
    const string Source = Folder + "personagem_base.bytes", Skinned = Folder + "Base_Skinned.asset", AvatarPath = Folder + "Base_Avatar.asset";
    const string Skin = Folder + "personagem_base_BaseColor.png", SkinMaterial = Folder + "Mat_PersonagemBase_Toon.mat", OldMaterial = "Assets/_Game/Materials/Mat_PlayerKnight_Toon.mat";
    const string Child = "KnightAnimado";
    const float Cell = 0.01f; // lado do voxel, em metros

    static Vector3 V(float x, float y, float z) => new(x, y, z);

    static readonly Bone[] Bones =
    {
        new("Hips", -1, V(0, .95f, -.01f), V(0, 1.03f, 0), .09f),
        new("Spine", 0, V(0, 1.06f, 0), V(0, 1.18f, 0), .09f),
        new("Chest", 1, V(0, 1.21f, 0), V(0, 1.42f, -.03f), .10f),
        new("Neck", 2, V(0, 1.49f, -.035f), V(0, 1.55f, -.02f), .04f, .12f),
        new("Head", 3, V(0, 1.58f, -.01f), V(0, 1.72f, -.01f), .07f),
        new("LeftShoulder", 2, V(-0.04f, 1.445f, -0.035f), V(-0.15f, 1.45f, -0.045f), .03f, .15f),
        new("LeftUpperArm", 5, V(-0.185f, 1.435f, -0.05f), V(-0.292f, 1.185f, -0.054f), .035f),
        new("LeftLowerArm", 6, V(-0.292f, 1.185f, -0.054f), V(-0.392f, 1.008f, 0.008f), .03f),
        new("LeftHand", 7, V(-0.392f, 1.008f, 0.008f), V(-0.455f, 0.89f, 0.04f), .03f),
        new("RightShoulder", 2, V(0.04f, 1.445f, -0.035f), V(0.15f, 1.45f, -0.045f), .03f, .15f),
        new("RightUpperArm", 9, V(0.185f, 1.435f, -0.05f), V(0.292f, 1.185f, -0.054f), .035f),
        new("RightLowerArm", 10, V(0.292f, 1.185f, -0.054f), V(0.392f, 1.008f, 0.008f), .03f),
        new("RightHand", 11, V(0.392f, 1.008f, 0.008f), V(0.455f, 0.89f, 0.04f), .03f),
        new("LeftUpperLeg", 0, V(-0.092f, 0.91f, -0.005f), V(-0.136f, 0.5f, -0.022f), .05f),
        new("LeftLowerLeg", 13, V(-0.136f, 0.5f, -0.022f), V(-0.178f, 0.1f, -0.055f), .035f),
        new("LeftFoot", 14, V(-0.178f, 0.1f, -0.055f), V(-0.203f, 0.035f, 0.055f), .025f),
        new("LeftToes", 15, V(-0.203f, 0.035f, 0.055f), V(-0.216f, 0.025f, 0.12f), .02f),
        new("RightUpperLeg", 0, V(0.092f, 0.91f, -0.005f), V(0.136f, 0.5f, -0.022f), .05f),
        new("RightLowerLeg", 17, V(0.136f, 0.5f, -0.022f), V(0.178f, 0.1f, -0.055f), .035f),
        new("RightFoot", 18, V(0.178f, 0.1f, -0.055f), V(0.203f, 0.035f, 0.055f), .025f),
        new("RightToes", 19, V(0.203f, 0.035f, 0.055f), V(0.216f, 0.025f, 0.12f), .02f),
    };

    [MenuItem("Tools/MMORPG/Dar esqueleto e animações ao personagem base")]
    public static void Rig()
    {
        var player = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        var mannequin = player ? player.transform.Find("Modelo") : null;
        var still = player ? player.transform.Find("KnightModelo") : null;
        if (!mannequin || !still || !System.IO.File.Exists(Source)) { Debug.LogError("[RigKnight] Abra a cena Eldren_Overworld com Jogador/Modelo e Jogador/KnightModelo."); return; }

        var old = player.transform.Find(Child);
        if (old) Object.DestroyImmediate(old.gameObject);
        var root = new GameObject(Child).transform;
        var bones = Skeleton(root, Bones);
        var mesh = Save(BuildMesh(bones), Skinned);
        var skin = new GameObject("Malha").AddComponent<SkinnedMeshRenderer>();
        skin.transform.SetParent(root, false);
        skin.sharedMesh = mesh;
        skin.bones = bones;
        skin.rootBone = bones[0];
        skin.sharedMaterial = SkinToon();
        skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.4f); // relativo ao quadril; cobre esquiva e golpes

        TPose(bones);
        var avatar = AvatarBuilder.BuildHumanAvatar(root.gameObject, new HumanDescription
        {
            human = Bones.Select(b => new HumanBone { boneName = b.name, humanName = b.name, limit = new HumanLimit { useDefaultValues = true } }).ToArray(),
            skeleton = new[] { root }.Concat(bones).Select(t => new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = Vector3.one }).ToArray(),
            upperArmTwist = 0.5f, lowerArmTwist = 0.5f, upperLegTwist = 0.5f, lowerLegTwist = 0.5f, armStretch = 0.05f, legStretch = 0.05f,
        });
        if (!avatar.isValid || !avatar.isHuman) { Object.DestroyImmediate(root.gameObject); Debug.LogError("[RigKnight] O avatar não ficou válido."); return; }
        avatar.name = "Base_Avatar";
        avatar = Save(avatar, AvatarPath);

        var from = mannequin.GetComponent<Animator>();
        var anim = root.gameObject.AddComponent<Animator>();
        anim.runtimeAnimatorController = from.runtimeAnimatorController;
        anim.avatar = avatar;
        anim.applyRootMotion = from.applyRootMotion;
        anim.cullingMode = from.cullingMode;
        anim.updateMode = from.updateMode;

        root.SetParent(player.transform, false);
        foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.layer = still.gameObject.layer;
        EquipKnightEditor.Equip(root.gameObject); // refazer o esqueleto não pode deixar o cavaleiro sem equipamento
        still.gameObject.SetActive(false);
        mannequin.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"[RigKnight] Pronto: {mesh.vertexCount} vértices, {mesh.GetIndexCount(0) / 3} triângulos, {bones.Length} ossos.");
    }

    // ---------- pose de referência ----------

    /// O avatar Humanoid precisa da pose em T; a malha já foi presa na pose original.
    static void TPose(Transform[] b)
    {
        foreach (var (upper, side) in new[] { (6, Vector3.left), (10, Vector3.right) })
        {
            Aim(b[upper], b[upper + 1].position, side);
            // gira em torno do próprio braço até o cotovelo dobrar para a frente
            var bend = Vector3.ProjectOnPlane(b[upper + 2].position - b[upper + 1].position, side);
            b[upper].rotation = Quaternion.AngleAxis(Vector3.SignedAngle(bend, Vector3.forward, side), side) * b[upper].rotation;
            Aim(b[upper + 1], b[upper + 2].position, side);
            Aim(b[upper + 2], b[upper + 2].position + b[upper + 2].rotation * (Bones[upper + 2].tip - Bones[upper + 2].at), side);
        }
        foreach (int thigh in new[] { 13, 17 })
        {
            Aim(b[thigh], b[thigh + 1].position, Vector3.down);
            Aim(b[thigh + 1], b[thigh + 2].position, Vector3.down);
            var toe = Bones[thigh + 3].at - Bones[thigh + 2].at;
            toe.y = 0;
            b[thigh + 2].rotation = Quaternion.FromToRotation(toe, Vector3.forward); // sola no chão, ponta para a frente
        }
    }

    static void Aim(Transform t, Vector3 end, Vector3 dir) => t.rotation = Quaternion.FromToRotation(end - t.position, dir) * t.rotation;

    // ---------- malha e pesos ----------

    static Mesh BuildMesh(Transform[] bones)
    {
        // 40 mil triângulos (o original tem 541 mil), já em metros e de frente para +Z
        var (points, normals, uv, tris) = Read(Source);
        var mesh = new Mesh { name = "Base_Skinned", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uv);
        mesh.boneWeights = Weights(points, tris, Bones, Cell);
        mesh.SetTriangles(tris, 0);
        mesh.bindposes = bones.Select(b => b.worldToLocalMatrix).ToArray();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Material SkinToon()
    {
        var made = AssetDatabase.LoadAssetAtPath<Material>(SkinMaterial);
        if (!made)
        {
            AssetDatabase.CopyAsset(OldMaterial, SkinMaterial);
            made = AssetDatabase.LoadAssetAtPath<Material>(SkinMaterial);
        }
        made.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Skin));
        EditorUtility.SetDirty(made);
        return made;
    }
}
