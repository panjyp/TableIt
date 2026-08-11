using TableIt.Core.Tabulation;
using TableIt.Core.Tabulation.Mtm;
using TableIt.Data.Entities;
using TableIt.Reporting.Mtm;

namespace TableIt.WinForms;

/// <summary>
/// Sets up and runs one MTM (Moment-to-Moment) dial-test chart — the WinForms equivalent of
/// frmMTMSetup.frm (ad/sample-rate config) and frmMTMOutput.frm (splits/lines + run), combined
/// into one dialog and scoped to a single split/chart per run rather than the legacy's
/// save/reload-able batch of ads and splits. frmLineResp.frm's response-picker is reused
/// directly via NetMemberPickerDialog, since an MTM line (caption + response codes) and a net
/// (label + member codes) are the identical shape.
/// </summary>
public sealed class MtmRunDialog : Form
{
    private readonly ComboBox _questionCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top };
    private readonly TextBox _chartTitleBox = new() { Dock = DockStyle.Top };
    private readonly TextBox _brandBox = new() { Dock = DockStyle.Top };
    private readonly TextBox _adTitleBox = new() { Dock = DockStyle.Top };
    private readonly NumericUpDown _lengthSeconds = new() { Minimum = 1, Maximum = 3600, Value = 30, Dock = DockStyle.Top };
    private readonly NumericUpDown _sampleRateSeconds = new() { Minimum = 1, Maximum = 60, Value = 1, Dock = DockStyle.Top };
    private readonly TextBox _mtmDataFilePathBox = new() { Dock = DockStyle.Fill, ReadOnly = true };
    private readonly Button _browseMtmDataButton = new() { Text = "Browse...", AutoSize = true };

    private readonly ListBox _linesBox = new() { Dock = DockStyle.Fill };
    private readonly Button _addLineButton = new() { Text = "Add Line...", AutoSize = true };
    private readonly Button _editLineButton = new() { Text = "Edit Line...", AutoSize = true };
    private readonly Button _deleteLineButton = new() { Text = "Delete Line", AutoSize = true };

    private readonly Button _runButton = new() { Text = "Run", AutoSize = true };
    private readonly Button _closeButton = new() { Text = "Close", AutoSize = true };

    private readonly TabulationContext _ctx;
    private readonly List<QuestionEntity> _questions;
    private readonly List<(string Caption, List<double> Codes)> _lines = [];
    private string? _mtmDataFilePath;

    public MtmRunDialog(TabulationContext ctx, List<QuestionEntity> questions)
    {
        _ctx = ctx;
        _questions = questions.Where(q => q.QType == 0).ToList(); // MTM splits are always single-response.

        Text = "Moment-to-Moment Chart";
        Width = 820;
        Height = 780;
        MinimumSize = new Size(620, 620);
        StartPosition = FormStartPosition.CenterParent;
        Padding = new Padding(10);

        Controls.Add(BuildLinesPanel());
        Controls.Add(BuildMtmDataFilePanel());
        Controls.Add(LabeledTop("Sample rate (seconds per time point):", _sampleRateSeconds));
        Controls.Add(LabeledTop("Ad length (seconds):", _lengthSeconds));
        Controls.Add(LabeledTop("Ad title:", _adTitleBox));
        Controls.Add(LabeledTop("Brand:", _brandBox));
        Controls.Add(LabeledTop("Chart title:", _chartTitleBox));
        Controls.Add(LabeledTop("Split question:", _questionCombo));
        Controls.Add(BuildBottomPanel());

        _questionCombo.DataSource = _questions;
        _questionCombo.DisplayMember = nameof(QuestionEntity.Qid);

        _browseMtmDataButton.Click += (_, _) => BrowseMtmDataFile();
        _addLineButton.Click += (_, _) => AddLine();
        _editLineButton.Click += (_, _) => EditLine();
        _deleteLineButton.Click += (_, _) => DeleteLine();
        _runButton.Click += (_, _) => Run();
        _closeButton.Click += (_, _) => Close();
    }

    /// <summary>
    /// A caption plus its input, in a panel that grows to whatever the two actually need.
    /// Previously this was a fixed Height = 46 panel wrapping a Height = 18 label, which clipped
    /// both the caption and the input once the system font exceeded those assumptions.
    /// </summary>
    private static Control LabeledTop(string label, Control input)
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.TopDown,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Padding = new Padding(0, 2, 0, 6),
        };

        var lbl = new Label { Text = label, AutoSize = true };
        input.Dock = DockStyle.None;
        input.Width = 420;
        panel.Controls.Add(lbl);
        panel.Controls.Add(input);
        return panel;
    }

    private Control BuildMtmDataFilePanel()
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.TopDown,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Padding = new Padding(0, 2, 0, 6),
        };

        var lbl = new Label { Text = "MTM dial-test data file (.txt):", AutoSize = true };

        var row = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
        };
        _mtmDataFilePathBox.Dock = DockStyle.None;
        _mtmDataFilePathBox.Width = 560; // full paths are long; the box is read-only
        _browseMtmDataButton.Dock = DockStyle.None;
        row.Controls.Add(_mtmDataFilePathBox);
        row.Controls.Add(_browseMtmDataButton);

        panel.Controls.Add(lbl);
        panel.Controls.Add(row);
        return panel;
    }

    private Control BuildLinesPanel()
    {
        var group = new GroupBox { Text = "Lines (up to 5)", Dock = DockStyle.Fill, Padding = new Padding(8) };
        var sidePanel = LayoutHelpers.ButtonRow(DockStyle.Right, FlowDirection.TopDown, _addLineButton, _editLineButton, _deleteLineButton);
        group.Controls.Add(_linesBox);
        group.Controls.Add(sidePanel);
        return group;
    }

    private Control BuildBottomPanel() =>
        LayoutHelpers.ButtonRow(DockStyle.Bottom, FlowDirection.RightToLeft, _closeButton, _runButton);

    private void BrowseMtmDataFile()
    {
        using var dialog = new OpenFileDialog { Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*" };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _mtmDataFilePath = dialog.FileName;
            _mtmDataFilePathBox.Text = dialog.FileName;
        }
    }

    private void AddLine()
    {
        if (_lines.Count >= 5)
        {
            MessageBox.Show(this, "A split supports at most 5 lines.", "Limit reached", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_questionCombo.SelectedItem is not QuestionEntity question)
        {
            MessageBox.Show(this, "Select a split question first.", "No question", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var responses = ResponseListParser.Parse(question.RespList);
        using var picker = new NetMemberPickerDialog(responses, "", []);
        if (picker.ShowDialog(this) == DialogResult.OK && picker.NetText.Length > 0)
        {
            _lines.Add((picker.NetText, picker.SelectedCodes));
            RefreshLines();
        }
    }

    private void EditLine()
    {
        if (_linesBox.SelectedIndex < 0 || _questionCombo.SelectedItem is not QuestionEntity question)
        {
            return;
        }

        var index = _linesBox.SelectedIndex;
        var (caption, codes) = _lines[index];
        var responses = ResponseListParser.Parse(question.RespList);
        using var picker = new NetMemberPickerDialog(responses, caption, codes);
        if (picker.ShowDialog(this) == DialogResult.OK)
        {
            _lines[index] = (picker.NetText, picker.SelectedCodes);
            RefreshLines();
        }
    }

    private void DeleteLine()
    {
        if (_linesBox.SelectedIndex >= 0)
        {
            _lines.RemoveAt(_linesBox.SelectedIndex);
            RefreshLines();
        }
    }

    private void RefreshLines()
    {
        _linesBox.Items.Clear();
        foreach (var (caption, codes) in _lines)
        {
            _linesBox.Items.Add($"{caption} ({string.Join(",", codes)})");
        }
    }

    private void Run()
    {
        if (_questionCombo.SelectedItem is not QuestionEntity question)
        {
            MessageBox.Show(this, "Select a split question.", "Nothing to run", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_lines.Count == 0)
        {
            MessageBox.Show(this, "Add at least one line.", "No lines", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_mtmDataFilePath is null)
        {
            MessageBox.Show(this, "Browse for the MTM dial-test data file first.", "No data file", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Cursor = Cursors.WaitCursor;
        try
        {
            var mtmData = MtmDataFileReader.Read(_mtmDataFilePath);

            var sampleRate = (int)_sampleRateSeconds.Value;
            var lengthSeconds = (int)_lengthSeconds.Value;
            var tpStart = 0;
            var tpStop = Math.Min(lengthSeconds / sampleRate - 1, mtmData.NumTimePoints - 1);

            var split = new MtmSplit(
                _chartTitleBox.Text.Length > 0 ? _chartTitleBox.Text : question.Qid,
                question.Qid,
                _lines.Select(l => new MtmLine(l.Caption, l.Codes)).ToList());

            var computed = MtmPlotCalculator.Compute(_ctx, mtmData, split, tpStart, tpStop, sampleRate);

            var outputDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TableIt2", "Reports");
            Directory.CreateDirectory(outputDir);
            var outputPath = Path.Combine(outputDir, $"MTM_{split.ChartTitle}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx".Replace(' ', '_'));
            MtmChartWriter.Write(outputPath, split.ChartTitle, "Time (seconds)", "Rating", computed);

            var open = MessageBox.Show(this, $"Chart saved to:\n{outputPath}\n\nOpen it now?", "Done", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (open == DialogResult.Yes)
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(outputPath) { UseShellExecute = true });
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Run failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }
}
