using System.Text;
using LineMonitor.Core.Models;

namespace LineMonitor.Core.Services;

public static class CsvExportService
{
    // 带 UTF-8 BOM，确保 Windows Excel 直接双击打开不乱码
    private static readonly Encoding Utf8Bom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);

    public static void ExportProductionRecords(string filePath, IEnumerable<ProductionRecord> records)
    {
        using var writer = new StreamWriter(filePath, append: false, Utf8Bom);
        writer.WriteLine("编号,时间,配方,电压(V),内阻(mΩ),温度(℃),判定,不良原因");

        foreach (ProductionRecord r in records)
        {
            writer.WriteLine(string.Join(",",
                r.Id,
                Escape(r.Time.ToString("yyyy-MM-dd HH:mm:ss.fff")),
                Escape(r.RecipeName),
                r.Voltage.ToString("F3"),
                r.Resistance.ToString("F1"),
                r.Temperature.ToString("F1"),
                r.IsNg ? "NG" : "OK",
                Escape(r.NgReason)));
        }
    }

    public static void ExportHistory(string filePath, IEnumerable<LineStatus> history)
    {
        using var writer = new StreamWriter(filePath, append: false, Utf8Bom);
        writer.WriteLine("时间,运行状态,报警状态,温度(℃),产量");

        foreach (LineStatus s in history)
        {
            writer.WriteLine(string.Join(",",
                Escape(s.Time.ToString("yyyy-MM-dd HH:mm:ss.fff")),
                s.Running ? "运行" : "停止",
                s.Alarm ? "报警" : "正常",
                s.Temperature.ToString("F1"),
                s.Count));
        }
    }

    public static void ExportAlarms(string filePath, IEnumerable<AlarmEvent> alarms)
    {
        using var writer = new StreamWriter(filePath, append: false, Utf8Bom);
        writer.WriteLine("时间,状态,事件描述,温度(℃)");

        foreach (AlarmEvent a in alarms)
        {
            writer.WriteLine(string.Join(",",
                Escape(a.Time.ToString("yyyy-MM-dd HH:mm:ss.fff")),
                a.IsActive ? "发生" : "解除",
                Escape(a.Message),
                a.Temperature.ToString("F1")));
        }
    }

    private static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}
