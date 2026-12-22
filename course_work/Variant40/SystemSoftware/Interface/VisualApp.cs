using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using SystemSoftware.Common;
using SystemSoftware.MacroProcessor;
using SystemSoftware.Resources;

namespace SystemSoftware.Interface
{
    /// <summary>
    /// Графический интерфейс макропроцессора.
    /// </summary>
    public class VisualApp : AbstractApp
    {

        /// <summary>
        /// Создаёт процессор по строкам из окна исходного текста.
        /// </summary>
        public VisualApp(IEnumerable<string> sourceCodeText)
        {
            RefreshApplication(sourceCodeText);
        }

        /// <summary>
        /// Обновляет результаты предыдущего прохода
        /// </summary>
        private void RefreshApplication(IEnumerable<string> sourceCodeText)
        {
            MacrosStorage.Refresh();
            VariablesStorage.Refresh();
            SourceCode = new Processor(sourceCodeText);
            SourceStrings = new List<string>(sourceCodeText);
        }

        /// <summary>
        /// Обработка строки первого прохода.
        /// </summary>
        public void NextFirstStep()
        {
            ProcessLine(false);
        }

        public void NextSecondStep(TextBox tb)
        {
            ProcessLine(true);
        }

        private void ProcessLine(bool second)
        {
            var line = SourceCode.SourceCodeLines[Index];
            try
            {
                if (second) SourceCode.SecondRunStep(line, MacrosStorage.Root);
                else SourceCode.FirstRunStep(line, MacrosStorage.Root);
                Index++;
                if (!second && Index == SourceCode.SourceCodeLines.Count)
                {
                    SourceCode.ValidateComplete();
                    Mode = true;
                    Index = 0;
                }
            }
            catch (CustomException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new CustomException($"Строка {line.LineNumber} «{line.SourceString}». {ex.Message}");
            }
        }

        #region Отображение результатов обработки

        /// <summary>
        /// Печатает исходники SourceStrings в TextBox
        /// </summary>
        public void PrintSourceCode(RichTextBox tb)
        {
            tb.Clear();
            foreach (string str in SourceStrings)
            {
                tb.AppendText(str + Environment.NewLine);
            }
        }

        /// <summary>
        /// Распечатывает полностью ассемблерный код без макросов в таблицу
        /// </summary>
        public void PrintAssemblerCode(TextBoxBase tb)
        {
            tb.Clear();
            foreach (var se in SourceCode.AssemblerCode)
            {
                tb.AppendText(se.ToString() + Environment.NewLine);
            }
        }

        /// <summary>
        /// Распечатать ТМО в таблицу
        /// </summary>
        public void PrintTmo(DataGridView dgv)
        {
            dgv.Rows.Clear();

            foreach (var e in MacrosStorage.Entities)
            {
                dgv.Rows.Add(e.Name, e.Body.Count > 0 ? e.Body[0].ToString() : "");
                for (int i = 1; i < e.Body.Count; i++)
                {
                    dgv.Rows.Add(null, e.Body[i].ToString());
                }
            }
        }

        /// <summary>
        /// Распечатать таблицу глобальных переменных в GUI таблицу.
        /// </summary>
        public void PrintVariablesTable(DataGridView dgv)
        {
            dgv.Rows.Clear();

            foreach (var e in VariablesStorage.Entities)
            {
                dgv.Rows.Add(e.Name, e.Value != null ? e.Value.ToString() : "");
            }
        }

        /// <summary>
        /// Распечатать таблицу имен макросов
        /// </summary>
        public void PrintMacroNameTable(DataGridView dgv)
        {
            dgv.Rows.Clear();

            foreach (var e in MacrosStorage.Entities)
            {
                dgv.Rows.Add(e.Name, e.StartLine, e.EndLine);
            }
        }

        /// <summary>
        /// Распечатать список директив макропроцессора (статический).
        /// </summary>
        /// <param name="tbAssemblerDirectives">Текстовое поле для директив ассемблера.</param>
        /// <param name="tbMacrogenerationDirectives">Текстовое поле для директив макрогенерации.</param>
        public void PrintMacroprocessorDirectives(TextBoxBase tbAssemblerDirectives, TextBoxBase tbMacrogenerationDirectives)
        {
            var assemblerDirectives = Helpers.AssemblerDirectives
                .Concat(Helpers.Keywords);
            var macrogenerationDirectives = Helpers.MacroGenerationDirectives
                .Concat(Helpers.VariableDirectives)
                .Concat(Helpers.ConditionDirectives);

            tbAssemblerDirectives.Text = string.Join(", ", assemblerDirectives);
            tbMacrogenerationDirectives.Text = string.Join(", ", macrogenerationDirectives);
        }

        #endregion
    }
}
