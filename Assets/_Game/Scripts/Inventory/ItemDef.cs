using System.Linq;
using UnityEngine;

[CreateAssetMenu(menuName = "Eldren/Item")]
public class ItemDef : ScriptableObject
{
    public string id, displayName;
    [TextArea] public string description;
    public enum Slot { Nenhum, Runa, Anel }

    public Slot slot; // runa ou anel: pode ser equipado, um de cada
    public float attack, health, mana, speed;
    public Sprite icon;

    public string Bonuses => string.Join("\n", new[] { (attack, "ataque"), (health, "vida"), (mana, "mana"), (speed, "m/s de velocidade") }
        .Where(b => b.Item1 != 0).Select(b => $"+{b.Item1:0.#} {b.Item2}"));
}
