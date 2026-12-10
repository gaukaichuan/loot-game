using System;
using LootGame.Models;
using LootGame.Services;

var builder = WebApplication.CreateBuilder(args);
string port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
builder.Services.AddSingleton<Database>();
builder.Services.AddSingleton<LootGenerator>();
builder.Services.AddSingleton<Player>();
var app = builder.Build();
app.UseDefaultFiles(); app.UseStaticFiles();

// --- STATUS & CORE ---
app.MapGet("/api/status", (Player player, LootGenerator generator) => {
    player.UpdatePassiveGold(); 
    player.ProcessAutoOpen(generator);
    player.CheckSecretUnlocks();
    var offline = player.ConsumeOfflineEarnings();
    var (canClaim, rewardGold, rewardShards) = player.GetSerialCompletionInfo();
    var st = player.ComputeSerialStats();
    return Results.Ok(new {
        player.Gold, InventoryCount = player.Inventory.Sum(i => i.Count),
        GoldPerSecond = player.GoldPerSecond, SellMultiplier = player.SellMultiplier,
        player.AutoSellRarities, player.AutoOpenLevel,
        player.IsAutoOpenEnabled, player.AutoOpenLocation,
        player.CurrentLocation, player.EquippedItems,
        player.SerialHunterLevel, player.ObtainedSerialNumbers,
        player.SoulShards, player.Rebirths,
        player.PendingSoulShards, player.RebirthThreshold,
        player.SerialsFound, player.TotalSerials, player.SerialCompletionRewardClaimed,
        SerialCompletionReward = canClaim ? new { gold = rewardGold, shards = rewardShards } : null,
        SerialStats = new {
            gps = st.Gps, sell = st.Sell, all = st.AllEarnings, luck = st.Luck,
            drop = st.DropRate, chestSpeed = st.ChestSpeed, doubleLoot = st.DoubleLoot,
            bonusChest = st.BonusChest, serialDiscovery = st.SerialDiscovery
        },
        ShopRefreshTime = player.ShopRefreshTime,
        OfflineEarned = offline.earned, OfflineSeconds = offline.seconds
    });
});

app.MapGet("/api/inventory", (Player player) => Results.Ok(player.Inventory));

app.MapPost("/api/open", (Player player) => {
    try { var item = player.OpenChest(); return Results.Ok(new { item, newAchievements = player.CheckAchievements() }); }
    catch (InvalidOperationException ex) { return Results.BadRequest(new { error = ex.Message }); }
});

app.MapPost("/api/sell/{index}", (int index, Player player) => {
    var sold = player.SellItem(index);
    return sold != null ? Results.Ok(new { message = $"Sold {sold.Name}!", value = (int)(sold.Value * player.SellMultiplier) }) : Results.BadRequest(new { error = "Cannot sell this item." });
});

app.MapPost("/api/sellall", (Player player) => {
    if (player.Inventory.Count == 0) return Results.BadRequest(new { error = "Inventory empty." });
    int earned = player.SellAll();
    return Results.Ok(new { message = $"Sold non-serial items for {earned}g!", totalEarned = earned });
});

app.MapPost("/api/sellall/rarity", (string rarity, Player player) => {
    if (Enum.TryParse<Rarity>(rarity, true, out var r)) {
        int earned = player.SellAllOfRarity(r);
        return earned > 0 ? Results.Ok(new { message = $"Sold all {rarity} for {earned}g!", totalEarned = earned }) : Results.BadRequest(new { error = $"No {rarity} items to sell." });
    }
    return Results.BadRequest(new { error = "Invalid rarity." });
});

app.MapPost("/api/equip/{index}", (int index, Player player) => {
    var item = player.EquipItem(index);
    return item != null ? Results.Ok(new { message = $"Equipped {item.Name}!", slot = item.Slot }) : Results.BadRequest(new { error = "Cannot equip." });
});

app.MapPost("/api/unequip/{slot}", (string slot, Player player) => {
    var item = player.UnequipItem(slot);
    return item != null ? Results.Ok(new { message = $"Unequipped {item.Name}!" }) : Results.BadRequest(new { error = "Nothing equipped." });
});

// --- UPGRADES ---
app.MapGet("/api/upgrades", (Player player) => {
    player.UpdatePassiveGold();
    var auto = player.GetAutoCollectorInfo();
    var merch = player.GetMerchantSkillInfo();
    var autoOpen = player.GetAutoOpenInfo();
    var serial = player.GetSerialHunterInfo();
    return Results.Ok(new {
        autoCollector = new { cost = auto.cost, nextGps = auto.nextGps },
        merchantSkill = new { cost = merch.cost, nextMult = merch.nextMult },
        autoOpen = new { cost = autoOpen.cost, nextInterval = autoOpen.nextInterval },
        serialHunter = new { cost = serial.cost, nextChance = serial.nextChance }
    });
});

app.MapPost("/api/upgrade/auto", (Player player) => player.BuyAutoCollector() ? Results.Ok(new { message = "Auto-Collector upgraded!", gps = player.GoldPerSecond }) : Results.BadRequest(new { error = "Not enough gold." }));
app.MapPost("/api/upgrade/merchant", (Player player) => player.BuyMerchantSkill() ? Results.Ok(new { message = "Merchant Skill upgraded!", mult = player.SellMultiplier }) : Results.BadRequest(new { error = "Not enough gold." }));
app.MapPost("/api/upgrade/autoopen", (Player player) => player.BuyAutoOpen() ? Results.Ok(new { message = "Auto-Opener upgraded!", level = player.AutoOpenLevel }) : Results.BadRequest(new { error = "Not enough gold." }));
app.MapPost("/api/upgrade/serial", (Player player) => player.BuySerialHunter() ? Results.Ok(new { message = "Serial Hunter upgraded!", level = player.SerialHunterLevel }) : Results.BadRequest(new { error = "Not enough gold." }));

// --- PRESTIGE & REBIRTH ---
app.MapPost("/api/rebirth", (Player player) => {
    var (canRebirth, shardsToGain) = player.GetRebirthInfo();
    if (!canRebirth) return Results.BadRequest(new { error = "Not enough lifetime gold to rebirth." });
    player.Rebirth();
    return Results.Ok(new { message = $"Reborn! Gained {shardsToGain} Soul Shard(s). Total: {player.SoulShards}", shardsGained = shardsToGain, newTotal = player.SoulShards });
});

// --- SERIAL MANAGEMENT ---
app.MapPost("/api/recover-serials", (Player player, LootGenerator generator) => {
    player.RecoverSerials(generator);
    return Results.Ok(new { message = "All missing Serial items have been restored to your inventory!" });
});

app.MapPost("/api/clear-serials", (Player player) => {
    int count = player.ClearSerialsFromInventory();
    if (count > 0) return Results.Ok(new { message = $"Found and removed {count} Serial item(s)!" });
    return Results.Ok(new { message = "No Serial items found in inventory or equipment." });
});

app.MapPost("/api/purge-serials", (Player player) => {
    player.PurgeAllSerials();
    return Results.Ok(new { message = "All Serial items purged! They can drop again." });
});

app.MapPost("/api/reset-serials", (Player player) => { player.ResetSerialCollection(); return Results.Ok(new { message = "Serial collection reset!" }); });

app.MapPost("/api/claim-serial-reward", (Player player) => {
    var (canClaim, gold, shards) = player.GetSerialCompletionInfo();
    if (!canClaim) return Results.BadRequest(new { error = "No reward available." });
    player.ClaimSerialCompletionReward();
    return Results.Ok(new { message = $"🎉 CONGRATULATIONS! You collected all serial items! Reward: +{gold/1000}K gold + {shards} Soul Shards!", gold, shards });
});

// --- MYSTERY BOXES (NEW) ---
app.MapGet("/api/box-info", (string boxType, Player player) => {
    var (price, serialChance, pityThreshold) = player.GetBoxInfo(boxType);
    int currentPity = player.GetPity(boxType);
    int dailyLimit = player.GetBoxLimit(boxType);
    return Results.Ok(new { price, serialChance = serialChance * 100, pityThreshold, currentPity, dailyLimit, maxDaily = 10 });
});

app.MapPost("/api/open-box", (string boxType, Player player) => {
    var (canBuy, error) = player.CanBuyBox(boxType);
    if (!canBuy) return Results.BadRequest(new { error });
    try {
        var (item, isSerial, pityTriggered) = player.OpenMysteryBox(boxType);
        return Results.Ok(new { 
            item, isSerial, pityTriggered,
            message = isSerial ? $"🌟 SERIAL FOUND: {item.Name}!" : $"Opened {boxType} Box!",
            newShards = player.SoulShards
        });
    } catch (InvalidOperationException ex) {
        return Results.BadRequest(new { error = ex.Message });
    }
});

// --- PRESTIGE SHOP (NEW) ---
app.MapGet("/api/shop", (Player player) => {
    var stock = player.GetShopStock();
    var timeLeft = (player.ShopRefreshTime - DateTime.UtcNow).TotalSeconds;
    return Results.Ok(new { items = stock, refreshIn = Math.Max(0, timeLeft) });
});

app.MapPost("/api/buy-shop-item", (string itemId, Player player) => {
    var (success, message) = player.BuyShopItem(itemId);
    if (!success) return Results.BadRequest(new { error = message });
    return Results.Ok(new { message, newShards = player.SoulShards });
});

// --- MISC ---
app.MapPost("/api/autosell", (List<string> rarities, Player player) => { player.SetAutoSellRarities(rarities); return Results.Ok(new { rarities }); });
app.MapPost("/api/autoopen/toggle", (bool enabled, Player player) => { player.SetAutoOpenEnabled(enabled); return Results.Ok(new { enabled }); });

app.MapGet("/api/event", (Player player) => { player.CheckAndTriggerEvents(); return Results.Ok(new { activeEvent = player.ActiveEvent, endTime = player.EventEndTime, timeLeft = Math.Max(0, (player.EventEndTime - DateTime.UtcNow).TotalSeconds) }); });

app.MapGet("/api/locations", (Player player) => {
    player.UpdatePassiveGold();
    var unlocked = player.UnlockedLocations;
    var list = Locations.All.Select(loc => new { loc.Id, loc.Name, loc.Icon, loc.UnlockCost, loc.MinRarity, isUnlocked = unlocked.Contains(loc.Id), isCurrent = player.CurrentLocation == loc.Id, canUnlock = player.CanUnlock(loc.Id) });
    return Results.Ok(list);
});

app.MapPost("/api/location/unlock", (LocationId locationId, Player player) => player.UnlockLocation(locationId) ? Results.Ok(new { message = "Location Unlocked!" }) : Results.BadRequest(new { error = "Cannot unlock." }));
app.MapPost("/api/location/travel", (LocationId locationId, Player player) => { player.SetCurrentLocation(locationId); return Results.Ok(new { message = "Traveled!" }); });

app.MapGet("/api/stats", (Player player) => { player.UpdatePassiveGold(); return Results.Ok(new { chestsOpened = player.ChestsOpened, totalGoldEarned = player.TotalGoldEarned, totalItemsSold = player.TotalItemsSold, timePlayedSeconds = player.TimePlayedSeconds, uniqueItemsDiscovered = player.Collection.Count }); });

app.MapGet("/api/collection", (Player player) => {
    var list = player.Collection.Select(kvp => new { name = kvp.Key, rarity = kvp.Value.Rarity.ToString(), firstFound = kvp.Value.FirstFound, count = kvp.Value.Count }).OrderByDescending(x => x.rarity).ThenBy(x => x.name);
    return Results.Ok(list);
});

app.MapGet("/api/achievements", (Player player) => {
    var unlocked = player.UnlockedAchievements;
    var list = Achievements.All.Select(a => new { a.Id, a.Name, a.Icon, a.Description, unlocked = unlocked.ContainsKey(a.Id), unlockedAt = unlocked.ContainsKey(a.Id) ? unlocked[a.Id] : (DateTime?)null });
    return Results.Ok(list);
});

app.MapGet("/api/market", (LootGenerator generator) => Results.Ok(generator.GetAllPossibleItems()));

app.MapGet("/api/droprates", (Player player, LootGenerator generator) =>
    Results.Ok(generator.GetDropRates(player.SerialHunterLevel, player.CurrentLocation, player.ComputeSerialStats())));

app.MapGet("/api/serial-history", (Player player) => Results.Ok(player.GetSerialHistory()));
app.MapGet("/api/chest-history", (Player player) => Results.Ok(player.GetChestHistory()));

app.MapFallbackToFile("index.html"); 
app.Run();
