using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Junta estado do jogador, missões e salvamento. As regras ficam em QuestLog e Inventory.
[DefaultExecutionOrder(-50)]
public class Game : MonoBehaviour
{
    public static Game I { get; private set; }

    public QuestDef[] quests;
    public ItemDef[] items;
    public PlayerController player;
    public GameHud hud;

    public QuestLog Quests { get; private set; }
    public Inventory Bag { get; private set; }
    public List<string> Discovered { get; private set; }
    public LocationAnchor[] Anchors { get; private set; }
    public Health PlayerHealth { get; private set; }

    string slot = "save";
    public string Slot => slot; // as missões regionais gravam ao lado deste save
    Vector3 start, safePosition;
    float nextTick;
    bool dead;

    void Awake()
    {
        I = this;
        Anchors = FindObjectsByType<LocationAnchor>();
        PlayerHealth = player.GetComponent<Health>();
        PlayerHealth.Died += OnPlayerDied;
        start = player.transform.position;
    }

    float baseHealth;
    string rune = "", ring = "";

    void Start()
    {
        baseHealth = PlayerHealth.max; // já com o valor da classe (PlayerStats.Awake)
        Load(slot);
    }

    /// O item equipado naquele espaço, ou null. Só vale enquanto estiver na bolsa.
    public ItemDef Equipped(ItemDef.Slot s)
    {
        var id = s == ItemDef.Slot.Runa ? rune : ring;
        return items.FirstOrDefault(i => i.id == id && i.slot == s && Bag.Count(id) > 0);
    }

    public float Bonus(System.Func<ItemDef, float> stat) =>
        Bag == null ? 0 : new[] { Equipped(ItemDef.Slot.Runa), Equipped(ItemDef.Slot.Anel) }.Sum(i => i ? stat(i) : 0);

    /// Equipa o item no espaço dele; se já estiver equipado, tira.
    public void ToggleEquip(ItemDef item)
    {
        if (!item || item.slot == ItemDef.Slot.Nenhum || Bag.Count(item.id) <= 0) return;
        var next = Equipped(item.slot) == item ? "" : item.id;
        if (item.slot == ItemDef.Slot.Runa) rune = next;
        else ring = next;
        ApplyGear();
        Save();
    }

    void ApplyGear()
    {
        PlayerHealth.max = baseHealth + Bonus(i => i.health);
        if (PlayerHealth.Current > PlayerHealth.max) PlayerHealth.Restore(PlayerHealth.max);
    }

    public void Load(string saveSlot)
    {
        slot = saveSlot;
        var d = SaveSystem.Load(slot);
        Bag = new Inventory(d.items, d.coins);
        rune = d.rune ?? "";
        ring = d.ring ?? "";
        ApplyGear(); // antes de restaurar a vida, senão o bônus se perde
        Discovered = d.discovered ?? new List<string>();
        Quests = new QuestLog(quests, d.quests, Bag.Count);
        Quests.Started += q => hud.Toast("Nova missão: " + q.title);
        Quests.Completed += OnQuestCompleted;
        Quests.Refresh();
        safePosition = d.hasPosition ? d.position : start;
        player.Teleport(safePosition);
        PlayerHealth.Restore(d.health > 0 ? d.health : PlayerHealth.max);
    }

    public void Save()
    {
        SaveSystem.Write(slot, new SaveData
        {
            hasPosition = true, position = safePosition, health = PlayerHealth.Current, coins = Bag.Coins,
            items = Bag.Items, quests = Quests.Progress, discovered = Discovered, rune = rune, ring = ring,
        });
    }

    public void NewGame()
    {
        SaveSystem.Delete(slot);
        Load(slot);
    }

    void OnApplicationQuit()
    {
        if (Quests != null) Save();
    }

    void Update()
    {
        if (Time.time < nextTick) return;
        nextTick = Time.time + 0.5f;
        var p = player.transform.position;
        foreach (var a in Anchors)
            if (!Discovered.Contains(a.id) && Flat(a.transform.position - p) < a.radius * 0.6f) Discover(a.id);
        bool threatened = Enemy.All.Any(e => e.Hunting);
        if (!threatened && player.Grounded) safePosition = p;
        if (InSafeZone(p)) PlayerHealth.Restore(Mathf.Min(PlayerHealth.max, PlayerHealth.Current + 4));
    }

    static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

    public bool InSafeZone(Vector3 p) => Anchors.Any(a => a.safeZone && Flat(a.transform.position - p) < a.radius);

    public string ItemName(string id) => items.FirstOrDefault(i => i.id == id)?.displayName ?? id;

    public void Discover(string id)
    {
        var a = Anchors.FirstOrDefault(x => x.id == id);
        if (!a || Discovered.Contains(id)) return;
        Discovered.Add(id);
        hud.Toast("No mapa: " + a.displayName);
    }

    public void Give(string item, int amount)
    {
        Bag.Add(item, amount);
        hud.Toast($"+{amount} {ItemName(item)}");
        Quests.Raise("item:" + item, amount);
        Quests.Refresh();
    }

    /// Entrega ao NPC tudo que as missões ativas pedem e que o jogador já tem.
    public void DeliverTo(string npc)
    {
        foreach (var o in Quests.Pending.Where(o => o.npc == npc && Quests.CanDeliver(o)).ToList())
            if (Bag.Remove(o.key.Substring(8), o.count)) Quests.Raise(o.key, o.count);
    }

    void OnQuestCompleted(QuestDef q)
    {
        Bag.Coins += q.coins;
        hud.Toast($"Missão concluída: {q.title}" + (q.coins > 0 ? $"  (+{q.coins} moedas)" : ""));
        if (!string.IsNullOrEmpty(q.revealsLocation)) Discover(q.revealsLocation);
        savePending = true;
    }

    bool savePending;

    void LateUpdate()
    {
        if (savePending) { savePending = false; Save(); } // depois que toda a cadeia de missões assentou
        if (!dead) return;
        dead = false;
        player.Teleport(start);
        safePosition = start;
        PlayerHealth.Restore(PlayerHealth.max);
        hud.Toast("Você foi levado de volta a Valebruma. Nada foi perdido.");
    }

    void OnPlayerDied() => dead = true;
}
