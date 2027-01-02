using System;
using Golden.Core.Boss;
using Golden.Core.Definitions;
using Golden.Core.Collection;
using Golden.Core.Containers;
using Golden.Core.Doors;
using Golden.Core.Economy;
using Golden.Core.Finds;
using Golden.Core.Equipment;
using Golden.Core.Events;
using Golden.Core.Hair;
using Golden.Core.Market;
using Golden.Core.Persistence;
using Golden.Core.State;
using Golden.Core.Stats;

namespace Golden.Core.Session
{
    /// <summary>The one entry point the shell calls: holds the definition, state, services, events, stats and every system.</summary>
    public sealed class GameSession
    {
        /// <summary>Creates the event bus, the stat sheet and every system.</summary>
        public GameSession(GameDefinition definition, GameState state, GameServices services)
        {
            Definition = definition;
            State = state;
            Services = services;
            Events = new GameEvents(services.Log);
            Stats = new StatSheet(definition.Player);
            Hair = new HairWorld(definition, state, Events);
            BossHair = new BossHair(definition.HairWorld, state, Events);
            Boss = new BossEncounter(definition, state, BossHair, services.Random, Events);
            Goldie = new Golden.Core.Goldie.GoldieStory(definition, Hair, Events);
            Doors = new DoorSystem(definition, state, Hair, Events);
            Loadout = new Loadout(definition, state, Events);
            Container = new ContainerSystem(definition, state, Events);
            Economy = new EconomySystem(definition, state, Container, Events);
            Finds = new FindSystem(definition, state, Economy, services.Random, Events, () => Paused);
            Collection = new CollectionSystem(state, Hair, Container, Loadout, Stats, Events, () => Paused, Economy, BossHair, Finds);
            BlackHoles = new BlackHoleSystem(state, Hair, Loadout, Stats, Economy, Events, () => Paused, BossHair, Finds);
            Market = new MarketSystem(definition, state, Economy, Loadout, Container, Stats, Events);
            Saves = new SaveSystem(definition, state, services, Events);
        }

        /// <summary>What the session was built from.</summary>
        public GameDefinition Definition { get; }

        /// <summary>The state systems change.</summary>
        public GameState State { get; }

        /// <summary>The clock, random source and log.</summary>
        public GameServices Services { get; }

        /// <summary>The event bus.</summary>
        public IGameEvents Events { get; }

        /// <summary>Effective stats.</summary>
        public StatSheet Stats { get; }

        /// <summary>Hair in zones.</summary>
        public HairWorld Hair { get; }

        /// <summary>Where Goldie is seen around the house and her mood (docs/specs/20-goldie-story.md).</summary>
        public Golden.Core.Goldie.GoldieStory Goldie { get; }

        /// <summary>The final battle's piles of boss hair (docs/specs/27-final-boss.md rule 3.3).</summary>
        public BossHair BossHair { get; }

        /// <summary>The final battle (docs/specs/27-final-boss.md rule 3.4); it is never saved.</summary>
        public BossEncounter Boss { get; }

        /// <summary>The level's doors (docs/specs/13-doors.md).</summary>
        public DoorSystem Doors { get; }

        /// <summary>Owned and equipped tools.</summary>
        public Loadout Loadout { get; }

        /// <summary>The carried container.</summary>
        public ContainerSystem Container { get; }

        /// <summary>Moves hair from zones into the container.</summary>
        public CollectionSystem Collection { get; }

        /// <summary>The wallet and depositing.</summary>
        public EconomySystem Economy { get; }

        /// <summary>Finds in the hair (docs/specs/32-hair-finds.md).</summary>
        public FindSystem Finds { get; }

        /// <summary>Offer levels and purchases; every offer is attached when the session is built.</summary>
        public MarketSystem Market { get; }

        /// <summary>Thrown black holes (docs/specs/16-equipment-tiers.md rule 3.3).</summary>
        public BlackHoleSystem BlackHoles { get; }

        /// <summary>Saving after meaningful actions and every autosave interval (docs/specs/09-persistence.md rule 3.6).</summary>
        public SaveSystem Saves { get; }

        /// <summary>When true, <see cref="Tick"/> changes nothing.</summary>
        public bool Paused { get; set; }

        /// <summary>Advances play by <paramref name="deltaSeconds"/>; throws for a negative, NaN or infinite delta. Playtime stops once the campaign is complete (docs/specs/27-final-boss.md rule 3.9.1).</summary>
        public void Tick(double deltaSeconds)
        {
            if (!(deltaSeconds >= 0) || double.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "must be finite and not negative");
            }

            if (Paused)
            {
                return;
            }

            if (!State.Boss.CampaignComplete)
            {
                State.ActivePlaytimeSeconds += deltaSeconds;
            }

            Collection.Tick(deltaSeconds);
            BlackHoles.Tick(deltaSeconds);
            Boss.Tick(deltaSeconds);
            Saves.Tick(deltaSeconds);
        }
    }
}
