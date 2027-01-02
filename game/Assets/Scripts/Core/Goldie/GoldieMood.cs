namespace Golden.Core.Goldie
{
    /// <summary>Goldie's mood, set by how clean the house is (docs/specs/20-goldie-store.md rule 3.2).</summary>
    public enum GoldieMood
    {
        /// <summary>Below 30% clean: a happy, messy house; she wags and pants.</summary>
        PLAYFUL,

        /// <summary>From 30% to 60%: she notices her hair going; head tilts and perked ears.</summary>
        CURIOUS,

        /// <summary>From 60% up to the gate: her hair is nearly gone; knitted brows and impatient huffs.</summary>
        IMPATIENT,
    }
}
