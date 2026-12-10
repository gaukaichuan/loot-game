using System.Collections.Generic;

namespace LootGame.Models
{
    public class Item
    {
        public string Name { get; set; } = string.Empty;
        public Rarity Rarity { get; set; }
        public int Value { get; set; }
        public string Emoji { get; set; } = string.Empty;
        public string Slot { get; set; } = "None";

        public string SerialNumber { get; set; } = "";
        public string PassiveDescription { get; set; } = "";

        // Legacy flat fields (original 20 items)
        public double PassiveGpsBonus { get; set; } = 0;
        public double PassiveSellBonus { get; set; } = 0;

        // NEW: typed passive stats for the 100+ expansion
        public Dictionary<SerialStat, double> Passives { get; set; } = new();

        // NEW: stacking count
        public int Count { get; set; } = 1;

        // NEW: secret items
        public bool IsSecret { get; set; } = false;
        public string SecretRequirement { get; set; } = "";

        public bool IsSerial => !string.IsNullOrEmpty(SerialNumber);
    }
}
