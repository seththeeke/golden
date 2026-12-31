using System.Linq;
using Golden.Runtime.Architecture;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>
    /// Builds everything outside the house under the root <c>Exterior</c> (docs/specs/23-house-graybox.md rule 3.17): the ground,
    /// the front walk and the sixteen shrubs. Every piece holds <see cref="DecorAuthoring"/> with room <c>outside</c> and is built of
    /// collider-less primitives; the walk and the shrubs cast shadows and the ground receives them.
    /// </summary>
    internal static class HouseExterior
    {
        private const string RootName = "Exterior";
        private const string Outside = "outside";

        // Rule 3.17.2: the ground, its top at y -0.02.
        private const float GroundTop = -0.02f;
        private const float GroundSize = 120f;
        private const float GroundThickness = 0.1f;
        private const float GroundCenterZ = -3.5f;

        // Rule 3.17.3: the front walk, from the entry front wall's outer face (rule 3.2, rule 3.1.3) to z -20.7.
        private const float WalkHalfWidth = 1.2192f;
        private const float WalkThickness = 0.03f;
        private const float WalkNorthZ = -12.4968f - 0.2f;
        private const float WalkSouthZ = -20.7f;

        // Rule 3.17.4: the shrubs along the Great Room's front and beside the entry.
        private const float FrontRowZ = -10.1f;
        private const float FrontRowStartX = 3.0f;
        private const float FrontRowStep = 1.2f;
        private const int FrontRowCount = 7;
        private const float EntryShrubX = 2.9f;
        private const float EntryShrubZ = -12.2f;

        // Each shrub's main sphere and its smaller side spheres, kept within 0.6 m of its center along x and 0.45 m along z so the
        // shrubs clear the walls.
        private const float MainWidth = 1.0f;
        private const float MainDepth = 0.9f;
        private const float MainBaseHeight = 1.05f;
        private const float MainHeightStep = 0.06f;
        private const float SideBaseSize = 0.6f;
        private const float SideSizeStep = 0.05f;
        private const float SideOffsetX = 0.25f;
        private const float SideOffsetZ = 0.08f;

        /// <summary>Replaces the scene's root <c>Exterior</c> with every piece of rule 3.17.</summary>
        internal static void Build(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == RootName))
            {
                Object.DestroyImmediate(old);
            }

            var root = new GameObject(RootName) { layer = PlaygroundBuilder.EnvironmentLayer };
            SceneManager.MoveGameObjectToScene(root, scene);
            var exterior = root.transform;

            var ground = Piece(exterior, "Ground", DecorKind.GROUND, new Vector3(0f, GroundTop - (GroundThickness / 2f), GroundCenterZ));
            // The ground leaves a hole over the pool's basin (rule 3.26.2), so nothing shows through the water but the basin itself.
            var groundMaterial = EnsureMaterial("Ground", 0x6B8A4E);
            const float west = -GroundSize / 2f;
            const float east = GroundSize / 2f;
            const float south = GroundCenterZ - (GroundSize / 2f);
            const float north = GroundCenterZ + (GroundSize / 2f);
            // The hole runs 0.6 m past the basin on every side, under the deck, so no ground shows in the seam between the deck and the basin's walls.
            const float holeMargin = 0.6f;
            var basin = HousePool.Basin;
            var hole = (MinX: basin.MinX - holeMargin, MaxX: basin.MaxX + holeMargin, MinZ: basin.MinZ - holeMargin, MaxZ: basin.MaxZ + holeMargin);
            foreach (var (name, x0, x1, z0, z1) in new[]
            {
                ("Lawn", west, east, south, hole.MinZ),
                ("LawnNorth", west, east, hole.MaxZ, north),
                ("LawnWest", west, hole.MinX, hole.MinZ, hole.MaxZ),
                ("LawnEast", hole.MaxX, east, hole.MinZ, hole.MaxZ),
            })
            {
                var center = new Vector3((x0 + x1) / 2f, 0f, ((z0 + z1) / 2f) - GroundCenterZ);
                var groundPart = PlaygroundBuilder.Part(
                    PrimitiveType.Cube, name, ground, center, new Vector3(x1 - x0, GroundThickness, z1 - z0), groundMaterial);
                groundPart.shadowCastingMode = ShadowCastingMode.Off;
                groundPart.receiveShadows = true;
            }

            var walkLength = WalkNorthZ - WalkSouthZ;
            var walk = Piece(exterior, "FrontWalk", DecorKind.WALKWAY, new Vector3(0f, GroundTop, (WalkNorthZ + WalkSouthZ) / 2f));
            Shadowed(PlaygroundBuilder.Part(
                PrimitiveType.Cube, "Slab", walk, new Vector3(0f, WalkThickness / 2f, 0f),
                new Vector3(2f * WalkHalfWidth, WalkThickness, walkLength), EnsureMaterial("Concrete", 0xA8A49C)));

            var foliage = EnsureMaterial("Foliage", 0x3E6B34);
            var index = 0;
            foreach (var (side, sign) in new[] { ("West", -1f), ("East", 1f) })
            {
                for (var n = 0; n < FrontRowCount; n++)
                {
                    var x = sign * (FrontRowStartX + (n * FrontRowStep));
                    BuildShrub(exterior, $"Shrub{side}{n + 1}", new Vector3(x, 0f, FrontRowZ), index++, foliage);
                }
            }

            BuildShrub(exterior, "ShrubEntryWest", new Vector3(-EntryShrubX, 0f, EntryShrubZ), index++, foliage);
            BuildShrub(exterior, "ShrubEntryEast", new Vector3(EntryShrubX, 0f, EntryShrubZ), index, foliage);
        }

        /// <summary>
        /// Rule 3.17.4: a shrub of a main sphere and one or two smaller ones resting on the ground. Its sizes vary with
        /// <paramref name="index"/> so neighbours differ, the same on every rebuild.
        /// </summary>
        private static void BuildShrub(Transform exterior, string name, Vector3 position, int index, Material foliage)
        {
            var shrub = Piece(exterior, name, DecorKind.SHRUB, position);
            var height = MainBaseHeight + (MainHeightStep * (index % 4));
            Sphere(shrub, "Main", Vector3.zero, new Vector3(MainWidth, height, MainDepth), foliage);

            var flip = index % 2 == 0 ? 1f : -1f;
            var first = SideBaseSize + (SideSizeStep * (index % 3));
            Sphere(shrub, "SideA", new Vector3(-SideOffsetX * flip, 0f, SideOffsetZ * flip), Vector3.one * first, foliage);
            if (index % 2 == 0)
            {
                var second = SideBaseSize + (SideSizeStep * ((index + 1) % 3));
                Sphere(shrub, "SideB", new Vector3(SideOffsetX * flip, 0f, -SideOffsetZ * flip), Vector3.one * second, foliage);
            }
        }

        /// <summary>A sphere of <paramref name="size"/> whose bottom rests on the ground's top, offset along x and z by <paramref name="offset"/>.</summary>
        private static void Sphere(Transform shrub, string name, Vector3 offset, Vector3 size, Material foliage)
        {
            var center = new Vector3(offset.x, GroundTop + (size.y / 2f), offset.z);
            Shadowed(PlaygroundBuilder.Part(PrimitiveType.Sphere, name, shrub, center, size, foliage));
        }

        /// <summary>A collider-less piece root under <c>Exterior</c> holding <see cref="DecorAuthoring"/> of its kind and room <c>outside</c>.</summary>
        private static Transform Piece(Transform exterior, string name, DecorKind kind, Vector3 position)
        {
            var piece = new GameObject(name) { layer = exterior.gameObject.layer };
            piece.transform.SetParent(exterior, false);
            piece.transform.localPosition = position;
            var authoring = new SerializedObject(piece.AddComponent<DecorAuthoring>());
            authoring.FindProperty("kind").enumValueIndex = (int)kind;
            authoring.FindProperty("roomId").stringValue = Outside;
            authoring.ApplyModifiedPropertiesWithoutUndo();
            return piece.transform;
        }

        /// <summary>Rule 3.17: the walk and the shrubs cast shadows.</summary>
        private static void Shadowed(Renderer renderer) => renderer.shadowCastingMode = ShadowCastingMode.On;

        /// <summary>
        /// The material at <c>Assets/Art/Placeholder/&lt;name&gt;.mat</c>. An existing asset is loaded as it is; a missing one is
        /// created in <paramref name="rgb"/>.
        /// </summary>
        private static Material EnsureMaterial(string name, int rgb)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>($"{PlaygroundBuilder.ArtFolder}/{name}.mat");
            return existing != null ? existing : PlaygroundBuilder.LitMaterial(name, PlaygroundBuilder.Hex(rgb));
        }
    }
}
