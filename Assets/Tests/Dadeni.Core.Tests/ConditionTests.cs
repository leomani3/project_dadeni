using Deckbuilder.Cards;
using NUnit.Framework;

namespace Dadeni.Core.Tests
{
    [TestFixture]
    public class ConditionTests
    {
        [Test]
        public void ComparisonsIncludeTheThreshold()
        {
            Assert.IsTrue(NumberComparison.AtLeast.IsMet(3f, 3f));
            Assert.IsFalse(NumberComparison.AtLeast.IsMet(2f, 3f));
            Assert.IsTrue(NumberComparison.AtMost.IsMet(3f, 3f));
            Assert.IsFalse(NumberComparison.AtMost.IsMet(4f, 3f));
            Assert.IsTrue(NumberComparison.Exactly.IsMet(0f, 0f));
            Assert.IsFalse(NumberComparison.Exactly.IsMet(1f, 0f));
        }

        [Test]
        public void AmountsAreWordedForTheirSubject()
        {
            Assert.AreEqual("If you have no block, ", ConditionWording.GetPrefix(ConditionWording.GetAmountClause(ConditionSubject.Caster, "block", NumberComparison.Exactly, 0)));
            Assert.AreEqual("the target has Vulnerable", ConditionWording.GetAmountClause(ConditionSubject.Target, "Vulnerable", NumberComparison.AtLeast, 1));
            Assert.AreEqual("you have at most 2 Arrows", ConditionWording.GetAmountClause(ConditionSubject.Caster, "Arrows", NumberComparison.AtMost, 2));
        }

        [Test]
        public void HealthIsWordedAsAShareOfTheMax()
        {
            Assert.AreEqual("the target is at or below 50% health", ConditionWording.GetHealthClause(ConditionSubject.Target, NumberComparison.AtMost, 50));
            Assert.AreEqual("you are at full health", ConditionWording.GetHealthClause(ConditionSubject.Caster, NumberComparison.AtLeast, 100));
        }

        [Test]
        public void PilesAndPlayedCardsAreWordedWithTheirTypeFilter()
        {
            Assert.AreEqual("your draw pile is empty", ConditionWording.GetPileClause(CardPileType.DrawPile, CardTypeFilter.Any, NumberComparison.Exactly, 0));
            Assert.AreEqual("your hand has no Attack cards", ConditionWording.GetPileClause(CardPileType.Hand, CardTypeFilter.Attack, NumberComparison.Exactly, 0));
            Assert.AreEqual("your hand has at least 1 Skill card", ConditionWording.GetPileClause(CardPileType.Hand, CardTypeFilter.Skill, NumberComparison.AtLeast, 1));
            Assert.AreEqual("you have already played at most 2 cards this turn", ConditionWording.GetPlayedClause(CardTypeFilter.Any, NumberComparison.AtMost, 2));
            Assert.AreEqual("you have not played any Attack cards yet this turn", ConditionWording.GetPlayedClause(CardTypeFilter.Attack, NumberComparison.Exactly, 0));
        }
    }
}
