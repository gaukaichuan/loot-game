using System;
using System.Collections.Generic;

namespace LootGame.Models
{
    public enum SerialStat { Gps, Sell, AllEarnings, Luck, DropRate, ChestSpeed, DoubleLoot, BonusChest, SerialDiscovery }

    public class SerialStats
    {
        private readonly Dictionary<SerialStat, double> _raw = new();
        private readonly Dictionary<SerialStat, double> _cap = new()
        {
            { SerialStat.Gps, 3.0 }, { SerialStat.Sell, 3.0 }, { SerialStat.AllEarnings, 2.0 },
            { SerialStat.Luck, 2.0 }, { SerialStat.DropRate, 1.0 }, { SerialStat.ChestSpeed, 0.6 },
            { SerialStat.DoubleLoot, 0.30 }, { SerialStat.BonusChest, 0.20 }, { SerialStat.SerialDiscovery, 5.0 }
        };

        public void Add(SerialStat s, double amount)
        {
            if (!_raw.ContainsKey(s)) _raw[s] = 0;
            _raw[s] += amount;
        }

        // Soft cap: raw stacks but never exceeds cap. amount is a fraction (0.10 = 10%).
        public double Get(SerialStat s)
        {
            if (!_raw.ContainsKey(s)) return 0;
            double cap = _cap[s];
            double raw = _raw[s];
            return cap * (1.0 - Math.Exp(-raw / cap));
        }

        public double Gps => Get(SerialStat.Gps);
        public double Sell => Get(SerialStat.Sell);
        public double AllEarnings => Get(SerialStat.AllEarnings);
        public double Luck => Get(SerialStat.Luck);
        public double DropRate => Get(SerialStat.DropRate);
        public double ChestSpeed => Get(SerialStat.ChestSpeed);
        public double DoubleLoot => Get(SerialStat.DoubleLoot);
        public double BonusChest => Get(SerialStat.BonusChest);
        public double SerialDiscovery => Get(SerialStat.SerialDiscovery);
    }
}
