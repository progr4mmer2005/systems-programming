namespace SystemSoftware.MacroProcessor
{
    /// <summary>
    /// Параметр макроса.
    /// </summary>
    public class MacroParameter
    {
        /// <summary>
        /// Название.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Значение по умолчанию.
        /// </summary>
        public string DefaultValue { get; set; }

        public MacroParameter() { }

        public MacroParameter(string name, string defaultValue = null)
        {
            Name = name;
            DefaultValue = defaultValue;
        }
    }
}
