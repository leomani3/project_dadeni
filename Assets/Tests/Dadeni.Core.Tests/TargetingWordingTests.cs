using Deckbuilder.Cards;
using Deckbuilder.Grid;
using NUnit.Framework;

namespace Deckbuilder.Tests
{
    public class TargetingWordingTests
    {
        [Test]
        public void RangeCollapsesWhenBothEndsMatch()
        {
            Assert.AreEqual("1", TargetingWording.GetRange(1, 1));
            Assert.AreEqual("2-6", TargetingWording.GetRange(2, 6));
        }

        [Test]
        public void RangeSentenceLeavesLinearAndIgnoredSightToTheirOwnPlates()
        {
            Assert.AreEqual("Targets a cell 2 to 6 away. Needs line of sight.", TargetingWording.GetRangeSentence(GridShape.Diamond, 2, 6, true));
            Assert.AreEqual("Targets a cell 1 to 4 away.", TargetingWording.GetRangeSentence(GridShape.Cross, 1, 4, false));
            Assert.AreEqual("Targets a cell 1 away, in a square.", TargetingWording.GetRangeSentence(GridShape.Square, 1, 1, false));
        }

        [Test]
        public void EffectSentenceDescribesAreaAndHole()
        {
            Assert.AreEqual("Hits a square reaching 1 cell away.", TargetingWording.GetEffectSentence(GridShape.Square, 0, 1));
            Assert.AreEqual("Hits every cell up to 2 away, except the center.", TargetingWording.GetEffectSentence(GridShape.Diamond, 1, 2));
            Assert.AreEqual("Hits a cross reaching 1 cell away.", TargetingWording.GetEffectSentence(GridShape.Cross, 0, 1));
        }
    }
}
