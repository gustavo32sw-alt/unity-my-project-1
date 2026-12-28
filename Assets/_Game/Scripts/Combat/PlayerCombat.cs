using System.Collections;
using System.Collections.Generic;
using Eldren.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerController), typeof(Health))]
public class PlayerCombat : MonoBehaviour
{
    public float damage = 12, boltDamage = 16, reach = 1.3f, attackInterval = 0.65f, hitDelay = 0.22f;
    public float dodgeSpeed = 11, dodgeTime = 0.35f, dodgeInterval = 0.9f;
    public float boltRange = 40, assistRange = 10, shieldTime = 1.6f;
    public float castDelay = 0.27f, heavyDelay = 0.44f; // quando o cajado aponta para a frente, em cada animação

    PlayerController body;
    Health health;
    Animator anim;
    float nextAttack, nextDodge, safeUntil;

    /// Só existe na mão de quem escolheu a classe de magia: ClassWeapon desliga o cajado nas outras.
    public MageStaffVFXController Staff => GetComponentInChildren<MageStaffVFXController>();

    /// Dano do ataque básico de quem está jogando: cristal com o cajado, espada sem ele.
    public float AttackDamage => (Staff ? boltDamage : damage) + (Game.I ? Game.I.Bonus(i => i.attack) : 0);

    void Awake()
    {
        body = GetComponent<PlayerController>();
        health = GetComponent<Health>();
        anim = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        if (Game.I.hud.Blocking) return;
        var m = Mouse.current;
        var k = Keyboard.current;
        var g = Gamepad.current;
        if ((m != null && m.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked) || (g != null && g.buttonWest.wasPressedThisFrame)) Attack();
        if ((k != null && k.leftCtrlKey.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame)) Dodge();
    }

    ThirdPersonCamera Focus => Camera.main && Camera.main.TryGetComponent<ThirdPersonCamera>(out var c) && c.Locked ? c : null;

    public void Attack()
    {
        if (Time.time < nextAttack) return;
        if (Focus is { } focus) transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(focus.LockedPoint - transform.position, Vector3.up));
        nextAttack = Time.time + attackInterval;
        anim.CrossFadeInFixedTime("Attack", 0.05f, 0, 0);
        if (Staff) Cast(AttackDamage, 1, castDelay);
        else StartCoroutine(Strike());
    }

    /// Cristal que voa até o alvo no centro da tela.
    public void Bolt(float power, float size)
    {
        nextAttack = Time.time + heavyDelay + attackInterval;
        anim.CrossFadeInFixedTime("Heavy", 0.05f, 0, 0);
        Cast(power, size, heavyDelay);
    }

    void Cast(float power, float size, float delay)
    {
        var look = Vector3.ProjectOnPlane(Aim() - transform.position, Vector3.up);
        if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
        Staff.Point(anim.GetBoneTransform(HumanBodyBones.RightHand), transform.forward, delay);
        Staff.CastCircle(delay + 0.45f);
        StartCoroutine(Release(power, size, delay));
    }

    IEnumerator Release(float power, float size, float delay)
    {
        yield return new WaitForSeconds(delay);
        var staff = Staff;
        if (!staff || health.Current <= 0) yield break;
        // a estocada abaixa o cajado: sai na altura do peito para não bater em pedras e tocos à frente
        var from = staff.castPoint.position;
        from.y = Mathf.Max(from.y, transform.position.y + 1.2f);
        // com o inimigo colado a ponta do cajado fica dentro ou atrás dele: o cristal sai do peito
        var chest = transform.position + Vector3.up * 1.2f;
        if (Physics.Linecast(chest, from, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) from = chest;
        staff.CastCrystalBolt(Aim() - from, power, size, from);
    }

    /// Inimigo focado; senão, o do centro da tela; senão, o mais perto à frente do personagem; senão, o ponto do cenário que a câmera vê.
    Vector3 Aim()
    {
        if (Focus is { } focus) return focus.LockedPoint;
        var cam = Camera.main.transform;
        var start = cam.position + cam.forward * (Vector3.Distance(cam.position, transform.position) + 0.5f); // a câmera fica atrás do jogador
        var best = Physics.Raycast(start, cam.forward, out var wall, boltRange, ~0, QueryTriggerInteraction.Ignore) ? wall.point : start + cam.forward * boltRange;
        float near = float.MaxValue;
        foreach (var hit in Physics.SphereCastAll(start, 1, cam.forward, boltRange, ~0, QueryTriggerInteraction.Ignore))
        {
            var h = hit.collider.GetComponentInParent<Health>();
            if (!h || h == health || h.Current <= 0 || hit.distance >= near) continue;
            near = hit.distance;
            best = hit.collider.bounds.center;
        }
        if (near < float.MaxValue) return best;
        foreach (var c in Physics.OverlapSphere(transform.position, assistRange, ~0, QueryTriggerInteraction.Ignore))
        {
            var h = c.GetComponentInParent<Health>();
            var to = Vector3.ProjectOnPlane(c.bounds.center - transform.position, Vector3.up);
            if (!h || h == health || h.Current <= 0 || to.magnitude >= near || Vector3.Angle(transform.forward, to) > 50) continue;
            near = to.magnitude;
            best = c.bounds.center;
        }
        return best;
    }

    public void Shield()
    {
        anim.CrossFadeInFixedTime("Guard", 0.1f, 0, 0);
        Staff.shieldDuration = shieldTime;
        Staff.CastManaShield(transform);
        StartCoroutine(Protect(shieldTime));
    }

    /// Esquiva e escudo podem se sobrepor: vale o que terminar por último.
    IEnumerator Protect(float seconds)
    {
        safeUntil = Mathf.Max(safeUntil, Time.time + seconds);
        health.Invulnerable = true;
        while (Time.time < safeUntil) yield return null;
        health.Invulnerable = false;
    }

    IEnumerator Strike()
    {
        yield return new WaitForSeconds(hitDelay);
        var hit = new HashSet<Health> { health }; // cada alvo leva um golpe só, e nunca o próprio jogador
        foreach (var c in Physics.OverlapSphere(transform.position + Vector3.up + transform.forward * reach, reach))
        {
            var h = c.GetComponentInParent<Health>();
            if (h && hit.Add(h)) h.Damage(AttackDamage);
        }
    }

    public void Dodge()
    {
        if (Time.time < nextDodge || !body.Grounded) return;
        nextDodge = Time.time + dodgeInterval;
        StartCoroutine(DodgeRoutine());
    }

    IEnumerator DodgeRoutine()
    {
        StartCoroutine(Protect(dodgeTime));
        anim.CrossFadeInFixedTime("Dodge", 0.05f, 0, 0);
        body.Dash = transform.forward * dodgeSpeed;
        yield return new WaitForSeconds(dodgeTime);
        body.Dash = Vector3.zero;
    }
}
