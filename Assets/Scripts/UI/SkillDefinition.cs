using UnityEngine;

namespace Eldren.UI
{
    /// O que a habilidade aciona. Unavailable = o combate ainda não tem esta ação. Bolt e Shield exigem o cajado do Arcanista.
    public enum SkillEffect { Attack, Dodge, Heal, Unavailable, Bolt, Shield }

    [CreateAssetMenu(menuName = "Eldren/Habilidade")]
    public class SkillDefinition : ScriptableObject
    {
        public string displayName;
        [TextArea] public string description;
        [Tooltip("1 a 5 ou Q")] public string key;
        public Sprite icon;
        public float manaCost, cooldown;
        public SkillEffect effect;
        [Tooltip("Vida recuperada, em Heal; dano, em Bolt")] public float amount;
    }
}
