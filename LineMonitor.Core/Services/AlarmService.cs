using LineMonitor.Core.Models;
using Serilog;
namespace LineMonitor.Core.Services;

public class AlarmService
{
    // 只把"设备故障"记成报警；电压/内阻 NG 是产品不良，以后进生产记录
    private static readonly AlarmBits[] Watched =
    {
        AlarmBits.EStop, AlarmBits.LightCurtain, AlarmBits.OverTemp
    };

    private static readonly Dictionary<AlarmBits, string> Names = new()
    {
        [AlarmBits.EStop] = "急停",
        [AlarmBits.LightCurtain] = "安全光栅触发",
        [AlarmBits.OverTemp] = "热缩超温",
    };
    private AlarmBits _last = AlarmBits.None;
    private readonly Dictionary<AlarmBits, DateTime> _startTimes = new();

    public event Action<AlarmEvent>? AlarmChanged;

    public AlarmService(PollingService polling)
    {
        polling.StatusUpdated += OnStatusUpdated;
    }

    private void OnStatusUpdated(LineStatus s)
    {
        AlarmBits changed = s.Alarms ^ _last;   // 异或：这次和上次不一样的位
        _last = s.Alarms;
        if (changed == AlarmBits.None) return;  // 没变化，不处理

        foreach (AlarmBits bit in Watched)
        {
            if (!changed.HasFlag(bit)) continue;     // 这一位没变，跳过
            Raise(bit, s.Alarms.HasFlag(bit), s);    // 现在是 1 = 发生，0 = 解除
        }
    }
    private void Raise(AlarmBits bit, bool active, LineStatus s)
    {
        string name = Names[bit];
        string message;

        if (active)
        {
            _startTimes[bit] = s.Time;
            message = $"{name} 发生";
            Log.Warning("{Message}，温度 {Temperature} ℃", message, s.Temperature);
        }
        else
        {
            TimeSpan duration = _startTimes.TryGetValue(bit, out var start)
                ? s.Time - start
                : TimeSpan.Zero;
            message = $"{name} 解除，持续 {duration.TotalSeconds:F0} 秒";
            Log.Information("{Message}，温度 {Temperature} ℃", message, s.Temperature);
        }

        AlarmChanged.SafeInvoke(new AlarmEvent
        {
            Time = s.Time,
            IsActive = active,
            Message = message,
            Temperature = s.Temperature
        });
    }

    // 把报警字翻译成文字，比如 "急停、安全光栅触发"；没有报警返回空字符串
    public static string Describe(AlarmBits alarms)
    {
        var names = Watched.Where(b => alarms.HasFlag(b))
                           .Select(b => Names[b]);
        return string.Join("、", names);
    }
}