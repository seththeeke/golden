using System.Collections;
using System.Linq;
using Golden.Runtime.Architecture;
using Golden.Runtime.Doors;
using Golden.Runtime.Furniture;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/23-house-graybox.md rules 3.23 and 3.29 and leg HOUSE-18: the weight room.</summary>
    public sealed class HouseGymTests : InputTestFixture
    {
        private const string Scene = "House";
        private const string Room = "house-gym";
        private const string ShellPath = "/House/Gym";
        private const string FurniturePath = "/GymFurniture";
        private const string LightsPath = "/Lighting/Gym";
        private const int EnvironmentLayer = 6;
        private const float Tolerance = 0.002f;
        private const float RayLength = 100f;

        // Rule 3.23.2: the interior bounds and the 12 ft ceiling.
        private const float West = -1.4f;
        private const float East = 12.0f;
        private const float South = 13.6f;
        private const float North = 21.2f;
        private const float Height = 3.6576f;

        /// <summary>Rule 3.23.3: the gym's part of the south wall ends here; the north hall owns the rest.</summary>
        private const float SouthWallEnd = 8.2f;

        // Rule 3.9.3 in a 12 ft room: the baseboard's top and the crown's bottom.
        private const float BaseboardTop = 0.1334f;
        private const float CrownBottom = 3.5576f;

        // Rule 3.22.4: openings in the walls run from 0.15 to 3.45 m.
        private const float Sill = 0.15f;
        private const float Head = 3.45f;

        // Rule 3.29.1: the three glass doors, 3.6 m wide, in the north wall's center plane, four sections of four panes.
        private const float GlassDoorWidth = 3.6f;
        private const float NorthPlane = 21.3f;
        private const int PaneCount = 16;
        private const int Sections = 4;
        private const int Columns = 4;

        /// <summary>Where a ray north from the gym counts as outside: past the north wall's outer face at z 21.4.</summary>
        private const float OutsideNorth = 21.5f;

        /// <summary>Where the rays toward the glass doors start: north of every piece of equipment.</summary>
        private const float DoorRayStartZ = 21.0f;

        // The east wall's windows, 2.0 m wide in its center plane.
        private const float EastWindowWidth = 2.0f;
        private const float EastPlane = 12.1f;
        private const float OutsideEast = 12.3f;

        // Rule 3.23.5: the casing's half width and the opening's height; the clear approach before each door.
        private const float CasingHalfWidth = 0.5372f;
        private const float OpeningHeight = 2.4384f;
        private const float ClearDepth = 1.2f;
        private const float ClearHalfWidth = 0.6f;

        // Rule 3.18.5: the downlights.
        private const float DownlightY = 3.6376f;
        private const float WallClearance = 0.6f;
        private const int DownlightCount = 16;

        private const int DumbbellPairs = 10;
        private const int StackPlates = 15;

        /// <summary>A point in the room's middle, above every piece of equipment, under the ceiling.</summary>
        private static Vector3 Middle => new Vector3(5.3f, 3.0f, 17.0f);

        private PlayerTestSupport _player = new PlayerTestSupport();

        /// <summary>Rule 3.29.1: each glass door's name and center along x.</summary>
        private static (string Name, float X)[] GlassDoors() => new[]
        {
            ("GymWindowDoor1", 0.9f),
            ("GymWindowDoor2", 5.3f),
            ("GymWindowDoor3", 9.7f),
        };

        /// <summary>The east wall's windows and their centers along z.</summary>
        private static (string Name, float Z)[] EastWindows() => new[]
        {
            ("GymWindowEast1", 15.6f),
            ("GymWindowEast2", 19.0f),
        };

        /// <summary>Rule 3.23.5: the two doors in the gym's south wall line, the game room's and the north hall's.</summary>
        private static float[] DoorCenters() => new[] { 0.4f, 9.75f };

        /// <summary>Rule 3.29.1: every piece of equipment, each with one collider on its root.</summary>
        private static (string Name, FurnitureKind Kind)[] FurniturePieces() => new[]
        {
            ("GymSquatRack", FurnitureKind.GYM_SQUAT_RACK),
            ("GymPlateTree", FurnitureKind.GYM_PLATE_TREE),
            ("GymDumbbellRack", FurnitureKind.GYM_DUMBBELL_RACK),
            ("GymBench", FurnitureKind.GYM_BENCH),
            ("GymTreadmill1", FurnitureKind.GYM_TREADMILL),
            ("GymTreadmill2", FurnitureKind.GYM_TREADMILL),
            ("GymElliptical", FurnitureKind.GYM_ELLIPTICAL),
            ("GymExerciseBike", FurnitureKind.GYM_EXERCISE_BIKE),
            ("GymRower", FurnitureKind.GYM_ROWER),
            ("GymTowelShelf", FurnitureKind.GYM_TOWEL_SHELF),
            ("GymCableMachine", FurnitureKind.GYM_CABLE_MACHINE),
            ("GymWaterFountain", FurnitureKind.GYM_WATER_FOUNTAIN),
        };

        /// <summary>Rule 3.29.1: the collider-less dressing, the mirror and the mats.</summary>
        private static (string Name, DecorKind Kind)[] DecorPieces() => new[]
        {
            ("GymMirror", DecorKind.MIRROR),
            ("GymMat1", DecorKind.CARPET),
            ("GymMat2", DecorKind.CARPET),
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

        private static Bounds Union(Renderer[] renderers, string name)
        {
            Assert.IsNotEmpty(renderers, $"{name} has no renderer");
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1))
            {
                bounds.Encapsulate(renderer.bounds);
            }

            return bounds;
        }

        private static Renderer[] Panes(GameObject door) =>
            door.GetComponentsInChildren<Renderer>().Where(r => r.name == "Glass").ToArray();

        private static void AssertInsideRoom(Bounds bounds, string name)
        {
            Assert.GreaterOrEqual(bounds.min.x, West - Tolerance, $"{name} reaches past the west wall: {bounds}");
            Assert.LessOrEqual(bounds.max.x, East + Tolerance, $"{name} reaches past the east wall: {bounds}");
            Assert.GreaterOrEqual(bounds.min.z, South - Tolerance, $"{name} reaches past the south wall: {bounds}");
            Assert.LessOrEqual(bounds.max.z, North + Tolerance, $"{name} reaches past the north wall: {bounds}");
            Assert.GreaterOrEqual(bounds.min.y, -Tolerance, $"{name} reaches under the floor: {bounds}");
            Assert.LessOrEqual(bounds.max.y, Head + Tolerance, $"{name} reaches into the crown: {bounds}");
        }

        /// <summary>The 1.2 m deep approach inside the gym before the door centered at <paramref name="x"/>, up to the opening's head.</summary>
        private static Bounds Approach(float x) =>
            new Bounds(new Vector3(x, OpeningHeight / 2f, South + (ClearDepth / 2f)), new Vector3(2f * ClearHalfWidth, OpeningHeight, ClearDepth));

        [UnityTest]
        public IEnumerator RaysFromTheRoomMeetTheShellAtItsInteriorBounds()
        {
            yield return _player.Load(Scene, false);
            foreach (var part in new[] { "Floor", "Ceiling", "WallSouth1", "WallSouthHeader", "WallSouth2", "WallWest", "WallEastBase", "WallEastTop", "WallNorthBase", "WallNorthTop", "WallNorth1", "WallNorth4" })
            {
                Find($"{ShellPath}/{part}");
            }

            Assert.AreEqual(West, Nearest(Middle, Vector3.left).point.x, Tolerance, "the west wall's face");
            Assert.AreEqual(East, Nearest(Middle, Vector3.right).point.x, Tolerance, "the east wall's face");
            Assert.AreEqual(South, Nearest(Middle, Vector3.back).point.z, Tolerance, "the south wall's face");
            Assert.AreEqual(North, Nearest(Middle, Vector3.forward).point.z, Tolerance, "the north wall's face");
            Assert.AreEqual(Height, Nearest(Middle, Vector3.up).point.y, Tolerance, "the ceiling");
            Assert.AreEqual(0f, Nearest(Middle, Vector3.down).point.y, Tolerance, "the floor");
            Assert.AreEqual("RubberFloor", Find($"{ShellPath}/Floor").GetComponent<Renderer>().sharedMaterial.name, "the floor's material");
        }

        [UnityTest]
        public IEnumerator TheSouthWallEndsAtTheNorthHallAndHoldsTheGameRoomOpeningWithCasingsOnBothFaces()
        {
            yield return _player.Load(Scene, false);
            var shell = Find(ShellPath);
            foreach (Transform part in shell.transform)
            {
                var renderer = part.GetComponent<Renderer>();
                if (renderer != null && renderer.bounds.max.z <= South + Tolerance)
                {
                    Assert.LessOrEqual(renderer.bounds.max.x, SouthWallEnd + Tolerance, $"{part.name} reaches into the north hall's wall: {renderer.bounds}");
                }
            }

            var opening = Find($"{ShellPath}/OpeningGameRoom");
            Assert.AreEqual(0.4f, opening.transform.position.x, Tolerance, "the game-room door's center");
            Assert.IsEmpty(opening.GetComponentsInChildren<Collider>(), "the opening's casings hold colliders");
            foreach (var prefix in new[] { string.Empty, "Far" })
            {
                foreach (var bar in new[] { "CasingWest", "CasingEast", "CasingHead" })
                {
                    Assert.IsNotNull(opening.transform.Find(prefix + bar), $"the opening has no {prefix}{bar}");
                }
            }

            var gymFace = opening.transform.Find("CasingHead").GetComponent<Renderer>().bounds;
            var farFace = opening.transform.Find("FarCasingHead").GetComponent<Renderer>().bounds;
            Assert.GreaterOrEqual(gymFace.min.z, South - Tolerance, $"the gym's casing is not on the gym's face: {gymFace}");
            Assert.LessOrEqual(farFace.max.z, South - 0.2f + Tolerance, $"the far casing is not on the game room's face: {farFace}");
            Assert.AreEqual(2f * CasingHalfWidth, gymFace.size.x, 0.01f, "the casing head's width");

            // The opening is empty from the floor to its head, and the header closes the wall above it.
            foreach (var y in new[] { 0.3f, 1.2f, 2.3f })
            {
                var origin = new Vector3(0.4f, y, South + 1.0f);
                Assert.IsFalse(
                    Physics.Raycast(origin, Vector3.back, 1.25f, 1 << EnvironmentLayer, QueryTriggerInteraction.Ignore),
                    $"the game-room opening is closed at y {y}");
            }

            Assert.AreEqual(South, Nearest(new Vector3(0.4f, 3.0f, South + 1.0f), Vector3.back).point.z, Tolerance, "the header over the opening");
        }

        [UnityTest]
        public IEnumerator TheThreeGlassDoorsFillTheNorthWallAndBlockThePlayer()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, x) in GlassDoors())
            {
                var door = Find($"{ShellPath}/{name}");
                var panes = Panes(door);
                Assert.AreEqual(PaneCount, panes.Length, $"{name}'s panes");
                foreach (var pane in panes)
                {
                    Assert.AreEqual("Glass", pane.sharedMaterial.name, $"{name}'s pane material");
                    Assert.AreEqual(ShadowCastingMode.Off, pane.shadowCastingMode, $"{name}'s pane casts a shadow");
                    Assert.AreEqual(NorthPlane, pane.bounds.center.z, Tolerance, $"{name}'s pane plane: {pane.bounds}");
                }

                var glass = Union(panes, name);
                Assert.AreEqual(x, glass.center.x, Tolerance, $"{name}'s center: {glass}");
                Assert.LessOrEqual(glass.size.x, GlassDoorWidth + Tolerance, $"{name}'s width: {glass}");
                Assert.Greater(glass.size.x, GlassDoorWidth - 0.1f, $"{name}'s width: {glass}");
                Assert.Greater(glass.min.y, BaseboardTop, $"{name} reaches into the baseboard: {glass}");
                Assert.Less(glass.max.y, CrownBottom, $"{name} reaches into the crown: {glass}");
                HouseWindowStops.AssertStop(door, glass);

                // A metal frame of rails at the section joints and stiles between the pane columns.
                for (var i = 1; i <= Sections + 1; i++)
                {
                    Assert.IsNotNull(door.transform.Find($"Rail{i}"), $"{name} has no Rail{i}");
                }

                for (var j = 1; j <= Columns + 1; j++)
                {
                    Assert.IsNotNull(door.transform.Find($"Stile{j}"), $"{name} has no Stile{j}");
                }

                // It never opens: no door station, and every ray at it from the room meets its stop at the wall's face.
                Assert.IsNull(door.GetComponentInChildren<DoorStation>(), $"{name} holds a DoorStation");
                Assert.IsNull(door.GetComponentInChildren<DoorAuthoring>(), $"{name} holds a DoorAuthoring");
                var stop = door.transform.Find("Opening").GetComponent<Collider>();
                foreach (var dx in new[] { -1.6f, -0.9f, 0f, 0.9f, 1.6f })
                {
                    foreach (var y in new[] { 0.3f, 1.0f, 1.7f, 2.5f, 3.3f })
                    {
                        var hit = Nearest(new Vector3(x + dx, y, DoorRayStartZ), Vector3.forward);
                        Assert.AreSame(stop, hit.collider, $"a ray north at ({x + dx}, {y}) meets {hit.collider.name}");
                        Assert.AreEqual(North, hit.point.z, Tolerance, $"{name}'s stop face");
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator ARayThroughEachGlassPanePassesEverythingButTheStop()
        {
            yield return _player.Load(Scene, false);
            var cellWidth = GlassDoorWidth / Columns;
            var cellHeight = (Head - Sill) / Sections;
            var direction = new Vector3(0f, 0.1f, 1f).normalized;
            foreach (var (name, x) in GlassDoors())
            {
                var panes = Panes(Find($"{ShellPath}/{name}"));
                for (var row = 0; row < Sections; row++)
                {
                    for (var column = 0; column < Columns; column++)
                    {
                        var target = new Vector3(x - (GlassDoorWidth / 2f) + ((column + 0.5f) * cellWidth), Sill + ((row + 0.5f) * cellHeight), NorthPlane);
                        var origin = target - (direction * ((NorthPlane - DoorRayStartZ) / direction.z));
                        var crossing = new Vector3(target.x, target.y, NorthPlane);
                        Assert.IsTrue(
                            panes.Any(p => p.bounds.Contains(crossing)),
                            $"the ray through {name}'s pane {row + 1}/{column + 1} misses the glass at {crossing}");
                        var hits = Physics.RaycastAll(origin, direction, RayLength, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                            .Where(h => h.collider.GetComponent<CharacterController>() == null && h.collider.name != "Opening");
                        foreach (var hit in hits)
                        {
                            Assert.Greater(hit.point.z, OutsideNorth, $"the ray through {name} hit {hit.collider.name} at {hit.point}");
                        }
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator EachEastWindowStandsAtItsBoundsWithItsStopAndARayThroughItLeavesTheHouse()
        {
            yield return _player.Load(Scene, false);
            foreach (var (name, z) in EastWindows())
            {
                var window = Find($"{ShellPath}/{name}");
                var glass = window.transform.Find("Glass");
                Assert.IsNotNull(glass, $"{name} has no Glass");
                var renderer = glass.GetComponent<Renderer>();
                Assert.AreEqual(ShadowCastingMode.Off, renderer.shadowCastingMode, $"{name}'s glass casts a shadow");
                var bounds = renderer.bounds;
                Assert.AreEqual(z - (EastWindowWidth / 2f), bounds.min.z, Tolerance, $"{name}'s south edge: {bounds}");
                Assert.AreEqual(z + (EastWindowWidth / 2f), bounds.max.z, Tolerance, $"{name}'s north edge: {bounds}");
                Assert.AreEqual(Sill, bounds.min.y, Tolerance, $"{name}'s sill: {bounds}");
                Assert.AreEqual(Head, bounds.max.y, Tolerance, $"{name}'s head: {bounds}");
                Assert.AreEqual(EastPlane, bounds.center.x, Tolerance, $"{name}'s plane: {bounds}");
                HouseWindowStops.AssertStop(window, bounds);

                var origin = new Vector3(East - 0.5f, (Sill + Head) / 2f, z);
                var direction = new Vector3(1f, 0.25f, 0f).normalized;
                var hits = Physics.RaycastAll(origin, direction, RayLength, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                    .Where(h => h.collider.GetComponent<CharacterController>() == null && h.collider.name != "Opening");
                foreach (var hit in hits)
                {
                    Assert.Greater(hit.point.x, OutsideEast, $"the ray through {name} hit {hit.collider.name} at {hit.point}");
                }
            }
        }

        [UnityTest]
        public IEnumerator EveryPieceOfEquipmentStandsInTheGymWithOneColliderOnItsRoot()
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

                // The collider covers every part, so nothing of the piece pokes out where the player walks.
                var parts = Union(piece.GetComponentsInChildren<Renderer>(), name);
                AssertInsideRoom(parts, name);
                var box = colliders[0].bounds;
                box.Expand(2f * Tolerance);
                Assert.IsTrue(box.Contains(parts.min) && box.Contains(parts.max), $"{name}'s parts {parts} reach out of its collider {colliders[0].bounds}");
            }
        }

        [UnityTest]
        public IEnumerator EveryDressingPieceStandsInTheGymWithoutColliders()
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
                AssertInsideRoom(Union(piece.GetComponentsInChildren<Renderer>(), name), name);
            }

            var root = Find(FurniturePath);
            Assert.AreEqual(FurniturePieces().Length + DecorPieces().Length, root.transform.childCount, "GymFurniture holds pieces the tests do not list");
        }

        [UnityTest]
        public IEnumerator TheMirrorHangsOnTheWestWallClearOfTheTrim()
        {
            yield return _player.Load(Scene, false);
            var face = Find($"{FurniturePath}/GymMirror").transform.Find("Face");
            Assert.IsNotNull(face, "GymMirror has no Face");
            var renderer = face.GetComponent<Renderer>();
            Assert.AreEqual("Mirror", renderer.sharedMaterial.name, "the mirror's material");
            Assert.GreaterOrEqual(renderer.sharedMaterial.GetFloat("_Smoothness"), 0.9f, "the mirror's smoothness");
            var bounds = renderer.bounds;
            Assert.AreEqual(West, bounds.min.x, Tolerance, $"the mirror is not on the west wall: {bounds}");
            Assert.Greater(bounds.size.z, 4f, $"the mirror's width: {bounds}");
            Assert.Greater(bounds.min.y, BaseboardTop, $"the mirror reaches into the baseboard: {bounds}");
            Assert.Less(bounds.max.y, CrownBottom, $"the mirror reaches into the crown: {bounds}");
        }

        [UnityTest]
        public IEnumerator TheEquipmentHoldsItsWorkingParts()
        {
            yield return _player.Load(Scene, false);

            // The squat rack: four uprights, two safeties and a barbell loaded with two plates a side.
            var rack = Find($"{FurniturePath}/GymSquatRack").transform;
            foreach (var part in new[] { "Upright1", "Upright2", "Upright3", "Upright4", "SafetyWest", "SafetyEast", "BarbellShaft", "BarbellPlateWest1", "BarbellPlateWest2", "BarbellPlateEast1", "BarbellPlateEast2" })
            {
                Assert.IsNotNull(rack.Find(part), $"the squat rack has no {part}");
            }

            // The dumbbell rack: ten pairs, each pair alike, each heavier pair larger than the last.
            var dumbbells = Find($"{FurniturePath}/GymDumbbellRack").transform;
            var last = 0f;
            for (var pair = 1; pair <= DumbbellPairs; pair++)
            {
                var a = dumbbells.Find($"Dumbbell{pair}A");
                var b = dumbbells.Find($"Dumbbell{pair}B");
                Assert.IsNotNull(a, $"the dumbbell rack has no Dumbbell{pair}A");
                Assert.IsNotNull(b, $"the dumbbell rack has no Dumbbell{pair}B");
                var size = Union(a.GetComponentsInChildren<Renderer>(), a.name).size;
                Assert.AreEqual(size.y, Union(b.GetComponentsInChildren<Renderer>(), b.name).size.y, Tolerance, $"pair {pair}'s two dumbbells differ");
                Assert.Greater(size.y, last, $"pair {pair} is no larger than pair {pair - 1}");
                last = size.y;
            }

            Assert.IsNull(dumbbells.Find($"Dumbbell{DumbbellPairs + 1}A"), "the dumbbell rack holds more than ten pairs");

            // The cable machine: two towers with weight stacks, a crossbar, and a pulley and cable on each tower.
            var cable = Find($"{FurniturePath}/GymCableMachine").transform;
            foreach (var side in new[] { "West", "East" })
            {
                for (var plate = 1; plate <= StackPlates; plate++)
                {
                    Assert.IsNotNull(cable.Find($"{side}Plate{plate}"), $"the {side} tower has no {side}Plate{plate}");
                }

                foreach (var part in new[] { "TopPulley", "CornerPulley", "Pulley", "StackCable", "PostCable", "Handle" })
                {
                    Assert.IsNotNull(cable.Find(side + part), $"the {side} tower has no {side}{part}");
                }
            }

            Assert.IsNotNull(cable.Find("Crossbar"), "the cable machine has no Crossbar");

            // The cardio row faces the glass doors from inside the room.
            foreach (var name in new[] { "GymTreadmill1", "GymTreadmill2", "GymElliptical", "GymExerciseBike", "GymRower" })
            {
                var bounds = Find($"{FurniturePath}/{name}").GetComponent<BoxCollider>().bounds;
                Assert.Greater(bounds.min.z, (South + North) / 2f, $"{name} is not in the cardio row by the glass: {bounds}");
            }
        }

        [UnityTest]
        public IEnumerator BothDoorsKeepAClearApproachInsideTheGym()
        {
            yield return _player.Load(Scene, false);
            var pieces = Find(FurniturePath).GetComponentsInChildren<Renderer>();
            foreach (var x in DoorCenters())
            {
                var approach = Approach(x);
                foreach (var renderer in pieces)
                {
                    Assert.IsFalse(approach.Intersects(renderer.bounds), $"{renderer.transform.parent.name}/{renderer.name} stands before the door at x {x}: {renderer.bounds}");
                }

                // Above the baseboard and off the wall's face, nothing solid stands before the door.
                var center = approach.center + new Vector3(0f, Sill / 2f, Tolerance * 5f);
                var half = (approach.extents - new Vector3(0f, Sill / 2f, Tolerance * 5f)) - (Vector3.one * Tolerance);
                var solid = Physics.OverlapBox(center, half, Quaternion.identity, 1 << EnvironmentLayer, QueryTriggerInteraction.Ignore);
                Assert.IsEmpty(solid, $"before the door at x {x} stand {string.Join(", ", solid.Select(c => c.name))}");
            }
        }

        [UnityTest]
        public IEnumerator SixteenDownlightsHangUnderTheCeilingClearOfTheWalls()
        {
            yield return _player.Load(Scene, false);
            var group = Find(LightsPath).transform;
            Assert.AreEqual(DownlightCount, group.childCount, "the gym's downlights");
            for (var i = 1; i <= DownlightCount; i++)
            {
                var fixture = group.Find($"GymDownlight{i:00}");
                Assert.IsNotNull(fixture, $"the gym has no GymDownlight{i:00}");
                Assert.IsNotNull(fixture.GetComponentInChildren<Light>(), $"GymDownlight{i:00} has no Light");
                var p = fixture.position;
                Assert.AreEqual(DownlightY, p.y, Tolerance, $"GymDownlight{i:00}'s height");
                Assert.GreaterOrEqual(p.x, West + WallClearance, $"GymDownlight{i:00} is too near the west wall");
                Assert.LessOrEqual(p.x, East - WallClearance, $"GymDownlight{i:00} is too near the east wall");
                Assert.GreaterOrEqual(p.z, South + WallClearance, $"GymDownlight{i:00} is too near the south wall");
                Assert.LessOrEqual(p.z, North - WallClearance, $"GymDownlight{i:00} is too near the north wall");
            }
        }
    }
}
