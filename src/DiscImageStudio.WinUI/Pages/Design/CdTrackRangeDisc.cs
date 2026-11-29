using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DiscImageStudio.Controls;
using DiscImageStudio.Localization;
using DiscImageStudio.WinUI.Motion;
using Microsoft.UI;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.System;
using Windows.UI;

namespace DiscImageStudio.WinUI.Pages.Design;

/// <summary>WinUI port of the WPF CdTrackRangeDisc: the CD-Extra disc share drawn to scale,
/// one amber ring per music track (alternating shades), the session gap in grey and the
/// picture session in the accent colour. As in WPF, a new plan morphs the rings over 320 ms
/// (cubic ease-out; new rings grow out of the previous outermost one), and each ring's
/// highlight approaches its target exponentially (selected 1, hovered 0.45), so a quick hover
/// sweep never restarts a fade. Hovering shows the track card; click or arrows select.</summary>
internal sealed class CdTrackRangeDisc : UserControl
{
    private const double DiscRadiusMm = 60;
    private const double HubRadiusMm = 7.5;
    private const double CaptionHeight = 22;
    private static readonly TimeSpan MorphDuration = TimeSpan.FromMilliseconds(320);
    private static readonly Color AmberA = Color.FromArgb(0xFF, 0xF5, 0xA6, 0x23);
    private static readonly Color AmberB = Color.FromArgb(0xFF, 0xC9, 0x7C, 0x0A);
    private static readonly Color GapColor = Color.FromArgb(0xFF, 0x7A, 0x7A, 0x85);

    private readonly Canvas _canvas = new() { Background = new SolidColorBrush(Colors.Transparent) };
    private IReadOnlyList<CdTrackRange> _tracks = [];
    private double _session2Inner, _session2Outer;
    private int _selected = -1;
    private string _modeText = string.Empty;

    private (double Inner, double Outer)[] _from = [], _to = [];
    private (double Inner, double Outer) _session2From, _session2To;
    private TimeSpan _morphStart;
    private bool _morphing;
    private double _morph = 1;
    private double[] _highlight = [];
    private int _hover = -1;
    private Point _pointer;
    private TimeSpan _lastFrame;
    private bool _rendering;

    internal CdTrackRangeDisc()
    {
        IsTabStop = true;
        Content = _canvas;
        SizeChanged += (_, _) => Render();
        ActualThemeChanged += (_, _) => Render();
        Unloaded += (_, _) => StopRendering();
        Loaded += (_, _) => { if (_morphing || NeedsHighlightFrames()) StartRendering(); Render(); };
        PointerMoved += OnPointerMoved;
        PointerExited += (_, _) => { _hover = -1; ProtectedCursor = null; StartHighlight(); };
        PointerPressed += OnPointerPressed;
        KeyDown += OnKeyDown;
    }

    /// <summary>Raised when a click or an arrow key picks a track (two-way SelectedIndex).</summary>
    internal event Action<int>? SelectedIndexChanged;

    internal void Update(IReadOnlyList<CdTrackRange> tracks, double session2Inner, double session2Outer)
    {
        if (ReferenceEquals(tracks, _tracks) && session2Inner == _session2Inner && session2Outer == _session2Outer) return;
        (double, double)[] current = CurrentRings();
        (double Inner, double Outer) currentSession2 = CurrentSession2();
        _tracks = tracks;
        _session2Inner = session2Inner;
        _session2Outer = session2Outer;
        double grow = current.Length > 0 ? current[^1].Item2 : HubRadiusMm + 15;
        _from = tracks.Select((_, i) => i < current.Length ? current[i] : (grow, grow)).ToArray();
        _to = tracks.Select(t => (t.InnerRadiusMm, t.OuterRadiusMm)).ToArray();
        _session2From = currentSession2;
        _session2To = (session2Inner, session2Outer);
        if (_session2From.Inner <= 0) _session2From = (_session2To.Inner, _session2To.Inner);
        Array.Resize(ref _highlight, tracks.Count);
        _morph = 0;
        _morphing = true;
        _morphStart = TimeSpan.MinValue;
        if (_hover >= tracks.Count) _hover = -1;
        if (StudioTiming.Enabled && IsLoaded) StartRendering();
        else Snap();
        Render();
    }

    internal int SelectedIndex
    {
        get => _selected;
        set
        {
            if (_selected == value) return;
            _selected = value;
            StartHighlight();
        }
    }

    internal string ModeText
    {
        get => _modeText;
        set { _modeText = value ?? string.Empty; Render(); }
    }

    internal bool IsAnimating => _rendering;

    internal void Snap()
    {
        _morph = 1;
        _morphing = false;
        for (int i = 0; i < _highlight.Length; i++) _highlight[i] = i == _selected ? 1 : 0;
        StopRendering();
        Render();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        double side = double.IsInfinity(availableSize.Width) ? 220 : availableSize.Width;
        if (!double.IsInfinity(availableSize.Height)) side = Math.Min(side, availableSize.Height);
        base.MeasureOverride(new Size(side, side + CaptionHeight));
        return new Size(side, side + CaptionHeight);
    }

    private void StartHighlight()
    {
        if (StudioTiming.Enabled && IsLoaded) StartRendering();
        else Snap();
        Render();
    }

    private (double, double)[] CurrentRings()
    {
        double t = Ease(_morph);
        return _to.Select((to, i) => i < _from.Length ? (Lerp(_from[i].Inner, to.Inner, t), Lerp(_from[i].Outer, to.Outer, t)) : to).ToArray();
    }

    private (double Inner, double Outer) CurrentSession2()
    {
        double t = Ease(_morph);
        return (Lerp(_session2From.Inner, _session2To.Inner, t), Lerp(_session2From.Outer, _session2To.Outer, t));
    }

    private void StartRendering()
    {
        if (_rendering) return;
        _rendering = true;
        _lastFrame = TimeSpan.Zero;
        CompositionTarget.Rendering += OnFrame;
    }

    private void StopRendering()
    {
        if (!_rendering) return;
        _rendering = false;
        CompositionTarget.Rendering -= OnFrame;
    }

    private bool NeedsHighlightFrames()
    {
        for (int i = 0; i < _highlight.Length; i++)
            if (Math.Abs(_highlight[i] - Target(i)) > 0.001) return true;
        return false;
    }

    private double Target(int index) => index == _selected ? 1 : index == _hover ? 0.45 : 0;

    private void OnFrame(object? sender, object e)
    {
        TimeSpan now = ((RenderingEventArgs)e).RenderingTime;
        double dt = _lastFrame == TimeSpan.Zero ? 1 / 60.0 : Math.Clamp((now - _lastFrame).TotalSeconds, 0, 0.1);
        _lastFrame = now;
        if (_morphing)
        {
            if (_morphStart == TimeSpan.MinValue) _morphStart = now;
            _morph = Math.Clamp((now - _morphStart).TotalMilliseconds / MorphDuration.TotalMilliseconds, 0, 1);
            if (_morph >= 1) _morphing = false;
        }
        double k = 1 - Math.Exp(-dt * 14);
        for (int i = 0; i < _highlight.Length; i++) _highlight[i] += (Target(i) - _highlight[i]) * k;
        if (!_morphing && !NeedsHighlightFrames()) StopRendering();
        Render();
    }

    private (Point Center, double Scale) Frame()
    {
        double side = Math.Min(ActualWidth, Math.Max(0, ActualHeight - CaptionHeight));
        return (new Point(ActualWidth / 2, side / 2), side / 2 / DiscRadiusMm);
    }

    private Brush Res(string key) => Ui.Brush(key);

    private void Render()
    {
        _canvas.Children.Clear();
        (Point c, double scale) = Frame();
        if (scale <= 0) return;
        Color accent = (Res("AccentFillColorDefaultBrush") as SolidColorBrush)?.Color ?? Color.FromArgb(0xFF, 0x00, 0x78, 0xD4);
        Brush divider = Res("DividerStrokeColorDefaultBrush");

        Disc(c, DiscRadiusMm * scale, Res("SolidBackgroundFillColorTertiaryBrush"), divider);
        (double Inner, double Outer)[] rings = CurrentRings();
        (double s2In, double s2Out) = CurrentSession2();
        if (rings.Length > 0 && s2In > 0)
            Annulus(new SolidColorBrush(Color.FromArgb(0x70, GapColor.R, GapColor.G, GapColor.B)), c, scale, rings[^1].Outer, s2In);
        if (s2In > 0 && s2Out > s2In)
            Annulus(new SolidColorBrush(Color.FromArgb(0x90, accent.R, accent.G, accent.B)), c, scale, s2In, s2Out);
        for (int i = 0; i < rings.Length; i++)
        {
            double h = i < _highlight.Length ? _highlight[i] : 0;
            Annulus(new SolidColorBrush(Mix(i % 2 == 0 ? AmberA : AmberB, Colors.White, 0.28 * h)), c, scale, rings[i].Inner, rings[i].Outer);
            if (h > 0.05)
            {
                var outline = new SolidColorBrush(Color.FromArgb((byte)(255 * Math.Clamp(h, 0, 1)), 0xFF, 0xFF, 0xFF));
                Disc(c, rings[i].Inner * scale, null, outline, 1.5);
                Disc(c, rings[i].Outer * scale, null, outline, 1.5);
            }
        }
        Disc(c, HubRadiusMm * scale, Res("SolidBackgroundFillColorBaseBrush"), divider);
        Brush secondary = Res("TextFillColorSecondaryBrush");
        if (rings.Length == 0) Text("—", c, 12, secondary, top: false);
        if (_modeText.Length > 0) Text(_modeText, new Point(ActualWidth / 2, c.Y + DiscRadiusMm * scale + 4), 11, secondary, top: true);
        if (_hover >= 0 && _hover < _tracks.Count) HoverCard(_tracks[_hover]);
    }

    private void Disc(Point center, double radius, Brush? fill, Brush? stroke, double thickness = 1)
    {
        if (radius <= 0) return;
        var ellipse = new Ellipse { Width = 2 * radius, Height = 2 * radius, Fill = fill, Stroke = stroke, StrokeThickness = thickness, IsHitTestVisible = false };
        Canvas.SetLeft(ellipse, center.X - radius);
        Canvas.SetTop(ellipse, center.Y - radius);
        _canvas.Children.Add(ellipse);
    }

    private void Annulus(Brush brush, Point c, double scale, double inner, double outer)
    {
        if (outer <= inner) return;
        _canvas.Children.Add(new Path
        {
            Fill = brush,
            IsHitTestVisible = false,
            Data = new GeometryGroup
            {
                FillRule = FillRule.EvenOdd,
                Children =
                {
                    new EllipseGeometry { Center = c, RadiusX = outer * scale, RadiusY = outer * scale },
                    new EllipseGeometry { Center = c, RadiusX = Math.Max(0, inner * scale), RadiusY = Math.Max(0, inner * scale) },
                },
            },
        });
    }

    private void Text(string value, Point at, double size, Brush brush, bool top)
    {
        var text = new TextBlock { Text = value, FontSize = size, Foreground = brush, MaxWidth = Math.Max(1, ActualWidth), TextTrimming = TextTrimming.CharacterEllipsis, IsHitTestVisible = false };
        text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Canvas.SetLeft(text, at.X - text.DesiredSize.Width / 2);
        Canvas.SetTop(text, top ? at.Y : at.Y - text.DesiredSize.Height / 2);
        _canvas.Children.Add(text);
    }

    private void HoverCard(CdTrackRange track)
    {
        string detail = (string.IsNullOrWhiteSpace(track.Performer) ? string.Empty : track.Performer + "\n")
            + L.F($"{FormatDuration(track.Duration)} · {track.Sectors:N0} 扇区") + "\n"
            + $"LBA {track.StartLba:N0}–{track.StartLba + track.Sectors - 1:N0}\n"
            + string.Format(CultureInfo.InvariantCulture, "{0:F1}–{1:F1} mm", track.InnerRadiusMm, track.OuterRadiusMm);
        var stack = new StackPanel { Spacing = 2, MaxWidth = 220 };
        stack.Children.Add(new TextBlock { Text = $"{track.Number:00}  {track.Title}", FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
        stack.Children.Add(new TextBlock { Text = detail, FontSize = 11, Foreground = Res("TextFillColorSecondaryBrush"), TextWrapping = TextWrapping.Wrap });
        var card = new Border
        {
            Padding = new Thickness(10, 8, 10, 8),
            CornerRadius = new CornerRadius(6),
            BorderThickness = new Thickness(1),
            Background = Res("SolidBackgroundFillColorQuarternaryBrush"),
            BorderBrush = Res("DividerStrokeColorDefaultBrush"),
            Child = stack,
            IsHitTestVisible = false,
        };
        card.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Canvas.SetLeft(card, Math.Clamp(_pointer.X + 14, 0, Math.Max(0, ActualWidth - card.DesiredSize.Width)));
        Canvas.SetTop(card, Math.Clamp(_pointer.Y + 14, 0, Math.Max(0, ActualHeight - card.DesiredSize.Height)));
        _canvas.Children.Add(card);
    }

    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        _pointer = e.GetCurrentPoint(this).Position;
        int hit = HitTrack(_pointer);
        if (hit != _hover)
        {
            _hover = hit;
            ProtectedCursor = hit >= 0 ? InputSystemCursor.Create(InputSystemCursorShape.Hand) : null;
            StartHighlight();
        }
        else if (hit >= 0) Render();
    }

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        int hit = HitTrack(e.GetCurrentPoint(this).Position);
        if (hit < 0) return;
        SelectedIndex = hit;
        SelectedIndexChanged?.Invoke(hit);
        Focus(FocusState.Pointer);
        e.Handled = true;
    }

    private void OnKeyDown(object sender, KeyRoutedEventArgs e)
    {
        int count = _tracks.Count;
        if (count == 0) return;
        int next = _selected;
        if (e.Key is VirtualKey.Right or VirtualKey.Down) next = Math.Min(count - 1, _selected + 1);
        else if (e.Key is VirtualKey.Left or VirtualKey.Up) next = Math.Max(0, _selected - 1);
        else return;
        e.Handled = true;
        if (next == _selected) return;
        SelectedIndex = next;
        SelectedIndexChanged?.Invoke(next);
    }

    private int HitTrack(Point point)
    {
        (Point c, double scale) = Frame();
        if (scale <= 0) return -1;
        double dx = point.X - c.X, dy = point.Y - c.Y;
        double r = Math.Sqrt(dx * dx + dy * dy) / scale;
        (double Inner, double Outer)[] rings = CurrentRings();
        for (int i = 0; i < rings.Length; i++)
            if (r >= rings[i].Inner && r < rings[i].Outer) return i;
        return -1;
    }

    private static Color Mix(Color a, Color b, double t) => Color.FromArgb(0xFF,
        (byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));

    private static double Lerp(double a, double b, double t) => a + (b - a) * t;

    private static double Ease(double t) => 1 - Math.Pow(1 - Math.Clamp(t, 0, 1), 3);

    private static string FormatDuration(TimeSpan duration)
        => duration.TotalHours >= 1
            ? duration.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture)
            : duration.ToString(@"m\:ss", CultureInfo.InvariantCulture);
}
