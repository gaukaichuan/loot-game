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
        public double PassiveGpsBonus { get; set; } = 0;
        public double PassiveSellBonus { get; set; } = 0;

        // NEW: Stacking count (defaults to 1 for existing saves)
        public int Count { get; set; } = 1;

        public bool IsSerial => !string.IsNullOrEmpty(SerialNumber);
    }
}
