using Golden.Core.Finds;
using Golden.Core.Ids;
using Golden.Core.Tests.Support;
using NUnit.Framework;
using static Golden.Core.Tests.Finds.FindFixture;

namespace Golden.Core.Tests.Finds
{
    /// <summary>docs/specs/32-hair-finds.md rule 3.2.</summary>
    public sealed class FirstCoinTests
    {
        private static ZoneId ZoneA => new ZoneId("zone-a");

        [Test]
        public void ANewGamePopsOneCoinAtThirtyHairAndNeverAgain()
        {
            var session = NewSession(new ScriptedRandom());
            var events = new EventRecorder(session.Events).Track<FindSpawned>();
            Assert.IsFalse(session.State.Finds.FirstCoinGiven);
            session.Finds.Progress(ZoneA, 29.5);
            CollectionAssert.IsEmpty(events.Of<FindSpawned>());
            session.Finds.Progress(ZoneA, 0.5);
            Assert.AreEqual(1, events.Of<FindSpawned>().Count);
            Assert.AreEqual(FindKind.COIN, events.Of<FindSpawned>()[0].Find.Kind);
            Assert.AreEqual(ZoneA, events.Of<FindSpawned>()[0].Find.ZoneId);
            Assert.IsTrue(session.State.Finds.FirstCoinGiven);
            session.Finds.Progress(ZoneA, 30);
            Assert.AreEqual(1, events.Of<FindSpawned>().Count, "no second first coin, and the roll at 50 hair gave nothing");
        }

        [Test]
        public void TheFirstCoinAndARollInTheSameCallBothSpawn()
        {
            var session = NewSession(new ScriptedRandom(0.001));
            session.Finds.Progress(ZoneA, 50);
            CollectionAssert.AreEqual(new[] { FindKind.COIN, FindKind.BUNDLE }, new[] { session.Finds.Pending[0].Kind, session.Finds.Pending[1].Kind });
        }

        [Test]
        public void TheFirstCoinCountsHairSeparatelyFromTheRolls()
        {
            var random = new ScriptedRandom();
            var session = NewSession(random);
            session.Finds.Progress(ZoneA, 40);
            Assert.AreEqual(40, session.State.Finds.ProgressHair);
            Assert.AreEqual(40, session.State.Finds.FirstCoinProgressHair);
            Assert.AreEqual(0, random.Rolls);
        }
    }
}
