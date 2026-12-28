using System;
using UnityEngine;

public enum QuestState { Locked, Available, Active, ReadyToTurnIn, Completed }

[Serializable]
public class Objective
{
    public string text;
    [Tooltip("talk:<npc>, item:<item>, deliver:<item>, reach:<zona>, clue:<pista>, kill, train")]
    public string key;
    public int count = 1;
    [Tooltip("Só para deliver: quem recebe")]
    public string npc;
}

[CreateAssetMenu(menuName = "Eldren/Missão")]
public class QuestDef : ScriptableObject
{
    public string id, title;
    [TextArea] public string description;
    public string requires;
    [Tooltip("Basta cumprir um dos objetivos")]
    public bool anyObjective;
    public Objective[] objectives;
    public int coins;
    [Tooltip("ID do LocationAnchor revelado no mapa ao concluir")]
    public string revealsLocation;
}
