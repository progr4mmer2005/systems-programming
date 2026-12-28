using System;
using System.Collections.Generic;

using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SystemSoftware.Common;
using SystemSoftware.Interface;
using SystemSoftware.MacroProcessor;
using SystemSoftware.Resources;

namespace SystemSoftware
{
    public class Program
    {
        #region Поля для скрытия/открытия консоли

        const int SW_HIDE = 0;
        [DllImport("kernel32.dll")]
        static extern uint GetConsoleProcessList([Out] uint[] processes, uint capacity);

        [DllImport("kernel32.dll")]
        static extern IntPtr GetConsoleWindow();

        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        #endregion

        /// <summary>
        /// Главная точка входа для приложения.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            bool isWindows = Environment.OSVersion.Platform == PlatformID.Win32NT;
            var handle = isWindows ? GetConsoleWindow() : IntPtr.Zero;

            if (args.Length == 0)
            {
                if (handle != IntPtr.Zero && GetConsoleProcessList(new uint[2], 2) == 1)
                    ShowWindow(handle, SW_HIDE);

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
            else
            {

                if (Console.IsOutputRedirected)
                    Console.OutputEncoding = new System.Text.UTF8Encoding(false);
                try
                {
                    if (args.Length == 1 && args[0].ToLowerInvariant().In("-help", "/help", "/?"))
                    {
                        Console.WriteLine(ConsoleProgram.GetUserGuide());
                        return;
                    }
                    ConsoleProgram program = new ConsoleProgram(args);
                    Helpers.WriteInConsole(ConsoleProgram.GetProgramGuide());
                    string ch = "";
                    while ((ch = (Console.ReadLine() ?? "Q").ToUpperInvariant().Trim()) != "Q")
                    {
                        switch (ch)
                        {
                            case "2":
                                program.PrintStep();
                                break;
                            case "1":
                                if (!program.IsProcessingEnded)
                                {
                                    program.NextStepWithTrace();
                                }
                                else
                                {
                                    Helpers.WriteInConsole(ConsoleMessages.ApplicationRunEnded);
                                }
                                break;
                            case "4":
                                if (!program.IsProcessingEnded)
                                {
                                    program.SecondRun();
                                    Console.WriteLine();
                                }
                                else
                                {
                                    Helpers.WriteInConsole(ConsoleMessages.ApplicationRunEnded);
                                }
                                break;
                            case "3":
                                if (program.IsProcessingEnded)
                                {
                                    Helpers.WriteInConsole(ConsoleMessages.ApplicationRunEnded);

                                }
                                else
                                {
                                    program.FirstRun();
                                    Console.WriteLine();
                                }
                                break;
                            case "5":
                                Helpers.WriteInConsole(ConsoleMessages.Menu_PrintSourceCode);
                                foreach (string str in program.SourceStrings)
                                {
                                    Console.WriteLine(str);
                                }
                                Console.WriteLine();
                                break;
                            case "6":
                                Helpers.WriteInConsole(ConsoleMessages.Menu_PrintAssemblerCode);
                                program.PrintAssemblerCode();
                                Console.WriteLine();
                                break;
                            case "7":
                                Helpers.WriteInConsole(ConsoleMessages.Menu_PrintVariablesTable);
                                program.PrintVariablesTable();
                                Console.WriteLine();
                                break;
                            case "8":
                                Helpers.WriteInConsole(ConsoleMessages.Menu_PrintMacrosTable);
                                program.PrintTmo();
                                Console.WriteLine();
                                break;
                            case "10":
                                Helpers.WriteInConsole(ConsoleMessages.ApplicationRefreshed);
                                Environment.ExitCode = 0;
                                program = new ConsoleProgram(args);
                                Console.WriteLine();
                                break;

                            case "11":
                                Helpers.WriteInConsole("Распечатать таблицу имен макросов");
                                program.PrintMacroNameTable();
                                Console.WriteLine();
                                break;
                            case "9":
                                if (!program.IsSecondRunEnded)
                                {
                                    Environment.ExitCode = 1;
                                    Console.WriteLine("Сначала успешно завершите оба прохода.");
                                    break;
                                }
                                if (string.Equals(Path.GetFullPath(program.InputFile), Path.GetFullPath(program.OutputFile), StringComparison.OrdinalIgnoreCase))
                                {
                                    Environment.ExitCode = 1;
                                    Console.WriteLine("Выберите для результата другой файл.");
                                    break;
                                }
                                try
                                {
                                    File.WriteAllLines(program.OutputFile,
                                        program.SourceCode.AssemblerCode.ConvertAll(line => line.ToString()));
                                    Environment.ExitCode = 0;
                                    Helpers.WriteInConsole(ConsoleMessages.SaveIntoFileSuccess);

                                }
                                catch
                                {
                                    Environment.ExitCode = 1;
                                    Helpers.WriteInConsole(ConsoleMessages.Error_OutputFileNotFound);
                                }
                                break;
                            default:
                                Helpers.WriteInConsole(ConsoleMessages.WrongKeyEntered);
                                break;
                        }
                        if (program.IsProcessingEnded && !program.IsSecondRunEnded)
                            Environment.ExitCode = 1;
                        Helpers.WriteInConsole(ConsoleProgram.GetProgramGuide());
                    }
                }
                catch (CustomException ex)
                {
                    Helpers.WriteInConsole($"{ConsoleMessages.ErrorPrefix} {ex.Message}");
                    Helpers.WriteInConsole(ConsoleProgram.GetUserGuide());
                    Environment.ExitCode = 1;
                }
                catch (Exception ex)
                {
                    Helpers.WriteInConsole($"{ConsoleMessages.ErrorPrefix} {ex.Message}");
                    Helpers.WriteInConsole(ConsoleProgram.GetUserGuide());
                    Environment.ExitCode = 1;
                }
            }
        }
    }
}
