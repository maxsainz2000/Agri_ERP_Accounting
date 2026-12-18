using System.Diagnostics;
using FlaUI.Core.AutomationElements;

namespace VistaUiaCli;

internal static class Commands
{
    public static object Launch(CliOptions options)
    {
        string executable = options.Positionals.FirstOrDefault()
            ?? throw new CliException(4, "USAGE", "launch requires an executable path.");

        if (executable.IndexOfAny(['\\', '/']) >= 0 || File.Exists(executable))
        {
            executable = Path.GetFullPath(executable);
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = executable,
            UseShellExecute = true,
            Arguments = FormatWindowsArguments(options.AppArgs),
        };

        string? workingDirectory = options.Get("working-dir");
        if (!string.IsNullOrWhiteSpace(workingDirectory))
        {
            startInfo.WorkingDirectory = Path.GetFullPath(workingDirectory);
        }

        Process? started;
        try
        {
            started = Process.Start(startInfo);
        }
        catch (Exception ex)
        {
            throw new CliException(5, "LAUNCH_FAILED", ex.Message);
        }

        if (started is null)
        {
            throw new CliException(5, "LAUNCH_FAILED", "Process.Start returned null.");
        }

        using Process process = started;
        int timeout = options.GetInt("timeout", 15000);
        WindowInfo? window = Windows.WaitForWindow((uint)process.Id, options.Get("title"), timeout);
        return new
        {
            pid = process.Id,
            processName = SafeProcessName(process),
            hwnd = window?.Handle.ToInt64() ?? 0,
            hwndHex = window?.HwndHex,
            title = window?.Title,
            className = window?.ClassName,
            timedOut = window is null,
        };
    }

    private static string FormatWindowsArguments(IReadOnlyList<string> args)
    {
        if (args.Count == 0)
        {
            return string.Empty;
        }

        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < args.Count; i++)
        {
            if (i > 0)
            {
                sb.Append(' ');
            }

            sb.Append(QuoteWindowsArgument(args[i]));
        }

        return sb.ToString();
    }

    private static string QuoteWindowsArgument(string arg)
    {
        if (arg.Length == 0)
        {
            return "\"\"";
        }

        bool needsQuotes = false;
        foreach (char c in arg)
        {
            if (char.IsWhiteSpace(c) || c == '"')
            {
                needsQuotes = true;
                break;
            }
        }

        if (!needsQuotes)
        {
            return arg;
        }

        var sb = new System.Text.StringBuilder(arg.Length + 4);
        sb.Append('"');
        int backslashes = 0;
        foreach (char c in arg)
        {
            if (c == '\\')
            {
                backslashes++;
            }
            else if (c == '"')
            {
                sb.Append('\\', backslashes * 2 + 1);
                sb.Append('"');
                backslashes = 0;
            }
            else
            {
                if (backslashes > 0)
                {
                    sb.Append('\\', backslashes);
                    backslashes = 0;
                }

                sb.Append(c);
            }
        }

        if (backslashes > 0)
        {
            sb.Append('\\', backslashes * 2);
        }

        sb.Append('"');
        return sb.ToString();
    }

    public static object Tree(CliOptions options)
    {
        if (options.Has("compact"))
        {
            return Controls(options);
        }

        WindowInfo window = Windows.Resolve(options);
        using var automation = Uia.Create();
        AutomationElement root = Uia.WindowElement(automation, window.Handle);
        AutomationElement start = root;
        string? id = options.Get("id");
        if (!string.IsNullOrWhiteSpace(id))
        {
            start = Uia.FindById(root, id, options.GetInt("nth", 0));
        }

        int depth = options.GetInt("depth", 6);
        return new
        {
            window = DescribeWindow(window),
            tree = Uia.DumpTree(start, 0, depth),
        };
    }

    public static object Controls(CliOptions options)
    {
        WindowInfo window = Windows.Resolve(options);
        using var automation = Uia.Create();
        AutomationElement root = Uia.WindowElement(automation, window.Handle);
        AutomationElement start = root;
        string? id = options.Get("id");
        if (!string.IsNullOrWhiteSpace(id))
        {
            start = Uia.FindById(root, id, options.GetInt("nth", 0));
        }

        int depth = options.GetInt("depth", 8);
        string? match = options.Get("match");
        int max = options.GetInt("max", 120);
        (List<string> controls, bool truncated) = Uia.DumpCompactControls(start, depth, match, max);
        return new
        {
            window = DescribeWindow(window),
            count = controls.Count,
            truncated,
            controls,
        };
    }

    public static object ClickId(CliOptions options)
    {
        WindowInfo window = Windows.Resolve(options);
        using var automation = Uia.Create();
        AutomationElement root = Uia.WindowElement(automation, window.Handle);
        string id = options.Positionals.FirstOrDefault() ?? options.Require("id");
        AutomationElement element = Uia.FindById(root, id, options.GetInt("nth", 0));
        object elementInfo = Uia.DescribeElement(element);
        Uia.ClickElement(element, window.Handle, doubleClick: false, requireForeground: !options.Has("no-foreground-check"));
        return new
        {
            window = DescribeWindow(window),
            element = elementInfo,
            action = "click",
        };
    }

    public static object SetText(CliOptions options)
    {
        WindowInfo window = Windows.Resolve(options);
        using var automation = Uia.Create();
        AutomationElement root = Uia.WindowElement(automation, window.Handle);
        string id = options.Positionals.FirstOrDefault() ?? options.Require("id");
        string text = options.Get("text") ?? (options.Positionals.Count > 1 ? options.Positionals[1] : throw new CliException(4, "USAGE", "set-text requires text (positional or --text)."));
        AutomationElement element = Uia.FindById(root, id, options.GetInt("nth", 0));
        Uia.SetText(element, text);
        return new
        {
            window = DescribeWindow(window),
            element = Uia.DescribeElement(element),
            action = "set-text",
            text,
        };
    }

    public static object DoubleClickGridRow(CliOptions options)
    {
        WindowInfo window = Windows.Resolve(options);
        using var automation = Uia.Create();
        AutomationElement root = Uia.WindowElement(automation, window.Handle);
        string id = options.Positionals.FirstOrDefault() ?? options.Require("id");
        AutomationElement grid = Uia.FindById(root, id, options.GetInt("nth", 0));
        string gridAutomationId = grid.AutomationId;
        string gridName = grid.Name;
        int row = options.GetInt("row", -1);
        string? match = options.Get("match");
        int column = options.GetInt("column", 0);
        object result = Uia.DoubleClickGridRow(
            grid,
            row,
            match,
            column,
            window.Handle,
            requireForeground: !options.Has("no-foreground-check"));
        return new
        {
            window = DescribeWindow(window),
            grid = new { automationId = gridAutomationId, name = gridName },
            action = "dblclick-grid-row",
            result,
        };
    }

    public static object Screenshot(CliOptions options)
    {
        WindowInfo window = Windows.Resolve(options);
        string output = options.Require("out");
        object capture = Uia.Capture(window.Handle, output);
        return new
        {
            window = DescribeWindow(window),
            capture,
        };
    }

    public static object Close(CliOptions options)
    {
        WindowInfo window = Windows.Resolve(options);
        if (options.Has("kill"))
        {
            try
            {
                Process.GetProcessById((int)window.ProcessId).Kill(entireProcessTree: true);
            }
            catch (Exception ex)
            {
                throw new CliException(5, "CLOSE_FAILED", ex.Message);
            }

            return new
            {
                hwnd = window.Handle.ToInt64(),
                hwndHex = window.HwndHex,
                pid = window.ProcessId,
                killed = true,
            };
        }

        Native.PostMessage(window.Handle, Native.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
        int timeout = options.GetInt("timeout", 5000);
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.ElapsedMilliseconds < timeout && Native.IsWindow(window.Handle))
        {
            Thread.Sleep(50);
        }

        return new
        {
            hwnd = window.Handle.ToInt64(),
            hwndHex = window.HwndHex,
            pid = window.ProcessId,
            closed = !Native.IsWindow(window.Handle),
        };
    }

    public static object WindowsCommand(CliOptions options)
    {
        uint? pid = Windows.ResolvePid(options);
        string? title = options.Get("title");
        int timeout = options.GetInt("timeout", 15000);

        if (options.Has("wait"))
        {
            if (!pid.HasValue)
            {
                throw new CliException(4, "USAGE", "windows --wait requires --pid or --process.");
            }

            WindowInfo window = Windows.WaitForWindow(pid.Value, title, timeout)
                ?? throw new CliException(3, "TIMEOUT", $"No matching window appeared within {timeout} ms.");
            return new { windows = new[] { DescribeWindow(window) } };
        }

        WindowInfo[] windows = Windows.Enumerate(pid, options.Has("all")).ToArray();
        return new { windows = windows.Select(DescribeWindow).ToArray() };
    }

    public static object WaitWindow(CliOptions options)
    {
        uint? pid = Windows.ResolvePid(options);
        if (!pid.HasValue)
        {
            throw new CliException(4, "USAGE", "wait-window requires --pid or --process.");
        }

        string? title = options.Get("title");
        int timeout = options.GetInt("timeout", 15000);
        WindowInfo window = Windows.WaitForWindow(pid.Value, title, timeout)
            ?? throw new CliException(3, "TIMEOUT", $"No matching window appeared within {timeout} ms.");
        return new { window = DescribeWindow(window) };
    }

    public static object SelectItem(CliOptions options)
    {
        WindowInfo window = Windows.Resolve(options);
        using var automation = Uia.Create();
        AutomationElement root = Uia.WindowElement(automation, window.Handle);
        string id = options.Positionals.FirstOrDefault() ?? options.Require("id");
        string text = options.Get("text") ?? (options.Positionals.Count > 1 ? options.Positionals[1] : throw new CliException(4, "USAGE", "select-item requires an item text."));
        AutomationElement element = Uia.FindById(root, id, options.GetInt("nth", 0));
        string strategy = Uia.SelectComboItem(element, text);
        return new
        {
            window = DescribeWindow(window),
            element = Uia.DescribeElement(element),
            action = "select-item",
            text,
            strategy,
        };
    }

    public static object SendKeys(CliOptions options)
    {
        WindowInfo window = Windows.Resolve(options);
        if (!Native.EnsureForeground(window.Handle))
        {
            throw new CliException(6, "FOREGROUND_REQUIRED", $"Window {window.Handle} is not foreground; refusing to send input.");
        }

        string? text = options.Get("text");
        if (text is not null)
        {
            Native.SendText(text);
            return new
            {
                window = DescribeWindow(window),
                action = "send-keys",
                mode = "text",
                length = text.Length,
            };
        }

        string keys = options.Get("keys") ?? options.Positionals.FirstOrDefault()
            ?? throw new CliException(4, "USAGE", "send-keys requires a key chord or --text.");
        Native.SendKeyChord(keys);
        return new
        {
            window = DescribeWindow(window),
            action = "send-keys",
            mode = "keys",
            keys,
        };
    }

    private static object DescribeWindow(WindowInfo window)
    {
        return new
        {
            hwnd = window.Handle.ToInt64(),
            hwndHex = window.HwndHex,
            pid = window.ProcessId,
            title = window.Title,
            className = window.ClassName,
            visible = window.Visible,
            enabled = window.Enabled,
            owner = window.Owner.ToInt64(),
            isForeground = window.IsForeground,
            bounds = new { x = window.X, y = window.Y, width = window.Width, height = window.Height },
        };
    }

    private static string? SafeProcessName(Process process)
    {
        try
        {
            return process.ProcessName;
        }
        catch
        {
            return null;
        }
    }
}
