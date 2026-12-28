using System.Collections.Generic;
using System.Linq;
using Eldren.UI;
using UnityEngine;

namespace Eldren.Quests
{
    /// Missão pronta para exibir, venha ela da história (QuestLog) ou das regionais (QuestManager).
    public class QuestView
    {
        public string id, title, region, summary, rewards, note;
        public int level;
        public QuestStatus status;
        public bool story, available;
        public List<(string text, int have, int need)> goals = new List<(string, int, int)>();

        public bool Running => status == QuestStatus.Active || status == QuestStatus.ReadyToTurnIn;
        public string GoalsText => string.Join("\n", goals.Select(g =>
            (g.have >= g.need ? "<color=#7CE84F>" : "<color=#CBD5E1>") + g.text + (g.need > 1 ? $"  {g.have}/{g.need}" : "") + "</color>"));
    }

    /// Ponte entre o jogo e as missões regionais: só escuta o que já existe (Health, Inventory, LocationAnchor).
    public class QuestGameBridge : MonoBehaviour
    {
        QuestManager manager;
        QuestLog log;
        readonly Dictionary<string, int> bag = new Dictionary<string, int>();
        float nextTick;

        void Start()
        {
            manager = QuestManager.I;
            foreach (var e in Enemy.All)
            {
                var tag = e.GetComponent<EnemyTag>();
                e.GetComponent<Health>().Died += () => manager.Report(ObjectiveType.Kill, tag ? tag.targetId : "");
            }
            manager.OnQuestAccepted += q => Toast("Nova missão", q.title);
            manager.OnObjectiveUpdated += (q, i) => Toast(q.objectives[i].text, $"{manager.Record(q.questId).counts[i]}/{q.objectives[i].count}");
            manager.OnQuestReadyToTurnIn += q => Toast("Objetivos cumpridos", "Volte a falar com " + NpcName(q.giverNpcId));
            manager.OnQuestCompleted += Reward;
        }

        static void Toast(string title, string sub) => HudController.I.Toast(title, sub);

        static void Reward(QuestDefinition q)
        {
            Toast("Missão concluída: " + q.title, RewardText(q.rewards));
            Game.I.Bag.Coins += q.rewards.gold;
            foreach (var i in q.rewards.items)
                if (!string.IsNullOrEmpty(i.itemId)) Game.I.Give(i.itemId, i.count);
            Game.I.Save(); // moedas e missão gravadas juntas
        }

        void Update()
        {
            if (Game.I.Quests == null) return;
            if (log != Game.I.Quests)
            {
                // o jogo carregou outro save: as regionais acompanham
                log = Game.I.Quests;
                manager.Load(QuestManager.PathFor(Game.I.Slot));
                bag.Clear();
                foreach (var s in Game.I.Bag.Items) bag[s.id] = s.count;
            }
            if (Time.time < nextTick) return;
            nextTick = Time.time + 0.25f;

            foreach (var s in Game.I.Bag.Items)
            {
                bag.TryGetValue(s.id, out int before);
                manager.Report(ObjectiveType.Collect, s.id, s.count - before);
            }
            bag.Clear();
            foreach (var s in Game.I.Bag.Items) bag[s.id] = s.count;

            var here = Region(Game.I.player.transform.position);
            if (here) manager.Report(ObjectiveType.ReachRegion, here.id);
        }

        /// Região do ponto: a de centro mais próximo em proporção ao raio (mesma regra do HUD antigo).
        /// Os SkyRegionTrigger ficam nestes mesmos objetos, então céu e nome usam as mesmas áreas.
        public static LocationAnchor Region(Vector3 p)
        {
            LocationAnchor best = null;
            float score = 1;
            foreach (var a in Game.I.Anchors)
            {
                var d = a.transform.position - p;
                d.y = 0;
                float s = d.magnitude / a.radius;
                if (s < score) { best = a; score = s; }
            }
            return best;
        }

        public static Npc FindNpc(string id) => Interactable.All.OfType<Npc>().FirstOrDefault(n => n.dialogue.npc == id);
        public static string NpcName(string id) { var n = FindNpc(id); return n ? n.label : id; }

        public static string RewardText(QuestRewards r)
        {
            var parts = new List<string>();
            if (r.xp > 0) parts.Add($"{r.xp} XP");
            if (r.gold > 0) parts.Add($"{r.gold} de ouro");
            parts.AddRange(r.items.Select(i => i.count > 1 ? $"{i.displayName} x{i.count}" : i.displayName));
            return string.Join("  ·  ", parts);
        }

        public static IEnumerable<QuestView> All()
        {
            foreach (var d in Game.I.Quests.Defs)
            {
                var p = Game.I.Quests.Get(d.id);
                if (p.state == QuestState.Locked) continue;
                var v = new QuestView
                {
                    id = d.id, title = d.title, region = "História", summary = d.description, level = 1, story = true,
                    rewards = d.coins > 0 ? $"{d.coins} de ouro" : "", note = d.anyObjective ? "Escolha um caminho" : "",
                    status = p.state == QuestState.Completed ? QuestStatus.Completed : p.state == QuestState.ReadyToTurnIn ? QuestStatus.ReadyToTurnIn : QuestStatus.Active,
                };
                for (int i = 0; i < d.objectives.Length; i++)
                {
                    var o = d.objectives[i];
                    int have = p.counts[i];
                    // o que está na bolsa já conta para entregas
                    if (have < o.count && o.key.StartsWith("deliver:")) have = Mathf.Min(o.count, Game.I.Bag.Count(o.key.Substring(8)));
                    v.goals.Add((o.text, have, o.count));
                }
                yield return v;
            }
            var m = QuestManager.I;
            foreach (var q in m.quests)
            {
                var r = m.Record(q.questId);
                var v = new QuestView
                {
                    id = q.questId, title = q.title, region = q.regionName, summary = q.summary, level = q.recommendedLevel,
                    rewards = RewardText(q.rewards), status = m.Status(q.questId), available = m.CanAccept(q),
                };
                v.note = v.available ? "Fale com " + NpcName(q.giverNpcId) : v.status == QuestStatus.ReadyToTurnIn ? "Entregue a " + NpcName(q.giverNpcId) : "";
                for (int i = 0; i < q.objectives.Length; i++) v.goals.Add((q.objectives[i].text, r?.counts[i] ?? 0, q.objectives[i].count));
                yield return v;
            }
        }

        /// A missão escolhida pelo jogador ou, sem escolha, a primeira em andamento (a história vem antes).
        public static QuestView TrackedQuest()
        {
            var running = All().Where(v => v.Running).ToList();
            return running.FirstOrDefault(v => v.id == QuestManager.I.Tracked) ?? running.FirstOrDefault();
        }

        /// Pontos no mundo que resolvem a missão rastreada.
        public static List<Vector3> TrackedTargets()
        {
            var v = TrackedQuest();
            if (v == null) return new List<Vector3>();
            if (v.story) return GameHud.Targets().ToList();
            var q = QuestManager.I.Def(v.id);
            var spots = new List<Vector3>();
            if (v.status == QuestStatus.ReadyToTurnIn)
            {
                var npc = FindNpc(q.giverNpcId);
                if (npc) spots.Add(npc.transform.position);
                return spots;
            }
            var me = Game.I.player.transform.position;
            for (int i = 0; i < q.objectives.Length; i++)
            {
                if (v.goals[i].have >= v.goals[i].need) continue;
                var o = q.objectives[i];
                IEnumerable<Vector3> found;
                switch (o.type)
                {
                    case ObjectiveType.TalkToNpc:
                        found = Interactable.All.OfType<Npc>().Where(n => n.dialogue.npc == o.targetId).Select(n => n.transform.position);
                        break;
                    case ObjectiveType.Kill:
                        found = Enemy.All.Where(e => e.Alive && (string.IsNullOrEmpty(o.targetId) || (e.TryGetComponent<EnemyTag>(out var t) && t.targetId == o.targetId))).Select(e => e.transform.position);
                        break;
                    default:
                        found = Interactable.All.OfType<QuestPoint>().Where(p => p.Needed && p.targetId == o.targetId).Select(p => p.transform.position)
                            .Concat(Interactable.All.OfType<ResourceNode>().Where(n => n.Available && n.item == o.targetId).Select(n => n.transform.position))
                            .Concat(Game.I.Anchors.Where(a => a.id == o.targetId).Select(a => a.transform.position));
                        break;
                }
                var list = found.ToList();
                if (list.Count > 0) spots.Add(list.OrderBy(p => (p - me).sqrMagnitude).First());
            }
            return spots;
        }
    }
}
