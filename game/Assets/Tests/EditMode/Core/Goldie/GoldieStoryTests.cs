using System;
using System.Numerics;
using Golden.Core.Goldie;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Tests.Boss;
using Golden.Core.Tests.Support;
using NUnit.Framework;

namespace Golden.Core.Tests.Goldie
{
    /// <summary>docs/specs/20-goldie-story.md: her spots by the player's room, her mood by the house's cleanliness, and her leaving at the gate.</summary>
    public sealed class GoldieStoryTests
    {
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        private static RoomId Great => new RoomId("great-room");

        private static RoomId Kitchen => new RoomId("kitchen");

        private static RoomId Garage => new RoomId("garage");

        private static RoomId Hall => new RoomId("hall");

        private static GoldieSpotDefinition[] Spots => new[]
        {
            new GoldieSpotDefinition("great", Great, Vector3.Zero, 135, GoldieSpotPose.STAND, true, new[] { new RoomId("entry") }),
            new GoldieSpotDefinition("cellar", Kitchen, new Vector3(1, 0, 2), 180, GoldieSpotPose.PRESS_GLASS, false),
            new GoldieSpotDefinition("garage", Garage, new Vector3(3, 2, 1), 0, GoldieSpotPose.HANG_PEEK, false),
        };

        [SetUp]
        public void Create()
        {
            _session = BossFixture.NewSession();
            _events = new EventRecorder(_session.Events).Track<GoldieSpotChanged>();
        }

        [Test]
        public void ASessionBeginsAtTheStartSpotOrTheFirst()
        {
            Assert.IsNull(_session.Goldie.Current, "no spots, no Goldie");
            _session.Goldie.SetSpots(Spots);
            Assert.AreEqual("great", _session.Goldie.Current!.Id);
            Assert.AreEqual(3, _session.Goldie.Spots.Count);
            _session.Goldie.SetSpots(new[] { Spots[1], Spots[2] });
            Assert.AreEqual("cellar", _session.Goldie.Current!.Id, "with no start spot she is at the first");
            Assert.AreEqual(new[] { "great", "cellar" }, _events.Of<GoldieSpotChanged>().ConvertAll(e => e.Spot));
        }

        [Test]
        public void EnteringARoomWithASpotMovesHerThereAndARoomWithoutOneKeepsHer()
        {
            _session.Goldie.SetSpots(Spots);
            _session.Goldie.EnterRoom(Kitchen);
            Assert.AreEqual("cellar", _session.Goldie.Current!.Id);
            _session.Goldie.EnterRoom(Hall);
            Assert.AreEqual("cellar", _session.Goldie.Current!.Id, "a room without a spot keeps her where she was");
            _session.Goldie.EnterRoom(null);
            Assert.AreEqual("cellar", _session.Goldie.Current!.Id, "outside every room she stays");
            _session.Goldie.EnterRoom(Garage);
            _session.Goldie.EnterRoom(Garage);
            Assert.AreEqual(GoldieSpotPose.HANG_PEEK, _session.Goldie.Current!.Pose);
            Assert.AreEqual(new[] { "great", "cellar", "garage" }, _events.Of<GoldieSpotChanged>().ConvertAll(e => e.Spot), "one event per move");
        }

        [Test]
        public void ASpotCanCoverMoreThanOneRoom()
        {
            _session.Goldie.SetSpots(Spots);
            _session.Goldie.EnterRoom(Kitchen);
            _session.Goldie.EnterRoom(new RoomId("entry"));
            Assert.AreEqual("great", _session.Goldie.Current!.Id, "the entry shows her at the Great Room's spot");
            Assert.IsTrue(Spots[0].Covers(Great));
            Assert.IsFalse(Spots[1].Covers(Great));
        }

        [Test]
        public void HerMoodFollowsTheHousesCleanliness()
        {
            Assert.AreEqual(GoldieMood.PLAYFUL, GoldieStory.MoodAt(0));
            Assert.AreEqual(GoldieMood.PLAYFUL, GoldieStory.MoodAt(0.29));
            Assert.AreEqual(GoldieMood.CURIOUS, GoldieStory.MoodAt(GoldieStory.CuriousAt));
            Assert.AreEqual(GoldieMood.CURIOUS, GoldieStory.MoodAt(0.59));
            Assert.AreEqual(GoldieMood.IMPATIENT, GoldieStory.MoodAt(GoldieStory.ImpatientAt));
            Assert.AreEqual(GoldieMood.PLAYFUL, _session.Goldie.Mood);
            _session.Hair.DevClear(new ZoneId("zone-a"));
            _session.Hair.DevClear(new ZoneId("zone-b"));
            Assert.AreEqual(GoldieMood.IMPATIENT, _session.Goldie.Mood, "75% clean");
        }

        [Test]
        public void AtTheGateSheLeavesTheHouseForHerBarn()
        {
            _session.Goldie.SetSpots(Spots);
            foreach (var zone in new[] { "zone-a", "zone-b", "zone-c" })
            {
                _session.Hair.DevClear(new ZoneId(zone));
            }

            _session.Goldie.EnterRoom(Kitchen);
            Assert.IsNull(_session.Goldie.Current, "seen in the house past the gate");
            Assert.AreEqual(string.Empty, _events.Of<GoldieSpotChanged>()[^1].Spot);
        }

        [Test]
        public void WithNoHairInTheLevelSheNeverLeaves()
        {
            var level = _session.Definition.Level with { Zones = new Golden.Core.Definitions.Catalog<ZoneId, Golden.Core.Hair.HairZoneDefinition>(System.Array.Empty<Golden.Core.Hair.HairZoneDefinition>(), z => z.Id) };
            var session = BossFixture.NewSession(_session.Definition with { Level = level });
            session.Goldie.SetSpots(Spots);
            session.Goldie.EnterRoom(Kitchen);
            Assert.AreEqual("cellar", session.Goldie.Current!.Id);
        }

        [Test]
        public void SpotsMustBeGivenAndUnique()
        {
            Assert.Throws<ArgumentNullException>(() => _session.Goldie.SetSpots(null!));
            Assert.Throws<ArgumentException>(() => _session.Goldie.SetSpots(new[] { Spots[0], Spots[0] }));
        }
    }
}
