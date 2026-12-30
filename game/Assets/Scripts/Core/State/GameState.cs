using System;
using Golden.Core.Definitions;
using Golden.Core.Ids;
using Golden.Core.Services;

namespace Golden.Core.State
{
    /// <summary>Every value that changes during play and that a save needs, and nothing derived.</summary>
    public sealed class GameState
    {
        internal GameState(string campaignId, LevelId levelId, DateTimeOffset createdAtUtc)
        {
            CampaignId = campaignId;
            LevelId = levelId;
            CreatedAtUtc = createdAtUtc;
            Lifetime = new LifetimeStats();
        }

        /// <summary>The campaign's id, a GUID in "D" format.</summary>
        public string CampaignId { get; }

        /// <summary>The level this state belongs to.</summary>
        public LevelId LevelId { get; }

        /// <summary>When the campaign started.</summary>
        public DateTimeOffset CreatedAtUtc { get; }

        /// <summary>Seconds of unpaused play.</summary>
        public double ActivePlaytimeSeconds { get; internal set; }

        /// <summary>Campaign totals.</summary>
        public LifetimeStats Lifetime { get; }

        /// <summary>The starting state for <paramref name="definition"/>.</summary>
        public static GameState CreateNew(GameDefinition definition, IClock clock, IRandom random) =>
            new GameState(random.NextGuid().ToString("D"), definition.Level.Id, clock.UtcNow);
    }
}
