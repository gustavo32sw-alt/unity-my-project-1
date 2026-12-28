using System.Collections.Generic;
using Eldren.Quests;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Eldren.UI
{
    /// Minimapa circular com o norte para cima. Usa o mapa ilustrado (padrão) ou uma câmera ortográfica de topo.
    public class MinimapController : MonoBehaviour
    {
        public enum Source { IllustratedMap, OrthographicCamera }

        public Source source;
        [Tooltip("Metros visíveis de lado a lado")] public float span = 130;

        [SerializeField] RawImage view;
        [SerializeField] RectTransform arrow;
        [SerializeField] TextMeshProUGUI region;
        [SerializeField] Image[] pins;

        string shownRegion, candidate;
        float candidateSince, nextTick;
        List<Vector3> targets = new List<Vector3>();
        Camera top;

        void Start()
        {
            view.texture = Game.I.hud.map;
            if (source != Source.OrthographicCamera) return;
            top = new GameObject("Câmera do minimapa").AddComponent<Camera>();
            top.orthographic = true;
            top.orthographicSize = span / 2;
            top.farClipPlane = 400;
            top.cullingMask = ~(1 << 5); // sem a camada UI
            top.targetTexture = new RenderTexture(256, 256, 16);
            top.transform.rotation = Quaternion.Euler(90, 0, 0);
            view.texture = top.targetTexture;
        }

        void OnDestroy()
        {
            if (!top) return;
            var rt = top.targetTexture;
            top.targetTexture = null;
            rt.Release();
            Destroy(rt);
        }

        void LateUpdate()
        {
            if (Game.I.Quests == null) return;
            var me = Game.I.player.transform;
            arrow.localRotation = Quaternion.Euler(0, 0, -me.eulerAngles.y);
            if (top) top.transform.position = me.position + Vector3.up * 200;
            else
            {
                float size = Game.I.hud.mapSize, w = span / size;
                view.uvRect = new Rect(me.position.x / size + 0.5f - w / 2, me.position.z / size + 0.5f - w / 2, w, w);
            }
            if (Time.unscaledTime >= nextTick)
            {
                nextTick = Time.unscaledTime + 0.25f;
                targets = QuestGameBridge.TrackedTargets();
                UpdateRegion(me.position);
            }
            float radius = view.rectTransform.rect.width / 2;
            for (int i = 0; i < pins.Length; i++)
            {
                bool on = i < targets.Count;
                pins[i].enabled = on;
                if (!on) continue;
                var d = new Vector2(targets[i].x - me.position.x, targets[i].z - me.position.z) * (radius * 2 / span);
                pins[i].rectTransform.anchoredPosition = Vector2.ClampMagnitude(d, radius - 8); // longe: fica na borda
            }
        }

        void UpdateRegion(Vector3 p)
        {
            var a = QuestGameBridge.Region(p);
            string name = a ? a.displayName : "Vale de Eldren";
            if (name != candidate) { candidate = name; candidateSince = Time.unscaledTime; }
            // só troca depois de um segundo, para não piscar na divisa
            if (name == shownRegion || Time.unscaledTime - candidateSince < 1) return;
            shownRegion = name;
            region.text = name;
            if (a) HudController.I.Toast(name, a.safeZone ? "Zona segura" : "Área descoberta");
        }

        public void Build(AnimeUITheme t)
        {
            var root = UIFactory.Rect("Minimapa", transform).Place(1, 1, -28, -22, 232, 250);

            var face = UIFactory.Img("Fundo", root, t.circle, t.Glass).Place(0.5f, 1, 0, 0, 200, 200);
            var mask = UIFactory.Img("Máscara", face.transform, t.circle, Color.white).Stretch(6, 6, 6, 6);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            view = UIFactory.Rect("Mapa", mask.transform).gameObject.AddComponent<RawImage>().Stretch();
            view.raycastTarget = false;
            view.color = new Color(1, 1, 1, 0.92f);

            // Anéis estilo bússola Genshin Impact
            UIFactory.Img("Anel Dourado", face.transform, t.ring, AnimeUITheme.Alpha(t.gold, 0.9f)).Stretch();
            UIFactory.Img("Anel Ciano", face.transform, t.ring, AnimeUITheme.Alpha(t.cyan, 0.45f)).Stretch(5, 5, 5, 5);

            // Pontos cardeais N / S / L / O
            UIFactory.Text("N", face.transform, t, "N", 13, t.gold, TextAlignmentOptions.Center).Place(0.5f, 1, 0, -4, 24, 18);
            UIFactory.Text("S", face.transform, t, "S", 12, AnimeUITheme.Alpha(t.pearl, 0.65f), TextAlignmentOptions.Center).Place(0.5f, 0, 0, 4, 24, 18);
            UIFactory.Text("O", face.transform, t, "O", 12, AnimeUITheme.Alpha(t.pearl, 0.65f), TextAlignmentOptions.Center).Place(0, 0.5f, 6, 0, 20, 18);
            UIFactory.Text("L", face.transform, t, "L", 12, AnimeUITheme.Alpha(t.pearl, 0.65f), TextAlignmentOptions.Center).Place(1, 0.5f, -6, 0, 20, 18);

            pins = new Image[5];
            for (int i = 0; i < pins.Length; i++) pins[i] = UIFactory.Img("Objetivo", face.transform, t.star4 ? t.star4 : t.diamond, t.gold).Place(0.5f, 0.5f, 0, 0, 16, 16);
            arrow = UIFactory.Img("Jogador", face.transform, t.arrow, t.cyan).Place(0.5f, 0.5f, 0, 0, 24, 24).rectTransform;
            UIFactory.Img("Brilho", arrow, t.arrow, t.pearl).Place(0.5f, 0.5f, 0, 0, 12, 12);

            // Pílula de região elegante abaixo do minimapa
            var regPill = UIFactory.Panel("RegiãoPill", root, t, AnimeUITheme.Alpha(t.gold, 0.55f)).Place(0.5f, 0, 0, 8, 224, 30);
            region = UIFactory.Text("Região", regPill.transform, t, "Valebruma", 16, t.pearl, TextAlignmentOptions.Center).Stretch(10, 0, 10, 0);
        }
    }
}
