namespace TableIt.WinForms;

/// <summary>
/// Shared layout primitives for the hand-coded dialogs in this project.
///
/// Every dialog here is built in code rather than with the WinForms designer, and the original
/// pass sized things with hardcoded pixel constants (<c>Height = 20</c> for a label,
/// <c>Height = 40</c> for a button row, fixed <c>ListView</c> column widths, and so on). A pixel
/// count that happens to fit at one font/DPI combination clips the text at any other, which is
/// what produced the run of "X is cut off" bugs. These helpers replace the guesses with controls
/// that measure themselves against their actual rendered content.
/// </summary>
internal static class LayoutHelpers
{
    /// <summary>
    /// A docked row of buttons that grows to whatever height its buttons actually need, instead
    /// of a fixed <c>Height</c> that clips them at larger fonts.
    /// </summary>
    public static FlowLayoutPanel ButtonRow(DockStyle dock, FlowDirection direction, params Control[] controls)
    {
        var panel = new FlowLayoutPanel
        {
            Dock = dock,
            FlowDirection = direction,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Padding = new Padding(4),
        };
        panel.Controls.AddRange(controls);
        return panel;
    }

    /// <summary>A caption label sized to its own text rather than a fixed <c>Height</c>.</summary>
    public static Label Caption(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Top,
        AutoSize = true,
        Padding = new Padding(0, 4, 0, 2),
    };

    /// <summary>
    /// Re-fits every column to whichever is wider, its content or its header text, as actually
    /// rendered. Call after populating the list.
    /// </summary>
    public static void AutoSizeColumns(ListView view)
    {
        foreach (ColumnHeader column in view.Columns)
        {
            // -1 = fit to widest item, -2 = fit to header text. Reading Width back after each
            // resolves the magic value to real pixels, so the two can be compared.
            column.Width = -2;
            var headerWidth = column.Width;

            var contentWidth = 0;
            if (view.Items.Count > 0)
            {
                column.Width = -1;
                contentWidth = column.Width;
            }

            column.Width = Math.Max(headerWidth, contentWidth) + 12; // a little breathing room
        }
    }

    /// <summary>
    /// A top-docked group box wrapping its children in a flow panel, with its height computed
    /// from what the children actually measure. A docked group box can't use <c>AutoSize</c>
    /// (docking pins its width and AutoSize then fights the dock), so the height is measured
    /// here at construction instead of being guessed with a constant.
    /// </summary>
    public static GroupBox Group(string text, FlowDirection direction, params Control[] children)
    {
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = direction,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        flow.Controls.AddRange(children);

        var group = new GroupBox
        {
            Text = text,
            Dock = DockStyle.Top,
            Padding = new Padding(8),
        };
        group.Controls.Add(flow);

        // ~ the group box's caption band, which sits outside the client padding.
        const int captionAllowance = 22;
        group.Height = flow.PreferredSize.Height + group.Padding.Vertical + captionAllowance;
        return group;
    }

    /// <summary>
    /// Grows the form so every docked child fits without clipping or scrolling: height is the
    /// sum of the top/bottom-docked children, width is the widest thing any of them contains.
    /// Clamped to the screen so the window can never open larger than the monitor.
    /// </summary>
    public static void FitFormToContents(Form form, int minWidth = 0, int minHeight = 0)
    {
        form.PerformLayout();

        var neededHeight = form.Padding.Vertical;
        var neededWidth = 0;

        foreach (Control child in form.Controls)
        {
            if (child.Dock is DockStyle.Top or DockStyle.Bottom)
            {
                neededHeight += child.Height + child.Margin.Vertical;
            }

            neededWidth = Math.Max(neededWidth, WidestDescendant(child) + child.Margin.Horizontal);
        }

        neededWidth += form.Padding.Horizontal + SystemInformation.VerticalScrollBarWidth;

        var workingArea = Screen.FromControl(form).WorkingArea;
        form.ClientSize = new Size(
            Math.Min(Math.Max(neededWidth, minWidth), workingArea.Width),
            Math.Min(Math.Max(neededHeight, minHeight), workingArea.Height));
    }

    private static int WidestDescendant(Control control)
    {
        // A container's own Width is whatever docking gave it, so it says nothing about what its
        // contents need — recurse to the leaves and measure those.
        if (control.Controls.Count == 0)
        {
            return control.PreferredSize.Width;
        }

        var widest = 0;
        foreach (Control child in control.Controls)
        {
            widest = Math.Max(widest, WidestDescendant(child) + child.Margin.Horizontal);
        }

        return widest + control.Padding.Horizontal;
    }
}
