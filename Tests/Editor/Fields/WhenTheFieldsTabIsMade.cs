using NUnit.Framework;
using RPGFramework.Core.Editor;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Fields
{
    /// <summary>
    /// Made as the Game Data window makes it, by a public constructor taking nothing, which this needs to compile: the
    /// window leaves out a tab without one and says nothing.
    /// </summary>
    internal sealed class WhenTheFieldsTabIsMade
    {
        private IGameDataSection m_Section;

        [SetUp]
        public void SetUp()
        {
            m_Section = Make<FieldsSection>();
        }

        [Test]
        public void ThenItIsTheFieldsTab()
        {
            Assert.AreEqual(GameDataTabs.FIELDS, m_Section.Tab);
        }

        private static IGameDataSection Make<T>() where T : IGameDataSection, new() => new T();
    }
}
