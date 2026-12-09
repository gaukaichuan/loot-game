using System;
using System.Collections.Generic;

namespace LootGame.Models
{
    public class CollectionEntry
    {
        public Rarity Rarity { get; set; }
        public DateTime FirstFound { get; set; }
        public int Count { get; set; }
    }

    public class GameState
    {
        public int Gold { get; set; } = 100;
        public int GoldPerSecond { get; set; } = 1;
        public double SellMultiplier { get; set; } = 1.0;
        public int AutoCollectorLevel { get; set; }
        public int MerchantSkillLevel { get; set; }
        public int AutoOpenLevel { get; set; }
        public int SerialHunterLevel { get; set; } = 0;

        public bool IsAutoOpenEnabled { get; set; } = false;
        public LocationId AutoOpenLocation { get; set; } = LocationId.Village;

        // NEW: Replaced AutoSellCommon with a list of selected rarities
        public List<string> AutoSellRarities { get; set; } = new List<string>();
        
        // NEW: Tracks globally unique serial items
        public List<string> ObtainedSerialNumbers { get; set; } = new List<string>();

        public DateTime LastTick { get; set; } = DateTime.UtcNow;
        public DateTime LastSeen { get; set; } = DateTime.UtcNow;
        public DateTime LastAutoOpen { get; set; } = DateTime.UtcNow;
        public DateTime LastEventCheck { get; set; } = DateTime.UtcNow;
        public DateTime EventEndTime { get; set; } = DateTime.UtcNow;
        public string ActiveEvent { get; set; } = string.Empty;

        public int ChestsOpened { get; set; }
        public long TotalGoldEarned { get; set; }
        public int TotalItemsSold { get; set; }
        public double TimePlayedSeconds { get; set; }

        public LocationId CurrentLocation { get; set; } = LocationId.Village;
        public List<LocationId> UnlockedLocations { get; set; } = new List<LocationId> { LocationId.Village };

        public Dictionary<string, CollectionEntry> Collection { get; set; } = new Dictionary<string, CollectionEntry>();
        public Dictionary<string, DateTime> UnlockedAchievements { get; set; } = new Dictionary<string, DateTime>();
        public List<Item> Inventory { get; set; } = new List<Item>();
        public Dictionary<string, Item> EquippedItems { get; set; } = new Dictionary<string, Item>();
    }
}
