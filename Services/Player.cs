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
        private readonly Random _random = new Random();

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
        public List<string> AutoSellRarities => _state.AutoSellRarities;
        public List<string> ObtainedSerialNumbers => _state.ObtainedSerialNumbers;
        public IReadOnlyList<Item> Inventory => _state.Inventory;
        public Dictionary<string, Item> EquippedItems => _state.EquippedItems;
        public int SerialHunterLevel => _state.SerialHunterLevel;
        public int ChestsOpened => _state.ChestsOpened;
        public long TotalGoldEarned => _state.TotalGoldEarned;
        public int TotalItemsSold => _state.TotalItemsSold;
        public double TimePlayedSeconds => _state.TimePlayedSeconds + (DateTime.UtcNow - _sessionStart).TotalSeconds;
        public IReadOnlyDictionary<string, CollectionEntry> Collection => _state.Collection;
        public IReadOnlyDictionary<string, DateTime> UnlockedAchievements => _state.UnlockedAchievements;

        public int SoulShards => _state.SoulShards;
        public int Rebirths => _state.Rebirths;
        public double PrestigeMultiplier => 1.0 + (_state.SoulShards * 0.10);
        public int RebirthThreshold => 1_000_000;
        public int PendingSoulShards => (int)Math.Sqrt(Math.Max(0, _state.TotalGoldEarned) / RebirthThreshold);
        public bool SerialCompletionRewardClaimed => _state.SerialCompletionRewardClaimed;
        public int SerialsFound => _state.ObtainedSerialNumbers.Count;
        public int TotalSerials => _generator.SerialItems.Count + _generator.SecretItems.Count;

        private (int gps, double sell) GetRarityBonus(Rarity r) {
            return r switch {
                Rarity.Common => (2, 0), Rarity.Uncommon => (10, 0), Rarity.Rare => (50, 0.02),
                Rarity.Epic => (250, 0.05), Rarity.Legendary => (1000, 0.15), Rarity.Mythic => (5000, 0.50), _ => (0, 0)
            };
        }

        private double GetTotalSerialGpsBonus() { double b = 0; foreach (var i in _state.EquippedItems.Values) { if (i.IsSerial) b += i.PassiveGpsBonus; } return b; }
        private double GetTotalSerialSellBonus() { double b = 0; foreach (var i in _state.EquippedItems.Values) { if (i.IsSerial) b += i.PassiveSellBonus; } return b; }

        private (int gps, double sell) GetAchievementBonus() {
            int gps = 0; double sell = 0;
            if (_state.UnlockedAchievements.ContainsKey("first_rare")) sell += 0.01;
            if (_state.UnlockedAchievements.ContainsKey("first_epic")) sell += 0.02;
            if (_state.UnlockedAchievements.ContainsKey("first_legendary")) sell += 0.05;
            if (_state.UnlockedAchievements.ContainsKey("first_mythic")) sell += 0.10;
            if (_state.UnlockedAchievements.ContainsKey("hoarder_10k")) gps += 50;
            if (_state.UnlockedAchievements.ContainsKey("hoarder_100k")) gps += 500;
            if (_state.UnlockedAchievements.ContainsKey("chestaholic_100")) gps += 100;
            if (_state.UnlockedAchievements.ContainsKey("rich_1m")) gps += 1000;
            if (_state.UnlockedAchievements.ContainsKey("collector_10")) sell += 0.02;
            return (gps, sell);
        }

        public SerialStats ComputeSerialStats()
        {
            var s = new SerialStats();
            foreach (var item in _state.EquippedItems.Values)
            {
                if (!item.IsSerial) continue;
                if (item.PassiveGpsBonus > 0) s.Add(SerialStat.Gps, item.PassiveGpsBonus);
                if (item.PassiveSellBonus > 0) s.Add(SerialStat.Sell, item.PassiveSellBonus);
                foreach (var kv in item.Passives) s.Add(kv.Key, kv.Value);
            }
            return s;
        }

        public int GoldPerSecond {
            get {
                int b = _state.GoldPerSecond;
                if (_state.EquippedItems.ContainsKey("Armor")) b += 5;
                if (_state.EquippedItems.ContainsKey("Artifact")) b = (int)(b * 1.10);
                foreach (var item in _state.EquippedItems.Values) { var (gps, _) = GetRarityBonus(item.Rarity); b += gps; }
                var (achGps, _) = GetAchievementBonus(); b += achGps;
                var s = ComputeSerialStats();
                double mult = (1 + s.Gps) * (1 + s.AllEarnings);
                return (int)(b * mult * PrestigeMultiplier);
            }
        }

        public double SellMultiplier {
            get {
                double b = _state.SellMultiplier;
                if (_state.EquippedItems.ContainsKey("Weapon")) b += 0.5;
                foreach (var item in _state.EquippedItems.Values) { var (_, sell) = GetRarityBonus(item.Rarity); b += sell; }
                var (_, achSell) = GetAchievementBonus(); b += achSell;
                var s = ComputeSerialStats();
                double mult = (1 + s.Sell) * (1 + s.AllEarnings);
                return b * mult * PrestigeMultiplier;
            }
        }

        private (int earned, double seconds) _offlineEarnings = (0, 0);
        public (int earned, double seconds) ConsumeOfflineEarnings() { var r = _offlineEarnings; _offlineEarnings = (0, 0); return r; }

        private void ApplyOfflineEarnings() {
            var now = DateTime.UtcNow; var secs = Math.Min((now - _state.LastSeen).TotalSeconds, 28800);
            if (secs > 5 && _state.GoldPerSecond > 0) { int earned = (int)(secs * _state.GoldPerSecond); _state.Gold += earned; _state.TotalGoldEarned += earned; _offlineEarnings = (earned, secs); }
            _state.LastTick = now; _state.LastSeen = now;
        }

        public void UpdatePassiveGold() {
            CheckAndTriggerEvents(); var now = DateTime.UtcNow; var secs = (now - _state.LastTick).TotalSeconds;
            if (secs >= 1) { int gps = GoldPerSecond; if (_state.ActiveEvent == "Bonanza") gps *= 3; int earned = (int)(secs * gps); _state.Gold += earned; _state.TotalGoldEarned += earned; _state.LastTick = now; }
            _state.LastSeen = now;
        }

        private void Save() => _db.Save(_state);

        public bool CanUnlock(LocationId locId) { var loc = Locations.All.First(l => l.Id == locId); return !_state.UnlockedLocations.Contains(locId) && _state.Gold >= loc.UnlockCost; }
        public bool UnlockLocation(LocationId locId) { UpdatePassiveGold(); if (!CanUnlock(locId)) return false; var loc = Locations.All.First(l => l.Id == locId); _state.Gold -= loc.UnlockCost; _state.UnlockedLocations.Add(locId); _state.CurrentLocation = locId; Save(); return true; }
        public void SetCurrentLocation(LocationId locId) { if (_state.UnlockedLocations.Contains(locId)) { _state.CurrentLocation = locId; Save(); } }

        public Item OpenChest() {
            int cost = 50; UpdatePassiveGold();
            if (_state.Gold < cost) throw new InvalidOperationException("Not enough gold");
            _state.Gold -= cost; _state.ChestsOpened++;
            var stats = ComputeSerialStats();
            var item = _generator.GenerateLoot(_state.CurrentLocation, _state.SerialHunterLevel, _state.ObtainedSerialNumbers, stats);
            AddItem(item);
            RecordChestOpening(item);
            if (!item.IsSerial && _random.NextDouble() < stats.DoubleLoot) AddItem(ClonePlain(item));
            if (_random.NextDouble() < stats.BonusChest) {
                var extra = _generator.GenerateLoot(_state.CurrentLocation, _state.SerialHunterLevel, _state.ObtainedSerialNumbers, stats);
                AddItem(extra);
            }
            CheckAchievements();
            return item;
        }

        private void RecordChestOpening(Item item) {
            var record = new ChestOpenRecord {
                OpenedAt = DateTime.UtcNow,
                ItemName = item.Name,
                Rarity = item.Rarity,
                IsSerial = item.IsSerial,
                SerialNumber = item.SerialNumber ?? "",
                Value = item.Value
            };
            _state.ChestHistory.Insert(0, record);
            if (_state.ChestHistory.Count > 50) _state.ChestHistory.RemoveAt(50);
            Save();
        }

        public void ProcessAutoOpen(LootGenerator generator) {
            if (_state.AutoOpenLevel <= 0 || !_state.IsAutoOpenEnabled) return;
            var now = DateTime.UtcNow;
            int interval = Math.Max(1, 5 - (_state.AutoOpenLevel - 1));
            var stats = ComputeSerialStats();
            interval = Math.Max(1, (int)(interval * (1 - stats.ChestSpeed)));
            if (_state.EquippedItems.ContainsKey("Accessory")) interval = Math.Max(1, interval - 1);
            if ((now - _state.LastAutoOpen).TotalSeconds >= interval) {
                bool isFree = _state.ActiveEvent == "Lucky"; int cost = isFree ? 0 : 50;
                if (_state.Gold >= cost) {
                    _state.Gold -= cost; _state.ChestsOpened++;
                    var item = generator.GenerateLoot(_state.CurrentLocation, _state.SerialHunterLevel, _state.ObtainedSerialNumbers, stats);
                    if (_state.ActiveEvent == "Frenzy") item.Value *= 2;
                    AddItem(item);
                    RecordChestOpening(item);
                    CheckAchievements();
                }
                _state.LastAutoOpen = now; Save();
            }
        }

        public void AddItem(Item item) {
            if (item.IsSerial && !_state.ObtainedSerialNumbers.Contains(item.SerialNumber)) {
                _state.ObtainedSerialNumbers.Add(item.SerialNumber);
                if (!_state.SerialDiscoveryHistory.ContainsKey(item.SerialNumber)) {
                    _state.SerialDiscoveryHistory[item.SerialNumber] = DateTime.UtcNow;
                }
            }
            if (_state.AutoSellRarities.Contains(item.Rarity.ToString()) && !item.IsSerial) {
                int value = (int)(item.Value * SellMultiplier);
                _state.Gold += value; _state.TotalGoldEarned += value; _state.TotalItemsSold++;
                RecordCollection(item); Save(); return;
            }
            if (!item.IsSerial) {
                var existing = _state.Inventory.FirstOrDefault(i => i.Name == item.Name && i.Rarity == item.Rarity && !i.IsSerial);
                if (existing != null) {
                    existing.Count += item.Count;
                    RecordCollection(item); Save(); return;
                }
            }
            _state.Inventory.Add(item); RecordCollection(item); Save();
        }

        private void RecordCollection(Item item) {
            if (_state.Collection.TryGetValue(item.Name, out var existing))
                _state.Collection[item.Name] = new CollectionEntry { Rarity = item.Rarity, FirstFound = existing.FirstFound, Count = existing.Count + item.Count };
            else
                _state.Collection[item.Name] = new CollectionEntry { Rarity = item.Rarity, FirstFound = DateTime.UtcNow, Count = item.Count };
        }

        public Item? EquipItem(int index) { UpdatePassiveGold(); if (index < 0 || index >= _state.Inventory.Count) return null; var item = _state.Inventory[index]; if (item.Slot == "None") return null; if (_state.EquippedItems.ContainsKey(item.Slot)) _state.Inventory.Add(_state.EquippedItems[item.Slot]); _state.EquippedItems[item.Slot] = item; _state.Inventory.RemoveAt(index); Save(); return item; }
        public Item? UnequipItem(string slot) { UpdatePassiveGold(); if (!_state.EquippedItems.ContainsKey(slot)) return null; var item = _state.EquippedItems[slot]; _state.Inventory.Add(item); _state.EquippedItems.Remove(slot); Save(); return item; }

        public Item? SellItem(int index) {
            UpdatePassiveGold();
            if (index < 0 || index >= _state.Inventory.Count) return null;
            var item = _state.Inventory[index];
            if (item.IsSerial) return null;
            item.Count--;
            int value = (int)(item.Value * SellMultiplier);
            _state.Gold += value; _state.TotalGoldEarned += value; _state.TotalItemsSold++;
            if (item.Count <= 0) _state.Inventory.RemoveAt(index);
            Save();
            return item;
        }

        public int SellAll() {
            UpdatePassiveGold();
            var itemsToSell = _state.Inventory.Where(i => !i.IsSerial).ToList();
            var serialsToKeep = _state.Inventory.Where(i => i.IsSerial).ToList();
            int total = (int)(itemsToSell.Sum(i => i.Value * i.Count) * SellMultiplier);
            _state.TotalItemsSold += itemsToSell.Sum(i => i.Count);
            _state.Inventory.Clear();
            _state.Inventory.AddRange(serialsToKeep);
            _state.Gold += total; _state.TotalGoldEarned += total; Save();
            return total;
        }

        public int SellAllOfRarity(Rarity rarity) {
            UpdatePassiveGold();
            var toSell = _state.Inventory.Where(i => i.Rarity == rarity && !i.IsSerial).ToList();
            if (toSell.Count == 0) return 0;
            int total = (int)(toSell.Sum(i => i.Value * i.Count) * SellMultiplier);
            _state.TotalItemsSold += toSell.Sum(i => i.Count);
            foreach (var item in toSell) _state.Inventory.Remove(item);
            _state.Gold += total; _state.TotalGoldEarned += total; Save();
            return total;
        }

        public (bool canRebirth, int shardsToGain) GetRebirthInfo() {
            int pending = PendingSoulShards - _state.SoulShards;
            return (_state.TotalGoldEarned >= RebirthThreshold && pending > 0, Math.Max(0, pending));
        }

        public bool Rebirth() {
            var (canRebirth, shardsToGain) = GetRebirthInfo();
            if (!canRebirth) return false;
            _state.SoulShards += shardsToGain;
            _state.Rebirths++;
            var foundSerialIds = new List<string>(_state.ObtainedSerialNumbers);
            _state.Gold = 100; _state.GoldPerSecond = 1; _state.SellMultiplier = 1.0;
            _state.AutoCollectorLevel = 0; _state.MerchantSkillLevel = 0; _state.AutoOpenLevel = 0; _state.SerialHunterLevel = 0;
            _state.IsAutoOpenEnabled = false; _state.AutoSellRarities = new List<string>();
            _state.Inventory = new List<Item>(); _state.EquippedItems = new Dictionary<string, Item>();
            _state.ChestsOpened = 0; _state.TotalGoldEarned = 0; _state.TotalItemsSold = 0; _state.TimePlayedSeconds = 0;
            _state.CurrentLocation = LocationId.Village; _state.UnlockedLocations = new List<LocationId> { LocationId.Village };
            _state.Collection = new Dictionary<string, CollectionEntry>();
            _state.UnlockedAchievements = new Dictionary<string, DateTime>();
            _state.ChestHistory = new List<ChestOpenRecord>();
            foreach (var serialId in foundSerialIds) {
                var template = _generator.SerialItems.FirstOrDefault(s => s.SerialNumber == serialId)
                            ?? _generator.SecretItems.FirstOrDefault(s => s.SerialNumber == serialId);
                if (template != null) {
                    _state.Inventory.Add(new Item {
                        Name = template.Name, Rarity = template.Rarity, Value = template.Value,
                        Emoji = template.Emoji, Slot = template.Slot, SerialNumber = template.SerialNumber,
                        PassiveDescription = template.PassiveDescription, PassiveGpsBonus = template.PassiveGpsBonus,
                        PassiveSellBonus = template.PassiveSellBonus, Passives = new Dictionary<SerialStat, double>(template.Passives),
                        IsSecret = template.IsSecret, SecretRequirement = template.SecretRequirement, Count = 1
                    });
                }
            }
            Save();
            return true;
        }

        public void RecoverSerials(LootGenerator generator) {
            foreach (var template in generator.SerialItems.Concat(generator.SecretItems)) {
                if (!_state.ObtainedSerialNumbers.Contains(template.SerialNumber)) {
                    _state.ObtainedSerialNumbers.Add(template.SerialNumber);
                    if (!_state.SerialDiscoveryHistory.ContainsKey(template.SerialNumber)) {
                        _state.SerialDiscoveryHistory[template.SerialNumber] = DateTime.UtcNow;
                    }
                }
                bool inInventory = _state.Inventory.Any(i => i.SerialNumber == template.SerialNumber);
                bool isEquipped = _state.EquippedItems.Values.Any(i => i.SerialNumber == template.SerialNumber);
                if (!inInventory && !isEquipped) {
                    _state.Inventory.Add(new Item {
                        Name = template.Name, Rarity = template.Rarity, Value = template.Value,
                        Emoji = template.Emoji, Slot = template.Slot, SerialNumber = template.SerialNumber,
                        PassiveDescription = template.PassiveDescription, PassiveGpsBonus = template.PassiveGpsBonus,
                        PassiveSellBonus = template.PassiveSellBonus, Passives = new Dictionary<SerialStat, double>(template.Passives),
                        IsSecret = template.IsSecret, SecretRequirement = template.SecretRequirement, Count = 1
                    });
                }
            }
            Save();
        }

        public int ClearSerialsFromInventory() {
            int invCount = _state.Inventory.Count(i => i.IsSerial);
            int equipCount = _state.EquippedItems.Count(kvp => kvp.Value.IsSerial);
            int totalFound = invCount + equipCount;
            if (totalFound > 0) {
                _state.Inventory.RemoveAll(i => i.IsSerial);
                var serialSlots = _state.EquippedItems.Where(kvp => kvp.Value.IsSerial).Select(kvp => kvp.Key).ToList();
                foreach(var slot in serialSlots) _state.EquippedItems.Remove(slot);
                Save();
            }
            return totalFound;
        }

        public void PurgeAllSerials() {
            _state.Inventory.RemoveAll(i => i.IsSerial);
            var serialSlots = _state.EquippedItems.Where(kvp => kvp.Value.IsSerial).Select(kvp => kvp.Key).ToList();
            foreach(var slot in serialSlots) _state.EquippedItems.Remove(slot);
            _state.ObtainedSerialNumbers.Clear();
            _state.SerialDiscoveryHistory.Clear();
            _state.SerialCompletionRewardClaimed = false;
            Save();
        }

        public Dictionary<string, DateTime> GetSerialHistory() {
            return new Dictionary<string, DateTime>(_state.SerialDiscoveryHistory);
        }

        public (bool canClaim, int rewardGold, int rewardShards) GetSerialCompletionInfo() {
            bool allCollected = _state.ObtainedSerialNumbers.Count >= (_generator.SerialItems.Count + _generator.SecretItems.Count);
            if (allCollected && !_state.SerialCompletionRewardClaimed) {
                return (true, 1_000_000, 5);
            }
            return (false, 0, 0);
        }

        public bool ClaimSerialCompletionReward() {
            var (canClaim, rewardGold, rewardShards) = GetSerialCompletionInfo();
            if (!canClaim) return false;
            _state.Gold += rewardGold;
            _state.SoulShards += rewardShards;
            _state.TotalGoldEarned += rewardGold;
            _state.SerialCompletionRewardClaimed = true;
            Save();
            return true;
        }

        public List<ChestOpenRecord> GetChestHistory() {
            return _state.ChestHistory.Take(50).ToList();
        }

        public List<Item> CheckSecretUnlocks() {
            var unlocked = new List<Item>();
            foreach (var sec in _generator.SecretItems) {
                if (_state.ObtainedSerialNumbers.Contains(sec.SerialNumber)) continue;

                bool met = false;
                if (sec.SerialNumber == "SER-0121" && _state.ChestsOpened >= 100000) met = true;
                if (sec.SerialNumber == "SER-0122" && _state.TotalGoldEarned >= 1000000000) met = true;
                if (sec.SerialNumber == "SER-0123" && _state.Rebirths >= 100) met = true;
                if (sec.SerialNumber == "SER-0124" && _state.ObtainedSerialNumbers.Count >= 777) met = true;
                if (sec.SerialNumber == "SER-0125" && _state.ChestsOpened >= 1000000) met = true;

                if (met) {
                    _state.ObtainedSerialNumbers.Add(sec.SerialNumber);
                    _state.SerialDiscoveryHistory[sec.SerialNumber] = DateTime.UtcNow;
                    _state.Inventory.Add(new Item {
                        Name = sec.Name,
                        Rarity = sec.Rarity,
                        Value = sec.Value,
                        Emoji = sec.Emoji,
                        Slot = sec.Slot,
                        SerialNumber = sec.SerialNumber,
                        PassiveDescription = sec.PassiveDescription,
                        Passives = new Dictionary<SerialStat, double>(sec.Passives),
                        IsSecret = sec.IsSecret,
                        SecretRequirement = sec.SecretRequirement,
                        Count = 1
                    });
                    unlocked.Add(sec);
                }
            }
            if (unlocked.Count > 0) Save();
            return unlocked;
        }

        private static Item Clone(Item s) => new Item {
            Name = s.Name,
            Rarity = s.Rarity,
            Value = s.Value,
            Emoji = s.Emoji,
            Slot = s.Slot,
            SerialNumber = s.SerialNumber,
            PassiveDescription = s.PassiveDescription,
            Passives = new Dictionary<SerialStat, double>(s.Passives),
            IsSecret = s.IsSecret,
            SecretRequirement = s.SecretRequirement,
            Count = 1
        };

        private static Item ClonePlain(Item i) => new Item {
            Name = i.Name,
            Rarity = i.Rarity,
            Value = i.Value,
            Emoji = i.Emoji,
            Slot = i.Slot,
            Count = 1
        };

        public (int cost, int nextGps) GetAutoCollectorInfo() => ((int)(50 * Math.Pow(1.5, _state.AutoCollectorLevel)), _state.GoldPerSecond + 1);
        public (int cost, double nextMult) GetMerchantSkillInfo() => ((int)(200 * Math.Pow(2.0, _state.MerchantSkillLevel)), Math.Round(SellMultiplier + 0.2, 1));
        public (int cost, int nextInterval) GetAutoOpenInfo() { if (_state.AutoOpenLevel == 0) return (500, 5); return ((int)(500 * Math.Pow(1.8, _state.AutoOpenLevel)), Math.Max(1, 5 - _state.AutoOpenLevel)); }
        public (int cost, double nextChance) GetSerialHunterInfo() { int cost = (int)(10000 * Math.Pow(2.5, _state.SerialHunterLevel)); double nextChance = 0.000001 + ((_state.SerialHunterLevel + 1) * 0.05); return (cost, nextChance); }

        public bool BuyAutoCollector() { UpdatePassiveGold(); var (cost, _) = GetAutoCollectorInfo(); if (_state.Gold >= cost) { _state.Gold -= cost; _state.AutoCollectorLevel++; _state.GoldPerSecond++; Save(); return true; } return false; }
        public bool BuyMerchantSkill() { UpdatePassiveGold(); var (cost, _) = GetMerchantSkillInfo(); if (_state.Gold >= cost) { _state.Gold -= cost; _state.MerchantSkillLevel++; _state.SellMultiplier += 0.2; Save(); return true; } return false; }
        public bool BuyAutoOpen() { UpdatePassiveGold(); var (cost, _) = GetAutoOpenInfo(); if (_state.Gold >= cost) { _state.Gold -= cost; _state.AutoOpenLevel++; _state.LastAutoOpen = DateTime.UtcNow; Save(); return true; } return false; }
        public bool BuySerialHunter() { UpdatePassiveGold(); var (cost, _) = GetSerialHunterInfo(); if (_state.Gold >= cost) { _state.Gold -= cost; _state.SerialHunterLevel++; Save(); return true; } return false; }

        public void SetAutoSellRarities(List<string> rarities) { _state.AutoSellRarities = rarities ?? new List<string>(); Save(); }
        public void SetAutoOpenEnabled(bool enabled) { _state.IsAutoOpenEnabled = enabled; Save(); }

        public void ResetSerialCollection() {
            var equippedSerials = _state.EquippedItems.Values.Where(i => i.IsSerial).Select(i => i.SerialNumber).ToList();
            _state.ObtainedSerialNumbers.RemoveAll(s => !equippedSerials.Contains(s));
            Save();
        }

        public void CheckAndTriggerEvents() {
            var now = DateTime.UtcNow;
            if (!string.IsNullOrEmpty(_state.ActiveEvent) && now > _state.EventEndTime) { _state.ActiveEvent = string.Empty; Save(); }
            if (string.IsNullOrEmpty(_state.ActiveEvent) && (now - _state.LastEventCheck).TotalSeconds > 60) {
                _state.LastEventCheck = now;
                if (_eventRandom.Next(100) < 15) {
                    int t = _eventRandom.Next(3); _state.ActiveEvent = t switch { 0 => "Frenzy", 1 => "Lucky", 2 => "Bonanza", _ => "" };
                    _state.EventEndTime = _state.ActiveEvent switch { "Frenzy" => now.AddSeconds(30), "Lucky" => now.AddSeconds(45), "Bonanza" => now.AddSeconds(45), _ => now }; Save();
                }
            }
        }

        public List<string> CheckAchievements() {
            var newlyUnlocked = new List<string>();
            void Unlock(string id) { if (!_state.UnlockedAchievements.ContainsKey(id)) { _state.UnlockedAchievements[id] = DateTime.UtcNow; newlyUnlocked.Add(id); } }
            if (_state.ChestsOpened >= 1) Unlock("first_chest"); if (_state.ChestsOpened >= 100) Unlock("chestaholic_100");
            if (_state.Collection.Any(c => c.Value.Rarity == Rarity.Rare)) Unlock("first_rare"); if (_state.Collection.Any(c => c.Value.Rarity == Rarity.Epic)) Unlock("first_epic");
            if (_state.Collection.Any(c => c.Value.Rarity == Rarity.Legendary)) Unlock("first_legendary"); if (_state.Collection.Any(c => c.Value.Rarity == Rarity.Mythic)) Unlock("first_mythic");
            if (_state.Gold >= 10000) Unlock("hoarder_10k"); if (_state.Gold >= 1000000) Unlock("rich_1m");
            if (newlyUnlocked.Count > 0) Save(); return newlyUnlocked;
        }
    }
}
