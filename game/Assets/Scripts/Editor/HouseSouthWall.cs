using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Editor
{
    /// <summary>
    /// Builds the Great Room's south wall on each side of the entry opening, around its east high and low windows and its
    /// west high window (docs/specs/23-house-graybox.md rule 3.16).
    /// </summary>
    internal static class HouseSouthWall
    {
        private const float Wall = 0.2f;
        private const float Height = 6.096f;

        // Rule 3.2: the Great Room's interior half width and the entry opening's half width.
        private const float GreatHalfX = 10.668f;
        private const float EntryHalfX = 1.9812f;

        // Rule 3.16.1: the south wall's room face.
        private const float SouthFace = -9.144f;

        // Rules 3.16.2 and 3.16.3: the high windows from 10 to 19 ft, the east low window from 2 to 8 ft, at the north wall's x ranges.
        private const float HighSill = 3.048f;
        private const float HighHead = 5.7912f;
        private const float LowSill = 0.6096f;
        private const float LowHead = 2.4384f;
        private const float WindowOuter = 10.3632f;
        private const float WindowInner = 3.2004f;
        private const int Mullions = 3;

        // Rule 3.4.4: the frame bars and the glass.
        private const float FrameBar = 0.06f;
        private const float FrameDepth = 0.1f;
        private const float GlassThickness = 0.02f;

        /// <summary>
        /// Adds the south wall's pieces and windows to <paramref name="greatRoom"/>. <paramref name="greatRoom"/> sits at the origin,
        /// so local positions are world positions.
        /// </summary>
        internal static void Build(Transform greatRoom, Material wall)
        {
            var outerX = GreatHalfX + Wall;
            var outerZ = SouthFace - Wall;

            // Rule 3.16.3: the west half, solid below the high sill and above the high head, with a return and an inner pier.
            Slab(greatRoom, "WallSouthWestLower", -outerX, -EntryHalfX, 0f, HighSill, outerZ, SouthFace, wall);
            Slab(greatRoom, "WallSouthWestUpper", -outerX, -EntryHalfX, HighHead, Height, outerZ, SouthFace, wall);
            Slab(greatRoom, "WallSouthWestReturn", -outerX, -WindowOuter, HighSill, HighHead, outerZ, SouthFace, wall);
            Slab(greatRoom, "WallSouthWestInner", -WindowInner, -EntryHalfX, HighSill, HighHead, outerZ, SouthFace, wall);

            // Rule 3.16.2: the east half, below the low sill, between the low head and the high sill, above the high head, the return and the inner pier.
            Slab(greatRoom, "WallSouthEastBase", EntryHalfX, outerX, 0f, LowSill, outerZ, SouthFace, wall);
            Slab(greatRoom, "WallSouthEastBand", WindowInner, WindowOuter, LowHead, HighSill, outerZ, SouthFace, wall);
            Slab(greatRoom, "WallSouthEastUpper", EntryHalfX, outerX, HighHead, Height, outerZ, SouthFace, wall);
            Slab(greatRoom, "WallSouthEastReturn", WindowOuter, outerX, LowSill, HighHead, outerZ, SouthFace, wall);
            Slab(greatRoom, "WallSouthEastInner", EntryHalfX, WindowInner, LowSill, HighHead, outerZ, SouthFace, wall);

            var plane = SouthFace - (Wall / 2f);
            Window(greatRoom, "SouthWindowWest", -WindowOuter, -WindowInner, HighSill, HighHead, plane);
            Window(greatRoom, "SouthWindowEast", WindowInner, WindowOuter, HighSill, HighHead, plane);
            Window(greatRoom, "SouthLowWindowEast", WindowInner, WindowOuter, LowSill, LowHead, plane);
        }

        /// <summary>
        /// A window from <paramref name="x0"/> to <paramref name="x1"/> and <paramref name="sill"/> to <paramref name="head"/> on the wall
        /// plane at <paramref name="z"/>: a glass pane with no collider or shadow, and a frame of sill, head, two jambs and three
        /// mullions dividing it into four equal panes, casting shadows with no collider (rule 3.4.4).
        /// </summary>
        private static void Window(Transform parent, string name, float x0, float x1, float sill, float head, float z)
        {
            var window = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            window.transform.SetParent(parent, false);
            window.transform.localPosition = new Vector3((x0 + x1) / 2f, (sill + head) / 2f, z);
            var width = x1 - x0;
            var height = head - sill;
            var glass = PlaygroundBuilder.Part(PrimitiveType.Cube, "Glass", window.transform, Vector3.zero, new Vector3(width, height, GlassThickness), Placeholder("Glass"));
            PlaygroundBuilder.WindowStop(window.transform, width, height);
            glass.shadowCastingMode = ShadowCastingMode.Off;

            var frame = Placeholder("Frame");
            var half = FrameBar / 2f;
            Bar(window.transform, "Sill", new Vector3(0f, (-height / 2f) + half, 0f), new Vector3(width, FrameBar, FrameDepth), frame);
            Bar(window.transform, "Head", new Vector3(0f, (height / 2f) - half, 0f), new Vector3(width, FrameBar, FrameDepth), frame);
            Bar(window.transform, "JambWest", new Vector3((-width / 2f) + half, 0f, 0f), new Vector3(FrameBar, height, FrameDepth), frame);
            Bar(window.transform, "JambEast", new Vector3((width / 2f) - half, 0f, 0f), new Vector3(FrameBar, height, FrameDepth), frame);
            for (var i = 1; i <= Mullions; i++)
            {
                Bar(window.transform, $"Mullion{i}", new Vector3((-width / 2f) + (width * i / (Mullions + 1)), 0f, 0f), new Vector3(FrameBar, height, FrameDepth), frame);
            }
        }

        private static void Bar(Transform parent, string name, Vector3 center, Vector3 size, Material material) =>
            PlaygroundBuilder.Part(PrimitiveType.Cube, name, parent, center, size, material);

        /// <summary>A box with a collider on layer <c>Environment</c> spanning the given local bounds, casting shadows.</summary>
        private static void Slab(Transform parent, string name, float x0, float x1, float y0, float y1, float z0, float z1, Material material)
        {
            var center = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f);
            var size = new Vector3(x1 - x0, y1 - y0, z1 - z0);
            var box = PlaygroundBuilder.Box(parent, name, center, size, material);
            PlaygroundBuilder.Shell(box);
        }

        /// <summary>A playground material from <c>Assets/Art/Placeholder</c>, loaded as it is; throws when it is missing.</summary>
        private static Material Placeholder(string name)
        {
            var path = $"{PlaygroundBuilder.ArtFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                throw new System.InvalidOperationException($"{path} is missing; rebuild the playground first.");
            }

            return material;
        }
    }
}
