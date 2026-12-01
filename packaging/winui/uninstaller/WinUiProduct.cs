using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

/// <summary>What ties the shared uninstaller to the side-by-side WinUI product: its MSI record
/// (found by the WinUI UpgradeCode), its process, and the note shown while the WPF app, which
/// shares the same user data, is still installed.</summary>
static class WinUiProduct
{
    internal const string UpgradeCode = "{E49DCE46-6935-4E28-976B-9ECB1ED7140C}";

    internal static string SharedDataNote
    {
        get
        {
            return Lang.T(
                "Disc Image Studio（WPF 版）仍安装在此电脑上，并与 WinUI 版共用工程、设置和其他数据。"
                + "如果删除数据，WPF 版的这些数据也会一起删除；通常选择“保留我的数据”。",
                "Disc Image Studio (the WPF edition) is still installed on this computer and shares projects, settings and other data with the WinUI edition. "
                + "Deleting the data deletes it for the WPF edition as well; \u201CKeep my data\u201D is usually the right choice.");
        }
    }

    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiEnumRelatedProducts(string upgradeCode, uint reserved, uint index, StringBuilder productCode);

    /// <summary>The installed WinUI product, or null. The record carries the ProductCode in its
    /// "Id" field, which UninstallBackend.RemoveProduct reads.</summary>
    internal static object FindInstalled()
    {
        var product = new StringBuilder(39);
        if (MsiEnumRelatedProducts(UpgradeCode, 0, 0, product) != 0)
            return null;
        return new Record { Id = product.ToString() };
    }

    /// <summary>Either front end holds the shared data open, so both must be closed.</summary>
    internal static bool IsAnyAppRunning(UninstallBackend backend)
    {
        if (backend.IsAppRunning())
            return true;
        Process[] running = Process.GetProcessesByName("DiscImageStudio.WinUI");
        bool any = running.Length > 0;
        foreach (Process process in running)
            process.Dispose();
        return any;
    }

    /// <summary>Writes what the uninstaller would find (records, running apps, the size of the
    /// deletion plan) to <paramref name="file"/> as key=value lines. Deletes nothing.</summary>
    internal static void Probe(string file)
    {
        var lines = new System.Collections.Generic.List<string>();
        try
        {
            var backend = new UninstallBackend();
            object record = FindInstalled();
            lines.Add("winuiProduct=" + (record == null ? "" : ((Record)record).Id));
            lines.Add("wpfInstalled=" + (backend.FindInstalled() != null));
            lines.Add("appRunning=" + IsAnyAppRunning(backend));
            object plan = backend.Scan(new string[0], new System.Collections.Generic.List<string>(backend.RecordedPackages()).ToArray());
            int items = 0;
            foreach (UninstallItem item in backend.Items(plan, delegate { }))
                items++;
            lines.Add("planItems=" + items);
            lines.Add("result=ok");
        }
        catch (Exception error)
        {
            lines.Add("result=failed");
            lines.Add("error=" + error.ToString().Replace("\r", " ").Replace("\n", " "));
        }
        System.IO.File.WriteAllLines(file, lines.ToArray(), Encoding.UTF8);
    }

    internal sealed class Record
    {
        public string Id;
    }
}
