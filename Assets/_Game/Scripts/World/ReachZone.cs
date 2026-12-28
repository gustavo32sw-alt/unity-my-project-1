using System.Collections.Generic;
using UnityEngine;

public class ReachZone : MonoBehaviour
{
    public static readonly List<ReachZone> All = new List<ReachZone>();
    public string zone;
    public float radius = 14;

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Update()
    {
        // avaliado sempre: a missão pode começar com o jogador já dentro
        var d = Game.I.player.transform.position - transform.position;
        d.y = 0;
        if (d.sqrMagnitude < radius * radius) Game.I.Quests.Raise("reach:" + zone);
    }
}
