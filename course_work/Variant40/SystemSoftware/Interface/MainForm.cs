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
        private bool targetSecond, targetEnd, failed;
        private int targetSteps, activeLine;
        private Panel sourceMargin;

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
                if (box == tbSourceCode) sourceMargin = margin;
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
                        bool current = box == tbSourceCode && line + 1 == activeLine;
                        if (current)
                            e.Graphics.FillRectangle(Brushes.Teal, 0, y, margin.Width, box.Font.Height);
                        TextRenderer.DrawText(e.Graphics, (line + 1).ToString(), box.Font,
                            new Rectangle(0, y, margin.Width - 3, box.Font.Height + 2),
                            current ? Color.White : Color.SlateGray, TextFormatFlags.Right | TextFormatFlags.NoPadding);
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
            btnNextStep.Text = "По шагам";
            tbSourceCode.TextChanged += SourceEdited;
            btn_save.Enabled = false;

        }

        /// <summary>
        /// Обработать очередную строку программы.
        /// </summary>
        private void OnNextStep(object sender, EventArgs e)
        {
            EnsureProgram();
            RunTo(_program.Mode, false, _program.Index + 1);
        }

        private void EnsureProgram()
        {
            if (_program == null) _program = new VisualApp(tbSourceCode.Lines);
        }

        private void OnFirstRun(object sender, EventArgs e)
        {
            RunTo(false, true, 0);
        }

        private void OnSecRun(object sender, EventArgs e)
        {
            RunTo(true, true, 0);
        }

        private void SourceEdited(object sender, EventArgs e)
        {
            if (_program == null) return;
            _program = null;
            RunTo(targetSecond, targetEnd, targetSteps);
        }

        private void RunTo(bool second, bool finish, int steps)
        {
            targetSecond = second;
            targetEnd = finish;
            targetSteps = steps;
            failed = false;
            activeLine = 0;
            tbError.Clear();
            try
            {
                EnsureProgram();
                var lines = _program.SourceCode.SourceCodeLines;
                if (lines.Count == 0) throw new CustomException("Исходный текст пуст");
                while (!_program.Mode && (second || finish || _program.Index < steps))
                {
                    activeLine = lines[_program.Index].LineNumber;
                    _program.NextFirstStep();
                }
                while (second && _program.Index < lines.Count && (finish || _program.Index < steps))
                {
                    activeLine = lines[_program.Index].LineNumber;
                    _program.NextSecondStep(tbAssemblerCode);
                }
            }
            catch (Exception ex)
            {
                failed = true;
                tbError.Text = ex.Message;
                if (ex is CustomException error && error.LineNumber > 0) activeLine = error.LineNumber;
            }
            bool done = !failed && _program.Mode && _program.Index == _program.SourceCode.SourceCodeLines.Count;
            _program.PrintAssemblerCode(tbAssemblerCode);
            _program.PrintTmo(dgvTmo);
            _program.PrintVariablesTable(dgvVariables);
            btn_save.Enabled = done;
            btnFirstRun.Enabled = !failed && !_program.Mode;
            button1.Enabled = !failed && _program.Mode && !done;
            btnNextStep.Enabled = !failed && !done;
            btnRefreshAll.Enabled = true;
            btnNextStep.Text = "Следующий шаг";
            sourceMargin.Invalidate();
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
            _program = null;
            activeLine = targetSteps = 0;
            targetEnd = targetSecond = failed = false;
            sourceMargin.Invalidate();
            btnNextStep.Text = "По шагам";
            btn_save.Enabled = false;

            tbError.Clear();
            tbAssemblerCode.Clear();
            {
                VariablesStorage.Refresh();
                MacrosStorage.Refresh();
                dgvTmo.Rows.Clear();
                dgvVariables.Rows.Clear();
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
                    _program = null;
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

