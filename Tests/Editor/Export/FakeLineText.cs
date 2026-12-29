using System;
using RPGFramework.Core.Editor.Dialogue;
using RPGFramework.Localisation.Editor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>
    /// A project's text in English and French, where a line names a key by holding it whole: Field/Line names Items/Potion
    /// in English and Items/Elixir in French. A line's marks are the words after a hash: Field/Marked has Slam in both,
    /// Field/Lost has Bell in English alone, and Field/Untranslated has Knock and no French yet. Field/Amount is a line only
    /// a menu's text can show, in both, and Field/Wordy names Items/Marked in English, whose own words hold a command.
    /// Notices/Received asks for a name, in both.
    /// </summary>
    internal sealed class FakeLineText : ILocalisationFiles, IDialogueMarkupValidator
    {
        internal const string LINE  = "Field/Line";
        internal const string PLAIN = "Field/Plain";

        internal const string MARKED       = "Field/Marked";
        internal const string LOST         = "Field/Lost";
        internal const string UNTRANSLATED = "Field/Untranslated";

        internal const string AMOUNT = "Field/Amount";
        internal const string WORDY  = "Field/Wordy";

        internal const string MARKED_WORD = "Items/Marked";
        internal const string RECEIVED    = "Notices/Received";

        internal const string AMOUNT_PROBLEM = "{Amount} has no number here";
        internal const string NAME_PROBLEM   = "{Name} has no name here";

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

        bool ILocalisationFiles.HasKey(string key) => throw new NotSupportedException();

        bool ILocalisationFiles.HasSheet(string sheet) => throw new NotSupportedException();

        bool ILocalisationFiles.TryGetText(string key, string language, out string text)
        {
            m_Read++;
            text = TextOf(key, language == "en-GB");

            return true;
        }

        private static string TextOf(string key, bool isEnglish)
        {
            switch (key)
            {
                case LINE:
                    return isEnglish ? "Items/Potion" : "Items/Elixir";

                case MARKED:
                    return isEnglish ? "#Slam" : "Vlan #Slam";

                case LOST:
                    return isEnglish ? "#Bell" : "Ding";

                case UNTRANSLATED:
                    return isEnglish ? "#Knock" : string.Empty;

                case AMOUNT:
                    return "{Amount}";

                case RECEIVED:
                    return "{Name}";

                case WORDY:
                    return isEnglish ? MARKED_WORD : string.Empty;

                case MARKED_WORD:
                    return "{Colour red}";

                default:
                    return string.Empty;
            }
        }

        string[] IDialogueMarkupValidator.Validate(string source, string language) => throw new NotSupportedException();

        string[] IDialogueMarkupValidator.ValidateMessage(string source, string language)
        {
            return source == "{Amount}" ? new[] { AMOUNT_PROBLEM } : Array.Empty<string>();
        }

        string[] IDialogueMarkupValidator.ValidateNotice(string source, string language, bool hasName)
        {
            return source == "{Name}" && !hasName ? new[] { NAME_PROBLEM } : Array.Empty<string>();
        }

        bool IDialogueMarkupValidator.HoldsCommand(string source) => source.IndexOf('{') >= 0;

        string[] IDialogueMarkupValidator.KeysShown(string source)
        {
            return source.Length == 0 || source.IndexOf('{') >= 0 ? Array.Empty<string>() : new[] { source };
        }

        string[] IDialogueMarkupValidator.MarksIn(string source)
        {
            int hash = source.IndexOf('#');

            return hash < 0 ? Array.Empty<string>() : new[] { source.Substring(hash + 1) };
        }
    }
}
