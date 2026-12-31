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


        /// <summary>The game room's wall-mounted TV with a glowing screen (docs/specs/23-house-graybox.md rule 3.28).</summary>
        GAME_TV,

        /// <summary>A wall rack holding pool cues (rule 3.28).</summary>
        GAME_CUE_RACK,

        /// <summary>The game room kitchenette's open wall shelves of glasses, bottles and snacks (rule 3.28).</summary>
        GAME_SHELVES,


        /// <summary>A clipped garden hedge, the garden's border or a maze hedge, with its collider (rule 3.25).</summary>
        GARDEN_HEDGE,

        /// <summary>The garden's tiered fountain: a basin with still water, two tiers and a finial (rule 3.25.2).</summary>
        GARDEN_FOUNTAIN,

        /// <summary>A large topiary shrub on a trunk in a planter, clipped to balls or a cone (rule 3.25.2).</summary>
        GARDEN_TOPIARY,


        /// <summary>A tray of pillar candles on a hall console (docs/specs/23-house-graybox.md rule 3.27).</summary>
        HALL_CANDLE,

        /// <summary>A vase of leafy stems on a hall console (rule 3.27).</summary>
        HALL_VASE,

        /// <summary>A small keepsake on a hall console: stacked books, an orb and a box (rule 3.27).</summary>
        HALL_TRINKET,


        /// <summary>A hero prop in the boy's bedroom: the shield, the hammer, a helmet, the gauntlet or the mask (rule 3.30.2).</summary>
        KID_HERO_PROP,

        /// <summary>A wall-hung shelf in a kid's bedroom (rule 3.30.2).</summary>
        KID_WALL_SHELF,

        /// <summary>Art supplies on a table in the girl's studio corner: paper, jars, pencils, scissors and glue (rule 3.30.3).</summary>
        KID_ART_SUPPLY,

        /// <summary>A basket of yarn balls in the girl's studio corner (rule 3.30.3).</summary>
        KID_YARN_BASKET,

        /// <summary>The garage's sports car placeholder (docs/specs/23-house-graybox.md rule 3.24).</summary>
        GARAGE_CAR,

        /// <summary>A garage shelving unit with bins (rule 3.24).</summary>
        GARAGE_SHELVING,

        /// <summary>A tall garage storage cabinet (rule 3.24).</summary>
        GARAGE_CABINET,

        /// <summary>A stack of garage storage bins (rule 3.24).</summary>
        GARAGE_BINS,

        /// <summary>The garage workbench (rule 3.24).</summary>
        GARAGE_WORKBENCH,

        /// <summary>The pegboard with tools over the workbench (rule 3.24).</summary>
        GARAGE_PEGBOARD,

        /// <summary>A bike hung on the garage wall (rule 3.24).</summary>
        GARAGE_BIKE,
    }
}
