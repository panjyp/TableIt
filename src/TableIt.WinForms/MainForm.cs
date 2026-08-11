using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TableIt.Core.FileFormats;
using TableIt.Core.Tabulation;
using TableIt.Data;
using TableIt.Data.Entities;
using TableIt.Data.Import;
using TableIt.Reporting;

namespace TableIt.WinForms;

public partial class MainForm : Form
{
    private readonly DbContextOptions<TableItDbContext> _dbOptions;

    private readonly ComboBox _projectCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Button _importButton = new() { Text = "Import Project...", AutoSize = true };
    private readonly ListView _questionList = new() { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, HideSelection = false };
    private readonly Button _deleteProjectButton = new() { Text = "Delete Project", AutoSize = true };
    private readonly Button _questionOptionsButton = new() { Text = "Edit Question Options...", AutoSize = true };
    private readonly Button _groupsButton = new() { Text = "Question Groups...", AutoSize = true };
    private readonly Button _mtmButton = new() { Text = "MTM Chart...", AutoSize = true };
    private readonly ListBox _bannerList = new() { Dock = DockStyle.Fill, DisplayMember = nameof(BannerFileEntity.Title) };
    private readonly Button _newBannerButton = new() { Text = "New Banner...", AutoSize = true };
    private readonly Button _editBannerButton = new() { Text = "Edit Banner...", AutoSize = true };
    private readonly ComboBox _weightCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly Button _runButton = new() { Text = "Run Table", AutoSize = true };
    private readonly Button _runFullButton = new() { Text = "Run Full Banner (all questions)", AutoSize = true };
    private readonly Button _footnotesButton = new() { Text = "Footnotes...", AutoSize = true };
    private string _currentFootnote = "";
    private readonly CheckBox _bannerSummaryCheck = new() { Text = "Banner Summary", AutoSize = true };
    private readonly RadioButton _bannerSummaryPercent = new() { Text = "%", AutoSize = true, Checked = true };
    private readonly RadioButton _bannerSummaryRaw = new() { Text = "n", AutoSize = true };
    private readonly ListView _runsView = new() { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = true };
    private readonly Button _openButton = new() { Text = "Open Selected Report", AutoSize = true };
    private readonly Button _deleteRunButton = new() { Text = "Delete Selected Run(s)", AutoSize = true };
    // AutoSize (rather than a guessed fixed Height) is what actually fixes this: for a
    // Dock=Bottom control, AutoSize stretches width to fill while sizing height to the real
    // font's measured height, so it's never too short regardless of system font/DPI.
    private readonly Label _statusLabel = new()
    {
        Dock = DockStyle.Bottom,
        Text = "Ready",
        AutoSize = true,
        Padding = new Padding(6, 4, 6, 4),
        TextAlign = ContentAlignment.MiddleLeft,
    };

    private List<WeightSchemeEntity> _currentWeightSchemes = [];

    public MainForm(DbContextOptions<TableItDbContext> dbOptions)
    {
        InitializeComponent();
        _dbOptions = dbOptions;

        Text = "Table It! 2.0";
        // 3x the original 1400x900 default, clamped to the screen's working area so it can't
        // request a window larger than the monitor can actually show, then scaled to 80%.
        // The 0.8 is applied AFTER the clamp on purpose: the 4200x2700 request exceeds any
        // normal monitor, so the clamp is what sets the real size — scaling before it would be
        // absorbed by the clamp and change nothing on screen.
        const double sizeScale = 0.8;
        var workingArea = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1080);
        Width = (int)(Math.Min(1400 * 3, workingArea.Width) * sizeScale);
        Height = (int)(Math.Min(900 * 3, workingArea.Height) * sizeScale);
        MinimumSize = new Size(1100, 750);

        BuildLayout();
        WireEvents();
        RefreshProjects();
    }

    private void BuildLayout()
    {
        // Button-row FlowLayoutPanels are AutoSize (grow-to-fit) rather than a guessed fixed
        // pixel Height — a hardcoded height that's just barely enough at one font/DPI setting
        // is too short at another, which is what was clipping/overlapping these rows against
        // their neighbors.
        var topPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(4),
        };
        topPanel.Controls.Add(_importButton);
        // No Dock=Fill wrapper panel here — that was forcing the combo box's height down to a
        // guessed fixed pixel value instead of letting it use its own natural (font/DPI-correct)
        // height, which is what was clipping it.
        _projectCombo.Width = 600;
        _projectCombo.Margin = new Padding(3, 6, 3, 3);
        topPanel.Controls.Add(_projectCombo);
        topPanel.Controls.Add(_deleteProjectButton);

        _questionList.Columns.Add("Qid", 100);
        _questionList.Columns.Add("Question Text", 500);
        _questionList.DoubleClick += (_, _) => EditQuestionOptions();

        var questionButtonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(4),
        };
        questionButtonPanel.Controls.Add(_questionOptionsButton);
        questionButtonPanel.Controls.Add(_groupsButton);
        questionButtonPanel.Controls.Add(_mtmButton);

        var questionsGroup = new GroupBox { Text = "Questions (double-click to edit options)", Dock = DockStyle.Fill, Padding = new Padding(8) };
        questionsGroup.Controls.Add(_questionList);
        questionsGroup.Controls.Add(questionButtonPanel);

        var bannerButtonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(4),
        };
        bannerButtonPanel.Controls.Add(_newBannerButton);
        bannerButtonPanel.Controls.Add(_editBannerButton);

        var bannersGroup = new GroupBox { Text = "Banners", Dock = DockStyle.Fill, Padding = new Padding(8) };
        bannersGroup.Controls.Add(_bannerList);
        bannersGroup.Controls.Add(bannerButtonPanel);

        var split = new SplitContainer { Dock = DockStyle.Fill };
        split.Panel1.Controls.Add(questionsGroup);
        split.Panel2.Controls.Add(bannersGroup);

        var middlePanel = new Panel { Dock = DockStyle.Fill };
        var runButtonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(4),
        };
        runButtonPanel.Controls.Add(_runButton);
        runButtonPanel.Controls.Add(_runFullButton);
        runButtonPanel.Controls.Add(_footnotesButton);
        runButtonPanel.Controls.Add(new Label { Text = "|", AutoSize = true, Padding = new Padding(6, 6, 6, 0) });
        runButtonPanel.Controls.Add(_bannerSummaryCheck);
        runButtonPanel.Controls.Add(_bannerSummaryPercent);
        runButtonPanel.Controls.Add(_bannerSummaryRaw);
        runButtonPanel.Controls.Add(new Label { Text = "Weight:", TextAlign = ContentAlignment.MiddleLeft, AutoSize = true, Padding = new Padding(12, 6, 4, 0) });
        runButtonPanel.Controls.Add(_weightCombo);
        middlePanel.Controls.Add(split);
        middlePanel.Controls.Add(runButtonPanel);

        // Widths here are only a starting point — AutoSizeColumns re-fits them to the actual
        // rendered text once rows are loaded (a hardcoded pixel width that fits at one font/DPI
        // clips at another).
        // Seconds are load-bearing in the timestamp: several runs of the same banner commonly
        // land inside one minute, and the previous "g" format (no seconds) made those rows
        // identical on screen.
        _runsView.Columns.Add("Run At", 190);
        _runsView.Columns.Add("Banner", 280);
        _runsView.Columns.Add("Report File", 380);

        var openButtonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(4),
        };
        openButtonPanel.Controls.Add(_openButton);
        openButtonPanel.Controls.Add(_deleteRunButton);

        var runsGroup = new GroupBox { Text = "Previous Runs (instant reopen)", Dock = DockStyle.Fill, Padding = new Padding(8) };
        var runsPanel = new Panel { Dock = DockStyle.Fill };
        runsPanel.Controls.Add(_runsView);
        runsPanel.Controls.Add(openButtonPanel);
        runsGroup.Controls.Add(runsPanel);

        var mainSplit = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
        mainSplit.Panel1.Controls.Add(middlePanel);
        mainSplit.Panel2.Controls.Add(runsGroup);

        Controls.Add(mainSplit);
        Controls.Add(topPanel);
        Controls.Add(_statusLabel);

        // Panel1MinSize/Panel2MinSize and SplitterDistance all validate against the control's
        // CURRENT Width/Height — setting them in the object initializer throws, because a
        // SplitContainer's default un-parented size (150x150) is smaller than any reasonable min
        // size. They're only safe to set once the form has laid out and the controls have their
        // real (Dock=Fill-resolved) size, so all of it happens here in Load instead.
        Load += (_, _) =>
        {
            split.Panel1MinSize = 300;
            split.Panel2MinSize = 300;
            split.SplitterDistance = split.Width / 2;

            mainSplit.Panel1MinSize = 400;
            mainSplit.Panel2MinSize = 150;
            mainSplit.SplitterDistance = (int)(mainSplit.Height * 0.7);
        };
    }

    private void WireEvents()
    {
        _importButton.Click += (_, _) => ImportProject();
        _projectCombo.SelectedIndexChanged += (_, _) => RefreshProjectDetail();
        _runButton.Click += (_, _) => RunSelectedTable();
        _runFullButton.Click += (_, _) => RunFullBanner();
        _deleteProjectButton.Click += (_, _) => DeleteSelectedProject();
        _questionOptionsButton.Click += (_, _) => EditQuestionOptions();
        _footnotesButton.Click += (_, _) => EditFootnotes();
        _groupsButton.Click += (_, _) => EditGroups();
        _mtmButton.Click += (_, _) => RunMtmChart();
        _newBannerButton.Click += (_, _) => EditBanner(isNew: true);
        _editBannerButton.Click += (_, _) => EditBanner(isNew: false);
        _openButton.Click += (_, _) => OpenSelectedRun();
        _deleteRunButton.Click += (_, _) => DeleteSelectedRuns();
    }

    private void RefreshProjects()
    {
        using var db = new TableItDbContext(_dbOptions);
        var projects = db.Projects.AsNoTracking().OrderByDescending(p => p.ImportedAtUtc).ToList();

        _projectCombo.DataSource = projects;
        _projectCombo.DisplayMember = nameof(ProjectEntity.Name);
        _projectCombo.ValueMember = nameof(ProjectEntity.Id);
    }

    private void RefreshProjectDetail()
    {
        _questionList.Items.Clear();
        _bannerList.DataSource = null;
        _runsView.Items.Clear();

        if (_projectCombo.SelectedItem is not ProjectEntity project)
        {
            return;
        }

        using var db = new TableItDbContext(_dbOptions);

        var questions = db.Questions.AsNoTracking()
            .Where(q => q.ProjectId == project.Id && q.DataStartIndex >= 0)
            .OrderBy(q => q.Qid)
            .ToList();
        foreach (var question in questions)
        {
            var item = new ListViewItem(question.Qid);
            item.SubItems.Add(question.QText);
            item.Tag = question;
            _questionList.Items.Add(item);
        }

        var banners = db.BannerFiles.AsNoTracking().Where(b => b.ProjectId == project.Id).ToList();
        _bannerList.DataSource = banners;
        _bannerList.DisplayMember = nameof(BannerFileEntity.Title);

        _currentWeightSchemes = db.WeightSchemes.AsNoTracking().Where(s => s.ProjectId == project.Id).OrderBy(s => s.Ordinal).ToList();
        _weightCombo.Items.Clear();
        _weightCombo.Items.Add("Unweighted");
        foreach (var scheme in _currentWeightSchemes)
        {
            _weightCombo.Items.Add(scheme.Name);
        }
        _weightCombo.SelectedIndex = 0;

        var runs = db.BannerRuns.AsNoTracking()
            .Where(r => r.ProjectId == project.Id)
            .OrderByDescending(r => r.RunAtUtc)
            .Include(r => r.BannerFile)
            .ToList();
        foreach (var run in runs)
        {
            var item = new ListViewItem(run.RunAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"));
            item.SubItems.Add(run.BannerFile.Title);
            item.SubItems.Add(run.DocxPath);
            item.Tag = run;
            _runsView.Items.Add(item);
        }

        LayoutHelpers.AutoSizeColumns(_runsView);
        LayoutHelpers.AutoSizeColumns(_questionList);
    }

    private void ImportProject()
    {
        using var qstDialog = new OpenFileDialog { Filter = "Questionnaire files (*.qst)|*.qst", Title = "Select .qst file" };
        if (qstDialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        using var datDialog = new OpenFileDialog { Filter = "Data files (*.dat)|*.dat", Title = "Select .dat file" };
        if (datDialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        using var banDialog = new OpenFileDialog { Filter = "Banner files (*.ban)|*.ban", Title = "Select .ban file(s)", Multiselect = true };
        var banPaths = banDialog.ShowDialog(this) == DialogResult.OK ? banDialog.FileNames : [];

        string? wgtPath = null;
        if (MessageBox.Show(this, "Does this project have a weights (.wgt) file?", "Weights", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            using var wgtDialog = new OpenFileDialog { Filter = "Weight files (*.wgt)|*.wgt", Title = "Select .wgt file" };
            if (wgtDialog.ShowDialog(this) == DialogResult.OK)
            {
                wgtPath = wgtDialog.FileName;
            }
        }

        var projectName = Path.GetFileNameWithoutExtension(qstDialog.FileName);
        _statusLabel.Text = $"Importing '{projectName}'...";
        Cursor = Cursors.WaitCursor;
        try
        {
            using var db = new TableItDbContext(_dbOptions);
            var result = ProjectImporter.Import(db, projectName, qstDialog.FileName, datDialog.FileName, banPaths, wgtPath);

            _statusLabel.Text = result.Warnings.Count == 0
                ? $"Imported '{projectName}'."
                : $"Imported '{projectName}' with {result.Warnings.Count} warning(s) — see question/data mapping.";

            RefreshProjects();
            SelectProjectById(result.ProjectId);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Import failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _statusLabel.Text = "Import failed.";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void SelectProjectById(int projectId)
    {
        for (var i = 0; i < _projectCombo.Items.Count; i++)
        {
            if (_projectCombo.Items[i] is ProjectEntity p && p.Id == projectId)
            {
                _projectCombo.SelectedIndex = i;
                return;
            }
        }
    }

    private void RunSelectedTable()
    {
        var question = _questionList.SelectedItems.Count > 0 ? _questionList.SelectedItems[0].Tag as QuestionEntity : null;
        if (_projectCombo.SelectedItem is not ProjectEntity project ||
            question is null ||
            _bannerList.SelectedItem is not BannerFileEntity bannerFile)
        {
            MessageBox.Show(this, "Select a project, a question, and a banner first.", "Nothing to run", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _statusLabel.Text = $"Running {question.Qid} against {bannerFile.Title}...";
        Cursor = Cursors.WaitCursor;
        try
        {
            using var db = new TableItDbContext(_dbOptions);

            var weightSchemeId = _weightCombo.SelectedIndex > 0 ? _currentWeightSchemes[_weightCombo.SelectedIndex - 1].Id : (int?)null;
            var ctx = ProjectLoader.LoadTabulationContext(db, project.Id, weightSchemeId);
            var questionModel = ctx.QuestionsByQid[question.Qid];
            var bannerColumns = db.BannerColumns.AsNoTracking()
                .Where(c => c.BannerFileId == bannerFile.Id)
                .OrderBy(c => c.Ordinal)
                .Select(ProjectLoader.ToBannerModel)
                .ToList();

            var baseFilter = TabulationEngine.EvaluateBaseFilter(ctx, questionModel);
            var bannerMembership = TabulationEngine.EvaluateBannerMembership(ctx, bannerColumns);
            // qtype 0 = single-response (countsrvals); anything else = multi-response (countmrvals) — matches banner.Frm's dispatch.
            var result = questionModel.QType == 0
                ? TabulationEngine.CountSingleResponse(ctx, questionModel, bannerColumns, bannerMembership, baseFilter)
                : TabulationEngine.CountMultiResponse(ctx, questionModel, bannerColumns, bannerMembership, baseFilter);

            var outputDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TableIt2", "Reports");
            Directory.CreateDirectory(outputDir);
            var outputPath = Path.Combine(outputDir, $"{project.Name}_{bannerFile.Title}_{question.Qid}_{DateTime.Now:yyyyMMdd_HHmmss}.docx".Replace(' ', '_'));
            BannerReportWriter.Write(outputPath, bannerFile.Title, questionModel, bannerColumns, result, _currentFootnote, bannerFile.AColumn);

            var run = new BannerRunEntity
            {
                ProjectId = project.Id,
                BannerFileId = bannerFile.Id,
                RunAtUtc = DateTime.UtcNow,
                DocxPath = outputPath,
                ResultsJson = JsonSerializer.Serialize(new
                {
                    Qid = question.Qid,
                    result.Responses,
                    CountArray = To2DList(result.CountArray),
                    StatArray = To2DList(result.StatArray),
                }),
            };
            db.BannerRuns.Add(run);
            db.SaveChanges();

            _statusLabel.Text = $"Done — saved {outputPath}";
            RefreshProjectDetail();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Run failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _statusLabel.Text = "Run failed.";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void EditFootnotes()
    {
        using var dialog = new CustomFootnotesDialog(_currentFootnote);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _currentFootnote = dialog.Footnote;
            _statusLabel.Text = _currentFootnote.Length > 0 ? "Footnote set for the next run." : "Footnote cleared.";
        }
    }

    private void EditGroups()
    {
        if (_projectCombo.SelectedItem is not ProjectEntity project)
        {
            MessageBox.Show(this, "Select a project first.", "Nothing to edit", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var db = new TableItDbContext(_dbOptions);
        using var dialog = new GroupEditorDialog(db, project.Id);
        dialog.ShowDialog(this);
        RefreshProjectDetail();
    }

    private void RunMtmChart()
    {
        if (_projectCombo.SelectedItem is not ProjectEntity project)
        {
            MessageBox.Show(this, "Select a project first.", "Nothing to run", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var db = new TableItDbContext(_dbOptions);
        var questions = db.Questions.Where(q => q.ProjectId == project.Id && q.DataStartIndex >= 0).OrderBy(q => q.Qid).ToList();
        if (questions.Count == 0)
        {
            MessageBox.Show(this, "This project has no questions mapped to data columns yet.", "No questions", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var weightSchemeId = _weightCombo.SelectedIndex > 0 ? _currentWeightSchemes[_weightCombo.SelectedIndex - 1].Id : (int?)null;
        var ctx = ProjectLoader.LoadTabulationContext(db, project.Id, weightSchemeId);

        using var dialog = new MtmRunDialog(ctx, questions);
        dialog.ShowDialog(this);
    }

    private void EditQuestionOptions()
    {
        if (_projectCombo.SelectedItem is not ProjectEntity project)
        {
            MessageBox.Show(this, "Select a project first.", "Nothing to edit", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_questionList.SelectedItems.Count == 0 || _questionList.SelectedItems[0].Tag is not QuestionEntity selected)
        {
            MessageBox.Show(this, "Select a question first.", "Nothing selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var db = new TableItDbContext(_dbOptions);
        var question = db.Questions.Single(q => q.Id == selected.Id);
        var allQuestions = db.Questions.Where(q => q.ProjectId == project.Id && q.DataStartIndex >= 0).OrderBy(q => q.Qid).ToList();

        using var dialog = new QuestionOptionsDialog(db, question, allQuestions);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _statusLabel.Text = $"Saved options for {question.Qid}.";
        }
    }

    private void EditBanner(bool isNew)
    {
        if (_projectCombo.SelectedItem is not ProjectEntity project)
        {
            MessageBox.Show(this, "Select a project first.", "Nothing to edit", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        BannerFileEntity? existing = null;
        if (!isNew)
        {
            if (_bannerList.SelectedItem is not BannerFileEntity selected)
            {
                MessageBox.Show(this, "Select a banner to edit, or use New Banner.", "Nothing selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            existing = selected;
        }

        using var db = new TableItDbContext(_dbOptions);
        var questions = db.Questions.Where(q => q.ProjectId == project.Id && q.DataStartIndex >= 0).OrderBy(q => q.Qid).ToList();
        if (questions.Count == 0)
        {
            MessageBox.Show(this, "This project has no questions mapped to data columns yet.", "No questions", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        BannerFileEntity? trackedExisting = existing is null ? null : db.BannerFiles.Single(b => b.Id == existing.Id);

        using var editor = new BannerEditorForm(db, project.Id, questions, trackedExisting);
        if (editor.ShowDialog(this) == DialogResult.OK)
        {
            _statusLabel.Text = "Banner saved.";
            RefreshProjectDetail();
        }
    }

    private void DeleteSelectedProject()
    {
        if (_projectCombo.SelectedItem is not ProjectEntity project)
        {
            MessageBox.Show(this, "Select a project first.", "Nothing selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var confirm = MessageBox.Show(
            this,
            $"Delete '{project.Name}' and all its imported data, banners, and run history? This does not delete the original .qst/.dat/.ban files on disk.",
            "Delete project",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);
        if (confirm != DialogResult.Yes)
        {
            return;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            using var db = new TableItDbContext(_dbOptions);
            using var transaction = db.Database.BeginTransaction();

            db.ResponseValues.RemoveRange(db.ResponseValues.Where(v => v.ProjectId == project.Id));
            db.WeightValues.RemoveRange(db.WeightValues.Where(v => v.ProjectId == project.Id));
            db.WeightSchemes.RemoveRange(db.WeightSchemes.Where(s => s.ProjectId == project.Id));
            db.BannerRuns.RemoveRange(db.BannerRuns.Where(r => r.ProjectId == project.Id));
            db.BannerColumns.RemoveRange(db.BannerColumns.Where(c => c.BannerFile.ProjectId == project.Id));
            db.BannerFiles.RemoveRange(db.BannerFiles.Where(b => b.ProjectId == project.Id));
            db.Respondents.RemoveRange(db.Respondents.Where(r => r.ProjectId == project.Id));
            db.Questions.RemoveRange(db.Questions.Where(q => q.ProjectId == project.Id));
            db.Projects.RemoveRange(db.Projects.Where(p => p.Id == project.Id));
            db.SaveChanges();
            transaction.Commit();

            _statusLabel.Text = $"Deleted '{project.Name}'.";
            RefreshProjects();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Delete failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _statusLabel.Text = "Delete failed.";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void RunFullBanner()
    {
        if (_projectCombo.SelectedItem is not ProjectEntity project ||
            _bannerList.SelectedItem is not BannerFileEntity bannerFile)
        {
            MessageBox.Show(this, "Select a project and a banner first.", "Nothing to run", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _statusLabel.Text = $"Running full banner '{bannerFile.Title}'...";
        Cursor = Cursors.WaitCursor;
        try
        {
            using var db = new TableItDbContext(_dbOptions);

            var weightSchemeId = _weightCombo.SelectedIndex > 0 ? _currentWeightSchemes[_weightCombo.SelectedIndex - 1].Id : (int?)null;
            var ctx = ProjectLoader.LoadTabulationContext(db, project.Id, weightSchemeId);
            var questions = db.Questions.AsNoTracking()
                .Where(q => q.ProjectId == project.Id)
                .OrderBy(q => q.Id)
                .Select(ProjectLoader.ToQuestionModel)
                .ToList();
            var bannerColumns = db.BannerColumns.AsNoTracking()
                .Where(c => c.BannerFileId == bannerFile.Id)
                .OrderBy(c => c.Ordinal)
                .Select(ProjectLoader.ToBannerModel)
                .ToList();

            var outputDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TableIt2", "Reports");
            Directory.CreateDirectory(outputDir);
            var outputPath = Path.Combine(outputDir, $"{project.Name}_{bannerFile.Title}_FULL_{DateTime.Now:yyyyMMdd_HHmmss}.docx".Replace(' ', '_'));
            BannerReportWriter.WriteFullReport(
                outputPath,
                bannerFile.Title,
                questions,
                bannerColumns,
                ctx,
                bannerFile.AColumn,
                _currentFootnote,
                includeBannerSummary: _bannerSummaryCheck.Checked,
                bannerSummaryPercent: _bannerSummaryPercent.Checked);

            var run = new BannerRunEntity
            {
                ProjectId = project.Id,
                BannerFileId = bannerFile.Id,
                RunAtUtc = DateTime.UtcNow,
                DocxPath = outputPath,
                ResultsJson = JsonSerializer.Serialize(new { QuestionCount = questions.Count }),
            };
            db.BannerRuns.Add(run);
            db.SaveChanges();

            _statusLabel.Text = $"Done — saved {outputPath}";
            RefreshProjectDetail();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Run failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _statusLabel.Text = "Run failed.";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private static List<List<double>> To2DList(double[,] array)
    {
        var rows = array.GetLength(0);
        var cols = array.GetLength(1);
        var result = new List<List<double>>(rows);
        for (var r = 0; r < rows; r++)
        {
            var row = new List<double>(cols);
            for (var c = 0; c < cols; c++)
            {
                row.Add(array[r, c]);
            }
            result.Add(row);
        }
        return result;
    }

    private void OpenSelectedRun()
    {
        if (_runsView.SelectedItems.Count == 0 || _runsView.SelectedItems[0].Tag is not BannerRunEntity run)
        {
            MessageBox.Show(this, "Select a previous run first.", "Nothing selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!File.Exists(run.DocxPath))
        {
            MessageBox.Show(this, $"Report file no longer exists:\n{run.DocxPath}", "File missing", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        // This is an instant row lookup + launching the already-generated file — no recomputation.
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(run.DocxPath) { UseShellExecute = true });
    }

    /// <summary>
    /// Removes the selected run(s) from the history list. The generated .docx files are left on
    /// disk by default — deleting them is offered as a separate opt-in prompt, since they're
    /// ordinary documents the user may have already shared or filed somewhere.
    /// </summary>
    private void DeleteSelectedRuns()
    {
        var runs = _runsView.SelectedItems.Cast<ListViewItem>()
            .Select(i => i.Tag)
            .OfType<BannerRunEntity>()
            .ToList();

        if (runs.Count == 0)
        {
            MessageBox.Show(this, "Select one or more previous runs first.", "Nothing selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var what = runs.Count == 1 ? "this run" : $"these {runs.Count} runs";
        var confirm = MessageBox.Show(
            this,
            $"Remove {what} from the history list?",
            "Delete run history",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);
        if (confirm != DialogResult.Yes)
        {
            return;
        }

        var existingFiles = runs.Select(r => r.DocxPath).Where(File.Exists).ToList();
        var alsoDeleteFiles = false;
        if (existingFiles.Count > 0)
        {
            alsoDeleteFiles = MessageBox.Show(
                this,
                $"Also delete the generated report file(s) from disk?\n\n{string.Join(Environment.NewLine, existingFiles.Take(5))}"
                    + (existingFiles.Count > 5 ? $"{Environment.NewLine}...and {existingFiles.Count - 5} more" : ""),
                "Delete report files",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) == DialogResult.Yes;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            using var db = new TableItDbContext(_dbOptions);
            var ids = runs.Select(r => r.Id).ToList();
            db.BannerRuns.RemoveRange(db.BannerRuns.Where(r => ids.Contains(r.Id)));
            db.SaveChanges();

            var failedDeletes = new List<string>();
            if (alsoDeleteFiles)
            {
                foreach (var path in existingFiles)
                {
                    try
                    {
                        File.Delete(path);
                    }
                    catch (Exception ex)
                    {
                        failedDeletes.Add($"{Path.GetFileName(path)}: {ex.Message}");
                    }
                }
            }

            _statusLabel.Text = failedDeletes.Count == 0
                ? $"Removed {runs.Count} run(s) from history."
                : $"Removed {runs.Count} run(s); {failedDeletes.Count} file(s) could not be deleted.";

            if (failedDeletes.Count > 0)
            {
                MessageBox.Show(this, string.Join(Environment.NewLine, failedDeletes), "Some files not deleted", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            RefreshProjectDetail();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Delete failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _statusLabel.Text = "Delete failed.";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }
}
