namespace TableIt.WinForms;

/// <summary>A minimal single-line text input dialog — WinForms has no built-in InputBox.</summary>
public sealed class TextPromptDialog : Form
{
    private readonly TextBox _textBox = new() { Dock = DockStyle.Top };

    public string Value => _textBox.Text;

    public TextPromptDialog(string title, string label, string initialValue = "")
    {
        Text = title;
        Width = 560;
        Height = 200;
        MinimumSize = new Size(420, 190);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        Padding = new Padding(10);

        var labelControl = LayoutHelpers.Caption(label);
        _textBox.Text = initialValue;

        var okButton = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
        var cancelButton = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        var buttonPanel = LayoutHelpers.ButtonRow(DockStyle.Bottom, FlowDirection.RightToLeft, cancelButton, okButton);

        Controls.Add(_textBox);
        Controls.Add(labelControl);
        Controls.Add(buttonPanel);

        AcceptButton = okButton;
        CancelButton = cancelButton;
    }

    public static string? Show(IWin32Window owner, string title, string label, string initialValue = "")
    {
        using var dialog = new TextPromptDialog(title, label, initialValue);
        return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.Value : null;
    }
}
