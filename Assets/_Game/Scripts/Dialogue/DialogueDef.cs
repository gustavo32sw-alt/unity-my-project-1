using System;
using System.Linq;
using UnityEngine;

[Serializable]
public class DialogueEntry
{
    public string quest;
    public QuestState state;
    [TextArea] public string[] lines;
}

/// As entradas são lidas de cima para baixo; vale a primeira cuja missão está no estado indicado.
[CreateAssetMenu(menuName = "Eldren/Diálogo")]
public class DialogueDef : ScriptableObject
{
    public string npc, displayName;
    public DialogueEntry[] entries;
    [TextArea] public string[] fallback;

    public string[] LinesFor(QuestLog log)
    {
        var e = entries.FirstOrDefault(x => log.State(x.quest) == x.state);
        return e != null ? e.lines : fallback;
    }
}
