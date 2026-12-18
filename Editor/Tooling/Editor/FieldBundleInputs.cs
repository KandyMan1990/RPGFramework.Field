using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// The hash of what goes into a field's bundle: every asset its prefab depends on, the assemblies of the scripts among
    /// them, as a change in a component's serialized fields changes the bundle, and what its scripts are compiled with —
    /// Field's editor, which holds the compiler, the variable map's layout, the opcode table and the places of the codex
    /// entries the scripts name — for one platform, build options, folder and Unity version.
    /// </summary>
    internal sealed class FieldBundleInputs
    {
        private const string SCRIPT     = ".cs";
        private const string ASSEMBLIES = "Library/ScriptAssemblies";

        private readonly Dictionary<string, Hash128> m_Assemblies;
        private readonly Hash128                     m_Shared;

        internal FieldBundleInputs(BuildTarget platform, BuildAssetBundleOptions options, string folder, ulong layoutHash, ulong opCodeHash, ulong codexHash)
        {
            m_Assemblies = new Dictionary<string, Hash128>();

            string  compilerFile = $"{typeof(FieldBundleInputs).Assembly.GetName().Name}.dll";
            Hash128 compiler     = AssemblyHash(compilerFile);
            Hash128 shared       = new Hash128();

            shared.Append(Application.unityVersion);
            shared.Append((int)platform);
            shared.Append((int)options);
            shared.Append(folder);
            shared.Append(ref layoutHash);
            shared.Append(ref opCodeHash);
            shared.Append(ref codexHash);
            shared.Append(ref compiler);

            m_Shared = shared;
        }

        /// <summary>The hash of what goes into the field's bundle, as text.</summary>
        internal string Of(GameObject prefab)
        {
            string   path         = AssetDatabase.GetAssetPath(prefab);
            string[] dependencies = AssetDatabase.GetDependencies(path, true);
            Hash128  hash         = m_Shared;

            Array.Sort(dependencies, StringComparer.Ordinal);

            for (int i = 0; i < dependencies.Length; i++)
            {
                string  dependency = dependencies[i];
                Hash128 asset      = AssetDatabase.GetAssetDependencyHash(dependency);

                hash.Append(dependency);
                hash.Append(ref asset);

                if (!dependency.EndsWith(SCRIPT, StringComparison.Ordinal))
                {
                    continue;
                }

                string assembly = CompilationPipeline.GetAssemblyNameFromScriptPath(dependency);

                if (assembly != null)
                {
                    Hash128 code = AssemblyHash(assembly);

                    hash.Append(ref code);
                }
            }

            return hash.ToString();
        }

        // Compiled deterministically, as Unity does by default, an assembly's file changes only with its code.
        private Hash128 AssemblyHash(string fileName)
        {
            if (m_Assemblies.TryGetValue(fileName, out Hash128 hash))
            {
                return hash;
            }

            string path = Path.Combine(ASSEMBLIES, fileName);

            hash = File.Exists(path) ? Hash128.Compute(File.ReadAllBytes(path)) : new Hash128();

            m_Assemblies.Add(fileName, hash);

            return hash;
        }
    }
}
