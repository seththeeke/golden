using Golden.Core.Containers;
using Golden.Core.Economy;
using Golden.Core.Equipment;
using Golden.Core.Hair;
using Golden.Core.Ids;
using Golden.Core.Market;
using Golden.Core.Persistence;

namespace Golden.Core.Definitions
{
    /// <summary>Everything a session is built from. Built once per session and never changed.</summary>
    /// <param name="Level">The level being played.</param>
    /// <param name="Player">The player's values.</param>
    /// <param name="HairWorld">The hair world's rules.</param>
    /// <param name="Equipment">Every tool.</param>
    /// <param name="Containers">Every container.</param>
    /// <param name="ContainerRules">Rules shared by every container.</param>
    /// <param name="Economy">The economy's values.</param>
    /// <param name="Market">Every offer the pantry sells, dev-only offers included.</param>
    /// <param name="DevMarketPriceCoins">The price of every level of every offer that is not dev-only while the development market is on (docs/specs/08-pantry-and-upgrades.md rule 3.4).</param>
    /// <param name="Persistence">Saving's values (docs/specs/09-persistence.md).</param>
    /// <param name="Finds">The finds in the hair (docs/specs/32-hair-finds.md).</param>
    public sealed record GameDefinition(
        LevelDefinition Level, PlayerDefinition Player, HairWorldDefinition HairWorld,
        Catalog<EquipmentId, EquipmentDefinition> Equipment,
        Catalog<ContainerId, ContainerDefinition> Containers, ContainerRules ContainerRules,
        EconomyDefinition Economy,
        Catalog<CatalogItemId, IMarketOffer> Market,
        decimal DevMarketPriceCoins,
        PersistenceDefinition Persistence,
        Golden.Core.Finds.FindsDefinition Finds);
}
