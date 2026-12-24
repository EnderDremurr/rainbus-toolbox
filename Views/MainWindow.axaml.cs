using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using RainbusToolbox.ViewModels;
using RainbusToolbox.ViewModels.Tabs;

namespace RainbusToolbox.Views;

public partial class MainWindow : Window
{
    private Image? _bg;
    private TabControl? _mainTabs;
    private RadioButton? _tabFiles;
    private RadioButton? _tabHistory;
    private RadioButton? _tabOverview;
    private RadioButton? _tabRelease;
    private RadioButton? _tabSearch;

    private RadioButton? _tabTranslation;

    public MainWindow()
    {
        InitializeComponent();

        this.GetObservable(WindowStateProperty).Subscribe(state =>
        {
            var overlay = this.FindControl<Grid>("ResizeOverlay");
            if (overlay != null)
                overlay.IsHitTestVisible = state != WindowState.FullScreen;
        });

        Opened += (_, _) =>
        {
            _bg = this.FindControl<Image>("Bg");
            _mainTabs = this.FindControl<TabControl>("MainTabs");

            _tabTranslation = this.FindControl<RadioButton>("TabTranslation");
            _tabSearch = this.FindControl<RadioButton>("TabSearch");
            _tabFiles = this.FindControl<RadioButton>("TabFiles");
            _tabHistory = this.FindControl<RadioButton>("TabHistory");
            _tabOverview = this.FindControl<RadioButton>("TabOverview");
            _tabRelease = this.FindControl<RadioButton>("TabRelease");

            if (_bg != null)
            {
                var uri = new Uri("avares://RainbusToolbox/Assets/Backgrounds/TranslationBG.png");
                using var stream = AssetLoader.Open(uri);
                _bg.Source = new Bitmap(stream);
            }

            if (_mainTabs != null)
                _mainTabs.SelectionChanged += MainTabs_OnSelectionChanged;
        };
    }

    private void MainTabs_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_bg == null || _mainTabs == null)
            return;

        if (!Equals(e.Source, _mainTabs))
            return;

        _tabTranslation!.IsChecked = _mainTabs.SelectedIndex == 0;
        _tabSearch!.IsChecked = _mainTabs.SelectedIndex == 1;
        _tabFiles!.IsChecked = _mainTabs.SelectedIndex == 2;
        _tabHistory!.IsChecked = _mainTabs.SelectedIndex == 3;
        _tabOverview!.IsChecked = _mainTabs.SelectedIndex == 4;
        _tabRelease!.IsChecked = _mainTabs.SelectedIndex == 5;

        // Existing background logic
        var uri = _mainTabs.SelectedIndex switch
        {
            0 => "avares://RainbusToolbox/Assets/Backgrounds/TranslationBG.png",
            4 => "avares://RainbusToolbox/Assets/Backgrounds/ReleaseBG.png",
            1 => "avares://RainbusToolbox/Assets/Backgrounds/FilesBG.png",
            _ => "avares://RainbusToolbox/Assets/Backgrounds/TranslationBG.png"
        };

        using var stream = AssetLoader.Open(new Uri(uri));
        _bg.Source = new Bitmap(stream);

        var content = (_mainTabs.SelectedItem as TabItem)?.Content as Control;

        if (content?.DataContext is not IMainWindowTab tab)
            return;

        try
        {
            tab.OnTabOpened();
        }
        catch (Exception ex)
        {
            _ = App.Current.HandleNonFatalExceptionAsync(ex);
        }
    }


    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void TabNavigation_OnChecked(object? sender, RoutedEventArgs e)
    {
        if (sender is not RadioButton radio)
            return;

        if (DataContext is not MainWindowViewModel vm)
            return;

        vm.SelectedTabIndex = radio.Name switch
        {
            "TabTranslation" => 0,
            "TabSearch" => 1,
            "TabFiles" => 2,
            "TabHistory" => 3,
            "TabOverview" => 4,
            "TabRelease" => 5,
            _ => vm.SelectedTabIndex
        };
    }

    // Make entire title bar draggable
    private void TitleBar_OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e);
    }

    private void ResizeLeft(object? sender, PointerPressedEventArgs e)
    {
        BeginResizeDrag(WindowEdge.West, e);
    }

    private void ResizeRight(object? sender, PointerPressedEventArgs e)
    {
        BeginResizeDrag(WindowEdge.East, e);
    }

    private void ResizeTop(object? sender, PointerPressedEventArgs e)
    {
        BeginResizeDrag(WindowEdge.North, e);
    }

    private void ResizeBottom(object? sender, PointerPressedEventArgs e)
    {
        BeginResizeDrag(WindowEdge.South, e);
    }

    private void ResizeTopLeft(object? sender, PointerPressedEventArgs e)
    {
        BeginResizeDrag(WindowEdge.NorthWest, e);
    }

    private void ResizeTopRight(object? sender, PointerPressedEventArgs e)
    {
        BeginResizeDrag(WindowEdge.NorthEast, e);
    }

    private void ResizeBottomLeft(object? sender, PointerPressedEventArgs e)
    {
        BeginResizeDrag(WindowEdge.SouthWest, e);
    }

    private void ResizeBottomRight(object? sender, PointerPressedEventArgs e)
    {
        BeginResizeDrag(WindowEdge.SouthEast, e);
    }
}