using TableIt.Data;
using TableIt.Data.Entities;

namespace TableIt.WinForms;

/// <summary>
/// Edits a question's stat display and significance-testing options plus its base filter — the
/// WinForms equivalent of the stat-options frame in qsetup.Frm (mirrored by frmGroupParam for
/// question groups) and basefilter.Frm. Not a full qsetup replacement: response codes, nets,
/// and display order aren't editable here yet.
/// </summary>
public sealed class QuestionOptionsDialog : Form
{
    private readonly CheckBox _showMean = new() { Text = "Show Mean", AutoSize = true };
    private readonly CheckBox _showMedian = new() { Text = "Show Median", AutoSize = true };
    private readonly CheckBox _showStdev = new() { Text = "Show Std Dev", AutoSize = true };
    private readonly CheckBox _showStdErr = new() { Text = "Show Std Err", AutoSize = true };
    private readonly CheckBox _showCv = new() { Text = "Show CV%", AutoSize = true };
    private readonly CheckBox _showVariance = new() { Text = "Show Variance", AutoSize = true };
    private readonly CheckBox _percent = new() { Text = "Show as percentages (not raw counts)", AutoSize = true };
    private readonly CheckBox _meanDiff = new() { Text = "Test significance of mean differences", AutoSize = true };
    private readonly CheckBox _propDiffCol = new() { Text = "Test significance of proportion differences", AutoSize = true };
    private readonly CheckBox _dkIn = new() { Text = "Include Don't Know in base", AutoSize = true };
    private readonly CheckBox _refIn = new() { Text = "Include Refused in base", AutoSize = true };

    private readonly RadioButton _conf95 = new() { Text = "95%", AutoSize = true, Checked = true };
    private readonly RadioButton _conf90 = new() { Text = "90%", AutoSize = true };
    private readonly RadioButton _conf85 = new() { Text = "85%", AutoSize = true };

    private readonly RadioButton _baseAll = new() { Text = "All respondents", AutoSize = true, Checked = true };
    private readonly RadioButton _baseFilter = new() { Text = "Filtered by another question's answer", AutoSize = true };
    private readonly Label _baseFilterSummary = new() { Text = "(none)", AutoSize = true };
    private readonly Button _editBaseFilterButton = new() { Text = "Edit Base Filter...", AutoSize = true };
    private readonly Button _editNetsButton = new() { Text = "Edit Nets...", AutoSize = true };

    private readonly Button _copyFromButton = new() { Text = "Copy Settings From...", AutoSize = true };
    private readonly Button _okButton = new() { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
    private readonly Button _cancelButton = new() { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };

    private readonly TableItDbContext _db;
    private readonly QuestionEntity _question;
    private readonly List<QuestionEntity> _allQuestions;
    private string _baseCriteria;
    private string _netList;
    private int _numNets;

    public QuestionOptionsDialog(TableItDbContext db, QuestionEntity question, List<QuestionEntity> allQuestions)
    {
        _db = db;
        _question = question;
        _allQuestions = allQuestions;
        _baseCriteria = question.BaseCriteria;
        _netList = question.NetList;
        _numNets = question.NumNets;

        Text = $"Question Options — {question.Qid}";
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        Padding = new Padding(10);

        var copyFlow = LayoutHelpers.ButtonRow(DockStyle.Top, FlowDirection.LeftToRight, _copyFromButton);

        // Each group box measures its own contents rather than carrying a hardcoded Height.
        var statsGroup = LayoutHelpers.Group("Statistics", FlowDirection.TopDown,
            _showMean, _showMedian, _showStdev, _showStdErr, _showCv, _showVariance, _percent);

        var sigGroup = LayoutHelpers.Group("Significance testing", FlowDirection.TopDown,
            _meanDiff, _propDiffCol);

        var confGroup = LayoutHelpers.Group("Confidence level", FlowDirection.LeftToRight,
            _conf95, _conf90, _conf85);

        var dkRefFlow = LayoutHelpers.ButtonRow(DockStyle.Top, FlowDirection.LeftToRight, _dkIn, _refIn);

        var baseGroup = LayoutHelpers.Group("Base", FlowDirection.TopDown,
            _baseAll, _baseFilter, _baseFilterSummary, _editBaseFilterButton);

        _editNetsButton.Enabled = question.QType != 0;
        _editNetsButton.Text = question.QType == 0 ? "Edit Nets (single-response question)" : "Edit Nets...";
        var netsFlow = LayoutHelpers.ButtonRow(DockStyle.Top, FlowDirection.LeftToRight, _editNetsButton);

        var buttonPanel = LayoutHelpers.ButtonRow(DockStyle.Bottom, FlowDirection.RightToLeft, _cancelButton, _okButton);

        Controls.Add(baseGroup);
        Controls.Add(netsFlow);
        Controls.Add(dkRefFlow);
        Controls.Add(confGroup);
        Controls.Add(sigGroup);
        Controls.Add(statsGroup);
        Controls.Add(copyFlow);
        Controls.Add(buttonPanel);

        // Size the window to what the controls above actually measure, rather than to a guessed
        // Width/Height that then clips them. Several captions here are full sentences ("Test
        // significance of proportion differences"), so the width comes out of the content too.
        LayoutHelpers.FitFormToContents(this, minWidth: 520);

        // FitFormToContents clamps to the screen, so on a short display the content can still be
        // taller than the window — scrolling is the fallback that keeps it reachable.
        AutoScroll = true;
        MinimumSize = new Size(Math.Min(Width, 640), Math.Min(Height, 600));

        AcceptButton = _okButton;
        CancelButton = _cancelButton;

        _copyFromButton.Click += (_, _) => CopySettingsFrom();
        _editBaseFilterButton.Click += (_, _) => EditBaseFilter();
        _editNetsButton.Click += (_, _) => EditNets();
        _baseAll.CheckedChanged += (_, _) => UpdateBaseFilterEnabled();
        _okButton.Click += (_, _) => Save();

        LoadFromQuestion();
        UpdateBaseFilterEnabled();
    }

    private void LoadFromQuestion()
    {
        _showMean.Checked = _question.ShowMean;
        _showMedian.Checked = _question.ShowMedian;
        _showStdev.Checked = _question.ShowStdev;
        _showStdErr.Checked = _question.ShowStdErr;
        _showCv.Checked = _question.ShowCv;
        _showVariance.Checked = _question.ShowVariance;
        _percent.Checked = _question.Percent;
        _meanDiff.Checked = _question.MeanDiff;
        _propDiffCol.Checked = _question.PropDiffCol;
        _dkIn.Checked = _question.DkIn;
        _refIn.Checked = _question.RefIn;

        (_question.StatConf switch { 1 => _conf90, 2 => _conf85, _ => _conf95 }).Checked = true;

        _baseFilter.Checked = _question.BaseType == 3;
        _baseAll.Checked = _question.BaseType != 3;
        UpdateBaseFilterSummary();
    }

    private void UpdateBaseFilterEnabled()
    {
        _baseFilter.Checked = !_baseAll.Checked;
        _editBaseFilterButton.Enabled = _baseFilter.Checked;
    }

    private void UpdateBaseFilterSummary()
    {
        _baseFilterSummary.Text = string.IsNullOrWhiteSpace(_baseCriteria) ? "(none defined)" : _baseCriteria;
    }

    /// <summary>
    /// Ported from dupquest.Frm's "Make This Question Like..." — copies stat display,
    /// significance-testing, confidence-level, and base-filter settings from another question.
    /// Nets aren't copied: a net's members are tied to the source question's own response
    /// codes, which may not exist on this question.
    /// </summary>
    private void CopySettingsFrom()
    {
        var candidates = _allQuestions.Where(q => q.Id != _question.Id).ToList();
        if (candidates.Count == 0)
        {
            MessageBox.Show(this, "No other questions to copy from.", "Nothing to copy", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var picker = new QuestionPickerDialog(candidates);
        if (picker.ShowDialog(this) != DialogResult.OK || picker.SelectedQuestion is not { } source)
        {
            return;
        }

        _showMean.Checked = source.ShowMean;
        _showMedian.Checked = source.ShowMedian;
        _showStdev.Checked = source.ShowStdev;
        _showStdErr.Checked = source.ShowStdErr;
        _showCv.Checked = source.ShowCv;
        _showVariance.Checked = source.ShowVariance;
        _percent.Checked = source.Percent;
        _meanDiff.Checked = source.MeanDiff;
        _propDiffCol.Checked = source.PropDiffCol;
        _dkIn.Checked = source.DkIn;
        _refIn.Checked = source.RefIn;
        (source.StatConf switch { 1 => _conf90, 2 => _conf85, _ => _conf95 }).Checked = true;

        _baseFilter.Checked = source.BaseType == 3;
        _baseAll.Checked = source.BaseType != 3;
        _baseCriteria = source.BaseType == 3 ? source.BaseCriteria : "";
        UpdateBaseFilterEnabled();
        UpdateBaseFilterSummary();
    }

    private void EditBaseFilter()
    {
        using var dialog = new BaseFilterBuilderDialog(_allQuestions, _baseCriteria);
        if (dialog.ShowDialog(this) == DialogResult.OK && dialog.ResultCriteria.Length > 0)
        {
            _baseCriteria = dialog.ResultCriteria;
            UpdateBaseFilterSummary();
        }
    }

    private void EditNets()
    {
        using var dialog = new NetEditorDialog(_question.Qid, _question.RespList, _netList, _numNets);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _netList = dialog.ResultNetList;
            _numNets = dialog.ResultNumNets;
        }
    }

    private void Save()
    {
        if (_baseFilter.Checked && _baseCriteria.Length == 0)
        {
            MessageBox.Show(this, "Define the base filter, or switch back to \"All respondents\".", "Base filter required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            DialogResult = DialogResult.None;
            return;
        }

        _question.ShowMean = _showMean.Checked;
        _question.ShowMedian = _showMedian.Checked;
        _question.ShowStdev = _showStdev.Checked;
        _question.ShowStdErr = _showStdErr.Checked;
        _question.ShowCv = _showCv.Checked;
        _question.ShowVariance = _showVariance.Checked;
        _question.Percent = _percent.Checked;
        _question.MeanDiff = _meanDiff.Checked;
        _question.PropDiffCol = _propDiffCol.Checked;
        _question.DkIn = _dkIn.Checked;
        _question.RefIn = _refIn.Checked;
        _question.StatConf = (short)(_conf90.Checked ? 1 : _conf85.Checked ? 2 : 0);
        _question.BaseType = (short)(_baseFilter.Checked ? 3 : 0);
        _question.BaseCriteria = _baseFilter.Checked ? _baseCriteria : "";
        _question.NetList = _netList;
        _question.NumNets = (short)_numNets;

        _db.SaveChanges();
    }
}
