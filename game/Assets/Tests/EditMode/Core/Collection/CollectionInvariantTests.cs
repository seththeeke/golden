using System.Linq;
using System.Numerics;
using Golden.Core.Collection;
using Golden.Core.Ids;
using Golden.Core.Services;
using Golden.Core.Stats;
using Golden.Core.Testing;
using NUnit.Framework;
using static Golden.Core.Tests.Collection.CollectionFixture;

namespace Golden.Core.Tests.Collection
{
    public sealed class CollectionInvariantTests
    {
        private sealed class Percent : IStatModifierSource
        {
            public double Amount { get; set; }

            public void Accumulate(StatId stat, ref double percentSum, ref double flatSum) => percentSum += Amount;
        }

        [Test]
        public void HairIsNeverCreatedOrLost()
        {
            var random = new SeededRandom(7);
            var zones = new[] { TestDefinitions.Zone("z-1", 150, x: 0), TestDefinitions.Zone("z-2", 40, x: 1), TestDefinitions.Zone("z-3", 600, x: 2.5) };
            var session = NewSession(zones);
            var tools = new[] { "tweezers", "lint-roller", "handheld-vacuum", "backpack-vacuum" };
            foreach (var tool in tools)
            {
                session.Loadout.Grant(new EquipmentId(tool));
            }

            var modifier = new Percent();
            session.Stats.AddSource(modifier);
            var initial = zones.Sum(z => z.InitialHair);
            var deposited = 0.0;
            for (var i = 0; i < 1000; i++)
            {
                session.Loadout.Equip(new EquipmentId(tools[random.Next(0, tools.Length)]));
                modifier.Amount = random.NextDouble() * 5;
                if (random.NextDouble() < 0.1)
                {
                    deposited += session.Container.Empty();
                }

                var zone = zones[random.Next(0, zones.Length)].Id;
                var delta = random.NextDouble();
                var hold = session.Loadout.Equipped.Activation == Golden.Core.Equipment.Activation.HOLD;
                var request = new CollectionRequest(hold ? RequestKind.HOLD_FRAME : RequestKind.USE, delta, zone, random.NextDouble() * 3, new Vector3((float)(random.NextDouble() * 3), 0, 0));
                session.Collection.Collect(request);
                session.Tick(random.NextDouble() * 0.5);

                var remaining = zones.Sum(z => session.Hair.Remaining(z.Id));
                foreach (var z in zones)
                {
                    Assert.GreaterOrEqual(session.Hair.Remaining(z.Id), 0);
                }

                Assert.LessOrEqual(session.Container.ContentsHair, session.Container.CapacityHair);
                var zonesCleaned = zones.Count(z => session.Hair.Remaining(z.Id) == 0);
                var accounted = remaining + session.Container.ContentsHair + deposited;
                Assert.LessOrEqual(accounted, initial + 1e-6);
                Assert.GreaterOrEqual(accounted, initial - (0.01 * zonesCleaned) - 1e-6, $"step {i}");
                Assert.AreEqual(session.State.Lifetime.HairCollected, session.Container.ContentsHair + deposited, 1e-6);
            }
        }
    }
}
