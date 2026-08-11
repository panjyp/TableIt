using TableIt.Core.Models;

namespace TableIt.WinForms;

/// <summary>Picks a net's label and member response codes — used by NetEditorDialog for add/edit.</summary>
public sealed class NetMemberPickerDialog : Form
{
    private readonly TextBox _netTextBox = new() { Dock = DockStyle.Top };
    private readonly CheckedListBox _responseList = new() { Dock = DockStyle.Fill, CheckOnClick = true };
    private readonly Button _okButton = new() { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
    private readonly Button _cancelButton = new() { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };

    private readonly List<ResponseCode> _responses;

    public string NetText { get; private set; } = "";
    public List<double> SelectedCodes { get; private set; } = [];

    public NetMemberPickerDialog(List<ResponseCode> responses, string initialText, List<double> initialCodes)
    {
        _responses = responses;

        Text = "Net";
        // Member rows read "<code> — <full response text>", which is routinely long.
        Width = 760;
        Height = 560;
        MinimumSize = new Size(460, 380);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        Padding = new Padding(10);

        var label = LayoutHelpers.Caption("Net label:");
        _netTextBox.Text = initialText;

        var responseGroup = new GroupBox { Text = "Members", Dock = DockStyle.Fill, Padding = new Padding(8) };
        responseGroup.Controls.Add(_responseList);

        var buttonPanel = LayoutHelpers.ButtonRow(DockStyle.Bottom, FlowDirection.RightToLeft, _cancelButton, _okButton);

        Controls.Add(responseGroup);
        Controls.Add(_netTextBox);
        Controls.Add(label);
        Controls.Add(buttonPanel);

        AcceptButton = _okButton;
        CancelButton = _cancelButton;

        foreach (var response in responses)
        {
            var index = _responseList.Items.Add($"{response.RespVal} — {response.RespText}");
            if (initialCodes.Contains(response.RespVal))
            {
                _responseList.SetItemChecked(index, true);
            }
        }

        _okButton.Click += (_, _) =>
        {
            NetText = _netTextBox.Text.Trim();
            SelectedCodes = _responseList.CheckedIndices.Cast<int>().Select(i => _responses[i].RespVal).ToList();
        };
    }
}
