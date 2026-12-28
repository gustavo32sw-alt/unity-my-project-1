using System;
using Eldren.Characters;
using Eldren.Quests;
using UnityEngine;

namespace Eldren.UI
{
    /// Adaptador dos atributos do jogador para a UI: vida vem do Health; mana e nível só existem aqui.
    public class PlayerStats : MonoBehaviour
    {
        public static PlayerStats I { get; private set; }

        public float maxMana = 80, manaPerSecond = 2;
        [SerializeField] CharacterClassDefinition[] classes = new CharacterClassDefinition[0];

        public event Action<float, float> OnHealthChanged, OnManaChanged;
        /// nível, XP no nível, XP para o próximo
        public event Action<int, int, int> OnXpChanged;

        public float Mana { get; private set; }
        public int Level { get; private set; } = 1;
        public string CharacterName { get; private set; } = "Aventureiro";
        public CharacterClassDefinition Class { get; private set; }

        Health health;
        float lastHealth = -1, lastMax, lastMana = -1;
        int lastXp = -1;

        void Awake()
        {
            I = this;
            health = Game.I.player.GetComponent<Health>();
            // sem personagem criado, o jogador continua exatamente como era
            var c = CharacterSaveService.Load();
            if (c != null)
            {
                CharacterName = c.characterName;
                Class = Array.Find(classes, x => x.classId == c.classId);
                if (Class)
                {
                    health.max = Class.baseHealth; // antes de Game.Start, que restaura a vida salva
                    maxMana = Class.baseMana;
                }
            }
            baseMana = Mana = maxMana;
        }

        void OnDestroy() { if (I == this) I = null; }

        public bool Spend(float mana)
        {
            if (Mana < mana) return false;
            Mana -= mana;
            return true;
        }

        float baseMana;

        void Update()
        {
            maxMana = baseMana + Game.I.Bonus(i => i.mana);
            Mana = Mathf.Min(maxMana, Mana + manaPerSecond * Time.deltaTime);
            // Health não avisa quando a vida sobe, então a comparação é feita aqui
            if (health.Current != lastHealth || health.max != lastMax) OnHealthChanged?.Invoke(lastHealth = health.Current, lastMax = health.max);
            if (Mana != lastMana) OnManaChanged?.Invoke(lastMana = Mana, maxMana);
            int xp = QuestManager.I.TotalXp;
            if (xp == lastXp) return;
            bool first = lastXp < 0;
            lastXp = xp;
            int before = Level;
            var (level, into, need) = LevelFor(xp);
            Level = level;
            OnXpChanged?.Invoke(level, into, need);
            if (!first && level > before) HudController.I.Toast($"Nível {level}", "Você ficou mais experiente");
        }

        /// Cada nível pede 100 XP a mais que o anterior.
        public static (int level, int into, int need) LevelFor(int xp)
        {
            int level = 1;
            while (xp >= level * 100) xp -= level++ * 100;
            return (level, xp, level * 100);
        }

        public void Build(CharacterClassDefinition[] all) => classes = all;
    }
}
