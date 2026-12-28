using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Eldren.Quests
{
    public enum QuestStatus { NotStarted, Active, ReadyToTurnIn, Completed }

    [Serializable]
    public class QuestRecord
    {
        public string questId;
        public QuestStatus status;
        public int[] counts;
    }

    [Serializable]
    public class QuestSaveData
    {
        public int version = 1, xp;
        public string tracked;
        public List<QuestRecord> quests = new List<QuestRecord>();
    }

    /// Regras das missões regionais. Não conhece a cena: quem traduz o jogo em progresso é o QuestGameBridge.
    public class QuestManager : MonoBehaviour
    {
        public static QuestManager I { get; private set; }

        public QuestDefinition[] quests = new QuestDefinition[0];

        public event Action<QuestDefinition> OnQuestAccepted, OnQuestReadyToTurnIn, OnQuestCompleted;
        public event Action<QuestDefinition, int> OnObjectiveUpdated;
        public event Action<string> OnTrackedQuestChanged;

        QuestSaveData data = new QuestSaveData();
        string path; // vazio = só em memória (testes)

        public int TotalXp => data.xp;
        public string Tracked => data.tracked;

        void Awake() => I = this;
        void OnDestroy() { if (I == this) I = null; }

        public QuestDefinition Def(string id) => quests.FirstOrDefault(q => q && q.questId == id);
        public QuestRecord Record(string id) => data.quests.FirstOrDefault(r => r.questId == id);
        public QuestStatus Status(string id) => Record(id)?.status ?? QuestStatus.NotStarted;

        public bool CanAccept(QuestDefinition q) => q && Status(q.questId) == QuestStatus.NotStarted
            && (string.IsNullOrEmpty(q.prerequisiteQuestId) || Status(q.prerequisiteQuestId) == QuestStatus.Completed);

        public QuestDefinition OfferFrom(string npc) => quests.FirstOrDefault(q => q.giverNpcId == npc && CanAccept(q));
        public QuestDefinition ReadyFor(string npc) => quests.FirstOrDefault(q => q.giverNpcId == npc && Status(q.questId) == QuestStatus.ReadyToTurnIn);

        public bool Accept(string id)
        {
            var q = Def(id);
            if (!CanAccept(q)) return false;
            data.quests.RemoveAll(r => r.questId == id);
            data.quests.Add(new QuestRecord { questId = id, status = QuestStatus.Active, counts = new int[q.objectives.Length] });
            Save();
            OnQuestAccepted?.Invoke(q);
            Track(id);
            return true;
        }

        public void Abandon(string id)
        {
            if (Status(id) != QuestStatus.Active && Status(id) != QuestStatus.ReadyToTurnIn) return;
            data.quests.RemoveAll(r => r.questId == id);
            Save();
            if (data.tracked == id) Track("");
        }

        /// Falta algo deste alvo em alguma missão ativa?
        public bool Needs(ObjectiveType type, string target) => quests.Any(q => Status(q.questId) == QuestStatus.Active
            && q.objectives.Where((o, i) => Matches(o, type, target) && Record(q.questId).counts[i] < o.count).Any());

        static bool Matches(QuestObjective o, ObjectiveType type, string target) =>
            o.type == type && (string.IsNullOrEmpty(o.targetId) || o.targetId == target);

        /// Avança todos os objetivos que combinam. Sem mudança, não grava nem avisa (pode ser chamado todo quadro).
        public void Report(ObjectiveType type, string target, int amount = 1)
        {
            if (amount <= 0) return;
            foreach (var q in quests)
            {
                if (Status(q.questId) != QuestStatus.Active) continue;
                var r = Record(q.questId);
                var changed = new List<int>();
                for (int i = 0; i < q.objectives.Length; i++)
                {
                    if (!Matches(q.objectives[i], type, target) || r.counts[i] >= q.objectives[i].count) continue;
                    r.counts[i] = Mathf.Min(q.objectives[i].count, r.counts[i] + amount);
                    changed.Add(i);
                }
                if (changed.Count == 0) continue;
                bool done = q.objectives.Where((o, i) => r.counts[i] < o.count).Count() == 0;
                if (done) r.status = QuestStatus.ReadyToTurnIn;
                Save();
                foreach (int i in changed) OnObjectiveUpdated?.Invoke(q, i);
                if (done) OnQuestReadyToTurnIn?.Invoke(q);
            }
        }

        public bool TurnIn(string id)
        {
            var q = Def(id);
            if (!q || Status(id) != QuestStatus.ReadyToTurnIn) return false;
            Record(id).status = QuestStatus.Completed;
            data.xp += q.rewards.xp;
            Save();
            OnQuestCompleted?.Invoke(q);
            if (data.tracked == id) Track("");
            return true;
        }

        public void Track(string id)
        {
            data.tracked = id;
            Save();
            OnTrackedQuestChanged?.Invoke(id);
        }

        // ---------- persistência ----------

        public static string PathFor(string slot) => Path.Combine(Application.persistentDataPath, slot + "-regional.json");

        public void Load(string file)
        {
            path = file;
            data = new QuestSaveData();
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                try
                {
                    data = JsonUtility.FromJson<QuestSaveData>(File.ReadAllText(path)) ?? throw new InvalidDataException("arquivo vazio");
                }
                catch (Exception e)
                {
                    // nunca sobrescrever um save que não deu para ler
                    string kept = path + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".ilegivel";
                    File.Move(path, kept);
                    Debug.LogWarning($"[Eldren] Missões regionais ilegíveis, guardadas em {kept}: {e.Message}");
                }
            }
            data.quests ??= new List<QuestRecord>();
            data.quests.RemoveAll(r => r == null || !Def(r.questId));
            // o número de objetivos pode ter mudado desde o save
            foreach (var r in data.quests)
            {
                r.counts ??= new int[0];
                Array.Resize(ref r.counts, Def(r.questId).objectives.Length);
            }
            OnTrackedQuestChanged?.Invoke(data.tracked);
        }

        void Save()
        {
            if (string.IsNullOrEmpty(path)) return;
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(data, true));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
    }
}
