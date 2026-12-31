namespace Golden.Runtime.Architecture
{
    /// <summary>The kinds of house dressing that are not furniture (docs/specs/23-house-graybox.md rules 3.14, 3.17 and 3.18).</summary>
    public enum DecorKind
    {
        /// <summary>A rug lying on the floor.</summary>
        CARPET,

        /// <summary>The large painting on the chimney.</summary>
        PAINTING,

        /// <summary>A framed picture on a wall.</summary>
        PICTURE,

        /// <summary>A full-length wall mirror.</summary>
        MIRROR,

        /// <summary>The entry's tiered chandelier, which gives no light.</summary>
        CHANDELIER,

        /// <summary>A drop-down ring of lights hanging in the Great Room.</summary>
        RING_CHANDELIER,

        /// <summary>The stand of fireplace tools beside the hearth.</summary>
        FIREPLACE_TOOLS,

        /// <summary>The dog's placeholder.</summary>
        DOG,

        /// <summary>The lawn the house stands on.</summary>
        GROUND,

        /// <summary>A shrub outside the house.</summary>
        SHRUB,

        /// <summary>The front walk leading to the front doors.</summary>
        WALKWAY,

        /// <summary>A cold pot or pan on the kitchen range.</summary>
        DISHWARE,

        /// <summary>The coffee maker on the kitchen's coffee bar.</summary>
        COFFEE_MAKER,

        /// <summary>The canister set on the kitchen's coffee bar.</summary>
        CANISTER_SET,

        /// <summary>The fruit bowl on the kitchen's coffee bar.</summary>
        FRUIT_BOWL,

        /// <summary>A pendant over the kitchen island, which gives no light.</summary>
        PENDANT,

        /// <summary>The master bathroom's freestanding tub (docs/specs/23-house-graybox.md rule 3.19.5).</summary>
        BATH_TUB,

        /// <summary>A walk-in shower: a tiled tray, glass walls, a rain head and a valve (rule 3.19.5).</summary>
        BATH_SHOWER,

        /// <summary>A bathroom vanity: a cabinet, a stone top and one or two sinks (rule 3.19.5).</summary>
        BATH_VANITY,

        /// <summary>A mirror hung over a bathroom vanity (rule 3.19.5).</summary>
        BATH_MIRROR,

        /// <summary>The bathroom's toilet (rule 3.19.5).</summary>
        BATH_TOILET,

        /// <summary>The walls and the fixed placeholder door of the toilet's nook (rule 3.19.5).</summary>
        BATH_TOILET_NOOK,

        /// <summary>A wall-hung towel bar with a towel (rule 3.19.5).</summary>
        BATH_TOWEL_BAR,

        /// <summary>The walk-in closet's island with a stone top and drawers (rule 3.19.6).</summary>
        CLOSET_ISLAND,

        /// <summary>A closet bay of shelves (rule 3.19.6).</summary>
        CLOSET_SHELVES,

        /// <summary>A closet bay with one or two rods of hanging clothes (rule 3.19.6).</summary>
        CLOSET_HANGING,

        /// <summary>A closet bay of shoe shelves (rule 3.19.6).</summary>
        CLOSET_SHOES,

        /// <summary>The kitchen's linear crystal chandelier over the island, with three point lights (rule 3.18.4.7).</summary>
        KITCHEN_CHANDELIER,
    }
}
