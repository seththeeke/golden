using System.Collections.Generic;
using UnityEngine;

namespace Golden.Presentation.Equipment
{
    /// <summary>Builds the Mjolnir viewmodel from primitives (docs/specs/05-collection-and-equipment.md rule 3.6.9): a short leather-wrapped grip with a squared pommel and a wrist strap loop, and a large octagonal head with stepped, bevelled strike faces and knotwork-style bands. An original design.</summary>
    internal static class MjolnirModel
    {
        /// <summary>The root's name under <c>Model</c>.</summary>
        internal const string RootName = "Mjolnir";

        /// <summary>The root's resting pitch: the head leans forward.</summary>
        internal const float RestPitchDegrees = 15f;

        private const float HeadHeight = 0.14f;
        private const float HeadLength = 0.18f;
        private const float HeadWidth = 0.11f;
        private const float HeadFlat = 0.07f;
        private const float HeadCorner = 0.035f;
        private const float BandOffset = 0.055f;
        private const float FaceOffset = 0.096f;
        private const float SideFace = 0.057f;

        /// <summary>The hammer under <paramref name="parent"/>; every renderer is appended to <paramref name="renderers"/>, and <paramref name="tip"/> is the front strike face's center.</summary>
        internal static Transform Build(Transform parent, Material? head, Material? grip, Material? bands, List<Renderer> renderers, out Transform tip)
        {
            var root = PrimitiveFactory.Empty(RootName, parent, new Vector3(0f, 0f, 0.06f));
            root.localRotation = Quaternion.Euler(RestPitchDegrees, 0f, 0f);

            // The grip, 0.14 m long, wrapped in five leather turns that lean alternately, like a spiral wrap.
            Part(root, "Grip", PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), Vector3.zero, new Vector3(0.026f, 0.07f, 0.026f), grip, renderers);
            for (var i = 0; i < 5; i++)
            {
                var lean = i % 2 == 0 ? 8f : -8f;
                Part(root, $"Wrap{i + 1}", PrimitiveType.Cylinder, new Vector3(0f, -0.04f + (0.025f * i), 0f), new Vector3(0f, 0f, lean), new Vector3(0.031f, 0.004f, 0.031f), grip, renderers);
            }

            Part(root, "Collar", PrimitiveType.Cylinder, new Vector3(0f, 0.093f, 0f), Vector3.zero, new Vector3(0.034f, 0.006f, 0.034f), bands, renderers);
            Part(root, "Pommel", PrimitiveType.Cube, new Vector3(0f, -0.06f, 0f), new Vector3(0f, 45f, 0f), new Vector3(0.036f, 0.02f, 0.036f), bands, renderers);
            Part(root, "PommelCap", PrimitiveType.Cube, new Vector3(0f, -0.073f, 0f), new Vector3(0f, 45f, 0f), new Vector3(0.024f, 0.008f, 0.024f), bands, renderers);

            // The wrist strap: a leather loop hanging from the pommel.
            Part(root, "StrapLeft", PrimitiveType.Cube, new Vector3(-0.011f, -0.105f, 0f), new Vector3(0f, 0f, -18f), new Vector3(0.006f, 0.06f, 0.004f), grip, renderers);
            Part(root, "StrapRight", PrimitiveType.Cube, new Vector3(0.011f, -0.105f, 0f), new Vector3(0f, 0f, 18f), new Vector3(0.006f, 0.06f, 0.004f), grip, renderers);
            Part(root, "StrapBottom", PrimitiveType.Cube, new Vector3(0f, -0.133f, 0f), Vector3.zero, new Vector3(0.044f, 0.006f, 0.004f), grip, renderers);

            // The head: an octagonal block 0.11 m across and 0.18 m long, its long edges chamfered by four bars turned 45 degrees.
            var block = PrimitiveFactory.Empty("Head", root, new Vector3(0f, HeadHeight, 0f));
            Part(block, "Core", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(HeadWidth, HeadFlat, HeadLength), head, renderers);
            Part(block, "CoreTall", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(HeadFlat, HeadWidth, HeadLength), head, renderers);
            var chamfer = ((HeadWidth / 2f) - HeadCorner) * Mathf.Sqrt(2f);
            for (var i = 0; i < 4; i++)
            {
                var corner = Corner(i, HeadCorner);
                Part(block, $"Edge{i}", PrimitiveType.Cube, new Vector3(corner.x, corner.y, 0f), new Vector3(0f, 0f, 45f), new Vector3(chamfer, chamfer, HeadLength), head, renderers);
            }

            // Stepped strike faces: a square plate and a diamond plate over each end read as a bevel.
            foreach (var (name, sign) in Ends())
            {
                Part(block, $"Face{name}", PrimitiveType.Cube, new Vector3(0f, 0f, sign * FaceOffset), Vector3.zero, new Vector3(0.08f, 0.08f, 0.012f), head, renderers);
                Part(block, $"Face{name}Bevel", PrimitiveType.Cube, new Vector3(0f, 0f, sign * (FaceOffset - 0.002f)), new Vector3(0f, 0f, 45f), new Vector3(0.075f, 0.075f, 0.008f), head, renderers);
                Band(block, name, sign * BandOffset, bands, renderers);
            }

            // A knot panel on each side face: a diamond crossed by two strands, with a dark eye at its center.
            foreach (var (name, sign) in Sides())
            {
                Part(block, $"Knot{name}", PrimitiveType.Cube, new Vector3(sign * SideFace, 0f, 0f), new Vector3(45f, 0f, 0f), new Vector3(0.004f, 0.034f, 0.034f), bands, renderers);
                Part(block, $"Knot{name}StrandA", PrimitiveType.Cube, new Vector3(sign * (SideFace + 0.002f), 0f, 0f), new Vector3(30f, 0f, 0f), new Vector3(0.005f, 0.006f, 0.05f), bands, renderers);
                Part(block, $"Knot{name}StrandB", PrimitiveType.Cube, new Vector3(sign * (SideFace + 0.002f), 0f, 0f), new Vector3(-30f, 0f, 0f), new Vector3(0.005f, 0.006f, 0.05f), bands, renderers);
                Part(block, $"Knot{name}Eye", PrimitiveType.Cube, new Vector3(sign * (SideFace + 0.003f), 0f, 0f), new Vector3(45f, 0f, 0f), new Vector3(0.006f, 0.014f, 0.014f), head, renderers);
            }

            tip = PrimitiveFactory.Empty("ModelTip", block, new Vector3(0f, 0f, FaceOffset + 0.008f));
            return root;
        }

        /// <summary>A raised octagonal ring around the head at <paramref name="z"/>, with interlaced strands crossing it on both side faces.</summary>
        private static void Band(Transform block, string name, float z, Material? bands, List<Renderer> renderers)
        {
            Part(block, $"Band{name}Wide", PrimitiveType.Cube, new Vector3(0f, 0f, z), Vector3.zero, new Vector3(0.116f, 0.074f, 0.014f), bands, renderers);
            Part(block, $"Band{name}Tall", PrimitiveType.Cube, new Vector3(0f, 0f, z), Vector3.zero, new Vector3(0.074f, 0.116f, 0.014f), bands, renderers);
            for (var i = 0; i < 4; i++)
            {
                var corner = Corner(i, 0.037f);
                Part(block, $"Band{name}Corner{i}", PrimitiveType.Cube, new Vector3(corner.x, corner.y, z), new Vector3(0f, 0f, 45f), new Vector3(0.03f, 0.03f, 0.014f), bands, renderers);
            }

            foreach (var (side, sign) in Sides())
            {
                Part(block, $"Band{name}{side}Over", PrimitiveType.Cube, new Vector3(sign * 0.06f, 0f, z), new Vector3(40f, 0f, 0f), new Vector3(0.004f, 0.005f, 0.03f), bands, renderers);
                Part(block, $"Band{name}{side}Under", PrimitiveType.Cube, new Vector3(sign * 0.06f, 0f, z), new Vector3(-40f, 0f, 0f), new Vector3(0.004f, 0.005f, 0.03f), bands, renderers);
            }
        }

        /// <summary>Corner <paramref name="index"/> (0 to 3) of a square with half-side <paramref name="offset"/>.</summary>
        private static Vector2 Corner(int index, float offset) =>
            new Vector2((index & 1) == 0 ? offset : -offset, (index & 2) == 0 ? offset : -offset);

        private static (string Name, float Sign)[] Ends() => new[] { ("Front", 1f), ("Back", -1f) };

        private static (string Name, float Sign)[] Sides() => new[] { ("Right", 1f), ("Left", -1f) };

        private static void Part(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 rotation, Vector3 scale, Material? material, List<Renderer> renderers)
        {
            var part = PrimitiveFactory.Create(type, name, parent, material, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(rotation);
            part.transform.localScale = scale;
            renderers.Add(part);
        }
    }
}
