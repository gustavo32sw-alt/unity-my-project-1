using System;
using System.Collections.Generic;
using System.Linq;

[Serializable]
public class QuestProgress
{
    public string id;
    public QuestState state;
    public int[] counts;
}

/// Regras de missão sem dependência de cena, para poderem ir para um servidor depois.
public class QuestLog
{
    public readonly QuestDef[] Defs;
    public readonly List<QuestProgress> Progress;
    public event Action<QuestDef> Completed, Started;
    readonly Func<string, int> itemCount;

    public QuestLog(QuestDef[] defs, List<QuestProgress> saved, Func<string, int> itemCount)
    {
        Defs = defs;
        this.itemCount = itemCount;
        // o save pode ser de uma versão com outras missões ou outro número de objetivos
        Progress = defs.Select(d =>
        {
            var p = saved?.FirstOrDefault(s => s != null && s.id == d.id) ?? new QuestProgress { id = d.id };
            var counts = p.counts ?? new int[0];
            Array.Resize(ref counts, d.objectives.Length);
            p.counts = counts;
            return p;
        }).ToList();
    }

    public QuestDef Def(string id) => Defs.FirstOrDefault(d => d.id == id);
    public QuestProgress Get(string id) => Progress.FirstOrDefault(p => p.id == id);
    public QuestState State(string id) => Get(id)?.state ?? QuestState.Locked;
    static bool Running(QuestProgress p) => p.state == QuestState.Active || p.state == QuestState.ReadyToTurnIn;

    public IEnumerable<(QuestDef def, QuestProgress progress)> Current =>
        Defs.Select(d => (d, Get(d.id))).Where(x => Running(x.Item2));

    public IEnumerable<Objective> Pending =>
        Current.SelectMany(q => q.def.objectives.Where((o, i) => q.progress.counts[i] < o.count));

    public void Raise(string key, int amount = 1)
    {
        bool changed = false;
        foreach (var (def, p) in Current.ToList())
            for (int i = 0; i < def.objectives.Length; i++)
            {
                var o = def.objectives[i];
                if (o.key != key || p.counts[i] >= o.count) continue;
                p.counts[i] = Math.Min(o.count, p.counts[i] + amount);
                changed = true;
            }
        if (changed) Refresh();
    }

    public void Refresh()
    {
        bool again = true;
        while (again)
        {
            again = false;
            foreach (var def in Defs)
            {
                var p = Get(def.id);
                if (p.state == QuestState.Locked && (string.IsNullOrEmpty(def.requires) || State(def.requires) == QuestState.Completed))
                    p.state = QuestState.Available;
                if (p.state == QuestState.Available) // no Capítulo I a linha principal começa sozinha
                {
                    p.state = QuestState.Active;
                    Started?.Invoke(def);
                }
                if (!Running(p)) continue;

                bool Done(int i) => p.counts[i] >= def.objectives[i].count;
                var all = Enumerable.Range(0, def.objectives.Length);
                if (def.anyObjective ? all.Any(Done) : all.All(Done))
                {
                    p.state = QuestState.Completed;
                    Completed?.Invoke(def);
                    again = true;
                    continue;
                }
                p.state = all.Any(i => !Done(i) && CanDeliver(def.objectives[i])) ? QuestState.ReadyToTurnIn : QuestState.Active;
            }
        }
    }

    public bool CanDeliver(Objective o) =>
        o.key.StartsWith("deliver:") && itemCount(o.key.Substring(8)) >= o.count;
}
