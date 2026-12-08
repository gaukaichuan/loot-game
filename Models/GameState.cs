namespace LootGame.Models;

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

    // Collection: item name -> (rarity, first found, count)
    public Dictionary<string, (Rarity Rarity, DateTime FirstFound, int Count)> Collection { get; set; } = new();

    // Achievements: id -> unlocked at
    public Dictionary<string, DateTime> UnlockedAchievements { get; set; } = new();

    // Inventory
    public List<Item> Inventory { get; set; } = new();
}
