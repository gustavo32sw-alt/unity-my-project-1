using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    public float max = 100;
    public float Current { get; private set; }
    public bool Invulnerable { get; set; }
    public event Action Died, Damaged;

    void Awake() => Current = max;

    public void Damage(float amount)
    {
        if (amount <= 0 || Invulnerable || Current <= 0) return;
        Current = Mathf.Max(0, Current - amount);
        if (Current > 0) Damaged?.Invoke();
        else Died?.Invoke();
    }

    public void Restore(float value) => Current = Mathf.Clamp(value, 0, max);
}
