using System;
using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Core.Editor;
using RPGFramework.Field.Editor;
using RPGFramework.Hashing;
using RPGFramework.Menu.SharedTypes;
using Unity.Scripting.LifecycleManagement;

namespace RPGFramework.Field.Tests.Compiler
{
    /// <summary>
    /// OPEN_MENU written for menus opened on nothing, a number, a shop and a character: the menu's name's hash, then
    /// the argument as the menu declares it, eight bytes each.
    /// </summary>
    [NoAutoStaticsCleanup]
    internal sealed class WhenAMenuIsCompiled
    {
        private const int MENU     = 2;
        private const int ARGUMENT = 10;

        private static readonly Dictionary<string, MenuArgumentType> m_Menus = new Dictionary<string, MenuArgumentType>
        {
            { "Party", MenuArgumentType.None },
            { "Counter", MenuArgumentType.Number },
            { "PartySelect", MenuArgumentType.PartyCount },
            { "Shop", MenuArgumentType.Shop },
            { "NameEntry", MenuArgumentType.Character }
        };

        [Test]
        public void ThenTheMenuIsItsNamesHash()
        {
            Assert.AreEqual(Fnv1a64.Hash("Counter"), BitConverter.ToUInt64(Compile("OPEN_MENU Counter 42"), MENU));
        }

        [Test]
        public void ThenANumberIsWrittenAsItIs()
        {
            Assert.AreEqual(42UL, BitConverter.ToUInt64(Compile("OPEN_MENU Counter 42"), ARGUMENT));
        }

        [Test]
        public void ThenAMenuOpenedOnNothingIsGivenZero()
        {
            Assert.AreEqual(0UL, BitConverter.ToUInt64(Compile("OPEN_MENU Party"), ARGUMENT));
        }

        [Test]
        public void ThenPartySelectIsGivenHowManyPartiesItShows()
        {
            Assert.AreEqual(1UL, BitConverter.ToUInt64(Compile("OPEN_MENU PartySelect 1"), ARGUMENT));
        }

        [Test]
        public void ThenPartySelectOpenedOnNothingIsGivenZero()
        {
            Assert.AreEqual(0UL, BitConverter.ToUInt64(Compile("OPEN_MENU PartySelect"), ARGUMENT));
        }

        [Test]
        public void ThenMorePartiesThanTheGameHasAreRefused()
        {
            Exception refused = Assert.Throws<Exception>(() => Compile("OPEN_MENU PartySelect 99"));

            StringAssert.Contains("line 1: OPEN_MENU opens PartySelect for 99 parties, more than the ", refused.Message);
        }

        [Test]
        public void ThenAShopIsItsNamesHash()
        {
            IReadOnlyList<string> shops = ((IShopNames)new ShopNames()).Names;

            Assume.That(shops.Count > 0, "the project has no shop to name");

            Assert.AreEqual(Fnv1a64.Hash(shops[0]), BitConverter.ToUInt64(Compile($"OPEN_MENU Shop {FieldScriptLine.Quote(shops[0])}"), ARGUMENT));
        }

        [Test]
        public void ThenACharacterIsItsNamesHash()
        {
            IReadOnlyList<string> characters = ((ICharacterNames)new CharacterNames()).Names;

            Assume.That(characters.Count > 0, "the project has no character to name");

            Assert.AreEqual(Fnv1a64.Hash(characters[0]), BitConverter.ToUInt64(Compile($"OPEN_MENU NameEntry {FieldScriptLine.Quote(characters[0])}"), ARGUMENT));
        }

        private static byte[] Compile(string source) => FieldScriptCompiler.Compile(source, FieldOpCodeCatalogue.Project, null, null, m_Menus, null);
    }
}
