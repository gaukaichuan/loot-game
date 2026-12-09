using System;
using System.Collections.Generic;
using System.Linq;
using LootGame.Models;

namespace LootGame.Services
{
    public class LootGenerator
    {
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

        public readonly List<Item> SerialItems = new List<Item>
        {
            new Item { Name = "Rusty Iron Sword", Rarity = Rarity.Common, Value = 100, Emoji = "🗡️", Slot = "Weapon", SerialNumber = "MCM-C-000001", PassiveDescription = "+10 GPS", PassiveGpsBonus = 10 },
            new Item { Name = "Wooden Guardian Shield", Rarity = Rarity.Common, Value = 100, Emoji = "🛡️", Slot = "Armor", SerialNumber = "MCM-C-000002", PassiveDescription = "+1% Sell", PassiveSellBonus = 0.01 },
            new Item { Name = "Silver Fang Dagger", Rarity = Rarity.Uncommon, Value = 500, Emoji = "🗡️", Slot = "Weapon", SerialNumber = "MCM-U-000003", PassiveDescription = "+50 GPS", PassiveGpsBonus = 50 },
            new Item { Name = "Emerald Ring", Rarity = Rarity.Uncommon, Value = 500, Emoji = "💍", Slot = "Accessory", SerialNumber = "MCM-U-000004", PassiveDescription = "+2% Sell", PassiveSellBonus = 0.02 },
            new Item { Name = "Frostbite Staff", Rarity = Rarity.Rare, Value = 2500, Emoji = "🪄", Slot = "Weapon", SerialNumber = "MCM-R-000005", PassiveDescription = "+250 GPS", PassiveGpsBonus = 250 },
            new Item { Name = "Dragon Scale Armor", Rarity = Rarity.Rare, Value = 2500, Emoji = "🥋", Slot = "Armor", SerialNumber = "MCM-R-000006", PassiveDescription = "+5% Sell", PassiveSellBonus = 0.05 },
            new Item { Name = "Void Crystal Blade", Rarity = Rarity.Epic, Value = 10000, Emoji = "🗡️", Slot = "Weapon", SerialNumber = "MCM-E-000007", PassiveDescription = "+1000 GPS", PassiveGpsBonus = 1000 },
            new Item { Name = "Phoenix Feather", Rarity = Rarity.Epic, Value = 10000, Emoji = "🪶", Slot = "Accessory", SerialNumber = "MCM-E-000008", PassiveDescription = "+10% Sell", PassiveSellBonus = 0.10 },
            new Item { Name = "King's Excalibur", Rarity = Rarity.Legendary, Value = 50000, Emoji = "⚔️", Slot = "Weapon", SerialNumber = "MCM-L-000009", PassiveDescription = "+5000 GPS", PassiveGpsBonus = 5000 },
            new Item { Name = "Crown of Eternity", Rarity = Rarity.Legendary, Value = 50000, Emoji = "👑", Slot = "Artifact", SerialNumber = "MCM-L-000010", PassiveDescription = "+20% Sell", PassiveSellBonus = 0.20 },
            new Item { Name = "Infernal Demonblade", Rarity = Rarity.Mythic, Value = 250000, Emoji = "🗡️", Slot = "Weapon", SerialNumber = "MCM-M-000011", PassiveDescription = "+25000 GPS", PassiveGpsBonus = 25000 },
            new Item { Name = "Celestial Orb", Rarity = Rarity.Mythic, Value = 250000, Emoji = "🔮", Slot = "Artifact", SerialNumber = "MCM-M-000012", PassiveDescription = "+50% Sell", PassiveSellBonus = 0.50 },
            new Item { Name = "Golden Treasure Compass", Rarity = Rarity.Rare, Value = 2500, Emoji = "🧭", Slot = "Accessory", SerialNumber = "MCM-R-000013", PassiveDescription = "+1000 GPS", PassiveGpsBonus = 1000 },
            new Item { Name = "Chronos Pocket Watch", Rarity = Rarity.Epic, Value = 10000, Emoji = "⏳", Slot = "Accessory", SerialNumber = "MCM-E-000014", PassiveDescription = "+10% Sell", PassiveSellBonus = 0.10 },
            new Item { Name = "Ancient Dragon Egg", Rarity = Rarity.Legendary, Value = 50000, Emoji = "🥚", Slot = "Artifact", SerialNumber = "MCM-L-000015", PassiveDescription = "+10000 GPS", PassiveGpsBonus = 10000 },
            new Item { Name = "Forbidden Spellbook", Rarity = Rarity.Mythic, Value = 250000, Emoji = "📖", Slot = "Artifact", SerialNumber = "MCM-M-000016", PassiveDescription = "+50000 GPS", PassiveGpsBonus = 50000 },
            new Item { Name = "Wings of Rebirth", Rarity = Rarity.Legendary, Value = 50000, Emoji = "🪽", Slot = "Armor", SerialNumber = "MCM-L-000017", PassiveDescription = "+25% Sell", PassiveSellBonus = 0.25 },
            new Item { Name = "Shadow King's Skull", Rarity = Rarity.Mythic, Value = 250000, Emoji = "💀", Slot = "Artifact", SerialNumber = "MCM-M-000018", PassiveDescription = "+100000 GPS", PassiveGpsBonus = 100000 },
            new Item { Name = "Dragon Emperor's Crown", Rarity = Rarity.Mythic, Value = 250000, Emoji = "👑", Slot = "Armor", SerialNumber = "MCM-M-000019", PassiveDescription = "+100% Sell", PassiveSellBonus = 1.00 },
            new Item { Name = "Infinity Heart", Rarity = Rarity.Mythic, Value = 1000000, Emoji = "❤️‍🔥", Slot = "Artifact", SerialNumber = "MCM-M-000020", PassiveDescription = "+500k GPS & +200% Sell", PassiveGpsBonus = 500000, PassiveSellBonus = 2.00 }
        };

        private readonly Random _random = new Random();

        // --- UPDATED: Made public so Program.cs can access it ---
        public Dictionary<Rarity, double> GetDynamicWeights(int luckLevel)
        {
            double common = 50;
            double uncommon = 25;
            double rare = 15;
            double epic = 7;
            double legendary = 2.5;
            double mythic = 0.5;

            common = Math.Max(5, common - (luckLevel * 1.5));
            uncommon = Math.Max(5, uncommon - (luckLevel * 0.5));
            rare = rare + (luckLevel * 1.0);
            epic = epic + (luckLevel * 1.5);
            legendary = legendary + (luckLevel * 2.0);
            mythic = mythic + (luckLevel * 3.0);

            return new Dictionary<Rarity, double>
            {
                { Rarity.Common, common },
                { Rarity.Uncommon, uncommon },
                { Rarity.Rare, rare },
                { Rarity.Epic, epic },
                { Rarity.Legendary, legendary },
                { Rarity.Mythic, mythic }
            };
        }

        // --- NEW: Calculates exact percentages for the frontend ---
        public Dictionary<string, double> GetDropRates(int luckLevel, LocationId location)
        {
            var weights = GetDynamicWeights(luckLevel);
            var locDef = Locations.All.First(l => l.Id == location);
            int minIndex = (int)locDef.MinRarity;
            
            var filtered = weights.Where(kvp => (int)kvp.Key >= minIndex)
                                  .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
            double total = filtered.Values.Sum();
            
            return filtered.ToDictionary(
                kvp => kvp.Key.ToString(), 
                kvp => (kvp.Value / total) * 100
            );
        }

        public Item GenerateLoot(LocationId location, int serialHunterLevel, List<string> obtainedSerials)
        {
            double baseChance = 0.00000001;
            double skillBonus = serialHunterLevel * 0.0005;
            
            var availableSerials = SerialItems.Where(s => !obtainedSerials.Contains(s.SerialNumber)).ToList();

            if (availableSerials.Any() && _random.NextDouble() < (baseChance + skillBonus))
            {
                Item serialItem = availableSerials[_random.Next(availableSerials.Count)];
                return new Item
                {
                    Name = serialItem.Name, Rarity = serialItem.Rarity, Value = serialItem.Value,
                    Emoji = serialItem.Emoji, Slot = serialItem.Slot,
                    SerialNumber = serialItem.SerialNumber,
                    PassiveDescription = serialItem.PassiveDescription,
                    PassiveGpsBonus = serialItem.PassiveGpsBonus,
                    PassiveSellBonus = serialItem.PassiveSellBonus
                };
            }

            var locDef = Locations.All.First(l => l.Id == location);
            int minIndex = (int)locDef.MinRarity;
            
            var dynamicWeights = GetDynamicWeights(serialHunterLevel);
            var filteredWeights = dynamicWeights
                .Where(kvp => (int)kvp.Key >= minIndex)
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

            double totalWeight = filteredWeights.Values.Sum();
            double roll = _random.NextDouble() * totalWeight;
            double cumulative = 0;
            
            Rarity rolledRarity = locDef.MinRarity;
            foreach (var kvp in filteredWeights) 
            { 
                cumulative += kvp.Value; 
                if (roll <= cumulative) { rolledRarity = kvp.Key; break; } 
            }

            string[] items = _lootTable[rolledRarity];
            string itemName = items[_random.Next(items.Length)];
            string slot = "None";
            
            if (itemName.Contains("Sword") || itemName.Contains("Dagger") || itemName.Contains("Staff") || itemName.Contains("Bow") || itemName.Contains("Hammer") || itemName.Contains("Blade")) slot = "Weapon";
            else if (itemName.Contains("Shield") || itemName.Contains("Armor") || itemName.Contains("Helm") || itemName.Contains("Mail") || itemName.Contains("Cloak")) slot = "Armor";
            else if (itemName.Contains("Ring") || itemName.Contains("Amulet") || itemName.Contains("Feather") || itemName.Contains("Pelt")) slot = "Accessory";
            else if (itemName.Contains("Chalice") || itemName.Contains("Crystal") || itemName.Contains("Gem") || itemName.Contains("Heart") || itemName.Contains("Shard") || itemName.Contains("Echo") || itemName.Contains("Tear") || itemName.Contains("Fragment")) slot = "Artifact";

            return new Item { Name = itemName, Rarity = rolledRarity, Value = _values[rolledRarity], Emoji = _emojis[rolledRarity], Slot = slot };
        }

        public List<Item> GetAllPossibleItems()
        {
            List<Item> all = new List<Item>();
            foreach (var kvp in _lootTable) { foreach (var name in kvp.Value) { all.Add(new Item { Name = name, Rarity = kvp.Key, Value = _values[kvp.Key], Emoji = _emojis[kvp.Key] }); } }
            all.AddRange(SerialItems);
            return all.OrderByDescending(i => i.Rarity).ThenBy(i => i.Value).ToList();
        }
    }
}
