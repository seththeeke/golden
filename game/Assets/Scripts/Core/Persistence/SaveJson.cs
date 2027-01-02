using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Golden.Core.Persistence
{
    /// <summary>Writes and reads the save document's JSON (docs/specs/09-persistence.md rules 3.1 and 3.2).</summary>
    public static class SaveJson
    {
        private const string DateFormat = "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz";

        /// <summary>The document as JSON: indented with two spaces, invariant culture, round-trip doubles, "\n" line endings.</summary>
        public static string Serialize(SaveData data)
        {
            using var text = new StringWriter(CultureInfo.InvariantCulture) { NewLine = "\n" };
            using (var writer = new JsonTextWriter(text) { Formatting = Formatting.Indented, Indentation = 2, IndentChar = ' ' })
            {
                writer.WriteStartObject();
                writer.WritePropertyName("schemaVersion");
                writer.WriteValue(data.SchemaVersion);
                writer.WritePropertyName("campaignId");
                writer.WriteValue(data.CampaignId);
                writer.WritePropertyName("levelId");
                writer.WriteValue(data.LevelId);
                writer.WritePropertyName("createdAtUtc");
                writer.WriteValue(FormatDate(data.CreatedAtUtc));
                writer.WritePropertyName("lastSavedAtUtc");
                writer.WriteValue(FormatDate(data.LastSavedAtUtc));
                writer.WritePropertyName("activePlaytimeSeconds");
                writer.WriteValue(data.ActivePlaytimeSeconds);

                writer.WritePropertyName("wallet");
                writer.WriteStartObject();
                writer.WritePropertyName("balanceCoins");
                writer.WriteValue(data.Wallet.BalanceCoins);
                writer.WritePropertyName("carryHair");
                writer.WriteValue(data.Wallet.CarryHair);
                writer.WriteEndObject();

                writer.WritePropertyName("loadout");
                writer.WriteStartObject();
                writer.WritePropertyName("owned");
                WriteSortedStrings(writer, data.Loadout.Owned);
                writer.WritePropertyName("equipped");
                writer.WriteValue(data.Loadout.Equipped);
                writer.WriteEndObject();

                writer.WritePropertyName("container");
                writer.WriteStartObject();
                writer.WritePropertyName("containerId");
                writer.WriteValue(data.Container.ContainerId);
                writer.WritePropertyName("contentsHair");
                writer.WriteValue(data.Container.ContentsHair);
                writer.WriteEndObject();

                writer.WritePropertyName("offerLevels");
                writer.WriteStartObject();
                foreach (var pair in Sorted(data.OfferLevels))
                {
                    writer.WritePropertyName(pair.Key);
                    writer.WriteValue(pair.Value);
                }

                writer.WriteEndObject();

                writer.WritePropertyName("zones");
                writer.WriteStartObject();
                foreach (var pair in Sorted(data.Zones))
                {
                    writer.WritePropertyName(pair.Key);
                    writer.WriteValue(pair.Value);
                }

                writer.WriteEndObject();

                writer.WritePropertyName("openDoors");
                WriteSortedStrings(writer, data.OpenDoors);

                writer.WritePropertyName("boss");
                writer.WriteStartObject();
                if (data.Boss.Attempts is int attempts)
                {
                    writer.WritePropertyName("attempts");
                    writer.WriteValue(attempts);
                }

                writer.WritePropertyName("campaignComplete");
                writer.WriteValue(data.Boss.CampaignComplete);
                writer.WriteEndObject();

                writer.WritePropertyName("lifetime");
                writer.WriteStartObject();
                writer.WritePropertyName("hairCollected");
                writer.WriteValue(data.Lifetime.HairCollected);
                writer.WritePropertyName("hairDeposited");
                writer.WriteValue(data.Lifetime.HairDeposited);
                writer.WritePropertyName("coinsEarned");
                writer.WriteValue(data.Lifetime.CoinsEarned);
                writer.WritePropertyName("coinsSpent");
                writer.WriteValue(data.Lifetime.CoinsSpent);
                writer.WritePropertyName("deposits");
                writer.WriteValue(data.Lifetime.Deposits);
                if (data.Lifetime.BossHairCollected is double bossHair)
                {
                    writer.WritePropertyName("bossHairCollected");
                    writer.WriteValue(bossHair);
                }

                writer.WritePropertyName("coinsFound");
                writer.WriteValue(data.Lifetime.CoinsFound);
                writer.WritePropertyName("findsCollected");
                writer.WriteValue(data.Lifetime.FindsCollected);
                writer.WriteEndObject();

                writer.WritePropertyName("finds");
                writer.WriteStartObject();
                writer.WritePropertyName("progressHair");
                writer.WriteValue(data.Finds.ProgressHair);
                writer.WritePropertyName("firstCoinProgressHair");
                writer.WriteValue(data.Finds.FirstCoinProgressHair);
                writer.WritePropertyName("firstCoinGiven");
                writer.WriteValue(data.Finds.FirstCoinGiven);
                writer.WritePropertyName("nextId");
                writer.WriteValue(data.Finds.NextId);
                writer.WritePropertyName("pending");
                writer.WriteStartArray();
                foreach (var find in data.Finds.Pending)
                {
                    writer.WriteStartObject();
                    writer.WritePropertyName("id");
                    writer.WriteValue(find.Id);
                    writer.WritePropertyName("kind");
                    writer.WriteValue(find.Kind);
                    writer.WritePropertyName("zone");
                    writer.WriteValue(find.Zone);
                    writer.WritePropertyName("x");
                    writer.WriteValue(find.X);
                    writer.WritePropertyName("y");
                    writer.WriteValue(find.Y);
                    writer.WritePropertyName("z");
                    writer.WriteValue(find.Z);
                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
                writer.WriteEndObject();

                writer.WriteEndObject();
            }

            return text.ToString();
        }

        /// <summary>Parses <paramref name="text"/> into a JSON object; throws <see cref="SaveFormatException"/> for text that is not one JSON object.</summary>
        public static JObject Parse(string text)
        {
            try
            {
                using var reader = new JsonTextReader(new StringReader(text))
                {
                    DateParseHandling = DateParseHandling.None,
                    FloatParseHandling = FloatParseHandling.Decimal,
                    Culture = CultureInfo.InvariantCulture,
                };
                if (!reader.Read() || reader.TokenType != JsonToken.StartObject)
                {
                    throw new SaveFormatException("The save is not a JSON object.");
                }

                var document = JObject.Load(reader);
                while (reader.Read())
                {
                    // Only comments can follow the object: the reader throws for any other text.
                }

                return document;
            }
            catch (JsonException e)
            {
                throw new SaveFormatException("The save is not valid JSON: " + e.Message);
            }
        }

        /// <summary>Converts a document of the current schema; throws <see cref="SaveFormatException"/> naming the first missing or mistyped property.</summary>
        public static SaveData ToSaveData(JObject document)
        {
            var wallet = Object(document, "wallet");
            var loadout = Object(document, "loadout");
            var container = Object(document, "container");
            var lifetime = Object(document, "lifetime");
            var boss = Object(document, "boss");
            var finds = Object(document, "finds");
            return new SaveData
            {
                SchemaVersion = Int(document, "schemaVersion"),
                CampaignId = String(document, "campaignId"),
                LevelId = String(document, "levelId"),
                CreatedAtUtc = Date(document, "createdAtUtc"),
                LastSavedAtUtc = Date(document, "lastSavedAtUtc"),
                ActivePlaytimeSeconds = Double(document, "activePlaytimeSeconds"),
                Wallet = new WalletSave
                {
                    BalanceCoins = Decimal(wallet, "wallet.balanceCoins"),
                    CarryHair = Double(wallet, "wallet.carryHair"),
                },
                Loadout = new LoadoutSave
                {
                    Owned = Strings(loadout, "loadout.owned"),
                    Equipped = String(loadout, "loadout.equipped"),
                },
                Container = new ContainerSave
                {
                    ContainerId = String(container, "container.containerId"),
                    ContentsHair = Double(container, "container.contentsHair"),
                },
                OfferLevels = Map(document, "offerLevels", ParseInt),
                Zones = Map(document, "zones", ParseDouble),
                OpenDoors = Strings(document, "openDoors"),
                Boss = new BossSave
                {
                    Attempts = Optional(boss, "boss.attempts", ParseInt),
                    CampaignComplete = Bool(boss, "boss.campaignComplete"),
                },
                Lifetime = new LifetimeSave
                {
                    HairCollected = Double(lifetime, "lifetime.hairCollected"),
                    HairDeposited = Double(lifetime, "lifetime.hairDeposited"),
                    CoinsEarned = Decimal(lifetime, "lifetime.coinsEarned"),
                    CoinsSpent = Decimal(lifetime, "lifetime.coinsSpent"),
                    Deposits = Int(lifetime, "lifetime.deposits"),
                    BossHairCollected = Optional(lifetime, "lifetime.bossHairCollected", ParseDouble),
                    CoinsFound = Decimal(lifetime, "lifetime.coinsFound"),
                    FindsCollected = Int(lifetime, "lifetime.findsCollected"),
                },
                Finds = new FindsSave
                {
                    ProgressHair = Double(finds, "finds.progressHair"),
                    FirstCoinProgressHair = Double(finds, "finds.firstCoinProgressHair"),
                    FirstCoinGiven = Bool(finds, "finds.firstCoinGiven"),
                    NextId = Int(finds, "finds.nextId"),
                    Pending = Pending(finds),
                },
            };
        }

        /// <summary>The finds waiting on the floor; each needs every field of <see cref="FindSave"/>.</summary>
        private static List<FindSave> Pending(JObject finds)
        {
            var array = Required(finds, "finds.pending") as JArray ?? throw WrongType("finds.pending", "an array");
            var result = new List<FindSave>();
            foreach (var item in array)
            {
                var find = item as JObject ?? throw WrongType("finds.pending", "an array of objects");
                result.Add(new FindSave
                {
                    Id = Int(find, "finds.pending.id"),
                    Kind = String(find, "finds.pending.kind"),
                    Zone = String(find, "finds.pending.zone"),
                    X = Double(find, "finds.pending.x"),
                    Y = Double(find, "finds.pending.y"),
                    Z = Double(find, "finds.pending.z"),
                });
            }

            return result;
        }

        private static string FormatDate(DateTimeOffset value) => value.ToUniversalTime().ToString(DateFormat, CultureInfo.InvariantCulture);

        private static IEnumerable<KeyValuePair<string, T>> Sorted<T>(IDictionary<string, T> map)
        {
            var pairs = new List<KeyValuePair<string, T>>(map);
            pairs.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
            return pairs;
        }

        private static void WriteSortedStrings(JsonWriter writer, IEnumerable<string> values)
        {
            var sorted = new List<string>(values);
            sorted.Sort(string.CompareOrdinal);
            writer.WriteStartArray();
            foreach (var value in sorted)
            {
                writer.WriteValue(value);
            }

            writer.WriteEndArray();
        }

        private static JToken Required(JObject parent, string path)
        {
            var name = path.Substring(path.LastIndexOf('.') + 1);
            return parent[name] ?? throw new SaveFormatException($"The save has no property {path}.");
        }

        private static SaveFormatException WrongType(string path, string expected) => new SaveFormatException($"The save's {path} must be {expected}.");

        private static JObject Object(JObject parent, string path) => Required(parent, path) as JObject ?? throw WrongType(path, "an object");

        private static string String(JObject parent, string path)
        {
            var token = Required(parent, path);
            return token.Type == JTokenType.String ? (string)token! : throw WrongType(path, "a string");
        }

        private static DateTimeOffset Date(JObject parent, string path) =>
            DateTimeOffset.TryParse(String(parent, path), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var value)
                ? value
                : throw WrongType(path, "a date and time");

        private static int Int(JObject parent, string path) => ParseInt(Required(parent, path), path);

        private static bool Bool(JObject parent, string path)
        {
            var token = Required(parent, path);
            return token.Type == JTokenType.Boolean ? (bool)token : throw WrongType(path, "true or false");
        }

        /// <summary>The value at <paramref name="path"/>, or null when the property is missing; throws for a mistyped one.</summary>
        private static T? Optional<T>(JObject parent, string path, Func<JToken, string, T> parse) where T : struct
        {
            var token = parent[path.Substring(path.LastIndexOf('.') + 1)];
            return token == null ? null : parse(token, path);
        }

        private static double Double(JObject parent, string path) => ParseDouble(Required(parent, path), path);

        private static decimal Decimal(JObject parent, string path) =>
            Number(Required(parent, path), path, s => decimal.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture));

        private static int ParseInt(JToken token, string path) =>
            token.Type == JTokenType.Integer
                ? Number(token, path, s => int.Parse(s, NumberStyles.Integer, CultureInfo.InvariantCulture))
                : throw WrongType(path, "an integer");

        private static double ParseDouble(JToken token, string path) =>
            Number(token, path, s => double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture));

        private static T Number<T>(JToken token, string path, Func<string, T> parse)
        {
            if (token.Type != JTokenType.Integer && token.Type != JTokenType.Float)
            {
                throw WrongType(path, "a number");
            }

            try
            {
                return parse(token.ToString(Formatting.None));
            }
            catch (OverflowException)
            {
                throw new SaveFormatException($"The save's {path} is out of range.");
            }
        }

        private static List<string> Strings(JObject parent, string path)
        {
            var array = Required(parent, path) as JArray ?? throw WrongType(path, "an array");
            var result = new List<string>();
            foreach (var item in array)
            {
                result.Add(item.Type == JTokenType.String ? (string)item! : throw WrongType(path, "an array of strings"));
            }

            return result;
        }

        private static SortedDictionary<string, T> Map<T>(JObject parent, string path, Func<JToken, string, T> parse)
        {
            var map = Object(parent, path);
            var result = new SortedDictionary<string, T>(StringComparer.Ordinal);
            foreach (var property in map.Properties())
            {
                result[property.Name] = parse(property.Value, path + "." + property.Name);
            }

            return result;
        }
    }
}
