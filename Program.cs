using System;
using System.Threading;
using LootGame.Models;
using LootGame.Services;

namespace LootGame;

class Program
{
    private static Player _player = new Player();
    private static LootGenerator _lootGenerator = new LootGenerator();
    private const int ChestCost = 50;

    static void Main(string[] args)
    {
        bool running = true;

        while (running)
        {
            Console.Clear();
            Console.WriteLine("========================================");
            Console.WriteLine("🏰 MYSTIC CHEST MERCHANT 🏰");
            Console.WriteLine("========================================");
            Console.WriteLine($"💰 Gold: {_player.Gold}g | 🎒 Items: {_player.Inventory.Count}");
            Console.WriteLine("----------------------------------------");
            Console.WriteLine($"1. Open Chest (Cost: {ChestCost}g)");
            Console.WriteLine("2. View Inventory");
            Console.WriteLine("3. Sell Items");
            Console.WriteLine("4. Quit");
            Console.WriteLine("----------------------------------------");

            Console.Write("Choose an option: ");
            string? choice = Console.ReadLine();

            switch (choice)
            {
                case "1": OpenChest(); break;
                case "2": ViewInventory(); break;
                case "3": SellMenu(); break;
                case "4":
                    Console.WriteLine("\nThanks for playing! Goodbye.");
                    running = false;
                    break;
                default:
                    Console.WriteLine("❌ Invalid choice, try again.");
                    Thread.Sleep(1500);
                    break;
            }
        }
    }

    private static void OpenChest()
    {
        if (!_player.RemoveGold(ChestCost))
        {
            Console.WriteLine("\n❌ Not enough gold! You need 50g to open a chest.");
            Thread.Sleep(1500);
            return;
        }

        Console.WriteLine("\n📦 Opening Chest...");
        Thread.Sleep(1000);

        Item newItem = _lootGenerator.GenerateLoot();
        _player.AddItem(newItem);

        Console.WriteLine("...");
        Thread.Sleep(1000);
        Console.WriteLine($"✨ You obtained: {newItem}");
        Thread.Sleep(2000);
    }

    private static void ViewInventory()
    {
        Console.Clear();
        Console.WriteLine($"\n🎒 INVENTORY (Total Items: {_player.Inventory.Count})");
        Console.WriteLine("----------------------------------------");
        
        if (_player.Inventory.Count == 0)
        {
            Console.WriteLine("Your inventory is empty.");
        }
        else
        {
            for (int i = 0; i < _player.Inventory.Count; i++)
            {
                Console.WriteLine($"{i + 1}. {_player.Inventory[i]}");
            }
        }
        Console.WriteLine("----------------------------------------");
        Console.Write("\nPress Enter to return to the menu...");
        Console.ReadLine();
    }

    private static void SellMenu()
    {
        bool inSellMenu = true;
        while (inSellMenu)
        {
            Console.Clear();
            Console.WriteLine($"\n💰 SELL ITEMS | Current Gold: {_player.Gold}g");
            Console.WriteLine("----------------------------------------");
            
            if (_player.Inventory.Count == 0)
            {
                Console.WriteLine("Nothing to sell.");
                Console.Write("\nPress Enter to return...");
                Console.ReadLine();
                break;
            }

            for (int i = 0; i < _player.Inventory.Count; i++)
            {
                Console.WriteLine($"{i + 1}. {_player.Inventory[i]}");
            }
            Console.WriteLine("----------------------------------------");
            Console.WriteLine("0. Sell ALL items");
            Console.WriteLine("99. Back to Main Menu");

            Console.Write("\nEnter item number to sell: ");
            string? choice = Console.ReadLine();

            if (choice == "99")
            {
                inSellMenu = false;
            }
            else if (choice == "0")
            {
                var (count, earned) = _player.SellAll();
                Console.WriteLine($"\n✅ Sold {count} items for {earned}g!");
                Thread.Sleep(2000);
            }
            else if (int.TryParse(choice, out int index))
            {
                Item? soldItem = _player.SellItem(index - 1);
                if (soldItem != null)
                {
                    Console.WriteLine($"\n✅ Sold {soldItem} for {soldItem.Value}g!");
                    Thread.Sleep(1500);
                }
                else
                {
                    Console.WriteLine("❌ Invalid number.");
                    Thread.Sleep(1000);
                }
            }
            else
            {
                Console.WriteLine("❌ Please enter a valid number.");
                Thread.Sleep(1000);
            }
        }
    }
}
