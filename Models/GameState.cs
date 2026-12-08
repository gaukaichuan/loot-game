namespace LootGame.Models;

// NEW: A proper class to hold collection data (Tuples cannot be saved to JSON)
public class CollectionEntry
{
    public Rarity Rarity { get; set; }
    public DateTime FirstFound { get; set; }
    public int Count { get; set; }
}

public class GameState
{
    // Player
    public int Gold { get; set; } = 100;
    public int GoldPerSecond { get; set; } = 1;
    public double SellMultiplier { get; set; } = 1.0;
    public int AutoCollectorLevel { get; set; }
    public int MerchantSkillLevel { get; set; }
    public DateTime LastTick { get; set; } = DateTime.UtcNow;
    public DateTime LastSeen { get; set; } = DateTime.UtcNow;

    // Stats
    public int ChestsOpened { get; set; }
    public long TotalGoldEarned { get; set; }
    public int TotalItemsSold { get; set; }
    public double TimePlayedSeconds { get; set; }

    // Settings
    public bool AutoSellCommon { get; set; }

    // Collection: Changed from Tuple to CollectionEntry class
    public Dictionary<string, CollectionEntry> Collection { get; set; } = new();

    // Achievements: id -> unlocked at
    public Dictionary<string, DateTime> UnlockedAchievements { get; set; } = new();

    // Inventory
    public List<Item> Inventory { get; set; } = new();

    // --- NEW: Automation & Events ---
    public int AutoOpenLevel { get; set; } = 0; // 0 = off, 1+ = seconds between auto-opens
    public DateTime LastAutoOpen { get; set; } = DateTime.UtcNow;
    
    public string ActiveEvent { get; set; } = string.Empty; // "Frenzy", "Lucky", "None"
    public DateTime EventEndTime { get; set; } = DateTime.UtcNow;
    public DateTime LastEventCheck { get; set; } = DateTime.UtcNow;
}
