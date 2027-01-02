using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Golden.Core.Ids;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Golden.Core.Scenarios
{
    /// <summary>Reads scenario JSON (docs/specs/11-playground.md rule 3.1).</summary>
    public static class ScenarioParser
    {
        /// <summary>The comparisons <c>expect</c> accepts.</summary>
        internal const string Comparisons = "==, >=, <=, >, <";

        /// <summary>The scenario in <paramref name="json"/>; throws <see cref="ScenarioFormatException"/> naming the step index and the problem.</summary>
        public static Scenario Parse(string json)
        {
            JObject root;
            try
            {
                using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
                root = JObject.Load(reader);
            }
            catch (JsonException e)
            {
                throw new ScenarioFormatException(-1, $"not a JSON object: {e.Message}");
            }

            if (!(root["name"] is JValue { Type: JTokenType.String } name) || string.IsNullOrEmpty((string?)name))
            {
                throw new ScenarioFormatException(-1, "\"name\" must be a non-empty string");
            }

            if (!(root["steps"] is JArray steps))
            {
                throw new ScenarioFormatException(-1, "\"steps\" must be an array");
            }

            var parsed = new List<ScenarioStep>(steps.Count);
            for (var i = 0; i < steps.Count; i++)
            {
                parsed.Add(ParseStep(i, steps[i]));
            }

            return new Scenario((string)name!, parsed);
        }

        /// <summary>True when <paramref name="cmp"/> is one of <see cref="Comparisons"/>.</summary>
        internal static bool IsComparison(string cmp) => cmp == "==" || cmp == ">=" || cmp == "<=" || cmp == ">" || cmp == "<";

        private static ScenarioStep ParseStep(int index, JToken token)
        {
            if (!(token is JObject step))
            {
                throw new ScenarioFormatException(index, "a step must be an object");
            }

            if (!(step["op"] is JValue { Type: JTokenType.String } opToken))
            {
                throw new ScenarioFormatException(index, "\"op\" must be a string");
            }

            var opName = (string)opToken!;
            var op = OpOf(opName) ?? throw new ScenarioFormatException(index, $"unknown op \"{opName}\"");
            var args = new Dictionary<string, string>(StringComparer.Ordinal);
            var reader = new ArgReader(index, opName, step, args);
            switch (op)
            {
                case ScenarioOp.WALK_TO:
                    ReadDestination(reader, step, index);
                    break;
                case ScenarioOp.TARGET:
                    reader.Id("zone");
                    break;
                case ScenarioOp.CLICK:
                    reader.Count("count");
                    break;
                case ScenarioOp.HOLD:
                    reader.Seconds("seconds");
                    break;
                case ScenarioOp.COLLECT_UNTIL_FULL:
                    reader.Seconds("maxSeconds");
                    break;
                case ScenarioOp.INTERACT:
                    reader.Id("station");
                    break;
                case ScenarioOp.BUY:
                    reader.Id("item");
                    break;
                case ScenarioOp.EQUIP:
                    reader.Id("equipment");
                    break;
                case ScenarioOp.EXPECT:
                    reader.Text("path");
                    var cmp = reader.Text("cmp");
                    if (!IsComparison(cmp))
                    {
                        throw new ScenarioFormatException(index, $"{opName} \"cmp\" must be one of {Comparisons}, not \"{cmp}\"");
                    }

                    reader.Value("value");
                    break;
                case ScenarioOp.EXPECT_BLOCKED:
                    reader.Id("zone");
                    reader.Flag("blocked");
                    break;
                case ScenarioOp.MEASURE_RATE:
                    reader.Text("label");
                    break;
                case ScenarioOp.EXPECT_RATIO:
                    reader.Text("numerator");
                    reader.Text("denominator");
                    reader.Number("min");
                    break;
            }

            return new ScenarioStep(index, op, args);
        }

        private static void ReadDestination(ArgReader reader, JObject step, int index)
        {
            var forms = (step.ContainsKey("x") || step.ContainsKey("z") ? 1 : 0) + (step.ContainsKey("zone") ? 1 : 0) + (step.ContainsKey("station") ? 1 : 0);
            if (forms != 1)
            {
                throw new ScenarioFormatException(index, "walkTo needs exactly one of: \"x\" and \"z\", \"zone\", \"station\"");
            }

            if (step.ContainsKey("zone"))
            {
                reader.Id("zone");
            }
            else if (step.ContainsKey("station"))
            {
                reader.Id("station");
            }
            else
            {
                reader.Number("x");
                reader.Number("z");
            }
        }

        private static ScenarioOp? OpOf(string name) => name switch
        {
            "newGame" => ScenarioOp.NEW_GAME,
            "walkTo" => ScenarioOp.WALK_TO,
            "target" => ScenarioOp.TARGET,
            "click" => ScenarioOp.CLICK,
            "hold" => ScenarioOp.HOLD,
            "collectUntilFull" => ScenarioOp.COLLECT_UNTIL_FULL,
            "interact" => ScenarioOp.INTERACT,
            "buy" => ScenarioOp.BUY,
            "equip" => ScenarioOp.EQUIP,
            "saveAndReload" => ScenarioOp.SAVE_AND_RELOAD,
            "expect" => ScenarioOp.EXPECT,
            "expectBlocked" => ScenarioOp.EXPECT_BLOCKED,
            "measureRate" => ScenarioOp.MEASURE_RATE,
            "expectRatio" => ScenarioOp.EXPECT_RATIO,
            "collectFinds" => ScenarioOp.COLLECT_FINDS,
            _ => null,
        };

        /// <summary>Reads typed arguments of one step into its argument map.</summary>
        private readonly struct ArgReader
        {
            private readonly int _index;
            private readonly string _op;
            private readonly JObject _step;
            private readonly Dictionary<string, string> _args;

            public ArgReader(int index, string op, JObject step, Dictionary<string, string> args)
            {
                _index = index;
                _op = op;
                _step = step;
                _args = args;
            }

            public string Text(string key)
            {
                var value = Require(key);
                if (value.Type != JTokenType.String || string.IsNullOrEmpty((string?)value))
                {
                    throw Wrong(key, "a non-empty string");
                }

                return Store(key, (string)value!);
            }

            public void Id(string key)
            {
                var text = Text(key);
                if (!IdFormat.IsValid(text))
                {
                    throw new ScenarioFormatException(_index, $"{_op} \"{key}\" \"{text}\" is not a valid id (lowercase letters and digits joined by single hyphens)");
                }
            }

            public double Number(string key)
            {
                var value = Require(key);
                if (value.Type != JTokenType.Integer && value.Type != JTokenType.Float)
                {
                    throw Wrong(key, "a number");
                }

                var number = (double)value;
                if (double.IsNaN(number) || double.IsInfinity(number))
                {
                    throw Wrong(key, "a finite number");
                }

                Store(key, number.ToString("R", CultureInfo.InvariantCulture));
                return number;
            }

            public void Seconds(string key)
            {
                if (!(Number(key) > 0))
                {
                    throw Wrong(key, "a positive number");
                }
            }

            public void Count(string key)
            {
                var value = Require(key);
                if (value.Type != JTokenType.Integer || (long)value < 1 || (long)value > int.MaxValue)
                {
                    throw Wrong(key, "a positive integer");
                }

                Store(key, ((long)value).ToString(CultureInfo.InvariantCulture));
            }

            public void Flag(string key)
            {
                var value = Require(key);
                if (value.Type != JTokenType.Boolean)
                {
                    throw Wrong(key, "true or false");
                }

                Store(key, (bool)value ? "true" : "false");
            }

            public void Value(string key)
            {
                var value = Require(key);
                if (value.Type == JTokenType.String)
                {
                    Store(key, (string)value!);
                }
                else if (value.Type == JTokenType.Integer || value.Type == JTokenType.Float)
                {
                    Number(key);
                }
                else
                {
                    throw Wrong(key, "a number or a string");
                }
            }

            private JToken Require(string key) => _step[key] ?? throw new ScenarioFormatException(_index, $"{_op} is missing \"{key}\"");

            private ScenarioFormatException Wrong(string key, string expected) => new ScenarioFormatException(_index, $"{_op} \"{key}\" must be {expected}");

            private string Store(string key, string value)
            {
                _args[key] = value;
                return value;
            }
        }
    }
}
