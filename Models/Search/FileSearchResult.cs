using System.Collections.ObjectModel;

namespace RainbusToolbox.Models;

public record FileSearchResult(string FileName, string FullPath, ObservableCollection<SearchResultEntry> Results)
{
    public int TotalResults => Results.Count;
}