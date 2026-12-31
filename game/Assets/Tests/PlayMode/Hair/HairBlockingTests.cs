using System.Collections;
using Golden.Core.Ids;
using Golden.Runtime.Root;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Hair
{
    /// <summary>docs/specs/04-hair-world.md section 8: blocking.</summary>
    public sealed class HairBlockingTests : InputTestFixture
    {
        private readonly ZoneId _big = new ZoneId("pg-pile-05");
        private readonly Vector3 _bigCenter = new Vector3(-2f, 0f, 6f);
        private Keyboard _keyboard = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _player = new PlayerTestSupport();
        }

        public override void TearDown()
        {
            PlayerTestSupport.RestoreTime();
            base.TearDown();
        }

        private Vector3 Position => _player.Motor.transform.position;

        private static float Horizontal(Vector3 a, Vector3 b)
        {
            var d = a - b;
            d.y = 0f;
            return d.magnitude;
        }

        private IEnumerator WalkNorth(float seconds)
        {
            _player.Motor.transform.rotation = Quaternion.identity;
            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(seconds, _ => { });
            Release(_keyboard.wKey);
        }

        [UnityTest]
        public IEnumerator AFullPileStopsThePlayerAtItsEdge()
        {
            yield return _player.Load();
            yield return _player.Settle(new Vector3(-2f, 0f, 2.5f));
            yield return WalkNorth(2f);
            Assert.GreaterOrEqual(Horizontal(Position, _bigCenter), 2.0f, $"ended at {Position}");
        }

        [UnityTest]
        public IEnumerator AClearedPileLetsThePlayerThrough()
        {
            yield return _player.Load();
            _player.Session.Hair.DevClear(_big);
            yield return _player.Settle(new Vector3(-2f, 0f, 2.5f));
            yield return WalkNorth(2f);
            Assert.Greater(Position.z, _bigCenter.z, $"ended at {Position}");
        }

        [UnityTest]
        public IEnumerator ARunningJumpDoesNotPass()
        {
            yield return _player.Load();
            yield return _player.Settle(new Vector3(4f, 0f, -0.5f));
            _player.Motor.transform.rotation = Quaternion.identity;
            Press(_keyboard.leftShiftKey);
            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(0.3f, _ => { });
            Press(_keyboard.spaceKey);
            yield return null;
            Release(_keyboard.spaceKey);
            var closest = float.MaxValue;
            var t = 0f;
            while (t < 1.2f)
            {
                yield return null;
                t += Time.deltaTime;
                closest = Mathf.Min(closest, Horizontal(Position, new Vector3(4f, 0f, 3f)));
            }

            Release(_keyboard.wKey);
            Release(_keyboard.leftShiftKey);
            Assert.GreaterOrEqual(closest, 1.5f);
        }

        [UnityTest]
        public IEnumerator RefillWhileInsideKeepsTheBlockerOffUntilThePlayerLeaves()
        {
            yield return _player.Load();
            var registry = Object.FindAnyObjectByType<GameRoot>().ZoneRegistry!;
            HairZoneAuthoringFor(registry, out var zone);
            _player.Session.Hair.DevClear(_big);
            yield return _player.Settle(_bigCenter);
            _player.Session.Hair.DevRefillAll();
            yield return PlayerTestSupport.Hold(0.2f, _ => { });
            Assert.IsFalse(zone.BlockerCollider!.enabled);
            _player.Motor.Teleport(new Vector3(-2f, 0f, 2f));
            yield return PlayerTestSupport.Hold(0.2f, _ => { });
            Assert.IsTrue(zone.BlockerCollider!.enabled);
        }

        private void HairZoneAuthoringFor(Golden.Runtime.Hair.HairZoneRegistry registry, out Golden.Runtime.Hair.HairZoneAuthoring zone)
        {
            zone = null!;
            foreach (var candidate in registry.Zones)
            {
                if (candidate.ZoneId == _big)
                {
                    zone = candidate;
                }
            }

            Assert.IsNotNull(zone);
        }
    }
}
