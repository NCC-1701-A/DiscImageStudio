using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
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

    internal IEnumerable<UninstallItem> Items(object plan, Action changed)
    {
        foreach (object original in Field<IEnumerable>(plan, "Items"))
        {
            yield return new UninstallItem(original, Field<string>(original, "Category") + "  ·  "
                + Size(Field<long>(original, "Size")), changed);
        }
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
            throw new InvalidDataException("无法识别安装记录。");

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

    internal UninstallItem(object original, string details, Action changed)
    {
        this.original = original;
        this.changed = changed;
        check = original.GetType().GetField("Checked");
        Path = UninstallBackend.Field<string>(original, "Path");
        Name = System.IO.Path.GetFileName(Path.TrimEnd('\\', '/'));
        Size = UninstallBackend.Field<long>(original, "Size");
        Details = details;
    }

    public string Path { get; private set; }
    public string Name { get; private set; }
    public string Details { get; private set; }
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
