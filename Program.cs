using LootGame.Models;
using LootGame.Services;

var builder = WebApplication.CreateBuilder(args);

string port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Services.AddSingleton<Player>();
builder.Services.AddSingleton<LootGenerator>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

// --- API ENDPOINTS ---

app.MapGet("/api/status", (Player player) => 
{
    player.UpdatePassiveGold(); // Ensure gold is fresh
    return Results.Ok(new { 
        player.Gold, 
        InventoryCount = player.Inventory.Count,
        player.GoldPerSecond,
        player.SellMultiplier
    });
});

app.MapGet("/api/inventory", (Player player) => Results.Ok(player.Inventory));

app.MapGet("/api/upgrades", (Player player) =>
{
    player.UpdatePassiveGold();
    var autoInfo = player.GetAutoCollectorInfo();
    var merchantInfo = player.GetMerchantSkillInfo();
    
    return Results.Ok(new {
        autoCollector = new { cost = autoInfo.cost, nextLevelGps = autoInfo.nextGps },
        merchantSkill = new { cost = merchantInfo.cost, nextLevelMult = merchantInfo.nextMult }
    });
});

app.MapPost("/api/upgrade/auto", (Player player) =>
{
    if (player.BuyAutoCollector())
        return Results.Ok(new { message = "Upgraded Auto-Collector!", gps = player.GoldPerSecond });
    return Results.BadRequest(new { error = "Not enough gold." });
});

app.MapPost("/api/upgrade/merchant", (Player player) =>
{
    if (player.BuyMerchantSkill())
        return Results.Ok(new { message = "Upgraded Merchant Skill!", mult = player.SellMultiplier });
    return Results.BadRequest(new { error = "Not enough gold." });
});

// ... (Keep your existing /api/open, /api/sell, /api/sellall endpoints here) ...
// Make sure to update /api/sell and /api/sellall to use the new logic if you haven't replaced the whole file.

app.MapFallbackToFile("index.html");

app.Run();
