using System;
using System.Collections.Generic;
using Golden.Core.Boss;
using Golden.Core.Definitions;
using Golden.Core.Ids;
using UnityEngine;

namespace Golden.Config
{
    /// <summary>A level's final battle against Goldie (docs/specs/27-final-boss.md section 5). Positions are written by the arena's builder.</summary>
    [CreateAssetMenu(menuName = "Golden/Boss Config")]
    public sealed class BossConfig : ScriptableObject
    {
        [SerializeField] private string doorId = "";
        [SerializeField] private string arenaRoomId = "goldies-room";
        [SerializeField] private float requiredCleanliness = 0.80f;
        [SerializeField] private float bedReachMeters = 2.5f;

        [Header("Positions")]
        [SerializeField] private Vector3 arenaCenter;
        [SerializeField] private Vector3 bedCenter;
        [SerializeField] private Vector3 bedHalfExtents = new Vector3(4f, 0.6f, 3f);
        [SerializeField] private Vector3 dogFlap;
        [SerializeField] private Vector3 kickOutPoint;
        [SerializeField] private float kickOutYawDegrees;
        [SerializeField] private Vector3 finalBedPoint;
        [SerializeField] private Vector3 finalShotPosition;
        [SerializeField] private Vector3 finalShotEulerDegrees;

        [Header("Steps")]
        [SerializeField] private float strollSeconds = 4f;
        [SerializeField] private float lookSeconds = 2f;
        [SerializeField] private float barkSeconds = 2f;
        [SerializeField] private float growSeconds = 3f;
        [SerializeField] private float rageSeconds = 3f;
        [SerializeField] private float concedeSeconds = 6f;

        [Header("Phase 1: the run")]
        [SerializeField] private float runTimeLimitSeconds = 90f;
        [SerializeField] private float runSpeedMetersPerSecond = 9f;
        [SerializeField] private float routeChangeSeconds = 6f;
        [SerializeField] private float dropSeconds = 30f;
        [SerializeField] private int clumpCount = 40;
        [SerializeField] private float clumpHair = 6f;
        [SerializeField] private float clumpRadiusMeters = 0.4f;
        [SerializeField] private RouteEntry[] routes = Array.Empty<RouteEntry>();

        [Header("Phase 2: the dig")]
        [SerializeField] private float digTimeLimitSeconds = 120f;
        [SerializeField] private float digScale = 3f;
        [SerializeField] private float holeIntervalSeconds = 9f;
        [SerializeField] private int maxActiveHoles = 3;
        [SerializeField] private int holeCount = 12;
        [SerializeField] private float holeRadiusMeters = 0.8f;
        [SerializeField] private float digRadiusMeters = 20f;
        [SerializeField] private float holeStartHair = 10f;
        [SerializeField] private float holeGrowthHairPerSecond = 2f;
        [SerializeField] private float holeOverflowHair = 40f;
        [SerializeField] private float digMoundHair = 40f;
        [SerializeField] private float digMoundRadiusMeters = 1.4f;

        [Header("Phase 3: the storm")]
        [SerializeField] private float stormTimeLimitSeconds = 150f;
        [SerializeField] private float stormScale = 6f;
        [SerializeField] private int waveCount = 5;
        [SerializeField] private float waveIntervalSeconds = 20f;
        [SerializeField] private float launchSpreadSeconds = 2f;
        [SerializeField] private float flightSeconds = 0.8f;
        [SerializeField] private int hairballsPerWave = 15;
        [SerializeField] private float aimedFraction = 0.5f;
        [SerializeField] private float leadSeconds = 1f;
        [SerializeField] private float aimJitterMeters = 2.5f;
        [SerializeField] private float stormRadiusMeters = 22f;
        [SerializeField] private float cloudRadiusMeters = 6f;
        [SerializeField] private float stormMoundHair = 14f;
        [SerializeField] private float stormMoundRadiusMeters = 0.9f;
        [SerializeField] private float hitRadiusMeters = 1f;
        [SerializeField] private float splatSeconds = 2f;

        /// <summary>Goldie's door's id string.</summary>
        public string DoorId => doorId;

        /// <summary>The arena's room id string.</summary>
        public string ArenaRoomId => arenaRoomId;

        /// <summary>The overall cleanliness that opens Goldie's door.</summary>
        public float RequiredCleanliness => requiredCleanliness;

        /// <summary>The run routes.</summary>
        public IReadOnlyList<RouteEntry> Routes => routes;

        /// <summary>The values as a definition; adds a problem under <paramref name="path"/> and returns null for an invalid id or an unset route.</summary>
        public BossDefinition? ToDefinition(string path, List<ConfigProblem> problems)
        {
            var before = problems.Count;
            if (!IdFormat.IsValid(doorId))
            {
                problems.Add(new ConfigProblem(path + ".doorId", $"invalid id {doorId}"));
            }

            if (!IdFormat.IsValid(arenaRoomId))
            {
                problems.Add(new ConfigProblem(path + ".arenaRoomId", $"invalid id {arenaRoomId}"));
            }

            var loops = new List<IReadOnlyList<System.Numerics.Vector3>>();
            for (var i = 0; i < routes.Length; i++)
            {
                var route = routes[i];
                if (route == null || route.Points == null)
                {
                    problems.Add(new ConfigProblem($"{path}.routes[{i}]", "is not set"));
                    continue;
                }

                var points = new List<System.Numerics.Vector3>();
                foreach (var point in route.Points)
                {
                    points.Add(Numeric(point));
                }

                loops.Add(points);
            }

            if (problems.Count > before)
            {
                return null;
            }

            return new BossDefinition(
                new DoorId(doorId), new RoomId(arenaRoomId), Exact.Of(requiredCleanliness),
                Numeric(arenaCenter), Numeric(bedCenter), Numeric(bedHalfExtents), Exact.Of(bedReachMeters),
                Numeric(dogFlap), Numeric(kickOutPoint), Exact.Of(kickOutYawDegrees),
                Numeric(finalBedPoint), Numeric(finalShotPosition), Numeric(finalShotEulerDegrees),
                new BossIntroDefinition(Exact.Of(strollSeconds), Exact.Of(lookSeconds), Exact.Of(barkSeconds), Exact.Of(growSeconds), Exact.Of(rageSeconds)),
                new BossRunDefinition(
                    Exact.Of(runTimeLimitSeconds), Exact.Of(runSpeedMetersPerSecond), Exact.Of(routeChangeSeconds), Exact.Of(dropSeconds),
                    clumpCount, Exact.Of(clumpHair), Exact.Of(clumpRadiusMeters), loops),
                new BossDigDefinition(
                    Exact.Of(digTimeLimitSeconds), Exact.Of(digScale), Exact.Of(holeIntervalSeconds), maxActiveHoles, holeCount, Exact.Of(holeRadiusMeters),
                    Exact.Of(digRadiusMeters), Exact.Of(holeStartHair), Exact.Of(holeGrowthHairPerSecond), Exact.Of(holeOverflowHair),
                    Exact.Of(digMoundHair), Exact.Of(digMoundRadiusMeters)),
                new BossStormDefinition(
                    Exact.Of(stormTimeLimitSeconds), Exact.Of(stormScale), waveCount, Exact.Of(waveIntervalSeconds), hairballsPerWave,
                    Exact.Of(launchSpreadSeconds), Exact.Of(flightSeconds), Exact.Of(aimedFraction), Exact.Of(leadSeconds), Exact.Of(aimJitterMeters),
                    Exact.Of(stormRadiusMeters), Exact.Of(stormMoundHair), Exact.Of(stormMoundRadiusMeters), Exact.Of(hitRadiusMeters), Exact.Of(splatSeconds)),
                Exact.Of(cloudRadiusMeters), Exact.Of(concedeSeconds));
        }

        /// <summary>Sets every field from <paramref name="values"/>; for tests and asset builders.</summary>
        internal void Configure(BossDefinition values)
        {
            doorId = values.Door.Value;
            arenaRoomId = values.ArenaRoom.Value;
            requiredCleanliness = (float)values.RequiredCleanliness;
            bedReachMeters = (float)values.BedReachMeters;
            ConfigurePositions(
                Unity(values.ArenaCenter), Unity(values.BedCenter), Unity(values.BedHalfExtents), Unity(values.DogFlap),
                Unity(values.KickOutPoint), (float)values.KickOutYawDegrees,
                Unity(values.FinalBedPoint), Unity(values.FinalShotPosition), Unity(values.FinalShotEulerDegrees));
            var intro = values.Intro;
            strollSeconds = (float)intro.StrollSeconds;
            lookSeconds = (float)intro.LookSeconds;
            barkSeconds = (float)intro.BarkSeconds;
            growSeconds = (float)intro.GrowSeconds;
            rageSeconds = (float)intro.RageSeconds;
            concedeSeconds = (float)values.ConcedeSeconds;
            var run = values.Run;
            runTimeLimitSeconds = (float)run.TimeLimitSeconds;
            runSpeedMetersPerSecond = (float)run.SpeedMetersPerSecond;
            routeChangeSeconds = (float)run.RouteChangeSeconds;
            dropSeconds = (float)run.DropSeconds;
            clumpCount = run.ClumpCount;
            clumpHair = (float)run.ClumpHair;
            clumpRadiusMeters = (float)run.ClumpRadiusMeters;
            var entries = new List<RouteEntry>();
            foreach (var route in run.Routes)
            {
                var points = new List<Vector3>();
                foreach (var point in route)
                {
                    points.Add(Unity(point));
                }

                entries.Add(new RouteEntry(points.ToArray()));
            }

            routes = entries.ToArray();
            var dig = values.Dig;
            digTimeLimitSeconds = (float)dig.TimeLimitSeconds;
            digScale = (float)dig.Scale;
            holeIntervalSeconds = (float)dig.IntervalSeconds;
            maxActiveHoles = dig.MaxActiveHoles;
            holeCount = dig.HoleCount;
            holeRadiusMeters = (float)dig.HoleRadiusMeters;
            digRadiusMeters = (float)dig.DigRadiusMeters;
            holeStartHair = (float)dig.StartHair;
            holeGrowthHairPerSecond = (float)dig.GrowthHairPerSecond;
            holeOverflowHair = (float)dig.OverflowHair;
            digMoundHair = (float)dig.MoundHair;
            digMoundRadiusMeters = (float)dig.MoundRadiusMeters;
            var storm = values.Storm;
            stormTimeLimitSeconds = (float)storm.TimeLimitSeconds;
            stormScale = (float)storm.Scale;
            waveCount = storm.WaveCount;
            waveIntervalSeconds = (float)storm.WaveIntervalSeconds;
            launchSpreadSeconds = (float)storm.LaunchSpreadSeconds;
            flightSeconds = (float)storm.FlightSeconds;
            hairballsPerWave = storm.HairballsPerWave;
            aimedFraction = (float)storm.AimedFraction;
            leadSeconds = (float)storm.LeadSeconds;
            aimJitterMeters = (float)storm.AimJitterMeters;
            stormRadiusMeters = (float)storm.StormRadiusMeters;
            cloudRadiusMeters = (float)values.CloudRadiusMeters;
            stormMoundHair = (float)storm.MoundHair;
            stormMoundRadiusMeters = (float)storm.MoundRadiusMeters;
            hitRadiusMeters = (float)storm.HitRadiusMeters;
            splatSeconds = (float)storm.SplatSeconds;
        }

        /// <summary>Sets the door and gate; for tests and asset builders.</summary>
        internal void ConfigureDoor(string door, float cleanliness)
        {
            doorId = door;
            requiredCleanliness = cleanliness;
        }

        /// <summary>Sets the arena's room; for tests and asset builders.</summary>
        internal void ConfigureArenaRoom(string room)
        {
            arenaRoomId = room;
        }

        /// <summary>Sets the routes; for tests and asset builders.</summary>
        internal void ConfigureRoutes(RouteEntry[] entries)
        {
            routes = entries;
        }

        /// <summary>Sets every position, from the arena's placement; for tests and asset builders.</summary>
        internal void ConfigurePositions(
            Vector3 center, Vector3 bed, Vector3 bedHalf, Vector3 flap, Vector3 kickOut, float kickOutYaw,
            Vector3 finalBed, Vector3 finalShot, Vector3 finalShotEuler)
        {
            arenaCenter = center;
            bedCenter = bed;
            bedHalfExtents = bedHalf;
            dogFlap = flap;
            kickOutPoint = kickOut;
            kickOutYawDegrees = kickOutYaw;
            finalBedPoint = finalBed;
            finalShotPosition = finalShot;
            finalShotEulerDegrees = finalShotEuler;
        }

        private static System.Numerics.Vector3 Numeric(Vector3 value) => new System.Numerics.Vector3(value.x, value.y, value.z);

        private static Vector3 Unity(System.Numerics.Vector3 value) => new Vector3(value.X, value.Y, value.Z);
    }
}
