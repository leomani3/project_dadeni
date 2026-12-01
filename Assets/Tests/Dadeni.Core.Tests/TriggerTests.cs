using Deckbuilder.Cards;
using NUnit.Framework;

namespace Dadeni.Core.Tests
{
    [TestFixture]
    public class TriggerTests
    {
        private static TriggerSchedule Schedule(CardTrigger _trigger, int _delay, TriggerDuration _duration = TriggerDuration.Turns, int _turns = 1, int _max = 0, CardTypeFilter _filter = CardTypeFilter.Any)
        {
            return new TriggerSchedule(_trigger, _filter, _delay, _duration, _turns, _max);
        }

        private static bool StartTurn(TriggerSubscription _subscription)
        {
            _subscription.BeginOwnerTurn();
            bool _activates = _subscription.TryActivate(CardTrigger.OwnerTurnStart);
            _subscription.CompleteOwnerTurnStart();
            return _activates;
        }

        [Test]
        public void ThisTurnReactsToEveryMatchingCardUntilTheTurnEnds()
        {
            TriggerSubscription _subscription = new TriggerSubscription(Schedule(CardTrigger.OwnerPlaysCard, 0, _filter: CardTypeFilter.Attack), true);

            Assert.IsTrue(_subscription.TryActivateOnCardPlayed(CardType.Attack));
            Assert.IsFalse(_subscription.TryActivateOnCardPlayed(CardType.Skill));
            Assert.IsTrue(_subscription.TryActivateOnCardPlayed(CardType.Attack));
            _subscription.EndOwnerTurn();
            Assert.IsTrue(_subscription.IsOver);
            Assert.IsFalse(_subscription.TryActivateOnCardPlayed(CardType.Attack));
        }

        [Test]
        public void NextTurnOnceTriggersAtTheNextTurnStartThenIsOver()
        {
            TriggerSubscription _subscription = new TriggerSubscription(Schedule(CardTrigger.OwnerTurnStart, 1, _max: 1), true);

            _subscription.EndOwnerTurn();
            Assert.IsFalse(_subscription.IsOver);
            Assert.IsTrue(StartTurn(_subscription));
            Assert.IsTrue(_subscription.IsOver);
        }

        [Test]
        public void NextTurnListensOnlyDuringTheNextTurn()
        {
            TriggerSubscription _subscription = new TriggerSubscription(Schedule(CardTrigger.OwnerPlaysCard, 1), true);

            Assert.IsFalse(_subscription.TryActivateOnCardPlayed(CardType.Attack));
            _subscription.EndOwnerTurn();
            StartTurn(_subscription);
            Assert.IsTrue(_subscription.TryActivateOnCardPlayed(CardType.Attack));
            _subscription.EndOwnerTurn();
            Assert.IsTrue(_subscription.IsOver);
        }

        [Test]
        public void UntilNextTurnStartCoversTheEnemyTurn()
        {
            TriggerSubscription _subscription = new TriggerSubscription(Schedule(CardTrigger.UnitDeath, 0, TriggerDuration.UntilNextTurnStart), true);

            _subscription.EndOwnerTurn();
            Assert.IsTrue(_subscription.TryActivate(CardTrigger.UnitDeath));
            StartTurn(_subscription);
            Assert.IsTrue(_subscription.IsOver);
        }

        [Test]
        public void ThisTurnAddedDuringAnotherUnitTurnEndsBeforeTheOwnerTurn()
        {
            TriggerSubscription _subscription = new TriggerSubscription(Schedule(CardTrigger.OwnerTurnStart, 0), false);

            Assert.IsFalse(StartTurn(_subscription));
            Assert.IsTrue(_subscription.IsOver);
        }

        [Test]
        public void WholeCombatNeverEnds()
        {
            TriggerSubscription _subscription = new TriggerSubscription(TriggerSchedule.WholeCombat(CardTrigger.OwnerTurnStart, CardTypeFilter.Any), true);

            for (int _turn = 0; _turn < 20; _turn++)
            {
                Assert.IsTrue(StartTurn(_subscription));
                _subscription.EndOwnerTurn();
            }
        }

        [Test]
        public void ActivationsAreCountedOnlyWhenTheEventMatches()
        {
            TriggerSubscription _subscription = new TriggerSubscription(Schedule(CardTrigger.OwnerPlaysCard, 0, _max: 2, _filter: CardTypeFilter.Skill), true);

            Assert.IsFalse(_subscription.TryActivateOnCardPlayed(CardType.Attack));
            Assert.IsTrue(_subscription.TryActivateOnCardPlayed(CardType.Skill));
            Assert.IsFalse(_subscription.IsOver);
            Assert.IsTrue(_subscription.TryActivateOnCardPlayed(CardType.Skill));
            Assert.IsTrue(_subscription.IsOver);
        }

        [Test]
        public void TurnCountCountsTheTurnItStartsIn()
        {
            TriggerSubscription _subscription = new TriggerSubscription(Schedule(CardTrigger.OwnerTurnEnd, 1, _turns: 2), true);

            _subscription.EndOwnerTurn();
            StartTurn(_subscription);
            _subscription.EndOwnerTurn();
            Assert.IsFalse(_subscription.IsOver);
            StartTurn(_subscription);
            Assert.IsTrue(_subscription.TryActivate(CardTrigger.OwnerTurnEnd));
            _subscription.EndOwnerTurn();
            Assert.IsTrue(_subscription.IsOver);
        }

        [Test]
        public void PrefixesReadNaturally()
        {
            AssertPrefix("At the start of your turn, ", TriggerSchedule.WholeCombat(CardTrigger.OwnerTurnStart, CardTypeFilter.Any));
            AssertPrefix("At the end of your turn, ", TriggerSchedule.WholeCombat(CardTrigger.OwnerTurnEnd, CardTypeFilter.Any));
            AssertPrefix("When a unit dies, ", TriggerSchedule.WholeCombat(CardTrigger.UnitDeath, CardTypeFilter.Any));
            AssertPrefix("Whenever you play a Skill, ", TriggerSchedule.WholeCombat(CardTrigger.OwnerPlaysCard, CardTypeFilter.Skill));
            AssertPrefix("Whenever you play an Attack this turn, ", Schedule(CardTrigger.OwnerPlaysCard, 0, _filter: CardTypeFilter.Attack));
            AssertPrefix("Next turn, whenever you play a card, ", Schedule(CardTrigger.OwnerPlaysCard, 1));
            AssertPrefix("The first time you play an Attack this turn, ", Schedule(CardTrigger.OwnerPlaysCard, 0, _max: 1, _filter: CardTypeFilter.Attack));
            AssertPrefix("Next turn, ", Schedule(CardTrigger.OwnerTurnStart, 1));
            AssertPrefix("Next turn, ", Schedule(CardTrigger.OwnerTurnStart, 0, TriggerDuration.UntilNextTurnStart));
            AssertPrefix("In 2 turns, ", Schedule(CardTrigger.OwnerTurnStart, 2));
            AssertPrefix("At the start of your next 3 turns, ", Schedule(CardTrigger.OwnerTurnStart, 1, _turns: 3));
            AssertPrefix("At the end of this turn, ", Schedule(CardTrigger.OwnerTurnEnd, 0));
            AssertPrefix("At the end of your next turn, ", Schedule(CardTrigger.OwnerTurnEnd, 1));
            AssertPrefix("When a unit dies before your next turn, ", Schedule(CardTrigger.UnitDeath, 0, TriggerDuration.UntilNextTurnStart));
            AssertPrefix("Never, ", Schedule(CardTrigger.OwnerTurnStart, 0));
        }

        [Test]
        public void DelaysAndDurationsReadNaturally()
        {
            Assert.AreEqual(string.Empty, TriggerWording.GetDelayPrefix(0));
            Assert.AreEqual("Next turn, ", TriggerWording.GetDelayPrefix(1));
            Assert.AreEqual("In 2 turns, ", TriggerWording.GetDelayPrefix(2));
            Assert.AreEqual(" this turn", TriggerWording.GetDurationSuffix(Schedule(CardTrigger.UnitDeath, 0)));
            Assert.AreEqual(" for that turn", TriggerWording.GetDurationSuffix(Schedule(CardTrigger.UnitDeath, 1)));
            Assert.AreEqual(" for 3 turns", TriggerWording.GetDurationSuffix(Schedule(CardTrigger.UnitDeath, 0, _turns: 3)));
            Assert.AreEqual(string.Empty, TriggerWording.GetDurationSuffix(TriggerSchedule.WholeCombat(CardTrigger.UnitDeath, CardTypeFilter.Any)));
        }

        [Test]
        public void AnEffectWithoutASingleEventStillExpires()
        {
            TriggerSubscription _subscription = new TriggerSubscription(Schedule(CardTrigger.None, 0), true);

            AssertLine("This turn only.", _subscription);
            Assert.IsTrue(_subscription.TryCountActivation());
            _subscription.EndOwnerTurn();
            Assert.IsTrue(_subscription.IsOver);
            Assert.IsFalse(_subscription.TryCountActivation());
        }

        [Test]
        public void AnEffectWithoutASingleEventSurvivesTurnStarts()
        {
            TriggerSubscription _subscription = new TriggerSubscription(Schedule(CardTrigger.None, 1), true);

            _subscription.EndOwnerTurn();
            Assert.IsFalse(_subscription.TryCountActivation());
            StartTurn(_subscription);
            Assert.IsFalse(_subscription.IsOver);
            Assert.IsTrue(_subscription.TryCountActivation());
        }

        private static void AssertLine(string _expected, TriggerSubscription _subscription)
        {
            Assert.AreEqual(_expected, TriggerWording.GetRemainingLine(_subscription.RemainingSchedule));
        }

        [Test]
        public void ATurnStartEffectEndsAtItsLastTurnStart()
        {
            TriggerSubscription _subscription = new TriggerSubscription(Schedule(CardTrigger.OwnerTurnStart, 1, _turns: 2), true);

            _subscription.EndOwnerTurn();
            Assert.IsTrue(StartTurn(_subscription));
            Assert.IsFalse(_subscription.IsOver);
            _subscription.EndOwnerTurn();
            Assert.IsTrue(StartTurn(_subscription));
            Assert.IsTrue(_subscription.IsOver);
        }

        [Test]
        public void RemainingScheduleReadsAsWhatIsLeft()
        {
            TriggerSubscription _nextTurn = new TriggerSubscription(Schedule(CardTrigger.OwnerPlaysCard, 1), true);
            _nextTurn.EndOwnerTurn();
            AssertPrefix("Next turn, whenever you play a card, ", _nextTurn.RemainingSchedule);
            StartTurn(_nextTurn);
            AssertPrefix("Whenever you play a card this turn, ", _nextTurn.RemainingSchedule);

            TriggerSubscription _threeTurns = new TriggerSubscription(Schedule(CardTrigger.OwnerTurnStart, 1, _turns: 3), true);
            _threeTurns.EndOwnerTurn();
            StartTurn(_threeTurns);
            AssertPrefix("At the start of your next 2 turns, ", _threeTurns.RemainingSchedule);
            _threeTurns.EndOwnerTurn();
            AssertPrefix("At the start of your next 2 turns, ", _threeTurns.RemainingSchedule);
            StartTurn(_threeTurns);
            AssertPrefix("Next turn, ", _threeTurns.RemainingSchedule);

            TriggerSubscription _twice = new TriggerSubscription(Schedule(CardTrigger.OwnerPlaysCard, 0, _max: 2), true);
            _twice.TryActivateOnCardPlayed(CardType.Attack);
            AssertPrefix("The first time you play a card this turn, ", _twice.RemainingSchedule);

            TriggerSubscription _power = new TriggerSubscription(TriggerSchedule.WholeCombat(CardTrigger.OwnerTurnEnd, CardTypeFilter.Any), true);
            _power.EndOwnerTurn();
            AssertPrefix("At the end of your turn, ", _power.RemainingSchedule);
        }

        private static void AssertPrefix(string _expected, TriggerSchedule _schedule)
        {
            Assert.AreEqual(_expected, TriggerWording.GetPrefix(_schedule));
        }
    }
}
