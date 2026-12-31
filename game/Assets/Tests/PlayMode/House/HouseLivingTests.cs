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
    /// <summary>docs/specs/23-house-graybox.md section 8: the living room's furniture (rule 3.13).</summary>
    public sealed class HouseLivingTests : InputTestFixture
    {
        private const string Scene = "House";
        private const int EnvironmentLayer = 6;
        private const float Tolerance = 0.001f;
        private const float AngleTolerance = 0.1f;

        /// <summary>The stools' south faces: z -4.3 less half of 0.5 (rule 3.13.5).</summary>
        private const float StoolSouth = -4.3f - 0.25f;

        /// <summary>Half the gap between <c>Stool2</c> and <c>Stool3</c> on x 0: x 0.4 less half of 0.5.</summary>
        private const float StoolHalfGap = 0.15f;

        private Keyboard _keyboard = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();

        /// <summary>
        /// Every piece of rule 3.13: its name, kind, position, yaw, collider size and part names. Every prefab's front faces local -z,
        /// so the couches (<c>LivingCouch</c>) facing north, east and west have yaws 180, -90 and 90.
        /// </summary>
        private static (string Name, FurnitureKind Kind, Vector3 Position, float Yaw, Vector3 Size, string[] Parts)[] Pieces()
        {
            var couch = new Vector3(3.3f, 0.9f, 1.35f);
            var couchParts = new[] { "Seat", "Back", "ArmLeft", "ArmRight" };
            var endTable = new Vector3(0.9f, 0.55f, 0.9f);
            var lamp = new Vector3(0.45f, 0.975f, 0.45f);
            var lampParts = new[] { "Base", "Stem", "Shade" };
            var stool = new Vector3(0.5f, 0.6604f, 0.5f);
            var stoolParts = new[] { "Seat", "Leg", "Leg", "Leg", "Leg" };
            var tableParts = new[] { "Top", "Leg", "Leg", "Leg", "Leg" };
            return new[]
            {
                ("CouchSouth", FurnitureKind.COUCH, new Vector3(0f, 0f, -2.4f), 180f, couch, couchParts),
                ("CouchWest", FurnitureKind.COUCH, new Vector3(-2.7f, 0f, 0.2f), -90f, couch, couchParts),
                ("CouchEast", FurnitureKind.COUCH, new Vector3(2.7f, 0f, 0.2f), 90f, couch, couchParts),
                ("EndTableWest", FurnitureKind.END_TABLE, new Vector3(-2.7f, 0f, -2.4f), 0f, endTable, tableParts),
                ("EndTableEast", FurnitureKind.END_TABLE, new Vector3(2.7f, 0f, -2.4f), 0f, endTable, tableParts),
                ("LampWest", FurnitureKind.LAMP, new Vector3(-2.7f, 0.55f, -2.4f), 0f, lamp, lampParts),
                ("LampEast", FurnitureKind.LAMP, new Vector3(2.7f, 0.55f, -2.4f), 0f, lamp, lampParts),
                ("CoffeeTable", FurnitureKind.COFFEE_TABLE, new Vector3(0f, 0f, 0.2f), 0f, new Vector3(1.6f, 0.425f, 1.6f), tableParts),
                ("LongTable", FurnitureKind.LONG_TABLE, new Vector3(0f, 0f, -3.675f), 0f, new Vector3(3.3f, 0.9144f, 0.6f), tableParts),
                ("Stool1", FurnitureKind.STOOL, new Vector3(-1.2f, 0f, -4.3f), 0f, stool, stoolParts),
                ("Stool2", FurnitureKind.STOOL, new Vector3(-0.4f, 0f, -4.3f), 0f, stool, stoolParts),
                ("Stool3", FurnitureKind.STOOL, new Vector3(0.4f, 0f, -4.3f), 0f, stool, stoolParts),
                ("Stool4", FurnitureKind.STOOL, new Vector3(1.2f, 0f, -4.3f), 0f, stool, stoolParts),
            };
        }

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
            var piece = GameObject.Find("/Furniture/" + name);
            Assert.IsNotNull(piece, $"the house has no Furniture/{name}");
            var authoring = piece.GetComponent<FurnitureAuthoring>();
            Assert.IsNotNull(authoring, $"{name} has no FurnitureAuthoring");
            return authoring;
        }

        [UnityTest]
        public IEnumerator EachPieceStandsWhereRule313PutsItWithOneColliderOfItsSize()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, kind, position, yaw, size, _) in Pieces())
            {
                var piece = Piece(name);
                Assert.AreEqual(kind, piece.Kind, name);
                Assert.AreEqual(name, piece.Label, name);
                Assert.AreEqual(0f, Vector3.Distance(position, piece.transform.position), Tolerance, $"{name} at {piece.transform.position}");
                Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, yaw, 0f), piece.transform.rotation), AngleTolerance, $"{name}'s facing {piece.transform.rotation.eulerAngles}");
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
        public IEnumerator TheCouchesFormAUOpenToTheFireplace()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, facing) in new[] { ("CouchSouth", Vector3.forward), ("CouchWest", Vector3.right), ("CouchEast", Vector3.left) })
            {
                // A couch's front faces its local -z (docs/specs/14-furniture.md).
                var front = -Piece(name).transform.forward;
                Assert.Less(Vector3.Angle(facing, front), AngleTolerance, $"{name} faces {front}, not {facing}");
            }
        }

        [UnityTest]
        public IEnumerator EachPieceIsAnInstanceOfItsOwnPrefabWithColliderlessParts()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, _, _, _, _, parts) in Pieces())
            {
                var piece = Piece(name);
                var children = Enumerable.Range(0, piece.transform.childCount).Select(i => piece.transform.GetChild(i)).ToArray();
                CollectionAssert.AreEquivalent(parts, children.Select(c => c.name).ToArray(), $"{name}'s parts");
                foreach (var child in children)
                {
                    Assert.IsNull(child.GetComponent<Collider>(), $"{name}/{child.name} has a collider");
                }
            }
        }

        [UnityTest]
        public IEnumerator EachLampRestsCenteredOnItsEndTablesTop()
        {
            yield return _player.Load(Scene, false);
            foreach (var side in new[] { "West", "East" })
            {
                var table = Piece("EndTable" + side).GetComponent<BoxCollider>().bounds;
                var lamp = Piece("Lamp" + side).GetComponent<BoxCollider>().bounds;
                Assert.AreEqual(table.max.y, lamp.min.y, Tolerance, $"Lamp{side} does not rest on EndTable{side}'s top");
                Assert.AreEqual(table.center.x, lamp.center.x, Tolerance, $"Lamp{side} is not centered on EndTable{side} in x");
                Assert.AreEqual(table.center.z, lamp.center.z, Tolerance, $"Lamp{side} is not centered on EndTable{side} in z");
            }
        }

        [UnityTest]
        public IEnumerator WalkingNorthFromTheEntryStopsThePlayerAtTheStools()
        {
            yield return _player.Load(Scene, false);
            yield return _player.Settle(new Vector3(0f, 0f, -11.7f));
            _player.Look.LookAt(new Vector3(0f, 1.5f, 0f));
            yield return null;
            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(4f, _ => { });
            Release(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(0.3f, _ => { });

            var position = _player.Motor.transform.position;
            var radius = _player.Motor.GetComponent<CharacterController>().radius;

            // On x 0 the capsule meets the corners of Stool2 and Stool3 either side of their gap, so it stops short of a full radius.
            var cornerReach = Mathf.Sqrt((radius * radius) - (StoolHalfGap * StoolHalfGap));
            Assert.Less(position.z, StoolSouth - (cornerReach * 0.9f), $"the player went into the stools: {position}");
            Assert.Greater(position.z, StoolSouth - radius - 0.1f, $"the player did not reach the stools: {position}");
            Assert.Less(position.y, 0.1f, $"the player climbed a stool: {position}");
        }
    }
}
