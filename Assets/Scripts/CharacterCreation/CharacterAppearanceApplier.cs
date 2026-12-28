using UnityEngine;

namespace Eldren.Characters
{
    /// Aplica no personagem as escolhas da criação: altura, porte e cor do cabelo.
    /// shortcut: estilo de cabelo, olhos, pele e traje ainda não mudam; dependem de separar essas partes no modelo.
    public class CharacterAppearanceApplier : MonoBehaviour
    {
        public static readonly string[] Hair = { "Curto", "Longo", "Rabo de cavalo", "Raspado" };
        public static readonly string[] Eyes = { "Sereno", "Redondo", "Afiado", "Grande" };
        public static readonly string[] Outfits = { "Viajante", "Capa", "Ombreiras", "Peitoral" };
        public static readonly string[] Bodies = { "Padrão", "Esguio", "Atlético", "Robusto" };

        /// Castanho, preto, prata, dourado, verde-petróleo, azul, esmeralda.
        public static readonly Color[] Swatches =
        {
            new Color32(0x5B, 0x3A, 0x29, 255), new Color32(0x1B, 0x1B, 0x22, 255), new Color32(0xC9, 0xD1, 0xDB, 255), new Color32(0xE0, 0xB8, 0x4C, 255),
            new Color32(0x1F, 0x6F, 0x6B, 255), new Color32(0x3B, 0x6F, 0xD4, 255), new Color32(0x2E, 0xA6, 0x6B, 255),
        };

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        Vector3 baseScale;

        void Awake() => baseScale = transform.localScale;

        public void Apply(CharacterCustomizationData d)
        {
            // o colisor não muda
            float tall = Mathf.Lerp(0.93f, 1.07f, d.height), wide = Mathf.Lerp(0.9f, 1.1f, d.build);
            transform.localScale = Vector3.Scale(baseScale, new Vector3(tall * wide, tall, tall * wide));

            // todos os trajes, até os guardados: cada classe tem o seu cabelo
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                for (int i = 0; i < r.sharedMaterials.Length; i++)
                    if (r.sharedMaterials[i] && r.sharedMaterials[i].name.StartsWith("Mat_Cabelo")) Paint(r, i, d.hairColor);
        }

        /// Fora da paleta (-1), volta à cor original do material.
        static void Paint(Renderer r, int material, int swatch)
        {
            if (swatch < 0 || swatch >= Swatches.Length) { r.SetPropertyBlock(null, material); return; }
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, Swatches[swatch]);
            r.SetPropertyBlock(block, material);
        }
    }
}
