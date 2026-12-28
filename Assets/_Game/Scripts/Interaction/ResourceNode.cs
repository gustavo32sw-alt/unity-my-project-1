public class ResourceNode : Interactable
{
    public string item;
    public int amount = 1;
    public float respawnSeconds = 120;
    bool taken;

    public override bool Available => !taken;
    public override string Verb => "Coletar";
    public override bool Serves(Objective o) => !taken && (o.key == "item:" + item || (o.key == "deliver:" + item && !Game.I.Quests.CanDeliver(o)));

    public override void Interact()
    {
        taken = true;
        Show(false);
        Invoke(nameof(Regrow), respawnSeconds);
        Game.I.Give(item, amount);
    }

    void Regrow()
    {
        taken = false;
        Show(true);
    }
}
