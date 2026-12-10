using LineMonitor.Core.Config;
using LineMonitor.Core.Data;
using LineMonitor.Core.Models;
using LineMonitor.Core.Services;
using LineMonitor.Modbus;
using Serilog;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace LineMonitor.APP;

public partial class MainForm : Form
{
    private readonly ModbusMaster _master;
    private readonly PlcService _plc;
    private readonly PollingService _polling;
    private readonly AlarmService _alarm;
    private readonly Database _db;
    private readonly AlarmRepository _alarmRepo;
    private readonly HistoryRecorder _recorder;
    private readonly ScottPlot.Plottables.DataLogger _tempLogger;
    private readonly HistoryRepository _historyRepo;
    private readonly RecipeRepository _recipeRepo;
    private readonly ProductionRepository _productionRepo;
    private readonly ProductionService _production;

    public MainForm(AppSettings settings)
    {
        InitializeComponent();
        _db = new Database(Path.Combine(AppContext.BaseDirectory, settings.DatabaseFile));
        _db.CreateTables();

        _tempLogger = plotTemp.Plot.Add.DataLogger();
        InitChart();

        _alarmRepo = new AlarmRepository(_db);

        _recipeRepo = new RecipeRepository(_db);
        _productionRepo = new ProductionRepository(_db);

        _master = CreateMaster(settings.Plc);

        _plc = new PlcService(_master);
        _polling = new PollingService(_plc)
        {
            IntervalMs = settings.PollIntervalMs
        };

        _polling.StatusUpdated += OnStatusUpdated;
        _polling.ConnectionChanged += OnConnectionChanged;
        _polling.ErrorOccurred += OnError;

        _alarm = new AlarmService(_polling);
        _alarm.AlarmChanged += OnAlarmChanged;
        _alarm.AlarmChanged += _alarmRepo.Insert;

        _historyRepo = new HistoryRepository(_db);
        _recorder = new HistoryRecorder(_polling, _historyRepo)
        {
            Interval = TimeSpan.FromSeconds(settings.HistoryIntervalSeconds)
        };

        _production = new ProductionService(_polling, _productionRepo, _recipeRepo);
        _production.RecordCreated += OnProductionRecordCreated;
    }

    private static ModbusMaster CreateMaster(PlcSettings s)
    {
        ModbusMaster master = s.Mode.ToUpperInvariant() switch
        {
            "TCP" => new ModbusTcpMaster(s.Host, s.Port),
            "SIM" => new SimulatedModbusMaster(),
            _ => new ModbusRtuMaster(s.PortName, s.BaudRate)
        };

        master.UnitId = s.UnitId;
        master.TimeoutMs = s.TimeoutMs;
        return master;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        foreach (AlarmEvent a in _alarmRepo.GetRecent(100))
            lvAlarms.Items.Add(CreateAlarmItem(a));

        ShowProductionStats(_production.GetTodayStats());
        _polling.Start();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _polling.Stop();
        _master.Dispose();
        base.OnFormClosing(e);
    }
    private void OnStatusUpdated(LineStatus s)
    {
        if (IsDisposed) return;
        BeginInvoke(() => ShowStatus(s));
    }

    private void ShowStatus(LineStatus s)
    {
        // 设备状态：颜色和三色灯一致
        (lblRunning.Text, lblRunning.ForeColor) = s.State switch
        {
            DeviceState.Idle => ("待机", Color.Goldenrod),
            DeviceState.Running => ("运行中", Color.Green),
            DeviceState.Alarm => ("报警", Color.Red),
            DeviceState.EStop => ("急停！", Color.Red),
            _ => ("未知", Color.Gray)
        };

        // 报警：具体是哪几种
        string alarms = AlarmService.Describe(s.Alarms);
        lblAlarm.Text = alarms == "" ? "正常" : alarms;
        lblAlarm.ForeColor = alarms == "" ? Color.Green : Color.Red;

        // 测量值
        lblTemperature.Text = $"{s.Temperature:F1} ℃";
        lblVoltage.Text = $"{s.Voltage:F3} V";
        lblResistance.Text = $"{s.Resistance:F1} mΩ";

        // 判定
        lblResult.Text = s.IsNg ? "NG" : "OK";
        lblResult.ForeColor = s.IsNg ? Color.Red : Color.Green;

        // 其他
        lblHeartbeat.Text = s.Heartbeat.ToString();
        lblTime.Text = s.Time.ToString("HH:mm:ss");
        lblError.Text = "";

        UpdateChart(s);
    }

    private void OnProductionRecordCreated(ProductionRecord record, ProductionStats stats)
    {
        if (IsDisposed) return;
        BeginInvoke(() => ShowProductionStats(stats));
    }

    private void ShowProductionStats(ProductionStats stats)
    {
        lblCount.Text = $"今日：{stats.Total}（OK {stats.OkCount} / NG {stats.NgCount}，良率 {stats.YieldRate:F1}%）";
    }

    private void UpdateChart(LineStatus s)
    {
        double x = s.Time.ToOADate();
        _tempLogger.Add(x, s.Temperature);

        plotTemp.Plot.Axes.SetLimitsX(s.Time.AddMinutes(-2).ToOADate(), x);
        plotTemp.Refresh();
    }

    private void OnConnectionChanged(bool connected)
    {
        if (connected) _ = DownloadActiveRecipeAsync();

        if (IsDisposed) return;
        BeginInvoke(() =>
        {
            lblConnection.Text = connected ? "● 已连接" : "● 未连接";
            lblConnection.ForeColor = connected ? Color.Green : Color.Red;
        });
    }

    private void OnError(string message)
    {
        if (IsDisposed) return;
        BeginInvoke(() => lblError.Text = $"{DateTime.Now:HH:mm:ss}  {message}");
    }

    private async void btnStart_Click(object sender, EventArgs e)
    {
        Log.Information("用户操作：启动产线");
        btnStart.Enabled = false;
        try
        {
            await _plc.StartAsync();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "启动命令发送失败");
            MessageBox.Show($"启动失败：{ex.Message}");
        }
        finally
        {
            btnStart.Enabled = true;
        }
    }

    private async void btnStop_Click(object sender, EventArgs e)
    {
        btnStop.Enabled = false;
        try
        {
            await _plc.StopAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"停止失败：{ex.Message}");
        }
        finally
        {
            btnStop.Enabled = true;
        }
    }

    private void OnAlarmChanged(AlarmEvent a)
    {
        if (IsDisposed) return;
        BeginInvoke(() => lvAlarms.Items.Insert(0, CreateAlarmItem(a)));
    }

    private static ListViewItem CreateAlarmItem(AlarmEvent a)
    {
        var item = new ListViewItem(a.Time.ToString("yyyy-MM-dd HH:mm:ss"));
        item.SubItems.Add(a.Message);
        item.SubItems.Add($"{a.Temperature:F1} ℃");
        item.ForeColor = a.IsActive ? Color.Red : Color.Green;
        return item;
    }

    private void InitChart()
    {
        plotTemp.Plot.Font.Set("Microsoft YaHei");   // 微软雅黑，Windows 自带            // 自动选字体，让中文能正常显示
        plotTemp.Plot.Title("实时温度");
        plotTemp.Plot.YLabel("温度 (℃)");
        plotTemp.Plot.Axes.DateTimeTicksBottom();    // 横轴显示成时间

        _tempLogger.ManageAxisLimits = false;        // 坐标范围由我们自己控制
        plotTemp.Plot.Axes.SetLimitsY(0, 100);       // 纵轴固定 0~100℃

        var alarmLine = plotTemp.Plot.Add.HorizontalLine(80);
        alarmLine.Color = ScottPlot.Colors.Red;
        alarmLine.LinePattern = ScottPlot.LinePattern.Dashed;
    }

    private void btnHistory_Click(object sender, EventArgs e)
    {
        var form = new HistoryForm(_historyRepo);
        form.Show();
    }

    private void btnProduction_Click(object sender, EventArgs e)
    {
        var form = new ProductionForm(_productionRepo);
        form.Show();
    }

    private async void btnReset_Click(object sender, EventArgs e)
    {
        try
        {
            await _plc.ResetAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show("复位失败：" + ex.Message);
        }
    }

    private void btnRecipe_Click_Click(object sender, EventArgs e)
    {
        using var form = new RecipeForm(_recipeRepo, _plc);
        form.ShowDialog(this);
    }

    private async Task DownloadActiveRecipeAsync()
    {
        Recipe? r = _recipeRepo.GetActive();
        if (r == null)
        {
            Log.Warning("没有当前配方，跳过自动下发");
            return;
        }

        try
        {
            await _plc.WriteRecipeAsync(r);
            Log.Information("已自动下发配方 {Name}", r.Name);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "自动下发配方失败");
        }
    }
}