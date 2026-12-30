using Golden.Core.Util;
using NUnit.Framework;

namespace Golden.Core.Tests.Util
{
    public sealed class StableHashTests
    {
        [TestCase("", 2166136261L)]
        [TestCase("a", 3826002220L)]
        [TestCase("pg-pile-01", 2518764825L)]
        public void KnownValues(string text, long expected)
        {
            Assert.AreEqual(expected, StableHash.Fnv1a32(text));
        }

        [Test]
        public void IsNonNegative()
        {
            Assert.GreaterOrEqual(StableHash.Fnv1a32("a long text that wraps the hash many times over"), 0);
        }
    }
}
