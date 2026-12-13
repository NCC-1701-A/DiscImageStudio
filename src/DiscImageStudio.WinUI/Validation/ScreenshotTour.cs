using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;
using DiscImageStudio.Core;
using DiscImageStudio.Services;
using DiscImageStudio.ViewModels;
using Microsoft.UI.Xaml;

namespace DiscImageStudio.WinUI.Validation;

/// <summary>Runs only with --ui-tour &lt;folder&gt; (CI screenshots for the README): builds a
/// sample CD Extra project in the folder (a generated picture, three generated WAV tracks,
/// Latin CD-TEXT), visits every page and saves a PNG of the window for each. The project is
/// saved too, so the WPF edition's ui-snapshot can render the same content. The theme comes from
/// the folder's settings.json, applied at start-up like a user's saved theme. Uses the isolated
/// smoke settings; never touches a drive.</summary>
internal static class ScreenshotTour
{
    internal static async Task RunAsync(StudioWindow window, string directory)
    {
        var shots = new List<object>();
        try
        {
            Directory.CreateDirectory(directory);
            await WaitAsync(() => window.HomePage is { IsLoaded: true }, "home loads");
            window.AppWindow.MoveAndResize(new Windows.Graphics.RectInt32(0, 0, 1024, 768));
            await Task.Delay(1500);

            string media = Path.Combine(directory, "media");
            Directory.CreateDirectory(media);
            string picture = WriteArtwork(Path.Combine(media, "artwork.png"));
            string[] titles = ["Morning Light", "Blue Hour", "Night Drive"];
            double[][] chords = [[261.63, 329.63, 392.00], [220.00, 277.18, 329.63], [196.00, 246.94, 293.66]];
            string[] tracks = titles.Select((title, i) => WriteTone(Path.Combine(media, $"{i + 1:00} {title}.wav"), chords[i], 20)).ToArray();

            // The project: the real create flow, answered by a dialog model filled in here.
            var request = new ProjectDialogRequest(false, OpticalDiscFamily.CompactDisc, null);
            var dialog = new ProjectDialogViewModel(window.Shell.State, request, new RecentTemplateStore(), Path.Combine(directory, "projects"))
            {
                Name = "示例专辑",
            };
            dialog.ConfirmCommand.Execute(null);
            ProjectDialogResult result = dialog.Result ?? throw new InvalidOperationException("sample project dialog: " + dialog.ErrorMessage);
            var real = window.Shell.ShowProjectDialogAsyncHandler;
            window.Shell.ShowProjectDialogAsyncHandler = _ => Task.FromResult<ProjectDialogResult?>(result);
            try { await window.Shell.Home.NewProjectCommand.ExecuteAsync(null); }
            finally { window.Shell.ShowProjectDialogAsyncHandler = real; }
            await WaitAsync(() => window.Shell.CurrentProject is not null, "the sample project opens");

            window.Shell.SelectWorkspace(Workspace.Design);
            await WaitAsync(() => window.DesignPage is { IsLoaded: true } page && page.Surface.ActualWidth > 0, "design loads");
            await window.Shell.Design.ImportImagesAsync([picture]);
            await WaitAsync(() => window.DesignPage!.Surface.VisibleImageCount == 1, "the picture is on the canvas");
            window.Shell.Design.Music.AddTracks(tracks);
            DiscParametersState state = window.Shell.State;
            state.CdText = new ProjectCdText(true, "Sample Album", "Disc Image Studio");
            state.CdTrackTexts = tracks.Select((path, i) => (path, text: new CdTextTrack(titles[i], "Disc Image Studio")))
                .ToDictionary(item => item.path, item => item.text, StringComparer.OrdinalIgnoreCase);
            window.Shell.Design.SelectedLayer = null;
            await Task.Delay(4000);
            await window.Shell.SaveProjectCommand.ExecuteAsync(null);
            string projectPath = result.SavePath;
            File.WriteAllText(Path.Combine(directory, "project.txt"), projectPath);

            async Task Shot(string name, int settleMs = 2500)
            {
                await Task.Delay(settleMs);
                string path = Path.Combine(directory, name + ".png");
                string method = await CaptureAsync(window, path);
                shots.Add(new { name, method });
            }

            await Shot("design", 1500);
            if (Environment.GetEnvironmentVariable("DIS_PORTABLE_TEST_DIR") is { } share)
            {
                string about = DiscImageStudio.WinUI.Pages.SettingsPage.VersionText;
                if (!about.Contains("10.1.20")) throw new InvalidOperationException(about);
                File.WriteAllText(Path.Combine(directory, "version.txt"), about);
                string copy = Path.Combine(share, "from-winui.discproj");
                File.Copy(projectPath, copy, true);
                byte[] source = File.ReadAllBytes(picture);
                File.Delete(picture);
                if (window.Shell.IsDirty) throw new InvalidOperationException("save is still dirty");
                await window.Shell.OpenProjectFromAsync(Path.Combine(share, "from-wpf.discproj"));
                await WaitAsync(() => window.DesignPage?.Surface.VisibleImageCount == 1, "WPF vector on canvas");
                var layer = window.Shell.Design.Layers.Single();
                if (layer.Image is not System.Windows.Media.DrawingImage || layer.RotationDeg != 27.5)
                    throw new InvalidDataException("WPF SVG or transform lost");
                await Shot("wpf-in-winui");
                await window.Shell.OpenProjectFromAsync(copy);
                await WaitAsync(() => window.DesignPage?.Surface.VisibleImageCount == 1, "PNG restored on canvas");
                if (window.Shell.Design.Layers.Single().OriginalImage is not { } bytes || !bytes.SequenceEqual(source))
                    throw new InvalidDataException("PNG does not match original");
                window.Shell.Design.SelectedLayer = null;
                await Shot("reopened");
                string future = Path.Combine(directory, "future.discproj");
                File.WriteAllText(future, "{\"layers\":[{\"futureProperty\":true}],\"schemaVersion\":7}");
                await window.Shell.OpenProjectFromAsync(future);
                await Task.Delay(800);
                var notice = window.Shell.Toasts.Single(t => t.Message.Contains(future));
                if (!notice.Message.Contains("请升级软件后重试") || notice.Message.Contains("futureProperty"))
                    throw new InvalidOperationException(notice.Message);
                File.WriteAllText(Path.Combine(directory, "future.txt"), notice.Title + "\n" + notice.Message);
                await Shot("future", 100);
                Write(directory, true, null, shots);
                return;
            }
            window.Shell.SelectWorkspace(Workspace.Preview);
            await WaitAsync(() => window.PreviewPage is { IsLoaded: true }, "preview loads");
            await Shot("preview", 8000);
            window.Shell.SelectWorkspace(Workspace.Export);
            await WaitAsync(() => window.ExportPage is { IsLoaded: true }, "export loads");
            await Shot("export");
            window.Shell.SelectWorkspace(Workspace.Burn);
            await WaitAsync(() => window.BurnPage is { IsLoaded: true }, "burn loads");
            await Shot("burn");
            window.Shell.SelectWorkspace(Workspace.Calibration);
            await Shot("calibration");

            window.Shell.SelectWorkspace(Workspace.Export);
            await Task.Delay(800);
            window.OpenCdExtraCommand.Execute(null);
            await WaitAsync(() => Pages.CdExtra.CdExtraCard.Shown is { IsLoaded: true }, "the CD Extra card opens");
            await Shot("cdextra", 3000);
            // The manual's CD Extra walk-through: music and gaps, CD-TEXT, the album lookup, a prepared package.
            Pages.CdExtra.CdExtraCard card = Pages.CdExtra.CdExtraCard.Shown!;
            card.TourAddMusic(tracks);
            await Shot("cdextra-music");
            card.TourWriteCdText();
            await Task.Delay(1500);
            card.TourScroll(430);
            await Shot("cdextra-cdtext");
            Task lookUp = card.TourLookUpAsync();
            await Shot("cdextra-lookup", 3000);
            card.TourCloseLookUp();
            await WaitAsync(() => lookUp.IsCompleted, "the album lookup closes");
            card.TourScroll(0);
            Directory.CreateDirectory(Path.Combine(directory, "packages"));
            await card.TourPrepareAsync(Path.Combine(directory, "packages"));
            await Shot("cdextra-package");
            card.TourScroll(430);
            await Shot("cdextra-package-text", 1500);
            card.TryClose();
            await WaitAsync(() => !window.Modal.IsOpen, "the CD Extra card closes");

            window.Shell.SelectWorkspace(Workspace.Home);
            await WaitAsync(() => window.HomePage is { IsLoaded: true }, "home loads again");
            await Shot("home");

            Task settings = window.OpenSettingsAsync();
            await WaitAsync(() => window.SettingsSurface.IsOpen && !window.SettingsSurface.IsTransitioning, "settings open");
            await Shot("settings");
            window.SettingsPage!.RequestClose();
            await WaitAsync(() => settings.IsCompleted, "settings close");

            Task creating = window.Shell.Home.NewProjectCommand.ExecuteAsync(null);
            await WaitAsync(() => window.Modal.IsOpen, "the project dialog opens");
            await Shot("new-project");
            window.Modal.Close();
            await WaitAsync(() => creating.IsCompleted, "the project dialog closes");

            Write(directory, true, null, shots);
        }
        catch (Exception error)
        {
            Write(directory, false, error.ToString(), shots);
            Program.ExitCode = 1;
        }
        finally
        {
            Application.Current.Exit();
        }
    }

    private static void Write(string directory, bool passed, string? error, List<object> shots)
        => File.WriteAllText(Path.Combine(directory, "tour.json"), JsonSerializer.Serialize(new
        {
            result = passed ? "passed" : "failed",
            version = typeof(ScreenshotTour).Assembly.GetName().Version?.ToString(),
            shots,
            error,
        }, new JsonSerializerOptions { WriteIndented = true }));

    private static async Task WaitAsync(Func<bool> condition, string what)
    {
        for (int i = 0; i < 400 && !condition(); i++) await Task.Delay(50);
        if (!condition()) throw new TimeoutException("timed out: " + what);
    }

    // ---- Sample media ----

    /// <summary>A 1400 px disc-friendly artwork: a dark radial gradient with coloured rings and
    /// the app name, so the screenshots carry no third-party image.</summary>
    private static string WriteArtwork(string path)
    {
        const int size = 1400;
        var visual = new System.Windows.Media.DrawingVisual();
        using (System.Windows.Media.DrawingContext context = visual.RenderOpen())
        {
            var background = new System.Windows.Media.RadialGradientBrush(
                System.Windows.Media.Color.FromRgb(0x2B, 0x5D, 0xA8), System.Windows.Media.Color.FromRgb(0x0B, 0x12, 0x2A));
            context.DrawRectangle(background, null, new System.Windows.Rect(0, 0, size, size));
            var center = new System.Windows.Point(size / 2.0, size / 2.0);
            System.Windows.Media.Color[] colors =
            [
                System.Windows.Media.Color.FromRgb(0xF2, 0xA6, 0x5A), System.Windows.Media.Color.FromRgb(0xEE, 0x6C, 0x8A),
                System.Windows.Media.Color.FromRgb(0x8E, 0x7C, 0xF0), System.Windows.Media.Color.FromRgb(0x4F, 0xC3, 0xD9),
                System.Windows.Media.Color.FromRgb(0x9B, 0xE0, 0x7A),
            ];
            for (int ring = 0; ring < 14; ring++)
            {
                var pen = new System.Windows.Media.Pen(new System.Windows.Media.SolidColorBrush(colors[ring % colors.Length]) { Opacity = 0.85 }, 18 + ring * 2);
                context.DrawEllipse(null, pen, center, 200 + ring * 34, 200 + ring * 34);
            }
            var text = new System.Windows.Media.FormattedText("Disc Image Studio",
                System.Globalization.CultureInfo.InvariantCulture, System.Windows.FlowDirection.LeftToRight,
                new System.Windows.Media.Typeface("Segoe UI Semibold"), 92, System.Windows.Media.Brushes.White, 1.0);
            context.DrawText(text, new System.Windows.Point(center.X - text.Width / 2, center.Y - text.Height / 2));
        }
        var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(size, size, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using FileStream stream = File.Create(path);
        encoder.Save(stream);
        return path;
    }

    /// <summary>A CD-format WAV (44.1 kHz, 16-bit, stereo) holding a soft chord.</summary>
    private static string WriteTone(string path, double[] frequencies, int seconds)
    {
        const int rate = 44100;
        int frames = rate * seconds;
        using var writer = new BinaryWriter(File.Create(path));
        writer.Write("RIFF"u8.ToArray());
        writer.Write(36 + frames * 4);
        writer.Write("WAVEfmt "u8.ToArray());
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)2);
        writer.Write(rate);
        writer.Write(rate * 4);
        writer.Write((short)4);
        writer.Write((short)16);
        writer.Write("data"u8.ToArray());
        writer.Write(frames * 4);
        for (int i = 0; i < frames; i++)
        {
            double t = (double)i / rate;
            double envelope = Math.Min(1, Math.Min(t / 0.5, (seconds - t) / 0.5));
            double value = frequencies.Sum(f => Math.Sin(2 * Math.PI * f * t)) / frequencies.Length * 0.3 * envelope;
            short sample = (short)(value * short.MaxValue);
            writer.Write(sample);
            writer.Write(sample);
        }
        return path;
    }

    // ---- Capture ----

    /// <summary>PrintWindow with PW_RENDERFULLCONTENT (the window's own composed pixels, also
    /// where it extends past a small CI screen), cropped to the visible frame; if that comes
    /// back blank, the XAML content through RenderTargetBitmap.</summary>
    private static async Task<string> CaptureAsync(StudioWindow window, string path)
    {
        IntPtr hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
        System.Windows.Media.Imaging.BitmapSource? image = PrintWindowImage(hwnd);
        string method = "PrintWindow";
        if (image is null || IsBlank(image))
        {
            method = "RenderTargetBitmap";
            var target = new Microsoft.UI.Xaml.Media.Imaging.RenderTargetBitmap();
            await target.RenderAsync(window.Content);
            Windows.Storage.Streams.IBuffer buffer = await target.GetPixelsAsync();
            byte[] pixels = System.Runtime.InteropServices.WindowsRuntime.WindowsRuntimeBufferExtensions.ToArray(buffer);
            image = System.Windows.Media.Imaging.BitmapSource.Create(target.PixelWidth, target.PixelHeight, 96, 96,
                System.Windows.Media.PixelFormats.Pbgra32, null, pixels, target.PixelWidth * 4);
        }
        var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(image));
        using FileStream stream = File.Create(path);
        encoder.Save(stream);
        return method;
    }

    private static System.Windows.Media.Imaging.BitmapSource? PrintWindowImage(IntPtr hwnd)
    {
        if (!GetWindowRect(hwnd, out Rect window)) return null;
        Rect visible = window;
        _ = DwmGetWindowAttribute(hwnd, 9, out visible, Marshal.SizeOf<Rect>());
        int width = window.Right - window.Left, height = window.Bottom - window.Top;
        if (width <= 0 || height <= 0) return null;
        IntPtr screen = GetDC(IntPtr.Zero);
        IntPtr memory = CreateCompatibleDC(screen);
        IntPtr bitmap = CreateCompatibleBitmap(screen, width, height);
        IntPtr old = SelectObject(memory, bitmap);
        try
        {
            if (!PrintWindow(hwnd, memory, 2)) return null;
            SelectObject(memory, old);
            var crop = new System.Windows.Int32Rect(
                Math.Clamp(visible.Left - window.Left, 0, width - 1),
                Math.Clamp(visible.Top - window.Top, 0, height - 1),
                0, 0);
            crop.Width = Math.Clamp(visible.Right - visible.Left, 1, width - crop.X);
            crop.Height = Math.Clamp(visible.Bottom - visible.Top, 1, height - crop.Y);
            System.Windows.Media.Imaging.BitmapSource source = System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(
                bitmap, IntPtr.Zero, crop, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        finally
        {
            DeleteObject(bitmap);
            DeleteDC(memory);
            ReleaseDC(IntPtr.Zero, screen);
        }
    }

    /// <summary>True when almost every sampled pixel is the same colour (a black or empty capture).</summary>
    private static bool IsBlank(System.Windows.Media.Imaging.BitmapSource image)
    {
        var converted = new System.Windows.Media.Imaging.FormatConvertedBitmap(image, System.Windows.Media.PixelFormats.Bgra32, null, 0);
        int stride = converted.PixelWidth * 4;
        var pixels = new byte[stride * converted.PixelHeight];
        converted.CopyPixels(pixels, stride, 0);
        var seen = new HashSet<int>();
        for (int i = 0; i < pixels.Length; i += 4 * 97)
        {
            seen.Add(pixels[i] | pixels[i + 1] << 8 | pixels[i + 2] << 16);
            if (seen.Count > 8) return false;
        }
        return true;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out Rect value, int size);
    [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr hdc);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int width, int height);
    [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr hdc);
}
