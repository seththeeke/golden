namespace Golden.Core.Scenarios
{
    /// <summary>What a scenario step does (docs/specs/11-playground.md rule 3.1.3).</summary>
    public enum ScenarioOp
    {
        /// <summary><c>newGame</c>: starts a fresh session.</summary>
        NEW_GAME,

        /// <summary><c>walkTo</c>: walks to a point, a zone or a station.</summary>
        WALK_TO,

        /// <summary><c>target</c>: later collection steps aim at a zone.</summary>
        TARGET,

        /// <summary><c>click</c>: uses the click tool a number of times at its fastest rate.</summary>
        CLICK,

        /// <summary><c>hold</c>: holds the hold tool for a number of seconds.</summary>
        HOLD,

        /// <summary><c>collectUntilFull</c>: collects until the container has no space.</summary>
        COLLECT_UNTIL_FULL,

        /// <summary><c>interact</c>: runs a station's action.</summary>
        INTERACT,

        /// <summary><c>buy</c>: purchases a market offer.</summary>
        BUY,

        /// <summary><c>equip</c>: equips an owned tool.</summary>
        EQUIP,

        /// <summary><c>saveAndReload</c>: saves, reloads and compares the save JSON.</summary>
        SAVE_AND_RELOAD,

        /// <summary><c>expect</c>: compares a value of the save JSON.</summary>
        EXPECT,

        /// <summary><c>expectBlocked</c>: checks whether a zone blocks the player.</summary>
        EXPECT_BLOCKED,

        /// <summary><c>measureRate</c>: the next collection step records its rate under a label.</summary>
        MEASURE_RATE,

        /// <summary><c>expectRatio</c>: compares the ratio of two recorded rates.</summary>
        EXPECT_RATIO,
        /// <summary><c>collectFinds</c>: collects every find waiting on the floor, as walking over each does (docs/specs/32-hair-finds.md rule 3.5).</summary>
        COLLECT_FINDS,
    }
}
