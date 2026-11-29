using System.Collections.Generic;
using System.Collections.Specialized;
using DiscImageStudio.ViewModels;
using DiscImageStudio.WinUI.Motion;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DiscImageStudio.WinUI.Pages;

/// <summary>The WPF ToastHost: the shell's visible toasts, top-right over pages and sidebar,
/// as InfoBars. Hover or focus pauses a toast's lifetime; the close button ends it.</summary>
internal sealed class ToastHost : StackPanel
{
    private readonly ShellViewModel _shell;
    private readonly Dictionary<ToastItem, InfoBar> _bars = new();
    private readonly TextBlock _overflow = new() { HorizontalAlignment = HorizontalAlignment.Right, FontSize = 12 };

    internal ToastHost(ShellViewModel shell)
    {
        _shell = shell;
        Spacing = 8;
        Width = 360;
        HorizontalAlignment = HorizontalAlignment.Right;
        VerticalAlignment = VerticalAlignment.Top;
        Margin = new Thickness(0, 40, 16, 0);
        _overflow.Foreground = Ui.Brush("TextFillColorSecondaryBrush");
        shell.Toasts.CollectionChanged += OnToastsChanged;
        shell.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(ShellViewModel.ToastOverflowLabel)) ShowOverflow();
        };
        Rebuild();
    }

    internal int Count => _bars.Count;

    private void OnToastsChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rebuild();

    private void Rebuild()
    {
        var keep = new HashSet<ToastItem>(_shell.Toasts);
        foreach (ToastItem gone in new List<ToastItem>(_bars.Keys))
        {
            if (keep.Contains(gone)) continue;
            Children.Remove(_bars[gone]);
            _bars.Remove(gone);
        }
        int index = 0;
        foreach (ToastItem toast in _shell.Toasts)
        {
            if (!_bars.TryGetValue(toast, out InfoBar? bar))
            {
                bar = Create(toast);
                _bars[toast] = bar;
                Children.Insert(index, bar);
                StudioMotion.Enter(bar);
            }
            index++;
        }
        ShowOverflow();
    }

    private void ShowOverflow()
    {
        Children.Remove(_overflow);
        _overflow.Text = _shell.ToastOverflowLabel ?? string.Empty;
        if (_overflow.Text.Length > 0) Children.Add(_overflow);
    }

    private static InfoBar Create(ToastItem toast)
    {
        var bar = new InfoBar
        {
            Title = toast.Title,
            Message = toast.Message,
            IsOpen = true,
            IsClosable = true,
            Severity = toast.Kind switch
            {
                ToastKind.Success => InfoBarSeverity.Success,
                ToastKind.Warning => InfoBarSeverity.Warning,
                ToastKind.Error => InfoBarSeverity.Error,
                _ => InfoBarSeverity.Informational,
            },
            Background = Ui.Brush("SolidBackgroundFillColorTertiaryBrush"),
        };
        if (toast.ActionLabel is { } label && toast.Action is { } action)
        {
            var button = new Button { Content = label };
            button.Click += (_, _) => { action(); toast.Close(); };
            bar.ActionButton = button;
        }
        bar.Closed += (_, _) => toast.Close();
        bar.PointerEntered += (_, _) => toast.PauseLifetime();
        bar.PointerExited += (_, _) => toast.ResumeLifetime();
        bar.GotFocus += (_, _) => toast.PauseLifetime();
        bar.LostFocus += (_, _) => toast.ResumeLifetime();
        return bar;
    }
}
