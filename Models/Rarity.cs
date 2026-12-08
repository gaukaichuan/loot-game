namespace LootGame.Models;

public enum Rarity { Common, Uncommon, Rare, Epic, Legendary, Mythic }

public static class RarityData
{
    public static readonly Dictionary<Rarity, string> Colors = new()
    {
        { Rarity.Common, "#9aa0a6" },
        { Rarity.Uncommon, "#40c057" },
        { Rarity.Rare, "#4dabf7" },
        { Rarity.Epic, "#cc5de8" },
        { Rarity.Legendary, "#ffd43b" },
        { Rarity.Mythic, "#ff6b6b" }
    };
}
