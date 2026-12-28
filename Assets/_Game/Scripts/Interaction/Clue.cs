using UnityEngine;

public class Clue : Interactable
{
    public string clue;
    [TextArea] public string[] lines;

    public override string Verb => "Examinar";
    public override bool Serves(Objective o) => o.key == "clue:" + clue;

    public override void Interact()
    {
        Game.I.hud.Talk(label, lines);
        Game.I.Quests.Raise("clue:" + clue);
    }
}
