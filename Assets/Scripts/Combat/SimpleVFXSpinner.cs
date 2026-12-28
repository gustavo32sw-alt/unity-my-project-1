using UnityEngine;

namespace Eldren.Combat
{
    /// <summary>
    /// Utilitário leve para girar anéis/quads de VFX continuamente sem usar Animator.
    /// </summary>
    public class SimpleVFXSpinner : MonoBehaviour
    {
        public Vector3 angularVelocity = new Vector3(0f, 0f, 90f);
        public Space space = Space.Self;

        void Update()
        {
            transform.Rotate(angularVelocity * Time.deltaTime, space);
        }
    }
}
