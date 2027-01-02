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

        /// <summary>The scene paths every renderer of which a skin draws over (docs/specs/26-house-art.md section 4.12); a room joins in the leg that models it.</summary>
        private static readonly string[] Modeled = { "/Doors", "/House/GreatRoom", "/House/Entry", "/House/Kitchen", "/KitchenFurniture", "/Lighting/Kitchen", "/House/MasterBedroom", "/House/MasterBath", "/House/MasterCloset", "/MasterFurniture", "/MasterBathFurniture", "/MasterClosetFurniture", "/Lighting/MasterBedroom", "/Lighting/MasterBath", "/Lighting/MasterCloset", "/House/KidBoy", "/House/KidGirl", "/House/KidsBath", "/KidBoyFurniture", "/KidGirlFurniture", "/KidsBathFurniture", "/Lighting/KidBoy", "/Lighting/KidGirl", "/Lighting/KidsBath", "/House/HallWest", "/House/HallPool", "/House/HallEast", "/House/HallKids", "/House/HallNorth", "/HallFurniture", "/Lighting/HallWest", "/Lighting/HallPool", "/Lighting/HallEast", "/Lighting/HallKids", "/Lighting/HallNorth", "/House/GameRoom", "/GameRoomFurniture", "/Lighting/GameRoom", "/House/Gym", "/GymFurniture", "/Lighting/Gym", "/House/Garage", "/GarageFurniture", "/Lighting/Garage", "/House/Pool", "/PoolFurniture", "/Lighting/Pool", "/Garden" };

        [UnityTest]
        public IEnumerator EveryRendererOfAModeledRoomDrawsThroughASkin()
        {
            yield return Load();
            var replaced = Skins().SelectMany(s => s.Replaced).ToList();
            foreach (var path in Modeled)
            {
                foreach (var renderer in GameObject.Find(path).GetComponentsInChildren<Renderer>(true))
                {
                    if (path == "/House/Pool" && renderer.sharedMaterial.name == "PoolWater")
                    {
                        // The pool's simulated water draws itself (section 4.12.6).
                        Assert.IsFalse(renderer.forceRenderingOff, "the pool water is hidden");
                        continue;
                    }

                    if (renderer.GetComponentInParent<Golden.Presentation.House.PoolFloatingHair>(true) != null)
                    {
                        // The hair floating on the water draws itself, as hair does (docs/specs/30-room-hair.md rule 3.12.2).
                        continue;
                    }

                    if (renderer.GetComponentInParent<Golden.Runtime.Boss.GoldieDoorSign>(true) != null)
                    {
                        // Goldie's sign is a primitive placeholder until its Blender model (docs/specs/27-final-boss.md section 2).
                        continue;
                    }

                    Assert.That(replaced.Contains(renderer), $"{path}: {renderer.transform.parent.name}/{renderer.name} has no skin");
                }
            }
        }

        [UnityTest]
        public IEnumerator EachRoomFloorDrawsItsSurface()
        {
            yield return Load();
            var expected = new (string Room, string Surface)[]
            {
                ("GreatRoom", "OakFloor"), ("Kitchen", "FloorTile"), ("MasterBath", "BathTile"), ("KidsBath", "BathTile"), ("MasterBedroom", "BedroomCarpet"),
                ("KidBoy", "BedroomCarpet"), ("KidGirl", "BedroomCarpet"), ("Pool", "PoolDeck"), ("Garage", "Concrete"), ("MasterCloset", "OakFloor"),
                ("GameRoom", "OakFloor"), ("Gym", "OakFloor"), ("HallWest", "OakFloor"), ("HallNorth", "OakFloor"),
            };
            var skins = Skins();
            foreach (var (room, surface) in expected)
            {
                var floor = GameObject.Find($"/House/{room}/Floor").GetComponent<Renderer>();
                var skin = skins.FirstOrDefault(s => s.Replaced.Contains(floor));
                Assert.IsNotNull(skin, $"the {room} floor has no skin");
                Assert.AreEqual(surface, skin!.GetComponent<Renderer>().sharedMaterial.name, room);
            }
        }

        [UnityTest]
        public IEnumerator TheFountainsWaterFlowsAndTheGardenWalksAreGravel()
        {
            yield return Load();
            var fountain = GameObject.Find("/Garden/Fountain");
            var skin = Skins().First(s => s.Replaced.Length > 0 && s.Replaced.All(r => r.transform.IsChildOf(fountain.transform)));
            var water = skin.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).FirstOrDefault(m => m.name == "FountainWater");
            Assert.IsNotNull(water, "the fountain has no flowing water");
            Assert.AreEqual("Golden/FlowingWater", water!.shader.name);
            Assert.Greater(water.GetFloat("_FlowSpeed"), 0f, "the fountain's water stands still");

            var ground = GameObject.Find("/Garden/Lawn").GetComponent<Renderer>();
            var walk = Skins().FirstOrDefault(s => s.Replaced.Contains(ground));
            Assert.IsNotNull(walk, "the garden ground has no skin");
            Assert.AreEqual("Gravel", walk!.GetComponent<Renderer>().sharedMaterial.name);
        }

        [UnityTest]
        public IEnumerator ADoorSkinRidesItsSlidingPanelAndLightensWithIt()
        {
            yield return Load();
            var panel = GameObject.Find("/Doors/house-door-kitchen/Panel").transform;
            var skin = Skins().First(s => s.Follow == panel);
            panel.position += new Vector3(0f, 0f, 0.6f);
            yield return null;
            Assert.AreEqual(0f, Vector3.Distance(panel.position, skin.transform.position), 0.0001f, "the door skin stayed behind its panel");

            var highlight = panel.GetComponentInParent<Golden.Runtime.Interaction.InteractableHighlight>();
            highlight.SetHighlighted(true);
            var block = new MaterialPropertyBlock();
            var model = skin.GetComponentInChildren<Renderer>();
            model.GetPropertyBlock(block);
            Assert.IsFalse(block.isEmpty, "the door model does not lighten when aimed at");
            highlight.SetHighlighted(false);
        }

        [UnityTest]
        public IEnumerator EveryFloorWallAndCeilingIsSkinned()
        {
            yield return Load();
            var replaced = Skins().SelectMany(s => s.Replaced).ToList();
            foreach (Transform room in GameObject.Find("/House").transform)
            {
                foreach (Transform child in room)
                {
                    var renderer = child.GetComponent<Renderer>();
                    var surface = child.name == "Floor" || child.name == "Ceiling" || child.name.StartsWith("Wall") || child.name.StartsWith("FrontWall");
                    if (renderer != null && surface)
                    {
                        Assert.That(replaced.Contains(renderer), $"{room.name}/{child.name} has no skin");
                    }
                }
            }
        }
    }
}
