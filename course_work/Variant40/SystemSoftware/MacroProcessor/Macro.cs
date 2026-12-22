using System;
using System.Collections.Generic;
using System.Linq;
using SystemSoftware.Common;
using SystemSoftware.Resources;

namespace SystemSoftware.MacroProcessor
{
    /// <summary>
    /// Класс, описывающий макрос.
    /// </summary>
    public class Macro
    {
        public Dictionary<string, MacroValue> Dict { get; } = new Dictionary<string, MacroValue>();
        internal readonly HashSet<string> OperandNames = new HashSet<string>();
        private Dictionary<string, string> localLabels = new Dictionary<string, string>();

        internal string ResolveLabel(string operand)
        {
            // Видимость меток определяется вложенностью определений, а не порядком вызовов.
            for (Macro scope = this; scope != null; scope = scope.ParentMacros)
                if (scope.localLabels.TryGetValue(operand, out string target))
                    return target;
            return operand;
        }

        internal readonly HashSet<string> ReservedLabels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private int nextExpansion;
        /// <summary>
        /// Имя макроса.
        /// </summary>
        public string Name { get; set; }

        // Номера строк исходного файла с учётом пустых строк и вложенных определений.
        public int StartLine { get; internal set; }
        public int? EndLine { get; internal set; }
        // Номер строки IF задаёт пару ветвей. Отрицательный номер обозначает ELSE.
        internal readonly Stack<int> OpenBranches = new Stack<int>();
        internal int[] RequiredBranches = new int[0];
        private readonly HashSet<int> selectedBranches = new HashSet<int>();

        internal bool IsSelected()
        {
            for (Macro item = this; !item.IsRootMacro; item = item.ParentMacros)
                if (!item.RequiredBranches.All(item.ParentMacros.selectedBranches.Contains))
                    return false;
            return true;
        }

        private IEnumerable<int> BranchPath()
        {
            for (Macro item = this; !item.IsRootMacro; item = item.ParentMacros)
                foreach (int branch in item.RequiredBranches)
                    yield return branch;
        }

        internal bool MutuallyExclusiveWith(Macro other)
        {
            var path = new HashSet<int>(BranchPath());
            return other.BranchPath().Any(branch => path.Contains(-branch));
        }

        /// <summary>
        /// Тело макроса.
        /// </summary>
        public List<CodeEntity> Body { get; set; } = new List<CodeEntity>();

        /// <summary>
        /// Параметры.
        /// </summary>
        public List<MacroParameter> Parameters { get; set; }

        /// <summary>
        /// Родительская область видимости макроса.
        /// </summary>
        public Macro ParentMacros { get; set; }

        /// <summary>
        /// Макросы, объявленные в данной области видимости.
        /// </summary>
        public List<Macro> ChildrenMacros { get; set; } = new List<Macro>();

        /// <summary>
        /// Локальная область видимости макросов.
        /// </summary>
        public List<Macro> LocalTmo { get; set; } = new List<Macro>();

        /// <summary>
        /// Предыдущий макрос в цепочке активных вызовов.
        /// </summary>
        public Macro PreviousMacros { get; set; }

        /// <summary>
        /// Является ли макрос корневым - телом основной программы.
        /// </summary>
        public bool IsRootMacro { get; set; }

        /// <summary>
        /// Макрогенерация.
        /// </summary>
        /// <param name="source">Тело макроса.</param>
        /// <returns>Результирующий ассемблерный код.</returns>
        public Processor CallMacro(List<CodeEntity> source)
        {
            Processor macroSourceCode = new Processor(source);
            if (macroSourceCode.SourceCodeLines.Any(line => line.Operation.In("AIF", "AGO", "WHILE", "ENDW")))
                throw new CustomException("Недопустимая условная директива для варианта 40");
            AssignLocalLabels(macroSourceCode);
            try
            {
                ExecuteMacroBody(macroSourceCode);
            }
            finally
            {
                selectedBranches.Clear();
            }
            ValidateLabels(macroSourceCode.AssemblerCode);
            return macroSourceCode;
        }

        private void AssignLocalLabels(Processor macroSourceCode)
        {
            var lines = macroSourceCode.SourceCodeLines;
            var labels = labelPaths.Keys;
            var reserved = MacrosStorage.Root.ReservedLabels;
            // Все метки вызова получают один свободный номер, включая ссылки вперёд.
            string suffix;
            do
            {
                suffix = "_" + Name + "_" + nextExpansion++;
            } while (labels.Any(label => reserved.Contains(label + suffix) ||
                MacrosStorage.Root.OperandNames.Contains(label + suffix)));

            localLabels = labels.ToDictionary(label => label, label => label + suffix);
            reserved.UnionWith(localLabels.Values);
            int depth = 0;
            foreach (var line in lines)
            {
                if (!IsTopLevelLine(line, ref depth)) continue;
                if (!string.IsNullOrEmpty(line.Label))
                    line.Label = ResolveLabel(line.Label);
            }
        }

        // Одно имя допустимо лишь там, где ветви не могут выполниться вместе.
        private readonly Dictionary<string, List<int[]>> labelPaths = new Dictionary<string, List<int[]>>();

        internal void RegisterLabel(string label)
        {
            if (!labelPaths.TryGetValue(label, out var paths))
            {
                paths = new List<int[]>();
                labelPaths.Add(label, paths);
            }

            int[] path = OpenBranches.ToArray();
            if (paths.Any(previous => !previous.Any(branch => path.Contains(-branch))))
                throw new CustomException($"Повторная метка {label} в макросе {Name}");
            paths.Add(path);
        }

        private void ExecuteMacroBody(Processor macroSourceCode)
        {
            Stack<bool> runStack = new Stack<bool>();
            runStack.Push(true);

            Stack<ConditionalDirective> commandStack = new Stack<ConditionalDirective>();

            int nestedMacroCount = 0;

            for (int i = 0; i < macroSourceCode.SourceCodeLines.Count; i++)
            {
                CodeEntity current = macroSourceCode.SourceCodeLines[i].Clone() as CodeEntity;

                if (nestedMacroCount > 0)
                {
                    if (current.Operation == "MACRO") nestedMacroCount++;
                    else if (current.Operation == "MEND") nestedMacroCount--;
                    continue;
                }
                if (current.Operation == "MACRO")
                {
                    nestedMacroCount = 1;
                    continue;
                }

                CheckMacros.CheckInner(current, commandStack);

                try
                {
                    if (HandleControlDirective(current, runStack, commandStack)) continue;
                }
                catch (CustomException ex)
                {
                    throw ex.At(current);
                }

                if (!runStack.Peek())
                {
                    continue;
                }

                macroSourceCode.SecondRunStep(current, this);
            }
        }

        private bool HandleControlDirective(
            CodeEntity current,
            Stack<bool> runStack,
            Stack<ConditionalDirective> commandStack)
        {
            if (current.Operation == "IF")
            {
                commandStack.Push(ConditionalDirective.IF);
                bool active = runStack.Peek();
                bool condition = active && Helpers.Compare(current, this);
                if (active)
                    selectedBranches.Add(condition ? current.LineNumber : -current.LineNumber);
                runStack.Push(condition);
                return true;
            }

            if (current.Operation == "ELSE")
            {
                commandStack.Pop();
                commandStack.Push(ConditionalDirective.ELSE);
                bool elseFlag = runStack.Pop();
                runStack.Push(runStack.Peek() && !elseFlag);
                return true;
            }

            if (current.Operation == "ENDIF")
            {
                commandStack.Pop();
                runStack.Pop();
                return true;
            }

            return false;
        }

        // Глобальная переменная может хранить ссылку и после возврата из макроса.
        private readonly Dictionary<string, string> omittedLabels = new Dictionary<string, string>();

        internal static void CheckLabelReference(MacroValue target)
        {
            if (target.IsBoundLabel && MacrosStorage.Root.omittedLabels.TryGetValue(target.Text, out string owner))
                throw new CustomException($"Локальная метка {target.Text} отсутствует в выбранной ветви макроса {owner}");
        }

        private void ValidateLabels(List<CodeEntity> code)
        {
            var emitted = new HashSet<string>();
            foreach (var line in code)
                if (!string.IsNullOrEmpty(line.Label) && !emitted.Add(line.Label))
                    throw new CustomException($"Повторная метка {line.Label} в макросе {Name}");

            // Проверяем после раскрытия всех ветвей, чтобы разрешить переходы вперёд.
            var missing = new HashSet<string>(localLabels.Values);
            missing.ExceptWith(emitted);
            foreach (string label in missing)
                MacrosStorage.Root.omittedLabels.Add(label, Name);
            if (missing.Count == 0) return;
            foreach (var line in code)
            {
                // В том числе проверяем ссылки из вложенных вызовов на метки родителя.
                string target = line.Operands.FirstOrDefault(missing.Contains);
                if (target != null)
                    throw new CustomException($"Локальная метка {target} отсутствует в выбранной ветви макроса {Name}").At(line);
            }
        }

        private bool IsTopLevelLine(CodeEntity currentLine, ref int macroCount)
        {
            if (currentLine.Operation == "MACRO")
            {
                macroCount++;
            }
            else if (currentLine.Operation == "MEND")
            {
                macroCount--;
            }

            return macroCount == 0;
        }

    }

    public static class CheckMacros
    {
        private static List<CodeEntity> GetTopLevelBody(Macro te)
        {
            List<CodeEntity> result = new List<CodeEntity>();
            int macroCount = 0;
            foreach (CodeEntity se in te.Body)
            {
                if (se.Operation == "MACRO")
                {
                    macroCount++;
                }
                else if (se.Operation == "MEND")
                {
                    macroCount--;
                }
                if (macroCount == 0)
                {
                    result.Add(se.Clone() as CodeEntity);
                }
            }

            return result;
        }

        /// <summary>
        /// Локальная область видимости макросов. Из parent можно вызвать только макросы localTMO
        /// </summary>
        public static void CheckLocalTmo()
        {
            foreach (Macro te in MacrosStorage.Entities)
            {
                te.LocalTmo.Clear();
                Macro current = te;
                while (current != MacrosStorage.Root)
                {
                    te.LocalTmo.AddRange(current.ChildrenMacros);
                    current = current.ParentMacros;
                }
                te.LocalTmo.AddRange(current.ChildrenMacros);
                te.LocalTmo.Remove(te);
            }
            MacrosStorage.Root.LocalTmo = MacrosStorage.Root.ChildrenMacros;
        }

        /// <summary>
        /// Проверка макроса на IF-ELSE-ENDIF
        /// </summary>
        /// <param name="te">Проверяемый макрос.</param>
        public static void CheckIf(Macro te)
        {
            Stack<bool> stackIfHasElse = new Stack<bool>();
            List<CodeEntity> result = GetTopLevelBody(te);

            CodeEntity currentLine = null;
            try
            {
                foreach (CodeEntity str in result)
                {
                    currentLine = str;
                    if (str.Operation == "IF")
                    {
                        if (str.Operands.Count != 1)
                        {
                            throw new CustomException($"{ProcessorErrorMessages.IncorrectDirectiveOperands} {Directives.If} ({str.SourceString})");
                        }
                        if (!string.IsNullOrEmpty(str.Label))
                        {
                            throw new CustomException($"{ProcessorErrorMessages.DirectiveWithLabel_1} {Directives.If} {ProcessorErrorMessages.DirectiveWithLabel_2} ({str.SourceString})");
                        }
                        Helpers.ParseCondition(str);
                        stackIfHasElse.Push(false);
                    }
                    if (str.Operation == "ELSE")
                    {
                        if (str.Operands.Count != 0)
                        {
                            throw new CustomException($"{ProcessorErrorMessages.IncorrectDirectiveOperands} {Directives.Else} ({str.SourceString})");
                        }
                        if (!string.IsNullOrEmpty(str.Label))
                        {
                            throw new CustomException($"{ProcessorErrorMessages.DirectiveWithLabel_1} {Directives.Else} {ProcessorErrorMessages.DirectiveWithLabel_2} ({str.SourceString})");
                        }
                        if (stackIfHasElse.Peek() == true)
                        {
                            throw new CustomException($"{ProcessorErrorMessages.ExtraBranch} {Directives.Else} ({str.SourceString})");
                        }
                        else
                        {
                            stackIfHasElse.Pop();
                            stackIfHasElse.Push(true);
                        }
                    }
                    if (str.Operation == "ENDIF")
                    {
                        if (str.Operands.Count != 0)
                        {
                            throw new CustomException($"{ProcessorErrorMessages.IncorrectDirectiveOperands} {Directives.EndIf}");
                        }
                        if (!string.IsNullOrEmpty(str.Label))
                        {
                            throw new CustomException($"{ProcessorErrorMessages.DirectiveWithLabel_1} {Directives.EndIf} {ProcessorErrorMessages.DirectiveWithLabel_2} ({str.SourceString})");
                        }
                        stackIfHasElse.Pop();
                    }
                }

                currentLine = null;  // Пропуск ENDIF фиксируем на MEND.
                if (stackIfHasElse.Count > 0)
                {
                    throw new CustomException($"{ProcessorErrorMessages.DirectiveMissed} {Directives.EndIf}");
                }
            }
            catch (CustomException ex)
            {
                throw ex.At(currentLine);
            }
            catch (Exception)
            {
                throw new CustomException($"{ProcessorErrorMessages.IncorrectDirectiveUsage} {Directives.If}-{Directives.EndIf}").At(currentLine);
            }
        }

        /// <summary>
        /// Проверка вложенностей
        /// </summary>
        /// <param name="current"></param>
        /// <param name="stack"></param>
        public static void CheckInner(CodeEntity current, Stack<ConditionalDirective> stack)
        {
            if (current.Operation == "IF")
            {
                return;
            }
            if (current.Operation == "ELSE")
            {
                if (stack.Count > 0 && stack.Peek() != ConditionalDirective.IF)
                {
                    throw new CustomException($"{ProcessorErrorMessages.IncorrectDirectiveUsage} {Directives.Else}");
                }
                return;
            }
            if (current.Operation == "ENDIF")
            {
                if (stack.Count > 0 && stack.Peek() != ConditionalDirective.IF && stack.Peek() != ConditionalDirective.ELSE)
                {
                    throw new CustomException($"{ProcessorErrorMessages.IncorrectDirectiveUsage} {Directives.EndIf}");
                }
                return;
            }

        }
    }
}
