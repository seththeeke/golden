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
    /// <summary>docs/specs/20-goldie-story.md sections 2 and 3 in the house: a spot in every room but the bathrooms, the garden's gates, the game room's run, the halls' corners.</summary>
    public sealed class HouseGoldieStoryTests : InputTestFixture
    {
        private const string Scene = "House";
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

        private IEnumerator StandAt(Vector3 point, int frames = 3)
        {
            _player.Motor.Teleport(point);
            for (var i = 0; i < frames; i++)
            {
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator EveryRoomButTheBathroomsShowsHerAtItsSpot()
        {
            yield return _player.Load(Scene);
            var view = Object.FindAnyObjectByType<GoldieStoryView>();
            var rooms = new (Vector3 At, string Spot)[]
            {
                (new Vector3(0f, 0f, -11f), "goldie-great-room"),
                (new Vector3(-20f, 0f, -6f), "goldie-wine-cellar"),
                (new Vector3(-37f, 0f, -4f), "goldie-garage"),
                (new Vector3(-43f, 0f, 5f), "goldie-garden"),
                (new Vector3(-27f, 0f, 20f), "goldie-pool"),
                (new Vector3(20f, 0f, 17f), "goldie-kid-girl"),
                (new Vector3(29f, 0f, 7f), "goldie-kid-boy"),
                (new Vector3(8f, 0f, 16f), "goldie-gym"),
                (new Vector3(-10f, 0f, 9f), "goldie-game-room"),
                (new Vector3(16f, 0f, -5f), "goldie-master-closet"),
                (new Vector3(28f, 0f, -7f), "goldie-master-closet"),
                (new Vector3(20f, 0f, 2.9f), "goldie-hall-east"),
                (new Vector3(-14f, 0f, 2.6f), "goldie-hall-west"),
                (new Vector3(36f, 0f, 13f), "goldie-hall-west"),
            };
            foreach (var (at, spot) in rooms)
            {
                yield return StandAt(at);
                Assert.AreEqual(spot, view.ShownSpot, $"standing at {at}");
            }

            Assert.AreEqual("house-kids-bath", Object.FindAnyObjectByType<GoldieStoryDriver>().PlayerRoom, "the last stand was in a bathroom, where she keeps her spot");
        }

        [UnityTest]
        public IEnumerator TheGardensGatesFlashHerAlongTheHedgesAndTheGameRoomRunKeepsHerLevel()
        {
            yield return _player.Load(Scene);
            var view = Object.FindAnyObjectByType<GoldieStoryView>();
            yield return StandAt(new Vector3(-43f, 0f, 5f));
            var first = view.ShownPosition;
            yield return StandAt(new Vector3(-43f, 0f, 17f));
            Assert.Greater(Vector3.Distance(first, view.ShownPosition), 5f, "crossing two gates did not move her along the hedges");
            Assert.AreEqual(-51f, view.ShownPosition.x, 0.01f, "she is not over the west hedge");

            // The game room is buried in hair (docs/specs/30-room-hair.md), so the player stands where the heaps let them: she runs level with that.
            yield return StandAt(new Vector3(-16f, 0f, 9f));
            yield return new WaitForSeconds(2f);
            var levelA = Mathf.Clamp(Camera.main.transform.position.x, -18f, -2.6f);
            Assert.AreEqual(levelA, view.ShownPosition.x, 0.3f, "she did not run level with the player");
            _player.Motor.Teleport(new Vector3(-5f, 0f, 9f));
            yield return new WaitForSeconds(2.5f);
            var levelB = Mathf.Clamp(Camera.main.transform.position.x, -18f, -2.6f);
            Assert.Greater(Mathf.Abs(levelB - levelA), 3f, "the player did not move along the room");
            Assert.AreEqual(levelB, view.ShownPosition.x, 0.3f, "she did not follow the player along the windows");
        }

        [UnityTest]
        public IEnumerator AHallsCornerEmptiesOnceThePlayerComesUpToIt()
        {
            yield return _player.Load(Scene);
            var view = Object.FindAnyObjectByType<GoldieStoryView>();
            yield return StandAt(new Vector3(-14f, 0f, 2.6f));
            Assert.IsTrue(view.IsVisible, "she is not peeking down the west hall");
            yield return StandAt(new Vector3(-21f, 0f, 2.6f));
            Assert.IsFalse(view.IsVisible, "she is still at the corner the player reached");
            yield return StandAt(new Vector3(-14f, 0f, 2.6f));
            Assert.IsFalse(view.IsVisible, "she came back in the same visit");
        }
    }
}
