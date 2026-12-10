namespace LineMonitor.Core.Config;

public class AppSettings
{
    public PlcSettings Plc { get; set; } = new();
    public int PollIntervalMs { get; set; } = 500;
    public int HistoryIntervalSeconds { get; set; } = 5;
    public string DatabaseFile { get; set; } = "linemonitor.db";
}

public class PlcSettings
{
    public string Mode { get; set; } = "Rtu";      // "Rtu" 连 ESP32，"Tcp" 连 OpenPLC，"Sim" 内存模拟

    // RTU
    public string PortName { get; set; } = "COM7";
    public int BaudRate { get; set; } = 115200;

    // TCP
    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 502;

    public byte UnitId { get; set; } = 1;
    public int TimeoutMs { get; set; } = 1000;
}