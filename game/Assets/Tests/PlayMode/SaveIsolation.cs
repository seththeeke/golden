using Golden.Core.Services.Fakes;
using Golden.Runtime.Root;
using NUnit.Framework;

namespace Golden.Runtime.Tests
{
    /// <summary>Gives every PlayMode test a fresh in-memory save per session, so no test reads or overwrites the owner's saves (docs/specs/09-persistence.md rule 3.8.2).</summary>
    [SetUpFixture]
    public sealed class SaveIsolation
    {
        /// <summary>Points <see cref="GameRoot.SaveStorageOverride"/> at a new in-memory storage per session.</summary>
        [OneTimeSetUp]
        public void Isolate() => Reset();

        /// <summary>Clears the override.</summary>
        [OneTimeTearDown]
        public void Restore() => GameRoot.SaveStorageOverride = null;

        /// <summary>Sets the override back to a new in-memory storage per session; tests that share one storage across loads call it when done.</summary>
        public static void Reset() => GameRoot.SaveStorageOverride = () => new InMemorySaveStorage();
    }
}
