using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// Patrulha perto de casa, persegue quem se aproxima e desiste se for longe demais.
[RequireComponent(typeof(NavMeshAgent), typeof(Health))]
public class Enemy : MonoBehaviour
{
    enum Mode { Patrol, Chase, Attack, Return, Dead }

    public static readonly List<Enemy> All = new List<Enemy>();

    public float sight = 14, leash = 30, patrolRadius = 9, walkSpeed = 1.3f, chaseSpeed = 4.2f;
    public float damage = 10, attackRange = 1.9f, windup = 0.7f, attackInterval = 1.8f, respawnAfter = 60;
    public string drop = "essence_shard";
    public int dropAmount = 1;
    public string[] loot = new string[0]; // runas e anéis que podem cair
    [Range(0, 1)] public float lootChance = 0.3f;
    public Enemy[] after; // só parte para cima depois que estes caem (ou se for atacado)

    NavMeshAgent agent;
    Health health;
    Animator anim;
    Collider body;
    Vector3 home;
    Mode mode;
    float timer, nextAttack;
    bool struck;
    string playing;

    public bool Hunting => mode == Mode.Chase || mode == Mode.Attack;
    public bool Alive => mode != Mode.Dead;
    public bool OnNavMesh => agent.isOnNavMesh;

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();
        anim = GetComponentInChildren<Animator>();
        body = GetComponent<Collider>();
        home = transform.position;
        health.Died += Die;
        health.Damaged += () => { if (mode == Mode.Patrol || mode == Mode.Return) mode = Mode.Chase; };
    }

    public Eldren.UI.EnemyHealthBar Bar { get; private set; }

    bool Waiting => after != null && System.Array.Exists(after, e => e && e.Alive);

    void Start()
    {
        agent.enabled = true; // o NavMesh é carregado antes, por NavMeshLoader
        Bar = Eldren.UI.EnemyHealthBar.Attach(health, agent.height * transform.localScale.y + 0.4f);
    }

    void Play(string state)
    {
        if (playing == state) return;
        playing = state;
        anim.CrossFadeInFixedTime(state, 0.15f);
    }

    void Update()
    {
        if (!agent.isOnNavMesh) return;
        timer -= Time.deltaTime;
        var player = Game.I.player.transform.position;
        float distance = Vector3.Distance(transform.position, player);
        bool tooFar = Vector3.Distance(home, player) > leash || Game.I.InSafeZone(player) || Game.I.PlayerHealth.Current <= 0;

        switch (mode)
        {
            case Mode.Patrol:
                agent.speed = walkSpeed;
                if (!tooFar && !Waiting && distance < sight) { mode = Mode.Chase; break; }
                if (!agent.pathPending && agent.remainingDistance < 0.6f && timer <= 0)
                {
                    timer = Random.Range(2f, 5f);
                    var r = Random.insideUnitCircle * patrolRadius;
                    if (NavMesh.SamplePosition(home + new Vector3(r.x, 0, r.y), out var spot, 6, NavMesh.AllAreas)) agent.SetDestination(spot.position);
                }
                Play(agent.velocity.magnitude > 0.2f ? "Walk" : "Idle");
                break;

            case Mode.Chase:
                if (tooFar) { mode = Mode.Return; agent.SetDestination(home); break; }
                agent.speed = chaseSpeed;
                agent.SetDestination(player);
                Play(agent.velocity.magnitude > 0.2f ? "Run" : "Idle");
                if (distance < attackRange && Time.time >= nextAttack)
                {
                    mode = Mode.Attack;
                    agent.ResetPath();
                    timer = windup;
                    struck = false;
                    Play("Attack");
                }
                break;

            case Mode.Attack:
                var look = player - transform.position;
                look.y = 0;
                // só acompanha o alvo durante o preparo, para a esquiva funcionar
                if (!struck && look.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 5 * Time.deltaTime);
                if (timer > 0) break;
                if (!struck)
                {
                    struck = true;
                    timer = 0.6f;
                    if (distance < attackRange + 0.3f && Vector3.Angle(transform.forward, look) < 60) Game.I.PlayerHealth.Damage(damage);
                    break;
                }
                nextAttack = Time.time + attackInterval;
                playing = null;
                mode = Mode.Chase;
                break;

            case Mode.Return:
                agent.speed = chaseSpeed;
                Play("Run");
                if (!agent.pathPending && agent.remainingDistance < 1) { health.Restore(health.max); mode = Mode.Patrol; }
                break;

            case Mode.Dead:
                if (timer > 0) break;
                agent.Warp(home);
                health.Restore(health.max);
                body.enabled = true;
                playing = null;
                mode = Mode.Patrol;
                break;
        }
    }

    void Die()
    {
        mode = Mode.Dead;
        timer = respawnAfter;
        agent.ResetPath();
        body.enabled = false;
        playing = "Dead";
        anim.CrossFadeInFixedTime("Dead", 0.35f);
        Game.I.Give(drop, dropAmount);
        if (loot.Length > 0 && Random.value < lootChance) Game.I.Give(loot[Random.Range(0, loot.Length)], 1);
        Game.I.Quests.Raise("kill");
    }
}
