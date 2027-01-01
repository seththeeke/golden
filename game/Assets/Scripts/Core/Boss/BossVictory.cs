namespace Golden.Core.Boss
{
    /// <summary>Goldie conceded: the campaign is complete (rule 3.9.1).</summary>
    /// <param name="CampaignSeconds">The campaign time: the playtime when Goldie began to concede.</param>
    public sealed record BossVictory(double CampaignSeconds);
}
