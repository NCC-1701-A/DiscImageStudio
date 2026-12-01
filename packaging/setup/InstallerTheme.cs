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

/// <summary>The setup and uninstall windows follow the user's preferred Windows display
/// language, in the application's seven languages: Simplified Chinese, Traditional Chinese,
/// English, Japanese, Turkish, Spanish and Czech; any other language shows English. The text is
/// written in the code as a Chinese/English pair and <see cref="More"/> holds the other five.
/// DISCIMAGESTUDIO_SYSTEM_LANGUAGE (a culture name such as ja-JP) overrides the detection for tests.</summary>
static class Lang
{
    [DllImport("kernel32.dll")]
    private static extern ushort GetUserDefaultUILanguage();

    // The order of the columns in More.
    private static readonly string[] Others = { "zh-TW", "ja", "tr", "es", "cs" };

    internal static readonly string Language = Detect();

    /// <summary>The text is shown as written in the layout and by the scanner (Simplified Chinese).</summary>
    internal static readonly bool IsChinese = Language == "zh-CN";

    private static string Detect()
    {
        string name;
        string forced = Environment.GetEnvironmentVariable("DISCIMAGESTUDIO_SYSTEM_LANGUAGE");
        if (!String.IsNullOrWhiteSpace(forced))
            name = forced.Trim();
        else
        {
            try { name = new System.Globalization.CultureInfo(GetUserDefaultUILanguage()).Name; }
            catch (Exception) { name = System.Globalization.CultureInfo.CurrentUICulture.Name; }
        }
        name = name.ToLowerInvariant();
        if (name.StartsWith("zh"))
        {
            // The same split the application makes: Taiwan, Hong Kong, Macao and zh-Hant are Traditional.
            bool traditional = name == "zh-tw" || name == "zh-hk" || name == "zh-mo" || name == "zh-cht"
                || name == "zh-hant" || name.StartsWith("zh-hant-");
            return traditional ? "zh-TW" : "zh-CN";
        }
        foreach (string other in Others)
            if (name == other || name.StartsWith(other + "-"))
                return other;
        return "en";
    }

    internal static string T(string chinese, string english)
    {
        if (Language == "zh-CN")
            return chinese;
        string[] row;
        int column = Array.IndexOf(Others, Language);
        if (column >= 0 && More.TryGetValue(chinese, out row) && !String.IsNullOrWhiteSpace(row[column]))
            return row[column];
        return english;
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
                return T(table[i, 0], table[i, 1]);
        foreach (int i in Enumerable.Range(0, table.GetLength(0)).OrderByDescending(index => table[index, 0].Length))
            text = text.Replace(table[i, 0], T(table[i, 0], table[i, 1]));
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

    // Chinese text -> Traditional Chinese, Japanese, Turkish, Spanish, Czech. Generated from the
    // translation tables; an empty entry falls back to English.
    private static readonly Dictionary<string, string[]> More = new Dictionary<string, string[]>
    {
        // <translations>
        { "请选择安装位置。", new[] { "請選擇安裝位置。", "インストール先を選択してください。", "Kurulum konumunu seçin.", "Elige la ubicación de instalación.", "Vyberte umístění instalace." } },
        { "不能安装到网络位置，请选择本机磁盘上的文件夹。", new[] { "不能安裝到網路位置，請選擇本機磁碟上的資料夾。", "ネットワーク上の場所にはインストールできません。このコンピューターのディスク上のフォルダーを選択してください。", "Ağ konumuna kurulamaz; yerel diskte bir klasör seçin.", "No se puede instalar en una ubicación de red; elige una carpeta de un disco local.", "Do síťového umístění nelze instalovat; vyberte složku na místním disku." } },
        { "这个路径无效：", new[] { "這個路徑無效：", "このパスは無効です：", "Bu yol geçerli değil: ", "Esta ruta no es válida: ", "Tato cesta není platná: " } },
        { "请选择本机磁盘上的文件夹。", new[] { "請選擇本機磁碟上的資料夾。", "このコンピューターのディスク上のフォルダーを選択してください。", "Yerel diskte bir klasör seçin.", "Elige una carpeta de un disco local.", "Vyberte složku na místním disku." } },
        { "不能安装到光驱，请选择硬盘上的文件夹。", new[] { "不能安裝到光碟機，請選擇硬碟上的資料夾。", "光学ドライブにはインストールできません。ハード ディスク上のフォルダーを選択してください。", "Optik sürücüye kurulamaz; sabit diskte bir klasör seçin.", "No se puede instalar en una unidad óptica; elige una carpeta de un disco duro.", "Do optické mechaniky nelze instalovat; vyberte složku na pevném disku." } },
        { "不能安装到网络驱动器，请选择本机磁盘上的文件夹。", new[] { "不能安裝到網路磁碟機，請選擇本機磁碟上的資料夾。", "ネットワーク ドライブにはインストールできません。このコンピューターのディスク上のフォルダーを選択してください。", "Ağ sürücüsüne kurulamaz; yerel diskte bir klasör seçin.", "No se puede instalar en una unidad de red; elige una carpeta de un disco local.", "Na síťovou jednotku nelze instalovat; vyberte složku na místním disku." } },
        { "磁盘 ", new[] { "磁碟機 ", "ドライブ ", "Sürücü ", "La unidad ", "Jednotka " } },
        { " 未就绪。", new[] { " 尚未就緒。", " の準備ができていません。", " hazır değil.", " no está lista.", " není připravena." } },
        { "正在应用安装选项。Windows 可能会请求管理员权限。", new[] { "正在套用安裝選項。Windows 可能會要求系統管理員權限。", "インストール オプションを適用しています。Windows が管理者権限を要求する場合があります。", "Kurulum seçenekleri uygulanıyor. Windows yönetici izni isteyebilir.", "Aplicando las opciones de instalación. Puede que Windows solicite permisos de administrador.", "Používají se volby instalace. Windows může požádat o oprávnění správce." } },
        { "更改安装选项", new[] { "變更安裝選項", "インストール オプションの変更", "Kurulum seçeneklerini değiştir", "Cambiar las opciones de instalación", "Změnit volby instalace" } },
        { "应用", new[] { "套用", "適用", "Uygula", "Aplicar", "Použít" } },
        { "选择安装位置", new[] { "選擇安裝位置", "インストール先の選択", "Kurulum klasörünü seçin", "Elegir la ubicación de instalación", "Vyberte instalační složku" } },
        { "无法打开文件夹选择窗口：", new[] { "無法開啟資料夾選擇視窗：", "フォルダー選択ウィンドウを開けません：", "Klasör seçici açılamadı: ", "No se pudo abrir la ventana de selección de carpeta: ", "Okno pro výběr složky se nepodařilo otevřít: " } },
        { "所选位置是磁盘根目录，将新建文件夹并安装到 ", new[] { "所選位置是磁碟根目錄，將建立資料夾並安裝到 ", "選択した場所はドライブのルートのため、新しいフォルダーを作成します。インストール先： ", "Seçilen konum bir sürücünün kök dizini; yeni bir klasör oluşturulacak ve uygulama şuraya kurulacak: ", "La ubicación elegida es la raíz de una unidad; se creará una carpeta nueva y la aplicación se instalará en ", "Vybrané umístění je kořenová složka jednotky; vytvoří se nová složka a aplikace se nainstaluje do " } },
        { "。", new[] { "。", "。", ".", ".", "." } },
        { "将安装到 ", new[] { "將安裝到 ", "インストール先： ", "Kurulacak konum: ", "Se instalará en ", "Nainstaluje se do " } },
        { "正在准备安装。Windows 可能会请求管理员权限。", new[] { "正在準備安裝。Windows 可能會要求系統管理員權限。", "インストールを準備しています。Windows が管理者権限を要求する場合があります。", "Kuruluma hazırlanılıyor. Windows yönetici izni isteyebilir.", "Preparando la instalación. Puede que Windows solicite permisos de administrador.", "Příprava instalace. Windows může požádat o oprávnění správce." } },
        { "安装选项已更新", new[] { "安裝選項已更新", "インストール オプションを更新しました", "Kurulum seçenekleri güncellendi", "Opciones de instalación actualizadas", "Volby instalace byly aktualizovány" } },
        { "安装完成", new[] { "安裝完成", "インストール完了", "Kurulum tamamlandı", "Instalación completada", "Instalace dokončena" } },
        { "可以从桌面或「开始」菜单打开应用。", new[] { "可以從桌面或「開始」功能表開啟應用程式。", "デスクトップまたは [スタート] メニューからアプリを開けます。", "Uygulamayı masaüstünden veya Başlat menüsünden açabilirsiniz.", "Puedes abrir la aplicación desde el escritorio o el menú Inicio.", "Aplikaci můžete spustit z plochy nebo z nabídky Start." } },
        { "可以从「开始」菜单打开应用。", new[] { "可以從「開始」功能表開啟應用程式。", "[スタート] メニューからアプリを開けます。", "Uygulamayı Başlat menüsünden açabilirsiniz.", "Puedes abrir la aplicación desde el menú Inicio.", "Aplikaci můžete spustit z nabídky Start." } },
        { "请重新启动 Windows 以完成安装。", new[] { "請重新啟動 Windows 以完成安裝。", "インストールを完了するには Windows を再起動してください。", "Kurulumu tamamlamak için Windows'u yeniden başlatın.", "Reinicia Windows para completar la instalación.", "Instalaci dokončíte restartováním Windows." } },
        { "完成", new[] { "完成", "完了", "Bitir", "Finalizar", "Dokončit" } },
        { "安装已取消。", new[] { "安裝已取消。", "インストールをキャンセルしました。", "Kurulum iptal edildi.", "Instalación cancelada.", "Instalace byla zrušena." } },
        { "Windows 正在进行另一项安装，请稍后重试。", new[] { "Windows 正在進行另一項安裝，請稍後重試。", "Windows が別のインストールを実行中です。しばらくしてからもう一度お試しください。", "Windows başka bir kurulum yürütüyor; daha sonra yeniden deneyin.", "Windows está realizando otra instalación; inténtalo de nuevo más tarde.", "Windows právě provádí jinou instalaci; zkuste to později." } },
        { "安装未完成，Windows Installer 返回错误 ", new[] { "安裝未完成，Windows Installer 傳回錯誤 ", "インストールは完了しませんでした。Windows Installer がエラーを返しました： ", "Kurulum tamamlanmadı; Windows Installer şu hatayı döndürdü: ", "La instalación no se completó; Windows Installer devolvió el error ", "Instalace se nedokončila; Windows Installer vrátil chybu " } },
        { "已取消管理员权限请求，可以重新点击安装。", new[] { "已取消系統管理員權限要求，可以重新點選安裝。", "管理者権限の要求がキャンセルされました。もう一度 [インストール] をクリックできます。", "Yönetici izni isteği iptal edildi; Kur'a yeniden tıklayabilirsiniz.", "Se canceló la solicitud de permisos de administrador; puedes volver a hacer clic en Instalar.", "Žádost o oprávnění správce byla zrušena; můžete znovu kliknout na Instalovat." } },
        { "安装日志  ", new[] { "安裝記錄檔  ", "インストール ログ  ", "Kurulum günlüğü  ", "Registro de instalación  ", "Protokol instalace  " } },
        { "选择文件夹", new[] { "選擇資料夾", "フォルダーの選択", "Klasör seç", "Seleccionar carpeta", "Vybrat složku" } },
        { "Disc Image Studio 卸载程序", new[] { "Disc Image Studio 解除安裝程式", "Disc Image Studio アンインストーラー", "Disc Image Studio Kaldırıcı", "Desinstalador de Disc Image Studio", "Odinstalační program Disc Image Studio" } },
        { "选择包含 Disc Image Studio 工程的目录", new[] { "選擇包含 Disc Image Studio 專案的資料夾", "Disc Image Studio プロジェクトを含むフォルダーを選択", "Disc Image Studio projelerini içeren bir klasör seçin", "Elige una carpeta que contenga proyectos de Disc Image Studio", "Vyberte složku s projekty Disc Image Studio" } },
        { "选择 CD Extra 刻录包目录", new[] { "選擇 CD Extra 燒錄包資料夾", "CD Extra 書き込みパッケージのフォルダーを選択", "Bir CD Extra paket klasörü seçin", "Elige una carpeta de paquetes de grabación CD Extra", "Vyberte složku s balíčkem CD Extra" } },
        { "清理 Disc Image Studio 数据", new[] { "清理 Disc Image Studio 資料", "Disc Image Studio のデータをクリーンアップ", "Disc Image Studio verilerini temizle", "Limpiar los datos de Disc Image Studio", "Vyčistit data Disc Image Studio" } },
        { "卸载 Disc Image Studio", new[] { "解除安裝 Disc Image Studio", "Disc Image Studio のアンインストール", "Disc Image Studio'yu kaldır", "Desinstalar Disc Image Studio", "Odinstalovat Disc Image Studio" } },
        { "未找到已安装的 Disc Image Studio。仍可查看此用户的数据清单。", new[] { "找不到已安裝的 Disc Image Studio。仍可查看此使用者的資料清單。", "インストールされている Disc Image Studio が見つかりません。このユーザーのデータ一覧は引き続き確認できます。", "Kurulu bir Disc Image Studio bulunamadı. Yine de bu kullanıcının verilerini gözden geçirebilirsiniz.", "No se encontró ninguna instalación de Disc Image Studio. Aun así puedes revisar la lista de datos de este usuario.", "Nainstalovaná aplikace Disc Image Studio nebyla nalezena. Data tohoto uživatele si přesto můžete prohlédnout." } },
        { "Disc Image Studio 正在运行。请先保存工作并关闭应用，然后重试。", new[] { "Disc Image Studio 正在執行。請先儲存工作並關閉應用程式，然後重試。", "Disc Image Studio が実行中です。作業内容を保存してアプリを閉じてから、もう一度お試しください。", "Disc Image Studio çalışıyor. Çalışmanızı kaydedip uygulamayı kapatın ve yeniden deneyin.", "Disc Image Studio se está ejecutando. Guarda tu trabajo, cierra la aplicación y vuelve a intentarlo.", "Aplikace Disc Image Studio je spuštěná. Uložte práci, zavřete aplikaci a zkuste to znovu." } },
        { "正在查找此用户的工程、应用数据和刻录输出。", new[] { "正在尋找此使用者的專案、應用程式資料和燒錄輸出。", "このユーザーのプロジェクト、アプリ データ、書き込み出力を検索しています。", "Bu kullanıcının projeleri, uygulama verileri ve yazma çıktıları aranıyor.", "Buscando los proyectos, los datos de la aplicación y los archivos de grabación generados de este usuario.", "Hledají se projekty, data aplikace a výstupy vypalování tohoto uživatele." } },
        { "检查将要删除的文件", new[] { "檢查將要刪除的檔案", "削除するファイルの確認", "Silinecek dosyaları gözden geçirin", "Revisa los archivos que se van a eliminar", "Zkontrolujte soubory ke smazání" } },
        { "清单中没有单独列出的保留项。", new[] { "清單中沒有單獨列出的保留項目。", "一覧には、個別に表示される保持項目はありません。", "Korunan öğe olarak listelenen bir şey yok.", "La lista no incluye elementos conservados indicados por separado.", "V seznamu nejsou žádné zvlášť uvedené ponechané položky." } },
        { "正在卸载。Windows 可能会请求管理员权限。", new[] { "正在解除安裝。Windows 可能會要求系統管理員權限。", "アンインストールしています。Windows が管理者権限を要求する場合があります。", "Kaldırılıyor. Windows yönetici izni isteyebilir.", "Desinstalando. Puede que Windows solicite permisos de administrador.", "Probíhá odinstalace. Windows může požádat o oprávnění správce." } },
        { "删除已勾选的数据", new[] { "刪除已勾選的資料", "チェックしたデータを削除", "İşaretli verileri sil", "Eliminar los datos marcados", "Smazat zaškrtnutá data" } },
        { "保留数据", new[] { "保留資料", "データを保持", "Verileri koru", "Conservar los datos", "Ponechat data" } },
        { "Windows Installer 返回代码 ", new[] { "Windows Installer 傳回代碼 ", "Windows Installer の戻りコード： ", "Windows Installer şu kodu döndürdü: ", "Windows Installer devolvió el código ", "Windows Installer vrátil kód " } },
        { "。详细日志  ", new[] { "。詳細記錄檔  ", "。詳細ログ  ", ". Ayrıntılı günlük  ", ". Registro detallado  ", ". Podrobný protokol  " } },
        { "已取消卸载。", new[] { "已取消解除安裝。", "アンインストールをキャンセルしました。", "Kaldırma iptal edildi.", "Desinstalación cancelada.", "Odinstalace byla zrušena." } },
        { "Windows Installer 返回错误 ", new[] { "Windows Installer 傳回錯誤 ", "Windows Installer がエラーを返しました： ", "Windows Installer şu hatayı döndürdü: ", "Windows Installer devolvió el error ", "Windows Installer vrátil chybu " } },
        { "，已保留数据。", new[] { "，已保留資料。", "。データは保持されています。", "; verileriniz korundu.", "; tus datos se han conservado.", "; vaše data zůstala zachována." } },
        { "卸载完成。你的数据已保留。", new[] { "解除安裝完成。你的資料已保留。", "アンインストールが完了しました。データは保持されています。", "Kaldırma tamamlandı. Verileriniz korundu.", "Desinstalación completada. Tus datos se han conservado.", "Odinstalace dokončena. Vaše data zůstala zachována." } },
        { "检测到 Disc Image Studio 正在运行。请关闭应用后重试清理。", new[] { "偵測到 Disc Image Studio 正在執行。請關閉應用程式後重試清理。", "Disc Image Studio が実行中です。アプリを閉じてから、もう一度クリーンアップをお試しください。", "Disc Image Studio çalışıyor. Uygulamayı kapatıp temizlemeyi yeniden deneyin.", "Disc Image Studio se está ejecutando. Cierra la aplicación y vuelve a intentar la limpieza.", "Aplikace Disc Image Studio je spuštěná. Zavřete ji a zkuste čištění znovu." } },
        { "正在删除已确认的文件。", new[] { "正在刪除已確認的檔案。", "確認済みのファイルを削除しています。", "Onaylanan dosyalar siliniyor.", "Eliminando los archivos confirmados.", "Mažou se potvrzené soubory." } },
        { "已处理 ", new[] { "已處理 ", "処理済み： ", "İşlendi: ", "Se han procesado ", "Zpracováno " } },
        { " 个文件。", new[] { " 個檔案。", " 個のファイル。", " dosya.", " archivos.", " souborů." } },
        { "已删除 {0} 个文件，释放 {1}。", new[] { "已刪除 {0} 個檔案，釋放 {1}。", "{0} 個のファイルを削除し、{1} を解放しました。", "{0} dosya silindi, {1} boşaltıldı.", "Se eliminaron {0} archivos y se liberaron {1}.", "Smazáno souborů: {0}, uvolněno {1}." } },
        { " 有 ", new[] { " 有 ", " うち ", " Ayrıca ", " No se pudieron eliminar ", " Smazat se nepodařilo " } },
        { " 个文件删除失败。", new[] { " 個檔案刪除失敗。", " 個のファイルを削除できませんでした。", " dosya silinemedi.", " archivos.", " souborů." } },
        { " 请重新启动 Windows 以完成卸载。", new[] { " 請重新啟動 Windows 以完成解除安裝。", " アンインストールを完了するには Windows を再起動してください。", " Kaldırmayı tamamlamak için Windows'u yeniden başlatın.", " Reinicia Windows para completar la desinstalación.", " Odinstalaci dokončíte restartováním Windows." } },
        { "卸载完成", new[] { "解除安裝完成", "アンインストール完了", "Kaldırma tamamlandı", "Desinstalación completada", "Odinstalace dokončena" } },
        { "数据清理完成", new[] { "資料清理完成", "データのクリーンアップ完了", "Veri temizliği tamamlandı", "Limpieza de datos completada", "Čištění dat dokončeno" } },
        { "已取消管理员权限请求，可以重新点击卸载。", new[] { "已取消系統管理員權限要求，可以重新點選解除安裝。", "管理者権限の要求がキャンセルされました。もう一度 [アンインストール] をクリックできます。", "Yönetici izni isteği iptal edildi; Kaldır'a yeniden tıklayabilirsiniz.", "Se canceló la solicitud de permisos de administrador; puedes volver a hacer clic en Desinstalar.", "Žádost o oprávnění správce byla zrušena; můžete znovu kliknout na Odinstalovat." } },
        { "卸载日志  ", new[] { "解除安裝記錄檔  ", "アンインストール ログ  ", "Kaldırma günlüğü  ", "Registro de desinstalación  ", "Protokol odinstalace  " } },
        { "{0} 类，已勾选 {1} / {2} 个文件 · 预计释放 {3}", new[] { "{0} 類，已勾選 {1} / {2} 個檔案 · 預計釋放 {3}", "{0} カテゴリ、{1} / {2} 個のファイルをチェック済み · 解放見込み {3}", "{0} kategori, {1} / {2} dosya işaretli · yaklaşık {3} boşaltılacak", "{0} categorías, {1} / {2} archivos marcados · se liberarán aprox. {3}", "Kategorií: {0}, zaškrtnuto souborů: {1} / {2} · uvolní se asi {3}" } },
        { "删除文件", new[] { "刪除檔案", "ファイルを削除", "Dosyaları sil", "Eliminar archivos", "Smazat soubory" } },
        { "卸载并删除", new[] { "解除安裝並刪除", "アンインストールして削除", "Kaldır ve sil", "Desinstalar y eliminar", "Odinstalovat a smazat" } },
        { "卸载", new[] { "解除安裝", "アンインストール", "Kaldır", "Desinstalar", "Odinstalovat" } },
        { "查看文件清单", new[] { "查看檔案清單", "ファイル一覧を表示", "Dosya listesini gözden geçir", "Ver la lista de archivos", "Zobrazit seznam souborů" } },
        { "无法识别安装记录。", new[] { "無法識別安裝記錄。", "インストール記録を認識できません。", "Kurulum kaydı okunamadı.", "No se pudo reconocer el registro de instalación.", "Záznam o instalaci se nepodařilo rozpoznat." } },
        { "已选 {0} / {1} 个文件  ·  {2} / {3}", new[] { "已選 {0} / {1} 個檔案  ·  {2} / {3}", "{0} / {1} 個のファイルを選択中  ·  {2} / {3}", "{0} / {1} dosya seçildi  ·  {2} / {3}", "{0} / {1} archivos seleccionados  ·  {2} / {3}", "Vybráno souborů: {0} / {1}  ·  {2} / {3}" } },
        { "安装包缺少文件 ", new[] { "安裝包缺少檔案 ", "インストール パッケージにファイルがありません： ", "Kurulum paketinde şu dosya eksik: ", "Al instalador le falta el archivo ", "V instalačním balíčku chybí soubor " } },
        { "版本 ", new[] { "版本 ", "バージョン ", "Sürüm ", "Versión ", "Verze " } },
        { "Disc Image Studio (WinUI) 卸载程序", new[] { "Disc Image Studio (WinUI) 解除安裝程式", "Disc Image Studio (WinUI) アンインストーラー", "Disc Image Studio (WinUI) Kaldırıcı", "Desinstalador de Disc Image Studio (WinUI)", "Odinstalační program Disc Image Studio (WinUI)" } },
        { "卸载 Disc Image Studio (WinUI)", new[] { "解除安裝 Disc Image Studio (WinUI)", "Disc Image Studio (WinUI) のアンインストール", "Disc Image Studio (WinUI) uygulamasını kaldır", "Desinstalar Disc Image Studio (WinUI)", "Odinstalovat Disc Image Studio (WinUI)" } },
        { "未找到已安装的 Disc Image Studio (WinUI)。仍可查看此用户的数据清单。", new[] { "找不到已安裝的 Disc Image Studio (WinUI)。仍可查看此使用者的資料清單。", "インストールされている Disc Image Studio (WinUI) が見つかりません。このユーザーのデータ一覧は引き続き確認できます。", "Kurulu bir Disc Image Studio (WinUI) bulunamadı. Yine de bu kullanıcının verilerini gözden geçirebilirsiniz.", "No se encontró ninguna instalación de Disc Image Studio (WinUI). Aun así puedes revisar la lista de datos de este usuario.", "Nainstalovaná aplikace Disc Image Studio (WinUI) nebyla nalezena. Data tohoto uživatele si přesto můžete prohlédnout." } },
        { "Disc Image Studio（WPF 版）仍安装在此电脑上，并与 WinUI 版共用工程、设置和其他数据。如果删除数据，WPF 版的这些数据也会一起删除；通常选择“保留我的数据”。", new[] { "Disc Image Studio（WPF 版）仍安裝在這台電腦上，並與 WinUI 版共用專案、設定和其他資料。如果刪除資料，WPF 版的這些資料也會一併刪除；通常選擇「保留我的資料」。", "Disc Image Studio（WPF 版）がこのコンピューターにインストールされたままで、プロジェクト、設定、その他のデータを WinUI 版と共有しています。データを削除すると、WPF 版のこれらのデータも一緒に削除されます。通常は「データを保持する」を選択してください。", "Disc Image Studio (WPF sürümü) bu bilgisayarda hâlâ kurulu ve projeleri, ayarları ve diğer verileri WinUI sürümüyle paylaşıyor. Verileri silmek, onları WPF sürümü için de siler; genellikle doğru seçim “Verilerimi koru” olur.", "Disc Image Studio (versión WPF) sigue instalado en este equipo y comparte proyectos, configuración y otros datos con la versión WinUI. Si eliminas los datos, también se eliminarán para la versión WPF; lo habitual es elegir «Conservar mis datos».", "Aplikace Disc Image Studio (verze WPF) je v tomto počítači stále nainstalovaná a sdílí projekty, nastavení a další data s verzí WinUI. Smazáním dat je smažete i pro verzi WPF; obvykle je správná volba „Ponechat moje data“." } },
        { "Disc Image Studio (WinUI) 安装程序", new[] { "Disc Image Studio (WinUI) 安裝程式", "Disc Image Studio (WinUI) セットアップ", "Disc Image Studio (WinUI) Kurulumu", "Instalador de Disc Image Studio (WinUI)", "Instalační program Disc Image Studio (WinUI)" } },
        { "Disc Image Studio 安装程序", new[] { "Disc Image Studio 安裝程式", "Disc Image Studio セットアップ", "Disc Image Studio Kurulumu", "Instalador de Disc Image Studio", "Instalační program Disc Image Studio" } },
        { "安装 Disc Image Studio (WinUI)", new[] { "安裝 Disc Image Studio (WinUI)", "Disc Image Studio (WinUI) のインストール", "Disc Image Studio (WinUI) uygulamasını kur", "Instalar Disc Image Studio (WinUI)", "Nainstalovat Disc Image Studio (WinUI)" } },
        { "安装 Disc Image Studio", new[] { "安裝 Disc Image Studio", "Disc Image Studio のインストール", "Disc Image Studio'yu kur", "Instalar Disc Image Studio", "Nainstalovat Disc Image Studio" } },
        { "点击选择安装文件夹", new[] { "點選以選擇安裝資料夾", "クリックしてインストール先フォルダーを選択", "Kurulum klasörünü seçmek için tıklayın", "Haz clic para elegir la carpeta de instalación", "Kliknutím vyberte instalační složku" } },
        { "安装位置", new[] { "安裝位置", "インストール先", "Kurulum konumu", "Ubicación de instalación", "Umístění instalace" } },
        { "此版本已安装，安装位置不能更改。如需换位置，请先卸载再重新安装。", new[] { "此版本已安裝，安裝位置不能變更。如需更換位置，請先解除安裝再重新安裝。", "このバージョンは既にインストールされているため、インストール先は変更できません。場所を変えるには、アンインストールしてから再インストールしてください。", "Bu sürüm zaten kurulu, bu nedenle konumu değiştirilemez. Taşımak için önce kaldırıp yeniden kurun.", "Esta versión ya está instalada y su ubicación no se puede cambiar. Para moverla, desinstálala primero y vuelve a instalarla.", "Tato verze je už nainstalovaná, proto její umístění nelze změnit. Chcete-li ji přesunout, nejprve ji odinstalujte a nainstalujte znovu." } },
        { "更改…", new[] { "變更…", "変更…", "Değiştir…", "Cambiar…", "Změnit…" } },
        { "更改安装位置", new[] { "變更安裝位置", "インストール先の変更", "Kurulum konumunu değiştir", "Cambiar la ubicación de instalación", "Změnit umístění instalace" } },
        { "选择安装文件夹；选择磁盘根目录（如 D:\\）时，将在其中新建“Disc Image Studio”文件夹", new[] { "選擇安裝資料夾；選擇磁碟根目錄（如 D:\\）時，將在其中建立「Disc Image Studio」資料夾", "インストール先フォルダーを選択します。ドライブのルート（D:\\ など）を選択した場合は、その中に「Disc Image Studio」フォルダーを作成します", "Kurulum klasörünü seçin; bir sürücünün kök dizinini (ör. D:\\) seçerseniz içinde bir “Disc Image Studio” klasörü oluşturulur", "Elige la carpeta de instalación; si eliges la raíz de una unidad (como D:\\), se creará dentro una carpeta «Disc Image Studio»", "Vyberte instalační složku; pokud zvolíte kořenovou složku jednotky (například D:\\), vytvoří se v ní složka „Disc Image Studio“" } },
        { "选择安装文件夹；选择磁盘根目录（如 D:\\）时，将在其中新建“Disc Image Studio (WinUI)”文件夹", new[] { "選擇安裝資料夾；選擇磁碟根目錄（如 D:\\）時，將在其中建立「Disc Image Studio (WinUI)」資料夾", "インストール先フォルダーを選択します。ドライブのルート（D:\\ など）を選択した場合は、その中に「Disc Image Studio (WinUI)」フォルダーを作成します", "Kurulum klasörünü seçin; bir sürücünün kök dizinini (ör. D:\\) seçerseniz içinde bir “Disc Image Studio (WinUI)” klasörü oluşturulur", "Elige la carpeta de instalación; si eliges la raíz de una unidad (como D:\\), se creará dentro una carpeta «Disc Image Studio (WinUI)»", "Vyberte instalační složku; pokud zvolíte kořenovou složku jednotky (například D:\\), vytvoří se v ní složka „Disc Image Studio (WinUI)“" } },
        { "创建桌面快捷方式", new[] { "建立桌面捷徑", "デスクトップにショートカットを作成", "Masaüstü kısayolu oluştur", "Crear un acceso directo en el escritorio", "Vytvořit zástupce na ploše" } },
        { "在此电脑的所有用户桌面上添加入口", new[] { "在這台電腦所有使用者的桌面上新增捷徑", "このコンピューターのすべてのユーザーのデスクトップにショートカットを追加します", "Bu bilgisayarın tüm kullanıcılarının masaüstüne bir öğe ekler", "Añade un acceso en el escritorio de todos los usuarios de este equipo", "Přidá zástupce na plochu všech uživatelů tohoto počítače" } },
        { "取消", new[] { "取消", "キャンセル", "İptal", "Cancelar", "Zrušit" } },
        { "安装", new[] { "安裝", "インストール", "Kur", "Instalar", "Instalovat" } },
        { "保留我的数据", new[] { "保留我的資料", "データを保持する", "Verilerimi koru", "Conservar mis datos", "Ponechat moje data" } },
        { "卸载应用，保留工程、设置和其他应用数据。", new[] { "解除安裝應用程式，保留專案、設定和其他應用程式資料。", "アプリをアンインストールし、プロジェクト、設定、その他のアプリ データは保持します。", "Uygulamayı kaldırır; projelerinizi, ayarlarınızı ve diğer uygulama verilerinizi korur.", "Desinstala la aplicación y conserva los proyectos, la configuración y los demás datos de la aplicación.", "Odinstaluje aplikaci a ponechá projekty, nastavení a další data aplikace." } },
        { "删除全部数据", new[] { "刪除全部資料", "すべてのデータを削除", "Tüm verileri sil", "Eliminar todos los datos", "Smazat všechna data" } },
        { "按类别检查将要删除的工程、缓存（含设计页音乐转换缓存）和刻录输出，再确认卸载。", new[] { "按類別檢查將要刪除的專案、快取（含設計頁音樂轉換快取）和燒錄輸出，再確認解除安裝。", "削除するプロジェクト、キャッシュ（デザイン ページの音楽変換キャッシュを含む）、書き込み出力をカテゴリごとに確認してから、アンインストールを確定します。", "Silinecek projeleri, önbellekleri (Tasarım sayfasının müzik dönüştürme önbelleği dâhil) ve yazma çıktılarını kategori kategori gözden geçirin, ardından kaldırmayı onaylayın.", "Revisa por categorías los proyectos, las cachés (incluida la caché de conversión de música de la página Diseño) y los archivos de grabación generados que se van a eliminar, y después confirma la desinstalación.", "Projděte po kategoriích projekty, mezipaměti (včetně mezipaměti převodu hudby ze stránky Návrh) a výstupy vypalování, které se mají smazat, a potom odinstalaci potvrďte." } },
        { "全选", new[] { "全選", "すべて選択", "Tümünü seç", "Seleccionar todo", "Vybrat vše" } },
        { "取消全选", new[] { "取消全選", "すべて選択解除", "Hiçbirini seçme", "No seleccionar nada", "Zrušit výběr" } },
        { "添加工程目录", new[] { "新增專案資料夾", "プロジェクト フォルダーを追加", "Proje klasörü ekle", "Añadir carpeta de proyectos", "Přidat složku s projekty" } },
        { "添加刻录包", new[] { "新增燒錄包", "書き込みパッケージを追加", "Paket ekle", "Añadir paquete de grabación", "Přidat balíček" } },
        { "保留项", new[] { "保留項目", "保持項目", "Korunan öğeler", "Elementos conservados", "Ponechané položky" } },
        { "待删除文件（按类别）", new[] { "待刪除檔案（按類別）", "削除するファイル（カテゴリ別）", "Silinecek dosyalar (kategoriye göre)", "Archivos que se eliminarán (por categoría)", "Soubory ke smazání (podle kategorií)" } },
        { "展开或收起文件列表", new[] { "展開或收合檔案清單", "ファイル一覧を展開または折りたたむ", "Dosya listesini genişlet veya daralt", "Expandir o contraer la lista de archivos", "Rozbalit nebo sbalit seznam souborů" } },
        { "展开文件列表", new[] { "展開檔案清單", "ファイル一覧を展開", "Dosya listesini genişlet", "Expandir la lista de archivos", "Rozbalit seznam souborů" } },
        { "我确认永久删除勾选的文件", new[] { "我確認永久刪除勾選的檔案", "チェックしたファイルを完全に削除することを確認します", "İşaretli dosyaların kalıcı olarak silineceğini onaylıyorum", "Confirmo la eliminación permanente de los archivos marcados", "Potvrzuji trvalé smazání zaškrtnutých souborů" } },
        { "上一步", new[] { "上一步", "戻る", "Geri", "Atrás", "Zpět" } },
        { "工程文件 (.discproj)", new[] { "專案檔案 (.discproj)", "プロジェクト ファイル (.discproj)", "Proje dosyaları (.discproj)", "Archivos de proyecto (.discproj)", "Soubory projektů (.discproj)" } },
        { "工程文件", new[] { "專案檔案", "プロジェクト ファイル", "Proje dosyaları", "Archivos de proyecto", "Soubory projektů" } },
        { "工程临时文件", new[] { "專案暫存檔案", "プロジェクトの一時ファイル", "Geçici proje dosyaları", "Archivos temporales de proyectos", "Dočasné soubory projektů" } },
        { "工程引用的原始文件", new[] { "專案引用的原始檔案", "プロジェクトが参照する元ファイル", "Projelerin başvurduğu özgün dosyalar", "Archivos originales a los que hacen referencia los proyectos", "Původní soubory, na které odkazují projekty" } },
        { "工程引用的数据文件夹（共享文件夹，保留）", new[] { "專案引用的資料資料夾（共用資料夾，保留）", "プロジェクトが参照するデータ フォルダー（共有フォルダー、保持）", "Bir projenin başvurduğu veri klasörü (paylaşılan klasör, korunur)", "Carpeta de datos a la que hace referencia un proyecto (carpeta compartida, se conserva)", "Datová složka, na kterou odkazuje projekt (sdílená složka, ponechá se)" } },
        { "软件生成的镜像", new[] { "軟體產生的映像", "アプリが生成したイメージ", "Uygulamanın oluşturduğu imajlar", "Imágenes de disco generadas por la aplicación", "Obrazy vytvořené aplikací" } },
        { "镜像附属文件", new[] { "映像附屬檔案", "イメージの付属ファイル", "İmajlara ait dosyalar", "Archivos auxiliares de las imágenes de disco", "Soubory patřící k obrazům" } },
        { "CD Extra 刻录包", new[] { "CD Extra 燒錄包", "CD Extra 書き込みパッケージ", "CD Extra paketleri", "Paquetes de grabación CD Extra", "Balíčky CD Extra" } },
        { "标定记录（工程引用）", new[] { "校準記錄（專案引用）", "キャリブレーション記録（プロジェクトが参照）", "Kalibrasyon kayıtları (projelerin başvurduğu)", "Registros de calibración (a los que hacen referencia los proyectos)", "Kalibrační záznamy (odkazované z projektů)" } },
        { "标定记录格式无法确认", new[] { "校準記錄格式無法確認", "キャリブレーション記録の形式を確認できません", "Kalibrasyon kaydının biçimi doğrulanamadı", "No se pudo confirmar el formato del registro de calibración", "Formát kalibračního záznamu se nepodařilo potvrdit" } },
        { "标定记录", new[] { "校準記錄", "キャリブレーション記録", "Kalibrasyon kayıtları", "Registros de calibración", "Kalibrační záznamy" } },
        { "设计页音乐转换缓存（.wav）", new[] { "設計頁音樂轉換快取（.wav）", "デザイン ページの音楽変換キャッシュ（.wav）", "Tasarım sayfası müzik dönüştürme önbelleği (.wav)", "Caché de conversión de música de la página Diseño (.wav)", "Mezipaměť převodu hudby ze stránky Návrh (.wav)" } },
        { "DeepL 密钥（11.1.0 遗留）", new[] { "DeepL 金鑰（11.1.0 遺留）", "DeepL キー（11.1.0 の残存データ）", "DeepL anahtarı (11.1.0'dan kalma)", "Clave de DeepL (resto de la versión 11.1.0)", "Klíč DeepL (pozůstatek verze 11.1.0)" } },
        { "设置", new[] { "設定", "設定", "Ayarlar", "Configuración", "Nastavení" } },
        { "自定义预设", new[] { "自訂預設", "カスタム プリセット", "Özel önayarlar", "Preajustes personalizados", "Vlastní předvolby" } },
        { "最近工程与记录", new[] { "最近專案與記錄", "最近使ったプロジェクトと記録", "Son projeler ve kayıtlar", "Proyectos recientes y registros", "Nedávné projekty a záznamy" } },
        { "日志", new[] { "記錄檔", "ログ", "Günlükler", "Registros de actividad", "Protokoly" } },
        { "更新下载缓存", new[] { "更新下載快取", "アップデートのダウンロード キャッシュ", "Güncelleme indirme önbelleği", "Caché de descargas de actualizaciones", "Mezipaměť stažených aktualizací" } },
        { "自定义缓存目录", new[] { "自訂快取資料夾", "カスタム キャッシュ フォルダー", "Özel önbellek klasörü", "Carpeta de caché personalizada", "Vlastní složka mezipaměti" } },
        { "缓存", new[] { "快取", "キャッシュ", "Önbellek", "Caché", "Mezipaměť" } },
        { "应用数据（链接，仅删除链接本身）", new[] { "應用程式資料（連結，僅刪除連結本身）", "アプリ データ（リンク、リンク自体のみ削除）", "Uygulama verileri (bağlantı; yalnızca bağlantının kendisi silinir)", "Datos de la aplicación (enlace; solo se elimina el propio enlace)", "Data aplikace (odkaz; smaže se jen samotný odkaz)" } },
        { "应用数据（其他）", new[] { "應用程式資料（其他）", "アプリ データ（その他）", "Uygulama verileri (diğer)", "Datos de la aplicación (otros)", "Data aplikace (ostatní)" } },
        { "应用数据", new[] { "應用程式資料", "アプリ データ", "Uygulama verileri", "Datos de la aplicación", "Data aplikace" } },
        { "其他", new[] { "其他", "その他", "Diğer", "Otros", "Ostatní" } },
        { "不会进入或删除链接目标", new[] { "不會進入或刪除連結目標", "リンク先には立ち入らず、削除もしません", "Bağlantı hedefine girilmez ve hedef silinmez", "No se entra en el destino del enlace ni se elimina", "Do cíle odkazu se nevstupuje a cíl se nemaže" } },
        { "（自定义缓存目录本身及其中非本软件文件保留）", new[] { "（自訂快取資料夾本身及其中非本軟體的檔案保留）", "（カスタム キャッシュ フォルダー自体と、その中のこのアプリ以外のファイルは保持されます）", "(özel önbellek klasörünün kendisi ve içindeki bu uygulamaya ait olmayan dosyalar korunur)", "(se conservan la propia carpeta de caché personalizada y los archivos que contenga que no sean de esta aplicación)", "(samotná vlastní složka mezipaměti a soubory v ní, které nepatří této aplikaci, se ponechají)" } },
        { "无法确认为 Disc Image Studio 工程", new[] { "無法確認為 Disc Image Studio 專案", "Disc Image Studio プロジェクトであることを確認できません", "Disc Image Studio projesi olduğu doğrulanamadı", "No se pudo confirmar que sea un proyecto de Disc Image Studio", "Nelze potvrdit, že jde o projekt Disc Image Studio" } },
        { "同时被引用为原始素材", new[] { "同時被引用為原始素材", "元素材としても参照されています", "Özgün malzeme olarak da başvuruluyor", "También se usa como material original", "Zároveň odkazováno jako původní materiál" } },
        { "无法确认由本软件生成（内容签名不符）", new[] { "無法確認由本軟體產生（內容簽章不符）", "このアプリが生成したものと確認できません（内容の署名が一致しません）", "Bu uygulama tarafından oluşturulduğu doğrulanamadı (içerik imzası eşleşmiyor)", "No se pudo confirmar que lo haya generado esta aplicación (la firma del contenido no coincide)", "Nelze potvrdit, že soubor vytvořila tato aplikace (podpis obsahu nesouhlasí)" } },
        { "无法确认为本软件生成的 CD Extra 刻录包（清单或图案校验不符）", new[] { "無法確認為本軟體產生的 CD Extra 燒錄包（清單或圖案校驗不符）", "このアプリが生成した CD Extra 書き込みパッケージと確認できません（マニフェストまたは画像の検証が一致しません）", "Bu uygulamanın oluşturduğu bir CD Extra paketi olduğu doğrulanamadı (bildirim veya resim denetimi eşleşmiyor)", "No se pudo confirmar que sea un paquete de grabación CD Extra generado por esta aplicación (el manifiesto o la verificación de la imagen no coinciden)", "Nelze potvrdit, že jde o balíček CD Extra vytvořený touto aplikací (manifest nebo kontrola obrázku nesouhlasí)" } },
        { "几何 sidecar", new[] { "幾何 sidecar", "ジオメトリ sidecar", "Geometri yan dosyası", "Sidecar de geometría", "Doprovodný soubor geometrie" } },
        { "ISO9660（系统标识 DVDIMAGE）", new[] { "ISO9660（系統識別碼 DVDIMAGE）", "ISO9660（システム識別子 DVDIMAGE）", "ISO9660 (sistem tanımlayıcısı DVDIMAGE)", "ISO9660 (identificador de sistema DVDIMAGE)", "ISO9660 (systémový identifikátor DVDIMAGE)" } },
        { "UDF（实现标识 *DiscImageStudio）", new[] { "UDF（實作識別碼 *DiscImageStudio）", "UDF（実装識別子 *DiscImageStudio）", "UDF (uygulama tanımlayıcısı *DiscImageStudio)", "UDF (identificador de implementación *DiscImageStudio)", "UDF (identifikátor implementace *DiscImageStudio)" } },
        { "CD 音轨 WAV（44.1 kHz/16 bit/立体声）", new[] { "CD 音軌 WAV（44.1 kHz/16 bit/立體聲）", "CD オーディオ トラック WAV（44.1 kHz/16 bit/ステレオ）", "CD ses WAV (44,1 kHz/16 bit/stereo)", "WAV de pista de audio CD (44,1 kHz/16 bits/estéreo)", "Zvuk CD ve WAV (44,1 kHz / 16 bitů / stereo)" } },
        { "CD RAW 音轨（2352 字节扇区）", new[] { "CD RAW 音軌（2352 位元組磁區）", "CD RAW オーディオ トラック（2352 バイト セクター）", "CD RAW ses izi (2352 baytlık sektörler)", "Pista de audio CD RAW (sectores de 2352 bytes)", "Zvuková stopa CD RAW (sektory po 2352 bajtech)" } },
        { "· 其他应用的数据，以及你自定义目录中不属于本软件的文件", new[] { "· 其他應用程式的資料，以及你自訂資料夾中不屬於本軟體的檔案", "· 他のアプリのデータ、およびカスタム フォルダー内のこのアプリに属さないファイル", "· Diğer uygulamaların verileri ve özel klasörlerinizdeki bu uygulamaya ait olmayan dosyalar", "· Datos de otras aplicaciones y archivos de tus carpetas personalizadas que no pertenecen a esta aplicación", "· Data jiných aplikací a soubory ve vašich vlastních složkách, které nepatří této aplikaci" } },
        { "已不是链接，跳过: ", new[] { "已不是連結，略過: ", "リンクではなくなったためスキップ: ", "Artık bağlantı değil, atlandı: ", "Ya no es un enlace, se omite: ", "Už není odkaz, přeskočeno: " } },
        { "已删除链接: ", new[] { "已刪除連結: ", "リンクを削除しました: ", "Bağlantı silindi: ", "Enlace eliminado: ", "Odkaz smazán: " } },
        { "已不存在: ", new[] { "已不存在: ", "既に存在しません: ", "Artık yok: ", "Ya no existe: ", "Už neexistuje: " } },
        { "已删除: ", new[] { "已刪除: ", "削除しました: ", "Silindi: ", "Eliminado: ", "Smazáno: " } },
        { "删除失败: ", new[] { "刪除失敗: ", "削除に失敗しました: ", "Silinemedi: ", "No se pudo eliminar: ", "Smazání selhalo: " } },
        { "保留（目录非空，含未列入清单的文件）: ", new[] { "保留（資料夾非空，含未列入清單的檔案）: ", "保持（フォルダーが空ではなく、一覧にないファイルを含みます）: ", "Korundu (klasör boş değil ve listede olmayan dosyalar içeriyor): ", "Se conserva (la carpeta no está vacía y contiene archivos que no están en la lista): ", "Ponecháno (složka není prázdná a obsahuje soubory, které nejsou v seznamu): " } },
        { "已移除空目录: ", new[] { "已移除空資料夾: ", "空のフォルダーを削除しました: ", "Boş klasör kaldırıldı: ", "Carpeta vacía eliminada: ", "Prázdná složka odebrána: " } },
        { "无法移除目录: ", new[] { "無法移除資料夾: ", "フォルダーを削除できません: ", "Klasör kaldırılamadı: ", "No se pudo eliminar la carpeta: ", "Složku se nepodařilo odebrat: " } },
        { "无法保留: ", new[] { "無法保留: ", "保持できません: ", "Korunamadı: ", "No se pudo conservar: ", "Nelze ponechat: " } },
        // </translations>
    };
}
