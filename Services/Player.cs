using System;
using System.Collections.Generic;
using System.Linq;
using LootGame.Models;

namespace LootGame.Services;

public class Player
{
    private readonly Database _db;
    private GameState _state;
    private DateTime _sessionStart = DateTime.UtcNow;

    public Player(Database db)
    {
        _db = db;
        _state = db.Load();
        ApplyOfflineEarnings();
    }

    // --- Public properties ---
    public int Gold => _state.Gold;
    public int GoldPerSecond => _state.GoldPerSecond;
    public double SellMultiplier => _state.SellMultiplier;
    public int AutoCollectorLevel => _state.AutoCollectorLevel;
    public int MerchantSkillLevel => _state.MerchantSkillLevel;
    public bool AutoSellCommon => _state.AutoSellCommon;
    public IReadOnlyList<Item> Inventory => _state.Inventory;
    public int ChestsOpened => _state.ChestsOpened;
    public long TotalGoldEarned => _state.TotalGoldEarned;
    public int TotalItemsSold => _state.TotalItemsSold;
    public double TimePlayedSeconds => _state.TimePlayedSeconds + (DateTime.UtcNow - _sessionStart).TotalSeconds;
    
    // Updated return type to match the new CollectionEntry class
    public IReadOnlyDictionary<string, CollectionEntry> Collection => _state.Collection;
    
    public IReadOnlyDictionary<string, DateTime> UnlockedAchievements => _state.UnlockedAchievements;

    // --- Offline earnings ---
    private (int earned, double seconds) _offlineEarnings = (0, 0);
    public (int earned, double seconds) ConsumeOfflineEarnings()
    {
        var result = _offlineEarnings;
        _offlineEarnings = (0, 0);
        return result;
    }

    private void ApplyOfflineEarnings()
    {
        var now = DateTime.UtcNow;
        var secs = (now - _state.LastSeen).TotalSeconds;
        if (secs > 5 && _state.GoldPerSecond > 0)
        {
            int earned = (int)(secs * _state.GoldPerSecond);
            _state.Gold += earned;
            _state.TotalGoldEarned += earned;
            _offlineEarnings = (earned, secs);
        }
        _state.LastTick = now;
        _state.LastSeen = now;
    }

    // --- Core loop ---
    public void UpdatePassiveGold()
    {
        var now = DateTime.UtcNow;
        var secs = (now - _state.LastTick).TotalSeconds;
        if (secs >= 1)
        {
            int earned = (int)(secs * _state.GoldPerSecond);
            _state.Gold += earned;
            _state.TotalGoldEarned += earned;
            _state.LastTick = now;
        }
        _state.LastSeen = now;
    }

    private void Save() => _db.Save(_state);

    // --- Gold / inventory ---
    public bool RemoveGold(int amount)
    {
        UpdatePassiveGold();
        if (_state.Gold >= amount) { _state.Gold -= amount; Save(); return true; }
        return false;
    }

    public void AddItem(Item item)
    {
        if (_state.AutoSellCommon && item.Rarity == Rarity.Common)
        {
            int value = (int)(item.Value * _state.SellMultiplier);
            _state.Gold += value;
            _state.TotalGoldEarned += value;
            _state.TotalItemsSold++;
            RecordCollection(item);
            Save();
            return;
        }
        _state.Inventory.Add(item);
        RecordCollection(item);
        Save();
    }

    // UPDATED: Now uses CollectionEntry class instead of Tuple
    private void RecordCollection(Item item)
    {
        if (_state.Collection.TryGetValue(item.Name, out var existing))
        {
            _state.Collection[item.Name] = new CollectionEntry 
            { 
                Rarity = item.Rarity, 
                FirstFound = existing.FirstFound, 
                Count = existing.Count + 1 
            };
        }
        else
        {
            _state.Collection[item.Name] = new CollectionEntry 
            { 
                Rarity = item.Rarity, 
                FirstFound = DateTime.UtcNow, 
                Count = 1 
            };
        }
    }

    public Item? SellItem(int index)
    {
        UpdatePassiveGold();
        if (index < 0 || index >= _state.Inventory.Count) return null;
        var item = _state.Inventory[index];
        _state.Inventory.RemoveAt(index);
        int value = (int)(item.Value * _state.SellMultiplier);
        _state.Gold += value;
        _state.TotalGoldEarned += value;
        _state.TotalItemsSold++;
        Save();
        return item;
    }

    public int SellAll()
    {
        UpdatePassiveGold();
        int total = (int)(_state.Inventory.Sum(i => i.Value) * _state.SellMultiplier);
        _state.TotalItemsSold += _state.Inventory.Count;
        _state.Inventory.Clear();
        _state.Gold += total;
        _state.TotalGoldEarned += total;
        Save();
        return total;
    }

    // --- Upgrades ---
    public (int cost, int nextGps) GetAutoCollectorInfo()
        => ((int)(50 * Math.Pow(1.5, _state.AutoCollectorLevel)), _state.GoldPerSecond + 1);

    public (int cost, double nextMult) GetMerchantSkillInfo()
        => ((int)(200 * Math.Pow(2.0, _state.MerchantSkillLevel)), Math.Round(_state.SellMultiplier + 0.2, 1));

    public bool BuyAutoCollector()
    {
        UpdatePassiveGold();
        var (cost, _) = GetAutoCollectorInfo();
        if (_state.Gold >= cost)
        {
            _state.Gold -= cost;
            _state.AutoCollectorLevel++;
            _state.GoldPerSecond++;
            Save();
            return true;
        }
        return false;
    }

    public bool BuyMerchantSkill()
    {
        UpdatePassiveGold();
        var (cost, _) = GetMerchantSkillInfo();
        if (_state.Gold >= cost)
        {
            _state.Gold -= cost;
            _state.MerchantSkillLevel++;
            _state.SellMultiplier += 0.2;
            Save();
            return true;
        }
        return false;
    }

    public void SetAutoSellCommon(bool value)
    {
        _state.AutoSellCommon = value;
        Save();
    }

    // --- Chest opening ---
    public Item OpenChest(ChestType chest)
    {
        int cost = ChestTypeData.Costs[chest];
        if (!RemoveGold(cost))
            throw new InvalidOperationException("Not enough gold");

        _state.ChestsOpened++;
        var item = new LootGenerator().GenerateLoot(chest);
        AddItem(item);
        CheckAchievements();
        return item;
    }

    // --- Achievements ---
    public List<string> CheckAchievements()
    {
        var newlyUnlocked = new List<string>();
        void Unlock(string id)
        {
            if (!_state.UnlockedAchievements.ContainsKey(id))
            {
                _state.UnlockedAchievements[id] = DateTime.UtcNow;
                newlyUnlocked.Add(id);
            }
        }

        if (_state.ChestsOpened >= 1) Unlock("first_chest");
        if (_state.ChestsOpened >= 100) Unlock("chestaholic_100");
        if (_state.Collection.Any(c => c.Value.Rarity == Rarity.Rare)) Unlock("first_rare");
        if (_state.Collection.Any(c => c.Value.Rarity == Rarity.Gold)) Unlock("first_gold");
        if (_state.Collection.Any(c => c.Value.Rarity == Rarity.Mythic)) Unlock("first_mythic");
        if (_state.Collection.Any(c => c.Value.Rarity == Rarity.Mysterious)) Unlock("first_mysterious");
        if (_state.Gold >= 10_000) Unlock("hoarder_10k");
        if (_state.Gold >= 100_000) Unlock("hoarder_100k");
        if (_state.TotalGoldEarned >= 1_000_000) Unlock("rich_1m");
        if (_state.Collection.Count >= 10) Unlock("collector_10");

        if (newlyUnlocked.Count > 0) Save();
        return newlyUnlocked;
    }
}
