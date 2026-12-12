using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace VistaUiaCli;

internal sealed record WindowInfo(
    IntPtr Handle,
    uint ProcessId,
    string Title,
    string ClassName,
    bool Visible,
    bool Enabled,
    IntPtr Owner,
    int X,
    int Y,
    int Width,
    int Height)
{
    public bool IsForeground => Native.GetForegroundWindow() == Handle;
    public string HwndHex => "0x" + Handle.ToInt64().ToString("X");
}

internal static class Windows
{
    public static IReadOnlyList<WindowInfo> Enumerate(uint? processId = null, bool includeHidden = false)
    {
        var list = new List<WindowInfo>();
        Native.EnumWindows((hWnd, _) =>
        {
            Native.GetWindowThreadProcessId(hWnd, out uint pid);
            if (processId.HasValue && pid != processId.Value)
            {
                return true;
            }

            bool visible = Native.IsWindowVisible(hWnd);
            if (!visible && !includeHidden)
            {
                return true;
            }

            list.Add(Describe(hWnd, pid, visible));
            return true;
        }, IntPtr.Zero);
        return list;
    }

    public static WindowInfo Describe(IntPtr hWnd, uint pid, bool? visible = null)
    {
        Native.RECT rect = GetRect(hWnd);
        return new WindowInfo(
            hWnd,
            pid,
            GetTitle(hWnd),
            GetClassName(hWnd),
            visible ?? Native.IsWindowVisible(hWnd),
            Native.IsWindowEnabled(hWnd),
            Native.GetWindow(hWnd, Native.GW_OWNER),
            rect.Left,
            rect.Top,
            rect.Right - rect.Left,
            rect.Bottom - rect.Top);
    }

    public static string GetTitle(IntPtr hWnd)
    {
        var sb = new StringBuilder(512);
        Native.GetWindowText(hWnd, sb, sb.Capacity);
        return sb.ToString();
    }

    public static string GetClassName(IntPtr hWnd)
    {
        var sb = new StringBuilder(256);
        Native.GetClassName(hWnd, sb, sb.Capacity);
        return sb.ToString();
    }

    public static Native.RECT GetRect(IntPtr hWnd)
    {
        if (Native.DwmGetWindowAttribute(hWnd, Native.DWMWA_EXTENDED_FRAME_BOUNDS, out Native.RECT dwm, Marshal.SizeOf<Native.RECT>()) == 0
            && dwm.Right > dwm.Left
            && dwm.Bottom > dwm.Top)
        {
            return dwm;
        }

        Native.GetWindowRect(hWnd, out Native.RECT rect);
        return rect;
    }

    public static WindowInfo Resolve(CliOptions options)
    {
        string? window = options.Get("window");
        uint? pid = ResolvePid(options);

        if (!string.IsNullOrWhiteSpace(window))
        {
            if (TryParseHwnd(window, out IntPtr hwnd))
            {
                if (hwnd == IntPtr.Zero || !Native.IsWindow(hwnd))
                {
                    throw new CliException(2, "WINDOW_NOT_FOUND", $"Window handle '{window}' is not valid.");
                }

                Native.GetWindowThreadProcessId(hwnd, out uint hpid);
                return Describe(hwnd, hpid);
            }

            List<WindowInfo> candidates = Enumerate(pid, includeHidden: false)
                .Where(w => w.Title.Contains(window, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(w => w.Title.Equals(window, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (candidates.Count == 0)
            {
                throw new CliException(2, "WINDOW_NOT_FOUND", $"No visible window matching '{window}' for PID {pid?.ToString() ?? "any"}.");
            }

            if (candidates.Count > 1 && !candidates[0].Title.Equals(window, StringComparison.OrdinalIgnoreCase))
            {
                throw new CliException(2, "AMBIGUOUS_WINDOW", "Multiple windows match: " + string.Join(", ", candidates.Select(c => $"{c.HwndHex} '{c.Title}'")));
            }

            return candidates[0];
        }

        if (!pid.HasValue)
        {
            throw new CliException(4, "USAGE", "Provide --pid, --process, or --window.");
        }

        var process = Process.GetProcessById((int)pid.Value);
        if (process.MainWindowHandle != IntPtr.Zero)
        {
            WindowInfo main = Describe(process.MainWindowHandle, pid.Value);
            if (main.Visible)
            {
                return main;
            }
        }

        List<WindowInfo> visible = Enumerate(pid, includeHidden: false)
            .Where(w => !string.IsNullOrWhiteSpace(w.Title))
            .ToList();
        if (visible.Count == 0)
        {
            throw new CliException(2, "WINDOW_NOT_FOUND", $"No visible top-level window for PID {pid.Value}.");
        }

        return visible[0];
    }

    public static uint? ResolvePid(CliOptions options)
    {
        string? pidText = options.Get("pid");
        if (!string.IsNullOrWhiteSpace(pidText))
        {
            if (!uint.TryParse(pidText, out uint pid))
            {
                throw new CliException(4, "USAGE", $"Invalid --pid '{pidText}'.");
            }

            return pid;
        }

        string? processName = options.Get("process");
        if (!string.IsNullOrWhiteSpace(processName))
        {
            Process[] processes = Process.GetProcessesByName(processName);
            if (processes.Length == 0)
            {
                throw new CliException(2, "PROCESS_NOT_FOUND", $"No process named '{processName}'.");
            }

            if (processes.Length > 1)
            {
                throw new CliException(2, "AMBIGUOUS_PROCESS", "Multiple processes: " + string.Join(", ", processes.Select(p => p.Id)));
            }

            return (uint)processes[0].Id;
        }

        return null;
    }

    public static WindowInfo? WaitForWindow(uint pid, string? titleContains, int timeoutMs)
    {
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.ElapsedMilliseconds < timeoutMs)
        {
            List<WindowInfo> list = Enumerate(pid, includeHidden: false)
                .Where(w => string.IsNullOrWhiteSpace(titleContains) || w.Title.Contains(titleContains, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (list.Count > 0)
            {
                return list[0];
            }

            Thread.Sleep(100);
        }

        return null;
    }

    private static bool TryParseHwnd(string text, out IntPtr hwnd)
    {
        hwnd = IntPtr.Zero;
        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            return long.TryParse(text[2..], System.Globalization.NumberStyles.HexNumber, null, out long hex)
                && (hwnd = new IntPtr(hex)) != IntPtr.Zero;
        }

        return long.TryParse(text, out long dec) && (hwnd = new IntPtr(dec)) != IntPtr.Zero;
    }
}
