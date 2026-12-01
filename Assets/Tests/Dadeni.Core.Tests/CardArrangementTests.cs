using Deckbuilder.Cards;
using NUnit.Framework;
using UnityEngine;

namespace Dadeni.Core.Tests
{
    [TestFixture]
    public class CardArrangementTests
    {
        private const float Tolerance = 0.01f;

        private static float RowX(int _index, int _count, float _availableWidth)
        {
            return CardArrangement.GetRowPosition(_index, _count, 100f, 20f, _availableWidth).x;
        }

        private static Vector2 Grid(int _index, int _count, int _columns, bool _centersLastRow)
        {
            return CardArrangement.GetGridPosition(_index, _count, _columns, new Vector2(100f, 200f), new Vector2(20f, 40f), _centersLastRow);
        }

        [Test]
        public void SingleCardSitsInTheMiddle()
        {
            Assert.AreEqual(0f, RowX(0, 1, 1000f), Tolerance);
            Assert.AreEqual(0f, RowX(0, 1, 10f), Tolerance);
        }

        [Test]
        public void RowKeepsItsSpacingWhenItFits()
        {
            Assert.AreEqual(-120f, RowX(0, 3, 340f), Tolerance);
            Assert.AreEqual(0f, RowX(1, 3, 340f), Tolerance);
            Assert.AreEqual(120f, RowX(2, 3, 340f), Tolerance);
        }

        [Test]
        public void CrowdedRowOverlapsToFillExactlyTheWidth()
        {
            Assert.IsFalse(CardArrangement.FitsInRow(10, 100f, 20f, 500f));
            Assert.AreEqual(-200f, RowX(0, 10, 500f), Tolerance);
            Assert.AreEqual(200f, RowX(9, 10, 500f), Tolerance);
        }

        [Test]
        public void ColumnsFollowTheWidthTheCountAndTheMaximum()
        {
            Assert.AreEqual(4, CardArrangement.GetColumnCount(20, 100f, 20f, 460f, 99));
            Assert.AreEqual(3, CardArrangement.GetColumnCount(20, 100f, 20f, 459f, 99));
            Assert.AreEqual(2, CardArrangement.GetColumnCount(20, 100f, 20f, 460f, 2));
            Assert.AreEqual(3, CardArrangement.GetColumnCount(3, 100f, 20f, 1000f, 99));
            Assert.AreEqual(1, CardArrangement.GetColumnCount(20, 100f, 20f, 10f, 99));
            Assert.AreEqual(1, CardArrangement.GetColumnCount(0, 100f, 20f, 1000f, 99));
        }

        [Test]
        public void GridFillsRowsFromTheTopLeft()
        {
            Assert.AreEqual(-120f, Grid(0, 6, 3, true).x, Tolerance);
            Assert.AreEqual(120f, Grid(0, 6, 3, true).y, Tolerance);
            Assert.AreEqual(120f, Grid(5, 6, 3, true).x, Tolerance);
            Assert.AreEqual(-120f, Grid(5, 6, 3, true).y, Tolerance);
        }

        [Test]
        public void LastRowIsCenteredOnlyWhenAsked()
        {
            Assert.AreEqual(0f, Grid(3, 4, 3, true).x, Tolerance);
            Assert.AreEqual(-120f, Grid(3, 4, 3, false).x, Tolerance);
        }

        [Test]
        public void GridHeightCountsOnlyGapsBetweenRows()
        {
            Assert.AreEqual(0, CardArrangement.GetRowCount(0, 3));
            Assert.AreEqual(2, CardArrangement.GetRowCount(4, 3));
            Assert.AreEqual(0f, CardArrangement.GetGridHeight(0, 200f, 40f), Tolerance);
            Assert.AreEqual(440f, CardArrangement.GetGridHeight(2, 200f, 40f), Tolerance);
        }
    }
}
