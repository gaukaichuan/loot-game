// REMOVE THIS:
// public double PrestigeMultiplier => 1.0 + (_state.SoulShards * 0.10);

// CHANGE GoldPerSecond to remove PrestigeMultiplier:
public int GoldPerSecond {
    get {
        int b = _state.GoldPerSecond;
        if (_state.EquippedItems.ContainsKey("Armor")) b += 5;
        if (_state.EquippedItems.ContainsKey("Artifact")) b = (int)(b * 1.10);
        foreach (var item in _state.EquippedItems.Values) { var (gps, _) = GetRarityBonus(item.Rarity); b += gps; }
        var (achGps, _) = GetAchievementBonus(); b += achGps;
        var s = ComputeSerialStats();
        double mult = (1 + s.Gps) * (1 + s.AllEarnings);
        return (int)(b * mult); // NO PrestigeMultiplier
    }
}

// CHANGE SellMultiplier similarly:
public double SellMultiplier {
    get {
        double b = _state.SellMultiplier;
        if (_state.EquippedItems.ContainsKey("Weapon")) b += 0.5;
        foreach (var item in _state.EquippedItems.Values) { var (_, sell) = GetRarityBonus(item.Rarity); b += sell; }
        var (_, achSell) = GetAchievementBonus(); b += achSell;
        var s = ComputeSerialStats();
        double mult = (1 + s.Sell) * (1 + s.AllEarnings);
        return b * mult; // NO PrestigeMultiplier
    }
}

// ============ MYSTERY BOX SYSTEM ============

public (int price, double serialChance, int pityThreshold) GetBoxInfo(string boxType) {
    return boxType switch {
        "Ancient" => (50, 0.001, 100),      // 0.1% serial, pity at 100
        "Royal" => (150, 0.005, 80),        // 0.5% serial, pity at 80
        "Celestial" => (500, 0.02, 60),     // 2% serial, pity at 60
        "Divine" => (1500, 0.05, 40),       // 5% serial, pity at 40
        "Forbidden" => (5000, 0.15, 20),    // 15% serial, pity at 20
        _ => (0, 0, 0)
    };
}

public (bool canBuy, string error) CanBuyBox(string boxType) {
    var (price, _, _) = GetBoxInfo(boxType);
    if (_state.SoulShards < price) return (false, "Not enough Soul Shards");
    
    // Check daily limit (10 per box type per day)
    int currentLimit = boxType switch {
        "Ancient" => _state.BoxLimits.Ancient,
        "Royal" => _state.BoxLimits.Royal,
        "Celestial" => _state.BoxLimits.Celestial,
        "Divine" => _state.BoxLimits.Divine,
        "Forbidden" => _state.BoxLimits.Forbidden,
        _ => 0
    };
    if (currentLimit >= 10) return (false, "Daily limit reached for this box");
    
    return (true, "");
}

public (Item item, bool isSerial, bool pityTriggered) OpenMysteryBox(string boxType) {
    var (price, serialChance, pityThreshold) = GetBoxInfo(boxType);
    if (_state.SoulShards < price) throw new InvalidOperationException("Not enough shards");
    
    _state.SoulShards -= price;
    
    // Increment pity counter
    int pityBefore = GetPity(boxType);
    SetPity(boxType, pityBefore + 1);
    
    // Increment daily limit
    IncrementBoxLimit(boxType);
    
    bool pityTriggered = false;
    bool isSerial = false;
    
    // Check pity (guaranteed serial at threshold)
    if (GetPity(boxType) >= pityThreshold) {
        isSerial = true;
        pityTriggered = true;
        SetPity(boxType, 0);
    } else {
        // Normal roll
        isSerial = _random.NextDouble() < serialChance;
        if (isSerial) SetPity(boxType, 0);
    }
    
    Item item;
    if (isSerial) {
        // Pick random unowned serial
        var available = _generator.SerialItems.Where(s => !_state.ObtainedSerialNumbers.Contains(s.SerialNumber)).ToList();
        if (available.Any()) {
            var template = available[_random.Next(available.Count)];
            item = new Item {
                Name = template.Name, Rarity = template.Rarity, Value = template.Value,
                Emoji = template.Emoji, Slot = template.Slot, SerialNumber = template.SerialNumber,
                PassiveDescription = template.PassiveDescription,
                Passives = new Dictionary<SerialStat, double>(template.Passives),
                Count = 1
            };
        } else {
            // All serials owned, give gold instead
            item = new Item { Name = "Shard Refund", Rarity = Rarity.Mythic, Value = 10000, Emoji = "💎", Count = 1 };
            _state.SoulShards += price / 2; // Refund half
        }
    } else {
        // Normal loot (boosted rewards)
        var stats = ComputeSerialStats();
        item = _generator.GenerateLoot(_state.CurrentLocation, _state.SerialHunterLevel, _state.ObtainedSerialNumbers, stats);
        item.Value *= 5; // Boxes give 5x value items
    }
    
    AddItem(item);
    Save();
    return (item, isSerial, pityTriggered);
}

private int GetPity(string boxType) {
    return boxType switch {
        "Ancient" => _state.PityCounters.Ancient,
        "Royal" => _state.PityCounters.Royal,
        "Celestial" => _state.PityCounters.Celestial,
        "Divine" => _state.PityCounters.Divine,
        "Forbidden" => _state.PityCounters.Forbidden,
        _ => 0
    };
}

private void SetPity(string boxType, int value) {
    switch (boxType) {
        case "Ancient": _state.PityCounters.Ancient = value; break;
        case "Royal": _state.PityCounters.Royal = value; break;
        case "Celestial": _state.PityCounters.Celestial = value; break;
        case "Divine": _state.PityCounters.Divine = value; break;
        case "Forbidden": _state.PityCounters.Forbidden = value; break;
    }
}

private void IncrementBoxLimit(string boxType) {
    switch (boxType) {
        case "Ancient": _state.BoxLimits.Ancient++; break;
        case "Royal": _state.BoxLimits.Royal++; break;
        case "Celestial": _state.BoxLimits.Celestial++; break;
        case "Divine": _state.BoxLimits.Divine++; break;
        case "Forbidden": _state.BoxLimits.Forbidden++; break;
    }
}

// ============ PRESTIGE SHOP SYSTEM ============

public List<ShopItem> GetShopStock() {
    // Refresh shop if time has passed
    if (DateTime.UtcNow > _state.ShopRefreshTime) {
        GenerateNewShopStock();
    }
    return _state.ShopStock;
}

private void GenerateNewShopStock() {
    _state.ShopStock.Clear();
    _state.ShopRefreshTime = DateTime.UtcNow.AddHours(24);
    
    var pool = new List<ShopItem> {
        new ShopItem { Id = "gps_boost_1h", Name = "⚡ GPS Booster (1h)", Description = "+100% GPS for 1 hour", PriceShards = 100, Stock = 3, MaxStock = 3, Type = "booster", Value = 100 },
        new ShopItem { Id = "sell_boost_1h", Name = "📈 Sell Booster (1h)", Description = "+100% Sell for 1 hour", PriceShards = 100, Stock = 3, MaxStock = 3, Type = "booster", Value = 100 },
        new ShopItem { Id = "serial_voucher", Name = "🎟️ Serial Voucher", Description = "Guaranteed serial from next chest", PriceShards = 500, Stock = 1, MaxStock = 1, Type = "voucher" },
        new ShopItem { Id = "gold_pack_1m", Name = "💰 1M Gold Pack", Description = "Instant 1,000,000 gold", PriceShards = 200, Stock = 5, MaxStock = 5, Type = "gold", Value = 1000000 },
        new ShopItem { Id = "chest_speed_perm", Name = "⚡ Permanent Chest Speed", Description = "+10% auto-open speed (stacks)", PriceShards = 1000, Stock = 1, MaxStock = 1, Type = "permanent" },
        new ShopItem { Id = "luck_perm", Name = "🍀 Permanent Luck", Description = "+5% high-rarity drop chance", PriceShards = 1500, Stock = 1, MaxStock = 1, Type = "permanent" },
        new ShopItem { Id = "shard_refund", Name = "💎 Shard Refund", Description = "Refund 500 shards from last box", PriceShards = 0, Stock = 0, MaxStock = 0, Type = "refund" }
    };
    
    // Pick 5 random items
    var shuffled = pool.OrderBy(x => _random.Next()).Take(5).ToList();
    foreach (var item in shuffled) {
        item.Stock = item.MaxStock;
        _state.ShopStock.Add(item);
    }
    Save();
}

public (bool success, string message) BuyShopItem(string itemId) {
    var item = _state.ShopStock.FirstOrDefault(s => s.Id == itemId);
    if (item == null) return (false, "Item not found");
    if (item.Stock <= 0) return (false, "Out of stock");
    if (_state.SoulShards < item.PriceShards) return (false, "Not enough shards");
    
    _state.SoulShards -= item.PriceShards;
    item.Stock--;
    
    // Apply effect
    switch (item.Type) {
        case "gold":
            _state.Gold += item.Value;
            _state.TotalGoldEarned += item.Value;
            break;
        case "voucher":
            // Mark next chest as guaranteed serial
            _state.SerialVoucherActive = true;
            break;
        case "permanent":
            if (item.Id == "chest_speed_perm") _state.PermanentChestSpeedBonus += 0.10;
            if (item.Id == "luck_perm") _state.PermanentLuckBonus += 0.05;
            break;
    }
    
    Save();
    return (true, $"Purchased {item.Name}!");
}
