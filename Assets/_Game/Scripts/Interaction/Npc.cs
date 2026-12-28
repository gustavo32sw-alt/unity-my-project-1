using UnityEngine;

public class Npc : Interactable
{
    public DialogueDef dialogue;

    public override string Verb => "Falar com";
    public override bool Serves(Objective o) => o.key == "talk:" + dialogue.npc || (o.npc == dialogue.npc && Game.I.Quests.CanDeliver(o));

    public override void Interact()
    {
        var look = Game.I.player.transform.position - transform.position;
        look.y = 0;
        if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
        // a fala é a do momento em que a conversa começa; entregar pode mudar a missão
        Game.I.hud.Talk(dialogue.displayName, dialogue.LinesFor(Game.I.Quests));
        Game.I.DeliverTo(dialogue.npc);
        Game.I.Quests.Raise("talk:" + dialogue.npc);
    }
}
