using System;
using System.Collections.Generic;
using System.Globalization;
using Golden.Core.Equipment;
using Golden.Core.Market;

namespace Golden.Runtime.Text
{
    /// <summary>Every player-facing string, in one place so localization replaces one file (docs/standards/coding-conventions.md section 7).</summary>
    public static class GameText
    {
        /// <summary>The message for a full container (docs/specs/05-collection-and-equipment.md rule 3.5.6).</summary>
        public const string ContainerFull = "Container full. Empty it at the bin.";

        /// <summary>Shown when the main save was damaged and the backup loaded (docs/specs/09-persistence.md rule 3.7.1).</summary>
        public const string SaveRestored = "Your last save could not be read. Restored the previous save.";

        /// <summary>Shown when both saves were damaged and a new game started (rule 3.7.1).</summary>
        public const string SaveReset = "Your save could not be read. Started a new game. The damaged file was kept.";

        /// <summary>Shown when a save could not be written, at most once a minute (rule 3.7.3).</summary>
        public const string SaveFailed = "Could not save progress.";

        /// <summary>The message for a container at 90% or more (docs/specs/06-container.md rule 10).</summary>
        public const string ContainerAlmostFull = "Container almost full.";

        /// <summary>Why the bin cannot be used (docs/specs/07-economy-and-disposal.md rule 3.4.1).</summary>
        public const string ContainerEmpty = "Container is empty";

        /// <summary>The pantry's prompt (docs/specs/08-pantry-and-upgrades.md rule 3.3.1).</summary>
        public const string OpenPantry = "Open pantry";

        /// <summary>The pantry panel's footer (docs/specs/08-pantry-and-upgrades.md section 4.5).</summary>
        public const string PantryClose = "Esc or E to close";

        /// <summary>The price of a free offer (docs/specs/08-pantry-and-upgrades.md rule 3.3.4).</summary>
        public const string Free = "Free";

        /// <summary>The pantry panel's title (docs/specs/08-pantry-and-upgrades.md section 4.5).</summary>
        public const string PantryTitle = "Pantry";

        /// <summary>The price line of a one-level offer at its maximum (docs/specs/08-pantry-and-upgrades.md rule 3.3.4).</summary>
        public const string Owned = "Owned";

        /// <summary>The price line of a multi-level offer at its maximum (docs/specs/08-pantry-and-upgrades.md rule 3.3.4).</summary>
        public const string Maxed = "Maxed";

        /// <summary>The pantry row's buy button (docs/specs/08-pantry-and-upgrades.md rule 3.3.4).</summary>
        public const string Buy = "Buy";

        /// <summary>A closed door's prompt (docs/specs/13-doors.md rule 3.4.2).</summary>
        public const string OpenDoor = "Open door";

        /// <summary>Why a door held shut by hair does not open (docs/specs/13-doors.md rule 3.4.2).</summary>
        public const string DoorBlocked = "Blocked by hair";

        /// <summary>The pause menu's title (docs/specs/02-player-controller.md rule 3.5.2).</summary>
        public const string PauseTitle = "Paused";

        /// <summary>The pause menu's resume button (docs/specs/02-player-controller.md rule 3.5.2).</summary>
        public const string PauseResume = "Resume";

        /// <summary>The pause menu's help button (docs/specs/02-player-controller.md rule 3.5.2).</summary>
        public const string PauseHelp = "Help";

        /// <summary>The pause menu's exit button (docs/specs/02-player-controller.md rule 3.5.2).</summary>
        public const string PauseSaveAndExit = "Save and Exit";

        /// <summary>The pause menu's button that opens the Start Over confirmation (docs/specs/02-player-controller.md rule 3.5.8).</summary>
        public const string PauseStartOver = "Start Over";

        /// <summary>The Start Over confirmation's heading (rule 3.5.8).</summary>
        public const string StartOverTitle = "Start over?";

        /// <summary>The Start Over confirmation's warning (rule 3.5.8).</summary>
        public const string StartOverWarning = "This deletes all progress in this level: coins, tools, upgrades and cleaned rooms. It cannot be undone.";

        /// <summary>The Start Over confirmation's button that keeps the save (rule 3.5.8).</summary>
        public const string StartOverCancel = "Cancel";

        /// <summary>The Start Over confirmation's button that deletes the save and restarts the level (rule 3.5.8).</summary>
        public const string StartOverConfirm = "Delete Progress and Start Over";

        /// <summary>The help page's heading (docs/specs/02-player-controller.md rule 3.5.4).</summary>
        public const string HelpTitle = "Controls";

        /// <summary>The help page's button back to the pause menu (docs/specs/02-player-controller.md rule 3.5.4).</summary>
        public const string HelpBack = "Back";

        /// <summary>The help page's lines, in order (docs/specs/02-player-controller.md rule 3.5.4).</summary>
        public static IReadOnlyList<string> HelpLines => new[]
        {
            "Move: W, A, S, D",
            "Look: mouse or arrow keys",
            "Sprint: Shift. Jump: Space",
            "Use tool: left mouse button",
            "Interact, open doors, empty the bag: E",
            "Switch tools: 1 to 8 or mouse wheel",
            "Pause: Esc",
        };

        /// <summary>The dog bed's prompt (docs/specs/27-final-boss.md rule 3.2.6).</summary>
        public const string BeginFinalBattle = "Begin the final battle";

        /// <summary>The dog bed's prompt during a skippable intro (docs/specs/27-final-boss.md rule 3.4.3).</summary>
        public const string Skip = "Skip";

        /// <summary>The title card after the victory (docs/specs/27-final-boss.md rule 3.9.3).</summary>
        public const string TitleCard = "The house is clean.";

        /// <summary>The credits' skip prompt (docs/specs/27-final-boss.md rule 3.9.4).</summary>
        public const string EscSkip = "Esc  Skip";

        /// <summary>The end screen's title (docs/specs/27-final-boss.md rule 3.9.5).</summary>
        public const string EndTitle = "Golden";

        /// <summary>The end screen's button that starts over (docs/specs/27-final-boss.md rule 3.9.5).</summary>
        public const string NewGame = "New Game";

        /// <summary>The end screen's button that saves and quits (docs/specs/27-final-boss.md rule 3.9.5).</summary>
        public const string Quit = "Quit";

        /// <summary>The credits' lines above the campaign's stats (docs/specs/27-final-boss.md rule 3.9.3).</summary>
        public static IReadOnlyList<string> CreditsLines => new[]
        {
            "Golden",
            "A game about a golden retriever and her hair",
            "Thank you for playing.",
        };

        /// <summary>The phases of the final battle (docs/specs/27-final-boss.md rule 3.8.1).</summary>
        private const int BossPhaseCount = 3;

        /// <summary>Absorbs binary rounding, so 0.29 x 100 floors to 29, not 28.</summary>
        private const double FloorTolerance = 1e-9;

        /// <summary>Absorbs float-to-double widening of configured thresholds, so 0.9f counts as 0.90.</summary>
        private const double ThresholdTolerance = 1e-6;

        private const double AlmostFullAt = 0.90;
        private const double FullAt = 1.00;

        /// <summary><c>Clean &lt;floor(overall x 100)&gt;%</c>.</summary>
        public static string Cleanliness(double overall) =>
            string.Format(CultureInfo.InvariantCulture, "Clean {0}%", WholePercent(overall));

        /// <summary><c>&lt;name&gt;  &lt;floor(contents)&gt; / &lt;capacity&gt;</c>, the capacity without decimals when whole.</summary>
        public static string ContainerLabel(string name, double contents, double capacity) =>
            string.Format(CultureInfo.InvariantCulture, "{0}  {1} / {2}", name, Floor(contents), capacity.ToString("0.##", CultureInfo.InvariantCulture));

        /// <summary><c>&lt;tool name&gt;  &lt;Targeted or Area&gt;, &lt;Click or Hold&gt;</c>.</summary>
        public static string EquipmentLabel(EquipmentDefinition tool)
        {
            if (tool == null)
            {
                throw new ArgumentNullException(nameof(tool));
            }

            return string.Format(CultureInfo.InvariantCulture, "{0}  {1}, {2}", tool.DisplayName, TargetingName(tool.Targeting), ActivationName(tool.Activation));
        }

        /// <summary>The warning for a reached fill threshold (docs/specs/06-container.md rule 10).</summary>
        public static string ContainerWarning(double threshold)
        {
            if (threshold >= FullAt - ThresholdTolerance)
            {
                return ContainerFull;
            }

            if (threshold >= AlmostFullAt - ThresholdTolerance)
            {
                return ContainerAlmostFull;
            }

            return string.Format(CultureInfo.InvariantCulture, "Container {0}% full.", Math.Round(threshold * 100, MidpointRounding.AwayFromZero));
        }

        /// <summary><c>Deposit hair (&lt;contents rounded down&gt;)</c> (docs/specs/07-economy-and-disposal.md rule 3.4.1).</summary>
        public static string DepositPrompt(double contentsHair) =>
            string.Format(CultureInfo.InvariantCulture, "Deposit hair ({0})", Floor(contentsHair));

        /// <summary>The prompt under the crosshair for a usable station: <c>E  &lt;prompt&gt;</c> (docs/specs/03-interaction.md rule 5).</summary>
        public static string InteractPrompt(string prompt) => "E  " + prompt;

        /// <summary><c>Level &lt;level&gt;/&lt;max&gt;</c> (docs/specs/08-pantry-and-upgrades.md rule 3.3.4).</summary>
        public static string LevelLine(int level, int maxLevel) =>
            string.Format(CultureInfo.InvariantCulture, "Level {0}/{1}", level, maxLevel);

        /// <summary>A pantry cell's name: the offer's name, followed by the level for an offer of more than one level (docs/specs/29-pantry-menu.md rule 3.2.6.2).</summary>
        public static string CellName(string offerName, int level, int maxLevel) =>
            maxLevel > 1 ? string.Format(CultureInfo.InvariantCulture, "{0} {1}", offerName, level) : offerName;

        /// <summary><c>Requires &lt;name&gt;</c>, a locked row's status line (docs/specs/08-pantry-and-upgrades.md rule 3.3.4).</summary>
        public static string Requires(string prerequisiteName) => "Requires " + prerequisiteName;

        /// <summary><c>Free</c> for 0, <c>&lt;cost&gt; coin</c> for 1 and <c>&lt;cost&gt; coins</c> otherwise (docs/specs/08-pantry-and-upgrades.md rule 3.3.4).</summary>
        public static string Price(decimal costCoins)
        {
            if (costCoins == 0m)
            {
                return Free;
            }

            var amount = costCoins.ToString("0.##", CultureInfo.InvariantCulture);
            return costCoins == 1m ? amount + " coin" : amount + " coins";
        }

        /// <summary>An offer's effect line, each number with up to one decimal; empty for <see cref="EffectUnit.NONE"/> (docs/specs/08-pantry-and-upgrades.md rule 3.3.7).</summary>
        public static string EffectLine(OfferEffect effect)
        {
            if (effect == null)
            {
                throw new ArgumentNullException(nameof(effect));
            }

            switch (effect.Unit)
            {
                case EffectUnit.NONE:
                    return string.Empty;
                case EffectUnit.PERCENT:
                    return string.Format(CultureInfo.InvariantCulture, "{0} +{1}% to +{2}%", effect.Label, OneDecimal(effect.Before), OneDecimal(effect.After));
                case EffectUnit.FLAT:
                    return string.Format(CultureInfo.InvariantCulture, "{0} +{1} to +{2}", effect.Label, OneDecimal(effect.Before), OneDecimal(effect.After));
                case EffectUnit.COUNT:
                    return string.Format(CultureInfo.InvariantCulture, "{0} {1} to {2}", effect.Label, OneDecimal(effect.Before), OneDecimal(effect.After));
                default:
                    throw new ArgumentOutOfRangeException(nameof(effect), effect.Unit, "unknown effect unit");
            }
        }

        /// <summary>Why an offer cannot be applied; empty for <see cref="OfferRefusal.NONE"/> (docs/specs/08-pantry-and-upgrades.md rule 3.3.8).</summary>
        public static string Refusal(OfferRefusal refusal)
        {
            switch (refusal)
            {
                case OfferRefusal.NONE:
                    return string.Empty;
                case OfferRefusal.ALREADY_OWNED:
                    return "Already owned.";
                case OfferRefusal.NOT_AN_UPGRADE:
                    return "Your bag is already this big.";
                case OfferRefusal.HAS_BETTER_TOOL:
                    return "You already have a better utensil.";
                default:
                    throw new ArgumentOutOfRangeException(nameof(refusal), refusal, "unknown refusal");
            }
        }

        /// <summary>Why a purchase failed; empty for a purchase that succeeded (docs/specs/08-pantry-and-upgrades.md rule 3.3.8).</summary>
        public static string PurchaseFailure(PurchaseResult result, string prerequisiteName)
        {
            switch (result.Outcome)
            {
                case PurchaseOutcome.PURCHASED:
                    return string.Empty;
                case PurchaseOutcome.MAX_LEVEL:
                    return "Already at max level.";
                case PurchaseOutcome.NOT_APPLICABLE:
                    return Refusal(result.Refusal);
                case PurchaseOutcome.PREREQUISITE_MISSING:
                    return "Requires " + prerequisiteName + ".";
                case PurchaseOutcome.INSUFFICIENT_FUNDS:
                    return string.Format(CultureInfo.InvariantCulture, "Need {0} more coins.", result.ShortfallCoins.ToString("#,##0.0", CultureInfo.InvariantCulture));
                default:
                    throw new ArgumentOutOfRangeException(nameof(result), result.Outcome, "unknown purchase outcome");
            }
        }

        /// <summary>Goldie's sign, two lines: <c>Clean &lt;required&gt;% of the house to get access to Goldie's room</c> and <c>&lt;overall&gt;% clean</c>, both whole and floored (docs/specs/27-final-boss.md rule 3.1.5).</summary>
        public static string GoldieSign(double requiredCleanliness, double overallCleanliness) =>
            string.Format(
                CultureInfo.InvariantCulture,
                "Clean {0}% of the house to get access to Goldie's room\n{1}% clean",
                WholePercent(requiredCleanliness + ThresholdTolerance),
                WholePercent(overallCleanliness));

        /// <summary><c>Phase &lt;phase&gt; of 3</c> (docs/specs/27-final-boss.md rule 3.8.1).</summary>
        public static string BossPhase(int phase) =>
            string.Format(CultureInfo.InvariantCulture, "Phase {0} of {1}", phase, BossPhaseCount);

        /// <summary>A phase timer as <c>m:ss</c>, rounded up to the whole second (docs/specs/27-final-boss.md rule 3.8.1).</summary>
        public static string BossTimer(double seconds)
        {
            var whole = (long)Math.Max(0.0, Math.Ceiling(seconds - FloorTolerance));
            return string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", whole / 60, whole % 60);
        }

        /// <summary><c>&lt;n&gt; piles left</c> (docs/specs/27-final-boss.md rule 3.8.1).</summary>
        public static string BossPiles(int piles) =>
            string.Format(CultureInfo.InvariantCulture, "{0} piles left", piles);

        /// <summary><c>Wave &lt;k&gt; of &lt;waves&gt;</c> (docs/specs/27-final-boss.md rule 3.8.1).</summary>
        public static string BossWave(int wave, int waves) =>
            string.Format(CultureInfo.InvariantCulture, "Wave {0} of {1}", wave, waves);

        /// <summary><c>Campaign time &lt;h:mm:ss&gt;</c>, the seconds floored (docs/specs/27-final-boss.md rule 3.9.3).</summary>
        public static string CampaignTime(double seconds)
        {
            var whole = (long)Math.Max(0.0, Floor(seconds));
            return string.Format(CultureInfo.InvariantCulture, "Campaign time {0}:{1:00}:{2:00}", whole / 3600, (whole / 60) % 60, whole % 60);
        }

        /// <summary><c>Hair collected &lt;n&gt;</c>, whole, with thousands separators (docs/specs/27-final-boss.md rule 3.9.3).</summary>
        public static string HairCollected(double hair) =>
            "Hair collected " + Math.Max(0.0, Floor(hair)).ToString("#,##0", CultureInfo.InvariantCulture);

        /// <summary><c>Final battle attempts &lt;n&gt;</c> (docs/specs/27-final-boss.md rule 3.9.3).</summary>
        public static string FinalBattleAttempts(int attempts) =>
            string.Format(CultureInfo.InvariantCulture, "Final battle attempts {0}", attempts);

        /// <summary>A fraction from 0 to 1 as a whole percent, rounded down.</summary>
        internal static double WholePercent(double fraction) => Floor(fraction * 100);

        private static double Floor(double value) => Math.Floor(value + FloorTolerance);

        private static string OneDecimal(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);

        private static string TargetingName(Targeting targeting)
        {
            switch (targeting)
            {
                case Targeting.TARGETED:
                    return "Targeted";
                case Targeting.AREA:
                    return "Area";
                default:
                    throw new ArgumentOutOfRangeException(nameof(targeting), targeting, "unknown targeting");
            }
        }

        private static string ActivationName(Activation activation)
        {
            switch (activation)
            {
                case Activation.CLICK:
                    return "Click";
                case Activation.HOLD:
                    return "Hold";
                case Activation.THROW:
                    return "Throw";
                default:
                    throw new ArgumentOutOfRangeException(nameof(activation), activation, "unknown activation");
            }
        }
    }
}
