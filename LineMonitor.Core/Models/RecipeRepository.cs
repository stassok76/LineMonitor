using LineMonitor.Core.Models;
using Microsoft.Data.Sqlite;

namespace LineMonitor.Core.Data;

public class RecipeRepository
{
    private readonly Database _db;

    public RecipeRepository(Database db)
    {
        _db = db;
    }

    public List<Recipe> GetAll()
    {
        using var conn = _db.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, name, temp_max, volt_min, resist_max, is_active
            FROM recipe
            ORDER BY id
            """;

        var list = new List<Recipe>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            list.Add(ReadRecipe(reader));
        return list;
    }

    public Recipe? GetActive()
    {
        using var conn = _db.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, name, temp_max, volt_min, resist_max, is_active
            FROM recipe
            WHERE is_active = 1
            LIMIT 1
            """;

        using var reader = cmd.ExecuteReader();
        return reader.Read() ? ReadRecipe(reader) : null;
    }

    // 两个查询都要把一行转成 Recipe，抽成一个方法
    private static Recipe ReadRecipe(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0),
        Name = r.GetString(1),
        TempMax = r.GetDouble(2),
        VoltMin = r.GetDouble(3),
        ResistMax = r.GetDouble(4),
        IsActive = r.GetInt32(5) == 1
    };
    public int Insert(Recipe r)
    {
        using var conn = _db.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO recipe (name, temp_max, volt_min, resist_max)
            VALUES (@name, @tempMax, @voltMin, @resistMax);
            SELECT last_insert_rowid();
            """;
        AddParams(cmd, r);
        return (int)(long)cmd.ExecuteScalar()!;
    }

    public void Update(Recipe r)
    {
        using var conn = _db.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE recipe
            SET name = @name, temp_max = @tempMax, volt_min = @voltMin, resist_max = @resistMax
            WHERE id = @id
            """;
        AddParams(cmd, r);
        cmd.Parameters.AddWithValue("@id", r.Id);
        cmd.ExecuteNonQuery();
    }

    private static void AddParams(SqliteCommand cmd, Recipe r)
    {
        cmd.Parameters.AddWithValue("@name", r.Name);
        cmd.Parameters.AddWithValue("@tempMax", r.TempMax);
        cmd.Parameters.AddWithValue("@voltMin", r.VoltMin);
        cmd.Parameters.AddWithValue("@resistMax", r.ResistMax);
    }

    // 返回 false 表示没删（不能删当前正在用的配方）
    public bool Delete(int id)
    {
        using var conn = _db.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM recipe WHERE id = @id AND is_active = 0";
        cmd.Parameters.AddWithValue("@id", id);
        return cmd.ExecuteNonQuery() > 0;
    }

    // 把指定配方设为当前，其他全部取消
    public void SetActive(int id)
    {
        using var conn = _db.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE recipe
            SET is_active = CASE WHEN id = @id THEN 1 ELSE 0 END
            """;
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }
}