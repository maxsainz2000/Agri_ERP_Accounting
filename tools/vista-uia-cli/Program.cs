using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VistaUiaCli;

internal static class Program
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static int Main(string[] args)
    {
        Native.EnablePerMonitorV2();
        Console.OutputEncoding = Encoding.UTF8;
        CliOptions options = CliOptions.Parse(args);
        if (string.IsNullOrWhiteSpace(options.Command) || options.Command is "help" or "--help" or "-h")
        {
            Console.WriteLine(HelpText);
            return 0;
        }

        int delay = options.GetInt("delay", 0);
        if (delay > 0)
        {
            Thread.Sleep(delay);
        }

        try
        {
            object result = options.Command.ToLowerInvariant() switch
            {
                "launch" => Commands.Launch(options),
                "controls" => Commands.Controls(options),
                "tree" => Commands.Tree(options),
                "click-id" => Commands.ClickId(options),
                "set-text" => Commands.SetText(options),
                "dblclick-grid-row" => Commands.DoubleClickGridRow(options),
                "screenshot" => Commands.Screenshot(options),
                "close" => Commands.Close(options),
                "windows" => Commands.WindowsCommand(options),
                "select-item" => Commands.SelectItem(options),
                "send-keys" => Commands.SendKeys(options),
                "wait-window" => Commands.WaitWindow(options),
                _ => throw new CliException(4, "USAGE", $"Unknown command '{options.Command}'."),
            };

            WriteJson(new
            {
                ok = true,
                command = options.Command.ToLowerInvariant(),
                result,
            });
            return 0;
        }
        catch (CliException ex)
        {
            WriteJson(new
            {
                ok = false,
                command = options.Command.ToLowerInvariant(),
                code = ex.Code,
                error = ex.Message,
            });
            return ex.ExitCode;
        }
        catch (Exception ex)
        {
            WriteJson(new
            {
                ok = false,
                command = options.Command.ToLowerInvariant(),
                code = "UNEXPECTED",
                error = ex.Message,
                detail = ex.GetType().FullName,
            });
            return 1;
        }
    }

    private static void WriteJson(object value)
    {
        Console.WriteLine(JsonSerializer.Serialize(value, JsonOptions));
    }

    private const string HelpText = """
VISTA FlaUI.UIA3 CLI Bridge (modal-safe UIA driver)

Usage:
  vista-uia-cli <command> [positionals] [--options]

Commands:
  launch <exe> [--arg <value>]... [--working-dir <dir>] [--title <text>] [--timeout <ms>]
      Start a staged VISTA executable and wait for its first visible window.
      Never calls WaitForInputIdle.

  windows [--pid <pid> | --process <name>] [--all] [--wait --title <text> --timeout <ms>]
      Enumerate top-level windows (main windows, owned modals, #32770 dialogs).
      --all includes hidden windows.

  wait-window --pid <pid> [--title <text>] [--timeout <ms>]
      Poll for a top-level window, typically a modal just opened by a click.

  controls [--pid <pid> | --window <title-or-hwnd>] [--id <automationId>] [--nth <n>]
           [--match <text>] [--depth <n>] [--max <n>] [--delay <ms>]
      Emit a compact 1-line-per-control list (id | type | name | state), skipping
      unnamed structural panes. Default low-token inspection command (depth 8, max 120).

  tree [--pid <pid> | --window <title-or-hwnd>] [--id <automationId>] [--nth <n>]
       [--depth <n>] [--compact] [--delay <ms>]
      Dump the UIA tree as JSON. depth 0 = unlimited; default 6. --compact aliases controls.

  click-id <automationId> [--pid <pid> | --window <title-or-hwnd>] [--nth <n>]
           [--no-foreground-check] [--delay <ms>]
      Click an element by AutomationId using SendInput at its center. Returns
      immediately after mouse-up; it does not observe the app or wait for idle.

  set-text <automationId> <text> [--pid <pid> | --window <title-or-hwnd>]
           [--nth <n>] [--delay <ms>]
      Set text via UIA ValuePattern; falls back to focus + Ctrl+A + Unicode typing.

  dblclick-grid-row <automationId> [--row <n> | --match <text>] [--column <n>]
           [--pid <pid> | --window <title-or-hwnd>] [--no-foreground-check]
      Double-click a grid row by index or by text match (0-based index).
      Supports GridPattern, DataGridView, and DataItem rows.

  select-item <automationId> <itemText> [--pid <pid> | --window <title-or-hwnd>]
      Select a ComboBox item by text.

  send-keys <keys> [--pid <pid> | --window <title-or-hwnd>]
            [--text <text>]
      Send a key chord (F4, ENTER, ESC, CTRL+S, ...) or literal text via SendInput.

  screenshot [--pid <pid> | --window <title-or-hwnd>] --out <path.png>
      Capture the target window with PrintWindow (PW_RENDERFULLCONTENT),
      falling back to a screen crop. Works on main windows and modal dialogs.

  close [--pid <pid> | --window <title-or-hwnd>] [--kill] [--timeout <ms>]
      Post WM_CLOSE, or kill the process with --kill. Use --kill for MessageBox.

Global options:
  --pid <pid>            Target process id.
  --process <name>       Target process name (single match required).
  --window <title|hwnd>  Target top-level window by title substring or 0xHEX handle.
  --delay <ms>           Sleep before the command (for async UI after a click).
  --timeout <ms>         Window wait timeout (default 15000).
  --no-foreground-check  Skip the foreground guard for click commands.

Exit codes:
  0 success, 2 not found, 3 timeout, 4 usage, 5 automation failure, 6 foreground required.

Examples:
  vista-uia-cli launch artifacts\qa-stage\VISTA.Inventory\VISTA.Inventory.exe
  vista-uia-cli windows --pid 1234
  vista-uia-cli set-text txtNotes "QA test override" --pid 1234
  vista-uia-cli click-id btnRecord --pid 1234 --delay 0
  vista-uia-cli wait-window --pid 1234 --title "Manager Override"
  vista-uia-cli tree --pid 1234 --window "Manager Override" --depth 3
  vista-uia-cli set-text txtUsername manager --window "Manager Override"
  vista-uia-cli set-text txtPassword Vista2026! --window "Manager Override"
  vista-uia-cli click-id btnAuthorize --window "Manager Override"
  vista-uia-cli tree --pid 1234 --window "Manager Override" --delay 800
  vista-uia-cli screenshot --pid 1234 --window "Manager Override" --out artifacts\qa-reports\run\01-auth-rbac\manager_override_denied.png
  vista-uia-cli close --pid 1234 --kill
""";
}
