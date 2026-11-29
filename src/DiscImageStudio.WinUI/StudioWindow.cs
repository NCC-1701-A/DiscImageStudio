using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using DiscImageStudio.Burning;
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

        var titleBar = new Grid { Height = 32, Padding = new Thickness(12, 0, 0, 0) };
        titleBar.Children.Add(new TextBlock
        {
            Text = "Disc Image Studio",
            VerticalAlignment = VerticalAlignment.Center,
            Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"],
        });
        SetTitleBar(titleBar);

        var sidebar = new StackPanel { Width = 220, Padding = new Thickness(8, 8, 8, 8), Spacing = 2 };
        sidebar.Children.Add(NavButton(L.T("Xaml.BackToHome"), Workspace.Home));
        sidebar.Children.Add(Group(L.T("Xaml.GroupDiscMaking")));
        sidebar.Children.Add(NavButton(L.T("Xaml.Design"), Workspace.Design));
        sidebar.Children.Add(NavButton(L.T("Xaml.Export"), Workspace.Export));
        sidebar.Children.Add(NavButton(L.T("Xaml.Burn"), Workspace.Burn));
        sidebar.Children.Add(Group(L.T("Xaml.GroupCalibration")));
        sidebar.Children.Add(NavButton(L.T("Xaml.Preview"), Workspace.Preview));
        sidebar.Children.Add(NavButton(L.T("Xaml.Calibration"), Workspace.Calibration));
        var pane = NativePalette.Gradient(pane: true);
        pane.Child = sidebar;

        _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var background = NativePalette.Gradient();
        Grid.SetRowSpan(background, 2);
        Grid.SetColumnSpan(background, 2);
        _root.Children.Add(background);
        Grid.SetColumnSpan(titleBar, 2);
        _root.Children.Add(titleBar);
        Grid.SetRow(pane, 1);
        _root.Children.Add(pane);
        Grid.SetRow(_pageHost, 1);
        Grid.SetColumn(_pageHost, 1);
        _root.Children.Add(_pageHost);
        Grid.SetRowSpan(_modal, 2);
        Grid.SetColumnSpan(_modal, 2);
        _root.Children.Add(_modal);
        Content = _root;

        _shell.PropertyChanged += OnShellChanged;
        ShowPage(_shell.CurrentWorkspace);
        _root.Loaded += (_, _) => DesktopStartupLog.WindowLoaded();
    }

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
    }

    internal Workspace ShownWorkspace { get; private set; }

    private void ShowPage(Workspace workspace)
    {
        ShownWorkspace = workspace;
        foreach ((Workspace key, Button button) in _nav)
            button.FontWeight = key == workspace ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal;
        UIElement page = workspace == Workspace.Home
            ? _homePage ??= new Pages.HomePage(_shell.Home)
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

    private System.Windows.Window FileDialogOwner()
        => _fileDialogOwner ??= StudioDialogs.CreateFileDialogOwner(WinRT.Interop.WindowNative.GetWindowHandle(this));

    internal Task RunSmokeAsync(string directory) => Validation.NativeSmoke.RunAsync(this, directory);
}
