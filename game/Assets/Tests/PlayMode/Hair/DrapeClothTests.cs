using System.Linq;
using Golden.Presentation.Hair;
using NUnit.Framework;
using UnityEngine;

namespace Golden.Runtime.Tests.Hair
{
    /// <summary>docs/specs/14-furniture.md section 8: the cloth drape settled once and covered in tufts.</summary>
    public sealed class DrapeClothTests
    {
        private const float TopY = 0.425f;

        private static readonly Vector2 TopSize = new Vector2(1.2f, 0.6f);

        private static DrapeBox[] Table => new[] { new DrapeBox(new Vector3(0f, 0.4f, 0f), new Vector3(0.6f, 0.025f, 0.3f), Quaternion.identity) };

        private static Vector3[] Settle(out int columns, out int rows) => Settle(Table, out columns, out rows, out _);

        private static Vector3[] Settle(DrapeBox[] obstacles, out int columns, out int rows, out bool[] live) =>
            DrapeCloth.Settle(new Vector3(0f, TopY, 0f), TopSize, Quaternion.identity, obstacles, out columns, out rows, out live);

        [Test]
        public void ASheetOverALoneTableRestsOnTopAndHangsOverEverySide()
        {
            var sheet = Settle(out var columns, out var rows);
            Assert.AreEqual(Mathf.CeilToInt((1.2f + 0.5f) / DrapeCloth.Spacing) + 1, columns);
            Assert.AreEqual(Mathf.CeilToInt((0.6f + 0.5f) / DrapeCloth.Spacing) + 1, rows);

            var middle = sheet[((rows / 2) * columns) + (columns / 2)];
            Assert.AreEqual(TopY + 0.01f, middle.y, 0.02f, "the middle does not rest on the top");

            var edges = new[]
            {
                sheet[(rows / 2) * columns],
                sheet[((rows / 2) * columns) + columns - 1],
                sheet[columns / 2],
                sheet[((rows - 1) * columns) + (columns / 2)],
            };
            foreach (var edge in edges)
            {
                Assert.LessOrEqual(edge.y, TopY - 0.15f, $"the edge at {edge} does not hang over the side");
            }
        }

        [Test]
        public void NoParticleEndsInsideAnObstacle()
        {
            var sheet = Settle(out _, out _);
            var box = Table[0];
            foreach (var p in sheet)
            {
                var local = p - box.Center;
                var inside = Mathf.Abs(local.x) < box.HalfSize.x - 0.001f && Mathf.Abs(local.y) < box.HalfSize.y - 0.001f && Mathf.Abs(local.z) < box.HalfSize.z - 0.001f;
                Assert.IsFalse(inside, $"{p} is inside the table top");
                Assert.GreaterOrEqual(p.y, 0f, $"{p} is below the floor");
            }
        }

        [Test]
        public void AnObstacleRisingMoreThanTheLimitCutsAHoleAndTheSheetStartsAboveTheRest()
        {
            var lamp = new DrapeBox(new Vector3(0f, TopY + 0.25f, 0f), new Vector3(0.06f, 0.25f, 0.06f), Quaternion.identity);
            var block = new DrapeBox(new Vector3(0.4f, TopY + 0.2f, 0f), new Vector3(0.1f, 0.2f, 0.1f), Quaternion.identity);
            var sheet = Settle(new[] { Table[0], lamp, block }, out var columns, out var rows, out var live);
            Assert.IsFalse(live[((rows / 2) * columns) + (columns / 2)], "the lamp did not cut the sheet");
            var onBlock = sheet[((rows / 2) * columns) + (columns / 2) + Mathf.RoundToInt(0.4f / ((1.2f + 0.5f) / (columns - 1)))];
            Assert.AreEqual(TopY + 0.4f + 0.02f, onBlock.y, 0.02f, $"the sheet does not rest on the shorter block: {onBlock}");
        }

        [Test]
        public void TwoSettlesGiveTheSameSheet()
        {
            var first = Settle(out _, out _);
            var second = Settle(out _, out _);
            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void TheFurHas160ClumpsPerSquareMeterOfTwentyFourVerticesAndFortyEightIndices()
        {
            var sheet = Settle(Table, out var columns, out var rows, out var live);
            Assert.IsTrue(live.All(alive => alive), "a lone table cut the sheet");
            var area = 0f;
            for (var r = 0; r + 1 < rows; r++)
            {
                for (var c = 0; c + 1 < columns; c++)
                {
                    var i = (r * columns) + c;
                    area += Vector3.Cross(sheet[i + 1] - sheet[i], sheet[i + columns] - sheet[i]).magnitude / 2f;
                    area += Vector3.Cross(sheet[i + columns + 1] - sheet[i + 1], sheet[i + columns] - sheet[i + 1]).magnitude / 2f;
                }
            }

            var mesh = DrapeFur.Build(sheet, live, columns, rows, "pg-drape-table", out var tufts);
            Assert.AreEqual(Mathf.FloorToInt(DrapeFur.Density * area), tufts, 2);
            Assert.AreEqual(tufts * DrapeFur.VerticesPerTuft, mesh.vertexCount);
            Assert.AreEqual(tufts * DrapeFur.IndicesPerTuft, (int)mesh.GetIndexCount(0));
            Assert.IsTrue(mesh.colors.All(color => color.r >= 0.6f && color.g >= 0.45f), "a vertex color is out of range");
            Object.DestroyImmediate(mesh);
        }
    }
}
