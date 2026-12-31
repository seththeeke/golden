using System.Numerics;
using Golden.Core.Collection;
using Golden.Core.Equipment;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;
using static Golden.Core.Tests.Collection.CollectionFixture;

namespace Golden.Core.Tests.Collection
{
    /// <summary>docs/specs/05-collection-and-equipment.md rule 3.7: Mjolnir clears a whole zone in one use and discards its hair.</summary>
    public sealed class MjolnirCollectionTests
    {
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        private static EquipmentId MjolnirId => new EquipmentId("mjolnir");

        private static ZoneId Pile => new ZoneId("pile");

        private static ZoneId Other => new ZoneId("other");

        private static GameSession DevSession(params EquipmentDefinition[] extraTools)
        {
            var game = TestDefinitions.DevGame();
            if (extraTools.Length > 0)
            {
                var tools = new System.Collections.Generic.List<EquipmentDefinition>(game.Equipment.Items);
                tools.AddRange(extraTools);
                game = game with { Equipment = TestDefinitions.Equipment(tools.ToArray()) };
            }

            var level = game.Level with { Zones = TestDefinitions.Zones(TestDefinitions.Zone("pile", 120), TestDefinitions.Zone("other", 50, 1.5, 0)) };
            return TestDefinitions.Session(game with { Level = level });
        }

        [SetUp]
        public void Create()
        {
            _session = DevSession();
            _session.Loadout.Grant(MjolnirId);
            _events = new EventRecorder(_session.Events).Track<ToolActivated>().Track<ToolUsed>().Track<ZoneCleaned>().Track<CollectionDenied>();
        }

        [Test]
        public void OneUseClearsTheWholePileAndDiscardsTheHair()
        {
            var result = _session.Collection.Collect(Use("pile", 5.5));
            Assert.AreEqual(CollectionOutcome.COLLECTED, result.Outcome);
            Assert.AreEqual(120, result.CollectedHair);
            Assert.AreEqual(0, _session.Hair.Remaining(Pile));
            Assert.AreEqual(50, _session.Hair.Remaining(Other));
            Assert.AreEqual(0, _session.Container.ContentsHair);
            Assert.AreEqual(0, _session.State.Lifetime.HairCollected);
            Assert.AreEqual(0, _session.Collection.CooldownRemainingSeconds);
            CollectionAssert.AreEqual(new[] { Pile }, _session.Collection.LastTouchedZones);
            CollectionAssert.AreEqual(
                new object[] { new ToolActivated(MjolnirId), new ZoneCleaned(Pile, new RoomId("room-a")), new ToolUsed(MjolnirId, 120) },
                _events.Recorded);
        }

        [Test]
        public void AFullContainerDoesNotStopIt()
        {
            _session.Container.DevFill();
            var full = _session.Container.ContentsHair;
            Assert.AreEqual(CollectionOutcome.COLLECTED, _session.Collection.Collect(Use("pile")).Outcome);
            Assert.AreEqual(0, _session.Hair.Remaining(Pile));
            Assert.AreEqual(full, _session.Container.ContentsHair);
            CollectionAssert.IsEmpty(_events.Of<CollectionDenied>());
        }

        [Test]
        public void BackToBackUsesNeverCoolDown()
        {
            Assert.AreEqual(CollectionOutcome.COLLECTED, _session.Collection.Collect(Use("pile")).Outcome);
            Assert.AreEqual(CollectionOutcome.COLLECTED, _session.Collection.Collect(Use("other")).Outcome);
            Assert.AreEqual(0, _session.Hair.Remaining(Other));
            Assert.AreEqual(0, _session.Collection.CooldownFraction);
        }

        [Test]
        public void ItNeedsATargetWithHairWithinReach()
        {
            Assert.AreEqual(CollectionOutcome.NO_TARGET, _session.Collection.Collect(UseNothing()).Outcome);
            Assert.AreEqual(CollectionOutcome.OUT_OF_RANGE, _session.Collection.Collect(Use("pile", 6.1)).Outcome);
            Assert.AreEqual(120, _session.Hair.Remaining(Pile));
            _session.Collection.Collect(Use("pile"));
            Assert.AreEqual(CollectionOutcome.NO_TARGET, _session.Collection.Collect(Use("pile")).Outcome);
        }

        [Test]
        public void PausedItDoesNothing()
        {
            _session.Paused = true;
            Assert.AreEqual(CollectionOutcome.PAUSED, _session.Collection.Collect(Use("pile")).Outcome);
            Assert.AreEqual(120, _session.Hair.Remaining(Pile));
        }

        [Test]
        public void AHoldFrameThrowsBecauseItIsAClickTool()
        {
            Assert.Throws<System.ArgumentException>(() => _session.Collection.Collect(Hold("pile", 0.1)));
        }

        [Test]
        public void AnAreaClearingToolClearsEveryZoneInItsSphere()
        {
            var storm = TestDefinitions.Mjolnir() with { Id = new EquipmentId("storm"), Tier = 7, Targeting = Targeting.AREA, BaseRadiusMeters = 1 };
            var session = DevSession(storm);
            session.Loadout.Grant(storm.Id);
            var result = session.Collection.Collect(AreaUse(new Vector3(0.75f, 0, 0)));
            Assert.AreEqual(CollectionOutcome.COLLECTED, result.Outcome);
            Assert.AreEqual(170, result.CollectedHair);
            Assert.AreEqual(0, session.Hair.Remaining(Pile));
            Assert.AreEqual(0, session.Hair.Remaining(Other));
            Assert.AreEqual(0, session.Container.ContentsHair);
            CollectionAssert.AreEquivalent(new[] { Pile, Other }, session.Collection.LastTouchedZones);
        }

        [Test]
        public void OtherToolsStillFillTheContainer()
        {
            _session.Loadout.Equip(new EquipmentId("tweezers"));
            Assert.AreEqual(2, _session.Collection.Collect(Use("pile")).CollectedHair);
            Assert.AreEqual(2, _session.Container.ContentsHair);
        }
    }
}
