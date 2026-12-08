namespace LootGame.Models;

public enum LocationId { Village, Mine, Castle, Cave, Temple }

public class LocationDef
{
    public LocationId Id { get; set; }
    public string Name { get; set; } = "";
    public int UnlockCost { get; set; }
    public string Icon { get; set; } = "";
    public Rarity MinRarity { get; set; }
}

public static class Locations
{
    public static readonly LocationDef[] All = new LocationDef[]
    {
        new() { Id = LocationId.Village, Name = "Village Market", UnlockCost = 0, Icon = "🏘️", MinRarity = Rarity.Common },
        new() { Id = LocationId.Mine, Name = "Silver Mine", UnlockCost = 10000, Icon = "⛏️", MinRarity = Rarity.Uncommon },
        new() { Id = LocationId.Castle, Name = "Royal Castle", UnlockCost = 100000, Icon = "🏰", MinRarity = Rarity.Rare },
        new() { Id = LocationId.Cave, Name = "Dragon Cave", UnlockCost = 1000000, Icon = "🐉", MinRarity = Rarity.Epic },
        new() { Id = LocationId.Temple, Name = "Ancient Temple", UnlockCost = 10000000, Icon = "🛕", MinRarity = Rarity.Legendary }
    };
}
