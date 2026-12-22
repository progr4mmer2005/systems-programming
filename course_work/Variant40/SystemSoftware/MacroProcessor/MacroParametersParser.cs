
using System;
using System.Collections.Generic;
using System.Linq;
using SystemSoftware.Common;
using SystemSoftware.Resources;

namespace SystemSoftware.MacroProcessor
{
    /// <summary>
    /// Правила разбора параметров из строки.
    /// </summary>
    public abstract class MacroParametersParser
    {
        protected readonly Processor Processor;

        public MacroParametersParser(Processor processor)
        {
            Processor = processor;
        }

        /// <summary>
        /// Разобрать список параметров.
        /// </summary>
        /// <param name="operands">Операнды.</param>
        /// <param name="macroName">Имя макроса.</param>
        /// <returns>Список параметров.</returns>
        public abstract List<MacroParameter> Parse(List<string> operands, string macroName);

        protected static bool HasOperands(List<string> operands)
        {
            return operands?.Any() ?? false;
        }

        protected static void EnsureUniqueParameter(List<MacroParameter> parameters, string parameterName, string macroName, string sourceOperand)
        {
            if (parameters.Any(e => e.Name == parameterName))
            {
                throw new CustomException(string.Format(ProcessorErrorMessages.MacroParameterDublicate, sourceOperand));
            }
        }

        // Общее правило для заголовка и вызова. Внутри литерала разрешены
        // пробелы, удвоенные апострофы и любые знаки равенства.
        private static readonly System.Text.RegularExpressions.Regex KeyValue =
            new System.Text.RegularExpressions.Regex(
                @"^([A-Z][A-Z0-9_]*)=([^\s'=]+|[CX]?'(?:[^']|'')*')?$");

        internal static bool TryParsePair(string token, out string key, out string value)
        {
            var match = KeyValue.Match(token);
            key = match.Groups[1].Value;
            value = match.Groups[2].Value;
            return match.Success;
        }

        protected static KeyValuePair<string, string> ParseKeyParameter(string operand)
        {
            if (!TryParsePair(operand, out string key, out string value))
                throw new CustomException(string.Format(
                    ProcessorErrorMessages.IncorrectMacroDefinitionParameter, operand));
            return new KeyValuePair<string, string>(key, value);
        }

        protected static void EnsureValidKeyParameter(string parameterName, string defaultValue, string sourceOperand)
        {
            if (!Helpers.IsLabel(parameterName))
            {
                throw new CustomException(string.Format(ProcessorErrorMessages.IncorrectMacroDefinitionParameter, sourceOperand));
            }

            if (!string.IsNullOrEmpty(defaultValue) && Helpers.AllKeywords.Contains(defaultValue))
            {
                throw new CustomException(string.Format(ProcessorErrorMessages.IncorrectMacroDefinitionParameterDefault, sourceOperand));
            }
        }

        protected static MacroParameter CreateKeyParameter(string parameterName, string macroName, string defaultValue)
        {
            return new MacroParameter(parameterName, defaultValue);
        }
    }

    /// <summary>
    /// Правила разбора ключевых параметров.
    /// </summary>
    public class KeyMacroParametersParser : MacroParametersParser
    {
        public KeyMacroParametersParser(Processor processor)
            : base(processor)
        {

        }

        /// <summary>
        /// Разобрать список параметров.
        /// </summary>
        /// <param name="operands">Операнды.</param>
        /// <param name="macroName">Имя макроса.</param>
        /// <returns>Список параметров.</returns>
        public override List<MacroParameter> Parse(List<string> operands, string macroName)
        {
            if (!HasOperands(operands))
            {
                return new List<MacroParameter>();
            }

            var parameters = new List<MacroParameter>();

            foreach (string currentOperand in operands)
            {
                var parameterParts = ParseKeyParameter(currentOperand);
                var parameterName = parameterParts.Key;
                var defaultValue = parameterParts.Value;

                EnsureUniqueParameter(parameters, parameterName, macroName, currentOperand);
                EnsureValidKeyParameter(parameterName, defaultValue, currentOperand);
                parameters.Add(CreateKeyParameter(parameterName, macroName, defaultValue));
            }

            return parameters;
        }
    }

}
