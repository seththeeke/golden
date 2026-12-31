using System.Collections;
using Golden.Runtime.Hud;
using Golden.Runtime.Pantry;
using Golden.Runtime.Stations;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/23-house-graybox.md rule 3.12: the playground's garbage bin and pantry in the Great Room's south-west corner.</summary>
    public sealed class HouseStationTests : InputTestFixture
    {
        private const string Scene = "House";
        private const float Tolerance = 0.001f;

        // Rule 3.12.1: the pantry 0.05 m from the west and south walls, the bin 0.05 m from the south wall and 0.3 m east of the pantry.
        private static Vector3 BinPosition => new Vector3(-8.784f, 0f, -8.76f);
        private static Vector3 PantryPosition => new Vector3(-10.018f, 0f, -8.794f);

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

        private static GameObject Station(string name)
        {
            var station = GameObject.Find("/Stations/" + name);
            Assert.IsNotNull(station, $"the house has no Stations/{name}");
            return station;
        }

        [UnityTest]
        public IEnumerator TheBinAndThePantryStandInTheSouthWestCornerFacingNorth()
        {
            yield return _player.Load(Scene, false);
            var bin = Station("GarbageBin");
            Assert.IsNotNull(bin.GetComponent<GarbageBinStation>(), "the bin has no GarbageBinStation");
            Assert.AreEqual(0f, Vector3.Distance(BinPosition, bin.transform.position), Tolerance, $"the bin at {bin.transform.position}");
            Assert.Less(Vector3.Angle(Vector3.forward, bin.transform.forward), 0.1f, "the bin does not face north");

            var pantry = Station("Pantry");
            Assert.IsNotNull(pantry.GetComponent<PantryStation>(), "the pantry has no PantryStation");
            Assert.AreEqual(0f, Vector3.Distance(PantryPosition, pantry.transform.position), Tolerance, $"the pantry at {pantry.transform.position}");
            Assert.Less(Vector3.Angle(Vector3.forward, pantry.transform.forward), 0.1f, "the pantry does not face north");
        }

        [UnityTest]
        public IEnumerator ThePantryPanelExists()
        {
            yield return _player.Load(Scene, false);
            var root = GameObject.Find("/PantryPanel");
            Assert.IsNotNull(root, "the house has no PantryPanel");
            Assert.IsNotNull(root.GetComponent<PantryPanel>(), "PantryPanel has no PantryPanel component");
        }

        [UnityTest]
        public IEnumerator FocusingTheBinFromTheNorthShowsItsPrompt()
        {
            yield return _player.Load(Scene, false);
            yield return _player.Settle(BinPosition + new Vector3(0f, 0f, 1.5f));
            _player.Look.LookAt(BinPosition + new Vector3(0f, 0.6f, 0f));
            yield return null;
            yield return null;
            var hud = Object.FindAnyObjectByType<HudController>();
            Assert.AreEqual("Container is empty", hud.PromptText);
            Assert.IsFalse(hud.PromptUsable);
        }
    }
}
