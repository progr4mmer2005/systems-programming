using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SystemSoftware.Common;
using SystemSoftware.MacroProcessor;
using SystemSoftware.Interface;
using SystemSoftware.Resources;

namespace SystemSoftware
{
    public class ConsoleProgram : AbstractApp
    {
        /// <summary>
        /// Закончен ли 1 проход.
        /// </summary>
        public bool IsFirstRunEnded { get; set; }

        /// <summary>
        /// Закончен ли 2 проход.
        /// </summary>
        public bool IsSecondRunEnded { get; set; }

        /// <summary>
        /// Закончена ли обработка исходного кода.
        /// </summary>
        public bool IsProcessingEnded { get; set; }

        /// <summary>
        /// Конструктор. Читает исходный текст из файла
        /// </summary>
        public ConsoleProgram(string[] args)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < args.Length; i += 2)
            {
                string key = args[i].ToLowerInvariant();
                if (key.StartsWith("/", StringComparison.Ordinal)) key = "-" + key.Substring(1);
                if (key != "-input_file" && key != "-output_file")
                    throw new CustomException($"Неизвестный ключ {args[i]}. Для справки укажите -help отдельно.");
                if (!seen.Add(key))
                    throw new CustomException($"Ключ {key} указан повторно.");
                if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]) ||
                    args[i + 1].StartsWith("-", StringComparison.Ordinal) ||
                    args[i + 1].ToLowerInvariant().In("/input_file", "/output_file", "/help", "/?"))
                    throw new CustomException($"После {key} требуется путь к файлу. Для имени с дефисом укажите путь, например .\\-data.txt.");
                if (key == "-input_file") InputFile = args[i + 1];
                else OutputFile = args[i + 1];
            }

            Refresh();
        }

        /// <summary>
        /// Обновить приложение.
        /// </summary>
        public void Refresh()
        {
            try
            {
                var temp = File.ReadAllLines(InputFile);
                if (temp.Length == 0) throw new CustomException("Пустой входной файл");
                MacrosStorage.Refresh();
                VariablesStorage.Refresh();
                SourceCode = new Processor(temp);
                SourceStrings = new List<string>(temp);

                IsFirstRunEnded = false;
                IsSecondRunEnded = false;
                IsProcessingEnded = false;
                Index = 0;
                lastIndex = -1;
                Mode = false;
                if (SourceCode.SourceCodeLines.Count == 0) throw new CustomException("Пустой входной файл");
            }
            catch (CustomException) { throw; }
            catch (Exception)
            {
                throw new CustomException(ConsoleMessages.Error_InputFileNotFound);
            }
        }

        /// <summary>
        /// Обработать очередную строку программы.
        /// </summary>
        private int lastIndex = -1;
        private int lastPass;

        public void NextStep()
        {
            if (IsProcessingEnded) return;
            lastIndex = Index;
            lastPass = Mode ? 2 : 1;
            CodeEntity line = SourceCode.SourceCodeLines[Index];
            try
            {
                if (Mode) SourceCode.SecondRunStep(line, MacrosStorage.Root);
                else SourceCode.FirstRunStep(line, MacrosStorage.Root);
                Index++;
                if (Index < SourceCode.SourceCodeLines.Count) return;
                if (!Mode)
                {
                    SourceCode.ValidateComplete();
                    Index = 0;
                    IsFirstRunEnded = Mode = true;
                    Console.WriteLine("Первый проход завершён");
                }
                else
                {
                    IsSecondRunEnded = IsProcessingEnded = true;
                    Console.WriteLine("Программа успешно завершила работу");
                }
            }
            catch (Exception ex)
            {
                IsProcessingEnded = true;
                Console.WriteLine(ex is CustomException ? ex.Message :
                    $"Строка {line.LineNumber} «{line.SourceString}». {ex.Message}");
            }
        }

        public void NextStepWithTrace()
        {
            if (IsProcessingEnded) return;
            NextStep();
            PrintStep();
        }

        public void PrintStep()
        {
            var lines = SourceCode.SourceCodeLines;
            int current = Math.Max(lastIndex, 0);
            Console.WriteLine($"Проход: {(lastIndex < 0 ? 1 : lastPass)}");
            Console.WriteLine($"Номер строки: {lines[current].LineNumber}");
            Console.WriteLine();
            int first = Math.Max(0, current - 1);
            int last = Math.Min(lines.Count - 1, current + 1);
            var rows = lines.Skip(first).Take(last - first + 1)
                .Select(line => SourceStrings[line.LineNumber - 1].Replace("\t", "    ")).ToArray();
            int width = rows.Max(row => row.Length) + 4;
            for (int i = first; i <= last; i++)
            {
                string note = "";
                if (i == lastIndex)
                    note = IsProcessingEnded && !IsSecondRunEnded ? "<- ошибка шага" : "<- шаг был выполнен";
                else if (!IsProcessingEnded && i == Index)
                    note = "<- следующий шаг";
                bool highlight = i == lastIndex && !Console.IsOutputRedirected;
                var previous = Console.ForegroundColor;
                try
                {
                    if (highlight) Console.ForegroundColor = Console.BackgroundColor == ConsoleColor.White
                        ? ConsoleColor.DarkBlue : ConsoleColor.Cyan;
                    string row = rows[i - first];
                    Console.WriteLine(note.Length == 0 ? row : row.PadRight(width) + note);
                }
                finally { if (highlight) Console.ForegroundColor = previous; }
            }
            if (lastPass == 1 && Mode && Index == 0 && lastIndex >= 0)
                Console.WriteLine($"Следующий шаг: проход 2, строка {lines[0].LineNumber}.");
        }

        public void FirstRun()
        {
            if (IsFirstRunEnded) Console.WriteLine("Первый проход уже завершён");
            else while (!IsProcessingEnded && !Mode) NextStep();
        }

        public void SecondRun()
        {
            if (!IsFirstRunEnded) Console.WriteLine("Сначала выполните первый проход");
            else while (!IsProcessingEnded) NextStep();
        }

        /// <summary>
        /// Возвращает строку со справкой по программе
        /// </summary>
        /// <returns></returns>
        public static string GetUserGuide()
        {
            var n = Environment.NewLine;
            var t = Separator.Tab;
            return
                $"{ConsoleMessages.Help_Title}{n}" +
                $"{t}{ConsoleMessages.Help_AllowedKeys}: [-input_file <файл>] [-output_file <файл>] или -help{n}Вместо дефиса можно использовать /, для справки также /?{n}" +
                $"-input_file{t}{ConsoleMessages.Help_InputFileKey}{n}" +
                $"-output_file{t}{ConsoleMessages.Help_OutputFileKey}{n}" +
                $"-help{t}{t}{ConsoleMessages.Help_HelpKey}.{n}" +
                $"{ConsoleMessages.Help_Footer}.{n}" +
                $"Если имя файла начинается с дефиса, укажите путь, например .\\-data.txt.{n}";
        }

        /// <summary>
        /// Меню консольного приложения.
        /// </summary>
        public static string GetProgramGuide()
        {
            var n = Environment.NewLine;
            var s = Separator.Bracket;
            var t = Separator.Space + Separator.Space;
            return
                $"1{s}{t}Шаг вперед{n}" +
                $"2{s}{t}Просмотреть текущий шаг{n}" +
                $"3{s}{t}{ConsoleMessages.Menu_FirstRun}{n}" +
                $"4{s}{t}{ConsoleMessages.Menu_SecondRun}{n}" +
                $"5{s}{t}{ConsoleMessages.Menu_PrintSourceCode}{n}" +
                $"6{s}{t}{ConsoleMessages.Menu_PrintAssemblerCode}{n}" +
                $"7{s}{t}{ConsoleMessages.Menu_PrintVariablesTable}{n}" +
                $"8{s}{t}{ConsoleMessages.Menu_PrintMacrosTable}{n}" +
                $"9{s}{t}{ConsoleMessages.Menu_SaveAssemblerCodeIntoFile}{n}" +
                $"10{s}{t}{ConsoleMessages.Menu_Refresh}{n}" +
                $"11{s}{t}Распечатать таблицу имен макросов{n}" +
                $"q{s}{t}{ConsoleMessages.Menu_Exit}{n}";
        }

        /// <summary>
        /// Распечатывает полностью ассемблерный код в консоль.
        /// </summary>
        public void PrintAssemblerCode()
        {
            Helpers.WriteInConsole(ConsoleMessages.Print_AssemblerCode);
            foreach (var se in SourceCode.AssemblerCode)
            {
                Console.WriteLine(se.ToString());
            }
        }

        /// <summary>
        /// Распечатать ТМО в консоль.
        /// </summary>
        public void PrintTmo()
        {
            Helpers.WriteInConsole(ConsoleMessages.Print_MacrosTable);
            foreach (var e in MacrosStorage.Entities)
            {
                Console.WriteLine($"{Separator.Tab}{e.Name}:");
                for (int i = 0; i < e.Body.Count; i++)
                {
                    Console.WriteLine(e.Body[i].ToString());
                }
            }
        }

        /// <summary>
        /// Распечатать таблицу глобальных переменных в консоль.
        /// </summary>
        public void PrintVariablesTable()
        {
            Helpers.WriteInConsole(ConsoleMessages.Print_VariablesTable);
            foreach (Variable e in VariablesStorage.Entities)
            {
                Console.WriteLine($"{e.Name} = {e.Value?.ToString() ?? string.Empty}");
            }
        }

        /// <summary>
        /// Распечатать таблицу имен макросов
        /// </summary>
        public void PrintMacroNameTable()
        {
            Helpers.WriteInConsole("Таблица имен макросов");
            foreach (var e in MacrosStorage.Entities)
            {
                string end = e.EndLine?.ToString() ?? "определение открыто";
                Console.WriteLine($"{e.Name}. Начало: {e.StartLine}. Конец: {end}");
            }
        }
    }

}
