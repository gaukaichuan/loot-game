using System;
using System.IO;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using LootGame.Models;

namespace LootGame.Services
{
    public class Database : IDisposable
    {
        private readonly SqliteConnection _conn;
        private readonly object _lock = new object();
        private const string DbPath = "/app/data/game.db";

        public Database()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(DbPath)!);
            _conn = new SqliteConnection($"Data Source={DbPath}");
            _conn.Open();
            InitializeSchema();
        }

        private void InitializeSchema()
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = "CREATE TABLE IF NOT EXISTS GameState (Id INTEGER PRIMARY KEY CHECK (Id = 1), Json TEXT NOT NULL);";
            cmd.ExecuteNonQuery();
        }

        public GameState Load()
        {
            lock (_lock)
            {
                using var cmd = _conn.CreateCommand();
                cmd.CommandText = "SELECT Json FROM GameState WHERE Id = 1";
                var result = cmd.ExecuteScalar();
                if (result is string json)
                    return JsonSerializer.Deserialize<GameState>(json, JsonOpts) ?? new GameState();
                return new GameState();
            }
        }

        public void Save(GameState state)
        {
            lock (_lock)
            {
                var json = JsonSerializer.Serialize(state, JsonOpts);
                using var cmd = _conn.CreateCommand();
                cmd.CommandText = "INSERT INTO GameState (Id, Json) VALUES (1, @json) ON CONFLICT(Id) DO UPDATE SET Json = @json";
                cmd.Parameters.AddWithValue("@json", json);
                cmd.ExecuteNonQuery();
            }
        }

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        public void Dispose() => _conn.Dispose();
    }
}
