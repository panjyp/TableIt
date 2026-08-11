using System.Globalization;
using TableIt.Core.Tabulation;
using TableIt.Data.Entities;

namespace TableIt.WinForms;

/// <summary>
/// Builds a question's own base-filter string in the "code,qid,code,code,..." format
/// BaseCriteriaEvaluator understands (ported from basefilter.Frm — see
/// TableIt.Core.Tabulation.BaseCriteriaEvaluator). Unlike banner criteria, there's no
/// equals/not-equals choice — a base filter is always "respondent's answer to this question is
/// one of these codes," and the referenced question can itself be multi-response.
/// </summary>
public sealed class BaseFilterBuilderDialog : Form
{
    private readonly ComboBox _questionCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top };
    private readonly CheckedListBox _responseList = new() { Dock = DockStyle.Fill, CheckOnClick = true };
    private readonly Button _okButton = new() { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
    private readonly Button _cancelButton = new() { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };

    private readonly List<QuestionEntity> _questions;
    private List<Core.Models.ResponseCode> _currentResponses = [];

    public string ResultCriteria { get; private set; } = "";

    public BaseFilterBuilderDialog(List<QuestionEntity> questions, string? existingCriteria = null)
    {
        _questions = questions;

        Text = "Define Base Filter";
        Width = 820;
        Height = 580;
        MinimumSize = new Size(520, 400);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        Padding = new Padding(10);

        var responseGroup = new GroupBox { Text = "Include respondents whose answer is one of:", Dock = DockStyle.Fill, Padding = new Padding(8) };
        responseGroup.Controls.Add(_responseList);

        var buttonPanel = LayoutHelpers.ButtonRow(DockStyle.Bottom, FlowDirection.RightToLeft, _cancelButton, _okButton);

        Controls.Add(responseGroup);
        Controls.Add(_questionCombo);
        Controls.Add(buttonPanel);

        AcceptButton = _okButton;
        CancelButton = _cancelButton;

        _questionCombo.DataSource = questions;
        _questionCombo.DisplayMember = nameof(QuestionEntity.Qid);

        _questionCombo.SelectedIndexChanged += (_, _) => LoadResponses();
        _okButton.Click += (_, _) => BuildResult();

        LoadExisting(existingCriteria);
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
        if (string.IsNullOrWhiteSpace(existingCriteria))
        {
            return;
        }

        var fields = existingCriteria.Split(',');
        if (fields.Length < 3)
        {
            return;
        }

        var qid = fields[1];
        var question = _questions.FirstOrDefault(q => q.Qid == qid);
        if (question is null)
        {
            return;
        }

        _questionCombo.SelectedItem = question;

        var codes = fields.Skip(2)
            .Select(f => double.TryParse(f, NumberStyles.Float, CultureInfo.InvariantCulture, out var c) ? c : (double?)null)
            .Where(c => c.HasValue)
            .Select(c => c!.Value)
            .ToHashSet();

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
        if (_questionCombo.SelectedItem is not QuestionEntity question || _responseList.CheckedIndices.Count == 0)
        {
            ResultCriteria = "";
            return;
        }

        var codes = _responseList.CheckedIndices.Cast<int>().Select(i => _currentResponses[i].RespVal).ToList();
        // Matches the pattern observed in real .qst files: field[0] repeats the first code (unused by
        // BaseCriteriaEvaluator, which only reads field[1]=qid and field[2..]=codes) — see basefilter.Frm.
        ResultCriteria = $"{codes[0]},{question.Qid},{string.Join(',', codes)}";
    }
}
