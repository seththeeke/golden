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
    /// <summary>docs/specs/23-house-graybox.md section 8: the dining set (rule 3.15).</summary>
    public sealed class HouseDiningTests : InputTestFixture
    {
        private const string Scene = "House";
        private const int EnvironmentLayer = 6;
        private const float Tolerance = 0.001f;
        private const float AngleTolerance = 0.1f;

        /// <summary>The height of the rays from each chair toward the table: inside the table's 0.05 m top, which spans y 0.71 to 0.76.</summary>
        private const float TopRayHeight = 0.735f;

        private PlayerTestSupport _player = new PlayerTestSupport();

        /// <summary>
        /// Every piece of rule 3.15: its name, kind, position, yaw, collider size and part names. Every prefab's front faces local -z,
        /// so the west chairs face east at yaw -90, the east chairs face west at yaw 90, the north chair faces south at yaw 0 and the south chair faces north at yaw 180.
        /// </summary>
        private static (string Name, FurnitureKind Kind, Vector3 Position, float Yaw, Vector3 Size, string[] Parts)[] Pieces()
        {
            var chair = new Vector3(0.45f, 0.95f, 0.45f);
            var chairParts = new[] { "Seat", "Leg", "Leg", "Leg", "Leg", "Back" };
            return new[]
            {
                ("DiningTable", FurnitureKind.DINING_TABLE, new Vector3(-7.0f, 0f, -0.6f), 0f, new Vector3(1.1f, 0.76f, 2.7f), new[] { "Top", "Leg", "Leg", "Leg", "Leg" }),
                ("DiningChairWest1", FurnitureKind.DINING_CHAIR, new Vector3(-7.9f, 0f, -1.5f), -90f, chair, chairParts),
                ("DiningChairWest2", FurnitureKind.DINING_CHAIR, new Vector3(-7.9f, 0f, -0.6f), -90f, chair, chairParts),
                ("DiningChairWest3", FurnitureKind.DINING_CHAIR, new Vector3(-7.9f, 0f, 0.3f), -90f, chair, chairParts),
                ("DiningChairEast1", FurnitureKind.DINING_CHAIR, new Vector3(-6.1f, 0f, -1.5f), 90f, chair, chairParts),
                ("DiningChairEast2", FurnitureKind.DINING_CHAIR, new Vector3(-6.1f, 0f, -0.6f), 90f, chair, chairParts),
                ("DiningChairEast3", FurnitureKind.DINING_CHAIR, new Vector3(-6.1f, 0f, 0.3f), 90f, chair, chairParts),
                ("DiningChairNorth", FurnitureKind.DINING_CHAIR, new Vector3(-7.0f, 0f, 1.1f), 0f, chair, chairParts),
                ("DiningChairSouth", FurnitureKind.DINING_CHAIR, new Vector3(-7.0f, 0f, -2.3f), 180f, chair, chairParts),
            };
        }

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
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
        public IEnumerator EachPieceStandsWhereRule315PutsItWithOneColliderOfItsSize()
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
        public IEnumerator EachPieceHasColliderlessParts()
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
        public IEnumerator EachChairFacesTheTable()
        {
            yield return _player.Load(Scene, false);
            var table = Piece("DiningTable").GetComponent<Collider>();
            foreach (var (name, _, _, _, _, _) in Pieces().Skip(1))
            {
                var chair = Piece(name).transform;

                // A chair's front faces its local -z, away from its back (docs/specs/14-furniture.md).
                var front = -chair.forward;
                var toTable = table.bounds.center - chair.position;
                toTable.y = 0f;
                Assert.Greater(Vector3.Dot(front, toTable), 0f, $"{name} faces {front}, away from the table");

                // A ray from the chair's center along its front meets the table's top first; the chair's own collider holds the origin, so the ray ignores it.
                var origin = new Vector3(chair.position.x, TopRayHeight, chair.position.z);
                Assert.IsTrue(Physics.Raycast(origin, front, out var hit, 2f, 1 << EnvironmentLayer, QueryTriggerInteraction.Ignore), $"a ray along {name}'s front meets nothing");
                Assert.AreSame(table, hit.collider, $"a ray along {name}'s front meets {hit.collider.name}, not the table");
            }
        }

        [UnityTest]
        public IEnumerator TheTableStandsOnTheDiningRug()
        {
            yield return _player.Load(Scene, false);
            var rug = GameObject.Find("/Decor/DiningRug");
            Assert.IsNotNull(rug, "the house has no Decor/DiningRug");
            var renderers = rug.GetComponentsInChildren<Renderer>();
            Assert.IsNotEmpty(renderers, "DiningRug has no renderer");
            var rugBounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1))
            {
                rugBounds.Encapsulate(renderer.bounds);
            }

            var table = Piece("DiningTable").GetComponent<BoxCollider>().bounds;
            Assert.GreaterOrEqual(table.min.x, rugBounds.min.x - Tolerance, $"the table's west edge {table.min.x} is off the rug");
            Assert.LessOrEqual(table.max.x, rugBounds.max.x + Tolerance, $"the table's east edge {table.max.x} is off the rug");
            Assert.GreaterOrEqual(table.min.z, rugBounds.min.z - Tolerance, $"the table's south edge {table.min.z} is off the rug");
            Assert.LessOrEqual(table.max.z, rugBounds.max.z + Tolerance, $"the table's north edge {table.max.z} is off the rug");
            Assert.LessOrEqual(table.min.y, rugBounds.max.y + Tolerance, $"the table floats above the rug at {table.min.y}");
        }
    }
}
