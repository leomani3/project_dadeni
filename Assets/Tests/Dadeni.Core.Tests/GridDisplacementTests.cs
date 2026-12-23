using Deckbuilder.Grid;
using NUnit.Framework;
using UnityEngine;

namespace Dadeni.Core.Tests
{
    [TestFixture]
    public class GridDisplacementTests
    {
        [Test]
        public void PushOnOpenGroundMovesTheFullDistance()
        {
            GridTopology _grid = GridTopology.Rectangle(9, 1);

            DisplacementResult _result = GridDisplacement.Resolve(_grid, DisplacementKind.Push, new Vector2Int(0, 0), new Vector2Int(1, 0), 3, false);

            Assert.AreEqual(new Vector2Int(4, 0), _result.End);
            Assert.AreEqual(3, _result.CellsMoved);
            Assert.AreEqual(0, _result.CellsBlocked);
        }

        [Test]
        public void PushStoppedByATrapEndsOnItWithoutBlockedCells()
        {
            GridTopology _grid = GridTopology.Rectangle(9, 1);
            Vector2Int _trap = new Vector2Int(2, 0);

            DisplacementResult _result = GridDisplacement.Resolve(_grid, DisplacementKind.Push, new Vector2Int(0, 0), new Vector2Int(1, 0), 4, false, _cell => _cell == _trap);

            Assert.AreEqual(_trap, _result.End);
            Assert.AreEqual(1, _result.CellsMoved);
            Assert.AreEqual(0, _result.CellsBlocked);
        }

        [Test]
        public void AUnitStandingOnTheOriginIsNotMoved()
        {
            GridTopology _grid = GridTopology.Rectangle(9, 1);

            DisplacementResult _result = GridDisplacement.Resolve(_grid, DisplacementKind.Push, new Vector2Int(4, 0), new Vector2Int(4, 0), 2, false);

            Assert.IsFalse(_result.Moves);
            Assert.IsFalse(_result.IsBlocked);
        }

        [Test]
        public void PushStoppedByAnObstacleCountsTheCellsLeft()
        {
            GridTopology _grid = GridTopology.Parse("..#....");

            DisplacementResult _result = GridDisplacement.Resolve(_grid, DisplacementKind.Push, new Vector2Int(0, 0), new Vector2Int(1, 0), 4, false);

            Assert.AreEqual(new Vector2Int(1, 0), _result.End);
            Assert.AreEqual(0, _result.CellsMoved);
            Assert.AreEqual(4, _result.CellsBlocked);
        }

        [Test]
        public void PushStoppedByAUnitOrTheEdgeCountsTheCellsLeft()
        {
            GridTopology _grid = GridTopology.Parse("....o");

            DisplacementResult _byUnit = GridDisplacement.Resolve(_grid, DisplacementKind.Push, new Vector2Int(0, 0), new Vector2Int(1, 0), 5, false);
            DisplacementResult _byEdge = GridDisplacement.Resolve(GridTopology.Rectangle(3, 1), DisplacementKind.Push, new Vector2Int(0, 0), new Vector2Int(1, 0), 3, false);

            Assert.AreEqual(new Vector2Int(3, 0), _byUnit.End);
            Assert.AreEqual(3, _byUnit.CellsBlocked);
            Assert.AreEqual(new Vector2Int(2, 0), _byEdge.End);
            Assert.AreEqual(2, _byEdge.CellsBlocked);
        }

        [Test]
        public void PushUntilBlockedGoesToTheWallWithoutBlockedCells()
        {
            GridTopology _grid = GridTopology.Parse(".......#");

            DisplacementResult _result = GridDisplacement.Resolve(_grid, DisplacementKind.Push, new Vector2Int(0, 0), new Vector2Int(1, 0), 0, true);

            Assert.AreEqual(new Vector2Int(6, 0), _result.End);
            Assert.AreEqual(5, _result.CellsMoved);
            Assert.IsFalse(_result.IsBlocked);
        }

        [Test]
        public void PullNeverPassesTheOriginAndNeverCountsBlockedCells()
        {
            GridTopology _grid = GridTopology.Parse("o.....");

            DisplacementResult _limited = GridDisplacement.Resolve(_grid, DisplacementKind.Pull, new Vector2Int(0, 0), new Vector2Int(5, 0), 9, false);
            DisplacementResult _untilBlocked = GridDisplacement.Resolve(_grid, DisplacementKind.Pull, new Vector2Int(0, 0), new Vector2Int(5, 0), 0, true);

            Assert.AreEqual(new Vector2Int(1, 0), _limited.End);
            Assert.AreEqual(0, _limited.CellsBlocked);
            Assert.AreEqual(new Vector2Int(1, 0), _untilBlocked.End);
        }

        [Test]
        public void PullTowardAnEmptyCellStopsOnIt()
        {
            GridTopology _grid = GridTopology.Rectangle(7, 1);

            DisplacementResult _result = GridDisplacement.Resolve(_grid, DisplacementKind.Pull, new Vector2Int(2, 0), new Vector2Int(6, 0), 0, true);

            Assert.AreEqual(new Vector2Int(2, 0), _result.End);
        }

        [Test]
        public void DirectionFollowsTheDominantAxisAndOnlyExactDiagonalsAreDiagonal()
        {
            Assert.AreEqual(new Vector2Int(1, 0), GridDisplacement.GetDominantDirection(Vector2Int.zero, new Vector2Int(3, 1)));
            Assert.AreEqual(new Vector2Int(0, -1), GridDisplacement.GetDominantDirection(Vector2Int.zero, new Vector2Int(2, -5)));
            Assert.AreEqual(new Vector2Int(-1, 1), GridDisplacement.GetDominantDirection(Vector2Int.zero, new Vector2Int(-2, 2)));
            Assert.AreEqual(Vector2Int.zero, GridDisplacement.GetDominantDirection(Vector2Int.one, Vector2Int.one));
        }

        [Test]
        public void DiagonalPushSqueezesPastOneObstacleButNotBetweenTwo()
        {
            GridTopology _oneSide = GridTopology.Parse(@"
...
...
.#.");
            GridTopology _bothSides = GridTopology.Parse(@"
...
#..
.#.");

            DisplacementResult _passes = GridDisplacement.Resolve(_oneSide, DisplacementKind.Push, new Vector2Int(-1, -1), new Vector2Int(0, 0), 2, false);
            DisplacementResult _stops = GridDisplacement.Resolve(_bothSides, DisplacementKind.Push, new Vector2Int(-1, -1), new Vector2Int(0, 0), 1, false);

            Assert.AreEqual(new Vector2Int(2, 2), _passes.End);
            Assert.AreEqual(new Vector2Int(0, 0), _stops.End);
            Assert.AreEqual(1, _stops.CellsBlocked);
        }

        [Test]
        public void OriginIsTheTargetCellExceptForTheUnitStandingOnIt()
        {
            Vector2Int _caster = new Vector2Int(0, 0);
            Vector2Int _target = new Vector2Int(3, 0);

            Assert.AreEqual(_caster, GridDisplacement.GetOrigin(_caster, _target, _target));
            Assert.AreEqual(_target, GridDisplacement.GetOrigin(_caster, _target, new Vector2Int(4, 0)));
        }

        [Test]
        public void OverlayMovesOccupancyWithoutTouchingTheBase()
        {
            GridTopology _grid = GridTopology.Parse("o..");
            GridOccupancyOverlay _overlay = new GridOccupancyOverlay(_grid);

            _overlay.Move(new Vector2Int(0, 0), new Vector2Int(2, 0));

            Assert.AreEqual(CellFlags.None, _overlay.GetFlags(new Vector2Int(0, 0)));
            Assert.AreEqual(CellFlags.Occupied, _overlay.GetFlags(new Vector2Int(2, 0)));
            Assert.AreEqual(CellFlags.Occupied, _grid.GetFlags(new Vector2Int(0, 0)));
        }

        [Test]
        public void PushResolvesFarthestFirstAndPullNearestFirst()
        {
            Vector2Int _origin = Vector2Int.zero;
            int _nearPush = GridDisplacement.GetResolutionOrderKey(DisplacementKind.Push, _origin, new Vector2Int(1, 0));
            int _farPush = GridDisplacement.GetResolutionOrderKey(DisplacementKind.Push, _origin, new Vector2Int(2, 0));
            int _nearPull = GridDisplacement.GetResolutionOrderKey(DisplacementKind.Pull, _origin, new Vector2Int(1, 0));
            int _farPull = GridDisplacement.GetResolutionOrderKey(DisplacementKind.Pull, _origin, new Vector2Int(2, 0));

            Assert.Less(_farPush, _nearPush);
            Assert.Less(_nearPull, _farPull);
        }
    }
}
