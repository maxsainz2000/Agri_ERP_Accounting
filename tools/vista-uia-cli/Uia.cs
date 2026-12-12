using System.Drawing;
using System.Drawing.Imaging;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;

namespace VistaUiaCli;

internal static class Uia
{
    public static UIA3Automation Create() => new();

    public static AutomationElement WindowElement(UIA3Automation automation, IntPtr hwnd)
    {
        AutomationElement? element = automation.FromHandle(hwnd);
        if (element is null)
        {
            throw new CliException(5, "UIA_FAILED", $"UIA returned no element for window {hwnd}.");
        }

        return element;
    }

    public static AutomationElement FindById(AutomationElement root, string automationId, int nth = 0)
    {
        AutomationElement[] matches = root.FindAllDescendants(cf => cf.ByAutomationId(automationId));
        if (matches.Length == 0)
        {
            if (string.Equals(root.AutomationId, automationId, StringComparison.Ordinal))
            {
                return root;
            }

            throw new CliException(2, "ELEMENT_NOT_FOUND", $"No element with AutomationId '{automationId}'.");
        }

        if (nth < 0 || nth >= matches.Length)
        {
            throw new CliException(2, "ELEMENT_NOT_FOUND", $"AutomationId '{automationId}' has {matches.Length} match(es); nth={nth} is out of range.");
        }

        return matches[nth];
    }

    public static object DescribeElement(AutomationElement element)
    {
        Rectangle rect = SafeRect(element);
        return new
        {
            automationId = element.AutomationId,
            name = element.Name,
            controlType = element.ControlType.ToString(),
            className = element.ClassName,
            bounds = new { x = rect.X, y = rect.Y, width = rect.Width, height = rect.Height },
            enabled = element.IsEnabled,
            offscreen = element.IsOffscreen,
            value = SafeValue(element),
            toggleState = SafeToggle(element),
            selected = SafeSelected(element),
        };
    }

    public static object DumpTree(AutomationElement element, int depth, int maxDepth)
    {
        Rectangle rect = SafeRect(element);
        var node = new Dictionary<string, object?>
        {
            ["automationId"] = element.AutomationId,
            ["name"] = element.Name,
            ["controlType"] = element.ControlType.ToString(),
            ["className"] = element.ClassName,
            ["bounds"] = new { x = rect.X, y = rect.Y, width = rect.Width, height = rect.Height },
            ["enabled"] = element.IsEnabled,
            ["offscreen"] = element.IsOffscreen,
        };

        string? value = SafeValue(element);
        if (value is not null)
        {
            node["value"] = value;
        }

        string? toggle = SafeToggle(element);
        if (toggle is not null)
        {
            node["toggleState"] = toggle;
        }

        bool? selected = SafeSelected(element);
        if (selected.HasValue)
        {
            node["selected"] = selected.Value;
        }

        if (maxDepth <= 0 || depth < maxDepth)
        {
            var children = new List<object>();
            try
            {
                foreach (AutomationElement child in element.FindAllChildren())
                {
                    children.Add(DumpTree(child, depth + 1, maxDepth));
                }
            }
            catch
            {
                // A virtualized or transient child can disappear mid-walk; keep the partial tree.
            }

            node["children"] = children;
        }

        return node;
    }

    public static (List<string> Controls, bool Truncated) DumpCompactControls(
        AutomationElement root,
        int maxDepth,
        string? match,
        int maxItems)
    {
        var results = new List<string>();
        bool truncated = false;

        void Walk(AutomationElement el, int depth)
        {
            if (results.Count >= maxItems)
            {
                truncated = true;
                return;
            }

            string id = string.Empty;
            string name = string.Empty;
            string typeName = string.Empty;
            ControlType controlType = ControlType.Unknown;
            string? value = null;
            string? toggle = null;
            bool? selected = null;
            bool enabled = true;
            bool offscreen = false;

            try
            {
                id = el.AutomationId ?? string.Empty;
                name = el.Name ?? string.Empty;
                controlType = el.ControlType;
                typeName = controlType.ToString();
                value = SafeValue(el);
                toggle = SafeToggle(el);
                selected = SafeSelected(el);
                enabled = el.IsEnabled;
                offscreen = el.IsOffscreen;
            }
            catch
            {
                // Transient or virtualized element; skip emitting and continue.
            }

            bool isStructural = controlType is ControlType.Pane
                or ControlType.Group
                or ControlType.ScrollBar
                or ControlType.Thumb
                or ControlType.TitleBar
                or ControlType.MenuBar
                or ControlType.Header
                or ControlType.HeaderItem;

            bool hasContent = !string.IsNullOrEmpty(id)
                || !string.IsNullOrEmpty(name)
                || !string.IsNullOrEmpty(value);

            if (hasContent && (!isStructural || !string.IsNullOrEmpty(id)))
            {
                bool isMatch = string.IsNullOrWhiteSpace(match)
                    || id.Contains(match, StringComparison.OrdinalIgnoreCase)
                    || name.Contains(match, StringComparison.OrdinalIgnoreCase)
                    || typeName.Contains(match, StringComparison.OrdinalIgnoreCase)
                    || (value is not null && value.Contains(match, StringComparison.OrdinalIgnoreCase));

                if (isMatch)
                {
                    string cleanName = TruncateInline(name, 100);
                    var parts = new List<string> { $"{id} | {typeName} | {cleanName}" };

                    if (!string.IsNullOrEmpty(value) && !string.Equals(value, name, StringComparison.Ordinal))
                    {
                        parts.Add($"value=\"{TruncateInline(value, 100)}\"");
                    }

                    if (!enabled)
                    {
                        parts.Add("disabled");
                    }

                    if (offscreen)
                    {
                        parts.Add("offscreen");
                    }

                    if (toggle is not null)
                    {
                        parts.Add($"toggle={toggle}");
                    }

                    if (selected == true)
                    {
                        parts.Add("selected");
                    }

                    results.Add(string.Join(" | ", parts));
                    if (results.Count >= maxItems)
                    {
                        truncated = true;
                        return;
                    }
                }
            }

            if (maxDepth <= 0 || depth < maxDepth)
            {
                try
                {
                    foreach (AutomationElement child in el.FindAllChildren())
                    {
                        Walk(child, depth + 1);
                        if (truncated)
                        {
                            return;
                        }
                    }
                }
                catch
                {
                    // A virtualized or transient child can disappear mid-walk; keep partial results.
                }
            }
        }

        Walk(root, 0);
        return (results, truncated);
    }

    private static string TruncateInline(string text, int maxLen)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        string singleLine = text.Replace("\r", " ").Replace("\n", " ").Trim();
        return singleLine.Length <= maxLen ? singleLine : singleLine[..(maxLen - 3)] + "...";
    }

    public static void ClickElement(AutomationElement element, IntPtr hwnd, bool doubleClick, bool requireForeground)
    {
        Rectangle rect = SafeRect(element);
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            throw new CliException(2, "ELEMENT_NOT_VISIBLE", $"Element '{element.AutomationId}' has no clickable bounds.");
        }

        int x = rect.X + (rect.Width / 2);
        int y = rect.Y + (rect.Height / 2);
        if (requireForeground && !Native.EnsureForeground(hwnd))
        {
            throw new CliException(6, "FOREGROUND_REQUIRED", $"Window {hwnd} is not foreground; refusing to send input.");
        }

        Native.MouseClick(x, y, doubleClick);
    }

    public static void SetText(AutomationElement element, string text)
    {
        try
        {
            var valuePattern = element.Patterns.Value.PatternOrDefault;
            if (valuePattern is not null && !valuePattern.IsReadOnly.ValueOrDefault)
            {
                valuePattern.SetValue(text);
                return;
            }
        }
        catch
        {
            // Fall through to focus + keyboard.
        }

        element.Focus();
        Native.SendKeyChord("CTRL+A");
        Native.SendText(text);
    }

    public static string SelectComboItem(AutomationElement element, string text)
    {
        try
        {
            element.AsComboBox().Select(text);
            return "selection-pattern";
        }
        catch
        {
            // Fall through.
        }

        try
        {
            var valuePattern = element.Patterns.Value.PatternOrDefault;
            if (valuePattern is not null && !valuePattern.IsReadOnly.ValueOrDefault)
            {
                valuePattern.SetValue(text);
                return "value-pattern";
            }
        }
        catch
        {
            // Fall through.
        }

        var expand = element.Patterns.ExpandCollapse.PatternOrDefault;
        if (expand is not null)
        {
            expand.Expand();
            try
            {
                AutomationElement[] items = element.FindAllDescendants(cf => cf.ByControlType(ControlType.ListItem));
                AutomationElement? match = items.FirstOrDefault(i => string.Equals(i.Name, text, StringComparison.OrdinalIgnoreCase));
                if (match is not null)
                {
                    var selection = match.Patterns.SelectionItem.PatternOrDefault;
                    if (selection is not null)
                    {
                        selection.Select();
                        expand.Collapse();
                        return "list-item";
                    }
                }
            }
            finally
            {
                try
                {
                    expand.Collapse();
                }
                catch
                {
                    // Ignore collapse failures after a successful selection.
                }
            }
        }

        throw new CliException(2, "ITEM_NOT_FOUND", $"Could not select '{text}'.");
    }

    public static object DoubleClickGridRow(
        AutomationElement gridElement,
        int rowIndex,
        string? match,
        int column,
        IntPtr hwnd,
        bool requireForeground)
    {
        try
        {
            Grid grid = gridElement.AsGrid();
            int row = rowIndex >= 0 ? rowIndex : FindGridRowByText(grid, match);
            if (row < 0 || row >= grid.RowCount)
            {
                throw new CliException(2, "ROW_NOT_FOUND", $"Row {row} is out of range (RowCount={grid.RowCount}).");
            }

            GridRow rowElement = grid.Rows[row];
            GridCell[] cells = rowElement.Cells;
            if (cells.Length == 0)
            {
                throw new CliException(2, "ROW_NOT_FOUND", $"Row {row} has no cells.");
            }

            GridCell cell = cells[Math.Clamp(column, 0, cells.Length - 1)];
            Rectangle rect = SafeRect(cell);
            if (rect.Width <= 0 || rect.Height <= 0)
            {
                rect = SafeRect(rowElement);
            }

            if (rect.Width <= 0 || rect.Height <= 0)
            {
                throw new CliException(2, "ROW_NOT_VISIBLE", $"Row {row} has no clickable bounds.");
            }

            if (requireForeground && !Native.EnsureForeground(hwnd))
            {
                throw new CliException(6, "FOREGROUND_REQUIRED", "Window is not foreground; refusing to send input.");
            }

            Native.MouseClick(rect.X + (rect.Width / 2), rect.Y + (rect.Height / 2), doubleClick: true);
            return new
            {
                row,
                column,
                cell = cell.Value,
                bounds = new { x = rect.X, y = rect.Y, width = rect.Width, height = rect.Height },
                strategy = "grid-pattern",
            };
        }
        catch (CliException)
        {
            throw;
        }
        catch
        {
            // Fall through to DataGridView / DataItem strategies.
        }

        try
        {
            FlaUI.Core.AutomationElements.DataGridView grid = gridElement.AsDataGridView();
            FlaUI.Core.AutomationElements.DataGridViewRow[] rows = grid.Rows;
            int row = rowIndex >= 0 ? rowIndex : FindDataGridRowByText(rows, match);
            if (row < 0 || row >= rows.Length)
            {
                throw new CliException(2, "ROW_NOT_FOUND", $"Row {row} is out of range (Rows={rows.Length}).");
            }

            FlaUI.Core.AutomationElements.DataGridViewRow rowElement = rows[row];
            FlaUI.Core.AutomationElements.DataGridViewCell[] cells = rowElement.Cells;
            if (cells.Length == 0)
            {
                throw new CliException(2, "ROW_NOT_FOUND", $"Row {row} has no cells.");
            }

            FlaUI.Core.AutomationElements.DataGridViewCell cell = cells[Math.Clamp(column, 0, cells.Length - 1)];
            Rectangle rect = SafeRect(cell);
            if (rect.Width <= 0 || rect.Height <= 0)
            {
                rect = SafeRect(rowElement);
            }

            if (rect.Width <= 0 || rect.Height <= 0)
            {
                throw new CliException(2, "ROW_NOT_VISIBLE", $"Row {row} has no clickable bounds.");
            }

            if (requireForeground && !Native.EnsureForeground(hwnd))
            {
                throw new CliException(6, "FOREGROUND_REQUIRED", "Window is not foreground; refusing to send input.");
            }

            Native.MouseClick(rect.X + (rect.Width / 2), rect.Y + (rect.Height / 2), doubleClick: true);
            return new
            {
                row,
                column,
                cell = cell.Value,
                bounds = new { x = rect.X, y = rect.Y, width = rect.Width, height = rect.Height },
                strategy = "datagridview",
            };
        }
        catch (CliException)
        {
            throw;
        }
        catch
        {
            // Fall through to DataItem strategy.
        }

        AutomationElement[] items = gridElement.FindAllDescendants(cf => cf.ByControlType(ControlType.DataItem));
        if (items.Length == 0)
        {
            throw new CliException(2, "GRID_UNSUPPORTED", "Grid exposes neither GridPattern, DataGridView, nor DataItem rows.");
        }

        int itemIndex = rowIndex >= 0 ? rowIndex : FindItemByText(items, match);
        if (itemIndex < 0 || itemIndex >= items.Length)
        {
            throw new CliException(2, "ROW_NOT_FOUND", $"Row {itemIndex} is out of range (DataItems={items.Length}).");
        }

        Rectangle itemRect = SafeRect(items[itemIndex]);
        if (itemRect.Width <= 0 || itemRect.Height <= 0)
        {
            throw new CliException(2, "ROW_NOT_VISIBLE", $"Row {itemIndex} has no clickable bounds.");
        }

        if (requireForeground && !Native.EnsureForeground(hwnd))
        {
            throw new CliException(6, "FOREGROUND_REQUIRED", "Window is not foreground; refusing to send input.");
        }

        Native.MouseClick(itemRect.X + (itemRect.Width / 2), itemRect.Y + (itemRect.Height / 2), doubleClick: true);
        return new
        {
            row = itemIndex,
            column,
            bounds = new { x = itemRect.X, y = itemRect.Y, width = itemRect.Width, height = itemRect.Height },
            strategy = "dataitem",
        };
    }

    public static object Capture(IntPtr hwnd, string outputPath)
    {
        Native.RECT rect = Windows.GetRect(hwnd);
        int width = rect.Right - rect.Left;
        int height = rect.Bottom - rect.Top;
        if (width <= 0 || height <= 0)
        {
            throw new CliException(2, "WINDOW_NOT_VISIBLE", "Window has no capturable size.");
        }

        string fullPath = Path.GetFullPath(outputPath);
        string? directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            IntPtr hdc = graphics.GetHdc();
            bool printed;
            try
            {
                printed = Native.PrintWindow(hwnd, hdc, Native.PW_RENDERFULLCONTENT);
            }
            finally
            {
                graphics.ReleaseHdc(hdc);
            }

            if (!printed)
            {
                graphics.CopyFromScreen(rect.Left, rect.Top, 0, 0, new Size(width, height));
            }
        }

        bitmap.Save(fullPath, ImageFormat.Png);
        return new
        {
            path = fullPath,
            width,
            height,
            hwnd = hwnd.ToInt64(),
            hwndHex = "0x" + hwnd.ToInt64().ToString("X"),
        };
    }

    private static int FindGridRowByText(Grid grid, string? match)
    {
        if (string.IsNullOrWhiteSpace(match))
        {
            return 0;
        }

        for (int i = 0; i < grid.RowCount; i++)
        {
            GridCell[] cells = grid.Rows[i].Cells;
            foreach (GridCell cell in cells)
            {
                string text = cell.Value ?? cell.Name ?? string.Empty;
                if (text.Contains(match, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
        }

        throw new CliException(2, "ROW_NOT_FOUND", $"No grid row contains '{match}'.");
    }

    private static int FindDataGridRowByText(FlaUI.Core.AutomationElements.DataGridViewRow[] rows, string? match)
    {
        if (string.IsNullOrWhiteSpace(match))
        {
            return 0;
        }

        for (int i = 0; i < rows.Length; i++)
        {
            foreach (FlaUI.Core.AutomationElements.DataGridViewCell cell in rows[i].Cells)
            {
                string text = cell.Value ?? cell.Name ?? string.Empty;
                if (text.Contains(match, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
        }

        throw new CliException(2, "ROW_NOT_FOUND", $"No DataGridView row contains '{match}'.");
    }

    private static int FindItemByText(AutomationElement[] items, string? match)
    {
        if (string.IsNullOrWhiteSpace(match))
        {
            return 0;
        }

        for (int i = 0; i < items.Length; i++)
        {
            if ((items[i].Name ?? string.Empty).Contains(match, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        throw new CliException(2, "ROW_NOT_FOUND", $"No DataItem row contains '{match}'.");
    }

    private static Rectangle SafeRect(AutomationElement element)
    {
        try
        {
            return element.BoundingRectangle;
        }
        catch
        {
            return Rectangle.Empty;
        }
    }

    private static string? SafeValue(AutomationElement element)
    {
        try
        {
            return element.Patterns.Value.PatternOrDefault?.Value.ValueOrDefault;
        }
        catch
        {
            return null;
        }
    }

    private static string? SafeToggle(AutomationElement element)
    {
        try
        {
            return element.Patterns.Toggle.PatternOrDefault?.ToggleState.ValueOrDefault.ToString();
        }
        catch
        {
            return null;
        }
    }

    private static bool? SafeSelected(AutomationElement element)
    {
        try
        {
            return element.Patterns.SelectionItem.PatternOrDefault?.IsSelected.ValueOrDefault;
        }
        catch
        {
            return null;
        }
    }
}
