using System;

namespace Golden.Core.Ids
{
    /// <summary>The id format: lowercase letters and digits in groups joined by single hyphens, at most 64 characters.</summary>
    public static class IdFormat
    {
        /// <summary>The longest valid id.</summary>
        public const int MaxLength = 64;

        /// <summary>True when <paramref name="value"/> matches <c>^[a-z0-9]+(-[a-z0-9]+)*$</c> and has at most 64 characters.</summary>
        public static bool IsValid(string? value)
        {
            if (string.IsNullOrEmpty(value) || value!.Length > MaxLength)
            {
                return false;
            }

            var previousHyphen = true;
            foreach (var c in value)
            {
                var isHyphen = c == '-';
                if (isHyphen)
                {
                    if (previousHyphen)
                    {
                        return false;
                    }
                }
                else if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')))
                {
                    return false;
                }

                previousHyphen = isHyphen;
            }

            return !previousHyphen;
        }

        /// <summary>Returns <paramref name="value"/> when it is a valid id; throws <see cref="ArgumentException"/> naming the id type and value otherwise.</summary>
        public static string Require(string? value, string idTypeName)
        {
            if (!IsValid(value))
            {
                throw new ArgumentException($"{idTypeName} '{value ?? "null"}' is not a valid id (lowercase letters and digits joined by single hyphens, at most {MaxLength} characters).", nameof(value));
            }

            return value!;
        }
    }
}
