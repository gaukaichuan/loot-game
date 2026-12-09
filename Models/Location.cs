namespace LootGame.Models
{
    public enum LocationId
    {
        Village,
        Forest,
        Mine,
        Castle,
        DragonLair
    }

    public class Location
    {
        public LocationId Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public int UnlockCost { get; set; }
        public Rarity MinRarity { get; set; }
    }

    public static class Locations
    {
        public static readonly Location[] All = new Location[]
        {
            new Location { Id = LocationId.Village, Name = "Village", Icon = "🏘️", UnlockCost = 0, MinRarity = Rarity.Common },
            new Location { Id = LocationId.Forest, Name = "Dark Forest", Icon = "🌲", UnlockCost = 500, MinRarity = Rarity.Uncommon },
            new Location { Id = LocationId.Mine, Name = "Crystal Mine", Icon = "⛏️", UnlockCost = 2000, MinRarity = Rarity.Rare },
            new Location { Id = LocationId.Castle, Name = "Royal Castle", Icon = "🏰", UnlockCost = 10000, MinRarity = Rarity.Epic },
            new Location { Id = LocationId.DragonLair, Name = "Dragon's Lair", Icon = "🐉", UnlockCost = 50000, MinRarity = Rarity.Legendary }
        };
    }
}
