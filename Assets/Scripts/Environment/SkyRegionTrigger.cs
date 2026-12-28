using UnityEngine;

namespace Eldren.Environment
{
    /// <summary>
    /// Trigger volume that activates a SkyPreset when the player enters its bounds.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SkyRegionTrigger : MonoBehaviour
    {
        [SerializeField] private SkyPreset preset;
        [SerializeField] private int priority = 0;
        [SerializeField] private float transitionDuration = 2.5f;
        [SerializeField] private string playerTag = "Player";

        public SkyPreset Preset => preset;
        public int Priority => priority;
        public float TransitionDuration => transitionDuration;

        private void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsPlayer(other))
                return;

            if (SkyRegionController.Instance != null)
                SkyRegionController.Instance.EnterRegion(this);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!IsPlayer(other))
                return;

            if (SkyRegionController.Instance != null)
                SkyRegionController.Instance.ExitRegion(this);
        }

        private bool IsPlayer(Collider other)
        {
            return string.IsNullOrEmpty(playerTag) || other.CompareTag(playerTag);
        }
    }
}
