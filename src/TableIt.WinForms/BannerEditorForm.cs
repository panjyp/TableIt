using TableIt.Data;
using TableIt.Data.Entities;

namespace TableIt.WinForms;

/// <summary>
/// Add/edit/reorder/delete a banner's columns and save it back to the project — the WinForms
/// equivalent of banner.Frm's column-definition UI, minus the full derived-set criteria grammar
/// (see CriteriaBuilderDialog).
/// </summary>
public sealed class BannerEditorForm : Form
{
    private readonly TableItDbContext _db;
    private readonly int _projectId;
    private readonly int? _existingBannerFileId;
    private readonly List<QuestionEntity> _questions;

    private readonly TextBox _titleBox = new() { Dock = DockStyle.Top };
    private readonly ListView _columnsView = new() { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true };
    private readonly Button _addButton = new() { Text = "Add Column...", AutoSize = true };
    private readonly Button _editButton = new() { Text = "Edit Column...", AutoSize = true };
    private readonly Button _deleteButton = new() { Text = "Delete Column", AutoSize = true };
    private readonly Button _moveUpButton = new() { Text = "Move Up", AutoSize = true };
    private readonly Button _moveDownButton = new() { Text = "Move Down", AutoSize = true };
    private readonly Button _saveButton = new() { Text = "Save Banner", AutoSize = true, DialogResult = DialogResult.OK };
    private readonly Button _cancelButton = new() { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };

    private readonly List<(string CtLabel, string ClLabel, string BCriteria)> _columns = [];

    public BannerEditorForm(TableItDbContext db, int projectId, List<QuestionEntity> questions, BannerFileEntity? existing)
    {
        _db = db;
        _projectId = projectId;
        _existingBannerFileId = existing?.Id;
        _questions = questions;

        Text = existing is null ? "New Banner" : $"Edit Banner — {existing.Title}";
        // Criteria strings are the long ones here (a full boolean expression per column), so
        // this is sized to show a realistic banner definition without horizontal scrolling.
        Width = 1150;
        Height = 700;
        MinimumSize = new Size(700, 460);
        StartPosition = FormStartPosition.CenterParent;
        Padding = new Padding(10);

        var titleLabel = LayoutHelpers.Caption("Banner Title:");
        _titleBox.Text = existing?.Title ?? "";

        // Starting widths only — RefreshList re-fits these to the actual rendered text.
        _columnsView.Columns.Add("Top Label", 180);
        _columnsView.Columns.Add("Sub Label", 150);
        _columnsView.Columns.Add("Criteria", 400);

        var sidePanel = LayoutHelpers.ButtonRow(
            DockStyle.Right,
            FlowDirection.TopDown,
            _addButton, _editButton, _deleteButton, _moveUpButton, _moveDownButton);

        var bottomPanel = LayoutHelpers.ButtonRow(DockStyle.Bottom, FlowDirection.RightToLeft, _cancelButton, _saveButton);

        Controls.Add(_columnsView);
        Controls.Add(sidePanel);
        Controls.Add(_titleBox);
        Controls.Add(titleLabel);
        Controls.Add(bottomPanel);

        AcceptButton = null;
        CancelButton = _cancelButton;

        _addButton.Click += (_, _) => AddColumn();
        _editButton.Click += (_, _) => EditColumn();
        _deleteButton.Click += (_, _) => DeleteColumn();
        _moveUpButton.Click += (_, _) => MoveColumn(-1);
        _moveDownButton.Click += (_, _) => MoveColumn(1);
        _saveButton.Click += (_, _) => Save();

        if (existing is not null)
        {
            foreach (var column in db.BannerColumns.Where(c => c.BannerFileId == existing.Id).OrderBy(c => c.Ordinal))
            {
                _columns.Add((column.CtLabel, column.ClLabel, column.BCriteria));
            }
        }

        RefreshList();
    }

    private void RefreshList()
    {
        var topIndex = _columnsView.TopItem?.Index;

        _columnsView.Items.Clear();
        foreach (var (ctLabel, clLabel, criteria) in _columns)
        {
            var item = new ListViewItem(ctLabel);
            item.SubItems.Add(clLabel);
            item.SubItems.Add(criteria);
            _columnsView.Items.Add(item);
        }

        if (topIndex is int i && i >= 0 && i < _columnsView.Items.Count)
        {
            _columnsView.TopItem = _columnsView.Items[i];
        }

        LayoutHelpers.AutoSizeColumns(_columnsView);
    }

    private void AddColumn()
    {
        var ctLabel = TextPromptDialog.Show(this, "Top Label", "Top label (e.g. \"Age\"):");
        if (ctLabel is null)
        {
            return;
        }

        var clLabel = TextPromptDialog.Show(this, "Sub Label", "Sub label (e.g. \"18-24\"):") ?? "";

        using var criteriaDialog = new CriteriaBuilderDialog(_questions);
        if (criteriaDialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        _columns.Add((ctLabel, clLabel, criteriaDialog.ResultCriteria));
        RefreshList();
    }

    private void EditColumn()
    {
        if (_columnsView.SelectedIndices.Count == 0)
        {
            return;
        }

        var index = _columnsView.SelectedIndices[0];
        var (ctLabel, clLabel, criteria) = _columns[index];

        var newCtLabel = TextPromptDialog.Show(this, "Top Label", "Top label:", ctLabel);
        if (newCtLabel is null)
        {
            return;
        }

        var newClLabel = TextPromptDialog.Show(this, "Sub Label", "Sub label:", clLabel) ?? clLabel;

        using var criteriaDialog = new CriteriaBuilderDialog(_questions, criteria);
        if (criteriaDialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        _columns[index] = (newCtLabel, newClLabel, criteriaDialog.ResultCriteria);
        RefreshList();
        _columnsView.Items[index].Selected = true;
    }

    private void DeleteColumn()
    {
        if (_columnsView.SelectedIndices.Count == 0)
        {
            return;
        }

        _columns.RemoveAt(_columnsView.SelectedIndices[0]);
        RefreshList();
    }

    private void MoveColumn(int direction)
    {
        if (_columnsView.SelectedIndices.Count == 0)
        {
            return;
        }

        var index = _columnsView.SelectedIndices[0];
        var newIndex = index + direction;
        if (newIndex < 0 || newIndex >= _columns.Count)
        {
            return;
        }

        (_columns[index], _columns[newIndex]) = (_columns[newIndex], _columns[index]);
        RefreshList();
        _columnsView.Items[newIndex].Selected = true;
    }

    private void Save()
    {
        if (_titleBox.Text.Trim().Length == 0)
        {
            MessageBox.Show(this, "Enter a banner title.", "Title required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            DialogResult = DialogResult.None;
            return;
        }

        if (_columns.Count == 0)
        {
            MessageBox.Show(this, "Add at least one column.", "No columns", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            DialogResult = DialogResult.None;
            return;
        }

        BannerFileEntity bannerFile;
        if (_existingBannerFileId is int id)
        {
            bannerFile = _db.BannerFiles.Single(b => b.Id == id);
            _db.BannerColumns.RemoveRange(_db.BannerColumns.Where(c => c.BannerFileId == id));
        }
        else
        {
            bannerFile = new BannerFileEntity { ProjectId = _projectId, SourceBanPath = "", BDate = DateTime.Today };
            _db.BannerFiles.Add(bannerFile);
        }

        bannerFile.Title = _titleBox.Text.Trim();
        bannerFile.NumColumns = (short)_columns.Count;
        bannerFile.AColumn = 1; // no "skip leading columns from significance grouping" concept in this simple editor yet.
        _db.SaveChanges();

        var ordinal = 0;
        foreach (var (ctLabel, clLabel, criteria) in _columns)
        {
            _db.BannerColumns.Add(new BannerColumnEntity
            {
                BannerFileId = bannerFile.Id,
                Ordinal = ordinal++,
                CNumber = (short)ordinal,
                CtLabel = ctLabel,
                ClLabel = clLabel,
                BCriteria = criteria,
            });
        }

        _db.SaveChanges();
    }
}
