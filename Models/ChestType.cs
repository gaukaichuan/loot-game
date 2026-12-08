namespace LootGame.Models;

public enum ChestType { Wooden, Silver, Diamond }

public static class ChestTypeData
{
    public static readonly Dictionary<ChestType, int> Costs = new()
    {
        { ChestType.Wooden, 50 }, { ChestType.Silver, 250 }, { ChestType.Diamond, 2000 }
    };

    public static readonly Dictionary<ChestType, Rarity> MinRarity = new()
    {
        { ChestType.Wooden, Rarity.Common },
        { ChestType.Silver, Rarity.Rare },
        { ChestType.Diamond, Rarity.Gold }
    };
}
