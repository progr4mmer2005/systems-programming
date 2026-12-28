using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using SystemSoftware.MacroProcessor;
using SystemSoftware.Resources;

namespace SystemSoftware.Common
{
    public static class Helpers
    {
        public static readonly string[] AssemblerDirectives = { "BYTE", "RESB", "RESW", "WORD" };
        public static readonly string[] MacroGenerationDirectives = { "START", "END", "MACRO", "MEND" };
        public static readonly string[] ConditionDirectives = { Directives.If, Directives.Else, Directives.EndIf };
        public static readonly string[] VariableDirectives = { Directives.Variable, Directives.Set, Directives.Increment };
        public static readonly string[] Keywords = { "ADD", "MOV", "SUB", "CMP", "JE", "JNE", "SAVER1", "SAVER2", "LOADR1", "JMP" };
        public static readonly string[] AllKeywords = MacroGenerationDirectives.Concat(ConditionDirectives).Concat(VariableDirectives).Concat(Keywords).ToArray();
        // Внутри кавычек знаки сравнения и пробелы являются частью значения.
        private const string ValuePattern = @"(?:[CX]?'(?:[^']|'')*'|[^\s'!=<>]+)";
        private static readonly Regex Comparison = new Regex(
            "^(" + ValuePattern + @")\s*(==|!=|>=|<=|>|<)\s*(" + ValuePattern + ")$");
        public static readonly string CurrentDirectory = new DirectoryInfo(Environment.CurrentDirectory).FullName;

        /// <summary>
        /// Проверка на директивы препроцессора (ассемблера).
        /// </summary>
        /// <param name="operation">Строка для проверки.</param>
        /// <returns>Является ли операция директивой ассемблера.</returns>
        public static bool IsAssemblerDirective(string operation)
        {
            return operation != null && operation.In(AssemblerDirectives);
        }

        /// <summary>
        /// Проверка на директиву макрогенерации.
        /// </summary>
        /// <param name="operation">Строка для проверки.</param>
        /// <returns>Является ли операция директивой макрогенерации.</returns>
        public static bool IsMacrogenerationDirective(string operation)
        {
            return operation != null && operation.In(MacroGenerationDirectives);
        }

        /// <summary>
        /// Проверка на условные директивы.
        /// </summary>
        /// <param name="operation">Операция для проверки.</param>
        /// <returns>Является ли операция условной директивой.</returns>
        public static bool IsConditionDirective(string operation)
        {
            return operation != null && operation.In(ConditionDirectives);
        }

        /// <summary>
        /// Проверка на директиву для переменных.
        /// </summary>
        /// <param name="operation">Операция для проверки.</param>
        /// <returns>Является ли операция директивой для переменных.</returns>
        public static bool IsVariableDirective(string operation)
        {
            return operation != null && operation.ToUpper().In(VariableDirectives.Select(x => x.ToUpper()).ToArray());
        }

        /// <summary>
        /// Проверка на метку.
        /// </summary>
        public static bool IsLabel(string label)
        {
            return !string.IsNullOrEmpty(label) &&
                Regex.IsMatch(label, @"^[A-Za-z][A-Za-z0-9_]*$") &&
                !IsRegister(label) && !IsAssemblerDirective(label) &&
                !AllKeywords.Contains(label) && !label.In("AIF", "AGO", "WHILE", "ENDW");
        }

        /// <summary>
        /// Проверка на ключевое слово.
        /// </summary>
        /// <param name="operation">Операция для проверки.</param>
        /// <returns>Является ли операция ключевым словом.</returns>
        public static bool IsKeyWord(string operation)
        {
            return operation != null && operation.In(Keywords);
        }

        /// <summary>
        /// Проверка на регистр.
        /// </summary>
        /// <param name="operation">Операция для проверки.</param>
        /// <returns>Является ли операция регистром.</returns>
        public static bool IsRegister(string operation)
        {
            for (int i = 0; i < 16; i++)
            {
                if ("R" + i.ToString() == operation.Trim().ToUpper())
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Разрешение ссылок одинаково для условий, команд и директив переменных.
        /// </summary>
        public static string ResolveValue(string operand, Macro scope)
        {
            return ReadValue(operand, scope).Text;
        }

        internal static MacroValue ReadValue(string operand, Macro scope)
        {
            if (!operand.StartsWith("$")) return new MacroValue(operand);
            string name = operand.Substring(1);
            if (scope.Dict.TryGetValue(name, out MacroValue parameter)) return parameter;
            var variable = VariablesStorage.Find(name);
            if (variable == null)
                throw new CustomException($"Неизвестная переменная или параметр: {operand}");
            if (string.IsNullOrEmpty(variable.Value))
                throw new CustomException($"Переменная {name} не инициализирована");
            return variable.Data;
        }

        internal static bool TryReadInteger(string text, out int value)
        {
            if (int.TryParse(text, out value)) return true;
            if (System.Text.RegularExpressions.Regex.IsMatch(text, @"^[+-]?[0-9]+$"))
                throw new CustomException($"Число {text} вне диапазона Int32 ({int.MinValue} … {int.MaxValue})");
            return false;
        }

        internal static Match ParseCondition(CodeEntity line)
        {
            string expression = line.Operands[0];
            Match match = Comparison.Match(expression);
            if (!match.Success)
                throw new CustomException("Некорректное условие: " + expression);

            return match;
        }

        public static bool Compare(CodeEntity line, Macro scope)
        {
            Match match = ParseCondition(line);
            string sign = match.Groups[2].Value;
            string left = ResolveValue(match.Groups[1].Value, scope);
            string right = ResolveValue(match.Groups[3].Value, scope);
            bool leftNumber = TryReadInteger(left, out int a);
            bool rightNumber = TryReadInteger(right, out int b);
            if (leftNumber && rightNumber)
            {
                switch (sign)
                {
                    case ">": return a > b;
                    case "<": return a < b;
                    case ">=": return a >= b;
                    case "<=": return a <= b;
                    case "==": return a == b;
                    case "!=": return a != b;
                }
            }
            if (sign == "==") return left == right;
            if (sign == "!=") return left != right;
            throw new CustomException("Для сравнения порядка нужны числа. Перед именем переменной укажите $.");
        }

        /// <summary>
        /// Проверка на совпадение имен.
        /// </summary>
        /// <param name="name">Имя для проверки.</param>
        public static void CheckNames(string name)
        {
            List<string> list = new List<string>();
            foreach (Variable glob in VariablesStorage.Entities)
            {
                list.Add(glob.Name);
            }
            foreach (Macro te in MacrosStorage.Entities)
            {
                list.Add(te.Name);
            }
            if (list.Contains(name))
            {
                throw new CustomException($"{ProcessorErrorMessages.NameIsAleradyUsed} ({name})");
            }
        }

        public static CodeEntity ExpandInstruction(CodeEntity source, Macro scope)
        {
            var line = (CodeEntity)source.Clone();
            for (int i = 0; i < line.Operands.Count; i++)
            {
                MacroValue value = ReadValue(line.Operands[i], scope).Bind(scope);
                Macro.CheckLabelReference(value);
                line.Operands[i] = value.Text;
            }
            // После подстановки ключей и переменных проверяем фактические операнды.
            CheckSourceEntity.CheckOperands(line);
            return line;
        }

        /// <summary>
        /// Записать сообщение в консоль с разделителями в виде новой строки.
        /// </summary>
        /// <param name="message">Строка, которою надо записать в консоль.</param>
        public static void WriteInConsole(string message)
        {
            Console.WriteLine($"{Environment.NewLine}{message}{Environment.NewLine}");
        }
    }

    public class CustomException : Exception
    {
        public int LineNumber { get; private set; }

        internal CustomException At(CodeEntity line)
        {
            if (line == null || LineNumber == line.LineNumber) return this;
            if (LineNumber == 0)
                return new CustomException($"Строка {line.LineNumber} «{line.SourceString}». {Message}")
                    { LineNumber = line.LineNumber };
            if (line.Operation == "MEND" || line.Operation == "END") return this;
            string reason = Message.TrimEnd('.');
            return new CustomException($"{reason}. Вызов в строке {line.LineNumber} «{line.SourceString}».")
                { LineNumber = LineNumber };
        }

        public CustomException(string message)
            : base(message)
        {
        }
    }
}
