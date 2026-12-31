using System.Collections;
using System.Linq;
using Golden.Runtime.Architecture;
using Golden.Runtime.Furniture;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>
    /// docs/specs/23-house-graybox.md section 8 and legs HOUSE-18 and HOUSE-19: the boy's and girl's bedrooms and the Jack and Jill bath
    /// of rule 3.30, with the girl's studio and the full-size bath as revised on 2026-12-31.
    /// </summary>
    public sealed class HouseKidsTests : InputTestFixture
    {
        private const string Scene = "House";
        private const string BoyRoom = "house-kid-boy";
        private const string GirlRoom = "house-kid-girl";
        private const string BathRoom = "house-kids-bath";
        private const string BoyFurniture = "/KidBoyFurniture";
        private const string GirlFurniture = "/KidGirlFurniture";
        private const string BathFurniture = "/KidsBathFurniture";
        private const int EnvironmentLayer = 6;
        private const float Tolerance = 0.002f;
        private const float RayLength = 100f;
        private const float Wall = 0.2f;
        private const float Height = 3.6576f;

        // Rule 3.9.3 in a 12 ft room: the baseboard's top and the crown's bottom.
        private const float BaseboardTop = 0.1334f;
        private const float CrownBottom = 3.5576f;

        // Rule 3.23.5 with rule 3.11.2: each door's casing half width, its opening's head and the clear depth kept in front of it.
        private const float CasingHalfWidth = 0.5372f;
        private const float OpeningHeight = 2.4384f;
        private const float DoorClearance = 1.2f;

        // Rule 3.18.5: the downlights' height and their least distance from every wall.
        private const float DownlightY = 3.6376f;
        private const float WallClearance = 0.6f;

        // Rule 3.30.1: a full-size mattress is at least 54 by 75 in; the closets are 0.6 m deep and 2.4 m high.
        private const float FullMattressWidth = 1.37f;
        private const float FullMattressLength = 1.9f;
        private const float ClosetDepth = 0.6f;
        private const float ClosetHeight = 2.4f;

        private PlayerTestSupport _player = new PlayerTestSupport();

        /// <summary>Rule 3.23.2: each room's shell, furniture root, id, interior bounds, a point under its ceiling clear of every piece, and its light count.</summary>
        private static (string Shell, string Furniture, string Room, float West, float East, float South, float North, Vector3 Middle, int Lights)[] Rooms() => new[]
        {
            ("/House/KidBoy", BoyFurniture, BoyRoom, 24.2f, 33.3f, 4.4f, 13.4f, new Vector3(28.0f, 3.0f, 9.0f), 8),
            ("/House/KidGirl", GirlFurniture, GirlRoom, 15.4f, 33.3f, 13.6f, 21.0f, new Vector3(26.5f, 3.0f, 17.3f), 20),
            ("/House/KidsBath", BathFurniture, BathRoom, 33.5f, 39.5f, 9.6f, 17.2f, new Vector3(35.0f, 3.0f, 13.4f), 8),
        };

        /// <summary>
        /// Rules 3.4.4 and 3.30.1: each window's path, whether its wall runs along x, its center along the wall, its half width, its sill
        /// and head, its wall's center plane, and its outward direction across the wall (+1 or -1).
        /// </summary>
        private static (string Path, bool AlongX, float Center, float HalfWidth, float Sill, float Head, float Plane, float Outward)[] Windows() => new[]
        {
            ("/House/KidBoy/BoyWindowEast", false, 7.0f, 1.8f, 0.15f, 3.45f, 33.4f, 1f),
            ("/House/KidGirl/GirlWindowWest", false, 17.3f, 1.8f, 0.15f, 3.45f, 15.3f, -1f),
            ("/House/KidGirl/GirlWindowNorth1", true, 18.5f, 1.8f, 0.15f, 3.45f, 21.1f, 1f),
            ("/House/KidGirl/GirlWindowNorth2", true, 24.3f, 1.8f, 0.15f, 3.45f, 21.1f, 1f),
            ("/House/KidGirl/GirlWindowNorth3", true, 30.1f, 1.8f, 0.15f, 3.45f, 21.1f, 1f),
            ("/House/KidGirl/GirlWindowEast", false, 19.2f, 1.2f, 0.15f, 3.45f, 33.4f, 1f),
            ("/House/KidsBath/KidsBathWindowEast", false, 14.9f, 0.6f, 2.3f, 3.3f, 39.6f, 1f),
            ("/House/KidsBath/KidsBathWindowSouth", true, 36.2f, 0.6f, 2.3f, 3.3f, 9.5f, -1f),
        };

        /// <summary>Rules 3.30.1 to 3.30.3: every furniture piece and its kind, each with one collider on its root.</summary>
        private static (string Root, string Name, FurnitureKind Kind)[] FurniturePieces() => new[]
        {
            (BoyFurniture, "BoyBed", FurnitureKind.KID_BED),
            (BoyFurniture, "BoyNightstand1", FurnitureKind.NIGHTSTAND),
            (BoyFurniture, "BoyNightstand2", FurnitureKind.NIGHTSTAND),
            (BoyFurniture, "BoyLamp1", FurnitureKind.LAMP),
            (BoyFurniture, "BoyLamp2", FurnitureKind.LAMP),
            (BoyFurniture, "BoyCloset", FurnitureKind.KID_CLOSET),
            (BoyFurniture, "BoyDresser", FurnitureKind.DRESSER),
            (BoyFurniture, "BoyDesk", FurnitureKind.KID_DESK),
            (BoyFurniture, "BoyDeskChair", FurnitureKind.CHAIR),
            (BoyFurniture, "HeroPedestal", FurnitureKind.KID_PEDESTAL),
            (GirlFurniture, "GirlBed", FurnitureKind.KID_BED),
            (GirlFurniture, "GirlNightstand1", FurnitureKind.NIGHTSTAND),
            (GirlFurniture, "GirlNightstand2", FurnitureKind.NIGHTSTAND),
            (GirlFurniture, "GirlLamp1", FurnitureKind.LAMP),
            (GirlFurniture, "GirlLamp2", FurnitureKind.LAMP),
            (GirlFurniture, "GirlCloset", FurnitureKind.KID_CLOSET),
            (GirlFurniture, "GirlDresser", FurnitureKind.DRESSER),
            (GirlFurniture, "GirlDesk", FurnitureKind.KID_DESK),
            (GirlFurniture, "GirlDeskChair", FurnitureKind.CHAIR),
            (GirlFurniture, "StudioDeskNorth", FurnitureKind.KID_DESK),
            (GirlFurniture, "StudioDeskWest", FurnitureKind.KID_DESK),
            (GirlFurniture, "StudioStool1", FurnitureKind.STOOL),
            (GirlFurniture, "StudioStool2", FurnitureKind.STOOL),
            (GirlFurniture, "StudioStool3", FurnitureKind.STOOL),
            (GirlFurniture, "StudioStool4", FurnitureKind.STOOL),
            (GirlFurniture, "SupplyShelf1", FurnitureKind.KID_SUPPLY_SHELF),
            (GirlFurniture, "SupplyShelf2", FurnitureKind.KID_SUPPLY_SHELF),
            (GirlFurniture, "CraftTable", FurnitureKind.KID_CRAFT_TABLE),
            (GirlFurniture, "StudioEasel1", FurnitureKind.KID_EASEL),
            (GirlFurniture, "StudioEasel2", FurnitureKind.KID_EASEL),
            (GirlFurniture, "StudioEasel3", FurnitureKind.KID_EASEL),
            (GirlFurniture, "PaintingStation", FurnitureKind.KID_PAINTING_STATION),
            (BathFurniture, "KidsBathLinen", FurnitureKind.TALL_CABINET),
        };

        /// <summary>Rules 3.30.2 to 3.30.4: every dressing piece, its kind and whether it is a bath fixture with one collider on its root.</summary>
        private static (string Root, string Name, DecorKind Kind, bool Solid)[] DecorPieces() => new[]
        {
            (BoyFurniture, "BoyRug", DecorKind.CARPET, false),
            (BoyFurniture, "HeroShield", DecorKind.KID_HERO_PROP, false),
            (BoyFurniture, "HeroShelf", DecorKind.KID_WALL_SHELF, false),
            (BoyFurniture, "HeroHelmet", DecorKind.KID_HERO_PROP, false),
            (BoyFurniture, "HeroHammer", DecorKind.KID_HERO_PROP, false),
            (BoyFurniture, "HeroGauntlet", DecorKind.KID_HERO_PROP, false),
            (BoyFurniture, "HeroMask", DecorKind.KID_HERO_PROP, false),
            (BoyFurniture, "HeroWingedHelmet", DecorKind.KID_HERO_PROP, false),
            (BoyFurniture, "HeroPoster1", DecorKind.PICTURE, false),
            (BoyFurniture, "HeroPoster2", DecorKind.PICTURE, false),
            (BoyFurniture, "HeroPoster3", DecorKind.PICTURE, false),
            (BoyFurniture, "HeroPoster4", DecorKind.PICTURE, false),
            (BoyFurniture, "HeroPoster5", DecorKind.PICTURE, false),
            (GirlFurniture, "GirlRug", DecorKind.CARPET, false),
            (GirlFurniture, "StudioRugNorth", DecorKind.CARPET, false),
            (GirlFurniture, "StudioRugWest", DecorKind.CARPET, false),
            (GirlFurniture, "StudioRugCenter", DecorKind.CARPET, false),
            (GirlFurniture, "StudioSuppliesNorth1", DecorKind.KID_ART_SUPPLY, false),
            (GirlFurniture, "StudioSuppliesNorth2", DecorKind.KID_ART_SUPPLY, false),
            (GirlFurniture, "StudioSuppliesNorth3", DecorKind.KID_ART_SUPPLY, false),
            (GirlFurniture, "StudioSuppliesNorth4", DecorKind.KID_ART_SUPPLY, false),
            (GirlFurniture, "StudioSuppliesNorth5", DecorKind.KID_ART_SUPPLY, false),
            (GirlFurniture, "StudioSuppliesNorth6", DecorKind.KID_ART_SUPPLY, false),
            (GirlFurniture, "StudioSuppliesNorth7", DecorKind.KID_ART_SUPPLY, false),
            (GirlFurniture, "StudioSuppliesNorth8", DecorKind.KID_ART_SUPPLY, false),
            (GirlFurniture, "StudioSuppliesWest1", DecorKind.KID_ART_SUPPLY, false),
            (GirlFurniture, "StudioSuppliesWest2", DecorKind.KID_ART_SUPPLY, false),
            (GirlFurniture, "StudioSuppliesWest3", DecorKind.KID_ART_SUPPLY, false),
            (GirlFurniture, "CraftSupplies", DecorKind.KID_ART_SUPPLY, false),
            (GirlFurniture, "FabricBolts", DecorKind.KID_ART_SUPPLY, false),
            (GirlFurniture, "YarnBasket1", DecorKind.KID_YARN_BASKET, false),
            (GirlFurniture, "YarnBasket2", DecorKind.KID_YARN_BASKET, false),
            (GirlFurniture, "YarnBasket3", DecorKind.KID_YARN_BASKET, false),
            (GirlFurniture, "YarnBasket4", DecorKind.KID_YARN_BASKET, false),
            (GirlFurniture, "YarnBasket5", DecorKind.KID_YARN_BASKET, false),
            (GirlFurniture, "SplashPoster1", DecorKind.PICTURE, false),
            (GirlFurniture, "SplashPoster2", DecorKind.PICTURE, false),
            (GirlFurniture, "SplashPoster3", DecorKind.PICTURE, false),
            (GirlFurniture, "SplashPoster4", DecorKind.PICTURE, false),
            (GirlFurniture, "SplashPoster5", DecorKind.PICTURE, false),
            (BathFurniture, "KidsBathTub", DecorKind.BATH_TUB, true),
            (BathFurniture, "KidsBathVanity", DecorKind.BATH_VANITY, true),
            (BathFurniture, "KidsBathMirror1", DecorKind.BATH_MIRROR, false),
            (BathFurniture, "KidsBathMirror2", DecorKind.BATH_MIRROR, false),
            (BathFurniture, "KidsBathShower", DecorKind.BATH_SHOWER, true),
            (BathFurniture, "KidsBathToilet", DecorKind.BATH_TOILET, true),
            (BathFurniture, "KidsBathTowelBar1", DecorKind.BATH_TOWEL_BAR, false),
            (BathFurniture, "KidsBathTowelBar2", DecorKind.BATH_TOWEL_BAR, false),
            (BathFurniture, "KidsBathTowelBar3", DecorKind.BATH_TOWEL_BAR, false),
            (BathFurniture, "KidsBathTowelBar4", DecorKind.BATH_TOWEL_BAR, false),
            (BathFurniture, "KidsBathMat", DecorKind.CARPET, false),
            (BathFurniture, "KidsBathVanityMat", DecorKind.CARPET, false),
        };

        /// <summary>
        /// Rule 3.23.5: the space kept clear in front of every door on each room's side: the casing's width along the wall, 1.2 m into
        /// the room, from the floor to the opening's head, with the furniture root whose pieces must stay out of it.
        /// </summary>
        private static (string Door, string Root, Bounds Zone)[] DoorZones() => new[]
        {
            ("the east hall door", BoyFurniture, AlongX(26.0f, 4.4f, 4.4f + DoorClearance)),
            ("the bath door on the boy's side", BoyFurniture, AlongZ(11.5f, 33.3f - DoorClearance, 33.3f)),
            ("the north hall door", GirlFurniture, AlongX(17.5f, 13.6f, 13.6f + DoorClearance)),
            ("the bath door on the girl's side", GirlFurniture, AlongZ(15.3f, 33.3f - DoorClearance, 33.3f)),
            ("the boy's bath door", BathFurniture, AlongZ(11.5f, 33.5f, 33.5f + DoorClearance)),
            ("the girl's bath door", BathFurniture, AlongZ(15.3f, 33.5f, 33.5f + DoorClearance)),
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

        private static GameObject Find(string path)
        {
            var found = GameObject.Find(path);
            Assert.IsNotNull(found, $"the house has no {path}");
            return found;
        }

        /// <summary>The nearest Environment hit from <paramref name="origin"/> along <paramref name="direction"/>.</summary>
        private static RaycastHit Nearest(Vector3 origin, Vector3 direction)
        {
            Assert.IsTrue(
                Physics.Raycast(origin, direction, out var hit, RayLength, 1 << EnvironmentLayer, QueryTriggerInteraction.Ignore),
                $"a ray from {origin} along {direction} meets nothing");
            return hit;
        }

        private static Bounds RendererBounds(GameObject piece)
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

        /// <summary>A door zone in a wall along x: the casing's width around <paramref name="x"/>, from <paramref name="z0"/> to <paramref name="z1"/>, a hair inside so touching does not count.</summary>
        private static Bounds AlongX(float x, float z0, float z1)
        {
            var bounds = new Bounds();
            bounds.SetMinMax(new Vector3(x - CasingHalfWidth, 0.01f, z0 + 0.01f), new Vector3(x + CasingHalfWidth, OpeningHeight, z1 - 0.01f));
            return bounds;
        }

        /// <summary>A door zone in a wall along z: the casing's width around <paramref name="z"/>, from <paramref name="x0"/> to <paramref name="x1"/>.</summary>
        private static Bounds AlongZ(float z, float x0, float x1)
        {
            var bounds = new Bounds();
            bounds.SetMinMax(new Vector3(x0 + 0.01f, 0.01f, z - CasingHalfWidth), new Vector3(x1 - 0.01f, OpeningHeight, z + CasingHalfWidth));
            return bounds;
        }

        /// <summary>The interior bounds of the room whose furniture lies under <paramref name="root"/>.</summary>
        private static (float West, float East, float South, float North) Interior(string root)
        {
            var room = Rooms().Single(r => r.Furniture == root);
            return (room.West, room.East, room.South, room.North);
        }

        private static void AssertInsideRoom(Bounds bounds, string root, string name)
        {
            var (west, east, south, north) = Interior(root);
            Assert.GreaterOrEqual(bounds.min.x, west - Tolerance, $"{name} reaches past the west wall: {bounds}");
            Assert.LessOrEqual(bounds.max.x, east + Tolerance, $"{name} reaches past the east wall: {bounds}");
            Assert.GreaterOrEqual(bounds.min.z, south - Tolerance, $"{name} reaches past the south wall: {bounds}");
            Assert.LessOrEqual(bounds.max.z, north + Tolerance, $"{name} reaches past the north wall: {bounds}");
            Assert.GreaterOrEqual(bounds.min.y, -Tolerance, $"{name} reaches under the floor: {bounds}");
            Assert.Less(bounds.max.y, CrownBottom, $"{name} reaches into the crown: {bounds}");
        }

        [UnityTest]
        public IEnumerator RaysFromEachRoomMeetItsShellAtItsInteriorBounds()
        {
            yield return _player.Load(Scene, false);
            foreach (var part in new[] { "/House/KidBoy/WallWest", "/House/KidBoy/WallNorth", "/House/KidGirl/WallSouth", "/House/KidGirl/WallEast1", "/House/KidsBath/WallWest1", "/House/KidsBath/WallSouth1", "/House/KidsBath/WallNorth", "/House/KidsBath/WallEast1" })
            {
                Find(part);
            }

            foreach (var room in Rooms())
            {
                Find($"{room.Shell}/Floor");
                Find($"{room.Shell}/Ceiling");
                Assert.AreEqual(room.West, Nearest(room.Middle, Vector3.left).point.x, Tolerance, $"{room.Shell}'s west wall");
                Assert.AreEqual(room.East, Nearest(room.Middle, Vector3.right).point.x, Tolerance, $"{room.Shell}'s east wall");
                Assert.AreEqual(room.South, Nearest(room.Middle, Vector3.back).point.z, Tolerance, $"{room.Shell}'s south wall");
                Assert.AreEqual(room.North, Nearest(room.Middle, Vector3.forward).point.z, Tolerance, $"{room.Shell}'s north wall");
                Assert.AreEqual(Height, Nearest(room.Middle, Vector3.up).point.y, Tolerance, $"{room.Shell}'s ceiling");
                Assert.AreEqual(0f, Nearest(room.Middle, Vector3.down).point.y, Tolerance, $"{room.Shell}'s floor");
            }
        }

        [UnityTest]
        public IEnumerator EachWindowStandsAtItsBoundsWithItsStopAndARayThroughItLeavesTheHouse()
        {
            yield return _player.Load(Scene, false);
            foreach (var w in Windows())
            {
                var window = Find(w.Path);
                var glass = window.transform.Find("Glass");
                Assert.IsNotNull(glass, $"{w.Path} has no Glass");
                var bounds = glass.GetComponent<Renderer>().bounds;
                var (from, to, plane) = w.AlongX ? (bounds.min.x, bounds.max.x, bounds.center.z) : (bounds.min.z, bounds.max.z, bounds.center.x);
                Assert.AreEqual(w.Center - w.HalfWidth, from, Tolerance, $"{w.Path}'s first edge: {bounds}");
                Assert.AreEqual(w.Center + w.HalfWidth, to, Tolerance, $"{w.Path}'s second edge: {bounds}");
                Assert.AreEqual(w.Plane, plane, Tolerance, $"{w.Path}'s plane: {bounds}");
                Assert.AreEqual(w.Sill, bounds.min.y, Tolerance, $"{w.Path}'s sill: {bounds}");
                Assert.AreEqual(w.Head, bounds.max.y, Tolerance, $"{w.Path}'s head: {bounds}");
                Assert.Greater(bounds.min.y, BaseboardTop, $"{w.Path} reaches into the baseboard: {bounds}");
                Assert.Less(bounds.max.y, CrownBottom, $"{w.Path} reaches into the crown: {bounds}");
                HouseWindowStops.AssertStop(window, bounds);

                // From 1 m inside the room at the window's middle height, out and slightly up through the pane: nothing is hit before
                // the wall's outer face.
                var across = w.AlongX ? Vector3.forward : Vector3.right;
                var along = w.AlongX ? Vector3.right : Vector3.forward;
                var inner = w.Plane - (w.Outward * ((Wall / 2f) + 1f));
                var origin = (along * w.Center) + (across * inner) + (Vector3.up * ((w.Sill + w.Head) / 2f));
                var direction = ((across * w.Outward) + (Vector3.up * 0.25f)).normalized;
                var outer = w.Plane + (w.Outward * (Wall / 2f));
                var hits = Physics.RaycastAll(origin, direction, RayLength, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                    .Where(h => h.collider.GetComponent<CharacterController>() == null && h.collider.name != "Opening");
                foreach (var hit in hits)
                {
                    var reach = Vector3.Dot(hit.point, across) * w.Outward;
                    Assert.GreaterOrEqual(reach, (outer * w.Outward) - Tolerance, $"the ray through {w.Path} hit {hit.collider.name} at {hit.point}");
                }
            }
        }

        [UnityTest]
        public IEnumerator EveryFurniturePieceStandsInItsRoomWithOneColliderOnItsRoot()
        {
            yield return _player.Load(Scene, false);
            foreach (var (root, name, kind) in FurniturePieces())
            {
                var piece = Find($"{root}/{name}");
                var authoring = piece.GetComponent<FurnitureAuthoring>();
                Assert.IsNotNull(authoring, $"{name} has no FurnitureAuthoring");
                Assert.AreEqual(kind, authoring.Kind, name);
                Assert.AreEqual(name, authoring.Label, name);
                Assert.IsTrue(piece.isStatic, $"{name} is not static");
                var colliders = piece.GetComponentsInChildren<Collider>(true);
                Assert.AreEqual(1, colliders.Length, $"{name} has {colliders.Length} colliders");
                Assert.IsInstanceOf<BoxCollider>(colliders[0], name);
                Assert.AreSame(piece, colliders[0].gameObject, $"{name}'s collider is not on its root");
                Assert.AreEqual(EnvironmentLayer, piece.layer, name);
                Assert.IsFalse(colliders[0].isTrigger, name);
                AssertInsideRoom(colliders[0].bounds, root, name);
                AssertInsideRoom(RendererBounds(piece), root, name);
            }
        }

        [UnityTest]
        public IEnumerator EveryDressingPieceStandsInItsRoomAndOnlyTheBathFixturesHoldColliders()
        {
            yield return _player.Load(Scene, false);
            foreach (var (root, name, kind, solid) in DecorPieces())
            {
                var piece = Find($"{root}/{name}");
                var authoring = piece.GetComponent<DecorAuthoring>();
                Assert.IsNotNull(authoring, $"{name} has no DecorAuthoring");
                Assert.AreEqual(kind, authoring.Kind, name);
                Assert.AreEqual(Rooms().Single(r => r.Furniture == root).Room, authoring.RoomId, name);
                var colliders = piece.GetComponentsInChildren<Collider>(true);
                if (solid)
                {
                    Assert.AreEqual(1, colliders.Length, $"{name} has {colliders.Length} colliders");
                    Assert.AreSame(piece, colliders[0].gameObject, $"{name}'s collider is not on its root");
                    AssertInsideRoom(colliders[0].bounds, root, name);
                }
                else
                {
                    Assert.AreEqual(0, colliders.Length, $"{name} holds colliders: {string.Join(", ", colliders.Select(c => c.name))}");
                }

                AssertInsideRoom(RendererBounds(piece), root, name);
            }

            foreach (var root in new[] { BoyFurniture, GirlFurniture, BathFurniture })
            {
                var listed = FurniturePieces().Count(p => p.Root == root) + DecorPieces().Count(p => p.Root == root);
                Assert.AreEqual(listed, Find(root).transform.childCount, $"{root} holds pieces the tests do not list");
            }
        }

        [UnityTest]
        public IEnumerator TheHeroPropsAndTheStudioPiecesStandWhereRule330PutsThem()
        {
            yield return _player.Load(Scene, false);

            // The shield: about 0.6 m across, on the wall, in several bold materials.
            var shield = Find($"{BoyFurniture}/HeroShield");
            var shieldBounds = RendererBounds(shield);
            Assert.AreEqual(0.6f, shieldBounds.size.x, 0.02f, $"the shield's width: {shieldBounds}");
            Assert.AreEqual(0.6f, shieldBounds.size.y, 0.02f, $"the shield's height: {shieldBounds}");
            Assert.AreEqual(4.4f, shieldBounds.min.z, Tolerance, $"the shield is not on the south wall: {shieldBounds}");
            Assert.GreaterOrEqual(shield.GetComponentsInChildren<Renderer>().Select(r => r.sharedMaterial).Distinct().Count(), 3, "the shield's materials");
            Assert.AreEqual(5, shield.GetComponentsInChildren<Transform>().Count(t => t.name.StartsWith("StarPoint", System.StringComparison.Ordinal)), "the shield's star points");

            // The hammer: the dev tool's model at 1.5 times its size, resting on the pedestal's top.
            var hammer = Find($"{BoyFurniture}/HeroHammer");
            var model = hammer.transform.Find("HammerScale/HammerModel");
            Assert.IsNotNull(model, "HeroHammer has no HammerModel");
            Assert.AreEqual(1.5f, model.lossyScale.x, Tolerance, "the hammer's scale");
            var pedestal = Find($"{BoyFurniture}/HeroPedestal").GetComponent<BoxCollider>().bounds;
            var hammerBounds = RendererBounds(hammer);
            Assert.AreEqual(pedestal.max.y, hammerBounds.min.y, 0.02f, $"the hammer does not rest on the pedestal: {hammerBounds}");
            Assert.IsTrue(pedestal.Contains(new Vector3(hammerBounds.center.x, pedestal.center.y, hammerBounds.center.z)), $"the hammer is not over the pedestal: {hammerBounds}");

            // The helmet on its shelf; the gauntlet and the mask on the dresser; the winged helmet on the desk.
            var shelf = RendererBounds(Find($"{BoyFurniture}/HeroShelf"));
            Assert.AreEqual(shelf.max.y, RendererBounds(Find($"{BoyFurniture}/HeroHelmet")).min.y, 0.01f, "the helmet does not sit on its shelf");
            foreach (var part in new[] { "Dome", "FacePlate", "EyeSlitLeft", "EyeSlitRight", "Jaw" })
            {
                Assert.IsNotNull(Find($"{BoyFurniture}/HeroHelmet").transform.Find(part), $"the helmet has no {part}");
            }

            var dresser = Find($"{BoyFurniture}/BoyDresser").GetComponent<BoxCollider>().bounds;
            foreach (var prop in new[] { "HeroGauntlet", "HeroMask" })
            {
                Assert.AreEqual(dresser.max.y, RendererBounds(Find($"{BoyFurniture}/{prop}")).min.y, 0.01f, $"{prop} does not stand on the dresser");
            }

            Assert.IsNotNull(Find($"{BoyFurniture}/HeroGauntlet").transform.Find("Gem"), "the gauntlet has no gem");
            var desk = Find($"{BoyFurniture}/BoyDesk").GetComponent<BoxCollider>().bounds;
            Assert.AreEqual(desk.max.y, RendererBounds(Find($"{BoyFurniture}/HeroWingedHelmet")).min.y, 0.01f, "the winged helmet does not stand on the desk");

            // The studio: three easels with canvases, supplies on the craft table, jars and brushes at the painting station, yarn in baskets.
            foreach (var easel in new[] { "StudioEasel1", "StudioEasel2", "StudioEasel3" })
            {
                Assert.IsNotNull(Find($"{GirlFurniture}/{easel}").transform.Find("Canvas"), $"{easel} holds no canvas");
            }

            var table = Find($"{GirlFurniture}/CraftTable").GetComponent<BoxCollider>().bounds;
            var supplies = Find($"{GirlFurniture}/CraftSupplies");
            Assert.AreEqual(table.max.y, RendererBounds(supplies).min.y, 0.01f, "the supplies do not lie on the craft table");
            foreach (var part in new[] { "PaperStack1", "Jar1", "ScissorsBladeA" })
            {
                Assert.IsNotNull(supplies.transform.Find(part), $"the craft supplies hold no {part}");
            }

            var station = Find($"{GirlFurniture}/PaintingStation").transform;
            Assert.GreaterOrEqual(station.Cast<Transform>().Count(t => t.name.StartsWith("PaintJar", System.StringComparison.Ordinal)), 4, "the painting station's paint jars");
            Assert.GreaterOrEqual(station.Cast<Transform>().Count(t => t.name.StartsWith("BrushCup", System.StringComparison.Ordinal)), 1, "the painting station's brush cups");
            foreach (var supplyShelf in new[] { "SupplyShelf1", "SupplyShelf2" })
            {
                Assert.GreaterOrEqual(Find($"{GirlFurniture}/{supplyShelf}").transform.Cast<Transform>().Count(t => t.name.StartsWith("Bin", System.StringComparison.Ordinal) && !t.name.StartsWith("BinLabel", System.StringComparison.Ordinal)), 6, $"{supplyShelf}'s bins");
            }

            for (var i = 1; i <= 5; i++)
            {
                Assert.GreaterOrEqual(Find($"{GirlFurniture}/YarnBasket{i}").transform.Cast<Transform>().Count(t => t.name.StartsWith("YarnBall", System.StringComparison.Ordinal)), 3, $"YarnBasket{i}'s yarn");
            }

            // At least four posters in each bedroom, the girl's splashed in at least three colours.
            Assert.GreaterOrEqual(Find(BoyFurniture).transform.Cast<Transform>().Count(t => t.name.StartsWith("HeroPoster", System.StringComparison.Ordinal)), 4, "hero posters");
            var splash = Find(GirlFurniture).transform.Cast<Transform>().Where(t => t.name.StartsWith("SplashPoster", System.StringComparison.Ordinal)).ToArray();
            Assert.GreaterOrEqual(splash.Length, 4, "colour-splash posters");
            foreach (var poster in splash)
            {
                var colours = poster.Cast<Transform>().Where(t => t.name.StartsWith("Splash", System.StringComparison.Ordinal)).Select(t => t.GetComponent<Renderer>().sharedMaterial).Distinct().Count();
                Assert.GreaterOrEqual(colours, 3, $"{poster.name}'s colours");
            }
        }

        [UnityTest]
        public IEnumerator TheStudioDesksWrapTheGirlsNorthWestCornerOnRugsUnderPilesOfSupplies()
        {
            yield return _player.Load(Scene, false);

            // Rule 3.30.3: the north run spans the north wall's whole window stretch (x 16.7 to 31.9), the west run the west window
            // (z 15.5 to 19.1); both stand against their walls at desk height and depth, and meet in the corner.
            var north = Find($"{GirlFurniture}/StudioDeskNorth").GetComponent<BoxCollider>().bounds;
            var west = Find($"{GirlFurniture}/StudioDeskWest").GetComponent<BoxCollider>().bounds;
            Assert.LessOrEqual(north.min.x, 16.7f, $"the north run starts east of the first window: {north}");
            Assert.GreaterOrEqual(north.max.x, 31.9f, $"the north run stops short of the last window: {north}");
            Assert.AreEqual(21.0f, north.max.z, 0.05f, $"the north run is not against the north wall: {north}");
            Assert.LessOrEqual(west.min.z, 15.5f, $"the west run starts north of the window: {west}");
            Assert.GreaterOrEqual(west.max.z, 19.1f, $"the west run stops short of the window: {west}");
            Assert.AreEqual(15.4f, west.min.x, 0.05f, $"the west run is not against the west wall: {west}");
            foreach (var (name, desk) in new[] { ("north", north), ("west", west) })
            {
                Assert.AreEqual(0.76f, desk.size.y, 0.02f, $"the {name} run's height: {desk}");
                Assert.AreEqual(0.7f, Mathf.Min(desk.size.x, desk.size.z), 0.02f, $"the {name} run's depth: {desk}");
            }

            Assert.AreEqual(north.min.z, west.max.z, 0.01f, "the west run does not meet the north run");
            Assert.Less(north.min.x, west.max.x, "the north run does not reach the corner over the west run");

            // Rugs under both runs, sampled every 0.5 m along the windows' stretch, and each rug in at least three colours.
            var rugs = Find(GirlFurniture).transform.Cast<Transform>().Where(t => t.name.StartsWith("StudioRug", System.StringComparison.Ordinal)).ToArray();
            Assert.GreaterOrEqual(rugs.Length, 3, "the studio's rugs");
            foreach (var rug in rugs)
            {
                Assert.GreaterOrEqual(rug.GetComponentsInChildren<Renderer>().Select(r => r.sharedMaterial).Distinct().Count(), 3, $"{rug.name}'s colours");
            }

            var rugBounds = rugs.Select(t => RendererBounds(t.gameObject)).ToArray();
            bool OnRug(float x, float z) => rugBounds.Any(b => b.min.x <= x && x <= b.max.x && b.min.z <= z && z <= b.max.z && b.max.y < 0.05f);
            for (var x = 16.7f; x <= 31.9f; x += 0.5f)
            {
                Assert.IsTrue(OnRug(x, north.center.z), $"no rug lies under the north run at x {x}");
            }

            for (var z = 15.5f; z <= 19.1f; z += 0.5f)
            {
                Assert.IsTrue(OnRug(west.center.x, z), $"no rug lies under the west run at z {z}");
            }

            // At least ten supply clusters lie on the desk tops, between them holding every kind of supply the rule names.
            var supplies = Find(GirlFurniture).transform.Cast<Transform>().Where(t => t.name.StartsWith("StudioSupplies", System.StringComparison.Ordinal)).ToArray();
            Assert.GreaterOrEqual(supplies.Length, 10, "the desk runs' supply clusters");
            foreach (var cluster in supplies)
            {
                var bounds = RendererBounds(cluster.gameObject);
                Assert.AreEqual(0.76f, bounds.min.y, 0.01f, $"{cluster.name} does not lie on the desk top: {bounds}");
                var c = bounds.center;
                Assert.IsTrue(
                    new[] { north, west }.Any(d => d.min.x <= c.x && c.x <= d.max.x && d.min.z <= c.z && c.z <= d.max.z),
                    $"{cluster.name} is not over a desk run: {bounds}");
            }

            var parts = supplies.SelectMany(t => t.GetComponentsInChildren<Transform>()).Select(t => t.name).ToArray();
            foreach (var kind in new[] { "PaintJar", "Brush", "PaperStack", "Sketchbook", "Marker", "PencilJar", "ClayBlock", "CuttingMat", "DryingCanvas", "LeaningCanvas", "FabricBolt", "Spool" })
            {
                Assert.IsTrue(parts.Any(n => n.StartsWith(kind, System.StringComparison.Ordinal)), $"the supply clusters hold no {kind}");
            }

            Assert.GreaterOrEqual(parts.Count(n => n.StartsWith("PaintJar", System.StringComparison.Ordinal)), 24, "the supply clusters' paint jars");

            // The supply shelves reach from the floor to just under the crown.
            foreach (var shelf in new[] { "SupplyShelf1", "SupplyShelf2" })
            {
                var bounds = Find($"{GirlFurniture}/{shelf}").GetComponent<BoxCollider>().bounds;
                Assert.AreEqual(0f, bounds.min.y, Tolerance, $"{shelf} does not stand on the floor");
                Assert.GreaterOrEqual(bounds.max.y, 3.4f, $"{shelf} is not floor to ceiling: {bounds}");
            }

            Assert.GreaterOrEqual(Find($"{GirlFurniture}/FabricBolts").transform.Cast<Transform>().Count(t => t.name.StartsWith("Bolt", System.StringComparison.Ordinal)), 5, "the bin's fabric bolts");
        }

        [UnityTest]
        public IEnumerator TheBathHoldsFullSizeFixturesAndTheWingsCornersCloseWithOneWallEach()
        {
            yield return _player.Load(Scene, false);

            // Rule 3.30.4: a double vanity at least 2.4 m long with two sinks, a mirror over each sink.
            var vanity = Find($"{BathFurniture}/KidsBathVanity");
            var vanityBounds = vanity.GetComponent<BoxCollider>().bounds;
            Assert.GreaterOrEqual(Mathf.Max(vanityBounds.size.x, vanityBounds.size.z), 2.4f, $"the vanity's length: {vanityBounds}");
            var basins = vanity.transform.Cast<Transform>().Where(t => t.name.StartsWith("Sink", System.StringComparison.Ordinal) && t.name.EndsWith("Basin", System.StringComparison.Ordinal)).ToArray();
            Assert.AreEqual(2, basins.Length, "the vanity's sinks");
            foreach (var basin in basins)
            {
                var z = basin.position.z;
                Assert.IsTrue(
                    new[] { "KidsBathMirror1", "KidsBathMirror2" }.Any(name => Mathf.Abs(RendererBounds(Find($"{BathFurniture}/{name}")).center.z - z) < 0.05f),
                    $"no mirror hangs over the sink at z {z}");
            }

            foreach (var name in new[] { "KidsBathMirror1", "KidsBathMirror2" })
            {
                var mirror = RendererBounds(Find($"{BathFurniture}/{name}"));
                Assert.AreEqual(39.5f, mirror.max.x, 0.01f, $"{name} is not on the east wall: {mirror}");
                Assert.Greater(mirror.min.y, vanityBounds.max.y, $"{name} reaches into the vanity: {mirror}");
            }

            // A full tub, at least 1.7 by 0.8 m.
            var tub = Find($"{BathFurniture}/KidsBathTub").transform.Find("TubBody").GetComponent<Renderer>().bounds.size;
            Assert.GreaterOrEqual(Mathf.Max(tub.x, tub.z), 1.7f, $"the tub's length: {tub}");
            Assert.GreaterOrEqual(Mathf.Min(tub.x, tub.z), 0.8f, $"the tub's width: {tub}");

            // A separate glass shower at least 1.0 by 1.0 m, clear of the tub.
            var shower = Find($"{BathFurniture}/KidsBathShower");
            var showerBounds = shower.GetComponent<BoxCollider>().bounds;
            Assert.GreaterOrEqual(showerBounds.size.x, 1.0f, $"the shower's width: {showerBounds}");
            Assert.GreaterOrEqual(showerBounds.size.z, 1.0f, $"the shower's depth: {showerBounds}");
            Assert.GreaterOrEqual(showerBounds.size.y, 2.0f, $"the shower's height: {showerBounds}");
            Assert.IsFalse(showerBounds.Intersects(Find($"{BathFurniture}/KidsBathTub").GetComponent<BoxCollider>().bounds), "the shower overlaps the tub");
            foreach (var part in new[] { "GlassSouth", "GlassWest", "GlassDoor", "RainHead" })
            {
                Assert.IsNotNull(shower.transform.Find(part), $"the shower has no {part}");
            }

            // A linen cabinet, a toilet, towel bars and a bath mat.
            Assert.GreaterOrEqual(Find($"{BathFurniture}/KidsBathLinen").GetComponent<BoxCollider>().bounds.size.y, 2.0f, "the linen cabinet's height");
            Assert.IsNotNull(Find($"{BathFurniture}/KidsBathToilet").transform.Find("Bowl"), "the toilet has no bowl");
            Assert.GreaterOrEqual(Find(BathFurniture).transform.Cast<Transform>().Count(t => t.name.StartsWith("KidsBathTowelBar", System.StringComparison.Ordinal)), 3, "the bath's towel bars");

            // The girl's east wall is the bath's west wall up to z 17.4 and her own north of it, around her east window. One wall alone
            // closes each corner: the bath's west wall at the bath's north-west corner, her north wall at her north-east corner.
            foreach (var renderer in Find("/House/KidGirl").GetComponentsInChildren<Renderer>())
            {
                Assert.LessOrEqual(renderer.bounds.max.x, 33.5f + Tolerance, $"{renderer.name} reaches past the girl's east wall: {renderer.bounds}");
            }

            foreach (var point in new[] { new Vector3(33.4f, 1.2f, 17.3f), new Vector3(33.4f, 1.2f, 21.1f), new Vector3(33.4f, 1.2f, 17.45f) })
            {
                var corner = Physics.OverlapBox(point, new Vector3(0.04f, 0.04f, 0.04f), Quaternion.identity, 1 << EnvironmentLayer, QueryTriggerInteraction.Ignore);
                Assert.AreEqual(1, corner.Length, $"the wall at {point} holds {string.Join(", ", corner.Select(c => c.name))}");
            }

            Assert.AreEqual(33.3f, Nearest(new Vector3(32.0f, 2.8f, 16.5f), Vector3.right).point.x, Tolerance, "the girl's east face on the bath");
            Assert.AreEqual(33.3f, Nearest(new Vector3(32.0f, 2.8f, 20.7f), Vector3.right).point.x, Tolerance, "the girl's own east face");
            Assert.AreEqual(21.2f, Nearest(new Vector3(33.4f, 1.2f, 24.0f), Vector3.back).point.z, Tolerance, "the girl's north-east corner's outer face");
            Assert.AreEqual(17.4f, Nearest(new Vector3(36.0f, 1.2f, 19.0f), Vector3.back).point.z, Tolerance, "the bath's north wall's outer face");
        }

        [UnityTest]
        public IEnumerator TheBedroomsHoldFullBedsAndBuiltInClosets()
        {
            yield return _player.Load(Scene, false);
            foreach (var (root, prefix) in new[] { (BoyFurniture, "Boy"), (GirlFurniture, "Girl") })
            {
                var mattress = Find($"{root}/{prefix}Bed").transform.Find("Mattress");
                Assert.IsNotNull(mattress, $"{prefix}Bed has no Mattress");
                var size = mattress.GetComponent<Renderer>().bounds.size;
                Assert.GreaterOrEqual(Mathf.Min(size.x, size.z), FullMattressWidth, $"{prefix}Bed's mattress width: {size}");
                Assert.GreaterOrEqual(Mathf.Max(size.x, size.z), FullMattressLength, $"{prefix}Bed's mattress length: {size}");

                var closet = Find($"{root}/{prefix}Closet");
                var bounds = closet.GetComponent<BoxCollider>().bounds;
                Assert.AreEqual(ClosetHeight, bounds.size.y, Tolerance, $"{prefix}Closet's height");
                Assert.AreEqual(ClosetDepth, Mathf.Min(bounds.size.x, bounds.size.z), Tolerance, $"{prefix}Closet's depth");
                Assert.GreaterOrEqual(closet.transform.Cast<Transform>().Count(t => t.name.StartsWith("Door", System.StringComparison.Ordinal) && !t.name.Contains("Panel") && !t.name.Contains("Pull")), 2, $"{prefix}Closet's sliding doors");
            }
        }

        [UnityTest]
        public IEnumerator NothingStandsInFrontOfAnyDoor()
        {
            yield return _player.Load(Scene, false);
            foreach (var (door, root, zone) in DoorZones())
            {
                foreach (var renderer in Find(root).GetComponentsInChildren<Renderer>())
                {
                    Assert.IsFalse(zone.Intersects(renderer.bounds), $"{renderer.transform.parent.name}/{renderer.name} stands in front of {door}: {renderer.bounds}");
                }

                foreach (var collider in Find(root).GetComponentsInChildren<Collider>())
                {
                    Assert.IsFalse(zone.Intersects(collider.bounds), $"{collider.name}'s collider stands in front of {door}: {collider.bounds}");
                }
            }

            // The bath's west wall holds both doors as empty openings with casings on both faces.
            foreach (var opening in new[] { "OpeningBathBoy", "OpeningBathGirl" })
            {
                var casing = Find($"/House/KidsBath/{opening}");
                Assert.AreEqual(6, casing.GetComponentsInChildren<Renderer>().Length, $"{opening}'s casing bars");
                Assert.AreEqual(0, casing.GetComponentsInChildren<Collider>().Length, $"{opening}'s casing holds colliders");
                var z = casing.transform.position.z;
                Assert.IsFalse(Physics.Raycast(new Vector3(34.5f, 1.2f, z), Vector3.left, 2f, 1 << EnvironmentLayer, QueryTriggerInteraction.Ignore), $"{opening} is not open");
            }
        }

        [UnityTest]
        public IEnumerator TheDownlightsStandOnTheGridInsideEachRoom()
        {
            yield return _player.Load(Scene, false);
            foreach (var room in Rooms())
            {
                var group = Find($"/Lighting/{room.Shell.Substring("/House/".Length)}").transform;
                var lights = group.GetComponentsInChildren<Light>();
                Assert.AreEqual(room.Lights, lights.Length, $"{group.name}'s downlights");
                foreach (var light in lights)
                {
                    var p = light.transform.position;
                    Assert.AreEqual(DownlightY, p.y, Tolerance, $"{light.name}'s height");
                    Assert.GreaterOrEqual(p.x, room.West + WallClearance - Tolerance, $"{light.name} is near the west wall");
                    Assert.LessOrEqual(p.x, room.East - WallClearance + Tolerance, $"{light.name} is near the east wall");
                    Assert.GreaterOrEqual(p.z, room.South + WallClearance - Tolerance, $"{light.name} is near the south wall");
                    Assert.LessOrEqual(p.z, room.North - WallClearance + Tolerance, $"{light.name} is near the north wall");
                }
            }
        }
    }
}
