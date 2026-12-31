namespace Golden.Runtime.Furniture
{
    /// <summary>The kinds of placeholder furniture (docs/specs/14-furniture.md section 4).</summary>
    public enum FurnitureKind
    {
        /// <summary>A three-seat couch.</summary>
        COUCH,

        /// <summary>A dining chair.</summary>
        CHAIR,

        /// <summary>A low coffee table.</summary>
        COFFEE_TABLE,

        /// <summary>A chest of drawers.</summary>
        DRESSER,

        /// <summary>An entry bench (docs/specs/23-house-graybox.md rule 3.8).</summary>
        BENCH,

        /// <summary>A single shoe (docs/specs/23-house-graybox.md rule 3.8).</summary>
        SHOE,

        /// <summary>A wall-hung coat rack with hooks (docs/specs/23-house-graybox.md rule 3.8).</summary>
        COAT_RACK,

        /// <summary>A side table at a couch's end (docs/specs/23-house-graybox.md rule 3.13).</summary>
        END_TABLE,

        /// <summary>A table lamp with a base, a stem and a shade (docs/specs/23-house-graybox.md rule 3.13).</summary>
        LAMP,

        /// <summary>A long counter-height table (docs/specs/23-house-graybox.md rule 3.13).</summary>
        LONG_TABLE,

        /// <summary>A counter-height stool (docs/specs/23-house-graybox.md rule 3.13).</summary>
        STOOL,

        /// <summary>A dining table, its length along local z (docs/specs/23-house-graybox.md rule 3.15).</summary>
        DINING_TABLE,

        /// <summary>A dining chair with a back (docs/specs/23-house-graybox.md rule 3.15).</summary>
        DINING_CHAIR,

        /// <summary>A kitchen base cabinet run under a stone counter (docs/specs/23-house-graybox.md rule 3.18.4).</summary>
        BASE_CABINET,

        /// <summary>A wall-hung kitchen upper cabinet (docs/specs/23-house-graybox.md rule 3.18.4).</summary>
        UPPER_CABINET,

        /// <summary>A tall pantry-style cabinet column (docs/specs/23-house-graybox.md rule 3.18.4).</summary>
        TALL_CABINET,

        /// <summary>A stacked pair of wall ovens in a tall column (docs/specs/23-house-graybox.md rule 3.18.4).</summary>
        WALL_OVEN,

        /// <summary>A two-door refrigerator (docs/specs/23-house-graybox.md rule 3.18.4).</summary>
        FRIDGE,

        /// <summary>A range with four burners, an oven door and a hood above it (docs/specs/23-house-graybox.md rule 3.18.4).</summary>
        RANGE,

        /// <summary>A dishwasher in the base run (docs/specs/23-house-graybox.md rule 3.18.4).</summary>
        DISHWASHER,

        /// <summary>A sink base with a basin in its counter and a gooseneck faucet (docs/specs/23-house-graybox.md rule 3.18.4).</summary>
        SINK,

        /// <summary>A kitchen island with a counter overhang and a prep sink (docs/specs/23-house-graybox.md rule 3.18.4).</summary>
        ISLAND,

        /// <summary>A round pedestal table (docs/specs/23-house-graybox.md rule 3.18.4).</summary>
        ROUND_TABLE,

        /// <summary>A king bed: a base, a mattress and a headboard (docs/specs/23-house-graybox.md rule 3.19.4).</summary>
        KING_BED,

        /// <summary>A bedside table with a drawer (docs/specs/23-house-graybox.md rule 3.19.4).</summary>
        NIGHTSTAND,

        /// <summary>A long, low chest of drawers against a wall (docs/specs/23-house-graybox.md rule 3.19.4).</summary>
        LONG_DRESSER,

        /// <summary>A two-seat couch (docs/specs/23-house-graybox.md rule 3.19.4).</summary>
        LOVESEAT,

        /// <summary>A one-seat upholstered chair with arms (docs/specs/23-house-graybox.md rule 3.19.4).</summary>
        ARMCHAIR,

        /// <summary>A small round pedestal table (docs/specs/23-house-graybox.md rule 3.19.4).</summary>
        SIDE_TABLE,
    }
}
