using System;
using Golden.Core.Equipment;
using Golden.Core.Ids;
using Golden.Runtime.Text;
using NUnit.Framework;

namespace Golden.Runtime.Tests.Hud
{
    /// <summary>The strings of docs/specs/10-hud-and-devtools.md section 4.1, 06-container.md rule 10 and 07-economy-and-disposal.md rule 3.4.1.</summary>
    public sealed class GameTextTests
    {
        private static EquipmentDefinition Tool(string name, Targeting targeting, Activation activation) =>
            new EquipmentDefinition(new EquipmentId("test-tool"), name, "A test tool.", 1, targeting, activation, 1.0, 0.0, 2.0, 0.0, 0.25);

        [TestCase(0.0, "Clean 0%")]
        [TestCase(0.29, "Clean 29%")]
        [TestCase(0.5084, "Clean 50%")]
        [TestCase(0.999, "Clean 99%")]
        [TestCase(1.0, "Clean 100%")]
        public void CleanlinessIsTheWholePercentRoundedDown(double overall, string expected)
        {
            Assert.AreEqual(expected, GameText.Cleanliness(overall));
        }

        [TestCase(0.0, 100.0, "Small Bag  0 / 100")]
        [TestCase(99.9, 100.0, "Small Bag  99 / 100")]
        [TestCase(100.0, 100.0, "Small Bag  100 / 100")]
        [TestCase(3.0, 12.5, "Small Bag  3 / 12.5")]
        public void ContainerLabelFloorsContentsAndPrintsCapacity(double contents, double capacity, string expected)
        {
            Assert.AreEqual(expected, GameText.ContainerLabel("Small Bag", contents, capacity));
        }

        [Test]
        public void EquipmentLabelNamesTargetingAndActivation()
        {
            Assert.AreEqual("Tweezers  Targeted, Click", GameText.EquipmentLabel(Tool("Tweezers", Targeting.TARGETED, Activation.CLICK)));
            Assert.AreEqual("Backpack Vacuum  Area, Hold", GameText.EquipmentLabel(Tool("Backpack Vacuum", Targeting.AREA, Activation.HOLD)));
        }

        [Test]
        public void EquipmentLabelRejectsNullAndUnknownModes()
        {
            Assert.Throws<ArgumentNullException>(() => GameText.EquipmentLabel(null!));
            Assert.Throws<ArgumentOutOfRangeException>(() => GameText.EquipmentLabel(Tool("X", (Targeting)99, Activation.CLICK)));
            Assert.Throws<ArgumentOutOfRangeException>(() => GameText.EquipmentLabel(Tool("X", Targeting.AREA, (Activation)99)));
        }

        [TestCase(0.75, "Container 75% full.")]
        [TestCase(0.5, "Container 50% full.")]
        [TestCase(0.90, "Container almost full.")]
        [TestCase((double)0.9f, "Container almost full.")]
        [TestCase(0.95, "Container almost full.")]
        [TestCase(1.0, "Container full. Empty it at the bin.")]
        [TestCase((double)1.0f, "Container full. Empty it at the bin.")]
        public void ContainerWarningByThreshold(double threshold, string expected)
        {
            Assert.AreEqual(expected, GameText.ContainerWarning(threshold));
        }

        [Test]
        public void FixedStrings()
        {
            Assert.AreEqual("Container full. Empty it at the bin.", GameText.ContainerFull);
            Assert.AreEqual("Container is empty", GameText.ContainerEmpty);
            Assert.AreEqual("E  Deposit hair (42)", GameText.InteractPrompt(GameText.DepositPrompt(42.9)));
        }
    }
}
