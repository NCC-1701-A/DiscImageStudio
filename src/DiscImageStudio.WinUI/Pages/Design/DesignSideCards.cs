using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using DiscImageStudio.Localization;
using DiscImageStudio.ViewModels;
using DiscImageStudio.WinUI.Motion;
using MahApps.Metro.IconPacks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.System;
using Windows.UI;

namespace DiscImageStudio.WinUI.Pages.Design;

/// <summary>The design page's CD cards (CD-Extra music, CD-TEXT) and the tone module, ported
/// from DesignView.xaml and TonePanel.xaml onto the same view models.</summary>
internal static class DesignSideCards
{
    internal static Border Card(UIElement child, Thickness padding) => new()
    {
        Padding = padding,
        CornerRadius = new CornerRadius(4),
        BorderThickness = new Thickness(1),
        Background = Ui.Brush("CardBackgroundFillColorDefaultBrush"),
        BorderBrush = Ui.Brush("CardStrokeColorDefaultBrush"),
        Child = child,
    };

    internal static TextBlock PanelTitle(string text) => new() { Text = text, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, FontSize = 14 };

    internal static TextBlock Hint(string text) => Ui.Label(text, "CaptionTextBlockStyle", Ui.Brush("TextFillColorSecondaryBrush"));

    internal static TextBlock FieldLabel(string text) => new() { Text = text, FontSize = 12, Margin = new Thickness(0, 0, 0, 4), Foreground = Ui.Brush("TextFillColorSecondaryBrush") };

    internal static Button IconButton(PackIconLucideKind kind, string tip, Action click, double size = 14)
    {
        var button = new Button
        {
            Content = Ui.Icon(kind, size, Ui.Brush("TextFillColorSecondaryBrush")),
            Padding = new Thickness(6),
            MinWidth = 0,
            MinHeight = 0,
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
            BorderThickness = new Thickness(0),
        };
        ToolTipService.SetToolTip(button, tip);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, tip);
        button.Click += (_, _) => click();
        return button;
    }

    /// <summary>The WPF SegmentedControl: two exclusive options, the second one bound.</summary>
    internal static Grid Segmented(Binder bind, string first, string second, INotifyPropertyChanged source, string property, Func<bool> get, Action<bool> set)
    {
        var grid = new Grid { ColumnSpacing = 4 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var a = new ToggleButton { Content = first, HorizontalAlignment = HorizontalAlignment.Stretch };
        var b = new ToggleButton { Content = second, HorizontalAlignment = HorizontalAlignment.Stretch };
        Grid.SetColumn(b, 1);
        a.Click += (_, _) => { set(false); a.IsChecked = !get(); b.IsChecked = get(); };
        b.Click += (_, _) => { set(true); a.IsChecked = !get(); b.IsChecked = get(); };
        bind.On(source, () => { a.IsChecked = !get(); b.IsChecked = get(); }, property);
        grid.Children.Add(a);
        grid.Children.Add(b);
        return grid;
    }

    internal static void Show(UIElement element, bool visible) => element.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;

    private static Grid Warning(Binder bind, INotifyPropertyChanged source, Func<bool> has, Func<string> text, string critical, params string[] properties)
    {
        var grid = new Grid { ColumnSpacing = 6 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        FrameworkElement icon = Ui.Icon(PackIconLucideKind.TriangleAlert, 14, Ui.Brush(critical));
        icon.VerticalAlignment = VerticalAlignment.Top;
        icon.Margin = new Thickness(0, 2, 0, 0);
        grid.Children.Add(icon);
        var label = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 12 };
        if (critical == "SystemFillColorCriticalBrush") label.Foreground = Ui.Brush(critical);
        Grid.SetColumn(label, 1);
        grid.Children.Add(label);
        bind.On(source, () => { Show(grid, has()); label.Text = text(); }, properties);
        return grid;
    }

    // ---- CD-Extra music ----

    internal static Border Music(DesignViewModel design, Binder bind, out RowList list, out CdTrackRangeDisc rangeDisc)
    {
        CdMusicViewModel music = design.Music;
        DiscParametersState state = music.State;
        var stack = new StackPanel();
        TextBlock title = PanelTitle(L.T("Xaml.CdExtraMusicTitle"));
        title.Margin = new Thickness(0, 0, 0, 12);
        stack.Children.Add(title);
        stack.Children.Add(Segmented(bind, L.T("Xaml.CdLayoutPictureOnly"), L.T("Xaml.CdLayoutExtra"), state,
            nameof(DiscParametersState.CdExtraEnabled), () => state.CdExtraEnabled, v => state.CdExtraEnabled = v));

        TextBlock off = Hint(L.T("Xaml.CdExtraOffHint"));
        off.Margin = new Thickness(0, 12, 0, 0);
        stack.Children.Add(off);

        var on = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        bind.On(state, () => { Show(off, !state.CdExtraEnabled); Show(on, state.CdExtraEnabled); }, nameof(DiscParametersState.CdExtraEnabled));
        Grid problem = Warning(bind, music, () => music.HasProblem, () => music.ProblemText, "SystemFillColorCriticalBrush",
            nameof(CdMusicViewModel.HasProblem), nameof(CdMusicViewModel.ProblemText));
        problem.Margin = new Thickness(0, 0, 0, 10);
        on.Children.Add(problem);
        TextBlock summary = FieldLabel(string.Empty);
        summary.Margin = new Thickness(0, 0, 0, 6);
        bind.On(music, () => summary.Text = music.TrackSummary, nameof(CdMusicViewModel.TrackSummary));
        on.Children.Add(summary);

        var rows = new RowList(L.T("Xaml.CdExtraMusicTitle")) { MaxHeight = 210 };
        list = rows;
        rows.DeleteRequested += () => { if (music.RemoveSelectedCommand.CanExecute(null)) music.RemoveSelectedCommand.Execute(null); };
        rows.SelectionRequested += index => music.SelectedTrackIndex = index;
        var rowBinds = new List<Binder>();
        void Rebuild()
        {
            foreach (Binder old in rowBinds) old.Dispose();
            rowBinds.Clear();
            var built = new List<FrameworkElement>();
            foreach (CdMusicTrackRowViewModel track in music.Tracks)
            {
                var rowBind = new Binder();
                rowBinds.Add(rowBind);
                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                TextBlock number = Hint(track.NumberText);
                number.Margin = new Thickness(0, 2, 0, 0);
                grid.Children.Add(number);
                var text = new StackPanel();
                var name = new TextBlock { Text = track.FileName, TextTrimming = TextTrimming.CharacterEllipsis };
                ToolTipService.SetToolTip(name, track.Path);
                var detail = new TextBlock { FontSize = 12, Margin = new Thickness(0, 2, 0, 0), TextWrapping = TextWrapping.Wrap };
                rowBind.On(track, () =>
                {
                    detail.Text = track.Detail;
                    detail.Foreground = Ui.Brush(track.HasError ? "SystemFillColorCriticalBrush" : "TextFillColorSecondaryBrush");
                }, nameof(CdMusicTrackRowViewModel.Detail), nameof(CdMusicTrackRowViewModel.HasError));
                text.Children.Add(name);
                text.Children.Add(detail);
                Grid.SetColumn(text, 1);
                grid.Children.Add(text);
                built.Add(grid);
            }
            rows.SetRows(built);
            rows.SelectedIndex = music.SelectedTrackIndex;
            Show(rows, music.HasTracks);
        }
        NotifyCollectionChangedEventHandler changed = (_, _) => Rebuild();
        music.Tracks.CollectionChanged += changed;
        rows.Unloaded += (_, _) => { music.Tracks.CollectionChanged -= changed; foreach (Binder old in rowBinds) old.Dispose(); rowBinds.Clear(); };
        rows.Loaded += (_, _) => { music.Tracks.CollectionChanged -= changed; music.Tracks.CollectionChanged += changed; Rebuild(); };
        bind.On(music, () => rows.SelectedIndex = music.SelectedTrackIndex, nameof(CdMusicViewModel.SelectedTrackIndex), nameof(CdMusicViewModel.SelectedTrack));
        on.Children.Add(rows);

        var actions = new Grid { Margin = new Thickness(0, 8, 0, 0) };
        actions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        actions.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var add = new Button { Content = L.T("Xaml.AddMusic"), HorizontalAlignment = HorizontalAlignment.Stretch };
        add.Click += (_, _) => { if (music.AddMusicCommand.CanExecute(null)) music.AddMusicCommand.Execute(null); };
        actions.Children.Add(add);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 0, 0, 0) };
        Button up = IconButton(PackIconLucideKind.ArrowUp, L.T("Xaml.MoveTrackUp"), () => { if (music.MoveUpCommand.CanExecute(null)) music.MoveUpCommand.Execute(null); });
        Button down = IconButton(PackIconLucideKind.ArrowDown, L.T("Xaml.MoveTrackDown"), () => { if (music.MoveDownCommand.CanExecute(null)) music.MoveDownCommand.Execute(null); });
        Button remove = IconButton(PackIconLucideKind.Trash2, L.T("Xaml.RemoveTrack"), () => { if (music.RemoveSelectedCommand.CanExecute(null)) music.RemoveSelectedCommand.Execute(null); });
        void Commands()
        {
            add.IsEnabled = music.AddMusicCommand.CanExecute(null);
            up.IsEnabled = music.MoveUpCommand.CanExecute(null);
            down.IsEnabled = music.MoveDownCommand.CanExecute(null);
            remove.IsEnabled = music.RemoveSelectedCommand.CanExecute(null);
        }
        music.AddMusicCommand.CanExecuteChanged += (_, _) => Commands();
        music.MoveUpCommand.CanExecuteChanged += (_, _) => Commands();
        music.MoveDownCommand.CanExecuteChanged += (_, _) => Commands();
        music.RemoveSelectedCommand.CanExecuteChanged += (_, _) => Commands();
        Commands();
        buttons.Children.Add(up);
        buttons.Children.Add(down);
        buttons.Children.Add(remove);
        Grid.SetColumn(buttons, 1);
        actions.Children.Add(buttons);
        on.Children.Add(actions);

        // Disc share: music | session gap | picture, by area, from the same plan as the canvas.
        var share = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
        TextBlock shareLabel = FieldLabel(L.T("Xaml.DiscShare"));
        shareLabel.Margin = new Thickness(0, 0, 0, 6);
        share.Children.Add(shareLabel);
        var disc = new CdTrackRangeDisc { Width = 200, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10) };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(disc, L.T("Xaml.CdTrackRangePreview"));
        rangeDisc = disc;
        disc.SelectedIndexChanged += index => music.SelectedTrackIndex = index;
        bind.On(music, () => disc.Update(music.TrackRanges, music.PictureInnerRadiusMm, music.PictureOuterRadiusMm),
            nameof(CdMusicViewModel.TrackRanges), nameof(CdMusicViewModel.PictureInnerRadiusMm), nameof(CdMusicViewModel.PictureOuterRadiusMm));
        bind.On(music, () => disc.SelectedIndex = music.SelectedTrackIndex, nameof(CdMusicViewModel.SelectedTrackIndex), nameof(CdMusicViewModel.SelectedTrack));
        bind.On(music, () => disc.ModeText = music.RangeModeText, nameof(CdMusicViewModel.RangeModeText));
        share.Children.Add(disc);

        var bar = new Grid { Height = 10, Margin = new Thickness(0, 0, 0, 8) };
        for (int i = 0; i < 3; i++) bar.ColumnDefinitions.Add(new ColumnDefinition());
        Brush accent = Ui.Brush("AccentFillColorDefaultBrush");
        var segments = new[]
        {
            new Border { Background = Solid(0xFFF5A623), CornerRadius = new CornerRadius(2, 0, 0, 2) },
            new Border { Background = Solid(0xFF7A7A85) },
            new Border { Background = accent, CornerRadius = new CornerRadius(0, 2, 2, 0) },
        };
        for (int i = 0; i < 3; i++) { Grid.SetColumn(segments[i], i); bar.Children.Add(segments[i]); }
        bind.On(music, () =>
        {
            bar.ColumnDefinitions[0].Width = Convert(music.MusicShareWidth);
            bar.ColumnDefinitions[1].Width = Convert(music.GapShareWidth);
            bar.ColumnDefinitions[2].Width = Convert(music.PictureShareWidth);
        }, nameof(CdMusicViewModel.MusicShareWidth), nameof(CdMusicViewModel.GapShareWidth), nameof(CdMusicViewModel.PictureShareWidth));
        share.Children.Add(bar);
        share.Children.Add(ShareLine(bind, music, Solid(0xFFF5A623), () => music.MusicShareText, nameof(CdMusicViewModel.MusicShareText)));
        share.Children.Add(ShareLine(bind, music, Solid(0xFF7A7A85), () => music.GapShareText, nameof(CdMusicViewModel.GapShareText)));
        share.Children.Add(ShareLine(bind, music, accent, () => music.PictureShareText, nameof(CdMusicViewModel.PictureShareText)));
        TextBlock session2 = Hint(string.Empty);
        session2.Margin = new Thickness(0, 6, 0, 0);
        bind.On(music, () => session2.Text = music.Session2Text, nameof(CdMusicViewModel.Session2Text));
        share.Children.Add(session2);
        bind.On(music, () => Show(share, music.HasLayout), nameof(CdMusicViewModel.HasLayout));
        on.Children.Add(share);

        TextBlock extraHint = Hint(L.T("Xaml.CdExtraHint"));
        extraHint.Margin = new Thickness(0, 10, 0, 0);
        on.Children.Add(extraHint);
        stack.Children.Add(on);

        Border card = Card(stack, new Thickness(14));
        card.Margin = new Thickness(0, 16, 0, 0);
        bind.On(design, () => Show(card, design.IsCd), nameof(DesignViewModel.IsCd), nameof(DesignViewModel.FamilyLabel));
        return card;
    }

    private static Brush Solid(uint argb) => new SolidColorBrush(Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb));

    private static GridLength Convert(System.Windows.GridLength length)
        => length.IsStar ? new GridLength(length.Value, GridUnitType.Star)
        : length.IsAuto ? GridLength.Auto
        : new GridLength(length.Value);

    private static Grid ShareLine(Binder bind, INotifyPropertyChanged source, Brush swatch, Func<string> text, string property)
    {
        var grid = new Grid { Margin = new Thickness(0, 0, 0, 3) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(new Rectangle { Width = 10, Height = 10, Fill = swatch, RadiusX = 2, RadiusY = 2, Margin = new Thickness(0, 2, 6, 0), VerticalAlignment = VerticalAlignment.Top });
        TextBlock label = Hint(string.Empty);
        Grid.SetColumn(label, 1);
        grid.Children.Add(label);
        bind.On(source, () => label.Text = text(), property);
        return grid;
    }

    // ---- CD-TEXT ----

    internal static Border CdText(DesignViewModel design, Binder bind)
    {
        CdTextViewModel cdText = design.CdText;
        var stack = new StackPanel();
        var head = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        TextBlock title = PanelTitle("CD-TEXT");
        title.VerticalAlignment = VerticalAlignment.Center;
        head.Children.Add(title);
        var write = new CheckBox { Content = L.T("Xaml.CdTextWrite"), MinWidth = 0 };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(write, L.T("Xaml.CdTextWrite"));
        bind.On(cdText, () => { write.IsChecked = cdText.IsEnabled; write.IsEnabled = cdText.IsAvailable; },
            nameof(CdTextViewModel.IsEnabled), nameof(CdTextViewModel.IsAvailable));
        write.Click += (_, _) => cdText.IsEnabled = write.IsChecked == true;
        Grid.SetColumn(write, 1);
        head.Children.Add(write);
        stack.Children.Add(head);

        var fields = new StackPanel();
        bind.On(cdText, () => Show(fields, cdText.IsEnabled), nameof(CdTextViewModel.IsEnabled));
        fields.Children.Add(Field(L.T("Xaml.CdTextAlbumTitle"), 4, bind.TwoWay(Box(L.T("Xaml.CdTextAlbumTitle")), cdText,
            nameof(CdTextViewModel.AlbumTitle), () => cdText.AlbumTitle, v => cdText.AlbumTitle = v)));
        fields.Children.Add(Field(L.T("Xaml.CdTextAlbumPerformer"), 8, bind.TwoWay(Box(L.T("Xaml.CdTextAlbumPerformer")), cdText,
            nameof(CdTextViewModel.AlbumPerformer), () => cdText.AlbumPerformer, v => cdText.AlbumPerformer = v)));

        var picture = new StackPanel();
        bind.On(cdText, () => Show(picture, cdText.IsPictureTrackMode), nameof(CdTextViewModel.IsPictureTrackMode));
        picture.Children.Add(FieldLabelAt(L.T("Xaml.CdTextPictureTrack"), 8));
        picture.Children.Add(Pair(
            bind.TwoWay(Box(L.T("Xaml.CdTextTrackTitle")), cdText, nameof(CdTextViewModel.PictureTrackTitle), () => cdText.PictureTrackTitle, v => cdText.PictureTrackTitle = v),
            bind.TwoWay(Box(L.T("Xaml.CdTextTrackPerformer")), cdText, nameof(CdTextViewModel.PictureTrackPerformer), () => cdText.PictureTrackPerformer, v => cdText.PictureTrackPerformer = v)));
        fields.Children.Add(picture);

        var musicMode = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
        bind.On(cdText, () => Show(musicMode, cdText.IsMusicMode), nameof(CdTextViewModel.IsMusicMode));
        var tracksHead = new Grid { Margin = new Thickness(0, 0, 0, 4) };
        tracksHead.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        tracksHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        TextBlock tracksLabel = FieldLabel(L.T("Xaml.CdTextTracks"));
        tracksLabel.Margin = new Thickness(0);
        tracksLabel.VerticalAlignment = VerticalAlignment.Center;
        tracksHead.Children.Add(tracksLabel);
        var fromTags = new Button { Content = L.T("Xaml.CdTextFromTags"), Height = 28, Padding = new Thickness(8, 0, 8, 0), Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent), BorderThickness = new Thickness(0) };
        fromTags.Click += (_, _) => { if (cdText.FillFromTagsCommand.CanExecute(null)) cdText.FillFromTagsCommand.Execute(null); };
        fromTags.IsEnabled = cdText.FillFromTagsCommand.CanExecute(null);
        cdText.FillFromTagsCommand.CanExecuteChanged += (_, _) => fromTags.IsEnabled = cdText.FillFromTagsCommand.CanExecute(null);
        Grid.SetColumn(fromTags, 1);
        tracksHead.Children.Add(fromTags);
        musicMode.Children.Add(tracksHead);
        var trackRows = new StackPanel();
        var rowBinds = new List<Binder>();
        void Rebuild()
        {
            foreach (Binder old in rowBinds) old.Dispose();
            rowBinds.Clear();
            trackRows.Children.Clear();
            foreach (CdTextTrackRowViewModel track in cdText.Tracks)
            {
                var rowBind = new Binder();
                rowBinds.Add(rowBind);
                var grid = new Grid { Margin = new Thickness(0, 0, 0, 6) };
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                TextBlock number = Hint(track.NumberText);
                number.VerticalAlignment = VerticalAlignment.Center;
                ToolTipService.SetToolTip(number, track.FileName);
                grid.Children.Add(number);
                TextBox titleBox = rowBind.TwoWay(Box(L.T("Xaml.CdTextTrackTitle")), track, nameof(CdTextTrackRowViewModel.Title), () => track.Title, v => track.Title = v);
                ToolTipService.SetToolTip(titleBox, track.FileName);
                Grid.SetColumn(titleBox, 1);
                grid.Children.Add(titleBox);
                TextBox performerBox = rowBind.TwoWay(Box(L.T("Xaml.CdTextTrackPerformer")), track, nameof(CdTextTrackRowViewModel.Performer), () => track.Performer, v => track.Performer = v);
                Grid.SetColumn(performerBox, 3);
                grid.Children.Add(performerBox);
                trackRows.Children.Add(grid);
            }
        }
        NotifyCollectionChangedEventHandler changed = (_, _) => Rebuild();
        trackRows.Loaded += (_, _) => { cdText.Tracks.CollectionChanged -= changed; cdText.Tracks.CollectionChanged += changed; Rebuild(); };
        trackRows.Unloaded += (_, _) => { cdText.Tracks.CollectionChanged -= changed; foreach (Binder old in rowBinds) old.Dispose(); rowBinds.Clear(); };
        musicMode.Children.Add(trackRows);
        fields.Children.Add(musicMode);

        Grid warning = Warning(bind, cdText, () => cdText.HasWarning, () => cdText.WarningText, "SystemFillColorCautionBrush",
            nameof(CdTextViewModel.HasWarning), nameof(CdTextViewModel.WarningText));
        warning.Margin = new Thickness(0, 8, 0, 0);
        fields.Children.Add(warning);
        stack.Children.Add(fields);

        TextBlock status = Hint(string.Empty);
        status.Margin = new Thickness(0, 8, 0, 0);
        bind.On(cdText, () =>
        {
            status.Text = cdText.StatusText;
            status.Foreground = Ui.Brush(cdText.HasError ? "SystemFillColorCriticalBrush" : "TextFillColorSecondaryBrush");
            Show(status, cdText.StatusText.Length > 0);
        }, nameof(CdTextViewModel.StatusText), nameof(CdTextViewModel.HasError));
        stack.Children.Add(status);

        Border card = Card(stack, new Thickness(14));
        card.Margin = new Thickness(0, 16, 0, 0);
        bind.On(design, () => Show(card, design.IsCd), nameof(DesignViewModel.IsCd), nameof(DesignViewModel.FamilyLabel));
        return card;
    }

    private static TextBox Box(string name)
    {
        var box = new TextBox { MaxLength = 160 };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(box, name);
        return box;
    }

    private static TextBlock FieldLabelAt(string text, double top)
    {
        TextBlock label = FieldLabel(text);
        label.Margin = new Thickness(0, top, 0, 4);
        return label;
    }

    private static StackPanel Field(string label, double top, TextBox box)
    {
        var panel = new StackPanel();
        panel.Children.Add(FieldLabelAt(label, top));
        panel.Children.Add(box);
        return panel;
    }

    private static Grid Pair(TextBox left, TextBox right)
    {
        var grid = new Grid { ColumnSpacing = 6 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ToolTipService.SetToolTip(left, Microsoft.UI.Xaml.Automation.AutomationProperties.GetName(left));
        ToolTipService.SetToolTip(right, Microsoft.UI.Xaml.Automation.AutomationProperties.GetName(right));
        Grid.SetColumn(right, 1);
        grid.Children.Add(left);
        grid.Children.Add(right);
        return grid;
    }

    // ---- Tone module ----

    internal static TonePanel Tone(DesignViewModel design, Binder bind) => new(design.Tone, bind);
}

/// <summary>A keyboard-focusable list of custom rows with a single selection (the WPF music
/// ListBox): click or Up/Down selects, Delete asks to remove the selected row.</summary>
internal sealed class RowList : UserControl
{
    private readonly StackPanel _rows = new();
    private readonly ScrollViewer _scroll = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    private int _selected = -1;

    internal RowList(string name)
    {
        IsTabStop = true;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(this, name);
        _scroll.Content = _rows;
        Content = _scroll;
        KeyDown += OnKeyDown;
    }

    internal event Action? DeleteRequested;

    internal event Action<int>? SelectionRequested;

    internal int Count => _rows.Children.Count;

    internal void SetRows(IReadOnlyList<FrameworkElement> rows)
    {
        _rows.Children.Clear();
        for (int i = 0; i < rows.Count; i++)
        {
            int index = i;
            var holder = new Border { Padding = new Thickness(8, 5, 8, 5), CornerRadius = new CornerRadius(2), Child = rows[i], Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent) };
            holder.PointerPressed += (_, e) =>
            {
                Focus(FocusState.Pointer);
                SelectionRequested?.Invoke(index);
                e.Handled = true;
            };
            _rows.Children.Add(holder);
        }
        Paint();
    }

    internal int SelectedIndex
    {
        get => _selected;
        set { _selected = value; Paint(); }
    }

    private void Paint()
    {
        for (int i = 0; i < _rows.Children.Count; i++)
            ((Border)_rows.Children[i]).Background = i == _selected
                ? Ui.Brush("SubtleFillColorSecondaryBrush")
                : new SolidColorBrush(Microsoft.UI.Colors.Transparent);
    }

    private void OnKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Delete) { DeleteRequested?.Invoke(); e.Handled = true; }
        else if (e.Key == VirtualKey.Down && Count > 0) { SelectionRequested?.Invoke(Math.Min(Count - 1, _selected + 1)); e.Handled = true; }
        else if (e.Key == VirtualKey.Up && Count > 0) { SelectionRequested?.Invoke(Math.Max(0, _selected - 1)); e.Handled = true; }
    }
}

/// <summary>Port of the WPF TonePanel: the composed picture's tone preview as a medallion and
/// the tone controls. In the rail it is one column with the disc tracking the card width;
/// once the page stacks the rail (module 520 px or wider) the preview sits left of the controls.</summary>
internal sealed class TonePanel : UserControl
{
    private const double WideBreakpoint = 520;
    private const double CompactDiscSize = 128;
    private const double WideDiscSize = 200;
    private const double PreviewCardChrome = 22;

    private readonly Grid _layout = new();
    private readonly Grid _previewHost = new() { Width = CompactDiscSize, Height = CompactDiscSize, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly Border _previewCard;
    private readonly StackPanel _controls = new() { Margin = new Thickness(0, 14, 0, 0) };
    private readonly Image _preview = new() { Stretch = Stretch.Uniform };

    internal TonePanel(ToneViewModel tone, Binder bind)
    {
        DiscParametersState state = tone.State;
        _layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0) });
        _layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0) });

        TextBlock title = DesignSideCards.PanelTitle(L.T("Xaml.Tone"));
        title.Margin = new Thickness(0, 0, 0, 12);
        Grid.SetColumnSpan(title, 3);
        _layout.Children.Add(title);

        var empty = new Ellipse { Fill = Ui.Brush("SolidBackgroundFillColorBaseBrush") };
        TextBlock none = DesignSideCards.Hint(L.T("Xaml.NoPreview"));
        none.HorizontalAlignment = HorizontalAlignment.Center;
        none.VerticalAlignment = VerticalAlignment.Center;
        _previewHost.Children.Add(_preview);
        _previewHost.Children.Add(empty);
        _previewHost.Children.Add(none);
        _previewHost.Children.Add(new Ellipse { Stroke = Ui.Brush("DividerStrokeColorDefaultBrush"), StrokeThickness = 1, Margin = new Thickness(0.6), IsHitTestVisible = false });
        bind.On(tone, () =>
        {
            _preview.Source = tone.HasTonePreview ? WpfImageBridge.ToWinUI(tone.TonePreviewImage) : null;
            DesignSideCards.Show(_preview, tone.HasTonePreview);
            DesignSideCards.Show(empty, !tone.HasTonePreview);
            DesignSideCards.Show(none, !tone.HasTonePreview);
        }, nameof(ToneViewModel.TonePreviewImage), nameof(ToneViewModel.HasTonePreview));
        _previewCard = new Border
        {
            Padding = new Thickness(10),
            CornerRadius = new CornerRadius(4),
            BorderThickness = new Thickness(1),
            Background = Ui.Brush("SubtleFillColorSecondaryBrush"),
            BorderBrush = Ui.Brush("DividerStrokeColorDefaultBrush"),
            Child = _previewHost,
        };
        Grid.SetRow(_previewCard, 1);
        _layout.Children.Add(_previewCard);

        _controls.Children.Add(SliderRow(bind, state, L.T("Xaml.Dithering"), 0, 1, 0.01,
            nameof(DiscParametersState.ToneDitherStrength), nameof(DiscParametersState.ToneDitherText),
            () => state.ToneDitherStrength, v => state.ToneDitherStrength = v, () => state.ToneDitherText, 0));
        _controls.Children.Add(SliderRow(bind, state, L.T("Xaml.Brightness"), -64, 64, 1,
            nameof(DiscParametersState.ToneBrightness), nameof(DiscParametersState.ToneBrightnessText),
            () => state.ToneBrightness, v => state.ToneBrightness = v, () => state.ToneBrightnessText, 12));

        var levels = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        TextBlock levelsLabel = DesignSideCards.FieldLabel(L.T("Xaml.GrayLevels"));
        levels.Children.Add(levelsLabel);
        levels.Children.Add(DesignSideCards.Segmented(bind, L.T("Xaml.2Levels"), L.T("Xaml.4Levels"), state,
            nameof(DiscParametersState.IsFourLevelSelected), () => state.IsFourLevelSelected, v => state.IsFourLevelSelected = v));
        TextBlock levelsHint = DesignSideCards.Hint(L.T("Xaml.FourLevelsUseFourTonesToRevealFinerDetails"));
        levelsHint.Margin = new Thickness(0, 4, 0, 0);
        levels.Children.Add(levelsHint);
        bind.On(tone, () => DesignSideCards.Show(levels, tone.IsCd), nameof(ToneViewModel.IsCd));
        _controls.Children.Add(levels);

        var srgb = new CheckBox { Content = L.T("Xaml.SRGBLinearizationGamma"), Margin = new Thickness(0, 12, 0, 0) };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(srgb, L.T("Xaml.SRGBLinearization"));
        bind.On(state, () => srgb.IsChecked = state.ToneSrgbLinearization, nameof(DiscParametersState.ToneSrgbLinearization));
        srgb.Click += (_, _) => state.ToneSrgbLinearization = srgb.IsChecked == true;
        _controls.Children.Add(srgb);
        TextBlock srgbHint = DesignSideCards.Hint(L.T("Xaml.MayImproveTheVisibilityOfTheDiscArtwork"));
        srgbHint.Margin = new Thickness(0, 4, 0, 0);
        _controls.Children.Add(srgbHint);

        var invert = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        var invertBox = new CheckBox { Content = L.T("Xaml.Invert3T6TMapping") };
        bind.On(state, () => invertBox.IsChecked = state.BdInvertMapping, nameof(DiscParametersState.BdInvertMapping));
        invertBox.Click += (_, _) => state.BdInvertMapping = invertBox.IsChecked == true;
        invert.Children.Add(invertBox);
        TextBlock invertHint = DesignSideCards.Hint(L.T("Xaml.SwapDarkAndLightRegionsActualDiscContrastDepends"));
        invertHint.Margin = new Thickness(0, 4, 0, 0);
        invert.Children.Add(invertHint);
        bind.On(tone, () => DesignSideCards.Show(invert, tone.IsBluRay), nameof(ToneViewModel.IsBluRay));
        _controls.Children.Add(invert);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 12, 0, 0) };
        var reset = new Button { Content = L.T("Xaml.ResetDefaults") };
        reset.Click += (_, _) => { if (tone.ResetToneCommand.CanExecute(null)) tone.ResetToneCommand.Execute(null); };
        var refresh = new Button { Content = L.T("Xaml.RefreshPreview") };
        refresh.Click += (_, _) => { if (tone.RefreshTonePreviewCommand.CanExecute(null)) tone.RefreshTonePreviewCommand.Execute(null); };
        void Commands()
        {
            reset.IsEnabled = tone.ResetToneCommand.CanExecute(null);
            refresh.IsEnabled = tone.RefreshTonePreviewCommand.CanExecute(null);
        }
        tone.ResetToneCommand.CanExecuteChanged += (_, _) => Commands();
        tone.RefreshTonePreviewCommand.CanExecuteChanged += (_, _) => Commands();
        Commands();
        actions.Children.Add(reset);
        actions.Children.Add(refresh);
        _controls.Children.Add(actions);
        Grid.SetRow(_controls, 2);
        _layout.Children.Add(_controls);

        Content = _layout;
        SizeChanged += (_, _) => UpdateResponsiveLayout();
    }

    private static StackPanel SliderRow(Binder bind, DiscParametersState state, string label, double min, double max, double step,
        string valueName, string textName, Func<double> get, Action<double> set, Func<string> text, double top)
    {
        var panel = new StackPanel { Margin = new Thickness(0, top, 0, 0) };
        var head = new Grid();
        TextBlock name = DesignSideCards.FieldLabel(label);
        name.Margin = new Thickness(0);
        head.Children.Add(name);
        var value = new TextBlock { HorizontalAlignment = HorizontalAlignment.Right, FontSize = 13 };
        head.Children.Add(value);
        panel.Children.Add(head);
        var slider = new Slider { Minimum = min, Maximum = max, StepFrequency = step, IsThumbToolTipEnabled = false };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(slider, label);
        bool pushing = false;
        bind.On(state, () => { pushing = true; slider.Value = get(); pushing = false; }, valueName);
        bind.On(state, () => value.Text = text(), textName);
        slider.ValueChanged += (_, e) => { if (!pushing && Math.Abs(e.NewValue - get()) > 1e-9) set(e.NewValue); };
        panel.Children.Add(slider);
        return panel;
    }

    private void UpdateResponsiveLayout()
    {
        if (ActualWidth <= 0) return;
        if (ActualWidth >= WideBreakpoint)
        {
            _layout.ColumnDefinitions[0].Width = new GridLength(240);
            _layout.ColumnDefinitions[1].Width = new GridLength(20);
            _layout.ColumnDefinitions[2].Width = new GridLength(1, GridUnitType.Star);
            Grid.SetRow(_controls, 1);
            Grid.SetColumn(_controls, 2);
            _controls.Margin = new Thickness(0);
            _previewHost.Width = _previewHost.Height = WideDiscSize;
            return;
        }
        _layout.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
        _layout.ColumnDefinitions[1].Width = new GridLength(0);
        _layout.ColumnDefinitions[2].Width = new GridLength(0);
        Grid.SetRow(_controls, 2);
        Grid.SetColumn(_controls, 0);
        _controls.Margin = new Thickness(0, 14, 0, 0);
        double disc = Math.Floor(ActualWidth - PreviewCardChrome);
        _previewHost.Width = _previewHost.Height = Math.Max(CompactDiscSize, disc);
    }
}
