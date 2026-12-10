namespace LineMonitor.Core.Models;

public static class PlcAddress
{
    public const byte UnitId = 1;

    // ===== 线圈（01 读 / 05 写）—— 命令 =====
    public const ushort StartCmd = 0;
    public const ushort StopCmd = 1;
    public const ushort ResetCmd = 2;
    public const ushort CylinderCmd = 3;

    // ===== 离散输入（02）—— 开关量反馈 =====
    public const ushort Curtain = 0;
    public const ushort EStop = 1;
    public const ushort Cylinder = 2;
    public const ushort DiCount = 3;

    // ===== 输入寄存器（04）—— 测量值 =====
    public const ushort State = 0;
    public const ushort AlarmWord = 1;
    public const ushort Voltage = 2;
    public const ushort Resistance = 3;
    public const ushort Temperature = 4;
    public const ushort Result = 5;
    public const ushort Heartbeat = 6;
    public const ushort IrCount = 7;

    // ===== 保持寄存器（03 / 06）—— 配方 =====
    public const ushort TempMax = 0;
    public const ushort VoltMin = 1;
    public const ushort ResistMax = 2;
}