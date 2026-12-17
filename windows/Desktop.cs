using System.Runtime.InteropServices;

namespace OrAI;

internal static class Desktop
{
    private delegate bool WindowCallback(nint window, nint parameter);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint FindWindowEx(nint parent, nint after, string cls, string? name = null);
    [DllImport("user32.dll")] private static extern bool EnumWindows(WindowCallback callback, nint data);
    [DllImport("user32.dll")] private static extern int GetWindowLongW(nint window, int index);
    [DllImport("user32.dll")] private static extern nint SendMessageTimeoutW(nint window, uint msg, nint w, nint l, uint flags, uint timeout, out nint result);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint CreateWindowEx(int exStyle, string cls, string name, int style, int x, int y, int w, int h, nint parent, nint menu, nint instance, nint param);
    [DllImport("user32.dll")] private static extern bool SetLayeredWindowAttributes(nint hwnd, uint color, byte alpha, uint flags);
    [DllImport("user32.dll")] private static extern bool ScreenToClient(nint parent, ref Point point);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int w, int h, int flags);
    [DllImport("user32.dll")] internal static extern bool DestroyWindow(nint window);
    [DllImport("user32.dll")] internal static extern bool IsWindow(nint window);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint window);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window, out int pid);
    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")]
    private static extern int ReadBounds(nint window, int attr, out Rect rect, int size);
    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")]
    private static extern int ReadCloaked(nint window, int attr, out int cloaked, int size);
    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] internal static extern bool RegisterHotKey(nint hwnd, int id, int mods, int key);
    [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(nint hwnd, int id);

    internal record struct Layer(nint Parent, nint Icons, nint Shell);

    // Never place a full-screen popup above the desktop. Only create children
    // in a verified Explorer layer, or leave the ordinary control window open.
    internal static Layer? Locate()
    {
        nint shell = FindWindowEx(0, 0, "Progman");
        if (shell == 0) return null;
        GetWindowThreadProcessId(shell, out int explorer);
        bool SameShell(nint h) => h != 0 && GetWindowThreadProcessId(h, out int pid) != 0 && pid == explorer;
        SendMessageTimeoutW(shell, 0x052C, 0xD, 0, 2, 1000, out _);
        SendMessageTimeoutW(shell, 0x052C, 0xD, 1, 2, 1000, out _);

        // Windows 11 raised desktop: a layered sibling between icons and wallpaper.
        nint icons = FindWindowEx(shell, 0, "SHELLDLL_DefView");
        if (SameShell(icons) && (GetWindowLongW(shell, -20) & 0x00200000) != 0)
            return new(shell, icons, shell);

        // Classic desktop: WorkerW immediately below the icon owner.
        Layer? found = null;
        EnumWindows((window, _) => {
            if (!SameShell(window) || FindWindowEx(window, 0, "SHELLDLL_DefView") == 0) return true;
            nint worker = FindWindowEx(0, window, "WorkerW");
            if (SameShell(worker) && IsWindowVisible(worker)) found = new(worker, 0, window);
            return false;
        }, 0);
        return found;
    }

    internal static nint CreateSurface(Layer layer, Rectangle bounds)
    {
        const int Child = 0x40000000, ClipChildren = 0x02000000, ClipSiblings = 0x04000000;
        const int Layered = 0x80000, NoActivate = 0x08000000;
        var p = bounds.Location;
        if (!ScreenToClient(layer.Parent, ref p)) return 0;
        int style = NoActivate | (layer.Icons != 0 ? Layered : 0);
        nint surface = CreateWindowEx(style, "Static", "orAI", Child | ClipChildren | ClipSiblings,
            p.X, p.Y, bounds.Width, bounds.Height, layer.Parent, 0, 0, 0);
        if (surface == 0) return 0;
        if ((layer.Icons != 0 && !SetLayeredWindowAttributes(surface, 0, 255, 2)) ||
            !SetWindowPos(surface, layer.Icons, p.X, p.Y, bounds.Width, bounds.Height, 0x10 | 0x40))
        {
            DestroyWindow(surface);
            return 0;
        }
        return surface;
    }

    internal static List<Rectangle> CoveringWindows(Layer layer)
    {
        var result = new List<Rectangle>();
        EnumWindows((window, _) => {
            if (window == layer.Shell || window == layer.Parent) return false;
            if (!IsWindowVisible(window) || IsIconic(window)) return true;
            GetWindowThreadProcessId(window, out int pid);
            if (pid == Environment.ProcessId || (GetWindowLongW(window, -20) & 0x80020) != 0) return true;
            if (ReadCloaked(window, 14, out int cloaked, 4) == 0 && cloaked != 0) return true;
            if (ReadBounds(window, 9, out var r, 16) == 0)
                result.Add(Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom));
            return true;
        }, 0);
        return result;
    }
}
