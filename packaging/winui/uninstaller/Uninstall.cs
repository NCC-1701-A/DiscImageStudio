// WinUI copy of packaging/setup/Uninstall.cs: the same pages and data planner, bound to the
// side-by-side WinUI product (its own MSI record, its own process, its own title).
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using Forms = System.Windows.Forms;

[assembly: AssemblyTitle("Disc Image Studio (WinUI) Uninstaller")]
[assembly: AssemblyProduct("Disc Image Studio (WinUI)")]
[assembly: AssemblyVersion("10.0.1.0")]
[assembly: AssemblyFileVersion("10.0.1.1")]

static class Uninstall
{
    private const string TempPrefix = "DiscImageStudio.WinUI-Uninstall-";

    [STAThread]
    public static void Main(string[] args)
    {
        string executable = Assembly.GetExecutingAssembly().Location;
        string folder = Path.GetDirectoryName(executable);
        int probe = Array.IndexOf(args, "--probe");
        if (probe >= 0 && probe + 1 < args.Length)
        {
            // Read-only check used by CI: finds the records and plans, deletes nothing.
            WinUiProduct.Probe(args[probe + 1]);
            return;
        }
        try
        {
            bool relocated = args.Contains("--relocated") && IsPrivateCopy(folder);
            if (!relocated && File.Exists(Path.Combine(folder, "DiscImageStudio.WinUI.exe")))
            {
                // Windows Installer can remove the installed executable while the copy is running.
                string temp = Path.Combine(Path.GetTempPath(), TempPrefix + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(temp);
                string copy = Path.Combine(temp, Path.GetFileName(executable));
                try
                {
                    File.Copy(executable, copy);
                    using (Process.Start(new ProcessStartInfo(copy, "--relocated") { WorkingDirectory = temp })) { }
                }
                catch
                {
                    File.Delete(copy);
                    Directory.Delete(temp);
                    throw;
                }
                return;
            }

            try
            {
                new Application().Run(new UninstallWindow().Window);
            }
            finally
            {
                if (relocated)
                    CleanupAfterExit(executable, folder);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, Lang.T("Disc Image Studio (WinUI) 卸载程序", "Disc Image Studio (WinUI) Uninstaller"), MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static bool IsPrivateCopy(string folder)
    {
        string name = Path.GetFileName(folder);
        Guid id;
        return String.Equals(Path.GetDirectoryName(folder), Path.GetTempPath().TrimEnd('\\'),
                StringComparison.OrdinalIgnoreCase)
            && name.StartsWith(TempPrefix, StringComparison.Ordinal)
            && Guid.TryParseExact(name.Substring(TempPrefix.Length), "N", out id);
    }

    private static void CleanupAfterExit(string executable, string folder)
    {
        string command = "$null=Wait-Process -Id " + Process.GetCurrentProcess().Id + " -Timeout 15 -ErrorAction SilentlyContinue;"
            + "Remove-Item -LiteralPath '" + executable.Replace("'", "''") + "' -ErrorAction SilentlyContinue;"
            + " [IO.Directory]::Delete('" + folder.Replace("'", "''") + "', $false)";
        string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(command));
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
            "-NoProfile -NonInteractive -EncodedCommand " + encoded)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
            WorkingDirectory = Path.GetTempPath()
        };
        try { using (Process.Start(start)) { } }
        catch (Win32Exception) { }
    }
}

sealed class UninstallWindow
{
    internal Window Window { get; private set; }
    private readonly UninstallBackend backend;
    private readonly RadioButton keep;
    private readonly RadioButton delete;
    private readonly CheckBox confirm;
    private readonly Border choice;
    private readonly StackPanel planPage;
    private readonly ItemsControl list;
    private readonly Button next;
    private readonly Button back;
    private readonly Button cancel;
    private readonly TextBlock heading;
    private readonly TextBlock summary;
    private readonly TextBlock status;
    private readonly ProgressBar progress;
    private readonly TextBox details;
    private readonly List<string> projects = new List<string>();
    private readonly List<string> packages = new List<string>();
    private List<UninstallItem> rows = new List<UninstallItem>();
    private List<UninstallGroup> groups = new List<UninstallGroup>();

    // Group order of the deletion list; categories not named here follow in scanner order.
    private static readonly string[] GroupOrder =
    {
        "工程文件", "工程临时文件", "软件生成的镜像", "镜像附属文件", "CD Extra 刻录包", "标定记录",
        UninstallBackend.MusicCacheCategory, UninstallBackend.DeepLKeyCategory, "设置", "自定义预设", "最近工程与记录", "日志", "缓存",
        "更新下载缓存", "自定义缓存目录", "应用数据"
    };
    private object record;
    private readonly bool wpfInstalled;
    private object plan;
    private bool busy;
    private bool finished;
    private bool updatingSelection;

    internal UninstallWindow(bool? dark = null)
    {
        using (Stream layout = InstallerTheme.Resource("DiscImageStudio.Uninstall.Layout"))
            Window = (Window)Lang.LoadXaml(layout);
        Window.MaxHeight = SystemParameters.WorkArea.Height;
        InstallerTheme.Apply(Window, Find<Image>("AppIcon"), dark);
        backend = new UninstallBackend();
        record = WinUiProduct.FindInstalled();
        wpfInstalled = backend.FindInstalled() != null;
        keep = Find<RadioButton>("KeepData");
        delete = Find<RadioButton>("DeleteData");
        confirm = Find<CheckBox>("Confirm");
        choice = Find<Border>("Choice");
        planPage = Find<StackPanel>("PlanPage");
        list = Find<ItemsControl>("PlanGroups");
        heading = Find<TextBlock>("Heading");
        summary = Find<TextBlock>("Summary");
        status = Find<TextBlock>("Status");
        progress = Find<ProgressBar>("Progress");
        details = Find<TextBox>("Details");
        next = Find<Button>("Next");
        back = Find<Button>("Back");
        cancel = Find<Button>("Cancel");

        keep.Checked += delegate { UpdateActions(); };
        delete.Checked += delegate { UpdateActions(); };
        confirm.Checked += delegate { UpdateActions(); };
        confirm.Unchecked += delegate { UpdateActions(); };
        Find<Button>("SelectAll").Click += delegate { SetSelection(true); };
        Find<Button>("SelectNone").Click += delegate { SetSelection(false); };
        Find<Button>("AddProjects").Click += async delegate { await AddFolder(projects, Lang.T("选择包含 Disc Image Studio 工程的目录", "Choose a folder that contains Disc Image Studio projects")); };
        Find<Button>("AddPackage").Click += async delegate { await AddFolder(packages, Lang.T("选择 CD Extra 刻录包目录", "Choose a CD Extra package folder")); };
        Find<Button>("ViewKept").Click += delegate { ToggleKept(); };
        next.Click += async delegate { await Advance(); };
        back.Click += delegate { ShowChoice(); };
        cancel.Click += delegate { Window.Close(); };
        Window.Closing += delegate(object sender, CancelEventArgs e) { e.Cancel = busy; };
        ShowChoice();
    }

    private T Find<T>(string name) where T : class
    {
        return (T)Window.FindName(name);
    }

    private void ShowChoice()
    {
        choice.Visibility = Visibility.Visible;
        planPage.Visibility = details.Visibility = Visibility.Collapsed;
        heading.Text = record == null ? Lang.T("清理 Disc Image Studio 数据", "Clean up Disc Image Studio data") : Lang.T("卸载 Disc Image Studio (WinUI)", "Uninstall Disc Image Studio (WinUI)");
        keep.IsEnabled = record != null;
        if (!keep.IsEnabled)
            delete.IsChecked = true;
        SetStatus(record == null ? Lang.T("未找到已安装的 Disc Image Studio (WinUI)。仍可查看此用户的数据清单。", "No installed Disc Image Studio (WinUI) was found. You can still review this user's data.")
            : wpfInstalled ? WinUiProduct.SharedDataNote : "");
        UpdateActions();
    }

    private async Task Advance()
    {
        if (finished)
        {
            Window.Close();
            return;
        }
        if (busy)
            return;
        if (choice.Visibility == Visibility.Visible && delete.IsChecked == true)
        {
            await Scan();
            return;
        }
        if (planPage.Visibility == Visibility.Visible && confirm.IsChecked != true)
            return;
        if (WinUiProduct.IsAnyAppRunning(backend))
        {
            SetStatus(Lang.T("Disc Image Studio 正在运行。请先保存工作并关闭应用，然后重试。", "Disc Image Studio is running. Save your work and close the app, then try again."));
            return;
        }
        await RunUninstall(planPage.Visibility == Visibility.Visible && rows.Any(row => row.Selected));
    }

    private async Task Scan()
    {
        SetBusy(true);
        SetStatus(Lang.T("正在查找此用户的工程、应用数据和刻录输出。", "Looking for this user's projects, app data and burn output."));
        try
        {
            string[] projectFolders = projects.ToArray();
            string[] chosenPackages = packages.ToArray();
            object result = await Task.Run(() =>
            {
                // Packages the app recorded are listed without the user having to find them.
                string[] packageFolders = chosenPackages.Concat(backend.RecordedPackages())
                    .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                return backend.Scan(projectFolders, packageFolders);
            });
            var previous = rows.ToDictionary(row => row.Path, row => row.Selected, StringComparer.OrdinalIgnoreCase);
            var found = backend.Items(result, OnSelectionChanged).ToList();
            try
            {
                updatingSelection = true;
                foreach (UninstallItem row in found)
                {
                    bool selected;
                    if (previous.TryGetValue(row.Path, out selected))
                        row.Selected = selected;
                }
            }
            finally { updatingSelection = false; }
            plan = result;
            rows = found;
            var expandedBefore = new HashSet<string>(groups.Where(group => group.IsExpanded).Select(group => group.Title));
            groups = BuildGroups(rows);
            foreach (UninstallGroup group in groups)
                group.IsExpanded = expandedBefore.Contains(group.Title);
            list.ItemsSource = groups;
            choice.Visibility = details.Visibility = Visibility.Collapsed;
            planPage.Visibility = Visibility.Visible;
            heading.Text = Lang.T("检查将要删除的文件", "Review the files to delete");
            confirm.IsChecked = false;
            var warnings = UninstallBackend.Field<List<string>>(plan, "Warnings");
            SetStatus(String.Join(Environment.NewLine, warnings));
        }
        catch (Exception ex) { SetStatus(ex.Message); }
        finally { SetBusy(false); }
    }

    private async Task AddFolder(List<string> roots, string description)
    {
        using (var picker = new Forms.FolderBrowserDialog { Description = description, ShowNewFolderButton = false })
        {
            if (picker.ShowDialog() != Forms.DialogResult.OK || roots.Contains(picker.SelectedPath, StringComparer.OrdinalIgnoreCase))
                return;
            roots.Add(picker.SelectedPath);
        }
        await Scan();
    }

    private void ToggleKept()
    {
        var kept = UninstallBackend.Field<List<string>>(plan, "Kept");
        details.Text = kept.Count == 0 ? Lang.T("清单中没有单独列出的保留项。", "Nothing is listed as kept.") : String.Join(Environment.NewLine, kept.Select(Lang.Backend).ToArray());
        details.Visibility = details.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
    }

    private void SetSelection(bool selected)
    {
        SetSelection(rows, selected);
    }

    private void SetSelection(IEnumerable<UninstallItem> items, bool selected)
    {
        updatingSelection = true;
        try
        {
            foreach (UninstallItem row in items)
                row.Selected = selected;
        }
        finally { updatingSelection = false; }
        OnSelectionChanged();
    }

    private void OnSelectionChanged()
    {
        if (updatingSelection)
            return;
        foreach (UninstallGroup group in groups)
            group.Refresh();
        confirm.IsChecked = false;
        UpdateActions();
    }

    /// <summary>Groups the scanner's files by category, in <see cref="GroupOrder"/>; every
    /// file keeps its own check box inside its group's drop-down.</summary>
    private List<UninstallGroup> BuildGroups(List<UninstallItem> items)
    {
        foreach (UninstallItem item in items)
        {
            string size = backend.Size(item.Size);
            item.Details = item.Note.Length == 0 ? size + "  ·  " + item.Folder : size + "  ·  " + item.Note + "  ·  " + item.Folder;
        }
        var titles = items.Select(item => item.Category).Distinct().ToList();
        return titles
            .OrderBy(title => Rank(title))
            .ThenBy(title => titles.IndexOf(title))
            .Select(title => new UninstallGroup(Lang.Backend(title), items.Where(item => item.Category == title).ToList(), backend.Size)
            {
                SetAll = (group, selected) => SetSelection(group.Items, selected)
            })
            .ToList();
    }

    private static int Rank(string title)
    {
        for (int i = 0; i < GroupOrder.Length; i++)
        {
            if (title.StartsWith(GroupOrder[i], StringComparison.Ordinal))
                return i;
        }
        return GroupOrder.Length;
    }

    private async Task RunUninstall(bool deleteData)
    {
        SetBusy(true);
        details.Visibility = Visibility.Collapsed;
        SetStatus(Lang.T("正在卸载。Windows 可能会请求管理员权限。", "Uninstalling. Windows may ask for administrator permission."));
        string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N");
        string log = Path.Combine(Path.GetTempPath(), "DiscImageStudio.WinUI-msiexec-" + stamp + ".log");
        string report = Path.Combine(Path.GetTempPath(), "DiscImageStudio.WinUI-Uninstall-" + stamp + ".log");
        var logLines = new List<string> { deleteData ? Lang.T("删除已勾选的数据", "Delete the ticked data") : Lang.T("保留数据", "Keep data") };
        try
        {
            int exitCode = record == null ? 0 : await Task.Run(() => UninstallBackend.RemoveProduct(record, log));
            if (record != null)
                logLines.Add(Lang.T("Windows Installer 返回代码 ", "Windows Installer returned code ") + exitCode + Lang.T("。详细日志  ", ". Detailed log  ") + log);
            if (exitCode == 1602)
            {
                SetStatus(Lang.T("已取消卸载。", "Uninstall cancelled."));
                return;
            }
            if (exitCode != 0 && exitCode != 3010 && exitCode != 1641 && exitCode != 1605)
            {
                SetStatus(Lang.T("Windows Installer 返回错误 ", "Windows Installer returned error ") + exitCode + Lang.T("，已保留数据。", "; your data was kept."));
                ShowLog(log);
                return;
            }

            bool removedProgram = record != null;
            record = null;
            string result = Lang.T("卸载完成。你的数据已保留。", "Uninstall complete. Your data was kept.");
            if (deleteData)
            {
                if (WinUiProduct.IsAnyAppRunning(backend))
                {
                    SetStatus(Lang.T("检测到 Disc Image Studio 正在运行。请关闭应用后重试清理。", "Disc Image Studio is running. Close the app and try the clean-up again."));
                    return;
                }
                SetStatus(Lang.T("正在删除已确认的文件。", "Deleting the confirmed files."));
                IProgress<int> updates = new Progress<int>(count => { if (busy && !finished) SetStatus(Lang.T("已处理 ", "Processed ") + count + Lang.T(" 个文件。", " files.")); });
                object deleted = await Task.Run(() => backend.Delete(plan, (index, total) => updates.Report(index)));
                int failed = UninstallBackend.Field<int>(deleted, "Failed");
                var deletionLog = UninstallBackend.Field<List<string>>(deleted, "Log");
                deletionLog = deletionLog.Select(Lang.Backend).ToList();
                logLines.AddRange(deletionLog);
                result = String.Format(Lang.T("已删除 {0} 个文件，释放 {1}。", "Deleted {0} files, freeing {1}."), UninstallBackend.Field<int>(deleted, "Deleted"),
                    backend.Size(UninstallBackend.Field<long>(deleted, "BytesFreed")));
                if (failed > 0)
                {
                    result += Lang.T(" 有 ", " ") + failed + Lang.T(" 个文件删除失败。", " files could not be deleted.");
                    details.Text = String.Join(Environment.NewLine, deletionLog);
                    details.Visibility = Visibility.Visible;
                }
            }
            if (exitCode == 3010 || exitCode == 1641)
                result += Lang.T(" 请重新启动 Windows 以完成卸载。", " Restart Windows to finish uninstalling.");
            finished = true;
            choice.Visibility = planPage.Visibility = Visibility.Collapsed;
            heading.Text = removedProgram ? Lang.T("卸载完成", "Uninstall complete") : Lang.T("数据清理完成", "Data clean-up complete");
            SetStatus(result);
        }
        catch (Win32Exception ex)
        {
            SetStatus(ex.NativeErrorCode == 1223 ? Lang.T("已取消管理员权限请求，可以重新点击卸载。", "The administrator permission request was cancelled; you can click Uninstall again.") : ex.Message);
        }
        catch (Exception ex)
        {
            SetStatus(ex.Message);
            ShowLog(log);
        }
        finally
        {
            logLines.Add(status.Text);
            try
            {
                File.WriteAllLines(report, logLines, Encoding.UTF8);
                SetStatus(status.Text + Environment.NewLine + Lang.T("卸载日志  ", "Uninstall log  ") + report);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            SetBusy(false);
        }
    }

    private void ShowLog(string path)
    {
        if (File.Exists(path))
        {
            details.Text = Lang.T("卸载日志  ", "Uninstall log  ") + path;
            details.Visibility = Visibility.Visible;
        }
    }

    private void SetStatus(string value)
    {
        status.Text = value;
        status.Visibility = value.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void SetBusy(bool value)
    {
        busy = value;
        choice.IsEnabled = planPage.IsEnabled = !value;
        progress.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
        UpdateActions();
    }

    private void UpdateActions()
    {
        bool preview = planPage.Visibility == Visibility.Visible;
        int count = preview ? rows.Count(row => row.Selected) : 0;
        if (preview)
        {
            summary.Text = String.Format(Lang.T("{0} 类，已勾选 {1} / {2} 个文件 · 预计释放 {3}", "{0} categories, {1} / {2} files ticked · about {3} to be freed"), groups.Count, count, rows.Count,
                backend.Size(rows.Where(row => row.Selected).Sum(row => row.Size)));
        }
        bool destructive = preview && count > 0;
        next.Content = finished ? Lang.T("完成", "Finish") : preview
            ? (destructive ? (record == null ? Lang.T("删除文件", "Delete files") : Lang.T("卸载并删除", "Uninstall and delete")) : Lang.T("卸载", "Uninstall"))
            : delete.IsChecked == true ? Lang.T("查看文件清单", "Review the file list") : Lang.T("卸载", "Uninstall");
        next.SetResourceReference(Control.BackgroundProperty, destructive ? "Danger" : "Accent");
        next.SetResourceReference(Control.BorderBrushProperty, destructive ? "Danger" : "Accent");
        next.SetResourceReference(Control.ForegroundProperty, destructive ? "DangerText" : "AccentText");
        next.IsEnabled = !busy && (!preview || ((count > 0 || record != null) && confirm.IsChecked == true));
        back.Visibility = preview ? Visibility.Visible : Visibility.Collapsed;
        back.IsEnabled = !busy;
        cancel.Visibility = finished ? Visibility.Collapsed : Visibility.Visible;
        cancel.IsEnabled = !busy;
    }
}
