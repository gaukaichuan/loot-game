using System;
using System.Collections.Generic;
using System.Linq;
using LootGame.Models;

namespace LootGame.Services
{
    public class Player
    {
        private readonly Database _db;
        private readonly LootGenerator _generator;
        private GameState _state;
        private DateTime _sessionStart = DateTime.UtcNow;
        private readonly Random _eventRandom = new Random();

        public Player(Database db, LootGenerator generator)
        {
            _db = db; _generator = generator; _state = db.Load(); ApplyOfflineEarnings();
        }

        public int Gold => _state.Gold;
        public int AutoOpenLevel => _state.AutoOpenLevel;
        public bool IsAutoOpenEnabled => _state.IsAutoOpenEnabled;
        public LocationId AutoOpenLocation => _state.AutoOpenLocation;
        public string ActiveEvent => _state.ActiveEvent;
        public DateTime EventEndTime => _state.EventEndTime;
        public LocationId CurrentLocation => _state.CurrentLocation;
        public List<LocationId> UnlockedLocations => _state.UnlockedLocations;
        public bool AutoSellCommon => _state.AutoSellCommon;
        public IReadOnlyList<Item> Inventory => _state.Inventory;
        public Dictionary<string, Item> EquippedItems => _state.EquippedItems;
        public int SerialHunterLevel => _state.SerialHunterLevel;
        public int ChestsOpened => _state.ChestsOpened;
        public long TotalGoldEarned => _state.TotalGoldEarned;
        public int TotalItemsSold => _state.TotalItemsSold;
        public double TimePlayedSeconds => _state.TimePlayedSeconds + (DateTime.UtcNow - _sessionStart).TotalSeconds;
        public IReadOnlyDictionary<string, CollectionEntry> Collection => _state.Collection;
        public IReadOnlyDictionary<string, DateTime> UnlockedAchievements => _state.UnlockedAchievements;

        // --- NEW: Rarity Bonus Calculator ---
        private (int gps, double sell) GetRarityBonus(Rarity r)
        {
            return r switch
            {
                Rarity.Common => (2, 0),
                Rarity.Uncommon => (10, 0),
                Rarity.Rare => (50, 0.02),
                Rarity.Epic => (250, 0.05),
                Rarity.Legendary => (1000, 0.15),
                Rarity.Mythic => (5000, 0.50),
                _ => (0, 0)
            };
        }

        private double GetTotalSerialGpsBonus() { double b = 0; foreach (var i in _state.EquippedItems.Values) { if (i.IsSerial) b += i.PassiveGpsBonus; } return b; }
        private double GetTotalSerialSellBonus() { double b = 0; foreach (var i in _state.EquippedItems.Values) { if (i.IsSerial) b += i.PassiveSellBonus; } return b; }

        public int GoldPerSecond
        {
            get
            {
                int b = _state.GoldPerSecond;
                // Base slot bonuses
                if (_state.EquippedItems.ContainsKey("Armor")) b += 5;
                if (_state.EquippedItems.ContainsKey("Artifact")) b = (int)(b * 1.10);
                
                // NEW: Add Rarity Bonuses for ALL equipped items
                foreach (var item in _state.EquippedItems.Values) {
                    var (gps, _) = GetRarityBonus(item.Rarity);
                    b += gps;
                }
                
                // Add Serial Item Bonuses
                b += (int)GetTotalSerialGpsBonus();
                return b;
            }
        }

        public double SellMultiplier
        {
            get
            {
                double b = _state.SellMultiplier;
                // Base slot bonuses
                if (_state.EquippedItems.ContainsKey("Weapon")) b += 0.5;
                
                // NEW: Add Rarity Bonuses for ALL equipped items
                foreach (var item in _state.EquippedItems.Values) {
                    var (_, sell) = GetRarityBonus(item.Rarity);
                    b += sell;
                }
                
                // Add Serial Item Bonuses
                b += GetTotalSerialSellBonus();
                return b;
            }
        }

        private (int earned, double seconds) _offlineEarnings = (0, 0);
        public (int earned, double seconds) ConsumeOfflineEarnings() { var r = _offlineEarnings; _offlineEarnings = (0, 0); return r; }

        private void ApplyOfflineEarnings()
        {
            var now = DateTime.UtcNow;
            var secs = Math.Min((now - _state.LastSeen).TotalSeconds, 28800);
            if (secs > 5 && _state.GoldPerSecond > 0)
            {
                int earned = (int)(secs * _state.GoldPerSecond);
                _state.Gold += earned; _state.TotalGoldEarned += earned;
                _offlineEarnings = (earned, secs);
            }
            _state.LastTick = now; _state.LastSeen = now;
        }

        public void UpdatePassiveGold()
        {
            CheckAndTriggerEvents();
            var now = DateTime.UtcNow;
            var secs = (now - _state.LastTick).TotalSeconds;
            if (secs >= 1)
            {
                int gps = GoldPerSecond;
                if (_state.ActiveEvent == "Bonanza") gps *= 3;
                int earned = (int)(secs * gps);
                _state.Gold += earned; _state.TotalGoldEarned += earned;
                _state.LastTick = now;
            }
            _state.LastSeen = now;
        }

        private void Save() => _db.Save(_state);

        public bool CanUnlock(LocationId locId) { var loc = Locations.All.First(l => l.Id == locId); return !_state.UnlockedLocations.Contains(locId) && _state.Gold >= loc.UnlockCost; }
        public bool UnlockLocation(LocationId locId) { UpdatePassiveGold(); if (!CanUnlock(locId)) return false; var loc = Locations.All.First(l => l.Id == locId); _state.Gold -= loc.UnlockCost; _state.UnlockedLocations.Add(locId); _state.CurrentLocation = locId; Save(); return true; }
        public void SetCurrentLocation(LocationId locId) { if (_state.UnlockedLocations.Contains(locId)) { _state.CurrentLocation = locId; Save(); } }

        public Item OpenChest() { int cost = 50; UpdatePassiveGold(); if (_state.Gold < cost) throw new InvalidOperationException("Not enough gold"); _state.Gold -= cost; _state.ChestsOpened++; var item = _generator.GenerateLoot(_state.CurrentLocation, _state.SerialHunterLevel); AddItem(item); CheckAchievements(); return item; }

        public void ProcessAutoOpen(LootGenerator generator)
        {
            if (_state.AutoOpenLevel <= 0 || !_state.IsAutoOpenEnabled) return;
            var now = DateTime.UtcNow;
            int interval = Math.Max(1, 5 - (_state.AutoOpenLevel - 1));
            if (_state.EquippedItems.ContainsKey("Accessory")) interval = Math.Max(1, interval - 1);
            if ((now - _state.LastAutoOpen).TotalSeconds >= interval)
            {
                bool isFree = _state.ActiveEvent == "Lucky";
                int cost = isFree ? 0 : 50;
                if (_state.Gold >= cost)
                {
                    _state.Gold -= cost; _state.ChestsOpened++;
                    var item = generator.GenerateLoot(_state.CurrentLocation, _state.SerialHunterLevel);
                    if (_state.ActiveEvent == "Frenzy") item.Value *= 2;
                    AddItem(item); CheckAchievements();
                }
                _state.LastAutoOpen = now; Save();
            }
        }

        public void AddItem(Item item)
        {
            if (_state.AutoSellCommon && item.Rarity == Rarity.Common && !item.IsSerial)
            {
                int value = (int)(item.Value * SellMultiplier);
                _state.Gold += value; _state.TotalGoldEarned += value; _state.TotalItemsSold++;
                RecordCollection(item); Save(); return;
            }
            _state.Inventory.Add(item); RecordCollection(item); Save();
        }

        private void RecordCollection(Item item)
        {
            if (_state.Collection.TryGetValue(item.Name, out var existing))
                _state.Collection[item.Name] = new CollectionEntry { Rarity = item.Rarity, FirstFound = existing.FirstFound, Count = existing.Count + 1 };
            else
                _state.Collection[item.Name] = new CollectionEntry { Rarity = item.Rarity, FirstFound = DateTime.UtcNow, Count = 1 };
        }

        public Item? EquipItem(int index)
        {
            UpdatePassiveGold();
            if (index < 0 || index >= _state.Inventory.Count) return null;
            var item = _state.Inventory[index];
            if (item.Slot == "None") return null;
            if (_state.EquippedItems.ContainsKey(item.Slot)) _state.Inventory.Add(_state.EquippedItems[item.Slot]);
            _state.EquippedItems[item.Slot] = item; _state.Inventory.RemoveAt(index); Save();
            return item;
        }

        public Item? UnequipItem(string slot)
        {
            UpdatePassiveGold();
            if (!_state.EquippedItems.ContainsKey(slot)) return null;
            var item = _state.EquippedItems[slot]; _state.Inventory.Add(item); _state.EquippedItems.Remove(slot); Save();
            return item;
        }

        public Item? SellItem(int index)
        {
            UpdatePassiveGold();
            if (index < 0 || index >= _state.Inventory.Count) return null;
            var item = _state.Inventory[index]; _state.Inventory.RemoveAt(index);
            int value = (int)(item.Value * SellMultiplier);
            _state.Gold += value; _state.TotalGoldEarned += value; _state.TotalItemsSold++; Save();
            return item;
        }

        public int SellAll()
        {
            UpdatePassiveGold();
            int total = (int)(_state.Inventory.Sum(i => i.Value) * SellMultiplier);
            _state.TotalItemsSold += _state.Inventory.Count; _state.Inventory.Clear();
            _state.Gold += total; _state.TotalGoldEarned += total; Save();
            return total;
        }

        public (int cost, int nextGps) GetAutoCollectorInfo() => ((int)(50 * Math.Pow(1.5, _state.AutoCollectorLevel)), _state.GoldPerSecond + 1);
        public (int cost, double nextMult) GetMerchantSkillInfo() => ((int)(200 * Math.Pow(2.0, _state.MerchantSkillLevel)), Math.Round(SellMultiplier + 0.2, 1));
        public (int cost, int nextInterval) GetAutoOpenInfo() { if (_state.AutoOpenLevel == 0) return (500, 5); return ((int)(500 * Math.Pow(1.8, _state.AutoOpenLevel)), Math.Max(1, 5 - _state.AutoOpenLevel)); }
        public (int cost, double nextChance) GetSerialHunterInfo()
        {
            int cost = (int)(10000 * Math.Pow(2.5, _state.SerialHunterLevel));
            double nextChance = 0.000001 + ((_state.SerialHunterLevel + 1) * 0.05);
            return (cost, nextChance);
        }

        public bool BuyAutoCollector() { UpdatePassiveGold(); var (cost, _) = GetAutoCollectorInfo(); if (_state.Gold >= cost) { _state.Gold -= cost; _state.AutoCollectorLevel++; _state.GoldPerSecond++; Save(); return true; } return false; }
        public bool BuyMerchantSkill() { UpdatePassiveGold(); var (cost, _) = GetMerchantSkillInfo(); if (_state.Gold >= cost) { _state.Gold -= cost; _state.MerchantSkillLevel++; _state.SellMultiplier += 0.2; Save(); return true; } return false; }
        public bool BuyAutoOpen() { UpdatePassiveGold(); var (cost, _) = GetAutoOpenInfo(); if (_state.Gold >= cost) { _state.Gold -= cost; _state.AutoOpenLevel++; _state.LastAutoOpen = DateTime.UtcNow; Save(); return true; } return false; }
        public bool BuySerialHunter() { UpdatePassiveGold(); var (cost, _) = GetSerialHunterInfo(); if (_state.Gold >= cost) { _state.Gold -= cost; _state.SerialHunterLevel++; Save(); return true; } return false; }

        public void SetAutoSellCommon(bool value) { _state.AutoSellCommon = value; Save(); }
        public void SetAutoOpenEnabled(bool enabled) { _state.IsAutoOpenEnabled = enabled; Save(); }

        public void CheckAndTriggerEvents()
        {
            var now = DateTime.UtcNow;
            if (!string.IsNullOrEmpty(_state.ActiveEvent) && now > _state.EventEndTime) { _state.ActiveEvent = string.Empty; Save(); }
            if (string.IsNullOrEmpty(_state.ActiveEvent) && (now - _state.LastEventCheck).TotalSeconds > 60)
            {
                _state.LastEventCheck = now;
                if (_eventRandom.Next(100) < 15)
                {
                    int t = _eventRandom.Next(3);
                    _state.ActiveEvent = t switch { 0 => "Frenzy", 1 => "Lucky", 2 => "Bonanza", _ => "" };
                    _state.EventEndTime = _state.ActiveEvent switch { "Frenzy" => now.AddSeconds(30), "Lucky" => now.AddSeconds(45), "Bonanza" => now.AddSeconds(45), _ => now };
                    Save();
                }
            }
        }

        public List<string> CheckAchievements()
        {
            var newlyUnlocked = new List<string>();
            void Unlock(string id) { if (!_state.UnlockedAchievements.ContainsKey(id)) { _state.UnlockedAchievements[id] = DateTime.UtcNow; newlyUnlocked.Add(id); } }
            if (_state.ChestsOpened >= 1) Unlock("first_chest"); if (_state.ChestsOpened >= 100) Unlock("chestaholic_100");
            if (_state.Collection.Any(c => c.Value.Rarity == Rarity.Rare)) Unlock("first_rare"); if (_state.Collection.Any(c => c.Value.Rarity == Rarity.Epic)) Unlock("first_epic");
            if (_state.Collection.Any(c => c.Value.Rarity == Rarity.Legendary)) Unlock("first_legendary"); if (_state.Collection.Any(c => c.Value.Rarity == Rarity.Mythic)) Unlock("first_mythic");
            if (_state.Gold >= 10000) Unlock("hoarder_10k"); if (_state.Gold >= 1000000) Unlock("unlock_cave");
            if (newlyUnlocked.Count > 0) Save(); return newlyUnlocked;
        }
    }
}
