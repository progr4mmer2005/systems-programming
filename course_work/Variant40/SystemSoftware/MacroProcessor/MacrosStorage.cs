using System;
using System.Collections.Generic;
using System.Linq;
using SystemSoftware.Common;

namespace SystemSoftware.MacroProcessor
{
    /// <summary>
    /// Таблица макроопределений.
    /// </summary>
    public static class MacrosStorage
    {
        /// <summary>
        /// Список макроопределений.
        /// </summary>
        public static List<Macro> Entities { get; set; } = new List<Macro>();

        /// <summary>
        /// Корневой макрос - тело основной программы.
        /// </summary>
        public static Macro Root { get; set; } = new Macro() { ParentMacros = null, ChildrenMacros = new List<Macro>(), IsRootMacro = true };

        /// <summary>
        /// Обновить ТМО.
        /// </summary>
        public static void Refresh()
        {
            Entities = new List<Macro>();
            Root = new Macro() { ParentMacros = null, ChildrenMacros = new List<Macro>(), IsRootMacro = true };
        }

        /// <summary>
        /// Выбирает определение в области видимости вызывающего макроса.
        /// </summary>
        internal static Macro ResolveCall(string name, Macro caller)
        {
            if (caller.Name == name) return caller;
            var visible = caller.LocalTmo.Where(m => m.Name == name).ToList();
            if (visible.Count == 0)
                throw new CustomException($"Макрос {name} не входит в область видимости вызывающей программы");
            Macro selected = visible.SingleOrDefault(m => m.IsSelected());
            if (selected == null)
                throw new CustomException($"Макрос {name} недоступен. В текущем вызове ветвь с его определением не выбрана");
            return selected;
        }

        /// <summary>
        /// Есть ли макрос в ТМО.
        /// </summary>
        /// <param name="name">Имя макроса.</param>
        /// <returns>Флаг, есть ли макрос в ТМО.</returns>
        public static bool IsInTMO(string name)
        {
            return Entities.Any(m => m.Name == name);
        }
    }
}
