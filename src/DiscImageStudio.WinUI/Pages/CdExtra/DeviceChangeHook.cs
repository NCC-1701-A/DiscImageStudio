using System;
using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;

namespace DiscImageStudio.WinUI.Pages.CdExtra;

/// <summary>The WPF CdExtraWindow's WM_DEVICECHANGE hook, on the main window while the CD
/// Extra card is open: a medium inserted into or removed from a drive reports that drive's
/// letter mask, decoded exactly as the WPF hook did.</summary>
internal sealed class DeviceChangeHook : IDisposable
{
    private delegate IntPtr SubclassProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam, UIntPtr id, UIntPtr data);

    [DllImport("comctl32.dll")]
    private static extern bool SetWindowSubclass(IntPtr hwnd, SubclassProc proc, UIntPtr id, UIntPtr data);

    [DllImport("comctl32.dll")]
    private static extern bool RemoveWindowSubclass(IntPtr hwnd, SubclassProc proc, UIntPtr id);

    [DllImport("comctl32.dll")]
    private static extern IntPtr DefSubclassProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

    private static readonly UIntPtr Id = new(0xCDE7);
    private readonly IntPtr _hwnd;
    private readonly SubclassProc _proc;
    private readonly Action<int> _changed;
    private readonly DispatcherQueue _queue;
    private bool _attached;

    private DeviceChangeHook(IntPtr hwnd, Action<int> changed)
    {
        _hwnd = hwnd;
        _changed = changed;
        _queue = DispatcherQueue.GetForCurrentThread();
        _proc = OnMessage;
    }

    internal static DeviceChangeHook? Attach(IntPtr hwnd, Action<int> changed)
    {
        if (hwnd == IntPtr.Zero) return null;
        var hook = new DeviceChangeHook(hwnd, changed);
        hook._attached = SetWindowSubclass(hwnd, hook._proc, Id, UIntPtr.Zero);
        return hook._attached ? hook : null;
    }

    private IntPtr OnMessage(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam, UIntPtr id, UIntPtr data)
    {
        const int WmDeviceChange = 0x0219;
        const int DeviceArrival = 0x8000;
        const int DeviceRemoval = 0x8004;
        const int VolumeDevice = 2;
        const int MediaFlag = 1;
        // DEV_BROADCAST_VOLUME: three DWORD header fields, the drive mask, then the flags.
        if (message == WmDeviceChange && wParam.ToInt64() is DeviceArrival or DeviceRemoval
            && lParam != IntPtr.Zero && Marshal.ReadInt32(lParam) >= 18
            && Marshal.ReadInt32(lParam, 4) == VolumeDevice && (Marshal.ReadInt16(lParam, 16) & MediaFlag) != 0)
        {
            int driveMask = Marshal.ReadInt32(lParam, 12);
            _queue.TryEnqueue(() => { if (_attached) _changed(driveMask); });
        }
        return DefSubclassProc(hwnd, message, wParam, lParam);
    }

    public void Dispose()
    {
        if (!_attached) return;
        _attached = false;
        RemoveWindowSubclass(_hwnd, _proc, Id);
    }
}
