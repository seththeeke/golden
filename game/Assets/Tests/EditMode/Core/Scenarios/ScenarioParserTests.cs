using System.Linq;
using System.IO;
using Golden.Core.Scenarios;
using NUnit.Framework;

namespace Golden.Core.Tests.Scenarios
{
    public sealed class ScenarioParserTests
    {
        private static string File(params string[] steps) => "{ \"name\": \"test\", \"steps\": [" + string.Join(",", steps) + "] }";

        private static ScenarioStep Single(string step) => ScenarioParser.Parse(File(step)).Steps[0];

        private static ScenarioFormatException Throws(string json) => Assert.Throws<ScenarioFormatException>(() => ScenarioParser.Parse(json))!;

        [Test]
        public void ParsesTheNameAndStepsInOrderWithTheirIndex()
        {
            var scenario = ScenarioParser.Parse(File("{\"op\":\"newGame\"}", "{\"op\":\"saveAndReload\"}"));
            Assert.AreEqual("test", scenario.Name);
            Assert.AreEqual(2, scenario.Steps.Count);
            Assert.AreEqual(new[] { 0, 1 }, new[] { scenario.Steps[0].Index, scenario.Steps[1].Index });
            Assert.AreEqual(ScenarioOp.NEW_GAME, scenario.Steps[0].Op);
            Assert.AreEqual(ScenarioOp.SAVE_AND_RELOAD, scenario.Steps[1].Op);
            CollectionAssert.IsEmpty(scenario.Steps[0].Args);
        }

        [TestCase("{\"op\":\"walkTo\",\"x\":1.5,\"z\":-2}", ScenarioOp.WALK_TO, "x=1.5;z=-2")]
        [TestCase("{\"op\":\"walkTo\",\"zone\":\"pg-pile-04\"}", ScenarioOp.WALK_TO, "zone=pg-pile-04")]
        [TestCase("{\"op\":\"walkTo\",\"station\":\"garbage-bin\"}", ScenarioOp.WALK_TO, "station=garbage-bin")]
        [TestCase("{\"op\":\"target\",\"zone\":\"zone-a\"}", ScenarioOp.TARGET, "zone=zone-a")]
        [TestCase("{\"op\":\"click\",\"count\":20}", ScenarioOp.CLICK, "count=20")]
        [TestCase("{\"op\":\"hold\",\"seconds\":2.5}", ScenarioOp.HOLD, "seconds=2.5")]
        [TestCase("{\"op\":\"collectUntilFull\",\"maxSeconds\":60}", ScenarioOp.COLLECT_UNTIL_FULL, "maxSeconds=60")]
        [TestCase("{\"op\":\"interact\",\"station\":\"pantry\"}", ScenarioOp.INTERACT, "station=pantry")]
        [TestCase("{\"op\":\"buy\",\"item\":\"lint-roller\"}", ScenarioOp.BUY, "item=lint-roller")]
        [TestCase("{\"op\":\"equip\",\"equipment\":\"tweezers\"}", ScenarioOp.EQUIP, "equipment=tweezers")]
        [TestCase("{\"op\":\"expect\",\"path\":\"wallet.balanceCoins\",\"cmp\":\">=\",\"value\":10}", ScenarioOp.EXPECT, "path=wallet.balanceCoins;cmp=>=;value=10")]
        [TestCase("{\"op\":\"expect\",\"path\":\"loadout.equipped\",\"cmp\":\"==\",\"value\":\"tweezers\"}", ScenarioOp.EXPECT, "path=loadout.equipped;cmp===;value=tweezers")]
        [TestCase("{\"op\":\"expectBlocked\",\"zone\":\"zone-a\",\"blocked\":true}", ScenarioOp.EXPECT_BLOCKED, "zone=zone-a;blocked=true")]
        [TestCase("{\"op\":\"expectBlocked\",\"zone\":\"zone-a\",\"blocked\":false}", ScenarioOp.EXPECT_BLOCKED, "zone=zone-a;blocked=false")]
        [TestCase("{\"op\":\"measureRate\",\"label\":\"tweezers\"}", ScenarioOp.MEASURE_RATE, "label=tweezers")]
        [TestCase("{\"op\":\"expectRatio\",\"numerator\":\"a\",\"denominator\":\"b\",\"min\":1.75}", ScenarioOp.EXPECT_RATIO, "numerator=a;denominator=b;min=1.75")]
        public void ParsesEveryOpWithItsArguments(string json, ScenarioOp op, string expected)
        {
            var step = Single(json);
            Assert.AreEqual(op, step.Op);
            var pairs = expected.Split(';');
            Assert.AreEqual(pairs.Length, step.Args.Count);
            foreach (var pair in pairs)
            {
                var split = pair.IndexOf('=');
                Assert.AreEqual(pair.Substring(split + 1), step.Args[pair.Substring(0, split)], pair);
            }
        }

        [Test]
        public void IgnoresArgumentsTheOpDoesNotTake()
        {
            CollectionAssert.IsEmpty(Single("{\"op\":\"newGame\",\"note\":\"start\"}").Args);
        }

        [Test]
        public void KeepsDateLikeStringValuesAsWritten()
        {
            Assert.AreEqual("2026-01-01T00:00:00Z", Single("{\"op\":\"expect\",\"path\":\"createdAtUtc\",\"cmp\":\"==\",\"value\":\"2026-01-01T00:00:00Z\"}").Args["value"]);
        }

        [Test]
        public void AnUnknownOpThrowsNamingTheStepIndex()
        {
            var e = Throws(File("{\"op\":\"newGame\"}", "{\"op\":\"teleport\"}"));
            Assert.AreEqual(1, e.StepIndex);
            StringAssert.StartsWith("Step 1: ", e.Message);
            StringAssert.Contains("unknown op \"teleport\"", e.Message);
        }

        [TestCase("{\"op\":\"click\"}", "click is missing \"count\"")]
        [TestCase("{\"op\":\"walkTo\",\"x\":1}", "walkTo is missing \"z\"")]
        [TestCase("{\"op\":\"walkTo\"}", "exactly one of")]
        [TestCase("{\"op\":\"expect\",\"path\":\"a\",\"cmp\":\"==\"}", "expect is missing \"value\"")]
        [TestCase("{\"op\":\"expectRatio\",\"numerator\":\"a\",\"denominator\":\"b\"}", "expectRatio is missing \"min\"")]
        [TestCase("{\"zone\":\"zone-a\"}", "\"op\" must be a string")]
        public void AMissingArgumentThrowsNamingTheStepIndex(string step, string problem)
        {
            var e = Throws(File("{\"op\":\"newGame\"}", "{\"op\":\"newGame\"}", step));
            Assert.AreEqual(2, e.StepIndex);
            StringAssert.Contains(problem, e.Message);
        }

        [TestCase("{\"op\":\"click\",\"count\":\"20\"}", "\"count\" must be a positive integer")]
        [TestCase("{\"op\":\"click\",\"count\":2.5}", "\"count\" must be a positive integer")]
        [TestCase("{\"op\":\"click\",\"count\":0}", "\"count\" must be a positive integer")]
        [TestCase("{\"op\":\"hold\",\"seconds\":0}", "\"seconds\" must be a positive number")]
        [TestCase("{\"op\":\"collectUntilFull\",\"maxSeconds\":\"60\"}", "\"maxSeconds\" must be a number")]
        [TestCase("{\"op\":\"walkTo\",\"x\":NaN,\"z\":0}", "\"x\" must be a finite number")]
        [TestCase("{\"op\":\"walkTo\",\"x\":1,\"z\":2,\"zone\":\"zone-a\"}", "exactly one of")]
        [TestCase("{\"op\":\"target\",\"zone\":4}", "\"zone\" must be a non-empty string")]
        [TestCase("{\"op\":\"target\",\"zone\":\"\"}", "\"zone\" must be a non-empty string")]
        [TestCase("{\"op\":\"expectBlocked\",\"zone\":\"zone-a\",\"blocked\":\"true\"}", "\"blocked\" must be true or false")]
        [TestCase("{\"op\":\"expect\",\"path\":\"a\",\"cmp\":\"!=\",\"value\":1}", "\"cmp\" must be one of")]
        [TestCase("{\"op\":\"expect\",\"path\":\"a\",\"cmp\":\"==\",\"value\":true}", "\"value\" must be a number or a string")]
        [TestCase("{\"op\":\"expect\",\"path\":\"a\",\"cmp\":\"==\",\"value\":null}", "\"value\" must be a number or a string")]
        [TestCase("{\"op\":\"measureRate\",\"label\":[]}", "\"label\" must be a non-empty string")]
        [TestCase("\"newGame\"", "a step must be an object")]
        [TestCase("{\"op\":3}", "\"op\" must be a string")]
        public void AWronglyTypedArgumentThrowsNamingTheStepIndex(string step, string problem)
        {
            var e = Throws(File("{\"op\":\"newGame\"}", step));
            Assert.AreEqual(1, e.StepIndex);
            StringAssert.Contains(problem, e.Message);
        }

        [TestCase("{\"op\":\"target\",\"zone\":\"Zone-A\"}")]
        [TestCase("{\"op\":\"walkTo\",\"zone\":\"zone--a\"}")]
        [TestCase("{\"op\":\"walkTo\",\"station\":\"garbage bin\"}")]
        [TestCase("{\"op\":\"interact\",\"station\":\"-pantry\"}")]
        [TestCase("{\"op\":\"buy\",\"item\":\"lint_roller\"}")]
        [TestCase("{\"op\":\"equip\",\"equipment\":\"tweezers-\"}")]
        [TestCase("{\"op\":\"expectBlocked\",\"zone\":\"pg.pile\",\"blocked\":true}")]
        public void ABadIdThrowsNamingTheStepIndex(string step)
        {
            var e = Throws(File(step));
            Assert.AreEqual(0, e.StepIndex);
            StringAssert.Contains("is not a valid id", e.Message);
        }

        [TestCase("not json", "not a JSON object")]
        [TestCase("[]", "not a JSON object")]
        [TestCase("{\"steps\":[]}", "\"name\" must be a non-empty string")]
        [TestCase("{\"name\":\"\",\"steps\":[]}", "\"name\" must be a non-empty string")]
        [TestCase("{\"name\":\"a\"}", "\"steps\" must be an array")]
        [TestCase("{\"name\":\"a\",\"steps\":{}}", "\"steps\" must be an array")]
        public void AProblemWithTheFileItselfNamesStepMinusOne(string json, string problem)
        {
            var e = Throws(json);
            Assert.AreEqual(-1, e.StepIndex);
            StringAssert.Contains(problem, e.Message);
        }

        [Test]
        public void CollectFindsTakesNoArguments()
        {
            var step = Single("{\"op\":\"collectFinds\"}");
            Assert.AreEqual(ScenarioOp.COLLECT_FINDS, step.Op);
            Assert.AreEqual(0, step.Args.Count);
        }

        [Test]
        public void ThePhase1LoopFileParses()
        {
            var scenario = ScenarioParser.Parse(System.IO.File.ReadAllText(Path.Combine("Assets", "DevTools", "Scenarios", "phase1-loop.json")));
            Assert.AreEqual("phase1-loop", scenario.Name);
            Assert.AreEqual(34, scenario.Steps.Count);
            Assert.AreEqual(ScenarioOp.NEW_GAME, scenario.Steps[0].Op);
            Assert.AreEqual(ScenarioOp.EXPECT_RATIO, scenario.Steps[32].Op);
            Assert.AreEqual(2, scenario.Steps.Count(step => step.Op == ScenarioOp.COLLECT_FINDS));
            Assert.AreEqual(ScenarioOp.SAVE_AND_RELOAD, scenario.Steps[33].Op);
        }
    }
}
