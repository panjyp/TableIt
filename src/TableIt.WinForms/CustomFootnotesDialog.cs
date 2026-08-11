namespace TableIt.WinForms;

/// <summary>
/// Free-text footnote for the next report run — the WinForms equivalent of customfootnotes.Frm.
/// The legacy dialog also offers a list of canned/preset footnotes, but those live in a
/// compiled VB6 .frx resource blob with no accessible text form, so only the free-text entry
/// is ported.
/// </summary>
public sealed class CustomFootnotesDialog : Form
{
    private readonly TextBox _textBox = new() { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical };
    private readonly Button _okButton = new() { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
    private readonly Button _cancelButton = new() { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };

    public string Footnote => _textBox.Text;

    public CustomFootnotesDialog(string initialText)
    {
        Text = "Specify Footnotes";
        Width = 720;
        Height = 400;
        MinimumSize = new Size(480, 300);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        Padding = new Padding(10);

        _textBox.Text = initialText;

        var buttonPanel = LayoutHelpers.ButtonRow(DockStyle.Bottom, FlowDirection.RightToLeft, _cancelButton, _okButton);

        Controls.Add(_textBox);
        Controls.Add(LayoutHelpers.Caption("Footnote text (printed once beneath the report title):"));
        Controls.Add(buttonPanel);

        AcceptButton = _okButton;
        CancelButton = _cancelButton;
    }
}
