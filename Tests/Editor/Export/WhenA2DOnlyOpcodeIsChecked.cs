using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Export
{
    internal sealed class WhenA2DOnlyOpcodeIsChecked
    {
        [Test]
        public void ThenA3DFieldIsRefused()
        {
            StringAssert.Contains("SET_ENTITY_DRAW_ORDER", Problems(FieldDimension.ThreeD, "SET_ENTITY_DRAW_ORDER 1")[0]);
        }

        [Test]
        public void ThenA2DFieldIsNot()
        {
            CollectionAssert.IsEmpty(Problems(FieldDimension.TwoD, "SET_ENTITY_DRAW_ORDER 1"));
        }

        [Test]
        public void ThenAnyOtherOpcodeIsLeftAlone()
        {
            CollectionAssert.IsEmpty(Problems(FieldDimension.ThreeD, "RETURN"));
        }

        private static List<string> Problems(FieldDimension dimension, params string[] lines)
        {
            List<string> problems = new List<string>();

            FieldDatabase.ValidateTwoDOnly(dimension, "script", lines, problems);

            return problems;
        }
    }
}
