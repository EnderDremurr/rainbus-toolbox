using System.Collections.Concurrent;
using System.IO;
using System.Text.RegularExpressions;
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

        var regex = searchQuery.IsRegex || searchQuery.MatchWholeWord
            ? RegexHelper.BuildRegex(
                searchQuery.Query,
                searchQuery.IsRegex,
                searchQuery.MatchCase,
                searchQuery.MatchWholeWord)
            : null;

        await Parallel.ForEachAsync(
            filePathsToSearch,
            cancellationToken,
            (filePath, innerCancellationToken) =>
            {
                if (Volatile.Read(ref resultCount) >= MaxResults)
                    return ValueTask.CompletedTask;

                var result = SearchFile(filePath, searchQuery, regex, innerCancellationToken);

                if (result is null)
                    return ValueTask.CompletedTask;

                Interlocked.Add(ref resultCount, result.TotalResults);
                results.Enqueue(result);

                return ValueTask.CompletedTask;
            });

        return [.. results.OrderBy(r => r.FileName, StringComparer.OrdinalIgnoreCase)];
    }


    // null = no hits in the file
    private static FileSearchResult? SearchFile(
        string filePath,
        SearchQuery searchQuery,
        Regex? regex,
        CancellationToken cancellationToken)
    {
        var comparison = searchQuery.MatchCase
            ? StringComparison.Ordinal
            : StringComparison.OrdinalIgnoreCase;

        if (string.IsNullOrEmpty(searchQuery.Query))
            return null;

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

                int matchIndex;
                int matchLength;

                if (regex != null)
                {
                    var match = regex.Match(text);

                    if (!match.Success)
                        continue;

                    matchIndex = match.Index;
                    matchLength = match.Length;
                }
                else
                {
                    matchIndex = text.IndexOf(searchQuery.Query, comparison);

                    if (matchIndex < 0)
                        continue;

                    matchLength = searchQuery.Query.Length;
                }

                const int contextBefore = 40;
                const int contextAfter = 80;
                const int maxPreviewLength = 300;

                var startIndex = Math.Max(0, matchIndex - contextBefore);

                var endIndex = Math.Min(
                    text.Length,
                    Math.Max(
                        startIndex + maxPreviewLength,
                        matchIndex + matchLength + contextAfter
                    )
                );

                var preview = text.Substring(
                    startIndex,
                    endIndex - startIndex
                );

                var relativeMatchIndex = matchIndex - startIndex;

                preview = preview
                    .Insert(relativeMatchIndex + matchLength, "❮❮❮")
                    .Insert(relativeMatchIndex, "❯❯❯");

                preview = preview
                    .Replace("\n", " ")
                    .Replace("\r", " ")
                    .Replace("  ", " ");

                if (startIndex > 0)
                    preview = "…" + preview;

                if (endIndex < text.Length)
                    preview += "…";

                searchHits.Add(new SearchResultEntry(
                    lastPropertyNameToken,
                    currentEntryIndex,
                    filePath,
                    preview
                ));
            }
        }
        catch (RegexMatchTimeoutException)
        {
            Log.Warning("Regex search timed out in {FilePath}", filePath);
            return null;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            Log.Error(
                new JsonReaderException(
                    $"Ошибка при чтении файла {filePath}",
                    e
                ),
                "");

            return null;
        }

        var result = new FileSearchResult(
            fileName,
            filePath,
            [.. searchHits]
        );

        return result.TotalResults <= 0 ? null : result;
    }
}