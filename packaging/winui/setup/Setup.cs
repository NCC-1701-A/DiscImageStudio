// WinUI copy of packaging/setup/Setup.cs: the same window and steps, bound to the side-by-side
// WinUI product (its UpgradeCode, folder and registry key) and its WiX MSI.
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Text;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using Microsoft.Win32;

[assembly: AssemblyTitle("Disc Image Studio (WinUI) Setup")]
[assembly: AssemblyProduct("Disc Image Studio (WinUI)")]
[assembly: AssemblyVersion("10.0.1.0")]
[assembly: AssemblyFileVersion("10.0.1.1")]

static class Setup
{
    /// <summary>The embedded MSI's ProductCode; build-setup.ps1 fills in the one it built with.</summary>
    internal const string ProductCode = "{00000000-0000-0000-0000-000000000000}";
    internal const string UpgradeCode = "{E49DCE46-6935-4E28-976B-9ECB1ED7140C}";
    internal const string Payload = "DiscImageStudio.Setup.Payload";

    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--unattended")
            return Unattended(args[1]);
        new Application().Run(new SetupWindow().Window);
        return 0;
    }

    /// <summary>CI: the same Install call the window makes after the person clicks 安装, with
    /// the folder resolved and checked the same way and the desktop entry ticked.</summary>
    private static int Unattended(string picked)
    {
        string directory = ResolveInstallDirectory(picked);
        string problem = CheckDrive(directory);
        if (problem != null)
            throw new ArgumentException(problem);
        string log = Path.Combine(Path.GetTempPath(), "DiscImageStudio.WinUI-Setup-" + Guid.NewGuid().ToString("N") + ".log");
        bool installed = IsFeatureInstalled(ProductCode, "Main");
        int result = Install(log, directory, installed, true, new Progress<string>(delegate { }));
        Console.WriteLine("log=" + log);
        return result;
    }

    [DllImport("msi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    internal static extern int MsiQueryFeatureStateW(string product, string feature);

    internal static bool IsFeatureInstalled(string product, string feature)
    {
        int state = MsiQueryFeatureStateW(product, feature);
        return state == 3 || state == 4; // LOCAL and SOURCE are both installed states.
    }

    [DllImport("msi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint MsiEnumRelatedProductsW(string upgradeCode, uint reserved, uint index, StringBuilder productCode);

    internal static string FindInstalledProduct()
    {
        if (IsFeatureInstalled(ProductCode, "Main")) return ProductCode;

        var code = new StringBuilder(39);
        for (uint index = 0; MsiEnumRelatedProductsW(UpgradeCode, 0, index, code) == 0; index++)
        {
            string candidate = code.ToString();
            if (IsFeatureInstalled(candidate, "Main")) return candidate;
        }
        return null;
    }

    /// <summary>The folder created inside a drive root the user picks.</summary>
    internal const string FolderName = "Disc Image Studio (WinUI)";

    /// <summary>The install folder for a folder the user picked: a drive root such as D:\ gets
    /// its own "Disc Image Studio (WinUI)" folder so the files never land directly in the root.
    /// Throws ArgumentException with a message for the window.</summary>
    internal static string ResolveInstallDirectory(string picked)
    {
        if (String.IsNullOrWhiteSpace(picked))
            throw new ArgumentException(Lang.T("请选择安装位置。", "Choose where to install."));
        string path = picked.Trim().Replace('/', '\\');
        if (path.StartsWith(@"\\", StringComparison.Ordinal))
            throw new ArgumentException(Lang.T("不能安装到网络位置，请选择本机磁盘上的文件夹。", "Cannot install to a network location; choose a folder on a local disk."));
        if (path.Length == 2 && path[1] == ':')
            path += "\\";
        string full;
        try { full = Path.GetFullPath(path); }
        catch (Exception error) when (error is ArgumentException || error is NotSupportedException || error is PathTooLongException)
        {
            throw new ArgumentException(Lang.T("这个路径无效：", "This path is not valid: ") + picked);
        }
        string root = Path.GetPathRoot(full) ?? "";
        if (root.Length != 3 || root[1] != ':' || !Char.IsLetter(root[0]))
            throw new ArgumentException(Lang.T("请选择本机磁盘上的文件夹。", "Choose a folder on a local disk."));
        string trimmed = full.TrimEnd('\\');
        return trimmed.Length == 2 ? Path.Combine(root, FolderName) : trimmed;
    }

    /// <summary>Null when the folder's drive can take an installation, else the reason.</summary>
    internal static string CheckDrive(string directory)
    {
        DriveInfo drive;
        try { drive = new DriveInfo(Path.GetPathRoot(directory)); }
        catch (ArgumentException) { return Lang.T("请选择本机磁盘上的文件夹。", "Choose a folder on a local disk."); }
        if (drive.DriveType == DriveType.CDRom)
            return Lang.T("不能安装到光驱，请选择硬盘上的文件夹。", "Cannot install to an optical drive; choose a folder on a hard disk.");
        if (drive.DriveType == DriveType.Network)
            return Lang.T("不能安装到网络驱动器，请选择本机磁盘上的文件夹。", "Cannot install to a network drive; choose a folder on a local disk.");
        if (!drive.IsReady)
            return Lang.T("磁盘 ", "Drive ") + drive.Name + Lang.T(" 未就绪。", " is not ready.");
        return null;
    }

    internal static string Arguments(string msi, string log, string directory, bool installed, bool shortcut)
    {
        string arguments = "/i \"" + msi + "\" /qn /norestart INSTALLEDBY=EXE /l*v \"" + log + "\"";
        if (installed)
            return arguments + (shortcut ? " ADDLOCAL=DesktopShortcut" : " REMOVE=DesktopShortcut");

        return arguments + " INSTALLDIR=\"" + directory.TrimEnd('\\') + "\" ADDLOCAL=Main"
            + (shortcut ? ",DesktopShortcut" : "");
    }

    internal static int Install(string log, string directory, bool installed, bool shortcut, IProgress<string> progress)
    {
        // Keep the original MSI filename so the cached product can resolve its source during maintenance.
        string staging = Path.Combine(Path.GetTempPath(), "DiscImageStudio.WinUI.Setup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        string msi = Path.Combine(staging, "DiscImageStudio-WinUI-x64.msi");
        try
        {
            using (Stream input = InstallerTheme.Resource(Payload))
            using (FileStream output = new FileStream(msi, FileMode.CreateNew, FileAccess.Write))
                input.CopyTo(output);

            progress.Report(Lang.T("正在应用安装选项。Windows 可能会请求管理员权限。", "Applying the installation options. Windows may ask for administrator permission."));
            var start = new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, "msiexec.exe"),
                Arguments = Arguments(msi, log, directory, installed, shortcut),
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden
            };
            using (Process installer = Process.Start(start))
            {
                installer.WaitForExit();
                return installer.ExitCode;
            }
        }
        finally
        {
            try
            {
                File.Delete(msi);
                Directory.Delete(staging);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}

sealed class SetupWindow
{
    internal Window Window { get; private set; }
    private readonly CheckBox shortcut;
    private readonly Button install;
    private readonly Button cancel;
    private readonly TextBlock heading;
    private readonly TextBlock status;
    private readonly ProgressBar progress;
    /// <summary>The folder picker; a test can replace it.</summary>
    internal static Func<Window, string, string, string> PickFolder = FolderPicker.Pick;
    private readonly Button change;
    private readonly FrameworkElement pathArea;
    private string directory;
    private readonly bool installed;
    private bool busy;
    private bool finished;

    internal SetupWindow(bool? dark = null)
    {
        using (Stream layout = InstallerTheme.Resource("DiscImageStudio.Setup.Layout"))
            Window = (Window)Lang.LoadXaml(layout);

        InstallerTheme.Apply(Window, Find<Image>("AppIcon"), dark);
        Window.Loaded += delegate
        {
            double height = Window.ActualHeight;
            Window.SizeToContent = SizeToContent.Manual;
            Window.Height = height;
        };

        directory = Registry.GetValue(@"HKEY_LOCAL_MACHINE\Software\DiscImageStudio\WinUI", "InstallDir", null) as string;
        if (String.IsNullOrWhiteSpace(directory))
            directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Setup.FolderName);

        Find<TextBlock>("InstallPath").Text = directory;
        change = Find<Button>("ChangePath");
        pathArea = Find<FrameworkElement>("PathArea");
        shortcut = Find<CheckBox>("DesktopShortcut");
        install = Find<Button>("Install");
        cancel = Find<Button>("Cancel");
        heading = Find<TextBlock>("Heading");
        status = Find<TextBlock>("Status");
        progress = Find<ProgressBar>("Progress");
        installed = Setup.IsFeatureInstalled(Setup.ProductCode, "Main");
        string shortcutProduct = Setup.FindInstalledProduct();
        shortcut.IsChecked = shortcutProduct != null && Setup.IsFeatureInstalled(shortcutProduct, "DesktopShortcut");
        if (installed)
        {
            heading.Text = Lang.T("更改安装选项", "Change installation options");
            install.Content = Lang.T("应用", "Apply");
            LockLocation();
        }
        change.Click += delegate { ChooseDirectory(); };
        pathArea.MouseLeftButtonUp += delegate(object sender, MouseButtonEventArgs e)
        {
            if (!pathArea.IsEnabled)
                return;
            e.Handled = true;
            ChooseDirectory();
        };
        install.Click += OnInstall;
        cancel.Click += delegate { Window.Close(); };
        Window.Closing += delegate(object sender, CancelEventArgs e) { e.Cancel = busy; };
    }

    /// <summary>Maintenance of the same version keeps its folder (MSI cannot move an installed
    /// product), so the chooser is replaced by a line saying how to move it.</summary>
    private void LockLocation()
    {
        change.Visibility = Visibility.Collapsed;
        pathArea.IsEnabled = false;
        pathArea.Cursor = null;
        pathArea.ToolTip = null;
        Find<TextBlock>("PathLocked").Visibility = Visibility.Visible;
    }

    /// <summary>Opens the Windows folder picker; a drive root gets its own subfolder.</summary>
    private void ChooseDirectory()
    {
        string picked;
        try { picked = PickFolder(Window, directory, Lang.T("选择安装位置", "Choose the installation folder")); }
        catch (Exception error) when (error is COMException || error is InvalidCastException || error is UnauthorizedAccessException)
        {
            SetStatus(Lang.T("无法打开文件夹选择窗口：", "Could not open the folder picker: ") + error.Message);
            return;
        }
        if (picked == null)
            return;
        string resolved;
        try { resolved = Setup.ResolveInstallDirectory(picked); }
        catch (ArgumentException error)
        {
            SetStatus(error.Message);
            return;
        }
        string problem = Setup.CheckDrive(resolved);
        if (problem != null)
        {
            SetStatus(problem);
            return;
        }
        directory = resolved;
        Find<TextBlock>("InstallPath").Text = directory;
        bool root = !String.Equals(picked.TrimEnd('\\', '/'), resolved, StringComparison.OrdinalIgnoreCase);
        SetStatus(root ? Lang.T("所选位置是磁盘根目录，将新建文件夹并安装到 ", "The chosen location is the root of a drive; a new folder is created and the app is installed to ") + directory + Lang.T("。", ".") : Lang.T("将安装到 ", "Will be installed to ") + directory + Lang.T("。", "."));
    }

    private T Find<T>(string name) where T : class
    {
        return (T)Window.FindName(name);
    }

    private async void OnInstall(object sender, RoutedEventArgs args)
    {
        if (finished)
        {
            Window.Close();
            return;
        }

        bool createShortcut = shortcut.IsChecked == true;
        string driveProblem = installed ? null : Setup.CheckDrive(directory);
        if (driveProblem != null)
        {
            SetStatus(driveProblem);
            return;
        }
        string log = null;
        SetBusy(true);
        SetStatus(Lang.T("正在准备安装。Windows 可能会请求管理员权限。", "Preparing to install. Windows may ask for administrator permission."));
        try
        {
            string logs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DiscImageStudio", "SetupLogs");
            Directory.CreateDirectory(logs);
            log = Path.Combine(logs, DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N") + ".log");
            var messages = new Progress<string>(message =>
            {
                if (busy && !finished)
                    SetStatus(message);
            });
            int result = await Task.Run(() => Setup.Install(log, directory, installed, createShortcut, messages));
            if (result == 0 || result == 3010 || result == 1641)
            {
                finished = true;
                heading.Text = installed ? Lang.T("安装选项已更新", "Installation options updated") : Lang.T("安装完成", "Installation complete");
                SetStatus(result == 0
                    ? (createShortcut ? Lang.T("可以从桌面或「开始」菜单打开应用。", "You can open the app from the desktop or the Start menu.") : Lang.T("可以从「开始」菜单打开应用。", "You can open the app from the Start menu."))
                    : Lang.T("请重新启动 Windows 以完成安装。", "Restart Windows to finish the installation."));
                install.Content = Lang.T("完成", "Finish");
                cancel.Visibility = Visibility.Collapsed;
            }
            else
            {
                string message = result == 1602 ? Lang.T("安装已取消。", "Installation cancelled.")
                    : result == 1618 ? Lang.T("Windows 正在进行另一项安装，请稍后重试。", "Windows is running another installation; try again later.")
                    : Lang.T("安装未完成，Windows Installer 返回错误 ", "The installation did not finish; Windows Installer returned error ") + result + Lang.T("。", ".");
                SetStatus(WithLog(message, log));
            }
        }
        catch (Win32Exception error)
        {
            SetStatus(error.NativeErrorCode == 1223 ? Lang.T("已取消管理员权限请求，可以重新点击安装。", "The administrator permission request was cancelled; you can click Install again.")
                : WithLog(error.Message, log));
        }
        catch (Exception error)
        {
            SetStatus(WithLog(error.Message, log));
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool value)
    {
        busy = value;
        shortcut.IsEnabled = !value && !finished;
        change.IsEnabled = !value && !finished;
        pathArea.IsEnabled = !value && !finished && !installed;
        install.IsEnabled = !value;
        cancel.IsEnabled = !value;
        progress.Visibility = value ? Visibility.Visible : Visibility.Hidden;
    }

    private void SetStatus(string message)
    {
        status.Text = message;
        status.Visibility = Visibility.Visible;
        var peer = FrameworkElementAutomationPeer.FromElement(status);
        if (peer != null)
            peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    private static string WithLog(string message, string log)
    {
        return File.Exists(log) ? message + Environment.NewLine + Lang.T("安装日志  ", "Installation log  ") + log : message;
    }
}

/// <summary>The Windows folder picker (IFileOpenDialog with FOS_PICKFOLDERS), the same dialog
/// as File Explorer's; .NET Framework has no managed wrapper for it.</summary>
static class FolderPicker
{
    private const uint PickFolders = 0x20, ForceFileSystem = 0x40, NoChangeDir = 0x8, PathMustExist = 0x800;
    private const uint FileSystemPath = 0x80058000;
    private const int Cancelled = unchecked((int)0x800704C7);

    internal static string Pick(Window owner, string initial, string title)
    {
        IFileOpenDialog dialog = (IFileOpenDialog)new FileOpenDialogClass();
        try
        {
            dialog.SetOptions(PickFolders | ForceFileSystem | NoChangeDir | PathMustExist);
            dialog.SetTitle(title);
            dialog.SetOkButtonLabel(Lang.T("选择文件夹", "Select folder"));
            string start = initial;
            while (!String.IsNullOrEmpty(start) && !Directory.Exists(start))
                start = Path.GetDirectoryName(start);
            if (!String.IsNullOrEmpty(start))
            {
                Guid shellItem = typeof(IShellItem).GUID;
                IShellItem folder;
                if (SHCreateItemFromParsingName(start, IntPtr.Zero, ref shellItem, out folder) == 0)
                    dialog.SetFolder(folder);
            }
            IntPtr handle = owner == null ? IntPtr.Zero : new System.Windows.Interop.WindowInteropHelper(owner).Handle;
            int result = dialog.Show(handle);
            if (result == Cancelled)
                return null;
            Marshal.ThrowExceptionForHR(result);
            IShellItem item;
            dialog.GetResult(out item);
            string path;
            item.GetDisplayName(FileSystemPath, out path);
            return path;
        }
        finally
        {
            Marshal.ReleaseComObject(dialog);
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHCreateItemFromParsingName(string path, IntPtr bindContext, ref Guid riid, out IShellItem item);

    [ComImport, Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")]
    private class FileOpenDialogClass { }

    [ComImport, Guid("42F85136-DB7E-439C-85F1-E4075D135FC8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFileOpenDialog
    {
        [PreserveSig] int Show(IntPtr parent);
        void SetFileTypes(uint count, IntPtr specs);
        void SetFileTypeIndex(uint index);
        void GetFileTypeIndex(out uint index);
        void Advise(IntPtr events, out uint cookie);
        void Unadvise(uint cookie);
        void SetOptions(uint options);
        void GetOptions(out uint options);
        void SetDefaultFolder(IShellItem item);
        void SetFolder(IShellItem item);
        void GetFolder(out IShellItem item);
        void GetCurrentSelection(out IShellItem item);
        void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string name);
        void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
        void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
        void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
        void GetResult(out IShellItem item);
        void AddPlace(IShellItem item, int place);
        void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string extension);
        void Close(int result);
        void SetClientGuid(ref Guid guid);
        void ClearClientData();
        void SetFilter(IntPtr filter);
        void GetResults(out IntPtr items);
        void GetSelectedItems(out IntPtr items);
    }

    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        void BindToHandler(IntPtr bindContext, ref Guid handler, ref Guid riid, out IntPtr result);
        void GetParent(out IShellItem parent);
        void GetDisplayName(uint form, [MarshalAs(UnmanagedType.LPWStr)] out string name);
        void GetAttributes(uint mask, out uint attributes);
        void Compare(IShellItem other, uint hint, out int order);
    }
}
