using System.Collections.Generic;
using Deckbuilder.EnemyAI;
using Deckbuilder.Grid;
using NUnit.Framework;
using UnityEngine;

namespace Dadeni.Core.Tests
{
    [TestFixture]
    public class EnemyPlannerTests
    {
        private static readonly AbilityGeometry Melee = new AbilityGeometry
        {
            TargetShape = GridShape.Diamond, TargetSize = 2, TargetMinSize = 1,
            EffectShape = GridShape.Single, EffectSize = 1
        };

        private static AbilityGeometry Shot(int _size, int _minSize)
        {
            return new AbilityGeometry
            {
                TargetShape = GridShape.Diamond, TargetSize = _size, TargetMinSize = _minSize, RequiresLineOfSight = true,
                EffectShape = GridShape.Single, EffectSize = 1
            };
        }

        private static readonly AbilityGeometry Bombard = new AbilityGeometry
        {
            TargetShape = GridShape.Diamond, TargetSize = 6,
            EffectShape = GridShape.Cross, EffectSize = 2
        };

        private static EnemyPlan PlanFor(TacticalBoard _board, int _actor, int _target, AbilityGeometry _geometry, int _movementPoints, EnemyMovementRule _movement, bool _retreats = false, ICollection<Vector2Int> _avoidedCells = null)
        {
            EnemyPlan _plan = new EnemyPlan();
            EnemyPlanner.Plan(_board, new EnemyPlanRequest
            {
                ActorId = _actor,
                TargetUnitId = _target,
                TargetMode = EnemyTargetMode.Unit,
                Geometry = _geometry,
                MovementPoints = _movementPoints,
                Movement = _movement,
                RetreatsAfterActing = _retreats,
                AvoidedCells = _avoidedCells
            }, _plan);

            return _plan;
        }

        [Test]
        public void MeleeOutOfReachAdvancesAsFarAsItCanWithoutActing()
        {
            TacticalBoard _board = TacticalBoard.Parse("P....b", out Dictionary<char, int> _ids);

            EnemyPlan _plan = PlanFor(_board, _ids['b'], _ids['P'], Melee, 3, EnemyMovementRule.Approach);

            Assert.IsFalse(_plan.CanAct);
            Assert.AreEqual(new Vector2Int(2, 0), _plan.EndCell);
            Assert.AreEqual(4, _plan.Path.Count);
            CollectionAssert.IsEmpty(_plan.HitUnitIds);
        }

        [Test]
        public void MeleeInReachWalksNextToItsTargetAndHitsIt()
        {
            TacticalBoard _board = TacticalBoard.Parse("P....b", out Dictionary<char, int> _ids);

            EnemyPlan _plan = PlanFor(_board, _ids['b'], _ids['P'], Melee, 4, EnemyMovementRule.Approach);

            Assert.IsTrue(_plan.CanAct);
            Assert.AreEqual(new Vector2Int(1, 0), _plan.ActionCell);
            Assert.AreEqual(new Vector2Int(0, 0), _plan.TargetCell);
            CollectionAssert.AreEqual(new[] { _ids['P'] }, _plan.HitUnitIds);
        }

        [Test]
        public void AUnitInTheCorridorBlocksThePath()
        {
            TacticalBoard _board = TacticalBoard.Parse(@"
#####
P.b.a
#####", out Dictionary<char, int> _ids);

            EnemyPlan _plan = PlanFor(_board, _ids['a'], _ids['P'], Melee, 4, EnemyMovementRule.Approach);

            Assert.IsFalse(_plan.CanAct);
            Assert.AreEqual(new Vector2Int(3, 1), _plan.EndCell);
        }

        [Test]
        public void ArcherGoesAroundTheObstacleToGetALine()
        {
            TacticalBoard _board = TacticalBoard.Parse(@"
.......
P..#..a
.......", out Dictionary<char, int> _ids);

            EnemyPlan _plan = PlanFor(_board, _ids['a'], _ids['P'], Shot(6, 2), 3, EnemyMovementRule.KeepDistance);

            Assert.IsTrue(_plan.CanAct);
            Assert.AreEqual(new Vector2Int(4, 0), _plan.ActionCell);
        }

        [Test]
        public void ArcherWithoutALineStaysAtRangeInsteadOfRushingIn()
        {
            TacticalBoard _board = TacticalBoard.Parse(@"
.......
P..#..a
.......", out Dictionary<char, int> _ids);

            EnemyPlan _plan = PlanFor(_board, _ids['a'], _ids['P'], Shot(6, 2), 2, EnemyMovementRule.KeepDistance);

            Assert.IsFalse(_plan.CanAct);
            Assert.AreEqual(new Vector2Int(5, 0), _plan.EndCell);
        }

        [Test]
        public void ArcherShootsFromAsFarAsItCanThenRetreats()
        {
            TacticalBoard _board = TacticalBoard.Parse("P.a....", out Dictionary<char, int> _ids);

            EnemyPlan _plan = PlanFor(_board, _ids['a'], _ids['P'], Shot(4, 1), 3, EnemyMovementRule.KeepDistance, true);

            Assert.IsTrue(_plan.CanAct);
            Assert.AreEqual(new Vector2Int(3, 0), _plan.ActionCell);
            Assert.AreEqual(new Vector2Int(5, 0), _plan.EndCell);
        }

        [Test]
        public void BomberLocksTheCellThatHitsItsTargetWithoutHittingItsAlly()
        {
            TacticalBoard _board = TacticalBoard.Parse(@"
.....
..P..
..c..
.....
b....", out Dictionary<char, int> _ids);

            Assert.IsTrue(EnemyPlanner.TryChooseLockedCell(_board, _ids['b'], Bombard, _ids['P'], out Vector2Int _locked));
            Assert.AreEqual(new Vector2Int(1, 3), _locked);
        }

        [Test]
        public void LockedZoneHitsWhoeverStandsInItAlliesIncluded()
        {
            TacticalBoard _board = TacticalBoard.Parse(@"
.....
..P..
..c..
.....
b....", out Dictionary<char, int> _ids);

            EnemyPlan _plan = new EnemyPlan();
            EnemyPlanner.Plan(_board, new EnemyPlanRequest
            {
                ActorId = _ids['b'],
                TargetMode = EnemyTargetMode.LockedCell,
                LockedCell = new Vector2Int(2, 3),
                Geometry = Bombard,
                MovementPoints = 3,
                Movement = EnemyMovementRule.Stay
            }, _plan);

            Assert.IsTrue(_plan.CanAct);
            Assert.AreEqual(1, _plan.Path.Count);
            CollectionAssert.AreEquivalent(new[] { _ids['P'], _ids['c'] }, _plan.HitUnitIds);
        }

        [Test]
        public void ApproachingCasterStaysOnItsCellWhileItsLockedZoneIsInReach()
        {
            TacticalBoard _board = TacticalBoard.Parse(@"
.....
..P..
.....
.....
b....", out Dictionary<char, int> _ids);

            EnemyPlan _plan = new EnemyPlan();
            EnemyPlanner.Plan(_board, new EnemyPlanRequest
            {
                ActorId = _ids['b'],
                TargetMode = EnemyTargetMode.LockedCell,
                LockedCell = new Vector2Int(2, 3),
                Geometry = Bombard,
                MovementPoints = 2,
                Movement = EnemyMovementRule.Approach
            }, _plan);

            Assert.IsTrue(_plan.CanAct);
            Assert.AreEqual(1, _plan.Path.Count);
        }

        [Test]
        public void CasterBombardsFromItsCellThenBacksAway()
        {
            TacticalBoard _board = TacticalBoard.Parse("P...b....", out Dictionary<char, int> _ids);

            EnemyPlan _plan = new EnemyPlan();
            EnemyPlanner.Plan(_board, new EnemyPlanRequest
            {
                ActorId = _ids['b'],
                TargetMode = EnemyTargetMode.LockedCell,
                LockedCell = new Vector2Int(0, 0),
                Geometry = Bombard,
                MovementPoints = 2,
                Movement = EnemyMovementRule.Approach,
                RetreatsAfterActing = true
            }, _plan);

            Assert.IsTrue(_plan.CanAct);
            Assert.AreEqual(new Vector2Int(4, 0), _plan.ActionCell);
            Assert.AreEqual(new Vector2Int(6, 0), _plan.EndCell);
        }

        [Test]
        public void CasterWithNothingLockedWalksTowardItsTargetWithoutActing()
        {
            TacticalBoard _board = TacticalBoard.Parse("b........P", out Dictionary<char, int> _ids);

            EnemyPlan _plan = new EnemyPlan();
            EnemyPlanner.Plan(_board, new EnemyPlanRequest
            {
                ActorId = _ids['b'],
                TargetMode = EnemyTargetMode.ApproachUnitOnly,
                TargetUnitId = _ids['P'],
                Geometry = Bombard,
                MovementPoints = 2,
                Movement = EnemyMovementRule.Approach
            }, _plan);

            Assert.IsFalse(_plan.CanAct);
            Assert.AreEqual(new Vector2Int(2, 0), _plan.EndCell);
        }

        [Test]
        public void SupportTargetingItselfMovesAwayFromOpponents()
        {
            TacticalBoard _board = TacticalBoard.Parse("..P....s", out Dictionary<char, int> _ids);

            EnemyPlan _plan = PlanFor(_board, _ids['s'], _ids['s'], Shot(4, 0), 2, EnemyMovementRule.AvoidOpponents);

            Assert.IsTrue(_plan.CanAct);
            Assert.AreEqual(new Vector2Int(7, 0), _plan.ActionCell);
            Assert.AreEqual(new Vector2Int(7, 0), _plan.TargetCell);
            CollectionAssert.AreEqual(new[] { _ids['s'] }, _plan.HitUnitIds);
        }

        [Test]
        public void PlanningLeavesTheBoardUntouchedAndApplyingMovesTheActor()
        {
            TacticalBoard _board = TacticalBoard.Parse("P.a....", out Dictionary<char, int> _ids);

            EnemyPlan _plan = PlanFor(_board, _ids['a'], _ids['P'], Shot(4, 1), 3, EnemyMovementRule.KeepDistance, true);

            Assert.AreEqual(new Vector2Int(2, 0), _board.GetUnit(_ids['a']).Coordinate);

            EnemyPlanner.ApplyToBoard(_board, _ids['a'], _plan);

            Assert.AreEqual(new Vector2Int(5, 0), _board.GetUnit(_ids['a']).Coordinate);
            Assert.IsTrue(_board.TryGetUnitAt(new Vector2Int(5, 0), out BoardUnit _unit));
            Assert.AreEqual(_ids['a'], _unit.Id);
        }

        [Test]
        public void MeleeActsFromACellOutsideAnotherEnemysMarkedZone()
        {
            TacticalBoard _board = TacticalBoard.Parse(@"
.....
.P..b
.....", out Dictionary<char, int> _ids);

            EnemyPlan _plan = PlanFor(_board, _ids['b'], _ids['P'], Melee, 4, EnemyMovementRule.Approach, _avoidedCells: new HashSet<Vector2Int> { new Vector2Int(2, 1) });

            Assert.IsTrue(_plan.CanAct);
            Assert.AreEqual(new Vector2Int(1, 0), _plan.ActionCell);
        }

        [Test]
        public void MeleeOutOfReachStopsShortOfAMarkedCell()
        {
            TacticalBoard _board = TacticalBoard.Parse("P.....b", out Dictionary<char, int> _ids);

            EnemyPlan _plan = PlanFor(_board, _ids['b'], _ids['P'], Melee, 3, EnemyMovementRule.Approach, _avoidedCells: new HashSet<Vector2Int> { new Vector2Int(3, 0) });

            Assert.IsFalse(_plan.CanAct);
            Assert.AreEqual(new Vector2Int(4, 0), _plan.EndCell);
        }

        [Test]
        public void ThreatenedCellsCoverEveryCellReachableByMovingThenAttacking()
        {
            TacticalBoard _board = TacticalBoard.Parse("b...", out Dictionary<char, int> _ids);
            HashSet<Vector2Int> _moving = new HashSet<Vector2Int>();
            HashSet<Vector2Int> _staying = new HashSet<Vector2Int>();
            HashSet<Vector2Int> _outOfSight = new HashSet<Vector2Int>();

            EnemyPlanner.CollectThreatenedCells(_board, _ids['b'], 1, EnemyMovementRule.Approach, Melee, _moving, _outOfSight);
            EnemyPlanner.CollectThreatenedCells(_board, _ids['b'], 1, EnemyMovementRule.Stay, Melee, _staying, _outOfSight);

            CollectionAssert.AreEquivalent(new[] { new Vector2Int(1, 0), new Vector2Int(2, 0) }, _moving);
            CollectionAssert.AreEquivalent(new[] { new Vector2Int(1, 0) }, _staying);
        }

        [Test]
        public void ThreatenedCellsSkipAlliesAndSplitCellsWithoutALine()
        {
            TacticalBoard _board = TacticalBoard.Parse("b.#..a", out Dictionary<char, int> _ids);
            HashSet<Vector2Int> _cells = new HashSet<Vector2Int>();
            HashSet<Vector2Int> _outOfSight = new HashSet<Vector2Int>();

            EnemyPlanner.CollectThreatenedCells(_board, _ids['b'], 0, EnemyMovementRule.Stay, Shot(6, 1), _cells, _outOfSight);

            CollectionAssert.AreEquivalent(new[] { new Vector2Int(1, 0) }, _cells);
            CollectionAssert.AreEquivalent(new[] { new Vector2Int(3, 0), new Vector2Int(4, 0) }, _outOfSight);
        }

        [Test]
        public void ReachableCellsExcludeTheStartAndCellsBehindUnits()
        {
            TacticalBoard _board = TacticalBoard.Parse("..b.P.", out Dictionary<char, int> _ids);
            HashSet<Vector2Int> _cells = new HashSet<Vector2Int>();

            EnemyPlanner.CollectReachableCells(_board, _ids['b'], 3, EnemyMovementRule.Approach, _cells);

            CollectionAssert.AreEquivalent(new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(3, 0) }, _cells);
        }
    }
}
