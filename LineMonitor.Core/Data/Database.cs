using Microsoft.Data.Sqlite;

namespace LineMonitor.Core.Data;

public class Database
{
    private readonly string _connectionString;
    public const string TimeFormat = "yyyy-MM-dd HH:mm:ss.fff";

    public Database(string filePath)
    {
        _connectionString = $"Data Source={filePath}";
    }

    public SqliteConnection Open()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        return conn;
    }

    public void CreateTables()
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
        PRAGMA journal_mode = WAL;
        PRAGMA busy_timeout = 3000;

        CREATE TABLE IF NOT EXISTS alarm_log (
            id          INTEGER PRIMARY KEY AUTOINCREMENT,
            time        TEXT    NOT NULL,
            is_active   INTEGER NOT NULL,
            message     TEXT    NOT NULL,
            temperature REAL    NOT NULL
        );

        CREATE TABLE IF NOT EXISTS line_history (
            id          INTEGER PRIMARY KEY AUTOINCREMENT,
            time        TEXT    NOT NULL,
            running     INTEGER NOT NULL,
            alarm       INTEGER NOT NULL,
            temperature REAL    NOT NULL,
            count       INTEGER NOT NULL
        );

        CREATE INDEX IF NOT EXISTS ix_history_time ON line_history(time);

        CREATE TABLE IF NOT EXISTS recipe (
            id         INTEGER PRIMARY KEY AUTOINCREMENT,
            name       TEXT    NOT NULL UNIQUE,
            temp_max   REAL    NOT NULL,
            volt_min   REAL    NOT NULL,
            resist_max REAL    NOT NULL,
            is_active  INTEGER NOT NULL DEFAULT 0
        );

        INSERT INTO recipe (name, temp_max, volt_min, resist_max, is_active)
        SELECT '18650-默认', 80.0, 3.0, 40.0, 1
        WHERE NOT EXISTS (SELECT 1 FROM recipe);

        CREATE TABLE IF NOT EXISTS production_record (
            id          INTEGER PRIMARY KEY AUTOINCREMENT,
            time        TEXT    NOT NULL,
            recipe_name TEXT    NOT NULL,
            voltage     REAL    NOT NULL,
            resistance  REAL    NOT NULL,
            temperature REAL    NOT NULL,
            is_ng       INTEGER NOT NULL,
            ng_reason   TEXT    NOT NULL
        );

        CREATE INDEX IF NOT EXISTS ix_production_time ON production_record(time);
        """;
        cmd.ExecuteNonQuery();
    }
}