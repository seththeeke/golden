using System;
using System.Collections;
using System.Linq;
using Golden.Presentation.Boss;
using Golden.Presentation.Hair;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Boss
{
    /// <summary>docs/specs/29-goldie-art.md section 5: the skinned barn, the bed, the rigged Goldie and the battle's hair.</summary>
    public sealed class GoldieArtTests : InputTestFixture
    {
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

        private static Transform Arena() => GameObject.Find("Arena")!.transform;

        private static IEnumerator WaitFor(Func<bool> condition, float limitSeconds)
        {
            var waited = 0f;
            while (!condition() && waited < limitSeconds)
            {
                yield return null;
                waited += Time.deltaTime;
            }
        }

        [UnityTest]
        public IEnumerator GoldieIsRiggedWithEveryJoint()
        {
            yield return _player.Load();
            var view = UnityEngine.Object.FindAnyObjectByType<GoldieView>();
            Assert.IsNotNull(view, "the arena has no GoldieView");
            Assert.IsTrue(view.Rigged, "Goldie is the dog of boxes, not the rigged Blender model");
            for (var i = 0; i < GoldieRig.Joints; i++)
            {
                Assert.IsNotNull(view.Rig!.Joint(i), $"joint {GoldieRig.Paths[i]} is missing");
            }

            var coat = view.GetComponentsInChildren<Renderer>(true).Where(r => r.sharedMaterials.Any(m => m != null && m.name.StartsWith("GoldieFur", StringComparison.Ordinal))).ToArray();
            Assert.Greater(coat.Length, 10, "her coat grows no shell fur");
            Assert.IsFalse(coat.Any(r => r.name.Contains("Lid")), "her lids grow fur");
        }

        [UnityTest]
        public IEnumerator TheBarnDrawsItsBlenderSkinOverColliderOnlyGrayBox()
        {
            yield return _player.Load();
            var arena = Arena();
            foreach (Transform child in arena)
            {
                if (child.name.StartsWith("Wall", StringComparison.Ordinal) || child.name.StartsWith("Roof", StringComparison.Ordinal) || child.name == "Rafters" || child.name == "DogFlap")
                {
                    Assert.IsFalse(child.GetComponentsInChildren<Renderer>().Any(r => r.enabled), $"the gray-box {child.name} still draws");
                }
            }

            var skins = arena.Find("BarnSkins");
            Assert.IsNotNull(skins, "the arena has no BarnSkins");
            int Count(string model) => skins!.Cast<Transform>().Count(t => t.name == model);
            Assert.AreEqual(4 * 9 - 2, Count("BarnWall"), "plain bays");
            Assert.AreEqual(1, Count("BarnWallDoorway"));
            Assert.AreEqual(1, Count("BarnWallFlap"));
            Assert.AreEqual(2, Count("BarnGable"));
            Assert.AreEqual(9, Count("BarnTruss"));
            Assert.AreEqual(12, skins!.GetComponentsInChildren<Light>().Length, "lantern lights");
            Assert.IsNotNull(skins.GetComponentInChildren<DogFlapSwing>(), "the flap does not swing");
            var bed = arena.Find("DogBed/DogBedModel");
            Assert.IsNotNull(bed, "the bed has no Blender model");
            var bolster = bed!.GetComponentsInChildren<Renderer>().First(r => r.name == "Bolster");
            Assert.Greater(bolster.sharedMaterials.Length, 2, "the bolster's fleece grows no fur");
        }

        [UnityTest]
        public IEnumerator BossPilesAreHeapsOfTheHairFieldAndTheStormLightsBolts()
        {
            yield return _player.Load();
            var encounter = _player.Session.Boss;
            encounter.DevBegin(1);
            yield return WaitFor(() => _player.Session.BossHair.Piles.Count > 0, 5f);
            Assert.Greater(_player.Session.BossHair.Piles.Count, 0, "Goldie dropped no clumps");
            yield return null;
            var heaps = UnityEngine.Object.FindObjectsByType<HairPileVisual>(FindObjectsInactive.Exclude).Where(v => v.Room == "goldies-room").ToArray();
            Assert.AreEqual(_player.Session.BossHair.Piles.Count, heaps.Length, "every boss pile draws as a heap");
            Assert.IsTrue(heaps.All(h => h.Visible), "a boss heap is hidden");

            encounter.DevBegin(3);
            var cloud = UnityEngine.Object.FindAnyObjectByType<StormCloudView>();
            var lit = false;
            var waited = 0f;
            while (!lit && waited < 8f)
            {
                yield return null;
                waited += Time.deltaTime;
                lit = cloud.BoltsLit > 0;
            }

            Assert.IsTrue(lit, "no lightning in the storm within 8 s");
        }
    }
}
