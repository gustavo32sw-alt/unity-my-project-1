using UnityEngine;

/// Objeto único que só pode ser pego durante a sua missão.
public class QuestItem : Interactable
{
    public string item, quest;
    bool shown = true;
    Vector3 scale;

    void Awake() => scale = transform.localScale;

    QuestState State => Game.I.Quests.State(quest);
    public override bool Available => shown && (State == QuestState.Active || State == QuestState.ReadyToTurnIn);
    public override string Verb => "Pegar";
    public override bool Serves(Objective o) => shown && o.key == "item:" + item;

    void Update()
    {
        bool show = State != QuestState.Completed && Game.I.Bag.Count(item) == 0;
        if (show != shown) Show(shown = show);
        transform.localScale = scale * (1 + 0.06f * Mathf.Sin(Time.time * 2.5f));
    }

    public override void Interact() => Game.I.Give(item, 1);
}
