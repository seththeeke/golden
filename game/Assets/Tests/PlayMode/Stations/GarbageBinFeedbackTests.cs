using System.Collections;
using Golden.Core.Economy;
using Golden.Core.Session;
using Golden.Presentation.Stations;
using Golden.Runtime.Root;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Stations
{
    /// <summary>docs/specs/07-economy-and-disposal.md rule 3.4.3: the bin's deposit feedback.</summary>
    public sealed class GarbageBinFeedbackTests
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

        [UnityTest]
        public IEnumerator DepositFlipsTheLidAndFloatsTheCoins()
        {
            yield return Load();
            var bin = GameObject.Find("Stations/GarbageBin");
            Assert.IsNotNull(bin, "no Stations/GarbageBin");
            var feedback = bin.GetComponent<GarbageBinFeedback>();
            Assert.IsNotNull(feedback, "the bin has no GarbageBinFeedback");
            Assert.IsFalse(feedback.IsAnimating);

            _session.Container.DevFill();
            var result = _session.Economy.Deposit();
            Assert.AreEqual(DepositOutcome.DEPOSITED, result.Outcome);
            Assert.IsTrue(feedback.IsAnimating);
            Assert.AreEqual("+10.0", feedback.LastFloatingText);

            var waited = 0f;
            var widest = 0f;
            while (waited < 0.4f)
            {
                yield return null;
                waited += Time.deltaTime;
                widest = Mathf.Max(widest, feedback.LidAngleDegrees);
            }

            Assert.AreEqual(100f, widest, 10f, "the lid did not open to 100 degrees");

            yield return Wait(0.7f);
            Assert.IsFalse(feedback.IsAnimating, "the feedback still runs after 1.1 s");
            Assert.AreEqual(0f, feedback.LidAngleDegrees, 0.001f, "the lid did not close");
        }
    }
}
