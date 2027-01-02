using System;
using System.Numerics;
using Golden.Core.Ids;
using Golden.Core.Persistence;
using Golden.Core.Scenarios;
using Golden.Core.Services.Fakes;
using Golden.Core.Session;
using Golden.Core.Testing;
using NUnit.Framework;

namespace Golden.Core.Tests.Scenarios
{
    public sealed class ScenarioRunnerTests
    {
        private const double Frame = 1.0 / 60;
        private const int MaxFrames = 60 * 120;
        private SimulationScenarioWorld _world = null!;

        [SetUp]
        public void Create()
        {
            _world = new SimulationScenarioWorld(TestDefinitions.Game());
        }

        private GameSession Session => _world.Session;

        private static Scenario Steps(params string[] steps) => ScenarioParser.Parse("{ \"name\": \"test\", \"steps\": [" + string.Join(",", steps) + "] }");

        private static ScenarioRunner Run(IScenarioWorld world, params string[] steps) => Run(world, out _, steps);

        private static ScenarioRunner Run(IScenarioWorld world, out int frames, params string[] steps)
        {
            var runner = new ScenarioRunner(Steps(steps), world);
            frames = 0;
            while (runner.Update(Frame) == StepStatus.RUNNING)
            {
                frames++;
                Assert.Less(frames, MaxFrames, "the scenario did not finish");
            }

            return runner;
        }

        private ScenarioRunner Passes(params string[] steps)
        {
            var runner = Run(_world, steps);
            Assert.AreEqual(-1, runner.FailedStepIndex, runner.FailureDetail);
            Assert.AreEqual(StepStatus.PASSED, runner.Update(Frame));
            Assert.AreEqual(string.Empty, runner.FailureDetail);
            return runner;
        }

        private ScenarioRunner Fails(int stepIndex, string detail, params string[] steps) => Fails(_world, stepIndex, detail, steps);

        private static ScenarioRunner Fails(IScenarioWorld world, int stepIndex, string detail, params string[] steps)
        {
            var runner = Run(world, steps);
            Assert.AreEqual(StepStatus.FAILED, runner.Update(Frame));
            Assert.AreEqual(stepIndex, runner.FailedStepIndex, runner.FailureDetail);
            StringAssert.Contains(detail, runner.FailureDetail);
            return runner;
        }

        private static string Target(string zone) => $"{{\"op\":\"target\",\"zone\":\"{zone}\"}}";

        private static string Click(int count) => $"{{\"op\":\"click\",\"count\":{count}}}";

        private static string Hold(double seconds) => $"{{\"op\":\"hold\",\"seconds\":{seconds.ToString(System.Globalization.CultureInfo.InvariantCulture)}}}";

        private static string Expect(string path, string cmp, string value) => $"{{\"op\":\"expect\",\"path\":\"{path}\",\"cmp\":\"{cmp}\",\"value\":{value}}}";

        private static string Measure(string label) => $"{{\"op\":\"measureRate\",\"label\":\"{label}\"}}";

        private static string Ratio(string numerator, string denominator, double min) =>
            $"{{\"op\":\"expectRatio\",\"numerator\":\"{numerator}\",\"denominator\":\"{denominator}\",\"min\":{min.ToString(System.Globalization.CultureInfo.InvariantCulture)}}}";

        private void Own(string tool)
        {
            Session.Loadout.Grant(new EquipmentId(tool));
        }

        [Test]
        public void TheConstructorRejectsNullArguments()
        {
            Assert.Throws<ArgumentNullException>(() => new ScenarioRunner(null!, _world));
            Assert.Throws<ArgumentNullException>(() => new ScenarioRunner(Steps(), null!));
            Assert.Throws<ArgumentNullException>(() => new SimulationScenarioWorld(null!));
        }

        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void UpdateRejectsABadDelta(double delta)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ScenarioRunner(Steps(), _world).Update(delta));
        }

        [Test]
        public void AnEmptyScenarioPassesAtTheFirstUpdate()
        {
            var runner = new ScenarioRunner(Steps(), _world);
            Assert.AreEqual(StepStatus.PASSED, runner.Update(Frame));
            Assert.AreEqual(-1, runner.FailedStepIndex);
        }

        [Test]
        public void NewGameStartsAFreshSessionAndDeletesTheSave()
        {
            var old = Session;
            Session.Economy.DevSetCoins(5);
            Session.Saves.SaveNow(SaveTrigger.MANUAL);
            Passes("{\"op\":\"walkTo\",\"x\":3,\"z\":4}", "{\"op\":\"newGame\"}", Expect("wallet.balanceCoins", "==", "0"));
            Assert.AreNotSame(old, Session);
            Assert.AreEqual(Vector3.Zero, _world.PlayerPosition);
            Assert.IsNull(Session.Services.SaveStorage.Read("test-level"));
            Fails(1, "use 1 of 1", "{\"op\":\"newGame\"}", Click(1));
        }

        [Test]
        public void CollectFindsAddsEveryWaitingFindToTheBalance()
        {
            Session.Finds.DevSpawn(Golden.Core.Finds.FindKind.COIN, new ZoneId("zone-a"));
            Session.Finds.DevSpawn(Golden.Core.Finds.FindKind.BUNDLE, new ZoneId("zone-a"));
            Passes("{\"op\":\"collectFinds\"}", Expect("wallet.balanceCoins", "==", "11"), "{\"op\":\"collectFinds\"}");
            CollectionAssert.IsEmpty(Session.Finds.Pending);
        }

        [Test]
        public void CollectFindsFailsWhileTheSessionIsPaused()
        {
            var find = Session.Finds.DevSpawn(Golden.Core.Finds.FindKind.COIN, new ZoneId("zone-a"));
            Session.Paused = true;
            Fails(0, $"collectFinds could not collect find {find.Id}", "{\"op\":\"collectFinds\"}");
        }

        [Test]
        public void NewGameFailsWhenTheWorldFails()
        {
            Fails(new ScriptedWorld(_world) { NewGameResult = StepStatus.FAILED }, 0, "NEW_GAME failed", "{\"op\":\"newGame\"}");
        }

        [Test]
        public void WalkToAPointKeepsThePlayerHeight()
        {
            Passes("{\"op\":\"walkTo\",\"x\":1.5,\"z\":-2}");
            Assert.AreEqual(new Vector3(1.5f, 0, -2), _world.PlayerPosition);
        }

        [Test]
        public void WalkToAZoneStopsAtRadiusPlusHalfAMeterTowardThePlayer()
        {
            Passes("{\"op\":\"walkTo\",\"zone\":\"zone-a\"}");
            Assert.AreEqual(new Vector3(0, 0, 3.5f), _world.PlayerPosition);
            Passes("{\"op\":\"walkTo\",\"x\":8,\"z\":5}", "{\"op\":\"walkTo\",\"zone\":\"zone-b\"}");
            Assert.AreEqual(new Vector3(5.5f, 0, 5), _world.PlayerPosition);
        }

        [Test]
        public void WalkToAZoneFromItsCenterApproachesFromTheSouth()
        {
            Passes("{\"op\":\"walkTo\",\"x\":0,\"z\":5}", "{\"op\":\"walkTo\",\"zone\":\"zone-a\"}");
            Assert.AreEqual(new Vector3(0, 0, 3.5f), _world.PlayerPosition);
        }

        [Test]
        public void WalkToAStationStopsOneAndAHalfMetersInFrontTowardThePlayer()
        {
            Passes("{\"op\":\"walkTo\",\"x\":3,\"z\":0}", "{\"op\":\"walkTo\",\"station\":\"garbage-bin\"}");
            Assert.AreEqual(new Vector3(1.5f, 0, 0), _world.PlayerPosition);
            Passes("{\"op\":\"walkTo\",\"station\":\"pantry\"}");
        }

        [Test]
        public void WalkToFailsForAnUnknownZoneOrStation()
        {
            Fails(0, "KeyNotFoundException", "{\"op\":\"walkTo\",\"zone\":\"zone-z\"}");
            Create();
            Fails(0, "There is no station fridge", "{\"op\":\"walkTo\",\"station\":\"fridge\"}");
        }

        [Test]
        public void WalkToFailsAfterThirtySecondsWithoutArriving()
        {
            var runner = Fails(new ScriptedWorld(_world) { WalkResult = StepStatus.RUNNING }, 0, "did not pass within 30 s", "{\"op\":\"walkTo\",\"x\":1,\"z\":1}");
            Assert.AreEqual(0, runner.FailedStepIndex);
        }

        [Test]
        public void TargetAimsLaterClicksAtTheZone()
        {
            Passes(Target("zone-b"), Click(1), Expect("zones.zone-b", "==", "198"), Expect("zones.zone-a", "==", "100"));
        }

        [Test]
        public void TargetFailsForAZoneTheLevelDoesNotHold()
        {
            Fails(0, "The level has no zone zone-z", Target("zone-z"));
        }

        /// <summary>At 1/60 s updates the cooldown keeps a residue of about 1e-17 s after 15 frames, so each tweezers click takes 16 frames (7.5 hair per second, not 8).</summary>
        [Test]
        public void ClickUsesTheToolAtItsFastestRate()
        {
            var runner = Run(_world, out var frames, Target("zone-a"), Measure("tweezers"), Click(20), Expect("container.contentsHair", "==", "40"));
            Assert.AreEqual(-1, runner.FailedStepIndex, runner.FailureDetail);
            Assert.AreEqual(320, frames);
            Assert.AreEqual(40 / (frames * Frame), runner.Rates["tweezers"], 1e-9);
            Assert.AreEqual(7.5, runner.Rates["tweezers"], 1e-6);
        }

        [Test]
        public void ClickFailsWhenAUseDoesNotCollect()
        {
            Fails(0, "use 1 of 3 did not collect", Click(3));
            Create();
            Session.Container.DevFill();
            Fails(1, "use 1 of 2 did not collect", Target("zone-a"), Click(2));
            Create();
            Session.Hair.DevClear(new ZoneId("zone-a"));
            Fails(1, "use 1 of 1", Target("zone-a"), Click(1));
        }

        [Test]
        public void ClickFailsAfterTwoSecondsPerClick()
        {
            Fails(new ScriptedWorld(_world) { UseResult = StepStatus.RUNNING }, 1, "did not pass within 6 s", Target("zone-a"), Click(3));
        }

        [Test]
        public void ClickWithAToolWithoutCooldownUsesOncePerUpdate()
        {
            _world = new SimulationScenarioWorld(TestDefinitions.DevGame());
            Own("mjolnir");
            var runner = Run(_world, out var frames, Target("zone-a"), Click(1), Expect("zones.zone-a", "==", "0"));
            Assert.AreEqual(-1, runner.FailedStepIndex, runner.FailureDetail);
            Assert.AreEqual(0, frames);
        }

        [Test]
        public void HoldRunsTheHoldToolForItsSeconds()
        {
            Own("handheld-vacuum");
            var runner = Run(_world, out var frames, Target("zone-b"), Measure("vacuum"), Hold(1), Expect("container.contentsHair", "==", "30"));
            Assert.AreEqual(-1, runner.FailedStepIndex, runner.FailureDetail);
            Assert.AreEqual(60, frames);
            Assert.AreEqual(30, runner.Rates["vacuum"], 1e-6);
            Assert.IsFalse(Session.Collection.IsCollecting);
        }

        [Test]
        public void HoldKeepsRunningWhileTheContainerIsFull()
        {
            Own("handheld-vacuum");
            Session.Container.DevFill();
            Passes(Target("zone-a"), Hold(0.5));
        }

        [Test]
        public void HoldFailsWhenAFrameDoesNotCollectAndEndsTheHold()
        {
            Own("handheld-vacuum");
            Fails(1, "the hold frame did not collect", Target("zone-a"), Hold(5));
            Assert.IsFalse(Session.Collection.IsCollecting);
            Create();
            Own("handheld-vacuum");
            Fails(0, "the hold frame did not collect", Hold(1));
            Create();
            Fails(1, "ArgumentException", Target("zone-a"), Hold(1));
        }

        [Test]
        public void HoldFailsTwoSecondsAfterItsSecondsWhenItDoesNotEnd()
        {
            Own("handheld-vacuum");
            Fails(new ScriptedWorld(_world) { EndHoldResult = StepStatus.RUNNING }, 1, "did not pass within 3 s", Target("zone-b"), Hold(1));
        }

        [Test]
        public void CollectUntilFullFillsTheContainerWithAClickTool()
        {
            var runner = Run(_world, Target("zone-b"), Measure("fill"), "{\"op\":\"collectUntilFull\",\"maxSeconds\":60}", Expect("container.contentsHair", "==", "100"));
            Assert.AreEqual(-1, runner.FailedStepIndex, runner.FailureDetail);
            Assert.That(runner.Rates["fill"], Is.InRange(7.5, 8.0));
        }

        [Test]
        public void CollectUntilFullFillsTheContainerWithAHoldTool()
        {
            Own("handheld-vacuum");
            Passes(Target("zone-b"), "{\"op\":\"collectUntilFull\",\"maxSeconds\":5}", Expect("container.contentsHair", "==", "100"), Expect("zones.zone-b", "==", "100"));
            Assert.IsFalse(Session.Collection.IsCollecting);
        }

        [Test]
        public void CollectUntilFullPassesAtOnceWhenFull()
        {
            Session.Container.DevFill();
            var runner = Passes(Measure("none"), "{\"op\":\"collectUntilFull\",\"maxSeconds\":1}");
            Assert.AreEqual(0, runner.Rates["none"]);
        }

        [Test]
        public void CollectUntilFullFailsAfterMaxSeconds()
        {
            Fails(1, "did not pass within 5 s", Target("zone-b"), "{\"op\":\"collectUntilFull\",\"maxSeconds\":5}");
        }

        [Test]
        public void CollectUntilFullFailsWhenAUseOrAHoldFrameDoesNotCollect()
        {
            Fails(0, "use 1 did not collect", "{\"op\":\"collectUntilFull\",\"maxSeconds\":5}");
            Create();
            Own("handheld-vacuum");
            Session.Hair.Remove(new ZoneId("zone-a"), 60);
            Fails(1, "the hold frame did not collect", Target("zone-a"), "{\"op\":\"collectUntilFull\",\"maxSeconds\":10}");
            Assert.IsFalse(Session.Collection.IsCollecting);
        }

        [Test]
        public void CollectUntilFullWaitsWhileAUseIsPending()
        {
            Passes(Target("zone-b"), "{\"op\":\"collectUntilFull\",\"maxSeconds\":60}");
            Create();
            Fails(new ScriptedWorld(_world) { UseResult = StepStatus.RUNNING }, 1, "did not pass within 1 s", Target("zone-b"), "{\"op\":\"collectUntilFull\",\"maxSeconds\":1}");
        }

        [Test]
        public void InteractGarbageBinDepositsAndPantryDoesNothing()
        {
            Session.State.Container.ContentsHair = 50;
            Passes("{\"op\":\"interact\",\"station\":\"garbage-bin\"}", Expect("wallet.balanceCoins", "==", "5"), Expect("container.contentsHair", "==", "0"),
                "{\"op\":\"interact\",\"station\":\"pantry\"}", "{\"op\":\"interact\",\"station\":\"garbage-bin\"}", Expect("wallet.balanceCoins", "==", "5"));
        }

        [Test]
        public void InteractFailsForAnUnknownStation()
        {
            Fails(0, "interact fridge did not run", "{\"op\":\"interact\",\"station\":\"fridge\"}");
        }

        [Test]
        public void BuyPurchasesAnOffer()
        {
            Session.Economy.DevSetCoins(1);
            Passes("{\"op\":\"buy\",\"item\":\"lint-roller\"}", Expect("loadout.equipped", "==", "\"lint-roller\""), Expect("wallet.balanceCoins", "==", "0"));
        }

        [Test]
        public void BuyFailsWhenThePurchaseIsRefused()
        {
            Fails(0, "buy lint-roller was not purchased", "{\"op\":\"buy\",\"item\":\"lint-roller\"}");
        }

        [Test]
        public void EquipEquipsAnOwnedTool()
        {
            Own("lint-roller");
            Passes("{\"op\":\"equip\",\"equipment\":\"tweezers\"}", Expect("loadout.equipped", "==", "\"tweezers\""), "{\"op\":\"equip\",\"equipment\":\"tweezers\"}");
        }

        [Test]
        public void EquipFailsForAToolNotOwnedOrNotEquipped()
        {
            Fails(0, "handheld-vacuum is not equipped", "{\"op\":\"equip\",\"equipment\":\"handheld-vacuum\"}");
            Create();
            Fails(new ScriptedWorld(_world) { EquipResult = StepStatus.PASSED }, 0, "lint-roller is not equipped", "{\"op\":\"equip\",\"equipment\":\"lint-roller\"}");
        }

        [Test]
        public void SaveAndReloadBuildsANewSessionWithTheSameSave()
        {
            Session.Economy.DevSetCoins(3);
            var old = Session;
            Passes(Target("zone-a"), Click(2), "{\"op\":\"saveAndReload\"}", Expect("wallet.balanceCoins", "==", "3"), Expect("zones.zone-a", "==", "96"));
            Assert.AreNotSame(old, Session);
        }

        [Test]
        public void SaveAndReloadFailsWhenTheSaveCannotBeWritten()
        {
            ((InMemorySaveStorage)Session.Services.SaveStorage).FailWrites = true;
            Fails(0, "the reload failed", "{\"op\":\"saveAndReload\"}");
        }

        [Test]
        public void SaveAndReloadFailsWhenTheReloadedSaveDiffers()
        {
            Passes("{\"op\":\"saveAndReload\"}");
            Session.Economy.DevSetCoins(4);
            ((InMemorySaveStorage)Session.Services.SaveStorage).FailWrites = true;
            var runner = Fails(0, "the reloaded save differs at ", "{\"op\":\"saveAndReload\"}");
            StringAssert.Contains("wallet", runner.FailureDetail);
        }

        [Test]
        public void SaveAndReloadWaitsWhileTheWorldReloads()
        {
            Fails(new ScriptedWorld(_world) { ReloadResult = StepStatus.RUNNING }, 0, "did not pass within 30 s", "{\"op\":\"saveAndReload\"}");
        }

        [TestCase("wallet.balanceCoins", "==", "2")]
        [TestCase("wallet.balanceCoins", "==", "2.0000005")]
        [TestCase("wallet.balanceCoins", ">=", "2")]
        [TestCase("wallet.balanceCoins", ">=", "1")]
        [TestCase("wallet.balanceCoins", "<=", "2")]
        [TestCase("wallet.balanceCoins", "<=", "3")]
        [TestCase("wallet.balanceCoins", ">", "1.5")]
        [TestCase("wallet.balanceCoins", "<", "2.5")]
        [TestCase("container.contentsHair", "==", "0")]
        [TestCase("zones.zone-b", "==", "200")]
        [TestCase("schemaVersion", "==", "3")]
        [TestCase("loadout.equipped", "==", "\"tweezers\"")]
        [TestCase("container.containerId", "==", "\"small-bag\"")]
        [TestCase("wallet.balanceCoins", "==", "\"2\"")]
        public void ExpectPassesWhenTheComparisonHolds(string path, string cmp, string value)
        {
            Session.Economy.DevSetCoins(2);
            Passes(Expect(path, cmp, value));
        }

        [TestCase("wallet.balanceCoins", "==", "2.00001", "wallet.balanceCoins is 2, expected == 2.00001")]
        [TestCase("wallet.balanceCoins", ">=", "2.1", "expected >= 2.1")]
        [TestCase("wallet.balanceCoins", "<=", "1.9", "expected <= 1.9")]
        [TestCase("wallet.balanceCoins", ">", "2", "expected > 2")]
        [TestCase("wallet.balanceCoins", "<", "2", "expected < 2")]
        [TestCase("loadout.equipped", "==", "\"lint-roller\"", "loadout.equipped is \"tweezers\", expected == \"lint-roller\"")]
        [TestCase("loadout.equipped", ">=", "\"a\"", "strings support == only")]
        [TestCase("wallet.balanceCoins", "==", "\"two\"", "is a number, expected \"two\"")]
        [TestCase("wallet.missing", "==", "1", "no value at wallet.missing")]
        [TestCase("wallet.balanceCoins.deeper", "==", "1", "no value at wallet.balanceCoins.deeper")]
        [TestCase("zones.zone-z", "==", "1", "no value at zones.zone-z")]
        [TestCase("lastSavedAtUtc", "==", "1", "no value at lastSavedAtUtc")]
        [TestCase("loadout.owned", "==", "1", "loadout.owned is not a number or a string")]
        public void ExpectFailsWhenTheComparisonDoesNotHold(string path, string cmp, string value, string detail)
        {
            Session.Economy.DevSetCoins(2);
            Fails(0, detail, Expect(path, cmp, value));
        }

        [Test]
        public void ExpectBlockedComparesIsBlocking()
        {
            Passes("{\"op\":\"expectBlocked\",\"zone\":\"zone-a\",\"blocked\":true}");
            Fails(0, "zone-a blocks the player", "{\"op\":\"expectBlocked\",\"zone\":\"zone-a\",\"blocked\":false}");
            Session.Hair.DevClear(new ZoneId("zone-a"));
            Passes("{\"op\":\"expectBlocked\",\"zone\":\"zone-a\",\"blocked\":false}");
            Fails(0, "zone-a does not block the player", "{\"op\":\"expectBlocked\",\"zone\":\"zone-a\",\"blocked\":true}");
        }

        [Test]
        public void MeasureRateRecordsOnlyTheNextCollectionStep()
        {
            var runner = Passes(Target("zone-b"), Measure("first"), Expect("schemaVersion", "==", "3"), Click(2), Click(2));
            Assert.AreEqual(1, runner.Rates.Count);
            Assert.AreEqual(7.5, runner.Rates["first"], 1e-6);
        }

        [Test]
        public void ExpectRatioComparesTwoRecordedRates()
        {
            Session.Economy.DevSetCoins(1);
            var runner = Passes(
                Target("zone-b"), Measure("tweezers"), Click(4),
                "{\"op\":\"buy\",\"item\":\"lint-roller\"}", Measure("lint-roller"), Click(4),
                Ratio("lint-roller", "tweezers", 1.75));
            Assert.AreEqual(14.4, runner.Rates["lint-roller"], 1e-6);
            Assert.AreEqual(1.92, runner.Rates["lint-roller"] / runner.Rates["tweezers"], 1e-6);
        }

        [Test]
        public void ExpectRatioFailsBelowItsMinimumOrWithoutRates()
        {
            Fails(3, "tweezers / tweezers is 1, expected at least 1.5", Target("zone-b"), Measure("tweezers"), Click(1), Ratio("tweezers", "tweezers", 1.5));
            Create();
            Fails(0, "no rate recorded for a", Ratio("a", "b", 1));
            Create();
            Fails(3, "no rate recorded for b", Target("zone-b"), Measure("a"), Click(1), Ratio("a", "b", 1));
            Create();
            Session.Container.DevFill();
            Fails(2, "the rate of full is 0", Measure("full"), "{\"op\":\"collectUntilFull\",\"maxSeconds\":1}", Ratio("full", "full", 1));
        }

        [Test]
        public void TheRunnerStopsAtTheFirstFailure()
        {
            var runner = Fails(1, "wallet.balanceCoins is 0", Expect("wallet.balanceCoins", "==", "0"), Expect("wallet.balanceCoins", "==", "7"), Target("zone-a"), Click(1));
            for (var i = 0; i < 60; i++)
            {
                Assert.AreEqual(StepStatus.FAILED, runner.Update(Frame));
            }

            Assert.AreEqual(100, Session.Hair.Remaining(new ZoneId("zone-a")));
            Assert.AreEqual(1, runner.FailedStepIndex);
        }

        [Test]
        public void TheSimulationWorldReportsCooldownAndUnknownStations()
        {
            _world.SetTarget(new ZoneId("zone-a"));
            Assert.AreEqual(StepStatus.PASSED, _world.Use());
            Assert.AreEqual(StepStatus.RUNNING, _world.Use());
            Assert.AreEqual(StepStatus.FAILED, _world.Interact("fridge"));
            Assert.Throws<ArgumentException>(() => _world.StationPosition("fridge"));
            Assert.AreEqual(Vector3.Zero, _world.StationPosition("pantry"));
        }

        /// <summary>Delegates to a simulation world, with results forced where a test sets them.</summary>
        private sealed class ScriptedWorld : IScenarioWorld
        {
            private readonly SimulationScenarioWorld _inner;

            public ScriptedWorld(SimulationScenarioWorld inner)
            {
                _inner = inner;
            }

            public StepStatus? NewGameResult { get; set; }

            public StepStatus? WalkResult { get; set; }

            public StepStatus? UseResult { get; set; }

            public StepStatus? EndHoldResult { get; set; }

            public StepStatus? EquipResult { get; set; }

            public StepStatus? ReloadResult { get; set; }

            public GameSession Session => _inner.Session;

            public Vector3 PlayerPosition => _inner.PlayerPosition;

            public void Advance(double deltaSeconds) => _inner.Advance(deltaSeconds);

            public StepStatus NewGame() => NewGameResult ?? _inner.NewGame();

            public StepStatus WalkTo(Vector3 destination) => WalkResult ?? _inner.WalkTo(destination);

            public void SetTarget(ZoneId zone) => _inner.SetTarget(zone);

            public StepStatus Use() => UseResult ?? _inner.Use();

            public StepStatus HoldFrame(bool held) => !held && EndHoldResult.HasValue ? EndHoldResult.Value : _inner.HoldFrame(held);

            public StepStatus Interact(string stationId) => _inner.Interact(stationId);

            public StepStatus Buy(CatalogItemId item) => _inner.Buy(item);

            public StepStatus Equip(EquipmentId equipment) => EquipResult ?? _inner.Equip(equipment);

            public StepStatus SaveAndReload() => ReloadResult ?? _inner.SaveAndReload();

            public StepStatus CheckBlocked(ZoneId zone, bool blocked, out string detail) => _inner.CheckBlocked(zone, blocked, out detail);

            public Vector3 StationPosition(string stationId) => _inner.StationPosition(stationId);
        }
    }
}
