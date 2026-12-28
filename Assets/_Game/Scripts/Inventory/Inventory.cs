using System;
using System.Collections.Generic;
using System.Linq;

[Serializable]
public class ItemStack
{
    public string id;
    public int count;
}

public class Inventory
{
    public readonly List<ItemStack> Items;
    public int Coins;

    public Inventory(List<ItemStack> items, int coins)
    {
        Items = (items ?? new List<ItemStack>()).Where(i => i != null && !string.IsNullOrEmpty(i.id) && i.count > 0).ToList();
        Coins = Math.Max(0, coins);
    }

    public int Count(string id) => Items.FirstOrDefault(i => i.id == id)?.count ?? 0;

    public void Add(string id, int amount)
    {
        if (amount <= 0) return;
        var s = Items.FirstOrDefault(i => i.id == id);
        if (s == null) Items.Add(new ItemStack { id = id, count = amount });
        else s.count += amount;
    }

    public bool Remove(string id, int amount)
    {
        var s = Items.FirstOrDefault(i => i.id == id);
        if (amount <= 0 || s == null || s.count < amount) return false;
        s.count -= amount;
        if (s.count == 0) Items.Remove(s);
        return true;
    }
}
