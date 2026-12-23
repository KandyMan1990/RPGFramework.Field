using System;
using RPGFramework.Core.Editor.Dialogue;
using RPGFramework.Localisation.Editor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>
    /// A project's text in English and French, where a line names a key by holding it whole: Field/Line names Items/Potion
    /// in English and Items/Elixir in French.
    /// </summary>
    internal sealed class FakeLineText : ILocalisationFiles, IDialogueMarkupValidator
    {
        internal const string LINE  = "Field/Line";
        internal const string PLAIN = "Field/Plain";

        private int m_Read;

        internal FakeLineText()
        {
            m_Read = 0;
        }

        /// <summary>How many texts have been read.</summary>
        internal int Read => m_Read;

        Type ILocalisationFiles.MasterType => throw new NotSupportedException();

        string[] ILocalisationFiles.Languages => new[] { "en-GB", "fr-FR" };

        string[] ILocalisationFiles.GenerateProblems(ScriptableObject master) => throw new NotSupportedException();

        bool ILocalisationFiles.IsGenerated(ScriptableObject master) => throw new NotSupportedException();

        bool ILocalisationFiles.Generate(ScriptableObject master) => throw new NotSupportedException();

        string[] ILocalisationFiles.GenerateForBuild(ScriptableObject master) => throw new NotSupportedException();

        bool ILocalisationFiles.TryGetText(string key, string language, out string text)
        {
            m_Read++;
            text = key == LINE ? language == "en-GB" ? "Items/Potion" : "Items/Elixir" : string.Empty;

            return true;
        }

        string[] IDialogueMarkupValidator.Validate(string source, string language) => throw new NotSupportedException();

        string[] IDialogueMarkupValidator.KeysShown(string source) => source.Length == 0 ? Array.Empty<string>() : new[] { source };
    }
}
