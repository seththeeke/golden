using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Golden.Editor
{
    /// <summary>
    /// Builds the Great Room's west and east walls around their four openings (docs/specs/23-house-graybox.md rules 3.11 and 3.20).
    /// Each wall is full-height slabs between the openings and a header above each one. The two closed placeholders hold a fixed leaf
    /// centered in the wall with a collider, a collider-less pull on the room side, and a collider-less three-bar casing proud of the
    /// wall's room face. The kitchen and master bedroom openings hold no leaf and no pull (their working doors are built by
    /// <see cref="HouseDoors"/>) and carry the casing on both faces of the wall.
    /// </summary>
    internal static class HouseSideWalls
    {
        private const string DoorPath = PlaygroundBuilder.ArtFolder + "/Door.mat";
        private const string FramePath = PlaygroundBuilder.ArtFolder + "/Frame.mat";

        private const float Wall = 0.2f;
        private const float Height = 6.096f;

        // Rule 3.2: the Great Room's interior bounds, x -10.668 to 10.668 and z -9.144 to 5.4864.
        private const float GreatHalfX = 10.668f;
        private const float GreatSouthZ = -9.144f;
        private const float GreatNorthZ = 5.4864f;

        // Rule 3.11.2: a 3 by 8 ft opening, a 0.05 m leaf, and 0.08 m casing bars 0.02 m proud of the room face.
        internal const float OpeningHalfWidth = 0.4572f;
        internal const float OpeningHeight = 2.4384f;
        internal const float CasingWidth = 0.08f;
        private const float LeafThickness = 0.05f;
        private const float CasingDepth = 0.02f;

        // The pull matches the front doors' (rule 3.3.2): 0.03 by 0.45 by 0.03 m, centered at y 1.1, 0.12 m from the leaf's edge.
        private const float PullThickness = 0.03f;
        private const float PullLength = 0.45f;
        private const float PullHeight = 1.1f;
        private const float PullInset = 0.12f;

        /// <summary>Half the width along the wall from a door's center to its casing's outer edge.</summary>
        internal const float CasingHalfWidth = OpeningHalfWidth + CasingWidth;

        /// <summary>
        /// Rule 3.11.1: each opening's name, its wall (-1 west, +1 east), its center along z, and whether it holds a fixed leaf. The two
        /// working-door openings (rule 3.20) are not named <c>Door*</c>, so the skins that replace placeholder leaves pass them by.
        /// </summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly (string Name, float Side, float Z, bool Leaf)[] Doors =
        {
            ("OpeningKitchen", -1f, -5.5f, false),
            ("DoorWestHall", -1f, 2.57f, true),
            ("OpeningMasterBedroom", 1f, -3.91f, false),
            ("DoorEastHall", 1f, 3.05f, true),
        };

        /// <summary>Builds <c>WallWest1..</c>, <c>WallEast1..</c>, their headers and the four openings under <paramref name="greatRoom"/>.</summary>
        internal static void Build(Transform greatRoom, Material wall)
        {
            var door = Load(DoorPath);
            var frame = Load(FramePath);
            BuildWall(greatRoom, "WallWest", -1f, wall, door, frame);
            BuildWall(greatRoom, "WallEast", 1f, wall, door, frame);
        }

        /// <summary>One side wall: full-height pieces between its openings, a header above each, and each opening's door.</summary>
        private static void BuildWall(Transform room, string name, float side, Material wall, Material door, Material frame)
        {
            var (x0, x1) = side < 0f ? (-GreatHalfX - Wall, -GreatHalfX) : (GreatHalfX, GreatHalfX + Wall);
            var doors = Doors.Where(d => d.Side * side > 0f).OrderBy(d => d.Z).ToArray();
            var from = GreatSouthZ - Wall;
            for (var i = 0; i < doors.Length; i++)
            {
                var z = doors[i].Z;
                Slab(room, $"{name}{i + 1}", x0, x1, 0f, Height, from, z - OpeningHalfWidth, wall);
                Slab(room, $"{name}Header{i + 1}", x0, x1, OpeningHeight, Height, z - OpeningHalfWidth, z + OpeningHalfWidth, wall);
                from = z + OpeningHalfWidth;
            }

            Slab(room, $"{name}{doors.Length + 1}", x0, x1, 0f, Height, from, GreatNorthZ + Wall, wall);
            foreach (var (doorName, _, z, leaf) in doors)
            {
                BuildDoor(room, doorName, new Vector3((x0 + x1) / 2f, 0f, z), -side, leaf, door, frame);
            }
        }

        /// <summary>
        /// An opening at the wall's center plane with <c>CasingSouth</c>, <c>CasingNorth</c> and <c>CasingHead</c> around it on the room
        /// face. A closed placeholder (<paramref name="leaf"/>) adds <c>Leaf</c> with a collider and <c>Pull</c> on the room side 0.12 m
        /// from the leaf's north edge; a working-door opening adds <c>FarCasingSouth</c>, <c>FarCasingNorth</c> and <c>FarCasingHead</c>
        /// on the wall's far face instead. <paramref name="inward"/> is +1 when the room lies toward +x.
        /// </summary>
        private static void BuildDoor(Transform room, string name, Vector3 position, float inward, bool leaf, Material door, Material frame)
        {
            var root = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            root.transform.SetParent(room, false);
            root.transform.localPosition = position;

            BuildCasing(root.transform, string.Empty, inward, frame);
            if (!leaf)
            {
                BuildCasing(root.transform, "Far", -inward, frame);
                return;
            }

            var leafBox = PlaygroundBuilder.Box(root.transform, "Leaf", new Vector3(0f, OpeningHeight / 2f, 0f), new Vector3(LeafThickness, OpeningHeight, OpeningHalfWidth * 2f), door);
            PlaygroundBuilder.Shell(leafBox);

            var pullX = inward * ((LeafThickness / 2f) + (PullThickness / 2f));
            var pullSize = new Vector3(PullThickness, PullLength, PullThickness);
            PlaygroundBuilder.Part(PrimitiveType.Cube, "Pull", root.transform, new Vector3(pullX, PullHeight, OpeningHalfWidth - PullInset), pullSize, frame);
        }

        /// <summary>Three collider-less casing bars, <c>{prefix}CasingSouth</c>, <c>North</c> and <c>Head</c>, 0.02 m proud of the face toward <paramref name="facing"/>.</summary>
        private static void BuildCasing(Transform root, string prefix, float facing, Material frame)
        {
            var casingX = facing * ((Wall / 2f) + (CasingDepth / 2f));
            var sideZ = OpeningHalfWidth + (CasingWidth / 2f);
            var sideSize = new Vector3(CasingDepth, OpeningHeight, CasingWidth);
            PlaygroundBuilder.Part(PrimitiveType.Cube, prefix + "CasingSouth", root, new Vector3(casingX, OpeningHeight / 2f, -sideZ), sideSize, frame);
            PlaygroundBuilder.Part(PrimitiveType.Cube, prefix + "CasingNorth", root, new Vector3(casingX, OpeningHeight / 2f, sideZ), sideSize, frame);
            PlaygroundBuilder.Part(PrimitiveType.Cube, prefix + "CasingHead", root, new Vector3(casingX, OpeningHeight + (CasingWidth / 2f), 0f), new Vector3(CasingDepth, CasingWidth, CasingHalfWidth * 2f), frame);
        }

        private static Material Load(string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                throw new System.InvalidOperationException($"{path} is missing; rebuild the playground first.");
            }

            return material;
        }

        /// <summary>A wall box spanning the given bounds, with a collider, casting shadows.</summary>
        private static void Slab(Transform parent, string name, float x0, float x1, float y0, float y1, float z0, float z1, Material material)
        {
            var center = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f);
            var size = new Vector3(x1 - x0, y1 - y0, z1 - z0);
            PlaygroundBuilder.Shell(PlaygroundBuilder.Box(parent, name, center, size, material));
        }
    }
}
