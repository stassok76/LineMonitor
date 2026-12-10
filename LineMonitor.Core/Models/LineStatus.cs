namespace LineMonitor.Core.Models;

public record LineStatus
{
    // ===== 新增：18650 工位数据 =====
    public DeviceState State { get; init; }
    public AlarmBits Alarms { get; init; }
    public double Voltage { get; init; }        // V，已经除过 1000
    public double Resistance { get; init; }     // mΩ，已经除过 10
    public bool IsNg { get; init; }
    public ushort Heartbeat { get; init; }
    public bool LightCurtainBlocked { get; init; }
    public bool EStopPressed { get; init; }
    public bool CylinderClamped { get; init; }

    // ===== 保留：老代码还在用 =====
    public bool Running { get; init; }
    public bool Alarm { get; init; }
    public double Temperature { get; init; }    // ℃，已经除过 10
    public uint Count { get; init; }            // ESP32 暂时没有产量计数，先为 0
    public DateTime Time { get; init; }
}