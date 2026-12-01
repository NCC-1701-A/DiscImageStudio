using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using DiscImageStudio.Burning;
using DiscImageStudio.Cd;
using DiscImageStudio.Core;
using DiscImageStudio.Localization;
using DiscImageStudio.Services;
using DiscImageStudio.ViewModels;
using DiscImageStudio.WinUI.Motion;
using DiscImageStudio.WinUI.Pages.Common;
using DiscImageStudio.WinUI.Pages.Design;
using MahApps.Metro.IconPacks;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.Win32;

namespace DiscImageStudio.WinUI.Pages.CdExtra;

/// <summary>WinUI port of the WPF CdExtraWindow, shown as a modal card the size of the WPF
/// window. A separate audio-first workflow: opening or using it does not change the project's
/// ordinary data-disc placement or its calibrated preset. The task code (prepare, open, burn,
/// resume, media check, history log) is the WPF window's, statement for statement; the shared
/// package, layout and burner services do the work.</summary>
internal sealed class CdExtraCard : UserControl
{
    internal const double CardWidth = 960;
    internal const double CardHeight = 712;

    private string? _artwork;
    /// <summary>Renders the project's full-size picture when a package is first prepared: the
    /// 8192 px composite takes seconds, so the card opens without it.</summary>
    private Func<Task<string>>? _artworkSource;
    private readonly CdDiscParameters _geometry;
    private readonly ToneProfile _tone;
    private readonly ObservableCollection<string> _music = [];
    // The list shows one row per file with the silence in front of it; gaps are kept per file
    // so they follow a track that is moved, and survive removing and re-adding the rows.
    private readonly ObservableCollection<CdExtraMusicRow> _rows = [];
    private readonly Dictionary<string, long> _gapBefore = new(StringComparer.OrdinalIgnoreCase);
    private bool _rebuildingRows;
    private CdExtraPackage? _package;
    private readonly CdExtraCdTextModel _text;
    private bool _switchingSource;
    private string? _directory;
    private readonly BurnMilestonesViewModel _milestones = new();
    private CancellationTokenSource? _operation;
    private CancellationTokenSource? _speedQuery;
    private bool _refreshingDevices;
    private bool _refreshMediaAfterTask;
    private bool _closed;
    private StreamWriter? _historyLog;

    private readonly Func<System.Windows.Window> _owner;
    private readonly Func<string, string, string, Task<bool>> _confirm;
    private readonly Services.StudioDialogs _dialogs;
    private readonly ModalLayer _layer;
    private readonly ModalLayer _overlay = new();
    private readonly Binder _bind = new();
    private readonly List<Binder> _rowBinds = new();
    private readonly List<Binder> _textBinds = new();
    private DeviceChangeHook? _deviceHook;

    // Controls named as in CdExtraWindow.xaml.
    private readonly ContentControl _editing = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch, IsTabStop = false };
    private readonly ListView _list = new() { SelectionMode = ListViewSelectionMode.Single };
    private readonly TextBlock _listEmpty = PageChrome.Hint(ZhExtension.Text("尚未添加曲目"));
    private readonly Button _sortMusic = Compact(ZhExtension.Text("按文件名排序"), ZhExtension.Text("按文件名升序排列，数字按数值排序"));
    private readonly Button _noGaps = Compact(ZhExtension.Text("全部不停顿"), ZhExtension.Text("每首紧接上一首播放（需要光驱支持 SAO 写入）"));
    private readonly Button _defaultGaps = Compact(ZhExtension.Text("全部 2 秒"), ZhExtension.Text("恢复默认的约 2 秒停顿"));
    private readonly CheckBox _cdTextCheck = new() { Content = ZhExtension.Text("写入 CD-TEXT（专辑、曲名、艺术家）") };
    private readonly ContentControl _cdTextFields = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch, IsTabStop = false, Margin = new Thickness(0, 10, 0, 0) };
    private readonly RadioButton _sourceWindow = new() { Content = ZhExtension.Text("本窗口导入的音源"), GroupName = "CdTextSource", IsChecked = true, FontSize = 13, Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center };
    private readonly RadioButton _sourceDesign = new() { Content = Zh.T("“设计”页的信息", "the design page's information"), GroupName = "CdTextSource", FontSize = 13, VerticalAlignment = VerticalAlignment.Center };
    private readonly StackPanel _textRows = new();
    private readonly TextBlock _textEmpty = PageChrome.Hint(ZhExtension.Text("添加音乐后逐曲列出"));
    private readonly TextBlock _cdTextNotice = PageChrome.Hint(string.Empty);
    private readonly TextBlock _summary = new() { FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) };
    private readonly CdTrackRangeDisc _rangeDisc = new() { Width = 170, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10), Visibility = Visibility.Collapsed };
    private readonly ComboBox _devices = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private List<OpticalBurnDevice> _deviceList = [];
    private readonly ComboBox _speed = new() { MinWidth = 104, IsEnabled = false };
    private WriteSpeedChoice[] _speedList = [];
    private readonly TextBlock _speedHint = PageChrome.Hint(string.Empty);
    private readonly Button _refreshDevices = new() { Content = ZhExtension.Text("刷新"), Margin = new Thickness(6, 0, 0, 0) };
    private readonly Button _resumePicture = new() { Content = ZhExtension.Text("图案断点续写 / 校验…"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 0) };
    private readonly Button _checkMedia = new() { Content = ZhExtension.Text("检查空白盘（不刻录）"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 0), IsEnabled = false };
    private readonly TextBlock _status = new() { Text = ZhExtension.Text("就绪"), FontSize = 13 };
    private readonly ProgressBar _progress = new() { Maximum = 100, Margin = new Thickness(0, 6, 0, 0) };
    private readonly Button _cancel = new() { Content = ZhExtension.Text("取消任务"), IsEnabled = false, Margin = new Thickness(6, 0, 6, 0) };
    private readonly Button _burn = new() { Content = ZhExtension.Text("刻录此包…"), IsEnabled = false };
    // Off by default: the pass reads the whole picture track again after the disc is closed.
    private readonly CheckBox _verifyPicture = new() { Content = ZhExtension.Text("刻录后读回校验图案（较慢）"), Margin = new Thickness(0, 8, 0, 0) };
    private readonly CheckBox _eject = new() { Content = ZhExtension.Text("刻录完成后弹出光盘") };
    private readonly TextBlock _log = new() { FontSize = 12, TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true, FontFamily = new FontFamily("Cascadia Mono, Consolas") };
    private readonly ScrollViewer _logScroll = new() { Height = 102, Margin = new Thickness(0, 10, 0, 0), VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    private bool _scrollQueued;

    private CdExtraCard(string? artwork, CdDiscParameters geometry, ToneProfile tone, ProjectCdText? projectCdText,
        IReadOnlyDictionary<string, CdTextTrack>? projectTrackTexts, Func<System.Windows.Window> owner,
        Services.StudioDialogs dialogs, ModalLayer layer)
    {
        _artwork = artwork;
        _geometry = geometry;
        _tone = tone;
        _owner = owner;
        _dialogs = dialogs;
        _confirm = dialogs.ConfirmAsync;
        _layer = layer;
        // The window keeps its own CD-TEXT, off until ticked here: it starts from this window's
        // music tags, or from the design page when that is chosen, and never writes back.
        _text = new CdExtraCdTextModel(projectCdText, projectTrackTexts);
        Content = Build();
        _text.SyncTracks(_music);
        _text.Changed += () =>
        {
            if (_package is not null && _cdTextCheck.IsChecked == true) InvalidatePackage(Zh.T("CD-TEXT 已修改，请重新准备刻录包。", "CD-TEXT has changed; prepare the package again."));
        };
        _sourceDesign.IsEnabled = _text.HasDesignText;
        if (!_text.HasDesignText) ToolTipService.SetToolTip(_sourceDesign, Zh.T("设计页没有填写 CD-TEXT。", "The design page has no CD-TEXT."));
        _sourceWindow.Checked += (_, _) => SwitchSource(CdExtraTextSource.Window);
        _sourceDesign.Checked += (_, _) => SwitchSource(CdExtraTextSource.Design);
        _cdTextCheck.Checked += (_, _) => InvalidatePackage();
        _cdTextCheck.Unchecked += (_, _) => InvalidatePackage();
        _text.Rows.CollectionChanged += (_, _) => RebuildTextRows();
        RebuildTextRows();
        _rows.CollectionChanged += (_, _) => RebuildListItems();
        _summary.Text = artwork is null
            ? Zh.T("可打开已有刻录包。准备新包前，请在设计页导入图案。", "You can open an existing package. To prepare a new one, import a picture on the design page first.")
            : Zh.T("使用当前工程的图案与影调。", "Uses the current project's picture and tone.");
        _music.CollectionChanged += (_, _) =>
        {
            _sortMusic.IsEnabled = _music.Count > 1;
            _text.SyncTracks(_music);
            RebuildRows();
        };
        _sortMusic.IsEnabled = false;
        _noGaps.IsEnabled = false;
        _defaultGaps.IsEnabled = false;
        _noGaps.Click += (_, _) => SetAllGaps("0");
        _defaultGaps.Click += (_, _) => SetAllGaps("2");
        _refreshDevices.Click += async (_, _) => await RefreshDevicesAsync();
        _devices.SelectionChanged += async (_, _) => await RefreshWriteSpeedsAsync();
        _speed.SelectionChanged += (_, _) => UpdateMediaActions();
        _resumePicture.Click += async (_, _) => await ResumePictureAsync();
        _checkMedia.Click += async (_, _) => await CheckMediaAsync();
        _burn.Click += async (_, _) => await BurnAsync();
        _cancel.Click += (_, _) =>
        {
            _operation?.Cancel();
            _cancel.IsEnabled = false;
            Append(Zh.T("已请求取消，等待当前设备操作返回。", "Cancellation requested; waiting for the current device operation to return."));
        };
        _list.SelectionChanged += (_, _) =>
        {
            if (_rangeDisc.Visibility == Visibility.Visible) _rangeDisc.SelectedIndex = _list.SelectedIndex;
        };
        // Clicking a ring selects the track in the list and back.
        _rangeDisc.SelectedIndexChanged += index => _list.SelectedIndex = index;
        Loaded += async (_, _) => await RefreshDevicesAsync();
    }

    /// <summary>The WPF ExportViewModel.OpenCdExtraAsync followed by ShowDialog: the card opens
    /// over the window and the task completes when it has closed.</summary>
    internal static Task ShowAsync(string? artwork, CdDiscParameters geometry, ToneProfile tone, ProjectCdText? projectCdText,
        IReadOnlyDictionary<string, CdTextTrack>? projectTrackTexts, ModalLayer layer, Func<System.Windows.Window> owner,
        Services.StudioDialogs dialogs, IntPtr mainWindow, Func<Task<string>>? artworkSource = null)
    {
        var card = new CdExtraCard(artwork, geometry, tone, projectCdText, projectTrackTexts, owner, dialogs, layer);
        card._artworkSource = artworkSource;
        if (artworkSource is not null) card._summary.Text = Zh.T("使用当前工程的图案与影调。", "Uses the current project's picture and tone.");
        card._deviceHook = DeviceChangeHook.Attach(mainWindow, card.OnDeviceChange);
        // Escape asks the card: a running task keeps it open, like the WPF Closing handler.
        layer.EscapePressed = () =>
        {
            card.TryClose();
            return false;
        };
        Shown = card;
        Task closed = layer.ShowAsync(card, CardWidth, CardHeight);
        return closed.ContinueWith(_ => { if (ReferenceEquals(Shown, card)) Shown = null; }, TaskScheduler.FromCurrentSynchronizationContext());
    }

    /// <summary>The open card (smoke check).</summary>
    internal static CdExtraCard? Shown { get; private set; }

    internal Button BurnButton => _burn;

    internal string LogText => _log.Text;

    internal void TryClose()
    {
        if (_overlay.IsOpen) return;
        if (_operation is not null)
        {
            Append(Zh.T("当前任务尚未结束。请先取消并等待设备操作返回，再关闭窗口。", "A task is still running. Cancel it and wait for the device operation to return before closing the window."));
            return;
        }
        _closed = true;
        _speedQuery?.Cancel();
        _deviceHook?.Dispose();
        _deviceHook = null;
        _layer.Close();
    }

    // ---- Layout (CdExtraWindow.xaml) ----

    internal static Grid TitleRow(string title, Action close)
    {
        var row = new Grid { Height = 40, Padding = new Thickness(16, 0, 6, 0) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.Children.Add(new TextBlock { Text = title, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Foreground = Ui.Brush("TextFillColorSecondaryBrush") });
        var button = new Button
        {
            Content = Ui.Icon(PackIconLucideKind.X, 14, Ui.Brush("TextFillColorSecondaryBrush")),
            Padding = new Thickness(10, 6, 10, 6),
            Background = PageChrome.Transparent,
            BorderThickness = new Thickness(0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, ZhExtension.Text("关闭"));
        button.Click += (_, _) => close();
        Grid.SetColumn(button, 1);
        row.Children.Add(button);
        return row;
    }

    private static Button Compact(string text, string? tip = null)
    {
        var button = new Button { Content = text, Margin = new Thickness(0, 0, 6, 4) };
        if (tip is not null) ToolTipService.SetToolTip(button, tip);
        return button;
    }

    private static TextBlock Hint(string text, double top = 0)
    {
        TextBlock hint = PageChrome.Hint(text);
        hint.TextWrapping = TextWrapping.Wrap;
        hint.Margin = new Thickness(0, top, 0, 0);
        return hint;
    }

    private static Border Card(PackIconLucideKind icon, string title, UIElement body)
    {
        var stack = new StackPanel();
        var head = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 12) };
        FrameworkElement glyph = Ui.Icon(icon, 16, Ui.Brush("TextFillColorSecondaryBrush"));
        glyph.VerticalAlignment = VerticalAlignment.Center;
        head.Children.Add(glyph);
        TextBlock text = PageChrome.CardTitle(title);
        text.FontSize = 14;
        text.VerticalAlignment = VerticalAlignment.Center;
        head.Children.Add(text);
        stack.Children.Add(head);
        stack.Children.Add(body);
        return PageChrome.Card(stack, 16);
    }

    private UIElement Build()
    {
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.Children.Add(TitleRow("CD Extra", TryClose));

        var page = new StackPanel { Margin = new Thickness(24, 10, 24, 16), MaxWidth = 1120 };
        page.Children.Add(new TextBlock { Text = "CD Extra", FontSize = 28, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        TextBlock subtitle = PageChrome.Hint(ZhExtension.Text("内圈播放音乐，外圈刻录图案。使用空白 CD-R。"));
        subtitle.Margin = new Thickness(0, 4, 0, 16);
        page.Children.Add(subtitle);
        var editing = new Grid { ColumnSpacing = 16 };
        editing.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6, GridUnitType.Star) });
        editing.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(5, GridUnitType.Star) });
        Border music = Card(PackIconLucideKind.Music, ZhExtension.Text("音乐曲目"), MusicCard());
        music.VerticalAlignment = VerticalAlignment.Top;
        editing.Children.Add(music);
        var right = new StackPanel { Spacing = 12 };
        right.Children.Add(Card(PackIconLucideKind.FolderOpen, Zh.T("刻录包", "Package"), PackageCard()));
        right.Children.Add(Card(PackIconLucideKind.Flame, ZhExtension.Text("刻录机和介质"), DeviceCard()));
        Grid.SetColumn(right, 1);
        editing.Children.Add(right);
        _editing.Content = editing;
        page.Children.Add(_editing);
        ScrollViewer scroll = _scroll = new ScrollViewer { Content = page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        Grid.SetRow(scroll, 1);
        root.Children.Add(scroll);

        Border footer = PageChrome.Band(Footer(), top: true, new Thickness(24, 12, 24, 14));
        Grid.SetRow(footer, 2);
        root.Children.Add(footer);
        // Album lookup and the history log open over this card, as the WPF owned windows did.
        Grid.SetRowSpan(_overlay, 3);
        root.Children.Add(_overlay);
        return root;
    }

    private StackPanel MusicCard()
    {
        var panel = new StackPanel();
        var add = new Button { Content = Ui.IconText(PackIconLucideKind.Plus, ZhExtension.Text("添加音乐…")), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 12) };
        add.Click += (_, _) => AddMusic();
        panel.Children.Add(add);
        var listHost = new Grid { Height = 162 };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_list, ZhExtension.Text("音乐曲目"));
        listHost.Children.Add(_list);
        _listEmpty.HorizontalAlignment = HorizontalAlignment.Center;
        _listEmpty.VerticalAlignment = VerticalAlignment.Center;
        _listEmpty.IsHitTestVisible = false;
        listHost.Children.Add(_listEmpty);
        panel.Children.Add(new Border
        {
            Child = listHost,
            Padding = new Thickness(5),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(2),
            Background = Ui.Brush("SolidBackgroundFillColorBaseBrush"),
            BorderBrush = Ui.Brush("DividerStrokeColorDefaultBrush"),
        });

        _sortMusic.Click += (_, _) => SortMusicByFileName();
        var up = Compact(ZhExtension.Text("上移"));
        up.Click += (_, _) => Move(-1);
        var down = Compact(ZhExtension.Text("下移"));
        down.Click += (_, _) => Move(1);
        var remove = Compact(ZhExtension.Text("移除"));
        remove.Click += (_, _) =>
        {
            if (_list.SelectedIndex < 0) return;
            _music.RemoveAt(_list.SelectedIndex);
            InvalidatePackage();
        };
        var order = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        foreach (Button button in new[] { _sortMusic, up, down, remove }) order.Children.Add(button);
        panel.Children.Add(order);
        var gaps = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        gaps.Children.Add(new TextBlock { Text = ZhExtension.Text("曲间停顿"), FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 4) });
        gaps.Children.Add(_noGaps);
        gaps.Children.Add(_defaultGaps);
        panel.Children.Add(gaps);
        panel.Children.Add(Hint(ZhExtension.Text("按列表顺序播放。支持 WAV、MP3、FLAC、M4A、AAC、WMA，取决于 Windows 解码器。每首前的停顿可在列表右侧单独修改（0–60 秒）；不是 2 秒时需要光驱支持 SAO 写入。"), 8));
        panel.Children.Add(new Border { Height = 1, Background = Ui.Brush("DividerStrokeColorDefaultBrush"), Margin = new Thickness(0, 14, 0, 12) });
        panel.Children.Add(_cdTextCheck);
        _cdTextFields.Content = CdTextFields();
        _cdTextFields.IsEnabled = false;
        _cdTextCheck.Checked += (_, _) => _cdTextFields.IsEnabled = true;
        _cdTextCheck.Unchecked += (_, _) => _cdTextFields.IsEnabled = false;
        panel.Children.Add(_cdTextFields);
        return panel;
    }

    private StackPanel CdTextFields()
    {
        var panel = new StackPanel();
        var source = new StackPanel { Orientation = Orientation.Horizontal };
        source.Children.Add(new TextBlock { Text = ZhExtension.Text("信息来源"), FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
        ToolTipService.SetToolTip(_sourceWindow, ZhExtension.Text("取自上面音乐文件的标签，缺省时用文件名"));
        ToolTipService.SetToolTip(_sourceDesign, ZhExtension.Text("取自设计页 CD-TEXT 中同一文件的文字；设计页没有的曲目仍用文件标签"));
        source.Children.Add(_sourceWindow);
        source.Children.Add(_sourceDesign);
        panel.Children.Add(source);

        var album = new StackPanel();
        album.Children.Add(PageChrome.FieldLabel(Zh.T("专辑名", "Album title"), 4));
        album.Children.Add(IssueBox(Zh.T("专辑名", "Album title"), _text, nameof(CdExtraCdTextModel.AlbumTitle), () => _text.AlbumTitle, v => _text.AlbumTitle = v,
            () => _text.AlbumTitleIssue, _bind, nameof(CdExtraCdTextModel.AlbumTitleIssue)));
        var performer = new StackPanel();
        performer.Children.Add(PageChrome.FieldLabel(Zh.T("专辑艺术家", "Album artist"), 4));
        performer.Children.Add(IssueBox(Zh.T("专辑艺术家", "Album artist"), _text, nameof(CdExtraCdTextModel.AlbumPerformer), () => _text.AlbumPerformer, v => _text.AlbumPerformer = v,
            () => _text.AlbumPerformerIssue, _bind, nameof(CdExtraCdTextModel.AlbumPerformerIssue)));
        Grid albumRow = PageChrome.Columns(8, album, performer);
        albumRow.Margin = new Thickness(0, 10, 0, 0);
        panel.Children.Add(albumRow);

        Grid head = TextRowGrid();
        head.Margin = new Thickness(0, 10, 0, 4);
        head.Children.Add(Micro("#", 0));
        head.Children.Add(Micro(ZhExtension.Text("曲名"), 1));
        head.Children.Add(Micro(ZhExtension.Text("艺术家"), 3));
        TextBlock origin = Micro(ZhExtension.Text("来源"), 4);
        origin.Margin = new Thickness(8, 0, 0, 0);
        head.Children.Add(origin);
        panel.Children.Add(head);
        var rowsHost = new Grid();
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_textRows, ZhExtension.Text("逐曲 CD-TEXT"));
        rowsHost.Children.Add(new ScrollViewer { Content = _textRows, MaxHeight = 232, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        _textEmpty.HorizontalAlignment = HorizontalAlignment.Center;
        _textEmpty.Margin = new Thickness(0, 4, 0, 10);
        _textEmpty.IsHitTestVisible = false;
        rowsHost.Children.Add(_textEmpty);
        panel.Children.Add(new Border
        {
            Child = rowsHost,
            Padding = new Thickness(6, 6, 6, 0),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(2),
            BorderBrush = Ui.Brush("DividerStrokeColorDefaultBrush"),
        });

        var lookup = new Button { Content = Ui.IconText(PackIconLucideKind.Globe, ZhExtension.Text("在线查找专辑信息…")), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 10, 0, 4) };
        ToolTipService.SetToolTip(lookup, ZhExtension.Text("用 MusicBrainz（或 Apple Music）查找官方的英文或罗马字专辑与曲目名称；每次搜索前都会询问"));
        lookup.Click += async (_, _) => await LookUpAlbumAsync();
        panel.Children.Add(lookup);
        _cdTextNotice.TextWrapping = TextWrapping.Wrap;
        _cdTextNotice.Foreground = Ui.Brush("SystemFillColorCautionBrush");
        _cdTextNotice.Margin = new Thickness(0, 4, 0, 0);
        _cdTextNotice.Visibility = Visibility.Collapsed;
        panel.Children.Add(_cdTextNotice);
        TextBlock status = Hint(string.Empty, 6);
        _bind.On(_text, () =>
        {
            status.Text = _text.StatusText;
            status.Foreground = Ui.Brush(_text.HasError ? "SystemFillColorCriticalBrush" : "TextFillColorSecondaryBrush");
        }, nameof(CdExtraCdTextModel.StatusText), nameof(CdExtraCdTextModel.HasError));
        panel.Children.Add(status);
        TextBlock warning = Hint(string.Empty, 4);
        warning.Foreground = Ui.Brush("SystemFillColorCautionBrush");
        _bind.On(_text, () => warning.Text = _text.WarningText, nameof(CdExtraCdTextModel.WarningText));
        panel.Children.Add(warning);
        panel.Children.Add(Hint(ZhExtension.Text("这里的文字只用于本窗口的刻录包，不改动设计页。准备刻录包时写入 package.cdextra.json。"), 4));
        return panel;
    }

    private static Grid TextRowGrid()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
        return grid;
    }

    private static TextBlock Micro(string text, int column)
    {
        var block = new TextBlock { Text = text, FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Foreground = Ui.Brush("TextFillColorSecondaryBrush") };
        Grid.SetColumn(block, column);
        return block;
    }

    /// <summary>A two-way text field whose border turns to the warning colour, with the
    /// reason as its tooltip, while the text will not show correctly on most players.</summary>
    private static TextBox IssueBox(string name, System.ComponentModel.INotifyPropertyChanged source, string property,
        Func<string> get, Action<string> set, Func<string?> issue, Binder bind, params string[] issueProperties)
    {
        TextBox box = bind.TwoWay(new TextBox { MaxLength = 160 }, source, property, get, set);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(box, name);
        bind.On(source, () =>
        {
            string? reason = issue();
            if (reason is null) box.ClearValue(Control.BorderBrushProperty);
            else box.BorderBrush = Ui.Brush("SystemFillColorCautionBrush");
            ToolTipService.SetToolTip(box, reason);
        }, issueProperties);
        return box;
    }

    private void RebuildTextRows()
    {
        foreach (Binder old in _textBinds) old.Dispose();
        _textBinds.Clear();
        _textRows.Children.Clear();
        foreach (CdExtraTextRow row in _text.Rows)
        {
            var bind = new Binder();
            _textBinds.Add(bind);
            Grid grid = TextRowGrid();
            grid.Margin = new Thickness(0, 0, 0, 6);
            TextBlock number = Micro(row.NumberText, 0);
            bind.On(row, () =>
            {
                number.Text = row.NumberText;
                ToolTipService.SetToolTip(number, row.FileName);
            }, nameof(CdExtraTextRow.NumberText), nameof(CdExtraTextRow.Number));
            grid.Children.Add(number);
            TextBox title = IssueBox(ZhExtension.Text("曲名"), row, nameof(CdExtraTextRow.Title), () => row.Title, v => row.Title = v, () => row.TitleIssue, bind,
                nameof(CdExtraTextRow.TitleIssue), nameof(CdExtraTextRow.TitleToolTip));
            // The title's tooltip always names the file, with the issue below it.
            bind.On(row, () => ToolTipService.SetToolTip(title, row.TitleToolTip), nameof(CdExtraTextRow.TitleToolTip), nameof(CdExtraTextRow.TitleIssue));
            Grid.SetColumn(title, 1);
            grid.Children.Add(title);
            TextBox performer = IssueBox(ZhExtension.Text("艺术家"), row, nameof(CdExtraTextRow.Performer), () => row.Performer, v => row.Performer = v, () => row.PerformerIssue, bind,
                nameof(CdExtraTextRow.PerformerIssue));
            Grid.SetColumn(performer, 3);
            grid.Children.Add(performer);
            TextBlock origin = Micro(string.Empty, 4);
            origin.Margin = new Thickness(8, 0, 0, 0);
            origin.TextTrimming = TextTrimming.CharacterEllipsis;
            bind.On(row, () =>
            {
                origin.Text = row.Origin;
                ToolTipService.SetToolTip(origin, row.Origin);
            }, nameof(CdExtraTextRow.Origin));
            grid.Children.Add(origin);
            _textRows.Children.Add(grid);
        }
        PageChrome.Show(_textEmpty, _text.Rows.Count == 0);
    }

    private StackPanel PackageCard()
    {
        var panel = new StackPanel();
        panel.Children.Add(_summary);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_rangeDisc, ZhExtension.Text("音轨刻录范围"));
        panel.Children.Add(_rangeDisc);
        var prepare = Compact(ZhExtension.Text("准备刻录包…"));
        prepare.Click += async (_, _) => await PrepareAsync();
        var open = Compact(ZhExtension.Text("打开刻录包…"));
        open.Click += async (_, _) => await LoadAsync();
        var row = new WrapPanel();
        row.Children.Add(prepare);
        row.Children.Add(open);
        panel.Children.Add(row);
        return panel;
    }

    private StackPanel DeviceCard()
    {
        var panel = new StackPanel();
        var devices = new Grid();
        devices.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        devices.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_devices, ZhExtension.Text("刻录机"));
        devices.Children.Add(_devices);
        Grid.SetColumn(_refreshDevices, 1);
        devices.Children.Add(_refreshDevices);
        panel.Children.Add(devices);
        var speed = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        speed.Children.Add(new TextBlock { Text = ZhExtension.Text("请求倍速"), FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_speed, ZhExtension.Text("请求倍速"));
        speed.Children.Add(_speed);
        panel.Children.Add(speed);
        _speedHint.TextWrapping = TextWrapping.Wrap;
        _speedHint.Margin = new Thickness(0, 8, 0, 0);
        panel.Children.Add(_speedHint);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_verifyPicture, ZhExtension.Text("刻录后读回校验图案（较慢）"));
        ToolTipService.SetToolTip(_verifyPicture, ZhExtension.Text("封盘后把整条图案轨再读一遍，和源图逐字节比较。不勾选可以省下这段时间，也少磨损光驱。"));
        panel.Children.Add(_verifyPicture);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_eject, ZhExtension.Text("刻录完成后弹出光盘"));
        panel.Children.Add(_eject);
        panel.Children.Add(_resumePicture);
        panel.Children.Add(_checkMedia);
        return panel;
    }

    private StackPanel Footer()
    {
        var panel = new StackPanel();
        Border strip = PageChrome.MilestoneStrip(_bind, _milestones);
        strip.Margin = new Thickness(0, 0, 0, 10);
        panel.Children.Add(strip);
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var state = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        state.Children.Add(_status);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_progress, ZhExtension.Text("任务进度"));
        state.Children.Add(_progress);
        row.Children.Add(state);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        var history = new Button { Content = ZhExtension.Text("历史日志…"), Background = PageChrome.Transparent, BorderThickness = new Thickness(0) };
        history.Click += async (_, _) => await OpenHistoryAsync();
        buttons.Children.Add(history);
        buttons.Children.Add(_cancel);
        _burn.Style = Ui.ButtonStyle("AccentButtonStyle");
        buttons.Children.Add(_burn);
        Grid.SetColumn(buttons, 1);
        row.Children.Add(buttons);
        panel.Children.Add(row);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_log, ZhExtension.Text("任务日志"));
        _logScroll.Content = _log;
        panel.Children.Add(new Border
        {
            Child = _logScroll,
            Padding = new Thickness(8, 4, 8, 4),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(2),
            Background = Ui.Brush("SolidBackgroundFillColorBaseBrush"),
            BorderBrush = Ui.Brush("DividerStrokeColorDefaultBrush"),
            Margin = new Thickness(0, 10, 0, 0),
        });
        _logScroll.Margin = new Thickness(0);
        return panel;
    }

    // ---- Music list ----

    private void OnDeviceChange(int driveMask)
    {
        if (_devices.SelectedIndex >= 0 && _devices.SelectedIndex < _deviceList.Count
            && _deviceList[_devices.SelectedIndex] is { } device
            && (device.VolumePaths.Count == 0 || device.VolumePaths.Any(path =>
                path.Length >= 2 && path[1] == ':' && char.IsAsciiLetter(path[0])
                && (driveMask & (1 << (char.ToUpperInvariant(path[0]) - 'A'))) != 0)))
        {
            _ = RefreshWriteSpeedsAsync();
        }
    }

    private void AddMusic()
    {
        OpenFileDialog dialog = new() { Multiselect = true, CheckFileExists = true,
            Filter = Zh.T("音乐文件|*.wav;*.mp3;*.flac;*.m4a;*.aac;*.wma|所有文件|*.*", "Music files|*.wav;*.mp3;*.flac;*.m4a;*.aac;*.wma|All files|*.*"), Title = Zh.T("添加音乐（按列表顺序刻录）", "Add music (burned in list order)") };
        if (dialog.ShowDialog(_owner()) != true) return;
        foreach (string path in dialog.FileNames) _music.Add(path);
        InvalidatePackage();
    }

    private void SortMusicByFileName()
    {
        var comparer = StringComparer.Create(CultureInfo.CurrentCulture,
            CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);
        var sorted = _music.Select((path, index) => (Path: path, Index: index))
            .OrderBy(track => Path.GetFileName(track.Path), comparer)
            .ToArray();
        if (sorted.Select(track => track.Index).SequenceEqual(Enumerable.Range(0, sorted.Length))) return;
        int originalSelection = _list.SelectedIndex;
        _music.Clear();
        foreach (var track in sorted) _music.Add(track.Path);
        _list.SelectedIndex = Array.FindIndex(sorted, track => track.Index == originalSelection);
        InvalidatePackage();
    }

    private void Move(int delta)
    {
        int from = _list.SelectedIndex, to = from + delta;
        if (from < 0 || to < 0 || to >= _music.Count) return;
        _music.Move(from, to); _list.SelectedIndex = to; InvalidatePackage();
    }

    private void RebuildRows()
    {
        _rebuildingRows = true;
        try
        {
            _rows.Clear();
            for (int index = 0; index < _music.Count; index++)
            {
                string path = _music[index];
                _rows.Add(new CdExtraMusicRow(path, index + 1,
                    _gapBefore.TryGetValue(path, out long gap) ? gap : null, OnGapChanged));
            }
        }
        finally
        {
            _rebuildingRows = false;
        }
        bool several = _music.Count > 1;
        _noGaps.IsEnabled = several;
        _defaultGaps.IsEnabled = several;
    }

    /// <summary>The ListBox item template: number, file name, and the silence in front of it.</summary>
    private void RebuildListItems()
    {
        foreach (Binder old in _rowBinds) old.Dispose();
        _rowBinds.Clear();
        _list.Items.Clear();
        foreach (CdExtraMusicRow row in _rows)
        {
            var bind = new Binder();
            _rowBinds.Add(bind);
            var grid = new Grid { Margin = new Thickness(0, 0, 2, 0) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            TextBlock number = PageChrome.Hint(row.Number.ToString(CultureInfo.CurrentCulture));
            number.MinWidth = 18;
            number.VerticalAlignment = VerticalAlignment.Center;
            number.Margin = new Thickness(0, 0, 8, 0);
            grid.Children.Add(number);
            var name = new TextBlock { Text = row.Name, FontSize = 13, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            ToolTipService.SetToolTip(name, row.Path);
            Grid.SetColumn(name, 1);
            grid.Children.Add(name);
            // Silence in front of this track; the first track has the fixed pre-gap.
            var gap = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 2, 0, 2) };
            ToolTipService.SetToolTip(gap, ZhExtension.Text("这首歌前的停顿，0 为紧接上一首播放"));
            TextBlock before = PageChrome.Hint(ZhExtension.Text("前停顿"));
            before.VerticalAlignment = VerticalAlignment.Center;
            before.Margin = new Thickness(0, 0, 6, 0);
            gap.Children.Add(before);
            TextBox box = bind.TwoWay(new TextBox
            {
                Width = 52,
                MinWidth = 0,
                MinHeight = 0,
                Height = 28,
                Padding = new Thickness(4, 3, 4, 0),
                TextAlignment = TextAlignment.Right,
            }, row, nameof(CdExtraMusicRow.GapText), () => row.GapText, v => row.GapText = v);
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(box, ZhExtension.Text("前停顿（秒）"));
            bind.On(row, () =>
            {
                if (row.GapInvalid)
                {
                    box.BorderBrush = Ui.Brush("SystemFillColorCriticalBrush");
                    ToolTipService.SetToolTip(box, ZhExtension.Text("请填 0 到 60 秒之间的数字"));
                }
                else
                {
                    box.ClearValue(Control.BorderBrushProperty);
                    ToolTipService.SetToolTip(box, null);
                }
            }, nameof(CdExtraMusicRow.GapInvalid));
            gap.Children.Add(box);
            TextBlock seconds = PageChrome.Hint(ZhExtension.Text("秒"));
            seconds.VerticalAlignment = VerticalAlignment.Center;
            seconds.Margin = new Thickness(4, 0, 0, 0);
            gap.Children.Add(seconds);
            if (!row.HasGap)
            {
                // Hidden, not collapsed: the names stay aligned.
                gap.Opacity = 0;
                gap.IsHitTestVisible = false;
                box.IsTabStop = false;
            }
            Grid.SetColumn(gap, 2);
            grid.Children.Add(gap);
            _list.Items.Add(grid);
        }
        PageChrome.Show(_listEmpty, _rows.Count == 0);
    }

    private void OnGapChanged(CdExtraMusicRow row)
    {
        if (_rebuildingRows) return;
        if (!row.GapInvalid) _gapBefore[row.Path] = row.GapSectors;
        if (_package is not null) InvalidatePackage(Zh.T("曲间停顿已修改，请重新准备刻录包。", "The track gaps have changed; prepare the package again."));
    }

    private void SetAllGaps(string seconds)
    {
        foreach (CdExtraMusicRow row in _rows.Where(row => row.HasGap)) row.GapText = seconds;
    }

    /// <summary>The silence before each track after the first, in blocks; null when they are
    /// all the default. Throws when a field does not hold 0–60 seconds.</summary>
    private long[]? CollectGaps()
    {
        if (_rows.Skip(1).FirstOrDefault(row => row.GapInvalid) is { } bad)
            throw new ArgumentException(Zh.F($"第 {bad.Number} 首前的停顿要填 0 到 60 秒之间的数字。", $"The gap before track {bad.Number} must be a number from 0 to 60 seconds."));
        long[] gaps = _rows.Skip(1).Select(row => row.GapSectors).ToArray();
        return CdExtraLayout.IsDefaultGaps(gaps) ? null : gaps;
    }

    private void InvalidatePackage(string? reason = null)
    {
        reason ??= Zh.T("音乐列表已变化，请重新准备刻录包。", "The music list has changed; prepare the package again.");
        _package = null; _directory = null; _burn.IsEnabled = false;
        _summary.Text = reason;
        _rangeDisc.Visibility = Visibility.Collapsed;
    }

    // ---- Recorder and media ----

    private OpticalBurnDevice? SelectedDevice
        => _devices.SelectedIndex >= 0 && _devices.SelectedIndex < _deviceList.Count ? _deviceList[_devices.SelectedIndex] : null;

    private WriteSpeedChoice? SelectedSpeed
        => _speed.SelectedIndex >= 0 && _speed.SelectedIndex < _speedList.Length ? _speedList[_speed.SelectedIndex] : null;

    private void SetSpeeds(WriteSpeedChoice[] speeds)
    {
        _speedList = speeds;
        _speed.Items.Clear();
        foreach (WriteSpeedChoice speed in speeds) _speed.Items.Add(new ComboBoxItem { Content = speed.DisplayName });
    }

    private async Task RefreshDevicesAsync()
    {
        if (_refreshingDevices || _operation is not null) return;
        _refreshingDevices = true;
        _refreshDevices.IsEnabled = false;
        _devices.IsEnabled = false;
        _speedQuery?.Cancel();
        SetSpeeds([]);
        _speedHint.Text = Zh.T("正在读取刻录机…", "Looking for recorders…");
        UpdateMediaActions();
        try
        {
            string? selectedId = SelectedDevice?.Id;
            var devices = await new WindowsImapiBurner().GetDevicesAsync();
            if (_closed) return;
            _deviceList = devices.ToList();
            _devices.Items.Clear();
            foreach (OpticalBurnDevice device in _deviceList) _devices.Items.Add(new ComboBoxItem { Content = device.DisplayName });
            OpticalBurnDevice? chosen = _deviceList.FirstOrDefault(device => device.Id == selectedId) ?? _deviceList.FirstOrDefault();
            _devices.SelectedIndex = chosen is null ? -1 : _deviceList.IndexOf(chosen);
            if (devices.Count == 0) Append(Zh.T("没有检测到刻录机。仍可准备刻录包。", "No recorder found. You can still prepare a package."));
        }
        catch (Exception e) { Append(Zh.T("检测刻录机失败：", "Could not look for recorders: ") + e.Message); }
        finally
        {
            _refreshingDevices = false;
            _refreshDevices.IsEnabled = true;
            _devices.IsEnabled = true;
        }
        await RefreshWriteSpeedsAsync();
    }

    private async Task RefreshWriteSpeedsAsync()
    {
        if (_closed || _refreshingDevices) return;
        if (_operation is not null)
        {
            _refreshMediaAfterTask = true;
            return;
        }
        _speedQuery?.Cancel();
        SetSpeeds([]);
        ToolTipService.SetToolTip(_speedHint, null);
        UpdateMediaActions();
        if (SelectedDevice is not { } device)
        {
            _speedHint.Text = Zh.T("请选择刻录机。", "Select a recorder.");
            return;
        }
        using CancellationTokenSource query = new();
        _speedQuery = query;
        _speedHint.Text = Zh.T("正在读取当前盘片的可用倍速…", "Reading the speeds available for this disc…");
        try
        {
            var speeds = await new WindowsImapiBurner().GetSupportedWriteSpeedsAsync(device.Id, OpticalBurnMediaKind.CdAudio, query.Token);
            if (query.IsCancellationRequested) return;
            SetSpeeds(speeds.Select(speed => new WriteSpeedChoice(speed)).ToArray());
            _speed.SelectedIndex = speeds.Count == 0 ? -1 : 0;
            _speedHint.Text = speeds.Count == 0
                ? Zh.T("刻录机未报告可用倍速。请确认空白 CD-R 已就绪，然后刷新。", "The recorder reported no speeds. Make sure a blank CD-R is ready, then refresh.")
                : string.Empty;
            UpdateMediaActions();
        }
        catch (OperationCanceledException) when (query.IsCancellationRequested) { }
        catch (Exception e)
        {
            if (query.IsCancellationRequested) return;
            _speedHint.Text = e is InvalidOperationException ? e.Message : Zh.T("无法读取倍速。请确认空白 CD-R 已就绪，然后刷新。", "Could not read the speeds. Make sure a blank CD-R is ready, then refresh.");
            ToolTipService.SetToolTip(_speedHint, e.Message);
        }
        finally
        {
            if (_speedQuery == query) _speedQuery = null;
        }
    }

    private void UpdateMediaActions()
    {
        bool speedSelected = SelectedSpeed is not null;
        bool idle = _operation is null && !_refreshingDevices;
        _speed.IsEnabled = idle && _speedList.Length > 0;
        _resumePicture.IsEnabled = idle && SelectedDevice is not null;
        _checkMedia.IsEnabled = idle && speedSelected;
        _burn.IsEnabled = idle && speedSelected && _package is not null;
    }

    private sealed record WriteSpeedChoice(OpticalWriteSpeed Speed)
    {
        public string DisplayName => $"{Speed.GetMultiplier(OpticalBurnMediaKind.CdAudio):0.##}×"
            + (Speed.RotationTypeIsPureCav ? " (CAV)" : string.Empty);
    }

    // ---- Package ----

    private ScrollViewer? _scroll;

    // Screenshot tour only: what a person does through the file and folder pickers, and the
    // scrolling that brings each part of the card into view.
    internal void TourAddMusic(IEnumerable<string> paths)
    {
        foreach (string path in paths) _music.Add(path);
        InvalidatePackage();
    }

    internal void TourWriteCdText()
    {
        _cdTextCheck.IsChecked = true;
        if (_sourceDesign.IsEnabled) _sourceDesign.IsChecked = true;
    }

    internal void TourScroll(double offset) => _scroll?.ChangeView(null, offset, null, true);

    internal Task TourLookUpAsync() => LookUpAlbumAsync();

    internal void TourCloseLookUp() => _overlay.Close();

    internal Task TourPrepareAsync(string folder) => PrepareAsync(folder);

    private async Task PrepareAsync(string? folder = null)
    {
        if (_artwork is null && _artworkSource is null) { Append(Zh.T("请先在设计页导入图案。", "Import a picture on the design page first.")); return; }
        if (_cdTextCheck.IsChecked == true && !await ConfirmCdTextIssuesAsync()) return;
        OpenFolderDialog dialog = new() { Title = Zh.T("选择刻录包的保存目录（将在其中新建子目录）", "Choose where to save the package (a subfolder is created there)") };
        if (folder is not null) dialog.FolderName = folder;
        else if (dialog.ShowDialog(_owner()) != true) return;
        string[] music = _music.ToArray();
        long[]? gaps;
        try { gaps = CollectGaps(); }
        catch (ArgumentException e) { Append(e.Message); return; }
        CdExtraPackageCdText? cdText = _cdTextCheck.IsChecked == true ? CollectCdText(music) : null;
        if (cdText is not null)
        {
            try { _ = CdTextPacks.Encode(cdText.ToAlbum()); }
            catch (CdTextTooLongException e) { Append(Zh.F($"CD-TEXT 文字太长：需要 {e.Packs} 个数据包，一张盘最多 {CdTextPacks.MaximumTextPacks} 个。", $"The CD-TEXT is too long: it needs {e.Packs} packs and a disc holds at most {CdTextPacks.MaximumTextPacks}.")); return; }
        }
        string destination = Path.Combine(dialog.FolderName, "CDExtra-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N")[..6]);
        await RunAsync(Zh.T("准备刻录包", "Prepare package"), async (token, status) =>
        {
            IProgress<string> progress = new Progress<string>(Append);
            if (_artwork is null)
            {
                Append(Zh.T("正在生成当前工程的图案…", "Rendering the current project's picture…"));
                _artwork = await _artworkSource!();
            }
            string artwork = _artwork;
            var package = await StaWorker.RunAsync(() => CdExtraPackage.Create(destination, artwork, music,
                _geometry, _tone, progress.Report, token, status, cdText, gaps));
            SetPackage(destination, package);
            Append(Zh.T("刻录包准备完成：", "Package ready: ") + destination);
        });
    }

    /// <summary>The window's own CD-TEXT table, one entry per track in list order.</summary>
    private CdExtraPackageCdText CollectCdText(IReadOnlyList<string> music)
    {
        _text.SyncTracks(music);
        return _text.Collect();
    }

    /// <summary>Switches where the CD-TEXT starts from, asking before replacing edited text.</summary>
    private async void SwitchSource(CdExtraTextSource source)
    {
        if (_switchingSource || _text.Source == source) return;
        string name = source == CdExtraTextSource.Design ? Zh.T("“设计”页的信息", "the design page's information") : Zh.T("本窗口导入音源的标签", "the tags of the music added in this window");
        if (_text.IsEdited && !await _confirm(Zh.T("更换 CD-TEXT 来源", "Change the CD-TEXT source"),
                Zh.F($"改用{name}会替换专辑名、专辑艺术家和每首曲目的文字，包括已修改、查找或翻译的内容。", $"Switching to {name} replaces the album title, the album artist and every track's text, including anything you edited, looked up or translated."), Zh.T("替换", "Replace")))
        {
            _switchingSource = true;
            (_text.Source == CdExtraTextSource.Design ? _sourceDesign : _sourceWindow).IsChecked = true;
            _switchingSource = false;
            return;
        }
        _text.FillFrom(source);
    }

    /// <summary>Before a package is made, lists every field that most players will not show
    /// correctly; the user may still go on.</summary>
    private async Task<bool> ConfirmCdTextIssuesAsync()
    {
        _text.SyncTracks(_music);
        IReadOnlyList<string> lines = _text.IssueLines();
        if (lines.Count == 0) return true;
        string list = string.Join("\n", lines.Take(8)) + (lines.Count > 8 ? Zh.F($"\n……共 {lines.Count} 项", $"\n… {lines.Count} items in total") : string.Empty);
        return await _dialogs.PrimaryAsync(Zh.T("检查 CD-TEXT", "Check the CD-TEXT"),
            Zh.F($"以下文字不是纯拉丁字母，整张盘的 CD-TEXT 将用日文 MS-JIS 编码，Windows 媒体播放器、VLC 等可能显示乱码：\n\n{list}\n\n可先用“在线查找专辑信息”换成官方英文或罗马字名称，或直接修改标出的字段。", $"The text below is not plain Latin, so the whole disc's CD-TEXT will be encoded as Japanese MS-JIS, which Windows Media Player, VLC and others may show as garbage:\n\n{list}\n\nYou can use \"Look up album info online\" to get the official English or romanized names, or edit the marked fields."),
            Zh.T("仍然准备", "Prepare anyway"), PackIconLucideKind.TriangleAlert);
    }

    private void ShowNotice(string? text)
    {
        _cdTextNotice.Text = text ?? string.Empty;
        _cdTextNotice.Visibility = text is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private async Task LookUpAlbumAsync()
    {
        ShowNotice(null);
        if (_text.Rows.Count == 0) { Append(Zh.T("请先添加音乐，再查找专辑信息。", "Add music before looking up album info.")); return; }
        bool applied = false;
        AlbumLookupCard? lookup = null;
        lookup = new AlbumLookupCard(_text, (title, message, label) => _dialogs.PrimaryAsync(title, message, label, PackIconLucideKind.Globe), result =>
        {
            applied = result;
            lookup?.Cancel();
            _overlay.Close();
        });
        _overlay.EscapePressed = () => { lookup?.Cancel(); return true; };
        await _overlay.ShowAsync(lookup, 900, 640);
        if (applied) Append(Zh.T("已填入在线查到的专辑信息（仅本窗口）。", "The album info found online has been filled in (this window only)."));
    }

    private async Task LoadAsync()
    {
        OpenFileDialog dialog = new() { Filter = Zh.T("CD Extra 刻录包|package.cdextra.json", "CD Extra package|package.cdextra.json"), Title = Zh.T("打开刻录包", "Open package") };
        if (dialog.ShowDialog(_owner()) != true) return;
        string directory = Path.GetDirectoryName(dialog.FileName)!;
        await RunAsync(Zh.T("打开刻录包", "Open package"), async (token, _) =>
        {
            var package = await Task.Run(() => { token.ThrowIfCancellationRequested(); return CdExtraPackage.Load(directory); }, token);
            for (int i = 1; i < package.Tracks.Count; i++)
                _gapBefore[Path.Combine(directory, package.Tracks[i].File)] = package.Tracks[i].GapBefore ?? CdExtraLayout.DefaultTrackGapSectors;
            _music.Clear(); foreach (var t in package.Tracks) _music.Add(Path.Combine(directory, t.File));
            _cdTextCheck.IsChecked = package.CdText is not null;
            _cdTextFields.IsEnabled = package.CdText is not null;
            _text.LoadPackage(package.CdText);
            SetPackage(directory, package);
            Append(Zh.T("已打开刻录包：", "Package opened: ") + directory);
        });
    }

    private void SetPackage(string directory, CdExtraPackage package)
    {
        _package = package; _directory = directory;
        // Listed on the settings cleanup page; the user picks the folder, so nothing else records it.
        CdExtraPackageIndex.Remember(directory);
        ShowRanges(package);
        double minutes = package.Tracks.Sum(t => t.Sectors) / 75.0 / 60;
        double radius = package.Geometry.RadiusFromByte(package.EstimatedStart * 2352);
        _summary.Text = Zh.F($"已准备 {package.Tracks.Count} 首 · 音乐 {minutes:F2} 分钟", $"{package.Tracks.Count} tracks ready · {minutes:F2} min of music")
            + (package.CdText is { } text ? $" · CD-TEXT：{text.AlbumTitle ?? text.Tracks[0].Title}" : string.Empty) + "\n"
            + Zh.F($"估计绘图起始半径约 {radius:F2} mm（刻录时按实际会话起点重算）。\n刻录包：{directory}", $"The picture is estimated to start at a radius of about {radius:F2} mm (recalculated from the real session start when burning).\nPackage: {directory}");
    }

    /// <summary>Track rings from the package's plan (predicted session 2 start; the burn
    /// measures the real one). Clicking a ring selects the track in the list and back.</summary>
    private void ShowRanges(CdExtraPackage package)
    {
        CdExtraLayout layout = CdExtraLayout.Plan(package.Geometry, package.Tracks.Select(t => t.Sectors).ToArray(),
            trackGaps: package.TrackGaps);
        var tracks = DiscImageStudio.Controls.CdTrackRange.FromLayout(layout, index =>
        {
            CdTextTrack? text = package.CdText is { } cd && index < cd.Tracks.Count ? cd.Tracks[index] : null;
            return (text?.Title ?? Path.GetFileNameWithoutExtension(package.Tracks[index].Title), text?.Performer, null);
        });
        _rangeDisc.Update(tracks, layout.PictureInnerRadiusMm, layout.PictureOuterRadiusMm);
        _rangeDisc.ModeText = package.CdText is null && package.TrackGaps is not null
            ? Zh.T("按 SAO（自定义曲间停顿）", "SAO (custom track gaps)")
            : CdMusicViewModel.DescribeWriteMode(package.CdText is not null);
        _rangeDisc.Visibility = Visibility.Visible;
        _rangeDisc.SelectedIndex = _list.SelectedIndex;
    }

    // ---- Device tasks ----

    /// <summary>Asked from the burn thread, which waits for the app's own dialog on the UI thread.</summary>
    private bool ConfirmFromWorker(string title, string message, string confirmLabel)
    {
        var answer = new TaskCompletionSource<bool>();
        DispatcherQueue.TryEnqueue(async () =>
        {
            try { answer.SetResult(await _confirm(title, message, confirmLabel)); }
            catch (Exception e) { answer.SetException(e); }
        });
        return answer.Task.GetAwaiter().GetResult();
    }

    private async Task BurnAsync()
    {
        if (_package is null || _directory is null) return;
        if (SelectedDevice is not { } device) { Append(Zh.T("请选择刻录机。", "Select a recorder.")); return; }
        if (SelectedSpeed is not { } choice) return;
        if (!await _confirm(Zh.T("确认 CD Extra 刻录", "Confirm the CD Extra burn"),
            Zh.F($"即将写入 {device.DisplayName}：\n{_package.Tracks.Count} 首音乐＋外圈图案数据，最后封盘。\n\n", $"About to write to {device.DisplayName}:\n{_package.Tracks.Count} music tracks plus the picture data on the outer rings, then the disc is closed.\n\n")
            + Zh.T("需要空白 CD-R。开始后取消或断电可能使盘片报废。是否开始？", "A blank CD-R is needed. Cancelling or losing power after the start may ruin the disc. Start?"), Zh.T("开始刻录", "Start burning"))) return;
        string directory = _directory;
        bool verifyPicture = _verifyPicture.IsChecked == true;
        bool eject = _eject.IsChecked == true;
        await RunAsync(Zh.T("刻录 CD Extra", "Burn CD Extra"), async (token, status) =>
        {
            _refreshMediaAfterTask = true;
            Append(Zh.F($"刻录机：{device.DisplayName}，请求 {choice.DisplayName}。刻录包：{directory}", $"Recorder: {device.DisplayName}, requested speed {choice.DisplayName}. Package: {directory}"));
            CdExtraPackage package = await Task.Run(() => CdExtraPackage.Load(directory), token);
            IProgress<string> progress = new Progress<string>(Append);
            var request = await StaWorker.RunAsync(() => package.CreateBurnRequest(
                directory, device.Id, choice.Speed, token, progress.Report));
            if (request.CdText is not null)
            {
                request = request with
                {
                    ConfirmWithoutCdText = reason => ConfirmFromWorker(Zh.T("光驱无法写入 CD-TEXT", "The drive cannot write CD-TEXT"),
                        reason + Zh.T("\n\n继续刻录时盘片不会带有专辑、曲名和艺术家文字，音乐与图案照常写入；盘片目前仍未写入任何数据。是否不带 CD-TEXT 继续？", "\n\nIf you continue, the disc will carry no album, title or artist text; the music and the picture are written as usual. Nothing has been written to the disc yet. Continue without CD-TEXT?"),
                        Zh.T("不带 CD-TEXT 继续", "Continue without CD-TEXT")),
                };
            }
            if (request.HasCustomTrackGaps)
            {
                request = request with
                {
                    ConfirmDefaultTrackGaps = reason => ConfirmFromWorker(Zh.T("光驱无法按所选停顿写入", "The drive cannot write the chosen gaps"),
                        reason + Zh.T("\n\n继续刻录时每两首之间会是约 2 秒的停顿，音乐与图案照常写入；盘片目前仍未写入任何数据。是否改用 2 秒停顿继续？", "\n\nIf you continue, there will be a gap of about 2 seconds between tracks; the music and the picture are written as usual. Nothing has been written to the disc yet. Continue with 2-second gaps?"),
                        Zh.T("改用 2 秒继续", "Continue with 2 s")),
                };
            }
            request = request with { VerifyPicture = verifyPicture, EjectOnSuccess = eject };
            string? lastPhase = null;
            _milestones.Begin(testWrite: request.TestWrite, cdText: request.CdText is not null);
            var deviceProgress = new Progress<OpticalBurnProgress>(value =>
            {
                if (_operation?.Token != token) return;
                _milestones.Observe(value);
                if (value.Stage is "diagnostic" or "reconnect" || lastPhase != value.Stage) Append(value.Message);
                lastPhase = value.Stage;
                status.Report(new(value.Message, value.TotalBytes > 0 ? value.Fraction : null));
            });
            CdExtraBurnResult result;
            try
            {
                result = await new WindowsImapiBurner().BurnCdExtraAsync(request, deviceProgress, token);
            }
            catch (Exception e)
            {
                _milestones.Fail(e.Message, cancelled: e is OperationCanceledException);
                throw;
            }
            if (result.VerifiedPictureSectors > 0)
            {
                _milestones.Succeed(L.F($"图案轨 {result.VerifiedPictureSectors:N0} 个扇区读回一致"));
                Append(Zh.F($"已封盘，图案轨 {result.VerifiedPictureSectors:N0} 个扇区全部读回校验通过。", $"Disc closed; all {result.VerifiedPictureSectors:N0} sectors of the picture track were read back and verified."));
            }
            else
            {
                _milestones.Succeed();
                Append(Zh.T("已封盘；本次没有读回校验图案。", "Disc closed; the picture was not read back this time."));
            }
            if (package.CdText is { } expected)
                Append(CdTextReadback.Report(_milestones, expected.ToAlbum(), result.CdText));
        });
    }

    private async Task ResumePictureAsync()
    {
        if (_operation is not null || SelectedDevice is not { } device) return;
        string? path = new FileDialogService(_owner).PickCdExtraCheckpoint(_directory);
        if (path is null || !await _dialogs.PrimaryAsync(Zh.T("图案断点续写与校验", "Resume / verify the picture"),
            Zh.F($"{device.DisplayName}\n{path}\n\n确认原盘与已写数据后续写缺失部分。已封盘时只读校验。", $"{device.DisplayName}\n{path}\n\nThe original disc and the data already written are checked before the missing part is written. A closed disc is only verified."), Zh.T("开始", "Start"))) return;
        await RunAsync(Zh.T("图案断点续写与校验", "Resume / verify the picture"), async (token, status) =>
        {
            _refreshMediaAfterTask = true;
            _milestones.Begin(resume: true);
            var progress = new Progress<OpticalBurnProgress>(p =>
            {
                if (_operation?.Token != token) return;
                _milestones.Observe(p);
                if (p.Stage is "diagnostic" or "reconnect" or "finalize" or "complete") Append(p.Message);
                status.Report(new(p.Message, p.TotalBytes > 0 ? p.Fraction : null));
            });
            long sectors;
            try
            {
                sectors = await new WindowsImapiBurner().ResumeCdExtraPictureAsync(device.Id, path, progress, token);
            }
            catch (Exception e)
            {
                _milestones.Fail(e.Message, cancelled: e is OperationCanceledException);
                throw;
            }
            _milestones.Succeed(L.F($"图案轨全部 {sectors:N0} 个扇区读回一致"));
            Append(Zh.F($"图案轨 {sectors:N0} 个扇区全部读回校验通过。", $"All {sectors:N0} sectors of the picture track were read back and verified."));
        });
    }

    private async Task CheckMediaAsync()
    {
        if (SelectedDevice is not { } device) { Append(Zh.T("请选择刻录机。", "Select a recorder.")); return; }
        if (SelectedSpeed is not { } choice) return;
        await RunAsync(Zh.T("检查空白盘", "Check the blank disc"), async (token, _) =>
        {
            Append(Zh.F($"刻录机：{device.DisplayName}，请求 {choice.DisplayName}。", $"Recorder: {device.DisplayName}, requested speed {choice.DisplayName}."));
            OpticalMediaCapacity medium = await new WindowsImapiBurner().GetMediaCapacityAsync(
                device.Id, OpticalBurnMediaKind.CdAudio, token);
            if (medium.WritableSectors <= 0)
                throw new IOException(Zh.T("当前盘片没有可用的空白 CD 容量。", "This disc has no blank CD capacity."));
            Append(Zh.F($"设备报告可写 {medium.WritableSectors:N0} 扇区。", $"The device reports {medium.WritableSectors:N0} writable sectors."));
            Append(Zh.T("空白盘容量检查通过。开始刻录时将核对音频和图案的写入格式。", "The blank disc has enough room. The write formats for audio and picture are checked when the burn starts."));
        });
    }

    private async Task RunAsync(string task, Func<CancellationToken, IProgress<CdExtraProgress>, Task> action)
    {
        if (_operation is not null) return;
        using CancellationTokenSource cancellation = new();
        _operation = cancellation; _editing.IsEnabled = false; _burn.IsEnabled = false; _cancel.IsEnabled = true;
        _progress.Value = 0;
        SetProgress(new(Zh.F($"正在{task}…", $"{task}…")));
        IProgress<CdExtraProgress> status = new Progress<CdExtraProgress>(update =>
        {
            if (_operation == cancellation) SetProgress(update);
        });
        string result = Zh.T("任务完成", "Task finished");
        bool finished = true;
        try
        {
            StartHistory(task);
            string? version = typeof(DiscImageStudio.CdExtraWindow).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            Append(Zh.F($"开始任务：{task}（{version}）", $"Task started: {task} ({version})"));
            await action(cancellation.Token, status);
        }
        catch (OperationCanceledException) { finished = false; result = Zh.T("任务已取消", "Task cancelled"); }
        catch (Exception e) { finished = false; result = Zh.T("任务未完成", "Task did not finish"); Append(result + Zh.T("：", ": ") + e); }
        finally
        {
            // Let already queued worker messages reach the log before closing its file.
            var drained = new TaskCompletionSource();
            if (!DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () => drained.SetResult())) drained.SetResult();
            await drained.Task;
            Append(result);
            EndHistory();
            _operation = null;
            _progress.IsIndeterminate = false;
            if (finished) _progress.Value = 100;
            _status.Text = result;
            _editing.IsEnabled = true;
            UpdateMediaActions();
            _cancel.IsEnabled = false;
            if (_refreshMediaAfterTask)
            {
                _refreshMediaAfterTask = false;
                _ = RefreshWriteSpeedsAsync();
            }
        }
    }

    private void SetProgress(CdExtraProgress update)
    {
        _progress.IsIndeterminate = update.Fraction is null;
        if (update.Fraction is double fraction)
        {
            _progress.Value = Math.Clamp(fraction, 0, 1) * 100;
            _status.Text = $"{update.Message} · {_progress.Value:F0}%";
        }
        else _status.Text = update.Message;
    }

    // ---- History log ----

    private void StartHistory(string task)
    {
        try
        {
            Directory.CreateDirectory(DiscImageStudio.CdExtraWindow.LogDirectory);
            string stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
            string path = Path.Combine(DiscImageStudio.CdExtraWindow.LogDirectory, $"{stamp}_{task}_{Guid.NewGuid():N}.log");
            _historyLog = new StreamWriter(new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read))
                { AutoFlush = true };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Append(Zh.T("无法保存历史日志：", "Could not save the history log: ") + e.Message);
        }
    }

    private void EndHistory()
    {
        StreamWriter? log = _historyLog;
        _historyLog = null;
        try { log?.Dispose(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Append(Zh.T("无法保存历史日志：", "Could not save the history log: ") + e.Message);
        }
    }

    private async Task OpenHistoryAsync()
    {
        string text, fileName;
        try
        {
            Directory.CreateDirectory(DiscImageStudio.CdExtraWindow.LogDirectory);
            OpenFileDialog dialog = new() { InitialDirectory = DiscImageStudio.CdExtraWindow.LogDirectory, Filter = Zh.T("CD Extra 日志|*.log", "CD Extra logs|*.log"), Title = Zh.T("选择历史日志", "Choose a history log") };
            if (dialog.ShowDialog(_owner()) != true) return;
            using FileStream file = new(dialog.FileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using StreamReader reader = new(file);
            text = reader.ReadToEnd();
            fileName = Path.GetFileName(dialog.FileName);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Append(Zh.T("无法打开历史日志：", "Could not open the history log: ") + e.Message);
            return;
        }
        var view = new Grid();
        view.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        view.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        view.Children.Add(TitleRow(fileName, _overlay.Close));
        var box = new TextBox
        {
            Text = text,
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap,
            AcceptsReturn = true,
            FontSize = 12,
            FontFamily = new FontFamily("Cascadia Mono, Consolas"),
            Margin = new Thickness(16, 0, 16, 16),
        };
        ScrollViewer.SetVerticalScrollBarVisibility(box, ScrollBarVisibility.Auto);
        Grid.SetRow(box, 1);
        view.Children.Add(box);
        _overlay.EscapePressed = () => true;
        await _overlay.ShowAsync(view, 760, 520);
    }

    private void Append(string text)
    {
        string line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {text}";
        _log.Text += line + Environment.NewLine;
        ScrollLogToEnd();
        try { _historyLog?.WriteLine(line); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            EndHistory();
            Append(Zh.T("无法继续保存历史日志：", "Could not keep saving the history log: ") + e.Message);
        }
    }

    private void ScrollLogToEnd()
    {
        if (_scrollQueued) return;
        _scrollQueued = true;
        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
        {
            _scrollQueued = false;
            _logScroll.UpdateLayout();
            _logScroll.ChangeView(null, _logScroll.ScrollableHeight, null, true);
        });
    }
}
