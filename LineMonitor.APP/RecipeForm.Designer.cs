namespace LineMonitor.APP
{
    partial class RecipeForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            dgvRecipes = new DataGridView();
            txtName = new TextBox();
            numTempMax = new NumericUpDown();
            numVoltMin = new NumericUpDown();
            numResistMax = new NumericUpDown();
            btnNew = new Button();
            btnSave = new Button();
            btnDelete = new Button();
            btnApply = new Button();
            btnReadDevice = new Button();
            ((System.ComponentModel.ISupportInitialize)dgvRecipes).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numTempMax).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numVoltMin).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numResistMax).BeginInit();
            SuspendLayout();
            // 
            // dgvRecipes
            // 
            dgvRecipes.AllowUserToAddRows = false;
            dgvRecipes.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvRecipes.Location = new Point(34, 43);
            dgvRecipes.MultiSelect = false;
            dgvRecipes.Name = "dgvRecipes";
            dgvRecipes.ReadOnly = true;
            dgvRecipes.RowHeadersVisible = false;
            dgvRecipes.RowHeadersWidth = 82;
            dgvRecipes.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvRecipes.Size = new Size(577, 392);
            dgvRecipes.TabIndex = 0;
            dgvRecipes.SelectionChanged += dgvRecipes_SelectionChanged;
            // 
            // txtName
            // 
            txtName.Location = new Point(697, 54);
            txtName.Name = "txtName";
            txtName.Size = new Size(200, 38);
            txtName.TabIndex = 1;
            // 
            // numTempMax
            // 
            numTempMax.DecimalPlaces = 1;
            numTempMax.Increment = new decimal(new int[] { 5, 0, 0, 65536 });
            numTempMax.Location = new Point(672, 173);
            numTempMax.Maximum = new decimal(new int[] { 150, 0, 0, 0 });
            numTempMax.Minimum = new decimal(new int[] { 20, 0, 0, 0 });
            numTempMax.Name = "numTempMax";
            numTempMax.Size = new Size(240, 38);
            numTempMax.TabIndex = 2;
            numTempMax.Value = new decimal(new int[] { 20, 0, 0, 0 });
            // 
            // numVoltMin
            // 
            numVoltMin.DecimalPlaces = 3;
            numVoltMin.Increment = new decimal(new int[] { 1, 0, 0, 131072 });
            numVoltMin.Location = new Point(672, 282);
            numVoltMin.Maximum = new decimal(new int[] { 43, 0, 0, 65536 });
            numVoltMin.Minimum = new decimal(new int[] { 25, 0, 0, 65536 });
            numVoltMin.Name = "numVoltMin";
            numVoltMin.Size = new Size(240, 38);
            numVoltMin.TabIndex = 3;
            numVoltMin.Value = new decimal(new int[] { 25, 0, 0, 65536 });
            // 
            // numResistMax
            // 
            numResistMax.DecimalPlaces = 1;
            numResistMax.Increment = new decimal(new int[] { 5, 0, 0, 65536 });
            numResistMax.Location = new Point(672, 366);
            numResistMax.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            numResistMax.Name = "numResistMax";
            numResistMax.Size = new Size(240, 38);
            numResistMax.TabIndex = 4;
            numResistMax.Value = new decimal(new int[] { 1, 0, 0, 0 });
            // 
            // btnNew
            // 
            btnNew.Location = new Point(537, 474);
            btnNew.Name = "btnNew";
            btnNew.Size = new Size(150, 46);
            btnNew.TabIndex = 5;
            btnNew.Text = "新增";
            btnNew.UseVisualStyleBackColor = true;
            btnNew.Click += btnNew_Click;
            // 
            // btnSave
            // 
            btnSave.Location = new Point(814, 461);
            btnSave.Name = "btnSave";
            btnSave.Size = new Size(150, 46);
            btnSave.TabIndex = 6;
            btnSave.Text = "保存";
            btnSave.UseVisualStyleBackColor = true;
            btnSave.Click += btnSave_Click;
            // 
            // btnDelete
            // 
            btnDelete.Location = new Point(435, 580);
            btnDelete.Name = "btnDelete";
            btnDelete.Size = new Size(150, 46);
            btnDelete.TabIndex = 7;
            btnDelete.Text = "删除";
            btnDelete.UseVisualStyleBackColor = true;
            btnDelete.Click += btnDelete_Click;
            // 
            // btnApply
            // 
            btnApply.Location = new Point(628, 580);
            btnApply.Name = "btnApply";
            btnApply.Size = new Size(208, 46);
            btnApply.TabIndex = 8;
            btnApply.Text = "设为当前并下发";
            btnApply.UseVisualStyleBackColor = true;
            btnApply.Click += btnApply_Click;
            // 
            // btnReadDevice
            // 
            btnReadDevice.Location = new Point(924, 593);
            btnReadDevice.Name = "btnReadDevice";
            btnReadDevice.Size = new Size(150, 46);
            btnReadDevice.TabIndex = 9;
            btnReadDevice.Text = "从设备读取";
            btnReadDevice.UseVisualStyleBackColor = true;
            btnReadDevice.Click += btnReadDevice_Click;
            // 
            // RecipeForm
            // 
            AutoScaleDimensions = new SizeF(14F, 31F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1174, 704);
            Controls.Add(btnReadDevice);
            Controls.Add(btnApply);
            Controls.Add(btnDelete);
            Controls.Add(btnSave);
            Controls.Add(btnNew);
            Controls.Add(numResistMax);
            Controls.Add(numVoltMin);
            Controls.Add(numTempMax);
            Controls.Add(txtName);
            Controls.Add(dgvRecipes);
            Name = "RecipeForm";
            Text = "配方管理";
            ((System.ComponentModel.ISupportInitialize)dgvRecipes).EndInit();
            ((System.ComponentModel.ISupportInitialize)numTempMax).EndInit();
            ((System.ComponentModel.ISupportInitialize)numVoltMin).EndInit();
            ((System.ComponentModel.ISupportInitialize)numResistMax).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private DataGridView dgvRecipes;
        private TextBox txtName;
        private NumericUpDown numTempMax;
        private NumericUpDown numVoltMin;
        private NumericUpDown numResistMax;
        private Button btnNew;
        private Button btnSave;
        private Button btnDelete;
        private Button btnApply;
        private Button btnReadDevice;
    }
}