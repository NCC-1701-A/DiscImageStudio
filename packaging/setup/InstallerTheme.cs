using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

static class InstallerTheme
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    internal static Stream Resource(string name)
    {
        Stream stream = typeof(InstallerTheme).Assembly.GetManifestResourceStream(name);
        if (stream == null)
            throw new InvalidDataException("安装包缺少文件 " + name);
        return stream;
    }

    internal static void Apply(Window window, Image image, bool? dark = null)
    {
        bool useDark = dark ?? Object.Equals(Registry.GetValue(
            @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "AppsUseLightTheme", 1), 0);
        using (Stream styles = Resource("DiscImageStudio.Installer.Styles"))
            window.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(styles));

        using (Stream asset = Resource("DiscImageStudio.Setup.Icon"))
        {
            var icon = new BitmapImage();
            icon.BeginInit();
            icon.CacheOption = BitmapCacheOption.OnLoad;
            icon.StreamSource = asset;
            icon.EndInit();
            window.Icon = icon;
            image.Source = icon;
        }

        var versionText = window.FindName("VersionText") as TextBlock;
        if (versionText != null)
            versionText.Text = "版本 " + typeof(InstallerTheme).Assembly.GetName().Version.ToString(3) + " · Windows x64";

        window.MaxHeight = SystemParameters.WorkArea.Height;
        window.SourceInitialized += delegate
        {
            IntPtr handle = new WindowInteropHelper(window).Handle;
            int squareCorners = 1;
            DwmSetWindowAttribute(handle, 33, ref squareCorners, sizeof(int));
            if (!SystemParameters.HighContrast)
            {
                int enabled = useDark ? 1 : 0;
                DwmSetWindowAttribute(handle, 20, ref enabled, sizeof(int));
            }
        };

        if (SystemParameters.HighContrast)
        {
            window.Resources["Page"] = SystemColors.WindowBrush;
            window.Resources["Surface"] = SystemColors.WindowBrush;
            window.Resources["Text"] = SystemColors.WindowTextBrush;
            window.Resources["Secondary"] = SystemColors.WindowTextBrush;
            window.Resources["Line"] = SystemColors.WindowTextBrush;
            window.Resources["Accent"] = SystemColors.HighlightBrush;
            window.Resources["AccentText"] = SystemColors.HighlightTextBrush;
            window.Resources["Danger"] = SystemColors.HighlightBrush;
            window.Resources["DangerText"] = SystemColors.HighlightTextBrush;
            window.Resources["Focus"] = SystemColors.WindowTextBrush;
            return;
        }

        SetColor(window, "Page", useDark ? "#1F1F1F" : "#FFFFFF");
        SetColor(window, "Surface", useDark ? "#2B2B2B" : "#F3F3F3");
        SetColor(window, "Text", useDark ? "#FFFFFF" : "#1B1B1B");
        SetColor(window, "Secondary", useDark ? "#D2D2D2" : "#505050");
        SetColor(window, "Line", useDark ? "#414141" : "#DADADA");
        SetColor(window, "Accent", useDark ? "#0078D4" : "#0078D4");
        SetColor(window, "AccentText", useDark ? "#FFFFFF" : "#FFFFFF");
        SetColor(window, "Danger", useDark ? "#C42B1C" : "#C42B1C");
        SetColor(window, "DangerText", useDark ? "#FFFFFF" : "#FFFFFF");
        SetColor(window, "Focus", useDark ? "#FFFFFF" : "#161616");

    }

    private static void SetColor(Window window, string key, string value)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(value));
        brush.Freeze();
        window.Resources[key] = brush;
    }
}
