using System;
using System.Collections.Generic;
using System.Linq;
using LootGame.Models;

namespace LootGame.Services;

public class LootGenerator
{
    private readonly Dictionary<Rarity, int> _weights = new()
    {
        { Rarity.Common, 60 }, { Rarity.Rare, 25 }, { Rarity.Gold, 10 },
        { Rarity.Mythic, 4 }, { Rarity.Mysterious, 1 }
    };

    private readonly Dictionary<Rarity, int> _values = new()
    {
        { Rarity.Common, 10 }, { Rarity.Rare, 50 }, { Rarity.Gold, 250 },
        { Rarity.Mythic, 1200 }, { Rarity.Mysterious, 5000 }
    };

    private readonly Dictionary<Rarity, string> _emojis = new()
    {
        { Rarity.Common, "⚪" }, { Rarity.Rare, "🔵" }, { Rarity.Gold, "🟡" },
        { Rarity.Mythic, "🟣" }, { Rarity.Mysterious, "🔴" }
    };

    private readonly Dictionary<Rarity, string[]> _lootTable = new()
    {
        { Rarity.Common, new[] { "Rusty Dagger", "Wooden Shield", "Torn Cloak", "Stale Bread", "Copper Coin" } },
        { Rarity.Rare, new[] { "Steel Sword", "Iron Helm", "Silver Ring", "Health Potion", "Leather Boots" } },
        { Rarity.Gold, new[] { "Enchanted Staff", "Mithril Chainmail", "Ruby Amulet", "Golden Chalice", "Phoenix Feather" } },
        { Rarity.Mythic, new[] { "Dragonbone Axe", "Crown of Stars", "Voidwalker Boots", "Soulreaver Blade", "Aegis of Light" } },
        { Rarity.Mysterious, new[] { "Echo of the Ancients", "Tear of the Cosmos", "Fragment of the Void", "Whispering Orb", "Chronos Shard" } }
    };

    private readonly Random _random = new();

    public Item GenerateLoot(ChestType chest = ChestType.Wooden)
    {
        var minRarity = ChestTypeData.MinRarity[chest];
        int minIndex = (int)minRarity;

        // Filter weights to only include rarities >= minRarity
        var filteredWeights = _weights
            .Where(kvp => (int)kvp.Key >= minIndex)
            .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

        int totalWeight = filteredWeights.Values.Sum();
        int roll = _random.Next(totalWeight);
        int cumulative = 0;

        Rarity rolledRarity = minRarity;
        foreach (var kvp in filteredWeights)
        {
            cumulative += kvp.Value;
            if (roll < cumulative)
            {
                rolledRarity = kvp.Key;
                break;
            }
        }

        string[] items = _lootTable[rolledRarity];
        string itemName = items[_random.Next(items.Length)];

        return new Item
        {
            Name = itemName,
            Rarity = rolledRarity,
            Value = _values[rolledRarity],
            Emoji = _emojis[rolledRarity]
        };
    }
}
