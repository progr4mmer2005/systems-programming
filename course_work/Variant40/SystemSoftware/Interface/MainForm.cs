using System.Drawing;
using System.Runtime.InteropServices;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using SystemSoftware.Common;
using SystemSoftware.MacroProcessor;

namespace SystemSoftware.Interface
{
    public partial class MainForm : Form
    {
        /// <summary>
        /// Объект визуального приложения, которое будет реализовывать логику макропроцессора.
        /// </summary>
        private VisualApp _program;
        private bool prepareFlag = false;

        private static readonly Color Ink = Color.FromArgb(34, 55, 67);
        private static readonly Color Accent = Color.FromArgb(25, 99, 99);

        protected override bool ProcessCmdKey(ref Message msg, Keys keys)
        {
            if (keys == Keys.Tab && tbSourceCode.Focused && !tbSourceCode.ReadOnly)
            {
                tbSourceCode.SelectedText = "    ";
                return true;
            }
            return base.ProcessCmdKey(ref msg, keys);
        }

        private void StyleForm()
        {
            BackColor = Color.FromArgb(235, 241, 242);
            ForeColor = Ink;
            int top = groupBox1.Top;
            groupBox2.Height += groupBox2.Top - top;
            groupBox3.Height += groupBox3.Top - top;
            groupBox2.Top = groupBox3.Top = top;
            dgvVariables.Height = groupBox2.ClientSize.Height - dgvVariables.Top - top;
            tbAssemblerCode.Height = groupBox3.ClientSize.Height - tbAssemblerCode.Top - top;
            int footer = btnNextStep.Bottom + top;
            var caption = new Label { Text = "Диагностика", AutoSize = true,
                Location = new Point(groupBox1.Left, footer), Parent = this };
            tbError.SetBounds(groupBox1.Left, caption.Bottom + 2,
                ClientSize.Width - 2 * groupBox1.Left, Font.Height * 7 + SystemInformation.HorizontalScrollBarHeight + 8);
            ClientSize = new Size(ClientSize.Width, tbError.Bottom + top);
            tbError.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            caption.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            MinimumSize = Size;
            foreach (var group in new[] { groupBox1, groupBox2, groupBox3 })
            {
                group.BackColor = Color.White;
                group.ForeColor = Ink;
            }
            foreach (var button in new[] { btn_load_file, btn_save, btnRefreshAll,
                                           btnFirstRun, button1, btnNextStep })
            {
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderSize = 0;
                button.BackColor = button.Enabled ? Accent : Color.Gainsboro;
                button.EnabledChanged += (sender, e) =>
                    button.BackColor = button.Enabled ? Accent : Color.Gainsboro;
                button.ForeColor = Color.White;
            }
            foreach (var grid in new[] { dgvTmo, dgvVariables })
            {
                grid.EnableHeadersVisualStyles = false;
                grid.BackgroundColor = Color.White;
                grid.BorderStyle = BorderStyle.None;
                grid.GridColor = BackColor;
                grid.RowHeadersVisible = true;
                grid.RowHeadersWidth = 45;
                grid.ColumnHeadersDefaultCellStyle.BackColor = Ink;
                grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
                grid.DefaultCellStyle.SelectionBackColor = Accent;
                grid.AlternatingRowsDefaultCellStyle.BackColor = BackColor;
                grid.RowHeadersDefaultCellStyle.BackColor = BackColor;
                grid.RowPostPaint += (sender, e) =>
                {
                    var r = new Rectangle(e.RowBounds.Left, e.RowBounds.Top,
                                          grid.RowHeadersWidth - 5, e.RowBounds.Height);
                    e.Graphics.FillRectangle(SystemBrushes.Control, r);
                    TextRenderer.DrawText(e.Graphics, (e.RowIndex + 1).ToString(),
                        grid.Font, r, Color.SlateGray,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                };
            }
            foreach (var box in new[] { tbSourceCode, tbAssemblerCode, tbError })
            {
                box.Font = new Font("Consolas", 10);
                box.BackColor = Color.White;
                box.ForeColor = Ink;
                box.WordWrap = false;
                box.ScrollBars = ScrollBars.Both;
                var margin = new Panel { Parent = box.Parent, Location = box.Location,
                    Width = 38, Height = box.Height, BackColor = BackColor };
                if (box == tbError) margin.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
                box.Left += margin.Width;
                box.Width -= margin.Width;
                margin.Paint += (sender, e) =>
                {
                    int first = (int)SendMessage(box.Handle, 0xCE, IntPtr.Zero, IntPtr.Zero);
                    int count = (int)SendMessage(box.Handle, 0xBA, IntPtr.Zero, IntPtr.Zero);
                    for (int line = first; line < count; line++)
                    {
                        int index = box.GetFirstCharIndexFromLine(line);
                        if (index < 0 || index >= box.TextLength) break;
                        int y = box.GetPositionFromCharIndex(index).Y + box.Top - margin.Top;
                        if (y >= margin.Height) break;
                        TextRenderer.DrawText(e.Graphics, (line + 1).ToString(), box.Font,
                            new Rectangle(0, y, margin.Width - 3, box.Font.Height + 2),
                            Color.SlateGray, TextFormatFlags.Right | TextFormatFlags.NoPadding);
                    }
                };
                var watcher = new ScrollWatcher(margin);
                box.HandleCreated += (sender, e) => watcher.AssignHandle(box.Handle);
                if (box.IsHandleCreated) watcher.AssignHandle(box.Handle);
                box.TextChanged += (sender, e) => margin.Invalidate();
            }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr handle, int message, IntPtr w, IntPtr l);

        private sealed class ScrollWatcher : NativeWindow
        {
            private readonly Panel margin;
            internal ScrollWatcher(Panel margin) { this.margin = margin; }
            protected override void WndProc(ref Message message)
            {
                base.WndProc(ref message);
                if (message.Msg == 15 && !margin.IsDisposed) margin.Invalidate();
            }
        }

        public MainForm()
        {
            InitializeComponent();
            StyleForm();
            btn_save.Enabled = false;

        }

        /// <summary>
        /// Обработать очередную строку программы.
        /// </summary>
        private void OnNextStep(object sender, EventArgs e)
        {
            Action HandleError = delegate ()
            {
                tbSourceCode.ReadOnly = true;
                SetButtonsDisabled();
                btnRefreshAll.Enabled = true;
                btnFirstRun.Enabled = false;
                _program.PrintTmo(dgvTmo);
                _program.PrintVariablesTable(dgvVariables);
            };
            tbSourceCode.ReadOnly = true;
            if (!prepareFlag)
            {
                var sourceCodeText = tbSourceCode.Text.Split('\n');
                _program = new VisualApp(sourceCodeText);
                prepareFlag = true;
            }

            try {
                btnFirstRun.Enabled = false;
                button1.Enabled = false;
                btnRefreshAll.Enabled = true;
                if (this._program.SourceCode.SourceCodeLines.Count == 0)
                {
                    throw new CustomException("Исходный текст должен содержать хотя бы одну строку");
                }
                if (this._program.Index == 0)
                {
                    this.tbError.Clear();
                }
                if (((this._program.Index + 1) == this._program.SourceCode.SourceCodeLines.Count) && this._program.Mode)
                {
                    this.btnNextStep.Enabled = false;
                }
                if (!this._program.Mode)
                {
                    this._program.NextFirstStep();
                    _program.PrintTmo(dgvTmo);
                }
                else
                {
                    this._program.NextSecondStep(tbAssemblerCode);
                    _program.PrintAssemblerCode(tbAssemblerCode);
                    btn_save.Enabled = _program.Index == _program.SourceCode.SourceCodeLines.Count;
                    _program.PrintVariablesTable(dgvVariables);
                    _program.PrintTmo(dgvTmo);
                }
            }
            catch (CustomException ex)
            {
                tbError.Text = ex.Message;
                HandleError();
            }
            catch (Exception)
            {
                tbError.Text = "Произошла ошибка при попытке совершить следующий шаг программы";
                HandleError();
            }
        }

        /// <summary>
        /// Первый проход
        /// </summary>
        private void OnFirstRun(object sender, EventArgs e)
        {
            tbSourceCode.ReadOnly = true;
            btnFirstRun.Enabled = false;
            btnNextStep.Enabled = false;
            btnRefreshAll.Enabled = true;

            if (!prepareFlag)
            {
                var sourceCodeText = tbSourceCode.Text.Split('\n');
                _program = new VisualApp(sourceCodeText);
                prepareFlag = true;
            }

            button1.Enabled = true;
            while (true)
            {
                if (string.IsNullOrEmpty(this.tbError.Text))
                {
                    if (!_program.Mode)
                    {
                        OnNextStep(sender, e);
                        continue;
                    }
                    this.button1.Enabled = true;
                }
                return;
            }

        }

        /// <summary>
        /// Второй проход
        /// </summary>
        private void OnSecRun(object sender, EventArgs e)
        {

            btnFirstRun.Enabled = false;
            btnNextStep.Enabled = false;
            btnRefreshAll.Enabled = true;
            button1.Enabled = false;
            while (true)
            {
                bool flag = !string.IsNullOrEmpty(this.tbError.Text);
                if (flag || (!this._program.Mode || ((this._program.Index == this._program.SourceCode.SourceCodeLines.Count) && this._program.Mode)))
                {
                    return;
                }
                this.OnNextStep(sender, e);
            }
        }

        #region Загрузка, сброс и сохранение данных

        /// <summary>
        /// При открытии формы загружается исходный текст.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void OnFormLoad(object sender, EventArgs e)
        {
            // Графический режим ищет пример рядом с программой независимо от каталога запуска.
            string appDirectory = Path.GetDirectoryName(typeof(MainForm).Assembly.Location);
            tbInputFile.Text = Path.Combine(appDirectory, "input.txt");
            tbOutputFile.Text = _program?.OutputFile ?? VisualApp.InitialOutputFile;

            SetButtonsDisabled();

            if (!string.IsNullOrEmpty(tbInputFile.Text))
            {
                try
                {
                    FillSourceTextBoxFromFile(tbInputFile.Text, tbSourceCode);
                    SetButtonsDisabled(false);
                    button1.Enabled = false;
                    tbError.Text = string.Empty;
                }
                catch (Exception ex)
                {
                    tbError.Text = ex.Message;
                    SetButtonsDisabled();
                    btnRefreshAll.Enabled = true;
                }
            }
        }

        /// <summary>
        /// Сбросить результаты обоих проходов.
        /// </summary>
        private void OnRefreshAll(object sender, EventArgs e)
        {
            prepareFlag = false;
            btn_save.Enabled = false;

            tbError.Clear();
            tbAssemblerCode.Clear();
            if (_program != null)
            {
                VariablesStorage.Refresh();
                MacrosStorage.Refresh();
                _program.PrintTmo(dgvTmo);
                _program.PrintVariablesTable(dgvVariables);
            }

            SetButtonsDisabled(false);
            button1.Enabled = false;
            tbSourceCode.ReadOnly = false;
        }

        /// <summary>
        /// Загрузить исходники из выбранного файла в TextBox
        /// </summary>
        private void OnLoadFromFile(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = "Text Files (.txt)|*.txt";
                ofd.InitialDirectory = Helpers.CurrentDirectory;
                if (ofd.ShowDialog() != DialogResult.OK) return;
                try
                {
                    string text = File.ReadAllText(ofd.FileName);
                    tbSourceCode.Text = text;
                    tbInputFile.Text = ofd.FileName;
                    OnRefreshAll(sender, e);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Не удалось загрузить файл", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        /// <summary>
        /// Записать результат в файл
        /// </summary>
        private void OnSaveIntoFile(object sender, EventArgs e)
        {
            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "Text Files (.txt)|*.txt";
                sfd.InitialDirectory = Helpers.CurrentDirectory;
                if (sfd.ShowDialog() != DialogResult.OK) return;
                try
                {
                    if (string.Equals(Path.GetFullPath(tbInputFile.Text), sfd.FileName, StringComparison.OrdinalIgnoreCase))
                        throw new IOException("Выберите для результата другой файл.");
                    File.WriteAllLines(sfd.FileName, _program.SourceCode.AssemblerCode.Select(line => line.ToString()));
                    tbOutputFile.Text = sfd.FileName;
                    tbError.Clear();
                }
                catch (Exception ex)
                {
                    tbError.Text = "Не удалось сохранить файл: " + ex.Message;
                }
            }
        }

        /// <summary>
        /// Заполнить TеxtBox исходных данных, считав их из заданного файла
        /// </summary>
        /// <param name="file">Имя файла с исходниками</param>
        /// <param name="tb">TеxtBox исходных данных</param>
        public void FillSourceTextBoxFromFile(string file, TextBox tb)
        {
            try
            {
                tb.Text = File.ReadAllText(file);
            }
            catch
            {
                throw new CustomException("Не удалось прочитать входной файл. Проверьте путь и права доступа");
            }
        }

        /// <summary>
        /// Заблокировать/разблокировать кнопки.
        /// </summary>
        /// <param name="disabled">Флаг блокировки.</param>
        private void SetButtonsDisabled(bool disabled = true)
        {
            btnNextStep.Enabled = !disabled;
            btnRefreshAll.Enabled = !disabled;
            btnFirstRun.Enabled = !disabled;
            button1.Enabled = !disabled;
        }

        #endregion

    }
}

