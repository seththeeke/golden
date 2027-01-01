using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using Golden.Config;
using Golden.Core.Collection;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.Testing;
using Golden.Presentation.Hair;
using Golden.Runtime.Collection;
using Golden.Runtime.Hair;
using Golden.Runtime.Hud;
using Golden.Runtime.Root;
using Golden.Runtime.Tests.Player;
using Golden.Runtime.Tests.Root;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Hair
{
    /// <summary>docs/specs/14-furniture.md section 8: hair draped on furniture.</summary>
    public sealed class DrapeTests : InputTestFixture
    {
        private Mouse _mouse = null!;
        private PlayerTestSupport _player = new PlayerTestSupport();

        private static ZoneId Couch => new ZoneId("pg-drape-couch");

        private static Vector3 BesideTheCouch => new Vector3(-4.2f, 0f, 23.0f);

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            _player = new PlayerTestSupport();
        }

        public override void TearDown()
        {
            PlayerTestSupport.RestoreTime();
            base.TearDown();
        }

        private static HairZoneAuthoring Zone(string id)
        {
            var registry = Object.FindAnyObjectByType<GameRoot>().ZoneRegistry!;
            var zone = registry.Zones.FirstOrDefault(z => z.ZoneId == new ZoneId(id));
            Assert.IsNotNull(zone, $"the registry has no zone {id}");
            return zone!;
        }

        private static HairDrapeVisual Visual(string id)
        {
            var zone = GameObject.Find("HairZones/" + id);
            Assert.IsNotNull(zone, $"no zone object {id}");
            var visual = zone.GetComponent<HairDrapeVisual>();
            Assert.IsNotNull(visual, $"{id} has no HairDrapeVisual");
            return visual;
        }

        private static IEnumerator Wait(float seconds)
        {
            var waited = 0f;
            while (waited < seconds)
            {
                yield return null;
                waited += Time.deltaTime;
            }
        }

        private IEnumerator AimAtTheCouch()
        {
            yield return _player.Load();
            yield return _player.Settle(BesideTheCouch);
            _player.Look.LookAt(Zone(Couch.Value).TargetCollider.bounds.center);
            yield return null;
            yield return null;
        }

        private IEnumerator Click()
        {
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheThreeDrapesLoadInTheNorthRoomWithNoBlocker()
        {
            yield return _player.Load();
            var expected = new (string Id, string Surface, double Radius, double Hair)[]
            {
                ("pg-drape-couch", "Couch", 1.0, 80), ("pg-drape-table", "CoffeeTable", 0.6, 30), ("pg-drape-dresser", "Dresser", 0.6, 40),
            };
            var zones = _player.Session.Definition.Level.Zones;
            foreach (var (id, surface, radius, hair) in expected)
            {
                var definition = zones[new ZoneId(id)];
                Assert.AreEqual(HairZoneShape.DRAPE, definition.Shape, id);
                Assert.AreEqual(new RoomId("north-room"), definition.RoomId, id);
                Assert.AreEqual(radius, definition.RadiusMeters, 1e-9, id);
                Assert.AreEqual(hair, definition.InitialHair, id);

                var authoring = Zone(id);
                Assert.IsNotNull(authoring.Surface, $"{id} has no surface");
                var piece = authoring.Surface!;
                Assert.AreEqual(surface, piece.name, id);
                Assert.AreEqual(0f, Vector3.Distance(piece.Top.Center, authoring.transform.position), 0.001f, $"{id} is not centered on its surface");
                Assert.IsNull(authoring.BlockerCollider, $"{id} has a blocker");
                Assert.IsNull(authoring.transform.Find("Blocker"), $"{id} has a Blocker child");
                Assert.AreEqual(HairZoneAuthoring.HairLayer, authoring.TargetCollider.gameObject.layer, id);
                Assert.IsFalse(_player.Session.Hair.IsBlocking(new ZoneId(id)), id);
            }
        }

        [UnityTest]
        public IEnumerator TheTargetSitsOverTheSlab()
        {
            yield return _player.Load();
            var table = Zone("pg-drape-table");
            var bounds = table.TargetCollider.bounds;
            Assert.AreEqual(0.425f + 0.01f, bounds.min.y, 0.001f);
            Assert.AreEqual(0.05f, bounds.size.y, 0.001f);
            Assert.AreEqual(1.2f + 0.06f, bounds.size.x, 0.001f);
            Assert.AreEqual(0.6f + 0.06f, bounds.size.z, 0.001f);
        }

        [UnityTest]
        public IEnumerator TheCrosshairFillsAimedAtTheCouchDrape()
        {
            yield return AimAtTheCouch();
            Assert.IsTrue(Object.FindAnyObjectByType<HudController>().CrosshairFilled);
        }

        [UnityTest]
        public IEnumerator TweezerClicksTakeHairFromTheCouchDrape()
        {
            yield return AimAtTheCouch();
            var driver = _player.Motor.GetComponent<CollectionDriver>();
            for (var i = 0; i < 3; i++)
            {
                yield return Click();
                Assert.AreEqual(CollectionOutcome.COLLECTED, driver.LastResult.Outcome, $"click {i}");
                yield return Wait(0.3f);
            }

            Assert.AreEqual(74, _player.Session.Hair.Remaining(Couch), 1e-9);
            Assert.AreEqual(6, _player.Session.Container.ContentsHair, 1e-9);
        }

        [UnityTest]
        public IEnumerator TheCouchDrapeLiesOnTheSeatAndOverTheBack()
        {
            yield return _player.Load();
            var mesh = Visual(Couch.Value).transform.Find("Drape").GetComponent<MeshFilter>().sharedMesh;
            var vertices = mesh.vertices;
            var roots = Enumerable.Range(0, vertices.Length / DrapeFur.VerticesPerTuft).Select(n => vertices[n * DrapeFur.VerticesPerTuft]).ToArray();
            Assert.IsTrue(roots.Any(p => p.y < 0.6f), "no tuft lies on the seat");
            Assert.IsTrue(roots.Any(p => p.y > 0.85f), "no tuft lies over the back");
        }

        [UnityTest]
        public IEnumerator TheDrapeThinsTuftByTuftAsHairFalls()
        {
            yield return _player.Load();
            var visual = Visual(Couch.Value);
            Assert.Greater(visual.TuftCount, 0, "the couch drape has no tufts");
            Assert.AreEqual(visual.TuftCount, visual.ShownTufts);
            Assert.AreEqual(visual.TuftCount * DrapeFur.IndicesPerTuft, visual.DrawnIndices);
            Assert.IsNotNull(visual.transform.Find("Drape"), "the drape built no Drape child");

            _player.Session.Hair.Remove(Couch, 40);
            yield return Wait(1f);

            Assert.AreEqual(0.5f, visual.DisplayedFraction, 0.01f);
            Assert.AreEqual(Mathf.CeilToInt(visual.TuftCount * visual.DisplayedFraction), visual.ShownTufts);
            Assert.AreEqual(visual.TuftCount * 0.5f, visual.ShownTufts, visual.TuftCount * 0.01f);
            Assert.AreEqual(visual.ShownTufts * DrapeFur.IndicesPerTuft, visual.DrawnIndices);
            Assert.IsTrue(visual.IsShown);
        }

        [UnityTest]
        public IEnumerator TuftsLeaveFromTheSideTheToolPulls()
        {
            yield return _player.Load();
            var visual = Visual(Couch.Value);
            var mesh = visual.transform.Find("Drape").GetComponent<MeshFilter>().sharedMesh;
            var vertices = mesh.vertices;
            var bounds = mesh.bounds;
            // Along the drape's long side, from a point past one end of it.
            var axis = bounds.size.x >= bounds.size.z ? 0 : 2;
            var pullPoint = bounds.center;
            pullPoint[axis] = bounds.min[axis] - 0.3f;
            for (var i = 0; i < 40; i++)
            {
                Golden.Presentation.Hair.HairField.AddPull(pullPoint, 1f, 3f);
                _player.Session.Hair.Remove(Couch, 1);
                yield return null;
            }

            yield return Wait(1f);
            var indices = mesh.GetIndices(0);
            var drawnNear = 0;
            var drawnFar = 0;
            for (var t = 0; t < visual.ShownTufts; t++)
            {
                var root = vertices[indices[t * DrapeFur.IndicesPerTuft]];
                if (root[axis] < bounds.min[axis] + (bounds.size[axis] * 0.2f))
                {
                    drawnNear++;
                }
                else if (root[axis] > bounds.max[axis] - (bounds.size[axis] * 0.2f))
                {
                    drawnFar++;
                }
            }

            Assert.Less(drawnNear, drawnFar, $"the tool's side kept {drawnNear} tufts against {drawnFar} on the far side");
        }

        [UnityTest]
        public IEnumerator ClearingHidesTheVisualAndARefillShowsItAtFull()
        {
            yield return _player.Load();
            var visual = Visual(Couch.Value);
            _player.Session.Hair.DevClear(Couch);
            yield return Wait(1f);
            Assert.IsFalse(visual.IsShown);
            foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                Assert.IsFalse(renderer.enabled, $"{renderer.name} is still enabled");
            }

            _player.Session.Hair.DevRefillAll();
            yield return Wait(1f);
            Assert.IsTrue(visual.IsShown);
            Assert.AreEqual(1f, visual.DisplayedFraction, 0.01f);

            visual.enabled = false;
            Assert.IsFalse(visual.IsShown, "a disabled drape still renders");
            visual.enabled = true;
            Assert.IsTrue(visual.IsShown, "re-enabling did not show the drape");
        }

        [UnityTest]
        public IEnumerator BadVisualSettingsAreLoggedAndBuildNothing()
        {
            yield return _player.Load();
            var host = new GameObject("BadDrape");
            var visual = host.AddComponent<HairDrapeVisual>();
            LogAssert.Expect(LogType.Error, "[Hair] BadDrape.HairDrapeVisual.config is not set");
            visual.Bind(_player.Session);

            var config = ScriptableObject.CreateInstance<HairVisualConfig>();
            config.Configure(System.Array.Empty<HairPileModel>(), 8f, 0.03f);
            visual.Configure("pg-drape-couch", config, null, 0, null);
            LogAssert.Expect(LogType.Error, "[Hair] BadDrape.HairDrapeVisual.drapeMesh is not set");
            visual.Bind(_player.Session);

            var mesh = new Mesh();
            visual.Configure("Not An Id", config, mesh, 0, null);
            LogAssert.Expect(LogType.Error, new Regex(@"^\[Hair\] BadDrape\.HairDrapeVisual\.zoneId: ZoneId 'Not An Id' is not a valid id"));
            visual.Bind(_player.Session);

            visual.Configure("no-such-zone", config, mesh, 0, null);
            LogAssert.Expect(LogType.Error, "[Hair] BadDrape.HairDrapeVisual.zoneId: no zone no-such-zone");
            visual.Bind(_player.Session);
            yield return null;

            Assert.IsFalse(visual.IsShown);
            Assert.AreEqual(0, host.GetComponentsInChildren<Renderer>(true).Length);
            Object.Destroy(host);
            Object.Destroy(config);
            Object.Destroy(mesh);
        }

        [Test]
        public void ADrapeZoneWithoutASurfaceIsAConfigProblem()
        {
            var zoneObject = new GameObject("test-drape");
            zoneObject.SetActive(false);
            var authoring = zoneObject.AddComponent<HairZoneAuthoring>();
            authoring.Configure("test-drape", "room-a", 0.5f, 10f, HairZoneShape.DRAPE);
            zoneObject.SetActive(true);
            var registryObject = new GameObject("TestRegistry");
            var registry = registryObject.AddComponent<HairZoneRegistry>();
            registry.SetZones(new[] { authoring }, registryObject.transform);
            Assert.IsNull(authoring.BlockerCollider);

            var root = new GameObject("TestRoot");
            root.SetActive(false);
            var screen = root.AddComponent<ConfigErrorScreen>();
            var gameRoot = root.AddComponent<GameRoot>();
            gameRoot.Configure(ValidLevel(), new MonoBehaviour[0], screen);
            gameRoot.ConfigureRegistries(registry, null);
            LogAssert.Expect(LogType.Error, "[Config] test-drape: a DRAPE zone needs a surface");
            root.SetActive(true);

            Assert.IsNull(gameRoot.Session);
            Assert.AreEqual("test-drape", screen.Shown.Single().Path);
            Assert.AreEqual(HairZoneRegistry.DrapeNeedsSurface, screen.Shown.Single().Message);
            Object.Destroy(root);
            Object.Destroy(registryObject);
            Object.Destroy(zoneObject);
        }

        private static LevelConfig ValidLevel()
        {
            var player = ScriptableObject.CreateInstance<PlayerConfig>();
            player.Configure(TestDefinitions.Player());
            var balance = ScriptableObject.CreateInstance<BalanceProfile>();
            balance.name = "TestBalance";
            balance.Configure(player);
            var level = ScriptableObject.CreateInstance<LevelConfig>();
            level.name = "TestLevel";
            level.Configure("test-level", "Test Level", "test-level", balance);
            RuntimeConfigFixture.Complete(balance, level);
            return level;
        }
    }
}
