namespace LootGame.Models
{
    public record AchievementDef(string Id, string Name, string Icon, string Description);

    public static class Achievements
    {
        // MUST use 'new AchievementDef[]' to fix CS0826 compiler error
        public static readonly AchievementDef[] All = new AchievementDef[]
        {
            new AchievementDef("first_chest", "First Steps", "📦", "Open your first chest"),
            new AchievementDef("first_rare", "Something Shiny", "🔵", "Obtain a Rare item"),
            new AchievementDef("first_epic", "Epic Find", "🟣", "Obtain an Epic item"),
            new AchievementDef("first_legendary", "Legendary!", "🟡", "Obtain a Legendary item"),
            new AchievementDef("first_mythic", "Beyond Understanding", "🔴", "Obtain a Mythic item"),
            new AchievementDef("hoarder_10k", "Hoarder", "💰", "Hold 10,000g at once"),
            new AchievementDef("hoarder_100k", "Dragon's Hoard", "🐉", "Hold 100,000g at once"),
            new AchievementDef("chestaholic_100", "Chestaholic", "🏆", "Open 100 chests"),
            new AchievementDef("rich_1m", "Millionaire", "👑", "Earn 1,000,000g total"),
            new AchievementDef("collector_10", "Collector", "📚", "Discover 10 unique items")
        };
    }
}
