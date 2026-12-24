using System;
using System.Collections.Generic;
using RPGFramework.Menu.SharedTypes;
using UnityEditor;

namespace RPGFramework.Field.Editor
{
    /// <summary>The tutorials a script can play, as the menu module's editor lists them.</summary>
    internal static class TutorialNames
    {
        internal static List<string> Gather()
        {
            List<string>             names = new List<string>();
            TypeCache.TypeCollection types = TypeCache.GetTypesDerivedFrom<ITutorialNames>();

            for (int i = 0; i < types.Count; i++)
            {
                Type type = types[i];

                if (type.IsAbstract)
                {
                    continue;
                }

                IReadOnlyList<string> found = ((ITutorialNames)Activator.CreateInstance(type)).Names;

                for (int j = 0; j < found.Count; j++)
                {
                    if (!names.Contains(found[j]))
                    {
                        names.Add(found[j]);
                    }
                }
            }

            return names;
        }
    }
}
