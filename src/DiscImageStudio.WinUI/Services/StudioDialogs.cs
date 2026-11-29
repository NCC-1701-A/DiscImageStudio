using System;
using System.Threading.Tasks;
using DiscImageStudio.Localization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DiscImageStudio.WinUI.Services;

/// <summary>The shell's confirmation hooks as in-window ContentDialogs (the WinUI counterpart of
/// the WPF ConfirmModal card; never a system message box), plus the owner the shared
/// FileDialogService needs.</summary>
internal sealed class StudioDialogs
{
    private readonly Func<XamlRoot?> _root;
    private bool _open;

    internal StudioDialogs(Func<XamlRoot?> root) => _root = root;

    /// <summary>True confirms, false cancels.</summary>
    internal async Task<bool> ConfirmAsync(string title, string message, string confirmLabel)
        => await ShowAsync(title, message, confirmLabel, null) == ContentDialogResult.Primary;

    /// <summary>True saves, false discards, null cancels (the shell's three-way contract).</summary>
    internal async Task<bool?> ThreeWayAsync(string title, string message, string confirmLabel, string neutralLabel)
        => await ShowAsync(title, message, confirmLabel, neutralLabel) switch
        {
            ContentDialogResult.Primary => true,
            ContentDialogResult.Secondary => false,
            _ => null,
        };

    private async Task<ContentDialogResult> ShowAsync(string title, string message, string confirmLabel, string? neutralLabel)
    {
        // WinUI allows one ContentDialog per window at a time; a second request cancels.
        if (_open || _root() is not { } root) return ContentDialogResult.None;
        var dialog = new ContentDialog
        {
            XamlRoot = root,
            Title = title,
            Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = confirmLabel,
            CloseButtonText = L.T("取消"),
            DefaultButton = ContentDialogButton.Primary,
            Style = (Style)Application.Current.Resources["DefaultContentDialogStyle"],
        };
        if (neutralLabel is not null) dialog.SecondaryButtonText = neutralLabel;
        _open = true;
        try { return await dialog.ShowAsync(); }
        finally { _open = false; }
    }

    /// <summary>An invisible WPF window owned by the WinUI window, so the shared Win32 file dialogs
    /// (which take a WPF owner) open in front of the main window.</summary>
    internal static System.Windows.Window CreateFileDialogOwner(IntPtr mainWindow)
    {
        var owner = new System.Windows.Window
        {
            WindowStyle = System.Windows.WindowStyle.None,
            ShowInTaskbar = false,
            Width = 0,
            Height = 0,
        };
        var helper = new System.Windows.Interop.WindowInteropHelper(owner) { Owner = mainWindow };
        helper.EnsureHandle();
        return owner;
    }
}
