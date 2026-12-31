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
    /// <summary>docs/specs/23-house-graybox.md section 8 and leg HOUSE-18: the game room of rules 3.23 and 3.28.</summary>
    public sealed class HouseGameRoomTests : InputTestFixture
    {
        private const string Scene = "House";
        private const string Room = "house-game-room";
        private const string ShellPath = "/House/GameRoom";
        private const string FurniturePath = "/GameRoomFurniture";
        private const string LightsPath = "/Lighting/GameRoom";
        private const int EnvironmentLayer = 6;
        private const float Tolerance = 0.002f;
        private const float SizeTolerance = 0.01f;
        private const float RayLength = 100f;

        // Rule 3.23.2: the interior bounds and the 12 ft ceiling.
        private const float West = -20.8f;
        private const float East = 6.4f;
        private const float South = 6.6f;
        private const float North = 13.4f;
        private const float Height = 3.6576f;

        /// <summary>The north wall is the game room's, with windows, from the west wall to here; east of it the weight room's.</summary>
        private const float GymWallWest = -1.6f;

        // Rule 3.9.3 in a 12 ft room: the baseboard's top and the crown's bottom.
        private const float BaseboardTop = 0.1334f;
        private const float CrownBottom = 3.5576f;

        // The north windows: 12 ft wide from 0.15 to 3.45 m in the north wall's center plane.
        private const float WindowHalfWidth = 1.8288f;
        private const float WindowSill = 0.15f;
        private const float WindowHead = 3.45f;
        private const float WindowZ = 13.5f;

        /// <summary>Where a ray north from the room counts as outside: past the north wall's outer face at z 13.6.</summary>
        private const float OutsideZ = 13.7f;

        /// <summary>Where each window ray starts, north of the ping-pong table.</summary>
        private const float WindowRayStartZ = 12.9f;

        // Rule 3.23.5: the two doors and the 1.2 m kept clear in front of each.
        private const float WestDoorZ = 11.6f;
        private const float GymDoorX = 0.4f;
        private const float CasingHalfWidth = 0.5372f;
        private const float DoorHeight = 2.4384f;
        private const float DoorClearance = 1.2f;

        // The pieces' real-world sizes.
        private const float PoolLength = 2.84f;
        private const float PoolWidth = 1.6f;
        private const float PingPongLength = 2.74f;
        private const float PingPongWidth = 1.525f;
        private const float TvMinWidth = 1.8f;
        private const float TvMaxWidth = 2.2f;

        // The posters: at least six, each 1.2 to 2.0 m tall at the pictures' height.
        private const int LeastPosters = 6;
        private const float PosterMinHeight = 1.2f;
        private const float PosterMaxHeight = 2.0f;
        private const float PictureCenterY = 1.9f;
        private const float PosterClearance = 0.3f;

        /// <summary>Rule 3.18.5: the downlights' height, their least distance from every wall, and their count on the 4 by 2 m grid.</summary>
        private const float DownlightY = 3.6376f;
        private const float WallClearance = 0.6f;
        private const int DownlightCount = 21;

        private PlayerTestSupport _player = new PlayerTestSupport();

        /// <summary>A point in the open middle of the room, under the ceiling, west of the lounge and north of the arcade row.</summary>
        private static Vector3 Middle => new Vector3(-2.0f, 3.0f, 10.0f);

        /// <summary>A point over the lounge, south of the weight room's part of the north wall.</summary>
        private static Vector3 Lounge => new Vector3(3.0f, 3.0f, 10.0f);

        /// <summary>The four north windows' names and centers along x.</summary>
        private static (string Name, float X)[] Windows() => new[]
        {
            ("GameRoomWindow1", -16.4712f),
            ("GameRoomWindow2", -12.2904f),
            ("GameRoomWindow3", -8.1096f),
            ("GameRoomWindow4", -3.9288f),
        };

        /// <summary>Every furniture piece, each with one collider on its root.</summary>
        private static (string Name, FurnitureKind Kind)[] FurniturePieces() => new[]
        {
            ("DrinksFridge", FurnitureKind.GAME_DRINKS_FRIDGE),
            ("Kitchenette", FurnitureKind.GAME_KITCHENETTE),
            ("KitchenetteStool1", FurnitureKind.STOOL),
            ("KitchenetteStool2", FurnitureKind.STOOL),
            ("KitchenetteStool3", FurnitureKind.STOOL),
            ("PoolTable", FurnitureKind.GAME_POOL_TABLE),
            ("Pinball1", FurnitureKind.GAME_PINBALL),
            ("Pinball2", FurnitureKind.GAME_PINBALL),
            ("ArcadeCabinet1", FurnitureKind.GAME_ARCADE_CABINET),
            ("ArcadeCabinet2", FurnitureKind.GAME_ARCADE_CABINET),
            ("ArcadeCabinet3", FurnitureKind.GAME_ARCADE_CABINET),
            ("ArcadeCabinet4", FurnitureKind.GAME_ARCADE_CABINET),
            ("PingPongTable", FurnitureKind.GAME_PING_PONG_TABLE),
            ("SectionalMain", FurnitureKind.GAME_SECTIONAL),
            ("SectionalReturn", FurnitureKind.GAME_SECTIONAL),
            ("LoungeCoffeeTable", FurnitureKind.COFFEE_TABLE),
            ("BeanBag1", FurnitureKind.GAME_BEAN_BAG),
            ("BeanBag2", FurnitureKind.GAME_BEAN_BAG),
            ("BeanBag3", FurnitureKind.GAME_BEAN_BAG),
            ("BeanBag4", FurnitureKind.GAME_BEAN_BAG),
            ("ConsoleStand", FurnitureKind.GAME_CONSOLE_STAND),
        };

        /// <summary>The collider-less dressing pieces but the posters.</summary>
        private static (string Name, DecorKind Kind)[] DecorPieces() => new[]
        {
            ("KitchenetteShelves", DecorKind.GAME_SHELVES),
            ("CueRack", DecorKind.GAME_CUE_RACK),
            ("PoolTableLamp", DecorKind.PENDANT),
            ("LoungeTv", DecorKind.GAME_TV),
            ("LoungeRug", DecorKind.CARPET),
        };

        /// <summary>The space kept clear in front of each door, 1.2 m into the room across the casing's width and up to the door's head.</summary>
        private static (string Name, Bounds Clear)[] DoorClearances() => new[]
        {
            ("the pool hall door", new Bounds(
                new Vector3(West + (DoorClearance / 2f), DoorHeight / 2f, WestDoorZ),
                new Vector3(DoorClearance, DoorHeight, 2f * CasingHalfWidth))),
            ("the weight room door", new Bounds(
                new Vector3(GymDoorX, DoorHeight / 2f, North - (DoorClearance / 2f)),
                new Vector3(2f * CasingHalfWidth, DoorHeight, DoorClearance))),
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

        private static Bounds ColliderBounds(string name) => Find($"{FurniturePath}/{name}").GetComponent<BoxCollider>().bounds;

        private static Renderer Part(string piece, string part)
        {
            var child = Find($"{FurniturePath}/{piece}").transform.Find(part);
            Assert.IsNotNull(child, $"{piece} has no {part}");
            return child.GetComponent<Renderer>();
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

        private static void AssertInsideRoom(Bounds bounds, string name)
        {
            Assert.GreaterOrEqual(bounds.min.x, West - Tolerance, $"{name} reaches past the west wall: {bounds}");
            Assert.LessOrEqual(bounds.max.x, East + Tolerance, $"{name} reaches past the east wall: {bounds}");
            Assert.GreaterOrEqual(bounds.min.z, South - Tolerance, $"{name} reaches past the south wall: {bounds}");
            Assert.LessOrEqual(bounds.max.z, North + Tolerance, $"{name} reaches past the north wall: {bounds}");
            Assert.GreaterOrEqual(bounds.min.y, -Tolerance, $"{name} reaches under the floor: {bounds}");
            Assert.LessOrEqual(bounds.max.y, Height + Tolerance, $"{name} reaches over the ceiling: {bounds}");
        }

        [UnityTest]
        public IEnumerator RaysFromTheRoomMeetTheShellAtItsInteriorBounds()
        {
            yield return _player.Load(Scene, false);
            foreach (var part in new[] { "Floor", "Ceiling", "WallSouth", "WallEast", "WallNorthBase", "WallNorthTop", "WallNorth1", "WallNorth5" })
            {
                Find($"{ShellPath}/{part}");
            }

            Assert.AreEqual(West, Nearest(Middle, Vector3.left).point.x, Tolerance, "the west wall's face");
            Assert.AreEqual(East, Nearest(Middle, Vector3.right).point.x, Tolerance, "the east wall's face");
            Assert.AreEqual(South, Nearest(Middle, Vector3.back).point.z, Tolerance, "the south wall's face");
            Assert.AreEqual(North, Nearest(Middle, Vector3.forward).point.z, Tolerance, "the north wall's face");
            Assert.AreEqual(North, Nearest(Lounge, Vector3.forward).point.z, Tolerance, "the weight room wall's face");
            Assert.AreEqual(Height, Nearest(Middle, Vector3.up).point.y, Tolerance, "the ceiling");
            Assert.AreEqual(0f, Nearest(Middle, Vector3.down).point.y, Tolerance, "the floor");
        }

        [UnityTest]
        public IEnumerator TheShellBuildsNeitherThePoolHallsWallNorTheWeightRoomsWall()
        {
            yield return _player.Load(Scene, false);
            foreach (var collider in Find(ShellPath).GetComponentsInChildren<Collider>())
            {
                var bounds = collider.bounds;
                Assert.GreaterOrEqual(bounds.min.x, West - Tolerance, $"{collider.name} reaches into the pool hall's west wall: {bounds}");
                if (collider.name.StartsWith("WallNorth"))
                {
                    Assert.LessOrEqual(bounds.max.x, GymWallWest + Tolerance, $"{collider.name} reaches into the weight room's wall: {bounds}");
                }
            }

            Assert.IsNull(GameObject.Find($"{ShellPath}/WallWest"), "the game room builds a west wall");
        }

        [UnityTest]
        public IEnumerator EachNorthWindowStandsAtItsBoundsWithItsStopAndARayThroughItLeavesTheHouse()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, x) in Windows())
            {
                var window = Find($"{ShellPath}/{name}");
                var glass = window.transform.Find("Glass");
                Assert.IsNotNull(glass, $"{name} has no Glass");
                var bounds = glass.GetComponent<Renderer>().bounds;
                Assert.AreEqual(x - WindowHalfWidth, bounds.min.x, Tolerance, $"{name}'s west edge: {bounds}");
                Assert.AreEqual(x + WindowHalfWidth, bounds.max.x, Tolerance, $"{name}'s east edge: {bounds}");
                Assert.AreEqual(WindowSill, bounds.min.y, Tolerance, $"{name}'s sill: {bounds}");
                Assert.AreEqual(WindowHead, bounds.max.y, Tolerance, $"{name}'s head: {bounds}");
                Assert.Greater(bounds.min.y, BaseboardTop, $"{name} reaches into the baseboard: {bounds}");
                Assert.Less(bounds.max.y, CrownBottom, $"{name} reaches into the crown: {bounds}");
                Assert.AreEqual(WindowZ, bounds.center.z, Tolerance, $"{name}'s plane: {bounds}");
                Assert.Less(bounds.max.x, GymWallWest, $"{name} stands in the weight room's wall: {bounds}");
                HouseWindowStops.AssertStop(window, bounds);

                // From the window's middle height, north and slightly up through the pane, out past the house.
                var origin = new Vector3(x, (WindowSill + WindowHead) / 2f, WindowRayStartZ);
                var direction = new Vector3(0f, 0.25f, 1f).normalized;
                var hits = Physics.RaycastAll(origin, direction, RayLength, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                    .Where(h => h.collider.GetComponent<CharacterController>() == null && h.collider.name != "Opening");
                foreach (var hit in hits)
                {
                    Assert.Greater(hit.point.z, OutsideZ, $"the ray through {name} hit {hit.collider.name} at {hit.point}");
                }
            }
        }

        [UnityTest]
        public IEnumerator EveryFurniturePieceStandsInTheRoomWithOneColliderOnItsRoot()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, kind) in FurniturePieces())
            {
                var piece = Find($"{FurniturePath}/{name}");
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
                AssertInsideRoom(colliders[0].bounds, name);
                var bounds = RendererBounds(piece);
                AssertInsideRoom(bounds, name);
                Assert.LessOrEqual(bounds.max.y, CrownBottom, $"{name} reaches into the crown: {bounds}");
            }
        }

        [UnityTest]
        public IEnumerator EveryDressingPieceStandsInTheRoomWithoutColliders()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, kind) in DecorPieces())
            {
                var piece = Find($"{FurniturePath}/{name}");
                var authoring = piece.GetComponent<DecorAuthoring>();
                Assert.IsNotNull(authoring, $"{name} has no DecorAuthoring");
                Assert.AreEqual(kind, authoring.Kind, name);
                Assert.AreEqual(Room, authoring.RoomId, name);
                var colliders = piece.GetComponentsInChildren<Collider>(true);
                Assert.AreEqual(0, colliders.Length, $"{name} holds colliders: {string.Join(", ", colliders.Select(c => c.name))}");
                AssertInsideRoom(RendererBounds(piece), name);
            }

            var posters = Find(FurniturePath).GetComponentsInChildren<DecorAuthoring>().Count(d => d.Kind == DecorKind.PICTURE);
            Assert.AreEqual(FurniturePieces().Length + DecorPieces().Length + posters, Find(FurniturePath).transform.childCount, "GameRoomFurniture holds pieces the tests do not list");
        }

        [UnityTest]
        public IEnumerator NothingStandsInTheSpaceInFrontOfEitherDoor()
        {
            yield return _player.Load(Scene, false);
            var root = Find(FurniturePath);
            foreach (var (door, clear) in DoorClearances())
            {
                foreach (var collider in root.GetComponentsInChildren<Collider>())
                {
                    Assert.IsFalse(clear.Intersects(collider.bounds), $"{collider.name} stands within {DoorClearance} m of {door}: {collider.bounds}");
                }

                foreach (var renderer in root.GetComponentsInChildren<Renderer>().Where(r => r.bounds.min.y < DoorHeight))
                {
                    Assert.IsFalse(clear.Intersects(renderer.bounds), $"{renderer.transform.parent.name}/{renderer.name} stands within {DoorClearance} m of {door}: {renderer.bounds}");
                }

                // A ray from the door straight into the room crosses the whole clear space without meeting anything.
                var origin = new Vector3(clear.center.x, 1.0f, clear.center.z);
                var into = door == "the pool hall door" ? Vector3.right : Vector3.back;
                var start = origin - (into * (DoorClearance / 2f)) + (into * 0.05f);
                Assert.IsFalse(
                    Physics.Raycast(start, into, DoorClearance - 0.1f, 1 << EnvironmentLayer, QueryTriggerInteraction.Ignore),
                    $"something stands in front of {door}");
            }
        }

        [UnityTest]
        public IEnumerator ThePoolAndPingPongTablesHoldTheirFullSizes()
        {
            yield return _player.Load(Scene, false);
            var pool = ColliderBounds("PoolTable");
            Assert.AreEqual(PoolLength, pool.size.x, SizeTolerance, $"the pool table's length: {pool}");
            Assert.AreEqual(PoolWidth, pool.size.z, SizeTolerance, $"the pool table's width: {pool}");
            Assert.AreEqual(0f, pool.min.y, Tolerance, "the pool table stands on the floor");
            var table = Find($"{FurniturePath}/PoolTable").transform;
            Assert.IsNotNull(table.Find("Felt"), "the pool table has no felt");
            Assert.AreEqual(6, table.Cast<Transform>().Count(t => t.name.StartsWith("Pocket")), "the pool table's pockets");
            Assert.AreEqual(15, table.Cast<Transform>().Count(t => t.name.StartsWith("Ball")), "the pool table's racked balls");
            Assert.IsNotNull(table.Find("CueBall"), "the pool table has no cue ball");
            Assert.GreaterOrEqual(Find($"{FurniturePath}/CueRack").transform.Cast<Transform>().Count(t => t.name.StartsWith("Cue") && !t.name.StartsWith("CueButt")), 4, "the cues on the rack");

            var pingPong = ColliderBounds("PingPongTable");
            Assert.AreEqual(PingPongLength, pingPong.size.x, SizeTolerance, $"the ping-pong table's length: {pingPong}");
            Assert.AreEqual(PingPongWidth, pingPong.size.z, SizeTolerance, $"the ping-pong table's width: {pingPong}");
            var net = Part("PingPongTable", "Net").bounds;
            Assert.AreEqual(pingPong.center.x, net.center.x, Tolerance, "the net crosses the table's middle");
            Assert.GreaterOrEqual(net.size.z, PingPongWidth, "the net spans the table");
        }

        [UnityTest]
        public IEnumerator TheTvAndThePinballAndArcadeScreensGlow()
        {
            yield return _player.Load(Scene, false);
            var screen = Find($"{FurniturePath}/LoungeTv/Screen").GetComponent<Renderer>();
            Assert.IsTrue(screen.sharedMaterial.IsKeywordEnabled("_EMISSION"), $"the TV's screen does not glow in {screen.sharedMaterial.name}");
            var panel = Find($"{FurniturePath}/LoungeTv/Panel").GetComponent<Renderer>().bounds;
            Assert.GreaterOrEqual(panel.size.z, TvMinWidth, $"the TV's width: {panel}");
            Assert.LessOrEqual(panel.size.z, TvMaxWidth, $"the TV's width: {panel}");
            Assert.AreEqual(East, panel.max.x, 0.1f, $"the TV hangs on the east wall: {panel}");
            var stand = ColliderBounds("ConsoleStand");
            Assert.Greater(panel.min.y, stand.max.y, "the TV hangs over the console stand");
            Assert.LessOrEqual(panel.min.z, stand.max.z, "the TV is over the stand");
            Assert.GreaterOrEqual(panel.max.z, stand.min.z, "the TV is over the stand");

            foreach (var (piece, part) in new[]
            {
                ("Pinball1", "Backglass"), ("Pinball2", "Backglass"),
                ("ArcadeCabinet1", "Screen"), ("ArcadeCabinet2", "Screen"), ("ArcadeCabinet3", "Screen"), ("ArcadeCabinet4", "Screen"),
            })
            {
                var renderer = Part(piece, part);
                Assert.IsTrue(renderer.sharedMaterial.IsKeywordEnabled("_EMISSION"), $"{piece}/{part} does not glow in {renderer.sharedMaterial.name}");
            }
        }

        [UnityTest]
        public IEnumerator TheKitchenetteHoldsASinkShelvesAndAGlassFridgeOfDrinks()
        {
            yield return _player.Load(Scene, false);
            Part("Kitchenette", "Basin");
            Part("Kitchenette", "Faucet");
            Assert.AreEqual("Glass", Part("DrinksFridge", "DoorGlass").sharedMaterial.name, "the fridge's door is not glass");
            var fridge = Find($"{FurniturePath}/DrinksFridge").transform;
            Assert.GreaterOrEqual(fridge.Cast<Transform>().Count(t => t.name.StartsWith("Can")), 24, "the fridge's cans");
            Assert.GreaterOrEqual(fridge.Cast<Transform>().Count(t => t.name.StartsWith("Bottle")), 16, "the fridge's bottles");
            var shelves = Find($"{FurniturePath}/KitchenetteShelves").transform;
            Assert.GreaterOrEqual(shelves.Cast<Transform>().Count(t => t.name.StartsWith("Shelf")), 2, "the kitchenette's shelves");
            var counter = ColliderBounds("Kitchenette");
            Assert.Greater(RendererBounds(shelves.gameObject).min.y, counter.max.y, "the shelves hang over the counter");
            foreach (var stool in new[] { "KitchenetteStool1", "KitchenetteStool2", "KitchenetteStool3" })
            {
                var bounds = ColliderBounds(stool);
                Assert.IsFalse(bounds.Intersects(counter), $"{stool} stands in the counter: {bounds}");
                Assert.Less(bounds.min.z - counter.max.z, 0.3f, $"{stool} stands too far from the counter: {bounds}");
            }
        }

        [UnityTest]
        public IEnumerator AtLeastSixLargeFramedPostersHangOnTheWalls()
        {
            yield return _player.Load(Scene, false);
            var posters = Find(FurniturePath).GetComponentsInChildren<DecorAuthoring>()
                .Where(d => d.Kind == DecorKind.PICTURE && d.RoomId == Room)
                .ToArray();
            Assert.GreaterOrEqual(posters.Length, LeastPosters, "the game room's posters");

            var windows = Windows().Select(w => Find($"{ShellPath}/{w.Name}/Glass").GetComponent<Renderer>().bounds).ToArray();
            var furniture = FurniturePieces().Select(p => (p.Name, Bounds: ColliderBounds(p.Name))).ToArray();
            var tv = RendererBounds(Find($"{FurniturePath}/LoungeTv"));
            var shelves = RendererBounds(Find($"{FurniturePath}/KitchenetteShelves"));
            var doors = new[]
            {
                ("the pool hall door", new Bounds(new Vector3(West, Height / 2f, WestDoorZ), new Vector3(1f, 2f * Height, 2f * (CasingHalfWidth + PosterClearance)))),
                ("the weight room door", new Bounds(new Vector3(GymDoorX, Height / 2f, North), new Vector3(2f * (CasingHalfWidth + PosterClearance), 2f * Height, 1f))),
            };

            foreach (var poster in posters)
            {
                var name = poster.name;
                Assert.IsTrue(name.StartsWith("GamePoster"), $"{name} is not named GamePoster<n>");
                Assert.IsNotNull(poster.transform.Find("FrameTop"), $"{name} has no frame");
                var bounds = RendererBounds(poster.gameObject);
                Assert.GreaterOrEqual(bounds.size.y, PosterMinHeight - SizeTolerance, $"{name} is too small: {bounds}");
                Assert.LessOrEqual(bounds.size.y, PosterMaxHeight + SizeTolerance, $"{name} is too large: {bounds}");
                Assert.AreEqual(PictureCenterY, bounds.center.y, SizeTolerance, $"{name}'s height: {bounds}");
                Assert.Greater(bounds.min.y, BaseboardTop, $"{name} reaches into the baseboard: {bounds}");
                Assert.Less(bounds.max.y, CrownBottom, $"{name} reaches into the crown: {bounds}");
                var onWall = Mathf.Abs(bounds.min.x - West) < SizeTolerance || Mathf.Abs(bounds.max.x - East) < SizeTolerance
                    || Mathf.Abs(bounds.min.z - South) < SizeTolerance || Mathf.Abs(bounds.max.z - North) < SizeTolerance;
                Assert.IsTrue(onWall, $"{name} does not hang on a wall face: {bounds}");
                AssertInsideRoom(bounds, name);

                foreach (var window in windows)
                {
                    var clear = window;
                    clear.Expand(new Vector3(2f * PosterClearance, 0f, 2f * PosterClearance));
                    Assert.IsFalse(clear.Intersects(bounds), $"{name} is within {PosterClearance} m of a window: {bounds}");
                }

                foreach (var (pieceName, pieceBounds) in furniture)
                {
                    Assert.IsFalse(pieceBounds.Intersects(bounds), $"{name} overlaps {pieceName}: {bounds}");
                }

                Assert.IsFalse(tv.Intersects(bounds), $"{name} overlaps the TV: {bounds}");
                Assert.IsFalse(shelves.Intersects(bounds), $"{name} overlaps the kitchenette's shelves: {bounds}");
                foreach (var (doorName, door) in doors)
                {
                    Assert.IsFalse(door.Intersects(bounds), $"{name} is within {PosterClearance} m of {doorName}'s casing: {bounds}");
                }
            }
        }

        [UnityTest]
        public IEnumerator TheDownlightsStandInsideTheRoomPointingDown()
        {
            yield return _player.Load(Scene, false);
            var group = Find(LightsPath).transform;
            Assert.AreEqual(DownlightCount, group.childCount, "the game room's downlights");
            foreach (Transform fixture in group)
            {
                var position = fixture.position;
                Assert.GreaterOrEqual(position.x, West + WallClearance, $"{fixture.name} is near the west wall at {position}");
                Assert.LessOrEqual(position.x, East - WallClearance, $"{fixture.name} is near the east wall at {position}");
                Assert.GreaterOrEqual(position.z, South + WallClearance, $"{fixture.name} is near the south wall at {position}");
                Assert.LessOrEqual(position.z, North - WallClearance, $"{fixture.name} is near the north wall at {position}");
                Assert.AreEqual(DownlightY, position.y, Tolerance, $"{fixture.name}'s height");
                var light = fixture.GetComponentInChildren<Light>();
                Assert.IsNotNull(light, $"{fixture.name} has no Light");
                Assert.AreEqual(LightType.Spot, light.type, fixture.name);
                Assert.Less(Vector3.Angle(Vector3.down, light.transform.forward), 0.1f, $"{fixture.name} does not point straight down");
                Assert.AreEqual(LightShadows.None, light.shadows, $"{fixture.name} shadows");
            }
        }
    }
}
