using UnityEngine;

/// Tharok: dorme em pé, só luta se for ferido e volta a dormir se o jogador se afasta.
/// As ruínas não têm NavMesh, por isso ele anda com CharacterController.
/// shortcut: uma fase só; as três fases da história entram na Etapa E.
[RequireComponent(typeof(CharacterController), typeof(Health))]
public class TreeGuardian : MonoBehaviour
{
    enum Mode { Asleep, Hunt, Attack, Return, Dead }

    public float leash = 24, walkSpeed = 1.3f, chaseSpeed = 3.2f, turnSpeed = 90;
    public float damage = 28, attackRange = 4.6f, windup = 1.2f, recovery = 1, attackInterval = 1.2f, respawnAfter = 300;
    public GameObject slamEffect;

    CharacterController body;
    Health health;
    Animator anim;
    Vector3 home;
    Quaternion facing;
    Mode mode;
    float timer;
    bool struck;
    string playing;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        health = GetComponent<Health>();
        anim = GetComponentInChildren<Animator>();
        home = transform.position;
        facing = transform.rotation;
        health.Damaged += () => { if (mode is Mode.Asleep or Mode.Return) { mode = Mode.Hunt; timer = 0; } };
        health.Died += () =>
        {
            mode = Mode.Dead;
            timer = respawnAfter;
            body.enabled = false;
            Play("Dead", 0.3f);
        };
    }

    void Play(string state, float fade = 0.25f)
    {
        if (playing == state) return;
        playing = state;
        anim.CrossFadeInFixedTime(state, fade);
    }

    void Update()
    {
        timer -= Time.deltaTime;
        var player = Game.I.player.transform.position;
        var to = Flat(player - transform.position);
        bool gone = Flat(player - home).magnitude > leash || Game.I.PlayerHealth.Current <= 0;

        switch (mode)
        {
            case Mode.Asleep:
                Play("Idle", 0.6f);
                break;

            case Mode.Hunt:
                if (gone) { mode = Mode.Return; break; }
                float off = Turn(to);
                if (to.magnitude > attackRange * 0.8f) { Walk(chaseSpeed, "Run", off); break; }
                Play("Idle");
                if (timer > 0 || off > 20) break;
                mode = Mode.Attack;
                timer = windup;
                struck = false;
                Play("Attack", 0.15f);
                break;

            case Mode.Attack:
                if (timer > 0) { if (timer > windup * 0.4f) Turn(to); break; } // para de mirar antes do golpe, para a esquiva funcionar
                if (!struck)
                {
                    struck = true;
                    timer = recovery;
                    if (slamEffect) Destroy(Instantiate(slamEffect, transform.position + transform.forward * attackRange * 0.7f + Vector3.up * 0.3f, Quaternion.identity), 1.5f);
                    if (to.magnitude < attackRange + 0.5f && Vector3.Angle(transform.forward, to) < 65) Game.I.PlayerHealth.Damage(damage);
                    break;
                }
                timer = attackInterval;
                mode = Mode.Hunt;
                break;

            case Mode.Return:
                var back = Flat(home - transform.position);
                if (back.magnitude > 0.5f) { Walk(walkSpeed, "Walk", Turn(back)); break; }
                Play("Idle");
                transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, turnSpeed * Time.deltaTime);
                if (Quaternion.Angle(transform.rotation, facing) > 1) break;
                health.Restore(health.max);
                mode = Mode.Asleep;
                break;

            case Mode.Dead:
                if (timer > 0) break;
                transform.SetPositionAndRotation(home, facing);
                health.Restore(health.max);
                body.enabled = true;
                mode = Mode.Asleep;
                break;
        }
    }

    static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);

    float Turn(Vector3 to)
    {
        if (to.sqrMagnitude < 0.01f) return 0;
        var goal = Quaternion.LookRotation(to);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, goal, turnSpeed * Time.deltaTime);
        return Quaternion.Angle(transform.rotation, goal);
    }

    void Walk(float speed, string state, float off)
    {
        body.SimpleMove(transform.forward * (off < 60 ? speed : 0));
        Play(state);
    }
}
