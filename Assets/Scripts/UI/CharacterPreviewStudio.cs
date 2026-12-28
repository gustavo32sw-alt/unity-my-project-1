using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Eldren.UI
{
    /// <summary>
    /// Estúdio isolado em RenderTexture (768x1024, fundo transparente) para exibir o modelo 3D real
    /// do jogador no painel Personagem sem duplicar o personagem atrás do vidro.
    /// </summary>
    public class CharacterPreviewStudio : MonoBehaviour
    {
        public const string PreviewLayerName = "CharacterPreview";

        RenderTexture rt;
        Camera previewCam;
        Light previewLight;
        Light previewRimLight;
        GameObject clone;
        readonly List<Renderer> hiddenPlayerRenderers = new List<Renderer>();
        int previewLayer;

        public RenderTexture Texture
        {
            get
            {
                EnsureCreated();
                return rt;
            }
        }

        void EnsureCreated()
        {
            if (rt != null) return;

            previewLayer = LayerMask.NameToLayer(PreviewLayerName);
            if (previewLayer < 0) previewLayer = 31;

            rt = new RenderTexture(768, 1024, 24, RenderTextureFormat.ARGB32)
            {
                name = "RT_CharacterPreview",
                filterMode = FilterMode.Bilinear,
                antiAliasing = 4
            };
            rt.Create();

            var studio = new GameObject("CharacterPreviewStudio_Rig");
            studio.transform.SetParent(transform, false);
            studio.transform.position = new Vector3(0f, -500f, 0f);

            // Câmera dedicada na Layer CharacterPreview com fundo transparente (#00000000)
            var camGo = new GameObject("PreviewCamera");
            camGo.transform.SetParent(studio.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.25f, 3.65f);
            camGo.transform.localRotation = Quaternion.Euler(4f, 180f, 0f);
            previewCam = camGo.AddComponent<Camera>();
            previewCam.clearFlags = CameraClearFlags.SolidColor;
            previewCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            previewCam.cullingMask = 1 << previewLayer;
            previewCam.fieldOfView = 35f; // cabe o elmo com asas e a espada inteira
            previewCam.nearClipPlane = 0.1f;
            previewCam.farClipPlane = 15f;
            previewCam.targetTexture = rt;
            previewCam.enabled = false;

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = false;
            urpCam.renderShadows = false;

            // Luz suave dedicada + Rim Light ciano para contraste anime
            var lightGo = new GameObject("PreviewKeyLight");
            lightGo.transform.SetParent(studio.transform, false);
            lightGo.transform.localPosition = new Vector3(1.6f, 2.4f, 2.8f);
            lightGo.transform.LookAt(studio.transform.position + Vector3.up * 0.9f);
            previewLight = lightGo.AddComponent<Light>();
            previewLight.type = LightType.Directional;
            previewLight.color = new Color(1f, 0.96f, 0.90f, 1f);
            previewLight.intensity = 1.45f;
            previewLight.cullingMask = 1 << previewLayer;
            previewLight.shadows = LightShadows.None;
            previewLight.enabled = false;

            var rimGo = new GameObject("PreviewRimLight");
            rimGo.transform.SetParent(studio.transform, false);
            rimGo.transform.localPosition = new Vector3(-2.2f, 1.8f, -1.8f);
            rimGo.transform.LookAt(studio.transform.position + Vector3.up * 0.9f);
            previewRimLight = rimGo.AddComponent<Light>();
            previewRimLight.type = LightType.Directional;
            previewRimLight.color = new Color(0.35f, 0.85f, 1.0f, 1f);
            previewRimLight.intensity = 0.85f;
            previewRimLight.cullingMask = 1 << previewLayer;
            previewRimLight.shadows = LightShadows.None;
            previewRimLight.enabled = false;

            SpawnPlayerClone(studio.transform);
        }

        void SpawnPlayerClone(Transform studio)
        {
            if (Game.I == null || Game.I.player == null) return;

            var source = Game.I.player.GetComponentInChildren<Animator>();
            if (source == null) return;

            clone = Instantiate(source.gameObject, studio);
            clone.name = "PreviewClone";
            clone.transform.localPosition = Vector3.zero;
            clone.transform.localRotation = Quaternion.Euler(0f, -20f, 0f); // espada e escudo de lado, sem cobrir os slots
            var anim = clone.GetComponent<Animator>();
            anim.updateMode = AnimatorUpdateMode.UnscaledTime; // respira mesmo com o jogo pausado
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            anim.SetBool("Grounded", true); // sem isto o clone entra na pose de queda

            // Remove scripts de gameplay e colisores do clone visual
            foreach (var col in clone.GetComponentsInChildren<Collider>(true)) Destroy(col);
            foreach (var mb in clone.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(mb);

            SetLayerRecursive(clone, previewLayer);
        }

        static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayerRecursive(child.gameObject, layer);
        }

        public void SetMenuState(bool menuOpen, bool showCharacterPreview)
        {
            if (menuOpen) EnsureCreated();

            if (previewCam != null)
                previewCam.enabled = menuOpen && showCharacterPreview;
            if (previewLight != null)
                previewLight.enabled = menuOpen && showCharacterPreview;
            if (previewRimLight != null)
                previewRimLight.enabled = menuOpen && showCharacterPreview;

            SetPlayerRenderersVisible(!menuOpen);
        }

        void SetPlayerRenderersVisible(bool visible)
        {
            if (!visible)
            {
                if (hiddenPlayerRenderers.Count > 0) return; // trocar de aba não pode esquecer quem já foi escondido
                if (Game.I != null && Game.I.player != null)
                {
                    foreach (var r in Game.I.player.GetComponentsInChildren<Renderer>(false))
                    {
                        if (r.enabled)
                        {
                            r.enabled = false;
                            hiddenPlayerRenderers.Add(r);
                        }
                    }
                }
            }
            else
            {
                for (int i = 0; i < hiddenPlayerRenderers.Count; i++)
                {
                    if (hiddenPlayerRenderers[i] != null)
                        hiddenPlayerRenderers[i].enabled = true;
                }
                hiddenPlayerRenderers.Clear();
            }
        }

        void OnDestroy()
        {
            SetPlayerRenderersVisible(true);
            if (rt != null)
            {
                rt.Release();
                Destroy(rt);
                rt = null;
            }
        }
    }
}
