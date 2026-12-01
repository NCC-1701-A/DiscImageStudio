using DiscImageStudio.Localization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DiscImageStudio.Services;
using DiscImageStudio.ViewModels;
using DiscImageStudio.WinUI.Pages.Common;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using CompareKind = DiscImageStudio.AlbumLookupWindow.CompareKind;
using CompareRow = DiscImageStudio.AlbumLookupWindow.CompareRow;

namespace DiscImageStudio.WinUI.Pages.CdExtra;

/// <summary>WinUI port of the WPF AlbumLookupWindow as a card over the CD Extra card. Every
/// search shows what will be sent and where before anything leaves the computer. Picking a
/// result reads its tracks and lists them beside the window's current text; only the ticked
/// lines are filled in, and only into the CD Extra window. The comparison rows are the WPF
/// window's own CompareRow, so what is proposed and applied is identical.</summary>
internal sealed class AlbumLookupCard : UserControl
{
    private readonly CdExtraCdTextModel _model;
    private readonly Func<string, string, string, Task<bool>> _confirm;
    private readonly Action<bool> _close;
    private readonly MusicBrainzClient _musicBrainz = new();
    private readonly AppleMusicClient _apple = new();
    private CancellationTokenSource? _request;
    private AlbumDetails? _details;
    private AppleStore _searchedStore;

    private readonly TextBox _albumBox = new();
    private readonly TextBox _artistBox = new();
    private readonly RadioButton _musicBrainzChoice = new() { Content = ZhExtension.Text("MusicBrainz（推荐）"), GroupName = "LookupSource", IsChecked = true, Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center };
    private readonly RadioButton _appleChoice = new() { Content = ZhExtension.Text("Apple Music（备选）"), GroupName = "LookupSource", Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
    private readonly ComboBox _storeBox = new() { MinWidth = 96, Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center };
    private readonly AppleStore[] _stores = Enum.GetValues<AppleStore>();
    private readonly Button _searchButton = new() { Content = ZhExtension.Text("搜索…"), VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _sourceHint = PageChrome.Hint(string.Empty);
    private readonly ListView _resultList = new() { SelectionMode = ListViewSelectionMode.Single };
    private readonly TextBlock _resultHint = PageChrome.Hint(ZhExtension.Text("填写专辑名或艺术家后点“搜索…”。\n每次搜索前都会先询问。"));
    private readonly TextBlock _compareTitle = PageChrome.CardTitle(Zh.T("对照", "Compare"));
    private readonly TextBlock _compareNote = PageChrome.Hint(string.Empty);
    private readonly CheckBox _performerCheck = new() { Content = ZhExtension.Text("同时替换每首的艺术家"), IsChecked = true, Margin = new Thickness(0, 6, 0, 0), Visibility = Visibility.Collapsed };
    private readonly StackPanel _compareList = new();
    private readonly TextBlock _statusText = new() { FontSize = 13, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
    private readonly Button _applyButton = new() { Content = ZhExtension.Text("填入勾选项"), IsEnabled = false };
    private IReadOnlyList<AlbumCandidate> _results = [];
    private List<CompareRow>? _rows;
    private readonly List<Binder> _rowBinds = new();

    internal AlbumLookupCard(CdExtraCdTextModel model, Func<string, string, string, Task<bool>> confirm, Action<bool> close)
    {
        _model = model;
        _confirm = confirm;
        _close = close;
        _searchButton.Style = Ui.ButtonStyle("AccentButtonStyle");
        _applyButton.Style = Ui.ButtonStyle("AccentButtonStyle");
        _albumBox.Text = model.AlbumTitle;
        _artistBox.Text = model.AlbumPerformer;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_albumBox, ZhExtension.Text("搜索专辑名"));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_artistBox, ZhExtension.Text("搜索艺术家"));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_storeBox, ZhExtension.Text("Apple 区域"));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_resultList, ZhExtension.Text("搜索结果"));
        ToolTipService.SetToolTip(_musicBrainzChoice, ZhExtension.Text("优先使用拉丁字母版曲目表与艺术家英文名"));
        foreach (AppleStore store in _stores) _storeBox.Items.Add(new ComboBoxItem { Content = AppleMusicClient.StoreName(store) });
        _storeBox.SelectedIndex = 0;
        _musicBrainzChoice.Checked += (_, _) => UpdateSourceHint();
        _appleChoice.Checked += (_, _) => UpdateSourceHint();
        UpdateSourceHint();
        _searchButton.Click += async (_, _) => await SearchAsync();
        _resultList.SelectionChanged += async (_, _) => await ReadSelectedAsync();
        _performerCheck.Checked += (_, _) => UpdateApply();
        _performerCheck.Unchecked += (_, _) => UpdateApply();
        _applyButton.Click += (_, _) => ApplySelection();
        _statusText.Text = Zh.F($"窗口中有 {model.Rows.Count} 首。查到的文字只填入 CD Extra 窗口，不改动设计页。", $"This window has {model.Rows.Count} tracks. What is found is filled into the CD Extra window only; the design page is not changed.");
        ClearComparison();
        Content = Build();
    }

    /// <summary>Cancels a request still in flight (the card is closing).</summary>
    internal void Cancel() => _request?.Cancel();

    private UIElement Build()
    {
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.Children.Add(CdExtraCard.TitleRow(ZhExtension.Text("在线查找专辑信息"), () => _close(false)));

        var search = new StackPanel { Margin = new Thickness(20, 14, 20, 10) };
        var album = new StackPanel();
        album.Children.Add(PageChrome.FieldLabel(Zh.T("专辑名", "Album title"), 4));
        album.Children.Add(_albumBox);
        var artist = new StackPanel();
        artist.Children.Add(PageChrome.FieldLabel(ZhExtension.Text("艺术家"), 4));
        artist.Children.Add(_artistBox);
        search.Children.Add(PageChrome.Columns(10, album, artist));
        var sourceLabel = new TextBlock { Text = ZhExtension.Text("来源"), FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
        var row = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        foreach (FrameworkElement item in new FrameworkElement[] { sourceLabel, _musicBrainzChoice, _appleChoice, _storeBox, _searchButton }) row.Children.Add(item);
        search.Children.Add(row);
        _sourceHint.TextWrapping = TextWrapping.Wrap;
        _sourceHint.Margin = new Thickness(0, 8, 0, 0);
        search.Children.Add(_sourceHint);
        Grid.SetRow(search, 1);
        root.Children.Add(search);

        var lists = new Grid { Margin = new Thickness(20, 0, 20, 0), ColumnSpacing = 12 };
        lists.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        lists.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3, GridUnitType.Star) });
        var results = new Grid();
        results.Children.Add(_resultList);
        _resultHint.TextAlignment = TextAlignment.Center;
        _resultHint.HorizontalAlignment = HorizontalAlignment.Center;
        _resultHint.VerticalAlignment = VerticalAlignment.Center;
        _resultHint.Margin = new Thickness(16);
        _resultHint.IsHitTestVisible = false;
        results.Children.Add(_resultHint);
        lists.Children.Add(Framed(results, new Thickness(4)));

        var compare = new Grid();
        compare.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        compare.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var head = new StackPanel { Margin = new Thickness(0, 0, 0, 6) };
        head.Children.Add(_compareTitle);
        _compareNote.TextWrapping = TextWrapping.Wrap;
        _compareNote.Margin = new Thickness(0, 2, 0, 0);
        head.Children.Add(_compareNote);
        head.Children.Add(_performerCheck);
        compare.Children.Add(head);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_compareList, ZhExtension.Text("逐项对照"));
        var scroll = new ScrollViewer { Content = _compareList, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        Grid.SetRow(scroll, 1);
        compare.Children.Add(scroll);
        Border compareFrame = Framed(compare, new Thickness(10, 8, 10, 8));
        Grid.SetColumn(compareFrame, 1);
        lists.Children.Add(compareFrame);
        Grid.SetRow(lists, 2);
        root.Children.Add(lists);

        var footer = new Grid();
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        footer.Children.Add(_statusText);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        var close = new Button { Content = ZhExtension.Text("关闭") };
        close.Click += (_, _) => _close(false);
        buttons.Children.Add(close);
        buttons.Children.Add(_applyButton);
        Grid.SetColumn(buttons, 1);
        footer.Children.Add(buttons);
        Border band = PageChrome.Band(footer, top: true, new Thickness(20, 10, 20, 12));
        band.Margin = new Thickness(0, 12, 0, 0);
        Grid.SetRow(band, 3);
        root.Children.Add(band);
        return root;
    }

    private static Border Framed(UIElement child, Thickness padding) => new()
    {
        Child = child,
        Padding = padding,
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(2),
        BorderBrush = Ui.Brush("DividerStrokeColorDefaultBrush"),
    };

    private AlbumSource SelectedSource => _appleChoice.IsChecked == true ? AlbumSource.Apple : AlbumSource.MusicBrainz;

    private AppleStore SelectedStore => _storeBox.SelectedIndex >= 0 ? _stores[_storeBox.SelectedIndex] : AppleStore.HongKong;

    private void UpdateSourceHint()
    {
        _storeBox.IsEnabled = _appleChoice.IsChecked == true;
        _sourceHint.Text = SelectedSource == AlbumSource.MusicBrainz
            ? Zh.T("MusicBrainz 是开放的音乐数据库：日文专辑常有罗马字或英文曲目表，华语艺术家常有英文名；中文曲名通常只有原文。", "MusicBrainz is an open music database: Japanese albums often have a romanized or English track list and Chinese artists often have an English name; Chinese titles are usually listed in the original only.")
            : Zh.T("Apple Music 公开目录：返回所选区域商店的原文，不翻译曲名。中国大陆区不提供专辑与曲目数据，因此未列出。", "The public Apple Music catalogue returns the text of the chosen regional store and does not translate titles. The mainland China store offers no album or track data, so it is not listed.");
    }

    /// <summary>Sends nothing unless the user agrees to this exact search.</summary>
    private async Task SearchAsync()
    {
        string album = _albumBox.Text.Trim(), artist = _artistBox.Text.Trim();
        if (album.Length == 0 && artist.Length == 0)
        {
            _statusText.Text = Zh.T("请填写专辑名或艺术家。", "Enter an album title or an artist.");
            return;
        }
        AlbumSource source = SelectedSource;
        AppleStore store = SelectedStore;
        string host = source == AlbumSource.MusicBrainz ? "MusicBrainz（musicbrainz.org）" : $"Apple（itunes.apple.com，{AppleMusicClient.StoreName(store)}）";
        string empty = Zh.T("（空）", "(empty)");
        string shownAlbum = album.Length > 0 ? album : empty, shownArtist = artist.Length > 0 ? artist : empty;
        string question = Zh.F($"将把以下文字发送到 {host}：\n\n专辑名：{shownAlbum}\n艺术家：{shownArtist}\n\n不会发送文件、路径或其他信息。", $"The following text will be sent to {host}:\n\nAlbum: {shownAlbum}\nArtist: {shownArtist}\n\nNo files, paths or other information are sent.");
        _searchButton.IsEnabled = false;
        bool agreed;
        try { agreed = await _confirm(Zh.T("联网搜索专辑", "Search for the album online"), question, Zh.T("搜索", "Search")); }
        finally { _searchButton.IsEnabled = _request is null; }
        if (!agreed) return;
        CancellationToken token = Begin(Zh.T("正在搜索…", "Searching…"));
        SetResults([]);
        ClearComparison();
        try
        {
            IReadOnlyList<AlbumCandidate> results = source == AlbumSource.MusicBrainz
                ? await _musicBrainz.SearchAsync(album, artist, token)
                : await _apple.SearchAsync(album, artist, store, token);
            if (token.IsCancellationRequested) return;
            _searchedStore = store;
            SetResults(results);
            PageChrome.Show(_resultHint, results.Count == 0);
            _resultHint.Text = source == AlbumSource.MusicBrainz
                ? Zh.T("没有找到。可改写关键词，或换用 Apple Music。", "Nothing found. Try other keywords, or switch to Apple Music.")
                : Zh.T("没有找到。可改写关键词，或换个区域。", "Nothing found. Try other keywords, or another region.");
            _statusText.Text = results.Count == 0 ? Zh.T("没有找到匹配的专辑。", "No matching album found.") : Zh.F($"找到 {results.Count} 个结果。点选一个查看曲目。", $"{results.Count} results. Select one to see its tracks.");
        }
        catch (AlbumLookupException exception)
        {
            _statusText.Text = exception.Message + (source == AlbumSource.MusicBrainz && exception.Retryable ? Zh.T(" 也可换用 Apple Music。", " You can also switch to Apple Music.") : string.Empty);
        }
        catch (OperationCanceledException) { }
        finally { End(token); }
    }

    private void SetResults(IReadOnlyList<AlbumCandidate> results)
    {
        _results = results;
        _resultList.Items.Clear();
        foreach (AlbumCandidate candidate in results)
        {
            var item = new StackPanel { Margin = new Thickness(0, 2, 0, 2) };
            item.Children.Add(new TextBlock { Text = candidate.Title, FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
            string detail = string.Join(" · ", new[]
            {
                candidate.Artist, candidate.Year, candidate.TrackCount is int count ? Zh.F($"{count} 首", $"{count} tracks") : null, candidate.Note,
            }.Where(part => !string.IsNullOrWhiteSpace(part)));
            item.Children.Add(new TextBlock { Text = detail, FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis, Foreground = Ui.Brush("TextFillColorSecondaryBrush") });
            _resultList.Items.Add(item);
        }
    }

    private async Task ReadSelectedAsync()
    {
        int index = _resultList.SelectedIndex;
        if (index < 0 || index >= _results.Count) return;
        AlbumCandidate candidate = _results[index];
        CancellationToken token = Begin(Zh.T("正在读取曲目…", "Reading the tracks…"));
        ClearComparison();
        try
        {
            AlbumDetails details = candidate.Source == AlbumSource.MusicBrainz
                ? await _musicBrainz.ReadAsync(candidate, token)
                : await _apple.ReadAsync(candidate, _searchedStore, token);
            if (token.IsCancellationRequested) return;
            ShowComparison(details);
        }
        catch (AlbumLookupException exception) { _statusText.Text = exception.Message; }
        catch (OperationCanceledException) { }
        finally { End(token); }
    }

    private void ShowComparison(AlbumDetails details)
    {
        _details = details;
        List<CompareRow> rows =
        [
            new(CompareKind.AlbumTitle, -1, Zh.T("专辑名", "Album title"), _model.AlbumTitle, details.Title, null),
            new(CompareKind.AlbumPerformer, -1, Zh.T("专辑艺术家", "Album artist"), _model.AlbumPerformer, details.Artist, null),
        ];
        int count = Math.Min(details.Tracks.Count, _model.Rows.Count);
        for (int index = 0; index < count; index++)
        {
            CdExtraTextRow current = _model.Rows[index];
            AlbumTrackInfo found = details.Tracks[index];
            rows.Add(new(CompareKind.Track, index, Zh.F($"第 {current.NumberText} 首", $"Track {current.NumberText}"),
                Join(current.Title, current.Performer), found.Title, found.Artist));
        }
        foreach (CompareRow row in rows)
        {
            row.Apply = !string.Equals(row.Current, row.Display, StringComparison.Ordinal);
            row.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(CompareRow.Apply)) UpdateApply(); };
        }
        SetComparison(rows);
        _compareTitle.Text = $"{details.Title} — {details.Artist}";
        string counts = details.Tracks.Count == _model.Rows.Count
            ? Zh.F($"{details.Tracks.Count} 首，与窗口一致。", $"{details.Tracks.Count} tracks, the same as this window.")
            : Zh.F($"专辑 {details.Tracks.Count} 首，窗口 {_model.Rows.Count} 首：按顺序对应前 {count} 首，请核对。", $"The album has {details.Tracks.Count} tracks and this window {_model.Rows.Count}: the first {count} are matched in order; please check them.");
        _compareNote.Text = (details.Note is null ? string.Empty : details.Note + "。") + counts;
        PageChrome.Show(_performerCheck, count > 0);
        UpdateApply();
    }

    private void SetComparison(List<CompareRow>? rows)
    {
        foreach (Binder bind in _rowBinds) bind.Dispose();
        _rowBinds.Clear();
        _compareList.Children.Clear();
        _rows = rows;
        if (rows is null) return;
        foreach (CompareRow row in rows)
        {
            var bind = new Binder();
            _rowBinds.Add(bind);
            var grid = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(78) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var apply = new CheckBox { MinWidth = 0, VerticalAlignment = VerticalAlignment.Top, Padding = new Thickness(0) };
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(apply, row.Label);
            bind.On(row, () => apply.IsChecked = row.Apply, nameof(CompareRow.Apply));
            apply.Click += (_, _) => row.Apply = apply.IsChecked == true;
            grid.Children.Add(apply);
            grid.Children.Add(Cell(new TextBlock { Text = row.Label, FontSize = 11, Margin = new Thickness(4, 2, 0, 0), Foreground = Ui.Brush("TextFillColorSecondaryBrush") }, 1));
            var current = new TextBlock { Text = row.Current, FontSize = 13, TextWrapping = TextWrapping.Wrap, Foreground = Ui.Brush("TextFillColorSecondaryBrush") };
            ToolTipService.SetToolTip(current, ZhExtension.Text("当前"));
            grid.Children.Add(Cell(current, 2));
            grid.Children.Add(Cell(new TextBlock { Text = "→", FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center }, 3));
            var display = new TextBlock { FontSize = 13, TextWrapping = TextWrapping.Wrap };
            ToolTipService.SetToolTip(display, ZhExtension.Text("查到的"));
            bind.On(row, () => display.Text = row.Display, nameof(CompareRow.Display));
            grid.Children.Add(Cell(display, 4));
            _compareList.Children.Add(grid);
        }
    }

    private static FrameworkElement Cell(FrameworkElement element, int column)
    {
        Grid.SetColumn(element, column);
        element.VerticalAlignment = VerticalAlignment.Top;
        return element;
    }

    private void UpdateApply()
    {
        bool performers = _performerCheck.IsChecked == true;
        if (_rows is { } rows)
        {
            foreach (CompareRow row in rows) row.ShowPerformer = performers;
            _applyButton.IsEnabled = _request is null && rows.Any(row => row.Apply);
        }
        else _applyButton.IsEnabled = false;
    }

    private void ApplySelection()
    {
        if (ApplyChosen()) _close(true);
    }

    /// <summary>Fills the ticked lines into the window's table; false when nothing was ticked.</summary>
    private bool ApplyChosen()
    {
        if (_details is null || _rows is not { } rows) return false;
        CompareRow[] chosen = rows.Where(row => row.Apply).ToArray();
        if (chosen.Length == 0) return false;
        bool performers = _performerCheck.IsChecked == true;
        string origin = _details.Source == AlbumSource.MusicBrainz ? "MusicBrainz" : "Apple";
        _model.ApplyLookup(
            chosen.FirstOrDefault(row => row.Kind == CompareKind.AlbumTitle)?.Proposed is { } title ? CdExtraCdTextModel.Clip(title) : null,
            chosen.FirstOrDefault(row => row.Kind == CompareKind.AlbumPerformer)?.Proposed is { } performer ? CdExtraCdTextModel.Clip(performer) : null,
            chosen.Where(row => row.Kind == CompareKind.Track).Select(row => (row.Row, (string?)CdExtraCdTextModel.Clip(row.Proposed),
                performers && row.ProposedPerformer is { } artist ? CdExtraCdTextModel.Clip(artist) : null)),
            origin);
        return true;
    }

    private void ClearComparison()
    {
        _details = null;
        SetComparison(null);
        _compareTitle.Text = Zh.T("对照", "Compare");
        _compareNote.Text = Zh.T("左侧点选一个结果后，这里逐项列出当前文字与查到的文字。", "Select a result on the left to compare the current text with what was found, item by item.");
        PageChrome.Show(_performerCheck, false);
        _applyButton.IsEnabled = false;
    }

    private CancellationToken Begin(string status)
    {
        _request?.Cancel();
        _request = new CancellationTokenSource();
        _searchButton.IsEnabled = false;
        _applyButton.IsEnabled = false;
        _statusText.Text = status;
        return _request.Token;
    }

    private void End(CancellationToken token)
    {
        if (_request is null || _request.Token != token) return;
        _request.Dispose();
        _request = null;
        _searchButton.IsEnabled = true;
        UpdateApply();
    }

    private static string Join(string title, string? performer)
        => string.IsNullOrWhiteSpace(performer) ? title : $"{title} · {performer}";
}
