using System;
using System.Linq;

namespace SystemSoftware.Common
{
    public static class EnumerableExtensions
    {
        public static bool In<T>(this T entity, params T[] list)
        {
            return list.Contains(entity);
        }
    }

    public static class EnumHelper
    {
        /// <summary>
        /// Возвращает атрибут элемента перечисления.
        /// </summary>
        /// <typeparam name="T">Тип атрибута.</typeparam>
        /// <param name="enumVal">Значение перечисления.</param>
        /// <returns>Атрибут или null, если поле или атрибут отсутствует.</returns>
        public static T GetAttributeOfType<T>(this Enum enumVal) where T : Attribute
        {
            if (enumVal == null) return null;
            var field = enumVal.GetType().GetField(enumVal.ToString());
            return field?.GetCustomAttributes(typeof(T), false).OfType<T>().FirstOrDefault();
        }
    }

    /// <summary>
    /// Методы расширения класса string.
    /// </summary>
    public static class StringExtensions
    {
        /// <summary>
        /// Проверка на равенство строк без учета регистра.
        /// </summary>
        /// <param name="str1">Первая строка.</param>
        /// <param name="str2">Вторая строка.</param>
        /// <returns>Равны ли строки без учета регистра.</returns>
        public static bool EqualsIgnoreCase(this string str1, string str2)
        {
            return string.Equals(str1, str2, StringComparison.InvariantCultureIgnoreCase);
        }
    }
}
