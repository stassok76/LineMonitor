namespace LineMonitor.Core.Models;

public record ProductionRecord
{
    public long Id { get; init; }
    public DateTime Time { get; init; }
    public string RecipeName { get; init; } = "";
    public double Voltage { get; init; }        // V
    public double Resistance { get; init; }     // mΩ
    public double Temperature { get; init; }    // ℃
    public bool IsNg { get; init; }
    public string NgReason { get; init; } = "";
}

public record ProductionStats
{
    public int Total { get; init; }
    public int OkCount { get; init; }
    public int NgCount { get; init; }
    public double YieldRate => Total == 0 ? 0.0 : OkCount * 100.0 / Total;
}
