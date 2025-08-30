using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace Peekguin.IO.Readers
{
    // NOTE (ID): Parser timestamp dari nama file screenshot
    public static class ScreenshotNameParser
    {
        // NOTE (ID): Jalur cepat tanpa regex untuk pola default "yyyy-MM-dd HH-mm-ss"
        public static bool TryGetTimestampFast(string nameNoExt, string inputPrefix, string inputDatePattern, out DateTime dt)
        {
            dt = default;
            if (string.IsNullOrEmpty(nameNoExt)) return false;
            if (inputDatePattern != "yyyy-MM-dd HH-mm-ss") return false;

            int idx = 0;
            if (!string.IsNullOrWhiteSpace(inputPrefix))
            {
                var expect = inputPrefix + " ";
                if (!nameNoExt.StartsWith(expect, StringComparison.Ordinal)) return false;
                idx = expect.Length;
            }
            if (idx + 19 > nameNoExt.Length) return false; // 19 = "yyyy-MM-dd HH-mm-ss"
            var slice = nameNoExt.Substring(idx, 19);

            return DateTime.TryParseExact(slice, inputDatePattern,
                CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out dt);
        }

        // NOTE (ID): Fallback generik (regex) untuk pola custom
        public static bool TryGetTimestamp(string filePath, string inputPrefix, string inputDatePattern, out DateTime dt)
        {
            dt = default;
            var name = Path.GetFileNameWithoutExtension(filePath);
            if (string.IsNullOrEmpty(name)) return false;

            string pattern = string.IsNullOrWhiteSpace(inputPrefix)
                ? @"(?<dt>\d{4}-\d{2}-\d{2}\s\d{2}-\d{2}-\d{2})"
                : @"^" + Regex.Escape(inputPrefix) + @"\s(?<dt>\d{4}-\d{2}-\d{2}\s\d{2}-\d{2}-\d{2})$";

            var m = Regex.Match(name, pattern, RegexOptions.Compiled);
            if (!m.Success) return false;

            return DateTime.TryParseExact(
                m.Groups["dt"].Value,
                inputDatePattern,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeLocal,
                out dt);
        }
    }
}
