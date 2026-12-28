using UnityEngine;
using Eldren.Environment;

namespace Eldren.Visuals
{
    /// <summary>
    /// Componente auxiliar para testar e sincronizar o clima visual (Céu, Vento e Shadow Tint)
    /// entre as 5 regiões do MMORPG diretamente no Inspector ou via código.
    /// </summary>
    [ExecuteAlways]
    public class ToonRegionVisuals : MonoBehaviour
    {
        public enum WorldRegion
        {
            Valebruma,
            MercadoDasSombras,
            FlorestaDosSussurros,
            MinaDePedraluz,
            RuinasDeKaelThar
        }

        [Header("Região Ativa (Preview / Teste)")]
        [SerializeField] private WorldRegion previewRegion = WorldRegion.Valebruma;
        [SerializeField] private float transitionDuration = 2.0f;

        [Header("Referências")]
        [SerializeField] private SkyRegionController skyController;
        [SerializeField] private GlobalWindController windController;
        [SerializeField] private SkyPreset[] regionPresets = new SkyPreset[5];

        private void OnValidate()
        {
            if (skyController == null)
                skyController = FindFirstObjectByType<SkyRegionController>();
            if (windController == null)
                windController = FindFirstObjectByType<GlobalWindController>();
        }

        /// <summary>
        /// Aplica imediatamente ou com transição suave a região selecionada (Céu + Shadow Tint + Vento).
        /// </summary>
        public void ApplyRegion(WorldRegion region, bool immediate = false)
        {
            previewRegion = region;
            int index = (int)region;

            if (skyController != null && regionPresets != null && index >= 0 && index < regionPresets.Length && regionPresets[index] != null)
            {
                if (immediate || !Application.isPlaying)
                    skyController.ApplyPresetImmediate(regionPresets[index]);
                else
                    skyController.TransitionToPreset(regionPresets[index], transitionDuration);
            }

            if (windController != null)
            {
                switch (region)
                {
                    case WorldRegion.Valebruma:
                    case WorldRegion.MinaDePedraluz:
                        windController.ApplyClimatePreset(GlobalWindController.WindClimatePreset.ValebrumaCalm, immediate ? 0f : transitionDuration);
                        break;
                    case WorldRegion.FlorestaDosSussurros:
                    case WorldRegion.MercadoDasSombras:
                        windController.ApplyClimatePreset(GlobalWindController.WindClimatePreset.FlorestaMedium, immediate ? 0f : transitionDuration);
                        break;
                    case WorldRegion.RuinasDeKaelThar:
                        windController.ApplyClimatePreset(GlobalWindController.WindClimatePreset.RuinasKaelTharGusts, immediate ? 0f : transitionDuration);
                        break;
                }
            }
        }

        [ContextMenu("Aplicar Região Selecionada")]
        private void ApplySelectedContext()
        {
            ApplyRegion(previewRegion, immediate: true);
        }
    }
}
