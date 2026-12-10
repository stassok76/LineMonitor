using LineMonitor.Core.Data;
using LineMonitor.Core.Models;
using Serilog;

namespace LineMonitor.Core.Services;

public class ProductionService
{
    private readonly ProductionRepository _repo;
    private readonly RecipeRepository _recipeRepo;
    private readonly object _statsLock = new();

    private bool _lastClamped;
    private LineStatus? _clampedSample;
    private DateTime _statsDate;
    private ProductionStats _todayStats;

    public event Action<ProductionRecord, ProductionStats>? RecordCreated;

    public ProductionService(PollingService polling, ProductionRepository repo, RecipeRepository recipeRepo)
    {
        _repo = repo;
        _recipeRepo = recipeRepo;
        _statsDate = DateTime.Today;
        _todayStats = _repo.GetTodayStats();

        polling.StatusUpdated += OnStatusUpdated;
    }

    public ProductionStats GetTodayStats()
    {
        lock (_statsLock)
        {
            RefreshDateIfNeeded();
            return _todayStats;
        }
    }

    private void OnStatusUpdated(LineStatus s)
    {
        // 运行中气缸夹紧期间持续刷新最新测量快照；气缸松开（下降沿）视为一次电芯测试周期完成
        if (s.CylinderClamped)
        {
            if (s.State == DeviceState.Running || _clampedSample != null)
                _clampedSample = s;
        }
        else if (_lastClamped && _clampedSample != null)
        {
            RecordCycle(_clampedSample with { Time = s.Time });
            _clampedSample = null;
        }

        _lastClamped = s.CylinderClamped;
    }

    public ProductionRecord RecordCycle(LineStatus s)
    {
        string recipeName = _recipeRepo.GetActive()?.Name ?? "未指定";
        string ngReason = DescribeNgReason(s);

        var draft = new ProductionRecord
        {
            Time = s.Time,
            RecipeName = recipeName,
            Voltage = s.Voltage,
            Resistance = s.Resistance,
            Temperature = s.Temperature,
            IsNg = s.IsNg,
            NgReason = ngReason
        };

        long id = _repo.Insert(draft);
        ProductionRecord saved = draft with { Id = id };

        ProductionStats stats;
        lock (_statsLock)
        {
            RefreshDateIfNeeded();
            _todayStats = _todayStats with
            {
                Total = _todayStats.Total + 1,
                OkCount = _todayStats.OkCount + (saved.IsNg ? 0 : 1),
                NgCount = _todayStats.NgCount + (saved.IsNg ? 1 : 0)
            };
            stats = _todayStats;
        }

        Log.Information(
            "生产记录 #{Id}：配方={Recipe} 电压={Voltage:F3}V 内阻={Resistance:F1}mΩ 温度={Temp:F1}℃ 判定={Result} {Reason}",
            saved.Id, saved.RecipeName, saved.Voltage, saved.Resistance, saved.Temperature,
            saved.IsNg ? "NG" : "OK", saved.NgReason);

        RecordCreated.SafeInvoke(saved, stats);
        return saved;
    }

    public static string DescribeNgReason(LineStatus s)
    {
        if (!s.IsNg) return "";

        var reasons = new List<string>();
        if (s.Alarms.HasFlag(AlarmBits.VoltageNg)) reasons.Add("电压偏低");
        if (s.Alarms.HasFlag(AlarmBits.ResistanceNg)) reasons.Add("内阻偏高");
        if (s.Alarms.HasFlag(AlarmBits.OverTemp)) reasons.Add("热缩超温");

        return reasons.Count > 0 ? string.Join("、", reasons) : "判定NG";
    }

    private void RefreshDateIfNeeded()
    {
        DateTime today = DateTime.Today;
        if (today == _statsDate) return;

        _statsDate = today;
        _todayStats = _repo.GetTodayStats();
    }
}
