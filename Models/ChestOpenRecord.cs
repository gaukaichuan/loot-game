using System;

namespace LootGame.Models
{
    public class ChestOpenRecord
    {
        public DateTime OpenedAt { get; set; } = DateTime.UtcNow;
        public string ItemName { get; set; } = string.Empty;
        public Rarity Rarity { get; set; }
        public bool IsSerial { get; set; }
        public string SerialNumber { get; set; } = "";
        public int Value { get; set; }
    }
}
