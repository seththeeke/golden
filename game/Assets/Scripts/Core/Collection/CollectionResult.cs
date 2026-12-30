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

        /// <summary>Hair moved into the container.</summary>
        public double CollectedHair { get; }
    }
}
