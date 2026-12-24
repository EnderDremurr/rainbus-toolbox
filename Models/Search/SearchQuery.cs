namespace RainbusToolbox.Models;

public record SearchQuery(string Query, bool IsRegex, bool ReturnIDSearches, bool MatchCase, bool MatchWholeWord);