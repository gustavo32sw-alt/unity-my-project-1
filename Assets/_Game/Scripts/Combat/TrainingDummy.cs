using UnityEngine;

[RequireComponent(typeof(Health))]
public class TrainingDummy : MonoBehaviour
{
    public float standUpAfter = 6;
    Health health;

    void Awake()
    {
        health = GetComponent<Health>();
        health.Damaged += () => transform.localRotation = Quaternion.Euler(-8, 0, 0);
        health.Died += () =>
        {
            transform.localRotation = Quaternion.Euler(-80, 0, 0);
            Game.I.Quests.Raise("train");
            Invoke(nameof(StandUp), standUpAfter);
        };
    }

    void Update()
    {
        if (health.Current > 0) transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.identity, 8 * Time.deltaTime);
    }

    void StandUp() => health.Restore(health.max);
}
