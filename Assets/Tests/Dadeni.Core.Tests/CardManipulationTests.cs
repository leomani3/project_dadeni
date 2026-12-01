using System;
using System.Collections.Generic;
using Deckbuilder.Cards;
using NUnit.Framework;
using Utils;

namespace Dadeni.Core.Tests
{
    [TestFixture]
    public class CardManipulationTests
    {
        private static CardSelectionRule Rule(CardPileType _pile, CardSelectionMode _mode, int _count = 1, CardTypeFilter _filter = CardTypeFilter.Any, CardCountMode _countMode = CardCountMode.Exactly, int _lookedAt = 0)
        {
            return new CardSelectionRule(_pile, _mode, _countMode, _count, _lookedAt, _filter);
        }

        private static string Move(CardSelectionRule _rule, CardDestination _destination)
        {
            return string.Format(CardWording.GetMoveFormat(_rule, _destination), _rule.Count, CardWording.GetNoun(_rule), _rule.LookedAtCount);
        }

        private static string Draw(int _count, CardTypeFilter _filter)
        {
            return string.Format(CardWording.GetDrawFormat(_filter, _count, false), _count, CardWording.GetNoun(_filter, _count));
        }

        [Test]
        public void DrawWording()
        {
            Assert.AreEqual("Draw 1 card", Draw(1, CardTypeFilter.Any));
            Assert.AreEqual("Draw 3 cards", Draw(3, CardTypeFilter.Any));
            Assert.AreEqual("Draw the next Skill card", Draw(1, CardTypeFilter.Skill));
            Assert.AreEqual("Draw the next 2 Attack cards", Draw(2, CardTypeFilter.Attack));
        }

        [Test]
        public void MoveWording()
        {
            Assert.AreEqual("Discard 1 card", Move(Rule(CardPileType.Hand, CardSelectionMode.PlayerChoice), CardDestination.DiscardPile));
            Assert.AreEqual("Discard 2 random cards", Move(Rule(CardPileType.Hand, CardSelectionMode.Random, 2), CardDestination.DiscardPile));
            Assert.AreEqual("Discard your hand", Move(Rule(CardPileType.Hand, CardSelectionMode.All), CardDestination.DiscardPile));
            Assert.AreEqual("Discard all Skill cards in your hand", Move(Rule(CardPileType.Hand, CardSelectionMode.All, 1, CardTypeFilter.Skill), CardDestination.DiscardPile));
            Assert.AreEqual("Draw 2 random cards from your discard pile", Move(Rule(CardPileType.DiscardPile, CardSelectionMode.Random, 2), CardDestination.Hand));
            Assert.AreEqual("Exhaust 1 card from your hand", Move(Rule(CardPileType.Hand, CardSelectionMode.PlayerChoice), CardDestination.ExhaustPile));
            Assert.AreEqual("Exhaust the top 2 cards of your draw pile", Move(Rule(CardPileType.DrawPile, CardSelectionMode.Top, 2), CardDestination.ExhaustPile));
            Assert.AreEqual("Put 1 card from your hand on top of your draw pile", Move(Rule(CardPileType.Hand, CardSelectionMode.PlayerChoice), CardDestination.TopOfDrawPile));
            Assert.AreEqual("Put 1 card from your exhaust pile into your hand", Move(Rule(CardPileType.ExhaustPile, CardSelectionMode.PlayerChoice), CardDestination.Hand));
            Assert.AreEqual("Shuffle your discard pile into your draw pile", Move(Rule(CardPileType.DiscardPile, CardSelectionMode.All), CardDestination.ShuffledIntoDrawPile));
            Assert.AreEqual("Shuffle your draw pile", Move(Rule(CardPileType.DrawPile, CardSelectionMode.All), CardDestination.ShuffledIntoDrawPile));
            Assert.AreEqual("Discard any number of cards", Move(Rule(CardPileType.Hand, CardSelectionMode.PlayerChoice, 1, CardTypeFilter.Any, CardCountMode.AnyNumber), CardDestination.DiscardPile));
            Assert.AreEqual("Look at the top 3 cards of your draw pile and discard up to 2 cards among them", Move(Rule(CardPileType.DrawPile, CardSelectionMode.PlayerChoice, 2, CardTypeFilter.Any, CardCountMode.UpTo, 3), CardDestination.DiscardPile));
        }

        [Test]
        public void OnlyRandomSelectionsSayRandom()
        {
            foreach (CardPileType _pile in Enum.GetValues(typeof(CardPileType)))
            {
                foreach (CardDestination _destination in Enum.GetValues(typeof(CardDestination)))
                {
                    foreach (CardSelectionMode _mode in Enum.GetValues(typeof(CardSelectionMode)))
                        Assert.AreEqual(_mode == CardSelectionMode.Random, Move(Rule(_pile, _mode), _destination).Contains("random"), $"{_pile} {_mode} {_destination}");
                }
            }
        }

        [Test]
        public void TypeFilterMatchesOnlyItsType()
        {
            foreach (CardType _type in Enum.GetValues(typeof(CardType)))
            {
                Assert.IsTrue(CardSelectionRule.Matches(CardTypeFilter.Any, _type));
                Assert.AreEqual(_type == CardType.Skill, CardSelectionRule.Matches(CardTypeFilter.Skill, _type));
            }
        }

        [Test]
        public void OrderedPicksTakeTheRequestedEnd()
        {
            List<int> _cards = new List<int> { 1, 2, 3, 4 };

            Assert.AreEqual(new List<int> { 1, 2 }, Rule(CardPileType.DrawPile, CardSelectionMode.Top, 2).PickWithoutPlayer(_cards, null));
            Assert.AreEqual(new List<int> { 4, 3 }, Rule(CardPileType.DrawPile, CardSelectionMode.Bottom, 2).PickWithoutPlayer(_cards, null));
            Assert.AreEqual(_cards, Rule(CardPileType.DrawPile, CardSelectionMode.All).PickWithoutPlayer(_cards, null));
            Assert.AreEqual(4, Rule(CardPileType.DrawPile, CardSelectionMode.Top, 9).PickWithoutPlayer(_cards, null).Count);
        }

        [Test]
        public void RandomPicksAreSeededUniqueAndLeaveThePileUntouched()
        {
            List<int> _cards = new List<int> { 1, 2, 3, 4 };
            CardSelectionRule _random = Rule(CardPileType.Hand, CardSelectionMode.Random, 3);
            List<int> _first = _random.PickWithoutPlayer(_cards, new RandomStream(5));

            Assert.AreEqual(_first, _random.PickWithoutPlayer(_cards, new RandomStream(5)));
            Assert.AreEqual(3, new HashSet<int>(_first).Count);
            Assert.AreEqual(new List<int> { 1, 2, 3, 4 }, _cards);
        }

        [Test]
        public void ExactSingleChoiceSwapsThePick()
        {
            CardChoice<int> _choice = new CardChoice<int>(new[] { 1, 2, 3 }, new[] { 1, 2 }, CardCountMode.Exactly, 1);

            Assert.IsFalse(_choice.TryConfirm());
            _choice.Toggle(3);
            Assert.AreEqual(0, _choice.Picks.Count);
            _choice.Toggle(1);
            _choice.Toggle(2);
            Assert.AreEqual(new List<int> { 2 }, new List<int>(_choice.Picks));
            Assert.IsTrue(_choice.TryConfirm());
            _choice.Toggle(1);
            Assert.AreEqual(new List<int> { 2 }, new List<int>(_choice.Picks));
        }

        [Test]
        public void MultipleChoiceRefusesExtraPicks()
        {
            CardChoice<int> _choice = new CardChoice<int>(new[] { 1, 2, 3 }, new[] { 1, 2, 3 }, CardCountMode.Exactly, 2);

            _choice.Toggle(1);
            Assert.IsFalse(_choice.CanConfirm);
            _choice.Toggle(2);
            _choice.Toggle(3);
            Assert.AreEqual(new List<int> { 1, 2 }, new List<int>(_choice.Picks));
            _choice.Toggle(1);
            Assert.AreEqual(new List<int> { 2 }, new List<int>(_choice.Picks));
        }

        [Test]
        public void ChoiceIsForcedOnlyWhenNothingIsLeftToDecide()
        {
            Assert.IsTrue(new CardChoice<int>(new[] { 1 }, new[] { 1 }, CardCountMode.Exactly, 2).IsForced);
            Assert.IsTrue(new CardChoice<int>(new int[0], new int[0], CardCountMode.UpTo, 2).IsForced);
            Assert.IsFalse(new CardChoice<int>(new[] { 1, 2 }, new[] { 1, 2 }, CardCountMode.Exactly, 1).IsForced);
            Assert.IsFalse(new CardChoice<int>(new[] { 1 }, new[] { 1 }, CardCountMode.UpTo, 1).IsForced);
            Assert.IsTrue(new CardChoice<int>(new[] { 1 }, new[] { 1 }, CardCountMode.UpTo, 1).TryConfirm());
        }

        [Test]
        public void CostChangesApplyInOrderNeverGoNegativeAndExpire()
        {
            CardCostModifiers _modifiers = new CardCostModifiers();

            _modifiers.Add(CardCostChange.Reduce, 5, CardChangeDuration.ThisCombat);
            Assert.AreEqual(0, _modifiers.Apply(2));
            _modifiers.Add(CardCostChange.Increase, 1, CardChangeDuration.ThisTurn);
            Assert.AreEqual(1, _modifiers.Apply(2));
            _modifiers.Add(CardCostChange.SetTo, 3, CardChangeDuration.UntilPlayed);
            Assert.AreEqual(3, _modifiers.Apply(2));
            Assert.IsTrue(_modifiers.RemoveAllLasting(CardChangeDuration.UntilPlayed));
            Assert.IsTrue(_modifiers.RemoveAllLasting(CardChangeDuration.ThisTurn));
            Assert.IsFalse(_modifiers.RemoveAllLasting(CardChangeDuration.ThisTurn));
            Assert.AreEqual(0, _modifiers.Apply(2));
        }
    }
}
