using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

/// Escolhe um único alvo por vez, ao alcance e sem parede no meio: primeiro o que serve à missão, depois o mais próximo.
public class Interactor : MonoBehaviour
{
    public Key key = Key.E;
    public Interactable Current { get; private set; }

    void Update()
    {
        Current = Game.I.hud.Blocking ? null : Find();
        var k = Keyboard.current;
        var g = Gamepad.current;
        if ((k != null && k[key].wasPressedThisFrame) || (g != null && g.buttonNorth.wasPressedThisFrame)) TryInteract();
    }

    public bool TryInteract()
    {
        if (!Current) return false;
        Current.Interact();
        return true;
    }

    Interactable Find()
    {
        Interactable best = null;
        float bestScore = float.MaxValue;
        var pending = Game.I.Quests.Pending.ToList();
        foreach (var i in Interactable.All)
        {
            float d = Vector3.Distance(transform.position, i.transform.position);
            if (d > i.range || !i.Available) continue;
            float score = pending.Any(i.Serves) ? d : d + 100;
            if (score >= bestScore || Blocked(i)) continue;
            best = i;
            bestScore = score;
        }
        return best;
    }

    bool Blocked(Interactable i) =>
        Physics.Linecast(transform.position + Vector3.up * 1.4f, i.transform.position + Vector3.up * 0.8f, out var hit,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
        && !(hit.collider is TerrainCollider) && !hit.collider.transform.IsChildOf(i.transform);
}
