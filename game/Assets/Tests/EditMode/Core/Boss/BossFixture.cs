using System;
using System.Linq;
using System.Numerics;
using Golden.Core.Boss;
using Golden.Core.Collection;
using Golden.Core.Definitions;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Testing;

namespace Golden.Core.Tests.Boss
{
    /// <summary>Sessions, positions and helpers for the final battle tests (docs/specs/27-final-boss.md).</summary>
    public static class BossFixture
    {
        /// <summary>A tick length that adds up exactly in binary.</summary>
        public const double Step = 0.125;

        public static BossDefinition Battle => TestDefinitions.Boss();

        /// <summary>2 m south of the bed's edge, on the arena floor.</summary>
        public static Vector3 BesideBed => TestDefinitions.ArenaCenter + new Vector3(0, 0, -5);

        /// <summary>15 m south of the arena's center, far from the bed.</summary>
        public static Vector3 FarFromBed => TestDefinitions.ArenaCenter + new Vector3(0, 0, -15);

        public static DoorId GoldieDoor => new DoorId("pg-door-goldie");

        public static EquipmentId Obliterator => new EquipmentId("particle-obliterator");

        public static EquipmentId Mjolnir => new EquipmentId("mjolnir");

        public static EquipmentId Tweezers => new EquipmentId("tweezers");

        public static EquipmentId LintRoller => new EquipmentId("lint-roller");

        public static EquipmentId BlackHoles => new EquipmentId("pocket-black-holes");

        /// <summary>A session of <see cref="TestDefinitions.BossGame"/>, or of <paramref name="definition"/>.</summary>
        public static GameSession NewSession(GameDefinition? definition = null) => TestDefinitions.Session(definition ?? TestDefinitions.BossGame());

        /// <summary><see cref="TestDefinitions.BossGame"/> with the boss changed by <paramref name="change"/>.</summary>
        public static GameDefinition With(Func<BossDefinition, BossDefinition> change)
        {
            var game = TestDefinitions.BossGame();
            return game with { Level = game.Level with { Boss = change(game.Level.Boss!) } };
        }

        /// <summary>Ticks the session in <see cref="Step"/> ticks for <paramref name="seconds"/>, a multiple of the step.</summary>
        public static void TickFor(GameSession session, double seconds)
        {
            var ticks = (int)Math.Round(seconds / Step);
            for (var i = 0; i < ticks; i++)
            {
                session.Tick(Step);
            }
        }

        /// <summary>Ticks in <see cref="Step"/> ticks until <paramref name="done"/> holds; throws after <paramref name="maxSeconds"/>.</summary>
        public static double TickUntil(GameSession session, Func<bool> done, double maxSeconds = 600)
        {
            var seconds = 0.0;
            while (!done())
            {
                if (seconds > maxSeconds)
                {
                    throw new TimeoutException("The condition never held.");
                }

                session.Tick(Step);
                seconds += Step;
            }

            return seconds;
        }

        /// <summary>Begins an attempt beside the bed and asserts it began.</summary>
        public static void Begin(GameSession session)
        {
            session.Boss.SetPlayer(BesideBed, Vector3.Zero);
            var refusal = session.Boss.TryBegin(BesideBed);
            if (refusal != BossRefusal.NONE)
            {
                throw new InvalidOperationException("The attempt did not begin: " + refusal);
            }
        }

        /// <summary>Clears every pile each tick until the step changes; returns the seconds ticked.</summary>
        public static double CleanThroughStep(GameSession session, double maxSeconds = 600)
        {
            var step = session.Boss.Step;
            return TickUntil(
                session,
                () =>
                {
                    ClearPiles(session);
                    return session.Boss.Step != step;
                },
                maxSeconds);
        }

        /// <summary>Ticks until the step changes, collecting nothing; returns the seconds ticked.</summary>
        public static double WaitThroughStep(GameSession session, double maxSeconds = 600)
        {
            var step = session.Boss.Step;
            return TickUntil(session, () => session.Boss.Step != step, maxSeconds);
        }

        /// <summary>Removes every boss pile's hair.</summary>
        public static void ClearPiles(GameSession session)
        {
            foreach (var pile in session.BossHair.Piles.ToList())
            {
                session.BossHair.Remove(pile.Id, pile.RemainingHair);
            }
        }

        public static CollectionRequest AreaHold(Vector3 center, double delta) => new CollectionRequest(RequestKind.HOLD_FRAME, delta, null, 0, center);

        public static CollectionRequest Use(ZoneId? target, double distance = 1) => new CollectionRequest(RequestKind.USE, 0, target, distance, Vector3.Zero);

        public static CollectionRequest AreaUse(Vector3 center) => new CollectionRequest(RequestKind.USE, 0, null, 0, center);

        public static CollectionRequest TargetHold(ZoneId? target, double delta) => new CollectionRequest(RequestKind.HOLD_FRAME, delta, target, 1, Vector3.Zero);

        /// <summary>The distance between two points in x and z.</summary>
        public static double Flat(Vector3 a, Vector3 b) => Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Z - b.Z) * (a.Z - b.Z)));

        /// <summary>The distance in x and z from <paramref name="point"/> to the bed's box; 0 inside it.</summary>
        public static double BedDistance(Vector3 point)
        {
            var boss = Battle;
            var dx = Math.Max(Math.Abs(point.X - boss.BedCenter.X) - boss.BedHalfExtents.X, 0);
            var dz = Math.Max(Math.Abs(point.Z - boss.BedCenter.Z) - boss.BedHalfExtents.Z, 0);
            return Math.Sqrt((dx * dx) + (dz * dz));
        }
    }
}
