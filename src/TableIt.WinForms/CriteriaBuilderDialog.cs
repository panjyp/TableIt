using System.Globalization;
using TableIt.Core.Tabulation;
using TableIt.Data.Entities;

namespace TableIt.WinForms;

/// <summary>
/// Builds a banner-column criteria string in the "QID = code label|code label|..." / "QID &lt;&gt;
/// ..." / "ALL" format that CriteriaEvaluator understands (ported from the real .ban files —
/// see TableIt.Core.Tabulation.CriteriaEvaluator). This covers the same subset CriteriaEvaluator
/// evaluates: a single primary set, no derived-set AND/OR/AND NOT combinations.
/// </summary>
public sealed class CriteriaBuilderDialog : Form
{
    private readonly CheckBox _allCheckBox = new() { Text = "Match all respondents (ALL)", AutoSize = true };
    private readonly ComboBox _questionCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top };
    private readonly CheckedListBox _responseList = new() { Dock = DockStyle.Fill, CheckOnClick = true };
    private readonly RadioButton _equalsRadio = new() { Text = "Respondent's answer is one of the checked codes", Checked = true, AutoSize = true };
    private readonly RadioButton _notEqualsRadio = new() { Text = "Respondent's answer is none of the checked codes", AutoSize = true };
    private readonly Button _okButton = new() { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
    private readonly Button _cancelButton = new() { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };

    private readonly List<QuestionEntity> _questions;
    private List<Core.Models.ResponseCode> _currentResponses = [];

    public string ResultCriteria { get; private set; } = "ALL";

    public CriteriaBuilderDialog(List<QuestionEntity> questions, string? existingCriteria = null)
    {
        _questions = questions;

        Text = "Define Criteria";
        // The radio captions ("Respondent's answer is none of the checked codes") and the
        // response rows are both long, so this is sized to show them without wrapping.
        Width = 860;
        Height = 620;
        MinimumSize = new Size(560, 440);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        Padding = new Padding(10);

        // Was Height = 50 with AutoSize = false, which clipped the second radio button whenever
        // the system font was larger than the value assumed.
        var operatorPanel = LayoutHelpers.ButtonRow(DockStyle.Top, FlowDirection.TopDown, _equalsRadio, _notEqualsRadio);

        var responseGroup = new GroupBox { Text = "Response codes", Dock = DockStyle.Fill, Padding = new Padding(8) };
        responseGroup.Controls.Add(_responseList);

        var buttonPanel = LayoutHelpers.ButtonRow(DockStyle.Bottom, FlowDirection.RightToLeft, _cancelButton, _okButton);

        Controls.Add(responseGroup);
        Controls.Add(operatorPanel);
        Controls.Add(_questionCombo);
        Controls.Add(buttonPanel);
        Controls.Add(_allCheckBox);
        _allCheckBox.Dock = DockStyle.Top;

        AcceptButton = _okButton;
        CancelButton = _cancelButton;

        _questionCombo.DataSource = questions;
        _questionCombo.DisplayMember = nameof(QuestionEntity.Qid);

        _allCheckBox.CheckedChanged += (_, _) => UpdateEnabled();
        _questionCombo.SelectedIndexChanged += (_, _) => LoadResponses();
        _okButton.Click += (_, _) => BuildResult();

        LoadExisting(existingCriteria);
        UpdateEnabled();
    }

    private void UpdateEnabled()
    {
        var enabled = !_allCheckBox.Checked;
        _questionCombo.Enabled = enabled;
        _responseList.Enabled = enabled;
        _equalsRadio.Enabled = enabled;
        _notEqualsRadio.Enabled = enabled;
    }

    private void LoadResponses()
    {
        _responseList.Items.Clear();
        if (_questionCombo.SelectedItem is not QuestionEntity question)
        {
            _currentResponses = [];
            return;
        }

        _currentResponses = ResponseListParser.Parse(question.RespList);
        foreach (var response in _currentResponses)
        {
            _responseList.Items.Add($"{response.RespVal} — {response.RespText}");
        }
    }

    private void LoadExisting(string? existingCriteria)
    {
        var trimmed = existingCriteria?.Trim() ?? "";
        if (trimmed.Length == 0 || trimmed.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            _allCheckBox.Checked = true;
            return;
        }

        var eqPos = trimmed.IndexOf(" = ", StringComparison.Ordinal);
        var nePos = trimmed.IndexOf(" <> ", StringComparison.Ordinal);
        string op;
        string qid;
        string codesText;
        if (eqPos >= 0 && (nePos < 0 || eqPos < nePos))
        {
            op = "=";
            qid = trimmed[..eqPos].Trim();
            codesText = trimmed[(eqPos + 3)..];
        }
        else if (nePos >= 0)
        {
            op = "<>";
            qid = trimmed[..nePos].Trim();
            codesText = trimmed[(nePos + 4)..];
        }
        else
        {
            _allCheckBox.Checked = true;
            return;
        }

        var question = _questions.FirstOrDefault(q => q.Qid == qid);
        if (question is null)
        {
            _allCheckBox.Checked = true;
            return;
        }

        _questionCombo.SelectedItem = question;
        (op == "=" ? _equalsRadio : _notEqualsRadio).Checked = true;

        var delimiter = op == "=" ? '|' : ',';
        var codes = new HashSet<double>();
        foreach (var segment in codesText.Split(delimiter))
        {
            var spaceIndex = segment.Trim().IndexOf(' ');
            var token = spaceIndex > 0 ? segment.Trim()[..spaceIndex] : segment.Trim();
            if (double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var code))
            {
                codes.Add(code);
            }
        }

        for (var i = 0; i < _currentResponses.Count; i++)
        {
            if (codes.Contains(_currentResponses[i].RespVal))
            {
                _responseList.SetItemChecked(i, true);
            }
        }
    }

    private void BuildResult()
    {
        if (_allCheckBox.Checked || _questionCombo.SelectedItem is not QuestionEntity question || _responseList.CheckedIndices.Count == 0)
        {
            ResultCriteria = CriteriaStringBuilder.All;
            return;
        }

        var codes = _responseList.CheckedIndices.Cast<int>().Select(i => _currentResponses[i]);
        ResultCriteria = CriteriaStringBuilder.Build(question.Qid, codes, equals: _equalsRadio.Checked);
    }
}
