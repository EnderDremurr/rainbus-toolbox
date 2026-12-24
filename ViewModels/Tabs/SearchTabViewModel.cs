using System.Collections.ObjectModel;
using System.IO;
using System.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using RainbusToolbox.Services.RepositoryServices;
using RainbusToolbox.ViewModels.Misc;
using RainbusToolbox.ViewModels.Translation.Base;

namespace RainbusToolbox.ViewModels.Tabs;

/*

basically what i need:

- field to enter what to find at the top + toggle button to enable regex mode

- search through all the JSON!! files in /localize/


good things is that i can easily make "jump to" button to open needed file at needed place right away
i also can ignore ids, but for this it's probably better to add a toggle if you'd need to find something by id

next what, next i need to see how to make this not lag during the search itself, + properly fill the view so it won't lag too

i think i'd make search execute on focus loss, like i did with navigation manual input
realtime search like in vscode i feel will bee too sluggish due to serializations


plans for future:
- maybe make a replace field like in vscode (with force ignore for id fields)
- if i'd make a replace field, i can add a "create quick regex" button that'd copy current replacement into regex list

*/
public partial class SearchTabViewModel(
    SearchService searchService,
    TranslationTabViewModel translationTabViewModel) : ObservableObject, IMainWindowTab
{
    [ObservableProperty]
    private bool _includeIDs; // ignores ids by default but can be toogled

    [ObservableProperty]
    private bool _isRegex;

    private SearchQuery _lastQuery = null!;

    [ObservableProperty]
    private bool _matchCase;

    [ObservableProperty]
    private bool _matchWholeWord;

    [ObservableProperty]
    private string _replaceToText = string.Empty;

    private CancellationTokenSource? _searchCancellationTokenSource;

    [ObservableProperty]
    private string _searchStatus = "No searches yet...";

    [ObservableProperty]
    private string _textToSearch = string.Empty;

    public ObservableCollection<FileSearchResult> SearchResults { get; } = [];

    public Task OnTabOpened()
    {
        // something something, i guess add an automatic search refresh here + discord rpc as usual
        ProcessSearchCommand.Execute(null);
        return Task.CompletedTask;
    }

    // ReSharper disable once UnusedParameterInPartialMethod
    partial void OnIncludeIDsChanged(bool value)
    {
        ProcessSearchCommand.Execute(null);
    }

    // ReSharper disable once UnusedParameterInPartialMethod
    partial void OnIsRegexChanged(bool value)
    {
        ProcessSearchCommand.Execute(null);
    }

    // ReSharper disable once UnusedParameterInPartialMethod
    partial void OnMatchCaseChanged(bool value)
    {
        ProcessSearchCommand.Execute(null);
    }

    // ReSharper disable once UnusedParameterInPartialMethod
    partial void OnMatchWholeWordChanged(bool value)
    {
        ProcessSearchCommand.Execute(null);
    }


    [RelayCommand]
    public async Task ProcessSearch()
    {
        var query = new SearchQuery
        (
            TextToSearch,
            IsRegex,
            IncludeIDs,
            MatchCase,
            MatchWholeWord
        );

        if (query == _lastQuery)
            return;

        if (string.IsNullOrWhiteSpace(TextToSearch))
        {
            ClearPreviousResults();
            SearchStatus = "No searches yet...";
            return;
        }

        _searchCancellationTokenSource?.CancelAsync();
        _searchCancellationTokenSource?.Dispose();

        _searchCancellationTokenSource = new CancellationTokenSource();
        var token = _searchCancellationTokenSource.Token;

        ClearPreviousResults();

        LoadingScreenViewModel.StartLoading("Searching...");

        try
        {
            var results = await searchService.SearchAllLocalizationFiles(query, token);

            foreach (var result in results)
                SearchResults.Add(result);

            _lastQuery = query;
            SearchStatus = $"Found {results.Sum(r => r.TotalResults)} results in {results.Count} files";
        }
        catch (OperationCanceledException)
        {
            SearchStatus = "Search cancelled";
        }
        catch (Exception e)
        {
            SearchStatus = $"Search failed: {e.Message}";
            Log.Error(e, "");
        }
        finally
        {
            LoadingScreenViewModel.FinishLoading();
        }
    }

    [RelayCommand]
    public void ClearPreviousResults()
    {
        SearchResults.Clear();
    }

    [RelayCommand]
    public void RemoveFileFromSearchResults(FileSearchResult fileSearchResult)
    {
        SearchResults.Remove(fileSearchResult);
    }

    [RelayCommand]
    public void RemoveSearchEntry(SearchResultEntry searchResultEntry)
    {
        var fileEntry = SearchResults.FirstOrDefault(r => r.FullPath == searchResultEntry.FilePath);
        if (fileEntry == null)
            return;
        fileEntry.Results.Remove(searchResultEntry);
        if (fileEntry.TotalResults <= 0)
            RemoveFileFromSearchResults(fileEntry);
    }

    [RelayCommand]
    public void GoToFileRelatedToTheResult(SearchResultEntry searchResultEntry)
    {
        switch (translationTabViewModel)
        {
            case { IsFileLoaded: true } when
                translationTabViewModel.FileName == Path.GetFileName(searchResultEntry.FilePath):
                break;
            case { IsFileLoaded: true }:
                translationTabViewModel.SaveObjectFromCurrentEditorAndClose();
                break;
        }

        translationTabViewModel.LoadFile(searchResultEntry.FilePath);

        // TODO: figure out how the fuck am i supposed to find item by string id for certain files, prob will need some method in the base vms of translators
        if (searchResultEntry.ItemIndex != null)
        {
            var currentEditorViewModel = translationTabViewModel.CurrentEditor as TranslationEditorViewModelBase;
            currentEditorViewModel?.ManualNavigationUpdate(searchResultEntry.ItemIndex.ToString()!);
        }

        WeakReferenceMessenger.Default.Send(new MainWindowViewModel.OpenTranslationTabMessage());
    }
}