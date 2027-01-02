using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Golden.Core.Persistence
{
    /// <summary>Brings a save document of any supported schema version to the current one (docs/specs/09-persistence.md rule 3.2).</summary>
    public static class SaveMigrations
    {
        /// <summary>The schema version <see cref="SaveJson.Serialize"/> writes.</summary>
        public const int CurrentSchemaVersion = 3;

        /// <summary>Applies every migration from the document's version to <see cref="CurrentSchemaVersion"/>; throws <see cref="SaveFormatException"/> for a missing, non-integer or unsupported version.</summary>
        public static JObject Migrate(JObject document) => Migrate(document, new Func<JObject, JObject>[] { MigrationV1ToV2, MigrationV2ToV3 });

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

        /// <summary>Schema 2 adds <c>boss</c> with 0 attempts and the campaign not complete, and <c>lifetime.bossHairCollected</c> 0 (docs/specs/27-final-boss.md rule 3.10.2).</summary>
        private static JObject MigrationV1ToV2(JObject document)
        {
            document["schemaVersion"] = 2;
            document["boss"] = new JObject { ["attempts"] = 0, ["campaignComplete"] = false };
            if (document["lifetime"] is JObject lifetime)
            {
                lifetime["bossHairCollected"] = 0.0;
            }

            return document;
        }

        /// <summary>Schema 3 adds finds (docs/specs/31-hair-finds.md rule 3.2.3): none pending, the first coin still to come.</summary>
        private static JObject MigrationV2ToV3(JObject document)
        {
            document["schemaVersion"] = 3;
            document["finds"] = new JObject
            {
                ["progressHair"] = 0.0,
                ["firstCoinProgressHair"] = 0.0,
                ["firstCoinGiven"] = false,
                ["nextId"] = 1,
                ["pending"] = new JArray(),
            };
            if (document["lifetime"] is JObject lifetime)
            {
                lifetime["coinsFound"] = 0.0;
                lifetime["findsCollected"] = 0;
            }

            return document;
        }
    }
}
