using System.Text;
using LineMonitor.Core.Data;
using LineMonitor.Core.Models;
using LineMonitor.Core.Services;
using Microsoft.Data.Sqlite;

namespace LineMonitor.Tests;

public class BusinessLogicTests : IDisposable
{
    private readonly string _tempDir;
    private readonly Database _db;

    public BusinessLogicTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "LineMonitorTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _db = new Database(Path.Combine(_tempDir, "test.db"));
        _db.CreateTables();
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Theory]
    [InlineData("", 80, 3.0, 40, false)]
    [InlineData("正常配方", 19.9, 3.0, 40, false)]
    [InlineData("正常配方", 80, 2.4, 40, false)]
    [InlineData("正常配方", 80, 3.0, 101, false)]
    [InlineData("18650-标准", 80, 3.0, 40, true)]
    public void RecipeValidate_ChecksBoundaries(string name, double tempMax, double voltMin, double resistMax, bool expectedValid)
    {
        var r = new Recipe { Name = name, TempMax = tempMax, VoltMin = voltMin, ResistMax = resistMax };
        string? error = r.Validate();

        if (expectedValid) Assert.Null(error);
        else Assert.NotNull(error);
    }

    [Fact]
    public void AlarmService_Describe_FormatsWatchedAlarmsOnly()
    {
        AlarmBits bits = AlarmBits.EStop | AlarmBits.OverTemp | AlarmBits.VoltageNg;
        Assert.Equal("急停、热缩超温", AlarmService.Describe(bits));
        Assert.Equal("", AlarmService.Describe(AlarmBits.VoltageNg | AlarmBits.ResistanceNg));
    }

    [Fact]
    public void ProductionService_RecordCycle_PersistsAndUpdatesStatsAndExportsCsv()
    {
        var prodRepo = new ProductionRepository(_db);
        var recipeRepo = new RecipeRepository(_db);
        using var master = new SimulatedModbusMaster(seed: 7);
        var polling = new PollingService(new PlcService(master));
        var service = new ProductionService(polling, prodRepo, recipeRepo);

        var events = new List<(ProductionRecord Record, ProductionStats Stats)>();
        service.RecordCreated += (r, s) => events.Add((r, s));

        DateTime now = DateTime.Now;
        service.RecordCycle(new LineStatus
        {
            Time = now,
            State = DeviceState.Running,
            Voltage = 3.720,
            Resistance = 22.5,
            Temperature = 42.1,
            IsNg = false
        });

        service.RecordCycle(new LineStatus
        {
            Time = now.AddSeconds(2),
            State = DeviceState.Running,
            Voltage = 2.810,
            Resistance = 48.2,
            Temperature = 43.0,
            IsNg = true,
            Alarms = AlarmBits.VoltageNg | AlarmBits.ResistanceNg
        });

        Assert.Equal(2, events.Count);
        ProductionStats stats = service.GetTodayStats();
        Assert.Equal(2, stats.Total);
        Assert.Equal(1, stats.OkCount);
        Assert.Equal(1, stats.NgCount);
        Assert.Equal(50.0, stats.YieldRate, precision: 1);

        List<ProductionRecord> recent = prodRepo.GetRecent(10);
        Assert.Equal(2, recent.Count);
        Assert.Equal("电压偏低、内阻偏高", recent[0].NgReason);
        Assert.Equal("18650-默认", recent[0].RecipeName);

        string csvPath = Path.Combine(_tempDir, "export.csv");
        CsvExportService.ExportProductionRecords(csvPath, recent);

        byte[] raw = File.ReadAllBytes(csvPath);
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, raw[..3]); // UTF-8 BOM

        string[] lines = File.ReadAllLines(csvPath, Encoding.UTF8);
        Assert.Equal(3, lines.Length);
        Assert.StartsWith("编号,时间,配方,电压(V),内阻(mΩ),温度(℃),判定,不良原因", lines[0]);
        Assert.Contains("电压偏低、内阻偏高", lines[1]);
    }
}
