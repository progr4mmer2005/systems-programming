namespace SystemSoftware.MacroProcessor
{
    /// <summary>
    /// Переменная для макрогенерации.
    /// </summary>
    // Уже связанная ссылка сохраняет цель при передаче через ключи, VAR и SET.
    public struct MacroValue
    {
        public string Text { get; }
        public bool IsBoundLabel { get; }

        public MacroValue(string text, bool isBoundLabel = false)
        {
            Text = text;
            IsBoundLabel = isBoundLabel;
        }

        public MacroValue Bind(Macro scope)
        {
            if (IsBoundLabel || Text == null) return this;
            string target = scope.ResolveLabel(Text);
            return target == Text ? this : new MacroValue(target, true);
        }
    }

    public class Variable
    {
        /// <summary>
        /// Название переменной.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Значение переменной.
        /// </summary>
        public string Value
        {
            get => Data.Text;
            set => Data = new MacroValue(value);
        }

        internal MacroValue Data { get; set; }

        public Variable(string name, string value)
        {
            Name = name;
            Value = value;
        }
    }
}
