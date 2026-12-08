using System.Collections.Generic;
using System.Linq;
using LootGame.Models;

namespace LootGame.Services;

public class Player
{
    public int Gold { get; private set; } = 100; // Starting gold
    public List<Item> Inventory { get; } = new List<Item>();

    public void AddGold(int amount) => Gold += amount;

    public bool RemoveGold(int amount)
    {
        if (Gold >= amount)
        {
            Gold -= amount;
            return true;
        }
        return false;
    }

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

    public (int count, int totalGold) SellAll()
    {
        int totalGold = Inventory.Sum(i => i.Value);
        int count = Inventory.Count;
        Inventory.Clear();
        AddGold(totalGold);
        return (count, totalGold);
    }
}
