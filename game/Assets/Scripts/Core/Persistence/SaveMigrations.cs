using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Golden.Core.Persistence
{
    /// <summary>Brings a save document of any supported schema version to the current one (docs/specs/09-persistence.md rule 3.2).</summary>
    public static class SaveMigrations
    {
        /// <summary>The schema version <see cref="SaveJson.Serialize"/> writes.</summary>
        public const int CurrentSchemaVersion = 1;

        /// <summary>Applies every migration from the document's version to <see cref="CurrentSchemaVersion"/>; throws <see cref="SaveFormatException"/> for a missing, non-integer or unsupported version.</summary>
        public static JObject Migrate(JObject document) => Migrate(document, Array.Empty<Func<JObject, JObject>>());

        /// <summary>Applies <paramref name="steps"/>, where step <c>i</c> migrates version <c>i + 1</c> to <c>i + 2</c>, up to version <c>steps.Count + 1</c>.</summary>
        internal static JObject Migrate(JObject document, IReadOnlyList<Func<JObject, JObject>> steps)
        {
            var current = steps.Count + 1;
            var token = document["schemaVersion"] ?? throw new SaveFormatException("The save has no schemaVersion.");
            if (token.Type != JTokenType.Integer)
            {
                throw new SaveFormatException("The save's schemaVersion is not an integer.");
            }

            var version = ((JValue)token).Value is long whole ? whole : long.MaxValue;
            if (version < 1 || version > current)
            {
                throw new SaveFormatException($"The save's schemaVersion {token} is not supported; this game reads 1 to {current}.");
            }

            for (var from = (int)version; from < current; from++)
            {
                document = steps[from - 1](document);
            }

            return document;
        }
    }
}
