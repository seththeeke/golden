using System.Collections;
using System.Collections.Generic;
using Golden.Core.Collection;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Presentation.Equipment;
using Golden.Runtime.Root;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Equipment
{
    /// <summary>docs/specs/05-collection-and-equipment.md section 8: the held tool and its effects (the COL-4 cases); docs/specs/22-art-pipeline.md section 8: the hands and tweezers models.</summary>
    public sealed class CollectionEffectsTests
    {
        private const string PresentationAssembly = "Golden.Presentation";

        private GameSession _session = null!;
        private HeldToolView _view = null!;
        private CollectionEffects _effects = null!;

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
            _view = Object.FindAnyObjectByType<HeldToolView>();
            Assert.IsNotNull(_view, "no HeldToolView in the playground");
            _effects = _view.GetComponent<CollectionEffects>();
            Assert.IsNotNull(_effects, "HeldTool has no CollectionEffects");
        }

        private CollectionResult Pluck()
        {
            var request = new CollectionRequest(RequestKind.USE, 0, new ZoneId("pg-pile-02"), 1.0, System.Numerics.Vector3.Zero);
            return _session.Collection.Collect(request);
        }

        private static void AssertAllShown(Transform parent, int expected)
        {
            var renderers = parent.GetComponentsInChildren<Renderer>();
            Assert.AreEqual(expected, renderers.Length, $"{parent.name} renderers");
            foreach (var renderer in renderers)
            {
                Assert.IsTrue(renderer.enabled, $"{renderer.name} is hidden");
            }
        }

        [UnityTest]
        public IEnumerator HandsAndTweezersAreVisibleAtStart()
        {
            yield return Load();
            var hands = _view.transform.Find("Hands");
            Assert.IsNotNull(hands, "no Hands child");
            AssertAllShown(hands, 2);

            var tweezers = _view.transform.Find("Model/Tweezers");
            Assert.IsNotNull(tweezers, "no tweezers model");
            Assert.IsTrue(tweezers.gameObject.activeInHierarchy, "the tweezers model is not shown");
            AssertAllShown(tweezers, 2);
            Assert.IsNotNull(_view.ModelTip);
            Assert.AreEqual(3f, _view.ArmYawDegrees, 0.001f, "the tweezers start open");
        }

        [UnityTest]
        public IEnumerator TheHandsAndTweezersAreTheBlenderModels()
        {
            yield return Load();
            var hands = _view.transform.Find("Hands");
            Assert.IsNotNull(hands.Find("RightHand"), "no RightHand in the hands model");
            Assert.IsNotNull(hands.Find("LeftHand"), "no LeftHand in the hands model");
            Assert.IsNotNull(hands.Find("RightHand").GetComponent<SkinnedMeshRenderer>(), "the right hand has no blend shapes");
            var tweezers = _view.transform.Find("Model/Tweezers");
            Assert.IsNotNull(tweezers.Find("ArmLeft"));
            Assert.IsNotNull(tweezers.Find("ArmRight"));
            Assert.AreSame(tweezers.Find("ModelTip"), _view.ModelTip);
            Assert.AreEqual(new Vector3(0f, 0.03f, 0.18f), _view.ModelTip!.localPosition, "ModelTip moved");
            foreach (var renderer in _view.GetComponentsInChildren<Renderer>(true))
            {
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, renderer.shadowCastingMode, $"{renderer.name} casts shadows");
            }

            Assert.AreEqual(0f, _view.PinchWeight, 0.001f, "the grip starts open");
        }

        [UnityTest]
        public IEnumerator ThePinchClosesTheGripAndPushesTheHandWithTheTweezers()
        {
            yield return Load();
            var rightHand = _view.transform.Find("Hands/RightHand");
            var model = _view.transform.Find("Model");
            Pluck();
            var waited = 0f;
            var tightest = 0f;
            var pushed = false;
            while (waited < 0.25f)
            {
                yield return null;
                waited += Time.deltaTime;
                tightest = Mathf.Max(tightest, _view.PinchWeight);
                Assert.AreEqual(model.localPosition.z, rightHand.localPosition.z, 1e-5f, "the hand let go of the tweezers");
                pushed |= rightHand.localPosition.z > 0.01f;
            }

            Assert.AreEqual(100f, tightest, 0.5f, "the grip never closed");
            Assert.IsTrue(pushed, "the hand did not push with the tweezers");
            Assert.AreEqual(0f, _view.PinchWeight, 0.001f, "the grip did not open again");
            Assert.AreEqual(0f, rightHand.localPosition.z, 1e-5f);
        }

        [UnityTest]
        public IEnumerator AMissedClickPinchesWithoutAStrand()
        {
            yield return Load();
            var result = _session.Collection.Collect(new CollectionRequest(RequestKind.USE, 0, null, 0, System.Numerics.Vector3.Zero));
            Assert.AreEqual(CollectionOutcome.NO_TARGET, result.Outcome);
            Assert.IsTrue(_view.IsPinching, "a click on nothing did not pinch");
            Assert.AreEqual(0, _effects.ActiveEffectCount, "a missed click launched a strand");
        }

        [UnityTest]
        public IEnumerator ClickShowsOneStrandAndPinchesTheArms()
        {
            yield return Load();
            var result = Pluck();
            Assert.AreEqual(CollectionOutcome.COLLECTED, result.Outcome);
            Assert.AreEqual(1, _effects.ActiveEffectCount, "one touched zone launches one strand");
            Assert.IsTrue(_view.IsPinching);

            var waited = 0f;
            var closest = _view.ArmYawDegrees;
            while (waited < 0.25f)
            {
                yield return null;
                waited += Time.deltaTime;
                closest = Mathf.Min(closest, _view.ArmYawDegrees);
            }

            Assert.AreEqual(-2.1f, closest, 0.01f, "the arms never closed");
            Assert.IsFalse(_view.IsPinching, "the arms did not open within 0.25 s");
            Assert.AreEqual(3f, _view.ArmYawDegrees, 0.001f);

            yield return null;
            Assert.AreEqual(0, _effects.ActiveEffectCount, "the strand did not hide after 0.25 s");
        }

        [UnityTest]
        public IEnumerator CollectionWorksWithEveryPresentationComponentDisabled()
        {
            yield return Load();
            var disabled = new List<MonoBehaviour>();
            foreach (var rootObject in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (var behaviour in rootObject.GetComponentsInChildren<MonoBehaviour>())
                {
                    if (behaviour.enabled && behaviour.GetType().Assembly.GetName().Name == PresentationAssembly)
                    {
                        behaviour.enabled = false;
                        disabled.Add(behaviour);
                    }
                }
            }

            Assert.IsNotEmpty(disabled);
            var zone = new ZoneId("pg-pile-02");
            var before = _session.Hair.Remaining(zone);
            var result = Pluck();
            yield return null;

            Assert.AreEqual(CollectionOutcome.COLLECTED, result.Outcome);
            Assert.AreEqual(before - 2, _session.Hair.Remaining(zone), 1e-9);
            Assert.AreEqual(0, _effects.ActiveEffectCount, "a disabled effects component launched a strand");
            Assert.IsFalse(_view.IsPinching, "a disabled view pinched");
            foreach (var renderer in _view.GetComponentsInChildren<Renderer>(true))
            {
                Assert.IsFalse(renderer.enabled, $"{renderer.name} shows while presentation is disabled");
            }

            foreach (var behaviour in disabled)
            {
                behaviour.enabled = true;
            }

            yield return null;
            AssertAllShown(_view.transform.Find("Hands"), 2);
        }
    }
}
