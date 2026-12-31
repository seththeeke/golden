using System.Collections;
using System.Collections.Generic;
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
    /// <summary>docs/specs/23-house-graybox.md section 8: the ground, the front walk and the shrubs of rule 3.17.</summary>
    public sealed class HouseExteriorTests : InputTestFixture
    {
        private const string Scene = "House";
        private const float Tolerance = 0.002f;
        private const string Outside = "outside";

        // Rule 3.17.2.
        private const float GroundTop = -0.02f;

        // Rule 3.17.3: the walk runs from the entry front wall's outer face (rule 3.2, rule 3.1.3) to z -20.7.
        private const float WalkHalfWidth = 1.2192f;
        private const float WalkNorthZ = -12.4968f - 0.2f;
        private const float WalkSouthZ = -20.7f;

        // Rule 3.16.2: the south low window, x 3.2004 to 10.3632, y 0.6096 to 2.4384, in the wall centered at z -9.244.
        private const float LowWindowWestX = 3.2004f;
        private const float LowWindowEastX = 10.3632f;
        private const float LowWindowSill = 0.6096f;
        private const float LowWindowHead = 2.4384f;
        private const float SouthWallCenterZ = -9.244f;

        private PlayerTestSupport _player = new PlayerTestSupport();

        /// <summary>Rule 3.17: each piece's name, kind and root position.</summary>
        private static IEnumerable<(string Name, DecorKind Kind, Vector3 Position)> Pieces()
        {
            yield return ("Ground", DecorKind.GROUND, new Vector3(0f, -0.07f, -3.5f));
            yield return ("FrontWalk", DecorKind.WALKWAY, new Vector3(0f, GroundTop, (WalkNorthZ + WalkSouthZ) / 2f));
            foreach (var shrub in Shrubs())
            {
                yield return (shrub.Name, DecorKind.SHRUB, shrub.Position);
            }
        }

        /// <summary>Rule 3.17.4: the sixteen shrubs.</summary>
        private static IEnumerable<(string Name, Vector3 Position)> Shrubs()
        {
            for (var n = 0; n < 7; n++)
            {
                var x = 3.0f + (1.2f * n);
                yield return ($"ShrubWest{n + 1}", new Vector3(-x, 0f, -10.1f));
                yield return ($"ShrubEast{n + 1}", new Vector3(x, 0f, -10.1f));
            }

            yield return ("ShrubEntryWest", new Vector3(-2.9f, 0f, -12.2f));
            yield return ("ShrubEntryEast", new Vector3(2.9f, 0f, -12.2f));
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

        [UnityTest]
        public IEnumerator EachPieceStandsAtItsPositionWithItsKindAndRoomOutside()
        {
            yield return _player.Load(Scene, false);
            var root = GameObject.Find("/Exterior");
            Assert.IsNotNull(root, "the house has no Exterior");
            Assert.AreEqual(18, root.transform.childCount, "pieces under Exterior");
            foreach (var (name, kind, position) in Pieces())
            {
                var piece = Piece(name);
                Assert.That(Vector3.Distance(position, piece.transform.position), Is.LessThan(Tolerance), $"{name} is at {piece.transform.position}");
                var authoring = piece.GetComponent<DecorAuthoring>();
                Assert.IsNotNull(authoring, $"{name} has no DecorAuthoring");
                Assert.AreEqual(kind, authoring.Kind, $"{name} kind");
                Assert.AreEqual(Outside, authoring.RoomId, $"{name} room");
            }
        }

        [UnityTest]
        public IEnumerator NothingOutsideHoldsACollider()
        {
            yield return _player.Load(Scene, false);
            var root = GameObject.Find("/Exterior");
            Assert.IsNotNull(root, "the house has no Exterior");
            Assert.AreEqual(0, root.GetComponentsInChildren<Collider>(true).Length, "a piece outside holds a collider");
            foreach (var (name, _, _) in Pieces())
            {
                Assert.IsNotEmpty(Piece(name).GetComponentsInChildren<Renderer>(), $"{name} has no parts");
            }
        }

        [UnityTest]
        public IEnumerator TheGroundAndTheWalkHoldTheirBounds()
        {
            yield return _player.Load(Scene, false);
            var ground = Bounds(Piece("Ground"));
            Assert.AreEqual(GroundTop, ground.max.y, Tolerance, "ground top");
            Assert.AreEqual(0.1f, ground.size.y, Tolerance, "ground thickness");
            Assert.AreEqual(120f, ground.size.x, Tolerance, "ground size along x");
            Assert.AreEqual(120f, ground.size.z, Tolerance, "ground size along z");
            Assert.AreEqual(0f, ground.center.x, Tolerance, "ground center x");
            Assert.AreEqual(-3.5f, ground.center.z, Tolerance, "ground center z");
            Assert.That(Piece("Ground").GetComponentsInChildren<Renderer>().All(r => r.receiveShadows), "the ground receives no shadows");

            var walk = Bounds(Piece("FrontWalk"));
            Assert.AreEqual(GroundTop, walk.min.y, Tolerance, "the walk does not lie on the ground");
            Assert.AreEqual(0.03f, walk.size.y, Tolerance, "walk thickness");
            Assert.AreEqual(-WalkHalfWidth, walk.min.x, Tolerance, "walk west edge");
            Assert.AreEqual(WalkHalfWidth, walk.max.x, Tolerance, "walk east edge");
            Assert.AreEqual(WalkNorthZ, walk.max.z, Tolerance, "the walk does not start at the front doors");
            Assert.AreEqual(WalkSouthZ, walk.min.z, Tolerance, "walk south end");
            AssertCastsShadows(Piece("FrontWalk"));
        }

        [UnityTest]
        public IEnumerator EachShrubIsTwoOrThreeSpheresOnTheGround()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, _) in Shrubs())
            {
                var shrub = Piece(name);
                var filters = shrub.GetComponentsInChildren<MeshFilter>();
                Assert.That(filters.Length, Is.InRange(2, 3), $"{name} parts");
                foreach (var filter in filters)
                {
                    StringAssert.StartsWith("Sphere", filter.sharedMesh.name, $"{name}/{filter.name} is not a sphere");
                }

                var bounds = Bounds(shrub);
                Assert.AreEqual(GroundTop, bounds.min.y, Tolerance, $"{name} does not rest on the ground");
                Assert.That(bounds.size.y, Is.InRange(1.0f - Tolerance, 1.3f + Tolerance), $"{name} height");
                AssertCastsShadows(shrub);
            }
        }

        [UnityTest]
        public IEnumerator ARayThroughTheSouthLowWindowReachesTheGround()
        {
            yield return _player.Load(Scene, false);
            var from = new Vector3(6.8f, 1.5f, -6f);
            var to = new Vector3(6.8f, GroundTop, -20f);

            // The line crosses the south wall inside the low window's opening.
            var atWall = Mathf.InverseLerp(from.z, to.z, SouthWallCenterZ);
            var crossing = Vector3.Lerp(from, to, atWall);
            Assert.That(crossing.x, Is.InRange(LowWindowWestX, LowWindowEastX), "the ray misses the window along x");
            Assert.That(crossing.y, Is.InRange(LowWindowSill, LowWindowHead), "the ray misses the window along y");

            // The window's stop blocks bodies, not sight: the ray may cross it and nothing else.
            var hits = Physics.RaycastAll(from, (to - from).normalized, Vector3.Distance(from, to), ~0, QueryTriggerInteraction.Ignore);
            foreach (var info in hits)
            {
                Assert.AreEqual("Opening", info.collider.name, $"the ray hit {info.collider.name} at {info.point}");
            }

            var ground = Bounds(Piece("Ground"));
            ground.Expand(Tolerance);
            Assert.That(ground.Contains(to), $"the ground ({ground}) does not reach {to}");
        }

        private static void AssertCastsShadows(GameObject piece)
        {
            foreach (var renderer in piece.GetComponentsInChildren<Renderer>())
            {
                Assert.AreNotEqual(ShadowCastingMode.Off, renderer.shadowCastingMode, $"{piece.name}/{renderer.name} casts no shadow");
            }
        }

        private static GameObject Piece(string name)
        {
            var piece = GameObject.Find($"/Exterior/{name}");
            Assert.IsNotNull(piece, $"Exterior/{name} is missing");
            return piece;
        }

        /// <summary>The world bounds of every renderer under <paramref name="piece"/>.</summary>
        private static Bounds Bounds(GameObject piece)
        {
            var renderers = piece.GetComponentsInChildren<Renderer>();
            Assert.IsNotEmpty(renderers, $"{piece.name} has no renderer");
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1))
            {
                bounds.Encapsulate(renderer.bounds);
            }

            return bounds;
        }
    }
}
