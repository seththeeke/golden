using System.Collections;
using System.Linq;
using Golden.Presentation.Skins;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/26-house-art.md section 8: the house's skins draw the models over the graybox.</summary>
    public sealed class HouseSkinTests : InputTestFixture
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

        private IEnumerator Load()
        {
            yield return _player.Load("House", false);
        }

        private static ModelSkin[] Skins()
        {
            var root = GameObject.Find("/Skins");
            Assert.IsNotNull(root, "the house has no Skins root");
            return root.GetComponentsInChildren<ModelSkin>(true);
        }

        [UnityTest]
        public IEnumerator EverySkinDrawsInPlaceOfItsGrayboxWithNoCollider()
        {
            yield return Load();
            var skins = Skins();
            Assert.IsNotEmpty(skins);
            Assert.IsEmpty(GameObject.Find("/Skins").GetComponentsInChildren<Collider>(true), "a skin holds a collider");
            foreach (var skin in skins)
            {
                Assert.IsTrue(skin.IsShowing, $"{skin.name} is not showing");
                Assert.IsNotEmpty(skin.GetComponentsInChildren<Renderer>(), $"{skin.name} draws nothing");
                foreach (var renderer in skin.GetComponentsInChildren<Renderer>())
                {
                    Assert.IsTrue(renderer.enabled, $"{skin.name}/{renderer.name} is hidden");
                }

                foreach (var replaced in skin.Replaced)
                {
                    Assert.IsNotNull(replaced, $"{skin.name} replaces a missing renderer");
                    Assert.IsTrue(replaced.forceRenderingOff, $"{skin.name} still draws the graybox {replaced.name}");
                }
            }
        }

        [UnityTest]
        public IEnumerator DisablingASkinDrawsTheGrayboxAgain()
        {
            yield return Load();
            var skin = Skins().First(s => s.Replaced.Length > 0);
            skin.enabled = false;
            yield return null;
            Assert.IsFalse(skin.IsShowing);
            Assert.That(skin.Replaced.All(r => !r.forceRenderingOff), "the graybox stays hidden");
            Assert.That(skin.GetComponentsInChildren<Renderer>().All(r => !r.enabled), "the skin still draws");
            skin.enabled = true;
            yield return null;
            Assert.IsTrue(skin.IsShowing);
        }

        [UnityTest]
        public IEnumerator TheGoldenRetrieverWagsAndPants()
        {
            yield return Load();
            var idle = GameObject.Find("/Skins").GetComponentInChildren<Golden.Presentation.Characters.DogIdle>();
            Assert.IsNotNull(idle, "the golden retriever has no DogIdle");
            Assert.IsNotNull(idle.transform.Find("Tail"), "the model has no Tail");
            var jaw = idle.transform.Find("Jaw").GetComponent<Renderer>();
            Assert.That(jaw.sharedMaterials.Any(m => m.name == "DogTongue"), "the tongue does not ride the jaw");
            float widest = 0f, openest = 0f, waited = 0f;
            while (waited < 1f)
            {
                yield return null;
                waited += Time.deltaTime;
                widest = Mathf.Max(widest, Mathf.Abs(idle.TailWagDegrees));
                openest = Mathf.Max(openest, idle.JawOpenDegrees);
            }

            Assert.Greater(widest, 20f, "the tail does not wag");
            Assert.Greater(openest, 4f, "the jaw does not pant");
            var dog = GameObject.Find("/Decor/Dog").GetComponent<BoxCollider>();
            Assert.AreEqual(1.4f, idle.transform.localScale.x, 0.001f, "the model is not at the dog's scale");
            Assert.Greater(dog.size.y, 0.85f, "the dog's collider did not grow with it");
        }

        [UnityTest]
        public IEnumerator EveryFloorWallAndCeilingIsSkinned()
        {
            yield return Load();
            var replaced = Skins().SelectMany(s => s.Replaced).ToList();
            foreach (var room in new[] { "/House/GreatRoom", "/House/Entry" })
            {
                foreach (Transform child in GameObject.Find(room).transform)
                {
                    var renderer = child.GetComponent<Renderer>();
                    var surface = child.name == "Floor" || child.name == "Ceiling" || child.name.StartsWith("Wall") || child.name.StartsWith("FrontWall");
                    if (renderer != null && surface)
                    {
                        Assert.That(replaced.Contains(renderer), $"{room}/{child.name} has no skin");
                    }
                }
            }
        }
    }
}
