using System;
using System.Globalization;
using Golden.Core.Equipment;

namespace Golden.Runtime.Text
{
    /// <summary>Every player-facing string, in one place so localization replaces one file (docs/standards/coding-conventions.md section 7).</summary>
    public static class GameText
    {
        /// <summary>The message for a full container (docs/specs/05-collection-and-equipment.md rule 3.5.6).</summary>
        public const string ContainerFull = "Container full. Empty it at the bin.";

        /// <summary>The message for a container at 90% or more (docs/specs/06-container.md rule 10).</summary>
        public const string ContainerAlmostFull = "Container almost full.";

        /// <summary>Why the bin cannot be used (docs/specs/07-economy-and-disposal.md rule 3.4.1).</summary>
        public const string ContainerEmpty = "Container is empty";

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

        /// <summary>A fraction from 0 to 1 as a whole percent, rounded down.</summary>
        internal static double WholePercent(double fraction) => Floor(fraction * 100);

        private static double Floor(double value) => Math.Floor(value + FloorTolerance);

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
                default:
                    throw new ArgumentOutOfRangeException(nameof(activation), activation, "unknown activation");
            }
        }
    }
}
