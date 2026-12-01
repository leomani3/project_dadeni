using Deckbuilder.Cards;
using NUnit.Framework;

namespace Dadeni.Core.Tests
{
    [TestFixture]
    public class NumberModifiersTests
    {
        [Test]
        public void NothingChangesTheNumberByDefault()
        {
            Assert.AreEqual(7f, new NumberModifiers().Apply(7f));
        }

        [Test]
        public void AdditionsApplyBeforePercentsWhateverTheOrderTheyAreGivenIn()
        {
            NumberModifiers _modifiers = new NumberModifiers();
            _modifiers.AddPercent(-25f);
            _modifiers.Add(4f);

            Assert.AreEqual(6f, _modifiers.Apply(4f));
        }

        [Test]
        public void PercentsMultiplyEachOther()
        {
            NumberModifiers _modifiers = new NumberModifiers();
            _modifiers.AddPercent(-25f);
            _modifiers.AddPercent(100f);

            Assert.AreEqual(15f, _modifiers.Apply(10f));
        }

        [Test]
        public void ResultsAreNotRounded()
        {
            NumberModifiers _modifiers = new NumberModifiers();
            _modifiers.AddPercent(-25f);

            Assert.AreEqual(3.75f, _modifiers.Apply(5f));
        }
    }
}
