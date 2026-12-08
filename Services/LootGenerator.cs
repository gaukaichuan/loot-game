using System;
using System.Collections.Generic;
using System.Linq;
using LootGame.Models;

namespace LootGame.Services
{
    public class LootGenerator
    {
        private readonly Dictionary<Rarity, double> _weights = new Dictionary<Rarity, double>
        {
            { Rarity.Common, 50 }, { Rarity.Uncommon, 25 }, { Rarity.Rare, 15 },
            { Rarity.Epic, 7 }, { Rarity.Legendary, 2.5 }, { Rarity.Mythic, 0.5 }
        };

        private readonly Dictionary<Rarity, int> _values = new Dictionary<Rarity, int>
        {
            { Rarity.Common, 10 }, { Rarity.Uncommon, 50 }, { Rarity.Rare, 250 },
            { Rarity.Epic, 1000 }, { Rarity.Legendary, 5000 }, { Rarity.Mythic, 25000 }
        };

        private readonly Dictionary<Rarity, string> _emojis = new Dictionary<Rarity, string>
        {
            { Rarity.Common, "⚪" }, { Rarity.Uncommon, "🟢" }, { Rarity.Rare, "🔵" },
            { Rarity.Epic, "🟣" }, { Rarity.Legendary, "🟡" }, { Rarity.Mythic, "🔴" }
        };

        private readonly Dictionary<Rarity, string[]> _lootTable = new Dictionary<Rarity, string[]>
        {
            { Rarity.Common, new string[] { "Rusty Dagger", "Wooden Shield", "Torn Cloak", "Stale Bread", "Copper Coin" } },
            { Rarity.Uncommon, new string[] { "Iron Sword", "Leather Armor", "Silver Ring", "Health Potion", "Wolf Pelt" } },
            { Rarity.Rare, new string[] { "Steel Longsword", "Mithril Helm", "Ruby Amulet", "Elven Bow", "Magic Scroll" } },
            { Rarity.Epic, new string[] { "Enchanted Staff", "Dragon Scale Mail", "Phoenix Feather", "Void Crystal", "Soul Gem" } },
            { Rarity.Legendary, new string[] { "Excalibur", "Crown of Kings", "Aegis of Light", "Thunder God's Hammer", "Immortal's Heart" } },
            { Rarity.Mythic, new string[] { "Echo of the Ancients", "Tear of the Cosmos", "Fragment of the Void", "Chronos Shard", "Godslayer Blade" } }
        };

        private readonly Random _random = new Random();

        public Item GenerateLoot(LocationId location)
        {
            var locDef = Locations.All.First(l => l.Id == location);
            int minIndex = (int)locDef.MinRarity;

            var filteredWeights = _weights
                .Where(kvp => (int)kvp.Key >= minIndex)
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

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
            
            // Assign Slot based on item name (Simple logic)
            string slot = "None";
            if (itemName.Contains("Sword") || itemName.Contains("Dagger") || itemName.Contains("Staff") || itemName.Contains("Bow") || itemName.Contains("Hammer") || itemName.Contains("Blade")) slot = "Weapon";
            else if (itemName.Contains("Shield") || itemName.Contains("Armor") || itemName.Contains("Helm") || itemName.Contains("Mail") || itemName.Contains("Cloak")) slot = "Armor";
            else if (itemName.Contains("Ring") || itemName.Contains("Amulet") || itemName.Contains("Feather") || itemName.Contains("Pelt")) slot = "Accessory";
            else if (itemName.Contains("Chalice") || itemName.Contains("Crystal") || itemName.Contains("Gem") || itemName.Contains("Heart") || itemName.Contains("Shard") || itemName.Contains("Echo") || itemName.Contains("Tear") || itemName.Contains("Fragment")) slot = "Artifact";

            return new Item
            {
                Name = itemName,
                Rarity = rolledRarity,
                Value = _values[rolledRarity],
                Emoji = _emojis[rolledRarity],
                Slot = slot
            };
        }
    }
}
