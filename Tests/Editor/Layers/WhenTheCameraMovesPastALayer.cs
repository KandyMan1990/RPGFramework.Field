using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Layers
{
    /// <summary>The camera four units right and two up of where it stands in the prefab, for a layer following some of that.</summary>
    internal sealed class WhenTheCameraMovesPastALayer
    {
        private static readonly Vector2 m_Moved = new Vector2(4f, 2f);

        private LayeredField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new LayeredField(Vector2.one / 2f);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenOneThatFollowsNoneOfItStaysInTheField()
        {
            Assert.AreEqual((Vector2)LayeredField.Home, PositionFollowing(Vector2.zero));
        }

        [Test]
        public void ThenOneThatFollowsAllOfItStaysOnTheScreen()
        {
            Assert.AreEqual((Vector2)LayeredField.Home + m_Moved, PositionFollowing(Vector2.one));
        }

        [Test]
        public void ThenOneThatFollowsHalfOfItGoesHalfTheWay()
        {
            Assert.AreEqual((Vector2)LayeredField.Home + m_Moved / 2f, PositionFollowing(Vector2.one / 2f));
        }

        [Test]
        public void ThenOneThatFollowsLessThanNoneGoesTheOtherWay()
        {
            Assert.AreEqual((Vector2)LayeredField.Home - m_Moved / 2f, PositionFollowing(-Vector2.one / 2f));
        }

        [Test]
        public void ThenAcrossAndDownAreFollowedApart()
        {
            Assert.AreEqual((Vector2)LayeredField.Home + Vector2.right * m_Moved.x, PositionFollowing(Vector2.right));
        }

        private Vector2 PositionFollowing(Vector2 followsCamera)
        {
            m_Field.Layer.SetMovement(followsCamera, Vector2.zero);
            m_Field.Layer.Bind(LayeredField.CameraHome);
            m_Field.LookFrom(LayeredField.CameraHome + m_Moved);
            m_Field.Layer.Place(m_Field.Camera, Vector2.zero);

            return m_Field.Position;
        }
    }
}
