namespace TableIt.WinForms;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        // Font-based auto-scaling would re-scale every size/position BuildLayout computes a
        // second time based on system DPI, which is what was causing the whole window and its
        // controls to render far smaller than requested and overlap each other.
        AutoScaleMode = AutoScaleMode.None;
    }
}
