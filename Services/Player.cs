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

        private (int gps, double sell) GetRarityBonus(Rarity r) {
            return r switch {
                Rarity.Common => (2, 0), Rarity.Uncommon => (10, 0), Rarity.Rare => (50, 0.02),
                Rarity.Epic => (250, 0.05), Rarity.Legendary => (1000, 0.15), Rarity.Mythic => (5000, 0.50), _ => (0, 0)
            };
        }

        private double GetTotalSerialGpsBonus() { double b = 0; foreach (var i in _state.EquippedItems.Values) { if (i.IsSerial) b += i.PassiveGpsBonus; } return b; }
        private double GetTotalSerialSellBonus() { double b = 0; foreach (var i in _state.EquippedItems.Values) { if (i.IsSerial) b += i.PassiveSellBonus; } return b; }

        public int GoldPerSecond {
            get {
                int b = _state.GoldPerSecond;
                if (_state.EquippedItems.ContainsKey("Armor")) b += 5;
                if (_state.EquippedItems.ContainsKey("Artifact")) b = (int)(b * 1.10);
                foreach (var item in _state.EquippedItems.Values) { var (gps, _) = GetRarityBonus(item.Rarity); b += gps; }
                return (int)(b + GetTotalSerialGpsBonus());
            }
        }

        public double SellMultiplier {
            get {
                double b = _state.SellMultiplier;
                if (_state.EquippedItems.ContainsKey("Weapon")) b += 0.5;
                foreach (var item in _state.EquippedItems.Values) { var (_, sell) = GetRarityBonus(item.Rarity); b += sell; }
                return b + GetTotalSerialSellBonus();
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
            var item = _generator.GenerateLoot(_state.CurrentLocation, _state.SerialHunterLevel, _state.ObtainedSerialNumbers); 
            AddItem(item); CheckAchievements(); return item; 
        }

        public void ProcessAutoOpen(LootGenerator generator) {
            if (_state.AutoOpenLevel <= 0 || !_state.IsAutoOpenEnabled) return;
            var now = DateTime.UtcNow; int interval = Math.Max(1, 5 - (_state.AutoOpenLevel - 1));
            if (_state.EquippedItems.ContainsKey("Accessory")) interval = Math.Max(1, interval - 1);
            if ((now - _state.LastAutoOpen).TotalSeconds >= interval) {
                bool isFree = _state.ActiveEvent == "Lucky"; int cost = isFree ? 0 : 50;
                if (_state.Gold >= cost) {
                    _state.Gold -= cost; _state.ChestsOpened++;
                    var item = generator.GenerateLoot(_state.CurrentLocation, _state.SerialHunterLevel, _state.ObtainedSerialNumbers);
                    if (_state.ActiveEvent == "Frenzy") item.Value *= 2;
                    AddItem(item); CheckAchievements();
                }
                _state.LastAutoOpen = now; Save();
            }
       
