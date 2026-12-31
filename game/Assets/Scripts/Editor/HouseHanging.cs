using Golden.Runtime.Architecture;
using UnityEditor;
using UnityEngine;

namespace Golden.Editor
{
    /// <summary>
    /// Builds the house's chandeliers, fireplace tools and dog under the root <c>Decor</c> (docs/specs/23-house-graybox.md rules 3.14.5 to 3.14.8).
    /// Every piece is a root holding <see cref="DecorAuthoring"/>; its parts are collider-less primitives. The floor-standing pieces hold one
    /// <c>BoxCollider</c> on layer <c>Environment</c> around their parts.
    /// </summary>
    internal static class HouseHanging
    {
        private const string FramePath = PlaygroundBuilder.ArtFolder + "/Frame.mat";
        private const string EmissivePath = PlaygroundBuilder.ArtFolder + "/HouseEmissive.mat";
        private const string DogCoatPath = PlaygroundBuilder.ArtFolder + "/DogCoat.mat";

        // Rule 3.2: the ceiling height.
        private const float Ceiling = 6.096f;

        // Rule 3.14.5: the entry chandelier.
        private const float EntryChandelierZ = -10.8204f;
        private const float RodLength = 1.2f;
        private const float RodThickness = 0.03f;
        private const float LowerTierDiameter = 0.9f;
        private const float UpperTierDiameter = 0.6f;
        private const float ArmTop = -0.6f;
        private const float TierBar = 0.025f;
        private const int ArmCount = 8;

        // Rule 3.14.6: the ring chandeliers, mirrored about x 0.
        private const float RowZ = -0.6f;
        private const float DiningRingX = 7.0f;
        private const float CornerRingX = 7.8f;
        private const float CornerRingZ = -7.0f;
        private const float RingDrop = 2.4f;
        private const float RingDiameter = 3.6f;
        private const float RingBar = 0.04f;
        private const float CableThickness = 0.01f;
        private const int CableCount = 3;
        private const int BulbCount = 24;
        private const float BulbDiameter = 0.07f;
        private const float LightRange = 10f;
        private const float LightIntensity = 4f;

        /// <summary>The segments that approximate each entry chandelier tier.</summary>
        private const int TierSegments = 16;

        /// <summary>The segments that approximate each ring chandelier's 3.6 m ring, each about 0.24 m long.</summary>
        private const int RingSegments = 48;

        // Rule 3.14.7: the fireplace tools' stand, 0.3 by 0.8 by 0.3 m.
        private const float ToolsX = 2.95f;
        private const float ToolsZ = 4.6f;
        private const float StandWidth = 0.3f;
        private const float StandHeight = 0.8f;
        private const float PlateThickness = 0.02f;
        private const float PostThickness = 0.03f;
        private const float TopBarLength = 0.26f;
        private const float TopBarThickness = 0.02f;
        private const int ToolCount = 3;
        private const float ToolSpacing = 0.09f;
        private const float ToolDepthOffset = 0.025f;
        private const float ShaftThickness = 0.015f;
        private const float ShaftLength = 0.55f;
        private const float HeadWidth = 0.05f;
        private const float HeadHeight = 0.07f;

        /// <summary>The stand's front (local +z) faces south into the room.</summary>
        private const float ToolsYaw = 180f;

        // Rule 3.14.8: the dog, about 1.26 m long and 0.91 m high, its local +z toward (1, 0, -1).
        private const float DogX = -2.8f;
        private const float DogZ = -8.2f;
        private const float DogYaw = 135f;

        /// <summary>The dog's size against its first 0.9 by 0.65 m graybox; the golden retriever model scales by it too (docs/specs/26-house-art.md section 4.10).</summary>
        internal const float DogScale = 1.4f;

        /// <summary>Adds rule 3.14.5 to 3.14.8's pieces under <paramref name="decor"/>.</summary>
        internal static void Build(Transform decor)
        {
            var frame = Load(FramePath);
            var emissive = Load(EmissivePath);
            var coat = AssetDatabase.LoadAssetAtPath<Material>(DogCoatPath);
            if (coat == null)
            {
                coat = PlaygroundBuilder.LitMaterial("DogCoat", PlaygroundBuilder.Hex(0xC8914A));
            }

            EntryChandelier(decor, frame);

            // In rule 3.14.6's order: the living room, the dining table and its twin, the pantry and bin corner and its twin.
            var rings = new[]
            {
                new Vector2(0f, RowZ),
                new Vector2(-DiningRingX, RowZ),
                new Vector2(DiningRingX, RowZ),
                new Vector2(-CornerRingX, CornerRingZ),
                new Vector2(CornerRingX, CornerRingZ),
            };
            for (var i = 0; i < rings.Length; i++)
            {
                RingChandelier(decor, $"RingChandelier{i + 1}", new Vector3(rings[i].x, Ceiling, rings[i].y), frame, emissive);
            }

            FireplaceTools(decor, frame);
            Dog(decor, coat);
        }

        /// <summary>Rule 3.14.5: a rod from the ceiling, eight arms sloping out to the lower tier, and the upper tier resting on the arms.</summary>
        private static void EntryChandelier(Transform decor, Material frame)
        {
            var root = Piece(decor, "EntryChandelier", DecorKind.CHANDELIER, HouseBuilder.EntryRoom, new Vector3(0f, Ceiling, EntryChandelierZ), 0f).transform;
            Bar(root, "Rod", Vector3.zero, new Vector3(0f, -RodLength, 0f), RodThickness, frame);
            var lowerRadius = LowerTierDiameter / 2f;
            var upperRadius = UpperTierDiameter / 2f;

            // The upper tier sits where the arms pass its radius.
            var upperY = ArmTop + ((-RodLength - ArmTop) * (upperRadius / lowerRadius));
            Ring(root, "LowerTier", new Vector3(0f, -RodLength, 0f), lowerRadius, TierBar, TierSegments, frame);
            Ring(root, "UpperTier", new Vector3(0f, upperY, 0f), upperRadius, TierBar, TierSegments, frame);
            for (var i = 0; i < ArmCount; i++)
            {
                var angle = 2f * Mathf.PI * i / ArmCount;
                var tip = new Vector3(lowerRadius * Mathf.Cos(angle), -RodLength, lowerRadius * Mathf.Sin(angle));
                Bar(root, $"Arm{i + 1}", new Vector3(0f, ArmTop, 0f), tip, TierBar, frame);
            }
        }

        /// <summary>Rule 3.14.6: a ring hung by three cables, 24 glowing bulbs under it and one point light at its center.</summary>
        private static void RingChandelier(Transform decor, string name, Vector3 position, Material frame, Material emissive)
        {
            var root = Piece(decor, name, DecorKind.RING_CHANDELIER, HouseBuilder.GreatRoom, position, 0f).transform;
            var radius = RingDiameter / 2f;
            var center = new Vector3(0f, -RingDrop, 0f);
            Ring(root, "Ring", center, radius, RingBar, RingSegments, frame);
            for (var i = 0; i < CableCount; i++)
            {
                var angle = (Mathf.PI / 2f) + (2f * Mathf.PI * i / CableCount);
                var foot = new Vector3(radius * Mathf.Cos(angle), -RingDrop, radius * Mathf.Sin(angle));
                Bar(root, $"Cable{i + 1}", foot, new Vector3(foot.x, 0f, foot.z), CableThickness, frame);
            }

            for (var i = 0; i < BulbCount; i++)
            {
                var angle = (2f * Mathf.PI * i / BulbCount) + (Mathf.PI / BulbCount);
                var spot = center + new Vector3(radius * Mathf.Cos(angle), -(RingBar / 2f) - (BulbDiameter / 2f), radius * Mathf.Sin(angle));
                PlaygroundBuilder.Glow(PlaygroundBuilder.Part(PrimitiveType.Sphere, $"Bulb{i + 1:00}", root, spot, Vector3.one * BulbDiameter, emissive));
            }

            PlaygroundBuilder.AddLight(root, center, LightType.Point, LightRange, LightIntensity, LightShadows.None);
        }

        /// <summary>Rule 3.14.7: a base plate, a post, a top bar and three tools hanging in front of it.</summary>
        private static void FireplaceTools(Transform decor, Material frame)
        {
            var root = Piece(decor, "FireplaceTools", DecorKind.FIREPLACE_TOOLS, HouseBuilder.GreatRoom, new Vector3(ToolsX, 0f, ToolsZ), ToolsYaw);
            var parent = root.transform;
            PlaygroundBuilder.Part(PrimitiveType.Cube, "BasePlate", parent, new Vector3(0f, PlateThickness / 2f, 0f), new Vector3(StandWidth, PlateThickness, StandWidth), frame);
            var barY = StandHeight - (TopBarThickness / 2f);
            var postHeight = StandHeight - TopBarThickness - PlateThickness;
            PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Post", parent, new Vector3(0f, PlateThickness + (postHeight / 2f), 0f), new Vector3(PostThickness, postHeight / 2f, PostThickness), frame);
            PlaygroundBuilder.Part(PrimitiveType.Cube, "TopBar", parent, new Vector3(0f, barY, 0f), new Vector3(TopBarLength, TopBarThickness, TopBarThickness), frame);
            var shaftTop = StandHeight - TopBarThickness;
            for (var i = 0; i < ToolCount; i++)
            {
                var x = (i - ((ToolCount - 1) / 2f)) * ToolSpacing;
                PlaygroundBuilder.Part(PrimitiveType.Cube, $"Tool{i + 1}Shaft", parent, new Vector3(x, shaftTop - (ShaftLength / 2f), ToolDepthOffset), new Vector3(ShaftThickness, ShaftLength, ShaftThickness), frame);
                PlaygroundBuilder.Part(PrimitiveType.Cube, $"Tool{i + 1}Head", parent, new Vector3(x, shaftTop - ShaftLength - (HeadHeight / 2f), ToolDepthOffset), new Vector3(HeadWidth, HeadHeight, ShaftThickness), frame);
            }

            Enclose(root);
        }

        /// <summary>Rule 3.14.8: body, head, snout, ears, four legs and a raised tail; local +z is the dog's nose.</summary>
        private static void Dog(Transform decor, Material coat)
        {
            var root = Piece(decor, "Dog", DecorKind.DOG, HouseBuilder.GreatRoom, new Vector3(DogX, 0f, DogZ), DogYaw);
            var parent = root.transform;
            foreach (var (name, x, z) in new[] { ("LegFrontLeft", -0.1f, 0.22f), ("LegFrontRight", 0.1f, 0.22f), ("LegBackLeft", -0.1f, -0.22f), ("LegBackRight", 0.1f, -0.22f) })
            {
                PlaygroundBuilder.Part(PrimitiveType.Cube, name, parent, new Vector3(x * DogScale, 0.15f * DogScale, z * DogScale), new Vector3(0.08f * DogScale, 0.3f * DogScale, 0.08f * DogScale), coat);
            }

            PlaygroundBuilder.Part(PrimitiveType.Cube, "Body", parent, new Vector3(0f, 0.42f * DogScale, -0.02f * DogScale), new Vector3(0.26f * DogScale, 0.24f * DogScale, 0.6f * DogScale), coat);
            PlaygroundBuilder.Part(PrimitiveType.Cube, "Head", parent, new Vector3(0f, 0.53f * DogScale, 0.3f * DogScale), new Vector3(0.2f * DogScale, 0.2f * DogScale, 0.2f * DogScale), coat);
            PlaygroundBuilder.Part(PrimitiveType.Cube, "Snout", parent, new Vector3(0f, 0.49f * DogScale, 0.4f * DogScale), new Vector3(0.1f * DogScale, 0.08f * DogScale, 0.1f * DogScale), coat);
            PlaygroundBuilder.Part(PrimitiveType.Cube, "EarLeft", parent, new Vector3(-0.07f * DogScale, 0.615f * DogScale, 0.26f * DogScale), new Vector3(0.05f * DogScale, 0.07f * DogScale, 0.05f * DogScale), coat);
            PlaygroundBuilder.Part(PrimitiveType.Cube, "EarRight", parent, new Vector3(0.07f * DogScale, 0.615f * DogScale, 0.26f * DogScale), new Vector3(0.05f * DogScale, 0.07f * DogScale, 0.05f * DogScale), coat);
            var tail = PlaygroundBuilder.Part(PrimitiveType.Cube, "Tail", parent, new Vector3(0f, 0.5f * DogScale, -0.36f * DogScale), new Vector3(0.04f * DogScale, 0.04f * DogScale, 0.2f * DogScale), coat);
            tail.transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
            Enclose(root);
        }

        /// <summary>A piece root under <paramref name="decor"/> on layer <c>Environment</c>, holding <see cref="DecorAuthoring"/>.</summary>
        private static GameObject Piece(Transform decor, string name, DecorKind kind, string roomId, Vector3 position, float yaw)
        {
            var piece = new GameObject(name) { layer = PlaygroundBuilder.EnvironmentLayer };
            piece.transform.SetParent(decor, false);
            piece.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var authoring = new SerializedObject(piece.AddComponent<DecorAuthoring>());
            authoring.FindProperty("kind").enumValueIndex = (int)kind;
            authoring.FindProperty("roomId").stringValue = roomId;
            authoring.ApplyModifiedPropertiesWithoutUndo();
            return piece;
        }

        /// <summary>A collider-less square bar from <paramref name="from"/> to <paramref name="to"/> in the parent's space.</summary>
        private static Renderer Bar(Transform parent, string name, Vector3 from, Vector3 to, float thickness, Material material)
        {
            var delta = to - from;
            var bar = PlaygroundBuilder.Part(PrimitiveType.Cube, name, parent, (from + to) / 2f, new Vector3(thickness, thickness, delta.magnitude), material);
            bar.transform.localRotation = Quaternion.FromToRotation(Vector3.forward, delta);
            return bar;
        }

        /// <summary>A horizontal ring of <paramref name="segments"/> bars around <paramref name="center"/>, each lengthened by its thickness so the joints close.</summary>
        private static void Ring(Transform parent, string name, Vector3 center, float radius, float thickness, int segments, Material material)
        {
            for (var i = 0; i < segments; i++)
            {
                var a0 = 2f * Mathf.PI * i / segments;
                var a1 = 2f * Mathf.PI * (i + 1) / segments;
                var from = center + new Vector3(radius * Mathf.Cos(a0), 0f, radius * Mathf.Sin(a0));
                var to = center + new Vector3(radius * Mathf.Cos(a1), 0f, radius * Mathf.Sin(a1));
                var segment = Bar(parent, $"{name}{i + 1:00}", from, to, thickness, material);
                segment.transform.localScale += Vector3.forward * thickness;
            }
        }

        /// <summary>Adds one <c>BoxCollider</c> to <paramref name="piece"/>, in its local space, around every part's mesh.</summary>
        private static void Enclose(GameObject piece)
        {
            var root = piece.transform;
            var bounds = new Bounds();
            var first = true;
            foreach (var filter in piece.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh.bounds;
                for (var i = 0; i < 8; i++)
                {
                    var sign = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
                    var corner = root.InverseTransformPoint(filter.transform.TransformPoint(mesh.center + Vector3.Scale(mesh.extents, sign)));
                    if (first)
                    {
                        bounds = new Bounds(corner, Vector3.zero);
                        first = false;
                    }
                    else
                    {
                        bounds.Encapsulate(corner);
                    }
                }
            }

            var collider = piece.AddComponent<BoxCollider>();
            collider.center = bounds.center;
            collider.size = bounds.size;
        }

        /// <summary>A material that must already exist; the house never rewrites it.</summary>
        private static Material Load(string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                throw new System.InvalidOperationException($"{path} is missing; rebuild the playground and the house's materials first.");
            }

            return material;
        }
    }
}
