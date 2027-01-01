using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Golden.Core.Boss;
using Golden.Core.Definitions;
using Golden.Core.Doors;
using Golden.Core.Ids;
using Golden.Core.Testing;
using NUnit.Framework;

namespace Golden.Core.Tests.Boss
{
    /// <summary>docs/specs/27-final-boss.md section 4 item 6: the validator's boss rules.</summary>
    public sealed class BossValidatorTests
    {
        private static IReadOnlyList<ConfigProblem> Problems(Func<BossDefinition, BossDefinition> change) => ConfigValidator.Validate(BossFixture.With(change));

        [Test]
        public void TheTestBossIsValid()
        {
            CollectionAssert.IsEmpty(ConfigValidator.Validate(TestDefinitions.BossGame()));
        }

        [Test]
        public void ALevelWithNoBossHasNoBossProblems()
        {
            CollectionAssert.IsEmpty(ConfigValidator.Validate(TestDefinitions.Game()));
        }

        [Test]
        public void ABossDoorNotInTheLevelIsReported()
        {
            var problems = Problems(boss => boss with { Door = new DoorId("pg-door-nowhere") });
            CollectionAssert.AreEqual(new[] { new ConfigProblem("Level.Boss.Door", "unknown door pg-door-nowhere") }, problems);
        }

        [Test]
        public void ABossDoorIsNotCheckedInALevelWithNoDoors()
        {
            var definition = TestDefinitions.BossGame();
            var level = definition.Level with { Doors = new Catalog<DoorId, DoorDefinition>(Array.Empty<DoorDefinition>(), door => door.Id) };
            CollectionAssert.IsEmpty(ConfigValidator.Validate(definition with { Level = level }));
        }

        [TestCase(0.0)]
        [TestCase(-0.5)]
        [TestCase(1.01)]
        [TestCase(double.NaN)]
        public void ARequiredCleanlinessOutsideZeroToOneIsReported(double value)
        {
            var problems = Problems(boss => boss with { RequiredCleanliness = value });
            CollectionAssert.AreEqual(new[] { new ConfigProblem("Level.Boss.RequiredCleanliness", "must be above 0 and at most 1") }, problems);
        }

        [Test]
        public void ARequiredCleanlinessOfOneIsValid()
        {
            CollectionAssert.IsEmpty(Problems(boss => boss with { RequiredCleanliness = 1 }));
        }

        [Test]
        public void ARunWithNoRouteOrAShortRouteIsReported()
        {
            CollectionAssert.AreEqual(
                new[] { new ConfigProblem("Level.Boss.Run.Routes", "has no route") },
                Problems(boss => boss with { Run = boss.Run with { Routes = Array.Empty<IReadOnlyList<Vector3>>() } }));
            var routes = TestDefinitions.BossRoutes().ToList();
            routes.Add(new[] { Vector3.Zero, Vector3.UnitX });
            CollectionAssert.AreEqual(
                new[] { new ConfigProblem("Level.Boss.Run.Routes[3]", "needs at least three points") },
                Problems(boss => boss with { Run = boss.Run with { Routes = routes } }));
        }

        [Test]
        public void AnAimedFractionOutsideZeroToOneIsReported()
        {
            CollectionAssert.AreEqual(
                new[] { new ConfigProblem("Level.Boss.Storm.AimedFraction", "must be within 0 and 1") },
                Problems(boss => boss with { Storm = boss.Storm with { AimedFraction = 1.5 } }));
            CollectionAssert.IsEmpty(Problems(boss => boss with { Storm = boss.Storm with { AimedFraction = 0 } }));
        }

        private static IEnumerable<TestCaseData> NotAboveZero()
        {
            var cases = new (string Path, Func<BossDefinition, BossDefinition> Change)[]
            {
                ("BedReachMeters", b => b with { BedReachMeters = 0 }),
                ("CloudRadiusMeters", b => b with { CloudRadiusMeters = 0 }),
                ("ConcedeSeconds", b => b with { ConcedeSeconds = 0 }),
                ("Intro.StrollSeconds", b => b with { Intro = b.Intro with { StrollSeconds = 0 } }),
                ("Intro.LookSeconds", b => b with { Intro = b.Intro with { LookSeconds = 0 } }),
                ("Intro.BarkSeconds", b => b with { Intro = b.Intro with { BarkSeconds = 0 } }),
                ("Intro.GrowSeconds", b => b with { Intro = b.Intro with { GrowSeconds = 0 } }),
                ("Intro.RageSeconds", b => b with { Intro = b.Intro with { RageSeconds = 0 } }),
                ("Run.TimeLimitSeconds", b => b with { Run = b.Run with { TimeLimitSeconds = 0 } }),
                ("Run.SpeedMetersPerSecond", b => b with { Run = b.Run with { SpeedMetersPerSecond = -1 } }),
                ("Run.RouteChangeSeconds", b => b with { Run = b.Run with { RouteChangeSeconds = 0 } }),
                ("Run.DropSeconds", b => b with { Run = b.Run with { DropSeconds = 0 } }),
                ("Run.ClumpCount", b => b with { Run = b.Run with { ClumpCount = 0 } }),
                ("Run.ClumpHair", b => b with { Run = b.Run with { ClumpHair = 0 } }),
                ("Run.ClumpRadiusMeters", b => b with { Run = b.Run with { ClumpRadiusMeters = double.PositiveInfinity } }),
                ("Dig.TimeLimitSeconds", b => b with { Dig = b.Dig with { TimeLimitSeconds = 0 } }),
                ("Dig.Scale", b => b with { Dig = b.Dig with { Scale = 0 } }),
                ("Dig.IntervalSeconds", b => b with { Dig = b.Dig with { IntervalSeconds = 0 } }),
                ("Dig.MaxActiveHoles", b => b with { Dig = b.Dig with { MaxActiveHoles = 0 } }),
                ("Dig.HoleCount", b => b with { Dig = b.Dig with { HoleCount = -1 } }),
                ("Dig.HoleRadiusMeters", b => b with { Dig = b.Dig with { HoleRadiusMeters = 0 } }),
                ("Dig.DigRadiusMeters", b => b with { Dig = b.Dig with { DigRadiusMeters = 0 } }),
                ("Dig.StartHair", b => b with { Dig = b.Dig with { StartHair = 0 } }),
                ("Dig.GrowthHairPerSecond", b => b with { Dig = b.Dig with { GrowthHairPerSecond = 0 } }),
                ("Dig.OverflowHair", b => b with { Dig = b.Dig with { OverflowHair = 0 } }),
                ("Dig.MoundHair", b => b with { Dig = b.Dig with { MoundHair = 0 } }),
                ("Dig.MoundRadiusMeters", b => b with { Dig = b.Dig with { MoundRadiusMeters = 0 } }),
                ("Storm.TimeLimitSeconds", b => b with { Storm = b.Storm with { TimeLimitSeconds = 0 } }),
                ("Storm.Scale", b => b with { Storm = b.Storm with { Scale = 0 } }),
                ("Storm.WaveCount", b => b with { Storm = b.Storm with { WaveCount = 0 } }),
                ("Storm.WaveIntervalSeconds", b => b with { Storm = b.Storm with { WaveIntervalSeconds = 0 } }),
                ("Storm.HairballsPerWave", b => b with { Storm = b.Storm with { HairballsPerWave = 0 } }),
                ("Storm.LaunchSpreadSeconds", b => b with { Storm = b.Storm with { LaunchSpreadSeconds = 0 } }),
                ("Storm.FlightSeconds", b => b with { Storm = b.Storm with { FlightSeconds = 0 } }),
                ("Storm.LeadSeconds", b => b with { Storm = b.Storm with { LeadSeconds = 0 } }),
                ("Storm.AimJitterMeters", b => b with { Storm = b.Storm with { AimJitterMeters = 0 } }),
                ("Storm.StormRadiusMeters", b => b with { Storm = b.Storm with { StormRadiusMeters = 0 } }),
                ("Storm.MoundHair", b => b with { Storm = b.Storm with { MoundHair = 0 } }),
                ("Storm.MoundRadiusMeters", b => b with { Storm = b.Storm with { MoundRadiusMeters = 0 } }),
                ("Storm.HitRadiusMeters", b => b with { Storm = b.Storm with { HitRadiusMeters = 0 } }),
                ("Storm.SplatSeconds", b => b with { Storm = b.Storm with { SplatSeconds = 0 } }),
            };
            return cases.Select(c => new TestCaseData(c.Path, c.Change).SetName("ANonPositive" + c.Path.Replace(".", "") + "IsReported"));
        }

        [TestCaseSource(nameof(NotAboveZero))]
        public void EveryCountTimeSpeedHairAndRadiusMustBeAboveZero(string path, Func<BossDefinition, BossDefinition> change)
        {
            var problems = Problems(change);
            Assert.AreEqual(1, problems.Count, string.Join("; ", problems));
            Assert.AreEqual("Level.Boss." + path, problems[0].Path);
            StringAssert.Contains("above 0", problems[0].Message);
        }
    }
}
