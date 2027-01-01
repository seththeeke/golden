namespace Golden.Core.Boss
{
    /// <summary>The saved part of the final battle (docs/specs/27-final-boss.md rule 3.10).</summary>
    public sealed class BossState
    {
        /// <summary>The number of attempts begun.</summary>
        public int Attempts { get; internal set; }

        /// <summary>True once Goldie conceded: the campaign is over.</summary>
        public bool CampaignComplete { get; internal set; }
    }
}
