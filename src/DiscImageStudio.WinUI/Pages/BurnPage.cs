using DiscImageStudio.Core;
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

    internal BurnPage(BurnViewModel vm, ShellViewModel shell, System.Windows.Input.ICommand? openCdExtra = null)
    {
        var page = new StackPanel { Margin = PageChrome.PagePadding };

        Button back = PageChrome.CommandButton(L.T("Standalone.ReturnToCalibration"), vm.NavigateCommand, Workspace.Calibration);
        _bind.On(vm, () => back.IsEnabled = vm.IsSetupEnabled, nameof(BurnViewModel.IsSetupEnabled));
        PageChrome.Show(back, vm.UseCalibrationPattern);
        Header = PageChrome.PageHeader(_bind, vm.PageTitle, L.T("Xaml.StreamDataDirectlyToDisc"),
            vm.NavigateCommand, () => vm.PageWorkspace, () => shell.IsProjectMode, back,
            vm, () => vm.FamilyLabel, nameof(BurnViewModel.FamilyLabel));
        _bind.On(shell, () => PageChrome.RefreshStages(Header), nameof(ShellViewModel.IsProjectMode));
        page.Children.Add(Header);

        page.Children.Add(ContentCard(vm));

        // The CD Extra package tool (as the WPF BurnView): it burns, so it is opened from here.
        var extraTool = new StackPanel();
        extraTool.Children.Add(PageChrome.Hint(L.T("Xaml.CdExtraPackagesHint")));
        Button openExtra = PageChrome.CommandButton(L.T("Xaml.OpenCdExtraPackageTool"), openCdExtra ?? vm.OpenCdExtraCommand, style: "AccentButtonStyle");
        openExtra.HorizontalAlignment = HorizontalAlignment.Left;
        openExtra.Margin = new Thickness(0, 12, 0, 0);
        extraTool.Children.Add(openExtra);
        Border extraToolCard = PageChrome.Section(L.T("Xaml.CdExtraPackages"), PackIconLucideKind.Music, extraTool);
        _bind.On(vm, () => PageChrome.Show(extraToolCard, vm.ShowCdExtraTool), nameof(BurnViewModel.ShowCdExtraTool));
        page.Children.Add(extraToolCard);
        page.Children.Add(RecorderCard(vm));
        page.Children.Add(TrackRangeCard(vm));
        page.Children.Add(PageChrome.MilestoneStrip(_bind, vm.Milestones));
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

        body.Children.Add(ColorArtworkControls.Mode(_bind, vm.State, OpticalDiscFamily.CompactDisc, vm,
            () => vm.ShowCdRgbkMode, () => vm.CanEditCdRgbkMode, () => vm.ShowCdRgbkHint,
            () => vm.CdRgbkHint,
            nameof(BurnViewModel.ShowCdRgbkMode),
            nameof(BurnViewModel.CanEditCdRgbkMode),
            nameof(BurnViewModel.ShowCdRgbkHint),
            nameof(BurnViewModel.CdRgbkHint),
            nameof(BurnViewModel.IsCdRgbk)));
        body.Children.Add(ColorArtworkControls.Mode(_bind, vm.State, OpticalDiscFamily.Dvd, vm,
            () => vm.ShowDvdRgbkMode, () => vm.CanEditDvdRgbkMode, () => vm.ShowDvdRgbkHint,
            () => vm.DvdRgbkHint,
            nameof(BurnViewModel.ShowDvdRgbkMode),
            nameof(BurnViewModel.CanEditDvdRgbkMode),
            nameof(BurnViewModel.ShowDvdRgbkHint),
            nameof(BurnViewModel.DvdRgbkHint),
            nameof(BurnViewModel.IsDvdRgbk)));
        body.Children.Add(ColorArtworkControls.Mode(_bind, vm.State, OpticalDiscFamily.BluRay, vm,
            () => vm.ShowBluRayDiffraction, () => vm.IsSetupEnabled, () => vm.UseBluRayDiffraction,
            () => L.T("ColorArtwork.BdViewingHint"),
            nameof(BurnViewModel.ShowBluRayDiffraction),
            nameof(BurnViewModel.IsSetupEnabled),
            nameof(BurnViewModel.UseBluRayDiffraction)));
        var dvd = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
        var compatibility = PageChrome.DvdReadCompatibility(_bind, vm,
            () => vm.DvdReadCompatibility, v => vm.DvdReadCompatibility = v,
            () => vm.DvdReadCompatibilityMode, v => vm.DvdReadCompatibilityMode = v,
            () => vm.CanEditDvdReadCompatibility,
            nameof(BurnViewModel.DvdReadCompatibility), nameof(BurnViewModel.DvdReadCompatibilityMode), nameof(BurnViewModel.CanEditDvdReadCompatibility));
        _bind.On(vm, () => PageChrome.Show(compatibility, !vm.IsDvdRgbk), nameof(vm.IsDvdRgbk));
        dvd.Children.Add(compatibility);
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
        CheckBox verifyPicture = PageChrome.Check(_bind, L.T("Xaml.CdExtraVerifyPicture"), vm, nameof(BurnViewModel.CdExtraVerifyPicture),
            () => vm.CdExtraVerifyPicture, v => vm.CdExtraVerifyPicture = v);
        verifyPicture.Margin = new Thickness(0, 8, 0, 0);
        _bind.On(vm, () => verifyPicture.IsEnabled = vm.IsSetupEnabled, nameof(BurnViewModel.IsSetupEnabled));
        extra.Children.Add(verifyPicture);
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
        // Enabled only while the command can run and the drive allows a speed read (WPF
        // binds both); a plain button, so the command's own CanExecute cannot override it.
        var readDisc = new Button { Content = Ui.IconText(PackIconLucideKind.Disc, L.T("Xaml.ReadDisc")) };
        readDisc.Click += (_, _) => { if (vm.IsSpeedRefreshEnabled && vm.RefreshSpeedsCommand.CanExecute(null)) vm.RefreshSpeedsCommand.Execute(null); };
        void UpdateReadDisc() => readDisc.IsEnabled = vm.IsSpeedRefreshEnabled && vm.RefreshSpeedsCommand.CanExecute(null);
        System.EventHandler readDiscChanged = (_, _) => UpdateReadDisc();
        readDisc.Loaded += (_, _) => { vm.RefreshSpeedsCommand.CanExecuteChanged -= readDiscChanged; vm.RefreshSpeedsCommand.CanExecuteChanged += readDiscChanged; UpdateReadDisc(); };
        readDisc.Unloaded += (_, _) => vm.RefreshSpeedsCommand.CanExecuteChanged -= readDiscChanged;
        _bind.On(vm, UpdateReadDisc, nameof(BurnViewModel.IsSpeedRefreshEnabled));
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
            Text = L.T("Xaml.StreamingBurnInterruptionWarning"),
            TextWrapping = TextWrapping.Wrap,
            Foreground = Ui.Brush("SystemFillColorCautionBrush"),
        });
        // As the WPF BurnView (upstream 1.7.0): a Blu-ray note, then the eject option.
        var bluRayNote = new TextBlock
        {
            Text = L.T("Xaml.BluRayStreamingMedia"),
            TextWrapping = TextWrapping.Wrap,
            Foreground = Ui.Brush("SystemFillColorCautionBrush"),
            Margin = new Thickness(0, 6, 0, 0),
        };
        _bind.On(vm, () => bluRayNote.Visibility = vm.IsBluRayBurn ? Visibility.Visible : Visibility.Collapsed,
            nameof(BurnViewModel.IsBluRayBurn));
        stack.Children.Add(bluRayNote);
        CheckBox eject = PageChrome.Check(_bind, L.T("Xaml.EjectDiscAfterBurn"), vm, nameof(BurnViewModel.EjectOnSuccess),
            () => vm.EjectOnSuccess, v => vm.EjectOnSuccess = v);
        eject.Margin = new Thickness(0, 14, 0, 0);
        _bind.On(vm, () => eject.IsEnabled = vm.IsSetupEnabled, nameof(BurnViewModel.IsSetupEnabled));
        stack.Children.Add(eject);
        CheckBox confirm = PageChrome.Check(_bind, L.T("Xaml.IHaveInsertedTheCorrectDisc"), vm, nameof(BurnViewModel.ConfirmChecked),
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
