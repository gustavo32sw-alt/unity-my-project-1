using UnityEngine;

namespace Eldren.Visuals
{
    /// <summary>
    /// Informa ao ToonAnimeCharacter para onde a cabeça aponta, para a sombra do rosto (mapa SDF)
    /// e o brilho do cabelo acompanharem a animação.
    /// </summary>
    [ExecuteAlways]
    public class FaceLightDirection : MonoBehaviour
    {
        [Tooltip("Osso ou objeto da cabeça. Vazio usa este objeto.")]
        [SerializeField] private Transform head;
        [Tooltip("Renderers do rosto e do cabelo. Vazio usa todos os filhos.")]
        [SerializeField] private Renderer[] renderers;
        [Tooltip("Eixo local do osso que aponta para a frente do rosto.")]
        [SerializeField] private Vector3 forwardAxis = Vector3.forward;
        [Tooltip("Eixo local do osso que aponta para o topo da cabeça.")]
        [SerializeField] private Vector3 upAxis = Vector3.up;

        private static readonly int ForwardId = Shader.PropertyToID("_FaceForwardWS");
        private static readonly int RightId = Shader.PropertyToID("_FaceRightWS");
        private static readonly int UpId = Shader.PropertyToID("_HeadUpWS");

        private MaterialPropertyBlock block;

        private void OnEnable()
        {
            if (head == null) head = transform;
            if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<Renderer>();
        }

        // LateUpdate: depois de o Animator posar os ossos
        private void LateUpdate()
        {
            Vector3 forward = head.TransformDirection(forwardAxis).normalized;
            Vector3 up = head.TransformDirection(upAxis).normalized;
            Vector3 right = Vector3.Cross(up, forward);

            // shortcut: MaterialPropertyBlock tira estes renderers do SRP Batcher; trocar por material próprio se houver dezenas de personagens na tela
            block ??= new MaterialPropertyBlock();
            foreach (Renderer r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block); // preserva cores que outro script tenha definido
                block.SetVector(ForwardId, forward);
                block.SetVector(RightId, right);
                block.SetVector(UpId, up);
                r.SetPropertyBlock(block);
            }
        }
    }
}
