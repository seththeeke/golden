using System;
using System.Linq;
using System.Numerics;
using Golden.Core.Boss;
using Golden.Core.Session;
using Golden.Core.Tests.Support;
using NUnit.Framework;
using static Golden.Core.Tests.Boss.BossFixture;

namespace Golden.Core.Tests.Boss
{
    /// <summary>docs/specs/27-final-boss.md section 8: a scripted player in pure C# plays the whole battle of <see cref="Golden.Core.Testing.TestDefinitions.BossGame"/>.</summary>
    public sealed class BossSimulationTests
    {
        private const double Tick = 0.0625;

        /// <summary>The scripted player: each tick it walks at the level's walk speed toward the nearest boss pile and, in range, collects it with the particle obliterator, the top tool the collection system holds. Returns the seconds played.</summary>
        private static double Play(GameSession session, bool collects)
        {
            session.Loadout.Grant(Obliterator);
            var player = BesideBed;
            session.Boss.SetPlayer(player, Vector3.Zero);
            Assert.AreEqual(BossRefusal.NONE, session.Boss.TryBegin(player));
            var walk = session.Definition.Player.WalkSpeedMetersPerSecond;
            var seconds = 0.0;
            while (session.Boss.Step != BossStep.IDLE)
            {
                var velocity = Vector3.Zero;
                var nearest = session.BossHair.Piles.OrderBy(p => Flat(p.Center, player)).FirstOrDefault();
                if (collects && nearest != null && !session.Boss.MovementLocked)
                {
                    var distance = Flat(nearest.Center, player);
                    if (distance > session.Collection.EffectiveRangeMeters)
                    {
                        var direction = Vector3.Normalize(new Vector3(nearest.Center.X - player.X, 0, nearest.Center.Z - player.Z));
                        velocity = direction * (float)walk;
                        player += velocity * (float)Math.Min(Tick, (distance - 1) / walk);
                    }
                    else
                    {
                        session.Collection.Collect(AreaHold(nearest.Center, Tick));
                    }
                }

                session.Boss.SetPlayer(player, velocity);
                session.Tick(Tick);
                seconds += Tick;
                if (seconds > 1000)
                {
                    Assert.Fail("The battle never ended.");
                }
            }

            return seconds;
        }

        [Test]
        public void AScriptedPlayerWithTheTopToolBeatsEveryPhase()
        {
            var session = NewSession();
            var events = new EventRecorder(session.Events).Track<BossPhaseWon>().Track<BossAttemptLost>().Track<BossVictory>();
            Play(session, true);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, events.Of<BossPhaseWon>().Select(e => e.Phase).ToArray());
            CollectionAssert.IsEmpty(events.Of<BossAttemptLost>());
            Assert.AreEqual(1, events.Of<BossVictory>().Count);
            Assert.IsTrue(session.State.Boss.CampaignComplete);
            Assert.Greater(session.State.Lifetime.BossHairCollected, 0);
            Assert.AreEqual(0, session.State.Lifetime.HairCollected);
            Assert.AreEqual(0, session.Container.ContentsHair);
            Assert.AreEqual(0, session.Economy.BalanceCoins);
        }

        [Test]
        public void APlayerWhoNeverCollectsLosesPhaseOneAtItsTimeLimit()
        {
            var session = NewSession();
            var events = new EventRecorder(session.Events).Track<BossAttemptLost>();
            var seconds = Play(session, false);
            var boss = Battle;
            Assert.AreEqual(boss.Intro.StrollSeconds + boss.Intro.LookSeconds + boss.Intro.BarkSeconds + boss.Run.TimeLimitSeconds, seconds, 1e-9);
            CollectionAssert.AreEqual(new[] { new BossAttemptLost(1) }, events.Recorded);
            Assert.IsFalse(session.State.Boss.CampaignComplete);
        }
    }
}
