namespace Golden.Core.Collection
{
    /// <summary>The outcome of a collection request and the hair it collected.</summary>
    public readonly struct CollectionResult
    {
        /// <summary>Creates a result.</summary>
        public CollectionResult(CollectionOutcome outcome, double collectedHair)
        {
            Outcome = outcome;
            CollectedHair = collectedHair;
        }

        /// <summary>What the request did.</summary>
        public CollectionOutcome Outcome { get; }

        /// <summary>Hair the request took: level hair moved into the container or banked, plus boss hair (docs/specs/27-final-boss.md rule 3.3.4).</summary>
        public double CollectedHair { get; }
    }
}
