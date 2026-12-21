using System;
using System.Collections.Generic;
using RPGFramework.Menu.SharedTypes;
using UnityEditor;

namespace RPGFramework.Field.Editor
{
    /// <summary>The menus a script can open, and what each is opened on, as the menu module's editor lists them.</summary>
    internal static class MenuNames
    {
        internal static Dictionary<string, MenuArgumentType> Gather()
        {
            Dictionary<string, MenuArgumentType> menus = new Dictionary<string, MenuArgumentType>(StringComparer.Ordinal);
            TypeCache.TypeCollection             types = TypeCache.GetTypesDerivedFrom<IMenuNames>();

            for (int i = 0; i < types.Count; i++)
            {
                Type type = types[i];

                if (type.IsAbstract)
                {
                    continue;
                }

                IMenuNames            names = (IMenuNames)Activator.CreateInstance(type);
                IReadOnlyList<string> found = names.Names;

                for (int j = 0; j < found.Count; j++)
                {
                    if (!menus.ContainsKey(found[j]) && names.TryGetArgument(found[j], out MenuArgumentType argument))
                    {
                        menus.Add(found[j], argument);
                    }
                }
            }

            return menus;
        }

        /// <summary>The names of <paramref name="menus" />, ordered by name, for a picker.</summary>
        internal static List<string> Ordered(Dictionary<string, MenuArgumentType> menus)
        {
            List<string> names = new List<string>(menus.Keys);

            names.Sort(StringComparer.Ordinal);

            return names;
        }
    }
}
