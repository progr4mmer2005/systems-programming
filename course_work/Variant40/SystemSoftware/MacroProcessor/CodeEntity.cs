using System;
using System.Collections.Generic;
using System.Linq;

namespace SystemSoftware.MacroProcessor
{
    /// <summary>
    /// Объект, представляющий строку исходного кода.
    /// </summary>
    public class CodeEntity : ICloneable
    {
        /// <summary>
        /// Текст до разбора на поля.
        /// </summary>
        public int LineNumber { get; set; }
        public string SourceString { get; set; }

        /// <summary>
        /// Метка.
        /// </summary>
        public string Label { get; set; }

        /// <summary>
        /// Операция.
        /// </summary>
        public string Operation { get; set; }

        /// <summary>
        /// Операнды.
        /// </summary>
        public List<string> Operands { get; set; } = new List<string>();

        /// <summary>
        /// Представление объекта в виде строки.
        /// </summary>
        /// <returns>Строка, представляющая текущий объект.</returns>
        public override string ToString()
        {
            string temp = "";
            if (!string.IsNullOrEmpty(Label))
                temp += Label + (Operation == "MACRO" ? " " : ": ");

            temp += Operation;

            foreach (string op in Operands)
            {
                temp += " " + op;
            }
            return temp;
        }

        /// <summary>
        /// Клонировать объект.
        /// </summary>
        /// <returns>Клон объекта.</returns>
        public object Clone()
        {
            var clone = (CodeEntity)this.MemberwiseClone();
            clone.Operands = new List<string>(Operands);
            return clone;
        }
    }
}
