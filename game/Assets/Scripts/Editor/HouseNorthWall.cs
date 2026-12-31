using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Editor
{
    /// <summary>
    /// Builds the Great Room's north wall around its two high and two low windows, and the stone fireplace under
    /// <c>GreatRoom/Fireplace</c> against the wall's solid center (docs/specs/23-house-graybox.md rule 3.4).
    /// </summary>
    internal static class HouseNorthWall
    {
        private const float Wall = 0.2f;
        private const float Height = 6.096f;

        // Rule 3.2: the Great Room's interior half width.
        private const float GreatHalfX = 10.668f;

        // Rule 3.4.1: the north wall's room face.
        private const float NorthFace = 5.4864f;

        // Rules 3.4.2 and 3.4.3: the high windows from 10 to 19 ft, the low windows from 2 to 8 ft, at the same x ranges.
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

        // Rule 3.4.6.1: the base, its firebox opening and the firebox 0.4 m behind the base's face.
        private const float BaseHalfWidth = 2.3774f;
        private const float BaseHeight = 2.4384f;
        private const float BaseFace = 4.8768f;
        private const float OpeningHalfWidth = 0.9906f;
        private const float OpeningHeight = 1.0668f;
        private const float FireboxDepth = 0.4f;
        private const float FireboxFloorThickness = 0.02f;

        // Rule 3.4.6.2: the mantel shelf.
        private const float MantelHalfWidth = 2.5298f;
        private const float MantelThickness = 0.0762f;
        private const float MantelDepth = 0.7f;

        // Rule 3.4.6.3: the chimney, from the base's top to the ceiling.
        private const float ChimneyHalfWidth = 1.1887f;
        private const float ChimneyFace = 5.08f;

        // Rule 3.4.6.4: the tile hearth on the floor in front of the base.
        private const float HearthHalfWidth = 2.7737f;
        private const float HearthSouth = 3.6576f;
        private const float HearthThickness = 0.02f;

        /// <summary>
        /// Adds the north wall's pieces and windows to <paramref name="greatRoom"/> and the fireplace under
        /// <c>greatRoom/Fireplace</c>. <paramref name="greatRoom"/> sits at the origin, so local positions are world positions.
        /// </summary>
        internal static void Build(Transform greatRoom, Material wall)
        {
            var outerX = GreatHalfX + Wall;
            var outerZ = NorthFace + Wall;

            // Rule 3.4.5: below the low sills, between the low heads and the high sills, above the high heads, the returns and the center.
            Slab(greatRoom, "WallNorthBase", -outerX, outerX, 0f, LowSill, NorthFace, outerZ, wall);
            Slab(greatRoom, "WallNorthBand", -WindowOuter, WindowOuter, LowHead, HighSill, NorthFace, outerZ, wall);
            Slab(greatRoom, "WallNorthUpper", -outerX, outerX, HighHead, Height, NorthFace, outerZ, wall);
            Slab(greatRoom, "WallNorthReturnWest", -outerX, -WindowOuter, LowSill, HighHead, NorthFace, outerZ, wall);
            Slab(greatRoom, "WallNorthReturnEast", WindowOuter, outerX, LowSill, HighHead, NorthFace, outerZ, wall);
            Slab(greatRoom, "WallNorthCenter", -WindowInner, WindowInner, LowSill, HighHead, NorthFace, outerZ, wall);

            var plane = NorthFace + (Wall / 2f);
            Window(greatRoom, "NorthWindowWest", -WindowOuter, -WindowInner, HighSill, HighHead, plane);
            Window(greatRoom, "NorthWindowEast", WindowInner, WindowOuter, HighSill, HighHead, plane);
            Window(greatRoom, "NorthLowWindowWest", -WindowOuter, -WindowInner, LowSill, LowHead, plane);
            Window(greatRoom, "NorthLowWindowEast", WindowInner, WindowOuter, LowSill, LowHead, plane);

            BuildFireplace(greatRoom);
        }

        /// <summary>The base around the firebox opening, the firebox, the mantel, the chimney and the hearth (rule 3.4.6).</summary>
        private static void BuildFireplace(Transform greatRoom)
        {
            var fireplace = new GameObject("Fireplace") { layer = PlaygroundBuilder.EnvironmentLayer }.transform;
            fireplace.SetParent(greatRoom, false);
            var stone = FireplaceMaterial("Stone", 0x9E9A94);
            var soot = FireplaceMaterial("Soot", 0x1E1A18);
            var tile = FireplaceMaterial("Tile", 0xBFB8AE);

            Slab(fireplace, "BaseWest", -BaseHalfWidth, -OpeningHalfWidth, 0f, BaseHeight, BaseFace, NorthFace, stone);
            Slab(fireplace, "BaseEast", OpeningHalfWidth, BaseHalfWidth, 0f, BaseHeight, BaseFace, NorthFace, stone);
            Slab(fireplace, "BaseLintel", -OpeningHalfWidth, OpeningHalfWidth, OpeningHeight, BaseHeight, BaseFace, NorthFace, stone);

            // The firebox's back closes the opening 0.4 m behind the face; its floor is a collider-less soot slab in front of the back.
            var back = BaseFace + FireboxDepth;
            var firebox = Slab(fireplace, "Firebox", -OpeningHalfWidth, OpeningHalfWidth, 0f, OpeningHeight, back, NorthFace, soot);
            var scale = firebox.transform.localScale;
            var center = firebox.transform.localPosition;
            var floorCenter = new Vector3(0f, FireboxFloorThickness / 2f, (BaseFace + back) / 2f) - center;
            PlaygroundBuilder.Part(
                PrimitiveType.Cube,
                "Floor",
                firebox.transform,
                new Vector3(floorCenter.x / scale.x, floorCenter.y / scale.y, floorCenter.z / scale.z),
                new Vector3(1f, FireboxFloorThickness / scale.y, FireboxDepth / scale.z),
                soot);

            Slab(fireplace, "Mantel", -MantelHalfWidth, MantelHalfWidth, BaseHeight, BaseHeight + MantelThickness, NorthFace - MantelDepth, NorthFace, stone);
            Slab(fireplace, "Chimney", -ChimneyHalfWidth, ChimneyHalfWidth, BaseHeight, Height, ChimneyFace, NorthFace, stone);

            var hearthCenter = new Vector3(0f, HearthThickness / 2f, (HearthSouth + BaseFace) / 2f);
            var hearthSize = new Vector3(HearthHalfWidth * 2f, HearthThickness, BaseFace - HearthSouth);
            PlaygroundBuilder.Part(PrimitiveType.Cube, "Hearth", fireplace, hearthCenter, hearthSize, tile);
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
        private static GameObject Slab(Transform parent, string name, float x0, float x1, float y0, float y1, float z0, float z1, Material material)
        {
            var center = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f);
            var size = new Vector3(x1 - x0, y1 - y0, z1 - z0);
            var box = PlaygroundBuilder.Box(parent, name, center, size, material);
            PlaygroundBuilder.Shell(box);
            return box;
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

        /// <summary>The fireplace material <paramref name="name"/>, created with <paramref name="rgb"/> only when its asset is missing.</summary>
        private static Material FireplaceMaterial(string name, int rgb)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/{name}.mat");
            return existing != null ? existing : PlaygroundBuilder.LitMaterial(name, PlaygroundBuilder.Hex(rgb));
        }
    }
}
