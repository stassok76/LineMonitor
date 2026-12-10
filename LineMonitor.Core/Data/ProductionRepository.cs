using LineMonitor.Core.Models;
using Microsoft.Data.Sqlite;

namespace LineMonitor.Core.Data;

public class ProductionRepository
{
    private readonly Database _db;

    public ProductionRepository(Database db)
    {
        _db = db;
    }

    public long Insert(ProductionRecord r)
    {
        using var conn = _db.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO production_record (time, recipe_name, voltage, resistance, temperature, is_ng, ng_reason)
            VALUES (@time, @recipeName, @voltage, @resistance, @temperature, @isNg, @ngReason);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("@time", r.Time.ToString(Database.TimeFormat));
        cmd.Parameters.AddWithValue("@recipeName", r.RecipeName);
        cmd.Parameters.AddWithValue("@voltage", r.Voltage);
        cmd.Parameters.AddWithValue("@resistance", r.Resistance);
        cmd.Parameters.AddWithValue("@temperature", r.Temperature);
        cmd.Parameters.AddWithValue("@isNg", r.IsNg ? 1 : 0);
        cmd.Parameters.AddWithValue("@ngReason", r.NgReason);
        return (long)cmd.ExecuteScalar()!;
    }

    public List<ProductionRecord> GetRecent(int count)
    {
        using var conn = _db.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, time, recipe_name, voltage, resistance, temperature, is_ng, ng_reason
            FROM production_record
            ORDER BY id DESC
            LIMIT @count
            """;
        cmd.Parameters.AddWithValue("@count", count);

        var list = new List<ProductionRecord>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            list.Add(ReadRecord(reader));
        return list;
    }

    public List<ProductionRecord> GetRange(DateTime from, DateTime to)
    {
        using var conn = _db.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, time, recipe_name, voltage, resistance, temperature, is_ng, ng_reason
            FROM production_record
            WHERE time >= @from AND time <= @to
            ORDER BY id DESC
            """;
        cmd.Parameters.AddWithValue("@from", from.ToString(Database.TimeFormat));
        cmd.Parameters.AddWithValue("@to", to.ToString(Database.TimeFormat));

        var list = new List<ProductionRecord>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            list.Add(ReadRecord(reader));
        return list;
    }

    public ProductionStats GetStats(DateTime from, DateTime to)
    {
        using var conn = _db.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT
                COUNT(*),
                COALESCE(SUM(CASE WHEN is_ng = 0 THEN 1 ELSE 0 END), 0),
                COALESCE(SUM(CASE WHEN is_ng = 1 THEN 1 ELSE 0 END), 0)
            FROM production_record
            WHERE time >= @from AND time <= @to
            """;
        cmd.Parameters.AddWithValue("@from", from.ToString(Database.TimeFormat));
        cmd.Parameters.AddWithValue("@to", to.ToString(Database.TimeFormat));

        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return new ProductionStats();

        return new ProductionStats
        {
            Total = reader.GetInt32(0),
            OkCount = reader.GetInt32(1),
            NgCount = reader.GetInt32(2)
        };
    }

    public ProductionStats GetTodayStats()
        => GetStats(DateTime.Today, DateTime.Today.AddDays(1).AddMilliseconds(-1));

    private static ProductionRecord ReadRecord(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        Time = DateTime.ParseExact(r.GetString(1), Database.TimeFormat, null),
        RecipeName = r.GetString(2),
        Voltage = r.GetDouble(3),
        Resistance = r.GetDouble(4),
        Temperature = r.GetDouble(5),
        IsNg = r.GetInt32(6) == 1,
        NgReason = r.GetString(7)
    };
}
