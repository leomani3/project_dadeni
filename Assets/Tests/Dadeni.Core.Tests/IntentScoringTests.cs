using System.Collections.Generic;
using System.Linq;
using Deckbuilder.EnemyAI;
using NUnit.Framework;
using Utils;

namespace Dadeni.Core.Tests
{
    [TestFixture]
    public class IntentScoringTests
    {
        private static IntentSituation Situation(int _distance = 1, int _turn = 5, int? _lastUsed = null, int _allies = 0, float _factor = 1f)
        {
            return new IntentSituation { DistanceToTarget = _distance, Turn = _turn, LastUsedTurn = _lastUsed, AlliesWithSameIntent = _allies, Factor = _factor };
        }

        private static int[] CountChoices(List<AbilityScoring> _scorings, List<IntentSituation> _situations, int _rolls = 1000)
        {
            RandomStream _random = new RandomStream(7);
            int[] _counts = new int[_scorings.Count];

            for (int _i = 0; _i < _rolls; _i++)
                _counts[IntentScoring.Choose(_scorings, _situations, _random)]++;

            return _counts;
        }

        [Test]
        public void ZeroCoefficientIgnoresAlliesAndOneMakesTheActionWorthAlmostNothing()
        {
            Assert.AreEqual(1f, IntentScoring.Score(new AbilityScoring { diminishingReturns = 0f }, Situation(_allies: 3)), 0.001f);
            Assert.AreEqual(0.05f, IntentScoring.Score(new AbilityScoring { diminishingReturns = 1f }, Situation(_allies: 1)), 0.001f);
            Assert.AreEqual(0.525f, IntentScoring.Score(new AbilityScoring { diminishingReturns = 0.5f }, Situation(_allies: 1)), 0.001f);
        }

        [Test]
        public void EachAllyWithTheSameIntentLowersTheScoreFurther()
        {
            AbilityScoring _scoring = new AbilityScoring { diminishingReturns = 0.6f };

            Assert.Less(IntentScoring.Score(_scoring, Situation(_allies: 2)), IntentScoring.Score(_scoring, Situation(_allies: 1)));
        }

        [Test]
        public void HarpoonerMostlyHooksFromAfarAndMostlyStrikesUpClose()
        {
            List<AbilityScoring> _scorings = new List<AbilityScoring>
            {
                new AbilityScoring { weightNear = 1f, weightFar = 5f, nearDistance = 1, farDistance = 5 },
                new AbilityScoring { weightNear = 5f, weightFar = 1f, nearDistance = 1, farDistance = 5 }
            };

            int[] _far = CountChoices(_scorings, new List<IntentSituation> { Situation(6), Situation(6) });
            int[] _near = CountChoices(_scorings, new List<IntentSituation> { Situation(1), Situation(1) });

            Assert.Greater(_far[0], 750);
            Assert.Greater(_far[1], 0);
            Assert.Greater(_near[1], 750);
            Assert.Greater(_near[0], 0);
        }

        [Test]
        public void RepeatingLastTurnsActionIsPossibleButRarer()
        {
            AbilityScoring _scoring = new AbilityScoring { repeatPenalty = 0.7f };

            Assert.AreEqual(0.3f, IntentScoring.Score(_scoring, Situation(_turn: 5, _lastUsed: 4)), 0.001f);
            Assert.AreEqual(1f, IntentScoring.Score(_scoring, Situation(_turn: 5, _lastUsed: 3)), 0.001f);
        }

        [Test]
        public void CooldownFirstTurnAndDueTurnFrameWhenAnActionIsUsed()
        {
            AbilityScoring _ring = new AbilityScoring { firstTurn = 2, cooldown = 2, dueAfter = 3 };

            Assert.IsFalse(IntentScoring.IsReady(_ring, Situation(_turn: 1)));
            Assert.IsTrue(IntentScoring.IsDue(_ring, Situation(_turn: 2)));
            Assert.IsFalse(IntentScoring.IsReady(_ring, Situation(_turn: 3, _lastUsed: 2)));
            Assert.IsTrue(IntentScoring.IsReady(_ring, Situation(_turn: 4, _lastUsed: 2)));
            Assert.IsFalse(IntentScoring.IsDue(_ring, Situation(_turn: 4, _lastUsed: 2)));
            Assert.IsTrue(IntentScoring.IsDue(_ring, Situation(_turn: 5, _lastUsed: 2)));
        }

        [Test]
        public void ADueActionIsAlwaysChosen()
        {
            List<AbilityScoring> _scorings = new List<AbilityScoring> { new AbilityScoring { weightNear = 100f, weightFar = 100f }, new AbilityScoring { dueAfter = 2, cooldown = 2 } };

            Assert.AreEqual(200, CountChoices(_scorings, new List<IntentSituation> { Situation(), Situation() }, 200)[1]);
        }

        [Test]
        public void AnActionWorthNothingIsNeverChosenWhileAnotherIsWorthSomething()
        {
            List<AbilityScoring> _scorings = new List<AbilityScoring> { new AbilityScoring(), new AbilityScoring() };

            Assert.AreEqual(0, CountChoices(_scorings, new List<IntentSituation> { Situation(_factor: 0f), Situation() }, 200)[0]);
        }

        private static readonly MonsterRank[] Family = { MonsterRank.Easy, MonsterRank.Easy, MonsterRank.Medium, MonsterRank.Medium, MonsterRank.Hard, MonsterRank.Elite };

        private static List<List<MonsterRank>> ComposeMany(FightType _type, EncounterSettings _settings)
        {
            RandomStream _random = new RandomStream(11);
            return Enumerable.Range(0, 500).Select(_ => EncounterComposer.Compose(Family, _type, _settings, _random).Select(_index => Family[_index]).ToList()).ToList();
        }

        [Test]
        public void EasyFightsNeverHoldTheHardMonsterNorTheElite()
        {
            EncounterSettings _settings = new EncounterSettings();

            foreach (List<MonsterRank> _group in ComposeMany(FightType.Easy, _settings))
            {
                Assert.IsTrue(_group.All(_rank => _rank == MonsterRank.Easy || _rank == MonsterRank.Medium));
                Assert.AreEqual(_settings.easyFightBudget, _group.Sum(_settings.GetCost));
            }
        }

        [Test]
        public void NormalFightsSpendTheWholeBudgetAndCanBeTheHardMonsterAlone()
        {
            EncounterSettings _settings = new EncounterSettings();
            List<List<MonsterRank>> _groups = ComposeMany(FightType.Normal, _settings);

            Assert.IsTrue(_groups.All(_group => _group.Sum(_settings.GetCost) == _settings.normalFightBudget));
            Assert.IsTrue(_groups.Any(_group => _group.Count == 1 && _group[0] == MonsterRank.Hard));
            Assert.IsTrue(_groups.Any(_group => _group.Count == 4));
            Assert.IsFalse(_groups.Any(_group => _group.Contains(MonsterRank.Elite)));
        }

        [Test]
        public void EliteFightsHoldOneEliteWithItsFamily()
        {
            foreach (List<MonsterRank> _group in ComposeMany(FightType.Elite, new EncounterSettings()))
            {
                Assert.AreEqual(1, _group.Count(_rank => _rank == MonsterRank.Elite));
                Assert.IsFalse(_group.Contains(MonsterRank.Hard));
                Assert.Greater(_group.Count, 1);
            }
        }

        [Test]
        public void HighLevelsAreRareAndMultiplyStats()
        {
            EncounterSettings _settings = new EncounterSettings();
            RandomStream _random = new RandomStream(3);
            ILookup<int, int> _levels = Enumerable.Range(0, 2000).Select(_ => EncounterComposer.RollLevel(_settings, _random)).ToLookup(_level => _level);

            Assert.Greater(_levels[1].Count(), _levels[2].Count());
            Assert.Greater(_levels[2].Count(), _levels[3].Count());
            Assert.Greater(_levels[3].Count(), 0);
            Assert.AreEqual(1f, _settings.GetStatMultiplier(1), 0.001f);
            Assert.AreEqual(1.5f, _settings.GetStatMultiplier(3), 0.001f);
        }
    }
}
