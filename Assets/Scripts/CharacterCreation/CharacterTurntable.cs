using UnityEngine;
using UnityEngine.EventSystems;

namespace Eldren.Characters
{
    /// Área central: arrastar gira o personagem; a câmera desliza entre corpo inteiro e rosto.
    public class CharacterTurntable : MonoBehaviour, IDragHandler
    {
        public Transform target, view, camBody, camFace;
        public float degreesPerPixel = 0.4f, smooth = 8;

        float goal, yaw;
        bool face;

        void Start() => goal = yaw = target.eulerAngles.y;

        public void OnDrag(PointerEventData e) => goal -= e.delta.x * degreesPerPixel;

        public void Focus(bool onFace)
        {
            if (onFace && !face) goal = 180 + Mathf.Round((goal - 180) / 360) * 360; // de frente para a câmera, pelo lado mais curto
            face = onFace;
        }

        void Update()
        {
            // independente da taxa de quadros
            float k = 1 - Mathf.Exp(-smooth * Time.deltaTime);
            yaw = Mathf.Lerp(yaw, goal, k);
            target.rotation = Quaternion.Euler(0, yaw, 0);
            var to = face ? camFace : camBody;
            view.SetPositionAndRotation(Vector3.Lerp(view.position, to.position, k * 0.6f), Quaternion.Slerp(view.rotation, to.rotation, k * 0.6f));
        }
    }
}
