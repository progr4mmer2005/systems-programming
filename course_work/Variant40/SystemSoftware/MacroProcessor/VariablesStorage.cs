using System;
using System.Collections.Generic;
using System.Linq;

namespace SystemSoftware.MacroProcessor
{
    /// <summary>
    /// Хранилище переменных, используемых в программе.
    /// </summary>
    public static class VariablesStorage
    {
        /// <summary>
        /// Объявленные глобальные переменные.
        /// </summary>
        public static List<Variable> Entities { get; set; } = new List<Variable>();

        /// <summary>
        /// Обновить список переменных.
        /// </summary>
        public static void Refresh()
        {
            Entities = new List<Variable>();

        }

        /// <summary>
        /// Найти переменную в списке по имени.
        /// </summary>
        /// <param name="name">Имя переменной для поиска.</param>
        /// <returns>Найденная переменная или null.</returns>
        public static Variable Find(string name)
        {
            return Entities.SingleOrDefault(x => x.Name == name);
        }

        /// <summary>
        /// Описана ли уже эта переменная.
        /// </summary>
        /// <param name="name">Переменная для проверки.</param>
        /// <returns>Флаг, описана ли уже эта переменная.</returns>
        public static bool IsInVariablesStorage(string name)
        {
            return Find(name) != null;
        }
    }
}
