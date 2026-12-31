using System.Numerics;
using Golden.Core.Collection;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;

namespace Golden.Core.Tests.Hair
{
    /// <summary>docs/specs/14-furniture.md section 8: a DRAPE zone never blocks and is collected like a pile.</summary>
    public sealed class DrapeZoneTests
    {
        private readonly ZoneId _drape = new ZoneId("drape");
        private readonly ZoneId _pile = new ZoneId("pile");
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        [SetUp]
        public void Create()
        {
            var game = TestDefinitions.Game();
            var level = game.Level with
            {
                Zones = TestDefinitions.Zones(TestDefinitions.Zone("drape", 100, shape: HairZoneShape.DRAPE), TestDefinitions.Zone("pile", 100, x: 5)),
            };
            _session = TestDefinitions.Session(game with { Level = level });
            _events = new EventRecorder(_session.Events).Track<ZoneBlocked>().Track<ZoneUnblocked>().Track<ZoneCleaned>().Track<OverallCleanlinessChanged>();
        }

        [Test]
        public void DrapeIsAppendedAfterCarpet()
        {
            Assert.AreEqual(2, (int)HairZoneShape.DRAPE);
        }

        [Test]
        public void NeverBlocksAtFullOrEmpty()
        {
            Assert.IsFalse(_session.Hair.IsBlocking(_drape));
            Assert.IsTrue(_session.Hair.IsBlocking(_pile));
            _session.Hair.DevClear(_drape);
            Assert.IsFalse(_session.Hair.IsBlocking(_drape));
        }

        [Test]
        public void ClearingAndRefillingPublishNoBlockingEvents()
        {
            _session.Hair.Remove(_drape, 95);
            _session.Hair.DevClear(_drape);
            _session.Hair.DevRefillAll();
            CollectionAssert.IsEmpty(_events.Of<ZoneBlocked>());
            CollectionAssert.IsEmpty(_events.Of<ZoneUnblocked>());
            Assert.AreEqual(1, _events.Of<ZoneCleaned>().Count);
        }

        [Test]
        public void IsCollectedAndCountsTowardCleanlinessLikeAPile()
        {
            var result = _session.Collection.Collect(new CollectionRequest(RequestKind.USE, 0, _drape, 1.0, Vector3.Zero));
            Assert.AreEqual(CollectionOutcome.COLLECTED, result.Outcome);
            Assert.AreEqual(2, result.CollectedHair);
            Assert.AreEqual(98, _session.Hair.Remaining(_drape));
            Assert.AreEqual(2, _session.Container.ContentsHair);

            _session.Hair.DevClear(_drape);
            Assert.AreEqual(1, _session.Hair.ZoneCleanliness(_drape));
            Assert.AreEqual(0.5, _session.Hair.RoomCleanliness(new RoomId("room-a")), 1e-12);
            Assert.AreEqual(0.5, _session.Hair.OverallCleanliness, 1e-12);
        }

        [Test]
        public void IsFoundBySpatialQueriesLikeAPile()
        {
            var found = new System.Collections.Generic.List<ZoneId>();
            _session.Hair.ZonesIntersecting(Vector3.Zero, 0.5, found);
            CollectionAssert.AreEqual(new[] { _drape }, found);
        }
    }
}
