using UnityEngine;

namespace Eldren.Combat
{
    /// <summary>
    /// Anima escala de 0 -> 1 suavemente nos primeiros instantes (ex.: Círculo de Conjuração).
    /// </summary>
    public class SimpleVFXScalePop : MonoBehaviour
    {
        public float popDuration = 0.15f;
        public Vector3 targetScale = Vector3.one;
        [Tooltip("Segundos até começar a encolher; 0 = não encolhe")] public float vanishAt;
        float timer;

        void OnEnable()
        {
            timer = 0f;
            transform.localScale = Vector3.zero;
        }

        void Update()
        {
            if (timer >= popDuration && vanishAt <= 0) return;
            timer += Time.deltaTime;
            if (vanishAt > 0 && timer > vanishAt)
            {
                transform.localScale = targetScale * Mathf.Clamp01(1f - (timer - vanishAt) / 0.25f);
                return;
            }
            float t = Mathf.Clamp01(timer / Mathf.Max(0.01f, popDuration));
            float ease = 1f - (1f - t) * (1f - t) * (1f - t);
            transform.localScale = targetScale * ease;
        }
    }
}
