using LineMonitor.Core.Data;
using LineMonitor.Core.Models;
using LineMonitor.Core.Services;
using Serilog;

namespace LineMonitor.APP;

public partial class HistoryForm : Form
{
    private readonly HistoryRepository _repo;
    private List<LineStatus> _lastData = new();

    public HistoryForm(HistoryRepository repo)
    {
        InitializeComponent();
        _repo = repo;

        dtpTo.Value = DateTime.Now;
        dtpFrom.Value = DateTime.Now.AddHours(-1);    // 默认查最近 1 小时

        plotHistory.Plot.Axes.DateTimeTicksBottom();
    }

    private void btnQuery_Click(object sender, EventArgs e)
    {
        DateTime from = dtpFrom.Value;
        DateTime to = dtpTo.Value;
        if (from >= to)
        {
            MessageBox.Show("开始时间必须早于结束时间");
            return;
        }

        List<LineStatus> data = _repo.GetRange(from, to);
        _lastData = data;

        plotHistory.Plot.Clear();
        if (data.Count == 0)
        {
            lblInfo.Text = "这段时间没有数据";
            plotHistory.Refresh();
            return;
        }

        double[] xs = data.Select(d => d.Time.ToOADate()).ToArray();
        double[] ys = data.Select(d => d.Temperature).ToArray();

        var line = plotHistory.Plot.Add.Scatter(xs, ys);
        line.MarkerSize = 0;                 // 只画线，不画点

        plotHistory.Plot.Axes.AutoScale();
        plotHistory.Refresh();

        lblInfo.Text = $"共 {data.Count} 条　最高 {ys.Max():F1} ℃　最低 {ys.Min():F1} ℃";
    }

    private void btnExport_Click(object sender, EventArgs e)
    {
        if (_lastData.Count == 0)
        {
            MessageBox.Show("请先查询到数据后再导出", "提示");
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "CSV 文件 (*.csv)|*.csv",
            FileName = $"历史温度_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            CsvExportService.ExportHistory(dialog.FileName, _lastData);
            Log.Information("导出历史数据 CSV：{Path}（{Count} 条）", dialog.FileName, _lastData.Count);
            MessageBox.Show($"已导出 {_lastData.Count} 条记录到：\n{dialog.FileName}", "导出成功");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "导出历史数据 CSV 失败");
            MessageBox.Show($"导出失败：{ex.Message}", "错误");
        }
    }
}