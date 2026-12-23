using System.Linq;
using Deckbuilder.Grid;
using NUnit.Framework;
using UnityEngine;

namespace Dadeni.Core.Tests
{
    [TestFixture]
    public class TrapMapTests
    {
        [Test]
        public void EveryCoveredCellHoldsTheTrap()
        {
            TrapMap<string> _traps = new TrapMap<string>(GridTopology.Rectangle(5, 5));

            PlaceCross(_traps, "trap", new Vector2Int(2, 2));

            foreach (Vector2Int _cell in new[] { new Vector2Int(2, 2), new Vector2Int(1, 2), new Vector2Int(3, 2), new Vector2Int(2, 1), new Vector2Int(2, 3) })
                CollectionAssert.AreEqual(new[] { "trap" }, _traps.GetAt(_cell));

            CollectionAssert.IsEmpty(_traps.GetAt(new Vector2Int(1, 1)));
        }

        [Test]
        public void OnlyTheCenterOfATrapIsClosedToOtherTraps()
        {
            TrapMap<string> _traps = new TrapMap<string>(GridTopology.Rectangle(5, 5));

            PlaceCross(_traps, "trap", new Vector2Int(2, 2));

            Assert.IsFalse(_traps.CanPlaceAt(new Vector2Int(2, 2)));
            Assert.IsTrue(_traps.CanPlaceAt(new Vector2Int(1, 2)));
            Assert.IsTrue(_traps.CanPlaceAt(new Vector2Int(2, 3)));
        }

        [Test]
        public void OverlappingTrapsShareTheirCellsInPlacementOrder()
        {
            TrapMap<string> _traps = new TrapMap<string>(GridTopology.Rectangle(5, 5));

            PlaceCross(_traps, "first", new Vector2Int(2, 2));
            PlaceCross(_traps, "second", new Vector2Int(3, 2));

            CollectionAssert.AreEqual(new[] { "first", "second" }, _traps.GetAt(new Vector2Int(2, 2)));
            CollectionAssert.AreEqual(new[] { "first", "second" }, _traps.GetAt(new Vector2Int(3, 2)));
            CollectionAssert.AreEqual(new[] { "second" }, _traps.GetAt(new Vector2Int(4, 2)));
        }

        [Test]
        public void RemovingATrapFreesItsCenterAndKeepsTheOthers()
        {
            TrapMap<string> _traps = new TrapMap<string>(GridTopology.Rectangle(5, 5));
            PlaceCross(_traps, "first", new Vector2Int(2, 2));
            PlaceCross(_traps, "second", new Vector2Int(3, 2));

            _traps.Remove("first");

            CollectionAssert.IsEmpty(_traps.GetAt(new Vector2Int(1, 2)));
            CollectionAssert.AreEqual(new[] { "second" }, _traps.GetAt(new Vector2Int(2, 2)));
            Assert.IsTrue(_traps.CanPlaceAt(new Vector2Int(2, 2)));
            Assert.IsFalse(_traps.CanPlaceAt(new Vector2Int(3, 2)));
        }

        [Test]
        public void ATrapSkipsHolesAndObstacles()
        {
            TrapMap<string> _traps = new TrapMap<string>(GridTopology.Parse("..#.."));

            Vector2Int[] _covered = _traps.Place("trap", new Vector2Int(1, 0), Enumerable.Range(-1, 5).Select(_x => new Vector2Int(_x, 0))).ToArray();

            CollectionAssert.AreEquivalent(new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(3, 0) }, _covered);
        }

        [Test]
        public void ATrapIsPlacedOnlyOnAFreeCellButMayCoverAnOccupiedOne()
        {
            TrapMap<string> _traps = new TrapMap<string>(GridTopology.Parse(".o.#"));

            Assert.IsTrue(_traps.CanPlaceAt(new Vector2Int(0, 0)));
            Assert.IsFalse(_traps.CanPlaceAt(new Vector2Int(1, 0)));
            Assert.IsFalse(_traps.CanPlaceAt(new Vector2Int(3, 0)));
            Assert.IsFalse(_traps.CanPlaceAt(new Vector2Int(9, 0)));

            PlaceCross(_traps, "trap", new Vector2Int(0, 0));

            CollectionAssert.AreEqual(new[] { "trap" }, _traps.GetAt(new Vector2Int(1, 0)));
        }

        private static void PlaceCross(TrapMap<string> _traps, string _trap, Vector2Int _center)
        {
            _traps.Place(_trap, _center, GridShapeUtility.GetCoordinates(_center, GridShape.Cross, 2));
        }
    }
}
