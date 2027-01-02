namespace Golden.Core.Finds
{
    /// <summary>The player picked up a find; its value is in <paramref name="BalanceCoins"/>.</summary>
    public sealed record FindCollected(int Id, FindKind Kind, decimal Value, decimal BalanceCoins);
}
