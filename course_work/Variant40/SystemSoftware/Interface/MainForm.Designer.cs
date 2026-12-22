namespace SystemSoftware.Interface
{
	partial class MainForm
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
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.btn_load_file = new System.Windows.Forms.Button();
            this.tbInputFile = new System.Windows.Forms.TextBox();
            this.label1 = new System.Windows.Forms.Label();
            this.tbSourceCode = new System.Windows.Forms.TextBox();
            this.Column2 = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Column1 = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.dgvTmo = new System.Windows.Forms.DataGridView();
            this.groupBox2 = new System.Windows.Forms.GroupBox();
            this.label5 = new System.Windows.Forms.Label();
            this.dgvVariables = new System.Windows.Forms.DataGridView();
            this.dataGridViewTextBoxColumn1 = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.dataGridViewTextBoxColumn2 = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.label4 = new System.Windows.Forms.Label();
            this.label6 = new System.Windows.Forms.Label();
            this.groupBox3 = new System.Windows.Forms.GroupBox();
            this.btn_save = new System.Windows.Forms.Button();
            this.tbOutputFile = new System.Windows.Forms.TextBox();
            this.tbAssemblerCode = new System.Windows.Forms.TextBox();
            this.btnRefreshAll = new System.Windows.Forms.Button();
            this.tbError = new System.Windows.Forms.TextBox();
            this.btnFirstRun = new System.Windows.Forms.Button();
            this.btnNextStep = new System.Windows.Forms.Button();
            this.button1 = new System.Windows.Forms.Button();
            this.groupBox1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvTmo)).BeginInit();
            this.groupBox2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvVariables)).BeginInit();
            this.groupBox3.SuspendLayout();
            this.SuspendLayout();
            //
            // groupBox1
            //
            this.groupBox1.Controls.Add(this.btn_load_file);
            this.groupBox1.Controls.Add(this.tbInputFile);
            this.groupBox1.Controls.Add(this.label1);
            this.groupBox1.Controls.Add(this.tbSourceCode);
            this.groupBox1.Location = new System.Drawing.Point(16, 15);
            this.groupBox1.Margin = new System.Windows.Forms.Padding(4);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Padding = new System.Windows.Forms.Padding(4);
            this.groupBox1.Size = new System.Drawing.Size(409, 638);
            this.groupBox1.TabIndex = 51;
            this.groupBox1.TabStop = false;
            this.groupBox1.Text = "Исходный код";
            //
            // btn_load_file
            //
            this.btn_load_file.Location = new System.Drawing.Point(188, 24);
            this.btn_load_file.Margin = new System.Windows.Forms.Padding(4);
            this.btn_load_file.Name = "btn_load_file";
            this.btn_load_file.Size = new System.Drawing.Size(101, 25);
            this.btn_load_file.TabIndex = 7;
            this.btn_load_file.Text = "Загрузить";
            this.btn_load_file.UseVisualStyleBackColor = true;
            this.btn_load_file.Click += new System.EventHandler(this.OnLoadFromFile);
            //
            // tbInputFile
            //
            this.tbInputFile.Enabled = false;
            this.tbInputFile.Location = new System.Drawing.Point(333, 23);
            this.tbInputFile.Margin = new System.Windows.Forms.Padding(4);
            this.tbInputFile.Name = "tbInputFile";
            this.tbInputFile.Size = new System.Drawing.Size(32, 22);
            this.tbInputFile.TabIndex = 6;
            this.tbInputFile.Visible = false;
            //
            // label1
            //
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(80, 28);
            this.label1.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(97, 16);
            this.label1.TabIndex = 2;
            this.label1.Text = "Исходный код";
            //
            // tbSourceCode
            //
            this.tbSourceCode.Font = new System.Drawing.Font("Microsoft Sans Serif", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.tbSourceCode.Location = new System.Drawing.Point(8, 55);
            this.tbSourceCode.Margin = new System.Windows.Forms.Padding(4);
            this.tbSourceCode.Multiline = true;
            this.tbSourceCode.Name = "tbSourceCode";
            this.tbSourceCode.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.tbSourceCode.Size = new System.Drawing.Size(392, 575);
            this.tbSourceCode.TabIndex = 1;
            //
            // Column2
            //
            this.Column2.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.Column2.HeaderText = "Тело макроса";
            this.Column2.MinimumWidth = 8;
            this.Column2.Name = "Column2";
            this.Column2.ReadOnly = true;
            this.Column2.Resizable = System.Windows.Forms.DataGridViewTriState.False;
            this.Column2.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // Column1
            //
            this.Column1.HeaderText = "Имя макроса";
            this.Column1.MinimumWidth = 8;
            this.Column1.Name = "Column1";
            this.Column1.ReadOnly = true;
            this.Column1.Resizable = System.Windows.Forms.DataGridViewTriState.False;
            this.Column1.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.Column1.Width = 150;
            //
            // dgvTmo
            //
            this.dgvTmo.AllowUserToAddRows = false;
            this.dgvTmo.AllowUserToDeleteRows = false;
            this.dgvTmo.AllowUserToResizeColumns = false;
            this.dgvTmo.AllowUserToResizeRows = false;
            this.dgvTmo.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvTmo.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.Column1,
            this.Column2});
            this.dgvTmo.Location = new System.Drawing.Point(8, 55);
            this.dgvTmo.Margin = new System.Windows.Forms.Padding(4);
            this.dgvTmo.Name = "dgvTmo";
            this.dgvTmo.RowHeadersVisible = false;
            this.dgvTmo.RowHeadersWidth = 62;
            this.dgvTmo.Size = new System.Drawing.Size(393, 367);
            this.dgvTmo.TabIndex = 1;
            //
            // groupBox2
            //
            this.groupBox2.Controls.Add(this.label5);
            this.groupBox2.Controls.Add(this.dgvVariables);
            this.groupBox2.Controls.Add(this.label4);
            this.groupBox2.Controls.Add(this.dgvTmo);
            this.groupBox2.Location = new System.Drawing.Point(433, 105);
            this.groupBox2.Margin = new System.Windows.Forms.Padding(4);
            this.groupBox2.Name = "groupBox2";
            this.groupBox2.Padding = new System.Windows.Forms.Padding(4);
            this.groupBox2.Size = new System.Drawing.Size(409, 586);
            this.groupBox2.TabIndex = 52;
            this.groupBox2.TabStop = false;
            this.groupBox2.Text = "Таблицы";
            //
            // label5
            //
            this.label5.AutoSize = true;
            this.label5.Location = new System.Drawing.Point(99, 426);
            this.label5.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(226, 16);
            this.label5.TabIndex = 5;
            this.label5.Text = "Таблица глобальных переменных";
            //
            // dgvVariables
            //
            this.dgvVariables.AllowUserToAddRows = false;
            this.dgvVariables.AllowUserToDeleteRows = false;
            this.dgvVariables.AllowUserToResizeColumns = false;
            this.dgvVariables.AllowUserToResizeRows = false;
            this.dgvVariables.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvVariables.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.dataGridViewTextBoxColumn1,
            this.dataGridViewTextBoxColumn2});
            this.dgvVariables.Location = new System.Drawing.Point(8, 446);
            this.dgvVariables.Margin = new System.Windows.Forms.Padding(4);
            this.dgvVariables.Name = "dgvVariables";
            this.dgvVariables.RowHeadersVisible = false;
            this.dgvVariables.RowHeadersWidth = 62;
            this.dgvVariables.Size = new System.Drawing.Size(393, 132);
            this.dgvVariables.TabIndex = 4;
            //
            // dataGridViewTextBoxColumn1
            //
            this.dataGridViewTextBoxColumn1.HeaderText = "Имя";
            this.dataGridViewTextBoxColumn1.MinimumWidth = 8;
            this.dataGridViewTextBoxColumn1.Name = "dataGridViewTextBoxColumn1";
            this.dataGridViewTextBoxColumn1.ReadOnly = true;
            this.dataGridViewTextBoxColumn1.Resizable = System.Windows.Forms.DataGridViewTriState.False;
            this.dataGridViewTextBoxColumn1.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.dataGridViewTextBoxColumn1.Width = 150;
            //
            // dataGridViewTextBoxColumn2
            //
            this.dataGridViewTextBoxColumn2.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.dataGridViewTextBoxColumn2.HeaderText = "Значение";
            this.dataGridViewTextBoxColumn2.MinimumWidth = 8;
            this.dataGridViewTextBoxColumn2.Name = "dataGridViewTextBoxColumn2";
            this.dataGridViewTextBoxColumn2.ReadOnly = true;
            this.dataGridViewTextBoxColumn2.Resizable = System.Windows.Forms.DataGridViewTriState.False;
            this.dataGridViewTextBoxColumn2.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // label4
            //
            this.label4.AutoSize = true;
            this.label4.Location = new System.Drawing.Point(181, 31);
            this.label4.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(37, 16);
            this.label4.TabIndex = 2;
            this.label4.Text = "ТМО";
            //
            // label6
            //
            this.label6.AutoSize = true;
            this.label6.Location = new System.Drawing.Point(65, 39);
            this.label6.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(130, 16);
            this.label6.TabIndex = 9;
            this.label6.Text = "Ассемблерный код";
            //
            // groupBox3
            //
            this.groupBox3.Controls.Add(this.label6);
            this.groupBox3.Controls.Add(this.btn_save);
            this.groupBox3.Controls.Add(this.tbOutputFile);
            this.groupBox3.Controls.Add(this.tbAssemblerCode);
            this.groupBox3.Location = new System.Drawing.Point(851, 105);
            this.groupBox3.Margin = new System.Windows.Forms.Padding(4);
            this.groupBox3.Name = "groupBox3";
            this.groupBox3.Padding = new System.Windows.Forms.Padding(4);
            this.groupBox3.Size = new System.Drawing.Size(409, 586);
            this.groupBox3.TabIndex = 53;
            this.groupBox3.TabStop = false;
            this.groupBox3.Text = "Результат";
            //
            // btn_save
            //
            this.btn_save.Location = new System.Drawing.Point(214, 35);
            this.btn_save.Margin = new System.Windows.Forms.Padding(4);
            this.btn_save.Name = "btn_save";
            this.btn_save.Size = new System.Drawing.Size(101, 25);
            this.btn_save.TabIndex = 8;
            this.btn_save.Text = "Сохранить";
            this.btn_save.UseVisualStyleBackColor = true;
            this.btn_save.Click += new System.EventHandler(this.OnSaveIntoFile);
            //
            // tbOutputFile
            //
            this.tbOutputFile.Enabled = false;
            this.tbOutputFile.Location = new System.Drawing.Point(339, 36);
            this.tbOutputFile.Margin = new System.Windows.Forms.Padding(4);
            this.tbOutputFile.Name = "tbOutputFile";
            this.tbOutputFile.Size = new System.Drawing.Size(31, 22);
            this.tbOutputFile.TabIndex = 7;
            this.tbOutputFile.Visible = false;
            //
            // tbAssemblerCode
            //
            this.tbAssemblerCode.Location = new System.Drawing.Point(9, 66);
            this.tbAssemblerCode.Margin = new System.Windows.Forms.Padding(4);
            this.tbAssemblerCode.Multiline = true;
            this.tbAssemblerCode.Name = "tbAssemblerCode";
            this.tbAssemblerCode.ReadOnly = true;
            this.tbAssemblerCode.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.tbAssemblerCode.Size = new System.Drawing.Size(392, 512);
            this.tbAssemblerCode.TabIndex = 2;
            //
            // btnRefreshAll
            //
            this.btnRefreshAll.Enabled = false;
            this.btnRefreshAll.Location = new System.Drawing.Point(200, 663);
            this.btnRefreshAll.Margin = new System.Windows.Forms.Padding(4);
            this.btnRefreshAll.Name = "btnRefreshAll";
            this.btnRefreshAll.Size = new System.Drawing.Size(84, 28);
            this.btnRefreshAll.TabIndex = 55;
            this.btnRefreshAll.Text = "Заново";
            this.btnRefreshAll.UseVisualStyleBackColor = true;
            this.btnRefreshAll.Click += new System.EventHandler(this.OnRefreshAll);
            //
            // tbError
            //
            this.tbError.Location = new System.Drawing.Point(433, 13);
            this.tbError.Margin = new System.Windows.Forms.Padding(4);
            this.tbError.Multiline = true;
            this.tbError.Name = "tbError";
            this.tbError.ReadOnly = true;
            this.tbError.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.tbError.Size = new System.Drawing.Size(825, 84);
            this.tbError.TabIndex = 42;
            //
            // btnFirstRun
            //
            this.btnFirstRun.Location = new System.Drawing.Point(16, 663);
            this.btnFirstRun.Margin = new System.Windows.Forms.Padding(4);
            this.btnFirstRun.Name = "btnFirstRun";
            this.btnFirstRun.Size = new System.Drawing.Size(84, 28);
            this.btnFirstRun.TabIndex = 54;
            this.btnFirstRun.Text = "1 проход";
            this.btnFirstRun.UseVisualStyleBackColor = true;
            this.btnFirstRun.Click += new System.EventHandler(this.OnFirstRun);
            //
            // btnNextStep
            //
            this.btnNextStep.Enabled = false;
            this.btnNextStep.Location = new System.Drawing.Point(292, 663);
            this.btnNextStep.Margin = new System.Windows.Forms.Padding(4);
            this.btnNextStep.Name = "btnNextStep";
            this.btnNextStep.Size = new System.Drawing.Size(133, 28);
            this.btnNextStep.TabIndex = 56;
            this.btnNextStep.Text = "Следующий шаг";
            this.btnNextStep.UseVisualStyleBackColor = true;
            this.btnNextStep.Click += new System.EventHandler(this.OnNextStep);
            //
            // button1
            //
            this.button1.Enabled = false;
            this.button1.Location = new System.Drawing.Point(108, 663);
            this.button1.Margin = new System.Windows.Forms.Padding(4);
            this.button1.Name = "button1";
            this.button1.Size = new System.Drawing.Size(84, 28);
            this.button1.TabIndex = 84;
            this.button1.Text = "2 проход";
            this.button1.UseVisualStyleBackColor = true;
            this.button1.Click += new System.EventHandler(this.OnSecRun);
            //
            // MainForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1277, 704);
            this.Controls.Add(this.button1);
            this.Controls.Add(this.groupBox1);
            this.Controls.Add(this.tbError);
            this.Controls.Add(this.groupBox2);
            this.Controls.Add(this.groupBox3);
            this.Controls.Add(this.btnRefreshAll);
            this.Controls.Add(this.btnFirstRun);
            this.Controls.Add(this.btnNextStep);
            this.Margin = new System.Windows.Forms.Padding(4);
            this.Name = "MainForm";
            this.Text = "Макропроцессор";
            this.Load += new System.EventHandler(this.OnFormLoad);
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvTmo)).EndInit();
            this.groupBox2.ResumeLayout(false);
            this.groupBox2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvVariables)).EndInit();
            this.groupBox3.ResumeLayout(false);
            this.groupBox3.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

		}

		#endregion

		private System.Windows.Forms.GroupBox groupBox1;
		private System.Windows.Forms.Button btn_load_file;
		private System.Windows.Forms.TextBox tbInputFile;
		private System.Windows.Forms.Label label1;
		private System.Windows.Forms.TextBox tbSourceCode;
		private System.Windows.Forms.DataGridViewTextBoxColumn Column2;
		private System.Windows.Forms.DataGridViewTextBoxColumn Column1;
		private System.Windows.Forms.DataGridView dgvTmo;
		private System.Windows.Forms.GroupBox groupBox2;
		private System.Windows.Forms.Label label5;
		private System.Windows.Forms.DataGridView dgvVariables;
		private System.Windows.Forms.DataGridViewTextBoxColumn dataGridViewTextBoxColumn1;
		private System.Windows.Forms.DataGridViewTextBoxColumn dataGridViewTextBoxColumn2;
		private System.Windows.Forms.Label label4;
		private System.Windows.Forms.Label label6;
		private System.Windows.Forms.GroupBox groupBox3;
		private System.Windows.Forms.Button btn_save;
		private System.Windows.Forms.TextBox tbOutputFile;
		private System.Windows.Forms.TextBox tbAssemblerCode;
		private System.Windows.Forms.Button btnRefreshAll;
		private System.Windows.Forms.TextBox tbError;
		private System.Windows.Forms.Button btnFirstRun;
		private System.Windows.Forms.Button btnNextStep;
        private System.Windows.Forms.Button button1;
    }
}
