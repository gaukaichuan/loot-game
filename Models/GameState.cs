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

    public class ShopItem
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public int PriceShards { get; set; }
        public int Stock { get; set; }
        public int MaxStock { get; set; }
        public string Type { get; set; } = ""; // "booster", "voucher", "gold", "permanent"
        public int Value { get; set; } = 0; 
    }

    public class PityCounter
    {
        public int Ancient { get; set; }
        public int Royal { get; set; }
        public int Celestial { get; set; }
        public int Divine { get; set; }
        public int Forbidden { get; set; }
    }

    public class BoxLimits
    {
        public int Ancient { get; set; }
        public int Royal { get; set; }
        public int Celestial { get; set; }
        public int Divine { get; set; }
        public int Forbidden { get; set; }
    }

    public class GameState
    {
        // --- Basic Resources ---
        public int Gold { get; set; } = 100;
        public int GoldPerSecond { get; set; } = 1;
        public double SellMultiplier { get; set; } = 1.0;

        // --- Upgrades ---
        public int AutoCollectorLevel { get; set; }
        public int MerchantSkillLevel { get; set; }
        public int AutoOpenLevel { get; set; }
        public int SerialHunterLevel { get; set; } = 0;

        // --- Settings & Toggles ---
        public bool IsAutoOpenEnabled { get; set; } = false;
        public LocationId AutoOpenLocation { get; set; } = LocationId.Village;
        public List<string> AutoSellRarities { get; set; } = new List<string>();

        // --- Serial System ---
        public List<string> ObtainedSerialNumbers { get; set; } = new List<string>();
        public Dictionary<string, DateTime> SerialDiscoveryHistory { get; set; } = new Dictionary<string, DateTime>();
        public bool SerialCompletionRewardClaimed { get; set; } = false;

        // --- NEW: Permanent Shop Bonuses & Active Effects ---
        public bool SerialVoucherActive { get; set; } = false;
        public double PermanentChestSpeedBonus { get; set; } = 0;
        public double PermanentLuckBonus { get; set; } = 0;

        // --- Timers ---
        public DateTime LastTick { get; set; } = DateTime.UtcNow;
        public DateTime LastSeen { get; set; } = DateTime.UtcNow;
        public DateTime LastAutoOpen { get; set; } = DateTime.UtcNow;
        public DateTime LastEventCheck { get; set; } = DateTime.UtcNow;
        public DateTime EventEndTime { get; set; } = DateTime.UtcNow;
        public string ActiveEvent { get; set; } = string.Empty;

        // --- Stats ---
        public int ChestsOpened { get; set; }
        public long TotalGoldEarned { get; set; }
        public int TotalItemsSold { get; set; }
        public double TimePlayedSeconds { get; set; }

        // --- History ---
        public List<ChestOpenRecord> ChestHistory { get; set; } = new List<ChestOpenRecord>();

        // --- Locations ---
        public LocationId CurrentLocation { get; set; } = LocationId.Village;
        public List<LocationId> UnlockedLocations { get; set; } = new List<LocationId> { LocationId.Village };

        // --- Collections & Achievements ---
        public Dictionary<string, CollectionEntry> Collection { get; set; } = new Dictionary<string, CollectionEntry>();
        public Dictionary<string, DateTime> UnlockedAchievements { get; set; } = new Dictionary<string, DateTime>();

        // --- Inventory & Equipment ---
        public List<Item> Inventory { get; set; } = new List<Item>();
        public Dictionary<string, Item> EquippedItems { get; set; } = new Dictionary<string, Item>();

        // --- Prestige (Currency Only) ---
        public int SoulShards { get; set; } = 0;
        public int Rebirths { get; set; } = 0;

        // --- NEW: Prestige Shop ---
        public List<ShopItem> ShopStock { get; set; } = new List<ShopItem>();
        public DateTime ShopRefreshTime { get; set; } = DateTime.UtcNow.AddHours(24);

        // --- NEW: Mystery Boxes ---
        public PityCounter PityCounters { get; set; } = new PityCounter();
        public BoxLimits BoxLimits { get; set; } = new BoxLimits();
        public DateTime BoxLimitResetTime { get; set; } = DateTime.UtcNow.AddDays(1);
    }
}
