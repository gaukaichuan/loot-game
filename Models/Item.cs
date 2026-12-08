namespace LootGame.Models;

public class Item
{
  public string Name { get; set; } = string.Empty;
  public Rarity Rarity { get; set; }
  public int Value { get; set; }
  public string Emoji { get; set; } = string.Empty;

  public override string ToString()
  {
    return $"{Emoji} [{Rarity}] {Name} ({Value}g)";
  }
}
