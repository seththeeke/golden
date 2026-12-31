using System.Collections;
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

        [UnityTest]
        public IEnumerator AFullPileShowsTheModelForItsHairAndCoversItsZone()
        {
            yield return Load();
            var visual = Pile("pg-pile-04");
            Assert.AreEqual(5, visual.ModelCount, "one instance per pile model");
            Assert.AreEqual("HairHeap", visual.ShownModel, "150 hair shows the model for up to 250");
            Assert.AreEqual(1.5f, visual.FootprintRadius, 0.001f, "a full pile covers its 1.5 m zone");
            var shown = 0;
            foreach (var renderer in Zone("pg-pile-04").GetComponentsInChildren<Renderer>(true))
            {
                shown += renderer.enabled ? 1 : 0;
            }

            Assert.AreEqual(1, shown, "only the shown model draws");
            foreach (var renderer in Zone("pg-pile-04").GetComponentsInChildren<Renderer>(true))
            {
                foreach (var material in renderer.sharedMaterials)
                {
                    Assert.AreEqual("Golden/CartoonFur", material.shader.name, $"{renderer.name} {material.name}");
                }
            }
        }

        [UnityTest]
        public IEnumerator RemovingHalfShrinksThePileAndSwapsTheModelWithinOneSecond()
        {
            yield return Load();
            var visual = Pile("pg-pile-04");
            _session.Hair.Remove(new ZoneId("pg-pile-04"), 75);
            yield return Wait(1f);

            Assert.AreEqual(0.5f, visual.DisplayedFraction, 0.01f);
            Assert.AreEqual(1.5f * Mathf.Sqrt(0.5f), visual.FootprintRadius, 0.01f);
            Assert.AreEqual("HairMound", visual.ShownModel, "75 hair shows the model for up to 100");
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
        public IEnumerator ClearedZoneShowsNoRendererAfterOneSecond()
        {
            yield return Load();
            var zone = Zone("pg-pile-03");
            var renderers = zone.GetComponentsInChildren<Renderer>(true);
            Assert.IsNotEmpty(renderers, "the pile built no renderers");

            _session.Hair.DevClear(new ZoneId("pg-pile-03"));
            yield return Wait(1f);

            foreach (var renderer in zone.GetComponentsInChildren<Renderer>(true))
            {
                Assert.IsFalse(renderer.enabled, $"{renderer.name} is still enabled");
            }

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
