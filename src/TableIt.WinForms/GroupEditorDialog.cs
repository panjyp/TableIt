using TableIt.Data;
using TableIt.Data.Entities;

namespace TableIt.WinForms;

/// <summary>
/// Manages "question groups" — the WinForms equivalent of frmGroupMem.frm (membership) and
/// frmGroup.frm (batch parameters), combined into one dialog. A group is nothing more than a
/// set of questions sharing Question.GroupName: there's no separate group table or combined
/// output row (see TopBottomBoxCalculator's doc comment) — "applying" a group just writes the
/// same TopBox/BottomBox/DisplayOrder/Percent/stat-flag/base-filter settings onto every member
/// question at once, exactly like frmGroup.frm's cmdSaveParams. Membership is restricted to one
/// response type (single or multi) per group, matching frmGroupMem's loadavailablemembers.
/// </summary>
public sealed class GroupEditorDialog : Form
{
    private readonly ComboBox _groupCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top };
    private readonly Button _newGroupButton = new() { Text = "New Group...", AutoSize = true };
    private readonly Button _deleteGroupButton = new() { Text = "Delete Group", AutoSize = true };

    private readonly ListBox _availableList = new() { Dock = DockStyle.Fill, SelectionMode = SelectionMode.MultiExtended };
    private readonly ListBox _memberList = new() { Dock = DockStyle.Fill, SelectionMode = SelectionMode.MultiExtended };
    private readonly Button _addButton = new() { Text = "Add >>", AutoSize = true };
    private readonly Button _removeButton = new() { Text = "<< Remove", AutoSize = true };

    private readonly CheckBox _percent = new() { Text = "Show as percentages", AutoSize = true };
    private readonly RadioButton _orderResponse = new() { Text = "Response order", AutoSize = true, Checked = true };
    private readonly RadioButton _orderHiLo = new() { Text = "Highest to lowest", AutoSize = true };
    private readonly RadioButton _orderLoHi = new() { Text = "Lowest to highest", AutoSize = true };
    private readonly CheckBox _topBoxCheck = new() { Text = "Top box, count:", AutoSize = true };
    private readonly NumericUpDown _topBoxCount = new() { Minimum = 1, Maximum = 20, Value = 2, Width = 70 };
    private readonly CheckBox _bottomBoxCheck = new() { Text = "Bottom box, count:", AutoSize = true };
    private readonly NumericUpDown _bottomBoxCount = new() { Minimum = 1, Maximum = 20, Value = 2, Width = 70 };
    private readonly CheckBox _meanDiff = new() { Text = "Test mean differences", AutoSize = true };
    private readonly CheckBox _propDiffCol = new() { Text = "Test proportion differences", AutoSize = true };

    private readonly Button _applyButton = new() { Text = "Apply to Group", AutoSize = true };
    private readonly Button _closeButton = new() { Text = "Close", DialogResult = DialogResult.OK, AutoSize = true };

    private readonly TableItDbContext _db;
    private readonly int _projectId;
    private List<QuestionEntity> _allQuestions = [];

    public GroupEditorDialog(TableItDbContext db, int projectId)
    {
        _db = db;
        _projectId = projectId;

        Text = "Question Groups";
        // Both list boxes hold "Qid: question text" rows, so this is sized wide enough to read
        // them side by side.
        Width = 1150;
        Height = 780;
        MinimumSize = new Size(760, 560);
        StartPosition = FormStartPosition.CenterParent;
        Padding = new Padding(10);

        var groupTopPanel = LayoutHelpers.ButtonRow(DockStyle.Top, FlowDirection.LeftToRight, _newGroupButton, _deleteGroupButton);

        var availableGroup = new GroupBox { Text = "Available Questions", Dock = DockStyle.Fill, Padding = new Padding(8) };
        availableGroup.Controls.Add(_availableList);
        var memberGroup = new GroupBox { Text = "Group Members", Dock = DockStyle.Fill, Padding = new Padding(8) };
        memberGroup.Controls.Add(_memberList);

        var moveButtonsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        moveButtonsPanel.Controls.Add(_addButton);
        moveButtonsPanel.Controls.Add(_removeButton);

        // The middle column is AutoSize rather than a fixed 90px so the "<< Remove" button can't
        // be clipped at larger fonts.
        var membershipSplit = new TableLayoutPanel { Dock = DockStyle.Top, Height = 320, ColumnCount = 3 };
        membershipSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        membershipSplit.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        membershipSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        membershipSplit.Controls.Add(availableGroup, 0, 0);
        membershipSplit.Controls.Add(moveButtonsPanel, 1, 0);
        membershipSplit.Controls.Add(memberGroup, 2, 0);

        var paramsGroup = new GroupBox { Text = "Batch parameters (applied to every member)", Dock = DockStyle.Fill, Padding = new Padding(8) };
        var paramsFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
        var orderPanel = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true };
        orderPanel.Controls.AddRange([new Label { Text = "Order:", AutoSize = true, Padding = new Padding(0, 4, 4, 0) }, _orderResponse, _orderHiLo, _orderLoHi]);
        var topBoxPanel = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true };
        topBoxPanel.Controls.AddRange([_topBoxCheck, _topBoxCount]);
        var bottomBoxPanel = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true };
        bottomBoxPanel.Controls.AddRange([_bottomBoxCheck, _bottomBoxCount]);
        paramsFlow.Controls.AddRange([_percent, orderPanel, topBoxPanel, bottomBoxPanel, _meanDiff, _propDiffCol, _applyButton]);
        paramsGroup.Controls.Add(paramsFlow);

        var bottomPanel = LayoutHelpers.ButtonRow(DockStyle.Bottom, FlowDirection.RightToLeft, _closeButton);

        Controls.Add(paramsGroup);
        Controls.Add(membershipSplit);
        Controls.Add(groupTopPanel);
        Controls.Add(_groupCombo);
        Controls.Add(bottomPanel);

        _groupCombo.SelectedIndexChanged += (_, _) => RefreshMembership();
        _newGroupButton.Click += (_, _) => CreateGroup();
        _deleteGroupButton.Click += (_, _) => DeleteGroup();
        _addButton.Click += (_, _) => MoveSelected(_availableList, _memberList, toGroup: true);
        _removeButton.Click += (_, _) => MoveSelected(_memberList, _availableList, toGroup: false);
        _applyButton.Click += (_, _) => ApplyToGroup();

        LoadQuestions();
        RefreshGroupList();
    }

    private void LoadQuestions()
    {
        _allQuestions = _db.Questions.Where(q => q.ProjectId == _projectId && q.DataStartIndex >= 0).OrderBy(q => q.Qid).ToList();
    }

    private void RefreshGroupList()
    {
        var groupNames = _allQuestions.Where(q => q.GroupName.Length > 0).Select(q => q.GroupName).Distinct().OrderBy(n => n).ToList();
        _groupCombo.Items.Clear();
        foreach (var name in groupNames)
        {
            _groupCombo.Items.Add(name);
        }

        if (_groupCombo.Items.Count > 0)
        {
            _groupCombo.SelectedIndex = 0;
        }
        else
        {
            RefreshMembership();
        }
    }

    private string? CurrentGroupName => _groupCombo.SelectedItem as string;

    private void RefreshMembership()
    {
        _availableList.Items.Clear();
        _memberList.Items.Clear();

        var groupName = CurrentGroupName;
        var members = groupName is null ? [] : _allQuestions.Where(q => q.GroupName == groupName).ToList();
        var memberQType = members.Count > 0 ? (short?)members[0].QType : null;

        foreach (var question in members)
        {
            _memberList.Items.Add(question);
        }

        foreach (var question in _allQuestions.Where(q => q.GroupName.Length == 0 || q.GroupName == groupName))
        {
            if (question.GroupName == groupName)
            {
                continue;
            }

            // Membership is restricted to one response type per group (single vs. multi-response), matching frmGroupMem.
            if (memberQType is not null && question.QType != memberQType)
            {
                continue;
            }

            _availableList.Items.Add(question);
        }

        _availableList.DisplayMember = "";
        _memberList.DisplayMember = "";
        FormatListBoxItems(_availableList);
        FormatListBoxItems(_memberList);

        var hasGroup = groupName is not null;
        _addButton.Enabled = hasGroup;
        _removeButton.Enabled = hasGroup;
        _applyButton.Enabled = hasGroup;
        _deleteGroupButton.Enabled = hasGroup;

        if (members.Count > 0)
        {
            LoadParamsFromQuestion(members[0]);
        }
    }

    private static void FormatListBoxItems(ListBox listBox)
    {
        listBox.Format -= FormatQuestion;
        listBox.Format += FormatQuestion;
    }

    private static void FormatQuestion(object? sender, ListControlConvertEventArgs e)
    {
        if (e.ListItem is QuestionEntity q)
        {
            e.Value = $"{q.Qid}: {q.QText}";
        }
    }

    private void LoadParamsFromQuestion(QuestionEntity question)
    {
        _percent.Checked = question.Percent;
        (question.DisplayOrder switch { 1 => _orderHiLo, 2 => _orderLoHi, _ => _orderResponse }).Checked = true;
        _topBoxCheck.Checked = question.TopBox > 0;
        _topBoxCount.Value = Math.Max(question.TopBox, (short)1);
        _bottomBoxCheck.Checked = question.BottomBox > 0;
        _bottomBoxCount.Value = Math.Max(question.BottomBox, (short)1);
        _meanDiff.Checked = question.MeanDiff;
        _propDiffCol.Checked = question.PropDiffCol;
    }

    private void CreateGroup()
    {
        var name = TextPromptDialog.Show(this, "New Group", "Group name:");
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        if (_groupCombo.Items.Contains(name))
        {
            MessageBox.Show(this, "A group with that name already exists.", "Duplicate name", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _groupCombo.Items.Add(name);
        _groupCombo.SelectedItem = name;
    }

    private void DeleteGroup()
    {
        var groupName = CurrentGroupName;
        if (groupName is null)
        {
            return;
        }

        if (MessageBox.Show(this, $"Remove all questions from group '{groupName}'? Their individual settings stay as-is.", "Delete group", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
        {
            return;
        }

        foreach (var question in _allQuestions.Where(q => q.GroupName == groupName))
        {
            question.GroupName = "";
        }
        _db.SaveChanges();

        LoadQuestions();
        RefreshGroupList();
    }

    private void MoveSelected(ListBox from, ListBox to, bool toGroup)
    {
        var groupName = CurrentGroupName;
        if (groupName is null)
        {
            return;
        }

        var selected = from.SelectedItems.Cast<QuestionEntity>().ToList();
        foreach (var question in selected)
        {
            question.GroupName = toGroup ? groupName : "";
        }
        _db.SaveChanges();

        RefreshMembership();
    }

    private void ApplyToGroup()
    {
        var groupName = CurrentGroupName;
        if (groupName is null)
        {
            return;
        }

        var members = _allQuestions.Where(q => q.GroupName == groupName).ToList();
        if (members.Count == 0)
        {
            MessageBox.Show(this, "Add at least one member first.", "No members", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var displayOrder = (short)(_orderHiLo.Checked ? 1 : _orderLoHi.Checked ? 2 : 0);
        foreach (var question in members)
        {
            question.Percent = _percent.Checked;
            question.DisplayOrder = displayOrder;
            question.TopBox = _topBoxCheck.Checked ? (short)_topBoxCount.Value : (short)0;
            question.BottomBox = _bottomBoxCheck.Checked ? (short)_bottomBoxCount.Value : (short)0;
            question.MeanDiff = _meanDiff.Checked;
            question.PropDiffCol = _propDiffCol.Checked;
        }

        _db.SaveChanges();
        MessageBox.Show(this, $"Applied to {members.Count} question(s) in '{groupName}'.", "Applied", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
