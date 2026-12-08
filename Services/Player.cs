using System.Collections.Generic;
using System.Linq;
using LootGame.Models;

namespace LootGame.Services;

public class Player
{
    public int Gold { get; private set; } = 100;
    public List<Item> Inventory { get; } = new List<Item>();

    public bool RemoveGold(int amount)
    {
        if (Gold >= amount)
        {
            Gold -= amount;
            return true;
        }
        return false;
    }

    public void AddGold(int amount) => Gold += amount;
    public void AddItem(Item item) => Inventory.Add(item);

    public Item? SellItem(int index)
    {
        if (index >= 0 && index < Inventory.Count)
        {
            Item item = Inventory[index];
            Inventory.RemoveAt(index);
            AddGold(item.Value);
            return item;
        }
        return null;
    }

    public int SellAll()
    {
        int totalGold = Inventory.Sum(i => i.Value);
        Inventory.Clear();
        AddGold(totalGold);
        return totalGold;
    }
}
