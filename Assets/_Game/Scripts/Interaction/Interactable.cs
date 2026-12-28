using System.Collections.Generic;
using UnityEngine;

public abstract class Interactable : MonoBehaviour
{
    public static readonly List<Interactable> All = new List<Interactable>();

    public string label;
    public float range = 2.8f;

    public virtual bool Available => true;
    public abstract string Verb { get; }
    public abstract void Interact();
    /// Este objeto resolve o objetivo? Usado pelos marcadores.
    public virtual bool Serves(Objective o) => false;

    protected virtual void OnEnable() => All.Add(this);
    protected virtual void OnDisable() => All.Remove(this);

    protected void Show(bool visible)
    {
        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = visible;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = visible;
    }
}
