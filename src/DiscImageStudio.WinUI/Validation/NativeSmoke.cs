using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using DiscImageStudio.ViewModels;
using Microsoft.UI.Xaml;

namespace DiscImageStudio.WinUI.Validation;

/// <summary>Runs only with --ui-smoke &lt;folder&gt;: opens the main window on a real desktop,
/// checks that the shared WPF view models work inside the WinUI message loop, writes
/// smoke.json and exits. Never touches a drive, project or the user's settings.</summary>
internal static class NativeSmoke
{
    internal static async Task RunAsync(StudioWindow window, string directory)
    {
        var checks = new List<string>();
        void Require(bool ok, string what)
        {
            if (!ok) throw new InvalidOperationException("smoke check failed: " + what);
            checks.Add(what);
        }
        try
        {
            await WaitAsync(() => window.Content is FrameworkElement { IsLoaded: true }, "the main window loads");
            checks.Add("the main window loads");
            Require(System.Windows.Application.Current is not null, "WPF Application.Current exists for the shared view models");

            var dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
            bool invoked = false;
            _ = dispatcher.BeginInvoke(new Action(() => invoked = true));
            await WaitAsync(() => invoked, "a WPF Dispatcher.BeginInvoke runs inside the WinUI loop");
            checks.Add("a WPF Dispatcher.BeginInvoke runs inside the WinUI loop");

            int ticks = 0;
            var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            timer.Tick += (_, _) => ticks++;
            timer.Start();
            await WaitAsync(() => ticks >= 3, "a WPF DispatcherTimer ticks inside the WinUI loop");
            timer.Stop();
            checks.Add("a WPF DispatcherTimer ticks inside the WinUI loop");

            Require(window.ShownWorkspace == Workspace.Home, "the app starts on Home");
            await WaitAsync(() => window.HomePage is { IsLoaded: true }, "the Home page loads");
            checks.Add("the Home page loads");
            Require(window.HomePage!.TemplateCount == window.Shell.Home.Templates.Count && window.HomePage.TemplateCount > 0,
                "Home shows every template card");
            Require(Ui.Icon(MahApps.Metro.IconPacks.PackIconLucideKind.Disc3, 16) is Microsoft.UI.Xaml.Shapes.Path,
                "the WPF app's Lucide icons draw as WinUI paths");
            Require(Services.StudioDialogs.CreateFileDialogOwner(WinRT.Interop.WindowNative.GetWindowHandle(window)) is not null,
                "the file dialogs get a WPF owner window");
            Task creating = window.Shell.Home.NewProjectCommand.ExecuteAsync(null);
            await WaitAsync(() => window.Modal.IsOpen, "New project opens the project dialog");
            checks.Add("New project opens the project dialog");
            await Task.Delay(400);
            window.Modal.Close();
            await WaitAsync(() => !window.Modal.IsOpen && creating.IsCompleted, "cancelling the project dialog closes it and creates nothing");
            Require(window.Shell.CurrentProject is null, "cancelling the project dialog closes it and creates nothing");

            Task settings = window.OpenSettingsAsync();
            await WaitAsync(() => window.SettingsSurface.IsOpen && !window.SettingsSurface.IsTransitioning
                && window.SettingsSurface.DisplayedProgress == 1, "settings open out of the gear and settle");
            checks.Add("settings open out of the gear and settle");
            Require(window.SettingsPage is { Content: Microsoft.UI.Xaml.Controls.Border { Background: Microsoft.UI.Xaml.Media.AcrylicBrush or Microsoft.UI.Xaml.Media.SolidColorBrush } },
                "settings sit on an acrylic (or solid) surface, not a transparent one");
            window.SettingsPage!.SelectCategory(3);
            await WaitAsync(() => window.SettingsPage.ViewModel.Cleanup.Items.Count > 0 && !window.SettingsPage.ViewModel.Cleanup.IsScanning,
                "the cleanup category measures its items");
            checks.Add("the cleanup category measures its items");
            window.SettingsPage.RequestClose();
            await WaitAsync(() => settings.IsCompleted && !window.SettingsSurface.IsShown, "closing settings folds them back into the gear");
            checks.Add("closing settings folds them back into the gear");

            window.Shell.ShowToast("smoke", "toast", ToastKind.Info);
            await WaitAsync(() => window.Toasts.Count > 0, "a shell toast shows in the window");
            checks.Add("a shell toast shows in the window");

            window.Shell.SelectWorkspace(Workspace.Calibration);
            Require(window.ShownWorkspace == Workspace.Calibration, "the shell's workspace change switches the page");
            window.Shell.SelectWorkspace(Workspace.Home);
            Write(directory, true, null, checks);
        }
        catch (Exception error)
        {
            Write(directory, false, error.ToString(), checks);
            Program.ExitCode = 1;
        }
        finally
        {
            Application.Current.Exit();
        }
    }

    private static async Task WaitAsync(Func<bool> condition, string what)
    {
        for (int i = 0; i < 200 && !condition(); i++) await Task.Delay(50);
        if (!condition()) throw new TimeoutException("timed out: " + what);
    }

    internal static void Write(string directory, bool passed, string? error, IReadOnlyList<string>? checks = null)
    {
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "smoke.json"), JsonSerializer.Serialize(new
        {
            result = passed ? "passed" : "failed",
            version = typeof(NativeSmoke).Assembly.GetName().Version?.ToString(),
            os = Environment.OSVersion.VersionString,
            checks,
            error,
        }, new JsonSerializerOptions { WriteIndented = true }));
    }
}
