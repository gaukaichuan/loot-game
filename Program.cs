using LootGame.Models;
using LootGame.Services;

var builder = WebApplication.CreateBuilder(args);

string port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Services.AddSingleton<Player>();
builder.Services.AddSingleton<LootGenerator>();

var app = builder.Build();

// ⬇️ THIS is the fix. DefaultFiles MUST come BEFORE StaticFiles.
// It rewrites "/" -> "/index.html" so the static middleware can find it.
app.UseDefaultFiles();
app.UseStaticFiles();

// --- API ENDPOINTS ---
app.MapGet("/api/status", (Player player) =>
    Results.Ok(new { player.Gold, InventoryCount = player.Inventory.Count }));

app.MapGet("/api/inventory", (Player player) => Results.Ok(player.Inventory));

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
        ? Results.Ok(new { message = $"Sold {sold.Name} for {sold.Value}g!", item = sold })
        : Results.BadRequest(new { error = "Invalid item index." });
});

app.MapPost("/api/sellall", (Player player) =>
{
    if (player.Inventory.Count == 0)
        return Results.BadRequest(new { error = "Inventory is empty." });

    int earned = player.SellAll();
    return Results.Ok(new { message = $"Sold all items for {earned}g!", totalEarned = earned });
});

// ⬇️ Safety net: any unknown non-API URL serves the game page (SPA-friendly).
app.MapFallbackToFile("index.html");

app.Run();
