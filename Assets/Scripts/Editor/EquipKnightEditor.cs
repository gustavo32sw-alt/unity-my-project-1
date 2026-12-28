using Eldren.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Veste o cavaleiro com as peças feitas no Blockbench, presas aos ossos.
/// Pode rodar várias vezes: apaga o equipamento antigo antes de recolocar.
/// </summary>
public static class EquipKnightEditor
{
    const string Folder = "Assets/_Game/Models/Equipment/Prefabs/";
    const string Prefix = "Equip_";

    [MenuItem("Tools/MMORPG/Equipar cavaleiro")]
    public static void Equip()
    {
        var knight = GameObject.Find("Eldren/Jogador/KnightAnimado");
        if (knight == null) { Debug.LogError("KnightAnimado não está na cena aberta."); return; }
        Equip(knight);
        EditorSceneManager.MarkSceneDirty(knight.scene);
    }

    public static void Equip(GameObject knight)
    {
        var smr = knight.transform.Find("Malha").GetComponent<SkinnedMeshRenderer>();
        foreach (var t in knight.GetComponentsInChildren<Transform>(true))
            if (t != null && t.name.StartsWith(Prefix)) Object.DestroyImmediate(t.gameObject);

        // Posições no espaço do personagem, na pose original da malha (braços meio abertos). Sem elmo: esconderia o cabelo.
        Attach(smr, "peitoral_aventureiro", "Chest", new Vector3(0f, 1.10f, -0.015f), Quaternion.identity, new Vector3(1.1f, 1.05f, 1.36f));
        Attach(smr, "ombreira_direita", "RightUpperArm", new Vector3(0.205f, 1.45f, -0.045f), Quaternion.identity, Vector3.one * 0.8f);
        Attach(smr, "ombreira_esquerda", "LeftUpperArm", new Vector3(-0.205f, 1.45f, -0.045f), Quaternion.identity, Vector3.one * 0.8f);
        Bracer(smr, "Right");
        Bracer(smr, "Left");
        Attach(smr, "espada_aventureiro", "RightHand", Palm, Quaternion.LookRotation(Vector3.Cross(Along, Vector3.right), Along) * Quaternion.Euler(0f, 90f, 0f), Vector3.one);
        Attach(smr, "espada_espadachim", "RightHand", Palm, Quaternion.LookRotation(Vector3.Cross(Along, Vector3.right), Along) * Quaternion.Euler(0f, 90f, 0f), Vector3.one);
        Attach(smr, "escudo_aventureiro", "LeftLowerArm", new Vector3(-0.40f, 1.12f, -0.03f), Quaternion.Euler(0f, -70f, 0f), Vector3.one * 0.85f);
        EquipStaff(knight);
        MageOutfit.Dress(knight);
    }

    /// Onde o cabo passa dentro do punho fechado, e para que lado (medidos na malha da mão).
    static readonly Vector3 Palm = new(0.414f, 0.899f, 0.028f), Along = new(-0.248f, 0.128f, 0.960f);

    /// Cajado na mesma mão da espada; ClassWeapon escolhe qual das duas aparece.
    public static void EquipStaff(GameObject knight)
    {
        var smr = knight.transform.Find("Malha").GetComponent<SkinnedMeshRenderer>();
        var hand = smr.bones[BoneIndex(smr, "RightHand")];
        var old = hand.Find(Prefix + "PF_CajadoArcanista");
        if (old) Object.DestroyImmediate(old.gameObject);
        // a mão fecha a 0,85 m da ponta de baixo
        var tilt = Quaternion.FromToRotation(Vector3.up, Along + new Vector3(0.15f, 0.9f, 0f)); // mais em pé que a espada
        var staff = Attach(smr, "PF_CajadoArcanista", "RightHand", Palm - tilt * new Vector3(0f, 0.85f, 0f), tilt, Vector3.one, "Assets/Prefabs/VFX/");
        var player = knight.transform.parent.gameObject;
        var choice = player.GetComponent<ClassWeapon>();
        if (!choice) choice = player.AddComponent<ClassWeapon>();
        choice.staff = staff;
        choice.sword = hand.Find(Prefix + "espada_aventureiro").gameObject;
        choice.shield = smr.bones[BoneIndex(smr, "LeftLowerArm")].Find(Prefix + "escudo_aventureiro").gameObject;
        staff.SetActive(false);
        EditorUtility.SetDirty(choice);
    }

    static void Bracer(SkinnedMeshRenderer smr, string side)
    {
        Vector3 wrist = BindPosition(smr, side + "Hand"), elbow = BindPosition(smr, side + "LowerArm");
        Attach(smr, "bracadeira", side + "LowerArm", wrist, Quaternion.FromToRotation(Vector3.up, elbow - wrist), new Vector3(1.05f, 0.8f, 1.05f));
    }

    static int BoneIndex(SkinnedMeshRenderer smr, string bone)
    {
        int i = System.Array.FindIndex(smr.bones, b => b.name == bone);
        if (i < 0) throw new System.ArgumentException("Osso não encontrado: " + bone);
        return i;
    }

    static Matrix4x4 Bind(SkinnedMeshRenderer smr, int bone) =>
        smr.transform.parent.worldToLocalMatrix * smr.transform.localToWorldMatrix * smr.sharedMesh.bindposes[bone].inverse;

    static Vector3 BindPosition(SkinnedMeshRenderer smr, string bone) => Bind(smr, BoneIndex(smr, bone)).GetColumn(3);

    static GameObject Attach(SkinnedMeshRenderer smr, string piece, string bone, Vector3 position, Quaternion rotation, Vector3 scale, string folder = Folder)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(folder + piece + ".prefab");
        if (prefab == null) { Debug.LogError("Prefab não encontrado: " + piece); return null; }
        int i = BoneIndex(smr, bone);
        var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, smr.bones[i]);
        item.name = Prefix + piece;
        Matrix4x4 local = Bind(smr, i).inverse * Matrix4x4.TRS(position, rotation, scale);
        item.transform.localPosition = local.GetColumn(3);
        item.transform.localRotation = local.rotation;
        item.transform.localScale = scale; // os ossos têm escala 1
        foreach (var t in item.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = smr.gameObject.layer;
        return item;
    }
}
