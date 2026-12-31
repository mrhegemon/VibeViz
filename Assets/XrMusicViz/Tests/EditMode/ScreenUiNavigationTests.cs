using NUnit.Framework;
using XrMusicViz.App.Ui;
using XrMusicViz.Core;

namespace XrMusicViz.Tests
{
    public sealed class ScreenUiNavigationTests
    {
        [TestCase(0, 0, -1, 0, 0, 0)]
        [TestCase(0, 0, 0, -1, 0, 0)]
        [TestCase(1, 3, 1, 0, 1, 4)]
        [TestCase(2, 8, -1, 0, 2, 7)]
        [TestCase(2, 14, 0, 1, 3, 14)]
        [TestCase(3, 15, 0, 1, 3, 15)]
        [TestCase(3, 15, 1, 0, 3, 15)]
        public void ArrowsCrossPageBoundariesButStayInsidePattern(
            int lane, int step, int dx, int dy, int expectedLane, int expectedStep)
        {
            int cell = ScreenUi.MoveGridCell(lane, step, dx, dy);
            Assert.AreEqual(expectedLane, cell / BeatPattern.Steps);
            Assert.AreEqual(expectedStep, cell % BeatPattern.Steps);
        }

        [TestCase(null, true)]
        [TestCase("", true)]
        [TestCase("CROWN", true)]
        [TestCase("own b", true)]
        [TestCase("SpecTrum", true)]
        [TestCase("Waves", false)]
        public void SearchMatchesSceneAndCategory(string search, bool expected)
        {
            var scene = new UiVisual { Name = "Crown Bars", Category = VisualCategories.Spectrum };
            Assert.AreEqual(expected, ScreenUi.MatchesSearch(scene, search));
        }

        [Test]
        public void SearchToleratesAnUncategorizedScene()
        {
            var scene = new UiVisual { Name = "Aurora" };
            Assert.IsTrue(ScreenUi.MatchesSearch(scene, "RORA"));
            Assert.IsFalse(ScreenUi.MatchesSearch(scene, "Waves"));
        }
    }
}
