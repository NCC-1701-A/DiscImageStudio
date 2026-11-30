using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using DiscImageStudio.Burning;
using DiscImageStudio.Localization;
using DiscImageStudio.ViewModels;
using DiscImageStudio.WinUI.Pages.Common;
using DiscImageStudio.WinUI.Pages.Design;
using MahApps.Metro.IconPacks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace DiscImageStudio.WinUI.Pages;

/// <summary>WinUI port of the WPF BurnView on the same BurnViewModel (the project burn and the
/// calibration-target burn are two instances): content to write, recorder and speed, the
/// CD-Extra track ranges, the written/finalized/verified milestones, and the danger card that
/// holds the confirmation and the start button. Progress is reported by the job dock.</summary>
internal sealed class BurnPage : UserControl
{
    private readonly Binder _bind = new();

    internal BurnPage(BurnViewModel vm, ShellViewModel shell)
    {
        var page = new StackPanel { Margin = PageChrome.PagePadding };

        Button back = PageChrome.CommandButton(L.T("Standalone.ReturnToCalibration"), vm.NavigateCommand, Workspace.Calibration);
        _bind.On(vm, () => back.IsEnabled = vm.IsSetupEnabled, nameof(BurnViewModel.IsSetupEnabled));
        PageChrome.Show(back, vm.UseCalibrationPattern);
        Header = PageChrome.PageHeader(_bind, vm.PageTitle, L.T("Xaml.StreamDataDirectlyToABlankDiscWithoutFirst"),
            vm.NavigateCommand, () => vm.PageWorkspace, () => shell.IsProjectMode, back,
            vm, () => vm.FamilyLabel, nameof(BurnViewModel.FamilyLabel));
        _bind.On(shell, () => PageChrome.RefreshStages(Header), nameof(ShellViewModel.IsProjectMode));
        page.Children.Add(Header);

        page.Children.Add(ContentCard(vm));
        page.Children.Add(RecorderCard(vm));
        page.Children.Add(TrackRangeCard(vm));
        page.Children.Add(MilestoneStrip(vm.Milestones));
        page.Children.Add(DangerCard(vm));

        Content = new ScrollViewer { Content = page, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }

    internal Grid Header { get; }

    internal Button StartButton { get; private set; } = null!;

    private Border ContentCard(BurnViewModel vm)
    {
        var body = new StackPanel();
        var source = new StackPanel();
        var sourceTitle = new TextBlock { FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
        TextBlock sourceDetails = PageChrome.Hint(string.Empty);
        sourceDetails.Margin = new Thickness(0, 6, 0, 0);
        _bind.On(vm, () => { sourceTitle.Text = vm.SourceTitle; sourceDetails.Text = vm.SourceDetails; },
            nameof(BurnViewModel.SourceTitle), nameof(BurnViewModel.SourceDetails));
        source.Children.Add(sourceTitle);
        source.Children.Add(sourceDetails);
        body.Children.Add(new Border
        {
            Padding = new Thickness(14),
            CornerRadius = new CornerRadius(4),
            BorderThickness = new Thickness(1),
            Background = Ui.Brush("SubtleFillColorSecondaryBrush"),
            BorderBrush = Ui.Brush("DividerStrokeColorDefaultBrush"),
            Child = source,
        });

        var dvd = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
        dvd.Children.Add(PageChrome.DvdReadCompatibility(_bind, vm,
            () => vm.DvdReadCompatibility, v => vm.DvdReadCompatibility = v,
            () => vm.DvdReadCompatibilityMode, v => vm.DvdReadCompatibilityMode = v,
            () => vm.CanEditDvdReadCompatibility,
            nameof(BurnViewModel.DvdReadCompatibility), nameof(BurnViewModel.DvdReadCompatibilityMode), nameof(BurnViewModel.CanEditDvdReadCompatibility)));
        if (vm.UseCalibrationPattern)
        {
            TextBlock frozen = PageChrome.Hint(L.T("DvdReadCompatibility.FrozenHint"));
            frozen.Margin = new Thickness(0, 6, 0, 0);
            dvd.Children.Add(frozen);
        }
        CheckBox overwrite = PageChrome.Check(_bind, L.T("Xaml.AllowRewritableDvdOverwrite"), vm, nameof(BurnViewModel.AllowRewritableOverwrite),
            () => vm.AllowRewritableOverwrite, v => vm.AllowRewritableOverwrite = v);
        overwrite.Margin = new Thickness(0, 12, 0, 0);
        _bind.On(vm, () => overwrite.IsEnabled = vm.IsSetupEnabled, nameof(BurnViewModel.IsSetupEnabled));
        dvd.Children.Add(overwrite);
        TextBlock overwriteHint = PageChrome.Hint(L.T("Xaml.AllowRewritableDvdOverwriteHint"));
        overwriteHint.Margin = new Thickness(0, 4, 0, 0);
        dvd.Children.Add(overwriteHint);
        _bind.On(vm, () => PageChrome.Show(dvd, vm.IsDvdBurn), nameof(BurnViewModel.IsDvdBurn));
        body.Children.Add(dvd);

        var extra = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
        CheckBox testWrite = PageChrome.Check(_bind, L.T("Xaml.CdExtraTestWrite"), vm, nameof(BurnViewModel.CdExtraTestWrite),
            () => vm.CdExtraTestWrite, v => vm.CdExtraTestWrite = v);
        _bind.On(vm, () => testWrite.IsEnabled = vm.IsSetupEnabled, nameof(BurnViewModel.IsSetupEnabled));
        extra.Children.Add(testWrite);
        Button resume = PageChrome.CommandButton(L.T("Xaml.CdExtraResumePicture"), vm.ResumePictureCommand);
        resume.HorizontalAlignment = HorizontalAlignment.Left;
        resume.Margin = new Thickness(0, 8, 0, 0);
        extra.Children.Add(resume);
        TextBlock extraHint = PageChrome.Hint(L.T("Xaml.CdExtraBurnHint"));
        extraHint.Margin = new Thickness(0, 6, 0, 0);
        extra.Children.Add(extraHint);
        _bind.On(vm, () => PageChrome.Show(extra, vm.IsCdExtraBurn), nameof(BurnViewModel.IsCdExtraBurn));
        body.Children.Add(extra);
        return PageChrome.Section(L.T("Xaml.ContentToWrite"), PackIconLucideKind.Flame, body);
    }

    private Border RecorderCard(BurnViewModel vm)
    {
        var body = new StackPanel();
        body.Children.Add(PageChrome.FieldLabel(L.T("Xaml.Recorder")));
        var deviceRow = new Grid { ColumnSpacing = 8, Margin = new Thickness(0, 0, 0, 12) };
        deviceRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        deviceRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var devices = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(devices, L.T("Xaml.Recorder"));
        PageChrome.BindCombo<OpticalBurnDevice>(_bind, devices, vm, nameof(BurnViewModel.Devices), nameof(BurnViewModel.SelectedDevice),
            () => vm.Devices, () => vm.SelectedDevice, d => vm.SelectedDevice = d, d => d.DisplayName);
        deviceRow.Children.Add(devices);
        Button refresh = PageChrome.CommandButton(Ui.IconText(PackIconLucideKind.RotateCw, L.T("Xaml.Refresh")), vm.RefreshDevicesCommand);
        Grid.SetColumn(refresh, 1);
        deviceRow.Children.Add(refresh);
        body.Children.Add(deviceRow);
        TextBlock deviceStatus = PageChrome.Hint(string.Empty);
        _bind.On(vm, () => deviceStatus.Text = vm.DeviceStatusText, nameof(BurnViewModel.DeviceStatusText));
        body.Children.Add(deviceStatus);

        TextBlock speedLabel = PageChrome.FieldLabel(L.T("Xaml.WriteSpeed"));
        speedLabel.Margin = new Thickness(0, 16, 0, 6);
        body.Children.Add(speedLabel);
        var speedRow = new Grid { ColumnSpacing = 8, Margin = new Thickness(0, 0, 0, 8) };
        speedRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        speedRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var speeds = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(speeds, L.T("Xaml.WriteSpeed"));
        PageChrome.BindCombo<BurnViewModel.BurnWriteSpeedOption>(_bind, speeds, vm, nameof(BurnViewModel.Speeds), nameof(BurnViewModel.SelectedSpeed),
            () => vm.Speeds, () => vm.SelectedSpeed, s => vm.SelectedSpeed = s, s => s.DisplayName);
        _bind.On(vm, () => speeds.IsEnabled = vm.IsSpeedComboEnabled, nameof(BurnViewModel.IsSpeedComboEnabled));
        speedRow.Children.Add(speeds);
        Button readDisc = PageChrome.CommandButton(Ui.IconText(PackIconLucideKind.Disc, L.T("Xaml.ReadDisc")), vm.RefreshSpeedsCommand);
        _bind.On(vm, () => readDisc.IsEnabled = vm.IsSpeedRefreshEnabled && vm.RefreshSpeedsCommand.CanExecute(null), nameof(BurnViewModel.IsSpeedRefreshEnabled));
        Grid.SetColumn(readDisc, 1);
        speedRow.Children.Add(readDisc);
        body.Children.Add(speedRow);
        TextBlock speedStatus = PageChrome.Hint(string.Empty);
        _bind.On(vm, () => speedStatus.Text = vm.SpeedStatusText, nameof(BurnViewModel.SpeedStatusText));
        body.Children.Add(speedStatus);

        // The WPF card is disabled as a whole while setup is locked.
        var gate = new ContentControl { Content = body, HorizontalContentAlignment = HorizontalAlignment.Stretch, IsTabStop = false };
        _bind.On(vm, () => gate.IsEnabled = vm.IsSetupEnabled, nameof(BurnViewModel.IsSetupEnabled));
        return PageChrome.Section(L.T("Xaml.RecorderAndSpeed"), PackIconLucideKind.Info, gate);
    }

    /// <summary>CD-Extra: where each music track lands, from the plan the burn uses.</summary>
    private Border TrackRangeCard(BurnViewModel vm)
    {
        CdMusicViewModel music = vm.Music;
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var disc = new CdTrackRangeDisc { Width = 180 };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(disc, L.T("Xaml.CdTrackRangePreview"));
        disc.SelectedIndexChanged += index => music.SelectedTrackIndex = index;
        _bind.On(music, () => disc.Update(music.TrackRanges, music.PictureInnerRadiusMm, music.PictureOuterRadiusMm),
            nameof(CdMusicViewModel.TrackRanges), nameof(CdMusicViewModel.PictureInnerRadiusMm), nameof(CdMusicViewModel.PictureOuterRadiusMm));
        _bind.On(music, () => disc.SelectedIndex = music.SelectedTrackIndex, nameof(CdMusicViewModel.SelectedTrackIndex), nameof(CdMusicViewModel.SelectedTrack));
        _bind.On(music, () => disc.ModeText = music.RangeModeText, nameof(CdMusicViewModel.RangeModeText));
        grid.Children.Add(disc);

        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        TextBlock title = PageChrome.CardTitle(L.T("Xaml.CdTrackRangePreview"));
        title.Margin = new Thickness(0, 0, 0, 6);
        text.Children.Add(title);
        TextBlock summary = PageChrome.FieldLabel(string.Empty, 8);
        _bind.On(music, () => summary.Text = music.TrackSummary, nameof(CdMusicViewModel.TrackSummary));
        text.Children.Add(summary);
        var list = new RowList(L.T("Xaml.CdTrackRangePreview")) { MaxHeight = 150 };
        list.SelectionRequested += index => music.SelectedTrackIndex = index;
        void Rebuild()
        {
            var rows = new List<FrameworkElement>();
            foreach (CdMusicTrackRowViewModel track in music.Tracks)
                rows.Add(new TextBlock { Text = track.NumberText + "  " + track.FileName, TextTrimming = TextTrimming.CharacterEllipsis });
            list.SetRows(rows);
            list.SelectedIndex = music.SelectedTrackIndex;
        }
        NotifyCollectionChangedEventHandler changed = (_, _) => Rebuild();
        list.Loaded += (_, _) => { music.Tracks.CollectionChanged -= changed; music.Tracks.CollectionChanged += changed; Rebuild(); };
        list.Unloaded += (_, _) => music.Tracks.CollectionChanged -= changed;
        _bind.On(music, () => list.SelectedIndex = music.SelectedTrackIndex, nameof(CdMusicViewModel.SelectedTrackIndex), nameof(CdMusicViewModel.SelectedTrack));
        text.Children.Add(list);
        TextBlock share = PageChrome.Hint(string.Empty);
        share.Margin = new Thickness(0, 8, 0, 0);
        TextBlock session2 = PageChrome.Hint(string.Empty);
        _bind.On(music, () => { share.Text = music.MusicShareText; session2.Text = music.Session2Text; },
            nameof(CdMusicViewModel.MusicShareText), nameof(CdMusicViewModel.Session2Text));
        text.Children.Add(share);
        text.Children.Add(session2);
        Grid.SetColumn(text, 2);
        grid.Children.Add(text);

        Border card = PageChrome.Card(grid, 16);
        card.Margin = new Thickness(0, 0, 0, 24);
        _bind.On(vm, () => PageChrome.Show(card, vm.IsCdExtraBurn), nameof(BurnViewModel.IsCdExtraBurn));
        return card;
    }

    /// <summary>The WPF BurnMilestoneStrip: written, finalized and verified as three facts.</summary>
    private Border MilestoneStrip(BurnMilestonesViewModel milestones)
    {
        var stack = new StackPanel();
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetLiveSetting(stack, Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        var summary = new TextBlock { FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        _bind.On(milestones, () => summary.Text = milestones.Summary, nameof(BurnMilestonesViewModel.Summary));
        stack.Children.Add(summary);
        var items = new Grid();
        stack.Children.Add(items);
        var itemBinds = new List<Binder>();
        void Rebuild()
        {
            foreach (Binder old in itemBinds) old.Dispose();
            itemBinds.Clear();
            items.Children.Clear();
            items.ColumnDefinitions.Clear();
            int column = 0;
            foreach (BurnMilestone milestone in milestones.Items)
            {
                items.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var itemBind = new Binder();
                itemBinds.Add(itemBind);
                FrameworkElement cell = MilestoneCell(itemBind, milestone);
                Grid.SetColumn(cell, column++);
                items.Children.Add(cell);
            }
        }
        NotifyCollectionChangedEventHandler changed = (_, _) => Rebuild();
        stack.Loaded += (_, _) => { milestones.Items.CollectionChanged -= changed; milestones.Items.CollectionChanged += changed; Rebuild(); };
        stack.Unloaded += (_, _) => { milestones.Items.CollectionChanged -= changed; foreach (Binder old in itemBinds) old.Dispose(); itemBinds.Clear(); };

        var strip = new Border
        {
            Padding = new Thickness(16, 12, 16, 12),
            BorderThickness = new Thickness(1),
            Background = Ui.Brush("CardBackgroundFillColorDefaultBrush"),
            BorderBrush = Ui.Brush("DividerStrokeColorDefaultBrush"),
            Margin = new Thickness(0, 0, 0, 24),
            Child = stack,
        };
        _bind.On(milestones, () => PageChrome.Show(strip, milestones.IsVisible), nameof(BurnMilestonesViewModel.IsVisible));
        return strip;
    }

    private static FrameworkElement MilestoneCell(Binder bind, BurnMilestone milestone)
    {
        var grid = new Grid { Margin = new Thickness(0, 0, 12, 0) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var badge = new Grid { Width = 22, Height = 22, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 1, 10, 0) };
        var ring = new Ellipse { StrokeThickness = 1.5 };
        var glyphHost = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        badge.Children.Add(ring);
        badge.Children.Add(glyphHost);
        grid.Children.Add(badge);
        var text = new StackPanel();
        var title = new TextBlock { FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
        var detail = new TextBlock { FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0), Foreground = Ui.Brush("TextFillColorSecondaryBrush") };
        text.Children.Add(title);
        text.Children.Add(detail);
        Grid.SetColumn(text, 1);
        grid.Children.Add(text);
        bind.On(milestone, () =>
        {
            title.Text = milestone.Title;
            detail.Text = milestone.Detail;
            Brush muted = Ui.Brush("TextFillColorTertiaryBrush");
            Brush white = new SolidColorBrush(Microsoft.UI.Colors.White);
            ring.StrokeDashArray = null;
            ring.Fill = null;
            ring.Stroke = muted;
            title.Foreground = muted;
            glyphHost.Child = null;
            switch (milestone.State)
            {
                case MilestoneState.Active:
                    ring.Stroke = Ui.Brush("AccentFillColorDefaultBrush");
                    ring.StrokeDashArray = new DoubleCollection { 3, 2 };
                    title.Foreground = Ui.Brush("TextFillColorPrimaryBrush");
                    break;
                case MilestoneState.Done:
                    ring.Fill = ring.Stroke = Ui.Brush("SystemFillColorSuccessBrush");
                    glyphHost.Child = Ui.Icon(PackIconLucideKind.Check, 13, white);
                    title.Foreground = Ui.Brush("TextFillColorPrimaryBrush");
                    break;
                case MilestoneState.Failed:
                    ring.Fill = ring.Stroke = Ui.Brush("SystemFillColorCriticalBrush");
                    glyphHost.Child = Ui.Icon(PackIconLucideKind.X, 13, white);
                    title.Foreground = Ui.Brush("SystemFillColorCriticalBrush");
                    break;
                case MilestoneState.Skipped:
                    glyphHost.Child = Ui.Icon(PackIconLucideKind.Minus, 13, muted);
                    break;
            }
        }, nameof(BurnMilestone.Title), nameof(BurnMilestone.Detail), nameof(BurnMilestone.State));
        return grid;
    }

    /// <summary>The warning, its acknowledgement and the single action that starts the write.</summary>
    private Border DangerCard(BurnViewModel vm)
    {
        var stack = new StackPanel();
        var head = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(0, 0, 0, 8) };
        head.Children.Add(Ui.Icon(PackIconLucideKind.TriangleAlert, 24, Ui.Brush("SystemFillColorCautionBrush")));
        TextBlock title = PageChrome.CardTitle(L.T("Xaml.BeforeBurning"));
        title.VerticalAlignment = VerticalAlignment.Center;
        head.Children.Add(title);
        stack.Children.Add(head);
        stack.Children.Add(new TextBlock
        {
            Text = L.T("Xaml.StreamingRequiresBlankMediaInterruptionsPowerLossOrInsufficient"),
            TextWrapping = TextWrapping.Wrap,
            Foreground = Ui.Brush("TextFillColorPrimaryBrush"),
        });
        CheckBox confirm = PageChrome.Check(_bind, L.T("Xaml.IHaveInsertedTheCorrectBlankDisc"), vm, nameof(BurnViewModel.ConfirmChecked),
            () => vm.ConfirmChecked, v => vm.ConfirmChecked = v);
        confirm.Margin = new Thickness(0, 14, 0, 0);
        _bind.On(vm, () => confirm.IsEnabled = vm.IsSetupEnabled, nameof(BurnViewModel.IsSetupEnabled));
        stack.Children.Add(confirm);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(0, 16, 0, 0) };
        Button start = PageChrome.DangerButton(L.T("Xaml.StartStreamingBurn"));
        start.Click += (_, _) => { if (vm.StartBurnCommand.CanExecute(null)) _ = vm.StartBurnCommand.ExecuteAsync(null); };
        StartButton = start;
        // The disabled button names its missing precondition. A disabled WinUI button shows no
        // tooltip, so the reason sits on a wrapper that stays hit-testable.
        var startHost = new Border { Child = start, Background = PageChrome.Transparent };
        void StartState()
        {
            start.IsEnabled = vm.StartBurnCommand.CanExecute(null);
            ToolTipService.SetToolTip(startHost, vm.StartBurnDisabledReason);
        }
        vm.StartBurnCommand.CanExecuteChanged += (_, _) => StartState();
        _bind.On(vm, StartState, nameof(BurnViewModel.StartBurnDisabledReason));
        actions.Children.Add(startHost);
        actions.Children.Add(PageChrome.CommandButton(L.T("Xaml.CancelBurn"), vm.CancelBurnCommand));
        stack.Children.Add(actions);
        return PageChrome.DangerCard(stack);
    }
}
