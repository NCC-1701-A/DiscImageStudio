using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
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
            throw new InvalidDataException(Lang.T("安装包缺少文件 ", "The installer is missing the file ") + name);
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
            versionText.Text = Lang.T("版本 ", "Version ") + typeof(InstallerTheme).Assembly.GetName().Version.ToString(3) + " · Windows x64";

        window.MaxHeight = SystemParameters.WorkArea.Height;
        Snapshot(window);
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

    /// <summary>Test hook: with DISCIMAGESTUDIO_SETUP_SNAPSHOT set to a PNG path, the window is
    /// saved to that file once it has rendered and the program exits without doing anything.</summary>
    private static void Snapshot(Window window)
    {
        string path = Environment.GetEnvironmentVariable("DISCIMAGESTUDIO_SETUP_SNAPSHOT");
        if (String.IsNullOrWhiteSpace(path))
            return;
        window.ContentRendered += delegate
        {
            var content = (FrameworkElement)window.Content;
            int width = Math.Max(1, (int)Math.Ceiling(content.ActualWidth));
            int height = Math.Max(1, (int)Math.Ceiling(content.ActualHeight));
            var visual = new DrawingVisual();
            using (DrawingContext context = visual.RenderOpen())
            {
                var area = new Rect(0, 0, width, height);
                context.DrawRectangle((Brush)window.TryFindResource("Page") ?? Brushes.White, null, area);
                context.DrawRectangle(new VisualBrush(content) { Stretch = Stretch.None }, null, area);
            }
            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (FileStream file = File.Create(path))
                encoder.Save(file);
            Environment.Exit(0);
        };
    }

    private static void SetColor(Window window, string key, string value)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(value));
        brush.Freeze();
        window.Resources[key] = brush;
    }
}

/// <summary>The setup and uninstall windows exist in Chinese and English: Chinese when the
/// user's preferred Windows display language is Simplified or Traditional Chinese, English
/// otherwise. DISCIMAGESTUDIO_SYSTEM_LANGUAGE (a value starting with "zh", or anything else)
/// overrides the detection for tests.</summary>
static class Lang
{
    [DllImport("kernel32.dll")]
    private static extern ushort GetUserDefaultUILanguage();

    internal static readonly bool IsChinese = Detect();

    private static bool Detect()
    {
        string forced = Environment.GetEnvironmentVariable("DISCIMAGESTUDIO_SYSTEM_LANGUAGE");
        if (!String.IsNullOrWhiteSpace(forced))
            return forced.Trim().StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        // Primary language 0x04 is Chinese, Simplified and Traditional alike.
        try { return (GetUserDefaultUILanguage() & 0x3FF) == 0x04; }
        catch (Exception) { return System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh"; }
    }

    internal static string T(string chinese, string english)
    {
        return IsChinese ? chinese : english;
    }

    /// <summary>Loads a window layout, with the Chinese attribute texts replaced by their
    /// English counterparts on a non-Chinese system.</summary>
    internal static object LoadXaml(Stream layout)
    {
        string text;
        using (var reader = new StreamReader(layout, System.Text.Encoding.UTF8))
            text = reader.ReadToEnd();
        if (!IsChinese)
            text = Regex.Replace(text, "=\"([^\"]*[\u4e00-\u9fff][^\"]*)\"", match => "=\"" + Phrases(match.Groups[1].Value, Layout) + "\"");
        return XamlReader.Parse(text);
    }

    /// <summary>Text produced by the scanner and deleter backend (categories, notes, the
    /// kept list, the deletion log), which is a prebuilt assembly with Chinese text.</summary>
    internal static string Backend(string text)
    {
        return IsChinese || String.IsNullOrEmpty(text) ? text : Phrases(text, Scanner);
    }

    private static string Phrases(string text, string[,] table)
    {
        // Whole text first, then the longest phrases, so a short phrase cannot split a long one.
        for (int i = 0; i < table.GetLength(0); i++)
            if (text == table[i, 0])
                return table[i, 1];
        foreach (int i in Enumerable.Range(0, table.GetLength(0)).OrderByDescending(index => table[index, 0].Length))
            text = text.Replace(table[i, 0], table[i, 1]);
        return text;
    }

    private static readonly string[,] Layout =
    {
        { "Disc Image Studio (WinUI) 安装程序", "Disc Image Studio (WinUI) Setup" },
        { "Disc Image Studio 安装程序", "Disc Image Studio Setup" },
        { "安装 Disc Image Studio (WinUI)", "Install Disc Image Studio (WinUI)" },
        { "安装 Disc Image Studio", "Install Disc Image Studio" },
        { "点击选择安装文件夹", "Click to choose the installation folder" },
        { "安装位置", "Install location" },
        { "此版本已安装，安装位置不能更改。如需换位置，请先卸载再重新安装。", "This version is already installed, so its location cannot be changed. To move it, uninstall it first and install again." },
        { "更改…", "Change…" },
        { "更改安装位置", "Change the install location" },
        { "选择安装文件夹；选择磁盘根目录（如 D:\\）时，将在其中新建“Disc Image Studio”文件夹", "Choose the installation folder; if you pick the root of a drive (such as D:\\), a \u201CDisc Image Studio\u201D folder is created in it" },
        { "选择安装文件夹；选择磁盘根目录（如 D:\\）时，将在其中新建“Disc Image Studio (WinUI)”文件夹", "Choose the installation folder; if you pick the root of a drive (such as D:\\), a \u201CDisc Image Studio (WinUI)\u201D folder is created in it" },
        { "创建桌面快捷方式", "Create a desktop shortcut" },
        { "在此电脑的所有用户桌面上添加入口", "Adds an entry to the desktop of every user of this computer" },
        { "取消", "Cancel" },
        { "安装", "Install" },
        { "Disc Image Studio (WinUI) 卸载程序", "Disc Image Studio (WinUI) Uninstaller" },
        { "Disc Image Studio 卸载程序", "Disc Image Studio Uninstaller" },
        { "保留我的数据", "Keep my data" },
        { "卸载应用，保留工程、设置和其他应用数据。", "Uninstalls the app and keeps your projects, settings and other app data." },
        { "删除全部数据", "Delete all data" },
        { "按类别检查将要删除的工程、缓存（含设计页音乐转换缓存）和刻录输出，再确认卸载。", "Review the projects, caches (including the design-page music conversion cache) and burn output to delete, category by category, then confirm the uninstall." },
        { "全选", "Select all" },
        { "取消全选", "Select none" },
        { "添加工程目录", "Add a project folder" },
        { "添加刻录包", "Add a package" },
        { "保留项", "Kept items" },
        { "待删除文件（按类别）", "Files to delete (by category)" },
        { "展开或收起文件列表", "Expand or collapse the file list" },
        { "展开文件列表", "Expand the file list" },
        { "我确认永久删除勾选的文件", "I confirm that the ticked files are deleted permanently" },
        { "上一步", "Back" },
        { "卸载", "Uninstall" },
    };

    private static readonly string[,] Scanner =
    {
        { "工程文件 (.discproj)", "Project files (.discproj)" },
        { "工程文件", "Project files" },
        { "工程临时文件", "Temporary project files" },
        { "工程引用的原始文件", "Original files referenced by projects" },
        { "工程引用的数据文件夹（共享文件夹，保留）", "Data folder referenced by a project (shared folder, kept)" },
        { "软件生成的镜像", "Images generated by the app" },
        { "镜像附属文件", "Files belonging to images" },
        { "CD Extra 刻录包", "CD Extra packages" },
        { "标定记录（工程引用）", "Calibration records (referenced by projects)" },
        { "标定记录格式无法确认", "The calibration record format could not be confirmed" },
        { "标定记录", "Calibration records" },
        { "设计页音乐转换缓存（.wav）", "Design-page music conversion cache (.wav)" },
        { "DeepL 密钥（11.1.0 遗留）", "DeepL key (left by 11.1.0)" },
        { "设置", "Settings" },
        { "自定义预设", "Custom presets" },
        { "最近工程与记录", "Recent projects and records" },
        { "日志", "Logs" },
        { "更新下载缓存", "Update download cache" },
        { "自定义缓存目录", "Custom cache folder" },
        { "缓存", "Cache" },
        { "应用数据（链接，仅删除链接本身）", "App data (a link; only the link itself is deleted)" },
        { "应用数据（其他）", "App data (other)" },
        { "应用数据", "App data" },
        { "其他", "Other" },
        { "不会进入或删除链接目标", "The link target is neither entered nor deleted" },
        { "（自定义缓存目录本身及其中非本软件文件保留）", "(the custom cache folder itself and files in it that are not this app's are kept)" },
        { "无法确认为 Disc Image Studio 工程", "Could not be confirmed as a Disc Image Studio project" },
        { "同时被引用为原始素材", "Also referenced as original material" },
        { "无法确认由本软件生成（内容签名不符）", "Could not be confirmed as generated by this app (the content signature does not match)" },
        { "无法确认为本软件生成的 CD Extra 刻录包（清单或图案校验不符）", "Could not be confirmed as a CD Extra package made by this app (the manifest or picture check does not match)" },
        { "几何 sidecar", "Geometry sidecar" },
        { "ISO9660（系统标识 DVDIMAGE）", "ISO9660 (system identifier DVDIMAGE)" },
        { "UDF（实现标识 *DiscImageStudio）", "UDF (implementation identifier *DiscImageStudio)" },
        { "CD 音轨 WAV（44.1 kHz/16 bit/立体声）", "CD audio WAV (44.1 kHz/16 bit/stereo)" },
        { "CD RAW 音轨（2352 字节扇区）", "CD RAW audio track (2352-byte sectors)" },
        { "· 其他应用的数据，以及你自定义目录中不属于本软件的文件", "· Other apps' data, and files in your custom folders that are not this app's" },
        { "已不是链接，跳过: ", "No longer a link, skipped: " },
        { "已删除链接: ", "Link deleted: " },
        { "已不存在: ", "No longer exists: " },
        { "已删除: ", "Deleted: " },
        { "删除失败: ", "Could not delete: " },
        { "保留（目录非空，含未列入清单的文件）: ", "Kept (the folder is not empty and holds files that are not on the list): " },
        { "已移除空目录: ", "Empty folder removed: " },
        { "无法移除目录: ", "Could not remove the folder: " },
        { "无法保留: ", "Could not keep: " },
    };
}
