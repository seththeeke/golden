using System.Linq;
using Golden.Core.Boss;
using Golden.Core.Persistence;
using Golden.Core.Services.Fakes;
using Golden.Core.Session;
using Golden.Core.Testing;
using Golden.Core.Tests.Support;
using NUnit.Framework;
using static Golden.Core.Tests.Boss.BossFixture;

namespace Golden.Core.Tests.Boss
{
    /// <summary>docs/specs/27-final-boss.md rule 3.9.1: Goldie's concession completes the campaign.</summary>
    public sealed class VictoryTests
    {
        private InMemorySaveStorage _storage = null!;
        private GameSession _session = null!;
        private EventRecorder _events = null!;

        [SetUp]
        public void Create()
        {
            _storage = new InMemorySaveStorage();
            _session = TestDefinitions.Session(TestDefinitions.BossGame(), TestDefinitions.Services(storage: _storage));
            _events = new EventRecorder(_session.Events).Track<BossVictory>().Track<GameSaved>().Track<BossStepChanged>();
        }

        [Test]
        public void ConcedingCompletesTheCampaignSavesWithVictoryAndStopsPlaytime()
        {
            Begin(_session);
            WaitThroughStep(_session);
            TickFor(_session, 1);
            _session.Boss.DevWinPhase();
            _session.Boss.DevWinPhase();
            _session.Boss.DevWinPhase();
            Assert.AreEqual(BossStep.CONCEDE, _session.Boss.Step);
            var concededAt = _session.State.ActivePlaytimeSeconds;
            Assert.AreEqual(3, concededAt);
            Assert.AreEqual(GoldieAction.SHRINK, _session.Boss.Goldie.Action);
            Assert.AreEqual(6, _session.Boss.Goldie.Scale);
            TickFor(_session, 1);
            Assert.AreEqual(3.5, _session.Boss.Goldie.Scale, 1e-9);
            TickFor(_session, 1);
            Assert.AreEqual(GoldieAction.BELLY_UP, _session.Boss.Goldie.Action);
            Assert.AreEqual(1, _session.Boss.Goldie.Scale);
            Assert.IsFalse(_session.State.Boss.CampaignComplete);
            TickFor(_session, 1);

            Assert.IsTrue(_session.State.Boss.CampaignComplete);
            Assert.AreEqual(concededAt, _session.State.ActivePlaytimeSeconds);
            Assert.AreEqual(new BossVictory(concededAt), _events.Of<BossVictory>().Single());
            Assert.AreEqual(new GameSaved("test-level", SaveTrigger.VICTORY), _events.Of<GameSaved>().Single());
            Assert.AreEqual(GoldieAction.ASLEEP, _session.Boss.Goldie.Action);
            Assert.AreEqual(Battle.FinalBedPoint, _session.Boss.Goldie.Position);

            TickFor(_session, 10);
            Assert.AreEqual(concededAt, _session.State.ActivePlaytimeSeconds);
            var saved = SaveJson.ToSaveData(SaveMigrations.Migrate(SaveJson.Parse(_storage.Read("test-level")!)));
            Assert.IsTrue(saved.Boss.CampaignComplete);
            Assert.AreEqual(1, saved.Boss.Attempts);
            Assert.AreEqual(concededAt, saved.ActivePlaytimeSeconds);
        }

        [Test]
        public void ACompleteCampaignRefusesTryBegin()
        {
            _session.Boss.DevCompleteCampaign();
            Assert.AreEqual(BossRefusal.COMPLETE, _session.Boss.TryBegin(BesideBed));
            Assert.AreEqual(BossStep.IDLE, _session.Boss.Step);
        }

        [Test]
        public void ALoadedCompleteCampaignShowsGoldieAsleepAndAddsNoPlaytime()
        {
            _session.Tick(5);
            _session.Boss.DevCompleteCampaign();
            var loaded = new GameSession(_session.Definition, _session.State, TestDefinitions.Services());
            Assert.AreEqual(GoldieAction.ASLEEP, loaded.Boss.Goldie.Action);
            Assert.AreEqual(Battle.FinalBedPoint, loaded.Boss.Goldie.Position);
            loaded.Tick(30);
            Assert.AreEqual(5, loaded.State.ActivePlaytimeSeconds);
            Assert.AreEqual(BossRefusal.COMPLETE, loaded.Boss.Check(BesideBed));
        }
    }
}
