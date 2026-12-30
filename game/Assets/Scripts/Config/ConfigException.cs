using System;
using System.Collections.Generic;
using System.Linq;
using Golden.Core.Definitions;

namespace Golden.Config
{
    /// <summary>Thrown when configuration cannot be converted; holds every problem found.</summary>
    public sealed class ConfigException : Exception
    {
        /// <summary>Creates the exception for <paramref name="problems"/>.</summary>
        public ConfigException(IReadOnlyList<ConfigProblem> problems)
            : base("Configuration problems: " + string.Join("; ", problems.Select(p => $"{p.Path}: {p.Message}")))
        {
            Problems = problems;
        }

        /// <summary>Every problem, in the order found.</summary>
        public IReadOnlyList<ConfigProblem> Problems { get; }
    }
}
