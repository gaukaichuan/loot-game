using System;
using System.Collections.Generic;
using System.Linq;
using LootGame.Models;

namespace LootGame.Services
{
    public class LootGenerator
    {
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
            { Rarity.Common, new[] { "Rusty Dagger","Wooden Shield","Torn Cloak","Stale Bread","Copper Coin" } },
            { Rarity.Uncommon, new[] { "Iron Sword","Leather Armor","Silver Ring","Health Potion","Wolf Pelt" } },
            { Rarity.Rare, new[] { "Steel Longsword","Mithril Helm","Ruby Amulet","Elven Bow","Magic Scroll" } },
            { Rarity.Epic, new[] { "Enchanted Staff","Dragon Scale Mail","Phoenix Feather","Void Crystal","Soul Gem" } },
            { Rarity.Legendary, new[] { "Excalibur","Crown of Kings","Aegis of Light","Thunder God's Hammer","Immortal's Heart" } },
            { Rarity.Mythic, new[] { "Echo of the Ancients","Tear of the Cosmos","Fragment of the Void","Chronos Shard","Godslayer Blade" } }
        };

        public readonly List<Item> SerialItems = new();
        public readonly List<Item> SecretItems = new();
        private readonly Random _random = new Random();

        public LootGenerator()
        {
            BuildOriginal20();
            BuildExpansion100();
            BuildSecrets5();
        }

        // ---- helper to add a serial with a typed passive ----
        private void Add(string id, string name, Rarity r, int value, string emoji, string slot,
                         SerialStat stat, double amount)
        {
            SerialItems.Add(new Item
            {
                Name = name, Rarity = r, Value = value, Emoji = emoji, Slot = slot, SerialNumber = id,
                Passives = new Dictionary<SerialStat, double> { { stat, amount } },
                PassiveDescription = FormatPassive(stat, amount)
            });
        }

        private static string FormatPassive(SerialStat s, double a)
        {
            int pct = (int)Math.Round(a * 100);
            return s switch
            {
                SerialStat.Gps => $"+{pct}% Passive Gold",
                SerialStat.Sell => $"+{pct}% Sell Value",
                SerialStat.AllEarnings => $"+{pct}% All Earnings",
                SerialStat.Luck => $"+{pct}% Luck",
                SerialStat.DropRate => $"+{pct}% High-Rarity Drop",
                SerialStat.ChestSpeed => $"+{pct}% Chest Speed",
                SerialStat.DoubleLoot => $"+{pct}% Double Loot",
                SerialStat.BonusChest => $"+{pct}% Bonus Chest",
                SerialStat.SerialDiscovery => $"+{pct}% Serial Discovery",
                _ => ""
            };
        }

        // ---- ORIGINAL 20 (kept, converted to typed stats) ----
        private void BuildOriginal20()
        {
            SerialItems.Add(SerialItem("MCM-C-000001","Rusty Iron Sword",Rarity.Common,100,"🪝","Weapon",SerialStat.Gps,0.01));
            SerialItems.Add(SerialItem("MCM-C-000002","Wooden Guardian Shield",Rarity.Common,100,"🛡️","Armor",SerialStat.Sell,0.01));
            SerialItems.Add(SerialItem("MCM-U-000003","Silver Fang Dagger",Rarity.Uncommon,500,"🦷","Weapon",SerialStat.Gps,0.02));
            SerialItems.Add(SerialItem("MCM-U-000004","Emerald Ring",Rarity.Uncommon,500,"💚","Accessory",SerialStat.Sell,0.02));
            SerialItems.Add(SerialItem("MCM-R-000005","Frostbite Staff",Rarity.Rare,2500,"❄️🪄","Weapon",SerialStat.Gps,0.03));
            SerialItems.Add(SerialItem("MCM-R-000006","Dragon Scale Armor",Rarity.Rare,2500,"🐉🛡️","Armor",SerialStat.Sell,0.03));
            SerialItems.Add(SerialItem("MCM-E-000007","Void Crystal Blade",Rarity.Epic,10000,"🌌🗡️","Weapon",SerialStat.Gps,0.05));
            SerialItems.Add(SerialItem("MCM-E-000008","Phoenix Feather",Rarity.Epic,10000,"🪶","Accessory",SerialStat.Sell,0.05));
            SerialItems.Add(SerialItem("MCM-L-000009","King's Excalibur",Rarity.Legendary,50000,"👑⚔️","Weapon",SerialStat.Gps,0.08));
            SerialItems.Add(SerialItem("MCM-L-000010","Crown of Eternity",Rarity.Legendary,50000,"♾️👑","Artifact",SerialStat.Sell,0.08));
            SerialItems.Add(SerialItem("MCM-M-000011","Infernal Demonblade",Rarity.Mythic,250000,"😈🗡️","Weapon",SerialStat.Gps,0.12));
            SerialItems.Add(SerialItem("MCM-M-000012","Celestial Orb",Rarity.Mythic,250000,"🌟🔮","Artifact",SerialStat.Sell,0.12));
            SerialItems.Add(SerialItem("MCM-R-000013","Golden Treasure Compass",Rarity.Rare,2500,"🧭✨","Accessory",SerialStat.Luck,0.02));
            SerialItems.Add(SerialItem("MCM-E-000014","Chronos Pocket Watch",Rarity.Epic,10000,"🕰️","Accessory",SerialStat.ChestSpeed,0.03));
            SerialItems.Add(SerialItem("MCM-L-000015","Ancient Dragon Egg",Rarity.Legendary,50000,"🥚🔥","Artifact",SerialStat.DoubleLoot,0.02));
            SerialItems.Add(SerialItem("MCM-M-000016","Forbidden Spellbook",Rarity.Mythic,250000,"📕🔒","Artifact",SerialStat.SerialDiscovery,0.05));
            SerialItems.Add(SerialItem("MCM-L-000017","Wings of Rebirth",Rarity.Legendary,50000,"🦅✨","Armor",SerialStat.BonusChest,0.02));
            SerialItems.Add(SerialItem("MCM-M-000018","Shadow King's Skull",Rarity.Mythic,250000,"💀👑","Artifact",SerialStat.Gps,0.15));
            SerialItems.Add(SerialItem("MCM-M-000019","Dragon Emperor's Crown",Rarity.Mythic,250000,"🐲👑","Armor",SerialStat.Sell,0.15));
            SerialItems.Add(SerialItem("MCM-M-000020","Infinity Heart",Rarity.Mythic,1000000,"♾️❤️‍🔥","Artifact",SerialStat.AllEarnings,0.10));
        }

        private Item SerialItem(string id,string name,Rarity r,int v,string e,string slot,SerialStat s,double a)
            => new Item { Name=name, Rarity=r, Value=v, Emoji=e, Slot=slot, SerialNumber=id,
                          Passives=new(){ {s,a} }, PassiveDescription=FormatPassive(s,a) };

        // ---- EXPANSION 100 (SER-0021 .. SER-0120) ----
        private void BuildExpansion100()
        {
            // Section 1: Legendary treasures (0021-0040)
            Add("SER-0021","Golden Pharaoh Crown",Rarity.Legendary,60000,"👑","Artifact",SerialStat.AllEarnings,0.10);
            Add("SER-0022","Dragon King's Heart",Rarity.Legendary,60000,"❤️‍🔥","Artifact",SerialStat.DropRate,0.05);
            Add("SER-0023","Eternal Fortune Coin",Rarity.Legendary,60000,"🪙","Accessory",SerialStat.Sell,0.15);
            Add("SER-0024","Celestial Treasure Map",Rarity.Legendary,60000,"🗺️","Artifact",SerialStat.Sell,0.10);
            Add("SER-0025","Royal Merchant Ring",Rarity.Legendary,60000,"💍","Accessory",SerialStat.Sell,0.12);
            Add("SER-0026","Phoenix Feather",Rarity.Legendary,60000,"🪶","Accessory",SerialStat.DoubleLoot,0.05);
            Add("SER-0027","Ancient King's Scepter",Rarity.Legendary,60000,"🔱","Weapon",SerialStat.Gps,0.10);
            Add("SER-0028","Emerald Dragon Scale",Rarity.Legendary,60000,"🐉","Armor",SerialStat.DropRate,0.08);
            Add("SER-0029","Golden Hourglass",Rarity.Legendary,60000,"⌛","Artifact",SerialStat.ChestSpeed,0.10);
            Add("SER-0030","Imperial Treasure Key",Rarity.Legendary,60000,"🗝️","Accessory",SerialStat.BonusChest,0.05);
            Add("SER-0031","Titan's Golden Hammer",Rarity.Legendary,60000,"🔨","Weapon",SerialStat.Sell,0.12);
            Add("SER-0032","Crystal Fortune Ball",Rarity.Legendary,60000,"🔮","Artifact",SerialStat.Luck,0.08);
            Add("SER-0033","Royal Treasure Compass",Rarity.Legendary,60000,"🧭","Accessory",SerialStat.SerialDiscovery,0.10);
            Add("SER-0034","Angel's Golden Halo",Rarity.Legendary,60000,"😇","Artifact",SerialStat.AllEarnings,0.05);
            Add("SER-0035","Midnight Diamond",Rarity.Legendary,60000,"💎","Accessory",SerialStat.Luck,0.15);
            Add("SER-0036","Dragon Emperor Medal",Rarity.Legendary,60000,"🎖️","Artifact",SerialStat.Sell,0.10);
            Add("SER-0037","Sacred Treasure Scroll",Rarity.Legendary,60000,"📜","Artifact",SerialStat.Sell,0.10);
            Add("SER-0038","Golden Griffin Statue",Rarity.Legendary,60000,"🦅","Artifact",SerialStat.Gps,0.08);
            Add("SER-0039","Eternal King's Crown",Rarity.Legendary,60000,"👑","Artifact",SerialStat.AllEarnings,0.15);
            Add("SER-0040","Divine Treasure Orb",Rarity.Legendary,60000,"🌐","Artifact",SerialStat.DropRate,0.05);

            // Section 2: Mythical & magical (0041-0060)
            Add("SER-0041","Void Crystal",Rarity.Mythic,250000,"🔮","Artifact",SerialStat.Luck,0.15);
            Add("SER-0042","Starfall Pendant",Rarity.Mythic,250000,"🌠","Accessory",SerialStat.Sell,0.10);
            Add("SER-0043","Moonlight Amulet",Rarity.Mythic,250000,"🌙","Accessory",SerialStat.Gps,0.12);
            Add("SER-0044","Soulbound Grimoire",Rarity.Mythic,250000,"📖","Artifact",SerialStat.Gps,0.10);
            Add("SER-0045","Infinity Gem",Rarity.Mythic,250000,"💠","Artifact",SerialStat.DropRate,0.05);
            Add("SER-0046","Arcane Spellbook",Rarity.Mythic,250000,"🪄","Weapon",SerialStat.Sell,0.15);
            Add("SER-0047","Astral Dragon Eye",Rarity.Mythic,250000,"👁️","Artifact",SerialStat.Luck,0.10);
            Add("SER-0048","Timekeeper's Watch",Rarity.Mythic,250000,"⏰","Accessory",SerialStat.Gps,0.20);
            Add("SER-0049","Forbidden Magic Wand",Rarity.Mythic,250000,"✨","Weapon",SerialStat.Sell,0.10);
            Add("SER-0050","Cosmic Energy Core",Rarity.Mythic,250000,"☄️","Artifact",SerialStat.AllEarnings,0.15);
            Add("SER-0051","Shadow Phoenix Wing",Rarity.Mythic,250000,"🪽","Armor",SerialStat.ChestSpeed,0.10);
            Add("SER-0052","Eternal Flame Crystal",Rarity.Mythic,250000,"🔥","Artifact",SerialStat.Sell,0.12);
            Add("SER-0053","Nebula Crown",Rarity.Mythic,250000,"🌌","Artifact",SerialStat.Luck,0.10);
            Add("SER-0054","Frozen Soul Stone",Rarity.Mythic,250000,"❄️","Artifact",SerialStat.Sell,0.10);
            Add("SER-0055","Celestial Dragon Orb",Rarity.Mythic,250000,"🐲","Artifact",SerialStat.Sell,0.15);
            Add("SER-0056","Dimension Shard",Rarity.Mythic,250000,"🌀","Artifact",SerialStat.DoubleLoot,0.05);
            Add("SER-0057","Witch's Lucky Cauldron",Rarity.Mythic,250000,"🧙","Artifact",SerialStat.Luck,0.12);
            Add("SER-0058","Universe Fragment",Rarity.Mythic,250000,"🌠","Artifact",SerialStat.Gps,0.20);
            Add("SER-0059","Chaos Magic Stone",Rarity.Mythic,250000,"🎲","Artifact",SerialStat.Luck,0.10);
            Add("SER-0060","Godslayer Relic",Rarity.Mythic,250000,"⚔️","Weapon",SerialStat.AllEarnings,0.10);

            // Section 3: Ancient & mysterious (0061-0080)
            Add("SER-0061","Lost Atlantis Trident",Rarity.Epic,12000,"🔱","Weapon",SerialStat.Gps,0.15);
            Add("SER-0062","Mummy's Golden Scarab",Rarity.Epic,12000,"🪲","Accessory",SerialStat.Sell,0.10);
            Add("SER-0063","Ancient Pyramid Idol",Rarity.Epic,12000,"🗿","Artifact",SerialStat.Gps,0.12);
            Add("SER-0064","Cursed Treasure Skull",Rarity.Epic,12000,"💀","Artifact",SerialStat.Sell,0.15);
            Add("SER-0065","Forgotten King's Ring",Rarity.Epic,12000,"💍","Accessory",SerialStat.DropRate,0.08);
            Add("SER-0066","Sunken Treasure Pearl",Rarity.Epic,12000,"🦪","Accessory",SerialStat.Sell,0.10);
            Add("SER-0067","Ancient Dragon Fossil",Rarity.Epic,12000,"🦴","Artifact",SerialStat.DropRate,0.05);
            Add("SER-0068","Lost Civilization Tablet",Rarity.Epic,12000,"🪨","Artifact",SerialStat.Sell,0.15);
            Add("SER-0069","Temple Guardian Mask",Rarity.Epic,12000,"🎭","Armor",SerialStat.BonusChest,0.10);
            Add("SER-0070","Sacred Golden Lotus",Rarity.Epic,12000,"🪷","Artifact",SerialStat.Luck,0.12);
            Add("SER-0071","Tomb of Eternal Wisdom",Rarity.Epic,12000,"⚰️","Artifact",SerialStat.Gps,0.15);
            Add("SER-0072","Abyssal Treasure Anchor",Rarity.Epic,12000,"⚓","Weapon",SerialStat.Sell,0.10);
            Add("SER-0073","Ancient War Drum",Rarity.Epic,12000,"🥁","Artifact",SerialStat.Gps,0.15);
            Add("SER-0074","Forgotten Treasure Chest",Rarity.Epic,12000,"🧰","Artifact",SerialStat.BonusChest,0.05);
            Add("SER-0075","Serpent King's Fang",Rarity.Epic,12000,"🐍","Weapon",SerialStat.DropRate,0.10);
            Add("SER-0076","Eternal Sandstone",Rarity.Epic,12000,"🏜️","Artifact",SerialStat.Sell,0.10);
            Add("SER-0077","Atlantis Crown Jewel",Rarity.Epic,12000,"👑","Artifact",SerialStat.Sell,0.15);
            Add("SER-0078","Guardian of Time Statue",Rarity.Epic,12000,"🗽","Artifact",SerialStat.ChestSpeed,0.10);
            Add("SER-0079","Lost Empire Coin",Rarity.Epic,12000,"🪙","Accessory",SerialStat.AllEarnings,0.20);
            Add("SER-0080","Ancient World Key",Rarity.Epic,12000,"🗝️","Accessory",SerialStat.DropRate,0.05);

            // Section 4: Technology & futuristic (0081-0100)
            Add("SER-0081","Quantum Treasure Chip",Rarity.Legendary,60000,"🔌","Artifact",SerialStat.Sell,0.10);
            Add("SER-0082","Cybernetic Fortune Core",Rarity.Legendary,60000,"🤖","Artifact",SerialStat.Gps,0.20);
            Add("SER-0083","Holographic Crown",Rarity.Legendary,60000,"👓","Artifact",SerialStat.DropRate,0.10);
            Add("SER-0084","AI Merchant Processor",Rarity.Legendary,60000,"🧠","Artifact",SerialStat.Sell,0.20);
            Add("SER-0085","Nano Gold Generator",Rarity.Legendary,60000,"⚙️","Artifact",SerialStat.Gps,0.15);
            Add("SER-0086","Quantum Hourglass",Rarity.Legendary,60000,"⏳","Artifact",SerialStat.Gps,0.15);
            Add("SER-0087","Galactic Treasure Scanner",Rarity.Legendary,60000,"📡","Artifact",SerialStat.SerialDiscovery,0.10);
            Add("SER-0088","Plasma Diamond",Rarity.Legendary,60000,"💎","Accessory",SerialStat.Sell,0.15);
            Add("SER-0089","Digital Fortune Cube",Rarity.Legendary,60000,"🎲","Artifact",SerialStat.Luck,0.08);
            Add("SER-0090","Cyber Dragon Core",Rarity.Legendary,60000,"🐉","Artifact",SerialStat.DropRate,0.10);
            Add("SER-0091","Neural Luck Engine",Rarity.Legendary,60000,"🧬","Artifact",SerialStat.Luck,0.12);
            Add("SER-0092","Hyperdrive Battery",Rarity.Legendary,60000,"🔋","Artifact",SerialStat.ChestSpeed,0.20);
            Add("SER-0093","Infinity Processor",Rarity.Legendary,60000,"💾","Artifact",SerialStat.AllEarnings,0.10);
            Add("SER-0094","Stellar Energy Capsule",Rarity.Legendary,60000,"🚀","Artifact",SerialStat.Gps,0.15);
            Add("SER-0095","Quantum Reality Shard",Rarity.Legendary,60000,"🔷","Artifact",SerialStat.DoubleLoot,0.05);
            Add("SER-0096","Robotic Treasure Arm",Rarity.Legendary,60000,"🦾","Weapon",SerialStat.Sell,0.15);
            Add("SER-0097","Galactic Emperor Badge",Rarity.Legendary,60000,"🛡️","Armor",SerialStat.Sell,0.10);
            Add("SER-0098","AI Fortune Assistant",Rarity.Legendary,60000,"🤝","Artifact",SerialStat.Gps,0.10);
            Add("SER-0099","Omega Reactor",Rarity.Legendary,60000,"☢️","Artifact",SerialStat.Sell,0.20);
            Add("SER-0100","Universal Data Crystal",Rarity.Legendary,60000,"💿","Artifact",SerialStat.DropRate,0.10);

            // Section 5: Ultimate & divine (0101-0120)
            Add("SER-0101","Excalibur of Fortune",Rarity.Mythic,250000,"⚔️","Weapon",SerialStat.AllEarnings,0.20);
            Add("SER-0102","Crown of the Immortal",Rarity.Mythic,250000,"👑","Artifact",SerialStat.DropRate,0.15);
            Add("SER-0103","Heart of the Universe",Rarity.Mythic,250000,"💖","Artifact",SerialStat.Gps,0.25);
            Add("SER-0104","The Golden Singularity",Rarity.Mythic,250000,"🌟","Artifact",SerialStat.Luck,0.20);
            Add("SER-0105","God's Treasure Vault",Rarity.Mythic,250000,"🏦","Artifact",SerialStat.BonusChest,0.15);
            Add("SER-0106","Eternal Phoenix Crown",Rarity.Mythic,250000,"🔥","Artifact",SerialStat.DoubleLoot,0.10);
            Add("SER-0107","The First Dragon Egg",Rarity.Mythic,250000,"🥚","Artifact",SerialStat.Luck,0.20);
            Add("SER-0108","Infinity Treasure Key",Rarity.Mythic,250000,"🗝️","Accessory",SerialStat.Sell,0.20);
            Add("SER-0109","Celestial Emperor's Throne",Rarity.Mythic,250000,"🪑","Artifact",SerialStat.AllEarnings,0.25);
            Add("SER-0110","The Last Wish Crystal",Rarity.Mythic,250000,"🔮","Artifact",SerialStat.Sell,0.15);
            Add("SER-0111","Absolute Fortune Relic",Rarity.Mythic,250000,"🏆","Artifact",SerialStat.Sell,0.20);
            Add("SER-0112","World Ender Artifact",Rarity.Mythic,250000,"🌋","Artifact",SerialStat.DropRate,0.15);
            Add("SER-0113","Divine Time Machine",Rarity.Mythic,250000,"🕰️","Artifact",SerialStat.Gps,0.25);
            Add("SER-0114","Omniscient Eye",Rarity.Mythic,250000,"👁️","Artifact",SerialStat.SerialDiscovery,0.20);
            Add("SER-0115","The Millionaire's Soul",Rarity.Mythic,250000,"💫","Artifact",SerialStat.Gps,0.30);
            Add("SER-0116","Eternal Cosmos Stone",Rarity.Mythic,250000,"🪐","Artifact",SerialStat.Sell,0.15);
            Add("SER-0117","Reality Breaker Crown",Rarity.Mythic,250000,"💥","Artifact",SerialStat.Sell,0.20);
            Add("SER-0118","The Creator's Treasure",Rarity.Mythic,250000,"🌍","Artifact",SerialStat.AllEarnings,0.25);
            Add("SER-0119","Absolute Zero Diamond",Rarity.Mythic,250000,"❄️","Accessory",SerialStat.Sell,0.20);
            Add("SER-0120","The Ultimate Fortune",Rarity.Mythic,250000,"♾️","Artifact",SerialStat.Luck,0.30);
        }

        // ---- SECRET 5 (SER-0121 .. SER-0125) — NOT in random pool ----
        private void BuildSecrets5()
        {
            SecretItems.Add(Secret("SER-0121","The Forgotten One","Open 100,000 chests",SerialStat.AllEarnings,0.30));
            SecretItems.Add(Secret("SER-0122","Golden Billionaire","Accumulate 1 billion gold",SerialStat.Gps,0.30));
            SecretItems.Add(Secret("SER-0123","The Immortal Merchant","Reach Prestige Level 100",SerialStat.Sell,0.30));
            SecretItems.Add(Secret("SER-0124","Lucky Number 777","Discover 777 serial items",SerialStat.Luck,0.30));
            SecretItems.Add(Secret("SER-0125","Chest Destroyer","Open 1 million chests",SerialStat.SerialDiscovery,0.30));
        }
        private Item Secret(string id,string name,string req,SerialStat s,double a)
            => new Item { Name=name, Rarity=Rarity.Mythic, Value=1000000, Emoji="🎁", Slot="Artifact",
                          SerialNumber=id, IsSecret=true, SecretRequirement=req,
                          Passives=new(){ {s,a} }, PassiveDescription=FormatPassive(s,a) };

        // ---- loot generation ----
        public Item GenerateLoot(LocationId location, int serialHunterLevel,
                                 List<string> obtainedSerials, SerialStats stats)
        {
            double baseChance = 0.00000001;
            double skillBonus = serialHunterLevel * 0.0005;
            double discoveryMult = 1.0 + stats.SerialDiscovery; // capped via SerialStats
            double rollChance = (baseChance + skillBonus) * discoveryMult;

            var available = SerialItems.Where(s => !obtainedSerials.Contains(s.SerialNumber)).ToList();
            if (available.Any() && _random.NextDouble() < rollChance)
            {
                var t = available[_random.Next(available.Count)];
                return Clone(t);
            }

            var locDef = Locations.All.First(l => l.Id == location);
            int minIndex = (int)locDef.MinRarity;

            // apply luck + drop rate to high rarities (capped)
            double luck = stats.Luck;       // 0..2
            double drop = stats.DropRate;   // 0..1
            var weights = GetDynamicWeights(serialHunterLevel);
            weights[Rarity.Rare]      *= 1 + (luck * 0.5 + drop * 0.5);
            weights[Rarity.Epic]      *= 1 + (luck * 0.6 + drop * 0.6);
            weights[Rarity.Legendary] *= 1 + (luck * 0.8 + drop * 0.8);
            weights[Rarity.Mythic]    *= 1 + (luck * 1.0 + drop * 1.0);

            var filtered = weights.Where(kvp => (int)kvp.Key >= minIndex).ToDictionary(k => k.Key, v => v.Value);
            double total = filtered.Values.Sum();
            double roll = _random.NextDouble() * total, cum = 0;
            Rarity rarity = locDef.MinRarity;
            foreach (var kvp in filtered) { cum += kvp.Value; if (roll <= cum) { rarity = kvp.Key; break; } }

            string[] items = _lootTable[rarity];
            string name = items[_random.Next(items.Length)];
            string slot = SlotFor(name);
            return new Item { Name=name, Rarity=rarity, Value=_values[rarity], Emoji=_emojis[rarity], Slot=slot, Count=1 };
        }

        public Dictionary<Rarity,double> GetDynamicWeights(int luckLevel)
        {
            double common = Math.Max(5, 50 - luckLevel*1.5);
            double unc    = Math.Max(5, 25 - luckLevel*0.5);
            double rare   = 15 + luckLevel*1.0;
            double epic   = 7  + luckLevel*1.5;
            double leg    = 2.5+ luckLevel*2.0;
            double myth   = 0.5+ luckLevel*3.0;
            return new(){ {Rarity.Common,common},{Rarity.Uncommon,unc},{Rarity.Rare,rare},
                          {Rarity.Epic,epic},{Rarity.Legendary,leg},{Rarity.Mythic,myth} };
        }

        public Dictionary<string,double> GetDropRates(int luckLevel, LocationId location, SerialStats stats)
        {
            var w = GetDynamicWeights(luckLevel);
            double luck = stats.Luck, drop = stats.DropRate;
            w[Rarity.Rare]*=1+(luck*0.5+drop*0.5); w[Rarity.Epic]*=1+(luck*0.6+drop*0.6);
            w[Rarity.Legendary]*=1+(luck*0.8+drop*0.8); w[Rarity.Mythic]*=1+(luck*1.0+drop*1.0);
            var loc = Locations.All.First(l=>l.Id==location); int mi=(int)loc.MinRarity;
            var f = w.Where(k=>(int)k.Key>=mi).ToDictionary(k=>k.Key,v=>v.Value);
            double tot=f.Values.Sum();
            return f.ToDictionary(k=>k.Key.ToString(), k=>(k.Value/tot)*100);
        }

        public List<Item> GetAllPossibleItems()
        {
            var all = new List<Item>();
            foreach (var kv in _lootTable) foreach (var n in kv.Value)
                all.Add(new Item{ Name=n, Rarity=kv.Key, Value=_values[kv.Key], Emoji=_emojis[kv.Key] });
            all.AddRange(SerialItems);
            all.AddRange(SecretItems);
            return all.OrderByDescending(i=>i.Rarity).ThenBy(i=>i.Value).ToList();
        }

        private static string SlotFor(string n)
        {
            if (n.Contains("Sword")||n.Contains("Dagger")||n.Contains("Staff")||n.Contains("Bow")||n.Contains("Hammer")||n.Contains("Blade")||n.Contains("Trident")||n.Contains("Wand")||n.Contains("Arm")) return "Weapon";
            if (n.Contains("Shield")||n.Contains("Armor")||n.Contains("Helm")||n.Contains("Mail")||n.Contains("Cloak")||n.Contains("Wing")||n.Contains("Scale")||n.Contains("Mask")) return "Armor";
            if (n.Contains("Ring")||n.Contains("Amulet")||n.Contains("Feather")||n.Contains("Pelt")||n.Contains("Compass")||n.Contains("Watch")||n.Contains("Coin")||n.Contains("Pearl")||n.Contains("Scarab")||n.Contains("Key")) return "Accessory";
            return "Artifact";
        }

        private static Item Clone(Item s) => new Item
        {
            Name=s.Name, Rarity=s.Rarity, Value=s.Value, Emoji=s.Emoji, Slot=s.Slot,
            SerialNumber=s.SerialNumber, PassiveDescription=s.PassiveDescription,
            PassiveGpsBonus=s.PassiveGpsBonus, PassiveSellBonus=s.PassiveSellBonus,
            Passives=new(s.Passives), IsSecret=s.IsSecret, SecretRequirement=s.SecretRequirement, Count=1
        };
    }
}
