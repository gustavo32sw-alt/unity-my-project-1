using System.Linq;
using Eldren.Quests;
using TMPro;
using UnityEngine;

namespace Eldren.UI
{
    /// Ícone sobre o NPC: "!" missão disponível, "?" prata em progresso, "?" dourado pronta para entregar.
    /// O HudController cria um por NPC ao iniciar a cena.
    public class NpcMarkerUI : MonoBehaviour
    {
        public Npc npc;
        public float height = 2.3f, visibleRange = 45, nameRange = 14;

        [SerializeField] AnimeUITheme theme;
        [SerializeField] TextMeshProUGUI icon, label;
        [SerializeField] Canvas canvas;

        float nextCheck;

        void LateUpdate()
        {
            var cam = Camera.main;
            if (!npc) { Destroy(gameObject); return; }
            if (!cam) return;
            var p = npc.transform.position + Vector3.up * (height + Mathf.Sin(Time.time * 2) * 0.05f);
            var away = p - cam.transform.position;
            canvas.enabled = away.magnitude < visibleRange;
            if (!canvas.enabled) return;
            transform.SetPositionAndRotation(p, cam.transform.rotation); // paralelo à tela: sem distorção nas bordas
            if (Time.unscaledTime < nextCheck || !Game.I || Game.I.Quests == null) return;
            nextCheck = Time.unscaledTime + 0.25f;
            label.text = Vector3.Distance(Game.I.player.transform.position, npc.transform.position) < nameRange ? npc.label : "";
            (icon.text, icon.color) = Symbol();
        }

        (string, Color) Symbol()
        {
            string id = npc.dialogue.npc;
            var story = Game.I.Quests.Pending.Where(npc.Serves).ToList();
            var m = QuestManager.I;
            bool Has(QuestStatus s) => m && m.quests.Any(q => q.giverNpcId == id && m.Status(q.questId) == s);
            if (story.Any(o => o.key.StartsWith("deliver:")) || Has(QuestStatus.ReadyToTurnIn)) return ("?", theme.gold);
            if (story.Count > 0 || (m && m.OfferFrom(id))) return ("!", theme.gold);
            return Has(QuestStatus.Active) ? ("?", theme.textSecondary) : ("", Color.clear);
        }

        public static NpcMarkerUI Create(AnimeUITheme t)
        {
            var c = UIFactory.WorldCanvas("PF_NpcMarker", 400, 150, 0.005f);
            var m = c.gameObject.AddComponent<NpcMarkerUI>();
            m.theme = t;
            m.canvas = c;
            m.icon = UIFactory.Text("Ícone", c.transform, t, "!", 90, t.gold, TextAlignmentOptions.Center).Place(0.5f, 1, 0, 0, 200, 100);
            m.icon.fontStyle = FontStyles.Bold;
            m.label = UIFactory.Text("Nome", c.transform, t, "", 40, t.pearl, TextAlignmentOptions.Center).Place(0.5f, 0, 0, 0, 400, 50);
            return m;
        }
    }
}
