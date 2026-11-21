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
using System.Windows.Markup;
using Microsoft.Win32;

[assembly: AssemblyTitle("Disc Image Studio Setup")]
[assembly: AssemblyProduct("Disc Image Studio")]
[assembly: AssemblyVersion("10.0.1.0")]
[assembly: AssemblyFileVersion("10.0.1.1")]

static class Setup
{
    internal const string ProductCode = "{1549AB3C-93F0-43AD-B990-545244433560}";
    internal const string PreviousProductCode = "{E7E8C5B4-71D6-4665-BA8C-D02898974E26}";
    internal const string Payload = "DiscImageStudio.Setup.Payload";

    [STAThread]
    public static void Main()
    {
        new Application().Run(new SetupWindow().Window);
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
        if (IsFeatureInstalled(PreviousProductCode, "Main")) return PreviousProductCode;

        var code = new StringBuilder(39);
        for (uint index = 0; MsiEnumRelatedProductsW("{E60A7740-6D50-4D8D-B05A-44D251BD7196}", 0, index, code) == 0; index++)
        {
            string candidate = code.ToString();
            if (IsFeatureInstalled(candidate, "Main")) return candidate;
        }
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
        string staging = Path.Combine(Path.GetTempPath(), "DiscImageStudio.Setup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        string msi = Path.Combine(staging, "DiscImageStudio-10.0.1-win-x64.msi");
        try
        {
            using (Stream input = InstallerTheme.Resource(Payload))
            using (FileStream output = new FileStream(msi, FileMode.CreateNew, FileAccess.Write))
                input.CopyTo(output);

            progress.Report("正在应用安装选项。Windows 可能会请求管理员权限。");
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
    private readonly string directory;
    private readonly bool installed;
    private bool busy;
    private bool finished;

    internal SetupWindow(bool? dark = null)
    {
        using (Stream layout = InstallerTheme.Resource("DiscImageStudio.Setup.Layout"))
            Window = (Window)XamlReader.Load(layout);

        InstallerTheme.Apply(Window, Find<Image>("AppIcon"), dark);
        Window.Loaded += delegate
        {
            double height = Window.ActualHeight;
            Window.SizeToContent = SizeToContent.Manual;
            Window.Height = height;
        };

        directory = Registry.GetValue(@"HKEY_LOCAL_MACHINE\Software\DiscImageStudio", "InstallDir", null) as string;
        if (String.IsNullOrWhiteSpace(directory))
            directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Disc Image Studio");

        Find<TextBlock>("InstallPath").Text = directory;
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
            heading.Text = "更改安装选项";
            install.Content = "应用";
        }
        install.Click += OnInstall;
        cancel.Click += delegate { Window.Close(); };
        Window.Closing += delegate(object sender, CancelEventArgs e) { e.Cancel = busy; };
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
        string log = null;
        SetBusy(true);
        SetStatus("正在准备安装。Windows 可能会请求管理员权限。");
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
                heading.Text = installed ? "安装选项已更新" : "安装完成";
                SetStatus(result == 0
                    ? (createShortcut ? "可以从桌面或「开始」菜单打开应用。" : "可以从「开始」菜单打开应用。")
                    : "请重新启动 Windows 以完成安装。");
                install.Content = "完成";
                cancel.Visibility = Visibility.Collapsed;
            }
            else
            {
                string message = result == 1602 ? "安装已取消。"
                    : result == 1618 ? "Windows 正在进行另一项安装，请稍后重试。"
                    : "安装未完成，Windows Installer 返回错误 " + result + "。";
                SetStatus(WithLog(message, log));
            }
        }
        catch (Win32Exception error)
        {
            SetStatus(error.NativeErrorCode == 1223 ? "已取消管理员权限请求，可以重新点击安装。"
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
        return File.Exists(log) ? message + Environment.NewLine + "安装日志  " + log : message;
    }
}
