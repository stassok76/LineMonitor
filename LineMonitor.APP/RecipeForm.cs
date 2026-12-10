using LineMonitor.Core.Data;
using LineMonitor.Core.Models;
using LineMonitor.Core.Services;
using Microsoft.Data.Sqlite;

namespace LineMonitor.APP;

public partial class RecipeForm : Form
{
    private readonly RecipeRepository _repo;
    private readonly PlcService _plc;
    private int? _editingId;     // 正在编辑哪个配方；null 表示"新建，还没保存"

    public RecipeForm(RecipeRepository repo, PlcService plc)
    {
        InitializeComponent();
        _repo = repo;
        _plc = plc;
        LoadList();
    }

    private void LoadList(int? selectId = null)
    {
        dgvRecipes.DataSource = _repo.GetAll();

        dgvRecipes.Columns["Id"].Visible = false;
        dgvRecipes.Columns["Name"].HeaderText = "名称";
        dgvRecipes.Columns["TempMax"].HeaderText = "温度上限";
        dgvRecipes.Columns["VoltMin"].HeaderText = "电压下限";
        dgvRecipes.Columns["ResistMax"].HeaderText = "内阻上限";
        dgvRecipes.Columns["IsActive"].HeaderText = "当前";

        // 保存后重新选中刚才那一行
        if (selectId != null)
        {
            foreach (DataGridViewRow row in dgvRecipes.Rows)
                if (((Recipe)row.DataBoundItem).Id == selectId)
                    dgvRecipes.CurrentCell = row.Cells["Name"];
        }
    }

    private void dgvRecipes_SelectionChanged(object sender, EventArgs e)
    {
        if (dgvRecipes.CurrentRow?.DataBoundItem is not Recipe r) return;

        _editingId = r.Id;
        txtName.Text = r.Name;
        numTempMax.Value = (decimal)r.TempMax;
        numVoltMin.Value = (decimal)r.VoltMin;
        numResistMax.Value = (decimal)r.ResistMax;
    }

    // 从右边输入框组装一个 Recipe
    private Recipe ReadFields() => new()
    {
        Id = _editingId ?? 0,
        Name = txtName.Text.Trim(),
        TempMax = (double)numTempMax.Value,
        VoltMin = (double)numVoltMin.Value,
        ResistMax = (double)numResistMax.Value
    };
    private void btnNew_Click(object sender, EventArgs e)
    {
        _editingId = null;
        dgvRecipes.ClearSelection();
        txtName.Text = "";
        txtName.Focus();
    }

    private void btnSave_Click(object sender, EventArgs e)
    {
        Recipe r = ReadFields();
        string? error = r.Validate();
        if (error != null) { MessageBox.Show(error); return; }

        try
        {
            if (_editingId == null) _editingId = _repo.Insert(r);
            else _repo.Update(r);
            LoadList(_editingId);
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            MessageBox.Show("配方名已存在，换一个名字");
        }
    }

    private void btnDelete_Click(object sender, EventArgs e)
    {
        if (_editingId == null) return;
        if (MessageBox.Show($"确定删除配方「{txtName.Text}」？", "确认",
                MessageBoxButtons.YesNo) != DialogResult.Yes) return;

        if (!_repo.Delete(_editingId.Value))
        {
            MessageBox.Show("当前正在使用的配方不能删除");
            return;
        }
        _editingId = null;
        LoadList();
    }

    private async void btnApply_Click(object sender, EventArgs e)
    {
        if (_editingId == null) { MessageBox.Show("请先保存配方"); return; }

        Recipe r = ReadFields();
        if (MessageBox.Show($"确定把「{r.Name}」下发到设备？\n建议在待机状态下操作。", "确认",
                MessageBoxButtons.YesNo) != DialogResult.Yes) return;

        btnApply.Enabled = false;
        try
        {
            await _plc.WriteRecipeAsync(r);    // 先写设备
            _repo.SetActive(r.Id);             // 设备写成功了，再标记为当前
            LoadList(r.Id);
            MessageBox.Show("下发成功");
        }
        catch (Exception ex)
        {
            MessageBox.Show("下发失败：" + ex.Message);
        }
        finally
        {
            btnApply.Enabled = true;
        }
    }

    private async void btnReadDevice_Click(object sender, EventArgs e)
    {
        try
        {
            Recipe r = await _plc.ReadRecipeAsync();
            _editingId = null;                 // 读回来的当成一个新配方，可以起名保存
            dgvRecipes.ClearSelection();
            txtName.Text = "";
            numTempMax.Value = (decimal)r.TempMax;
            numVoltMin.Value = (decimal)r.VoltMin;
            numResistMax.Value = (decimal)r.ResistMax;
        }
        catch (Exception ex)
        {
            MessageBox.Show("读取失败：" + ex.Message);
        }
    }

    
}