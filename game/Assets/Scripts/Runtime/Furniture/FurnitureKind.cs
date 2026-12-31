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
    }
}
