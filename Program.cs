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
        player.PrestigeMultiplier, player.PendingSoulShards,
        player.RebirthThreshold,
        player.SerialsFound, player.TotalSerials,
        player.SerialCompletionRewardClaimed,
        SerialCompletionReward = canClaim ? new { gold = rewardGold, shards = rewardShards } : null,
        SerialStats = new {
            gps = st.Gps, sell = st.Sell, all = st.AllEarnings, luck = st.Luck,
            drop = st.DropRate, chestSpeed = st.ChestSpeed, doubleLoot = st.DoubleLoot,
            bonusChest = st.BonusChest, serialDiscovery = st.SerialDiscovery
        },
        OfflineEarned = offline.earned, OfflineSeconds = offline.seconds
    });
});

app.MapGet("/api/inventory", (Player player) => Results.Ok(player.Inventory));

app.MapPost("/api/open", (Player player) => {
    try { var item = player.OpenChest(); return Results.Ok(new { item, newAchievements = player.CheckAchievements() }); }
    catch (InvalidOperationException ex) { return Results.BadRequest(new { error = ex.Message }); }
});

app.MapPost("/api/sell/{index}", (int index, Player player) =>
