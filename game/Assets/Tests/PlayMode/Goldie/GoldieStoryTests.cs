using System.Collections;
using Golden.Presentation.Goldie;
using Golden.Runtime.Goldie;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Goldie
{
    /// <summary>docs/specs/20-goldie-store.md section 6: Goldie at her spots in the playground, her head following the player, her lids shaped.</summary>
    public sealed class GoldieStoryTests : InputTestFixture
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

        private static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator SheStartsAtHerSpotAndTakesTheNorthRoomsWhenThePlayerEntersIt()
        {
            yield return _player.Load();
            var view = Object.FindAnyObjectByType<GoldieStoryView>();
            var driver = Object.FindAnyObjectByType<GoldieStoryDriver>();
            Assert.IsNotNull(view, "the playground has no GoldieStoryView");
            yield return Frames(2);
            Assert.AreEqual("playground", driver.PlayerRoom);
            Assert.AreEqual("pg-goldie-main", view.ShownSpot);
            Assert.IsTrue(view.IsVisible);
            Assert.IsNotNull(view.Rig, "she is not rigged");
            Assert.IsTrue(view.Face!.Shaped, "her lids carry no Blink, Happy and Angry shape keys");

            _player.Motor.Teleport(new Vector3(0f, 0f, 18f));
            yield return Frames(3);
            Assert.AreEqual("north-room", driver.PlayerRoom);
            Assert.AreEqual("pg-goldie-north", view.ShownSpot, "she did not take the north room's spot");

            _player.Motor.Teleport(new Vector3(0f, 0f, 10.25f));
            yield return Frames(3);
            Assert.AreEqual("pg-goldie-north", view.ShownSpot, "in the doorway she stays where she was");
        }

        [UnityTest]
        public IEnumerator HerHeadFollowsThePlayerAroundTheRoom()
        {
            yield return _player.Load();
            var view = Object.FindAnyObjectByType<GoldieStoryView>();
            var spot = GameObject.Find("GoldieStory/Spots/pg-goldie-main").transform;
            _player.Motor.Teleport(spot.position + (spot.forward * 5f) + (spot.right * 4f));
            yield return new WaitForSeconds(1.5f);
            var right = view.LookYaw;
            _player.Motor.Teleport(spot.position + (spot.forward * 5f) - (spot.right * 4f));
            yield return new WaitForSeconds(1.5f);
            var left = view.LookYaw;
            Assert.Greater(right, 15f, "she did not turn to the player on her right");
            Assert.Less(left, -15f, "she did not turn to the player on her left");
        }
    }
}
