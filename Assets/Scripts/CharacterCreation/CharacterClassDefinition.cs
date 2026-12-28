using UnityEngine;

namespace Eldren.Characters
{
    [CreateAssetMenu(menuName = "Eldren/Classe")]
    public class CharacterClassDefinition : ScriptableObject
    {
        public string classId, displayName;
        [TextArea] public string description;
        public Sprite icon;
        public float baseHealth = 100, baseMana = 80;
    }
}
