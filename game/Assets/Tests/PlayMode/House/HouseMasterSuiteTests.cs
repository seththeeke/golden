using System.Collections;
using System.Linq;
using Golden.Runtime.Architecture;
using Golden.Runtime.Furniture;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>
    /// docs/specs/23-house-graybox.md section 8 and legs HOUSE-12 and HOUSE-16: the master suite's three shells, the bedroom's
    /// floor-to-ceiling windows and curtains (rule 3.19.3), the bedroom's furniture, seating area and pictures (rule 3.19.4), and the
    /// suite's downlights (rule 3.19.8).
    /// </summary>
    public sealed class HouseMasterSuiteTests : InputTestFixture
    {
        private const string Scene = "House";
        private const int EnvironmentLayer = 6;
        private const float Tolerance = 0.01f;
        private const float EyeHeight = 1.5f;
        private const float RayLength = 100f;
        private const string Room = "house-master-bedroom";

        // Rules 3.19.1 and 3.19.2.
        private const float Height = 3.6576f;
        private const float BedWestX = 10.868f;
        private const float BedEastX = 23.0f;
        private const float BedSouthZ = -9.144f;
        private const float BedNorthZ = -1.8288f;
        private const float SuiteWestX = 23.2f;
        private const float SuiteEastX = 32.3f;
        private const float BathSouthZ = -4.4f;
        private const float BathNorthZ = 0.7f;
        private const float ClosetSouthZ = -9.144f;
        private const float ClosetNorthZ = -5.2f;

        // Rules 3.19.3 and 3.19.7: the windows' sill, head and width; the doorways' centers along z and height.
        private const float WindowSill = 0.15f;
        private const float WindowHead = 3.45f;
        private const float WindowWidth = 3.6576f;
        private const float BathDoorZ = -2.6f;
        private const float ClosetDoorZ = -7.0f;
        private const float OpeningHeight = 2.4384f;

        /// <summary>Rule 3.9.3: the crown's 0.1 m leg reaches down the wall to this height in a 12 ft room.</summary>
        private const float CrownBottom = Height - 0.1f;

        /// <summary>Rule 3.19.3: the curtain rod's height and each stack's width, bottom and top.</summary>
        private const float RodY = 3.5f;
        private const float StackWidth = 1.75f;
        private const float StackBottom = 0.02f;

        /// <summary>The Great Room door (rule 3.11.1) and the bath and closet doors: each opening's half width and the clear depth in front.</summary>
        private const float GreatRoomDoorZ = -3.91f;
        private const float DoorHalfWidth = 0.4572f;
        private const float DoorClearance = 1.2f;

        /// <summary>Where a ray south from the bedroom counts as outside: past the south wall's outer face at z -9.344.</summary>
        private const float OutsideZ = -9.4f;

        /// <summary>Rule 3.18.5: every downlight stands at least this far from each wall, 0.02 m below the ceiling.</summary>
        private const float WallClearance = 0.6f;
        private const float DownlightY = Height - 0.02f;

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly (string Name, float X)[] Windows = { ("MasterWindow1", 14.0f), ("MasterWindow2", 19.9f) };

        private PlayerTestSupport _player = new PlayerTestSupport();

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
        public IEnumerator EachRoomsWallsFloorAndCeilingSitAtItsInteriorBounds()
        {
            yield return _player.Load(Scene, false);

            // The bedroom: z -4.6 passes south of the Great Room door's opening; x 17.0 meets the pier between the windows.
            var bedroom = new Vector3(13.5f, EyeHeight, -4.6f);
            AssertShell(bedroom, Vector3.right, BedEastX, p => p.x, "bedroom east wall");
            AssertShell(bedroom, Vector3.left, BedWestX, p => p.x, "bedroom west wall");
            AssertShell(bedroom, Vector3.forward, BedNorthZ, p => p.z, "bedroom north wall");
            AssertShell(new Vector3(17.0f, EyeHeight, -5.0f), Vector3.back, BedSouthZ, p => p.z, "bedroom south wall between the windows");
            AssertShell(bedroom, Vector3.up, Height, p => p.y, "bedroom ceiling");
            AssertShell(bedroom, Vector3.down, 0f, p => p.y, "bedroom floor");

            var bath = new Vector3(27.75f, EyeHeight, -1.85f);
            AssertShell(bath, Vector3.right, SuiteEastX, p => p.x, "bath east wall");
            AssertShell(new Vector3(27.75f, EyeHeight, -0.5f), Vector3.left, SuiteWestX, p => p.x, "bath west wall");
            AssertShell(bath, Vector3.forward, BathNorthZ, p => p.z, "bath north wall");
            AssertShell(bath, Vector3.back, BathSouthZ, p => p.z, "bath south wall");
            AssertShell(bath, Vector3.up, Height, p => p.y, "bath ceiling");
            AssertShell(bath, Vector3.down, 0f, p => p.y, "bath floor");

            // z -8.3 passes south of the closet doorway, so the ray west meets the bedroom's east wall.
            var closet = new Vector3(27.75f, EyeHeight, -8.3f);
            AssertShell(closet, Vector3.right, SuiteEastX, p => p.x, "closet east wall");
            AssertShell(closet, Vector3.left, SuiteWestX, p => p.x, "closet west wall");
            AssertShell(closet, Vector3.forward, ClosetNorthZ, p => p.z, "closet north wall");
            AssertShell(closet, Vector3.back, ClosetSouthZ, p => p.z, "closet south wall");
            AssertShell(closet, Vector3.up, Height, p => p.y, "closet ceiling");
            AssertShell(closet, Vector3.down, 0f, p => p.y, "closet floor");
        }

        [UnityTest]
        public IEnumerator TheBathAndClosetDoorwaysAreOpenBelowTheirHeaders()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, z) in new[] { ("bath", BathDoorZ), ("closet", ClosetDoorZ) })
            {
                AssertShell(new Vector3(21.5f, 1.2f, z), Vector3.right, SuiteEastX, p => p.x, $"the ray east through the {name} doorway");
                AssertShell(new Vector3(21.5f, OpeningHeight + 0.5f, z), Vector3.right, BedEastX, p => p.x, $"the {name} doorway's header");
            }
        }

        [UnityTest]
        public IEnumerator EachFloorToCeilingWindowHasItsStopAndARaySouthReachesTheOutside()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, x) in Windows)
            {
                var window = GameObject.Find($"/House/MasterBedroom/{name}");
                Assert.IsNotNull(window, $"no {name}");
                var glass = window.transform.Find("Glass").GetComponent<Renderer>().bounds;
                HouseWindowStops.AssertStop(window, glass);
                Assert.AreEqual(WindowSill, glass.min.y, Tolerance, $"{name}'s sill: {glass}");
                Assert.AreEqual(WindowHead, glass.max.y, Tolerance, $"{name}'s head: {glass}");
                Assert.AreEqual(WindowWidth, glass.size.x, Tolerance, $"{name}'s width: {glass}");
                Assert.AreEqual(x, glass.center.x, Tolerance, $"{name}'s center: {glass}");

                var origin = new Vector3(x, (WindowSill + WindowHead) / 2f, -5.0f);
                var hits = Physics.RaycastAll(origin, Vector3.back, RayLength, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                    .Where(h => h.collider.GetComponent<CharacterController>() == null && h.collider.name != "Opening");
                foreach (var hit in hits)
                {
                    Assert.Less(hit.point.z, OutsideZ, $"the ray south through {name} hit {hit.collider.name} at {hit.point}");
                }
            }
        }

        [UnityTest]
        public IEnumerator TheCurtainsHangFromARodAndCoverOnlyTheWindowsOuterEdges()
        {
            yield return _player.Load(Scene, false);
            var curtains = GameObject.Find("/House/MasterBedroom/Curtains");
            Assert.IsNotNull(curtains, "no Curtains");
            Assert.AreEqual(0, curtains.GetComponentsInChildren<Collider>().Length, "the curtains hold colliders");
            foreach (var renderer in curtains.GetComponentsInChildren<Renderer>())
            {
                Assert.AreNotEqual(ShadowCastingMode.Off, renderer.shadowCastingMode, $"{renderer.name} casts no shadow");
                var b = renderer.bounds;
                Assert.Less(b.max.y, CrownBottom, $"{renderer.name} reaches the crown: {b}");
                Assert.GreaterOrEqual(b.min.z, BedSouthZ - Tolerance, $"{renderer.name} crosses the south wall: {b}");
                Assert.GreaterOrEqual(b.min.x, BedWestX - Tolerance, $"{renderer.name} crosses the west wall: {b}");
                Assert.LessOrEqual(b.max.x, BedEastX + Tolerance, $"{renderer.name} crosses the east wall: {b}");
            }

            var rod = curtains.transform.Find("Rod").GetComponent<Renderer>().bounds;
            Assert.AreEqual(RodY, rod.center.y, Tolerance, $"the rod's height: {rod}");
            Assert.Greater(rod.size.x, BedEastX - BedWestX - 0.3f, $"the rod does not span the south wall: {rod}");

            // Each stack runs 1.4 m in from its side wall and ends inside the outer quarter of its window.
            var stacks = new[] { ("CurtainWest", BedWestX, 1f, Windows[0].X), ("CurtainEast", BedEastX, -1f, Windows[1].X) };
            foreach (var (name, wallX, inward, windowX) in stacks)
            {
                var stack = curtains.transform.Find(name);
                Assert.IsNotNull(stack, $"no {name}");
                var folds = stack.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Fold")).ToArray();
                Assert.That(folds.Length, Is.InRange(5, 7), $"{name}'s folds");
                Assert.IsNotNull(stack.Find("TieBack"), $"{name} has no tie-back");
                foreach (var fold in folds)
                {
                    Assert.AreEqual("CurtainFabric", fold.sharedMaterial.name, $"{name}/{fold.name}'s material");
                }

                var bounds = Union(folds.Select(f => f.bounds));
                Assert.AreEqual(StackBottom, bounds.min.y, Tolerance, $"{name}'s bottom: {bounds}");
                Assert.AreEqual(WindowHead, bounds.max.y, Tolerance, $"{name}'s top: {bounds}");
                Assert.AreEqual(StackWidth, bounds.size.x, Tolerance, $"{name}'s width: {bounds}");
                var outer = inward > 0f ? bounds.min.x : bounds.max.x;
                var inner = inward > 0f ? bounds.max.x : bounds.min.x;
                Assert.Less(Mathf.Abs(outer - wallX), 0.05f, $"{name} is not pulled back to the wall: {bounds}");
                Assert.GreaterOrEqual(Mathf.Abs(outer - wallX), 0.03f - Tolerance, $"{name} touches the wall's baseboard: {bounds}");
                Assert.GreaterOrEqual(bounds.min.z, BedSouthZ + 0.03f - Tolerance, $"{name} touches the south wall's baseboard: {bounds}");
                var windowOuter = windowX - (inward * WindowWidth / 2f);
                Assert.Greater((inner - windowOuter) * inward, 0f, $"{name} does not reach its window: {bounds}");
                Assert.Less((inner - windowOuter) * inward, WindowWidth / 4f, $"{name} covers more than its window's outer edge: {bounds}");
            }
        }

        [UnityTest]
        public IEnumerator EveryBedroomPieceStandsInTheBedroomWithOneColliderOnItsRoot()
        {
            yield return _player.Load(Scene, false);
            var pieces = new[]
            {
                ("KingBed", FurnitureKind.KING_BED),
                ("BedBench", FurnitureKind.BENCH),
                ("NightstandWest", FurnitureKind.NIGHTSTAND),
                ("NightstandEast", FurnitureKind.NIGHTSTAND),
                ("BedsideLampWest", FurnitureKind.LAMP),
                ("BedsideLampEast", FurnitureKind.LAMP),
                ("DresserWest", FurnitureKind.LONG_DRESSER),
                ("DresserEast", FurnitureKind.LONG_DRESSER),
                ("Sofa", FurnitureKind.COUCH),
                ("ArmchairWest", FurnitureKind.ARMCHAIR),
                ("ArmchairEast", FurnitureKind.ARMCHAIR),
                ("SeatingTable", FurnitureKind.ROUND_TABLE),
            };
            foreach (var (name, kind) in pieces)
            {
                var piece = Piece(name);
                var authoring = piece.GetComponent<FurnitureAuthoring>();
                Assert.IsNotNull(authoring, $"{name} has no FurnitureAuthoring");
                Assert.AreEqual(kind, authoring.Kind, $"{name}'s kind");
                Assert.AreEqual(name, authoring.Label, $"{name}'s label");
                Assert.AreEqual(EnvironmentLayer, piece.layer, $"{name}'s layer");
                var colliders = piece.GetComponentsInChildren<Collider>();
                Assert.AreEqual(1, colliders.Length, $"{name}'s colliders");
                Assert.AreSame(piece, colliders[0].gameObject, $"{name}'s collider is not on its root");
                Assert.IsInstanceOf<BoxCollider>(colliders[0], $"{name}'s collider");
                AssertInsideBedroom(colliders[0].bounds, name);
            }
        }

        [UnityTest]
        public IEnumerator TheGrandBedNightstandsAndDressersHaveTheirSizes()
        {
            yield return _player.Load(Scene, false);

            // Rule 3.19.4: a platform 2.4 by 2.5 m, the mattress top at 0.7 m, a headboard 2.6 m wide and 1.9 m high, centered on x 16.9.
            var bed = Piece("KingBed");
            var top = bed.GetComponent<FurnitureAuthoring>().Top;
            Assert.AreEqual(16.9f, top.Center.x, Tolerance, "the bed's center");
            Assert.AreEqual(0.7f, top.Center.y, Tolerance, "the mattress's top");
            var platform = bed.transform.Find("Platform").GetComponent<Renderer>().bounds;
            Assert.AreEqual(2.4f, platform.size.x, Tolerance, $"the platform's width: {platform}");
            Assert.AreEqual(2.5f, platform.size.z, Tolerance, $"the platform's length: {platform}");
            var headboard = bed.transform.Find("Headboard").GetComponent<Renderer>().bounds;
            Assert.AreEqual(2.6f, headboard.size.x, Tolerance, $"the headboard's width: {headboard}");
            Assert.AreEqual(1.9f, headboard.max.y, Tolerance, $"the headboard's height: {headboard}");
            Assert.GreaterOrEqual(bed.GetComponentsInChildren<Renderer>().Count(r => r.name.StartsWith("Channel")), 5, "the headboard's channels");
            Assert.GreaterOrEqual(bed.GetComponentsInChildren<Renderer>().Count(r => r.name.Contains("Pillow") || r.name.Contains("Sham")), 4, "the bed's pillows");
            var bedBounds = bed.GetComponent<Collider>().bounds;
            Assert.AreEqual(BedNorthZ, bedBounds.max.z, 0.05f, $"the bed does not stand against the north wall: {bedBounds}");

            // The bench stands at the bed's foot.
            var bench = Piece("BedBench").GetComponent<Collider>().bounds;
            Assert.AreEqual(16.9f, bench.center.x, Tolerance, $"the bench's center: {bench}");
            Assert.LessOrEqual(bench.max.z, bedBounds.min.z, $"the bench overlaps the bed: {bench}");
            Assert.Less(bedBounds.min.z - bench.max.z, 0.3f, $"the bench is not at the bed's foot: {bench}");

            foreach (var side in new[] { "West", "East" })
            {
                var stand = Piece($"Nightstand{side}").GetComponent<Collider>().bounds;
                Assert.AreEqual(0.8f, stand.size.x, Tolerance, $"Nightstand{side}'s width: {stand}");
                var dresser = Piece($"Dresser{side}").GetComponent<Collider>().bounds;
                Assert.AreEqual(2.2f, dresser.size.z, Tolerance, $"Dresser{side}'s length: {dresser}");
                Assert.AreEqual(0.55f, dresser.size.x, Tolerance, $"Dresser{side}'s depth: {dresser}");
                Assert.AreEqual(1.0f, dresser.size.y, Tolerance, $"Dresser{side}'s height: {dresser}");
            }
        }

        [UnityTest]
        public IEnumerator TheSeatingAreaSitsEastOfTheBedFacingTheWindowsOnItsRug()
        {
            yield return _player.Load(Scene, false);
            var sofa = Piece("Sofa");
            var table = Piece("SeatingTable");
            Assert.AreEqual(19.5f, sofa.transform.position.x, Tolerance, "the sofa's offset");
            Assert.AreEqual(19.5f, table.transform.position.x, Tolerance, "the table's offset");
            Assert.AreEqual(2.4f, ((BoxCollider)sofa.GetComponent<Collider>()).size.x, Tolerance, "the sofa's width");
            Assert.AreEqual(1.2f, table.GetComponent<Collider>().bounds.size.x, Tolerance, "the table's diameter");
            Assert.Less(Vector3.Angle(Front(sofa), Vector3.back), 1f, "the sofa does not face the windows");
            Assert.Greater(sofa.transform.position.z, table.transform.position.z, "the sofa does not sit behind the table");

            foreach (var side in new[] { "West", "East" })
            {
                var chair = Piece($"Armchair{side}");
                Assert.AreEqual(1.0f, ((BoxCollider)chair.GetComponent<Collider>()).size.x, Tolerance, $"Armchair{side}'s width");
                var offset = chair.transform.position - table.transform.position;
                offset.y = 0f;
                Assert.AreEqual(1.5f, offset.magnitude - 0.6f, Tolerance, $"Armchair{side}'s distance from the table's edge");
                Assert.Less(Vector3.Angle(Front(chair), Vector3.back), 30f, $"Armchair{side} does not face the windows");
                Assert.Less(Vector3.Dot(Front(chair), offset), 0f, $"Armchair{side} does not turn toward the table");
            }

            // At least 1.2 m between the bed's bench and every seating piece.
            var bench = Piece("BedBench").GetComponent<Collider>().bounds;
            foreach (var name in new[] { "Sofa", "SeatingTable", "ArmchairWest", "ArmchairEast" })
            {
                var bounds = Piece(name).GetComponent<Collider>().bounds;
                Assert.GreaterOrEqual(bench.min.z - bounds.max.z, 1.2f - Tolerance, $"{name} stands too close to the bench: {bounds}");
            }

            var rug = Piece("MasterRug");
            var decor = rug.GetComponent<DecorAuthoring>();
            Assert.IsNotNull(decor, "the rug has no DecorAuthoring");
            Assert.AreEqual(DecorKind.CARPET, decor.Kind, "the rug's kind");
            Assert.AreEqual(Room, decor.RoomId, "the rug's room");
            Assert.AreEqual(0, rug.GetComponentsInChildren<Collider>().Length, "the rug holds colliders");
            var rugBounds = rug.GetComponentInChildren<Renderer>().bounds;
            Assert.AreEqual(3.6f, rugBounds.size.x, Tolerance, $"the rug's width: {rugBounds}");
            Assert.AreEqual(3.0f, rugBounds.size.z, Tolerance, $"the rug's length: {rugBounds}");
            AssertInsideBedroom(rugBounds, "MasterRug");
            foreach (var piece in new[] { sofa, table })
            {
                var p = piece.transform.position;
                Assert.IsTrue(rugBounds.Contains(new Vector3(p.x, rugBounds.center.y, p.z)), $"{piece.name} is not on the rug");
            }
        }

        [UnityTest]
        public IEnumerator NothingInTheBedroomStandsInFrontOfItsDoors()
        {
            yield return _player.Load(Scene, false);
            var clear = new[]
            {
                ("the Great Room door", Clear(BedWestX, BedWestX + DoorClearance, GreatRoomDoorZ)),
                ("the bath door", Clear(BedEastX - DoorClearance, BedEastX, BathDoorZ)),
                ("the closet door", Clear(BedEastX - DoorClearance, BedEastX, ClosetDoorZ)),
            };
            var renderers = GameObject.Find("/MasterFurniture").GetComponentsInChildren<Renderer>()
                .Concat(GameObject.Find("/House/MasterBedroom/Curtains").GetComponentsInChildren<Renderer>());
            foreach (var renderer in renderers)
            {
                foreach (var (door, box) in clear)
                {
                    Assert.IsFalse(box.Intersects(renderer.bounds), $"{renderer.transform.parent.name}/{renderer.name} stands in front of {door}: {renderer.bounds}");
                }
            }
        }

        [UnityTest]
        public IEnumerator BedArtAndThreePicturesHangOnTheBedroomWallsWithoutColliders()
        {
            yield return _player.Load(Scene, false);
            var pictures = GameObject.Find("/MasterFurniture").GetComponentsInChildren<DecorAuthoring>()
                .Where(d => d.Kind == DecorKind.PICTURE)
                .ToArray();
            Assert.AreEqual(4, pictures.Length, "pictures");
            foreach (var picture in pictures)
            {
                Assert.AreEqual(Room, picture.RoomId, $"{picture.name}'s room");
                Assert.AreEqual(0, picture.GetComponentsInChildren<Collider>().Length, $"{picture.name} holds colliders");
                var bounds = Union(picture.GetComponentsInChildren<Renderer>().Select(r => r.bounds));
                if (picture.name != "BedArt")
                {
                    Assert.AreEqual(1.9f, bounds.center.y, Tolerance, $"{picture.name}'s height");
                }

                Assert.Less(bounds.max.y, CrownBottom, $"{picture.name} reaches the crown: {bounds}");
                AssertInsideBedroom(bounds, picture.name);
            }

            // Rule 3.19.4: BedArt, 2.2 by 1.1 m, centered over the headboard with its bottom 0.2 m above the headboard's top.
            var art = pictures.Single(p => p.name == "BedArt");
            var artBounds = Union(art.GetComponentsInChildren<Renderer>().Select(r => r.bounds));
            var headboard = Piece("KingBed").transform.Find("Headboard").GetComponent<Renderer>().bounds;
            Assert.AreEqual(headboard.center.x, artBounds.center.x, Tolerance, $"BedArt is not centered over the headboard: {artBounds}");
            Assert.AreEqual(headboard.max.y + 0.2f, artBounds.min.y, Tolerance, $"BedArt's bottom: {artBounds}");
            Assert.AreEqual(2.2f, artBounds.size.x, Tolerance, $"BedArt's width: {artBounds}");
            Assert.AreEqual(1.1f, artBounds.size.y, Tolerance, $"BedArt's height: {artBounds}");
        }

        [UnityTest]
        public IEnumerator TheDownlightsStandInsideEachRoom()
        {
            yield return _player.Load(Scene, false);
            AssertDownlights("MasterBedroom", BedWestX, BedEastX, BedSouthZ, BedNorthZ);
            AssertDownlights("MasterBath", SuiteWestX, SuiteEastX, BathSouthZ, BathNorthZ);
            AssertDownlights("MasterCloset", SuiteWestX, SuiteEastX, ClosetSouthZ, ClosetNorthZ);
        }

        /// <summary>The bedroom piece <c>MasterFurniture/&lt;name&gt;</c>; fails when it is missing.</summary>
        private static GameObject Piece(string name)
        {
            var piece = GameObject.Find($"/MasterFurniture/{name}");
            Assert.IsNotNull(piece, $"no {name}");
            return piece;
        }

        /// <summary>A prefab's front, its local -z.</summary>
        private static Vector3 Front(GameObject piece) => -piece.transform.forward;

        /// <summary>The space a door needs kept clear: the opening's width along z, from <paramref name="x0"/> to <paramref name="x1"/>, floor to the opening's head.</summary>
        private static Bounds Clear(float x0, float x1, float z)
        {
            var bounds = new Bounds();
            bounds.SetMinMax(new Vector3(x0, 0f, z - DoorHalfWidth), new Vector3(x1, OpeningHeight, z + DoorHalfWidth));
            return bounds;
        }

        private static Bounds Union(System.Collections.Generic.IEnumerable<Bounds> all) => all.Aggregate((a, b) =>
        {
            a.Encapsulate(b);
            return a;
        });

        /// <summary>Every fixture under <c>Lighting/&lt;group&gt;</c> holds one downward spot light 0.02 m below the ceiling and 0.6 m or more inside each wall.</summary>
        private static void AssertDownlights(string group, float x0, float x1, float z0, float z1)
        {
            var root = GameObject.Find($"/Lighting/{group}");
            Assert.IsNotNull(root, $"no Lighting/{group}");
            Assert.Greater(root.transform.childCount, 0, $"Lighting/{group} has no downlights");
            foreach (Transform fixture in root.transform)
            {
                var lights = fixture.GetComponentsInChildren<Light>();
                Assert.AreEqual(1, lights.Length, $"{fixture.name}'s lights");
                var light = lights[0];
                Assert.AreEqual(LightType.Spot, light.type, $"{fixture.name}'s light type");
                Assert.Less(Vector3.Angle(Vector3.down, light.transform.forward), 0.1f, $"{fixture.name} does not point down");
                var p = fixture.position;
                Assert.AreEqual(DownlightY, p.y, Tolerance, $"{fixture.name}'s height");
                Assert.GreaterOrEqual(p.x, x0 + WallClearance - Tolerance, $"{fixture.name} at {p}");
                Assert.LessOrEqual(p.x, x1 - WallClearance + Tolerance, $"{fixture.name} at {p}");
                Assert.GreaterOrEqual(p.z, z0 + WallClearance - Tolerance, $"{fixture.name} at {p}");
                Assert.LessOrEqual(p.z, z1 - WallClearance + Tolerance, $"{fixture.name} at {p}");
            }
        }

        private static void AssertInsideBedroom(Bounds bounds, string name)
        {
            Assert.GreaterOrEqual(bounds.min.x, BedWestX - Tolerance, $"{name} crosses the west wall: {bounds}");
            Assert.LessOrEqual(bounds.max.x, BedEastX + Tolerance, $"{name} crosses the east wall: {bounds}");
            Assert.GreaterOrEqual(bounds.min.z, BedSouthZ - Tolerance, $"{name} crosses the south wall: {bounds}");
            Assert.LessOrEqual(bounds.max.z, BedNorthZ + Tolerance, $"{name} crosses the north wall: {bounds}");
            Assert.GreaterOrEqual(bounds.min.y, -Tolerance, $"{name} sinks below the floor: {bounds}");
            Assert.LessOrEqual(bounds.max.y, Height, $"{name} rises through the ceiling: {bounds}");
        }

        /// <summary>
        /// The nearest hit along the ray on the house's shell, the colliders under the root <c>House</c>, so furniture and doors in
        /// the rooms do not stand in for a wall.
        /// </summary>
        private static void AssertShell(Vector3 origin, Vector3 direction, float expected, System.Func<Vector3, float> axis, string what)
        {
            var house = GameObject.Find("/House").transform;
            var hits = Physics.RaycastAll(origin, direction, RayLength, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                .Where(h => h.collider.transform.IsChildOf(house))
                .OrderBy(h => h.distance)
                .ToArray();
            Assert.Greater(hits.Length, 0, $"{what}: the ray from {origin} hits nothing");
            Assert.AreEqual(expected, axis(hits[0].point), Tolerance, $"{what}: hit {hits[0].collider.name} at {hits[0].point}");
        }
    }
}
