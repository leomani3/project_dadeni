using System.Collections.Generic;
using System.Linq;
using Deckbuilder.Text;
using NUnit.Framework;

namespace Dadeni.Core.Tests
{
    [TestFixture]
    public class AccentWordMatcherTests
    {
        private static readonly string[][] Words =
        {
            new[] { "Vulnerable" },
            new[] { "Arrow", "Arrows" },
            new[] { "Action Points", "AP" },
            new[] { "Action" },
            new[] { "Weak", "" }
        };

        [TestCase("Apply 2 Vulnerable.", "0:Vulnerable")]
        [TestCase("VULNERABLE, vulnerable", "0:VULNERABLE 0:vulnerable")]
        [TestCase("Gain 1 Arrow or 2 Arrows", "1:Arrow 1:Arrows")]
        [TestCase("Gain Action Points, not Action", "2:Action Points 3:Action")]
        [TestCase("Weakness, tweak, Weak_, Weak2", "")]
        [TestCase("Map AP", "2:AP")]
        [TestCase("Wea", "")]
        [TestCase("<b>Weak</b>", "4:Weak")]
        [TestCase("<link=\"Weak\">a</link>", "")]
        [TestCase("<color=#FFFFFF>2</color> Weak", "4:Weak")]
        [TestCase("<color=#FFFFFF>2 Weak</color>", "4:Weak!")]
        [TestCase("<#FF0000>Weak</color> Weak", "4:Weak! 4:Weak")]
        [TestCase("<color=red><color=blue>a</color>Weak</color>", "4:Weak!")]
        [TestCase("<noparse>Weak</noparse> Weak", "4:Weak")]
        [TestCase("<noparse>Weak", "")]
        [TestCase("Add <card>Weak+</card>, Weak", "-1:Weak+ 4:Weak")]
        [TestCase("<color=red><card>Weak</card></color>", "-1:Weak!")]
        [TestCase("<card>Weak", "4:Weak")]
        [TestCase("Gain <icon>Arrows</icon> <icon>Arrows</icon>", "1:Arrows# 1:Arrows#")]
        [TestCase("<color=red><icon>Arrows</icon></color> Arrows", "1:Arrows!# 1:Arrows")]
        [TestCase("<icon>Unknown</icon>", "")]
        [TestCase("<icon>", "")]
        [TestCase("if 1 < 2 Weak > 1", "4:Weak")]
        [TestCase("Weak\nWeak", "4:Weak 4:Weak")]
        [TestCase("", "")]
        public void FindsExpectedWords(string _text, string _expected)
        {
            List<AccentWordMatch> _matches = new List<AccentWordMatch>();
            new AccentWordMatcher(Words).FindMatches(_text, _matches);

            Assert.AreEqual(_expected, string.Join(" ", _matches.Select(_match =>
                $"{_match.WordIndex}:{AccentWordMatcher.GetMatchedText(_text, _match)}{(_match.HasExplicitColor ? "!" : string.Empty)}{(_match.IsIconOnly ? "#" : string.Empty)}")));
        }
    }
}
