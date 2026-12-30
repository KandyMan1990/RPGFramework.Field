using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Drawing
{
    /// <summary>Two pipelines sharing a renderer as Unity makes it, one of them with another sorted up the screen.</summary>
    internal sealed class WhenTheProjectsRenderersAreChecked
    {
        private FakeRenderer m_AsMade;
        private FakeRenderer m_Sorted;
        private FakePipeline m_First;
        private FakePipeline m_Second;

        [SetUp]
        public void SetUp()
        {
            m_AsMade = FakeRenderer.Create(TransparencySortMode.Default,    Vector3.up);
            m_Sorted = FakeRenderer.Create(TransparencySortMode.CustomAxis, Vector3.up);
            m_First  = FakePipeline.Create(m_AsMade, m_Sorted);
            m_Second = FakePipeline.Create(m_AsMade);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_First);
            Object.DestroyImmediate(m_Second);
            Object.DestroyImmediate(m_AsMade);
            Object.DestroyImmediate(m_Sorted);
        }

        [Test]
        public void ThenTheOneAsUnityMakesItIsFoundOnce()
        {
            CollectionAssert.AreEqual(new Object[] { m_AsMade }, Unsorted());
        }

        [Test]
        public void ThenARendererWithNoSuchSettingIsLeftAlone()
        {
            CollectionAssert.IsEmpty(HeightSorting.FindUnsorted(new Object[] { FakePipeline.Create(m_Second) }));
        }

        [Test]
        public void ThenOneSortedAnotherWayIsFound()
        {
            FakeRenderer sideways = FakeRenderer.Create(TransparencySortMode.CustomAxis, Vector3.forward);

            CollectionAssert.AreEqual(new Object[] { sideways }, HeightSorting.FindUnsorted(new Object[] { FakePipeline.Create(sideways) }));
        }

        [Test]
        public void ThenSortingItLeavesNoneToFind()
        {
            HeightSorting.Sort(Unsorted());

            CollectionAssert.IsEmpty(Unsorted());
        }

        [Test]
        public void ThenSortingItSortsUpTheScreen()
        {
            HeightSorting.Sort(Unsorted());

            Assert.AreEqual(Vector3.up, m_AsMade.Axis);
        }

        private Object[] Unsorted()
        {
            return HeightSorting.FindUnsorted(new Object[] { m_First, m_Second });
        }
    }
}
