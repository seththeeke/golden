using System.Collections;
using Golden.Runtime.Furniture;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Furniture
{
    /// <summary>docs/specs/14-furniture.md section 8: the north room's furniture.</summary>
    public sealed class FurnitureTests : InputTestFixture
    {
        private const int EnvironmentLayer = 6;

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

        private static FurnitureAuthoring Piece(string name)
        {
            var piece = GameObject.Find("Furniture/" + name);
            Assert.IsNotNull(piece, $"the playground has no Furniture/{name}");
            var authoring = piece.GetComponent<FurnitureAuthoring>();
            Assert.IsNotNull(authoring, $"{name} has no FurnitureAuthoring");
            return authoring;
        }

        [UnityTest]
        public IEnumerator TheFourPiecesStandUnderFurnitureNamedAndLabeledByKind()
        {
            yield return _player.Load();
            var expected = new (string Name, FurnitureKind Kind)[]
            {
                ("Couch", FurnitureKind.COUCH), ("Chair", FurnitureKind.CHAIR), ("CoffeeTable", FurnitureKind.COFFEE_TABLE), ("Dresser", FurnitureKind.DRESSER),
            };
            Assert.AreEqual(4, GameObject.Find("Furniture").transform.childCount);
            foreach (var (name, kind) in expected)
            {
                var piece = Piece(name);
                Assert.AreEqual(kind, piece.Kind, name);
                Assert.AreEqual(name, piece.Label, name);
                Assert.IsTrue(piece.gameObject.isStatic, $"{name} is not static");

                var colliders = piece.GetComponentsInChildren<Collider>(true);
                Assert.AreEqual(1, colliders.Length, $"{name} has {colliders.Length} colliders");
                Assert.IsInstanceOf<BoxCollider>(colliders[0], name);
                Assert.AreSame(piece.gameObject, colliders[0].gameObject, $"{name}'s collider is not on its root");
                Assert.AreEqual(EnvironmentLayer, colliders[0].gameObject.layer, name);
                Assert.IsFalse(colliders[0].isTrigger, name);
            }
        }

        [UnityTest]
        public IEnumerator TheTopsAreWhereTheSpecPutsThem()
        {
            yield return _player.Load();
            AssertTop(Piece("Couch"), new Vector3(-6f, 0.45f, 23.85f), new Vector2(1.8f, 0.7f));
            AssertTop(Piece("CoffeeTable"), new Vector3(-6f, 0.425f, 22.35f), new Vector2(1.2f, 0.6f));
            AssertTop(Piece("Dresser"), new Vector3(9.75f, 1.0f, 19f), new Vector2(1.2f, 0.5f));
            AssertTop(Piece("Chair"), new Vector3(-8.4f, 0.475f, 22.2f), new Vector2(0.5f, 0.5f));
        }

        private static void AssertTop(FurnitureAuthoring piece, Vector3 center, Vector2 size)
        {
            var top = piece.Top;
            Assert.AreEqual(0f, Vector3.Distance(center, top.Center), 0.001f, $"{piece.name} top at {top.Center}");
            Assert.AreEqual(size.x, top.Size.x, 0.001f, piece.name);
            Assert.AreEqual(size.y, top.Size.y, 0.001f, piece.name);
            Assert.AreEqual(0f, Quaternion.Angle(piece.transform.rotation, top.Rotation), 0.01f, piece.name);
        }

        [UnityTest]
        public IEnumerator WalkingIntoACouchForTwoSecondsLeavesThePlayerOutside()
        {
            yield return WalkInto("Couch", new Vector3(-3.5f, 0f, 23.95f), -90f);
        }

        [UnityTest]
        public IEnumerator WalkingIntoACoffeeTableForTwoSecondsLeavesThePlayerOutside()
        {
            yield return WalkInto("CoffeeTable", new Vector3(-6f, 0f, 20.5f), 0f);
        }

        [UnityTest]
        public IEnumerator WalkingIntoAChairForTwoSecondsLeavesThePlayerOutside()
        {
            yield return WalkInto("Chair", new Vector3(-8.4f, 0f, 20.5f), 0f);
        }

        [UnityTest]
        public IEnumerator WalkingIntoADresserForTwoSecondsLeavesThePlayerOutside()
        {
            yield return WalkInto("Dresser", new Vector3(8f, 0f, 19f), 90f);
        }

        private IEnumerator WalkInto(string name, Vector3 start, float yaw)
        {
            yield return _player.Load();
            var collider = Piece(name).GetComponent<BoxCollider>();
            yield return _player.Settle(start);
            _player.Motor.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(2f, _ => { });
            Release(_keyboard.wKey);

            var position = _player.Motor.transform.position;
            var probe = new Vector3(position.x, collider.bounds.center.y, position.z);
            var gap = Vector3.Distance(collider.ClosestPoint(probe), probe);
            Assert.Greater(gap, 0.25f, $"the player ended at {position}, {gap} m from {name}");
            Assert.Less(position.y, 0.1f, $"the player climbed {name}");
            var walked = Vector3.Distance(new Vector3(start.x, 0f, start.z), new Vector3(position.x, 0f, position.z));
            Assert.Greater(walked, 0.5f, $"the player did not walk toward {name}");
        }

        [UnityTest]
        public IEnumerator ARayDownOntoTheCoffeeTableStopsAtItsTop()
        {
            yield return _player.Load();
            Assert.IsTrue(Physics.Raycast(new Vector3(-6f, 3f, 22.35f), Vector3.down, out var hit, 5f, 1 << EnvironmentLayer, QueryTriggerInteraction.Ignore));
            Assert.AreEqual(0.425f, hit.point.y, 0.001f);
            Assert.AreSame(Piece("CoffeeTable").gameObject, hit.collider.gameObject);
        }
    }
}
