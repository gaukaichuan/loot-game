using LootGame.Models;
using LootGame.Services;

var builder = WebApplication.CreateBuilder(args);

string port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

// Register all services
builder.Services.AddSingleton<Database>();
builder.Services.AddSingleton<Player>();
builder.Services.AddSingleton<LootGenerator>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

// ---------- STATUS (Includes Auto-Open & Equipment) ----------
app.MapGet("/api/status", (Player player, LootGenerator generator) =>
{
    player.UpdatePassiveGold();
    player.ProcessAutoOpen(generator);
    var offline = player.ConsumeOfflineEarnings();
    return Results.Ok(new
    {
        player.Gold,
        InventoryCount = player.Inventory.Count,
        GoldPerSecond = player.GoldPerSecond,
        SellMultiplier = player.SellMultiplier,
        player.AutoSellCommon,
        player.AutoOpenLevel,
        player.CurrentLocation,
        player.EquippedItems,
        OfflineEarned = offline.earned,
        OfflineSeconds = offline.seconds
    });
});

// ---------- INVENTORY ----------
app.MapGet("/api/inventory", (Player player) => Results.Ok(player.Inventory));

// ---------- LOOT (Updated to use Locations instead of ChestType) ----------
app.MapPost("/api/open", (Player player) =>
{
    try
    {
        var item = player.OpenChest();
        var newAchievements = player.CheckAchievements();
        return Results.Ok(new { item, newAchievements });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/api/sell/{index}", (int index, Player player) =>
{
    var sold = player.SellItem(index);
    return sold != null
        ? Results.Ok(new { message = $"Sold {sold.Name}!", value = (int)(sold.Value * player.SellMultiplier) })
        : Results.BadRequest(new { error = "Invalid item." });
});

app.MapPost("/api/sellall", (Player player) =>
{
    if (player.Inventory.Count == 0)
        return Results.BadRequest(new { error = "Inventory empty." });
    int earned = player.SellAll();
    return Results.Ok(new { message = $"Sold everything for {earned}g!", totalEarned = earned });
});

// ---------- EQUIPMENT SYSTEM ----------
app.MapPost("/api/equip/{index}", (int index, Player player) =>
{
    var item = player.EquipItem(index);
    return item != null 
        ? Results.Ok(new { message = $"Equipped {item.Name}!", slot = item.Slot }) 
        : Results.BadRequest(new { error = "Cannot equip." });
});

app.MapPost("/api/unequip/{slot}", (string slot, Player player) =>
{
    var item = player.UnequipItem(slot);
    return item != null 
        ? Results.Ok(new { message = $"Unequipped {item.Name}!" }) 
        : Results.BadRequest(new { error = "Nothing equipped." });
});

// ---------- UPGRADES ----------
app.MapGet("/api/upgrades", (Player player) =>
{
    player.UpdatePassiveGold();
    var auto = player.GetAutoCollectorInfo();
    var merch = player.GetMerchantSkillInfo();
    var autoOpen = player.GetAutoOpenInfo();
    return Results.Ok(new
    {
        autoCollector = new { cost = auto.cost, nextGps = auto.nextGps },
        merchantSkill = new { cost = merch.cost, nextMult = merch.nextMult },
        autoOpen = new { cost = autoOpen.cost, nextInterval = autoOpen.nextInterval }
    });
});

app.MapPost("/api/upgrade/auto", (Player player) =>
    player.BuyAutoCollector()
        ? Results.Ok(new { message = "Auto-Collector upgraded!", gps = player.GoldPerSecond })
        : Results.BadRequest(new { error = "Not enough gold." }));

app.MapPost("/api/upgrade/merchant", (Player player) =>
    player.BuyMerchantSkill()
        ? Results.Ok(new { message = "Merchant Skill upgraded!", mult = player.SellMultiplier })
        : Results.BadRequest(new { error = "Not enough gold." }));

app.MapPost("/api/upgrade/autoopen", (Player player) =>
    player.BuyAutoOpen()
        ? Results.Ok(new { message = "Auto-Opener upgraded!", level = player.AutoOpenLevel })
        : Results.BadRequest(new { error = "Not enough gold." }));

app.MapPost("/api/autosell", (bool enabled, Player player) =>
{
    player.SetAutoSellCommon(enabled);
    return Results.Ok(new { enabled });
});

// ---------- EVENTS ----------
app.MapGet("/api/event", (Player player) =>
{
    player.CheckAndTriggerEvents();
    return Results.Ok(new
    {
        activeEvent = player.ActiveEvent,
        endTime = player.EventEndTime,
        timeLeft = Math.Max(0, (player.EventEndTime - DateTime.UtcNow).TotalSeconds)
    });
});

// ---------- LOCATIONS ----------
app.MapGet("/api/locations", (Player player) =>
{
    player.UpdatePassiveGold();
    var unlocked = player.UnlockedLocations;
    var list = Locations.All.Select(loc => new
    {
        loc.Id,
        loc.Name,
        loc.Icon,
        loc.UnlockCost,
        loc.MinRarity,
        isUnlocked = unlocked.Contains(loc.Id),
        isCurrent = player.CurrentLocation == loc.Id,
        canUnlock = player.CanUnlock(loc.Id)
    });
    return Results.Ok(list);
});

app.MapPost("/api/location/unlock", (LocationId locationId, Player player) =>
{
    if (player.UnlockLocation(locationId))
        return Results.Ok(new { message = "Location Unlocked!" });
    return Results.BadRequest(new { error = "Cannot unlock." });
});

app.MapPost("/api/location/travel", (LocationId locationId, Player player) =>
{
    player.SetCurrentLocation(locationId);
    return Results.Ok(new { message = "Traveled!" });
});

// ---------- STATS ----------
app.MapGet("/api/stats", (Player player) =>
{
    player.UpdatePassiveGold();
    return Results.Ok(new
    {
        chestsOpened = player.ChestsOpened,
        totalGoldEarned = player.TotalGoldEarned,
        totalItemsSold = player.TotalItemsSold,
        timePlayedSeconds = player.TimePlayedSeconds,
        uniqueItemsDiscovered = player.Collection.Count
    });
});

// ---------- COLLECTION ----------
app.MapGet("/api/collection", (Player player) =>
{
    var list = player.Collection.Select(kvp => new
    {
        name = kvp.Key,
        rarity = kvp.Value.Rarity.ToString(),
        firstFound = kvp.Value.FirstFound,
        count = kvp.Value.Count
    }).OrderByDescending(x => x.rarity).ThenBy(x => x.name);
    return Results.Ok(list);
});

// ---------- ACHIEVEMENTS ----------
app.MapGet("/api/achievements", (Player player) =>
{
    var unlocked = player.UnlockedAchievements;
    var list = Achievements.All.Select(a => new
    {
        a.Id,
        a.Name,
        a.Icon,
        a.Description,
        unlocked = unlocked.ContainsKey(a.Id),
        unlockedAt = unlocked.ContainsKey(a.Id) ? unlocked[a.Id] : (DateTime?)null
    });
    return Results.Ok(list);
});

app.MapFallbackToFile("index.html");
app.Run();
