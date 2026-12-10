namespace LineMonitor.Core.Models;

public class Recipe
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public double TempMax { get; set; }     // 热缩温度上限，℃
    public double VoltMin { get; set; }     // 电压下限，V
    public double ResistMax { get; set; }   // 内阻上限，mΩ
    public bool IsActive { get; set; }      // 是否当前使用的配方

    // 检查参数是否合理，不合理返回错误信息，合理返回 null
    public string? Validate()
    {
        if (string.IsNullOrWhiteSpace(Name)) return "配方名不能为空";
        if (TempMax is < 20 or > 150) return "温度上限应在 20~150 ℃";
        if (VoltMin is < 2.5 or > 4.3) return "电压下限应在 2.5~4.3 V";
        if (ResistMax is < 1 or > 100) return "内阻上限应在 1~100 mΩ";
        return null;
    }
}