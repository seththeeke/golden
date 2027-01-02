using System.Collections;
using System.Linq;
using Golden.Core.Finds;
using Golden.Core.Ids;
using Golden.Presentation.Finds;
using Golden.Runtime.Finds;
using Golden.Runtime.Hair;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Finds
{
    /// <summary>docs/specs/31-hair-finds.md rules 3.4 to 3.6 in the playground.</summary>
    public sealed class FindPlayTests
    {
        private static ZoneId Pile => new ZoneId("pg-pile-04");
        private static Vector3 PileCenter => new Vector3(4f, 0f, 3f);
        private const float PileRadius = 1.5f;
        private PlayerTestSupport _player = new PlayerTestSupport();

        [SetUp]
        public void Create() => _player = new PlayerTestSupport();

        [TearDown]
        public void Restore() => PlayerTestSupport.RestoreTime();

        private static FindSpawner Spawner => Object.FindAnyObjectByType<FindSpawner>();

        private static float Horizontal(Vector3 a, Vector3 b)
        {
            var d = a - b;
            d.y = 0f;
            return d.magnitude;
        }

        [UnityTest]
        public IEnumerator TheFirstThirtyHairPopACoinThatLandsOnTheFloorBetweenThePileAndThePlayer()
        {
            yield return _player.Load();
            yield return _player.Settle(new Vector3(4f, 0f, -3f));
            Assert.IsFalse(_player.Session.State.Finds.FirstCoinGiven, "a new game");
            _player.Session.Finds.Progress(Pile, 30);
            var find = _player.Session.Finds.Pending.Single();
            Assert.AreEqual(FindKind.COIN, find.Kind);
            var visual = Spawner.Visuals[find.Id];
            Assert.IsFalse(visual.Pickable, "popping");
            var rest = visual.RestPoint;
            Assert.AreEqual(rest.x, find.Position.X, 1e-4);
            Assert.AreEqual(rest.z, find.Position.Z, 1e-4);
            var distance = Horizontal(rest, PileCenter);
            Assert.That(distance, Is.InRange(PileRadius + HairZoneRegistry.PlayerRadius, PileRadius + FindSpawner.LandingMarginMeters + 0.01f), "outside the pile's blocker, at the margin");
            Assert.Less(rest.z, PileCenter.z, "toward the player");
            Assert.AreEqual(0f, rest.y, 0.05f, "on the floor");
            yield return PlayerTestSupport.Hold(1.0f, _ => { });
            Assert.IsTrue(visual.Pickable, "settled after the pop");
            Assert.AreEqual(1, _player.Session.Finds.Pending.Count, "5 m away stays on the floor");
        }

        [UnityTest]
        public IEnumerator WalkingNearAFindPullsItInAndAddsItsCoins()
        {
            yield return _player.Load();
            yield return _player.Settle(new Vector3(4f, 0f, -3f));
            var before = _player.Session.Economy.BalanceCoins;
            var find = _player.Session.Finds.DevSpawn(FindKind.BUNDLE, Pile);
            yield return PlayerTestSupport.Hold(1.0f, _ => { });
            var rest = Spawner.Visuals[find.Id].RestPoint;
            yield return _player.Settle(rest + (Vector3.back * 1.2f));
            yield return PlayerTestSupport.Hold(0.5f, _ => { });
            CollectionAssert.IsEmpty(_player.Session.Finds.Pending);
            Assert.AreEqual(before + 10m, _player.Session.Economy.BalanceCoins);
            Assert.IsFalse(Spawner.Visuals.ContainsKey(find.Id));
            var amounts = Object.FindAnyObjectByType<FindAmountText>().Showing;
            Assert.AreEqual("+10.0", amounts.Single().text);
        }

        [UnityTest]
        public IEnumerator AFindIsNotPickedUpWhileItPops()
        {
            yield return _player.Load();
            yield return _player.Settle(new Vector3(4f, 0f, 0.6f));
            var find = _player.Session.Finds.DevSpawn(FindKind.COIN, Pile);
            yield return PlayerTestSupport.Hold(0.5f, _ => { });
            Assert.AreEqual(1, _player.Session.Finds.Pending.Count, "still popping at 0.5 s");
            yield return PlayerTestSupport.Hold(1.0f, _ => { });
            Assert.IsFalse(_player.Session.Finds.Pending.Any(f => f.Id == find.Id), "picked up once settled");
        }

        [UnityTest]
        public IEnumerator APendingFindIsShownWhereItLandedWhenTheSessionBinds()
        {
            yield return _player.Load();
            yield return _player.Settle(new Vector3(-10f, 0f, -10f));
            var find = _player.Session.Finds.DevSpawn(FindKind.COIN, Pile);
            yield return PlayerTestSupport.Hold(1.0f, _ => { });
            var landed = find.Position;
            Spawner.Bind(_player.Session);
            var shown = Spawner.Visuals[find.Id];
            Assert.IsTrue(shown.Pickable, "a loaded find rests at once");
            Assert.AreEqual(landed.X, shown.transform.position.x, 1e-4);
            Assert.AreEqual(landed.Z, shown.transform.position.z, 1e-4);
        }

        [UnityTest]
        public IEnumerator ALandingTowardAWallStopsBeforeIt()
        {
            yield return _player.Load();
            // BoxLow stands 1.2 m wide at x 13, z -3: a landing from x 10 toward x 16 stops 0.2 m short of its west face.
            var rest = FindSpawner.Floor(Vector3.zero, FindSpawner.Stop(new Vector3(10f, 0f, -3f), new Vector3(16f, 0f, -3f)));
            Assert.Less(rest.x, 12.4f - 0.2f + 0.01f);
            Assert.Greater(rest.x, 11.5f);
            Assert.AreEqual(0f, rest.y, 0.05f);
        }

        [UnityTest]
        public IEnumerator BothCuesPlaceholdersExist()
        {
            yield return null;
            Assert.Greater(Golden.Presentation.Audio.PlaceholderClipFactory.Samples(Golden.Presentation.Audio.AudioCueId.FIND_POP).Length, 0);
            Assert.Greater(Golden.Presentation.Audio.PlaceholderClipFactory.Samples(Golden.Presentation.Audio.AudioCueId.FIND_PICKUP).Length, 0);
        }
    }
}
