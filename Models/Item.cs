namespace LootGame.Models
{
    public class Item
    {
        public string Name { get; set; } = string.Empty;
        public Rarity Rarity { get; set; }
        public int Value { get; set; }
        public string Emoji { get; set; } = string.Empty;
        public string Slot { get; set; } = "None"; 
        
        // NEW: Serial Number Properties
        public string SerialNumber { get; set; } = "";
        public string PassiveDescription { get; set; } = "";
        public double PassiveGpsBonus { get; set; } = 0; // Flat Gold Per Second bonus
        public double PassiveSellBonus { get; set; } = 0; // Percentage Sell Multiplier bonus (e.g., 0.1 = 10%)
        
        public bool IsSerial => !string.IsNullOrEmpty(SerialNumber);
    }
}
