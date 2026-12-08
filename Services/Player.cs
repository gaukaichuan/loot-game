using System;
using System.Collections.Generic;
using System.Linq;
using LootGame.Models;

namespace LootGame.Services;

public class Player
{
    public int Gold { get; private set; } = 100;
    public List<Item> Inventory { get; } = new List<Item>();

    public int GoldPerSecond { get; private set; } = 1;
    public double SellMultiplier { get; private set; } = 1.0;
    public DateTime LastTick { get; set; } = DateTime.UtcNow;

    public int AutoCollectorLevel { get; private set; } = 0;
    public int MerchantSkillLevel { get; private set; } = 0;

    public void UpdatePassiveGold()
    {
        var now = DateTime.UtcNow;
        var secs = (now - LastTick).TotalSeconds;
        if (secs >= 1)
        {
            Gold += (int)(secs * GoldPerSecond);
            LastTick = now;
        }
    }

    public bool RemoveGold(int amount)
    {
        UpdatePassiveGold();
        if (Gold >= amount) { Gold -= amount; return true; }
        return false;
    }

    public void AddGold(int amount) => Gold += amount;
    public void AddItem(Item item) => Inventory.Add(item);

    public Item? SellItem(int index)
    {
        UpdatePassiveGold();
        if (index >= 0 && index < Inventory.Count)
        {
            var item = Inventory[index];
            Inventory.RemoveAt(index);
            AddGold((int)(item.Value * SellMultiplier));
            return item;
        }
        return null;
    }

    public int SellAll()
    {
        UpdatePassiveGold();
        int total = (int)(Inventory.Sum(i => i.Value) * SellMultiplier);
        Inventory.Clear();
        AddGold(total);
        return total;
    }

    public (int cost, int nextGps) GetAutoCollectorInfo()
        => ((int)(50 * Math.Pow(1.5, AutoCollectorLevel)), GoldPerSecond + 1);

    public (int cost, double nextMult) GetMerchantSkillInfo()
        => ((int)(200 * Math.Pow(2.0, MerchantSkillLevel)), Math.Round(SellMultiplier + 0.2, 1));

    public bool BuyAutoCollector()
    {
        UpdatePassiveGold();
        var (cost, _) = GetAutoCollectorInfo();
        if (Gold >= cost) { Gold -= cost; AutoCollectorLevel++; GoldPerSecond++; return true; }
        return false;
    }

    public bool BuyMerchantSkill()
    {
        UpdatePassiveGold();
        var (cost, _) = GetMerchantSkillInfo();
        if (Gold >= cost) { Gold -= cost; MerchantSkillLevel++; SellMultiplier += 0.2; return true; }
        return false;
    }
}
