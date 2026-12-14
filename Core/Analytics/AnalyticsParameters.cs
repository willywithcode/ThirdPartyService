namespace ThirdPartyService.Core.Analytics
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;

    public static class AnalyticsParameters
    {
        /// <summary>
        /// The value as one of the three types a typed backend stores: long (int, long, short, byte,
        /// bool as 0/1, enums), double (float, double, decimal) or string (everything else, null as "").
        /// </summary>
        public static object Normalize(object value) => value switch
        {
            null       => "",
            string s   => s,
            bool b     => b ? 1L : 0L,
            long l     => l,
            int i      => (long)i,
            short sh   => (long)sh,
            byte by    => (long)by,
            sbyte sb   => (long)sb,
            ushort us  => (long)us,
            uint ui    => (long)ui,
            ulong ul   => ul > long.MaxValue ? ul.ToString(CultureInfo.InvariantCulture) : (object)(long)ul,
            Enum e     => Convert.ToInt64(e, CultureInfo.InvariantCulture),
            double d   => d,
            float f    => (double)f,
            decimal m  => (double)m,
            _          => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "",
        };

        /// <summary>A typed copy of string parameters, every value kept as text.</summary>
        public static Dictionary<string, object> FromStrings(IReadOnlyDictionary<string, string> eventParams)
        {
            var typed = new Dictionary<string, object>(eventParams?.Count ?? 0);
            if (eventParams == null) return typed;
            foreach (var pair in eventParams) typed[pair.Key] = pair.Value ?? "";
            return typed;
        }

        /// <summary>A normalised copy, safe to keep after the caller reuses its dictionary.</summary>
        public static Dictionary<string, object> NormalizeAll(IReadOnlyDictionary<string, object> eventParams)
        {
            var typed = new Dictionary<string, object>(eventParams?.Count ?? 0);
            if (eventParams == null) return typed;
            foreach (var pair in eventParams) typed[pair.Key] = Normalize(pair.Value);
            return typed;
        }
    }
}
