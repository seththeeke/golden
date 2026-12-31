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


        /// <summary>A pinball machine: a cabinet on legs, a glass-covered playfield and a backbox (docs/specs/23-house-graybox.md rule 3.28).</summary>
        GAME_PINBALL,

        /// <summary>An upright arcade cabinet with a screen, a marquee and a control panel (rule 3.28).</summary>
        GAME_ARCADE_CABINET,

        /// <summary>A full-size pool table with felt, rails, pockets and balls (rule 3.28).</summary>
        GAME_POOL_TABLE,

        /// <summary>A regulation ping-pong table with a net (rule 3.28).</summary>
        GAME_PING_PONG_TABLE,

        /// <summary>One piece of the game room lounge's L sectional (rule 3.28).</summary>
        GAME_SECTIONAL,

        /// <summary>A bean bag chair (rule 3.28).</summary>
        GAME_BEAN_BAG,

        /// <summary>A long, low stand under the TV holding game consoles and controllers (rule 3.28).</summary>
        GAME_CONSOLE_STAND,

        /// <summary>The game room kitchenette's counter with a sink (rule 3.28).</summary>
        GAME_KITCHENETTE,

        /// <summary>A glass-door fridge holding rows of cans and bottles (rule 3.28).</summary>
        GAME_DRINKS_FRIDGE,


        /// <summary>A garden bench of wooden slats on stone pedestals (docs/specs/23-house-graybox.md rule 3.25.2).</summary>
        GARDEN_BENCH,


        /// <summary>A power rack with safeties and a loaded barbell (docs/specs/23-house-graybox.md rule 3.29).</summary>
        GYM_SQUAT_RACK,

        /// <summary>A plate storage tree with plates on its horns (docs/specs/23-house-graybox.md rule 3.29).</summary>
        GYM_PLATE_TREE,

        /// <summary>An adjustable flat and incline weight bench (docs/specs/23-house-graybox.md rule 3.29).</summary>
        GYM_BENCH,

        /// <summary>A two-tier dumbbell rack holding graded pairs (docs/specs/23-house-graybox.md rule 3.29).</summary>
        GYM_DUMBBELL_RACK,

        /// <summary>A treadmill with a belt deck, uprights and a console (docs/specs/23-house-graybox.md rule 3.29).</summary>
        GYM_TREADMILL,

        /// <summary>An elliptical trainer (docs/specs/23-house-graybox.md rule 3.29).</summary>
        GYM_ELLIPTICAL,

        /// <summary>An upright exercise bike (docs/specs/23-house-graybox.md rule 3.29).</summary>
        GYM_EXERCISE_BIKE,

        /// <summary>A rowing machine (docs/specs/23-house-graybox.md rule 3.29).</summary>
        GYM_ROWER,

        /// <summary>A cable machine: two towers with weight stacks, a crossbar, pulleys and cables (docs/specs/23-house-graybox.md rule 3.29).</summary>
        GYM_CABLE_MACHINE,

        /// <summary>A wall-mounted drinking fountain (docs/specs/23-house-graybox.md rule 3.29).</summary>
        GYM_WATER_FOUNTAIN,

        /// <summary>A freestanding shelf of towels (docs/specs/23-house-graybox.md rule 3.29).</summary>
        GYM_TOWEL_SHELF,


        /// <summary>A narrow console table against a hall wall (docs/specs/23-house-graybox.md rule 3.27).</summary>
        HALL_CONSOLE,


        /// <summary>A kid's full or queen bed: a platform, a mattress and a headboard (docs/specs/23-house-graybox.md rule 3.30.1).</summary>
        KID_BED,

        /// <summary>A kid's desk with a drawer (docs/specs/23-house-graybox.md rule 3.30.1).</summary>
        KID_DESK,

        /// <summary>A built-in closet with sliding doors (docs/specs/23-house-graybox.md rule 3.30.1).</summary>
        KID_CLOSET,

        /// <summary>A display pedestal for a hero prop (docs/specs/23-house-graybox.md rule 3.30.2).</summary>
        KID_PEDESTAL,

        /// <summary>A studio easel holding a canvas (docs/specs/23-house-graybox.md rule 3.30.3).</summary>
        KID_EASEL,

        /// <summary>A craft table in the studio corner (docs/specs/23-house-graybox.md rule 3.30.3).</summary>
        KID_CRAFT_TABLE,

        /// <summary>A tall painting table with paint jars and brushes (docs/specs/23-house-graybox.md rule 3.30.3).</summary>
        KID_PAINTING_STATION,

        /// <summary>A supply shelf of bins in the studio corner (docs/specs/23-house-graybox.md rule 3.30.3).</summary>
        KID_SUPPLY_SHELF,


        /// <summary>The pool's diving board on its pedestal at the deep end, with handrails (docs/specs/23-house-graybox.md rule 3.26.3).</summary>
        POOL_DIVING_BOARD,

        /// <summary>The pool's slide: a ladder, a platform and a curved chute into the shallow end (rule 3.26.3).</summary>
        POOL_SLIDE,

        /// <summary>A poolside lounger with a raised back (rule 3.26.3).</summary>
        POOL_LOUNGER,

        /// <summary>A poolside armchair (rule 3.26.3).</summary>
        POOL_CHAIR,

        /// <summary>A small round poolside table (rule 3.26.3).</summary>
        POOL_SIDE_TABLE,

        /// <summary>A lidded poolside storage bin (rule 3.26.3).</summary>
        POOL_STORAGE_BIN,

        /// <summary>The pool bar's counter (rule 3.26.3).</summary>
        POOL_BAR_COUNTER,

        /// <summary>A bar-height stool at the pool bar (rule 3.26.3).</summary>
        POOL_BAR_STOOL,

        /// <summary>The pool bar's backlit shelves of cocktail bottles (rule 3.26.3).</summary>
        POOL_BAR_SHELVES,

        /// <summary>The kitchen's glass-walled wine room of floor-to-ceiling racks full of bottles (docs/specs/23-house-graybox.md rule 3.18.4.9).</summary>
        KITCHEN_WINE_CELLAR,
    }
}
