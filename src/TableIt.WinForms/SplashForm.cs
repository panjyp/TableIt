using System.Reflection;

namespace TableIt.WinForms;

/// <summary>
/// WinForms equivalent of the legacy startup.frm splash screen: borderless, centered, the
/// original artwork (extracted from startup.frx) stretched to fill, with the "Welcome to /
/// Table It! / Version x.x.x" and copyright captions overlaid. The legacy form's cmdOK /
/// cmdcreatequests / cmdloadquests buttons were already invisible/dead on the live startup path
/// (Form_Load always took the "Not helpfile" branch, which auto-advances straight to Qsetup), so
/// only that auto-advancing behavior is ported — the caller shows this form, does its startup
/// work, then closes it once the main form is ready.
/// </summary>
public sealed class SplashForm : Form
{
    public SplashForm()
    {
        // AutoScaleMode.Font would re-scale every size/position below a second time based on
        // system DPI, on top of the sizing already computed here from real screen pixels —
        // disable it so the pixel math is applied as-is.
        AutoScaleMode = AutoScaleMode.None;

        FormBorderStyle = FormBorderStyle.None;
        ControlBox = false;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;

        var image = LoadSplashImage();

        // Approximately 1/4 of the screen's area, preserving the artwork's own aspect ratio
        // (rather than independently halving width and height, which would stretch/distort it
        // to match the screen's aspect ratio instead of the image's).
        var workingArea = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1080);
        var imageAspect = image.Width / (float)image.Height;
        var targetArea = workingArea.Width * workingArea.Height / 4f;
        var height = (int)MathF.Sqrt(targetArea / imageAspect);
        var width = (int)(height * imageAspect);
        ClientSize = new Size(width, height);

        var picture = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.StretchImage,
            Image = image,
        };
        Controls.Add(picture);

        var version = Assembly.GetExecutingAssembly().GetName().Version;
        var versionText = version is null ? "" : $"{version.Major}.{version.Minor}.{version.Build}";

        // Font sizes are a fraction of the window height (clamped) rather than a fixed point
        // size, so all three lines of the welcome text and the copyright line always fit
        // without wrapping or overlapping, at any screen size.
        var infoFontSize = Math.Clamp(height * 0.045f, 10f, 22f);
        var copyrightFontSize = Math.Clamp(height * 0.022f, 7f, 11f);
        var margin = Math.Max(8, width / 20);

        var infoLabel = new Label
        {
            Text = $"Welcome to{Environment.NewLine}Table It!{Environment.NewLine}Version {versionText}",
            Font = new Font("Palatino Linotype", infoFontSize, FontStyle.Regular),
            BackColor = Color.Transparent,
            AutoSize = true,
            MaximumSize = new Size(width - margin * 2, 0),
            Location = new Point(margin, height / 4),
        };
        picture.Controls.Add(infoLabel);

        var copyrightLabel = new Label
        {
            Text = $"Copyright © 1998-2026{Environment.NewLine}Aeffect, Inc.",
            Font = new Font("Lucida Console", copyrightFontSize, FontStyle.Bold),
            BackColor = Color.Transparent,
            AutoSize = true,
            MaximumSize = new Size(width - margin * 2, 0),
            // Placed relative to infoLabel's actual (post-layout) bottom edge, not a fixed
            // offset, so it can never overlap regardless of how many lines infoLabel wraps to.
            Location = new Point(margin, infoLabel.Bottom + margin),
        };
        picture.Controls.Add(copyrightLabel);
    }

    private static Image LoadSplashImage()
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream("TableIt.WinForms.Resources.splash.png")
            ?? throw new InvalidOperationException("Embedded splash image resource not found.");
        return Image.FromStream(stream);
    }
}
