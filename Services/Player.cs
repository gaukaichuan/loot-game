using System;
using System.Collections.Generic;
using System.Linq;
using LootGame.Models;

namespace LootGame.Services;

public class Player
{
    // --- Core Stats ---
    public int Gold { get; private set; } = 100;
    public List<Item> Inventory { get; } = new List<Item>();
    
    // --- Upgrade Stats ---
    public int GoldPerSecond { get; private set; } = 1;
    public double SellMultiplier { get; private set; } = 1.0;
    public DateTime LastTick { get; set; } = DateTime.UtcNow;

    // --- Upgrade Levels (for calculating cost) ---
    public int AutoCollectorLevel { get; private set; } = 0;
    public int MerchantSkillLevel { get; private set; } = 0;

    // --- Core Logic ---

    // Call this before ANY transaction to ensure gold is up to date
    public void UpdatePassiveGold()
    {
        var now = DateTime.UtcNow;
        var secondsPassed = (now - LastTick).TotalSeconds;
        
        if (secondsPassed >= 1)
        {
            int earned = (int)(secondsPassed * GoldPerSecond);
            Gold += earned;
            LastTick = now;
        }
    }

    public bool RemoveGold(int amount)
    {
        UpdatePassiveGold(); // Always check time before spending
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
        UpdatePassiveGold();
        if (index >= 0 && index < Inventory.Count)
        {
            Item item = Inventory[index];
            Inventory.RemoveAt(index);
            // Apply multiplier here!
            int finalValue = (int)(item.Value * SellMultiplier);
            AddGold(finalValue);
            return item;
        }
        return null;
    }

    public int SellAll()
    {
        UpdatePassiveGold();
        // Apply multiplier to total sum
        int totalGold = (int)(Inventory.Sum(i => i.Value) * SellMultiplier);
        Inventory.Clear();
        AddGold(totalGold);
        return totalGold;
    }

    // --- Upgrade Logic ---

    public (int cost, int nextGps) GetAutoCollectorInfo()
    {
        // Cost formula: 50 * (1.5 ^ level)
        int cost = (int)(50 * Math.Pow(1.5, AutoCollectorLevel));
        return (cost, GoldPerSecond + 1);
    }

    public (int cost, double nextMult) GetMerchantSkillInfo()
    {
        // Cost formula: 200 * (2.0 ^ level)
        int cost = (int)(200 * Math.Pow(2.0, MerchantSkillLevel));
        return (cost, Math.Round(SellMultiplier + 0.2, 1));
    }

    public bool BuyAutoCollector()
    {
        UpdatePassiveGold();
        var (cost, _) = GetAutoCollectorInfo();
        if (Gold >= cost)
        {
            Gold -= cost;
            AutoCollectorLevel++;
            GoldPerSecond++;
            return true;
        }
        return false;
    }

    public bool BuyMerchantSkill()
    {
        UpdatePassiveGold();
        var (cost, _) = GetMerchantSkillInfo();
        if (Gold >= cost)
        {
            Gold -= cost;
            MerchantSkillLevel++;
            SellMultiplier += 0.2; // Increase sell price by 20%
            return true;
        }
        return false;
    }
}
