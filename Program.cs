using LootGame.Models;
using LootGame.Services;

var builder = WebApplication.CreateBuilder(args);

string port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Services.AddSingleton<Player>();
builder.Services.AddSingleton<LootGenerator>();

var app = builder.Build();

app.UseDefaultFiles();   // "/" -> /index.html
app.UseStaticFiles();

// ---------- STATUS / INVENTORY ----------
app.MapGet("/api/status", (Player player) =>
{
    player.UpdatePassiveGold();
    return Results.Ok(new
    {
        player.Gold,
        InventoryCount = player.Inventory.Count,
        player.GoldPerSecond,
        player.SellMultiplier
    });
});

app.MapGet("/api/inventory", (Player player) => Results.Ok(player.Inventory));

// ---------- LOOT ----------
app.MapPost("/api/open", (Player player, LootGenerator generator) =>
{
    const int chestCost = 50;
    if (!player.RemoveGold(chestCost))
        return Results.BadRequest(new { error = "Not enough gold! Need 50g." });

    Item newItem = generator.GenerateLoot();
    player.AddItem(newItem);
    return Results.Ok(newItem);
});

app.MapPost("/api/sell/{index}", (int index, Player player) =>
{
    Item? sold = player.SellItem(index);
    return sold != null
        ? Results.Ok(new { message = $"Sold {sold.Name} for {sold.Value}g!", value = (int)(sold.Value * player.SellMultiplier) })
        : Results.BadRequest(new { error = "Invalid item." });
});

app.MapPost("/api/sellall", (Player player) =>
{
    if (player.Inventory.Count == 0)
        return Results.BadRequest(new { error = "Inventory is empty." });

    int earned = player.SellAll();
    return Results.Ok(new { message = $"Sold everything for {earned}g!", totalEarned = earned });
});

// ---------- UPGRADES ----------
app.MapGet("/api/upgrades", (Player player) =>
{
    player.UpdatePassiveGold();
    var auto = player.GetAutoCollectorInfo();
    var merch = player.GetMerchantSkillInfo();
    return Results.Ok(new
    {
        autoCollector = new { cost = auto.cost, nextGps = auto.nextGps },
        merchantSkill = new { cost = merch.cost, nextMult = merch.nextMult }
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

app.MapFallbackToFile("index.html");
app.Run();
