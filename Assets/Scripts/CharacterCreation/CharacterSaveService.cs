using System;
using System.IO;
using System.Text.RegularExpressions;
using Eldren.Quests;
using UnityEngine;

namespace Eldren.Characters
{
    /// Personagem em JSON, ao lado do save do jogo.
    public static class CharacterSaveService
    {
        const string Slot = "save"; // o mesmo que Game usa por padrão

        static string FilePath => Path.Combine(Application.persistentDataPath, "personagem.json");

        /// Quem já jogava antes da criação de personagem existir também pode continuar.
        public static bool HasSave => File.Exists(FilePath) || File.Exists(SaveSystem.PathFor(Slot));

        /// null quando não há personagem ou o arquivo não dá para ler.
        public static CharacterCustomizationData Load()
        {
            if (!File.Exists(FilePath)) return null;
            try
            {
                var d = JsonUtility.FromJson<CharacterCustomizationData>(File.ReadAllText(FilePath));
                // na versão 1 estas escolhas não apareciam no personagem: ninguém viu o que escolheu
                if (d is { version: < 2 }) (d.height, d.build, d.hairColor) = (0.5f, 0.5f, -1);
                return d;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Eldren] Personagem ilegível, usando o modelo padrão: " + e.Message);
                return null;
            }
        }

        /// Grava o personagem e começa a história do zero. O progresso anterior vira uma cópia ".anterior".
        public static void BeginJourney(CharacterCustomizationData data)
        {
            foreach (var f in new[] { FilePath, SaveSystem.PathFor(Slot), QuestManager.PathFor(Slot) })
            {
                // apaga a cópia velha mesmo sem arquivo atual, para as três serem sempre da mesma jornada
                File.Delete(f + ".anterior");
                if (File.Exists(f)) File.Move(f, f + ".anterior");
            }
            File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
        }

        /// Mensagem de erro, ou null se o nome serve.
        public static string NameError(string name)
        {
            name = (name ?? "").Trim();
            if (name.Length < 3) return "O nome precisa de pelo menos 3 caracteres.";
            if (name.Length > 16) return "O nome pode ter no máximo 16 caracteres.";
            return Regex.IsMatch(name, @"^\p{L}[\p{L}\p{N} ]*$") ? null : "Use só letras, números e espaços, começando por letra.";
        }
    }
}
