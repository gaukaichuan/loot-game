namespace LootGame.Models
{
    public record AchievementDef(string Id, string Name, string Icon, string Description);

    public static class Achievements
    {
        // FIX: Explicitly typed array to prevent CS0826 compiler error
        public static readonly AchievementDef[] All = new AchievementDef[]
        {
            new("first_chest",      "First Steps",        "📦", "Open your first chest"),
            new("first_rare",       "Something Shiny",    "🔵", "Obtain a Rare item"),
            new("first_gold",       "Golden Touch",       "🟡", "Obtain a Gold item"),
            new("first_mythic",     "Legendary!",         "🟣", "Obtain a Mythic item"),
            new("first_mysterious", "Beyond Understanding","🔴", "Obtain a Mysterious item"),
            new("hoarder_10k",      "Hoarder",            "💰", "Hold 10,000g at once"),
            new("hoarder_100k",     "Dragon's Hoard",     "🐉", "Hold 100,000g at once"),
            new("chestaholic_100",  "Chestaholic",        "🏆", "Open 100 chests"),
            new("rich_1m",          "Millionaire",        "👑", "Earn 1,000,000g total"),
            new("collector_10",     "Collector",          "📚", "Discover 10 unique items"),
        };
    }
}
