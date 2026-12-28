using UnityEngine;

public class RegionHud : MonoBehaviour
{
    public Transform player;
    LocationAnchor[] anchors;

    void Start() => anchors = FindObjectsByType<LocationAnchor>();

    void OnGUI()
    {
        if (Eldren.UI.HudController.I) return; // a região aparece no minimapa novo
        LocationAnchor best = null;
        float bestScore = 1f;
        foreach (var a in anchors)
        {
            var d = a.transform.position - player.position;
            d.y = 0;
            float score = d.magnitude / a.radius;
            if (score < bestScore) { best = a; bestScore = score; }
        }
        var title = new GUIStyle(GUI.skin.box) { fontSize = 22, fontStyle = FontStyle.Bold };
        string text = best ? best.displayName + (best.safeZone ? "  ·  Zona segura" : "") : "Vale de Eldren";
        GUI.Box(new Rect(Screen.width / 2f - 220, 12, 440, 36), text, title);
    }
}
