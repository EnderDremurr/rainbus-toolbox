using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using Newtonsoft.Json;

namespace RainbusToolbox.Services.RepositoryServices;

public class SearchService(LocalizationManager localizationManager)
{
    private const int MaxResults = 2000;

    public async Task<List<FileSearchResult>> SearchAllLocalizationFiles(SearchQuery searchQuery,
        CancellationToken cancellationToken)
    {
        // keep bufs* anyway, cuz replacer would later need them
        var filePathsToSearch =
            Directory.GetFiles(localizationManager.PathToLocalization, "*.json", SearchOption.AllDirectories);

        var results = new ConcurrentQueue<FileSearchResult>();
        var resultCount = 0;

        await Parallel.ForEachAsync(
            filePathsToSearch,
            cancellationToken,
            (filePath, innerCancellationToken) =>
            {
                if (Volatile.Read(ref resultCount) >= MaxResults)
                    return ValueTask.CompletedTask;

                var result = SearchFile(filePath, searchQuery, innerCancellationToken);

                if (result is null)
                    return ValueTask.CompletedTask;

                Interlocked.Add(ref resultCount, result.TotalResults);
                results.Enqueue(result);

                return ValueTask.CompletedTask;
            });

        return [.. results.OrderBy(r => r.FileName, StringComparer.OrdinalIgnoreCase)];
    }


    // null = no hits in the file
    private FileSearchResult? SearchFile(string filePath, SearchQuery searchQuery, CancellationToken cancellationToken)
    {
        var comparison = searchQuery.MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

        if (string.IsNullOrEmpty(searchQuery.Query))
            return null;

        //whole word and regex is not implemented 4 now
        var fileName = Path.GetFileName(filePath);
        var searchHits = new List<SearchResultEntry>();

        try
        {
            using var reader = new JsonTextReader(File.OpenText(filePath));
            reader.DateParseHandling = DateParseHandling.None;

            var lastPropertyNameToken = string.Empty;

            int? dataListDepth = null;
            var currentEntryIndex = -1;

            while (reader.Read())
            {
                if (cancellationToken.IsCancellationRequested)
                    throw new TaskCanceledException();

                switch (reader.TokenType)
                {
                    case JsonToken.StartArray when
                        lastPropertyNameToken == "dataList" &&
                        reader.Depth == 1:
                        dataListDepth = reader.Depth;
                        currentEntryIndex = -1;
                        continue;
                    case JsonToken.EndArray when
                        dataListDepth == reader.Depth:
                        dataListDepth = null;
                        continue;
                }

                if (dataListDepth.HasValue &&
                    reader.TokenType == JsonToken.StartObject &&
                    reader.Depth == dataListDepth.Value + 1)
                {
                    currentEntryIndex++;
                    continue;
                }

                if (reader.TokenType == JsonToken.PropertyName)
                {
                    lastPropertyNameToken = (string)reader.Value!;
                    continue;
                }

                if (reader.TokenType != JsonToken.String)
                    continue;

                if (lastPropertyNameToken == "id" && !searchQuery.ReturnIDSearches)
                    continue;

                var text = (string)reader.Value!;

                var matchIndex = text.IndexOf(searchQuery.Query, comparison);
                if (matchIndex < 0)
                    continue;

                var startIndex = Math.Max(0, matchIndex - 20);
                var length = Math.Min(text.Length - startIndex, 300);
                var preview = text.Substring(startIndex, length)
                    .Replace("\n", " ")
                    .Replace("\r", " ")
                    .Replace("  ", " ");

                searchHits.Add(new SearchResultEntry(
                    lastPropertyNameToken,
                    currentEntryIndex, // TODO: add handling of nested depths later, as an array ig
                    filePath,
                    preview
                ));
            }
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            Log.Error(new JsonReaderException($"Ошибка при чтении файла {filePath}",
                e), "");
            return null;
        }

        var result = new FileSearchResult(fileName, filePath, [.. searchHits]);

        return result.TotalResults <= 0 ? null : result;
    }
}