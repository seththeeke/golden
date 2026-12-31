using System;
using System.Collections.Generic;
using Golden.Config;
using Golden.Core.Definitions;
using Golden.Core.Doors;
using Golden.Core.Hair;
using Golden.Core.Services;
using Golden.Core.Session;
using Golden.Core.State;
using Golden.Runtime.Doors;
using Golden.Runtime.Hair;
using Golden.Runtime.Pantry;
using Golden.Runtime.Services;
using UnityEngine;

namespace Golden.Runtime.Root
{
    /// <summary>The composition root: builds the session from configuration and hands it to every consumer; with <see cref="HairSwitch.Enabled"/> off the level loads with no zones (docs/specs/04-hair-world.md rule 3.9.3), and <see cref="DevMarket.Enabled"/> sets the market's development mode (docs/specs/08-pantry-and-upgrades.md rule 3.4).</summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameRoot : MonoBehaviour
    {
        [SerializeField] private LevelConfig? level;
        [SerializeField] private MonoBehaviour[] consumers = Array.Empty<MonoBehaviour>();
        [SerializeField] private ConfigErrorScreen? errorScreen;
        [SerializeField] private HairZoneRegistry? zoneRegistry;
        [SerializeField] private DoorRegistry? doorRegistry;

        /// <summary>The running session; null when configuration failed.</summary>
        public GameSession? Session { get; private set; }

        /// <summary>The scene's zone registry, or null for a scene without zones.</summary>
        public HairZoneRegistry? ZoneRegistry => zoneRegistry;

        /// <summary>The scene's door registry, or null for a scene without doors.</summary>
        public DoorRegistry? DoorRegistry => doorRegistry;

        private void Awake()
        {
            var services = new GameServices(new SystemClock(), new SeededRandom(DateTimeOffset.UtcNow.Ticks), new UnityGameLog());
            var problems = new List<ConfigProblem>();
            GameDefinition? definition = null;
            if (level == null)
            {
                problems.Add(new ConfigProblem($"{name}.level", "is not set"));
            }
            else
            {
                try
                {
                    var hair = HairSwitch.Enabled;
                    if (!hair && zoneRegistry != null)
                    {
                        zoneRegistry.HideZones();
                    }

                    var zones = hair && zoneRegistry != null ? zoneRegistry.CollectDefinitions() : Array.Empty<HairZoneDefinition>();
                    var doors = doorRegistry != null ? doorRegistry.CollectDefinitions(hair) : Array.Empty<DoorDefinition>();
                    definition = DefinitionBuilder.Build(level, zones, doors);
                    problems.AddRange(ConfigValidator.Validate(definition));
                }
                catch (ConfigException exception)
                {
                    problems.AddRange(exception.Problems);
                }
            }

            for (var i = 0; i < consumers.Length; i++)
            {
                if (consumers[i] == null)
                {
                    problems.Add(new ConfigProblem($"{name}.consumers[{i}]", "is not set"));
                }
                else if (!(consumers[i] is IGameRootConsumer))
                {
                    problems.Add(new ConfigProblem($"{name}.consumers[{i}]", $"{consumers[i].GetType().Name} does not implement IGameRootConsumer"));
                }
            }

            if (problems.Count > 0 || definition == null)
            {
                foreach (var problem in problems)
                {
                    services.Log.Error("Config", $"{problem.Path}: {problem.Message}");
                }

                if (errorScreen != null)
                {
                    errorScreen.Show(problems);
                }

                return;
            }

            var state = GameState.CreateNew(definition, services.Clock, services.Random);
            Session = new GameSession(definition, state, services);
            Session.Market.DevMarketEnabled = DevMarket.Enabled;
            foreach (var consumer in consumers)
            {
                ((IGameRootConsumer)consumer).Bind(Session);
            }

            services.Log.Info("Session", $"Started level {definition.Level.Id}");
        }

        private void Update()
        {
            Session?.Tick(Time.deltaTime);
        }

        /// <summary>Sets the serialized references before <c>Awake</c>; for tests.</summary>
        internal void Configure(LevelConfig? levelConfig, MonoBehaviour[] consumerList, ConfigErrorScreen? screen)
        {
            level = levelConfig;
            consumers = consumerList;
            errorScreen = screen;
        }

        /// <summary>Sets the scene's zone and door registries before <c>Awake</c>; for tests.</summary>
        internal void ConfigureRegistries(HairZoneRegistry? zones, DoorRegistry? doors)
        {
            zoneRegistry = zones;
            doorRegistry = doors;
        }
    }
}
