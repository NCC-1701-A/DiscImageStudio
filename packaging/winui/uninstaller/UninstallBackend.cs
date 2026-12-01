// Unchanged copy of packaging/setup/UninstallBackend.cs (the planner and deleter wrapper).
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;

sealed class UninstallBackend
{
    private readonly Assembly assembly;
    private readonly object folders;

    internal UninstallBackend()
    {
        using (Stream payload = InstallerTheme.Resource("DiscImageStudio.Uninstall.Backend"))
        using (var bytes = new MemoryStream())
        {
            payload.CopyTo(bytes);
            assembly = Assembly.Load(bytes.ToArray());
        }
        folders = Static("UserFolders", "FromSystem");
    }

    internal object FindInstalled()
    {
        return Static("InstallRecords", "FindWindowsInstaller");
    }

    internal bool IsAppRunning()
    {
        return (bool)Static("InstallRecords", "IsAppRunning", new object[] { null });
    }

    internal object Scan(string[] projects, string[] packages)
    {
        var planner = Activator.CreateInstance(BackendType("DataPlanner"),
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null,
            new[] { folders }, null);
        return Invoke(planner.GetType(), planner, "Build", projects, packages);
    }

    internal static T Field<T>(object item, string name)
    {
        return (T)item.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .GetValue(item);
    }

    /// <summary>Design-page music conversions (11.0.0): CD-audio WAV copies of MP3, FLAC and
    /// other files, kept so a project opens without converting again.</summary>
    internal const string MusicCacheCategory = "设计页音乐转换缓存（.wav）";

    internal static string MusicCacheFolder
    {
        get
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DiscImageStudio", "MusicCache");
        }
    }

    /// <summary>The app's list of CD Extra packages it prepared or opened (11.1.4).</summary>
    internal static string PackageIndexFile
    {
        get
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DiscImageStudio", "CDExtra", "packages.json");
        }
    }

    /// <summary>Package folders from <see cref="PackageIndexFile"/> that still hold a manifest.
    /// The planner checks each one (manifest and artwork checksum) before listing its files;
    /// a missing or unreadable index just means no packages are pre-filled.</summary>
    internal IEnumerable<string> RecordedPackages()
    {
        var found = new List<string>();
        try
        {
            var file = new FileInfo(PackageIndexFile);
            if (!file.Exists || file.Length > 16 * 1024 * 1024)
                return found;
            var entries = Static("MiniJson", "Parse", File.ReadAllText(file.FullName)) as IEnumerable;
            if (entries == null)
                return found;
            foreach (object entry in entries)
            {
                string folder = entry as string;
                if (string.IsNullOrWhiteSpace(folder) || !Path.IsPathRooted(folder))
                    continue;
                try
                {
                    if (File.Exists(Path.Combine(folder, "package.cdextra.json"))
                        && !found.Contains(folder, StringComparer.OrdinalIgnoreCase))
                        found.Add(folder);
                }
                catch (Exception) { }
            }
        }
        catch (Exception) { }
        return found;
    }

    /// <summary>The user's own DeepL API key, DPAPI-encrypted, left by 11.1.0's "翻译成英文";
    /// 11.1.1 removed translation, so the uninstaller still offers to clean it up.</summary>
    internal const string DeepLKeyCategory = "DeepL 密钥（11.1.0 遗留）";

    internal static string DeepLKeyFile
    {
        get
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DiscImageStudio", "deepl.key");
        }
    }

    internal static string ExtraCategory(string path)
    {
        if (IsMusicCacheFile(path)) return MusicCacheCategory;
        if (String.Equals(path, DeepLKeyFile, StringComparison.OrdinalIgnoreCase)) return DeepLKeyCategory;
        return null;
    }

    internal IEnumerable<UninstallItem> Items(object plan, Action changed)
    {
        var listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<UninstallItem>();
        foreach (object original in Field<IEnumerable>(plan, "Items"))
        {
            string path = Field<string>(original, "Path");
            listed.Add(path);
            // The 10.0.1 scanner files these under "other application data".
            string extra = ExtraCategory(path);
            if (extra != null)
                SetField(original, "Category", extra);
            result.Add(new UninstallItem(original, changed));
        }

        // Files the scanner did not list are added to the same plan, so the original deleter
        // removes and logs them like every other item.
        var items = Field<object>(plan, "Items") as IList;
        if (items == null)
            return result;
        var extras = new List<string>();
        if (Directory.Exists(MusicCacheFolder))
        {
            try { extras.AddRange(Directory.GetFiles(MusicCacheFolder)); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            var empty = Field<object>(plan, "RemoveIfEmpty") as IList;
            if (empty != null && !empty.Contains(MusicCacheFolder))
                empty.Add(MusicCacheFolder);
        }
        if (File.Exists(DeepLKeyFile))
            extras.Add(DeepLKeyFile);
        Type itemType = BackendType("PlanItem");
        foreach (string file in extras)
        {
            string category = ExtraCategory(file);
            if (category == null || listed.Contains(file))
                continue;
            long size;
            try { size = new FileInfo(file).Length; }
            catch (IOException) { continue; }
            catch (UnauthorizedAccessException) { continue; }
            object item = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(itemType);
            SetField(item, "Path", file);
            SetField(item, "Size", size);
            SetField(item, "Category", category);
            SetField(item, "Checked", true);
            SetField(item, "IsDirectoryLink", false);
            SetField(item, "Detail", "");
            items.Add(item);
            result.Add(new UninstallItem(item, changed));
        }
        return result;
    }

    /// <summary>Only the converter's own files, directly inside the cache folder.</summary>
    internal static bool IsMusicCacheFile(string path)
    {
        if (String.IsNullOrEmpty(path))
            return false;
        string folder = Path.GetDirectoryName(path.TrimEnd('\\', '/'));
        if (!String.Equals(folder, MusicCacheFolder, StringComparison.OrdinalIgnoreCase))
            return false;
        string name = Path.GetFileName(path);
        return name.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)
            || name.EndsWith(".part", StringComparison.OrdinalIgnoreCase);
    }

    private static void SetField(object item, string name, object value)
    {
        FieldInfo field = item.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (field != null)
            field.SetValue(item, value);
    }

    internal string Size(long bytes)
    {
        return (string)Static("DataDeleter", "FormatSize", bytes);
    }

    internal object Delete(object plan, Action<int, int> progress)
    {
        return Static("DataDeleter", "Execute", plan, progress);
    }

    internal static int RemoveProduct(object record, string log)
    {
        Guid product;
        if (!Guid.TryParseExact(Field<string>(record, "Id"), "B", out product))
            throw new InvalidDataException(Lang.T("无法识别安装记录。", "The installation record could not be read."));

        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "msiexec.exe"),
            "/x " + product.ToString("B") + " /qn /norestart /L*v \"" + log + "\"")
        {
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden
        };
        using (var process = Process.Start(start))
        {
            process.WaitForExit();
            return process.ExitCode;
        }
    }

    private Type BackendType(string name)
    {
        return assembly.GetType("DiscImageStudio.Uninstaller." + name, true);
    }

    private object Static(string type, string name, params object[] args)
    {
        return Invoke(BackendType(type), null, name, args);
    }

    private static object Invoke(Type type, object instance, string name, params object[] args)
    {
        try
        {
            return type.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic |
                (instance == null ? BindingFlags.Static : BindingFlags.Instance)).Invoke(instance, args);
        }
        catch (TargetInvocationException error)
        {
            ExceptionDispatchInfo.Capture(error.InnerException ?? error).Throw();
            throw;
        }
    }
}

sealed class UninstallItem : INotifyPropertyChanged
{
    private readonly object original;
    private readonly FieldInfo check;
    private readonly Action changed;

    internal UninstallItem(object original, Action changed)
    {
        this.original = original;
        this.changed = changed;
        check = original.GetType().GetField("Checked");
        Path = UninstallBackend.Field<string>(original, "Path");
        Name = System.IO.Path.GetFileName(Path.TrimEnd('\\', '/'));
        Size = UninstallBackend.Field<long>(original, "Size");
        // Some scanner categories carry a note after a dash ("CD Extra 刻录包  —  …"): the part
        // before it names the group, the rest stays with the file.
        string category = UninstallBackend.Field<string>(original, "Category") ?? "";
        string note = "";
        int dash = category.IndexOf(" — ", StringComparison.Ordinal);
        if (dash > 0)
        {
            note = category.Substring(dash + 3).Trim();
            category = category.Substring(0, dash).Trim();
        }
        Category = category.Length == 0 ? "其他" : category;
        string detail = "";
        try { detail = UninstallBackend.Field<string>(original, "Detail") ?? ""; }
        catch (NullReferenceException) { }
        Note = String.Join("  ·  ", new[] { Lang.Backend(note), Lang.Backend(detail) }.Where(part => !String.IsNullOrWhiteSpace(part)).ToArray());
        Folder = System.IO.Path.GetDirectoryName(Path.TrimEnd('\\', '/')) ?? "";
    }

    public string Path { get; private set; }
    public string Name { get; private set; }
    public string Folder { get; private set; }
    public string Category { get; private set; }
    public string Note { get; private set; }
    public string Details { get; internal set; }
    internal long Size { get; private set; }

    public bool Selected
    {
        get { return (bool)check.GetValue(original); }
        set
        {
            if (value == Selected)
                return;
            check.SetValue(original, value);
            var notify = PropertyChanged;
            if (notify != null)
                notify(this, new PropertyChangedEventArgs("Selected"));
            changed();
        }
    }

    public event PropertyChangedEventHandler PropertyChanged;
}

/// <summary>One category of the deletion list: a tri-state check for the whole group and a
/// drop-down with its files.</summary>
sealed class UninstallGroup : INotifyPropertyChanged
{
    private readonly Func<long, string> size;
    private bool expanded;

    internal UninstallGroup(string title, IList<UninstallItem> items, Func<long, string> size)
    {
        Title = title;
        Items = items;
        this.size = size;
    }

    public string Title { get; private set; }
    public IList<UninstallItem> Items { get; private set; }

    /// <summary>True when every file is ticked, false when none, null when some. Clicking a
    /// partly ticked group ticks all of it.</summary>
    public bool? Selected
    {
        get
        {
            int count = Items.Count(item => item.Selected);
            return count == 0 ? false : count == Items.Count ? true : (bool?)null;
        }
        set
        {
            bool target = value ?? true;
            if (value == false && Selected == null)
                target = true;
            if (SetAll != null)
                SetAll(this, target);
        }
    }

    internal Action<UninstallGroup, bool> SetAll;

    public bool IsExpanded
    {
        get { return expanded; }
        set
        {
            if (expanded == value)
                return;
            expanded = value;
            Raise("IsExpanded");
        }
    }

    public string Summary
    {
        get
        {
            var chosen = Items.Where(item => item.Selected).ToList();
            return String.Format(Lang.T("已选 {0} / {1} 个文件  ·  {2} / {3}", "{0} / {1} files selected  ·  {2} / {3}"), chosen.Count, Items.Count,
                size(chosen.Sum(item => item.Size)), size(Items.Sum(item => item.Size)));
        }
    }

    internal void Refresh()
    {
        Raise("Selected");
        Raise("Summary");
    }

    private void Raise(string name)
    {
        var notify = PropertyChanged;
        if (notify != null)
            notify(this, new PropertyChangedEventArgs(name));
    }

    public event PropertyChangedEventHandler PropertyChanged;
}
