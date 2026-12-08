namespace LootGame.Models
{
    public class Item
    {
        public string Name { get; set; } = string.Empty;
        public Rarity Rarity { get; set; }
        public int Value { get; set; }
        public string Emoji { get; set; } = string.Empty;
        public string Slot { get; set; } = "None"; // Weapon, Armor, Artifact, None
    }
}
