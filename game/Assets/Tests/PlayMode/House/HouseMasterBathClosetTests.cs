using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Golden.Runtime.Architecture;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/23-house-graybox.md section 8: the master bathroom's and the walk-in closet's contents (rules 3.19.5 and 3.19.6).</summary>
    public sealed class HouseMasterBathClosetTests : InputTestFixture
    {
        private const string Scene = "House";
        private const int EnvironmentLayer = 6;
        private const float Tolerance = 0.005f;

        private const string BathRoot = "MasterBathFurniture";
        private const string ClosetRoot = "MasterClosetFurniture";
        private const string BathRoom = "house-master-bath";
        private const string ClosetRoom = "house-master-closet";

        // Rule 3.19.2: the interiors.
        private const float SuiteWest = 23.2f;
        private const float SuiteEast = 32.3f;
        private const float BathSouth = -4.4f;
        private const float BathNorth = 0.7f;
        private const float ClosetSouth = -9.144f;
        private const float ClosetNorth = -5.2f;
        private const float Ceiling = 3.6576f;

        // Rule 3.20.1: the doors in the bedroom's east wall, 3 by 8 ft, and the clear zone kept in front of each.
        private const float BathDoorZ = -2.6f;
        private const float ClosetDoorZ = -7.0f;
        private const float DoorWidth = 0.9144f;
        private const float DoorHeight = 2.4384f;
        private const float ClearDepth = 1.2f;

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

        /// <summary>Every named piece of rule 3.19.5 and the closet's island: its root, name and kind.</summary>
        private static (string Root, string Name, DecorKind Kind)[] NamedPieces() => new[]
        {
            (BathRoot, "FreestandingTub", DecorKind.BATH_TUB),
            (BathRoot, "ShowerNorth", DecorKind.BATH_SHOWER),
            (BathRoot, "ShowerSouth", DecorKind.BATH_SHOWER),
            (BathRoot, "DoubleVanity", DecorKind.BATH_VANITY),
            (BathRoot, "DoubleVanityMirror", DecorKind.BATH_MIRROR),
            (BathRoot, "SingleVanity", DecorKind.BATH_VANITY),
            (BathRoot, "SingleVanityMirror", DecorKind.BATH_MIRROR),
            (BathRoot, "ToiletNook", DecorKind.BATH_TOILET_NOOK),
            (BathRoot, "Toilet", DecorKind.BATH_TOILET),
            (BathRoot, "TowelBarNorth", DecorKind.BATH_TOWEL_BAR),
            (BathRoot, "TowelBarSouth", DecorKind.BATH_TOWEL_BAR),
            (ClosetRoot, "ClosetIsland", DecorKind.CLOSET_ISLAND),
        };

        private static DecorAuthoring FindPiece(string root, string name)
        {
            var piece = GameObject.Find($"/{root}/{name}");
            Assert.IsNotNull(piece, $"the house has no {root}/{name}");
            var authoring = piece.GetComponent<DecorAuthoring>();
            Assert.IsNotNull(authoring, $"{name} has no DecorAuthoring");
            return authoring;
        }

        /// <summary>Every piece under <paramref name="root"/>: the root's direct children.</summary>
        private static DecorAuthoring[] PiecesUnder(string root)
        {
            var go = GameObject.Find("/" + root);
            Assert.IsNotNull(go, $"the house has no root {root}");
            var pieces = Enumerable.Range(0, go.transform.childCount).Select(i => go.transform.GetChild(i).GetComponent<DecorAuthoring>()).ToArray();
            Assert.IsTrue(pieces.All(p => p != null), $"a piece under {root} has no DecorAuthoring");
            return pieces;
        }

        private static DecorAuthoring[] Bays() =>
            PiecesUnder(ClosetRoot).Where(p => p.Kind == DecorKind.CLOSET_SHELVES || p.Kind == DecorKind.CLOSET_HANGING || p.Kind == DecorKind.CLOSET_SHOES).ToArray();

        /// <summary>The world bounds of every renderer and collider of <paramref name="piece"/>, each with a label.</summary>
        private static IEnumerable<(string Label, Bounds Bounds)> PartBounds(DecorAuthoring piece)
        {
            foreach (var renderer in piece.GetComponentsInChildren<Renderer>())
            {
                yield return ($"{piece.name}/{renderer.name}", renderer.bounds);
            }

            foreach (var collider in piece.GetComponentsInChildren<Collider>())
            {
                yield return ($"{piece.name}/{collider.name} collider", collider.bounds);
            }
        }

        private static Bounds WholeBounds(DecorAuthoring piece)
        {
            var all = PartBounds(piece).Select(p => p.Bounds).ToArray();
            Assert.Greater(all.Length, 0, $"{piece.name} has no parts");
            var bounds = all[0];
            foreach (var b in all.Skip(1))
            {
                bounds.Encapsulate(b);
            }

            return bounds;
        }

        [UnityTest]
        public IEnumerator EveryPieceStandsUnderItsRootInItsRoom()
        {
            yield return _player.Load(Scene, false);
            foreach (var (root, name, kind) in NamedPieces())
            {
                Assert.AreEqual(kind, FindPiece(root, name).Kind, name);
            }

            foreach (var (root, room) in new[] { (BathRoot, BathRoom), (ClosetRoot, ClosetRoom) })
            {
                foreach (var piece in PiecesUnder(root))
                {
                    Assert.AreEqual(room, piece.RoomId, piece.name);
                    Assert.Greater(piece.transform.childCount, 0, $"{piece.name} has no parts");
                }
            }
        }

        [UnityTest]
        public IEnumerator FixturesThePlayerCouldWalkIntoHoldEnvironmentColliders()
        {
            yield return _player.Load(Scene, false);
            var rooted = new[] { (BathRoot, "FreestandingTub"), (BathRoot, "DoubleVanity"), (BathRoot, "SingleVanity"), (BathRoot, "Toilet"), (ClosetRoot, "ClosetIsland") }
                .Select(p => FindPiece(p.Item1, p.Item2)).Concat(Bays());
            foreach (var piece in rooted)
            {
                var colliders = piece.GetComponentsInChildren<Collider>(true);
                Assert.AreEqual(1, colliders.Length, $"{piece.name} has {colliders.Length} colliders");
                Assert.AreSame(piece.gameObject, colliders[0].gameObject, $"{piece.name}'s collider is not on its root");
                Assert.AreEqual(EnvironmentLayer, piece.gameObject.layer, piece.name);
            }

            foreach (var (name, walls) in new[] { ("ShowerNorth", 2), ("ShowerSouth", 2), ("ToiletNook", 4) })
            {
                var colliders = FindPiece(BathRoot, name).GetComponentsInChildren<Collider>(true);
                Assert.AreEqual(walls, colliders.Length, $"{name}'s solid walls");
                Assert.IsTrue(colliders.All(c => c.gameObject.layer == EnvironmentLayer), $"{name}'s walls are not on Environment");
            }

            foreach (var name in new[] { "DoubleVanityMirror", "SingleVanityMirror", "TowelBarNorth", "TowelBarSouth" })
            {
                Assert.AreEqual(0, FindPiece(BathRoot, name).GetComponentsInChildren<Collider>(true).Length, $"{name} holds a collider");
            }
        }

        [UnityTest]
        public IEnumerator TheTubStandsCenteredInTheBath()
        {
            yield return _player.Load(Scene, false);
            var tub = WholeBounds(FindPiece(BathRoot, "FreestandingTub")).center;
            var center = new Vector2((SuiteWest + SuiteEast) / 2f, (BathSouth + BathNorth) / 2f);
            Assert.Less(Vector2.Distance(center, new Vector2(tub.x, tub.z)), 0.3f, $"the tub's center {tub}");
        }

        [UnityTest]
        public IEnumerator TwoWalkInShowersStandAtTheEastEndWithShadowlessGlass()
        {
            yield return _player.Load(Scene, false);
            var showers = PiecesUnder(BathRoot).Where(p => p.Kind == DecorKind.BATH_SHOWER).ToArray();
            Assert.AreEqual(2, showers.Length, "showers");
            foreach (var shower in showers)
            {
                var bounds = WholeBounds(shower);
                Assert.AreEqual(SuiteEast, bounds.max.x, Tolerance, $"{shower.name} does not reach the east wall");
                Assert.Greater(bounds.min.x, (SuiteWest + SuiteEast) / 2f, $"{shower.name} is not at the east end");
                foreach (var part in new[] { "Tray", "RainHead", "ValveHandle", "GlassSide", "GlassFront" })
                {
                    Assert.IsNotNull(shower.transform.Find(part), $"{shower.name} has no {part}");
                }

                var glass = shower.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Glass")).ToArray();
                Assert.IsTrue(glass.All(r => r.sharedMaterial.name == "Glass" && r.shadowCastingMode == ShadowCastingMode.Off), $"{shower.name}'s glass");
                Assert.AreEqual("Tile", shower.transform.Find("Tray").GetComponent<Renderer>().sharedMaterial.name, $"{shower.name}'s tray");
            }
        }

        [UnityTest]
        public IEnumerator TheIslandStandsCenteredInTheCloset()
        {
            yield return _player.Load(Scene, false);
            var island = FindPiece(ClosetRoot, "ClosetIsland").GetComponent<BoxCollider>().bounds;
            var center = new Vector2((SuiteWest + SuiteEast) / 2f, (ClosetSouth + ClosetNorth) / 2f);
            Assert.Less(Vector2.Distance(center, new Vector2(island.center.x, island.center.z)), 0.5f, $"the island's center {island.center}");
            Assert.AreEqual(1.8f, island.size.x, 0.05f, "the island's length");
            Assert.AreEqual(0.9f, island.size.z, 0.05f, "the island's width");
            Assert.AreEqual(0.9f, island.size.y, 0.05f, "the island's height");
        }

        [UnityTest]
        public IEnumerator ShelvingLinesThreeWallsWithHangingSectionsAndShoes()
        {
            yield return _player.Load(Scene, false);
            var walls = new HashSet<string>();
            foreach (var bay in Bays())
            {
                var b = bay.GetComponent<BoxCollider>().bounds;
                if (b.max.z > ClosetNorth - Tolerance)
                {
                    walls.Add("North");
                }

                if (b.min.z < ClosetSouth + Tolerance)
                {
                    walls.Add("South");
                }

                if (b.max.x > SuiteEast - Tolerance)
                {
                    walls.Add("East");
                }

                if (b.min.x < SuiteWest + Tolerance && b.max.z < ClosetNorth - Tolerance && b.min.z > ClosetSouth + Tolerance)
                {
                    walls.Add("West");
                }
            }

            CollectionAssert.AreEquivalent(new[] { "North", "South", "East" }, walls, "the walls holding shelving");

            var hanging = Bays().Where(b => b.Kind == DecorKind.CLOSET_HANGING).ToArray();
            Assert.GreaterOrEqual(hanging.Length, 2, "hanging sections");
            foreach (var bay in hanging)
            {
                Assert.IsNotNull(bay.transform.Find("Rod1"), $"{bay.name} has no rod");
                var garments = bay.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Garment")).ToArray();
                Assert.GreaterOrEqual(garments.Length, 5, $"{bay.name}'s garments");
                Assert.Greater(garments.Select(g => Mathf.Round(g.bounds.size.y * 100f)).Distinct().Count(), 1, $"{bay.name}'s garments are all one length");
                Assert.Greater(garments.Select(g => g.sharedMaterial).Distinct().Count(), 1, $"{bay.name}'s garments are all one color");
            }

            Assert.IsTrue(Bays().Any(b => b.Kind == DecorKind.CLOSET_SHOES), "the closet has no shoe shelves");
            foreach (var bay in Bays())
            {
                var parts = bay.GetComponentsInChildren<Collider>(true).Where(c => c.gameObject != bay.gameObject);
                Assert.IsEmpty(parts, $"{bay.name}'s shelves, rods or clothes hold colliders");
            }
        }

        [UnityTest]
        public IEnumerator NothingIntrudesIntoTheClearZoneInFrontOfEitherDoorway()
        {
            yield return _player.Load(Scene, false);
            foreach (var doorZ in new[] { BathDoorZ, ClosetDoorZ })
            {
                var zone = new Bounds(new Vector3(SuiteWest + (ClearDepth / 2f), DoorHeight / 2f, doorZ), new Vector3(ClearDepth, DoorHeight, DoorWidth));
                foreach (var piece in PiecesUnder(BathRoot).Concat(PiecesUnder(ClosetRoot)))
                {
                    foreach (var (label, bounds) in PartBounds(piece))
                    {
                        Assert.IsFalse(zone.Intersects(bounds), $"{label} {bounds} enters the clear zone of the door at z {doorZ}");
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator EveryPieceLiesInsideItsRoom()
        {
            yield return _player.Load(Scene, false);
            var rooms = new[]
            {
                (BathRoot, new Vector2(BathSouth, BathNorth)),
                (ClosetRoot, new Vector2(ClosetSouth, ClosetNorth)),
            };
            foreach (var (root, z) in rooms)
            {
                foreach (var piece in PiecesUnder(root))
                {
                    foreach (var (label, b) in PartBounds(piece))
                    {
                        var inside = b.min.x > SuiteWest - Tolerance && b.max.x < SuiteEast + Tolerance
                            && b.min.z > z.x - Tolerance && b.max.z < z.y + Tolerance
                            && b.min.y > -Tolerance && b.max.y < Ceiling + Tolerance;
                        Assert.IsTrue(inside, $"{label} {b} leaves {root}'s room");
                    }
                }
            }
        }
    }
}
