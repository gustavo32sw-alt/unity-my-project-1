using UnityEngine;

namespace Eldren.Combat
{
    /// <summary>
    /// Controla a animação ornamental do Cajado do Arcanista e o disparo dos 4 efeitos VFX
    /// (Círculo de Conjuração, Projétil de Cristal, Escudo Hexagonal e Explosão de Impacto).
    /// </summary>
    public class MageStaffVFXController : MonoBehaviour
    {
        [Header("Referências do Cajado")]
        [Tooltip("Ponto central no cristal azul flutuante onde os feitiços são conjurados.")]
        public Transform castPoint;

        [Tooltip("Anel dourado externo opcional para girar lentamente.")]
        public Transform outerGoldRing;

        [Tooltip("Anel dourado interno opcional para girar no eixo oposto.")]
        public Transform innerGoldRing;

        [Header("Velocidade dos Anéis do Cajado")]
        public float outerRingSpeed = 28f;
        public float innerRingSpeed = -42f;

        [Header("Prefabs dos 4 Efeitos (VFX)")]
        public GameObject castCirclePrefab;
        public GameObject crystalBoltPrefab;
        public GameObject manaShieldPrefab;
        public GameObject burstImpactPrefab;
        [Tooltip("Cristais que brotam do chão onde o Raio de Cristal acerta.")]
        public GameObject eruptionPrefab;

        [Header("Parâmetros de Disparo")]
        public float boltSpeed = 22f;
        public float boltLifetime = 2.4f;
        public float shieldDuration = 3.5f;

        void Reset()
        {
            if (castPoint == null)
            {
                var found = transform.Find("CastPoint");
                if (found != null) castPoint = found;
            }
        }

        void Update()
        {
            // Gira os dois anéis ornamentais em eixos opostos para dar vida à arma parada
            if (outerGoldRing != null)
                outerGoldRing.Rotate(Vector3.up, outerRingSpeed * Time.deltaTime, Space.Self);
            if (innerGoldRing != null)
                innerGoldRing.Rotate(Vector3.forward, innerRingSpeed * Time.deltaTime, Space.Self);
        }

        Transform hand;
        Vector3 pointAt;
        float pointStart = -10, pointDelay = 1;

        /// O punho vira o cristal para o alvo no instante do disparo: os golpes do pacote são de lança e martelo,
        /// que levam à frente a outra ponta da haste.
        public void Point(Transform wrist, Vector3 direction, float delay)
        {
            hand = wrist;
            pointAt = (direction.normalized + Vector3.up * 0.35f).normalized;
            pointStart = Time.time;
            pointDelay = delay;
        }

        void LateUpdate() // depois da animação, que reescreve o punho a cada quadro
        {
            float t = Time.time - pointStart;
            float weight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(pointDelay * 0.4f, pointDelay, t)) * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(pointDelay + 0.12f, pointDelay + 0.35f, t));
            if (!hand || weight <= 0) return;
            var turn = Quaternion.FromToRotation(castPoint.position - hand.position, pointAt);
            hand.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * hand.rotation;
        }

        /// <summary>
        /// 1. Dispara o Círculo de Conjuração no CastPoint.
        /// </summary>
        [ContextMenu("Testar 1: Círculo de Conjuração")]
        public GameObject CastCircle(float lifetime = 1.4f)
        {
            if (castCirclePrefab == null) return null;
            Transform origin = castPoint != null ? castPoint : transform;
            var fwd = GetForwardDirection(); // solto no ar à frente: preso ao cajado, girava junto com o golpe
            var fx = Instantiate(castCirclePrefab, origin.position + fwd * 0.6f, Quaternion.LookRotation(fwd));
            Destroy(fx, lifetime);
            return fx;
        }

        /// <summary>
        /// 2. Dispara o Projétil de Cristal em linha reta a partir do CastPoint.
        /// </summary>
        [ContextMenu("Testar 2: Projétil de Cristal")]
        public GameObject CastCrystalBolt(Vector3? customDirection = null, float damage = 0, float size = 1, Vector3? origin = null)
        {
            if (crystalBoltPrefab == null) return null;
            Vector3 dir = customDirection.HasValue && customDirection.Value.sqrMagnitude > 0.001f
                ? customDirection.Value.normalized
                : GetForwardDirection();

            var bolt = Instantiate(crystalBoltPrefab, origin ?? GetOriginPosition(), Quaternion.LookRotation(dir));
            var mover = bolt.GetComponent<MageBoltProjectile>();
            if (mover == null) mover = bolt.AddComponent<MageBoltProjectile>();
            bolt.transform.localScale *= size;
            mover.Initialize(dir, boltSpeed, boltLifetime, burstImpactPrefab, damage, size, size > 1 ? eruptionPrefab : null);
            return bolt;
        }

        /// <summary>
        /// 3. Ativa o Escudo Hexagonal ao redor do portador do cajado.
        /// </summary>
        [ContextMenu("Testar 3: Escudo Hexagonal")]
        public GameObject CastManaShield(Transform followTarget = null)
        {
            if (manaShieldPrefab == null) return null;
            Transform target = followTarget != null ? followTarget : transform;
            var shield = Instantiate(manaShieldPrefab, target.position + Vector3.up * 1.0f, target.rotation);
            shield.transform.SetParent(target, true);
            Destroy(shield, shieldDuration);
            return shield;
        }

        /// <summary>
        /// 4. Dispara a Explosão / Impacto de cristal na posição informada.
        /// </summary>
        [ContextMenu("Testar 4: Explosão de Impacto")]
        public GameObject CastBurstImpact(Vector3 worldPosition)
        {
            if (burstImpactPrefab == null) return null;
            var impact = Instantiate(burstImpactPrefab, worldPosition, Quaternion.identity);
            Destroy(impact, 1.2f);
            return impact;
        }

        Vector3 GetOriginPosition() => castPoint != null ? castPoint.position : transform.position + transform.up * 1.4f;

        /// Para onde a câmera olha: a raiz da cena não é o jogador.
        Vector3 GetForwardDirection()
        {
            var view = Camera.main ? Camera.main.transform : transform;
            var fwd = Vector3.ProjectOnPlane(view.forward, Vector3.up);
            return fwd.sqrMagnitude > 0.001f ? fwd.normalized : Vector3.forward;
        }
    }
}
