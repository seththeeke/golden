using System.Collections;
using System.Linq;
using Golden.Runtime.Architecture;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/23-house-graybox.md section 8: the chandeliers, the fireplace tools and the dog of rules 3.14.5 to 3.14.8.</summary>
    public sealed class HouseHangingTests : InputTestFixture
    {
        private const string Scene = "House";
        private const int EnvironmentLayer = 6;
        private const float Tolerance = 0.001f;
        private const string GreatRoom = "house-great-room";
        private const string Entry = "house-entry";

        // Rule 3.2 and rule 3.14.6.
        private const float Ceiling = 6.096f;
        private const float RingDrop = 2.4f;
        private const float RingRadius = 1.8f;
        private const int BulbCount = 24;

        /// <summary>Every piece of rules 3.14.5 to 3.14.8: its name, kind, room, root position and whether it stands on the floor.</summary>
        private static (string Name, DecorKind Kind, string Room, Vector3 Position, bool Standing)[] Pieces() => new[]
        {
            ("EntryChandelier", DecorKind.CHANDELIER, Entry, new Vector3(0f, Ceiling, -10.8204f), false),
            ("RingChandelier1", DecorKind.RING_CHANDELIER, GreatRoom, new Vector3(0f, Ceiling, -0.6f), false),
            ("RingChandelier2", DecorKind.RING_CHANDELIER, GreatRoom, new Vector3(-7.0f, Ceiling, -0.6f), false),
            ("RingChandelier3", DecorKind.RING_CHANDELIER, GreatRoom, new Vector3(7.0f, Ceiling, -0.6f), false),
            ("RingChandelier4", DecorKind.RING_CHANDELIER, GreatRoom, new Vector3(-7.8f, Ceiling, -7.0f), false),
            ("RingChandelier5", DecorKind.RING_CHANDELIER, GreatRoom, new Vector3(7.8f, Ceiling, -7.0f), false),
            ("FireplaceTools", DecorKind.FIREPLACE_TOOLS, GreatRoom, new Vector3(2.95f, 0f, 4.6f), true),
            ("Dog", DecorKind.DOG, GreatRoom, new Vector3(-2.8f, 0f, -8.2f), true),
        };

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly string[] Rings = { "RingChandelier1", "RingChandelier2", "RingChandelier3", "RingChandelier4", "RingChandelier5" };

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

        private static DecorAuthoring Piece(string name)
        {
            var piece = GameObject.Find("/Decor/" + name);
            Assert.IsNotNull(piece, $"the house has no Decor/{name}");
            var authoring = piece.GetComponent<DecorAuthoring>();
            Assert.IsNotNull(authoring, $"{name} has no DecorAuthoring");
            return authoring;
        }

        [UnityTest]
        public IEnumerator EachPieceStandsWhereRule314PutsItWithItsKindAndRoom()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, kind, room, position, _) in Pieces())
            {
                var piece = Piece(name);
                Assert.AreEqual(kind, piece.Kind, name);
                Assert.AreEqual(room, piece.RoomId, name);
                Assert.AreEqual(0f, Vector3.Distance(position, piece.transform.position), Tolerance, $"{name} at {piece.transform.position}");
                Assert.Greater(piece.transform.childCount, 0, $"{name} has no parts");
            }
        }

        [UnityTest]
        public IEnumerator OnlyTheToolsAndTheDogHoldOneColliderAroundTheirParts()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, _, _, _, standing) in Pieces())
            {
                var piece = Piece(name);
                var colliders = piece.GetComponentsInChildren<Collider>(true);
                if (!standing)
                {
                    Assert.AreEqual(0, colliders.Length, $"{name} holds a collider");
                    continue;
                }

                Assert.AreEqual(1, colliders.Length, $"{name} has {colliders.Length} colliders");
                Assert.IsInstanceOf<BoxCollider>(colliders[0], name);
                Assert.AreSame(piece.gameObject, colliders[0].gameObject, $"{name}'s collider is not on its root");
                Assert.AreEqual(EnvironmentLayer, colliders[0].gameObject.layer, name);
                Assert.IsFalse(colliders[0].isTrigger, name);

                var bounds = colliders[0].bounds;
                Assert.AreEqual(0f, bounds.min.y, Tolerance, $"{name} does not stand on the floor");
                bounds.Expand(Tolerance);
                foreach (var renderer in piece.GetComponentsInChildren<Renderer>())
                {
                    Assert.IsTrue(bounds.Contains(renderer.bounds.min) && bounds.Contains(renderer.bounds.max), $"{name}'s {renderer.name} is outside its collider");
                    Assert.AreEqual(ShadowCastingMode.On, renderer.shadowCastingMode, $"{name}'s {renderer.name} casts no shadow");
                }
            }
        }

        [UnityTest]
        public IEnumerator TheToolsStandAndTheDogMatchTheirSizesAndTheDogFacesSouthEast()
        {
            yield return _player.Load(Scene, false);
            var tools = Piece("FireplaceTools").GetComponent<BoxCollider>();
            Assert.AreEqual(0f, Vector3.Distance(new Vector3(0.3f, 0.8f, 0.3f), tools.size), Tolerance, $"the stand's size {tools.size}");

            var dog = Piece("Dog");
            var size = dog.GetComponent<BoxCollider>().size;
            Assert.AreEqual(0.9f * 1.4f, size.z, 0.07f, $"the dog's length {size}");
            Assert.AreEqual(0.65f * 1.4f, size.y, 0.03f, $"the dog's height {size}");
            Assert.Less(Vector3.Angle(new Vector3(1f, 0f, -1f), dog.transform.forward), 0.1f, "the dog does not face south-east");
            var parts = Enumerable.Range(0, dog.transform.childCount).Select(i => dog.transform.GetChild(i).name).ToArray();
            foreach (var part in new[] { "Body", "Head", "Snout", "EarLeft", "EarRight", "LegFrontLeft", "LegFrontRight", "LegBackLeft", "LegBackRight", "Tail" })
            {
                CollectionAssert.Contains(parts, part, "the dog's parts");
            }
        }

        [UnityTest]
        public IEnumerator EachRingChandelierHoldsOneShadowlessPointLightAtItsCenter()
        {
            yield return _player.Load(Scene, false);
            var count = 0;
            foreach (var name in Rings)
            {
                var piece = Piece(name);
                var lights = piece.GetComponentsInChildren<Light>(true);
                Assert.AreEqual(1, lights.Length, $"{name} holds {lights.Length} lights");
                var light = lights[0];
                Assert.AreEqual(LightType.Point, light.type, name);
                Assert.AreEqual(10f, light.range, Tolerance, name);
                Assert.AreEqual(4f, light.intensity, Tolerance, name);
                Assert.AreEqual(LightShadows.None, light.shadows, name);
                var center = piece.transform.position + (Vector3.down * RingDrop);
                Assert.AreEqual(0f, Vector3.Distance(center, light.transform.position), Tolerance, $"{name}'s light at {light.transform.position}");
                count += lights.Length;
            }

            Assert.AreEqual(Rings.Length, count, "ring chandelier lights");
        }

        [UnityTest]
        public IEnumerator EveryBulbGlowsWithoutShadowAndTheEntryChandelierGivesNoLight()
        {
            yield return _player.Load(Scene, false);
            foreach (var name in Rings)
            {
                var piece = Piece(name);
                var bulbs = piece.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Bulb")).ToArray();
                Assert.AreEqual(BulbCount, bulbs.Length, $"{name}'s bulbs");
                foreach (var bulb in bulbs)
                {
                    Assert.IsTrue(bulb.sharedMaterial.IsKeywordEnabled("_EMISSION"), $"{name}'s {bulb.name} does not glow");
                    Assert.AreEqual(ShadowCastingMode.Off, bulb.shadowCastingMode, $"{name}'s {bulb.name} casts a shadow");
                    Assert.AreEqual(Ceiling - RingDrop, bulb.bounds.center.y, 0.1f, $"{name}'s {bulb.name} is not on the ring");
                    var offset = bulb.bounds.center - piece.transform.position;
                    Assert.AreEqual(RingRadius, new Vector2(offset.x, offset.z).magnitude, 0.01f, $"{name}'s {bulb.name} is not on a 3.6 m ring");
                }

                // The ring's bars reach out to the 1.8 m radius.
                var segments = piece.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Ring")).ToArray();
                Assert.Greater(segments.Length, 0, $"{name} has no ring");
                var reach = segments.Max(r => Mathf.Max(Mathf.Abs(r.bounds.max.x - piece.transform.position.x), Mathf.Abs(r.bounds.min.x - piece.transform.position.x)));
                Assert.AreEqual(RingRadius, reach, 0.05f, $"{name}'s ring reaches {reach} m from its center");
            }

            var entry = Piece("EntryChandelier");
            Assert.AreEqual(0, entry.GetComponentsInChildren<Light>(true).Length, "the entry chandelier holds a light");
            foreach (var renderer in entry.GetComponentsInChildren<Renderer>())
            {
                Assert.IsFalse(renderer.sharedMaterial.IsKeywordEnabled("_EMISSION"), $"the entry chandelier's {renderer.name} glows");
            }
        }

        [UnityTest]
        public IEnumerator WalkingFromTheEastIntoTheDogsSideStopsThePlayer()
        {
            yield return _player.Load(Scene, false);

            // The dog faces south-east, so its flank faces north-east; the player walks into the flank square on, so it cannot slide past.
            var dog = Piece("Dog");
            var flank = new Vector3(1f, 0f, 1f).normalized;
            var start = dog.transform.position + (flank * 1.5f);
            yield return _player.Settle(start);
            _player.Look.LookAt(dog.transform.position + (Vector3.up * 1.5f));
            yield return null;
            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(2f, _ => { });
            Release(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(0.3f, _ => { });

            var position = _player.Motor.transform.position;
            var radius = _player.Motor.GetComponent<CharacterController>().radius;
            var probe = new Vector3(position.x, 0.3f, position.z);
            var gap = Vector3.Distance(probe, dog.GetComponent<BoxCollider>().ClosestPoint(probe));
            Assert.Less(position.x, start.x - 0.2f, $"the player did not walk west: {position}");
            Assert.Greater(gap, radius * 0.9f, $"the player went into the dog: {position}");
            Assert.Less(gap, radius + 0.15f, $"the player did not reach the dog: {position}");
            Assert.Greater(Vector3.Dot(position - dog.transform.position, flank), 0f, $"the player passed the dog: {position}");
            Assert.Less(position.y, 0.1f, $"the player climbed the dog: {position}");
        }
    }
}
