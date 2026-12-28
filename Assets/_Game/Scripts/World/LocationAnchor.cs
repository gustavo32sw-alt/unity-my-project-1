using UnityEngine;

public class LocationAnchor : MonoBehaviour
{
    public string id;          // estável: usado por quests e save
    public string displayName;
    public float radius = 40f;
    public bool safeZone;

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
