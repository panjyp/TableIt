using TableIt.Data.Entities;

namespace TableIt.WinForms;

/// <summary>Picks one question from a list — used by "Copy Settings From...".</summary>
public sealed class QuestionPickerDialog : Form
{
    private readonly ListBox _listBox = new() { Dock = DockStyle.Fill };
    private readonly Button _okButton = new() { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
    private readonly Button _cancelButton = new() { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };

    public QuestionEntity? SelectedQuestion { get; private set; }

    public QuestionPickerDialog(List<QuestionEntity> questions)
    {
        Text = "Select a Question";
        // Question text runs long, so this is sized wide enough to read a full "Qid: text" line
        // without horizontal scrolling.
        Width = 900;
        Height = 560;
        MinimumSize = new Size(520, 400);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        Padding = new Padding(10);

        var buttonPanel = LayoutHelpers.ButtonRow(DockStyle.Bottom, FlowDirection.RightToLeft, _cancelButton, _okButton);

        Controls.Add(_listBox);
        Controls.Add(buttonPanel);

        AcceptButton = _okButton;
        CancelButton = _cancelButton;

        foreach (var question in questions)
        {
            _listBox.Items.Add(question);
        }
        _listBox.DisplayMember = "";
        _listBox.Format += (_, e) => e.Value = $"{((QuestionEntity)e.ListItem!).Qid}: {((QuestionEntity)e.ListItem!).QText}";

        _okButton.Click += (_, _) => SelectedQuestion = _listBox.SelectedItem as QuestionEntity;
        _listBox.DoubleClick += (_, _) =>
        {
            SelectedQuestion = _listBox.SelectedItem as QuestionEntity;
            if (SelectedQuestion is not null)
            {
                DialogResult = DialogResult.OK;
            }
        };
    }
}
