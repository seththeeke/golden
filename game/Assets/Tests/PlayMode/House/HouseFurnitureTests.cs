using System.Collections;
using System.Linq;
using Golden.Runtime.Furniture;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/23-house-graybox.md section 8: the entry's bench, shoes and coat rack (rule 3.8).</summary>
    public sealed class HouseFurnitureTests : InputTestFixture
    {
        private const string Scene = "House";
        private const int EnvironmentLayer = 6;
        private const float Tolerance = 0.001f;

        /// <summary>The bench's front face, its east side (rule 3.8.3).</summary>
        private const float BenchFront = -1.5748f;

        private Keyboard _keyboard = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();

        /// <summary>Every piece of rule 3.8: its name, kind, position, collider size and part names.</summary>
        private static (string Name, FurnitureKind Kind, Vector3 Position, Vector3 Size, string[] Parts)[] Pieces() => new[]
        {
            ("EntryBench", FurnitureKind.BENCH, new Vector3(-1.778f, 0f, -10.8204f), new Vector3(1.2192f, 0.4572f, 0.4064f), new[] { "Seat", "EndLeft", "EndRight" }),
            ("EntryShoe1", FurnitureKind.SHOE, new Vector3(-1.75f, 0f, -11.22f), new Vector3(0.28f, 0.1f, 0.1f), new[] { "Sole", "Upper" }),
            ("EntryShoe2", FurnitureKind.SHOE, new Vector3(-1.75f, 0f, -11.08f), new Vector3(0.28f, 0.1f, 0.1f), new[] { "Sole", "Upper" }),
            ("EntryShoe3", FurnitureKind.SHOE, new Vector3(-1.75f, 0f, -10.56f), new Vector3(0.28f, 0.1f, 0.1f), new[] { "Sole", "Upper" }),
            ("EntryShoe4", FurnitureKind.SHOE, new Vector3(-1.75f, 0f, -10.42f), new Vector3(0.28f, 0.1f, 0.1f), new[] { "Sole", "Upper" }),
            ("EntryCoatRack", FurnitureKind.COAT_RACK, new Vector3(-1.9812f, 1.6764f, -10.8204f), new Vector3(0.9144f, 0.14f, 0.12f), new[] { "Board", "Hook1", "Hook2", "Hook3", "Hook4" }),
        };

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

        private static FurnitureAuthoring Piece(string name)
        {
            var piece = GameObject.Find("Furniture/" + name);
            Assert.IsNotNull(piece, $"the house has no Furniture/{name}");
            var authoring = piece.GetComponent<FurnitureAuthoring>();
            Assert.IsNotNull(authoring, $"{name} has no FurnitureAuthoring");
            return authoring;
        }

        [UnityTest]
        public IEnumerator EachPieceStandsWhereRule38PutsItWithOneColliderOfItsSize()
        {
            yield return _player.Load(Scene, false);
            var entryPieces = GameObject.Find("Furniture").GetComponentsInChildren<FurnitureAuthoring>().Count(f => f.name.StartsWith("Entry", System.StringComparison.Ordinal));
            Assert.AreEqual(Pieces().Length, entryPieces, "entry pieces under Furniture");
            foreach (var (name, kind, position, size, _) in Pieces())
            {
                var piece = Piece(name);
                Assert.AreEqual(kind, piece.Kind, name);
                Assert.AreEqual(name, piece.Label, name);
                Assert.AreEqual(0f, Vector3.Distance(position, piece.transform.position), Tolerance, $"{name} at {piece.transform.position}");
                Assert.IsTrue(piece.gameObject.isStatic, $"{name} is not static");

                var colliders = piece.GetComponentsInChildren<Collider>(true);
                Assert.AreEqual(1, colliders.Length, $"{name} has {colliders.Length} colliders");
                Assert.IsInstanceOf<BoxCollider>(colliders[0], name);
                Assert.AreSame(piece.gameObject, colliders[0].gameObject, $"{name}'s collider is not on its root");
                Assert.AreEqual(EnvironmentLayer, colliders[0].gameObject.layer, name);
                Assert.IsFalse(colliders[0].isTrigger, name);
                Assert.AreEqual(0f, Vector3.Distance(size, ((BoxCollider)colliders[0]).size), Tolerance, $"{name}'s collider size");
            }
        }

        [UnityTest]
        public IEnumerator TheBenchAndCoatRackFaceEastTheShoesPointEastAndSitUnderTheBench()
        {
            yield return _player.Load(Scene, false);
            foreach (var name in new[] { "EntryBench", "EntryCoatRack" })
            {
                Assert.Less(Vector3.Angle(Vector3.right, Piece(name).transform.forward), 0.1f, $"{name} does not face east");
            }

            var bench = Piece("EntryBench").GetComponent<BoxCollider>().bounds;
            Assert.AreEqual(-1.9812f, bench.min.x, Tolerance, "the bench does not stand against the west wall");
            bench.Expand(Tolerance);
            foreach (var name in new[] { "EntryShoe1", "EntryShoe2", "EntryShoe3", "EntryShoe4" })
            {
                var shoe = Piece(name);
                Assert.Less(Vector3.Angle(Vector3.right, shoe.transform.right), 0.1f, $"{name}'s toes do not point east");
                var bounds = shoe.GetComponent<BoxCollider>().bounds;
                Assert.IsTrue(bench.Contains(bounds.min) && bench.Contains(bounds.max), $"{name}'s collider {bounds} is not inside the bench's {bench}");
            }

            var rack = Piece("EntryCoatRack").GetComponent<BoxCollider>().bounds;
            Assert.AreEqual(-1.9812f, rack.min.x, Tolerance, "the coat rack is not on the west wall");
            Assert.AreEqual(1.6764f, rack.center.y, Tolerance, "the coat rack's board is not centered at 5.5 ft");
            Assert.Greater(rack.min.y, bench.max.y, "the coat rack is not above the bench");
        }

        [UnityTest]
        public IEnumerator EachPieceIsAnInstanceOfItsOwnPrefab()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, _, _, _, parts) in Pieces())
            {
                var piece = Piece(name);
                var children = Enumerable.Range(0, piece.transform.childCount).Select(i => piece.transform.GetChild(i).name).ToArray();
                CollectionAssert.AreEquivalent(parts, children, $"{name}'s parts");
            }
        }

        [UnityTest]
        public IEnumerator WalkingWestIntoTheBenchStopsThePlayerAtItsFront()
        {
            yield return _player.Load(Scene, false);
            var start = new Vector3(-0.3f, 0f, -10.8204f);
            yield return _player.Settle(start);
            _player.Look.LookAt(new Vector3(-1.9812f, 1.5f, -10.8204f));
            yield return null;
            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(2f, _ => { });
            Release(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(0.3f, _ => { });

            var position = _player.Motor.transform.position;
            var radius = _player.Motor.GetComponent<CharacterController>().radius;
            Assert.Greater(position.x, BenchFront + (radius * 0.9f), $"the player went into the bench: {position}");
            Assert.Less(position.x, BenchFront + radius + 0.1f, $"the player did not reach the bench: {position}");
            Assert.Less(position.y, 0.1f, $"the player climbed the bench: {position}");
        }
    }
}
