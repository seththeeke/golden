using System.Collections;
using System.Linq;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Presentation.Hair;
using Golden.Runtime.Root;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Hair
{
    /// <summary>docs/specs/04-hair-world.md section 8: the placeholder hair visuals.</summary>
    public sealed class HairVisualTests
    {
        private GameSession _session = null!;

        [SetUp]
        public void SetUp() => Time.captureDeltaTime = 1f / 60f;

        [TearDown]
        public void TearDown() => Time.captureDeltaTime = 0f;

        private IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("Playground", LoadSceneMode.Single);
            yield return null;
            var root = Object.FindAnyObjectByType<GameRoot>();
            Assert.IsNotNull(root, "no GameRoot in the playground");
            Assert.IsNotNull(root.Session, "the playground session did not start");
            _session = root.Session!;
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

        private static GameObject Zone(string id)
        {
            var zone = GameObject.Find("HairZones/" + id);
            Assert.IsNotNull(zone, $"no zone object {id}");
            return zone;
        }

        private static HairPileVisual Pile(string id)
        {
            var visual = Zone(id).GetComponent<HairPileVisual>();
            Assert.IsNotNull(visual, $"{id} has no HairPileVisual");
            return visual;
        }

        private static HairField Field() => Object.FindAnyObjectByType<HairField>();

        [UnityTest]
        public IEnumerator AFullPileShowsTheModelForItsHairCoversItsZoneAndDrawsThroughTheField()
        {
            yield return Load();
            var visual = Pile("pg-pile-04");
            Assert.AreEqual(5, visual.ModelCount, "five pile models to choose among");
            Assert.AreEqual("HairHeap", visual.ShownModel, "150 hair shows the model for up to 250");
            Assert.AreEqual(1.5f, visual.FootprintRadius, 0.001f, "a full pile covers its 1.5 m zone");
            Assert.IsEmpty(Zone("pg-pile-04").GetComponentsInChildren<Renderer>(true), "a pile holds no renderers of its own");
            var field = Field();
            Assert.IsNotNull(field, "the scene has no HairField");
            Assert.AreEqual(9, field.Registered, "every playground pile registers with the field");
            Assert.IsTrue(visual.Visible, "the heap is not live in the field");
            var eye = new GameObject("TestEye").AddComponent<Camera>();
            eye.transform.position = visual.transform.position + new Vector3(0f, 2f, -4f);
            eye.transform.LookAt(visual.transform.position);
            eye.targetTexture = new RenderTexture(64, 64, 24);
            eye.Render();
            var drawn = field.DrawnPiles;
            eye.targetTexture.Release();
            Object.Destroy(eye.gameObject);
            Assert.Greater(drawn, 0, "the field drew none of the piles the camera sees");
            Assert.AreEqual("Golden/HairShell", visual.Config!.ShellMaterial!.shader.name);
            Assert.AreEqual("Golden/HairStrand", visual.Config.StrandMaterial!.shader.name);
        }

        [UnityTest]
        public IEnumerator TheHeapRisesAndFallsWithTheHairWithoutJumpingBetweenModels()
        {
            yield return Load();
            var visual = Pile("pg-pile-05");
            var zone = new ZoneId("pg-pile-05");
            var last = visual.HeapHeight;
            Assert.Greater(last, 0.5f, "a full 300-hair pile stands at least half its radius tall");
            for (var i = 0; i < 29; i++)
            {
                _session.Hair.Remove(zone, 10);
                yield return Wait(0.15f);
                var height = visual.HeapHeight;
                Assert.LessOrEqual(height, last + 1e-4f, "the heap grew as hair was taken");
                Assert.Less(last - height, 0.08f, $"the heap dropped {last - height:F3} in one step at {visual.ShownModel}");
                last = height;
            }
        }

        [UnityTest]
        public IEnumerator StrandsInABiteArePluckedAndFlyIntoThePull()
        {
            yield return Load();
            var field = Field();
            yield return null;
            yield return null;
            if (!field.SimulatesStrands)
            {
                Assert.Ignore("this GPU runs no compute shaders");
            }

            var visual = Pile("pg-pile-02");
            Assert.Greater(field.PilesWithStrands, 0, "no pile near the player holds strands");
            var before = field.StrandCounts();
            Assert.Greater(before.Attached, 0, "the near piles hold no strands");
            var tool = visual.transform.position + new Vector3(1.2f, 0.4f, 0f);
            for (var i = 0; i < 20; i++)
            {
                HairField.AddPull(tool, 1f, 2.4f);
                _session.Hair.Remove(new ZoneId("pg-pile-02"), 1.5);
                yield return null;
            }

            var after = field.StrandCounts();
            Assert.Greater(after.Free + after.Gone, before.Free + before.Gone, "taking hair plucked no strands");
            Assert.Greater(after.Attached, 0, "every strand left, not only those in the bite");
        }

        [UnityTest]
        public IEnumerator TheNorthRoomsHairShowsOnceADoorIntoItOpens()
        {
            yield return Load();
            yield return null;
            var field = Field();
            Assert.IsTrue(field.IsRevealed("playground"), "the room the player stands in is hidden");
            Assert.IsFalse(field.IsRevealed("north-room"), "the north room's hair shows behind closed doors");
            _session.Doors.Open(new Golden.Core.Ids.DoorId("pg-door-west"));
            yield return null;
            Assert.IsTrue(field.IsRevealed("north-room"), "the north room's hair did not show when its door opened");
        }

        [UnityTest]
        public IEnumerator RemovingHalfShrinksTheFootprintABitAndSwapsTheModelWithinOneSecond()
        {
            yield return Load();
            var visual = Pile("pg-pile-04");
            _session.Hair.Remove(new ZoneId("pg-pile-04"), 75);
            yield return Wait(1f);

            Assert.AreEqual(0.5f, visual.DisplayedFraction, 0.01f);
            Assert.AreEqual(1.5f * (HairPileVisual.FootprintFloor + ((1f - HairPileVisual.FootprintFloor) * Mathf.Sqrt(0.5f))), visual.FootprintRadius, 0.01f);
            Assert.AreEqual("HairMound", visual.ShownModel, "75 hair shows the model for up to 100");
        }

        [UnityTest]
        public IEnumerator HairTakenTowardAToolBitesThatSideAndTearsChunksOffTowardIt()
        {
            yield return Load();
            var visual = Pile("pg-pile-05");
            var center = visual.transform.position;
            var tool = center + new Vector3(2f, 0.5f, 0f);
            var field = Field();
            var chunksBefore = field.ChunkCount;
            for (var i = 0; i < 6; i++)
            {
                HairField.AddPull(tool, 1f, 2.5f);
                _session.Hair.Remove(new ZoneId("pg-pile-05"), 10);
                yield return null;
            }

            Assert.Greater(visual.DeepestBite, 0.3f, "taking 60 of 300 hair left no bite");
            // A pile holding strands sheds them; one without tears fur chunks off.
            var shed = field.StrandCounts();
            Assert.IsTrue(field.ChunkCount > chunksBefore || shed.Free + shed.Gone > 0, "no fur tore off, as chunks or strands");
            var biteWorld = System.Linq.Enumerable.Range(0, HairField.MaxBites).Where(b => visual.BiteDepth(b) > 0f).ToList();
            Assert.IsNotEmpty(biteWorld);
        }

        [UnityTest]
        public IEnumerator TheFieldDrawsAnyNumberOfPilesInTheSameFewDraws()
        {
            yield return Load();
            var field = Field();
            yield return null;
            var baseline = field.DrawCalls;
            var config = Resources.FindObjectsOfTypeAll<HairVisualConfig>()[0];
            var extra = new GameObject("ExtraPiles");
            for (var i = 0; i < 200; i++)
            {
                var go = new GameObject($"extra{i}");
                go.transform.SetParent(extra.transform, false);
                go.transform.position = Pile("pg-pile-04").transform.position + new Vector3((i % 20) * 0.2f, 0f, (i / 20) * 0.2f);
                var visual = go.AddComponent<HairPileVisual>();
                visual.Configure("pg-pile-04", config);
                visual.Bind(_session);
            }

            yield return null;
            yield return null;
            Assert.AreEqual(209, field.Registered);
            Assert.LessOrEqual(field.DrawCalls, baseline + 4, $"{field.DrawCalls} draws for 209 piles against {baseline} for 9");
            Object.Destroy(extra);
        }

        [UnityTest]
        public IEnumerator EachThresholdSwapsToTheNextSmallerModel()
        {
            yield return Load();
            var visual = Pile("pg-pile-05");
            var zone = new ZoneId("pg-pile-05");
            Assert.AreEqual("HairDrift", visual.ShownModel, "300 hair");
            var steps = new (double Remove, string Model)[] { (60, "HairHeap"), (150, "HairMound"), (50, "HairClump"), (32, "HairTuft") };
            foreach (var (remove, model) in steps)
            {
                _session.Hair.Remove(zone, remove);
                yield return Wait(1f);
                Assert.AreEqual(model, visual.ShownModel, $"{_session.Hair.Remaining(zone)} hair");
            }
        }

        [UnityTest]
        public IEnumerator AClearedPileIsNotDrawnAfterOneSecond()
        {
            yield return Load();
            var visual = Pile("pg-pile-03");
            Assert.IsTrue(visual.Visible);
            _session.Hair.DevClear(new ZoneId("pg-pile-03"));
            yield return Wait(1f);

            Assert.IsFalse(visual.Visible, "the field still draws a cleared pile");
            Assert.AreEqual("", Pile("pg-pile-03").ShownModel);
        }

        [UnityTest]
        public IEnumerator CarpetAlphaFallsAsItsHairFalls()
        {
            yield return Load();
            var config = ScriptableObject.CreateInstance<HairVisualConfig>();
            config.Configure(System.Array.Empty<HairPileModel>(), 8f, 0.03f);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var material = shader == null ? null : new Material(shader);
            var carpetObject = new GameObject("TestCarpet");
            carpetObject.transform.position = new Vector3(-3f, 0f, -4f);
            var carpet = carpetObject.AddComponent<HairCarpetVisual>();
            carpet.Configure("pg-pile-01", config, material);
            carpet.Bind(_session);
            var renderer = carpetObject.GetComponentInChildren<Renderer>();
            Assert.IsNotNull(renderer, "the carpet built no renderer");
            Assert.AreEqual(1f, carpet.CarpetAlpha, 0.001f);
            Assert.IsTrue(renderer.enabled);

            var zone = new ZoneId("pg-pile-01");
            _session.Hair.Remove(zone, 10);
            yield return Wait(1f);
            Assert.AreEqual(0.3f + (0.7f * 0.5f), carpet.CarpetAlpha, 0.01f);

            _session.Hair.DevClear(zone);
            yield return Wait(1f);
            Assert.AreEqual(0.3f, carpet.CarpetAlpha, 0.01f);
            Assert.IsFalse(renderer.enabled, "an empty carpet still renders");

            Object.Destroy(carpetObject);
            Object.Destroy(config);
            if (material != null)
            {
                Object.Destroy(material);
            }
        }
    }
}
