using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SystemSoftware.Common;
using SystemSoftware.MacroProcessor;

namespace SystemSoftware.Interface
{
    public abstract class AbstractApp
    {
        /// <summary>
        /// Путь к файлу с исходным кодом.
        /// </summary>
        public static readonly string InitialInputFile = System.IO.Path.Combine(Helpers.CurrentDirectory, "input.txt");

        /// <summary>
        /// Путь к файлу с результирующим ассемблерным кодом.
        /// </summary>
        public static readonly string InitialOutputFile = System.IO.Path.Combine(Helpers.CurrentDirectory, "output.txt");

        /// <summary>
        /// Путь к файлу с исходным кодом.
        /// </summary>
        public virtual string InputFile { get; set; } = InitialInputFile;

        /// <summary>
        /// Путь к файлу с результирующим ассемблерным кодом.
        /// </summary>
        public virtual string OutputFile { get; set; } = InitialOutputFile;

        /// <summary>
        /// Исходный код программы.
        /// </summary>
        public Processor SourceCode { get; set; }

        /// <summary>
        /// Список строк с исходным кодом программы.
        /// </summary>
        public List<string> SourceStrings { get; set; }

        /// <summary>
        /// Состояние программы в текущий момент (1/2 проход)
        /// </summary>
        public RunMode RunMode { get; set; }
        public bool Mode
        {
            get => RunMode == RunMode.SecondRun;
            set => RunMode = value ? RunMode.SecondRun : RunMode.FirstRun;
        }
        public int Index { get; set; }

    }
}
