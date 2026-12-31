namespace Golden.Runtime.Architecture
{
    /// <summary>The kinds of house dressing that are not furniture (docs/specs/23-house-graybox.md rules 3.14 and 3.17).</summary>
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
    }
}
