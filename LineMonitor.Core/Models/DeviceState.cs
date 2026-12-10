namespace LineMonitor.Core.Models;

// 设备状态（对应输入寄存器 0）
public enum DeviceState : ushort
{
    Idle = 0,     // 待机
    Running = 1,  // 运行
    Alarm = 2,    // 报警
    EStop = 3     // 急停
}

// 报警字（对应输入寄存器 1，每一位一个报警）
[Flags]
public enum AlarmBits : ushort
{
    None = 0,
    EStop = 1 << 0,
    LightCurtain = 1 << 1,
    OverTemp = 1 << 2,
    VoltageNg = 1 << 3,
    ResistanceNg = 1 << 4,
}