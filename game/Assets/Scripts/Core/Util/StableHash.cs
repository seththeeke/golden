namespace Golden.Core.Util
{
    /// <summary>Hashes that never change between runs, machines or runtimes.</summary>
    public static class StableHash
    {
        private const uint OffsetBasis = 2166136261;
        private const uint Prime = 16777619;

        /// <summary>FNV-1a 32-bit over the UTF-16 code units of <paramref name="text"/>, as a non-negative long.</summary>
        public static long Fnv1a32(string text)
        {
            var hash = OffsetBasis;
            foreach (var unit in text)
            {
                hash ^= unit;
                hash = unchecked(hash * Prime);
            }

            return hash;
        }
    }
}
