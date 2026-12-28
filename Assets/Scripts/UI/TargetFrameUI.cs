using Eldren.Quests;
using TMPro;
using UnityEngine;

namespace Eldren.UI
{
    /// Barra do alvo no topo, só para quem não é inimigo comum (chefe e alvos de treino): os outros têm a barra em cima deles.
    public class TargetFrameUI : MonoBehaviour
    {
        public float range = 22;

        [SerializeField] UIPanelTransition panel;
        [SerializeField] TextMeshProUGUI label;
        [SerializeField] SlantedBar bar;
        [SerializeField] DamageNumberPool damage;

        Health target;
        float nextSearch;

        void Update()
        {
            if (Time.time >= nextSearch)
            {
                nextSearch = Time.time + 0.15f;
                target = Find();
                if (target) label.text = NameOf(target);
            }
            bool show = target && !HudController.I.Blocking;
            if (show != panel.Visible) panel.Show(show);
            if (target) bar.Fill = target.Current / target.max;
        }

        Health Find()
        {
            var hit = damage.LastHit;
            bool recent = hit && Time.time - damage.LastHitTime < 3 && Vector3.Distance(hit.transform.position, Game.I.player.transform.position) < range;
            return recent && !hit.GetComponent<Enemy>() ? hit : null;
        }

        static string NameOf(Health h)
        {
            if (h.TryGetComponent<EnemyTag>(out var tag)) return tag.displayName;
            return h.GetComponent<TrainingDummy>() ? "Alvo de treino" : h.name;
        }

        public void Build(AnimeUITheme t, DamageNumberPool pool)
        {
            damage = pool;
            var root = UIFactory.Rect("Alvo", transform).Place(0.5f, 1, 0, -20, 480, 56);
            root.gameObject.AddComponent<CanvasGroup>();

            var namePill = UIFactory.Panel("NomePill", root, t, AnimeUITheme.Alpha(t.danger, 0.55f)).Place(0.5f, 1, 0, 0, 320, 30);
            UIFactory.Img("Esq", namePill.transform, t.diamond, t.danger).Place(0, 0.5f, 12, 0, 8, 8);
            UIFactory.Img("Dir", namePill.transform, t.diamond, t.danger).Place(1, 0.5f, -12, 0, 8, 8);
            label = UIFactory.Text("Nome", namePill.transform, t, "Inimigo", 18, t.pearl, TextAlignmentOptions.Center).Stretch(24, 0, 24, 0);

            HudController.Bar(root, "Vida", t, new Color(1f, 0.45f, 0.45f), new Color(0.82f, 0.16f, 0.24f), 0.5f, 0, -34, 480, 12, out bar);
            panel = UIPanelTransition.Add(root, t, Vector2.up);
        }
    }
}
