using System.Text.RegularExpressions;

namespace RainbusToolbox.Utilities;

public static class RegexHelper
{
    public static Regex BuildRegex(
        string target,
        bool isRegex,
        bool matchCase,
        bool matchWholeWord)
    {
        var options = RegexOptions.Compiled | RegexOptions.CultureInvariant;

        if (!matchCase)
            options |= RegexOptions.IgnoreCase;

        var pattern = isRegex ? target : Regex.Escape(target);

        if (matchWholeWord)
            pattern = $@"\b(?:{pattern})\b";

        return new Regex(pattern, options, TimeSpan.FromSeconds(5));
    }
}