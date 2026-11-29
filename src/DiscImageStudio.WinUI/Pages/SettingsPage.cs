using System;
using System.Collections.Specialized;
using System.IO;
using System.Threading.Tasks;
using DiscImageStudio.Localization;
using DiscImageStudio.Services;
using DiscImageStudio.ViewModels;
using DiscImageStudio.WinUI.Motion;
using DiscImageStudio.WinUI.Services;
using MahApps.Metro.IconPacks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace DiscImageStudio.WinUI.Pages;

internal enum SettingsOutcome
{
    Cancelled,
    Saved,
    UpdateRequested,
}

/// <summary>
/// The WPF SettingsPage on SettingsViewModel: a back arrow and title, categories on the left
/// (General, Storage, Cleanup, About), the active category on the right, Save/Cancel at the
/// bottom. Nothing is applied until Save; Cancel, Back and Escape drop the edits, and unsaved
/// edits go through save/discard/cancel first. A session is one <see cref="Begin"/> → outcome.
/// </summary>
internal sealed class SettingsPage : UserControl
{
    private const int CleanupCategory = 3;
    private readonly SettingsViewModel _vm;
    private readonly StudioDialogs _dialogs;
    private readonly Func<string, string?, string?> _pickFolder;
    private readonly Binder _bind = new();
    private readonly Button[] _nav = new Button[4];
    private readonly UIElement[] _panels = new UIElement[4];
    private readonly ScrollViewer _scroller = new() { HorizontalScrollMode = ScrollMode.Disabled };
    private readonly StackPanel _column = new();
    private readonly StackPanel _cleanupItems = new();
    private readonly StackPanel _cleanupPackages = new() { Margin = new Thickness(0, 8, 0, 0) };
    private readonly TaskCompletionSource<SettingsOutcome> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _category = -1;
    private bool _isCloseFlowRunning;
    private string? _downloadedUpdatePath;

    internal SettingsPage(SettingsViewModel vm, StudioDialogs dialogs, Func<string, string?, string?> pickFolder)
    {
        _vm = vm;
        _dialogs = dialogs;
        _pickFolder = pickFolder;
        vm.PickDirectory = pickFolder;
        vm.ConfirmClearCache = () => dialogs.ConfirmAsync(
            L.T("清空缓存"),
            L.T("将删除本应用写入缓存目录的缩略图、合成图与预览图片。工程文件与导出文件不受影响。"),
            L.T("清空缓存"));
        vm.ConfirmUpdate = ConfirmUpdateAsync;
        vm.RequestUpdateRestart = RequestUpdateRestart;
        vm.Cleanup.Confirm = dialogs.ConfirmAsync;
        vm.Cleanup.PickDirectory = pickFolder;

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 12, 24, 8) };
        var back = new Button { Width = 40, Height = 40, Padding = new Thickness(0), Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent), BorderThickness = new Thickness(0), Content = Ui.Icon(PackIconLucideKind.ArrowLeft, 18) };
        ToolTipService.SetToolTip(back, L.T("Settings.Cancel"));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(back, L.T("Xaml.BackToHome"));
        back.Click += (_, _) => RequestClose();
        header.Children.Add(back);
        TextBlock title = Ui.Label(L.T("Settings.Settings"), "TitleTextBlockStyle");
        title.VerticalAlignment = VerticalAlignment.Center;
        title.Margin = new Thickness(12, 0, 0, 2);
        header.Children.Add(title);
        root.Children.Add(header);

        var body = new Grid();
        Grid.SetRow(body, 1);
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var nav = new StackPanel { Margin = new Thickness(12, 8, 12, 12), Spacing = 2 };
        (string Label, PackIconLucideKind Icon)[] categories =
        [
            (L.T("Settings.General"), PackIconLucideKind.SlidersHorizontal),
            (L.T("Settings.Storage"), PackIconLucideKind.HardDrive),
            (L.T("Xaml.About"), PackIconLucideKind.Info),
            (L.T("清理"), PackIconLucideKind.BrushCleaning),
        ];
        // Nav order matches the WPF page: General, Storage, Cleanup, About (indices 0, 1, 3, 2).
        foreach (int index in new[] { 0, 1, 3, 2 })
        {
            int category = index;
            var item = new Button
            {
                Content = Ui.IconText(categories[index].Icon, categories[index].Label),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
                BorderThickness = new Thickness(3, 0, 0, 0),
                Padding = new Thickness(12, 8, 12, 8),
            };
            item.Click += (_, _) => SelectCategory(category);
            _nav[index] = item;
            nav.Children.Add(item);
        }
        body.Children.Add(nav);

        _panels[0] = BuildGeneral();
        _panels[1] = BuildStorage();
        _panels[2] = BuildAbout();
        _panels[CleanupCategory] = BuildCleanup();
        foreach (UIElement panel in _panels) _column.Children.Add(panel);
        var content = new Grid { Margin = new Thickness(24, 0, 32, 24) };
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MaxWidth = 760 });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        content.Children.Add(_column);
        _scroller.Content = content;
        Grid.SetColumn(_scroller, 1);
        body.Children.Add(_scroller);
        root.Children.Add(body);

        var footer = new Border { BorderBrush = Ui.Brush("DividerStrokeColorDefaultBrush"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(24, 14, 24, 14) };
        Grid.SetRow(footer, 2);
        var footerGrid = new Grid { ColumnSpacing = 10 };
        footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var error = new TextBlock { Foreground = Ui.Brush("SystemFillColorCriticalBrush"), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 16, 0) };
        _bind.On(vm, () => error.Text = vm.ErrorMessage, nameof(SettingsViewModel.ErrorMessage));
        footerGrid.Children.Add(error);
        var cancel = new Button { Content = L.T("Settings.Cancel"), MinWidth = 88 };
        cancel.Click += (_, _) => RequestClose();
        Grid.SetColumn(cancel, 1);
        footerGrid.Children.Add(cancel);
        var save = new Button { Content = L.T("Settings.Save"), MinWidth = 88, Style = Ui.ButtonStyle("AccentButtonStyle") };
        save.Click += (_, _) => { if (_vm.TrySave()) Finish(SettingsOutcome.Saved); };
        Grid.SetColumn(save, 2);
        footerGrid.Children.Add(save);
        footer.Child = footerGrid;
        root.Children.Add(footer);
        // UserControl draws no Background of its own: the page sits on an in-app acrylic
        // surface, so the page behind is blurred instead of showing through the text. With
        // transparency effects off (or on battery saver) the brush falls back to a solid color.
        Border surface = NativePalette.Themed("StudioSettingsBrush");
        surface.Child = root;
        Content = surface;

        KeyDown += (_, e) =>
        {
            if (e.Key == Windows.System.VirtualKey.Escape && IsActiveSession)
            {
                RequestClose();
                e.Handled = true;
            }
        };
        SelectCategory(0);
    }

    internal Task<SettingsOutcome> Completion => _completion.Task;

    internal bool IsActiveSession => !_completion.Task.IsCompleted;

    internal string? PendingUpdatePath { get; private set; }

    internal int Category => _category;

    internal SettingsViewModel ViewModel => _vm;

    internal void FocusFirst() => _nav[Math.Max(0, _category)].Focus(FocusState.Programmatic);

    /// <summary>Back arrow, a second gear click and Escape all ask to leave; unsaved edits are
    /// confirmed first.</summary>
    internal void RequestClose()
    {
        if (!IsActiveSession) return;
        if (_vm.IsDirty)
        {
            if (_isCloseFlowRunning) return;
            _isCloseFlowRunning = true;
            _ = RunCloseConfirmationAsync();
            return;
        }
        Finish(SettingsOutcome.Cancelled);
    }

    private async Task RunCloseConfirmationAsync()
    {
        try
        {
            bool? decision = await _dialogs.ThreeWayAsync(
                L.T("有未保存的更改"),
                L.T("设置更改尚未保存。要保存吗？"),
                L.T("Settings.Save"),
                L.T("不保存"));
            if (decision is true)
            {
                if (_vm.TrySave()) Finish(SettingsOutcome.Saved);
                return;
            }
            if (decision is false) Finish(SettingsOutcome.Cancelled);
        }
        finally
        {
            _isCloseFlowRunning = false;
        }
    }

    private void Finish(SettingsOutcome outcome)
    {
        if (!IsActiveSession) return;
        _vm.CancelPendingOperations();
        if (outcome != SettingsOutcome.UpdateRequested) AppUpdateService.DiscardDownloadedUpdate(_downloadedUpdatePath);
        _bind.Dispose();
        _vm.Cleanup.Items.CollectionChanged -= OnCleanupItemsChanged;
        _vm.Cleanup.Packages.CollectionChanged -= OnCleanupPackagesChanged;
        _completion.TrySetResult(outcome);
    }

    /// <summary>This build is the side-by-side WinUI product; the update the WPF app downloads
    /// is the WPF installer, so the WinUI build reports a newer version but does not install it.</summary>
    private async Task<bool> ConfirmUpdateAsync(string version)
    {
        await _dialogs.ConfirmAsync(
            L.T("应用更新"),
            L.F($"发现新版本 {version}。WinUI 版暂不支持自动安装更新，请从 GitHub 下载。"),
            L.T("确定"));
        return false;
    }

    private bool RequestUpdateRestart(string downloadedPath)
    {
        _downloadedUpdatePath = downloadedPath;
        if (!_vm.TrySave()) return false;
        PendingUpdatePath = downloadedPath;
        Finish(SettingsOutcome.UpdateRequested);
        return true;
    }

    internal void SelectCategory(int index)
    {
        for (int i = 0; i < _nav.Length; i++)
        {
            bool active = i == index;
            _nav[i].BorderBrush = active ? Ui.Brush("AccentFillColorDefaultBrush") : new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            _nav[i].Background = active ? Ui.Brush("SubtleFillColorSecondaryBrush") : new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            _panels[i].Visibility = active ? Visibility.Visible : Visibility.Collapsed;
        }
        if (index == CleanupCategory && _category != index) _ = _vm.Cleanup.RefreshAsync();
        if (_category != index && _category >= 0 && IsLoaded)
        {
            _scroller.ChangeView(null, 0, null, true);
            StudioMotion.Enter(_column, 8);
        }
        _category = index;
    }

    // ---- Categories ----

    private static StackPanel PanelHead(string title, string subtitle)
    {
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock { Text = title, FontSize = 22 });
        if (subtitle.Length > 0)
        {
            TextBlock sub = Ui.Label(subtitle, "BodyTextBlockStyle", Ui.Brush("TextFillColorSecondaryBrush"));
            sub.Margin = new Thickness(0, 4, 0, 0);
            panel.Children.Add(sub);
        }
        return panel;
    }

    /// <summary>The WPF SectionCard: an icon and header over the card body.</summary>
    private static Border Section(string header, PackIconLucideKind icon, UIElement body, double top = 16)
    {
        var stack = new StackPanel();
        var head = Ui.IconText(icon, header, Ui.Brush("TextFillColorSecondaryBrush"));
        ((TextBlock)head.Children[1]).FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
        head.Margin = new Thickness(0, 0, 0, 12);
        stack.Children.Add(head);
        stack.Children.Add(body);
        return new Border
        {
            Margin = new Thickness(0, top, 0, 0),
            Padding = new Thickness(18, 16, 18, 16),
            CornerRadius = new CornerRadius(4),
            BorderThickness = new Thickness(1),
            Background = Ui.Brush("CardBackgroundFillColorDefaultBrush"),
            BorderBrush = Ui.Brush("CardStrokeColorDefaultBrush"),
            Child = stack,
        };
    }

    private UIElement BuildGeneral()
    {
        StackPanel panel = PanelHead(L.T("Settings.General"), L.T("Settings.AppearanceAndLanguagePreferences"));
        var theme = new StackPanel();
        theme.Children.Add(new TextBlock { Text = L.T("Settings.Theme"), Margin = new Thickness(0, 0, 0, 8) });
        var segments = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        string[] labels = [L.T("Settings.Dark"), L.T("Settings.Light"), L.T("Settings.System")];
        var buttons = new Microsoft.UI.Xaml.Controls.Primitives.ToggleButton[labels.Length];
        for (int i = 0; i < labels.Length; i++)
        {
            int index = i;
            buttons[i] = new Microsoft.UI.Xaml.Controls.Primitives.ToggleButton { Content = labels[i], MinWidth = 88 };
            buttons[i].Click += (_, _) => _vm.ThemeIndex = index;
            segments.Children.Add(buttons[i]);
        }
        _bind.On(_vm, () => { for (int i = 0; i < buttons.Length; i++) buttons[i].IsChecked = i == _vm.ThemeIndex; }, nameof(SettingsViewModel.ThemeIndex));
        theme.Children.Add(segments);
        panel.Children.Add(Section(L.T("Settings.Appearance"), PackIconLucideKind.Palette, theme, 20));

        var language = new ComboBox { MinWidth = 220 };
        foreach (string item in new[] { L.T("Settings.System"), L.T("Settings.SimplifiedChinese"), L.T("Settings.TraditionalChinese"), "English", "日本語", "Türkçe", "Español", "Čeština" })
            language.Items.Add(item);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(language, L.T("Settings.Language"));
        _bind.On(_vm, () => { if (language.SelectedIndex != _vm.LanguageIndex) language.SelectedIndex = _vm.LanguageIndex; }, nameof(SettingsViewModel.LanguageIndex));
        language.SelectionChanged += (_, _) => { if (language.SelectedIndex >= 0) _vm.LanguageIndex = language.SelectedIndex; };
        panel.Children.Add(Section(L.T("Settings.Language"), PackIconLucideKind.Languages, language));
        return panel;
    }

    private UIElement BuildStorage()
    {
        StackPanel panel = PanelHead(L.T("Settings.Storage"), L.T("Settings.DefaultLocationsForNewProjectsAndTemporaryFiles"));
        var locations = new StackPanel();
        locations.Children.Add(PathRow(L.T("Settings.DefaultProjectLocation"), 0,
            nameof(SettingsViewModel.DefaultProjectDirectory), () => _vm.DefaultProjectDirectory, v => _vm.DefaultProjectDirectory = v,
            _vm.DefaultProjectDirectoryPlaceholder, () => _vm.BrowseDefaultProjectDirectoryCommand.Execute(null), () => _vm.ResetDefaultProjectDirectoryCommand.Execute(null)));
        locations.Children.Add(PathRow(L.T("Settings.CacheLocation"), 18,
            nameof(SettingsViewModel.CacheDirectory), () => _vm.CacheDirectory, v => _vm.CacheDirectory = v,
            _vm.DefaultCacheDirectoryPlaceholder, () => _vm.BrowseCacheDirectoryCommand.Execute(null), () => _vm.ResetCacheDirectoryCommand.Execute(null)));
        panel.Children.Add(Section(L.T("Settings.Locations"), PackIconLucideKind.FolderCog, locations, 20));

        var cache = new StackPanel();
        var usage = new Grid();
        usage.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        usage.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var used = new TextBlock();
        var active = new TextBlock { FontSize = 12, Margin = new Thickness(10, 0, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, Foreground = Ui.Brush("TextFillColorSecondaryBrush") };
        Grid.SetColumn(active, 1);
        usage.Children.Add(used);
        usage.Children.Add(active);
        var message = new TextBlock { FontSize = 12, Margin = new Thickness(0, 6, 0, 0), Foreground = Ui.Brush("TextFillColorSecondaryBrush"), TextWrapping = TextWrapping.Wrap };
        _bind.On(_vm, () =>
        {
            used.Text = _vm.CacheUsageText;
            active.Text = _vm.ActiveCacheDirectory;
            ToolTipService.SetToolTip(active, _vm.ActiveCacheDirectory);
            message.Text = _vm.CacheMessage;
        }, nameof(SettingsViewModel.CacheUsageText), nameof(SettingsViewModel.ActiveCacheDirectory), nameof(SettingsViewModel.CacheMessage));
        cache.Children.Add(usage);
        cache.Children.Add(message);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 12, 0, 0) };
        var clear = new Button { Content = L.T("Settings.ClearCache") };
        clear.Click += (_, _) => { if (_vm.ClearCacheCommand.CanExecute(null)) _vm.ClearCacheCommand.Execute(null); };
        _bind.On(_vm, () => clear.IsEnabled = _vm.ClearCacheCommand.CanExecute(null), nameof(SettingsViewModel.IsBusy));
        var appData = new Button { Content = L.T("Settings.OpenAppDataFolder") };
        appData.Click += (_, _) => _vm.OpenAppDataDirectoryCommand.Execute(null);
        actions.Children.Add(clear);
        actions.Children.Add(appData);
        cache.Children.Add(actions);
        panel.Children.Add(Section(L.T("Settings.Cache"), PackIconLucideKind.Database, cache));
        return panel;
    }

    private FrameworkElement PathRow(string label, double top, string property, Func<string> get, Action<string> set,
        string placeholder, Action browse, Action reset)
    {
        var row = new StackPanel { Margin = new Thickness(0, top, 0, 0) };
        var head = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        head.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
        var resetButton = new Button { Content = L.T("Settings.Reset"), HorizontalAlignment = HorizontalAlignment.Right, FontSize = 12, Padding = new Thickness(8, 2, 8, 2), Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent), BorderThickness = new Thickness(0) };
        resetButton.Click += (_, _) => reset();
        head.Children.Add(resetButton);
        row.Children.Add(head);
        var field = new Grid { ColumnSpacing = 8 };
        field.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        field.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        field.Children.Add(_bind.TwoWay(new TextBox { PlaceholderText = placeholder }, _vm, property, get, set));
        var browseButton = new Button { Content = L.T("Xaml.Browse") };
        browseButton.Click += (_, _) => browse();
        Grid.SetColumn(browseButton, 1);
        field.Children.Add(browseButton);
        row.Children.Add(field);
        return row;
    }

    private UIElement BuildCleanup()
    {
        CleanupViewModel cleanup = _vm.Cleanup;
        StackPanel panel = PanelHead(L.T("清理"), L.T("删除缓存、日志和不再需要的刻录包，释放磁盘空间。"));
        panel.Children.Add(Section(L.T("缓存与记录"), PackIconLucideKind.HardDrive, _cleanupItems, 20));

        var packages = new StackPanel();
        packages.Children.Add(Ui.Label(L.T("这里列出 11.1.4 起准备或打开过的刻录包。更早的刻录包可以用“查找刻录包…”添加。"), "CaptionTextBlockStyle", Ui.Brush("TextFillColorSecondaryBrush")));
        packages.Children.Add(_cleanupPackages);
        var none = new TextBlock { Text = L.T("还没有记录的刻录包。"), Margin = new Thickness(0, 10, 0, 0), Foreground = Ui.Brush("TextFillColorSecondaryBrush") };
        _bind.On(cleanup, () => none.Visibility = cleanup.HasPackages ? Visibility.Collapsed : Visibility.Visible, nameof(CleanupViewModel.HasPackages));
        packages.Children.Add(none);
        var packageActions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 12, 0, 0) };
        var selectAll = new Button { Content = L.T("全选") };
        selectAll.Click += (_, _) => cleanup.SelectAllPackagesCommand.Execute(null);
        var find = new Button { Content = L.T("查找刻录包…") };
        find.Click += (_, _) => cleanup.FindPackagesCommand.Execute(null);
        packageActions.Children.Add(selectAll);
        packageActions.Children.Add(find);
        packages.Children.Add(packageActions);
        panel.Children.Add(Section(L.T("CD Extra 刻录包"), PackIconLucideKind.PackageOpen, packages));

        var bottom = new Grid { Margin = new Thickness(0, 20, 0, 0), ColumnSpacing = 8 };
        bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var status = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        var selection = new TextBlock();
        var message = new TextBlock { FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0), Foreground = Ui.Brush("TextFillColorSecondaryBrush") };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetLiveSetting(message, Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        status.Children.Add(selection);
        status.Children.Add(message);
        bottom.Children.Add(status);
        var refresh = new Button { Content = Ui.IconText(PackIconLucideKind.RefreshCw, L.T("重新计算")), Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent), BorderThickness = new Thickness(0) };
        refresh.Click += (_, _) => cleanup.RefreshAgainCommand.Execute(null);
        Grid.SetColumn(refresh, 1);
        bottom.Children.Add(refresh);
        var clean = new Button { Content = L.T("清理所选"), MinWidth = 96, Background = Ui.Brush("SystemFillColorCriticalBrush"), Foreground = new SolidColorBrush(Microsoft.UI.Colors.White) };
        clean.Click += (_, _) => { if (cleanup.CleanCommand.CanExecute(null)) cleanup.CleanCommand.Execute(null); };
        Grid.SetColumn(clean, 2);
        bottom.Children.Add(clean);
        _bind.On(cleanup, () =>
        {
            selection.Text = cleanup.SelectionText;
            message.Text = cleanup.Message;
            clean.IsEnabled = cleanup.CleanCommand.CanExecute(null);
            refresh.IsEnabled = cleanup.RefreshAgainCommand.CanExecute(null);
        }, nameof(CleanupViewModel.SelectionText), nameof(CleanupViewModel.Message), nameof(CleanupViewModel.IsBusy),
            nameof(CleanupViewModel.IsScanning), nameof(CleanupViewModel.IsCleaning));
        panel.Children.Add(bottom);

        cleanup.Items.CollectionChanged += OnCleanupItemsChanged;
        cleanup.Packages.CollectionChanged += OnCleanupPackagesChanged;
        BuildCleanupItems();
        BuildCleanupPackages();
        return panel;
    }

    private void OnCleanupItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => BuildCleanupItems();

    private void OnCleanupPackagesChanged(object? sender, NotifyCollectionChangedEventArgs e) => BuildCleanupPackages();

    private void BuildCleanupItems()
    {
        _cleanupItems.Children.Clear();
        foreach (CleanupItemViewModel item in _vm.Cleanup.Items)
        {
            var grid = new Grid { Padding = new Thickness(0, 10, 0, 10) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var check = new CheckBox { MinWidth = 0, VerticalAlignment = VerticalAlignment.Center };
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(check, item.Title);
            check.Click += (_, _) => item.IsSelected = check.IsChecked == true;
            grid.Children.Add(check);
            FrameworkElement icon = Ui.Icon(item.Icon, 18, Ui.Brush("TextFillColorTertiaryBrush"));
            icon.Margin = new Thickness(4, 0, 12, 0);
            icon.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(icon, 1);
            grid.Children.Add(icon);
            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            text.Children.Add(new TextBlock { Text = item.Title });
            text.Children.Add(new TextBlock { Text = item.Description, FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0), Foreground = Ui.Brush(item.IsRisky ? "SystemFillColorCautionBrush" : "TextFillColorSecondaryBrush") });
            Grid.SetColumn(text, 2);
            grid.Children.Add(text);
            var size = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) };
            Grid.SetColumn(size, 3);
            grid.Children.Add(size);
            _bind.On(item, () =>
            {
                check.IsChecked = item.IsSelected;
                check.IsEnabled = item.HasContent;
                size.Text = item.SizeText;
            }, nameof(CleanupItemViewModel.IsSelected), nameof(CleanupItemViewModel.Items), nameof(CleanupItemViewModel.SizeText), nameof(CleanupItemViewModel.Bytes));
            var row = new Border { Child = grid, BorderBrush = Ui.Brush("DividerStrokeColorDefaultBrush"), BorderThickness = new Thickness(0, 0, 0, 1), Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent) };
            // A click anywhere on the row toggles it (the WPF row's MouseBinding).
            row.Tapped += (_, e) => { if (e.OriginalSource is not CheckBox && item.HasContent) item.ToggleCommand.Execute(null); };
            _cleanupItems.Children.Add(row);
        }
    }

    private void BuildCleanupPackages()
    {
        _cleanupPackages.Children.Clear();
        foreach (CleanupPackageViewModel package in _vm.Cleanup.Packages)
        {
            var grid = new Grid { Padding = new Thickness(0, 8, 0, 8) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var check = new CheckBox { MinWidth = 0, VerticalAlignment = VerticalAlignment.Center };
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(check, package.Name);
            check.Click += (_, _) => package.IsSelected = check.IsChecked == true;
            grid.Children.Add(check);
            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 12, 0) };
            text.Children.Add(new TextBlock { Text = package.Name, TextTrimming = TextTrimming.CharacterEllipsis });
            text.Children.Add(new TextBlock { Text = package.DetailText, FontSize = 12, Margin = new Thickness(0, 2, 0, 0), Foreground = Ui.Brush("TextFillColorSecondaryBrush") });
            Grid.SetColumn(text, 1);
            grid.Children.Add(text);
            var open = new Button { Content = Ui.Icon(PackIconLucideKind.FolderOpen, 15), Padding = new Thickness(8), Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent), BorderThickness = new Thickness(0), VerticalAlignment = VerticalAlignment.Center };
            ToolTipService.SetToolTip(open, L.T("打开所在文件夹"));
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(open, L.T("打开所在文件夹"));
            open.Click += (_, _) => _vm.Cleanup.OpenPackageCommand.Execute(package);
            Grid.SetColumn(open, 2);
            grid.Children.Add(open);
            _bind.On(package, () => check.IsChecked = package.IsSelected, nameof(CleanupPackageViewModel.IsSelected));
            var row = new Border { Child = grid, BorderBrush = Ui.Brush("DividerStrokeColorDefaultBrush"), BorderThickness = new Thickness(0, 0, 0, 1), Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent) };
            ToolTipService.SetToolTip(row, package.Directory);
            row.Tapped += (_, e) => { if (e.OriginalSource is not CheckBox && e.OriginalSource is not Button) package.ToggleCommand.Execute(null); };
            _cleanupPackages.Children.Add(row);
        }
    }

    private UIElement BuildAbout()
    {
        StackPanel panel = PanelHead(L.T("Xaml.About"), string.Empty);
        var head = new Grid { Margin = new Thickness(0, 20, 0, 0) };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.Children.Add(new Image { Source = Ui.AppIcon(), Width = 64, Height = 64, VerticalAlignment = VerticalAlignment.Center });
        var name = new StackPanel { Margin = new Thickness(16, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center };
        name.Children.Add(new TextBlock { Text = "Disc Image Studio (WinUI)", FontSize = 18, FontWeight = Microsoft.UI.Text.FontWeights.Medium });
        name.Children.Add(new TextBlock { Text = _vm.VersionText, Margin = new Thickness(0, 6, 0, 0), Foreground = Ui.Brush("TextFillColorSecondaryBrush") });
        var update = new TextBlock { Margin = new Thickness(0, 4, 0, 0), TextWrapping = TextWrapping.Wrap };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetLiveSetting(update, Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        _bind.On(_vm, () =>
        {
            update.Text = _vm.UpdateMessage;
            update.Visibility = _vm.UpdateMessage.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            update.Foreground = Ui.Brush(_vm.UpdateFailed ? "SystemFillColorCriticalBrush" : "TextFillColorSecondaryBrush");
        }, nameof(SettingsViewModel.UpdateMessage), nameof(SettingsViewModel.UpdateFailed));
        name.Children.Add(update);
        Grid.SetColumn(name, 1);
        head.Children.Add(name);
        var links = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        var check = new Button { Content = Ui.IconText(PackIconLucideKind.FileDown, L.T("Xaml.CheckForUpdates")), Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent), BorderThickness = new Thickness(0) };
        check.Click += (_, _) => { if (_vm.CheckForUpdatesCommand.CanExecute(null)) _vm.CheckForUpdatesCommand.Execute(null); };
        var github = new Button { Content = Ui.IconText(PackIconLucideKind.Github, L.T("Xaml.GitHub")), Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent), BorderThickness = new Thickness(0) };
        ToolTipService.SetToolTip(github, _vm.RepositoryUrl);
        github.Click += (_, _) => _vm.OpenRepositoryCommand.Execute(null);
        links.Children.Add(check);
        links.Children.Add(github);
        Grid.SetColumn(links, 2);
        head.Children.Add(links);
        panel.Children.Add(head);

        TextBlock description = Ui.Label(L.T("Xaml.DiscImageStudioIsAnAllInOneWorkspace"));
        description.Margin = new Thickness(0, 24, 0, 0);
        panel.Children.Add(description);
        TextBlock license = Ui.Label(L.T("Xaml.ReleasedUnderTheGNUGeneralPublicLicenseV30"), "CaptionTextBlockStyle", Ui.Brush("TextFillColorSecondaryBrush"));
        license.Margin = new Thickness(0, 8, 0, 0);
        panel.Children.Add(license);
        var components = new StackPanel { Margin = new Thickness(0, 20, 0, 0), Spacing = 4 };
        components.Children.Add(Ui.Label(L.T("Xaml.OpenSourceComponents"), "BodyStrongTextBlockStyle"));
        components.Children.Add(Ui.Label(L.T("Xaml.HarmonyOSSansSCHarmonyOSSansFontLicense")));
        components.Children.Add(Ui.Label(L.T("Xaml.MahAppsMetroIconPacksLucideLucideIconsMITLicense")));
        components.Children.Add(Ui.Label(L.T("Xaml.CommunityToolkitMvvmApacheLicense20")));
        components.Children.Add(Ui.Label("Windows App SDK / WinUI 3 — MIT License"));
        panel.Children.Add(components);
        panel.Children.Add(LicenseExpander(L.T("Xaml.GNUGPLV30OrLaterProjectLicense"), _vm.LicenseText, 240, 20));
        panel.Children.Add(LicenseExpander(L.T("Xaml.ThirdPartyNotices"), _vm.ThirdPartyNoticesText, 240, 8));
        panel.Children.Add(LicenseExpander(L.T("Xaml.HarmonyOSSansFontLicense"), _vm.FontLicenseText, 180, 8));
        return panel;
    }

    private static Expander LicenseExpander(string header, string text, double height, double top) => new()
    {
        Header = header,
        Margin = new Thickness(0, top, 0, 0),
        HorizontalAlignment = HorizontalAlignment.Stretch,
        HorizontalContentAlignment = HorizontalAlignment.Stretch,
        Content = new TextBox
        {
            Text = text,
            IsReadOnly = true,
            Height = height,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 11,
            TextWrapping = TextWrapping.NoWrap,
            AcceptsReturn = true,
        },
    };
}
