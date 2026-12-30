using System;
using System.Globalization;

namespace Golden.Core.Ui
{
    /// <summary>Formats play time for the HUD (docs/specs/10-hud-and-devtools.md rule 3.1.4).</summary>
    public static class PlaytimeFormat
    {
        private const long SecondsPerMinute = 60;
        private const long SecondsPerHour = 3600;

        /// <summary><c>h:mm:ss</c> of the whole seconds rounded down; throws for a negative, NaN or infinite value.</summary>
        public static string Format(double seconds)
        {
            if (!(seconds >= 0) || double.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "must be finite and not negative");
            }

            var whole = (long)Math.Floor(seconds);
            var hours = whole / SecondsPerHour;
            var minutes = whole % SecondsPerHour / SecondsPerMinute;
            var rest = whole % SecondsPerMinute;
            return string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}", hours, minutes, rest);
        }
    }
}
