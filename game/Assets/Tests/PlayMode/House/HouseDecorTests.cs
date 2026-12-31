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
    /// <summary>docs/specs/23-house-graybox.md section 8: the carpet, the dining rug, the fireplace painting and the pictures of rule 3.14.</summary>
    public sealed class HouseDecorTests : InputTestFixture
    {
        private const string Scene = "House";
        private const float Tolerance = 0.002f;
        private const string GreatRoom = "house-great-room";

        // Rule 3.2.
        private const float GreatHalfX = 10.668f;
        private const float GreatSouthZ = -9.144f;
        private const float GreatNorthZ = 5.4864f;
        private const float EntryHalfX = 1.9812f;

        // Rule 3.4.6: the mantel's top and the chimney's face and half width.
        private const float MantelTop = 2.4384f + 0.0762f;
        private const float ChimneyFace = 5.08f;
        private const float ChimneyHalfWidth = 1.1887f;

        // Rule 3.11.2: each door opening's half width and its casing bar.
        private const float DoorHalfWidth = 0.4572f;
        private const float CasingBar = 0.08f;

        // Rule 3.14.9.
        private const float Clearance = 0.3f;
        private const float PictureDepth = 0.04f;
        private const float PictureCenterY = 1.9f;

        // Rule 3.16.2 and 3.16.3: the south wall's windows span x 3.2004 to 10.3632 on each side; the high ones start at 3.048 m.
        private const float WindowInnerX = 3.2004f;
        private const float WindowOuterX = 10.3632f;
        private const float HighSill = 3.048f;

        private PlayerTestSupport _player = new PlayerTestSupport();

        /// <summary>Rule 3.14.2 and 3.14.3: each piece's name, kind, room and origin.</summary>
        private static (string Name, DecorKind Kind, string Room, Vector3 Position)[] Pieces() => new[]
        {
            ("Carpet", DecorKind.CARPET, GreatRoom, new Vector3(0f, 0f, -1.2f)),
            ("DiningRug", DecorKind.CARPET, GreatRoom, new Vector3(-7.0f, 0f, -0.6f)),
            ("FireplacePainting", DecorKind.PAINTING, GreatRoom, new Vector3(0f, 4.2672f, ChimneyFace)),
        };

        /// <summary>Rule 3.14.2: each rug's name, center x and z, and size along x and z.</summary>
        private static (string Name, float X, float Z, float Width, float Length)[] Rugs() => new[]
        {
            ("Carpet", 0f, -1.2f, 7.3152f, 7.3152f),
            ("DiningRug", -7.0f, -0.6f, 3.6576f, 5.1816f),
        };

        /// <summary>
        /// Rule 3.14.9 and the progress appendix: each picture's name, its center along its wall (z on the west and east walls, x on the
        /// south wall), its width and its height.
        /// </summary>
        private static (string Name, float Along, float Width, float Height)[] Pictures() => new[]
        {
            ("PictureWest1", -2.93f, 3.0f, 1.8f),
            ("PictureWest2", 0.3f, 2.4f, 1.5f),
            ("PictureEast1", -6.8f, 3.0f, 1.8f),
            ("PictureEast2", -1.6f, 2.0f, 1.4f),
            ("PictureEast3", 1.0f, 2.0f, 1.4f),
            ("PictureSouth1", -4.8f, 3.0f, 1.5f),
        };

        /// <summary>Rule 3.11.1: the door centers along z on a Great Room wall.</summary>
        private static float[] DoorsOn(string wall) => wall switch
        {
            "West" => new[] { -5.5f, 2.57f },
            "East" => new[] { -3.91f, 3.05f },
            _ => System.Array.Empty<float>(),
        };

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
        public IEnumerator EachPieceStandsAtItsPositionWithItsKindAndRoom()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, kind, room, position) in Pieces())
            {
                var piece = Piece(name);
                Assert.That(Vector3.Distance(position, piece.transform.position), Is.LessThan(Tolerance), $"{name} is at {piece.transform.position}");
                var authoring = piece.GetComponent<DecorAuthoring>();
                Assert.IsNotNull(authoring, $"{name} has no DecorAuthoring");
                Assert.AreEqual(kind, authoring.Kind, $"{name} kind");
                Assert.AreEqual(room, authoring.RoomId, $"{name} room");
            }
        }

        [UnityTest]
        public IEnumerator NoPieceHoldsAColliderAndEveryPartCastsShadows()
        {
            yield return _player.Load(Scene, false);
            var names = Pieces().Select(p => p.Name).Concat(PictureObjects().Select(p => p.name));
            foreach (var name in names)
            {
                var piece = Piece(name);
                Assert.AreEqual(0, piece.GetComponentsInChildren<Collider>().Length, $"{name} holds a collider");
                var renderers = piece.GetComponentsInChildren<Renderer>();
                Assert.IsNotEmpty(renderers, $"{name} has no parts");
                foreach (var renderer in renderers)
                {
                    Assert.AreNotEqual(ShadowCastingMode.Off, renderer.shadowCastingMode, $"{name}/{renderer.name} casts no shadow");
                }
            }
        }

        [UnityTest]
        public IEnumerator EachRugLiesOnTheFloorAtItsSize()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, x, z, width, length) in Rugs())
            {
                var bounds = Bounds(Piece(name));
                Assert.AreEqual(0f, bounds.min.y, Tolerance, $"{name} bottom");
                Assert.AreEqual(0.015f, bounds.size.y, Tolerance, $"{name} thickness");
                Assert.AreEqual(width, bounds.size.x, Tolerance, $"{name} width");
                Assert.AreEqual(length, bounds.size.z, Tolerance, $"{name} length");
                Assert.AreEqual(x, bounds.center.x, Tolerance, $"{name} center x");
                Assert.AreEqual(z, bounds.center.z, Tolerance, $"{name} center z");
            }
        }

        [UnityTest]
        public IEnumerator ThePaintingHangsOnTheChimneyFaceAboveTheMantel()
        {
            yield return _player.Load(Scene, false);
            var piece = Piece("FireplacePainting");
            var bounds = Bounds(piece);
            Assert.AreEqual(ChimneyFace, bounds.max.z, Tolerance, $"the painting's back is not on the chimney's face: {bounds}");
            Assert.AreEqual(0.05f, bounds.size.z, Tolerance, "painting depth");
            Assert.AreEqual(1.8288f, bounds.size.x, Tolerance, "painting width");
            Assert.AreEqual(1.3716f, bounds.size.y, Tolerance, "painting height");
            Assert.AreEqual(4.2672f, bounds.center.y, Tolerance, "painting center height");
            Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(-ChimneyHalfWidth), "the painting overhangs the chimney's west edge");
            Assert.That(bounds.max.x, Is.LessThanOrEqualTo(ChimneyHalfWidth), "the painting overhangs the chimney's east edge");
            Assert.That(bounds.min.y, Is.GreaterThan(MantelTop), "the painting does not clear the mantel");
            Assert.That(Vector3.Dot(piece.transform.forward, Vector3.back), Is.GreaterThan(0.999f), "the painting does not face south into the room");
        }

        [UnityTest]
        public IEnumerator EveryPictureHangsFlushOnABareGreatRoomWallClearOfDoors()
        {
            yield return _player.Load(Scene, false);
            var pictures = PictureObjects();
            CollectionAssert.AreEquivalent(Pictures().Select(p => p.Name), pictures.Select(p => p.name), "pictures under Decor");

            foreach (var picture in pictures)
            {
                var name = picture.name;
                var authoring = picture.GetComponent<DecorAuthoring>();
                Assert.AreEqual(GreatRoom, authoring.RoomId, $"{name} room");
                var wall = new[] { "West", "East", "South" }.FirstOrDefault(w => name.StartsWith($"Picture{w}"));
                Assert.IsNotNull(wall, $"{name} is not named Picture<West|East|South><n>");
                Assert.That(int.TryParse(name.Substring($"Picture{wall}".Length), out _), $"{name} has no number");

                var bounds = Bounds(picture);
                var alongZ = wall != "South";
                var (face, back, depth, inward) = wall switch
                {
                    "West" => (-GreatHalfX, bounds.min.x, bounds.size.x, Vector3.right),
                    "East" => (GreatHalfX, bounds.max.x, bounds.size.x, Vector3.left),
                    _ => (GreatSouthZ, bounds.min.z, bounds.size.z, Vector3.forward),
                };
                Assert.AreEqual(face, back, Tolerance, $"{name} is not flush on its wall: {bounds}");
                Assert.AreEqual(PictureDepth, depth, Tolerance, $"{name} depth");
                Assert.That(Vector3.Dot(picture.transform.forward, inward), Is.GreaterThan(0.999f), $"{name} does not face into the room");
                Assert.AreEqual(PictureCenterY, bounds.center.y, Tolerance, $"{name} center height");
                Assert.That(bounds.size.y, Is.InRange(1.2f - Tolerance, 1.8f + Tolerance), $"{name} height");

                var (from, to) = alongZ ? (bounds.min.z, bounds.max.z) : (bounds.min.x, bounds.max.x);
                Assert.That(to - from, Is.InRange(1.8f - Tolerance, 3.0f + Tolerance), $"{name} width");
                var (start, end) = alongZ ? (GreatSouthZ, GreatNorthZ) : (-GreatHalfX, GreatHalfX);
                Assert.That(from, Is.GreaterThanOrEqualTo(start + Clearance - Tolerance), $"{name} is too close to its wall's end");
                Assert.That(to, Is.LessThanOrEqualTo(end - Clearance + Tolerance), $"{name} is too close to its wall's end");

                if (!alongZ)
                {
                    // Rule 3.16: the east half holds a high and a low window, so pictures hang only on the west half, under the high window.
                    var opening = EntryHalfX + Clearance - Tolerance;
                    Assert.That(to, Is.LessThanOrEqualTo(-opening), $"{name} ({from} to {to}) is not on the south wall's west half clear of the entry");
                    Assert.That(from, Is.GreaterThanOrEqualTo(-WindowOuterX), $"{name} ({from} to {to}) is not below the high window");
                    Assert.That(to, Is.LessThanOrEqualTo(-WindowInnerX), $"{name} ({from} to {to}) is not below the high window");
                    Assert.That(bounds.max.y, Is.LessThanOrEqualTo(HighSill - Clearance + Tolerance), $"{name} is too close to the high window: top at {bounds.max.y}");
                }

                var expected = Pictures().First(p => p.Name == name);
                Assert.AreEqual(expected.Along, (from + to) / 2f, Tolerance, $"{name} center along its wall");
                Assert.AreEqual(expected.Width, to - from, Tolerance, $"{name} width");
                Assert.AreEqual(expected.Height, bounds.size.y, Tolerance, $"{name} height");

                foreach (var door in DoorsOn(wall!))
                {
                    var casing = DoorHalfWidth + CasingBar;
                    var gap = Mathf.Max(door - casing - to, from - (door + casing));
                    Assert.That(gap, Is.GreaterThanOrEqualTo(Clearance - Tolerance), $"{name} is {gap} m from the door casing at z {door}");
                }
            }

            foreach (var wall in new[] { "West", "East", "South" })
            {
                var spans = pictures
                    .Where(p => p.name.StartsWith($"Picture{wall}"))
                    .Select(p => Span(p, wall))
                    .OrderBy(s => s.From)
                    .ToArray();
                for (var i = 1; i < spans.Length; i++)
                {
                    var gap = spans[i].From - spans[i - 1].To;
                    Assert.That(gap, Is.GreaterThanOrEqualTo(Clearance - Tolerance), $"{spans[i - 1].Name} and {spans[i].Name} are {gap} m apart");
                }
            }
        }

        /// <summary>A picture's extent along its wall: x on the south wall, z on the west and east walls.</summary>
        private static (float From, float To, string Name) Span(GameObject picture, string wall)
        {
            var bounds = Bounds(picture);
            return wall == "South" ? (bounds.min.x, bounds.max.x, picture.name) : (bounds.min.z, bounds.max.z, picture.name);
        }

        /// <summary>Every <c>PICTURE</c> piece directly under <c>Decor</c>.</summary>
        private static GameObject[] PictureObjects()
        {
            var root = GameObject.Find("/Decor");
            Assert.IsNotNull(root, "the house has no Decor");
            return root.GetComponentsInChildren<DecorAuthoring>()
                .Where(a => a.Kind == DecorKind.PICTURE && a.transform.parent == root.transform)
                .Select(a => a.gameObject)
                .ToArray();
        }

        private static GameObject Piece(string name)
        {
            var piece = GameObject.Find($"/Decor/{name}");
            Assert.IsNotNull(piece, $"Decor/{name} is missing");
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
