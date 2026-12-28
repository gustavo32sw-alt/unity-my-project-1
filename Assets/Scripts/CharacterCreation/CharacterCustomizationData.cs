using System;

namespace Eldren.Characters
{
    /// Escolhas da criação de personagem; é o que vai para o JSON.
    [Serializable]
    public class CharacterCustomizationData
    {
        public int version = 2;
        public string characterName = "", classId = "espadachim";
        public int body, hair, eyes, outfit;
        // -1 mantém a cor original do modelo
        public int bodyColor = -1, hairColor = -1, eyeColor = 5, outfitColor = -1;
        public float height = 0.5f, build = 0.5f; // 0 a 1; 0.5 é o tamanho original
    }
}
