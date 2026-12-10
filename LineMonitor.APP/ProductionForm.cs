using LineMonitor.Core.Data;
using LineMonitor.Core.Models;
using LineMonitor.Core.Services;
using Serilog;

namespace LineMonitor.APP;

public class ProductionForm : Form
{
    private readonly ProductionRepository _repo;
    private readonly DateTimePicker _dtpFrom;
    private readonly DateTimePicker _dtpTo;
    private readonly Button _btnQuery;
    private readonly Button _btnExport;
    private readonly Label _lblSummary;
    private readonly DataGridView _dgvRecords;

    private List<ProductionRecord> _currentRecords = new();

    public ProductionForm(ProductionRepository repo)
    {
        _repo = repo;

        Text = "生产记录与良率统计";
        Size = new Size(980, 620);
        StartPosition = FormStartPosition.CenterParent;

        var topPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(10, 8, 10, 4),
            WrapContents = false
        };

        _dtpFrom = new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "yyyy-MM-dd HH:mm",
            Width = 175,
            Value = DateTime.Today
        };
        _dtpTo = new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "yyyy-MM-dd HH:mm",
            Width = 175,
            Value = DateTime.Now.AddMinutes(1)
        };

        _btnQuery = new Button { Text = "查询", Width = 90, Height = 30 };
        _btnQuery.Click += (_, _) => Query();

        _btnExport = new Button { Text = "导出 CSV", Width = 100, Height = 30 };
        _btnExport.Click += (_, _) => ExportCsv();

        topPanel.Controls.Add(new Label { Text = "开始：", AutoSize = true, Padding = new Padding(0, 6, 0, 0) });
        topPanel.Controls.Add(_dtpFrom);
        topPanel.Controls.Add(new Label { Text = "结束：", AutoSize = true, Padding = new Padding(10, 6, 0, 0) });
        topPanel.Controls.Add(_dtpTo);
        topPanel.Controls.Add(_btnQuery);
        topPanel.Controls.Add(_btnExport);

        _lblSummary = new Label
        {
            Dock = DockStyle.Top,
            Height = 32,
            Padding = new Padding(12, 6, 12, 4),
            Font = new Font("Microsoft YaHei", 10F, FontStyle.Bold),
            Text = "总计：0   OK：0   NG：0   良率：0.0%"
        };

        _dgvRecords = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowHeadersVisible = false
        };
        _dgvRecords.CellFormatting += DgvRecords_CellFormatting;

        Controls.Add(_dgvRecords);
        Controls.Add(_lblSummary);
        Controls.Add(topPanel);

        Load += (_, _) => Query();
    }

    private void Query()
    {
        DateTime from = _dtpFrom.Value;
        DateTime to = _dtpTo.Value;
        if (from >= to)
        {
            MessageBox.Show("开始时间必须早于结束时间", "提示");
            return;
        }

        _currentRecords = _repo.GetRange(from, to);
        ProductionStats stats = _repo.GetStats(from, to);

        _lblSummary.Text = $"总计：{stats.Total}    OK：{stats.OkCount}    NG：{stats.NgCount}    良率：{stats.YieldRate:F1}%";

        _dgvRecords.DataSource = _currentRecords.Select(r => new
        {
            编号 = r.Id,
            时间 = r.Time.ToString("yyyy-MM-dd HH:mm:ss"),
            配方 = r.RecipeName,
            电压V = r.Voltage.ToString("F3"),
            内阻mΩ = r.Resistance.ToString("F1"),
            温度C = r.Temperature.ToString("F1"),
            判定 = r.IsNg ? "NG" : "OK",
            不良原因 = r.NgReason
        }).ToList();
    }

    private void DgvRecords_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _currentRecords.Count) return;

        if (_currentRecords[e.RowIndex].IsNg)
        {
            e.CellStyle!.BackColor = Color.MistyRose;
            e.CellStyle.ForeColor = Color.DarkRed;
        }
    }

    private void ExportCsv()
    {
        if (_currentRecords.Count == 0)
        {
            MessageBox.Show("当前没有可导出的生产记录", "提示");
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "CSV 文件 (*.csv)|*.csv",
            FileName = $"生产记录_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            CsvExportService.ExportProductionRecords(dialog.FileName, _currentRecords);
            Log.Information("导出生产记录 CSV：{Path}（{Count} 条）", dialog.FileName, _currentRecords.Count);
            MessageBox.Show($"已导出 {_currentRecords.Count} 条记录到：\n{dialog.FileName}", "导出成功");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "导出生产记录 CSV 失败");
            MessageBox.Show($"导出失败：{ex.Message}", "错误");
        }
    }
}
