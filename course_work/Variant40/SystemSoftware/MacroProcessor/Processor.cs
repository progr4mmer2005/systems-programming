using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Linq;
using SystemSoftware.Common;
using SystemSoftware.Resources;

namespace SystemSoftware.MacroProcessor
{
    /// <summary>
    /// Процессор. Обработка макрогенерации.
    /// </summary>
    public class Processor
    {
        /// <summary>
        /// Открытые макроопределения от внешнего к внутреннему.
        /// </summary>
        private readonly Stack<Macro> _macroDefinitions = new Stack<Macro>();
        private readonly Stack<Macro> _indexedDefinitions = new Stack<Macro>();
        private int _macroCount => _macroDefinitions.Count;
        public void ValidateComplete()
        {
            if (_macroCount != 0 || _indexedDefinitions.Count != 0)
                throw new CustomException("Не завершено макроопределение: отсутствует MEND")
                    .At(_indexedDefinitions.Count > 0 ? SourceCodeLines.First(x =>
                        x.LineNumber == _indexedDefinitions.Peek().StartLine) : SourceCodeLines.LastOrDefault());
            if (SourceCodeLines.LastOrDefault()?.Operation != "END")
                throw new CustomException("Отсутствует директива END").At(SourceCodeLines.LastOrDefault());
            CheckMacros.CheckLocalTmo();
        }

        /// <summary>
        /// Список строк исходного кода.
        /// </summary>
        public List<CodeEntity> SourceCodeLines { get; set; }

        /// <summary>
        /// Результаты второго прохода - ассемблерный код.
        /// </summary>
        public List<CodeEntity> AssemblerCode { get; set; } = new List<CodeEntity>();

        /// <summary>
        /// Парсер параметров.
        /// </summary>
        public readonly MacroParametersParser MacroParametersParser;

        public Processor(IEnumerable<string> strs)
        {
            MacroParametersParser = new KeyMacroParametersParser(this);

            SourceCodeLines = ParseSourceCode(strs);
        }

        public Processor(List<CodeEntity> strs)
        {
            SourceCodeLines = strs;
            MacroParametersParser = new KeyMacroParametersParser(this);
        }

        private void IndexDefinition(CodeEntity se)
        {
            if (se.Operation == "MACRO")
            {
                CheckSourceEntity.CheckMacro(se, _indexedDefinitions.Count);
                Macro parent = _indexedDefinitions.Count == 0 ? MacrosStorage.Root : _indexedDefinitions.Peek();
                Macro macro = new Macro
                {
                    Name = se.Label,
                    StartLine = se.LineNumber,
                    Parameters = MacroParametersParser.Parse(se.Operands, se.Label),
                    ParentMacros = parent,
                    RequiredBranches = parent.OpenBranches.ToArray()
                };
                if (MacrosStorage.Entities.Any(m => m.Name == macro.Name && !macro.MutuallyExclusiveWith(m)))
                    throw new CustomException($"Повторное определение макроса {macro.Name} в совместимых ветвях");
                if (_indexedDefinitions.Count > 0)
                    parent.Body.Add(se);
                parent.ChildrenMacros.Add(macro);
                MacrosStorage.Entities.Add(macro);
                _indexedDefinitions.Push(macro);
            }
            else if (se.Operation == "MEND")
            {
                CheckSourceEntity.CheckMend(se, _indexedDefinitions.Count);
                Macro completed = _indexedDefinitions.Pop();
                completed.EndLine = se.LineNumber;
                CheckMacros.CheckIf(completed);
                if (_indexedDefinitions.Count > 0)
                    _indexedDefinitions.Peek().Body.Add(se);
            }
            else if (_indexedDefinitions.Count > 0)
            {
                Macro active = _indexedDefinitions.Peek();
                var branches = active.OpenBranches;
                if (se.Operation == "IF") branches.Push(se.LineNumber);
                if (se.Operation == "ELSE" && branches.Count > 0) branches.Push(-branches.Pop());
                if (se.Operation == "ENDIF" && branches.Count > 0) branches.Pop();
                if (!string.IsNullOrEmpty(se.Label))
                    active.RegisterLabel(se.Label);
                active.Body.Add(se);
            }
        }

        /// <summary>
        /// Шаг первого прохода
        /// </summary>
        public void FirstRunStep(CodeEntity se, Macro te)
        {
            try
            {
                FirstPassLine(se, te);
            }
            catch (CustomException ex)
            {
                throw ex.At(se);
            }
        }

        private void FirstPassLine(CodeEntity se, Macro te)
        {
            if (_indexedDefinitions.Count == 0 && se.Operation != "MACRO" &&
                !string.IsNullOrEmpty(se.Label) && !MacrosStorage.Root.ReservedLabels.Add(se.Label))
                    throw new CustomException($"Повторная метка {se.Label}");
            if (se.SourceString.Count(c => c == (char)39) % 2 != 0)
                throw new CustomException("Не закрыта кавычка в строковой константе");
            if (se.Operation != "MACRO")
                CheckSourceEntity.CheckLabel(se);
            if (se.Operation.In("AIF", "AGO", "WHILE", "ENDW"))
                throw new CustomException($"Директива {se.Operation} не поддерживается в варианте 40 ({se.SourceString})");
            CheckSourceEntity.CheckOperands(se);
            if (CheckSourceEntity.IsStart(se))
            {
                if (se != SourceCodeLines[0])
                    throw new CustomException("START допускается только в первой непустой строке программы");
            }
            // Учитываем имена VAR и внешние адреса во всём файле до первого раскрытия.
            // Значение ключа может быть адресом как в заголовке, так и в вызове.
            foreach (string operand in se.Operands)
            {
                string name = operand;
                if (operand.Contains("=") && MacroParametersParser.TryParsePair(operand, out _, out string value))
                    name = value;
                if (Helpers.IsLabel(name))
                    MacrosStorage.Root.OperandNames.Add(name);
            }
            IndexDefinition(se);
            if (se.Operation == "END")
            {
                if (_indexedDefinitions.Count != 0)
                    throw new CustomException("Неверное количество директив MACRO/MEND");
            }
        }

        public void SecondRunStep(CodeEntity se, Macro te)
        {
            try
            {
                SecondPassLine(se, te);
            }
            catch (CustomException ex)
            {
                throw ex.At(se);
            }
        }

        private void SecondPassLine(CodeEntity se, Macro te)
        {
            string operation = se.Operation;
            string label = se.Label;
            List<string> operands = se.Operands;
            if ((_macroCount > 0 || te != MacrosStorage.Root) && (operation == "END" || CheckSourceEntity.IsStart(se)))
                throw new CustomException("Директива " + operation + " запрещена внутри макроса");

            CheckSourceEntity.CheckLabel(se);
            if (label != null && string.IsNullOrEmpty(operation))
                throw new CustomException("Метка не может быть описана без директивы ассемблера");

            if (operation.In("AIF", "AGO", "WHILE", "ENDW"))
                throw new CustomException($"Директива {operation} не поддерживается в варианте 40 ({se.SourceString})");
            if (_macroCount == 0 && te == MacrosStorage.Root && operation.In("IF", "ELSE", "ENDIF"))
                throw new CustomException($"{ProcessorErrorMessages.UseOnlyInsideMacro_1} {operation} {ProcessorErrorMessages.UseOnlyInsideMacro_2} ({se.SourceString})");

            if (operation == "END")
            {
                if (_macroCount != 0)
                    throw new CustomException("Неверное количество директив MACRO/MEND");
                CheckSourceEntity.CheckEnd(se, _macroCount);
                AssemblerCode.Add(Helpers.ExpandInstruction(se, te));
            }
            else if (CheckSourceEntity.IsStart(se))
            {
                AssemblerCode.Add(se);
            }
            else if (operation == Directives.Variable && _macroCount == 0)
            {
                CheckSourceEntity.CheckVariable(se);
                var variable = new Variable(operands[0], null);
                if (operands.Count == 2) variable.Data = Helpers.ReadValue(operands[1], te).Bind(te);
                VariablesStorage.Entities.Add(variable);
            }
            else if (_macroCount == 0 && operation.In("SET", "INC"))
            {
                bool increment = operation == "INC";
                if (increment) CheckSourceEntity.CheckInc(se, te);
                else CheckSourceEntity.CheckSet(se, te);
                string name = operands[0];
                MacroValue value;
                if (increment)
                {
                    if (!te.Dict.ContainsKey(name) && VariablesStorage.Find(name).Value == null)
                        throw new CustomException($"Для INC требуется начальное значение. Переменная {name} не инициализирована");
                    string current = Helpers.ResolveValue("$" + name, te);
                    if (!Helpers.TryReadInteger(current, out int number) || number == int.MaxValue)
                        throw new CustomException($"Для INC требуется целое число меньше 2147483647 ({name})");
                    value = new MacroValue((number + 1).ToString());
                }
                else
                {
                    value = Helpers.ReadValue(operands[1], te).Bind(te);
                }
                if (te.Dict.ContainsKey(name)) te.Dict[name] = value;
                else VariablesStorage.Find(name).Data = value;
            }
            else if (operation == "MACRO")
            {
                // Все определения уже зарегистрированы на первом проходе.
                Macro indexedMacro = MacrosStorage.Entities.SingleOrDefault(m => m.StartLine == se.LineNumber);
                if (indexedMacro == null)
                    throw new CustomException($"Макрос {label} не найден в таблице определений");
                _macroDefinitions.Push(indexedMacro);
            }
            else if (operation == "MEND")
            {
                CheckSourceEntity.CheckMend(se, _macroCount);
                _macroDefinitions.Pop();
            }
            else
            {

                if (_macroCount > 0)
                {
                    if (!MacrosStorage.IsInTMO(operation) &&
                        !Helpers.IsAssemblerDirective(operation) &&
                        !Helpers.AllKeywords.Contains(operation))
                        throw new CustomException($"Неизвестный макрос или операция ({se.SourceString})");
                }
                else
                {
                    if (MacrosStorage.IsInTMO(operation))
                    {

                        Macro currentTe = MacrosStorage.ResolveCall(operation, te);

                        CheckSourceEntity.CheckMacroSubstitution(se);
                        CheckBody.CheckMacroRun(se, te, currentTe);
                        currentTe.PreviousMacros = te;

                        var processedMacroBody = ProcessMacroParams(currentTe, operands, te);

                        var calledProcessor = currentTe.CallMacro(processedMacroBody);

                        AssemblerCode.AddRange(calledProcessor.AssemblerCode);
                    }
                    else
                    {
                        se = Helpers.ExpandInstruction(se, te);
                        if (!Helpers.IsAssemblerDirective(se.Operation) && !Helpers.IsKeyWord(se.Operation))
                            throw new CustomException($"Неизвестный макрос или операция ({se.SourceString})");
                        AssemblerCode.Add(se);
                    }
                }
            }
        }

        private static string ReadToken(ref string rest)
        {
            int end = 0;
            while (end < rest.Length && !char.IsWhiteSpace(rest[end])) end++;
            string token = rest.Substring(0, end).ToUpperInvariant();
            rest = rest.Substring(end).TrimStart();
            return token;
        }

        /// <summary>
        /// Разбирает исходный текст до первой директивы END включительно.
        /// </summary>
        public static List<CodeEntity> ParseSourceCode(IEnumerable<string> strs, Action<CodeEntity> onParsedLine = null)
        {
            var result = new List<CodeEntity>();
            int number = 0;
            foreach (string raw in strs)
            {
                number++;
                if (string.IsNullOrWhiteSpace(raw)) continue;

                string rest = raw.Trim();
                var se = new CodeEntity { SourceString = rest, LineNumber = number };
                string first = ReadToken(ref rest);
                if (first.EndsWith(":"))
                {
                    se.Label = first.Substring(0, first.Length - 1);
                    first = ReadToken(ref rest);
                }
                se.Operation = first.ToUpperInvariant();
                if (se.Operation == "BYTE")
                {
                    // BYTE хранит строку как единый операнд. Регистр и пробелы в кавычках значимы.
                    if (rest.Length > 0)
                    {
                        int quote = rest.IndexOf('\'');
                        se.Operands.Add(quote < 0 ? rest.ToUpperInvariant()
                            : rest.Substring(0, quote).ToUpperInvariant() + rest.Substring(quote));
                    }
                }
                else
                {
                    // Разделители и регистр внутри литерала сохраняются и в ключах вызова.
                    rest = Regex.Replace(rest, @"'[^']*'|[^']+", m =>
                        m.Value.StartsWith("'") ? m.Value : m.Value.ToUpperInvariant());
                    if (se.Operation == "IF" && rest.Length > 0)
                        se.Operands.Add(rest);
                    else
                        foreach (Match token in Regex.Matches(rest, @"(?:[^\s']+|'[^']*')+"))
                            se.Operands.Add(token.Value);
                    if (se.Label == null && se.Operands.FirstOrDefault() == "MACRO")
                    {
                        se.Label = se.Operation;
                        se.Operation = "MACRO";
                        se.Operands.RemoveAt(0);
                    }
                }
                result.Add(se);
                onParsedLine?.Invoke(se);

                if (se.Operation == "END")
                {
                    return result;
                }
            }

            return result;
        }

        /// <summary>
        /// Произвести подстановку параметров при макровызове.
        /// </summary>
        /// <param name="macro">Макрос.</param>
        /// <param name="passedParams">Переданные параметры.</param>
        /// <param name="caller">Область видимости вызывающего кода.</param>
        private List<CodeEntity> ProcessMacroParams(Macro macro, IEnumerable<string> passedParams, Macro caller)
        {
            macro.Dict.Clear();
            foreach (string argument in passedParams)
            {
                if (!MacroParametersParser.TryParsePair(argument, out string key, out string raw) ||
                    raw.Length == 0)
                    throw new CustomException(string.Format(
                        ProcessorErrorMessages.IncorrectMacroCallParameters, macro.Name));
                if (!macro.Parameters.Any(p => p.Name == key))
                    throw new CustomException(string.Format(ProcessorErrorMessages.ParameterDoesNotExists, key));
                if (macro.Dict.ContainsKey(key))
                    throw new CustomException($"Повторное указание параметра {key}");
                var value = Helpers.ReadValue(raw, caller);
                if (Helpers.AllKeywords.Contains(value.Text))
                    throw new CustomException(string.Format(ProcessorErrorMessages.IncorrectMacroParameterValue, argument));
                macro.Dict.Add(key, value.Bind(caller));
            }
            foreach (var parameter in macro.Parameters)
            {
                if (macro.Dict.ContainsKey(parameter.Name)) continue;
                if (string.IsNullOrEmpty(parameter.DefaultValue))
                    throw new CustomException($"Не задан обязательный параметр {parameter.Name}");
                var value = Helpers.ReadValue(parameter.DefaultValue, macro.ParentMacros);
                macro.Dict.Add(parameter.Name, value.Bind(macro.ParentMacros));
            }
            return macro.Body.Select(e => (CodeEntity)e.Clone()).ToList();
        }
    }

    public static class CheckSourceEntity
    {
        public static bool IsStart(CodeEntity line)
        {
            return line.Operation == "START" ||
                (line.Operands.FirstOrDefault() == "START" && Helpers.IsLabel(line.Operation));
        }

        // Одни правила для основной программы и тел макросов.
        public static void CheckOperands(CodeEntity line)
        {
            string op = line.Operation;
            var args = line.Operands;
            if (IsStart(line))
            {
                if (line.Label != null && op != "START")
                    throw new CustomException("Перед START допускается только одно имя программы");
                int offset = op == "START" ? 0 : 1;
                if (args.Count > offset + 1 || (args.Count > offset &&
                    (!Helpers.TryReadInteger(args[offset], out int address) || address < 0)))
                    throw new CustomException("START допускает один необязательный неотрицательный адрес");
                return;
            }
            if (op.In("LOADR1", "SAVER1", "SAVER2") && args.Count > 1)
                throw new CustomException($"Для {op} допустимо не более одного операнда");
            if (op == "END" && args.Count > 1)
                throw new CustomException("END допускает не более одного операнда");
            if (op.In("ADD", "MOV", "SUB", "CMP") && args.Count != 2)
                throw new CustomException($"Для {op} нужны два операнда");
            if (op.In("JMP", "JE", "JNE", "WORD", "RESB", "RESW") && args.Count != 1)
                throw new CustomException($"Для {op} нужен один операнд");
            // Метка объявления уже отделена. В литералах двоеточие является частью текста.
            if (Helpers.IsKeyWord(op) || Helpers.IsAssemblerDirective(op) || op == "END")
                foreach (string operand in args)
                    if (operand.Contains(":") && Regex.Replace(operand, @"'(?:[^']|'')*'", "").Contains(":"))
                        throw new CustomException($"В команде {op} укажите метку без двоеточия");
            if (op == "BYTE")
            {
                if (args.Count != 1 || !Regex.IsMatch(args[0], @"^(C'(?:[^']|'')*'|X'[0-9A-Fa-f]+'|[^\s']+)$"))
                    throw new CustomException("Для BYTE нужен один операнд, например C'Hello' или X'01'");
            }
        }

        /// <summary>
        /// Проверка имени метки и разделителей.
        /// </summary>
        /// <param name="se">строка с операцией меткой</param>
        public static void CheckLabel(CodeEntity se)
        {
            if (se.Label != null && !Helpers.IsLabel(se.Label))
                throw new CustomException($"Недопустимое имя метки {se.Label}");
            if (se.SourceString.Split(':').Length > 2 && se.Operation != "BYTE" && !se.SourceString.Contains("'"))
            {
                throw new CustomException($"{ProcessorErrorMessages.ExtraColonInLine} ({se.SourceString})");
            }
            if (se.SourceString.Split(':').Length > 1 && string.IsNullOrEmpty(se.SourceString.Split(':')[0]))
            {
                throw new CustomException($"{ProcessorErrorMessages.ExtraColonInLine} ({se.SourceString})");
            }
        }

        /// <summary>
        /// Проверка строки с операцией MACRO
        /// </summary>
        /// <param name="se">строка с операцией MACRO</param>
        /// <param name="macroCount">Глубина вложенности макросов.</param>
        public static void CheckMacro(CodeEntity se, int macroCount)
        {
            if (se.SourceString.Split((char)39)[0].Contains(":"))
            {
                throw new CustomException($"{ProcessorErrorMessages.LabesInMacroDefinition} ({se.SourceString})");
            }
            if (string.IsNullOrEmpty(se.Label) || !Helpers.IsLabel(se.Label))
            {
                throw new CustomException($"{ProcessorErrorMessages.IncorrectMacroName} ({se.SourceString})");
            }
            if (VariablesStorage.IsInVariablesStorage(se.Label))
                throw new CustomException($"{ProcessorErrorMessages.NameIsAleradyUsed} ({se.Label})");
        }

        /// <summary>
        /// Проверка строки с операцией MEND
        /// </summary>
        /// <param name="se">строка с операцией MEND</param>
        /// <param name="macroCount">Глубина вложенности макросов.</param>
        public static void CheckMend(CodeEntity se, int macroCount)
        {
            if (se.Operands.Count != 0)
            {
                throw new CustomException($"{ProcessorErrorMessages.MendWithParameters} ({se.SourceString})");
            }
            if (!string.IsNullOrEmpty(se.Label))
            {
                throw new CustomException($"{ProcessorErrorMessages.MendWithLabel} ({se.SourceString})");
            }
            if (macroCount == 0)
            {
                throw new CustomException($"{ProcessorErrorMessages.IncorrectMacroMendCount} ({se.SourceString})");
            }
        }

        /// <summary>
        /// Проверка строки с операцией END
        /// </summary>
        /// <param name="se">строка с операцией END</param>
        /// <param name="macroCount">Глубина вложенности макросов.</param>
        public static void CheckEnd(CodeEntity se, int macroCount)
        {
            if (macroCount != 0)
            {
                throw new CustomException($"{ProcessorErrorMessages.IncorrectMacroMendCount} ({se.SourceString})");
            }
        }

        /// <summary>
        /// Проверка макроподстановки
        /// </summary>
        public static void CheckMacroSubstitution(CodeEntity se)
        {
            if (!string.IsNullOrEmpty(se.Label))
            {
                throw new CustomException("При макровызове макроса не должно быть меток: " + se.SourceString);
            }
        }

        /// <summary>
        /// Проверка строки с операцией Directives.Variable
        /// </summary>
        /// <param name="se">строка с операцией Directives.Variable</param>
        public static void CheckVariable(CodeEntity se)
        {
            if (se.Operands.Count > 0 && VariablesStorage.IsInVariablesStorage(se.Operands[0]))
            {
                throw new CustomException($"{ProcessorErrorMessages.VariableAleradyExists} ({se.SourceString})");
            }
            if (!String.IsNullOrEmpty(se.Label))
            {
                throw new CustomException($"{ProcessorErrorMessages.VariableDefinitionWithLabel} ({se.SourceString})");
            }
            if (se.Operands.Count == 2)
            {
                if (!Helpers.IsLabel(se.Operands[0]))
                {
                    throw new CustomException($"{ProcessorErrorMessages.IncorrectVariableName} ({se.SourceString})");
                }
            }
            else if (se.Operands.Count == 1)
            {
                if (!Helpers.IsLabel(se.Operands[0]))
                {
                    throw new CustomException($"{ProcessorErrorMessages.IncorrectVariableName} ({se.SourceString})");
                }
            }
            else
            {
                throw new CustomException($"{ProcessorErrorMessages.VariableIncorrectOperandsCount} ({se.SourceString})");
            }
            if (MacrosStorage.Root.ReservedLabels.Contains(se.Operands[0]))
                throw new CustomException($"Имя {se.Operands[0]} занято меткой основной программы");
            Helpers.CheckNames(se.Operands[0]);
        }

        /// <summary>
        /// Проверка строки с операцией SET
        /// </summary>
        /// <param name="se">строка с операцией SET</param>
        /// <param name="te">Текущий макрос.</param>
        public static void CheckSet(CodeEntity se, Macro te)
        {
            if (!string.IsNullOrEmpty(se.Label))
            {
                throw new CustomException($"{ProcessorErrorMessages.SetWithLabel} ({se.SourceString})");
            }
            if (se.Operands.Count == 2)
            {
                if (!VariablesStorage.IsInVariablesStorage(se.Operands[0]) && !te.Dict.ContainsKey(se.Operands[0]))
                {
                    throw new CustomException($"{ProcessorErrorMessages.IncorrectVariableName} ({se.SourceString})");
                }

            }
            else
            {
                throw new CustomException($"{ProcessorErrorMessages.SetIncorrectOperands} ({se.SourceString})");
            }
        }

        /// <summary>
        /// Проверка строки с операцией INC
        /// </summary>
        /// <param name="se">строка с операцией INC</param>
        /// <param name="te">Текущий макрос.</param>
        public static void CheckInc(CodeEntity se, Macro te)
        {
            if (!string.IsNullOrEmpty(se.Label))
            {
                throw new CustomException($"{ProcessorErrorMessages.IncWithLabel} ({se.SourceString})");
            }
            if (se.Operands.Count != 1)
            {
                throw new CustomException($"{ProcessorErrorMessages.IncIncorrectOperandsCount} ({se.SourceString})");
            }
            if (!VariablesStorage.IsInVariablesStorage(se.Operands[0]) && !te.Dict.ContainsKey(se.Operands[0]))
            {
                throw new CustomException($"{ProcessorErrorMessages.IncorrectVariableName} ({se.SourceString})");
            }

        }

    }

    public static class CheckBody
    {
        /// <summary>
        /// Проверка макроподстановки
        /// </summary>
        public static void CheckMacroRun(CodeEntity se, Macro parent, Macro child)
        {
            if (parent == child)
            {
                throw new CustomException($"{ProcessorErrorMessages.SelfMacroCall} (Макрос: {child.Name})");
            }
            HashSet<Macro> visited = new HashSet<Macro>();
            for (Macro current = parent; current != null && !current.IsRootMacro; current = current.PreviousMacros)
            {
                if (!visited.Add(current) || current == child)
                {
                    throw new CustomException(ProcessorErrorMessages.Recursion);
                }
            }
            if (!parent.LocalTmo.Contains(child))
            {
                throw new CustomException(parent.IsRootMacro
                    ? ProcessorErrorMessages.MacroScopeGlobal
                    : ProcessorErrorMessages.MacroScopeLocal);
            }
        }
    }
}
