using System.Linq;
using UnityEngine;

namespace Eldren.Combat
{
    /// <summary>
    /// Movimento simples e leve de projétil para o Projétil de Cristal, gerando o impacto ao colidir.
    /// </summary>
    public class MageBoltProjectile : MonoBehaviour
    {
        Vector3 direction;
        float speed;
        float lifeLeft, damage, size = 1;
        GameObject impactPrefab, eruptionPrefab;
        bool impacted;

        public void Initialize(Vector3 dir, float moveSpeed, float lifetime, GameObject impact, float hitDamage = 0, float impactSize = 1, GameObject eruption = null)
        {
            direction = dir.normalized;
            speed = moveSpeed;
            lifeLeft = lifetime;
            impactPrefab = impact;
            damage = hitDamage;
            size = impactSize;
            eruptionPrefab = eruption;
        }

        void Update()
        {
            if (impacted) return;
            float step = speed * Time.deltaTime;
            if (Physics.Raycast(transform.position, direction, out RaycastHit hit, step + 0.35f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.transform.IsChildOf(transform) && !hit.collider.CompareTag("Player"))
                {
                    var health = hit.collider.GetComponentInParent<Health>();
                    if (health) health.Damage(damage);
                    TriggerImpact(hit.point);
                    return;
                }
            }

            transform.position += direction * step;
            lifeLeft -= Time.deltaTime;
            if (lifeLeft <= 0f)
                TriggerImpact(transform.position);
        }

        void TriggerImpact(Vector3 pos)
        {
            if (impacted) return;
            impacted = true;
            if (impactPrefab != null)
            {
                var fx = Instantiate(impactPrefab, pos, Quaternion.identity);
                fx.transform.localScale *= size;
                Destroy(fx, 1.2f);
            }
            if (eruptionPrefab)
                foreach (var ground in Physics.RaycastAll(pos + Vector3.up * 0.5f, Vector3.down, 4, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                {
                    if (ground.collider.GetComponentInParent<Health>()) continue; // o chão, não as costas do alvo
                    Destroy(Instantiate(eruptionPrefab, ground.point, Quaternion.Euler(0, Random.value * 360, 0)), 1.6f);
                    break;
                }
            Destroy(gameObject);
        }
    }
}
