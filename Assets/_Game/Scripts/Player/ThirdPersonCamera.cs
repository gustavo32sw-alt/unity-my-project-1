using Eldren.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    public float distance = 7f, minDistance = 2f, maxDistance = 14f;
    public float mouseSensitivity = 0.12f, stickSpeed = 150f;

    const float LockRange = 25, LockLose = 32;

    float yaw, pitch = 18f;
    bool wasMenu;
    Canvas marker;
    Collider lockedBody;

    /// Inimigo focado pelo clique do scroll (ou do analógico direito); a câmera e os golpes o acompanham.
    public Health Locked { get; private set; }
    public Vector3 LockedPoint => lockedBody.bounds.center;

    void Start() => Lock(true);

    static void Lock(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    /// O inimigo vivo mais perto do centro da tela, sem parede no caminho.
    public void ToggleLock()
    {
        var had = Locked;
        Locked = null;
        if (had) return;
        var cam = GetComponent<Camera>();
        var eyes = target.position + Vector3.up * 1.6f;
        float best = float.MaxValue;
        foreach (var h in FindObjectsByType<Health>())
        {
            var c = h.GetComponentInChildren<Collider>();
            if (!c || h.Current <= 0 || h.transform == target) continue;
            var p = c.bounds.center;
            var v = cam.WorldToViewportPoint(p);
            float away = Vector3.Distance(eyes, p);
            if (away > LockRange || v.z <= 0 || v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1) continue;
            if (Physics.Linecast(eyes, p, out var wall, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && wall.collider.GetComponentInParent<Health>() != h) continue;
            float score = new Vector2(v.x - 0.5f, v.y - 0.5f).magnitude + away * 0.01f;
            if (score >= best) continue;
            best = score;
            Locked = h;
            lockedBody = c;
        }
    }

    void Mark()
    {
        if (!marker)
        {
            marker = UIFactory.WorldCanvas("Mira do foco", 20, 20);
            var dot = new GameObject("Ponto", typeof(Image)).GetComponent<Image>();
            dot.transform.SetParent(marker.transform, false);
            dot.rectTransform.sizeDelta = Vector2.one * 14;
            dot.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            dot.color = new Color(1, 0.95f, 0.8f, 0.95f);
            dot.raycastTarget = false;
            dot.material = new Material(dot.material); // por cima de tudo: colado no inimigo, o jogador taparia a marca
            dot.material.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
            var edge = dot.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(0.75f, 0.2f, 0.1f, 1);
            edge.effectDistance = Vector2.one * 2;
        }
        marker.enabled = Locked;
        if (!Locked) return;
        var toCam = (transform.position - LockedPoint).normalized;
        marker.transform.SetPositionAndRotation(LockedPoint + toCam * (lockedBody.bounds.extents.magnitude * 0.8f), transform.rotation);
    }

    void LateUpdate()
    {
        if (!target) return;
        var m = Mouse.current;
        var g = Gamepad.current;
        bool menu = Game.I && Game.I.hud.Blocking;
        if (menu != wasMenu) Lock(!(wasMenu = menu));
        else if (!menu && m != null && m.leftButton.wasPressedThisFrame) Lock(true); // volta do Alt+Tab

        if (!menu && (m != null && m.middleButton.wasPressedThisFrame || g != null && g.rightStickButton.wasPressedThisFrame)) ToggleLock();
        if (Locked && (Locked.Current <= 0 || !Locked.gameObject.activeInHierarchy || Vector3.Distance(target.position, Locked.transform.position) > LockLose)) Locked = null;

        if (m != null && Cursor.lockState == CursorLockMode.Locked)
        {
            var d = Locked ? Vector2.zero : m.delta.ReadValue() * mouseSensitivity;
            yaw += d.x;
            pitch -= d.y;
            distance -= Mathf.Sign(m.scroll.ReadValue().y) * (m.scroll.ReadValue().y != 0 ? 0.8f : 0f);
        }
        if (g != null && !menu && !Locked)
        {
            var s = g.rightStick.ReadValue() * stickSpeed * Time.deltaTime;
            yaw += s.x;
            pitch -= s.y;
        }
        if (Locked)
        {
            var look = Quaternion.LookRotation(LockedPoint - (target.position + Vector3.up * 1.6f)).eulerAngles;
            float ease = 1 - Mathf.Exp(-9 * Time.deltaTime);
            yaw = Mathf.LerpAngle(yaw, look.y, ease);
            pitch = Mathf.LerpAngle(pitch, Mathf.Min(Mathf.DeltaAngle(0, look.x) + 12, 30), ease); // de cima, senão o jogador tapa o inimigo
        }
        pitch = Mathf.Clamp(pitch, -20f, 65f);
        distance = Mathf.Clamp(distance, minDistance, maxDistance);

        var pivot = target.position + Vector3.up * 1.6f;
        var rot = Quaternion.Euler(pitch, yaw, 0);
        var back = rot * Vector3.back;
        float dist = distance;
        // o jogador está na layer Ignore Raycast, então não bloqueia a própria câmera
        if (Physics.SphereCast(pivot, 0.25f, back, out var hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            dist = hit.distance;
        transform.SetPositionAndRotation(pivot + back * dist, rot);
        Mark();
    }
}
