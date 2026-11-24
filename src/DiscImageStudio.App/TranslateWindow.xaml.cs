using System.Windows;
using System.Windows.Interop;
using CommunityToolkit.Mvvm.ComponentModel;
using DiscImageStudio.ViewModels;

namespace DiscImageStudio;

/// <summary>
/// The DeepL result beside the original, line by line. Nothing changes in the CD-Extra
/// window until the user presses "填入勾选项"; each translation can be edited first.
/// </summary>
public sealed partial class TranslateWindow : TransitionWindow
{
    private readonly CdExtraCdTextModel _model;
    private readonly LineRow[] _lines;
    private bool _syncingAll;

    public TranslateWindow(CdExtraCdTextModel model, IReadOnlyList<CdExtraTextSlot> slots, IReadOnlyList<string> translations, string usage)
    {
        _model = model;
        InitializeComponent();
        _lines = slots.Select((slot, index) => new LineRow(slot, translations[index])).ToArray();
        foreach (LineRow line in _lines)
        {
            line.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(LineRow.Apply)) Update(); };
        }
        LineList.ItemsSource = _lines;
        AllCheck.Checked += (_, _) => SetAll(true);
        AllCheck.Unchecked += (_, _) => SetAll(false);
        ApplyButton.Click += (_, _) => ApplySelection();
        StatusText.Tag = usage;
        Update();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        WindowCorners.Apply(this);
        WindowCorners.EnableTransitions(new WindowInteropHelper(this).Handle);
    }

    internal IReadOnlyList<LineRow> Lines => _lines;

    private void ApplySelection()
    {
        if (ApplyChosen()) DialogResult = true;
    }

    /// <summary>Fills the ticked, non-empty translations into the window's table.</summary>
    internal bool ApplyChosen()
    {
        var chosen = _lines.Where(line => line.Apply && !string.IsNullOrWhiteSpace(line.Translation))
            .Select(line => (line.Slot, line.Translation)).ToArray();
        if (chosen.Length > 0) _model.ApplyTranslations(chosen);
        return chosen.Length > 0;
    }

    private void SetAll(bool value)
    {
        if (_syncingAll) return;
        _syncingAll = true;
        foreach (LineRow line in _lines) line.Apply = value;
        _syncingAll = false;
        Update();
    }

    private void Update()
    {
        int selected = _lines.Count(line => line.Apply);
        ApplyButton.IsEnabled = selected > 0;
        if (!_syncingAll)
        {
            _syncingAll = true;
            AllCheck.IsChecked = selected == _lines.Length ? true : selected == 0 ? false : null;
            _syncingAll = false;
        }
        StatusText.Text = $"已勾选 {selected} / {_lines.Length} 行。" + (StatusText.Tag as string ?? string.Empty);
    }

    /// <summary>One translated line.</summary>
    internal sealed partial class LineRow(CdExtraTextSlot slot, string translation) : ObservableObject
    {
        public CdExtraTextSlot Slot { get; } = slot;
        public string Label => Slot.Label;
        public string Original => Slot.Text;

        [ObservableProperty]
        private bool _apply = !string.IsNullOrWhiteSpace(translation) && translation.Trim() != slot.Text;

        [ObservableProperty]
        private string _translation = translation;
    }
}
