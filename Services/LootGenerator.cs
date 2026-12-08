using System;
using System.Collections.Generic;
using System.Linq;
using LootGame.Models;

namespace LootGame.Services;

public class LootGenerator
{
    // FIX: Changed to Dictionary<Rarity, double> to support decimal weights
    private readonly Dictionary<Rarity, double> _weights = new()
    {
        { Rarity.Common, 50 }, { Rarity.Uncommon, 25 }, { Rarity.Rare, 15 },
        { Rarity.Epic, 7 }, { Rarity.Legendary, 2.5 }, { Rarity.Mythic, 0.5 }
    };

    private readonly Dictionary<Rarity, int> _values = new()
    {
        { Rarity.Common, 10 }, { Rarity.Uncommon, 50 }, { Rarity.Rare, 250 },
        { Rarity.Epic, 1000 }, { Rarity.Legendary, 5000 }, { Rarity.Mythic, 25000 }
    };

    private readonly Dictionary<Rarity, string> _emojis = new()
    {
        { Rarity.Common, "⚪" }, { Rarity.Uncommon, "🟢" }, { Rarity.Rare, "🔵" },
        { Rarity.Epic, "🟣" }, { Rarity.Legendary, "🟡" }, { Rarity.Mythic, "🔴" }
    };

    private readonly Dictionary<Rarity, string[]> _lootTable = new()
    {
        { Rarity.Common, new[] { "Rusty Dagger", "Wooden Shield", "Torn Cloak", "Stale Bread", "Copper Coin" } },
        { Rarity.Uncommon, new[] { "Iron Sword", "Leather Armor", "Silver Ring", "Health Potion", "Wolf Pelt" } },
        { Rarity.Rare, new[] { "Steel Longsword", "Mithril Helm", "Ruby Amulet", "Elven Bow", "Magic Scroll" } },
        { Rarity.Epic, new[] { "Enchanted Staff", "Dragon Scale Mail", "Phoenix Feather", "Void Crystal", "Soul Gem" } },
        { Rarity.Legendary, new[] { "Excalibur", "Crown of Kings", "Aegis of Light", "Thunder God's Hammer", "Immortal's Heart" } },
        { Rarity.Mythic, new[] { "Echo of the Ancients", "Tear of the Cosmos", "Fragment of the Void", "Chronos Shard", "Godslayer Blade" } }
    };

    private readonly Random _random = new();

    public Item GenerateLoot(LocationId location)
    {
        var locDef = Locations.All.First(l => l.Id == location);
        int minIndex = (int)locDef.MinRarity;

        var filteredWeights = _weights
            .Where(kvp => (int)kvp.Key >= minIndex)
            .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

        // FIX: Changed to double for accurate probability math
        double totalWeight = filteredWeights.Values.Sum();
        double roll = _random.NextDouble() * totalWeight;
        double cumulative = 0;

        Rarity rolledRarity = locDef.MinRarity;
        foreach (var kvp in filteredWeights)
        {
            cumulative += kvp.Value;
            if (roll <= cumulative)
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
