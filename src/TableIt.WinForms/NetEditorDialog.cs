using TableIt.Core.Models;
using TableIt.Core.Tabulation;

namespace TableIt.WinForms;

/// <summary>
/// Defines nets (grouped response categories) for a multi-response question — the WinForms
/// equivalent of specnet.Frm, simplified to flat nets (no sub-net hierarchy), matching every
/// net in the real sample data (see NetListParser's doc comment).
/// </summary>
public sealed class NetEditorDialog : Form
{
    private readonly ListBox _netsBox = new() { Dock = DockStyle.Fill };
    private readonly Button _addButton = new() { Text = "Add Net...", AutoSize = true };
    private readonly Button _editButton = new() { Text = "Edit Net...", AutoSize = true };
    private readonly Button _deleteButton = new() { Text = "Delete Net", AutoSize = true };
    private readonly Button _saveButton = new() { Text = "Save", DialogResult = DialogResult.OK, AutoSize = true };
    private readonly Button _cancelButton = new() { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };

    private readonly List<ResponseCode> _responses;
    private readonly List<(string NetText, List<double> Codes)> _nets = [];

    public string ResultNetList { get; private set; } = "";
    public int ResultNumNets { get; private set; }

    public NetEditorDialog(string qid, string respList, string existingNetList, int existingNumNets)
    {
        _responses = ResponseListParser.Parse(respList);

        Text = $"Edit Nets — {qid}";
        Width = 820;
        Height = 560;
        MinimumSize = new Size(520, 380);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        Padding = new Padding(10);

        // AutoSize rather than Width = 140: the side buttons ("Delete Net") size themselves, and
        // a fixed panel width clips them once the system font is larger than assumed.
        var sidePanel = LayoutHelpers.ButtonRow(DockStyle.Right, FlowDirection.TopDown, _addButton, _editButton, _deleteButton);

        var buttonPanel = LayoutHelpers.ButtonRow(DockStyle.Bottom, FlowDirection.RightToLeft, _cancelButton, _saveButton);

        Controls.Add(_netsBox);
        Controls.Add(sidePanel);
        Controls.Add(buttonPanel);

        AcceptButton = null;
        CancelButton = _cancelButton;

        _addButton.Click += (_, _) => AddNet();
        _editButton.Click += (_, _) => EditNet();
        _deleteButton.Click += (_, _) => DeleteNet();
        _saveButton.Click += (_, _) => Save();

        if (existingNumNets > 0)
        {
            var parsed = NetListParser.Parse(existingNetList, existingNumNets, _responses);
            foreach (var net in parsed)
            {
                _nets.Add((net.NetText.Trim(), net.Members.Select(m => m.RespVal).ToList()));
            }
        }

        RefreshList();
    }

    private void RefreshList()
    {
        _netsBox.Items.Clear();
        foreach (var (netText, codes) in _nets)
        {
            _netsBox.Items.Add($"{netText} ({codes.Count} codes)");
        }
    }

    private void AddNet()
    {
        using var dialog = new NetMemberPickerDialog(_responses, "", []);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _nets.Add((dialog.NetText, dialog.SelectedCodes));
            RefreshList();
        }
    }

    private void EditNet()
    {
        if (_netsBox.SelectedIndex < 0)
        {
            return;
        }

        var index = _netsBox.SelectedIndex;
        var (netText, codes) = _nets[index];
        using var dialog = new NetMemberPickerDialog(_responses, netText, codes);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _nets[index] = (dialog.NetText, dialog.SelectedCodes);
            RefreshList();
        }
    }

    private void DeleteNet()
    {
        if (_netsBox.SelectedIndex < 0)
        {
            return;
        }

        _nets.RemoveAt(_netsBox.SelectedIndex);
        RefreshList();
    }

    private void Save()
    {
        var emptyNetIndex = _nets.FindIndex(n => n.Codes.Count == 0);
        if (emptyNetIndex >= 0)
        {
            MessageBox.Show(this, $"Net \"{_nets[emptyNetIndex].NetText}\" has no response codes assigned. Add at least one code or delete it before saving.",
                "Empty net", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            DialogResult = DialogResult.None;
            return;
        }

        var nets = _nets.Select((n, i) => new Net
        {
            Index = i + 1,
            NetType = 1,
            NetText = n.NetText,
            Members = { },
        }).ToList();

        for (var i = 0; i < nets.Count; i++)
        {
            foreach (var code in _nets[i].Codes)
            {
                var response = _responses.FirstOrDefault(r => r.RespVal == code);
                if (response is not null)
                {
                    nets[i].Members.Add(response);
                }
            }
        }

        ResultNetList = NetListWriter.Write(nets);
        ResultNumNets = nets.Count;
    }
}
