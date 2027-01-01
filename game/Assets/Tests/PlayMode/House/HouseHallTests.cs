using System.Collections;
using System.Linq;
using Golden.Runtime.Architecture;
using Golden.Runtime.Doors;
using Golden.Runtime.Furniture;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>
    /// docs/specs/23-house-graybox.md section 8 and leg HOUSE-18: the five halls of rules 3.23 and 3.27, their shells, their clear
    /// width, their dressing, the empty door openings in their walls, and the dog's bedroom door of rule 3.23.6.
    /// </summary>
    public sealed class HouseHallTests : InputTestFixture
    {
        private const string Scene = "House";
        private const string FurniturePath = "/HallFurniture";
        private const int EnvironmentLayer = 6;
        private const float Tolerance = 0.002f;
        private const float RayLength = 100f;
        private const float Height = 3.6576f;

        /// <summary>Rule 3.27: every hall is at least 2.4 m wide.</summary>
        private const float LeastWidth = 2.4f;

        /// <summary>Rule 3.27: a 1.0 m wide body walks the length of every hall: a capsule of radius 0.5 from 0.1 m to 2.1 m.</summary>
        private const float ClearRadius = 0.5f;
        private const float CapsuleLow = 0.6f;
        private const float CapsuleHigh = 1.6f;

        /// <summary>Where the rays toward the walls start: above the consoles and their dressing, below the ceiling and over every door head.</summary>
        private const float RayY = 3.0f;

        // Rule 3.9.3 in a 12 ft room: the baseboard's top and the crown's bottom, the bands nothing on a wall may enter.
        private const float BaseboardTop = 0.1334f;
        private const float CrownBottom = 3.5576f;

        // Rule 3.27: the least dressing per hall, and the area kept clear in front of each door.
        private const int LeastPictures = 3;
        private const float DoorFront = 1.2f;
        private const float CasingHalfWidth = 0.5372f;
        private const float OpeningHalfWidth = 0.4572f;
        private const float OpeningHeight = 2.4384f;
        private const float CasingDepth = 0.02f;
        private const float WallThickness = 0.2f;

        // docs/specs/27-final-boss.md leg BOSS-6: Goldie's door in the east hall's east wall.
        private const string DogDoorPath = "/Doors/house-door-goldie";
        private const float DogWallFace = 35.1f;
        private const float DogLeafFace = 35.175f;
        private const float DogDoorZ = 2.9f;

        private Keyboard _keyboard = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();

        /// <summary>
        /// Rule 3.23.2: each hall's root, room id and interior bounds, where its rays start, and the faces those rays meet. A ray down an
        /// open end runs on into the hall it meets: the pool hall's south ray meets the west hall's south wall, the kids' hall's south
        /// ray the east hall's south wall and its north ray the north hall's north wall.
        /// </summary>
        private static (string Root, string Room, float MinX, float MaxX, float MinZ, float MaxZ, Vector3 Origin, float West, float East, float South, float North)[] Halls() => new[]
        {
            ("HallWest", "house-hall-west", -23.4f, -10.868f, 1.4f, 3.8f, new Vector3(-17.0f, RayY, 2.6f), -23.4f, -10.868f, 1.4f, 3.8f),
            ("HallPool", "house-hall-pool", -23.4f, -21.0f, 3.8f, 13.6f, new Vector3(-22.2f, RayY, 8.0f), -23.4f, -21.0f, 1.4f, 13.6f),
            ("HallEast", "house-hall-east", 10.868f, 35.1f, 1.6f, 4.2f, new Vector3(18.0f, RayY, 2.9f), 10.868f, 35.1f, 1.6f, 4.2f),
            ("HallKids", "house-hall-kids", 20.2f, 22.9f, 4.2f, 10.8f, new Vector3(21.55f, RayY, 7.5f), 20.2f, 22.9f, 1.6f, 13.4f),
            ("HallNorth", "house-hall-north", 8.2f, 22.9f, 10.8f, 13.4f, new Vector3(15.0f, RayY, 12.1f), 8.2f, 22.9f, 10.8f, 13.4f),
        };

        /// <summary>Rule 3.27: the line down each hall's middle that a 1.0 m wide body walks, end to end.</summary>
        private static (string Root, Vector3 From, Vector3 To)[] Walks() => new[]
        {
            ("HallWest", new Vector3(-22.0f, 0f, 2.6f), new Vector3(-11.5f, 0f, 2.6f)),
            ("HallPool", new Vector3(-22.2f, 0f, 4.4f), new Vector3(-22.2f, 0f, 13.0f)),
            ("HallEast", new Vector3(11.5f, 0f, 2.9f), new Vector3(34.5f, 0f, 2.9f)),
            ("HallKids", new Vector3(21.55f, 0f, 4.8f), new Vector3(21.55f, 0f, 10.2f)),
            ("HallNorth", new Vector3(8.8f, 0f, 12.1f), new Vector3(22.3f, 0f, 12.1f)),
        };

        /// <summary>
        /// Rules 3.23.5 and 3.23.6: every door on a hall wall, the point on the hall face at its center, and the normal into the hall.
        /// Nothing with a collider stands within 1.2 m in front of one.
        /// </summary>
        private static (string Door, Vector3 Face, Vector3 Inward)[] HallDoors() => new[]
        {
            ("house-door-west-hall", new Vector3(-10.868f, 0f, 2.57f), Vector3.left),
            ("house-door-game-room", new Vector3(-21.0f, 0f, 11.6f), Vector3.left),
            ("house-door-pool", new Vector3(-22.2f, 0f, 13.6f), Vector3.back),
            ("house-door-east-hall", new Vector3(10.868f, 0f, 3.05f), Vector3.right),
            ("house-door-kid-boy", new Vector3(26.0f, 0f, 4.2f), Vector3.back),
            ("house-door-goldie", new Vector3(35.1f, 0f, 2.9f), Vector3.left),
            ("house-door-gym", new Vector3(9.75f, 0f, 13.4f), Vector3.back),
            ("house-door-kid-girl", new Vector3(17.5f, 0f, 13.4f), Vector3.back),
        };

        /// <summary>
        /// Rule 3.23.5: each empty opening the halls build in their own walls: its path, its center, whether its wall runs along x, the
        /// hall face, and the far face.
        /// </summary>
        private static (string Path, Vector3 Center, bool AlongX, float HallFace, float FarFace)[] HallOpenings() => new[]
        {
            ("/House/HallPool/OpeningGameRoom", new Vector3(-20.9f, 0f, 11.6f), false, -21.0f, -20.8f),
            ("/House/HallPool/OpeningPool", new Vector3(-22.2f, 0f, 13.7f), true, 13.6f, 13.8f),
            ("/House/HallEast/OpeningKidBoy", new Vector3(26.0f, 0f, 4.3f), true, 4.2f, 4.4f),
            ("/House/HallNorth/OpeningGym", new Vector3(9.75f, 0f, 13.5f), true, 13.4f, 13.6f),
            ("/House/HallNorth/OpeningKidGirl", new Vector3(17.5f, 0f, 13.5f), true, 13.4f, 13.6f),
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

        [UnityTest]
        public IEnumerator RaysFromEachHallMeetItsShellAtItsInteriorBounds()
        {
            yield return _player.Load(Scene, false);
            foreach (var hall in Halls())
            {
                Find($"/House/{hall.Root}/Floor");
                Find($"/House/{hall.Root}/Ceiling");
                var o = hall.Origin;
                Assert.AreEqual(hall.West, Nearest(o, Vector3.left).point.x, Tolerance, $"{hall.Root}'s west face");
                Assert.AreEqual(hall.East, Nearest(o, Vector3.right).point.x, Tolerance, $"{hall.Root}'s east face");
                Assert.AreEqual(hall.South, Nearest(o, Vector3.back).point.z, Tolerance, $"{hall.Root}'s south face");
                Assert.AreEqual(hall.North, Nearest(o, Vector3.forward).point.z, Tolerance, $"{hall.Root}'s north face");
                Assert.AreEqual(Height, Nearest(o, Vector3.up).point.y, Tolerance, $"{hall.Root}'s ceiling");
                Assert.AreEqual(0f, Nearest(o, Vector3.down).point.y, Tolerance, $"{hall.Root}'s floor");
                Assert.GreaterOrEqual(Mathf.Min(hall.MaxX - hall.MinX, hall.MaxZ - hall.MinZ), LeastWidth - Tolerance, $"{hall.Root} is narrower than 2.4 m");
            }
        }

        [UnityTest]
        public IEnumerator AOneMeterWideBodyWalksTheLengthOfEveryHallWithoutTouchingAnything()
        {
            yield return _player.Load(Scene, false);
            var mask = 1 << EnvironmentLayer;
            foreach (var (root, from, to) in Walks())
            {
                var low = from + (Vector3.up * CapsuleLow);
                var high = from + (Vector3.up * CapsuleHigh);
                Assert.IsFalse(Physics.CheckCapsule(low, high, ClearRadius, mask, QueryTriggerInteraction.Ignore), $"{root}'s walk starts inside something at {from}");
                var end = to + (Vector3.up * CapsuleLow);
                Assert.IsFalse(Physics.CheckCapsule(end, to + (Vector3.up * CapsuleHigh), ClearRadius, mask, QueryTriggerInteraction.Ignore), $"{root}'s walk ends inside something at {to}");
                var path = to - from;
                var blocked = Physics.CapsuleCast(low, high, ClearRadius, path.normalized, out var hit, path.magnitude, mask, QueryTriggerInteraction.Ignore);
                Assert.IsFalse(blocked, blocked ? $"{root}'s 1.0 m path meets {hit.collider.name} at {hit.point}" : root);
            }
        }

        [UnityTest]
        public IEnumerator EachHallCarriesARunnerPicturesAndDressedConsoles()
        {
            yield return _player.Load(Scene, false);
            var root = Find(FurniturePath).transform;
            foreach (var hall in Halls())
            {
                var runner = Find($"{FurniturePath}/{hall.Root}Runner");
                AssertDecor(runner, DecorKind.CARPET, hall.Room);
                var rug = RendererBounds(runner);
                AssertInside(rug, hall, $"{hall.Root}Runner");
                var length = Mathf.Max(hall.MaxX - hall.MinX, hall.MaxZ - hall.MinZ);
                Assert.Greater(Mathf.Max(rug.size.x, rug.size.z), 0.75f * length, $"{hall.Root}'s runner does not run down the hall: {rug}");
                Assert.Less(rug.size.y, 0.03f, $"{hall.Root}'s runner is not a thin rug: {rug}");

                var pictures = Children(root, $"{hall.Root}Picture");
                Assert.GreaterOrEqual(pictures.Length, LeastPictures, $"{hall.Root}'s pictures");
                foreach (var picture in pictures)
                {
                    AssertDecor(picture, DecorKind.PICTURE, hall.Room);
                    var bounds = RendererBounds(picture);
                    AssertInside(bounds, hall, picture.name);
                    Assert.Greater(bounds.min.y, BaseboardTop, $"{picture.name} enters the baseboard band: {bounds}");
                    Assert.Less(bounds.max.y, CrownBottom, $"{picture.name} enters the crown band: {bounds}");
                }

                var consoles = Children(root, $"{hall.Root}Console").Where(c => c.GetComponent<FurnitureAuthoring>() != null).ToArray();
                Assert.GreaterOrEqual(consoles.Length, 1, $"{hall.Root} has no console");
                foreach (var console in consoles)
                {
                    var furniture = console.GetComponent<FurnitureAuthoring>();
                    Assert.AreEqual(FurnitureKind.HALL_CONSOLE, furniture.Kind, console.name);
                    Assert.AreEqual(console.name, furniture.Label, $"{console.name}'s label");
                    Assert.AreEqual(EnvironmentLayer, console.layer, $"{console.name}'s layer");
                    Assert.AreEqual(1, console.GetComponents<BoxCollider>().Length, $"{console.name}'s root colliders");
                    Assert.AreEqual(1, console.GetComponentsInChildren<Collider>().Length, $"{console.name} has colliders on its parts");
                    var box = console.GetComponent<BoxCollider>().bounds;
                    AssertInside(box, hall, console.name);
                    foreach (var (suffix, kind) in new[] { ("Candles", DecorKind.HALL_CANDLE), ("Vase", DecorKind.HALL_VASE), ("Trinket", DecorKind.HALL_TRINKET) })
                    {
                        var piece = Find($"{FurniturePath}/{console.name}{suffix}");
                        AssertDecor(piece, kind, hall.Room);
                        var bounds = RendererBounds(piece);
                        Assert.GreaterOrEqual(bounds.min.y, box.max.y - Tolerance, $"{piece.name} does not stand on {console.name}: {bounds}");
                        Assert.IsTrue(box.Contains(new Vector3(bounds.center.x, box.center.y, bounds.center.z)), $"{piece.name} is not over {console.name}: {bounds}");
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator NoConsoleStandsInFrontOfAHallDoor()
        {
            yield return _player.Load(Scene, false);
            var consoles = Find(FurniturePath).GetComponentsInChildren<FurnitureAuthoring>().Select(f => f.GetComponent<BoxCollider>().bounds).ToArray();
            Assert.IsNotEmpty(consoles, "the halls hold no consoles");
            foreach (var (door, face, inward) in HallDoors())
            {
                var across = Vector3.Cross(Vector3.up, inward);
                var size = (inward * DoorFront) + (across * (2f * CasingHalfWidth));
                var front = new Bounds(face + (inward * (DoorFront / 2f)) + (Vector3.up * (OpeningHeight / 2f)), new Vector3(Mathf.Abs(size.x), OpeningHeight, Mathf.Abs(size.z)));
                foreach (var console in consoles)
                {
                    Assert.IsFalse(front.Intersects(console), $"a console at {console} stands in front of {door}");
                }
            }
        }

        [UnityTest]
        public IEnumerator TheHallOpeningsAreEmptyWithCasingsOnBothFaces()
        {
            yield return _player.Load(Scene, false);
            foreach (var (path, center, alongX, hallFace, farFace) in HallOpenings())
            {
                var opening = Find(path).transform;
                Assert.AreEqual(0f, Vector3.Distance(center, opening.position), Tolerance, $"{path} at {opening.position}");
                Assert.IsNull(opening.Find("Leaf"), $"{path} has a leaf");
                Assert.AreEqual(0, opening.GetComponentsInChildren<Collider>().Length, $"{path} has a collider");
                var sides = alongX ? new[] { "CasingWest", "CasingEast", "CasingHead" } : new[] { "CasingSouth", "CasingNorth", "CasingHead" };
                foreach (var (prefix, face) in new[] { (string.Empty, hallFace), ("Far", farFace) })
                {
                    var outward = Mathf.Sign(face - (alongX ? center.z : center.x));
                    var proud = face + (outward * CasingDepth);
                    foreach (var bar in sides)
                    {
                        var part = opening.Find(prefix + bar);
                        Assert.IsNotNull(part, $"{path} has no {prefix}{bar}");
                        Assert.AreEqual("Frame", part.GetComponent<Renderer>().sharedMaterial.name, $"{path}/{prefix}{bar} material");
                        var bounds = part.GetComponent<Renderer>().bounds;
                        var (min, max) = alongX ? (bounds.min.z, bounds.max.z) : (bounds.min.x, bounds.max.x);
                        Assert.AreEqual(Mathf.Min(face, proud), min, Tolerance, $"{path}/{prefix}{bar} is not 0.02 m proud of its face: {bounds}");
                        Assert.AreEqual(Mathf.Max(face, proud), max, Tolerance, $"{path}/{prefix}{bar} is not 0.02 m proud of its face: {bounds}");
                    }

                    var head = opening.Find(prefix + "CasingHead").GetComponent<Renderer>().bounds;
                    Assert.AreEqual(OpeningHeight, head.min.y, Tolerance, $"{path}'s {prefix}head casing bottom");
                }

                // The opening is clear through the wall below its head, and the wall closes above it.
                var rayFrom = alongX ? new Vector3(center.x, 1.2f, hallFace) : new Vector3(hallFace, 1.2f, center.z);
                var through = alongX ? new Vector3(0f, 0f, Mathf.Sign(farFace - hallFace)) : new Vector3(Mathf.Sign(farFace - hallFace), 0f, 0f);
                Assert.IsFalse(Physics.Raycast(rayFrom - (through * 0.05f), through, WallThickness + 0.1f, 1 << EnvironmentLayer, QueryTriggerInteraction.Ignore), $"{path} is not open through its wall");
                Assert.IsTrue(Physics.Raycast(rayFrom - (through * 0.05f) + (Vector3.up * (OpeningHeight - 1.2f + 0.3f)), through, WallThickness, 1 << EnvironmentLayer, QueryTriggerInteraction.Ignore), $"the wall above {path} is open");
                Assert.AreEqual(OpeningHalfWidth * 2f, OpeningWidth(path, center, alongX, hallFace, through), 0.01f, $"{path}'s width");
            }
        }

        [UnityTest]
        public IEnumerator GoldiesDoorIsAGatedStationThatStopsThePlayerBelowEightyPercent()
        {
            // With hair on: a house with no hair is all clean, so the gate stands open.
            yield return _player.Load(Scene, true);
            var door = Find(DogDoorPath);
            var station = door.GetComponent<DoorStation>();
            Assert.IsNotNull(station, "Goldie's door is no DoorStation");
            Assert.IsFalse(station.CanInteract(out var reason), "Goldie's door opens below 80%");
            StringAssert.StartsWith("Clean 80% of the house to get access to Goldie's room", reason);
            Assert.IsNotNull(door.transform.Find("GoldieSign"), "Goldie's door has no sign");
            Assert.Less(door.transform.Find("GoldieSign").position.x, DogWallFace, "the sign is not on the hall face");

            yield return _player.Settle(new Vector3(33.6f, 0f, DogDoorZ));
            _player.Look.LookAt(new Vector3(DogWallFace, 1.5f, DogDoorZ));
            yield return null;
            Press(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(3f, _ => { });
            Release(_keyboard.wKey);
            yield return PlayerTestSupport.Hold(0.3f, _ => { });

            var position = _player.Motor.transform.position;
            var radius = _player.Motor.GetComponent<CharacterController>().radius;
            Assert.Less(position.x, DogLeafFace - (radius * 0.9f), $"the player went into Goldie's door: {position}");
            // The sign hangs 0.3 m proud of the door, at head height, so the player stops at the sign or the door.
            Assert.Greater(position.x, DogWallFace - radius - 0.5f, $"the player did not reach Goldie's door: {position}");
        }

        /// <summary>The width of the clear gap at 1.2 m along the opening's wall, found by rays from its center along the wall's center plane.</summary>
        private static float OpeningWidth(string path, Vector3 center, bool alongX, float hallFace, Vector3 through)
        {
            var plane = alongX ? new Vector3(center.x, 1.2f, hallFace) : new Vector3(hallFace, 1.2f, center.z);
            plane += through * (WallThickness / 2f);
            var along = alongX ? Vector3.right : Vector3.forward;
            var mask = 1 << EnvironmentLayer;
            Assert.IsTrue(Physics.Raycast(plane, along, out var ahead, 2f, mask, QueryTriggerInteraction.Ignore), $"{path} has no jamb ahead");
            Assert.IsTrue(Physics.Raycast(plane, -along, out var behind, 2f, mask, QueryTriggerInteraction.Ignore), $"{path} has no jamb behind");
            return ahead.distance + behind.distance;
        }

        private static GameObject Find(string path)
        {
            var found = GameObject.Find(path);
            Assert.IsNotNull(found, $"the house has no {path}");
            return found;
        }

        /// <summary>The children of <paramref name="root"/> named <paramref name="prefix"/> followed by a number.</summary>
        private static GameObject[] Children(Transform root, string prefix) =>
            root.Cast<Transform>()
                .Where(t => t.name.StartsWith(prefix, System.StringComparison.Ordinal) && int.TryParse(t.name.Substring(prefix.Length), out _))
                .Select(t => t.gameObject)
                .ToArray();

        /// <summary>A collider-less dressing piece of <paramref name="kind"/> in <paramref name="room"/>.</summary>
        private static void AssertDecor(GameObject piece, DecorKind kind, string room)
        {
            var decor = piece.GetComponent<DecorAuthoring>();
            Assert.IsNotNull(decor, $"{piece.name} has no DecorAuthoring");
            Assert.AreEqual(kind, decor.Kind, $"{piece.name}'s kind");
            Assert.AreEqual(room, decor.RoomId, $"{piece.name}'s room");
            Assert.AreEqual(0, piece.GetComponentsInChildren<Collider>().Length, $"{piece.name} has a collider");
        }

        private static void AssertInside(Bounds bounds, (string Root, string Room, float MinX, float MaxX, float MinZ, float MaxZ, Vector3 Origin, float West, float East, float South, float North) hall, string name)
        {
            Assert.GreaterOrEqual(bounds.min.x, hall.MinX - Tolerance, $"{name} reaches past {hall.Root}'s west face: {bounds}");
            Assert.LessOrEqual(bounds.max.x, hall.MaxX + Tolerance, $"{name} reaches past {hall.Root}'s east face: {bounds}");
            Assert.GreaterOrEqual(bounds.min.z, hall.MinZ - Tolerance, $"{name} reaches past {hall.Root}'s south face: {bounds}");
            Assert.LessOrEqual(bounds.max.z, hall.MaxZ + Tolerance, $"{name} reaches past {hall.Root}'s north face: {bounds}");
            Assert.GreaterOrEqual(bounds.min.y, -Tolerance, $"{name} reaches under the floor: {bounds}");
            Assert.LessOrEqual(bounds.max.y, Height + Tolerance, $"{name} reaches over the ceiling: {bounds}");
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

        /// <summary>The nearest Environment hit from <paramref name="origin"/> along <paramref name="direction"/>.</summary>
        private static RaycastHit Nearest(Vector3 origin, Vector3 direction)
        {
            Assert.IsTrue(
                Physics.Raycast(origin, direction, out var hit, RayLength, 1 << EnvironmentLayer, QueryTriggerInteraction.Ignore),
                $"a ray from {origin} along {direction} meets nothing");
            return hit;
        }
    }
}
