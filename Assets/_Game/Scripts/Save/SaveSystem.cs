using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class SaveData
{
    public const int CurrentVersion = 1;
    public int version = CurrentVersion;
    public bool hasPosition;
    public Vector3 position;
    public float health;
    public int coins;
    public List<ItemStack> items = new List<ItemStack>();
    public List<QuestProgress> quests = new List<QuestProgress>();
    public List<string> discovered = new List<string>();
    public string rune, ring; // id do item equipado
}

public static class SaveSystem
{
    public static string PathFor(string slot) => Path.Combine(Application.persistentDataPath, slot + ".json");

    public static SaveData Load(string slot)
    {
        string path = PathFor(slot);
        if (!File.Exists(path)) return new SaveData();
        try
        {
            var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            if (data == null || data.version < 1 || data.version > SaveData.CurrentVersion)
                throw new InvalidDataException("versão de save não suportada");
            return data;
        }
        catch (Exception e)
        {
            // nunca sobrescrever um save que não deu para ler
            string kept = path + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".ilegivel";
            File.Move(path, kept);
            Debug.LogWarning($"[Eldren] Save ilegível guardado em {kept}: {e.Message}");
            return new SaveData();
        }
    }

    public static void Write(string slot, SaveData data)
    {
        string path = PathFor(slot), temp = path + ".tmp";
        File.WriteAllText(temp, JsonUtility.ToJson(data, true));
        if (File.Exists(path)) File.Replace(temp, path, null);
        else File.Move(temp, path);
    }

    public static void Delete(string slot) => File.Delete(PathFor(slot));
}
