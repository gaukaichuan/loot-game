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
        public int RebirthThreshold => 1_000_000;
        
        // --- NEW: REWARDING SHARD CALCULATION ---
        public int PendingSoulShards {
            get {
                // Base: 1 Shard for every 500,000 Lifetime Gold earned
                int baseShards = (int)(_state.TotalGoldEarned / 500000); 
                
                // Bonus: 1 Extra Shard for every 1,000,000 Current Gold in wallet
                int bonusShards = (int)(_state.Gold / 1000000); 
                
                int totalPossible = baseShards + bonusShards;
                return Math.Max(0, totalPossible - _state.SoulShards);
            }
        }
        // ----------------------------------------

        public bool SerialCompletionRewardClaimed => _state.SerialCompletionRewardClaimed;
        public int SerialsFound => _state.ObtainedSerialNumbers.Count;
        public int TotalSerials => _generator.SerialItems.Count + _generator.SecretItems.Count;
        public DateTime ShopRefreshTime => _state.ShopRefreshTime;

        private (int gps, double sell) GetRarityBonus(Rarity r) {
            if (r == Rarity.Common) return (2, 0);
            if (r == Rarity.Uncommon) return (10, 0);
            if (r == Rarity.Rare) return (50, 0.02);
            if (r == Rarity.Epic) return (250, 0.05);
            if (r == Rarity.Legendary) return (1000, 0.15);
            if (r == Rarity.Mythic) return (5000, 0.50);
            return (0, 0);
        }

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
            if (_state.PermanentLuckBonus > 0) s.Add(SerialStat.Luck, _state.PermanentLuckBonus);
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
                return (int)(b * mult);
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
                return b * mult;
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
            
            if (_state.SerialVoucherActive) {
                _state.SerialVoucherActive = false;
                var available = _generator.SerialItems.Where(s => !_state.ObtainedSerialNumbers.Contains(s.SerialNumber)).ToList();
                if (available.Any()) {
                    var template = available[_random.Next(available.Count)];
                    item = new Item { Name = template.Name, Rarity = template.Rarity, Value = template.Value, Emoji = template.Emoji, Slot = template.Slot, SerialNumber = template.SerialNumber, PassiveDescription = template.PassiveDescription, Passives = new Dictionary<SerialStat, double>(template.Passives), Count = 1 };
                }
            }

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
            var record = new ChestOpenRecord { OpenedAt = DateTime.UtcNow, ItemName = item.Name, Rarity = item.Rarity, IsSerial = item.IsSerial, SerialNumber = item.SerialNumber ?? "", Value = item.Value };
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
                    AddItem(item); RecordChestOpening(item); CheckAchievements();
                }
                _state.LastAutoOpen = now; Save();
            }
        }

        public void AddItem(Item item) {
            if (item.IsSerial && !_state.ObtainedSerialNumbers.Contains(item.SerialNumber)) {
                _state.ObtainedSerialNumbers.Add(item.SerialNumber);
                if (!_state.SerialDiscoveryHistory.ContainsKey(item.SerialNumber)) _state.SerialDiscoveryHistory[item.SerialNumber] = DateTime.UtcNow;
            }
            if (_state.AutoSellRarities.Contains(item.Rarity.ToString()) && !item.IsSerial) {
                int value = (int)(item.Value * SellMultiplier); _state.Gold += value; _state.TotalGoldEarned += value; _state.TotalItemsSold++;
                RecordCollection(item); Save(); return;
            }
            if (!item.IsSerial) {
                var existing = _state.Inventory.FirstOrDefault(i => i.Name == item.Name && i.Rarity == item.Rarity && !i.IsSerial);
                if (existing != null) { existing.Count += item.Count; RecordCollection(item); Save(); return; }
            }
            _state.Inventory.Add(item); RecordCollection(item); Save();
        }

        private void RecordCollection(Item item) {
            if (_state.Collection.TryGetValue(item.Name, out var existing)) _state.Collection[item.Name] = new CollectionEntry { Rarity = item.Rarity, FirstFound = existing.FirstFound, Count = existing.Count + item.Count };
            else _state.Collection[item.Name] = new CollectionEntry { Rarity = item.Rarity, FirstFound = DateTime.UtcNow, Count = item.Count };
        }

        public Item? EquipItem(int index) { UpdatePassiveGold(); if (index < 0 || index >= _state.Inventory.Count) return null; var item = _state.Inventory[index]; if (item.Slot == "None") return null; if (_state.EquippedItems.ContainsKey(item.Slot)) _state.Inventory.Add(_state.EquippedItems[item.Slot]); _state.EquippedItems[item.Slot] = item; _state.Inventory.RemoveAt(index); Save(); return item; }
        public Item? UnequipItem(string slot) { UpdatePassiveGold(); if (!_state.EquippedItems.ContainsKey(slot)) return null; var item = _state.EquippedItems[slot]; _state.Inventory.Add(item); _state.EquippedItems.Remove(slot); Save(); return item; }

        public Item? SellItem(int index) {
            UpdatePassiveGold(); if (index < 0 || index >= _state.Inventory.Count) return null; var item = _state.Inventory[index]; if (item.IsSerial) return null;
            item.Count--; int value = (int)(item.Value * SellMultiplier); _state.Gold += value; _state.TotalGoldEarned += value; _state.TotalItemsSold++;
            if (item.Count <= 0) _state.Inventory.RemoveAt(index); Save(); return item;
        }

        public int SellAll() {
            UpdatePassiveGold(); var itemsToSell = _state.Inventory.Where(i => !i.IsSerial).ToList(); var serialsToKeep = _state.Inventory.Where(i => i.IsSerial).ToList();
            int total = (int)(itemsToSell.Sum(i => i.Value * i.Count) * SellMultiplier); _state.TotalItemsSold += itemsToSell.Sum(i => i.Count);
            _state.Inventory.Clear(); _state.Inventory.AddRange(serialsToKeep); _state.Gold += total; _state.TotalGoldEarned += total; Save(); return total;
        }

        public int SellAllOfRarity(Rarity rarity) {
            UpdatePassiveGold(); var toSell = _state.Inventory.Where(i => i.Rarity == rarity && !i.IsSerial).ToList(); if (toSell.Count == 0) return 0;
            int total = (int)(toSell.Sum(i => i.Value * i.Count) * SellMultiplier); _state.TotalItemsSold += toSell.Sum(i => i.Count);
            foreach (var item in toSell) _state.Inventory.Remove(item); _state.Gold += total; _state.TotalGoldEarned += total; Save(); return total;
        }

        public (bool canRebirth, int shardsToGain) GetRebirthInfo() {
            int pending = PendingSoulShards;
            return (_state.TotalGoldEarned >= RebirthThreshold && pending > 0, pending);
        }

        public bool Rebirth() {
            var (canRebirth, shardsToGain) = GetRebirthInfo(); if (!canRebirth) return false;
            _state.SoulShards += shardsToGain; _state.Rebirths++;
            var foundSerialIds = new List<string>(_state.ObtainedSerialNumbers);
            _state.Gold = 100; _state.GoldPerSecond = 1; _state.SellMultiplier = 1.0;
            _state.AutoCollectorLevel = 0; _state.MerchantSkillLevel = 0; _state.AutoOpenLevel = 0; _state.SerialHunterLevel = 0;
            _state.IsAutoOpenEnabled = false; _state.AutoSellRarities = new List<string>();
            _state.Inventory = new List<Item>(); _state.EquippedItems = new Dictionary<string, Item>();
            _state.ChestsOpened = 0; _state.TotalGoldEarned = 0; _state.TotalItemsSold = 0; _state.TimePlayedSeconds = 0;
            _state.CurrentLocation = LocationId.Village; _state.UnlockedLocations = new List<LocationId> { LocationId.Village };
            _state.Collection = new Dictionary<string, CollectionEntry>(); _state.UnlockedAchievements = new Dictionary<string, DateTime>();
            _state.ChestHistory = new List<ChestOpenRecord>();
            _state.ShopStock = new List<ShopItem>(); _state.PityCounters = new PityCounter(); _state.BoxLimits = new BoxLimits();
            
            foreach (var serialId in foundSerialIds) {
                var template = _generator.SerialItems.FirstOrDefault(s => s.SerialNumber == serialId) ?? _generator.SecretItems.FirstOrDefault(s => s.SerialNumber == serialId);
                if (template != null) _state.Inventory.Add(new Item { Name = template.Name, Rarity = template.Rarity, Value = template.Value, Emoji = template.Emoji, Slot = template.Slot, SerialNumber = template.SerialNumber, PassiveDescription = template.PassiveDescription, PassiveGpsBonus = template.PassiveGpsBonus, PassiveSellBonus = template.PassiveSellBonus, Passives = new Dictionary<SerialStat, double>(template.Passives), IsSecret = template.IsSecret, SecretRequirement = template.SecretRequirement, Count = 1 });
            }
            Save(); return true;
        }

        public void RecoverSerials(LootGenerator generator) {
            foreach (var template in generator.SerialItems.Concat(generator.SecretItems)) {
                if (!_state.ObtainedSerialNumbers.Contains(template.SerialNumber)) { _state.ObtainedSerialNumbers.Add(template.SerialNumber); if (!_state.SerialDiscoveryHistory.ContainsKey(template.SerialNumber)) _state.SerialDiscoveryHistory[template.SerialNumber] = DateTime.UtcNow; }
                bool inInventory = _state.Inventory.Any(i => i.SerialNumber == template.SerialNumber); bool isEquipped = _state.EquippedItems.Values.Any(i => i.SerialNumber == template.SerialNumber);
                if (!inInventory && !isEquipped) _state.Inventory.Add(new Item { Name = template.Name, Rarity = template.Rarity, Value = template.Value, Emoji = template.Emoji, Slot = template.Slot, SerialNumber = template.SerialNumber, PassiveDescription = template.PassiveDescription, PassiveGpsBonus = template.PassiveGpsBonus, PassiveSellBonus = template.PassiveSellBonus, Passives = new Dictionary<SerialStat, double>(template.Passives), IsSecret = template.IsSecret, SecretRequirement = template.SecretRequirement, Count = 1 });
            }
            Save();
        }

        public int ClearSerialsFromInventory() {
            int invCount = _state.Inventory.Count(i => i.IsSerial); int equipCount = _state.EquippedItems.Count(kvp => kvp.Value.IsSerial); int totalFound = invCount + equipCount;
            if (totalFound > 0) { _state.Inventory.RemoveAll(i => i.IsSerial); var serialSlots = _state.EquippedItems.Where(kvp => kvp.Value.IsSerial).Select(kvp => kvp.Key).ToList(); foreach(var slot in serialSlots) _state.EquippedItems.Remove(slot); Save(); }
            return totalFound;
        }

        public void PurgeAllSerials() {
            _state.Inventory.RemoveAll(i => i.IsSerial); var serialSlots = _state.EquippedItems.Where(kvp => kvp.Value.IsSerial).Select(kvp => kvp.Key).ToList(); foreach(var slot in serialSlots) _state.EquippedItems.Remove(slot);
            _state.ObtainedSerialNumbers.Clear(); _state.SerialDiscoveryHistory.Clear(); _state.SerialCompletionRewardClaimed = false; Save();
        }

        public Dictionary<string, DateTime> GetSerialHistory() { return new Dictionary<string, DateTime>(_state.SerialDiscoveryHistory); }
        public (bool canClaim, int rewardGold, int rewardShards) GetSerialCompletionInfo() { bool allCollected = _state.ObtainedSerialNumbers.Count >= (_generator.SerialItems.Count + _generator.SecretItems.Count); if (allCollected && !_state.SerialCompletionRewardClaimed) return (true, 1_000_000, 50); return (false, 0, 0); }
        public bool ClaimSerialCompletionReward() { var (canClaim, rewardGold, rewardShards) = GetSerialCompletionInfo(); if (!canClaim) return false; _state.Gold += rewardGold; _state.SoulShards += rewardShards; _state.TotalGoldEarned += rewardGold; _state.SerialCompletionRewardClaimed = true; Save(); return true; }
        public List<ChestOpenRecord> GetChestHistory() { return _state.ChestHistory.Take(50).ToList(); }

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
                if (met) { _state.ObtainedSerialNumbers.Add(sec.SerialNumber); _state.SerialDiscoveryHistory[sec.SerialNumber] = DateTime.UtcNow; _state.Inventory.Add(new Item { Name = sec.Name, Rarity = sec.Rarity, Value = sec.Value, Emoji = sec.Emoji, Slot = sec.Slot, SerialNumber = sec.SerialNumber, PassiveDescription = sec.PassiveDescription, Passives = new Dictionary<SerialStat, double>(sec.Passives), IsSecret = sec.IsSecret, SecretRequirement = sec.SecretRequirement, Count = 1 }); unlocked.Add(sec); }
            }
            if (unlocked.Count > 0) Save(); return unlocked;
        }

        private static Item Clone(Item s) => new Item { Name = s.Name, Rarity = s.Rarity, Value = s.Value, Emoji = s.Emoji, Slot = s.Slot, SerialNumber = s.SerialNumber, PassiveDescription = s.PassiveDescription, Passives = new Dictionary<SerialStat, double>(s.Passives), IsSecret = s.IsSecret, SecretRequirement = s.SecretRequirement, Count = 1 };
        private static Item ClonePlain(Item i) => new Item { Name = i.Name, Rarity = i.Rarity, Value = i.Value, Emoji = i.Emoji, Slot = i.Slot, Count = 1 };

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
        public void ResetSerialCollection() { var equippedSerials = _state.EquippedItems.Values.Where(i => i.IsSerial).Select(i => i.SerialNumber).ToList(); _state.ObtainedSerialNumbers.RemoveAll(s => !equippedSerials.Contains(s)); Save(); }
        
        public void CheckAndTriggerEvents() { 
            var now = DateTime.UtcNow; 
            if (!string.IsNullOrEmpty(_state.ActiveEvent) && now > _state.EventEndTime) { _state.ActiveEvent = string.Empty; Save(); } 
            if (string.IsNullOrEmpty(_state.ActiveEvent) && (now - _state.LastEventCheck).TotalSeconds > 60) { 
                _state.LastEventCheck = now; 
                if (_eventRandom.Next(100) < 15) { 
                    int t = _eventRandom.Next(3); 
                    if (t == 0) _state.ActiveEvent = "Frenzy";
                    else if (t == 1) _state.ActiveEvent = "Lucky";
                    else if (t == 2) _state.ActiveEvent = "Bonanza";
                    else _state.ActiveEvent = "";
                    
                    if (_state.ActiveEvent == "Frenzy") _state.EventEndTime = now.AddSeconds(30);
                    else if (_state.ActiveEvent == "Lucky") _state.EventEndTime = now.AddSeconds(45);
                    else if (_state.ActiveEvent == "Bonanza") _state.EventEndTime = now.AddSeconds(45);
                    else _state.EventEndTime = now;
                    Save(); 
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

        // ================= MYSTERY BOX SYSTEM =================
        private void ResetDailyBoxLimitsIfNeeded() {
            if (DateTime.UtcNow > _state.BoxLimitResetTime) {
                _state.BoxLimits = new BoxLimits();
                _state.BoxLimitResetTime = DateTime.UtcNow.AddDays(1);
                Save();
            }
        }

        public (int price, double serialChance, int pityThreshold) GetBoxInfo(string boxType) {
            if (boxType == "Ancient") return (50, 0.001, 100);
            if (boxType == "Royal") return (150, 0.005, 80);
            if (boxType == "Celestial") return (500, 0.02, 60);
            if (boxType == "Divine") return (1500, 0.05, 40);
            if (boxType == "Forbidden") return (5000, 0.15, 20);
            return (0, 0, 0);
        }

        public int GetPity(string boxType) {
            if (boxType == "Ancient") return _state.PityCounters.Ancient;
            if (boxType == "Royal") return _state.PityCounters.Royal;
            if (boxType == "Celestial") return _state.PityCounters.Celestial;
            if (boxType == "Divine") return _state.PityCounters.Divine;
            if (boxType == "Forbidden") return _state.PityCounters.Forbidden;
            return 0;
        }

        public int GetBoxLimit(string boxType) {
            ResetDailyBoxLimitsIfNeeded();
            if (boxType == "Ancient") return _state.BoxLimits.Ancient;
            if (boxType == "Royal") return _state.BoxLimits.Royal;
            if (boxType == "Celestial") return _state.BoxLimits.Celestial;
            if (boxType == "Divine") return _state.BoxLimits.Divine;
            if (boxType == "Forbidden") return _state.BoxLimits.Forbidden;
            return 0;
        }

        public (bool canBuy, string error) CanBuyBox(string boxType) {
            var (price, _, _) = GetBoxInfo(boxType);
            if (_state.SoulShards < price) return (false, "Not enough Soul Shards");
            if (GetBoxLimit(boxType) >= 10) return (false, "Daily limit reached (10/10)");
            return (true, "");
        }

        public (Item item, bool isSerial, bool pityTriggered) OpenMysteryBox(string boxType) {
            var (price, serialChance, pityThreshold) = GetBoxInfo(boxType);
            if (_state.SoulShards < price) throw new InvalidOperationException("Not enough shards");
            _state.SoulShards -= price;

            if (boxType == "Ancient") _state.PityCounters.Ancient++;
            if (boxType == "Royal") _state.PityCounters.Royal++;
            if (boxType == "Celestial") _state.PityCounters.Celestial++;
            if (boxType == "Divine") _state.PityCounters.Divine++;
            if (boxType == "Forbidden") _state.PityCounters.Forbidden++;

            if (boxType == "Ancient") _state.BoxLimits.Ancient++;
            if (boxType == "Royal") _state.BoxLimits.Royal++;
            if (boxType == "Celestial") _state.BoxLimits.Celestial++;
            if (boxType == "Divine") _state.BoxLimits.Divine++;
            if (boxType == "Forbidden") _state.BoxLimits.Forbidden++;

            bool pityTriggered = false; bool isSerial = false;
            if (GetPity(boxType) >= pityThreshold) { 
                isSerial = true; pityTriggered = true; 
                if (boxType == "Ancient") _state.PityCounters.Ancient = 0;
                if (boxType == "Royal") _state.PityCounters.Royal = 0;
                if (boxType == "Celestial") _state.PityCounters.Celestial = 0;
                if (boxType == "Divine") _state.PityCounters.Divine = 0;
                if (boxType == "Forbidden") _state.PityCounters.Forbidden = 0; 
            } else { 
                isSerial = _random.NextDouble() < serialChance; 
                if (isSerial) {
                    if (boxType == "Ancient") _state.PityCounters.Ancient = 0;
                    if (boxType == "Royal") _state.PityCounters.Royal = 0;
                    if (boxType == "Celestial") _state.PityCounters.Celestial = 0;
                    if (boxType == "Divine") _state.PityCounters.Divine = 0;
                    if (boxType == "Forbidden") _state.PityCounters.Forbidden = 0; 
                } 
            }

            Item item;
            if (isSerial) {
                var available = _generator.SerialItems.Where(s => !_state.ObtainedSerialNumbers.Contains(s.SerialNumber)).ToList();
                if (available.Any()) {
                    var template = available[_random.Next(available.Count)];
                    item = new Item { Name = template.Name, Rarity = template.Rarity, Value = template.Value, Emoji = template.Emoji, Slot = template.Slot, SerialNumber = template.SerialNumber, PassiveDescription = template.PassiveDescription, Passives = new Dictionary<SerialStat, double>(template.Passives), Count = 1 };
                } else { item = new Item { Name = "Shard Refund", Rarity = Rarity.Mythic, Value = price / 2, Emoji = "💎", Count = 1 }; _state.SoulShards += price / 2; }
            } else {
                var stats = ComputeSerialStats();
                item = _generator.GenerateLoot(_state.CurrentLocation, _state.SerialHunterLevel, _state.ObtainedSerialNumbers, stats);
                item.Value *= 5;
            }
            AddItem(item); Save();
            return (item, isSerial, pityTriggered);
        }

        // ================= PRESTIGE SHOP SYSTEM =================
        public List<ShopItem> GetShopStock() {
            if (DateTime.UtcNow > _state.ShopRefreshTime) GenerateNewShopStock();
            return _state.ShopStock;
        }

        private void GenerateNewShopStock() {
            _state.ShopStock.Clear();
            _state.ShopRefreshTime = DateTime.UtcNow.AddHours(24);
            var pool = new List<ShopItem> {
                new ShopItem { Id = "gps_boost", Name = "⚡ GPS Booster", Description = "+100% Passive Gold (Permanent)", PriceShards = 500, Stock = 1, MaxStock = 1, Type = "permanent", Value = 1 },
                new ShopItem { Id = "sell_boost", Name = "📈 Sell Booster", Description = "+100% Sell Value (Permanent)", PriceShards = 500, Stock = 1, MaxStock = 1, Type = "permanent", Value = 1 },
                new ShopItem { Id = "serial_voucher", Name = "🎟️ Serial Voucher", Description = "Next chest is guaranteed Serial", PriceShards = 200, Stock = 2, MaxStock = 2, Type = "voucher" },
                new ShopItem { Id = "gold_pack_1m", Name = "💰 1M Gold Pack", Description = "Instant 1,000,000 gold", PriceShards = 100, Stock = 5, MaxStock = 5, Type = "gold", Value = 1000000 },
                new ShopItem { Id = "chest_speed_perm", Name = "⚡ Chest Speed", Description = "+10% Auto-Open Speed", PriceShards = 800, Stock = 1, MaxStock = 1, Type = "permanent", Value = 1 },
                new ShopItem { Id = "luck_perm", Name = "🍀 Luck Charm", Description = "+5% High-Rarity Drop", PriceShards = 1200, Stock = 1, MaxStock = 1, Type = "permanent", Value = 1 }
            };
            var shuffled = pool.OrderBy(x => _random.Next()).Take(4).ToList();
            foreach (var item in shuffled) { item.Stock = item.MaxStock; _state.ShopStock.Add(item); }
            Save();
        }

        public (bool success, string message) BuyShopItem(string itemId) {
            var item = _state.ShopStock.FirstOrDefault(s => s.Id == itemId);
            if (item == null) return (false, "Item not found");
            if (item.Stock <= 0) return (false, "Out of stock");
            if (_state.SoulShards < item.PriceShards) return (false, "Not enough shards");

            _state.SoulShards -= item.PriceShards;
            item.Stock--;

            if (item.Type == "gold") { _state.Gold += item.Value; _state.TotalGoldEarned += item.Value; }
            if (item.Type == "voucher") { _state.SerialVoucherActive = true; }
            if (item.Type == "permanent") {
                if (item.Id == "gps_boost") _state.GoldPerSecond += item.Value; 
                if (item.Id == "sell_boost") _state.SellMultiplier += item.Value;
                if (item.Id == "chest_speed_perm") _state.PermanentChestSpeedBonus += 0.10;
                if (item.Id == "luck_perm") _state.PermanentLuckBonus += 0.05;
            }
            Save();
            return (true, $"Purchased {item.Name}!");
        }
    }
}
