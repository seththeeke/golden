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
    /// <summary>docs/specs/23-house-graybox.md section 8: the carpet, the fireplace painting, the entry mirror and the pictures of rule 3.14.</summary>
    public sealed class HouseDecorTests : InputTestFixture
    {
        private const string Scene = "House";
        private const float Tolerance = 0.002f;
        private const string GreatRoom = "house-great-room";
        private const string Entry = "house-entry";

        // Rule 3.2.
        private const float GreatHalfX = 13.4112f;
        private const float GreatHalfZ = 9.144f;
        private const float EntryHalfX = 1.9812f;

        // Rule 3.4.5: the mantel's top and the chimney's face and half width.
        private const float MantelTop = 2.4384f + 0.0762f;
        private const float ChimneyFace = 8.7376f;
        private const float ChimneyHalfWidth = 0.9144f;

        // Rule 3.11.2: each door opening's half width and its casing bar.
        private const float DoorHalfWidth = 0.4572f;
        private const float CasingBar = 0.08f;

        // Rule 3.14.9.
        private const float Clearance = 0.3f;
        private const float PictureDepth = 0.03f;
        private const float PictureCenterY = 1.6f;

        private PlayerTestSupport _player = new PlayerTestSupport();

        /// <summary>Rule 3.14.2 to 3.14.4: each piece's name, kind, room and origin.</summary>
        private static (string Name, DecorKind Kind, string Room, Vector3 Position)[] Pieces() => new[]
        {
            ("Carpet", DecorKind.CARPET, GreatRoom, new Vector3(0f, 0f, 0.5f)),
            ("FireplacePainting", DecorKind.PAINTING, GreatRoom, new Vector3(0f, 4.2672f, ChimneyFace)),
            ("EntryMirror", DecorKind.MIRROR, Entry, new Vector3(EntryHalfX, 0.15f + (1.6764f / 2f), -10.8204f)),
        };

        /// <summary>Rule 3.11.1: the door centers along z on a Great Room wall.</summary>
        private static float[] DoorsOn(string wall) => wall switch
        {
            "West" => new[] { -0.8f, 5.5f },
            "East" => new[] { -2.6f, 6.1f },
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
            yield return _player.Load(Scene);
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
            yield return _player.Load(Scene);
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
        public IEnumerator TheCarpetLiesOnTheFloorUnderTheLivingRoom()
        {
            yield return _player.Load(Scene);
            var bounds = Bounds(Piece("Carpet"));
            Assert.AreEqual(0f, bounds.min.y, Tolerance, "carpet bottom");
            Assert.AreEqual(0.015f, bounds.size.y, Tolerance, "carpet thickness");
            Assert.AreEqual(6.096f, bounds.size.x, Tolerance, "carpet width");
            Assert.AreEqual(4.8768f, bounds.size.z, Tolerance, "carpet length");
            Assert.AreEqual(0f, bounds.center.x, Tolerance, "carpet center x");
            Assert.AreEqual(0.5f, bounds.center.z, Tolerance, "carpet center z");
        }

        [UnityTest]
        public IEnumerator ThePaintingHangsOnTheChimneyFaceAboveTheMantel()
        {
            yield return _player.Load(Scene);
            var piece = Piece("FireplacePainting");
            var bounds = Bounds(piece);
            Assert.AreEqual(ChimneyFace, bounds.max.z, Tolerance, $"the painting's back is not on the chimney's face: {bounds}");
            Assert.AreEqual(0.05f, bounds.size.z, Tolerance, "painting depth");
            Assert.AreEqual(1.3716f, bounds.size.x, Tolerance, "painting width");
            Assert.AreEqual(1.0668f, bounds.size.y, Tolerance, "painting height");
            Assert.AreEqual(4.2672f, bounds.center.y, Tolerance, "painting center height");
            Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(-ChimneyHalfWidth), "the painting overhangs the chimney's west edge");
            Assert.That(bounds.max.x, Is.LessThanOrEqualTo(ChimneyHalfWidth), "the painting overhangs the chimney's east edge");
            Assert.That(bounds.min.y, Is.GreaterThan(MantelTop), "the painting does not clear the mantel");
            Assert.That(Vector3.Dot(piece.transform.forward, Vector3.back), Is.GreaterThan(0.999f), "the painting does not face south into the room");
        }

        [UnityTest]
        public IEnumerator TheMirrorHangsOnTheEntryEastWallOppositeTheBench()
        {
            yield return _player.Load(Scene);
            var piece = Piece("EntryMirror");
            var bounds = Bounds(piece);
            Assert.AreEqual(EntryHalfX, bounds.max.x, Tolerance, $"the mirror's back is not on the entry's east wall: {bounds}");
            Assert.AreEqual(0.04f, bounds.size.x, Tolerance, "mirror depth");
            Assert.AreEqual(0.6096f, bounds.size.z, Tolerance, "mirror width");
            Assert.AreEqual(1.6764f, bounds.size.y, Tolerance, "mirror height");
            Assert.AreEqual(0.15f, bounds.min.y, Tolerance, "mirror bottom");
            Assert.AreEqual(-10.8204f, bounds.center.z, Tolerance, "mirror center z");
            Assert.That(Vector3.Dot(piece.transform.forward, Vector3.left), Is.GreaterThan(0.999f), "the mirror does not face west");
        }

        [UnityTest]
        public IEnumerator EveryPictureHangsFlushOnABareGreatRoomWallClearOfDoors()
        {
            yield return _player.Load(Scene);
            var pictures = PictureObjects();
            Assert.That(pictures.Length, Is.InRange(8, 12), "pictures under Decor");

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
                    _ => (-GreatHalfZ, bounds.min.z, bounds.size.z, Vector3.forward),
                };
                Assert.AreEqual(face, back, Tolerance, $"{name} is not flush on its wall: {bounds}");
                Assert.AreEqual(PictureDepth, depth, Tolerance, $"{name} depth");
                Assert.That(Vector3.Dot(picture.transform.forward, inward), Is.GreaterThan(0.999f), $"{name} does not face into the room");
                Assert.AreEqual(PictureCenterY, bounds.center.y, Tolerance, $"{name} center height");

                var (from, to) = alongZ ? (bounds.min.z, bounds.max.z) : (bounds.min.x, bounds.max.x);
                Assert.That(to - from, Is.InRange(0.6f - Tolerance, 1.5f + Tolerance), $"{name} width");
                var end = alongZ ? GreatHalfZ : GreatHalfX;
                Assert.That(from, Is.GreaterThanOrEqualTo(-end + Clearance - Tolerance), $"{name} is too close to its wall's end");
                Assert.That(to, Is.LessThanOrEqualTo(end - Clearance + Tolerance), $"{name} is too close to its wall's end");

                if (!alongZ)
                {
                    var opening = EntryHalfX + Clearance - Tolerance;
                    Assert.That(to <= -opening || from >= opening, $"{name} ({from} to {to}) is too close to the entry opening");
                }

                foreach (var door in DoorsOn(wall!))
                {
                    var casing = DoorHalfWidth + CasingBar;
                    var gap = Mathf.Max(door - casing - to, from - (door + casing));
                    Assert.That(gap, Is.GreaterThanOrEqualTo(Clearance - Tolerance), $"{name} is {gap} m from the door casing at z {door}");
                }
            }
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
