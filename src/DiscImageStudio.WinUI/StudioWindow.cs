using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using DiscImageStudio.Burning;
using DiscImageStudio.Cd;
using DiscImageStudio.Core;
using DiscImageStudio.Localization;
using DiscImageStudio.Services;
using DiscImageStudio.ViewModels;
using DiscImageStudio.WinUI.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace DiscImageStudio.WinUI;

/// <summary>Main window: title bar, sidebar and the page host. The shell view model is the
/// WPF application's, created with the WPF dispatcher of this (the WinUI) UI thread.</summary>
internal sealed class StudioWindow : Window
{
    private readonly ShellViewModel _shell;
    private readonly AppSettingsStore _settingsStore;
    private readonly Grid _root = new();
    private readonly Border _pageHost = new();
    private readonly Dictionary<Workspace, Button> _nav = new();
    private AppSettings _settings;
    private readonly StudioDialogs _dialogs;
    private readonly Motion.ModalLayer _modal = new();
    private Pages.HomePage? _homePage;
    private readonly StackPanel _sidebar = new() { Width = 220, Padding = new Thickness(8, 8, 8, 8), Spacing = 2 };
    private readonly Grid _contentRoot = new();
    private readonly Button _settingsButton = new();
    private readonly Border _settingsBackdrop = new();
    private readonly Motion.ConnectedSurface _settingsSurface = new();
    private Pages.SettingsPage? _settingsPage;
    private readonly Pages.ToastHost _toasts;
    private readonly Pages.JobDock _dock;
    private Pages.ExportPage? _exportPage;
    private Pages.PreviewPage? _previewPage;

    internal Pages.PreviewPage? PreviewPage => _previewPage;
    private Pages.BurnPage? _burnPage;
    private Pages.BurnPage? _calibrationBurnPage;
    private Pages.Calibration.CalibrationPage? _calibrationPage;

    internal Pages.Calibration.CalibrationPage? CalibrationPage => _calibrationPage;

    internal Pages.JobDock Dock => _dock;

    internal Pages.ExportPage? ExportPage => _exportPage;

    internal Pages.BurnPage? BurnPage => _burnPage;

    internal Pages.ToastHost Toasts => _toasts;

    internal Pages.SettingsPage? SettingsPage => _settingsPage;

    internal Motion.ConnectedSurface SettingsSurface => _settingsSurface;

    internal Pages.HomePage? HomePage => _homePage;

    internal ShellViewModel Shell => _shell;

    internal StudioWindow(AppSettings settings, AppSettingsStore settingsStore)
    {
        _settings = settings;
        _settingsStore = settingsStore;
        Title = "Disc Image Studio";
        ExtendsContentIntoTitleBar = true;
        _shell = new ShellViewModel(System.Windows.Threading.Dispatcher.CurrentDispatcher, new WindowsImapiBurner());
        _dialogs = new StudioDialogs(() => _root.XamlRoot);
        _shell.Dialogs = new FileDialogService(FileDialogOwner);
        _shell.ConfirmHandler = _dialogs.ConfirmAsync;
        _shell.SaveConfirmationHandler = _dialogs.ThreeWayAsync;
        _shell.ShowProjectDialogAsyncHandler = ShowProjectDialogAsync;

        // Title bar: the drag region, then the settings gear, then room for the caption
        // buttons. The gear sits outside the element given to SetTitleBar so it takes clicks.
        var titleRow = new Grid { Height = 32 };
        titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(138) });
        var dragArea = new Grid { Padding = new Thickness(12, 0, 0, 0), Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent) };
        dragArea.Children.Add(new TextBlock
        {
            Text = "Disc Image Studio",
            VerticalAlignment = VerticalAlignment.Center,
            Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"],
        });
        titleRow.Children.Add(dragArea);
        _settingsButton.Width = 46;
        _settingsButton.Height = 32;
        _settingsButton.Padding = new Thickness(0);
        _settingsButton.CornerRadius = new CornerRadius(0);
        _settingsButton.BorderThickness = new Thickness(0);
        _settingsButton.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        _settingsButton.Content = Ui.Icon(MahApps.Metro.IconPacks.PackIconLucideKind.Settings, 16);
        _settingsButton.Click += (_, _) => _ = OpenSettingsAsync();
        Grid.SetColumn(_settingsButton, 1);
        titleRow.Children.Add(_settingsButton);
        SetTitleBar(dragArea);

        BuildSidebar();
        var pane = NativePalette.Gradient(pane: true);
        pane.Child = _sidebar;

        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var background = NativePalette.Gradient();
        Grid.SetRowSpan(background, 2);
        Grid.SetColumnSpan(background, 2);
        _root.Children.Add(background);
        Grid.SetColumnSpan(titleRow, 2);
        _root.Children.Add(titleRow);
        Grid.SetRow(_contentRoot, 1);
        Grid.SetColumnSpan(_contentRoot, 2);
        _contentRoot.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _contentRoot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _contentRoot.Children.Add(pane);
        // Page host + the job dock: jobs report in the chrome instead of switching pages.
        var work = new Grid();
        work.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        work.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        work.Children.Add(_pageHost);
        _dock = new Pages.JobDock(_shell);
        Grid.SetRow(_dock, 1);
        work.Children.Add(_dock);
        Grid.SetColumn(work, 1);
        _contentRoot.Children.Add(work);
        _root.Children.Add(_contentRoot);

        // Settings: opens out of the title-bar gear and folds back into it over a dimmed
        // backdrop that keeps the page it came from visible (WPF: 320 ms open, 240 ms close).
        _settingsBackdrop.Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0x66, 0, 0, 0));
        _settingsBackdrop.Visibility = Visibility.Collapsed;
        _settingsBackdrop.Opacity = 0;
        Grid.SetRow(_settingsBackdrop, 1);
        Grid.SetColumnSpan(_settingsBackdrop, 2);
        _root.Children.Add(_settingsBackdrop);
        _settingsSurface.Backdrop = _settingsBackdrop;
        _settingsSurface.OpenDuration = TimeSpan.FromMilliseconds(320);
        _settingsSurface.CloseDuration = TimeSpan.FromMilliseconds(240);
        Grid.SetRow(_settingsSurface, 1);
        Grid.SetColumnSpan(_settingsSurface, 2);
        _root.Children.Add(_settingsSurface);

        _toasts = new Pages.ToastHost(_shell);
        Grid.SetRowSpan(_toasts, 2);
        Grid.SetColumnSpan(_toasts, 2);
        _root.Children.Add(_toasts);

        Grid.SetRowSpan(_modal, 2);
        Grid.SetColumnSpan(_modal, 2);
        _root.Children.Add(_modal);
        Content = _root;
        ApplyTheme(_settings.Theme);

        _shell.PropertyChanged += OnShellChanged;
        L.LanguageChanged += OnLanguageChanged;
        ShowPage(_shell.CurrentWorkspace);
        UpdateDockVisibility();
        _root.Loaded += (_, _) =>
        {
            DesktopStartupLog.WindowLoaded();
            _shell.MarkWindowLoaded();
        };
        Closed += (_, _) => L.LanguageChanged -= OnLanguageChanged;
    }

    private void BuildSidebar()
    {
        _nav.Clear();
        _sidebar.Children.Clear();
        _sidebar.Children.Add(NavButton(L.T("Xaml.BackToHome"), Workspace.Home));
        _sidebar.Children.Add(Group(L.T("Xaml.GroupDiscMaking")));
        _sidebar.Children.Add(NavButton(L.T("Xaml.Design"), Workspace.Design));
        _sidebar.Children.Add(NavButton(L.T("Xaml.Export"), Workspace.Export));
        _sidebar.Children.Add(NavButton(L.T("Xaml.Burn"), Workspace.Burn));
        _sidebar.Children.Add(Group(L.T("Xaml.GroupCalibration")));
        _sidebar.Children.Add(NavButton(L.T("Xaml.Preview"), Workspace.Preview));
        _sidebar.Children.Add(NavButton(L.T("Xaml.Calibration"), Workspace.Calibration));
    }

    /// <summary>The UI is built in code, so a language switch rebuilds the chrome and the pages
    /// (the WPF window re-reads its bindings); view-model text is refreshed by the shell.</summary>
    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        _shell.Relocalize();
        BuildSidebar();
        _homePage = null;
        _designPage = null;
        _exportPage = null;
        _previewPage = null;
        _burnPage = null;
        _calibrationBurnPage = null;
        _calibrationPage = null;
        _pageHost.Child = null;
        ShowPage(_shell.CurrentWorkspace);
    }

    private void ApplyTheme(AppTheme theme)
        => _root.RequestedTheme = theme switch
        {
            AppTheme.Dark => ElementTheme.Dark,
            AppTheme.Light => ElementTheme.Light,
            _ => ElementTheme.Default,
        };

    private static TextBlock Group(string text) => new()
    {
        Text = text,
        Margin = new Thickness(12, 16, 0, 4),
        Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"],
        Opacity = 0.7,
    };

    private Button NavButton(string text, Workspace workspace)
    {
        var button = new Button
        {
            Content = text,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(12, 8, 12, 8),
        };
        button.Click += (_, _) =>
        {
            if (workspace == Workspace.Home) _shell.BackHomeCommand.Execute(null);
            else _shell.NavigateCommand.Execute(workspace);
        };
        _nav[workspace] = button;
        return button;
    }

    private void OnShellChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ShellViewModel.CurrentWorkspace)) ShowPage(_shell.CurrentWorkspace);
        if (e.PropertyName is nameof(ShellViewModel.IsJobDockVisible) or nameof(ShellViewModel.CurrentWorkspace) or nameof(ShellViewModel.IsJobRunning))
            UpdateDockVisibility();
    }

    private void UpdateDockVisibility()
        => _dock.Visibility = _shell.IsJobDockVisible ? Visibility.Visible : Visibility.Collapsed;

    internal Workspace ShownWorkspace { get; private set; }

    private Pages.Design.DesignPage? _designPage;

    internal Pages.Design.DesignPage? DesignPage => _designPage;

    private void ShowPage(Workspace workspace)
    {
        ShownWorkspace = workspace;
        foreach ((Workspace key, Button button) in _nav)
            button.FontWeight = key == workspace ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal;
        UIElement page = workspace == Workspace.Home
            ? _homePage ??= new Pages.HomePage(_shell.Home)
            : workspace == Workspace.Design
            ? _designPage ??= new Pages.Design.DesignPage(_shell.Design)
            : workspace == Workspace.Preview
            ? _previewPage ??= new Pages.PreviewPage(_shell.LivePreview)
            : workspace == Workspace.Export
            ? _exportPage ??= new Pages.ExportPage(_shell.Export, OpenCdExtraCommand)
            : workspace == Workspace.Burn
            ? _burnPage ??= new Pages.BurnPage(_shell.Burn, _shell)
            : workspace == Workspace.CalibrationBurn
            ? _calibrationBurnPage ??= new Pages.BurnPage(_shell.CalibrationBurn, _shell)
            : workspace == Workspace.Calibration
            ? _calibrationPage ??= new Pages.Calibration.CalibrationPage(_shell.Calibration, _shell)
            : new TextBlock
            {
                // Not ported yet: later 10.1.x deliveries replace these one by one.
                Text = workspace.ToString(),
                Margin = new Thickness(32),
                Style = (Style)Application.Current.Resources["TitleTextBlockStyle"],
            };
        if (_pageHost.Child == page) return;
        _pageHost.Child = page;
        Motion.StudioMotion.Enter(page);
    }

    internal Motion.ModalLayer Modal => _modal;

    /// <summary>The WPF MainWindow.ShowProjectDialog: the same view model, prefilled the same
    /// way for project settings, shown as a modal card.</summary>
    private Task<ProjectDialogResult?> ShowProjectDialogAsync(ProjectDialogRequest request)
    {
        ProjectDialogViewModel viewModel = new(
            _shell.State,
            request,
            new RecentTemplateStore(),
            _settings.DefaultProjectDirectory);
        if (request.EditMode && _shell.CurrentProject is { } project)
        {
            // Prefill from State so calibration-updated geometry shows its live values.
            viewModel.Family = project.Family;
            viewModel.Name = project.Name;
            if (project.Family == OpticalDiscFamily.Dvd)
            {
                viewModel.InnerRadiusText = _shell.State.DvdInnerRadius;
                viewModel.OuterRadiusText = _shell.State.DvdOuterRadius;
                viewModel.SectorsText = _shell.State.DvdTotalSectors;
                viewModel.UsableSectorsText = _shell.State.DvdUsableSectors;
                viewModel.PitchLinearText = _shell.State.DvdPitchLinear;
                viewModel.PitchQuadraticText = _shell.State.DvdPitchQuadratic;
                viewModel.PitchCubicText = _shell.State.DvdPitchCubic;
            }
            else if (project.Family == OpticalDiscFamily.BluRay)
            {
                viewModel.InnerRadiusText = _shell.State.BdInnerRadius;
                viewModel.OuterRadiusText = _shell.State.BdOuterRadius;
                viewModel.SectorsText = _shell.State.BdTotalSectors;
                viewModel.UsableSectorsText = _shell.State.BdUsableSectors;
                viewModel.PitchLinearText = _shell.State.BdPitchLinear;
                viewModel.PitchQuadraticText = _shell.State.BdPitchQuadratic;
                viewModel.PitchCubicText = _shell.State.BdPitchCubic;
            }
            else
            {
                viewModel.InnerRadiusText = _shell.State.CdInnerRadius;
                viewModel.OuterRadiusText = _shell.State.CdOuterRadius;
                viewModel.SectorsText = _shell.State.CdSectors;
                viewModel.UsableSectorsText = _shell.State.CdUsableSectors;
                viewModel.PitchLinearText = _shell.State.CdPitchLinear;
                viewModel.PitchQuadraticText = _shell.State.CdPitchQuadratic;
                viewModel.PitchCubicText = _shell.State.CdPitchCubic;
            }
        }

        var access = new Pages.StudioDialogsAccess(PickDirectory, _dialogs.ConfirmAsync);
        return Pages.ProjectDialog.ShowAsync(viewModel, _modal, access);
    }

    private string? PickDirectory(string initialDirectory)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = L.T("选择工程保存位置"),
            InitialDirectory = initialDirectory,
        };
        return dialog.ShowDialog(FileDialogOwner()) == true ? dialog.FolderName : null;
    }

    private System.Windows.Window? _fileDialogOwner;

    internal System.Windows.Window FileDialogOwner()
        => _fileDialogOwner ??= StudioDialogs.CreateFileDialogOwner(WinRT.Interop.WindowNative.GetWindowHandle(this));

    // ---- Settings (title bar gear) ----

    /// <summary>The WPF OpenSettingsDialog: settings grow out of the gear and, whatever ends
    /// the session (Save, Cancel, Back, Escape, a second gear click), fold back into it. A
    /// successful Save applies theme, language and cache folder at once.</summary>
    internal async Task OpenSettingsAsync()
    {
        if (_modal.IsOpen) return;
        if (_settingsPage is { IsActiveSession: true } open)
        {
            open.RequestClose();
            return;
        }
        var viewModel = new SettingsViewModel(_settings, _settingsStore) { IsBusyProvider = () => _shell.IsBusy };
        PropertyChangedEventHandler busyHandler = (_, args) =>
        {
            if (args.PropertyName == nameof(ShellViewModel.IsBusy)) viewModel.RefreshBusyState();
        };
        _shell.PropertyChanged += busyHandler;
        viewModel.RefreshBusyState();
        var page = new Pages.SettingsPage(viewModel, _dialogs, PickFolder);
        _settingsPage = page;
        _settingsSurface.Content = page;
        _settingsSurface.Open(() => _settingsButton);
        _contentRoot.IsHitTestVisible = false;
        page.Loaded += (_, _) => page.FocusFirst();
        Pages.SettingsOutcome outcome;
        try
        {
            outcome = await page.Completion;
        }
        finally
        {
            _shell.PropertyChanged -= busyHandler;
        }
        if (ReferenceEquals(_settingsPage, page))
        {
            _settingsSurface.Close();
            _contentRoot.IsHitTestVisible = true;
            _settingsButton.Focus(FocusState.Programmatic);
        }
        if (outcome is Pages.SettingsOutcome.Saved or Pages.SettingsOutcome.UpdateRequested && viewModel.SavedSettings is { } saved)
            ApplySettings(saved);
    }

    private void ApplySettings(AppSettings settings)
    {
        bool languageChanged = _settings.Language != settings.Language;
        _settings = settings;
        ApplyTheme(settings.Theme);
        if (languageChanged) L.SetLanguage(settings.Language);
        string cacheDirectory = TempFiles.TryConfigureCacheDirectory(settings.CacheDirectory);
        if (settings.CacheDirectory.Length > 0
            && !string.Equals(cacheDirectory, settings.CacheDirectory, StringComparison.OrdinalIgnoreCase))
        {
            _shell.ShowToast(L.T("缓存位置不可用"), L.T("已改用默认缓存目录。"), ToastKind.Warning);
        }
        if (languageChanged) _shell.ShowToast(L.T("语言设置已保存"), L.T("界面文字已立即更新。"), ToastKind.Info);
    }

    private string? PickFolder(string title, string? initialDirectory)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = title, Multiselect = false };
        string start = string.IsNullOrWhiteSpace(initialDirectory)
            ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            : initialDirectory;
        if (Directory.Exists(start)) dialog.InitialDirectory = start;
        return dialog.ShowDialog(FileDialogOwner()) == true ? dialog.FolderName : null;
    }

    // ---- CD Extra (Export page) ----

    private CommunityToolkit.Mvvm.Input.AsyncRelayCommand? _openCdExtra;

    /// <summary>The Export page's "打开刻录包工具…" button: the WPF OpenCdExtraCommand, opening
    /// the card instead of the WPF window, with the same enablement.</summary>
    internal CommunityToolkit.Mvvm.Input.AsyncRelayCommand OpenCdExtraCommand
    {
        get
        {
            if (_openCdExtra is null)
            {
                _openCdExtra = new CommunityToolkit.Mvvm.Input.AsyncRelayCommand(OpenCdExtraAsync, () => !_shell.IsBusy);
                _shell.BusyChanged += () => _openCdExtra.NotifyCanExecuteChanged();
            }
            return _openCdExtra;
        }
    }

    /// <summary>The WPF ExportViewModel.OpenCdExtraAsync, statement for statement.</summary>
    internal async Task OpenCdExtraAsync()
    {
        if (_modal.IsOpen) return;
        DiscParametersState state = _shell.Export.State;
        try
        {
            CdDiscParameters parameters = new(
                ParameterParser.ParsePositiveDouble(state.CdInnerRadius, "CD 内半径"),
                ParameterParser.ParsePositiveDouble(state.CdOuterRadius, "CD 外半径"),
                ParameterParser.ParsePositiveLong(state.CdSectors, "CD 扇区数"),
                PitchLinear: ParameterParser.ParseDouble(state.CdPitchLinear, "CD 轨距一次项"),
                PitchQuadratic: ParameterParser.ParseDouble(state.CdPitchQuadratic, "CD 轨距二次项"),
                PitchCubic: ParameterParser.ParseDouble(state.CdPitchCubic, "CD 轨距三次项"),
                UsableSectors: state.GetUsableSectors(OpticalDiscFamily.CompactDisc));
            parameters.Validate();
            string? composite = _shell.Export.HasLayers ? await _shell.Design.EnsureExportCompositeAsync() : null;
            await Pages.CdExtra.CdExtraCard.ShowAsync(composite, parameters, state.Tone, state.CdText, state.CdTrackTexts,
                _modal, FileDialogOwner, _dialogs.ConfirmAsync, WinRT.Interop.WindowNative.GetWindowHandle(this));
        }
        catch (Exception e) { _shell.ShowValidationError(e); }
    }

    internal Task RunSmokeAsync(string directory) => Validation.NativeSmoke.RunAsync(this, directory);
}
